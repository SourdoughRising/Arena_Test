using UnityEngine;
using System;

/// <summary>
/// Launchable combat body with:
/// - Rigidbody-based movement
/// - Damage as a percentage
/// - Mass gain/loss based on damage
/// - Knockback/launch
/// - Info for HUD (last hitter, last hit strength, wall bounces, etc.)
/// - Hooks for CombatEncounter & CombatManager
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class LaunchableEntity : MonoBehaviour
{
    // === Global event used by CombatManager to auto-start encounters ===
    public static event Action<LaunchableEntity, LaunchableEntity, Vector3> OnHighImpact;

    #region Inspector: Movement / Physics

    [Header("Movement / Physics")]
    [Tooltip("Horizontal walk speed used by simple controllers.")]
    public float moveSpeed = 8f;

    [Tooltip("Acceleration toward target horizontal speed.")]
    public float acceleration = 25f;

    [Tooltip("Multiplier applied to external launch vectors.")]
    public float launchMultiplier = 1f;

    [Tooltip("Minimum impact magnitude that counts as a 'high impact' for CombatManager.")]
    public float impactThreshold = 10f;

    #endregion

    #region Inspector: Damage / Mass model

    [Header("Damage & Mass")]

    [Tooltip("Maximum percent damage for scaling mass/knockback calculations.")]
    public float maxDamageForScaling = 300f;

    [Tooltip("Current accumulated damage percent (e.g., 0..300).")]
    public float damagePercent = 0f;

    [Tooltip("Base Rigidbody mass at 0% damage.")]
    public float baseMass = 1f;

    [Tooltip("Minimum mass the entity can reach at maxDamageForScaling.")]
    public float minMass = 0.5f;

    [Tooltip("Maximum mass the entity can reach at maxDamageForScaling (if useMassGain is true).")]
    public float maxMass = 3f;

    [Tooltip("If true, mass INCREASES with damage. If false, mass DECREASES with damage.")]
    public bool massIncreasesWithDamage = false;

    [Tooltip("Extra knockback scaling per 1% damage (e.g., 0.01 => +1% knockback per 1 damage).")]
    public float knockbackScalePerPercent = 0.01f;

    [Tooltip("If true, also track classic HP on top of damage percent.")]
    public bool useHealth = true;

    [Tooltip("Max HP (only used if useHealth = true).")]
    public float maxHealth = 100f;

    [Tooltip("Current HP (only used if useHealth = true).")]
    public float currentHealth = 100f;

    #endregion

    #region Inspector: Stun / Debug

    [Header("Stun")]
    [Tooltip("How long the entity is briefly stunned after being launched.")]
    public float stunDuration = 0.15f;

    [Header("Debug")]
    public bool showDebug = false;

    #endregion

    #region Internal state

    private Rigidbody _rb;
    private bool _isStunned;
    private float _stunTimer;
    private bool _combatEnabled = true;
    private bool _invulnerable = false;

    public CombatEncounter currentEncounter { get; private set; }

    #endregion

    #region HUD / Legacy info surface (for CombatHud, WallBounce, etc.)

    /// <summary>Who last successfully hit this entity.</summary>
    public LaunchableEntity lastHitter { get; set; }

    /// <summary>Magnitude of the last hit / launch applied.</summary>
    public float lastHitStrength { get; set; }

    /// <summary>Direction of last launch (normalized).</summary>
    public Vector3 lastHitDirection { get; set; }

    /// <summary>Was there a recent wall impact?</summary>
    public bool hasWallImpact { get; set; }

    /// <summary>Where the last wall impact occurred.</summary>
    public Vector3 lastWallImpactPosition { get; set; }

    /// <summary>Resulting direction of the last wall bounce.</summary>
    public Vector3 lastWallBounceDirection { get; set; }

    /// <summary>Speed used for the last wall bounce.</summary>
    public float lastWallBounceSpeed { get; set; }

    /// <summary>Convenient Rigidbody accessor for older scripts.</summary>
    public Rigidbody Rigidbody => _rb;

    /// <summary>Simple grounded flag if you use your own ground checks.</summary>
    public bool IsGrounded { get; set; }

    /// <summary>
    /// 0..1 representation of damage for UI sliders (0 = 0%, 1 = maxDamageForScaling or higher).
    /// </summary>
    public float damagePercent01
    {
        get
        {
            if (maxDamageForScaling <= 0f) return 0f;
            return Mathf.Clamp01(damagePercent / maxDamageForScaling);
        }
    }

    #endregion

    #region Unity lifecycle

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();

        // Ensure sane defaults
        if (baseMass <= 0f) baseMass = _rb.mass;
        if (maxHealth <= 0f) maxHealth = currentHealth;

        // Start mass from baseMass
        _rb.mass = baseMass;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        damagePercent = Mathf.Max(0f, damagePercent);
    }

    private void Update()
    {
        HandleStun(Time.deltaTime);
    }

    #endregion

    #region Movement

    /// <summary>
    /// Simple horizontal walking controller. Used by Player/AI controllers.
    /// </summary>
    public void Move(float horizontalInput)
    {
        if (!_combatEnabled || _isStunned)
            return;

        float targetVelX = horizontalInput * moveSpeed;
        float newVelX = Mathf.MoveTowards(_rb.linearVelocity.x, targetVelX, acceleration * Time.deltaTime);
        _rb.linearVelocity = new Vector3(newVelX, _rb.linearVelocity.y, _rb.linearVelocity.z);
    }

    #endregion

    #region Damage & Mass logic

    /// <summary>
    /// Apply damage in HP and/or % terms.
    /// </summary>
    public void ApplyDamage(float amount, LaunchableEntity source = null)
    {
        if (_invulnerable || amount <= 0f)
            return;

        if (useHealth)
        {
            currentHealth -= amount;
            if (currentHealth <= 0f)
            {
                currentHealth = 0f;
                HandleKnockout();
            }
        }

        // convert HP damage to damagePercent increment (1:1 by default)
        damagePercent += amount;
        damagePercent = Mathf.Max(0f, damagePercent);

        // keep a reference for HUD
        if (source != null)
            lastHitter = source;

        UpdateMassFromDamage();
    }

    /// <summary>
    /// Recomputes Rigidbody.mass from damagePercent.
    /// </summary>
    private void UpdateMassFromDamage()
    {
        float t = damagePercent01;

        if (massIncreasesWithDamage)
        {
            // Mass interpolates from baseMass toward maxMass as damage rises
            float target = Mathf.Lerp(baseMass, maxMass, t);
            _rb.mass = Mathf.Max(target, 0.01f);
        }
        else
        {
            // Mass interpolates from baseMass toward minMass as damage rises
            float target = Mathf.Lerp(baseMass, minMass, t);
            _rb.mass = Mathf.Max(target, 0.01f);
        }
    }

    #endregion

    #region Launch / Knockback

    /// <summary>
    /// Apply a launch / knockback vector in world space.
    /// This is scaled by launchMultiplier and by damagePercent.
    /// </summary>
    public void ApplyLaunch(Vector3 launchVector)
    {
        if (_invulnerable) return;

        // scale launch by damage percent (classic Smash-ish style)
        float knockbackScale = 1f + damagePercent * knockbackScalePerPercent;
        Vector3 final = launchVector * launchMultiplier * knockbackScale;

        _rb.linearVelocity = new Vector3(final.x, final.y, _rb.linearVelocity.z);

        lastHitStrength = final.magnitude;
        lastHitDirection = final.sqrMagnitude > 0.0001f ? final.normalized : Vector3.zero;

        _isStunned = true;
        _stunTimer = stunDuration;

        if (showDebug)
        {
            Debug.Log($"[LaunchableEntity] {name} launched with {final} (dmg={damagePercent}).", this);
        }
    }

    /// <summary>
    /// Legacy variant often used by older scripts (e.g., with ghosting).
    /// Currently behaves like ApplyLaunch; ghostDuration is ignored but kept for API compatibility.
    /// </summary>
    public void LaunchWithFullGhost(Vector3 launchVector, float ghostDuration)
    {
        // TODO: implement ghost-through-walls if you want later.
        ApplyLaunch(launchVector);
    }

    #endregion

    #region Stun handling

    private void HandleStun(float dt)
    {
        if (!_isStunned) return;

        _stunTimer -= dt;
        if (_stunTimer <= 0f)
            _isStunned = false;
    }

    public bool IsStunned => _isStunned;

    #endregion

    #region KO / Encounter hooks

    private void HandleKnockout()
    {
        if (currentEncounter != null)
            currentEncounter.NotifyKnockout(this);

        if (showDebug)
            Debug.Log($"[LaunchableEntity] {name} KO'd (HP <= 0).", this);
    }

    public void SetCurrentEncounter(CombatEncounter encounter)
    {
        currentEncounter = encounter;
        _combatEnabled = false; // usually locked during intro
    }

    public void EnableCombat()
    {
        _combatEnabled = true;
        _invulnerable = false;
    }

    public void ClearEncounter()
    {
        currentEncounter = null;
        _combatEnabled = true;
        _invulnerable = false;
    }

    public void SetInvulnerable(bool state) => _invulnerable = state;

    #endregion

    #region Collision: ground + high-impact

    private void OnCollisionEnter(Collision collision)
    {
        // simple grounded detection (any upward normal)
        foreach (var c in collision.contacts)
        {
            if (c.normal.y > 0.5f)
            {
                IsGrounded = true;
                break;
            }
        }

        // high-impact detection for encounter start
        var other = collision.collider.GetComponent<LaunchableEntity>();
        if (other == null) return;

        float impactForce = collision.relativeVelocity.magnitude;

        if (showDebug)
            Debug.Log($"[LaunchableEntity] {name} collided with {other.name}, force={impactForce}");

        if (impactForce >= impactThreshold)
        {
            Vector3 impactPoint = collision.contacts.Length > 0
                ? collision.contacts[0].point
                : transform.position;

            OnHighImpact?.Invoke(this, other, impactPoint);
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        // keep grounded flag alive while touching something
        bool grounded = false;
        foreach (var c in collision.contacts)
        {
            if (c.normal.y > 0.5f)
            {
                grounded = true;
                break;
            }
        }
        IsGrounded = grounded;
    }

    private void OnCollisionExit(Collision collision)
    {
        // lost that collider; might be in air now
        IsGrounded = false;
    }

    #endregion

    #region Gizmos

    private void OnDrawGizmosSelected()
    {
        if (!showDebug) return;

        // Visualize damage as a small bar above head
        float t = maxDamageForScaling > 0f ? Mathf.Clamp01(damagePercent / maxDamageForScaling) : 0f;
        Vector3 pos = transform.position + Vector3.up * 2f;
        Vector3 size = new Vector3(1.5f * t, 0.1f, 0.1f);

        Gizmos.color = Color.red;
        Gizmos.DrawCube(pos, size);
    }

    #endregion
}
