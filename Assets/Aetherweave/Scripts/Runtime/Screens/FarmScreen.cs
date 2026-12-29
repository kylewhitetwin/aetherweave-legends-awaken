using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>
    /// Chinampa Fields (the farm view): your plots on the lake, with the heroes who tend them walking their rows as their
    /// small figures. Tap a plot and the camera glides down to it (Kyle, 29 Dec): its crop, its tender and planting or
    /// harvesting are there, with arrows to the next plot. From all of them: Harvest all, Auto-assign, Kitchen, Stores.
    /// Opened from Home or the Hearth. Rules and numbers: Farm.cs. The world: FarmWorld.cs, FarmScene.cs, FarmLights.cs.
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
            public Transform root, crops;
            public Walker walker;
            public int stage = -1; public string crop = "", tender = "";
            public float seed;
            public Text label;
            public Image tag, icon, bar;
            public CanvasGroup sign; public float signLeft;   // a plot that isn't yours yet says what it needs when tapped, then fades (Kyle, 29 Dec)
            public RectTransform tap;
            public readonly List<Transform> cards = new List<Transform>();
        }
        readonly PlotView[] views = new PlotView[Farm.PlotSlots];
        Text subtitle, goldText;
        Button harvestBtn;
        float refresh;

        const float SpanX = 3.3f, RowZ = 5.8f;   // the back row stands clear of the front crops and heroes (Kyle, 29 Dec)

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
            if (v.walker != null && v.walker.root != null) Object.Destroy(v.walker.root.gameObject);
            v.walker = null;
            var id = Farm.Plot(v.i).tender;
            if (!Farm.Unlocked(v.i) || string.IsNullOrEmpty(id)) return;
            var hs = Game.Owned(id);
            var c = Game.DB.Character(id);
            if (hs == null || c == null) return;
            v.walker = MakeWalker(v.root, c, Game.Wearing(c, hs), v.seed);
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
            UpdateCamera(t, Time.deltaTime);
            UpdateWalkers(t, Time.deltaTime);
            UpdateVisit(t, Time.deltaTime);
            UpdateSigns(Time.deltaTime);
            UpdateLife(t, Time.deltaTime);
            UpdateLights(t, Time.deltaTime);
            UpdateWater(Time.deltaTime);
            refresh -= Time.deltaTime;
            if (refresh <= 0f) { refresh = 1f; RefreshAll(); RefreshHud(); }
        }

        // =====================================================================
        // HUD
        // =====================================================================

        RectTransform hud, over, near;
        Text nearTime; Image nearBar;

        void BuildHud()
        {
            hud = UI.Fill(UI.Node("Hud", root));
            over = UI.Fill(UI.Node("AllPlots", hud));
            near = UI.Fill(UI.Node("OnePlot", hud));

            // a tap area over each plot, with a plaque on its front edge
            Canvas.ForceUpdateCanvases();
            foreach (int i in new[] { 9, 8, 7, 6, 5, 0, 1, 2, 3, 4 })   // the front row last: it lies over the back one
            {
                int idx = i;
                var v = views[i];
                var tap = UI.Image(over, new Color(1, 1, 1, 0.001f), null, "Tap" + i);
                tap.raycastTarget = true;
                UI.Click(tap, () => { if (Farm.Unlocked(idx)) { Look(idx); return; } ShowSign(idx); });
                v.tap = tap.rectTransform;
                v.tag = UI.Image(tap.transform, new Color(0.08f, 0.055f, 0.04f, 0.94f), UI.RoundedSmall, "Plaque"); v.tag.raycastTarget = false;
                v.sign = v.tag.gameObject.AddComponent<CanvasGroup>(); v.sign.blocksRaycasts = false;
                UI.Place(v.tag.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(404, 128));
                v.tag.rectTransform.localScale = new Vector3(0.5f, 0.5f, 1f);   // its carving stays slim
                UI.Trim(v.tag, UI.SandstoneDark);
                v.icon = UI.Image(v.tag.transform, Color.white, null, "Icon"); v.icon.preserveAspect = true; v.icon.raycastTarget = false;
                UI.Place(v.icon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(86, 86));
                v.label = UI.Text(v.tag.transform, "", 52, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                v.label.raycastTarget = false; v.label.resizeTextForBestFit = true; v.label.resizeTextMinSize = 30; v.label.resizeTextMaxSize = 52; v.label.verticalOverflow = VerticalWrapMode.Truncate;
                var bh = UI.Image(v.tag.transform, new Color(0f, 0f, 0f, 0.6f), UI.White, "BarBack"); bh.raycastTarget = false;
                bh.rectTransform.anchorMin = Vector2.zero; bh.rectTransform.anchorMax = new Vector2(1, 0); bh.rectTransform.pivot = Vector2.zero;
                bh.rectTransform.offsetMin = new Vector2(124, 24); bh.rectTransform.offsetMax = new Vector2(-32, 36);
                v.bar = UI.Image(bh.transform, UI.Green, UI.White, "Bar"); v.bar.raycastTarget = false;
                UI.Fill(v.bar.rectTransform);
            }
            PlaceTaps();

            var back = UI.Button(over, fromLodge ? "‹ Hearth" : "‹ Home", Leave, BtnStyle.Dark, 30);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -24), new Vector2(240, 104));
            var head = UI.Image(over, new Color(0.08f, 0.055f, 0.04f, 0.92f), UI.RoundedSmall, "Title"); head.raycastTarget = false;
            UI.Place(head.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(660, 112));
            UI.Trim(head, UI.SandstoneDark);
            UI.Fill(UI.Text(head.transform, "Chinampa Fields", 40, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold).rectTransform, 24, 12, 24, 50);
            subtitle = UI.Text(head.transform, "", 26, UI.Ink, TextAnchor.MiddleCenter);
            UI.Fill(subtitle.rectTransform, 24, 58, 24, 16);
            var purse = UI.Image(over, new Color(0.08f, 0.055f, 0.04f, 0.92f), UI.RoundedSmall, "Beans"); purse.raycastTarget = false;
            UI.Place(purse.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -24), new Vector2(290, 88));
            UI.Trim(purse, UI.SandstoneDark);
            if (UI.GoldIcon != null)
            {
                var gi = UI.Image(purse.transform, Color.white, UI.GoldIcon, "Icon"); gi.preserveAspect = true; gi.raycastTarget = false;
                UI.Place(gi.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(56, 56));
            }
            goldText = UI.Text(purse.transform, "", 31, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Fill(goldText.rectTransform, 88, 8, 18, 8);

            var bar = UI.Node("Bar", over);
            UI.Place(bar, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(1300, 108));
            UI.HLayout(bar, 14, 0, TextAnchor.MiddleCenter);
            harvestBtn = UI.Button(bar, "Harvest all", () => HarvestAll(), BtnStyle.Gold, 32);
            UI.Size(harvestBtn, 350, 108);
            UI.Size(UI.Button(bar, "Auto-assign", () => { Farm.AutoAssign(); AudioManager.I.Sfx("click"); GameRoot.I.Toast("The best crew is at work."); RefreshAll(); RefreshHud(); }, BtnStyle.Dark, 30), 320, 108);
            UI.Size(UI.Button(bar, "Kitchen", FarmUI.Kitchen, BtnStyle.Dark, 30), 250, 108);   // cooking from the farm too (owner, 22 Dec)
            UI.Size(UI.Button(bar, "Stores", ShowStores, BtnStyle.Dark, 30), 230, 108);
            ShowHud();
        }

        /// <summary>The buttons for all the plots, or for the one looked at.</summary>
        void ShowHud()
        {
            over.gameObject.SetActive(focus < 0);
            near.gameObject.SetActive(focus >= 0);
            UI.Clear(near); nearTime = null; nearBar = null;
            StopTalk();
            foreach (var pc in picked) if (pc != null) pc.gameObject.SetActive(true);   // left half picked: the rest of the job waits
            picked.Clear();
            if (focus >= 0) BuildNear(focus);
            nearDone = focus >= 0 && Farm.Ready(focus);
            RefreshHud();
        }

        void ShowSign(int i)
        {
            foreach (var o in views) if (o != null) o.signLeft = Mathf.Min(o.signLeft, 0.35f);   // one at a time
            views[i].signLeft = 2.6f;
            AudioManager.I.Sfx("click");
            RefreshHud();
        }

        void UpdateSigns(float dt)
        {
            foreach (var v in views)
            {
                if (v == null || v.sign == null || v.signLeft <= 0f) continue;
                v.signLeft -= dt;
                if (!Farm.Unlocked(v.i)) v.sign.alpha = Mathf.Clamp01(v.signLeft / 0.7f);
            }
        }

        /// <summary>The next plot that is yours, to the left or right as they stand on the water.</summary>
        int Beside(int i, int dir)
        {
            int[] seen = { 0, 1, 2, 3, 4, 9, 8, 7, 6, 5 };   // left to right, the front row and then the back
            int at = Array.IndexOf(seen, i);
            for (int k = 1; k < seen.Length; k++)
            {
                int j = seen[((at + dir * k) % seen.Length + seen.Length) % seen.Length];
                if (Farm.Unlocked(j)) return j;
            }
            return i;
        }

        static void Fits(Text t, int least) { t.resizeTextForBestFit = true; t.resizeTextMinSize = least; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate; }

        /// <summary>One plot up close: its crop, who tends it and what you can do, on the right; the plots either side by arrow.</summary>
        void BuildNear(int i)
        {
            var p = Farm.Plot(i);
            var c = Farm.Crop(p.crop);
            bool ready = Farm.Ready(i);
            var hero = string.IsNullOrEmpty(p.tender) ? null : Game.DB.Character(p.tender);
            var tr = hero != null ? Farm.TraitOf(hero.id) : null;
            if (ready) SwipeArea(i);   // first, so it lies under the buttons
            string plotName = i == Farm.SunPlot ? "The Sun Plot" : i == Farm.LindenPlot ? "Mazātl's herb bed" : "Plot " + (i + 1);

            var back = UI.Button(near, "‹ All plots", () => Look(-1), BtnStyle.Dark, 30);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -24), new Vector2(280, 104));
            foreach (int dir in new[] { -1, 1 })
            {
                int to = Beside(i, dir); if (to == i) continue;
                var ar = UI.Button(near, dir < 0 ? "‹" : "›", () => Look(to), BtnStyle.Dark, 56);
                UI.Place(ar.GetComponent<RectTransform>(), dir < 0 ? new Vector2(0, 0.45f) : new Vector2(1, 0.45f), dir < 0 ? new Vector2(0, 0.5f) : new Vector2(1, 0.5f), new Vector2(dir < 0 ? 28 : -566, 0), new Vector2(108, 120));
            }

            var panel = UI.Panel(near, new Color(0.075f, 0.055f, 0.042f, 0.95f));
            var rt = panel.rectTransform;
            rt.anchorMin = new Vector2(1, 0); rt.anchorMax = Vector2.one; rt.pivot = new Vector2(1, 0.5f);
            rt.offsetMin = new Vector2(-542, 22); rt.offsetMax = new Vector2(-22, -22);
            UI.Trim(panel, Color.white);
            var t = panel.transform;
            const float In = 40f, W = 440f;

            var art = Farm.CropArt(c);
            if (art != null)
            {
                var ic = UI.Image(t, Color.white, art, "Crop"); ic.preserveAspect = true; ic.raycastTarget = true;
                UI.Place(ic.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(In, -36), new Vector2(118, 118));
                UI.Click(ic, () => FarmUI.ShowCrop(c));
            }
            float left = art != null ? In + 134f : In;
            var nm = UI.Text(t, c != null ? c.name : plotName, 42, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); Fits(nm, 24);
            UI.Place(nm.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(left, -44), new Vector2(In + W - left, 52));
            nearTime = UI.Text(t, "", 28, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold); Fits(nearTime, 18);
            UI.Place(nearTime.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(left, -98), new Vector2(In + W - left, 40));
            if (c != null)
            {
                var bh = UI.Node("Bar", t); UI.Place(bh, new Vector2(0, 1), new Vector2(0, 1), new Vector2(In, -168), new Vector2(W, 26));
                nearBar = Widgets.Bar(bh, ready ? 1f : Farm.Progress(i), UI.Green, 26);
                UI.Fill(nearBar.transform.parent.GetComponent<RectTransform>());
            }

            // who tends it
            var who = UI.Image(t, new Color(0.13f, 0.095f, 0.07f, 0.96f), UI.RoundedSmall, "Tender");
            UI.Place(who.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(In - 8, -212), new Vector2(W + 16, 152));
            UI.Trim(who, UI.SandstoneDark);
            UI.Click(who, () => PickTender(i));
            if (hero != null) UI.Place(Widgets.RoundFace(who.transform, hero, 104), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(104, 104));
            var wn = UI.Text(who.transform, hero != null ? hero.ShortName : "No one tends it", 32, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold); Fits(wn, 20);
            UI.Fill(wn.rectTransform, hero != null ? 144 : 30, 24, 24, 84);
            var wt = UI.Text(who.transform, hero != null ? "Change ›" : "Choose a tender ›", 27, UI.Ink, TextAnchor.MiddleLeft);
            UI.Fill(wt.rectTransform, hero != null ? 144 : 30, 78, 24, 28);

            float y = -384f;
            if (tr != null)
            {
                var tx = UI.Text(t, "<color=#ffd977>Here:</color> " + tr.own.text + "\n<color=#ffd977>" + (tr.farmWide ? "Whole farm:" : "Plots beside:") + "</color> " + tr.help.text, 26, UI.Ink, TextAnchor.UpperLeft); Fits(tx, 18);
                UI.Place(tx.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(In, y), new Vector2(W, 122));
                y -= 134f;
            }
            if (c != null)
            {
                Line(t, In, y, W, "Harvest", Farm.Yield(i, c) + " " + c.name); y -= 54f;
            }
            else
            {
                var tip = UI.Text(t, "The soil is ready. Plant a seed and it grows on its own, even while the game is closed.", 27, UI.Ink, TextAnchor.UpperLeft); Fits(tip, 20);
                UI.Place(tip.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(In, y), new Vector2(W, 124));
            }

            // water once a crop, and a word with whoever tends it; above the gold button when there is one
            float up = c == null || ready ? 188f : TestMode.On ? 160f : 40f;
            bool grows = c != null && !ready, wide = !grows || hero == null;
            if (grows)
            {
                var wb = UI.Button(t, p.watered ? "Watered" : "Water", () => WaterPlot(i), BtnStyle.Dark, 32);
                UI.Place(wb.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero, new Vector2(In - 8, up), new Vector2(wide ? W + 16 : 221, 112));
                wb.interactable = Farm.CanWater(i);
            }
            if (hero != null)
            {
                var tb = UI.Button(t, "Talk", () => TalkTo(i), BtnStyle.Dark, 32);
                UI.Place(tb.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-In + 8, up), new Vector2(wide ? W + 16 : 221, 112));
            }

            if (c == null || ready)
            {
                var go = UI.Button(t, ready ? "Harvest" : "Plant a seed", () => { if (ready) PickAll(i); else PlantWindow(i); }, BtnStyle.Gold, 40);
                UI.Place(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(W + 16, 132));
            }
            else if (TestMode.On)
            {
                // test mode only: skip ahead to see each stage (23 Dec)
                var half = UI.Button(t, "Test: half", () => { Farm.TestGrow(i, 0.6f); RefreshAll(); ShowHud(); }, BtnStyle.Dark, 26);
                UI.Place(half.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(In - 8, 40), new Vector2(221, 104));
                var all = UI.Button(t, "Test: grow", () => { Farm.TestGrow(i, 1f); RefreshAll(); ShowHud(); }, BtnStyle.Dark, 26);
                UI.Place(all.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-In + 8, 40), new Vector2(221, 104));
            }
        }

        static void Line(Transform t, float x, float y, float w, string what, string value)
        {
            var a = UI.Text(t, what, 29, UI.Ink, TextAnchor.MiddleLeft);
            UI.Place(a.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y), new Vector2(w * 0.4f, 44));
            var b = UI.Text(t, value, 30, UI.GoldLight, TextAnchor.MiddleRight, false, FontStyle.Bold); Fits(b, 18);
            UI.Place(b.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x + w * 0.4f, y), new Vector2(w * 0.6f, 44));
        }

        Rect tapsFor; float tapsW;   // the screen the tap areas were laid for

        /// <summary>Lays each plot's tap area over where it shows on screen.</summary>
        void PlaceTaps()
        {
            var canvas = root.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.rootCanvas != null) canvas = canvas.rootCanvas;
            float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            // the HUD starts at the safe area's corner, not the window's (a camera hole, or Mobile layout on a computer)
            if (focus >= 0 || glide < 1f) return;   // laid again when the camera is back over them all
            tapsFor = ScreenFit.Area; tapsW = ScreenFit.Width;
            float left = tapsFor.x + ScreenFit.Insets.x * scale, bottom = tapsFor.y + ScreenFit.Insets.y * scale;
            for (int i = 0; i < Farm.PlotSlots; i++)
            {
                var v = views[i];
                if (v == null || v.tap == null) continue;
                var c = PlotPos(i);
                var lo = cam.WorldToScreenPoint(c + new Vector3(-1.35f, -0.12f, -1.65f));
                var hi = cam.WorldToScreenPoint(c + new Vector3(1.35f, 1.4f, 1.6f));
                var mid = cam.WorldToScreenPoint(c);
                float w = Mathf.Abs(hi.x - lo.x) / scale, h = Mathf.Abs(hi.y - lo.y) / scale;
                v.tap.anchorMin = v.tap.anchorMax = Vector2.zero;
                v.tap.pivot = new Vector2(0.5f, 0.5f);
                v.tap.sizeDelta = new Vector2(Mathf.Max(120f, w), Mathf.Max(110f, h));
                v.tap.anchoredPosition = new Vector2((mid.x - left) / scale, ((lo.y + hi.y) * 0.5f - bottom) / scale);
                // the plaque never covers a hero or a crop: on the grass of a plot that isn't yours yet, on the front edge of the
                // front row, and over the crops of the back row, where only the lake is behind it
                bool back = c.z > 1f;
                var at = cam.WorldToScreenPoint(!Farm.Unlocked(i) ? c + new Vector3(0f, 0.24f, 0f) : back ? c + new Vector3(0f, 1.55f, 1.2f) : c + new Vector3(0f, 0.05f, -1.65f));
                float foot = v.tap.anchoredPosition.y - v.tap.sizeDelta.y * 0.5f;
                v.tag.rectTransform.anchoredPosition = new Vector2((at.x - mid.x) / scale, (at.y - bottom) / scale - foot + (Farm.Unlocked(i) && back ? 38f : 0f));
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
            goldText.text = Game.Save.gold.ToString("N0");
            harvestBtn.interactable = ready > 0;
            for (int i = 0; i < Farm.PlotSlots; i++)
            {
                var v = views[i];
                if (v == null || v.label == null) continue;
                var p = Farm.Plot(i);
                var c = Farm.Crop(p.crop);
                bool open = Farm.Unlocked(i), done = c != null && Farm.Ready(i);
                if (!open) v.sign.alpha = v.signLeft > 0f ? Mathf.Clamp01(v.signLeft / 0.7f) : 0f; else v.sign.alpha = 1f;
                v.tag.rectTransform.sizeDelta = new Vector2(open ? 404f : 600f, 128f);
                v.label.text = !open ? (i == Farm.LindenPlot ? "Mazātl's bed: bond 5" : (i == Farm.SunPlot ? "Sun Plot: level " : "Opens at level ") + LevelFor(i)) : c == null ? "Empty" : done ? "Ready" : Short(Farm.Left(i));
                v.label.color = !open ? UI.Mute : done ? UI.DarkText : UI.Ink;
                v.tag.color = done ? (Color)UI.GoldBright : new Color(0.08f, 0.055f, 0.04f, 0.94f);
                UI.Trim(v.tag, done ? Color.white : UI.SandstoneDark);
                v.icon.sprite = Farm.CropArt(c); v.icon.gameObject.SetActive(v.icon.sprite != null);
                bool growing = c != null && !done;
                v.bar.transform.parent.gameObject.SetActive(growing);
                if (growing) v.bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(Farm.Progress(i)), 1f);
                UI.Fill(v.label.rectTransform, v.icon.sprite != null ? 118 : 26, growing ? 16 : 14, 26, growing ? 42 : 14);
            }
            if (focus >= 0 && nearTime != null)
            {
                var c = Farm.Crop(Farm.Plot(focus).crop);
                bool done = c != null && Farm.Ready(focus);
                nearTime.text = c == null ? "Empty" : done ? (picked.Count > 0 ? "Picked " + picked.Count + " of " + views[focus].cards.Count : "Swipe to pick") : Short(Farm.Left(focus)) + " left" + (c.night ? ", grows after dark" : "");
                nearTime.color = done ? UI.Green : UI.Ink;
                if (nearBar != null) nearBar.fillAmount = done ? 1f : Farm.Progress(focus);
                if (done != nearDone) { nearDone = done; ShowHud(); return; }   // it ripened while you watched
            }
        }
        bool nearDone;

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

        public override void OnKey(KeyCode k) { if (k != KeyCode.Escape) return; if (focus >= 0) Look(-1); else Leave(); }

        void HarvestAll(int only = -1)
        {
            var haul = Farm.HarvestAll(only);
            if (haul.plots == 0) return;
            AudioManager.I.Sfx("coin");
            Haptics.Tick();
            if (only >= 0) for (int k = 0; k < 14; k++) Sparkle(views[only].root.position + new Vector3(Random.Range(-1.1f, 1.1f), Random.Range(0.4f, 1.2f), Random.Range(-1.2f, 1.2f)));
            RefreshAll(); ShowHud();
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

        // ---------- planting ----------

        void PlantWindow(int i)
        {
            var m = GameRoot.I.Modal(1400);
            GameRoot.ModalTitle(m, "Plant a seed");
            var mine = new List<Farm.CropDef>();
            foreach (var cr in Farm.Crops) if (Farm.Count(Farm.SeedId(cr.id)) > 0) mine.Add(cr);
            if (mine.Count > 0)
            {
                int rows = (mine.Count + 1) / 2;
                var holder = UI.Node("Seeds", m); UI.Size(holder, -1, Mathf.Min(620f, rows * 136f));
                var grid = Widgets.GridCols(UI.Scroll(holder, 0, 0), new Vector2(646, 124), mine.Count, 2, 12);
                foreach (var cr in mine)
                {
                    var cc = cr;
                    float hrs = Farm.Hours(i, cr);
                    string time = cr.night ? Short(TimeSpan.FromHours(hrs)) + " of darkness" : Short(TimeSpan.FromHours(hrs));
                    var row = UI.Image(grid, new Color(0.13f, 0.095f, 0.07f, 0.96f), UI.RoundedSmall, "Seed_" + cr.id);
                    UI.Trim(row, UI.SandstoneDark);
                    var ic = UI.Image(row.transform, Color.white, Farm.CropArt(cr), "Icon"); ic.preserveAspect = true; ic.raycastTarget = false;
                    UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(86, 86));
                    var n = UI.Text(row.transform, cr.name, 31, UI.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Bold); Fits(n, 20);
                    UI.Fill(n.rectTransform, 130, 20, 170, 62);
                    var d = UI.Text(row.transform, "Gives " + Farm.Yield(i, cr) + "  ·  " + time, 26, UI.Ink, TextAnchor.MiddleLeft); Fits(d, 18);
                    UI.Fill(d.rectTransform, 130, 64, 30, 20);
                    UI.Fill(UI.Text(row.transform, "×" + Farm.Count(Farm.SeedId(cr.id)), 28, UI.Ink, TextAnchor.MiddleRight, false, FontStyle.Bold).rectTransform, 480, 20, 32, 62);
                    UI.Click(row, () =>
                    {
                        if (!Farm.Plant(i, cc.id)) return;
                        AudioManager.I.Sfx("click");
                        GameRoot.I.CloseModal(); RefreshAll(); ShowHud();
                    });
                    UI.Hold(row, () => FarmUI.ShowCrop(cc)); // hold: the crop's details
                }
            }
            else GameRoot.ModalText(m, "You have no seeds. The Tianguis in the Market sells everyday seeds.", 26, UI.Ink);
            UI.Size(UI.Button(GameRoot.ButtonRow(m), "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 30), 260, 104);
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
                    GameRoot.I.CloseModal(); RefreshAll(); ShowHud();
                }, at == i ? BtnStyle.Gold : BtnStyle.Dark, 27);
                UI.Size(b, -1, 108);
                var t = b.GetComponentInChildren<Text>(true);
                if (t != null) { t.resizeTextForBestFit = true; t.resizeTextMinSize = 17; t.resizeTextMaxSize = t.fontSize; t.alignment = TextAnchor.MiddleLeft; t.rectTransform.offsetMin = new Vector2(116, t.rectTransform.offsetMin.y); }
                var face = UI.Image(b.transform, Color.white, c.GetPortrait(Game.Wearing(c, Game.Owned(c.id))), "Face");
                UI.Place(face.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(88, 88));
                face.raycastTarget = false;
            }
            var row = GameRoot.ButtonRow(m);
            if (!string.IsNullOrEmpty(p.tender)) UI.Size(UI.Button(row, "No one", () => { Farm.Assign(i, null); GameRoot.I.CloseModal(); RefreshAll(); ShowHud(); }, BtnStyle.Dark, 28), 240, 104);
            UI.Size(UI.Button(row, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 240, 104);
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
