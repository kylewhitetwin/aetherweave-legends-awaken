using Unity.Scripting.LifecycleManagement;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>A battle tower: a climbable column of floors on the left, the selected floor's challenge on the right.</summary>
    public partial class TowerScreen : GameScreen
    {
        [AutoStaticsCleanup] static readonly Dictionary<string, int> selectedFloor = new Dictionary<string, int>();
        readonly TowerData t;

        public TowerScreen(TowerData t) { this.t = t; }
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

        public override void Build()
        {
            if (t == null || t.floors.Count == 0) { GameRoot.I.Navigate(ScreenId.Events); return; }
            UI.Cover(root, t.background, new Color(0.5f, 0.48f, 0.58f, 1f));
            var dim = UI.Image(root, new Color(0.028f, 0.023f, 0.019f, 0.55f), UI.White, "Dim");
            UI.Fill(dim.rectTransform);

            // header
            var title = UI.Text(root, t.displayName, 54, UI.Gold, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UI.Shadow(title, 3);
            UI.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(276, -16), new Vector2(Mathf.Min(1100f, GameRoot.Room(276 + 620)), 66));
            int cleared = TowerSys.Cleared(t);
            var sub = UI.Text(root, t.subtitle + "   ·   <b>" + cleared + " / " + t.floors.Count + "</b> floors cleared   ·   No stamina needed", 24, UI.Ink, TextAnchor.UpperLeft, false, FontStyle.Italic);
            UI.Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(276, -90), new Vector2(1300, 34));
            var back = UI.Button(root, "‹ Events", () => GameRoot.I.Navigate(ScreenId.Events), BtnStyle.Dark, 28);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -20), new Vector2(210, 100));   // top left (27 Dec): the currencies cover the right corner

            BuildColumn(cleared);
            BuildDetail(cleared);
        }

        void BuildColumn(int cleared)
        {
            var colBox = UI.Image(root, new Color(0.064f, 0.053f, 0.045f, 0.85f), UI.Rounded, "Tower");
            UI.Outline(colBox, t.accent, 2);
            var rt = colBox.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f);
            rt.offsetMin = new Vector2(40, 30); rt.offsetMax = new Vector2(600, -136);
            var content = UI.Scroll(rt, 8, 12);
            int sel = Selected;
            for (int i = t.floors.Count - 1; i >= 0; i--)
            {
                int idx = i;
                var f = t.floors[i];
                bool open = TowerSys.Unlocked(t, i), done = i < cleared, boss = (i + 1) % 5 == 0;
                Color bg = i == sel ? new Color(t.accent.r * 0.45f, t.accent.g * 0.45f, t.accent.b * 0.45f, 0.95f) : done ? new Color(0.12f, 0.2f, 0.16f, 0.9f) : open ? new Color(0.201f, 0.166f, 0.14f, 0.95f) : new Color(0.08f, 0.06f, 0.1f, 0.9f);
                var plate = UI.Image(content, bg, UI.Rounded, "Floor" + (i + 1));
                UI.Size(plate, -1, boss ? 88 : 72);
                if (i == sel) UI.Outline(plate, t.accent, 3);
                else if (boss) UI.Outline(plate, new Color32(232, 84, 64, 200), 2);
                var num = UI.Text(plate.transform, (i + 1).ToString(), boss ? 38 : 32, open ? UI.Gold : UI.Mute, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Place(num.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(70, 60));
                string label = "Floor " + (i + 1) + (boss ? "  ·  <color=#ff8a7a>Boss</color>" : "");
                var nm = UI.Text(plate.transform, label + "\n<size=17><color=#cbb99e>" + (f.stage != null ? "Enemy level " + f.stage.level : "") + "</color></size>", 22, open ? UI.Ink : UI.Mute, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                UI.Fill(nm.rectTransform, 84, 4, 150, 4);
                if (t.rule == TowerRule.SingleElement)
                {
                    var ei = UI.ElementIcon(plate.transform, f.requiredElement, 40);
                    UI.Place(ei.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-96, 0), new Vector2(40, 40));
                }
                var st = UI.Text(plate.transform, done ? "Cleared" : open ? "Next" : "Locked", 19, done ? UI.Green : open ? UI.Gold : UI.Mute, TextAnchor.MiddleRight, false, FontStyle.Bold);
                UI.Fill(st.rectTransform, 0, 0, 14, 0);
                UI.Click(plate, () => { Selected = idx; Rebuild(); });
            }
            // start scrolled to the selected floor (floor 1 is at the bottom)
            var sr = content.GetComponentInParent<ScrollRect>();
            if (sr != null && t.floors.Count > 1)
            {
                float target = sel / (float)(t.floors.Count - 1);
                GameRoot.I.StartCoroutine(ScrollTo(sr, target));
            }
        }

        static IEnumerator ScrollTo(ScrollRect sr, float v)
        {
            yield return null;
            if (sr != null) sr.verticalNormalizedPosition = Mathf.Clamp01(v);
        }

        void BuildDetail(int cleared)
        {
            int i = Selected;
            var f = t.floors[i];
            var panel = UI.Panel(root, new Color(0.064f, 0.053f, 0.045f, 0.88f));
            var rt = panel.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 1);
            rt.offsetMin = new Vector2(630, 30); rt.offsetMax = new Vector2(-40, -136);
            UI.VLayout(panel, 12, 26);
            bool boss = (i + 1) % 5 == 0;
            var head = Widgets.Row(panel.transform, 70, 16);
            var ft = UI.Text(head, "Floor " + (i + 1), 52, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(ft, 300, 70);
            if (boss) UI.Tag(head, "Boss floor", new Color32(232, 84, 64, 255));
            if (f.stage != null) UI.Tag(head, "Enemy level " + f.stage.level);
            if (f.stage != null) UI.Tag(head, "Recommended power " + f.stage.RecommendedPower.ToString("N0"));

            var req = Widgets.Row(panel.transform, 52, 12);
            if (t.rule == TowerRule.SingleElement) UI.ElementIcon(req, f.requiredElement, 46);
            else if (t.rule == TowerRule.MaxRarity) { var s = UI.Stars(req, t.maxRarity, 26); UI.Size(s, t.maxRarity * 27, 30); }
            var rq = UI.Text(req, "Rule: <b>" + t.RuleText(f) + "</b>", 28, UI.Ink);
            UI.Size(rq, 900, 52);

            if (f.stage != null)
            {
                var er = Widgets.Row(panel.transform, 150, 14);
                var seen = new HashSet<EnemyData>();
                foreach (var w in f.stage.waves)
                    foreach (var en in w.enemies)
                    {
                        if (en == null || !seen.Add(en)) continue;
                        var cell = UI.Node(en.id, er);
                        UI.Size(cell, en.isBoss ? 150 : 116, 150);
                        float sz = en.isBoss ? 118 : 92;
                        var fr = UI.Image(cell, en.isBoss ? (Color)new Color32(232, 64, 58, 255) : ElementInfo.Color(en.element), UI.Rounded, "Frame");
                        UI.Place(fr.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(sz, sz));
                        var pb = Widgets.PortraitBox(fr.transform, en.portrait, en.tint);
                        UI.Fill(pb.rectTransform, 3, 3, 3, 3);
                        var tapEn = en;
                        HeroInfoPopups.TapArea(fr, () => HeroInfoPopups.ShowEnemy(tapEn)); // tap: weakness, trait, special
                        var ei = UI.ElementIcon(fr.transform, en.element, 26);
                        UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -4), new Vector2(26, 26));
                        var nt = UI.Text(cell, en.displayName, 16, UI.Ink, TextAnchor.UpperCenter, false, FontStyle.Bold);
                        UI.Place(nt.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(en.isBoss ? 150 : 116, 40));
                    }
            }
            bool done = i < cleared;
            var rw = UI.Text(panel.transform, (done ? "<color=#35c48d>First-clear rewards claimed:</color> " : "<color=#ffc54a>First clear:</color> ") + TowerSys.RewardsText(f), 24, UI.Ink);
            UI.Size(rw, -1, 40);

            Widgets.MiniTeam(panel.transform, Rebuild, c => t.Allows(c, f));

            string problem = TowerSys.TeamProblem(t, i);
            bool open = TowerSys.Unlocked(t, i);
            var status = UI.Text(panel.transform, !open ? "Clear floor " + i + " first." : problem != null ? "<color=#ff9a8a>" + problem + "</color>" : "<color=#35c48d>Your team meets the rule.</color>", 24, UI.Ink);
            UI.Size(status, -1, 36);
            var br = Widgets.Row(panel.transform, 72, 14);
            var go = UI.Button(br, done ? "Challenge again" : "Challenge floor " + (i + 1), () => TowerSys.Start(t, i), BtnStyle.Gold, 28);
            UI.Size(go, 360, 70);
            go.interactable = open && problem == null && f.stage != null;
            UI.Size(UI.Button(br, "Team", () => { TeamScreen.Tab = 0; GameRoot.I.Navigate(ScreenId.Team); }, BtnStyle.Dark, 24), 160, 64);
            if (!string.IsNullOrEmpty(t.description))
            {
                var d = UI.Text(panel.transform, t.description, 20, UI.Mute);
                UI.Size(d, -1, 56);
            }
        }
    }
}
