using Unity.Scripting.LifecycleManagement;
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

        [NoAutoStaticsCleanup] public static readonly Entry[] All =
        {
            new Entry("tezca", 17, 20, "Tezca's Room", "tezca_room"),
            new Entry("reyn", 21, 5, "Reyn's Camp", "reyn_camp"),
            new Entry("pip", 20, 22, "Tochin's Loft", "pip_loft"),
            new Entry("bram", 5, 8, "Bram's Training Yard", "bram_yard"),
            new Entry("hector", 17, 20, "The Warden's Room", "hector_watch"),
            new Entry("ollin", 21, 23, "The Steward's Room", null),   // owner, 26 Dec: beside the guest loft
            new Entry("rowan", 5, 8, "Mazātl's Herb Garden", "linden_garden"),
            new Entry("ozric", 18, 21, "Acoatl's Home", "ozric_home"),
            new Entry("toma", 9, 12, "Toma's Lantern Workshop", "toma_workshop"),
            new Entry("jasper", 19, 21, "Mapach's Home", "jasper_home"),
            new Entry("garrick", 20, 23, "Garrick's Forge", "garrick_forge"),
            new Entry("durgan", 13, 16, "The Carving Yard", "durgan_yard"),
            new Entry("marrek", 8, 11, "Kanek's Home", "marrek_home"),
            new Entry("finn", 5, 9, "The Fishers' Dock", "finn_dock"),
            new Entry("elden", 9, 11, "The School", "elden_school"),
            new Entry("thane", 5, 7, "Thane's Grove", "thane_grove"),
            new Entry("brannoc", 5, 7, "Suamo's Guest House", "suamo_home"),
            new Entry("griff", 15, 17, "Nsaku's Home", "griff_stew"),
            new Entry("ishan", 21, 23, "The Star Platform", "ishan_platform"),
            new Entry("bartholomew", 6, 8, "Bartholomew's Workshop", "bart_workshop"),
            new Entry("bartholomew", 18, 20, "Bartholomew's Workshop", null),
            new Entry("lucien", 21, 23, "Lucien's Moon Terrace", "lucien_terrace"),
            new Entry("lumen", 16, 18, "Lumen's Stage", "lumen_stage"),
            new Entry("caelum", 17, 19, "Caelum's Pavilion", "caelum_pavilion"),
            new Entry("hildergrant", 17, 20, "Hildergrant's Parlour", "hild_cards"),
            new Entry("vesper", 13, 15, "Vesper's Nook", "vesper_nook"),
            new Entry("kael", 7, 9, "Mateo's Salle", "kael_drills"),
            new Entry("noct", 18, 20, "Noct's Tower", "noct_bells"),
            new Entry("corin", 7, 10, "Corin's Clinic", "corin_bath"),
            new Entry("kesh", 18, 20, "The East Ring Market", "kesh_market"),
            new Entry("aurelian", 14, 16, "Aurelian's Water Steps", "aurelian_steps"),
            // the newest heroes (23 Dec bug check: their Profile card said "Coming soon" though they could be invited); each in
            // the part of the day his outing allows, at a place you can walk to (the market's rooftops are for outings only)
            new Entry("tavi", 5, 7, "The Palace Stair", "tavi_roofs"),
            new Entry("renzo", 5, 8, "Renzo's Stall", "renzo_stall"),
            new Entry("pizo", 5, 7, "The Reed Shallows", "pizo_reeds"),
            new Entry("nilo", 9, 12, "The Dawn Mural", "nilo_mural"),
            new Entry("kusi", 5, 7, "The West Gate", null),                    // owner, 26 Dec: his dawn stretch on the causeway, just inside the gate
            new Entry("xico", 5, 7, "The Great Ball Court", "xico_court"),     // owner-approved 24 Dec
            new Entry("ari", 14, 16, "The Racing Reach", "ari_reach"),         // owner-approved 24 Dec
            new Entry("cuica", 20, 22, "The Festival Steps", "cuica_steps"),   // owner-approved 24 Dec
            new Entry("lin", 5, 7, "The Temple Plaza", null),                  // Lin (owner, 26 Dec): sword forms at dawn on the plaza's flat stones by the temple; no outing until his bond scenes are written
            new Entry("tzayul", 10, 12, "The Festival Steps", "tzayul_steps"),
            new Entry("tzayul", 14, 16, "The Drum Loft", "tzayul_loft"),
            new Entry("breno", 18, 20, "The Market", "breno_roof"),
            new Entry("lanu", 20, 23, "The Night Garden", "lanu_garden"),
            new Entry("kemmet", 21, 0, "The Palace Terrace", "kemmet_roof"),
            // the Great Bathhouse's regulars (approved 20 Dec, "The Great Bathhouse: regulars"): second entries, no outing
            new Entry("kesh", 16, 18, "The Great Bathhouse", null),
            new Entry("durgan", 11, 13, "The Great Bathhouse", null),
        };

        public static bool Get(string id, out Entry e)
        {
            id = Game.Card(id);   // forms keep their card's hours
            foreach (var x in All) if (x.id == id) { e = x; return true; }
            e = default(Entry); return false;
        }

        /// <summary>All of a hero's entries (some have two places), in list order.</summary>
        public static System.Collections.Generic.List<Entry> AllFor(string id)
        {
            id = Game.Card(id);   // forms keep their card's hours
            var l = new System.Collections.Generic.List<Entry>();
            foreach (var x in All) if (x.id == id) l.Add(x);
            return l;
        }

        /// <summary>Is he in his hours at this place right now?</summary>
        public static bool IsOutAt(string id, string place)
        {
            id = Game.Card(id);   // forms keep their card's hours
            int hour = DateTime.Now.Hour;
            foreach (var x in All) if (x.id == id && x.place == place && InHours(x, hour)) return true;
            return false;
        }

        /// <summary>The entry he's in right now, if any.</summary>
        public static bool Current(string id, out Entry e)
        {
            id = Game.Card(id);   // forms keep their card's hours
            int hour = DateTime.Now.Hour;
            foreach (var x in All) if (x.id == id && InHours(x, hour)) { e = x; return true; }
            e = default(Entry); return false;
        }

        /// <summary>Is the hour inside his personal hours?</summary>
        public static bool InHours(Entry e, int hour) { return e.from <= e.to ? hour >= e.from && hour < e.to : hour >= e.from || hour < e.to; }

        /// <summary>Is he in his personal hours right now?</summary>
        public static bool IsOut(string id) { Entry e; return Current(id, out e); }

        /// <summary>"05:00 to 07:00".</summary>
        public static string Hours(Entry e) { return e.from.ToString("00") + ":00 to " + e.to.ToString("00") + ":00"; }
    }
}
