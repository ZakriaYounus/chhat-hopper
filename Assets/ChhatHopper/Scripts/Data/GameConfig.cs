using UnityEngine;

/// <summary>Game-wide data: the ten zones, the shop upgrades and economy settings.</summary>
[CreateAssetMenu(fileName = "GameConfig", menuName = "Chhat Hopper/Game Config")]
public class GameConfig : ScriptableObject
{
    [Tooltip("Zones in unlock order.")]
    public LevelData[] zones;
    [Tooltip("Shop upgrades, in the order of the shop cards.")]
    public UpgradeData[] upgrades;

    [Header("Jetpack evolution (visible model change)")]
    [Tooltip("Jetpack Fuel levels at which the jetpack evolves (3 evolutions).")]
    public int[] jetpackTierLevels = { 3, 6, 9 };

    [Header("Mock rewarded ad")]
    public float adSeconds = 3f;

    [Header("Offline earnings")]
    [Tooltip("Offline earnings stop after this many minutes away.")]
    public float offlineCapMinutes = 120f;

    public UpgradeData Upgrade(UpgradeType type)
    {
        foreach (var u in upgrades) if (u != null && u.type == type) return u;
        return null;
    }

    public int UpgradeIndex(UpgradeType type)
    {
        for (int i = 0; i < upgrades.Length; i++) if (upgrades[i] != null && upgrades[i].type == type) return i;
        return -1;
    }
}
