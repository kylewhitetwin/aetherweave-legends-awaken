using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The 2D city prototype (owner, 24 Dec): the palace courtyard seen from above, as in an old top-down JRPG. You walk
    /// it as your avatar's chibi (tap or hold to walk there, or WASD and the arrow keys), and the heroes stand where the
    /// 3D city puts them right now, drawn as their battle chibis (side view: they face left or right). Walk up to one
    /// and Talk.
    ///
    /// The map is Muse's painted district (Resources/Lodge2D/courtyard) when it is in, laid over the same ground the 3D
    /// city uses: one picture metre is <see cref="Ppm"/> pixels, x east and z north, so every hero spot carries over.
    /// Without the painting a plain stand-in is drawn from the walkable shapes below.
    /// </summary>
    public class Lodge2DScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return Game.DB.LodgeMusic; } }

        // ---------- the district ----------

        /// <summary>Picture pixels to a metre of the city.</summary>
        const float Ppm = 70f;
        /// <summary>The courtyard's edges in city metres (x west to east, z south to north).</summary>
        static readonly Rect Bounds = new Rect(-26f, -24f, 52f, 46f);   // x -26..26, z -24..22
        const float Speed = 5.2f, Radius = 0.45f, TalkReach = 2.3f;

        /// <summary>Where you can walk: inside the courtyard's walls, from the palace steps (z +20) down to the gate's
        /// inner arch (z -18). Traced from Muse's painting (24 Dec).</summary>
        static readonly Rect Walk = R(-24.3f, -18.2f, 24.3f, 20f);

        /// <summary>Where you can't walk (city metres: x0, z0, x1, z1), traced from the painting: the side walls' pillars,
        /// the herb beds, the planters, the arm-wrestling table and the gate's pillars. The fountain is <see cref="FountainAt"/>.</summary>
        static readonly Rect[] Solid =
        {
            R(-26f, 11.6f, -23.5f, 22f), R(23.5f, 11.6f, 26f, 22f),   // the walls beside the palace front
            R(-26f, 0.6f, -20.3f, 11.6f), R(20f, 0.6f, 26f, 11.6f),   // the pillared wall sections with torches
            R(-20f, 1.2f, -10.8f, 4.7f),                              // the upper herb bed
            R(-22.4f, -8.3f, -12.25f, -4f),                           // the lower herb bed
            R(9.3f, 5.4f, 14.2f, 10.2f), R(13.8f, 1.5f, 21.7f, 11.5f), R(11.5f, 2.7f, 16.9f, 6.6f),   // the planter cluster
            R(-19f, -12.5f, -14.6f, -9.25f),                          // the table and stools
            R(-4.8f, -18.2f, -2.3f, -16.9f), R(2.3f, -18.2f, 4.9f, -16.9f),   // the gate's pillars
        };
        static readonly Vector2 FountainAt = new Vector2(0f, -1.3f);
        const float FountainR = 3.6f;
        static Rect R(float x0, float z0, float x1, float z1) { return new Rect(x0, z0, x1 - x0, z1 - z0); }

        // ---------- state ----------

        RectTransform view, map, actors;
        Actor me;
        readonly List<Actor> heroes = new List<Actor>();
        Vector2? target;               // where a tap sent you (city metres)
        Actor walkTo;                  // a hero you tapped: talk when you reach him
        Button talkBtn, inviteBtn; Text talkText;
        bool inScene;   // an invitation is playing: no walking
        RectTransform bubble; Text bubbleText; float bubbleLeft; Actor bubbleOn;
        bool night;

        class Actor
        {
            public CharacterData c;
            public RectTransform rt, body;
            public Vector2 pos;   // city metres (x, z)
            public bool faceLeft;
            public float walkT, phase;
            public bool walking;
            public int line = -1;
        }

        public override void Build()
        {
            int hour = DateTime.Now.Hour;
            night = hour >= 20 || hour < 5;

            view = UI.Fill(UI.Node("View", root));
            view.gameObject.AddComponent<RectMask2D>();
            map = UI.Node("Map", view);
            map.anchorMin = map.anchorMax = new Vector2(0.5f, 0.5f);
            map.pivot = new Vector2(0.5f, 0.5f);
            map.sizeDelta = new Vector2(Bounds.width * Ppm, Bounds.height * Ppm);
            DrawGround();
            actors = UI.Node("Actors", map);
            actors.anchorMin = actors.anchorMax = new Vector2(0.5f, 0.5f);
            actors.sizeDelta = Vector2.zero;

            // the touch layer: tap or hold to walk (on the ground, under the heroes so they can be tapped)
            var pad = UI.Image(map, new Color(0, 0, 0, 0), UI.White, "Touch");
            UI.Fill(pad.rectTransform);
            pad.transform.SetSiblingIndex(actors.GetSiblingIndex());
            var tp = pad.gameObject.AddComponent<TouchPad>();
            tp.onPoint = sp => { walkTo = null; target = ScreenToCity(sp); };

            // you, and the heroes where the 3D city puts them now
            var avatar = Account.AvatarHero();
            me = MakeActor(avatar, new Vector2(0f, -16f), false, true);   // just inside the south gate
            var seen = new HashSet<string>();
            foreach (var h in Game.Save.heroes)
            {
                string id = Game.Card(h.id);
                if (!seen.Add(id) || (avatar != null && Game.Card(avatar.id) == id)) continue;
                var c = Game.DB.Character(id);
                if (c == null) continue;
                Vector3 at; float face;
                LodgeCityScreen.HeroSpotNow(id, night, out at, out face);
                if (at.y > 0.5f || !Bounds.Contains(new Vector2(at.x, at.z))) continue;   // upstairs, or in another district
                var a = MakeActor(c, new Vector2(at.x, at.z), Mathf.Repeat(face, 360f) > 180f, false);
                heroes.Add(a);
            }

            // night: the courtyard under a deep blue wash
            if (night)
            {
                var wash = UI.Image(view, new Color(UI.AetherDeep.r * 0.2f, UI.AetherDeep.g * 0.25f, 0.18f, 0.45f), UI.White, "Night");
                UI.Fill(wash.rectTransform); wash.raycastTarget = false;
            }

            // the speech bubble
            bubble = UI.Node("Bubble", view);
            var bimg = UI.Image(bubble, new Color32(255, 248, 234, 240), UI.ParchmentTablet, "Paper");
            UI.Fill(bimg.rectTransform); bimg.raycastTarget = false;
            UI.Trim(bimg, UI.Sandstone);
            bubbleText = UI.Text(bubble, "", 24, new Color32(42, 26, 16, 255), TextAnchor.MiddleCenter, true, FontStyle.Italic);
            UI.Fill(bubbleText.rectTransform, 18, 10, 18, 10); bubbleText.raycastTarget = false;
            bubble.sizeDelta = new Vector2(520, 110);
            bubble.gameObject.SetActive(false);

            // the bar across the top: back, where you are, the time
            var top = UI.Node("Top", root);
            top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.pivot = new Vector2(0.5f, 1);
            top.sizeDelta = new Vector2(0, 96);
            var back = UI.Button(top, "‹ Lodge", () => GameRoot.I.Navigate(ScreenId.Interact), BtnStyle.Dark, 24);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24 + GameRoot.FrameLeft, 0), new Vector2(180, 64));
            var title = UI.Text(top, "The Palace Courtyard   <size=20><color=#" + ColorUtility.ToHtmlStringRGB(UI.Mute) + ">2D city prototype · " + (night ? "Night" : "Day") + " · " + DateTime.Now.ToString("HH:mm") + "</color></size>", 30, UI.Gold, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(title.rectTransform, 240, 0, 240, 0); title.raycastTarget = false;
            UI.Shadow(title, 2);

            // Talk, when a hero is near
            talkBtn = UI.Button(root, "Talk", () => { var n = Nearest(); if (n != null) Talk(n); }, BtnStyle.Gold, 28);
            UI.Place(talkBtn.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 40), new Vector2(300, 84));
            talkText = talkBtn.GetComponentInChildren<Text>();
            talkBtn.gameObject.SetActive(false);
            // Invite, beside it, when the hero near you has outings (owner, 24 Dec: invitations in the 2D city)
            inviteBtn = UI.Button(root, "Invite", () => { var n = Nearest(); if (n != null) ShowInvites(n); }, BtnStyle.Free, 28);
            UI.Place(inviteBtn.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-356, 40), new Vector2(200, 84));
            inviteBtn.gameObject.SetActive(false);

            Place(me); foreach (var a in heroes) Place(a);
            Follow(true);
        }

        // ---------- drawing ----------

        void DrawGround()
        {
            var art = Resources.Load<Texture2D>("Lodge2D/courtyard");   // as a texture: it imports either way
            if (art != null)
            {
                var raw = UI.Node("Painting", map).gameObject.AddComponent<RawImage>();
                raw.texture = art; raw.raycastTarget = false;
                UI.Fill(raw.rectTransform);
                return;
            }
            // a plain stand-in until the painting comes: paving, the palace front, the fountain, the beds and planters
            var ground = UI.Image(map, Color.Lerp(UI.Sandstone, UI.Panel2, 0.35f), UI.White, "Paving");
            UI.Fill(ground.rectTransform); ground.raycastTarget = false;
            var walk = UI.Image(map, Color.Lerp(UI.Sandstone, UI.Parchment, 0.25f), UI.White, "Walk");
            Box(walk.rectTransform, R(-3f, -24f, 3f, 21f)); walk.raycastTarget = false;
            var cross = UI.Image(map, Color.Lerp(UI.Sandstone, UI.Parchment, 0.25f), UI.White, "CrossWalk");
            Box(cross.rectTransform, R(-26f, -3f, 26f, 3f)); cross.raycastTarget = false;
            Shape(R(-26f, 21f, 26f, 22f), UI.SandstoneDark, UI.White, "PalaceFront");
            var palace = UI.Image(map, UI.Obsidian, UI.White, "Palace");
            Box(palace.rectTransform, R(-26f, 22f, 26f, 22f + 2f)); palace.raycastTarget = false;
            Shape(new Rect(FountainAt.x - FountainR, FountainAt.y - FountainR, FountainR * 2f, FountainR * 2f), UI.SandstoneDark, UI.Circle, "FountainRim");
            Shape(new Rect(FountainAt.x - FountainR + 0.6f, FountainAt.y - FountainR + 0.6f, FountainR * 2f - 1.2f, FountainR * 2f - 1.2f), UI.AetherDeep, UI.Circle, "FountainWater");
            foreach (var r in Solid) Shape(r, UI.Jade, UI.RoundedSmall, "Solid");
        }

        void Shape(Rect r, Color c, Sprite s, string name)
        {
            var img = UI.Image(map, c, s, name);
            Box(img.rectTransform, r); img.raycastTarget = false;
        }

        void Box(RectTransform rt, Rect r)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = CityToMap(r.center);
            rt.sizeDelta = r.size * Ppm;
        }

        static Vector2 CityToMap(Vector2 c) { return new Vector2((c.x - Bounds.center.x) * Ppm, (c.y - Bounds.center.y) * Ppm); }

        Vector2 ScreenToCity(Vector2 screen)
        {
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(map, screen, null, out local);
            return new Vector2(local.x / Ppm + Bounds.center.x, local.y / Ppm + Bounds.center.y);
        }

        Actor MakeActor(CharacterData c, Vector2 pos, bool faceLeft, bool player)
        {
            var a = new Actor { c = c, pos = pos, faceLeft = faceLeft, phase = UnityEngine.Random.value * 6f };
            a.rt = UI.Node(c != null ? c.id : "Weaver", actors);
            a.rt.anchorMin = a.rt.anchorMax = new Vector2(0.5f, 0.5f);
            a.rt.sizeDelta = Vector2.zero;
            // a soft shadow at his feet
            var sh = UI.Image(a.rt, new Color(0f, 0f, 0f, 0.28f), UI.Circle, "Shadow");
            sh.raycastTarget = false;
            UI.Place(sh.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0.9f * Ppm, 0.32f * Ppm));
            a.body = UI.Node("Body", a.rt);
            a.body.anchorMin = a.body.anchorMax = new Vector2(0.5f, 0.5f);
            var set = c != null ? ChibiSet.Load(c.id + "_chibi") : null;
            if (set != null && set.tex.ContainsKey("idle"))
            {
                var pose = set.poses["idle"];
                float scale = set.data.heightM * Ppm / Mathf.Max(1f, set.data.heightPx);
                var raw = UI.Node("Chibi", a.body).gameObject.AddComponent<RawImage>();
                raw.texture = set.tex["idle"]; raw.raycastTarget = !player;
                var rr = raw.rectTransform;
                rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f);
                float cv = set.data.canvas;
                rr.sizeDelta = new Vector2(cv, cv) * scale;
                rr.pivot = new Vector2(pose.anchor[0] / cv, 1f - pose.anchor[1] / cv);   // his feet on the spot
                rr.anchoredPosition = Vector2.zero;
                if (!player) UI.Click(raw, () => { walkTo = a; target = a.pos; }, false);
            }
            else
            {
                // no chibi yet: his portrait in a small round frame on a post
                var disc = UI.Image(a.body, Color.white, c != null ? c.GetPortrait(0) : null, "Portrait");
                disc.preserveAspect = true; disc.raycastTarget = !player;
                UI.Place(disc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1.2f * Ppm, 1.2f * Ppm));
                if (!player) UI.Click(disc, () => { walkTo = a; target = a.pos; }, false);
            }
            if (!player && c != null)
            {
                var nm = UI.Text(a.rt, c.ShortName, 20, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Shadow(nm, 2); nm.raycastTarget = false;
                UI.Place(nm.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -0.45f * Ppm), new Vector2(240, 28));
            }
            return a;
        }

        void Place(Actor a)
        {
            a.rt.anchoredPosition = CityToMap(a.pos);
            float flip = a.faceLeft ? -1f : 1f;
            // walking: a little hop with each step; standing: slow breathing
            float t = Time.unscaledTime + a.phase;
            float hop = a.walking ? Mathf.Abs(Mathf.Sin(a.walkT * 9f)) * 0.12f * Ppm : 0f;
            float breathe = a.walking ? 0f : Mathf.Sin(t * 2.1f) * 0.012f;
            float sq = a.walking ? 1f + Mathf.Sin(a.walkT * 18f) * 0.03f : 1f + breathe;
            a.body.localScale = new Vector3(flip / Mathf.Sqrt(sq), sq, 1f);
            a.body.anchoredPosition = new Vector2(0f, hop);
        }

        // ---------- moving ----------

        public override void Update()
        {
            if (me == null) return;
            float dt = Time.unscaledDeltaTime;
            if (inScene) { foreach (var a in heroes) Place(a); Place(me); return; }
            Vector2 dir = Vector2.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) dir.y += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) dir.y -= 1;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) dir.x -= 1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) dir.x += 1;
            if (dir.sqrMagnitude > 0f) { target = null; walkTo = null; dir = dir.normalized; }
            else if (target.HasValue)
            {
                var to = target.Value - me.pos;
                float stop = walkTo != null ? TalkReach * 0.7f : 0.08f;
                if (to.magnitude <= stop) { target = null; if (walkTo != null) { Talk(walkTo); walkTo = null; } }
                else dir = to.normalized;
            }
            me.walking = dir.sqrMagnitude > 0f;
            if (me.walking)
            {
                me.walkT += dt;
                if (Mathf.Abs(dir.x) > 0.15f) me.faceLeft = dir.x < 0f;
                var next = me.pos + dir * Speed * dt;
                // slide along walls: try both axes, then each alone
                if (Free(next)) me.pos = next;
                else if (Free(new Vector2(next.x, me.pos.y))) me.pos = new Vector2(next.x, me.pos.y);
                else if (Free(new Vector2(me.pos.x, next.y))) me.pos = new Vector2(me.pos.x, next.y);
                else { target = null; walkTo = null; }
            }
            Place(me);
            foreach (var a in heroes)
            {
                // heroes turn to look at you when you're close
                if ((a.pos - me.pos).magnitude < TalkReach * 1.4f) a.faceLeft = me.pos.x < a.pos.x;
                Place(a);
            }
            SortByDepth();
            Follow(false);

            var near = Nearest();
            talkBtn.gameObject.SetActive(near != null);
            if (near != null) talkText.text = "Talk to " + near.c.ShortName;
            inviteBtn.gameObject.SetActive(near != null && CanInvite(near));

            if (bubbleLeft > 0f)
            {
                bubbleLeft -= dt;
                if (bubbleOn != null)
                {
                    var p = (Vector2)view.InverseTransformPoint(bubbleOn.rt.position);
                    bubble.anchoredPosition = p + new Vector2(0, 2.1f * Ppm + 40f);
                }
                if (bubbleLeft <= 0f) bubble.gameObject.SetActive(false);
            }
        }

        bool Free(Vector2 p)
        {
            if (p.x - Radius < Walk.xMin || p.x + Radius > Walk.xMax || p.y - Radius < Walk.yMin || p.y + Radius > Walk.yMax) return false;
            if ((p - FountainAt).magnitude < FountainR + Radius) return false;
            foreach (var s in Solid)
                if (p.x + Radius > s.xMin && p.x - Radius < s.xMax && p.y + Radius > s.yMin && p.y - Radius < s.yMax) return false;
            foreach (var a in heroes) if ((a.pos - p).sqrMagnitude < (Radius * 2f) * (Radius * 2f)) return false;
            return true;
        }

        /// <summary>Nearer the bottom of the screen draws in front.</summary>
        void SortByDepth()
        {
            var all = new List<Actor>(heroes) { me };
            all.Sort((x, y) => y.pos.y.CompareTo(x.pos.y));
            for (int i = 0; i < all.Count; i++) all[i].rt.SetSiblingIndex(i);
        }

        /// <summary>The map slides so you stay in the middle, without showing past the courtyard's edges.</summary>
        void Follow(bool snap)
        {
            var want = -CityToMap(me.pos);
            var vs = view.rect.size; var ms = map.sizeDelta;
            float hx = Mathf.Max(0f, (ms.x - vs.x) * 0.5f), hy = Mathf.Max(0f, (ms.y - vs.y) * 0.5f);
            want = new Vector2(Mathf.Clamp(want.x, -hx, hx), Mathf.Clamp(want.y, -hy, hy));
            map.anchoredPosition = snap ? want : Vector2.Lerp(map.anchoredPosition, want, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 8f));
        }

        Actor Nearest()
        {
            Actor best = null; float bd = TalkReach;
            foreach (var a in heroes) { float d = (a.pos - me.pos).magnitude; if (d < bd) { bd = d; best = a; } }
            return best;
        }

        // ---------- talking ----------

        void Talk(Actor a)
        {
            if (a == null || a.c == null) return;
            a.faceLeft = me.pos.x < a.pos.x;
            me.faceLeft = a.pos.x < me.pos.x;
            string line;
            var lines = a.c.tapLines;
            if (a.line < 0 || lines == null || lines.Count == 0) { line = Game.DB.Greeting(a.c, DateTime.Now.Hour); a.line = 0; }
            else { line = lines[a.line % lines.Count]; a.line++; }
            bubbleText.text = "<b>" + a.c.ShortName + "</b>\n" + line;
            bubble.gameObject.SetActive(true);
            bubble.SetAsLastSibling();
            bubbleOn = a; bubbleLeft = 4f;
            AudioManager.I.Sfx("blip");
        }

        // ---------- invitations: the 3D city's outings and scenes, played over the 2D city ----------

        readonly Dictionary<string, List<LodgeCityScreen.InviteOption>> inviteCache = new Dictionary<string, List<LodgeCityScreen.InviteOption>>();

        List<LodgeCityScreen.InviteOption> Options(Actor a)
        {
            List<LodgeCityScreen.InviteOption> l;
            if (!inviteCache.TryGetValue(a.c.id, out l)) inviteCache[a.c.id] = l = LodgeCityScreen.InviteOptions(a.c.id);
            return l;
        }

        bool CanInvite(Actor a) { return a != null && a.c != null && Options(a).Count > 0; }

        void ShowInvites(Actor a)
        {
            var c = a.c;
            var m = GameRoot.I.Modal(780);
            GameRoot.ModalTitle(m, "Invite " + c.ShortName);
            if (LodgeCityScreen.InviteSpentToday)
                GameRoot.ModalText(m, "You've already spent time with someone today. Invite a hero again tomorrow.", 22, UI.Mute);
            else
            {
                GameRoot.ModalText(m, "Once a day, spend time with one hero. +" + LodgeCityScreen.InviteBondGain + " bond.", 22, UI.Mute);
                foreach (var o in Options(a))
                {
                    var oo = o;
                    bool ok = string.IsNullOrEmpty(o.why);
                    var b = UI.Button(m, o.name + (ok ? "" : "  " + o.why), () => { GameRoot.I.CloseModal(); GameRoot.I.StartCoroutine(PlayInvite(a, oo)); }, ok ? BtnStyle.Gold : BtnStyle.Dark, 24);
                    UI.Size(b, -1, 62); b.interactable = ok;
                }
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        RectTransform scene; Image sceneBg; RawImage sceneBack; Text sceneName, sceneText, placeTitle; RawImage sceneFace, sceneBody; RectTransform sceneChoices;
        bool advance; int pickMade;

        void BuildSceneUI()
        {
            scene = UI.Fill(UI.Node("Scene", root));
            sceneBg = UI.Image(scene, new Color(0, 0, 0, 0), UI.White, "Dark");
            UI.Fill(sceneBg.rectTransform);
            UI.Click(sceneBg, () => advance = true, false);
            // the place's painted backdrop (Muse, Resources/Lodge2D/Scenes), over the dark, under him
            sceneBack = UI.Node("Backdrop", scene).gameObject.AddComponent<RawImage>();
            sceneBack.raycastTarget = false; UI.Fill(sceneBack.rectTransform);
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

        IEnumerator Fade(float from, float to, float secs)
        {
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / secs) { if (sceneBg == null) yield break; sceneBg.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t)); yield return null; }
            if (sceneBg != null) sceneBg.color = new Color(0, 0, 0, to);
        }

        IEnumerator PlayInvite(Actor a, LodgeCityScreen.InviteOption o)
        {
            if (LodgeCityScreen.InviteSpentToday || inScene) yield break;
            LodgeCityScreen.SpendInvite(a.c.id);
            inScene = true; target = null; walkTo = null;
            talkBtn.gameObject.SetActive(false); inviteBtn.gameObject.SetActive(false); bubble.gameObject.SetActive(false);
            if (scene == null) BuildSceneUI();
            scene.gameObject.SetActive(true); scene.SetAsLastSibling();
            SetBoxVisible(false);
            sceneBody.enabled = false; sceneBack.enabled = false;
            placeTitle.text = o.place + "\n<size=26><color=#" + ColorUtility.ToHtmlStringRGB(UI.Mute) + ">With " + a.c.ShortName + "</color></size>";
            placeTitle.enabled = true;
            yield return Fade(0f, 0.96f, 0.5f);
            yield return new WaitForSecondsRealtime(1.3f);
            placeTitle.enabled = false;
            // the place's backdrop when Muse has painted it: it fades in over the dark; night outings at any-time places
            // are dimmed blue (the backdrops are painted in their outing's own light)
            var back = Resources.Load<Texture2D>("Lodge2D/Scenes/" + PlaceKey(o.place));
            if (back != null)
            {
                sceneBack.texture = back; sceneBack.enabled = true;
                int hr = DateTime.Now.Hour; bool dark = hr >= 20 || hr < 5;
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.5f) { sceneBack.color = new Color(1, 1, 1, t) * (dark ? new Color(0.55f, 0.6f, 0.85f, 1f) : Color.white); yield return null; }
                sceneBack.color = dark ? new Color(0.55f, 0.6f, 0.85f, 1f) : Color.white;
            }
            // his full-height side picture, facing left toward you; his portrait when he has none
            var side = Resources.Load<Sprite>("Sides/" + Game.Card(a.c.id) + "_full_l");
            var pic = side != null ? side : a.c.GetPortrait(Game.Owned(a.c.id) != null ? Game.Owned(a.c.id).costume : 0);
            if (pic != null) { sceneBody.texture = pic.texture; SetUv(sceneBody, pic); sceneBody.enabled = true; FitBody(pic); }
            yield return Fade(0.96f, 0.82f, 0.3f);
            SetBoxVisible(true);
            int branch = 0, choices = 0;
            for (int i = 0; i < o.lines.Count; i++)
            {
                var l = o.lines[i];
                if (l.branch != 0 && l.branch != branch) continue;   // the lines for the answer you didn't pick
                bool narration = string.IsNullOrEmpty(l.who);
                sceneName.text = narration ? "" : a.c.ShortName.ToUpperInvariant();
                sceneText.fontStyle = narration ? FontStyle.Italic : FontStyle.Normal;
                var face = narration ? UI.SunMedallion : (a.c.Expression(l.mood) ?? pic);
                sceneFace.enabled = face != null;
                if (face != null) { sceneFace.texture = face.texture; SetUv(sceneFace, face); }
                yield return TypeLine(l.text);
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
                    while (pickMade == 0) yield return null;
                    UI.Clear(sceneChoices);
                    branch = pickMade;
                    LodgeCityScreen.SaveSceneChoice(a.c.id, o.outing, ++choices, pickMade);
                    AudioManager.I.Sfx("click");
                    continue;
                }
                advance = false;
                while (!advance) yield return null;
            }
            // the bond, then back to the courtyard
            bool up = Game.AddBond(a.c.id, LodgeCityScreen.InviteBondGain);
            Game.Commit();
            AudioManager.I.Sfx(up ? "buff" : "heart");
            GameRoot.I.Toast("+" + LodgeCityScreen.InviteBondGain + " bond with " + a.c.ShortName + (up ? ". Bond rose to " + Game.Owned(a.c.id).bond + "! New stories may be open." : ""));
            SetBoxVisible(false); sceneBody.enabled = false; sceneBack.enabled = false;
            yield return Fade(0.82f, 0f, 0.5f);
            if (scene != null) scene.gameObject.SetActive(false);
            inviteCache.Clear();
            inScene = false;
        }

        /// <summary>A place's backdrop file name: "Pip's Loft" is pips_loft, "The Great Ball Court" great_ball_court.</summary>
        public static string PlaceKey(string place)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char ch in place.ToLowerInvariant())
                if (char.IsLetterOrDigit(ch)) sb.Append(ch);
                else if (ch == ' ' || ch == '-') { if (sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_'); }
            var k = sb.ToString().Trim('_');
            return k.StartsWith("the_") ? k.Substring(4) : k;
        }

        IEnumerator TypeLine(string text)
        {
            advance = false;
            sceneText.text = "";
            float shown = 0f;
            while (shown < text.Length)
            {
                if (advance) break;   // a tap shows the whole line
                shown += Time.unscaledDeltaTime * 55f;
                sceneText.text = text.Substring(0, Mathf.Min(text.Length, (int)shown));
                yield return null;
            }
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

        public override void OnKey(KeyCode k)
        {
            if (inScene) { if (k == KeyCode.Space || k == KeyCode.Return || k == KeyCode.E) advance = true; return; }
            if (k == KeyCode.Escape) GameRoot.I.Navigate(ScreenId.Interact);
            else if (k == KeyCode.E || k == KeyCode.Space || k == KeyCode.Return) { var n = Nearest(); if (n != null) Talk(n); }
        }

        /// <summary>Tap or hold on the map to walk there.</summary>
        class TouchPad : MonoBehaviour, IPointerDownHandler, IDragHandler
        {
            public Action<Vector2> onPoint;
            public void OnPointerDown(PointerEventData e) { if (onPoint != null) onPoint(e.position); }
            public void OnDrag(PointerEventData e) { if (onPoint != null) onPoint(e.position); }
        }
    }
}
