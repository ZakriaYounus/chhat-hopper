using UnityEngine;

/// <summary>
/// Every number that controls how the athlete moves. Edit the asset in the Inspector
/// (Assets/ChhatHopper/Data/PlayerTuning) while playing to tune the feel.
/// </summary>
[CreateAssetMenu(fileName = "PlayerTuning", menuName = "Chhat Hopper/Player Tuning")]
public class PlayerTuning : ScriptableObject
{
    [Header("Run-up and speed (m/s)")]
    [Tooltip("Sprint speed on the run-up roof.")]
    public float runSpeed = 9f;
    [Tooltip("Forward speed can never drop below this after a bounce.")]
    public float minSpeed = 6f;
    [Tooltip("Forward speed can never go above this.")]
    public float maxSpeed = 16f;
    [Tooltip("How fast the athlete stops when the run ends.")]
    public float stopDeceleration = 25f;

    [Header("Take-off timing bar")]
    [Tooltip("The bar starts this many metres before the red line. Taps earlier than this are ignored.")]
    public float timingBarLead = 10f;
    [Tooltip("Tap within this distance of the red line = PERFECT.")]
    public float perfectZone = 0.75f;
    [Tooltip("Tap within this distance of the red line = GOOD. Anything else = OK (weak jump).")]
    public float goodZone = 2f;
    [Tooltip("Upward speed of a normal take-off.")]
    public float takeoffVelocity = 8f;
    public float perfectTakeoffMultiplier = 1.3f;
    public float goodTakeoffMultiplier = 1.1f;
    public float okTakeoffMultiplier = 0.85f;
    [Tooltip("A PERFECT take-off also multiplies forward speed by this.")]
    public float perfectSpeedBonus = 1.1f;

    [Header("Gravity and glide")]
    [Tooltip("1 = normal Unity gravity. Higher = snappier, less floaty jumps.")]
    public float gravityMultiplier = 1.6f;
    [Tooltip("Holding with an EMPTY jetpack glides: falling speed is capped to this.")]
    public float glideFallSpeed = 3.5f;
    [Tooltip("Seconds the athlete may be off a roof edge before counting as airborne.")]
    public float coyoteTime = 0.08f;
    [Tooltip("How far below the feet a roof still counts as 'standing on it'.")]
    public float groundCheckDistance = 0.15f;

    [Header("Jetpack")]
    [Tooltip("Seconds of thrust in a full tank.")]
    public float fuelMax = 2f;
    [Tooltip("Fuel (seconds) burned per second of thrust.")]
    public float fuelBurnPerSecond = 1f;
    [Tooltip("Upward acceleration while thrusting (gravity still pulls down).")]
    public float thrustAcceleration = 30f;
    [Tooltip("Thrust cannot push the athlete up faster than this.")]
    public float maxRiseSpeed = 6f;
    [Tooltip("Thrust also adds this much forward speed per second.")]
    public float forwardThrustAcceleration = 3f;

    [Header("Landing tap (bounce)")]
    [Tooltip("Upward speed of a normal bounce, before roof and timing multipliers.")]
    public float bounceVelocity = 7f;
    [Tooltip("Seconds after touching a roof in which the tap still counts. Miss it and the run ends.")]
    public float landingWindow = 0.45f;
    [Tooltip("Tap within this many seconds of landing = PERFECT.")]
    public float perfectLandingWindow = 0.15f;
    [Tooltip("Tap within this many seconds of landing = GOOD (later = OK).")]
    public float goodLandingWindow = 0.3f;
    [Tooltip("A tap this many seconds BEFORE landing is remembered and counts as GOOD.")]
    public float earlyTapBuffer = 0.12f;
    public float perfectBounceMultiplier = 1.2f;
    public float lateBounceMultiplier = 0.85f;
    [Tooltip("This many PERFECT landings in a row refill the jetpack.")]
    public int perfectStreakForRefill = 3;

    [Header("Roof Choice steering")]
    [Tooltip("How hard the athlete is pulled toward the chosen row.")]
    public float laneSnap = 10f;
    [Tooltip("Maximum sideways speed while changing row.")]
    public float maxSideSpeed = 12f;
}
