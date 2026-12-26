using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// War room, build step 5 (owner-approved plan, 25 Dec): Tezca travels between chapters. When his next stone is in
    /// another chapter, he walks the road there in full every time (little stepping hops), and where the journey
    /// crosses water he steps into a boat at the harbour, sails the route (a dugout canoe on lakes and rivers, a sail
    /// canoe at sea) with a painted wake behind him and the route inking in solid as he goes, and steps off at the far
    /// harbour. The view follows him, pulled back a little. Harbours stand at each end of every voyage: a dock, canoes
    /// pulled up on the sand and a lantern (step 7 grows them into port towns).
    /// For testing before Chapter 2 exists: "Test: journey" plays the next leg, one after another.
    /// </summary>
    public partial class CampaignMapScreen
    {
        class Segment { public bool sea; public Vector3[] pts; public float len; }
        class Journey
        {
            public List<Segment> segs = new List<Segment>();
            public int seg; public float along;
            public float stepPhase;
            public bool test;            // a test run: no stone at the end, just the road's end
            public float lookS;          // the zoom held while travelling
        }
        Journey journey;
        Transform boat; bool boatIsSail;
        float wakeTimer;
        const float WalkSpeed = 2.6f, SailSpeed = 3.6f;   // world units a second

        /// <summary>World points along a u/v polyline: on the land at its height (walk) or on the water (sea).</summary>
        static Vector3[] ToWorld(List<Vector2> uv, bool sea)
        {
            // fill in every half world unit so the walk follows the ground
            var outp = new List<Vector3>();
            for (int i = 0; i < uv.Count; i++)
            {
                if (i > 0)
                {
                    var a = WorldAt(uv[i - 1].x, uv[i - 1].y); var b = WorldAt(uv[i].x, uv[i].y);
                    int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 0.5f));
                    for (int k = 1; k < n; k++)
                    {
                        var q = Vector2.Lerp(uv[i - 1], uv[i], k / (float)n);
                        outp.Add(sea ? WorldAt(q.x, q.y) + Vector3.up * 0.02f : MapPoint(q.x, q.y));
                    }
                }
                outp.Add(sea ? WorldAt(uv[i].x, uv[i].y) + Vector3.up * 0.02f : MapPoint(uv[i].x, uv[i].y));
            }
            return outp.ToArray();
        }

        static float Length(Vector3[] p) { float l = 0f; for (int i = 1; i < p.Length; i++) l += (p[i] - p[i - 1]).magnitude; return l; }

        static Vector3 Along(Segment s, float d, out Vector3 dir)
        {
            for (int i = 1; i < s.pts.Length; i++)
            {
                float l = (s.pts[i] - s.pts[i - 1]).magnitude;
                if (d <= l || i == s.pts.Length - 1)
                {
                    dir = s.pts[i] - s.pts[i - 1];
                    return Vector3.Lerp(s.pts[i - 1], s.pts[i], l > 0f ? Mathf.Clamp01(d / l) : 1f);
                }
                d -= l;
            }
            dir = Vector3.forward;
            return s.pts[s.pts.Length - 1];
        }

        /// <summary>The journey of leg i (chapter i to chapter i+1), from one world point to another.</summary>
        Journey BuildJourney(int leg, Vector3 start, Vector3 end)
        {
            var j = new Journey();
            if (leg < 0 || leg >= Legs.Length) return null;
            var L = Legs[leg];
            var walk = new List<Vector2>(); walk.AddRange(L.walk);
            if (L.sea == null)
            {
                AddSeg(j, false, start, walk, end);
            }
            else
            {
                AddSeg(j, false, start, walk, MapPoint(L.sea[0].x, L.sea[0].y));
                var sea = new List<Vector2>(L.sea);
                j.segs.Add(MakeSeg(true, ToWorld(sea, true)));
                var w2 = new List<Vector2>(L.walk2);
                AddSeg(j, false, MapPoint(L.sea[L.sea.Length - 1].x, L.sea[L.sea.Length - 1].y), w2, end);
            }
            j.lookS = 0.62f;
            return j;
        }

        static void AddSeg(Journey j, bool sea, Vector3 from, List<Vector2> mid, Vector3 to)
        {
            var pts = new List<Vector3> { from };
            if (mid.Count > 0)
            {
                var uv = new List<Vector2> { new Vector2(from.x / WorldW + 0.5f, from.z / WorldH + 0.5f) };
                uv.AddRange(mid);
                uv.Add(new Vector2(to.x / WorldW + 0.5f, to.z / WorldH + 0.5f));
                var w = ToWorld(uv, false);
                for (int i = 1; i < w.Length - 1; i++) pts.Add(w[i]);
            }
            else
            {
                var uv = new List<Vector2> { new Vector2(from.x / WorldW + 0.5f, from.z / WorldH + 0.5f), new Vector2(to.x / WorldW + 0.5f, to.z / WorldH + 0.5f) };
                var w = ToWorld(uv, false);
                for (int i = 1; i < w.Length - 1; i++) pts.Add(w[i]);
            }
            pts.Add(to);
            j.segs.Add(MakeSeg(sea, pts.ToArray()));
        }

        static Segment MakeSeg(bool sea, Vector3[] pts) { return new Segment { sea = sea, pts = pts, len = Length(pts) }; }

        /// <summary>Moves Tezca along the journey; true when he has arrived.</summary>
        bool UpdateJourney(float dt)
        {
            var j = journey;
            if (j == null || j.seg >= j.segs.Count) return true;
            var s = j.segs[j.seg];
            j.along += dt * Mathf.Max(s.sea ? SailSpeed : WalkSpeed, s.len / 7f);   // a long stretch speeds up: none takes more than about 7 s
            Vector3 dir;
            var p = Along(s, Mathf.Min(j.along, s.len), out dir);
            dir.y = 0f;
            if (s.sea)
            {
                ShowBoat(true, SeaIsLong(s));
                boat.localPosition = p;
                if (dir.sqrMagnitude > 0.0001f) boat.rotation = Quaternion.Slerp(boat.rotation, Quaternion.LookRotation(dir), dt * 5f);
                float rock = Mathf.Sin(Time.unscaledTime * 2.2f) * 4f;
                boat.rotation = Quaternion.Euler(rock, boat.rotation.eulerAngles.y, 0f);
                token.localPosition = p + Vector3.up * 0.09f;
                if ((wakeTimer -= dt) <= 0f) { wakeTimer = 0.07f; Wake(p, dir); }
                InkRoute(j.seg, Mathf.Min(j.along, s.len));
            }
            else
            {
                ShowBoat(false, false);
                // little stepping hops along the road
                j.stepPhase += dt * 5.5f;
                float hop = Mathf.Abs(Mathf.Sin(j.stepPhase * Mathf.PI)) * 0.09f;
                token.localPosition = p + Vector3.up * (0.14f + hop);
                if ((int)(j.stepPhase) != (int)(j.stepPhase - dt * 5.5f) && ((int)j.stepPhase % 3) == 0) Puff(p + Vector3.up * 0.01f);
            }
            if (dir.sqrMagnitude > 0.0001f) token.rotation = Quaternion.Slerp(token.rotation, Quaternion.LookRotation(dir), dt * 8f);
            // the view follows him, pulled back to see the journey
            var lp = token.localPosition;
            viewC = Vector2.Lerp(viewC, new Vector2(lp.x, lp.z), dt * 2.2f);
            viewS = Mathf.Lerp(viewS, j.lookS, dt * 1.5f);
            viewGoing = false; glideV = Vector2.zero;
            if (j.along >= s.len)
            {
                if (s.sea) { AudioManager.I.Sfx("click"); ShowBoat(false, false); }
                else if (j.seg + 1 < j.segs.Count && j.segs[j.seg + 1].sea) AudioManager.I.Sfx("page");   // boarding
                j.seg++; j.along = 0f;
            }
            return j.seg >= j.segs.Count;
        }

        static bool SeaIsLong(Segment s) { return s.len > 6f; }   // open sea: the sail canoe; a short crossing: the dugout

        // ---------------------------------------------------------------------
        // the boats, their wake, and the route inking in
        // ---------------------------------------------------------------------

        void ShowBoat(bool on, bool sail)
        {
            if (!on) { if (boat != null) boat.gameObject.SetActive(false); return; }
            if (boat == null || boatIsSail != sail)
            {
                if (boat != null) Object.Destroy(boat.gameObject);
                boat = BuildBoat(sail); boatIsSail = sail;
            }
            if (!boat.gameObject.activeSelf) { boat.gameObject.SetActive(true); AudioManager.I.Sfx("flip"); }
        }

        Transform BuildBoat(bool sail)
        {
            var t = new GameObject(sail ? "SailCanoe" : "Dugout").transform;
            t.SetParent(worldRoot, false);
            var wood = RenderKit.Lit(null, new Color32(128, 84, 50, 255), 0.25f);
            var dark = RenderKit.Lit(null, new Color32(80, 52, 32, 255), 0.2f);
            float len = sail ? 0.62f : 0.46f;
            var hull = Piece("Hull", Meshes.Blob(0.5f, 12, 5), wood, t);
            hull.transform.localScale = new Vector3(0.2f, 0.09f, len);
            hull.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            var inside = Piece("Inside", Meshes.Box(0.13f, 0.02f, len * 0.75f, 1f), dark, t);
            inside.transform.localPosition = new Vector3(0f, 0.055f, 0f);
            if (sail)
            {
                var mast = Piece("Mast", Meshes.Cylinder(0.01f, 0.42f, 6, 1f), dark, t);
                mast.transform.localPosition = new Vector3(0f, 0.05f, 0.08f);
                var cloth = RenderKit.Lit(null, new Color32(232, 218, 186, 255), 0.1f);
                var sheet = Piece("Sail", SailMesh(), cloth, t);
                sheet.transform.localPosition = new Vector3(0f, 0.1f, 0.08f);
            }
            return t;
        }

        /// <summary>A triangular sail, both faces.</summary>
        static Mesh SailMesh()
        {
            var m = new Mesh { name = "Sail" };
            var v = new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 0.36f, 0f), new Vector3(0f, 0f, -0.26f) };
            m.vertices = new[] { v[0], v[1], v[2], v[0], v[1], v[2] };
            m.normals = new[] { Vector3.right, Vector3.right, Vector3.right, Vector3.left, Vector3.left, Vector3.left };
            m.triangles = new[] { 0, 1, 2, 3, 5, 4 };
            m.RecalculateBounds();
            return m;
        }

        class WakeMark { public Transform t; public Material m; public float age; }
        readonly List<WakeMark> wakes = new List<WakeMark>();

        /// <summary>A brushed stroke of wake behind the boat that spreads and fades.</summary>
        void Wake(Vector3 at, Vector3 dir)
        {
            var m = RenderKit.Unlit(UI.Soft != null ? UI.Soft.texture : null, new Color(0.96f, 0.97f, 1f, 0.55f), 3001);
            var go = Piece("Wake", Meshes.FlatQuad(0.22f), m, worldRoot);
            var back = dir.sqrMagnitude > 0.0001f ? -dir.normalized : Vector3.back;
            go.transform.localPosition = at + back * 0.28f + Vector3.up * 0.005f;
            if (dir.sqrMagnitude > 0.0001f) go.transform.rotation = Quaternion.LookRotation(dir);
            wakes.Add(new WakeMark { t = go.transform, m = m, age = 0f });
        }

        void UpdateWakes(float dt)
        {
            for (int i = wakes.Count - 1; i >= 0; i--)
            {
                var w = wakes[i];
                w.age += dt / 1.4f;
                if (w.age >= 1f) { Object.Destroy(w.t.gameObject); wakes.RemoveAt(i); continue; }
                w.t.localScale = new Vector3(1f + w.age * 2.2f, 1f, 1.6f + w.age * 0.8f);
                var c = w.m.color; c.a = 0.55f * (1f - w.age); w.m.color = c;
            }
        }

        // the route inks in solid as he sails: a thin ink ribbon that grows along the voyage
        Transform routeInk; Mesh routeMesh; int routeSeg = -1;

        void InkRoute(int seg, float upTo)
        {
            var s = journey.segs[seg];
            if (routeSeg != seg)
            {
                routeSeg = seg;
                if (routeInk == null)
                {
                    routeMesh = new Mesh { name = "RouteInk" }; routeMesh.MarkDynamic();
                    routeInk = Piece("RouteInk", routeMesh, RenderKit.Unlit(null, new Color(0.23f, 0.14f, 0.09f, 0.85f), 3000), worldRoot).transform;
                }
            }
            var v = new List<Vector3>(); var t = new List<int>();
            float run = 0f;
            for (int i = 1; i < s.pts.Length && run < upTo; i++)
            {
                var a = s.pts[i - 1]; var b = s.pts[i];
                float l = (b - a).magnitude;
                if (run + l > upTo) b = Vector3.Lerp(a, b, (upTo - run) / Mathf.Max(0.0001f, l));
                run += l;
                var d = b - a; d.y = 0f;
                if (d.sqrMagnitude < 1e-6f) continue;
                var side = Vector3.Cross(Vector3.up, d.normalized) * 0.035f;
                int k = v.Count;
                v.Add(a - side + Vector3.up * 0.004f); v.Add(a + side + Vector3.up * 0.004f); v.Add(b - side + Vector3.up * 0.004f); v.Add(b + side + Vector3.up * 0.004f);
                t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k + 1); t.Add(k + 2); t.Add(k + 3);
            }
            routeMesh.Clear();
            routeMesh.SetVertices(v); routeMesh.SetTriangles(t, 0); routeMesh.RecalculateBounds();
        }

        void ClearRouteInk() { if (routeInk != null) { Object.Destroy(routeInk.gameObject); routeInk = null; } routeSeg = -1; }

        // ---------------------------------------------------------------------
        // harbours at each end of every voyage
        // ---------------------------------------------------------------------

        void BuildHarbours()
        {
            var done = new List<Vector2>();
            var wood = RenderKit.Lit(null, new Color32(122, 86, 56, 255), 0.2f);
            var canoeMat = RenderKit.Lit(null, new Color32(104, 70, 44, 255), 0.2f);
            var lampMat = RenderKit.Lit(null, new Color32(250, 200, 110, 255), 0.4f);
            RenderKit.Emit(lampMat, new Color(1f, 0.65f, 0.25f) * 1.6f);
            for (int li = 0; li < Legs.Length; li++)
            {
                var L = Legs[li];
                if (L.sea == null) continue;
                bool shown = chapterOpen[li] || (li + 1 < chapterOpen.Length && chapterOpen[li + 1]);
                if (!shown) continue;
                for (int e = 0; e < 2; e++)
                {
                    var at = e == 0 ? L.sea[0] : L.sea[L.sea.Length - 1];
                    var toward = e == 0 ? L.sea[1] : L.sea[L.sea.Length - 2];
                    bool dup = false; foreach (var d in done) if ((d - at).sqrMagnitude < 1e-5f) dup = true;
                    if (dup) continue;
                    done.Add(at);
                    Harbour(at, toward, wood, canoeMat, lampMat);
                }
            }
        }

        void Harbour(Vector2 at, Vector2 toward, Material wood, Material canoeMat, Material lampMat)
        {
            var g = new GameObject("Harbour").transform; g.SetParent(worldRoot, false);
            var shore = MapPoint(at.x, at.y);
            var sea = WorldAt(toward.x, toward.y);
            var dir = sea - shore; dir.y = 0f; dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
            var side = Vector3.Cross(Vector3.up, dir);
            g.localPosition = new Vector3(shore.x, 0f, shore.z);
            g.rotation = Quaternion.LookRotation(dir);
            float y = Mathf.Max(0.02f, shore.y);
            // the dock: planks on posts, running out over the water
            var deck = Piece("Dock", Meshes.Box(0.22f, 0.025f, 0.9f, 1f), wood, g);
            deck.transform.localPosition = new Vector3(0f, y + 0.02f, 0.45f);
            for (int i = 0; i < 4; i++)
            {
                foreach (var sx in new[] { -0.1f, 0.1f })
                {
                    var post = Piece("Post", Meshes.Cylinder(0.014f, y + 0.06f, 6, 1f), wood, g);
                    post.transform.localPosition = new Vector3(sx, 0f, 0.12f + i * 0.25f);
                }
            }
            // canoes pulled up on the sand beside it
            for (int i = 0; i < 2; i++)
            {
                var c = Piece("Canoe", Meshes.Blob(0.5f, 10, 4), canoeMat, g);
                c.transform.localScale = new Vector3(0.14f, 0.06f, 0.4f);
                c.transform.localPosition = new Vector3(0.32f + i * 0.2f, y + 0.02f, -0.05f - i * 0.12f);
                c.transform.localRotation = Quaternion.Euler(0f, 18f - i * 30f, 0f);
            }
            // a lantern on a post at the dock's foot
            var pole = Piece("LanternPost", Meshes.Cylinder(0.012f, 0.32f, 6, 1f), wood, g);
            pole.transform.localPosition = new Vector3(-0.2f, y, 0.02f);
            var lamp = Piece("Lantern", Meshes.Box(0.05f, 0.06f, 0.05f, 1f), lampMat, g);
            lamp.transform.localPosition = new Vector3(-0.2f, y + 0.33f, 0.02f);
            Fold(g, 1.0f);
        }

        // ---------------------------------------------------------------------
        // testing before Chapter 2 exists: play each leg in turn
        // ---------------------------------------------------------------------

        [AutoStaticsCleanup] static int testLeg;

        void TestJourney()
        {
            if (journey != null || token == null) return;
            int leg = testLeg % Legs.Length; testLeg++;
            var from = RoadStop(leg, StagesIn(leg) - 1, StagesIn(leg)); var to = RoadStop(leg + 1, 0, StagesIn(leg + 1));
            var a = MapPoint(from.x, from.y); var b = MapPoint(to.x, to.y);
            var j = BuildJourney(leg, a, b);
            if (j == null) return;
            j.test = true;
            journey = j;
            token.gameObject.SetActive(true);
            token.localPosition = a + Vector3.up * 0.14f;
            viewC = new Vector2(a.x, a.z);
            GameRoot.I.Toast("Test journey: " + Roman[leg] + " to " + Roman[leg + 1]);
        }

        /// <summary>Runs a test journey each frame; at its end Tezca goes back to his stone.</summary>
        void UpdateTestJourney(float dt)
        {
            if (journey == null || !journey.test) return;
            if (UpdateJourney(dt))
            {
                journey = null; ClearRouteInk(); ShowBoat(false, false);
                var h = HexFor(tokenAt);
                if (h != null) { token.localPosition = h.top + Vector3.up * 0.14f; GlideTo(new Vector2(h.top.x, h.top.z), ChapterS); }
            }
        }

        void DestroyTravel()
        {
            foreach (var w in wakes) if (w.t != null) Object.Destroy(w.t.gameObject);
            wakes.Clear(); journey = null; boat = null; routeInk = null; routeSeg = -1;
        }
    }
}
