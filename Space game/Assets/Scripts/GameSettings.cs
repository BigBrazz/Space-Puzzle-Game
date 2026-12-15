using UnityEngine;

public enum Difficulty
{
    Easy,
    Hard
}

// Settings chosen on the start menu and in Options. Saved so they are remembered between sessions.
public static class GameSettings
{
    private const string DifficultyKey = "Difficulty";
    private const string MusicOnKey = "MusicOn";
    private const string MusicVolumeKey = "MusicVolume";
    private const string SfxOnKey = "SfxOn";
    private const string SfxVolumeKey = "SfxVolume";

    public static Difficulty CurrentDifficulty
    {
        get => (Difficulty)PlayerPrefs.GetInt(DifficultyKey, (int)Difficulty.Easy);
        set => SaveInt(DifficultyKey, (int)value);
    }

    public static bool MusicOn
    {
        get => PlayerPrefs.GetInt(MusicOnKey, 1) == 1;
        set => SaveInt(MusicOnKey, value ? 1 : 0);
    }

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicVolumeKey, 0.7f);
        set => SaveFloat(MusicVolumeKey, value);
    }

    public static bool SfxOn
    {
        get => PlayerPrefs.GetInt(SfxOnKey, 1) == 1;
        set => SaveInt(SfxOnKey, value ? 1 : 0);
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(SfxVolumeKey, 0.8f);
        set => SaveFloat(SfxVolumeKey, value);
    }

    private static void SaveInt(string key, int value)
    {
        PlayerPrefs.SetInt(key, value);
        PlayerPrefs.Save();
    }

    // Not written to disk straight away because sliders change every frame while dragged; call Save() when done.
    private static void SaveFloat(string key, float value)
    {
        PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }
}
