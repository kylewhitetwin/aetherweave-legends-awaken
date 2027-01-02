using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The Serpent Roots, the daily descent (Kyle, 29 Dec, from three pictures): a page of its own in the painted cavern. Before:
    /// the team at the door, the ten floors along the bottom with their guardians' faces and what relic they can pay. On the
    /// way: who is hurt or down, the blessings, and who waits on the next floor. After each floor: three blessing cards.
    /// Rules and numbers: DungeonSys.cs. Laid out on a 1920x1080 frame from its top-left corner, like the results.
    /// </summary>
    public class DungeonScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { var d = DungeonSys.Dungeon; return d != null ? d.music : null; } }

        RectTransform frame;
        int looked = -1;      // the floor tapped on the path, or -1 for the next one
        Text subtitle; float tick;

        static void At(RectTransform rt, float x, float y, float w, float h) { ResultsUI.At(rt, x, y, w, h); }
        static Text Line(Transform p, string s, int size, Color c, float x, float y, float w, float h, bool title = false, TextAnchor a = TextAnchor.MiddleCenter) { return ResultsUI.Line(p, s, size, c, x, y, w, h, title, a); }

        public override void Build()
        {
            var d = DungeonSys.Dungeon;
            if (d == null || d.floors.Count == 0) { GameRoot.I.Navigate(ScreenId.Events); return; }
            Cavern(root, d, 1f);
            Shade(root, 0.83f, 1f, new Color(0.012f, 0.045f, 0.045f, 0.88f), new Color(0.012f, 0.045f, 0.045f, 0f));
            frame = ResultsUI.Frame(root, "Roots");
            Draw();
        }

        public override void Update()
        {
            if (subtitle == null) return;
            tick -= Time.unscaledDeltaTime;
            if (tick <= 0f) { tick = 20f; subtitle.text = Sub(); }
        }

        /// <summary>The painting, raised so the terrace is under the team's feet on any screen shape.</summary>
        static void Cavern(RectTransform parent, DungeonData d, float light)
        {
            var back = CoverScreen.On(UI.Image(parent, new Color(0.012f, 0.045f, 0.04f, 1f), UI.White, "Dark"));
            back.raycastTarget = true;
            if (d.background == null) return;
            var pic = UI.Image(back.transform, new Color(light, light, light, 1f), d.background, "Cavern");
            pic.type = Image.Type.Simple; pic.raycastTarget = false;
            pic.gameObject.AddComponent<RootsCover>();
            // it ends above the bottom of the screen: a dark foot takes over, whole where the painting stops
            var ink = new Color(0.012f, 0.045f, 0.04f, 1f); var clear = ink; clear.a = 0f;
            Shade(parent, 0.17f, 0.31f, clear, ink); Shade(parent, 0f, 0.17f, ink, ink);
        }

        static void Shade(RectTransform parent, float from, float to, Color top, Color bottom)
        {
            var im = UI.Image(parent, Color.white, UI.White, "Shade"); im.raycastTarget = false;
            im.rectTransform.anchorMin = new Vector2(0, from); im.rectTransform.anchorMax = new Vector2(1, to);
            im.rectTransform.offsetMin = new Vector2(-500, from <= 0f ? -200 : 0); im.rectTransform.offsetMax = new Vector2(500, to >= 1f ? 200 : 0);
            var g = im.gameObject.AddComponent<UIGradient>(); g.top = top; g.bottom = bottom;
        }

        static Button Press(Transform p, string label, Action act, BtnStyle style, int size, float x, float y, float w, float h, bool can = true)
        {
            var b = UI.Button(p, label, act, style, size);
            At((RectTransform)b.transform, x, y, w, h);
            var t = b.GetComponentInChildren<Text>(true);
            if (t != null) { t.resizeTextForBestFit = true; t.resizeTextMinSize = 20; t.resizeTextMaxSize = size; t.verticalOverflow = VerticalWrapMode.Truncate; }
            b.interactable = can;
            return b;
        }

        static string Sub()
        {
            var d = DungeonSys.Dungeon; var st = DungeonSys.State;
            var left = DateTime.Today.AddDays(1) - DateTime.Now;
            string clock = "New floors in " + ((int)left.TotalHours > 0 ? (int)left.TotalHours + " h " : "") + left.Minutes.ToString("00") + " m.";
            if (st.finished) return (st.cleared >= d.floors.Count ? "You reached the bottom!" : "Today's descent is over: " + Floors(st.cleared) + ".") + " " + clock;
            if (st.started) return st.offer.Count > 0 ? "Floor " + st.cleared + " is cleared. A blessing is waiting." : "Floor " + (st.cleared + 1) + " is next" + (d.floors[st.cleared].boss != null ? ": a guardian." : ".");
            return d.floors.Count + " floors, one descent a day. " + clock;
        }
        static string Floors(int n) { return n == 1 ? "1 floor cleared" : n + " floors cleared"; }

        /// <summary>The relic a run pays after this many floors (the same numbers as DungeonSys.RelicRarity).</summary>
        static string Pays(DungeonData d, int cleared)
        {
            if (cleared <= 0) return "no relic";
            if (cleared >= d.floors.Count) return "a 5★ relic";
            int c5 = cleared < d.chance5.Length ? Mathf.RoundToInt(d.chance5[cleared] * 100) : 0, c4 = cleared < d.chance4.Length ? Mathf.RoundToInt(d.chance4[cleared] * 100) : 0;
            return cleared <= 2 || c5 + c4 == 0 ? "a 3★ relic" : c5 + "% for a 5★ relic, " + c4 + "% for a 4★";
        }

        void Draw()
        {
            UI.Clear(frame);
            var d = DungeonSys.Dungeon; var st = DungeonSys.State;
            Press(frame, "‹ Towers", EventsScreen.OpenTowers, BtnStyle.Dark, 34, 40, 28, 264, 110);
            Line(frame, d.displayName, 58, UI.Gold, 342, 24, 1000, 76, true, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            subtitle = Line(frame, Sub(), 30, UI.Parchment, 344, 100, 1000, 44, false, TextAnchor.MiddleLeft); tick = 20f;

            Team(st);
            if (!st.started) Rules(); else Blessings(st);
            Path(d, st);
            int next = Mathf.Min(st.cleared, d.floors.Count - 1);
            if (st.finished) RelicPanel(d, st);
            else if (looked >= 0 || st.started) FloorPanel(d, st, looked >= 0 ? looked : next);

            // the two buttons
            if (!st.started)
            {
                Press(frame, "Change team", () => GameRoot.I.Navigate(ScreenId.Team), BtnStyle.Dark, 34, 1440, 784, 440, 106);
                Press(frame, "Go down", () => { if (DungeonSys.Start()) { AudioManager.I.Sfx("buff"); DungeonSys.Fight(); } }, BtnStyle.Gold, 48, 1440, 904, 440, 130, Game.Team().Count > 0);
            }
            else if (!st.finished)
            {
                Press(frame, st.cleared > 0 ? "Stop with the relic" : "Stop here", AskStop, BtnStyle.Dark, 32, 1440, 784, 440, 106);
                if (st.offer.Count > 0) Press(frame, "Choose a blessing", () => ShowBlessings(false), BtnStyle.Gold, 42, 1440, 904, 440, 130);
                else Press(frame, "Fight floor " + (st.cleared + 1), DungeonSys.Fight, BtnStyle.Gold, 46, 1440, 904, 440, 130, DungeonSys.Alive > 0);
            }
            else
            {
                bool relic = Relics.Item(st.relicUid) != null;
                if (relic) Press(frame, "Equip it on a hero", () => GameRoot.I.Navigate(ScreenId.Heroes), BtnStyle.Dark, 34, 1440, 784, 440, 106);
                Press(frame, "Back to Towers", EventsScreen.OpenTowers, BtnStyle.Gold, 42, 1440, 904, 440, 130);
            }
            if (TestMode.On)
            {
                // test mode only: see the way down without fighting it
                if (!st.finished && st.offer.Count == 0) Press(frame, "Test: win floor", () => { DungeonSys.Start(); DungeonSys.TestWin(); looked = -1; Draw(); if (DungeonSys.State.offer.Count > 0) ShowBlessings(false); }, BtnStyle.Ghost, 24, 1390, 28, 240, 104);
                Press(frame, "Test: new day", () => { DungeonSys.TestReset(); looked = -1; Draw(); }, BtnStyle.Ghost, 24, 1640, 28, 240, 104);
            }
        }

        // ------------------------------------------------------------------ the parts

        void Team(DungeonSave st)
        {
            var who = new List<CharacterData>(); var hp = new List<float>();
            if (st.started) { for (int i = 0; i < st.team.Count; i++) { var c = Game.DB.Character(st.team[i]); if (c != null) { who.Add(c); hp.Add(st.hp[i]); } } }
            else foreach (var c in Game.Team()) { who.Add(c); hp.Add(1f); }
            int n = who.Count;
            if (n == 0) { Line(frame, "Your team is empty. Choose who goes down.", 34, UI.Parchment, 300, 560, 800, 60); return; }
            var order = new List<int>(); for (int i = 0; i < n; i++) order.Add(i);
            order.Sort((a, b) => Mathf.Abs(b - (n - 1) * 0.5f).CompareTo(Mathf.Abs(a - (n - 1) * 0.5f)));   // the middle one last, in front
            foreach (int i in order)
            {
                var hs = Game.Owned(who[i].id);
                float cx = 674 + (i - (n - 1) * 0.5f) * 214;
                bool down = hp[i] <= 0;
                ResultsUI.Figure(frame, new ResultsUI.Hero { c = who[i], costume = hs != null ? hs.costume : 0 }, down ? "downed" : hp[i] < 0.4f ? "hurt" : "idle", cx, 766, 335, i, false, down ? new Color(0.55f, 0.55f, 0.6f, 1f) : Color.white);
            }
            if (!st.started) return;
            for (int i = 0; i < n; i++)
            {
                float x = 674 + (i - (n - 1) * 0.5f) * 214 - 98;
                var pl = UI.Image(frame, new Color(0.07f, 0.055f, 0.045f, 0.95f), UI.RoundedSmall, "Plaque"); pl.raycastTarget = false;
                At(pl.rectTransform, x, 776, 196, 80); UI.Trim(pl, UI.SandstoneDark);
                Line(pl.transform, hp[i] <= 0 ? who[i].ShortName + " fell" : who[i].ShortName, 26, hp[i] <= 0 ? (Color)new Color32(255, 138, 122, 255) : UI.Parchment, 14, 10, 168, 34).fontStyle = FontStyle.Bold;
                var h = UI.Node("Hp", pl.transform); At(h, 20, 48, 156, 18);
                var bar = Widgets.Bar(h, hp[i], hp[i] > 0.5f ? UI.Green : hp[i] > 0.25f ? UI.Gold : UI.Red, 18);
                UI.Fill((RectTransform)bar.transform.parent);
            }
        }

        void Rules()
        {
            var rows = new[] { "Health carries over from floor to floor", "Pick a blessing after each floor", "The deeper you go, the better the relic" };
            var icons = new[] { UI.HeartFilled, Resources.Load<Sprite>("UI/Relic/sparkle"), UI.StarFilled };
            for (int i = 0; i < 3; i++)
            {
                var r = UI.Image(frame, new Color(0.03f, 0.075f, 0.065f, 0.88f), UI.RoundedSmall, "Rule"); r.raycastTarget = false;
                At(r.rectTransform, 40, 186 + i * 82, 600, 72); UI.Trim(r, UI.SandstoneDark);
                Icon(r.transform, icons[i], 22, 15, 42);
                Line(r.transform, rows[i], 28, UI.Parchment, 82, 14, 496, 44, false, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            }
        }

        static Image Icon(Transform p, Sprite s, float x, float y, float size)
        {
            var im = UI.Image(p, s != null ? Color.white : Color.clear, s, "Icon"); im.type = Image.Type.Simple; im.preserveAspect = true; im.raycastTarget = false;
            At(im.rectTransform, x, y, size, size);
            return im;
        }

        void Blessings(DungeonSave st)
        {
            var counts = new Dictionary<int, int>(); var kinds = new List<int>();
            foreach (var x in st.blessings) { int n; if (!counts.TryGetValue(x, out n)) kinds.Add(x); counts[x] = n + 1; }
            if (kinds.Count == 0 && st.finished) return;
            Line(frame, kinds.Count > 0 ? "Your blessings" : "No blessings yet", 30, UI.GoldBright, 44, 170, 500, 44, false, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            for (int i = 0; i < kinds.Count; i++)
            {
                var b = (Blessing)kinds[i]; int n = counts[kinds[i]];
                float x = 40 + (i % 5) * 134, y = 222 + (i / 5) * 154;
                var disc = Medal(frame, b, x + 12, y, 98);
                HeroInfoPopups.TapArea(disc, () => HeroInfoPopups.Card(DungeonSys.Describe(b).Split('|')[0], Tone(b), "Blessing" + (n > 1 ? "  ·  ×" + n : ""), DungeonSys.Plain(b), "It lasts until the descent ends." + (n > 1 ? " You have it " + n + " times, and it stacks." : ""), 90));
                Line(frame, DungeonSys.Describe(b).Split('|')[0] + (n > 1 ? " ×" + n : ""), 24, UI.Parchment, x - 4, y + 100, 130, 36).fontStyle = FontStyle.Bold;
            }
        }

        static RectTransform Medal(Transform p, Blessing b, float x, float y, float size)
        {
            var disc = UI.Image(p, new Color(0.03f, 0.03f, 0.03f, 0.94f), UI.Circle, "Medal"); disc.raycastTarget = false;
            At(disc.rectTransform, x, y, size, size);
            Icon(disc.transform, Picture(b), size * 0.22f, size * 0.22f, size * 0.56f);
            for (int k = 0; k < 2; k++) { var ring = UI.Image(disc.transform, Tone(b), UI.Ring, "Ring"); ring.raycastTarget = false; At(ring.rectTransform, k * 2, k * 2, size - k * 4, size - k * 4); }
            return disc.rectTransform;
        }

        static Sprite Picture(Blessing b)
        {
            string n;
            switch (b)
            {
                case Blessing.Ferocity: case Blessing.Savagery: n = "stat_atk"; break;
                case Blessing.Bulwark: case Blessing.Thickhide: n = "stat_def"; break;
                case Blessing.Swiftness: n = "stat_spd"; break;
                case Blessing.KeenEye: n = "sym_advantage"; break;
                case Blessing.Mending: case Blessing.Lifebloom: n = "sym_heart_filled"; break;
                case Blessing.Rekindle: n = "sun_medallion"; break;
                case Blessing.SkillSurge: case Blessing.UltSurge: n = "sym_star_filled"; break;
                default: n = "sparkle"; break;
            }
            return Resources.Load<Sprite>("UI/Relic/" + n);
        }

        static Color Tone(Blessing b)
        {
            switch (b)
            {
                case Blessing.Ferocity: case Blessing.Savagery: return new Color32(232, 88, 66, 255);
                case Blessing.Bulwark: case Blessing.Thickhide: return new Color32(214, 176, 104, 255);
                case Blessing.Swiftness: case Blessing.Mending: case Blessing.Lifebloom: return new Color32(95, 224, 160, 255);
                case Blessing.Rekindle: return new Color32(255, 177, 74, 255);
                case Blessing.UltSurge: return new Color32(188, 128, 255, 255);
                default: return new Color32(98, 200, 255, 255);
            }
        }

        const float PathX = 92f, PathStep = 128f, PathY = 968f;

        /// <summary>The way down: a cord with a knot for every floor, the guardians' faces on theirs. Tap one to see who waits there.</summary>
        void Path(DungeonData d, DungeonSave st)
        {
            int n = d.floors.Count; float step = n > 1 ? PathStep * 9f / (n - 1) : 0;
            var cord = UI.Image(frame, UI.GoldDeep, UI.White, "Cord"); cord.raycastTarget = false; At(cord.rectTransform, PathX, PathY - 3, step * (n - 1), 6);
            if (st.cleared > 0) { var lit = UI.Image(frame, UI.JadeBright, UI.White, "Lit"); lit.raycastTarget = false; At(lit.rectTransform, PathX, PathY - 4, step * Mathf.Min(st.cleared, n - 1), 8); }
            int first = 2; float label = PathY - 100;   // 1-2 floors pay a 3-star, the last floor a sure 5-star (DungeonSys.RelicRarity)
            Line(frame, "3★ relic", 26, UI.Parchment, PathX - 60, label, step * (first - 1) + 120, 36).fontStyle = FontStyle.Bold;
            Line(frame, "chance of 4★ or 5★", 26, UI.GoldBright, PathX + step * first, label, step * (n - 2 - first), 36).fontStyle = FontStyle.Bold;
            Line(frame, "5★ sure", 26, UI.GoldBright, PathX + step * (n - 1) - 70, label, 140, 36).fontStyle = FontStyle.Bold;
            for (int i = 0; i < n; i++)
            {
                int k = i; var boss = d.floors[i].boss; bool done = i < st.cleared, now = !st.finished && i == st.cleared, sel = i == looked;
                float cx = PathX + step * i, r = boss != null ? 92 : 68;
                var tap = UI.Image(frame, new Color(1, 1, 1, 0.001f), null, "Floor" + (i + 1)); At(tap.rectTransform, cx - step * 0.5f, PathY - 62, step, 124);
                UI.Click(tap, () => { looked = looked == k ? -1 : k; Draw(); });
                if (now || sel) { var glow = UI.Image(tap.transform, new Color(1f, 0.82f, 0.36f, 0.6f), UI.Soft, "Glow"); glow.raycastTarget = false; At(glow.rectTransform, step * 0.5f - r * 0.95f, 62 - r * 0.95f, r * 1.9f, r * 1.9f); }
                Color edge = done ? UI.JadeBright : now || sel ? UI.GoldBright : UI.GoldDeep;
                if (boss != null) Face(tap.transform, boss, step * 0.5f - r * 0.5f, 62 - r * 0.5f, r, edge, done);
                else
                {
                    var knot = UI.Image(tap.transform, done ? new Color(0.08f, 0.36f, 0.27f, 1f) : new Color(0.13f, 0.09f, 0.07f, 1f), UI.Circle, "Knot"); knot.raycastTarget = false; At(knot.rectTransform, step * 0.5f - r * 0.5f, 62 - r * 0.5f, r, r);
                    var ring = UI.Image(knot.transform, edge, UI.Ring, "Ring"); ring.raycastTarget = false; UI.Fill(ring.rectTransform);
                    var check = done ? Resources.Load<Sprite>("UI/Relic/ctl_check") : null;
                    if (check != null) Icon(knot.transform, check, 15, 15, r - 30);
                    else Line(knot.transform, (i + 1).ToString(), 32, now ? UI.GoldBright : UI.Parchment, 4, 8, r - 8, r - 16).fontStyle = FontStyle.Bold;
                }
                if (boss == null) continue;
                var tag = UI.Image(tap.transform, new Color(0.07f, 0.047f, 0.03f, 0.97f), UI.Pill, "No"); tag.raycastTarget = false; At(tag.rectTransform, step * 0.5f + 8, 62 + 14, 48, 40); UI.Trim(tag, edge, true);
                Line(tag.transform, (i + 1).ToString(), 26, Color.white, 3, 2, 42, 36).fontStyle = FontStyle.Bold;
            }
        }

        /// <summary>An enemy's face in a ring (a hero boss: his bust in the Threadbound violet).</summary>
        internal static RectTransform Face(Transform p, EnemyData e, float x, float y, float size, Color edge, bool dim = false)
        {
            var node = UI.Node(e.displayName, p); At(node, x, y, size, size);
            var back = UI.Image(node, new Color32(36, 26, 44, 255), UI.Circle, "Back"); back.raycastTarget = false; UI.Fill(back.rectTransform);
            back.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var art = UI.Image(back.transform, Color.white, null, "Art"); art.raycastTarget = false;
            if (e.bossHero != null) { Widgets.FrameFace(art, e.bossHero, size); art.color = e.threadbound ? e.tint : ChibiSet.ThreadTint; }
            else
            {
                art.sprite = e.portrait; art.type = Image.Type.Simple; art.color = e.portrait != null ? e.tint : Color.clear;
                float ratio = e.portrait != null ? e.portrait.rect.height / Mathf.Max(1f, e.portrait.rect.width) : 1f, w = ratio >= 1f ? size : size / ratio;
                At(art.rectTransform, (size - w) * 0.5f, 0, w, w * ratio);   // from the top: that's where faces are
            }
            if (dim) art.color *= new Color(0.5f, 0.6f, 0.55f, 1f);
            for (int k = 0; k < 2; k++) { var ring = UI.Image(node, edge, UI.Ring, "Ring"); ring.raycastTarget = false; At(ring.rectTransform, k * 2, k * 2, size - k * 4, size - k * 4); }
            return node;
        }

        static Image Panel(RectTransform frame)
        {
            var p = UI.Image(frame, new Color(0.07f, 0.05f, 0.036f, 0.95f), UI.Rounded, "Panel"); p.raycastTarget = true;
            At(p.rectTransform, 1300, 156, 580, 606); UI.Trim(p, Color.white);
            return p;
        }

        void FloorPanel(DungeonData d, DungeonSave st, int i)
        {
            var stage = DungeonSys.Floor(i);
            if (stage == null) return;
            var p = Panel(frame).transform;
            Line(p, "Floor " + (i + 1), 46, UI.Gold, 40, 30, 500, 60, true).fontStyle = FontStyle.Bold;
            Line(p, (i < st.cleared ? "Cleared  ·  " : "") + "Enemy level " + stage.level + "  ·  " + stage.waves.Count + (stage.waves.Count == 1 ? " wave" : " waves"), 28, UI.Parchment, 40, 92, 500, 42);
            var boss = d.floors[i].boss; float y = 150;
            var foes = new List<EnemyData>();
            foreach (var w in stage.waves) foreach (var e in w.enemies) if (e != null && e != boss && !foes.Contains(e)) foes.Add(e);
            if (boss != null)
            {
                HeroInfoPopups.TapArea(Face(p, boss, 199, y, 182, UI.Red), () => HeroInfoPopups.ShowEnemy(boss));
                Line(p, boss.displayName, 32, new Color32(255, 176, 160, 255), 40, y + 188, 500, 46).fontStyle = FontStyle.Bold;
                y += 246;
            }
            else y += 56;
            int n = Mathf.Min(4, foes.Count); float size = boss != null ? 100 : 118, step = size + 18;
            for (int k = 0; k < n; k++)
            {
                var e = foes[k]; float x = 290 - n * step * 0.5f + k * step + 9;
                HeroInfoPopups.TapArea(Face(p, e, x, y, size, UI.GoldDeep), () => HeroInfoPopups.ShowEnemy(e));
                if (boss == null) Line(p, e.displayName, 23, UI.Parchment, x - 8, y + size + 4, size + 16, 56);
            }
            if (st.started) Line(p, "If you stop now: " + Pays(d, st.cleared) + ".", 26, UI.Mute, 40, 508, 500, 72);
            else Line(p, "After this floor: " + Pays(d, i + 1) + ".", 26, UI.Mute, 40, 508, 500, 72);
        }

        void RelicPanel(DungeonData d, DungeonSave st)
        {
            var p = Panel(frame).transform; var r = Relics.Item(st.relicUid);
            Line(p, r != null ? "Today's relic" : "No relic today", 44, UI.Gold, 40, 32, 500, 60, true).fontStyle = FontStyle.Bold;
            if (r == null) { Line(p, "A relic needs at least one cleared floor. Level up your team, or bring a healer or a guardian, and come back tomorrow.", 30, UI.Parchment, 60, 170, 460, 240); return; }
            var glow = UI.Image(p, UI.RarityColor(r.rarity) * new Color(1, 1, 1, 0.45f), UI.Soft, "Glow"); glow.raycastTarget = false; At(glow.rectTransform, 110, 80, 360, 360);
            var ic = Icon(p, Relics.Icon(r), 185, 140, 210); ic.color = Relics.Tint(r);
            Line(p, r.rarity + "★", 36, UI.RarityColor(r.rarity), 40, 356, 500, 48).fontStyle = FontStyle.Bold;
            Line(p, HeroDetailScreen.RelicLine(r), 29, UI.Parchment, 44, 410, 492, 160);
        }

        // ------------------------------------------------------------------ stopping, blessings, the end

        void AskStop()
        {
            var st = DungeonSys.State; var d = DungeonSys.Dungeon;
            GameRoot.I.Confirm("Stop here?", (st.cleared == 0 ? "You haven't cleared a floor, so there's no relic yet." : "You keep " + Pays(d, st.cleared) + ".") + " The next descent opens at midnight.", "Stop here", () =>
            {
                var party = new List<ResultsUI.Hero>();
                for (int i = 0; i < st.team.Count; i++)
                {
                    var c = Game.DB.Character(st.team[i]); var hs = c != null ? Game.Owned(c.id) : null;
                    if (hs != null) party.Add(new ResultsUI.Hero { c = c, costume = hs.costume, level = hs.level, fill = -1f, pose = st.hp[i] <= 0 ? "downed" : st.hp[i] < 0.5f ? "hurt" : "idle" });
                }
                DungeonSys.Finish();
                ShowResult(party, new ResultsUI.Fight { place = d.background });
            }, "Keep going");
        }

        /// <summary>Three blessing cards to choose from, over the cavern. After a battle, the way down shows next.</summary>
        public static void ShowBlessings(bool fromBattle)
        {
            var st = DungeonSys.State; var d = DungeonSys.Dungeon;
            if (st.offer.Count == 0) { GameRoot.I.Navigate(ScreenId.Dungeon); return; }
            var m = GameRoot.I.Modal(900);
            var page = (RectTransform)m.parent;
            m.gameObject.SetActive(false);   // a page of its own in place of the window's tablet
            Cavern(page, d, 0.36f);
            var f = ResultsUI.Frame(page, "Blessings");
            Line(f, "Floor " + st.cleared + " cleared", 64, UI.Gold, 260, 60, 1400, 84, true).fontStyle = FontStyle.Bold;
            Line(f, "Choose one blessing. It lasts until you come back up.", 34, UI.Parchment, 260, 150, 1400, 50);
            int n = st.offer.Count;
            for (int i = 0; i < n; i++)
            {
                int pick = st.offer[i]; var b = (Blessing)pick; int have = DungeonSys.Count(b);
                float x = 960 + (i - (n - 1) * 0.5f) * 530 - 240;
                var card = UI.Image(f, new Color(0.08f, 0.057f, 0.04f, 0.97f), UI.Rounded, "Card"); At(card.rectTransform, x, 230, 480, 640); UI.Trim(card, Color.white);
                var tone = Tone(b); tone.a = 0.42f;
                var glow = UI.Image(card.transform, tone, UI.Soft, "Glow"); glow.raycastTarget = false; At(glow.rectTransform, 40, 0, 400, 330);
                Medal(card.transform, b, 142, 60, 196);
                Line(card.transform, DungeonSys.Describe(b).Split('|')[0], 46, UI.Gold, 30, 276, 420, 62, true).fontStyle = FontStyle.Bold;
                Line(card.transform, DungeonSys.Plain(b), 31, UI.Parchment, 44, 344, 392, 120);
                Line(card.transform, DungeonSys.AtOnce(b) ? "Works right now" : have > 0 ? "You have " + have + ". It stacks." : "", 27, UI.JadeBright, 44, 464, 392, 40).fontStyle = FontStyle.Bold;
                Press(card.transform, "Take it", () =>
                {
                    DungeonSys.Choose(pick);
                    AudioManager.I.Sfx("buff"); Haptics.Tick();
                    GameRoot.I.CloseAllModals();
                    GameRoot.I.Navigate(ScreenId.Dungeon);   // the way down: who's hurt, and who waits on the next floor
                }, BtnStyle.Gold, 40, 62, 510, 356, 106);
            }
            // how everyone is doing, since a healing blessing depends on it
            for (int i = 0; i < st.team.Count; i++)
            {
                var c = Game.DB.Character(st.team[i]); if (c == null) continue;
                float x = 960 + (i - (st.team.Count - 1) * 0.5f) * 170;
                var face = Widgets.RoundFace(f, c, 104); At(face, x - 52, 896, 104, 104);
                if (st.hp[i] <= 0) face.gameObject.AddComponent<CanvasGroup>().alpha = 0.35f;
                var h = UI.Node("Hp", f); At(h, x - 62, 1010, 124, 18);
                var bar = Widgets.Bar(h, st.hp[i], st.hp[i] > 0.5f ? UI.Green : st.hp[i] > 0.25f ? UI.Gold : UI.Red, 18);
                UI.Fill((RectTransform)bar.transform.parent);
            }
        }

        public static void ShowResult(List<ResultsUI.Hero> party = null, ResultsUI.Fight fight = null)
        {
            var st = DungeonSys.State;
            var d = DungeonSys.Dungeon;
            var r = Relics.Item(st.relicUid);
            bool conquered = st.cleared >= d.floors.Count;
            var rewards = new List<ResultsUI.Reward>();
            var notes = new List<string>();
            if (r != null)
            {
                rewards.Add(new ResultsUI.Reward(Relics.Icon(r), Color.white, r.rarity + "★ relic", "Kept"));
                notes.Add(HeroDetailScreen.RelicLine(r));
                AudioManager.I.Sfx(r.rarity >= 5 ? "reveal5" : "buff");
            }
            else notes.Add("No relic today. Clear at least one floor to earn one.");
            notes.Add("A new descent opens at midnight.");
            if (fight != null && st.cleared == 0)
            {
                // the day's news goes first among the cards of a loss
                if (fight.tips.Count > 2) fight.tips.RemoveRange(2, fight.tips.Count - 2);
                fight.tips.Insert(0, new ResultsUI.Tip { icon = Resources.Load<Sprite>("UI/Relic/sym_lock"), title = "No relic today", text = "Clear at least one floor to earn one. A new descent opens at midnight." });
            }
            var parent = GameRoot.I.Current != null ? GameRoot.I.Current.root : null;
            if (parent == null) { GameRoot.I.Navigate(ScreenId.Dungeon); return; }
            ResultsUI.Show(parent, conquered || st.cleared > 0, conquered ? "Conquered" : "Descent ends",
                d.displayName + "  ·  " + st.cleared + " / " + d.floors.Count + " floors cleared", party, rewards, notes,
                default(ResultsUI.Btn), default(ResultsUI.Btn), new ResultsUI.Btn("Continue", () => GameRoot.I.Navigate(ScreenId.Dungeon)), -1, null, null, null, fight);
        }
    }

    /// <summary>Keeps the cavern painting covering the screen with its stone terrace at the height the team stands on.</summary>
    public class RootsCover : MonoBehaviour
    {
        const float Aspect = 16f / 9f, Terrace = 0.835f, Feet = 0.70f;   // where the terrace is in the painting, and where it should be on screen (from the top)

        void LateUpdate()
        {
            var rt = transform as RectTransform; var p = rt != null ? rt.parent as RectTransform : null;
            if (p == null) return;
            var r = p.rect; float h = Mathf.Max(r.height, r.width / Aspect);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(h * Aspect, h);
            rt.anchoredPosition = new Vector2(0, Mathf.Max(0f, Terrace * h - Feet * r.height));
        }
    }
}
