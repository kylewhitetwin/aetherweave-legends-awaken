using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The market rebuilt (Kyle, 31 Dec: "the world map and city map look better than battles"): the first place with light painted
    /// into it, as on the maps. Worn paving under drifting sand, puddles, shade where things stand, houses each with their own paint and
    /// weather, sagging awnings, townsfolk across the canal, a painted sky, dark things close to us. Only Tonatitlan's own market
    /// by clear day for now (Rebuilt); the other cities are as they were. Without URP or the shaders it falls back to the old look.
    /// Mesh colours here: on things that stand, rgb is paint and alpha baked light; on the ground, red is baked light, green sand, blue wet.
    /// </summary>
    public partial class CityStage
    {
        /// <summary>Whether this is a place with the new look. A test copy: Tonatitlan's market on a clear day.</summary>
        public static bool Rebuilt(StageChoice c)
        {
            return c.kind == StageKind.City && c.hour == StageHour.Day && c.mood == StageMood.Clear
                && (c.dress & (StageDress.Harbour | StageDress.Drums | StageDress.Held | StageDress.Festival)) == 0;
        }

        bool fresh;
        Material ground;

        // ================================================================ light

        void FreshAir(ref Color sun, ref float power, ref float tilt, ref float turn)
        {
            // the sun comes in low from the left, so every wall has a lit side and a shaded one and shadows rake across the street
            sun = new Color(1f, 0.90f, 0.72f); power = 1.52f; tilt = 37f; turn = 84f;
            AmbientSky = new Color(0.42f, 0.52f, 0.72f); AmbientEquator = new Color(0.46f, 0.49f, 0.58f); AmbientGround = new Color(0.46f, 0.38f, 0.30f);
            FogColor = new Color(0.80f, 0.86f, 0.88f); moteTint = new Color(1f, 0.92f, 0.70f);
            FogStart = 27f; FogEnd = 112f;
            Grade.exposure = 0.24f; Grade.contrast = 13f; Grade.saturation = 8f; Grade.temperature = 1f; Grade.bloom = 0.7f; Grade.vignette = 0.22f;
        }

        /// <summary>The fighters take the street's light: warm from the sun's side, cooler and darker at the feet, a thin bright edge.</summary>
        void LightFighters()
        {
            LightsFighters = true;
            FighterTint = new Color(1f, 0.965f, 0.90f);
            FighterRim = new Color(1f, 0.86f, 0.58f, 0.55f);
            FighterShade = new Color(0.66f, 0.64f, 0.76f, 0.42f);
            ShadowTint = new Color(0.10f, 0.08f, 0.16f, 0.58f);
        }

        // ================================================================ surfaces

        static readonly Vector4 Clouds = new Vector4(0.46f, 12f, 0.55f, 0.28f);

        void FreshSurfaces(Near k)
        {
            var grime = new Color(0.52f, 0.44f, 0.37f);
            System.Func<string, Color, float, Vector4, Material> worn = (tex, tint, bump, age) => WornMat(CityTex.Load(tex), CityTex.LoadNormal(tex), tint, bump, age, grime, Clouds);
            var old = new Vector4(1.0f, 0.75f, 0.9f, 0.16f);
            town = new HousePaint
            {
                wallA = worn("plaster_wall", new Color(1.06f, 1.16f, 1.30f), 0.9f, old), trim = worn("roof_red", new Color(0.92f, 0.92f, 0.92f), 0.6f, new Vector4(0.8f, 0.55f, 0.9f, 0.16f)),
                wood = worn("wood_planks", new Color(0.86f, 0.74f, 0.62f), 0.9f, new Vector4(0.6f, 0.5f, 0.6f, 0.1f)),
                window = worn("window", new Color(0.86f, 0.82f, 0.78f), 0f, new Vector4(0.1f, 0f, 0.3f, 0f)), door = worn("door_wood_carved", new Color(1.05f, 0.90f, 0.76f), 0.5f, new Vector4(0.7f, 0.5f, 0.5f, 0.08f)),
                lit = 0f
            };
            town.wallB = town.wallA;
            stone = worn("stone_block_wall", new Color(0.80f, 0.80f, 0.78f), 1f, new Vector4(0.7f, 0.6f, 0.9f, 0.14f));
            wattle = worn("farm_wattle", new Color(0.98f, 0.88f, 0.74f), 1f, new Vector4(0.3f, 0.45f, 0.5f, 0.05f));
            cloth = worn("banner_fabric_red", new Color(1.02f, 0.92f, 0.86f), 0.5f, new Vector4(0.5f, 0.4f, 0.6f, 0.06f));
            awning = worn("awning_striped", new Color(1.0f, 0.95f, 0.88f), 0.5f, new Vector4(0.5f, 0.5f, 0.5f, 0.07f));
            clay = WornMat(ProtoTextures.Dirt(), null, new Color(1.0f, 0.60f, 0.40f), 0f, new Vector4(0.35f, 0.5f, 0.8f, 0.10f), grime, Clouds);
            sack = WornMat(ProtoTextures.Sand(), null, new Color(1f, 0.98f, 0.94f), 0f, new Vector4(0.25f, 0.4f, 0.4f, 0.04f), grime, Clouds);      // plain cloth and goods: the paint is in the mesh
            ground = GroundMat(CityTex.Load("stone_paving"), CityTex.LoadNormal("stone_paving"), ProtoTextures.Dirt(), new Color(0.99f, 0.95f, 1.02f), 1f, new Color(0.84f, 0.70f, 0.58f), new Vector4(0.26f, 0f, 1f, 0f), Clouds);
            k.flat.Add(ground); k.flat.Add(town.window); k.flat.Add(town.door); k.flat.Add(leaves);
            k[sack].color = new Color(0.86f, 0.70f, 0.46f);       // goods nobody painted are maize and meal
            leaves.color = new Color(0.86f, 0.92f, 0.66f);
            if (detail < 2) foreach (var m in new[] { town.trim, town.wood, wattle, cloth, clay, sack }) k.flat.Add(m);
        }

        // ================================================================ the ground, painted

        static float Bell(float x) { return Mathf.Exp(-x * x); }

        /// <summary>Soft round shade under a thing: side, depth, half width, half depth, how dark.</summary>
        readonly List<float[]> shade = new List<float[]>();

        void Shade(float side, float depth, float w, float d, float dark) { shade.Add(new[] { side, depth, w, d, dark }); }

        float Under(float s, float d)
        {
            float l = 1f;
            for (int i = 0; i < shade.Count; i++)
            {
                var q = shade[i]; float x = (s - q[0]) / q[2], z = (d - q[1]) / q[3], r = x * x + z * z;
                if (r < 5f) l *= 1f - q[4] * Mathf.Exp(-r * r * 0.55f);
            }
            return l;
        }

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly float[,] Pools = { { -11.8f, -3.9f, 2.3f, 0.75f }, { 9.4f, 4.7f, 2.0f, 0.55f }, { -2.2f, 6.9f, 1.7f, 0.5f }, { 3.6f, -5.9f, 2.5f, 0.6f }, { -15.5f, 4.6f, 1.8f, 0.6f }, { 15.5f, -2.2f, 1.9f, 0.6f } };

        Color OurSide(float s, float d)
        {
            // people walk along the street and turn off to the bridge: there the sand is trodden in; the stones show by the quay and the stalls
            float wob = Mathf.PerlinNoise(s * 0.19f + 3f, d * 0.19f + 8f) - 0.5f;
            float along = Bell((d + 0.2f + 1.3f * Mathf.Sin(s * 0.16f) + wob * 2f) / 3.3f);
            float across = Bell((s - BridgeAt - (Quay - d) * 0.16f + wob * 2f) / 2.0f) * Mathf.SmoothStep(0f, 1f, (d + 1f) / 5f);
            float sand = 0.20f + 0.46f * along + 0.42f * across + wob * 0.3f - 0.18f * Mathf.SmoothStep(0f, 1f, (d - 7.3f) / 0.9f);
            float wet = 0f;
            for (int i = 0; i < Pools.GetLength(0); i++) wet = Mathf.Max(wet, Bell((s - Pools[i, 0]) / Pools[i, 2]) * Bell((d - Pools[i, 1]) / Pools[i, 3]));
            float light = Under(s, d);
            light *= Mathf.Lerp(0.46f, 1f, Mathf.SmoothStep(0f, 1f, (d + 9.5f) / 7f));       // darker close to us
            light *= Mathf.Lerp(1f, 0.58f, Mathf.SmoothStep(0f, 1f, (Mathf.Abs(s - 1f) - 7f) / 9f));       // and out to the sides
            return new Color(light, Mathf.Clamp01(sand - wet * 0.3f), Mathf.Clamp01(wet), 1f);
        }

        Color FarSide(float s, float d)
        {
            float wob = Mathf.PerlinNoise(s * 0.23f + 30f, d * 0.23f) - 0.5f, street = Bell((s - BridgeAt) / 2.4f);
            float foot = d < 14f ? Mathf.Lerp(0.72f, 1f, Mathf.Clamp01((13.7f - d) / 0.9f)) : 1f;       // the houses' feet
            return new Color(Under(s, d) * foot, Mathf.Clamp01(0.40f + street * 0.35f + wob * 0.5f), 0f, 1f);
        }

        /// <summary>A floor in small squares, each corner painted.</summary>
        static void PaintedFloor(StageMesh.Builder b, float s0, float s1, float d0, float d1, float step, float tile, System.Func<float, float, Color> paint)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt((s1 - s0) / step)), nz = Mathf.Max(1, Mathf.CeilToInt((d1 - d0) / step)), at = b.Count;
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float s = s0 + (s1 - s0) * i / nx, d = d0 + (d1 - d0) * j / nz;
                    b.v.Add(At(s, 0f, d)); b.n.Add(Vector3.up); b.uv.Add(new Vector2(s / tile, d / tile)); b.col.Add(paint(s, d));
                }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = at + j * (nx + 1) + i, c = a + nx + 1;
                    b.t.Add(a); b.t.Add(c); b.t.Add(c + 1); b.t.Add(a); b.t.Add(c + 1); b.t.Add(a + 1);
                }
        }

        void FreshGround(Near k)
        {
            foreach (var i in Layout(look.kind, look.dress, false, detail))
                switch (i.kind)
                {
                    case Kind.Stall: Shade(i.side + 0.3f, i.depth + 0.1f, 1.9f, 1.25f, 0.52f); break;
                    case Kind.Fallen: Shade(i.side + 0.2f, i.depth - 0.1f, 1.9f, 1.2f, 0.45f); break;
                    case Kind.Basket: case Kind.Jar: case Kind.Sack: case Kind.Plant: Shade(i.side + 0.1f, i.depth, i.r * 1.7f, i.r * 1.3f, 0.5f); break;
                    case Kind.House: if (i.depth < 11f) Shade(i.side, i.depth, i.r + 1.1f, 2.9f, 0.5f); break;
                }
            float step = detail == 0 ? 0.9f : detail == 1 ? 0.6f : 0.42f;
            PaintedFloor(k[ground], -36f, 40f, -14f, Quay, step, 2.35f, OurSide);
            PaintedFloor(k[ground], -46f, 56f, Bank, 48f, detail == 0 ? 2.2f : 1.2f, 2.2f, FarSide);
            System.Func<float, float, Color> plain = (s, d) => new Color(0.74f, 0.4f, 0f, 1f);
            PaintedFloor(k[ground], -90f, -36f, -14f, Quay, 30f, 2.35f, plain); PaintedFloor(k[ground], 40f, 90f, -14f, Quay, 30f, 2.35f, plain);
            PaintedFloor(k[ground], -110f, -46f, Bank, 120f, 40f, 2.2f, plain); PaintedFloor(k[ground], 56f, 120f, Bank, 120f, 40f, 2.2f, plain); PaintedFloor(k[ground], -46f, 56f, 48f, 120f, 40f, 2.2f, plain);
        }

        // ================================================================ the houses

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly Color[] Plasters =
        {
            new Color(0.94f, 0.92f, 0.86f), new Color(0.92f, 0.76f, 0.52f), new Color(1f, 0.99f, 0.95f), new Color(0.88f, 0.67f, 0.56f), new Color(0.90f, 0.84f, 0.70f),
            new Color(0.60f, 0.78f, 0.74f), new Color(0.96f, 0.80f, 0.56f), new Color(0.74f, 0.50f, 0.42f)
        };
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly Color[] Cloths =
        {
            new Color(0.93f, 0.66f, 0.24f), new Color(0.22f, 0.55f, 0.56f), new Color(0.78f, 0.24f, 0.18f), new Color(0.92f, 0.86f, 0.72f), new Color(0.38f, 0.30f, 0.56f), new Color(0.86f, 0.46f, 0.22f)
        };

        static Color Paint(Color c, float light) { c.a = light; return c; }

        /// <summary>Walls without a floor, darker under the roof's edge; the plaster starts somewhere else on every house, so no two crack alike.</summary>
        static void Walls(StageMesh.Builder b, Vector3 foot, Quaternion q, float w, float h, float d, Color c, int seed, float from = 0f)
        {
            var start = new Vector2(Hash(seed * 1.13f + 0.3f) * 3f, Hash(seed * 2.71f) * 3f);
            float turn = Hash(seed * 0.77f) < 0.5f ? -1f : 1f, tile = 2.7f + Hash(seed * 3.3f) * 1.1f;
            var x = new Vector3(w * 0.5f, 0f, 0f); var z = new Vector3(0f, 0f, d * 0.5f); float lip = Mathf.Min(0.75f, h * 0.35f);
            for (int s = 0; s < 4; s++)
            {
                Vector3 l = s == 0 ? -x - z : s == 1 ? x - z : s == 2 ? x + z : -x + z, r = s == 0 ? x - z : s == 1 ? x + z : s == 2 ? -x + z : -x - z;
                float len = (r - l).magnitude;
                for (int part = 0; part < 2; part++)
                {
                    float y0 = part == 0 ? 0f : h - lip, y1 = part == 0 ? h - lip : h; int i = b.Count;
                    System.Func<float, float, Vector2> uv = (u, y) => start + new Vector2(turn * (u + s * 1.7f) / tile, (y + from) / tile);
                    b.Quad(foot + q * (l + Vector3.up * y0), foot + q * (l + Vector3.up * y1), foot + q * (r + Vector3.up * y1), foot + q * (r + Vector3.up * y0), uv(0f, y0), uv(0f, y1), uv(len, y1), uv(len, y0));
                    b.col[i] = b.col[i + 3] = Paint(c, part == 0 ? 0.96f : 1f); b.col[i + 1] = b.col[i + 2] = Paint(c, part == 0 ? 1f : 0.50f);
                }
            }
            int k = b.Count; var up = Vector3.up * h;
            b.Quad(foot + q * (up - x - z), foot + q * (up - x + z), foot + q * (up + x + z), foot + q * (up + x - z), start, start + new Vector2(0f, d / tile), start + new Vector2(w / tile, d / tile), start + new Vector2(w / tile, 0f));
            for (int i = 0; i < 4; i++) b.col[k + i] = Paint(c, 0.9f);
        }

        /// <summary>A cloth stretched between four corners (near left, far left, far right, near right) that sags in the middle; seen from both sides.</summary>
        static void Sail(StageMesh.Builder b, Vector3 a, Vector3 c, Vector3 e, Vector3 g, float sag, int nx, int nz, Vector2 tiles, Color tint, float seed)
        {
            System.Func<float, float, Vector3> p = (u, v) => Vector3.Lerp(Vector3.Lerp(a, g, u), Vector3.Lerp(c, e, u), v)
                - Vector3.up * (sag * 4f * v * (1f - v) * (0.55f + 0.45f * 4f * u * (1f - u)) + 0.05f * Mathf.Sin(u * 15f + seed) * (1f - v));
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float u0 = i / (float)nx, u1 = (i + 1f) / nx, v0 = j / (float)nz, v1 = (j + 1f) / nz;
                    Vector3 p0 = p(u0, v0), p1 = p(u0, v1), p2 = p(u1, v1), p3 = p(u1, v0);
                    Vector2 t0 = new Vector2(u0 * tiles.x, v0 * tiles.y), t1 = new Vector2(u0 * tiles.x, v1 * tiles.y), t2 = new Vector2(u1 * tiles.x, v1 * tiles.y), t3 = new Vector2(u1 * tiles.x, v0 * tiles.y);
                    int k = b.Count; var thin = Vector3.up * 0.035f; b.Quad(p0, p1, p2, p3, t0, t1, t2, t3); b.Quad(p3 - thin, p2 - thin, p1 - thin, p0 - thin, t3, t2, t1, t0);
                    for (int m = 0; m < 4; m++) { b.col[k + m] = Paint(tint, 1f); b.col[k + 4 + m] = Paint(tint, 0.72f); }
                }
        }

        /// <summary>One town house: its own plaster, a painted foot, a cornice, stepped corners, a shaded door, and something of whoever lives there.</summary>
        void FreshHouse(Near k, Vector3 at, float yaw, float w, float h, float d, int seed, int near)
        {
            var q = Quaternion.Euler(0f, 30f + yaw, 0f); var up = Vector3.up; var right = q * Vector3.right;
            var wall = k[town.wallA]; var trim = k[town.trim]; var wood = k[town.wood]; var plain = k[sack];
            var c = Plasters[(seed * 3 + (at.x * 0.866f - (at.z - 0.7f) * 0.5f < BridgeAt ? 2 : 6) + 800) % Plasters.Length];       // never the same as the house next door
            float age = 0.90f + 0.10f * Hash(seed * 8.1f); c = new Color(c.r * age, c.g * age, c.b * age, 1f);
            bool red = Hash(seed * 9.7f) < 0.62f; var band = red ? Color.white : new Color(0.55f, 0.50f, 0.52f);
            Walls(wall, at, q, w, h, d, c, seed);
            System.Action<StageMesh.Builder, Vector3, Vector3, Color, float> box = (b, mid, size, tint, tile) => { int i = b.Count; b.Box(at + q * mid, size, q, tile); for (; i < b.Count; i++) b.col[i] = tint; };
            // a painted foot on most, as high as the owner liked
            if (Hash(seed * 3.7f) < 0.7f) { float f = 0.45f + 0.5f * Hash(seed * 4.9f); box(trim, new Vector3(0f, f * 0.5f, 0f), new Vector3(w + 0.05f, f, d + 0.05f), Paint(band, 0.86f), 2f); }
            box(trim, new Vector3(0f, h - 0.06f, 0f), new Vector3(w + 0.26f, 0.22f, d + 0.26f), Paint(band, 1f), 2f);
            box(wall, new Vector3(0f, h - 0.24f, 0f), new Vector3(w + 0.13f, 0.12f, d + 0.13f), Paint(c, 0.7f), 3f);
            if (near > 0)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    box(wall, new Vector3(0f, h + 0.22f, s * (d * 0.5f - 0.1f)), new Vector3(w, 0.38f, 0.2f), Paint(c, 1f), 3f);
                    box(wall, new Vector3(s * (w * 0.5f - 0.1f), h + 0.22f, 0f), new Vector3(0.2f, 0.38f, d - 0.4f), Paint(c, 1f), 3f);
                }
                if (Hash(seed * 7.1f) < 0.5f)       // stepped corners
                    for (int s = -1; s <= 1; s += 2) { box(wall, new Vector3(s * (w * 0.5f - 0.22f), h + 0.55f, -d * 0.5f + 0.22f), new Vector3(0.5f, 0.32f, 0.5f), Paint(c, 1f), 3f); box(trim, new Vector3(s * (w * 0.5f - 0.22f), h + 0.74f, -d * 0.5f + 0.22f), new Vector3(0.34f, 0.12f, 0.34f), Paint(band, 1f), 2f); }
                int beams = Mathf.Max(3, Mathf.RoundToInt(w / 0.8f));
                if (near > 1) for (int i = 0; i < beams; i++) box(wood, new Vector3((i + 0.5f) / beams * w - w * 0.5f, h - 0.46f, -d * 0.5f - 0.12f), new Vector3(0.14f, 0.14f, 0.32f), Paint(Color.white, 0.8f), 1f);
            }
            float front = -d * 0.5f - 0.03f, doorAt = (Hash(seed * 4.3f) - 0.5f) * (w - 1.9f);
            System.Action<Material, Vector3, float, float, Color> card = (m, foot, cw, ch, tint) => { int i = k[m].Count; k[m].Card(at + q * foot, cw, ch, right, Vector2.zero, Vector2.one); for (int j = 0; j < 4; j++) k[m].col[i + j] = Paint(tint, tint.a * (j == 1 || j == 2 ? 0.62f : 1f)); };
            if (near > 0)
            {
                // the door stands back in the wall: lintel, two jambs and a step, dark at the top
                for (int s = -1; s <= 1; s += 2) box(trim, new Vector3(doorAt + s * 0.60f, 0.98f, front - 0.06f), new Vector3(0.20f, 1.96f, 0.22f), Paint(band, 0.95f), 2f);
                box(trim, new Vector3(doorAt, 2.04f, front - 0.08f), new Vector3(1.56f, 0.24f, 0.28f), Paint(band, 1f), 2f);
                box(k[stone], new Vector3(doorAt, 0.07f, front - 0.22f), new Vector3(1.5f, 0.14f, 0.5f), Paint(Color.white, 0.95f), 1.2f);
                card(town.door, new Vector3(doorAt, 0.1f, front - 0.01f), 1.04f, 1.84f, new Color(1f, 1f, 1f, 0.9f));
            }
            int floors = h > 3.7f ? 2 : 1, across = Mathf.Max(1, Mathf.FloorToInt(w / 1.9f));
            for (int f = 0; f < floors; f++)
                for (int i = 0; i < across; i++)
                {
                    float x = (i + 0.5f) / across * w - w * 0.5f, y = floors == 2 && f == 1 ? h * 0.60f : Mathf.Min(h * 0.42f, 1.25f), size = Mathf.Min(0.80f, h * 0.27f);
                    if (near > 0 && f == 0 && Mathf.Abs(x - doorAt) < 1.25f) continue;
                    card(town.window, new Vector3(x, y, front), size, size, Color.white);
                    if (near < 1) continue;
                    box(trim, new Vector3(x, y - 0.06f, front - 0.06f), new Vector3(size + 0.24f, 0.10f, 0.18f), Paint(band, 1f), 2f);       // a sill (the trim casts only on High: on Medium its shadow came out jagged)
                    if (Hash(seed * 2.9f + i * 3.1f + f) < 0.4f)      // a shade cloth over it
                    {
                        var tint = Cloths[(seed + i * 2 + f) % Cloths.Length]; float sw = size * 0.5f + 0.16f;
                        Sail(plain, at + q * new Vector3(x - sw, y + size - 0.06f, front - 0.52f), at + q * new Vector3(x - sw, y + size + 0.22f, front), at + q * new Vector3(x + sw, y + size + 0.22f, front), at + q * new Vector3(x + sw, y + size - 0.06f, front - 0.52f), 0.05f, 3, 2, Vector2.one, tint, seed);
                    }
                }
            if (near > 0 && Hash(seed * 5.3f) < 0.45f)
            {
                var tint = Cloths[(seed * 3 + 1) % Cloths.Length];
                Sail(plain, at + q * new Vector3(doorAt - 0.95f, 2.16f, front - 1.0f), at + q * new Vector3(doorAt - 0.95f, 2.52f, front), at + q * new Vector3(doorAt + 0.95f, 2.52f, front), at + q * new Vector3(doorAt + 0.95f, 2.16f, front - 1.0f), 0.10f, 5, 3, new Vector2(2f, 1f), tint, seed * 2f);
            }
            // on the roof: pots, a reed shelter, a rolled mat
            if (near > 0)
            {
                float roof = h + 0.02f, what = Hash(seed * 6.7f);
                if (what < 0.34f)
                {
                    float sx = (Hash(seed * 1.9f) - 0.5f) * (w - 2.2f);
                    for (int a = -1; a <= 1; a += 2) for (int e = -1; e <= 1; e += 2) box(wood, new Vector3(sx + a * 0.9f, h + 0.7f, e * 0.7f), new Vector3(0.09f, 1.4f, 0.09f), Color.white, 1f);
                    int i0 = k[wattle].Count; k[wattle].Box(at + q * new Vector3(sx, h + 1.42f, 0f), new Vector3(2.1f, 0.10f, 1.7f), q * Quaternion.Euler(-6f, 0f, 3f), 1.4f, true); for (; i0 < k[wattle].Count; i0++) k[wattle].col[i0] = Color.white;
                }
                if (what > 0.25f && near > 1)
                    for (int i = 0; i < 3; i++)
                    {
                        float px = (Hash(seed * 2.3f + i * 5.1f) - 0.5f) * (w - 1f); var p = at + q * new Vector3(px, roof + 0.36f, -d * 0.5f + 0.14f);
                        Jar(k, p, 0.15f + 0.08f * Hash(seed + i), 0.34f);
                        if (i != 1) { bool flip = i == 0; k[leaves].Card(p + up * 0.22f, 0.8f, 0.72f, right, new Vector2(flip ? 1f : 0f, 0f), new Vector2(flip ? 0f : 1f, 1f)); }
                    }
            }
            if (near < 1 || Hash(seed * 2.17f) >= 0.42f) return;
            // an upper room set back, with its own paint
            float uw = w * 0.54f, ud = d * 0.6f, uh = Mathf.Min(2.1f, h * 0.55f), ux = (Hash(seed * 6.1f) < 0.5f ? -1f : 1f) * w * 0.2f;
            var c2 = Plasters[(seed * 5 + 2) % Plasters.Length]; var u = at + up * h + q * new Vector3(ux, 0f, d * 0.12f);
            Walls(wall, u, q, uw, uh, ud, c2, seed + 50, h);
            int i1 = trim.Count; trim.Box(u + up * uh, new Vector3(uw + 0.22f, 0.2f, ud + 0.22f), q, 2f); for (; i1 < trim.Count; i1++) trim.col[i1] = band;
            k[town.window].Card(u + up * (uh * 0.32f) + q * new Vector3(0f, 0f, -ud * 0.5f - 0.04f), 0.74f, 0.74f, right, Vector2.zero, Vector2.one);
        }

        /// <summary>Takes the edges off what was just added from i on: a heap of meal or a full sack is round, not cut like a gem.</summary>
        static void Round(StageMesh.Builder b, int i, Vector3 middle)
        {
            for (; i < b.Count; i++) { var d = b.v[i] - middle; d.y = d.y * 1.5f + 0.05f; b.n[i] = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.up; }
        }

        // ================================================================ the stalls

        /// <summary>A stall's roof: some striped, some plain dyed cloth, all sagging between their poles.</summary>
        void StallRoof(Near k, Item i, Vector3 at, Quaternion q, float w, float d)
        {
            bool striped = i.seed % 4 != 1 && i.seed % 4 != 2; var tint = striped ? Color.white : i.seed % 4 == 1 ? new Color(0.95f, 0.66f, 0.20f) : new Color(0.16f, 0.50f, 0.66f);      // the colours the market has on the map
            Sail(k[striped ? awning : sack], at + q * new Vector3(-w * 0.54f, 2.02f, -d * 0.66f), at + q * new Vector3(-w * 0.54f, 2.58f, d * 0.5f), at + q * new Vector3(w * 0.54f, 2.58f, d * 0.5f), at + q * new Vector3(w * 0.54f, 2.02f, -d * 0.66f), 0.17f, 8, 5, new Vector2(1.6f, 1f), tint, i.seed);
            // strings of chillies and herbs hung from the front pole
            for (int j = 0; j < 4; j++)
            {
                float x = (j - 1.5f) * w * 0.2f + (Hash(i.seed + j * 2.2f) - 0.5f) * 0.2f, len = 0.28f + 0.22f * Hash(i.seed * 3f + j);
                var b = k[sack]; int n = b.Count; b.Frustum(at + q * new Vector3(x, 1.96f - len, -d * 0.44f), 0.035f, 0.085f, len, 6, 1f, true, Quaternion.identity);
                var g = j % 2 == 0 ? new Color(0.76f, 0.16f, 0.10f) : new Color(0.45f, 0.52f, 0.20f); for (; n < b.Count; n++) b.col[n] = g;
            }
        }

        /// <summary>A stall that was knocked over: the cloth lies in a heap over the tipped table, poles sticking out, goods rolled away.</summary>
        void Wreck(Near k, Item i)
        {
            var q = Quaternion.Euler(0f, 30f + (Hash(i.seed * 2.1f) - 0.5f) * 26f, 0f); var at = At(i.side, 0f, i.depth); float w = i.r * 2f;
            var wood = k[town.wood];
            wood.Box(at + q * new Vector3(0.1f, 0.42f, 0.35f), new Vector3(w * 0.8f, 0.1f, 1.0f), q * Quaternion.Euler(-62f, 0f, 4f), 1.2f, true);
            wood.Box(at + q * new Vector3(-w * 0.38f, 0.5f, 0.1f), new Vector3(0.1f, 2.3f, 0.1f), q * Quaternion.Euler(24f, 0f, 52f), 1f, true);
            wood.Box(at + q * new Vector3(w * 0.34f, 0.62f, 0.3f), new Vector3(0.1f, 1.7f, 0.1f), q * Quaternion.Euler(-10f, 0f, -24f), 1f, true);
            var b = k[awning]; const int N = 12, M = 8; int s0 = b.Count;
            System.Func<float, float, Vector3> p = (u, v) =>
            {
                float x = (u - 0.5f) * w * 1.08f, z = (v - 0.42f) * 1.9f;
                float y = 0.86f * Bell((z - 0.25f) / 0.52f) * (0.72f + 0.28f * Mathf.Cos(x * 1.4f + i.seed)) * Mathf.SmoothStep(0f, 1f, (1f - Mathf.Abs(u - 0.5f) * 2f) * 3.2f);
                y += 0.10f * Mathf.Sin(x * 5f + z * 2.3f + i.seed) * Mathf.Clamp01(y * 3f) + 0.03f + 0.03f * Mathf.Sin(x * 7f + z * 4f);
                return at + q * new Vector3(x + 0.1f * Mathf.Sin(z * 4f + i.seed), Mathf.Max(0.02f, y), z);
            };
            for (int z = 0; z <= M; z++)
                for (int x = 0; x <= N; x++)
                {
                    float u = x / (float)N, v = z / (float)M; var c = p(u, v); var du = p(u + 0.02f, v) - p(u - 0.02f, v); var dv = p(u, v + 0.02f) - p(u, v - 0.02f);
                    b.v.Add(c); b.n.Add(Vector3.Cross(dv, du).normalized); b.uv.Add(new Vector2(u * 1.6f, v)); b.col.Add(new Color(0.95f, 0.92f, 0.88f, 0.62f + 0.38f * Mathf.Clamp01(c.y * 2.2f)));
                }
            for (int z = 0; z < M; z++) for (int x = 0; x < N; x++) { int a = s0 + z * (N + 1) + x, c = a + N + 1; b.t.Add(a); b.t.Add(c); b.t.Add(c + 1); b.t.Add(a); b.t.Add(c + 1); b.t.Add(a + 1); }
            for (int j = 0; j < 9; j++)
            {
                float r = 0.09f + 0.06f * Hash(j * 1.7f + i.seed), sx = i.side + (Hash(i.seed + j * 1.3f) - 0.5f) * 3.6f, sd = i.depth - 1.0f - 0.55f * Hash(j + i.seed * 2f);
                int n = k[sack].Count; Stone(k[sack], At(sx, 0f, sd), r, r * 1.5f, i.seed + j); Round(k[sack], n, At(sx, 0f, sd));
                var g = j % 3 == 0 ? new Color(0.90f, 0.42f, 0.12f) : j % 3 == 1 ? new Color(0.90f, 0.72f, 0.24f) : new Color(0.55f, 0.62f, 0.22f); for (; n < k[sack].Count; n++) k[sack].col[n] = g;
            }
        }

        // ================================================================ sky, townsfolk, and what moves

        void FreshBackdrop(Near k, Transform root)
        {
            var t = CityTex.Load("sky_pano_day");
            if (t != null)
            {
                var b = new StageMesh.Builder(); StageDraw.Panel(b, 0f, -6f, 135f, 420f, 84f, new Vector2(0f, 0.02f), new Vector2(1.25f, 0.98f), Color.white);
                t.wrapMode = TextureWrapMode.Repeat; Piece("Sky", b.ToMesh("Sky"), Unlit(t, new Color(1f, 0.97f, 0.90f), 1500), root, false);
            }
            // the city's other temples, far off in the haze
            SmallTemple(k, stone, town, At(-31f, 0f, 66f), 6f, 19f, 6, 2.1f); SmallTemple(k, stone, town, At(36f, 0f, 74f), -5f, 23f, 6, 2.5f); SmallTemple(k, stone, town, At(-66f, 0f, 70f), 4f, 16f, 5, 2f);
            // people who ran over the bridge, watching from the other bank
            string[] who = { "adult_coati_woman", "servant_rabbit_man", "merchant_armadillo", "adult_peccary_man", "adult_kinkajou_woman" };
            float[,] spot = { { -12.1f, 13.0f, 1.72f }, { -11.1f, 13.25f, 1.66f }, { 6.2f, 13.05f, 1.62f }, { 13.9f, 13.2f, 1.74f }, { -3.2f, 13.1f, 1.68f } };
            for (int i = 0; i < (detail == 0 ? 2 : detail == 1 ? 3 : who.Length); i++)
            {
                var a = Resources.Load<Texture2D>("Citizens/Full/" + who[i]); if (a == null) continue;
                var b = new StageMesh.Builder(); var at = At(spot[i, 0], 0f, spot[i, 1]); float h = spot[i, 2], w = h * a.width / Mathf.Max(1f, a.height);
                b.Card(at, w, h, StageMesh.YawRight(at, RestCamera), Vector2.zero, Vector2.one);
                Piece("Folk", b.ToMesh("Folk"), Unlit(a, new Color(0.98f, 0.95f, 0.92f), 2600), root, false);
                folk.Add(new Vector3(spot[i, 0], spot[i, 1], w));
            }
        }
        readonly List<Vector3> folk = new List<Vector3>();

        void FreshPaint(StageMesh.Builder b)
        {
            foreach (var f in folk) StageDraw.Lie(b, f.x + 0.25f, 0.012f, f.y + 0.05f, f.z * 1.7f, 0.5f, new Color(0.08f, 0.06f, 0.10f, 0.6f));
            // petals, husks and straw on the ground
            var bits = new[] { new Color(0.93f, 0.55f, 0.12f), new Color(0.90f, 0.76f, 0.42f), new Color(0.78f, 0.24f, 0.14f), new Color(0.55f, 0.58f, 0.24f), new Color(0.86f, 0.74f, 0.46f) };
            for (int i = 0; i < (detail == 0 ? 20 : 74); i++)
            {
                float near = i % 3 == 0 ? Roll(-5.5f, 6.5f) : Roll(4.6f, 7f), s = i % 2 == 0 ? Roll(-15f, -3f) : Roll(3f, 17f), w = Roll(0.10f, 0.24f);
                var c = bits[i % bits.Length]; c.a = 0.95f; StageDraw.Lie(b, s, 0.013f, near, w * (i % 4 == 1 ? 2.2f : 1f), w * 0.8f, c);
            }
            // haze along the horizon, so the city melts into the sky
            var solid = new Vector2(0.5f, 0.5f); var h0 = FogColor; var h1 = FogColor; h1.a = 0f;
            b.ColoredQuad(At(-200f, -6f, 128f), At(-200f, 3f, 128f), At(200f, 3f, 128f), At(200f, -6f, 128f), h0, h0, h0, h0, solid);
            b.ColoredQuad(At(-200f, 3f, 128f), At(-200f, 15f, 128f), At(200f, 15f, 128f), At(200f, 3f, 128f), h0, h1, h1, h0, solid);
        }

        StageMesh.QuadBatch washB, birdB;
        const int Wash = 7, Birds = 6;

        void FreshEffects(Transform root)
        {
            washB = Batch("Washing", Wash, Unlit(ProtoTextures.Sand(), Color.white, 2700), root);
            if (detail > 0) birdB = Batch("Birds", Birds * 2, Unlit(null, new Color(0.20f, 0.18f, 0.22f, 0.85f), 2992), root);
        }

        /// <summary>The washing line over the street up to the temple.</summary>
        static Vector3 OnLine(float t) { return At(Mathf.Lerp(BridgeAt - 2.3f, BridgeAt + 2.3f, t), 3.55f - 0.34f * 4f * t * (1f - t), 15.0f); }

        void FreshTick(float time)
        {
            if (washB != null)
            {
                for (int i = 0; i < Wash; i++)
                {
                    var c = Cloths[(i * 5 + 3) % Cloths.Length]; float hang = 0.55f + 0.25f * Hash(i * 3.1f), sway = 0.07f * Mathf.Sin(time * 1.5f + i * 0.9f) + 0.04f * Mathf.Sin(time * 2.7f + i * 2f);
                    var top = OnLine((i + 0.7f) / (Wash + 0.4f));
                    washB.SetLean(i, top, 0.48f, -hang, StageDraw.Right, StageDraw.Right * sway - StageDraw.Away * (0.1f + sway), Standing(c));
                }
                washB.Apply();
            }
            if (birdB != null)
            {
                for (int i = 0; i < Birds; i++)
                {
                    float go = Mathf.Repeat(time * 0.9f + i * 1.35f + (i % 2) * 0.5f, 60f) - 26f, flap = Mathf.Sin(time * 9f + i * 1.7f) * 0.55f;
                    var at = At(go, 4.0f + 0.35f * Mathf.Sin(time * 0.5f + i) + i * 0.07f, 19f + (i % 3) * 0.8f);
                    for (int s = 0; s < 2; s++) birdB.SetLean(i * 2 + s, at, 0.15f, 0f, StageDraw.Right, StageDraw.Away * (s == 0 ? 0.42f : -0.42f) + Vector3.up * (0.1f + flap * 0.4f) - StageDraw.Right * 0.1f, Color.white);
                }
                birdB.Apply();
            }
        }
    }
}
