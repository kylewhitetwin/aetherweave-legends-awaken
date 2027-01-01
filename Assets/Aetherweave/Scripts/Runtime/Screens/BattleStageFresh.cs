using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The battle places rebuilt on 31 Dec after the market, jungle, gardens and plaza: the shore and causeway, the fields, the mountains, rope
    /// bridge and high pass, the ruins, everything indoors, and the event places. One class: this file is what they share (the light of each hour,
    /// the surfaces, fires, what moves); BattleStageFresh*.cs holds the places. Used when the stage shaders run; otherwise each place's old
    /// builder stands in. Clear air unless the fight says mist, smoke or war (Kyle, 31 Dec).
    /// </summary>
    public partial class FreshStage : StagePlace
    {
        public static bool Mine(StageKind k) { return StageShaders && k != StageKind.Courtyard && k != StageKind.Jungle && k != StageKind.City && k != StageKind.Gardens && k != StageKind.Temple && k != StageKind.BlackRiver && k != StageKind.TwoTruths; }
        public static bool Mine(StageChoice c) { return Mine(c.kind) || StageShaders && (c.dress & (StageDress.School | StageDress.Quarry | StageDress.Village)) != 0; }

        StageChoice look; System.Random dice; Near k;
        float Roll(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }
        bool Has(StageDress d) { return (look.dress & d) != 0; }
        bool Night { get { return look.hour == StageHour.Night; } }
        bool Dusk { get { return look.hour == StageHour.Dusk; } }
        bool Ashen { get { return look.mood == StageMood.Smoke || look.mood == StageMood.War; } }
        bool War { get { return look.mood == StageMood.War; } }
        bool Dark { get { return Night || Dusk || Ashen; } }
        bool Few { get { return lod == 0; } }
        StageMesh.Builder S { get { return k[solid]; } }
        StageMesh.Builder G { get { return k[sprung]; } }
        static readonly Vector3 Eye = RestCamera;

        public static FreshStage Build(Transform root, int quality, StageChoice look)
        {
            var s = new FreshStage { look = look, dice = new System.Random(41 + (int)look.kind * 7), k = new Near(), lod = Settings.BatterySaver ? 0 : Mathf.Clamp(quality, 0, 2) };
            s.nobody = s.Has(StageDress.Empty); s.andes = s.look.kind == StageKind.RopeBridge || (s.look.kind == StageKind.Mountains && !s.Dusk && !s.Has(StageDress.Aqueduct));
            if (s.Has(StageDress.School)) s.School(root, quality); else if (s.Has(StageDress.Quarry)) s.QuarryGate(root, quality); else if (s.Has(StageDress.Village)) s.BurningVillage(root, quality);
            else if (s.Bare && look.kind != StageKind.Tomb) s.BareRoom(root, quality);
            else switch (look.kind)
            {
                case StageKind.Shore: s.Shore(root, quality); if (s.Has(StageDress.Burned)) s.BurnedOut(root); break;
                case StageKind.Causeway: s.CausewayPlace(root, quality); break;
                case StageKind.Fields: s.Fields(root, quality); break;
                case StageKind.Mountains: s.MountainRoad(root, quality); break;
                case StageKind.RopeBridge: s.RopeBridge(root, quality); break;
                case StageKind.HighPass: s.HighPass(root, quality); break;
                case StageKind.Ruins: s.Ruins(root, quality); break;
                case StageKind.Halls: s.Halls(root, quality); break;
                case StageKind.Storeroom: s.Storeroom(root, quality); break;
                case StageKind.Throne: s.Throne(root, quality); break;
                case StageKind.Tomb: s.Tomb(root, quality); break;
                case StageKind.Roots: s.Roots(root, quality); break;
                default: s.Sunwheel(root, quality); break;
            }
            s.AddSavedProps(s.k, root, look.kind, quality);
            s.k.Emit(s, look.kind.ToString(), root);
            s.Life(root, quality);
            return s;
        }

        // ================================================================ the light of each hour

        /// <summary>Open air: sun, shade, haze and grade for this fight's hour and mood. fires: whose light falls on things once it's dark or burning.</summary>
        void OpenAir(Transform root, int quality, float tilt, float turn, Color dayFog, params Vector3[] fires)
        {
            Color sun; float power, fire = 0f;
            Grade = new RenderKit.Grade { exposure = 0.24f, contrast = 13f, saturation = 8f, temperature = 1f, tint = 0f, bloom = 0.75f, bloomThreshold = 0.95f, vignette = 0.23f, filter = new Color(1f, 0.99f, 0.96f), splitShadows = new Color(0.43f, 0.47f, 0.58f), splitHighlights = new Color(0.62f, 0.56f, 0.45f), splitBalance = -10f };
            sun = new Color(1f, 0.89f, 0.70f); power = 1.58f; AmbientSky = new Color(0.43f, 0.53f, 0.71f); AmbientEquator = new Color(0.47f, 0.50f, 0.57f); AmbientGround = new Color(0.45f, 0.38f, 0.30f); FogColor = dayFog; mistTint = Color.Lerp(dayFog, Color.white, 0.25f); moteTint = new Color(1f, 0.93f, 0.72f); FogStart = 38f; FogEnd = 170f;
            airMist = new Vector4(0.5f, 0.15f, 30f, 0.15f); distance = 0.45f; BlurFrom = 31f; BlurTo = 105f;
            if (look.hour == StageHour.Dawn) { sun = new Color(1f, 0.79f, 0.60f); power = 1.45f; tilt *= 0.62f; AmbientSky = new Color(0.49f, 0.53f, 0.73f); AmbientEquator = new Color(0.54f, 0.49f, 0.55f); AmbientGround = new Color(0.40f, 0.33f, 0.31f); FogColor = new Color(0.92f, 0.79f, 0.74f); mistTint = new Color(0.97f, 0.86f, 0.80f); Grade.exposure = 0.28f; airMist = new Vector4(0.9f, 0.26f, 27f, 0.18f); }
            else if (Dusk) { sun = new Color(1f, 0.63f, 0.37f); power = 1.55f; tilt *= 0.55f; AmbientSky = new Color(0.44f, 0.42f, 0.66f); AmbientEquator = new Color(0.50f, 0.42f, 0.52f); AmbientGround = new Color(0.37f, 0.28f, 0.29f); FogColor = new Color(0.88f, 0.61f, 0.50f); mistTint = new Color(0.97f, 0.73f, 0.58f); moteTint = new Color(1f, 0.76f, 0.44f); Grade.exposure = 0.34f; Grade.temperature = 5f; Grade.bloom = 0.85f; fire = 1.3f; }
            else if (Night) { sun = new Color(0.56f, 0.70f, 1f); power = 0.78f; AmbientSky = new Color(0.22f, 0.30f, 0.54f); AmbientEquator = new Color(0.21f, 0.26f, 0.44f); AmbientGround = new Color(0.15f, 0.16f, 0.25f); FogColor = new Color(0.13f, 0.20f, 0.36f); mistTint = new Color(0.21f, 0.30f, 0.48f); moteTint = new Color(0.78f, 0.95f, 0.55f); Grade.exposure = 0.46f; Grade.temperature = -3f; Grade.bloom = 0.95f; fire = 2.1f; }
            if (look.mood == StageMood.Mist) { FogColor = Color.Lerp(FogColor, new Color(0.82f, 0.87f, 0.90f), Night ? 0.25f : 0.5f); mistTint = Color.Lerp(mistTint, new Color(0.90f, 0.93f, 0.95f), Night ? 0.3f : 0.6f); airMist = new Vector4(1.7f, 0.62f, 23f, 0.13f); FogStart = 26f; FogEnd = 84f; power *= 0.82f; Grade.saturation = 2f; }
            else if (look.mood == StageMood.Storm) { power *= 0.55f; FogColor = Color.Lerp(FogColor, new Color(0.34f, 0.40f, 0.46f), Night ? 0.3f : 0.75f); mistTint = FogColor; FogStart = 26f; FogEnd = 90f; Grade.saturation = -2f; }
            else if (Ashen) { FogColor = Color.Lerp(FogColor, War ? new Color(0.64f, 0.33f, 0.22f) : new Color(0.44f, 0.39f, 0.37f), Night ? 0.38f : 0.68f); mistTint = FogColor; airMist = new Vector4(1.5f, 0.55f, 26f, 0.10f); FogStart = 26f; FogEnd = 92f; power *= Night ? 0.95f : 0.72f; Grade.saturation = War ? 3f : 0f; if (!Night) Grade.exposure -= 0.14f; fire = Mathf.Max(fire, War ? 1.5f : 0.8f); moteTint = War ? new Color(1f, 0.52f, 0.24f) : new Color(0.62f, 0.58f, 0.55f); moteFall = true; }
            if (look.tint.a > 0.01f || look.tint.r + look.tint.g + look.tint.b > 0.01f) { var t = look.tint; sun = Color.Lerp(sun, t, 0.22f); AmbientSky = Color.Lerp(AmbientSky, t, 0.20f); FogColor = Color.Lerp(FogColor, t, 0.24f); mistTint = Color.Lerp(mistTint, t, 0.28f); }
            ClearColor = FogColor; if (fires.Length > 0 && fire > 0f) Hearths(fire, fires);
            MakeSun(root, quality, sun, power, tilt, turn, 0.82f); TakeSavedLight(look);
            FightersTake(Night ? new Color(0.88f, 0.91f, 1f) : Dusk ? new Color(1f, 0.90f, 0.81f) : look.hour == StageHour.Dawn ? new Color(1f, 0.94f, 0.90f) : Ashen ? new Color(0.99f, 0.93f, 0.87f) : new Color(1f, 0.97f, 0.91f), 0.55f, 0.41f, Night ? 0.46f : 0.56f); if (Night && fire > 0f && fires.Length > 0) FighterRim = new Color(1f, 0.66f, 0.34f, 0.5f);
            StartKit(k, lod, Night ? 0.24f : 0.38f);
        }

        /// <summary>Indoors: a soft key from the upper left, little else, and the fires doing the rest.</summary>
        void Indoors(Transform root, int quality, Color key, float power, Color air, Color shade, float fire, params Vector3[] fires)
        {
            Grade = new RenderKit.Grade { exposure = 0.42f, contrast = 13f, saturation = 7f, temperature = 3f, tint = 0f, bloom = 0.95f, bloomThreshold = 0.95f, vignette = 0.28f, filter = new Color(1f, 0.99f, 0.97f), splitShadows = new Color(0.44f, 0.46f, 0.58f), splitHighlights = new Color(0.62f, 0.56f, 0.45f), splitBalance = -10f };
            AmbientSky = shade * 1.15f; AmbientEquator = shade; AmbientGround = shade * 0.72f; FogColor = air; mistTint = Color.Lerp(air, Color.white, 0.10f); FogStart = 26f; FogEnd = 74f; ClearColor = air; airMist = new Vector4(0.6f, 0.16f, 26f, 0.10f); distance = 0.25f; BlurFrom = 31f; BlurTo = 90f; moteTint = new Color(1f, 0.80f, 0.48f);
            Hearths(fire, fires); MakeSun(root, quality, key, power, 48f, 64f, 0.72f); TakeSavedLight(look); FightersTake(Color.Lerp(Color.white, key, 0.25f), 0.5f, 0.42f, 0.46f); FighterRim = new Color(1f, 0.68f, 0.36f, 0.5f); StartKit(k, lod, 0f);
        }

        // ================================================================ ground and water

        /// <summary>Ground that rises and falls: height(side, depth), painted at each corner.</summary>
        static void Terrain(StageMesh.Builder b, float s0, float s1, float d0, float d1, float step, float tile, System.Func<float, float, float> height, System.Func<float, float, Color> paint)
        {
            int at = b.Count; PaintedFloor(b, s0, s1, d0, d1, step, tile, paint); int nx = Mathf.Max(1, Mathf.CeilToInt((s1 - s0) / step)), nz = Mathf.Max(1, Mathf.CeilToInt((d1 - d0) / step));
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { float s = s0 + (s1 - s0) * i / nx, d = d0 + (d1 - d0) * j / nz, h = height(s, d); int q = at + j * (nx + 1) + i; b.v[q] = At(s, h, d); var n = Vector3.up - StageDraw.Right * ((height(s + 0.3f, d) - h) / 0.3f) - StageDraw.Away * ((height(s, d + 0.3f) - h) / 0.3f); b.n[q] = n.normalized; }
        }
        static float Wob(float s, float d, float f, float o) { return Mathf.PerlinNoise(s * f + o, d * f + o * 1.7f) - 0.5f; }

        /// <summary>The light every floor shares: what stands on it, darker close to us and at the sides.</summary>
        float FloorLight(float s, float d, float sides = 0.60f) { float l = LightAt(s, d) * Mathf.Lerp(0.50f, 1f, Mathf.SmoothStep(0f, 1f, (d + 9.5f) / 6.8f)) * Mathf.Lerp(1f, sides, Mathf.SmoothStep(0f, 1f, (Mathf.Abs(s - 1f) - 7.5f) / 10f)) * (1f + 0.24f * Wob(s, d, 0.27f, 5f)); if (Ashen) l *= 0.92f - (War ? 0.46f : 0.24f) * Mathf.Clamp01((Wob(s, d, 0.35f, 31f) + 0.02f) * 3f); return l; }
        static float Ramp(float x, float a, float b) { return Mathf.SmoothStep(0f, 1f, (x - a) / (b - a)); }

        Material Lake(Color deep, Color bank) { return WaterMat(Night ? deep * 0.34f : Dusk ? Color.Lerp(deep, new Color(0.22f, 0.18f, 0.28f), 0.6f) : deep, Night ? new Color(0.11f, 0.19f, 0.38f) : Dusk || Ashen ? Color.Lerp(FogColor, new Color(0.60f, 0.48f, 0.62f), 0.35f) : look.hour == StageHour.Dawn ? new Color(0.72f, 0.68f, 0.78f) : look.mood == StageMood.Mist ? new Color(0.62f, 0.74f, 0.80f) : new Color(0.44f, 0.68f, 0.86f), Night ? bank * 0.4f : bank, overhead); }

        /// <summary>Floating leaves and flowers.</summary>
        void Lilies(float s, float y, float d, float r, int pads, int seed) { for (int i = 0; i < pads; i++) { float a = i * 2.39996f + seed, q = r * Mathf.Sqrt((i + 0.3f) / pads), size = 0.26f + 0.16f * Hash(i + seed); var p = At(s + Mathf.Sin(a) * q, y + 0.02f, d + Mathf.Cos(a) * q * 0.6f); for (int j = 0; j < 4; j++) { float t = j * 1.35f + i; Blade(G, p, new Vector3(Mathf.Sin(t), 0.02f, Mathf.Cos(t)), Vector3.zero, size, size * 0.55f, LeafShape, 2, Vector3.up, 0.03f, u => Lit01(Color.Lerp(new Color(0.16f, 0.36f, 0.18f), new Color(0.34f, 0.56f, 0.24f), u), 0.9f), true); } if (i % 4 == 1) Bloom(G, p + Vector3.up * 0.07f, Vector3.up - StageDraw.Away * 0.5f, 0.24f, i % 8 == 1 ? new Color(0.99f, 0.74f, 0.84f) : new Color(1f, 0.97f, 0.92f), new Color(1f, 0.80f, 0.28f), 6, Few ? 1 : 2); } }

        /// <summary>A wading bird, white, on thin legs.</summary>
        void Heron(Vector3 foot, float h, float way) { var w = new Color(0.98f, 0.97f, 0.95f); var s = S; var r = StageDraw.Right * way; Beam(s, foot, foot + Vector3.up * (h * 0.45f), 0.015f, 0.015f, 4, Shaded(Timber, 0.8f, 0.8f), Shaded(Timber, 0.8f, 0.8f)); Beam(s, foot + r * 0.07f, foot + r * 0.07f + Vector3.up * (h * 0.45f), 0.015f, 0.015f, 4, Shaded(Timber, 0.8f, 0.8f), Shaded(Timber, 0.8f, 0.8f)); int i = s.Count; s.Frustum(foot + Vector3.up * (h * 0.44f) - r * (h * 0.22f), h * 0.05f, h * 0.13f, h * 0.20f, 8, 1f, false, Quaternion.FromToRotation(Vector3.up, (r + Vector3.up * 0.25f).normalized)); s.Frustum(foot + Vector3.up * (h * 0.49f) - r * (h * 0.03f), h * 0.13f, h * 0.05f, h * 0.24f, 8, 1f, true, Quaternion.FromToRotation(Vector3.up, (r + Vector3.up * 0.7f).normalized)); Tone(s, i, Shaded(w, 0.7f, 0.6f), w, foot.y + h * 0.38f, foot.y + h * 0.62f); var n = foot + Vector3.up * (h * 0.62f) + r * (h * 0.13f); var m = n + Vector3.up * (h * 0.18f) - r * (h * 0.06f); var t = m + Vector3.up * (h * 0.18f) + r * (h * 0.06f); Beam(s, n, m, h * 0.045f, h * 0.032f, 6, w, w); Beam(s, m, t, h * 0.032f, h * 0.028f, 6, w, w); Ball(s, t, h * 0.05f, 7, w); Beam(s, t, t + r * (h * 0.20f) - Vector3.up * (h * 0.02f), h * 0.018f, 0.004f, 5, new Color(0.95f, 0.66f, 0.22f, 1f), new Color(0.95f, 0.66f, 0.22f, 1f)); }

        // ================================================================ what moves, and the sky

        Material bedMat, goldMat, bowlStone; int fireCount;
        /// <summary>A standing fire bowl.</summary>
        void Bowl(Transform root, float s, float y, float d, float scale) { if (bedMat == null) { bedMat = Lit(null, new Color(1f, 0.55f, 0.18f), 0f, 0f); RenderKit.Emit(bedMat, new Color(3.2f, 1.45f, 0.35f)); k.flat.Add(bedMat); goldMat = goldMat ?? Aged("gold_leaf", new Color(1.2f, 1.1f, 0.9f), 0.5f, 0.1f, 0f); if (bowlStone == null) bowlStone = Aged("stone_block_wall", new Color(0.86f, 0.90f, 0.92f)); } Brazier(k, root, At(s, y, d), scale, bowlStone, goldMat, bedMat, 1f, false, fireCount++ * 1.7f, 1.5f); }

        StageMesh.QuadBatch flagB, smokeB; float[,] flags; Flutter wings; Drift[] smoke; readonly List<Transform> afloat = new List<Transform>(); System.Action<float, Vector3> also;
        /// <summary>Cloths hanging from a sheet of banners: side, top, depth, height, which picture (0 sun, 1 bird).</summary>
        void Cloths(Transform root, float[,] at)
        {
            var t = CityTex.Load("court_carvings"); if (t == null) return; flags = at; int n = at.GetLength(0); flagB = Batch("Flags", n, Unlit(t, Color.white, 2700), root); var uv = new Vector2[n * 4];
            for (int i = 0; i < n; i++) { float u0 = (at[i, 4] < 0.5f ? 2 : 3) * 0.25f + 0.032f, u1 = u0 + 0.186f; uv[i * 4] = new Vector2(u0, 0.497f); uv[i * 4 + 1] = new Vector2(u0, 0.262f); uv[i * 4 + 2] = new Vector2(u1, 0.262f); uv[i * 4 + 3] = new Vector2(u1, 0.497f); } flagB.Mesh.uv = uv;
        }
        void SkyPanel(Transform root, Color tint, float foot = -6f, float high = 84f)
        {
            var t = CityTex.Load(Night ? "sky_pano_night" : Dusk ? "sky_pano_dusk" : look.hour == StageHour.Dawn ? "sky_pano_dawn" : "sky_pano_day"); if (t == null) return; t.wrapMode = TextureWrapMode.Repeat; var b = new StageMesh.Builder(); StageDraw.Panel(b, 0f, foot, 190f, 560f, high, new Vector2(0f, 0.02f), new Vector2(1.25f, 0.98f), Color.white); Piece("Sky", b.ToMesh("Sky"), Unlit(t, Ashen ? Color.Lerp(tint, FogColor, 0.75f) : tint, 1500), root, false);
            b = new StageMesh.Builder(); var solid2 = new Vector2(0.5f, 0.5f); var h0 = FogColor; var h1 = FogColor; h1.a = 0f; b.ColoredQuad(At(-280f, foot, 186f), At(-280f, 3f, 186f), At(280f, 3f, 186f), At(280f, foot, 186f), h0, h0, h0, h0, solid2); b.ColoredQuad(At(-280f, 3f, 186f), At(-280f, 18f, 186f), At(280f, 18f, 186f), At(280f, 3f, 186f), h0, h1, h1, h0, solid2); Piece("Horizon", b.ToMesh("Horizon"), Unlit(SoftDotTexture(), Color.white, 1501), root, false);
        }
        void Smoke(Transform root, int count, float s0, float s1, float d0, float d1, float y) { smoke = new Drift[Few ? count / 2 : count]; for (int i = 0; i < smoke.Length; i++) smoke[i] = new Drift { p = new Vector3(Roll(s0, s1), y, Roll(d0, d1)), speed = Roll(0.05f, 0.09f), phase = Roll(0f, 1f), size = Roll(4.5f, 9f) }; smokeB = Batch("SmokeColumns", smoke.Length, Unlit(SoftDotTexture(), Color.white, 2988), root); }

        void Life(Transform root, int quality) { FireEffects(root, quality); MakeMotes(root, Few ? 22 : 46, SoftDotTexture()); Tick(0f, 0f, null); }

        public override void Tick(float time, float dt, Camera cam)
        {
            var eye = cam != null ? cam.transform.position : Eye; TickShared(time, dt, eye); TickMist(time, eye, look.mood == StageMood.Mist ? 0.7f : 0.4f); if (wings != null) Fly(wings, time); if (also != null) also(time, eye);
            for (int i = 0; i < afloat.Count; i++) if (afloat[i] != null) { afloat[i].localPosition = new Vector3(0f, 0.035f * Mathf.Sin(time * 1.1f + i * 1.9f), 0f); }
            if (flagB != null)
            {
                float down = Mathf.Max(0f, -(Sun.transform.rotation * Vector3.forward).y); var c = new Color(Mathf.Min(1f, AmbientEquator.r + Sun.color.r * Sun.intensity * 0.42f), Mathf.Min(1f, AmbientEquator.g + Sun.color.g * Sun.intensity * 0.42f), Mathf.Min(1f, AmbientEquator.b + Sun.color.b * Sun.intensity * 0.42f), 1f); if (hearths != null) c = Color.Lerp(c, new Color(1f, 0.72f, 0.44f), 0.36f);
                for (int i = 0; i < flags.GetLength(0); i++) { float h = flags[i, 3], sway = (Sheltered(look.kind) ? 0.035f : 0.13f) * Mathf.Sin(time * 1.1f + i * 1.3f) + 0.03f * Mathf.Sin(time * 2.9f + i * 2.2f); flagB.SetLean(i, At(flags[i, 0], flags[i, 1], flags[i, 2]), h * 0.66f, -h, StageDraw.Right, StageDraw.Right * sway + StageDraw.Away * (-0.06f - 0.4f * Mathf.Abs(sway)), c); } flagB.Apply();
            }
            if (smokeB != null)
            {
                for (int i = 0; i < smoke.Length; i++) { var f = smoke[i]; float life = Mathf.Repeat(time * f.speed + f.phase, 1f), size = f.size * (0.5f + 1.1f * life); var at = At(f.p.x + life * 6f, f.p.y + life * 11f - 1f, f.p.z); var c = Color.Lerp(War ? new Color(0.50f, 0.26f, 0.16f) : new Color(0.38f, 0.34f, 0.32f), new Color(0.28f, 0.25f, 0.25f), life); if (Night) c = c * 0.6f; c.a = 0.40f * Mathf.Sin(life * Mathf.PI); smokeB.Set(i, at, size, size, StageMesh.YawRight(at, eye), c); } smokeB.Apply();
            }
        }
        protected override void Disposed() { flagB = smokeB = null; wings = null; afloat.Clear(); also = null; }
    }
}
