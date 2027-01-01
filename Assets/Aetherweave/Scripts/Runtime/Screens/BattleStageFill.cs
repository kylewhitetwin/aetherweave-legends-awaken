using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// What makes a battle place feel lived in (1 Jan, Kyle: the night's maps "do not feel complete like the other new battle maps"): the game's own
    /// townsfolk standing about, its farm's own crops, banks of plants several rows deep, lines of trees, rows of houses. All cut from painted
    /// sheets, so a crowd or a hedge is one draw. tex_all_folk and tex_own_crops are packed by Tools/art/stage3d/people.py from the owner's art;
    /// tex_yard_things and tex_high_things are painted by yard.py.
    /// </summary>
    public abstract partial class StagePlace
    {
        protected enum Who { OpossumBoy, OpossumGirl, SquirrelBoy, SquirrelGirl, FawnBoy, FawnGirl, RabbitBoy, RabbitGirl, XoloBoy, XoloGirl, CoatiMan, CoatiWoman, KinkajouMan, KinkajouWoman, PeccaryMan, PeccaryWoman, Farmer, Cormorant, Otter, Armadillo, Nobleman, Noblewoman, DeerMan, DeerWoman, RabbitMan, RabbitWoman, XoloMan, XoloWoman, Coyote, Ocelot, Puma }
        protected enum OwnCrop { Amaranth, Beans, Cacao, Chilli, Maguey, Maize, Marigold, Moonflower, Squash, Tule, Egret, Reeds, Pot, Tamales, SeedBag, Torch }
        protected enum Yard { Numbers, History, Codices, Toys, Satchels, Music, Hoop, Bench, Net, FishRack, Catch, Gear, Shells, Crown, Tree, Bush }
        protected enum HighArt { Pine, SnowPine, Cliff, SnowRock, Tussock, Packs, Blankets, Shrine, Idols, Arms, Gold, Candles, Jaguar, Eagle, Roots, Glowcaps }
        protected enum Goods { Maize, Chilli, Squash, Cacao, Flowers, Pots, Feathers, Blankets, Crates, Fruit, Rug, Strings, Reeds, Shards, Frieze, Sacks }
        protected enum PlantArt { Marigold, Cosmos, Amaranth, Sunflower, Maize, Beans, Squash, Herbs, Lilies, Sedge, Nopal, Agave, Willow, Grass, Dahlia, Heron }

        readonly Dictionary<string, Material> sheets = new Dictionary<string, Material>();
        /// <summary>How bright the cut-outs are against the rest, for the hour.</summary>
        protected Color sheetTint = Color.white;
        protected Material Sheet(Near k, string name)
        {
            Material m; if (sheets.TryGetValue(name, out m)) return m; var t = CityTex.Load(name); if (t != null) { t.wrapMode = TextureWrapMode.Clamp; m = LeafMat(t, sheetTint, overhead); k.flat.Add(m); } sheets[name] = m; return m;
        }

        /// <summary>One picture from a sheet of cols by rows on an upright card that faces the camera at rest. h its height, w its width.</summary>
        protected void Cut(Near k, string sheet, int cols, int rows, int cell, Vector3 foot, float w, float h, bool flip, Color tint, float low, float high)
        {
            var m = Sheet(k, sheet); if (m == null) return; var b = k[m]; int i = b.Count; Foliage(b, foot, w, h, StageMesh.YawRight(foot, RestCamera), flip, tint, low, high); float pad = 0.004f;
            for (int j = 0; j < 4; j++) { var u = b.uv[i + j]; b.uv[i + j] = new Vector2((cell % cols + pad * cols + u.x * (1f - 2f * pad * cols)) / cols, (cell / cols + 0.002f + u.y * 0.994f) / rows); }
        }
        protected void Put(Near k, Yard what, float s, float y, float d, float h, bool flip = false, float light = 1f, float wide = 1f) { Cut(k, "yard_things", 4, 4, (int)what, At(s, y, d), h * wide, h, flip, what == Yard.Crown || what == Yard.Bush ? parched : Color.white, light * 0.72f, light); }
        protected void Put(Near k, HighArt what, float s, float y, float d, float h, bool flip = false, float light = 1f, float wide = 1f) { Cut(k, "high_things", 4, 4, (int)what, At(s, y, d), h * wide, h, flip, Color.white, light * 0.72f, light); }
        protected void Put(Near k, OwnCrop what, float s, float y, float d, float h, bool flip = false, float light = 1f, float wide = 1f) { Cut(k, "own_crops", 4, 4, (int)what, At(s, y, d), h * wide, h, flip, parched, light * 0.62f, light); }
        protected void Put(Near k, Goods what, float s, float y, float d, float h, bool flip = false, float light = 1f, float wide = 1f) { Cut(k, "market_goods", 4, 4, (int)what, At(s, y, d), h * wide, h, flip, what == Goods.Reeds ? parched : Color.white, light * 0.72f, light); }
        protected void Put(Near k, PlantArt what, float s, float y, float d, float h, bool flip = false, float light = 1f, float wide = 1f) { Cut(k, "garden_plants", 4, 4, (int)what, At(s, y, d), h * wide, h, flip, what == PlantArt.Heron ? Color.white : parched, light * 0.55f, light); }
        protected void PutLeaves(Near k, int cell, float s, float y, float d, float h, bool flip, float light, float wide = 1f) { Cut(k, "jungle_leaves", 2, 2, cell, At(s, y, d), h * wide, h, flip, Color.white, light * 0.45f, light); }

        /// <summary>What a drought does to green things: crops, reeds and leaves take this colour while it is set (white: none).</summary>
        protected Color parched = Color.white;
        protected static readonly Color Dried = new Color(0.98f, 0.66f, 0.46f), Wilting = new Color(1.22f, 0.98f, 0.70f);

        /// <summary>The story says there is no one here: no townsfolk are drawn.</summary>
        protected bool nobody;
        /// <summary>A townsperson. Children are drawn smaller. h is a grown person's height; the heroes stand about 2.3.</summary>
        protected void Stander(Near k, Who who, float s, float y, float d, float h = 2.05f, bool flip = false, float light = 0.96f) { if (nobody) return; if ((int)who < 10) h *= 0.72f; Darken(s + 0.1f, d, 0.5f, 0.3f, 0.35f); Cut(k, "all_folk", 8, 4, (int)who, At(s, y, d), h * 0.667f, h, flip, Color.white, light * 0.82f, light); }

        /// <summary>True in the southern mountains: no pines there, but small crooked trees and tall grass.</summary>
        protected bool andes;
        protected void Conifer(Near k, float s, float y, float d, float h, bool flip = false, float light = 1f, float wide = 1f) { if (!andes) { Put(k, HighArt.Pine, s, y, d, h, flip, light, wide); return; } Put(k, Yard.Tree, s, y, d, h * 0.66f, flip, light * 0.86f); Put(k, HighArt.Tussock, s + 0.5f, y, d - 0.3f, h * 0.24f, !flip, light); }

        /// <summary>A bank of plants rows deep: the back rows tall and dark, the front ones low and bright. pick gives each plant.</summary>
        protected void Banked(float s0, float s1, float d0, float d1, int rows, float step, System.Action<float, float, float, int, float> plant)
        {
            for (int r = rows - 1; r >= 0; r--) { float u = rows == 1 ? 0f : r / (rows - 1f), d = Mathf.Lerp(d0, d1, u); int n = Mathf.Max(1, Mathf.RoundToInt((s1 - s0) / step)); for (int i = 0; i < n; i++) { int seed = r * 31 + i * 7; float s = Mathf.Lerp(s0, s1, (i + 0.5f + 0.6f * (Hash(seed * 1.3f) - 0.5f)) / n); plant(s, d + 0.35f * (Hash(seed * 2.1f) - 0.5f), 0.86f + 0.3f * Hash(seed * 3.7f), seed, Mathf.Lerp(1f, 0.66f, u)); } }
        }

        /// <summary>A line of round-headed trees, closed enough to hide what is behind.</summary>
        protected void TreeLine(Near k, float s0, float s1, float depth, float h, float step, int seed, float light = 0.9f, float y = 0f)
        {
            int n = Mathf.Max(2, Mathf.RoundToInt((s1 - s0) / step)); for (int q = 1; q >= 0; q--) for (int i = 0; i < n; i++) { float e = seed + i * 3.3f + q * 17f, s = Mathf.Lerp(s0, s1, (i + 0.5f * q + 0.5f * Hash(e)) / n), z = h * (0.8f + 0.4f * Hash(e * 1.7f)); Put(k, i % 3 == 0 || q == 1 ? Yard.Crown : Yard.Tree, s, y + (q == 1 ? h * 0.12f : -0.1f), depth + q * 2.2f, z, Hash(e * 2.3f) < 0.5f, light * (q == 1 ? 0.74f : 1f), 1.05f); } for (int i = 0; i < n; i++) Put(k, Yard.Bush, Mathf.Lerp(s0, s1, (i + 0.5f) / n), y - 0.1f, depth - 0.7f, h * 0.42f, i % 2 == 0, light, 1.5f);
        }

        /// <summary>A row of plastered houses with flat roofs: windows, doors, painted bands, pots and washing on top.</summary>
        protected void TownRow(Near k, Material wall, Material trim, float s0, float s1, float depth, float y, float low, float high, int seed, float light = 1f)
        {
            float s = s0; int i = seed; while (s < s1)
            {
                i++; float w = 2.9f + 2.4f * Hash(i * 1.9f), h = Mathf.Lerp(low, high, Hash(i * 2.7f)), d = depth + 1.1f * Hash(i * 3.1f), m = s + w * 0.5f; var c = i % 4 == 0 ? new Color(1.02f, 0.82f, 0.66f) : i % 4 == 1 ? new Color(0.80f, 0.92f, 0.96f) : i % 4 == 2 ? new Color(1f, 0.93f, 0.80f) : new Color(1f, 0.99f, 0.95f); c.a = light;
                Ashlar(k[wall], m, y, d + 1.5f, w, h, 3f, 3f, Shaded(c, 0.92f, light * 0.72f), c); Ashlar(k[trim], m, y + h - 0.42f, d + 1.5f, w + 0.12f, 0.2f, 3.12f, 2f, new Color(1f, 1f, 1f, light)); Ashlar(k[trim], m, y, d + 1.5f, w + 0.06f, 0.42f, 3.06f, 2f, new Color(0.9f, 0.9f, 0.9f, light * 0.8f)); Ashlar(k[wall], m, y + h, d + 0.15f, w, 0.24f, 0.3f, 3f, c);
                int n = Mathf.Max(1, Mathf.FloorToInt(w / 1.35f)), floors = h > 3.4f ? 2 : 1; for (int f = 0; f < floors; f++) for (int j = 0; j < n; j++) { float x = m + ((j + 0.5f) / n - 0.5f) * w * 0.9f, wy = y + 1.15f + f * 1.75f; bool door = f == 0 && j == i % n; var lit = glowing > 0f && Hash(i * 5f + j + f * 3f) < glowing; var dark = lit ? new Color(1.5f, 0.86f, 0.36f, 1f) : new Color(0.20f, 0.13f, 0.11f, 0.85f); float ww = door ? 0.78f : 0.56f, wh = door ? 1.5f : 0.66f; Ashlar(k[solid], x, door ? y : wy - 0.08f, d - 0.02f, ww + 0.2f, wh + 0.16f, 0.08f, 1f, Shaded(Timber, 1.15f, light)); Ashlar(k[solid], x, door ? y : wy, d - 0.07f, ww, wh, 0.06f, 1f, dark); if (door || i % 3 == 0) { var cl = i % 3 == 0 ? new Color(0.72f, 0.24f, 0.17f, light) : i % 3 == 1 ? new Color(0.16f, 0.50f, 0.52f, light) : new Color(0.92f, 0.70f, 0.30f, light); float cw = ww * (door ? 0.62f : 0.5f); Ashlar(k[solid], x - (ww - cw) * 0.5f, (door ? y : wy) + wh * 0.04f, d - 0.11f, cw, wh * 0.96f, 0.05f, 1f, cl * 0.8f, cl); Ashlar(k[solid], x - (ww - cw) * 0.5f, (door ? y : wy) + wh * 0.30f, d - 0.13f, cw, wh * 0.10f, 0.04f, 1f, new Color(0.94f, 0.88f, 0.72f, light)); } }
                for (int j = 0; j < 2; j++) { int q = (i * 3 + j) % 6; float x = m + (j == 0 ? -0.28f : 0.28f) * w, r = y + h + 0.22f; if (q == 0) Put(k, Goods.Flowers, x, r, d + 0.3f, 0.8f, false, light); else if (q == 1) Put(k, Goods.Pots, x, r, d + 0.3f, 0.75f, true, light); else if (q == 2) Put(k, PlantArt.Cosmos, x, r, d + 0.3f, 0.7f, false, light, 1.3f); else if (q == 3) Put(k, HighArt.Blankets, x, r - 0.1f, d + 0.5f, 1.1f, false, light, 1.2f); else if (q == 4) Put(k, Yard.Bush, x, r, d + 0.3f, 0.8f, true, light, 1.2f); }
                if (i % 3 == 1) { var a = i % 2 == 0 ? new Color(0.94f, 0.66f, 0.20f, light) : new Color(0.16f, 0.52f, 0.56f, light); Ashlar(k[solid], m, y + 1.75f, d - 0.65f, w * 0.7f, 0.06f, 1.3f, 1f, a, a, 0f, 16f); }
                s += w + (Hash(i * 7f) < 0.25f ? 0.7f : 0.02f);
            }
        }
        /// <summary>How many of the town's windows have a light in them (0 to 1).</summary>
        protected float glowing;

        protected static readonly Color[] Gay = { new Color(0.86f, 0.28f, 0.19f), new Color(0.16f, 0.56f, 0.56f), new Color(0.96f, 0.70f, 0.22f), new Color(0.96f, 0.92f, 0.84f), new Color(0.24f, 0.42f, 0.70f), new Color(0.66f, 0.30f, 0.52f) };
        /// <summary>A line of little cloths hung between two points.</summary>
        protected void Bunting(Near k, Vector3 a, Vector3 c, float sag, int n, float size, int seed, float light = 1f)
        {
            Rope(k[solid], a, c, sag, 0.018f, Mathf.Max(5, n / 2), Shaded(Straw, 1f, light)); for (int i = 0; i < n; i++) { float t = (i + 0.5f) / n; var q = Vector3.Lerp(a, c, t) - Vector3.up * (sag * 4f * t * (1f - t)); var col = Gay[(i + seed) % 6]; Blade(k[sprung], q, -Vector3.up, Vector3.back * 0.05f, size * (0.9f + 0.2f * Hash(i + seed)), size * 0.42f, u => 1f - 0.2f * u, 2, Vector3.back, 0.1f, u => Lit01(col * (0.86f + 0.2f * u), light)); }
        }
        /// <summary>Fallen leaves, petals, chips of straw on the ground.</summary>
        protected void Litter(Near k, float s0, float s1, float d0, float d1, int n, int seed, params Color[] colours)
        {
            for (int i = 0; i < n; i++) { float a = Hash(i * 2.3f + seed) * 6.28f; var c = colours[i % colours.Length] * (0.8f + 0.35f * Hash(i * 5.1f)); float z = 0.10f + 0.12f * Hash(i * 1.7f + seed); Blade(k[sprung], At(Mathf.Lerp(s0, s1, Hash(i * 3.1f + seed)), 0.02f, Mathf.Lerp(d0, d1, Hash(i * 4.7f + seed))), new Vector3(Mathf.Sin(a), 0.06f, Mathf.Cos(a)), Vector3.zero, z, z * 0.42f, LeafShape, 1, Vector3.up, 0f, u => Lit01(c, 0.85f)); }
        }
        /// <summary>Patches of sun through leaves, for a floor's paint: about 0.55 in shade to 1.25 in the sun. k how much of the place the trees cover there.</summary>
        protected static float Dappled(float s, float d, float cover) { float a = Mathf.PerlinNoise(s * 0.95f + 4f, d * 0.95f + 9f), b = Mathf.PerlinNoise(s * 2.1f + 31f, d * 2.1f + 3f), l = Mathf.Clamp01((a * 0.65f + b * 0.35f - 0.47f) * 7f); return Mathf.Lerp(1f, Mathf.Lerp(0.56f, 1.22f, l), cover); }

        /// <summary>A shade tree: a modelled trunk and limbs under a crown of painted leaves several layers deep.</summary>
        protected void ShadeTree(Near k, float s, float d, float h, float spread, int seed, float light = 0.95f)
        {
            var b = k[solid]; var wood = new Color(0.54f, 0.41f, 0.29f); var foot = At(s, 0f, d); float lean = (Hash(seed) - 0.5f) * 0.14f * h; Limb(b, new[] { foot - Vector3.up * 0.2f, foot + Vector3.up * (h * 0.16f), foot + StageDraw.Right * (lean * 0.4f) + Vector3.up * (h * 0.36f), foot + StageDraw.Right * lean + Vector3.up * (h * 0.66f) }, t => h * 0.045f * (1.7f - 1.3f * Mathf.Pow(t, 0.5f)), (a, t) => 1f + 0.2f * (1f - t) * Mathf.Sin(a * 5f + seed), (a, t) => Shaded(wood, 0.72f + 0.14f * Mathf.Sin(a * 7f + seed) + 0.2f * t, (0.55f + 0.4f * t) * light), lod == 0 ? 8 : 12, 1.4f);
            for (int i = 0; i < 3; i++) { float e = i - 1f; Beam(b, foot + StageDraw.Right * (lean * 0.7f) + Vector3.up * (h * (0.46f + 0.04f * i)), foot + StageDraw.Right * (lean + e * spread * 0.36f) + Vector3.up * (h * 0.74f), h * 0.02f, h * 0.008f, 5, Shaded(wood, 0.9f, 0.8f * light), Shaded(wood, 0.7f, 0.5f * light)); }
            int n = lod == 0 ? 7 : 11; for (int i = 0; i < n; i++) { float u = i / (n - 1f), e = (Hash(i * 3.1f + seed) - 0.5f) * spread * (1.15f - 0.3f * u), y = h * (0.50f + 0.26f * Hash(i * 1.9f + seed)) - 0.06f * h * Mathf.Abs(e) / spread * 4f, z = spread * (0.50f + 0.18f * Hash(i * 2.7f + seed)); Put(k, Yard.Crown, s + lean + e, y, d + Mathf.Lerp(spread * 0.34f, -spread * 0.34f, u), z, Hash(i * 5f + seed) < 0.5f, light * Mathf.Lerp(0.62f, 1f, u), 1.12f); }
        }

        /// <summary>A house of woven cane under a deep thatch, square to the camera: door, window, things hung under the eaves. On stilts when y is well above the ground.</summary>
        protected void CaneHouse(Near k, Material cane, Material thatch, float s, float y, float d, float w, float h, int seed, float stilts = 0f, float light = 1f)
        {
            var b = k[solid]; var t0 = Shaded(Timber, 0.7f, 0.6f * light); var t1 = Shaded(Timber, 1.15f, light); float deep = w * 0.7f;
            if (stilts > 0f) { Ashlar(b, s, y - 0.14f, d + deep * 0.5f - 0.6f, w + 1.1f, 0.14f, deep + 1.3f, 1f, Shaded(Timber, 1.1f, light)); for (int i = 0; i < 4; i++) for (int e = 0; e < 2; e++) Beam(b, At(s + (i / 3f - 0.5f) * (w + 0.7f), y - stilts, d - 0.9f + e * deep), At(s + (i / 3f - 0.5f) * (w + 0.7f), y + (e == 0 ? 0.62f : 0f), d - 0.9f + e * deep), 0.09f, 0.08f, 6, t0, t1); Beam(b, At(s - (w + 0.7f) * 0.5f, y + 0.6f, d - 0.9f), At(s + (w + 0.7f) * 0.5f, y + 0.6f, d - 0.9f), 0.05f, 0.05f, 5, t1, t1); }
            Ashlar(k[cane], s, y, d + deep * 0.5f, w, h, deep, 1.5f, new Color(0.84f, 0.74f, 0.60f, 0.60f * light), new Color(1.02f, 0.94f, 0.80f, 0.92f * light)); for (int i = 0; i < 4; i++) { float x = s + (i / 3f - 0.5f) * w; Beam(b, At(x, y, d - 0.05f), At(x, y + h, d - 0.05f), 0.07f, 0.06f, 5, t0, t1); }
            bool left = seed % 2 == 0; float dx = s + (left ? -0.22f : 0.22f) * w, wx = s + (left ? 0.24f : -0.24f) * w; var dark = glowing > 0f && Hash(seed * 3.3f) < glowing ? new Color(1.5f, 0.86f, 0.36f, 1f) : new Color(0.17f, 0.11f, 0.08f, 0.8f * light); Ashlar(b, dx, y, d - 0.04f, w * 0.26f, h * 0.80f, 0.08f, 1f, dark); Ashlar(b, wx, y + h * 0.42f, d - 0.04f, w * 0.24f, h * 0.32f, 0.08f, 1f, dark); Ashlar(b, wx, y + h * 0.36f, d - 0.1f, w * 0.30f, 0.08f, 0.2f, 1f, Shaded(Timber, 1.1f, light));
            int n = lod == 0 ? 3 : 4; float rise = w * 0.42f; for (int i = 0; i < n; i++) { float u = i / (n - 1f), half = Mathf.Lerp(deep * 0.5f + 0.75f, deep * 0.16f, u); Ashlar(k[thatch], s, y + h - 0.12f + u * rise * 0.84f, d + deep * 0.5f - half * 0.5f, Mathf.Lerp(w + 1.5f, w * 0.72f, u), 0.34f, half, 1.9f, new Color(0.86f, 0.80f, 0.66f, 0.62f * light), new Color(1.22f + 0.05f * (i % 2), 1.14f, 0.98f, (0.82f + 0.16f * u) * light), 0f, -32f); } Ashlar(k[thatch], s, y + h + rise * 0.80f, d + deep * 0.5f, w * 0.66f, 0.30f, 0.6f, 1.9f, new Color(1.25f, 1.16f, 1.0f, light));
            int m = lod == 0 ? 9 : 16; for (int i = 0; i < m; i++) Blade(k[sprung], At(s + (w + 1.5f) * ((i + Hash(i + seed)) / m - 0.5f), y + h - 0.02f, d - 1.0f), new Vector3(Hash(i * 2f) - 0.5f, -1f, -0.2f), Vector3.zero, 0.34f + 0.2f * Hash(i * 3f + seed), 0.15f, SwordShape, 1, -StageDraw.Away, 0f, q => Lit01(new Color(0.76f, 0.58f, 0.32f), 0.9f * light));
        }
        /// <summary>A bed of reeds along a line of water, several deep.</summary>
        protected void ReedBed(Near k, float s0, float s1, System.Func<float, float> line, float y, float h, int rows, int seed, float light = 0.96f) { for (int q = rows - 1; q >= 0; q--) { int n = Mathf.Max(1, Mathf.RoundToInt((s1 - s0) / 1.15f)); for (int i = 0; i < n; i++) { float s = Mathf.Lerp(s0, s1, (i + Hash(i * 2.1f + q + seed)) / n), z = h * (0.75f + 0.45f * Hash(i * 3.7f + q * 5f + seed)); int w = (i * 3 + q + seed) % 5; if (w < 2) Put(k, OwnCrop.Reeds, s, y, line(s) + 0.3f + q * 0.8f, z, i % 2 == 0, light * (1f - 0.12f * q)); else if (w < 4) Put(k, Goods.Reeds, s, y, line(s) + 0.4f + q * 0.8f, z, i % 2 == 1, light * (1f - 0.12f * q)); else Put(k, OwnCrop.Tule, s, y, line(s) + 0.2f + q * 0.8f, z * 0.8f, i % 2 == 1, light * (1f - 0.12f * q)); } } }

        /// <summary>Shadows of leaves lying on the ground, as if a tree hung over it: side, depth, size, (unused), turn.</summary>
        protected void LeafShadows(Transform root, float[,] at, float strength)
        {
            var t = CityTex.Load("yard_things"); if (t == null) return; t.wrapMode = TextureWrapMode.Clamp; var b = new StageMesh.Builder(); var c = AmbientGround * 0.18f; c.a = strength;
            for (int i = 0; i < at.GetLength(0); i++) { float s = at[i, 0], d = at[i, 1], z = at[i, 2] * 0.5f, a = at[i, 4]; Vector2 x = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * z, y = new Vector2(-x.y, x.x) * 0.8f; System.Func<float, float, Vector3> f = (u, v) => At(s + x.x * u + y.x * v, 0.02f + i * 0.0006f, d + x.y * u + y.y * v); const float w = 0.242f; float u0 = ((int)Yard.Crown % 4) * 0.25f + 0.004f, v0 = ((int)Yard.Crown / 4) * 0.25f + 0.004f; b.ColoredQuad(f(-1f, -1f), f(-1f, 1f), f(1f, 1f), f(1f, -1f), c, c, c, c, new Vector2(0.5f, 0.5f)); int k = b.Count - 4; b.uv[k] = new Vector2(u0, v0); b.uv[k + 1] = new Vector2(u0, v0 + w); b.uv[k + 2] = new Vector2(u0 + w, v0 + w); b.uv[k + 3] = new Vector2(u0 + w, v0); }
            Piece("LeafShadows", b.ToMesh("LeafShadows"), Unlit(t, Color.white, 2460), root, false);
        }
        /// <summary>Soft marks on the ground: trodden lines, damp patches, scorches. Each: side, depth, length, width, turn; dark is the colour and how strong.</summary>
        protected void Marks(Transform root, float[,] at, Color dark)
        {
            var b = new StageMesh.Builder(); for (int i = 0; i < at.GetLength(0); i++) { float s = at[i, 0], d = at[i, 1], a = at[i, 4]; Vector2 x = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (at[i, 2] * 0.5f), y = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * (at[i, 3] * 0.5f); System.Func<float, float, Vector3> f = (u, v) => At(s + x.x * u + y.x * v, 0.016f + i * 0.0003f, d + x.y * u + y.y * v); b.ColoredQuad(f(-1f, -1f), f(-1f, 1f), f(1f, 1f), f(1f, -1f), dark, dark, dark, dark, new Vector2(0.5f, 0.5f)); int k = b.Count - 4; b.uv[k] = Vector2.zero; b.uv[k + 1] = Vector2.up; b.uv[k + 2] = Vector2.one; b.uv[k + 3] = Vector2.right; }
            Piece("Marks", b.ToMesh("Marks"), Unlit(SoftDotTexture(), Color.white, 2455), root, false);
        }
        /// <summary>A walker's footprints from one place to another, added to a list for Marks.</summary>
        protected static void Steps(List<float[]> to, float s0, float d0, float s1, float d1) { var a = new Vector2(s0, d0); var e = new Vector2(s1, d1); float len = (e - a).magnitude, turn = Mathf.Atan2(e.y - a.y, e.x - a.x); var side = new Vector2(-(e - a).y, (e - a).x) / len * 0.14f; for (int i = 0; i * 0.42f < len; i++) { var p = Vector2.Lerp(a, e, i * 0.42f / len) + side * (i % 2 == 0 ? 1f : -1f); to.Add(new[] { p.x, p.y, 0.36f, 0.22f, turn }); } }
        protected static float[,] Table(List<float[]> rows) { var o = new float[rows.Count, 5]; for (int i = 0; i < rows.Count; i++) for (int j = 0; j < 5; j++) o[i, j] = rows[i][j]; return o; }

        /// <summary>A painted landscape standing far off (ranges.py): its foot, height, depth, and how wide the picture is; it repeats mirrored past its ends.</summary>
        protected void Vista(Transform root, string name, float foot, float h, float depth, float w, Color tint, float slide = 0f, int queue = 1600)
        {
            var t = CityTex.Load(name); if (t == null) return; t.wrapMode = TextureWrapMode.Clamp; var b = new StageMesh.Builder(); for (int q = -1; q <= 1; q++) { bool turned = q != 0; StageDraw.Panel(b, (q - slide) * w * 0.998f, foot, depth, w, h, new Vector2(turned ? 0.998f : 0.002f, 0.004f), new Vector2(turned ? 0.002f : 0.998f, 0.996f), Color.white); } Piece("Vista", b.ToMesh("Vista"), Unlit(t, tint, queue), root, false);
        }
        /// <summary>A crag: painted rock several layers deep with pines standing on it; snowed over if snow.</summary>
        protected void Crag(Near k, float s, float y, float d, float w, float h, int seed, bool snow, float light = 0.95f)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt(w / 1.5f)); for (int q = 2; q >= 0; q--) for (int i = 0; i < n; i++) { float e = (i + 0.5f * (q % 2) + 0.4f * Hash(i * 3f + q + seed)) / n - 0.5f, z = h * (0.62f + 0.3f * Hash(i * 2f + q * 7f + seed)) * (1f - 0.9f * e * e) * (q == 2 ? 1f : q == 1 ? 0.76f : 0.48f); float x = s + e * w, dd = d + q * 0.9f, l = light * (q == 2 ? 0.74f : q == 1 ? 0.88f : 1f); if (q > 0 && Hash(i * 5f + q * 3f + seed) < 0.62f) { if (andes) Put(k, Yard.Bush, x + 0.5f, y + z * 0.60f, dd + 0.3f, h * 0.30f, i % 2 == 0, l * 0.9f); else Put(k, snow ? HighArt.SnowPine : HighArt.Pine, x + 0.5f, y + z * (snow ? 0.50f : 0.66f), dd + 0.3f, h * (0.5f + 0.3f * Hash(i + seed * 2f)), i % 2 == 0, l, 0.9f); } Put(k, snow ? HighArt.SnowRock : HighArt.Cliff, x, y - 0.1f, dd, z, Hash(i + q + seed) < 0.5f, l, 1.15f); }
        }
    }
}
