using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Visual novel player for hero episodes and stage cutscenes.</summary>
    public class StoryPlayer
    {
        RectTransform root, box, choiceBox, top;
        Image bg, plate, plateGlyph;
        RectTransform sideRow;
        RawImage art;
        Text nameText, bodyText, indicator;
        StoryScene scene;
        Action onFinish;
        CharacterData owner;
        int episode;
        Coroutine routine;
        bool advance, skipping, finished;
        Button skipBtn;
        int choice = -1;
        Sprite currentArt;
        MusicTrack previous;
        AudioClip previousClip;
        float talkBounce;
        // the log of lines shown so far, and whether the text box is hidden (tap the screen to bring it back)
        readonly List<string> log = new List<string>();
        bool hidden;

        public bool IsOpen { get { return root != null; } }

        public void Play(StoryScene s, Action onDone, int episodeIndex, CharacterData episodeOwner, string label = null)
        {
            if (s == null) { if (onDone != null) onDone(); return; }
            Close(false);
            scene = s; onFinish = onDone; episode = episodeIndex; owner = episodeOwner;
            log.Clear(); hidden = false;
            previous = AudioManager.I.CurrentTrack; previousClip = AudioManager.I.CurrentClip;
            if (s.music != MusicTrack.None) AudioManager.I.PlayMusic(s.music);
            AudioManager.I.Sfx("page");
            Build(label);
            routine = GameRoot.I.StartCoroutine(Run(label));
        }

        void Build(string label)
        {
            root = GameRoot.I.Overlay("Story");
            bg = UI.Cover(root, scene.background != null ? scene.background : Game.DB.Background("ruins"), Color.white);
            var shade = UI.Image(root, Color.white, UI.White, "Shade");
            UI.Fill(shade.rectTransform);
            var sg = shade.gameObject.AddComponent<UIGradient>(); sg.top = new Color(0, 0, 0, 0); sg.bottom = new Color(0.026f, 0.022f, 0.018f, 0.7f);
            art = UI.FadedArt(root, null, Color.white);
            UI.Place(art.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(980, 980));
            art.color = new Color(1, 1, 1, 0);
            UI.Hit(root, Advance);

            // the obsidian dialogue tablet (system text), with a second carved band inside the gold trim
            box = UI.Panel(root, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.96f)).rectTransform;
            UI.Place(box, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(1500, 230));
            UI.Outline(box.GetComponent<Image>(), UI.Gold, 2);
            var band = UI.Image(box, new Color(UI.SandstoneDark.r, UI.SandstoneDark.g, UI.SandstoneDark.b, 0.7f), UI.TrimRounded, "Band");
            UI.Fill(band.rectTransform, 8, 8, 8, 8);
            band.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UI.Click(box.GetComponent<Image>(), Advance, false);
            // the speaker's red banner nameplate, with their element glyph on a medallion
            plate = UI.Image(box, Color.white, UI.RoundedSmall, "Name");
            var pg = plate.gameObject.AddComponent<UIGradient>(); pg.top = UI.BannerRed; pg.bottom = UI.BannerRedDeep;
            UI.Trim(plate, UI.GoldBright);
            UI.Place(plate.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(60, 4), new Vector2(330, 58));
            var medal = UI.Image(plate.transform, UI.Obsidian, UI.Circle, "Medallion");
            UI.Place(medal.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(70, 70));
            var medalRing = UI.Image(medal.transform, UI.Gold, UI.Ring, "Ring");
            UI.Fill(medalRing.rectTransform);
            plateGlyph = UI.Image(medal.transform, Color.white, UI.Circle, "Glyph");
            plateGlyph.preserveAspect = true;
            UI.Fill(plateGlyph.rectTransform, 12, 12, 12, 12);
            nameText = UI.Text(plate.transform, "", 30, UI.Parchment, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Fill(nameText.rectTransform, 44, 0, 12, 0);
            nameText.resizeTextForBestFit = true; nameText.resizeTextMinSize = 18; nameText.resizeTextMaxSize = UI.PhoneSize(30);
            bodyText = UI.Text(box, "", 32, UI.Ink, TextAnchor.UpperLeft);
            UI.Fill(bodyText.rectTransform, 44, 50, 44, 30);
            // gold advance chevron (a drawn arrow, so it never depends on a font glyph)
            indicator = UI.Text(box, "", 26, UI.Gold, TextAnchor.LowerRight);
            UI.Place(indicator.rectTransform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-48, 34), new Vector2(40, 40));
            if (UI.CtlAdvance != null)
            {
                var chev = UI.Image(indicator.transform, Color.white, UI.CtlAdvance, "Chevron"); chev.preserveAspect = true;
                UI.Place(chev.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
            }
            else
            {
                var chev = UI.Image(indicator.transform, UI.GoldBright, UI.Triangle, "Chevron");
                UI.Place(chev.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 34));
                chev.rectTransform.localEulerAngles = new Vector3(0, 0, -90);
            }

            // Log and Hide sit on the dialogue tablet's top edge, as stone tabs
            sideRow = UI.Node("SideRow", box);
            UI.Place(sideRow, new Vector2(1, 1), new Vector2(1, 0), new Vector2(-40, 6), new Vector2(330, 50));
            UI.HLayout(sideRow, 10, 0, TextAnchor.LowerRight);
            UI.Size(UI.Button(sideRow, "Log", ShowLog, BtnStyle.Dark, 20), 120, 46);
            UI.Size(UI.Button(sideRow, "Hide text", () => SetHidden(true), BtnStyle.Dark, 20), 170, 46);

            choiceBox = UI.Node("Choices", root);
            UI.Place(choiceBox, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 300));
            UI.VLayout(choiceBox, 16, 0, TextAnchor.MiddleCenter);

            top = UI.Node("Top", root);
            top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.pivot = new Vector2(0.5f, 1);
            top.sizeDelta = new Vector2(-48, 70); top.anchoredPosition = new Vector2(0, -20);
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
            skipBtn = UI.Button(top, "Skip", () => SetSkip(!skipping), BtnStyle.Dark, 22);
            UI.Size(skipBtn, 140, 54);
            UI.Size(UI.Button(top, "Close", () => Close(true), BtnStyle.Dark, 22), 140, 54);
        }

        IEnumerator Run(string label)
        {
            box.gameObject.SetActive(false);
            var card = UI.Image(root, new Color(0.026f, 0.022f, 0.018f, 0.6f), UI.White, "TitleCard");
            UI.Fill(card.rectTransform);
            card.raycastTarget = false;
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
            for (int i = 0; i < scene.lines.Count; i++)
                if (scene.lines[i].kind == StoryLineKind.Label && !string.IsNullOrEmpty(scene.lines[i].label)) labels[scene.lines[i].label] = i;

            int guard = 0;
            for (int i = 0; i < scene.lines.Count && guard < 2000; i++, guard++)
            {
                var line = scene.lines[i];
                switch (line.kind)
                {
                    case StoryLineKind.Say:
                    case StoryLineKind.Narrate:
                        yield return Show(line, line.text, line.kind == StoryLineKind.Narrate);
                        break;
                    case StoryLineKind.Background:
                        if (line.background != null) SetBackground(line.background);
                        break;
                    case StoryLineKind.Sfx:
                        if (line.sfx != null) AudioManager.I.PlayClip(line.sfx);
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
                        if (!string.IsNullOrEmpty(line.text)) yield return Show(line, line.text, false);
                        yield return Choose(line);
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

        void SetBackground(Sprite s)
        {
            bg.sprite = s;
            var f = bg.GetComponent<AspectRatioFitter>();
            if (f != null) f.aspectRatio = s.rect.width / s.rect.height;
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
            Sprite portrait = currentArt;
            Color tint = Color.white;
            float pitch = 1f;
            if (!narration)
            {
                if (line.speaker != null)
                {
                    var h = Game.Owned(line.speaker.id);
                    int cos = line.costume >= 0 ? line.costume : h != null ? h.costume : 0;
                    speaker = line.speaker.ShortName;
                    // the base outfit uses the expression busts; a costume keeps its own portrait
                    var face = cos <= 0 ? line.speaker.Expression(line.emotion) : null;
                    portrait = face != null ? face : line.speaker.GetPortrait(cos);
                    tint = line.speaker.GetTint(cos);
                    pitch = line.speaker.voicePitch;
                }
                else if (line.enemySpeaker != null)
                {
                    var en = line.enemySpeaker;
                    speaker = en.displayName; portrait = en.portrait; tint = en.tint;
                    pitch = en.bossHero != null ? en.bossHero.voicePitch * 0.85f : 0.7f;
                }
                if (!string.IsNullOrEmpty(line.speakerNameOverride)) speaker = line.speakerNameOverride;
            }
            if (portrait != currentArt && portrait != null)
            {
                currentArt = portrait;
                // keep the picture's own shape: square portraits stay square, upright busts stay upright
                float aspect = portrait.rect.height > 0 ? portrait.rect.width / portrait.rect.height : 1f;
                art.rectTransform.sizeDelta = new Vector2(980f * Mathf.Clamp(aspect, 0.5f, 1.5f), 980f);
                art.texture = UI.Faded(portrait);
                art.uvRect = new Rect(0, 0, 1, 1);
                if (art.texture == portrait.texture)
                {
                    var tr = portrait.textureRect;
                    art.uvRect = new Rect(tr.x / portrait.texture.width, tr.y / portrait.texture.height, tr.width / portrait.texture.width, tr.height / portrait.texture.height);
                }
            }
            // a named speaker who is not a hero or monster (Itzel, Balam...) has no portrait yet: show no one
            bool unseen = !narration && line.speaker == null && line.enemySpeaker == null;
            float a = currentArt != null && !unseen ? 1 : 0;
            art.color = narration ? new Color(0.5f * tint.r, 0.5f * tint.g, 0.55f * tint.b, a) : new Color(tint.r, tint.g, tint.b, a);
            if (!narration) talkBounce = 1f;
            plate.gameObject.SetActive(!string.IsNullOrEmpty(speaker));
            nameText.text = speaker;
            // element glyph on the nameplate medallion
            bool hasEl = !narration && (line.speaker != null || line.enemySpeaker != null);
            var el = line.speaker != null ? line.speaker.element : line.enemySpeaker != null ? line.enemySpeaker.element : Element.Ember;
            var es = hasEl && Game.DB != null ? Game.DB.ElementIcon(el) : null;
            plateGlyph.sprite = es != null ? es : UI.Circle;
            plateGlyph.color = !hasEl ? new Color(0, 0, 0, 0) : es != null ? Color.white : ElementInfo.Color(el);
            UI.SetFontStyle(bodyText, false, narration ? FontStyle.Italic : FontStyle.Normal);
            bodyText.color = narration ? (Color)new Color32(224, 212, 238, 255) : UI.Ink;
            indicator.gameObject.SetActive(false);
            advance = false;
            // heroes (and bosses based on them) babble in their own voice; monsters keep the text blip
            CharacterData voiced = null; float voiceMul = 1f;
            if (!narration && line.speaker != null) voiced = line.speaker;
            else if (!narration && line.enemySpeaker != null && line.enemySpeaker.bossHero != null) { voiced = line.enemySpeaker.bossHero; voiceMul = 0.85f; }
            bool babble = voiced != null && !skipping && AudioManager.I.VoicesOn;
            if (babble) Voice.Speak(voiced, text, VoiceMood.Talk, voiceMul);
            if (!skipping)
            {
                for (int i = 1; i <= text.Length; i++)
                {
                    if (advance || skipping || !IsOpen) break;
                    bodyText.text = text.Substring(0, i);
                    if (!narration && !babble && i % 3 == 0) AudioManager.I.Sfx("blip", pitch);
                    yield return new WaitForSecondsRealtime(0.024f);
                }
            }
            if (!IsOpen) yield break;
            bodyText.text = text;
            indicator.gameObject.SetActive(true);
            if (log.Count == 0 || log[log.Count - 1] != LogLine(speaker, text, narration)) log.Add(LogLine(speaker, text, narration));
            advance = false;
            if (skipping) { yield return new WaitForSecondsRealtime(0.06f); yield break; }
            while (!advance && IsOpen) yield return null;
            advance = false;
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
                var b = UI.Button(choiceBox, label, () => { choice = k; log.Add("<color=#ffc54a>› " + label + "</color>"); AudioManager.I.Sfx("heart"); }, BtnStyle.Dark, 30);
                UI.Size(b, 900, 76);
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
            UI.Size(panel, 900, 250);
            UI.VLayout(panel, 14, 24, TextAnchor.MiddleCenter);
            var head = UI.Text(panel.transform, "Your name", 26, UI.Gold, TextAnchor.MiddleCenter, true);
            UI.Size(head, -1, 36);
            string start = Game.Save != null && Game.Save.playerName != "Weaver" ? Game.Save.playerName : "";
            var field = AccountScreen.TextField(panel.transform, start, "Weaver", 16);
            bool done = false;
            UI.Size(UI.Button(panel.transform, "That's me", () => done = true, BtnStyle.Gold, 28), 280, 68);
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
            finished = true;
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
                box.gameObject.SetActive(false);
                top.gameObject.SetActive(false);
                var dim = UI.Image(root, new Color(0.026f, 0.022f, 0.018f, 0.6f), UI.White, "Dim");
                UI.Fill(dim.rectTransform); dim.raycastTarget = true;
                var p = UI.Panel(root);
                UI.Place(p.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 340));
                UI.VLayout(p, 12, 36, TextAnchor.MiddleCenter);
                var h1 = UI.Text(p.transform, "EPISODE " + (episode + 1) + " COMPLETE", 24, UI.Gold, TextAnchor.MiddleCenter, true); UI.Size(h1, -1, 34);
                var h2 = UI.Text(p.transform, scene.title, 48, Color.white, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Size(h2, -1, 64);
                var r = UI.Text(p.transform, rewarded ? "+" + Game.DB.storyFirstReadGems + " Aether Gems   ·   <color=#ff6a8a>+" + Game.DB.storyBondReward + " bond</color>" : "Replayed", 28, UI.Ink, TextAnchor.MiddleCenter); UI.Size(r, -1, 44);
                bool done = false;
                UI.Size(UI.Button(p.transform, "Continue", () => done = true, BtnStyle.Gold, 28), 260, 70);
                while (!done && IsOpen) yield return null;
            }
            Close(true);
        }

        void SetSkip(bool on)
        {
            skipping = on;
            if (on) advance = true;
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

        /// <summary>Hides the text box, the top buttons and choices so the art can be seen; any tap brings them back.</summary>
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
        void ShowLog()
        {
            var m = GameRoot.I.Modal(1300);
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
            if (hidden && k != KeyCode.Escape) { SetHidden(false); return; }
            if (k == KeyCode.Escape) Close(true);
            else if (choiceBox != null && choiceBox.childCount > 0) return;
            else Advance();
        }

        public void Tick()
        {
            if (art == null) return;
            talkBounce = Mathf.MoveTowards(talkBounce, 0, Time.unscaledDeltaTime * 4f);
            art.rectTransform.anchoredPosition = new Vector2(0, Mathf.Sin(talkBounce * Mathf.PI) * 10f + Mathf.Sin(Time.unscaledTime * 1.2f) * 4f);
        }

        /// <summary>Closes the player. With callback true, runs the finish callback (stage intros then start the battle).</summary>
        public void Close(bool callback)
        {
            if (root == null) return;
            Voice.Stop();
            if (routine != null && GameRoot.I != null) GameRoot.I.StopCoroutine(routine);
            routine = null;
            UnityEngine.Object.Destroy(root.gameObject);
            root = null; art = null;
            currentArt = null;
            skipping = false;
            var cb = onFinish;
            onFinish = null;
            if (previous != MusicTrack.None && GameRoot.I.CurrentId != ScreenId.Battle) AudioManager.I.Resume(previous, previousClip);
            finished = false;
            if (callback && cb != null) cb();
        }
    }
}
