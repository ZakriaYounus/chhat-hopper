using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Turns a LevelData asset into the playable zone: buildings with roofs (boxes, for clean collisions),
/// dressed with sprites cut from the prop atlas (water tanks, havelis, kites, pigeons, truck-art panels...),
/// coins from an object pool, fuel cans, kite strings, the boss kite, milestone arches and the goal.
/// </summary>
public class LevelBuilder : MonoBehaviour
{
    [Header("Materials")]
    [Tooltip("A URP Lit material; it is copied and recoloured for each colour.")]
    [SerializeField] Material baseMaterial;
    [Tooltip("Unlit sprite material for all world sprites.")]
    [SerializeField] Material spriteMaterial;
    [SerializeField] Material lineMaterial;
    [Tooltip("URP Lit material with the haveli brick + window texture (one tile = 4 m x 8 m).")]
    [SerializeField] Material wallMaterial;
    [SerializeField] float wallTileWidth = 4f;
    [SerializeField] float wallTileHeight = 8f;

    [Header("Colours (Assignment 2 palette)")]
    [SerializeField] Color brickColor = new Color32(0xC2, 0x70, 0x3D, 0xFF);
    [SerializeField] Color brickColorDark = new Color32(0xA0, 0x58, 0x2E, 0xFF);
    [SerializeField] Color takeoffLineColor = new Color(0.9f, 0.1f, 0.1f);
    [SerializeField] Color milestoneColor = new Color32(0x2E, 0x8B, 0x57, 0xFF);
    [SerializeField] Color poleColor = new Color(0.35f, 0.25f, 0.18f);
    [SerializeField] Color streetColor = new Color(0.25f, 0.22f, 0.2f);
    [SerializeField] Color[] clothColors =
    {
        new Color32(0xE8, 0x4A, 0x8A, 0xFF), new Color32(0xF2, 0xA9, 0x00, 0xFF),
        new Color32(0x2E, 0x8B, 0x57, 0xFF), new Color32(0x3A, 0x8E, 0xE6, 0xFF)
    };

    [Header("Sprites: gameplay")]
    [SerializeField] Sprite coinSprite;
    [SerializeField] Sprite fuelSprite;
    [SerializeField] Sprite milestoneFlagSprite;
    [SerializeField] Sprite goalFlagSprite;
    [SerializeField] Sprite bossKiteSprite;
    [SerializeField] Sprite warningSprite;
    [Tooltip("Animator Controller of the boss kite (Hover / Warning / Swoop states).")]
    [SerializeField] RuntimeAnimatorController bossAnimator;

    [Header("Sprites: roof props")]
    [SerializeField] Sprite[] waterTankSprites;
    [SerializeField] Sprite[] tinRoofPropSprites;
    [SerializeField] Sprite[] plainRoofPropSprites;
    [SerializeField] Sprite pigeonSprite;
    [SerializeField] Sprite[] wallDecalSprites;
    [SerializeField] Sprite[] foodStreetRoofSprites;

    [Header("Sprites: background")]
    [SerializeField] Sprite[] skylineSprites;
    [SerializeField] Sprite[] fortSprites;
    [SerializeField] Sprite[] kiteSprites;
    [SerializeField] Sprite cloudSprite;
    [SerializeField] Sprite birdsSprite;
    [SerializeField] Sprite flyingPigeonSprite;

    [Header("Shapes")]
    [SerializeField] float buildingBottom = -20f;
    [SerializeField] float roofCapThickness = 0.25f;
    [SerializeField] float coinRadius = 0.6f;
    [SerializeField] float fuelRadius = 0.8f;
    [SerializeField] float coinSize = 0.8f;

    [Header("Background")]
    [SerializeField] int decorSeed = 7;
    [SerializeField] int kiteCount = 22;
    [SerializeField] int cloudCount = 10;
    [SerializeField] float decorPastGoal = 60f;

    readonly Dictionary<Color, Material> materialCache = new Dictionary<Color, Material>();
    Transform root;
    LevelData level;
    System.Random rng;
    ObjectPool<Pickup> coinPool;

    public BossKite Boss { get; private set; }

    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    public void Build(LevelData data, Transform player)
    {
        level = data;
        rng = new System.Random(decorSeed + (int)data.goalDistance);
        root = new GameObject("Level (built at runtime)").transform;
        CreateCoinPool();

        foreach (var seg in level.roofs) BuildRoof(seg);
        BuildTakeoffLine();
        foreach (var arc in level.coinArcs) BuildCoinArc(arc);
        foreach (var can in level.fuelCans) BuildFuelCan(can);
        foreach (var ks in level.kiteStrings) BuildKiteString(ks);
        for (int i = 0; i < level.pigeons.Count; i++) BuildPigeons(level.pigeons[i], i);
        for (float d = level.milestoneEvery; d < level.goalDistance; d += level.milestoneEvery) BuildArch(level.startZ + d, false);
        BuildArch(level.startZ + level.goalDistance, true);
        if (level.hasBossKite) BuildBoss(player);
        BuildBackground();
    }

    float LaneX(int lane) => lane * level.laneWidth;

    // ---------------------------------------------------------------- object pool (coins)
    void CreateCoinPool()
    {
        coinPool = new ObjectPool<Pickup>(
            createFunc: CreateCoin,
            actionOnGet: c => c.gameObject.SetActive(true),
            actionOnRelease: c => c.gameObject.SetActive(false),
            actionOnDestroy: c => Destroy(c.gameObject),
            collectionCheck: false, defaultCapacity: 64, maxSize: 256);
    }

    Pickup CreateCoin()
    {
        var go = new GameObject("Coin");
        go.transform.SetParent(root);
        var sphere = go.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = coinRadius;
        var p = go.AddComponent<Pickup>();
        p.Setup(PickupKind.Coin, 1f, c => coinPool.Release(c));
        SpriteChild(go.transform, coinSprite, coinSize, Vector3.zero, false, 0f, true);
        return p;
    }

    // ---------------------------------------------------------------- roofs
    void BuildRoof(RoofSegment seg)
    {
        float x = LaneX(seg.lane);
        float top = seg.height;
        float midZ = seg.startZ + seg.length * 0.5f;
        float w = level.roofWidth;

        var building = new GameObject($"Roof_{(seg.type ? seg.type.displayName : "None")}_{seg.startZ:0}");
        building.transform.SetParent(root);
        building.transform.position = new Vector3(x, (top + buildingBottom) * 0.5f, midZ);

        // One box collider for the whole building: its top face is the roof.
        var col = building.AddComponent<BoxCollider>();
        col.size = new Vector3(w, top - buildingBottom, seg.length);
        building.AddComponent<Roof>().Setup(seg.type);

        Color wall = rng.NextDouble() < 0.5 ? brickColor : brickColorDark;
        Box(building.transform, "Walls", new Vector3(x, (top - roofCapThickness + buildingBottom) * 0.5f, midZ),
            new Vector3(w, top - roofCapThickness - buildingBottom, seg.length), wall);
        // Textured brick faces (front and both sides) so buildings read as old Lahore havelis, not boxes.
        float wallTop = top - roofCapThickness;
        Color tint = Color.Lerp(Color.white, wall, 0.35f);
        WallQuad(building.transform, new Vector3(x, 0f, seg.startZ - 0.01f), 0f, w, wallTop, tint);
        WallQuad(building.transform, new Vector3(x - w * 0.5f - 0.01f, 0f, midZ), 90f, seg.length, wallTop, tint);
        WallQuad(building.transform, new Vector3(x + w * 0.5f + 0.01f, 0f, midZ), -90f, seg.length, wallTop, tint);
        Color roofColor = seg.type ? seg.type.roofColor : Color.gray;
        Box(building.transform, "RoofCap", new Vector3(x, top - roofCapThickness * 0.5f, midZ),
            new Vector3(w + 0.1f, roofCapThickness, seg.length + 0.1f), roofColor);
        // Low parapet on the outer sides so the roof reads as a Lahore chhat.
        Box(building.transform, "ParapetL", new Vector3(x - w * 0.5f + 0.05f, top + 0.12f, midZ), new Vector3(0.1f, 0.24f, seg.length), wall);
        Box(building.transform, "ParapetR", new Vector3(x + w * 0.5f - 0.05f, top + 0.12f, midZ), new Vector3(0.1f, 0.24f, seg.length), wall);

        // Truck-art panel on the front wall, seen while flying towards the building.
        if (wallDecalSprites != null && wallDecalSprites.Length > 0 && rng.NextDouble() < 0.6)
        {
            var decal = Pick(wallDecalSprites);
            var d = SpriteChild(building.transform, decal, Mathf.Min(2.2f, w * 0.75f), Vector3.zero, false, 0f, false);
            d.transform.position = new Vector3(x, top - 1.7f, seg.startZ - 0.03f);
        }

        if (seg.type == null) return;
        float edge = w * 0.5f - 0.4f;
        switch (seg.type.prop)
        {
            case RoofProp.TinSheets:
                for (float z = seg.startZ + 0.5f; z < seg.startZ + seg.length; z += 1f)
                    Box(building.transform, "Rib", new Vector3(x, top + 0.02f, z), new Vector3(w, 0.04f, 0.12f), roofColor * 0.8f);
                if (rng.NextDouble() < 0.5) RoofSprite(building.transform, Pick(tinRoofPropSprites), x + (rng.NextDouble() < 0.5 ? -edge : edge), top, seg.startZ + R(2f, seg.length - 2f), 1.2f);
                break;

            case RoofProp.WaterTanks:
                int i = 0;
                for (float z = seg.startZ + 2f; z < seg.startZ + seg.length - 1f; z += 4.5f, i++)
                    RoofSprite(building.transform, Pick(waterTankSprites), x + (i % 2 == 0 ? edge : -edge), top, z, R(1.7f, 2.4f));
                break;

            case RoofProp.Clothesline:
                float[] sides = { -w * 0.5f + 0.15f, w * 0.5f - 0.15f };
                foreach (float s in sides)
                {
                    float z0 = seg.startZ + 1f, z1 = seg.startZ + seg.length - 1f;
                    Box(building.transform, "Pole", new Vector3(x + s, top + 1f, z0), new Vector3(0.1f, 2f, 0.1f), poleColor);
                    Box(building.transform, "Pole", new Vector3(x + s, top + 1f, z1), new Vector3(0.1f, 2f, 0.1f), poleColor);
                    Box(building.transform, "Line", new Vector3(x + s, top + 1.95f, (z0 + z1) * 0.5f), new Vector3(0.03f, 0.03f, z1 - z0), Color.white);
                    int k = 0;
                    for (float z = z0 + 1f; z < z1 - 0.5f; z += 1.4f, k++)
                        Box(building.transform, "Cloth", new Vector3(x + s, top + 1.55f, z), new Vector3(0.05f, 0.75f, 0.9f), clothColors[k % clothColors.Length]);
                }
                break;

            default:
                if (level.theme == ZoneTheme.FoodStreet && foodStreetRoofSprites != null && foodStreetRoofSprites.Length > 0 && rng.NextDouble() < 0.7)
                    RoofSprite(building.transform, Pick(foodStreetRoofSprites), x + (rng.NextDouble() < 0.5 ? -edge : edge), top, seg.startZ + R(3f, Mathf.Max(3.5f, seg.length - 3f)), 2.2f);
                else if (plainRoofPropSprites != null && plainRoofPropSprites.Length > 0 && rng.NextDouble() < 0.5)
                    RoofSprite(building.transform, Pick(plainRoofPropSprites), x + (rng.NextDouble() < 0.5 ? -edge : edge), top, seg.startZ + R(2f, Mathf.Max(2.5f, seg.length - 2f)), 1.6f);
                break;
        }

        if (pigeonSprite && rng.NextDouble() < 0.25)
            RoofSprite(building.transform, pigeonSprite, x + (rng.NextDouble() < 0.5 ? -edge : edge), top + 0.2f, seg.startZ + R(1f, seg.length - 1f), 0.5f);
    }

    void BuildTakeoffLine()
    {
        float h = 0f;
        foreach (var seg in level.roofs)
            if (seg.lane == 0 && level.takeoffLineZ >= seg.startZ && level.takeoffLineZ <= seg.startZ + seg.length) h = seg.height;
        Box(root, "TakeoffLine", new Vector3(0f, h + 0.02f, level.takeoffLineZ), new Vector3(level.roofWidth, 0.04f, 0.5f), takeoffLineColor);
    }

    // ---------------------------------------------------------------- pickups and hazards
    void BuildCoinArc(CoinArc arc)
    {
        for (int i = 0; i < arc.count; i++)
        {
            float t = arc.count == 1 ? 0.5f : (float)i / (arc.count - 1);
            float z = Mathf.Lerp(arc.startZ, arc.endZ, t);
            float y = arc.baseHeight + Mathf.Sin(t * Mathf.PI) * arc.arcHeight;
            coinPool.Get().Place(new Vector3(LaneX(arc.lane), y, z));
        }
    }

    void BuildFuelCan(PickupSpot spot)
    {
        var go = new GameObject("FuelCan");
        go.transform.SetParent(root);
        go.transform.position = new Vector3(LaneX(spot.lane), spot.height, spot.z);
        var sphere = go.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = fuelRadius;
        go.AddComponent<Pickup>().Setup(PickupKind.Fuel, level.fuelCanAmount);
        SpriteChild(go.transform, fuelSprite, 1.1f, Vector3.zero, true, 8f, false);
    }

    void BuildKiteString(KiteStringSpot ks)
    {
        bool all = ks.lane < -1 || ks.lane > 1;
        float half = all ? level.laneWidth * 1.5f + level.roofWidth * 0.5f : level.roofWidth * 0.5f + 0.4f;
        float cx = all ? 0f : LaneX(ks.lane);
        var go = new GameObject($"KiteString_{ks.z:0}");
        go.transform.SetParent(root);
        go.transform.position = new Vector3(cx, ks.height, ks.z);

        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(half * 2f, 0.5f, 0.6f);

        var line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 12;
        line.widthMultiplier = 0.05f;
        line.material = lineMaterial;
        line.startColor = line.endColor = new Color(1f, 0.95f, 0.85f);
        Vector3 a = new Vector3(cx - half - 1.5f, ks.height + 2.5f, ks.z);
        Vector3 b = new Vector3(cx + half + 1.5f, ks.height + 0.5f, ks.z);
        for (int i = 0; i < line.positionCount; i++) line.SetPosition(i, Vector3.Lerp(a, b, i / (line.positionCount - 1f)));
        go.AddComponent<KiteString>().Setup(line, level.kiteStringFuelCut);

        // The kite that pulls the string, high on one side.
        if (kiteSprites != null && kiteSprites.Length > 0)
        {
            var kite = SpriteChild(go.transform, Pick(kiteSprites), 1.6f, Vector3.zero, true, 10f, false);
            kite.transform.position = a + Vector3.up * 0.9f;
        }
    }

    void BuildPigeons(PigeonSpot spot, int index)
    {
        var go = new GameObject($"Pigeons_{spot.z:0}");
        go.transform.SetParent(root);
        go.transform.position = new Vector3(LaneX(spot.lane), spot.height, spot.z);
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(2.2f, 1.4f, 1.2f);
        var birds = new Transform[4];
        for (int i = 0; i < birds.Length; i++)
        {
            var b = SpriteChild(go.transform, flyingPigeonSprite ? flyingPigeonSprite : pigeonSprite, 0.75f,
                new Vector3((i - 1.5f) * 0.55f, 0f, (i % 2) * 0.4f), true, 12f, false);
            birds[i] = b.transform;
        }
        go.AddComponent<PigeonFlock>().Setup(level.laneWidth, spot.sweeps, birds, index * 1.9f);
    }

    void BuildBoss(Transform player)
    {
        var go = new GameObject("BossKite_GiantPatang");
        go.transform.SetParent(root);
        go.transform.position = new Vector3(0f, 10f, level.playerStartZ + 40f);
        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        var sphere = go.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = 1.5f;
        // The sprite sits under "Visual", which the Animator scales and bobs (Hover / Warning / Swoop states).
        var visual = new GameObject("Visual").transform;
        visual.SetParent(go.transform, false);
        SpriteChild(visual, bossKiteSprite, 4.2f, Vector3.zero, true, 6f, false);
        if (bossAnimator)
        {
            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = bossAnimator;
            anim.applyRootMotion = false;   // BossKite moves the kite; the Animator only animates "Visual"
        }

        var warn = new GameObject("BossWarning");
        warn.transform.SetParent(root);
        var wr = SpriteChild(warn.transform, warningSprite, 2.6f, Vector3.up * 1.2f, true, 0f, false);
        wr.GetComponent<SpriteRenderer>().color = new Color(1f, 0.25f, 0.25f, 0.9f);
        warn.SetActive(false);

        Boss = go.AddComponent<BossKite>();
        Boss.Setup(player, level.laneWidth, level.bossSwoopInterval, level.startZ + level.goalDistance, warn);
    }

    // ---------------------------------------------------------------- milestones and goal
    void BuildArch(float z, bool isGoal)
    {
        float halfSpan = level.laneWidth * 1.5f + level.roofWidth * 0.5f + 0.4f;
        float height = 12f; // above the chase camera, so it never flies through the banner
        var arch = new GameObject(isGoal ? "GoalArch" : $"Milestone_{z:0}");
        arch.transform.SetParent(root);
        Box(arch.transform, "PoleL", new Vector3(-halfSpan, (height + buildingBottom) * 0.5f, z), new Vector3(0.3f, height - buildingBottom, 0.3f), poleColor);
        Box(arch.transform, "PoleR", new Vector3(halfSpan, (height + buildingBottom) * 0.5f, z), new Vector3(0.3f, height - buildingBottom, 0.3f), poleColor);

        Sprite flag = isGoal ? goalFlagSprite : milestoneFlagSprite;
        if (flag)
        {
            SpriteChild(arch.transform, flag, 2.2f, Vector3.zero, true, 0f, false).transform.position = new Vector3(-halfSpan, height + 1.1f, z);
            SpriteChild(arch.transform, flag, 2.2f, Vector3.zero, true, 0f, false).transform.position = new Vector3(halfSpan, height + 1.1f, z);
        }
        if (!isGoal)
        {
            Box(arch.transform, "Banner", new Vector3(0f, height - 0.4f, z), new Vector3(halfSpan * 2f, 0.8f, 0.1f), milestoneColor);
            return;
        }
        int squares = 14;
        float size = halfSpan * 2f / squares;
        for (int row = 0; row < 2; row++)
        for (int i = 0; i < squares; i++)
        {
            Color sq = (i + row) % 2 == 0 ? Color.white : Color.black;
            Box(arch.transform, "Check", new Vector3(-halfSpan + size * (i + 0.5f), height - 0.3f - row * size, z), new Vector3(size, size, 0.1f), sq);
        }
    }

    // ---------------------------------------------------------------- background
    void BuildBackground()
    {
        var decor = new GameObject("Background").transform;
        decor.SetParent(root);
        float end = level.startZ + level.goalDistance + decorPastGoal;
        float sideStart = level.laneWidth * 1.5f + level.roofWidth * 0.5f + 2.5f;

        Box(decor, "Street", new Vector3(0f, buildingBottom, end * 0.5f), new Vector3(240f, 0.2f, end + 120f), streetColor);

        Sprite[] near = level.theme == ZoneTheme.ShahiQila && fortSprites != null && fortSprites.Length > 0 ? fortSprites : skylineSprites;
        for (int side = -1; side <= 1; side += 2)
        {
            // Near row: atlas buildings standing on brick bases, so they never float.
            float z = -10f;
            while (z < end)
            {
                Sprite s = Pick(near);
                float h = level.theme == ZoneTheme.ShahiQila ? R(11f, 15f) : R(7f, 11f);
                float w = h * s.bounds.size.x / s.bounds.size.y;
                float bottom = R(-5f, -1.5f);
                float x = side * (sideStart + R(0f, 3f) + w * 0.5f);
                var b = SpriteChild(decor, s, h, Vector3.zero, false, 0f, false);
                b.transform.position = new Vector3(x, bottom + h * 0.5f, z);
                b.transform.rotation = Quaternion.Euler(0f, side * 25f, 0f);
                Box(decor, "Base", new Vector3(x, (bottom + 0.4f + buildingBottom) * 0.5f, z + 0.6f), new Vector3(w * 0.8f, bottom + 0.4f - buildingBottom, 2f), brickColorDark);
                z += w * 0.75f + R(0.5f, 3f);
            }
            // Far row: hazy, bigger, further out.
            z = 0f;
            while (z < end + 40f)
            {
                Sprite s = Pick(skylineSprites);
                float h = R(14f, 22f);
                float w = h * s.bounds.size.x / s.bounds.size.y;
                var b = SpriteChild(decor, s, h, Vector3.zero, false, 0f, false);
                b.transform.position = new Vector3(side * (sideStart + 14f + R(0f, 10f)), R(-6f, -2f) + h * 0.5f, z);
                b.transform.rotation = Quaternion.Euler(0f, side * 15f, 0f);
                b.GetComponent<SpriteRenderer>().color = new Color(0.78f, 0.82f, 0.95f, 0.9f);
                z += w * 0.8f + R(2f, 8f);
            }
        }

        // Sky: Basant kites everywhere, clouds, birds and flying pigeons.
        int kites = level.theme == ZoneTheme.KiteSky ? kiteCount * 2 : kiteCount;
        for (int i = 0; i < kites; i++)
        {
            float side = rng.NextDouble() < 0.5 ? -1f : 1f;
            var k = SpriteChild(decor, Pick(kiteSprites), R(1.2f, 2.4f), Vector3.zero, true, R(6f, 14f), false);
            k.transform.position = new Vector3(side * R(5f, 28f), R(9f, 24f), R(0f, end));
        }
        for (int i = 0; i < cloudCount; i++)
        {
            var c = SpriteChild(decor, cloudSprite, R(5f, 9f), Vector3.zero, true, 0f, false);
            c.transform.position = new Vector3(R(-45f, 45f), R(24f, 34f), R(20f, end + 60f));
            c.GetComponent<Billboard>().Configure(0f, false, R(-0.6f, 0.6f));
        }
        for (int i = 0; i < 6; i++)
        {
            var bird = SpriteChild(decor, i % 2 == 0 ? birdsSprite : flyingPigeonSprite, i % 2 == 0 ? 1.8f : 1.2f, Vector3.zero, true, 0f, false);
            bird.transform.position = new Vector3(R(-25f, 25f), R(12f, 20f), R(10f, end));
            bird.GetComponent<Billboard>().Configure(0f, false, R(-2.5f, 2.5f));
        }
    }

    // ---------------------------------------------------------------- helpers
    Sprite Pick(Sprite[] list) => list[rng.Next(list.Length)];

    /// <summary>A sprite standing on a roof (bottom on the roof top).</summary>
    void RoofSprite(Transform parent, Sprite s, float x, float top, float z, float height)
    {
        if (!s) return;
        var go = SpriteChild(parent, s, height, Vector3.zero, true, 0f, false);
        go.transform.position = new Vector3(x, top + height * 0.5f, z);
    }

    /// <summary>Creates a sprite object scaled to a world height. Billboard = turns to the camera.</summary>
    GameObject SpriteChild(Transform parent, Sprite s, float height, Vector3 localPos, bool billboard, float sway, bool coinSpin)
    {
        var go = new GameObject(s ? s.name : "Sprite");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        if (!s) return go;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (spriteMaterial) sr.sharedMaterial = spriteMaterial;
        float scale = height / s.bounds.size.y;
        go.transform.localScale = Vector3.one * scale;
        if (billboard || coinSpin) go.AddComponent<Billboard>().Configure(sway, coinSpin, 0f);
        return go;
    }

    static MaterialPropertyBlock wallBlock;

    /// <summary>A brick-and-window face. Tiling is set per face so bricks keep their size and a window row sits under the roof.</summary>
    void WallQuad(Transform parent, Vector3 basePos, float yRotation, float width, float top, Color tint)
    {
        if (!wallMaterial) return;
        float height = top - buildingBottom;
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "WallFace";
        DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(basePos.x, buildingBottom + height * 0.5f, basePos.z);
        go.transform.rotation = Quaternion.Euler(0f, yRotation, 0f);
        go.transform.localScale = new Vector3(width, height, 1f);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = wallMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        float tx = width / wallTileWidth, ty = height / wallTileHeight;
        wallBlock ??= new MaterialPropertyBlock();
        wallBlock.SetVector("_BaseMap_ST", new Vector4(tx, ty, (float)rng.NextDouble(), Mathf.Ceil(ty) - ty));
        wallBlock.SetColor("_BaseColor", tint);
        r.SetPropertyBlock(wallBlock);
    }

    GameObject Box(Transform parent, string name, Vector3 worldPos, Vector3 size, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = MaterialFor(color);
        return go;
    }

    Material MaterialFor(Color color)
    {
        if (materialCache.TryGetValue(color, out var mat)) return mat;
        mat = new Material(baseMaterial) { color = color };
        materialCache[color] = mat;
        return mat;
    }
}
