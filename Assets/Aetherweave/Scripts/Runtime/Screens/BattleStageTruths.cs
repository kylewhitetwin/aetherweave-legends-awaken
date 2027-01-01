using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Kemmet's Hall of Two Truths (the Night of the Weighing, 27 Dec), in two looks. Plain: a floor of polished black stone between
    /// rows of enormous black columns banded with gold, going up into violet mist, clay lamps in two lines, and in the middle a
    /// golden balance taller than a house: a white feather in one pan, nothing in the other. StageDress.Below: the low dark space
    /// under its floor, where hundreds of small hearts lie heaped against the wall like fruit and light the room.
    /// The floor's shine is real geometry: everything standing is also there upside down in the same meshes (Near.Reflect), and the
    /// floor over it is black but lets a little through. Indoors, so the hour changes nothing and no weather gets in.
    /// The balance's pans hang low enough to be seen under the turn order and the boss bar.
    /// Layout decides where everything stands (tests check it), then Build puts it up, like the other places.
    /// </summary>
    public partial class TruthsStage : StagePlace
    {
        enum Kind { Column, Lamp, Scale, Pan, Pier, Rubble, Heap, Stray }

        /// <summary>One thing in the layout: r is its half width, h its height, y where it starts.</summary>
        struct Item { public Kind kind; public float side, depth, r, h, y; public int seed; }

        StageChoice look;
        bool Under { get { return (look.dress & StageDress.Below) != 0; } }
        int detail;            // 0 low or Battery Saver, 1 medium, 2 high
        System.Random dice;
        float Roll(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }

        const float ScaleDepth = 11.5f, Arm = 4.7f, BeamHigh = 5.05f, PanHigh = 1.05f;       // the balance: where it stands, half its beam, how high
        const float Back = 10.4f, Slab = 4.15f;                                            // below: the wall, the ceiling's lower edge

        public static TruthsStage Build(Transform root, int quality, StageChoice look)
        {
            var s = new TruthsStage { look = look, detail = Settings.BatterySaver ? 0 : Mathf.Clamp(quality, 0, 2) };
            s.dice = new System.Random(442);
            s.Air(root, quality);
            s.TakeSavedLight(look);
            var k = new Near(); if (StageShaders) s.Renew(k, quality);
            s.Surfaces(k);
            if (s.Under) s.Cellar(k);
            s.Scenery(k, root); if (s.refit) { s.Dress(k); s.Peopled(k, root); }
            s.AddSavedProps(k, root, look.kind, quality);
            if (!s.Under) k.Reflect(0f);
            k.Emit(s, "TruthsNear", root);
            if (s.Under) s.Hearts(root); else s.Hall(root);
            if (quality >= 2) s.Lights(root);
            s.Effects(root);
            return s;
        }

        // ================================================================ light

        void Air(Transform root, int quality)
        {
            Grade = new RenderKit.Grade
            {
                exposure = 0.06f, contrast = 9f, saturation = 6f, temperature = Under ? 9f : 0f, tint = 2f,
                bloom = 1.0f, bloomThreshold = 0.9f, vignette = Under ? 0.38f : 0.32f,
                filter = new Color(1f, 0.98f, 0.98f),
                splitShadows = new Color(0.47f, 0.42f, 0.60f), splitHighlights = new Color(0.62f, 0.55f, 0.42f), splitBalance = -10f
            };
            Color sun; float power, tilt, turn;
            if (Under)
            {
                // everything is lit by the hearts against the wall: from behind, low and warm
                sun = new Color(1f, 0.58f, 0.32f); power = 0.60f; tilt = 34f; turn = 204f;
                AmbientSky = new Color(0.42f, 0.31f, 0.35f); AmbientEquator = new Color(0.50f, 0.32f, 0.27f); AmbientGround = new Color(0.34f, 0.20f, 0.16f);
                FogColor = new Color(0.09f, 0.045f, 0.05f); FogStart = 32f; FogEnd = 80f; moteTint = new Color(1f, 0.70f, 0.42f);
            }
            else
            {
                sun = new Color(1f, 0.84f, 0.62f); power = 0.80f; tilt = 38f; turn = 44f;
                AmbientSky = new Color(0.44f, 0.38f, 0.62f); AmbientEquator = new Color(0.44f, 0.35f, 0.48f); AmbientGround = new Color(0.36f, 0.26f, 0.30f);
                FogColor = new Color(0.20f, 0.13f, 0.32f); FogStart = 24f; FogEnd = 66f; moteTint = new Color(1f, 0.84f, 0.52f);
            }
            if (look.mood == StageMood.Mist) { FogStart *= 0.8f; FogEnd *= 0.75f; }
            else if (look.mood == StageMood.Smoke || look.mood == StageMood.War) { FogColor = Color.Lerp(FogColor, new Color(0.30f, 0.19f, 0.15f), 0.45f); FogStart *= 0.85f; FogEnd *= 0.8f; moteFall = true; }
            ClearColor = Under ? new Color(0.03f, 0.018f, 0.022f) : FogColor;
            MakeSun(root, quality, sun, power, tilt, turn, 0.4f);
        }

        Material black, gold, clay, rough;

        void Surfaces(Near k)
        {
            black = Plainly(ProtoTextures.Rock(), refit ? new Color(0.19f, 0.16f, 0.29f) : new Color(0.15f, 0.135f, 0.20f), 0.55f);
            gold = Mat("gold_leaf", new Color(0.95f, 0.72f, 0.30f), new Color(1f, 0.95f, 0.88f), 0.5f, 0.35f, 0.4f); RenderKit.Emit(gold, new Color(0.20f, 0.12f, 0.03f));
            clay = Plainly(ProtoTextures.Dirt(), new Color(0.78f, 0.45f, 0.29f), 0.16f);
            rough = refit ? Aged("stone_paving", new Color(0.74f, 0.60f, 0.64f), 1f, 1.2f, 0.25f) : Plainly(ProtoTextures.Rock(), new Color(0.30f, 0.25f, 0.27f), 0.08f);
            k.flat.Add(black); k.flat.Add(gold); k.flat.Add(clay); k.flat.Add(rough);       // nothing here has one sharp shadow: a hundred small lights
        }

        // ================================================================ where everything stands

        /// <summary>The props of one of the two looks, for the tests: everything that stands up from the floor.</summary>
        public static List<Prop> Props(bool below, int detail)
        {
            var l = new List<Prop>();
            foreach (var i in Layout(below, detail)) l.Add(new Prop { what = i.kind.ToString(), side = i.side, depth = i.depth, half = i.r, height = i.y + i.h });
            return l;
        }

        /// <summary>The two pans as they hang, for the test that no part of the battle screen covers them: middle side, foot, depth, half width, height with what lies in it.</summary>
        public static List<float[]> Pans { get { return new List<float[]> { new[] { -Arm, PanHigh, ScaleDepth, 1.05f, 1.25f }, new[] { Arm, PanHigh, ScaleDepth, 1.05f, 0.3f } }; } }

        static List<Item> Layout(bool below, int detail)
        {
            var l = new List<Item>();
            System.Action<Kind, float, float, float, float, float> put = (what, side, depth, r, h, y) => l.Add(new Item { kind = what, side = side, depth = depth, r = r, h = h, y = y, seed = l.Count });
            if (below)
            {
                // short thick piers hold the slab; hearts between them, heaped highest in the middle
                float[] piers = { -20f, -12.6f, 14.4f, 22f }; foreach (var p in piers) put(Kind.Pier, p, 7.6f, 0.95f, Slab, 0f);
                for (int i = 0; i < 11; i++) put(Kind.Heap, -20f + i * 4.2f, 8.4f, 2.1f, 2.4f, 0f);
                for (int i = 0; i < 9; i++) put(Kind.Rubble, -17f + i * 4.6f + 1.4f * Hash(i * 1.7f), Back - 0.2f, 1.3f + 0.5f * Hash(i * 2.9f), 3.0f + 1.2f * Hash(i * 3.7f), 0f);
                float[,] stray = { { -10.9f, 3.6f }, { -11.8f, 1.2f }, { -11.2f, -1.6f }, { 12.9f, 3.2f }, { 13.6f, 0.4f }, { 12.9f, -2.4f }, { -9.2f, -5.4f }, { 8.9f, -5.6f } };
                for (int i = 0; i < stray.GetLength(0); i++) put(Kind.Stray, stray[i, 0], stray[i, 1], 0.24f, 0.48f, 0f);
                return l;
            }
            put(Kind.Scale, 0f, ScaleDepth, 1.2f, 6.2f, 0f); put(Kind.Pan, -Arm, ScaleDepth, 1.05f, 4f, PanHigh); put(Kind.Pan, Arm, ScaleDepth, 1.05f, 4f, PanHigh);
            // an aisle of columns on each side of it, and a second row further out
            int deep = detail == 0 ? 4 : 6;
            for (int i = 0; i < deep; i++)
                for (int s = -1; s <= 1; s += 2) { put(Kind.Column, s * 10.2f, 8.4f + i * 6.6f, 1.2f, 15f, 0f); put(Kind.Column, s * 18.4f, 8.4f + i * 6.6f, 1.2f, 15f, 0f); }
            // the lamps, on the floor in two lines
            int lamps = detail == 0 ? 5 : 8;
            for (int i = 0; i < lamps; i++) for (int s = -1; s <= 1; s += 2) put(Kind.Lamp, s * 7.7f, 6.5f + i * 3.3f, 0.24f, 0.28f, 0f);
            return l;
        }

        // ================================================================ putting it up

        readonly List<Vector2> flames = new List<Vector2>();

        void Scenery(Near k, Transform root)
        {
            foreach (var i in Layout(Under, detail))
            {
                var at = At(i.side, i.y, i.depth);
                switch (i.kind)
                {
                    case Kind.Column: Column(k, at, i); break;
                    case Kind.Lamp:
                        k[clay].Frustum(at, i.r * 0.6f, i.r, i.h * 0.6f, 10, 1f, true, Quaternion.identity); k[clay].Frustum(at + new Vector3(0f, i.h * 0.6f, 0f), i.r, i.r * 0.8f, i.h * 0.12f, 10, 1f, false, Quaternion.identity);
                        Blaze(at + new Vector3(0f, i.h * 0.4f, 0f), 0.42f, i.seed * 2.3f); flames.Add(new Vector2(i.side, i.depth));
                        break;
                    case Kind.Scale: Balance(k, i); break;
                    case Kind.Pan: Pan(k, i); break;
                    case Kind.Pier:
                        for (int j = 0; j < 3; j++) k[rough].Box(at + new Vector3(0f, (j + 0.5f) * i.h / 3f, 0f), new Vector3(i.r * (2f - 0.12f * (j % 2)), i.h / 3f - 0.03f, i.r * 1.9f), Quaternion.Euler(0f, 30f + (Hash(i.seed * 3f + j) - 0.5f) * 5f, 0f), 2.2f);
                        break;
                    case Kind.Rubble: Stone(k[rough], at, i.r, i.h, i.seed); break;
                }
            }
        }

        // ================================================================ rebuilt, 31 Dec

        void Renew(Near k, int quality)
        {
            hearthTint = Under ? new Color(1f, 0.42f, 0.20f) : new Color(1f, 0.56f, 0.26f); var at = new List<Vector4>(); if (Under) for (int i = 0; i < 6; i++) { var p = At(-13f + i * 5.6f, 1.6f, 7.2f); at.Add(new Vector4(p.x, p.y, p.z, 2.0f)); } else { foreach (var q in new[] { new Vector3(-7.7f, 1.0f, 7.2f), new Vector3(7.7f, 1.0f, 7.2f), new Vector3(0f, 3.4f, 9.6f), new Vector3(-7.7f, 1.0f, 13f), new Vector3(7.7f, 1.0f, 13f) }) { var p = At(q.x, q.y, q.z); at.Add(new Vector4(p.x, p.y, p.z, q.y > 2f ? 2.0f : 1.5f)); } } hearths = at.ToArray();
            Sun.intensity *= 1.35f; Grade.exposure += Under ? 0.30f : 0.26f; Grade.contrast = 12f; airMist = new Vector4(-3f, 0.2f, 30f, 0.1f); mistTint = FogColor; distance = 0.15f; BlurFrom = 90f; BlurTo = 300f; refitLift = 1.35f; Refit(k, quality, 0f, new Color(1f, 0.70f, 0.40f, 0.55f), Under ? new Color(1f, 0.92f, 0.86f) : new Color(0.97f, 0.93f, 1f), 0.45f);
        }

        /// <summary>Jackal-headed keepers between the columns, offering stands, lotus jars, rows of lamps; under the floor, broken stone and roots round the hearts.</summary>
        void Dress(Near k)
        {
            var s = k[solid]; var g = k[sprung]; var gold2 = new Color(1f, 0.76f, 0.34f);
            if (Under)
            {
                for (int i = 0; i < 9; i++) { float x = new[] { -14.6f, -12.9f, 14.9f, 16.8f, -16.4f, 13.4f, -13.4f, 15.2f, -11.6f }[i], d = new[] { 4.6f, 2.0f, 4.4f, 1.6f, 0.2f, -1.4f, -2.8f, -3.0f, 5.2f }[i]; Rubble(s, At(x, 0f, d), 0.7f + 0.6f * Hash(i * 3f), detail == 0 ? 5 : 9, i, new Color(0.44f, 0.36f, 0.40f)); } for (int i = 0; i < 12; i++) { float x = -15f + i * 2.8f; Rope(s, At(x, Slab + 0.4f, 6.7f), At(x + 0.3f, Slab - 0.7f - 0.9f * Hash(i), 6.5f), -0.05f, 0.045f, 3, new Color(0.34f, 0.24f, 0.24f, 0.8f)); }
                float[,] low = { { -9.2f, -6.3f }, { -7.6f, -6.9f }, { 7.2f, -6.9f }, { 9.0f, -6.3f } }; for (int i = 0; i < 4; i++) Rubble(s, At(low[i, 0], 0f, low[i, 1]), FrontHeight(low[i, 1]) * 0.55f, 6, i, new Color(0.24f, 0.18f, 0.20f)); return;
            }
            foreach (float e in new[] { -1f, 1f })
            {
                Keeper(k, At(e * 14.2f, 0f, 9.4f), 4.6f, -e); Keeper(k, At(e * 4.6f - 0f, 0f, 21f), 4.6f, -e); Keeper(k, At(e * 14.2f, 0f, 16f), 4.6f, -e);
                // offering stands: a gold bowl on a lotus stem, flowers in it
                foreach (float d in new[] { 6.6f, 10.4f }) { var f = At(e * 6.0f, 0f, d + 1.2f); Turned(k[gold], f, 1f, 14, Color.white, Color.white, 0.34f, 0f, 0.30f, 0.08f, 0.07f, 0.16f, 0.06f, 0.95f, 0.12f, 1.02f, 0.42f, 1.22f, 0.46f, 1.32f, 0.36f, 1.30f, 0.05f, 1.20f); for (int j = 0; j < 9; j++) { float a = j * 0.698f; Blade(g, f + Vector3.up * 1.22f, new Vector3(Mathf.Sin(a), 1.3f, Mathf.Cos(a)), Vector3.zero, 0.55f, 0.15f, LeafShape, 2, Vector3.up - StageDraw.Away, 0.4f, t => Lit01(Color.Lerp(new Color(0.46f, 0.34f, 0.78f), new Color(1f, 0.88f, 0.98f), t), 1f)); } }
                for (int i = 0; i < 3; i++) Jar(s, At(e * (11.9f + 0.9f * i), 0f, 6.3f + 0.4f * (i % 2)), 1.2f + 0.35f * Hash(i + e), 11, new Color(0.34f, 0.28f, 0.52f), gold2); for (int i = 0; i < 2; i++) Jar(s, At(e < 0 ? -12.4f - i : 14.0f + i, 0f, 2.6f - 2.2f * i), 1.1f, 11, new Color(0.34f, 0.28f, 0.52f), gold2);
            }
        }
        /// <summary>A keeper of the hall: a tall black figure with a jackal's head, a gold collar and kilt, a staff before it.</summary>
        void Keeper(Near k, Vector3 foot, float h, float way)
        {
            var b = k[black]; var s = k[solid]; var u = Vector3.up; var f = -StageDraw.Away; var r = StageDraw.Right; var c = new Color(1f, 1f, 1f, 1f); var gold2 = new Color(1f, 0.74f, 0.32f, 1f); int i = b.Count; b.Box(foot + u * (h * 0.05f), new Vector3(h * 0.34f, h * 0.10f, h * 0.30f), StageDraw.Facing, 2f);
            for (int e = -1; e <= 1; e += 2) { Beam(b, foot + u * (h * 0.10f) + r * (e * h * 0.055f), foot + u * (h * 0.46f) + r * (e * h * 0.05f), h * 0.042f, h * 0.055f, 8, c, c); Beam(b, foot + u * (h * 0.76f) + r * (e * h * 0.13f), foot + u * (h * 0.55f) + r * (e * h * 0.16f) + f * (h * 0.02f), h * 0.034f, h * 0.030f, 7, c, c); Beam(b, foot + u * (h * 0.55f) + r * (e * h * 0.16f) + f * (h * 0.02f), foot + u * (h * 0.56f) + r * (e * h * 0.05f) + f * (h * 0.14f), h * 0.030f, h * 0.026f, 7, c, c); Blade(b, foot + u * (h * 0.94f) + r * (e * h * 0.045f), u + r * (e * 0.15f), Vector3.zero, h * 0.13f, h * 0.026f, LeafShape, 2, f, 0.2f, t => c); }
            Beam(b, foot + u * (h * 0.52f), foot + u * (h * 0.78f), h * 0.085f, h * 0.13f, 11, c, c); Beam(b, foot + u * (h * 0.78f), foot + u * (h * 0.86f), h * 0.05f, h * 0.045f, 8, c, c); Ball(b, foot + u * (h * 0.90f), h * 0.062f, 10, c); Beam(b, foot + u * (h * 0.90f) + f * (h * 0.02f), foot + u * (h * 0.875f) + f * (h * 0.15f), h * 0.050f, h * 0.018f, 8, c, c); for (; i < b.Count; i++) b.col[i] = Paint(Color.white, 0.55f + 0.45f * Mathf.Clamp01((b.v[i].y - foot.y) / h * 1.4f));
            Turned(k[gold], foot + u * (h * 0.34f), h, 12, Color.white, Color.white, 0.135f, 0f, 0.11f, 0.10f, 0.092f, 0.20f); Turned(k[gold], foot + u * (h * 0.745f), h, 14, Color.white, Color.white, 0.155f, 0f, 0.13f, 0.035f, 0.06f, 0.06f); for (int e = -1; e <= 1; e += 2) Ball(s, foot + u * (h * 0.91f) + f * (h * 0.055f) + r * (e * h * 0.030f), h * 0.011f, 5, new Color(1.8f, 1.2f, 0.4f)); var t0 = foot + f * (h * 0.15f); Beam(k[gold], t0, t0 + u * (h * 0.98f), h * 0.012f, h * 0.012f, 6, Color.white, Color.white); Ball(k[gold], t0 + u * (h * 1.0f), h * 0.030f, 9, Color.white);
        }

        /// <summary>A great black column: a round foot, a bundle swelling a little above it, gold bands, pointed leaves of gold round its base.</summary>
        void Column(Near k, Vector3 at, Item i)
        {
            bool near = i.depth < 23f; int sides = near && detail > 0 ? 22 : 12; var up = new Vector3(0f, 1f, 0f); var q = Quaternion.identity;
            k[black].Frustum(at, i.r * 1.5f, i.r * 1.44f, 0.34f, sides, 2.2f, true, q); k[gold].Frustum(at + up * 0.34f, i.r * 1.16f, i.r * 1.16f, 0.10f, sides, 1.2f, true, q);
            k[black].Frustum(at + up * 0.40f, i.r * 0.86f, i.r * 1.06f, 0.8f, sides, 2.2f, false, q); k[black].Frustum(at + up * 1.2f, i.r * 1.06f, i.r * 0.84f, i.h, sides, 2.2f, false, q);
            for (int j = 0; j < 4; j++)
            {
                // bands: one broad with a thin one over and under it
                float y = 2.35f + j * 2.1f, r = i.r * Mathf.Lerp(1.06f, 0.84f, (y - 1.2f) / i.h) + 0.03f; k[gold].Frustum(at + up * y, r, r, 0.26f, sides, 1.2f, false, q);
                if (near) { k[gold].Frustum(at + up * (y - 0.16f), r, r, 0.06f, sides, 1.2f, false, q); k[gold].Frustum(at + up * (y + 0.36f), r, r, 0.06f, sides, 1.2f, false, q); }
            }
            if (!near) return;
            for (int j = 0; j < 12; j++)
            {
                float a = (j + 0.5f) * Mathf.PI / 6f, w = Mathf.PI / 6f * 0.40f; System.Func<float, float, Vector3> on = (e, y) => at + new Vector3(Mathf.Sin(e), 0f, Mathf.Cos(e)) * (i.r * Mathf.Lerp(0.86f, 1.06f, Mathf.Clamp01((y - 0.4f) / 0.8f)) + 0.035f) + up * y;
                Vector2 u0 = Vector2.zero, u1 = new Vector2(0.3f, 0f), u2 = new Vector2(0.15f, 0.8f);
                k[gold].Quad(on(a + w, 0.45f), on(a, 1.22f), on(a - w, 0.45f), on(a - w, 0.45f), u0, u2, u1, u1);
            }
        }

        /// <summary>The balance's stand and beam, all gold.</summary>
        void Balance(Near k, Item i)
        {
            var up = new Vector3(0f, 1f, 0f); var o = At(i.side, 0f, i.depth); var q = Quaternion.identity;
            StageDraw.Block(k[black], i.side, 0f, i.depth, 3.6f, 0.36f, 2.4f, 2f); StageDraw.Block(k[gold], i.side, 0.36f, i.depth, 3.3f, 0.10f, 2.1f, 1.4f); StageDraw.Block(k[black], i.side, 0.46f, i.depth, 2.4f, 0.34f, 1.6f, 2f);
            k[gold].Frustum(o + up * 0.8f, 0.62f, 0.26f, 0.7f, 18, 1.2f, false, q); k[gold].Frustum(o + up * 1.5f, 0.20f, 0.15f, BeamHigh - 1.5f, 14, 1.2f, false, q);
            for (int j = 0; j < 3; j++) k[gold].Frustum(o + up * (1.5f + j * 1.15f), 0.27f, 0.27f, 0.12f, 14, 1f, true, q);
            // the beam, thick in the middle, dipping a little toward its ends, a disc over its heart
            var beam = new Vector3[13]; for (int j = 0; j < 13; j++) { float t = j / 6f - 1f; beam[j] = At(i.side + t * Arm, BeamHigh + 0.16f * Mathf.Cos(t * Mathf.PI), i.depth); }
            var l = new Vector3[7]; var r = new Vector3[7]; for (int j = 0; j < 7; j++) { l[j] = beam[6 - j]; r[j] = beam[6 + j]; }
            StageDraw.Tube(k[gold], l, 0.19f, 0.09f, 10, 1f); StageDraw.Tube(k[gold], r, 0.19f, 0.09f, 10, 1f);
            StageDraw.Disc(k[gold], At(i.side, BeamHigh + 0.16f, i.depth - 0.24f), 0f, 0.46f, 28, new Vector2(0.5f, 0.5f), new Vector2(0.4f, 0.4f), Color.white); StageDraw.Disc(k[black], At(i.side, BeamHigh + 0.16f, i.depth - 0.27f), 0.24f, 0.32f, 28, new Vector2(0.5f, 0.5f), new Vector2(0.4f, 0.4f), Color.white);
        }

        /// <summary>A shallow golden pan on three cords.</summary>
        void Pan(Near k, Item i)
        {
            var o = At(i.side, i.y, i.depth); var up = new Vector3(0f, 1f, 0f); var top = At(i.side, BeamHigh - 0.12f, i.depth);
            k[gold].Frustum(o, i.r * 0.45f, i.r * 0.86f, 0.17f, 24, 1.2f, false, Quaternion.identity); k[gold].Frustum(o + up * 0.17f, i.r * 0.86f, i.r, 0.13f, 24, 1.2f, false, Quaternion.identity);
            // its inside, a little lower than the rim
            k[gold].Frustum(o + up * 0.20f, i.r * 0.93f, i.r * 0.93f, 0.02f, 24, 1.2f, true, Quaternion.identity);
            for (int j = 0; j < 3; j++) { float a = (j * 120f + 30f) * Mathf.Deg2Rad; StageDraw.Tube(k[gold], new[] { top, o + up * 0.3f + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * i.r * 0.97f }, 0.022f, 0.022f, 5, 1f); }
            k[gold].Frustum(top - up * 0.08f, 0.12f, 0.12f, 0.14f, 10, 1f, true, Quaternion.identity);
        }

        // ---------------------------------------------------------------- the hall's floor and mist

        void Hall(Transform root)
        {
            var solid = new Vector2(0.5f, 0.5f); var v = FogColor; v.a = 1f; var pale = Color.Lerp(v, new Color(0.44f, 0.30f, 0.62f), 0.45f); pale.a = 1f;
            var b = new StageMesh.Builder();
            b.ColoredQuad(At(-140f, -14f, 72f), At(-140f, 1f, 72f), At(150f, 1f, 72f), At(150f, -14f, 72f), v, pale, pale, v, solid); b.ColoredQuad(At(-140f, 1f, 72f), At(-140f, 30f, 72f), At(150f, 30f, 72f), At(150f, 1f, 72f), pale, v, v, pale, solid);
            Piece("FarMist", b.ToMesh("FarMist"), Unlit(SoftDotTexture(), Color.white, 1800), root, false);

            // the floor: black, but what stands on it shows through, more the further off (that is where a floor shines)
            var f = new StageMesh.Builder(); float[] at = { -14f, -5f, 1f, 7f, 18f, 40f, 72f };
            Color n0 = new Color(0.050f, 0.042f, 0.070f, 0.95f), n1 = new Color(0.150f, 0.125f, 0.195f, 0.90f), n2 = new Color(0.075f, 0.060f, 0.105f, 0.78f), n3 = new Color(0.050f, 0.038f, 0.080f, 0.66f), n4 = Color.Lerp(new Color(0.05f, 0.04f, 0.08f), v, 0.55f); n4.a = 0.74f; var n5 = v; n5.a = 0.9f;
            Color[] cs = { n0, n0, n1, n2, n3, n4, n5 };
            for (int i = 0; i < 6; i++) f.ColoredQuad(At(-90f, 0f, at[i]), At(-90f, 0f, at[i + 1]), At(100f, 0f, at[i + 1]), At(100f, 0f, at[i]), cs[i], cs[i + 1], cs[i + 1], cs[i], solid);
            // joints between the slabs, just visible
            var line = new Color(0.36f, 0.30f, 0.46f, 0.15f);
            for (float s = -25f; s <= 27f; s += 3.25f) f.ColoredQuad(At(s - 0.02f, 0.004f, -9f), At(s - 0.02f, 0.004f, 34f), At(s + 0.02f, 0.004f, 34f), At(s + 0.02f, 0.004f, -9f), line, new Color(line.r, line.g, line.b, 0f), new Color(line.r, line.g, line.b, 0f), line, solid);
            for (float d = -8.5f; d < 32f; d += 3.25f) { var c = line; c.a *= 1f - Mathf.Clamp01(d / 34f); f.ColoredQuad(At(-34f, 0.004f, d - 0.025f), At(-34f, 0.004f, d + 0.025f), At(36f, 0.004f, d + 0.025f), At(36f, 0.004f, d - 0.025f), c, c, c, c, solid); }
            Piece("PolishedFloor", f.ToMesh("PolishedFloor"), Unlit(SoftDotTexture(), Color.white, 2001), root, false);

            // light lying on it: a long soft sheen where they fight, each lamp's own reflection and pool, the scale's gold
            var g = new StageMesh.Builder();
            StageDraw.Lie(g, 1f, 0.008f, 0.4f, 30f, 12f, new Color(0.62f, 0.52f, 0.86f, 0.24f)); StageDraw.Lie(g, 0f, 0.009f, 5.6f, 15f, 9f, new Color(1f, 0.72f, 0.32f, 0.22f));
            foreach (var p in flames) { StageDraw.Lie(g, p.x, 0.010f, p.y - 0.5f, 3.4f, 2.4f, new Color(1f, 0.56f, 0.22f, 0.42f)); StageDraw.Lie(g, p.x * (1f - 0.55f / (p.y + 18f)), 0.012f, p.y - 1.0f, 0.42f, 2.1f, new Color(1f, 0.78f, 0.42f, 0.70f)); }
            Piece("FloorLight", g.ToMesh("FloorLight"), Unlit(SoftDotTexture(), Color.white, 2002), root, false);

            // the mist overhead, a sheet before each row of columns, so they fade upward
            var m = new StageMesh.Builder(); float[,] sheets = { { 27f, 1.2f, 4.8f, 0.55f }, { 17.5f, 2.0f, 6.0f, 0.62f }, { 6.6f, 3.4f, 7.2f, 0.80f } };
            for (int i = 0; i < 3; i++)
            {
                float d = sheets[i, 0]; var c0 = pale; c0.a = 0f; var c1 = Color.Lerp(pale, v, 0.4f); c1.a = sheets[i, 3];
                m.ColoredQuad(At(-90f, sheets[i, 1], d), At(-90f, sheets[i, 2], d), At(100f, sheets[i, 2], d), At(100f, sheets[i, 1], d), c0, c1, c1, c0, solid); m.ColoredQuad(At(-90f, sheets[i, 2], d), At(-90f, 26f, d), At(100f, 26f, d), At(100f, sheets[i, 2], d), c1, c1, c1, c1, solid);
            }
            Piece("MistAbove", m.ToMesh("MistAbove"), Unlit(SoftDotTexture(), Color.white, 2985), root, false);
        }

        // ---------------------------------------------------------------- under the floor

        void Cellar(Near k)
        {
            StageDraw.Floor(k[rough], -50f, 60f, -14f, Back, 0f, 3.6f);
            StageDraw.Block(k[rough], 5f, 0f, Back + 0.6f, 110f, 8f, 1.2f, 3f);
            // the slab overhead, its broken lower edge, and the gold line of the hall above
            StageDraw.Block(k[rough], 5f, Slab + 0.25f, 8.4f, 110f, 5f, 3.4f, 3.2f); StageDraw.Block(k[gold], 5f, Slab + 1.15f, 6.69f, 110f, 0.09f, 0.04f, 1.4f);
            for (int i = 0; i < 17; i++)
            {
                float w = 2.6f + 1.4f * Hash(i * 2.1f); k[rough].Box(At(-27f + i * 3.6f, Slab + 0.24f + 0.12f * Hash(i * 1.3f), 7.5f + 0.4f * Hash(i * 3.9f)), new Vector3(w, 0.5f, 1.6f), Quaternion.Euler(3f * (Hash(i) - 0.5f), 30f + 6f * (Hash(i * 5f) - 0.5f), 4f * (Hash(i * 7f) - 0.5f)), 2.4f);
            }
        }

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly Color[] Tint = { new Color(1f, 0.80f, 0.36f), new Color(1f, 0.62f, 0.26f), new Color(1f, 0.44f, 0.26f), new Color(0.96f, 0.30f, 0.25f), new Color(1f, 0.70f, 0.42f), new Color(0.88f, 0.24f, 0.28f) };

        static float HeapAt(float side) { return 1.35f + 0.85f * Mathf.Cos((side - 1f) * 0.16f) * Mathf.Clamp01(1.4f - Mathf.Abs(side) / 24f) + 0.42f * Mathf.Sin(side * 0.83f + 1f); }

        void Hearts(Transform root)
        {
            // from the wall to the front, each row lower, spilling a little unevenly
            var b = new StageMesh.Builder(); int rows = detail == 0 ? 7 : 10; float step = detail == 0 ? 0.62f : 0.48f;
            for (int r = 0; r < rows; r++)
            {
                float t = r / (float)(rows - 1);
                for (float s = -21f + (r % 2) * step * 0.5f; s < 24f; s += step)
                {
                    float side = s + Roll(-0.12f, 0.12f), front = 6.35f + 0.55f * Mathf.Sin(side * 0.7f) * Mathf.Sin(side * 0.31f + 1f), d = Mathf.Lerp(9.5f, front, t), y = HeapAt(side) * (1f - Mathf.Pow(t, 1.4f)) + Roll(-0.06f, 0.08f); if (r == rows - 1 && Roll(0f, 1f) < 0.35f) continue;
                    Heart(b, At(side, Mathf.Max(0f, y), d), Roll(0.46f, 0.62f), Roll(-55f, 55f), Shade(Tint[(int)Roll(0f, 5.99f)], Roll(0.72f, 1.05f) * (0.80f + 0.20f * t)));
                }
            }
            foreach (var i in Layout(true, detail)) if (i.kind == Kind.Stray) Heart(b, At(i.side, 0f, i.depth), i.h, 40f * (Hash(i.seed * 3f) - 0.5f) + (i.seed % 2 == 0 ? 60f : -60f), Tint[i.seed % 6]);
            Piece("Hearts", b.ToMesh("Hearts"), Unlit(NetherArt.Hearts(), new Color(1.12f, 1.08f, 1.05f, 1f), 2460), root, false);

            // their light on the floor and the stones round them
            var g = new StageMesh.Builder();
            StageDraw.Lie(g, 1f, 0.010f, 0.2f, 32f, 14f, new Color(1f, 0.70f, 0.50f, 0.26f));
            for (int i = 0; i < 7; i++) StageDraw.Lie(g, -17f + i * 6f, 0.012f, 4.9f, 10f, 5.6f, new Color(1f, 0.50f, 0.22f, 0.34f));
            foreach (var i in Layout(true, detail)) if (i.kind == Kind.Stray) StageDraw.Lie(g, i.side, 0.014f, i.depth - 0.2f, 2.2f, 1.4f, new Color(1f, 0.55f, 0.28f, 0.42f));
            for (int i = 0; i < (detail == 0 ? 6 : 14); i++) { float w = Roll(1.8f, 4.4f); StageDraw.Lie(g, Roll(-13f, 16f), 0.011f, Roll(-5.6f, 4.4f), w, w * 0.4f, new Color(0.04f, 0.02f, 0.03f, 0.30f)); }
            Piece("HeartLight", g.ToMesh("HeartLight"), Unlit(SoftDotTexture(), Color.white, 2002), root, false);
        }

        static Color Shade(Color c, float l) { return new Color(Mathf.Min(1f, c.r * l), Mathf.Min(1f, c.g * l), Mathf.Min(1f, c.b * l), 1f); }

        /// <summary>One small heart lying at an angle, its lowest point at foot.</summary>
        static void Heart(StageMesh.Builder b, Vector3 foot, float size, float turn, Color c)
        {
            float a = turn * Mathf.Deg2Rad; Vector3 r = StageMesh.YawRight(foot, RestCamera), up = new Vector3(0f, 1f, 0f), x = r * Mathf.Cos(a) + up * Mathf.Sin(a), y = up * Mathf.Cos(a) - r * Mathf.Sin(a), mid = foot + up * (size * 0.46f); x = x * (size * 0.5f); y = y * (size * 0.5f); int n = b.Count;
            b.Quad(mid - x - y, mid - x + y, mid + x + y, mid + x - y, new Vector2(0.502f, 0f), new Vector2(0.502f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            for (int i = 0; i < 4; i++) b.col[n + i] = c;
        }

        // ---------------------------------------------------------------- real lights, on High

        void Lights(Transform root)
        {
            float[,] put = Under ? new[,] { { -7f, 1.6f, 6f }, { 1f, 2f, 6f }, { 9f, 1.6f, 6f } } : new[,] { { 0f, 3.0f, 8.6f }, { -7.7f, 1.2f, 8f }, { 7.7f, 1.2f, 8f } };
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("WarmLight"); go.transform.SetParent(root, false); go.transform.localPosition = At(put[i, 0], put[i, 1], put[i, 2]);
                var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = Under ? new Color(1f, 0.56f, 0.30f) : new Color(1f, 0.74f, 0.42f); l.range = 9f; l.intensity = Under ? 1.6f : 1.9f;
            }
        }

        // ================================================================ what moves

        StageMesh.QuadBatch featherB, breathB, mistB; Drift[] breath, mist;

        void Effects(Transform root)
        {
            FireEffects(root, detail);
            MakeMotes(root, detail == 0 ? 10 : 26, SoftDotTexture());
            if (Under)
            {
                // the heap's glow, breathing slowly, one place after another
                breath = new Drift[detail == 0 ? 8 : 16]; for (int i = 0; i < breath.Length; i++) breath[i] = new Drift { p = new Vector3(-19f + 41f * (i + Roll(0.1f, 0.9f)) / breath.Length, Roll(0.4f, 1.5f), 6.5f), speed = Roll(0.5f, 0.9f), phase = Roll(0f, 6.28f), size = Roll(3.2f, 5f) };
                breathB = Batch("HeartsBreathing", breath.Length, Unlit(SoftDotTexture(), Color.white, 2985), root);
            }
            else
            {
                featherB = Batch("Feather", 2, Unlit(NetherArt.Feather(), Color.white, 2470), root);
                var t = Resources.Load<Texture2D>("LodgeWeather/mist_bank");
                mist = new Drift[detail == 0 ? 5 : 9]; for (int i = 0; i < mist.Length; i++) { float d = 13f + i * 2.2f; mist[i] = new Drift { p = new Vector3(Roll(-26f, 28f), PictureTop(d) - Roll(0.6f, 1.6f), d), speed = Roll(0.12f, 0.3f), size = Roll(9f, 16f) }; }
                System.Array.Sort(mist, (a, b) => b.p.z.CompareTo(a.p.z));
                mistB = Batch("VioletMist", mist.Length, Unlit(t != null ? t : SoftDotTexture(), t != null ? new Color(1.4f, 1.4f, 1.4f, 1f) : Color.white, 2984), root);
            }
            Tick(0f, 0f, null);
        }

        public override void Tick(float time, float dt, Camera cam)
        {
            var eye = cam != null ? cam.transform.position : RestCamera;
            TickShared(time, dt, eye);
            if (featherB != null)
            {
                // it stirs, though there is no wind; and its reflection, seen through the floor
                var foot = At(-Arm, PanHigh + 0.20f, ScaleDepth); var right = StageMesh.YawRight(foot, eye); var lean = right * (0.10f + 0.05f * Mathf.Sin(time * 0.8f));
                featherB.SetLean(0, foot, 0.62f, 1.24f, right, lean, new Color(1f, 1f, 1f, 1f)); featherB.SetLean(1, new Vector3(foot.x, -foot.y, foot.z), 0.62f, -1.24f, right, lean, new Color(1f, 1f, 1f, 0.22f));
                featherB.Apply();
            }
            if (mistB != null)
            {
                for (int i = 0; i < mist.Length; i++)
                {
                    var f = mist[i]; float s = -34f + Mathf.Repeat(f.p.x + 34f + time * f.speed, 70f); var at = At(s, f.p.y, f.p.z);
                    mistB.Set(i, at, f.size, f.size * 0.17f, StageMesh.YawRight(at, eye), new Color(0.46f, 0.33f, 0.66f, 0.42f * Mathf.Clamp01((s + 34f) / 10f) * Mathf.Clamp01((36f - s) / 10f)));
                }
                mistB.Apply();
            }
            if (breathB != null)
            {
                for (int i = 0; i < breath.Length; i++)
                {
                    var f = breath[i]; float a = 0.5f + 0.5f * Mathf.Sin(time * f.speed + f.phase); var at = At(f.p.x, f.p.y - f.size * 0.4f, f.p.z);
                    breathB.Set(i, at, f.size, f.size * 0.8f, StageMesh.YawRight(at, eye), new Color(1f, 0.58f, 0.26f, 0.07f + 0.17f * a));
                }
                breathB.Apply();
            }
        }

        protected override void Disposed() { featherB = breathB = mistB = null; }
    }
}
