using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Townsfolk across the whole city (owner, 20 Dec 2026: "propagate more NPCs walking, going about their day, to more
    /// of the city"; whole city, follow the clock, scale with the setting). Each ring side, quarter and the palace precinct
    /// gets its own people when you first come near it; they live under that district, so they hide with it and cost
    /// nothing far away. They stroll short legs over open, level ground only: every leg is checked by rays first (no walls,
    /// stalls, water, roofs or steps in the way), so they keep to streets, lanes, quays, yards and plazas. By day the
    /// markets are busy; at dusk some head for a front door and go in; at night only a few are about.
    /// </summary>
    public partial class LodgeCityScreen
    {
        class FolkInfo { public Rect area; public bool homeBound; public int legs; }
        readonly Dictionary<Walker, FolkInfo> folk = new Dictionary<Walker, FolkInfo>();
        List<Vector3> folkDoors;

        /// <summary>Where a district's townsfolk may walk: the ring band or the quarter itself, never the margin round it
        /// (that's someone else's district, whose houses may not be built yet). Null: no townsfolk there.</summary>
        Rect? FolkArea(District d)
        {
            var n = d.near;
            switch (d.name)
            {
                case "RingWestNorth": return Rect.MinMaxRect(-WallXW, -8f, -WallXW + 28f, WallZN);
                case "RingWestSouth": return Rect.MinMaxRect(-WallXW, WallZS, -WallXW + 28f, -18f);
                case "RingEastNorth": return Rect.MinMaxRect(WallX - 28f, -6f, WallX, WallZN);
                case "RingEastSouth": return Rect.MinMaxRect(WallX - 28f, WallZS, WallX, -24f);
                case "RingNorthWest": return Rect.MinMaxRect(-WallXW, WallZN - 28f, 0f, WallZN);
                case "RingNorthEast": return Rect.MinMaxRect(0f, WallZN - 28f, WallX, WallZN);
                case "RingSouthWest": return Rect.MinMaxRect(-WallXW, WallZS, 0f, WallZS + 28f);
                case "RingSouthEast": return Rect.MinMaxRect(0f, WallZS, WallX, WallZS + 28f);
                case "PottersQuarter": return Rect.MinMaxRect(SWx0, SWz0, SWx1, SWz1);
                case "FeatherQuarter": return Rect.MinMaxRect(NWx0, NWz0, NWx1, NWz1);
                case "MasonsQuarter": return Rect.MinMaxRect(n.xMin + 28f, n.yMin + 40f, n.xMax - 40f, n.yMax - 16f);
                case "FishersQuarter": return Rect.MinMaxRect(n.xMin + 30f, n.yMin + 20f, n.xMax - 40f, n.yMax - 30f);
                case "Palace": return Rect.MinMaxRect(PX0, PZ0, PX1, PZ1);
            }
            return null;
        }

        /// <summary>How many people a district gets: by the graphics setting, thinned by the time of day.</summary>
        int FolkCount(District d)
        {
            int q = Mathf.Clamp(Quality, 0, 2);
            float n = d.name == "Palace" ? (q == 0 ? 3 : q == 1 ? 5 : 7) : (q == 0 ? 6 : q == 1 ? 10 : 16);
            n *= tod == Tod.Day ? 1f : tod == Tod.Dusk ? 0.7f : tod == Tod.Dawn ? 0.6f : 0.25f;
            if (Settings.BatterySaver) n *= 0.5f;
            return Mathf.Max(d.name == "Palace" ? 1 : 2, Mathf.RoundToInt(n));
        }

        /// <summary>Called once, right after a district is built: its townsfolk, on open ground in their area.</summary>
        void SpawnDistrictFolk(District d)
        {
            var area = FolkArea(d);
            if (area == null) return;
            if (citizenRoot == null) { citizenRoot = new GameObject("Citizens").transform; citizenRoot.SetParent(world.transform, false); }   // the first district can come before BuildCitizens
            Physics.SyncTransforms();   // the district's colliders were just made
            var rng = new System.Random(d.name.GetHashCode() ^ 7919);
            var adults = Citizens.OfRole(CitizenRole.Adult);
            var kids = Citizens.OfRole(CitizenRole.Child);
            var servants = Citizens.OfRole(CitizenRole.Servant);
            if (adults.Count == 0) return;
            int count = FolkCount(d);
            // by day the ring markets draw a few more, who stay round the stalls
            var market = DistrictMarket(area.Value);
            int marketFolk = market != null && tod == Tod.Day ? Mathf.Max(2, count / 3) : 0;
            for (int i = 0; i < count + marketFolk; i++)
            {
                bool atMarket = i >= count;
                var r = atMarket ? new Rect(market.Value.x - 7f, market.Value.z - 7f, 14f, 14f) : area.Value;
                Vector3 at;
                if (!FindOpen(r, rng, out at)) continue;
                Citizens.Type type;
                if (d.name == "Palace" && servants.Count > 0) type = servants[rng.Next(servants.Count)];
                else if (tod != Tod.Night && kids.Count > 0 && rng.NextDouble() < 0.2) type = kids[rng.Next(kids.Count)];
                else type = adults[rng.Next(adults.Count)];
                var w = AddCitizen(type, at, rng);
                w.t.SetParent(d.root, true);
                w.y = at.y;
                if (type.role == CitizenRole.Child) w.speed = 1.1f + (float)rng.NextDouble() * 0.4f;
                if (tod == Tod.Night) w.speed *= 0.8f;
                folk[w] = new FolkInfo { area = r, homeBound = tod == Tod.Dusk && !atMarket && rng.NextDouble() < 0.4 };
            }
        }

        /// <summary>The ring market inside this area, if any (its middle, on the lane side of the courtyards).</summary>
        Vector3? DistrictMarket(Rect area)
        {
            var ms = new[] { RingWest.P(18f, (RWMarket.x + RWMarket.y) * 0.5f), RingEast.P(18f, (REMarket.x + REMarket.y) * 0.5f),
                             RingNorth.P(18f, (RNMarket.x + RNMarket.y) * 0.5f), RingSouth.P(18f, (RSMarket.x + RSMarket.y) * 0.5f) };
            foreach (var m in ms) if (area.Contains(new Vector2(m.x, m.z))) return m;
            return null;
        }

        static bool FindOpen(Rect r, System.Random rng, out Vector3 at)
        {
            for (int k = 0; k < 24; k++)
            {
                var p = new Vector3(r.xMin + (float)rng.NextDouble() * r.width, 0f, r.yMin + (float)rng.NextDouble() * r.height);
                float y;
                if (OpenGround(p, out y)) { at = new Vector3(p.x, y, p.z); return true; }
            }
            at = Vector3.zero;
            return false;
        }

        /// <summary>Level, walkable, open ground at x/z: the first thing straight down is a flat floor at street height
        /// (not a roof, a wall top or the water), with room to stand.</summary>
        static bool OpenGround(Vector3 p, out float y)
        {
            y = 0f;
            RaycastHit hit;
            if (!Physics.Raycast(new Vector3(p.x, 40f, p.z), Vector3.down, out hit, 60f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.point.y < -0.35f || hit.point.y > 1.4f || hit.normal.y < 0.9f) return false;
            y = hit.point.y;
            var b = new Vector3(p.x, y, p.z);
            return !Physics.CheckCapsule(b + Vector3.up * 0.6f, b + Vector3.up * 1.5f, 0.35f, ~0, QueryTriggerInteraction.Ignore);
        }

        /// <summary>A straight walk from a to b stays on open ground at the same level all the way.</summary>
        static bool ClearPath(Vector3 a, Vector3 b)
        {
            var d = b - a; d.y = 0f;
            int steps = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / 0.8f));
            for (int i = 1; i <= steps; i++)
            {
                float y;
                var p = a + d * (i / (float)steps);
                if (!OpenGround(p, out y) || Mathf.Abs(y - a.y) > 0.2f) return false;
            }
            return true;
        }

        /// <summary>A townsperson's next leg: a short stroll somewhere they can walk to in a straight line; at dusk the ones
        /// heading home make for a front door near them, and go in.</summary>
        bool NextFolkTarget(Walker w)
        {
            FolkInfo f;
            if (!folk.TryGetValue(w, out f)) return false;
            var at = w.t.position;
            f.legs++;
            if (f.homeBound && f.legs >= 3)
            {
                Vector3 door;
                if (NearDoor(at, out door)) { w.target = door; w.wait = 0f; f.homeBound = false; f.legs = -1000; return true; }   // legs < 0: going in
            }
            for (int k = 0; k < 8; k++)
            {
                var o = Random.insideUnitCircle * Random.Range(3f, 11f);
                var p = new Vector3(Mathf.Clamp(at.x + o.x, f.area.xMin, f.area.xMax), 0f, Mathf.Clamp(at.z + o.y, f.area.yMin, f.area.yMax));
                float y;
                if (!OpenGround(p, out y)) continue;
                p.y = y;
                if (Mathf.Abs(y - at.y) > 0.2f || !ClearPath(at, p)) continue;
                w.target = p;
                w.wait = Random.Range(2f, 7f);
                return true;
            }
            w.target = at; w.wait = Random.Range(1.5f, 3f);   // nowhere clear just now: wait and look again
            return true;
        }

        /// <summary>The nearest front door (a step out from a house's front) within reach along a clear path.</summary>
        bool NearDoor(Vector3 at, out Vector3 door)
        {
            door = at;
            if (folkDoors == null)
            {
                folkDoors = new List<Vector3>();
                foreach (var list in new[] { RingWestHouses(), RingEastHouses(), RingNorthHouses(), RingSouthHouses(), SWHouses(), NWHouses() })
                    foreach (var h in list) folkDoors.Add(h.front + Quaternion.Euler(0f, h.yaw, 0f) * new Vector3(0f, 0f, -0.9f));
            }
            var near = new List<Vector3>();
            foreach (var p in folkDoors)
            {
                var d = p - at; d.y = 0f;
                if (d.sqrMagnitude < 25f * 25f) near.Add(p);
            }
            near.Sort((a, b) => (a - at).sqrMagnitude.CompareTo((b - at).sqrMagnitude));
            bool found = false;
            for (int i = 0; i < near.Count && i < 5 && !found; i++)
            {
                float y;
                if (!OpenGround(near[i], out y) || Mathf.Abs(y - at.y) > 0.2f) continue;
                var q = new Vector3(near[i].x, y, near[i].z);
                if (!ClearPath(at, q)) continue;
                door = q; found = true;
            }
            return found;
        }

        /// <summary>At the end of a leg: someone who has reached their door goes in.</summary>
        bool FolkArrived(Walker w)
        {
            FolkInfo f;
            if (!folk.TryGetValue(w, out f) || f.legs >= 0) return false;
            w.t.gameObject.SetActive(false);
            return true;
        }
    }
}
