// OPTIONALLY USE, WILL BE IMPLEMENTED MAYBE

using System;
using UnityEngine;

public enum GameState
{
    Boot,
    MainMenu,
    Playing,
    Paused,
    Cutscene,
    GameOver
}

// recommended by some sources
// mini state
public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance { get; private set; }

    public GameState CurrentState { get; private set; } = GameState.Boot;
    public static event Action<GameState> OnStateChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (GetComponents<MonoBehaviour>().Length > 1)
                Destroy(this);
            else
                Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void SetState(GameState newState)
    {
        if (CurrentState == newState) return;

        var previous = CurrentState;
        CurrentState = newState;

        Debug.Log($"[GameFlow] {previous} → {newState}");
        OnStateChanged?.Invoke(newState);
    }

    // Convenience helpers
    public bool IsPlaying => CurrentState == GameState.Playing;
    public bool IsInMenu  => CurrentState == GameState.MainMenu;
}
