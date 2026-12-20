using System;
using UnityEngine;

/// <summary>Everything that must survive closing the game.</summary>
[Serializable]
public class SaveData
{
    public int coins;
    public int[] upgradeLevels = new int[4];
    public int unlockedZone;                 // highest zone index the player may play
    public float[] bestDistance = new float[10];
    public int[] stars = new int[10];
    public float musicVolume = 0.7f;
    public float sfxVolume = 0.9f;
    public int quality = 2;                  // 0 low, 1 medium, 2 high
    public bool vibration = true;
    public bool showTutorial = true;
    public long lastSeenUtcTicks;            // for offline earnings
    public int totalRuns;
}

/// <summary>
/// Saves to PlayerPrefs as JSON. Save() is called at the moments that matter (run end, purchase,
/// settings change, app pause) because Android may kill the app without calling OnApplicationQuit.
/// </summary>
public static class SaveSystem
{
    const string Key = "ChhatHopper_Save_v1";
    static SaveData data;

    public static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    public static void Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        if (string.IsNullOrEmpty(json))
        {
            data = new SaveData();
            data.quality = GraphicsQuality.DefaultLevel;   // Medium on web / phones, High on desktop
        }
        else data = JsonUtility.FromJson<SaveData>(json);
        // Arrays may be shorter if the save was made by an older version.
        if (data.upgradeLevels == null || data.upgradeLevels.Length < 4) Array.Resize(ref data.upgradeLevels, 4);
        if (data.bestDistance == null || data.bestDistance.Length < 10) Array.Resize(ref data.bestDistance, 10);
        if (data.stars == null || data.stars.Length < 10) Array.Resize(ref data.stars, 10);
        if (data.lastSeenUtcTicks == 0) data.lastSeenUtcTicks = DateTime.UtcNow.Ticks;
    }

    public static void Save()
    {
        if (data == null) return;
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public static void MarkSeenNow()
    {
        Data.lastSeenUtcTicks = DateTime.UtcNow.Ticks;
        Save();
    }

    /// <summary>Deletes all progress (used by the editor menu and for testing).</summary>
    public static void DeleteAll()
    {
        PlayerPrefs.DeleteKey(Key);
        data = null;
    }
}

/// <summary>Carries the chosen zone across a scene reload (Retry / Next / Play).</summary>
public static class GameSession
{
    public static int SelectedZone;
    /// <summary>true = skip the main menu after the reload and go straight into the run.</summary>
    public static bool AutoStart;
}
