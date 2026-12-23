using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// A check of the 3D Lodge, run from the editor only (owner, 23 Dec: "check all the added characters ... integrated in the city without
    /// bugs and you can reach all of their unique locations"). With the Lodge open in Play mode, Aetherweave > Labs >
    /// Check Lodge Reachability builds every district, maps the walkable surfaces on a 0.5 m grid (room for the player's
    /// 1.75 m capsule), walks them outward from the palace terrace where you arrive (steps up to 0.55 m, walls and railings
    /// block), and checks every hero's day, night and afternoon spot and both seats of every outing: is there floor, is
    /// it free of walls, can you walk there. The report goes to Builds/LodgeAudit.txt and the Console.
    /// </summary>
    public partial class LodgeCityScreen
    {
        public static LodgeCityScreen Open { get; private set; }

        /// <summary>The Lodge that is open now, if its world still exists. Play mode here keeps statics between runs, so
        /// Open can still name the Lodge of an earlier run, long destroyed (the check then failed on it, 23 Dec).</summary>
        public static LodgeCityScreen OpenNow { get { return Open != null && Open.world != null ? Open : null; } }

        // the test body matches the player's controller (LodgeCityScreen: height 1.75, radius 0.32, step offset 0.42): it steps
        // up 0.42 m at most, and anything lower than that under its feet (a stair step, a kerb) doesn't block it. Earlier
        // versions stepped 0.55 m, read every stair as a wall (the body on one step touched the next) and let it slip
        // through gaps narrower than the player (23 Dec bug check)
        const float AGrid = 0.5f, AMin = -270f, AMax = 270f, ATop = 60f, ABottom = -1.2f, AStepUp = 0.42f, AFall = 8f;
        const float ABodyR = 0.3f, AKnee = AStepUp + ABodyR + 0.02f, AHead = 1.75f - 0.32f;

        public string RunReachAudit()
        {
            var t0 = Time.realtimeSinceStartup;
            // every district built and shown, so its colliders are there
            foreach (var d in districts)
            {
                if (!d.built)
                {
                    // built the way UpdateDistricts builds it: its townsfolk too, and its torches counted as its lights
                    d.built = true; d.root.gameObject.SetActive(true);
                    int before = torches.Count;
                    d.build(d.root);
                    SpawnDistrictFolk(d);
                    for (int i = before; i < torches.Count; i++) d.lights.Add(torches[i]);
                }
                d.root.gameObject.SetActive(true);
                d.shown = true;   // so putting things back afterwards (UpdateDistricts) really hides what's far away again
                if (d.far != null) d.far.gameObject.SetActive(false);   // its far-away stand-in would overlap the real thing
            }
            // the characters' capsules and the player's controller aren't walls
            var capsules = new List<Collider>();
            foreach (var c in world.GetComponentsInChildren<CapsuleCollider>(true)) if (c.enabled) { c.enabled = false; capsules.Add(c); }
            bool bodyWas = body.enabled; body.enabled = false;
            Physics.SyncTransforms();

            int n = Mathf.RoundToInt((AMax - AMin) / AGrid);
            var colStart = new int[n * n + 1];
            var ys = new List<float>(n * n);
            var hits = new RaycastHit[24];
            var over = new Collider[8];
            float cosLimit = Mathf.Cos(50f * Mathf.Deg2Rad);
            var crowders = new Dictionary<string, int>();
            var crowderAt = new Dictionary<string, Vector3>();
            for (int iz = 0; iz < n; iz++)
                for (int ix = 0; ix < n; ix++)
                {
                    colStart[iz * n + ix] = ys.Count;
                    float x = AMin + (ix + 0.5f) * AGrid, z = AMin + (iz + 0.5f) * AGrid;
                    int k = Physics.RaycastNonAlloc(new Vector3(x, ATop, z), Vector3.down, hits, ATop - ABottom + 0.1f, ~0, QueryTriggerInteraction.Ignore);
                    if (k == 0) continue;
                    var found = new List<float>();
                    for (int h = 0; h < k; h++)
                    {
                        if (hits[h].normal.y < cosLimit) continue;
                        float y = hits[h].point.y;
                        if (y < ABottom) continue;
                        var p = new Vector3(x, y, z);
                        int o = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * AKnee, p + Vector3.up * AHead, ABodyR, over, ~0, QueryTriggerInteraction.Ignore);
                        if (o > 0)
                        {
                            // no room to stand: note what fills the space, if it isn't the surface that was hit
                            for (int q = 0; q < o; q++)
                            {
                                if (over[q] == hits[h].collider) continue;
                                var tr = over[q].transform;
                                string key = (tr.parent != null ? tr.parent.name + "/" : "") + tr.name;
                                int cnt; crowders.TryGetValue(key, out cnt); crowders[key] = cnt + 1;
                                if (cnt == 0) crowderAt[key] = p;
                                break;
                            }
                            continue;
                        }
                        bool dup = false; foreach (var f in found) if (Mathf.Abs(f - y) < 0.05f) dup = true;
                        if (!dup) found.Add(y);
                    }
                    found.Sort();
                    ys.AddRange(found);
                }
            colStart[n * n] = ys.Count;

            // walk outward from where you arrive (the palace terrace)
            var reach = new bool[ys.Count];
            int start = Nearest(new Vector3(0f, Upper, 20.5f), n, colStart, ys, 0.6f);
            var queue = new Queue<int>();
            var colOf = new int[ys.Count];
            for (int c = 0; c < n * n; c++) for (int i = colStart[c]; i < colStart[c + 1]; i++) colOf[i] = c;
            if (start >= 0) { reach[start] = true; queue.Enqueue(start); }
            int[] dx = { 1, -1, 0, 0 }, dz = { 0, 0, 1, -1 };
            var blockers = new Dictionary<string, int>();
            var blockerAt = new Dictionary<string, Vector3>();
            while (queue.Count > 0)
            {
                int s = queue.Dequeue();
                int c = colOf[s], ix = c % n, iz = c / n;
                float y = ys[s];
                var a = new Vector3(AMin + (ix + 0.5f) * AGrid, y, AMin + (iz + 0.5f) * AGrid);
                for (int d = 0; d < 4; d++)
                {
                    int jx = ix + dx[d], jz = iz + dz[d];
                    if (jx < 0 || jz < 0 || jx >= n || jz >= n) continue;
                    int cj = jz * n + jx;
                    for (int j = colStart[cj]; j < colStart[cj + 1]; j++)
                    {
                        if (reach[j]) continue;
                        float dy = ys[j] - y;
                        if (dy < -AFall) continue;
                        if (dy > AStepUp)
                        {
                            // a stair is finer than the 0.5 m grid (0.25 m steps every 0.3 m): two neighbouring places can be two
                            // steps apart. It counts if the surface halfway between is a step up from here and a step down from there
                            if (dy > 2f * AStepUp) continue;
                            RaycastHit mh;
                            var mid = new Vector3(a.x + dx[d] * AGrid * 0.5f, ys[j] + 0.3f, a.z + dz[d] * AGrid * 0.5f);
                            if (!Physics.Raycast(mid, Vector3.down, out mh, dy + 0.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                            if (mh.point.y - y > AStepUp + 0.01f || ys[j] - mh.point.y > AStepUp + 0.01f) continue;
                        }
                        var b = new Vector3(a.x + dx[d] * AGrid, ys[j], a.z + dz[d] * AGrid);
                        float hy = Mathf.Max(y, ys[j]);
                        RaycastHit lh;
                        // the whole body moves from one place to the next, above the height it can step over
                        var mv = new Vector3(dx[d], 0f, dz[d]);
                        if (Physics.CapsuleCast(new Vector3(a.x, hy + AKnee, a.z), new Vector3(a.x, hy + AHead, a.z), ABodyR - 0.02f, mv, out lh, AGrid, ~0, QueryTriggerInteraction.Ignore))
                        {
                            // note what stops the walk: a list of the colliders met most often at the edge of the walked area
                            var tr = lh.collider.transform;
                            string key = (tr.parent != null ? tr.parent.name + "/" : "") + tr.name;
                            int cnt; blockers.TryGetValue(key, out cnt); blockers[key] = cnt + 1;
                            if (cnt == 0) blockerAt[key] = lh.point;
                            continue;
                        }
                        reach[j] = true; queue.Enqueue(j);
                    }
                }
            }

            // every hero's spots and every outing's seats
            var sb = new StringBuilder();
            var failing = new List<Vector3>();
            var detail = new List<string>();
            var notes = new StringBuilder();   // places that are fine as they are, listed but not counted
            int bad = 0, checkedN = 0;
            System.Action<string, Vector3, bool> check = (what, p, needWalk) =>
            {
                checkedN++;
                int i = Nearest(p, n, colStart, ys, 0.45f);
                // an outing's seat is where it puts you, not a grid place: a narrow ledge can be finer than the 0.5 m grid,
                // so a seat counts if a body fits at that exact point, standing on something
                bool seatFits = false;
                if (i < 0 && !needWalk)
                {
                    RaycastHit fh;
                    if (Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out fh, 0.8f, ~0, QueryTriggerInteraction.Ignore)
                        && Physics.OverlapCapsuleNonAlloc(fh.point + Vector3.up * AKnee, fh.point + Vector3.up * AHead, ABodyR - 0.04f, over, ~0, QueryTriggerInteraction.Ignore) == 0)
                        seatFits = true;
                }
                string res = seatFits ? null : i < 0 ? "NO FLOOR or blocked by a wall" : !reach[i] && needWalk ? "can't be reached on foot" : null;
                if (res != null && what == "outing bath (him)") { notes.AppendLine("  outing bath (him): in the pool, by design"); res = null; }
                if (res != null && detail.Count < 40)
                {
                    // what the map saw there: each surface under the spot, and what crowds a body standing on it
                    var dl = new StringBuilder("  " + what + ":");
                    int kk = Physics.RaycastNonAlloc(new Vector3(p.x, ATop, p.z), Vector3.down, hits, ATop - ABottom + 0.1f, ~0, QueryTriggerInteraction.Ignore);
                    for (int h = 0; h < kk; h++)
                    {
                        float y = hits[h].point.y;
                        if (Mathf.Abs(y - p.y) > 1.2f) continue;
                        dl.Append(" [" + hits[h].collider.name + " @" + y.ToString("0.00") + " n" + hits[h].normal.y.ToString("0.00"));
                        var fp = new Vector3(p.x, y, p.z);
                        int o2 = Physics.OverlapCapsuleNonAlloc(fp + Vector3.up * AKnee, fp + Vector3.up * AHead, ABodyR, over, ~0, QueryTriggerInteraction.Ignore);
                        for (int q = 0; q < o2; q++) dl.Append(" crowd:" + (over[q].transform.parent != null ? over[q].transform.parent.name + "/" : "") + over[q].name);
                        int ni = Nearest(fp, n, colStart, ys, 0.45f);
                        dl.Append(ni < 0 ? " nocell" : reach[ni] ? " walked" : " cell-not-walked");
                        dl.Append("]");
                    }
                    detail.Add(dl.ToString());
                }
                if (res != null) { bad++; failing.Add(p); sb.AppendLine("  " + what + " at " + p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0") + ": " + res); }
            };
            foreach (var c in Game.DB.characters)
            {
                if (c == null || Game.Card(c.id) != c.id) continue;
                check(c.id + " day spot", Spot(c.id, false).at, true);
                check(c.id + " night spot", Spot(c.id, true).at, true);
            }
            for (int i = 0; i < AfternoonSpots.Length; i++) check("afternoon spot " + i, AfternoonSpots[i], true);
            // every named place (rooms, homes, markets, gates): somewhere inside it, at its own heights, can be walked to
            foreach (var room in namedRooms)
            {
                checkedN++;
                bool got = false, floor = false;
                int cx0 = Mathf.FloorToInt((room.area.xMin - AMin) / AGrid), cx1 = Mathf.FloorToInt((room.area.xMax - AMin) / AGrid);
                int cz0 = Mathf.FloorToInt((room.area.yMin - AMin) / AGrid), cz1 = Mathf.FloorToInt((room.area.yMax - AMin) / AGrid);
                for (int iz = Mathf.Max(0, cz0); iz <= Mathf.Min(n - 1, cz1) && !got; iz++)
                    for (int ix = Mathf.Max(0, cx0); ix <= Mathf.Min(n - 1, cx1) && !got; ix++)
                    {
                        int c = iz * n + ix;
                        for (int i = colStart[c]; i < colStart[c + 1]; i++)
                            if (ys[i] >= room.y0 && ys[i] <= room.y1) { floor = true; if (reach[i]) { got = true; break; } }
                    }
                if (!got && room.name == "Reyn's Camp") { notes.AppendLine("  place \"Reyn's Camp\": reached by canoe from the canal pier, by design"); continue; }
                if (!got)
                {
                    bad++;
                    var rc = room.area.center;
                    sb.AppendLine("  place \"" + room.name + "\" (x " + room.area.xMin.ToString("0") + ".." + room.area.xMax.ToString("0") + ", z " + room.area.yMin.ToString("0") + ".." + room.area.yMax.ToString("0") + ", y " + room.y0.ToString("0.0") + ".." + room.y1.ToString("0.0") + "): " + (floor ? "has floor, but none of it can be walked to" : "no room to stand anywhere inside"));
                    failing.Add(new Vector3(rc.x, room.y0 < 0f ? 0f : room.y0, rc.y));
                }
            }
            foreach (var o in Outings)
            {
                if (o.boat) continue;   // you sit in a canoe on the water
                check("outing " + o.id + " (you)", o.you, false);   // an outing takes you there: it needs floor and room, not a path
                check("outing " + o.id + " (him)", o.him, false);
            }

            // put things back
            foreach (var c in capsules) if (c != null) c.enabled = true;
            body.enabled = bodyWas;
            UpdateDistricts(0f, true);
            int walk = 0; float rx0 = 1e9f, rx1 = -1e9f, rz0 = 1e9f, rz1 = -1e9f;
            for (int i = 0; i < reach.Length; i++)
                if (reach[i]) { walk++; int c = colOf[i]; float x = AMin + (c % n + 0.5f) * AGrid, z = AMin + (c / n + 0.5f) * AGrid; rx0 = Mathf.Min(rx0, x); rx1 = Mathf.Max(rx1, x); rz0 = Mathf.Min(rz0, z); rz1 = Mathf.Max(rz1, z); }
            string head = "Lodge reachability (" + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "): " + checkedN + " spots checked, " + bad + " problems. "
                + ys.Count + " standing places mapped, " + walk + " reachable on foot from the palace terrace (x " + rx0.ToString("0") + ".." + rx1.ToString("0") + ", z " + rz0.ToString("0") + ".." + rz1.ToString("0") + "). " + (Time.realtimeSinceStartup - t0).ToString("0.0") + " s.";
            var top = new List<KeyValuePair<string, int>>(blockers);
            top.Sort((u, v) => v.Value.CompareTo(u.Value));
            var bl = new StringBuilder("What stops the walk most often (collider, times, first place met):\n");
            for (int i = 0; i < top.Count && i < 25; i++)
            {
                var q = blockerAt[top[i].Key];
                bl.AppendLine("  " + top[i].Key + "  x" + top[i].Value + "  at " + q.x.ToString("0.0") + ", " + q.y.ToString("0.0") + ", " + q.z.ToString("0.0"));
            }
            var top2 = new List<KeyValuePair<string, int>>(crowders);
            top2.Sort((u, v) => v.Value.CompareTo(u.Value));
            bl.AppendLine("What leaves no room to stand on a floor most often (collider, places, first place):");
            for (int i = 0; i < top2.Count && i < 30; i++)
            {
                var q = crowderAt[top2[i].Key];
                bl.AppendLine("  " + top2[i].Key + "  x" + top2[i].Value + "  at " + q.x.ToString("0.0") + ", " + q.y.ToString("0.0") + ", " + q.z.ToString("0.0"));
            }
            // small maps of the floor near y 0: '.' walked, 'o' mapped but not walked, '#' no room to stand
            System.Action<string, float, float, float, float, float> map = (name, x0, x1, z0, z1, fy) =>
            {
                bl.AppendLine("Map: " + name + " (x " + x0 + ".." + x1 + " left to right, z " + z1 + " at top down to " + z0 + ", floor near " + fy + ")");
                for (float pz = z1; pz >= z0; pz -= AGrid)
                {
                    var row = new StringBuilder("  ");
                    for (float px = x0; px <= x1; px += AGrid)
                    {
                        int ix = Mathf.FloorToInt((px - AMin) / AGrid), iz = Mathf.FloorToInt((pz - AMin) / AGrid);
                        int c = iz * n + ix; char ch = '#';
                        for (int i = colStart[c]; i < colStart[c + 1]; i++) if (Mathf.Abs(ys[i] - fy) < 0.6f) ch = reach[i] ? '.' : 'o';
                        row.Append(ch);
                    }
                    bl.AppendLine(row.ToString() + "  z " + pz.ToString("0.0"));
                }
            };
            map("the causeway's end and the temple plaza", -14f, 14f, -56f, -40f, 0f);
            map("the market by the tavern", 26f, 45f, 8f, 25f, 0f);
            bl.AppendLine("At each failing spot (surface hit, normal, what crowds a body there, and whether the map has it):");
            foreach (var dline in detail) bl.AppendLine(dline);
            // the floor under a few failing spots, as the map saw it
            bl.AppendLine("Under the first failing spots (heights mapped in that column):");
            int shown = 0;
            foreach (var pt in failing)
            {
                if (shown++ >= 12) break;
                int ix = Mathf.FloorToInt((pt.x - AMin) / AGrid), iz = Mathf.FloorToInt((pt.z - AMin) / AGrid);
                var line = new StringBuilder("  " + pt.x.ToString("0.0") + ", " + pt.y.ToString("0.0") + ", " + pt.z.ToString("0.0") + ": ");
                if (ix >= 0 && iz >= 0 && ix < n && iz < n) { int c = iz * n + ix; for (int i = colStart[c]; i < colStart[c + 1]; i++) line.Append(ys[i].ToString("0.00") + (reach[i] ? "(walked) " : " ")); }
                int k2 = Physics.RaycastNonAlloc(new Vector3(pt.x, ATop, pt.z), Vector3.down, hits, ATop - ABottom + 0.1f, ~0, QueryTriggerInteraction.Ignore);
                line.Append(" | hits:");
                for (int h = 0; h < k2; h++) line.Append(" " + hits[h].collider.name + "@" + hits[h].point.y.ToString("0.00"));
                bl.AppendLine(line.ToString());
            }
            string report = head + "\n" + (bad == 0 ? "  Every spot has floor, room to stand, and can be walked to.\n" : sb.ToString()) + (notes.Length > 0 ? "Fine as they are (not counted):\n" + notes : "") + "\n" + bl;
            try
            {
                string dir = System.IO.Path.Combine(Application.dataPath, "../Builds");
                System.IO.Directory.CreateDirectory(dir);
                System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "LodgeAudit.txt"), report);
            }
            catch (System.Exception e) { Debug.LogWarning("Lodge audit: couldn't write the report: " + e.Message); }
            if (bad == 0) Debug.Log(report); else Debug.LogWarning(report);
            return head;
        }

        /// <summary>The standing place nearest p (its column or the eight round it) within maxDy of its height, or -1.</summary>
        static int Nearest(Vector3 p, int n, int[] colStart, List<float> ys, float maxDy)
        {
            int ix = Mathf.FloorToInt((p.x - AMin) / AGrid), iz = Mathf.FloorToInt((p.z - AMin) / AGrid);
            int best = -1; float bestD = float.MaxValue;
            for (int oz = -1; oz <= 1; oz++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int jx = ix + ox, jz = iz + oz;
                    if (jx < 0 || jz < 0 || jx >= n || jz >= n) continue;
                    int c = jz * n + jx;
                    for (int i = colStart[c]; i < colStart[c + 1]; i++)
                    {
                        float dy = Mathf.Abs(ys[i] - p.y);
                        if (dy > maxDy) continue;
                        float d = dy + (Mathf.Abs(ox) + Mathf.Abs(oz)) * 0.2f;
                        if (d < bestD) { bestD = d; best = i; }
                    }
                }
            return best;
        }
    }
}
