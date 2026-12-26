using System;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The Codex's Weekly tab: this week's points on a track with its five chests (each card shows what it holds and
    /// opens with Claim), then the quests in two columns with their progress, points and a Go button.
    /// </summary>
    public static class WeeklyQuestsUI
    {
        static string Name(ShopItem r)
        {
            switch (r.kind)
            {
                case ShopItemKind.Gems: return r.amount + " gems";
                case ShopItemKind.Gold: return r.amount.ToString("N0") + " beans";
                case ShopItemKind.SummonTicket: return r.amount + " Summon Ticket" + (r.amount > 1 ? "s" : "");
                case ShopItemKind.SkillScroll: return r.amount + (r.amount > 1 ? " Painted Codices" : " Painted Codex");
                case ShopItemKind.ElderTome: return r.amount + (r.amount > 1 ? " Old Codices" : " Old Codex");
                case ShopItemKind.BondTreat: return r.amount + " Honey Treat" + (r.amount > 1 ? "s" : "");
                case ShopItemKind.StaminaDrink: return r.amount + " Stamina Drink" + (r.amount > 1 ? "s" : "");
                case ShopItemKind.Totem3: return r.amount + " Bronze Totems";
                case ShopItemKind.Totem4: return r.amount + " Silver Totems";
                case ShopItemKind.Totem5: return r.amount + " Gold Totems";
                default: return r.amount + " " + r.kind;
            }
        }

        public static void Body(RectTransform m, Action reopen)
        {
            int pts = WeeklyQuests.Points;
            var head = Widgets.Row(m, 46, 12);
            var ht = UI.Text(head, "Weekly Points  <b>" + Mathf.Min(pts, WeeklyQuests.MaxPoints) + "</b> / " + WeeklyQuests.MaxPoints, 28, UI.Gold, TextAnchor.MiddleLeft, true);
            UI.Size(ht, 520, 46);
            var note = UI.Text(head, "Daily missions claimed this week: " + WeeklyQuests.DailyClaims + "  (+" + WeeklyQuests.PointsPerDaily + " points each)", 20, UI.Mute, TextAnchor.MiddleLeft);
            UI.Size(note, 560, 46);
            var sp = UI.Node("Spacer", head); UI.Size(sp, -1, -1, 1);
            var rs = UI.Text(head, "Resets in " + WeeklyQuests.ResetsIn, 20, UI.Mute, TextAnchor.MiddleRight); UI.Size(rs, 240, 46);

            // the points track
            var barRow = UI.Node("Track", m); UI.Size(barRow, -1, 14);
            var bar = Widgets.Bar(barRow, Mathf.Clamp01(pts / (float)WeeklyQuests.MaxPoints), UI.Gold, 14);
            UI.Fill(bar.transform.parent.GetComponent<RectTransform>());

            // the five chests
            var chests = Widgets.Row(m, 136, 12);
            for (int i = 0; i < WeeklyQuests.Chests.Length; i++)
            {
                int k = i;
                var ch = WeeklyQuests.Chests[i];
                bool claimed = WeeklyQuests.Claimed(i), ready = WeeklyQuests.CanClaim(i);
                var card = UI.Panel(chests, null, false);
                UI.Trim(card, ready ? UI.GoldBright : claimed ? UI.SandstoneDark : UI.Sandstone, true);
                UI.Size(card, 0, 136, 1);
                var title = UI.Text(card.transform, "<b>" + ch.points + " points</b>", 22, ready ? UI.GoldLight : claimed ? UI.Mute : UI.Gold, TextAnchor.UpperLeft);
                UI.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -8), new Vector2(240, 30));
                string list = "";
                foreach (var r in ch.rewards) list += (list.Length > 0 ? "\n" : "") + Name(r);
                var lt = UI.Text(card.transform, list, 17, claimed ? UI.Mute : UI.Ink, TextAnchor.UpperLeft);
                lt.resizeTextForBestFit = true; lt.resizeTextMinSize = 12; lt.resizeTextMaxSize = 17;
                UI.Fill(lt.rectTransform, 14, 36, 14, 54);
                var b = UI.Button(card.transform, claimed ? "Claimed" : ready ? "Claim" : "Locked", () =>
                {
                    var got = WeeklyQuests.Claim(k);
                    if (got == null) return;
                    AudioManager.I.Sfx("coin");
                    GameRoot.I.Toast(string.Join("   ", got.ToArray()));
                    GameRoot.I.RefreshTopBar();
                    GameRoot.I.CloseModal();
                    if (reopen != null) reopen();
                }, ready ? BtnStyle.Gold : BtnStyle.Dark, 20);
                b.interactable = ready;
                UI.Place(b.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(200, 44));
            }

            // the quests, two columns
            var quests = WeeklyQuests.All;
            var grid = UI.Node("Quests", m);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(684, 60);   // two columns inside the Codex page and its scroll bar g.spacing = new Vector2(12, 8); g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = 2;
            UI.Size(grid, -1, Mathf.CeilToInt(quests.Count / 2f) * 68);
            foreach (var q in quests)
            {
                var qq = q;
                bool done = WeeklyQuests.Done(q);
                int prog = WeeklyQuests.Progress(q);
                var row = UI.Image(grid, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.92f), UI.RoundedSmall, "Quest_" + q.id);
                UI.Trim(row, done ? UI.Gold : UI.SandstoneDark, true);
                var t = UI.Text(row.transform, "<b>" + q.title + "</b>", 20, done ? UI.Mute : UI.Ink, TextAnchor.UpperLeft);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 14; t.resizeTextMaxSize = 20;
                UI.Fill(t.rectTransform, 16, 6, 250, 30);
                var holder = UI.Node("Progress", row.transform);
                UI.Place(holder, new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 10), new Vector2(330, 10));
                var pb = Widgets.Bar(holder, q.goal > 0 ? prog / (float)q.goal : 1f, done ? UI.Green : UI.Gold, 10);
                UI.Fill(pb.transform.parent.GetComponent<RectTransform>());
                var ct = UI.Text(row.transform, prog + " / " + q.goal, 17, UI.Mute, TextAnchor.MiddleLeft);
                UI.Place(ct.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(356, 2), new Vector2(110, 26));
                var pt = UI.Text(row.transform, "+" + q.points + " pts", 19, done ? UI.Green : UI.GoldLight, TextAnchor.MiddleRight, false, FontStyle.Bold);
                UI.Place(pt.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-150, 0), new Vector2(90, 40));
                if (done)
                {
                    var ok = UI.Text(row.transform, "Done", 20, UI.Green, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    UI.Place(ok.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(120, 46));
                }
                else
                {
                    var go = UI.Button(row.transform, "Go", () => { GameRoot.I.CloseModal(); GameRoot.I.Navigate(qq.target); }, BtnStyle.Dark, 20);
                    UI.Place(go.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(120, 46));
                }
            }
        }
    }
}
