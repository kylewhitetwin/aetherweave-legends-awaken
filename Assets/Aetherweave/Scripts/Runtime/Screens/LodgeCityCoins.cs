using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>
    /// The sun coins of 3rd Person Mode: gold sun medallions across the heart of Tonatitlan (the courtyard and
    /// causeway, the palace and its precinct, the temple, the market, the streets and canals), 150 in value:
    /// 100 coins worth 1 and one big sun worth 10 in each of the five areas.
    ///
    /// Where they go is worked out from the city itself when the mode opens, so they follow the map as it
    /// changes: the ground is sampled every metre (every floor, roof and step), linked to its neighbours where
    /// Tezca can walk, climb a step, drop or jump (up to 1.25 m, which takes the double jump), and only places he
    /// can reach from where he starts are used. Then, in each area: a quarter of the coins on the hard spots (ones
    /// only a jump gets you to), a fifth under roofs and in rooms, some trails of five along open paving, the rest
    /// scattered, and the big sun on the highest hard spot. The choice hangs on each spot's own position, so a
    /// change in one corner of the city moves only the coins there.
    ///
    /// Collected coins are remembered (Save.tpCoins, by position); the Home button shows how many you have.
    /// Clearing an area gets a banner; all of them, a one-time prize of 300 Aether Gems. With fewer than 10 coins
    /// left, a compass points to the nearest.
    /// </summary>
    public partial class LodgeCityScreen
    {
        class Coin { public string id; public int zone; public Vector3 at; public bool big, got; public Transform t; public float seed; }
        readonly List<Coin> coins = new List<Coin>();
        static readonly string[] CoinZoneNames = { "Courtyard", "Palace", "Temple", "Market", "Streets and Canals" };
        static readonly int[] CoinQuota = { 18, 30, 22, 15, 15 };
        public const int TpPrizeGems = 300;
        int coinTotal, coinGot;
        Transform coinRoot;
        Material mCoin;
        Text coinText, compassText;
        RectTransform compass, compassArrow;

        static int CoinZone(Vector3 p)
        {
            if (p.z > 36f) return 1;
            if (p.z < -46f) return 2;
            if (p.x > 20.4f) return 3;
            if (p.x < -20.4f) return 4;
            if (p.z > 14f) return 1;
            return 0;
        }

        /// <summary>How many coins Save.tpCoins holds, by value (the Home button's count).</summary>
        public static int SavedCoinValue()
        {
            int v = 0;
            foreach (var id in Game.Save.tpCoins) v += id.StartsWith("S") ? 10 : 1;
            return v;
        }

        // ---------------------------------------------------------------------
        // the scan: where can Tezca get to?
        // ---------------------------------------------------------------------

        const float ScanX0 = -48f, ScanX1 = 48f, ScanZ0 = -116f, ScanZ1 = 104f;
        const float StepUp = 0.45f, StairUp = 1.0f, JumpUp = 1.25f, DropMax = 8f;

        void ScanCoins()
        {
            coins.Clear();
            coinRoot = new GameObject("SunCoins").transform;
            coinRoot.SetParent(world.transform, false);
            mCoin = RenderKit.Lit(null, new Color(1f, 0.8f, 0.32f), 0.66f, 0.85f);
            RenderKit.Emit(mCoin, new Color(0.75f, 0.48f, 0.12f));

            bool was = body.enabled;
            body.enabled = false;            // his own capsule mustn't count
            Physics.SyncTransforms();
            try { PlaceCoins(); }
            catch (Exception e) { Debug.LogWarning("Sun coins: " + e.Message); }
            body.enabled = was;

            coinTotal = 0; coinGot = 0;
            var saved = new HashSet<string>(Game.Save.tpCoins);
            foreach (var c in coins)
            {
                int v = c.big ? 10 : 1;
                coinTotal += v;
                if (saved.Contains(c.id)) { c.got = true; coinGot += v; if (c.t != null) c.t.gameObject.SetActive(false); }
            }
            if (coinTotal > 0) Game.Save.tpTotal = coinTotal;
        }

        void PlaceCoins()
        {
            int nx = Mathf.RoundToInt(ScanX1 - ScanX0) + 1, nz = Mathf.RoundToInt(ScanZ1 - ScanZ0) + 1;
            var cols = new List<int>[nx * nz];
            var nodeX = new List<int>(); var nodeZ = new List<int>(); var nodeY = new List<float>(); var nodeDistrict = new List<int>();
            var hits = new RaycastHit[24];

            // 1. every standable surface: faces up, dry, with room for him above
            for (int ix = 0; ix < nx; ix++)
                for (int iz = 0; iz < nz; iz++)
                {
                    float x = ScanX0 + ix, z = ScanZ0 + iz;
                    int n = Physics.RaycastNonAlloc(new Vector3(x, 60f, z), Vector3.down, hits, 70f, ~0, QueryTriggerInteraction.Ignore);
                    for (int h = 0; h < n; h++)
                    {
                        var hit = hits[h];
                        if (hit.normal.y < 0.7f || hit.point.y < WaterY + 0.35f) continue;
                        var p = hit.point;
                        if (Physics.CheckCapsule(p + Vector3.up * 0.46f, p + Vector3.up * 1.6f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                        var list = cols[ix * nz + iz];
                        if (list == null) cols[ix * nz + iz] = list = new List<int>(2);
                        bool dup = false;
                        foreach (var k in list) if (Mathf.Abs(nodeY[k] - p.y) < 0.3f) { dup = true; break; }
                        if (dup) continue;
                        list.Add(nodeY.Count);
                        nodeX.Add(ix); nodeZ.Add(iz); nodeY.Add(p.y);
                        nodeDistrict.Add(DistrictOf(hit.collider != null ? hit.collider.transform : null));
                    }
                }
            int count = nodeY.Count;
            if (count == 0) return;

            // 2. links to the next metre east and north (each way: walk 0, jump 1)
            var links = new List<int>[count];
            for (int a = 0; a < count; a++)
            {
                int ix = nodeX[a], iz = nodeZ[a];
                for (int dir = 0; dir < 2; dir++)
                {
                    int jx = ix + (dir == 0 ? 1 : 0), jz = iz + (dir == 1 ? 1 : 0);
                    if (jx >= nx || jz >= nz) continue;
                    var other = cols[jx * nz + jz];
                    if (other == null) continue;
                    foreach (int b in other)
                    {
                        float ya = nodeY[a], yb = nodeY[b];
                        float dy = yb - ya;
                        if (Mathf.Abs(dy) > DropMax) continue;
                        float top = Mathf.Max(ya, yb);
                        var pa = new Vector3(ScanX0 + ix, 0f, ScanZ0 + iz);
                        var pb = new Vector3(ScanX0 + jx, 0f, ScanZ0 + jz);
                        RaycastHit lh;
                        if (Physics.Linecast(new Vector3(pa.x, top + 0.5f, pa.z), new Vector3(pb.x, top + 0.5f, pb.z), out lh, ~0, QueryTriggerInteraction.Ignore)) continue;
                        if (Physics.Linecast(new Vector3(pa.x, top + 1.45f, pa.z), new Vector3(pb.x, top + 1.45f, pb.z), out lh, ~0, QueryTriggerInteraction.Ignore)) continue;
                        int lo = dy >= 0f ? a : b, hi = dy >= 0f ? b : a;
                        float rise = Mathf.Abs(dy);
                        int upCost = -1;
                        if (rise <= StepUp) upCost = 0;
                        else if (rise <= StairUp && Stair(pa, pb, Mathf.Min(ya, yb), top)) upCost = 0;
                        else if (rise <= JumpUp) upCost = 1;
                        // down is always a walk (a step or a drop); up only as far as he can climb or jump
                        Link(links, hi, lo, 0);
                        if (upCost >= 0) Link(links, lo, hi, upCost);
                    }
                }
            }

            // 3. what's reachable from where he starts (the terrace) and from the courtyard, counting the jumps
            var jumps = new int[count];
            for (int i = 0; i < count; i++) jumps[i] = int.MaxValue;
            var queue = new LinkedList<int>();
            foreach (var seed in new[] { new Vector3(0f, Upper, 20.5f), new Vector3(0f, 0f, -6f) })
            {
                int s = NearestNode(cols, nz, nodeY, seed);
                if (s >= 0 && jumps[s] != 0) { jumps[s] = 0; queue.AddLast(s); }
            }
            while (queue.Count > 0)
            {
                int a = queue.First.Value; queue.RemoveFirst();
                if (links[a] == null) continue;
                foreach (int e in links[a])
                {
                    int b = e >> 1, c = jumps[a] + (e & 1);
                    if (c >= jumps[b]) continue;
                    jumps[b] = c;
                    if ((e & 1) == 0) queue.AddFirst(b); else queue.AddLast(b);
                }
            }

            // 4. sort the reachable spots into the five areas
            var byZone = new List<int>[5];
            for (int z = 0; z < 5; z++) byZone[z] = new List<int>();
            var covered = new bool[count];
            RaycastHit uh;
            for (int i = 0; i < count; i++)
            {
                if (jumps[i] == int.MaxValue) continue;
                var p = new Vector3(ScanX0 + nodeX[i], nodeY[i], ScanZ0 + nodeZ[i]);
                covered[i] = Physics.Raycast(p + Vector3.up * 1.8f, Vector3.up, out uh, 7f, ~0, QueryTriggerInteraction.Ignore);
                byZone[CoinZone(p)].Add(i);
            }

            var picked = new List<Vector3>();
            for (int z = 0; z < 5; z++)
            {
                var cand = byZone[z];
                if (cand.Count == 0) continue;
                // each spot's own lot (from its position), so the order doesn't shift when another corner changes
                var lot = new Dictionary<int, float>();
                foreach (int i in cand) lot[i] = Lot(nodeX[i], Mathf.RoundToInt(nodeY[i] * 2f), nodeZ[i], z);
                cand.Sort((a, b) => lot[a].CompareTo(lot[b]));

                // the big sun: the highest spot that takes a jump, else the highest under the sky, else the highest
                int best = -1; float bestScore = float.MinValue;
                foreach (int i in cand)
                {
                    float score = nodeY[i] + (jumps[i] > 0 ? 50f : 0f) + (covered[i] ? 0f : 5f) + lot[i];
                    if (score > bestScore) { bestScore = score; best = i; }
                }
                if (best >= 0) AddCoin(best, true, z, nodeX, nodeY, nodeZ, nodeDistrict, picked);

                int quota = CoinQuota[z], placed = 0;
                int hard = Mathf.RoundToInt(quota * 0.25f), hidden = Mathf.RoundToInt(quota * 0.2f), trails = Mathf.FloorToInt(quota * 0.35f / 5f);
                // hard spots
                foreach (int i in cand)
                {
                    if (hard <= 0 || placed >= quota) break;
                    if (jumps[i] == 0 || !Clear(nodeX[i], nodeY[i], nodeZ[i], picked, 5f)) continue;
                    AddCoin(i, false, z, nodeX, nodeY, nodeZ, nodeDistrict, picked); hard--; placed++;
                }
                // under roofs and in rooms
                foreach (int i in cand)
                {
                    if (hidden <= 0 || placed >= quota) break;
                    if (!covered[i] || jumps[i] > 0 || !Clear(nodeX[i], nodeY[i], nodeZ[i], picked, 5f)) continue;
                    AddCoin(i, false, z, nodeX, nodeY, nodeZ, nodeDistrict, picked); hidden--; placed++;
                }
                // trails of five, two metres apart, along open level paving
                foreach (int i in cand)
                {
                    if (trails <= 0 || placed + 5 > quota) break;
                    if (covered[i] || jumps[i] > 0) continue;
                    int d0 = (int)(lot[i] * 8f) % 4;
                    for (int k = 0; k < 4 && trails > 0; k++)
                    {
                        var trail = Trail(i, (d0 + k) % 4, cols, nz, nx, nodeX, nodeY, nodeZ, jumps, covered, picked);
                        if (trail == null) continue;
                        foreach (int t in trail) AddCoin(t, false, z, nodeX, nodeY, nodeZ, nodeDistrict, picked);
                        placed += 5; trails--;
                        break;
                    }
                }
                // the rest, scattered (closer together if the area runs short)
                foreach (float gap in new[] { 6f, 3.5f, 2f })
                    foreach (int i in cand)
                    {
                        if (placed >= quota) break;
                        if (!Clear(nodeX[i], nodeY[i], nodeZ[i], picked, gap)) continue;
                        AddCoin(i, false, z, nodeX, nodeY, nodeZ, nodeDistrict, picked); placed++;
                    }
            }
        }

        static void Link(List<int>[] links, int from, int to, int cost)
        {
            if (links[from] == null) links[from] = new List<int>(4);
            links[from].Add(to << 1 | cost);
        }

        /// <summary>Steps between two samples a metre apart: ground halfway up, so it's a stair and not a wall.</summary>
        static bool Stair(Vector3 a, Vector3 b, float low, float high)
        {
            var mid = (a + b) * 0.5f;
            RaycastHit h;
            if (!Physics.Raycast(new Vector3(mid.x, high + 0.3f, mid.z), Vector3.down, out h, high - low + 0.6f, ~0, QueryTriggerInteraction.Ignore)) return false;
            return h.point.y > low + 0.1f && h.point.y < high - 0.1f;
        }

        int DistrictOf(Transform t)
        {
            if (t == null) return -1;
            for (int i = 0; i < districts.Count; i++) if (districts[i].root != null && t.IsChildOf(districts[i].root)) return i;
            return -1;
        }

        static int NearestNode(List<int>[] cols, int nz, List<float> nodeY, Vector3 p)
        {
            int ix = Mathf.RoundToInt(p.x - ScanX0), iz = Mathf.RoundToInt(p.z - ScanZ0);
            int best = -1; float bestD = float.MaxValue;
            for (int dx = -2; dx <= 2; dx++)
                for (int dz = -2; dz <= 2; dz++)
                {
                    int x = ix + dx, z = iz + dz;
                    if (x < 0 || z < 0 || z >= nz || (x * nz + z) >= cols.Length) continue;
                    var list = cols[x * nz + z];
                    if (list == null) continue;
                    foreach (int k in list)
                    {
                        float d = Mathf.Abs(nodeY[k] - p.y) * 4f + Mathf.Abs(dx) + Mathf.Abs(dz);
                        if (Mathf.Abs(nodeY[k] - p.y) < 0.8f && d < bestD) { bestD = d; best = k; }
                    }
                }
            return best;
        }

        static float Lot(int x, int y, int z, int salt)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(z * 83492791) ^ (uint)(salt * 2654435761u);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return (h & 0xffffff) / 16777216f;
            }
        }

        static bool Clear(int ix, float y, int iz, List<Vector3> picked, float gap)
        {
            var p = new Vector3(ScanX0 + ix, y, ScanZ0 + iz);
            foreach (var q in picked) if ((q - p).sqrMagnitude < gap * gap) return false;
            return true;
        }

        /// <summary>Five spots two metres apart in a straight line (0 east, 1 north, 2 west, 3 south), all level with
        /// the last, reachable without a jump, open to the sky and clear of other coins; null if the line won't fit.</summary>
        static List<int> Trail(int start, int dir, List<int>[] cols, int nz, int nx, List<int> nodeX, List<float> nodeY, List<int> nodeZ, int[] jumps, bool[] covered, List<Vector3> picked)
        {
            int dx = dir == 0 ? 1 : dir == 2 ? -1 : 0, dz = dir == 1 ? 1 : dir == 3 ? -1 : 0;
            var trail = new List<int> { start };
            int cur = start;
            if (!Clear(nodeX[start], nodeY[start], nodeZ[start], picked, 5f)) return null;
            for (int step = 1; step <= 8; step++)
            {
                int x = nodeX[start] + dx * step, z = nodeZ[start] + dz * step;
                if (x < 0 || z < 0 || x >= nx || z >= nz) return null;
                var list = cols[x * nz + z];
                if (list == null) return null;
                int next = -1;
                foreach (int k in list) if (Mathf.Abs(nodeY[k] - nodeY[cur]) < StepUp && jumps[k] == 0) { next = k; break; }
                if (next < 0) return null;
                cur = next;
                if (step % 2 == 0)
                {
                    if (covered[cur] || !Clear(nodeX[cur], nodeY[cur], nodeZ[cur], picked, 3f)) return null;
                    trail.Add(cur);
                }
            }
            return trail.Count == 5 ? trail : null;
        }

        void AddCoin(int i, bool big, int zone, List<int> nodeX, List<float> nodeY, List<int> nodeZ, List<int> nodeDistrict, List<Vector3> picked)
        {
            var ground = new Vector3(ScanX0 + nodeX[i], nodeY[i], ScanZ0 + nodeZ[i]);
            picked.Add(ground);
            var c = new Coin
            {
                id = (big ? "S" : "c") + Mathf.RoundToInt(ground.x) + "," + Mathf.RoundToInt(ground.y * 2f) + "," + Mathf.RoundToInt(ground.z),
                zone = zone, big = big, at = ground + Vector3.up * (big ? 1.3f : 0.95f), seed = Lot(nodeX[i], 0, nodeZ[i], 7) * 6.3f
            };
            int d = nodeDistrict[i];
            var parent = d >= 0 ? districts[d].root : coinRoot;   // inside a district, it hides with it
            c.t = MakeCoin(parent, big);
            c.t.position = c.at;
            coins.Add(c);
        }

        static Mesh coinRing, coinFace, sunRays;

        Transform MakeCoin(Transform parent, bool big)
        {
            if (coinRing == null) coinRing = Meshes.Gear(0.26f, 0.05f, 12);
            if (coinFace == null) coinFace = Meshes.Cylinder(0.205f, 0.05f, 24, 1f);
            var go = new GameObject(big ? "BigSun" : "SunCoin");
            go.transform.SetParent(parent, false);
            var ring = Piece("Ring", coinRing, mCoin, go.transform);
            ring.transform.localPosition = new Vector3(0f, 0f, -0.025f);
            var face = Piece("Face", coinFace, mCoin, go.transform);
            face.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            face.transform.localPosition = new Vector3(0f, 0f, -0.025f);
            if (big)
            {
                if (sunRays == null) sunRays = Meshes.Gear(0.36f, 0.03f, 20);
                var rays = Piece("Rays", sunRays, mCoin, go.transform);
                rays.transform.localPosition = new Vector3(0f, 0f, -0.015f);
                go.transform.localScale = Vector3.one * 2.1f;
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        // ---------------------------------------------------------------------
        // the frame: spin, bob, pick up
        // ---------------------------------------------------------------------

        float coinCull;

        void UpdateCoins(float dt)
        {
            if (coins.Count == 0 || player == null) return;
            float t = Time.time;
            var chest = player.position + Vector3.up * 0.9f;
            var cp = cam.transform.position;
            coinCull -= dt;
            bool cull = coinCull <= 0f;
            if (cull) coinCull = 0.3f;
            foreach (var c in coins)
            {
                if (c.got || c.t == null) continue;
                if (cull)
                {
                    bool near = (c.at - cp).sqrMagnitude < 75f * 75f;
                    if (c.t.gameObject.activeSelf != near) c.t.gameObject.SetActive(near);
                }
                if (!c.t.gameObject.activeInHierarchy) continue;
                c.t.position = c.at + new Vector3(0f, Mathf.Sin(t * 2.2f + c.seed) * 0.08f, 0f);
                c.t.rotation = Quaternion.Euler(0f, t * (c.big ? 70f : 140f) + c.seed * 57f, 0f);
                float reach = c.big ? 1.4f : 0.95f;
                if ((c.at - chest).sqrMagnitude < reach * reach) Collect(c);
            }
        }

        void Collect(Coin c)
        {
            c.got = true;
            c.t.gameObject.SetActive(false);
            int v = c.big ? 10 : 1;
            coinGot += v;
            if (!Game.Save.tpCoins.Contains(c.id)) Game.Save.tpCoins.Add(c.id);
            AudioManager.I.Sfx(c.big ? "reveal4" : "coin");
            int n = c.big ? 22 : 8;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Spawn(mGlint, new Color(1f, 0.85f, 0.4f, 1f), c.at, new Vector3(Mathf.Cos(a) * (c.big ? 3f : 1.6f), Random.Range(1f, 2.6f), Mathf.Sin(a) * (c.big ? 3f : 1.6f)), c.big ? 0.26f : 0.16f, 0.6f, 3);
            }
            coinPulse = 1f;

            bool zoneDone = true;
            foreach (var o in coins) if (o.zone == c.zone && !o.got) { zoneDone = false; break; }
            if (coinGot >= coinTotal && coinTotal > 0 && !Game.Save.tpPrize)
            {
                Game.Save.tpPrize = true;
                Game.Save.gems += TpPrizeGems;
                AudioManager.I.Sfx("reveal5");
                ShowPlace("Every sun coin found!", "+" + TpPrizeGems + " Aether Gems");
            }
            else if (zoneDone) ShowPlace(CoinZoneNames[c.zone] + " complete", "Every sun coin here found");
            else if (c.big) ShowPlace("A big sun!", "+10 · " + coinGot + " of " + coinTotal);
            Game.Commit();
        }

        string CoinPlaceSub(Vector3 p)
        {
            int z = CoinZone(p), got = 0, all = 0;
            foreach (var c in coins) if (c.zone == z) { int v = c.big ? 10 : 1; all += v; if (c.got) got += v; }
            return all > 0 ? "Tonatitlan · " + got + " of " + all + " sun coins here" : "Tonatitlan";
        }

        // ---------------------------------------------------------------------
        // HUD: the counter and the compass
        // ---------------------------------------------------------------------

        float coinPulse;

        void BuildCoinHud()
        {
            var panel = UI.Image(hud, new Color(0.08f, 0.06f, 0.05f, 0.6f), UI.Rounded, "Coins");
            UI.Place(panel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -90), new Vector2(240, 58));
            panel.raycastTarget = false;
            var sun = Relic.Sun(panel.transform, 44, 6f);
            sun.anchorMin = sun.anchorMax = new Vector2(0, 0.5f); sun.anchoredPosition = new Vector2(32, 0);
            coinText = UI.Text(panel.transform, "", 26, UI.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Fill(coinText.rectTransform, 62, 0, 10, 0); coinText.raycastTarget = false;

            compass = UI.Node("Compass", hud);
            UI.Place(compass, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(220, 110));
            var disc = UI.Image(compass, new Color(0.08f, 0.06f, 0.05f, 0.5f), UI.Circle, "Disc");
            UI.Place(disc.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(72, 72)); disc.raycastTarget = false;
            compassArrow = UI.Node("Arrow", disc.transform);
            UI.Place(compassArrow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60));
            // a chevron: two short bars meeting at the top
            for (int s = -1; s <= 1; s += 2)
            {
                var bar = UI.Image(compassArrow, UI.GoldLight, UI.White, "Bar");
                bar.raycastTarget = false;
                var rt = bar.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(8, 30);
                rt.anchoredPosition = new Vector2(s * 8f, 6f);
                rt.localRotation = Quaternion.Euler(0f, 0f, s * 35f);
            }
            compassText = UI.Text(compass, "", 20, UI.Ink, TextAnchor.LowerCenter, true, FontStyle.Bold);
            UI.Fill(compassText.rectTransform, 0, 0, 0, 0); UI.Shadow(compassText, 2); compassText.raycastTarget = false;
            compass.gameObject.SetActive(false);
        }

        void UpdateCoinHud()
        {
            if (coinText == null) return;
            coinText.text = coinGot + " / " + coinTotal;
            coinPulse = Mathf.MoveTowards(coinPulse, 0f, Time.deltaTime * 3f);
            coinText.transform.localScale = Vector3.one * (1f + coinPulse * 0.25f);

            int left = 0; Coin nearest = null; float best = float.MaxValue;
            var p = player.position;
            foreach (var c in coins)
            {
                if (c.got) continue;
                left++;
                float d = (c.at - p).sqrMagnitude;
                if (d < best) { best = d; nearest = c; }
            }
            bool show = nearest != null && left < 10 && !photo;
            if (compass.gameObject.activeSelf != show) compass.gameObject.SetActive(show);
            if (!show) return;
            var to = nearest.at - p;
            float ang = Mathf.DeltaAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            compassArrow.localRotation = Quaternion.Euler(0f, 0f, -ang);
            float dist = new Vector2(to.x, to.z).magnitude;
            string ht = to.y > 2.5f ? " · above" : to.y < -2.5f ? " · below" : "";
            compassText.text = left + " left · " + Mathf.RoundToInt(dist) + " m" + ht;
        }
    }
}
