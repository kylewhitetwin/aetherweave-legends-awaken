using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Bath visits (owner's request, 20 Dec): every hero takes care of himself. Each real day a schedule is drawn from the
    /// date (the same all day, nothing saved): each hero you have has a 70% chance of a visit to the Great Bathhouse, one or
    /// two hours between 08:00 and 20:00, in hours he isn't busy (his own hours in HeroCityHours, or a day-long hangout).
    /// No more than three heroes are in the bathhouse in any hour, the regulars (Kesh, Durgan) included. His Profile card
    /// shows the day's visit from Bond 3.
    /// </summary>
    public partial class LodgeCityScreen
    {
        public const int BathOpen = 8, BathClose = 20, BathMax = 3;
        const float BathChance = 0.7f;

        public struct BathVisit { public int from, to, slot; }

        [AutoStaticsCleanup] static Dictionary<string, BathVisit> bathDay;
        [AutoStaticsCleanup] static int bathDayKey = -1, bathRosterCount = -1;

        // places in the pool for bathers, standing waist-deep on its floor (owner, 20 Dec: in the water, not round it); the
        // regulars have their own (Kesh at x 26 and Durgan at x 34, also in the water). The pool: x 23.8..36.2, z -130.2..-125.6.
        static readonly SpotDef[] BathSpots =
        {
            new SpotDef(28.0f, BathFloorY, -126.6f, 180f, 0.2f),
            new SpotDef(32.0f, BathFloorY, -126.6f, 180f, 0.2f),
            new SpotDef(27.0f, BathFloorY, -129.2f, 0f, 0.2f),
            new SpotDef(33.0f, BathFloorY, -129.2f, 0f, 0.2f),
            new SpotDef(30.0f, BathFloorY, -127.9f, 90f, 0.2f),
            new SpotDef(34.2f, BathFloorY, -127.9f, 270f, 0.2f),
        };

        /// <summary>Today's bath visits, drawn from the date and the heroes you have.</summary>
        static Dictionary<string, BathVisit> BathSchedule()
        {
            var now = DateTime.Now;
            int key = now.Year * 1000 + now.DayOfYear;
            var roster = new List<string>();
            if (Game.Save != null && Game.Save.heroes != null) foreach (var h in Game.ActiveHeroes()) if (!roster.Contains(h.id)) roster.Add(h.id);
            if (bathDay != null && key == bathDayKey && roster.Count == bathRosterCount) return bathDay;
            bathDayKey = key; bathRosterCount = roster.Count;
            bathDay = new Dictionary<string, BathVisit>();
            roster.Sort(string.CompareOrdinal);
            var rng = new System.Random(key * 7919 + 17);
            // a fair order for the day, so the same heroes don't always get the first pick of the hours
            for (int i = roster.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = roster[i]; roster[i] = roster[j]; roster[j] = t; }
            // how many are in the bathhouse each hour: the regulars first
            var count = new int[24];
            foreach (var e in HeroCityHours.All)
                if (e.place == "The Great Bathhouse" && roster.Contains(e.id))
                    for (int h = 0; h < 24; h++) if (HeroCityHours.InHours(e, h)) count[h]++;
            // who is in a day-long hangout today (all its members are yours)
            var hangoutBusy = new HashSet<string>();
            foreach (var hg in Hangouts)
            {
                if (hg.night) continue;
                bool all = true;
                foreach (var m in hg.members) if (!roster.Contains(m)) { all = false; break; }
                if (all) foreach (var m in hg.members) hangoutBusy.Add(m);
            }
            string ma, mb; MatchToday(out ma, out mb);   // today's ball-court match comes first
            foreach (var id in roster)
            {
                bool inMatch = id == ma || id == mb;
                double roll = rng.NextDouble(); int len = rng.NextDouble() < 0.5 ? 1 : 2; int pick = rng.Next(1000);
                if (roll >= BathChance || hangoutBusy.Contains(id) || IsYounger(id)) continue;   // the younger heroes never visit (owner's rule)
                bool regular = false;
                foreach (var e in HeroCityHours.AllFor(id)) if (e.place == "The Great Bathhouse") regular = true;
                if (regular) continue;   // he's there every day anyway
                var own = HeroCityHours.AllFor(id);
                for (int tries = 0; tries < 2; tries++, len = 1)
                {
                    var starts = new List<int>();
                    for (int s = BathOpen; s + len <= BathClose; s++)
                    {
                        bool ok = true;
                        for (int h = s; h < s + len && ok; h++)
                        {
                            if (count[h] >= BathMax) ok = false;
                            foreach (var e in own) if (HeroCityHours.InHours(e, h)) ok = false;
                            if (inMatch && h >= MatchFrom && h < MatchTo) ok = false;
                        }
                        if (ok) starts.Add(s);
                    }
                    if (starts.Count == 0) continue;
                    int st = starts[pick % starts.Count];
                    for (int h = st; h < st + len; h++) count[h]++;
                    bathDay[id] = new BathVisit { from = st, to = st + len, slot = -1 };
                    break;
                }
            }
            // places round the pool: in each hour, the bathers there share out the spots
            var taken = new Dictionary<int, HashSet<int>>();
            var ids = new List<string>(bathDay.Keys); ids.Sort(string.CompareOrdinal);
            foreach (var id in ids)
            {
                var v = bathDay[id];
                for (int s = 0; s < BathSpots.Length; s++)
                {
                    bool free = true;
                    for (int h = v.from; h < v.to; h++) { HashSet<int> t; if (taken.TryGetValue(h, out t) && t.Contains(s)) free = false; }
                    if (!free) continue;
                    for (int h = v.from; h < v.to; h++) { if (!taken.ContainsKey(h)) taken[h] = new HashSet<int>(); taken[h].Add(s); }
                    v.slot = s; break;
                }
                bathDay[id] = v;
            }
            return bathDay;
        }

        /// <summary>His bath visit today, if he has one (for the Profile tab).</summary>
        public static bool BathToday(string id, out BathVisit v) { return BathSchedule().TryGetValue(id, out v); }

        /// <summary>Is he at the bathhouse right now (a visit, not his regular hours)?</summary>
        public static bool BathingNow(string id)
        {
            BathVisit v; int h = DateTime.Now.Hour;
            return BathToday(id, out v) && h >= v.from && h < v.to;
        }

        static bool BathSpot(string id, out SpotDef sp)
        {
            sp = default(SpotDef);
            BathVisit v;
            if (!BathingNow(id) || !BathToday(id, out v) || v.slot < 0) return false;
            sp = BathSpots[v.slot]; return true;
        }
    }
}
