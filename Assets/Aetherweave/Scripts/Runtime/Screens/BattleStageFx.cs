using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Hit, dust, bolt and number effects for the HD-2D battle stage. All 3D effects are soft camera-facing
    /// quads (turned by yaw only, like the fighters) batched into four dynamic meshes, one per look:
    /// dust and halos (soft dot), rings, star flashes and bright cores (drawn last, on top). A batch with nothing
    /// alive is switched off, so an idle stage costs no draw calls. Sized for the stage camera (~31 m away, 30° FOV).
    /// Damage numbers are pooled UI Texts on the hud, projected from the world each Tick.
    /// Everything runs on the dt given to Tick, so battle speed and hit-stop apply.</summary>
    public partial class StageFx
    {
        // ------------------------------------------------------------------ batches
        const int SoftB = 0, RingB = 1, StarB = 2, GlowB = 3, BatchCount = 7;   // and ElemB (BattleStageFxElements), UltBack and UltFront (BattleStageFxUltimate)
        static readonly int[] Capacity = { 320, 24, 40, 150, 320, 24, 80 };   // glow: room for a dissolving enemy's motes
        static readonly int[] Queue = { 3100, 3101, 3102, 3105, 3104, 2995, 3103 };

        struct P
        {
            public int batch;
            public Vector3 pos, vel;
            public float age, life;
            public float size0, size1;      // diameter (m) at birth and at end (ease-out between)
            public float stretch;           // > 0: drawn as a streak along its velocity, length = speed * stretch (+ size)
            public float rot, spin;         // radians, radians a second
            public float gravity, drag;     // m/s², 1/s
            public float fadeIn, fadeOut;   // fractions of life: rise over [0, fadeIn], fall over [fadeOut, 1]
            public float bias;              // drawn this far toward the camera so it reads over the fighter it is on
            public bool oneFrame;           // drawn once then dropped (the bolt's head and streak, rebuilt every Tick)
            public Color col;
            public int cell, frames;        // ElemB: its picture on the sheet, and how many it runs through over its life
            public float aspect, wide;      // height over width (0 = square); a fixed width in metres (0 = its size)
            public float delay;             // waits this long before it appears
            public bool along, flip;        // turned along its velocity; mirrored
            public bool foot;               // pos is its bottom edge: it stands on the ground and grows up
            public Rider on;                // moves along with this fighter
            public float pop;               // reaches its full size this far into its life, with a little overshoot, and stays there
        }

        /// <summary>A fighter's step this frame: what he was given on the move goes with him (Kyle's film, 1 Jan: a stance stayed beside the boss while he hopped home).</summary>
        public class Rider { public Vector3 at, step; }
        public Rider On;   // set while effects that belong to one fighter are made

        class Batch
        {
            public Mesh mesh;
            public GameObject go;
            public Vector3[] verts;
            public Color[] cols;
            public Vector2[] uvs;
            public int used, prevUsed;
            public bool visible;
        }

        class Shot
        {
            public Vector3 from, to;
            public Color col;
            public float age, seconds, emit;
            public int element = -1;
        }

        class Num
        {
            public Text text;
            public Outline outline;
            public RectTransform rt;
            public Vector3 world;
            public Color col;
            public float age, life, lift, driftX;
            public bool big, active;
        }

        readonly Transform world;
        readonly RectTransform hud;
        readonly Batch[] batches = new Batch[BatchCount];
        readonly List<P> parts = new List<P>(256);
        readonly List<Shot> bolts = new List<Shot>();
        readonly List<Num> nums = new List<Num>();
        readonly System.Random rng = new System.Random(7177);
        const int MaxParts = 640;

        [AutoStaticsCleanup] static Texture2D fallbackSoft;

        /// <summary>world: parent for 3D effects. hud: a full-screen RectTransform on the game's UI canvas for the numbers.</summary>
        public StageFx(Transform world, RectTransform hud)
        {
            this.world = world;
            this.hud = hud;
            Texture soft = UI.Soft != null ? (Texture)UI.Soft.texture : null;
            if (soft == null) soft = FallbackSoft();
            Texture ring = UI.Ring != null && UI.Ring.texture != null ? (Texture)UI.Ring.texture : soft;
            Texture star = UI.Star != null && UI.Star.texture != null ? (Texture)UI.Star.texture : soft;
            var shapes = CityTex.Load("fx_elements"); if (shapes != null) shapes.wrapMode = TextureWrapMode.Clamp;
            var great = CityTex.Load("fx_ultimate"); if (great != null) great.wrapMode = TextureWrapMode.Clamp;
            Texture[] tex = { soft, ring, star, soft, shapes != null ? shapes : soft, great != null ? great : soft, great != null ? great : soft };
            string[] names = { "FxSoft", "FxRing", "FxStar", "FxGlow", "FxElements", "FxUltimateBack", "FxUltimate" };
            for (int b = 0; b < BatchCount; b++) batches[b] = MakeBatch(names[b], Capacity[b], RenderKit.Unlit(tex[b], Color.white, Queue[b]));
        }

        Batch MakeBatch(string name, int count, Material mat)
        {
            var bt = new Batch();
            bt.verts = new Vector3[count * 4];
            bt.cols = new Color[count * 4];
            var uvs = new Vector2[count * 4];
            var nrm = new Vector3[count * 4];
            var tris = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                uvs[i * 4] = new Vector2(0f, 0f); uvs[i * 4 + 1] = new Vector2(0f, 1f); uvs[i * 4 + 2] = new Vector2(1f, 1f); uvs[i * 4 + 3] = new Vector2(1f, 0f);
                for (int k = 0; k < 4; k++) nrm[i * 4 + k] = new Vector3(0f, 0f, -1f);
                tris[i * 6] = i * 4; tris[i * 6 + 1] = i * 4 + 1; tris[i * 6 + 2] = i * 4 + 2;
                tris[i * 6 + 3] = i * 4; tris[i * 6 + 4] = i * 4 + 2; tris[i * 6 + 5] = i * 4 + 3;
            }
            bt.mesh = new Mesh();
            bt.mesh.name = name;
            bt.mesh.MarkDynamic();
            bt.mesh.vertices = bt.verts;
            bt.mesh.normals = nrm;
            bt.mesh.uv = uvs; bt.uvs = uvs;
            bt.mesh.colors = bt.cols;
            bt.mesh.triangles = tris;
            bt.mesh.RecalculateBounds();
            bt.go = new GameObject(name);
            bt.go.transform.SetParent(world, false);
            // vertices are written in world space
            bt.go.transform.position = Vector3.zero;
            bt.go.transform.rotation = Quaternion.identity;
            bt.go.AddComponent<MeshFilter>().sharedMesh = bt.mesh;
            var mr = bt.go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            bt.go.SetActive(false);
            return bt;
        }

        static Texture2D FallbackSoft()
        {
            if (fallbackSoft != null) return fallbackSoft;
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 2f);
                    px[y * n + x] = new Color(1f, 1f, 1f, d * d);
                }
            t.SetPixels(px);
            t.wrapMode = TextureWrapMode.Clamp;
            t.Apply();
            fallbackSoft = t;
            return t;
        }

        // ------------------------------------------------------------------ helpers
        float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        void Add(P p)
        {
            if (parts.Count >= MaxParts) return;
            if (On != null && p.on == null) p.on = On;
            parts.Add(p);
        }

        static P Make(int batch, Vector3 pos, Color col, float life, float s0, float s1)
        {
            var p = new P();
            p.batch = batch; p.pos = pos; p.col = col; p.life = Mathf.Max(0.01f, life);
            p.size0 = s0; p.size1 = s1; p.fadeIn = 0f; p.fadeOut = 0.4f;
            return p;
        }

        // ------------------------------------------------------------------ effects
        /// <summary>A ring of soft dust puffs at a take-off or landing. size scales it (1 = an ordinary landing: puffs
        /// about 1 m, spreading to a ring about 3 m wide); heavy = bigger, darker, slower, with a few pebbles.</summary>
        public void Dust(Vector3 groundPos, float size, bool heavy)
        {
            float s = Mathf.Max(0.2f, size) * (heavy ? 1.4f : 1f);
            int n = heavy ? 11 : 7;
            var baseCol = heavy ? new Color(0.60f, 0.50f, 0.40f, 0.50f) : new Color(0.90f, 0.80f, 0.66f, 0.62f);
            float life = heavy ? 0.95f : 0.6f;
            float a0 = R(0f, Mathf.PI * 2f);
            for (int i = 0; i < n; i++)
            {
                float a = a0 + i * Mathf.PI * 2f / n + R(-0.2f, 0.2f);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.6f);
                float sp = R(2.6f, 3.6f) * s;
                var c = baseCol; float shade = R(0.9f, 1.06f); c.r *= shade; c.g *= shade; c.b *= shade;
                var p = Make(SoftB, groundPos + dir * 0.25f * s + new Vector3(0f, 0.35f * s, 0f), c, life * R(0.85f, 1.15f), 0.55f * s, R(1.1f, 1.4f) * s);
                p.vel = dir * sp + new Vector3(0f, R(0.3f, 0.8f) * s, 0f);
                p.drag = heavy ? 4.5f : 5.5f;
                p.gravity = -0.4f;                 // rises a little as it drifts
                p.rot = R(0f, 6.28f); p.spin = R(-1.5f, 1.5f);
                p.fadeIn = 0.08f; p.fadeOut = 0.3f;
                p.bias = 0.2f;
                Add(p);
            }
            // a low, wide puff at the centre so the ring reads as one cloud
            var cp = Make(SoftB, groundPos + new Vector3(0f, 0.3f * s, 0f), new Color(baseCol.r, baseCol.g, baseCol.b, baseCol.a * 0.7f), life * 0.8f, 1.2f * s, 2.4f * s);
            cp.fadeIn = 0.05f; cp.fadeOut = 0.2f; cp.bias = 0.15f;
            Add(cp);
            if (heavy)
            {
                for (int i = 0; i < 5; i++)
                {
                    var p = Make(SoftB, groundPos + new Vector3(R(-0.4f, 0.4f), 0.15f, R(-0.2f, 0.2f)), new Color(0.30f, 0.24f, 0.19f, 1f), R(0.55f, 0.8f), 0.2f, 0.18f);
                    p.vel = new Vector3(R(-3.5f, 3.5f), R(4.5f, 7f), R(-1f, 1f));
                    p.gravity = 22f; p.drag = 0.4f; p.fadeOut = 0.75f; p.bias = 0.3f;
                    Add(p);
                }
            }
        }

        /// <summary>A defeated enemy dissolving (owner, 22 Dec: "Flash, fade to motes"): soft motes in his element colour
        /// rise and drift from his body (height h, width w at feet) and fade over about a second.</summary>
        public void Dissolve(Vector3 feet, float h, float w, Color col)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(18 * h / 2.5f), 12, 34);
            for (int i = 0; i < n; i++)
            {
                var pos = feet + new Vector3(R(-0.5f, 0.5f) * w, R(0.15f, 0.95f) * h, R(-0.2f, 0.2f));
                var c = Color.Lerp(col, Color.white, R(0f, 0.45f)); c.a = 0.95f;
                var p = Make(GlowB, pos, c, R(0.7f, 1.25f), R(0.12f, 0.2f), R(0.04f, 0.08f));
                p.vel = new Vector3(R(-0.6f, 0.6f), R(1.0f, 2.2f), R(-0.3f, 0.3f));
                p.gravity = -0.6f; p.drag = 1.6f; p.fadeIn = 0.06f; p.fadeOut = 0.5f; p.bias = 0.3f;
                Add(p);
            }
        }

        /// <summary>The hit: a white-hot core, a coloured star flash and halo, a short expanding ring and a few sparks in col.
        /// big (crits, weak hits) is about 1.5× larger, longer and throws more sparks.</summary>
        public void Impact(Vector3 pos, Color col, bool big)
        {
            float k = big ? 1.45f : 1f;
            var solid = new Color(col.r, col.g, col.b, 1f);
            var light = Color.Lerp(solid, Color.white, 0.45f);

            var halo = Make(SoftB, pos, new Color(solid.r, solid.g, solid.b, 0.75f), 0.26f * k, 1.6f * k, 3.2f * k);
            halo.fadeOut = 0.15f; halo.bias = 0.6f;
            Add(halo);

            var star = Make(StarB, pos, light, big ? 0.24f : 0.17f, 0.6f * k, 2.6f * k);
            star.rot = R(0f, 6.28f); star.spin = R(-3f, 3f); star.fadeOut = 0.35f; star.bias = 0.7f;
            Add(star);
            if (big)
            {
                var star2 = Make(StarB, pos, new Color(1f, 1f, 1f, 0.85f), 0.2f, 0.4f, 2.0f);
                star2.rot = star.rot + 0.4f; star2.spin = -star.spin; star2.fadeOut = 0.3f; star2.bias = 0.75f;
                Add(star2);
            }

            var core = Make(GlowB, pos, Color.white, 0.12f * k, 1.1f * k, 0.6f * k);
            core.fadeOut = 0.3f; core.bias = 0.8f;
            Add(core);

            var ring = Make(RingB, pos, new Color(light.r, light.g, light.b, 0.95f), 0.28f * k, 0.5f, 2.6f * k);
            ring.fadeOut = 0.25f; ring.bias = 0.6f;
            Add(ring);
            if (big)
            {
                var ring2 = Make(RingB, pos, new Color(solid.r, solid.g, solid.b, 0.8f), 0.4f, 0.3f, 3.8f);
                ring2.fadeIn = 0.2f; ring2.fadeOut = 0.4f; ring2.bias = 0.55f;
                Add(ring2);
            }

            int n = big ? 11 : 6;
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, Mathf.PI * 2f);
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.8f + 0.25f, R(-0.3f, 0.3f));
                var p = Make(GlowB, pos, i % 2 == 0 ? light : new Color(1f, 0.97f, 0.85f, 1f), R(0.22f, 0.38f) * (big ? 1.2f : 1f), 0.16f * k, 0.08f);
                p.vel = dir.normalized * R(8f, 14f) * (big ? 1.2f : 1f);
                p.stretch = 0.045f; p.gravity = 12f; p.drag = 3.5f; p.fadeOut = 0.5f; p.bias = 0.8f;
                Add(p);
            }
        }

        /// <summary>A ranged shot: a glowing streak with a soft bright head travelling from → to over seconds,
        /// leaving a short fading trail of motes.</summary>
        public void Bolt(Vector3 from, Vector3 to, Color col, float seconds)
        {
            var b = new Shot();
            b.from = from; b.to = to; b.col = new Color(col.r, col.g, col.b, 1f);
            b.seconds = Mathf.Max(0.02f, seconds);
            bolts.Add(b);
        }

        /// <summary>A floating number above a fighter: pops in (scale overshoot), rises about 0.8 s, then fades.
        /// Outlined; big (crits) is larger and holds a little longer.</summary>
        public void Number(Vector3 worldPos, string text, Color col, bool big)
        {
            if (hud == null) return;
            Num n = null;
            for (int i = 0; i < nums.Count; i++) if (!nums[i].active && nums[i].text != null) { n = nums[i]; break; }
            if (n == null)
            {
                n = new Num();
                n.text = UI.Text(hud, text, 36, col, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                n.rt = n.text.rectTransform;
                n.rt.anchorMin = n.rt.anchorMax = new Vector2(0.5f, 0.5f);
                n.rt.sizeDelta = new Vector2(480, 90);
                n.outline = n.text.gameObject.AddComponent<Outline>();
                nums.Add(n);
            }
            n.text.text = text;
            n.text.fontSize = UI.PhoneSize(big ? 52 : 36);
            n.outline.effectColor = new Color(0.07f, 0.04f, 0.02f, 0.9f);
            n.outline.effectDistance = big ? new Vector2(3f, -3f) : new Vector2(2f, -2f);
            n.col = col; n.big = big; n.world = worldPos;
            n.age = 0f; n.life = big ? 1.15f : 0.95f;
            n.driftX = R(-18f, 18f);
            // numbers landing on the same fighter at about the same time stack upward instead of overlapping
            int stack = 0; float under = 0f;
            for (int i = 0; i < nums.Count; i++)
            {
                var o = nums[i];
                if (o == n || !o.active || (o.world - worldPos).sqrMagnitude >= 1.5f * 1.5f) continue;
                if (o.age <= 0.35f) stack++; else if (o.life - o.age > 0.15f) under = Mathf.Min(under, o.lift - (big || o.big ? 56f : 44f));   // one already up there: this one stops below it
            }
            n.lift = stack > 0 ? stack * (big ? 62f : 46f) : Mathf.Max(under, -88f);
            n.active = true;
            n.rt.SetAsLastSibling();
            n.rt.gameObject.SetActive(false);   // shown on the next Tick, once it has a screen position
        }

        // ------------------------------------------------------------------ per frame
        /// <summary>Animates everything by dt, turns the quads toward cam (by yaw) and places the numbers on the hud.</summary>
        public void Tick(float dt, Camera cam)
        {
            if (dt < 0f) dt = 0f;
            Vector3 eye = cam != null ? cam.transform.position : new Vector3(0f, 7f, -30f);

            TickBolts(dt); TickDecks(dt);

            for (int b = 0; b < BatchCount; b++) batches[b].used = 0;
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i];
                if (p.oneFrame) { Draw(ref p, eye); parts[i] = parts[parts.Count - 1]; parts.RemoveAt(parts.Count - 1); continue; }
                if (p.on != null) p.pos += p.on.step;
                if (p.delay > 0f) { p.delay -= dt; parts[i] = p; continue; }
                p.age += dt;
                if (p.age >= p.life) { parts[i] = parts[parts.Count - 1]; parts.RemoveAt(parts.Count - 1); continue; }
                p.vel.y -= p.gravity * dt;
                if (p.drag > 0f) p.vel *= 1f / (1f + p.drag * dt);
                p.pos += p.vel * dt;
                if (p.gravity > 1f && p.pos.y < 0.05f) { p.pos.y = 0.05f; p.vel.y = Mathf.Abs(p.vel.y) * 0.3f; p.vel.x *= 0.5f; p.vel.z *= 0.5f; }
                parts[i] = p;
                Draw(ref p, eye);
            }
            for (int b = 0; b < BatchCount; b++) Flush(batches[b]);

            TickNumbers(dt, cam);
        }

        void TickBolts(float dt)
        {
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                var b = bolts[i];
                b.age += dt;
                float k = Mathf.Clamp01(b.age / b.seconds);
                if (Fly(b, k, dt)) { if (k >= 1f) bolts.RemoveAt(i); continue; }
                var head = Vector3.Lerp(b.from, b.to, k);
                var light = Color.Lerp(b.col, Color.white, 0.5f);
                // trail motes, about one every 0.35 m travelled
                float dist = (b.to - b.from).magnitude;
                b.emit += dist * Mathf.Min(dt, b.seconds) / b.seconds;
                while (b.emit > 0.35f && k < 1f)
                {
                    b.emit -= 0.35f;
                    var m = Make(SoftB, head + new Vector3(R(-0.08f, 0.08f), R(-0.08f, 0.08f), 0f), new Color(b.col.r, b.col.g, b.col.b, 0.7f), R(0.22f, 0.32f), 0.7f, 0.15f);
                    m.vel = new Vector3(0f, R(0.2f, 0.6f), 0f); m.fadeOut = 0.1f; m.bias = 0.5f;
                    Add(m);
                }
                if (k >= 1f) { bolts.RemoveAt(i); continue; }
                // these live one frame: the streak, the halo and the core of the head
                float len = Mathf.Min(2.6f, dist * k);
                var dir = dist > 0.001f ? (b.to - b.from) / dist : Vector3.right;
                var tail = head - dir * len;
                var streak = Make(GlowB, (head + tail) * 0.5f, new Color(light.r, light.g, light.b, 0.85f), 1f, 0.32f, 0.32f);
                streak.vel = dir * 0.0001f; streak.stretch = -len;   // negative stretch = fixed length (m)
                streak.fadeOut = 1f; streak.bias = 0.55f; streak.oneFrame = true;
                Add(streak);
                float pulse = 1f + 0.12f * Mathf.Sin(b.age * 40f);
                var halo = Make(SoftB, head, new Color(b.col.r, b.col.g, b.col.b, 0.85f), 1f, 1.3f * pulse, 1.3f * pulse);
                halo.fadeOut = 1f; halo.bias = 0.6f; halo.oneFrame = true;
                Add(halo);
                var core = Make(GlowB, head, Color.white, 1f, 0.55f, 0.55f);
                core.fadeOut = 1f; core.bias = 0.65f; core.oneFrame = true;
                Add(core);
            }
        }

        void Draw(ref P p, Vector3 eye)
        {
            var bt = batches[p.batch];
            int cap = bt.verts.Length / 4;
            if (bt.used >= cap) return;
            float t = p.age / p.life;
            float e = 1f - (1f - t) * (1f - t);
            if (p.pop > 0f) { float q = Mathf.Clamp01(t / p.pop) - 1f; e = 1f + 2.2f * q * q * q + 1.2f * q * q; }
            float size = Mathf.LerpUnclamped(p.size0, p.size1, e);
            float a = 1f;
            if (p.fadeIn > 0f && t < p.fadeIn) a = t / p.fadeIn;
            if (p.fadeOut < 1f && t > p.fadeOut) a *= 1f - (t - p.fadeOut) / (1f - p.fadeOut);
            a = Mathf.Clamp01(a);
            var c = p.col; c.a *= a * a * (3f - 2f * a);

            var right = YawRight(p.pos, eye);
            var up = Vector3.up;
            var toEye = eye - p.pos;
            var centre = p.pos + (toEye.sqrMagnitude > 0.01f ? toEye.normalized * p.bias : Vector3.zero);

            float hw = size * 0.5f, hh = size * 0.5f, rot = p.rot + p.spin * p.age;
            if (p.stretch != 0f)
            {
                float vx = Vector3.Dot(p.vel, right), vy = Vector3.Dot(p.vel, up);
                rot = Mathf.Atan2(vy, vx);
                float len = p.stretch > 0f ? Mathf.Sqrt(vx * vx + vy * vy) * p.stretch : -p.stretch;
                hw = (len + size) * 0.5f;
            }
            else if (p.along) rot += Mathf.Atan2(Vector3.Dot(p.vel, up), Vector3.Dot(p.vel, right));
            if (p.aspect > 0f) hh *= p.aspect;
            if (p.wide > 0f) hw = p.wide * 0.5f;
            float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
            var ax = (right * cs + up * sn) * hw;
            var ay = (right * -sn + up * cs) * hh; if (p.foot) centre += ay;
            int v = bt.used * 4;
            bt.verts[v] = centre - ax - ay; bt.verts[v + 1] = centre - ax + ay; bt.verts[v + 2] = centre + ax + ay; bt.verts[v + 3] = centre + ax - ay;
            bt.cols[v] = c; bt.cols[v + 1] = c; bt.cols[v + 2] = c; bt.cols[v + 3] = c;
            if (p.batch >= UltBack)
            {
                const float edge = 0.002f; float u0 = (p.cell % 4) * 0.25f + edge, u1 = u0 + 0.25f - 2f * edge, v0 = 0.75f - (p.cell / 4) * 0.25f + edge, v1 = v0 + 0.25f - 2f * edge; if (p.flip) { float q = u0; u0 = u1; u1 = q; }
                bt.uvs[v] = new Vector2(u0, v0); bt.uvs[v + 1] = new Vector2(u0, v1); bt.uvs[v + 2] = new Vector2(u1, v1); bt.uvs[v + 3] = new Vector2(u1, v0);
            }
            else if (p.batch == ElemB)
            {
                int cell = p.cell + (p.frames > 1 ? Mathf.Min(p.frames - 1, (int)(t * p.frames)) : 0); const float pad = 0.004f;
                float u0 = (cell % 4 + cell / 32 * 4) * 0.125f + pad * 0.5f, u1 = u0 + 0.125f - pad, v0 = 0.875f - (cell % 32 / 4) * 0.125f + pad * 0.5f, v1 = v0 + 0.125f - pad; if (p.flip) { float q = u0; u0 = u1; u1 = q; }
                bt.uvs[v] = new Vector2(u0, v0); bt.uvs[v + 1] = new Vector2(u0, v1); bt.uvs[v + 2] = new Vector2(u1, v1); bt.uvs[v + 3] = new Vector2(u1, v0);
            }
            bt.used++;
        }

        static Vector3 YawRight(Vector3 p, Vector3 eye)
        {
            var d = p - eye; d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return Vector3.right;
            d = d.normalized;
            return new Vector3(d.z, 0f, -d.x);
        }

        void Flush(Batch bt)
        {
            if (bt.used == 0 && bt.prevUsed == 0)
            {
                if (bt.visible) { bt.go.SetActive(false); bt.visible = false; }
                return;
            }
            // collapse the quads used last frame but not this one onto a used point (keeps the bounds tight)
            var anchor = bt.used > 0 ? bt.verts[0] : Vector3.zero;
            for (int i = bt.used * 4; i < bt.prevUsed * 4; i++) { bt.verts[i] = anchor; bt.cols[i] = new Color(0f, 0f, 0f, 0f); }
            bt.prevUsed = bt.used;
            bt.mesh.vertices = bt.verts;
            bt.mesh.colors = bt.cols;
            if (bt == batches[ElemB] || bt == batches[UltBack] || bt == batches[UltFront]) bt.mesh.uv = bt.uvs;
            bt.mesh.RecalculateBounds();
            bool show = bt.used > 0;
            if (show != bt.visible) { bt.go.SetActive(show); bt.visible = show; }
        }

        void TickNumbers(float dt, Camera cam)
        {
            for (int i = 0; i < nums.Count; i++)
            {
                var n = nums[i];
                if (!n.active) continue;
                if (n.text == null) { n.active = false; continue; }
                n.age += dt;
                if (n.age >= n.life || cam == null) { n.active = false; n.rt.gameObject.SetActive(false); continue; }
                var sp = cam.WorldToScreenPoint(n.world);
                Vector2 local;
                // the game's canvas is Screen Space - Overlay (GameRoot), so no camera here
                if (sp.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, new Vector2(sp.x, sp.y), null, out local))
                {
                    n.rt.gameObject.SetActive(false);
                    continue;
                }
                if (local.x > 0f) local.y = Mathf.Min(local.y, hud.rect.height * 0.5f - 375f);   // a tall boss: his words and numbers stop below his long bar
                float t = n.age;
                // pop: 0.45 -> 1.25 in 0.08 s, settle to 1 by 0.2 s
                float s = t < 0.08f ? Mathf.Lerp(0.45f, n.big ? 1.32f : 1.22f, t / 0.08f)
                        : t < 0.2f ? Mathf.Lerp(n.big ? 1.32f : 1.22f, 1f, (t - 0.08f) / 0.12f) : 1f;
                float rise = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.8f), 3f);
                float fadeFrom = n.life - 0.3f;
                float alpha = t > fadeFrom ? 1f - (t - fadeFrom) / 0.3f : 1f;
                n.rt.anchoredPosition = local + new Vector2(n.driftX * rise, n.lift + 95f * rise);
                n.rt.localScale = new Vector3(s, s, 1f);
                n.text.color = new Color(n.col.r, n.col.g, n.col.b, n.col.a * alpha);
                var oc = n.outline.effectColor; oc.a = 0.9f * alpha; n.outline.effectColor = oc;
                if (!n.rt.gameObject.activeSelf) n.rt.gameObject.SetActive(true);
            }
        }

        /// <summary>Removes every effect and number (wave change, closing). The meshes are kept and hidden.</summary>
        public void Clear()
        {
            parts.Clear();
            bolts.Clear(); decks.Clear();
            for (int b = 0; b < BatchCount; b++)
            {
                var bt = batches[b];
                if (bt == null || bt.mesh == null) continue;
                for (int i = 0; i < bt.verts.Length; i++) { bt.verts[i] = Vector3.zero; bt.cols[i] = new Color(0f, 0f, 0f, 0f); }
                bt.used = bt.prevUsed = 0;
                bt.mesh.vertices = bt.verts;
                bt.mesh.colors = bt.cols;
                bt.mesh.RecalculateBounds();
                if (bt.go != null) bt.go.SetActive(false);
                bt.visible = false;
            }
            for (int i = 0; i < nums.Count; i++) if (nums[i].text != null) Object.Destroy(nums[i].text.gameObject);
            nums.Clear();
        }
    }
}
