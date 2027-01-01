using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// How Tezca gets about on a city's map (Kyle, 29 Dec: he walked across town over the buildings, slowly). The plan is laid on a
    /// 2 m grid: streets, courts and bridges are open, house blocks, walls, the temple and the market's awnings are not, and open
    /// water is crossed in a dugout. A route is found over it (A*), pulled straight where nothing is in the way, its corners rounded.
    /// No trip lasts longer than <see cref="TripMax"/>; another tap finishes it at once.
    /// </summary>
    public partial class CampaignMapScreen
    {
        const float TripMax = 2f, TripMin = 0.45f, TripSpeed = 9f;   // seconds, and world units a second
        const float StreetCell = 2f;

        /// <summary>Where a street or lane goes over a canal (metres); drawn on the plan too.</summary>
        static readonly Rect[] CityBridges =
        {
            Rect.MinMaxRect(-66f, -20f, -56f, -12f), Rect.MinMaxRect(56f, -14f, 66f, -6f),            // the gates' two streets
            Rect.MinMaxRect(-8f, -126f, 8f, -116f), Rect.MinMaxRect(-8f, 116f, 8f, 126f),              // the avenue
            Rect.MinMaxRect(-66f, -87f, -56f, -83f), Rect.MinMaxRect(56f, -87f, 66f, -83f),            // lanes, south and north
            Rect.MinMaxRect(-66f, 67f, -56f, 71f), Rect.MinMaxRect(56f, 67f, 66f, 71f),
            Rect.MinMaxRect(-95f, -126f, -91f, -116f), Rect.MinMaxRect(87f, -126f, 91f, -116f),
            Rect.MinMaxRect(-95f, 116f, -91f, 126f), Rect.MinMaxRect(87f, 116f, 91f, 126f),
        };

        // solid things on the plan: the temple's foot, the palace's walls and halls, the city walls between the gates
        static readonly Rect[] CitySolid =
        {
            // the temple, the ball court's stands, the basin, the tavern, the bathhouse, the archive, the school, the quarters' temples
            Rect.MinMaxRect(-27f, -114f, 27f, -54f), Rect.MinMaxRect(34.5f, -97f, 41f, -67f), Rect.MinMaxRect(48.5f, -97f, 55f, -67f),
            Rect.MinMaxRect(-8f, -10f, 8f, 6f), Rect.MinMaxRect(-51f, 5.5f, -25f, 18f), Rect.MinMaxRect(18f, -142f, 54f, -126f),
            Rect.MinMaxRect(89f, -57f, 118f, -43f), Rect.MinMaxRect(-69f, -77f, -45f, -57f), Rect.MinMaxRect(-134.5f, -116f, -107.5f, -85.5f),
            Rect.MinMaxRect(-134.5f, 82.5f, -107.5f, 110.5f), Rect.MinMaxRect(103.5f, -116f, 130.5f, -85.5f), Rect.MinMaxRect(103.5f, 82.5f, 130.5f, 110.5f),
            Rect.MinMaxRect(-126f, 72f, -116f, 78.5f), Rect.MinMaxRect(112f, 72f, 122f, 78.5f),
            Rect.MinMaxRect(-47f, 33f, -8f, 37f), Rect.MinMaxRect(8f, 33f, 47f, 37f), Rect.MinMaxRect(-47f, 101f, 47f, 104.5f),
            Rect.MinMaxRect(-47f, 33f, -43f, 104f), Rect.MinMaxRect(43f, 33f, 47f, 104f),
            Rect.MinMaxRect(-21f, 49f, 21f, 65f), Rect.MinMaxRect(-41f, 73f, -23f, 85f), Rect.MinMaxRect(15f, 71f, 31f, 81f),
            Rect.MinMaxRect(-142f, -148f, -8f, -144f), Rect.MinMaxRect(8f, -148f, 142f, -144f),
            Rect.MinMaxRect(-142f, 152f, -8f, 156f), Rect.MinMaxRect(8f, 152f, 142f, 156f),
            Rect.MinMaxRect(-142f, -148f, -138f, -22f), Rect.MinMaxRect(-142f, -10f, -138f, 156f),
            Rect.MinMaxRect(138f, -148f, 142f, -16f), Rect.MinMaxRect(138f, -4f, 142f, 156f),
        };

        static bool In(Rect r, float x, float z) { return x >= r.xMin && x <= r.xMax && z >= r.yMin && z <= r.yMax; }

        /// <summary>The market's awnings (metres), leaving gaps; the 3D pieces and the streets both read it.</summary>
        static IEnumerable<Rect> CityAwnings()
        {
            // where Muse painted them, and where the 3D stalls stand
            float[] rows = { -27.2f, -19.2f, -11.5f, -3.7f, 4.2f, 11.8f, 19.8f }, cols = { 25f, 33.5f, 41.8f };
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < cols.Length; c++)
                {
                    if (r == 3 && c < 2) continue;   // goods on mats
                    yield return Rect.MinMaxRect(cols[c] - 3.2f, rows[r] - 2.6f, cols[c] + 3.2f, rows[r] + 2.6f);
                }
        }

        // the grid: 0 shut, otherwise the cost of a step in tenths; and which cells are water
        [AutoStaticsCleanup] static byte[] streetCost; [AutoStaticsCleanup] static bool[] streetWet;
        [AutoStaticsCleanup] static int streetW, streetH; [AutoStaticsCleanup] static string streetId;

        static void BuildStreets(CityPlan c)
        {
            if (streetCost != null && streetId == c.id + cityLook) return;
            streetId = c.id + cityLook;
            streetW = Mathf.CeilToInt((c.x1 - c.x0) / StreetCell); streetH = Mathf.CeilToInt((c.z1 - c.z0) / StreetCell);
            streetCost = new byte[streetW * streetH]; streetWet = new bool[streetW * streetH];
            var solid = new List<Rect>(CitySolid);
            foreach (var b in CityBlocks()) solid.Add(Rect.MinMaxRect(b.xMin + 1.5f, b.yMin + 1.5f, b.xMax - 1.5f, b.yMax - 1.5f));
            solid.AddRange(CityAwnings());
            Vector3[] fallen; var siege = SiegeGround(cityLook, out fallen);   // Chapter XI: mud, low water, bridges down, fallen stone
            for (int j = 0; j < streetH; j++)
            {
                float z = c.z0 + (j + 0.5f) * StreetCell, shore = CityShore(z);
                for (int i = 0; i < streetW; i++)
                {
                    float x = c.x0 + (i + 0.5f) * StreetCell;
                    int k = j * streetW + i;
                    bool ground = CityGround(x, z, shore), bridge = false, canal = false;
                    foreach (var b in CityBridges) if (In(b, x, z)) { bridge = true; break; }
                    if (!bridge) foreach (var w in CityCanals) if (In(w, x, z)) { canal = true; break; }
                    if (siege != null)
                    {
                        bool wet; int step = SiegeStep(cityLook, siege[k], x, z, ground, bridge, canal, out wet);
                        if (step >= 0) { streetCost[k] = (byte)step; streetWet[k] = wet; continue; }
                    }
                    if (bridge) { streetCost[k] = 8; continue; }
                    if (canal) continue;                                       // over the bridges, not through the canals
                    bool fields = x >= 152f && x <= 200f && z >= -94f && z <= 82f;
                    if (!ground) { streetWet[k] = true; streetCost[k] = (byte)(fields ? 10 : 26); continue; }   // among the chinampas you go by canoe
                    bool shut = false;
                    foreach (var s in solid) if (In(s, x, z)) { shut = true; break; }
                    foreach (var f in fallen) if ((f.x - x) * (f.x - x) + (f.y - z) * (f.y - z) < f.z * f.z * 0.8f) { shut = true; break; }
                    if (shut) continue;
                    streetCost[k] = (byte)(fields ? 34 : x < -216f ? 13 : 10);
                }
            }
            // keep to the middle of a street: a step along a wall costs a little more
            var near = new List<int>();
            for (int j = 1; j < streetH - 1; j++) for (int i = 1; i < streetW - 1; i++)
            {
                int k = j * streetW + i;
                if (streetCost[k] == 0 || streetWet[k]) continue;
                if (streetCost[k - 1] == 0 || streetCost[k + 1] == 0 || streetCost[k - streetW] == 0 || streetCost[k + streetW] == 0) near.Add(k);
            }
            foreach (int k in near) streetCost[k] += 5;
        }

        /// <summary>One leg of a trip over the plan: on foot or by dugout.</summary>
        public class StreetLeg { public bool wet; public List<Vector2> pts = new List<Vector2>(); }

        static Vector2 CellAt(CityPlan c, int k) { return new Vector2(c.x0 + (k % streetW + 0.5f) * StreetCell, c.z0 + (k / streetW + 0.5f) * StreetCell); }

        /// <summary>The open cell nearest a spot (a stone can stand in a court or against a wall).</summary>
        static int NearestOpen(CityPlan c, Vector2 m)
        {
            int ci = Mathf.Clamp((int)((m.x - c.x0) / StreetCell), 0, streetW - 1), cj = Mathf.Clamp((int)((m.y - c.z0) / StreetCell), 0, streetH - 1);
            int best = -1; float bestD = 1e9f;
            for (int r = 0; r < 14; r++)
            {
                for (int j = cj - r; j <= cj + r; j++) for (int i = ci - r; i <= ci + r; i++)
                {
                    if (Mathf.Max(Mathf.Abs(i - ci), Mathf.Abs(j - cj)) != r || i < 0 || j < 0 || i >= streetW || j >= streetH) continue;
                    int k = j * streetW + i;
                    if (streetCost[k] == 0) continue;
                    float d = (CellAt(c, k) - m).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = k; }
                }
                if (best >= 0) return best;
            }
            return best;
        }

        /// <summary>The way from one spot of Tonatitlan to another (metres), on foot and by dugout; null when there is none.</summary>
        public static List<StreetLeg> CityRoute(Vector2 from, Vector2 to) { return CityRoute(TonatitlanPlan, from, to); }

        static List<StreetLeg> CityRoute(CityPlan c, Vector2 from, Vector2 to)
        {
            BuildStreets(c);
            int a = NearestOpen(c, from), b = NearestOpen(c, to);
            if (a < 0 || b < 0) return null;
            var cells = FindWay(a, b);
            if (cells == null) return null;
            // split where he steps into the boat or out of it; a wet cell or two between dry ones is only a hop
            var legs = new List<StreetLeg>();
            var wet = new bool[cells.Count];
            for (int i = 0; i < cells.Count; i++) wet[i] = streetWet[cells[i]];
            for (int i = 0; i < cells.Count;)
            {
                int j = i; while (j < cells.Count && wet[j] == wet[i]) j++;
                if (i > 0 && j < cells.Count && j - i <= 2) for (int n = i; n < j; n++) wet[n] = !wet[n];
                i = j;
            }
            for (int i = 0; i < cells.Count;)
            {
                int j = i; while (j < cells.Count && wet[j] == wet[i]) j++;
                var run = cells.GetRange(i, j - i);
                var leg = new StreetLeg { wet = wet[i] };
                if (legs.Count > 0) leg.pts.Add(legs[legs.Count - 1].pts[legs[legs.Count - 1].pts.Count - 1]);
                foreach (int k in Straighten(run)) leg.pts.Add(CellAt(c, k));
                legs.Add(leg);
                i = j;
            }
            legs[0].pts.Insert(0, from);
            legs[legs.Count - 1].pts.Add(to);
            foreach (var l in legs) l.pts = Rounded(l.pts, 2.4f);
            return legs;
        }

        /// <summary>A* over the grid, eight ways, never cutting a shut corner.</summary>
        static List<int> FindWay(int a, int b)
        {
            int n = streetW * streetH, bx = b % streetW, by = b / streetW;
            var g = new float[n]; var came = new int[n]; var done = new bool[n];
            for (int i = 0; i < n; i++) { g[i] = float.MaxValue; came[i] = -1; }
            var heapK = new List<int>(); var heapF = new List<float>();
            System.Action<int, float> push = (k, f) =>
            {
                heapK.Add(k); heapF.Add(f); int i = heapK.Count - 1;
                while (i > 0) { int p = (i - 1) / 2; if (heapF[p] <= f) break; heapK[i] = heapK[p]; heapF[i] = heapF[p]; i = p; }
                heapK[i] = k; heapF[i] = f;
            };
            System.Func<int> pop = () =>
            {
                int top = heapK[0], last = heapK.Count - 1; int k = heapK[last]; float f = heapF[last];
                heapK.RemoveAt(last); heapF.RemoveAt(last);
                if (last > 0)
                {
                    int i = 0;
                    while (true) { int l = i * 2 + 1; if (l >= last) break; if (l + 1 < last && heapF[l + 1] < heapF[l]) l++; if (heapF[l] >= f) break; heapK[i] = heapK[l]; heapF[i] = heapF[l]; i = l; }
                    heapK[i] = k; heapF[i] = f;
                }
                return top;
            };
            System.Func<int, float> left = k => { int dx = Mathf.Abs(k % streetW - bx), dy = Mathf.Abs(k / streetW - by); return 8f * (Mathf.Max(dx, dy) + 0.414f * Mathf.Min(dx, dy)); };
            g[a] = 0f; push(a, left(a));
            while (heapK.Count > 0)
            {
                int k = pop();
                if (done[k]) continue;
                done[k] = true;
                if (k == b) break;
                int x = k % streetW, y = k / streetW;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= streetW || ny >= streetH) continue;
                    int m = ny * streetW + nx;
                    if (done[m] || streetCost[m] == 0) continue;
                    if (dx != 0 && dy != 0 && (streetCost[y * streetW + nx] == 0 || streetCost[ny * streetW + x] == 0)) continue;
                    float f = g[k] + streetCost[m] * (dx != 0 && dy != 0 ? 1.414f : 1f) + (streetWet[m] != streetWet[k] ? 60f : 0f);   // stepping into a boat or out of it
                    if (f < g[m]) { g[m] = f; came[m] = k; push(m, f + left(m)); }
                }
            }
            if (a != b && came[b] < 0) return null;
            var way = new List<int>();
            for (int k = b; k >= 0; k = came[k]) { way.Add(k); if (k == a) break; }
            way.Reverse();
            return way;
        }

        /// <summary>Drops the cells between two that see each other over cells no dearer than the way itself.</summary>
        static List<int> Straighten(List<int> way)
        {
            var o = new List<int> { way[0] };
            int i = 0;
            while (i < way.Count - 1)
            {
                int j = way.Count - 1;
                while (j > i + 1 && !Sees(way, i, j)) j--;
                o.Add(way[j]); i = j;
            }
            return o;
        }

        static bool Sees(List<int> way, int i, int j)
        {
            int a = way[i], b = way[j];
            int most = 0;
            for (int n = i; n <= j; n++) most = Mathf.Max(most, streetCost[way[n]]);
            int ax = a % streetW, ay = a / streetW, bx = b % streetW, by = b / streetW;
            int steps = Mathf.Max(Mathf.Abs(bx - ax), Mathf.Abs(by - ay)) * 2;
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                float x = ax + (bx - ax) * t, y = ay + (by - ay) * t;
                // both cells a slanting step passes between
                for (int c = 0; c < 4; c++)
                {
                    int k = Mathf.FloorToInt(y + (c < 2 ? 0.2f : 0.8f)) * streetW + Mathf.FloorToInt(x + (c % 2 == 0 ? 0.2f : 0.8f));
                    if (k < 0 || k >= streetCost.Length || streetCost[k] == 0 || streetCost[k] > most || streetWet[k] != streetWet[a]) return false;
                }
            }
            return true;
        }

        /// <summary>The same line with each corner rounded off over r metres.</summary>
        static List<Vector2> Rounded(List<Vector2> p, float r)
        {
            var o = new List<Vector2> { p[0] };
            for (int i = 1; i + 1 < p.Count; i++)
            {
                var a = p[i - 1] - p[i]; var b = p[i + 1] - p[i];
                float la = a.magnitude, lb = b.magnitude;
                if (la < 0.01f || lb < 0.01f) continue;
                var s = p[i] + a * (Mathf.Min(r, la * 0.5f) / la); var e = p[i] + b * (Mathf.Min(r, lb * 0.5f) / lb);
                for (int n = 0; n <= 4; n++) { float t = n / 4f; o.Add(s * ((1f - t) * (1f - t)) + p[i] * (2f * t * (1f - t)) + e * (t * t)); }
            }
            o.Add(p[p.Count - 1]);
            return o;
        }

        /// <summary>For the tests: every mission's spot in Tonatitlan, and whether a point of the plan is somewhere he can't be.</summary>
        public static IEnumerable<KeyValuePair<string, Vector2>> CitySpots() { return TonatitlanSpots; }
        public static void TestLook(int look) { cityLook = look; }
        public static bool CityShut(Vector2 m)
        {
            var c = TonatitlanPlan; BuildStreets(c);
            int i = Mathf.Clamp((int)((m.x - c.x0) / StreetCell), 0, streetW - 1), j = Mathf.Clamp((int)((m.y - c.z0) / StreetCell), 0, streetH - 1);
            return streetCost[j * streetW + i] == 0;
        }

        // =====================================================================
        // walking it
        // =====================================================================

        class CityWalk
        {
            public List<Segment> legs = new List<Segment>();
            public float len, t, dur; public bool started, leaves;
            public Hex to;                       // the stone he arrives on (none: the road out)
            public bool open;                    // its card opens on arrival
        }
        CityWalk cityWalk;

        Vector2 CityMetres(Vector3 p) { return new Vector2(city.x0 + (p.x / WorldW + 0.5f) * (city.x1 - city.x0), city.z0 + (p.z / WorldH + 0.5f) * (city.z1 - city.z0)); }

        /// <summary>A trip over the plan from where he stands to a point of it.</summary>
        CityWalk WalkTo(Vector3 from, Vector3 to)
        {
            var w = new CityWalk();
            var way = CityRoute(city, CityMetres(from), CityMetres(to));
            if (way == null) w.legs.Add(MakeSeg(false, new[] { new Vector3(from.x, 0.05f, from.z), new Vector3(to.x, 0.05f, to.z) }));   // no way there: straight, as before
            else
                foreach (var l in way)
                {
                    var pts = new Vector3[l.pts.Count];
                    for (int i = 0; i < pts.Length; i++) { pts[i] = CityPoint(l.pts[i]); pts[i].y = l.wet ? 0.02f : 0.03f; }
                    w.legs.Add(MakeSeg(l.wet, pts));
                }
            foreach (var s in w.legs) w.len += s.len;
            w.dur = Mathf.Clamp(w.len / TripSpeed, TripMin, TripMax);
            return w;
        }

        /// <summary>Moves him along; true on arrival.</summary>
        bool StepCityWalk(float dt)
        {
            var w = cityWalk;
            w.t = Mathf.Min(1f, w.t + dt / w.dur);
            float d = Mathf.SmoothStep(0f, 1f, w.t) * w.len, run = 0f;
            Segment s = w.legs[w.legs.Count - 1];
            foreach (var l in w.legs) { if (d <= run + l.len) { s = l; break; } run += l.len; }
            if (d > run + s.len) d = run + s.len;
            Vector3 dir; var p = Along(s, Mathf.Max(0f, d - run), out dir); dir.y = 0f;
            var look3 = dir.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(dir) : token.rotation;
            if (s.sea)
            {
                ShowBoat(true, false);
                boat.localPosition = p; boat.rotation = Quaternion.Slerp(boat.rotation, look3, dt * 12f);
                token.localPosition = p + Vector3.up * 0.09f;
                if ((wakeTimer -= dt) <= 0f) { wakeTimer = 0.05f; Wake(p, dir); }
            }
            else
            {
                ShowBoat(false, false);
                token.localPosition = p + Vector3.up * (0.11f + Mathf.Abs(Mathf.Sin(d * 2.6f)) * 0.06f);
            }
            token.rotation = Quaternion.Slerp(token.rotation, look3, dt * 14f);
            viewGoing = false; glideV = Vector2.zero;
            viewC = Vector2.Lerp(viewC, new Vector2(p.x, p.z), dt * 6f);
            return w.t >= 1f;
        }

        void EndCityWalk()
        {
            var w = cityWalk; cityWalk = null;
            ShowBoat(false, false);
            if (w.leaves) { leaveCityNow = true; return; }
            if (w.to == null) return;
            tokenAt = w.to.index;
            token.localPosition = w.to.top + Vector3.up * 0.14f;
            hopFrom = token.localPosition; hopT = 0f;
            Landing(w.to);
            GlideTo(new Vector2(w.to.top.x, w.to.top.z), viewS);
            if (w.open) { openAfterHops = w.to.index; openDelay = 0.2f; }
        }
        bool leaveCityNow;

        /// <summary>A tap while he is on his way: he is there.</summary>
        bool FinishTrip()
        {
            if (cityWalk != null) { if (cityWalk.started) cityWalk.t = 1f; return true; }
            if (hops.Count == 0 || (journey != null && journey.test)) return hops.Count > 0 || journey != null;
            var h = HexFor(hops[hops.Count - 1]);
            hops.Clear(); journey = null; journeyChecked = -1; tripRush = 1f;
            ShowBoat(false, false); ClearRouteInk();
            if (h == null || token == null) return true;
            tokenAt = h.index; token.gameObject.SetActive(true);
            token.localPosition = h.top + Vector3.up * 0.14f; hopFrom = token.localPosition; hopT = 0f;
            Landing(h);
            GlideTo(new Vector2(h.top.x, h.top.z), ChapterS);
            if (openAfterHops >= 0) openDelay = 0.25f;
            return true;
        }

        // On the world map the first journey into a new chapter is told in full; any other trip is hurried along to about TripMax.
        float tripRush = 1f;

        void SetRush(Hex to)
        {
            tripRush = 1f;
            var at = HexFor(tokenAt);
            if (at == null || (to.next && to.chapter != at.chapter)) return;
            float total = 0f; var from = at;
            foreach (int i in hops)
            {
                var h = HexFor(i); if (h == null) continue;
                var j = JourneyBetween(from, h);
                if (j == null) total += 0.34f;
                else foreach (var s in j.segs) total += s.len / Mathf.Max(s.sea ? SailSpeed : WalkSpeed, s.len / 7f);
                from = h;
            }
            tripRush = Mathf.Max(1f, total / TripMax);
        }

        // =====================================================================
        // one chapter at a time (Kyle, 29 Dec: the capital will have 57 missions)
        // =====================================================================

        [AutoStaticsCleanup] static int cityFocus = -1, cityFocusNext = -2;   // the chapter shown, and the next stage when it was chosen
        readonly List<int> cityChapters = new List<int>();
        UnityEngine.UI.Text pickName, pickCount;

        bool InFocus(Hex h) { return city == null || h.next || h.chapter == cityFocus; }

        /// <summary>After the stones are laid: which chapters have missions here, and which one to show (the next mission's; the one
        /// the player turned to stays while that hasn't changed).</summary>
        void StartFocus()
        {
            cityChapters.Clear();
            foreach (var h in hexes) if (!cityChapters.Contains(h.chapter)) cityChapters.Add(h.chapter);
            cityChapters.Sort();
            if (cityChapters.Count == 0) return;
            int next = CampaignScreen.NextIndex();
            if (cityFocusNext != next || !cityChapters.Contains(cityFocus))
            {
                cityFocusNext = next;
                var h = next >= 0 ? HexFor(next) : null;
                if (h == null) h = HexFor(tokenAt);
                cityFocus = h != null ? h.chapter : cityChapters[cityChapters.Count - 1];
            }
            // each stone gets a small gold mark that stands for it while another chapter is shown
            foreach (var h in hexes)
            {
                var mark = Piece("Mark", HexPrism(h.s.isBoss ? 0.085f : 0.065f, 0f, 0.03f, 0.008f), h.inlay, h.t);
                mark.transform.localPosition = Vector3.zero;
                h.mark = mark;
            }
            ChangeLook();   // as it was picked when the map was built; only the odd case differs
            BuildChapterPicker();
            ApplyFocus();
        }

        void ApplyFocus()
        {
            foreach (var h in hexes)
            {
                bool on = InFocus(h);
                if (h.mark == null) continue;
                h.mark.SetActive(!on);
                for (int i = 0; i < h.t.childCount; i++) { var c = h.t.GetChild(i).gameObject; if (c != h.mark) c.SetActive(on); }
            }
            if (pickName == null) return;
            int of = 0, done = 0;
            foreach (var h in hexes) if (h.chapter == cityFocus) { of++; if (h.cleared) done++; }
            pickName.text = "Chapter " + (cityFocus >= 0 && cityFocus < Roman.Length ? Roman[cityFocus] : (cityFocus + 1).ToString());
            pickCount.text = done + " of " + of + " here";
        }

        void Focus(int chapter, bool look)
        {
            if (!cityChapters.Contains(chapter)) return;
            cityFocus = chapter; ApplyFocus(); ChangeLook();
            AudioManager.I.Sfx("page");
            if (!look) return;
            // over to that chapter's first mission still to do, or the middle of its stones
            var c = Vector2.zero; int n = 0; Hex todo = null;
            foreach (var h in hexes) if (h.chapter == chapter) { c += new Vector2(h.top.x, h.top.z); n++; if (todo == null && h.open && !h.cleared) todo = h; }
            GlideTo(todo != null ? new Vector2(todo.top.x, todo.top.z) : c / Mathf.Max(1, n), viewS);
        }

        void BuildChapterPicker()
        {
            pickName = pickCount = null;
            if (cityChapters.Count < 2) return;
            var box = UI.Panel(root); box.raycastTarget = true;
            UI.Place(box.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 12), new Vector2(456, 116));
            System.Action<int> turn = by => { if (cityWalk != null) return; int i = cityChapters.IndexOf(cityFocus); Focus(cityChapters[(i + by + cityChapters.Count) % cityChapters.Count], true); };
            var prev = UI.Button(box.transform, "‹", () => turn(-1), BtnStyle.Dark, 44);
            UI.Place(prev.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(104, 100));
            var next = UI.Button(box.transform, "›", () => turn(1), BtnStyle.Dark, 44);
            UI.Place(next.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(104, 100));
            pickName = UI.Text(box.transform, "", 32, UI.Gold, TextAnchor.LowerCenter, true, FontStyle.Bold);
            UI.Fill(pickName.rectTransform, 116, 18, 116, 56); pickName.raycastTarget = false;
            pickName.resizeTextForBestFit = true; pickName.resizeTextMinSize = 20; pickName.resizeTextMaxSize = 32;
            pickCount = UI.Text(box.transform, "", 26, UI.Ink, TextAnchor.UpperCenter);
            UI.Fill(pickCount.rectTransform, 116, 62, 116, 14); pickCount.raycastTarget = false;
        }
    }
}
