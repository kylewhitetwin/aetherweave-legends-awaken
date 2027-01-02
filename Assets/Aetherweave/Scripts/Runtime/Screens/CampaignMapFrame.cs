using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The Story map beside the side menu (Kyle, 28 Dec: "put the side bar main menu back into story mode to the left"): the buttons
    /// stand in one row on top beside the currencies, the next stage has a card with Play at the foot, and the camera is set so
    /// that the whole parchment lies between them, on any screen shape.
    /// </summary>
    public partial class CampaignMapScreen
    {
        public const float TopBand = 118f, FootBand = 200f, SideBand = 10f;   // canvas units kept clear of the paper
        Vector3 look = new Vector3(0f, 0f, 0.2f);
        float dist = 13.5f;
        Vector4 fittedTo = new Vector4(-1f, 0f, 0f, 0f);

        /// <summary>The paper's four corners in the camera's picture (x and y from -1 to 1) for a camera looking at a spot on the table.</summary>
        static Vector4 PaperOnScreen(Vector3 lookAt, float d, float tan, float aspect)
        {
            // the camera is only tipped forward, so its axes are plain sums of sine and cosine
            float s = Mathf.Sin(Pitch * Mathf.Deg2Rad), c = Mathf.Cos(Pitch * Mathf.Deg2Rad);
            var b = new Vector4(9f, 9f, -9f, -9f);   // min x, min y, max x, max y
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -0.5f : 0.5f) * MapW - lookAt.x, z = (i < 2 ? -0.5f : 0.5f) * MapH - lookAt.z;
                float depth = Mathf.Max(0.1f, d + z * c), up = z * s;
                float px = x / (depth * tan * aspect), py = up / (depth * tan);
                b.x = Mathf.Min(b.x, px); b.y = Mathf.Min(b.y, py); b.z = Mathf.Max(b.z, px); b.w = Mathf.Max(b.w, py);
            }
            return b;
        }

        /// <summary>Where the camera stands so the paper fills the window (left, bottom, right, top; -1 to 1) without passing it:
        /// x and z of the spot it looks at, and how far off it is.</summary>
        public static Vector3 FitCamera(Vector4 window, float fov, float aspect)
        {
            float tan = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), lo = 9f, hi = 34f;
            var at = Vector3.zero;
            for (int n = 0; n < 26; n++)
            {
                float d = (lo + hi) * 0.5f;
                at = Vector3.zero;
                Vector4 b = Vector4.zero;
                for (int i = 0; i < 14; i++)
                {
                    b = PaperOnScreen(at, d, tan, aspect);
                    at.x += ((b.x + b.z) - (window.x + window.z)) * 0.5f * d * tan * aspect;
                    at.z += ((b.y + b.w) - (window.y + window.w)) * 0.5f * d * tan;
                }
                bool fits = b.z - b.x <= window.z - window.x && b.w - b.y <= window.w - window.y;
                if (fits) hi = d; else lo = d;
            }
            return new Vector3(at.x, at.z, hi);
        }

        /// <summary>Sets the camera again when the screen's shape (or the room beside the menu) changed.</summary>
        void FitView()
        {
            if (cam == null || root == null || Screen.width < 2 || Screen.height < 2) return;
            var corners = new Vector3[4];
            root.GetWorldCorners(corners);   // the canvas lies over the screen: these are pixels
            var key = new Vector4(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
            if (key == fittedTo || key.z - key.x < 10f || root.rect.width < 10f) return;
            fittedTo = key;
            float unit = (key.z - key.x) / root.rect.width, w = Screen.width, h = Screen.height;
            var window = new Vector4((key.x + SideBand * unit) / w * 2f - 1f, (key.y + (hearth ? 128f : FootBand) * unit) / h * 2f - 1f, (key.z - SideBand * unit) / w * 2f - 1f, (key.w - TopBand * unit) / h * 2f - 1f);
            var fit = FitCamera(window, cam.fieldOfView, w / h);
            look = new Vector3(fit.x, 0f, fit.y); dist = fit.z;
            RenderSettings.fogStartDistance = 18f + Mathf.Max(0f, dist - 13.5f); RenderSettings.fogEndDistance = 40f + Mathf.Max(0f, dist - 13.5f);
        }

        // ---------- the row of buttons on top ----------

        void BuildTopRow()
        {
            float left = 24f;
            if (city != null)
            {
                var world = UI.Button(root, "World map", () => LeaveCity(false), BtnStyle.Dark, 28);
                UI.Place(world.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(left, -10), new Vector2(230, 100));
                left += 242f;
            }
            const float pill = 576f;   // the currencies hold the corner
            var ev = UI.Button(root, "Events", () => GameRoot.I.Navigate(ScreenId.Events), BtnStyle.Banner, 30);
            UI.Place(ev.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-pill, -10), new Vector2(196, 100));
            var evText = ev.GetComponentInChildren<Text>(true);
            if (evText != null) evText.color = UI.Parchment;   // light on the red banner
            Unlocks.Badge(ev, Feature.Events);
            var missions = UI.Button(root, "Mission list", CampaignScreen.OpenList, BtnStyle.Dark, 28);
            UI.Place(missions.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-pill - 208f, -10), new Vector2(256, 100));
            var lore = UI.Button(root, "Lore", OpenLore, BtnStyle.Dark, 28);
            UI.Place(lore.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-pill - 476f, -10), new Vector2(140, 100));

            var head = UI.Node("Title", root);
            head.anchorMin = new Vector2(0, 1); head.anchorMax = new Vector2(1, 1); head.pivot = new Vector2(0.5f, 1);
            head.offsetMin = new Vector2(left, -110); head.offsetMax = new Vector2(-pill - 628f, -10);
            var plate = UI.Image(head, new Color(0.07f, 0.045f, 0.03f, 0.84f), UI.Pill, "TitlePlate");   // the council table's patterns lie behind it
            plate.raycastTarget = false; UI.Fill(plate.rectTransform, 6, 0, 6, 0);
            var t = UI.Text(head, city != null ? city.name : "World map", 38, UI.Gold, TextAnchor.LowerCenter, true, FontStyle.Bold);
            t.rectTransform.anchorMin = new Vector2(0, 0.42f); t.rectTransform.anchorMax = Vector2.one; t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 20; t.resizeTextMaxSize = 38; t.verticalOverflow = VerticalWrapMode.Truncate; UI.Shadow(t, 2);
            var p = UI.Text(head, ProgressLine(), 24, UI.Ink, TextAnchor.UpperCenter);
            p.rectTransform.anchorMin = Vector2.zero; p.rectTransform.anchorMax = new Vector2(1, 0.42f); p.rectTransform.offsetMin = p.rectTransform.offsetMax = Vector2.zero;
            p.resizeTextForBestFit = true; p.resizeTextMinSize = 16; p.resizeTextMaxSize = p.fontSize; p.verticalOverflow = VerticalWrapMode.Truncate; UI.Shadow(p, 2);
        }

        /// <summary>"Chapter I · 1 of 11 cleared", for the chapter the next stage is in.</summary>
        static string ProgressLine()
        {
            if (actShown != 0) return "Act II";
            int i = CampaignScreen.NextIndex();
            if (i < 0) return "Every open stage is cleared";
            int ch = Game.DB.stages[i].chapter, of = 0, done = 0;
            foreach (var s in Game.DB.stages) if (s != null && s.chapter == ch) { of++; if (Game.Save.cleared.Contains(s.id)) done++; }
            return "Chapter " + (ch >= 0 && ch < Roman.Length ? Roman[ch] : (ch + 1).ToString()) + " · " + done + " of " + of + " cleared";
        }

        // ---------- the next stage's card ----------

        RectTransform nextCard;

        void BuildNextCard()
        {
            var s = cardStage >= 0 && cardStage < Game.DB.stages.Count ? Game.DB.stages[cardStage] : null;
            var card = UI.Panel(root); card.raycastTarget = true;
            nextCard = card.rectTransform;
            UI.Place(nextCard, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(760, 180));
            nextBtn = UI.Button(nextCard, "Play", OpenNext, BtnStyle.Gold, 42);
            UI.Place(nextBtn.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-28, 0), new Vector2(230, 128));
            if (s == null) { nextCard.gameObject.SetActive(false); return; }
            var n = UI.Text(nextCard, (cardStage == nextStage ? "Next · " : Game.Save.cleared.Contains(s.id) ? "Cleared · " : "Mission ") + s.id, 27, UI.Gold, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Place(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(38, -24), new Vector2(440, 36));
            var nm = UI.Text(nextCard, s.displayName, 34, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Place(nm.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(38, -60), new Vector2(446, 50));
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 20; nm.resizeTextMaxSize = 34; nm.verticalOverflow = VerticalWrapMode.Truncate;
            string sub = MissionHeroes.Line(s);
            if (sub != null) sub = sub.Replace("First clear: ", "");
            else sub = s.waves.Count == 0 ? "A story scene" : s.waves.Count + (s.waves.Count == 1 ? " wave" : " waves") + " · enemy level " + s.level;
            var st = UI.Text(nextCard, sub, 25, UI.Mute, TextAnchor.MiddleLeft);
            UI.Place(st.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(38, -114), new Vector2(446, 40));
            st.resizeTextForBestFit = true; st.resizeTextMinSize = 17; st.resizeTextMaxSize = st.fontSize; st.verticalOverflow = VerticalWrapMode.Truncate;
            if (cardStage == nextStage) TutorialCoach.Mark("stage_" + s.id, nextBtn);   // the tutorial points here for 1-1
            nextCard.gameObject.SetActive(false);
        }

        // ---------- test mode's tools: one button, so they never lie over the map or the next card ----------

        void BuildTestTools()
        {
            if (!TestMode.On) return;
            var b = UI.Button(root, "Test", () =>
            {
                var m = GameRoot.I.Modal(820);
                GameRoot.ModalTitle(m, "Test the map");
                Action<string, Action> add = (label, go) => UI.Size(UI.Button(m, label, () => { GameRoot.I.CloseModal(); go(); }, BtnStyle.Dark, 28), 640, 100);
                add("Unroll again", UnrollAgain);
                if (city != null)   // Chapter XI's looks, whatever the progress
                    for (int l = -1; l <= 3; l++)
                    {
                        if (l == 0) continue;
                        int look = l;
                        add(new[] { "City: as the story has it", "", "City: under siege", "City: the wall is down", "City: burning" }[l + 1], () => { lookTest = look; ChangeLook(); });
                    }
                if (city == null && actShown == 0)
                {
                    add("Ink in the newest chapter", InkAgain);
                    add("Travel the next leg", TestJourney);
                    add("Put the hidden finds back", () =>
                    {
                        if (Game.Save.mapFinds != null) Game.Save.mapFinds.Clear();
                        Game.Commit();
                        GameRoot.I.Navigate(ScreenId.CampaignMap3D);
                    });
                    if (Has3DWorld()) add(world3D ? "Show Muse's painted world" : "Show the 3D world", () => { oldWorld = world3D; savedS = 0f; GameRoot.I.Navigate(ScreenId.CampaignMap3D); });
                    add(previewAll ? "Turn the whole-map preview off" : "Preview the whole Act 1 map", TogglePreview);
                }
                UI.Size(UI.Button(GameRoot.ButtonRow(m), "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 260, 100);
            }, BtnStyle.Dark, 26);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), city != null ? new Vector2(-24, 134) : new Vector2(-24, 24), new Vector2(170, city != null ? 64 : 100));
        }

        void UnrollAgain()
        {
            unrollLen = 2.8f; unrollTime = 0f; unrolling = true; ApplyUnroll(0f);
            foreach (var g in groups) g.k = 0f;
            tokenShown = 0f; if (token != null) token.gameObject.SetActive(false); hops.Clear(); openAfterHops = -1;
            landWave = contactR; ApplyLand(landWave);
            skipBtn.gameObject.SetActive(true); AudioManager.I.Sfx("open");
        }

        /// <summary>Testing only: forgets the furthest chapter reached, so it inks itself in again.</summary>
        void InkAgain()
        {
            int open = OpenMask(), top = 0;
            for (int c = 0; c < chapterOpen.Length; c++) if (chapterOpen[c]) top = c;
            PlayerPrefs.SetInt(SeenKey, open & ~(1 << top)); PlayerPrefs.Save();
            GameRoot.I.Navigate(ScreenId.CampaignMap3D);
        }
    }
}
