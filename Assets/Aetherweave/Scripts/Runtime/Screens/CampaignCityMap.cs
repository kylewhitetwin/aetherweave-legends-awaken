using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>
    /// War room step 8 (owner-approved plan, 25 Dec): a city's own map. The missions in a city stand on its own plan,
    /// not crowded round its stone on the world map. Owner's choices: a parchment plan (ink streets, hatched blocks,
    /// the lake in washes), small buildings standing up from it; Tonatitlan's is the biggest and scrolls, laid out like
    /// the 3D Lodge's city; homecomings play here too.
    ///
    /// On the world map one stone at the capital stands for all of them ("Tonatitlan  7/16"): tap it (or arrive there)
    /// and the city's map opens; Tezca walks in from the road out of the city. "‹ World map", or the gate on the road out,
    /// takes him back. The plan is painted once a session (CityTexture) and lies on one quad cut to the paper's window
    /// each time the view moves, so nothing reaches past the frame. Positions are the Lodge's own, in metres (x east,
    /// z north), and are turned into the plan's world units here.
    /// </summary>
    public partial class CampaignMapScreen
    {
        class CityPlan
        {
            public string id, name; public int chapter;
            public float x0, x1, z0, z1;     // the plan's edges, in the Lodge's metres
            public float w, h;               // its size in world units (the view scrolls over it)
            public Vector2 gate;             // the road out to the world map
        }

        // Tonatitlan: from Bram's yard on the west shore, over the causeway and the walled island, to the chinampa
        // fields east of it; two screens across
        static readonly CityPlan TonatitlanPlan = new CityPlan
        {
            id = "tonatitlan", name = "Tonatitlan", chapter = 0,
            x0 = -270f, x1 = 205f, z0 = -185f, z1 = 190f,
            w = 32f, h = 32f * 375f / 475f,
            gate = new Vector2(-250f, 36f),
        };

        [AutoStaticsCleanup] static CityPlan city;                    // the city map open now (null: the world map)
        [AutoStaticsCleanup] static Vector2 citySavedC; [AutoStaticsCleanup] static float citySavedS; [AutoStaticsCleanup] static string citySavedId;
        [AutoStaticsCleanup] static bool cityWalkInPending;          // he has just come in from the world map: he walks in from the road
        [AutoStaticsCleanup] static Texture2D cityTex; [AutoStaticsCleanup] static int cityTexQuality = -1; [AutoStaticsCleanup] static string cityTexId;

        /// <summary>The city whose own map a stage stands on (null: it stands on the world map). Only the capital's map
        /// is built so far; the other cities keep their loops until their chapters are.</summary>
        static CityPlan CityOf(StageData s)
        {
            if (s == null) return null;
            if (s.AtHome) return TonatitlanPlan;
            if (LandOf(s.chapter) == TonatitlanPlan.chapter && !s.OnRoad && !s.AtSea) return TonatitlanPlan;   // Chapter XI's stages are in the capital too
            return null;
        }

        // Chapter I's missions at the places they happen (Lodge metres)
        static readonly Dictionary<string, Vector2> TonatitlanSpots = new Dictionary<string, Vector2>
        {
            { "1-1",  new Vector2(30.2f, -3.2f) },       // the market
            { "1-2",  new Vector2(164f, -14f) },     // the canal gardens: the chinampas
            { "1-3",  new Vector2(-30f, 66.3f) },      // the council hall, in the palace
            { "1-4",  new Vector2(39.1f, 27.9f) },       // Corin's clinic, near the market
            { "1-5",  new Vector2(-168f, -27f) },    // the herb plots
            { "1-6",  new Vector2(-158.1f, -36.4f) },    // Lanu's patch, at the plots' end
            { "1-7",  new Vector2(-42f, -56f) },     // the schoolroom off the temple plaza
            { "1-8",  new Vector2(-76f, -50f) },     // the lane
            { "1-9", new Vector2(50f, -17.1f) },      // Garrick's forge, at the market's edge
            { "1-10", new Vector2(92.2f, -134.8f) },     // the quarry gate
            { "1-11", new Vector2(0f, 28f) },        // outside the council doors
            { "2-1",  new Vector2(128f, -10f) },     // Chapter II sets out from the East Gate's water stairs
            { "3-10", new Vector2(-37.3f, 54.9f) },      // Chapter III's homecoming in the council hall
            { "3-11", new Vector2(-18.9f, 77.5f) },      // the envoy named before the council
            { "3-12", new Vector2(132.3f, -1.7f) },       // setting out again from the East Gate
            { "4-15", new Vector2(-23.9f, 96.8f) },      // Chapter IV's homecoming before the council
            { "5-1",  new Vector2(-53f, 82f) },      // Elden's desk in the palace archive
            { "5-2",  new Vector2(150f, -22f) },     // Ari's canoe at the eastern landing
            { "5-11", new Vector2(-53f, 98f) },     // Chapter V's homecoming: the archive, then the council
            { "6-1",  new Vector2(-50f, 66f) },      // the council sends the envoy to Chalchapan
            { "7-9", new Vector2(-0.8f, 81.3f) },       // Chapter VII's homecoming: the palace steps, then the council
            { "7-10", new Vector2(10f, 110f) },      // the corridor outside Tezca's room
            { "8-1",  new Vector2(-38.9f, 67.1f) },      // the council lets Tezca go south
            { "9-11", new Vector2(-30f, 58f) },      // Chapter IX's homecoming: the docks, the council, the palace steps
            { "10-1", new Vector2(-20f, -40f) },     // One Day: the steam bath and the market
            { "10-2", new Vector2(45f, -82f) },      // the great ball court, then Mazātl's garden
            { "10-3", new Vector2(-9.1f, 81.2f) },      // Kanek's confession, then the council
            { "11-1", new Vector2(1.2f, 41.4f) }, // home over the south causeway; Huemac forgives Tezca on the palace steps
            { "11-2", new Vector2(-50.6f, 89.3f) }, // the war council, the lake drawn in flour; then Kanek's cell
            { "11-3", new Vector2(172f, 12f) }, // the timber yard on the east shore
            { "11-4", new Vector2(120f, 22f) }, // the eastern wall: Aldent's answer
            { "11-5", new Vector2(32.7f, 141.3f) }, // Tochin and Huemac on the north wall
            { "11-6", new Vector2(-21f, 148.3f) }, // Bartholomew at the last cut of the north causeway
            { "11-7", new Vector2(52f, 92f) }, // night on the walls
            { "11-8", new Vector2(-150f, -4f) }, // Tezca can't sleep, on the west wall
            { "11-9", new Vector2(-167.4f, -18.4f) }, // Vesper among the torches
            { "11-10", new Vector2(14.8f, 84.7f) }, // the split, on the palace stairs
            { "11-11", new Vector2(182f, -80f) }, // war canoes on the lake
            { "11-12", new Vector2(160f, -112f) }, // Aurelian on the shallows
            { "11-13", new Vector2(0f, -178f) }, // Bram's line on the south causeway
            { "11-14", new Vector2(0f, -161f) }, // Caelum on the south causeway
            { "11-15", new Vector2(19.1f, -2f) }, // the basin in the great plaza
            { "11-16", new Vector2(-252f, 40f) }, // the aqueduct on the western hill
            { "11-17", new Vector2(-68.7f, -22.2f) }, // thirst: the cisterns, the west gate, the temple plaza
            { "11-18", new Vector2(-30f, -60f) }, // the clinic behind Renzo's stall
            { "11-19", new Vector2(-240f, 10f) }, // the spring run under the hill
            { "11-20", new Vector2(80f, -60f) }, // Elden's archive, and the street to the schoolroom
            { "11-21", new Vector2(44.3f, -74.3f) }, // Elden in the archive streets
            { "11-22", new Vector2(30f, -92f) }, // the hill road
            { "11-23", new Vector2(-12.9f, -109.4f) }, // Durgan at the temple hill gates
            { "11-24", new Vector2(30f, -104f) }, // the last bridge over the great canal
            { "11-25", new Vector2(-19.8f, -113.6f) }, // the last night on the temple steps
            { "11-26", new Vector2(11.1f, -128.3f) }, // Carrasco on the steps
            { "11-27", new Vector2(13.7f, -113.6f) }, // the Sun Chamber
            { "11-28", new Vector2(-1.8f, -129.2f) }, // Tezca against Aldent
            { "11-29", new Vector2(-53f, 30f) }, // the burning city; the canoe in the canals
            { "11-30", new Vector2(27.8f, 65.4f) }, // dawn on the palace steps: the exile
        };

        // homecomings (and any city stage without a spot of its own) take these in turn
        static readonly Vector2[] TonatitlanHomes =
        {
            new Vector2(-3.5f, -12.9f), new Vector2(1.9f, -41.7f), new Vector2(-14.1f, 97.4f), new Vector2(32.7f, 72.2f), new Vector2(95.5f, 113.7f), new Vector2(-96.9f, 108.9f), new Vector2(-87.5f, -78f), new Vector2(-117.4f, 10.4f), new Vector2(133.8f, 51.8f), new Vector2(-32.9f, 113.6f), new Vector2(40f, -120f), new Vector2(108f, -3.5f),
        };

        // the district names on the plan (all the Lodge's own)
        static readonly KeyValuePair<string, Vector2>[] TonatitlanNames =
        {
            new KeyValuePair<string, Vector2>("Temple of the Sun", new Vector2(0f, -119f)),
            new KeyValuePair<string, Vector2>("Tonatitlan Market", new Vector2(50f, -47f)),
            new KeyValuePair<string, Vector2>("Royal Gardens", new Vector2(0f, 110f)),
            new KeyValuePair<string, Vector2>("The Feather-workers' Quarter", new Vector2(-112f, 68f)),
            new KeyValuePair<string, Vector2>("The Fishers' Quarter", new Vector2(112f, 68f)),
            new KeyValuePair<string, Vector2>("The Potters' Quarter", new Vector2(-112f, -121f)),
            new KeyValuePair<string, Vector2>("The Stonemasons' Quarter", new Vector2(112f, -121f)),
            new KeyValuePair<string, Vector2>("The Chinampas", new Vector2(176f, 92f)),
            new KeyValuePair<string, Vector2>("Mazātl's Herb Garden", new Vector2(-163f, -54f)),
            new KeyValuePair<string, Vector2>("Bram's Training Yard", new Vector2(-238f, -44f)),
            new KeyValuePair<string, Vector2>("The West Gate", new Vector2(-140f, -32f)),
        };

        static Vector2 CityUv(CityPlan c, Vector2 m) { return new Vector2((m.x - c.x0) / (c.x1 - c.x0), (m.y - c.z0) / (c.z1 - c.z0)); }
        static Vector3 CityPoint(Vector2 m) { var uv = CityUv(city, m); return WorldAt(uv.x, uv.y); }
        static float CityM { get { return city.w / (city.x1 - city.x0); } }   // world units per metre

        /// <summary>On a city's map: only its own stages, each at its spot.</summary>
        static void BuildCityPlaces()
        {
            places.Clear();
            var st = MapStages;
            int home = 0;
            for (int i = 0; i < st.Count; i++)
            {
                var s = st[i];
                if (s == null || CityOf(s) != city) continue;
                Vector2 m;
                if (!TonatitlanSpots.TryGetValue(s.id, out m)) m = TonatitlanHomes[home++ % TonatitlanHomes.Length];
                places[i] = new Place { uv = CityUv(city, m), loop = 0 };
            }
        }

        // =====================================================================
        // the world map's side: the one stone at the capital
        // =====================================================================

        /// <summary>Which of the capital's stages its one stone on the world map stands for: the first one open and not
        /// cleared, else the one Tezca is on, else the last one open (or the first, before any is).</summary>
        int CityGateStone()
        {
            var st = MapStages;
            int last = -1, first = -1;
            for (int i = 0; i < st.Count; i++)
            {
                var s = st[i];
                if (CityOf(s) == null || !chapterOpen[s.chapter]) continue;
                if (first < 0) first = i;
                if (!StoneOpen(i)) continue;
                bool cleared = !IsPreviewStone(i) && Game.Save.cleared.Contains(s.id);
                if (!cleared) return i;
                last = i;
            }
            if (tokenAt >= 0 && tokenAt < st.Count && CityOf(st[tokenAt]) != null && StoneOpen(tokenAt)) return tokenAt;
            return last >= 0 ? last : first;
        }

        /// <summary>How many of a city's stages (in the chapters reached) are cleared.</summary>
        void CityProgress(CityPlan c, out int done, out int total)
        {
            done = 0; total = 0;
            var st = MapStages;
            for (int i = 0; i < st.Count; i++)
            {
                var s = st[i];
                if (CityOf(s) != c || !chapterOpen[s.chapter]) continue;
                total++;
                if (!IsPreviewStone(i) && Game.Save.cleared.Contains(s.id)) done++;
            }
        }

        RectTransform CityGateLabel(Hex h, UnityEngine.UI.Image plate)
        {
            var c = CityOf(h.s);
            int done, total; CityProgress(c, out done, out total);
            var rt = plate.rectTransform; rt.sizeDelta = new Vector2(230, 62);
            var txt = UI.Text(plate.transform, c.name, 24, h.next ? (Color)new Color32(120, 236, 190, 255) : UI.Gold, TextAnchor.UpperCenter, true, FontStyle.Bold);
            UI.Fill(txt.rectTransform, 4, 4, 4, 0); txt.raycastTarget = false;
            var n = UI.Text(plate.transform, done + " / " + total, 20, UI.Gold, TextAnchor.LowerCenter);
            UI.Fill(n.rectTransform, 2, 0, 2, 4); n.raycastTarget = false;
            h.labelGroup = plate.gameObject.AddComponent<CanvasGroup>();
            h.labelGroup.blocksRaycasts = false;
            return rt;
        }

        void EnterCity(CityPlan c)
        {
            if (c == null) return;
            city = c; cityWalkInPending = true;
            AudioManager.I.Sfx("page");
            GameRoot.I.Navigate(ScreenId.CampaignMap3D);
        }

        void LeaveCity(bool walked)
        {
            city = null; cityWalkInPending = false;
            AudioManager.I.Sfx(walked ? "page" : "choice");
            GameRoot.I.Navigate(ScreenId.CampaignMap3D);
        }

        // =====================================================================
        // building the city's map
        // =====================================================================

        GameObject cityPlane; Mesh cityMesh;
        Material cityGateMat;
        bool cityDone;                        // every open stage here is cleared: the road out glows
        class CityLabel { public RectTransform rt; public CanvasGroup cg; public Vector3 at; }
        readonly List<CityLabel> cityLabels = new List<CityLabel>();
        RectTransform cityLabelLayer, cityGatePlate;
        Vector3 cityGateAt;

        void BuildCity()
        {
            // the stones' own group first (ChapterGroup finds it), then the districts' buildings, each popping up as the roll passes
            var stones = new GameObject("CityStones").transform; stones.SetParent(worldRoot, false);
            groups.Add(new Group { t = stones, anchor = Vector3.zero, chapter = city.chapter });

            PickLook(hearth ? -1 : ChapterToShow());   // whole, or one of Chapter XI's looks (CampaignCitySiege)
            cityMesh = new Mesh { name = "CityPlan" };
            cityMesh.MarkDynamic();
            cityPlane = new GameObject("CityPlan");
            cityPlane.transform.SetParent(worldRoot, false);
            cityPlane.AddComponent<MeshFilter>().sharedMesh = cityMesh;
            var mat = RenderKit.Lit(CityTexture(quality), Color.white, 0.12f);
            cityPlane.AddComponent<MeshRenderer>().sharedMaterial = mat;

            BuildCityBuildings();

            // done here: no stage of the city open and still to clear
            cityDone = true;
            var st = MapStages;
            for (int i = 0; i < st.Count; i++)
                if (CityOf(st[i]) == city && chapterOpen[st[i].chapter] && StoneOpen(i) && (IsPreviewStone(i) || !Game.Save.cleared.Contains(st[i].id))) { cityDone = false; break; }

            if (hearth) return;   // its places have names of their own
            // the district names, in ink, and the road out's plaque
            cityLabelLayer = UI.Fill(UI.Node("CityNames", root));
            cityLabelLayer.SetAsFirstSibling();
            foreach (var kv in TonatitlanNames)
            {
                var t = UI.Text(cityLabelLayer, kv.Key, 22, HasModel(quality) ? new Color32(255, 240, 206, 255) : new Color32(70, 44, 26, 255), TextAnchor.MiddleCenter, false, FontStyle.BoldAndItalic);
                t.raycastTarget = false;
                var o = t.gameObject.AddComponent<UnityEngine.UI.Outline>(); o.effectColor = HasModel(quality) ? new Color(0.16f, 0.08f, 0.04f, 0.9f) : new Color(1f, 0.95f, 0.84f, 0.7f); o.effectDistance = new Vector2(1.5f, -1.5f);
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                t.rectTransform.sizeDelta = new Vector2(420, 34);
                cityLabels.Add(new CityLabel { rt = t.rectTransform, cg = t.gameObject.AddComponent<CanvasGroup>(), at = CityPoint(kv.Value) + Vector3.up * 0.05f });
            }
            var plate = UI.Image(cityLabelLayer, new Color(0.08f, 0.06f, 0.05f, 0.82f), UI.Pill, "RoadOut");
            plate.raycastTarget = false;
            cityGatePlate = plate.rectTransform; cityGatePlate.anchorMin = cityGatePlate.anchorMax = new Vector2(0.5f, 0.5f);
            cityGatePlate.sizeDelta = new Vector2(190, 42);
            var gt = UI.Text(plate.transform, "World map", 22, cityDone ? (Color)new Color32(120, 236, 190, 255) : UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Fill(gt.rectTransform); gt.raycastTarget = false;
            cityGatePlate.gameObject.AddComponent<CanvasGroup>();
            lastS = -1f;
        }

        void DestroyCity()
        {
            if (cityMesh != null) Object.Destroy(cityMesh);
            cityMesh = null; cityPlane = null;   // the plan's painting is kept for the session
            cityLabels.Clear();
            FreeCityModel();
        }

        /// <summary>The first view of a city: where it was left, or (just come in) on the road in at a middling zoom.</summary>
        void StartCityView()
        {
            if (!cityWalkInPending && citySavedS > 0f && citySavedId == city.id) { viewC = citySavedC; viewS = citySavedS; return; }
            var h = HexFor(tokenAt);
            var at = cityWalkInPending ? CityPoint(city.gate) : h != null ? h.top : Vector3.zero;
            viewC = new Vector2(at.x, at.z); viewS = 0.8f;
        }

        /// <summary>Cuts the plan's quad to the paper's window (and the roll's edge while it unrolls).</summary>
        void UpdateCityPlane()
        {
            if (cityMesh == null) return;
            float right = Mathf.Min(HalfX, contactR - 0.15f);
            float hw = city.w * 0.5f, hh = city.h * 0.5f;
            float x0 = Mathf.Max(-hw, viewC.x - HalfX / viewS), x1 = Mathf.Min(hw, viewC.x + right / viewS);
            float z0 = Mathf.Max(-hh, viewC.y - HalfZ / viewS), z1 = Mathf.Min(hh, viewC.y + HalfZ / viewS);
            bool show = x1 > x0 && z1 > z0;
            if (cityPlane.activeSelf != show) cityPlane.SetActive(show);
            if (!show) return;
            float y = 0.007f / Mathf.Max(0.05f, viewS);   // just over the paper whatever the zoom
            cityMesh.Clear();
            cityMesh.vertices = new[] { new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0) };
            cityMesh.uv = new[] { new Vector2((x0 + hw) / city.w, (z0 + hh) / city.h), new Vector2((x0 + hw) / city.w, (z1 + hh) / city.h), new Vector2((x1 + hw) / city.w, (z1 + hh) / city.h), new Vector2((x1 + hw) / city.w, (z0 + hh) / city.h) };
            cityMesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            cityMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            cityMesh.RecalculateBounds();
        }

        void UpdateCityLabels()
        {
            if (cityLabelLayer == null) return;
            bool on = !unrolling && landWave >= MapW * 0.5f + 3.4f;
            float a0 = on ? Mathf.Clamp01((viewS - 0.5f) / 0.12f) : 0f;
            foreach (var l in cityLabels)
            {
                var p = OnPaper(l.at.x, l.at.z);
                float a = Inside(p) > 0.5f ? a0 : 0f;
                l.cg.alpha = a;
                if (a <= 0f) continue;
                Place2D(l.rt, l.at);
            }
            var gp = OnPaper(cityGateAt.x, cityGateAt.z);
            bool g = on && Inside(gp) > 0.4f;
            if (cityGatePlate.gameObject.activeSelf != g) cityGatePlate.gameObject.SetActive(g);
            if (g) { Place2D(cityGatePlate, cityGateAt); cityGatePlate.anchoredPosition += new Vector2(0f, -50f); }
        }

        void Place2D(RectTransform rt, Vector3 local)
        {
            var sp = cam.WorldToScreenPoint(worldRoot.TransformPoint(local));
            Vector2 lp;
            if (sp.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(cityLabelLayer, new Vector2(sp.x, sp.y), null, out lp)) rt.anchoredPosition = lp;
        }

        // =====================================================================
        // Tezca walking in from the road out, and back out to it
        // =====================================================================

        // (the way there, and the walk itself, are in CampaignCityStreets)

        /// <summary>After the board is built: just come in from the world map, he starts on the road out and walks in.</summary>
        void StartCityWalkIn()
        {
            if (!cityWalkInPending || token == null) return;
            cityWalkInPending = false;
            var h = HexFor(tokenAt);
            if (h == null) return;
            var from = cityGateAt + Vector3.up * 0.14f;
            cityWalk = WalkTo(from, h.top); cityWalk.to = h;
            token.localPosition = from;
        }

        void BeforeCityBoard(bool risen)
        {
            if (cityWalk == null || cityWalk.started || !risen || token == null) return;
            cityWalk.started = true;
            token.gameObject.SetActive(true); tokenShown = 1f;
        }

        void AfterCityBoard(float dt)
        {
            if (cityGateMat != null) RenderKit.Emit(cityGateMat, cityDone ? new Color(0.1f, 0.5f, 0.35f) * (0.6f + 0.6f * Mathf.Sin(Time.unscaledTime * 2.4f)) : Color.black);
            if (leaveCityNow) { leaveCityNow = false; LeaveCity(true); }
        }

        /// <summary>A tap on the road out (its gate or plaque): Tezca walks there and the world map opens.</summary>
        bool TapCityGate(Vector2 screen)
        {
            var sp = cam.WorldToScreenPoint(worldRoot.TransformPoint(cityGateAt));
            if (sp.z <= 0f || (new Vector2(sp.x, sp.y - Screen.height * 0.03f) - screen).magnitude > Screen.height * 0.08f) return false;
            if (token == null || !token.gameObject.activeSelf) { LeaveCity(true); return true; }
            AudioManager.I.Sfx("choice");
            cityWalk = WalkTo(token.localPosition, cityGateAt); cityWalk.started = cityWalk.leaves = true;
            return true;
        }

        // =====================================================================
        // the buildings
        // =====================================================================

        Transform CityDistrict(string name, Vector2 m)
        {
            var g = new GameObject(name).transform; g.SetParent(worldRoot, false);
            groups.Add(new Group { t = g, anchor = CityPoint(m), chapter = city.chapter });
            return g;
        }

        /// <summary>A piece standing on the plan at a spot (metres), its size given in metres across and world units up.</summary>
        GameObject CityPiece(string name, Mesh mesh, Material mat, Transform parent, Vector2 m, float radiusM, float y = 0f)
        {
            if (radiusM < 10f && NearStone(m, radiusM + 3.5f)) return null;   // a small piece never stands on a stone
            var go = Piece(name, mesh, mat, parent);
            var p = CityPoint(m);
            go.transform.localPosition = new Vector3(p.x, 0.006f + y, p.z);
            Fold(go.transform, radiusM * CityM);
            return go;
        }

        /// <summary>Is a stone of this map within r metres of a spot?</summary>
        bool NearStone(Vector2 m, float r)
        {
            foreach (var kv in places)
            {
                var p = kv.Value.uv;
                var sm = new Vector2(city.x0 + p.x * (city.x1 - city.x0), city.z0 + p.y * (city.z1 - city.z0));
                if ((sm - m).sqrMagnitude < r * r) return true;
            }
            return false;
        }

        GameObject CityBox(string name, Material mat, Transform parent, float x0, float z0, float x1, float z1, float h, float y = 0f)
        {
            float k = CityM;
            return CityPiece(name, Meshes.Box((x1 - x0) * k, h, (z1 - z0) * k, 1f), mat, parent, new Vector2((x0 + x1) * 0.5f, (z0 + z1) * 0.5f), Mathf.Max(x1 - x0, z1 - z0) * 0.5f, y);
        }

        void CityTree(Transform parent, Vector2 m, float sizeM, Material trunk, Material leaf, int seed)
        {
            float k = CityM * sizeM;
            CityPiece("Trunk", Meshes.Cylinder(0.08f * k, 0.5f * k, 6, 1f), trunk, parent, m, sizeM * 0.5f);
            CityPiece("Crown", Meshes.Blob(0.5f * k, 8, seed), leaf, parent, m, sizeM * 0.5f, 0.45f * k);
        }

        void BuildCityBuildings()
        {
            if (BuildCityModel()) return;   // the 3D city (CampaignCityModel)
            // else Muse's painting stands alone (Kyle, 29 Dec: standing buildings looked like stickers on it); the blocks are only for a city without one
            if (Resources.Load<TextAsset>("MapArt/city_" + city.id) != null) { cityGateMat = null; cityGateAt = CityPoint(city.gate); cityGateAt.y = 0.05f; return; }
            float k = CityM;
            var stone = RenderKit.Lit(null, new Color32(204, 190, 166, 255), 0.25f);
            var plaster = RenderKit.Lit(null, new Color32(238, 230, 212, 255), 0.2f);
            var red = RenderKit.Lit(null, new Color32(168, 60, 44, 255), 0.3f);
            var ochre = RenderKit.Lit(null, new Color32(204, 158, 72, 255), 0.2f);
            var teal = RenderKit.Lit(null, new Color32(84, 138, 128, 255), 0.2f);
            var wood = RenderKit.Lit(null, new Color32(116, 84, 56, 255), 0.2f);
            var leaf = RenderKit.Lit(null, new Color32(96, 132, 70, 255), 0.15f);
            var willow = RenderKit.Lit(null, new Color32(122, 150, 84, 255), 0.15f);
            var gold = RenderKit.Lit(null, new Color32(212, 164, 70, 255), 0.6f, 0.85f);
            var rnd = new System.Random(8);

            // the Great Temple: four stepped tiers, the stair up its west face, the twin shrines on top
            var temple = CityDistrict("Temple", new Vector2(0f, -80f));
            float[] tier = { 46f, 38f, 30f, 22f };
            for (int i = 0; i < tier.Length; i++)
                CityBox("Tier", stone, temple, -tier[i] * 0.5f, -80f - tier[i] * 0.5f, tier[i] * 0.5f, -80f + tier[i] * 0.5f, 0.15f, i * 0.15f);
            CityBox("Stair", plaster, temple, -27f, -84.5f, -11f, -75.5f, 0.42f);
            CityBox("Shrine", plaster, temple, -8f, -90f, 4f, -82f, 0.14f, 0.6f);
            CityBox("Shrine", plaster, temple, -8f, -78f, 4f, -70f, 0.14f, 0.6f);
            CityBox("Roof", red, temple, -9f, -91f, 5f, -81f, 0.05f, 0.74f);
            CityBox("Roof", teal, temple, -9f, -79f, 5f, -69f, 0.05f, 0.74f);

            // the palace: low walls round its courts, the Grand Audience Hall, the House of Birds' cages
            var palace = CityDistrict("Palace", new Vector2(0f, 70f));
            CityBox("Wall", plaster, palace, -46f, 34f, -8f, 36.5f, 0.12f); CityBox("Wall", plaster, palace, 8f, 34f, 46f, 36.5f, 0.12f);
            CityBox("Wall", plaster, palace, -46f, 101.5f, 46f, 104f, 0.12f);
            CityBox("Wall", plaster, palace, -46f, 36.5f, -43.5f, 101.5f, 0.12f); CityBox("Wall", plaster, palace, 43.5f, 36.5f, 46f, 101.5f, 0.12f);
            CityBox("Hall", plaster, palace, -20f, 50f, 20f, 64f, 0.2f);
            CityBox("HallRoof", red, palace, -21f, 49f, 21f, 65f, 0.04f, 0.2f);
            CityBox("Council", plaster, palace, -40f, 74f, -24f, 84f, 0.14f);
            CityBox("Birds", wood, palace, 16f, 72f, 30f, 80f, 0.1f);
            CityBox("Gate", gold, palace, -9f, 33f, -7f, 37f, 0.2f); CityBox("Gate", gold, palace, 7f, 33f, 9f, 37f, 0.2f);
            for (int i = 0; i < 8; i++) CityTree(palace, new Vector2(-32f + i * 9f, 92f + (i % 2) * 5f), 7f, wood, leaf, i);

            // the market: rows of awnings
            var market = CityDistrict("Market", new Vector2(32f, 0f));
            var awn = new[] { red, ochre, teal };
            int aw = 0;
            foreach (var a in CityAwnings()) CityBox("Awning", awn[aw++ % 3], market, a.xMin, a.yMin, a.xMax, a.yMax, 0.06f, 0.03f);

            // houses here and there in each quarter (the rest are drawn on the plan)
            var houses = CityDistrict("Houses", Vector2.zero);
            foreach (var b in CityBlocks())
            {
                if (rnd.NextDouble() > 0.07) continue;
                CityBox("House", plaster, houses, b.xMin + 2f, b.yMin + 2f, b.xMax - 2f, b.yMax - 2f, 0.07f + (float)rnd.NextDouble() * 0.04f);
            }

            // Linden's herb garden and Lanu's tree at its end
            var garden = CityDistrict("Garden", new Vector2(-163f, -30f));
            CityTree(garden, new Vector2(-154f, -42f), 9f, wood, leaf, 3);
            CityTree(garden, new Vector2(-174f, -16f), 6f, wood, leaf, 5);

            // the chinampas' willows
            var fields = CityDistrict("Chinampas", new Vector2(176f, 0f));
            for (int i = 0; i < 18; i++)
                CityTree(fields, new Vector2(152f + (i % 3) * 23f, -88f + (i / 3) * 28f), 5f, wood, willow, i + 20);

            // the west shore: trees by the road out, Bram's yard's posts, the gate on the road out
            var shore = CityDistrict("Shore", new Vector2(-240f, 0f));
            for (int i = 0; i < 16; i++)
            {
                var m = new Vector2(-262f + (float)rnd.NextDouble() * 42f, -170f + (float)rnd.NextDouble() * 350f);
                if (Mathf.Abs(m.y + 10f) < 50f || Mathf.Abs(m.y - 34f) < 14f) continue;   // the yard and the road
                CityTree(shore, m, 8f, wood, leaf, i + 40);
            }
            for (int i = 0; i < 4; i++) CityBox("Post", wood, shore, -260f + i * 7f, 10f, -258.5f + i * 7f, 11.5f, 0.1f);
            cityGateAt = CityPoint(city.gate); cityGateAt.y = 0.05f;
            cityGateMat = RenderKit.Lit(null, new Color32(150, 120, 80, 255), 0.3f);
            CityBox("GatePost", cityGateMat, shore, city.gate.x - 1f, city.gate.y - 6f, city.gate.x + 1f, city.gate.y - 4f, 0.32f);
            CityBox("GatePost", cityGateMat, shore, city.gate.x - 1f, city.gate.y + 4f, city.gate.x + 1f, city.gate.y + 6f, 0.32f);
            CityBox("Lintel", red, shore, city.gate.x - 1.5f, city.gate.y - 7f, city.gate.x + 1.5f, city.gate.y + 7f, 0.05f, 0.32f);
        }

        // =====================================================================
        // the plan, painted
        // =====================================================================

        // the Lodge's layout (metres): the walled island, its canals, the temple plaza, the palace, the market
        const float CWallX = 140f, CWallS = -146f, CWallN = 154f;

        static readonly Rect[] CityCanals =
        {
            Rect.MinMaxRect(-64f, -140f, -58f, 148f), Rect.MinMaxRect(58f, -140f, 64f, 148f),
            Rect.MinMaxRect(-134f, -124f, 134f, -118f), Rect.MinMaxRect(-134f, 118f, 134f, 124f),
            Rect.MinMaxRect(44f, -1f, 58f, 4f),
        };

        static readonly Rect[] CityOpen =
        {
            Rect.MinMaxRect(-8f, -146f, 8f, 154f),          // the avenue south to north
            Rect.MinMaxRect(-140f, -20f, -14f, -12f),       // the west causeway's street in
            Rect.MinMaxRect(46f, -14f, 140f, -6f),          // the east causeway's street
            Rect.MinMaxRect(-38f, -118f, 38f, -44f),        // the temple plaza
            Rect.MinMaxRect(-14f, -56f, 14f, -30f),         // the causeway's end
            Rect.MinMaxRect(-48f, 32f, 48f, 106f),          // the palace
            Rect.MinMaxRect(-22f, -32f, 22f, 32f),          // the palace's front court
            Rect.MinMaxRect(19f, -32f, 46f, 26f),           // the market
            Rect.MinMaxRect(-68f, -76f, -46f, -58f),        // the schoolyard
        };

        static List<Rect> cityBlocks;

        /// <summary>The house blocks inside the walls: a 14 m grid with the open places, canals and the walls' lane left clear.</summary>
        static List<Rect> CityBlocks()
        {
            if (cityBlocks != null) return cityBlocks;
            cityBlocks = new List<Rect>();
            var rnd = new System.Random(3);
            for (float x = -134f; x + 12f <= 134f; x += 14f)
                for (float z = -140f; z + 12f <= 148f; z += 14f)
                {
                    var r = Rect.MinMaxRect(x, z, x + 12f, z + 12f);
                    bool clear = true;
                    foreach (var o in CityOpen) if (o.Overlaps(r)) { clear = false; break; }
                    if (clear) foreach (var c in CityCanals) if (Rect.MinMaxRect(c.xMin - 1.5f, c.yMin - 1.5f, c.xMax + 1.5f, c.yMax + 1.5f).Overlaps(r)) { clear = false; break; }
                    if (!clear || rnd.NextDouble() < 0.1) continue;
                    // a mission's stone stands in a small square, not on a house
                    foreach (var kv in TonatitlanSpots) if (In(r, kv.Value.x, kv.Value.y)) { clear = false; break; }
                    if (!clear) continue;
                    cityBlocks.Add(r);
                }
            return cityBlocks;
        }

        static Texture2D CityTexture(int quality)
        {
            if (cityTex != null && cityTexQuality == quality && cityTexId == city.id + cityLook) return cityTex;
            // Muse's painting of the city (29 Dec; Tools/art/map_city.py) on the same edges as the plan; without it the plan inks itself as before
            var painted = HasModel(quality) ? Resources.Load<TextAsset>("MapArt/city_ground") : null;   // the same painting with the 3D buildings' shadows on it
            if (cityLook > 0) painted = Resources.Load<TextAsset>("MapArt/city_ground_" + cityLook);   // Chapter XI: the lake run low, the streets burned
            if (painted == null) painted = Resources.Load<TextAsset>("MapArt/city_" + city.id);
            if (painted != null)
            {
                var t = new Texture2D(2, 2, TextureFormat.RGB24, true);
                bool ok = t.LoadImage(painted.bytes);
                Resources.UnloadAsset(painted);
                if (ok)
                {
                    if (cityTex != null) Object.Destroy(cityTex);
                    cityTex = t; cityTex.wrapMode = TextureWrapMode.Clamp; cityTex.anisoLevel = quality >= 1 ? 4 : 1;
                    cityTexQuality = quality; cityTexId = city.id + cityLook;
                    return cityTex;
                }
                Object.Destroy(t);
            }
            int W = quality >= 2 ? 2048 : quality == 1 ? 1664 : 1280;   // painted once a session (about a second on a phone at the top setting)
            int H = Mathf.RoundToInt(W * city.h / city.w);
            var px = PaintCity(city, W, H);
            if (cityTex != null) Object.Destroy(cityTex);
            cityTex = new Texture2D(W, H, TextureFormat.RGB24, true);
            cityTex.SetPixels32(px);
            cityTex.Apply(true, true);
            cityTex.wrapMode = TextureWrapMode.Clamp;
            cityTex.anisoLevel = quality >= 1 ? 4 : 1;
            cityTexQuality = quality; cityTexId = city.id + cityLook;
            return cityTex;
        }

        /// <summary>Where there is ground on TonatitlanPlan's plan (metres): the west shore, the island, the herb garden's
        /// islet, the causeways and the chinampa fields.</summary>
        static bool CityGround(float x, float z, float shoreX)
        {
            if (x < shoreX) return true;
            // the island, its corners rounded
            float ax = Mathf.Abs(x) - (CWallX + 6f - 14f), az = z < 4f ? (CWallS - 6f + 14f) - z : z - (CWallN + 6f - 14f);
            if (ax <= 0f && az <= 0f) return true;
            if (ax <= 14f && az <= 14f && (Mathf.Max(ax, 0f) * Mathf.Max(ax, 0f) + Mathf.Max(az, 0f) * Mathf.Max(az, 0f)) <= 196f) return true;
            if (x >= -179f && x <= -147f && z >= -47f && z <= -11f) return true;              // the herb garden's islet
            if (x >= -216f && x <= -144f && z >= -19.5f && z <= -12.5f) return true;           // the west causeway
            if (x >= 144f && x <= 154f && z >= -13f && z <= -7f) return true;                  // the east causeway
            if (z >= 158f && x >= -3.5f && x <= 3.5f) return true;                            // the north causeway
            if (z <= -150f && x >= -3.5f && x <= 3.5f) return true;                           // the south causeway
            if (x >= 152f && x <= 198f && z >= -92f && z <= 80f)                              // the chinampas: plots with canals between
            {
                float fx = (x - 152f) % 23f, fz = (z + 92f) % 14f;
                if (fx < 19f && fz < 10f) return true;
            }
            return false;
        }

        /// <summary>Where the west shore runs at z, wavering.</summary>
        static float CityShore(float z) { return -212f + Mathf.Sin(z * 0.045f) * 4f + (Mathf.PerlinNoise(z * 0.03f, 3.7f) - 0.5f) * 8f; }

        static Color32[] PaintCity(CityPlan c, int W, int H)
        {
            var px = new Color32[W * H];
            float mx = (c.x1 - c.x0) / W, mz = (c.z1 - c.z0) / H;   // metres a pixel
            float ps = 1f / mx;                                        // pixels a metre
            // the ground mask, the west shore wavering
            var land = new byte[W * H];
            for (int y = 0; y < H; y++)
            {
                float z = c.z0 + (y + 0.5f) * mz;
                float shore = CityShore(z);
                int row = y * W;
                for (int x = 0; x < W; x++) land[row + x] = CityGround(c.x0 + (x + 0.5f) * mx, z, shore) ? (byte)1 : (byte)0;
            }
            // distance to the shore on either side (3-4 chamfer, a third of a pixel each)
            var dIn = Chamfer(land, W, H, 1);    // on the ground: to the water
            var dOut = Chamfer(land, W, H, 0);   // on the water: to the ground

            // paper: a slow mottle and a fine grain; the lake a cool wash with hatching and ripple lines off the shore
            const int G = 64;
            var mottle = new float[(G + 1) * (G + 1)];
            for (int j = 0; j <= G; j++) for (int i = 0; i <= G; i++) mottle[j * (G + 1) + i] = Mathf.PerlinNoise(i * 0.31f + 11f, j * 0.31f + 5f) * 0.7f + Mathf.PerlinNoise(i * 0.9f + 2f, j * 0.9f + 9f) * 0.3f;
            float lw = Mathf.Max(1f, ps * 0.45f);          // ink line width in pixels
            float hatchGap = Mathf.Max(5f, ps * 2.2f);
            for (int y = 0; y < H; y++)
            {
                float gy = y / (float)H * G; int j0 = Mathf.Min(G - 1, (int)gy); float fy = gy - j0;
                int row = y * W;
                for (int x = 0; x < W; x++)
                {
                    float gx = x / (float)W * G; int i0 = Mathf.Min(G - 1, (int)gx); float fx = gx - i0;
                    float m0 = Mathf.Lerp(mottle[j0 * (G + 1) + i0], mottle[j0 * (G + 1) + i0 + 1], fx), m1 = Mathf.Lerp(mottle[(j0 + 1) * (G + 1) + i0], mottle[(j0 + 1) * (G + 1) + i0 + 1], fx);
                    float m = Mathf.Lerp(m0, m1, fy);
                    uint hsh = (uint)(x * 73856093) ^ (uint)(y * 19349663); hsh ^= hsh >> 13; hsh *= 0x5bd1e995; hsh ^= hsh >> 15;
                    float grain = ((hsh & 255) / 255f - 0.5f) * 0.035f;
                    float b = 0.93f + m * 0.1f + grain;
                    float r = 230f * b, g = 213f * b, bl = 176f * b;
                    int i = row + x;
                    if (land[i] == 0)
                    {
                        // the lake
                        r = r * 0.62f + 150f * 0.38f; g = g * 0.62f + 180f * 0.38f; bl = bl * 0.62f + 178f * 0.38f;
                        float d = dOut[i] / 3f;   // pixels to the shore
                        float inkA = 0f;
                        if (Mathf.Abs(d - lw * 3.2f) < lw * 0.5f) inkA = 0.32f;           // the ripple lines off the shore
                        else if (Mathf.Abs(d - lw * 6.4f) < lw * 0.45f) inkA = 0.18f;
                        else if (y % (int)hatchGap == 0 && ((hsh >> 9) & 7) < 6 && Mathf.PerlinNoise(x * 0.02f, y * 0.11f) > 0.42f) inkA = 0.13f;   // broken hatching
                        r = Mathf.Lerp(r, 58f, inkA); g = Mathf.Lerp(g, 52f, inkA); bl = Mathf.Lerp(bl, 50f, inkA);
                    }
                    else
                    {
                        float d = dIn[i] / 3f;
                        if (d <= lw * 1.4f) { r = Mathf.Lerp(r, 58f, 0.85f); g = Mathf.Lerp(g, 36f, 0.85f); bl = Mathf.Lerp(bl, 22f, 0.85f); }   // the shore inked
                        else if (d <= lw * 4f) { r *= 0.95f; g *= 0.95f; bl *= 0.93f; }                                                          // a shadow inside it
                    }
                    px[i] = new Color32((byte)Mathf.Clamp(r, 0f, 255f), (byte)Mathf.Clamp(g, 0f, 255f), (byte)Mathf.Clamp(bl, 0f, 255f), 255);
                }
            }

            var P = new CityPainter { px = px, W = W, H = H, c = c, mx = mx, mz = mz };
            var ink = new Color32(58, 36, 22, 255);
            var road = new Color32(220, 202, 164, 255);
            var water = new Color32(178, 194, 182, 255);
            var block = new Color32(204, 180, 140, 255);
            var court = new Color32(222, 206, 174, 255);
            var green = new Color32(150, 170, 104, 255);
            var dkGreen = new Color32(112, 138, 80, 255);
            float lineM = Mathf.Max(0.5f, 0.45f * mx * ps);   // a fine ink line, in metres (at least half a metre)

            // the west shore: grass, a few tufts; Bram's yard; the road out to the gate
            for (int i = 0; i < 260; i++)
            {
                var rr = new System.Random(i * 7 + 1);
                float x = c.x0 + 4f + (float)rr.NextDouble() * 50f, z = c.z0 + (float)rr.NextDouble() * (c.z1 - c.z0);
                P.Line(x, z, x - 1.2f, z + 2.2f, lineM * 0.9f, dkGreen, 0.55f); P.Line(x + 1.2f, z, x + 1.5f, z + 2.4f, lineM * 0.9f, dkGreen, 0.55f);
            }
            P.Fill(-264f, -34f, -236f, 14f, new Color32(214, 196, 152, 255), 0.9f); P.Stroke(-264f, -34f, -236f, 14f, lineM, ink, 0.8f);
            for (int i = 0; i < 4; i++) P.Disc(-259.25f + i * 7f, 10.75f, 1.4f, ink, 0.5f);
            // the road out: north along the shore past the yard, then west through the gate
            P.Line(-216f, -16f, -228f, -10f, 6f, road, 1f); P.Line(-228f, -10f, -228f, 26f, 6f, road, 1f); P.Line(-228f, 26f, city.gate.x, city.gate.y, 6f, road, 1f);
            P.Line(city.gate.x, city.gate.y, c.x0, city.gate.y + 12f, 6f, road, 1f);
            P.Dashes(-225f, -8f, -225f, 27f, lineM, ink, 0.55f); P.Dashes(-231f, -11f, -231f, 23f, lineM, ink, 0.55f);
            P.Dashes(-226f, 29f, city.gate.x, city.gate.y + 3f, lineM, ink, 0.55f); P.Dashes(-230f, 23f, city.gate.x, city.gate.y - 3f, lineM, ink, 0.55f);

            // the causeways: paving with ink edges
            P.Fill(-216f, -19.5f, -140f, -12.5f, road, 1f); P.Line(-216f, -19.5f, -140f, -19.5f, lineM, ink, 0.8f); P.Line(-216f, -12.5f, -140f, -12.5f, lineM, ink, 0.8f);
            for (float x = -212f; x < -144f; x += 8f) P.Line(x, -19.5f, x, -12.5f, lineM * 0.6f, ink, 0.18f);
            P.Fill(140f, -13f, 154f, -7f, road, 1f); P.Line(140f, -13f, 154f, -13f, lineM, ink, 0.8f); P.Line(140f, -7f, 154f, -7f, lineM, ink, 0.8f);
            P.Fill(-3.5f, 154f, 3.5f, c.z1, road, 1f); P.Line(-3.5f, 154f, -3.5f, c.z1, lineM, ink, 0.8f); P.Line(3.5f, 154f, 3.5f, c.z1, lineM, ink, 0.8f);

            P.Fill(-3.5f, c.z0, 3.5f, CWallS, road, 1f); P.Line(-3.5f, c.z0, -3.5f, CWallS, lineM, ink, 0.8f); P.Line(3.5f, c.z0, 3.5f, CWallS, lineM, ink, 0.8f);

            // inside the walls: lighter ground, the canals, the house blocks
            P.Fill(-CWallX, CWallS, CWallX, CWallN, new Color32(236, 222, 188, 255), 0.55f);
            foreach (var cn in CityCanals) { P.Fill(cn.xMin, cn.yMin, cn.xMax, cn.yMax, water, 1f); P.Stroke(cn.xMin, cn.yMin, cn.xMax, cn.yMax, lineM, ink, 0.7f); }
            foreach (var br in CityBridges)
            {
                // a plank bridge, its boards across the way it runs
                bool ew = br.xMax - br.xMin > 9.9f && br.yMax - br.yMin < 9.9f;
                P.Fill(br.xMin, br.yMin, br.xMax, br.yMax, new Color32(196, 160, 110, 255), 1f);
                if (ew) for (float x = br.xMin + 1.4f; x < br.xMax; x += 1.4f) P.Line(x, br.yMin, x, br.yMax, lineM * 0.6f, ink, 0.35f);
                else for (float z = br.yMin + 1.4f; z < br.yMax; z += 1.4f) P.Line(br.xMin, z, br.xMax, z, lineM * 0.6f, ink, 0.35f);
                if (ew) { P.Line(br.xMin, br.yMin, br.xMax, br.yMin, lineM, ink, 0.85f); P.Line(br.xMin, br.yMax, br.xMax, br.yMax, lineM, ink, 0.85f); }
                else { P.Line(br.xMin, br.yMin, br.xMin, br.yMax, lineM, ink, 0.85f); P.Line(br.xMax, br.yMin, br.xMax, br.yMax, lineM, ink, 0.85f); }
            }
            var brnd = new System.Random(5);
            foreach (var b in CityBlocks())
            {
                P.Fill(b.xMin + 1.5f, b.yMin + 1.5f, b.xMax - 1.5f, b.yMax - 1.5f, block, 0.85f);
                P.Stroke(b.xMin + 1.5f, b.yMin + 1.5f, b.xMax - 1.5f, b.yMax - 1.5f, lineM * 0.8f, ink, 0.6f);
                if (brnd.NextDouble() < 0.35) P.Fill(b.xMin + 4.5f, b.yMin + 4.5f, b.xMax - 4.5f, b.yMax - 4.5f, court, 0.9f);   // a courtyard
                else P.Line(b.xMin + 2f, (b.yMin + b.yMax) * 0.5f, b.xMax - 2f, (b.yMin + b.yMax) * 0.5f, lineM * 0.6f, ink, 0.25f);
            }

            // the temple plaza, paved, the temple's footprint shaded
            P.Fill(-38f, -118f, 38f, -44f, court, 1f);
            for (float x = -36f; x < 38f; x += 6f) P.Line(x, -118f, x, -44f, lineM * 0.5f, ink, 0.07f);
            for (float z = -116f; z < -44f; z += 6f) P.Line(-38f, z, 38f, z, lineM * 0.5f, ink, 0.07f);
            P.Stroke(-38f, -118f, 38f, -44f, lineM * 1.4f, ink, 0.8f);
            P.Fill(-27f, -105f, 27f, -55f, new Color32(186, 166, 132, 255), 0.6f);
            P.Fill(-14f, -56f, 14f, -30f, court, 1f);
            // the palace's front court and the palace
            P.Fill(-22f, -32f, 22f, 32f, court, 1f); P.Stroke(-22f, -32f, 22f, 32f, lineM, ink, 0.6f);
            P.Fill(-48f, 32f, 48f, 106f, new Color32(214, 196, 160, 255), 1f);
            P.Stroke(-48f, 32f, 48f, 106f, lineM * 1.6f, ink, 0.85f); P.Stroke(-44f, 36f, 44f, 102f, lineM, ink, 0.5f);
            P.Fill(-40f, 78f, 40f, 100f, green, 0.85f);   // the royal gardens
            for (int i = 0; i < 40; i++) { var rr = new System.Random(100 + i); P.Disc(-38f + (float)rr.NextDouble() * 76f, 80f + (float)rr.NextDouble() * 18f, 1.2f, dkGreen, 0.6f); }
            // the market: its paving and rows of stalls
            P.Fill(19f, -32f, 46f, 26f, court, 1f); P.Stroke(19f, -32f, 46f, 26f, lineM, ink, 0.6f);
            var stall = new[] { new Color32(182, 82, 60, 255), new Color32(204, 158, 72, 255), new Color32(90, 140, 130, 255) };
            for (int r = 0; r < 7; r++) for (int s = 0; s < 3; s++) { float x = 23f + s * 8f, z = -29f + r * 7.8f; P.Fill(x, z, x + 4f, z + 4f, stall[(r + s) % 3], 0.75f); P.Stroke(x, z, x + 4f, z + 4f, lineM * 0.6f, ink, 0.5f); }
            // the schoolyard
            P.Fill(-68f, -76f, -46f, -58f, new Color32(226, 212, 176, 255), 1f); P.Stroke(-68f, -76f, -46f, -58f, lineM, ink, 0.55f);

            // the city walls: a heavy line with towers, open at the four gates
            float wl = Mathf.Max(2.2f, lineM * 2.2f);
            P.Line(-CWallX, CWallS, -8f, CWallS, wl, ink, 0.9f); P.Line(8f, CWallS, CWallX, CWallS, wl, ink, 0.9f);
            P.Line(-CWallX, CWallN, -8f, CWallN, wl, ink, 0.9f); P.Line(8f, CWallN, CWallX, CWallN, wl, ink, 0.9f);
            P.Line(-CWallX, CWallS, -CWallX, -22f, wl, ink, 0.9f); P.Line(-CWallX, -10f, -CWallX, CWallN, wl, ink, 0.9f);
            P.Line(CWallX, CWallS, CWallX, -16f, wl, ink, 0.9f); P.Line(CWallX, -4f, CWallX, CWallN, wl, ink, 0.9f);
            for (float t = 0f; t <= 1.001f; t += 1f / 7f)
            {
                float x = Mathf.Lerp(-CWallX, CWallX, t), z = Mathf.Lerp(CWallS, CWallN, t);
                P.Fill(x - 3f, CWallS - 3f, x + 3f, CWallS + 3f, ink, 0.85f); P.Fill(x - 3f, CWallN - 3f, x + 3f, CWallN + 3f, ink, 0.85f);
                P.Fill(-CWallX - 3f, z - 3f, -CWallX + 3f, z + 3f, ink, 0.85f); P.Fill(CWallX - 3f, z - 3f, CWallX + 3f, z + 3f, ink, 0.85f);
            }

            // Linden's herb garden: rows of herbs, the plot's fence
            P.Fill(-173f, -41f, -153f, -20f, new Color32(206, 196, 150, 255), 1f);
            for (float z = -39f; z < -21f; z += 2.6f) P.Dashes(-171f, z, -155f, z, lineM * 1.4f, dkGreen, 0.8f);
            P.Stroke(-173f, -41f, -153f, -20f, lineM, ink, 0.7f);

            // the chinampas: each plot's crop rows
            for (float x = 152f; x < 198f; x += 23f)
                for (float z = -92f; z < 80f; z += 14f)
                {
                    float x1 = Mathf.Min(x + 19f, 198f), z1 = Mathf.Min(z + 10f, 80f);
                    P.Fill(x + 0.8f, z + 0.8f, x1 - 0.8f, z1 - 0.8f, ((int)(x + z) / 7) % 2 == 0 ? green : new Color32(176, 178, 112, 255), 0.85f);
                    for (float zz = z + 2.5f; zz < z1 - 1.5f; zz += 2.4f) P.Line(x + 2f, zz, x1 - 2f, zz, lineM * 0.6f, dkGreen, 0.55f);
                }

            // a compass rose in the lake's south-east corner, and the edges browned with age
            P.Compass(178f, -160f, 13f, lineM, ink);
            for (int y = 0; y < H; y++)
            {
                float ey = Mathf.Min(y, H - 1 - y) / (float)H;
                for (int x = 0; x < W; x++)
                {
                    float e = Mathf.Min(ey, Mathf.Min(x, W - 1 - x) / (float)H);
                    if (e >= 0.05f) continue;
                    float k = (1f - e / 0.05f) * 0.14f;
                    var p = px[y * W + x];
                    px[y * W + x] = new Color32((byte)(p.r * (1f - k) + 120f * k), (byte)(p.g * (1f - k) + 86f * k), (byte)(p.b * (1f - k) + 52f * k), 255);
                }
            }
            return px;
        }

        /// <summary>A 3-4 chamfer distance from every pixel of one kind to the nearest pixel of the other (capped at 255).</summary>
        static byte[] Chamfer(byte[] mask, int W, int H, byte inside)
        {
            var d = new byte[W * H];
            for (int i = 0; i < d.Length; i++) d[i] = mask[i] == inside ? (byte)255 : (byte)0;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x; int v = d[i]; if (v == 0) continue;
                    if (x > 0) v = Math.Min(v, d[i - 1] + 3);
                    if (y > 0) { v = Math.Min(v, d[i - W] + 3); if (x > 0) v = Math.Min(v, d[i - W - 1] + 4); if (x < W - 1) v = Math.Min(v, d[i - W + 1] + 4); }
                    d[i] = (byte)Math.Min(255, v);
                }
            for (int y = H - 1; y >= 0; y--)
                for (int x = W - 1; x >= 0; x--)
                {
                    int i = y * W + x; int v = d[i]; if (v == 0) continue;
                    if (x < W - 1) v = Math.Min(v, d[i + 1] + 3);
                    if (y < H - 1) { v = Math.Min(v, d[i + W] + 3); if (x < W - 1) v = Math.Min(v, d[i + W + 1] + 4); if (x > 0) v = Math.Min(v, d[i + W - 1] + 4); }
                    d[i] = (byte)Math.Min(255, v);
                }
            return d;
        }

        /// <summary>Simple brushes in the plan's metres.</summary>
        class CityPainter
        {
            public Color32[] px; public int W, H; public CityPlan c; public float mx, mz;

            int PX(float x) { return Mathf.RoundToInt((x - c.x0) / mx); }
            int PY(float z) { return Mathf.RoundToInt((z - c.z0) / mz); }

            void Blend(int i, Color32 col, float a)
            {
                var p = px[i];
                px[i] = new Color32((byte)(p.r + (col.r - p.r) * a), (byte)(p.g + (col.g - p.g) * a), (byte)(p.b + (col.b - p.b) * a), 255);
            }

            public void Fill(float x0, float z0, float x1, float z1, Color32 col, float a)
            {
                int a0 = Mathf.Max(0, PX(x0)), a1 = Mathf.Min(W, PX(x1)), b0 = Mathf.Max(0, PY(z0)), b1 = Mathf.Min(H, PY(z1));
                for (int y = b0; y < b1; y++) for (int x = a0; x < a1; x++) Blend(y * W + x, col, a);
            }

            public void Stroke(float x0, float z0, float x1, float z1, float w, Color32 col, float a)
            {
                Line(x0, z0, x1, z0, w, col, a); Line(x0, z1, x1, z1, w, col, a);
                Line(x0, z0, x0, z1, w, col, a); Line(x1, z0, x1, z1, w, col, a);
            }

            /// <summary>A line w metres wide, its edges softened over a pixel.</summary>
            public void Line(float ax, float az, float bx, float bz, float w, Color32 col, float a)
            {
                float pax = (ax - c.x0) / mx, pay = (az - c.z0) / mz, pbx = (bx - c.x0) / mx, pby = (bz - c.z0) / mz;
                float hw = Mathf.Max(0.5f, w / mx * 0.5f);
                int x0 = Mathf.Max(0, (int)(Mathf.Min(pax, pbx) - hw - 1)), x1 = Mathf.Min(W - 1, (int)(Mathf.Max(pax, pbx) + hw + 1));
                int y0 = Mathf.Max(0, (int)(Mathf.Min(pay, pby) - hw - 1)), y1 = Mathf.Min(H - 1, (int)(Mathf.Max(pay, pby) + hw + 1));
                float dx = pbx - pax, dy = pby - pay, len2 = Mathf.Max(1e-6f, dx * dx + dy * dy);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float t = Mathf.Clamp01(((x + 0.5f - pax) * dx + (y + 0.5f - pay) * dy) / len2);
                        float ex = x + 0.5f - (pax + dx * t), ey = y + 0.5f - (pay + dy * t);
                        float d = Mathf.Sqrt(ex * ex + ey * ey);
                        float k = Mathf.Clamp01(hw + 0.5f - d);
                        if (k > 0f) Blend(y * W + x, col, a * k);
                    }
            }

            public void Dashes(float ax, float az, float bx, float bz, float w, Color32 col, float a)
            {
                float len = Mathf.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
                int n = Mathf.Max(1, Mathf.RoundToInt(len / 3f));
                for (int i = 0; i < n; i += 2)
                {
                    float t0 = i / (float)n, t1 = Mathf.Min(1f, (i + 1) / (float)n);
                    Line(Mathf.Lerp(ax, bx, t0), Mathf.Lerp(az, bz, t0), Mathf.Lerp(ax, bx, t1), Mathf.Lerp(az, bz, t1), w, col, a);
                }
            }

            public void Disc(float x, float z, float r, Color32 col, float a)
            {
                float cx = (x - c.x0) / mx, cy = (z - c.z0) / mz, rp = r / mx;
                for (int y = Mathf.Max(0, (int)(cy - rp - 1)); y <= Mathf.Min(H - 1, (int)(cy + rp + 1)); y++)
                    for (int xx = Mathf.Max(0, (int)(cx - rp - 1)); xx <= Mathf.Min(W - 1, (int)(cx + rp + 1)); xx++)
                    {
                        float d = Mathf.Sqrt((xx + 0.5f - cx) * (xx + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                        float k = Mathf.Clamp01(rp + 0.5f - d);
                        if (k > 0f) Blend(y * W + xx, col, a * k);
                    }
            }

            public void Compass(float x, float z, float r, float w, Color32 ink)
            {
                for (int i = 0; i < 8; i++)
                {
                    float an = i * Mathf.PI / 4f, len = i % 2 == 0 ? r : r * 0.55f;
                    float ex = x + Mathf.Sin(an) * len, ez = z + Mathf.Cos(an) * len;
                    float lx = x + Mathf.Sin(an + 0.5f) * r * 0.18f, lz = z + Mathf.Cos(an + 0.5f) * r * 0.18f;
                    float rx = x + Mathf.Sin(an - 0.5f) * r * 0.18f, rz = z + Mathf.Cos(an - 0.5f) * r * 0.18f;
                    Line(lx, lz, ex, ez, w, ink, 0.8f); Line(rx, rz, ex, ez, w, ink, 0.8f);
                }
                for (int i = 0; i < 48; i++)
                {
                    float a0 = i * Mathf.PI * 2f / 48f, a1 = (i + 1) * Mathf.PI * 2f / 48f;
                    Line(x + Mathf.Sin(a0) * r * 0.7f, z + Mathf.Cos(a0) * r * 0.7f, x + Mathf.Sin(a1) * r * 0.7f, z + Mathf.Cos(a1) * r * 0.7f, w * 0.7f, ink, 0.55f);
                }
                Disc(x, z + r * 1.25f, r * 0.12f, ink, 0.8f);   // north
            }
        }
    }
}
