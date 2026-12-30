using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    public static partial class Meshes
    {
        /// <summary>The outline of a hand-built bank: a long garden with rounded corners and edges that wander a little,
        /// different for every seed (Kyle, 29 Dec: the plots were too square). inset moves it inwards.</summary>
        public static Vector3[] BankLine(float w, float d, int seed, int n, float inset)
        {
            var pts = new Vector3[n];
            float s1 = seed * 1.37f, s2 = seed * 2.11f, s3 = seed * 0.71f;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                // a rounded rectangle, then slow waves and a small ragged one
                float px = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.42f), pz = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.42f);
                float wave = 1f + 0.035f * Mathf.Sin(a * 2f + s1) + 0.028f * Mathf.Sin(a * 3f + s2) + 0.02f * Mathf.Sin(a * 5f + s3) + 0.012f * Mathf.Sin(a * 11f + s1 * 3f);
                pts[i] = new Vector3(px * (w * 0.5f - inset) * wave, 0f, pz * (d * 0.5f - inset) * wave);
            }
            return pts;
        }

        /// <summary>A band between two outlines of the same length (a bank's side, its lip, its grass), smooth round the corners.</summary>
        public static Mesh Band(Vector3[] low, float lowY, Vector3[] high, float highY, float uvAlong, bool planar)
        {
            var b = new Builder();
            int n = low.Length; float run = 0f;
            for (int i = 0; i <= n; i++)
            {
                int k = i % n, prev = (k + n - 1) % n, next = (k + 1) % n;
                Vector3 l = low[k], h = high[k];
                l.y = lowY; h.y = highY;
                var along = (low[next] - low[prev]).normalized;
                var nor = Vector3.Cross(along, h - l).normalized;
                var outward = new Vector3(low[k].x, 0.4f, low[k].z);
                if (Vector3.Dot(nor, outward) < 0f) nor = -nor;
                if (i > 0) run += Vector3.Distance(low[k], low[prev]);
                b.V(l, nor, planar ? new Vector2(l.x, l.z) : new Vector2(run * uvAlong, 0f), Color.white);
                b.V(h, nor, planar ? new Vector2(h.x, h.z) : new Vector2(run * uvAlong, 1f), Color.white);
            }
            for (int i = 0; i < n; i++) b.Quad(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2);
            return b.Build();
        }

        /// <summary>The flat top inside an outline.</summary>
        public static Mesh Fill(Vector3[] line, float y)
        {
            var b = new Builder();
            int c = b.V(new Vector3(0f, y, 0f), Vector3.up, Vector2.zero, Color.white), n = line.Length;
            for (int i = 0; i <= n; i++) { var p = line[i % n]; b.V(new Vector3(p.x, y, p.z), Vector3.up, new Vector2(p.x, p.z), Color.white); }
            for (int i = 0; i < n; i++) b.Tri(c, c + 1 + i, c + 2 + i);
            return b.Build();
        }
    }

    /// <summary>
    /// The Chinampa Fields' new look (Kyle, 29 Dec 2026, from two pictures he approved; "Aztec new world style farming only"):
    /// the painted lake with the city behind the plots and its reflection on the water, plots shaped like real chinampas
    /// (staked, woven sides, a grassy bank, rounded and uneven), a camera that glides down to one plot, and tenders who walk
    /// their rows as their small battle figures. Farm pictures of a hero (farm_dig, farm_carry) in his BattleSprites folder
    /// are used as soon as they are there; until then he walks in his idle picture.
    /// </summary>
    public partial class FarmScreen
    {
        // ---------- the painted lake ----------

        const float BackZ = 10.2f, WaterY = -0.12f, Shore = 0.62f;   // how far down the painting its near water starts
        const float BackW = 33f, BackH = BackW * 9f / 16f;
        static float BackTop { get { return WaterY + Shore * BackH; } }
        Mesh mirror; Vector3[] mirV; Vector2[] mirUv; Color[] mirC; readonly List<Vector3> mirVl = new List<Vector3>(); readonly List<Vector2> mirUvl = new List<Vector2>(); readonly List<Color> mirCl = new List<Color>();
        const int MirX = 24, MirZ = 52;

        /// <summary>The time of day on the painting (it was painted in the morning sun).</summary>
        Color SkyShade()
        {
            switch (tod)
            {
                case Tod.Dawn: return new Color(1f, 0.88f, 0.84f);
                case Tod.Dusk: return new Color(1f, 0.68f, 0.56f);
                case Tod.Night: return new Color(0.2f, 0.27f, 0.48f);
                default: return Color.white;
            }
        }

        void Backdrop(Transform root)
        {
            var tex = Resources.Load<Texture2D>("Hearth/bg_chinampas");
            if (tex == null) { Neighbours(root); return; }
            var m = RenderKit.Unlit(tex, SkyShade(), 2400);   // before the water, which reads the picture behind it
            for (int k = -1; k <= 1; k++)
            {
                // its left and right are turned copies, so a wide phone or a zoom on an outer plot never runs out of picture
                var p = Piece("Lake" + k, Meshes.SubQuad(BackW, BackH, k == 0 ? 0f : 1f, 0f, k == 0 ? 1f : 0f, 1f), m, root, new Vector3(k * BackW, BackTop - BackH * 0.5f, BackZ));
                p.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // the same painting lying on the water, turned over: worked out from where the camera stands
            int n = (MirX + 1) * (MirZ + 1);
            mirV = new Vector3[n]; mirUv = new Vector2[n]; mirC = new Color[n];
            var tris = new List<int>();
            for (int z = 0; z <= MirZ; z++)
                for (int x = 0; x <= MirX; x++)
                {
                    float dz = z / (float)MirZ;
                    mirV[z * (MirX + 1) + x] = new Vector3((x / (float)MirX - 0.5f) * 56f, WaterY + 0.012f, BackZ - dz * dz * 18.5f - 0.02f);   // finer near the shore
                    if (x == MirX || z == MirZ) continue;
                    int a = z * (MirX + 1) + x, b = a + MirX + 1;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b); tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                }
            mirror = new Mesh(); mirror.MarkDynamic();
            UpdateMirror(0f);
            mirror.SetTriangles(tris, 0); mirror.RecalculateBounds();
            var mg = Piece("Reflection", mirror, RenderKit.Unlit(tex, SkyShade() * new Color(0.82f, 0.92f, 0.92f, 1f), 2502), root, Vector3.zero);
            mg.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void UpdateMirror(float t)
        {
            if (mirror == null) return;
            var c = cam.transform.position;
            float up = Mathf.Max(0.5f, c.y - WaterY);
            for (int i = 0; i < mirV.Length; i++)
            {
                var p = mirV[i];
                float ahead = Mathf.Max(0.35f, p.z - c.z), k = (BackZ - p.z) / ahead;   // where the bounced look meets the painting
                float x = p.x + (p.x - c.x) * k, y = WaterY + up * k;
                float near = Mathf.Clamp01((BackZ - p.z) / 6f);
                x += Mathf.Sin(p.z * 9f + t * 1.5f + p.x * 0.8f) * (0.05f + 0.12f * near);
                y += Mathf.Sin(p.z * 15f - t * 2.1f + Mathf.Sin(p.x * 1.7f + t * 0.4f)) * (0.04f + 0.16f * near);
                float u = Mathf.PingPong(x / BackW + 2.5f, 2f); if (u > 1f) u = 2f - u;
                float v = Mathf.Clamp((y - (BackTop - BackH)) / BackH, 0.38f, 0.998f);
                mirUv[i] = new Vector2(u, v);
                float steep = up / Mathf.Sqrt(up * up + ahead * ahead + (p.x - c.x) * (p.x - c.x));
                float g = 1f - steep;
                mirC[i] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.2f + 0.68f * g * g));   // water mirrors most where you look along it
            }
            mirVl.Clear(); mirUvl.Clear(); mirCl.Clear();
            mirVl.AddRange(mirV); mirUvl.AddRange(mirUv); mirCl.AddRange(mirC);
            mirror.SetVertices(mirVl); mirror.SetUVs(0, mirUvl); mirror.SetColors(mirCl);
        }

        // ---------- the plots ----------

        Material mBank;
        const int BankN = 56;

        /// <summary>One chinampa: woven cane sides behind stakes, a lip of dark lake mud, a grassy bank, and the soil (or, on a
        /// plot that isn't yours yet, grass all over).</summary>
        void Chinampa(Transform parent, float w, float d, Material soil, int seed, bool open)
        {
            var foot = Meshes.BankLine(w + 0.16f, d + 0.16f, seed, BankN, 0f);
            var edge = Meshes.BankLine(w, d, seed, BankN, 0f);
            var lip = Meshes.BankLine(w, d, seed, BankN, 0.09f);
            var inner = Meshes.BankLine(w, d, seed + 3, BankN, 0.3f);
            var side = Piece("Woven", Meshes.Band(foot, -0.5f, edge, 0.14f, 1.1f, false), mWattle, parent, Vector3.zero);
            side.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Piece("Mud", Meshes.Band(edge, 0.13f, lip, 0.235f, 1f, true), mSoil, parent, Vector3.zero);
            if (open)
            {
                Piece("Bank", Meshes.Band(lip, 0.232f, inner, 0.25f, 1f, true), mBank, parent, Vector3.zero);
                Piece("Soil", Meshes.Fill(inner, 0.238f), soil, parent, Vector3.zero);
            }
            else Piece("Grass", Meshes.Fill(lip, 0.24f), mBank, parent, Vector3.zero);
            // its shadow on the water
            var sh = Piece("Shade", Meshes.FlatQuad(w * 1.75f, d * 1.7f), RenderKit.Unlit(UI.Soft != null ? UI.Soft.texture : null, new Color(0.01f, 0.04f, 0.05f, 0.85f), 2503), parent, new Vector3(0.2f, WaterY + 0.03f, -0.25f));
            sh.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var rng = new System.Random(seed * 17 + 5);
            if (quality > 0)
                for (int k = 0; k < BankN; k += 2)   // stakes, no two alike
                {
                    if (foot[k].z > d * 0.3f && k % 4 != 0) continue;   // fewer at the back, where the crops hide them
                    float h = 0.62f + (float)rng.NextDouble() * 0.24f;
                    var st = Piece("Stake", stakeMesh ?? (stakeMesh = Meshes.Cylinder(0.034f, 1f, 6, 1f)), mBark, parent, new Vector3(foot[k].x * 1.012f, -0.45f, foot[k].z * 1.012f));
                    st.transform.localScale = new Vector3(1f, h, 1f);
                    st.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 10f - 5f, 0f, (float)rng.NextDouble() * 10f - 5f);
                }
            // what grows wild on the bank: reeds and a few marigolds
            var reed = PlantMat(FarmArt.ReedCard()); var wild = PlantMat(FarmArt.Plant("marigold", 2)); var vine = PlantMat(FarmArt.Plant("squash", 0));
            int tufts = quality == 0 ? 5 : open ? 11 : 15;
            for (int k = 0; k < tufts; k++)
            {
                var at = lip[rng.Next(BankN)] * (open ? 0.965f : 0.25f + 0.7f * (float)rng.NextDouble());
                double pick = rng.NextDouble();
                float s = 0.24f + (float)rng.NextDouble() * 0.16f;
                if (!open) { pick *= 0.62; s *= pick < 0.5 ? 2.1f : 1.3f; }
                var mt = pick < 0.5 ? reed : pick < 0.75 ? wild : vine;
                var card = Card(parent, mt, s, s * (mt == reed ? 1.3f : 1.05f), new Vector3(at.x, 0.225f, at.z));
                card.localScale = new Vector3(rng.Next(2) == 0 ? 1f : -1f, 1f, 1f);
            }
        }
        Mesh stakeMesh;

        // ---------- pine torches ----------

        /// <summary>Bundles of burning pitch pine (ocote) on posts in the canal: the light Tenochtitlan really used.</summary>
        const float TorchZ = 8.5f;
        void Torches(Transform root)
        {
            foreach (float x in new[] { -1.5f, 1.5f })
            {
                var at = new Vector3(x * SpanX, 0f, TorchZ);
                var art = Resources.Load<Texture2D>("Farm/farm_torch");
                if (art != null)
                {
                    // Muse's torch (29 Dec): a standing picture, its foot in the water; the flame sits where the lamp's light is
                    var pic = Piece("Torch", Meshes.Quad(0.8f, 3.2f, 0f), RenderKit.Unlit(art, Color.white, 2990), root, at + new Vector3(0f, -0.75f, 0f));
                    var away = pic.transform.position - cam.transform.position; away.y = 0f;
                    pic.transform.rotation = Quaternion.LookRotation(away);
                    pic.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    torchArt = true;
                    continue;
                }
                Piece("TorchPost", Meshes.Cylinder(0.075f, 1.9f, 8, 1f), mWood, root, at + new Vector3(0f, -0.6f, 0f));
                Piece("Bowl", Meshes.Frustum(0.3f, 0.5f, 0.24f, 1f), mStone, root, at + new Vector3(0f, 1.28f, 0f));
            }
            shrineFire = new Vector3(-1.5f * SpanX, torchArt ? 1.9f : 1.6f, TorchZ);
        }
        bool torchArt;   // the painted torches carry their own flame
        Vector3 shrineFire;

        // ---------- the camera ----------

        static readonly Vector3 OverPos = new Vector3(0f, 6.6f, -12.2f);
        const float OverTilt = 17.55f, NearTilt = 15.5f;
        int focus = -1;                 // the plot looked at up close; -1: all of them
        Vector3 fromPos, toPos; float fromTilt, toTilt, glide = 1f;

        static Vector3 NearPos(int i)
        {
            var p = PlotPos(i);
            bool back = p.z > 1f;
            return new Vector3(p.x + 0.95f, back ? 3.7f : 3.1f, p.z - (back ? 6f : 6.4f));   // the plot stands left of the middle, clear of the panel
        }

        void Look(int i)
        {
            focus = i;
            fromPos = cam.transform.position; fromTilt = cam.transform.eulerAngles.x;
            toPos = i < 0 ? OverPos : NearPos(i); toTilt = i < 0 ? OverTilt : NearTilt;
            glide = Settings.ReduceMotion ? 0.999f : 0f;
            AudioManager.I.Sfx("click");
            ShowHud();
        }

        void UpdateCamera(float t, float dt)
        {
            if (glide < 1f)
            {
                glide = Mathf.Min(1f, glide + dt / 0.65f);
                float k = glide * glide * (3f - 2f * glide);
                cam.transform.position = Vector3.Lerp(fromPos, toPos, k);
                cam.transform.rotation = Quaternion.Euler(Mathf.Lerp(fromTilt, toTilt, k), 0f, 0f);
                FaceCards();
                if (glide >= 1f) PlaceTaps();
            }
            if (quality > 0 || glide < 1f) UpdateMirror(t);
        }

        readonly List<Transform> facing = new List<Transform>();
        /// <summary>Turns every standing picture to the camera as it moves.</summary>
        void FaceCards()
        {
            var c = cam.transform.position;
            for (int i = facing.Count - 1; i >= 0; i--)
            {
                var f = facing[i];
                if (f == null) { facing.RemoveAt(i); continue; }
                var d = c - f.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f) f.rotation = Quaternion.LookRotation(-d) * Quaternion.Euler(9f, 0f, 0f);
            }
        }

        // ---------- the tenders ----------

        class Walker
        {
            public Transform root, pic, shadow;
            public MeshRenderer body;
            public Material mat;
            public ChibiSet set;
            public float tall;
            public string pose = "";
            public readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
            public Vector3 at, goal;
            public float wait, step, turn = 1f, seed;
            public int todo;            // what he does when he gets there: 0 looks about, 1 digs
        }

        // where he can stand: along the front of the soil and up the path between the rows
        static readonly Vector3[] Walks = { new Vector3(-0.8f, 0f, -1.12f), new Vector3(0f, 0f, -1.1f), new Vector3(0.8f, 0f, -1.12f), new Vector3(0f, 0f, -0.45f), new Vector3(0f, 0f, 0.1f) };
        const float SoilY = 0.245f;

        Walker MakeWalker(Transform parent, CharacterData c, int wear, float seed)
        {
            var w = new Walker { seed = seed, at = Walks[1], goal = Walks[1], wait = Random.Range(0.3f, 2f) };
            var go = new GameObject("Worker_" + c.id);
            go.transform.SetParent(parent, false);
            w.root = go.transform;
            w.set = ChibiSet.Load(c.id + "_chibi") ?? ChibiSet.Load(Game.Card(c.id) + "_chibi");
            var pic = new GameObject("Pic"); pic.transform.SetParent(go.transform, false);
            w.pic = pic.transform;
            var mf = pic.AddComponent<MeshFilter>(); w.body = pic.AddComponent<MeshRenderer>();
            w.body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            float scale = LodgeCityScreen.HeroScale(c.id);
            if (w.set != null) { w.tall = 1.3f * Mathf.Lerp(1f, scale, 0.6f); Pose(w, "idle"); }
            else
            {
                // no small figure yet: his standing picture, as before
                var spr = c.Body(wear) ?? c.GetPortrait(wear);
                if (spr == null) { Object.Destroy(go); return null; }
                w.tall = 1.5f * scale;
                float aspect = spr.rect.height > 0 ? spr.rect.width / spr.rect.height : 0.5f;
                w.mat = RenderKit.Unlit(spr.texture, shade, 2505);
                mf.sharedMesh = Meshes.Card(w.tall * aspect, w.tall, spr, 0f, 0f);
                w.body.sharedMaterial = w.mat;
            }
            var sh = Piece("Shadow", Meshes.FlatQuad(w.tall * 0.85f, w.tall * 0.42f), RenderKit.Unlit(UI.Soft != null ? UI.Soft.texture : null, new Color(0f, 0f, 0f, 0.6f), 2504), go.transform, new Vector3(0.04f, 0.012f, 0f));
            sh.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            w.shadow = sh.transform;
            w.root.localPosition = w.at + new Vector3(0f, SoilY, 0f);
            return w;
        }

        /// <summary>Shows one of his pictures, feet on the ground. The first of these he has is used.</summary>
        void Pose(Walker w, params string[] wanted)
        {
            if (w.set == null) return;
            string id = w.set.P(wanted);
            // Renzo's standing picture came squashed (marked as lying): his upright one with the basket stands in
            if (id == "idle" && w.set.poses["idle"].lying) id = w.set.P("entrance", "idle");
            if (id == w.pose) return;
            w.pose = id;
            Texture2D tex; if (!w.set.tex.TryGetValue(id, out tex) || tex == null) return;
            Mesh mesh;
            if (!w.meshes.TryGetValue(id, out mesh))
            {
                var p = w.set.poses[id];
                float side = w.tall * w.set.Canvas / w.set.HeightPx;
                float ax = p.anchor != null && p.anchor.Length > 1 ? p.anchor[0] / w.set.Canvas : 0.5f, ay = p.anchor != null && p.anchor.Length > 1 ? p.anchor[1] / w.set.Canvas : 0.98f;
                w.meshes[id] = mesh = Meshes.FootCard(side, ax, 1f - ay);
            }
            w.pic.GetComponent<MeshFilter>().sharedMesh = mesh;
            if (w.mat == null) { w.mat = RenderKit.Unlit(tex, shade, 2505); w.body.sharedMaterial = w.mat; }
            else w.mat.mainTexture = tex;
        }

        void UpdateWalkers(float t, float dt)
        {
            dt = Mathf.Min(dt, 0.1f);
            var c = cam.transform.position;
            foreach (var v in views)
            {
                if (v == null || v.walker == null || v.walker.root == null) continue;
                var w = v.walker;
                bool ready = v.stage == 4, idle = v.stage < 0;
                float hop = 0f, lean = 0f, squash = 0f;
                if (ready && w.wait <= 0f && (w.at - Walks[1]).sqrMagnitude < 0.01f)
                {
                    // the crop is ready: he stands at the front and cheers, with a breath between
                    float s = t * 3.4f + w.seed; bool up = Mathf.Repeat(t + w.seed, 5f) < 3f;
                    if (up) Pose(w, "farm_carry", "victory", "idle"); else Pose(w, "farm_dig", "idle");   // with his farm pictures he shows off the basket
                    hop = up ? Mathf.Abs(Mathf.Sin(s)) * 0.1f : 0f;
                }
                else if ((w.goal - w.at).sqrMagnitude > 0.0004f)
                {
                    var way = w.goal - w.at;
                    w.at = Vector3.MoveTowards(w.at, w.goal, dt * 0.55f);
                    if (Mathf.Abs(way.x) > 0.05f) w.turn = way.x > 0f ? 1f : -1f;
                    w.step += dt * 8.5f;
                    hop = Mathf.Abs(Mathf.Sin(w.step)) * 0.05f; lean = Mathf.Sin(w.step) * 3.2f;
                    Pose(w, "farm_carry", "idle");
                    if ((w.goal - w.at).sqrMagnitude <= 0.0004f) w.wait = ready ? 0f : w.todo == 1 ? Random.Range(3f, 5.5f) : Random.Range(1.2f, 2.6f);
                }
                else if (w.wait > 0f)
                {
                    w.wait -= dt;
                    if (w.todo == 1 && !idle)
                    {
                        // bends to the soil and straightens
                        float k = Mathf.Max(0f, Mathf.Sin(t * 4.2f + w.seed));
                        Pose(w, "farm_dig", "idle");
                        squash = k * 0.07f; lean = -k * 6f * w.turn;
                    }
                    else { Pose(w, "farm_dig", "idle"); squash = Mathf.Sin(t * 2f + w.seed) * 0.012f; }
                }
                else
                {
                    // from the path he comes back to the front before going along it, so he never walks through a plant
                    bool inRows = w.at.z > -0.9f;
                    w.goal = ready || inRows ? (inRows && Random.value < 0.4f && !ready ? Walks[Random.Range(3, 5)] : Walks[1]) : Mathf.Abs(w.at.x) > 0.1f ? Walks[1] : Walks[Random.Range(0, Walks.Length)];
                    w.todo = Random.value < 0.65f ? 1 : 0;
                    if ((w.goal - w.at).sqrMagnitude <= 0.0004f && !ready) w.wait = 2f;
                }
                w.root.localPosition = w.at + new Vector3(0f, SoilY, 0f);
                var d = c - w.root.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f) w.pic.rotation = Quaternion.LookRotation(-d) * Quaternion.Euler(6f, 0f, lean);
                float dir = w.set != null && w.set.FacesLeft ? -w.turn : w.turn;
                w.pic.localPosition = new Vector3(0f, hop, 0f);
                w.pic.localScale = new Vector3(dir * (1f + squash * 0.5f), 1f - squash, 1f);
                float far = 1f - hop * 2.5f; w.shadow.localScale = new Vector3(far, 1f, far);
            }
        }
    }

    public static partial class Meshes
    {
        /// <summary>A square standing picture whose feet (ax across, ay up, as shares) are at the origin.</summary>
        public static Mesh FootCard(float side, float ax, float ay)
        {
            var b = new Builder();
            float x0 = -ax * side, y0 = -ay * side;
            int a = b.V(new Vector3(x0, y0, 0), Vector3.back, new Vector2(0, 0), Color.white), c = b.V(new Vector3(x0, y0 + side, 0), Vector3.back, new Vector2(0, 1), Color.white);
            int d = b.V(new Vector3(x0 + side, y0 + side, 0), Vector3.back, new Vector2(1, 1), Color.white), e = b.V(new Vector3(x0 + side, y0, 0), Vector3.back, new Vector2(1, 0), Color.white);
            b.Quad(a, c, d, e);
            return b.Build();
        }
    }
}
