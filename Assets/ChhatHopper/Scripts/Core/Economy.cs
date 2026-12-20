using System;
using UnityEngine;

/// <summary>
/// Coins and upgrades. Source = coins earned in runs (+ offline earnings, + mock ad);
/// sink = upgrade purchases whose cost grows by x1.5 per level.
/// </summary>
public static class Economy
{
    public static event Action CoinsChanged;

    public static int Coins => SaveSystem.Data.coins;

    public static void AddCoins(int amount)
    {
        if (amount == 0) return;
        SaveSystem.Data.coins = Mathf.Max(0, SaveSystem.Data.coins + amount);
        SaveSystem.Save();
        CoinsChanged?.Invoke();
    }

    public static int LevelOf(GameConfig config, UpgradeType type)
    {
        int i = config.UpgradeIndex(type);
        return i < 0 ? 0 : SaveSystem.Data.upgradeLevels[i];
    }

    public static float ValueOf(GameConfig config, UpgradeType type)
    {
        var u = config.Upgrade(type);
        return u == null ? 0f : u.ValueAt(LevelOf(config, type));
    }

    public static int CostOf(GameConfig config, UpgradeType type)
    {
        var u = config.Upgrade(type);
        return u == null ? int.MaxValue : u.CostAt(LevelOf(config, type));
    }

    /// <summary>Buys one level. Returns false if maxed or not enough coins.</summary>
    public static bool TryBuy(GameConfig config, UpgradeType type)
    {
        var u = config.Upgrade(type);
        int i = config.UpgradeIndex(type);
        if (u == null || i < 0) return false;
        int level = SaveSystem.Data.upgradeLevels[i];
        if (u.IsMaxed(level)) return false;
        int cost = u.CostAt(level);
        if (SaveSystem.Data.coins < cost) return false;
        SaveSystem.Data.coins -= cost;
        SaveSystem.Data.upgradeLevels[i] = level + 1;
        SaveSystem.Save();
        CoinsChanged?.Invoke();
        return true;
    }

    /// <summary>Jetpack look: 0, 1 or 2 depending on the Jetpack Fuel level (visible evolution).</summary>
    public static int JetpackTier(GameConfig config)
    {
        int level = LevelOf(config, UpgradeType.JetpackFuel);
        int tier = 0;
        foreach (int needed in config.jetpackTierLevels) if (level >= needed) tier++;
        return tier;
    }

    /// <summary>Coins earned while the game was closed (Offline Earnings upgrade).</summary>
    public static int CollectOfflineEarnings(GameConfig config)
    {
        float perMinute = ValueOf(config, UpgradeType.OfflineEarnings);
        double minutes = (DateTime.UtcNow - new DateTime(SaveSystem.Data.lastSeenUtcTicks, DateTimeKind.Utc)).TotalMinutes;
        minutes = Math.Min(Math.Max(0, minutes), config.offlineCapMinutes);
        int coins = Mathf.FloorToInt((float)(minutes * perMinute));
        SaveSystem.Data.lastSeenUtcTicks = DateTime.UtcNow.Ticks;
        if (coins > 0) AddCoins(coins);
        else SaveSystem.Save();
        return coins;
    }
}
