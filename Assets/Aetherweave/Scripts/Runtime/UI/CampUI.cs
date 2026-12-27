using System;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The Camp page (the Hearth plan, step 7): the stage it has reached, what the next one takes, and the day's basket.</summary>
    public static class CampUI
    {
        /// <summary>changed: draw the Hearth again (the badge, new people).</summary>
        public static void Show(Action changed)
        {
            var info = Camp.Info(Camp.StageNow);
            if (info == null) return;
            var m = GameRoot.I.Modal(820);
            GameRoot.ModalTitle(m, info.name);
            GameRoot.ModalText(m, "The camp, stage " + Camp.StageNow + " of " + Camp.Stages, 22, UI.Mute);
            GameRoot.ModalText(m, info.text, 26, UI.Ink);
            if (Camp.StageNow >= 2)
            {
                bool waiting = Camp.BasketWaiting;
                var b = UI.Button(m, (waiting ? "Take today's basket" : "Today's basket is taken") + HearthScene.Small(Camp.BasketText(Camp.StageNow)), () =>
                {
                    var got = Camp.TakeBasket();
                    if (got == null) return;
                    AudioManager.I.Sfx("heart"); GameRoot.I.Toast("+" + got);
                    GameRoot.I.CloseModal(); changed(); Show(changed);
                }, waiting ? BtnStyle.Gold : BtnStyle.Dark, 26);
                UI.Size(b, -1, 82); b.interactable = waiting;
            }
            var n = Camp.Next;
            if (n != null)
            {
                GameRoot.ModalText(m, "To grow", 26, UI.GoldLight);
                Line(m, "Favours at the camp", Camp.FavoursDone, n.favours);
                for (int i = 0; i < n.crops.Length; i++) Line(m, Farm.Crop(n.crops[i]).name, Farm.Count(Farm.CropId(n.crops[i])), n.counts[i]);
                if (n.beans > 0) Line(m, "Cacao beans", Game.Save.gold, n.beans);
                bool can = Camp.CanGrow;
                var g = UI.Button(m, "Build", () =>
                {
                    if (!Camp.Grow()) return;
                    AudioManager.I.Sfx("buff"); GameRoot.I.Toast("The camp has grown.");
                    GameRoot.I.CloseModal(); changed(); Show(changed);
                }, can ? BtnStyle.Gold : BtnStyle.Dark, 28);
                UI.Size(g, -1, 72); g.interactable = can;
            }
            var row = GameRoot.ButtonRow(m);
            if (TestMode.On)   // TEST MODE (remove before release)
                UI.Size(UI.Button(row, "Test: next stage", () => { Camp.TestNext(); GameRoot.I.CloseModal(); changed(); Show(changed); }, BtnStyle.Dark, 20), 260, 60);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        static void Line(RectTransform m, string what, int have, int need)
        {
            bool ok = have >= need;
            GameRoot.ModalText(m, (ok ? "<color=#ffd36a>✓</color>  " : "") + what + ": " + Mathf.Min(have, need) + " / " + need, 24, ok ? UI.Ink : UI.Mute);
        }
    }
}
