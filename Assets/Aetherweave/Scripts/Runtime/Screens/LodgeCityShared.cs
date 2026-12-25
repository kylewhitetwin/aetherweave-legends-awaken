using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// What the 2D city (Lodge2DScreen) borrows from the 3D city, so both agree: where a hero stands right now, and his
    /// invitation outings: which he offers now and why the rest are shut, their scenes, the once-a-day limit, the bond
    /// they give and the answers you chose. The rules are the 3D city's own (LodgeCityInvites.ShowInvites); nothing
    /// here changes them.
    /// </summary>
    public partial class LodgeCityScreen
    {
        /// <summary>Where the hero stands now (3D metres: x east, y up, z north) and the way he faces (degrees, 0 = north).</summary>
        public static void HeroSpotNow(string id, bool night, out Vector3 at, out float face)
        {
            var sp = RoutineSpot(id, night);
            at = sp.at; face = sp.face;
        }

        /// <summary>A line of an invitation scene: who says it (empty for narration), his face, which answer it follows
        /// (0 always, 1 or 2 only after that answer), and the two answers when the line asks you to choose.</summary>
        public class SceneLine { public string who, text; public Emotion mood; public int branch; public string[] options; }

        /// <summary>One outing a hero offers: shut when why isn't empty ("(bond 5)", "(after dark)"...).</summary>
        public class InviteOption { public string outing, name, place, why; public bool seen; public List<SceneLine> lines; }

        /// <summary>The outings this hero offers right now, in the 3D city's order and with its rules.</summary>
        public static List<InviteOption> InviteOptions(string heroId)
        {
            var list = new List<InviteOption>();
            var c = Game.DB.Character(heroId);
            if (c == null || Game.Owned(c.id) == null) return list;
            Dictionary<string, HangLine[]> scenes;
            if (!InviteScenes.TryGetValue(SceneKey(c.id), out scenes) || scenes == null) return list;
            int hour = DateTime.Now.Hour;
            bool dawn = hour >= 5 && hour < 8, night = hour >= 17 || hour < 5;   // dusk counts as after dark, as in the 3D city
            int bond = Game.Owned(c.id).bond;
            foreach (var o in Outings)
            {
                if (!scenes.ContainsKey(o.id)) continue;
                if ((o.id == "bath" || o.id == "room" || o.place == "The Great Bathhouse" || o.place == "Your Room") && IsYounger(c.id)) continue;
                string need = StoryNeed(c.id, o.id);
                string why = need != null && !Game.Save.cleared.Contains(need) ? "(" + NeedLabel(need) + ")"
                    : bond < o.bondNeeded ? "(bond " + o.bondNeeded + ")" : o.nightOnly && !night ? "(after dark)" : o.dayOnly && night ? "(in daylight)" : o.dawnOnly && !dawn ? "(at dawn)" : "";
                var lines = scenes[o.id];
                if (o.id == "bram_yard") { HangLine[] v; if (scenes.TryGetValue("bram_yard#" + SceneChoice("bram", "room"), out v)) lines = v; }
                var opt = new InviteOption { outing = o.id, name = o.name, place = o.place, why = why, seen = SceneSeen(c.id, o.id), lines = new List<SceneLine>() };
                foreach (var l in lines) opt.lines.Add(new SceneLine { who = l.who, text = l.text, mood = l.mood, branch = l.branch, options = l.options });
                list.Add(opt);
            }
            return list;
        }

        // ---------- scenes watched (owner, 25 Dec): a tick on outings you've seen, and "Scenes watched" in the Lodge panel ----------

        static string SeenKey(string heroId, string outing) { return SceneKey(heroId) + ":" + outing; }

        /// <summary>Records that an outing's scene was watched to the end (both cities call this).</summary>
        public static void MarkSceneSeen(string heroId, string outing)
        {
            if (string.IsNullOrEmpty(heroId) || string.IsNullOrEmpty(outing)) return;
            if (Game.Save.seenScenes == null) Game.Save.seenScenes = new List<string>();
            var k = SeenKey(heroId, outing);
            if (!Game.Save.seenScenes.Contains(k)) { Game.Save.seenScenes.Add(k); Game.Commit(); }
        }

        public static bool SceneSeen(string heroId, string outing)
        {
            return Game.Save.seenScenes != null && Game.Save.seenScenes.Contains(SeenKey(heroId, outing));
        }

        /// <summary>One of a hero's outing scenes, for the Scenes watched list.</summary>
        public class SceneEntry { public string outing, name, place; public bool seen; }

        /// <summary>Every outing scene this hero has, whatever his bond or the hour (the bathhouse and your room never for
        /// a hero under 18), each marked seen or not.</summary>
        public static List<SceneEntry> AllScenes(string heroId)
        {
            var list = new List<SceneEntry>();
            Dictionary<string, HangLine[]> scenes;
            if (string.IsNullOrEmpty(heroId) || !InviteScenes.TryGetValue(SceneKey(heroId), out scenes) || scenes == null) return list;
            foreach (var o in Outings)
            {
                if (!scenes.ContainsKey(o.id)) continue;
                if ((o.id == "bath" || o.id == "room" || o.place == "The Great Bathhouse" || o.place == "Your Room") && IsYounger(heroId)) continue;
                list.Add(new SceneEntry { outing = o.id, name = o.name, place = o.place, seen = SceneSeen(heroId, o.id) });
            }
            return list;
        }

        /// <summary>True when today's invitation is spent (the same limit in both cities).</summary>
        public static bool InviteSpentToday { get { return InvitedToday; } }
        public static void SpendInvite(string heroId) { PlayerPrefs.SetString(InviteKey, heroId); PlayerPrefs.Save(); }
        public static int InviteBondGain { get { return InviteBond; } }
        public static void SaveSceneChoice(string hero, string outing, int n, int pick) { RememberChoice(hero, outing, n, pick); }
    }
}
