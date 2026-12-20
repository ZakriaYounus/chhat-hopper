using UnityEngine;

/// <summary>
/// Procedural joint animation for the low-poly 3D athlete (no Animator, no clips, no skinning).
/// Each joint is a separate mesh part; this script only rotates the joints, and every rotation is
/// chased by a damped spring, so moves overshoot and settle like a real body instead of snapping.
///
/// Axes (the model faces +Z): rotate X+ = limb swings backward / torso leans forward,
///                            rotate Z  = limb raises sideways (sign depends on the side).
///   Ready    - breathing, arms relaxed
///   RunUp    - thighs swing, knees fold on the recovery, arms pump opposite, torso leans and twists
///   Take-off - stretch, then tuck the knees at the top, then reach for the roof as he falls
///   PERFECT  - a real front flip around the hips
///   Thrust   - hands grip the straps, legs dangle and kick
///   Landing  - crouch (knees bend, hips drop) and spring back up
/// Every number is in the Inspector.
/// </summary>
public class PlayerRig3D : MonoBehaviour
{
    [SerializeField] PlayerController player;
    [SerializeField] Rigidbody body;

    [Header("Joints")]
    [SerializeField] Transform hips;
    [SerializeField] Transform chest;
    [SerializeField] Transform head;
    [SerializeField] Transform upperArmL, upperArmR, forearmL, forearmR;
    [SerializeField] Transform thighL, thighR, shinL, shinR;

    [Header("Run cycle")]
    [Tooltip("Strides per metre: higher = faster legs.")]
    [SerializeField] float stridesPerMetre = 0.34f;
    [SerializeField] float thighSwing = 38f;
    [SerializeField] float kneeFold = 85f;
    [SerializeField] float armSwing = 42f;
    [SerializeField] float elbowBend = 75f;
    [SerializeField] float runLean = 12f;
    [SerializeField] float torsoTwist = 9f;
    [SerializeField] float bodyBob = 0.07f;

    [Header("Jump")]
    [SerializeField] float launchStretch = 0.22f;
    [SerializeField] float landCrouch = 0.8f;
    [SerializeField] float flipDuration = 0.6f;
    [Tooltip("Height of the hips: the flip and the lean turn around this point.")]
    [SerializeField] float hipHeight = 1.05f;

    [Header("Springs")]
    [Tooltip("How fast the joints follow their targets (higher = snappier).")]
    [SerializeField] float jointFrequency = 7f;
    [Tooltip("1 = no overshoot, lower = bouncier.")]
    [SerializeField] float jointDamping = 0.6f;
    [SerializeField] float squashFrequency = 6f;
    [SerializeField] float squashDamping = 0.35f;
    [SerializeField] float leanPerSideSpeed = 2.4f;
    [SerializeField] float maxLean = 18f;

    /// <summary>A damped spring (semi-implicit Euler, sub-stepped so stiff springs stay stable).</summary>
    struct Spring
    {
        public float x, v;
        public void Step(float target, float freq, float damping, float dt)
        {
            float w = 2f * Mathf.PI * freq;
            int n = Mathf.Max(1, Mathf.CeilToInt(dt / (1f / 240f)));
            float h = dt / n;
            for (int i = 0; i < n; i++)
            {
                v += (-2f * damping * w * v - w * w * (x - target)) * h;
                x += v * h;
            }
            if (float.IsNaN(x) || float.IsInfinity(x)) { x = target; v = 0f; }
        }
    }

    /// <summary>Three springs (X, Y, Z degrees) for one joint.</summary>
    struct JointSpring
    {
        public Spring x, y, z;
        public void Step(Vector3 target, float f, float d, float dt)
        {
            x.Step(target.x, f, d, dt); y.Step(target.y, f, d, dt); z.Step(target.z, f, d, dt);
        }
        public Quaternion Rotation => Quaternion.Euler(x.x, y.x, z.x);
    }

    JointSpring jHips, jChest, jHead, jArmL, jArmR, jForeL, jForeR, jThighL, jThighR, jShinL, jShinR;
    Spring squash, crouch, lean, bob;
    Vector3 bodyBase;
    float sideL, sideR;      // +1 or -1: which way is "outward" for each arm
    float phase;
    float flipT = -1f;

    void Awake()
    {
        bodyBase = transform.localPosition;
        squash.x = 1f;
        sideL = Mathf.Sign(upperArmL.localPosition.x);
        sideR = Mathf.Sign(upperArmR.localPosition.x);
    }

    void OnEnable()
    {
        player.TookOff += OnTookOff;
        player.Landed += OnLanded;
    }

    void OnDisable()
    {
        player.TookOff -= OnTookOff;
        player.Landed -= OnLanded;
    }

    void OnTookOff(TimingRating rating, bool isBounce)
    {
        squash.v += launchStretch * 14f;                         // stretch upward on launch
        jThighL.x.v -= 250f; jThighR.x.v += 120f;                // one leg drives up, the other pushes off
        if (rating == TimingRating.Perfect && isBounce) flipT = 0f;  // front flip on a perfect bounce
    }

    void OnLanded(Roof roof, float impact)
    {
        float k = Mathf.Clamp01(impact / 12f);
        crouch.v += landCrouch * 10f * (0.5f + k);               // knees give, hips drop
        squash.v -= 1.5f * (0.5f + k);
        flipT = -1f;
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
        if (dt <= 0f) return;
        var state = player.CurrentState;
        float vy = body ? body.linearVelocity.y : 0f;
        float t = Time.time;

        // ---------------- targets (degrees)
        Vector3 hipsT = Vector3.zero, chestT = Vector3.zero, headT = Vector3.zero;
        Vector3 armL = new(0f, 0f, 6f * sideL), armR = new(0f, 0f, 6f * sideR);
        Vector3 foreL = new(-12f, 0f, 0f), foreR = new(-12f, 0f, 0f);
        Vector3 thL = Vector3.zero, thR = Vector3.zero, shL = Vector3.zero, shR = Vector3.zero;
        float bobT = 0f;

        switch (state)
        {
            case PlayerController.State.Ready:
            {
                float breathe = Mathf.Sin(t * 2f);
                chestT.x = -2f + breathe * 2f;
                headT.x = -breathe * 1.5f;
                hipsT.z = Mathf.Sin(t * 0.7f) * 2f;                 // lazy weight shift
                armL.z = (8f + breathe * 2f) * sideL;
                armR.z = (8f + breathe * 2f) * sideR;
                break;
            }
            case PlayerController.State.RunUp:
            case PlayerController.State.Landed:
            {
                phase += player.ForwardSpeed * stridesPerMetre * dt * Mathf.PI * 2f;
                float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
                float speed01 = Mathf.Clamp01(player.ForwardSpeed / 14f);
                // Legs: X- swings forward. A leg folds its knee while it swings forward (recovery).
                thL.x = -s * thighSwing;
                thR.x = s * thighSwing;
                shL.x = 8f + kneeFold * Mathf.Max(0f, c);
                shR.x = 8f + kneeFold * Mathf.Max(0f, -c);
                // Arms pump opposite to the legs, elbows bent.
                armL.x = s * armSwing; armR.x = -s * armSwing;
                foreL.x = -elbowBend - 15f * Mathf.Max(0f, -s);
                foreR.x = -elbowBend - 15f * Mathf.Max(0f, s);
                // Torso leans into the run and twists against the hips.
                hipsT.x = runLean * (0.6f + 0.4f * speed01);
                hipsT.y = -s * torsoTwist * 0.5f;
                chestT.y = s * torsoTwist;
                headT.x = -hipsT.x * 0.6f;                           // keep looking ahead
                bobT = (Mathf.Abs(c) - 0.5f) * bodyBob;               // high at mid-stride, low at each footfall
                break;
            }
            case PlayerController.State.Airborne:
            {
                if (player.IsThrusting)
                {
                    // Gripping the straps, legs dangling and kicking, a little shake.
                    float kick = Mathf.Sin(t * 11f);
                    armL = new(-25f, 0f, 18f * sideL); armR = new(-25f, 0f, 18f * sideR);
                    foreL.x = foreR.x = -115f;
                    thL.x = 6f + kick * 14f; thR.x = 6f - kick * 14f;
                    shL.x = 25f + kick * 10f; shR.x = 25f - kick * 10f;
                    hipsT.x = 8f;
                    headT.x = -12f;
                    bobT = (Mathf.PerlinNoise(t * 25f, 0f) - 0.5f) * 0.04f;
                }
                else
                {
                    // Rising: tuck the knees. Falling: legs reach for the roof, arms out for balance.
                    float fall = Mathf.Clamp01(-vy / 8f);
                    float tuck = Mathf.Clamp01(1f - Mathf.Abs(vy) / 7f + Mathf.Clamp01(vy / 6f) * 0.6f) * (1f - fall);
                    thL.x = Mathf.Lerp(-30f, -38f, fall) - 45f * tuck;
                    thR.x = Mathf.Lerp(-10f, -12f, fall) - 50f * tuck;
                    shL.x = 25f + 80f * tuck;
                    shR.x = 40f + 75f * tuck;
                    armL = new(Mathf.Lerp(-50f, -20f, fall), 0f, Mathf.Lerp(25f, 70f, fall) * sideL);
                    armR = new(Mathf.Lerp(-30f, -15f, fall), 0f, Mathf.Lerp(30f, 75f, fall) * sideR);
                    foreL.x = foreR.x = Mathf.Lerp(-60f, -20f, fall);
                    hipsT.x = Mathf.Lerp(18f, 4f, fall);
                    headT.x = Mathf.Lerp(-10f, 10f, fall);           // look down at the roof when falling
                }
                break;
            }
            case PlayerController.State.Ended:
                armL.z = 25f * sideL; armR.z = 25f * sideR;
                break;
        }

        // ---------------- crouch (landing) on top of every pose
        crouch.Step(0f, 5f, 0.55f, dt);
        float cr = Mathf.Clamp01(crouch.x);
        thL.x -= 55f * cr; thR.x -= 55f * cr;
        shL.x += 95f * cr; shR.x += 95f * cr;
        hipsT.x += 22f * cr;
        armL.z += 20f * cr * sideL; armR.z += 20f * cr * sideR;

        // ---------------- springs
        float f = jointFrequency, d = jointDamping;
        jHips.Step(hipsT, f, d, dt); jChest.Step(chestT, f, d, dt); jHead.Step(headT, f * 0.8f, d, dt);
        jArmL.Step(armL, f * 0.9f, d * 0.9f, dt); jArmR.Step(armR, f * 0.9f, d * 0.9f, dt);
        jForeL.Step(foreL, f, d, dt); jForeR.Step(foreR, f, d, dt);
        jThighL.Step(thL, f * 1.2f, d, dt); jThighR.Step(thR, f * 1.2f, d, dt);
        jShinL.Step(shL, f * 1.2f, d, dt); jShinR.Step(shR, f * 1.2f, d, dt);
        bob.Step(bobT, f * 1.4f, 0.8f, dt);
        squash.Step(1f, squashFrequency, squashDamping, dt);
        float side = body ? body.linearVelocity.x : 0f;
        lean.Step(Mathf.Clamp(-side * leanPerSideSpeed, -maxLean, maxLean), 5f, 0.6f, dt);

        // ---------------- apply
        hips.localRotation = jHips.Rotation;
        chest.localRotation = jChest.Rotation;
        head.localRotation = jHead.Rotation;
        upperArmL.localRotation = jArmL.Rotation; upperArmR.localRotation = jArmR.Rotation;
        forearmL.localRotation = jForeL.Rotation; forearmR.localRotation = jForeR.Rotation;
        thighL.localRotation = jThighL.Rotation; thighR.localRotation = jThighR.Rotation;
        shinL.localRotation = jShinL.Rotation; shinR.localRotation = jShinR.Rotation;

        // Volume-preserving squash and stretch of the whole body.
        float sy = Mathf.Clamp(squash.x, 0.6f, 1.5f);
        float sxz = 1f / Mathf.Sqrt(sy);
        transform.localScale = new Vector3(sxz, sy, sxz);

        // Front flip on a PERFECT bounce (around the hips).
        float flip = 0f;
        if (flipT >= 0f)
        {
            flipT += dt;
            float k = Mathf.Clamp01(flipT / flipDuration);
            flip = Mathf.SmoothStep(0f, 360f, k);
            if (k >= 1f) flipT = -1f;
        }
        Quaternion q = Quaternion.Euler(flip, 0f, lean.x);
        transform.localRotation = q;
        Vector3 hip = new(0f, hipHeight * sy, 0f);
        float drop = -0.32f * cr;                                  // hips sink while crouching
        transform.localPosition = bodyBase + new Vector3(0f, bob.x + drop, 0f) + (hip - q * hip);
    }
}
