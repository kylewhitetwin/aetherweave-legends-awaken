using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// A hero's chibi battle sprite set (Resources/BattleSprites/&lt;hero id&gt;_chibi: set.json plus one PNG per pose),
    /// loaded once and shared. Chibis replace the battle cards (owner, 22 Dec 2026): a hero with a set fights as his
    /// chibi in the 2D and 3D battles while Settings.ChibiBattle is on; a hero without one keeps his card.
    /// </summary>
    public class ChibiSet
    {
        public const string Folder = "BattleSprites";
        public readonly string id;
        public readonly SpriteSetJson data;
        public readonly Dictionary<string, SpritePoseJson> poses = new Dictionary<string, SpritePoseJson>();
        public readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();

        static readonly Dictionary<string, ChibiSet> cache = new Dictionary<string, ChibiSet>();

        ChibiSet(string id, SpriteSetJson data) { this.id = id; this.data = data; }

        /// <summary>The set with this folder name, or null. Cached (a missing set is remembered as missing).</summary>
        public static ChibiSet Load(string setId)
        {
            if (string.IsNullOrEmpty(setId)) return null;
            ChibiSet s;
            if (cache.TryGetValue(setId, out s)) return s;
            s = null;
            var ta = Resources.Load<TextAsset>(Folder + "/" + setId + "/set");
            if (ta != null)
            {
                var d = JsonUtility.FromJson<SpriteSetJson>(ta.text);
                if (d != null && d.poses != null)
                {
                    s = new ChibiSet(setId, d);
                    foreach (var p in d.poses)
                    {
                        var t = Resources.Load<Texture2D>(Folder + "/" + setId + "/" + p.id);
                        if (t == null) continue;
                        t.wrapMode = TextureWrapMode.Clamp;
                        s.poses[p.id] = p; s.tex[p.id] = t;
                    }
                    if (!s.poses.ContainsKey("idle")) s = null;
                    else
                    {
                        // an enemy set has four poses (idle, attack, hurt, downed): his one attack pose stands in for
                        // the strike and for a boss's special; everything else falls back as for a hero (ChibiActor.Step)
                        foreach (var alias in new[] { "strike", "skill", "ultimate" })
                            if (!s.poses.ContainsKey(alias) && s.poses.ContainsKey("attack")) { s.poses[alias] = s.poses["attack"]; s.tex[alias] = s.tex["attack"]; }
                    }
                }
            }
            cache[setId] = s;
            return s;
        }

        /// <summary>An enemy drawn as one picture (EnemyPuppet): a set with that one picture for every pose, facing left. heightPx: how many
        /// of its pixels make a chibi's height; feet: where he stands (pixels from the top).</summary>
        public static ChibiSet OnePicture(string id, Texture2D t, float heightPx, float feet)
        {
            if (t == null) return null;
            float n = t.width; var p = new SpritePoseJson { id = "idle", anchor = new[] { n * 0.5f, feet }, bbox = new[] { n * 0.02f, 0f, n * 0.98f, feet }, neck = new float[0], claws = new float[0] };
            var s = new ChibiSet(id, new SpriteSetJson { name = id, hero = id, canvas = t.width, heightPx = heightPx, facing = "left", poses = new[] { p } });
            s.poses["idle"] = p; s.tex["idle"] = t; return s;
        }

        /// <summary>The hero's chibi set, or null when he has none or the battle style is Cards.</summary>
        public static ChibiSet ForHero(CharacterData h)
        {
            if (h == null || !Settings.ChibiBattle) return null;
            return Load(h.id + "_chibi");
        }

        /// <summary>
        /// An enemy's chibi set (owner, 22 Dec 2026: enemies with a set fight as chibis too), or null for his card. The
        /// same reuse as the cards: his own set first (&lt;enemy id&gt;_chibi, drawn facing left); a boss built on a hero
        /// (the Threadbound, Shadow Tezca, the Ghost Captain) borrows the hero's set, turned to face the heroes; a
        /// recoloured monster borrows the set of the monster whose card art he shares. Borrowed sets take the card's
        /// tint (the Threadbound violet when the card has none).
        /// </summary>
        public static ChibiSet ForEnemy(EnemyData e, out bool mirror, out Color tint)
        {
            mirror = false; tint = Color.white;
            if (e == null || !Settings.ChibiBattle) return null;
            var own = Load(e.id + "_chibi");
            if (own != null) return own;
            ChibiSet borrowed = null;
            if (e.bossHero != null) borrowed = Load(e.bossHero.id + "_chibi");
            else if (e.portrait != null && e.portrait.name != e.id) borrowed = Load(e.portrait.name + "_chibi");   // the art he shares
            if (borrowed == null) return null;
            mirror = !borrowed.FacesLeft;
            tint = e.tint.a > 0f && e.tint != Color.white ? e.tint : e.bossHero != null ? ThreadTint : Color.white;
            return borrowed;
        }

        /// <summary>The Threadbound look: the hero's colours pulled toward the moth weaver's violet.</summary>
        public static Color ThreadTint { get { return Color.Lerp(Color.white, UI.Amethyst, 0.38f); } }

        /// <summary>Whether the art faces left (enemy sets): his motion is mirrored so he lunges and recoils the right way.</summary>
        public bool FacesLeft { get { return data.facing == "left"; } }

        public bool Has(string pose) { return poses.ContainsKey(pose); }
        /// <summary>The first of these poses the set has (idle as the last resort).</summary>
        public string P(params string[] ids) { foreach (var i in ids) if (poses.ContainsKey(i)) return i; return "idle"; }
        public float Canvas { get { return data.canvas > 0 ? data.canvas : 1024f; } }
        /// <summary>Figure height in canvas pixels (feet to the top of the head in the idle pose).</summary>
        /// <summary>How tall he really is, as a share of HeightPx (a small hero's art leaves room over his head).</summary>
        public float Tall { get { SpritePoseJson p; if (data.facing == "left" && poses.Count == 1 || !poses.TryGetValue("idle", out p) || p.bbox == null || p.bbox.Length < 4 || p.anchor == null) return 1f; return Mathf.Clamp((p.anchor[1] - p.bbox[1]) / HeightPx, 0.72f, 1.1f); } }
        /// <summary>The top of his head in this pose, in canvas pixels from his feet (x right, y up); zero when the art doesn't say.</summary>
        public Vector2 Crown(string pose)
        {
            SpritePoseJson i, p; if (!poses.TryGetValue("idle", out i) || !poses.TryGetValue(pose, out p) || i.neck == null || p.neck == null || i.neck.Length < 2 || p.neck.Length < 2) return Vector2.zero;
            float head = Mathf.Clamp(i.neck[1] - i.bbox[1], 0f, HeightPx * 0.45f); return new Vector2(p.neck[0] - p.anchor[0], p.anchor[1] - p.neck[1] + head);
        }
        public float HeightPx { get { return data.heightPx > 0 ? data.heightPx : 900f; } }
        /// <summary>The hand-effect colour for this set (UIKit roles).</summary>
        public Color FxColor { get { return data.fx == "sparkle" ? UI.GoldBright : data.fx == "clover" ? UI.JadeBright : data.fx == "water" ? UI.Aether : data.fx == "arcane" ? UI.Amethyst : UI.Ember; } }
    }

    /// <summary>One frame of a chibi's acting: which pose, where (offset in "stage px", about 300 to his height,
    /// x toward the enemy, y up), squash, lean, the head's extra turn and bob (canvas px), and the look.</summary>
    public struct ChibiFrame
    {
        public string pose;
        public float x, y, sx, sy, lean, hr, hy, sat, alpha, flash;
        public Color fcol;
        public string label;
    }

    /// <summary>
    /// The chibi's acting, without any drawing: battle code calls Play("attack") and so on, then Step(dt) each frame
    /// and draws the frame it returns (ChibiGraphic in the 2D battle, ChibiBillboard in the 3D battle). Actions:
    /// entrance, attack, hurt, guard, dodge, cheer, skill, ultimate, revive, victory (loops). Lasting states: Down
    /// (lies in the downed pose, greyed), Stunned and Low (the stunned / idle_low pose instead of idle).
    /// Timings follow the Battle Sprite Test.
    /// </summary>
    public class ChibiActor
    {
        public readonly ChibiSet set;
        public bool ranged;
        string action = ""; float t, idleT;
        public bool Down, Stunned, Low, Celebrating;
        /// <summary>Shut: curled up behind his guard (the crab in its shell). Raised: he holds the top of his wind-up until he strikes (BattleTricks).</summary>
        public bool Shut, Raised; bool held;
        float springA, springV, prevX; bool havePrev;
        /// <summary>The head's lag behind the body (degrees), from how fast he moves sideways.</summary>
        public float HeadLag { get { return springA; } }
        /// <summary>The action now playing ("" when idling).</summary>
        public string Action { get { return action; } }
        /// <summary>Seconds into that action, and seconds of idling (both for EnemyPuppet).</summary>
        public float Seconds { get { return t; } }
        public float Life { get { return idleT; } }

        public ChibiActor(ChibiSet s) { set = s; ranged = s.data.ranged; idleT = Random.Range(0f, 3f); mirrorMotion = s.FacesLeft; }
        /// <summary>Left-facing art (an enemy): the offsets and leans come out mirrored, so "toward the enemy" is leftward.</summary>
        public bool mirrorMotion;

        /// <summary>Seconds each action takes before he is back to idle (victory loops).</summary>
        public static float Length(string a)
        {
            switch (a)
            {
                case "entrance": return 0.95f;
                case "attack": return 1.0f;
                case "hurt": return 0.8f;
                case "guard": return 0.9f;
                case "dodge": return 0.85f;
                case "cheer": return 1.4f;
                case "skill": return 1.6f;
                case "ultimate": return 2.0f;
                case "downed": return 1.2f;
                case "revive": return 0.6f;
                default: return 0f;
            }
        }
        /// <summary>When the blow of an attack lands, from the start of the action.</summary>
        public float ImpactAt { get { return ranged ? 0.36f : 0.3f; } }

        public void Play(string a)
        {
            if (a == "downed") { Down = true; Celebrating = false; }
            if (a == "revive") Down = false;
            if (a == "victory") { Celebrating = true; a = "victory"; }
            if (Down && a != "downed") return;   // a fallen hero doesn't act until revived
            action = a; t = 0f; held = false;
        }

        /// <summary>Advance by dt seconds and return the frame to draw.</summary>
        public ChibiFrame Step(float dt)
        {
            t += dt; idleT += dt;
            if (Raised && !Down) { if (action == "" || held) { action = "attack"; held = true; t = Mathf.Min(t, ImpactAt - 0.13f); } }
            else if (held) { held = false; if (action == "attack") action = ""; }
            var c = Frame();
            if (mirrorMotion) { c.x = -c.x; c.lean = -c.lean; c.hr = -c.hr; }
            if (!set.Has(c.pose)) c.pose = c.pose == "stunned" ? set.P("hurt") : c.pose == "idle_low" ? "idle" : set.P("idle");
            if (dt > 0)
            {
                float vx = havePrev ? (c.x - prevX) / dt : 0f;
                float target = Mathf.Clamp(-vx * 0.012f, -14f, 14f);
                // small steps, and never more than a tenth of a second: a stalled frame (a battle loading) used to throw the
                // spring to infinity, and from then on his whole mesh was invalid and he was invisible (27 Dec)
                float left = Mathf.Min(dt, 0.1f);
                while (left > 0f) { float h = Mathf.Min(left, 0.02f); springV += (60f * (target - springA) - 9f * springV) * h; springA += springV * h; left -= h; }
                if (float.IsNaN(springA) || float.IsInfinity(springA) || float.IsNaN(springV) || float.IsInfinity(springV)) springA = springV = 0f;
                prevX = c.x; havePrev = true;
            }
            return c;
        }

        static float SS(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        static float EOut(float u) { u = Mathf.Clamp01(u); return 1 - (1 - u) * (1 - u) * (1 - u); }
        static float EIn(float u) { u = Mathf.Clamp01(u); return u * u * u; }
        static float L(float a, float b, float u) { return a + (b - a) * u; }

        ChibiFrame Frame()
        {
            var c = new ChibiFrame { pose = "idle", sx = 1, sy = 1, sat = 1, alpha = 1, fcol = Color.white, label = "" };
            // a calm breath (owner, 23 Dec: "a little less bouncy in idle"): slower and about half the old size
            // (was 1.6 s, stretch 2.8%, head bob 10, head turn 2.2; low health 0.95 s at 1.7x)
            float per = Low ? 1.15f : 2.1f, amp = Low ? 1.4f : 1f;
            float ph = 2 * Mathf.PI * idleT / per;
            float bx = 1 - 0.007f * amp * Mathf.Sin(ph), by = 1 + 0.015f * amp * Mathf.Sin(ph);
            c.sx = bx; c.sy = by; c.hr = 1.3f * amp * Mathf.Sin(ph - 0.9f); c.lean = 0.8f * Mathf.Sin(ph * 0.5f);
            c.hy = -5.5f * amp * Mathf.Sin(ph - 0.7f);
            if (Stunned) { c.pose = "stunned"; c.lean = 7 * Mathf.Sin(idleT * 4.2f); c.hr = -6 * Mathf.Sin(idleT * 4.2f - 0.6f); c.hy = 0; }
            else if (Low) c.pose = "idle_low";
            if (Shut && action == "") { c.pose = set.P("guard", "hurt"); c.sx = 1.06f; c.sy = 0.84f + 0.01f * Mathf.Sin(ph); c.lean = 0f; c.hr = 0f; c.hy = 0f; }
            if (Celebrating && action == "") { action = "victory"; t = 0.62f + Mathf.Repeat(idleT, 2f); }

            float u = t, len = Length(action);
            if (action != "" && action != "victory" && action != "downed" && u >= len) action = "";
            string rec = set.P("recover", "idle");
            float dash = ranged ? 40f : 130f;
            switch (action)
            {
                case "entrance":
                    if (u < 0.6f) { c.pose = set.P("entrance", "victory"); float k = u / 0.6f; c.x = L(-300, 0, EOut(k)); c.y = 170 * Mathf.Sin(Mathf.PI * Mathf.Min(1, k * 0.5f + 0.5f)); c.sx = 0.92f; c.sy = 1.1f; c.lean = L(8, 0, k); c.hr = -4; c.hy = 0; }
                    else { c.pose = rec; float k = (u - 0.6f) / 0.35f; float land = Mathf.Exp(-k * 5) * Mathf.Cos(k * 14); c.sx = 1 + 0.16f * land; c.sy = 1 - 0.18f * land; c.hy = 14 * (1 - k); }
                    break;
                case "attack":
                    {
                        float wind = ImpactAt - 0.12f;
                        if (u < wind) { c.pose = "windup"; float k = EOut(u / (wind * 0.7f)); c.sx = L(1, 1.1f, k); c.sy = L(1, 0.88f, k); c.lean = L(0, -7, k); c.x = L(0, -22, k); c.hr = -4 * k; c.hy = 12 * k; }
                        else if (u < ImpactAt) { c.pose = u < ImpactAt - 0.05f ? "windup" : "strike"; float k = EIn((u - wind) / 0.12f); c.x = L(-22, dash, k); c.sx = 1.28f; c.sy = 0.82f; c.lean = 10; c.hr = 6; }
                        else if (u < ImpactAt + 0.3f) { c.pose = "strike"; float k = (u - ImpactAt) / 0.3f; c.x = dash + 16 * EOut(k); c.sx = L(0.9f, 1, EOut(k * 2)); c.sy = L(1.12f, 1, EOut(k * 2)); c.lean = L(8, 3, k); c.hr = L(5, 0, k); c.hy = 0; }
                        else { c.pose = rec; float k = (u - ImpactAt - 0.3f) / (len - ImpactAt - 0.3f); c.x = L(dash + 16, 0, SS(k)); c.y = (ranged ? 25 : 70) * Mathf.Sin(Mathf.PI * Mathf.Min(1, k * 1.2f)); c.lean = L(-6, 0, k); c.hr = -3; c.hy = 0; if (k > 0.8f) { float q = (k - 0.8f) / 0.2f; c.sx = L(1.12f, bx, q); c.sy = L(0.88f, by, q); } }
                        break;
                    }
                case "hurt":
                    if (u < 0.45f)
                    {
                        c.pose = "hurt"; float k = u / 0.45f;
                        c.x = -60 * EOut(Mathf.Min(1, u / 0.12f)) * (1 - SS((u - 0.12f) / 0.33f)); c.lean = -9 * (1 - SS(k)); c.hr = -8 * (1 - SS(k)); c.hy = 0;
                        c.sx = L(0.88f, 1, EOut(k)); c.sy = L(1.1f, 1, EOut(k)); c.flash = Mathf.Max(0, 1 - u / 0.16f) * 0.55f; c.fcol = UI.Red;
                    }
                    else { c.pose = rec; float k = (u - 0.45f) / 0.35f; c.sx = L(1.08f, bx, EOut(k)); c.sy = L(0.92f, by, EOut(k)); c.hy = 8 * (1 - k); }
                    break;
                case "guard":
                    if (u < 0.6f)
                    {
                        c.pose = set.P("guard", "hurt"); float k = u;
                        c.x = -30 * EOut(Mathf.Min(1, k / 0.08f)) * (1 - SS((k - 0.1f) / 0.4f));
                        float sq = Mathf.Exp(-k * 10) * Mathf.Cos(k * 30);
                        c.sx = 1 + 0.1f * sq; c.sy = 1 - 0.1f * sq; c.lean = -4 * (1 - SS(k / 0.4f)); c.hr = 0; c.hy = 0;
                        if (k < 0.1f) { c.flash = 0.35f * (1 - k / 0.1f); c.fcol = UI.Parchment; }
                    }
                    else { c.pose = rec; float k = (u - 0.6f) / 0.3f; c.sx = L(1.06f, bx, EOut(k)); c.sy = L(0.94f, by, EOut(k)); }
                    break;
                case "dodge":
                    if (u < 0.55f) { c.pose = set.P("dodge", "windup"); float k = u / 0.55f; c.x = -100 * Mathf.Sin(Mathf.PI * Mathf.Min(1, k * 1.6f) * 0.5f) * (1 - SS((k - 0.55f) / 0.45f)); c.y = 46 * Mathf.Sin(Mathf.PI * Mathf.Min(1, k * 1.8f)); c.lean = -10 * (1 - SS(k)); c.sx = 0.94f; c.sy = 1.06f; c.hr = -5 * (1 - k); c.hy = 0; }
                    else { c.pose = rec; float k = (u - 0.55f) / 0.3f; c.sx = L(1.1f, bx, EOut(k)); c.sy = L(0.9f, by, EOut(k)); }
                    break;
                case "cheer":
                    if (u < 0.12f) { float k = EOut(u / 0.12f); c.sx = L(1, 1.1f, k); c.sy = L(1, 0.88f, k); c.hy = 12 * k; }
                    else if (u < 1.1f) { c.pose = set.P("cheer", "victory"); float k = u - 0.12f; float pop = Mathf.Exp(-k * 8) * Mathf.Cos(k * 24); c.sx = 1 - 0.1f * pop; c.sy = 1 + 0.14f * pop; c.y = 26 * Mathf.Sin(Mathf.PI * Mathf.Min(1, k / 0.35f)); c.hr = 3 * Mathf.Sin(k * 7); c.hy = -6 * Mathf.Abs(Mathf.Sin(k * 7)); c.lean = 0; }
                    else { c.pose = rec; float k = (u - 1.1f) / 0.3f; c.sx = L(1.06f, bx, EOut(k)); c.sy = L(0.94f, by, EOut(k)); }
                    break;
                case "skill":
                case "ultimate":
                    {
                        bool ult = action == "ultimate";
                        float wind = ult ? 0.45f : 0.35f, peakEnd = len - 0.35f;
                        if (u < wind)
                        {
                            float k = EOut(u / wind);
                            if (set.Has("skill_windup")) { c.pose = "skill_windup"; c.sx = L(1, 1.06f, k); c.sy = L(1, 0.92f, k); c.hy = 6 * k; c.x = ult ? 4 * Mathf.Sin(u * 70) * k : 0; }
                            else { c.sx = L(1, 1.12f, k); c.sy = L(1, 0.86f, k); c.hy = 16 * k; }
                        }
                        else if (u < peakEnd)
                        {
                            c.pose = ult ? set.P("ultimate", "skill") : "skill"; float k = u - wind;
                            float pop = Mathf.Exp(-k * 9) * Mathf.Cos(k * 26) * (ult ? 1.3f : 1f);
                            c.sx = 1 - 0.12f * pop; c.sy = 1 + 0.16f * pop; c.y = (ult ? 40 : 22) * EOut(k / 0.3f) + 3 * Mathf.Sin(k * 7);
                            c.hr = 2 * Mathf.Sin(k * 6); c.hy = -6 * Mathf.Sin(k * 7 + 1); c.lean = 0;
                        }
                        else { c.pose = rec; float k = (u - peakEnd) / 0.35f; c.sx = L(1.1f, bx, EOut(k)); c.sy = L(0.9f, by, EOut(k)); c.y = (ult ? 40 : 22) * (1 - EOut(k * 2)); }
                        break;
                    }
                case "downed":
                    if (u < 0.32f) { c.pose = "hurt"; float k = u / 0.32f; c.x = -40 * EOut(k); c.lean = -12 * EOut(k); c.flash = Mathf.Max(0, 1 - u / 0.14f) * 0.45f; c.fcol = UI.Red; c.hr = -10 * EOut(k); c.hy = 0; }
                    else
                    {
                        c.pose = set.P("downed", "hurt"); float k = u - 0.32f;
                        c.x = -40 - 30 * EOut(k / 0.3f);
                        c.y = k < 0.18f ? 60 * (1 - EOut(k / 0.18f)) : (k < 0.34f ? 14 * Mathf.Sin(Mathf.PI * (k - 0.18f) / 0.16f) : 0);
                        if (k < 0.18f) { c.sx = 0.94f; c.sy = 1.06f; }
                        else if (k < 0.34f) { c.sx = 1.1f; c.sy = 0.9f; }
                        else { c.sx = L(1.06f, 1, EOut((k - 0.34f) / 0.2f)); c.sy = L(0.94f, 1, EOut((k - 0.34f) / 0.2f)); }
                        c.lean = 0; c.hr = 0; c.hy = 0;
                        c.sat = L(1, 0.45f, SS((k - 0.5f) / 0.9f)); c.alpha = L(1, 0.85f, SS((k - 0.6f) / 0.9f));
                    }
                    break;
                case "revive":
                    {
                        float k = EOut(u / 0.35f); c.x = L(-70, 0, k); float pop = Mathf.Exp(-u * 8) * Mathf.Cos(u * 22);
                        c.sx = 1 - 0.1f * pop; c.sy = 1 + 0.14f * pop; c.sat = L(0.6f, 1, k); c.alpha = L(0.85f, 1, k);
                        break;
                    }
                case "victory":
                    if (u < 0.16f) { float k = EOut(u / 0.16f); c.sx = L(1, 1.14f, k); c.sy = L(1, 0.84f, k); c.hy = 16 * k; }
                    else if (u < 0.62f) { c.pose = "victory"; float k = (u - 0.16f) / 0.46f; c.y = 120 * Mathf.Sin(Mathf.PI * k); if (k < 0.45f) { c.sx = 0.88f; c.sy = 1.15f; } else { c.sx = 0.96f; c.sy = 1.05f; } c.hr = -5 * Mathf.Sin(Mathf.PI * k); c.hy = 0; c.lean = 0; }
                    else
                    {
                        c.pose = "victory"; float k = u - 0.62f; float land = Mathf.Exp(-k * 7) * Mathf.Cos(k * 20);
                        c.sx = 1 + 0.14f * land; c.sy = 1 - 0.16f * land; c.y = k > 0.5f ? 4 * Mathf.Abs(Mathf.Sin(k * 5.5f)) : 0;
                        c.hr = 2.5f * Mathf.Sin(k * 5.5f); c.hy = -6 * Mathf.Abs(Mathf.Sin(k * 5.5f)); c.lean = 0;
                    }
                    break;
                default:
                    if (Down) { c.pose = set.P("downed", "hurt"); c.x = -70; c.y = 0; c.sx = c.sy = 1; c.lean = c.hr = c.hy = 0; c.sat = 0.45f; c.alpha = 0.85f; }
                    break;
            }
            return c;
        }
    }

    /// <summary>
    /// The bendable sprite: a grid over the pose's drawn box. Each vertex follows the body map, blending into the
    /// head map above the neck (smoothstep over a band), so the head can nod and lag on its own. Positions come out in
    /// canvas pixels (y down) relative to the feet anchor; callers scale them into their own space.
    /// </summary>
    public static class ChibiMesh
    {
        public const int Grid = 14;

        /// <summary>A 2D affine map in canvas pixels (y down): x' = a x + b y + c, y' = d x + e y + f.</summary>
        public struct Aff
        {
            public float a, b, c, d, e, f;
            public static Aff Make(float tx, float ty, float rotDeg, float sx, float sy)
            {
                float cs = Mathf.Cos(rotDeg * Mathf.Deg2Rad), sn = Mathf.Sin(rotDeg * Mathf.Deg2Rad);
                return new Aff { a = cs * sx, b = -sn * sy, c = tx, d = sn * sx, e = cs * sy, f = ty };
            }
            public static Aff operator *(Aff p, Aff q)
            {
                return new Aff { a = p.a * q.a + p.b * q.d, b = p.a * q.b + p.b * q.e, c = p.a * q.c + p.b * q.f + p.c, d = p.d * q.a + p.e * q.d, e = p.d * q.b + p.e * q.e, f = p.d * q.c + p.e * q.f + p.f };
            }
            public Vector2 Apply(Vector2 v) { return new Vector2(a * v.x + b * v.y + c, d * v.x + e * v.y + f); }
        }

        /// <summary>The body map for a frame (feet anchor at the origin), and the head map if the pose has a neck.</summary>
        public static Aff Body(SpritePoseJson p, ChibiFrame c, out Aff? head, float headLag)
        {
            var body = Aff.Make(0, 0, c.lean, c.sx, c.sy) * Aff.Make(-p.anchor[0], -p.anchor[1], 0, 1, 1);
            head = null;
            if (p.neck != null && p.neck.Length == 2)
                head = body * Aff.Make(p.neck[0], p.neck[1] + c.hy, c.hr + headLag, 1, 1) * Aff.Make(-p.neck[0], -p.neck[1], 0, 1, 1);
            return body;
        }

        /// <summary>Fills verts (canvas px, y down, feet at 0) and uvs for the pose; both are (Grid+1)^2 long.</summary>
        public static void Build(ChibiSet set, string pose, ChibiFrame c, float headLag, Vector2[] verts, Vector2[] uvs)
        {
            var p = set.poses[pose]; int n = Grid + 1; float cv = set.Canvas;
            Aff? head; var body = Body(p, c, out head, headLag);
            float band = 0.055f * cv;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = Mathf.Lerp(p.bbox[0], p.bbox[2], i / (float)Grid), y = Mathf.Lerp(p.bbox[1], p.bbox[3], j / (float)Grid);
                    var px = new Vector2(x, y); var q = body.Apply(px);
                    if (head.HasValue)
                    {
                        float w = Mathf.Clamp01((p.neck[1] + band - y) / (2 * band)); w = w * w * (3 - 2 * w);
                        q = Vector2.Lerp(q, head.Value.Apply(px), w);
                    }
                    verts[j * n + i] = q; uvs[j * n + i] = new Vector2(x / cv, 1f - y / cv);
                }
        }

        /// <summary>Triangle indices for the grid (two per cell).</summary>
        public static int[] Triangles()
        {
            int n = Grid + 1; var tri = new int[Grid * Grid * 6]; int k = 0;
            for (int j = 0; j < Grid; j++)
                for (int i = 0; i < Grid; i++)
                {
                    int a = j * n + i, b = a + 1, c = a + n, d = c + 1;
                    tri[k++] = a; tri[k++] = c; tri[k++] = d; tri[k++] = a; tri[k++] = d; tri[k++] = b;
                }
            return tri;
        }

        /// <summary>A hand point of the pose, mapped by the frame (canvas px, y down, feet at 0).</summary>
        public static Vector2 Hand(SpritePoseJson p, ChibiFrame c, int i)
        {
            Aff? head; var body = Body(p, c, out head, 0f);
            return body.Apply(new Vector2(p.claws[i], p.claws[i + 1]));
        }
    }
}
