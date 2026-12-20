using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Menu: Chhat Hopper > Build Game Scene.
/// Creates every data asset that is missing (roof types, tuning, upgrades, the 5 zones, game config),
/// the AudioMixer, the TextMeshPro font, and builds the game scene: player, camera, managers and the full UI.
/// Running it again rebuilds the scene but keeps your tuned data assets.
/// </summary>
public static class ChhatHopperSetup
{
    const string Root = ChhatHopperAssets.Root;
    const string DataDir = Root + "/Data";
    const string ZoneDir = DataDir + "/Zones";
    const string MatDir = Root + "/Materials";
    const string SceneDir = Root + "/Scenes";
    public const string ScenePath = SceneDir + "/ChhatHopper.unity";

    static readonly Color SkyBlue = Hex("6EC6FF");
    static readonly Color KitePink = Hex("E84A8A");
    static readonly Color Marigold = Hex("F2A900");
    static readonly Color TruckGreen = Hex("2E8B57");
    static readonly Color TinGrey = Hex("9DB4C0");

    [MenuItem("Chhat Hopper/Build Game Scene", priority = 0)]
    public static void Build()
    {
        foreach (var dir in new[] { Root, DataDir, ZoneDir, MatDir, SceneDir }) Directory.CreateDirectory(dir);
        if (!ChhatHopperAssets.EnsureTmpEssentials())
        {
            Debug.LogWarning("Chhat Hopper: TextMeshPro essentials are being imported. Run 'Build Game Scene' again when the import finishes.");
            return;
        }
        ChhatHopperAssets.ImportSprites(ChhatHopperAssets.UISpriteDir, false);
        ChhatHopperAssets.ImportSprites(ChhatHopperAssets.PropDir, true);
        if (Directory.Exists(Root + "/UI/Backgrounds")) ChhatHopperAssets.ImportSprites(Root + "/UI/Backgrounds", false);

        // New scene FIRST: opening a scene unloads unused assets, which would break references loaded before it.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- data assets
        var plain = RoofAsset("Roof_Plain", "Plain Roof", Hex("E0B07A"), RoofProp.None, 1f, 1f, false, false);
        var tin = RoofAsset("Roof_Tin", "Tin Roof - FAST", TinGrey, RoofProp.TinSheets, 0.85f, 1.2f, false, true);
        var tank = RoofAsset("Roof_WaterTank", "Water Tank - HIGH", Hex("4A5A66"), RoofProp.WaterTanks, 1.6f, 0.85f, false, true);
        var cloth = RoofAsset("Roof_Clothesline", "Clothesline - SAFE", KitePink, RoofProp.Clothesline, 1f, 0.7f, true, true);
        var tuning = LoadOrCreate<PlayerTuning>(DataDir + "/PlayerTuning.asset", _ => { });
        var config = BuildConfig(plain, tin, tank, cloth, false);

        var font = ChhatHopperAssets.Font(out var outlineMat);
        var mixer = ChhatHopperAssets.Mixer(out var musicGroup, out var sfxGroup);

        // ---------- materials
        var litShader = Shader.Find("Universal Render Pipeline/Lit");
        var baseMat = MatAsset("M_GreyboxBase", litShader, Color.white);
        var particleMat = ParticleMaterial();

        // ---------- lighting
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Color.Lerp(SkyBlue, Color.white, 0.45f);
        RenderSettings.fogStartDistance = 55f;
        RenderSettings.fogEndDistance = 160f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(SkyBlue, Color.white, 0.3f);
        RenderSettings.ambientEquatorColor = new Color(0.75f, 0.7f, 0.65f);
        RenderSettings.ambientGroundColor = new Color(0.45f, 0.38f, 0.32f);

        BuildPostProcessing();
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.95f, 0.85f);
        sun.intensity = 1.45f;
        sun.shadowStrength = 0.75f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

        // ---------- managers
        var input = new GameObject("Input").AddComponent<InputReader>();
        var sfx = new GameObject("SoundFX").AddComponent<SoundFX>();
        Wire(sfx, ("mixer", mixer), ("musicGroup", musicGroup), ("sfxGroup", sfxGroup));
        var builder = new GameObject("LevelBuilder").AddComponent<LevelBuilder>();
        WireLevelBuilder(builder, baseMat);

        var player = BuildPlayer(tuning, input, litShader, particleMat);
        var cam = BuildCamera(player.transform);
        var ui = ChhatHopperUI.Build(font, outlineMat);

        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        Wire(gm, ("config", config), ("player", player), ("builder", builder), ("ui", ui), ("cameraFollow", cam), ("sfx", sfx));
        BuildFeelEffects(gm, player, cam, particleMat);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        ConfigurePlayerSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Chhat Hopper: game scene built at " + ScenePath);
    }

    [MenuItem("Chhat Hopper/Regenerate the 10 Zones", priority = 20)]
    public static void RegenerateZones()
    {
        var plain = AssetDatabase.LoadAssetAtPath<RoofType>(DataDir + "/Roof_Plain.asset");
        var tin = AssetDatabase.LoadAssetAtPath<RoofType>(DataDir + "/Roof_Tin.asset");
        var tank = AssetDatabase.LoadAssetAtPath<RoofType>(DataDir + "/Roof_WaterTank.asset");
        var cloth = AssetDatabase.LoadAssetAtPath<RoofType>(DataDir + "/Roof_Clothesline.asset");
        BuildConfig(plain, tin, tank, cloth, true);
        AssetDatabase.SaveAssets();
        Debug.Log("Chhat Hopper: zones regenerated.");
    }

    [MenuItem("Chhat Hopper/Delete Saved Progress", priority = 40)]
    public static void DeleteSave()
    {
        SaveSystem.DeleteAll();
        Debug.Log("Chhat Hopper: saved progress deleted (coins, upgrades, zones, settings).");
    }

    /// <summary>
    /// Turns the Game tab into the Device Simulator (a phone frame with touch input), exactly like choosing
    /// "Simulator" in the Game / Simulator switch at the top left of the Game view.
    /// </summary>
    [MenuItem("Chhat Hopper/Open Phone Simulator", priority = 60)]
    public static void OpenSimulator()
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        var editorAsm = typeof(Editor).Assembly;
        var playModeView = editorAsm.GetType("UnityEditor.PlayModeView");
        var gameViewType = editorAsm.GetType("UnityEditor.GameView");
        var simType = System.Type.GetType("UnityEditor.DeviceSimulation.SimulatorWindow, UnityEditor.DeviceSimulatorModule");
        var swap = playModeView?.GetMethod("SwapMainWindow", flags);

        // Close stray floating simulator windows first, so play mode uses the docked one.
        foreach (var w in Resources.FindObjectsOfTypeAll<EditorWindow>())
            if (simType != null && w.GetType() == simType && w.docked == false) w.Close();

        var gameViews = gameViewType != null ? Resources.FindObjectsOfTypeAll(gameViewType) : new Object[0];
        if (gameViews.Length > 0 && swap != null && simType != null)
        {
            swap.Invoke(gameViews[0], new object[] { simType });
            Debug.Log("Chhat Hopper: Game tab switched to the phone Simulator. Pick a phone from the device list at the top of the tab.");
        }
        else if (!EditorApplication.ExecuteMenuItem("Window/General/Device Simulator"))
            Debug.LogWarning("Chhat Hopper: open it from the Game view's 'Game / Simulator' switch at the top left.");
    }

    [MenuItem("Chhat Hopper/Build Windows (.exe)", priority = 80)]
    public static void BuildWindows()
    {
        string path = "Builds/Windows/ChhatHopper.exe";
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, path, BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log($"Chhat Hopper: Windows build {report.summary.result} -> {Path.GetFullPath(path)} ({report.summary.totalSize / (1024 * 1024)} MB)");
    }

    [MenuItem("Chhat Hopper/Build Android (.apk)", priority = 81)]
    public static void BuildAndroid()
    {
        ConfigurePlayerSettings();
        var t = NamedBuildTarget.Android;
        PlayerSettings.SetApplicationIdentifier(t, "com.zakria.chhathopper");
        PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;   // every Android phone; x86-64 is no longer supported by Unity 6.3
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        EditorUserBuildSettings.buildAppBundle = false;     // a plain .apk that installs by tapping it
        PlayerSettings.Android.useCustomKeystore = false;   // debug-signed: fine for sideloading and the demo
        string path = "Builds/Android/ChhatHopper.apk";
        Directory.CreateDirectory("Builds/Android");
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, path, BuildTarget.Android, BuildOptions.None);
        Debug.Log($"Chhat Hopper: Android build {report.summary.result} -> {Path.GetFullPath(path)} ({report.summary.totalSize / (1024 * 1024)} MB)");
    }

    [MenuItem("Chhat Hopper/Build WebGL", priority = 82)]
    public static void BuildWebGL()
    {
        ConfigurePlayerSettings();
        // Gzip + decompression fallback: runs from any web host (itch.io, GitHub Pages, a USB stick with a local server).
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.memorySize = 512;
        PlayerSettings.defaultWebScreenWidth = 540;
        PlayerSettings.defaultWebScreenHeight = 960;
        string path = "Builds/WebGL";
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, path, BuildTarget.WebGL, BuildOptions.None);
        Debug.Log($"Chhat Hopper: WebGL build {report.summary.result} -> {Path.GetFullPath(path)} ({report.summary.totalSize / (1024 * 1024)} MB)");
    }

    /// <summary>Diagnostic APK (64-bit only, C# file and line numbers in errors) for reading crashes with adb logcat.</summary>
    public static void BuildAndroidDiagnostic()
    {
        var t = NamedBuildTarget.Android;
        var arch = PlayerSettings.Android.targetArchitectures;
        var trace = PlayerSettings.GetIl2CppStacktraceInformation(t);
        try
        {
            ConfigurePlayerSettings();
            PlayerSettings.SetApplicationIdentifier(t, "com.zakria.chhathopper");
            PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetIl2CppStacktraceInformation(t, Il2CppStacktraceInformation.MethodFileLineNumber);
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, System.Environment.GetEnvironmentVariable("CHHAT_DIAG_OUT") ?? "Builds/Android/ChhatHopper_diag.apk", BuildTarget.Android, BuildOptions.None);
            Debug.Log($"Chhat Hopper: Android DIAG build {report.summary.result}");
        }
        finally
        {
            PlayerSettings.Android.targetArchitectures = arch;
            PlayerSettings.SetIl2CppStacktraceInformation(t, trace);
        }
    }

    /// <summary>Batch mode entry: Unity.exe -batchmode -projectPath ... -executeMethod ChhatHopperSetup.BatchBuild -targets=scene,windows,android,webgl</summary>
    public static void BatchBuild()
    {
        string targets = "scene,windows,android,webgl";
        foreach (var arg in System.Environment.GetCommandLineArgs())
            if (arg.StartsWith("-targets=")) targets = arg.Substring("-targets=".Length);
        var list = new List<string>(targets.Split(','));
        if (list.Contains("zones")) RegenerateZones();
        if (list.Contains("scene")) Build();
        // Android FIRST: an APK built after a WebGL/Windows build in the same Unity session came out broken
        // (post-processing failed every frame on the phone, so only the splash showed). Safest of all: build it alone.
        if (list.Contains("android")) BuildAndroid();
        if (list.Contains("windows")) BuildWindows();
        if (list.Contains("webgl")) BuildWebGL();
        if (list.Contains("webgldev")) BuildWebGLDev();
        if (list.Contains("androiddiag")) BuildAndroidDiagnostic();
    }

    /// <summary>A test-only WebGL build with the CHHAT_DEV cheats (F9), written next to the project, not into Builds/.</summary>
    public static void BuildWebGLDev()
    {
        var t = NamedBuildTarget.WebGL;
        string old = PlayerSettings.GetScriptingDefineSymbols(t);
        PlayerSettings.SetScriptingDefineSymbols(t, "CHHAT_DEV");
        try
        {
            ConfigurePlayerSettings();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.memorySize = 512;
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, System.Environment.GetEnvironmentVariable("CHHAT_DEV_OUT") ?? "Builds/_DevTest_WebGL", BuildTarget.WebGL, BuildOptions.Development);
            Debug.Log($"Chhat Hopper: WebGL DEV build {report.summary.result}");
        }
        finally { PlayerSettings.SetScriptingDefineSymbols(t, old); }
    }

    // =====================================================================================  data
    static GameConfig BuildConfig(RoofType plain, RoofType tin, RoofType tank, RoofType cloth, bool forceZones)
    {
        // Upgrades (Assignment 2, section 4.1: cost = base x 1.5^level).
        var jump = LoadOrCreate<UpgradeData>(DataDir + "/Upgrade_JumpPower.asset", u =>
        {
            u.type = UpgradeType.JumpPower; u.displayName = "Jump Power"; u.descriptionFormat = "Jump x{0:0.00} > x{1:0.00}";
            u.baseCost = 120; u.costGrowth = 1.5f; u.baseValue = 1f; u.valuePerLevel = 0.06f; u.maxLevel = 10;
        });
        var fuel = LoadOrCreate<UpgradeData>(DataDir + "/Upgrade_JetpackFuel.asset", u =>
        {
            u.type = UpgradeType.JetpackFuel; u.displayName = "Jetpack Fuel"; u.descriptionFormat = "Fuel +{0:0.0}s > +{1:0.0}s";
            u.baseCost = 100; u.costGrowth = 1.5f; u.baseValue = 0f; u.valuePerLevel = 0.4f; u.maxLevel = 10;
        });
        var offline = LoadOrCreate<UpgradeData>(DataDir + "/Upgrade_OfflineEarnings.asset", u =>
        {
            u.type = UpgradeType.OfflineEarnings; u.displayName = "Offline Earnings"; u.descriptionFormat = "{0:0} > {1:0} coins/min";
            u.baseCost = 100; u.costGrowth = 1.5f; u.baseValue = 0f; u.valuePerLevel = 5f; u.maxLevel = 10;
        });
        var magnet = LoadOrCreate<UpgradeData>(DataDir + "/Upgrade_CoinMagnet.asset", u =>
        {
            u.type = UpgradeType.CoinMagnet; u.displayName = "Coin Magnet"; u.descriptionFormat = "Pulls coins {0:0.0} m > {1:0.0} m";
            u.baseCost = 150; u.costGrowth = 1.5f; u.baseValue = 0f; u.valuePerLevel = 0.6f; u.maxLevel = 10;
        });

        var specs = ChhatHopperZones.Specs();
        var zones = new LevelData[specs.Length];
        for (int i = 0; i < specs.Length; i++)
        {
            string path = $"{ZoneDir}/Zone{i + 1}.asset";
            var spec = specs[i];
            zones[i] = LoadOrCreate<LevelData>(path, l => ChhatHopperZones.Fill(l, spec, plain, tin, tank, cloth));
            if (forceZones)
            {
                ChhatHopperZones.Fill(zones[i], spec, plain, tin, tank, cloth);
                EditorUtility.SetDirty(zones[i]);
            }
        }

        var config = LoadOrCreate<GameConfig>(DataDir + "/GameConfig.asset", _ => { });
        config.zones = zones;
        config.upgrades = new[] { jump, fuel, offline, magnet };
        config.jetpackTierLevels = new[] { 3, 6, 9 };   // three visible jetpack evolutions
        EditorUtility.SetDirty(config);
        return config;
    }

    static void WireLevelBuilder(LevelBuilder builder, Material baseMat)
    {
        var wallMat = MatAsset("M_HaveliWall", Shader.Find("Universal Render Pipeline/Lit"), Color.white);
        wallMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(MatDir + "/T_HaveliWall.png"));
        wallMat.SetFloat("_Smoothness", 0.05f);
        wallMat.enableInstancing = true;
        Wire(builder, ("wallMaterial", wallMat));
        Sprite P(string n) => ChhatHopperAssets.Prop(n);
        Wire(builder,
            ("baseMaterial", baseMat), ("spriteMaterial", ChhatHopperAssets.SpriteMaterial()), ("lineMaterial", ChhatHopperAssets.LineMaterial()),
            ("coinSprite", P("coin")), ("fuelSprite", P("fuel_can")), ("milestoneFlagSprite", P("milestone_flag")),
            ("goalFlagSprite", P("goal_flag")), ("bossKiteSprite", P("kite_boss")), ("warningSprite", P("landing_ring")),
            ("pigeonSprite", P("pigeon_standing")), ("cloudSprite", P("clouds")), ("birdsSprite", P("birds_far")),
            ("flyingPigeonSprite", P("pigeon_flying")), ("bossAnimator", ChhatHopperAnimation.BossController()));
        WireArray(builder, "waterTankSprites", P("tank_l"), P("tank_m"), P("tank_stand"));
        WireArray(builder, "tinRoofPropSprites", P("ac_unit"), P("satellite_dish"));
        WireArray(builder, "plainRoofPropSprites", P("flag_pakistan"), P("bunting"), P("satellite_dish"));
        WireArray(builder, "wallDecalSprites", P("truck_art_panel"), P("floral_motif"));
        WireArray(builder, "foodStreetRoofSprites", P("food_stall"), P("wall_decor"), P("bunting"));
        WireArray(builder, "skylineSprites", P("haveli_a"), P("haveli_b"), P("building_wall"), P("rooftop_module"));
        WireArray(builder, "fortSprites", P("fort_gate"), P("fort_gate"), P("haveli_a"));
        WireArray(builder, "kiteSprites", P("kite_pink"), P("kite_yellow"), P("kite_green"), P("kite_blue"), P("kite_orange"));
    }

    // =====================================================================================  player
    static PlayerController BuildPlayer(PlayerTuning tuning, InputReader input, Shader lit, Material particleMat)
    {
        var go = new GameObject("Player");
        go.transform.position = new Vector3(0f, 0.1f, 1f);

        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        var capsule = go.AddComponent<CapsuleCollider>();
        capsule.center = new Vector3(0f, 1.05f, 0f);
        capsule.height = 2.1f;
        capsule.radius = 0.35f;
        var noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(MatDir + "/PM_NoFriction.asset");
        if (noFriction == null)
        {
            noFriction = new PhysicsMaterial("NoFriction")
            {
                dynamicFriction = 0f, staticFriction = 0f, bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum
            };
            AssetDatabase.CreateAsset(noFriction, MatDir + "/PM_NoFriction.asset");
        }
        capsule.sharedMaterial = noFriction;

        // The low-poly 3D athlete made in Blender (1.2k triangles, one palette material), animated by PlayerRig3D.
        //   Player > Visual (landing squash) > Body (PlayerRig3D: bob, lean, flip) > Model > Hips > joints
        var spriteMat = ChhatHopperAssets.SpriteMaterial();
        var visual = new GameObject("Visual").transform;
        visual.SetParent(go.transform, false);
        var bodyT = new GameObject("Body").transform;
        bodyT.SetParent(visual, false);
        var athlete = ChhatHopperAthlete.Build(bodyT, lit, 2.05f);
        var tier0 = athlete.jetpacks[0].transform;
        var tier1 = athlete.jetpacks[1];
        var tier2 = athlete.jetpacks[2];
        var tier3 = athlete.jetpacks[3];

        // Flame sprite under the jetpack nozzles (always faces the camera).
        var flame = SpritePart(athlete.chest, "FlameSprite", ChhatHopperAssets.Prop("jetpack_flame"), athlete.jetpackLocal + new Vector3(0f, -0.62f, 0f), 0.75f, spriteMat, Color.white, true, 3);
        flame.SetActive(false);

        var playerRig = bodyT.gameObject.AddComponent<PlayerRig3D>();

        // Soft shadow on the roof below (sprites cast no real shadow).
        var shadowGo = new GameObject("BlobShadow");
        shadowGo.transform.SetParent(go.transform, false);
        var shadowSr = shadowGo.AddComponent<SpriteRenderer>();
        shadowSr.sprite = ChhatHopperAssets.Prop("blob_shadow");
        shadowSr.sharedMaterial = spriteMat;
        shadowSr.sortingOrder = -5;
        var blob = go.AddComponent<BlobShadow>();
        Wire(blob, ("target", go.transform), ("shadow", shadowSr));

        var ring = SpritePart(go.transform, "LandingRing", ChhatHopperAssets.Prop("landing_ring"), new Vector3(0f, 0.25f, 0f), 0.6f, spriteMat, Color.white);

        var flameFx = Particles("JetFlame", go.transform, new Vector3(0f, 0.85f, -0.3f), Quaternion.Euler(90f, 0f, 0f), particleMat,
            lifetime: 0.25f, speed: 6f, size: 0.35f, rate: 70f, burst: 0, loop: true, coneAngle: 10f,
            colors: new[] { new Color(1f, 0.95f, 0.5f), new Color(1f, 0.55f, 0.1f), new Color(0.8f, 0.1f, 0.05f) });
        var dust = Particles("DustPuff", go.transform, new Vector3(0f, 0.1f, 0f), Quaternion.Euler(-90f, 0f, 0f), particleMat,
            lifetime: 0.5f, speed: 3f, size: 0.6f, rate: 0f, burst: 16, loop: false, coneAngle: 80f,
            colors: new[] { new Color(0.9f, 0.8f, 0.65f), new Color(0.8f, 0.7f, 0.55f), new Color(0.7f, 0.6f, 0.5f) });
        var sparkle = Particles("PerfectSparkle", go.transform, new Vector3(0f, 1.1f, 0f), Quaternion.Euler(-90f, 0f, 0f), particleMat,
            lifetime: 0.6f, speed: 5f, size: 0.25f, rate: 0f, burst: 24, loop: false, coneAngle: 180f,
            colors: new[] { Color.white, new Color(1f, 0.85f, 0.2f), Marigold });

        var pc = go.AddComponent<PlayerController>();
        Wire(pc, ("tuning", tuning), ("input", input), ("jetFlame", flameFx), ("dustPuff", dust),
                 ("perfectSparkle", sparkle), ("landingRing", ring.transform), ("visual", visual), ("flameSprite", flame.transform));
        WireArray(pc, "jetpackTiers", tier0.gameObject, tier1, tier2, tier3);
        Wire(playerRig, ("player", pc), ("body", rb), ("hips", athlete.hips), ("chest", athlete.chest), ("head", athlete.head),
             ("upperArmL", athlete.upperArmL), ("upperArmR", athlete.upperArmR), ("forearmL", athlete.forearmL), ("forearmR", athlete.forearmR),
             ("thighL", athlete.thighL), ("thighR", athlete.thighR), ("shinL", athlete.shinL), ("shinR", athlete.shinR));
        var so = new SerializedObject(pc);
        so.FindProperty("ringStartScale").floatValue = 0.9f;
        so.FindProperty("ringEndScale").floatValue = 0.4f;
        so.FindProperty("runBobHeight").floatValue = 0f; // the rig animates the run now
        so.FindProperty("landingSquash").vector3Value = Vector3.one; // the rig's springs squash the body
        so.ApplyModifiedPropertiesWithoutUndo();
        return pc;
    }

    static GameObject SpritePart(Transform parent, string name, Sprite sprite, Vector3 localPos, float height, Material mat, Color color, bool billboard = true, int order = 0)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = mat;
        sr.color = color;
        sr.sortingOrder = order;
        if (sprite && height > 0f) go.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
        if (billboard) go.AddComponent<Billboard>();
        return go;
    }

    static CameraFollow BuildCamera(Transform target)
    {
        var go = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = SkyBlue;
        cam.fieldOfView = 62f;
        cam.farClipPlane = 300f;
        go.AddComponent<AudioListener>();
        // Better image: post-processing (bloom, colour grading, vignette) and SMAA anti-aliasing.
        var data = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = UnityEngine.Rendering.Universal.AntialiasingQuality.High;
        var sky = go.AddComponent<SkyBackdrop>();
        Wire(sky, ("spriteMaterial", ChhatHopperAssets.SpriteMaterial()));
        go.transform.position = target.position + new Vector3(0f, 6f, -11f);
        go.transform.LookAt(target.position + new Vector3(0f, 1f, 9f));
        // Cinemachine: the Brain on the real camera, a CinemachineCamera that follows and looks,
        // an Impulse Listener for shake. CameraFollow (on its own object) feeds it targets, lens and impulses.
        var brain = go.AddComponent<Unity.Cinemachine.CinemachineBrain>();
        brain.UpdateMethod = Unity.Cinemachine.CinemachineBrain.UpdateMethods.LateUpdate;

        var rig = new GameObject("CameraRig");
        var followT = new GameObject("CamFollowTarget").transform;
        followT.SetParent(rig.transform, false);
        var lookT = new GameObject("CamLookTarget").transform;
        lookT.SetParent(rig.transform, false);
        followT.position = target.position;
        lookT.position = target.position + new Vector3(0f, 1f, 9f);

        var vcamGo = new GameObject("CM PlayerCam");
        vcamGo.transform.SetPositionAndRotation(go.transform.position, go.transform.rotation);
        var vcam = vcamGo.AddComponent<Unity.Cinemachine.CinemachineCamera>();
        vcam.Follow = followT;
        vcam.LookAt = lookT;
        var lens = vcam.Lens;
        lens.FieldOfView = 62f;
        lens.FarClipPlane = 300f;
        lens.NearClipPlane = 0.3f;
        vcam.Lens = lens;
        var body = vcamGo.AddComponent<Unity.Cinemachine.CinemachineFollow>();
        body.FollowOffset = new Vector3(0f, 6f, -11f);
        var ts = body.TrackerSettings;
        ts.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
        ts.PositionDamping = new Vector3(0.25f, 0.35f, 0.08f);
        body.TrackerSettings = ts;
        vcamGo.AddComponent<Unity.Cinemachine.CinemachineHardLookAt>();
        var listener = vcamGo.AddComponent<Unity.Cinemachine.CinemachineImpulseListener>();
        listener.Gain = 1f;
        listener.Use2DDistance = false;

        var impulse = rig.AddComponent<Unity.Cinemachine.CinemachineImpulseSource>();
        impulse.ImpulseDefinition.ImpulseType = Unity.Cinemachine.CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        impulse.ImpulseDefinition.ImpulseShape = Unity.Cinemachine.CinemachineImpulseDefinition.ImpulseShapes.Rumble;
        impulse.ImpulseDefinition.ImpulseDuration = 0.25f;

        var follow = rig.AddComponent<CameraFollow>();
        Wire(follow, ("target", target), ("vcam", vcam), ("impulse", impulse), ("followTarget", followT), ("lookTarget", lookT));
        var so = new SerializedObject(follow);
        so.FindProperty("lookAhead").floatValue = 9f;
        so.FindProperty("sideFollow").floatValue = 0.55f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return follow;
    }

    /// <summary>Portrait phone settings (Android target), plus a portrait window for the Windows build.</summary>
    static void ConfigurePlayerSettings()
    {
        PlayerSettings.productName = "Chhat Hopper";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;
        PlayerSettings.runInBackground = false;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 540;
        PlayerSettings.defaultScreenHeight = 960;
        PlayerSettings.resizableWindow = true;
        // Web: our portrait template (Assets/WebGLTemplates/ChhatPortrait) fits a 9:16 canvas to the browser.
        PlayerSettings.WebGL.template = "PROJECT:ChhatPortrait";
        PlayerSettings.defaultWebScreenWidth = 540;
        PlayerSettings.defaultWebScreenHeight = 960;
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(ChhatHopperAssets.UISpriteDir + "/icon_kite.png");
        if (icon) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
    }

    /// <summary>Speed lines on the camera, a glowing jetpack trail and a coin sparkle burst.</summary>
    static void BuildFeelEffects(GameManager gm, PlayerController player, CameraFollow cam, Material particleMat)
    {
        // Speed lines: streaks from a ring in front of the camera rushing past it (local space, so they follow).
        var lines = Particles("SpeedLines", GameObject.FindWithTag("MainCamera").transform, new Vector3(0f, 0f, 16f), Quaternion.Euler(0f, 180f, 0f), particleMat,
            lifetime: 0.35f, speed: 45f, size: 0.07f, rate: 0f, burst: 0, loop: true, coneAngle: 0f,
            colors: new[] { new Color(1f, 1f, 1f, 0.55f), new Color(1f, 0.95f, 0.85f, 0.45f), new Color(1f, 1f, 1f, 0f) });
        var main = lines.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.playOnAwake = true;
        var shape = lines.shape;
        shape.shapeType = ParticleSystemShapeType.Cone; // a straight tube: streaks fly along the cone axis, towards the camera
        shape.angle = 0f;
        shape.radius = 7f;
        shape.radiusThickness = 0.3f; // only the outer ring: the centre of the screen stays clear
        var r = lines.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.lengthScale = 6f;
        r.velocityScale = 0.04f;

        // Jetpack trail.
        var trailGo = new GameObject("JetTrail");
        trailGo.transform.SetParent(player.transform, false);
        trailGo.transform.localPosition = new Vector3(0f, 0.9f, -0.3f);
        var trail = trailGo.AddComponent<TrailRenderer>();
        trail.time = 0.4f;
        trail.minVertexDistance = 0.1f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(1f, 0f));
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.3f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.5f), 1f) },
                  new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = g;
        trail.sharedMaterial = particleMat;
        trail.emitting = false;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Coin sparkle burst (one system; GameManager emits at each pickup position).
        var burst = Particles("CoinBurst", gm.transform, Vector3.zero, Quaternion.identity, particleMat,
            lifetime: 0.45f, speed: 4.5f, size: 0.22f, rate: 0f, burst: 0, loop: false, coneAngle: 180f,
            colors: new[] { Color.white, new Color(1f, 0.85f, 0.25f), new Color(1f, 0.6f, 0.1f) });
        var bm = burst.main;
        bm.maxParticles = 400;
        bm.gravityModifier = 0.6f;
        var bs = burst.shape;
        bs.radius = 0.2f;

        Wire(gm, ("speedLines", lines), ("jetTrail", trail), ("coinBurst", burst));
    }

    /// <summary>Global post-processing: warm festive grade, soft bloom on gold and kites, a light vignette.</summary>
    static void BuildPostProcessing()
    {
        string path = DataDir + "/PP_ChhatHopper.asset";
        var profile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var bloom = profile.Add<UnityEngine.Rendering.Universal.Bloom>(true);
            bloom.intensity.Override(0.7f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.65f);
            var color = profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true);
            color.postExposure.Override(0.15f);
            color.contrast.Override(14f);
            color.saturation.Override(18f);
            var vignette = profile.Add<UnityEngine.Rendering.Universal.Vignette>(true);
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.45f);
            var tone = profile.Add<UnityEngine.Rendering.Universal.Tonemapping>(true);
            tone.mode.Override(UnityEngine.Rendering.Universal.TonemappingMode.Neutral);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }
        var vol = new GameObject("Global Volume").AddComponent<UnityEngine.Rendering.Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = profile;
    }

    // =====================================================================================  helpers
    static GameObject Part(PrimitiveType type, Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static ParticleSystem Particles(string name, Transform parent, Vector3 localPos, Quaternion localRot, Material mat,
        float lifetime, float speed, float size, float rate, int burst, bool loop, float coneAngle, Color[] colors)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = loop ? 1f : 0.2f;
        main.loop = loop;
        main.playOnAwake = loop;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size);
        main.startColor = colors[0];
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;

        var emission = ps.emission;
        emission.rateOverTime = rate;
        emission.SetBursts(burst > 0 ? new[] { new ParticleSystem.Burst(0f, (short)burst) } : new ParticleSystem.Burst[0]);

        var shape = ps.shape;
        shape.shapeType = coneAngle >= 180f ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Cone;
        shape.angle = Mathf.Min(coneAngle, 89f);
        shape.radius = 0.1f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(colors[0], 0f), new GradientColorKey(colors[1], 0.5f), new GradientColorKey(colors[2], 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        return ps;
    }

    static Material ParticleMaterial()
    {
        string path = MatDir + "/M_Particle.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        string texPath = MatDir + "/T_SoftCircle.png";
        if (!File.Exists(texPath))
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texPath);
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static Material MatAsset(string name, Shader shader, Color color)
    {
        string path = $"{MatDir}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = color;
        mat.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static RoofType RoofAsset(string file, string display, Color color, RoofProp prop, float height, float speed, bool soft, bool announce)
        => LoadOrCreate<RoofType>($"{DataDir}/{file}.asset", r =>
        {
            r.displayName = display; r.roofColor = color; r.prop = prop;
            r.bounceHeightMultiplier = height; r.speedMultiplier = speed; r.softCatch = soft; r.announceOnLanding = announce;
        });

    /// <summary>Loads an existing asset (keeps your tuning) or creates and fills a new one.</summary>
    static T LoadOrCreate<T>(string path, System.Action<T> fill) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        fill(asset);
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    public static void Wire(Object target, params (string field, Object value)[] refs)
    {
        var so = new SerializedObject(target);
        foreach (var (field, value) in refs)
        {
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"{target.GetType().Name} has no field '{field}'"); continue; }
            prop.objectReferenceValue = value;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void WireArray(Object target, string field, params Object[] values)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null) { Debug.LogError($"{target.GetType().Name} has no field '{field}'"); return; }
        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        return c;
    }
}
