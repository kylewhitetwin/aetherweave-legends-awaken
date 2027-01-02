using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// War room, step 3: the board. Each campaign stage is a carved stone hex standing on the map along a winding
    /// path (six per chapter, the sixth a boss in obsidian); small stepping stones lead from one to the next.
    /// Cleared stages are inlaid with gold, the next one glows jade, ones not yet open are dark. Tezca is a carved
    /// jade game piece floating over his hex with a slow bob. Tap a hex: he hops there one hex at a time (a little
    /// arc, a click and a puff of dust on each landing), and the stage card opens (the same card as the Campaign
    /// screen: enemies, power, intro, Battle).
    /// </summary>
    public partial class CampaignMapScreen
    {
        // each chapter's road loops round its landmark (owner, 25 Dec: 15-20+ stages a chapter on a 4x4-screen world):
        // it starts on the side you arrive from and ends on the side facing the next chapter, going the long way round,
        // its stones evenly spaced along it however many there are. Each stop is nudged onto land toward the landmark.
        const float HexR = 0.2f, InlayR = 0.135f;
        const float StoneGap = 0.016f;                // between stones along the road, in v units
        static readonly float[] RoadClear = { 0.062f, 0.035f, 0.04f, 0.035f, 0.035f, 0.03f, 0.035f, 0.035f, 0.035f, 0.035f };

        static float Bearing(int chapter, Vector2 to) { var c = RegionAt[chapter]; return Mathf.Atan2(to.y - c.y, (to.x - c.x) * Aspect); }

        /// <summary>Where the journey into this chapter arrives, and where the one out of it leaves (u, v).</summary>
        static bool Arrival(int chapter, out Vector2 at)
        {
            at = Vector2.zero;
            if (chapter <= 0 || chapter - 1 >= Legs.Length) return false;
            var L = Legs[chapter - 1];
            var last = L.sea != null ? (L.walk2.Length > 0 ? L.walk2 : L.sea) : L.walk;
            at = last.Length > 0 ? last[last.Length - 1] : RegionAt[chapter - 1];
            return true;
        }
        static bool Departure(int chapter, out Vector2 at)
        {
            at = Vector2.zero;
            if (chapter < 0 || chapter >= Legs.Length || chapter + 1 >= RegionAt.Length) return false;
            at = Legs[chapter].walk.Length > 0 ? Legs[chapter].walk[0] : (Legs[chapter].sea != null ? Legs[chapter].sea[0] : RegionAt[chapter + 1]);
            return true;
        }

        static Vector2 RoadStop(int chapter, int k, int count)
        {
            var c = RegionAt[chapter];
            Vector2 p;
            float a0 = Arrival(chapter, out p) ? Bearing(chapter, p) : -Mathf.PI * 0.5f;
            float a1 = Departure(chapter, out p) ? Bearing(chapter, p) : a0 + Mathf.PI;
            float ccw = Mathf.Repeat(a1 - a0, Mathf.PI * 2f), cw = Mathf.PI * 2f - ccw;
            const float grow = 0.04f;
            float clear = RoadClear[Mathf.Clamp(chapter, 0, RoadClear.Length - 1)];
            // go round whichever way keeps the road on land (a coastal chapter loops inland); on a tie, the long way
            float longW = ccw >= cw ? ccw : -cw, shortW = ccw >= cw ? -cw : ccw;
            float sweep = RoadRadius(clear, count, shortW, grow) <= 0.075f && OnLand(c, a0, shortW, clear, count, grow) > OnLand(c, a0, longW, clear, count, grow) + 0.15f ? shortW : longW;
            float r0 = RoadRadius(clear, count, sweep, grow);
            if (count <= 1) return new Vector2(c.x + Mathf.Cos(a0) * r0 / Aspect, c.y + Mathf.Sin(a0) * r0);
            // walk the spiral in small steps and drop a stone at each equal share of its length
            const int N = 240;
            float total = 0f; Vector2 prev = Spiral(c, a0, sweep, r0, grow, 0f);
            for (int i = 1; i <= N; i++) { var q = Spiral(c, a0, sweep, r0, grow, i / (float)N); total += new Vector2((q.x - prev.x) * Aspect, q.y - prev.y).magnitude; prev = q; }
            float want = total * k / (count - 1), run = 0f;
            prev = Spiral(c, a0, sweep, r0, grow, 0f);
            for (int i = 1; i <= N; i++)
            {
                var q = Spiral(c, a0, sweep, r0, grow, i / (float)N);
                float d = new Vector2((q.x - prev.x) * Aspect, q.y - prev.y).magnitude;
                if (run + d >= want) return Vector2.Lerp(prev, q, d > 0f ? (want - run) / d : 0f);
                run += d; prev = q;
            }
            return prev;
        }

        static float RoadRadius(float clear, int count, float sweep, float grow)
        {
            return Mathf.Max(clear, (count - 1) * StoneGap / Mathf.Max(0.5f, Mathf.Abs(sweep)) - grow * 0.5f);
        }

        /// <summary>How much of a road round the landmark would stand on land (0..1), sampled along it.</summary>
        static float OnLand(Vector2 c, float a0, float sweep, float clear, int count, float grow)
        {
            float r0 = RoadRadius(clear, count, sweep, grow), n = 0f;
            for (int i = 0; i <= 12; i++)
            {
                var p = Spiral(c, a0, sweep, r0, grow, i / 12f);
                if (Land(p.x, p.y) >= 0.018f && !InLake(p.x, p.y)) n++;
            }
            return n / 13f;
        }

        static Vector2 Spiral(Vector2 c, float a0, float sweep, float r0, float grow, float t)
        {
            float a = a0 + t * sweep, r = r0 + t * grow;
            return new Vector2(c.x + Mathf.Cos(a) * r / Aspect, c.y + Mathf.Sin(a) * r);
        }

        class Hex
        {
            public int index; public StageData s;
            public Vector3 top;                // the centre of its top face
            public Transform t;
            public Material inlay;
            public bool open, cleared, next;
            public int chapter;
            public RectTransform label;
            public CanvasGroup labelGroup;
            public GameObject mark;            // on a city map: the small gold mark while another chapter is shown
        }
        readonly List<Hex> hexes = new List<Hex>();
        Hex HexFor(int index) { foreach (var h in hexes) if (h.index == index) return h; return null; }

        [AutoStaticsCleanup] static int tokenAt = -1;               // the stage index Tezca stands on (kept for the session)
        Transform token;
        float tokenShown;                      // 0..1: drops in once the land has risen
        readonly List<int> hops = new List<int>();
        float hopT; Vector3 hopFrom; int openAfterHops = -1; float openDelay;
        float squash;
        RectTransform labelLayer;
        readonly LabelDeclutter declutter = new LabelDeclutter();

        // ---------------------------------------------------------------------
        // building the board
        // ---------------------------------------------------------------------

        void BuildBoard()
        {
            labelLayer = UI.Fill(UI.Node("HexLabels", root));
            labelLayer.SetAsFirstSibling();   // under the buttons
            if (actShown != 0) { BuildComingCard(); return; }   // Act II has no missions yet
            var stone = RenderKit.Lit(null, new Color32(190, 180, 160, 255), 0.3f);   // pale carved limestone (the wall texture read orange)
            var obsidian = RenderKit.Lit(null, new Color32(26, 22, 28, 255), 0.85f);
            var pebble = RenderKit.Lit(null, new Color32(150, 138, 118, 255), 0.2f);
            var st = MapStages;
            var islet = RenderKit.Lit(null, new Color32(118, 124, 104, 255), 0.2f);
            int nextIndex = -1;
            int gateStone = city == null ? CityGateStone() : -1;   // on the world map one stone stands for the capital's own map
            for (int i = 0; i < st.Count; i++)
            {
                var s = st[i];
                if (s == null || s.chapter < 0 || s.chapter >= RegionAt.Length) continue;
                if (!chapterOpen[s.chapter]) continue;
                if (city == null && CityOf(s) != null && i != gateStone) continue;
                Place place;
                if (!places.TryGetValue(i, out place)) continue;
                var uv = place.uv;
                var h = new Hex { index = i, s = s, chapter = s.chapter, open = StoneOpen(i), cleared = !IsPreviewStone(i) && Game.Save.cleared.Contains(s.id) };
                if (h.open && !h.cleared && nextIndex < 0) { h.next = true; nextIndex = i; }
                var parent = ChapterGroup(s.chapter);
                // stand level on the highest ground under the hex; a skirt below hides into any slope
                // owner screenshot: on slopes they stood up like towers. Now at the ground's average under the hex,
                // a low tile; the skirt below still hides into the slope
                float top = 0f;
                for (int c = 0; c < 7 && city == null; c++)   // a city's plan is flat
                {
                    float a = c * Mathf.PI / 3f; float r = c == 6 ? 0f : HexR * 0.9f;
                    float cu = uv.x + Mathf.Cos(a) * r / WorldW, cv = uv.y + Mathf.Sin(a) * r / WorldH;
                    top += Height(cu, cv, Land(cu, cv)) / 7f;
                }
                var wa = WorldAt(uv.x, uv.y);
                h.top = new Vector3(wa.x, 0.009f + top + 0.045f + place.lift, wa.z);
                var go = new GameObject("Hex " + s.id); go.transform.SetParent(parent, false); go.transform.position = new Vector3(h.top.x, 0f, h.top.z);
                h.t = go.transform;
                bool boss = s.isBoss;
                var body = Piece("Body", HexPrism(boss ? HexR * 1.2f : HexR, -0.3f, h.top.y, 0.02f), boss ? obsidian : stone, h.t);
                body.transform.localPosition = Vector3.zero;
                h.inlay = RenderKit.Lit(null, Color.white, 0.6f, 0.4f);
                var inl = Piece("Inlay", HexPrism(InlayR, h.top.y - 0.01f, h.top.y + 0.012f, 0.008f), h.inlay, h.t);
                inl.transform.localPosition = Vector3.zero;
                PaintHex(h);
                if (place.sea && !(world3D && city == null))   // (the 3D world has its own islets)
                {
                    // a sea stage's stone stands on a small rock islet
                    var rock = Piece("Islet", Meshes.Blob(0.5f, 12, 7), islet, h.t);
                    rock.transform.localScale = new Vector3(0.62f, 0.1f, 0.5f);
                    rock.transform.localPosition = new Vector3(0f, 0.01f, 0f);
                }
                Fold(h.t, HexR);
                hexes.Add(h);
                h.label = MakeLabel(h);
            }
            // stepping stones between neighbouring hexes on the map (a city's plan has its streets instead)
            for (int i = 0; i + 1 < hexes.Count && city == null && !world3D; i++)
            {
                var a = hexes[i]; var b = hexes[i + 1];
                Place pa, pb;   // only between neighbours in one loop (a road or a voyage is walked or sailed instead)
                if (!places.TryGetValue(a.index, out pa) || !places.TryGetValue(b.index, out pb) || pa.loop < 0 || pa.loop != pb.loop) continue;
                var parent = ChapterGroup(b.chapter);
                for (int k = 1; k <= 1; k++)
                {
                    float t = 0.5f;
                    var p = Vector3.Lerp(a.top, b.top, t);
                    float pu = p.x / WorldW + 0.5f, pv = p.z / WorldH + 0.5f;
                    float f = Land(pu, pv);
                    var stoneGo = Piece("Step", Meshes.Cylinder(0.035f, 0.025f, 8, 1f), pebble, parent);
                    stoneGo.transform.position = new Vector3(p.x, 0.009f + (f > 0f ? Height(pu, pv, f) : 0f), p.z);
                    Fold(stoneGo.transform, 0.05f);
                }
            }
            if (city == null && gateStone >= 0 && tokenAt >= 0 && tokenAt < st.Count && CityOf(st[tokenAt]) != null) tokenAt = gateStone;   // in the city: at its gate stone
            if (tokenAt < 0 || HexFor(tokenAt) == null || !HexFor(tokenAt).open) tokenAt = nextIndex >= 0 ? nextIndex : (hexes.Count > 0 ? LastOpen() : -1);
            BuildToken();
            if (city != null) { StartFocus(); StartCityWalkIn(); }
            BuildBeacon();
        }

        /// <summary>In the Test Mode preview a long walk skips the hops round each loop: only stones on a road or a
        /// voyage, and each loop's first and last, are stopped at.</summary>
        bool PreviewWaypoint(int i)
        {
            Place p, a, b;
            if (!places.TryGetValue(i, out p)) return false;
            if (p.leg >= 0) return true;
            bool firstOrLast = !places.TryGetValue(i - 1, out a) || a.loop != p.loop || !places.TryGetValue(i + 1, out b) || b.loop != p.loop;
            return firstOrLast;
        }

        int journeyChecked = -1;
        /// <summary>When a hop starts: a journey along the map's paths if the way there needs one.</summary>
        bool StartJourneyTo(Hex cur, Hex to)
        {
            if (cur == null || to == null || journeyChecked == to.index) return false;
            journeyChecked = to.index;
            journey = JourneyBetween(cur, to);
            return journey != null;
        }

        int LastOpen() { int best = -1; foreach (var h in hexes) if (h.open) best = h.index; return best; }

        Transform ChapterGroup(int chapter)
        {
            foreach (var g in groups) if (g.chapter == chapter) return g.t;
            return worldRoot;
        }

        /// <summary>A point near the one asked for that is on solid land in the same chapter (the coast is noisy).</summary>
        static Vector2 SnapToLand(Vector2 want, int chapter)
        {
            // walk in toward the chapter's landmark until there is firm ground (keeps coastal roads on the shore)
            var c = RegionAt[chapter];
            for (int k = 0; k <= 20; k++)
            {
                var p = Vector2.Lerp(want, c, k * 0.04f);
                if (Land(p.x, p.y) >= 0.018f && !InLake(p.x, p.y)) return p;
            }
            // the landmark itself stands in water (Tetzcatlan's lake): look round the spot instead
            float m;
            for (int ring = 1; ring <= 14; ring++)
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Mathf.PI / 6f, r = ring * 0.005f;
                    var p = want + new Vector2(Mathf.Cos(a) * r / Aspect, Mathf.Sin(a) * r);
                    if (Land(p.x, p.y) >= 0.018f && !InLake(p.x, p.y) && Region(p.x, p.y, out m) == chapter) return p;
                }
            return want;
        }


        /// <summary>The colours of a hex: gold inlay once cleared, a jade glow on the next one, dark stone if not open yet; bosses' inlay is red.</summary>
        void PaintHex(Hex h)
        {
            if (h.cleared) { h.inlay.color = new Color32(214, 168, 72, 255); RenderKit.Emit(h.inlay, new Color(0.25f, 0.18f, 0.05f)); }
            else if (h.next) { h.inlay.color = new Color32(70, 200, 150, 255); RenderKit.Emit(h.inlay, new Color(0.1f, 0.5f, 0.35f)); }
            else if (h.open) { h.inlay.color = new Color32(120, 170, 150, 255); }
            else h.inlay.color = new Color32(104, 98, 90, 255);   // slate, not a black hole
            if (h.s.isBoss && !h.cleared) { h.inlay.color = h.open ? new Color32(214, 70, 56, 255) : new Color32(90, 36, 32, 255); if (h.open) RenderKit.Emit(h.inlay, new Color(0.45f, 0.08f, 0.05f)); }
        }

        /// <summary>A hexagonal prism, flat on top, with a small bevel round the top edge (the carved stone look).</summary>
        static Mesh HexPrism(float r, float y0, float y1, float bevel)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            var ring = new Vector3[6]; var inner = new Vector3[6];
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + Mathf.PI / 6f;
                ring[i] = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                inner[i] = ring[i] * ((r - bevel) / r);
            }
            for (int i = 0; i < 6; i++)
            {
                int j = (i + 1) % 6;
                // side wall
                var nrm = ((ring[i] + ring[j]) * 0.5f).normalized;
                int b = v.Count;
                v.Add(ring[i] + Vector3.up * y0); v.Add(ring[j] + Vector3.up * y0); v.Add(ring[j] + Vector3.up * (y1 - bevel)); v.Add(ring[i] + Vector3.up * (y1 - bevel));
                for (int k = 0; k < 4; k++) n.Add(nrm);
                t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b); t.Add(b + 3); t.Add(b + 2);
                // bevel
                var bn = (nrm + Vector3.up).normalized;
                b = v.Count;
                v.Add(ring[i] + Vector3.up * (y1 - bevel)); v.Add(ring[j] + Vector3.up * (y1 - bevel)); v.Add(inner[j] + Vector3.up * y1); v.Add(inner[i] + Vector3.up * y1);
                for (int k = 0; k < 4; k++) n.Add(bn);
                t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b); t.Add(b + 3); t.Add(b + 2);
            }
            int c = v.Count; v.Add(Vector3.up * y1); n.Add(Vector3.up);
            for (int i = 0; i < 6; i++) { v.Add(inner[i] + Vector3.up * y1); n.Add(Vector3.up); }
            for (int i = 0; i < 6; i++) { t.Add(c); t.Add(c + 1 + (i + 1) % 6); t.Add(c + 1 + i); }
            var m = new Mesh { name = "Hex" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        /// <summary>A small plaque over the hex: the stage number, and "Boss" where one waits. A cleared hex shows its gold inlay.</summary>
        RectTransform MakeLabel(Hex h)
        {
            var plate = UI.Image(labelLayer, new Color(0.08f, 0.06f, 0.05f, 0.82f), UI.Pill, "Label " + h.s.id);
            plate.raycastTarget = false;
            var rt = plate.rectTransform; rt.sizeDelta = new Vector2(h.s.isBoss ? 150 : 92, 40);
            if (city == null && CityOf(h.s) != null) return CityGateLabel(h, plate);   // the capital's gate stone: its name and how much is done
            var txt = UI.Text(plate.transform, h.s.id + (h.s.isBoss ? "  Boss" : ""), 24, h.open ? (h.next ? (Color)new Color32(120, 236, 190, 255) : UI.Gold) : UI.Mute, TextAnchor.UpperCenter, true, FontStyle.Bold);
            UI.Fill(txt.rectTransform, 4, 4, 4, 0); txt.raycastTarget = false;
            h.labelGroup = plate.gameObject.AddComponent<CanvasGroup>();
            h.labelGroup.blocksRaycasts = false;
            return rt;
        }

        // ---------------------------------------------------------------------
        // Tezca, the jade game piece
        // ---------------------------------------------------------------------

        void BuildToken()
        {
            if (tokenAt < 0) return;
            token = JadeTezca.Build(worldRoot);   // the same piece walks the patolli board (beta 2)
            token.localScale = Vector3.one * 1.0f;
            var h = HexFor(tokenAt);
            token.localPosition = h != null ? h.top + Vector3.up * 0.14f : Vector3.zero;
            token.gameObject.SetActive(false);
            tokenShown = 0f;
        }

        // ---------------------------------------------------------------------
        // every frame: the token, its hops, the labels, the glow of the next hex
        // ---------------------------------------------------------------------

        void UpdateBoard(float dt, bool risen)
        {
            float time = Time.unscaledTime;
            // the next stage's inlay breathes
            foreach (var h in hexes)
                if (h.next && h.inlay != null) RenderKit.Emit(h.inlay, new Color(0.1f, 0.5f, 0.35f) * (0.6f + 0.6f * Mathf.Sin(time * 2.4f)));

            if (token != null && tokenAt >= 0)
            {
                // the piece drops onto the board once the land is up
                if (risen && tokenShown < 1f)
                {
                    if (!token.gameObject.activeSelf) { token.gameObject.SetActive(true); }
                    tokenShown = Mathf.Min(1f, tokenShown + dt * 2.2f);
                    if (tokenShown >= 1f) Landing(HexFor(tokenAt));
                }
                var cur = HexFor(tokenAt);
                if (cityWalk != null) { if (cityWalk.started && StepCityWalk(dt)) EndCityWalk(); }
                else if (journey != null && journey.test) UpdateTestJourney(dt);
                else if (hops.Count > 0 && (journey != null || StartJourneyTo(cur, HexFor(hops[0]))))
                {
                    // the next stone is along a road or a voyage, or in the next chapter: the way there, on foot and by boat
                    var to = HexFor(hops[0]);
                    if (UpdateJourney(dt * tripRush))
                    {
                        journey = null; ClearRouteInk(); journeyChecked = -1;
                        tokenAt = hops[0]; hops.RemoveAt(0);
                        token.localPosition = to.top + Vector3.up * 0.14f;
                        Landing(to);
                        hopFrom = token.localPosition; hopT = 0f;
                        GlideTo(new Vector2(to.top.x, to.top.z), ChapterS);
                        if (hops.Count == 0 && openAfterHops >= 0) openDelay = 0.3f;
                    }
                }
                else if (hops.Count > 0)
                {
                    var to = HexFor(hops[0]);
                    hopT += dt * tripRush / 0.34f;
                    float k = Mathf.Clamp01(hopT);
                    var p = Vector3.Lerp(hopFrom, to.top + Vector3.up * 0.14f, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.38f;
                    token.localPosition = p;
                    var dir = to.top - hopFrom; dir.y = 0f;
                    if (dir.sqrMagnitude > 0.0001f) token.rotation = Quaternion.Slerp(token.rotation, Quaternion.LookRotation(dir), dt * 12f);
                    if (k >= 1f)
                    {
                        journeyChecked = -1;
                        tokenAt = hops[0]; hops.RemoveAt(0);
                        Landing(to);
                        hopFrom = token.localPosition; hopT = 0f;
                        if (hops.Count == 0 && openAfterHops >= 0) openDelay = 0.3f;
                    }
                    FollowToken(dt);
                }
                else if (cur != null)
                {
                    // floating over his hex: a slow bob, a gentle turn toward the camera
                    float drop = 1f - tokenShown;
                    float bob = Mathf.Sin(time * 2.1f) * 0.028f;
                    token.localPosition = cur.top + Vector3.up * (0.14f + bob + drop * drop * 1.6f);
                    var face = cam.transform.position - token.position; face.y = 0f;
                    if (face.sqrMagnitude > 0.001f) token.rotation = Quaternion.Slerp(token.rotation, Quaternion.LookRotation(face) * Quaternion.Euler(0f, Mathf.Sin(time * 0.7f) * 14f, 0f), dt * 2f);
                }
                // a squash on landing, springing back
                squash = Mathf.MoveTowards(squash, 0f, dt * 4f);
                float sq = Mathf.Sin(squash * Mathf.PI) * 0.18f;
                token.localScale = new Vector3(1f + sq, 1f - sq, 1f + sq);
                if (openDelay > 0f && (openDelay -= dt) <= 0f && openAfterHops >= 0)
                {
                    int idx = openAfterHops; openAfterHops = -1;
                    if (city == null && CityOf(MapStages[idx]) != null) EnterCity(CityOf(MapStages[idx]));   // arrived at the capital: into its own map
                    else if (IsPreviewStone(idx)) GameRoot.I.Toast("Preview stone " + MapStages[idx].id);
                    else
                    {
                        if (CampaignScreen.Waiting()) return;
                        CampaignScreen.ReturnTo(ScreenId.CampaignMap3D, ScreenId.Campaign);   // after the battle, back here
                        CampaignScreen.Prepare(Game.DB.stages[idx]);
                    }
                }
            }
            // the piece hides past the paper's frame (the jade button brings the view back to him)
            if (token != null && tokenShown > 0f)
            {
                var lp = token.localPosition;
                bool vis = Inside(OnPaper(lp.x, lp.z)) > 0.05f;
                if (token.gameObject.activeSelf != vis) token.gameObject.SetActive(vis);
            }
            PlaceLabels(risen);
            UpdatePuffs(dt);
            UpdateWakes(dt);
            UpdateFindsAndSpots(risen);
            UpdateBeacon(risen);
        }

        /// <summary>A landing: a click, a squash and a puff of dust round the hex.</summary>
        void Landing(Hex h)
        {
            if (h == null) return;
            squash = 1f;
            AudioManager.I.Sfx("click");
            Puff(h.top + Vector3.up * 0.01f);
            Pad.Rumble(0.15f, 0.1f, 0.06f);
        }

        void FollowToken(float dt)
        {
            var lp = token.localPosition;
            viewC = Vector2.Lerp(viewC, new Vector2(lp.x, lp.z - 0.3f / viewS), dt * 2.5f);
        }

        /// <summary>A tap on the map: the nearest hex under the finger. Open: Tezca hops there (his own hex opens its card);
        /// not open yet: says which stage comes first.</summary>
        void TapAt(Vector2 screen)
        {
            if (tokenShown < 1f) return;
            if (hops.Count > 0 || journey != null || cityWalk != null) { FinishTrip(); return; }   // another tap: he is there
            if (TapFindOrSpot(screen)) return;
            if (city != null && TapCityGate(screen)) return;
            Hex best = null; float bestD = Screen.height * 0.07f;
            foreach (var h in hexes)
            {
                if (!h.t.gameObject.activeInHierarchy) continue;
                var sp = cam.WorldToScreenPoint(worldRoot.TransformPoint(h.top));
                if (sp.z <= 0f) continue;
                float d = (new Vector2(sp.x, sp.y) - screen).magnitude * (InFocus(h) ? 1f : 1.6f);   // the chapter shown comes first
                if (d < bestD) { bestD = d; best = h; }
            }
            if (best == null) return;
            if (!InFocus(best)) { Focus(best.chapter, false); return; }   // a small mark: its chapter comes up
            if (!best.open)
            {
                var prev = best.index > 0 ? MapStages[best.index - 1] : null;
                GameRoot.I.Toast(prev != null ? "Clear " + prev.id + " first" : "Not open yet");
                AudioManager.I.Sfx("click", 0.8f);
                return;
            }
            if (best.index == tokenAt && city == null && CityOf(best.s) != null) { EnterCity(CityOf(best.s)); return; }
            if (best.index == tokenAt && IsPreviewStone(best.index)) { GameRoot.I.Toast("Preview stone " + best.s.id); return; }
            if (best.index == tokenAt) { if (CampaignScreen.Waiting()) return; AudioManager.I.Sfx("choice"); CampaignScreen.ReturnTo(ScreenId.CampaignMap3D, ScreenId.Campaign); CampaignScreen.Prepare(best.s); return; }
            HopTo(best);
        }

        /// <summary>Tezca goes to a stone, stage by stage through the open hexes between; its card opens when he is there.</summary>
        void HopTo(Hex best)
        {
            hops.Clear();
            if (city == null && world3D)
            {
                hops.Add(best.index); hopFrom = token.localPosition; hopT = 0f; journeyChecked = -1; openAfterHops = best.index; SetRush(best);   // straight there by the roads
                return;
            }
            if (city != null)
            {
                // straight there by the streets, not by way of every mission between
                cityWalk = WalkTo(token.localPosition, best.top); cityWalk.to = best; cityWalk.open = cityWalk.started = true;
                return;
            }
            bool far = Mathf.Abs(best.index - tokenAt) > 12;   // a long way: only the road's stones and each loop's ends
            int step = best.index > tokenAt ? 1 : -1;
            for (int i = tokenAt + step; ; i += step)
            {
                var h = HexFor(i);
                if (h != null && h.open && ((!previewAll && !far) || i == best.index || PreviewWaypoint(i))) hops.Add(i);
                if (i == best.index) break;
            }
            hopFrom = token.localPosition; hopT = 0f;
            openAfterHops = best.index;
            SetRush(best);
        }

        void PlaceLabels(bool risen)
        {
            if (labelLayer == null) return;
            declutter.Clear();
            int order = 0;
            foreach (var h in hexes)
            {
                order++;
                if (h.label == null) continue;
                var sp = cam.WorldToScreenPoint(worldRoot.TransformPoint(h.top + Vector3.up * 0.02f));
                bool show = risen && sp.z > 0f && h.t.gameObject.activeInHierarchy && (viewS >= 0.5f || h.index == tokenAt || h.next) && (InFocus(h) || h.next);   // zoomed out, only Tezca's and the next stage keep their plaques
                Vector2 local;
                if (sp.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(labelLayer, new Vector2(sp.x, sp.y), null, out local))
                    h.label.anchoredPosition = local + new Vector2(0f, -46f);   // just below the hex
                // owner screenshot: crowded labels piled up; where they would overlap, the less important ones wait
                // until you zoom in (Tezca's stage, then the next one, then bosses come first)
                int pri = h.index == tokenAt ? 0 : h.next ? 1 : h.s.isBoss ? 2 : 3;
                declutter.Add(h.label, h.labelGroup, show, pri * 1000 + order);
            }
            declutter.Apply(Time.unscaledDeltaTime * 3f);
        }

        // dust puffs: a soft ring that spreads and fades
        class Puff_ { public Transform t; public Material m; public float age; }
        readonly List<Puff_> puffs = new List<Puff_>();

        void Puff(Vector3 at)
        {
            var m = RenderKit.Unlit(UI.Soft != null ? UI.Soft.texture : null, new Color(0.85f, 0.78f, 0.64f, 0.6f), 3001);
            var go = Piece("Puff", Meshes.FlatQuad(0.5f), m, worldRoot);
            go.transform.localPosition = at;
            puffs.Add(new Puff_ { t = go.transform, m = m, age = 0f });
        }

        void UpdatePuffs(float dt)
        {
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                var p = puffs[i];
                p.age += dt / 0.45f;
                if (p.age >= 1f) { Object.Destroy(p.t.gameObject); puffs.RemoveAt(i); continue; }
                p.t.localScale = Vector3.one * (0.6f + p.age * 1.4f);
                var c = p.m.color; c.a = 0.6f * (1f - p.age); p.m.color = c;
            }
        }
    }
}
