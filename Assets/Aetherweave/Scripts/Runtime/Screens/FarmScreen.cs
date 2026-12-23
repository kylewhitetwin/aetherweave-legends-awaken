using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>
    /// Chinampa Fields (the farm view): your plots seen from a high, fixed camera, with the heroes who tend them shown
    /// as their 2D cut-outs working their plots. Plant, pick tenders (each pick shows the result on the plot right
    /// away), Harvest all, Auto-assign. Opened from the farm in the 3D Lodge or from Home. In the 3D Lodge the fields
    /// show the crops but no workers: every hero keeps his own daily routine there. Rules and numbers: Farm.cs.
    ///
    /// Plots sit in two rows of five, in a snake (0-4 along the front, left to right, then 5-9 along the back, right
    /// to left), so plots next to each other in number are next to each other on the water.
    /// </summary>
    public class FarmScreen : GameScreen
    {
        readonly bool fromLodge;
        public FarmScreen(bool fromLodge) { this.fromLodge = fromLodge; }

        public override bool ShowTopBar { get { return false; } }
        public override MusicTrack Music { get { return MusicTrack.Home; } }

        GameObject world;
        Camera cam;
        Vector3 camPos; Quaternion camRot; float camFov, camNear, camFar; CameraClearFlags camClear; Color camBg; bool camOrtho;
        RenderKit.SceneState renderState;
        Light sceneLight; float sceneLightIntensity;
        Color ambient;

        class PlotView
        {
            public int i;
            public Transform root, crops, worker;
            public int stage = -1; public string crop = "", tender = "";
            public float seed;
            public Text label;
            public RectTransform tap;
        }
        readonly PlotView[] views = new PlotView[Farm.PlotSlots];
        Text subtitle, goldText;
        Button harvestBtn;
        float refresh;

        const float SpanX = 3.3f, RowZ = 4.4f;

        public static Vector3 PlotPos(int i)
        {
            int row = i / 5, col = i % 5;
            if (row == 1) col = 4 - col;
            return new Vector3((col - 2) * SpanX, 0f, row * RowZ);
        }

        // =====================================================================
        // building
        // =====================================================================

        public override void Build()
        {
            GameRoot.I.SetBackdrop(false);
            world = new GameObject("ChinampaFields");
            cam = Camera.main;
            if (cam == null) { var cg = new GameObject("Farm Camera"); cg.transform.SetParent(world.transform, false); cam = cg.AddComponent<Camera>(); }
            camPos = cam.transform.position; camRot = cam.transform.rotation; camFov = cam.fieldOfView; camNear = cam.nearClipPlane; camFar = cam.farClipPlane;
            camClear = cam.clearFlags; camBg = cam.backgroundColor; camOrtho = cam.orthographic;
            renderState = RenderKit.SceneState.Capture(cam);
            sceneLight = Object.FindFirstObjectByType<Light>();
            if (sceneLight != null) { sceneLightIntensity = sceneLight.intensity; sceneLight.intensity = 0f; }
            ambient = RenderSettings.ambientLight;

            int hour = DateTime.Now.Hour;
            bool night = hour >= 20 || hour < 6, dusk = hour >= 17 && hour < 20 || hour >= 5 && hour < 7;
            cam.orthographic = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = night ? new Color(0.06f, 0.08f, 0.16f) : dusk ? new Color(0.95f, 0.62f, 0.42f) : new Color(0.55f, 0.78f, 0.95f);
            cam.fieldOfView = 42f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
            cam.transform.position = new Vector3(0f, 11.5f, -11.2f);
            cam.transform.LookAt(new Vector3(0f, 0f, 2.6f));

            var sunGo = new GameObject("Sun"); sunGo.transform.SetParent(world.transform, false);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = night ? new Color(0.55f, 0.62f, 0.9f) : dusk ? new Color(1f, 0.78f, 0.55f) : new Color(1f, 0.96f, 0.86f);
            sun.intensity = night ? 0.45f : 1.1f;
            sunGo.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
            RenderKit.SunShadows(sun, 1, Settings.BatterySaver, 0.6f);
            RenderSettings.ambientLight = night ? new Color(0.22f, 0.25f, 0.36f) : new Color(0.52f, 0.5f, 0.46f);
            if (RenderKit.Urp) RenderKit.SetAmbient(RenderSettings.ambientLight * 1.1f, RenderSettings.ambientLight, RenderSettings.ambientLight * 0.6f);

            BuildScene(night);
            BuildHud();
            if (!Game.Save.farmSeen) { Game.Save.farmSeen = true; Farm.GiveSeedBag(10); Game.Commit(); Intro(); }   // the starter seeds come with the farm (owner, 22 Dec)
            var jasper = Farm.DailySeed();
            if (jasper != null) GameRoot.I.Toast(jasper);
        }

        Material Mat(Color c, float smooth = 0.1f) { return RenderKit.Lit(null, c, smooth); }

        GameObject Piece(string name, Mesh mesh, Material m, Transform parent, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        void BuildScene(bool night)
        {
            var root = world.transform;
            // the lake and its far shore
            var water = Piece("Water", Meshes.FlatQuad(140f, 140f), Mat(night ? new Color(0.08f, 0.14f, 0.22f) : new Color(0.22f, 0.45f, 0.5f), 0.85f), root, new Vector3(0f, -0.12f, 10f));
            water.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var shore = Mat(new Color(0.36f, 0.55f, 0.28f));
            Piece("FarShore", Meshes.Box(140f, 0.6f, 30f, 1f), shore, root, new Vector3(0f, -0.4f, 30f));
            var trunk = Mat(new Color(0.36f, 0.25f, 0.16f)); var leaf = Mat(new Color(0.18f, 0.42f, 0.2f));
            for (int k = 0; k < 22; k++)
            {
                float x = -36f + k * 3.4f + Mathf.Sin(k * 1.7f) * 1.2f, z = 17f + Mathf.Cos(k * 2.3f) * 1.4f;
                Piece("Trunk", Meshes.Cylinder(0.15f, 2.4f, 6, 1f), trunk, root, new Vector3(x, 0f, z));
                var crown = Piece("Crown", Meshes.Rock(1.3f + (k % 3) * 0.3f, 300 + k, 0.2f), leaf, root, new Vector3(x, 2.6f, z));
                crown.transform.localScale = new Vector3(1f, 0.85f, 1f);
            }
            // the farmer's hut and a little shrine at the side
            Piece("Hut", Meshes.Box(3f, 2f, 2.6f, 1f), Mat(new Color(0.85f, 0.75f, 0.6f)), root, new Vector3(11.2f, 0f, 7.6f));
            var roof = Piece("Roof", Meshes.Cone(2.3f, 0f, 1.5f, 8, 3, true), Mat(new Color(0.75f, 0.62f, 0.32f)), root, new Vector3(11.2f, 2f, 7.6f));
            roof.transform.localScale = new Vector3(1.1f, 1f, 1f);
            Piece("Shrine", Meshes.Box(0.7f, 1.1f, 0.7f, 1f), Mat(new Color(0.55f, 0.75f, 0.6f), 0.4f), root, new Vector3(-10.8f, 0f, 3f));

            for (int i = 0; i < Farm.PlotSlots; i++)
            {
                var v = new PlotView { i = i, seed = Random.value * 10f };
                var go = new GameObject("Plot" + i);
                go.transform.SetParent(root, false);
                go.transform.localPosition = PlotPos(i);
                v.root = go.transform;
                bool open = Farm.Unlocked(i);
                bool sunPlot = i == Farm.SunPlot;
                // the floating island: a reed-edged raft of mud with dark soil on top (grass while it's still closed)
                Piece("Raft", Meshes.Box(2.7f, 0.42f, 3.2f, 1f), Mat(new Color(0.42f, 0.32f, 0.2f)), go.transform, new Vector3(0f, -0.2f, 0f));
                var top = open ? (sunPlot ? Mat(new Color(0.75f, 0.55f, 0.22f), 0.5f) : Mat(new Color(0.24f, 0.17f, 0.11f))) : Mat(new Color(0.38f, 0.58f, 0.3f));
                Piece("Soil", Meshes.Box(2.5f, 0.04f, 3f, 1f), top, go.transform, new Vector3(0f, 0.22f, 0f));
                if (sunPlot && open)
                {
                    var glow = Mat(new Color(1f, 0.8f, 0.3f), 0.6f);
                    RenderKit.Emit(glow, new Color(0.6f, 0.4f, 0.05f));
                    Piece("SunStone", Meshes.Cylinder(0.25f, 0.5f, 10, 1f), glow, go.transform, new Vector3(-1.1f, 0.22f, 1.3f));
                }
                // a marker post at the front corner
                Piece("Post", Meshes.Cylinder(0.06f, 0.8f, 6, 1f), Mat(new Color(0.5f, 0.38f, 0.24f)), go.transform, new Vector3(1.15f, 0.22f, -1.4f));
                var crops = new GameObject("Crops"); crops.transform.SetParent(go.transform, false); v.crops = crops.transform;
                views[i] = v;
            }
            RefreshAll();
        }

        // ---------- crops ----------

        static float CropHeight(string id)
        {
            switch (id)
            {
                case "maize": return 1.5f; case "beans": return 0.9f; case "squash": return 0.35f; case "chili": return 0.7f;
                case "tule": return 1.4f; case "amaranth": return 1.1f; case "marigold": return 0.55f; case "cacao": return 1.3f;
                case "maguey": return 0.8f; case "metz": return 0.6f;
            }
            return 0.8f;
        }

        int StageOf(int i)
        {
            if (!Farm.Unlocked(i) || !Farm.Growing(i)) return -1;
            if (Farm.Ready(i)) return 4;
            float p = Farm.Progress(i);
            return p < 0.25f ? 0 : p < 0.55f ? 1 : p < 0.85f ? 2 : 3;
        }

        void BuildCrops(PlotView v)
        {
            foreach (Transform t in v.crops) Object.Destroy(t.gameObject);
            var p = Farm.Plot(v.i);
            var c = Farm.Crop(p.crop);
            if (c == null || v.stage < 0) return;
            float f = new[] { 0.18f, 0.4f, 0.68f, 0.9f, 1f }[Mathf.Clamp(v.stage, 0, 4)];
            float h = CropHeight(c.id) * f;
            var stem = Mat(c.id == "tule" ? new Color(0.62f, 0.6f, 0.36f) : c.id == "maguey" ? c.color : new Color(0.3f, 0.56f, 0.24f));
            var fruit = Mat(c.color, 0.3f);
            if (c.id == "metz") RenderKit.Emit(fruit, new Color(0.35f, 0.4f, 0.55f) * (v.stage >= 3 ? 1f : 0.3f));
            for (int r = 0; r < 3; r++)
                for (int k = 0; k < 2; k++)
                {
                    var at = new Vector3(-0.6f + k * 1.2f, 0.24f, -1f + r * 1f);
                    if (c.id == "maguey")
                    {
                        for (int s = 0; s < 5; s++)
                        {
                            var leaf = Piece("Leaf", Meshes.Cone(0.08f, 0f, Mathf.Max(0.1f, h), 4, s, true), stem, v.crops, at);
                            leaf.transform.localRotation = Quaternion.Euler(28f, s * 72f, 0f);
                        }
                        continue;
                    }
                    if (c.id == "squash" || c.id == "marigold" || c.id == "chili")
                    {
                        var bush = Piece("Bush", Meshes.Rock(Mathf.Max(0.12f, h * 0.7f), 50 + r * 2 + k, 0.2f), stem, v.crops, at + Vector3.up * h * 0.3f);
                        bush.transform.localScale = new Vector3(1f, 0.6f, 1f);
                    }
                    else Piece("Stem", Meshes.Cylinder(c.id == "tule" ? 0.035f : 0.05f, Mathf.Max(0.08f, h), 5, 1f), stem, v.crops, at);
                    if (v.stage >= 3)
                    {
                        float size = c.id == "squash" ? 0.22f : c.id == "maize" ? 0.09f : c.id == "cacao" ? 0.1f : 0.08f;
                        var fr = Piece("Fruit", Meshes.Rock(size, 70 + r * 2 + k, 0.1f), fruit, v.crops, at + new Vector3(0.05f, c.id == "squash" ? 0.12f : h * 0.75f, 0f));
                        if (c.id == "maize") fr.transform.localScale = new Vector3(0.8f, 2.2f, 0.8f);
                    }
                }
        }

        // ---------- workers ----------

        void BuildWorker(PlotView v)
        {
            if (v.worker != null) Object.Destroy(v.worker.gameObject);
            v.worker = null;
            var id = Farm.Plot(v.i).tender;
            if (!Farm.Unlocked(v.i) || string.IsNullOrEmpty(id)) return;
            var hs = Game.Owned(id);
            var c = Game.DB.Character(id);
            if (hs == null || c == null) return;
            int wear = Game.Wearing(c, hs);
            var spr = c.Body(wear) ?? c.GetPortrait(wear);
            if (spr == null) return;
            var go = new GameObject("Worker_" + id);
            go.transform.SetParent(v.root, false);
            go.transform.localPosition = new Vector3(-0.7f, 0.24f, -0.75f);   // inside his own soil (2.5 wide), in the left crop row: at x -1.05 half of him stood over the next plot (owner screenshot, 22 Dec)
            float hgt = 1.55f * LodgeCityScreen.HeroScale(id);
            float aspect = spr.rect.height > 0 ? spr.rect.width / spr.rect.height : 0.5f;
            if (c.Body(wear) == null) { hgt = 1.2f; aspect = 1f; }
            var card = new GameObject("Card"); card.transform.SetParent(go.transform, false);
            var art = RenderKit.Unlit(spr.texture, Color.white, 2960);
            var mf = card.AddComponent<MeshFilter>(); mf.sharedMesh = Meshes.Card(hgt * aspect, hgt, spr, 0f, 0f);
            card.AddComponent<MeshRenderer>().sharedMaterial = art;
            v.worker = go.transform;
        }

        void RefreshAll()
        {
            for (int i = 0; i < Farm.PlotSlots; i++)
            {
                var v = views[i];
                if (v == null) continue;
                int st = StageOf(i);
                var p = Farm.Plot(i);
                if (st != v.stage || p.crop != v.crop) { v.stage = st; v.crop = p.crop; BuildCrops(v); }
                if (p.tender != v.tender) { v.tender = p.tender; BuildWorker(v); }
            }
        }

        public override void Update()
        {
            if (world == null) return;
            float t = Time.time;
            // the workers: hoeing, bending, straightening; they always face the camera
            foreach (var v in views)
            {
                if (v == null || v.worker == null) continue;
                var d = cam.transform.position - v.worker.position; d.y = 0;
                var card = v.worker.GetChild(0);
                if (d.sqrMagnitude > 0.01f) card.rotation = Quaternion.LookRotation(-d);
                float w = t * 2.2f + v.seed;
                bool ready = v.stage == 4;
                card.localPosition = new Vector3(0f, ready ? Mathf.Abs(Mathf.Sin(w * 1.6f)) * 0.12f : 0f, 0f);   // a happy hop when it's ready
                card.localRotation = card.localRotation * Quaternion.Euler(ready ? 0f : Mathf.Sin(w) * 7f, 0f, 0f);
                card.localScale = new Vector3(1f, 1f - (ready ? 0f : Mathf.Max(0f, Mathf.Sin(w)) * 0.05f), 1f);
            }
            refresh -= Time.deltaTime;
            if (refresh <= 0f) { refresh = 1f; RefreshAll(); RefreshHud(); }
        }

        // =====================================================================
        // HUD
        // =====================================================================

        void BuildHud()
        {
            var hud = UI.Fill(UI.Node("Hud", root));
            var back = UI.Button(hud, fromLodge ? "‹ Back to the Lodge" : "‹ Home", Leave, BtnStyle.Dark, 22);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(fromLodge ? 300 : 170, 58));

            var title = UI.Text(hud, "Chinampa Fields", 46, UI.Gold, TextAnchor.UpperCenter, true, FontStyle.Bold);
            UI.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(900, 60)); UI.Shadow(title, 3);
            title.raycastTarget = false;
            subtitle = UI.Text(hud, "", 24, UI.Ink, TextAnchor.UpperCenter, true, FontStyle.Italic);
            UI.Place(subtitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -76), new Vector2(1000, 34)); UI.Shadow(subtitle, 2);
            subtitle.raycastTarget = false;
            goldText = UI.Text(hud, "", 24, UI.GoldLight, TextAnchor.UpperRight, true, FontStyle.Bold);
            UI.Place(goldText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -26), new Vector2(400, 34)); UI.Shadow(goldText, 2);
            goldText.raycastTarget = false;

            // a tap area and a label over each plot
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < Farm.PlotSlots; i++)
            {
                int idx = i;
                var v = views[i];
                var tap = UI.Image(hud, new Color(1, 1, 1, 0.001f), null, "Tap" + i);
                tap.raycastTarget = true;
                UI.Click(tap, () => OpenPlot(idx));
                v.tap = tap.rectTransform;
                v.label = UI.Text(tap.transform, "", 20, UI.Ink, TextAnchor.LowerCenter, true, FontStyle.Bold);
                UI.Place(v.label.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -6), new Vector2(260, 52));
                UI.Shadow(v.label, 2); v.label.raycastTarget = false;
            }
            PlaceTaps();

            var bar = UI.Node("Bar", hud);
            UI.Place(bar, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(1300, 70));
            UI.HLayout(bar, 18, 0, TextAnchor.MiddleCenter);
            harvestBtn = UI.Button(bar, "Harvest all", HarvestAll, BtnStyle.Gold, 24);
            UI.Size(harvestBtn, 300, 66);
            UI.Size(UI.Button(bar, "Auto-assign", () => { Farm.AutoAssign(); AudioManager.I.Sfx("click"); GameRoot.I.Toast("The best crew is at work."); RefreshAll(); RefreshHud(); }, BtnStyle.Dark, 24), 260, 66);
            UI.Size(UI.Button(bar, "Kitchen", FarmUI.Kitchen, BtnStyle.Dark, 24), 200, 66);   // cooking from the farm too (owner, 22 Dec)
            UI.Size(UI.Button(bar, "Stores", ShowStores, BtnStyle.Dark, 24), 200, 66);
            RefreshHud();
        }

        /// <summary>Lays each plot's tap area over where it shows on screen.</summary>
        void PlaceTaps()
        {
            var canvas = root.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.rootCanvas != null) canvas = canvas.rootCanvas;
            float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            for (int i = 0; i < Farm.PlotSlots; i++)
            {
                var v = views[i];
                if (v == null || v.tap == null) continue;
                var c = PlotPos(i);
                var lo = cam.WorldToScreenPoint(c + new Vector3(-1.35f, 0f, -1.6f));
                var hi = cam.WorldToScreenPoint(c + new Vector3(1.35f, 1.4f, 1.6f));
                var mid = cam.WorldToScreenPoint(c);
                float w = Mathf.Abs(hi.x - lo.x) / scale, h = Mathf.Abs(hi.y - lo.y) / scale;
                v.tap.anchorMin = v.tap.anchorMax = Vector2.zero;
                v.tap.pivot = new Vector2(0.5f, 0.5f);
                v.tap.sizeDelta = new Vector2(Mathf.Max(120f, w), Mathf.Max(110f, h));
                v.tap.anchoredPosition = new Vector2(mid.x / scale, (lo.y + hi.y) * 0.5f / scale);
            }
        }

        void RefreshHud()
        {
            if (subtitle == null) return;
            int ready = Farm.ReadyCount();
            TimeSpan next = TimeSpan.MaxValue;
            for (int i = 0; i < Farm.PlotSlots; i++)
                if (Farm.Unlocked(i) && Farm.Growing(i) && !Farm.Ready(i)) { var l = Farm.Left(i); if (l < next) next = l; }
            subtitle.text = ready > 0 ? ready + (ready == 1 ? " harvest" : " harvests") + " ready" : next != TimeSpan.MaxValue ? "Next harvest in " + Short(next) : "Plant seeds to start growing";
            goldText.text = Game.Save.gold.ToString("N0") + " gold";
            harvestBtn.interactable = ready > 0;
            for (int i = 0; i < Farm.PlotSlots; i++)
            {
                var v = views[i];
                if (v == null || v.label == null) continue;
                var p = Farm.Plot(i);
                var c = Farm.Crop(p.crop);
                var hero = string.IsNullOrEmpty(p.tender) ? null : Game.DB.Character(p.tender);
                string who = hero != null ? hero.ShortName : "";
                string s;
                if (!Farm.Unlocked(i)) s = "<color=#bba98f>" + (i == Farm.SunPlot ? "Sun Plot · " : "") + (i == Farm.LindenPlot ? "Linden's bed" : "Lv " + LevelFor(i)) + "</color>";
                else if (c == null) s = (i == Farm.SunPlot ? "Sun Plot · " : "") + "Empty" + (who != "" ? "\n<size=16>" + who + "</size>" : "");
                else if (Farm.Ready(i)) s = "<color=#ffd66a>" + c.name + " ready!</color>" + (who != "" ? "\n<size=16>" + who + "</size>" : "");
                else s = c.name + " · " + Short(Farm.Left(i)) + (who != "" ? "\n<size=16>" + who + "</size>" : "");
                v.label.text = s;
            }
        }

        static int LevelFor(int i) { int[] lv = { 1, 1, 1, 8, 15, 25, 35, 45, 0, 60 }; return lv[i]; }

        public static string Short(TimeSpan t)
        {
            if (t.TotalMinutes < 1) return "<1m";
            if (t.TotalHours < 1) return Mathf.CeilToInt((float)t.TotalMinutes) + "m";
            return (int)t.TotalHours + "h " + t.Minutes.ToString("00") + "m";
        }

        // =====================================================================
        // actions
        // =====================================================================

        void Leave()
        {
            if (fromLodge) { LodgeCityScreen.ArriveAt = LodgeCityScreen.FarmArrival; GameRoot.I.Navigate(ScreenId.Lodge3D); }
            else GameRoot.I.Navigate(ScreenId.Home);
        }

        public override void OnKey(KeyCode k) { if (k == KeyCode.Escape) Leave(); }

        void HarvestAll()
        {
            var haul = Farm.HarvestAll();
            if (haul.plots == 0) return;
            AudioManager.I.Sfx("coin");
            Haptics.Tick();
            RefreshAll(); RefreshHud();
            var m = GameRoot.I.Modal(900);
            GameRoot.ModalTitle(m, "Harvest");
            GameRoot.ModalText(m, haul.Summary(), 24, UI.Ink);
            GameRoot.ModalText(m, "Cook it in the Kitchen, or sell it at the Tianguis in the Market.", 20, UI.Mute);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Nice", GameRoot.I.CloseModal, BtnStyle.Gold), 200, 60);
        }

        void ShowStores()
        {
            var m = GameRoot.I.Modal(1000);
            GameRoot.ModalTitle(m, "Stores");
            var seeds = new List<string>();
            foreach (var c in Farm.Crops) { int n = Farm.Count(Farm.SeedId(c.id)); if (n > 0) seeds.Add(c.name + " " + n); }
            GameRoot.ModalText(m, "Tap anything below for details.", 20, UI.Mute);
            // tappable chips for every crop and dish you hold (owner, 22 Dec)
            var have = Widgets.Row(m, 64, 10);
            int chips = 0;
            foreach (var c in Farm.Crops)
            {
                int n = Farm.Count(Farm.CropId(c.id)) + Farm.Count(Farm.SeedId(c.id));
                if (n <= 0) continue;
                if (chips > 0 && chips % 5 == 0) have = Widgets.Row(m, 64, 10);
                var cc = c; chips++;
                UI.IconChip(have, Farm.CropArt(c), Color.white, c.name, false, () => FarmUI.ShowCrop(cc), 180);
            }
            foreach (var d in Farm.Dishes)
            {
                if (Farm.Count(Farm.DishId(d.id)) <= 0) continue;
                if (chips > 0 && chips % 5 == 0) have = Widgets.Row(m, 64, 10);
                var dd = d; chips++;
                UI.IconChip(have, Farm.DishArt(d), Color.white, d.name, false, () => FarmUI.ShowDish(dd), 180);
            }
            GameRoot.ModalText(m, seeds.Count > 0 ? "Seeds: " + string.Join(" · ", seeds.ToArray()) : "No seeds. Buy everyday seeds at the Tianguis in the Market; rare ones come from bosses and events.", 22, UI.Ink);
            GameRoot.ModalText(m, FarmUI.Pantry(), 22, UI.Ink);
            var dishes = new List<string>();
            foreach (var d in Farm.Dishes) { int n = Farm.Count(Farm.DishId(d.id)); if (n > 0) dishes.Add(d.name + " " + n); }
            GameRoot.ModalText(m, dishes.Count > 0 ? "Dishes: " + string.Join(" · ", dishes.ToArray()) : "No dishes yet. Cook them in the Kitchen.", 22, UI.Ink);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        void Intro()
        {
            var m = GameRoot.I.Modal(960);
            GameRoot.ModalTitle(m, "Chinampa Fields");
            GameRoot.ModalText(m, "Your own floating gardens. Plant seeds, put a hero on each plot to tend it, and come back when the crops are ready: they grow even while the game is closed.\n\nEach hero has a specialty for his own plot and a helper ability for his neighbours or the whole farm. Cook the harvest into dishes in the Kitchen: dishes give heroes EXP and bond.\n\nThe stallholders sent 10 seeds to start you off.", 22, UI.Ink);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Let's grow", GameRoot.I.CloseModal, BtnStyle.Gold), 240, 60);
        }

        // ---------- one plot ----------

        void OpenPlot(int i)
        {
            if (!Farm.Unlocked(i)) { GameRoot.I.Toast(Farm.UnlockText(i)); return; }
            var p = Farm.Plot(i);
            var c = Farm.Crop(p.crop);
            var m = GameRoot.I.Modal(1100);
            GameRoot.ModalTitle(m, (i == Farm.SunPlot ? "The Sun Plot" : i == Farm.LindenPlot ? "Linden's herb bed" : "Plot " + (i + 1)));
            var hero = string.IsNullOrEmpty(p.tender) ? null : Game.DB.Character(p.tender);
            var tr = hero != null ? Farm.TraitOf(hero.id) : null;
            GameRoot.ModalText(m, hero != null ? "Tended by " + hero.ShortName + (tr != null ? "\n<size=18>Specialty: " + tr.own.text + " · Helper (" + (tr.farmWide ? "whole farm" : "neighbours") + "): " + tr.help.text + "</size>" : "") : "No one tends this plot.", 22, UI.Ink);
            var tend = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(tend, hero != null ? "Change tender" : "Pick a tender", () => { GameRoot.I.CloseModal(); PickTender(i); }, BtnStyle.Gold, 22), 280, 58);
            if (hero != null) UI.Size(UI.Button(tend, "Remove", () => { Farm.Assign(i, null); GameRoot.I.CloseModal(); RefreshAll(); RefreshHud(); OpenPlot(i); }, BtnStyle.Dark, 22), 180, 58);

            if (c != null)
            {
                string state = Farm.Ready(i) ? "Ready to harvest: " + Farm.Yield(i, c) + " " + c.name + "." : c.name + " growing: " + Short(Farm.Left(i)) + " left · " + Farm.Yield(i, c) + " per harvest with today's crew.";
                GameRoot.ModalText(m, state, 24, UI.Ink);
                if (Farm.Ready(i))
                {
                    var hr = GameRoot.ButtonRow(m);
                    UI.Size(UI.Button(hr, "Harvest all", () => { GameRoot.I.CloseModal(); HarvestAll(); }, BtnStyle.Gold, 22), 260, 58);
                }
            }
            else
            {
                GameRoot.ModalText(m, "Plant a seed:", 22, UI.Mute);
                int shown = 0;
                foreach (var cr in Farm.Crops)
                {
                    int have = Farm.Count(Farm.SeedId(cr.id));
                    if (have <= 0) continue;
                    shown++;
                    var cc = cr;
                    float hrs = Farm.Hours(i, cr);
                    string time = cr.night ? Short(TimeSpan.FromHours(hrs)) + " of darkness" : Short(TimeSpan.FromHours(hrs));
                    var b = UI.Button(m, cr.name + "  (" + have + ")   ·   " + Farm.Yield(i, cr) + " per harvest   ·   " + time, () =>
                    {
                        if (!Farm.Plant(i, cc.id)) return;
                        AudioManager.I.Sfx("click");
                        GameRoot.I.CloseModal(); RefreshAll(); RefreshHud();
                    }, BtnStyle.Dark, 22);
                    UI.Size(b, -1, 58);
                    UI.IconLabel(b, Farm.CropArt(cr), 50);
                    UI.Hold(b.GetComponent<Image>(), () => FarmUI.ShowCrop(cc)); // hold: the crop's details
                }
                if (shown == 0) GameRoot.ModalText(m, "You have no seeds. The Tianguis in the Market sells everyday seeds.", 22, UI.Ink);
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        /// <summary>The hero list for plot i, best first, each with what the plot would give with him on it.</summary>
        void PickTender(int i)
        {
            var p = Farm.Plot(i);
            var crop = Farm.Crop(Farm.Growing(i) ? p.crop : "maize");
            var m = GameRoot.I.Modal(1300);
            GameRoot.ModalTitle(m, "Who tends " + (i == Farm.SunPlot ? "the Sun Plot" : "plot " + (i + 1)) + "?");
            GameRoot.ModalText(m, (Farm.Growing(i) ? crop.name + " is growing here" : "Shown for maize") + ": harvest per round and growing time with each hero. Growing time is set when a crop is planted.", 20, UI.Mute);
            var holder = UI.Node("Heroes", m);
            UI.Size(holder, -1, 640);
            var content = UI.Scroll(holder, 8, 4);
            var list = new List<KeyValuePair<CharacterData, float>>();
            foreach (var hs in Game.ActiveHeroes())
            {
                var c = Game.DB.Character(hs.id);
                if (c == null) continue;
                float score = Farm.Yield(i, crop, i, c.id) * (1f + Farm.Speed(i, crop, i, c.id));
                list.Add(new KeyValuePair<CharacterData, float>(c, score));
            }
            list.Sort((a, b) => b.Value.CompareTo(a.Value));
            int baseYield = crop.yield;
            foreach (var kv in list)
            {
                var c = kv.Key;
                var tr = Farm.TraitOf(c.id);
                int at = -1;
                for (int j = 0; j < Farm.PlotSlots; j++) if (Farm.Plot(j).tender == c.id) at = j;
                int y = Farm.Yield(i, crop, i, c.id);
                float h = Farm.Hours(i, crop, i, c.id);
                string label = "<b>" + c.ShortName + "</b>   " + crop.name + " " + baseYield + " → <color=#ffd66a>" + y + "</color>  ·  " + Short(TimeSpan.FromHours(crop.hours)) + " → <color=#ffd66a>" + Short(TimeSpan.FromHours(h)) + "</color>"
                    + (at >= 0 && at != i ? "   <color=#bba98f>(on plot " + (at + 1) + ")</color>" : at == i ? "   <color=#9fe08a>(here)</color>" : "")
                    + (tr != null ? "\n<size=17>" + tr.own.text + "  ·  " + (tr.farmWide ? "Whole farm: " : "Neighbours: ") + tr.help.text + "</size>" : "");
                var cc = c;
                var b = UI.Button(content, label, () =>
                {
                    Farm.Assign(i, cc.id);
                    AudioManager.I.Sfx("click");
                    GameRoot.I.CloseModal(); RefreshAll(); RefreshHud();
                }, at == i ? BtnStyle.Gold : BtnStyle.Dark, 21);
                UI.Size(b, -1, 76);
                var t = b.GetComponentInChildren<Text>(true);
                if (t != null) { t.alignment = TextAnchor.MiddleLeft; t.rectTransform.offsetMin = new Vector2(96, t.rectTransform.offsetMin.y); }
                var face = UI.Image(b.transform, Color.white, c.GetPortrait(Game.Wearing(c, Game.Owned(c.id))), "Face");
                UI.Place(face.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(44, 0), new Vector2(64, 64));
                face.raycastTarget = false;
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
        }

        // =====================================================================
        // closing
        // =====================================================================

        public override void OnClose()
        {
            if (world != null) Object.Destroy(world);
            world = null;
            if (cam != null)
            {
                cam.transform.position = camPos; cam.transform.rotation = camRot;
                cam.fieldOfView = camFov; cam.nearClipPlane = camNear; cam.farClipPlane = camFar;
                cam.clearFlags = camClear; cam.backgroundColor = camBg; cam.orthographic = camOrtho;
            }
            if (sceneLight != null) sceneLight.intensity = sceneLightIntensity;
            RenderSettings.ambientLight = ambient;
            if (renderState != null) { renderState.Restore(); renderState = null; }
            if (GameRoot.I != null) GameRoot.I.SetBackdrop(true);
        }
    }
}
