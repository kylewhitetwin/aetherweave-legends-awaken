using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The Weaver's Path window: day tabs, each day's missions with progress and Claim, and the 4-Star Selector at the end.</summary>
    public static partial class WeaversPathUI
    {
        [AutoStaticsCleanup] static int day = -1;

        [AutoStaticsCleanup] static System.Action again;   // how to reopen after a claim (the Codex reopens itself)

        public static void Show()
        {
            var m = GameRoot.I.Modal(1600);
            GameRoot.ModalTitle(m, "Weaver's Path");
            Body(m, null);
        }

        /// <summary>The Path's day tabs, missions and final reward, into any window (its own, or the Codex's Path tab).</summary>
        public static void Body(RectTransform m, System.Action reopen) { Body(m, reopen, true); }

        /// <summary>The Path's page; withButtons false leaves Claim all and Close to the caller (see Buttons).</summary>
        public static void Body(RectTransform m, System.Action reopen, bool withButtons)
        {
            again = reopen;
            WeaversPath.Start();
            int open = WeaversPath.DaysOpen();
            if (day < 1) day = FirstWithClaim(open);
            GameRoot.ModalText(m, "A new day of missions opens each day. Progress counts from the start, so you can finish missions early and claim them when their day opens. Claim " + WeaversPath.FinalNeeded + " of " + WeaversPath.All().Count + " for a <color=#ffc54a>4-Star Selector</color>.", 22, UI.Mute);

            var tabs = Widgets.Row(m, 100, 8);
            for (int d = 1; d <= WeaversPath.Days; d++)
            {
                int k = d;
                bool locked = d > open;
                int ready = 0;
                foreach (var ms in WeaversPath.All()) if (ms.day == d && WeaversPath.CanClaim(ms)) ready++;
                var b = UI.Button(tabs, "Day " + d, () => { if (k > WeaversPath.DaysOpen()) { GameRoot.I.Toast("Day " + k + " opens tomorrow or later"); return; } day = k; Reopen(); }, d == day ? BtnStyle.Gold : BtnStyle.Dark, 28);
                UI.Size(b, 196, 100);
                if (locked) LockIcon(b.transform);
                if (ready > 0)
                {
                    var dot = UI.Image(b.transform, UI.Red, UI.Circle, "Dot");
                    UI.Place(dot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-10, -8), new Vector2(22, 22));
                    UI.Badge(dot, false);
                }
            }

            foreach (var ms in WeaversPath.All())
            {
                if (ms.day != day) continue;
                var mission = ms;
                // owner, 24 Dec: the darker, slimmer rows of the Daily Missions (thin trim, not the carved border)
                var row = UI.Image(m, new Color(0.12f, 0.1f, 0.085f, 0.95f), UI.RoundedSmall, "Mission");
                UI.Trim(row, UI.SandstoneDark);
                UI.Size(row, -1, 118);
                int prog = WeaversPath.Progress(ms);
                bool claimed = WeaversPath.Claimed(ms), done = WeaversPath.Done(ms);
                var t = UI.Text(row.transform, ms.text, 28, claimed ? UI.Mute : UI.Ink, TextAnchor.UpperLeft, true, FontStyle.Bold);
                UI.Fill(t.rectTransform, 24, 14, 590, 56);
                var barHolder = UI.Node("Bar", row.transform);
                barHolder.anchorMin = new Vector2(0, 0); barHolder.anchorMax = new Vector2(0, 0); barHolder.pivot = new Vector2(0, 0);
                barHolder.anchoredPosition = new Vector2(24, 28); barHolder.sizeDelta = new Vector2(420, 12);
                var fill = Widgets.Bar(barHolder, ms.goal > 0 ? prog / (float)ms.goal : 1f, done ? UI.Green : UI.Gold, 12);
                UI.Fill(fill.transform.parent.GetComponent<RectTransform>());
                var pt = UI.Text(row.transform, ms.goal >= 1000 ? prog.ToString("N0") + " / " + ms.goal.ToString("N0") : prog + " / " + ms.goal, 23, UI.Mute, TextAnchor.MiddleLeft);
                UI.Place(pt.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(460, 16), new Vector2(240, 36));
                // the reward as a picture and a number, as in Missions (Kyle, 29 Dec); a tap says what it is
                var gift = UI.Image(row.transform, new Color(0, 0, 0, 0.004f), UI.White, "Reward");
                UI.Place(gift.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-268, 0), new Vector2(210, 96));
                var art = AccountScreen.IconFor(ms.kind);
                var gi = UI.Image(gift.transform, Color.white, art != null ? art : UI.Diamond, "Icon"); gi.preserveAspect = true;
                UI.Place(gi.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(72, 72));
                if (claimed) gi.color = new Color(1f, 1f, 1f, 0.45f);
                var rw = UI.Text(gift.transform, "×" + ms.amount.ToString("N0"), 32, claimed ? UI.Mute : UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Fill(rw.rectTransform, 88, 0, 0, 0);
                UI.Click(gift, () => ItemInfo.Show(mission.kind));
                Button cb;
                if (claimed) cb = UI.Button(row.transform, "Claimed", null, BtnStyle.Dark, 28);
                else cb = UI.Button(row.transform, done ? "Claim" : "In progress", () =>
                {
                    var got = WeaversPath.Claim(mission);
                    if (got != null) { AudioManager.I.Sfx("coin"); GameRoot.I.Toast(got); Reopen(); }
                }, done ? BtnStyle.Free : BtnStyle.Dark, 28);
                cb.interactable = !claimed && WeaversPath.CanClaim(ms);
                UI.Place(cb.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(236, 102));
            }

            // the final reward
            var fin = UI.Panel(m, new Color32(53, 44, 37, 235));
            UI.Size(fin, -1, 128);
            UI.Outline(fin, UI.Gold, 2);
            int got2 = WeaversPath.ClaimedCount();
            var ft = UI.Text(fin.transform, "<b>Final reward: 4-Star Selector</b>\n<size=22><color=#cbb99e>Choose any 4-star hero from the standard banner. " + got2 + " / " + WeaversPath.FinalNeeded + " missions claimed.</color></size>", 28, UI.Gold, TextAnchor.MiddleLeft, true);
            UI.Fill(ft.rectTransform, 24, 8, 290, 8);
            var fb = UI.Button(fin.transform, "Claim", () =>
            {
                var got = WeaversPath.ClaimFinal();
                if (got == null) return;
                AudioManager.I.Sfx("reveal4");
                GameRoot.I.CloseModal();
                GameRoot.I.Toast(got);
                GameRoot.I.RefreshScreen();
            }, BtnStyle.Free, 30);
            fb.interactable = WeaversPath.FinalReady;
            UI.Place(fb.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(240, 102));

            if (!withButtons) return;
            var br = GameRoot.ButtonRow(m);
            Buttons(br, reopen);
            UI.Size(UI.Button(br, "Close", () => { GameRoot.I.CloseModal(); GameRoot.I.RefreshScreen(); }, BtnStyle.Dark, 24), 200, 60);
        }

        /// <summary>The Path's Claim all button, in the given row.</summary>
        public static void Buttons(Transform br, System.Action reopen)
        {
            again = reopen;
            int all = WeaversPath.Claimable() - (WeaversPath.FinalReady ? 1 : 0);
            var ca = UI.Button(br, "Claim all", () =>
            {
                int n = 0;
                foreach (var ms in WeaversPath.All()) if (WeaversPath.Claim(ms) != null) n++;
                if (n > 0) { AudioManager.I.Sfx("coin"); GameRoot.I.Toast(n + " rewards claimed"); }
                Reopen();
            }, BtnStyle.Free, 30);
            UI.Size(ca, 270, 100);
            ca.interactable = all > 0;
        }

        static void Reopen() { GameRoot.I.CloseModal(); if (again != null) again(); else Show(); }

        static int FirstWithClaim(int open)
        {
            for (int d = 1; d <= open; d++)
                foreach (var ms in WeaversPath.All()) if (ms.day == d && !WeaversPath.Claimed(ms)) return d;
            return open;
        }

        static void LockIcon(Transform t)
        {
            var lk = UI.Image(t, Color.white, Game.DB.MenuIcon("lock"), "LockBadge");
            lk.preserveAspect = true; lk.raycastTarget = false;
            UI.Place(lk.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -10), new Vector2(26, 26));
            var le = lk.gameObject.AddComponent<LayoutElement>(); le.ignoreLayout = true;
        }
    }
}
