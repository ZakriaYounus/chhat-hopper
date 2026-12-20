using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generates the ten zones as LevelData (deterministic: same seed = same level).
/// Zones 1-5 come from Assignment 2, section 3; zones 6-10 were added for the semester project.
/// Edit the resulting assets by hand afterwards if you want to fine-tune a zone.
/// </summary>
public static class ChhatHopperZones
{
    public class Spec
    {
        public string name, description;
        public ZoneTheme theme;
        public Color sky;
        public float goal;
        public int seed;
        public float gapMin, gapMax, lenMin, lenMax, heightVar;
        public int wideEvery;          // every Nth gap is wide and preceded by a water-tank roof (0 = none)
        public float wideGap = 8f;
        public float clothChance, tankChance, plainChance;
        public float sideDensity;
        public float fuelEvery = 80f;
        public float stringsEvery;     // 0 = no kite strings
        public float allLanesChance = 0.4f;
        public bool boss;
        public StarRule starRule;
        public int starTarget;
        public int coinsForStar2;
        public bool extraCoins;
        public float stairsChance;     // chance a section is a staircase of rising roofs
        public float hopsChance;       // chance a section is a rhythm run of short roofs
        public float pigeonsEvery;     // 0 = no pigeon flocks
        public float pigeonSweepChance = 0.6f;
    }

    public static Spec[] Specs() => new[]
    {
        new Spec { name = "Zone 1 - Gully Start", description = "Learn the take-off tap, the jetpack and the landing tap.",
            theme = ZoneTheme.Gully, sky = Hex("6EC6FF"), goal = 300, seed = 11, stairsChance = 0.08f, hopsChance = 0.12f,
            gapMin = 3.5f, gapMax = 5f, lenMin = 14, lenMax = 20, heightVar = 0.4f, sideDensity = 0.35f,
            starRule = StarRule.PerfectStreak, starTarget = 3, coinsForStar2 = 40 },
        new Spec { name = "Zone 2 - Haveli Roofs", description = "Wide gaps: use the water-tank roofs to bounce high.",
            theme = ZoneTheme.Haveli, sky = Hex("6EC6FF"), goal = 500, seed = 22, stairsChance = 0.14f, hopsChance = 0.12f,
            gapMin = 4f, gapMax = 5.5f, lenMin = 12, lenMax = 18, heightVar = 0.5f, wideEvery = 3, wideGap = 8f,
            tankChance = 0.15f, sideDensity = 0.55f, fuelEvery = 75f,
            starRule = StarRule.WaterTankLandings, starTarget = 2, coinsForStar2 = 65 },
        new Spec { name = "Zone 3 - Kite Sky", description = "Kite strings cut your fuel. High route or low route?",
            theme = ZoneTheme.KiteSky, sky = Hex("8FD3FF"), goal = 700, seed = 33, stairsChance = 0.14f, hopsChance = 0.16f,
            gapMin = 4f, gapMax = 6f, lenMin = 12, lenMax = 18, heightVar = 0.6f, wideEvery = 5, wideGap = 7.5f,
            clothChance = 0.25f, tankChance = 0.1f, sideDensity = 0.6f, fuelEvery = 70f, stringsEvery = 34f,
            starRule = StarRule.NoKiteStringHits, starTarget = 0, coinsForStar2 = 90 },
        new Spec { name = "Zone 4 - Food Street", description = "A calm street full of coins. Chain perfect landings!",
            theme = ZoneTheme.FoodStreet, sky = Hex("7CCBFF"), goal = 850, seed = 44, stairsChance = 0.10f, hopsChance = 0.25f,
            gapMin = 3f, gapMax = 4.2f, lenMin = 16, lenMax = 24, heightVar = 0.3f, plainChance = 0.35f,
            sideDensity = 0.7f, fuelEvery = 90f, extraCoins = true,
            starRule = StarRule.PerfectStreakRefills, starTarget = 2, coinsForStar2 = 130 },
        new Spec { name = "Zone 5 - Shahi Qila", description = "Boss: the Giant Patang swoops down your row. Dodge it!",
            theme = ZoneTheme.ShahiQila, sky = Hex("F4A35E"), goal = 1100, seed = 55, stairsChance = 0.18f, hopsChance = 0.18f,
            gapMin = 4.5f, gapMax = 6.5f, lenMin = 12, lenMax = 18, heightVar = 0.6f, wideEvery = 4, wideGap = 8.5f,
            clothChance = 0.15f, tankChance = 0.15f, sideDensity = 0.55f, fuelEvery = 65f, stringsEvery = 48f, boss = true,
            starRule = StarRule.NoBossHits, starTarget = 0, coinsForStar2 = 150 },
        // ---- Semester project: zones 6-10 (pigeon flocks are the new hazard, then everything combined)
        new Spec { name = "Zone 6 - Kabootar Chowk", description = "Pigeon flocks fly across the rows. Read their rhythm, pick a row.",
            theme = ZoneTheme.FoodStreet, sky = Hex("86CFFF"), goal = 900, seed = 66, stairsChance = 0.08f, hopsChance = 0.14f,
            gapMin = 3.8f, gapMax = 5.2f, lenMin = 14, lenMax = 20, heightVar = 0.4f, plainChance = 0.2f, sideDensity = 0.65f,
            fuelEvery = 80f, pigeonsEvery = 60f, pigeonSweepChance = 0.4f,
            starRule = StarRule.NoPigeonHits, starTarget = 0, coinsForStar2 = 140 },
        new Spec { name = "Zone 7 - Haveli Winds", description = "Wide gaps and sweeping flocks: bounce high on the water tanks.",
            theme = ZoneTheme.Haveli, sky = Hex("9AD8FF"), goal = 1000, seed = 77, stairsChance = 0.16f, hopsChance = 0.12f,
            gapMin = 4.4f, gapMax = 6f, lenMin = 12, lenMax = 18, heightVar = 0.6f, wideEvery = 3, wideGap = 8.5f,
            tankChance = 0.2f, sideDensity = 0.6f, fuelEvery = 70f, pigeonsEvery = 55f, pigeonSweepChance = 0.7f,
            starRule = StarRule.WaterTankLandings, starTarget = 4, coinsForStar2 = 160 },
        new Spec { name = "Zone 8 - Dor Bazaar", description = "Kite strings above, pigeons below. Stay in the middle of the sky.",
            theme = ZoneTheme.KiteSky, sky = Hex("FFC78A"), goal = 1150, seed = 88, stairsChance = 0.12f, hopsChance = 0.2f,
            gapMin = 4.2f, gapMax = 6f, lenMin = 12, lenMax = 17, heightVar = 0.6f, wideEvery = 5, wideGap = 8f,
            clothChance = 0.25f, tankChance = 0.12f, sideDensity = 0.6f, fuelEvery = 68f, stringsEvery = 38f, pigeonsEvery = 70f,
            starRule = StarRule.NoKiteStringHits, starTarget = 0, coinsForStar2 = 180 },
        new Spec { name = "Zone 9 - Badshahi Dusk", description = "A long sunset run with fast rhythm roofs. Chain perfect bounces!",
            theme = ZoneTheme.ShahiQila, sky = Hex("F59A6B"), goal = 1300, seed = 99, stairsChance = 0.14f, hopsChance = 0.28f,
            gapMin = 4f, gapMax = 5.8f, lenMin = 13, lenMax = 19, heightVar = 0.5f, wideEvery = 4, wideGap = 8.5f,
            tankChance = 0.15f, clothChance = 0.1f, sideDensity = 0.6f, fuelEvery = 65f, stringsEvery = 55f, pigeonsEvery = 65f,
            starRule = StarRule.PerfectStreak, starTarget = 6, coinsForStar2 = 200 },
        new Spec { name = "Zone 10 - Basant Finale", description = "The Giant Patang returns with every hazard. Win Basant!",
            theme = ZoneTheme.ShahiQila, sky = Hex("E98A7A"), goal = 1500, seed = 110, stairsChance = 0.16f, hopsChance = 0.2f,
            gapMin = 4.5f, gapMax = 6.4f, lenMin = 12, lenMax = 18, heightVar = 0.6f, wideEvery = 4, wideGap = 8.5f,
            clothChance = 0.15f, tankChance = 0.18f, sideDensity = 0.6f, fuelEvery = 62f, stringsEvery = 50f, pigeonsEvery = 80f, boss = true,
            starRule = StarRule.NoBossHits, starTarget = 0, coinsForStar2 = 230 },
    };

    public static void Fill(LevelData l, Spec s, RoofType plain, RoofType tin, RoofType tank, RoofType cloth)
    {
        var rng = new System.Random(s.seed);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        l.zoneName = s.name;
        l.description = s.description;
        l.theme = s.theme;
        l.skyColor = s.sky;
        l.goalDistance = s.goal;
        l.milestoneEvery = 50f;
        l.laneWidth = 3.4f;
        l.roofWidth = 3f;
        l.takeoffLineZ = 28f;
        l.hasBossKite = s.boss;
        l.thirdStarRule = s.starRule;
        l.thirdStarTarget = s.starTarget;
        l.coinsForSecondStar = s.coinsForStar2;
        l.roofs = new List<RoofSegment>();
        l.coinArcs = new List<CoinArc>();
        l.fuelCans = new List<PickupSpot>();
        l.kiteStrings = new List<KiteStringSpot>();
        l.pigeons = new List<PigeonSpot>();

        // Run-up roof and the main (middle) row.
        l.roofs.Add(Seg(0, 0f, 30.5f, 0f, plain));
        l.coinArcs.Add(Arc(0, 29f, 33.5f, 1.2f, 2.5f, 4));
        float z = 34f;
        int gapIndex = 0;
        float nextFuel = s.fuelEvery;
        while (z < s.goal - 12f)
        {
            gapIndex++;
            // Set pieces keep long zones varied: a staircase to climb, or a quick rhythm of short roofs.
            double piece = rng.NextDouble();
            if (gapIndex > 2 && z < s.goal - 60f && piece < s.stairsChance + s.hopsChance)
            {
                bool stairs = piece < s.stairsChance;
                int count = stairs ? 4 : rng.Next(4, 7);
                for (int k = 0; k < count; k++)
                {
                    float pieceLen = stairs ? R(7f, 9f) : R(5f, 6.5f);
                    float pieceH = stairs ? 0.55f * k : Mathf.Round(R(-0.2f, 0.2f) * 10f) / 10f;
                    l.roofs.Add(Seg(0, z, pieceLen, pieceH, k == count - 1 && stairs ? tank : tin));
                    l.coinArcs.Add(Arc(0, z + 1f, z + pieceLen - 1f, pieceH + 1.2f, stairs ? 0.4f : 1.2f, stairs ? 4 : 3));
                    z += pieceLen;
                    float g = stairs ? R(2.8f, 3.4f) : R(3.4f, 4.2f);
                    if (k == count - 1) g = R(s.gapMin, s.gapMax);
                    z += g;
                }
                continue;
            }
            bool wideNext = s.wideEvery > 0 && gapIndex % s.wideEvery == 0;
            RoofType type = tin;
            double r = rng.NextDouble();
            if (wideNext) type = tank;
            else if (r < s.tankChance) type = tank;
            else if (r < s.tankChance + s.clothChance) type = cloth;
            else if (r < s.tankChance + s.clothChance + s.plainChance) type = plain;

            float len = R(s.lenMin, s.lenMax);
            float h = Mathf.Round(R(-s.heightVar, s.heightVar) * 10f) / 10f;
            l.roofs.Add(Seg(0, z, len, h, type));
            if (s.extraCoins) l.coinArcs.Add(Arc(0, z + 3f, z + len - 3f, h + 1f, 0.6f, 6));
            z += len;

            float gap = wideNext ? s.wideGap : R(s.gapMin, s.gapMax);
            l.coinArcs.Add(Arc(0, z - 2f, z + gap + 2f, h + 1.2f, wideNext ? 3.5f : 2.5f, 5));
            if (z > nextFuel)
            {
                l.fuelCans.Add(new PickupSpot { lane = 0, z = z + gap * 0.5f, height = h + 2.6f });
                nextFuel += s.fuelEvery;
            }
            z += gap;
        }
        // Goal roof: long and flat, the flag is on it.
        l.roofs.Add(Seg(0, z, s.goal - z + 40f, 0f, plain));

        // Side rows (Roof Choice): back row (-1) and front row (+1).
        RoofType[] sideTypes = s.theme == ZoneTheme.Gully ? new[] { tin, tank } : new[] { tank, cloth, tin, tank };
        for (int lane = -1; lane <= 1; lane += 2)
        {
            float sz = 38f + R(0f, 8f);
            while (sz < s.goal - 10f)
            {
                if (rng.NextDouble() < s.sideDensity)
                {
                    float len = R(8f, 16f);
                    float h = Mathf.Round(R(-0.4f, 0.7f) * 10f) / 10f;
                    l.roofs.Add(Seg(lane, sz, len, h, sideTypes[rng.Next(sideTypes.Length)]));
                    if (rng.NextDouble() < 0.6) l.coinArcs.Add(Arc(lane, sz + 1.5f, sz + len - 1.5f, h + 1.4f, 1.2f, 5));
                    sz += len + R(3f, 6f);
                }
                else sz += R(6f, 12f);
            }
        }

        // Pigeon flocks (Zone 6 onwards): low over the roofs, between the kite strings.
        if (s.pigeonsEvery > 0f)
        {
            for (float pz = 90f; pz < s.goal - 30f; pz += s.pigeonsEvery * R(0.8f, 1.2f))
                l.pigeons.Add(new PigeonSpot { lane = rng.Next(-1, 2), z = pz, height = R(2.1f, 3f), sweeps = rng.NextDouble() < s.pigeonSweepChance });
        }

        // Kite strings across the sky (Zone 3 and 5).
        if (s.stringsEvery > 0f)
        {
            for (float kz = 70f; kz < s.goal - 25f; kz += s.stringsEvery * R(0.8f, 1.2f))
            {
                int lane = rng.NextDouble() < s.allLanesChance ? 2 : rng.Next(-1, 2);
                l.kiteStrings.Add(new KiteStringSpot { lane = lane, z = kz, height = R(3.3f, 4.1f) });
            }
        }
    }

    static RoofSegment Seg(int lane, float start, float length, float height, RoofType type)
        => new RoofSegment { lane = lane, startZ = start, length = length, height = height, type = type };

    static CoinArc Arc(int lane, float start, float end, float baseH, float arcH, int count)
        => new CoinArc { lane = lane, startZ = start, endZ = end, baseHeight = baseH, arcHeight = arcH, count = count };

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        return c;
    }
}
