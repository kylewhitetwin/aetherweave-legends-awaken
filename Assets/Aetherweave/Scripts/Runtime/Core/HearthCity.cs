using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The Hearth on the city map, a beta (Kyle, 1 Jan 2027): the story's 3D Tonatitlan is the way in, each place opens its painting,
    /// and heroes are at their own places in their hours (HeroCityHours, from the retired 3D lodge). Off unless switched on in
    /// Settings > Testing; off, the Hearth is as it was. Act 1 only: in Act 2 the Hearth is the camp, painted, with no map.
    ///
    /// Kyle's rules: the map says everything at a glance, so nobody has to tap every place every day. A hero's picture stands on his
    /// place while he is there; the place is dim while he is out, and a tap only says when he is usually in. A place belonging to a
    /// hero you don't have isn't shown. Hours never lock a scene: finding a hero at his place gives a line of his own and, for the
    /// first two a day, a little bond.
    /// </summary>
    public static class HearthCity
    {
        const string Key = "aw.beta.hearthCity", FrontKey = "aw.beta.hearthCity.front";

        /// <summary>On for everybody since 1 Jan 2027 (Kyle); Test mode can go back to the painted plaza (Settings > Testing).</summary>
        public static bool Switch { get { return PlayerPrefs.GetInt(Key, 1) == 1; } set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); } }
        /// <summary>The Hearth opens on the city map now.</summary>
        public static bool On { get { return Switch && !Hearth.Act2; } }
        /// <summary>To compare: the front portraits on the map instead of the faces turned right.</summary>
        public static bool FrontFaces { get { return PlayerPrefs.GetInt(FrontKey, 0) == 1; } set { PlayerPrefs.SetInt(FrontKey, value ? 1 : 0); PlayerPrefs.Save(); } }

        /// <summary>The map's test button: another hour than the clock's (-1: the clock's).</summary>
        [AutoStaticsCleanup] public static int TestHour = -1;
        public static int Hour { get { return TestHour >= 0 && (Switch || GameLab.On) ? TestHour : DateTime.Now.Hour; } }
        public static HearthPlaces.Time Time { get { return HearthPlaces.At(Hour); } }

        // ---------- the places ----------

        public enum Go { None, Farm, Kitchen, Shop, Court, Room }

        public class Place
        {
            public string id, name;
            /// <summary>The place whose painting it shows (HearthPlaces).</summary>
            public string art;
            /// <summary>Where on the plan, in the city's metres (x east, z north).</summary>
            public Vector2 at;
            /// <summary>Somebody is always there: the townsfolk when no hero is. The others are heroes' own places.</summary>
            public bool open;
            public Go go;
            /// <summary>The names it goes by in the heroes' hours and in the favours.</summary>
            public string[] names;
            public bool Plaza { get { return id == "plaza"; } }
        }

        static Place P(string id, string name, string art, float x, float z, bool open, Go go, params string[] names)
        {
            return new Place { id = id, name = name, art = art, at = new Vector2(x, z), open = open, go = go, names = names };
        }

        // where the building is on the 3D map (Tools/art/city3d/city.py); elsewhere the 3D lodge's own spot
        static readonly List<Place> all = new List<Place>
        {
            P("plaza", "The Plaza", "Palace Courtyard", 0f, -2f, true, Go.None),
            P("tavern", "The Tavern", "The Tavern", -38f, 10f, true, Go.None, "The Tavern"),
            P("market", "The Market", "The East Ring Market", 33f, -6f, true, Go.Shop, "The Market", "The East Ring Market", "The Market Gate", "The Market Rooftops"),
            P("steps", "The Temple Steps", "The Temple Steps", 0f, -126f, true, Go.None, "The Temple Plaza", "The Festival Steps", "The Temple Steps"),
            P("court", "The Ball Court", "The Great Ball Court", 41f, -84f, true, Go.Court, "The Great Ball Court"),
            P("gate", "The West Gate", "The West Gate", -134f, -12f, true, Go.None, "The West Gate", "Causeway"),
            P("dock", "The Fishers' Dock", "The Fishers' Dock", 98f, 128f, true, Go.None, "The Fishers' Dock"),
            P("baths", "The Bathhouse", "The Great Bathhouse", 36f, -140f, true, Go.None, "The Great Bathhouse"),
            P("gardens", "The Royal Gardens", "Palace Garden", 10f, 98f, true, Go.None, "The Night Garden", "Palace Garden"),
            P("courtyard", "The Palace", "Palace Courtyard", 3f, 50f, true, Go.None, "Palace Courtyard"),
            P("room", "Your Room", "Your Room", -13f, 84f, true, Go.Room, "Your Room"),
            P("kitchens", "The Kitchens", "The Palace Kitchens", -30f, 46f, true, Go.Kitchen, "The Palace Kitchens", "The Steward's Room"),
            P("fields", "Chinampa Fields", "Chinampa Fields", 160f, 18f, true, Go.Farm, "Chinampa Fields"),
            // heroes' own places
            P("tezca", "Tezca's Room", "Tezca's Room", 28f, 74f, false, Go.None, "Tezca's Room"),
            P("stair", "The Palace Stair", "The Palace Stair", 16f, 32f, false, Go.None, "The Palace Stair"),
            P("terrace", "The Palace Terrace", "The Palace Roof", -32f, 72f, false, Go.None, "The Palace Terrace"),
            P("renzo", "Renzo's Stall", "Renzo's Stall", 52f, 15f, false, Go.None, "Renzo's Stall"),
            P("forge", "Garrick's Forge", "Garrick's Forge", 52f, -29f, false, Go.None, "Garrick's Forge"),
            P("pip", "Tochin's Loft", "Tochin's Loft", 34f, -44f, false, Go.None, "Tochin's Loft"),
            P("drums", "The Drum Loft", "The Drum Loft", 22f, -58f, false, Go.None, "The Drum Loft"),
            P("mural", "The Dawn Mural", "The Dawn Mural", 8f, -44f, false, Go.None, "The Dawn Mural"),
            P("warden", "The Warden's Room", "The Warden's Table", -14f, -50f, false, Go.None, "The Warden's Room"),
            P("school", "The School", "The School", -57f, -67f, false, Go.None, "The School"),
            P("carving", "The Carving Yard", "The Carving Yard", 84f, -64f, false, Go.None, "The Carving Yard"),
            P("kanek", "Kanek's Home", "Kanek's Home", 75f, 97f, false, Go.None, "Kanek's Home"),
            P("mapach", "Mapach's Home", "Mapach's Home", -97f, 2f, false, Go.None, "Mapach's Home"),
            P("acoatl", "Acōatl's Home", "Acoatl's Home", -84f, -84f, false, Go.None, "Acoatl's Home"),
            P("ming", "Ming's Lantern Workshop", "Ming's Lantern Workshop", -96f, -36f, false, Go.None, "Ming's Lantern Workshop"),
            P("reyn", "Reyn's Camp", "Reyn's Camp", -70f, -36f, false, Go.None, "Reyn's Camp"),
            P("suamo", "Suamo's Guest House", "Suamo's Guest House", -43f, 134f, false, Go.None, "Suamo's Guest House"),
            P("nsaku", "Nsaku's Home", "Nsaku's Home", -13f, 134f, false, Go.None, "Nsaku's Home"),
            P("stars", "The Star Platform", "The Star Platform", 124f, 133f, false, Go.None, "The Star Platform"),
            P("bart", "Bartholomew's Workshop", "Bartholomew's Workshop", -42f, -132f, false, Go.None, "Bartholomew's Workshop"),
            P("huo", "Huo's Clinic", "Huo's Clinic", -24f, -142f, false, Go.None, "Huo's Clinic"),
            P("lucien", "Lucien's Moon Terrace", "Lucien's Moon Terrace", -134f, 108f, false, Go.None, "Lucien's Moon Terrace"),
            P("lumen", "Lumen's Stage", "Lumen's Stage", -92f, 134f, false, Go.None, "Lumen's Stage"),
            P("caelum", "Caelum's Pavilion", "Caelum's Pavilion", -67f, 126f, false, Go.None, "Caelum's Pavilion"),
            P("hild", "Hildergrant's Parlour", "Hildergrant's Parlour", 118f, 4f, false, Go.None, "Hildergrant's Parlour"),
            P("vesper", "Vesper's Nook", "Vesper's Nook", 74f, -132f, false, Go.None, "Vesper's Nook"),
            P("salle", "Mateo's Salle", "Mateo's Salle", 120f, -70f, false, Go.None, "Mateo's Salle"),
            P("noct", "Noct's Tower", "Noct's Tower", -72f, -142f, false, Go.None, "Noct's Tower"),
            P("aurelian", "Aurelian's Water Steps", "Aurelian's Water Steps", 130f, 64f, false, Go.None, "Aurelian's Water Steps"),
            P("thane", "Thane's Grove", "Thane's Grove", -132f, 53f, false, Go.None, "Thane's Grove"),
            P("herbs", "Mazātl's Herb Garden", "Mazātl's Herb Garden", -163f, -36f, false, Go.None, "Mazātl's Herb Garden"),
            P("bram", "Bram's Training Yard", "Bram's Training Yard", -238f, -30f, false, Go.None, "Bram's Training Yard"),
            P("reeds", "The Reed Shallows", "The Reed Shallows", -150f, 26f, false, Go.None, "The Reed Shallows"),
            P("reach", "The Racing Reach", "The Racing Reach", 61f, 44f, false, Go.None, "The Racing Reach"),
        };
        public static List<Place> All { get { return all; } }
        public static Place Get(string id) { return all.Find(p => p.id == id); }

        /// <summary>The place on the map that a name in the hours or the favours means, or null.</summary>
        public static Place Named(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (var p in all) if (Array.IndexOf(p.names, name) >= 0) return p;
            return null;
        }

        // ---------- the hours ----------

        /// <summary>A second time and place for each hero (approved by Kyle, 1 Jan 2027). The 3D lodge's hours put eleven heroes out at
        /// dawn and nobody at noon; with these everybody is out at least once between noon and 10 PM, and his own early or late hours
        /// stay as they were.</summary>
        static readonly HeroCityHours.Entry[] more =
        {
            new HeroCityHours.Entry("tezca", 12, 14, "Palace Courtyard", null),
            new HeroCityHours.Entry("reyn", 17, 19, "The West Gate", null),
            new HeroCityHours.Entry("pip", 15, 17, "Palace Courtyard", null),
            new HeroCityHours.Entry("bram", 16, 18, "The Great Ball Court", null),
            new HeroCityHours.Entry("hector", 11, 13, "The West Gate", null),
            new HeroCityHours.Entry("ollin", 12, 14, "The Palace Kitchens", null),
            new HeroCityHours.Entry("rowan", 14, 16, "Palace Garden", null),
            new HeroCityHours.Entry("ozric", 12, 14, "The East Ring Market", null),
            new HeroCityHours.Entry("toma", 18, 20, "The Festival Steps", null),
            new HeroCityHours.Entry("jasper", 13, 15, "The Market", null),
            new HeroCityHours.Entry("garrick", 12, 14, "The Tavern", null),
            new HeroCityHours.Entry("marrek", 17, 19, "The Fishers' Dock", null),
            new HeroCityHours.Entry("finn", 15, 17, "The Racing Reach", null),
            new HeroCityHours.Entry("elden", 17, 19, "The Temple Steps", null),
            new HeroCityHours.Entry("thane", 15, 17, "Palace Garden", null),
            new HeroCityHours.Entry("brannoc", 18, 20, "The Tavern", null),
            new HeroCityHours.Entry("griff", 19, 21, "The Tavern", null),
            new HeroCityHours.Entry("ishan", 14, 16, "The Great Bathhouse", null),
            new HeroCityHours.Entry("lucien", 16, 18, "Palace Garden", null),
            new HeroCityHours.Entry("lumen", 20, 22, "The Tavern", null),
            new HeroCityHours.Entry("caelum", 12, 14, "The Festival Steps", null),
            new HeroCityHours.Entry("hildergrant", 11, 13, "The East Ring Market", null),
            new HeroCityHours.Entry("vesper", 20, 22, "The Market Rooftops", null),
            new HeroCityHours.Entry("kael", 19, 21, "The Temple Plaza", null),
            new HeroCityHours.Entry("noct", 21, 23, "The Tavern", null),
            new HeroCityHours.Entry("corin", 13, 15, "The Great Bathhouse", null),
            new HeroCityHours.Entry("aurelian", 19, 21, "Palace Garden", null),
            new HeroCityHours.Entry("tavi", 17, 19, "The Market", null),
            new HeroCityHours.Entry("renzo", 11, 14, "Renzo's Stall", null),
            new HeroCityHours.Entry("pizo", 12, 14, "Chinampa Fields", null),
            new HeroCityHours.Entry("nilo", 16, 18, "The Market Gate", null),
            new HeroCityHours.Entry("kusi", 16, 18, "The West Gate", null),
            new HeroCityHours.Entry("xico", 20, 22, "The Great Ball Court", null),
            new HeroCityHours.Entry("ari", 10, 12, "The Fishers' Dock", null),
            new HeroCityHours.Entry("cuica", 13, 15, "The Temple Plaza", null),
            new HeroCityHours.Entry("lin", 20, 22, "The West Gate", null),
            new HeroCityHours.Entry("breno", 10, 12, "Chinampa Fields", null),
            new HeroCityHours.Entry("lanu", 17, 19, "The Great Bathhouse", null),
            new HeroCityHours.Entry("kemmet", 15, 17, "The Palace Terrace", null),
            // the five pairs with a written exchange meet once a day (approved by Kyle, 1 Jan)
            new HeroCityHours.Entry("kusi", 9, 11, "The Market", null),
            new HeroCityHours.Entry("tavi", 9, 11, "The Market", null),
            new HeroCityHours.Entry("pip", 9, 11, "Mazātl's Herb Garden", null),
            new HeroCityHours.Entry("rowan", 9, 11, "Mazātl's Herb Garden", null),
            new HeroCityHours.Entry("finn", 11, 13, "The Fishers' Dock", null),
            new HeroCityHours.Entry("pip", 11, 13, "The Fishers' Dock", null),
            new HeroCityHours.Entry("tezca", 15, 17, "The Temple Steps", null),
            new HeroCityHours.Entry("hector", 15, 17, "The Temple Steps", null),
            new HeroCityHours.Entry("marrek", 22, 0, "The Tavern", null),
            new HeroCityHours.Entry("hildergrant", 22, 0, "The Tavern", null),
            // and twenty-five more pairs (approved by Kyle, 1 Jan)
            new HeroCityHours.Entry("renzo", 8, 10, "Renzo's Stall", null),
            new HeroCityHours.Entry("ollin", 8, 10, "Renzo's Stall", null),
            new HeroCityHours.Entry("xico", 9, 11, "The Great Ball Court", null),
            new HeroCityHours.Entry("kael", 9, 11, "The Great Ball Court", null),
            new HeroCityHours.Entry("ishan", 11, 13, "The School", null),
            new HeroCityHours.Entry("elden", 11, 13, "The School", null),
            new HeroCityHours.Entry("lumen", 12, 14, "The Tavern", null),
            new HeroCityHours.Entry("noct", 12, 14, "The Tavern", null),
            new HeroCityHours.Entry("brannoc", 12, 14, "Nsaku's Home", null),
            new HeroCityHours.Entry("griff", 12, 14, "Nsaku's Home", null),
            new HeroCityHours.Entry("garrick", 15, 17, "Garrick's Forge", null),
            new HeroCityHours.Entry("jasper", 15, 17, "Garrick's Forge", null),
            new HeroCityHours.Entry("corin", 17, 19, "Huo's Clinic", null),
            new HeroCityHours.Entry("thane", 17, 19, "Huo's Clinic", null),
            new HeroCityHours.Entry("bram", 18, 20, "The Fishers' Dock", null),
            new HeroCityHours.Entry("ari", 18, 20, "The Fishers' Dock", null),
            new HeroCityHours.Entry("lanu", 23, 0, "The Night Garden", null),
            new HeroCityHours.Entry("vesper", 22, 0, "The Night Garden", null),
            new HeroCityHours.Entry("cuica", 22, 0, "The Festival Steps", null),
            new HeroCityHours.Entry("caelum", 22, 0, "The Festival Steps", null),
            new HeroCityHours.Entry("toma", 12, 14, "The Dawn Mural", null),
            new HeroCityHours.Entry("nilo", 12, 14, "The Dawn Mural", null),
            new HeroCityHours.Entry("reyn", 19, 21, "The Palace Terrace", null),
            new HeroCityHours.Entry("kemmet", 19, 21, "The Palace Terrace", null),
            new HeroCityHours.Entry("ozric", 21, 23, "Acoatl's Home", null),
            new HeroCityHours.Entry("kesh", 21, 23, "Acoatl's Home", null),
            new HeroCityHours.Entry("breno", 14, 16, "The Fishers' Dock", null),
            new HeroCityHours.Entry("pizo", 14, 16, "The Fishers' Dock", null),
            new HeroCityHours.Entry("lin", 16, 18, "Aurelian's Water Steps", null),
            new HeroCityHours.Entry("aurelian", 16, 18, "Aurelian's Water Steps", null),
            new HeroCityHours.Entry("tzayul", 18, 20, "Palace Courtyard", null),
            new HeroCityHours.Entry("lucien", 18, 20, "Palace Courtyard", null),
            new HeroCityHours.Entry("tezca", 10, 12, "The Palace Kitchens", null),
            new HeroCityHours.Entry("ollin", 10, 12, "The Palace Kitchens", null),
            new HeroCityHours.Entry("elden", 13, 15, "The School", null),
            new HeroCityHours.Entry("pip", 13, 15, "The School", null),
            new HeroCityHours.Entry("garrick", 9, 11, "Garrick's Forge", null),
            new HeroCityHours.Entry("bram", 9, 11, "Garrick's Forge", null),
            new HeroCityHours.Entry("rowan", 16, 18, "Renzo's Stall", null),
            new HeroCityHours.Entry("renzo", 16, 18, "Renzo's Stall", null),
            new HeroCityHours.Entry("tezca", 7, 9, "The Festival Steps", null),
            new HeroCityHours.Entry("cuica", 7, 9, "The Festival Steps", null),
            new HeroCityHours.Entry("corin", 20, 22, "Huo's Clinic", null),
            new HeroCityHours.Entry("bram", 20, 22, "Huo's Clinic", null),
            new HeroCityHours.Entry("jasper", 11, 13, "The West Gate", null),
            new HeroCityHours.Entry("tavi", 11, 13, "The West Gate", null),
            new HeroCityHours.Entry("marrek", 20, 22, "The Fishers' Dock", null),
            new HeroCityHours.Entry("breno", 20, 22, "The Fishers' Dock", null),
            new HeroCityHours.Entry("kemmet", 17, 19, "Palace Garden", null),
            new HeroCityHours.Entry("pip", 17, 19, "Palace Garden", null),
            // the night owls, midnight to 5 AM (approved by Kyle, 1 Jan)
            new HeroCityHours.Entry("griff", 23, 1, "Nsaku's Home", null),
            new HeroCityHours.Entry("vesper", 0, 2, "The Market Rooftops", null),
            new HeroCityHours.Entry("lanu", 0, 2, "The Night Garden", null),
            new HeroCityHours.Entry("ishan", 0, 2, "The Star Platform", null),
            new HeroCityHours.Entry("noct", 0, 3, "Noct's Tower", null),
            new HeroCityHours.Entry("jasper", 1, 4, "The Market Gate", null),
            new HeroCityHours.Entry("aurelian", 2, 4, "Aurelian's Water Steps", null),
            new HeroCityHours.Entry("lin", 2, 5, "The West Gate", null),
            new HeroCityHours.Entry("kemmet", 3, 5, "The Palace Terrace", null),
            new HeroCityHours.Entry("garrick", 4, 6, "Garrick's Forge", null),
        };
        public static HeroCityHours.Entry[] More { get { return more; } }

        /// <summary>All of a hero's times on the map, his own place first.</summary>
        public static List<HeroCityHours.Entry> Times(string id)
        {
            var l = HeroCityHours.AllFor(id);
            string card = Game.Card(id);
            foreach (var e in more) if (e.id == card) l.Add(e);
            return l;
        }

        /// <summary>The next time he is somewhere, counted from an hour.</summary>
        public static bool Next(string id, int hour, out HeroCityHours.Entry e)
        {
            e = default(HeroCityHours.Entry); int best = 99;
            foreach (var x in Times(id)) { int wait = ((x.from - hour) % 24 + 24) % 24; if (wait < best) { best = wait; e = x; } }
            return best < 99;
        }

        [AutoStaticsCleanup] static List<CharacterData> owned; [AutoStaticsCleanup] static int ownedFrame;
        /// <summary>Your heroes, looked up once a frame (Game.OwnedCharacters sorts them by power every time). Read only.</summary>
        static List<CharacterData> Owned()
        {
            if (owned != null && UnityEngine.Time.frameCount > 0 && ownedFrame == UnityEngine.Time.frameCount) return owned;
            ownedFrame = UnityEngine.Time.frameCount;
            return owned = Game.OwnedCharacters();
        }

        // ---------- who is where ----------

        /// <summary>The hour's entry of a hero who is at his own place now. The pinned favourite keeps his hours
        /// too (Kyle, 1 Jan; he still greets you on the map), and a hero with a favour to ask waits where he asks it.</summary>
        public static bool AtPlace(CharacterData c, int hour, out HeroCityHours.Entry e)
        {
            e = default(HeroCityHours.Entry);
            if (c == null || YourRoom.Visiting(c)) return false;   // today he is in your room
            foreach (var x in Times(c.id)) if (HeroCityHours.InHours(x, hour)) { e = x; return true; }
            return false;
        }

        /// <summary>Who comes to meet you as the map opens: the pinned favourite, wherever he is; else the first by the fire.</summary>
        public static CharacterData Greeter()
        {
            var his = Owned().Find(HearthDay.Pinned);
            if (his != null) return his;
            var l = HearthDay.ByTheFire();
            return l.Count > 0 ? l[0] : null;
        }

        /// <summary>He waits somewhere on the map with a favour to ask. (Favours.AskedBy says no in Test mode, where the map still shows them.)</summary>
        static bool Asks(CharacterData c)
        {
            var card = Game.Card(c.id); HeroCityHours.Entry e;
            return Favours.Here().Exists(f => f.hero == card) && !YourRoom.Visiting(c) && !AtPlace(c, Hour, out e);
        }

        /// <summary>He isn't by the fire now: he is at his own place. Never while the beta is off.</summary>
        public static bool Away(CharacterData c) { HeroCityHours.Entry e; return On && (AtPlace(c, Hour, out e) || Asks(c) || YourRoom.Visiting(c)); }

        /// <summary>Your heroes at their own places there now.</summary>
        public static List<CharacterData> Here(Place p)
        {
            var l = new List<CharacterData>();
            if (p.go == Go.Room) { l.AddRange(YourRoom.Here()); if (l.Count > 3) l.RemoveRange(3, l.Count - 3); return l; }   // the pin has room for three faces
            foreach (var c in Owned()) { HeroCityHours.Entry e; if (AtPlace(c, Hour, out e) && Named(e.place) == p && !l.Contains(c)) l.Add(c); }
            return l;
        }

        /// <summary>Your heroes who have hours there, in or out.</summary>
        public static List<CharacterData> Regulars(Place p)
        {
            return Owned().FindAll(c => Times(c.id).Exists(e => Named(e.place) == p));
        }

        /// <summary>The day's favours asked there, not done yet.</summary>
        public static List<Favours.Favour> Asking(Place p) { return Favours.Here().FindAll(f => AskedAt(f) == p); }

        /// <summary>Where it is asked: a story waits for days, so a hero goes about his hours and asks you wherever he is (not in your room);
        /// with nowhere to be, he stands at the story's own place, and the townsfolk always do.</summary>
        public static Place AskedAt(Favours.Favour f)
        {
            var c = string.IsNullOrEmpty(f.hero) ? null : Owned().Find(x => Game.Card(x.id) == f.hero);
            if (c == null) return Named(f.place);
            if (YourRoom.Visiting(c)) return null;
            HeroCityHours.Entry e; return AtPlace(c, Hour, out e) ? Named(e.place) : Named(f.place);
        }

        /// <summary>Whether the map shows it: a hero's own place only once you have him (or somebody asks a favour there).</summary>
        public static bool Shown(Place p) { return p.open || Regulars(p).Count > 0 || Asking(p).Count > 0; }

        /// <summary>Where a hero is now, or null when he is nowhere in particular.</summary>
        public static Place WhereIs(CharacterData c)
        {
            if (c == null) return null;
            if (YourRoom.Visiting(c)) return Get("room");
            HeroCityHours.Entry e;
            if (AtPlace(c, Hour, out e)) return Named(e.place);
            foreach (var f in Favours.Here()) if (!string.IsNullOrEmpty(f.hero) && f.hero == Game.Card(c.id)) return Named(f.place);
            var fire = HearthDay.ByTheFire();
            if (fire.Contains(c)) return Get("plaza");
            var pair = HearthDay.PairHere(fire);
            return pair != null && pair.Contains(c) ? Get("plaza") : null;
        }

        // ---------- when he is there ----------

        /// <summary>His hours are known from Bond 3; before that, only the part of the day.</summary>
        public static bool Knows(CharacterData c) { var h = c != null ? Game.Owned(c.id) : null; return h != null && h.bond >= 3; }

        static string Twelve(int h) { h = (h + 24) % 24; return (h % 12 == 0 ? 12 : h % 12).ToString(); }
        static string Half(int h) { return (h + 24) % 24 < 12 ? "AM" : "PM"; }

        /// <summary>"8 to 11 PM", "9 PM to 5 AM".</summary>
        public static string Hours(HeroCityHours.Entry e)
        {
            return Twelve(e.from) + (Half(e.from) == Half(e.to) ? "" : " " + Half(e.from)) + " to " + Twelve(e.to) + " " + Half(e.to);
        }

        /// <summary>"at dawn", "in the evening".</summary>
        public static string PartOfDay(HeroCityHours.Entry e)
        {
            int h = e.from;
            return h < 5 || h >= 20 ? "at night" : h < 8 ? "at dawn" : h < 12 ? "in the morning" : h < 17 ? "in the afternoon" : "in the evening";
        }

        public static string When(CharacterData c, HeroCityHours.Entry e) { return Knows(c) ? Hours(e) : PartOfDay(e); }

        /// <summary>What a dim place says: "Garrick is usually here 8 to 11 PM."</summary>
        public static string Note(Place p)
        {
            var l = new List<string>();
            foreach (var c in Regulars(p))
                foreach (var e in Times(c.id))
                    if (Named(e.place) == p) l.Add(c.ShortName + " is usually here " + When(c, e) + ".");
            return string.Join("\n", l.ToArray());
        }

        // ---------- what he says there ----------

        static LodgeLines.Line[] Own(string hero, Place p)
        {
            switch (hero + "/" + p.id)
            {
                case "tezca/tezca": return LodgeLines.TezcaRoom;
                case "reyn/reyn": return LodgeLines.ReynCamp;
                case "pip/pip": return LodgeLines.PipLoft;
                case "bram/bram": return LodgeLines.BramYard;
                case "hector/warden": return LodgeLines.HectorRoom;
                case "ollin/kitchens": return LodgeLines.OllinRoom;
                case "kusi/gate": return LodgeLines.KusiCauseway;
                case "nilo/mural": return LodgeLines.NiloMural;
                case "xico/court": return LodgeLines.XicoCourt;
                case "pizo/reeds": return LodgeLines.PizoReeds;
                case "tavi/stair": return LodgeLines.TaviStair;
                case "lin/steps": return LodgeLines.LinPlaza;
                case "renzo/renzo": return LodgeLines.RenzoStall;
                case "lanu/gardens": return LodgeLines.LanuGarden;
                case "cuica/steps": return LodgeLines.CuicaSteps;
                case "breno/market": return LodgeLines.BrenoMarket;
                case "rowan/herbs": return LodgeLines.LindenGarden;
                case "ozric/acoatl": return LodgeLines.OzricHome;
                case "toma/ming": return LodgeLines.TomaWorkshop;
                case "jasper/mapach": return LodgeLines.JasperHome;
                case "garrick/forge": return LodgeLines.GarrickForge;
                case "durgan/carving": return LodgeLines.DurganYard;
                case "durgan/baths": return LodgeLines.DurganBath;
                case "marrek/kanek": return LodgeLines.MarrekHome;
                case "kesh/baths": return LodgeLines.KeshBath;
                case "kesh/market": return LodgeLines.KeshMarket;
                case "kael/salle": return LodgeLines.KaelSalle;
                case "noct/noct": return LodgeLines.NoctTower;
                case "hildergrant/hild": return LodgeLines.HildParlour;
                case "vesper/vesper": return LodgeLines.VesperNook;
                case "lumen/lumen": return LodgeLines.LumenStage;
                case "caelum/caelum": return LodgeLines.CaelumPavilion;
                case "bartholomew/bart": return LodgeLines.BartWorkshop;
                case "lucien/lucien": return LodgeLines.LucienTerrace;
                case "corin/huo": return LodgeLines.CorinClinic;
                case "aurelian/aurelian": return LodgeLines.AurelianSteps;
                case "brannoc/suamo": return LodgeLines.SuamoHome;
                case "griff/nsaku": return LodgeLines.GriffHome;
                case "ishan/stars": return LodgeLines.IshanPlatform;
                case "elden/school": return LodgeLines.EldenSchool;
                case "thane/thane": return LodgeLines.ThaneGrove;
                case "ari/reach": return LodgeLines.AriReach;
                case "tzayul/drums": return LodgeLines.TzayulLoft;
                case "kemmet/terrace": return LodgeLines.KemmetTerrace;
                case "finn/dock": return LodgeLines.FinnDock;
            }
            return null;
        }

        /// <summary>One of his approved lines for the place (the 3D lodge's), the next one each time; else one of his everyday lines.
        /// The story's locks on names hold (LodgeLines.Gate).</summary>
        public static string Line(CharacterData c, Place p, int n)
        {
            string hero = Game.Card(c.id);
            var said = new List<string>();
            var own = Own(hero, p);
            LodgeLines.Line[] bath;
            if (own == null && p.id == "baths" && LodgeLines.Bath.TryGetValue(hero, out bath)) own = bath;   // his lines for a bath visit
            if (own != null) foreach (var l in own) said.Add(l.text);
            else
            {
                // the lodge's lines for about the city by day or after dark, then his everyday ones
                var about = LodgeLines.For(hero, Time == HearthPlaces.Time.Night);
                if (about != null) foreach (var l in about) said.Add(l.text);
                if (c.tapLines != null) said.AddRange(c.tapLines);
                said.InsertRange(0, Favours.Since(hero));   // you helped him once
            }
            for (int i = 0; i < said.Count; i++)
            {
                var line = LodgeLines.Gate(hero, said[((n + i) % said.Count + said.Count) % said.Count]);
                if (!string.IsNullOrEmpty(line)) return line;
            }
            return "";
        }

        // ---------- finding him there ----------

        /// <summary>The first two heroes found at their places each day give this much bond; after that a visit is only for its own sake.</summary>
        public const int FindsADay = 2, FindBond = 20;

        static void Fresh()
        {
            var s = Game.Save;
            if (s.cityFound == null) s.cityFound = new List<string>();
            if (s.cityFoundDay != Game.Today) { s.cityFoundDay = Game.Today; s.cityFound.Clear(); }
        }

        /// <summary>How many more finds give bond today.</summary>
        public static int FindsLeft { get { Fresh(); return Mathf.Max(0, FindsADay - Game.Save.cityFound.Count); } }

        /// <summary>You found him at his place. Gives the bond if it counts; returns which find of the day it was, or 0.</summary>
        public static int Find(CharacterData c)
        {
            Fresh();
            var s = Game.Save; var card = Game.Card(c.id);
            if (TestHour >= 0 || s.cityFound.Count >= FindsADay || s.cityFound.Contains(card) || Game.Owned(c.id) == null) return 0;
            s.cityFound.Add(card);
            Game.AddBond(c.id, FindBond);
            Game.Commit();
            return s.cityFound.Count;
        }

        // ---------- the way about ----------

        /// <summary>Where "‹ Hearth" in a hero's room leads back to: a place's id ("plaza" for the fire), or null for the map.</summary>
        [AutoStaticsCleanup] static string from;

        /// <summary>GameRoot.Navigate asks here first: while the beta is on, the way into the Hearth is the map, and leaving a hero's room
        /// goes back to where you met him.</summary>
        public static void Route(ref ScreenId id, ref object arg, ScreenId current, GameScreen screen)
        {
            if (id == ScreenId.HearthMap && !On) { id = ScreenId.Interact; arg = null; return; }   // Act 2, or switched off meanwhile
            if ((id == ScreenId.CityPlace || id == ScreenId.BallCourt || id == ScreenId.YourRoom || id == ScreenId.Fishing || id == ScreenId.LiarsBeans || id == ScreenId.TurkeyRoundup || id == ScreenId.FollowTheBean || id == ScreenId.DrumCircle || id == ScreenId.Mural || id == ScreenId.ThirstyGarden) && !On && !GameLab.On) { id = ScreenId.Interact; arg = null; return; }
            if (!On) return;
            if (id == ScreenId.InteractRoom)
            {
                var place = screen as CityPlaceScreen;
                if (current == ScreenId.Interact) from = "plaza";
                else if (place != null) from = place.Place.id;
                else if (current != ScreenId.InteractRoom) from = null;
                return;
            }
            if (id != ScreenId.Interact) return;
            if (arg as string == "plaza") { arg = null; return; }      // the plaza's pin on the map
            if (current == ScreenId.Interact) return;                     // it only draws itself again
            if (current == ScreenId.InteractRoom && from == "plaza") return;
            if (current == ScreenId.InteractRoom && from != null) { id = ScreenId.CityPlace; arg = from; return; }
            id = ScreenId.HearthMap; arg = null;
        }
    }
}
