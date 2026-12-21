using System;
using UnityEngine;

// Merkezi oyun durumu yoneticisi (CSE 4213 - Core Loop & Game State).
// Gecisler tek bir yerden yapilir ve OnStateChanged event'i ile tum sistemlere bildirilir.
public enum GameState
{
    MainMenu,
    Playing,
    Paused,
    Dialogue,
    MiniGame,
    GameOver,
    Victory
}

public static class GameStateManager
{
    public static GameState Current { get; private set; } = GameState.MainMenu;
    public static event Action<GameState, GameState> OnStateChanged;

    // Oyunun aktif durumunu degistirir (Paused'da Time.timeScale = 0) ve dinleyicilere bildirir.
    public static void SetState(GameState next)
    {
        if (Current == next) return;
        GameState prev = Current;
        Current = next;
        Time.timeScale = next == GameState.Paused ? 0f : 1f;
        OnStateChanged?.Invoke(prev, next);
    }
}
