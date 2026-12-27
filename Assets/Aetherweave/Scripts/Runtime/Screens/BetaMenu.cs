using System;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Home's Beta Features menu (owner, 23 Dec 2026): one button in the bottom-right corner gathers every work-in-progress
    /// feature; pressing it slides a panel up from the bottom. Shown to everyone while the game is unreleased. The
    /// features' own buttons elsewhere stay where they are (Story Menu 3D and Tactics on the Story screen, the 3D Lodge, while
    /// Hearth.Lodge3DEnabled is on, in each hero's room); these are copies. Layout Beta is a switch: the side rail in place of the top bar (GameRootRail).
    /// </summary>
    public static class BetaMenu
    {
        struct Entry { public string name, line; public Action open; }

        static Entry[] Entries()
        {
            var list = new System.Collections.Generic.List<Entry>
            {
                new Entry { name = "Battle Stage", line = "The new HD-2D battles: camera, Ultimates, your own turns.", open = () => GameRoot.I.Navigate(ScreenId.BattleStage) },
                new Entry { name = "Battle Simulation Prototype", line = "The earlier 3D battle test.", open = () => GameRoot.I.Navigate(ScreenId.Battle3D) },
            };
            // the 3D Lodge only while its switch is on (Hearth.Lodge3DEnabled; retired for 1.0, owner 26 Dec)
            if (Hearth.Lodge3DEnabled) list.Add(new Entry { name = "3D Lodge", line = "Walk the palace of Tonatitlan.", open = () => GameRoot.I.Navigate(ScreenId.Lodge3D) });
            if (Hearth.City2DEnabled) list.Add(new Entry { name = "2D City (prototype)", line = "The palace courtyard, top-down: walk it and talk to the heroes there now.", open = () => GameRoot.I.Navigate(ScreenId.Lodge2D) });
            list.Add(new Entry { name = "Story Menu 3D", line = "The 3D campaign map.", open = () => GameRoot.I.Navigate(ScreenId.CampaignMap3D) });
            list.Add(new Entry { name = "Tactics", line = "The Fire Emblem-style test map.", open = () => GameRoot.I.Navigate(ScreenId.Tactics) });
            return list.ToArray();
        }

        /// <summary>The button in Home's bottom-right corner, and its panel (closed).</summary>
        public static void Add(RectTransform root)
        {
            bool phone = UI.Phone;
            // owner, 23 Dec (option B): small, bottom left (it's a developer drawer; the right side holds the summon card's banners)
            float bw = phone ? 210 : 170, bh = phone ? 64 : 52;
            var b = UI.Button(root, "Beta", null, BtnStyle.Dark, phone ? 24 : 20);
            var brt = b.GetComponent<RectTransform>();
            UI.Place(brt, new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 24), new Vector2(bw, bh));
            var t = b.GetComponentInChildren<Text>(true);
            if (t != null) { t.text = "Beta  \u25B2"; t.color = UI.GoldLight; t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = t.fontSize; }
            UI.Trim(b.GetComponent<Image>(), UI.Gold);
            // a count of the features inside
            var badge = UI.Image(b.transform, new Color(0.88f, 0.33f, 0.24f, 1f), UI.Pill, "Count");
            badge.raycastTarget = false;
            UI.Place(badge.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-6, -6), new Vector2(phone ? 44 : 36, phone ? 32 : 26));
            var bt = UI.Text(badge.transform, (Entries().Length + 1).ToString(), phone ? 20 : 16, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(bt.rectTransform); bt.raycastTarget = false;

            var panel = BuildPanel(root);
            b.onClick.AddListener(() => { AudioManager.I.Sfx("click"); panel.Open(); });
        }

        static BetaSlide BuildPanel(RectTransform root)
        {
            bool phone = UI.Phone;
            // a dim over the screen: a tap outside the panel closes it
            var shade = UI.Image(root, new Color(0, 0, 0, 0.45f), UI.White, "BetaShade");
            UI.Fill(shade.rectTransform);
            var shadeBtn = shade.gameObject.AddComponent<Button>();
            shadeBtn.transition = Selectable.Transition.None;

            var entries = Entries();
            float pw = phone ? 760 : 620, row = phone ? 104 : 84, head = phone ? 84 : 68, foot = phone ? 44 : 36;
            float ph = head + row * (entries.Length + 1 + (TestMode.On ? 1 : 0)) + foot;
            var bg = UI.Image(root, new Color(0.11f, 0.08f, 0.05f, 0.97f), UI.Rounded, "BetaPanel");
            UI.Trim(bg, UI.Gold);
            var prt = bg.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0, 0); prt.pivot = new Vector2(0, 0);   // slides up at the bottom left, over its button
            prt.sizeDelta = new Vector2(pw, ph);

            var title = UI.Text(prt, "Beta Features", phone ? 36 : 30, UI.GoldLight, TextAnchor.MiddleLeft, true);
            UI.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -8), new Vector2(pw - 140, head - 8));
            var close = UI.Button(prt, "\u25BC", null, BtnStyle.Ghost, phone ? 30 : 24);
            UI.Place(close.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -8), new Vector2(phone ? 96 : 80, head - 16));
            var rule = UI.Image(prt, UI.Gold, UI.White, "Rule"); rule.raycastTarget = false;
            UI.Place(rule.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -head), new Vector2(pw, 2));

            var slide = bg.gameObject.AddComponent<BetaSlide>();
            slide.shade = shade.gameObject;

            float y = -head;
            // Layout Beta: a switch, not a screen
            Text state = null;
            Row(prt, ref y, row, pw, "Layout Beta", "The side rail in place of the top bar. Switch it on, try it, switch it off.", phone,
                out state, true);
            Action showState = () => { if (state != null) state.text = GameRoot.LayoutBeta ? "On" : "Off"; };
            showState();
            var toggle = state.transform.parent.GetComponent<Button>();
            toggle.onClick.AddListener(() =>
            {
                AudioManager.I.Sfx("click");
                bool on = !GameRoot.LayoutBeta;
                slide.CloseNow();
                GameRoot.I.SetLayoutBeta(on);   // rebuilds the frame and this screen
            });
            // Kyle's experiment (27 Dec): normal fights that are safe at the right level, or risky (TEST MODE, remove before release)
            if (TestMode.On)
            {
                Text risk;
                Row(prt, ref y, row, pw, "Risky normal fights", "Off: about 99% wins at the right level. On: about 90%, enemies hit harder.", phone, out risk, true);
                risk.text = TestMode.Risky ? "On" : "Off";
                risk.transform.parent.GetComponent<Button>().onClick.AddListener(() => { AudioManager.I.Sfx("click"); TestMode.Risky = !TestMode.Risky; risk.text = TestMode.Risky ? "On" : "Off"; });
            }
            foreach (var e in entries)
            {
                Text dummy;
                Row(prt, ref y, row, pw, e.name, e.line, phone, out dummy, false);
                var open = dummy.transform.parent.GetComponent<Button>();
                var go = e.open;
                open.onClick.AddListener(() => { AudioManager.I.Sfx("click"); slide.CloseNow(); go(); });
            }
            var note = UI.Text(prt, "Work in progress: these may change or break.", phone ? 20 : 16, UI.Mute, TextAnchor.MiddleLeft);
            UI.Place(note.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 4), new Vector2(pw - 48, foot - 4));

            close.onClick.AddListener(() => { AudioManager.I.Sfx("click"); slide.Close(); });
            shadeBtn.onClick.AddListener(() => slide.Close());
            slide.Init(prt, ph);
            return slide;
        }

        /// <summary>One line of the panel: the name, a line under it, and its button on the right (Open, or On/Off).</summary>
        static void Row(RectTransform prt, ref float y, float row, float pw, string name, string line, bool phone, out Text buttonText, bool isSwitch)
        {
            var n = UI.Text(prt, name, phone ? 30 : 24, UI.GoldLight, TextAnchor.LowerLeft, true);
            UI.Place(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, y - 6), new Vector2(pw - 260, row * 0.5f));
            var l = UI.Text(prt, line, phone ? 21 : 17, UI.Ink, TextAnchor.UpperLeft);
            UI.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, y - 6 - row * 0.5f), new Vector2(pw - 260, row * 0.5f - 6));
            l.resizeTextForBestFit = true; l.resizeTextMinSize = 12; l.resizeTextMaxSize = l.fontSize;
            var b = UI.Button(prt, isSwitch ? "Off" : "Open", null, isSwitch ? BtnStyle.Dark : BtnStyle.Banner, phone ? 26 : 22);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-24, y - row * 0.5f), new Vector2(phone ? 190 : 160, row - 28));
            buttonText = b.GetComponentInChildren<Text>(true);
            var sep = UI.Image(prt, new Color(UI.Gold.r, UI.Gold.g, UI.Gold.b, 0.3f), UI.White, "Sep"); sep.raycastTarget = false;
            UI.Place(sep.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, y - row), new Vector2(pw - 32, 1));
            y -= row;
        }
    }

    /// <summary>Slides the Beta Features panel up from below the screen and back down (unscaled time).</summary>
    public class BetaSlide : MonoBehaviour
    {
        public GameObject shade;
        RectTransform rt;
        float height, t, target;

        public void Init(RectTransform r, float h)
        {
            rt = r; height = h; t = target = 0f;
            Apply();
            gameObject.SetActive(false);
            if (shade != null) shade.SetActive(false);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            if (shade != null) { shade.SetActive(true); shade.transform.SetAsLastSibling(); }
            transform.SetAsLastSibling();
            target = 1f;
        }

        public void Close() { target = 0f; }

        public void CloseNow()
        {
            t = target = 0f;
            Apply();
            gameObject.SetActive(false);
            if (shade != null) shade.SetActive(false);
        }

        void Update()
        {
            t = Mathf.MoveTowards(t, target, Time.unscaledDeltaTime * 5f);
            Apply();
            if (t <= 0f && target <= 0f) { gameObject.SetActive(false); if (shade != null) shade.SetActive(false); }
        }

        void Apply()
        {
            if (rt == null) return;
            float e = 1f - (1f - t) * (1f - t);   // ease out
            rt.anchoredPosition = new Vector2(28f, Mathf.Lerp(-height - 20f, 0f, e));
            if (shade != null)
            {
                var img = shade.GetComponent<Image>();
                if (img != null) img.color = new Color(0, 0, 0, 0.45f * e);
            }
        }
    }
}
