using UnityEngine;

namespace Aetherweave
{
    // The last layer over the plaza, temple, river, hall and burning city (1 Jan): the people, offerings, banks of flowers, arms and ruin that make
    // each feel used, from the painted sheets in BattleStageFill.cs.

    public partial class CourtyardStage
    {
        static Vector2 Seen(float x, float z) { return new Vector2(x * 0.8660254f - (z - 0.7f) * 0.5f, x * 0.5f + (z - 0.7f) * 0.8660254f); }      // the plaza's own axes to the camera's
        void Who1(Near k, Who who, float x, float z, float h = 2.35f, bool flip = false) { var p = Seen(x, z); Stander(k, who, p.x, z > 11.9f ? T : 0f, p.y, h, flip); }
        void Set(Near k, HighArt what, float x, float z, float h, bool flip = false, float y = -1f) { var p = Seen(x, z); Put(k, what, p.x, y >= 0f ? y : z > 11.9f ? T : 0f, p.y, h, flip); }
        void Set(Near k, Goods what, float x, float z, float h, bool flip = false, float y = -1f) { var p = Seen(x, z); Put(k, what, p.x, y >= 0f ? y : z > 11.9f ? T : 0f, p.y, h, flip); }
        void Set(Near k, PlantArt what, float x, float z, float h, bool flip = false, float y = -1f) { var p = Seen(x, z); Put(k, what, p.x, y >= 0f ? y : z > 11.9f ? T : 0f, p.y, h, flip, 1f, 1.1f); }
        void Set(Near k, Yard what, float x, float z, float h, bool flip = false, float y = -1f) { var p = Seen(x, z); Put(k, what, p.x, y >= 0f ? y : z > 11.9f ? T : 0f, p.y, h, flip); }

        void Peopled(Near k, Transform root)
        {
            bool quiet = NightTime || look.mood == StageMood.Storm;
            if (Tower)
            {
                foreach (var q in new[] { new Vector3(-1.0f, 12.6f, 0f), new Vector3(15.4f, 10.2f, 1f) }) Set(k, Yard.Codices, q.x, q.y, 2.3f, q.z > 0f, 0f); Set(k, Yard.Bench, -8.8f, 9.0f, 1.6f, false, 0f); Set(k, Goods.Pots, 2.9f, 11.6f, 1.3f, false, 0f); Set(k, Goods.Flowers, 9.6f, 9.4f, 1.4f, true, 0f); Set(k, HighArt.Blankets, 17.6f, 8.4f, 2.2f, false, 0.3f); Set(k, HighArt.Candles, 5.9f, 10.2f, 0.9f, false, 0f); Set(k, HighArt.Candles, 1.6f, 11.4f, 0.9f, true, 0f); Set(k, HighArt.Shrine, 12.3f, 9.9f, 2.0f, false, 0f); Set(k, Goods.Crates, -10.8f, 6.6f, 1.3f, false, 0f); Set(k, Yard.Satchels, 20.6f, 4.2f, 1.6f, false, 0f); Set(k, Goods.Blankets, 21.4f, 1.0f, 1.3f, false, 0f); Set(k, Goods.Flowers, -10.8f, 3.2f, 1.4f, false, 0f); return;
            }
            if (Palace)
            {
                // the terraces planted thick, trees over them, herons at the pools, the household going about its day
                for (int e = -1; e <= 1; e += 2) for (int j = 0; j < 3; j++) { float y = T + 1.5f * (j + 1), z = 13.9f + j * 2.5f; int n = lod == 0 ? 8 : 14; for (int i = 0; i < n; i++) { float x = 7f + e * (10.8f + i * (lod == 0 ? 2.0f : 1.25f)); int w = (i * 3 + j) % 6; float h = 1.15f + 0.4f * Hash(i * 2f + j); Set(k, w == 0 ? PlantArt.Herbs : w == 1 ? PlantArt.Cosmos : w == 2 ? PlantArt.Dahlia : w == 3 ? PlantArt.Agave : w == 4 ? PlantArt.Herbs : PlantArt.Marigold, x, z, h, i % 2 == 0, y); if (j == 2 && i % 3 == 0) Set(k, PlantArt.Willow, x, z + 1.4f, 3.4f, i % 2 == 0, y); } }
                for (int i = 0; i < 9; i++) { var p = Seen(-22f + i * 7.4f, 23.4f); Put(k, Yard.Crown, p.x, T + 4.4f, p.y, 6.4f, i % 2 == 0, 0.82f, 1.3f); } { var p = Seen(-14.6f, 11.6f); ShadeTree(k, p.x, p.y, 7.2f, 5.6f, 3); p = Seen(28.4f, 5.4f); ShadeTree(k, p.x, p.y, 7.4f, 5.8f, 8); }
                Set(k, PlantArt.Heron, -3.4f, 10.2f, 1.6f, false, 0.45f); Set(k, OwnEgret, 19.6f, 10.0f, 1.5f, true); for (int i = 0; i < 6; i++) Set(k, PlantArt.Lilies, new[] { -6.2f, -3.9f, -1.6f, 15.6f, 18f, 21.4f }[i], 10.1f, 0.7f, i % 2 == 0, 0.44f); Set(k, Goods.Flowers, 2.6f, 9.6f, 1.4f, false, 0f); Set(k, Goods.Flowers, 12.0f, 9.6f, 1.4f, true, 0f); Set(k, Goods.Feathers, 0.6f, 12.3f, 1.8f); Set(k, Goods.Feathers, 13.4f, 12.3f, 1.8f, true); Set(k, Goods.Fruit, 15.2f, 7.6f, 1.2f, false, 0f); Set(k, Goods.Blankets, 17.8f, 6.8f, 1.3f, false, 0f);
                Who1(k, Who.Nobleman, 4.0f, 10.2f, 2.5f); Who1(k, Who.Noblewoman, 10.4f, 10.0f, 2.5f, true); Who1(k, Who.Ocelot, 2.2f, 11.2f, 2.5f); Who1(k, Who.Puma, 12.0f, 11.2f, 2.5f, true); Who1(k, Who.DeerWoman, -9.6f, 8.4f); Who1(k, Who.FawnGirl, 16.6f, 8.4f, 2.25f, true); Who1(k, Who.RabbitWoman, 21.6f, 7.6f, 2.35f, true); Who1(k, Who.XoloBoy, -10.9f, 7.6f, 2.25f);
                LeafShadows(root, new[,] { { -10.6f, 2.8f, 7f, 0f, 0.4f }, { -12.8f, -2.2f, 7f, 0f, 2.1f }, { 11.4f, 3.8f, 6.5f, 0f, 2.6f }, { 13.8f, -1.4f, 7f, 0f, 1.4f } }, 0.28f); return;
            }
            if (look.mood == StageMood.Storm) { Set(k, HighArt.Idols, -9.0f, 12.9f, 2.0f); Set(k, HighArt.Arms, 18.4f, 12.9f, 2.3f); Set(k, HighArt.Packs, 16.6f, 9.4f, 1.6f, false, 0f); return; }      // in the rain everyone is indoors, and the storm costs enough
            if (!Ashen)
            {
                // the temple's people: priests at the stair, a guard either side, those who bring flowers
                Set(k, HighArt.Idols, -9.0f, 12.9f, 2.0f); Set(k, HighArt.Candles, 5.6f, 11.7f, 0.9f, false, 0.3f); Set(k, HighArt.Candles, 10.0f, 11.7f, 0.9f, true, 0.3f); Set(k, Goods.Flowers, -0.9f, 12.6f, 1.4f); Set(k, Goods.Feathers, 15.0f, 12.6f, 1.8f); Set(k, HighArt.Arms, 18.4f, 12.9f, 2.3f); Set(k, Goods.Maize, 16.6f, 9.4f, 1.1f, false, 0f); Set(k, Goods.Blankets, 19.0f, 8.8f, 1.2f, false, 0f);
                Who1(k, Who.Puma, 2.2f, 12.3f, 2.5f); Who1(k, Who.Ocelot, 13.2f, 12.3f, 2.5f, true); if (!quiet) { Who1(k, Who.Noblewoman, 9.4f, 12.5f, 2.5f, true); Who1(k, Who.DeerWoman, -5.2f, 12.5f); Who1(k, Who.XoloMan, 17.0f, 12.4f, 2.35f, true); Who1(k, Who.RabbitGirl, 15.4f, 10.0f, 2.25f, true); Who1(k, Who.CoatiMan, 21.0f, 9.6f, 2.35f, true); } return;
            }
            bool alone = (look.dress & StageDress.Empty) != 0;
            if (!Siege)
            {
                // Ehecatepec (10-7): nobody is left. Rows of sandals, two by two, all across the plaza's edge
                var hide = new[] { new Color(0.62f, 0.44f, 0.27f), new Color(0.74f, 0.58f, 0.38f), new Color(0.50f, 0.34f, 0.22f), new Color(0.80f, 0.68f, 0.50f) }; var so = k[solid]; for (int q = 0; q < 5; q++) for (int i = 0; i < 26; i++) { float s = q < 3 ? -12.5f + i * 1.06f : i < 13 ? -16.6f + i * 0.46f : 12.9f + (i - 13) * 0.46f, d = q < 3 ? 5.9f + q * 0.95f : 1.9f - (q - 3) * 1.5f - 0.1f * (i % 13); if (Hash(i * 3.1f + q * 7f) < 0.06f) continue; float z = 0.7f + 0.5f * Hash(i * 1.7f + q); var c = hide[(i * 5 + q) % 4]; foreach (float e in new[] { -0.13f, 0.13f }) { Ashlar(so, s + e * z, 0.01f, d, 0.17f * z, 0.05f, 0.42f * z, 1f, Shaded(c, 0.8f, 0.8f), Shaded(c, 1.1f, 1f), 6f * (Hash(i + q + e) - 0.5f)); Ashlar(so, s + e * z, 0.06f, d + 0.05f * z, 0.20f * z, 0.045f, 0.07f * z, 1f, Shaded(new Color(0.72f, 0.24f, 0.18f), 1f, 1f)); } }
            }
            // after the fire and in the siege: a wall torn open, what was saved piled up, those still standing
            var ruin = k[rough]; var soot = new Color(0.62f, 0.54f, 0.48f, 0.7f); var fire = new Color(0.94f, 0.82f, 0.72f, 1f); for (int i = 0; i < 22; i++) { float x = i < 9 ? -14.5f + i * 1.05f : 15.2f + (i - 9) * 1.15f, u = i < 9 ? i / 8f : (i - 9) / 12f, h = Mathf.Max(0.25f, (i < 9 ? 3.4f - 3.2f * u : 0.5f + 3.6f * u) + 1.3f * (Hash(i * 3.1f) - 0.5f)), z = 12.75f + 0.25f * Hash(i); int c = ruin.Count; ruin.Box(new Vector3(x, T + h * 0.5f, z), new Vector3(1.12f, h, 0.85f), Quaternion.Euler(0f, 3f * Hash(i) - 1.5f, 2.5f * Hash(i * 7f) - 1.2f), 2f); Tone(ruin, c, soot, fire, T, T + 3.2f); if (Hash(i * 5f) < 0.6f) Rubble(k[solid], new Vector3(x, T, z - 1.1f), 0.65f + 0.5f * Hash(i * 2f), lod == 0 ? 4 : 6, i * 3, new Color(0.62f, 0.54f, 0.46f)); }
            if (!Siege) { Set(k, Goods.Shards, 1.4f, 11.0f, 0.9f, false, 0f); Set(k, Goods.Shards, 17.2f, 8.6f, 1.0f, true, 0f); return; }
            Set(k, HighArt.Arms, -6.4f, 12.5f, 2.3f); Set(k, HighArt.Arms, 15.8f, 12.3f, 2.3f, true); Set(k, Goods.Crates, -3.0f, 12.4f, 1.4f); Set(k, Goods.Sacks, -1.2f, 12.3f, 1.2f); Set(k, Goods.Crates, 13.6f, 12.3f, 1.4f, true); Set(k, Goods.Shards, 1.4f, 11.0f, 0.9f, false, 0f); Set(k, Goods.Shards, 17.2f, 8.6f, 1.0f, true, 0f); Set(k, HighArt.Candles, 6.2f, 11.6f, 0.9f, false, 0.3f); Set(k, HighArt.Packs, 19.4f, 8.6f, 1.7f, false, 0f); Set(k, Goods.Pots, -9.4f, 10.4f, 1.3f, false, 0f); Set(k, HighArt.Shrine, 9.9f, 12.4f, 2.2f);
            if (!alone) { Who1(k, Who.Puma, -4.7f, 12.3f, 2.55f); Who1(k, Who.Ocelot, 2.4f, 12.3f, 2.5f); Who1(k, Who.Ocelot, 12.0f, 12.3f, 2.5f, true); Who1(k, Who.Puma, 17.6f, 9.6f, 2.55f, true); }
        }
        const OwnCrop OwnEgret = OwnCrop.Egret;
        void Set(Near k, OwnCrop what, float x, float z, float h, bool flip = false) { var p = Seen(x, z); Put(k, what, p.x, 0.45f, p.y, h, flip); }
    }

    public partial class TempleStage
    {
        /// <summary>After the city fell (10-8 to 10-10) there is no festival here.</summary>
        bool Bare { get { return (look.dress & StageDress.Empty) != 0; } }
        void Peopled(Near k, Transform root)
        {
            nobody = Bare; var far = Night ? new Color(0.24f, 0.31f, 0.56f) : Storm ? new Color(0.40f, 0.42f, 0.52f) : look.hour == StageHour.Dawn ? new Color(1f, 0.82f, 0.72f) : look.hour == StageHour.Dusk ? new Color(1f, 0.72f, 0.62f) : Color.white; if (!Storm) Vista(root, "range_green", -37f, 50f, 97f, 140f, far, 0.15f, 1801);
            var flowers = new[] { PlantArt.Marigold, PlantArt.Dahlia, PlantArt.Cosmos, PlantArt.Amaranth };
            if (Bare)
            {
                foreach (int e in new[] { -1, 1 }) { Put(k, HighArt.Idols, e < 0 ? -9.6f : 12.6f, 0f, 6.5f, 2.0f, e < 0); Rubble(k[solid], At(e < 0 ? -12.4f : 14.0f, 0f, 3.6f), 1.2f, detail == 0 ? 6 : 11, e + 4, new Color(0.60f, 0.54f, 0.48f)); Rubble(k[solid], At(e < 0 ? -6.2f : 9.4f, 0f, 6.7f), 0.8f, detail == 0 ? 5 : 8, e + 9, new Color(0.60f, 0.54f, 0.48f)); Put(k, HighArt.Eagle, e < 0 ? -14.6f : 16.4f, 0f, 5.4f, 2.6f, e < 0); } Put(k, Goods.Shards, -11.8f, 0f, 0.6f, 1.0f); Put(k, Goods.Shards, 13.6f, 0f, -0.6f, 1.0f, true); return;
            }
            if (Summit)
            {
                if (!Storm) Banked(-16f, 20f, 6.6f, 7.0f, 1, 1.5f, (s, d, z, i, l) => { if (i % 5 != 3) Put(k, flowers[i % 4], s, 0f, d, 0.95f * z, i % 2 == 0, l, 1.1f); }); Put(k, HighArt.Idols, -8.3f, 0f, 6.6f, 2.0f); Put(k, HighArt.Idols, 9.8f, 0f, 6.6f, 2.0f, true); Put(k, HighArt.Candles, -1.6f, 0f, 6.1f, 0.9f); Put(k, HighArt.Candles, 2.3f, 0f, 6.1f, 0.9f, true); if (!Storm) { Put(k, Goods.Feathers, -4.9f, 0f, 6.5f, 1.8f); Put(k, Goods.Feathers, 6.5f, 0f, 6.5f, 1.8f, true); Put(k, Yard.Music, -11.4f, 0f, 6.1f, 1.8f); Put(k, Goods.Maize, 11.8f, 0f, 6.1f, 1.1f); } Put(k, HighArt.Jaguar, 13.6f, 0f, 5.9f, 2.4f); Put(k, HighArt.Eagle, -14.0f, 0f, 5.6f, 2.6f); Put(k, HighArt.Gold, 0.3f, 0f, 6.0f, 1.1f);
                if (!Storm) { Stander(k, Who.Noblewoman, -2.9f, 0f, 6.2f, 2.5f); Stander(k, Who.DeerMan, 4.4f, 0f, 6.3f, 2.4f, true); Stander(k, Who.XoloWoman, 8.3f, 0f, 6.3f, 2.35f, true); Stander(k, Who.CoatiMan, -10.0f, 0f, 6.2f, 2.35f); Stander(k, Who.RabbitGirl, -6.6f, 0f, 6.3f, 2.25f); }
            }
            else
            {
                // the stair: one sheet only, since the storm over it already costs the most of any place
                Put(k, HighArt.Jaguar, -4.0f, 0f, 6.5f, 2.5f, true); Put(k, HighArt.Eagle, 13.4f, 0f, 6.3f, 2.7f); Put(k, HighArt.Idols, -9.6f, 0f, 6.4f, 2.0f); Put(k, HighArt.Arms, -12.9f, 0f, 5.9f, 2.4f); Put(k, HighArt.Arms, 16.6f, 0f, 5.4f, 2.4f); Put(k, HighArt.Shrine, -7.0f, 0f, 6.5f, 2.3f); Put(k, HighArt.Gold, 1.2f, 0f, 6.1f, 1.1f); Put(k, HighArt.Gold, 8.8f, 0f, 6.1f, 1.1f, true); Put(k, HighArt.Candles, 3.6f, 0f, 6.3f, 0.9f); Put(k, HighArt.Candles, 7.2f, 0f, 6.3f, 0.9f, true); Put(k, HighArt.Blankets, -11.2f, 0.4f, 6.9f, 2.2f, false, 1f, 1.1f); Put(k, HighArt.Packs, -13.4f, 0f, 2.4f, 1.6f); Put(k, HighArt.Packs, 15.0f, 0f, 2.2f, 1.6f, true); return;
            }
            if (!Storm) foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Put(k, i == 1 ? Goods.Flowers : Goods.Pots, e < 0 ? -12.4f - i * 1.1f : 13.6f + i * 1.1f, 0f, 2.6f - i * 2.1f, 1.35f, i % 2 == 0, 0.95f);
        }
    }

    public partial class RiverStage
    {
        void Peopled(Near k, Transform root)
        {
            Vista(root, "range_green", -37f, 48f, 92f, 140f, new Color(0.30f, 0.17f, 0.36f), 0.3f, 1801); if (Road) foreach (int e in new[] { -1, 1 }) Banked(e < 0 ? -20f : 12.9f, e < 0 ? -10.9f : 22f, -4f, 7f, 7, 1.5f, (s, d, z, i, l) => { if (i % 6 == 0) Put(k, HighArt.Candles, s, 0f, d, 0.9f, false, 0.9f); else if (i % 6 == 3) Put(k, OwnCrop.Marigold, s, 0f, d, 1.3f * z, true, 0.8f * l); else Put(k, PlantArt.Marigold, s, 0f, d, 1.25f * z, i % 2 == 0, 0.8f * l, 1.15f); });
            if (Road) { foreach (float s in new[] { -6.6f, 6.9f }) { Put(k, HighArt.Shrine, s, 0f, 6.4f, 2.5f, s > 0f, 0.9f); Put(k, HighArt.Candles, s + 1.9f, 0f, 6.2f, 0.9f, false, 0.95f); Put(k, HighArt.Candles, s - 1.9f, 0f, 6.2f, 0.9f, true, 0.95f); } Put(k, OwnCrop.Tamales, -3.4f, 0f, 6.1f, 0.8f, false, 0.95f); Put(k, OwnCrop.Pot, 3.6f, 0f, 6.1f, 0.8f, false, 0.95f); Put(k, Goods.Flowers, -9.3f, 0f, 6.3f, 1.5f, false, 0.9f); Put(k, Goods.Flowers, 9.6f, 0f, 6.3f, 1.5f, true, 0.9f); Put(k, HighArt.Idols, -11.2f, 0f, 6.5f, 1.8f, false, 0.9f); Put(k, HighArt.Idols, 11.9f, 0f, 6.5f, 1.8f, true, 0.9f); Put(k, Goods.Maize, 1.4f, 0f, 6.3f, 1.0f, false, 0.95f); Put(k, Goods.Fruit, -1.3f, 0f, 6.3f, 1.0f, false, 0.95f); }
            else { foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 6; i++) { float s = e < 0 ? -11.4f - 1.0f * i : 13.2f + 1.0f * i; Put(k, i % 3 == 0 ? PlantArt.Marigold : i % 3 == 1 ? PlantArt.Sedge : PlantArt.Herbs, s, 0f, 5.6f - i * 1.6f, 1.3f, i % 2 == 0, 0.9f, 1.15f); } for (int i = 0; i < 9; i++) { float s = -11f + i * 2.9f; Put(k, i % 3 == 0 ? HighArt.Candles : HighArt.Gold, s, 0f, 6.4f, i % 3 == 0 ? 0.9f : 0.75f, i % 2 == 0, 0.9f); } Put(k, PlantArt.Heron, -1.7f, -0.3f, 9.0f, 1.7f, false, 0.9f); Put(k, PlantArt.Heron, 9.2f, -0.3f, 9.6f, 1.6f, true, 0.9f); for (int i = 0; i < 7; i++) Put(k, PlantArt.Lilies, -12f + i * 4.1f, -0.52f, 9.2f + 1.6f * Hash(i * 3f), 0.9f, i % 2 == 0, 0.9f, 2.2f); ReedBed(k, -24f, -7.5f, s => 9.0f, -0.6f, 2.3f, 2, 4, 0.8f); ReedBed(k, 10.6f, 27f, s => 9.0f, -0.6f, 2.3f, 2, 9, 0.8f); }
        }
    }

    public partial class TruthsStage
    {
        void Peopled(Near k, Transform root)
        {
            if (Under)
            {
                for (int i = 0; i < 11; i++) Put(k, HighArt.Roots, -15f + i * 3.2f, Slab - 2.6f - 0.8f * Hash(i * 3f), 6.6f + 0.6f * Hash(i), 3.4f, i % 2 == 0, 0.8f); foreach (int e in new[] { -1, 1 }) { Put(k, HighArt.Idols, e < 0 ? -9.6f : 11.6f, 0f, 6.2f, 2.0f, e < 0, 0.95f); Put(k, HighArt.Jaguar, e < 0 ? -12.8f : 14.6f, 0f, 4.8f, 2.3f, e < 0, 0.9f); Put(k, HighArt.Gold, e < 0 ? -6.9f : 8.6f, 0f, 6.1f, 1.2f, e < 0, 0.95f); Put(k, Goods.Shards, e < 0 ? -11.8f : 13.4f, 0f, 1.6f, 1.0f, e < 0, 0.9f); Put(k, Goods.Pots, e < 0 ? -13.6f : 15.0f, 0f, -0.9f, 1.3f, e < 0, 0.85f); }
                for (int i = 0; i < 7; i++) Put(k, HighArt.Candles, new[] { -8.2f, -4.4f, -1.4f, 2.4f, 5.6f, 10.0f, -11.2f }[i], 0f, 6.0f + 0.3f * Hash(i), 1.0f, i % 2 == 0, 0.95f); for (int i = 0; i < 6; i++) Put(k, HighArt.Glowcaps, new[] { -14.6f, -12.4f, 13.4f, 16.0f, -15.2f, 16.8f }[i], 0f, new[] { 3.2f, 0.2f, 0.4f, 3.0f, -2.2f, -2.4f }[i], 1.1f, i % 2 == 0, 0.9f); Marks(root, new[,] { { -7f, 2f, 5f, 2f, 0.3f }, { 5f, -3f, 6f, 2.2f, -0.2f }, { 10f, 3f, 4f, 2f, 0.4f }, { -3f, -5f, 5f, 1.8f, 0.1f }, { 1f, 5f, 7f, 1.6f, 0f } }, new Color(0.05f, 0.02f, 0.02f, 0.42f)); return;
            }
            // a lotus of gold laid in the dark floor before the balance
            var g = k[solid]; var gilt = new Color(0.92f, 0.66f, 0.28f, 1f); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f; var d = StageDraw.Right * Mathf.Sin(a) + StageDraw.Away * (Mathf.Cos(a) * 0.9f); Blade(g, At(0.6f, 0.014f, 0.2f) + d * 1.5f, d, Vector3.zero, i % 2 == 0 ? 2.1f : 1.4f, 0.26f, LeafShape, 3, Vector3.up, 0f, u => Lit01(gilt, 0.8f)); } for (int q = 0; q < 2; q++) for (int i = 0; i < 48; i++) { float a = i * Mathf.PI / 24f, w = q == 0 ? 1.2f : 4.3f; var d = StageDraw.Right * Mathf.Sin(a) + StageDraw.Away * (Mathf.Cos(a) * 0.9f); var n = StageDraw.Right * Mathf.Cos(a) - StageDraw.Away * (Mathf.Sin(a) * 0.9f); Blade(g, At(0.6f, 0.014f, 0.2f) + d * w, n, Vector3.zero, w * 0.135f, 0.05f, u => 1f, 1, Vector3.up, 0f, u => Lit01(gilt, 0.8f)); }
            foreach (int e in new[] { -1, 1 })
            {
                Put(k, HighArt.Gold, e * 4.9f, 0f, 7.9f, 1.4f, e < 0, 0.95f, 1.2f); Put(k, HighArt.Candles, e * 6.2f, 0f, 6.2f, 1.0f, e < 0, 0.95f); Put(k, HighArt.Candles, e * 3.2f, 0f, 8.2f, 0.9f, e < 0, 0.95f); Put(k, PlantArt.Lilies, e < 0 ? -10.4f : 11.4f, 0f, 6.4f, 1.0f, e < 0, 0.95f, 1.8f); Put(k, HighArt.Gold, e < 0 ? -12.0f : 13.0f, 0f, 4.6f, 1.2f, e > 0, 0.95f); Put(k, HighArt.Candles, e < 0 ? -11.0f : 12.6f, 0f, 2.6f, 1.0f, e < 0, 0.95f); Put(k, HighArt.Candles, e < 0 ? -13.2f : 14.2f, 0f, 0.4f, 1.0f, e > 0, 0.95f); Put(k, Goods.Flowers, e < 0 ? -12.4f : 13.6f, 0f, -1.6f, 1.4f, e > 0, 0.85f);
            }
        }
    }

    public partial class CityStage
    {
        /// <summary>The burning market: barricades of what was for sale, arms handed out, a wall down, and the city's soldiers holding it.</summary>
        void Defended(Near k)
        {
            if (!Burning || Gardens) return; var old = new Color(0.66f, 0.54f, 0.44f); for (int i = 0; i < 10; i++) { float s = -3.2f + i * 0.92f, h = Mathf.Max(0.3f, 2.6f * Mathf.Abs(i - 4.6f) / 4.6f + 0.7f * (Hash(i * 3f) - 0.4f)); Ashlar(k[solid], s, 0f, 12.6f + 0.3f * Hash(i), 0.95f, h, 0.8f, 1f, Shaded(old, 0.6f, 0.6f), Shaded(old, 1.05f, 1f), 3f * Hash(i) - 1.5f); if (i % 2 == 0) Rubble(k[solid], At(s, 0f, 11.6f), 0.7f, lod == 0 ? 4 : 7, i, old); }
            Put(k, HighArt.Arms, -2.9f, 0f, 7.6f, 2.3f); Put(k, HighArt.Arms, 11.4f, 0f, 6.9f, 2.3f, true); Put(k, Goods.Crates, 0.2f, 0f, 7.6f, 1.5f); Put(k, Goods.Sacks, 2.0f, 0f, 7.5f, 1.3f); Put(k, Goods.Crates, 3.6f, 0f, 7.7f, 1.4f, true); Put(k, Goods.Shards, -5.4f, 0f, 6.3f, 1.0f); Put(k, Goods.Shards, 7.4f, 0f, 6.3f, 1.0f, true); Put(k, HighArt.Packs, -13.0f, 0f, 4.6f, 1.7f);
            Stander(k, Who.Puma, -1.4f, 0f, 7.0f, 2.55f); Stander(k, Who.Ocelot, 4.9f, 0f, 7.0f, 2.5f, true); Stander(k, Who.Ocelot, -9.4f, 0f, 6.5f, 2.5f); Stander(k, Who.Puma, 13.4f, 0f, 5.9f, 2.55f, true);
        }
    }
}
