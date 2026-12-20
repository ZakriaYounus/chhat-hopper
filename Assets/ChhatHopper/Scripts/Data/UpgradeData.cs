using UnityEngine;

public enum UpgradeType { JumpPower, JetpackFuel, OfflineEarnings, CoinMagnet }

/// <summary>
/// One upgrade in the shop. Cost grows by a percentage per level (Assignment 2, section 4.1):
/// cost = baseCost x costGrowth ^ level. Balance by editing the assets, not the code.
/// </summary>
[CreateAssetMenu(fileName = "Upgrade", menuName = "Chhat Hopper/Upgrade")]
public class UpgradeData : ScriptableObject
{
    public UpgradeType type;
    public string displayName = "Jetpack Fuel";
    [Tooltip("Short line shown in the shop, {0} = current value, {1} = next value.")]
    public string descriptionFormat = "Fuel {0:0.0}s → {1:0.0}s";
    public int baseCost = 100;
    [Tooltip("1.5 = +50% per level.")]
    public float costGrowth = 1.5f;
    [Tooltip("Value at level 0.")]
    public float baseValue;
    [Tooltip("Value added per level.")]
    public float valuePerLevel = 0.4f;
    public int maxLevel = 10;

    public int CostAt(int level) => Mathf.RoundToInt(baseCost * Mathf.Pow(costGrowth, level));
    public float ValueAt(int level) => baseValue + valuePerLevel * level;
    public bool IsMaxed(int level) => level >= maxLevel;
}
