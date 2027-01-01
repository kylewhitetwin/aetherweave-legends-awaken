using System;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Today's three missions as rows (the Codex's Missions tab): what to do, its progress, the gems and beans, and Claim / Go / Done.</summary>
    public static class DailyMissionsUI
    {
        /// <summary>Claim reopens the window through reopen.</summary>
        public static void Body(Transform parent, Action reopen)
        {
            UI.Size(UI.Text(parent, (DailyMissions.Beans < Game.DB.battle.missionBeans ? "Beans grow with each chapter you reach  ·  " : "") + "Resets in " + DailyMissions.ResetsIn, 24, UI.Mute, TextAnchor.MiddleRight), -1, 44);
            foreach (var m in DailyMissions.All)
            {
                var mm = m;
                var row = UI.Image(parent, new Color(0.12f, 0.1f, 0.085f, 0.95f), UI.RoundedSmall, "Mission_" + m.id);
                UI.Size(row, -1, 148);
                UI.Trim(row, UI.SandstoneDark);
                var icon = m.id == "login" ? Game.DB.MenuIcon("login") : m.id == "wins" ? UI.StatAtk : m.target == ScreenId.Events ? UI.StaminaIcon : UI.StarFilled;
                var ic = UI.Image(row.transform, Color.white, icon != null ? icon : UI.Diamond, "Icon"); ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(92, 92));
                int prog = DailyMissions.Progress(m);
                // icon | title over its bar and count | gems over beans | button
                var t = UI.Text(row.transform, "<b>" + m.title + "</b>", 34, UI.Ink, TextAnchor.LowerLeft);
                UI.Fill(t.rectTransform, 144, 20, 480, 72);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 20; t.resizeTextMaxSize = 34;
                var holder = UI.Node("Progress", row.transform);
                holder.anchorMin = new Vector2(0, 0); holder.anchorMax = new Vector2(1, 0); holder.pivot = new Vector2(0, 0);
                holder.offsetMin = new Vector2(144, 38); holder.offsetMax = new Vector2(-640, 54);
                var bar = Widgets.Bar(holder, m.goal > 0 ? prog / (float)m.goal : 0f, UI.Gold, 16);
                UI.Fill(bar.transform.parent.GetComponent<RectTransform>());
                var ct = UI.Text(row.transform, prog + " / " + m.goal, 26, UI.Mute, TextAnchor.MiddleLeft);
                UI.Place(ct.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-476, 26), new Vector2(140, 40));
                var gi = UI.Image(row.transform, Color.white, UI.GemIcon != null ? UI.GemIcon : UI.Diamond, "Gem"); gi.preserveAspect = true;
                UI.Place(gi.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-392, 30), new Vector2(50, 50));
                var gt = UI.Text(row.transform, "×" + DailyMissions.Reward, 32, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Place(gt.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-262, 30), new Vector2(122, 50));
                var bi = UI.Image(row.transform, Color.white, UI.GoldIcon != null ? UI.GoldIcon : UI.Diamond, "Beans"); bi.preserveAspect = true;
                UI.Place(bi.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-392, -30), new Vector2(50, 50));
                var bt = UI.Text(row.transform, "×" + DailyMissions.Beans.ToString("N0"), 32, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Place(bt.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-262, -30), new Vector2(122, 50));
                bt.resizeTextForBestFit = true; bt.resizeTextMinSize = 20; bt.resizeTextMaxSize = 32;
                Button b;
                if (DailyMissions.Claimed(m)) { b = UI.Button(row.transform, "Done", null, BtnStyle.Dark, 30); b.interactable = false; if (UI.CtlCheck != null) UI.IconLabel(b, UI.CtlCheck, 46); }
                else if (DailyMissions.Done(m)) b = UI.Button(row.transform, "Claim", () =>
                {
                    int beans = DailyMissions.Beans;
                    if (!DailyMissions.Claim(mm)) return;
                    AudioManager.I.Sfx("coin");
                    GameRoot.I.Toast("+" + DailyMissions.Reward + " Aether Gems  ·  +" + beans.ToString("N0") + " beans");
                    GameRoot.I.RefreshTopBar();
                    GameRoot.I.CloseModal();
                    if (reopen != null) reopen();   // reopen with the mission marked Done
                }, BtnStyle.Free, 32);
                else b = UI.Button(row.transform, "Go", () => { GameRoot.I.CloseModal(); GameRoot.I.Navigate(mm.target); }, BtnStyle.Dark, 32);
                UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(230, 108));
            }
        }
    }
}
