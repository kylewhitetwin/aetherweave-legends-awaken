using System;

namespace Aetherweave
{
    /// <summary>
    /// Each hero's personal hours in the city: when he goes off to his own place (his room, workshop, yard...), and the
    /// invitation outing that belongs to him. LodgeCityActivities.PersonalSpot sends him there in these hours, and the
    /// Profile tab shows them from Bond 3 (owner's request, 20 Dec). Hours are 24-hour clock, from inclusive, to exclusive;
    /// "to" below "from" means it runs past midnight.
    /// </summary>
    public static class HeroCityHours
    {
        public struct Entry
        {
            public string id, place, outing; public int from, to;
            public Entry(string id, int from, int to, string place, string outing) { this.id = id; this.from = from; this.to = to; this.place = place; this.outing = outing; }
        }

        public static readonly Entry[] All =
        {
            new Entry("tezca", 17, 20, "Tezca's Room", "tezca_room"),
            new Entry("reyn", 21, 5, "Reyn's Camp", "reyn_camp"),
            new Entry("pip", 20, 22, "Pip's Loft", "pip_loft"),
            new Entry("bram", 5, 8, "Bram's Training Yard", "bram_yard"),
            new Entry("hector", 17, 20, "The Warden's Room", "hector_watch"),
            new Entry("rowan", 5, 8, "Linden's Herb Garden", "linden_garden"),
            new Entry("ozric", 18, 21, "Ozric's Home", "ozric_home"),
            new Entry("toma", 9, 12, "Toma's Lantern Workshop", "toma_workshop"),
            new Entry("jasper", 19, 21, "Jasper's Home", "jasper_home"),
            new Entry("garrick", 20, 23, "Garrick's Forge", "garrick_forge"),
            new Entry("durgan", 13, 16, "The Carving Yard", "durgan_yard"),
            new Entry("marrek", 8, 11, "Marrek's Home", "marrek_home"),
            new Entry("finn", 5, 9, "The Fishers' Dock", "finn_dock"),
            new Entry("elden", 9, 11, "The School", "elden_school"),
            new Entry("thane", 5, 7, "Thane's Grove", "thane_grove"),
            new Entry("brannoc", 5, 7, "Brannoc's Bakery", "brannoc_bakery"),
            new Entry("griff", 15, 17, "Griff's Home", "griff_stew"),
            new Entry("ishan", 21, 23, "The Star Platform", "ishan_platform"),
            new Entry("corin", 7, 10, "Corin's Clinic", "corin_bath"),
            new Entry("kesh", 18, 20, "The East Ring Market", "kesh_market"),
            new Entry("aurelian", 14, 16, "Aurelian's Water Steps", "aurelian_steps"),
        };

        public static bool Get(string id, out Entry e)
        {
            foreach (var x in All) if (x.id == id) { e = x; return true; }
            e = default(Entry); return false;
        }

        /// <summary>Is the hour inside his personal hours?</summary>
        public static bool InHours(Entry e, int hour) { return e.from <= e.to ? hour >= e.from && hour < e.to : hour >= e.from || hour < e.to; }

        /// <summary>Is he in his personal hours right now?</summary>
        public static bool IsOut(string id) { Entry e; return Get(id, out e) && InHours(e, DateTime.Now.Hour); }

        /// <summary>"05:00 to 07:00".</summary>
        public static string Hours(Entry e) { return e.from.ToString("00") + ":00 to " + e.to.ToString("00") + ":00"; }
    }
}
