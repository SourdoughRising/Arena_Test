using UnityEngine;

/// <summary>
/// Represents a single 1v1 combat encounter between two LaunchableEntities.
/// Owns state machine for the fight, coordinates arena + end conditions.
/// </summary>
public class CombatEncounter : MonoBehaviour
{
    public LaunchableEntity attacker { get; private set; }
    public LaunchableEntity defender { get; private set; }
    public CombatManager Manager { get; private set; }
    public Vector3 ArenaCenter { get; private set; }

    [Header("Core References")]
    public ArenaBuilder arenaBuilder;
    public Camera combatCamera;

    [Header("Timing")]
    public float introDelay = 0.35f;
    public float maxDuration = 15f;
    public float endDelay = 1.5f;

    [Header("Debug")]
    public bool logDebug = true;

    public enum EncounterState
    {
        Spawning,
        Fighting,
        Resolving,
        Finished
    }

    public EncounterState State { get; private set; }

    private float _stateTimer;
    private float _totalTimer;

    private LaunchableEntity _winner;
    private LaunchableEntity _loser;
    private string _endReason;
    private bool _hasEnded;
    private bool _initialized;

    public System.Action<CombatEncounter, LaunchableEntity, LaunchableEntity, string> OnEncounterFinished;

    public void Initialize(LaunchableEntity attacker, LaunchableEntity defender, Vector3 impactPoint, CombatManager manager = null)
    {
        this.attacker = attacker;
        this.defender = defender;
        Manager = manager;
        ArenaCenter = impactPoint;

        if (combatCamera == null && manager != null)
            combatCamera = manager.combatCamera;

        if (arenaBuilder == null)
            arenaBuilder = GetComponent<ArenaBuilder>();

        if (arenaBuilder != null)
            arenaBuilder.BuildArena(impactPoint, attacker.transform, defender.transform);
        else
            Debug.LogError("[CombatEncounter] No ArenaBuilder assigned!", this);

        State = EncounterState.Spawning;
        _stateTimer = 0f;
        _totalTimer = 0f;

        _initialized = true;

        if (logDebug)
            Debug.Log($"[CombatEncounter] Initialized between {attacker.name} and {defender.name}.", this);

        // Optionally tell the entities about this encounter
        attacker.SetCurrentEncounter(this);
        defender.SetCurrentEncounter(this);
    }

    private void Update()
    {
        if (!_initialized) return;

        float dt = Time.deltaTime;
        _stateTimer += dt;
        _totalTimer += dt;

        switch (State)
        {
            case EncounterState.Spawning:
                TickSpawning();
                break;
            case EncounterState.Fighting:
                TickFighting();
                break;
            case EncounterState.Resolving:
                TickResolving();
                break;
        }
    }

    private void OnDestroy()
    {
        if (arenaBuilder != null)
            arenaBuilder.ClearArena();
    }

    private void TickSpawning()
    {
        if (_stateTimer >= introDelay)
            BeginFighting();
    }

    private void TickFighting()
    {
        if (_totalTimer >= maxDuration && !_hasEnded)
            ResolveEncounter(null, null, "Timeout");
    }

    private void TickResolving()
    {
        if (_stateTimer >= endDelay && !_hasEnded)
        {
            _hasEnded = true;
            State = EncounterState.Finished;

            if (logDebug)
            {
                string w = _winner ? _winner.name : "<none>";
                string l = _loser ? _loser.name : "<none>";
                Debug.Log($"[CombatEncounter] Finished. Winner: {w}, Loser: {l}, Reason: {_endReason}", this);
            }

            OnEncounterFinished?.Invoke(this, _winner, _loser, _endReason);

            // Clear encounter from entities
            attacker.ClearEncounter();
            defender.ClearEncounter();
        }
    }

    private void BeginFighting()
    {
        State = EncounterState.Fighting;
        _stateTimer = 0f;

        attacker.EnableCombat();
        defender.EnableCombat();

        if (logDebug)
            Debug.Log("[CombatEncounter] Fighters are live.", this);
    }

    private void ResolveEncounter(LaunchableEntity winner, LaunchableEntity loser, string reason)
    {
        if (State == EncounterState.Resolving || State == EncounterState.Finished)
            return;

        State = EncounterState.Resolving;
        _stateTimer = 0f;

        _winner = winner;
        _loser = loser;
        _endReason = reason;

        if (logDebug)
        {
            string w = winner ? winner.name : "<none>";
            string l = loser ? loser.name : "<none>";
            Debug.Log($"[CombatEncounter] Resolving. Winner: {w}, Loser: {l}, Reason: {reason}", this);
        }
    }

    public void NotifyKnockout(LaunchableEntity losingEntity)
    {
        if (State != EncounterState.Fighting) return;
        ResolveEncounter(GetOpponent(losingEntity), losingEntity, "Knockout");
    }

    public void NotifyRingOut(LaunchableEntity outOfBoundsEntity)
    {
        if (State != EncounterState.Fighting) return;
        ResolveEncounter(GetOpponent(outOfBoundsEntity), outOfBoundsEntity, "RingOut");
    }

    public void ForceEnd(LaunchableEntity winner = null, LaunchableEntity loser = null, string reason = "Forced")
    {
        ResolveEncounter(winner, loser, reason);
    }

    public LaunchableEntity GetOpponent(LaunchableEntity entity)
    {
        if (entity == attacker) return defender;
        if (entity == defender) return attacker;
        return null;
    }

    public bool Contains(LaunchableEntity entity)
    {
        return entity == attacker || entity == defender;
    }
}
