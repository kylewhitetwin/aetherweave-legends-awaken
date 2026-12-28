using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// One Cut, full screen (The Gate That Knocks, Lin's event, 28 Dec 2026). The rules are in OneCutGame. Lin stands in the
    /// middle with his sword sheathed; bats come out of the mist from the sides, and the sky turns from night to first light as the
    /// watch goes on. Muse's pictures: Resources/EventGame/cut_* (lin_ready, lin_cut, lin_late, bat, bat_glow, bat_top,
    /// bat_bottom, slash, firefly, mist, mist_near).
    /// </summary>
    public class OneCutScreen : GameScreen
    {
        /// <summary>The level to play next (0 to 2), set by the event's page.</summary>
        [AutoStaticsCleanup] public static int Level;
        static OneCutGame.Level L { get { return OneCutGame.Levels[Mathf.Clamp(Level, 0, OneCutGame.Levels.Length - 1)]; } }
        readonly EventData e;
        OneCutGame game;
        RowPad pad;
        RectTransform field, lin, start;
        Image linImg, dawn, veil, flash, wayFill;
        Text countText, perfectText, note;
        readonly RectTransform[] mist = new RectTransform[4];
        readonly Dictionary<OneCutGame.Bat, RectTransform> shown = new Dictionary<OneCutGame.Bat, RectTransform>();
        readonly Dictionary<OneCutGame.Fly, RectTransform> lights = new Dictionary<OneCutGame.Fly, RectTransform>();
        float count, noteLeft, flashNow, pose, facing = 1f, veilNow = 0.5f, light;
        bool finished;

        const float LinY = 330f, HitY = 440f, Near = 150f;   // where he stands, and where the bats meet his sword

        public OneCutScreen(EventData e) { this.e = e; }
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return e != null ? e.music : null; } }

        static Sprite Art(string name) { return Resources.Load<Sprite>("EventGame/cut_" + name); }
        static void Low(RectTransform rt, Vector2 size, Vector2 pos) { FeatherCatchScreen.Low(rt, size, pos); }

        public override void Build()
        {
            if (e == null) { GameRoot.I.Navigate(ScreenId.Events); return; }
            game = null; finished = false; shown.Clear(); lights.Clear(); count = noteLeft = flashNow = pose = light = 0f; facing = 1f; veilNow = 0.5f;
            var back = Art("mist");
            UI.Cover(root, back != null ? back : e.background, back != null ? Color.white : new Color(0.5f, 0.55f, 0.7f, 1f));
            dawn = UI.Image(root, new Color(1f, 0.72f, 0.45f, 0f), UI.White, "Dawn"); UI.Fill(dawn.rectTransform); dawn.raycastTarget = false;
            field = UI.Fill(UI.Node("Field", root));
            var linNode = UI.Node("Lin", field); lin = linNode; Low(lin, new Vector2(640, 640), new Vector2(0, LinY));
            var ready = Art("lin_ready");
            linImg = UI.Image(lin, Color.white, ready != null ? ready : e.featuredHero != null ? e.featuredHero.portrait : UI.Circle, "Art"); linImg.preserveAspect = true; linImg.raycastTarget = false; UI.Fill(linImg.rectTransform);
            // the mist in front, which hides the bats until they're close
            var near = Art("mist_near");
            for (int i = 0; i < mist.Length; i++)
            {
                var m = UI.Image(field, new Color(0.86f, 0.9f, 1f, 0.6f), near != null ? near : UI.Soft, "Mist"); m.raycastTarget = false;
                Low(m.rectTransform, new Vector2(2100, 620), new Vector2(0, 250 + i * 150)); mist[i] = m.rectTransform;
            }
            veil = UI.Image(field, new Color(0.75f, 0.82f, 0.95f, 0.08f), UI.White, "Veil"); UI.Fill(veil.rectTransform); veil.raycastTarget = false;
            var hit = UI.Image(root, new Color(0, 0, 0, 0.001f), UI.White, "Touch"); UI.Fill(hit.rectTransform); hit.raycastTarget = true;
            pad = hit.gameObject.AddComponent<RowPad>();
            BuildHud();
            flash = UI.Image(root, new Color(1f, 1f, 1f, 0f), UI.White, "Flash"); UI.Fill(flash.rectTransform); flash.raycastTarget = false;
            BuildStart();
            Draw(0f);
        }

        void BuildHud()
        {
            var back = UI.Button(root, "‹ Back", Leave, BtnStyle.Dark, 30);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -22), new Vector2(210, 100));
            countText = UI.Text(root, "", 64, UI.Gold, TextAnchor.UpperCenter, true, FontStyle.Bold); countText.raycastTarget = false; UI.Shadow(countText, 4);
            UI.Place(countText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(800, 80));
            perfectText = UI.Text(root, "", 32, UI.Parchment, TextAnchor.UpperCenter, true, FontStyle.Bold); perfectText.raycastTarget = false; UI.Shadow(perfectText, 3);
            UI.Place(perfectText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(800, 44));
            var line = UI.Node("Way", root);
            line.anchorMin = new Vector2(0, 1); line.anchorMax = Vector2.one; line.pivot = new Vector2(0.5f, 1); line.sizeDelta = new Vector2(0, 10); line.anchoredPosition = Vector2.zero;
            wayFill = Widgets.Bar(line, 0, UI.Gold, 10); UI.Fill(wayFill.transform.parent.GetComponent<RectTransform>());
            note = UI.Text(root, "", 58, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold); note.raycastTarget = false; UI.Shadow(note, 4);
            UI.Place(note.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 270), new Vector2(1500, 90));
        }

        void BuildStart()
        {
            var panel = UI.Panel(root, new Color32(25, 20, 17, 235));
            start = panel.rectTransform;
            UI.Place(start, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180, 560));
            UI.VLayout(panel, 14, 34, TextAnchor.UpperCenter);
            UI.Size(UI.Text(start, e.miniGameName + "  ·  " + L.name, 56, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold), -1, 72);
            string tricks = Level == 0 ? "" : Level == 1 ? "\nSome bats stop in the air first. Leave the fireflies alone: they'd like to sit on his sword." : "\nSome stop, and some swerve and come back. Wait for the drum. Leave the fireflies alone.";
            UI.Size(UI.Text(start, "Tap anywhere to cut a bat just before it reaches Lin.\nIts eyes glow, and the drum beats once, when it means it.\nOne life. A cut at nothing costs him half a second." + tricks, 30, UI.Parchment, TextAnchor.MiddleCenter), -1, 250);
            var row = UI.Node("Row", start); UI.Size(row, -1, 112); UI.HLayout(row, 16, 0, TextAnchor.MiddleCenter);
            UI.Size(UI.Button(row, "Start", Begin, BtnStyle.Gold, 38), 340, 112);
        }

        void Leave() { if (finished || game == null) { Go(); return; } GameRoot.I.Confirm("Stop here?", "This watch won't count.", "Stop", Go, "Keep watch"); }
        void Go() { EventScreen.StartTab = 2; GameRoot.I.Navigate(ScreenId.Event, e); }

        void Begin()
        {
            if (start != null) { Object.Destroy(start.gameObject); start = null; }
            game = new OneCutGame(System.Environment.TickCount, Level);
            pad.TakeTaps(); count = 1f; Note("Listen...", 1.4f); AudioManager.I.Sfx("page");
        }

        void Note(string text, float seconds) { note.text = text; noteLeft = seconds; }
        static bool Down(KeyCode k) { try { return Input.GetKeyDown(k); } catch (System.InvalidOperationException) { return false; } }

        public override void Update()
        {
            if (lin == null || pad == null) return;
            float dt = Mathf.Min(0.04f, Time.unscaledDeltaTime);
            if (noteLeft > 0f) { noteLeft -= dt; note.color = new Color(UI.GoldLight.r, UI.GoldLight.g, UI.GoldLight.b, Mathf.Clamp01(noteLeft * 3f)); } else if (note.text != "") note.text = "";
            if (flashNow > 0f) { flashNow = Mathf.Max(0f, flashNow - dt * 4f); flash.color = new Color(flash.color.r, flash.color.g, flash.color.b, flashNow * 0.35f); }
            int taps = pad.TakeTaps();
            if (game == null || finished || GameRoot.I.ModalOpen) { Draw(game == null || finished ? dt : 0f); return; }   // "Stop here?" holds the watch
            if (count > 0f) { count -= dt; Draw(dt); return; }
            if (Down(KeyCode.Space)) taps++;
            // the tap first: it was made at what the player saw
            var seen = new List<OneCutGame.Event>();
            for (int i = 0; i < taps; i++) { game.Tap(); seen.AddRange(game.events); }
            game.Step(dt); seen.AddRange(game.events);
            foreach (var ev in seen) React(ev);
            Draw(dt);
            if (game.Over) End();
        }

        /// <summary>Where a bat p of the way out is: 0 on his sword, 1 off in the mist.</summary>
        static Vector2 At(OneCutGame.Bat b) { return new Vector2(b.side * (Near + b.p * 1050f), HitY + Mathf.Sin(b.p * 2.6f) * (150f + 40f * Mathf.Sin(b.seed)) + Mathf.Sin(Time.unscaledTime * 5f + b.seed) * 14f * b.p); }
        static float Size(OneCutGame.Bat b) { return Mathf.Lerp(330f, 170f, Mathf.Clamp01(b.p)); }

        void Draw(float dt)
        {
            // the watch turns to morning
            light = Mathf.MoveTowards(light, game == null ? 0f : game.Won ? 1f : game.Share * 0.7f, dt * 0.25f);
            dawn.color = new Color(1f, 0.74f, 0.5f, light * 0.34f);
            bool clear = game != null && game.clearLeft > 0f;
            veilNow = Mathf.MoveTowards(veilNow, clear || (game != null && game.Won && !game.Beyond) ? 0f : 1f, dt * 1.5f);
            veil.color = new Color(0.75f, 0.82f, 0.95f, 0.1f * veilNow);
            for (int i = 0; i < mist.Length; i++)
            {
                float w = 1500f; int side = i % 2 == 0 ? -1 : 1;
                mist[i].anchoredPosition = new Vector2(side * (920f + (1f - veilNow) * w) + Mathf.Sin(Time.unscaledTime * 0.25f + i * 1.9f) * 120f, 250f + i * 150f);
                mist[i].GetComponent<Image>().color = new Color(0.86f, 0.9f, 1f, 0.62f * veilNow);
            }
            pose = Mathf.Max(0f, pose - dt);
            string want = game != null && game.late && game.busy > 0f ? "lin_late" : pose > 0f ? "lin_cut" : "lin_ready";
            var art = Art(want); if (art != null && linImg.sprite != art) linImg.sprite = art;
            lin.localScale = new Vector3(facing, 1f, 1f);
            if (game == null) return;

            OneCutGame.Bat next = null;
            foreach (var b in game.bats)
            {
                if (b.age < 0f) continue;
                RectTransform rt; if (!shown.TryGetValue(b, out rt)) { rt = Make(b); shown[b] = rt; }
                rt.anchoredPosition = At(b); float s = Size(b) / 330f, flap = 1f + 0.07f * Mathf.Sin(Time.unscaledTime * 22f + b.seed);
                rt.localScale = new Vector3(s * b.side * -1f, s * flap, 1f);
                rt.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01((1.02f - b.p) * (clear ? 9f : 3.2f));
                rt.GetChild(1).gameObject.SetActive(b.Striking);
                if (b.Striking && (next == null || b.Left < next.Left)) next = b;
            }
            if (next != null && pose <= 0f && !game.late) facing = next.side;
            Sweep(shown, b => b.gone || !game.bats.Contains(b));
            foreach (var f in game.flies)
            {
                RectTransform rt;
                if (!lights.TryGetValue(f, out rt)) { rt = UI.Node("Firefly", field); Low(rt, new Vector2(150, 150), Vector2.zero); var im = UI.Image(rt, Color.white, Art("firefly") != null ? Art("firefly") : UI.Soft, "Art"); im.raycastTarget = false; UI.Fill(im.rectTransform); lights[f] = rt; }
                float k = Mathf.Clamp01(f.age / Mathf.Max(0.1f, f.life)); var home = new Vector2(facing * 120f, 250f); var far = new Vector2(f.side * 700f, 900f);
                rt.anchoredPosition = Vector2.Lerp(far, home, Mathf.SmoothStep(0f, 1f, k)) + new Vector2(Mathf.Sin(Time.unscaledTime * 1.7f + f.seed) * 60f, Mathf.Cos(Time.unscaledTime * 2.1f + f.seed) * 34f) * (1f - k);
                rt.SetAsLastSibling();
            }
            Sweep(lights, f => f.gone || !game.flies.Contains(f));
            countText.text = game.Beyond ? "Score " + game.Score : (L.bats - game.cuts) + (L.bats - game.cuts == 1 ? " bat to go" : " bats to go");
            perfectText.text = game.Beyond ? game.cuts + " bats" : "Perfect cuts  " + game.perfects + " / " + L.perfects;
            perfectText.color = game.perfects >= L.perfects ? UI.GoldBright : UI.Parchment;
            wayFill.fillAmount = game.Share;
        }

        static void Sweep<T>(Dictionary<T, RectTransform> d, System.Predicate<T> done)
        {
            List<T> out_ = null;
            foreach (var kv in d) if (done(kv.Key)) (out_ ?? (out_ = new List<T>())).Add(kv.Key);
            if (out_ != null) foreach (var k in out_) { if (d[k] != null) Object.Destroy(d[k].gameObject); d.Remove(k); }
        }

        RectTransform Make(OneCutGame.Bat b)
        {
            var rt = UI.Node("Bat", field); Low(rt, new Vector2(330, 330), Vector2.zero);
            rt.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            foreach (var n in new[] { "bat", "bat_glow" })
            {
                var a = Art(n); var i = UI.Image(rt, a != null ? Color.white : n == "bat" ? new Color(0.5f, 0.52f, 0.6f, 1f) : Color.white, a != null ? a : UI.Circle, n); i.preserveAspect = true; i.raycastTarget = false; UI.Fill(i.rectTransform);
            }
            // the sign to watch for: both eyes blaze, big enough to see at a glance on a phone
            var glow = rt.GetChild(1);
            for (int side = -1; side <= 1; side += 2)
                foreach (var part in new[] { new Vector2(130, 0.75f), new Vector2(46, 1f) })
                {
                    var g = UI.Image(glow, new Color(1f, part.x > 100f ? 0.78f : 0.97f, part.x > 100f ? 0.3f : 0.8f, part.y), UI.Soft, "Eye"); g.raycastTarget = false;
                    UI.Place(g.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(side * 15.5f, 18f), new Vector2(part.x, part.x));
                }
            rt.SetSiblingIndex(lin.GetSiblingIndex() + 1);   // in front of Lin, behind the mist
            return rt;
        }

        void React(OneCutGame.Event ev)
        {
            switch (ev.what)
            {
                case OneCutGame.What.Drum: AudioManager.I.Sfx("impact", 0.7f); break;
                case OneCutGame.What.Lunge: AudioManager.I.Sfx("whoosh", 1.2f); break;
                case OneCutGame.What.Cut: Slash(ev.bat, false); AudioManager.I.Sfx("swing"); Pad.Rumble(0.1f, 0.2f, 0.05f); break;
                case OneCutGame.What.Perfect: Slash(ev.bat, true); AudioManager.I.Sfx("crit"); Pad.PerfectHit(); Flash(Color.white, 0.8f); break;
                case OneCutGame.What.Clear: Note("The mist clears", 1.4f); AudioManager.I.Sfx("reveal3"); break;
                case OneCutGame.What.Miss: pose = 0.12f; AudioManager.I.Sfx("whoosh"); break;
                case OneCutGame.What.Firefly: Pop("+" + OneCutGame.FlyPoints, UI.GoldLight, 46, new Vector2(facing * 120f, 320f)); AudioManager.I.Sfx("heart"); break;
                case OneCutGame.What.FireflyCut: pose = 0.12f; Pop("Oh, no.", UI.Parchment, 40, new Vector2(facing * 120f, 380f)); AudioManager.I.Sfx("debuff"); break;
                case OneCutGame.What.Hit: Flash(new Color(1f, 0.25f, 0.2f), 1f); AudioManager.I.Sfx("hit"); Pad.Rumble(0.4f, 0.3f, 0.2f); break;
                case OneCutGame.What.Won: Note("First light", 2f); break;
            }
        }

        void Flash(Color c, float k) { flashNow = k; flash.color = new Color(c.r, c.g, c.b, 0f); }

        /// <summary>The bat comes apart along the cut; after a perfect one the halves drift.</summary>
        void Slash(OneCutGame.Bat b, bool perfect)
        {
            facing = b.side; pose = 0.24f; var at = At(b); float size = Size(b), time = perfect ? 0.95f : 0.45f;
            var arc = Art("slash");
            if (arc != null)
            {
                var sl = UI.Image(field, Color.white, arc, "Slash"); sl.raycastTarget = false; Low(sl.rectTransform, new Vector2(620, 310), new Vector2(b.side * 170f, HitY)); sl.rectTransform.localScale = new Vector3(b.side, 1f, 1f);
                UI.Tween(0.22f, k => { if (sl != null) sl.color = new Color(1f, 1f, 1f, 1f - k); }, () => { if (sl != null) Object.Destroy(sl.gameObject); });
            }
            for (int h = 0; h < 2; h++)
            {
                var a = Art(h == 0 ? "bat_top" : "bat_bottom"); if (a == null) continue;
                var im = UI.Image(field, Color.white, a, "Half"); im.raycastTarget = false; im.preserveAspect = true; Low(im.rectTransform, new Vector2(size, size), at);
                float up = h == 0 ? 1f : -1f, turn = up * -b.side * 34f;
                UI.Tween(time, k =>
                {
                    if (im == null) return;
                    im.rectTransform.anchoredPosition = at + new Vector2(b.side * -60f * k, up * 90f * k - 130f * k * k); im.rectTransform.localEulerAngles = new Vector3(0, 0, turn * k);
                    im.color = new Color(1f, 1f, 1f, 1f - k * k);   // and they turn back into mist
                }, () => { if (im != null) Object.Destroy(im.gameObject); });
            }
            Pop(perfect ? "Perfect!" : "Cut", perfect ? UI.GoldBright : UI.Parchment, perfect ? 56 : 36, at + new Vector2(0f, 190f));
        }

        void Pop(string text, Color c, int size, Vector2 at)
        {
            var t = UI.Text(field, text, size, c, TextAnchor.MiddleCenter, true, FontStyle.Bold); t.raycastTarget = false; UI.Shadow(t, 3);
            var rt = t.rectTransform; Low(rt, new Vector2(500, 90), at);
            UI.Tween(0.7f, k => { if (t == null) return; rt.anchoredPosition = at + new Vector2(0f, 70f * k); t.color = new Color(c.r, c.g, c.b, 1f - k * k); }, () => { if (t != null) Object.Destroy(t.gameObject); });
        }

        void End()
        {
            finished = true;
            bool won = game.Won && !game.Beyond; int before = EventSys.LevelBest(e, Level); bool nextShut = Level < 2 && EventSys.Save(e).miniLevel <= Level;
            var lines = EventSys.SubmitRun(e, Level, game.Score, won, won && game.Clean);
            AudioManager.I.Sfx(won || lines.Count > 0 ? "victory" : "defeat");
            var m = GameRoot.I.Modal(1200);
            GameRoot.ModalTitle(m, won ? "It's morning." : game.Beyond ? "Enough for one night" : "One got through");
            GameRoot.ModalText(m, L.name + "   ·   Score  <b>" + game.Score + "</b>" + (game.Score > before ? "   New best!" : "   Best " + before) + "\nBats  <b>" + game.cuts + "</b>" + (game.Beyond ? "" : " / " + L.bats) + "   ·   Perfect cuts  <b>" + game.perfects + "</b>", 30, UI.Ink);
            if (lines.Count > 0) GameRoot.ModalText(m, "<b>Prizes</b>\n" + string.Join("\n", lines.ToArray()), 26, UI.Green);
            if (won && nextShut) GameRoot.ModalText(m, "<b>" + OneCutGame.Levels[Level + 1].name + " is open!</b>  \"" + OneCutGame.Levels[Level + 1].line + "\"", 28, UI.GoldLight);
            if (won && !game.Clean && !EventSys.PrizeTaken(e, Level, true)) GameRoot.ModalText(m, "Next prize: win it with " + L.perfects + " perfect cuts. Wait until the bat is almost on him.", 24, UI.Parchment);
            var row = GameRoot.ButtonRow(m);
            bool onward = won && Level < 2;
            if (onward) UI.Size(UI.Button(row, OneCutGame.Levels[Level + 1].name, () => { GameRoot.I.CloseModal(); Level++; Rebuild(); }, BtnStyle.Gold), 240, 66);
            if (won && Level == 2) UI.Size(UI.Button(row, "Keep cutting", () => { GameRoot.I.CloseModal(); finished = false; game.KeepOn(); pad.TakeTaps(); count = 0.6f; Note("Again.", 1.2f); }, BtnStyle.Gold), 280, 66);
            UI.Size(UI.Button(row, "Again!", () => { GameRoot.I.CloseModal(); Rebuild(); Begin(); }, won ? BtnStyle.Dark : BtnStyle.Gold), 220, 66);
            UI.Size(UI.Button(row, "Done", () => { GameRoot.I.CloseModal(); Go(); }, BtnStyle.Dark), 200, 66);
        }

        public override void OnClose() { finished = true; }
    }
}
