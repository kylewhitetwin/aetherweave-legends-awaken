using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Balance the Scales, full screen (The Night of the Weighing, 27 Dec 2026). The rules are in ScalesGame. The great scale of
    /// the Hall of Two Truths fills the screen; a finger anywhere slides the gold weight along the beam. Pictures come from
    /// Resources/EventGame (scales_hall, scales_post, scales_beam, scales_pan, scales_weight, scales_scarab, scales_feather,
    /// scales_lamp, heart_small, heart_medium, heart_large) once they are there; until then they're drawn from simple shapes.
    /// </summary>
    public class ScalesScreen : GameScreen
    {
        readonly EventData e;
        public EventData Event { get { return e; } }
        ScalesGame game;
        RectTransform field, beam, weight, feather, start;
        readonly RectTransform[] pans = new RectTransform[2], ropes = new RectTransform[4];
        RectTransform kesh;
        ChibiGraphic judge, helper;
        DragPad pad;
        Image flash, timeFill, glow;
        Text scoreText, timeText, streakText, note, keshSays;
        readonly List<Image> lamps = new List<Image>();
        readonly Dictionary<ScalesGame.Load, RectTransform> shown = new Dictionary<ScalesGame.Load, RectTransform>();
        float count, flashNow, noteLeft;
        bool finished;

        const float PivotY = 730f, Arm = 520f, Drop = 330f, Swing = 20f, SlideReach = 430f;

        public ScalesScreen(EventData e) { this.e = e; }
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return e != null ? e.music : null; } }

        static Sprite Art(string name) { return Resources.Load<Sprite>("EventGame/" + name); }
        static void Low(RectTransform rt, Vector2 size, Vector2 pos) { FeatherCatchScreen.Low(rt, size, pos); }
        static Image Blob(Transform parent, Color c, float w, float h, float x, float y) { return FeatherCatchScreen.Blob(parent, c, w, h, x, y); }
        static readonly Color32 Gold1 = new Color32(222, 170, 66, 255), Gold2 = new Color32(140, 92, 30, 255), Dark = new Color32(34, 26, 22, 255);

        static Image Pic(Transform parent, Sprite s, float w, float h, float x, float y)
        {
            var i = UI.Image(parent, Color.white, s, "Art"); i.preserveAspect = true; i.raycastTarget = false;
            UI.Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(w, h));
            return i;
        }

        static Image Slab(Transform parent, Color c, float w, float h, float x, float y)
        {
            var i = UI.Image(parent, c, UI.RoundedSmall, "Slab"); i.raycastTarget = false;
            UI.Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(w, h));
            return i;
        }

        public override void Build()
        {
            if (e == null) { GameRoot.I.Navigate(ScreenId.Events); return; }
            game = null; finished = false; shown.Clear(); lamps.Clear(); count = 0f; noteLeft = 0f;
            var hall = Art("scales_hall");
            UI.Cover(root, hall != null ? hall : e.background, hall != null ? Color.white : new Color(0.5f, 0.48f, 0.55f, 1f));

            field = UI.Fill(UI.Node("Field", root));
            var hit = UI.Image(field, new Color(0, 0, 0, 0.001f), UI.White, "Touch");
            UI.Fill(hit.rectTransform); hit.raycastTarget = true;
            pad = hit.gameObject.AddComponent<DragPad>();

            if (hall == null)
            {
                var floor = UI.Image(field, new Color(0.09f, 0.07f, 0.08f, 0.92f), UI.White, "Floor"); floor.raycastTarget = false;
                floor.rectTransform.anchorMin = Vector2.zero; floor.rectTransform.anchorMax = new Vector2(1, 0); floor.rectTransform.pivot = new Vector2(0.5f, 0);
                floor.rectTransform.sizeDelta = new Vector2(0, 170); floor.rectTransform.anchoredPosition = Vector2.zero;
            }
            BuildLamps();
            BuildScale();
            BuildPeople();
            BuildHud();
            flash = UI.Image(root, new Color(1f, 0.25f, 0.2f, 0f), UI.White, "Flash");
            UI.Fill(flash.rectTransform); flash.raycastTarget = false;
            BuildStart();
            Pose(0f, 0f);
        }

        /// <summary>Three oil lamps on each side: one more burns for every second the beam is level.</summary>
        void BuildLamps()
        {
            var art = Art("scales_lamp");
            for (int i = 0; i < 6; i++)
            {
                int side = i % 2 == 0 ? -1 : 1; int row = i / 2;
                var at = UI.Node("Lamp" + i, field);
                Low(at, new Vector2(90, 90), new Vector2(side * (900f - row * 34f), 560f + row * 150f));
                var fire = UI.Image(at, new Color(1f, 0.72f, 0.28f, 0f), UI.Soft, "Fire"); fire.raycastTarget = false;
                UI.Fill(fire.rectTransform, -70, -70, -70, -70);
                if (art != null) Pic(at, art, 90, 90, 0, 0);
                else { Blob(at, Gold2, 64, 30, 0, -12); Blob(at, Dark, 50, 16, 0, -4); }
                lamps.Add(fire);
            }
        }

        void BuildScale()
        {
            var post = UI.Node("Post", field);
            Low(post, new Vector2(140, PivotY - 130f), new Vector2(0, 130f)); post.pivot = new Vector2(0.5f, 0f);
            var pa = Art("scales_post");
            if (pa != null) { var i = UI.Image(post, Color.white, pa, "Art"); i.raycastTarget = false; i.preserveAspect = true; UI.Fill(i.rectTransform, -120, -40, -120, 0); }
            else { Slab(post, Gold2, 44, PivotY - 130f, 0, 0); Slab(post, Gold1, 20, PivotY - 150f, -6, 0); Slab(post, Gold2, 330, 46, 0, -(PivotY - 130f) / 2f + 20f); Slab(post, Gold1, 250, 26, 0, -(PivotY - 130f) / 2f + 54f); }

            for (int i = 0; i < 2; i++)
            {
                for (int k = 0; k < 2; k++)
                {
                    var r = UI.Image(field, new Color32(196, 150, 74, 255), UI.White, "Rope"); r.raycastTarget = false;
                    Low(r.rectTransform, new Vector2(5, 100), Vector2.zero); r.rectTransform.pivot = new Vector2(0.5f, 1f);
                    ropes[i * 2 + k] = r.rectTransform;
                }
                var pan = UI.Node("Pan" + i, field); pans[i] = pan;
                Low(pan, new Vector2(300, 90), Vector2.zero);
                var art = Art("scales_pan");
                if (art != null) Pic(pan, art, 320, 130, 0, -20);
                else { Blob(pan, Gold2, 300, 86, 0, -22); Blob(pan, Gold1, 300, 44, 0, 0); Blob(pan, new Color32(92, 58, 22, 255), 262, 28, 0, 2); }
            }
            beam = UI.Node("Beam", field);
            Low(beam, new Vector2(Arm * 2f, 44), new Vector2(0, PivotY));
            glow = UI.Image(beam, new Color(1f, 0.8f, 0.35f, 0f), UI.Soft, "Glow"); glow.raycastTarget = false; UI.Fill(glow.rectTransform, -60, -70, -60, -70);
            var ba = Art("scales_beam");
            if (ba != null) { var i = UI.Image(beam, Color.white, ba, "Art"); i.raycastTarget = false; i.preserveAspect = true; UI.Fill(i.rectTransform, -40, -60, -40, -60); }
            else { Slab(beam, Gold2, Arm * 2f + 30f, 34, 0, 0); Slab(beam, Gold1, Arm * 2f + 14f, 16, 0, 5); Blob(beam, Gold1, 78, 78, 0, 0); Blob(beam, Gold2, 46, 46, 0, 0); }
            weight = UI.Node("Weight", beam);
            UI.Place(weight, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 44), new Vector2(110, 110));
            var wa = Art("scales_weight");
            if (wa != null) Pic(weight, wa, 120, 120, 0, 0);
            else { Slab(weight, Dark, 104, 88, 0, 0); Slab(weight, new Color32(255, 204, 92, 255), 92, 76, 0, 0); Slab(weight, Gold1, 92, 26, 0, -24); Blob(weight, Dark, 34, 34, 0, 8); }

            feather = UI.Node("Feather", field);
            Low(feather, new Vector2(120, 120), new Vector2(0, 1400));
            var halo = UI.Image(feather, new Color(1f, 1f, 1f, 0.5f), UI.Soft, "Halo"); halo.raycastTarget = false; UI.Fill(halo.rectTransform, -50, -50, -50, -50);
            var fa = Art("scales_feather"); if (fa == null) fa = Art("feather_long");
            if (fa != null) Pic(feather, fa, 120, 120, 0, 0); else Slab(feather, Color.white, 24, 110, 0, 0);
            feather.gameObject.SetActive(false);
        }

        void BuildPeople()
        {
            judge = Person("Judge", e.featuredHero != null ? e.featuredHero.id : "kemmet", new Vector2(-250, 120), 220f);
            helper = Person("Kesh", "kesh", new Vector2(3000, 120), 200f);
            kesh = helper != null ? (RectTransform)helper.rectTransform.parent : UI.Node("Kesh", field);
            if (helper == null)
            {
                Low(kesh, new Vector2(150, 150), new Vector2(3000, 190));
                var c = Game.DB.Character("kesh");
                if (c != null) Widgets.PortraitBox(kesh, c.portrait, Color.white);
            }
            keshSays = UI.Text(field, "", 30, UI.Parchment, TextAnchor.MiddleCenter, true, FontStyle.Italic); keshSays.raycastTarget = false;
            UI.Shadow(keshSays, 3);
            Low(keshSays.rectTransform, new Vector2(460, 50), new Vector2(3000, 60));
        }

        ChibiGraphic Person(string name, string id, Vector2 at, float height)
        {
            var set = ChibiSet.Load(id + "_chibi");
            if (set == null) return null;
            var n = UI.Node(name, field);
            Low(n, new Vector2(height, height), at); n.pivot = new Vector2(0.5f, 0f);
            var g = ChibiGraphic.Make(n, new ChibiActor(set), height); g.raycastTarget = false;
            UI.Place(g.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(height, height));
            return g;
        }

        void BuildHud()
        {
            var back = UI.Button(root, "‹ Back", Leave, BtnStyle.Dark, 26);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -22), new Vector2(170, 66));
            scoreText = UI.Text(root, "", 76, UI.Gold, TextAnchor.UpperCenter, true, FontStyle.Bold); scoreText.raycastTarget = false;
            UI.Shadow(scoreText, 4);
            UI.Place(scoreText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(500, 92));
            streakText = UI.Text(root, "", 28, UI.Parchment, TextAnchor.UpperCenter, true, FontStyle.Bold); streakText.raycastTarget = false;
            UI.Shadow(streakText, 3);
            UI.Place(streakText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -108), new Vector2(700, 40));
            timeText = UI.Text(root, "", 40, UI.Ink, TextAnchor.UpperRight, true, FontStyle.Bold); timeText.raycastTarget = false;
            UI.Shadow(timeText, 3);
            UI.Place(timeText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -24), new Vector2(260, 52));
            var line = UI.Node("Time", root);
            line.anchorMin = new Vector2(0, 1); line.anchorMax = Vector2.one; line.pivot = new Vector2(0.5f, 1); line.sizeDelta = new Vector2(0, 10); line.anchoredPosition = Vector2.zero;
            timeFill = Widgets.Bar(line, 0, UI.Gold, 10);
            UI.Fill(timeFill.transform.parent.GetComponent<RectTransform>());
            note = UI.Text(root, "", 54, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold); note.raycastTarget = false;
            UI.Shadow(note, 4);
            UI.Place(note.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1300, 90));
        }

        void BuildStart()
        {
            var panel = UI.Panel(root, new Color32(25, 20, 17, 240));
            start = panel.rectTransform;
            UI.Place(start, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(980, 440));
            UI.VLayout(panel, 14, 34, TextAnchor.UpperCenter);
            UI.Size(UI.Text(start, e.miniGameName, 56, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold), -1, 72);
            UI.Size(UI.Text(start, "Slide a finger anywhere to move the gold weight, and keep the beam level.\nEvery level second is a point. Six in a row light the lamps, and points count double.\nTap scarabs to flick them off. Don't let a pan touch the floor.\nKesh says he's helping. He isn't.", 26, UI.Parchment, TextAnchor.MiddleCenter), -1, 200);
            var row = UI.Node("Row", start); UI.Size(row, -1, 76); UI.HLayout(row, 16, 0, TextAnchor.MiddleCenter);
            UI.Size(UI.Button(row, "Start", Begin, BtnStyle.Gold, 34), 300, 76);
        }

        void Leave() { if (finished || game == null) { Go(); return; } GameRoot.I.Confirm("Stop here?", "This round's score won't count.", "Stop", Go, "Keep playing"); }
        void Go() { EventScreen.StartTab = 2; GameRoot.I.Navigate(ScreenId.Event, e); }

        void Begin()
        {
            if (start != null) { Object.Destroy(start.gameObject); start = null; }
            game = new ScalesGame(e.miniGameSeconds, System.Environment.TickCount);
            count = 1.6f;
            Note("Steady...", 0.8f);
            AudioManager.I.Sfx("page");
        }

        void Note(string text, float seconds) { note.text = text; noteLeft = seconds; }
        static bool Key(KeyCode k) { try { return Input.GetKey(k); } catch (System.InvalidOperationException) { return false; } }

        public override void Update()
        {
            if (field == null || beam == null) return;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            float moved = pad != null ? pad.TakeDelta() : 0f;
            if (judge != null) judge.speed = 1f;
            if (helper != null) helper.speed = 1f;
            if (noteLeft > 0f) { noteLeft -= dt; note.color = new Color(UI.GoldLight.r, UI.GoldLight.g, UI.GoldLight.b, Mathf.Clamp01(noteLeft * 3f)); } else if (note.text != "") note.text = "";
            if (flashNow > 0f) { flashNow -= dt * 2.5f; flash.color = new Color(1f, 0.25f, 0.2f, Mathf.Max(0f, flashNow) * 0.3f); }
            if (game == null || finished) return;
            if (GameRoot.I.ModalOpen) return;   // "Stop here?" holds the round
            if (count > 0f) { float was = count; count -= dt; if (was > 0.8f && count <= 0.8f) { Note("Balance!", 0.8f); AudioManager.I.Sfx("reveal"); } if (count > 0.8f) return; }

            float dir = (Key(KeyCode.LeftArrow) || Key(KeyCode.A) ? -1f : 0f) + (Key(KeyCode.RightArrow) || Key(KeyCode.D) ? 1f : 0f);
            game.Step(dt, moved / SlideReach + dir * 1.4f * dt);
            foreach (var ev in game.events) React(ev);
            Pose(game.tilt, game.weight);
            Show(dt);
            if (game.Over) End();
        }

        /// <summary>The beam at its tilt, the pans hanging straight down from its ends, the weight on it.</summary>
        void Pose(float tilt, float at)
        {
            float a = -tilt * Swing;
            beam.localEulerAngles = new Vector3(0, 0, a);
            weight.anchoredPosition = new Vector2(at * SlideReach, 44f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                var end = new Vector2(s * Arm * Mathf.Cos(a * Mathf.Deg2Rad), PivotY + s * Arm * Mathf.Sin(a * Mathf.Deg2Rad));
                pans[i].anchoredPosition = end + new Vector2(0, -Drop);
                for (int k = 0; k < 2; k++)
                {
                    var to = pans[i].anchoredPosition + new Vector2(k == 0 ? -135f : 135f, 0f); var d = to - end;
                    var r = ropes[i * 2 + k]; r.anchoredPosition = end; r.sizeDelta = new Vector2(5, d.magnitude);
                    r.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg);
                }
            }
        }

        void Show(float dt)
        {
            float top = Mathf.Max(1080f, field.rect.height) + 60f;
            var n = new int[2];
            foreach (var l in game.loads)
            {
                RectTransform rt;
                if (!shown.TryGetValue(l, out rt)) { rt = Make(l); shown[l] = rt; }
                int p = l.side < 0 ? 0 : 1; var pan = pans[p].anchoredPosition;
                if (l.fall > 0f)
                {
                    float k = 1f - Mathf.Clamp01(l.fall / ScalesGame.FallTime);
                    rt.anchoredPosition = new Vector2(pan.x + l.spot * 80f, Mathf.Lerp(top, pan.y + 40f, k * k));
                }
                else
                {
                    int i = n[p]++, row = i / 3;
                    var to = pan + new Vector2((i % 3 - 1) * 74f + (row % 2 == 1 ? 22f : 0f), 36f + row * 50f);
                    rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, to, Mathf.Min(1f, dt * 16f));
                    if (!l.scarab) { float beat = 1f + 0.05f * Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 5f + l.spot * 9f)); rt.localScale = new Vector3(beat, beat, 1f); }
                }
                if (l.scarab) rt.localEulerAngles = new Vector3(0, 0, Mathf.Sin(Time.unscaledTime * 14f + l.spot * 5f) * 7f);
            }
            bool level = game.IsLevel;
            glow.color = new Color(1f, 0.8f, 0.35f, Mathf.MoveTowards(glow.color.a, level ? (game.Lamps ? 0.75f : 0.4f) : 0f, dt * 2f));
            for (int i = 0; i < lamps.Count; i++)
            {
                float on = game.levelFor >= i + 1 ? 0.75f + 0.12f * Mathf.Sin(Time.unscaledTime * 9f + i * 2f) : 0f;
                lamps[i].color = new Color(1f, 0.72f, 0.28f, Mathf.MoveTowards(lamps[i].color.a, on, dt * 3f));
            }
            // Kesh leans on his pan from beside it
            bool here = game.keshLeft > 0f;
            var kp = kesh.anchoredPosition; float gone = game.keshSide >= 0 ? 1300f : -1300f;
            float goal = here ? pans[game.keshSide < 0 ? 0 : 1].anchoredPosition.x + game.keshSide * 170f : gone;
            if (here && Mathf.Abs(kp.x) > 1400f) kp.x = gone;
            kp.x = Mathf.MoveTowards(kp.x, goal, dt * 1900f); kesh.anchoredPosition = kp;
            keshSays.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(kp.x, -760f, 760f) + (here ? 0f : 3000f), 70f);

            bool f = game.feather >= 0f && game.feather < 1f;
            if (feather.gameObject.activeSelf != f) feather.gameObject.SetActive(f);
            if (f)
            {
                feather.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 1.7f) * 120f * (1f - game.feather), Mathf.Lerp(top, PivotY + 70f, game.feather));
                feather.localEulerAngles = new Vector3(0, 0, Mathf.Cos(Time.unscaledTime * 1.7f) * 30f);
                feather.SetAsLastSibling();
            }
            scoreText.text = game.score.ToString();
            streakText.text = game.Lamps ? "The lamps are lit: double points" : level && game.levelFor >= 1f ? "Level  " + Mathf.FloorToInt(game.levelFor) + " / " + (int)ScalesGame.StreakLamps : "";
            timeText.text = Mathf.CeilToInt(game.timeLeft).ToString();
            timeText.color = game.timeLeft < 10f ? UI.Gold : UI.Ink;
            timeFill.fillAmount = game.Share;
        }

        RectTransform Make(ScalesGame.Load l)
        {
            var rt = UI.Node(l.scarab ? "Scarab" : "Heart", field);
            if (l.scarab)
            {
                Low(rt, new Vector2(110, 110), Vector2.zero);
                var touch = UI.Image(rt, new Color(0, 0, 0, 0.001f), UI.White, "Touch"); touch.raycastTarget = true; UI.Fill(touch.rectTransform);
                UI.Click(touch, () => Flick(l));
                var art = Art("scales_scarab");
                if (art != null) Pic(rt, art, 88, 88, 0, 0);
                else
                {
                    for (int k = -1; k <= 1; k++) Slab(rt, Dark, 86, 6, 0, k * 17);
                    var body = Blob(rt, Dark, 62, 74, 0, 0); Blob(body.transform, new Color32(60, 92, 86, 255), 50, 54, 0, -7); Slab(body.transform, Dark, 4, 52, 0, -8); Blob(body.transform, Gold1, 34, 18, 0, 27);
                }
                return rt;
            }
            float s = l.size == ScalesGame.Size.Small ? 62f : l.size == ScalesGame.Size.Medium ? 82f : 108f;
            Low(rt, new Vector2(s, s), Vector2.zero);
            var g = UI.Image(rt, new Color(1f, 0.66f, 0.25f, 0.5f), UI.Soft, "Glow"); g.raycastTarget = false; UI.Fill(g.rectTransform, -26, -26, -26, -26);
            var own = Art(l.size == ScalesGame.Size.Small ? "heart_small" : l.size == ScalesGame.Size.Medium ? "heart_medium" : "heart_large");
            Pic(rt, own != null ? own : e.currencyIcon, s, s, 0, 0);
            return rt;
        }

        void Flick(ScalesGame.Load l)
        {
            if (game == null || finished || GameRoot.I.ModalOpen || !game.Flick(l)) return;
            RectTransform rt; if (!shown.TryGetValue(l, out rt)) return;
            shown.Remove(l);
            AudioManager.I.Sfx("impact", 1.3f); Pad.Rumble(0.1f, 0.2f, 0.06f);
            var from = rt.anchoredPosition; float dir = l.side;
            UI.Tween(0.6f, k => { if (rt == null) return; rt.anchoredPosition = from + new Vector2(dir * 700f * k, 420f * k - 700f * k * k); rt.localEulerAngles = new Vector3(0, 0, -dir * 720f * k); }, () => { if (rt != null) Object.Destroy(rt.gameObject); });
        }

        void React(ScalesGame.Event ev)
        {
            switch (ev.what)
            {
                case ScalesGame.What.Landed: AudioManager.I.Sfx(ev.load.scarab ? "debuff" : "heart", ev.load.scarab ? 1.3f : 1.2f - 0.15f * (int)ev.load.size); break;
                case ScalesGame.What.WentHome: Home(ev.load); break;
                case ScalesGame.What.KeshLeans:
                    keshSays.text = "\"What? I'm helping.\""; AudioManager.I.Sfx("page");
                    if (helper != null) helper.rectTransform.localScale = new Vector3((ev.side < 0) == helper.actor.set.FacesLeft ? -1f : 1f, 1f, 1f);   // he faces the pan
                    break;
                case ScalesGame.What.Lamps: Note("The lamps are lit!", 1.2f); AudioManager.I.Sfx("buff"); if (judge != null) judge.actor.Play("cheer"); break;
                case ScalesGame.What.Floor:
                    foreach (var l in new List<ScalesGame.Load>(shown.Keys)) if (!game.loads.Contains(l)) Home(l);
                    flashNow = 1f; Note("The pan touched the floor!  -" + (int)ScalesGame.FloorCost + " seconds", 1.6f);
                    AudioManager.I.Sfx("hurt"); Pad.Rumble(0.4f, 0.3f, 0.18f); if (judge != null) judge.actor.Play("hurt");
                    break;
                case ScalesGame.What.FeatherCame: Note("The feather! Be level when it lands.", 2f); AudioManager.I.Sfx("reveal"); break;
                case ScalesGame.What.FeatherLanded:
                    if (ev.points > 0) { Pop("+" + ev.points, UI.GoldBright, 0f, 80); AudioManager.I.Sfx("victory"); } else { Pop("So close!", UI.Parchment, 0f, 40); AudioManager.I.Sfx("debuff"); }
                    break;
                case ScalesGame.What.Point: AudioManager.I.Sfx("coin", game.Lamps ? 1.35f : 1f); break;
            }
        }

        /// <summary>A heart finds its own way home: up, and gone.</summary>
        void Home(ScalesGame.Load l)
        {
            RectTransform rt; if (!shown.TryGetValue(l, out rt)) return;
            shown.Remove(l); if (rt == null) return;
            var from = rt.anchoredPosition;
            UI.Tween(0.7f, k => { if (rt == null) return; rt.anchoredPosition = from + new Vector2(Mathf.Sin(k * 6f) * 20f, 520f * k * k); rt.localScale = Vector3.one * (1f - k * 0.8f); }, () => { if (rt != null) Object.Destroy(rt.gameObject); });
        }

        void Pop(string text, Color c, float x, int size)
        {
            var t = UI.Text(field, text, size, c, TextAnchor.MiddleCenter, true, FontStyle.Bold); t.raycastTarget = false;
            UI.Shadow(t, 3);
            var rt = t.rectTransform; Low(rt, new Vector2(400, 100), new Vector2(x, PivotY + 90f));
            UI.Tween(1f, k => { if (t == null) return; rt.anchoredPosition = new Vector2(x, PivotY + 90f + 90f * k); t.color = new Color(c.r, c.g, c.b, 1f - k * k); }, () => { if (t != null) Object.Destroy(t.gameObject); });
        }

        void End()
        {
            finished = true;
            foreach (var kv in shown) if (kv.Value != null) Object.Destroy(kv.Value.gameObject);
            shown.Clear();
            int before = EventSys.Save(e).bestScore;
            var lines = EventSys.SubmitScore(e, game.score);
            if (judge != null) judge.actor.Play("cheer");
            AudioManager.I.Sfx(lines.Count > 0 ? "victory" : "coin");
            var m = GameRoot.I.Modal(820);
            GameRoot.ModalTitle(m, "Next, please!");
            GameRoot.ModalText(m, "Score  <b>" + game.score + "</b>" + (game.score > before ? "   New best!" : "   Best " + EventSys.Save(e).bestScore) + "\nLongest level  <b>" + Mathf.FloorToInt(game.longest) + " seconds</b>", 30, UI.Ink);
            if (lines.Count > 0) GameRoot.ModalText(m, "<b>Prizes</b>\n" + string.Join("\n", lines.ToArray()), 26, UI.Green);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Play again", () => { GameRoot.I.CloseModal(); Rebuild(); Begin(); }), 240, 66);
            UI.Size(UI.Button(row, "Done", () => { GameRoot.I.CloseModal(); Go(); }, BtnStyle.Dark), 200, 66);
        }

        public override void OnClose() { finished = true; }
    }
}
