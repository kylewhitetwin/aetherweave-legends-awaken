using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The Codex (owner, 23 Dec: "combine login, mission, and path all to the same menu"; named Codex for the painted
    /// Aztec books of records and calendars): one window from the home banner with four tabs, Missions (Daily
    /// Missions), Weekly (Weekly Quests, owner 23 Dec), Login (the calendar) and Path (the Weaver's Path, only while it runs). It opens on the tab with
    /// something to claim; each tab wears its own red dot. The daily login still pops up by itself on the day's first visit.
    /// </summary>
    public static class CodexUI
    {
        public enum Tab { Missions, Login, Path, Weekly }

        [AutoStaticsCleanup] static int last = -1;

        static bool MissionsOpen { get { return Unlocks.Has(Feature.Events); } }
        static bool PathDot { get { return WeaversPath.Available && WeaversPath.Claimable() > 0; } }
        static bool MissionsDot { get { return MissionsOpen && DailyMissions.Claimable > 0; } }
        static bool WeeklyDot { get { return MissionsOpen && WeeklyQuests.Claimable > 0; } }

        /// <summary>Anything to claim in the Codex (the banner charm's red gem).</summary>
        public static bool AnyDot { get { return PathDot || MissionsDot || WeeklyDot; } }

        /// <summary>The tab worth opening: Path with a claim, then Missions with a claim, then the last one used.</summary>
        static Tab Best()
        {
            if (PathDot) return Tab.Path;
            if (MissionsDot) return Tab.Missions;
            if (WeeklyDot) return Tab.Weekly;
            if (last >= 0 && (last != (int)Tab.Path || WeaversPath.Available) && (last != (int)Tab.Missions || MissionsOpen) && (last != (int)Tab.Weekly || MissionsOpen)) return (Tab)last;
            return MissionsOpen ? Tab.Missions : WeaversPath.Available ? Tab.Path : Tab.Login;
        }

        public static void Show() { Show(Best()); }

        public static void Show(Tab tab)
        {
            if (tab == Tab.Path && !WeaversPath.Available) tab = Tab.Missions;
            if (tab == Tab.Weekly && !MissionsOpen) tab = Tab.Missions;
            if (tab == Tab.Missions && !MissionsOpen) tab = WeaversPath.Available ? Tab.Path : Tab.Login;
            last = (int)tab;

            var m = GameRoot.I.Modal(1500);
            GameRoot.ModalTitle(m, "Codex");
            var x = UI.Button(m, "X", Close, BtnStyle.Dark, 30);
            x.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UI.Place((RectTransform)x.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -28), new Vector2(74, 74));

            // the tabs
            var tabs = Widgets.Row(m, 70, 12);
            TabButton(tabs, "Missions", Tab.Missions, tab, MissionsDot, !MissionsOpen);
            TabButton(tabs, "Weekly", Tab.Weekly, tab, WeeklyDot, !MissionsOpen);
            TabButton(tabs, "Login", Tab.Login, tab, false, false);
            if (WeaversPath.Available) TabButton(tabs, "Weaver's Path", Tab.Path, tab, PathDot, false);

            switch (tab)
            {
                case Tab.Missions:
                    DailyMissionsUI.Body(m, () => Show(Tab.Missions));
                    var br = GameRoot.ButtonRow(m);
                    UI.Size(UI.Button(br, "Close", Close, BtnStyle.Dark, 24), 200, 60);
                    break;
                case Tab.Weekly:
                    WeeklyQuestsUI.Body(m, () => Show(Tab.Weekly));
                    var brw = GameRoot.ButtonRow(m);
                    UI.Size(UI.Button(brw, "Close", Close, BtnStyle.Dark, 24), 200, 60);
                    break;
                case Tab.Login:
                    HomeScreen.LoginBody(m, Game.Save.loginDay, false);
                    var br2 = GameRoot.ButtonRow(m);
                    UI.Size(UI.Button(br2, "Close", Close, BtnStyle.Dark, 24), 200, 60);
                    break;
                default:
                    WeaversPathUI.Body(m, () => Show(Tab.Path));   // its own Claim all and Close row
                    break;
            }
        }

        static void Close() { GameRoot.I.CloseModal(); GameRoot.I.RefreshScreen(); }   // the banner's gems catch up

        static void TabButton(Transform row, string label, Tab t, Tab current, bool dot, bool locked)
        {
            var b = UI.Button(row, label, () =>
            {
                if (t == current) return;
                if (locked)
                {
                    AudioManager.I.Sfx("debuff");
                    var r = Unlocks.Of(Feature.Events);
                    GameRoot.I.Toast(r != null ? "Clear stage " + r.stage + " to unlock Daily Missions" : "Locked");
                    return;
                }
                AudioManager.I.Sfx("blip");
                GameRoot.I.CloseModal();
                Show(t);
            }, t == current ? BtnStyle.Gold : BtnStyle.Dark, 26);
            UI.Size(b, t == Tab.Path ? 300 : 240, 64);
            if (locked) Unlocks.Badge(b, Feature.Events, 26);
            if (dot) Relic.GemDot(b.transform);
        }
    }
}
