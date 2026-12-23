using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Battle Simulation Prototype: the first step toward 3D battles. A round temple arena (stone floor, carved wall,
    /// pillars with torches, a sunset sky dome and distant mountains) built from code, with standing cards as
    /// placeholders for 3D models: your current team on one side, the monsters of stage 1-4 on the other.
    /// It runs on the same BattleEngine as the real battles, so the rules match, but it is a separate screen:
    /// no stamina, no rewards, nothing saved. Drag on empty space to orbit the camera, pinch or scroll to zoom,
    /// tap an enemy card to target it.
    /// </summary>
    public partial class Battle3DScreen : GameScreen
    {
        // owner, 21 Dec: real fights (campaign, events, towers, Depths, trials) run here too, unless Settings > Battle
        // view is 2D. A real fight has an outcome (rewards, results, Leave/Retry, shared with the 2D BattleScreen), its
        // chapter's map, and the ultimate videos; the prototype (Home's button) has none of these.
        readonly BattleOutcome outcome;
        UltimateShow ults;
        ProtoMap realMap;
        bool Real { get { return outcome != null; } }
        public Battle3DScreen() { }
        public Battle3DScreen(BattleRequest r) { outcome = new BattleOutcome(r); }

        /// <summary>Escape and Android's Back: a real fight asks to retreat (none in the tutorial's opening battle);
        /// the prototype goes Home. 1-4 pick the moves.</summary>
        public override void OnKey(KeyCode k)
        {
            if (k == KeyCode.Escape)
            {
                if (ended) return;
                if (!Real) GameRoot.I.Navigate(ScreenId.Home);
                else if (!outcome.StoryOpeningBattle) outcome.AskRetreat();
                return;
            }
            if (k == KeyCode.Alpha1) Choose(0);
            if (k == KeyCode.Alpha2) Choose(1);
            if (k == KeyCode.Alpha3) Choose(2);
            if (k == KeyCode.Alpha4) Choose(3);
        }

        /// <summary>The map a real fight takes place on: its chapter's (owner's pick), the Root Hollow for the Depths,
        /// the summit for towers, the jungle temple for events, the Sun Temple for banner trials.</summary>
        static ProtoMap MapFor(BattleOutcome o)
        {
            ProtoMaps.Reload();
            string id = o.IsTrial ? "temple" : o.IsDungeon ? "ch4" : o.IsTower ? "summit" : o.IsEvent ? "jungle"
                      : o.Stage != null && o.Stage.chapter >= 0 && o.Stage.chapter < 5 ? "ch" + (o.Stage.chapter + 1) : "temple";
            var m = ProtoMaps.Get(id);
            return m ?? ProtoMaps.Current;
        }

        /// <summary>Real fights use the 3D battle unless Settings > Battle view is 2D, or it's the tutorial's coached
        /// first fight (its lessons point at the 2D battle's buttons).</summary>
        public static bool Use3D(BattleRequest r)
        {
            if (!Settings.Battle3D || r == null || r.stage == null) return false;
            return true;   // owner, 21 Dec: the coached first fight is 3D too (Battle3DScreen coaches it)
        }
        public override bool ShowTopBar { get { return false; } }
        /// <summary>A 3D screen keeps itself up to date: a redraw (RefreshScreen) would build a second world over the first.</summary>
        public override void Rebuild() { }
        public override MusicTrack Music { get { return MusicTrack.Battle; } }

        const float ArenaRadius = 13f, WallRadius = 15f, WallHeight = 5f;
        AudioClip mapMusic;
        public override AudioClip MusicClip { get { return mapMusic; } }

        StageData stage;
        BattleEngine eng;
        BattleConfig Cfg { get { return Game.DB.battle; } }

        // the 3D world and what it borrowed from the scene (given back on close)
        GameObject world;
        Camera cam;
        Vector3 camPos; Quaternion camRot; float camFov, camNear, camFar; CameraClearFlags camClear; Color camBg; bool camOrtho;
        Light sceneLight; float sceneLightIntensity; Color ambient; bool fog; Color fogColor; FogMode fogMode; float fogStart, fogEnd;
        Material matCard, matGlow;
        readonly List<Transform> flames = new List<Transform>();

        // the camera orbit
        float yaw, pitch = 24f, dist = 15f;
        const float DefaultYaw = 0f, DefaultPitch = 24f, DefaultDist = 15f;
        Vector3 focus = new Vector3(0, 1.3f, 0.5f);
        bool dragging, dragMoved, longFired; Vector2 dragStart, dragLast; int dragFinger = -1; float pinchLast, pressStart;
        float shake;

        // units
        class View
        {
            public BattleUnit unit;
            public Transform pivot, card;
            public Renderer art, frame;
            public Vector3 home;
            public float hurt, lunge, die = -1f, bobSeed;
            public Vector3 lungeTo;
            public RectTransform hud;
            public Image hpFill, shieldFill, energyFill;
            public Text nameText;
            public Image ring;
            public Transform aura;          // the gold glow behind a hero whose Ultimate is ready
            public Renderer auraR;
            public float punch;             // a hit makes the card jump a little bigger
            public float rise = 1f;         // 0 to 1 while a new enemy rises out of the floor
            public Transform emblem;        // the element mark floating above the card
            public Renderer shieldR, enrageR; // status auras: blue shimmer, red heat
            public float poisonTick, shockTick, sealTick, burnTick, wardTick;
            public float lift;              // victory: the card rises and glows
            public Rect artUV; public float artW, artH, artY0, artX;   // the portrait's place, for shattering
            public Image ghost;             // preview: the slice of HP the chosen action would take
            public Text pvText;             // preview: the damage number, WEAK, KO
            public Renderer mark;           // preview: a ring on the floor under everyone the action touches
            public Renderer glint;          // idle life: a glint that sweeps across the card now and then
            public float glintNext, glintT = -1f, cardW;
            public Renderer rimR;           // the soft element-coloured rim behind the card
            public Mesh artMesh;            // parallax: the portrait's UVs slide a little behind the frame window
            public int rarity;              // heroes: 3/4/5 (the frame's shimmer); 0 for enemies
            public Color rimBase;
        }

        // ---------- effects: auras and the Ultimate close-up ----------

        class Fx { public Transform t; public Renderer r; public Light light; public float age, life; public System.Action<Fx, float> step; }
        readonly List<Fx> effects = new List<Fx>();
        View focusOn;                       // the Ultimate close-up: the camera turns to this hero
        float focusBlend;                   // 0 = the player's own view, 1 = the close-up
        Vector3 focusPoint; float focusYaw, focusPitch = 10f, focusDist = 6.5f;
        bool FocusActive { get { return focusOn != null || sweepT >= 0f || victoryT >= 0f; } }
        float victoryT = -1f;               // the victory turn around the team
        int comboCount;                     // hits landed by the current action

        Renderer Glow(string name, Color c, float w, float h, int queue, Transform parent)
        {
            var go = Piece(name, Meshes.Quad(w, h, 0.5f), Unlit(UI.Soft != null ? UI.Soft.texture : null, c, queue), parent);
            return go.GetComponent<MeshRenderer>();
        }

        /// <summary>The Ultimate's aura: an element-coloured flare behind the card, a ring rolling out across the floor
        /// and a column of light rising from it.</summary>
        void CastAura(View v, Color? tint = null)
        {
            if (v == null || world == null) return;
            var col = tint ?? ElementInfo.Color(v.unit.element);
            // a burst of coloured light that washes the floor and walls around the caster
            FlashLight(v.pivot.position + new Vector3(0, 2.2f, 0), col, 3.2f, 13f, 1.5f);
            float sc = v.unit.isBoss ? 1.45f : 1f;
            // the flare behind the card (faces the camera with the card)
            var flare = Glow("UltFlare", new Color(col.r, col.g, col.b, 0.9f), 4.2f * sc, 5.2f * sc, 2998, v.card);
            flare.transform.localPosition = new Vector3(0, 1.2f * sc, 0.3f);
            effects.Add(new Fx { t = flare.transform, r = flare, life = 1.6f, step = (f, k) =>
            {
                float s = 0.6f + 0.7f * Mathf.Sin(Mathf.Min(1f, k * 2.2f) * Mathf.PI * 0.5f);
                f.t.localScale = new Vector3(s, s, 1);
                var c = f.r.material.color; c.a = 0.9f * (k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f); f.r.material.color = c;
            } });
            // the floor ring rolling outward
            var ring = Piece("UltRing", Meshes.Annulus(0.8f, 1.15f, 48, 1f), Unlit(null, new Color(col.r, col.g, col.b, 0.9f), 2006), world.transform);
            ring.transform.position = v.pivot.position + new Vector3(0, 0.07f, 0);
            var rr = ring.GetComponent<MeshRenderer>();
            effects.Add(new Fx { t = ring.transform, r = rr, life = 1.1f, step = (f, k) =>
            {
                float s = 1f + k * 4.5f; f.t.localScale = new Vector3(s, 1, s);
                var c = f.r.material.color; c.a = 0.9f * (1f - k); f.r.material.color = c;
            } });
            // the column of light
            var pillar = Glow("UltPillar", new Color(Mathf.Lerp(col.r, 1f, 0.5f), Mathf.Lerp(col.g, 1f, 0.5f), Mathf.Lerp(col.b, 1f, 0.5f), 0.8f), 1.6f * sc, 9f, 2997, world.transform);
            pillar.transform.position = v.pivot.position + new Vector3(0, 4.5f, 0);
            effects.Add(new Fx { t = pillar.transform, r = pillar, life = 1.3f, step = (f, k) =>
            {
                var to = f.t.position - cam.transform.position; to.y = 0;
                if (to.sqrMagnitude > 0.001f) f.t.rotation = Quaternion.LookRotation(to);
                f.t.localScale = new Vector3(0.4f + k * 1.2f, Mathf.Min(1f, k * 4f), 1);
                var c = f.r.material.color; c.a = 0.8f * (k < 0.5f ? 1f : 1f - (k - 0.5f) / 0.5f); f.r.material.color = c;
            } });
            // sparks rising around the card
            for (int i = 0; i < 10; i++)
            {
                var sp = Glow("UltSpark", new Color(Mathf.Lerp(col.r, 1f, 0.6f), Mathf.Lerp(col.g, 1f, 0.6f), Mathf.Lerp(col.b, 1f, 0.6f), 1f), 0.35f, 0.35f, 2999, world.transform);
                float a = i * Mathf.PI * 2f / 10f + Random.value * 0.4f, rad = 0.9f + Random.value * 0.8f;
                var start = v.pivot.position + new Vector3(Mathf.Cos(a) * rad, 0.2f + Random.value * 0.6f, Mathf.Sin(a) * rad);
                float rise = 2.5f + Random.value * 2.5f, delay = Random.value * 0.4f;
                effects.Add(new Fx { t = sp.transform, r = sp, life = 1.4f, step = (f, k) =>
                {
                    float kk = Mathf.Clamp01((k * 1.4f - delay) / 1f);
                    f.t.position = start + new Vector3(0, rise * kk, 0);
                    f.t.rotation = Quaternion.LookRotation(f.t.position - cam.transform.position);
                    var c = f.r.material.color; c.a = kk <= 0 ? 0 : 1f - kk; f.r.material.color = c;
                } });
            }
        }

        /// <summary>A shield or guard: a pale bubble swells around the card and a ring settles on the floor.</summary>
        void Ward(View v, Color col)
        {
            if (v == null || world == null) return;
            float sc = v.unit.isBoss ? 1.45f : 1f;
            var bub = Glow("Ward", new Color(col.r, col.g, col.b, 0.7f), 3.4f * sc, 3.8f * sc, 2999, v.card);
            bub.transform.localPosition = new Vector3(0, 1.15f * sc, -0.25f);
            effects.Add(new Fx { t = bub.transform, r = bub, life = 0.9f, step = (f, k) =>
            {
                float s = k < 0.3f ? 0.6f + k / 0.3f * 0.5f : 1.1f - (k - 0.3f) * 0.15f; f.t.localScale = new Vector3(s, s, 1);
                var c = f.r.material.color; c.a = 0.7f * (k < 0.3f ? 1f : 1f - (k - 0.3f) / 0.7f); f.r.material.color = c;
            } });
            var ring = Piece("WardRing", Meshes.Annulus(1.2f * sc, 1.42f * sc, 48, 1f), Unlit(null, new Color(col.r, col.g, col.b, 0.85f), 2006), world.transform);
            ring.transform.position = v.pivot.position + new Vector3(0, 0.07f, 0);
            var rr = ring.GetComponent<MeshRenderer>();
            effects.Add(new Fx { t = ring.transform, r = rr, life = 0.8f, step = (f, k) =>
            {
                float s = 1.5f - 0.5f * Mathf.Min(1f, k * 2.5f); f.t.localScale = new Vector3(s, 1, s);
                var c = f.r.material.color; c.a = 0.85f * (1f - k); f.r.material.color = c;
            } });
            FlashLight(Chest(v), col, 1.2f, 5f, 0.5f);
        }

        /// <summary>A buff (motes rise) or a debuff (motes sink), in green or red.</summary>
        void Motes(View v, Color col, bool up)
        {
            if (v == null || world == null) return;
            var at = v.pivot.position;
            for (int i = 0; i < 8; i++)
            {
                var m = Glow("Mote", col, 0.32f, 0.32f, 2999, world.transform);
                float a = i * Mathf.PI * 2f / 8f + Random.value * 0.5f, rad = 0.7f + Random.value * 0.6f, delay = Random.value * 0.3f;
                var p0 = at + new Vector3(Mathf.Cos(a) * rad, up ? 0.2f : 2.8f, Mathf.Sin(a) * rad);
                var d = new Vector3(0, up ? 2.6f : -2.4f, 0);
                effects.Add(new Fx { t = m.transform, r = m, life = 0.9f, step = (f, k) =>
                {
                    float kk = Mathf.Clamp01((k - delay) / (1f - delay));
                    f.t.position = p0 + d * kk;
                    f.t.rotation = Quaternion.LookRotation(f.t.position - cam.transform.position);
                    var c = f.r.material.color; c.a = kk <= 0f ? 0f : Mathf.Sin(kk * Mathf.PI); f.r.material.color = c;
                } });
            }
        }

        bool RealShadows { get { return ProtoSettings.Quality >= 1 && !Settings.BatterySaver; } }

        /// <summary>How a card is lit: a base for the time of day plus every torch and spell flash nearby
        /// (their colour, fading with distance). Capped so cards never wash out.</summary>
        Color CardLight(View v)
        {
            float b = timeOfDay == ProtoTime.Noon ? 1f : timeOfDay == ProtoTime.Dusk ? 0.93f : 0.82f;
            Color c = new Color(b, b, b, 1f);
            var p = v.pivot.position + new Vector3(0, 1.2f, 0);
            foreach (var l in braziers) AddLight(ref c, l, p, 0.28f);
            foreach (var f in effects) if (f.light != null) AddLight(ref c, f.light, p, 0.22f);
            return new Color(Mathf.Min(c.r, 1f), Mathf.Min(c.g, 1f), Mathf.Min(c.b, 1f), 1f);
        }

        static void AddLight(ref Color c, Light l, Vector3 p, float k)
        {
            if (l == null || !l.isActiveAndEnabled || l.intensity <= 0f) return;
            float d = Vector3.Distance(l.transform.position, p);
            if (d >= l.range) return;
            float f = 1f - d / l.range; f *= f * l.intensity * k;
            // warm light lifts its own colour more than the others
            c.r += l.color.r * f; c.g += l.color.g * f; c.b += l.color.b * f;
        }

        static readonly Vector2[] uvTmp = new Vector2[4];
        /// <summary>The portrait sits a little "behind" the frame: as the card sways or the camera moves, it slides
        /// slightly inside the window, like looking into a box.</summary>
        void Parallax(View v)
        {
            if (v.artMesh == null || cam == null) return;
            var local = v.card.InverseTransformDirection(cam.transform.position - v.card.position).normalized;
            const float zoom = 0.93f, depth = 0.05f;
            var r = v.artUV;
            float cw = r.width * zoom, ch = r.height * zoom;
            float cx = r.x + r.width * 0.5f + Mathf.Clamp(-local.x, -1f, 1f) * depth * r.width;
            float cy = r.y + r.height * 0.5f + Mathf.Clamp(-(local.y - 0.35f), -1f, 1f) * depth * r.height;
            cx = Mathf.Clamp(cx, r.x + cw * 0.5f, r.xMax - cw * 0.5f); cy = Mathf.Clamp(cy, r.y + ch * 0.5f, r.yMax - ch * 0.5f);
            float u0 = cx - cw * 0.5f, u1 = cx + cw * 0.5f, v0 = cy - ch * 0.5f, v1 = cy + ch * 0.5f;
            uvTmp[0] = new Vector2(u0, v0); uvTmp[1] = new Vector2(u0, v1); uvTmp[2] = new Vector2(u1, v1); uvTmp[3] = new Vector2(u1, v0);
            v.artMesh.uv = uvTmp;
        }

        /// <summary>A short-lived point light: rises fast, then fades.</summary>
        void FlashLight(Vector3 at, Color col, float intensity, float range, float life)
        {
            var go = new GameObject("FlashLight");
            go.transform.SetParent(world.transform, false);
            go.transform.position = at;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = col; l.range = range; l.intensity = 0f;
            effects.Add(new Fx { t = go.transform, light = l, life = life, step = (f, k) => { f.light.intensity = intensity * (k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f); } });
        }

        /// <summary>A hit: a burst of the attacker's element colour on the target, a ring of shards, the card jumps.</summary>
        void HitBurst(View tv, Color col, bool big)
        {
            if (tv == null || world == null) return;
            tv.punch = big ? 1.4f : 1f;
            var b = Glow("HitBurst", new Color(Mathf.Lerp(col.r, 1f, 0.35f), Mathf.Lerp(col.g, 1f, 0.35f), Mathf.Lerp(col.b, 1f, 0.35f), 1f), 2.4f, 2.4f, 3002, world.transform);
            var at = tv.pivot.position + new Vector3(0, 1.3f * (tv.unit.isBoss ? 1.45f : 1f), 0);
            b.transform.position = at;
            effects.Add(new Fx { t = b.transform, r = b, life = 0.4f, step = (f, k) =>
            {
                f.t.rotation = Quaternion.LookRotation(f.t.position - cam.transform.position);
                float sc = (big ? 1.6f : 1f) * (0.4f + 1.2f * k); f.t.localScale = new Vector3(sc, sc, 1);
                var c = f.r.material.color; c.a = 1f - k; f.r.material.color = c;
            } });
            for (int i = 0; i < (big ? 10 : 6); i++)
            {
                var sh = Glow("Shard", col, 0.3f, 0.3f, 3003, world.transform);
                var dir = new Vector3(Random.Range(-1f, 1f), Random.Range(-0.2f, 1f), Random.Range(-1f, 1f)).normalized * Random.Range(1.2f, 2.6f);
                effects.Add(new Fx { t = sh.transform, r = sh, life = 0.5f, step = (f, k) =>
                {
                    f.t.position = at + dir * k + new Vector3(0, -1.5f * k * k, 0);
                    f.t.rotation = Quaternion.LookRotation(f.t.position - cam.transform.position);
                    var c = f.r.material.color; c.a = 1f - k; f.r.material.color = c;
                } });
            }
            FlashLight(at, col, big ? 2.4f : 1.4f, 6f, 0.35f);
        }

        static bool IsRanged(BattleUnit u)
        {
            switch (u.cls)
            {
                case Role.DPS: case Role.Tank: case Role.Vanguard: return false;
                default: return true;
            }
        }

        static Vector3 Chest(View v) { return v.pivot.position + new Vector3(0, 1.3f * (v.unit.isBoss ? 1.45f : 1f), 0); }

        /// <summary>A ranged attack: a glowing bolt of the attacker's element flies in a low arc to the target.</summary>
        void Bolt(View from, View to, float time)
        {
            var col = ElementInfo.Color(from.unit.element);
            var a = Chest(from); var b = Chest(to);
            var core = Glow("Bolt", Color.Lerp(col, Color.white, 0.45f), 0.9f, 0.9f, 3005, world.transform);
            effects.Add(new Fx { t = core.transform, r = core, life = time, step = (f, k) =>
            {
                f.t.position = Vector3.Lerp(a, b, k) + new Vector3(0, Mathf.Sin(k * Mathf.PI) * 1.2f, 0);
                f.t.rotation = Quaternion.LookRotation(f.t.position - cam.transform.position);
            } });
            // a trail of fading sparks behind it
            for (int i = 1; i <= 6; i++)
            {
                float lag = i * 0.045f;
                var tr = Glow("BoltTrail", col, 0.7f - i * 0.08f, 0.7f - i * 0.08f, 3004, world.transform);
                effects.Add(new Fx { t = tr.transform, r = tr, life = time + lag, step = (f, k) =>
                {
                    float kk = Mathf.Clamp01((k * (time + lag) - lag) / time);
                    f.t.position = Vector3.Lerp(a, b, kk) + new Vector3(0, Mathf.Sin(kk * Mathf.PI) * 1.2f, 0);
                    f.t.rotation = Quaternion.LookRotation(f.t.position - cam.transform.position);
                    var c = f.r.material.color; c.a = kk <= 0f ? 0f : 0.8f * (1f - i / 7f); f.r.material.color = c;
                } });
            }
            var glow = new GameObject("BoltLight"); glow.transform.SetParent(world.transform, false);
            var l = glow.AddComponent<Light>(); l.type = LightType.Point; l.color = col; l.range = 5f; l.intensity = 1.6f;
            effects.Add(new Fx { t = glow.transform, light = l, life = time, step = (f, k) => { f.t.position = Vector3.Lerp(a, b, k) + new Vector3(0, Mathf.Sin(k * Mathf.PI) * 1.2f, 0); } });
        }

        /// <summary>A melee hit: a bright diagonal slash streak across the target card.</summary>
        void Slash(View tv, Color col, bool big)
        {
            var at = Chest(tv);
            float dir = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < (big ? 2 : 1); i++)
            {
                var sl = Glow("Slash", Color.Lerp(col, Color.white, 0.6f), 3.4f, 0.32f, 3006, world.transform);
                float ang = dir * (35f + i * 60f) + Random.Range(-8f, 8f);
                float delay = i * 0.08f;
                effects.Add(new Fx { t = sl.transform, r = sl, life = 0.32f + delay, step = (f, k) =>
                {
                    float kk = Mathf.Clamp01((k * (0.32f + delay) - delay) / 0.32f);
                    f.t.position = at;
                    f.t.rotation = Quaternion.LookRotation(at - cam.transform.position) * Quaternion.Euler(0, 0, ang);
                    f.t.localScale = new Vector3(Mathf.Min(1f, kk * 3f) * (big ? 1.25f : 1f), 1f - 0.6f * kk, 1f);
                    var c = f.r.material.color; c.a = kk <= 0f ? 0f : 1f - kk * kk; f.r.material.color = c;
                } });
            }
        }

        /// <summary>A heal: a soft beam from the healer to the ally, with rising green motes.</summary>
        void HealBeam(View from, View to)
        {
            var a = Chest(from); var b = Chest(to);
            var mid = (a + b) * 0.5f; float len = (b - a).magnitude;
            var beam = Glow("HealBeam", new Color(0.55f, 1f, 0.6f, 0.8f), 0.6f, Mathf.Max(0.5f, len), 3003, world.transform);
            effects.Add(new Fx { t = beam.transform, r = beam, life = 0.6f, step = (f, k) =>
            {
                f.t.position = mid;
                // stand the beam along the line between the two cards, facing the camera
                var along = (b - a).normalized; var toCam = (cam.transform.position - mid).normalized;
                var side = Vector3.Cross(along, toCam);
                f.t.rotation = Quaternion.LookRotation(-Vector3.Cross(side, along), along);
                f.t.localScale = new Vector3(1f - 0.5f * k, Mathf.Min(1f, k * 4f), 1f);
                var c = f.r.material.color; c.a = 0.8f * (1f - k); f.r.material.color = c;
            } });
            for (int i = 0; i < 6; i++) Mote(to, new Color(0.55f, 1f, 0.6f, 1f), 0.28f, 1.6f);
        }

        /// <summary>A defeated card breaks into glowing shards that tumble apart and fade.</summary>
        void Shatter(View v)
        {
            if (v.card == null || v.art == null) return;
            var col = ElementInfo.Color(v.unit.element);
            var tex = v.art.material.mainTexture;
            float sc = v.unit.isBoss ? 1.45f : 1f;
            var rot = v.card.rotation;
            var origin = v.card.position;
            int cols = 4, rows = 5;
            float pw = v.artW / cols, ph = v.artH / rows;
            for (int i = 0; i < cols; i++)
                for (int j = 0; j < rows; j++)
                {
                    float u0 = v.artUV.x + v.artUV.width * i / cols, u1 = v.artUV.x + v.artUV.width * (i + 1) / cols;
                    float v0 = v.artUV.y + v.artUV.height * j / rows, v1 = v.artUV.y + v.artUV.height * (j + 1) / rows;
                    var m = Unlit(tex, Color.white, 3001);
                    var go = Piece("Shard", Meshes.SubQuad(pw * sc * 0.96f, ph * sc * 0.96f, u0, v0, u1, v1), m, world.transform);
                    var local = new Vector3(v.artX + (i + 0.5f) * pw - v.artW / 2f, v.artY0 + (j + 0.5f) * ph, 0) * sc;
                    var start = origin + rot * local;
                    var vel = rot * new Vector3(local.x * 1.6f, 1.2f + local.y * 0.5f, -1.5f) + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0f, 1.2f), Random.Range(-0.6f, 0.6f));
                    var spin = new Vector3(Random.Range(-400f, 400f), Random.Range(-400f, 400f), Random.Range(-400f, 400f));
                    var r = go.GetComponent<MeshRenderer>();
                    effects.Add(new Fx { t = go.transform, r = r, life = 1.1f, step = (f, k) =>
                    {
                        float tt = k * 1.1f;
                        f.t.position = start + vel * tt + new Vector3(0, -4.5f * tt * tt, 0);
                        f.t.rotation = rot * Quaternion.Euler(spin * tt);
                        var c = Color.Lerp(Color.white, Color.Lerp(col, Color.white, 0.4f), Mathf.Min(1f, k * 2f));
                        c.a = k < 0.5f ? 1f : 1f - (k - 0.5f) / 0.5f;
                        f.r.material.color = c;
                    } });
                }
            // a flash where the card stood
            var fl = Glow("ShatterFlash", Color.Lerp(col, Color.white, 0.5f), 3.2f, 3.6f, 3002, world.transform);
            var at = Chest(v);
            effects.Add(new Fx { t = fl.transform, r = fl, life = 0.45f, step = (f, k) =>
            {
                f.t.position = at; f.t.rotation = Quaternion.LookRotation(at - cam.transform.position);
                f.t.localScale = Vector3.one * (0.6f + 0.8f * k);
                var c = f.r.material.color; c.a = 1f - k; f.r.material.color = c;
            } });
            FlashLight(at, col, 2.2f, 7f, 0.5f);
            v.card.gameObject.SetActive(false);
        }

        /// <summary>Dust thrown up where an enemy rises out of the floor.</summary>
        void DustBurst(Vector3 at)
        {
            for (int i = 0; i < 8; i++)
            {
                var d = Glow("Dust", new Color(0.62f, 0.5f, 0.4f, 0.8f), 1.6f, 1.6f, 2994, world.transform);
                float a = i * Mathf.PI / 4f;
                var dir = new Vector3(Mathf.Cos(a), 0.25f, Mathf.Sin(a));
                effects.Add(new Fx { t = d.transform, r = d, life = 0.9f, step = (f, k) =>
                {
                    f.t.position = at + dir * (0.4f + 1.6f * k) + new Vector3(0, 0.4f, 0);
                    f.t.rotation = Quaternion.LookRotation(f.t.position - cam.transform.position);
                    float sc = 0.6f + 1.2f * k; f.t.localScale = new Vector3(sc, sc, 1);
                    var c = f.r.material.color; c.a = 0.8f * (1f - k); f.r.material.color = c;
                } });
            }
        }

        /// <summary>A small rising particle (poison bubbles, paralysis sparks).</summary>
        void Mote(View v, Color col, float size, float rise)
        {
            var m = Glow("Mote", col, size, size, 2999, world.transform);
            var start = v.pivot.position + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.3f, 1.8f), Random.Range(-0.3f, 0.3f));
            float wob = Random.value * 6f;
            effects.Add(new Fx { t = m.transform, r = m, life = 1.1f, step = (f, k) =>
            {
                f.t.position = start + new Vector3(Mathf.Sin(k * 8f + wob) * 0.12f, rise * k, 0);
                f.t.rotation = Quaternion.LookRotation(f.t.position - cam.transform.position);
                var c = f.r.material.color; c.a = k < 0.2f ? k / 0.2f : 1f - (k - 0.2f) / 0.8f; f.r.material.color = c;
            } });
        }

        /// <summary>Turns the camera to face the caster, close in, for the length of the Ultimate.</summary>
        void FocusOn(View v)
        {
            if (v == null) return;
            focusOn = v;
            focusPitch = 10f; focusDist = v.unit.isBoss ? 8.5f : 6.5f;
            focusPoint = v.pivot.position + new Vector3(0, 1.4f * (v.unit.isBoss ? 1.45f : 1f), 0);
            // stand in front of the caster (on the opponents' side) looking back at them, turned a little toward the
            // outside of the line so no neighbour stands in the way
            float outward = v.pivot.position.x >= 0 ? 1f : -1f;
            focusYaw = v.unit.isHero ? 180f + 15f * outward : -15f * outward;
            focusBaseYaw = focusYaw; focusBaseDist = focusDist; focusStart = Time.unscaledTime;
        }
        readonly Dictionary<BattleUnit, View> views = new Dictionary<BattleUnit, View>();
        BattleUnit selected;

        // HUD
        RectTransform overlay, popups, actionsRow, orderRow, heroStrip;
        Text titleText, whoText, bannerText;
        CanvasGroup bannerGroup;
        Button autoBtn, speedBtn;
        readonly Button[] actionBtns = new Button[4];
        readonly Text[] actionLabels = new Text[4];
        readonly Dictionary<BattleUnit, Image> stripFrames = new Dictionary<BattleUnit, Image>();
        readonly Dictionary<BattleUnit, Image> stripHp = new Dictionary<BattleUnit, Image>();
        readonly Dictionary<BattleUnit, Image> stripEnergy = new Dictionary<BattleUnit, Image>();
        bool auto, fast, ended, waiting;
        int chosen = -1;
        Coroutine loop;
        float Speed { get { return ProtoSettings.BattleSpeed * (fast ? Mathf.Max(1f, Cfg.fastSpeed) : 1f) * (slowMo > 0 ? 0.3f : 1f) * (hitStop > 0 ? 0.03f : 1f); } }
        float slowMo;                       // a critical hit slows everything for a moment
        // lighting borrowed from the quality settings (given back on close)
        int pixelLights = -1;
        RenderKit.SceneState renderState;
        readonly List<Light> braziers = new List<Light>();
        // the cinematic bars and dimming during close-ups
        RectTransform barTop, barBottom; Image dimmer; CanvasGroup overheadGroup;
        Text comboText; CanvasGroup comboGroup;
        // the camera sweep across a new wave
        float sweepT = -1f;

        public override void Build()
        {
            List<HeroEntry> team;
            if (Real)
            {
                realMap = map = MapFor(outcome);
                stage = outcome.Stage;
                mapMusic = outcome.MusicClip;
                team = outcome.Team();
            }
            else
            {
                // the battle map (Resources/Battle3D/battle_maps.json) sets the monsters, music and scenery
                ProtoMaps.Reload();
                map = ProtoMaps.Current;
                bool boss = ProtoSettings.Stage == 1;
                stage = ProtoMaps.StageFor(map, boss);
                if (stage == null && Game.DB.stages.Count > 0) stage = Game.DB.stages[Mathf.Min(3, Game.DB.stages.Count - 1)];
                mapMusic = ProtoMaps.Music(boss ? map.bossMusic : map.music, stage);
                team = Game.TeamEntries();
            }
            if (stage == null || team.Count == 0)
            {
                var t = UI.Text(root, stage == null ? "No stages found." : "Put at least one hero in your team first (Heroes > Build Team).", 32, UI.Ink, TextAnchor.MiddleCenter);
                UI.Fill(t.rectTransform);
                BackButton();
                return;
            }
            eng = new BattleEngine(stage, team, Cfg, System.Environment.TickCount, Real ? outcome.Formation : Game.Formation); chibiLayout = null;
            ults = new UltimateShow(() => Speed, () => ended);
            if (Real)
            {
                outcome.eng = eng; outcome.root = root;
                ults.Prepare(eng.heroes, outcome.StageLabel);
                if (outcome.NeedsCoach) { coachStep = 0; auto = false; }   // Tezca's lesson in the first fight
            }
            GameRoot.I.SetBackdrop(false);   // the 3D world shows through
            BuildWorld();
            BuildHud();
            ended = false;
            loop = GameRoot.I.StartCoroutine(Loop());
        }

        public override void OnClose()
        {
            ended = true;
            if (ults != null) ults.Dispose();
            if (post != null) Object.Destroy(post);
            DropReflection();
            StopHum();
            if (loop != null && GameRoot.I != null) GameRoot.I.StopCoroutine(loop);
            if (world != null) { world.SetActive(false); Object.Destroy(world); }   // hidden at once: Destroy waits for the frame end, and a 3D screen opened in the same frame looks up the scene light
            world = null;
            if (cam != null)
            {
                cam.transform.position = camPos; cam.transform.rotation = camRot;
                cam.fieldOfView = camFov; cam.nearClipPlane = camNear; cam.farClipPlane = camFar;
                cam.clearFlags = camClear; cam.backgroundColor = camBg; cam.orthographic = camOrtho;
            }
            if (sceneLight != null) sceneLight.intensity = sceneLightIntensity;
            if (pixelLights >= 0) QualitySettings.pixelLightCount = pixelLights;
            RenderSettings.ambientLight = ambient;
            if (renderState != null) { renderState.Restore(); renderState = null; }
            RenderSettings.fog = fog; RenderSettings.fogColor = fogColor; RenderSettings.fogMode = fogMode;
            RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
            if (GameRoot.I != null) GameRoot.I.SetBackdrop(true);
        }

        // =====================================================================
        // world
        // =====================================================================

        static Shader UnlitShader { get { return RenderKit.SpriteShader; } }

        static Material Lit(Sprite sprite, Color c) { return Surface(sprite != null ? sprite.texture : null, c); }

        static Material Unlit(Texture tex, Color c, int queue) { return RenderKit.Unlit(tex, c, queue); }

        GameObject Piece(string name, Mesh mesh, Material mat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        void BuildWorld()
        {
            world = new GameObject("Arena3D");
            cam = Camera.main;
            if (cam == null) { var cg = new GameObject("Arena Camera"); cg.transform.SetParent(world.transform, false); cam = cg.AddComponent<Camera>(); }
            camPos = cam.transform.position; camRot = cam.transform.rotation; camFov = cam.fieldOfView; camNear = cam.nearClipPlane; camFar = cam.farClipPlane;
            camClear = cam.clearFlags; camBg = cam.backgroundColor; camOrtho = cam.orthographic;
            cam.orthographic = false;   // the game's camera is orthographic for the 2D screens; the arena needs perspective
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(232, 150, 92, 255);
            cam.fieldOfView = 50f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 300f;

            // the scene's own light is dimmed while the arena is up; the arena brings its own sun or moon
            sceneLight = Object.FindFirstObjectByType<Light>();
            if (sceneLight != null) { sceneLightIntensity = sceneLight.intensity; sceneLight.intensity = 0f; }
            renderState = RenderKit.SceneState.Capture(cam);
            RenderKit.CameraFX(cam, ProtoSettings.Quality, false);
            pixelLights = QualitySettings.pixelLightCount;
            ambient = RenderSettings.ambientLight;
            fog = RenderSettings.fog; fogColor = RenderSettings.fogColor; fogMode = RenderSettings.fogMode;
            fogStart = RenderSettings.fogStartDistance; fogEnd = RenderSettings.fogEndDistance;

            matCard = Unlit(null, Color.white, 3000);
            matGlow = Unlit(UI.Soft != null ? UI.Soft.texture : null, Color.white, 2950);
            BuildEnvironment();
            BuildMarkers();

            ResetCamera();
            UpdateCamera();
        }

        /// <summary>The map's starting camera (battle_maps.json "camera"), or the default view.</summary>
        void ResetCamera()
        {
            var c = map != null ? map.camera : null;
            yaw = c != null ? c.yaw : DefaultYaw;
            pitch = c != null ? c.pitch : DefaultPitch;
            dist = c != null && c.distance > 0 ? c.distance : DefaultDist;
        }

        void AddUnit(BattleUnit u, int index, int count)
        {
            var v = new View { unit = u, bobSeed = Random.value * 6f };
            // battle rows: when a side has both, the front row stands nearer the middle and the back row behind it
            var side = u.isHero ? eng.heroes : eng.enemies;
            float rowShift = 0f;
            if (side.Exists(o => o.backRow) && side.Exists(o => !o.backRow))
            {
                var row = side.FindAll(o => o.backRow == u.backRow);
                index = row.IndexOf(u); count = row.Count;
                rowShift = u.backRow ? 1.3f : -1.1f;   // away from / toward the middle
            }
            // heroes on an arc in front of the camera, enemies on the far arc
            float spread = Mathf.Min(2.6f, 11f / Mathf.Max(1, count));
            float x = (index - (count - 1) * 0.5f) * spread + (u.backRow && rowShift != 0f ? spread * 0.5f : 0f);   // the back row sits between the front's gaps
            float z = u.isHero ? -4.6f - rowShift + Mathf.Abs(x) * 0.18f : 4.6f + rowShift - Mathf.Abs(x) * 0.18f;
            v.home = new Vector3(x, 0, z);
            // chibis: the camera looks from a diagonal (SideYaw), which squeezed each row to half its width and pushed the back
            // row into the front one (owner screenshot, 22 Dec). Each side's formation turns to face the camera round its own
            // centre, so the heroes still stand on the left and the enemies on the right, each row spread across the screen.
            if (ChibiLayout)
            {
                var centre = new Vector3(0, 0, u.isHero ? -4.6f : 4.6f);
                v.home = centre + Quaternion.Euler(0, yaw + SideYaw, 0) * (v.home - centre);
            }
            var pivot = new GameObject(u.name);
            pivot.transform.SetParent(world.transform, false);
            pivot.transform.position = v.home;
            v.pivot = pivot.transform;
            float scale = u.isBoss ? 1.45f : 1f;

            // the ground: a glowing pedestal for heroes, a red glow for enemies, and a soft shadow
            var sh = Piece("Shadow", Meshes.FlatQuad(2.4f * scale), Unlit(UI.Soft != null ? UI.Soft.texture : null, new Color(0, 0, 0, RealShadows ? 0.3f : 0.55f), 2003), v.pivot);
            sh.transform.localPosition = new Vector3(0, 0.03f, 0);
            if (u.isHero && UI.Pedestal != null)
            {
                var ped = Piece("Pedestal", Meshes.FlatQuad(2.6f, 0.65f), Unlit(UI.Pedestal.texture, Color.white, 2004), v.pivot);
                ped.transform.localPosition = new Vector3(0, 0.05f, 0);
                ped.transform.localScale = new Vector3(1, 1, 1);
            }
            else if (!u.isHero)
            {
                var glow = Piece("Glow", Meshes.FlatQuad(2.6f * scale), Unlit(UI.Soft != null ? UI.Soft.texture : null, new Color(0.9f, 0.2f, 0.15f, 0.45f), 2004), v.pivot);
                glow.transform.localPosition = new Vector3(0, 0.05f, 0);
            }
            // the target ring (gold, under the selected enemy)
            var ringGo = Piece("TargetRing", Meshes.Annulus(1.15f * scale, 1.4f * scale, 40, 1f), Unlit(null, new Color(1f, 0.82f, 0.3f, 0.95f), 2005), v.pivot);
            ringGo.transform.localPosition = new Vector3(0, 0.06f, 0);
            ringGo.SetActive(false);
            v.ring = null;

            // the card: the portrait in its painted rarity frame (heroes) or an obsidian frame (enemies)
            var card = new GameObject("Card");
            card.transform.SetParent(v.pivot, false);
            card.transform.localPosition = new Vector3(0, 0.15f, 0);
            card.transform.localScale = Vector3.one * scale;
            v.card = card.transform;
            float w = 1.7f, h = 2.27f;
            var art = u.Art;
            var artMat = new Material(UnlitShader);
            artMat.renderQueue = 3000;
            if (art != null) artMat.mainTexture = art.texture;
            artMat.color = u.Tint;
            Sprite frame = u.isHero && u.hero != null ? UI.CardFrameFor(u.hero) : null;   // the max frame shows plain in battle (no shine)
            if (frame != null)
            {
                var wdw = Widgets.FrameWindow;   // the frame's portrait window
                v.artW = w * (wdw.z - wdw.x); v.artH = h * (wdw.w - wdw.y); v.artY0 = h * wdw.y; v.artX = w * ((wdw.x + wdw.z) * 0.5f - 0.5f);
                v.artUV = Meshes.CardUV(v.artW, v.artH, art);
                var artGo = Piece("Art", Meshes.Card(v.artW, v.artH, art, v.artY0, v.artX), artMat, card.transform);
                v.art = artGo.GetComponent<MeshRenderer>();
                v.artMesh = artGo.GetComponent<MeshFilter>().mesh;
                // same queue as the art: cards sort by distance, so the frame sits a little toward the camera
                var frGo = Piece("Frame", Meshes.Card(w, h, frame, 0f, 0f), Unlit(frame.texture, Color.white, 3000), card.transform);
                frGo.transform.localPosition = new Vector3(0, 0, -0.1f);
                v.frame = frGo.GetComponent<MeshRenderer>();
            }
            else
            {
                var back = Piece("Back", Meshes.Card(w + 0.16f, h + 0.16f, null, -0.08f, 0f), Unlit(null, u.isHero ? (Color)UI.GoldDeep : (Color)new Color32(40, 24, 24, 255), 3000), card.transform);
                back.transform.localPosition = new Vector3(0, 0, 0.1f);
                v.frame = back.GetComponent<MeshRenderer>();
                v.artW = w; v.artH = h; v.artY0 = 0f; v.artX = 0f; v.artUV = Meshes.CardUV(w, h, art);
                var artGo = Piece("Art", Meshes.Card(w, h, art, 0f, 0f), artMat, card.transform);
                v.art = artGo.GetComponent<MeshRenderer>();
                v.artMesh = artGo.GetComponent<MeshFilter>().mesh;
            }
            if (u.isHero)
            {
                // the gold aura that glows behind the card while the Ultimate is ready
                v.auraR = Glow("ReadyAura", new Color(1f, 0.8f, 0.3f, 0.75f), 2.9f, 3.6f, 2996, card.transform);
                v.aura = v.auraR.transform;
                v.aura.localPosition = new Vector3(0, h * 0.5f, 0.25f);
                v.aura.gameObject.SetActive(false);
            }
            // status auras behind the card (shield shimmer, enraged heat), off until needed
            v.shieldR = Glow("ShieldAura", new Color(0.55f, 0.82f, 1f, 0.5f), 2.7f, 3.4f, 2995, card.transform);
            v.shieldR.transform.localPosition = new Vector3(0, h * 0.5f, 0.2f);
            v.shieldR.gameObject.SetActive(false);
            if (!AttachChibi(v)) AttachModel(v);   // his chibi (Battle3DChibis.cs) or a 3D model (Battle3DModels.cs) stands in for the card
            if (!u.isHero)
            {
                v.enrageR = Glow("EnrageAura", new Color(1f, 0.25f, 0.12f, 0.6f), 3.2f, 4f, 2995, card.transform);
                v.enrageR.transform.localPosition = new Vector3(0, h * 0.55f, 0.22f);
                v.enrageR.gameObject.SetActive(false);
            }
            // the element mark floating above the card
            var es = Game.DB.ElementIcon(u.element);
            if (es != null)
            {
                var em = Piece("Emblem", Meshes.Card(0.5f, 0.5f, es, -0.25f, 0f), Unlit(es.texture, Color.white, 3004), world.transform);
                v.emblem = em.transform;
            }
            // owner, 21 Dec (card polish): a lit slab behind the card gives it thickness and an edge that catches the
            // sun and torches (gold for heroes, dark iron for enemies), and a faint element-coloured rim glows behind it
            var slab = Piece("Slab", Meshes.Box(w + 0.12f, h + 0.12f, 0.1f, 1f),
                u.isHero ? Battle3DScreen.Metal(new Color32(196, 150, 70, 255)) : Battle3DScreen.Metal(new Color32(70, 52, 52, 255)), card.transform);
            slab.transform.localPosition = new Vector3(0, -0.06f, 0.12f);
            slab.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;   // the card's real shadow
            var ec = ElementInfo.Color(u.element);
            v.rarity = u.isHero && u.hero != null ? u.hero.rarity : 0;
            // 5-star: the rim leans gold; 4-star: a soft violet
            v.rimBase = v.rarity >= 5 ? Color.Lerp(ec, new Color(1f, 0.82f, 0.35f), 0.55f) : v.rarity == 4 ? Color.Lerp(ec, new Color(0.75f, 0.5f, 1f), 0.45f) : ec;
            v.rimR = Glow("Rim", new Color(v.rimBase.r, v.rimBase.g, v.rimBase.b, 0.32f), w * 1.5f, h * 1.32f, 2994, card.transform);
            v.rimR.transform.localPosition = new Vector3(0, h * 0.5f, 0.3f);
            AddCardLife(v, w, h);
            // a box to tap (target an enemy)
            var col = card.AddComponent<BoxCollider>();
            col.center = new Vector3(0, h * 0.5f, 0);
            col.size = new Vector3(w, h, 0.3f);

            // overhead: name, HP (and shield), energy for heroes
            var hud = UI.Node("Overhead_" + u.name, overlay);
            hud.anchorMin = hud.anchorMax = new Vector2(0.5f, 0.5f);
            hud.sizeDelta = new Vector2(190, 56);
            var nm = UI.Text(hud, u.name, 20, u.isHero ? UI.Ink : (Color)new Color32(255, 190, 170, 255), TextAnchor.LowerCenter, false, FontStyle.Bold);
            UI.Place(nm.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(240, 26));
            UI.Shadow(nm, 2);
            v.nameText = nm;
            var el = UI.ElementIcon(hud, u.element, 26);
            UI.Place(el.rectTransform, new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(-6, 14), new Vector2(26, 26));
            var hpHolder = UI.Node("HP", hud);
            UI.Place(hpHolder, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(10, 6), new Vector2(170, 16));
            v.hpFill = Widgets.Bar(hpHolder, u.HpRatio, u.isHero ? UI.JadeBright : (Color)new Color32(214, 64, 52, 255), 16);
            UI.Fill((RectTransform)v.hpFill.transform.parent);
            v.shieldFill = UI.Image(v.hpFill.transform.parent, new Color32(191, 228, 255, 200), UI.White, "Shield");
            v.shieldFill.type = Image.Type.Filled; v.shieldFill.fillMethod = Image.FillMethod.Horizontal;
            UI.Fill(v.shieldFill.rectTransform, 4, 3, 4, 3);
            // the preview slice and its number (hidden until an action is being chosen)
            var ghostArea = UI.Fill(UI.Node("PreviewArea", v.hpFill.transform.parent), 4, 3, 4, 3);
            v.ghost = UI.Image(ghostArea, new Color(1f, 0.92f, 0.82f, 0.8f), UI.White, "PreviewSlice");
            v.ghost.raycastTarget = false;
            v.ghost.gameObject.SetActive(false);
            v.pvText = UI.Text(hud, "", 24, new Color32(255, 214, 190, 255), TextAnchor.MiddleLeft, true, FontStyle.Bold);
            v.pvText.alignment = TextAnchor.LowerCenter;
            UI.Place(v.pvText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 2), new Vector2(300, 32));
            var po = v.pvText.gameObject.AddComponent<Outline>(); po.effectColor = new Color(0, 0, 0, 0.9f); po.effectDistance = new Vector2(2, -2);
            v.pvText.gameObject.SetActive(false);
            if (u.isHero)
            {
                var enHolder = UI.Node("Energy", hud);
                UI.Place(enHolder, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(10, -6), new Vector2(170, 9));
                v.energyFill = Widgets.Bar(enHolder, 0, new Color32(255, 196, 70, 255), 9);
                UI.Fill((RectTransform)v.energyFill.transform.parent);
            }
            v.hud = hud;
            views[u] = v;
            v.pivot.localScale = Vector3.one;
            RingFor(v).SetActive(false);
        }

        static GameObject RingFor(View v) { var t = v.pivot.Find("TargetRing"); return t != null ? t.gameObject : null; }

        void ClearEnemies()
        {
            foreach (var kv in new List<KeyValuePair<BattleUnit, View>>(views))
                if (!kv.Key.isHero)
                {
                    if (kv.Value.pivot != null) Object.Destroy(kv.Value.pivot.gameObject);
                    if (kv.Value.emblem != null) Object.Destroy(kv.Value.emblem.gameObject);
                    if (kv.Value.hud != null) Object.Destroy(kv.Value.hud.gameObject);
                    views.Remove(kv.Key);
                }
        }

        // =====================================================================
        // HUD
        // =====================================================================

        void BackButton()
        {
            if (Real)
            {
                // a real fight: Retreat asks first (the Depths end the run; event stamina isn't returned); none in the
                // tutorial's opening battle
                if (outcome.StoryOpeningBattle) return;
                var rb = UI.Button(root, "Retreat", () => { if (!ended) outcome.AskRetreat(); }, BtnStyle.Dark, 24);
                if (UI.CtlRetreat != null) UI.IconLabel(rb, UI.CtlRetreat, 30);
                UI.Place(rb.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(200, 70));
                return;
            }
            var back = UI.Button(root, "‹ Home", () => GameRoot.I.Navigate(ScreenId.Home), BtnStyle.Dark, 26);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(200, 70));
        }

        void BuildHud()
        {
            dimmer = UI.Image(root, new Color(0, 0, 0, 0), UI.White, "Dim");
            UI.Fill(dimmer.rectTransform, -400, -400, -400, -400);   // past the safe area to the screen edges
            overlay = UI.Fill(UI.Node("Overheads", root));
            overheadGroup = overlay.gameObject.AddComponent<CanvasGroup>();
            overheadGroup.blocksRaycasts = false;
            popups = UI.Fill(UI.Node("Popups", root));

            BackButton();
            // the title plaque: what this is, the stage, the wave and turn
            var plaque = UI.Image(root, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.9f), UI.Pill, "Title");
            UI.Place(plaque.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(760, 64));
            UI.Trim(plaque, UI.GoldDeep);
            titleText = UI.Text(plaque.transform, "", 24, UI.Parchment, TextAnchor.MiddleCenter, true, FontStyle.Normal);
            UI.Fill(titleText.rectTransform, 16, 2, 16, 2);
            titleText.resizeTextForBestFit = true; titleText.resizeTextMinSize = 14; titleText.resizeTextMaxSize = 24;
            // whose turn it is, and the turn order below it
            whoText = UI.Text(root, "", 26, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(whoText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -88), new Vector2(700, 36));
            UI.Shadow(whoText, 2);
            orderRow = UI.Node("TurnOrder", root);
            UI.Place(orderRow, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -128), new Vector2(600, 58));
            UI.HLayout(orderRow, 8, 0, TextAnchor.MiddleCenter);

            // top right: Auto, speed, camera reset
            var tr = UI.Node("Controls", root);
            UI.Place(tr, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -20), new Vector2(660, 70));
            UI.HLayout(tr, 10, 0, TextAnchor.MiddleRight);
            var pauseBtn = UI.Button(tr, "Menu", ShowPause, BtnStyle.Dark, 22);
            UI.Size(pauseBtn, 130, 66);
            if (UI.SettingsIcon != null) UI.IconLabel(pauseBtn, UI.SettingsIcon, 32);
            var cr = UI.Button(tr, "View", ResetCamera, BtnStyle.Dark, 22);
            UI.Size(cr, 120, 66);
            if (UI.CtlHide != null) UI.IconLabel(cr, UI.CtlHide, 30);
            autoBtn = UI.Button(tr, "Auto", ToggleAuto, BtnStyle.Dark, 24);
            TutorialCoach.Mark("battle_auto", autoBtn);
            UI.Size(autoBtn, 150, 66);
            speedBtn = UI.Button(tr, "×" + Cfg.fastSpeed.ToString("0.#"), () => { fast = !fast; UI.SetStyle(speedBtn, fast ? BtnStyle.Gold : BtnStyle.Dark); }, BtnStyle.Dark, 24);
            UI.Size(speedBtn, 130, 66);
            if (UI.CtlSpeed != null) UI.IconLabel(speedBtn, UI.CtlSpeed, 30);

            // bottom left: the team strip (portrait, HP, energy; the active hero glows gold)
            heroStrip = UI.Node("Team", root);
            UI.Place(heroStrip, new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 20), new Vector2(1000, 120));
            UI.HLayout(heroStrip, 10, 0, TextAnchor.LowerLeft);
            foreach (var h in eng.heroes)
            {
                var p = UI.Image(heroStrip, new Color(0.07f, 0.058f, 0.049f, 0.92f), UI.RoundedSmall, "Hero");
                UI.Size(p, 190, 116);
                stripFrames[h] = p;
                UI.Trim(p, UI.SandstoneDark);
                var pb = Widgets.PortraitBox(p.transform, h.hero.GetPortrait(h.costume), h.hero.GetTint(h.costume));
                UI.Place(pb.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 6), new Vector2(66, 66));
                var nm = UI.Text(p.transform, h.hero.ShortName, 20, UI.Ink, TextAnchor.UpperLeft, false, FontStyle.Bold);
                UI.Fill(nm.rectTransform, 84, 10, 8, 70);
                nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 12; nm.resizeTextMaxSize = 20;
                var hpH = UI.Node("HP", p.transform);
                UI.Place(hpH, new Vector2(0, 0), new Vector2(0, 0), new Vector2(84, 40), new Vector2(96, 14));
                stripHp[h] = Widgets.Bar(hpH, 1, UI.JadeBright, 14);
                UI.Fill((RectTransform)stripHp[h].transform.parent);
                var enH = UI.Node("EN", p.transform);
                UI.Place(enH, new Vector2(0, 0), new Vector2(0, 0), new Vector2(84, 20), new Vector2(96, 10));
                stripEnergy[h] = Widgets.Bar(enH, 0, new Color32(255, 196, 70, 255), 10);
                UI.Fill((RectTransform)stripEnergy[h].transform.parent);
                var hu = h;
                UI.Click(p, () => ShowUnitInfo(hu), false);
            }

            // bottom right: the four actions as carved discs
            actionsRow = UI.Node("Actions", root);
            UI.Place(actionsRow, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-34, 14), new Vector2(700, 250));
            UI.HLayout(actionsRow, 30, 0, TextAnchor.LowerRight);
            string[] names = { "Attack", "Skill", "Ultimate", "Defend" };
            float[] sizes = { 112, 112, 150, 100 };
            Color[] colors = { new Color32(200, 168, 255, 255), UI.Gold, new Color32(255, 208, 96, 255), new Color32(150, 205, 255, 255) };
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var cell = UI.Node(names[i], actionsRow);
                UI.Size(cell, sizes[i] * 1.3f + 6, sizes[i] * 1.3f + 46);   // room for the rim and the label below it
                var disc = UI.Image(cell, Color.white, UI.Circle, "Disc");
                UI.Place(disc.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -sizes[i] * 0.15f), new Vector2(sizes[i], sizes[i]));
                var g = disc.gameObject.AddComponent<UIGradient>(); g.top = colors[i]; g.bottom = UI.Obsidian;
                if (UI.SkillRim != null)
                {
                    var rim = UI.Image(disc.transform, Color.white, k == 2 && UI.SkillRimReady != null ? UI.SkillRimReady : UI.SkillRim, "Rim");
                    UI.Fill(rim.rectTransform, -sizes[i] * 0.15f, -sizes[i] * 0.15f, -sizes[i] * 0.15f, -sizes[i] * 0.15f);
                }
                // the same marks as the 2D battle: diamond (attack, skill), star (Ultimate), shield (defend)
                var ic = UI.Image(disc.transform, new Color(1f, 1f, 1f, 0.9f), k == 2 ? UI.Star : k == 3 ? UI.Shield : UI.Diamond, "Icon");
                ic.raycastTarget = false;
                UI.Fill(ic.rectTransform, sizes[i] * 0.28f, sizes[i] * 0.28f, sizes[i] * 0.28f, sizes[i] * 0.28f);
                var b = disc.gameObject.AddComponent<Button>();
                b.targetGraphic = disc;
                b.onClick.AddListener(() => Choose(k));
                disc.raycastTarget = true;
                disc.gameObject.AddComponent<PressScale>();
                disc.gameObject.AddComponent<ProtoHold>().changed = down => OnHold(k, down);
                actionBtns[i] = b;
                TutorialCoach.Mark(i == 0 ? "battle_attack" : i == 1 ? "battle_skill" : i == 2 ? "battle_ult" : "battle_defend", b);
                var plate = UI.Image(cell, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.9f), UI.Pill, "LabelPlate");
                UI.Trim(plate, UI.SandstoneDark);
                plate.raycastTarget = false;
                UI.Place(plate.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(sizes[i] + 44, 38));
                var lbl = UI.Text(cell, names[i], 22, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Place(lbl.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(sizes[i] + 40, 38));
                UI.Shadow(lbl, 2);
                actionLabels[i] = lbl;
            }
            actionsRow.gameObject.SetActive(false);

            // the centre banner (waves, skill names)
            var banner = UI.Image(root, new Color(0.08f, 0.04f, 0.03f, 0.78f), UI.Pill, "Banner");
            UI.Place(banner.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 96));
            UI.Trim(banner, UI.GoldBright);
            bannerText = UI.Text(banner.transform, "", 44, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Fill(bannerText.rectTransform, 20, 4, 20, 4);
            bannerText.resizeTextForBestFit = true; bannerText.resizeTextMinSize = 20; bannerText.resizeTextMaxSize = 44;
            bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0; bannerGroup.blocksRaycasts = false;

            // the combo counter (right side, under the turn order)
            comboText = UI.Text(root, "", 44, UI.GoldLight, TextAnchor.MiddleRight, true, FontStyle.Bold);
            UI.SetFontStyle(comboText, true, FontStyle.Bold);
            var crt = comboText.rectTransform; crt.anchorMin = crt.anchorMax = new Vector2(1, 0.62f); crt.pivot = new Vector2(1, 0.5f);
            crt.sizeDelta = new Vector2(360, 70); crt.anchoredPosition = new Vector2(-40, 0);
            var co = comboText.gameObject.AddComponent<Outline>(); co.effectColor = new Color(0, 0, 0, 0.9f); co.effectDistance = new Vector2(3, -3);
            comboGroup = comboText.gameObject.AddComponent<CanvasGroup>(); comboGroup.alpha = 0f; comboGroup.blocksRaycasts = false;
            // cinematic bars for close-ups (slide in from the top and bottom edges)
            var bt = UI.Image(root, Color.black, UI.White, "BarTop");
            barTop = bt.rectTransform; barTop.anchorMin = new Vector2(0, 1); barTop.anchorMax = new Vector2(1, 1); barTop.pivot = new Vector2(0.5f, 1); barTop.sizeDelta = Vector2.zero; barTop.anchoredPosition = Vector2.zero;
            barTop.offsetMin = new Vector2(-400, barTop.offsetMin.y); barTop.offsetMax = new Vector2(400, barTop.offsetMax.y);
            var bb = UI.Image(root, Color.black, UI.White, "BarBottom");
            barBottom = bb.rectTransform; barBottom.anchorMin = new Vector2(0, 0); barBottom.anchorMax = new Vector2(1, 0); barBottom.pivot = new Vector2(0.5f, 0); barBottom.sizeDelta = Vector2.zero; barBottom.anchoredPosition = Vector2.zero;
            barBottom.offsetMin = new Vector2(-400, barBottom.offsetMin.y); barBottom.offsetMax = new Vector2(400, barBottom.offsetMax.y);
            // a hint for the controls, fading after a few seconds
            var hint = UI.Text(root, UI.ByDevice("Drag to turn the camera · tap an enemy to target · hold a card or an action to see more", "Drag to turn the camera · click an enemy to target · hold a card or an action to see more"), 22, UI.Parchment, TextAnchor.MiddleCenter);
            UI.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 170), new Vector2(1000, 34));
            UI.Shadow(hint, 2);
            var hg = hint.gameObject.AddComponent<CanvasGroup>();
            UI.Tween(7f, k => { if (hg != null) hg.alpha = k < 0.75f ? 1f : 1f - (k - 0.75f) / 0.25f; });
        }

        void Choose(int k)
        {
            if (!waiting || eng.current == null) return;
            if (!eng.CanUse(eng.current, (ActionKind)k)) { AudioManager.I.Sfx("click"); return; }
            if (required >= 0 && k != required && Tutorial.Active) { AudioManager.I.Sfx("debuff"); return; }   // the lesson asks for one move
            AudioManager.I.Sfx("click");
            chosen = k;
        }

        void ShowActions(BattleUnit u)
        {
            actionsRow.gameObject.SetActive(true);
            for (int i = 0; i < 4; i++)
            {
                bool ok = eng.CanUse(u, (ActionKind)i);
                actionBtns[i].interactable = ok;
                var img = actionBtns[i].GetComponent<Image>();
                img.color = ok ? Color.white : new Color(0.45f, 0.45f, 0.45f, 1f);
                string label = i == 0 ? "Attack" : i == 1 ? (u.sealLeft > 0 ? "Sealed (" + u.sealLeft + ")" : u.cooldown > 0 ? "Skill (" + u.cooldown + ")" : "Skill") : i == 2 ? (u.ultSealed > 0 ? "Sealed (" + u.ultSealed + ")" : ok ? "Ultimate!" : "Ultimate") : "Defend";
                actionLabels[i].text = label;
            }
        }

        void RefreshHud()
        {
            if (eng == null) return;
            pvDirty = true;
            if (Real) titleText.text = outcome.StageLabel + "  ·  Wave " + (eng.wave + 1) + "/" + eng.WaveCount + "  ·  Turn " + Mathf.Max(1, eng.round);
            else titleText.text = "Prototype  ·  " + stage.id + " " + stage.displayName + "  ·  " + (map != null ? map.name : ProtoSettings.ArenaName(arena)) + "  ·  Wave " + (eng.wave + 1) + "/" + eng.WaveCount + "  ·  Turn " + Mathf.Max(1, eng.round);
            foreach (var kv in views)
            {
                var u = kv.Key; var v = kv.Value;
                if (v.hpFill != null) v.hpFill.fillAmount = u.HpRatio;
                if (v.shieldFill != null) v.shieldFill.fillAmount = u.maxHp > 0 ? Mathf.Clamp01(u.shield / u.maxHp) : 0;
                if (v.energyFill != null) v.energyFill.fillAmount = Mathf.Clamp01(u.energy / Mathf.Max(1f, u.ultCost));
                var ring = RingFor(v);
                if (ring != null) ring.SetActive(!u.isHero && u == selected && !u.dead);
            }
            foreach (var h in eng.heroes)
            {
                if (stripHp.ContainsKey(h)) stripHp[h].fillAmount = h.HpRatio;
                if (stripEnergy.ContainsKey(h)) stripEnergy[h].fillAmount = Mathf.Clamp01(h.energy / Mathf.Max(1f, h.ultCost));
                if (stripFrames.ContainsKey(h))
                {
                    stripFrames[h].color = h.dead ? new Color(0.2f, 0.16f, 0.14f, 0.8f) : h == eng.current ? (Color)new Color32(70, 52, 22, 240) : new Color(0.07f, 0.058f, 0.049f, 0.92f);
                    UI.Trim(stripFrames[h], h == eng.current ? UI.GoldBright : UI.SandstoneDark);
                }
            }
            // the turn order: the next six portraits
            UI.Clear(orderRow);
            foreach (var u in eng.TurnOrder(7))
            {
                var o = UI.Image(orderRow, u.isHero ? UI.GoldDeep : (Color)new Color32(150, 50, 40, 255), UI.Circle, "Next");
                UI.Size(o, u == eng.current ? 56 : 44, u == eng.current ? 56 : 44);
                var m = UI.Image(o.transform, Color.white, UI.Circle, "Mask"); UI.Fill(m.rectTransform, 3, 3, 3, 3);
                m.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var a = UI.Image(m.transform, u.Tint, u.Art, "Art"); a.preserveAspect = true; UI.Fill(a.rectTransform, -6, -14, -6, 2);
            }
        }

        // =====================================================================
        // battle loop (the same engine and rules as the real battles)
        // =====================================================================

        IEnumerator Wait(float s)
        {
            float t = 0;
            while (t < s / Speed) { if (!GameRoot.I.ModalOpen) t += Time.unscaledDeltaTime; yield return null; }
        }

        IEnumerator Loop()
        {
            for (int i = 0; i < eng.heroes.Count; i++) AddUnit(eng.heroes[i], i, eng.heroes.Count);
            yield return StartWave();
            while (!ended)
            {
                while (GameRoot.I.ModalOpen) yield return null;
                var step = eng.Advance();
                if (step == BattleStep.WaveCleared) { yield return Wait(0.7f); yield return StartWave(); continue; }
                if (step == BattleStep.Victory || step == BattleStep.Defeat) { yield return End(step == BattleStep.Victory); yield break; }
                var u = eng.current;
                if (selected == null || selected.dead) selected = eng.DefaultTarget(u.isHero ? u : null);
                RefreshHud();
                if (eng.turnStart.Count > 0) { yield return Play(new List<BattleEvent>(eng.turnStart)); RefreshHud(); }
                List<BattleEvent> events;
                if (step == BattleStep.HeroTurn)
                {
                    whoText.text = u.hero.displayName + "'s turn";
                    ActionKind kind; BattleUnit target = selected;
                    if (!auto)
                    {
                        if (coachStep >= 0 && Tutorial.Active) CoachTurn(u); else required = -1;
                        ShowActions(u);
                        waiting = true; chosen = -1;
                        while (chosen < 0 && !auto && !ended) yield return null;
                        waiting = false;
                        actionsRow.gameObject.SetActive(false);
                        if (coachStep >= 0) CoachDone(false);
                    }
                    if (chosen < 0) { yield return Wait(0.35f); kind = eng.AutoAction(u, out target); }
                    else kind = (ActionKind)chosen;
                    if (target == null || target.dead) target = eng.DefaultTarget(u);
                    events = eng.HeroAct(u, kind, target);
                }
                else
                {
                    whoText.text = "<color=#ff9a8a>" + u.name + "</color>";
                    yield return Wait(Cfg.turnDelay);
                    events = eng.EnemyAct(u);
                }
                yield return Play(events);
                eng.EndTurn(u);
                RefreshHud();
                yield return Wait(0.25f);
            }
        }

        IEnumerator StartWave()
        {
            ClearEnemies();
            eng.NextWave();
            for (int i = 0; i < eng.enemies.Count; i++) AddUnit(eng.enemies[i], i, eng.enemies.Count);
            // the new enemies rise out of the floor in a burst of dust while the camera sweeps across them
            foreach (var en in eng.enemies)
                if (views.ContainsKey(en)) { var ev = views[en]; ev.rise = 0f; ev.pivot.position = ev.home + new Vector3(0, -2.8f, 0); DustBurst(ev.home); }
            focusPoint = new Vector3(0, 1.4f, 4.6f); focusPitch = 20f; focusDist = 8f; if (!Settings.ReduceMotion) sweepT = 0f;
            selected = eng.DefaultTarget(null);
            RefreshHud();
            BattleUnit boss = null;
            foreach (var e in eng.enemies) if (e.isBoss) boss = e;
            Banner(boss != null ? "Wave " + (eng.wave + 1) + "  ·  " + boss.name : "Wave " + (eng.wave + 1), boss != null ? (Color)new Color32(255, 120, 100, 255) : UI.Gold);
            AudioManager.I.Sfx(boss != null ? "boss" : "wave");
            yield return Wait(1.1f);
            while (sweepT >= 0f && !ended) yield return null;
        }

        IEnumerator Play(List<BattleEvent> events)
        {
            ultLanding = false; bool ultCracked = false;
            foreach (var e in events)
            {
                View sv = e.source != null && views.ContainsKey(e.source) ? views[e.source] : null;
                View tv = e.target != null && views.ContainsKey(e.target) ? views[e.target] : null;
                switch (e.type)
                {
                    case BattleEventType.Lunge:
                        comboCount = 0;
                        if (sv != null && tv != null)
                        {
                            AudioManager.I.Sfx("swing");
                            ModelAct(sv, HeroAction.Attack, tv.pivot.position);
                            if (HasChibi(sv)) { ChibiAct(sv, "attack"); yield return Wait(0.18f); }   // his wind-up before the dash
                            if (IsRanged(sv.unit)) { sv.punch = 0.6f; Bolt(sv, tv, 0.34f); yield return Wait(0.34f); }
                            else { sv.lunge = 1f; sv.lungeTo = tv.pivot.position; yield return Wait(0.22f); }
                        }
                        break;
                    case BattleEventType.SkillCast:
                    case BattleEventType.UltimateCast:
                    case BattleEventType.BossSpecial:
                        // first the cut-in: his ultimate video the first time this mission, then the quick drawn one;
                        // a hero boss's own cut-in (as in the 2D battle)
                        if (e.type == BattleEventType.UltimateCast && e.source != null && e.source.isHero) yield return ults.Hero(popups, e.source, e.text);
                        else if (e.type == BattleEventType.BossSpecial && e.source != null && e.source.enemy != null && e.source.enemy.bossHero != null && Cfg.heroBossCutIn)
                            yield return ults.Art(popups, e.source.Art, e.source.Tint, e.source.name, e.text, e.source.element, e.source.enemy.bossHero.ultimate.effect, true);
                        bool ult = e.type == BattleEventType.UltimateCast;
                        ChibiAct(sv, ult ? "ultimate" : e.type == BattleEventType.SkillCast ? "skill" : "");
                        comboCount = 0;
                        ElementCast(sv);
                        if (ult || e.type == BattleEventType.BossSpecial) ultLanding = true;
                        Banner(string.IsNullOrEmpty(e.text) ? (ult ? "Ultimate" : "Skill") : e.text, ult ? (Color)new Color32(255, 214, 100, 255) : e.type == BattleEventType.BossSpecial ? (Color)new Color32(255, 120, 100, 255) : UI.GoldLight);
                        AudioManager.I.Sfx(ult ? "ult" : "skill");
                        bool boss = e.type == BattleEventType.BossSpecial;
                        if ((ult || boss) && sv != null)
                        {
                            // the close-up: the camera swings round to the caster while their aura flares
                            FocusOn(sv);
                            if (boss) CastAura(sv, new Color(1f, 0.22f, 0.15f, 1f)); else CastAura(sv);
                            shake = 0.25f;
                            yield return Wait(1.25f);
                            focusOn = null;   // back to the player's view as the blow lands
                            shake = 0.45f;
                        }
                        else yield return Wait(ult ? 0.7f : 0.45f);
                        break;
                    case BattleEventType.Damage:
                        if (tv == null) break;
                        tv.hurt = 1f;
                        ModelAct(tv, HeroAction.Hit, sv != null ? sv.pivot.position : tv.pivot.position + Vector3.forward);
                        if (!tv.unit.dead) ChibiAct(tv, e.guarded ? "guard" : "hurt");
                        var hitCol = e.source != null ? ElementInfo.Color(e.source.element) : Color.white;
                        HitBurst(tv, hitCol, e.crit || e.weak);
                        if (e.source != null) ElementHit(tv, e.source.element, e.crit || e.weak || ultLanding);
                        if (e.source != null && !IsRanged(e.source)) { Slash(tv, hitCol, e.crit); SwingTrail(tv, hitCol, e.crit || ultLanding); }
                        // impact frames: critical and weak-point hits, and the first blow of an Ultimate
                        if (e.crit || e.weak || (ultLanding && !ultCracked)) { Impact(tv, hitCol, ultLanding && !ultCracked); if (ultLanding) ultCracked = true; }
                        comboCount++;
                        if (comboCount >= 2) Combo(comboCount);
                        if (e.crit && !Settings.ReduceMotion) slowMo = 0.22f;   // a beat of slow motion on a critical hit
                        Popup(tv, e.amount + (e.crit ? "!" : "") + (e.guarded ? "  GUARD" : ""), e.crit ? new Color32(255, 208, 74, 255) : e.guarded ? new Color32(191, 228, 255, 255) : (Color32)Color.white, e.crit ? 50 : 36, 0f, true, e.crit);
                        if (e.weak) Popup(tv, "WEAK", Color.Lerp(hitCol, Color.white, 0.25f), 30, 0.6f);
                        AudioManager.I.Sfx(e.crit ? "crit" : "hit");
                        if (e.source != null) PlayElementHit(e.source.element, e.crit || e.weak);
                        if (e.weak) AudioManager.I.Sfx("weak");
                        if (NeedsBossPhase(tv.unit)) { RefreshHud(); yield return BossPhase(tv); }
                        if (e.crit) shake = 0.35f;
                        Haptics.Hit(e.crit);
                        RefreshHud();
                        yield return Wait(0.14f);
                        break;
                    case BattleEventType.Heal:
                        if (tv == null) break;
                        if (sv != null && sv != tv) HealBeam(sv, tv); else Mote(tv, new Color(0.55f, 1f, 0.6f, 1f), 0.28f, 1.6f);
                        if (sv != tv && ChibiIdle(tv)) ChibiAct(tv, "cheer");
                        Popup(tv, "+" + e.amount, UI.Green, 34); AudioManager.I.Sfx("heal"); RefreshHud();
                        yield return Wait(0.08f);
                        break;
                    case BattleEventType.Shield:
                        if (tv == null) break;
                        Ward(tv, new Color(0.55f, 0.82f, 1f, 1f));
                        Popup(tv, "Shield " + e.amount, new Color32(191, 228, 255, 255), 28); AudioManager.I.Sfx("shield"); RefreshHud();
                        yield return Wait(0.06f);
                        break;
                    case BattleEventType.Buff:
                        if (tv == null) break;
                        Motes(tv, e.amount > 0 ? new Color(0.5f, 1f, 0.65f, 1f) : new Color(1f, 0.45f, 0.4f, 1f), e.amount > 0);
                        if (e.amount > 0 && sv != tv && ChibiIdle(tv)) ChibiAct(tv, "cheer");
                        Popup(tv, e.text + (e.amount > 0 ? " up" : " down"), e.amount > 0 ? new Color32(126, 224, 160, 255) : new Color32(255, 140, 120, 255), 24);
                        AudioManager.I.Sfx(e.amount > 0 ? "buff" : "debuff"); RefreshHud();
                        break;
                    case BattleEventType.Defend:
                        if (tv == null) break;
                        Ward(tv, new Color(0.75f, 0.88f, 1f, 1f));
                        ChibiAct(tv, "guard");
                        Popup(tv, "Defend  +" + e.amount + " energy", new Color32(191, 228, 255, 255), 26); AudioManager.I.Sfx("shield"); RefreshHud();
                        yield return Wait(0.3f);
                        break;
                    case BattleEventType.Taunt:
                        if (tv != null) Popup(tv, "TAUNT", new Color32(255, 224, 138, 255), 28);
                        break;
                    case BattleEventType.Trait:
                        if (tv != null) Popup(tv, e.text, new Color32(255, 170, 120, 255), 26);
                        yield return Wait(0.2f);
                        break;
                    case BattleEventType.Revive:   // Aurelian's full-Ascension Ultimate brings a fallen ally back
                        if (tv != null)
                        {
                            tv.die = -1f;
                            if (tv.card != null) tv.card.localRotation = Quaternion.identity;
                            if (tv.frame != null) { var rc = tv.frame.material.color; rc.a = 1f; tv.frame.material.color = rc; }
                            if (tv.hud != null) tv.hud.gameObject.SetActive(true);
                            ModelAct(tv, HeroAction.Idle, tv.pivot.position);
                            ChibiAct(tv, "revive");
                            Popup(tv, "+" + e.amount, new Color32(140, 255, 160, 255), 28);
                            AudioManager.I.Sfx("heal");
                        }
                        yield return Wait(0.3f);
                        break;
                    case BattleEventType.Death:
                        if (tv != null) { tv.die = 0f; if (tv.hud != null) tv.hud.gameObject.SetActive(false); ModelAct(tv, HeroAction.KO, tv.pivot.position); ChibiAct(tv, "downed"); if (!HasModel(tv) && !HasChibi(tv)) Shatter(tv); }
                        AudioManager.I.Sfx("defeat", 1.4f);
                        yield return Wait(0.3f);
                        break;
                }
            }
            focusOn = null;
            yield return Wait(0.15f);
        }

        IEnumerator End(bool won)
        {
            if (coachStep >= 0 || (Real && outcome.NeedsCoach)) CoachDone(true);
            ended = true;
            actionsRow.gameObject.SetActive(false);
            whoText.text = "";
            Banner(won ? "Victory" : "Defeat", won ? UI.Gold : (Color)new Color32(255, 140, 130, 255));
            AudioManager.I.Sfx(won ? "victory" : "defeat");
            if (won)
            {
                // the winners rise and glow while the camera turns slowly in front of them
                focusOn = null;
                focusPoint = new Vector3(0, 1.8f, -4.4f); focusPitch = 12f; focusDist = 10f; victoryT = 0f;
                foreach (var kv in views)
                    if (kv.Key.isHero && !kv.Key.dead) { ModelAct(kv.Value, HeroAction.Victory, kv.Value.pivot.position); ChibiAct(kv.Value, "victory"); kv.Value.lift = HasModel(kv.Value) || HasChibi(kv.Value) ? 0f : 0.001f; CastAura(kv.Value, new Color(1f, 0.82f, 0.35f, 1f)); }
            }
            if (won && Real)
            {
                UltimateShow.MissionWon();
                var alive = eng.heroes.FindAll(h => h != null && !h.dead && h.hero != null);
                if (alive.Count > 0) VoiceLines.Win(alive[Random.Range(0, alive.Count)].hero);
            }
            float t = 0;
            while (t < (won ? 3.0f : 1.4f)) { t += Time.unscaledDeltaTime; yield return null; }
            if (Real) { yield return outcome.Finish(won); yield break; }   // the real rewards and results (shared with the 2D battle)
            var notes = new List<string>
            {
                "This is the Battle Simulation Prototype: the same rules as real battles, in a 3D arena with cards standing in for 3D models.",
                "No stamina was used and nothing is saved or rewarded."
            };
            ResultsUI.Show(root, won, null, "Prototype  ·  " + stage.id + " " + stage.displayName, null, null, notes,
                new ResultsUI.Btn("Home", () => GameRoot.I.Navigate(ScreenId.Home)), default(ResultsUI.Btn),
                new ResultsUI.Btn("Fight again", () => GameRoot.I.Navigate(ScreenId.Battle3D)));
        }

        void Banner(string text, Color c)
        {
            if (bannerText == null) return;
            bannerText.text = text.ToUpperInvariant();
            bannerText.color = c;
            var g = bannerGroup;
            UI.Tween(1.3f, k => { if (g != null) g.alpha = k < 0.15f ? k / 0.15f : k > 0.75f ? 1f - (k - 0.75f) / 0.25f : 1f; });
        }

        /// <summary>A number or word rising from a card and fading.</summary>
        /// <summary>The combo counter: punches in at the right of the screen while one action keeps hitting.</summary>
        void Combo(int n)
        {
            if (comboText == null) return;
            comboText.text = n + " HITS";
            var rt = comboText.rectTransform; var g = comboGroup;
            UI.Tween(1.1f, k =>
            {
                if (rt == null) return;
                rt.localScale = Vector3.one * (k < 0.1f ? 1.6f - k * 6f : 1f);
                g.alpha = k > 0.7f ? 1f - (k - 0.7f) / 0.3f : 1f;
            });
        }

        void Popup(View v, string text, Color c, int size, float lift = 0f, bool arc = false, bool jolt = false)
        {
            if (v == null || cam == null) return;
            var t = UI.Text(popups, text, size, c, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(420, 70);
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.85f); o.effectDistance = new Vector2(2, -2);
            Vector3 world = v.pivot.position + new Vector3(Random.Range(-0.4f, 0.4f), 2.9f * (v.unit.isBoss ? 1.45f : 1f) + lift, 0);
            var rt = t.rectTransform;
            float drift = Random.Range(60f, 150f) * (Random.value < 0.5f ? -1f : 1f);
            UI.Tween(1.0f, k =>
            {
                if (rt == null) return;
                Vector2 p;
                if (!ScreenToLocal(world, out p)) { rt.gameObject.SetActive(false); return; }
                if (arc)
                {
                    // the number is knocked off the card, falls, bounces once
                    float tt = k * 1.0f, vy = 520f, g = 1500f, floor = -60f;
                    float y = vy * tt - 0.5f * g * tt * tt;
                    float tLand = (vy + Mathf.Sqrt(vy * vy - 2f * g * floor)) / g;
                    if (tt > tLand) { float t2 = tt - tLand; y = floor + Mathf.Max(0f, 0.32f * vy * t2 - 0.5f * g * t2 * t2); }
                    var shakeOff = jolt && k < 0.3f ? new Vector2(Mathf.Sin(k * 160f) * 6f, 0) : Vector2.zero;
                    rt.anchoredPosition = p + new Vector2(drift * tt, y) + shakeOff;
                }
                else rt.anchoredPosition = p + new Vector2(0, 90 * k);
                t.color = new Color(c.r, c.g, c.b, k > 0.6f ? 1f - (k - 0.6f) / 0.4f : 1f);
                rt.localScale = Vector3.one * (k < 0.12f ? 0.6f + k * 4f : 1.08f - k * 0.08f);
            }, () => { if (rt != null) Object.Destroy(rt.gameObject); });
        }

        bool ScreenToLocal(Vector3 worldPos, out Vector2 local)
        {
            local = Vector2.zero;
            var sp = cam.WorldToScreenPoint(worldPos);
            if (sp.z <= 0) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, new Vector2(sp.x, sp.y), null, out local);
        }

        // =====================================================================
        // per frame: camera orbit, input, cards facing the camera, overheads
        // =====================================================================

        public override void Update()
        {
            if (world == null || cam == null) return;
            if (LoadingScreen.Covering) return;   // its opening waits for the loading card to lift
            HandleInput();
            UpdateCamera();
            float time = Time.unscaledTime, realDt = Time.unscaledDeltaTime;
            float dt = Paused ? 0f : realDt;   // an open panel holds the battle still
            UpdateImpact(realDt);
            foreach (var f in flames)
            {
                // flames always face the camera and flicker
                f.rotation = Quaternion.LookRotation(f.position - cam.transform.position);
                float fl = 1f + Mathf.Sin(time * 13f + f.position.x) * 0.06f + Mathf.Sin(time * 7.3f + f.position.z) * 0.05f;
                f.localScale = new Vector3(fl, fl * 1.05f, 1f);
            }
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                var f = effects[i];
                if (f.t == null) { effects.RemoveAt(i); continue; }
                f.age += dt * Speed;
                float k = Mathf.Clamp01(f.age / f.life);
                f.step(f, k);
                if (k >= 1f) { Object.Destroy(f.t.gameObject); effects.RemoveAt(i); }
            }
            if (slowMo > 0) slowMo -= dt;
            UpdateEnvironment(realDt, time);
            foreach (var kv in views)
            {
                var v = kv.Value;
                if (v.pivot == null) continue;
                if (v.aura != null)
                {
                    bool ready = eng != null && !v.unit.dead && (v.unit.energy >= v.unit.ultCost || v.lift > 0f);
                    if (v.aura.gameObject.activeSelf != ready) v.aura.gameObject.SetActive(ready);
                    if (ready)
                    {
                        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 3.2f + v.bobSeed);
                        v.aura.localScale = new Vector3(1f + 0.08f * pulse, 1f + 0.06f * pulse, 1f);
                        var ac = v.auraR.material.color; ac.a = 0.45f + 0.35f * pulse; v.auraR.material.color = ac;
                    }
                }
                // the card turns to face the camera around its upright axis
                var to = v.card.position - cam.transform.position; to.y = 0;
                if (to.sqrMagnitude > 0.001f) v.card.rotation = Quaternion.LookRotation(to) * CardSway(v, time);
                UpdateCardLife(v, time, dt);
                // idle bob, lunge toward the target, hurt shake, falling over when defeated
                Vector3 pos = v.home;
                if (v.rise < 1f)
                {
                    v.rise = Mathf.Min(1f, v.rise + dt * 1.6f);
                    float r = 1f - (1f - v.rise) * (1f - v.rise);
                    pos += new Vector3(0, -2.8f * (1f - r), 0);
                }
                float sc0 = v.unit.isBoss ? 1.45f : 1f;
                if (v.lift > 0f)
                {
                    v.lift = Mathf.Min(1f, v.lift + dt * 0.9f);
                    float lk = v.lift * v.lift * (3f - 2f * v.lift);
                    pos += new Vector3(0, 0.7f * lk + Mathf.Sin(time * 2.2f + v.bobSeed) * 0.08f * lk, 0);
                }
                if (v.punch > 0) v.punch = Mathf.Max(0, v.punch - dt * 5f);
                v.card.localScale = Vector3.one * sc0 * (1f + 0.12f * Mathf.Min(1f, v.punch));
                if (v.emblem != null)
                {
                    v.emblem.gameObject.SetActive(!v.unit.dead);
                    v.emblem.position = v.pivot.position + new Vector3(0, 2.5f * sc0 + 0.25f + Mathf.Sin(time * 2f + v.bobSeed) * 0.08f, 0);
                    v.emblem.rotation = Quaternion.LookRotation(v.emblem.position - cam.transform.position);
                }
                if (!v.unit.dead)
                {
                    // status auras
                    float pulse = 0.5f + 0.5f * Mathf.Sin(time * 4f + v.bobSeed);
                    bool shielded = v.unit.shield > 0 || v.unit.defending;
                    if (v.shieldR != null)
                    {
                        if (v.shieldR.gameObject.activeSelf != shielded) v.shieldR.gameObject.SetActive(shielded);
                        if (shielded) { var c = v.shieldR.material.color; c.a = 0.35f + 0.25f * pulse; v.shieldR.material.color = c; }
                    }
                    if (v.enrageR != null)
                    {
                        bool hot = v.unit.enraged;
                        if (v.enrageR.gameObject.activeSelf != hot) v.enrageR.gameObject.SetActive(hot);
                        if (hot) { var c = v.enrageR.material.color; c.a = 0.4f + 0.3f * Mathf.Abs(Mathf.Sin(time * 9f)); v.enrageR.material.color = c; v.enrageR.transform.localScale = new Vector3(1f + 0.06f * pulse, 1f + 0.1f * pulse, 1); }
                    }
                    if (v.unit.poisonTurns > 0 && (v.poisonTick -= dt) <= 0) { v.poisonTick = 0.28f; Mote(v, new Color(0.45f, 0.95f, 0.35f, 1f), 0.3f, 1.4f); }
                    if ((v.unit.sealLeft > 0 || v.unit.ultSealed > 0) && (v.sealTick -= dt) <= 0) { v.sealTick = 0.32f; Mote(v, UI.Amethyst, 0.26f, 0.9f); }
                    if (v.unit.Burning && (v.burnTick -= dt) <= 0) { v.burnTick = 0.5f / v.unit.burnStacks; Mote(v, UI.Ember, 0.3f, 1.2f); }
                    if (v.unit.wardTurns > 0 && (v.wardTick -= dt) <= 0) { v.wardTick = 0.45f; Mote(v, UI.GoldBright, 0.22f, 1.0f); }
                    if (v.unit.paralyzed > 0 && (v.shockTick -= dt) <= 0) { v.shockTick = 0.18f; Mote(v, new Color(1f, 0.92f, 0.3f, 1f), 0.22f, 0.5f); }
                }
                else
                {
                    if (v.shieldR != null) v.shieldR.gameObject.SetActive(false);
                    if (v.enrageR != null) v.enrageR.gameObject.SetActive(false);
                }
                if (v.lunge > 0)
                {
                    v.lunge = Mathf.Max(0, v.lunge - dt * 4.5f * Speed);
                    float k = Mathf.Sin((1f - v.lunge) * Mathf.PI);
                    pos = Vector3.Lerp(v.home, v.lungeTo, 0.55f * k);
                }
                if (v.hurt > 0)
                {
                    v.hurt = Mathf.Max(0, v.hurt - dt * 3f);
                    pos += new Vector3(Mathf.Sin(time * 70f) * 0.12f * v.hurt, 0, 0);
                }
                float bob = v.die < 0 ? Mathf.Sin(time * 1.7f + v.bobSeed) * 0.06f : 0f;
                v.pivot.position = pos + new Vector3(0, HasChibi(v) ? 0f : bob, 0);   // a chibi breathes in his own acting
                UpdateChibi(v, dt, time);
                Color tint = v.unit.Tint;
                tint = LowHpFlicker(v.unit, tint, time);
                if (v.hurt > 0) tint = Color.Lerp(tint, new Color(1f, 0.35f, 0.3f, 1f), v.hurt);
                if (v.die >= 0)
                {
                    v.die = Mathf.Min(1f, v.die + dt * 1.6f);
                    v.card.localRotation = Quaternion.Euler(-80f * v.die, 0, 0) * Quaternion.identity;
                    var to2 = v.card.position - cam.transform.position; to2.y = 0;
                    if (to2.sqrMagnitude > 0.001f) v.card.rotation = Quaternion.LookRotation(to2) * Quaternion.Euler(-80f * v.die, 0, 0);
                    tint.a = 1f - v.die * 0.85f;
                }
                // torch-lit: the card takes the colour of nearby fires and spell flashes
                var lit = CardLight(v);
                tint = new Color(tint.r * lit.r, tint.g * lit.g, tint.b * lit.b, tint.a);
                if (v.art != null) v.art.material.color = tint;
                if (v.frame != null) { var fc = new Color(lit.r, lit.g, lit.b, v.die >= 0 ? 1f - v.die * 0.85f : 1f); v.frame.material.color = fc; }
                if (v.die < 0) Parallax(v);
                // the overhead follows the card's top
                if (v.hud != null && v.hud.gameObject.activeSelf)
                {
                    Vector2 p;
                    bool vis = ScreenToLocal(v.pivot.position + new Vector3(0, 2.75f * (v.unit.isBoss ? 1.45f : 1f) + 0.5f, 0), out p);
                    // keep the name and bars clear of the title and turn order at the top
                    float topLimit = overlay.rect.height * 0.5f - 250f;
                    v.hud.anchoredPosition = new Vector2(p.x, Mathf.Min(p.y + 30f, topLimit));
                    v.hud.localScale = vis ? Vector3.one : Vector3.zero;
                }
            }
            UpdatePreview(time);
            UpdateMarkers(time);
            UpdateHum(realDt);
            UpdateReflection();
        }

        void UpdateCamera()
        {
            if (cam == null) return;
            UltimateCameraMove();
            pitch = Mathf.Clamp(pitch, 8f, 62f);
            dist = Mathf.Clamp(dist, 8f, 22f);
            float s = shake > 0 ? shake * (Settings.ReduceMotion ? 0.25f : 1f) : 0;
            if (shake > 0) shake = Mathf.Max(0, shake - Time.unscaledDeltaTime * 1.5f);
            if (victoryT >= 0f)
            {
                victoryT += Time.unscaledDeltaTime / 6f;
                focusYaw = 140f + 80f * Mathf.Min(1f, victoryT);
                if (victoryT > 1f) victoryT = 1f;   // stays here behind the results
            }
            if (sweepT >= 0f)
            {
                // a new wave: the camera glides across the enemies from left to right
                sweepT += Time.unscaledDeltaTime / 1.8f;
                focusYaw = Mathf.Lerp(-32f, 32f, sweepT);
                if (sweepT >= 1f) sweepT = -1f;
            }
            focusBlend = Mathf.MoveTowards(focusBlend, FocusActive ? 1f : 0f, Time.unscaledDeltaTime * (FocusActive ? 2.4f : 1.6f));
            float e = focusBlend * focusBlend * (3f - 2f * focusBlend);   // smooth in and out
            float y = Mathf.LerpAngle(yaw, focusYaw, e), pi = Mathf.Lerp(pitch, focusPitch, e), di = Mathf.Lerp(dist, focusDist, e) - zoomKick * 1.6f;
            // the cinematic bars and dimming follow the close-up (not the wave sweep)
            if (barTop != null)
            {
                float bh = 110f * (focusOn != null ? e : (sweepT >= 0 ? 0f : e));
                barTop.sizeDelta = new Vector2(800, bh); barBottom.sizeDelta = new Vector2(800, bh);   // 800 wider: past the safe area
                dimmer.color = new Color(0, 0, 0, 0.32f * (focusOn != null ? e : 0f));
                overheadGroup.alpha = 1f - 0.85f * (focusOn != null ? e : 0f);
            }
            var rot = Quaternion.Euler(pi, y + SideYaw, 0);
            var target = Vector3.Lerp(focus, focusPoint, e) + new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * 0.15f * s;
            var wanted = target + rot * new Vector3(0, 0, -di);
            // keep the camera inside the wall
            var flat = new Vector3(wanted.x, 0, wanted.z);
            if (flat.magnitude > WallRadius - 1.2f) { flat = flat.normalized * (WallRadius - 1.2f); wanted = new Vector3(flat.x, wanted.y, flat.z); }
            cam.transform.position = Vector3.Lerp(cam.transform.position, wanted, Mathf.Clamp01(Time.unscaledDeltaTime * 10f));
            cam.transform.rotation = Quaternion.LookRotation(target - cam.transform.position);
        }

        /// <summary>One finger (or the mouse) dragged on empty space orbits; two fingers pinch to zoom;
        /// a short tap on an enemy card targets it. Touches that start on a button or panel are left to the UI.</summary>
        void HandleInput()
        {
            if (GameRoot.I.ModalOpen) { dragging = false; return; }
            var es = EventSystem.current;
            // the camera only moves while the player is choosing an action; during attacks and
            // close-ups it stays where the battle puts it (taps on enemies still pick the target)
            bool canMove = waiting && !FocusActive && !ended;
            if (Input.touchCount >= 2)
            {
                if (!canMove) { pinchLast = 0; dragging = false; return; }
                var a = Input.GetTouch(0); var b = Input.GetTouch(1);
                float d = (a.position - b.position).magnitude;
                if (pinchLast > 0) dist -= (d - pinchLast) * 0.02f * ProtoSettings.Sensitivity;
                pinchLast = d;
                dragging = false;
                return;
            }
            pinchLast = 0;
            bool down, held, up; Vector2 pos; int finger;
            if (Input.touchCount == 1)
            {
                var t = Input.GetTouch(0);
                pos = t.position; finger = t.fingerId;
                down = t.phase == TouchPhase.Began;
                up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                held = !up;
            }
            else
            {
                pos = Input.mousePosition; finger = -1;
                down = Input.GetMouseButtonDown(0); held = Input.GetMouseButton(0); up = Input.GetMouseButtonUp(0);
                float wheel = Input.mouseScrollDelta.y;
                if (wheel != 0 && canMove) dist -= wheel * 0.8f;
            }
            if (down)
            {
                bool overUi = es != null && (finger >= 0 ? es.IsPointerOverGameObject(finger) : es.IsPointerOverGameObject());
                if (overUi) return;
                dragging = true; dragMoved = false; dragStart = dragLast = pos; dragFinger = finger;
                pressStart = Time.unscaledTime; longFired = false;
            }
            if (!dragging) return;
            if (held && !up)
            {
                var delta = pos - dragLast;
                if ((pos - dragStart).magnitude > 18f) dragMoved = true;
                // press and hold on a card for its info
                if (!dragMoved && !longFired && Time.unscaledTime - pressStart > 0.5f)
                {
                    var held2 = UnitAt(pos);
                    if (held2 != null) { longFired = true; dragging = false; ShowUnitInfo(held2); return; }
                }
                if (dragMoved && canMove)
                {
                    float scale = 1920f / Mathf.Max(1, Screen.width);
                    yaw += delta.x * 0.22f * scale * ProtoSettings.Sensitivity;
                    pitch -= delta.y * 0.12f * scale * ProtoSettings.Sensitivity;
                }
                dragLast = pos;
            }
            if (up)
            {
                dragging = false;
                if (!dragMoved && !longFired) TapAt(pos);
            }
        }

        /// <summary>The fighter whose card is under a screen point, if any.</summary>
        BattleUnit UnitAt(Vector2 screenPos)
        {
            var ray = cam.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0));
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 200f) || hit.collider == null) return null;
            foreach (var kv in views)
                if (kv.Value.card != null && hit.collider.transform == kv.Value.card && !kv.Key.dead) return kv.Key;
            return null;
        }

        /// <summary>A tap on an enemy targets it (a second tap shows its info); a tap on a hero shows theirs.</summary>
        void TapAt(Vector2 screenPos)
        {
            var u = UnitAt(screenPos);
            if (u == null) return;
            if (u.isHero || u == selected) { ShowUnitInfo(u); return; }
            selected = u;
            AudioManager.I.Sfx("click");
            RefreshHud();
        }
    }

    /// <summary>Procedural meshes for the arena (floor, wall, sky, mountains, cards). Every face is double-sided.</summary>
    public static partial class Meshes
    {
        class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<Color> c = new List<Color>();
            public readonly List<int> t = new List<int>();
            public int V(Vector3 p, Vector3 normal, Vector2 u, Color col) { v.Add(p); n.Add(normal); uv.Add(u); c.Add(col); return v.Count - 1; }
            public void Tri(int a, int b, int d) { t.Add(a); t.Add(b); t.Add(d); t.Add(a); t.Add(d); t.Add(b); }
            public void Quad(int a, int b, int d, int e) { Tri(a, b, d); Tri(a, d, e); }
            public Mesh Build()
            {
                var m = new Mesh();
                if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        public static Mesh Disc(float r, int seg, float uvScale, int rings = 1)
        {
            var b = new Builder();
            int c0 = b.V(Vector3.zero, Vector3.up, Vector2.zero, Color.white);
            int row = seg + 1;
            for (int j = 1; j <= rings; j++)
            {
                float rr = r * j / rings;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    var p = new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                    b.V(p, Vector3.up, new Vector2(p.x / uvScale, p.z / uvScale), Color.white);
                }
            }
            for (int i = 0; i < seg; i++) b.Tri(c0, c0 + 2 + i, c0 + 1 + i);
            for (int j = 1; j < rings; j++)
            {
                int inner = 1 + (j - 1) * row, outer = 1 + j * row;
                for (int i = 0; i < seg; i++) b.Quad(inner + i, outer + i, outer + i + 1, inner + i + 1);
            }
            return b.Build();
        }

        public static Mesh Annulus(float r0, float r1, int seg, float uvScale)
        {
            var b = new Builder();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                b.V(d * r0, Vector3.up, new Vector2(d.x * r0 / uvScale, d.z * r0 / uvScale), Color.white);
                b.V(d * r1, Vector3.up, new Vector2(d.x * r1 / uvScale, d.z * r1 / uvScale), Color.white);
            }
            for (int i = 0; i < seg; i++) b.Quad(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2);
            return b.Build();
        }

        public static Mesh Wall(float r, float h, int seg, float uvScale, int rows = 1)
        {
            var b = new Builder();
            float circ = Mathf.PI * 2f * r;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                float u = (i / (float)seg) * circ / uvScale;
                for (int j = 0; j <= rows; j++)
                {
                    float y = h * j / rows;
                    b.V(d * r + new Vector3(0, y, 0), -d, new Vector2(u, y / uvScale), Color.white);
                }
            }
            int col = rows + 1;
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < rows; j++)
                    b.Quad(i * col + j, i * col + j + 1, (i + 1) * col + j + 1, (i + 1) * col + j);
            return b.Build();
        }

        public static Mesh Box(float w, float h, float d, float uvScale)
        {
            var b = new Builder();
            var hw = w * 0.5f; var hd = d * 0.5f;
            Vector3[] n = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left, Vector3.up };
            foreach (var nn in n)
            {
                Vector3 up = nn == Vector3.up ? Vector3.forward : Vector3.up;
                Vector3 side = Vector3.Cross(up, nn);
                float sw = (nn == Vector3.right || nn == Vector3.left) ? hd : hw;
                float sh = nn == Vector3.up ? hd : h * 0.5f;
                Vector3 centre = nn == Vector3.up ? new Vector3(0, h, 0) : new Vector3(nn.x * hw, h * 0.5f, nn.z * hd);
                int a = b.V(centre - side * sw - up * sh, nn, new Vector2(0, 0), Color.white);
                int c = b.V(centre - side * sw + up * sh, nn, new Vector2(0, sh * 2 / uvScale), Color.white);
                int e = b.V(centre + side * sw + up * sh, nn, new Vector2(sw * 2 / uvScale, sh * 2 / uvScale), Color.white);
                int f = b.V(centre + side * sw - up * sh, nn, new Vector2(sw * 2 / uvScale, 0), Color.white);
                b.Quad(a, c, e, f);
            }
            return b.Build();
        }

        /// <summary>A sky hemisphere seen from inside, shaded from the zenith colour down to the horizon colour.</summary>
        public static Mesh Dome(float r, int seg, int rings, Color zenith, Color horizon)
        {
            var b = new Builder();
            for (int j = 0; j <= rings; j++)
            {
                float el = (j / (float)rings) * Mathf.PI * 0.5f;   // 0 at the horizon
                var col = Color.Lerp(horizon, zenith, Mathf.Pow(j / (float)rings, 0.7f));
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    var p = new Vector3(Mathf.Cos(a) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(a) * Mathf.Cos(el)) * r + new Vector3(0, -8f, 0);
                    b.V(p, -p.normalized, Vector2.zero, col);
                }
            }
            // a skirt below the horizon so no gap shows under the mountains
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                b.V(new Vector3(Mathf.Cos(a) * r, -40f, Mathf.Sin(a) * r), Vector3.up, Vector2.zero, horizon);
            }
            int row = seg + 1;
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++) b.Quad(j * row + i, (j + 1) * row + i, (j + 1) * row + i + 1, j * row + i + 1);
            int sk = (rings + 1) * row;
            for (int i = 0; i < seg; i++) b.Quad(sk + i, i, i + 1, sk + i + 1);
            return b.Build();
        }

        /// <summary>A ring of jagged peaks around the horizon (vertex-coloured, darker at the base).</summary>
        public static Mesh Mountains(float r, int seg, float minH, float maxH, int seed, Color baseCol, Color topCol)
        {
            var b = new Builder();
            var rng = new System.Random(seed);
            float prev = minH;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                float hgt = i == seg ? minH : Mathf.Lerp(prev, minH + (float)rng.NextDouble() * (maxH - minH), 0.6f);
                prev = hgt;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                b.V(d * r + new Vector3(0, -6f, 0), -d, Vector2.zero, baseCol);
                b.V(d * r + new Vector3(0, hgt, 0), -d, Vector2.zero, topCol);
            }
            for (int i = 0; i < seg; i++) b.Quad(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2);
            return b.Build();
        }

        /// <summary>A quad standing in the XY plane, centred at x, from y = 0 (or centred on y when yCentre is 0.5).</summary>
        public static Mesh Quad(float w, float h, float yCentre)
        {
            var b = new Builder();
            float y0 = -h * yCentre;
            int a = b.V(new Vector3(-w / 2, y0, 0), Vector3.back, new Vector2(0, 0), Color.white);
            int c = b.V(new Vector3(-w / 2, y0 + h, 0), Vector3.back, new Vector2(0, 1), Color.white);
            int d = b.V(new Vector3(w / 2, y0 + h, 0), Vector3.back, new Vector2(1, 1), Color.white);
            int e = b.V(new Vector3(w / 2, y0, 0), Vector3.back, new Vector2(1, 0), Color.white);
            b.Quad(a, c, d, e);
            return b.Build();
        }

        /// <summary>A flat quad lying on the floor (XZ plane), centred.</summary>
        public static Mesh FlatQuad(float w, float d = -1f)
        {
            if (d < 0) d = w;
            var b = new Builder();
            int a = b.V(new Vector3(-w / 2, 0, -d / 2), Vector3.up, new Vector2(0, 0), Color.white);
            int c = b.V(new Vector3(-w / 2, 0, d / 2), Vector3.up, new Vector2(0, 1), Color.white);
            int e = b.V(new Vector3(w / 2, 0, d / 2), Vector3.up, new Vector2(1, 1), Color.white);
            int f = b.V(new Vector3(w / 2, 0, -d / 2), Vector3.up, new Vector2(1, 0), Color.white);
            b.Quad(a, c, e, f);
            return b.Build();
        }

        /// <summary>A standing card showing a sprite (its own part of the texture), bottom edge at y0, centred at x.</summary>
        /// <summary>The part of a sprite that a w × h card shows (cropped to the card's shape, not stretched).</summary>
        public static Rect CardUV(float w, float h, Sprite sprite)
        {
            float u0 = 0, v0 = 0, u1 = 1, v1 = 1;
            if (sprite != null && sprite.texture != null)
            {
                var r = sprite.textureRect;
                float tw = sprite.texture.width, th = sprite.texture.height;
                u0 = r.x / tw; v0 = r.y / th; u1 = (r.x + r.width) / tw; v1 = (r.y + r.height) / th;
                float sa = r.width / Mathf.Max(1f, r.height), ca = w / h;
                if (sa > ca) { float cut = (u1 - u0) * (1f - ca / sa) * 0.5f; u0 += cut; u1 -= cut; }
                else if (sa < ca) { float cut = (v1 - v0) * (1f - sa / ca); v0 += cut * 0.7f; v1 -= cut * 0.3f; }
            }
            return new Rect(u0, v0, u1 - u0, v1 - v0);
        }

        /// <summary>A centred quad showing one rectangle of a texture (a shard of a broken card).</summary>
        public static Mesh SubQuad(float w, float h, float u0, float v0, float u1, float v1)
        {
            var b = new Builder();
            int a = b.V(new Vector3(-w / 2, -h / 2, 0), Vector3.back, new Vector2(u0, v0), Color.white);
            int c = b.V(new Vector3(-w / 2, h / 2, 0), Vector3.back, new Vector2(u0, v1), Color.white);
            int d = b.V(new Vector3(w / 2, h / 2, 0), Vector3.back, new Vector2(u1, v1), Color.white);
            int e = b.V(new Vector3(w / 2, -h / 2, 0), Vector3.back, new Vector2(u1, v0), Color.white);
            b.Quad(a, c, d, e);
            return b.Build();
        }

        public static Mesh Card(float w, float h, Sprite sprite, float y0, float x)
        {
            var b = new Builder();
            float u0 = 0, v0 = 0, u1 = 1, v1 = 1;
            if (sprite != null && sprite.texture != null)
            {
                var r = sprite.textureRect;
                float tw = sprite.texture.width, th = sprite.texture.height;
                u0 = r.x / tw; v0 = r.y / th; u1 = (r.x + r.width) / tw; v1 = (r.y + r.height) / th;
                // fill the card without stretching: crop the sprite to the card's shape
                float sa = r.width / Mathf.Max(1f, r.height), ca = w / h;
                if (sa > ca) { float cut = (u1 - u0) * (1f - ca / sa) * 0.5f; u0 += cut; u1 -= cut; }
                else if (sa < ca) { float cut = (v1 - v0) * (1f - sa / ca); v0 += cut * 0.7f; v1 -= cut * 0.3f; }
            }
            int a = b.V(new Vector3(x - w / 2, y0, 0), Vector3.back, new Vector2(u0, v0), Color.white);
            int c = b.V(new Vector3(x - w / 2, y0 + h, 0), Vector3.back, new Vector2(u0, v1), Color.white);
            int d = b.V(new Vector3(x + w / 2, y0 + h, 0), Vector3.back, new Vector2(u1, v1), Color.white);
            int e = b.V(new Vector3(x + w / 2, y0, 0), Vector3.back, new Vector2(u1, v0), Color.white);
            b.Quad(a, c, d, e);
            return b.Build();
        }
    }
}
