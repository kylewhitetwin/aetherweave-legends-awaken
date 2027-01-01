using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The hero search bar (rarity, element, class, sort) shared by Heroes and Build Team. Filters stay set between the two.</summary>
    public static partial class HeroFilter
    {
        [AutoStaticsCleanup] public static int rarityF, elementF = -1, persF = -1, sortMode;
        [AutoStaticsCleanup] public static bool ownedOnly;
        static readonly string[] Sorts = { "Rarity", "Power", "Level", "Name" };

        public static bool Active { get { return rarityF > 0 || elementF >= 0 || persF >= 0; } }

        const string ShowShiftKey = "aw.heroes.showshift";
        /// <summary>Show shift (owner, 23 Dec): the Heroes list gives every form of a hero its own card instead of one card
        /// per hero. Only once Act 2 has started (test mode counts); remembered between sessions.</summary>
        public static bool ShowShift
        {
            get { return Game.Act2Started && PlayerPrefs.GetInt(ShowShiftKey, 0) == 1; }
            set { PlayerPrefs.SetInt(ShowShiftKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Whether a hero gets a card on the Heroes list: one per hero, or one per form with Show shift on.</summary>
        public static bool Listed(CharacterData c)
        {
            return ShowShift ? Game.Visible(c) : Game.CardFace(c);
        }

        // the main colour of each painted icon (sampled from Art/Icons el_*.png and pers_*.png), by enum order
        static readonly string[] ElementHex = { "ea5d2e", "48ea2e", "2e9cea", "eaa02e", "b643ea" };                          // Ember, Verdant, Tide, Solar, Arcane
        // Striker (Fierce) is brown and Healer (Gracious) white by the owner's choice, so the gold icons read apart
        static readonly string[] ClassHex = { "ef3e7b", "ea9938", "a442ea", "c08850", "ea3a2e", "f4f1ea", "48ea63", "eab464" };   // Cheerful, Stoic, Brooding, Fierce, Suave, Gracious, Honorable, Roguish

        static Color Hex(string h)
        {
            int v = Convert.ToInt32(h, 16);
            return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
        }

        /// <summary>An element's colour (its icon's), for text such as the hero page's chips.</summary>
        public static Color ElementColor(Element e) { int i = (int)e; return i < ElementHex.Length ? Hex(ElementHex[i]) : UI.Gold; }

        /// <summary>A class's colour (its icon's, by the archetype that gives the class).</summary>
        public static Color ClassColor(Personality p) { int i = (int)p; return i < ClassHex.Length ? Hex(ClassHex[i]) : UI.Gold; }

        /// <summary>A class name in its colour as rich text; the Specialist, who wields any weapon, gets every colour.</summary>
        public static string ClassMarkup(Personality p)
        {
            var role = ClassInfo.Of(p);
            int i = (int)p;
            return role == Role.Specialist ? Rainbow(ClassInfo.Name(role))
                : "<color=#" + (i < ClassHex.Length ? ClassHex[i] : "ffc54a") + ">" + ClassInfo.Name(role) + "</color>";
        }

        /// <summary>The picked element and class in words, under the filters, each in its icon's colour; "All" in grey.</summary>
        public static string Summary()
        {
            string el = elementF >= 0 ? "<b><color=#" + (elementF < ElementHex.Length ? ElementHex[elementF] : "ffc54a") + ">" + ElementInfo.Name((Element)elementF) + "</color></b>" : "All elements";
            string cl = "All classes";
            if (persF >= 0)
            {
                var role = ClassInfo.Of((Personality)persF);
                cl = role == Role.Specialist ? "<b>" + Rainbow(ClassInfo.Name(role)) + "</b>"   // the class that wields any weapon gets every colour
                    : "<b><color=#" + (persF < ClassHex.Length ? ClassHex[persF] : "ffc54a") + ">" + ClassInfo.Name(role) + "</color></b>";
            }
            return el + "  ·  " + cl;
        }

        /// <summary>Colours each letter along a rainbow, red to violet.</summary>
        static string Rainbow(string text)
        {
            var sb = new System.Text.StringBuilder();
            int n = Mathf.Max(1, text.Length - 1);
            for (int i = 0; i < text.Length; i++)
            {
                var c = Color.HSVToRGB(0.83f * i / n, 0.6f, 1f);
                sb.Append("<color=#").Append(SummonScreen.ColorUtilityHex(c)).Append('>').Append(text[i]).Append("</color>");
            }
            return sb.ToString();
        }

        // ---- the filters on a phone (Kyle, 27 Dec): two thumb-sized buttons on the screen, everything else in a window with
        // big named chips. They were two rows of 4 mm chips, and the pictures had to be held to learn what they were.

        /// <summary>How many filters are on (the number on the button).</summary>
        static int On(bool useOwned) { return (rarityF > 0 ? 1 : 0) + (elementF >= 0 ? 1 : 0) + (persF >= 0 ? 1 : 0) + (useOwned && ownedOnly ? 1 : 0) + (ShowShift ? 1 : 0); }

        /// <summary>The Filter and Sort buttons. useOwned offers "Owned only" (the Heroes list); Build Team lists owned heroes only.</summary>
        public static void Bar(Transform row, Action rebuild, bool useOwned, float height)
        {
            int on = On(useOwned);
            var f = UI.Button(row, on > 0 ? "Filter (" + on + ")" : "Filter", () => Window(rebuild, useOwned), on > 0 ? BtnStyle.Gold : BtnStyle.Dark, 28);
            UI.Size(f, 210, height);
            var so = UI.Button(row, "Sort: " + Sorts[sortMode], () => { sortMode = (sortMode + 1) % Sorts.Length; rebuild(); }, BtnStyle.Dark, 28);
            UI.Size(so, 280, height);
        }

        /// <summary>The filter window: rarity, element and class as named chips. Each tap shows at once on the list behind.</summary>
        static void Window(Action rebuild, bool useOwned)
        {
            var m = GameRoot.I.Modal(1710);
            GameRoot.ModalTitle(m, "Filter heroes");
            var body = UI.Node("Filters", m); UI.VLayout(body, 14);
            Action fill = null;
            Action<Action> pick = set => { set(); rebuild(); fill(); };
            fill = () =>
            {
                UI.Clear(body);
                var r = FilterRow(body, "Rarity");
                Chip(r, null, "All", rarityF == 0, () => pick(() => rarityF = 0));
                for (int i = 5; i >= 3; i--) { int k = i; Chip(r, UI.StarFilled != null ? UI.StarFilled : UI.Star, k + "-star", rarityF == k, () => pick(() => rarityF = rarityF == k ? 0 : k), ChipW, k); }
                if (useOwned) { UI.Size(UI.Node("Gap", r), 24, 10); Chip(r, null, "Owned only", ownedOnly, () => pick(() => ownedOnly = !ownedOnly), 200); }
                // hidden until Act 2; the Heroes list and Build Team share the setting (owner, 23 Dec)
                if (Game.Act2Started) { bool on = ShowShift; Chip(r, null, "Show shift", on, () => pick(() => ShowShift = !on), 200); }
                r = FilterRow(body, "Element");
                Chip(r, null, "All", elementF < 0, () => pick(() => elementF = -1));
                foreach (Element e in Enum.GetValues(typeof(Element))) { int k = (int)e; Chip(r, Game.DB.ElementIcon(e), ElementInfo.Name(e), elementF == k, () => pick(() => elementF = elementF == k ? -1 : k)); }
                r = FilterRow(body, "Class");
                Chip(r, null, "All", persF < 0, () => pick(() => persF = -1));
                var icons = Game.DB.personalityIcons;
                foreach (Personality pe in Enum.GetValues(typeof(Personality)))
                {
                    int k = (int)pe;
                    Chip(r, icons != null && k < icons.Length ? icons[k] : null, ClassInfo.Name(ClassInfo.Of(pe)), persF == k, () => pick(() => persF = persF == k ? -1 : k));
                }
            };
            fill();
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Clear all", () => pick(() => { rarityF = 0; elementF = persF = -1; ownedOnly = false; if (ShowShift) ShowShift = false; }), BtnStyle.Dark, 32), 330, 112);
            UI.Size(UI.Button(row, "Done", GameRoot.I.CloseModal, BtnStyle.Gold, 32), 330, 112);
        }

        const float ChipH = 146f, ChipW = 158f;

        static RectTransform FilterRow(Transform parent, string label)
        {
            var row = Widgets.Row(parent, ChipH, 10);
            var l = UI.Text(row, label, 26, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Size(l, 110, ChipH);
            return row;
        }

        /// <summary>One chip of the window: its picture over its name (no counts: Kyle, 29 Dec).</summary>
        static void Chip(Transform row, Sprite icon, string name, bool on, Action onClick, float width = ChipW, int stars = 1)
        {
            var b = UI.Button(row, null, onClick, on ? BtnStyle.ChipOn : BtnStyle.Chip);
            UI.Size(b, width, ChipH);
            if (icon != null && stars > 1)
            {
                float s = Mathf.Min(27f, (width - 36f) / stars);
                for (int i = 0; i < stars; i++)
                {
                    var st = UI.Image(b.transform, Color.white, icon, "Star"); st.preserveAspect = true; st.raycastTarget = false;
                    UI.Place(st.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((i - (stars - 1) * 0.5f) * s, -38), new Vector2(s, s));
                }
            }
            else if (icon != null)
            {
                var ic = UI.Image(b.transform, Color.white, icon, "Icon"); ic.preserveAspect = true; ic.raycastTarget = false;
                UI.Place(ic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -17), new Vector2(74, 74));
            }
            var t = UI.Text(b.transform, name, 24, on ? UI.DarkText : UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            if (icon != null) { t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = new Vector2(1, 0); t.rectTransform.pivot = new Vector2(0.5f, 0); t.rectTransform.offsetMin = new Vector2(14, 17); t.rectTransform.offsetMax = new Vector2(-14, 50); }
            else UI.Fill(t.rectTransform, 8, 6, 8, 6);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = 26; t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>What the fast scrollbar's bubble says (owner, 23 Dec): the hero nearest the middle of the view, in the
        /// current sort's terms: his stars, power, level or first letter.</summary>
        public static Func<string> ScrollLabel(RectTransform grid, List<CharacterData> list)
        {
            return () =>
            {
                if (grid == null || list == null || list.Count == 0) return "";
                var sr = grid.GetComponentInParent<UnityEngine.UI.ScrollRect>();
                if (sr == null || sr.viewport == null) return "";
                var corners = new Vector3[4]; sr.viewport.GetWorldCorners(corners);
                float mid = (corners[0].y + corners[1].y) * 0.5f;
                int best = -1; float bd = float.MaxValue;
                for (int i = 0; i < grid.childCount && i < list.Count; i++)
                {
                    float d = Mathf.Abs(grid.GetChild(i).position.y - mid);
                    if (d < bd) { bd = d; best = i; }
                }
                if (best < 0) return "";
                var c = list[best];
                var h = Game.Owned(c.id);
                switch (sortMode)
                {
                    case 1: return h != null ? "Power " + Game.Power(c.id).ToString("N0") : "Not recruited";
                    case 2: return h != null ? "Lv " + h.level : "Not recruited";
                    case 3: return string.IsNullOrEmpty(c.displayName) ? "" : c.displayName.Substring(0, 1).ToUpperInvariant();
                    default: return c.rarity + " \u2605";
                }
            };
        }

        public static int Compare(CharacterData a, CharacterData b)
        {
            bool oa = Game.Owned(a.id) != null, ob = Game.Owned(b.id) != null;
            if (oa != ob) return oa ? -1 : 1;
            bool fa = HeroExtras.IsFavorite(a.id), fb = HeroExtras.IsFavorite(b.id);
            if (fa != fb) return fa ? -1 : 1; // favourites first
            switch (sortMode)
            {
                case 1: if (oa) { int d = Game.Power(b.id) - Game.Power(a.id); if (d != 0) return d; } break;
                case 2: if (oa) { int d = Game.Owned(b.id).level - Game.Owned(a.id).level; if (d != 0) return d; } break;
                case 3: return string.Compare(a.displayName, b.displayName, StringComparison.Ordinal);
            }
            return b.rarity != a.rarity ? b.rarity - a.rarity : string.Compare(a.displayName, b.displayName, StringComparison.Ordinal);
        }

        /// <summary>Rarity, element and class filters. useOwned applies "Owned only" (the Heroes list).</summary>
        public static bool Match(CharacterData c, bool useOwned)
        {
            if (useOwned && ownedOnly && Game.Owned(c.id) == null) return false;
            if (rarityF > 0 && c.rarity != rarityF) return false;
            if (elementF >= 0 && (int)c.element != elementF) return false;
            if (persF >= 0 && (int)ClassInfo.Archetype(c.Class) != persF) return false;   // the class filter (icons are drawn per class)
            return true;
        }
    }

    public class HeroesScreen : GameScreen
    {
        public override void Build()
        {
            // owner, 23 Dec: the tabs and the search stay on screen; only the grid scrolls, under them
            var header = UI.Node("Pinned", root);
            header.anchorMin = new Vector2(0, 1); header.anchorMax = new Vector2(1, 1); header.pivot = new Vector2(0.5f, 1);
            header.offsetMin = header.offsetMax = Vector2.zero;
            var hl = UI.VLayout(header, 12, 36); hl.padding.top = 16; hl.padding.bottom = 6;
            UI.FitHeight(header);
            // one line where the screen is long enough (the tabs, then Filter and Sort, clear of the currencies); two on a 16:9 one
            bool oneLine = GameRoot.Room(72) >= 1860f;
            var line = Widgets.HeroTabs(header, 0);
            if (oneLine) UI.Size(UI.Node("Gap", line), 20, 10); else line = Widgets.Row(header, 100, 12);
            HeroFilter.Bar(line, Rebuild, true, 100);
            var content = UI.Scroll(root, 14, 36);
            content.GetComponent<VerticalLayoutGroup>().padding.top = 8;
            var view = content.GetComponentInParent<ScrollRect>().GetComponent<RectTransform>();
            view.gameObject.AddComponent<PinBelow>().header = header;   // the scroll view (and its sun bar) starts under the search

            var list = new List<CharacterData>();
            foreach (var c in Game.DB.characters) if (c != null && HeroFilter.Listed(c) && HeroFilter.Match(c, true)) list.Add(c);   // one card per hero, or per form with Show shift
            list.Sort(HeroFilter.Compare);
            HeroDetailScreen.Browse = new List<string>();
            foreach (var c in list) HeroDetailScreen.Browse.Add(c.id);
            // big cards, as many across as the screen is wide (wide phones fit more)
            var grid = Widgets.GridOf(content, UI.Phone ? new Vector2(270, 360) : new Vector2(228, 304), list.Count, GameRoot.Room(100));
            FastScroll.Add(content, HeroFilter.ScrollLabel(grid, list));   // the carved scrollbar (owner, 23 Dec)
            foreach (var c in list)
            {
                var ch = c;
                var card = Widgets.HeroCard(grid, c, () => HeroDetailScreen.OpenIfRecruited(ch), Game.Owned(c.id) == null);
                TutorialCoach.Mark("hero_" + c.id, card);
                if (card != null && UI.CardFrame(c.rarity) == null)
                {
                    // painted cards carry the class under the element themselves (Widgets.CardBadges); this is the drawn card
                    float ps = UI.Phone ? 44 : 36;
                    var pi = UI.PersonalityIcon(card.transform, ClassInfo.Archetype(c.Class), ps);
                    pi.raycastTarget = false;
                    if (Game.Owned(c.id) == null) pi.color = new Color(pi.color.r * 0.38f, pi.color.g * 0.36f, pi.color.b * 0.34f, pi.color.a);
                    UI.Place(pi.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-8, 46), new Vector2(ps, ps));
                }
            }
        }
    }

    public partial class HeroDetailScreen : GameScreen
    {
        [AutoStaticsCleanup] public static int StartTab;
        readonly CharacterData c;
        int tab;

        /// <summary>Where the back button goes. Set before navigating here; it resets to Heroes afterwards.</summary>
        [AutoStaticsCleanup] public static ScreenId BackTo = ScreenId.Heroes;
        readonly ScreenId back;

        /// <summary>The screen the back button (and Android's Back) returns to.</summary>
        public ScreenId ReturnTo { get { return back; } }
        /// <summary>The order of the last Heroes list (filters and sort applied), for the previous/next arrows.</summary>
        [AutoStaticsCleanup] public static List<string> Browse;

        List<string> BrowseList()
        {
            var l = new List<string>();
            // Show shift: the arrows step through the list as shown, every form its own stop
            if (back != ScreenId.Team && HeroFilter.ShowShift && Browse != null && Browse.Contains(c.id))
            {
                l.AddRange(Browse);
                l.RemoveAll(id => id != c.id && Game.Owned(id) == null);
                return l;
            }
            if (back == ScreenId.Team) { foreach (var oc in Game.OwnedCharacters()) l.Add(oc.id); }
            else if (Browse != null && Browse.Exists(b => { var bc = Game.DB.Character(b); return bc != null && bc.FormGroup == c.FormGroup; })) l.AddRange(Browse);
            else foreach (var ac in Game.DB.characters) if (ac != null) l.Add(ac.id);
            // shifts: one stop per card, as the form he shows now (this page's form stands in for its card)
            for (int i = 0; i < l.Count; i++)
            {
                var lc = Game.DB.Character(l[i]);
                if (lc == null) continue;
                if (lc.FormGroup == c.FormGroup) l[i] = c.id;
                else { var af = Game.ActiveForm(lc.FormGroup); if (af != null) l[i] = af.id; }
            }
            var seen = new HashSet<string>();
            l.RemoveAll(id => !seen.Add(id));
            // the arrows only step between recruited heroes
            l.RemoveAll(id => id != c.id && Game.Owned(id) == null);
            return l;
        }

        /// <summary>Opens a hero's page if he's recruited; otherwise says how to get him. Unrecruited heroes have no page.</summary>
        public static void OpenIfRecruited(CharacterData ch, ScreenId backTo = ScreenId.Heroes)
        {
            if (ch == null) return;
            if (Game.Owned(ch.id) == null && ch.unreleased && TestMode.On)
            {
                // test mode: an unreleased hero is added on the spot (there's no other way to get him yet)
                Game.AddHero(ch.id); Game.Commit();
                GameRoot.I.Toast("Test mode: " + ch.ShortName + " added");
            }
            if (Game.Owned(ch.id) == null)
            {
                GameRoot.I.Toast(ch.ShortName + " isn't recruited yet. Summon him on the banners.");
                return;
            }
            BackTo = backTo;
            GameRoot.I.Navigate(ScreenId.HeroDetail, ch);
        }

        void Open(CharacterData other)
        {
            if (other == null) return;
            BackTo = back; StartTab = tab;
            GameRoot.I.Navigate(ScreenId.HeroDetail, other);
        }

        // the hero's speech bubble under the portrait: tap it for the next line, as on Home
        Text sayText;
        Coroutine typing;
        int sayAt = -1;

        void SpeechBubble()
        {
            var lines = c.tapLines;
            if (lines == null || lines.Count == 0) return;
            var cream = new Color32(255, 248, 234, 220);   // a little see-through, like the Home bubble
            var bubble = UI.Image(root, cream, UI.ParchmentTablet, "Bubble");
            // fills the space under the portrait, down to the foot of the screen
            bubble.rectTransform.anchorMin = new Vector2(0, 0); bubble.rectTransform.anchorMax = new Vector2(0, 1);
            bubble.rectTransform.offsetMin = new Vector2(40, 20); bubble.rectTransform.offsetMax = new Vector2(660, -772);
            // no drop shadow: it would show through the see-through parchment as a grey cast
            UI.Tail(bubble, cream, true);   // points up at the hero
            UI.Trim(bubble, UI.Sandstone, true);   // owner, 23 Dec: the thin trim, not a second carved frame
            UI.BubblePaper(bubble, 200);
            UI.NameTag(bubble, c.displayName);   // owner, 23 Dec: the whole name on a tag on the bubble's edge
            sayText = UI.Text(bubble.transform, "", 30, new Color32(42, 26, 16, 255), TextAnchor.MiddleLeft, true, FontStyle.Italic);
            UI.Fill(sayText.rectTransform, 26, 30, 26, 16);
            sayText.resizeTextForBestFit = true; sayText.resizeTextMinSize = 16; sayText.resizeTextMaxSize = 30; sayText.verticalOverflow = VerticalWrapMode.Truncate;
            UI.Click(bubble, () => { AudioManager.I.Sfx("click"); NextLine(); }, false);
            // a new visit starts on a random line; switching tabs keeps the line that was showing
            sayAt = sayAt < 0 ? UnityEngine.Random.Range(0, lines.Count) - 1 : sayAt - 1;
            NextLine();
        }

        void NextLine()
        {
            var lines = c.tapLines;
            if (sayText == null || lines == null || lines.Count == 0) return;
            sayAt = (sayAt + 1) % lines.Count;
            if (typing != null) GameRoot.I.StopCoroutine(typing);
            typing = GameRoot.I.StartCoroutine(TypeLine(lines[sayAt]));
        }

        System.Collections.IEnumerator TypeLine(string line)
        {
            sayText.text = "";
            bool babble = Voice.Speak(c, line);   // his recording, or the text blips
            for (int i = 1; i <= line.Length; i++)
            {
                if (sayText == null) yield break;
                sayText.text = line.Substring(0, i);
                if (Voice.SpeechSounds && !babble && i % 3 == 0) AudioManager.I.Sfx("blip", c.voicePitch);
                yield return new WaitForSecondsRealtime(0.022f);
            }
        }

        public override void OnClose()
        {
            if (typing != null && GameRoot.I != null) GameRoot.I.StopCoroutine(typing);
            base.OnClose();
        }

        void FormSwitch()
        {
            var owned = Game.OwnedForms(c.FormGroup);
            // test mode: the forms not owned yet can be added here (the only way to get them until they are released)
            var forms = new List<CharacterData>(owned);
            if (TestMode.On) foreach (var f in Game.FormsOf(c.FormGroup)) if (!forms.Contains(f)) forms.Add(f);
            if (forms.Count < 2) return;
            // beside the back button, up to the currencies (27 Dec: they lay across the top of the picture, 3 mm tall)
            float x0 = 292f, w = Mathf.Min(230f, (GameRoot.Room(x0 + 620f)) / forms.Count);
            for (int i = 0; i < forms.Count; i++)
            {
                var f = forms[i];
                bool on = f == c, have = owned.Contains(f);
                string label = (have ? "" : "+ ") + (!string.IsNullOrEmpty(f.formLabel) ? f.formLabel : f.ShortName);
                var b = UI.Button(root, label, () =>
                {
                    if (f == c) return;
                    if (Game.Owned(f.id) == null) { Game.AddHero(f.id); GameRoot.I.Toast("Test mode: " + label.Substring(2) + " added"); }
                    Game.SetForm(f);
                    AudioManager.I.Sfx("click");
                    Open(f);
                }, on ? BtnStyle.Gold : have ? BtnStyle.Dark : BtnStyle.Ghost, 28);
                UI.Place(b.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x0 + i * w, -12), new Vector2(w - 8, 96));
                // one line per tab: a long label ("+ Sunfeather") shrinks until it fits (owner screenshot, 22 Dec)
                var bt = b.GetComponentInChildren<Text>(true);
                if (bt != null)
                {
                    bt.horizontalOverflow = HorizontalWrapMode.Overflow;
                    while (bt.fontSize > 13 && bt.preferredWidth > w - 36) bt.fontSize--;
                }
            }
        }

        public HeroDetailScreen(CharacterData c) { this.c = c; tab = StartTab; StartTab = 0; back = BackTo; BackTo = ScreenId.Heroes; }

        public override void Build()
        {
            var h = Game.Owned(c.id);
            bool own = h != null;
            var backTo = back;
            var backBtn = UI.Button(root, "‹ " + (backTo == ScreenId.Team ? "Build Team" : backTo == ScreenId.Summon ? "Summon" : backTo == ScreenId.Account ? "Account" : "Heroes"), () =>
            {
                if (backTo == ScreenId.Team || backTo == ScreenId.Summon || backTo == ScreenId.Account) HeroDetailScreen.BackTo = ScreenId.Heroes;
                GameRoot.I.Navigate(backTo);
            }, BtnStyle.Dark, 28);
            UI.Place(backBtn.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -12), new Vector2(250, 96));

            // every hero shows his painted card frame (3:4, centred in the same slot; owner, 20 Dec): bronze, silver or gold
            // by birth rarity (gold with a soft shine), the max-ascension frame with its shine and glints once fully
            // ascended, darkened while not recruited. "framed": a painted frame is used.
            bool fullyMaxed = own && UI.CardFrameMax != null && Ascension.FullyMaxed(c);
            var painted = fullyMaxed ? UI.CardFrameMax : UI.CardFrame(c.rarity);
            bool framed = painted != null;
            var frame = UI.Image(root, framed ? new Color(0, 0, 0, 0) : (Color)new Color32(33, 27, 23, 255), UI.Rounded, "Frame");
            if (framed) UI.Place(frame.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40 + 77.5f, -120), new Vector2(465, 620));
            else UI.Place(frame.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -120), new Vector2(620, 620));
            if (!framed) { AscensionUI.Border(frame, c, 4); Widgets.RarityFrame(frame, c.rarity, !own); }
            var art = Widgets.PortraitBox(frame.transform, c.GetPortrait(own ? h.costume : 0), c.GetTint(own ? h.costume : 0));
            if (framed)
            {
                var wdw = Widgets.FrameWindow;
                art.rectTransform.anchorMin = new Vector2(wdw.x, wdw.y); art.rectTransform.anchorMax = new Vector2(wdw.z, wdw.w);
                art.rectTransform.offsetMin = art.rectTransform.offsetMax = Vector2.zero;
                var mf = UI.Image(frame.transform, own ? Color.white : new Color(0.42f, 0.4f, 0.38f, 1f), painted, "CardFrame");
                mf.raycastTarget = false;
                UI.Fill(mf.rectTransform, 0, 0, 0, 0);
                if (fullyMaxed) MaxFrameFX.Attach(mf);
                else if (own && c.rarity >= 5) MaxFrameFX.AttachGold(mf);
            }
            else UI.Fill(art.rectTransform, 10, 10, 10, 10);
            // the shrine (only without a painted frame): sun medallions on the top corners with red tassel banners hanging beneath
            if (!framed) foreach (var side in new[] { 0f, 1f })
            {
                float x = side < 0.5f ? 20f : -20f;
                Relic.Pennant(frame.transform, new Vector2(side, 1), new Vector2(x, -30), new Vector2(38, 170));
                var sn = Relic.Sun(frame.transform, 76, side < 0.5f ? 5f : -5f);
                sn.anchorMin = sn.anchorMax = new Vector2(side, 1); sn.anchoredPosition = new Vector2(x, -18);
            }
            // owner, 23 Dec: on the 3- and 5-star frames the stars are bigger and sit inside the nameplate, between its top
            // edge and the diamond at its foot (they used to ride on the plate's top edge)
            bool plateStars = framed && !fullyMaxed && !Widgets.GemFrame(c);
            float stSize = plateStars ? 44f : 38f;
            var st = AscensionUI.Stars(frame.transform, c, stSize);
            if (framed && Widgets.GemFrame(c)) Widgets.SplitAroundGem(st, 0.13f, 38);   // owner, 23 Dec: two either side of the 4-star frame's gem
            else if (plateStars) { UI.Place(st, new Vector2(0.5f, 0.137f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Mathf.Max(c.rarity, Ascension.Tier(c)) * (stSize + 1), stSize)); Widgets.OutlineStars(st); }
            else if (framed) UI.Place(st, new Vector2(0.5f, 0.155f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Mathf.Max(c.rarity, Ascension.Tier(c)) * 39, 38));   // centred on the nameplate, above its gem
            else UI.Place(st, new Vector2(0, 0), new Vector2(0, 0), new Vector2(22, 20), new Vector2(c.rarity * 39, 38));
            // tap the art: he says his next line (the bubble below) with a little bounce; View art opens the art viewer
            int cos = own ? h.costume : 0;
            UI.Click(art, () =>
            {
                if (c.tapLines == null || c.tapLines.Count == 0) return;
                AudioManager.I.Sfx("click");
                NextLine();
                var at = art != null ? art.transform : null;
                UI.Tween(0.28f, k => { if (at != null) { float b = 1f + 0.05f * Mathf.Sin(k * Mathf.PI); at.localScale = new Vector3(b, b, 1); } });
            }, false);
            var view = UI.Button(frame.transform, "View art", () => ArtViewer.Show(c, cos), BtnStyle.Dark, 26);
            if (framed) UI.Place(view.GetComponent<RectTransform>(), new Vector2(Widgets.FrameWindow.z, Widgets.FrameWindow.y), new Vector2(1, 0), new Vector2(-6, 6), new Vector2(180, 84));   // inside the window, clear of the nameplate
            else UI.Place(view.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 16), new Vector2(180, 84));
            // shifts: a hero with several owned forms switches between them here (one card, one bond); the chosen
            // form is the one on teams, in the hero list and walking the Lodge
            if (own) FormSwitch();
            // previous / next hero in the list you came from
            // idle motion on the art (the inner image breathes inside the frame mask)
            if (art.transform.childCount > 0) art.transform.GetChild(0).gameObject.AddComponent<IdleBreath>();
            var ring = BrowseList();
            if (ring.Count > 1)
            {
                int at = Mathf.Max(0, ring.IndexOf(c.id));
                var prev = Game.DB.Character(ring[(at + ring.Count - 1) % ring.Count]);
                var next = Game.DB.Character(ring[(at + 1) % ring.Count]);
                var swipe = art.gameObject.AddComponent<SwipeNav>();
                swipe.onNext = () => Open(next); swipe.onPrev = () => Open(prev);
                var pb = UI.Button(root, "‹", () => Open(prev), BtnStyle.Dark, 44);
                UI.Place(pb.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(14, -440), new Vector2(96, 170));
                var nb = UI.Button(root, "›", () => Open(next), BtnStyle.Dark, 44);
                UI.Place(nb.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 0.5f), new Vector2(676, -440), new Vector2(90, 170));
            }
            SpeechBubble();
            if (Game.Owned(c.id) != null)
            {
                // favourite and lock stacked in the gap right of the portrait, above the next arrow (owner, 23 Dec)
                const float top = 124f;
                bool fav = HeroExtras.IsFavorite(c.id);
                var fb = UI.Button(root, null, () => { bool on = HeroExtras.ToggleFavorite(c.id); GameRoot.I.Toast(on ? c.ShortName + " is a favourite" : "Removed from favourites"); Rebuild(); }, fav ? BtnStyle.ChipOn : BtnStyle.Chip);
                UI.Place(fb.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 1), new Vector2(676, -top), new Vector2(90, 96));
                var hi = UI.HeartImage(fb.transform, fav);
                UI.Place(hi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52, 52));
                bool lk = HeroExtras.IsLocked(c.id);
                var lb = UI.Button(root, null, () => { bool on = HeroExtras.ToggleLock(c.id); GameRoot.I.Toast(on ? "Locked: Auto team keeps " + c.ShortName + " in place" : "Unlocked"); Rebuild(); }, lk ? BtnStyle.ChipOn : BtnStyle.Chip);
                UI.Place(lb.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 1), new Vector2(676, -top - 106f), new Vector2(90, 96));
                var li = UI.Image(lb.transform, lk ? Color.white : new Color(1, 1, 1, 0.45f), UI.LockIcon != null ? UI.LockIcon : UI.Diamond, "Lock");   // dim when unlocked
                li.preserveAspect = true; li.raycastTarget = false;
                UI.Place(li.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52, 52));
            }

            // the info side sits on an obsidian tablet
            var tablet = UI.Panel(root, UI.PanelColor);
            tablet.raycastTarget = false;
            tablet.rectTransform.anchorMin = new Vector2(0, 0); tablet.rectTransform.anchorMax = new Vector2(1, 1);
            tablet.rectTransform.offsetMin = new Vector2(680, 6); tablet.rectTransform.offsetMax = new Vector2(-30, -14 - GameRoot.PillClear);   // under the currency pill
            var right = UI.Node("Info", root);
            right.anchorMin = new Vector2(0, 0); right.anchorMax = new Vector2(1, 1);
            right.offsetMin = new Vector2(708, 20); right.offsetMax = new Vector2(-56, -30 - GameRoot.PillClear);
            UI.VLayout(right, 12);
            // the header (Kyle, 28 Dec): two short rows over the full width, so every tab gets the height. The stats are on the
            // Stats tab and his quote is on the Profile; on 16:9 they lay across the name and the boxes
            infoW = ScreenFit.Width - GameRoot.FrameLeft - 764f;   // the side menu takes its width from the screen
            var head = UI.Node("Head", right);
            UI.VLayout(head, 10);
            UI.Size(head, -1, HeadH);
            // the name, then the element and class boxes at the right, each with its symbol
            var nameRow = Widgets.Row(head, 72, 12);
            var hc = c;
            var nm = UI.Text(nameRow, c.FullName, 54, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(UI.Node("Gap", nameRow), 0, 10, 1);
            var elTag = UI.Tag(nameRow, ElementInfo.Name(c.element), HeroFilter.ElementColor(c.element));
            HeroInfoPopups.Tappable(elTag, ElementInfo.Name(c.element), () => HeroInfoPopups.ShowElement(hc));
            float boxes = HeadTag(elTag, 72, Game.DB != null ? Game.DB.ElementIcon(c.element) : null, true);
            var classTag = UI.Tag(nameRow, ClassInfo.Name(c.Class), HeroFilter.ClassColor(ClassInfo.Archetype(c.Class)));
            if (c.Class == Role.Specialist) classTag.text = HeroFilter.ClassMarkup(ClassInfo.Archetype(c.Class));
            HeroInfoPopups.Tappable(classTag, ClassInfo.Name(c.Class), () => HeroInfoPopups.ShowClass(hc));
            var clIcons = Game.DB != null ? Game.DB.personalityIcons : null;
            int clIx = (int)ClassInfo.Archetype(c.Class);
            boxes += HeadTag(classTag, 72, clIcons != null && clIx < clIcons.Length ? clIcons[clIx] : null, true);
            UI.Size(nm, FitLine(nm, infoW - boxes - 48f, 24), 72);
            // his title, then his personality and Power
            var tags = Widgets.Row(head, 54, 12);
            var title = UI.Text(tags, c.title, 32, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Italic);
            UI.Size(UI.Node("Gap", tags), 0, 10, 1);
            string persLabel = c.personality + " · " + PersonalityInfo.Describe(c.personality);
            var persTag = UI.Tag(tags, persLabel);
            HeroInfoPopups.Tappable(persTag, persLabel, () => HeroInfoPopups.ShowPersonality(hc));
            boxes = HeadTag(persTag, 54, null, false);
            powerText = null;
            if (own)
            {
                string pl = "Power " + Game.Power(c.id).ToString("N0");
                powerText = UI.Tag(tags, pl);
                HeroInfoPopups.Tappable(powerText, pl, () => HeroInfoPopups.ShowPower(hc, Game.Owned(hc.id)));
                boxes += HeadTag(powerText, 54, null, false);
            }
            else boxes += HeadTag(UI.Tag(tags, "Not recruited", UI.Red), 54, null, false);
            UI.Size(title, FitLine(title, infoW - boxes - 48f, 20), 54);
            tabsRow = Widgets.Row(right, 100, 8);   // full width, under the corner
            body = UI.Node("Body", right);
            UI.Size(body, -1, -1, -1, 1);
            ShowTab();
        }

        RectTransform tabsRow, body;
        const float HeadH = 136f;
        Text powerText;

        /// <summary>Keeps a text on one line: it shrinks until it fits the width (no smaller than least). Gives the width it takes.</summary>
        static float FitLine(Text t, float width, int least)
        {
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.resizeTextForBestFit = false;
            var grow = t.GetComponent<GrowText>(); if (grow != null) grow.enabled = false;   // sized here
            while (t.fontSize > least && t.preferredWidth > width) t.fontSize--;
            return Mathf.Min(width, t.preferredWidth + 4f);
        }

        /// <summary>A header box in the small carved frame, as wide as its words (and symbol) need. Gives its width.</summary>
        static float HeadTag(Text tag, float height, Sprite icon, bool lit)
        {
            if (tag == null) return 0f;
            var bg = tag.transform.parent.GetComponent<Image>();
            Carve(bg, lit);
            tag.fontSize = icon != null ? 30 : 27;
            var grow = tag.GetComponent<GrowText>(); if (grow != null) grow.enabled = false;
            float left = 22f;
            if (icon != null)
            {
                var ic = UI.Image(bg.transform, Color.white, icon, "Symbol");
                ic.preserveAspect = true; ic.raycastTarget = false;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(52, 52));
                left = 68f;
            }
            UI.Fill(tag.rectTransform, left, 0, 20, 0);
            float w = tag.preferredWidth + left + 24f;
            var le = bg.GetComponent<LayoutElement>(); if (le == null) le = bg.gameObject.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = w; le.minHeight = le.preferredHeight = height;
            return w;
        }

        /// <summary>Muse's carved border on a box of this page (Kyle, 28 Dec: "the smaller and medium texture boxes on the inside"):
        /// bright gold on what matters now, dark bronze on the rest.</summary>
        static void Carve(Image box, bool lit)
        {
            var old = box.transform.Find(UI.TrimName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            UI.Trim(box, lit ? Color.white : UI.SandstoneDark);
        }

        /// <summary>A medium carved box: the cards on every tab.</summary>
        static Image Card(Transform p, bool lit, string name = "Card")
        {
            var img = UI.Image(p, UI.PanelColor, UI.RoundedSmall, name);
            Carve(img, lit);
            return img;
        }

        /// <summary>How wide the longest tab name is at this text's size, so every tab uses one size.</summary>
        static float Widest(Text t)
        {
            string own = t.text; float w = 0f;
            foreach (var n in TabNames) { t.text = n; w = Mathf.Max(w, t.preferredWidth); }
            t.text = own; return w;
        }

        /// <summary>Puts a freshly built list back at its top for its first frames, while the layout settles.</summary>
        static System.Collections.IEnumerator TopOnceLaidOut(ScrollRect sr)
        {
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                if (sr == null) yield break;
                sr.verticalNormalizedPosition = 1f;
            }
        }
        static readonly string[] TabNames = { "Stats", "Ascend", "Skills", "Bonds", "Costumes", "Profile" };   // six equal tabs on one line (owner, 23 Dec: "Bond & Stories" wrapped)

        /// <summary>Redraws only the tab buttons and the tab's content, so the art (and its idle motion) carries on.</summary>
        void ShowTab()
        {
            if (tabsRow == null || body == null) { Rebuild(); return; }
            // take the old content out of the layout now (Destroy only happens at the end of the frame)
            foreach (var holder in new Transform[] { tabsRow, body })
                for (int i = holder.childCount - 1; i >= 0; i--) { var old = holder.GetChild(i).gameObject; old.SetActive(false); old.transform.SetParent(null, false); UnityEngine.Object.Destroy(old); }
            tab = Mathf.Clamp(tab, 0, TabNames.Length - 1);
            if (tab == 3 && Game.Owned(c.id) != null) { Game.SeeStories(c); GameRoot.I.RefreshTopBar(); }
            for (int i = 0; i < TabNames.Length; i++)
            {
                int k = i;
                // as wide as the row allows beside the Hearth button, so all six fit on a 16:9 screen too (27 Dec)
                float tw = Mathf.Min(200f, (infoW - 176f - 40f) / TabNames.Length);
                var tb = UI.Button(tabsRow, TabNames[i], () => { if (tab == k) return; tab = k; ShowTab(); }, i == tab ? BtnStyle.Gold : BtnStyle.Dark, 28);
                var tl = tb.GetComponentInChildren<Text>(true);
                UI.SetFontStyle(tl, false, FontStyle.Bold);   // the plain face, as on the side menu: "Costumes" ran edge to edge
                tl.fontSize = 30; while (tl.fontSize > 16 && Widest(tl) > tw - 24f) tl.fontSize--;
                UI.Size(tb, tw, 100);   // owner, 23 Dec: 186 wide, so "Costumes" fits on one line inside the carved border
                if (k == 3 && Game.Owned(c.id) != null && Game.HasNewStory(c))
                {
                    var dot = UI.Image(tb.transform, UI.Red, UI.Circle, "Dot"); dot.raycastTarget = false;
                    UI.Place(dot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -10), new Vector2(30, 30));
                    UI.Badge(dot, false);
                }
            }
            var h = Game.Owned(c.id);
            if (h != null) LodgeButton();
            var content = UI.Scroll(body, 12, 4);
            UI.AddScrollBar(content);   // owner, 23 Dec: a bar down the right side
            // the tab opens at its top: built before the body has its height, the list came up scrolled to the bottom,
            // the first card cut under the tabs and the rows above it hidden (owner screenshots, 22 Dec)
            GameRoot.I.StartCoroutine(TopOnceLaidOut(content.GetComponentInParent<ScrollRect>()));
            switch (tab)
            {
                case 0: StatsTab(content, h); break;
                case 1: AscendTab(content, h); break;
                case 2: SkillsTab(content); break;
                case 3: BondTab(content, h); break;
                case 4: CostumeTab(content, h); break;
                case 5: ProfileTab(content, h); break;
            }
        }

        /// <summary>
        /// The lodge: a house button at the end of the tab row (in the row, after Profile, so it never covers a tab),
        /// on every tab, with today's hearts left in its corner (grey at 0). Taking him to the lodge is the same as the
        /// old "Visit ... at the lodge" bar.
        /// </summary>
        void LodgeButton()
        {
            var b = UI.Button(tabsRow, null, () => GameRoot.I.Navigate(ScreenId.InteractRoom, c), BtnStyle.Dark);
            // bigger, on its own at the right end of the row (owner, 20 Dec); out of the row's layout so the tabs don't move
            b.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-84, 0), new Vector2(136, 110));
            var house = UI.Image(b.transform, UI.Gold, Game.DB != null ? Game.DB.MenuIcon("home") : null, "House");
            house.preserveAspect = true; house.raycastTarget = false;
            UI.Place(house.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-4, -2), new Vector2(76, 76));
            if (house.sprite == null) house.sprite = UI.Diamond;
            b.gameObject.AddComponent<PressedLook>();
            // today's hearts left, on a small heart in the top-right corner
            int left = Game.PetsLeft(c.id);
            // Muse's painted heart (Rail/nav_interact_small, owner 23 Dec), greyed when none are left; the plain pink heart without it
            var heartArt = Resources.Load<Sprite>("Rail/nav_interact_small");
            Color heartTint = heartArt != null ? (left > 0 ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f)) : (left > 0 ? new Color(1f, 0.42f, 0.55f, 1f) : new Color(0.5f, 0.47f, 0.45f, 1f));
            var heart = UI.Image(b.transform, heartTint, heartArt != null ? heartArt : UI.Heart, "Hearts");
            heart.raycastTarget = false; heart.preserveAspect = true;
            UI.Place(heart.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -10), heartArt != null ? new Vector2(50, 50) : new Vector2(42, 38));
            var n = UI.Text(heart.transform, left.ToString(), 21, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Shadow(n, 2);
            UI.Fill(n.rectTransform, 0, 2, 0, 0);
        }

        /// <summary>Level and EXP, then the four stats two by two (Stats tab).</summary>
        void StatsBlock(RectTransform p, HeroSave h)
        {
            var cfg = Game.DB.battle;
            var s = Game.Stats(c.id);
            if (h != null)
            {
                // at max level: MAX and a full rainbow bar (the leftover EXP stays saved for a higher cap later)
                bool maxLv = h.level >= Game.LevelCap;
                var top = Widgets.Row(p, 40, 12);
                UI.Size(UI.Text(top, "Level " + h.level + " / " + Game.LevelCap, 32, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold), 460, 40);
                UI.Size(UI.Node("Gap", top), 0, 10, 1);
                UI.Size(UI.Text(top, maxLv ? "MAX" : h.xp.ToString("N0") + " / " + cfg.XpNeed(h.level).ToString("N0") + " EXP", 26, maxLv ? UI.GoldBright : UI.Mute, TextAnchor.MiddleRight, false, FontStyle.Bold), 360, 40);
                if (maxLv) Widgets.RainbowBar(p, 16);
                else Widgets.Bar(p, h.xp / (float)cfg.XpNeed(h.level), UI.Gold, 16); // EXP is gold
            }
            // bars (owner, 20 Dec): measured against the game's real ceiling for that stat; gold is what his level gives,
            // the stat's own colour is what ascension, bond and gear add on top. HP is a number only, with "+X from gear".
            int lvl = h != null ? h.level : 1;
            var lvOnly = Game.BaseStats(c, cfg, lvl, 0, 0, 0);
            var noGear = h != null ? Game.BaseStats(c, cfg, h.level, h.awakening, h.bond, h.stars) : lvOnly;
            // each stat opens a pop-up: what the stat does and where his number comes from (owner, 22 Dec)
            var hc = c;
            var row = Widgets.Row(p, 58, 14);
            HeroInfoPopups.TapArea(StatBox(row, "HP", s.hp, 0, 0, Color.clear, s.hp - noGear.hp), () => HeroInfoPopups.ShowStat(hc, "HP", s.hp, lvOnly.hp, noGear.hp, lvl));
            HeroInfoPopups.TapArea(StatBox(row, "ATK", s.atk, lvOnly.atk, StatCeiling(1), new Color32(222, 74, 58, 255)), () => HeroInfoPopups.ShowStat(hc, "ATK", s.atk, lvOnly.atk, noGear.atk, lvl));
            row = Widgets.Row(p, 58, 14);
            HeroInfoPopups.TapArea(StatBox(row, "DEF", s.def, lvOnly.def, StatCeiling(2), new Color32(70, 140, 230, 255)), () => HeroInfoPopups.ShowStat(hc, "DEF", s.def, lvOnly.def, noGear.def, lvl));
            HeroInfoPopups.TapArea(StatBox(row, "SPD", s.spd, lvOnly.spd, StatCeiling(3), new Color32(86, 196, 104, 255), 0, StatCeiling(4)), () => HeroInfoPopups.ShowStat(hc, "SPD", s.spd, lvOnly.spd, noGear.spd, lvl));
        }

        void StatsTab(RectTransform p, HeroSave h)
        {
            var cfg = Game.DB.battle;
            StatsBlock(p, h);
            if (h != null)
            {
                var m = Game.Mods(c.id);
                var mt = ModInfo.Summary(m);
                if (mt.Length > 0) { var mx = UI.Text(p, "<color=#e3b341>Gear bonuses:</color> " + mt, 21, UI.Ink); UI.Size(mx, -1, 34); mx.resizeTextForBestFit = true; mx.resizeTextMinSize = 18; mx.resizeTextMaxSize = mx.fontSize; mx.verticalOverflow = VerticalWrapMode.Truncate; }
            }
            if (h != null) { if (Unlocks.Has(Feature.Weapons)) EquipRow(p, h); else LockedNote(p, Feature.Weapons); }
            if (h != null && !Unlocks.Has(Feature.LevelUp)) LockedNote(p, Feature.LevelUp);
            else if (h != null)
            {
                if (h.level >= Game.LevelCap)
                {
                    // nothing left to buy: no buttons, no prices (Kyle, 29 Dec)
                    var mx = UI.Text(p, Game.LevelCap < cfg.maxLevel ? "Highest level in Act 1. Act 2 raises it." : "Max level", 32, UI.GoldBright, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                    UI.Size(mx, -1, 110);
                    return;
                }
                // Train and Feed side by side, what each gives under them
                int cost = h.level * Game.DB.trainCostPerLevel;
                float half = (infoW - 60f) * 0.5f;
                var row = Widgets.Row(p, 110, 16);
                var b = UI.Button(row, "Train · " + cost.ToString("N0") + " beans", () =>
                {
                    Game.Save.gold -= cost; h.level++; h.xp = 0; Game.Commit();
                    AudioManager.I.Sfx("buff");
                    GameRoot.I.Toast(c.displayName + " reached level " + h.level);
                    Rebuild();
                }, BtnStyle.Gold, 32);
                UI.Size(b, 0, 110, 1);
                b.interactable = Game.Save.gold >= cost;
                int dishes = FarmUI.DishCount();
                bool shop = dishes == 0 && Unlocks.Has(Feature.Shop);   // no dishes: the button goes where they are
                var tonic = UI.Button(row, shop ? "Get dishes" : dishes > 0 ? "Feed a dish (" + GameRoot.Short(dishes) + ")" : "Feed a dish", () =>
                {
                    if (shop) GameRoot.I.Navigate(ScreenId.Shop);
                    else if (Tutorial.Active && !Tutorial.Done("levelup") && FarmUI.FeedAtole(h)) Rebuild();   // the levelup lesson: one Atole, no picker
                    else FarmUI.Feed(h, Rebuild);
                }, BtnStyle.Dark, 30);
                UI.Size(tonic, 0, 110, 1);
                tonic.interactable = shop || dishes > 0;
                TutorialCoach.Mark("hero_tonic", tonic);
                var notes = Widgets.Row(p, 60, 16);
                var note = UI.Text(notes, "Next level: " + HeroExtras.NextLevelGain(c, h), 22, UI.Ink, TextAnchor.UpperCenter);
                UI.Size(note, half, 60, 1); note.resizeTextForBestFit = true; note.resizeTextMinSize = 16; note.resizeTextMaxSize = 24;
                var tn = UI.Text(notes, "Atole gives +400 EXP. " + Mathf.Max(0, cfg.XpNeed(h.level) - h.xp).ToString("N0") + " EXP to the next level", 22, UI.Mute, TextAnchor.UpperCenter);
                UI.Size(tn, half, 60, 1); tn.resizeTextForBestFit = true; tn.resizeTextMinSize = 16; tn.resizeTextMaxSize = 24;
            }
        }

        [AutoStaticsCleanup] static int[] statCeil;
        /// <summary>
        /// The top of the stat bars (1 ATK, 2 DEF, 3 SPD): the best any hero reaches at max level, full ascension (5-star tier,
        /// last rank) and max bond, plus room for gear (+20%, SPD +8), rounded up. Worked out once from the roster.
        /// </summary>
        public static int StatCeiling(int stat)
        {
            if (statCeil == null)
            {
                var cfg = Game.DB.battle;
                int top = BattleConfig.ClimbRanks;
                int a = 1, d = 1, sp = 1, slow = 999;
                foreach (var ch in Game.DB.characters)
                {
                    if (ch == null) continue;
                    var m = Game.BaseStats(ch, cfg, Game.LevelCap, top, 5, 5);
                    a = Mathf.Max(a, m.atk); d = Mathf.Max(d, m.def); sp = Mathf.Max(sp, m.spd);
                    slow = Mathf.Min(slow, Game.BaseStats(ch, cfg, 1, 0, 0, 0).spd);
                }
                // index 4: where the SPD bar starts (speeds sit close together, so it starts just under the slowest hero)
                statCeil = new[] { 0, Mathf.CeilToInt(a * 1.2f / 50f) * 50, Mathf.CeilToInt(d * 1.2f / 50f) * 50, Mathf.CeilToInt((sp + 8) / 10f) * 10,
                                   Mathf.Max(0, Mathf.FloorToInt((slow - 10) / 10f) * 10) };
            }
            return statCeil[Mathf.Clamp(stat, 0, 4)];
        }

        /// <summary>One stat in a small carved box: icon, name, the bar (gold to his level's value, then lapColor to his full value,
        /// against ceiling) and the number. ceiling 0 = no bar (HP), with "+gear from gear" in its place when gear is above 0.</summary>
        static Image StatBox(Transform row, string label, int value, int baseValue, int ceiling, Color lapColor, int gear = 0, int floor = 0)
        {
            var box = UI.Image(row, UI.PanelColor, UI.Pill, "Stat_" + label);
            Carve(box, false);
            UI.Size(box, 0, 58, 1);
            var hl = UI.HLayout(box, 12, 0, TextAnchor.MiddleLeft); hl.padding = new RectOffset(18, 22, 0, 0);
            var icon = StatIcon(label);
            if (icon != null) { var ic = UI.Image(box.transform, Color.white, icon, "Icon"); ic.preserveAspect = true; ic.raycastTarget = false; UI.Size(ic, 36, 36); }
            UI.Size(UI.Text(box.transform, label, 28, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold), 62, 40);
            var holder = UI.Node("BarHolder", box.transform); UI.Size(holder, 60, 16, 1);   // the bar stretches; the number sits at the right edge
            if (ceiling > 0)
            {
                // the full value in the stat's colour underneath, his level's share in gold on top
                float span = Mathf.Max(1f, ceiling - floor);
                var lap = Widgets.Bar(holder, (value - floor) / span, lapColor, 16);
                UI.Fill(lap.transform.parent.GetComponent<RectTransform>());
                var gold = UI.Image(lap.transform.parent, UI.Gold, UI.White, "Base");
                gold.type = Image.Type.Filled; gold.fillMethod = Image.FillMethod.Horizontal;
                gold.fillAmount = Mathf.Clamp01((Mathf.Min(baseValue, value) - floor) / span);
                gold.raycastTarget = false;
                var shade = gold.gameObject.AddComponent<UIGradient>(); shade.top = Color.white; shade.bottom = new Color(0.7f, 0.7f, 0.7f, 1f);
                UI.Fill(gold.rectTransform, 4, 3, 4, 3);
            }
            else if (gear > 0)
            {
                var g = UI.Text(holder, "+" + gear + " from gear", 20, UI.Mute, TextAnchor.MiddleRight, false, FontStyle.Italic);
                UI.Fill(g.rectTransform, 0, -10, 0, -10);
            }
            UI.Size(UI.Text(box.transform, value.ToString("N0"), 30, UI.Ink, TextAnchor.MiddleRight, false, FontStyle.Bold), 96, 40);
            return box;
        }

        static Sprite StatIcon(string label) { return label == "HP" ? UI.StatHp : label == "ATK" ? UI.StatAtk : label == "DEF" ? UI.StatDef : label == "SPD" ? UI.StatSpd : null; }

        void SkillsTab(RectTransform p)
        {
            var cfg = Game.DB.battle;
            var h = Game.Owned(c.id);
            // the class, then his personality (his subclass: a small effect borrowed from its class, or a stronger class passive when it matches)
            PassiveLine(p, ClassInfo.Archetype(c.Class), ClassInfo.Name(c.Class), ClassInfo.Passive(c.Class));
            PassiveLine(p, c.personality, c.personality.ToString(), cfg.DescribeSubclass(c));
            MoveCard(p, h, MoveKind.Attack, "Basic", "Attack", "Basic strike for " + Mathf.RoundToInt(100 * cfg.MoveMultiplier(MoveKind.Attack, h != null ? h.atkLv : 1)) + "% ATK. Builds " + cfg.energyOnAttack + " energy.", UI.Mute);
            MoveCard(p, h, MoveKind.Skill, "Skill", c.skill.name, cfg.DescribeSkill(c.skill), ElementInfo.Color(c.element));
            MoveCard(p, h, MoveKind.Ultimate, "Ultimate", c.ultimate.name, cfg.DescribeUltimate(c.ultimate), UI.RarityColor(5));
        }

        /// <summary>A symbol, a name in gold and what it does, on one line (two when it must).</summary>
        static void PassiveLine(RectTransform p, Personality symbol, string name, string text)
        {
            var row = Widgets.Row(p, 52, 14);
            UI.PersonalityIcon(row, symbol, 48);
            foreach (var lead in new[] { name + ": ", "Subclass " + name + " " }) if (text.StartsWith(lead, StringComparison.Ordinal)) text = text.Substring(lead.Length);
            if (text.Length > 0) text = char.ToUpperInvariant(text[0]) + text.Substring(1);
            var t = UI.Text(row, "<color=#" + ColorUtility.ToHtmlStringRGB(UI.GoldBright) + "><b>" + name + "</b></color>   " + text, 26, UI.Ink);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 26; t.verticalOverflow = VerticalWrapMode.Truncate;
            UI.Size(t, 0, 52, 1);
        }

        /// <summary>
        /// One move's card (owner, 23 Dec: "more readable"): the medium carved frame in dark bronze
        /// (Kyle, 28 Dec). Icon on the left; the name; its kind and level with the reach and status chips; the description; on the
        /// right the Level up button with its cost under it. Three fit a 16:9 screen without scrolling.
        /// </summary>
        static float SlimChip(Text tag)
        {
            var bg = tag.transform.parent.GetComponent<Image>();
            tag.fontSize = 23;
            var grow = tag.GetComponent<GrowText>(); if (grow != null) grow.enabled = false;
            UI.Fill(tag.rectTransform, 12, 0, 10, 0);
            var le = bg.GetComponent<LayoutElement>(); if (le == null) le = bg.gameObject.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = tag.preferredWidth + 30f; le.minHeight = le.preferredHeight = 34;   // set directly: UI.Size keeps a tappable at least a thumb tall
            return le.preferredWidth;
        }

        const float MoveH = 165f;
        void MoveCard(Transform p, HeroSave h, MoveKind k, string kind, string name, string desc, Color accent)
        {
            var cfg = Game.DB.battle;
            int lv = h != null ? h.MoveLevel(k) : 1;
            float mul = cfg.MoveMultiplier(k, lv);
            var card = Card(p, false, "Move");
            const float rightW = 214f;
            float cardH = MoveH;   // grows for a long description or many chips, so the words never get tiny
            var row = k == MoveKind.Attack ? c.attackRow : k == MoveKind.Skill ? c.skillRow : c.ultRow;
            var statuses = HeroInfoPopups.StatusesIn(desc);
            bool reachChip = k == MoveKind.Attack || row != RowAttack.None;

            // owner, 23 Dec: the battle's own command discs (Resources/BattleHud: disc, mark and carved rim) as the move's
            // icon, with its level on a small tag at the lower right; the plain coloured circle when the art is missing
            string slug = k == MoveKind.Attack ? "attack" : k == MoveKind.Skill ? "skill" : "ultimate";
            var discArt = Resources.Load<Sprite>("BattleHud/hud_disc_" + slug);
            const float disc = 96f;   // owner, 23 Dec: bigger symbols (were 66)
            var ic = UI.Image(card.transform, discArt != null ? Color.white : accent, discArt != null ? discArt : UI.Circle, "Icon");
            UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(38, 2), new Vector2(disc, disc));
            if (discArt != null)
            {
                var mark = Resources.Load<Sprite>("BattleHud/hud_icon_" + slug);
                if (mark != null) { var mk = UI.Image(ic.rectTransform, Color.white, mark, "Mark"); mk.preserveAspect = true; UI.Fill(mk.rectTransform, disc * 0.1f, disc * 0.1f, disc * 0.1f, disc * 0.1f); }
                var rimArt = Resources.Load<Sprite>("BattleHud/hud_rim");
                if (rimArt != null) { var rim = UI.Image(ic.rectTransform, Color.white, rimArt, "Rim"); UI.Fill(rim.rectTransform, -disc * 0.15f, -disc * 0.15f, -disc * 0.15f, -disc * 0.15f); }
                var tag = UI.Image(ic.rectTransform, new Color(0.06f, 0.048f, 0.04f, 0.96f), UI.Pill, "Level");
                UI.Place(tag.rectTransform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(54, 42));   // owner, 23 Dec: a bigger level number
                UI.Trim(tag, UI.GoldDeep, true);
                var lt = UI.Text(tag.transform, lv.ToString(), 30, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Fill(lt.rectTransform);
            }
            else
            {
                var lt = UI.Text(ic.transform, lv.ToString(), 32, UI.DarkText, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Fill(lt.rectTransform);
            }

            string meta = kind + "  ·  Lv " + lv + "/" + cfg.moveMaxLevel + (lv > 1 ? "  <color=#35c48d>+" + Mathf.RoundToInt((mul - 1) * 100) + "%</color>" : "");
            const float textL = 166f;   // clears the symbol and its rim
            float textW = infoW - 30f - textL - rightW - 44f;   // what is left beside the Level up column (and the scroll bar)
            var n = UI.Text(card.transform, name, 30, UI.Gold, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            FitLine(n, textW, 20);
            UI.Place(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(textL, -14), new Vector2(textW, 36));
            // its kind and level, then the reach and status chips
            var line = UI.Node("Line", card.transform);
            UI.Place(line, new Vector2(0, 1), new Vector2(0, 1), new Vector2(textL, -52), new Vector2(textW, 34));
            UI.HLayout(line, 10, 0, TextAnchor.MiddleLeft);
            var mt = UI.Text(line, meta, 23, UI.Mute, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            float room = textW - FitLine(mt, textW * 0.62f, 18) - 10f;
            UI.Size(mt, textW - room - 10f, 34);
            if (reachChip)
            {
                string rl = (k == MoveKind.Attack ? c.attackReach.ToString() : "") + (row != RowAttack.None ? (k == MoveKind.Attack ? " · " : "") + row : "");
                var reach = c.attackReach; var rw = row;
                var rt2 = UI.Tag(line, rl);
                HeroInfoPopups.Tappable(rt2, rl, () => HeroInfoPopups.ShowReach(reach, rw));
                room -= SlimChip(rt2) + 10f;
            }
            float under = 0f;
            foreach (var st in statuses)
            {
                var sn = st;
                var stt = UI.Tag(line, sn, UI.Mute);
                HeroInfoPopups.Tappable(stt, sn, () => HeroInfoPopups.ShowStatus(sn));
                float w = SlimChip(stt) + 10f;
                if (w > room)
                {
                    // a row of its own for what doesn't fit beside the level
                    under += 40f;
                    line = UI.Node("Line", card.transform);
                    UI.Place(line, new Vector2(0, 1), new Vector2(0, 1), new Vector2(textL, -52f - under), new Vector2(textW, 34));
                    UI.HLayout(line, 10, 0, TextAnchor.MiddleLeft);
                    stt.transform.parent.SetParent(line, false);
                    room = textW;
                }
                room -= w;
            }
            var d = UI.Text(card.transform, desc, 25, UI.Ink, TextAnchor.UpperLeft);
            var dg = d.GetComponent<GrowText>(); if (dg != null) dg.enabled = false;
            float dTop = 90f + under, dH = MoveH - 90f - 16f;
            UI.Place(d.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(textL, -dTop), new Vector2(textW, dH));
            for (d.fontSize = 25; d.fontSize > 21 && d.preferredHeight > dH; d.fontSize--) { }
            float needs = Mathf.Max(dH, d.preferredHeight);
            d.rectTransform.sizeDelta = new Vector2(textW, needs);
            cardH = Mathf.Max(MoveH, dTop + needs + 18f);
            UI.Size(card, -1, cardH);

            // the right column: the Level up button, its cost just under it
            var col = UI.Node("Right", card.transform);
            UI.Place(col, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(rightW, 146));
            if (h == null) return;
            if (lv >= cfg.moveMaxLevel)
            {
                var mx = UI.Text(col, "Max level", 26, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Fill(mx.rectTransform);
                return;
            }
            int gold, sc, tm;
            cfg.MoveCost(lv, out gold, out sc, out tm);
            string cost = gold.ToString("N0") + " beans" + (sc > 0 || tm > 0 ? "\n" : "") + (sc > 0 ? sc + (sc > 1 ? " Painted Codices" : " Painted Codex") : "") + (tm > 0 ? (sc > 0 ? "  ·  " : "") + tm + (tm > 1 ? " Old Codices" : " Old Codex") : "");
            string why;
            bool ok = Game.CanLevelMove(h, k, out why);
            if (!Unlocks.Has(Feature.Skills)) { ok = false; why = "Clear " + Unlocks.Of(Feature.Skills).stage; }
            var b = UI.Button(col, ok ? "Level up" : why, () =>
            {
                if (Game.LevelMove(h, k)) { AudioManager.I.Sfx("buff"); GameRoot.I.Toast(name + " reached level " + h.MoveLevel(k) + "!"); Rebuild(); }
            }, ok ? BtnStyle.Gold : BtnStyle.Dark, 28);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(rightW, 100));
            var bl = b.GetComponentInChildren<Text>(true);
            if (bl != null) { bl.resizeTextForBestFit = true; bl.resizeTextMinSize = 17; bl.resizeTextMaxSize = 28; bl.verticalOverflow = VerticalWrapMode.Truncate; UI.Fill(bl.rectTransform, 18, 10, 18, 10); }   // "Needs 3 scrolls" and the like take two lines
            b.interactable = ok;
            var ct = UI.Text(col, cost, 20, UI.Mute, TextAnchor.MiddleCenter);
            ct.fontSize = 21; ct.lineSpacing = 0.85f;
            UI.Place(ct.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -2), new Vector2(rightW, 44));
        }

        /// <summary>The hero's free bonus story: opens when his campaign boss stage is cleared, no bond or recruiting needed.</summary>
        void BonusCard(RectTransform p)
        {
            var b = Game.DB.Bonus(c);
            if (b == null || b.story == null) return;
            bool open = Game.BonusOpen(c), read = Game.BonusRead(c);
            var card = Card(p, open && !read, "BonusStory");
            UI.Size(card, -1, 124);
            var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = open ? 1 : 0.6f;
            var star = UI.StarImage(card.transform, UI.Gold);
            UI.Place(star.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(48, 48));
            var t = UI.Text(card.transform, "Bonus story · " + b.story.title, 30, UI.Ink, TextAnchor.LowerLeft, true, FontStyle.Bold); UI.Fill(t.rectTransform, 96, 14, 260, 64);
            var stg = Game.DB.Stage(b.stage);
            string status = open ? (read ? "<color=#ffd36a>✓ Read</color> · free, no bond needed" : "<color=#ff8a9a><b>New</b></color> · free · first read gives " + Game.DB.storyFirstReadGems + " gems" + (Game.Owned(c.id) != null ? " and bond" : ""))
                : "Free. Unlocks when you clear stage " + b.stage + (stg != null ? " (" + stg.displayName + ")" : "") + " and free " + c.ShortName + ".";
            var s = UI.Text(card.transform, status, 21, UI.Mute, TextAnchor.UpperLeft); UI.Fill(s.rectTransform, 96, 64, 260, 12);
            if (open)
            {
                var btn = UI.Button(card.transform, read ? "Replay" : "Read", () => GameRoot.I.Story.Play(b.story, () =>
                {
                    bool up;
                    if (Game.FinishBonus(c, out up)) { AudioManager.I.Sfx("coin"); GameRoot.I.Toast("+" + Game.DB.storyFirstReadGems + " Aether Gems" + (up ? " · bond rose to " + Game.Owned(c.id).bond : "")); }
                    GameRoot.I.RefreshScreen();
                }, -1, null, "Bonus story · " + c.ShortName), read ? BtnStyle.Dark : BtnStyle.Gold, 28);
                UI.Place(btn.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(214, 100));
            }
        }

        void BondTab(RectTransform p, HeroSave h)
        {
            int cap = h != null ? Game.BondCap(h.id) : 5;   // 5 in Act 1 and for a child; 10 once Act 2 starts
            int bond = h != null ? Mathf.Min(h.bond, cap) : 0;
            var row = Widgets.Row(p, 44, 18);
            UI.Hearts(row, bond, cap, cap > 5 ? 26 : 34);
            var bt = UI.Text(row, "Bond " + bond + " / " + cap + (h != null ? "  ·  " + Game.BondStage(bond) : "") + (h != null && bond < cap ? "   <size=22><color=#cbb99e>" + h.bondPoints + "/" + Game.BondNeed(bond) + " to next</color></size>" : ""), 28, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Size(bt, 640, 44);
            string why = h != null ? Game.BondCapReason(h.id) : "";
            var note = UI.Text(p, "Grows when he fights on your team, when you chat, and with gifts." + (string.IsNullOrEmpty(why) ? "" : "  " + why), 21, UI.Mute);
            UI.Size(note, -1, 34); note.resizeTextForBestFit = true; note.resizeTextMinSize = 18; note.resizeTextMaxSize = note.fontSize; note.verticalOverflow = VerticalWrapMode.Truncate;
            // his stories first, then what each bond opens (Kyle, 28 Dec)
            BonusCard(p);
            for (int i = 0; i < c.episodes.Count; i++)
            {
                var ep = c.episodes[i];
                if (ep == null) continue;
                int idx = i;
                bool open = Game.EpisodeUnlocked(c, i);
                bool read = Game.Save.readStories.Contains(Game.EpisodeKey(c, i));
                var card = Card(p, open && !read, "Story");
                UI.Size(card, -1, 124);
                var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = open ? 1 : 0.62f;
                // owner, 25 Dec: a story you've read shows a gold tick in place of its number
                var num = UI.Text(card.transform, open && read ? "✓" : (i + 1).ToString(), open && read ? 44 : 40, open && read ? UI.GoldBright : UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Place(num.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(66, 70));   // inside the carved edge
                var t = UI.Text(card.transform, ep.title, 30, UI.Ink, TextAnchor.LowerLeft, true, FontStyle.Bold); UI.Fill(t.rectTransform, 96, 14, 260, 64);
                string status = open ? (read ? "<color=#ffd36a>✓ Read</color>" : "<color=#ff8a9a><b>New</b></color> · first read gives " + Game.DB.storyFirstReadGems + " gems and bond") : h != null ? "Unlocks at Bond " + Game.EpisodeRequirement(i) : "Recruit to unlock";
                var s = UI.Text(card.transform, status, 21, UI.Mute, TextAnchor.UpperLeft); UI.Fill(s.rectTransform, 96, 64, 260, 12);
                if (open)
                {
                    var b = UI.Button(card.transform, read ? "Replay" : "Read", () => GameRoot.I.Story.Play(ep, () => GameRoot.I.RefreshScreen(), idx, c), read ? BtnStyle.Dark : BtnStyle.Gold, 28);
                    UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(214, 100));
                }
            }
            // the stories still to be written: their slots show where they will open (a child's stop at Bond 5)
            var reqs = Game.EpisodeBonds;
            for (int i = c.episodes.Count; i < reqs.Length; i++)
            {
                if (c.child && reqs[i] > 5) break;
                var slot = Card(p, false, "StorySlot");
                UI.Size(slot, -1, 84);
                var sg = slot.gameObject.AddComponent<CanvasGroup>(); sg.alpha = 0.45f;
                var st = UI.Text(slot.transform, (i + 1) + "    " + (i == reqs.Length - 1 ? "The finale" : "Bond story " + (i + 1)) + "   <size=21><color=#" + ColorUtility.ToHtmlStringRGB(UI.Mute) + ">Bond " + reqs[i] + "  ·  coming in an update</color></size>", 28, UI.Ink, TextAnchor.MiddleLeft);
                UI.Fill(st.rectTransform, 34, 8, 24, 8);
            }
            BondTrack(p, bond, cap);
        }

        /// <summary>Owner, 21 Dec (Bond to 10): what each bond level opens, ticked off as he reaches it. Levels past his cap show why they're closed.</summary>
        static readonly string[] bondRewards =
        {
            "His Basics on the Profile",
            "Favourites  ·  Bond story 2",
            "Likes and dislikes  ·  New voice lines",
            "Personality  ·  Bond story 3",
            "His secret  ·  A Hearth hangout",
            "Bond story 4",
            "An item for his Hearth room",
            "Bond story 5",
            "New voice lines",
            "The finale story  ·  A title  ·  +3% stats  ·  A gold bond crest on his cards",
        };

        void BondTrack(RectTransform p, int bond, int cap)
        {
            var card = Card(p, false, "BondTrack");
            var vl = card.gameObject.AddComponent<VerticalLayoutGroup>(); vl.padding = new RectOffset(30, 26, 24, 24); vl.spacing = 4; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false;
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            UI.Text(card.transform, "What each bond opens", 28, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold).gameObject.AddComponent<LayoutElement>().preferredHeight = 40;
            int shown = c.child ? 5 : bondRewards.Length;   // a child's track ends at 5 (a later form carries on)
            string ok = ColorUtility.ToHtmlStringRGB(UI.JadeBright);
            for (int i = 0; i < shown; i++)
            {
                bool got = bond >= i + 1, closed = i + 1 > cap;
                string line = (got ? "<color=#" + ok + ">✓</color> " : "    ") + "<b>Bond " + (i + 1) + "</b>   " + (i == bondRewards.Length - 1 ? bondRewards[i].Replace("+3%", "+" + Mathf.RoundToInt(Game.DB.battle.bond10Bonus * 100) + "%") : bondRewards[i]);
                if (closed && i + 1 == cap + 1) line += c.child ? "   <size=19>(not yet)</size>" : "   <size=19>(opens in Act 2)</size>";
                var t = UI.Text(card.transform, line, 22, got ? UI.Ink : UI.Mute, TextAnchor.MiddleLeft);
                t.gameObject.AddComponent<LayoutElement>().preferredHeight = 34;
            }
            var foot = UI.Text(card.transform, c.child ? "Bond 5 is as far as " + c.ShortName + " goes for now." : "New voice lines, hangouts and room items arrive with updates.", 19, UI.Mute, TextAnchor.MiddleLeft);
            foot.gameObject.AddComponent<LayoutElement>().preferredHeight = 30;
        }

        // ---------- Profile tab (owner-approved 20 Dec 2026) ----------
        // Name, species and voice lines always show; the rest opens with bond (see HeroProfiles).

        void ProfileTab(RectTransform p, HeroSave h)
        {
            var pr = HeroProfiles.Get(c.id);
            int bond = h != null ? h.bond : 0;
            // his own words first (Kyle, 28 Dec: moved here from the header)
            if (!string.IsNullOrEmpty(c.quote))
            {
                var q = UI.Text(p, "\u201C" + c.quote + "\u201D", 30, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Italic);
                UI.Size(q, -1, 68); q.resizeTextForBestFit = true; q.resizeTextMinSize = 20; q.resizeTextMaxSize = 30; q.verticalOverflow = VerticalWrapMode.Truncate;
            }
            // the cards in pairs, side by side; species, age, birthday and homeland are back in Basics (owner, 20 Dec)
            var row = ProfilePair(p);
            var basics = ProfileCard(row, "Basics");
            ProfileLine(basics, "Species", pr != null ? pr.species : "Unknown");
            var say = HeroProfiles.Pronounce(c.id);   // owner, 26 Dec: how to say a Nahuatl name, always shown
            if (say != null) ProfileLine(basics, "Say it", say);
            if (h == null)
            {
                ProfileLock(basics, "Recruit " + c.ShortName + " to learn more");
                UI.Size(UI.Node("Spacer", row), 0, -1, 1);   // Basics keeps half the width
                VoiceCard(p); return;
            }
            if (pr == null) { UI.Size(UI.Node("Spacer", row), 0, -1, 1); VoiceCard(p); return; }
            if (bond >= 1)
            {
                ProfileLine(basics, "Age", pr.age);
                ProfileLine(basics, "Birthday", pr.birthday);
                ProfileLine(basics, "Homeland", pr.homeland);
                ProfileLine(basics, "Height", pr.height);
                ProfileLine(basics, "Weight", pr.weight);
                ProfileLine(basics, "Blood type", pr.blood);
                ProfileLine(basics, "Origin", pr.origin);
            }
            else ProfileLock(basics, "Bond 1");
            var fav = ProfileCard(row, "Favourites");
            if (bond >= 2)
            {
                ProfileLine(fav, "Food", pr.food);
                ProfileLine(fav, "Drink", pr.drink);
                ProfileLine(fav, "Place", pr.place);
                ProfileLine(fav, "Pastime", pr.pastime);
            }
            else ProfileLock(fav, "Bond 2");

            row = ProfilePair(p);
            var likes = ProfileCard(row, "Likes");
            var dislikes = ProfileCard(row, "Dislikes");
            if (bond >= 3) { ProfileText(likes, pr.likes, false); ProfileText(dislikes, pr.dislikes, false); }
            else { ProfileLock(likes, "Bond 3"); ProfileLock(dislikes, "Bond 3"); }

            // where he goes in the city, and his invitation (owner's request, 20 Dec): from Bond 3. The 3D city's routines,
            // so only while it is on (Hearth.Lodge3DEnabled; owner 26 Dec: routines are dropped in the Hearth)
            if (HearthCity.On && !Hearth.Lodge3DEnabled)   // the Hearth's city map (beta): his hours, from Bond 3
            {
                var spots = ProfileCard(p, "In the city");
                if (bond < 3) ProfileLock(spots, "Bond 3");
                else foreach (var e in HearthCity.Times(c.id)) ProfileLines2(spots, "Hours", HearthCity.Hours(e), "Place", e.place);
            }
            if (Hearth.Lodge3DEnabled)
            {
                var city = ProfileCard(p, "In the city");
                HeroCityHours.Entry ce;
                LodgeCityScreen.BathVisit bath = default(LodgeCityScreen.BathVisit);
                bool bathing = bond >= 3 && LodgeCityScreen.BathToday(c.id, out bath);
                if (bond >= 3)
                {
                    HeroCityHours.Entry cur;
                    string mr;
                    int hr = DateTime.Now.Hour;
                    string nowAt = LodgeCityScreen.MatchFor(c.id, out mr) && hr >= LodgeCityScreen.MatchFrom && hr < LodgeCityScreen.MatchTo ? "The Great Ball Court"
                                 : LodgeCityScreen.BathingNow(c.id) ? "The Great Bathhouse" : HeroCityHours.Current(c.id, out cur) ? cur.place : null;
                    if (nowAt != null)
                    {
                        var now = UI.Text(city, "Out now at " + nowAt, 24, UI.Gold, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                        UI.Size(now, -1, 34);
                    }
                    string rivalId;
                    if (LodgeCityScreen.MatchFor(c.id, out rivalId))
                    {
                        var rc = Game.DB != null ? Game.DB.Character(rivalId) : null;
                        ProfileLine(city, "Match today", LodgeCityScreen.MatchFrom.ToString("00") + ":00 to " + LodgeCityScreen.MatchTo.ToString("00") + ":00 · vs " + (rc != null ? rc.ShortName : rivalId) + " · The Great Ball Court");
                    }
                    if (bathing) ProfileLine(city, "Bath today", bath.from.ToString("00") + ":00 to " + bath.to.ToString("00") + ":00 · The Great Bathhouse");
                }
                if (bond < 3) ProfileLock(city, "Bond 3");
                else if (!HeroCityHours.Get(c.id, out ce)) ProfileLock(city, "Coming soon");
                else
                {
                    // compact (owner, 20 Dec): two facts to a row
                    foreach (var e in HeroCityHours.AllFor(c.id))   // some heroes have two places (the bathhouse regulars)
                        ProfileLines2(city, "Hours", HeroCityHours.Hours(e), "Place", e.place);
                    string oName, oPlace, oWhen;
                    if (LodgeCityScreen.OutingInfo(ce.outing, out oName, out oPlace, out oWhen))
                    {
                        ProfileLines2(city, "Invitation", oName, "When", oWhen);
                        ProfileLines2(city, "Where", oPlace, null, null);
                    }
                }
            }

            row = ProfilePair(p);
            var pers = ProfileCard(row, "Personality");
            if (bond >= 4)
            {
                ProfileLine(pers, "Temperament", pr.temperament);
                ProfileLine(pers, "Fear", pr.fear);
            }
            else ProfileLock(pers, "Bond 4");
            var sec = ProfileCard(row, "Secret");
            if (bond >= 5) ProfileText(sec, pr.secret, true);
            else ProfileLock(sec, "Bond 5");

            // the Weaver's journal, full width: one entry each at bond 1, 3 and 5
            var jr = ProfileCard(p, "From the Weaver's journal");
            int[] need = { 1, 3, 5 };
            bool any = false;
            for (int i = 0; i < pr.journal.Length && i < need.Length; i++)
            {
                if (bond < need[i]) { ProfileLock(jr, "Next entry at Bond " + need[i]); break; }
                ProfileText(jr, pr.journal[i], true); any = true;
            }
            if (!any && bond >= 1) ProfileLock(jr, "Nothing written yet");

            VoiceCard(p);
        }

        /// <summary>His tap lines, two to a row: tap one to hear it.</summary>
        void VoiceCard(RectTransform p)
        {
            if (c.tapLines == null || c.tapLines.Count == 0) return;
            var vc = ProfileCard(p, "Voice lines");
            RectTransform row = null;
            for (int i = 0; i < c.tapLines.Count; i++)
            {
                if (i % 2 == 0) { row = UI.Node("VoiceRow", vc); UI.HLayout(row, 10).childForceExpandHeight = true; }
                string l = c.tapLines[i];
                var b = UI.Button(row, "\u25B6  \u201C" + l + "\u201D", () => { Voice.Speak(c, l); AudioManager.I.Sfx("click"); }, BtnStyle.Dark, 21);
                UI.Size(b, 0, 100, 1);
                var bt = b.GetComponentInChildren<Text>();
                if (bt != null) { bt.alignment = TextAnchor.MiddleLeft; bt.fontStyle = FontStyle.Italic; bt.resizeTextForBestFit = true; bt.resizeTextMinSize = 14; bt.resizeTextMaxSize = bt.fontSize; }
            }
            if (c.tapLines.Count % 2 == 1) UI.Size(UI.Node("Spacer", row), 0, 100, 1);   // an odd last line keeps half the width
        }

        /// <summary>A row holding two profile cards of equal width and equal height.</summary>
        static RectTransform ProfilePair(RectTransform p)
        {
            var row = UI.Node("ProfilePair", p);
            var l = UI.HLayout(row, 12);
            l.childForceExpandHeight = true; l.childAlignment = TextAnchor.UpperLeft;
            return row;
        }

        /// <summary>A profile card: a panel with a gold heading; lines stack inside it and it grows to fit.</summary>
        static RectTransform ProfileCard(RectTransform p, string title)
        {
            var card = Card(p, false, "Profile_" + title);   // the medium carved frame in dark bronze (Kyle, 28 Dec)
            UI.VLayout(card, 8, 28);
            if (p.name == "ProfilePair") UI.Size(card, 0, -1, 1);   // half of a pair
            var t = UI.Text(card.transform, title, 28, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(t, -1, 40);
            return card.rectTransform;
        }

        /// <summary>Two "label value" facts side by side, each half the card (the second may be left empty).</summary>
        static void ProfileLines2(RectTransform card, string l1, string v1, string l2, string v2)
        {
            var row = UI.Node("Lines2", card);
            var hl = UI.HLayout(row, 16, 0, TextAnchor.UpperLeft);
            hl.childForceExpandWidth = true;
            for (int i = 0; i < 2; i++)
            {
                string lb = i == 0 ? l1 : l2, va = i == 0 ? v1 : v2;
                var half = UI.Node("Half", row);
                UI.Size(half, 0, -1, 1);
                if (lb == null) continue;
                UI.HLayout(half, 10, 0, TextAnchor.UpperLeft);
                var l = UI.Text(half, lb, 22, UI.Gold, TextAnchor.UpperLeft);
                UI.Size(l, 118, -1);
                var v = UI.Text(half, va, 22, UI.Ink, TextAnchor.UpperLeft);
                v.horizontalOverflow = HorizontalWrapMode.Wrap;
                UI.Size(v, 0, -1, 1);
            }
        }

        /// <summary>"Label   value" on one line (wraps if long).</summary>
        static void ProfileLine(RectTransform card, string label, string value)
        {
            var row = UI.Node("Line", card);
            UI.HLayout(row, 12, 0, TextAnchor.UpperLeft);
            var l = UI.Text(row, label, 23, UI.Gold, TextAnchor.UpperLeft);
            UI.Size(l, 136, -1);
            var v = UI.Text(row, value, 24, UI.Ink, TextAnchor.UpperLeft);
            v.horizontalOverflow = HorizontalWrapMode.Wrap;
            UI.Size(v, 0, -1, 1);
        }

        static void ProfileText(RectTransform card, string text, bool italic)
        {
            var t = UI.Text(card, text, 24, UI.Ink, TextAnchor.UpperLeft, false, italic ? FontStyle.Italic : FontStyle.Normal);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        static void ProfileLock(RectTransform card, string text)
        {
            var row = Widgets.Row(card, 44, 10);
            var lk = UI.Image(row, Color.white, Game.DB != null ? Game.DB.MenuIcon("lock") : null, "Lock"); lk.preserveAspect = true; UI.Size(lk, 36, 36);
            if (lk.sprite == null) lk.gameObject.SetActive(false);
            var t = UI.Text(row, text, 22, UI.Mute, TextAnchor.MiddleLeft, false, FontStyle.Italic);
            UI.Size(t, 0, 40, 1);
        }

        /// <summary>A line saying which stage opens a part of the hero page.</summary>
        static void LockedNote(RectTransform p, Feature f)
        {
            var row = Widgets.Row(p, 64, 12);
            var lk = UI.Image(row, Color.white, Game.DB.MenuIcon("lock"), "Lock"); lk.preserveAspect = true; UI.Size(lk, 44, 44);
            var t = UI.Text(row, Unlocks.LockText(f) + ".", 24, UI.Mute, TextAnchor.MiddleLeft, false, FontStyle.Italic);
            UI.Size(t, 900, 60);
        }

        float infoW = 1100;

        /// <summary>
        /// The Ascend tab (owner-approved mockup, 23 Dec, "Hero page header mockups" board D): on the left the stars and rank over
        /// a track of every rank in this star tier (gems where a milestone opens), the stat bonus, the totems, one Ascend button
        /// with Totem Hall beside it and one line on cost; on the right the three milestones as cards. Fits without scrolling.
        /// </summary>
        void AscendTab(RectTransform p, HeroSave h)
        {
            if (!Unlocks.Has(Feature.Ascend)) { LockedNote(p, Feature.Ascend); return; }
            var g = Game.DB.gacha;
            int asc = h != null ? h.awakening : 0, max = Ascension.Max(c), tier = Ascension.Tier(c);
            var cfg = Game.DB.battle;
            float W = Mathf.Max(900f, infoW - 12f), rightW = Mathf.Clamp(W * 0.42f, 400f, 560f), leftW = W - rightW - 24f;
            const float colH = AscendH;

            var cols = UI.Node("Columns", p);
            UI.HLayout(cols, 24, 0, TextAnchor.UpperLeft);
            UI.Size(cols, -1, colH);
            var left = UI.Node("Left", cols); UI.VLayout(left, 9); UI.Size(left, leftW, colH);
            var right = UI.Node("Right", cols); UI.VLayout(right, 12); UI.Size(right, rightW, colH);

            // stars and rank
            var head = Widgets.Row(left, 50, 16);
            AscensionUI.Stars(head, c, 44);
            var rt = UI.Text(head, "<b>+" + asc + "</b> / +" + max, 36, Ascension.StarColor(c, 0), TextAnchor.MiddleLeft, false);
            UI.Size(rt, 220, 50);

            // the track: one pip per rank in this tier, a gem where reaching that rank opens a milestone (or makes the next star).
            // Muse's carved art (Rail/asc_*) when it is in; plain shapes otherwise.
            var track = UI.Node("Track", left); UI.Size(track, leftW, 72);
            Sprite pipE = AscArt("asc_pip_empty"), pipF = AscArt("asc_pip_full"), gemE = AscArt("asc_gem_empty"), gemN = AscArt("asc_gem_next"), gemF = AscArt("asc_gem_full"),
                   starE = AscArt("asc_star_gem_empty"), starF = AscArt("asc_star_gem_full"), lineE = AscArt("asc_line_empty"), lineF = AscArt("asc_line_full");
            bool art = pipE != null && pipF != null && gemE != null && gemF != null;
            float pad = 24f, span = leftW - pad * 2f, cy = -24f, lineH = art && lineE != null ? 12f : 4f;
            var line = UI.Image(track, lineE != null ? Color.white : UI.Obsidian, lineE != null ? lineE : UI.White, "Line"); line.raycastTarget = false;
            line.rectTransform.pivot = new Vector2(0, 0.5f);
            UI.Place(line.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(pad, cy), new Vector2(span, lineH));
            if (asc > 0)
            {
                var fill = UI.Image(track, lineF != null ? Color.white : UI.Gold, lineF != null ? lineF : UI.White, "Filled"); fill.raycastTarget = false;
                fill.rectTransform.pivot = new Vector2(0, 0.5f);
                UI.Place(fill.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(pad, cy), new Vector2(span * Mathf.Clamp01((asc - 1f) / Mathf.Max(1f, max - 1f)), lineH));
            }
            int nextGem = -1;
            float gapX = max > 1 ? span / (max - 1f) : span;   // 20 ranks in one tier stand close: the pips shrink to fit, and every fifth is a big one
            RectTransform firstPip = null, nextPip = null;   // where the milestone scene's light starts and ends
            for (int r = 1; r <= max; r++)
            {
                bool done = r <= asc;
                bool starStep = tier < 5 && r == max;
                bool gem = starStep || Ascension.Milestones(c.rarity, tier, r) > Ascension.Milestones(c.rarity, tier, r - 1);
                if (gem && !done && nextGem < 0) nextGem = r;
                bool big = BattleConfig.BigNext(c.rarity, tier, r - 1);
                float x = pad + span * (max > 1 ? (r - 1f) / (max - 1f) : 0f);
                if (art)
                {
                    Sprite sp = starStep ? (done ? (starF ?? gemF) : (starE ?? gemE))
                              : gem ? (done ? (tier >= 5 && r == max && starF != null ? starF : gemF) : (r == nextGem && gemN != null ? gemN : gemE))
                              : (done ? pipF : pipE);
                    float sz = gem ? (done && tier >= 5 && r == max ? 58f : 46f) : Mathf.Min(big ? 38f : 30f, gapX * (big ? 1.25f : 0.85f));
                    var im = UI.Image(track, Color.white, sp, "Rank" + r); im.raycastTarget = false; im.preserveAspect = true;
                    UI.Place(im.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(x, cy), new Vector2(sz, sz));
                    if (gem && done) LivingGem.Attach(im, Ascension.Milestones(c.rarity, tier, r));
                    if (r == 1) firstPip = im.rectTransform;
                    if (r == asc + 1) nextPip = im.rectTransform;
                }
                else
                {
                    float sz = gem ? 34f : Mathf.Min(big ? 28f : 22f, gapX * (big ? 1.2f : 0.8f));
                    var rim = UI.Image(track, done ? UI.GoldBright : (gem ? UI.Sandstone : UI.SandstoneDark), gem ? UI.Diamond : UI.Circle, "Rank" + r);
                    rim.raycastTarget = false;
                    UI.Place(rim.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(x, cy), new Vector2(sz, sz));
                    var core = UI.Image(rim.transform, done ? UI.Gold : UI.Panel1, gem ? UI.Diamond : UI.Circle, "Core");
                    core.raycastTarget = false;
                    UI.Place(core.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(sz - 6, sz - 6));
                }
                string lab = starStep ? (tier + 1) + "★" : "+" + r;
                if (!gem && r != 1) continue;   // the gems and the first rank are named; the rest are counted by eye
                var lt = UI.Text(track, lab, 24, done ? UI.Ink : UI.Gold, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                lt.fontSize = 24; lt.raycastTarget = false;
                UI.Place(lt.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(x, -60), new Vector2(60, 26));
            }

            // what the next rank gives, stat by stat (Kyle, 28 Dec: "I like seeing the ascendancy increase stats")
            StatGains(left, h, asc < max, cfg.AscStep(c.rarity, tier, asc), cfg.AscensionBonus(c.rarity, tier, asc));

            // the totems
            var wallet = Widgets.Row(left, 46, 24);
            TotemCount(wallet, Game.DB.totemIcon, c.GetPortrait(0), Ascension.HeroTotemName(c), Ascension.Totems(c.id), (leftW - 24f) * 0.5f);
            TotemCount(wallet, tier >= 5 ? Game.DB.totem5Icon : tier == 4 ? Game.DB.totem4Icon : Game.DB.totem3Icon, null, Ascension.GeneralName(tier), Ascension.General(tier), (leftW - 24f) * 0.5f);
            if (h == null) { var n = UI.Text(left, "Recruit " + c.ShortName + " to ascend.", 24, UI.Mute); UI.Size(n, -1, 40); }
            else
            {
                int cost; string why;
                bool ok = Ascension.CanAscend(c, out cost, out why);
                bool starUp = tier < 5 && asc == max - 1;   // the last rank of a 3- or 4-star tier makes the next star
                var b = UI.Button(left, cost < 0 ? "Max rank reached" : starUp ? "Ascend to " + (tier + 1) + "★" : "Ascend to +" + (asc + 1), () =>
                {
                    var was = new Gain { stats = Game.Stats(c.id), power = Game.Power(c.id), open = Ascension.Milestones(c.rarity, tier, asc) };
                    Vector3 lightFrom = firstPip != null ? firstPip.position : track.position, lightTo = nextPip != null ? nextPip.position : track.position;
                    if (!Ascension.Ascend(c)) return;
                    // a milestone gets its own scene (Kyle, 28 Dec); the page draws again behind it and counts up as it leaves
                    int nowOpen = Ascension.Milestones(c.rarity, Ascension.Tier(c), Game.Owned(c.id).awakening);
                    if (nowOpen > was.open && MilestoneReveal.Play(c, nowOpen - 1, asc + 1, Ascension.LastStarUp, lightFrom, lightTo, () => { gain = was; Rebuild(); })) return;
                    gain = was;   // the page draws itself again and counts up from here
                    AudioManager.I.Sfx("reveal5");
                    if (Ascension.LastStarUp > 0) GameRoot.I.Toast(c.displayName + " is now a " + Ascension.LastStarUp + "-star! Ascension starts again at +0 with " + Ascension.GeneralName(Ascension.LastStarUp) + "s.");
                    // a plain rank says nothing more: the page counts it up, and the message lay over his face (Kyle, 28 Dec)
                    Rebuild();
                }, BtnStyle.Free, 36);   // jade: the kit's growth action
                UI.Size(b, leftW, 112);
                b.interactable = ok;
                // one line on cost (the 15 identical cost tiles are gone, owner 23 Dec)
                if (cost > 0)
                {
                    int have = Ascension.Totems(c.id) + Ascension.General(tier);
                    int lo = int.MaxValue, hi = 0;
                    for (int r = asc; r < max; r++) { int k = g.AscCost(c.rarity, tier, r); lo = Mathf.Min(lo, k); hi = Mathf.Max(hi, k); }
                    string each = lo == hi ? "" : "  ·  later ranks up to " + hi;
                    var note = UI.Text(left, "Costs " + cost + " totems. You have " + have + "." + each, 21, ok ? UI.Ink : UI.Mute, TextAnchor.MiddleCenter);
                    UI.Size(note, -1, 28); note.resizeTextForBestFit = true; note.resizeTextMinSize = 17; note.resizeTextMaxSize = note.fontSize; note.verticalOverflow = VerticalWrapMode.Truncate;
                }
                var sh = UI.Button(left, "Totem Hall", () => { ShopScreen.StartSection = ShopSection.TotemHall; GameRoot.I.Navigate(ScreenId.Shop); }, BtnStyle.Dark, 30);
                UI.Size(sh, leftW, 100);
            }
            if (tier < 5)
            {
                var up = UI.Text(left, "At +" + max + " he becomes a <color=#" + SummonScreen.ColorUtilityHex(UI.RarityColor(tier + 1)) + "><b>" + (tier + 1) + "-star</b></color> and starts again at +0.", 21, UI.Mute, TextAnchor.MiddleCenter);
                UI.Size(up, -1, 28); up.resizeTextForBestFit = true; up.resizeTextMinSize = 17; up.resizeTextMaxSize = up.fontSize; up.verticalOverflow = VerticalWrapMode.Truncate;
            }

            MilestoneCards(right, tier, asc, rightW);
            CountUp();
        }

        const float AscendH = 652f;

        /// <summary>His numbers just before an ascension, for the page to count up from (once).</summary>
        class Gain { public HeroStats stats; public int power, open; }
        Gain gain;
        readonly List<System.Action<float>> counting = new List<System.Action<float>>();   // what runs while the numbers count, 0 to 1

        /// <summary>Four small boxes: each stat now, and after the next rank (green where it grows). Right after an ascension they
        /// count up from what they were.</summary>
        void StatGains(RectTransform p, HeroSave h, bool more, float step, float bonus)
        {
            var now = Game.Stats(c.id); var then = now;
            if (h != null && more) { h.awakening++; then = Game.Stats(c.id); h.awakening--; }   // the last rank of a tier is worth the same as the next star at +0
            var top = Widgets.Row(p, 30, 12);
            UI.Size(UI.Text(top, more ? "Next rank" : "At the top", 27, UI.GoldBright, TextAnchor.MiddleLeft, false, FontStyle.Bold), 160, 30);
            UI.Size(UI.Node("Gap", top), 0, 10, 1);
            var rate = UI.Text(top, more ? "+" + step.ToString("0.##") + "% to HP, ATK and DEF" : "+" + (bonus * 100f).ToString("0.#") + "% to HP, ATK and DEF", 20, UI.Mute, TextAnchor.MiddleRight);
            UI.Size(rate, 340, 30);
            string[] names = { "HP", "ATK", "DEF", "SPD" };
            int[] a = { now.hp, now.atk, now.def, now.spd }, b = { then.hp, then.atk, then.def, then.spd };
            int[] w = gain != null ? new[] { gain.stats.hp, gain.stats.atk, gain.stats.def, gain.stats.spd } : a;
            RectTransform row = null;
            for (int i = 0; i < 4; i++)
            {
                if (i % 2 == 0) row = Widgets.Row(p, 54, 10);
                var box = UI.Image(row, UI.PanelColor, UI.Pill, "Gain_" + names[i]);
                Carve(box, false);
                UI.Size(box, 0, 54, 1);
                var icon = StatIcon(names[i]);
                if (icon != null) { var ic = UI.Image(box.transform, Color.white, icon, "Icon"); ic.preserveAspect = true; ic.raycastTarget = false; UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(34, 34)); }
                var t = UI.Text(box.transform, "", 27, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Fill(t.rectTransform, 52, 0, 16, 0);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 27; t.verticalOverflow = VerticalWrapMode.Truncate;
                int from = w[i], to = a[i], next = b[i];
                string after = !more ? "" : "  <color=#" + ColorUtility.ToHtmlStringRGB(UI.Mute) + ">›</color>  <color=#" + ColorUtility.ToHtmlStringRGB(next > to ? UI.JadeBright : UI.Mute) + ">" + next.ToString("N0") + "</color>";
                t.text = to.ToString("N0") + after;
                if (from == to) continue;
                string green = ColorUtility.ToHtmlStringRGB(UI.JadeBright);
                counting.Add(k =>
                {
                    if (t == null) return;
                    int v = Mathf.RoundToInt(Mathf.Lerp(from, to, UI.EaseOut(Mathf.Clamp01(k / 0.55f))));
                    // counting, then a moment with what was gained, then back to now and next
                    t.text = k >= 1f ? to.ToString("N0") + after : "<color=#" + green + ">" + v.ToString("N0") + "   +" + (to - from).ToString("N0") + "</color>";
                    t.transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Mathf.Clamp01(k / 0.3f) * Mathf.PI));
                });
            }
        }

        /// <summary>Runs the count after an ascension: the stats, Power in the header, and the card of a milestone just opened.</summary>
        void CountUp()
        {
            var g = gain; gain = null;
            if (g != null && powerText != null)
            {
                int from = g.power, to = Game.Power(c.id); var pt = powerText; string end = pt.text;
                if (from != to) counting.Add(k => { if (pt != null) pt.text = k >= 1f ? end : "Power " + Mathf.RoundToInt(Mathf.Lerp(from, to, UI.EaseOut(Mathf.Clamp01(k / 0.55f)))).ToString("N0"); });
            }
            if (counting.Count == 0) return;
            var run = counting.ToArray(); counting.Clear();
            if (Settings.BatterySaver) { foreach (var r in run) r(1f); return; }
            foreach (var r in run) r(0f);
            UI.Tween(2f, k => { foreach (var r in run) r(k); }, () => { foreach (var r in run) r(1f); });
        }

        static Sprite AscArt(string n) { return Resources.Load<Sprite>("Rail/" + n); }

        /// <summary>The three Ascension milestones as cards: open ones glow, the next one is outlined with how far off it is, the rest dim.</summary>
        void MilestoneCards(RectTransform p, int tier, int asc, float w)
        {
            var book = MilestoneBook.Of(c.id);
            if (book == null) return;
            int open = Ascension.Milestones(c.rarity, tier, asc);
            string[] kinds = { c.skill != null ? c.skill.name : "Skill", book.passive, c.ultimate != null ? c.ultimate.name : "Ultimate" };
            string mute = SummonScreen.ColorUtilityHex(UI.Mute), gold = SummonScreen.ColorUtilityHex(UI.Gold), green = SummonScreen.ColorUtilityHex(UI.Green);
            for (int i = 0; i < 3; i++)
            {
                bool on = i < open, next = i == open;
                var card = Card(p, on || next, "Milestone");
                if (on) card.color = UI.Panel2;
                const float cardH = (AscendH - 24f) / 3f;
                UI.Size(card, w, cardH);
                if (gain != null && on && i >= gain.open)
                {
                    // just opened: the card lights up as the numbers count
                    var lit = UI.Image(card.transform, new Color(UI.GoldBright.r, UI.GoldBright.g, UI.GoldBright.b, 0f), UI.Soft, "JustOpened"); lit.raycastTarget = false;
                    UI.Fill(lit.rectTransform, -30, -30, -30, -30);
                    var crt = card.rectTransform;
                    counting.Add(k => { if (lit == null) return; float f = k >= 1f ? 0f : Mathf.Sin(k * Mathf.PI); var lc = lit.color; lc.a = 0.55f * f; lit.color = lc; crt.localScale = Vector3.one * (1f + 0.03f * f); });
                }
                Sprite gArt = AscArt(on ? (i == 2 ? "asc_star_gem_full" : "asc_gem_full") : next ? "asc_gem_next" : "asc_gem_empty");
                var gem = UI.Image(card.transform, gArt != null ? Color.white : on ? UI.Gold : next ? UI.Sandstone : UI.SandstoneDark, gArt != null ? gArt : UI.Diamond, "Gem");
                gem.preserveAspect = true;
                gem.raycastTarget = false;
                UI.Place(gem.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(46, -44), new Vector2(gArt != null ? 46 : 34, gArt != null ? 46 : 34));
                var nm = UI.Text(card.transform, kinds[i], 29, on || next ? UI.Gold : UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                FitLine(nm, w - 78f - 26f, 18);
                UI.Place(nm.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(78, -24), new Vector2(w - 104, 40));
                var rk = UI.Text(card.transform, MilestoneBook.OpensAt(c.rarity, i), 22, UI.Mute, TextAnchor.MiddleRight);
                rk.fontSize = 22;
                UI.Place(rk.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-26, 20), new Vector2(150, 30));   // at the foot, across from its state
                var tx = UI.Text(card.transform, book.text[i], 26, on || next ? UI.Ink : UI.Mute, TextAnchor.UpperLeft);
                tx.resizeTextForBestFit = true; tx.resizeTextMinSize = 16; tx.resizeTextMaxSize = 24; tx.verticalOverflow = VerticalWrapMode.Truncate;
                UI.Place(tx.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -68), new Vector2(w - 52, cardH - 68f - 58f));
                string state;
                if (on) state = "<color=#" + green + ">✓ Unlocked</color>";
                else if (next)
                {
                    int need = -1;
                    for (int r = asc + 1; r <= Ascension.Max(c); r++) if (Ascension.Milestones(c.rarity, tier, r) > open) { need = r - asc; break; }
                    state = "<color=#" + gold + ">Next" + (need > 0 ? " · " + need + (need == 1 ? " rank away" : " ranks away") : "") + "</color>";
                }
                else state = "<color=#" + mute + ">Locked</color>";
                var stt = UI.Text(card.transform, state, 24, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                UI.Place(stt.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 20), new Vector2(w - 200, 30));
                FitLine(stt, w - 200f, 17);
            }
        }

        static void TotemCount(Transform row, Sprite icon, Sprite fallback, string name, int n, float w)
        {
            var box = UI.Node("Count", row); UI.Size(box, w, 46);
            UI.HLayout(box, 10);
            var ic = UI.Image(box, Color.white, icon != null ? icon : fallback, "Icon"); ic.preserveAspect = true; UI.Size(ic, 42, 42);
            var t = UI.Text(box, name + "  <b>×" + n + "</b>", 22, UI.Ink); UI.Size(t, w - 52, 46);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = 22;
        }


        // ---------- equipment dropdowns (Stats tab) ----------

        class MenuOption { public Sprite icon; public Color tint = Color.white; public string text; public bool current; public System.Action pick; public WeaponData weapon; }

        void EquipRow(RectTransform p, HeroSave h)
        {
            var head = Widgets.Row(p, 36, 12);
            UI.Size(UI.Text(head, "Equipment", 30, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold), 300, 36);
            UI.Size(UI.Node("Gap", head), 0, 10, 1);
            UI.Size(UI.Text(head, c.Class == Role.Specialist ? "Any class's weapon fits" : "Any " + ClassInfo.Name(c.Class) + " weapon fits", 20, UI.Mute, TextAnchor.MiddleRight), 460, 36);
            var row = Widgets.Row(p, 150, 16);
            var w = Weapons.Item(h.weapon);
            var wd = Weapons.Data(w);
            TutorialCoach.Mark("equip_weapon", DropButton(row, "Weapon", wd != null ? wd.icon : null, Color.white, wd != null ? wd.displayName : null, wd != null ? wd.rarity : 0, wd != null ? "+" + w.asc : "", wd != null ? wd.BoostText(w.asc) : "", a => WeaponMenu(a, h)));
            var r = Relics.Item(h.relic);
            DropButton(row, "Relic", r != null ? Relics.Icon(r) : null, r != null ? Relics.Tint(r) : Color.white, r != null ? r.name : null, r != null ? r.rarity : 0, r != null ? "+" + r.level : "", r != null ? RelicMain(r) : "", a => RelicMenu(a, h));
        }

        static string RelicMain(RelicItem r) { var eff = Relics.Effective(r); return eff.Count > 0 ? ModInfo.Text(eff[0].kind, eff[0].value) : ""; }

        /// <summary>What he carries, large enough for a phone (Kyle, 29 Dec): its picture, name, stars and first stat. The list a tap opens has the rest.</summary>
        static Button DropButton(Transform row, string label, Sprite icon, Color tint, string name, int rarity, string plus, string stat, System.Action<RectTransform> open)
        {
            Button b = null;
            b = UI.Button(row, null, () => open(b.GetComponent<RectTransform>()), BtnStyle.Dark);
            UI.Size(b, 0, 150, 1);
            if (UI.QuietRims)
            {
                // owner, 23 Dec: a recessed stone slot set into the panel (darker at the top, as if sunk)
                var slot = b.GetComponent<Image>();
                var gr = b.GetComponent<UIGradient>(); if (gr != null) { gr.top = new Color(0.05f, 0.04f, 0.035f, 1f); gr.bottom = UI.Panel2; }
                Carve(slot, false);
            }
            float x = 28f;
            if (icon != null)
            {
                var ic = UI.Image(b.transform, tint, icon, "Icon"); ic.preserveAspect = true; ic.raycastTarget = false;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(104, 104));
                x = 142f;
            }
            bool has = !string.IsNullOrEmpty(name);
            var t = UI.Text(b.transform, has ? name : label, 30, has ? UI.Ink : UI.Gold, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, has ? -18 : -34), new Vector2(100, 40));
            Stretch(t.rectTransform, x, 62f);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 20; t.resizeTextMaxSize = 30; t.verticalOverflow = VerticalWrapMode.Truncate;
            if (has)
            {
                var stars = UI.Stars(b.transform, rarity, 24, UI.RarityColor(rarity));
                UI.Place(stars, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, -2), new Vector2(rarity * 25, 24));
                var pt = UI.Text(b.transform, plus, 26, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                UI.Place(pt.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + rarity * 25 + 12, -2), new Vector2(80, 34));
            }
            var st = UI.Text(b.transform, has ? stat : "None. Tap to choose one.", 25, UI.Mute, TextAnchor.MiddleLeft);
            UI.Place(st.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, has ? -98 : -78), new Vector2(100, 36));
            Stretch(st.rectTransform, x, 62f);
            st.resizeTextForBestFit = true; st.resizeTextMinSize = 18; st.resizeTextMaxSize = 25; st.verticalOverflow = VerticalWrapMode.Truncate;
            var arrow = UI.Text(b.transform, "▼", 26, UI.Gold, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Place(arrow.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-22, 0), new Vector2(36, 40));
            return b;
        }

        /// <summary>A line placed from the top left, as wide as its box less the two sides.</summary>
        static void Stretch(RectTransform rt, float left, float right)
        {
            rt.anchorMax = new Vector2(1, rt.anchorMax.y); rt.offsetMin = new Vector2(left, rt.offsetMin.y); rt.offsetMax = new Vector2(-right, rt.offsetMax.y);
        }

        void WeaponMenu(RectTransform anchor, HeroSave h)
        {
            HeroStats s0; int p0;
            HeroExtras.Preview(c, null, null, out s0, out p0);
            var list = new List<MenuOption>();
            list.Add(new MenuOption { text = "<color=#cbb99e>None</color>" + DeltaLine(s0, p0, "", null), current = string.IsNullOrEmpty(h.weapon), pick = () => { h.weapon = ""; Game.Commit(); } });
            var usable = new List<WeaponItem>();
            foreach (var item in SortedWeapons()) { var d0 = Weapons.Data(item); if (d0 != null && d0.CanEquip(c)) usable.Add(item); }
            // best fit first (own signature, then class weapons), then rarity and ascension as before
            usable.Sort((a, b) =>
            {
                var da = Weapons.Data(a); var db = Weapons.Data(b);
                int f = HeroExtras.WeaponFit(db, c).CompareTo(HeroExtras.WeaponFit(da, c));
                if (f != 0) return f;
                return da.rarity != db.rarity ? db.rarity.CompareTo(da.rarity) : b.asc.CompareTo(a.asc);
            });
            foreach (var item in usable)
            {
                var d = Weapons.Data(item);
                var x = item;
                var wearer = Weapons.EquippedBy(item.uid);
                var wc = wearer != null && wearer != h ? Game.DB.Character(wearer.id) : null;
                string badge = HeroExtras.WeaponBadge(d, c);
                list.Add(new MenuOption
                {
                    icon = d.icon, current = item.uid == h.weapon, weapon = d,
                    text = WeaponLine(d, item.asc, false) + (badge != "" ? "  <size=18>" + badge + "</size>" : "") + (wc != null ? "  <size=18><color=#ff9a8a>on " + wc.ShortName + "</color></size>" : "") + (item.uid == h.weapon ? "" : DeltaLine(s0, p0, item.uid, null)),
                    pick = () => { if (Weapons.Equip(c, x) && wc != null) GameRoot.I.Toast("Taken from " + wc.ShortName); },
                });
            }
            ShowMenu(anchor, list, list.Count == 1 ? "No " + ClassInfo.Name(c.Class) + " weapons yet. Forge them on the Fangforge banner in Summon." : null);
        }

        void RelicMenu(RectTransform anchor, HeroSave h)
        {
            HeroStats s0; int p0;
            HeroExtras.Preview(c, null, null, out s0, out p0);
            var list = new List<MenuOption>();
            list.Add(new MenuOption { text = "<color=#cbb99e>None</color>" + DeltaLine(s0, p0, null, ""), current = string.IsNullOrEmpty(h.relic), pick = () => { h.relic = ""; Game.Commit(); } });
            var relics = new List<RelicItem>(Game.Save.relics);
            // best fit for this class first, then rarity
            relics.Sort((a, b) => { int f = HeroExtras.RelicFit(b, c).CompareTo(HeroExtras.RelicFit(a, c)); return f != 0 ? f : b.rarity.CompareTo(a.rarity); });
            foreach (var item in relics)
            {
                var x = item;
                var wearer = Relics.EquippedBy(item.uid);
                var wc = wearer != null && wearer != h ? Game.DB.Character(wearer.id) : null;
                string badge = HeroExtras.RelicBadge(item, c);
                list.Add(new MenuOption
                {
                    icon = Relics.Icon(item), tint = Relics.Tint(item), current = item.uid == h.relic,
                    text = RelicLine(item) + (badge != "" ? "  <size=18>" + badge + "</size>" : "") + (wc != null ? "  <size=18><color=#ff9a8a>on " + wc.ShortName + "</color></size>" : "") + (item.uid == h.relic ? "" : DeltaLine(s0, p0, null, item.uid)),
                    pick = () => { if (Relics.Equip(c, x) && wc != null) GameRoot.I.Toast("Taken from " + wc.ShortName); },
                });
            }
            ShowMenu(anchor, list, list.Count == 1 ? "No relics yet. Run the daily dungeon in Events to earn them." : null);
        }

        /// <summary>The stat-change line for a dropdown option: what equipping it would do to this hero.</summary>
        string DeltaLine(HeroStats s0, int p0, string weaponUid, string relicUid)
        {
            HeroStats s1; int p1;
            HeroExtras.Preview(c, weaponUid, relicUid, out s1, out p1);
            string d = HeroExtras.Delta(s0, p0, s1, p1);
            return "\n<size=18>" + (d != "" ? d : "<color=#cbb99e>no stat change</color>") + "</size>";
        }

        /// <summary>A dropdown under (or above) the anchor button. Picking an option runs it and refreshes the page.</summary>
        void ShowMenu(RectTransform anchor, List<MenuOption> options, string emptyNote)
        {
            var root = GameRoot.I.Popup();
            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners); // 0 bottom-left, 2 top-right
            Vector2 bl, tr;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(null, corners[0]), null, out bl);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(null, corners[2]), null, out tr);
            float width = Mathf.Max(tr.x - bl.x, 760f);
            int rows = options.Count + (emptyNote != null ? 1 : 0);
            float height = Mathf.Min(rows * 112f + 16f, 560f);
            var half = root.rect.size * 0.5f;
            var panel = UI.Panel(root, new Color32(33, 27, 23, 252));
            var prt = panel.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(width, height);
            float x = Mathf.Min(bl.x, half.x - 12f - width);
            bool below = bl.y - 6f - height >= -half.y + 12f;
            prt.pivot = below ? new Vector2(0, 1) : new Vector2(0, 0);
            prt.anchoredPosition = below ? new Vector2(x, bl.y - 6f) : new Vector2(x, Mathf.Min(tr.y + 6f, half.y - 12f - height));
            UI.Outline(panel, UI.Gold, 2);
            var content = UI.Scroll(prt, 6, 8);
            if (emptyNote != null) { var n = UI.Text(content, emptyNote, 22, UI.Mute, TextAnchor.MiddleLeft); UI.Size(n, -1, 84); }
            foreach (var o in options)
            {
                var opt = o;
                var b = UI.Button(content, null, () =>
                {
                    GameRoot.I.CloseModal();
                    if (!opt.current) { opt.pick(); AudioManager.I.Sfx("buff"); }
                    Rebuild();
                }, opt.current ? BtnStyle.ChipOn : BtnStyle.Dark);
                UI.Size(b, -1, 106);
                if (opt.icon != null)
                {
                    var ic = UI.Image(b.transform, opt.tint, opt.icon, "Icon"); ic.preserveAspect = true;
                    UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(64, 64));
                }
                float right = opt.weapon != null ? WielderMark(b.transform, opt.weapon, 100f, 6f) : 0f;
                var t = UI.Text(b.transform, opt.text + (opt.current ? "   <size=18><b>EQUIPPED</b></size>" : ""), 22, opt.current ? UI.DarkText : UI.Ink, TextAnchor.MiddleLeft);
                UI.Fill(t.rectTransform, opt.icon != null ? 88 : 20, 4, 14 + right, 4);
                if (opt.weapon != null) { t.resizeTextForBestFit = true; t.resizeTextMinSize = 14; t.resizeTextMaxSize = t.fontSize; }
            }
        }

        static List<WeaponItem> SortedWeapons()
        {
            var l = new List<WeaponItem>(Game.Save.weapons);
            l.Sort((a, b) =>
            {
                var da = Weapons.Data(a); var db = Weapons.Data(b);
                int ra = da != null ? da.rarity : 0, rb = db != null ? db.rarity : 0;
                return ra != rb ? rb.CompareTo(ra) : b.asc.CompareTo(a.asc);
            });
            return l;
        }

        /// <summary>
        /// Who can wield a weapon, as a picture at the right edge of its row: a signature shows its hero's portrait,
        /// his whole head in a gold ring (with the hero's name under it when nameLabel); any other weapon shows its class icon,
        /// plain, at about the same size. Returns how much room it takes from the right edge, for the row's text.
        /// </summary>
        public static float WielderMark(Transform parent, WeaponData d, float height, float rightInset = 4f, bool nameLabel = true)
        {
            if (d == null) return 0f;
            if (d.IsSignature && d.signatureOwner != null && d.signatureOwner.portrait != null)   // no portrait yet: the class icon instead of a blank square
            {
                float fs = nameLabel ? height - 26f : height - 6f;
                var face = Widgets.RoundFace(parent, d.signatureOwner, fs);
                UI.Place(face, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-rightInset - height * 0.5f, nameLabel ? 11f : 0f), new Vector2(fs, fs));
                face.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                if (nameLabel)
                {
                    var who = UI.Text(parent, d.signatureOwner.ShortName, height >= 140 ? 17 : 15, new Color32(255, 155, 224, 255), TextAnchor.LowerCenter, false, FontStyle.Bold);
                    who.raycastTarget = false;
                    UI.Shadow(who, 2);
                    UI.Place(who.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-rightInset, height >= 140 ? 8 : 4), new Vector2(height, 22));
                    who.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                }
                return height + rightInset + 2f;
            }
            float s = height * 0.9f;   // as big as the portraits, with a little room so it doesn't touch the row's edges
            var ci = UI.PersonalityIcon(parent, ClassInfo.Archetype(d.forClass), s);
            ci.raycastTarget = false;
            var le = ci.GetComponent<LayoutElement>(); if (le != null) le.ignoreLayout = true; else ci.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            float pad = height * 0.05f;
            UI.Place(ci.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-(rightInset + pad), 0), new Vector2(s, s));
            return s + rightInset + pad * 2f;
        }

        /// <summary>A weapon's name and stats. wielderTag false leaves out "Signature" / "Duelist weapon" (the inventory shows a picture instead).</summary>
        public static string WeaponLine(WeaponData d, int asc, bool wielderTag = true)
        {
            var parts = new List<string>();
            foreach (var m in d.mods) parts.Add(ModInfo.Text(m.kind, m.value * d.Scale(asc)));
            return "<color=#" + SummonScreen.ColorUtilityHex(UI.RarityColor(d.rarity)) + ">" + d.rarity + "★</color> <b>" + d.displayName + "</b> <color=#ffc54a>+" + asc + "</color>" + (!wielderTag ? "" : d.IsSignature ? " <size=18><color=#ff9be0>Signature</color></size>" : " <size=18><color=#9fd8ff>" + d.WielderText + "</color></size>") +
                "\n<size=20><color=#e3b341>" + d.BoostText(asc) + "</color>  " + string.Join(" · ", parts.ToArray()) + "</size>";
        }

        public static string RelicLine(RelicItem r)
        {
            var parts = new List<string>();
            var eff = Relics.Effective(r);
            for (int i = 0; i < eff.Count; i++) parts.Add(i == 0 ? "<b>" + ModInfo.Text(eff[i].kind, eff[i].value) + "</b>" : ModInfo.Text(eff[i].kind, eff[i].value));
            return "<color=#" + SummonScreen.ColorUtilityHex(UI.RarityColor(r.rarity)) + ">" + r.rarity + "★</color> <b>" + r.name + "</b> <color=#ffc54a>+" + r.level + "</color> <size=18><color=#9fd8ff>" + Relics.TypeName(Relics.Type(r)) + "</color></size>\n<size=20>" + string.Join(" · ", parts.ToArray()) + "</size>";
        }

        const float CostumeW = 300f, CostumeH = 598f;   // three across and whole on a 16:9 screen
        void CostumeTab(RectTransform p, HeroSave h)
        {
            var note = UI.Text(p, TestMode.On ? "Test mode: every costume is open to try. Costumes change his look only."
                : "New costumes come from events. Costumes change his look only.", 22, UI.Mute);
            UI.Size(note, -1, 40);
            var grid = Widgets.GridOf(p, new Vector2(CostumeW, CostumeH), c.CostumeCount, infoW - 40f);
            int wearing = Game.Wearing(c, h);
            for (int i = 0; i < c.CostumeCount; i++)
            {
                int k = i;
                bool open = h != null && Game.CostumeOpen(c, i), on = h != null && wearing == i;
                var card = Card(grid, on, "Costume");
                // the full-body art on his element glow; dimmed with a lock until it's his
                var glow = UI.Image(card.transform, ElementInfo.Color(c.element) * new Color(1, 1, 1, open ? 0.35f : 0.12f), UI.Soft, "Glow");
                glow.raycastTarget = false;
                UI.Place(glow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -200), new Vector2(280, 350));
                var body = c.Body(i);
                var art = UI.Image(card.transform, open ? c.GetTint(i) : new Color(0.26f, 0.25f, 0.3f, 1f), body ?? c.GetPortrait(i), "Art");
                art.preserveAspect = true;
                art.raycastTarget = false;
                UI.Place(art.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(256, 360));
                if (!open && UI.LockIcon != null)
                {
                    var lk = UI.Image(card.transform, Color.white, UI.LockIcon, "Lock");
                    lk.raycastTarget = false;
                    UI.Place(lk.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -200), new Vector2(72, 72));
                }
                string status = !open ? "<color=#9a8f86>Locked · future event</color>" : on ? "<color=#e3b341>Wearing</color>" : "Tap to wear";
                var t = UI.Text(card.transform, "<b>" + c.CostumeName(i) + "</b>\n<size=22>" + status + "</size>", 25, open ? UI.Ink : UI.Mute, TextAnchor.MiddleCenter, true);
                t.fontSize = 25; t.resizeTextForBestFit = true; t.resizeTextMinSize = 17; t.resizeTextMaxSize = 25; t.verticalOverflow = VerticalWrapMode.Truncate;
                UI.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 134), new Vector2(256, 78));
                var ck = c.Costume(i);
                if (ck != null && ck.hasSheet)
                {
                    // the reference sheet opens with the costume: locked costumes show the button locked
                    var vs = UI.Button(card.transform, open ? "View sheet" : "Sheet locked", () =>
                    {
                        if (open) ArtViewer.ShowSheet(c, k);
                        else GameRoot.I.Toast("The sheet opens with the costume");
                    }, BtnStyle.Dark, 26);
                    UI.Place(vs.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(244, 108));
                    if (!open)
                    {
                        var vt = vs.GetComponentsInChildren<Text>(true)[0];
                        vt.color = UI.Mute;
                        if (UI.LockIcon != null)
                        {
                            // the lock on the left, the words moved right of it
                            vt.rectTransform.offsetMin = new Vector2(vt.rectTransform.offsetMin.x + 34, vt.rectTransform.offsetMin.y);
                            var sl = UI.Image(vs.transform, UI.Mute, UI.LockIcon, "Lock");
                            sl.raycastTarget = false;
                            UI.Place(sl.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(26, 0), new Vector2(22, 22));
                        }
                    }
                }
                if (open) UI.Click(card, () => { if (wearing == k) return; h.costume = k; Game.Commit(); AudioManager.I.Sfx("heart"); Rebuild(); });
                else UI.Click(card, () => GameRoot.I.Toast(h == null ? "Recruit " + c.ShortName + " first" : c.CostumeName(k) + " unlocks in a future event"));
            }
        }
    }

    public partial class TeamScreen : GameScreen
    {
        [AutoStaticsCleanup] public static int Tab;

        readonly List<RectTransform> slotRts = new List<RectTransform>();
        readonly List<Image> slotGlow = new List<Image>();

        public override void Build()
        {
            if (Tab == 1 && !Unlocks.Has(Feature.Presets)) Tab = 0;
            if (Tab == 1)
            {
                var pc = UI.Scroll(root, 16, 36);
                Widgets.HeroTabs(pc, 1);
                PresetsTab(pc);
                return;
            }
            BuildTeam();
        }

        /// <summary>
        /// Build Team (owner, 23 Dec overhaul; laid out for a phone 27 Dec): a pinned header (tabs with Filter and Sort, then the
        /// five slots with the power and thumb-sized buttons beside them) over a grid of mini cards. Hold a mini card to lift it, then drop it on a slot (swaps with whoever is there);
        /// drag a slot's hero onto another slot to move him, or off the bar to take him out. Taps still add and remove.
        /// </summary>
        void BuildTeam()
        {
            slotRts.Clear(); slotGlow.Clear();
            var header = UI.Node("Pinned", root);
            header.anchorMin = new Vector2(0, 1); header.anchorMax = new Vector2(1, 1); header.pivot = new Vector2(0.5f, 1);
            header.offsetMin = header.offsetMax = Vector2.zero;
            var hl = UI.VLayout(header, 10, 30); hl.padding.top = 16; hl.padding.bottom = 6;
            UI.FitHeight(header);
            var line = Widgets.HeroTabs(header, 1);
            bool twoLines = GameRoot.Room(60) < 1860f;   // as on the Heroes list
            if (!twoLines) UI.Size(UI.Node("Gap", line), 20, 10); else line = Widgets.Row(header, 100, 12);
            HeroFilter.Bar(line, Rebuild, false, 100);
            // 16:9 (Kyle, 28 Dec): the space beside Filter and Sort says what the formation and the elements do
            RectTransform brings = null;
            if (twoLines)
            {
                var bb = UI.Image(line, UI.PanelColor, UI.RoundedSmall, "Brings"); UI.Trim(bb, UI.SandstoneDark);
                UI.Size(bb, 0, 100, 1);
                brings = bb.rectTransform;
                UI.HLayout(brings, 14, 0, TextAnchor.MiddleLeft).padding = new RectOffset(28, 24, 0, 0);
            }

            // ---- the formation bar: the slots on the left, the numbers and the buttons beside them
            var bar = UI.Panel(header);
            const float slotW = 184f, slotH = 220f, edge = 28f;   // everything sits inside the carved border (owner, 23 Dec)
            const float slotsW = 5 * slotW + 3 * 12f + 48f;
            UI.Size(bar, -1, slotH + 84f);
            var bcfg = Game.DB.battle;
            float sideX = edge + slotsW + 30f, sideW = GameRoot.Room(60) - sideX - edge;
            bool roomy = sideW >= 980f;   // a long phone: room to say what the formation does and which classes are in
            float bw = roomy ? 216f : (sideW - 24f) / 3f, fbw = roomy ? bw : (sideW - 24f - 100f) / 2f;   // the ? is small, so the formations' names fit on one line
            var side = UI.Node("Side", bar.transform);
            UI.Place(side, new Vector2(0, 1), new Vector2(0, 1), new Vector2(sideX, -26), new Vector2(sideW, slotH + 32f));
            UI.VLayout(side, 6, 0, TextAnchor.UpperLeft);
            var facts = Widgets.Row(side, 44, 14);
            var top = Widgets.Row(side, 98, 12);
            var acts = Widgets.Row(side, 98, 12);

            var pw = UI.Text(facts, "Power " + Game.TeamPower().ToString("N0"), 32, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(pw, 270, 44);
            string wall = "Front row takes " + Mathf.RoundToInt(bcfg.shieldWallFrontReduction * 100) + "% less damage";
            string arrowLine = "Back row +" + Mathf.RoundToInt(bcfg.arrowLineBackAtk * 100) + "% ATK, +" + Mathf.RoundToInt(bcfg.arrowLineBackHealing * 100) + "% healing";
            bool walled = Game.Formation == Formation.ShieldWall;
            var fw = Act(top, "Shield Wall", () => { Game.Formation = Formation.ShieldWall; if (!roomy && !twoLines) GameRoot.I.Toast(wall); Rebuild(); }, walled ? BtnStyle.Gold : BtnStyle.Dark, fbw);
            Act(top, "Arrow Line", () => { Game.Formation = Formation.ArrowLine; if (!roomy && !twoLines) GameRoot.I.Toast(arrowLine); Rebuild(); }, walled ? BtnStyle.Dark : BtnStyle.Gold, fbw);
            var help = Act(top, "?", () => TutorialCoach.ShowCodex("Teams"), BtnStyle.Dark, 100f);
            TutorialCoach.Mark("team_help", help);
            if (roomy)
            {
                var fd = UI.Text(top, walled ? wall : arrowLine, 24, UI.Mute, TextAnchor.MiddleLeft);
                UI.Size(fd, sideW - bw * 2f - 100f - 40f, 90);
                var curForm = Game.Formation;
                HeroInfoPopups.TapArea(fd, () => HeroInfoPopups.ShowFormation(curForm));
                TutorialCoach.Mark("team_formation", fd);
            }
            else if (!twoLines) TutorialCoach.Mark("team_formation", fw);
            var autoB = Act(acts, "Auto", () => { Game.AutoTeam(); AudioManager.I.Sfx("buff"); GameRoot.I.Toast("Strongest team set · Power " + Game.TeamPower().ToString("N0")); Rebuild(); }, BtnStyle.Banner, bw);
            TutorialCoach.Mark("team_auto", autoB);
            Act(acts, "Clear", () =>
            {
                if (!Game.Save.team.Exists(id => !string.IsNullOrEmpty(id))) return;
                GameRoot.I.Confirm("Clear the team?", "This takes all your heroes out of the team. You keep the heroes, and Auto or a preset fills it again.", "Clear team",
                    () => { for (int i = 0; i < Game.Save.team.Count; i++) Game.Save.team[i] = ""; Game.Commit(); Rebuild(); });
            }, BtnStyle.Dark, bw);
            Act(acts, "Presets", () => { if (!Unlocks.Gate(Feature.Presets)) return; Tab = 1; Rebuild(); }, BtnStyle.Dark, bw);

            // the slots: back row on the left, front row on the right (nearest the enemy, as in battle)
            int frontN = BattleConfig.FrontCount(Game.Formation);
            var slots = UI.Node("Slots", bar.transform);
            UI.Place(slots, new Vector2(0, 0), new Vector2(0, 0), new Vector2(edge, 26), new Vector2(slotsW, slotH + 32));
            var order = new List<int>();
            for (int i = frontN; i < 5; i++) order.Add(i);
            for (int i = 0; i < frontN; i++) order.Add(i);
            for (int i = 0; i < 5; i++) { slotRts.Add(null); slotGlow.Add(null); }
            float x = 0;
            int n = 0;
            foreach (int i in order)
            {
                bool front = i < frontN;
                if (n == 5 - frontN) x += 36;   // a gap between the rows
                if (n == 0 || n == 5 - frontN)
                {
                    var lab = UI.Text(slots, front ? "<b>Front row</b>  <size=24><color=#cbb99e>hit more · melee reach</color></size>" : "<b>Back row</b>  <size=24><color=#cbb99e>hit less</color></size>", 24, front ? UI.Gold : UI.Parchment, TextAnchor.LowerLeft);
                    UI.Place(lab.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, 0), new Vector2(420, 30));
                    if (front) TutorialCoach.Mark("team_front", lab);
                }
                var cell = UI.Image(slots, new Color(0, 0, 0, 0.35f), UI.White, "Slot" + i);
                var crt = cell.rectTransform;
                UI.Place(crt, new Vector2(0, 0), new Vector2(0, 0), new Vector2(x, 0), new Vector2(slotW, slotH));
                cell.raycastTarget = true;
                var glowArt = Resources.Load<Sprite>("Rail/minicard_glow");   // Muse's soft glow, else a flat wash
                var glow = UI.Image(crt, new Color(1f, 0.82f, 0.3f, 0f), glowArt != null ? glowArt : UI.White, "DropGlow");
                glow.raycastTarget = false; UI.Fill(glow.rectTransform, glowArt != null ? -14 : -4, glowArt != null ? -14 : -4, glowArt != null ? -14 : -4, glowArt != null ? -14 : -4);
                glow.transform.SetAsFirstSibling();
                slotRts[i] = crt; slotGlow[i] = glow;
                var id = Game.Save.team[i];
                var c = string.IsNullOrEmpty(id) ? null : Game.DB.Character(id);
                if (c == null)
                {
                    var t = UI.Text(crt, "Empty", 28, UI.Mute, TextAnchor.MiddleCenter, true); UI.Fill(t.rectTransform);
                }
                else
                {
                    var mc = MiniCards.Make(crt, c, slotW, slotH);
                    UI.Fill(mc.rectTransform);
                    int idx = i; var ch = c;
                    UI.Click(mc, () => { Game.Save.team[idx] = ""; Game.Commit(); Rebuild(); });   // tap: out of the team
                    Drag(mc, c.id, idx);
                    if (HeroExtras.IsLocked(c.id))
                    {
                        var lk = UI.Text(crt, "LOCKED", 18, UI.Gold, TextAnchor.UpperCenter, false, FontStyle.Bold);
                        UI.Fill(lk.rectTransform, 0, 2, 0, 0); UI.Shadow(lk, 2);
                    }
                }
                x += slotW + 12; n++;
            }
            // what the team brings: elements (with their bonus) and classes
            Text bringsText = null;
            if (brings != null)
            {
                bringsText = UI.Text(brings, "", 25, UI.Ink, TextAnchor.MiddleLeft); UI.Size(bringsText, 0, 80, 1);
                bringsText.resizeTextForBestFit = true; bringsText.resizeTextMinSize = 18; bringsText.resizeTextMaxSize = 27; bringsText.verticalOverflow = VerticalWrapMode.Truncate;
                var form = Game.Formation;
                HeroInfoPopups.TapArea(bringsText, () => HeroInfoPopups.ShowFormation(form));
                TutorialCoach.Mark("team_formation", bringsText);
            }
            var res = Game.Resonance(Game.Team());
            var er = UI.Node("Elements", brings != null ? (Transform)brings : facts); UI.Size(er, -1, brings != null ? 84 : 44); UI.HLayout(er, 8, 0, TextAnchor.MiddleLeft);
            TutorialCoach.Mark("team_elements", er);
            foreach (var kv in res)
            {
                var eic = UI.ElementIcon(er, kv.Key, 42);
                var ek = kv.Key; int en = kv.Value;
                HeroInfoPopups.TapArea(eic, () => HeroInfoPopups.ShowTeamElement(ek, en));
                var t = UI.Text(er, "×" + kv.Value + (kv.Value >= 3 ? " +" + Mathf.RoundToInt(bcfg.resonance3 * 100) + "%" : kv.Value == 2 ? " +" + Mathf.RoundToInt(bcfg.resonance2 * 100) + "%" : ""), 22, UI.Ink);
                UI.Size(t, kv.Value >= 2 ? 100 : 36, 40);
            }
            var classes = new Dictionary<string, int>();
            foreach (var tm in Game.Team()) if (tm != null) { string cn = ClassInfo.Name(tm.Class); int cnt; classes.TryGetValue(cn, out cnt); classes[cn] = cnt + 1; }
            var parts = new List<string>();
            foreach (var kv in classes) parts.Add(kv.Value + " " + kv.Key + (kv.Value > 1 ? "s" : ""));
            string made = parts.Count > 0 ? string.Join(" · ", parts.ToArray()) : "Hold a hero below and drop him on a slot.";
            if (bringsText != null)
                bringsText.text = "<b><color=#" + ColorUtility.ToHtmlStringRGB(UI.GoldBright) + ">" + (walled ? "Shield Wall" : "Arrow Line") + "</color></b>  " + (walled ? wall : arrowLine) + "\n<color=#" + ColorUtility.ToHtmlStringRGB(UI.Mute) + ">" + made + "</color>";
            else if (roomy || parts.Count == 0)
            {
                // under the buttons' end on a long phone, where there is room beside Presets; on a short screen only the hint shows
                var cl = UI.Text(roomy ? (Transform)acts : facts, made, 24, UI.Ink, TextAnchor.MiddleLeft);
                UI.Size(cl, roomy ? sideW - bw * 3f - 40f : sideW - 284f, roomy ? 90 : 44);
            }

            // the lit buttons' words in near black: the kit's brown was faint on gold at this size (Kyle, 28 Dec)
            foreach (var word in header.GetComponentsInChildren<Text>(true)) if (word.color == UI.DarkText) word.color = new Color32(22, 13, 2, 255);

            // ---- the roster: mini cards
            var content = UI.Scroll(root, 10, 30);
            content.GetComponent<VerticalLayoutGroup>().padding.top = 8;
            var view = content.GetComponentInParent<ScrollRect>().GetComponent<RectTransform>();
            view.gameObject.AddComponent<PinBelow>().header = header;
            var owned = new List<CharacterData>();
            if (HeroFilter.ShowShift)
            {
                // Show shift: every owned form gets its own card (only after Act 1, like the Heroes list)
                foreach (var hs in Game.Save.heroes) { var oc = Game.DB.Character(hs.id); if (oc != null && HeroFilter.Match(oc, false)) owned.Add(oc); }
            }
            else foreach (var oc in Game.OwnedCharacters()) if (HeroFilter.Match(oc, false)) owned.Add(oc);
            owned.Sort(HeroFilter.Compare);
            const float mw = 150f, mh = 180f;
            // as wide as the space really is (the left rail and the sun bar take their share), so no column runs off the edge
            float avail = root.rect.width > 100f ? root.rect.width - 60f - 40f : GameRoot.Room(100);
            var grid = Widgets.GridOf(content, new Vector2(mw, mh), owned.Count, avail);
            FastScroll.Add(content, HeroFilter.ScrollLabel(grid, owned));
            foreach (var c in owned)
            {
                var ch = c;
                bool inTeam = Game.Save.team.Contains(c.id);
                var mc = MiniCards.Make(grid, c, mw, mh, inTeam);
                UI.Click(mc, () => Toggle(ch));
                Drag(mc, c.id, inTeam ? Game.Save.team.IndexOf(c.id) : -1);
            }
        }

        /// <summary>One of the bar's buttons: thumb-tall, its word shrinking a little where the screen is short.</summary>
        static Button Act(Transform row, string label, Action onClick, BtnStyle style, float width)
        {
            var b = UI.Button(row, label, onClick, style, 28);
            UI.Size(b, width, 98);
            var t = b.GetComponentInChildren<Text>(true);
            if (t != null) { t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 28; t.verticalOverflow = VerticalWrapMode.Truncate; }
            return b;
        }

        /// <summary>Makes a mini card draggable onto the slots.</summary>
        void Drag(Image card, string id, int fromSlot)
        {
            var d = card.gameObject.AddComponent<TeamDrag>();
            d.heroId = id; d.fromSlot = fromSlot; d.layer = root;
            d.slotAt = sp =>
            {
                for (int i = 0; i < slotRts.Count; i++) if (slotRts[i] != null && RectTransformUtility.RectangleContainsScreenPoint(slotRts[i], sp, null)) return i;
                return -1;
            };
            var c = Game.DB.Character(id);
            d.onHover = slot =>
            {
                int frontN = BattleConfig.FrontCount(Game.Formation);
                for (int i = 0; i < slotGlow.Count; i++)
                {
                    if (slotGlow[i] == null) continue;
                    bool on = i == slot;
                    // a gentle amber warning when a ranged hero goes to the front, or a melee one to the back
                    bool odd = on && c != null && ((i < frontN) != (c.attackReach == AttackReach.Melee));
                    slotGlow[i].color = on ? (odd ? new Color(1f, 0.55f, 0.15f, 0.9f) : new Color(1f, 0.85f, 0.35f, 0.9f)) : new Color(1f, 0.82f, 0.3f, 0f);
                }
            };
            d.onDrop = (drag, slot) => Dropped(drag.heroId, drag.fromSlot, slot);
            var ch = c;
            d.onHoldRelease = () => { if (ch != null) OpenDetail(ch); };
        }

        void Dropped(string id, int from, int to)
        {
            var team = Game.Save.team;
            if (to < 0)
            {
                if (from >= 0) { team[from] = ""; Game.Commit(); Haptics.Tick(); Rebuild(); }   // dragged off the bar: out of the team
                return;
            }
            if (from == to) return;
            int already = team.IndexOf(id);
            if (from < 0 && already >= 0) from = already;   // he's in the team already: a move
            if (from >= 0) { var o = team[to]; team[to] = team[from]; team[from] = o; }   // swap the two slots
            else { team[to] = id; DropOtherForms(team, id, to); }                       // into the slot (whoever was there goes back to the list)
            Game.Commit();
            Haptics.Tick();
            AudioManager.I.Sfx("click");
            Rebuild();
        }

        /// <summary>The slot (other than skip) holding another form of the same hero as id, or -1. With Show shift on,
        /// two forms of one hero can't both be in the team.</summary>
        static int OtherFormSlot(List<string> team, string id, int skip)
        {
            var c = Game.DB.Character(id);
            if (c == null) return -1;
            for (int k = 0; k < team.Count; k++)
            {
                if (k == skip || string.IsNullOrEmpty(team[k]) || team[k] == id) continue;
                var o = Game.DB.Character(team[k]);
                if (o != null && o.FormGroup == c.FormGroup) return k;
            }
            return -1;
        }

        static void DropOtherForms(List<string> team, string id, int keep)
        {
            int k;
            while ((k = OtherFormSlot(team, id, keep)) >= 0) team[k] = "";
        }

        static void OpenDetail(CharacterData c)
        {
            HeroDetailScreen.BackTo = ScreenId.Team;
            GameRoot.I.Navigate(ScreenId.HeroDetail, c);
        }

        void PresetsTab(RectTransform content)
        {
            int page = Mathf.Clamp(Game.Save.presetPage, 0, 1);
            var pr = Widgets.Row(content, 100, 12);
            UI.Size(UI.Button(pr, "‹ Current team", () => { Tab = 0; Rebuild(); }, BtnStyle.Dark, 28), 320, 100);
            for (int p = 0; p < 2; p++)
            {
                int pp = p;
                UI.Size(UI.Button(pr, "Teams " + (p * 5 + 1) + "-" + (p * 5 + 5), () => { Game.Save.presetPage = pp; Game.Commit(); Rebuild(); }, p == page ? BtnStyle.Gold : BtnStyle.Dark, 28), 260, 100);
            }
            var note = UI.Text(content, "Save your current team here, then switch in one tap, from here or before any battle.", 24, UI.Mute);
            UI.Size(note, -1, 36);
            var presets = Game.Presets();
            for (int i = page * 5; i < page * 5 + 5; i++)
            {
                int idx = i;
                var p = presets[i];
                var row = UI.Panel(content);
                UI.Size(row, -1, 250);
                var nm = UI.Text(row.transform, (i + 1) + ".  " + p.name, 30, UI.Gold, TextAnchor.UpperLeft, true, FontStyle.Bold);
                UI.Place(nm.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -28), new Vector2(290, 90));
                int power = 0;
                foreach (var m in p.members) if (!string.IsNullOrEmpty(m) && Game.Owned(m) != null) power += Game.Power(m);
                var pw = UI.Text(row.transform, Game.PresetEmpty(i) ? "Empty" : "Power " + power.ToString("N0"), 22, UI.Mute, TextAnchor.UpperLeft);
                UI.Place(pw.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -124), new Vector2(290, 36));
                var faces = UI.Node("Faces", row.transform);
                UI.Place(faces, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(326, 0), new Vector2(790, 190));
                UI.HLayout(faces, 10);
                for (int k = 0; k < 5; k++)
                {
                    string id = k < p.members.Count ? p.members[k] : "";
                    var c = string.IsNullOrEmpty(id) ? null : Game.DB.Character(id);
                    var fr = UI.Image(faces, c != null ? UI.RarityColor(c.rarity) : new Color(1, 1, 1, 0.06f), UI.Rounded, "Face");
                    UI.Size(fr, 150, 190);
                    if (c == null) continue;
                    var pb = Widgets.PortraitBox(fr.transform, c.portrait, Color.white);
                    UI.Fill(pb.rectTransform, 3, 3, 3, 3);
                    var ei = UI.ElementIcon(fr.transform, c.element, 26);
                    UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -4), new Vector2(26, 26));
                }
                var btns = UI.Node("Buttons", row.transform);
                UI.Place(btns, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(480, 212));
                var gl = UI.Grid(btns, new Vector2(234, 100), new Vector2(12, 12));
                gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 2;
                var load = UI.Button(btns, "Use this team", () => { if (Game.LoadPreset(idx)) { GameRoot.I.Toast(p.name + " is now your team"); Tab = 0; Rebuild(); } else GameRoot.I.Toast("This preset is empty"); }, BtnStyle.Gold, 26);
                load.interactable = !Game.PresetEmpty(i);
                UI.Button(btns, "Save current", () =>
                {
                    if (Game.PresetEmpty(idx)) { Game.SavePreset(idx); GameRoot.I.Toast("Saved to " + p.name); Rebuild(); }
                    else GameRoot.I.Confirm("Overwrite " + p.name + "?", "Replace this preset with your current team.", "Overwrite", () => { Game.SavePreset(idx); Rebuild(); });
                }, BtnStyle.Dark, 26);
                UI.Button(btns, "Rename", () => Rename(idx), BtnStyle.Dark, 26);
                UI.Button(btns, "Clear", () => { presets[idx].members = new List<string> { "", "", "", "", "" }; Game.Commit(); Rebuild(); }, BtnStyle.Dark, 26);
            }
        }

        void Rename(int i)
        {
            var p = Game.Presets()[i];
            var m = GameRoot.I.Modal(760);
            GameRoot.ModalTitle(m, "Rename preset " + (i + 1));
            var f = AccountScreen.TextField(m, p.name, "Team " + (i + 1), 18);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Save", () => { string n = f.text.Trim(); p.name = n.Length > 0 ? n : "Team " + (i + 1); Game.Commit(); GameRoot.I.CloseModal(); Rebuild(); }), 220, 64);
            UI.Size(UI.Button(row, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 64);
        }

        void Toggle(CharacterData c)
        {
            var team = Game.Save.team;
            int i = team.IndexOf(c.id);
            int sibling = OtherFormSlot(team, c.id, -1);
            if (i >= 0) team[i] = "";
            else if (sibling >= 0) team[sibling] = c.id;   // another form of his is in the team: this form takes his slot
            else
            {
                int j = team.IndexOf("");
                if (j < 0) { GameRoot.I.Toast("Team is full. Tap a hero in a slot to remove them."); return; }
                team[j] = c.id;
            }
            Game.Commit();
            Rebuild();
        }
    }
}
