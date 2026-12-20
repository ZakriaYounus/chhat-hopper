using System;
using UnityEngine;

public enum TimingRating { Perfect, Good, Ok }

/// <summary>
/// The athlete. A small state machine:
///   Ready    -> tap to start
///   RunUp    -> sprinting; tap near the red line to take off (timing bar)
///   Airborne -> hold = jetpack thrust (burns fuel), empty tank + hold = glide
///   Landed   -> on a roof; tap inside the landing window to bounce again
///   Ended    -> run is over (won or failed)
/// Input is read in Update, physics is applied in FixedUpdate through Rigidbody.linearVelocity.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    public enum State { Ready, RunUp, Airborne, Landed, Ended }

    [Header("Data")]
    [SerializeField] PlayerTuning tuning;
    [SerializeField] InputReader input;

    [Header("Feedback objects")]
    [SerializeField] ParticleSystem jetFlame;
    [SerializeField] ParticleSystem dustPuff;
    [SerializeField] ParticleSystem perfectSparkle;
    [Tooltip("Gold ring at the feet that shrinks while the landing tap window is open.")]
    [SerializeField] Transform landingRing;
    [SerializeField] float ringStartScale = 2.2f;
    [SerializeField] float ringEndScale = 0.6f;
    [Tooltip("The model, squashed a little on landing.")]
    [SerializeField] Transform visual;
    [SerializeField] Vector3 landingSquash = new Vector3(1.25f, 0.75f, 1.25f);
    [SerializeField] float squashRecoverSpeed = 10f;
    [Tooltip("Little up-down bob of the model while running.")]
    [SerializeField] float runBobHeight = 0.06f;
    [SerializeField] float runBobSpeed = 18f;
    [Tooltip("Flame sprite under the jetpack, shown while thrusting.")]
    [SerializeField] Transform flameSprite;
    [Tooltip("One object per jetpack look (evolution). Index = tier.")]
    [SerializeField] GameObject[] jetpackTiers;

    public State CurrentState { get; private set; } = State.Ready;
    public float Fuel { get; private set; }
    public float FuelMax => tuning.fuelMax + extraFuel;
    public float ForwardSpeed => forwardSpeed;
    public bool IsThrusting { get; private set; }
    public int PerfectStreak { get; private set; }
    public int BestPerfectStreak { get; private set; }
    public PlayerTuning Tuning => tuning;

    // Events the GameManager listens to for feedback (sound, text, camera shake).
    public event Action<TimingRating, bool> TookOff;      // rating, true = landing bounce / false = take-off
    public event Action<Roof, float> Landed;               // roof, impact speed
    public event Action StreakRefill;
    public event Action RanOffEdge;
    public event Action MissedBounce;
    public event Action FuelEmpty;
    public event Action KiteStringHit;
    public event Action BossHit;
    public event Action PigeonHit;

    Rigidbody rb;
    float forwardSpeed;
    int lane;                 // -1, 0, 1
    float laneWidth = 4f;
    float takeoffLineZ;
    bool groundedThisStep, grounded;
    Roof groundRoof;
    float landTime;
    float lastTapTime = -10f;
    float leftGroundTime = -10f;
    float offGroundTimer;
    bool thrustHeld;
    float extraFuel;          // from the Jetpack Fuel upgrade
    float jumpMultiplier = 1f; // from the Jump Power upgrade
    bool fuelEmptyReported;
    Vector3 visualBasePos;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        Fuel = tuning.fuelMax;
        if (visual) visualBasePos = visual.localPosition;
        if (landingRing) landingRing.gameObject.SetActive(false);
        SetFlame(false);
    }

    /// <summary>Called by the GameManager with the zone data before the run starts.</summary>
    public void Init(LevelData level)
    {
        laneWidth = level.laneWidth;
        takeoffLineZ = level.takeoffLineZ;
        lane = 0;
        Fuel = FuelMax;
        transform.position = new Vector3(0f, level.playerStartHeight, level.playerStartZ);
        rb.position = transform.position;
        rb.linearVelocity = Vector3.zero;
        CurrentState = State.Ready;
        fuelEmptyReported = false;
    }

    /// <summary>Applies the shop upgrades. Called by the GameManager before the run.</summary>
    public void ApplyUpgrades(float extraFuelSeconds, float jumpPowerMultiplier, int jetpackTier)
    {
        extraFuel = extraFuelSeconds;
        jumpMultiplier = Mathf.Max(0.1f, jumpPowerMultiplier);
        Fuel = FuelMax;
        if (jetpackTiers != null)
            for (int i = 0; i < jetpackTiers.Length; i++)
                if (jetpackTiers[i]) jetpackTiers[i].SetActive(i == Mathf.Clamp(jetpackTier, 0, jetpackTiers.Length - 1));
    }

    // ---------------------------------------------------------------- input (Update)
    void Update()
    {
        if (Time.timeScale == 0f) return; // paused: ignore input
        thrustHeld = input.ActionHeld;

        switch (CurrentState)
        {
            case State.Ready:
                if (input.ActionPressed) StartRun();
                break;

            case State.RunUp:
                if (input.ActionPressed) TryTakeOff();
                break;

            case State.Airborne:
                if (input.ActionPressed) lastTapTime = Time.time; // remembered for an early landing tap
                break;

            case State.Landed:
                float sinceLanding = Time.time - landTime;
                if (input.ActionPressed)
                    Bounce(RateLandingTap(sinceLanding));
                else if (sinceLanding > tuning.landingWindow)
                {
                    // Clothesline roofs catch you softly: the bounce happens anyway.
                    if (groundRoof != null && groundRoof.Type != null && groundRoof.Type.softCatch) Bounce(TimingRating.Ok);
                    else MissBounce();
                }
                break;
        }

        // Roof Choice: change row any time during the run.
        if (CurrentState == State.RunUp || CurrentState == State.Airborne || CurrentState == State.Landed)
        {
            if (input.SteerThisFrame != 0) lane = Mathf.Clamp(lane + input.SteerThisFrame, -1, 1);
        }

        UpdateFeedbackVisuals();
    }

    // ---------------------------------------------------------------- physics (FixedUpdate)
    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        // Grounded = a roof contact in the last physics step OR a roof just under the feet.
        // (Contacts alone missed the first steps after spawning, see Technical Note.)
        bool rayHit = Physics.Raycast(rb.position + Vector3.up * 0.1f, Vector3.down,
                                      0.1f + tuning.groundCheckDistance, ~0, QueryTriggerInteraction.Ignore);
        grounded = groundedThisStep || rayHit;
        groundedThisStep = false;

        Vector3 v = rb.linearVelocity;

        if (CurrentState == State.Ready)
        {
            v.x = 0f; v.z = 0f;
        }
        else if (CurrentState == State.Ended)
        {
            v.x = 0f;
            v.z = Mathf.MoveTowards(v.z, 0f, tuning.stopDeceleration * dt);
        }
        else
        {
            v.z = forwardSpeed;
            float targetX = lane * laneWidth;
            v.x = Mathf.Clamp((targetX - rb.position.x) * tuning.laneSnap, -tuning.maxSideSpeed, tuning.maxSideSpeed);
        }

        // Ran off the edge of a roof without tapping?
        if ((CurrentState == State.RunUp || CurrentState == State.Landed) && !grounded)
        {
            offGroundTimer += dt;
            if (offGroundTimer > tuning.coyoteTime)
            {
                bool wasRunUp = CurrentState == State.RunUp;
                CurrentState = State.Airborne;
                leftGroundTime = -10f; // may land again straight away
                if (wasRunUp) RanOffEdge?.Invoke();
            }
        }
        else offGroundTimer = 0f;

        // Extra gravity for a snappier arc (Unity already applies 1x through useGravity).
        if (!grounded) v.y += Physics.gravity.y * (tuning.gravityMultiplier - 1f) * dt;

        // Jetpack: hold to thrust while fuel lasts; hold on an empty tank to glide.
        IsThrusting = false;
        if (CurrentState == State.Airborne && thrustHeld)
        {
            if (Fuel > 0f)
            {
                IsThrusting = true;
                if (v.y < tuning.maxRiseSpeed) v.y = Mathf.Min(v.y + tuning.thrustAcceleration * dt, tuning.maxRiseSpeed);
                forwardSpeed = Mathf.Min(forwardSpeed + tuning.forwardThrustAcceleration * dt, tuning.maxSpeed);
                Fuel = Mathf.Max(0f, Fuel - tuning.fuelBurnPerSecond * dt);
                if (Fuel <= 0f && !fuelEmptyReported)
                {
                    fuelEmptyReported = true;
                    FuelEmpty?.Invoke();
                }
            }
            else if (v.y < -tuning.glideFallSpeed)
            {
                v.y = -tuning.glideFallSpeed;
            }
        }

        rb.linearVelocity = v;
    }

    // ---------------------------------------------------------------- collisions
    void OnCollisionEnter(Collision c) => HandleCollision(c);
    void OnCollisionStay(Collision c) => HandleCollision(c);

    void HandleCollision(Collision c)
    {
        for (int i = 0; i < c.contactCount; i++)
        {
            if (c.GetContact(i).normal.y < 0.6f) continue; // a wall, not a roof top
            groundedThisStep = true;
            groundRoof = c.collider.GetComponentInParent<Roof>();

            // Only count as landing when falling, and not in the first instant after a jump.
            bool falling = rb.linearVelocity.y <= 0.5f;
            if (CurrentState == State.Airborne && falling && Time.time - leftGroundTime > 0.1f)
                Land(Mathf.Abs(c.relativeVelocity.y));
            return;
        }
    }

    // ---------------------------------------------------------------- actions
    void StartRun()
    {
        CurrentState = State.RunUp;
        forwardSpeed = tuning.runSpeed;
    }

    void TryTakeOff()
    {
        float distanceToLine = takeoffLineZ - rb.position.z; // positive = before the line
        if (distanceToLine > tuning.timingBarLead) return;    // far too early: ignore the tap

        float d = Mathf.Abs(distanceToLine);
        TimingRating rating = d <= tuning.perfectZone ? TimingRating.Perfect
                            : d <= tuning.goodZone ? TimingRating.Good
                            : TimingRating.Ok;

        float mult = rating == TimingRating.Perfect ? tuning.perfectTakeoffMultiplier
                   : rating == TimingRating.Good ? tuning.goodTakeoffMultiplier
                   : tuning.okTakeoffMultiplier;

        forwardSpeed = tuning.runSpeed * (rating == TimingRating.Perfect ? tuning.perfectSpeedBonus : 1f);
        LaunchUp(tuning.takeoffVelocity * mult * jumpMultiplier);
        if (rating == TimingRating.Perfect && perfectSparkle) perfectSparkle.Play();
        TookOff?.Invoke(rating, false);
    }

    TimingRating RateLandingTap(float secondsAfterLanding)
    {
        if (secondsAfterLanding <= tuning.perfectLandingWindow) return TimingRating.Perfect;
        if (secondsAfterLanding <= tuning.goodLandingWindow) return TimingRating.Good;
        return TimingRating.Ok;
    }

    void Land(float impactSpeed)
    {
        CurrentState = State.Landed;
        landTime = Time.time;
        if (visual) visual.localScale = landingSquash;
        if (dustPuff) dustPuff.Play();
        Landed?.Invoke(groundRoof, impactSpeed);

        // Tapped just before touching down? Count it.
        if (Time.time - lastTapTime <= tuning.earlyTapBuffer) Bounce(TimingRating.Good);
    }

    void Bounce(TimingRating rating)
    {
        RoofType type = groundRoof != null ? groundRoof.Type : null;
        float heightMult = type != null ? type.bounceHeightMultiplier : 1f;
        float speedMult = type != null ? type.speedMultiplier : 1f;
        float timingMult = rating == TimingRating.Perfect ? tuning.perfectBounceMultiplier
                         : rating == TimingRating.Good ? 1f
                         : tuning.lateBounceMultiplier;

        // Speed is set from the run speed (not stacked), so roof effects never snowball.
        forwardSpeed = Mathf.Clamp(tuning.runSpeed * speedMult, tuning.minSpeed, tuning.maxSpeed);
        LaunchUp(tuning.bounceVelocity * heightMult * timingMult * jumpMultiplier);

        // Perfect Streak: N perfect landings in a row refill the jetpack.
        if (rating == TimingRating.Perfect)
        {
            PerfectStreak++;
            BestPerfectStreak = Mathf.Max(BestPerfectStreak, PerfectStreak);
            if (perfectSparkle) perfectSparkle.Play();
            if (tuning.perfectStreakForRefill > 0 && PerfectStreak % tuning.perfectStreakForRefill == 0)
            {
                Fuel = FuelMax;
                StreakRefill?.Invoke();
            }
        }
        else PerfectStreak = 0;

        TookOff?.Invoke(rating, true);
    }

    void LaunchUp(float upwardSpeed)
    {
        Vector3 v = rb.linearVelocity;
        v.y = upwardSpeed;
        rb.linearVelocity = v;
        CurrentState = State.Airborne;
        leftGroundTime = Time.time;
        lastTapTime = -10f;
    }

    void MissBounce()
    {
        CurrentState = State.Ended;
        MissedBounce?.Invoke();
    }

    /// <summary>Stops the athlete (win or fail). Called by the GameManager.</summary>
    public void StopRun()
    {
        CurrentState = State.Ended;
        IsThrusting = false;
    }

    public void RefillFuel(float seconds) => Fuel = Mathf.Min(FuelMax, Fuel + seconds);

    // ---------------------------------------------------------------- hazards
    /// <summary>A kite string cuts part of the remaining fuel.</summary>
    public void HitKiteString(float fuelFraction)
    {
        if (CurrentState == State.Ended || CurrentState == State.Ready) return;
        Fuel *= 1f - fuelFraction;
        KiteStringHit?.Invoke();
    }

    /// <summary>The boss kite knocks the athlete down: forward speed drops to the minimum.</summary>
    public void HitByBoss()
    {
        if (CurrentState == State.Ended || CurrentState == State.Ready) return;
        forwardSpeed = tuning.minSpeed;
        Vector3 v = rb.linearVelocity;
        v.y = Mathf.Min(v.y, 0f) - 2f;
        rb.linearVelocity = v;
        BossHit?.Invoke();
    }

    /// <summary>Flying into a pigeon flock: lose part of the forward speed and drop a little.</summary>
    public void HitByPigeons(float speedLoss)
    {
        if (CurrentState == State.Ended || CurrentState == State.Ready) return;
        forwardSpeed = Mathf.Max(tuning.minSpeed, forwardSpeed * (1f - speedLoss));
        Vector3 v = rb.linearVelocity;
        v.y = Mathf.Min(v.y, 1f) - 1f;
        rb.linearVelocity = v;
        PigeonHit?.Invoke();
    }

    public int Lane => lane;

    // ---------------------------------------------------------------- visuals
    void UpdateFeedbackVisuals()
    {
        SetFlame(IsThrusting && CurrentState == State.Airborne);

        if (landingRing)
        {
            bool open = CurrentState == State.Landed;
            if (landingRing.gameObject.activeSelf != open) landingRing.gameObject.SetActive(open);
            if (open)
            {
                float t = Mathf.Clamp01((Time.time - landTime) / tuning.landingWindow);
                float s = Mathf.Lerp(ringStartScale, ringEndScale, t);
                landingRing.localScale = Vector3.one * s;
            }
        }

        if (visual)
        {
            visual.localScale = Vector3.Lerp(visual.localScale, Vector3.one, squashRecoverSpeed * Time.deltaTime);
            bool running = CurrentState == State.RunUp;
            float bob = running ? Mathf.Abs(Mathf.Sin(Time.time * runBobSpeed)) * runBobHeight : 0f;
            visual.localPosition = visualBasePos + Vector3.up * bob;
        }

        if (flameSprite)
        {
            bool on = IsThrusting && CurrentState == State.Airborne;
            if (flameSprite.gameObject.activeSelf != on) flameSprite.gameObject.SetActive(on);
            if (on) flameSprite.localScale = Vector3.one * (0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 20f, 0f));
        }
    }

    void SetFlame(bool on)
    {
        if (!jetFlame) return;
        var emission = jetFlame.emission;
        emission.enabled = on;
    }
}
