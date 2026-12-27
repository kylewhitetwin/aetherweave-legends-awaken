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
    /// both use it. The outings, their scenes and their rules are the 3D city's (LodgeCityScreen.InviteOptions: story locks,
    /// bond, dawn/day/dusk/night, hidden follow-ups); where a hero's routine puts him plays no part.
    ///
    /// Backdrop: the place's own painting in Resources/Lodge2D/Scenes/&lt;place key&gt; when Muse has painted it, else the
    /// closest campaign background (PlaceholderKey) until the Hearth's own backgrounds arrive (step 2).
    /// </summary>
    public class HearthScene
    {
        readonly RectTransform host;
        RectTransform scene; Image sceneBg; RawImage sceneBack; AspectRatioFitter backFit; Text sceneName, sceneText, placeTitle;
        RawImage sceneFace, sceneBody; RectTransform sceneChoices;
        bool advance; int pickMade;

        /// <summary>True while a scene plays.</summary>
        public bool Playing { get; private set; }
        /// <summary>True once the last scene was watched to the end (bond given).</summary>
        public bool Finished { get; private set; }

        public HearthScene(RectTransform host) { this.host = host; }

        /// <summary>Show the next line (a tap or a key).</summary>
        public void Advance() { advance = true; }

        /// <summary>The list of a hero's outings (once a day): the open ones in gold, the shut ones dark with why. pick plays one.</summary>
        public static void ShowInvites(CharacterData c, List<LodgeCityScreen.InviteOption> options, Action<LodgeCityScreen.InviteOption> pick)
        {
            var m = GameRoot.I.Modal(780);
            GameRoot.ModalTitle(m, "Spend time with " + c.ShortName);
            if (LodgeCityScreen.InviteSpentToday)
                GameRoot.ModalText(m, "You've already spent time with someone today. Come back tomorrow.", 22, UI.Mute);
            else if (options == null || options.Count == 0)
                GameRoot.ModalText(m, c.ShortName + " has no scenes to share yet.", 22, UI.Mute);
            else
            {
                GameRoot.ModalText(m, "Once a day, spend time with one hero. +" + LodgeCityScreen.InviteBondGain + " bond.", 22, UI.Mute);
                // a long list (a hero with many outings) scrolls inside the window
                Transform list = m;
                if (options.Count > 7)
                {
                    var holder = UI.Node("List", m);
                    UI.Size(holder, -1, 7 * 70);
                    list = UI.Scroll(holder, 6, 0);
                }
                foreach (var o in options)
                {
                    var oo = o;
                    bool ok = string.IsNullOrEmpty(o.why);
                    var b = UI.Button(list, (o.seen ? "<color=#ffd36a>✓</color>  " : "") + o.name + (ok ? "" : "  " + o.why), () => { GameRoot.I.CloseModal(); pick(oo); }, ok ? BtnStyle.Gold : BtnStyle.Dark, 24);
                    UI.Size(b, -1, 62); b.interactable = ok;
                }
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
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
            UI.Place(sceneChoices, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 280), new Vector2(900, 70));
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
        public IEnumerator Play(CharacterData c, LodgeCityScreen.InviteOption o)
        {
            Finished = false;
            if (c == null || o == null || Playing || LodgeCityScreen.InviteSpentToday) yield break;
            Playing = true;
            if (scene == null) BuildUI();
            scene.gameObject.SetActive(true); scene.SetAsLastSibling();
            SetBoxVisible(false);
            sceneBody.enabled = false; sceneBack.enabled = false;
            placeTitle.text = o.place + "\n<size=26><color=#" + ColorUtility.ToHtmlStringRGB(UI.Mute) + ">With " + c.ShortName + "</color></size>";
            placeTitle.enabled = true;
            yield return Fade(0f, 0.96f, 0.5f);
            if (!Alive) { Playing = false; yield break; }
            yield return new WaitForSecondsRealtime(1.3f);
            if (!Alive) { Playing = false; yield break; }
            placeTitle.enabled = false;
            // the backdrop fades in over the dark; any-time places are dimmed blue after dark (the paintings are in daylight)
            bool painted;
            Rect uv;
            var back = Backdrop(o, out painted, out uv);
            if (back != null)
            {
                sceneBack.texture = back; sceneBack.uvRect = uv; sceneBack.enabled = true;
                backFit.aspectRatio = uv.height > 0f ? (back.width * uv.width) / Mathf.Max(1f, back.height * uv.height) : 16f / 9f;
                int hr = DateTime.Now.Hour; bool dark = (hr >= 20 || hr < 5) && !o.dawn && !o.day && !o.dusk && !o.night;
                var tint = dark ? new Color(0.55f, 0.6f, 0.85f, 1f) : Color.white;
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.5f) { if (!Alive) { Playing = false; yield break; } sceneBack.color = new Color(tint.r, tint.g, tint.b, t); yield return null; }
                sceneBack.color = tint;
            }
            // his full-height side picture, facing left toward you; his portrait when he has none
            var own = Game.Owned(c.id);
            var side = Resources.Load<Sprite>("Sides/" + Game.Card(c.id) + "_full_l");
            var pic = side != null ? side : c.GetPortrait(own != null ? own.costume : 0);
            if (pic != null) { sceneBody.texture = pic.texture; SetUv(sceneBody, pic); sceneBody.enabled = true; FitBody(pic); }
            yield return Fade(0.96f, 0.82f, 0.3f);   // the dark under the backdrop (it shows where there is none)
            if (!Alive) { Playing = false; yield break; }
            SetBoxVisible(true);
            int branch = 0, choices = 0;
            for (int i = 0; i < o.lines.Count; i++)
            {
                var l = o.lines[i];
                if (l.branch != 0 && l.branch != branch) continue;   // the lines for the answer you didn't pick
                bool narration = string.IsNullOrEmpty(l.who) && string.IsNullOrEmpty(l.name);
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
                        UI.Size(b, 400, 66);
                    }
                    while (pickMade == 0) { if (!Alive) { Playing = false; yield break; } yield return null; }
                    UI.Clear(sceneChoices);
                    branch = pickMade;
                    LodgeCityScreen.SaveSceneChoice(c.id, o.outing, ++choices, pickMade);
                    AudioManager.I.Sfx("click");
                    continue;
                }
                advance = false;
                while (!advance) { if (!Alive) { Playing = false; yield break; } yield return null; }
            }
            // watched to the end (owner, 25 Dec): today's invitation, the tick and the bond
            LodgeCityScreen.SpendInvite(c.id);
            LodgeCityScreen.MarkSceneSeen(c.id, o.outing);
            bool up = Game.AddBond(c.id, LodgeCityScreen.InviteBondGain);
            Game.Commit();
            AudioManager.I.Sfx(up ? "buff" : "heart");
            GameRoot.I.Toast("+" + LodgeCityScreen.InviteBondGain + " bond with " + c.ShortName + (up ? ". Bond rose to " + Game.Owned(c.id).bond + "! New stories may be open." : ""));
            Finished = true;
            SetBoxVisible(false); sceneBody.enabled = false; sceneBack.enabled = false;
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

        void FitBody(Sprite s)
        {
            float h = 900f, w = h * s.rect.width / Mathf.Max(1f, s.rect.height);
            sceneBody.rectTransform.sizeDelta = new Vector2(w, h);
        }

        // ---------- backdrops ----------

        /// <summary>A place's backdrop file name: "Tochin's Loft" is tochins_loft, "The Great Ball Court" great_ball_court.</summary>
        public static string PlaceKey(string place)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char ch in (place ?? "").ToLowerInvariant())
                if (char.IsLetterOrDigit(ch)) sb.Append(ch);
                else if (ch == ' ' || ch == '-') { if (sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_'); }
            var k = sb.ToString().Trim('_');
            return k.StartsWith("the_") ? k.Substring(4) : k;
        }

        /// <summary>Places indoors: one campaign background whatever the hour (home: a room with shelves and a doorway;
        /// palace: a palace room at night with a window over the city; sanctum: a torch-lit stone hall).</summary>
        static readonly Dictionary<string, string> Indoor = new Dictionary<string, string>
        {
            { "Your Room", "palace" }, { "Tezca's Room", "palace" }, { "Tochin's Loft", "palace" }, { "Hildergrant's Parlour", "palace" },
            { "The Tavern", "home" }, { "The Palace Kitchens", "home" }, { "Acoatl's Home", "home" }, { "Nsaku's Home", "home" },
            { "Kanek's Home", "home" }, { "Mapach's Home", "home" }, { "Suamo's Guest House", "home" }, { "Garrick's Forge", "home" },
            { "Bartholomew's Workshop", "home" }, { "Ming's Lantern Workshop", "home" }, { "Huo's Clinic", "home" }, { "Renzo's Clinic", "home" },
            { "The Drum Loft", "home" }, { "The Warden's Table", "home" }, { "The School", "home" }, { "Vesper's Nook", "home" },
            { "Bathhouse", "sanctum" }, { "The Great Bathhouse", "sanctum" }, { "Noct's Tower", "sanctum" }, { "The Pit", "sanctum" },
            { "Mateo's Salle", "council" }, { "Lumen's Stage", "council" }, { "Caelum's Pavilion", "council" },
        };

        /// <summary>Places outdoors, by daylight; dawn, sundown and after-dark outings swap to the matching sky (OutdoorAt).</summary>
        static readonly Dictionary<string, string> Outdoor = new Dictionary<string, string>
        {
            { "Palace Courtyard", "council" }, { "The Palace Stair", "council" }, { "The Carving Yard", "council" },
            { "Palace Garden", "ruins" }, { "Thane's Grove", "ruins" }, { "Mazātl's Herb Garden", "ruins" },
            { "The Night Garden", "camp" }, { "The Garden at Night", "camp" }, { "Reyn's Camp", "camp" }, { "Bram's Training Yard", "camp" },
            { "Renzo's Stall", "market" }, { "The Market Gate", "market" }, { "The East Ring Market", "market" }, { "The Market Rooftops", "market" },
            { "The Dawn Mural", "market" },
            { "The Temple Steps", "steps" }, { "The Festival Steps", "festival" }, { "The Temple Plaza", "steps" }, { "The Herald's Step", "steps" },
            { "The Great Ball Court", "festival" }, { "Temple Summit", "steps" }, { "The Sunwheel Ledge", "steps" },
            { "Gatehouse Lookout", "night" }, { "The Star Platform", "night" }, { "The Tavern Roof", "night" }, { "The Palace Roof", "sky" },
            { "Lucien's Moon Terrace", "night" },
            { "Chinampa Fields", "sky" }, { "The Racing Reach", "sky" }, { "The Reed Shallows", "sky" }, { "The Lakeshore Reeds", "sky" },
            { "The Fishers' Dock", "sky" }, { "Causeway", "sky" }, { "The West Gate", "sky" }, { "Aurelian's Water Steps", "sky" },
        };

        /// <summary>True when the place has its own placeholder entry (indoor or outdoor) rather than the plain sky.</summary>
        public static bool KnownPlace(string place) { return place != null && (Indoor.ContainsKey(place) || Outdoor.ContainsKey(place)); }

        /// <summary>The closest campaign background (Art/Backgrounds/bg_&lt;key&gt;) for an outing whose place isn't painted yet:
        /// indoor places keep theirs; outdoor ones take the sky of the outing's hour (dawn, sundown, night).</summary>
        public static string PlaceholderKey(string place, bool dawn, bool day, bool dusk, bool night)
        {
            string k;
            if (place != null && Indoor.TryGetValue(place, out k)) return k;
            if (place == null || !Outdoor.TryGetValue(place, out k)) k = "sky";
            if (night)
            {
                if (k == "market") return "market_eve";
                if (k == "camp" || k == "festival" || k == "sanctum") return k;   // already lit by fires and torches
                return "night";
            }
            if (dusk) return k == "market" ? "market_eve" : k == "sky" || k == "ruins" ? "dusk" : k;
            if (dawn) return k == "sky" || k == "ruins" ? "dawn" : k;
            return k;
        }

        /// <summary>The backdrop for an outing: its painting (Resources/Lodge2D/Scenes) when there is one, else the placeholder.</summary>
        static Texture Backdrop(LodgeCityScreen.InviteOption o, out bool painted, out Rect uv)
        {
            uv = new Rect(0, 0, 1, 1);
            var own = Resources.Load<Texture2D>("Lodge2D/Scenes/" + PlaceKey(o.place));
            painted = own != null;
            if (own != null) return own;
            var db = Game.DB;
            if (db == null) return null;
            var key = PlaceholderKey(o.place, o.dawn, o.day, o.dusk, o.night);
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
