using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Aetherweave
{
    /// <summary>
    /// Your room in the palace, on the Hearth's city map (Kyle, 1 Jan 2027; mocked up first): which keepsakes stand about it, and who drops by.
    /// A visit has a reason (his birthday, a scene in your room you haven't seen, a new bond level with him), and about one day in five somebody
    /// comes just like that. One visitor a day, all day; only grown heroes from bond 5; missing one costs nothing, his scene stays under
    /// "Spend time". YourRoomScreen draws it.
    /// </summary>
    public static class YourRoom
    {
        public const int Places = 8, VisitBond = 5, SurpriseDays = 5, RestDays = 2;
        public enum Why { None, Birthday, Scene, Bond, Surprise }

        /// <summary>The beta's own tool: somebody is here whatever the day says (not saved).</summary>
        [AutoStaticsCleanup] public static bool TestVisit;

        // ---------- the keepsakes that stand about ----------

        /// <summary>Something that can stand about: a hero's keepsake, or what somebody in town gave you (TownGifts).</summary>
        public class Thing
        {
            public readonly CharacterData hero; public readonly Favours.Favour gift;
            public Thing(CharacterData hero) { this.hero = hero; }
            public Thing(Favours.Favour gift) { this.gift = gift; }
            /// <summary>In the save, and its picture's name in Resources/Keepsakes.</summary>
            public string Key { get { return gift != null ? Town + gift.id : Game.Card(hero.id); } }
            public string Name { get { return gift != null ? TownGifts.Name(gift.id) : Keepsakes.Of(hero).name; } }
            public string From { get { return "From " + (gift == null ? hero.ShortName : gift.asker != null && gift.asker.StartsWith("The ") ? "the " + gift.asker.Substring(4) : Favours.AskerName(gift)); } }
            public string Line { get { return gift != null ? TownGifts.Line(gift.id) : Keepsakes.Line(hero); } }
        }
        const string Town = "town_";

        /// <summary>Everything you could put out, the heroes' first.</summary>
        static List<Thing> Mine()
        {
            var l = new List<Thing>(); var own = Game.OwnedCharacters();
            foreach (var k in Keepsakes.All) { var c = own.Find(o => Game.Card(o.id) == k.hero); if (c != null && Keepsakes.Has(c) && !Keepsakes.Returned(c)) l.Add(new Thing(c)); }
            foreach (var f in TownGifts.All) if (TownGifts.Has(f)) l.Add(new Thing(f));
            return l;
        }

        /// <summary>The eight places, each a thing or null. What you chose stays; an empty place takes the next thing you have.</summary>
        public static List<Thing> Shelf()
        {
            var s = Game.Save; if (s.roomShelf == null) s.roomShelf = new List<string>();
            while (s.roomShelf.Count < Places) s.roomShelf.Add("");
            var mine = Mine(); var l = new List<Thing>(); var used = new HashSet<string>();
            for (int i = 0; i < Places; i++) { var t = s.roomShelf[i] == "" ? null : mine.Find(m => m.Key == s.roomShelf[i]); l.Add(t != null && used.Add(t.Key) ? t : null); }
            foreach (var t in mine)
            {
                int free = l.IndexOf(null); if (free < 0) break;
                if (!used.Add(t.Key)) continue;
                l[free] = t; s.roomShelf[free] = t.Key;
            }
            return l;
        }

        /// <summary>Puts it in a place. If it stood somewhere else, the two change places.</summary>
        public static void Put(int place, Thing t)
        {
            Shelf(); var l = Game.Save.roomShelf; int was = l.IndexOf(t.Key);
            if (was >= 0) l[was] = l[place];
            l[place] = t.Key;
            Game.Commit();
        }

        /// <summary>You haven't looked at it since you got it.</summary>
        public static bool IsNew(Thing t)
        {
            var s = Game.Save;
            return s.roomReady && !TestMode.On && t != null && (t.gift != null ? TownGifts.Has(t.gift) : Keepsakes.Has(t.hero)) && !s.roomSeen.Contains(t.Key);
        }

        /// <summary>Everything you haven't looked at.</summary>
        public static List<Thing> News()
        {
            var l = new List<Thing>(); if (!Game.Save.roomReady || TestMode.On) return l;
            foreach (var c in Game.OwnedCharacters()) { var t = new Thing(c); if (Keepsakes.Has(c) && IsNew(t)) l.Add(t); }
            foreach (var f in TownGifts.All) { var t = new Thing(f); if (IsNew(t)) l.Add(t); }
            return l;
        }

        public static bool AnyNew { get { return News().Count > 0; } }

        public static void Saw(Thing t) { if (!IsNew(t)) return; Game.Save.roomSeen.Add(t.Key); Game.Commit(); }

        /// <summary>The first time: what you already have isn't news.</summary>
        public static void Enter()
        {
            var s = Game.Save; if (s.roomReady || TestMode.On) return;   // Test mode shows every keepsake: none of that counts
            s.roomReady = true;
            foreach (var c in Game.OwnedCharacters()) if (Keepsakes.Has(c) && !s.roomSeen.Contains(Game.Card(c.id))) s.roomSeen.Add(Game.Card(c.id));
            foreach (var f in TownGifts.All) if (TownGifts.Has(f) && !s.roomSeen.Contains(Town + f.id)) s.roomSeen.Add(Town + f.id);
            Game.Commit();
        }

        // ---------- who drops by ----------

        static bool MayVisit(CharacterData c)
        {
            var o = Game.Owned(c.id);
            return o != null && (o.bond >= VisitBond || TestVisit) && !HeroAge.IsMinor(c.id) && !c.child;
        }

        /// <summary>His scene in your room, open and not seen yet, or null.</summary>
        public static LodgeCityScreen.InviteOption Scene(CharacterData c, bool withLines = false)
        {
            return LodgeCityScreen.InviteOptions(c.id, withLines).Find(o => o.place == "Your Room" && string.IsNullOrEmpty(o.why) && !o.seen);
        }

        static string Level(CharacterData c) { return Game.Card(c.id) + ":" + Game.Owned(c.id).bond; }

        /// <summary>Who would come on a day with this roll, and why. rest: somebody was here lately, so only a birthday counts.</summary>
        public static CharacterData Choose(int roll, bool rest, DateTime day, out Why why)
        {
            why = Why.None; var s = Game.Save;
            var all = Game.OwnedCharacters().FindAll(MayVisit);
            if (all.Count == 0) return null;
            all.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            Func<List<CharacterData>, CharacterData> one = l => l[roll / SurpriseDays % l.Count];
            var l2 = all.FindAll(c => Birthdays.IsHis(c.FormGroup, day));
            if (l2.Count > 0) { why = Why.Birthday; return one(l2); }
            if (rest) return null;
            l2 = all.FindAll(c => !s.roomCalled.Contains(Game.Card(c.id)) && Scene(c) != null);
            if (l2.Count > 0) { why = Why.Scene; return one(l2); }
            l2 = all.FindAll(c => !s.roomBonds.Contains(Level(c)));
            if (l2.Count > 0) { why = Why.Bond; return one(l2); }
            if (roll % SurpriseDays != 0) return null;
            why = Why.Surprise; return one(all);
        }

        /// <summary>Settles the day's visitor, once a day.</summary>
        static void Fresh()
        {
            var s = Game.Save;
            if (s.roomDay == Game.Today) return;
            if (s.roomCalled == null) s.roomCalled = new List<string>();
            if (s.roomSeen == null) s.roomSeen = new List<string>();
            if (s.roomBonds == null) s.roomBonds = new List<string>();
            var day = Game.Clock.Date;
            if (s.roomDay == "") foreach (var c in Game.OwnedCharacters()) s.roomBonds.Add(Level(c));   // the levels you already had are no news
            DateTime last; bool rest = DateTime.TryParseExact(s.roomLast, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out last) && (day - last).TotalDays < RestDays && day >= last;
            Why why; var who = Choose(HearthDay.Roll("room"), rest, day, out why);
            s.roomDay = Game.Today; s.roomVisitor = who != null ? Game.Card(who.id) : "";
            if (who != null)
            {
                s.roomLast = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                if (why == Why.Scene) s.roomCalled.Add(s.roomVisitor);
                if (!s.roomBonds.Contains(Level(who))) s.roomBonds.Add(Level(who));
            }
            Game.Commit();
        }

        /// <summary>Who is in your room today, or null.</summary>
        public static CharacterData Visitor()
        {
            if (Game.Save == null || !HearthCity.On) return null;
            if (RoomParty.On) { var g = RoomParty.Guests(); return g.Count > 0 ? g[0] : null; }   // your birthday: the first of the guests
            if (TestVisit)
            {
                var l = Game.OwnedCharacters().FindAll(MayVisit);
                return l.Count == 0 ? null : l.Find(c => Game.Card(c.id) == "garrick") ?? l[0];
            }
            Fresh();
            if (string.IsNullOrEmpty(Game.Save.roomVisitor)) return null;
            return Game.OwnedCharacters().Find(c => Game.Card(c.id) == Game.Save.roomVisitor);
        }

        /// <summary>Everybody who is in your room: the day's visitor, or the party.</summary>
        public static List<CharacterData> Here()
        {
            // the map asks this for every hero at every place as it draws its pins: once a frame is enough (seconds without it, seen in Unity 1 Jan)
            int flags = (TestVisit ? 1 : 0) + (RoomParty.Test ? 2 : 0) + (HearthCity.Switch ? 4 : 0);
            if (here != null && UnityEngine.Time.frameCount > 0 && hereFrame == UnityEngine.Time.frameCount && hereFlags == flags) return here;
            if (RoomParty.On) here = RoomParty.Guests();
            else { var v = Visitor(); here = new List<CharacterData>(); if (v != null) here.Add(v); }
            hereFrame = UnityEngine.Time.frameCount; hereFlags = flags;
            return here;
        }
        [AutoStaticsCleanup] static List<CharacterData> here; [AutoStaticsCleanup] static int hereFrame, hereFlags;

        public static bool Visiting(CharacterData c) { return c != null && Here().Exists(v => Game.Card(v.id) == Game.Card(c.id)); }

        /// <summary>The favourites from your profile, for the frames.</summary>
        public static List<CharacterData> Favourites(int most)
        {
            var l = new List<CharacterData>();
            if (Game.Save.favorites != null)
                foreach (var id in Game.Save.favorites) { var c = string.IsNullOrEmpty(id) ? null : Game.DB.Character(id); if (c != null && l.Count < most && Game.Owned(c.id) != null && !l.Contains(c)) l.Add(c); }
            return l;
        }
    }
}
