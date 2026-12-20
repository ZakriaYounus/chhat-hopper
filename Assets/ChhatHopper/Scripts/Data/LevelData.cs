using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One building whose flat top is a roof the athlete can land on.</summary>
[Serializable]
public class RoofSegment
{
    [Tooltip("-1 = back row (left), 0 = middle row, 1 = front row (right).")]
    public int lane;
    public float startZ;
    public float length = 15f;
    [Tooltip("Height of the roof top in metres.")]
    public float height;
    public RoofType type;
}

/// <summary>A row of coins following an arc (good for showing the path over a gap).</summary>
[Serializable]
public class CoinArc
{
    public int lane;
    public float startZ;
    public float endZ;
    public float baseHeight = 1.2f;
    [Tooltip("0 = straight line, bigger = higher arc.")]
    public float arcHeight = 2.5f;
    public int count = 6;
}

/// <summary>A single pickup (fuel can) position.</summary>
[Serializable]
public class PickupSpot
{
    public int lane;
    public float z;
    public float height = 2.5f;
}

/// <summary>A kite string stretched across the sky. Touching it cuts part of the fuel (from Zone 3).</summary>
[Serializable]
public class KiteStringSpot
{
    [Tooltip("-1, 0 or 1 = one row only. 2 = across all three rows.")]
    public int lane = 2;
    public float z;
    [Tooltip("Height of the string above the roofs.")]
    public float height = 3.6f;
}

/// <summary>A flock of pigeons (kabootar) flying across the rows. Flying into it costs forward speed.</summary>
[Serializable]
public class PigeonSpot
{
    public int lane;
    public float z;
    public float height = 2.4f;
    [Tooltip("true = the flock sweeps from row to row, false = it circles over one row.")]
    public bool sweeps = true;
}

/// <summary>How the 3rd star of a zone is earned (Assignment 2, section 3).</summary>
public enum StarRule
{
    PerfectStreak,        // N perfect landings in a row
    WaterTankLandings,    // land on N water-tank roofs
    NoKiteStringHits,     // touch no kite string
    PerfectStreakRefills, // trigger N Perfect Streak refills
    NoBossHits,           // never hit by the boss kite
    NoPigeonHits          // fly into no pigeon flock
}

/// <summary>Which backdrop the level builder dresses the zone with.</summary>
public enum ZoneTheme { Gully, Haveli, KiteSky, FoodStreet, ShahiQila }

/// <summary>
/// A whole zone described as data: the roofs, coins, pickups, hazards, goal and rewards.
/// The LevelBuilder turns this into GameObjects when the scene starts.
/// </summary>
[CreateAssetMenu(fileName = "Zone", menuName = "Chhat Hopper/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("Zone")]
    public string zoneName = "Zone 1 - Gully Start";
    [TextArea] public string description = "Learn the take-off tap, the jetpack and the landing tap.";
    public ZoneTheme theme = ZoneTheme.Gully;
    public Color skyColor = new Color32(0x6E, 0xC6, 0xFF, 0xFF);
    [Tooltip("Reach this distance (m) to clear the zone.")]
    public float goalDistance = 150f;
    [Tooltip("A milestone arch every this many metres.")]
    public float milestoneEvery = 50f;

    [Header("Layout")]
    [Tooltip("Distance between the three rows of roofs.")]
    public float laneWidth = 3.4f;
    [Tooltip("Width of each building.")]
    public float roofWidth = 3f;
    [Tooltip("Distance is measured from this z.")]
    public float startZ = 0f;
    public float playerStartZ = 1f;
    public float playerStartHeight = 0.1f;
    [Tooltip("The red take-off line on the run-up roof.")]
    public float takeoffLineZ = 28f;
    [Tooltip("The timing bar keeps going this far past the red line.")]
    public float timingBarAfterLine = 2.5f;
    [Tooltip("Falling below this height = fell into the gully.")]
    public float killHeight = -6f;

    [Header("Content")]
    public List<RoofSegment> roofs = new List<RoofSegment>();
    public List<CoinArc> coinArcs = new List<CoinArc>();
    public List<PickupSpot> fuelCans = new List<PickupSpot>();
    [Tooltip("Seconds of fuel one fuel can gives back.")]
    public float fuelCanAmount = 1f;

    [Header("Hazards")]
    public List<KiteStringSpot> kiteStrings = new List<KiteStringSpot>();
    [Tooltip("Pigeon flocks (from Zone 6). Flying into one costs forward speed.")]
    public List<PigeonSpot> pigeons = new List<PigeonSpot>();
    [Tooltip("Part of the fuel a kite string cuts (0.3 = 30%).")]
    [Range(0f, 1f)] public float kiteStringFuelCut = 0.3f;
    [Tooltip("Zone 5: the Giant Patang boss kite sweeps across the rows.")]
    public bool hasBossKite;
    [Tooltip("Seconds between two boss kite swoops.")]
    public float bossSwoopInterval = 4.5f;

    [Header("Rewards and stars")]
    public float coinsPerMetre = 0.4f;
    public int newBestBonus = 25;
    [Tooltip("Star 2: pick up at least this many coins.")]
    public int coinsForSecondStar = 20;
    [Tooltip("Star 3 rule for this zone.")]
    public StarRule thirdStarRule = StarRule.PerfectStreak;
    [Tooltip("Number used by the star 3 rule (ignored by the 'no hits' rules).")]
    public int thirdStarTarget = 3;

    public string ThirdStarText => thirdStarRule switch
    {
        StarRule.PerfectStreak => $"{thirdStarTarget} perfect landings in a row",
        StarRule.WaterTankLandings => $"Land on {thirdStarTarget} water tanks",
        StarRule.NoKiteStringHits => "Touch no kite string",
        StarRule.PerfectStreakRefills => $"Trigger {thirdStarTarget} Perfect Streaks",
        StarRule.NoBossHits => "Never get hit by the boss kite",
        StarRule.NoPigeonHits => "Fly into no pigeon flock",
        _ => ""
    };
}
