using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// A place on the Hearth's city map (beta, Kyle, 1 Jan 2027; HearthCity): its painting in the light of the hour, and whoever is
    /// there, big and close as on the Hearth. Heroes in their hours each have a line for the place; somebody with a favour asks it here;
    /// with no one else about, one of the townsfolk has a bit of news. Tap somebody to hear him; the buttons are for whoever spoke last.
    /// </summary>
    public class CityPlaceScreen : GameScreen
    {
        public override AudioClip MusicClip { get { return HearthSounds.Music(Place.art); } }
        public override AudioClip PlaceSound { get { return HearthSounds.Place(Place.art); } }

        class Somebody
        {
            public CharacterData hero; public Citizens.Type folk; public Favours.Favour favour;
            public string name, line; public int said; public float x; public RectTransform art; public Image plate;
        }

        public readonly HearthCity.Place Place;
        readonly List<Somebody> people = new List<Somebody>();
        Somebody now; RectTransform bubble, buttons; HearthScene player;
        int chat; bool skip; float W, H;

        public CityPlaceScreen(string id) { Place = HearthCity.Get(id) ?? HearthCity.Get("tavern"); }

        /// <summary>The part of the game a place leads to.</summary>
        public static void Open(HearthCity.Go go)
        {
            if (go == HearthCity.Go.Farm) GameRoot.I.Navigate(ScreenId.Farm, "lodge");
            else if (go == HearthCity.Go.Shop) GameRoot.I.Navigate(ScreenId.Shop);
            else if (go == HearthCity.Go.Room) GameRoot.I.Navigate(ScreenId.YourRoom);
            else if (go == HearthCity.Go.Court) GameRoot.I.Navigate(ScreenId.BallCourt);
            else if (go == HearthCity.Go.Kitchen)
            {
                if (!Unlocks.Has(Feature.Farm)) Unlocks.Gate(Feature.Farm); else FarmUI.Kitchen();
            }
        }

        public override void Build()
        {
            people.Clear(); now = null; bubble = null; buttons = null; player = null; chat++;
            W = root.rect.width > 300f ? root.rect.width : 1920f; H = root.rect.height > 300f ? root.rect.height : 1080f;
            Gather();
            Backdrop();
            float step = W / Mathf.Max(1, people.Count);
            for (int i = 0; i < people.Count; i++) { people[i].x = people.Count == 1 ? W * 0.5f : step * (i + 0.5f); Stand(people[i], i); }
            foreach (var s in people) Plate(s);
            Bars();
            int first = HearthCity.FindsLeft, found = 0;
            foreach (var s in people) if (s.hero != null && s.favour == null) found = Mathf.Max(found, HearthCity.Find(s.hero));
            if (found > 0 && first > 0) GameRoot.I.Toast("You found him here: +" + HearthCity.FindBond + " bond  ·  " + found + " of " + HearthCity.FindsADay + " today");
            if (!Overhear() && people.Count > 0) Speak(people[0]);
        }

        void Gather()
        {
            int roll = HearthDay.Roll("city:" + Place.id);
            foreach (var c in HearthCity.Here(Place)) if (people.Count < 3) people.Add(new Somebody { hero = c, name = c.ShortName, said = roll });
            foreach (var f in HearthCity.Asking(Place))
            {
                if (people.Count >= 3 && string.IsNullOrEmpty(f.hero)) people.RemoveAt(2);   // whoever asks is never left out
                var hero = string.IsNullOrEmpty(f.hero) ? null : Game.DB.Character(f.hero);
                var there = hero != null ? people.Find(s => s.hero != null && Game.Card(s.hero.id) == Game.Card(hero.id)) : null;
                if (there != null) { there.favour = f; there.line = f.ask; people.Remove(there); people.Insert(0, there); continue; }   // he's here in his own hours, and asks
                people.Add(new Somebody { favour = f, hero = hero, folk = hero == null ? Favours.Look(StoryPlayer.NpcKey(f.asker)) : null, name = Favours.AskerName(f), line = f.ask });
            }
            // somebody you've helped is a regular here now (but the tavern keeper is Nsaku himself)
            var helped = Favours.Helped(Place.names).FindAll(f => f.id != "supper" || !people.Exists(s => s.hero != null && Game.Card(s.hero.id) == "griff"));
            if (people.Count < 2 && Place.open && helped.Count > 0)
            {
                var f = helped[roll % helped.Count]; var say = Favours.After(f.id);
                people.Add(new Somebody { folk = Favours.Look(StoryPlayer.NpcKey(f.asker)), name = Favours.AskerName(f), line = say[roll / 7 % say.Length] });
            }
            if (people.Count > 0 || !Place.open) return;
            Citizens.Type who; string title, news;
            if (LodgeCityScreen.TownNews(roll, out who, out title, out news)) people.Add(new Somebody { folk = who, name = title, line = news });
        }

        /// <summary>The place's painting; a hero at a part of it with a painting of its own shows that one (the rooftops over the market).</summary>
        void Backdrop()
        {
            Color light; Rect uv;
            var art = HearthScene.Backdrop(Place.art, "", HearthCity.Time, out light, out uv);
            var holder = UI.Fill(UI.Node("Backdrop", root)); holder.gameObject.AddComponent<RectMask2D>();
            if (art == null) { UI.Cover(holder, InteractRoomScreen.Background(), Color.white); return; }
            var raw = UI.Node("Art", holder).gameObject.AddComponent<RawImage>();
            raw.texture = art; raw.uvRect = uv; raw.color = light; raw.raycastTarget = false;
            tone = Color.Lerp(Color.white, light, 0.35f);
            var fit = raw.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = art.width * uv.width / Mathf.Max(1f, art.height * uv.height);
            var shade = UI.Image(root, Color.white, UI.White, "Shade"); shade.raycastTarget = false;
            UI.Fill(shade.rectTransform);
            var g = shade.gameObject.AddComponent<UIGradient>(); g.top = new Color(0f, 0f, 0f, 0f); g.bottom = new Color(0.06f, 0.03f, 0.02f, 0.42f);
        }
        Color tone = Color.white;

        void Stand(Somebody s, int i)
        {
            Action tap = () => Speak(s);
            if (s.hero != null)
            {
                var h = Game.Owned(s.hero.id); int costume = h != null ? h.costume : 0;
                var portrait = s.hero.GetPortrait(costume);
                var cut = portrait != null ? Resources.Load<Sprite>("HomeCutouts/" + portrait.name) : null;
                float size = Mathf.Min(H * 0.8f, people.Count == 1 ? 860f : Mathf.Min(760f, W / people.Count * 1.12f));
                var body = HearthFit.Body(portrait != null ? portrait.name : null);
                var stand = UI.Node("Stand_" + s.hero.id, root);
                stand.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(Mathf.RoundToInt(size * 0.09f), 0);
                var art = cut != null ? HomeScreen.CutoutArt(stand, cut, s.hero.GetTint(costume)) : UI.FadedArt(stand, portrait, s.hero.GetTint(costume));
                UI.Fill(art.rectTransform);
                // his body's middle on his spot, not his picture's
                UI.Place(stand, Vector2.zero, new Vector2(0.5f, 0), new Vector2(s.x - ((body.x + body.y) * 0.5f - 0.5f) * size, 0), new Vector2(size, size));
                UI.Click(art, tap);
                s.art = stand;
                return;
            }
            var full = s.folk != null ? Citizens.Full(s.folk.key) : null;
            if (full == null) return;
            float fh = (H - 330f) * Mathf.Clamp(s.folk.height / 1.9f, 0.62f, 1f);
            var img = UI.Image(root, tone, full, "Folk"); img.preserveAspect = true;
            UI.Place(img.rectTransform, Vector2.zero, new Vector2(0.5f, 0), new Vector2(s.x, 126), new Vector2(fh * full.rect.width / Mathf.Max(1f, full.rect.height), fh));
            UI.Click(img, tap);
            s.art = img.rectTransform;
        }

        void Plate(Somebody s)
        {
            s.plate = UI.Image(root, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.9f), UI.Pill, "Plate");
            UI.Trim(s.plate, s.favour != null ? UI.GoldBright : UI.SandstoneDark);
            UI.Place(s.plate.rectTransform, Vector2.zero, new Vector2(0.5f, 0), new Vector2(s.x, 132), new Vector2(330, 60));
            UI.Click(s.plate, () => Speak(s));
            var nm = UI.Text(s.plate.transform, s.name, 26, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(nm.rectTransform, 20, 0, 20, 2);
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 16; nm.resizeTextMaxSize = 26;
            var news = s.favour != null ? HearthDay.News.Favour : s.hero != null ? HearthDay.For(s.hero) : HearthDay.News.None;
            if (news == HearthDay.News.None || (s.favour == null && !HearthDay.SceneNow(s.hero))) return;
            var tag = UI.Image(s.plate.transform, UI.Red, UI.Pill, "New"); tag.raycastTarget = false; UI.Trim(tag, UI.GoldBright);
            UI.Place(tag.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(116, 34));
            var tt = UI.Text(tag.transform, HearthDay.Label(news), 20, UI.Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold); UI.Fill(tt.rectTransform, 6, 0, 6, 2);
        }

        void Bars()
        {
            var back = UI.Button(root, "‹ City", () => { if (player == null || !player.Playing) GameRoot.I.Navigate(ScreenId.HearthMap); }, BtnStyle.Dark, 30);
            UI.Place((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -16), new Vector2(210, 100));
            var plate = UI.Image(root, new Color(0.07f, 0.045f, 0.03f, 0.84f), UI.Pill, "Title"); plate.raycastTarget = false;
            UI.Place(plate.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(262, -16), new Vector2(Mathf.Min(560f, W - 262f - 590f), 100));
            var t = UI.Text(plate.transform, Place.name, 36, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Fill(t.rectTransform, 24, 0, 24, 2);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 20; t.resizeTextMaxSize = 36;
        }

        /// <summary>What you can do with whoever spoke last, and what the place leads to.</summary>
        void Buttons()
        {
            if (buttons != null) UnityEngine.Object.Destroy(buttons.gameObject);
            var list = new List<KeyValuePair<string, Action>>();
            var s = now;
            if (s != null && s.favour != null) list.Add(new KeyValuePair<string, Action>("Help", () => FavoursUI.Ask(s.favour, Send, false)));
            else if (s != null && s.hero != null)
            {
                bool news = HearthDay.SceneNow(s.hero);
                list.Add(new KeyValuePair<string, Action>("Spend time" + (news ? "  (new)" : ""), () => SpendTime(s.hero)));
                list.Add(new KeyValuePair<string, Action>("Talk", () => GameRoot.I.Navigate(ScreenId.InteractRoom, s.hero)));
            }
            if (Place.go != HearthCity.Go.None) list.Add(new KeyValuePair<string, Action>(Place.go == HearthCity.Go.Farm ? "Open the farm" : Place.go == HearthCity.Go.Kitchen ? "Open the kitchen" : Place.go == HearthCity.Go.Court ? "Play ball" : "Open the shop", () => { if (Place.go == HearthCity.Go.Court && s != null && s.hero != null && Game.Owned(s.hero.id) != null) GameRoot.I.Navigate(ScreenId.BallCourt, s.hero); else Open(Place.go); }));   // whoever is at the court is who you play
            if (Fishing.From(Place)) list.Add(new KeyValuePair<string, Action>("Go fishing", () => GameRoot.I.Navigate(ScreenId.Fishing, Place.id)));
            if (Place.id == "tavern" && LiarsBeans.Open) list.Add(new KeyValuePair<string, Action>("Liar\u2019s Beans", () => GameRoot.I.Navigate(ScreenId.LiarsBeans)));
            if (Place.id == "courtyard" && TurkeyRoundup.Tochin != null) list.Add(new KeyValuePair<string, Action>("Turkey Roundup", () => GameRoot.I.Navigate(ScreenId.TurkeyRoundup)));
            if ((Place.id == "tavern" || Place.id == "hild") && FollowTheBean.Ladder().Count > 0) list.Add(new KeyValuePair<string, Action>("Follow the Bean", () => GameRoot.I.Navigate(ScreenId.FollowTheBean)));
            if (Place.id == "steps" && DrumCircle.Ladder().Count > 0) list.Add(new KeyValuePair<string, Action>("Drum Circle", () => GameRoot.I.Navigate(ScreenId.DrumCircle)));
            if (Place.id == "mural" && NilosMural.Nilo != null) list.Add(new KeyValuePair<string, Action>("Nilo's Mural", () => GameRoot.I.Navigate(ScreenId.Mural)));
            if (Place.id == "herbs" && ThirstyGarden.Mazatl != null) list.Add(new KeyValuePair<string, Action>("Thirsty Garden", () => GameRoot.I.Navigate(ScreenId.ThirstyGarden)));
            float w = 320f, gap = 16f;
            buttons = UI.Node("Buttons", root);
            UI.Place(buttons, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(Mathf.Max(1, list.Count) * (w + gap), 104));
            for (int i = 0; i < list.Count; i++)
            {
                var go = list[i].Value;
                var b = UI.Button(buttons, list[i].Key, () => { if (player == null || !player.Playing) go(); }, i == 0 ? BtnStyle.Gold : BtnStyle.Dark, 30);
                UI.Place((RectTransform)b.transform, Vector2.zero, Vector2.zero, new Vector2(i * (w + gap) + gap * 0.5f, 0), new Vector2(w, 104));
            }
        }

        // ---------- talk ----------

        void Speak(Somebody s)
        {
            if (player != null && player.Playing) return;
            bool other = now != s; now = s;
            Lit(s);
            string line = s.line ?? HearthCity.Line(s.hero, Place, s.said++);
            if (other || buttons == null) Buttons();
            GameRoot.I.StartCoroutine(Say(++chat, s, line));
        }

        /// <summary>Two heroes here who have a written exchange (the one for the fire) are at it as you come in; then you can tap either.</summary>
        bool Overhear()
        {
            for (int i = 0; i < people.Count; i++)
                for (int j = i + 1; j < people.Count; j++)
                {
                    var a = people[i]; var b = people[j];
                    if (a.hero == null || b.hero == null || a.favour != null || b.favour != null) continue;
                    var said = LodgeCityScreen.PairBanter(a.hero, b.hero, HearthDay.Roll("banter"));
                    if (said == null || said.Count == 0) continue;
                    GameRoot.I.StartCoroutine(Exchange(++chat, said, a, b));
                    return true;
                }
            return false;
        }

        IEnumerator Exchange(int id, List<HearthDay.Said> said, Somebody a, Somebody b)
        {
            for (int i = 0; i < said.Count; i++)
            {
                var s = said[i].who == a.hero ? a : b;
                now = s; Lit(s); Buttons();
                yield return Say(id, s, said[i].line);
                float until = Time.unscaledTime + 1.6f + said[i].line.Length * 0.02f; skip = false;
                while (i < said.Count - 1 && Current(id) && Time.unscaledTime < until && !skip) yield return null;   // a tap on the bubble moves on
                if (!Current(id)) yield break;
            }
        }

        void Lit(Somebody s)
        {
            foreach (var p in people) if (p.plate != null) p.plate.color = p == s && people.Count > 1 ? new Color(0.24f, 0.17f, 0.1f, 0.95f) : new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.9f);
        }

        bool Current(int id) { return id == chat && root != null; }

        IEnumerator Say(int id, Somebody s, string line)
        {
            if (bubble != null) UnityEngine.Object.Destroy(bubble.gameObject);
            bubble = null;
            if (string.IsNullOrEmpty(line)) yield break;
            while (Current(id) && (GameRoot.I.ModalOpen || GameRoot.I.OverlayOpen)) yield return null;
            if (!Current(id)) yield break;
            float bw = line.Length > 110 ? 860f : 640f, bh = line.Length > 110 ? 164f : 124f;
            var img = UI.Image(root, new Color32(255, 248, 234, 240), UI.ParchmentTablet, "Bubble");
            bubble = img.rectTransform;
            UI.Place(bubble, new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(Mathf.Clamp(s.x, bw * 0.5f + 24f, W - bw * 0.5f - 24f), -136f), new Vector2(bw, bh));
            UI.Trim(img, UI.Sandstone); UI.BubblePaper(img, bh); UI.NameTag(img, s.name);
            var text = UI.Text(bubble, "", 27, new Color32(42, 26, 16, 255), TextAnchor.UpperLeft, true, FontStyle.Italic);
            UI.Fill(text.rectTransform, 42, 28, 42, 16);
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 18; text.resizeTextMaxSize = 27;
            UI.Click(img, () => skip = true, false);
            skip = false;
            var voice = s.hero != null ? s.hero : s.folk != null ? Citizens.Voice(s.folk) : null;
            bool spoken = voice != null && Voice.Speak(voice, line, VoiceMood.Happy);
            for (int i = 1; i <= line.Length && !skip; i++)
            {
                if (!Current(id) || text == null) yield break;
                text.text = line.Substring(0, i);
                if (Voice.SpeechSounds && !spoken && voice != null && i % 3 == 0) AudioManager.I.Sfx("blip", voice.voicePitch);
                yield return new WaitForSecondsRealtime(0.022f);
            }
            if (Current(id) && text != null) text.text = line;   // it stays until somebody else is tapped
        }

        // ---------- scenes and favours, as on the Hearth ----------

        void SpendTime(CharacterData c)
        {
            HearthDay.Looked(c);
            HearthScene.ShowInvites(c, () => LodgeCityScreen.InviteOptions(c.id), o => GameRoot.I.StartCoroutine(PlayScene(c, o)), p => GameRoot.I.StartCoroutine(PlayScene(c, p)));
        }

        void Hush() { chat++; if (bubble != null) UnityEngine.Object.Destroy(bubble.gameObject); bubble = null; }

        IEnumerator PlayScene(CharacterData c, LodgeCityScreen.InviteOption o)
        {
            if (player != null && player.Playing) yield break;
            Hush();
            var p = player = new HearthScene();
            var pair = o as LodgeCityScreen.PairOption;
            yield return pair != null ? p.PlayPair(c, pair) : p.Play(c, o);
            if (p.Finished) Again();
        }

        void Send(Favours.Favour f, List<CharacterData> who) { GameRoot.I.StartCoroutine(PlayFavour(f, who)); }

        IEnumerator PlayFavour(Favours.Favour f, List<CharacterData> who)
        {
            if (player != null && player.Playing) yield break;
            var said = Favours.Send(f, who);
            if (said == null) yield break;
            Hush();
            var p = player = new HearthScene();
            yield return p.PlayFavour(who[0], who.Count > 1 ? who[1] : null, f.place, f.title, Favours.Scene(f, who));
            int extra = Favours.Answer(f, p.Answer);
            AudioManager.I.Sfx("heart");
            GameRoot.I.Toast(said + (extra > 0 ? "  ·  +" + extra + " beans" : ""));
            Again();
        }

        /// <summary>The bond, the news and who is here have changed: draws the place again, or goes back to the map when nobody is left.</summary>
        void Again()
        {
            if (root == null || GameRoot.I.CurrentId != ScreenId.CityPlace) return;
            if (!Place.open && HearthCity.Here(Place).Count == 0 && HearthCity.Asking(Place).Count == 0) GameRoot.I.Navigate(ScreenId.HearthMap);
            else GameRoot.I.Navigate(ScreenId.CityPlace, Place.id);
        }

        public override void Update()
        {
            float t = Time.unscaledTime;
            foreach (var s in people) if (s.art != null) s.art.localScale = new Vector3(1f, 1f + 0.006f * Mathf.Sin(t * 1.7f + s.x * 0.01f), 1f);   // breathing
        }
    }
}
