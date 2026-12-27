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
        /// (0 always, 1 or 2 only after that answer), and the two answers when the line asks you to choose. guest: someone other
        /// than the scene's hero says it: who is that hero's id (empty for someone who isn't a hero), name the name to show
        /// (GuestName), face from GuestFace. Narration has neither who nor name.</summary>
        public class SceneLine { public string who, text, name; public Emotion mood; public int branch; public string[] options; public bool guest; }

        /// <summary>One outing a hero offers: shut when why isn't empty ("(bond 5)", "(after dark)"...).
        /// dawn/day/dusk/night: the scene is set then (its backdrop follows; with the 3D city off it can be played at any hour).</summary>
        public class InviteOption { public string outing, name, place, why; public bool seen; public List<SceneLine> lines; public bool dawn, day, dusk, night;
            /// <summary>In Act 2: a city scene remembered (it plays in its city place), or the camp's version of a scene (CampScenes).</summary>
            public bool flashback, camp;
            /// <summary>The time of day the scene is set at, or Any.</summary>
            public HearthPlaces.Time Time { get { return dawn ? HearthPlaces.Time.Dawn : day ? HearthPlaces.Time.Day : dusk ? HearthPlaces.Time.Dusk : night ? HearthPlaces.Time.Night : HearthPlaces.Time.Any; } } }

        /// <summary>The outings this hero offers right now, in the 3D city's order and with its rules (story lock, bond, hidden
        /// follow-ups). Routines and hours are dropped with the 3D city (the Hearth plan, step 2: every scene is open any time,
        /// except for its story lock). In Act 2 (Hearth.Act2) a scene moves to the camp when it has a camp version; any other city
        /// scene is a flashback, except those that only open in Act 2 (they can't be memories of Act 1; the scene sort places them).
        /// withLines false leaves out the scenes' text (the Hearth asks about every hero at once).</summary>
        public static List<InviteOption> InviteOptions(string heroId, bool withLines = true)
        {
            var list = new List<InviteOption>();
            var c = Game.DB.Character(heroId);
            if (c == null || Game.Owned(c.id) == null) return list;
            Dictionary<string, HangLine[]> scenes;
            if (!InviteScenes.TryGetValue(SceneKey(c.id), out scenes) || scenes == null) return list;
            int hour = DateTime.Now.Hour;
            bool dawn = hour >= 5 && hour < 8, dusk = hour >= 17 && hour < 20, night = hour >= 17 || hour < 5;   // dusk counts as after dark, as in the 3D city
            bool hours = Hearth.Lodge3DEnabled, act2 = Hearth.Act2;
            int bond = Game.Owned(c.id).bond;
            foreach (var o in Outings)
            {
                if (!scenes.ContainsKey(o.id)) continue;
                if ((o.id == "bath" || o.id == "room" || o.place == "The Great Bathhouse" || o.place == "Your Room") && IsYounger(c.id)) continue;
                if (OutingHidden(o.id) && !TestMode.On) continue;   // TEST MODE (remove before release): both versions of a final scene show
                string need = StoryNeed(c.id, o.id);
                string why = need != null && !Game.Save.cleared.Contains(need) ? "(" + NeedLabel(need) + ")"
                    : bond < o.bondNeeded ? "(bond " + o.bondNeeded + ")" : !hours ? "" : o.nightOnly && !night ? "(after dark)" : o.dayOnly && night ? "(in daylight)" : o.dawnOnly && !dawn ? "(at dawn)" : o.duskOnly && !dusk ? "(at sundown)" : "";
                if (TestMode.On) why = "";   // TEST MODE (remove before release): bond, story and hour don't shut an outing
                var lines = scenes[o.id];
                if (o.id == "bram_yard") { HangLine[] v; if (scenes.TryGetValue("bram_yard#" + SceneChoice("bram", "room"), out v)) lines = v; }
                var opt = new InviteOption { outing = o.id, name = o.name + TestVersion(o.id), place = o.place, why = why, seen = SceneSeen(c.id, o.id), lines = new List<SceneLine>(),
                                           dawn = o.dawnOnly, day = o.dayOnly, dusk = o.duskOnly, night = o.nightOnly };
                // where it plays in Act 2 (step 8, CampScenes): at the camp, or in the city as a flashback
                string campPlace, campName;
                if ((act2 || TestMode.On && CampScenes.Always(SceneKey(c.id), o.id)) && CampScenes.Of(SceneKey(c.id), o.id, out campPlace, out campName)) { opt.camp = true; opt.place = campPlace; opt.name = campName + TestVersion(o.id); }
                else opt.flashback = act2 && !AfterAct2(need);
                bool feast = FeastDone;
                if (withLines) foreach (var l in lines)
                {
                    if (l.feast && !feast) continue;   // "F>" lines wait for the Tlaxcatlan feast
                    opt.lines.Add(new SceneLine { who = l.who, text = opt.camp ? CampScenes.Line(SceneKey(c.id), o.id, l.text) : l.text, mood = l.mood, branch = l.branch, options = l.options, guest = l.guest, name = l.guest ? GuestName(l.who, l.name) : null });
                }
                list.Add(opt);
            }
            return list;
        }

        /// <summary>Waits for the end of Act 2 (Aurelian's coronation scene): the city is home again by then, so it's no flashback.</summary>
        static bool AfterAct2(string need)
        {
            return need != null && (need == "" || (Game.DB != null && need == Game.DB.act2EndsAfter));
        }

        /// <summary>The name a guest of a scene shows: a non-hero's own name, else the hero's short name (griff shows Nsaku),
        /// else his id when the game doesn't have him.</summary>
        public static string GuestName(string heroId, string name)
        {
            if (!string.IsNullOrEmpty(name)) return name;
            var c = !string.IsNullOrEmpty(heroId) && Game.DB != null ? Game.DB.Character(heroId) : null;
            return c != null ? c.ShortName : heroId ?? "";
        }

        /// <summary>A guest's face for the talk box: a hero's expression (else his portrait), owned or not; for someone who isn't a
        /// hero, their bust in Resources/Story/Cast (&lt;name&gt;_&lt;emotion&gt;.png, as in story scenes: "Bram's Ma" is brams_ma).
        /// Null when there's none: the line shows with no face.</summary>
        public static Sprite GuestFace(string heroId, string name, Emotion mood)
        {
            if (!string.IsNullOrEmpty(heroId))
            {
                var c = Game.DB != null ? Game.DB.Character(heroId) : null;
                if (c == null) return null;
                var own = Game.Owned(c.id);
                return c.Expression(mood) ?? c.GetPortrait(own != null ? own.costume : 0);
            }
            return string.IsNullOrEmpty(name) ? null : StoryPlayer.NpcArt(StoryPlayer.NpcKey(name), mood, false) ?? Camp.Face(name);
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

        /// <summary>Whether this hero has a scene for an outing (Keepsakes and the tests).</summary>
        public static bool HasScene(string heroId, string outing)
        {
            Dictionary<string, HangLine[]> scenes;
            return !string.IsNullOrEmpty(heroId) && InviteScenes.TryGetValue(SceneKey(heroId), out scenes) && scenes != null && scenes.ContainsKey(outing);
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
                if (OutingHidden(o.id) && !SceneSeen(heroId, o.id)) continue;   // a follow-up not opened yet (one already watched stays listed)
                list.Add(new SceneEntry { outing = o.id, name = o.name, place = o.place, seen = SceneSeen(heroId, o.id) });
            }
            return list;
        }

        /// <summary>The Hearth's townsperson (step 3): one of the city's shopkeepers and neighbours with a bit of news, a new one each
        /// day. Their own approved lines, only those that make sense away from their shops.</summary>
        public static bool TownNews(int roll, out Citizens.Type who, out string title, out string line)
        {
            var pick = TownNewsLines[roll % TownNewsLines.Length];
            var cut = pick.Split('#');
            var k = TownKeepers[cut[0]];
            who = Citizens.Get(k.citizen); title = k.title; line = k.day[int.Parse(cut[1])];
            return who != null;
        }

        public static int TownNewsCount { get { return TownNewsLines.Length; } }

        static string[] TownNewsLines { get { return new[] { "town_tortilla#1", "town_farmhome#0", "town_farmhome#1", "town_cacao#0", "town_cacao#1", "town_drummer#0", "town_drummer#1",
            "town_kites#0", "town_kites#1", "town_herbs#0", "town_herbs#1", "town_bathkeeper#0", "town_bathkeeper#1" }; } }

        /// <summary>Every place an outing happens at (each once), for the Hearth's backdrops (HearthScene) and the tests.</summary>
        public static List<string> AllOutingPlaces()
        {
            var list = new List<string>();
            foreach (var o in Outings) if (!list.Contains(o.place)) list.Add(o.place);
            return list;
        }

        /// <summary>True when today's invitation is spent (the same limit in both cities).</summary>
        public static bool InviteSpentToday { get { return InvitedToday; } }
        public static void SpendInvite(string heroId) { PlayerPrefs.SetString(InviteKey, heroId); PlayerPrefs.Save(); }
        public static int InviteBondGain { get { return InviteBond; } }
        public static void SaveSceneChoice(string hero, string outing, int n, int pick) { RememberChoice(hero, outing, n, pick); }
    }
}
