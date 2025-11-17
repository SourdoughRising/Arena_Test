using UnityEngine;

/// <summary>
/// Optional global game brain. Not required for combat to work,
/// but useful if you want a single place to track overall state:
/// menus, exploring, in-combat, etc.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GameState
    {
        Exploring,
        InCombat,
        Paused
    }

    public GameState CurrentState { get; private set; } = GameState.Exploring;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[GameManager] Duplicate instance destroyed.", this);
            Destroy(gameObject);
            return;
        }
        Instance = this;
        // Optional: DontDestroyOnLoad(gameObject);
    }

    public void EnterCombat()
    {
        CurrentState = GameState.InCombat;
    }

    public void ExitCombat()
    {
        CurrentState = GameState.Exploring;
    }
}
