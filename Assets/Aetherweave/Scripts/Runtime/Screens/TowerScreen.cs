using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// A battle tower as a real tower (Kyle, 1 Jan 2027, from a picture he approved): floors of carved stone to drag up and down, torches lit
    /// on every floor he has cleared, curtains down above, steps from one ledge to the next, and his hero on the floor that comes next with
    /// its enemies waiting at the door. Starlit Ascent stands by night and its doors hold the Threadbound; Prism Spire by day, each door
    /// in its floor's colour. Right: the floor he looks at. Coming back after a win, the torches light and the hero climbs.
    /// Starlit has 100 floors: only those in sight are built. Laid out on a 1920x1080 frame from its top-left corner, like the Serpent Roots. The stone is Resources/BattleHud/tower_*.png
    /// (Tools/art/tower/bake_tower.py).
    /// </summary>
    public partial class TowerScreen : GameScreen
    {
        [AutoStaticsCleanup] static readonly Dictionary<string, int> selectedFloor = new Dictionary<string, int>();
        /// <summary>How many floors were cleared when he last stood here: one fewer than now means the climb is still to be shown.</summary>
        [AutoStaticsCleanup] static readonly Dictionary<string, int> stoodAt = new Dictionary<string, int>();
        readonly TowerData t;

        public TowerScreen(TowerData t) { this.t = t; }
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return t != null ? t.music : null; } }

        int Selected
        {
            get
            {
                int s;
                if (!selectedFloor.TryGetValue(t.id, out s)) s = Mathf.Min(TowerSys.Cleared(t), t.floors.Count - 1);
                return Mathf.Clamp(s, 0, Mathf.Max(0, t.floors.Count - 1));
            }
            set { selectedFloor[t.id] = value; }
        }

        // ------------------------------------------------------------------ sizes, on the frame
        const float ViewX = 92f, ViewW = 920f, ViewH = 1080f, FloorH = 192f, BossH = 280f, Sky = 190f, Foot = 96f, Mid = ViewW * 0.5f;

        class Tier { public RectTransform rt, folk; public Image lit, mark; public Image[] flames; public Text no; public float top, high; public bool boss; public int side; }
        readonly List<Tier> tiers = new List<Tier>();
        RectTransform frame, content, stones, hero, panel; int litTo; bool boosts; ScrollRect scroll; Material bound; Image sel;
        int cleared, from = 0, to = -1;
        float climb = -1f; int climbTo; bool burned;

        static void At(RectTransform rt, float x, float y, float w, float h) { ResultsUI.At(rt, x, y, w, h); }
        static Text Line(Transform p, string s, int size, Color c, float x, float y, float w, float h, bool title = false, TextAnchor a = TextAnchor.MiddleCenter) { return ResultsUI.Line(p, s, size, c, x, y, w, h, title, a); }
        static Sprite Stone(string n) { return Resources.Load<Sprite>("BattleHud/tower_" + n); }
        static Image Pic(Transform p, Sprite s, float x, float y, float w, float h, string name) { var i = UI.Image(p, Color.white, s, name); i.type = Image.Type.Simple; i.raycastTarget = false; At(i.rectTransform, x, y, w, h); return i; }
        bool Day { get { return t.rule == TowerRule.SingleElement; } }
        bool Boss(int i) { return (i + 1) % 5 == 0; }

        public override void Build()
        {
            if (t == null || t.floors.Count == 0) { GameRoot.I.Navigate(ScreenId.Events); return; }
            tiers.Clear(); from = 0; to = -1; climb = -1f; hero = null;
            cleared = TowerSys.Cleared(t);
            int stood; if (!stoodAt.TryGetValue(t.id, out stood)) stood = cleared;
            bool rises = cleared == stood + 1 && !Settings.ReduceMotion; stoodAt[t.id] = cleared;
            if (rises) Selected = Mathf.Min(cleared, t.floors.Count - 1);

            var sky = UI.Cover(root, t.background, Day ? Color.white : new Color(0.80f, 0.80f, 0.92f, 1f));
            sky.rectTransform.localScale = new Vector3(1.12f, 1.12f, 1f);   // a little closer: the lamps in the picture's corners stay outside
            frame = ResultsUI.Frame(root, "Tower");
            var sh = Shader.Find("Aetherweave/ChibiSpriteUI"); if (bound != null) Object.Destroy(bound); bound = null;
            if (sh != null) { bound = new Material(sh); bound.SetColor("_Bound", new Color(0.62f, 0.36f, 1f, 1f)); }

            BuildTower(rises ? stood : cleared);
            Header();
            Beads();
            panel = UI.Node("Floor", frame); At(panel, 1040, 30, 850, 1020);
            DrawPanel();
            ScrollTo(rises ? stood : Selected);
            if (rises) { climb = 0f; climbTo = cleared; burned = false; }
        }

        // ------------------------------------------------------------------ the tower

        void BuildTower(int lit)
        {
            var view = UI.Node("Climb", frame); At(view, ViewX, 0, ViewW, ViewH);
            var grab = view.gameObject.AddComponent<Image>(); grab.color = new Color(0, 0, 0, 0); view.gameObject.AddComponent<RectMask2D>();
            scroll = view.gameObject.AddComponent<ScrollRect>(); content = UI.Node("Stones", view);
            int n = t.floors.Count; float y = Sky; for (int i = n - 1; i >= 0; i--) y += Boss(i) ? BossH : FloorH;
            UI.Place(content, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(ViewW, y + Foot));
            scroll.content = content; scroll.viewport = view; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Elastic; scroll.scrollSensitivity = 60; scroll.decelerationRate = 0.12f;

            var shade = Pic(content, UI.Soft, -120, Sky - 90, ViewW + 240, y - Sky + 260, "Shade"); shade.color = new Color(0, 0, 0, Day ? 0.35f : 0.6f);
            var foot = Pic(content, UI.White, 30, y, ViewW - 60, Foot + 400, "Foot"); foot.color = Day ? new Color(0.20f, 0.15f, 0.11f, 1f) : new Color(0.05f, 0.05f, 0.09f, 1f);
            stones = UI.Node("Floors", content); At(stones, 0, 0, ViewW, y); litTo = lit;
            for (int i = 0; i < n; i++) tiers.Add(null);
            float top = Sky;
            for (int i = n - 1; i >= 0; i--) { var r = new Tier { boss = Boss(i), top = top, side = i % 2 == 0 ? 1 : -1 }; r.high = r.boss ? BossH : FloorH; tiers[i] = r; top += r.high; }
            hero = UI.Node("Climber", content); UI.Place(hero, new Vector2(0, 1), new Vector2(0.5f, 0), Stand(Mathf.Min(lit, n - 1)), new Vector2(178, 178));
            DrawClimber();
            sel = Pic(content, UI.White, 0, 0, 10, 10, "Chosen"); sel.color = new Color(1f, 0.84f, 0.45f, 0.04f);
            for (int k = 0; k < 4; k++)   // a thin gold line all round the floor he looks at
            {
                var e = UI.Image(sel.transform, UI.Gold, UI.White, "Edge"); e.raycastTarget = false; var q = e.rectTransform; bool lies = k < 2; float far = k % 2;
                q.anchorMin = lies ? new Vector2(0, far) : new Vector2(far, 0); q.anchorMax = lies ? new Vector2(1, far) : new Vector2(far, 1); q.pivot = lies ? new Vector2(0.5f, far) : new Vector2(far, 0.5f);
                q.anchoredPosition = Vector2.zero; q.sizeDelta = lies ? new Vector2(0, 4) : new Vector2(4, 0);
            }
            MoveMark();
        }

        /// <summary>Builds one floor. Only the floors in sight stand (a hundred would be too many at once): see StepFloors.</summary>
        void Raise(int i)
        {
            int idx = i; var f = t.floors[i]; var r = tiers[i]; string hour = Day ? "day_" : "night_", kind = (r.boss ? "boss_" : "floor_") + hour;
            r.rt = UI.Node("Floor" + (i + 1), stones); At(r.rt, 0, r.top, ViewW, r.high);
            if (i > 0 && tiers[i - 1].rt != null) r.rt.SetAsFirstSibling();   // a lower floor's steps reach over the ledge above it
            var dark = Turned(Pic(r.rt, Stone(kind + "dark"), 0, 0, ViewW, r.high, "Dark"), r); UI.Click(dark, () => Pick(idx), true);
            r.lit = Turned(Pic(r.rt, Stone(kind + "lit"), 0, 0, ViewW, r.high, "Lit"), r);
            // the light that moves: one glow to each torch, and his element in the doorway of a one-element tower
            float tx = r.boss ? 151f : 115f, ty = r.high - (r.boss ? 150f : 120f); r.flames = new Image[3];
            for (int k = 0; k < 2; k++) { r.flames[k] = Pic(r.rt, UI.Soft, Mid + (k == 0 ? -tx : tx) - 110, ty - 110, 220, 220, "Glow"); r.flames[k].color = new Color(1f, 0.55f, 0.2f, 0f); }
            if (Day)
            {
                var c = ElementInfo.Color(f.requiredElement); var g = Pic(r.rt, UI.Soft, Mid - 130, r.high - (r.boss ? 250 : 190), 260, r.boss ? 290 : 220, "Element"); g.color = new Color(c.r, c.g, c.b, 0.62f); r.flames[2] = g;
            }
            r.folk = UI.Node("Folk", r.rt); UI.Fill(r.folk);
            Number(r, i, i < litTo); SetLit(r, i < litTo ? 1f : 0f);
            if (i >= cleared || i >= litTo) Folk(i);
        }

        /// <summary>The stone is drawn with its steps on the right; every other floor is turned round.</summary>
        static Image Turned(Image i, Tier r) { if (!r.boss && r.side < 0) { var rt = i.rectTransform; rt.pivot = new Vector2(0.5f, 1); rt.anchoredPosition = new Vector2(Mid, 0); rt.localScale = new Vector3(-1, 1, 1); } return i; }

        void Number(Tier r, int i, bool done)
        {
            bool open = TowerSys.Unlocked(t, i), next = i == cleared; float x = r.boss ? 96f : Mid - r.side * 302f, y = r.boss ? 66f : r.high - 86f;
            var disc = Pic(r.rt, UI.Circle, x - 48, y - 48, 96, 96, "Disc"); disc.color = new Color(0.07f, 0.05f, 0.05f, 0.97f);
            var ring = Pic(r.rt, Resources.Load<Sprite>("UI/Relic/reward_ring"), x - 62, y - 62, 124, 124, "Ring"); ring.color = done || next ? Color.white : r.boss ? new Color(0.95f, 0.50f, 0.42f, 1f) : new Color(0.55f, 0.57f, 0.70f, 1f);
            r.no = Line(r.rt, (i + 1).ToString(), 46, done || next ? UI.GoldBright : r.boss ? (Color)new Color32(255, 176, 160, 255) : (Color)new Color32(172, 174, 200, 255), x - 42, y - 32, 84, 62, true); r.no.fontStyle = FontStyle.Bold;
            r.mark = Pic(r.rt, Resources.Load<Sprite>(done ? "UI/Relic/ctl_check" : "UI/Relic/sym_lock"), x + 26, y + 18, 42, 42, "State"); r.mark.preserveAspect = true; r.mark.enabled = done || !open;
            if (r.boss) { var tag = Line(r.rt, done ? "Boss beaten" : "Boss", 26, new Color32(255, 196, 176, 255), 166, 44, 150, 40, true, TextAnchor.MiddleLeft); tag.fontStyle = FontStyle.Bold; }
            if (Day) { var e = UI.ElementIcon(r.rt, t.floors[i].requiredElement, 48); e.raycastTarget = false; At(e.rectTransform, x - 66, y - 66, 48, 48); }
        }

        static void SetLit(Tier r, float k) { var c = r.lit.color; c.a = k; r.lit.color = c; r.lit.enabled = k > 0.01f; }

        /// <summary>Where the climber stands on a floor: his feet, counted from the top of the stones.</summary>
        Vector2 Stand(int i) { var r = tiers[i]; return new Vector2(Mid - (r.boss ? 272f : r.side * 196f), -(r.top + r.high - 3f)); }

        /// <summary>His own figure on the tower; drawn again whenever the team changes.</summary>
        void DrawClimber()
        {
            if (hero == null) return; UI.Clear(hero); var who = Climber(); if (who == null) return; var own = Game.Owned(who.id);
            var halo = Pic(hero, UI.Soft, -60, -40, 300, 260, "Halo"); halo.color = new Color(1f, 0.74f, 0.36f, 0.6f);
            ResultsUI.Figure(hero, new ResultsUI.Hero { c = who, costume = own != null ? own.costume : 0 }, "idle", 89, 178, 178, 0, false, Color.white);
        }

        /// <summary>The first of his team who may climb here, else whoever keeps him company at home.</summary>
        CharacterData Climber()
        {
            var f = t.floors[Selected];
            foreach (var c in Game.Team()) if (t.Allows(c, f)) return c;
            foreach (var c in Game.Team()) return c;
            return null;
        }

        // ---------- who waits at the doors (only on the floors in sight)

        void StepFloors()
        {
            if (content == null) return;
            float y = content.anchoredPosition.y; int a = tiers.Count, b = -1;
            for (int i = 0; i < tiers.Count; i++) { var r = tiers[i]; if (r.top + r.high > y - 220f && r.top < y + ViewH + 220f) { a = Mathf.Min(a, i); b = Mathf.Max(b, i); } }
            if (a == from && b == to) return;
            for (int i = from; i <= to; i++) if (i < a || i > b) { var r = tiers[i]; if (r.rt != null) Object.Destroy(r.rt.gameObject); r.rt = null; r.lit = null; r.folk = null; r.flames = null; }
            from = a; to = b;
            for (int i = a; i <= b; i++) if (tiers[i].rt == null) Raise(i);
        }

        void Folk(int i)
        {
            var r = tiers[i]; var st = t.floors[i].stage; if (st == null || st.waves.Count == 0) return;
            var l = new List<EnemyData>(); EnemyData lead = null;
            foreach (var e in st.waves[st.waves.Count - 1].enemies) { if (e == null) continue; if (e.isBoss && lead == null) lead = e; else if (!e.threadbound && l.Contains(e)) continue; else l.Add(e); }
            float dim = TowerSys.Unlocked(t, i) ? 1f : 0.62f, foot = r.high - 3f; int n = l.Count;
            for (int k = 0; k < n; k++)
            {
                // round a leader: two to each side; else close together at the door, the middle ones in front
                float x = lead != null ? Mid + (k % 2 == 0 ? -1 : 1) * (104f + 50f * (k / 2)) : Mid + r.side * 34f + (k - (n - 1) * 0.5f) * (n > 3 ? 52f : 74f);
                Waiting(r.folk, l[k], x, foot, lead != null ? 150f : 142f, dim);
            }
            if (lead != null) Waiting(r.folk, lead, Mid, foot, 222f, dim);
        }

        void Waiting(Transform p, EnemyData e, float x, float foot, float side, float dim)
        {
            string id = e.id; bool flip = false; var tex = Resources.Load<Texture2D>("BattleSprites/" + id + "_chibi/idle");
            if (tex == null && e.bossHero != null) { tex = Resources.Load<Texture2D>("BattleSprites/" + e.bossHero.id + "_chibi/idle"); flip = true; }
            if (tex == null && e.portrait != null) tex = Resources.Load<Texture2D>("BattleSprites/" + e.portrait.name + "_chibi/idle");
            var sh = Pic(p, UI.Soft, x - side * 0.30f, foot - side * 0.07f, side * 0.60f, side * 0.13f, "Shadow"); sh.color = new Color(0, 0, 0, 0.55f);
            if (tex == null) { float z = side * 0.62f; DungeonScreen.Face(p, e, x - z * 0.5f, foot - z - 12f, z, UI.GoldDeep, dim < 1f); return; }
            var raw = UI.Node(e.displayName, p).gameObject.AddComponent<RawImage>(); raw.texture = tex; raw.raycastTarget = false;
            UI.Place(raw.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.045f), new Vector2(x, -foot), new Vector2(side, side)); if (flip) raw.uvRect = new Rect(1, 0, -1, 1);
            bool shadow = e.threadbound && bound != null; if (shadow) raw.material = bound;
            var c = shadow ? Color.white : e.threadbound ? new Color(0.36f, 0.27f, 0.62f, 1f) : e.bossHero != null ? ChibiSet.ThreadTint : e.tint.a > 0f ? e.tint : Color.white; raw.color = new Color(c.r * dim, c.g * dim, c.b * dim, 1f);
            var m = raw.gameObject.AddComponent<ResultsMotion>(); m.breathe = true; m.seed = Mathf.RoundToInt(x);
        }

        // ------------------------------------------------------------------ round the tower

        void Header()
        {
            var shade = UI.Image(frame, Color.white, UI.White, "Top"); shade.raycastTarget = false; At(shade.rectTransform, -600, 126, 3200, 60); var lid = UI.Image(frame, new Color(0.03f, 0.025f, 0.05f, 0.96f), UI.White, "Lid"); lid.raycastTarget = true; At(lid.rectTransform, -600, -300, 3200, 426); var g = shade.gameObject.AddComponent<UIGradient>(); g.top = new Color(0.03f, 0.025f, 0.05f, 0.96f); g.bottom = new Color(0.03f, 0.025f, 0.05f, 0f);
            var back = UI.Button(frame, "‹ Towers", EventsScreen.OpenTowers, BtnStyle.Dark, 30); At((RectTransform)back.transform, 30, 22, 232, 104);
            var name = Line(frame, t.displayName, 54, UI.Gold, 288, 18, 700, 68, true, TextAnchor.MiddleLeft); name.fontStyle = FontStyle.Bold;
            string rule = t.rule == TowerRule.MaxRarity ? t.RuleText(t.floors[0]) : t.subtitle;
            Line(frame, rule + "   ·   " + cleared + " of " + t.floors.Count + " floors cleared", 26, UI.Parchment, 290, 84, 720, 40, false, TextAnchor.MiddleLeft);
        }

        /// <summary>
        /// The whole climb as one bar, in the carved art of a hero's Ascension track (Rail/asc_*; Kyle, 2 Jan 2027): a pearl for every fifth
        /// floor, a gem for every tenth, the sun gem at the top; gold as far as he has climbed. Tap one to go there.
        /// </summary>
        void Beads()
        {
            int n = t.floors.Count; const float X = 36f, Top = 176f, Bottom = 1046f; System.Func<int, float> y = i => Bottom - (Bottom - Top) * (i + 0.5f) / n;
            float last = y(n - 1), up = y(Mathf.Min(cleared, n - 1)); Bar("asc_line_empty", X, last, Bottom); if (cleared > 0) Bar("asc_line_full", X, up, Bottom);
            int nextTen = (cleared / 10 + 1) * 10 - 1;
            for (int i = 0; i < n; i++)
            {
                if (!Boss(i) && i != n - 1) continue;
                int idx = i; bool done = i < cleared, top = i == n - 1, gem = top || i % 10 == 9; float z = top ? 66f : gem ? 50f : 30f;
                var b = Pic(frame, Asc(top ? (done ? "asc_star_gem_full" : "asc_star_gem_empty") : gem ? (done ? "asc_gem_full" : i == nextTen ? "asc_gem_next" : "asc_gem_empty") : done ? "asc_pip_full" : "asc_pip_empty"), X - z * 0.5f, y(i) - z * 0.5f, z, z, "Floor" + (i + 1)); b.preserveAspect = true;
                if (gem) Line(frame, (i + 1).ToString(), 22, done ? UI.GoldLight : UI.Parchment, X + (top ? 30f : 24f), y(i) - 15, 42, 30, true, TextAnchor.MiddleLeft);
                Tap(idx, y(i), (Bottom - Top) / n * 5f);
            }
            if (cleared < n)   // the floor he is on
            {
                var glow = Pic(frame, UI.Soft, X - 34, up - 34, 68, 68, "Here"); glow.color = new Color(1f, 0.80f, 0.36f, 0.75f);
                if (!Boss(cleared)) { Pic(frame, Asc("asc_pip_full"), X - 15, up - 15, 30, 30, "You").preserveAspect = true; Tap(cleared, up, 30f); }
            }
        }
        static Sprite Asc(string n) { return Resources.Load<Sprite>("Rail/" + n); }
        void Bar(string art, float x, float top, float bottom) { var b = UI.Image(frame, Color.white, Asc(art), "Bar"); b.type = Image.Type.Simple; b.raycastTarget = false; UI.Place(b.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(x, -(top + bottom) * 0.5f), new Vector2(bottom - top, 16)); b.rectTransform.localEulerAngles = new Vector3(0, 0, 90); }
        void Tap(int i, float y, float tall) { var tap = UI.Image(frame, new Color(0, 0, 0, 0), null, "Tap"); At(tap.rectTransform, 2, y - tall * 0.5f, 88, tall); UI.Click(tap, () => { Pick(i); glide = true; held = 0.25f; goal = Offset(i); }, true); }

        // ------------------------------------------------------------------ the floor he looks at

        void Pick(int i) { if (climb >= 0f) return; Selected = i; MoveMark(); DrawPanel(); }

        void MoveMark()
        {
            var r = tiers[Selected]; At(sel.rectTransform, 24, r.top + 36, ViewW - 48, r.high - 36);
        }

        void DrawPanel()
        {
            UI.Clear(panel);
            int i = Selected; var f = t.floors[i]; var st = f.stage; bool done = i < cleared, open = TowerSys.Unlocked(t, i), shadows = st != null && st.waves.Count > 0 && st.waves[0].enemies.Exists(e => e != null && e.threadbound);
            var back = UI.Image(panel, new Color(0.07f, 0.05f, 0.036f, 0.95f), UI.Rounded, "Panel"); back.raycastTarget = true; UI.Fill(back.rectTransform); UI.Trim(back, Color.white);
            const float X = 46f, Wide = 758f;
            var head = Line(panel, "Floor " + (i + 1) + (Boss(i) ? "  ·  Boss" : ""), 54, Boss(i) ? (Color)new Color32(255, 170, 130, 255) : UI.Gold, X, 26, 520, 66, true, TextAnchor.MiddleLeft); head.fontStyle = FontStyle.Bold;
            Line(panel, done ? "Cleared" : "No stamina needed", 27, new Color32(176, 226, 158, 255), X + Wide - 260, 40, 260, 42, false, TextAnchor.MiddleRight);
            if (!string.IsNullOrEmpty(f.title)) Line(panel, f.title, 38, UI.GoldLight, X, 92, Wide - 290, 50, true, TextAnchor.MiddleLeft);
            int waves = st != null ? st.waves.Count : 0; string what = shadows ? st.waves[0].enemies.Count + " Threadbound" : waves + (waves == 1 ? " wave" : " waves");
            Line(panel, (st != null ? "Enemy level " + st.level + "   ·   " + (Day && shadows ? ElementInfo.Name(f.requiredElement) + " heroes only" : what) : "") + (Day && !shadows ? "   ·   " + t.RuleText(f) : ""), 27, UI.Parchment, X, string.IsNullOrEmpty(f.title) ? 96 : 140, Wide - 290, 40, false, TextAnchor.MiddleLeft);
            Rule(190);
            var drop = UI.Button(panel, boosts ? "Close" : shadows ? "Stats and boosts" : "Stats", () => { boosts = !boosts; DrawPanel(); }, boosts ? BtnStyle.Gold : BtnStyle.Dark, 21); At((RectTransform)drop.transform, X + Wide - 270, 96, 270, 84);
            if (boosts) { Boosts(f, st, shadows); Go(i, f, st, done, open, X, Wide); return; }

            // who waits
            var foes = new List<EnemyData>(); if (st != null) foreach (var w in st.waves) foreach (var e in w.enemies) if (e != null && !foes.Contains(e)) foes.Add(e);
            foes.Sort((a, b) => b.isBoss.CompareTo(a.isBoss)); int n = Mathf.Min(6, foes.Count); float step = Wide / Mathf.Max(n, 5), size = Mathf.Min(118f, step - 18f);
            Head("Waiting for you", 202);
            for (int k = 0; k < n; k++)
            {
                var e = foes[k]; float x = X + Wide * 0.5f + (k - (n - 1) * 0.5f) * step;
                var face = DungeonScreen.Face(panel, e, x - size * 0.5f, 246, size, e.isBoss ? (Color)UI.Red : e.threadbound ? new Color(0.60f, 0.42f, 0.95f, 1f) : UI.GoldDeep); HeroInfoPopups.TapArea(face, () => HeroInfoPopups.ShowEnemy(e));
                var ei = UI.ElementIcon(panel, e.element, 36); ei.raycastTarget = false; At(ei.rectTransform, x + size * 0.5f - 32, 242, 36, 36);
                Line(panel, e.threadbound && e.bossHero != null ? e.bossHero.ShortName : e.displayName, 23, UI.Parchment, x - step * 0.5f + 3, 246 + size + 4, step - 6, 34);
            }
            Rule(414);

            // what it pays
            Head(done ? "Prizes taken" : "First clear", 424); int m = f.rewards != null ? f.rewards.Count : 0; float rs = Wide / Mathf.Max(m, 4);
            for (int k = 0; k < m; k++)
            {
                var w = f.rewards[k]; if (w == null) continue; float x = X + Wide * 0.5f + (k - (m - 1) * 0.5f) * rs, z = Mathf.Min(84f, rs - 16f); var ic = AccountScreen.IconFor(w.kind);
                var glow = Pic(panel, UI.Soft, x - 74, 452, 148, 120, "Glow"); glow.color = new Color(1f, 0.74f, 0.36f, done ? 0.10f : 0.30f);
                if (ic != null) { var im = Pic(panel, ic, x - z * 0.5f, 466, z, 84, "Prize"); im.preserveAspect = true; if (done) im.color = new Color(0.5f, 0.5f, 0.5f, 1f); }
                Line(panel, EventSys.RewardText(null, w.kind, w.amount), 21, done ? UI.Mute : UI.Parchment, x - rs * 0.5f + 2, 550, rs - 6, 56);
            }
            Rule(608);

            // his team, and the door
            Head("Your team", 618); var team = UI.Node("Team", panel); At(team, X + (Wide - 650f) * 0.5f, 660, 660, 186); UI.VLayout(team, 0, 0);
            Widgets.MiniTeam(team, () => { DrawClimber(); DrawPanel(); }, c => t.Allows(c, f), null, null, false, true);
            string problem = TowerSys.TeamProblem(t, i);
            Line(panel, !open ? "Clear floor " + i + " first." : problem != null ? problem : done ? "You have been here: no prizes the second time." : "Your team is ready.", 25, !open ? UI.Mute : problem != null ? (Color)new Color32(255, 154, 138, 255) : (Color)new Color32(176, 226, 158, 255), X, 852, Wide, 38);
            Go(i, f, st, done, open, X, Wide);
        }

        /// <summary>The bottom row: his team's two buttons and the door.</summary>
        void Go(int i, TowerFloor f, StageData st, bool done, bool open, float X, float Wide)
        {
            string problem = TowerSys.TeamProblem(t, i); float left = X;
            if (Unlocks.Has(Feature.BuildTeam))
            {
                var auto = UI.Button(panel, "Auto", () => { int got = Game.AutoTeam(c => t.Allows(c, f)); AudioManager.I.Sfx("buff"); GameRoot.I.Toast(got == 0 ? "None of your heroes may fight on this floor." : "Strongest allowed team set."); DrawClimber(); DrawPanel(); }, BtnStyle.Dark, 30); At((RectTransform)auto.transform, X, 898, 130, 96);
                var change = UI.Button(panel, "Edit team", () => { TeamScreen.Tab = 0; GameRoot.I.Navigate(ScreenId.Team); }, BtnStyle.Dark, 30); At((RectTransform)change.transform, X + 142, 898, 176, 96); left = X + 332;
            }
            var go = UI.Button(panel, done ? "Fight it again" : i == cleared ? "Climb to floor " + (i + 1) : "Fight floor " + (i + 1), () => TowerSys.Start(t, i), BtnStyle.Gold, 36); At((RectTransform)go.transform, left, 892, X + Wide - left, 108);
            go.interactable = open && problem == null && st != null;
        }
        /// <summary>
        /// The drop-down (Kyle, 1 Jan 2027: "look at the stats and boost in a mini drop down menu"): the team's formation and move level, then
        /// each enemy with the health, attack, defense and speed he walks in with and the Ascension boosts he has. The numbers come from the
        /// battle itself (a fight set up with nobody on the player's side).
        /// </summary>
        void Boosts(TowerFloor f, StageData st, bool shadows)
        {
            const float X = 46f, Wide = 758f, Top = 200f, High = 680f; if (st == null) return; var cfg = Game.DB.battle;
            var view = UI.Node("Boosts", panel); At(view, X, Top, Wide, High); var grab = view.gameObject.AddComponent<Image>(); grab.color = new Color(0, 0, 0, 0); view.gameObject.AddComponent<RectMask2D>();
            var list = UI.Node("List", view); var sc = view.gameObject.AddComponent<ScrollRect>(); sc.content = list; sc.viewport = view; sc.horizontal = false; sc.movementType = ScrollRect.MovementType.Clamped; sc.scrollSensitivity = 60;
            float y = 4f;
            if (shadows)
            {
                bool arrow = st.threadArrowLine;
                Line(list, arrow ? "Arrow Line" : "Shield Wall", 30, UI.GoldLight, 0, y, 250, 42, true, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
                Line(list, arrow ? "Two in front. The back row: +" + Pc(cfg.arrowLineBackAtk) + " attack, +" + Pc(cfg.arrowLineBackHealing) + " healing" : "Three in front. The front row takes " + Pc(cfg.shieldWallFrontReduction) + " less damage", 24, UI.Parchment, 250, y, Wide - 250, 42, false, TextAnchor.MiddleLeft); y += 46f;
                int m = st.threadMoves; Line(list, "Moves level " + m, 30, UI.GoldLight, 0, y, 250, 42, true, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
                Line(list, m <= 1 ? "The basic level, no bonus yet" : "Attacks +" + Pc(cfg.MoveMultiplier(MoveKind.Attack, m) - 1f) + ", Skills +" + Pc(cfg.MoveMultiplier(MoveKind.Skill, m) - 1f) + ", Ultimates +" + Pc(cfg.MoveMultiplier(MoveKind.Ultimate, m) - 1f), 24, UI.Parchment, 250, y, Wide - 250, 42, false, TextAnchor.MiddleLeft); y += 54f;
            }
            var seen = new List<EnemyData>(); var b = new BattleEngine(st, new List<HeroEntry>(), cfg, 1);
            for (int w = 0; w < st.waves.Count; w++)
            {
                b.NextWave();
                foreach (var u in b.enemies)
                {
                    if (u.enemy == null || seen.Contains(u.enemy)) continue; seen.Add(u.enemy); var e = u.enemy;
                    var line = Pic(list, UI.White, 0, y, Wide, 2, "Rule"); line.color = new Color(UI.Gold.r, UI.Gold.g, UI.Gold.b, 0.3f); y += 10f;
                    var face = DungeonScreen.Face(list, e, 0, y, 92, e.isBoss ? (Color)UI.Red : u.Shadow ? new Color(0.60f, 0.42f, 0.95f, 1f) : UI.GoldDeep); HeroInfoPopups.TapArea(face, () => HeroInfoPopups.ShowEnemy(e));
                    var ei = UI.ElementIcon(list, e.element, 32); ei.raycastTarget = false; At(ei.rectTransform, 66, y - 4, 32, 32);
                    string who = (u.Shadow ? u.hero.ShortName : e.displayName) + (e.isBoss ? "  ·  Boss" : ""); Line(list, who, 30, e.isBoss ? (Color)new Color32(255, 170, 130, 255) : UI.Gold, 112, y - 2, 380, 42, true, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
                    Line(list, (u.Shadow ? ClassInfo.Name(u.cls) + "  ·  " : "") + (u.backRow ? "Back row" : "Front row"), 24, UI.Mute, Wide - 268, y - 2, 260, 42, false, TextAnchor.MiddleRight);
                    string[] names = { "Health", "Attack", "Defense", "Speed" }; float[] vals = { u.maxHp, u.atk, u.def, u.spd };
                    for (int k = 0; k < 4; k++) Line(list, names[k] + "  <color=#ffe6aa><b>" + Mathf.RoundToInt(vals[k]).ToString("N0") + "</b></color>", 25, UI.Parchment, 112 + k * 161, y + 42, 158, 40, false, TextAnchor.MiddleLeft);
                    y += 96f;
                    if (u.Shadow)
                    {
                        var book = MilestoneBook.Of(u.hero.id);
                        if (u.milestones == 0 || book == null) y = Say(list, "No Ascension boosts on this floor.", UI.Mute, y, 1);
                        else for (int k = 0; k < 3 && k < u.milestones; k++) y = Say(list, "<color=#c9a4ff><b>" + (k == 0 ? "Skill" : k == 1 ? book.passive : "Ultimate") + ":</b></color> " + book.text[k], UI.Parchment, y, book.text[k].Length + (k == 1 ? book.passive.Length : 8) > 74 ? 2 : 1);
                    }
                    else if (e.trait != MonsterTrait.None) y = Say(list, "<color=#e3b341><b>Trait:</b></color> " + EnemyData.TraitText(e.trait, e.traitChance, e.traitPower), UI.Parchment, y, 2);
                    y += 8f;
                }
            }
            UI.Place(list, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(Wide, Mathf.Max(High, y)));
        }
        static string Pc(float v) { return Mathf.RoundToInt(v * 100f) + "%"; }
        static float Say(Transform p, string s, Color c, float y, int lines) { Line(p, s, 24, c, 112, y, 640, lines * 31, false, TextAnchor.UpperLeft); return y + lines * 31 + 4; }

        void Head(string s, float y) { Line(panel, s, 27, UI.GoldLight, 46, y, 500, 36, true, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold; }
        void Rule(float y) { var r = Pic(panel, UI.White, 46, y, 758, 2, "Rule"); r.color = new Color(UI.Gold.r, UI.Gold.g, UI.Gold.b, 0.45f); }

        // ------------------------------------------------------------------ moving

        bool glide; float goal, held;   // held: the tap that started the slide must not stop it
        /// <summary>How far the stones are pulled up when this floor sits a little under the middle.</summary>
        float Offset(int i) { var r = tiers[i]; return Mathf.Clamp(r.top + r.high * 0.5f - ViewH * 0.60f, 0f, Mathf.Max(0f, content.sizeDelta.y - ViewH)); }
        void ScrollTo(int i) { glide = false; content.anchoredPosition = new Vector2(0, Offset(i)); StepFloors(); }

        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        public override void Update()
        {
            if (content == null || frame == null) return;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime), time = Time.unscaledTime;
            if (glide)
            {
                held -= dt; if (held <= 0f && Input.GetMouseButtonDown(0) && climb < 0f) glide = false;   // he takes hold of it himself
                else { var p = content.anchoredPosition; p.y = Mathf.Lerp(p.y, goal, 1f - Mathf.Exp(-dt * 7f)); content.anchoredPosition = p; scroll.velocity = Vector2.zero; if (Mathf.Abs(p.y - goal) < 1f) glide = false; }
            }
            StepFloors();
            for (int i = from; i <= to && i < tiers.Count; i++)
            {
                var r = tiers[i]; if (r.rt == null) continue; float k = r.lit.enabled ? r.lit.color.a : 0f;
                for (int q = 0; q < 2; q++) { float w = Settings.ReduceMotion ? 0.5f : 0.5f + 0.28f * Mathf.Sin(time * 9f + i * 1.7f + q * 2.1f) + 0.22f * Mathf.Sin(time * 15.3f + i + q); var c = r.flames[q].color; c.a = k * (0.20f + 0.22f * w); r.flames[q].color = c; }
                if (r.flames[2] != null) { var c = r.flames[2].color; c.a = (i < cleared ? 0.35f : 0.55f) + (Settings.ReduceMotion ? 0f : 0.09f * Mathf.Sin(time * 2f + i)); r.flames[2].color = c; }
            }
            if (climb >= 0f) StepClimb(dt);
        }

        /// <summary>After a win: the torches of the floor he cleared light, then he takes the steps to the next one.</summary>
        void StepClimb(float dt)
        {
            climb += dt; int at = climbTo - 1; bool top = climbTo >= t.floors.Count; var a = tiers[at];
            if (!burned && climb > 0.35f) { burned = true; AudioManager.I.PlayClip(Resources.Load<AudioClip>("Audio/Elements/ember_hit"), 0.7f); if (a.folk != null) UI.Clear(a.folk); litTo = climbTo; }
            if (a.rt != null) SetLit(a, Ease((climb - 0.35f) / 0.5f));
            var p0 = Stand(at); const float T0 = 1.0f;
            if (top) { if (climb > T0) { Done(at); climb = -1f; } return; }
            var p3 = Stand(climbTo); float s = a.side, t1 = T0 + 0.35f, t2 = t1 + 0.95f, t3 = t2 + 0.45f; Vector2 p; bool walks = climb > T0 && climb < t3;
            if (a.boss) { float k = Ease((climb - T0) / (t3 - T0)); p = Vector2.Lerp(p0, p3, k); p.y += Mathf.Sin(k * Mathf.PI) * 40f; }   // no steps on a boss floor: one great leap
            else
            {
                var p1 = new Vector2(Mid + s * 110f, p0.y); var p2 = new Vector2(Mid + s * 348f, p0.y + a.high - 4f);
                p = climb < t1 ? Vector2.Lerp(p0, p1, Ease((climb - T0) / 0.35f)) : climb < t2 ? Vector2.Lerp(p1, p2, (climb - t1) / 0.95f) : Vector2.Lerp(p2, p3, Ease((climb - t2) / 0.45f));
            }
            if (walks) p.y += Mathf.Abs(Mathf.Sin(climb * 15f)) * 12f;
            hero.anchoredPosition = p; bool left = walks && (a.boss ? p3.x < p0.x : climb < t2 ? s < 0 : p3.x < Mid + s * 348f); hero.localScale = new Vector3(left ? -1f : 1f, 1f, 1f);
            if (climb > T0 && !glide) { glide = true; goal = Offset(climbTo); }
            if (climb >= t3) { hero.anchoredPosition = p3; hero.localScale = Vector3.one; climb = -1f; AudioManager.I.Sfx("open"); Done(at); }
        }

        /// <summary>The floor just cleared, built again with its check mark and gold number, in the same place among the others.</summary>
        void Done(int i) { var r = tiers[i]; if (r.rt == null) return; int k = r.rt.GetSiblingIndex(); r.rt.gameObject.SetActive(false); Object.Destroy(r.rt.gameObject); r.rt = null; Raise(i); r.rt.SetSiblingIndex(k); }
    }
}
