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
    public partial class FarmScreen : GameScreen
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
            public readonly List<Transform> cards = new List<Transform>();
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
            sceneLight = Object.FindAnyObjectByType<Light>();
            if (sceneLight != null) { sceneLightIntensity = sceneLight.intensity; sceneLight.intensity = 0f; }
            ambient = RenderSettings.ambientLight;

            SetupLight();
            BuildScene();
            BuildLights(world.transform);   // lamps, flicker, the pictures' lamplight and the colour grade (FarmLights.cs)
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

        int StageOf(int i)
        {
            if (!Farm.Unlocked(i) || !Farm.Growing(i)) return -1;
            if (Farm.Ready(i)) return 4;
            float p = Farm.Progress(i);
            return p < 0.25f ? 0 : p < 0.55f ? 1 : p < 0.85f ? 2 : 3;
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
            var art = RenderKit.Unlit(spr.texture, shade, 2960);   // takes the time of day's light like the plants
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
            UpdateLife(t, Time.deltaTime);
            UpdateLights(t, Time.deltaTime);
            UpdateWater(Time.deltaTime);
            refresh -= Time.deltaTime;
            if (refresh <= 0f) { refresh = 1f; RefreshAll(); RefreshHud(); }
        }

        // =====================================================================
        // HUD
        // =====================================================================

        void BuildHud()
        {
            var hud = UI.Fill(UI.Node("Hud", root));
            var back = UI.Button(hud, fromLodge ? "‹ Back to the Hearth" : "‹ Home", Leave, BtnStyle.Dark, 28);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(fromLodge ? 380 : 220, 100));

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
                v.label = UI.Text(tap.transform, "", 24, UI.Ink, TextAnchor.LowerCenter, true, FontStyle.Bold);
                UI.Place(v.label.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -22), new Vector2(252, 76));
                UI.Shadow(v.label, 2); v.label.raycastTarget = false;
            }
            PlaceTaps();

            var bar = UI.Node("Bar", hud);
            UI.Place(bar, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(1300, 108));
            UI.HLayout(bar, 18, 0, TextAnchor.MiddleCenter);
            harvestBtn = UI.Button(bar, "Harvest all", HarvestAll, BtnStyle.Gold, 32);
            UI.Size(harvestBtn, 360, 108);
            UI.Size(UI.Button(bar, "Auto-assign", () => { Farm.AutoAssign(); AudioManager.I.Sfx("click"); GameRoot.I.Toast("The best crew is at work."); RefreshAll(); RefreshHud(); }, BtnStyle.Dark, 30), 320, 108);
            UI.Size(UI.Button(bar, "Kitchen", FarmUI.Kitchen, BtnStyle.Dark, 30), 260, 108);   // cooking from the farm too (owner, 22 Dec)
            UI.Size(UI.Button(bar, "Stores", ShowStores, BtnStyle.Dark, 30), 240, 108);
            RefreshHud();
        }

        Rect tapsFor; float tapsW;   // the screen the tap areas were laid for

        /// <summary>Lays each plot's tap area over where it shows on screen.</summary>
        void PlaceTaps()
        {
            var canvas = root.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.rootCanvas != null) canvas = canvas.rootCanvas;
            float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            // the HUD starts at the safe area's corner, not the window's (a camera hole, or Mobile layout on a computer)
            tapsFor = ScreenFit.Area; tapsW = ScreenFit.Width;
            float left = tapsFor.x + ScreenFit.Insets.x * scale, bottom = tapsFor.y + ScreenFit.Insets.y * scale;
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
                v.tap.anchoredPosition = new Vector2((mid.x - left) / scale, ((lo.y + hi.y) * 0.5f - bottom) / scale);
            }
        }

        void RefreshHud()
        {
            if (subtitle == null) return;
            if (tapsFor != ScreenFit.Area || Mathf.Abs(tapsW - ScreenFit.Width) > 0.5f) PlaceTaps();
            int ready = Farm.ReadyCount();
            TimeSpan next = TimeSpan.MaxValue;
            for (int i = 0; i < Farm.PlotSlots; i++)
                if (Farm.Unlocked(i) && Farm.Growing(i) && !Farm.Ready(i)) { var l = Farm.Left(i); if (l < next) next = l; }
            subtitle.text = ready > 0 ? ready + (ready == 1 ? " harvest" : " harvests") + " ready" : next != TimeSpan.MaxValue ? "Next harvest in " + Short(next) : "Plant seeds to start growing";
            goldText.text = Game.Save.gold.ToString("N0") + " cacao beans";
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
                if (!Farm.Unlocked(i)) s = "<color=#bba98f>" + (i == Farm.SunPlot ? "Sun Plot · " : "") + (i == Farm.LindenPlot ? "Mazātl's bed" : "Lv " + LevelFor(i)) + "</color>";
                else if (c == null) s = (i == Farm.SunPlot ? "Sun Plot · " : "") + "Empty" + (who != "" ? "\n<size=20>" + who + "</size>" : "");
                else if (Farm.Ready(i)) s = "<color=#ffd66a>" + c.name + " ready!</color>" + (who != "" ? "\n<size=20>" + who + "</size>" : "");
                else s = c.name + " · " + Short(Farm.Left(i)) + (who != "" ? "\n<size=20>" + who + "</size>" : "");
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
            if (fromLodge && Hearth.Lodge3DEnabled) { LodgeCityScreen.ArriveAt = LodgeCityScreen.FarmArrival; GameRoot.I.Navigate(ScreenId.Lodge3D); }
            else if (fromLodge) GameRoot.I.Navigate(ScreenId.Interact);   // the 3D city is off: back to the Hearth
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
            var m = GameRoot.I.Modal(1500);
            GameRoot.ModalTitle(m, "Stores");
            // a big tile for every crop, seed and dish you hold, with how many (Kyle, 27 Dec: was small chips and three lists)
            var tiles = new List<System.Action<Transform>>();
            foreach (var c in Farm.Crops)
            {
                int n = Farm.Count(Farm.CropId(c.id)), sd = Farm.Count(Farm.SeedId(c.id));
                if (n + sd <= 0) continue;
                var cc = c;
                tiles.Add(g => StoreTile(g, c.name, (n > 0 ? "×" + n : "none") + (sd > 0 ? "  ·  " + sd + (sd == 1 ? " seed" : " seeds") : ""), Farm.CropArt(cc), () => FarmUI.ShowCrop(cc)));
            }
            foreach (var d in Farm.Dishes)
            {
                int n = Farm.Count(Farm.DishId(d.id));
                if (n <= 0) continue;
                var dd = d;
                tiles.Add(g => StoreTile(g, dd.name, "×" + n + "  ·  dish", Farm.DishArt(dd), () => FarmUI.ShowDish(dd)));
            }
            if (tiles.Count == 0) GameRoot.ModalText(m, "The stores are empty. Buy everyday seeds at the Tianguis in the Market; rare ones come from bosses and events.", 24, UI.Ink);
            else
            {
                GameRoot.ModalText(m, "Tap one for details.", 22, UI.Mute);
                int rows = (tiles.Count + 2) / 3;
                var holder = UI.Node("Tiles", m); UI.Size(holder, -1, Mathf.Min(640f, rows * 122f));
                var grid = Widgets.GridCols(UI.Scroll(holder, 0, 0), new Vector2(452, 110), tiles.Count, 3, 12);
                foreach (var t in tiles) t(grid);
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Kitchen", () => { GameRoot.I.CloseModal(); FarmUI.Kitchen(); }, BtnStyle.Gold, 28), 220, 100);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 220, 100);
        }

        static void StoreTile(Transform grid, string name, string line, Sprite art, System.Action open)
        {
            var b = UI.Button(grid, name + "\n<size=22>" + line + "</size>", () => open(), BtnStyle.Dark, 27);
            UI.IconLabel(b, art, 84);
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
            var m = GameRoot.I.Modal(1400);
            GameRoot.ModalTitle(m, (i == Farm.SunPlot ? "The Sun Plot" : i == Farm.LindenPlot ? "Mazātl's herb bed" : "Plot " + (i + 1)));
            var hero = string.IsNullOrEmpty(p.tender) ? null : Game.DB.Character(p.tender);
            var tr = hero != null ? Farm.TraitOf(hero.id) : null;
            GameRoot.ModalText(m, hero != null ? "Tended by " + hero.ShortName + (tr != null ? "\n<size=18>Specialty: " + tr.own.text + " · Helper (" + (tr.farmWide ? "whole farm" : "neighbours") + "): " + tr.help.text + "</size>" : "") : "No one tends this plot.", 22, UI.Ink);
            if (c != null)
            {
                string state = Farm.Ready(i) ? "Ready to harvest: " + Farm.Yield(i, c) + " " + c.name + "." : c.name + " growing: " + Short(Farm.Left(i)) + " left · " + Farm.Yield(i, c) + " per harvest with today's crew.";
                GameRoot.ModalText(m, state, 24, UI.Ink);
                if (TestMode.On && !Farm.Ready(i))
                {
                    // test mode only: skip ahead to see each stage (23 Dec)
                    var tr2 = GameRoot.ButtonRow(m);
                    UI.Size(UI.Button(tr2, "Test: half grown", () => { Farm.TestGrow(i, 0.6f); GameRoot.I.CloseModal(); RefreshAll(); RefreshHud(); }, BtnStyle.Dark, 22), 260, 58);
                    UI.Size(UI.Button(tr2, "Test: grow now", () => { Farm.TestGrow(i, 1f); GameRoot.I.CloseModal(); RefreshAll(); RefreshHud(); }, BtnStyle.Dark, 22), 260, 58);
                }
            }
            else
            {
                GameRoot.ModalText(m, "Plant a seed:", 22, UI.Mute);
                var mine = new List<Farm.CropDef>();
                foreach (var cr in Farm.Crops) if (Farm.Count(Farm.SeedId(cr.id)) > 0) mine.Add(cr);
                if (mine.Count > 0)
                {
                    int rows = (mine.Count + 1) / 2;
                    var holder = UI.Node("Seeds", m); UI.Size(holder, -1, Mathf.Min(560f, rows * 122f));
                    var grid = Widgets.GridCols(UI.Scroll(holder, 0, 0), new Vector2(646, 110), mine.Count, 2, 12);
                    foreach (var cr in mine)
                    {
                        var cc = cr;
                        float hrs = Farm.Hours(i, cr);
                        string time = cr.night ? Short(TimeSpan.FromHours(hrs)) + " of darkness" : Short(TimeSpan.FromHours(hrs));
                        var b = UI.Button(grid, cr.name + "  (" + Farm.Count(Farm.SeedId(cr.id)) + ")\n<size=23>" + Farm.Yield(i, cr) + " per harvest  ·  " + time + "</size>", () =>
                        {
                            if (!Farm.Plant(i, cc.id)) return;
                            AudioManager.I.Sfx("click");
                            GameRoot.I.CloseModal(); RefreshAll(); RefreshHud();
                        }, BtnStyle.Dark, 28);
                        UI.IconLabel(b, Farm.CropArt(cr), 84);
                        UI.Hold(b.GetComponent<Image>(), () => FarmUI.ShowCrop(cc)); // hold: the crop's details
                    }
                }
                else GameRoot.ModalText(m, "You have no seeds. The Tianguis in the Market sells everyday seeds.", 24, UI.Ink);
            }
            // everything you can do with the plot, in one row of big buttons (Kyle, 27 Dec)
            var act = GameRoot.ButtonRow(m);
            if (c != null && Farm.Ready(i)) UI.Size(UI.Button(act, "Harvest all", () => { GameRoot.I.CloseModal(); HarvestAll(); }, BtnStyle.Gold, 28), 230, 100);
            UI.Size(UI.Button(act, hero != null ? "Change tender" : "Pick a tender", () => { GameRoot.I.CloseModal(); PickTender(i); }, c != null && Farm.Ready(i) ? BtnStyle.Dark : BtnStyle.Gold, 28), 270, 100);
            if (hero != null) UI.Size(UI.Button(act, "Remove", () => { Farm.Assign(i, null); GameRoot.I.CloseModal(); RefreshAll(); RefreshHud(); OpenPlot(i); }, BtnStyle.Dark, 28), 180, 100);
            UI.Size(UI.Button(act, "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 180, 100);
        }

        /// <summary>The hero list for plot i, best first, each with what the plot would give with him on it.</summary>
        void PickTender(int i)
        {
            var p = Farm.Plot(i);
            var crop = Farm.Crop(Farm.Growing(i) ? p.crop : "maize");
            var m = GameRoot.I.Modal(1500);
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
                    + (tr != null ? "\n<size=22>" + tr.own.text + "  ·  " + (tr.farmWide ? "Whole farm: " : "Neighbours: ") + tr.help.text + "</size>" : "");
                var cc = c;
                var b = UI.Button(content, label, () =>
                {
                    Farm.Assign(i, cc.id);
                    AudioManager.I.Sfx("click");
                    GameRoot.I.CloseModal(); RefreshAll(); RefreshHud();
                }, at == i ? BtnStyle.Gold : BtnStyle.Dark, 27);
                UI.Size(b, -1, 108);
                var t = b.GetComponentInChildren<Text>(true);
                if (t != null) { t.resizeTextForBestFit = true; t.resizeTextMinSize = 17; t.resizeTextMaxSize = t.fontSize; t.alignment = TextAnchor.MiddleLeft; t.rectTransform.offsetMin = new Vector2(116, t.rectTransform.offsetMin.y); }
                var face = UI.Image(b.transform, Color.white, c.GetPortrait(Game.Wearing(c, Game.Owned(c.id))), "Face");
                UI.Place(face.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(88, 88));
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
            CloseLights();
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
