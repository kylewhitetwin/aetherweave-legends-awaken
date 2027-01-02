using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Full-screen art viewer for a hero (the "model viewer" of gacha games): pinch or scroll to zoom,
    /// drag to move, double-tap to zoom in or out, tap to hide the controls. A picture menu switches between the
    /// full body, portrait, expressions, ultimate video, classic art, any reference sheets and the chibi battle sprites. Switch unlocked outfits,
    /// change the backdrop, and hear the hero say a line. Back or Close shuts it.
    /// </summary>
    public static partial class ArtViewer
    {
        static readonly string[] BackdropNames = { "Dark", "Element glow", "Home backdrop" };
        [AutoStaticsCleanup] static int backdrop = 1;

        /// <summary>One entry in the picture menu.</summary>
        class Pic { public string name; public Sprite sprite; public bool expressions, sides, video, intro, portrait, body, chibi; public int sheetOf; }

        /// <summary>The battle poses in the order the viewer shows them, with their names.</summary>
        static readonly string[,] PoseNames = {
            { "idle", "Idle" }, { "entrance", "Entrance" }, { "windup", "Wind-up" }, { "strike", "Strike" },
            { "skill_windup", "Skill wind-up" }, { "skill", "Skill" }, { "ultimate", "Ultimate" }, { "guard", "Guard" },
            { "dodge", "Dodge" }, { "hurt", "Hurt" }, { "stunned", "Stunned" }, { "idle_low", "Wounded" },
            { "downed", "Downed" }, { "recover", "Recover" }, { "cheer", "Cheer" }, { "victory", "Victory" } };

        /// <summary>The hero's chibi battle poses as sprites, all cut to the same frame (the union of the poses'
        /// drawn areas) so he doesn't jump about as the arrows step through them. Empty when he has no set.</summary>
        static void ChibiPoses(CharacterData c, List<Sprite> sprites, List<string> names)
        {
            var set = ChibiSet.Load(c.id + "_chibi");
            if (set == null) return;
            float cv = set.Canvas, x0 = cv, y0 = cv, x1 = 0, y1 = 0;
            foreach (var kv in set.poses)
            {
                var b = kv.Value.bbox;
                if (b == null || b.Length < 4) { x0 = 0; y0 = 0; x1 = cv; y1 = cv; continue; }
                x0 = Mathf.Min(x0, b[0]); y0 = Mathf.Min(y0, b[1]); x1 = Mathf.Max(x1, b[2]); y1 = Mathf.Max(y1, b[3]);
            }
            const float pad = 16f;
            x0 = Mathf.Max(0, x0 - pad); y0 = Mathf.Max(0, y0 - pad); x1 = Mathf.Min(cv, x1 + pad); y1 = Mathf.Min(cv, y1 + pad);
            var order = new List<string>();
            for (int i = 0; i < PoseNames.GetLength(0); i++) order.Add(PoseNames[i, 0]);
            foreach (var p in set.data.poses) if (p != null && !order.Contains(p.id)) order.Add(p.id);   // any pose not in the list goes at the end
            foreach (var id in order)
            {
                Texture2D t;
                if (!set.tex.TryGetValue(id, out t) || t == null) continue;
                float k = t.width / cv;   // the texture may be imported smaller than the canvas
                var r = new Rect(x0 * k, (cv - y1) * k, (x1 - x0) * k, (y1 - y0) * k);   // bbox is y-down, textures are y-up
                sprites.Add(Sprite.Create(t, r, new Vector2(0.5f, 0.5f), 100f));
                int ni = order.IndexOf(id);
                names.Add(ni < PoseNames.GetLength(0) ? PoseNames[ni, 1] : id.Replace('_', ' '));
            }
        }

        /// <summary>Every picture the hero has, in menu order: full body, portrait, expressions, ultimate video, classic art,
        /// then any extra pictures in Resources/Gallery/&lt;hero id&gt;/ (reference sheets), named after their files.</summary>
        static List<Pic> Pictures(CharacterData c)
        {
            var l = new List<Pic>();
            var fb = c.FullBody(Emotion.Neutral);
            if (fb != null) l.Add(new Pic { name = "Full body", sprite = fb, body = true });
            l.Add(new Pic { name = "Portrait", portrait = true });
            if (c.expressions != null && c.expressions.Length > 0) l.Add(new Pic { name = "Expressions", expressions = true });
            if (SideArt.Get(c, false, false) != null) l.Add(new Pic { name = "Side profiles", sides = true });   // four views, the arrows step through them
            if (UltimateCinematic.IntroClip(c.id) != null) l.Add(new Pic { name = "Summon intro", video = true, intro = true });
            if (Settings.UltimateVideosReady && UltimateCinematic.Clip(c.id) != null) l.Add(new Pic { name = "Ultimate video", video = true });
            if (c.classicArt != null) l.Add(new Pic { name = "Classic art", sprite = c.classicArt });
            var extra = Resources.LoadAll<Sprite>("Gallery/" + c.id);
            if (extra != null && extra.Length > 0)
            {
                var list = new List<Sprite>(extra);
                list.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.OrdinalIgnoreCase));
                foreach (var g in list) if (g != null) l.Add(new Pic { name = g.name.Replace('_', ' '), sprite = g });
            }
            // the reference sheet of each costume he owns, loaded when picked
            for (int i = 1; i < c.CostumeCount; i++)
                if (c.Costume(i).hasSheet && Game.Owned(c.id) != null && Game.CostumeOpen(c, i)) l.Add(new Pic { name = c.CostumeName(i) + " sheet", sheetOf = i });
            // his chibi battle poses, last in the menu; the arrows at the sides step through them
            if (ChibiSet.Load(c.id + "_chibi") != null) l.Add(new Pic { name = "Battle sprites", chibi = true });
            return l;
        }

        public static void Show(CharacterData c, int costume)
        {
            var h = Game.Owned(c.id);
            var unlocked = new List<int> { 0 };
            for (int i = 1; i < c.CostumeCount; i++)
                if (h != null && Game.CostumeOpen(c, i)) unlocked.Add(i);
            int ci = Mathf.Max(0, unlocked.IndexOf(costume));

            var sheet = GameRoot.I.Sheet(Color.black);
            var bgDark = UI.Image(sheet, new Color32(10, 6, 18, 255), UI.White, "Dark");
            UI.Fill(bgDark.rectTransform);
            var bgHome = UI.Cover(sheet, HomeScreen.HomeBackground(), new Color(0.58f, 0.53f, 0.48f, 1f));
            var bgGlow = UI.Image(sheet, ElementInfo.Color(c.element) * new Color(1, 1, 1, 0.55f), UI.Soft, "Glow");
            UI.Place(bgGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 1500));

            // the stage catches gestures; the art sits inside it
            var stage = UI.Image(sheet, new Color(0, 0, 0, 0), UI.White, "Stage");
            UI.Fill(stage.rectTransform, 0, 40, 0, 140); // the art stops just above the button row, so the buttons never cover it
            stage.raycastTarget = true;
            var art = UI.Image(stage.transform, c.GetTint(unlocked[ci]), c.GetPortrait(unlocked[ci]), "Art");
            art.preserveAspect = true;
            art.raycastTarget = false;
            UI.Place(art.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 960));
            var zoom = stage.gameObject.AddComponent<ZoomPan>();
            zoom.target = art.rectTransform;
            var pics = Pictures(c);
            int pi = 0, ei = 0;

            // controls (tap the art to hide them)
            var chrome = UI.Fill(UI.Node("Controls", sheet));
            var cg = chrome.gameObject.AddComponent<CanvasGroup>();
            zoom.chrome = cg;

            var name = UI.Text(chrome, "<b>" + c.displayName + "</b>\n<size=26><color=#e3b341><i>" + c.title + "</i></color></size>", 44, UI.Ink, TextAnchor.UpperLeft, true);
            UI.Shadow(name, 3);
            UI.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -30), new Vector2(900, 110));
            var stars = AscensionUI.Stars(chrome, c, 34);
            UI.Place(stars, new Vector2(0, 1), new Vector2(0, 1), new Vector2(42, -146), new Vector2(c.rarity * 35, 34));
            var close = UI.Button(chrome, "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 26);
            UI.Place(close.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -26), new Vector2(160, 72));

            // a caption for voice lines
            var cap = UI.Image(chrome, new Color32(255, 248, 234, 235), UI.ParchmentTablet, "Caption");
            UI.Place(cap.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(900, 90));
            var capText = UI.Text(cap.transform, "", 26, new Color32(42, 26, 16, 255), TextAnchor.MiddleCenter, true, FontStyle.Italic);
            UI.Fill(capText.rectTransform, 20, 6, 20, 6);
            cap.gameObject.SetActive(false);

            var bar = UI.Node("Bar", chrome);
            UI.Place(bar, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1500, 90));
            UI.HLayout(bar, 14, 0, TextAnchor.MiddleCenter);

            // the expression flipper (only for Expressions), centred at the top
            var exprRow = UI.Node("Expressions", chrome);
            UI.Place(exprRow, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(520, 72));
            UI.HLayout(exprRow, 12, 0, TextAnchor.MiddleCenter);
            Text exprLabel = null;
            System.Action applyPicture = null;
            // the first eight feelings, and any of the later ones he has a picture of
            var emotions = System.Array.FindAll((Emotion[])System.Enum.GetValues(typeof(Emotion)),
                e => (int)e < 8 || (c.expressions != null && (int)e < c.expressions.Length && c.expressions[(int)e] != null));
            // the same arrows step through the side profiles when those are shown
            string[] sideNames = { "Full body · facing left", "Full body · facing right", "Bust · facing left", "Bust · facing right" };
            int si = 0;
            System.Func<bool> onSides = () => pics[Mathf.Clamp(pi, 0, pics.Count - 1)].sides;
            UI.Size(UI.Button(exprRow, "‹", () => { if (onSides()) si = (si + 3) % 4; else ei = (ei + emotions.Length - 1) % emotions.Length; applyPicture(); }, BtnStyle.Dark, 36), 70, 70);
            var el = UI.Image(exprRow, new Color(0, 0, 0, 0.45f), UI.Pill, "Emotion");
            UI.Size(el, 300, 70);
            exprLabel = UI.Text(el.transform, "", 26, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Fill(exprLabel.rectTransform, 10, 0, 10, 0);
            UI.Size(UI.Button(exprRow, "›", () => { if (onSides()) si = (si + 1) % 4; else ei = (ei + 1) % emotions.Length; applyPicture(); }, BtnStyle.Dark, 36), 70, 70);

            // battle sprites: big arrows at the left and right edges, the pose's name at the top
            var poseSprites = new List<Sprite>(); var poseNames = new List<string>();
            bool posesLoaded = false;
            int ki = 0;
            var poseNav = UI.Fill(UI.Node("BattlePoses", chrome));
            var poseLabelBg = UI.Image(poseNav, new Color(0, 0, 0, 0.45f), UI.Pill, "Pose");
            UI.Place(poseLabelBg.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(360, 70));
            var poseLabel = UI.Text(poseLabelBg.transform, "", 26, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Fill(poseLabel.rectTransform, 10, 0, 10, 0);
            var prevPose = UI.Button(poseNav, "‹", () => { if (poseSprites.Count > 0) { ki = (ki + poseSprites.Count - 1) % poseSprites.Count; applyPicture(); } }, BtnStyle.Dark, 56);
            UI.Place(prevPose.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(100, 150));
            var nextPose = UI.Button(poseNav, "›", () => { if (poseSprites.Count > 0) { ki = (ki + 1) % poseSprites.Count; applyPicture(); } }, BtnStyle.Dark, 56);
            UI.Place(nextPose.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(100, 150));
            poseNav.gameObject.SetActive(false);

            // the picture menu: a button showing the current picture, opening a list of them all
            var picBtn = UI.Button(chrome, "Full body", null, BtnStyle.Dark, 24);
            var picRt = picBtn.GetComponent<RectTransform>();
            UI.Place(picRt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -112), new Vector2(380, 72));
            var picText = picBtn.GetComponentsInChildren<Text>(true)[0];
            picText.alignment = TextAnchor.MiddleLeft;
            picText.rectTransform.offsetMin = new Vector2(24, picText.rectTransform.offsetMin.y);
            var caret = UI.Image(picBtn.transform, UI.GoldLight, UI.Triangle, "Caret");
            caret.raycastTarget = false;
            UI.Place(caret.rectTransform, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-34, 0), new Vector2(22, 26));
            caret.rectTransform.localEulerAngles = new Vector3(0, 0, -90);   // points down

            Text outfitLabel = null;
            applyPicture = () =>
            {
                int cos = unlocked[ci];
                var pic = pics[Mathf.Clamp(pi, 0, pics.Count - 1)];
                if (pic.chibi && !posesLoaded) { ChibiPoses(c, poseSprites, poseNames); posesLoaded = true; }
                Sprite spr = pic.chibi ? (poseSprites.Count > 0 ? poseSprites[Mathf.Clamp(ki, 0, poseSprites.Count - 1)] : null) : pic.portrait ? c.GetPortrait(cos) : pic.body ? c.Body(cos) : pic.sheetOf > 0 ? c.CostumeSheet(pic.sheetOf) : pic.expressions ? c.Expression(emotions[ei]) : pic.sides ? SideArt.Get(c, si >= 2, si % 2 == 1) : pic.sprite;
                if (spr == null) spr = c.GetPortrait(cos);
                art.sprite = spr;
                art.color = pic.sheetOf > 0 || pic.body || pic.sides || pic.chibi ? Color.white : c.GetTint(cos);
                // fit the picture's own shape inside the screen (tall full bodies use the height, wide sheets the width)
                float aspect = spr != null && spr.rect.height > 0 ? spr.rect.width / spr.rect.height : 1f;
                float room = stage.rectTransform.rect.height;
                float fh = room > 300f ? Mathf.Min(1000f, room) : 900f, fw = fh * aspect;
                if (fw > 1800f) { fw = 1800f; fh = fw / aspect; }
                art.rectTransform.sizeDelta = new Vector2(fw, fh);
                zoom.ResetView();
                exprRow.gameObject.SetActive(pic.expressions || pic.sides);
                poseNav.gameObject.SetActive(pic.chibi && poseSprites.Count > 0);
                if (pic.chibi && poseNames.Count > 0) poseLabel.text = poseNames[Mathf.Clamp(ki, 0, poseNames.Count - 1)] + "  <size=20><color=#" + ColorUtility.ToHtmlStringRGB(UI.Mute) + ">" + (ki + 1) + " / " + poseNames.Count + "</color></size>";
                exprRow.sizeDelta = new Vector2(pic.sides ? 620 : 520, 72);
                if (exprLabel != null) exprLabel.text = pic.sides ? sideNames[si] : emotions[ei].ToString();
                if (el != null) UI.Size(el, pic.sides ? 400 : 300, 70);
                picText.text = pic.name;
                if (outfitLabel != null) outfitLabel.text = cos == 0 ? "Default outfit" : c.CostumeName(cos);
            };
            System.Action applyOutfit = () => applyPicture();   // the battle sprites have no outfits, they keep showing the pose
            picBtn.onClick.AddListener(() =>
            {
                AudioManager.I.Sfx("click");
                var menu = GameRoot.I.Dropdown(picRt, 380);
                for (int i = 0; i < pics.Count; i++)
                {
                    int k = i;
                    var item = UI.Button(menu, pics[i].name, () =>
                    {
                        GameRoot.I.CloseModal();
                        if (pics[k].video) { GameRoot.I.StartCoroutine(PlayVideo(sheet, c, pics[k].intro)); return; }
                        pi = k; applyPicture();
                    }, i == pi ? BtnStyle.Gold : BtnStyle.Dark, 22);
                    UI.Size(item, -1, 60);
                }
            });
            if (unlocked.Count > 1)
            {
                UI.Size(UI.Button(bar, "‹", () => { ci = (ci + unlocked.Count - 1) % unlocked.Count; applyOutfit(); }, BtnStyle.Dark, 36), 70, 70);
                var ol = UI.Image(bar, new Color(0, 0, 0, 0.45f), UI.Pill, "Outfit");
                UI.Size(ol, 300, 70);
                outfitLabel = UI.Text(ol.transform, "", 24, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Fill(outfitLabel.rectTransform, 10, 0, 10, 0);
                UI.Size(UI.Button(bar, "›", () => { ci = (ci + 1) % unlocked.Count; applyOutfit(); }, BtnStyle.Dark, 36), 70, 70);
                applyOutfit();
            }

            if (unlocked.Count <= 1) applyPicture();

            Button bgBtn = null;
            System.Action applyBackdrop = () =>
            {
                bgDark.gameObject.SetActive(true);
                bgHome.gameObject.SetActive(backdrop == 2);
                bgGlow.gameObject.SetActive(backdrop == 1);
                if (bgBtn != null) bgBtn.GetComponentsInChildren<Text>(true)[0].text = "Backdrop: " + BackdropNames[backdrop];
            };
            bgBtn = UI.Button(bar, "Backdrop", () => { backdrop = (backdrop + 1) % BackdropNames.Length; applyBackdrop(); }, BtnStyle.Dark, 22);
            UI.Size(bgBtn, 290, 70);
            applyBackdrop();

            UI.Size(UI.Button(bar, "Voice", () =>
            {
                string line = c.tapLines != null && c.tapLines.Count > 0 ? c.tapLines[Random.Range(0, c.tapLines.Count)] : c.quote;
                cap.gameObject.SetActive(true);
                capText.text = "“" + line + "”";
                Voice.Speak(c, line, VoiceMood.Happy);
            }, BtnStyle.Dark, 22), 140, 70);
            UI.Size(UI.Button(bar, "Reset view", zoom.ResetView, BtnStyle.Dark, 22), 190, 70);
            UI.Size(UI.Button(bar, "Photo", () => PhotoMode(sheet, chrome, cg, c, zoom), BtnStyle.Gold, 24), 150, 70);

            // home companion: moved here from the hero page
            if (h != null)
            {
                if (Game.Companion() == c)
                {
                    var tag = UI.Image(chrome, new Color(0, 0, 0, 0.45f), UI.Pill, "Companion");
                    var tt = UI.Text(tag.transform, "Home companion", 22, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    UI.Fill(tt.rectTransform, 10, 0, 10, 0);
                    UI.Place(tag.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-206, -26), new Vector2(260, 72));
                }
                else
                {
                    var comp = UI.Button(chrome, "Set as home companion", () =>
                    {
                        Game.Save.companion = c.id; Game.Commit();
                        GameRoot.I.Toast(c.displayName + " will greet you at home");
                        GameRoot.I.CloseModal(); Show(c, unlocked[ci]);
                    }, BtnStyle.Gold, 22);
                    UI.Place(comp.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-206, -26), new Vector2(340, 72));
                }
            }

            var hint = UI.Text(chrome, UI.ByDevice("Pinch to zoom · drag to move · double-tap to zoom · tap to hide controls", "Scroll to zoom · drag to move · double-click to zoom · click to hide controls"), 20, UI.Mute, TextAnchor.MiddleCenter);
            // in the empty corner under the name and stars, never over the art; it fades once read
            hint.alignment = TextAnchor.MiddleLeft;
            UI.Place(hint.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(42, -194), new Vector2(560, 60));
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            hint.raycastTarget = false;
            GameRoot.I.StartCoroutine(FadeHint(hint));
        }

        /// <summary>A costume's reference sheet on its own: pinch or scroll to zoom, drag to move, Close shuts it.</summary>
        public static void ShowSheet(CharacterData c, int costume)
        {
            var spr = c.CostumeSheet(costume);
            if (spr == null) { GameRoot.I.Toast("No reference sheet for this costume"); return; }
            AudioManager.I.Sfx("click");
            var sheet = GameRoot.I.Sheet(Color.black);
            var bg = UI.Image(sheet, new Color32(10, 6, 18, 255), UI.White, "Dark");
            UI.Fill(bg.rectTransform);
            var stage = UI.Image(sheet, new Color(0, 0, 0, 0), UI.White, "Stage");
            UI.Fill(stage.rectTransform, 0, 130, 0, 30);
            stage.raycastTarget = true;
            var art = UI.Image(stage.transform, Color.white, spr, "Sheet");
            art.preserveAspect = true;
            art.raycastTarget = false;
            float aspect = spr.rect.height > 0 ? spr.rect.width / spr.rect.height : 1.5f;
            float fw = 1800f, fh = fw / aspect;
            if (fh > 880f) { fh = 880f; fw = fh * aspect; }
            UI.Place(art.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(fw, fh));
            var zoom = stage.gameObject.AddComponent<ZoomPan>();
            zoom.target = art.rectTransform;
            var chrome = UI.Fill(UI.Node("Controls", sheet));
            zoom.chrome = chrome.gameObject.AddComponent<CanvasGroup>();
            var name = UI.Text(chrome, "<b>" + c.CostumeName(costume) + "</b>\n<size=26><color=#e3b341><i>" + c.displayName + " · reference sheet</i></color></size>", 40, UI.Ink, TextAnchor.UpperLeft, true);
            UI.Shadow(name, 3);
            UI.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -24), new Vector2(1200, 110));
            var close = UI.Button(chrome, "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 26);
            UI.Place(close.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -26), new Vector2(160, 72));
        }

        /// <summary>The gesture hint shows for a few seconds when the viewer opens, then fades away.</summary>
        static System.Collections.IEnumerator FadeHint(Text hint)
        {
            yield return new WaitForSecondsRealtime(4f);
            var cg = hint != null ? hint.gameObject.AddComponent<CanvasGroup>() : null;
            for (float t = 0; t < 1f && hint != null; t += Time.unscaledDeltaTime / 0.8f) { cg.alpha = 1f - t; yield return null; }
            if (hint != null) hint.gameObject.SetActive(false);
        }

        // ---------- ultimate video ----------

        /// <summary>Plays the hero's ultimate video over the viewer; Close (or the end of the clip) returns to the pictures.</summary>
        static System.Collections.IEnumerator PlayVideo(RectTransform sheet, CharacterData c, bool intro = false)
        {
            var v = intro ? UltimateCinematic.PrepareIntro(c.id) : UltimateCinematic.Prepare(c.id);
            if (v == null) yield break;
            var o = UI.Fill(UI.Node("UltimateVideo", sheet));
            var black = CoverScreen.On(UI.Image(o, Color.black, UI.White, "Black"));
            black.raycastTarget = true;
            var vgo = new GameObject("Video", typeof(RectTransform));
            vgo.transform.SetParent(o, false);
            var raw = vgo.AddComponent<RawImage>();
            raw.texture = v.texture;
            raw.raycastTarget = false;
            raw.color = new Color(1, 1, 1, 0);
            CoverScreen.On(raw, v.Aspect);
            bool stop = false;
            var close = UI.Button(o, "Close video", () => stop = true, BtnStyle.Dark, 24);
            UI.Place(close.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -30), new Vector2(220, 64));
            float wait = 0;
            while (!v.Ready && !v.Failed && wait < 3f && o != null && !stop) { wait += Time.unscaledDeltaTime; yield return null; }
            if (o != null && v.Ready && !v.Failed && !stop)
            {
                AudioManager.I.Duck(0f, 0.25f);
                if (!intro) AudioManager.I.Sfx("whoosh");
                v.Play();
                float shown = 0, safety = 0;
                while (o != null && !stop && !v.Ended && !v.Failed && safety < v.Length + 3f)
                {
                    float d = Time.unscaledDeltaTime;
                    if (Application.isFocused) safety += d;
                    shown += d;
                    raw.color = new Color(1, 1, 1, Mathf.Clamp01(shown / 0.25f));
                    yield return null;
                }
                AudioManager.I.Duck(1f, 0.6f);
            }
            else if (o != null && !stop) GameRoot.I.Toast("The video couldn't play");
            v.Dispose();
            if (o != null) Object.Destroy(o.gameObject);
        }

        // ---------- photo mode ----------

        static readonly string[] FrameNames = { "No frame", "Gold frame", "Name card" };

        /// <summary>Hides the viewer controls, lets the player pick a frame and pose (zoom and drag still work), and saves a picture.</summary>
        static void PhotoMode(RectTransform sheet, RectTransform chrome, CanvasGroup chromeGroup, CharacterData c, ZoomPan zoom)
        {
            chromeGroup.alpha = 0; chromeGroup.blocksRaycasts = false;
            zoom.photoMode = true;

            // frames sit above the art and below the photo controls
            var frames = UI.Fill(UI.Node("Frames", sheet));
            var gold = UI.Fill(UI.Node("Gold", frames));
            var border = UI.Image(gold, new Color(0, 0, 0, 0), UI.White, "Border");
            UI.Fill(border.rectTransform, 22, 22, 22, 22);
            UI.Outline(border, UI.Gold, 6);
            foreach (var corner in new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) })
            {
                var dmd = UI.Image(gold, UI.GoldLight, UI.Diamond, "Corner");
                UI.Place(dmd.rectTransform, corner, new Vector2(0.5f, 0.5f), new Vector2(corner.x > 0 ? -22 : 22, corner.y > 0 ? -22 : 22), new Vector2(44, 44));
            }
            var card = UI.Fill(UI.Node("Card", frames));
            var band = UI.Image(card, Color.white, UI.White, "Band");
            band.rectTransform.anchorMin = new Vector2(0, 0); band.rectTransform.anchorMax = new Vector2(1, 0); band.rectTransform.pivot = new Vector2(0.5f, 0);
            band.rectTransform.sizeDelta = new Vector2(0, 230);
            var g = band.gameObject.AddComponent<UIGradient>(); g.top = new Color(0.049f, 0.041f, 0.034f, 0f); g.bottom = new Color(0.049f, 0.041f, 0.034f, 0.92f);
            var cn = UI.Text(card, "<b>" + c.displayName + "</b>\n<size=28><color=#e3b341><i>" + c.title + "</i></color></size>", 52, UI.Ink, TextAnchor.LowerLeft, true);
            UI.Shadow(cn, 3);
            UI.Place(cn.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(60, 70), new Vector2(1200, 130));
            var cs = AscensionUI.Stars(card, c, 30);
            UI.Place(cs, new Vector2(0, 0), new Vector2(0, 0), new Vector2(62, 34), new Vector2(c.rarity * 31, 30));
            var wm = UI.Text(card, "AETHERWEAVE", 26, new Color(1, 1, 1, 0.7f), TextAnchor.LowerRight, true, FontStyle.Bold);
            UI.Place(wm.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-50, 36), new Vector2(400, 40));
            foreach (var gr in frames.GetComponentsInChildren<Graphic>(true)) gr.raycastTarget = false;
            int frame = 2;
            System.Action applyFrame = () => { gold.gameObject.SetActive(frame == 1); card.gameObject.SetActive(frame == 2); };
            applyFrame();

            // photo controls
            var bar = UI.Node("PhotoBar", sheet);
            UI.Place(bar, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(1200, 80));
            UI.HLayout(bar, 14, 0, TextAnchor.MiddleCenter);
            Button fb = null;
            fb = UI.Button(bar, FrameNames[frame], () => { frame = (frame + 1) % FrameNames.Length; applyFrame(); fb.GetComponentsInChildren<Text>(true)[0].text = FrameNames[frame]; }, BtnStyle.Dark, 22);
            UI.Size(fb, 230, 70);
            UI.Size(UI.Button(bar, "Take photo", () => GameRoot.I.StartCoroutine(Capture(bar.gameObject, c)), BtnStyle.Gold, 26), 260, 70);
            UI.Size(UI.Button(bar, "Done", () =>
            {
                Object.Destroy(frames.gameObject); Object.Destroy(bar.gameObject);
                zoom.photoMode = false;
                chromeGroup.alpha = 1; chromeGroup.blocksRaycasts = true;
            }, BtnStyle.Dark, 22), 150, 70);
            var tip = UI.Text(bar, UI.ByDevice("Pinch and drag to pose", "Scroll and drag to pose"), 20, UI.Mute, TextAnchor.MiddleLeft);
            UI.Size(tip, 300, 70);
        }

        static System.Collections.IEnumerator Capture(GameObject controls, CharacterData c)
        {
            controls.SetActive(false);
            bool tap = TapFX.Enabled;
            TapFX.Enabled = false;
            yield return new WaitForSecondsRealtime(0.5f); // let the tap ripple fade
            yield return new WaitForEndOfFrame();
            // read the finished frame (core API; avoids the optional ScreenCapture module)
            var all = ScreenFit.Area; int pw = Mathf.Max(1, Mathf.FloorToInt(all.width)), ph = Mathf.Max(1, Mathf.FloorToInt(all.height));   // the picture, not the wall beside it
            var tex = new Texture2D(pw, ph, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(Mathf.CeilToInt(all.x), Mathf.CeilToInt(all.y), pw, ph), 0, 0);
            tex.Apply();
            TapFX.Enabled = tap;
            if (controls != null) controls.SetActive(true);
            AudioManager.I.Sfx("coin");
            Haptics.Tick();
            string where = PhotoSaver.Save(tex, c.id);
            GameRoot.I.Toast(where == "gallery" ? "Photo saved to your gallery" : "Photo saved: " + where);
        }
    }

    /// <summary>Zoom and pan for the art viewer. Pinch (two fingers) or mouse wheel zooms; one finger drags.</summary>
    public class ZoomPan : MonoBehaviour, IDragHandler, IScrollHandler, IPointerClickHandler
    {
        public RectTransform target;
        public CanvasGroup chrome;
        public bool photoMode;
        const float MinZoom = 1f, MaxZoom = 3.5f;
        float zoom = 1f;
        float lastPinch = -1f;
        bool dragged;

        public void ResetView() { zoom = 1f; if (target != null) { target.localScale = Vector3.one; target.anchoredPosition = Vector2.zero; } }

        public void ToggleChrome()
        {
            if (chrome == null) return;
            bool show = chrome.alpha < 0.5f;
            chrome.alpha = show ? 1f : 0f;
            chrome.blocksRaycasts = show;
        }

        public void OnDrag(PointerEventData e)
        {
            if (target == null || Input.touchCount > 1) return;
            dragged = true;
            var rt = (RectTransform)transform;
            Vector2 a, b;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, null, out a) &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position - e.delta, null, out b))
                Pan(a - b);
        }

        public void OnScroll(PointerEventData e) { SetZoom(zoom * (1f + e.scrollDelta.y * 0.12f)); }

        public void OnPointerClick(PointerEventData e)
        {
            if (dragged) { dragged = false; return; }
            if (photoMode) { if (e.clickCount >= 2) SetZoom(zoom > 1.2f ? 1f : 2.2f); return; }
            if (e.clickCount >= 2) { SetZoom(zoom > 1.2f ? 1f : 2.2f); ToggleChrome(); } // the first click of the pair already toggled
            else ToggleChrome();
        }

        void Update()
        {
            if (target == null) return;
            try
            {
                if (Input.touchCount == 2)
                {
                    var t0 = Input.GetTouch(0); var t1 = Input.GetTouch(1);
                    float d = (t0.position - t1.position).magnitude;
                    if (lastPinch > 0) SetZoom(zoom * d / lastPinch);
                    lastPinch = d;
                    dragged = true;
                }
                else lastPinch = -1f;
            }
            catch (System.InvalidOperationException) { enabled = false; }
        }

        void SetZoom(float z)
        {
            zoom = Mathf.Clamp(z, MinZoom, MaxZoom);
            target.localScale = Vector3.one * zoom;
            Pan(Vector2.zero);
        }

        void Pan(Vector2 delta)
        {
            var area = ((RectTransform)transform).rect.size;
            var size = target.rect.size * zoom;
            var p = target.anchoredPosition + delta;
            float mx = Mathf.Max(0, (size.x - area.x) * 0.5f), my = Mathf.Max(0, (size.y - area.y) * 0.5f);
            if (zoom <= 1.001f) { mx = 0; my = 0; }
            p.x = Mathf.Clamp(p.x, -mx - 200, mx + 200);
            p.y = Mathf.Clamp(p.y, -my - 200, my + 200);
            if (zoom <= 1.001f) p = Vector2.zero;
            target.anchoredPosition = p;
        }
    }
}
