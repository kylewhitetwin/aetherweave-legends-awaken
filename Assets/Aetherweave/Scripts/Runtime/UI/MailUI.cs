using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The mailbox: a list of mails (Home > Mail), and one mail with its rewards and a Claim button.</summary>
    public static class MailUI
    {
        public static void Show()
        {
            MailSys.DeliverPending();
            var m = GameRoot.I.Modal(1500);
            GameRoot.ModalTitle(m, "Mail");
            var all = MailSys.All;
            if (all.Count == 0)
            {
                GameRoot.ModalText(m, "No mail right now. Gifts and news from the guild arrive here.", 24, UI.Mute);
            }
            else
            {
                var holder = UI.Node("List", m);
                UI.Size(holder, -1, Mathf.Min(690, all.Count * 128 + 12));
                var content = UI.Scroll(holder, 10, 6);
                foreach (var mail in all) Row(content, mail);
            }
            bool anyRewards = false;
            foreach (var x in all) if (x.HasRewards && !x.claimed) anyRewards = true;
            var row = GameRoot.ButtonRow(m);
            var claimAll = UI.Button(row, "Claim all", () =>
            {
                var lines = MailSys.ClaimAll();
                Claimed(lines);
                GameRoot.I.CloseModal();
                Show();
            }, BtnStyle.Gold, 26);
            UI.Size(claimAll, 240, 64);
            claimAll.interactable = anyRewards;
            UI.Size(UI.Button(row, "Delete read", () =>
            {
                int n = MailSys.DeleteRead();
                GameRoot.I.CloseModal();
                if (n > 0) GameRoot.I.Toast(n + " mail" + (n > 1 ? "s" : "") + " deleted");
                Show();
            }, BtnStyle.Dark, 26), 240, 64);
            UI.Size(UI.Button(row, "Close", Close, BtnStyle.Dark, 26), 200, 64);
        }

        static void Close()
        {
            GameRoot.I.CloseModal();
            if (GameRoot.I.CurrentId == ScreenId.Home) GameRoot.I.RefreshScreen(); // updates the Mail dot
        }

        static void Row(Transform parent, MailSave mail)
        {
            bool waiting = mail.HasRewards && !mail.claimed;
            var b = UI.Button(parent, null, () => { GameRoot.I.CloseModal(); Open(mail); }, BtnStyle.Dark);
            UI.Size(b, -1, 118);
            if (!mail.read || waiting)
            {
                var dot = UI.Image(b.transform, UI.Red, UI.Circle, "New");
                UI.Place(dot.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(26, 0), new Vector2(18, 18));
                UI.Badge(dot, false);
            }
            float left = 50;
            if (UI.MailSeal != null)
            {
                // the red rosette with a gold sun at the start of each letter
                var seal = UI.Image(b.transform, mail.read && !waiting ? new Color(0.75f, 0.7f, 0.66f, 1f) : Color.white, UI.MailSeal, "Seal"); seal.preserveAspect = true;
                UI.Place(seal.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(44, 0), new Vector2(76, 76));
                left = 130;
            }
            var t = UI.Text(b.transform, "<b>" + mail.title + "</b>\n<size=24><color=#cbb99e>From " + mail.from + "  ·  " + mail.date + "</color></size>", 31, mail.read ? UI.Mute : UI.Ink, TextAnchor.MiddleLeft);
            UI.Fill(t.rectTransform, left, 6, 380, 6);
            string right;
            if (!mail.HasRewards) right = "<color=#cbb99e>Message</color>";
            else if (mail.claimed) right = "<color=#35c48d>Claimed</color>";
            else
            {
                var parts = new List<string>();
                foreach (var r in mail.rewards) parts.Add(MailSys.RewardText(r));
                right = "<color=#e3b341>" + string.Join("\n", parts.ToArray()) + "</color>";
            }
            var rt = UI.Text(b.transform, right, 25, UI.Ink, TextAnchor.MiddleRight, false, FontStyle.Bold);
            UI.Fill(rt.rectTransform, 0, 6, 24, 6);
            UI.Place(rt.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(350, 108));
        }

        public static void Open(MailSave mail)
        {
            if (!mail.read) { mail.read = true; Game.Commit(); }
            var m = GameRoot.I.Modal(1300);
            GameRoot.ModalTitle(m, mail.title);
            GameRoot.ModalText(m, "From " + mail.from + "  ·  " + mail.date, 22, UI.Mute);
            // a long letter scrolls at full size, so its buttons stay on the screen (Kyle, 27 Dec)
            Transform page = m;
            int tall = 0;
            foreach (var para in (mail.body ?? "").Split('\n')) tall += 1 + para.Length / 88;
            if (tall > 13)
            {
                var holder = UI.Node("Letter", m); UI.Size(holder, -1, mail.HasRewards ? 440 : 600);
                var scroll = UI.Scroll(holder, 0, 4); UI.AddScrollBar(scroll);
                page = scroll;
            }
            var body = UI.Text(page, mail.body, 28, UI.Ink, TextAnchor.UpperLeft);
            body.lineSpacing = 1.1f;
            if (mail.HasRewards)
            {
                var head = UI.Text(m, mail.claimed ? "Attached (claimed)" : "Attached", 26, mail.claimed ? UI.Green : UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Size(head, -1, 40);
                var rr = UI.Node("Rewards", m);
                UI.HLayout(rr, 14, 0, TextAnchor.MiddleLeft);
                UI.Size(rr, -1, 120);
                foreach (var r in mail.rewards) RewardChip(rr, r, mail.claimed);
            }
            var row = GameRoot.ButtonRow(m);
            if (mail.HasRewards && !mail.claimed)
            {
                UI.Size(UI.Button(row, "Claim", () =>
                {
                    var lines = MailSys.Claim(mail);
                    Claimed(lines);
                    GameRoot.I.CloseModal();
                    Open(mail);
                }, BtnStyle.Gold, 28), 240, 64);
            }
            UI.Size(UI.Button(row, "All mail", () => { GameRoot.I.CloseModal(); Show(); }, BtnStyle.Dark, 26), 220, 64);
            UI.Size(UI.Button(row, "Close", Close, BtnStyle.Dark, 26), 200, 64);
        }

        static void RewardChip(Transform parent, MailReward r, bool claimed)
        {
            var p = UI.Panel(parent, new Color32(33, 27, 23, 240));
            UI.Size(p, 300, 110);
            var icon = AccountScreen.IconFor(r.kind);
            if (icon != null)
            {
                var ic = UI.Image(p.transform, claimed ? new Color(1, 1, 1, 0.45f) : Color.white, icon, "Icon");
                ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(86, 86));
            }
            var t = UI.Text(p.transform, MailSys.RewardText(r), 24, claimed ? UI.Mute : UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Fill(t.rectTransform, icon != null ? 104 : 16, 6, 10, 6);
            UI.Hold(p, () => ItemInfo.Show(r.kind));
        }

        static void Claimed(List<string> lines)
        {
            if (lines.Count == 0) return;
            AudioManager.I.Sfx("coin");
            Haptics.Tick();
            GameRoot.I.Toast(string.Join("   ", lines.ToArray()));
        }
    }
}
