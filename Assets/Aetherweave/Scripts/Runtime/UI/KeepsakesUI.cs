using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The Keepsakes page (the Hearth plan, step 4): a shelf over the Hearth with a place for each of your heroes. A place holds
    /// his keepsake's picture and name once you have it (tap it to read about it), "Nothing yet" before then. Back or Close shuts it.
    /// </summary>
    public static class KeepsakesUI
    {
        /// <summary>pick: choose one of yours instead of reading about it (for a place in your room).</summary>
        public static void Show(System.Action<YourRoom.Thing> pick = null)
        {
            Keepsakes.Seen();
            var o = GameRoot.I.Sheet(new Color(0.07f, 0.05f, 0.04f, 0.97f));
            float w = o.rect.width > 300f ? o.rect.width : 1920f;
            var heroes = Game.OwnedCharacters().FindAll(c => Keepsakes.Of(c) != null);
            int have = heroes.FindAll(Keepsakes.Has).Count, given = TownGifts.All.FindAll(TownGifts.Has).Count; bool town = HearthCity.On || given > 0;
            // what you have first, then by name
            heroes.Sort((a, b) =>
            {
                bool ha = Keepsakes.Has(a), hb = Keepsakes.Has(b);
                if (ha != hb) return ha ? -1 : 1;
                int d = string.CompareOrdinal(a.ShortName, b.ShortName);
                return d != 0 ? d : string.CompareOrdinal(a.id, b.id);
            });
            var title = UI.Text(o, pick != null ? "Choose what goes here" : "Keepsakes", pick != null ? 40 : 48, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -24), new Vector2(pick != null ? 640 : 420, 72));
            var count = UI.Text(o, (have + given) + " / " + (heroes.Count + (town ? TownGifts.All.Count : 0)), 30, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Place(count.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(pick != null ? 710 : 490, -28), new Vector2(240, 68));
            var close = UI.Button(o, "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 30);
            UI.Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-60, -20), new Vector2(240, 104));
            var body = UI.Fill(UI.Node("Shelf", o), 40, 140, 40, 20);
            var content = UI.Scroll(body, 0, 12);
            UI.AddScrollBar(content);
            var grid = Widgets.GridOf(content, new Vector2(270, 290), heroes.Count, w - 180f);
            foreach (var c in heroes) Place(grid, c, pick);
            if (!town) return;
            UI.Size(UI.Text(content, "From the town", 36, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold), -1, 76, 1);
            var gifts = new System.Collections.Generic.List<Favours.Favour>(TownGifts.All.FindAll(TownGifts.Has)); foreach (var f in TownGifts.All) if (!gifts.Contains(f)) gifts.Add(f);
            var shelf = Widgets.GridOf(content, new Vector2(270, 290), gifts.Count, w - 180f);
            foreach (var f in gifts) { var t = new YourRoom.Thing(f); bool has = TownGifts.Has(f); Place(shelf, t, has, has, Favours.AskerName(f), pick, () => ReadGift(t)); }
        }

        static void Place(Transform grid, CharacterData c, System.Action<YourRoom.Thing> pick) { Place(grid, new YourRoom.Thing(c), Keepsakes.Has(c), !Keepsakes.Returned(c), c.ShortName, pick, () => Read(c)); }

        static void Place(Transform grid, YourRoom.Thing thing, bool has, bool here, string from, System.Action<YourRoom.Thing> pick, System.Action read)
        {
            var card = UI.Image(grid, has ? new Color32(44, 31, 23, 255) : new Color32(24, 19, 16, 255), UI.RoundedSmall, "Keepsake_" + thing.Key);
            UI.Trim(card, has ? UI.Sandstone : UI.SandstoneDark, true);
            // the ledge the thing stands on
            var ledge = UI.Image(card.transform, has ? UI.SandstoneDark : new Color(0.16f, 0.13f, 0.11f, 1f), UI.White, "Ledge");
            ledge.raycastTarget = false;
            UI.Place(ledge.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -164), new Vector2(222, 8));
            if (has) Picture(card.transform, thing.Key, !here, 136f, new Vector2(0, -24));
            var nm = UI.Text(card.transform, has ? thing.Name : "Nothing yet", 23, has ? UI.GoldLight : UI.Mute, TextAnchor.MiddleCenter, false, has ? FontStyle.Bold : FontStyle.Italic);
            UI.Place(nm.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -178), new Vector2(244, 62));
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 16; nm.resizeTextMaxSize = 23;
            var who = UI.Text(card.transform, from, 21, has ? UI.Ink : UI.Mute, TextAnchor.MiddleCenter);
            UI.Place(who.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(244, 32));
            if (has && pick == null) UI.Click(card, read);
            else if (has && here) UI.Click(card, () => { GameRoot.I.CloseModal(); pick(thing); });
        }

        /// <summary>The keepsake's picture: Muse's painting, else a plain gold icon; faded when he has it back.</summary>
        static void Picture(Transform parent, string key, bool back, float size, Vector2 at)
        {
            var art = Resources.Load<Sprite>("Keepsakes/" + key);
            if (!back)
            {
                var glow = UI.Image(parent, new Color(1f, 0.75f, 0.4f, 0.28f), UI.Soft, "Glow"); glow.raycastTarget = false;
                UI.Place(glow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), at + new Vector2(0, size * 0.15f), new Vector2(size * 1.3f, size * 1.3f));
            }
            float s = art != null ? size : size * 0.56f;
            var img = UI.Image(parent, back ? new Color(0.35f, 0.3f, 0.26f, 0.35f) : art != null ? Color.white : UI.Gold, art != null ? art : UI.Diamond, "Picture");
            img.preserveAspect = true; img.raycastTarget = false;
            UI.Place(img.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), at - new Vector2(0, size - s), new Vector2(s, s));   // it stands on the ledge
        }

        static void ReadGift(YourRoom.Thing t)
        {
            var m = GameRoot.I.Modal(720);
            GameRoot.ModalTitle(m, t.Name);
            var holder = UI.Node("Holder", m);
            UI.Size(holder, -1, 200);
            Picture(holder, t.Key, false, 190f, Vector2.zero);
            GameRoot.ModalText(m, t.Line, 28, UI.Ink);
            GameRoot.ModalText(m, t.From, 24, UI.GoldLight);
            UI.Size(UI.Button(GameRoot.ButtonRow(m), "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 260, 100);
        }

        static void Read(CharacterData c)
        {
            var m = GameRoot.I.Modal(720);
            GameRoot.ModalTitle(m, Keepsakes.Of(c).name);
            var holder = UI.Node("Holder", m);
            UI.Size(holder, -1, 200);
            Picture(holder, Game.Card(c.id), Keepsakes.Returned(c), 190f, Vector2.zero);
            GameRoot.ModalText(m, Keepsakes.Line(c), 28, UI.Ink);
            GameRoot.ModalText(m, c.ShortName, 24, UI.GoldLight);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }
    }
}
