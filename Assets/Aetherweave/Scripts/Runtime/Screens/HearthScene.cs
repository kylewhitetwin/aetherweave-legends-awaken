using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The Hearth's scene player (owner, 26 Dec 2026: "The Hearth plan", step 1): the invitation list ("Spend time with ...")
    /// and a hero's outing scene, played in the campaign's story player (StoryPlayer.PlayTalk) over any screen. The hero's room (InteractRoomScreen, Spend time) and the 2D city prototype (Lodge2DScreen, Invite)
    /// both use it. The outings, their scenes and their rules come from LodgeCityScreen.InviteOptions (story locks, bond, hidden
    /// follow-ups); hours and routines play no part. Spend time lists his places (step 2), then the scenes there.
    ///
    /// Backdrop: the place's painting in Resources/Hearth when Muse has painted it, else a campaign background (HearthPlaces).
    /// In Act 2 the city's scenes play as flashbacks, in a warm, faded light.
    /// </summary>
    public class HearthScene
    {
        /// <summary>True while a scene plays.</summary>
        public bool Playing { get; private set; }
        /// <summary>True once the last scene was watched to the end (bond given).</summary>
        public bool Finished { get; private set; }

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
                var u = UI.Text(b.transform, under, 21, ink, TextAnchor.MiddleCenter, false, FontStyle.Bold); u.raycastTarget = false;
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
            var m = GameRoot.I.Modal(900);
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
            var m = GameRoot.I.Modal(900);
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

        /// <summary>title: over the place's name, for a scene that isn't an invitation (null: "With him"). partner: the other hero in
        /// the scene, or null. It plays in the campaign's story player (owner, 26 Dec: "the same layout as the campaign visual novel
        /// style cutscenes"); closed part way, nothing is spent.</summary>
        IEnumerator Run(CharacterData c, LodgeCityScreen.InviteOption o, string title, CharacterData partner)
        {
            Finished = false; Answer = 0;
            if (c == null || o == null || Playing || (title == null && LodgeCityScreen.InviteSpentToday)) yield break;
            Playing = true;
            StoryPlayer.Talk talk;
            var script = Script(c, o, partner, out talk);
            Color tint;
            Rect uv;
            var back = Backdrop(o, out tint, out uv) as Texture2D;
            Sprite made = null;
            if (back != null)
            {
                made = Sprite.Create(back, new Rect(uv.x * back.width, uv.y * back.height, uv.width * back.width, uv.height * back.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                script.background = made;
                // a place not painted at the scene's hour is tinted toward it, and a flashback has the warm, faded light of a memory
                talk.light = o.flashback ? tint * new Color(1f, 0.87f, 0.68f, 1f) : tint;
            }
            int choices = 0;
            talk.picked = k => { Answer = k; if (title == null) LodgeCityScreen.SaveSceneChoice(c.id, o.outing, ++choices, k); };
            var story = GameRoot.I.Story;
            if (HearthCity.On && !o.camp) AudioManager.I.PlayPlace(HearthSounds.Place(o.place));   // the scene sounds like its own place
            bool done = false;
            story.PlayTalk(script, talk, title ?? (o.flashback ? "Flashback  ·  " : "") + "With " + c.ShortName, () => done = true);
            while (!done && story.IsOpen) yield return null;
            if (GameRoot.I.Current != null) AudioManager.I.PlayPlace(GameRoot.I.Current.PlaceSound);
            Finished = done && story.Watched;
            Playing = false;
            if (made != null) UnityEngine.Object.Destroy(made);
            UnityEngine.Object.Destroy(script);
            if (!Finished || title != null) yield break;
            // watched to the end (owner, 25 Dec): today's invitation, the tick and the bond
            LodgeCityScreen.SpendInvite(c.id);
            LodgeCityScreen.MarkSceneSeen(c.id, o.outing);
            bool up = Game.AddBond(c.id, LodgeCityScreen.InviteBondGain);
            Game.Commit();
            AudioManager.I.Sfx(up ? "buff" : "heart");
            GameRoot.I.Toast("+" + LodgeCityScreen.InviteBondGain + " bond with " + c.ShortName + (up ? ". Bond rose to " + Game.Owned(c.id).bond + "! New stories may be open." : ""));
            Keepsakes.Tell(c);
        }

        /// <summary>A scene's lines as a story scene. The hero stands on the right and whoever he talks to on the left, each with a
        /// portrait on his side; alone with you he stands in the middle, there from the start. In a pair scene each comes on when he
        /// first speaks, or at the line the scene says.</summary>
        public static StoryScene Script(CharacterData c, LodgeCityScreen.InviteOption o, CharacterData partner, out StoryPlayer.Talk talk)
        {
            var t = talk = new StoryPlayer.Talk { right = c };
            var s = ScriptableObject.CreateInstance<StoryScene>();
            s.id = "hearth"; s.title = o.place; s.music = MusicTrack.None;
            t.face = l => LodgeCityScreen.GuestFace(null, l.speakerNameOverride, l.emotion);
            if (partner != null) t.size = h => h == c ? Beside(c, partner) : h == partner ? Beside(partner, c) : 1f;
            t.two = partner != null || o.lines.Exists(l => l.guest && LodgeCityScreen.GuestFace(l.who, l.name, l.mood) != null);
            var pair = o as LodgeCityScreen.PairOption;
            string waits = pair != null ? pair.enterWho : null;
            if (pair == null) { s.lines.Add(new StoryLine { kind = StoryLineKind.Stage, speaker = c, at = t.two ? "right" : "", enter = "fade", exit = "stay" }); t.branches.Add(0); }
            foreach (var l in o.lines)
            {
                bool narration = string.IsNullOrEmpty(l.who) && string.IsNullOrEmpty(l.name);
                if (waits != null && l.text.StartsWith(pair.enterLine, StringComparison.Ordinal))
                {
                    var late = Game.Card(c.id) == waits ? c : partner;
                    s.lines.Add(new StoryLine { kind = StoryLineKind.Stage, speaker = late, at = late == c ? "right" : "left", exit = "stay" }); t.branches.Add(0);
                    waits = null;
                }
                var x = new StoryLine { kind = narration ? StoryLineKind.Narrate : StoryLineKind.Say, text = l.text, emotion = l.mood };
                if (!narration)
                {
                    x.speaker = !l.guest ? c : string.IsNullOrEmpty(l.who) ? null : Game.DB.Character(l.who);
                    if (x.speaker == null || (l.guest && !string.IsNullOrEmpty(l.name))) x.speakerNameOverride = l.name;
                    x.at = !t.two ? "" : x.speaker == c ? "right" : "left";
                    if (x.speaker == c || (partner != null && x.speaker == partner)) x.exit = "stay";
                    if (waits != null && x.speaker != null && Game.Card(x.speaker.id) == waits) t.unseen.Add(x);
                }
                if (l.options != null && l.options.Length > 0)
                {
                    x.kind = StoryLineKind.Choice;
                    foreach (var a in l.options) x.choices.Add(new StoryChoice { text = a });
                }
                s.lines.Add(x); t.branches.Add(l.branch);
            }
            return s;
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
        public static float Tall(CharacterData c)
        {
            var p = HeroProfiles.Get(c.id);
            int cm, i = p != null && p.height != null ? p.height.IndexOf('(') : -1;
            return i >= 0 && int.TryParse(p.height.Substring(i + 1).Split(' ')[0], out cm) ? cm : 0f;
        }

        // ---------- backdrops ----------

        /// <summary>The backdrop for an outing: its painting (Resources/Hearth, HearthPlaces.Art) when Muse has painted it, else the
        /// campaign background that stands in. An any-time scene takes the clock's time. tint: the light that takes the picture to that hour.</summary>
        static Texture Backdrop(LodgeCityScreen.InviteOption o, out Color tint, out Rect uv) { return Backdrop(o.place, o.outing, o.Time, out tint, out uv); }

        internal static Texture Backdrop(string place, string outing, HearthPlaces.Time time, out Color tint, out Rect uv)
        {
            uv = new Rect(0, 0, 1, 1); tint = Color.white;
            var now = time != HearthPlaces.Time.Any ? time : HearthCity.Time;
            foreach (var n in HearthPlaces.Art(place, outing, now))
            {
                var own = Resources.Load<Texture2D>("Hearth/bg_" + n);
                if (own == null) continue;
                tint = HearthPlaces.Light(place, HearthPlaces.Shown(place, n), now);
                return own;
            }
            var db = Game.DB;
            if (db == null) return null;
            var key = HearthPlaces.StandIn(place, time);
            tint = HearthPlaces.Light(place, HearthPlaces.ShownStandIn(key), now);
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
