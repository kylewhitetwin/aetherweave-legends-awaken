using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// The Hearth's places (owner, 26 Dec 2026: "The Hearth plan", step 2): the Act 1 set (the city) and the Act 2 set (the
    /// exile camp), each with its painted background, the times of day Muse paints it at, and the campaign background that
    /// stands in until the painting arrives. The file names and times are the plan's "Backgrounds for Muse" list.
    ///
    /// Paintings are Resources/Hearth/bg_&lt;name&gt;.jpg (Muse's PNGs saved as high-quality JPEGs to keep the project small). 75 are
    /// in: twelve of Muse's first 86 looked too much like others (owner, 26 Dec), so a few places share one or use a campaign
    /// background (Your Room, the homes of Mapach and Nsaku, Reyn's camp, Renzo's clinic). The first time listed for a place is the plain file
    /// (bg_tavern by day, bg_lookout by night); the others add their time (bg_tavern_night, bg_reeds_dusk). Light() tints a
    /// painting toward an hour it wasn't painted at.
    /// They are loaded by name when a scene opens, not held by the database, so 72 big paintings never sit in memory.
    ///
    /// In Act 2 a city scene plays as a flashback in its city place; some play at the camp instead (CampScenes).
    /// </summary>
    public static class HearthPlaces
    {
        public enum Time { Any, Dawn, Day, Dusk, Night }

        public class Place
        {
            /// <summary>The name players see, and an outing's place.</summary>
            public string name;
            /// <summary>The painting: Resources/Hearth/bg_&lt;art&gt;.</summary>
            public string art;
            /// <summary>The times it is painted at; the first is the plain file.</summary>
            public Time[] times;
            /// <summary>The campaign background that stands in for it, and whether it is indoors (the hour doesn't change it then).</summary>
            public string standIn; public bool indoor;
            /// <summary>Part of the Act 2 camp (else the Act 1 city).</summary>
            public bool camp;
        }

        static readonly Time[] AtDay = { Time.Day }, AtDawn = { Time.Dawn }, AtDusk = { Time.Dusk }, AtNight = { Time.Night },
            DayNight = { Time.Day, Time.Night }, NightDay = { Time.Night, Time.Day }, DayDusk = { Time.Day, Time.Dusk }, DawnDay = { Time.Dawn, Time.Day };

        static readonly Dictionary<string, Place> all = Build();

        static void Add(Dictionary<string, Place> d, string name, string art, Time[] times, string standIn, bool indoor = false, bool camp = false)
        {
            d.Add(name, new Place { name = name, art = art, times = times, standIn = standIn, indoor = indoor, camp = camp });
        }

        static Dictionary<string, Place> Build()
        {
            var d = new Dictionary<string, Place>();
            // ---- Act 1: the city's shared places ----
            Add(d, "The Tavern", "tavern", DayNight, "home", true);
            Add(d, "Chinampa Fields", "chinampas", AtDay, "sky");
            Add(d, "The Reed Shallows", "reeds", DayDusk, "sky");
            Add(d, "The Canals", "canals", AtDay, "sky");       // where you fish (Fishing); the lake is the Reed Shallows' painting
            Add(d, "The Seaside", "seaside", DayDusk, "sky");   // a stand-in until Muse paints it
            Add(d, "The Lakeshore Reeds", "reeds", DayDusk, "sky");
            Add(d, "The Racing Reach", "reeds", DayDusk, "sky");
            Add(d, "The Great Ball Court", "ballcourt", AtDay, "festival");
            Add(d, "Gatehouse Lookout", "lookout", AtNight, "night");
            Add(d, "The Star Platform", "lookout", AtNight, "night");
            Add(d, "The Tavern Roof", "lookout", AtNight, "night");
            Add(d, "The Palace Roof", "lookout", AtNight, "sky");
            Add(d, "Bathhouse", "bathhouse", AtDay, "sanctum", true);
            Add(d, "The Great Bathhouse", "bathhouse", AtDay, "sanctum", true);
            Add(d, "Your Room", "palace", NightDay, "palace", true);   // the campaign's bg_palace is its night painting; by day it's Muse's bg_palace_day
            Add(d, "Palace Courtyard", "courtyard", AtDay, "council");
            Add(d, "Palace Garden", "garden", DayNight, "ruins");
            Add(d, "The Night Garden", "garden", DayNight, "camp");
            Add(d, "The Garden at Night", "garden", DayNight, "camp");
            Add(d, "The Palace Kitchens", "kitchens", AtDay, "home", true);
            Add(d, "The Palace Stair", "palace_stair", AtDay, "council");
            Add(d, "The Temple Steps", "temple_steps", DawnDay, "steps");
            Add(d, "The Temple Plaza", "temple_steps", DawnDay, "steps");
            Add(d, "The Festival Steps", "temple_steps", DawnDay, "festival");
            Add(d, "Temple Summit", "temple_summit", DayNight, "steps");
            Add(d, "The Sunstone Ledge", "temple_summit", DayNight, "steps");
            Add(d, "The West Gate", "west_gate", DawnDay, "sky");
            Add(d, "Causeway", "west_gate", DawnDay, "sky");
            Add(d, "The Fishers' Dock", "fishers_dock", AtDawn, "sky");
            Add(d, "The Market Gate", "market_gate", AtDay, "market");
            Add(d, "The Market Rooftops", "market_rooftops", AtDusk, "market");
            Add(d, "The East Ring Market", "market", DayNight, "market");   // the campaign's bg_market and bg_market_eve, reused as they are
            Add(d, "Renzo's Stall", "renzo_stall", AtDawn, "market");
            Add(d, "The Pit", "pit", AtNight, "sanctum", true);
            Add(d, "The School", "school", AtDay, "home", true);
            // ---- Act 1: heroes' own places ----
            Add(d, "The Dawn Mural", "place_nilo", AtDay, "market");
            Add(d, "Kanek's Home", "place_kanek", AtDay, "home", true);
            Add(d, "Mapach's Home", "home", AtNight, "home", true);
            Add(d, "Nsaku's Home", "home", AtNight, "home", true);
            Add(d, "Tochin's Loft", "place_tochin", AtDay, "palace", true);
            Add(d, "Tezca's Room", "place_tezca", AtDay, "palace", true);
            Add(d, "Mazātl's Herb Garden", "place_mazatl", AtDay, "ruins");
            Add(d, "The Drum Loft", "place_tzayul", AtDay, "home", true);
            Add(d, "The Herald's Step", "place_tzayul", AtDay, "steps");
            Add(d, "The Warden's Table", "place_tlachi", AtDay, "home", true);
            Add(d, "Garrick's Forge", "place_garrick", AtDay, "home", true);
            Add(d, "Bram's Training Yard", "place_bram", AtDay, "camp");
            Add(d, "Hildergrant's Parlour", "place_hildergrant", AtDay, "palace", true);
            Add(d, "Bartholomew's Workshop", "place_bartholomew", AtDay, "home", true);
            Add(d, "Mateo's Salle", "place_mateo", AtDay, "council", true);
            Add(d, "Ming's Lantern Workshop", "place_ming", AtDay, "home", true);
            Add(d, "Aurelian's Water Steps", "place_aurelian", AtDay, "sky");
            Add(d, "Caelum's Pavilion", "place_caelum", AtDay, "council", true);
            Add(d, "Vesper's Nook", "place_vesper", AtDay, "home", true);
            Add(d, "Lucien's Moon Terrace", "place_lucien", AtNight, "night");
            Add(d, "Noct's Tower", "place_noct", AtDay, "sanctum", true);
            Add(d, "Lumen's Stage", "place_lumen", AtDay, "council", true);
            Add(d, "Thane's Grove", "place_thane", AtDay, "ruins");
            Add(d, "Huo's Clinic", "place_huo", AtDay, "home", true);
            Add(d, "Suamo's Guest House", "place_suamo", AtDay, "home", true);
            Add(d, "Acoatl's Home", "place_acoatl", AtDay, "home", true);
            Add(d, "Reyn's Camp", "camp", AtNight, "camp");
            Add(d, "Renzo's Clinic", "place_huo", AtDay, "home", true);
            Add(d, "The Carving Yard", "place_carving", AtDay, "council");
            // ---- Act 2: the exile camp ----
            Add(d, "The Camp Kitchen", "camp_kitchen", DayNight, "camp", false, true);
            Add(d, "The River", "river", AtDay, "sky", false, true);
            Add(d, "The Lookout Rock", "lookout_rock", AtNight, "night", false, true);
            Add(d, "The Hot Springs", "hot_springs", AtDay, "ruins", false, true);
            Add(d, "Your Tent", "tent", DayNight, "camp", false, true);
            Add(d, "The Olmec Ruins", "olmec_ruins", AtDay, "ruins", false, true);
            Add(d, "The Ruined Ball Court", "ballcourt_ruins", AtDay, "ruins", false, true);
            // the camp's quarters (step 7). Two share a painting with a place that looks just like them (the cut paintings, HANDOFF.md)
            Add(d, "The Healers' Tent", "camp_mazatl", AtDay, "camp", false, true);
            Add(d, "The Forge Corner", "quarter_forge", AtDay, "camp", false, true);
            Add(d, "The Scouts' Fire", "camp_reyn", AtDay, "camp", false, true);
            Add(d, "The Training Ground", "quarter_training", AtDay, "camp", false, true);
            Add(d, "The Herb Rows", "quarter_herbs", AtDay, "camp", false, true);
            Add(d, "The Elders' Shelter", "quarter_elders", AtDay, "camp", false, true);
            Add(d, "The Artists' Circle", "quarter_artists", AtDay, "camp", false, true);
            // the main characters' own places; no scenes are set there until the Act 2 story is written
            Add(d, "Tezca's Place", "camp_tezca", AtDay, "camp", false, true);
            Add(d, "Tlachi's Place", "camp_tlachi", AtDay, "camp", false, true);
            Add(d, "Ollin's Stores", "camp_ollin", AtDay, "camp", false, true);
            return d;
        }

        /// <summary>Where each hero is at home, for his room (Kyle, 29 Dec): his own place, else the shared one he likes best
        /// (HeroProfiles).</summary>
        static readonly Dictionary<string, string> homes = new Dictionary<string, string>
        {
            { "tezca", "Tezca's Room" }, { "tezca_prince", "Tezca's Room" }, { "hildergrant", "Hildergrant's Parlour" }, { "bartholomew", "Bartholomew's Workshop" },
            { "caelum", "Caelum's Pavilion" }, { "aurelian", "Aurelian's Water Steps" }, { "vesper", "Vesper's Nook" }, { "kael", "Mateo's Salle" },
            { "brannoc", "Suamo's Guest House" }, { "rowan", "Mazātl's Herb Garden" }, { "marrek", "Kanek's Home" }, { "lucien", "Lucien's Moon Terrace" },
            { "noct", "Noct's Tower" }, { "thane", "Thane's Grove" }, { "lumen", "Lumen's Stage" }, { "garrick", "Garrick's Forge" }, { "pip", "Tochin's Loft" },
            { "toma", "Ming's Lantern Workshop" }, { "bram", "Bram's Training Yard" }, { "hector", "The Warden's Table" }, { "ozric", "Acoatl's Home" },
            { "corin", "Huo's Clinic" }, { "nilo", "The Dawn Mural" }, { "tzayul", "The Drum Loft" },
            { "elden", "The School" }, { "durgan", "The Carving Yard" }, { "ishan", "The Star Platform" }, { "griff", "The Tavern" }, { "reyn", "Gatehouse Lookout" },
            { "finn", "The Fishers' Dock" }, { "jasper", "The Market Rooftops" }, { "breno", "The Market Rooftops" }, { "kesh", "The Market Gate" },
            { "tavi", "The Palace Stair" }, { "renzo", "Renzo's Stall" }, { "lanu", "The Night Garden" }, { "pizo", "The Reed Shallows" }, { "ari", "The Racing Reach" },
            { "ollin", "The Palace Kitchens" }, { "kemmet", "The Palace Roof" }, { "lin", "The Temple Plaza" }, { "xico", "The Great Ball Court" },
            { "cuica", "The Festival Steps" }, { "kusi", "The West Gate" },
        };

        /// <summary>The name of a hero's place, or null.</summary>
        public static string HomeOf(string heroId) { string p; return heroId != null && homes.TryGetValue(heroId, out p) ? p : null; }

        /// <summary>The same for any form of a hero: a later form with a place in the camp stands there, the others where the card does.</summary>
        public static string HomeOf(CharacterData c)
        {
            if (c == null) return null;
            if (c.id != c.FormGroup && c.FormGroup == "ollin") return "Ollin's Stores";
            if (c.id != c.FormGroup && c.FormGroup == "hector") return "Tlachi's Place";
            return HomeOf(c.id) ?? HomeOf(c.FormGroup);
        }

        /// <summary>A place by its name, or null.</summary>
        public static Place Get(string name) { Place p; return name != null && all.TryGetValue(name, out p) ? p : null; }

        /// <summary>One act's set of places.</summary>
        public static List<Place> Set(bool camp)
        {
            var l = new List<Place>();
            foreach (var p in all.Values) if (p.camp == camp) l.Add(p);
            return l;
        }

        // ---------- backgrounds ----------

        /// <summary>The Hearth's three ways to look (Kyle, 26 Dec: "for act 1 it could be the plaza and act 2 will be the camp, and
        /// swiping will just move to another part of the camp or looking a different way in the plaza").</summary>
        public enum View { Pair, Middle, Favours }

        /// <summary>The name of a view, for the arrow that leads there.</summary>
        public static string ViewName(bool act2, View v)
        {
            if (act2) return v == View.Pair ? "Artists' Circle" : v == View.Middle ? "Campfire" : "Stores";
            return v == View.Pair ? "Fountain" : v == View.Middle ? "Plaza" : "Market";
        }

        /// <summary>A view's paintings, best first, at a time of day; light: the tint for the first (the sides borrow scene
        /// paintings; ones of their own can replace them here).</summary>
        public static List<string> ViewArt(bool act2, View v, Time now, out UnityEngine.Color light)
        {
            light = UnityEngine.Color.white;
            if (v == View.Middle)
            {
                string fire = act2 ? "hearth_camp" : "hearth_plaza";   // each has its own fire, painted by day and by night
                if (now == Time.Night) return new List<string> { fire + "_night", fire };
                if (!act2) light = Light(null, Time.Day, now);
                return new List<string> { fire };
            }
            string place = act2 ? (v == View.Pair ? "The Artists' Circle" : "Ollin's Stores")
                : v == View.Pair ? "Palace Courtyard" : "The Market Gate";
            var l = Art(place, "", now);
            if (l.Count > 0) light = Light(place, Shown(place, l[0]), now);
            return l;
        }

        /// <summary>The time of day at an hour, as the outings count it (dawn 5 to 8, day to 17, dusk to 20, then night).</summary>
        public static Time At(int hour) { return hour < 5 || hour >= 20 ? Time.Night : hour < 8 ? Time.Dawn : hour < 17 ? Time.Day : Time.Dusk; }

        /// <summary>The painting names to try for a scene, best first (without "bg_"): the outing's own version, the place at that
        /// time, the place's plain painting.</summary>
        public static List<string> Art(string place, string outing, Time t)
        {
            var l = new List<string>();
            var p = Get(place);
            if (p == null) return l;
            string art = p.art;
            if (outing == "canoe") art = "canals";   // the canoe scenes are painted from the canoe, on the canals
            else
            {
                if (outing == "nilo_final1" || outing == "nilo_final2") l.Add("market_gate_final");   // both murals are up by his final scene
                if (p.times[0] != t && System.Array.IndexOf(p.times, t) >= 0) l.Add(art + "_" + t.ToString().ToLowerInvariant());
            }
            l.Add(art);
            return l;
        }

        /// <summary>The hour a painting shows, from its file name.</summary>
        public static Time Shown(string place, string art)
        {
            if (art == "canals" || art == "market_gate_final") return Time.Day;
            if (art.EndsWith("_night", System.StringComparison.Ordinal)) return Time.Night;
            if (art.EndsWith("_dusk", System.StringComparison.Ordinal)) return Time.Dusk;
            if (art.EndsWith("_day", System.StringComparison.Ordinal)) return Time.Day;
            var p = Get(place);
            return p != null ? p.times[0] : Time.Day;
        }

        /// <summary>The hour a stand-in shows: some campaign backgrounds are night or firelit pictures.</summary>
        public static Time ShownStandIn(string key)
        {
            switch (key)
            {
                case "night": case "palace": case "home": case "camp": case "sanctum": return Time.Night;
                case "dusk": case "festival": case "market_eve": return Time.Dusk;
                case "dawn": return Time.Dawn;
            }
            return Time.Day;
        }

        /// <summary>The tint that takes a picture from the hour it shows to the scene's: blue for night (softer indoors, by the
        /// fire), warm at sundown, a pale rose at dawn. A picture already darker than the scene stays as it is.</summary>
        public static UnityEngine.Color Light(string place, Time shown, Time want)
        {
            var p = Get(place);
            bool indoor = p != null && p.indoor;
            if (want == shown || want == Time.Any || shown == Time.Night) return UnityEngine.Color.white;
            if (want == Time.Night) return indoor ? new UnityEngine.Color(0.66f, 0.6f, 0.68f, 1f) : new UnityEngine.Color(0.42f, 0.48f, 0.74f, 1f);
            if (indoor || want == Time.Day) return UnityEngine.Color.white;
            if (want == Time.Dusk) return new UnityEngine.Color(1f, 0.78f, 0.64f, 1f);
            return shown == Time.Dusk ? UnityEngine.Color.white : new UnityEngine.Color(1f, 0.9f, 0.84f, 1f);
        }

        /// <summary>The campaign background (Art/Backgrounds/bg_&lt;key&gt;) that stands in for a place: indoor places keep theirs;
        /// outdoor ones take the sky of the hour when the outing has one (Any: the place by daylight).</summary>
        public static string StandIn(string place, Time t)
        {
            var p = Get(place);
            string k = p != null ? p.standIn : "sky";
            if (p != null && p.indoor) return k;
            if (t == Time.Night)
            {
                if (k == "market") return "market_eve";
                return k == "camp" || k == "festival" ? k : "night";   // already lit by fires and torches
            }
            if (t == Time.Dusk) return k == "market" ? "market_eve" : k == "sky" || k == "ruins" ? "dusk" : k;
            if (t == Time.Dawn) return k == "sky" || k == "ruins" ? "dawn" : k;
            return k;
        }
    }
}
