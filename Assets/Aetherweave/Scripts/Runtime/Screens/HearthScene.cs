using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The Hearth's scene player (owner, 26 Dec 2026: "The Hearth plan", step 1): the invitation list ("Spend time with ...")
    /// and a hero's outing scene played as a plain scene, a backdrop with his full-height picture and the dialogue box, laid
    /// over any screen. The hero's room (InteractRoomScreen, Spend time) and the 2D city prototype (Lodge2DScreen, Invite)
    /// both use it. The outings, their scenes and their rules come from LodgeCityScreen.InviteOptions (story locks, bond, hidden
    /// follow-ups); hours and routines play no part. Spend time lists his places (step 2), then the scenes there.
    ///
    /// Backdrop: the place's painting in Resources/Hearth when Muse has painted it, else a campaign background (HearthPlaces).
    /// In Act 2 the city's scenes play as flashbacks, in a warm, faded light.
    /// </summary>
    public class HearthScene
    {
        readonly RectTransform host;
        RectTransform scene; Image sceneBg; RawImage sceneBack; AspectRatioFitter backFit; Text sceneName, sceneText, placeTitle;
        RawImage sceneFace, sceneBody, sceneBody2; RectTransform sceneChoices;
        bool advance; int pickMade;

        /// <summary>True while a scene plays.</summary>
        public bool Playing { get; private set; }
        /// <summary>True once the last scene was watched to the end (bond given).</summary>
        public bool Finished { get; private set; }

        public HearthScene(RectTransform host) { this.host = host; }

        /// <summary>Show the next line (a tap or a key).</summary>
        public void Advance() { advance = true; }

        /// <summary>A place a hero has scenes at, with those scenes in order.</summary>
        public class PlaceGroup
        {
            public string place; public List<LodgeCityScreen.InviteOption> scenes = new List<LodgeCityScreen.InviteOption>();
            public bool Open { get { return scenes.Exists(o => string.IsNullOrEmpty(o.why)); } }
            public bool Fresh { get { return scenes.Exists(o => string.IsNullOrEmpty(o.why) && !o.seen); } }
            public bool AllSeen { get { return scenes.TrueForAll(o => o.seen); } }
        }

        /// <summary>A hero's outings by place, in the order the places first appear.</summary>
        public static List<PlaceGroup> ByPlace(List<LodgeCityScreen.InviteOption> options)
        {
            var list = new List<PlaceGroup>();
            if (options == null) return list;
            foreach (var o in options)
            {
                var g = list.Find(x => x.place == o.place);
                if (g == null) list.Add(g = new PlaceGroup { place = o.place });
                g.scenes.Add(o);
            }
            return list;
        }

        const string Tick = "<color=#ffd36a>✓</color>  ";
        /// <summary>A list button with a title and a smaller line under it (none: the title alone, in the middle), clear of the carved
        /// frame at the top and bottom.</summary>
        internal static Button Row(Transform list, string title, string under, Action onClick, BtnStyle style)
        {
            var b = UI.Button(list, "", onClick, style);
            Color top, bottom, trim, ink;
            UI.StyleColors(style, out top, out bottom, out trim, out ink);
            bool two = !string.IsNullOrEmpty(under);
            var t = UI.Text(b.transform, title, 25, ink, TextAnchor.MiddleCenter, true, FontStyle.Bold); t.raycastTarget = false;
            UI.Fill(t.rectTransform, 30, two ? 17 : 10, 30, two ? 45 : 10);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = 25;
            if (two)
            {
                var u = UI.Text(b.transform, under, 21, ink, TextAnchor.MiddleCenter); u.raycastTarget = false;
                UI.Fill(u.rectTransform, 30, 52, 30, 17);
                u.resizeTextForBestFit = true; u.resizeTextMinSize = 15; u.resizeTextMaxSize = 21;
            }
            UI.Size(b, -1, RowHeight);
            return b;
        }

        internal const float RowHeight = 100f;

        /// <summary>"The hot springs" under "The Hot Springs" says nothing new.</summary>
        static bool Same(string a, string b)
        {
            Func<string, string> bare = s => (s ?? "").StartsWith("The ", StringComparison.OrdinalIgnoreCase) ? s.Substring(4) : s ?? "";
            return string.Equals(bare(a), bare(b), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Spend time (once a day): pick a place he has scenes for, then a scene when the place has more than one. Open
        /// ones are gold, shut ones dark with why; in Act 2 a city scene says it's a flashback. pick plays one.</summary>
        public static void ShowInvites(CharacterData c, Func<List<LodgeCityScreen.InviteOption>> load, Action<LodgeCityScreen.InviteOption> pick, Action<LodgeCityScreen.PairOption> pickPair = null)
        {
            var groups = ByPlace(load());
            var pairs = pickPair != null ? LodgeCityScreen.PairOptions(c.id) : new List<LodgeCityScreen.PairOption>();
            bool spent = LodgeCityScreen.InviteSpentToday;
            if (spent) groups.Clear();   // the pair scenes stay open: they aren't invitations
            var m = GameRoot.I.Modal(780);
            GameRoot.ModalTitle(m, "Spend time with " + c.ShortName);
            if (spent)
                GameRoot.ModalText(m, "You've already spent time with someone today. Come back tomorrow.", 22, UI.Mute);
            else if (groups.Count == 0)
                GameRoot.ModalText(m, c.ShortName + " has no scenes to share yet.", 22, UI.Mute);
            else GameRoot.ModalText(m, "Once a day, spend time with one hero. +" + LodgeCityScreen.InviteBondGain + " bond.", 22, UI.Mute);
            if (groups.Count + pairs.Count > 0)
            {
                var list = ListIn(m, groups.Count + pairs.Count);
                foreach (var g in groups)
                {
                    var gg = g;
                    if (g.scenes.Count == 1) { SceneButton(list, g.scenes[0], g.place, pick); continue; }
                    int seen = g.scenes.FindAll(o => o.seen).Count;
                    Row(list, (g.AllSeen ? Tick : "") + g.place, g.scenes.Count + " scenes" + (seen > 0 ? ", " + seen + " watched" : ""),
                        () => { GameRoot.I.CloseModal(); ShowPlace(c, gg, load, pick, pickPair); }, g.Open ? BtnStyle.Gold : BtnStyle.Dark);   // a place whose scenes are all shut still opens, to show what each waits for
                }
                // his pair scenes, under the other hero's name
                string with = null;
                foreach (var p in pairs)
                {
                    if (p.partner != with)
                    {
                        with = p.partner;
                        UI.Size(UI.Text(list, "With " + Game.DB.Character(with).ShortName, 26, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold), -1, 46);
                    }
                    var pp = p;
                    SceneButton(list, p, null, o => pickPair(pp));
                }
            }
            var row = GameRoot.ButtonRow(m);
            if (TestMode.On)   // TEST MODE (remove before release): look at either act's places
                UI.Size(UI.Button(row, Hearth.Act2 ? "Test: show Act 1" : "Test: show Act 2", () => { Hearth.TestAct(!Hearth.Act2); GameRoot.I.CloseModal(); ShowInvites(c, load, pick, pickPair); }, BtnStyle.Dark, 20), 240, 60);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        /// <summary>The scenes at one place.</summary>
        static void ShowPlace(CharacterData c, PlaceGroup g, Func<List<LodgeCityScreen.InviteOption>> load, Action<LodgeCityScreen.InviteOption> pick, Action<LodgeCityScreen.PairOption> pickPair)
        {
            var m = GameRoot.I.Modal(780);
            GameRoot.ModalTitle(m, g.place);
            var list = ListIn(m, g.scenes.Count);
            foreach (var o in g.scenes) SceneButton(list, o, null, pick);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Back", () => { GameRoot.I.CloseModal(); ShowInvites(c, load, pick, pickPair); }, BtnStyle.Dark), 200, 60);
        }

        /// <summary>Where a window's buttons go: the window itself, or a scrolling list when there are many.</summary>
        internal static Transform ListIn(RectTransform m, int count)
        {
            if (count <= 5) return m;
            var holder = UI.Node("List", m);
            UI.Size(holder, -1, 5.3f * (RowHeight + 6f));   // a bit of the next one shows that there's more
            return UI.Scroll(holder, 6, 0);
        }

        /// <summary>One scene: under a heading (its place's name when it's the only one there, or the hero's in the Places list), else by its own name.</summary>
        internal static void SceneButton(Transform list, LodgeCityScreen.InviteOption o, string place, Action<LodgeCityScreen.InviteOption> pick)
        {
            bool ok = string.IsNullOrEmpty(o.why);
            string under = place != null && !Same(place, o.name) ? o.name : "";
            if (o.flashback) under += (under == "" ? "" : "  ·  ") + "Flashback";
            if (!ok) under += (under == "" ? "" : "  ") + o.why;
            Row(list, (o.seen ? Tick : "") + (place ?? o.name), under, () => { GameRoot.I.CloseModal(); pick(o); }, ok ? BtnStyle.Gold : BtnStyle.Dark).interactable = ok;
        }

        void BuildUI()
        {
            scene = UI.Fill(UI.Node("Scene", host));
            sceneBg = UI.Image(scene, new Color(0, 0, 0, 0), UI.White, "Dark");
            UI.Fill(sceneBg.rectTransform);
            UI.Click(sceneBg, () => advance = true, false);
            // the place's backdrop, over the dark, under him (it covers the screen, cropped to keep its shape)
            var backHolder = UI.Fill(UI.Node("BackdropHolder", scene));
            backHolder.gameObject.AddComponent<RectMask2D>();
            sceneBack = UI.Node("Backdrop", backHolder).gameObject.AddComponent<RawImage>();
            sceneBack.raycastTarget = false; UI.Fill(sceneBack.rectTransform);
            backFit = sceneBack.gameObject.AddComponent<AspectRatioFitter>();
            backFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            backFit.aspectRatio = 16f / 9f;
            sceneBack.enabled = false;
            // the hero, full height, facing you from the right
            sceneBody = UI.Node("Hero", scene).gameObject.AddComponent<RawImage>();
            sceneBody.raycastTarget = false;
            UI.Place(sceneBody.rectTransform, new Vector2(0.72f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(760, 900));
            // the other one in a pair scene, facing him from the left
            sceneBody2 = UI.Node("Partner", scene).gameObject.AddComponent<RawImage>();
            sceneBody2.raycastTarget = false; sceneBody2.enabled = false;
            UI.Place(sceneBody2.rectTransform, new Vector2(0.28f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(760, 900));
            // where you are
            placeTitle = UI.Text(scene, "", 44, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Shadow(placeTitle, 3); placeTitle.raycastTarget = false;
            UI.Place(placeTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1400, 160));
            // the talk box: face, name, line
            var box = UI.Image(scene, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.94f), UI.RoundedSmall, "TalkBox");
            UI.Trim(box, UI.Sandstone, true);
            UI.Place(box.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(1500, 230));
            UI.Click(box, () => advance = true, false);
            var frame = UI.Image(box.transform, UI.Panel1, UI.Circle, "FaceFrame"); frame.raycastTarget = false;
            UI.Place(frame.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(28, 0), new Vector2(180, 180));
            sceneFace = UI.Node("Face", frame.transform).gameObject.AddComponent<RawImage>();
            sceneFace.raycastTarget = false; UI.Fill(sceneFace.rectTransform, 8, 8, 8, 8);
            sceneName = UI.Text(box.transform, "", 28, UI.Gold, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UI.Fill(sceneName.rectTransform, 236, 18, 40, 170); sceneName.raycastTarget = false;
            sceneText = UI.Text(box.transform, "", 28, UI.Ink, TextAnchor.UpperLeft);
            UI.Fill(sceneText.rectTransform, 236, 60, 40, 20); sceneText.raycastTarget = false;
            sceneChoices = UI.Node("Choices", scene);
            UI.Place(sceneChoices, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 280), new Vector2(1500, 70));
            UI.HLayout(sceneChoices, 24, 0, TextAnchor.MiddleCenter);
        }

        /// <summary>False once the screen under the scene is gone (the player left mid-scene).</summary>
        bool Alive { get { return scene != null; } }

        IEnumerator Fade(float from, float to, float secs)
        {
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / secs) { if (!Alive) yield break; sceneBg.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t)); yield return null; }
            if (Alive) sceneBg.color = new Color(0, 0, 0, to);
        }

        /// <summary>
        /// Plays one outing with hero c: the place's name, its backdrop, then his lines (choices remembered), and at the end
        /// the scene is marked watched, today's invitation spent and the bond given. Leaving the screen part way stops it
        /// with nothing spent.
        /// </summary>
        public IEnumerator Play(CharacterData c, LodgeCityScreen.InviteOption o) { return Run(c, o, null, null); }

        /// <summary>Plays a favour (step 5): the same scene, but it isn't an invitation. Nothing is spent or marked, and Answer says
        /// which answer you gave. title goes under the place's name.</summary>
        public IEnumerator PlayFavour(CharacterData c, CharacterData partner, string place, string title, List<LodgeCityScreen.SceneLine> lines)
        {
            return Run(c, new LodgeCityScreen.InviteOption { outing = "", name = title, place = place, why = "", lines = lines }, title, partner);
        }

        /// <summary>Plays a pair scene (step 6) with both heroes on the stage, then ticks it and gives them both bond the first time.
        /// It doesn't use the day's invitation.</summary>
        public IEnumerator PlayPair(CharacterData c, LodgeCityScreen.PairOption o)
        {
            yield return Run(c, o, (o.flashback ? "Flashback  ·  " : "") + o.name, Game.DB.Character(o.partner));
            if (!Finished) yield break;
            var said = LodgeCityScreen.FinishPair(c.id, o);
            AudioManager.I.Sfx("heart");
            if (said != "") GameRoot.I.Toast(said);
        }

        /// <summary>The last answer picked (1 or 2; 0 before any).</summary>
        public int Answer { get; private set; }

        /// <summary>title: under the place's name, for a scene that isn't an invitation (null: "With him"). partner: the other hero on the
        /// stage, or null.</summary>
        IEnumerator Run(CharacterData c, LodgeCityScreen.InviteOption o, string title, CharacterData partner)
        {
            Finished = false; Answer = 0;
            if (c == null || o == null || Playing || (title == null && LodgeCityScreen.InviteSpentToday)) yield break;
            Playing = true;
            if (scene == null) BuildUI();
            scene.gameObject.SetActive(true); scene.SetAsLastSibling();
            SetBoxVisible(false);
            sceneBody.enabled = false; sceneBody2.enabled = false; sceneBack.enabled = false;
            placeTitle.text = o.place + "\n<size=26><color=#" + ColorUtility.ToHtmlStringRGB(UI.Mute) + ">" + (title ?? (o.flashback ? "Flashback  ·  " : "") + "With " + c.ShortName) + "</color></size>";
            placeTitle.enabled = true;
            yield return Fade(0f, 0.96f, 0.5f);
            if (!Alive) { Playing = false; yield break; }
            yield return new WaitForSecondsRealtime(1.3f);
            if (!Alive) { Playing = false; yield break; }
            placeTitle.enabled = false;
            // the backdrop fades in over the dark; a place not painted at the scene's hour is tinted toward it, and a
            // flashback has the warm, faded light of a memory
            Color tint;
            Rect uv;
            var back = Backdrop(o, out tint, out uv);
            if (back != null)
            {
                sceneBack.texture = back; sceneBack.uvRect = uv; sceneBack.enabled = true;
                backFit.aspectRatio = uv.height > 0f ? (back.width * uv.width) / Mathf.Max(1f, back.height * uv.height) : 16f / 9f;
                if (o.flashback) tint *= new Color(1f, 0.87f, 0.68f, 1f);
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.5f) { if (!Alive) { Playing = false; yield break; } sceneBack.color = new Color(tint.r, tint.g, tint.b, t); yield return null; }
                sceneBack.color = tint;
            }
            // his full-height side picture, facing left toward you; his portrait when he has none
            var own = Game.Owned(c.id);
            var side = Resources.Load<Sprite>("Sides/" + Game.Card(c.id) + "_full_l");
            var pic = side != null ? side : c.GetPortrait(own != null ? own.costume : 0);
            if (pic != null) { sceneBody.texture = pic.texture; SetUv(sceneBody, pic); sceneBody.enabled = true; FitBody(sceneBody, pic, Beside(c, partner)); }
            if (partner != null)
            {
                var powned = Game.Owned(partner.id);
                var pside = Resources.Load<Sprite>("Sides/" + Game.Card(partner.id) + "_full_r");
                var ppic = pside != null ? pside : partner.GetPortrait(powned != null ? powned.costume : 0);
                if (ppic != null) { sceneBody2.texture = ppic.texture; SetUv(sceneBody2, ppic); sceneBody2.enabled = true; FitBody(sceneBody2, ppic, Beside(partner, c)); }
            }
            // in a pair scene each of them comes on when he first speaks (or at the line the scene says)
            var pair = o as LodgeCityScreen.PairOption;
            if (pair != null) sceneBody.enabled = sceneBody2.enabled = false;
            yield return Fade(0.96f, 0.82f, 0.3f);   // the dark under the backdrop (it shows where there is none)
            if (!Alive) { Playing = false; yield break; }
            SetBoxVisible(true);
            int branch = 0, choices = 0;
            for (int i = 0; i < o.lines.Count; i++)
            {
                var l = o.lines[i];
                if (l.branch != 0 && l.branch != branch) continue;   // the lines for the answer you didn't pick
                bool narration = string.IsNullOrEmpty(l.who) && string.IsNullOrEmpty(l.name);
                if (partner != null)
                {
                    // whoever is talking stands in the light
                    var quiet = new Color(0.6f, 0.58f, 0.62f, 1f);
                    if (pair != null)
                    {
                        bool now = pair.enterWho != null && l.text.StartsWith(pair.enterLine, StringComparison.Ordinal);
                        foreach (var who in new[] { c, partner })
                        {
                            bool waits = pair.enterWho == Game.Card(who.id);
                            if (waits ? now : !narration && (who == partner ? l.guest && l.who == partner.id : !l.guest)) Enter(who == partner ? sceneBody2 : sceneBody);
                        }
                    }
                    sceneBody.color = narration || !l.guest ? Color.white : quiet;
                    sceneBody2.color = narration || (l.guest && l.who == partner.id) ? Color.white : quiet;
                }
                // a guest (another hero, or someone who isn't one, like Bram's Ma): his name, and his face when there is one
                sceneName.text = narration ? "" : (l.guest ? l.name ?? "" : c.ShortName).ToUpperInvariant();
                sceneText.fontStyle = narration ? FontStyle.Italic : FontStyle.Normal;
                var face = narration ? UI.SunMedallion : l.guest ? LodgeCityScreen.GuestFace(l.who, l.name, l.mood) : (c.Expression(l.mood) ?? pic);
                sceneFace.enabled = face != null;
                if (face != null) { sceneFace.texture = face.texture; SetUv(sceneFace, face); }
                yield return TypeLine(l.text);
                if (!Alive) { Playing = false; yield break; }
                if (l.options != null && l.options.Length > 0)
                {
                    pickMade = 0;
                    UI.Clear(sceneChoices);
                    for (int k = 0; k < l.options.Length; k++)
                    {
                        int pick = k + 1;
                        var b = UI.Button(sceneChoices, l.options[k], () => pickMade = pick, k == 0 ? BtnStyle.Gold : BtnStyle.Dark, 26);
                        UI.Size(b, Mathf.Max(400, 60 + l.options[k].Length * 15), 66);   // wide enough for the longest answers on one line
                    }
                    while (pickMade == 0) { if (!Alive) { Playing = false; yield break; } yield return null; }
                    UI.Clear(sceneChoices);
                    branch = Answer = pickMade;
                    if (title == null) LodgeCityScreen.SaveSceneChoice(c.id, o.outing, ++choices, pickMade);
                    AudioManager.I.Sfx("click");
                    continue;
                }
                advance = false;
                while (!advance) { if (!Alive) { Playing = false; yield break; } yield return null; }
            }
            // watched to the end (owner, 25 Dec): today's invitation, the tick and the bond
            if (title == null)
            {
                LodgeCityScreen.SpendInvite(c.id);
                LodgeCityScreen.MarkSceneSeen(c.id, o.outing);
                bool up = Game.AddBond(c.id, LodgeCityScreen.InviteBondGain);
                Game.Commit();
                AudioManager.I.Sfx(up ? "buff" : "heart");
                GameRoot.I.Toast("+" + LodgeCityScreen.InviteBondGain + " bond with " + c.ShortName + (up ? ". Bond rose to " + Game.Owned(c.id).bond + "! New stories may be open." : ""));
                Keepsakes.Tell(c);
            }
            Finished = true;
            SetBoxVisible(false); sceneBody.enabled = false; sceneBody2.enabled = false; sceneBody.color = Color.white; sceneBack.enabled = false;
            yield return Fade(0.82f, 0f, 0.5f);
            if (Alive) scene.gameObject.SetActive(false);
            Playing = false;
        }

        IEnumerator TypeLine(string text)
        {
            advance = false;
            sceneText.text = "";
            float shown = 0f;
            while (shown < text.Length)
            {
                if (!Alive) yield break;
                if (advance) break;   // a tap shows the whole line
                shown += Time.unscaledDeltaTime * 55f;
                sceneText.text = text.Substring(0, Mathf.Min(text.Length, (int)shown));
                yield return null;
            }
            if (!Alive) yield break;
            sceneText.text = text;
            advance = false;
        }

        void SetBoxVisible(bool on)
        {
            foreach (Transform t in scene) if (t.name == "TalkBox") t.gameObject.SetActive(on);
        }

        static void SetUv(RawImage r, Sprite s)
        {
            var tr = s.textureRect; float tw = s.texture.width, th = s.texture.height;
            r.uvRect = new Rect(tr.x / tw, tr.y / th, tr.width / tw, tr.height / th);
        }

        /// <summary>He comes on: fades in, once.</summary>
        void Enter(RawImage body)
        {
            if (body.enabled || body.texture == null) return;
            body.enabled = true;
            UI.Tween(0.35f, t => { if (body != null) { var k = body.color; k.a = Mathf.Clamp01(t); body.color = k; } });
        }

        /// <summary>How tall he stands next to the other one: 1 for the taller of the two, less for the shorter, from their profiles
        /// (Tochin comes up to Xook's chest). Alone he fills the stage.</summary>
        public static float Beside(CharacterData who, CharacterData other)
        {
            if (who == null || other == null) return 1f;
            float a = Tall(who), b = Tall(other);
            return a <= 0f || b <= 0f || a >= b ? 1f : Mathf.Max(0.66f, a / b);
        }

        /// <summary>His height in cm, from his profile ("4'3\" (130 cm)"), or 0.</summary>
        static float Tall(CharacterData c)
        {
            var p = HeroProfiles.Get(c.id);
            int cm, i = p != null && p.height != null ? p.height.IndexOf('(') : -1;
            return i >= 0 && int.TryParse(p.height.Substring(i + 1).Split(' ')[0], out cm) ? cm : 0f;
        }

        static void FitBody(RawImage body, Sprite s, float scale = 1f)
        {
            float h = 900f * scale, w = h * s.rect.width / Mathf.Max(1f, s.rect.height);
            body.rectTransform.sizeDelta = new Vector2(w, h);
        }

        // ---------- backdrops ----------

        /// <summary>The backdrop for an outing: its painting (Resources/Hearth, HearthPlaces.Art) when Muse has painted it, else the
        /// campaign background that stands in. An any-time scene takes the clock's time. tint: the light that takes the picture to that hour.</summary>
        static Texture Backdrop(LodgeCityScreen.InviteOption o, out Color tint, out Rect uv)
        {
            uv = new Rect(0, 0, 1, 1); tint = Color.white;
            var now = o.Time != HearthPlaces.Time.Any ? o.Time : HearthPlaces.At(DateTime.Now.Hour);
            foreach (var n in HearthPlaces.Art(o.place, o.outing, now))
            {
                var own = Resources.Load<Texture2D>("Hearth/bg_" + n);
                if (own == null) continue;
                tint = HearthPlaces.Light(o.place, HearthPlaces.Shown(o.place, n), now);
                return own;
            }
            var db = Game.DB;
            if (db == null) return null;
            var key = HearthPlaces.StandIn(o.place, o.Time);
            tint = HearthPlaces.Light(o.place, HearthPlaces.ShownStandIn(key), now);
            Sprite s = null;
            foreach (var b in db.backgrounds) if (b != null && b.key == key) { s = b.sprite; break; }
            if (s == null) s = db.Background("palace");
            if (s == null) return null;
            var tr = s.textureRect; float tw = s.texture.width, th = s.texture.height;
            uv = new Rect(tr.x / tw, tr.y / th, tr.width / tw, tr.height / th);
            return s.texture;
        }
    }
}
