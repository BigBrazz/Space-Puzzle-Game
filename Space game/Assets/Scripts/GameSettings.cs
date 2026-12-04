using UnityEngine;

public enum Difficulty
{
    Easy,
    Hard
}

// Settings chosen on the start menu. Saved so the choice is remembered between sessions.
public static class GameSettings
{
    private const string DifficultyKey = "Difficulty";

    public static Difficulty CurrentDifficulty
    {
        get => (Difficulty)PlayerPrefs.GetInt(DifficultyKey, (int)Difficulty.Easy);
        set
        {
            PlayerPrefs.SetInt(DifficultyKey, (int)value);
            PlayerPrefs.Save();
        }
    }
}
