using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// The one manager that knows the game state (Menu, Playing, Paused, Won, Lost).
/// Builds the selected zone, applies upgrades, tracks distance / coins / stars, decides win or fail,
/// saves progress at the right moments, and turns player events into feedback.
/// Other scripts talk to it through GameManager.Instance (found once, never searched in Update).
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState { Menu, Playing, Paused, Won, Lost }

    public static GameManager Instance { get; private set; }

    [Header("Data")]
    [SerializeField] GameConfig config;

    [Header("Scene references")]
    [SerializeField] PlayerController player;
    [SerializeField] LevelBuilder builder;
    [SerializeField] UIManager ui;
    [SerializeField] CameraFollow cameraFollow;
    [SerializeField] SoundFX sfx;

    [Header("Feedback")]
    [SerializeField] Color perfectColor = new Color(0.95f, 0.66f, 0f);
    [SerializeField] Color goodColor = new Color(0.18f, 0.75f, 0.4f);
    [SerializeField] Color okColor = Color.white;
    [SerializeField] Color warningColor = new Color(0.91f, 0.29f, 0.54f);
    [Tooltip("Camera shake strength per m/s of landing speed.")]
    [SerializeField] float landingShakePerSpeed = 0.03f;
    [SerializeField] float maxLandingShake = 0.4f;
    [SerializeField] float shakeDuration = 0.2f;
    [SerializeField] float failShake = 0.6f;
    [SerializeField] float hitShake = 0.5f;

    [Header("Game feel")]
    [Tooltip("Streaks that rush past the camera at high speed.")]
    [SerializeField] ParticleSystem speedLines;
    [SerializeField] float speedLinesFromSpeed = 11f;
    [Tooltip("Glowing ribbon behind the jetpack while thrusting.")]
    [SerializeField] TrailRenderer jetTrail;
    [Tooltip("Gold sparkle burst where a coin is picked up.")]
    [SerializeField] ParticleSystem coinBurst;
    [Tooltip("Freeze-frame on a PERFECT bounce: time scale and real seconds.")]
    [SerializeField] float hitStopScale = 0.05f;
    [SerializeField] float hitStopSeconds = 0.06f;
    [Tooltip("Perfect landings in a row needed for the coin combo (coins count double).")]
    [SerializeField] int comboStreak = 3;

    public GameConfig Config => config;
    public GameState State { get; private set; } = GameState.Menu;
    public int ZoneIndex { get; private set; }

    LevelData level;
    HUD hud;
    float distance;
    float best;
    int coinsPicked;
    bool newBestAnnounced;
    float nextMilestone;
    float timingBarStartZ, timingBarEndZ;
    // star 3 counters
    int waterTankLandings, kiteStringHits, bossHits, streakRefills, pigeonHits;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        SaveSystem.Load();
        ZoneIndex = Mathf.Clamp(GameSession.SelectedZone, 0, config.zones.Length - 1);
        level = config.zones[ZoneIndex];
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        hud = ui.Hud;
        SettingsUI.ApplyAll();
        LahoreWind.FetchOnce(this);   // online feature: live wind -> coin bonus (works offline too)
        builder.Build(level, player.transform);
        Pickup.MagnetRadius = Economy.ValueOf(config, UpgradeType.CoinMagnet);
        Pickup.MagnetTarget = player.transform;
        player.Init(level);
        player.ApplyUpgrades(
            Economy.ValueOf(config, UpgradeType.JetpackFuel),
            Economy.ValueOf(config, UpgradeType.JumpPower),
            Economy.JetpackTier(config));
        ApplySky();

        best = SaveSystem.Data.bestDistance[ZoneIndex];
        nextMilestone = level.milestoneEvery;

        PlayerTuning t = player.Tuning;
        timingBarStartZ = level.takeoffLineZ - t.timingBarLead;
        timingBarEndZ = level.takeoffLineZ + level.timingBarAfterLine;
        hud.Init(level.zoneName, level.goalDistance, best);
        hud.SetCoins(0);
        hud.ConfigureTimingBar(
            BarPos(level.takeoffLineZ - t.goodZone), BarPos(level.takeoffLineZ + t.goodZone),
            BarPos(level.takeoffLineZ - t.perfectZone), BarPos(level.takeoffLineZ + t.perfectZone));

        player.TookOff += OnTookOff;
        player.Landed += OnLanded;
        player.StreakRefill += OnStreakRefill;
        player.RanOffEdge += OnRanOffEdge;
        player.MissedBounce += OnMissedBounce;
        player.FuelEmpty += OnFuelEmpty;
        player.KiteStringHit += OnKiteStringHit;
        player.BossHit += OnBossHit;
        player.PigeonHit += OnPigeonHit;
        if (builder.Boss) builder.Boss.Warned += () => sfx.Play(SoundFX.Sfx.Warning);

        if (GameSession.AutoStart)
        {
            GameSession.AutoStart = false;
            BeginPlaying();
        }
        else
        {
            State = GameState.Menu;
            player.enabled = false;
            ui.ShowMenu();
            int offline = Economy.CollectOfflineEarnings(config);
            if (offline > 0) ui.ShowOfflineEarnings(offline);
        }
    }

    /// <summary>Gradient sky + matching fog for this zone (deeper colour at the top, hazy horizon).</summary>
    void ApplySky()
    {
        Color.RGBToHSV(level.skyColor, out float h, out float s, out float v);
        Color top = Color.HSVToRGB(h, Mathf.Clamp01(s * 1.25f), v * 0.78f);
        Color horizon = Color.Lerp(level.skyColor, Color.white, 0.5f);
        RenderSettings.fogColor = horizon;
        var cam = Camera.main;
        if (!cam) return;
        cam.backgroundColor = horizon;
        var sky = cam.GetComponent<SkyBackdrop>();
        if (sky) sky.SetColors(top, horizon);
    }

    float BarPos(float z) => Mathf.InverseLerp(timingBarStartZ, timingBarEndZ, z);

    void BeginPlaying()
    {
        State = GameState.Playing;
        player.enabled = true;
        ui.ShowGameplay();
        if (builder.Boss) builder.Boss.SetActive(true);
        if (LahoreWind.BonusPercent > 0) hud.Popup($"LAHORE WIND +{LahoreWind.BonusPercent}% COINS", okColor, 1.2f, 150f);
        if (SaveSystem.Data.showTutorial)
        {
            Time.timeScale = 0f;
            ui.ShowTutorial(() =>
            {
                SaveSystem.Data.showTutorial = false;
                SaveSystem.Save();
                Time.timeScale = 1f;
            });
        }
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.rKey.wasPressedThisFrame && State != GameState.Menu) { Retry(); return; }
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (State == GameState.Playing) Pause();
                else if (State == GameState.Paused) Resume();
            }
        }

        bool thrusting = State == GameState.Playing && player.IsThrusting;
        sfx.SetThrust(thrusting);
        UpdateSpeedFeel(thrusting);
        if (State != GameState.Playing) return;

        distance = Mathf.Max(0f, player.transform.position.z - level.startZ);
        hud.SetDistance(distance);
        hud.SetFuel(player.Fuel / player.FuelMax);

        bool showBar = player.CurrentState == PlayerController.State.Ready || player.CurrentState == PlayerController.State.RunUp;
        hud.SetTimingBarVisible(showBar);
        if (showBar) hud.SetTimingNeedle(BarPos(player.transform.position.z));

        hud.SetCenterMessage(player.CurrentState switch
        {
            PlayerController.State.Ready => "TAP TO START",
            PlayerController.State.RunUp => "TAP AT THE RED LINE!",
            PlayerController.State.Landed => "TAP!",
            _ => ""
        });
        hud.SetHint(player.CurrentState == PlayerController.State.Airborne && distance < 60f
            ? "HOLD to fly  ·  SWIPE to change row" : "");

        if (distance >= nextMilestone && nextMilestone < level.goalDistance)
        {
            hud.Popup($"{nextMilestone:0} m!", okColor, 0.8f, 120f);
            sfx.Play(SoundFX.Sfx.Milestone);
            nextMilestone += level.milestoneEvery;
        }
        if (best > 0f && !newBestAnnounced && distance > best + 0.5f)
        {
            newBestAnnounced = true;
            hud.Popup("NEW BEST!", perfectColor, 1.2f, 200f);
            sfx.Play(SoundFX.Sfx.Milestone, 1.3f);
        }

        if (distance >= level.goalDistance) EndRun(true, "You reached the goal flag!");
        else if (player.transform.position.y < level.killHeight) EndRun(false, "You fell into the gully!");
    }

    // ---------------------------------------------------------------- pause
    public void Pause()
    {
        if (State != GameState.Playing) return;
        State = GameState.Paused;
        Time.timeScale = 0f;
        ui.ShowPause(true);
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        State = GameState.Playing;
        Time.timeScale = 1f;
        ui.ShowPause(false);
    }

    void OnApplicationPause(bool paused)
    {
        // Android may kill a backgrounded app without OnApplicationQuit: save now.
        if (paused)
        {
            SaveSystem.MarkSeenNow();
            if (State == GameState.Playing) Pause();
        }
    }

    void OnApplicationQuit() => SaveSystem.MarkSeenNow();

    // ---------------------------------------------------------------- player events -> feedback
    bool wasThrusting;

    /// <summary>Speed lines, jetpack trail and a camera kick when the jetpack fires.</summary>
    void UpdateSpeedFeel(bool thrusting)
    {
        if (thrusting && !wasThrusting) cameraFollow.Kick(5f);
        wasThrusting = thrusting;
        if (jetTrail) jetTrail.emitting = thrusting;
        if (speedLines)
        {
            float speed = player.ForwardSpeed;
            bool fast = State == GameState.Playing && (thrusting || (speed > speedLinesFromSpeed && player.CurrentState == PlayerController.State.Airborne));
            var em = speedLines.emission;
            em.rateOverTime = fast ? (thrusting ? 90f : 45f) : 0f;
        }
    }

    System.Collections.IEnumerator HitStop()
    {
        if (State != GameState.Playing) yield break;
        Time.timeScale = hitStopScale;
        yield return new WaitForSecondsRealtime(hitStopSeconds);
        if (State == GameState.Playing) Time.timeScale = 1f;
    }

    void OnTookOff(TimingRating rating, bool isBounce)
    {
        cameraFollow.Kick(rating == TimingRating.Perfect ? 8f : isBounce ? 3f : 6f);
        if (rating == TimingRating.Perfect && isBounce)
        {
            StartCoroutine(HitStop());
            if (player.PerfectStreak == comboStreak) hud.Popup("COMBO! COINS x2", perfectColor, 1f, 330f);
        }
        switch (rating)
        {
            case TimingRating.Perfect:
                hud.Sticker(true);
                if (isBounce && player.PerfectStreak > 1) hud.Popup($"x{player.PerfectStreak} STREAK", perfectColor, 0.8f, -140f);
                hud.Flash(new Color(1f, 0.85f, 0.3f, 0.35f));
                sfx.Play(SoundFX.Sfx.Perfect);
                break;
            case TimingRating.Good:
                hud.Sticker(false);
                sfx.Play(SoundFX.Sfx.Jump);
                break;
            default:
                hud.Popup(isBounce ? "LATE" : "OK", okColor, 0.9f);
                sfx.Play(SoundFX.Sfx.Jump, 0.85f);
                break;
        }
    }

    void OnLanded(Roof roof, float impactSpeed)
    {
        cameraFollow.Shake(Mathf.Min(maxLandingShake, impactSpeed * landingShakePerSpeed), shakeDuration);
        sfx.Play(SoundFX.Sfx.Land, Random.Range(0.9f, 1.1f));
        if (roof == null || roof.Type == null) return;
        if (roof.Type.prop == RoofProp.WaterTanks) waterTankLandings++;
        if (roof.Type.announceOnLanding) hud.Popup(roof.Type.displayName, roof.Type.roofColor, 0.7f, -230f);
    }

    void OnStreakRefill()
    {
        streakRefills++;
        hud.Popup("STREAK! FUEL FULL", perfectColor, 0.9f, -230f);
        sfx.Play(SoundFX.Sfx.Fuel, 1.2f);
    }

    void OnRanOffEdge() => hud.Popup("TOO LATE!", warningColor, 1f);
    void OnMissedBounce() => EndRun(false, "You missed the landing tap!");
    void OnFuelEmpty() => ui.ShowFuelPopup();

    void OnKiteStringHit()
    {
        kiteStringHits++;
        hud.Popup("KITE STRING! -30% FUEL", warningColor, 0.9f, -230f);
        hud.Flash(new Color(1f, 0.3f, 0.5f, 0.3f));
        cameraFollow.Shake(hitShake * 0.6f, shakeDuration);
        sfx.Play(SoundFX.Sfx.Hit, 1.3f);
    }

    void OnBossHit()
    {
        bossHits++;
        hud.Popup("PATANG HIT! SPEED LOST", warningColor, 1f, -230f);
        hud.Flash(new Color(1f, 0.2f, 0.2f, 0.45f));
        cameraFollow.Shake(hitShake, shakeDuration * 2f);
        sfx.Play(SoundFX.Sfx.Hit);
        Vibrate();
    }

    void OnPigeonHit()
    {
        pigeonHits++;
        hud.Popup("KABOOTAR! SPEED LOST", warningColor, 0.9f, -230f);
        hud.Flash(new Color(1f, 1f, 1f, 0.35f));
        cameraFollow.Shake(hitShake * 0.5f, shakeDuration);
        sfx.Play(SoundFX.Sfx.Hit, 1.5f);
    }

    /// <summary>Called by a Pickup when the athlete touches it.</summary>
    public void Collect(Pickup pickup)
    {
        if (State != GameState.Playing) return;
        if (pickup.Kind == PickupKind.Coin)
        {
            bool combo = player.PerfectStreak >= comboStreak;
            coinsPicked += Mathf.RoundToInt(pickup.Amount) * (combo ? 2 : 1);
            if (coinBurst)
            {
                var ep = new ParticleSystem.EmitParams { position = pickup.transform.position, applyShapeToPosition = true };
                coinBurst.Emit(ep, combo ? 16 : 9);
            }
            hud.SetCoins(coinsPicked);
            sfx.Play(SoundFX.Sfx.Coin, 1f + Mathf.Repeat(coinsPicked, 5) * 0.05f);
        }
        else
        {
            player.RefillFuel(pickup.Amount);
            hud.Popup("+FUEL", goodColor, 0.9f, -230f);
            sfx.Play(SoundFX.Sfx.Fuel);
        }
    }

    // ---------------------------------------------------------------- end of run
    void EndRun(bool won, string reason)
    {
        if (State != GameState.Playing) return;
        State = won ? GameState.Won : GameState.Lost;
        player.StopRun();
        if (builder.Boss) builder.Boss.SetActive(false);
        hud.SetCenterMessage("");
        hud.SetHint("");
        hud.SetTimingBarVisible(false);

        var save = SaveSystem.Data;
        bool newBest = distance > best + 0.5f;
        if (newBest)
        {
            best = distance;
            save.bestDistance[ZoneIndex] = best;
        }

        // Coins = 0.4 per metre + coins picked up + bonus for a new best (Assignment 2, section 4.1).
        int earned = Mathf.RoundToInt(distance * level.coinsPerMetre) + coinsPicked + (newBest ? level.newBestBonus : 0);
        // Online feature: today's live Lahore wind gives up to +25% (x1 when offline).
        earned = Mathf.RoundToInt(earned * LahoreWind.CoinMultiplier);

        int stars = 0;
        if (won)
        {
            stars = 1;
            if (coinsPicked >= level.coinsForSecondStar) stars++;
            if (ThirdStarEarned()) stars++;
            save.stars[ZoneIndex] = Mathf.Max(save.stars[ZoneIndex], stars);
            if (ZoneIndex + 1 < config.zones.Length) save.unlockedZone = Mathf.Max(save.unlockedZone, ZoneIndex + 1);
        }
        save.totalRuns++;
        Economy.AddCoins(earned); // also saves
        SaveSystem.MarkSeenNow();

        bool hasNext = won && ZoneIndex + 1 < config.zones.Length;
        ui.ShowResult(won, reason, distance, best, newBest, earned, stars, $"Star 2: {level.coinsForSecondStar}+ coins   ·   Star 3: {level.ThirdStarText}", hasNext);
        sfx.Play(won ? SoundFX.Sfx.Win : SoundFX.Sfx.Fail);
        if (!won)
        {
            cameraFollow.Shake(failShake, shakeDuration * 2f);
            Vibrate();
        }
    }

    bool ThirdStarEarned() => level.thirdStarRule switch
    {
        StarRule.PerfectStreak => player.BestPerfectStreak >= level.thirdStarTarget,
        StarRule.WaterTankLandings => waterTankLandings >= level.thirdStarTarget,
        StarRule.NoKiteStringHits => kiteStringHits == 0,
        StarRule.PerfectStreakRefills => streakRefills >= level.thirdStarTarget,
        StarRule.NoBossHits => bossHits == 0,
        StarRule.NoPigeonHits => pigeonHits == 0,
        _ => false
    };

    /// <summary>Mock rewarded ad finished: give the same coins again.</summary>
    public void GiveAdReward(int coins) => Economy.AddCoins(coins);

    void Vibrate()
    {
#if UNITY_ANDROID || UNITY_IOS
        if (SaveSystem.Data.vibration) Handheld.Vibrate();
#endif
    }

    // ---------------------------------------------------------------- navigation (scene reloads)
    public void PlayZone(int zone)
    {
        GameSession.SelectedZone = zone;
        GameSession.AutoStart = true;
        Reload();
    }

    public void Retry() => PlayZone(ZoneIndex);

    public void NextZoneOrMenu()
    {
        if (ZoneIndex + 1 < config.zones.Length) PlayZone(ZoneIndex + 1);
        else GoToMenu();
    }

    public void GoToMenu()
    {
        GameSession.AutoStart = false;
        Reload();
    }

    void Reload()
    {
        Time.timeScale = 1f; // never load a scene while paused
        SaveSystem.Save();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    [ContextMenu("Delete all saved progress")]
    void ResetSave()
    {
        SaveSystem.DeleteAll();
        Debug.Log("Chhat Hopper: saved progress deleted.");
    }
}
