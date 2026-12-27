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

            var m = GameRoot.I.Modal(1600);
            GameRoot.ModalTitle(m, "Codex");
            var x = UI.Button(m, "X", Close, BtnStyle.Dark, 36);
            x.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UI.Place((RectTransform)x.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(104, 104));

            // the tabs
            var tabs = Widgets.Row(m, 100, 12);
            TabButton(tabs, "Missions", Tab.Missions, tab, MissionsDot, !MissionsOpen);
            TabButton(tabs, "Weekly", Tab.Weekly, tab, WeeklyDot, !MissionsOpen);
            TabButton(tabs, "Login", Tab.Login, tab, false, false);
            if (WeaversPath.Available) TabButton(tabs, "Weaver's Path", Tab.Path, tab, PathDot, false);

            if (tab == Tab.Path)
            {
                var gap = UI.Node("Gap", tabs); UI.Size(gap, -1, -1, 1);
                WeaversPathUI.Buttons(tabs, () => Show(Tab.Path));
            }

            // owner, 23 Dec ("make the codex pages all fit well in one menu"): every tab shows in the same fixed-height page,
            // scrolling with a bar when it holds more, so the window keeps one size whichever tab is open
            var area = UI.Node("Page", m);
            UI.Size(area, -1, PageH);
            var page = UI.Scroll(area, 10, 4);
            UI.AddScrollBar(page);
            switch (tab)
            {
                case Tab.Missions:
                    DailyMissionsUI.Body(page, () => Show(Tab.Missions));
                    break;
                case Tab.Weekly:
                    WeeklyQuestsUI.Body(page, () => Show(Tab.Weekly));
                    break;
                case Tab.Login:
                    HomeScreen.LoginBody(page, Game.Save.loginDay, false);
                    break;
                default:
                    WeaversPathUI.Body(page, () => Show(Tab.Path), false);   // its Claim all sits beside the tabs
                    break;
            }
        }

        const float PageH = 730f;   // the X closes it, so the page has the rest of a phone's height (Kyle, 27 Dec)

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
            }, t == current ? BtnStyle.Gold : BtnStyle.Dark, 30);
            UI.Size(b, t == Tab.Path ? 330 : 250, 100);
            if (locked) Unlocks.Badge(b, Feature.Events, 26);
            if (dot) Relic.GemDot(b.transform);
        }
    }
}
