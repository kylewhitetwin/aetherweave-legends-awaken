using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Visual novel player for hero episodes and stage cutscenes.
    /// The cast stands on a stage above the Sun Temple text box (Resources/UI/VN): they walk, run or leap in when they
    /// first speak, show their feelings, and leave when they are done or the scene ends. Lines can direct this by hand
    /// (StoryLine enter, exit, side, at, react; Stage lines move people without a line).</summary>
    public class StoryPlayer
    {
        // the text box art is laid out from the approved 1600-wide mockup; K scales it to the 1920 canvas
        const float K = 1.2f;
        const float BoxH = 302f * K;
        // the top of the box's gold fret band: the stage stands on it
        const float BandTop = (302f - 42f) * K;
        const float BustH = 640f, CardH = 720f;
        // the share of a full-body picture shown on stage, from the top: head to waist (plus what hides behind the band)
        const float UpperShare = 0.6f;
        static readonly Color Bone = new Color32(242, 230, 216, 255);
        static readonly Color NarrationInk = new Color32(224, 212, 238, 255);

        RectTransform root, box, choiceBox, top, stage, sideRow, indicator, plate;
        Image bg, picture, curtain, emblemL, emblemR, plateImage;
        Sprite plateFull, platePlain;
        RawImage portrait;
        Text nameText, bodyText;
        StoryScene scene;
        Action onFinish;
        CharacterData owner;
        int episode;
        Coroutine routine;
        bool advance, skipping, finished;
        Button skipBtn;
        int choice = -1;
        MusicTrack previous;
        AudioClip previousClip;
        float quake;
        // the full-screen story picture (null: none up), and how long it has been drifting
        CanvasGroup pictureFade;
        float pictureT;
        float pictureLift;   // how far this picture slides up while the text box is open (0: it doesn't)
        // the log of lines shown so far, and whether the text box is hidden (tap the screen to bring it back)
        readonly List<string> log = new List<string>();
        bool hidden;

        public bool IsOpen { get { return root != null; } }

        /// <summary>What a Hearth scene adds to the campaign's layout (owner, 26 Dec: the same look, "a portrait section on both sides
        /// so that pairing conversations can feel more direct"). Null for the campaign and hero episodes.</summary>
        public class Talk
        {
            /// <summary>Per line: the answer it follows (0: always).</summary>
            public readonly List<int> branches = new List<int>();
            /// <summary>Lines said by someone who isn't seen yet (Tochin under the nets).</summary>
            public readonly HashSet<StoryLine> unseen = new HashSet<StoryLine>();
            /// <summary>Two portraits: right's on the right, whoever else talks on the left.</summary>
            public bool two;
            public CharacterData right;
            public Color light = Color.white;
            /// <summary>The face of someone who isn't a hero.</summary>
            public Func<StoryLine, Sprite> face;
            /// <summary>How tall a hero stands beside the other (1: the taller).</summary>
            public Func<CharacterData, float> size;
            /// <summary>An answer was picked (1 or 2).</summary>
            public Action<int> picked;
        }

        Talk talk;
        int branch;
        RawImage portraitR;
        int bodySize;
        Transform ownModal;
        /// <summary>True when the last scene ran to its end (not closed part way).</summary>
        public bool Watched { get; private set; }

        /// <summary>Plays a Hearth scene. label goes over its title.</summary>
        public void PlayTalk(StoryScene s, Talk t, string label, Action onDone)
        {
            Play(s, onDone, -1, null, label, t);
        }

        static Sprite Vn(string name) { return Resources.Load<Sprite>("UI/VN/" + name); }

        public void Play(StoryScene s, Action onDone, int episodeIndex, CharacterData episodeOwner, string label = null, Talk hearth = null)
        {
            if (s == null) { if (onDone != null) onDone(); return; }
            Close(false);
            scene = s; onFinish = onDone; episode = episodeIndex; owner = episodeOwner; summaryShown = false;
            log.Clear(); hidden = false; talk = hearth; branch = 0; Watched = false; portraitR = null;
            previous = AudioManager.I.CurrentTrack; previousClip = AudioManager.I.CurrentClip;
            if (s.music != MusicTrack.None) AudioManager.I.PlayMusic(s.music);
            AudioManager.I.Sfx("page");
            Build(label);
            routine = GameRoot.I.StartCoroutine(Run(label));
        }

        /// <summary>A plain layer over the whole screen, camera hole and all. Taps go through it.</summary>
        static Image Edge(Transform parent, Color c, string name)
        {
            var i = CoverScreen.On(UI.Image(parent, c, UI.White, name));
            i.raycastTarget = false;
            return i;
        }

        /// <summary>The strip beside the camera hole: people walk out past it, not just out of the safe area.</summary>
        static float HoleStrip { get { var e = ScreenFit.Insets; return Mathf.Max(e.x, e.z); } }

        void Build(string label)
        {
            root = GameRoot.I.Overlay("Story");
            // the scene reaches the real edge of the screen, past the camera hole, on black: nothing behind it (a battlefield, the
            // map) shows in the strip there (Kyle, 27 Dec). The cast, the text and the buttons stay in the safe area.
            var ground = Edge(root, Color.black, "Ground");
            bg = UI.Cover(ground.transform, scene.background != null ? scene.background : Game.DB.Background("ruins"), talk != null ? talk.light : Color.white);
            var shade = Edge(root, Color.white, "Shade");
            var sg = shade.gameObject.AddComponent<UIGradient>(); sg.top = new Color(0, 0, 0, 0); sg.bottom = new Color(0.026f, 0.022f, 0.018f, 0.55f);
            UI.Hit(root, Advance);
            // the cast stands here, between the scene and the text box
            stage = UI.Fill(UI.Node("Stage", root));
            // a full-screen story picture covers the place and the cast, under the curtain and the text box
            // (its own frame reaches the screen's edge; the picture slides up inside it)
            picture = UI.Cover(CoverScreen.On(UI.Node("PictureFrame", root)), null, Color.white);
            pictureFade = picture.transform.parent.gameObject.AddComponent<CanvasGroup>();
            pictureFade.alpha = 0f; pictureFade.blocksRaycasts = false; pictureFade.interactable = false;
            pictureFade.gameObject.SetActive(false);
            // a black curtain for scene cuts
            curtain = Edge(root, new Color(0, 0, 0, 0), "Curtain");
            BuildBox();

            choiceBox = UI.Node("Choices", root);
            UI.Place(choiceBox, new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040, 360));
            UI.VLayout(choiceBox, 16, 0, TextAnchor.MiddleCenter);

            top = UI.Node("Top", root);
            top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.pivot = new Vector2(0.5f, 1);
            top.sizeDelta = new Vector2(-48, 100); top.anchoredPosition = new Vector2(0, -20);
            UI.HLayout(top, 12, 0, TextAnchor.MiddleLeft);
            // the stage plaque, led by a sun medallion
            var sun = Relic.Sun(top, 64, 4f);
            UI.Size(sun, 64, 64);
            // a label that just repeats the title (tutorial scenes) shows once
            string lead = label ?? (owner != null ? owner.displayName + " · Episode " + (episode + 1) : "Story");
            var tag = UI.Tag(top, lead == scene.title ? scene.title : lead + "  ·  " + scene.title);
            tag.fontSize = UI.PhoneSize(22); tag.color = UI.Parchment;
            UI.Size(tag.transform.parent.GetComponent<Image>(), Mathf.Max(220, tag.text.Length * 12 + 48), 50);
            var spacer = UI.Node("Spacer", top); UI.Size(spacer, -1, -1, 1);
            // Skip is a toggle: pressed (gold) while it fast-forwards, tap again to stop. Choices and the name box still wait.
            skipBtn = UI.Button(top, "Skip", () => SetSkip(!skipping), BtnStyle.Dark, 30);
            UI.Size(skipBtn, 190, 100);
            UI.Size(UI.Button(top, "Close", () => Close(true), BtnStyle.Dark, 30), 190, 100);
        }

        /// <summary>The Sun Temple text box (mockup V7): full width, the speaker's face in the gold frame on the left,
        /// a red nameplate with their element at both ends, bone text, and Log / Hide text chips above the top edge.</summary>
        void BuildBox()
        {
            var boxArt = Vn("vn_dialogue_box");
            var boxImg = UI.Image(root, boxArt != null ? Color.white : new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.96f), boxArt, "Dialogue");
            if (boxArt != null) { boxImg.type = Image.Type.Sliced; boxImg.pixelsPerUnitMultiplier = 1f / K; }
            box = boxImg.rectTransform;
            box.anchorMin = new Vector2(0, 0); box.anchorMax = new Vector2(1, 0); box.pivot = new Vector2(0.5f, 0);
            box.sizeDelta = new Vector2(0, BoxH); box.anchoredPosition = Vector2.zero;
            UI.Click(boxImg, Advance, false);

            // the speaker's face, under the stepped gold frame
            portrait = PortraitFrame(false);
            if (talk != null && talk.two) { portraitR = PortraitFrame(true); portrait.enabled = portraitR.enabled = false; }

            // the red nameplate, an element emblem at each end (the right one mirrored)
            var plateArt = Vn("vn_nameplate");
            var plateImg = UI.Image(box, plateArt != null ? Color.white : UI.BannerRed, plateArt, "Nameplate");
            plateImage = plateImg; plateFull = plateArt; platePlain = Vn("vn_nameplate_plain");   // the plain one: no emblem mounts (owner, 20 Dec)
            plate = plateImg.rectTransform;
            UI.Place(plate, new Vector2(0, 1), new Vector2(0, 1), new Vector2(98 * K, 2 * K), new Vector2(376 * K, 86 * K));
            emblemL = UI.Image(plate, Color.white, null, "EmblemL"); emblemL.preserveAspect = true;
            UI.Place(emblemL.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(50 * K, -45 * K), new Vector2(80 * K, 80 * K));
            emblemR = UI.Image(plate, Color.white, null, "EmblemR"); emblemR.preserveAspect = true;
            UI.Place(emblemR.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(324 * K, -45 * K), new Vector2(80 * K, 80 * K));
            emblemR.rectTransform.localScale = new Vector3(-1, 1, 1);
            nameText = UI.Text(plate, "", 40, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(nameText.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(188 * K, -45 * K), new Vector2(186 * K, 56 * K));
            nameText.resizeTextForBestFit = true; nameText.resizeTextMinSize = 18; nameText.resizeTextMaxSize = 40;
            var ns = nameText.gameObject.AddComponent<Shadow>(); ns.effectColor = new Color(0.1f, 0.02f, 0.01f, 0.8f); ns.effectDistance = new Vector2(2, -2);

            // the spoken text, on the obsidian relief
            bodyText = UI.Text(box, "", 32, Bone, TextAnchor.UpperLeft);
            bodySize = bodyText.fontSize;
            UI.Fill(bodyText.rectTransform, 408 * K, 126 * K, 210 * K, 22 * K);

            // the gold double chevron: the line is done, tap for the next
            indicator = UI.Node("Advance", box);
            UI.Place(indicator, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-417 * K, 50 * K), new Vector2(70, 70));
            var chevArt = Vn("vn_advance_chevron") ?? UI.CtlAdvance;
            var chev = UI.Image(indicator, chevArt != null ? Color.white : UI.GoldBright, chevArt ?? UI.Triangle, "Chevron");
            chev.preserveAspect = true;
            UI.Fill(chev.rectTransform);
            if (chevArt == null) chev.rectTransform.localEulerAngles = new Vector3(0, 0, -90);

            // Log and Hide text sit just above the box's top edge, as stone chips (in the middle when a nameplate can be on either side)
            sideRow = UI.Node("SideRow", box);
            if (portraitR != null)
            {
                UI.Fill(bodyText.rectTransform, 408 * K, 126 * K, 446 * K, 22 * K);
                UI.Place(sideRow, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 15 * K + ChipH - 56 * K), new Vector2(900, ChipH));
            }
            else UI.Place(sideRow, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-207 * K, 15 * K + ChipH - 56 * K), new Vector2(900, ChipH));
            UI.HLayout(sideRow, 18 * K, 0, portraitR != null ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight);
            // owner, 21 Dec: Auto (lines move on by themselves) and the text speed, both remembered
            autoChip = Chip("Auto", 94 * K, () => { Settings.StoryAuto = !Settings.StoryAuto; PaintAuto(); if (Settings.StoryAuto && indicator.gameObject.activeSelf) autoWait = 0.4f; });
            PaintAuto();
            speedChip = Chip("Text: " + Settings.StorySpeedName(Settings.StorySpeed), 170 * K, () => { Settings.StorySpeed = (Settings.StorySpeed + 1) % 4; speedChip.text = ("Text: " + Settings.StorySpeedName(Settings.StorySpeed)).ToUpperInvariant(); });
            Chip("Log", 94 * K, ShowLog);
            Chip("Hide text", 140 * K, () => SetHidden(true));
        }

        /// <summary>A face under the stepped gold frame, at the left end of the box, or mirrored at the right.</summary>
        RawImage PortraitFrame(bool right)
        {
            var holder = UI.Node(right ? "PortraitRight" : "Portrait", box);
            var corner = new Vector2(right ? 1 : 0, 1);
            UI.Place(holder, corner, corner, new Vector2((right ? -184 : 184) * K, -86 * K), new Vector2(200 * K, 194 * K));
            var well = UI.Fill(UI.Node("Well", holder), 19 * K, 19 * K, 20 * K, 18 * K);
            well.gameObject.AddComponent<RectMask2D>();
            var face = UI.Fill(UI.Node("Face", well)).gameObject.AddComponent<RawImage>();
            face.raycastTarget = false;
            var frameArt = Vn("vn_portrait_frame");
            if (frameArt != null) UI.Fill(UI.Image(holder, Color.white, frameArt, "Frame").rectTransform);
            else UI.Outline(UI.Image(holder, new Color(0, 0, 0, 0), UI.White, "Frame"), UI.Gold, 3);
            return face;
        }

        /// <summary>Two portraits: the speaker's face and nameplate on his side, in the light; the other one stays, dimmed, with
        /// the look he last had.</summary>
        void ShowPortraits(StoryLine line, Sprite face, bool cutout, bool narration)
        {
            bool right = !narration && line.speaker != null && line.speaker == talk.right;
            if (!narration) SetPortrait(right ? portraitR : portrait, face, cutout);
            Color lit = Color.white, quiet = new Color(0.45f, 0.44f, 0.47f, 1f), half = new Color(0.72f, 0.7f, 0.74f, 1f);
            portrait.color = narration ? half : right ? quiet : lit;
            portraitR.color = narration ? half : right ? lit : quiet;
            var corner = new Vector2(right ? 1 : 0, 1);
            UI.Place(plate, corner, corner, new Vector2((right ? -98 : 98) * K, 2 * K), new Vector2(376 * K, 86 * K));
        }

        Text autoChip, speedChip;
        float autoWait = -1f;
        void PaintAuto() { if (autoChip != null) autoChip.color = Settings.StoryAuto ? UI.GoldBright : Bone; }

        /// <summary>The chips over the text box: thumb-tall (27 Dec), growing up from the box's edge.</summary>
        const float ChipH = 88f;

        Text Chip(string label, float width, Action onClick)
        {
            var art = Vn("vn_chip");
            var img = UI.Image(sideRow, art != null ? Color.white : UI.Obsidian, art, label);
            if (art != null) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f / K; }
            UI.Size(img, width * 1.45f, ChipH);
            var t = UI.Text(img.transform, label.ToUpperInvariant(), 24, Bone, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Fill(t.rectTransform, 10, 4, 10, 4);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 14; t.resizeTextMaxSize = 27;
            UI.Click(img, onClick);
            return t;
        }

        IEnumerator Run(string label)
        {
            box.gameObject.SetActive(false);
            var card = UI.Fill(UI.Node("TitleCard", root));
            Edge(card, new Color(0.026f, 0.022f, 0.018f, 0.6f), "Back");
            string cardLead = label != null && label != scene.title ? label : (episode >= 0 ? "EPISODE " + (episode + 1) : "STORY");
            var head = UI.Text(card.transform, cardLead.ToUpperInvariant(), 28, UI.Gold, TextAnchor.MiddleCenter, true);
            UI.Place(head.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(1400, 40));
            var t = UI.Text(card.transform, scene.title, 84, Color.white, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 120));
            var hint = UI.Text(card.transform, "Tap to begin", 24, UI.Mute, TextAnchor.MiddleCenter);
            UI.Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(800, 40));
            advance = false;
            float w = 0;
            while (!advance && w < 2.6f) { w += Time.unscaledDeltaTime; yield return null; }
            UnityEngine.Object.Destroy(card.gameObject);
            box.gameObject.SetActive(!hidden);

            var labels = new Dictionary<string, int>();
            sayings.Clear(); lineNo = 0; seen.Clear();
            for (int i = 0; i < scene.lines.Count; i++)
            {
                var l = scene.lines[i];
                if (l.kind == StoryLineKind.Label && !string.IsNullOrEmpty(l.label)) labels[l.label] = i;
                // when each character speaks: whoever has said his last, or waits longest, makes room on a full stage
                if (l.kind == StoryLineKind.Say || l.kind == StoryLineKind.Choice || l.kind == StoryLineKind.Name)
                {
                    string key = CastKey(l);
                    if (key != null)
                    {
                        List<int> at;
                        if (!sayings.TryGetValue(key, out at)) sayings[key] = at = new List<int>();
                        at.Add(i);
                    }
                }
            }

            int guard = 0;
            for (int i = 0; i < scene.lines.Count && guard < 2000; i++, guard++)
            {
                var line = scene.lines[i];
                lineNo = i;
                if (talk != null && talk.branches[i] != 0 && talk.branches[i] != branch) continue;   // follows the answer you didn't pick
                switch (line.kind)
                {
                    case StoryLineKind.Say:
                    case StoryLineKind.Narrate:
                        yield return Show(line, line.text, line.kind == StoryLineKind.Narrate);
                        AfterLine(line);
                        break;
                    case StoryLineKind.Background:
                        if (line.background != null) yield return Cut(line.background, i == 0);
                        break;
                    case StoryLineKind.Picture:
                        if (string.IsNullOrEmpty(line.label)) yield return HidePicture();
                        else yield return ShowPicture(line.label, string.Equals(line.at, "up", StringComparison.OrdinalIgnoreCase) ? PictureLift : string.Equals(line.at, "nudge", StringComparison.OrdinalIgnoreCase) ? PictureNudge : 0f);
                        break;
                    case StoryLineKind.Sfx:
                        if (line.sfx != null) AudioManager.I.PlayClip(line.sfx);
                        break;
                    case StoryLineKind.Stage:
                        if (CastKey(line) == null && string.Equals(line.react, "card", StringComparison.OrdinalIgnoreCase)) { yield return TitleCard(line.text); break; }
                        yield return Direct(line);
                        break;
                    case StoryLineKind.Jump:
                        int target;
                        if (!string.IsNullOrEmpty(line.label) && labels.TryGetValue(line.label, out target)) i = target;
                        break;
                    case StoryLineKind.End:
                        i = scene.lines.Count;
                        break;
                    case StoryLineKind.Name:
                        // the player names themselves: the name becomes the account name ({name} in later lines)
                        if (!string.IsNullOrEmpty(line.text)) yield return Show(line, line.text, false);
                        yield return AskName();
                        break;
                    case StoryLineKind.Choice:
                        if (!string.IsNullOrEmpty(line.text)) yield return Show(line, line.text, talk != null && CastKey(line) == null);
                        yield return Choose(line);
                        if (talk != null && choice >= 0) { branch = choice + 1; if (talk.picked != null) talk.picked(branch); }
                        if (choice >= 0 && choice < line.choices.Count)
                        {
                            var ch = line.choices[choice];
                            if (!string.IsNullOrEmpty(ch.reply)) yield return Show(line, ch.reply, false);
                            int jt;
                            if (!string.IsNullOrEmpty(ch.jumpLabel) && labels.TryGetValue(ch.jumpLabel, out jt)) i = jt;
                        }
                        break;
                }
                if (!IsOpen) yield break;
            }
            yield return Finish();
        }

        /// <summary>A title card on black (a Stage line with react "card"; Chapter XI's end of Act 1): one row per line of its
        /// text, a row in capitals large and gold, the rest white. Waits for a tap (a moment while skipping).</summary>
        IEnumerator TitleCard(string text)
        {
            if (string.IsNullOrEmpty(text)) yield break;
            bool boxOn = box.gameObject.activeSelf;
            box.gameObject.SetActive(false);
            var card = UI.Fill(UI.Node("TitleCardLine", root));
            Edge(card, Color.black, "Back");
            var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0f; cg.blocksRaycasts = false;
            var rows = UI.Node("Rows", card.transform);
            UI.Place(rows, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 700));
            UI.VLayout(rows, 26, 0, TextAnchor.MiddleCenter);
            foreach (var raw in text.Split('\n'))
            {
                string row = raw.Trim();
                if (row.Length == 0) continue;
                bool big = row == row.ToUpperInvariant() && row.ToLowerInvariant() != row;   // all capitals: the title itself
                var t = UI.Text(rows, Personal(row), big ? 72 : 34, big ? UI.Gold : (Color)Bone, TextAnchor.MiddleCenter, true, big ? FontStyle.Bold : FontStyle.Italic);
                UI.Size(t, 1600, big ? 100 : 52);
            }
            var hint = UI.Text(card.transform, "Tap to continue", 24, UI.Mute, TextAnchor.MiddleCenter);
            UI.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(800, 40));
            for (float f = 0; f < 0.8f && IsOpen && !skipping; f += Time.unscaledDeltaTime) { cg.alpha = f / 0.8f; yield return null; }
            cg.alpha = 1f;
            advance = false;
            float w = 0;
            while (IsOpen && (skipping ? w < 1f : (!advance || w < 0.5f))) { if (w < 0.5f) advance = false; w += Time.unscaledDeltaTime; yield return null; }
            UnityEngine.Object.Destroy(card.gameObject);
            if (IsOpen) box.gameObject.SetActive(boxOn && !hidden);
        }

        const float PictureIn = 0.6f, PictureOut = 0.45f, PictureBeat = 2.4f, PictureLift = 130f, PictureNudge = 45f;

        /// <summary>A full-screen story picture: it fades in with the words away for a moment (a tap brings them back early), then
        /// stays behind the text box and drifts closer, until a Picture line with no name, a scene cut or the end. A picture that
        /// isn't in the project yet is skipped, and the scene plays as before.</summary>
        IEnumerator ShowPicture(string name, float lift)
        {
            var req = Resources.LoadAsync<Sprite>("Story/Pictures/" + name);
            while (!req.isDone) { if (!IsOpen) yield break; yield return null; }
            var s = req.asset as Sprite;
            if (!IsOpen || s == null) yield break;
            if (pictureFade.gameObject.activeSelf && picture.sprite != s) yield return HidePicture();
            if (!IsOpen) yield break;
            picture.sprite = s;
            picture.GetComponent<AspectRatioFitter>().aspectRatio = s.rect.width / s.rect.height;
            picture.rectTransform.localScale = Vector3.one;
            pictureT = 0f; pictureLift = lift;
            ((RectTransform)pictureFade.transform).anchoredPosition = Vector2.zero;
            pictureFade.gameObject.SetActive(true);
            if (skipping) { pictureFade.alpha = 1f; yield break; }
            indicator.gameObject.SetActive(false);
            box.gameObject.SetActive(false); top.gameObject.SetActive(false);
            for (float t = 0; t < PictureIn && IsOpen; t += Time.unscaledDeltaTime) { pictureFade.alpha = Mathf.SmoothStep(0f, 1f, t / PictureIn); yield return null; }
            if (!IsOpen) yield break;
            pictureFade.alpha = 1f;
            advance = false;
            for (float t = 0; t < PictureBeat && IsOpen && !advance && !skipping; t += Time.unscaledDeltaTime) yield return null;
            if (!IsOpen) yield break;
            advance = false;
            box.gameObject.SetActive(!hidden); top.gameObject.SetActive(!hidden);
        }

        IEnumerator HidePicture()
        {
            if (pictureFade == null || !pictureFade.gameObject.activeSelf) yield break;
            for (float t = 0; t < PictureOut && IsOpen && !skipping; t += Time.unscaledDeltaTime) { pictureFade.alpha = 1f - Mathf.SmoothStep(0f, 1f, t / PictureOut); yield return null; }
            if (IsOpen) DropPicture();
        }

        /// <summary>Puts the picture away at once and lets go of its art (each is a few megabytes).</summary>
        void DropPicture()
        {
            if (pictureFade == null || !pictureFade.gameObject.activeSelf) return;
            var s = picture.sprite;
            picture.sprite = null;
            pictureFade.alpha = 0f;
            pictureFade.gameObject.SetActive(false);
            if (s != null) Resources.UnloadAsset(s.texture);
        }

        void SetBackground(Sprite s)
        {
            bg.sprite = s;
            var f = bg.GetComponent<AspectRatioFitter>();
            if (f != null) f.aspectRatio = s.rect.width / s.rect.height;
        }

        /// <summary>A scene cut: fade to black, clear the stage, new place, fade back in.</summary>
        IEnumerator Cut(Sprite s, bool first)
        {
            if (first || skipping || (cast.Count == 0 && bg.sprite == s && !pictureFade.gameObject.activeSelf)) { ClearStage(); DropPicture(); SetBackground(s); yield break; }
            yield return Curtain(0f, 1f, 0.28f);
            ClearStage();
            DropPicture();
            SetBackground(s);
            yield return Curtain(1f, 0f, 0.34f);
        }

        IEnumerator Curtain(float from, float to, float seconds)
        {
            for (float t = 0; t < seconds && IsOpen; t += Time.unscaledDeltaTime)
            {
                curtain.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            if (IsOpen) curtain.color = new Color(0, 0, 0, to);
        }

        /// <summary>Puts the player's name into a line written with {name}.</summary>
        static string Personal(string text)
        {
            if (string.IsNullOrEmpty(text) || !text.Contains("{name}")) return text;
            string n = Game.Save != null && !string.IsNullOrEmpty(Game.Save.playerName) ? Game.Save.playerName : "Weaver";
            return text.Replace("{name}", n);
        }

        IEnumerator Show(StoryLine line, string text, bool narration)
        {
            text = Personal(text);
            string speaker = "";
            Sprite face = null;
            bool faceCutout = false;
            float pitch = 1f;
            Actor actor = null;
            if (!narration)
            {
                if (line.speaker != null)
                {
                    int cos = Mathf.Max(0, line.costume);   // story scenes show his default outfit unless the line names a costume
                    speaker = line.speaker.ShortName;
                    // the base outfit uses the expression busts; a costume keeps its own portrait
                    face = cos <= 0 ? line.speaker.Expression(line.emotion) : null;
                    faceCutout = face != null;
                    if (face == null) face = line.speaker.GetPortrait(cos);
                    pitch = line.speaker.voicePitch;
                }
                else if (line.enemySpeaker != null)
                {
                    var en = line.enemySpeaker;
                    speaker = en.displayName; face = en.portrait;
                    pitch = en.bossHero != null ? en.bossHero.voicePitch * 0.85f : 0.7f;
                }
                if (!string.IsNullOrEmpty(line.speakerNameOverride)) speaker = line.speakerNameOverride;
                // a named speaker who is not a hero or monster (Itzel, Huemac...) shows only if their art is in Resources/Story/Cast
                if (line.speaker == null && line.enemySpeaker == null && !string.IsNullOrEmpty(speaker))
                {
                    face = NpcArt(NpcKey(speaker), line.emotion, false);
                    faceCutout = face != null;
                    if (face == null && talk != null && talk.face != null) { face = talk.face(line); faceCutout = face != null; }
                }
                if (talk == null || !talk.unseen.Contains(line)) actor = Bring(line, speaker);
            }
            Spotlight(actor, narration);
            if (portraitR != null) ShowPortraits(line, face, faceCutout, narration);
            else SetPortrait(portrait, face, faceCutout);
            plate.gameObject.SetActive(!string.IsNullOrEmpty(speaker));
            nameText.text = PlateName(speaker.ToUpperInvariant());
            bool twoLines = nameText.text.IndexOf('\n') >= 0;   // best fit only watches the width, so two lines get smaller letters to stay on the plate
            nameText.resizeTextMaxSize = twoLines ? 26 : 40; nameText.lineSpacing = twoLines ? 0.8f : 1f;
            // the speaker's element on both ends of the nameplate (named people without one get the plain nameplate, no mounts)
            bool hasEl = !narration && (line.speaker != null || line.enemySpeaker != null);
            var el = line.speaker != null ? line.speaker.element : line.enemySpeaker != null ? line.enemySpeaker.element : Element.Ember;
            var es = hasEl ? Vn("vn_emblem_" + el.ToString().ToLowerInvariant()) : null;
            if (es == null && hasEl && Game.DB != null) es = Game.DB.ElementIcon(el);
            emblemL.sprite = es; emblemR.sprite = es;
            emblemL.enabled = emblemR.enabled = es != null;
            nameText.rectTransform.sizeDelta = new Vector2((es != null ? 186 : 300) * K, 56 * K);   // no emblems: the name has the whole plate
            // someone without an element: the plain nameplate, without the two black diamond mounts
            if (plateFull != null && platePlain != null) plateImage.sprite = es != null ? plateFull : platePlain;
            UI.SetFontStyle(bodyText, false, narration ? FontStyle.Italic : FontStyle.Normal);
            bodyText.color = narration ? NarrationInk : Bone;
            if (portraitR != null) bodyText.fontSize = text.Length > 180 ? Mathf.RoundToInt(bodySize * 0.86f) : bodySize;   // the longest lines, beside two portraits
            indicator.gameObject.SetActive(false);
            advance = false;
            if (skipping) SnapStage();
            // heroes (and bosses based on them) babble in their own voice; monsters keep the text blip
            CharacterData voiced = null; float voiceMul = 1f;
            if (!narration && line.speaker != null) voiced = line.speaker;
            else if (!narration && line.enemySpeaker != null && line.enemySpeaker.bossHero != null) { voiced = line.enemySpeaker.bossHero; voiceMul = 0.85f; }
            // story and bond scenes have no recordings (owner, 20 Dec): a hero speaks only when the line is one of his
            // recorded tap lines or greetings; everyone else, townsfolk included, gets the text blips
            bool babble = voiced != null && !skipping && Voice.Speak(voiced, text, VoiceMood.Talk, voiceMul);
            if (!skipping)
            {
                for (int i = 1; i <= text.Length; i++)
                {
                    if (advance || skipping || !IsOpen) break;
                    bodyText.text = text.Substring(0, i);
                    if (Settings.StorySpeed >= 3) break;   // Instant
                    if (Voice.SpeechSounds && !narration && !babble && i % 3 == 0) AudioManager.I.Sfx("blip", pitch);
                    yield return new WaitForSecondsRealtime(Settings.StorySpeed == 0 ? 0.04f : Settings.StorySpeed == 2 ? 0.01f : 0.024f);
                }
            }
            if (!IsOpen) yield break;
            bodyText.text = text;
            indicator.gameObject.SetActive(true);
            if (log.Count == 0 || log[log.Count - 1] != LogLine(speaker, text, narration)) log.Add(LogLine(speaker, text, narration));
            advance = false;
            if (skipping) { yield return new WaitForSecondsRealtime(0.06f); yield break; }
            // Auto: a reading pause that grows with the line (and waits for a voiced line to finish)
            autoWait = 1.1f + text.Length * 0.035f * (Settings.StorySpeed == 0 ? 1.3f : Settings.StorySpeed >= 2 ? 0.75f : 1f);
            while (!advance && IsOpen)
            {
                if (Settings.StoryAuto && !hidden && !Voice.Speaking) { autoWait -= Time.unscaledDeltaTime; if (autoWait <= 0f) break; }
                yield return null;
            }
            advance = false;
        }

        /// <summary>The face in the text box: busts show head and shoulders (the top of the picture), square art whole.</summary>
        /// <summary>A name for the nameplate: on one line, or split in two near the middle when it's long ("The Girl from / the West Gate").
        /// The no-break spaces make best fit shrink the letters instead of wrapping the name out of the plate.</summary>
        internal static string PlateName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            int cut = -1;
            if (name.Length > 16)
                for (int i = 1; i < name.Length - 1; i++)
                    if (name[i] == ' ' && (cut < 0 || Mathf.Abs(2 * i - name.Length) < Mathf.Abs(2 * cut - name.Length))) cut = i;
            if (cut > 0) name = name.Substring(0, cut) + "\n" + name.Substring(cut + 1);
            return name.Replace(' ', '\u00A0');
        }

        static void SetPortrait(RawImage portrait, Sprite s, bool cutout)
        {
            portrait.enabled = s != null;
            if (s == null) return;
            portrait.texture = s.texture;
            var tr = s.textureRect;
            float tw = s.texture.width, th = s.texture.height;
            if (cutout && tr.height > tr.width)
            {
                float side = tr.width;
                portrait.uvRect = new Rect(tr.x / tw, (tr.y + tr.height - side) / th, side / tw, side / th);
            }
            else portrait.uvRect = new Rect(tr.x / tw, tr.y / th, tr.width / tw, tr.height / th);
        }

        IEnumerator Choose(StoryLine line)
        {
            choice = -1;
            UI.Clear(choiceBox);
            AudioManager.I.Sfx("choice");
            for (int i = 0; i < line.choices.Count; i++)
            {
                int k = i;
                string label = Personal(line.choices[i].text);
                var b = UI.Button(choiceBox, label, () => { choice = k; log.Add("<color=#ffc54a>› " + label + "</color>"); AudioManager.I.Sfx("heart"); }, BtnStyle.Dark, 34);
                UI.Size(b, 1040, 104);
            }
            while (choice < 0 && IsOpen) yield return null;
            if (IsOpen) UI.Clear(choiceBox);
        }

        /// <summary>A name box over the scene. Empty or cancelled keeps "Weaver".</summary>
        IEnumerator AskName()
        {
            UI.Clear(choiceBox);
            AudioManager.I.Sfx("choice");
            var panel = UI.Panel(choiceBox, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.96f));
            UI.Outline(panel, UI.Gold, 2);
            UI.Size(panel, 900, 292);
            UI.VLayout(panel, 14, 24, TextAnchor.MiddleCenter);
            var head = UI.Text(panel.transform, "Your name", 26, UI.Gold, TextAnchor.MiddleCenter, true);
            UI.Size(head, -1, 36);
            string start = Game.Save != null && Game.Save.playerName != "Weaver" ? Game.Save.playerName : "";
            var field = AccountScreen.TextField(panel.transform, start, "Weaver", 16);
            bool done = false;
            UI.Size(UI.Button(panel.transform, "That's me", () => done = true, BtnStyle.Gold, 30), 300, 100);
            while (!done && IsOpen) yield return null;
            if (!IsOpen) yield break;
            string n = field.text != null ? field.text.Trim() : "";
            if (n.Length == 0) n = "Weaver";
            Game.Save.playerName = n;
            Game.Commit();
            log.Add("<color=#ffc54a>› " + n + "</color>");
            AudioManager.I.Sfx("heart");
            UI.Clear(choiceBox);
        }

        IEnumerator Finish()
        {
            finished = true; Watched = true;
            // the scene is over: everyone still on stage fades out together
            if (CountOnStage() > 0 && !skipping)
            {
                indicator.gameObject.SetActive(false);
                foreach (var a in cast.ToArray()) if (!a.leaving) Exit(a, "fade", null);
                for (float t = 0; t < 0.8f && IsOpen && cast.Count > 0; t += Time.unscaledDeltaTime) yield return null;
            }
            bool rewarded = false;
            if (owner != null && episode >= 0)
            {
                string key = Game.EpisodeKey(owner, episode);
                if (!Game.Save.readStories.Contains(key))
                {
                    Game.Save.readStories.Add(key);
                    Game.Save.gems += Game.DB.storyFirstReadGems;
                    if (Game.AddBond(owner.id, Game.DB.storyBondReward)) GameRoot.I.Toast(owner.displayName + ": bond rose to " + Game.Owned(owner.id).bond);
                    Game.Commit();
                    AudioManager.I.Sfx("coin");
                    rewarded = true;
                }
                Keepsakes.Tell(owner);
                box.gameObject.SetActive(false);
                top.gameObject.SetActive(false);
                var dim = UI.Image(root, new Color(0.026f, 0.022f, 0.018f, 0.6f), UI.White, "Dim");
                UI.Fill(dim.rectTransform); dim.raycastTarget = true;
                var p = UI.Panel(root);
                UI.Place(p.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 380));
                UI.VLayout(p, 12, 36, TextAnchor.MiddleCenter);
                var h1 = UI.Text(p.transform, "EPISODE " + (episode + 1) + " COMPLETE", 24, UI.Gold, TextAnchor.MiddleCenter, true); UI.Size(h1, -1, 34);
                var h2 = UI.Text(p.transform, scene.title, 48, Color.white, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Size(h2, -1, 64);
                var r = UI.Text(p.transform, rewarded ? "+" + Game.DB.storyFirstReadGems + " Aether Gems   ·   <color=#ff6a8a>+" + Game.DB.storyBondReward + " bond</color>" : "Replayed", 28, UI.Ink, TextAnchor.MiddleCenter); UI.Size(r, -1, 44);
                bool done = false;
                UI.Size(UI.Button(p.transform, "Continue", () => done = true, BtnStyle.Gold, 30), 300, 100);
                while (!done && IsOpen) yield return null;
            }
            Close(true);
        }

        bool summaryShown;
        void SetSkip(bool on)
        {
            // owner, 21 Dec: a scene with a summary shows it before skipping, so nobody loses the thread
            if (on && !summaryShown && scene != null && !string.IsNullOrEmpty(scene.summary)) { summaryShown = true; ShowSkipSummary(); return; }
            skipping = on;
            if (on) { advance = true; SnapStage(); }
            UI.SetStyle(skipBtn, on ? BtnStyle.Gold : BtnStyle.Dark);
        }

        /// <summary>A tap on the scene: brings a hidden text box back, otherwise moves the story on.</summary>
        public void Advance()
        {
            if (hidden) { SetHidden(false); return; }
            advance = true;
        }

        static string LogLine(string speaker, string text, bool narration)
        {
            if (narration || string.IsNullOrEmpty(speaker)) return "<i><color=#e8dccb>" + text + "</color></i>";
            return "<b><color=#ffc54a>" + speaker + "</color></b>\n" + text;
        }

        /// <summary>Hides the text box, the top buttons and choices so the scene can be seen; any tap brings them back.</summary>
        void SetHidden(bool h)
        {
            if (root == null) return;
            hidden = h;
            box.gameObject.SetActive(!h && !finished);
            top.gameObject.SetActive(!h);
            choiceBox.gameObject.SetActive(!h);
            if (!h) AudioManager.I.Sfx("click");
        }

        /// <summary>Everything said so far in this scene, newest at the bottom.</summary>
        /// <summary>Skipping a scene with a summary: the summary first, then Skip or Keep reading.</summary>
        void ShowSkipSummary()
        {
            var m = GameRoot.I.Modal(1100); ownModal = m;
            GameRoot.ModalTitle(m, "Skip " + scene.title + "?");
            var t = UI.Text(m, scene.summary, 28, UI.Ink, TextAnchor.MiddleCenter);
            UI.Size(t, -1, 150);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Keep reading", GameRoot.I.CloseModal, BtnStyle.Dark, 26), 260, 64);
            UI.Size(UI.Button(row, "Skip", () => { GameRoot.I.CloseModal(); SetSkip(true); }, BtnStyle.Gold, 26), 220, 64);
        }

        void ShowLog()
        {
            var m = GameRoot.I.Modal(1300); ownModal = m;
            GameRoot.ModalTitle(m, "Log");
            var holder = UI.Node("Lines", m);
            UI.Size(holder, -1, 620);
            var content = UI.Scroll(holder, 14, 10);
            if (log.Count == 0)
            {
                var t = UI.Text(content, "Nothing yet.", 26, UI.Mute, TextAnchor.MiddleCenter);
                UI.Size(t, -1, 60);
            }
            foreach (var l in log)
            {
                var t = UI.Text(content, l, 26, UI.Ink, TextAnchor.UpperLeft);
                int lines = 1 + l.Length / 70 + (l.Contains("\n") ? 1 : 0);
                UI.Size(t, -1, 20 + lines * 34);
            }
            // open at the newest line
            var sr = content.GetComponentInParent<ScrollRect>();
            if (sr != null) GameRoot.I.StartCoroutine(ScrollToEnd(sr));
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Gold, 26), 220, 64);
        }

        static IEnumerator ScrollToEnd(ScrollRect sr)
        {
            yield return null;
            if (sr != null) sr.verticalNormalizedPosition = 0f;
        }

        public void OnKey(KeyCode k)
        {
            // the log or the skip summary is open over the scene: Back closes that, not the scene
            var top = GameRoot.I.TopModal;
            if (ownModal != null && top != null && ownModal.IsChildOf(top)) { if (k == KeyCode.Escape) GameRoot.I.CloseModal(); return; }
            if (hidden && k != KeyCode.Escape) { SetHidden(false); return; }
            if (k == KeyCode.Escape) Close(true);
            else if (choiceBox != null && choiceBox.childCount > 0) return;
            else Advance();
        }

        public void Tick()
        {
            if (root == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            TickStage(dt);
            // a picture whose faces are low (at: up, or nudge for a little) slides up while the text box is open, and back when it is hidden. The strip left
            // under it is behind the box. On a wide phone the trimmed top and bottom are given back to it as well.
            if (picture != null && picture.sprite != null && pictureLift > 0f)
            {
                var hr = (RectTransform)pictureFade.transform;
                float over = pictureLift < PictureLift ? 0f : Mathf.Max(0f, (picture.rectTransform.rect.height - hr.rect.height) * 0.5f);   // not for a nudge: tall faces would leave the top
                float want = box.gameObject.activeSelf ? Mathf.Min(pictureLift + over, BoxH - 60f) : 0f;
                hr.anchoredPosition = new Vector2(0f, Settings.ReduceMotion ? want : Mathf.Lerp(hr.anchoredPosition.y, want, 1f - Mathf.Exp(-5f * dt)));
            }
            // a story picture drifts slowly closer, unless motion is turned down
            if (picture != null && picture.sprite != null && !Settings.ReduceMotion)
            {
                pictureT += dt;
                float z = 1f + 0.05f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(pictureT / 24f));
                picture.rectTransform.localScale = new Vector3(z, z, 1f);
            }
            if (indicator != null && indicator.gameObject.activeSelf)
                indicator.anchoredPosition = new Vector2(-417 * K, 50 * K + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.2f)) * 6f);
            // a quake shakes the scene and the stage, not the text box
            if (quake > 0)
            {
                quake = Mathf.Max(0, quake - dt);
                float m = quake * 30f;
                var off = new Vector2(Mathf.Sin(Time.unscaledTime * 61f) * m, Mathf.Cos(Time.unscaledTime * 53f) * m * 0.6f);
                stage.anchoredPosition = off;
                bg.rectTransform.anchoredPosition = off * 0.6f;
            }
        }

        /// <summary>Closes the player. With callback true, runs the finish callback (stage intros then start the battle).</summary>
        public void Close(bool callback)
        {
            if (root == null) return;
            Voice.Stop();
            DropPicture();
            if (routine != null && GameRoot.I != null) GameRoot.I.StopCoroutine(routine);
            routine = null;
            UnityEngine.Object.Destroy(root.gameObject);
            root = null;
            cast.Clear();
            skipping = false;
            quake = 0;
            var cb = onFinish;
            onFinish = null;
            if (previous != MusicTrack.None && GameRoot.I.CurrentId != ScreenId.Battle) AudioManager.I.Resume(previous, previousClip);
            finished = false;
            if (callback && cb != null) cb();
        }

        // =====================================================================================================
        // The stage: who stands above the text box, how they come and go, and how they move while they talk.
        // =====================================================================================================

        enum Move { None, Walk, Run, Leap, Stride, Fade, Drop, Rise, Sink, Shift, Pass, Light, Dark, Up }

        class Actor
        {
            public string key, npcName;
            public CharacterData hero;
            public EnemyData enemy;
            public RectTransform rt;
            public RawImage img;
            public Image halo;            // the light he dissolves into (exit "light")
            public Sprite shown;
            public Emotion emotion;
            public bool cutout;           // a cut-out (bust or full body); otherwise card art with faded edges
            public bool shownFull;        // the shown art is a full body (its upper half is on stage)
            public int costume;           // the outfit he's shown in (side profiles only for the default outfit)
            public int side;              // 0 front; -1 / 1 his side profile facing left / right while he walks in or out
            public float h, baseY;        // art height on the canvas, and how high its bottom sits
            public float order;           // left-to-right place among the cast
            public bool pinned;           // stays until told to leave or the scene ends
            public int spoke;             // when they last spoke (the oldest leaves when the stage is full)
            // the current move
            public Move move = Move.None;
            public bool leaving;
            public float t, dur, fromX, toX, x = 0.5f, dir;
            // brightness (speaker bright, listeners dimmed) and the speaker's lift
            public float bright = 1, brightTo = 1, focus, focusTo;
            public float alpha = 1;
            public float facing = 1;
            // a movement on a line (hop, shake...)
            public string react;
            public float reactT = 1, reactDur = 1;
            public float talk;
            public float phase;
        }

        readonly List<Actor> cast = new List<Actor>();
        readonly Dictionary<string, List<int>> sayings = new Dictionary<string, List<int>>();
        readonly HashSet<string> seen = new HashSet<string>();   // who has been on stage in this scene
        int lineNo;
        int clock;
        const int MaxCast = 4;   // more than four and faces get small on a phone (Kyle, 28 Dec; was six)

        /// <summary>The Resources/Story/Cast file key for a named person: lower case, spaces to underscores, apostrophes dropped
        /// (K'inich -> kinich). A few people use art filed under another name (Atlaco wears the old Coralgate lord set).</summary>
        public static string NpcKey(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string k = name.Trim().ToLowerInvariant().Replace(' ', '_').Replace("'", "").Replace("\u2019", "");
            string alias;
            return NpcArtAlias.TryGetValue(k, out alias) ? alias : k;
        }

        static readonly System.Collections.Generic.Dictionary<string, string> NpcArtAlias = new System.Collections.Generic.Dictionary<string, string>
        {
            { "atlaco", "coralgate_lord" },
            { "huemac", "balam" },   // the Great Chief was called Balam until 29 Dec; his id and picture files keep that name
            { "farmer", "farmer_deer" },   // the hurt farmer of 1-2 and 1-4: the chinampa farmer from the townsfolk
            { "village_woman", "adult_coati_woman" },   // the mother at the burning granary (2-7)
        };

        /// <summary>The stage key of a line's character: hero id, "enemy:" id, or "npc:" name (named people with art in Resources/Story/Cast).</summary>
        static string CastKey(StoryLine l)
        {
            if (l.speaker != null) return l.speaker.id;
            if (l.enemySpeaker != null) return "enemy:" + l.enemySpeaker.id;
            if (!string.IsNullOrEmpty(l.speakerNameOverride)) return "npc:" + NpcKey(l.speakerNameOverride);
            return null;
        }

        /// <summary>Art for a named person who is not a hero (Itzel, Huemac...): Resources/Story/Cast/&lt;name&gt;_full.png stands on
        /// stage; &lt;name&gt;_&lt;emotion&gt;.png (or &lt;name&gt;_neutral.png) is their bust. Null when there is none yet.</summary>
        internal static Sprite NpcArt(string key, Emotion e, bool stageArt)
        {
            if (key == null) return null;
            Sprite s = null;
            if (stageArt) s = Resources.Load<Sprite>("Story/Cast/" + key + "_full");
            if (s == null) s = Resources.Load<Sprite>("Story/Cast/" + key + "_" + e.ToString().ToLowerInvariant());
            if (s == null && Emotions.Near(e) != e) s = Resources.Load<Sprite>("Story/Cast/" + key + "_" + Emotions.Near(e).ToString().ToLowerInvariant());
            if (s == null && e != Emotion.Neutral) s = Resources.Load<Sprite>("Story/Cast/" + key + "_neutral");
            // a generic townsperson ("Puma Soldier", "Rabbit Servant Girl"...): their full body on the stage, their portrait in the box
            if (s == null)
            {
                var ct = Citizens.ByName(key) ?? Favours.Look(key);   // or somebody who asks a favour
                if (ct != null) s = stageArt ? Citizens.Full(ct.key) : Citizens.Portrait(ct.key);
            }
            return s;
        }

        int CountOnStage()
        {
            int n = 0;
            foreach (var a in cast) if (!a.leaving) n++;
            return n;
        }

        Actor Find(string key)
        {
            foreach (var a in cast) if (!a.leaving && a.key == key) return a;
            return null;
        }

        float StageWidth { get { float w = stage != null ? stage.rect.width : 0; return w > 10 ? w : 1920f; } }
        float StageHeight { get { float h = stage != null ? stage.rect.height : 0; return h > 10 ? h : 1080f; } }

        /// <summary>The art a character stands on stage in: full body if there is one, else the emotion bust, else the card art.</summary>
        bool StageArt(Actor a, Emotion e, int costume, out Sprite art, out bool full)
        {
            full = false; art = null;
            if (a.hero != null)
            {
                if (costume <= 0)
                {
                    art = a.hero.FullBody(e);
                    full = art != null;
                    if (art == null) art = a.hero.Expression(e);
                    if (art != null) return true;
                }
                art = a.hero.GetPortrait(costume);
                return false;
            }
            if (a.enemy != null) { art = a.enemy.portrait; return false; }
            if (a.npcName != null)
            {
                art = Resources.Load<Sprite>("Story/Cast/" + a.npcName + "_full");
                full = art != null;
                // a townsperson ("Farmer", "Deer Servant Woman") stands in their own full body
                var citizen = art == null ? Citizens.ByName(a.npcName) : null;
                if (citizen != null) { art = Citizens.Full(citizen.key); full = art != null; }
                if (art == null) art = NpcArt(a.npcName, e, false);
                return art != null;
            }
            return false;
        }

        void SetArt(Actor a, Emotion e, int costume)
        {
            Sprite art; bool full;
            bool cut = StageArt(a, e, costume, out art, out full);
            a.emotion = e;
            if (art == null || art == a.shown) return;
            a.shown = art; a.cutout = cut; a.shownFull = full; a.costume = costume;
            if (a.side != 0) return;   // walking in profile: the new front art shows when he stops
            ShowArt(a, art, full, cut);
        }

        /// <summary>Puts a picture on an actor: the upper half of a full body, a cut-out bust, or card art with faded edges.</summary>
        void ShowArt(Actor a, Sprite art, bool full, bool cut)
        {
            var tr = art.packed ? art.textureRect : art.rect;   // the whole picture: a hero's poses share one window, so he keeps his size
            float shownH = tr.height;
            if (full)
            {
                // full-body art shows its upper half on stage (head to waist, like the menu portraits);
                // the cut edge sits behind the text box's gold band
                shownH = tr.height * UpperShare;
                a.img.texture = art.texture;
                a.img.uvRect = new Rect(tr.x / art.texture.width, (tr.y + tr.height - shownH) / art.texture.height, tr.width / art.texture.width, shownH / art.texture.height);
            }
            else if (cut)
            {
                a.img.texture = art.texture;
                a.img.uvRect = new Rect(tr.x / art.texture.width, tr.y / art.texture.height, tr.width / art.texture.width, tr.height / art.texture.height);
            }
            else
            {
                // card art fades at its edges (faded copies are their own texture)
                a.img.texture = UI.Faded(art);
                a.img.uvRect = a.img.texture == art.texture
                    ? new Rect(tr.x / art.texture.width, tr.y / art.texture.height, tr.width / art.texture.width, tr.height / art.texture.height)
                    : new Rect(0, 0, 1, 1);
            }
            // wide phones have a shorter canvas: the art shrinks to stay clear of the top bar
            float room = StageHeight - BandTop - 120f;
            a.h = Mathf.Min(cut ? BustH : CardH, cut ? room + 44f : room + 150f);
            if (talk != null && talk.size != null && a.hero != null) a.h *= talk.size(a.hero);
            if (full && a.npcName != null) { var ct = Citizens.ByName(a.npcName); if (ct != null) a.h *= Mathf.Min(1f, ct.height / 1.7f); }   // a townsperson's child is child-sized
            // upper halves and busts stand on the band (their cut bottom hidden behind it); cards sink lower so their fade does
            a.baseY = cut ? BandTop - 44 : BandTop - 150;
            float aspect = shownH > 0 ? tr.width / shownH : 1f;
            a.rt.sizeDelta = new Vector2(a.h * Mathf.Clamp(aspect, 0.3f, 1.6f), a.h);
        }

        Actor Spawn(StoryLine line, string key)
        {
            var a = new Actor { key = key, hero = line.speaker, enemy = line.speaker == null ? line.enemySpeaker : null };
            if (a.hero == null && a.enemy == null && key.StartsWith("npc:")) a.npcName = key.Substring(4);
            a.rt = UI.Node("Actor " + key, stage);
            a.rt.anchorMin = a.rt.anchorMax = new Vector2(0.5f, 0); a.rt.pivot = new Vector2(0.5f, 0);
            a.img = a.rt.gameObject.AddComponent<RawImage>();
            a.img.raycastTarget = false;
            a.phase = UnityEngine.Random.value * 6f;
            int cos = line.costume;
            if (cos < 0) cos = 0;   // the default outfit in story scenes (a line can still name a costume)
            SetArt(a, line.emotion, cos);
            if (a.shown == null) { UnityEngine.Object.Destroy(a.rt.gameObject); return null; }
            return a;
        }

        static float PlaceOrder(string at)
        {
            switch ((at ?? "").ToLowerInvariant())
            {
                case "left": return -100;
                case "centerleft": case "center-left": case "midleft": return -50;
                case "center": case "centre": return 0;
                case "centerright": case "center-right": case "midright": return 50;
                case "right": return 100;
            }
            return float.NaN;
        }

        static Move ParseMove(string s, Move fallback)
        {
            switch ((s ?? "").Trim().ToLowerInvariant())
            {
                case "walk": return Move.Walk;
                case "run": case "rush": case "dash": case "flee": return Move.Run;
                case "leap": case "jump": return Move.Leap;
                case "stride": case "march": return Move.Stride;
                case "fade": case "appear": case "vanish": return Move.Fade;
                case "drop": case "fall": return Move.Drop;
                case "rise": return Move.Rise;
                case "sink": return Move.Sink;
                case "light": case "dissolve": return Move.Light;    // back into the Sunwheel (a freed hero fades)
                case "dark": case "shadow": return Move.Dark;        // slips into the dark (the Shadow Panther, Breno)
                case "up": return Move.Up;                           // springs up and away (Nilo, Lanu)
            }
            return fallback;
        }

        /// <summary>Brings a line's speaker onto the stage (if they have art), with its expression, and returns them.</summary>
        Actor Bring(StoryLine line, string shownName)
        {
            string key = CastKey(line);
            if (key == null) return null;
            if (key.StartsWith("npc:") && NpcArt(key.Substring(4), line.emotion, true) == null) return null;
            var a = Find(key);
            int cos = line.costume;
            if (a == null)
            {
                a = Enter(line, key, line.enter, line.side, line.at, false);
                if (a == null) return null;
            }
            else
            {
                if (cos < 0) cos = 0;   // the default outfit in story scenes (a line can still name a costume)
                var before = a.emotion;
                SetArt(a, line.emotion, cos);
                // a change of feeling shows in how they move, unless the line directs it
                if (string.IsNullOrEmpty(line.react) && before != line.emotion) React(a, AutoReact(line.emotion));
            }
            if (!string.IsNullOrEmpty(line.react)) React(a, line.react);
            if (string.Equals(line.exit, "stay", StringComparison.OrdinalIgnoreCase)) a.pinned = true;
            a.spoke = ++clock;
            a.talk = 1f;
            return a;
        }

        static string AutoReact(Emotion e)
        {
            switch (e)
            {
                case Emotion.Surprised: return "hop";
                case Emotion.Frightened: return "recoil";
                case Emotion.Angry: case Emotion.Yelling: return "lunge";
                case Emotion.Sad: case Emotion.Teary: case Emotion.Grieving: return "slump";
                case Emotion.Embarrassed: return "recoil";
                case Emotion.Happy: return "bounce";
            }
            return null;
        }

        /// <summary>A character comes on stage: from the side they are nearest (or the one named), in the manner asked.</summary>
        Actor Enter(StoryLine line, string key, string style, string side, string at, bool pinned)
        {
            var a = Spawn(line, key);
            if (a == null) return null;
            a.pinned = pinned;
            // where they stand among the others
            float place = PlaceOrder(at);
            float min = 0, max = 0; int left = 0, right = 0, n = 0;
            foreach (var o in cast) if (!o.leaving) { min = n == 0 ? o.order : Mathf.Min(min, o.order); max = n == 0 ? o.order : Mathf.Max(max, o.order); if (o.x < 0.5f) left++; else right++; n++; }
            string s = (side ?? "").ToLowerInvariant();
            bool fromLeft;
            if (!float.IsNaN(place)) { a.order = place; fromLeft = s == "left" || (s != "right" && place < 0) || (s != "right" && place == 0 && left <= right); }
            else if (s == "left") { a.order = n == 0 ? 0 : min - 10; fromLeft = true; }
            else if (s == "right") { a.order = n == 0 ? 0 : max + 10; fromLeft = false; }
            else if (n == 0) { a.order = 0; fromLeft = true; }
            else if (left < right) { a.order = min - 10; fromLeft = true; }
            else { a.order = max + 10; fromLeft = false; }
            if (!float.IsNaN(place)) a.order += 0.01f * cast.Count;
            cast.Add(a);
            // a full stage: someone who has said his last fades out, and the newcomer fades in where he stood (Kyle, 28 Dec)
            if (CountOnStage() > MaxCast)
            {
                var out1 = MakesRoom(a);
                if (out1 != null) { a.order = out1.order; Exit(out1, "fade", null); }
            }
            var slots = Layout();
            float target = slots.ContainsKey(a) ? slots[a] : 0.5f;
            float off = (a.rt.sizeDelta.x * 0.5f + HoleStrip) / StageWidth + 0.03f;
            a.move = ParseMove(style, seen.Add(key) ? Move.Walk : Move.Fade);   // someone coming back to a scene fades in
            a.leaving = false;
            a.toX = target;
            a.fromX = a.move == Move.Fade || a.move == Move.Drop || a.move == Move.Rise ? target : fromLeft ? -off : 1f + off;
            a.x = a.fromX;
            a.dir = Mathf.Sign(a.toX - a.fromX);
            a.t = 0; a.dur = Duration(a.move, false);
            a.bright = 0.5f; a.brightTo = 0.5f;
            a.alpha = 0;
            if (skipping) a.t = a.dur;
            Apply(a);
            return a;
        }

        /// <summary>Who gives up his place on a full stage: whoever has no more to say, else whoever speaks again last; of two alike, the
        /// one who spoke longest ago. Somebody told to stay goes last.</summary>
        Actor MakesRoom(Actor newcomer)
        {
            Actor best = null; int next = 0;
            foreach (var o in cast)
            {
                if (o.leaving || o == newcomer) continue;
                int n = NextSaying(sayings, o.key, lineNo);
                bool before = best == null || (o.pinned != best.pinned ? best.pinned : n != next ? n > next : o.spoke < best.spoke);
                if (before) { best = o; next = n; }
            }
            return best;
        }

        /// <summary>The next line somebody speaks after this one (int.MaxValue: none).</summary>
        public static int NextSaying(Dictionary<string, List<int>> sayings, string key, int now)
        {
            List<int> at;
            if (key != null && sayings.TryGetValue(key, out at)) foreach (var i in at) if (i > now) return i;
            return int.MaxValue;
        }

        /// <summary>Someone runs right across the stage, in front of everyone, and is gone: they take no place in the line-up (enter "pass", from a side).</summary>
        bool RunPast(StoryLine line, string key)
        {
            if (skipping) return false;
            var a = Spawn(line, key);
            if (a == null) return false;
            bool fromLeft = string.Equals(line.side, "left", StringComparison.OrdinalIgnoreCase);
            float off = (a.rt.sizeDelta.x * 0.5f + HoleStrip) / StageWidth + 0.03f;
            a.leaving = true; a.move = Move.Pass;
            a.fromX = fromLeft ? -off : 1f + off; a.toX = fromLeft ? 1f + off : -off;
            a.x = a.fromX; a.dir = Mathf.Sign(a.toX - a.fromX);
            a.t = 0; a.dur = Duration(Move.Pass, true);
            a.bright = a.brightTo = 1f;
            if (!string.IsNullOrEmpty(line.react)) React(a, line.react);   // flip: his art looks the other way
            cast.Add(a);
            Apply(a);
            return true;
        }

        /// <summary>A character leaves: toward the side they are nearer (or the one named), in the manner asked.</summary>
        void Exit(Actor a, string style, string side)
        {
            if (a == null || a.leaving) return;
            a.leaving = true;
            a.move = ParseMove(style, Move.Walk);
            string s = (side ?? "").ToLowerInvariant();
            bool toLeft = s == "left" || (s != "right" && a.x < 0.5f);
            float off = (a.rt.sizeDelta.x * 0.5f + HoleStrip) / StageWidth + 0.03f;
            a.fromX = a.x;
            a.toX = StaysPut(a.move) ? a.x : toLeft ? -off : 1f + off;
            a.dir = Mathf.Sign(a.toX - a.fromX);
            a.t = 0; a.dur = Duration(a.move, true);
            if (skipping) a.t = a.dur;
            Layout();
        }

        /// <summary>Exits that happen where he stands.</summary>
        static bool StaysPut(Move m) { return m == Move.Fade || m == Move.Sink || m == Move.Drop || m == Move.Light || m == Move.Dark || m == Move.Up; }

        void ExitAll(string style)
        {
            foreach (var a in cast.ToArray()) if (!a.leaving) Exit(a, style, null);
        }

        void ClearStage()
        {
            foreach (var a in cast) if (a.rt != null) UnityEngine.Object.Destroy(a.rt.gameObject);
            cast.Clear();
        }

        /// <summary>Places the cast left to right and moves anyone whose place changed.</summary>
        Dictionary<Actor, float> Layout()
        {
            var stay = new List<Actor>();
            foreach (var a in cast) if (!a.leaving) stay.Add(a);
            stay.Sort((p, q) => p.order.CompareTo(q.order));
            var slots = new Dictionary<Actor, float>();
            int n = stay.Count;
            for (int i = 0; i < n; i++)
            {
                float x;
                if (n == 1) x = stay[0].order <= -100 ? 0.3f : stay[0].order <= -50 ? 0.4f : stay[0].order >= 100 ? 0.7f : stay[0].order >= 50 ? 0.6f : 0.5f;
                else if (n == 2) x = i == 0 ? 0.3f : 0.7f;
                else if (n == 3) x = 0.2f + 0.3f * i;
                else if (n == 4) x = 0.14f + 0.24f * i;
                else x = 0.12f + (0.76f / (n - 1)) * i;
                var a = stay[i];
                slots[a] = x;
                if (a.move != Move.None && a.move != Move.Shift) { a.toX = x; a.dir = Mathf.Sign(a.toX - a.fromX); continue; }
                if (Mathf.Abs(a.x - x) < 0.004f) continue;
                a.move = Move.Shift; a.fromX = a.x; a.toX = x; a.dir = Mathf.Sign(x - a.x);
                a.t = 0; a.dur = Duration(Move.Shift, false);
                if (skipping) a.t = a.dur;
            }
            return slots;
        }

        static float Duration(Move m, bool exit)
        {
            switch (m)
            {
                case Move.Run: return exit ? 0.38f : 0.42f;
                case Move.Leap: return 0.6f;
                case Move.Stride: return exit ? 1.0f : 1.15f;
                case Move.Fade: return exit ? 0.5f : 0.6f;
                case Move.Drop: return 0.65f;
                case Move.Rise: case Move.Sink: return 0.6f;
                case Move.Shift: return 0.5f;
                case Move.Pass: return 1.1f;
                case Move.Light: return 1.5f;
                case Move.Dark: return 0.9f;
                case Move.Up: return 0.5f;
                default: return exit ? 0.75f : 0.8f;
            }
        }

        /// <summary>Who is lit: the speaker bright and lifted a touch, listeners at half light, everyone softer for narration.</summary>
        void Spotlight(Actor speaker, bool narration)
        {
            foreach (var a in cast)
            {
                if (a.leaving) continue;
                bool me = a == speaker;
                a.brightTo = me ? 1f : narration ? 0.72f : 0.5f;
                a.focusTo = me ? 1f : 0f;
            }
            if (speaker != null) speaker.rt.SetAsLastSibling();
        }

        void React(Actor a, string r)
        {
            if (a == null || string.IsNullOrEmpty(r)) return;
            r = r.Trim().ToLowerInvariant();
            if (r == "quake") { quake = 0.5f; return; }
            a.react = r; a.reactT = 0;
            switch (r)
            {
                case "hop": a.reactDur = 0.36f; break;
                case "bounce": a.reactDur = 0.55f; break;
                case "shake": a.reactDur = 0.45f; break;
                case "lunge": a.reactDur = 0.42f; break;
                case "recoil": a.reactDur = 0.38f; break;
                case "slump": a.reactDur = 1.0f; break;
                case "nod": a.reactDur = 0.45f; break;
                case "turn": a.reactDur = 0.3f; break;
                case "flip": a.facing = -1; a.react = null; a.reactT = 1; break;   // his art mirrored from the start of the line, with no turn (Tavi in the prologue)
                default: a.react = null; a.reactT = 1; break;
            }
        }

        /// <summary>A Stage line: someone comes, goes or moves without speaking; with no one named, Exit clears the stage and quake shakes it.</summary>
        IEnumerator Direct(StoryLine line)
        {
            string key = CastKey(line);
            float wait = 0;
            if (key == null)
            {
                if (!string.IsNullOrEmpty(line.exit)) { ExitAll(line.exit); wait = Duration(ParseMove(line.exit, Move.Walk), true); }
                if (string.Equals(line.react, "quake", StringComparison.OrdinalIgnoreCase)) { quake = 0.6f; AudioManager.I.Sfx("hit"); wait = Mathf.Max(wait, 0.45f); }
            }
            else
            {
                var a = Find(key);
                bool leave = !string.IsNullOrEmpty(line.exit) && !string.Equals(line.exit, "stay", StringComparison.OrdinalIgnoreCase);
                if (string.Equals(line.enter, "pass", StringComparison.OrdinalIgnoreCase)) { if (a == null && RunPast(line, key)) wait = 0.6f; }
                else if (a == null && !leave && (!key.StartsWith("npc:") || NpcArt(key.Substring(4), line.emotion, true) != null))
                {
                    // someone arriving without a word stays until told to go (or speaks their last line)
                    a = Enter(line, key, line.enter, line.side, line.at, true);
                    if (a != null) wait = a.dur;
                }
                else if (a != null)
                {
                    int cos = line.costume;
                    if (cos < 0) cos = 0;   // the default outfit in story scenes (a line can still name a costume)
                    SetArt(a, line.emotion, cos);
                    float place = PlaceOrder(line.at);
                    if (!float.IsNaN(place)) { a.order = place; Layout(); wait = Duration(Move.Shift, false); }
                }
                if (a != null && !string.IsNullOrEmpty(line.react)) { React(a, line.react); wait = Mathf.Max(wait, a.reactDur); }
                if (a != null && leave) { Exit(a, line.exit, line.side); wait = Mathf.Max(wait, a.dur); }
            }
            if (skipping) { SnapStage(); yield break; }
            wait = Mathf.Min(wait, 0.7f);
            for (float t = 0; t < wait && IsOpen; t += Time.unscaledDeltaTime) yield return null;
        }

        /// <summary>After a line: the speaker leaves if the line says so.</summary>
        void AfterLine(StoryLine line)
        {
            if (string.IsNullOrEmpty(line.exit) || string.Equals(line.exit, "stay", StringComparison.OrdinalIgnoreCase)) return;
            string key = CastKey(line);
            if (key != null) Exit(Find(key), line.exit, line.side);
        }

        /// <summary>Finishes every move at once (skipping).</summary>
        void SnapStage()
        {
            foreach (var a in cast) { a.t = a.dur; a.reactT = 1; a.bright = a.brightTo; a.focus = a.focusTo; }
            TickStage(0);
        }

        // a crowded stage (five or six) stands everyone a little smaller so faces stay clear
        float crowd = 1f;

        void TickStage(float dt)
        {
            int n = CountOnStage();
            float want = n <= 4 ? 1f : n == 5 ? 0.9f : 0.82f;
            crowd = dt <= 0 ? want : Mathf.MoveTowards(crowd, want, dt * 0.5f);
            for (int i = cast.Count - 1; i >= 0; i--)
            {
                var a = cast[i];
                if (a.rt == null) { cast.RemoveAt(i); continue; }
                a.t += dt;
                a.reactT += dt / Mathf.Max(0.01f, a.reactDur);
                a.talk = Mathf.MoveTowards(a.talk, 0, dt * 4f);
                a.bright = Mathf.MoveTowards(a.bright, a.brightTo, dt * 3f);
                a.focus = Mathf.MoveTowards(a.focus, a.focusTo, dt * 4f);
                if (a.move != Move.None && a.t >= a.dur)
                {
                    a.x = a.toX;
                    if (a.leaving) { UnityEngine.Object.Destroy(a.rt.gameObject); cast.RemoveAt(i); continue; }
                    a.move = Move.None;
                }
                Profile(a);
                Apply(a);
            }
        }

        /// <summary>
        /// Walking (or running, striding, leaping) in or out, a hero shows his side profile facing the way he goes, then turns to
        /// his front art when he stops (owner, 21 Dec). Default outfit only, and only where his front art is a full body.
        /// </summary>
        void Profile(Actor a)
        {
            int want = 0;
            bool travel = a.move == Move.Walk || a.move == Move.Run || a.move == Move.Stride || a.move == Move.Leap;
            if (travel && a.hero != null && a.costume <= 0 && a.shownFull && Mathf.Abs(a.toX - a.fromX) > 0.05f && a.t < a.dur)
                want = a.toX > a.fromX ? 1 : -1;
            if (want == a.side) return;
            if (want != 0)
            {
                var sp = SideArt.Get(a.hero, false, want > 0);
                if (sp == null) return;
                ShowArt(a, sp, true, true);
            }
            else if (a.shown != null) ShowArt(a, a.shown, a.shownFull, a.cutout);
            a.side = want;
        }

        static float OutCubic(float t) { t = 1 - t; return 1 - t * t * t; }
        static float InQuad(float t) { return t * t; }
        static float OutQuad(float t) { return 1 - (1 - t) * (1 - t); }
        static float InOut(float t) { return -(Mathf.Cos(Mathf.PI * t) - 1) * 0.5f; }
        static float OutBounce(float t)
        {
            if (t < 1 / 2.75f) return 7.5625f * t * t;
            if (t < 2 / 2.75f) { t -= 1.5f / 2.75f; return 7.5625f * t * t + 0.75f; }
            if (t < 2.5f / 2.75f) { t -= 2.25f / 2.75f; return 7.5625f * t * t + 0.9375f; }
            t -= 2.625f / 2.75f; return 7.5625f * t * t + 0.984375f;
        }

        /// <summary>The warm light behind someone who dissolves into it.</summary>
        void Halo(Actor a, float light)
        {
            if (light <= 0.001f && a.halo == null) return;
            if (a.halo == null)
            {
                a.halo = UI.Image(a.rt, new Color(1f, 0.9f, 0.62f, 0f), UI.Soft, "Halo");
                a.halo.raycastTarget = false;
                a.halo.rectTransform.anchorMin = new Vector2(-0.35f, 0.02f); a.halo.rectTransform.anchorMax = new Vector2(1.35f, 1.1f);
                a.halo.rectTransform.offsetMin = a.halo.rectTransform.offsetMax = Vector2.zero;
            }
            var c = a.halo.color; c.a = light * 0.75f; a.halo.color = c;
        }

        /// <summary>Places one actor for this frame: their move, step bob, lean, reaction, breathing and light.</summary>
        void Apply(Actor a)
        {
            float p = a.move == Move.None || a.dur <= 0 ? 1 : Mathf.Clamp01(a.t / a.dur);
            float e = p, y = 0, alpha = 1, lean = 0, scale = 1, dx = 0;
            bool exit = a.leaving;
            float stepBob = 0, steps = 0, glow = 0, shade = 1;
            switch (a.move)
            {
                case Move.Walk:
                    e = exit ? InQuad(p) : OutCubic(p); stepBob = 10; steps = 3;
                    alpha = exit ? Mathf.Clamp01((1 - p) * 5) : Mathf.Clamp01(p * 5);
                    break;
                case Move.Run:
                    e = exit ? InQuad(p) : OutQuad(p); stepBob = 16; steps = 4; lean = 7 * Mathf.Sin(p * Mathf.PI);
                    alpha = exit ? Mathf.Clamp01((1 - p) * 6) : Mathf.Clamp01(p * 6);
                    break;
                case Move.Leap:
                    e = exit ? InQuad(p) : OutQuad(p); y = Mathf.Sin(p * Mathf.PI) * 150; lean = 4 * Mathf.Sin(p * Mathf.PI);
                    if (!exit && p > 0.85f) scale = 1 - (1 - (p - 0.85f) / 0.15f) * 0.04f; // lands with a small squash
                    alpha = exit ? Mathf.Clamp01((1 - p) * 5) : Mathf.Clamp01(p * 5);
                    break;
                case Move.Stride:
                    e = InOut(p); stepBob = 4; steps = 2;
                    alpha = exit ? 1 - Mathf.Clamp01((p - 0.5f) * 2) : Mathf.Clamp01(p * 2.5f);
                    break;
                case Move.Fade:
                    e = 1; alpha = exit ? 1 - p : p; scale = exit ? 1 + 0.04f * p : 0.94f + 0.06f * OutCubic(p);
                    break;
                case Move.Drop:
                    e = 1;
                    if (exit) { y = -InQuad(p) * 700; alpha = Mathf.Clamp01((1 - p) * 4); }   // drops away, out of sight
                    else { y = (1 - OutBounce(p)) * 650; alpha = Mathf.Clamp01(p * 6); }
                    break;
                case Move.Rise:
                    e = 1; y = -(1 - OutCubic(p)) * 260; alpha = Mathf.Clamp01(p * 2);
                    break;
                case Move.Sink:
                    e = 1; y = -InQuad(p) * 300; alpha = 1 - p;
                    break;
                case Move.Shift:
                    e = InOut(p); stepBob = 5; steps = 2;
                    break;
                case Move.Light:
                    e = 1; y = InOut(p) * 70; alpha = 1 - InQuad(p); scale = 1 + 0.05f * p; glow = Mathf.Sin(Mathf.Clamp01(p * 1.25f) * Mathf.PI * 0.5f);
                    break;
                case Move.Dark:
                    e = 1; alpha = 1 - InQuad(p); scale = 1 - 0.06f * p; shade = 1 - Mathf.Clamp01(p * 1.8f);
                    break;
                case Move.Up:
                    e = 1; y = (p < 0.25f ? -Mathf.Sin(p * 4 * Mathf.PI) * 22 : InQuad((p - 0.25f) / 0.75f) * 900); alpha = Mathf.Clamp01((1 - p) * 4);
                    break;
                case Move.Pass:
                    stepBob = 26; steps = 6; lean = 9;
                    break;
            }
            if (a.move != Move.None) a.x = Mathf.Lerp(a.fromX, a.toX, e);
            if (steps > 0) y += Mathf.Abs(Mathf.Sin(p * Mathf.PI * steps)) * stepBob;
            // reactions
            float r = Mathf.Clamp01(a.reactT);
            float inward = a.x < 0.5f ? 1 : -1;
            float sx = 1;
            if (a.react != null && r < 1)
                switch (a.react)
                {
                    case "hop": y += Mathf.Sin(r * Mathf.PI) * 42; break;
                    case "bounce": y += Mathf.Abs(Mathf.Sin(r * Mathf.PI * 2)) * 24; break;
                    case "shake": dx += Mathf.Sin(r * Mathf.PI * 10) * 12 * (1 - r); break;
                    case "lunge": dx += inward * 46 * Mathf.Sin(r * Mathf.PI); y += 6 * Mathf.Sin(r * Mathf.PI); break;
                    case "recoil": dx -= inward * 34 * Mathf.Sin(r * Mathf.PI); y += 14 * Mathf.Sin(r * Mathf.PI); break;
                    case "slump": y -= 18 * Mathf.Sin(r * Mathf.PI); break;
                    case "nod": y -= 9 * Mathf.Abs(Mathf.Sin(r * Mathf.PI * 2)); break;
                    case "turn":
                    case "turned":
                        // squeezes to a sliver and opens the other way
                        sx = Mathf.Max(0.05f, Mathf.Abs(Mathf.Cos(r * Mathf.PI)));
                        if (r >= 0.5f && a.react == "turn") { a.facing = -a.facing; a.react = "turned"; }
                        break;
                }
            if (r >= 1 && a.react != null) a.react = null;
            // the speaker's small lift as each line starts, and everyone breathing
            y += Mathf.Sin(a.talk * Mathf.PI) * 8f + a.focus * 8f;
            float breathe = 1 + Mathf.Sin(Time.unscaledTime * 1.6f + a.phase) * 0.006f;
            scale *= (1 + a.focus * 0.03f) * crowd;
            a.alpha = alpha;
            a.rt.anchorMin = a.rt.anchorMax = new Vector2(a.x, 0);
            a.rt.anchoredPosition = new Vector2(dx, a.baseY + y);
            a.rt.localScale = new Vector3(scale * sx * (a.side != 0 ? 1f : a.facing), scale * breathe, 1);   // a side profile already faces his way
            a.rt.localEulerAngles = new Vector3(0, 0, -a.dir * lean);
            float b = a.bright;
            Color tint = a.hero != null ? a.hero.GetTint(0) : a.enemy != null ? a.enemy.tint : Color.white;
            if (a.cutout) tint = Color.white;
            b = Mathf.Lerp(b, 1f, glow) * shade;
            a.img.color = new Color(tint.r * b, tint.g * b, tint.b * b, alpha);
            Halo(a, glow * alpha);
        }
    }
}
