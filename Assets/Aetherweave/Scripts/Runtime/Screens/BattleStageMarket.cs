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
        /// <summary>Whether this is a place with the new look. Every city street at any hour, and the gardens by clear day.</summary>
        public static bool Rebuilt(StageChoice c)
        {
            return c.kind == StageKind.City || c.kind == StageKind.Gardens && c.hour == StageHour.Day && c.mood == StageMood.Clear;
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
            FogStart = 27f; FogEnd = 112f; airMist = new Vector4(0.9f, 0.16f, 26f, 0.16f); mistTint = new Color(0.90f, 0.90f, 0.86f); distance = 0.6f; BlurFrom = 30f; BlurTo = 85f;
            Grade.exposure = 0.24f; Grade.contrast = 13f; Grade.saturation = 8f; Grade.temperature = 1f; Grade.bloom = 0.7f; Grade.vignette = 0.22f;
            if (!PlainDay) OtherAir(ref sun, ref power, ref tilt, ref turn);
        }

        bool PlainDay { get { return look.hour == StageHour.Day && look.mood == StageMood.Clear; } }
        bool Ashes { get { return look.mood == StageMood.Smoke || Burning; } }

        /// <summary>The same street at the other hours, and when it burns: the sun low and orange or gone, and the fires' light doing the work.</summary>
        void OtherAir(ref Color sun, ref float power, ref float tilt, ref float turn)
        {
            float fire = 0f;
            if (look.hour == StageHour.Dusk) { sun = new Color(1f, 0.64f, 0.38f); power = 1.55f; tilt = 20f; turn = 92f; AmbientSky = new Color(0.44f, 0.42f, 0.66f); AmbientEquator = new Color(0.50f, 0.42f, 0.52f); AmbientGround = new Color(0.38f, 0.28f, 0.28f); FogColor = new Color(0.86f, 0.60f, 0.50f); mistTint = new Color(0.96f, 0.72f, 0.58f); moteTint = new Color(1f, 0.76f, 0.44f); Grade.exposure = 0.34f; Grade.temperature = 5f; Grade.bloom = 0.85f; fire = 1.3f; }
            else if (look.hour == StageHour.Dawn) { sun = new Color(1f, 0.80f, 0.62f); power = 1.4f; tilt = 24f; AmbientSky = new Color(0.48f, 0.52f, 0.72f); AmbientEquator = new Color(0.52f, 0.48f, 0.54f); FogColor = new Color(0.90f, 0.78f, 0.72f); mistTint = FogColor; Grade.exposure = 0.28f; }
            else if (look.hour == StageHour.Night) { sun = new Color(0.56f, 0.70f, 1f); power = 0.72f; tilt = 42f; turn = 70f; AmbientSky = new Color(0.22f, 0.30f, 0.54f); AmbientEquator = new Color(0.21f, 0.26f, 0.44f); AmbientGround = new Color(0.15f, 0.16f, 0.25f); FogColor = new Color(0.13f, 0.19f, 0.34f); mistTint = new Color(0.20f, 0.28f, 0.46f); moteTint = new Color(1f, 0.80f, 0.50f); Grade.exposure = 0.46f; Grade.temperature = -3f; Grade.bloom = 0.95f; fire = 2.0f; }
            if (look.mood == StageMood.Mist) { mistTint = Color.Lerp(mistTint, new Color(0.86f, 0.90f, 0.93f), 0.5f); airMist = new Vector4(1.6f, 0.6f, 22f, 0.12f); FogStart = 24f; FogEnd = 80f; power *= 0.8f; }
            if (Ashes) { FogColor = Color.Lerp(FogColor, Burning ? new Color(0.62f, 0.31f, 0.20f) : new Color(0.40f, 0.36f, 0.34f), Night ? 0.35f : 0.65f); mistTint = FogColor; airMist = new Vector4(1.5f, 0.55f, 25f, 0.10f); FogStart = 24f; FogEnd = 88f; power *= Night ? 0.95f : 0.72f; Grade.saturation = Burning ? 3f : 0f; Grade.exposure -= Night ? 0.02f : 0.14f; fire = Burning ? 1.5f : Mathf.Max(fire, 0.7f); }
            if (fire > 0f) { var at = new List<Vector4>(); foreach (var i in Layout(look.kind, look.dress, Fires, detail)) if (i.kind == Kind.Fire && at.Count < 6) { var p = At(i.side, 2.2f, i.depth); at.Add(new Vector4(p.x, p.y, p.z, fire)); } if (Burning && at.Count < 6) { var p = At(-16f, 2.4f, 12.6f); at.Add(new Vector4(p.x, p.y, p.z, 2.4f)); p = At(20f, 2.4f, 12.6f); if (at.Count < 6) at.Add(new Vector4(p.x, p.y, p.z, 2.4f)); } hearths = at.ToArray(); }
        }

        /// <summary>A plundered street: some of the goods are gone, broken stone and burned beams in their place.</summary>
        bool Plundered(Near k, Item i, Vector3 at)
        {
            if (!Has(StageDress.Held) && !Ashes || i.kind != Kind.Goods || i.seed % 5 > 2) return false; if (i.depth < 5.8f && i.depth > ClearNear || i.seed % 5 == 0) return true;
            var b = k[solid]; var c = i.seed % 2 == 0 ? new Color(0.70f, 0.63f, 0.55f) : new Color(0.56f, 0.24f, 0.18f); float r = Mathf.Min(0.85f, i.h * 0.75f); if (i.depth > ClearFar && i.side > ClearLeft && i.side < ClearRight) r = Mathf.Min(r, 0.3f + (i.depth - ClearFar) * 0.5f); Rubble(b, at, r, detail == 0 ? 5 : 8, i.seed, c);
            if (i.seed % 3 == 0 && i.depth > 6f) for (int j = 0; j < 2; j++) Beam(b, at, at + StageDraw.Right * ((j * 2 - 1) * 0.9f) + Vector3.up * (0.8f + 0.5f * Hash(i.seed + j)), 0.08f, 0.05f, 5, new Color(0.13f, 0.10f, 0.09f, 0.6f), new Color(0.26f, 0.20f, 0.18f, 1f)); return true;
        }

        /// <summary>The fighters take the street's light: warm from the sun's side, cooler and darker at the feet, a thin bright edge.</summary>
        void LightFighters()
        {
            if (!PlainDay) { FightersTake(Night ? new Color(0.88f, 0.91f, 1f) : look.hour == StageHour.Dusk ? new Color(1f, 0.90f, 0.82f) : new Color(1f, 0.95f, 0.90f), 0.55f, 0.42f, 0.5f); if (Night) FighterRim = new Color(1f, 0.66f, 0.34f, 0.5f); return; }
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
            StartKit(k, detail, Clouds.x); var old = new Vector4(1.0f, 0.75f, 0.9f, Ashes ? 0.34f : 0.16f); bool sea = Has(StageDress.Harbour), hill = Has(StageDress.Drums); float lit = town.lit; var glow = town.night; var wallTint = sea ? new Color(0.92f, 1.20f, 1.62f) : hill ? new Color(0.98f, 1.22f, 1.40f) : Ashes ? new Color(0.88f, 0.92f, 1.02f) : new Color(1.06f, 1.16f, 1.30f);
            town = new HousePaint
            {
                wallA = worn("plaster_wall", wallTint, 0.9f, old), trim = worn(sea || hill ? "plaster_wall" : "roof_red", sea ? new Color(0.20f, 0.48f, 0.98f) : hill ? new Color(0.14f, 0.50f, 0.42f) : new Color(0.92f, 0.92f, 0.92f), 0.6f, new Vector4(0.8f, 0.55f, 0.9f, 0.16f)),
                wood = worn("wood_planks", new Color(0.86f, 0.74f, 0.62f), 0.9f, new Vector4(0.6f, 0.5f, 0.6f, 0.1f)),
                window = worn("window", new Color(0.86f, 0.82f, 0.78f), 0f, new Vector4(0.1f, 0f, 0.3f, 0f)), door = worn("door_wood_carved", new Color(1.05f, 0.90f, 0.76f), 0.5f, new Vector4(0.7f, 0.5f, 0.5f, 0.08f)),
                lit = lit, night = glow, reach = 90f
            }; if (glow != null) k.flat.Add(glow);
            town.wallB = town.wallA;
            stone = worn("stone_block_wall", new Color(0.80f, 0.80f, 0.78f), 1f, new Vector4(0.7f, 0.6f, 0.9f, 0.14f));
            wattle = worn("farm_wattle", new Color(0.98f, 0.88f, 0.74f), 1f, new Vector4(0.3f, 0.45f, 0.5f, 0.05f));
            cloth = Has(StageDress.Held) ? WornMat(ProtoTextures.Sand(), null, new Color(0.30f, 0.33f, 0.42f), 0f, new Vector4(0.5f, 0.4f, 0.6f, 0.06f), grime, Clouds) : hill ? WornMat(ProtoTextures.Sand(), null, new Color(0.10f, 0.38f, 0.24f), 0f, new Vector4(0.5f, 0.4f, 0.6f, 0.06f), grime, Clouds) : worn("banner_fabric_red", new Color(1.02f, 0.92f, 0.86f), 0.5f, new Vector4(0.5f, 0.4f, 0.6f, 0.06f));
            awning = worn("awning_striped", new Color(1.0f, 0.95f, 0.88f), 0.5f, new Vector4(0.5f, 0.5f, 0.5f, 0.07f));
            clay = WornMat(ProtoTextures.Dirt(), null, new Color(1.0f, 0.60f, 0.40f), 0f, new Vector4(0.35f, 0.5f, 0.8f, 0.10f), grime, Clouds);
            sack = WornMat(ProtoTextures.Sand(), null, new Color(1f, 0.98f, 0.94f), 0f, new Vector4(0.25f, 0.4f, 0.4f, 0.04f), grime, Clouds);      // plain cloth and goods: the paint is in the mesh
            ground = GroundMat(CityTex.Load("stone_paving"), CityTex.LoadNormal("stone_paving"), ProtoTextures.Dirt(), new Color(0.99f, 0.95f, 1.02f), 1f, new Color(0.84f, 0.70f, 0.58f), new Vector4(0.26f, 0f, 1f, 0f), Clouds);
            var sheet = CityTex.Load("market_goods"); if (sheet != null) { sheet.wrapMode = TextureWrapMode.Clamp; goods = LeafMat(sheet, new Color(1f, 0.98f, 0.95f), Clouds); k.flat.Add(goods); }
            if (Gardens) GardenSurfaces(k);
            k.flat.Add(ground); k.flat.Add(town.window); k.flat.Add(town.door); k.flat.Add(leaves);
            k[sack].color = new Color(0.86f, 0.70f, 0.46f);       // goods nobody painted are maize and meal
            leaves.color = new Color(0.86f, 0.92f, 0.66f);
            if (detail < 2) foreach (var m in new[] { town.trim, town.wood, wattle, cloth, clay, sack }) k.flat.Add(m);
        }

        // ================================================================ the ground, painted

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
            float light = LightAt(s, d);
            light *= Mathf.Lerp(0.46f, 1f, Mathf.SmoothStep(0f, 1f, (d + 9.5f) / 7f));       // darker close to us
            light *= Mathf.Lerp(1f, 0.58f, Mathf.SmoothStep(0f, 1f, (Mathf.Abs(s - 1f) - 7f) / 9f));       // and out to the sides
            if (Ashes) { wet = 0f; light *= 0.88f - 0.5f * Mathf.Clamp01((Mathf.PerlinNoise(s * 0.33f + 31f, d * 0.38f + 17f) - 0.48f) * 3f); }      // soot
            return new Color(light, Mathf.Clamp01(sand - wet * 0.3f), Mathf.Clamp01(wet), 1f);
        }

        Color FarSide(float s, float d)
        {
            float wob = Mathf.PerlinNoise(s * 0.23f + 30f, d * 0.23f) - 0.5f, street = Bell((s - BridgeAt) / 2.4f);
            float foot = d < 14f ? Mathf.Lerp(0.72f, 1f, Mathf.Clamp01((13.7f - d) / 0.9f)) : 1f;       // the houses' feet
            return new Color(LightAt(s, d) * foot, Mathf.Clamp01(0.40f + street * 0.35f + wob * 0.5f), 0f, 1f);
        }

        void FreshGround(Near k)
        {
            foreach (var i in Layout(look.kind, look.dress, false, detail))
                switch (i.kind)
                {
                    case Kind.Stall: Darken(i.side + 0.3f, i.depth + 0.1f, 1.9f, 1.25f, 0.52f); break;
                    case Kind.Fallen: Darken(i.side + 0.2f, i.depth - 0.1f, 1.9f, 1.2f, 0.45f); break;
                    case Kind.Goods: case Kind.Booth: case Kind.Basket: case Kind.Jar: case Kind.Sack: case Kind.Plant: if (i.y > 0.1f) break; Darken(i.side + 0.1f, i.depth, i.r * 1.7f, i.r * 1.3f, 0.5f); break;
                    case Kind.House: if (i.depth < 11f) Darken(i.side, i.depth, i.r + 1.1f, 2.9f, 0.5f); break;
                }
            // rugs still lying where they were laid out to sell
            if (goods != null)
            {
                float[,] laid = { { -10.9f, 2.6f, 1.9f, 1.5f, 12f }, { 12.3f, -3.7f, 2.1f, 1.6f, -9f }, { 3.4f, 4.9f, 1.7f, 1.2f, 6f }, { -11.6f, -3.6f, 1.9f, 1.4f, -14f }, { 13.0f, 2.4f, 1.7f, 1.3f, 10f } };
                for (int i = 0; i < laid.GetLength(0); i++)
                {
                    var g = At(laid[i, 0], 0.018f, laid[i, 1]); var turn = Quaternion.Euler(0f, laid[i, 4], 0f); Vector3 u = turn * StageDraw.Right * (laid[i, 2] * 0.5f), v = turn * StageDraw.Away * (laid[i, 3] * 0.5f); var b = k[goods]; int n = b.Count;
                    b.Quad(g - u - v, g - u + v, g + u + v, g + u - v, new Vector2(0.505f, 0.505f), new Vector2(0.505f, 0.745f), new Vector2(0.745f, 0.745f), new Vector2(0.745f, 0.505f));
                    for (int j = 0; j < 4; j++) b.col[n + j] = Paint(i % 2 == 0 ? new Color(0.90f, 0.84f, 0.80f) : new Color(0.62f, 0.80f, 0.92f), 0.85f);
                }
            }
            float step = detail == 0 ? 0.9f : 0.65f;
            PaintedFloor(k[ground], -36f, 40f, -14f, Quay, step, 2.35f, OurSide);
            PaintedFloor(k[ground], -46f, 56f, Bank, 48f, 2.2f, 2.2f, FarSide);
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
            new Color(0.93f, 0.66f, 0.24f), new Color(0.20f, 0.50f, 0.66f), new Color(0.78f, 0.24f, 0.18f), new Color(0.92f, 0.86f, 0.72f), new Color(0.38f, 0.30f, 0.56f), new Color(0.86f, 0.46f, 0.22f)
        };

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
                    card(town.Glows(at, Hash(seed * 2.9f + x * 5f + y * 3f)) ? town.night : town.window, new Vector3(x, y, front), size, size, Color.white);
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
            bool close = at.z * 0.866f + at.x * 0.5f < 19f;      // the front row, which we see best
            if (near > 0 && goods != null)
            {
                // a painted band under the roof on some; strings of chillies and maize by the door; cloths over the edge
                if (Hash(seed * 8.3f) < 0.5f) { int parts = Mathf.Max(1, Mathf.RoundToInt(w / 1.7f)); for (int i = 0; i < parts; i++) Ware(k, Good.Frieze, at + q * new Vector3(((i + 0.5f) / parts - 0.5f) * w, h - 1.02f, front - 0.02f), w / parts, 0.42f, right, false, 0.9f); }
                if (close && Hash(seed * 7.9f) < 0.7f) Ware(k, Good.Strings, at + q * new Vector3(doorAt + (doorAt > 0f ? -1.15f : 1.15f), 1.05f, front - 0.1f), 0.8f, 1.1f, right, seed % 2 == 0, 0.95f);
                if (Hash(seed * 3.3f) < 0.5f) Ware(k, Good.Rug, at + q * new Vector3((Hash(seed * 4.7f) - 0.5f) * (w - 1.4f), h - 0.55f, -d * 0.5f - 0.16f), 0.85f, 1.05f, right, false, 1f, seed % 3 == 0 ? new Color(0.72f, 0.92f, 1f) : Color.white);
                if (close && detail > 0 && Hash(seed * 9.3f) < 0.36f)      // a ladder up to the roof
                {
                    float lx = doorAt > 0f ? -w * 0.5f + 0.55f : w * 0.5f - 0.55f; var tilt = q * Quaternion.Euler(13f, 0f, 0f); var foot = at + q * new Vector3(lx, 0f, front - 0.85f);
                    for (int s = -1; s <= 1; s += 2) wood.Box(foot + tilt * new Vector3(s * 0.22f, (h + 0.5f) * 0.5f, 0f), new Vector3(0.06f, h + 0.5f, 0.06f), tilt, 1f);
                    for (int j = 1; j < 9; j++) wood.Box(foot + tilt * new Vector3(0f, j * (h + 0.3f) / 9f, 0f), new Vector3(0.44f, 0.05f, 0.05f), tilt, 1f);
                }
                if (close && floors == 2 && Hash(seed * 2.7f) < 0.6f)      // a balcony
                {
                    float bx = doorAt > 0f ? -w * 0.22f : w * 0.22f, by = h * 0.55f; box(wood, new Vector3(bx, by, front - 0.45f), new Vector3(1.9f, 0.1f, 0.9f), Color.white, 1f); box(wood, new Vector3(bx, by + 0.5f, front - 0.86f), new Vector3(1.9f, 0.07f, 0.07f), Color.white, 1f);
                    for (int j = 0; j < 6; j++) box(wood, new Vector3(bx - 0.9f + j * 0.36f, by + 0.26f, front - 0.86f), new Vector3(0.05f, 0.5f, 0.05f), Color.white, 1f);
                    Ware(k, Good.Flowers, at + q * new Vector3(bx - 0.5f, by + 0.05f, front - 0.6f), 0.7f, 0.7f, right, false, 1f); Stand(at + q * new Vector3(bx + 0.35f, by + 0.05f, front - 0.4f), 1.35f, (seed * 7) % 12, seed % 2 == 0, 0.95f);
                }
                else if (close && Hash(seed * 6.1f) < 0.55f) Stand(at + q * new Vector3(doorAt, 0.14f, front - 0.16f), 1.5f, (seed * 7 + 1) % 12, seed % 2 == 0, 0.66f);      // in the doorway
                if (h < 3.9f && (close || detail > 0) && Hash(seed * 1.6f) < 0.42f) for (int j = 0; j < 1 + seed % 2; j++) Stand(at + q * new Vector3((Hash(seed * 5.1f + j) - 0.5f) * (w - 1.2f), h + 0.05f, -d * 0.5f + 0.4f), 1.45f, (seed * 3 + j * 5) % 12, j == 0, 0.95f);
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

        // ================================================================ crammed (Kyle, 31 Dec: as dense as the jungle)

        Material goods;
        enum Good { Maize, Chilli, Squash, Cacao, Flowers, Pots, Feathers, Blankets, Crates, Fruit, Rug, Strings, Reeds, Shards, Frieze, Sacks }

        /// <summary>One picture from the goods sheet on a card. low is how dark its foot is; where it hangs (rugs, strings) the top is the dark end.</summary>
        void Ware(Near k, Good g, Vector3 foot, float w, float h, Vector3 right, bool flip, float light, Color? paint = null)
        {
            if (goods == null) return;
            var b = k[goods]; int i = b.Count, c = (int)g; bool hangs = g == Good.Rug || g == Good.Strings; var tint = paint ?? Color.white;
            Foliage(b, foot, w, h, right, flip, tint, light * (hangs ? 1f : 0.62f), light * (hangs ? 0.72f : 1f));
            for (int j = 0; j < 4; j++) { var u = b.uv[i + j]; if (g == Good.Frieze) u.y = 0.04f + u.y * 0.59f; b.uv[i + j] = new Vector2((c % 4 + 0.006f + u.x * 0.988f) * 0.25f, (c / 4 + 0.004f + u.y * 0.988f) * 0.25f); }
        }

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly Color[] Sails = { new Color(0.92f, 0.62f, 0.18f), new Color(0.16f, 0.48f, 0.66f), new Color(0.82f, 0.22f, 0.15f), new Color(0.94f, 0.72f, 0.28f), new Color(0.20f, 0.58f, 0.60f), new Color(0.90f, 0.40f, 0.16f) };

        /// <summary>What fills the market: wares on the ground along the whole row and in every gap, small booths between the stalls, rugs on lines,
        /// loaded canoes and reeds, cloths slung over the street behind, things at our side of the picture. d is which picture, or a booth's depth.</summary>
        static void Crammed(System.Action<Kind, float, float, float, float, float, float> put, System.Func<float, float, float> roll, int detail)
        {
            int[] wares = { 0, 5, 1, 9, 7, 2, 4, 3, 8, 15, 6, 9, 0, 5, 7, 1 };
            // spread out in front of the stalls, low
            int n = 0; float step = detail == 0 ? 1.55f : 1.12f;
            for (float s = -21f; s <= 23.5f; s += step, n++)
            {
                if (Mathf.Abs(s - BridgeAt) < 2.5f) continue;
                int w = wares[(n * 5 + 3) % wares.Length]; float h = w == 6 || w == 4 ? roll(0.85f, 1.05f) : w == 8 ? roll(0.8f, 0.95f) : roll(0.62f, 0.82f);
                put(Kind.Goods, s + roll(-0.15f, 0.15f), 6.05f + roll(0f, 0.35f), h * 0.52f, h, 0f, w);
            }
            // piled up in the gaps between the stalls, a booth's cloth over them
            float[] gaps = { -20.6f, -16.65f, -12.75f, -8.9f, -5.2f, 6.1f, 10.3f, 14.1f, 17.9f, 21.8f };
            for (int i = 0; i < gaps.Length; i++)
            {
                put(Kind.Goods, gaps[i] - 0.35f, 7.3f, 0.62f, 1.2f, 0f, i % 3 == 0 ? 8 : i % 3 == 1 ? 7 : 5); put(Kind.Goods, gaps[i] + 0.5f, 7.0f, 0.5f, 0.95f, 0f, i % 2 == 0 ? 15 : 4);
                put(Kind.Booth, gaps[i], 7.5f, 1.25f, 2.75f + 0.45f * (i % 3), 0f, 1.5f);
                if (detail > 0 && i % 2 == 1) put(Kind.Rug, gaps[i] + 0.1f, 8.0f, 0.7f, 1.45f, 0.95f, 0f);
            }
            // the other bank: wares before the houses, and reeds and loaded boats on the water
            for (float s = -24f; s <= 27f; s += detail == 0 ? 3.1f : 2.0f) if (Mathf.Abs(s - BridgeAt) > 2.4f) put(Kind.Goods, s + roll(-0.5f, 0.5f), 13.05f, 0.5f, roll(0.75f, 1.05f), 0f, wares[(int)(s * 3f + 90f) % wares.Length]);
            put(Kind.Canoe, -12.4f, 9.8f, 2.4f, 0.75f, Level - 0.1f, 0f); put(Kind.Canoe, -1.9f, 11.5f, 2.2f, 0.7f, Level - 0.1f, 0f); put(Kind.Canoe, 12.4f, 11.3f, 2.4f, 0.75f, Level - 0.1f, 0f);
            float[] reeds = { -19f, -14.2f, -9.9f, -3.1f, 4.4f, 9.4f, 14.9f, 20f }; for (int i = 0; i < reeds.Length; i++) put(Kind.Reeds, reeds[i], i % 2 == 0 ? 12.25f : 8.75f, 0.8f, roll(1.0f, 1.45f), Level - 0.1f, 0f);
            // cloths over the street up to the temple, as on the map
            float[] deep = { 17.6f, 20.4f, 23.6f, 27f, 31f }; for (int i = 0; i < (detail == 0 ? 3 : deep.Length); i++) put(Kind.Across, BridgeAt, deep[i], 1.8f, 0.5f, 3.0f + 0.18f * i, 2.1f);
            // our side: closing the picture at both ends, and low in the near corners
            float[,] ends = { { -12.4f, 3.6f, 8f, 1.5f }, { -13.3f, 1.4f, 5f, 1.3f }, { -12.2f, -1.2f, 0f, 1.0f }, { -14.4f, 4.6f, 6f, 1.7f }, { 14.2f, 3.9f, 7f, 1.5f }, { 14.9f, 1.6f, 8f, 1.4f }, { 14.0f, -1.0f, 9f, 1.0f }, { 16.2f, 4.7f, 4f, 1.6f } };
            for (int i = 0; i < ends.GetLength(0); i++) put(Kind.Goods, ends[i, 0], ends[i, 1], ends[i, 3] * 0.52f, ends[i, 3], 0f, ends[i, 2]);
            float[,] low = { { -7.0f, -6.7f, 13f, 0.9f }, { -8.2f, -6.5f, 8f, 1.4f }, { 5.7f, -6.6f, 13f, 0.9f }, { 7.4f, -6.9f, 0f, 1.5f }, { 9.0f, -6.5f, 8f, 1.45f } };
            for (int i = 0; i < low.GetLength(0); i++) put(Kind.Goods, low[i, 0], low[i, 1], low[i, 3] * 0.52f, low[i, 3], 0f, low[i, 2]);
            // broken things where the stalls came down
            float[,] broke = { { -13.9f, 5.9f }, { -6.2f, 5.85f }, { 11.4f, 5.9f }, { 19f, 5.95f } }; for (int i = 0; i < 4; i++) put(Kind.Goods, broke[i, 0], broke[i, 1], 0.6f, 1.15f, 0f, 13f);
        }

        void Cram(Near k, Item i, Vector3 at, Vector3 right)
        {
            bool flip = i.seed % 2 == 0;
            switch (i.kind)
            {
                case Kind.Goods:
                {
                    // quieter right behind the fighters, darker close to us
                    float light = i.depth < -4f ? 0.62f : i.depth < 5.5f ? 0.72f : i.depth < 6.7f ? 0.86f : 1f; var tint = i.depth < -4f ? new Color(0.66f, 0.62f, 0.62f) : i.depth < 6.7f ? new Color(0.90f, 0.87f, 0.87f) : Color.white;
                    Ware(k, (Good)(int)i.d, at - new Vector3(0f, 0.03f, 0f), i.h * 1.04f, i.h, right, flip && (int)i.d != 14, light, tint); break;
                }
                case Kind.Rug:
                    Ware(k, Good.Rug, at, i.r * 2f, i.h, right, flip, 1f, i.seed % 3 == 0 ? new Color(1f, 0.92f, 0.62f) : Color.white);
                    StageDraw.Block(k[town.wood], i.side, i.y + i.h - 0.04f, i.depth + 0.05f, i.r * 2f + 0.3f, 0.07f, 0.07f, 1f);
                    for (int s = -1; s <= 1; s += 2) StageDraw.Block(k[town.wood], i.side + s * (i.r + 0.12f), 0f, i.depth + 0.05f, 0.08f, i.y + i.h + 0.1f, 0.08f, 1f);
                    break;
                case Kind.Reeds: Ware(k, Good.Reeds, at, i.r * 2f, i.h, right, flip, 1f); break;
                case Kind.Booth:
                {
                    // four thin poles and a cloth that hangs forward, no two alike
                    float w = i.r, near = i.depth - i.d * 0.62f, far = i.depth + i.d * 0.42f, tip = (Hash(i.seed * 1.9f) - 0.5f) * 0.5f, front = i.h - 0.55f; var tint = Sails[i.seed % Sails.Length];
                    for (int s = -1; s <= 1; s += 2) { StageDraw.Block(k[town.wood], i.side + s * w * 0.92f, 0f, near + 0.12f, 0.08f, front + s * tip * 0.5f, 0.08f, 1f); StageDraw.Block(k[town.wood], i.side + s * w * 0.92f, 0f, far, 0.08f, i.h + s * tip * 0.5f, 0.08f, 1f); }
                    Sail(k[i.seed % 4 == 0 ? awning : sack], At(i.side - w, front - tip * 0.5f, near), At(i.side - w, i.h - tip * 0.5f, far), At(i.side + w, i.h + tip * 0.5f, far), At(i.side + w, front + tip * 0.5f, near), 0.15f, 5, 3, new Vector2(1.2f, 1f), i.seed % 4 == 0 ? Color.white : tint, i.seed);
                    if (i.seed % 3 != 1) Ware(k, Good.Strings, At(i.side, front - 0.95f, near + 0.1f), w * 1.5f, 0.95f, right, flip, 0.95f);
                    break;
                }
                case Kind.Across:
                {
                    var tint = Sails[(i.seed * 5 + 1) % Sails.Length]; float w = i.r, tip = (i.seed % 3 - 1) * 0.3f;
                    Sail(k[sack], At(i.side - w, i.y + 0.25f - tip, i.depth - i.d * 0.5f), At(i.side - w, i.y + 0.45f - tip, i.depth + i.d * 0.5f), At(i.side + w, i.y + 0.45f + tip, i.depth + i.d * 0.5f), At(i.side + w, i.y + 0.25f + tip, i.depth - i.d * 0.5f), 0.34f, 6, 3, Vector2.one, tint, i.seed); break;
                }
            }
        }

        /// <summary>What a canoe carries.</summary>
        void Cargo(Near k, Item i, Vector3 at, Vector3 right)
        {
            Good[] load = { Good.Flowers, Good.Maize, Good.Pots, Good.Squash, Good.Sacks };
            for (int j = 0; j < 3; j++) { float h = 0.62f + 0.16f * Hash(i.seed * 2f + j); Ware(k, load[(i.seed + j * 2) % load.Length], at + StageDraw.Right * ((j - 1) * i.r * 0.52f) + new Vector3(0f, i.h * 0.42f, 0f), h * 1.05f, h, right, j % 2 == 0, 0.95f); }
        }

        /// <summary>A stall's table, full.</summary>
        void OnTable(Near k, Item i, Vector3 at, Quaternion q, float w, float d)
        {
            Good[] row = { Good.Maize, Good.Chilli, Good.Fruit, Good.Cacao, Good.Squash, Good.Pots, Good.Blankets, Good.Flowers }; var right = StageMesh.YawRight(at, RestCamera);
            for (int back = 1; back >= 0; back--)
                for (int j = 0; j < 4; j++)
                {
                    float h = 0.58f + 0.12f * Hash(i.seed * 3f + j + back * 9f);
                    Ware(k, row[(i.seed + j * 3 + back * 2) % row.Length], at + q * new Vector3((j - 1.5f) * w * 0.225f + back * 0.12f, 0.82f + back * 0.22f, (back - 0.6f) * d * 0.28f), h * 1.05f, h, right, (j + back) % 2 == 0, back == 1 ? 0.7f : 0.95f);
                }
        }

        // ================================================================ sky, townsfolk, and what moves

        void Sky(Transform root, Color tint)
        {
            var t = CityTex.Load(look.hour == StageHour.Night ? "sky_pano_night" : look.hour == StageHour.Dusk ? "sky_pano_dusk" : look.hour == StageHour.Dawn ? "sky_pano_dawn" : "sky_pano_day"); if (t == null) return;
            var b = new StageMesh.Builder(); StageDraw.Panel(b, 0f, -6f, 135f, 420f, 84f, new Vector2(0f, 0.02f), new Vector2(1.25f, 0.98f), Color.white);
            t.wrapMode = TextureWrapMode.Repeat; Piece("Sky", b.ToMesh("Sky"), Unlit(t, tint, 1500), root, false);
        }

        void FreshBackdrop(Near k, Transform root)
        {
            if (Gardens) { GardenBackdrop(k, root); return; }
            Sky(root, Ashes ? FogColor * 1.2f : Night ? Color.white : new Color(1f, 0.97f, 0.90f));
            // the city's other temples, far off in the haze
            SmallTemple(k, stone, town, At(-31f, 0f, 66f), 6f, 19f, 6, 2.1f); SmallTemple(k, stone, town, At(36f, 0f, 74f), -5f, 23f, 6, 2.5f); SmallTemple(k, stone, town, At(-66f, 0f, 70f), 4f, 16f, 5, 2f);
            if (Ashes || Has(StageDress.Held)) return;      // nobody stays to watch
            // people who ran over the bridge, packed on the other bank; more look out of doors and down from the roofs (FreshHouse)
            float[] on = { -19.5f, -17.2f, -13.3f, -12.4f, -11.6f, -5.6f, -4.9f, 5.4f, 6.1f, 9.2f, 13.6f, 14.5f, 18.3f, 20.6f, -2.7f, -2.0f, -1.2f, 3.3f, 4.0f, 4.7f };
            for (int i = 0; i < on.Length; i++) if (detail > 0 || i % 2 == 0) Stand(At(on[i], 0f, 12.95f + 0.28f * (i % 3)), 1.55f + 0.2f * Hash(i * 1.7f), (i * 5 + 2) % 12, i % 2 == 0, 1f);
            // and up the street, looking back
            float[,] away = { { 0.1f, 15.2f }, { 2.0f, 16.0f }, { 1.5f, 17.4f }, { 0.3f, 18.9f }, { 1.9f, 20.6f }, { 0.8f, 22.5f } };
            for (int i = 0; i < (detail == 0 ? 3 : 6); i++) Stand(At(away[i, 0], 0f, away[i, 1]), 1.6f, (i * 7 + 3) % 12, i % 2 == 1, 0.94f);
        }

        /// <summary>One of the crowd: where his feet are, how tall, which one he is, which way he looks, how much light he has.</summary>
        void Stand(Vector3 at, float h, int who, bool flip, float light) { if (Ashes || Has(StageDress.Held)) return; crowd.Add(new Person { at = at, h = who == 6 || who == 10 ? h * 0.74f : h, who = who, flip = flip, light = light }); }
        struct Person { public Vector3 at; public float h, light; public int who; public bool flip; }
        readonly List<Person> crowd = new List<Person>();

        /// <summary>Everyone in one mesh, the farthest first.</summary>
        void Crowd(Transform root)
        {
            var t = CityTex.Load("market_folk"); if (t == null || crowd.Count == 0) return;
            t.wrapMode = TextureWrapMode.Clamp; crowd.Sort((x, y) => (y.at - RestCamera).sqrMagnitude.CompareTo((x.at - RestCamera).sqrMagnitude)); var b = new StageMesh.Builder();
            foreach (var p in crowd)
            {
                int i = b.Count; float u0 = (p.who % 6) * 340f / 2048f, u1 = u0 + 340f / 2048f, v0 = p.who / 6 * 0.5f; b.Card(p.at, p.h * 340f / 512f, p.h, StageMesh.YawRight(p.at, RestCamera), new Vector2(p.flip ? u1 : u0, v0 + 0.002f), new Vector2(p.flip ? u0 : u1, v0 + 0.498f));
                for (int j = 0; j < 4; j++) { var l = PlainDay ? new Color(0.98f, 0.95f, 0.92f) : Night ? new Color(0.50f, 0.50f, 0.66f) : new Color(0.88f, 0.70f, 0.62f); b.col[i + j] = new Color(l.r * p.light, l.g * p.light, l.b * p.light, 1f); }
            }
            Piece("Folk", b.ToMesh("Folk"), Unlit(t, Color.white, 2600), root, false);
        }

        void FreshPaint(StageMesh.Builder b)
        {
            if (!Gardens)
            // trodden straw in heaps on the stones
            for (int i = 0; i < (detail == 0 ? 5 : 11); i++)
            {
                float cs = i % 2 == 0 ? Roll(-14f, -2f) : Roll(3f, 17f), cd = i % 3 == 0 ? Roll(-6f, -4.2f) : Roll(3.6f, 6f);
                for (int j = 0; j < (detail == 0 ? 14 : 26); j++)
                {
                    float a = Roll(0f, 6.28f), r = Roll(0f, 1f) * Roll(0.3f, 1.2f), len = Roll(0.10f, 0.24f), t = Roll(0f, 3.14f); var g = At(cs + Mathf.Sin(a) * r * 1.7f, 0.014f, cd + Mathf.Cos(a) * r * 0.8f);
                    var u = (StageDraw.Right * Mathf.Cos(t) + StageDraw.Away * Mathf.Sin(t)) * len; var v = (StageDraw.Right * -Mathf.Sin(t) + StageDraw.Away * Mathf.Cos(t)) * 0.018f; var c = Color.Lerp(new Color(0.86f, 0.70f, 0.36f), new Color(0.62f, 0.47f, 0.22f), Roll(0f, 1f)); b.ColoredQuad(g - u - v, g - u + v, g + u + v, g + u - v, c, c, c, c, new Vector2(0.5f, 0.5f));
                }
            }
            foreach (var f in crowd)
            {
                if (f.at.y > 0.3f) continue;
                int i = b.Count; var g = f.at + new Vector3(0f, 0.012f, 0f) + StageDraw.Right * 0.2f; Vector3 u = StageDraw.Right * 0.85f, v = StageDraw.Away * 0.26f; b.Quad(g - u - v, g - u + v, g + u + v, g + u - v, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
                for (int j = 0; j < 4; j++) b.col[i + j] = new Color(0.08f, 0.06f, 0.10f, 0.6f);
            }
            if (Gardens) { GardenLitter(b); Horizon(b); return; }
            // petals, husks and straw on the ground
            var bits = new[] { new Color(0.93f, 0.55f, 0.12f), new Color(0.90f, 0.76f, 0.42f), new Color(0.78f, 0.24f, 0.14f), new Color(0.55f, 0.58f, 0.24f), new Color(0.86f, 0.74f, 0.46f) };
            for (int i = 0; i < (detail == 0 ? 60 : 170); i++)
            {
                float near = i % 3 == 0 ? Roll(-5.5f, 6.5f) : Roll(4.6f, 7f), s = i % 2 == 0 ? Roll(-15f, -3f) : Roll(3f, 17f), w = Roll(0.10f, 0.24f);
                var c = bits[i % bits.Length]; c.a = 0.95f; StageDraw.Lie(b, s, 0.013f, near, w * (i % 4 == 1 ? 2.2f : 1f), w * 0.8f, c);
            }
            Horizon(b);
        }

        /// <summary>Haze along the horizon, so the city melts into the sky.</summary>
        void Horizon(StageMesh.Builder b)
        {
            var solid = new Vector2(0.5f, 0.5f); var h0 = FogColor; var h1 = FogColor; h1.a = 0f;
            b.ColoredQuad(At(-200f, -6f, 128f), At(-200f, 3f, 128f), At(200f, 3f, 128f), At(200f, -6f, 128f), h0, h0, h0, h0, solid);
            b.ColoredQuad(At(-200f, 3f, 128f), At(-200f, 15f, 128f), At(200f, 15f, 128f), At(200f, 3f, 128f), h0, h1, h1, h0, solid);
        }

        StageMesh.QuadBatch washB, birdB;
        const int Wash = 7, Birds = 6;

        void FreshEffects(Transform root)
        {
            if (Gardens) { GardenEffects(root); return; }
            Crowd(root); if (!Night && !Ashes) SunGlow(root, -24f, 6f, 40f, 22f, 0.40f);
            if (!Night && !Ashes) Sunbeams(root, new[,] { { -8.2f, 9.5f, 2.6f }, { 1.4f, 16f, 2.6f }, { 9.4f, 10f, 2.6f } }, 0.11f);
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
