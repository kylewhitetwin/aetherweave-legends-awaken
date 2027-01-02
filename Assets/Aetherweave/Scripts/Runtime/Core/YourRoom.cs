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

        static bool CanShow(string card, out CharacterData c)
        {
            c = null;
            foreach (var o in Game.OwnedCharacters()) if (Game.Card(o.id) == card) { c = o; break; }
            return c != null && Keepsakes.Has(c) && !Keepsakes.Returned(c);
        }

        /// <summary>The eight places, each a hero or null. What you chose stays; an empty place takes the next keepsake you have.</summary>
        public static List<CharacterData> Shelf()
        {
            var s = Game.Save; if (s.roomShelf == null) s.roomShelf = new List<string>();
            while (s.roomShelf.Count < Places) s.roomShelf.Add("");
            var l = new List<CharacterData>(); var used = new HashSet<string>();
            for (int i = 0; i < Places; i++) { CharacterData c; if (s.roomShelf[i] == "" || !CanShow(s.roomShelf[i], out c) || !used.Add(s.roomShelf[i])) c = null; l.Add(c); }
            foreach (var k in Keepsakes.All)
            {
                int free = l.IndexOf(null); CharacterData c;
                if (free < 0) break;
                if (used.Contains(k.hero) || !CanShow(k.hero, out c)) continue;
                used.Add(k.hero); l[free] = c; s.roomShelf[free] = k.hero;
            }
            return l;
        }

        /// <summary>Puts his keepsake in a place. If it stood somewhere else, the two change places.</summary>
        public static void Put(int place, CharacterData c)
        {
            Shelf(); var l = Game.Save.roomShelf; string card = Game.Card(c.id); int was = l.IndexOf(card);
            if (was >= 0) l[was] = l[place];
            l[place] = card;
            Game.Commit();
        }

        /// <summary>You haven't looked at it since he gave it to you.</summary>
        public static bool IsNew(CharacterData c)
        {
            var s = Game.Save;
            return s.roomReady && !TestMode.On && c != null && Keepsakes.Has(c) && !s.roomSeen.Contains(Game.Card(c.id));
        }

        public static bool AnyNew { get { return Game.OwnedCharacters().Exists(IsNew); } }

        public static void Saw(CharacterData c) { if (!IsNew(c)) return; Game.Save.roomSeen.Add(Game.Card(c.id)); Game.Commit(); }

        /// <summary>The first time: what you already have isn't news.</summary>
        public static void Enter()
        {
            var s = Game.Save; if (s.roomReady || TestMode.On) return;   // Test mode shows every keepsake: none of that counts
            s.roomReady = true;
            foreach (var c in Game.OwnedCharacters()) if (Keepsakes.Has(c) && !s.roomSeen.Contains(Game.Card(c.id))) s.roomSeen.Add(Game.Card(c.id));
            Game.Commit();
        }

        // ---------- who drops by ----------

        static bool MayVisit(CharacterData c)
        {
            var o = Game.Owned(c.id);
            return o != null && (o.bond >= VisitBond || TestVisit) && !HeroAge.IsMinor(c.id) && !c.child
                && !Favours.Here().Exists(f => f.hero == Game.Card(c.id));   // somebody with a favour to ask today waits where he asks it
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
