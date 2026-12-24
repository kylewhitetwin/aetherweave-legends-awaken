using System;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Daily Missions as a dropdown beside the home screen's Missions button: today's three missions with their
    /// progress bar, gem reward and Claim / Go / Done. Tapping outside closes it.
    /// </summary>
    public static class DailyMissionsUI
    {
        const float Width = 660f;

        /// <summary>Opens the dropdown to the right of the anchor. onChange runs after a claim (to refresh red dots).</summary>
        public static void Show(RectTransform anchor, Action onChange)
        {
            var root = GameRoot.I.Popup();
            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners); // 0 bottom-left, 2 top-right
            Vector2 bl, tr;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(null, corners[0]), null, out bl);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(null, corners[2]), null, out tr);
            var half = root.rect.size * 0.5f;

            var list = DailyMissions.All;
            float height = 96f + list.Count * 96f;
            var panel = UI.Panel(root, new Color32(33, 27, 23, 252));
            UI.Outline(panel, UI.Gold, 2);
            var prt = panel.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0, 1);
            prt.sizeDelta = new Vector2(Width, height);
            float x = Mathf.Min(tr.x + 14f, half.x - 12f - Width);
            float y = Mathf.Clamp(tr.y, -half.y + 12f + height, half.y - 12f);
            prt.anchoredPosition = new Vector2(x, y);
            // a small notch pointing back at the button
            var notch = UI.Image(root, UI.Gold, UI.Diamond, "Notch");
            notch.raycastTarget = false;
            UI.Place(notch.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x - 2f, (bl.y + tr.y) * 0.5f), new Vector2(18, 18));

            UI.VLayout(panel, 8, 16);
            var head = Widgets.Row(panel.transform, 56, 12);
            var ht = UI.Text(head, "Daily Missions", 32, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Size(ht, 320, 56);
            var sp = UI.Node("Spacer", head); UI.Size(sp, -1, -1, 1);
            var rs = UI.Text(head, "Resets in " + DailyMissions.ResetsIn, 20, UI.Mute, TextAnchor.MiddleRight); UI.Size(rs, 260, 56);

            foreach (var m in list)
            {
                var mm = m;
                var row = UI.Image(panel.transform, new Color(0.12f, 0.1f, 0.085f, 0.95f), UI.RoundedSmall, "Mission_" + m.id);
                UI.Size(row, -1, 88);
                UI.Trim(row, UI.SandstoneDark);
                var icon = m.id == "login" ? Game.DB.MenuIcon("login") : m.id == "wins" ? UI.StatAtk : UI.StaminaIcon;
                var ic = UI.Image(row.transform, Color.white, icon != null ? icon : UI.Diamond, "Icon"); ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(52, 52));
                int prog = DailyMissions.Progress(m);
                // columns across the 628-wide row: icon | title over progress bar (82-350) | reward and count (362-456) | button (464-614)
                var t = UI.Text(row.transform, "<b>" + m.title + "</b>", 24, UI.Ink, TextAnchor.UpperLeft);
                UI.Fill(t.rectTransform, 82, 12, 278, 40);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 14; t.resizeTextMaxSize = t.fontSize;
                var holder = UI.Node("Progress", row.transform);
                UI.Place(holder, new Vector2(0, 0), new Vector2(0, 0), new Vector2(82, 20), new Vector2(262, 10));
                var bar = Widgets.Bar(holder, m.goal > 0 ? prog / (float)m.goal : 0f, UI.Gold, 10);
                UI.Fill(bar.transform.parent.GetComponent<RectTransform>());
                var gi = UI.Image(row.transform, Color.white, UI.GemIcon != null ? UI.GemIcon : UI.Diamond, "Gem"); gi.preserveAspect = true;
                UI.Place(gi.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(362, -14), new Vector2(30, 30));
                var gt = UI.Text(row.transform, "×" + DailyMissions.Reward, 20, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Place(gt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(396, -14), new Vector2(64, 30));
                var ct = UI.Text(row.transform, prog + " / " + m.goal, 18, UI.Mute, TextAnchor.MiddleLeft);
                UI.Place(ct.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(362, 10), new Vector2(94, 26));
                Button b;
                if (DailyMissions.Claimed(m)) { b = UI.Button(row.transform, "Done", null, BtnStyle.Dark, 22); b.interactable = false; if (UI.CtlCheck != null) UI.IconLabel(b, UI.CtlCheck, 28); }
                else if (DailyMissions.Done(m)) b = UI.Button(row.transform, "Claim", () =>
                {
                    if (!DailyMissions.Claim(mm)) return;
                    AudioManager.I.Sfx("coin");
                    GameRoot.I.Toast("+" + DailyMissions.Reward + " Aether Gems");
                    GameRoot.I.RefreshTopBar();
                    GameRoot.I.CloseModal();
                    if (onChange != null) onChange();
                    Show(anchor, onChange);   // reopen with the mission marked Done
                }, BtnStyle.Free, 24);
                else b = UI.Button(row.transform, "Go", () => { GameRoot.I.CloseModal(); GameRoot.I.Navigate(mm.target); }, BtnStyle.Dark, 24);
                UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(150, 58));
            }

            panel.transform.localScale = new Vector3(1f, 0.85f, 1f);
            UI.Tween(0.14f, k => { if (panel != null) panel.transform.localScale = new Vector3(1f, Mathf.Lerp(0.85f, 1f, k), 1f); });
        }
            /// <summary>Today's missions as rows (the Codex's Missions tab): Claim reopens the window through reopen.</summary>
        public static void Body(Transform parent, Action reopen)
        {
            var list = DailyMissions.All;
            var head = Widgets.Row(parent, 44, 12);
            var sp0 = UI.Node("Spacer", head); UI.Size(sp0, -1, -1, 1);
            var rs = UI.Text(head, "Resets in " + DailyMissions.ResetsIn, 22, UI.Mute, TextAnchor.MiddleRight); UI.Size(rs, 320, 44);
            foreach (var m in list)
            {
                var mm = m;
                var row = UI.Image(parent, new Color(0.12f, 0.1f, 0.085f, 0.95f), UI.RoundedSmall, "Mission_" + m.id);
                UI.Size(row, -1, 88);
                UI.Trim(row, UI.SandstoneDark);
                var icon = m.id == "login" ? Game.DB.MenuIcon("login") : m.id == "wins" ? UI.StatAtk : UI.StaminaIcon;
                var ic = UI.Image(row.transform, Color.white, icon != null ? icon : UI.Diamond, "Icon"); ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(52, 52));
                int prog = DailyMissions.Progress(m);
                // columns across the 628-wide row: icon | title over progress bar (82-350) | reward and count (362-456) | button (464-614)
                var t = UI.Text(row.transform, "<b>" + m.title + "</b>", 24, UI.Ink, TextAnchor.UpperLeft);
                UI.Fill(t.rectTransform, 82, 12, 278, 40);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 14; t.resizeTextMaxSize = t.fontSize;
                var holder = UI.Node("Progress", row.transform);
                UI.Place(holder, new Vector2(0, 0), new Vector2(0, 0), new Vector2(82, 20), new Vector2(262, 10));
                var bar = Widgets.Bar(holder, m.goal > 0 ? prog / (float)m.goal : 0f, UI.Gold, 10);
                UI.Fill(bar.transform.parent.GetComponent<RectTransform>());
                var gi = UI.Image(row.transform, Color.white, UI.GemIcon != null ? UI.GemIcon : UI.Diamond, "Gem"); gi.preserveAspect = true;
                UI.Place(gi.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(362, -14), new Vector2(30, 30));
                var gt = UI.Text(row.transform, "×" + DailyMissions.Reward, 20, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Place(gt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(396, -14), new Vector2(64, 30));
                var ct = UI.Text(row.transform, prog + " / " + m.goal, 18, UI.Mute, TextAnchor.MiddleLeft);
                UI.Place(ct.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(362, 10), new Vector2(94, 26));
                Button b;
                if (DailyMissions.Claimed(m)) { b = UI.Button(row.transform, "Done", null, BtnStyle.Dark, 22); b.interactable = false; if (UI.CtlCheck != null) UI.IconLabel(b, UI.CtlCheck, 28); }
                else if (DailyMissions.Done(m)) b = UI.Button(row.transform, "Claim", () =>
                {
                    if (!DailyMissions.Claim(mm)) return;
                    AudioManager.I.Sfx("coin");
                    GameRoot.I.Toast("+" + DailyMissions.Reward + " Aether Gems");
                    GameRoot.I.RefreshTopBar();
                    GameRoot.I.CloseModal();
                    if (reopen != null) reopen();   // reopen with the mission marked Done
                }, BtnStyle.Free, 24);
                else b = UI.Button(row.transform, "Go", () => { GameRoot.I.CloseModal(); GameRoot.I.Navigate(mm.target); }, BtnStyle.Dark, 24);
                UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(150, 58));
            }

        }
    }
}
