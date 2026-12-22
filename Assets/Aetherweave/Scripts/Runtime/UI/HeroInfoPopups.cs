using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The hero page's explaining pop-ups (owner, 22 Dec 2026): tapping the element, class or personality tag dims the
    /// page and shows a card that says what it means for this hero. Tap Close or outside the card to close it.
    /// </summary>
    public static class HeroInfoPopups
    {
        /// <summary>Makes a UI.Tag tappable: a small › after its words, and the pop-up on tap.</summary>
        public static void Tappable(Text tag, string label, Action onTap)
        {
            if (tag == null) return;
            var bg = tag.transform.parent.GetComponent<Image>();
            if (bg == null) return;
            bg.raycastTarget = true;
            var b = bg.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { if (onTap != null) onTap(); });
            tag.text += "  ›";
            UI.Size(bg, Mathf.Max(60, label.Length * 10 + 30) + 22, 34);
        }

        public static void ShowElement(CharacterData c)
        {
            var cfg = Game.DB.battle;
            var e = c.element;
            var strong = new List<string>(); var weak = new List<string>(); var resisted = new List<string>();
            foreach (Element o in Enum.GetValues(typeof(Element)))
            {
                if (ElementInfo.Beats(e, o)) strong.Add(ElementInfo.Name(o));
                if (ElementInfo.Beats(o, e)) weak.Add(ElementInfo.Name(o));
                if (ElementInfo.Resists(e, o)) resisted.Add(ElementInfo.Name(o));
            }
            string x = "x" + cfg.advantageMultiplier.ToString("0.##");
            string box = "<b>Strong against:</b> " + (strong.Count > 0 ? string.Join(", ", strong.ToArray()) + " (deals " + x + " damage)" : "none") +
                         "\n<b>Weak against:</b> " + (weak.Count > 0 ? string.Join(", ", weak.ToArray()) + " (takes " + x + " damage" +
                             (resisted.Count > 0 ? ", and deals only x" + cfg.disadvantageMultiplier.ToString("0.##") : "") + ")" : "none");
            string foot = e == Element.Solar || e == Element.Arcane
                ? "Solar and Arcane hit each other hard both ways. "
                : "Ember beats Verdant, Verdant beats Tide, Tide beats Ember. ";
            foot += "Team bonus: 2 heroes of one element get +" + Mathf.RoundToInt(cfg.resonance2 * 100) + "% ATK, 3 or more +" + Mathf.RoundToInt(cfg.resonance3 * 100) + "%.";
            Show(ElementInfo.Name(e), ElementInfo.Color(e), "Element", box, foot);
        }

        public static void ShowClass(CharacterData c)
        {
            var cfg = Game.DB.battle;
            var r = c.Class;
            string passive = ClassInfo.Passive(r);
            int colon = passive.IndexOf(": ");
            if (colon >= 0) passive = passive.Substring(colon + 2);
            bool pure = ClassInfo.Of(c.personality) == r;
            string foot = pure
                ? c.ShortName + " is " + c.personality + ", the personality of his class, so this passive is " + Mathf.RoundToInt(cfg.pureBonus * 100) + "% stronger for him."
                : c.ShortName + " is " + c.personality + ", not " + ClassInfo.Archetype(r) + ", so this passive is its normal strength.";
            Show(ClassInfo.Name(r), UI.GoldBright, Blurb(r), "<b>Class passive</b>\n" + passive, foot);
        }

        public static void ShowPersonality(CharacterData c)
        {
            var cfg = Game.DB.battle;
            var p = c.personality;
            bool pure = ClassInfo.Of(p) == c.Class;
            string box = pure
                ? "<b>Pure " + ClassInfo.Name(c.Class) + "</b>\nHis personality matches his class: his class passive is " + Mathf.RoundToInt(cfg.pureBonus * 100) + "% stronger."
                : "<b>Subclass of the " + ClassInfo.Name(ClassInfo.Of(p)) + "</b>\n" + Cap(cfg.SubclassEffect(p)) + ".";
            string foot = (pure
                ? "Mixed heroes borrow a small effect from their personality's class instead."
                : "A hero whose personality matches his class is pure: his class passive is " + Mathf.RoundToInt(cfg.pureBonus * 100) + "% stronger instead.")
                + " His personality also sets his voice and greetings.";
            Show(p.ToString(), UI.GoldBright, PersonalityInfo.Describe(p), box, foot);
        }

        static string Cap(string s) { return string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1); }

        /// <summary>What each class does, in a few words.</summary>
        public static string Blurb(Role r)
        {
            switch (r)
            {
                case Role.Tank: return "The tank: protects the team";
                case Role.DPS: return "The hitter: big single hits and cleaves";
                case Role.Support: return "Powers up the party";
                case Role.Healer: return "Heals and shields the party";
                case Role.Vanguard: return "Fast strikes and counterattacks";
                case Role.Afflictor: return "Poison and paralysis";
                case Role.Controller: return "Slows foes and bends the turn order";
                case Role.Specialist: return "Skills that adapt to the fight";
            }
            return "";
        }

        static void Show(string title, Color titleColor, string subtitle, string box, string foot)
        {
            var m = GameRoot.I.Modal(760);
            // tapping outside the card closes it too
            var dim = m.parent.Find("Dim");
            if (dim != null) { var db = dim.gameObject.AddComponent<Button>(); db.transition = Selectable.Transition.None; db.onClick.AddListener(GameRoot.I.CloseModal); }
            var t = GameRoot.ModalTitle(m, title);
            t.color = titleColor;
            var sub = UI.Text(m, subtitle, 24, UI.Mute, TextAnchor.MiddleCenter, false, FontStyle.Italic);
            UI.Size(sub, -1, 34);
            var panel = UI.Panel(m, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.6f));
            UI.Size(panel, -1, 132);
            var bt = UI.Text(panel.transform, box, 24, UI.Ink, TextAnchor.MiddleLeft);
            UI.Fill(bt.rectTransform, 20, 10, 20, 10);
            var f = UI.Text(m, foot, 21, UI.Mute, TextAnchor.UpperLeft);
            UI.Size(f, -1, 84);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
        }
    }
}
