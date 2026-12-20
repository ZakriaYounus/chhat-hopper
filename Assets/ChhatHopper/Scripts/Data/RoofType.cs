using UnityEngine;

/// <summary>Which decoration the level builder puts on a roof so it is readable at a glance.</summary>
public enum RoofProp { None, TinSheets, WaterTanks, Clothesline }

/// <summary>
/// One kind of roof (Tin, Water Tank, Clothesline...). The roof the athlete is standing on
/// changes the NEXT bounce: this is the "Roof Choice" twist from Assignment 2.
/// </summary>
[CreateAssetMenu(fileName = "RoofType", menuName = "Chhat Hopper/Roof Type")]
public class RoofType : ScriptableObject
{
    public string displayName = "Roof";
    public Color roofColor = Color.gray;
    public RoofProp prop = RoofProp.None;

    [Tooltip("Multiplies the bounce height. Water tank = 1.6 (+60%).")]
    public float bounceHeightMultiplier = 1f;
    [Tooltip("Forward speed after a bounce = run speed x this. Tin = 1.2 (+20%), clothesline = 0.7 (-30%).")]
    public float speedMultiplier = 1f;
    [Tooltip("Soft catch: the bounce always happens, even if the player never taps.")]
    public bool softCatch = false;
    [Tooltip("Show the roof name as a pop-up when the athlete lands on it.")]
    public bool announceOnLanding = false;
}
