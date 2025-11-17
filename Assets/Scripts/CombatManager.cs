using UnityEngine;

/// <summary>
/// Orchestrates 1v1 combat encounters.
/// - Listens to LaunchableEntity high-impact events (optional).
/// - Spawns CombatEncounter prefab.
/// - Handles camera enter/exit combat mode.
/// </summary>
public class CombatManager : MonoBehaviour
{
    public static CombatManager Instance { get; private set; }

    [Header("Combat Encounter Prefab")]
    public GameObject combatEncounterPrefab;
    public Transform arenaRoot;

    [Header("Camera")]
    public Camera combatCamera;
    public CameraFollow followScript;
    public float minOrthoSize = 4f;
    public float maxOrthoSize = 12f;
    public float camVerticalOffset = 1f;

    [Header("FX & Hazards")]
    public ScreenShockwaveEffect screenShockwave;     
    public GameObject platformPrefab;
    public GameObject hazardPrefab;
    public int hazardsPerEncounter = 2;

    [Header("Debug")]
    public bool autoStartOnHighImpact = true;
    public bool logDebug = true;

    // Camera state
    private Vector3 _savedCamPosition;
    private float _savedOrthoSize;
    private bool _savedFollowEnabled;
    private bool _hasSavedCameraState;

    // Encounter state
    private CombatEncounter _activeEncounter;
    public bool InEncounter => _activeEncounter != null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[CombatManager] Duplicate instance destroyed.", this);
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        LaunchableEntity.OnHighImpact += HandleHighImpact;
    }

    private void OnDisable()
    {
        LaunchableEntity.OnHighImpact -= HandleHighImpact;
    }

    /// <summary>
    /// Public entry point to begin a combat encounter.
    /// </summary>
    public void StartEncounter(LaunchableEntity attacker, LaunchableEntity defender, Vector3 impactPoint)
    {
        if (combatEncounterPrefab == null)
        {
            Debug.LogError("[CombatManager] No CombatEncounter prefab assigned!", this);
            return;
        }

        if (_activeEncounter != null)
        {
            if (logDebug)
                Debug.Log("[CombatManager] Encounter ignored; one is already active.", this);
            return;
        }

        Transform parent = arenaRoot != null ? arenaRoot : transform;
        GameObject encounterGO = Instantiate(combatEncounterPrefab, parent);
        encounterGO.name = "CombatEncounter";

        var encounter = encounterGO.GetComponent<CombatEncounter>();
        if (encounter == null)
        {
            Debug.LogError("[CombatManager] Prefab missing CombatEncounter.", encounterGO);
            Destroy(encounterGO);
            return;
        }

        _activeEncounter = encounter;
        encounter.OnEncounterFinished += HandleEncounterFinished;
        encounter.Initialize(attacker, defender, impactPoint, this);

        EnterCombatCameraMode(attacker, defender, impactPoint);

        if (GameManager.Instance != null)
            GameManager.Instance.EnterCombat();

        if (logDebug)
            Debug.Log($"[CombatManager] Encounter started between {attacker.name} and {defender.name}.", this);
    }

    public LaunchableEntity GetOpponent(LaunchableEntity entity)
    {
        if (_activeEncounter == null) return null;
        return _activeEncounter.GetOpponent(entity);
    }

    private void HandleHighImpact(LaunchableEntity attacker, LaunchableEntity defender, Vector3 impactPoint)
    {
        if (logDebug)
            Debug.Log($"[CombatManager] High impact between {attacker.name} and {defender.name}.", this);

        // 🔹 Trigger screen shockwave
        if (screenShockwave != null)
            screenShockwave.Trigger();

        StartEncounter(attacker, defender, impactPoint);
    }

    private void HandleEncounterFinished(CombatEncounter encounter, LaunchableEntity winner, LaunchableEntity loser, string reason)
    {
        if (logDebug)
        {
            string w = winner ? winner.name : "<none>";
            string l = loser ? loser.name : "<none>";
            Debug.Log($"[CombatManager] Encounter finished. Winner: {w}, Loser: {l}, Reason: {reason}", this);
        }

        if (encounter != _activeEncounter && logDebug)
            Debug.LogWarning("[CombatManager] Finished encounter is not the active one.", this);

        ExitCombatCameraMode();

        encounter.OnEncounterFinished -= HandleEncounterFinished;
        Destroy(encounter.gameObject);
        if (_activeEncounter == encounter)
            _activeEncounter = null;

        if (GameManager.Instance != null)
            GameManager.Instance.ExitCombat();
    }

    private void EnterCombatCameraMode(LaunchableEntity attacker, LaunchableEntity defender, Vector3 arenaCenter)
    {
        if (combatCamera == null)
        {
            if (logDebug)
                Debug.LogWarning("[CombatManager] No combatCamera assigned.", this);
            return;
        }

        if (!_hasSavedCameraState)
        {
            _savedCamPosition = combatCamera.transform.position;
            _savedOrthoSize = combatCamera.orthographicSize;
            _savedFollowEnabled = followScript != null && followScript.enabled;
            _hasSavedCameraState = true;
        }

        if (followScript != null)
        {
            followScript.enabled = true;
            followScript.SetTargets(attacker.transform, defender.transform);
            followScript.SetVerticalOffset(camVerticalOffset);
            followScript.SetOrthoSizeLimits(minOrthoSize, maxOrthoSize);
        }
        else
        {
            Vector3 mid = (attacker.transform.position + defender.transform.position) * 0.5f;
            combatCamera.transform.position = new Vector3(mid.x, mid.y + camVerticalOffset, combatCamera.transform.position.z);

            float horiz = Mathf.Abs(attacker.transform.position.x - defender.transform.position.x);
            float targetSize = Mathf.Clamp(horiz * 0.5f + 2f, minOrthoSize, maxOrthoSize);
            combatCamera.orthographicSize = targetSize;
        }

        if (logDebug)
            Debug.Log("[CombatManager] Entered combat camera mode.", this);
    }

    private void ExitCombatCameraMode()
    {
        if (combatCamera == null || !_hasSavedCameraState)
            return;

        if (followScript != null)
        {
            followScript.ClearTargets();
            followScript.enabled = _savedFollowEnabled;
        }

        combatCamera.transform.position = _savedCamPosition;
        combatCamera.orthographicSize = _savedOrthoSize;
        _hasSavedCameraState = false;

        if (logDebug)
            Debug.Log("[CombatManager] Exited combat camera mode.", this);
    }
}
