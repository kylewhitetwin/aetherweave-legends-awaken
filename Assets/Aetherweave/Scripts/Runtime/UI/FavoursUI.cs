using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The favour board (the Hearth plan, step 5): today's three, the asking, and who helps. You can back out until you press Send;
    /// then the Hearth plays the scene (HearthScreen.PlayFavour).
    /// </summary>
    public static class FavoursUI
    {
        /// <summary>Today's favours. send is given the favour and who goes.</summary>
        public static void Board(Action<Favours.Favour, List<CharacterData>> send)
        {
            var m = GameRoot.I.Modal(960);
            GameRoot.ModalTitle(m, "Favours");
            var today = Favours.Today();
            GameRoot.ModalText(m, "Three a day. Pick who helps.", 22, UI.Mute);
            var list = HearthScene.ListIn(m, today.Count);
            foreach (var f in today)
            {
                var ff = f;
                bool done = Favours.Done(f);
                HearthScene.Row(list, (done ? "<color=#ffd36a>✓</color>  " : "") + f.title, Favours.AskerName(f) + (done ? "" : "  ·  " + f.needs),
                    () => { GameRoot.I.CloseModal(); Ask(ff, send); }, done ? BtnStyle.Dark : BtnStyle.Gold).interactable = !done;
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        /// <summary>The asking, in full. board: it was opened from the list, so Back goes there; else it closes.</summary>
        public static void Ask(Favours.Favour f, Action<Favours.Favour, List<CharacterData>> send, bool board = true)
        {
            var m = GameRoot.I.Modal(960);
            GameRoot.ModalTitle(m, f.title);
            var face = LodgeCityScreen.GuestFace(f.hero, f.asker, Emotion.Neutral);
            if (face != null)
            {
                var holder = UI.Node("Asker", m); UI.Size(holder, -1, 170);
                var img = UI.Image(holder, Color.white, face, "Face"); img.preserveAspect = true; img.raycastTarget = false;
                UI.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170, 170));
            }
            GameRoot.ModalText(m, Favours.AskerName(f), 26, UI.GoldLight);
            GameRoot.ModalText(m, "\u201C" + f.ask + "\u201D", 27, UI.Ink);
            GameRoot.ModalText(m, f.needs, 22, UI.Mute);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, board ? "Back" : "Close", () => { GameRoot.I.CloseModal(); if (board) Board(send); }, BtnStyle.Dark), 200, 64);
            UI.Size(UI.Button(row, "Pick who helps", () => { GameRoot.I.CloseModal(); Pick(f, send, board); }, BtnStyle.Gold), 320, 64);
        }

        /// <summary>Who goes: one hero, or two for a pair favour. Those who've helped today are ticked and can't go again.</summary>
        static void Pick(Favours.Favour f, Action<Favours.Favour, List<CharacterData>> send, bool board)
        {
            int want = f.pair ? 2 : 1;
            var picked = new List<CharacterData>();
            var o = GameRoot.I.Sheet(new Color(0.07f, 0.05f, 0.04f, 0.96f));
            float w = o.rect.width > 300f ? o.rect.width : 1920f;
            var title = UI.Text(o, f.needs, 36, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -24), new Vector2(w - 640f, 72));
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 22; title.resizeTextMaxSize = 36;
            Button go = null;
            var back = UI.Button(o, "Back", () => { GameRoot.I.CloseModal(); Ask(f, send, board); }, BtnStyle.Dark, 30);
            UI.Place((RectTransform)back.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-316, -20), new Vector2(230, 104));
            go = UI.Button(o, "Send", () =>
            {
                if (picked.Count != want) return;
                GameRoot.I.CloseModal();
                send(f, new List<CharacterData>(picked));
            }, BtnStyle.Gold, 32);
            UI.Place((RectTransform)go.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-60, -20), new Vector2(240, 104));
            go.interactable = false;
            var body = UI.Fill(UI.Node("Heroes", o), 40, 140, 40, 20);
            var content = UI.Scroll(body, 0, 14);
            UI.AddScrollBar(content);
            var heroes = Favours.CanHelp(f);
            // the closest bond first; those who've already helped last
            heroes.Sort((a, b) =>
            {
                bool ba = Favours.Busy(a), bb = Favours.Busy(b);
                if (ba != bb) return ba ? 1 : -1;
                int d = Game.Owned(b.id).bond.CompareTo(Game.Owned(a.id).bond);
                if (d == 0) d = string.CompareOrdinal(a.ShortName, b.ShortName);
                return d != 0 ? d : string.CompareOrdinal(a.id, b.id);
            });
            if (heroes.FindAll(c => !Favours.Busy(c)).Count < want)
            {
                var none = UI.Text(content, "Everyone has helped today.", 26, UI.Mute, TextAnchor.MiddleCenter);
                UI.Size(none, -1, 60);
            }
            var grid = Widgets.GridOf(content, new Vector2(164, 203), heroes.Count, w - 190f);
            var marks = new Dictionary<string, GameObject>();
            foreach (var c in heroes)
            {
                var hero = c;
                bool busy = Favours.Busy(c);
                var card = MiniCards.Make(grid, c, 164, 203, busy, true);
                if (busy) continue;
                var mark = UI.Image(card.transform, new Color(1f, 0.8f, 0.35f, 0.32f), UI.White, "Picked"); mark.raycastTarget = false;
                UI.Fill(mark.rectTransform); UI.Trim(mark, UI.GoldBright, true);
                mark.gameObject.SetActive(false); marks[c.id] = mark.gameObject;
                UI.Click(card, () =>
                {
                    if (picked.Contains(hero)) picked.Remove(hero);
                    else
                    {
                        if (picked.Count >= want) picked.RemoveAt(0);   // a new pick takes the first one's place
                        picked.Add(hero);
                    }
                    foreach (var k in marks) if (k.Value != null) k.Value.SetActive(picked.Exists(x => x.id == k.Key));
                    if (go != null) go.interactable = picked.Count == want;
                });
            }
        }
    }
}
