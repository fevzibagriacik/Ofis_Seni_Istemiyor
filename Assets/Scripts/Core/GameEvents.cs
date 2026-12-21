using System;

// Sistemler arasi event veri yolu (CSE 4213 - Event-Driven HUD & Code Architecture).
// HUD her karede degil, yalniz degerler degistiginde bu event'lerle guncellenir.
public static class GameEvents
{
    public static event Action OnStatsChanged;
    public static event Action OnInventoryChanged;
    public static event Action<string, bool> OnGoalChanged;
    public static event Action<int> OnBuffChanged;
    public static event Action<string, string> OnNpcStateChanged;

    // Tetikleyici yardimcilar: ilgili sistemler degisiklik oldugunda bu metotlari cagirir.
    public static void RaiseStatsChanged() => OnStatsChanged?.Invoke();
    public static void RaiseInventoryChanged() => OnInventoryChanged?.Invoke();
    public static void RaiseGoalChanged(string goal, bool pop) => OnGoalChanged?.Invoke(goal, pop);
    public static void RaiseBuffChanged(int secondsLeft) => OnBuffChanged?.Invoke(secondsLeft);
    public static void RaiseNpcStateChanged(string npcName, string stateName) => OnNpcStateChanged?.Invoke(npcName, stateName);
}
