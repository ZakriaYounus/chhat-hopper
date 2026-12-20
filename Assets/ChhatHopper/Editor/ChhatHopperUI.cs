using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Builds the whole portrait UI (1080 x 1920) from the sliced UI atlas. Atlas panels keep their painted art;
/// live TextMeshPro text, sliders, toggles and buttons are laid exactly over the baked placeholders using
/// the atlas positions recorded by the slicer (Art/Source/Slicer/ui_meta.json).
/// </summary>
public static class ChhatHopperUI
{
    [Serializable] class MetaItem { public string name; public float x, y, w, h; }
    [Serializable] class MetaList { public MetaItem[] items; }

    static readonly Color Purple = new Color(0.36f, 0.18f, 0.47f);
    static readonly Color DarkPurple = new Color(0.16f, 0.07f, 0.22f);
    static readonly Color Marigold = new Color32(0xF2, 0xA9, 0x00, 0xFF);
    static readonly Color Green = new Color32(0x3E, 0xA8, 0x2A, 0xFF);
    static readonly Color Orange = new Color32(0xF0, 0x6A, 0x12, 0xFF);
    static readonly Color KitePink = new Color32(0xE8, 0x4A, 0x8A, 0xFF);
    static readonly Color Parchment = new Color32(0xF6, 0xDF, 0xB0, 0xFF);

    static TMP_FontAsset font;
    static Material outlineMat;
    static Dictionary<string, MetaItem> meta;
    static Sprite round, gloss, outline, circle;

    static Sprite S(string n) => ChhatHopperAssets.UISprite(n);
    static Sprite P(string n) => ChhatHopperAssets.Prop(n);

    public static UIManager Build(TMP_FontAsset fontAsset, Material outlineMaterial)
    {
        font = fontAsset;
        outlineMat = outlineMaterial;
        var list = JsonUtility.FromJson<MetaList>(File.ReadAllText(ChhatHopperAssets.Root + "/Art/Source/Slicer/ui_meta.json"));
        meta = new Dictionary<string, MetaItem>();
        foreach (var m in list.items) meta[m.name] = m;
        round = S("ui_round"); gloss = S("ui_round_gloss"); outline = S("ui_round_outline"); circle = S("ui_circle");

        var canvasGo = new GameObject("UI Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0f; // portrait: match width, tall phones just get more height
        canvasGo.AddComponent<CanvasAspect>();   // wider than 9:16 (desktop / browser): match height instead
        canvasGo.AddComponent<GraphicRaycaster>();
        var ui = canvasGo.AddComponent<UIManager>();
        var c = canvasGo.transform;

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        var hud = BuildHUD(c);
        var menu = BuildMenu(c, ui);
        var levelSelect = BuildLevelSelect(c, ui);
        var pause = BuildPause(c, ui);
        var result = BuildResult(c, ui);
        var shop = BuildShop(c);
        var settings = BuildSettings(c);
        var tutorial = BuildTutorial(c);
        var (confirm, yes, no, close) = BuildConfirmAd(c);
        var ad = BuildAd(c);
        var (fuelPopup, fuelClose) = BuildFuelPopup(c);

        ChhatHopperSetup.Wire(ui,
            ("menuScreen", menu.gameObject), ("levelSelectScreen", levelSelect.gameObject), ("hudScreen", hud.gameObject),
            ("pauseScreen", pause.gameObject), ("settings", settings), ("shop", shop), ("result", result), ("ad", ad),
            ("tutorial", tutorial), ("hud", hud), ("menu", menu),
            ("confirmAdPopup", confirm), ("confirmYesButton", yes), ("confirmNoButton", no), ("confirmCloseButton", close),
            ("fuelPopup", fuelPopup), ("fuelPopupCloseButton", fuelClose));

        // Juice: panels pop in every time they open, zone cards one after another.
        foreach (var path in new[] { "Pause/Panel", "Settings/Panel", "Shop/Panel", "Shop/UpgradeSuccess", "Tutorial/Panel", "ConfirmAd/Panel",
                                     "Result/Win/Card", "Result/Lose/Card", "Menu/OfflinePopup/Panel", "Menu/CreditsPopup/Panel", "FuelPopup/Panel" })
        {
            var t = c.Find(path);
            if (t) t.gameObject.AddComponent<UIPopIn>();
            else Debug.LogWarning("Chhat Hopper UI: no " + path);
        }
        for (int i = 0; i < 10; i++)
        {
            var card = c.Find($"LevelSelect/Scroll/Viewport/Content/Zone{i + 1}");
            if (card) card.gameObject.AddComponent<UIPopIn>().SetDelay(0.06f * i);
        }

        foreach (Transform screen in c) screen.gameObject.SetActive(false);
        return ui;
    }

    // =====================================================================================  HUD
    static HUD BuildHUD(Transform c)
    {
        var root = Screen(c, "HUD");
        root.gameObject.AddComponent<SafeArea>();
        var hud = root.gameObject.AddComponent<HUD>();
        var top = new Vector2(0.5f, 1f);

        Img(root, "TopBar", round, top, new Vector2(0f, -135f), new Vector2(1050f, 240f), new Color(0.08f, 0.04f, 0.14f, 0.45f));
        Img(root, "Avatar", S("hud_avatar"), new Vector2(0f, 1f), new Vector2(100f, -110f), new Vector2(150f, 150f));
        Img(root, "CoinIcon", S("hud_coin"), new Vector2(0f, 1f), new Vector2(215f, -80f), new Vector2(70f, 72f));
        var coins = Txt(root, "Coins", "0", 56, new Vector2(0f, 1f), new Vector2(390f, -80f), new Vector2(280f, 80f), Color.white, TextAlignmentOptions.Left);
        var distance = Txt(root, "Distance", "0 m", 96, top, new Vector2(40f, -85f), new Vector2(520f, 120f), Color.white, TextAlignmentOptions.Center);
        Img(root, "Crown", S("hud_crown"), top, new Vector2(-185f, -160f), new Vector2(56f, 50f));
        var best = Txt(root, "Best", "BEST 0 m", 40, top, new Vector2(30f, -160f), new Vector2(380f, 60f), Marigold, TextAlignmentOptions.Center);
        var pause = SpriteButton(root, "PauseButton", S("btn_pause"), new Vector2(1f, 1f), new Vector2(-100f, -110f), 130f);

        // Fuel bar row
        Img(root, "FuelIcon", S("hud_fuelcan"), new Vector2(0f, 1f), new Vector2(95f, -300f), new Vector2(76f, 90f));
        var barBg = Img(root, "FuelBar", round, new Vector2(0f, 1f), new Vector2(430f, -300f), new Vector2(560f, 54f), new Color(0.08f, 0.04f, 0.14f, 0.75f));
        var fill = Img(barBg.transform, "Fill", gloss, Vector2.zero, Vector2.zero, Vector2.zero, Marigold);
        Stretch(fill.rectTransform, 6f);
        var zone = Txt(root, "Zone", "ZONE", 32, top, new Vector2(0f, -232f), new Vector2(900f, 50f), new Color(1f, 1f, 1f, 0.9f), TextAlignmentOptions.Center);

        // Timing bar (bottom)
        var bottom = new Vector2(0.5f, 0f);
        var bar = Img(root, "TimingBar", round, bottom, new Vector2(0f, 330f), new Vector2(920f, 70f), new Color(0.55f, 0.12f, 0.15f, 0.9f));
        Txt(bar.transform, "Label", "TIMING - tap in the gold zone", 34, new Vector2(0.5f, 1f), new Vector2(0f, 40f), new Vector2(900f, 50f), Color.white, TextAlignmentOptions.Center);
        var good = Img(bar.transform, "GoodZone", round, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.18f, 0.62f, 0.35f));
        var perfect = Img(bar.transform, "PerfectZone", round, Vector2.zero, Vector2.zero, Vector2.zero, Marigold);
        var needle = Img(bar.transform, "Needle", round, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(16f, 110f), Color.white);

        var center = Txt(root, "CenterMessage", "", 76, new Vector2(0.5f, 0.5f), new Vector2(0f, 420f), new Vector2(1000f, 120f), Color.white, TextAlignmentOptions.Center);
        var hint = Txt(root, "Hint", "", 40, bottom, new Vector2(0f, 200f), new Vector2(1000f, 60f), new Color(1f, 1f, 1f, 0.95f), TextAlignmentOptions.Center);
        Txt(root, "Controls", "TAP = jump / bounce   ·   HOLD = jetpack   ·   SWIPE = change row", 26, bottom, new Vector2(0f, 60f), new Vector2(1040f, 50f), new Color(1f, 1f, 1f, 0.7f), TextAlignmentOptions.Center);

        var popupParent = Rect(root, "Popups", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 1200f));
        var popup = Txt(popupParent, "PopupTemplate", "+FUEL", 84, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1000f, 130f), Marigold, TextAlignmentOptions.Center);
        var sticker = Img(popupParent, "StickerTemplate", S("fx_perfect"), new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(420f, 170f));
        var flash = Img(root, "Flash", null, Vector2.zero, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0f));
        Stretch(flash.rectTransform, 0f);

        ChhatHopperSetup.Wire(hud,
            ("zoneText", zone), ("distanceText", distance), ("bestText", best), ("coinsText", coins), ("pauseButton", pause),
            ("fuelFill", fill.rectTransform), ("fuelFillImage", fill),
            ("timingBar", bar.gameObject), ("goodZone", good.rectTransform), ("perfectZone", perfect.rectTransform), ("needle", needle.rectTransform),
            ("centerText", center), ("hintText", hint), ("popupParent", popupParent), ("popupTemplate", popup),
            ("stickerTemplate", sticker), ("okSprite", S("fx_ok")), ("perfectSprite", S("fx_perfect")), ("flashImage", flash));
        return hud;
    }

    // =====================================================================================  MENU
    static MenuUI BuildMenu(Transform c, UIManager ui)
    {
        var root = Screen(c, "Menu");
        var menu = root.gameObject.AddComponent<MenuUI>();
        var bg = Background(root);
        var flames = new List<RectTransform>();
        var sky = Rect(root, "SkyLayer", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Stretch(sky, 0f);
        var sparkles = Rect(root, "Sparkles", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Stretch(sparkles, 0f);
        var logo = Img(root, "Logo", S("logo"), new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(940f, 398f));
        var coins = CoinPill(root, new Vector2(1f, 1f), new Vector2(-180f, -160f));

        var play = SpriteButton(root, "Play", S("btn_play"), new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), 780f);
        play.gameObject.AddComponent<RectMask2D>();
        var shine = Img(play.transform, "Shine", S("ui_shine"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 320f), new Color(1f, 1f, 1f, 0.75f), false, false);
        shine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -20f);
        var settings = SpriteButton(root, "Settings", S("btn_settings"), new Vector2(0.5f, 0.5f), new Vector2(0f, -380f), 660f);
        var shop = SpriteButton(root, "Shop", S("btn_shop"), new Vector2(0.5f, 0.5f), new Vector2(0f, -560f), 660f);
        var quit = SpriteButton(root, "Quit", S("btn_quit"), new Vector2(0.5f, 0.5f), new Vector2(0f, -740f), 660f);
        var creditsBtn = ProcButton(root, "CreditsButton", "CREDITS", Purple, new Vector2(0f, 1f), new Vector2(150f, -160f), new Vector2(250f, 96f));
        var wind = Txt(root, "Wind", "", 32, new Vector2(0.5f, 1f), new Vector2(0f, -665f), new Vector2(1020f, 60f), new Color(1f, 0.96f, 0.85f), TextAlignmentOptions.Center);

        // Credits screen (free assets and tools used)
        var credits = Dim(root, "CreditsPopup");
        var cPanel = Panel(credits, "Panel", new Vector2(0f, 20f), new Vector2(960f, 1380f), Parchment, new Color(0.45f, 0.25f, 0.1f));
        Txt(cPanel, "Title", "CREDITS", 72, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(800f, 100f), Marigold, TextAlignmentOptions.Center);
        Txt(cPanel, "Body", CreditsText, 29, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(860f, 1000f), new Color(0.25f, 0.12f, 0.05f), TextAlignmentOptions.Top, false);
        var cClose = ProcButton(cPanel, "Close", "CLOSE", Green, new Vector2(0.5f, 0f), new Vector2(0f, 85f), new Vector2(360f, 110f));
        credits.gameObject.SetActive(false);

        // Offline earnings popup
        var offline = Dim(root, "OfflinePopup");
        var panel = Panel(offline, "Panel", new Vector2(0f, 40f), new Vector2(880f, 640f), Parchment, new Color(0.45f, 0.25f, 0.1f));
        Img(panel, "Coins", S("icon_coin"), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(150f, 150f));
        var text = Txt(panel, "Text", "", 50, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(800f, 300f), new Color(0.25f, 0.12f, 0.05f), TextAlignmentOptions.Center, false);
        var collect = ProcButton(panel, "Collect", "COLLECT", Green, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(420f, 130f));
        offline.gameObject.SetActive(false);

        ChhatHopperSetup.Wire(menu, ("ui", ui), ("playButton", play), ("settingsButton", settings), ("shopButton", shop), ("quitButton", quit),
            ("coinsText", coins), ("offlinePanel", offline.gameObject), ("offlineText", text), ("offlineCollectButton", collect),
            ("creditsButton", creditsBtn), ("creditsPanel", credits.gameObject), ("creditsCloseButton", cClose), ("windText", wind));

        var anim = root.gameObject.AddComponent<MenuAnimator>();
        ChhatHopperSetup.Wire(anim, ("background", bg.rectTransform), ("logo", logo.rectTransform), ("playButton", play.transform),
            ("playShine", shine.rectTransform), ("coinIcon", coins.transform.parent.Find("Icon")), ("skyLayer", sky), ("sparkleLayer", sparkles),
            ("cloudSprite", P("clouds")), ("sparkleSprite", circle));
        ChhatHopperSetup.WireArray(anim, "buttons", play.transform, settings.transform, shop.transform, quit.transform);
        ChhatHopperSetup.WireArray(anim, "flames", flames.ToArray());
        ChhatHopperSetup.WireArray(anim, "kiteSprites", P("kite_pink"), P("kite_yellow"), P("kite_green"), P("kite_blue"), P("kite_orange"));
        return menu;
    }

    const string CreditsText =
        "<b>Game design, code, 3D model and levels</b>\nMuhammad Zakria (241952)  ·  CG223 Game Programming\n\n" +
        "<b>Art</b>\nUI and prop atlases, menu background and the low-poly athlete: made for this project\n(athlete modelled in Blender)\n\n" +
        "<b>Music and sound effects</b>\nGenerated in code (SoundFX.cs)\n\n" +
        "<b>Font</b>\nRoboto by Google - Apache License 2.0\n\n" +
        "<b>Live wind data</b>\nWeather data by Open-Meteo.com - CC BY 4.0\n\n" +
        "<b>Engine and packages</b>\nUnity 6 · URP · Cinemachine · TextMeshPro · Input System\n\n" +
        "<b>AI tools</b>\nAI coding assistant used - see the AI-use log\n\n" +
        "Inspired by Jetpack Jump (Kwalee). No art, sound or name from it is used.";

    // =====================================================================================  ZONE SELECT
    static LevelSelectUI BuildLevelSelect(Transform c, UIManager ui)
    {
        var root = Screen(c, "LevelSelect");
        var ls = root.gameObject.AddComponent<LevelSelectUI>();
        var bg = Background(root);
        var shade = Img(root, "Shade", null, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.08f, 0.03f, 0.15f, 0.6f));
        Stretch(shade.rectTransform, 0f);
        Txt(root, "Title", "SELECT ZONE", 92, new Vector2(0.5f, 1f), new Vector2(0f, -290f), new Vector2(900f, 130f), Marigold, TextAlignmentOptions.Center);
        var back = SpriteButton(root, "Back", S("icon_left"), new Vector2(0f, 1f), new Vector2(100f, -160f), 120f);
        var lsCoins = CoinPill(root, new Vector2(1f, 1f), new Vector2(-180f, -160f));

        // Ten zones: a vertical ScrollRect (drag / swipe) below the title.
        const int ZoneCount = 10;
        const float CardStep = 280f;
        var scrollRt = Rect(root, "Scroll", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        scrollRt.offsetMin = new Vector2(0f, 30f);
        scrollRt.offsetMax = new Vector2(0f, -380f);
        var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
        var viewport = Rect(scrollRt, "Viewport", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Stretch(viewport, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();
        var hit = viewport.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f); // lets a drag anywhere scroll the list
        var content = Rect(viewport, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, ZoneCount * CardStep + 160f));
        content.pivot = new Vector2(0.5f, 1f);
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = true;
        scroll.scrollSensitivity = 40f;

        string[] icons = { "icon_flag", "icon_home", "icon_kite", "icon_bag", "icon_trophy", "icon_bag", "icon_home", "icon_trophy", "icon_kite", "icon_trophy" };
        var so = new SerializedObject(ls);
        var cards = so.FindProperty("cards");
        cards.arraySize = ZoneCount;
        for (int i = 0; i < ZoneCount; i++)
        {
            float y = -150f - i * CardStep;
            var cardImg = Img(content, $"Zone{i + 1}", gloss, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(960f, 255f), Purple, true);
            var ring = Img(cardImg.transform, "Outline", outline, Vector2.zero, Vector2.zero, Vector2.zero, Marigold);
            Stretch(ring.rectTransform, 0f);
            var btn = cardImg.gameObject.AddComponent<Button>();
            btn.targetGraphic = cardImg;
            cardImg.gameObject.AddComponent<UIButtonFeel>();
            Img(cardImg.transform, "Icon", S(icons[i]), new Vector2(0f, 0.5f), new Vector2(100f, 0f), new Vector2(130f, 150f));
            var title = Txt(cardImg.transform, "Title", "ZONE", 46, new Vector2(0f, 1f), new Vector2(445f, -60f), new Vector2(490f, 70f), Color.white, TextAlignmentOptions.Left);
            var info = Txt(cardImg.transform, "Info", "", 30, new Vector2(0f, 0f), new Vector2(500f, 80f), new Vector2(600f, 110f), new Color(1f, 0.93f, 0.75f), TextAlignmentOptions.Left, false);
            var stars = new Image[3];
            for (int s = 0; s < 3; s++)
                stars[s] = Img(cardImg.transform, $"Star{s}", S("icon_star"), new Vector2(1f, 0.5f), new Vector2(-230f + s * 75f, 30f), new Vector2(70f, 72f));
            var lockGo = Img(cardImg.transform, "Lock", round, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.05f, 0.02f, 0.1f, 0.72f));
            Stretch(lockGo.rectTransform, 0f);
            lockGo.raycastTarget = false;
            Txt(lockGo.transform, "Text", "LOCKED", 58, new Vector2(0.5f, 0.5f), new Vector2(160f, 0f), new Vector2(500f, 90f), new Color(1f, 1f, 1f, 0.9f), TextAlignmentOptions.Center);

            var e = cards.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("button").objectReferenceValue = btn;
            e.FindPropertyRelative("title").objectReferenceValue = title;
            e.FindPropertyRelative("info").objectReferenceValue = info;
            e.FindPropertyRelative("lockOverlay").objectReferenceValue = lockGo.gameObject;
            var sp = e.FindPropertyRelative("stars");
            sp.arraySize = 3;
            for (int s = 0; s < 3; s++) sp.GetArrayElementAtIndex(s).objectReferenceValue = stars[s];
        }
        so.FindProperty("ui").objectReferenceValue = ui;
        so.FindProperty("backButton").objectReferenceValue = back;
        so.FindProperty("coinsText").objectReferenceValue = lsCoins;
        so.ApplyModifiedPropertiesWithoutUndo();
        return ls;
    }

    // =====================================================================================  PAUSE
    static PauseUI BuildPause(Transform c, UIManager ui)
    {
        var root = Dim(c, "Pause");
        var pause = root.gameObject.AddComponent<PauseUI>();
        var panel = AtlasPanel(root, "Panel", "panel_pause", new Vector2(0f, 40f), 800f);
        var resume = OverButton(panel, "panel_pause", 557, 548, 755, 598, "Resume");
        var settings = OverButton(panel, "panel_pause", 558, 604, 755, 651, "Settings");
        var menu = OverButton(panel, "panel_pause", 558, 659, 755, 706, "MainMenu");
        ChhatHopperSetup.Wire(pause, ("ui", ui), ("resumeButton", resume), ("settingsButton", settings), ("menuButton", menu));
        return pause;
    }

    // =====================================================================================  SETTINGS
    static SettingsUI BuildSettings(Transform c)
    {
        var root = Dim(c, "Settings");
        var st = root.gameObject.AddComponent<SettingsUI>();
        const string sp = "panel_settings";
        var panel = AtlasPanel(root, "Panel", sp, new Vector2(0f, 20f), 920f);

        var sfx = MakeSlider(Over(panel, sp, 760, 126, 934, 161, "SfxSlider"));
        var music = MakeSlider(Over(panel, sp, 760, 170, 934, 205, "MusicSlider"));
        var labelBg = Img(Over(panel, sp, 815, 221, 901, 249, "QualityBg"), "Bg", round, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.17f, 0.13f, 0.13f));
        Stretch(labelBg.rectTransform, 0f);
        var quality = Txt(labelBg.transform, "Label", "High", 40, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 70f), Color.white, TextAlignmentOptions.Center);
        var prev = OverButton(panel, sp, 784, 216, 815, 254, "QualityPrev");
        var next = OverButton(panel, sp, 900, 216, 931, 254, "QualityNext");
        var vib = MakeToggle(Over(panel, sp, 667, 264, 703, 302, "VibrationToggle"));
        var tut = MakeToggle(Over(panel, sp, 667, 304, 703, 342, "TutorialToggle"));
        var reset = OverButton(panel, sp, 669, 352, 787, 396, "Reset");
        var apply = OverButton(panel, sp, 816, 352, 933, 396, "Apply");
        var close = OverButton(panel, sp, 917, 36, 968, 85, "Close", true);
        Txt(root, "Note", "Audio = sound effects   ·   Music = background loop", 30, new Vector2(0.5f, 0f), new Vector2(0f, 260f), new Vector2(1000f, 50f), Color.white, TextAlignmentOptions.Center);

        ChhatHopperSetup.Wire(st, ("sfxSlider", sfx), ("musicSlider", music), ("qualityPrevButton", prev), ("qualityNextButton", next),
            ("qualityLabel", quality), ("vibrationToggle", vib), ("tutorialToggle", tut), ("resetButton", reset), ("applyButton", apply), ("closeButton", close));
        return st;
    }

    static Slider MakeSlider(RectTransform area)
    {
        var bg = Img(area, "Background", round, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.13f, 0.09f, 0.11f));
        Stretch(bg.rectTransform, 0f);
        bg.raycastTarget = true;
        var fillArea = Rect(area, "Fill Area", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Stretch(fillArea, 8f);
        var fill = Img(fillArea, "Fill", gloss, Vector2.zero, Vector2.zero, Vector2.zero, Marigold);
        fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0f, 1f); fill.rectTransform.sizeDelta = Vector2.zero;
        var handleArea = Rect(area, "Handle Slide Area", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Stretch(handleArea, 0f);
        handleArea.offsetMin = new Vector2(30f, 0f); handleArea.offsetMax = new Vector2(-30f, 0f);
        var handle = Img(handleArea, "Handle", circle, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(80f, 80f), new Color(1f, 0.8f, 0.2f), true);
        Img(handle.transform, "Ring", outline, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80f, 80f), new Color(0.5f, 0.28f, 0.05f));
        var slider = area.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0.8f;
        return slider;
    }

    static Toggle MakeToggle(RectTransform area)
    {
        var bg = Img(area, "Box", round, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.3f, 0.26f, 0.2f), true);
        Stretch(bg.rectTransform, 0f);
        var check = Img(bg.transform, "Check", S("icon_check"), Vector2.zero, Vector2.zero, Vector2.zero, Color.white);
        Stretch(check.rectTransform, 2f);
        var t = area.gameObject.AddComponent<Toggle>();
        t.targetGraphic = bg;
        t.graphic = check;
        t.isOn = true;
        area.gameObject.AddComponent<UIButtonFeel>();
        return t;
    }

    // =====================================================================================  SHOP
    static ShopUI BuildShop(Transform c)
    {
        var root = Dim(c, "Shop");
        var shop = root.gameObject.AddComponent<ShopUI>();
        const string sp = "panel_shop";
        var coins = CoinPill(root, new Vector2(0.5f, 0.5f), new Vector2(0f, 560f));
        var panel = AtlasPanel(root, "Panel", sp, new Vector2(0f, 60f), 1040f);
        var close = OverButton(panel, sp, 372, 761, 418, 806, "Close", true);

        int[] colX = { 51, 172, 293 };
        int[] lvX = { 70, 192, 304 };
        var types = new[] { UpgradeType.JumpPower, UpgradeType.JetpackFuel, UpgradeType.OfflineEarnings };
        var so = new SerializedObject(shop);
        var cards = so.FindProperty("cards");
        cards.arraySize = 4;
        var brown = new Color(0.22f, 0.11f, 0.04f);
        for (int i = 0; i < 3; i++)
        {
            var lv = Txt(Over(panel, sp, lvX[i], 908, lvX[i] + 74, 938, $"Level{i}"), "Text", "Lv.1", 44, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 70f), brown, TextAlignmentOptions.Center, false);
            var buy = OverButton(panel, sp, colX[i], 938, colX[i] + 96, 978, $"Buy{i}");
            var price = Txt(Over(panel, sp, colX[i] + 32, 940, colX[i] + 92, 976, $"Price{i}"), "Text", "100", 46, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160f, 70f), Color.white, TextAlignmentOptions.Center);
            price.raycastTarget = false;
            var value = Txt(Over(panel, sp, colX[i] - 8, 1016, colX[i] + 104, 1046, $"Value{i}"), "Text", "", 30, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330f, 80f), Color.white, TextAlignmentOptions.Center, false);
            var e = cards.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("type").enumValueIndex = (int)types[i];
            e.FindPropertyRelative("levelText").objectReferenceValue = lv;
            e.FindPropertyRelative("valueText").objectReferenceValue = value;
            e.FindPropertyRelative("priceText").objectReferenceValue = price;
            e.FindPropertyRelative("buyButton").objectReferenceValue = buy;
        }
        // 4th upgrade (Coin Magnet): a card under the painted 3-card panel.
        var mCard = Img(root, "MagnetCard", gloss, new Vector2(0.5f, 0.5f), new Vector2(0f, -470f), new Vector2(1000f, 190f), Purple, true);
        var mRing = Img(mCard.transform, "Outline", outline, Vector2.zero, Vector2.zero, Vector2.zero, Marigold);
        Stretch(mRing.rectTransform, 0f);
        Img(mCard.transform, "Icon", S("icon_coin"), new Vector2(0f, 0.5f), new Vector2(95f, 0f), new Vector2(120f, 120f));
        Txt(mCard.transform, "Title", "COIN MAGNET", 46, new Vector2(0f, 1f), new Vector2(390f, -55f), new Vector2(420f, 70f), Color.white, TextAlignmentOptions.Left);
        var mLevel = Txt(mCard.transform, "Level", "Lv.1", 40, new Vector2(0f, 1f), new Vector2(660f, -55f), new Vector2(160f, 70f), Marigold, TextAlignmentOptions.Left);
        var mValue = Txt(mCard.transform, "Value", "", 30, new Vector2(0f, 0f), new Vector2(430f, 55f), new Vector2(500f, 60f), new Color(1f, 0.93f, 0.75f), TextAlignmentOptions.Left, false);
        var mBuy = ProcButton(mCard.transform, "Buy3", "100", Green, new Vector2(1f, 0.5f), new Vector2(-140f, 0f), new Vector2(220f, 120f), S("icon_coin"));
        var mPrice = mBuy.GetComponentInChildren<TMP_Text>();
        var m = cards.GetArrayElementAtIndex(3);
        m.FindPropertyRelative("type").enumValueIndex = (int)UpgradeType.CoinMagnet;
        m.FindPropertyRelative("levelText").objectReferenceValue = mLevel;
        m.FindPropertyRelative("valueText").objectReferenceValue = mValue;
        m.FindPropertyRelative("priceText").objectReferenceValue = mPrice;
        m.FindPropertyRelative("buyButton").objectReferenceValue = mBuy;

        var message = Txt(root, "Message", "", 40, new Vector2(0.5f, 0.5f), new Vector2(0f, -610f), new Vector2(1000f, 70f), KitePink, TextAlignmentOptions.Center);
        Txt(root, "Info", "Upgrade cost grows x1.5 every level.\nJetpack Fuel Lv.4, Lv.7 and Lv.10 evolve your jetpack!", 30, new Vector2(0.5f, 0.5f), new Vector2(0f, -710f), new Vector2(1000f, 110f), new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.Center, false);
        var success = Img(root, "UpgradeSuccess", S("popup_upgrade"), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(820f, 271f));
        success.gameObject.SetActive(false);

        so.FindProperty("coinsText").objectReferenceValue = coins;
        so.FindProperty("messageText").objectReferenceValue = message;
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.FindProperty("successPopup").objectReferenceValue = success.gameObject;
        so.ApplyModifiedPropertiesWithoutUndo();
        return shop;
    }

    // =====================================================================================  WIN / LOSE
    static ResultUI BuildResult(Transform c, UIManager ui)
    {
        var root = Dim(c, "Result");
        var res = root.gameObject.AddComponent<ResultUI>();
        var white = Color.white;

        // Win
        var win = Rect(root, "Win", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Stretch(win, 0f);
        var stars = new Image[3];
        for (int i = 0; i < 3; i++)
            stars[i] = Img(win, $"Star{i}", S("icon_star"), new Vector2(0.5f, 0.5f), new Vector2(-190f + i * 190f, i == 1 ? 690f : 650f), new Vector2(i == 1 ? 190f : 160f, i == 1 ? 197f : 166f));
        var rule = Txt(win, "StarRule", "", 30, new Vector2(0.5f, 0.5f), new Vector2(0f, 540f), new Vector2(1040f, 60f), white, TextAlignmentOptions.Center, false);
        const string wp = "card_win";
        var card = AtlasPanel(win, "Card", wp, new Vector2(0f, 90f), 1060f);
        var wDist = Txt(Over(card, wp, 1195, 168, 1458, 206, "Distance"), "Text", "", 52, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 80f), white, TextAlignmentOptions.Center);
        var wBest = Txt(Over(card, wp, 1195, 208, 1458, 246, "Best"), "Text", "", 42, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 70f), white, TextAlignmentOptions.Center);
        var wCoins = Txt(Over(card, wp, 1306, 279, 1440, 323, "Coins"), "Text", "+0", 62, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(270f, 90f), new Color(0.2f, 0.1f, 0.05f), TextAlignmentOptions.Left, false);
        var dbl = OverButton(card, wp, 1201, 334, 1327, 390, "Double");
        var collect = OverButton(card, wp, 1337, 334, 1452, 390, "Collect");
        var hint = Txt(win, "CollectHint", "", 32, new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(1000f, 50f), white, TextAlignmentOptions.Center, false);

        // Lose
        var lose = Rect(root, "Lose", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Stretch(lose, 0f);
        var reason = Txt(lose, "Reason", "", 50, new Vector2(0.5f, 0.5f), new Vector2(0f, 560f), new Vector2(1040f, 80f), new Color(1f, 0.6f, 0.75f), TextAlignmentOptions.Center);
        const string lp = "card_lose";
        var lcard = AtlasPanel(lose, "Card", lp, new Vector2(0f, 150f), 1060f);
        var lDist = Txt(Over(lcard, lp, 272, 538, 442, 572, "Distance"), "Text", "", 48, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 80f), white, TextAlignmentOptions.Center);
        var lBest = Txt(Over(lcard, lp, 272, 573, 442, 607, "Best"), "Text", "", 40, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 70f), white, TextAlignmentOptions.Center);
        var lRetry = OverButton(lcard, lp, 270, 623, 445, 670, "Retry");
        var lMenu = OverButton(lcard, lp, 273, 678, 441, 721, "MainMenu");
        var lCoins = Txt(lose, "Coins", "Coins +0", 58, new Vector2(0.5f, 0.5f), new Vector2(0f, -210f), new Vector2(900f, 80f), Marigold, TextAlignmentOptions.Center);
        var lDouble = ProcButton(lose, "DoubleCoins", "2x COINS  (WATCH AD)", Orange, new Vector2(0.5f, 0.5f), new Vector2(0f, -340f), new Vector2(720f, 130f), S("icon_play"));

        // Shared row
        var retry = ProcButton(root, "Retry", "RETRY", Purple, new Vector2(0.5f, 0f), new Vector2(-340f, 240f), new Vector2(310f, 130f));
        var shop = ProcButton(root, "Shop", "SHOP", Green, new Vector2(0.5f, 0f), new Vector2(0f, 240f), new Vector2(310f, 130f), S("icon_cart"));
        var menu = ProcButton(root, "Menu", "MENU", Purple, new Vector2(0.5f, 0f), new Vector2(340f, 240f), new Vector2(310f, 130f), S("icon_home"));

        var so = new SerializedObject(res);
        so.FindProperty("ui").objectReferenceValue = ui;
        so.FindProperty("winGroup").objectReferenceValue = win.gameObject;
        so.FindProperty("winDistanceText").objectReferenceValue = wDist;
        so.FindProperty("winBestText").objectReferenceValue = wBest;
        so.FindProperty("winCoinsText").objectReferenceValue = wCoins;
        var ws = so.FindProperty("winStars");
        ws.arraySize = 3;
        for (int i = 0; i < 3; i++) ws.GetArrayElementAtIndex(i).objectReferenceValue = stars[i];
        so.FindProperty("winStarRuleText").objectReferenceValue = rule;
        so.FindProperty("winDoubleButton").objectReferenceValue = dbl;
        so.FindProperty("winCollectButton").objectReferenceValue = collect;
        so.FindProperty("winCollectHint").objectReferenceValue = hint;
        so.FindProperty("loseGroup").objectReferenceValue = lose.gameObject;
        so.FindProperty("loseDistanceText").objectReferenceValue = lDist;
        so.FindProperty("loseBestText").objectReferenceValue = lBest;
        so.FindProperty("loseCoinsText").objectReferenceValue = lCoins;
        so.FindProperty("loseReasonText").objectReferenceValue = reason;
        so.FindProperty("loseRetryButton").objectReferenceValue = lRetry;
        so.FindProperty("loseMenuButton").objectReferenceValue = lMenu;
        so.FindProperty("loseDoubleButton").objectReferenceValue = lDouble;
        so.FindProperty("retryButton").objectReferenceValue = retry;
        so.FindProperty("shopButton").objectReferenceValue = shop;
        so.FindProperty("menuButton").objectReferenceValue = menu;
        so.ApplyModifiedPropertiesWithoutUndo();
        return res;
    }

    // =====================================================================================  TUTORIAL / ADS / POPUPS
    static TutorialUI BuildTutorial(Transform c)
    {
        var root = Dim(c, "Tutorial");
        var tut = root.gameObject.AddComponent<TutorialUI>();
        var panel = AtlasPanel(root, "Panel", "panel_tutorial", new Vector2(0f, 120f), 1050f);
        var got = OverButton(panel, "panel_tutorial", 599, 948, 721, 993, "GotIt");
        Txt(root, "Extra", "4. SWIPE left / right to change rows\n(back row = water tanks, front row = clotheslines)", 40, new Vector2(0.5f, 0.5f), new Vector2(0f, -300f), new Vector2(1000f, 140f), Color.white, TextAlignmentOptions.Center);
        Txt(root, "Keys", "PC: SPACE / click = tap & hold   ·   A / D = change row   ·   ESC = pause", 28, new Vector2(0.5f, 0.5f), new Vector2(0f, -420f), new Vector2(1040f, 60f), new Color(1f, 1f, 1f, 0.8f), TextAlignmentOptions.Center, false);
        ChhatHopperSetup.Wire(tut, ("gotItButton", got));
        return tut;
    }

    static (GameObject, Button, Button, Button) BuildConfirmAd(Transform c)
    {
        var root = Dim(c, "ConfirmAd");
        const string sp = "popup_ad";
        var panel = AtlasPanel(root, "Panel", sp, new Vector2(0f, 60f), 940f);
        var no = OverButton(panel, sp, 1339, 636, 1402, 666, "No");
        var yes = OverButton(panel, sp, 1418, 636, 1482, 666, "Yes");
        var close = OverButton(panel, sp, 1495, 564, 1528, 597, "Close", true);
        Txt(root, "Choice", "Your choice: say NO and you keep your coins.", 34, new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), new Vector2(1000f, 60f), Color.white, TextAlignmentOptions.Center, false);
        return (root.gameObject, yes, no, close);
    }

    static AdUI BuildAd(Transform c)
    {
        var root = Screen(c, "Ad");
        var bg = Img(root, "Black", null, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.03f, 0.02f, 0.06f, 0.97f), true);
        Stretch(bg.rectTransform, 0f);
        var ad = root.gameObject.AddComponent<AdUI>();
        Txt(root, "Label", "ADVERTISEMENT  (mock ad, no real ads)", 30, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(900f, 50f), new Color(1f, 1f, 1f, 0.6f), TextAlignmentOptions.Center, false);
        var art = Img(root, "Artwork", P("kite_boss"), new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(620f, 517f));
        Txt(root, "Title", "LAHORI KITE HOUSE", 76, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1000f, 100f), Marigold, TextAlignmentOptions.Center);
        Txt(root, "Sub", "Basant sale - giant patangs, strong dor,\nfree charkhi with every 5 kites!", 40, new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(1000f, 120f), Color.white, TextAlignmentOptions.Center, false);
        Img(root, "RingBg", circle, new Vector2(0.5f, 0.5f), new Vector2(0f, -420f), new Vector2(230f, 230f), new Color(1f, 1f, 1f, 0.15f));
        var fill = Img(root, "Progress", circle, new Vector2(0.5f, 0.5f), new Vector2(0f, -420f), new Vector2(230f, 230f), Marigold);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        Img(root, "RingHole", circle, new Vector2(0.5f, 0.5f), new Vector2(0f, -420f), new Vector2(190f, 190f), new Color(0.03f, 0.02f, 0.06f));
        var count = Txt(root, "Countdown", "3", 90, new Vector2(0.5f, 0.5f), new Vector2(0f, -420f), new Vector2(200f, 140f), Color.white, TextAlignmentOptions.Center);
        var status = Txt(root, "Status", "", 40, new Vector2(0.5f, 0.5f), new Vector2(0f, -620f), new Vector2(1000f, 70f), Color.white, TextAlignmentOptions.Center, false);
        var close = SpriteButton(root, "Close", S("icon_close"), new Vector2(1f, 1f), new Vector2(-90f, -160f), 110f);
        ChhatHopperSetup.Wire(ad, ("countdownText", count), ("statusText", status), ("progressFill", fill), ("closeButton", close), ("artwork", art.rectTransform));
        return ad;
    }

    static (GameObject, Button) BuildFuelPopup(Transform c)
    {
        var root = Screen(c, "FuelPopup");
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
        root.sizeDelta = new Vector2(800f, 351f);
        root.anchoredPosition = new Vector2(0f, -560f);
        const string sp = "popup_fuel";
        var panel = AtlasPanel(root, "Panel", sp, Vector2.zero, 800f);
        var close = OverButton(panel, sp, 1495, 466, 1528, 499, "Close", true);
        return (root.gameObject, close);
    }

    // =====================================================================================  helpers
    static RectTransform Screen(Transform parent, string name)
    {
        var rt = Rect(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Stretch(rt, 0f);
        return rt;
    }

    /// <summary>A full-screen dark layer that also blocks clicks to what is behind it.</summary>
    static RectTransform Dim(Transform parent, string name)
    {
        var rt = Screen(parent, name);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(0.05f, 0.02f, 0.1f, 0.84f);
        img.raycastTarget = true;
        return rt;
    }

    /// <summary>Full-screen menu art that keeps its aspect and covers any phone shape.</summary>
    static Image Background(Transform parent)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(ChhatHopperAssets.Root + "/UI/Backgrounds/menu_background.png"); // rendered in Blender
        var img = Img(parent, "Background", s, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 1920f), Color.white, false, false);
        var fit = img.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = s.rect.width / s.rect.height;
        return img;
    }

    static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static void Stretch(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static Image Img(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size, Color? color = null, bool raycast = false, bool preserve = true)
    {
        var rt = Rect(parent, name, anchor, anchor, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color ?? Color.white;
        img.raycastTarget = raycast;
        if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
        else img.preserveAspect = preserve && sprite != null;
        return img;
    }

    static TMP_Text Txt(Transform parent, string name, string text, float size, Vector2 anchor, Vector2 pos, Vector2 box, Color color, TextAlignmentOptions align, bool outlined = true)
    {
        var rt = Rect(parent, name, anchor, anchor, pos, box);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        if (outlined && outlineMat) t.fontSharedMaterial = outlineMat;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    static TMP_Text CoinPill(Transform parent, Vector2 anchor, Vector2 pos)
    {
        var pill = Img(parent, "CoinPill", round, anchor, pos, new Vector2(300f, 100f), new Color(0.08f, 0.04f, 0.14f, 0.7f));
        Img(pill.transform, "Icon", S("icon_coin"), new Vector2(0f, 0.5f), new Vector2(50f, 0f), new Vector2(84f, 84f));
        return Txt(pill.transform, "Coins", "0", 52, new Vector2(0f, 0.5f), new Vector2(185f, 0f), new Vector2(200f, 80f), Color.white, TextAlignmentOptions.Left);
    }

    static RectTransform Panel(Transform parent, string name, Vector2 pos, Vector2 size, Color fill, Color border)
    {
        var img = Img(parent, name, gloss, new Vector2(0.5f, 0.5f), pos, size, fill, true);
        var ring = Img(img.transform, "Border", outline, Vector2.zero, Vector2.zero, Vector2.zero, border);
        Stretch(ring.rectTransform, 0f);
        return img.rectTransform;
    }

    /// <summary>A button made from an atlas sprite (aspect kept), with press feel.</summary>
    static Button SpriteButton(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, float width)
    {
        float h = sprite ? width * sprite.rect.height / sprite.rect.width : width;
        var img = Img(parent, name, sprite, anchor, pos, new Vector2(width, h), Color.white, true);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors; cb.pressedColor = new Color(0.85f, 0.85f, 0.85f); b.colors = cb;
        img.gameObject.AddComponent<UIButtonFeel>();
        return b;
    }

    /// <summary>A procedural rounded button in the atlas colours (for buttons the atlas does not have).</summary>
    static Button ProcButton(Transform parent, string name, string label, Color color, Vector2 anchor, Vector2 pos, Vector2 size, Sprite icon = null)
    {
        var img = Img(parent, name, gloss, anchor, pos, size, color, true);
        var ring = Img(img.transform, "Border", outline, Vector2.zero, Vector2.zero, Vector2.zero, DarkPurple);
        Stretch(ring.rectTransform, 0f);
        float textX = 0f;
        if (icon)
        {
            Img(img.transform, "Icon", icon, new Vector2(0f, 0.5f), new Vector2(size.y * 0.55f, 0f), new Vector2(size.y * 0.7f, size.y * 0.7f));
            textX = size.y * 0.35f;
        }
        Txt(img.transform, "Label", label, Mathf.Min(54f, size.y * 0.42f), new Vector2(0.5f, 0.5f), new Vector2(textX, 0f), new Vector2(size.x - 20f, size.y), Color.white, TextAlignmentOptions.Center);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        img.gameObject.AddComponent<UIButtonFeel>();
        return b;
    }

    /// <summary>An atlas panel/card at a given width (height from the sprite's aspect).</summary>
    static RectTransform AtlasPanel(Transform parent, string name, string sprite, Vector2 pos, float width)
    {
        var s = S(sprite);
        var m = meta[sprite];
        var img = Img(parent, name, s, new Vector2(0.5f, 0.5f), pos, new Vector2(width, width * m.h / m.w), Color.white, true, false);
        return img.rectTransform;
    }

    /// <summary>A child rect covering an area given in UI-atlas pixel coordinates.</summary>
    static RectTransform Over(RectTransform panel, string sprite, float ax0, float ay0, float ax1, float ay1, string name)
    {
        var m = meta[sprite];
        var rt = Rect(panel, name, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        rt.anchorMin = new Vector2((ax0 - m.x) / m.w, 1f - (ay1 - m.y) / m.h);
        rt.anchorMax = new Vector2((ax1 - m.x) / m.w, 1f - (ay0 - m.y) / m.h);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    /// <summary>An invisible button over a button painted in the atlas art; it darkens when pressed.</summary>
    static Button OverButton(RectTransform panel, string sprite, float ax0, float ay0, float ax1, float ay1, string name, bool roundShape = false)
    {
        var rt = Over(panel, sprite, ax0, ay0, ax1, ay1, name);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = roundShape ? circle : round;
        img.type = roundShape ? Image.Type.Simple : Image.Type.Sliced;
        img.color = Color.black;
        img.raycastTarget = true;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = new Color(1f, 1f, 1f, 0f);
        cb.highlightedColor = new Color(1f, 1f, 1f, 0.06f);
        cb.selectedColor = new Color(1f, 1f, 1f, 0f);
        cb.pressedColor = new Color(1f, 1f, 1f, 0.3f);
        cb.disabledColor = new Color(1f, 1f, 1f, 0.45f);
        cb.fadeDuration = 0.05f;
        b.colors = cb;
        rt.gameObject.AddComponent<UIButtonFeel>();
        return b;
    }
}
