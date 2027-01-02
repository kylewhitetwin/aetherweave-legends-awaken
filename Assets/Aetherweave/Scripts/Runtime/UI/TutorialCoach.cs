using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The tutorial on screen. Tezca's panel explains, a spotlight shows what to tap (taps elsewhere are
    /// blocked during a step), and story scenes carry the plot. Lessons start by themselves when their feature
    /// unlocks. UI code registers tap targets with Mark(key, button); game code reports events with Tutorial.Signal.
    /// </summary>
    public partial class TutorialCoach : MonoBehaviour
    {
        [AutoStaticsCleanup] public static TutorialCoach I { get; private set; }

        // ---------- tap targets ----------

        [AutoStaticsCleanup] static readonly Dictionary<string, Component> marks = new Dictionary<string, Component>();

        /// <summary>Registers a tap target. Buttons also report their taps to the coach.</summary>
        public static void Mark(string key, Component c)
        {
            if (c == null) return;
            marks[key] = c;
            var b = c as Button ?? c.GetComponent<Button>();
            if (b != null) b.onClick.AddListener(() => { if (I != null) I.Tapped(key); });
        }

        static RectTransform Find(string key)
        {
            Component c;
            if (key == null || !marks.TryGetValue(key, out c) || c == null) return null;
            if (!c.gameObject.activeInHierarchy) return null;
            return c.transform as RectTransform;
        }

        // ---------- lessons ----------

        enum Kind { Tap, Say, Scene, Signal, Act, Fanfare, Show }

        class Beat
        {
            public Kind kind;
            public string key, text, signal, scene;
            public Action act;
            /// <summary>Text worked out when the step shows (for numbers read from the game's settings).</summary>
            public Func<string> textFn;
            public Feature feature;
            /// <summary>Skips the step when its goal is already met (the player got ahead of the lesson).</summary>
            public Func<bool> skip;
        }

        class Lesson
        {
            public string id;
            public Func<bool> ready;
            public List<Beat> beats = new List<Beat>();
            public Action onFinish;
        }

        static Beat Tap(string key, string text) { return new Beat { kind = Kind.Tap, key = key, text = text }; }
        static Beat Say(string text) { return new Beat { kind = Kind.Say, text = text }; }
        /// <summary>Points at a part of the screen while the guide talks; a tap anywhere (or Next) moves on.</summary>
        static Beat Show(string key, Func<string> text) { return new Beat { kind = Kind.Show, key = key, textFn = text }; }
        static Beat Scene(string id) { return new Beat { kind = Kind.Scene, scene = id }; }
        static Beat Wait(string signal, string key, string text) { return new Beat { kind = Kind.Signal, signal = signal, key = key, text = text }; }
        static Beat Act(Action a) { return new Beat { kind = Kind.Act, act = a }; }
        static Beat Fanfare(Feature f) { return new Beat { kind = Kind.Fanfare, feature = f }; }
        static Beat Unless(Beat b, Func<bool> done) { b.skip = done; return b; }

        static bool HasEquipped(string heroId, bool signature)
        {
            var h = Game.Owned(heroId);
            var d = h != null ? Weapons.Data(Weapons.Item(h.weapon)) : null;
            return d != null && d.IsSignature == signature;
        }

        static bool On(params ScreenId[] ids)
        {
            var cur = GameRoot.I.CurrentId;
            if (cur == ScreenId.CampaignMap3D) cur = ScreenId.Campaign;   // the Story screen, as a map
            foreach (var id in ids) if (cur == id) return true;
            return false;
        }

        List<Lesson> Lessons()
        {
            var l = new List<Lesson>();
            var S = Game.Save;
            // 1. waking up: the prologue, then into stage 1-1
            l.Add(new Lesson
            {
                id = "prologue",
                ready = () => S.cleared.Count == 0 && On(ScreenId.Home),
                beats =
                {
                    Scene("tut_prologue"),
                    Tap("nav_Campaign", "Frightened beasts are loose in the market. Open Story."),
                    Tap("stage_1-1", "Every stage you clear moves the story on and can open something new. The market first!"),
                    Tap("stage_battle", "We won't be alone down there. I'm right beside you. Let's go!"),
                }
            });
            // 2. after 1-1: levelling
            l.Add(new Lesson
            {
                id = "levelup",
                ready = () => Unlocks.Has(Feature.LevelUp) && On(ScreenId.Campaign, ScreenId.Home),
                beats =
                {
                    Fanfare(Feature.LevelUp),
                    Act(() => { Farm.Add(Farm.DishId("atole"), 6); S.gold += 200; Game.Commit(); GameRoot.I.Toast("+6 Atole · +200 cacao beans"); }),   // the seeds come with the farm (first visit)
                    Say("The stallholders wouldn't let us leave without these. Six cups of Atole and 200 cacao beans, for saving the market."),
                    Tap("nav_Heroes", "Heroes grow stronger with every level. Open Heroes."),
                    Tap("hero_pip", "Tochin fought with a broom. Let's start with him."),
                    Tap("hero_tonic", "A cup of Atole gives 400 EXP. Use one on Tochin. Train does the same for beans."),
                    Say("Each level raises HP, ATK, DEF and SPD. The first clear of a stage gives double EXP. Share the other Atole with the team whenever you like."),
                }
            });
            // 3. after 1-3: the beginner banner, the open banners, then Build Team
            l.Add(new Lesson
            {
                id = "summon",
                ready = () => Unlocks.Has(Feature.Summon) && Tutorial.BeginnerAvailable && On(ScreenId.Campaign, ScreenId.Home, ScreenId.Heroes),
                beats =
                {
                    Fanfare(Feature.Summon),
                    Scene("tut_summon"),
                    Tap("nav_Summon", "Open Summon."),
                    Unless(Tap("beginner_choose", "First, choose the hero your tenth summon will bring."), () => Tutorial.Pick != null),
                    Unless(Wait("beginner_picked", null, null), () => Tutorial.Pick != null),
                    Unless(Tap("beginner_pull", "Now wake the Sunstone! The First Light is free."), () => !Tutorial.BeginnerAvailable),
                    Unless(Wait("beginner_done", null, null), () => !Tutorial.BeginnerAvailable && !GameRoot.I.OverlayOpen),
                    Scene("tut_banners"),
                    Tap("nav_Heroes", "Let's put your new hero in the team. Open Heroes."),
                    Tap("herotab_1", "Build Team is where you choose your five."),
                    Tap("team_auto", "Auto puts your five strongest heroes in the team."),
                    Show("team_front", () => "Enemies aim at your front row about " + Pct(Game.DB.battle.frontRowTargetChance) + " of the time, and melee attacks can't reach the back row until the front falls. Put your toughest heroes here."),
                    Show("team_formation", () => "Shield Wall puts three in front, and they take less damage. Arrow Line puts three in back, and the back row hits and heals harder."),
                    Show("team_elements", () => "Two heroes of one element get +" + Pct(Game.DB.battle.resonance2) + " ATK; three or more get +" + Pct(Game.DB.battle.resonance3) + "."),
                    Show("team_help", () => "Forget any of this? Tap here, and the Weaver's Codex has it all."),
                    Say("That's your team. Tap heroes to swap them by hand, and hold a hero to see his details."),
                }
            });
            // 4. after 1-3: the free forging and the right weapon for the right hero
            l.Add(new Lesson
            {
                id = "forge",
                ready = () => Unlocks.Has(Feature.Weapons) && Tutorial.Done("summon") && Tutorial.FreeForge && Tutorial.Pick != null && On(ScreenId.Campaign, ScreenId.Home, ScreenId.Heroes),
                beats =
                {
                    Fanfare(Feature.Weapons),
                    Scene("tut_forge"),
                    Tap("nav_Summon", "Open Summon."),
                    Tap("banner_forge", "The Fangforge is the weapon banner."),
                    Unless(Tap("forge_1", "Your first forging is free."), () => !Tutorial.FreeForge),
                    Unless(Wait("forge_done", null, null), () => !Tutorial.FreeForge && !GameRoot.I.OverlayOpen),
                    Tap("nav_Heroes", "That's " + PickName() + "'s signature weapon. Let's equip it. Open Heroes."),
                    Tap("hero_" + (Tutorial.Pick != null ? Tutorial.Pick.id : ""), "Open " + PickName() + "."),
                    Tap("equip_weapon", "Tap the weapon slot on the Stats tab."),
                    Unless(Wait("equip_signature", null, "Pick the weapon marked ★ Signature. The green numbers show what it adds."), () => Tutorial.Pick != null && HasEquipped(Tutorial.Pick.id, true)),
                    Act(GiveLindenAStaff),
                    Say("Garrick sent a Healer's staff for Mazātl too. A signature fits only its own hero, but a class weapon fits any hero of that class."),
                    Tap("nav_Heroes", "Back to Heroes."),
                    Tap("hero_rowan", "Open Mazātl."),
                    Tap("equip_weapon", "Tap his weapon slot."),
                    Unless(Wait("equip_class", null, "Pick the staff marked Class fit."), () => HasEquipped("rowan", false)),
                    Say("The right weapon for the right hero: signatures for their owner, class weapons for the class. You can always open the Weaver's Codex in Account to read this again."),
                }
            });
            // the Hearth's city map, the first time it opens (Kyle, 1 Jan 2027)
            l.Add(new Lesson
            {
                id = "hearth",
                ready = () => HearthCity.On && Unlocks.Has(Feature.Interact) && On(ScreenId.HearthMap),
                beats =
                {
                    Show("hearth_greeter", () => "There's always somebody here to greet you. Tap him to talk, or to spend time together."),
                    Show("hearth_pin", () => "See a bright face on the map? He's there right now. Tap it and say hello!"),
                    Show("hearth_room", () => "This one's yours! Your keepsakes live there. Now and then, somebody drops by."),
                    Show("hearth_today", () => "Here's what's left for today: a scene, a ball match, and two friends to find."),
                    Show("hearth_find", () => "Looking for somebody? This tells you where everybody is, and who has news."),
                }
            });
            return l;
        }

        /// <summary>Test mode: plays a lesson again.</summary>
        public void Replay(string id)
        {
            foreach (var ls in Lessons()) if (ls.id == id) { lesson = ls; beat = 0; beatStart = Time.unscaledTime; sceneStarted = fanfareShown = false; return; }
        }

        static string PickName() { var p = Tutorial.Pick; return p != null ? p.ShortName : "your hero"; }

        static void GiveLindenAStaff()
        {
            var linden = Game.DB.Character("rowan");
            var w = Tutorial.ClassWeaponFor(linden);
            if (w == null) return;
            bool owned = false;
            foreach (var it in Game.Save.weapons) if (it.id == w.id) owned = true;
            if (!owned) { Weapons.Grant(w); Game.Commit(); }
        }

        Lesson lesson;
        SaveData guidedSave;   // whose lesson this is
        int beat;
        float lessonCheck;
        string lastSignal;

        void Awake()
        {
            I = this;
            Tutorial.Signalled += OnSignal;
        }

        void OnDestroy() { Tutorial.Signalled -= OnSignal; if (I == this) I = null; }

        void OnSignal(string s)
        {
            lastSignal = s;
            if (lesson != null && beat < lesson.beats.Count && lesson.beats[beat].kind == Kind.Signal && lesson.beats[beat].signal == s) Next();
        }

        void Tapped(string key)
        {
            if (lesson == null || beat >= lesson.beats.Count) return;
            var b = lesson.beats[beat];
            if (b.kind == Kind.Tap && b.key == key) Next();
        }

        float beatStart;

        void Next()
        {
            beatStart = Time.unscaledTime;
            beat++;
            sceneStarted = false;
            fanfareShown = false;
            Hide();
            if (lesson != null && beat >= lesson.beats.Count) EndLesson();
        }

        void EndLesson()
        {
            if (lesson == null) return;
            Tutorial.Finish(lesson.id);
            if (lesson.onFinish != null) lesson.onFinish();
            lesson = null;
            Hide();
        }

        public void SkipAll()
        {
            Tutorial.Skip();
            lesson = null;
            ClearHint();
            Hide();
            GameRoot.I.Toast("Tutorial skipped. The Weaver's Codex in Account explains everything.");
        }

        bool sceneStarted, fanfareShown;

        void Update()
        {
            if (Game.Save == null || GameRoot.I == null) return;
            // another save (Reset progress, a restored backup): start fresh. A lesson left half done kept the opening scene from
            // playing after a reset (Kyle, 27 Dec)
            if (!ReferenceEquals(Game.Save, guidedSave))
            {
                if (guidedSave != null) { lesson = null; beat = 0; sceneStarted = false; fanfareShown = false; ClearHint(); }
                guidedSave = Game.Save;
            }
            // a battle's own lesson comes before any other (Kyle, 27 Dec: a leftover prologue step hid it)
            if (hintText != null) { DrawHint(); return; }
            if (lesson == null)
            {
                lessonCheck -= Time.unscaledDeltaTime;
                if (lessonCheck > 0) return;
                lessonCheck = 0.4f;
                if (GameRoot.I.ModalOpen || GameRoot.I.OverlayOpen || GameRoot.I.CurrentId == ScreenId.Battle || GameRoot.I.CurrentId == ScreenId.BattleStage || GameRoot.I.CurrentId == ScreenId.Title) return;
                if (Tutorial.Active)
                {
                    foreach (var ls in Lessons())
                        if (!Tutorial.Done(ls.id) && ls.ready()) { lesson = ls; beat = 0; sceneStarted = false; fanfareShown = false; break; }
                }
                // features with no lesson of their own (or every feature, once the tutorial is skipped): announce them
                if (lesson == null) Announce();
                return;
            }
            if (beat >= lesson.beats.Count) { EndLesson(); return; }
            var b = lesson.beats[beat];
            if (b.skip != null && b.skip()) { Next(); return; }
            switch (b.kind)
            {
                case Kind.Act:
                    b.act(); Next(); return;
                case Kind.Scene:
                    Hide();
                    if (!sceneStarted)
                    {
                        if (GameRoot.I.ModalOpen || GameRoot.I.OverlayOpen) return;
                        var sc = Game.DB.Story(b.scene);
                        if (sc == null) { Next(); return; }
                        sceneStarted = true;
                        GameRoot.I.Story.Play(sc, () => Next(), -1, null, sc.title);
                    }
                    return;
                case Kind.Fanfare:
                    Hide();
                    if (!fanfareShown)
                    {
                        if (GameRoot.I.ModalOpen || GameRoot.I.OverlayOpen) return;
                        fanfareShown = true;
                        ShowFanfare(b.feature, () => Next());
                    }
                    return;
                case Kind.Say:
                    Draw(null, b.text, true);
                    return;
                case Kind.Show:
                {
                    var t = Find(b.key);
                    if (t == null) { Next(); return; } // nothing to point at (an empty team): skip the step
                    if (GameRoot.I.Blocked(t)) { Hide(); return; }
                    Draw(t, b.textFn != null ? b.textFn() : b.text, true);
                    shield.raycastTarget = true; // the spotlit part only shows; it can't be pressed during this step
                    if (Time.unscaledTime - beatStart > 0.5f && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))) Next();
                    return;
                }
                case Kind.Tap:
                case Kind.Signal:
                {
                    shield.raycastTarget = false;
                    var t = Find(b.key);
                    if (b.kind == Kind.Signal && t == null)
                    {
                        if (b.text != null && !GameRoot.I.OverlayOpen) DrawTip(b.text); else Hide();
                        return;
                    }
                    // the 3D map has no side menu: the way to it is the Home button
                    if (t == null && b.key != null && b.key.StartsWith("nav_") && GameRoot.I.CurrentId == ScreenId.CampaignMap3D)
                    {
                        var home = Find("map_home");
                        if (home != null && !GameRoot.I.Blocked(home)) { Draw(home, "First, back to Home. The menu is there.", false); return; }
                    }
                    if (t == null || GameRoot.I.Blocked(t)) { Hide(); return; }
                    Draw(t, b.text, false);
                    return;
                }
            }
        }

        /// <summary>
        /// True while the tutorial has something to show right now (a lesson in progress or ready to start, or a new
        /// feature to announce). Stage cards wait for it, so players see what they unlocked before moving on.
        /// </summary>
        public bool Pending()
        {
            if (!Tutorial.Active || Game.Save == null || TestMode.On) return false;   // test mode: nothing waits for a lesson
            // a lesson pointing at a stage card (the prologue's 1-1) is what the stage tap is for
            if (lesson != null) return !(beat < lesson.beats.Count && lesson.beats[beat].kind == Kind.Tap && lesson.beats[beat].key != null && lesson.beats[beat].key.StartsWith("stage_"));
            foreach (var ls in Lessons()) if (!Tutorial.Done(ls.id) && ls.ready()) return true;
            var unseen = Unlocks.Unseen();
            unseen.RemoveAll(r => (r.feature == Feature.LevelUp && !Tutorial.Done("levelup")) || ((r.feature == Feature.Summon || r.feature == Feature.BuildTeam) && !Tutorial.Done("summon") && Tutorial.BeginnerAvailable) || (r.feature == Feature.Weapons && !Tutorial.Done("forge") && Tutorial.FreeForge));
            return unseen.Count > 0;
        }

        /// <summary>Announces features that opened without a lesson: one window per stage's worth of unlocks, then its story scene.</summary>
        void Announce()
        {
            var unseen = Unlocks.Unseen();
            if (unseen.Count == 0) return;
            // the lesson features wait for their lesson while the tutorial is on
            if (Tutorial.Active) unseen.RemoveAll(r => (r.feature == Feature.LevelUp && !Tutorial.Done("levelup")) || ((r.feature == Feature.Summon || r.feature == Feature.BuildTeam) && !Tutorial.Done("summon") && Tutorial.BeginnerAvailable) || (r.feature == Feature.Weapons && !Tutorial.Done("forge") && Tutorial.FreeForge));
            if (unseen.Count == 0) return;
            var first = unseen[0];
            ShowFanfare(first.feature, () =>
            {
                if (first.feature == Feature.Skills && Tutorial.Active) { Game.Save.scrolls += 5; Game.Commit(); GameRoot.I.Toast("+5 Painted Codices"); }
                var sc = Tutorial.Active && !string.IsNullOrEmpty(first.scene) && !Game.Save.tutDone.Contains("scene_" + first.scene) ? Game.DB.Story(first.scene) : null;
                if (sc != null) { Tutorial.Finish("scene_" + first.scene); GameRoot.I.Story.Play(sc, () => { }, -1, null, sc.title); }
            });
        }

        /// <summary>"New feature" window for a feature and anything else the same stage opened.</summary>
        public static void ShowFanfare(Feature f, Action done)
        {
            var rule = Unlocks.Of(f);
            var group = new List<Unlocks.Rule>();
            foreach (var r in Unlocks.Rules) if (r.stage == rule.stage && Unlocks.Has(r.feature) && (r.feature == f || !Game.Save.unlockSeen.Contains(r.feature.ToString()))) group.Add(r);
            // lesson features in the same group keep their own announcement
            group.RemoveAll(r => r.feature != f && Tutorial.Active && ((r.feature == Feature.Weapons && Tutorial.FreeForge) || (r.feature == Feature.Summon && Tutorial.BeginnerAvailable)));
            // a feature with its own story scene keeps its own window, or the scene would never play (the farm, when it shared 1-3 with summoning)
            group.RemoveAll(r => r.feature != f && Tutorial.Active && !string.IsNullOrEmpty(r.scene) && !Game.Save.tutDone.Contains("scene_" + r.scene));
            foreach (var r in group) Unlocks.MarkSeen(r.feature);
            var m = GameRoot.I.Modal(1000);
            AudioManager.I.Sfx("reveal4");
            Haptics.Ultimate();
            GameRoot.ModalTitle(m, group.Count > 1 ? "New features unlocked" : "New feature unlocked");
            GameRoot.ModalText(m, "Stage " + rule.stage + " cleared", 24, UI.Mute);
            foreach (var r in group)
            {
                var row = Widgets.Row(m, 110, 20);
                var ic = UI.Image(row, Color.white, Game.DB.MenuIcon(r.icon) ?? Farm.Art(r.icon), "Icon"); ic.preserveAspect = true; UI.Size(ic, 96, 96);   // the farm's icon lives in Resources/Farm
                if (ic.sprite == null) { ic.sprite = UI.Star; ic.color = UI.Gold; }
                var t = UI.Text(row, "<b>" + r.name + "</b>\n<size=22><color=#cbb99e>" + r.desc + "</color></size>", 30, UI.Gold, TextAnchor.MiddleLeft, true);
                UI.Size(t, 780, 110);
            }
            var br = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(br, "Continue", () => { GameRoot.I.CloseModal(); if (done != null) done(); }, BtnStyle.Gold, 28), 280, 66);
        }

        // ---------- battle coaching (used by BattleScreen) ----------

        string hintKey, hintText;
        bool hintBlock;

        /// <summary>Shows a step outside a lesson: a spotlight on a target (block = taps elsewhere are ignored) or a tip.</summary>
        public void Hint(string key, string text, bool block)
        {
            hintKey = key; hintText = text; hintBlock = block;
        }

        public void ClearHint()
        {
            if (hintKey == null && hintText == null && hintSpot == null) return;   // nothing of the battle's: a lesson's panel stays
            hintKey = null; hintText = null; hintSpot = null; bigHint = false; HintShowing = false;
            Look(false); Hide();
        }

        /// <summary>The hint was drawn on this frame or the last (the battle locks its other buttons only then).</summary>
        public bool HintShowing { get; private set; }
        Func<Rect?> hintSpot;    // a spot in screen pixels instead of a button (an enemy on the stage)
        bool bigHint;            // the battle lesson's larger panel and round ring

        /// <summary>The battle lesson: a button to press (block) or to point at, with the larger panel.</summary>
        public void BattleHint(string key, string text, bool block) { Hint(key, text, block); hintSpot = null; bigHint = true; }
        /// <summary>The battle lesson: something on the stage to tap.</summary>
        public void BattleHint(Func<Rect?> where, string text) { Hint(null, text, true); hintSpot = where; bigHint = true; }

        /// <summary>A battle with a lesson begins: the way into it is behind us, however the player got here.</summary>
        public void BattleBegins()
        {
            if (lesson != null && lesson.id == "prologue") EndLesson();
        }

        void DrawHint()
        {
            Look(bigHint);
            HintShowing = false;
            if (GameRoot.I.ModalOpen || GameRoot.I.OverlayOpen) { Hide(); return; }
            if (hintSpot != null)
            {
                var r = hintSpot();
                if (!r.HasValue) { DrawTip(hintText); return; }
                Vector2 a, b;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, r.Value.position, null, out a);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, r.Value.position + r.Value.size, null, out b);
                DrawHole(Rect.MinMaxRect(a.x, a.y, b.x, b.y), hintText, false);
                HintShowing = true;
                return;
            }
            var t = Find(hintKey);
            if (hintBlock && t != null) HintShowing = true;
            if (hintBlock && t != null && !GameRoot.I.Blocked(t)) { Draw(t, hintText, false); return; }
            if (hintText != null && !GameRoot.I.ModalOpen) DrawTip(hintText, t); else Hide();
        }

        // ---------- drawing ----------

        RectTransform layer, spot, panel, pointer;
        Image shield;
        Image[] dims;
        Text panelText;
        Button nextBtn, skipBtn;
        Image guide;

        public void Build(RectTransform parent)
        {
            layer = UI.Fill(UI.Node("Coach", parent));
            dims = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                dims[i] = UI.Image(layer, new Color(0.026f, 0.022f, 0.018f, 0.62f), UI.White, "Dim" + i);
                dims[i].raycastTarget = true;
                var rt = dims[i].rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0, 0);
            }
            spot = UI.Node("Spot", layer);
            spot.anchorMin = spot.anchorMax = new Vector2(0.5f, 0.5f); spot.pivot = new Vector2(0.5f, 0.5f);
            shield = UI.Image(spot, Color.clear, UI.White, "Shield");
            UI.Fill(shield.rectTransform);
            shield.raycastTarget = false;
            foreach (var side in new[] { "T", "B", "L", "R" })
            {
                var e = UI.Image(spot, UI.Gold, UI.White, "Edge" + side);
                e.raycastTarget = false;
                var r = e.rectTransform;
                if (side == "T") { r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.offsetMin = new Vector2(-6, 0); r.offsetMax = new Vector2(6, 6); }
                if (side == "B") { r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(1, 0); r.offsetMin = new Vector2(-6, -6); r.offsetMax = new Vector2(6, 0); }
                if (side == "L") { r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(0, 1); r.offsetMin = new Vector2(-6, 0); r.offsetMax = new Vector2(0, 0); }
                if (side == "R") { r.anchorMin = new Vector2(1, 0); r.anchorMax = new Vector2(1, 1); r.offsetMin = new Vector2(0, 0); r.offsetMax = new Vector2(6, 0); }
            }
            // the battle lesson's round gold ring, in place of the square frame
            var round = UI.Image(spot, UI.Gold, UI.Ring, "Round");
            round.raycastTarget = false; round.preserveAspect = true;
            roundRing = round.rectTransform;
            round.gameObject.SetActive(false);
            var pimg = UI.Image(layer, Color.white, Game.DB != null ? Game.DB.MenuIcon("pointer") : null, "Pointer");
            pimg.preserveAspect = true; pimg.raycastTarget = false;
            if (pimg.sprite == null) { pimg.sprite = UI.Diamond; pimg.color = UI.Gold; }
            pointer = pimg.rectTransform;
            pointer.anchorMin = pointer.anchorMax = new Vector2(0.5f, 0.5f); pointer.sizeDelta = new Vector2(90, 90);

            var p = UI.Panel(layer, new Color32(33, 27, 23, 246));
            UI.Outline(p, UI.Gold, 2);
            panel = p.rectTransform;
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f); panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(1000, 190);
            var ring = UI.Image(panel, UI.Gold, UI.Circle, "Ring");
            UI.Place(ring.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(140, 140));
            guideRing = ring.rectTransform;
            var mask = UI.Image(ring.transform, Color.white, UI.Circle, "Mask");
            UI.Fill(mask.rectTransform, 4, 4, 4, 4);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var tezca = Game.DB != null ? (Game.DB.Character(Game.PrinceId) ?? Game.DB.Character("tezca")) : null;   // the young prince guides (his everyday outfit)
            guide = UI.Image(mask.transform, Color.white, tezca != null ? tezca.portrait : null, "Guide");
            guide.preserveAspect = true;
            UI.Fill(guide.rectTransform, -10, -30, -10, 0);
            panelText = UI.Text(panel, "", 26, UI.Ink, TextAnchor.MiddleLeft);
            UI.Fill(panelText.rectTransform, 180, 16, 30, 16);
            nextBtn = UI.Button(panel, "Next", () => { if (lesson != null && beat < lesson.beats.Count && (lesson.beats[beat].kind == Kind.Say || lesson.beats[beat].kind == Kind.Show) && Time.unscaledTime - beatStart > 0.3f) Next(); }, BtnStyle.Gold, 24);
            UI.Place(nextBtn.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 16), new Vector2(150, 54));
            skipBtn = UI.Button(panel, "Skip tutorial", () => GameRoot.I.Confirm("Skip the tutorial?", "Tezca stops guiding you. Features still open as you clear stages, your free summons stay, and the Weaver's Codex in Account explains everything.", "Skip", SkipAll), BtnStyle.Ghost, 18);
            UI.Place(skipBtn.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -10), new Vector2(170, 40));
            Hide();
        }

        void Hide() { if (layer != null) layer.gameObject.SetActive(false); }

        /// <summary>How far down the battle's panel sits: under the turn order (canvas units, set by the battle).</summary>
        [NonSerialized] public float BattleTop = 190f;
        bool bigNow;

        /// <summary>The battle lesson's look: larger words and face, and a darker surround. Everything else keeps the usual one.</summary>
        void Look(bool big)
        {
            if (panel == null || big == bigNow) return;
            bigNow = big;
            panel.sizeDelta = big ? new Vector2(1180, 220) : new Vector2(1000, 190);
            panelText.fontSize = big ? 38 : 26;
            UI.Fill(panelText.rectTransform, big ? 216 : 180, 16, 30, big && Tutorial.Active ? 44 : 16);
            guideRing.sizeDelta = big ? new Vector2(178, 178) : new Vector2(140, 140);
            foreach (var d in dims) d.color = new Color(0.026f, 0.022f, 0.018f, big ? 0.72f : 0.62f);
            foreach (Transform e in spot) if (e.name.StartsWith("Edge")) e.gameObject.SetActive(!big);
            roundRing.gameObject.SetActive(big);
            pointer.sizeDelta = big ? new Vector2(130, 130) : new Vector2(90, 90);
        }
        RectTransform guideRing, roundRing;

        /// <summary>Spotlight on a target (or a full dim with no target) and the guide's panel.</summary>
        void Draw(RectTransform target, string text, bool withNext)
        {
            if (layer == null) return;
            Rect? at = null;
            if (target != null)
            {
                // a battle command: light the whole of it, its carved rim and its name plate
                if (bigHint && target.parent is RectTransform && target.parent.parent != null && target.parent.parent.name == "Commands") target = (RectTransform)target.parent;
                var c = new Vector3[4];
                target.GetWorldCorners(c);
                Vector2 bl = layer.InverseTransformPoint(c[0]), tr = layer.InverseTransformPoint(c[2]);
                at = Rect.MinMaxRect(bl.x - 8, bl.y - 8, tr.x + 8, tr.y + 8);
            }
            DrawHole(at, text, withNext);
        }

        void DrawHole(Rect? target, string text, bool withNext)
        {
            layer.gameObject.SetActive(true);
            layer.SetAsLastSibling();
            var half = layer.rect.size * 0.5f;
            Rect hole = target ?? new Rect(0, 0, 0, 0);
            // four dims around the hole (a zero hole means the whole screen is dimmed)
            Rect full = new Rect(-half.x, -half.y, half.x * 2, half.y * 2);
            if (target == null) { SetDim(0, full); SetDim(1, Rect.zero); SetDim(2, Rect.zero); SetDim(3, Rect.zero); }
            else
            {
                SetDim(0, Rect.MinMaxRect(full.xMin, hole.yMax, full.xMax, full.yMax));
                SetDim(1, Rect.MinMaxRect(full.xMin, full.yMin, full.xMax, hole.yMin));
                SetDim(2, Rect.MinMaxRect(full.xMin, hole.yMin, hole.xMin, hole.yMax));
                SetDim(3, Rect.MinMaxRect(hole.xMax, hole.yMin, full.xMax, hole.yMax));
            }
            spot.gameObject.SetActive(target != null);
            pointer.gameObject.SetActive(target != null);
            if (target != null)
            {
                spot.anchoredPosition = hole.center; spot.sizeDelta = hole.size;
                if (bigNow) UI.Place(roundRing, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 6), new Vector2(hole.width + 12, hole.width + 12));   // round the disc, above its name plate
                float bob = Mathf.Sin(Time.unscaledTime * 6f) * 10f;
                bool fromAbove = hole.yMax + 110 < half.y;
                pointer.localEulerAngles = new Vector3(0, 0, fromAbove ? 0 : 180);
                pointer.anchoredPosition = new Vector2(hole.center.x, fromAbove ? hole.yMax + 56 + bob : hole.yMin - 56 - bob);
                foreach (var g in spot.GetComponentsInChildren<Image>()) if (g != shield) g.color = new Color(UI.Gold.r, UI.Gold.g, UI.Gold.b, 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 5f));
            }
            ShowPanel(text, withNext, target != null ? hole : (Rect?)null, half);
        }

        /// <summary>A tip that doesn't block: just the panel (and a pointer, if there is a target).</summary>
        void DrawTip(string text, RectTransform target = null)
        {
            if (layer == null) return;
            layer.gameObject.SetActive(true);
            layer.SetAsLastSibling();
            for (int i = 0; i < 4; i++) SetDim(i, Rect.zero);
            spot.gameObject.SetActive(false);
            var half = layer.rect.size * 0.5f;
            Rect? hole = null;
            if (target != null && !GameRoot.I.Blocked(target))
            {
                var c = new Vector3[4];
                target.GetWorldCorners(c);
                Vector2 bl = layer.InverseTransformPoint(c[0]), tr = layer.InverseTransformPoint(c[2]);
                hole = Rect.MinMaxRect(bl.x, bl.y, tr.x, tr.y);
                float bob = Mathf.Sin(Time.unscaledTime * 6f) * 10f;
                bool fromAbove = hole.Value.yMax + 110 < half.y;
                pointer.gameObject.SetActive(true);
                pointer.localEulerAngles = new Vector3(0, 0, fromAbove ? 0 : 180);
                pointer.anchoredPosition = new Vector2(hole.Value.center.x, fromAbove ? hole.Value.yMax + 56 + bob : hole.Value.yMin - 56 - bob);
            }
            else pointer.gameObject.SetActive(false);
            ShowPanel(text, false, hole, half);
        }

        void ShowPanel(string text, bool withNext, Rect? avoid, Vector2 half)
        {
            panel.gameObject.SetActive(!string.IsNullOrEmpty(text));
            panelText.text = text ?? "";
            nextBtn.gameObject.SetActive(withNext);
            skipBtn.gameObject.SetActive(Tutorial.Active);
            // the panel sits at the bottom, unless the target is down there
            float tall = panel.sizeDelta.y * 0.5f;
            if (bigHint) { panel.anchoredPosition = new Vector2(0, half.y - BattleTop - tall); return; }
            bool top = (avoid.HasValue && avoid.Value.center.y < 0) || GameRoot.I.CurrentId == ScreenId.Battle || GameRoot.I.ModalOpen;
            panel.anchoredPosition = new Vector2(0, top ? half.y - 130 - 100 : -half.y + 130);
        }

        void SetDim(int i, Rect r)
        {
            var rt = dims[i].rectTransform;
            dims[i].gameObject.SetActive(r.width > 0 && r.height > 0);
            rt.anchoredPosition = r.position; rt.sizeDelta = r.size;
        }

        // ---------- the Weaver's Codex ----------

        static string Pct(float f) { return Mathf.RoundToInt(f * 100) + "%"; }

        /// <summary>How teams work, with the numbers from the battle settings.</summary>
        static string TeamsText()
        {
            var b = Game.DB.battle;
            return "Bring up to five heroes into battle. On the team screen, tap a hero to add or remove him, or hold to open his page. "
                + "Enemies aim at your front row about " + Pct(b.frontRowTargetChance) + " of the time. Melee attacks can't reach the back row until the front row falls, and that goes for both sides. "
                + "Shield Wall puts three heroes in front, and the front row takes less damage. Arrow Line puts three in back, and the back row hits and heals harder. "
                + "Two heroes of one element get +" + Pct(b.resonance2) + " ATK; three or more get +" + Pct(b.resonance3) + ".";
        }

        static readonly string[][] Basics =
        {
            new[] { "Battle", "" },   // its page is drawn: BattlePage
            new[] { "Elements", "" },   // its page is drawn: ElementsPage
            new[] { "Classes", "" },   // its page is drawn: ClassesPage
            new[] { "Story", "Each stage you clear moves the story on and can open a new feature. A first clear pays gems and double hero EXP." },
            new[] { "Summoning", "100 Aether Gems or one Summon Ticket a summon, 1,000 for ten. A 4-star at least every 10 summons, a 5-star by summon 50. On a limited banner, a 5-star has a 50% chance to be the featured hero; if not, the next one is. Every summon leaves Moonglints for the rebate exchange." },
            new[] { "Weapons", "The Fangforge forges weapons with Fang Crystals. A signature weapon fits only its own hero. A class weapon fits any hero of its class, and Specialists can use any class weapon. Equip them on the hero page's Stats tab." },
            new[] { "Levels", "Dishes give EXP (Atole 400, more for bigger dishes); Train spends beans for a level. Heroes go up to level 60 in Act 1, and higher once the story goes on." },
        };

        public static void ShowCodex() { ShowCodex(null); }

        /// <summary>Opens the Codex: the topics in a list, one page beside it (Kyle, 29 Dec: it was one column of long blocks). With
        /// a topic's title (such as "Teams") it opens on that page.</summary>
        public static void ShowCodex(string first)
        {
            var m = GameRoot.I.Modal(1560);
            GameRoot.ModalTitle(m, "Weaver's Codex");
            var body = UI.Node("Codex", m);
            UI.Size(body, -1, 640);
            var left = UI.Node("Topics", body);
            left.anchorMin = Vector2.zero; left.anchorMax = new Vector2(0, 1); left.pivot = new Vector2(0, 0.5f);
            left.offsetMin = Vector2.zero; left.offsetMax = new Vector2(420, 0);
            var list = UI.Scroll(left, 10, 0);
            var frame = UI.Image(body, new Color(0.055f, 0.04f, 0.03f, 0.97f), UI.RoundedSmall, "Page");
            UI.Fill(frame.rectTransform, 440, 0, 0, 0);
            UI.Trim(frame, UI.SandstoneDark);
            var hold = UI.Node("Hold", frame.transform); UI.Fill(hold, 30, 24, 30, 24);

            var topics = new List<string>(); var pages = new List<Action<RectTransform>>();
            Action<string, Action<RectTransform>> add = (t, p) => { topics.Add(t); pages.Add(p); };
            foreach (var b in Basics)
            {
                var e = b;
                if (e[0] == "Battle") add(e[0], BattlePage);
                else if (e[0] == "Elements") { add(e[0], ElementsPage); add("Teams", p => Lines(p, TeamsText())); }
                else if (e[0] == "Classes") add(e[0], ClassesPage);
                else add(e[0], p => Lines(p, e[1]));
            }
            foreach (var r in Unlocks.Rules)
            {
                if (r.feature == Feature.Summon || r.feature == Feature.Weapons || r.feature == Feature.LevelUp) continue; // covered above
                var rule = r;
                add(r.name, p =>
                {
                    bool open = Unlocks.Has(rule.feature);
                    Lines(p, open ? rule.desc : Unlocks.LockText(rule.feature) + ".");
                    if (!open || rule.scene == null) return;
                    var row = Widgets.Row(p, 104, 10);
                    UI.Size(UI.Button(row, "Replay scene", () =>
                    {
                        var sc = Game.DB.Story(rule.scene);
                        if (sc != null) { GameRoot.I.CloseModal(); GameRoot.I.Story.Play(sc, () => { }, -1, null, sc.title); }
                    }, BtnStyle.Dark, 28), 320, 104);
                });
            }
            var tabs = new List<Button>();
            Action<int> show = i =>
            {
                for (int k = 0; k < tabs.Count; k++) UI.SetStyle(tabs[k], k == i ? BtnStyle.Gold : BtnStyle.Dark);
                UI.Clear(hold);
                var page = UI.Scroll(hold, 12, 6);
                UI.Size(UI.Text(page, topics[i], 40, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold), -1, 56);
                pages[i](page);
            };
            for (int i = 0; i < topics.Count; i++)
            {
                int k = i;
                var b = UI.Button(list, topics[i], () => show(k), BtnStyle.Dark, 28);
                UI.Size(b, -1, 104);
                var t = b.GetComponentInChildren<Text>(true);
                UI.Fill(t.rectTransform, 22, 8, 22, 8);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate;
                tabs.Add(b);
            }
            UI.AddScrollBar(list);
            int at = first != null ? topics.IndexOf(first) : 0;
            show(Mathf.Max(0, at));

            var br = GameRoot.ButtonRow(m);
            if (Tutorial.Active && I != null) UI.Size(UI.Button(br, "Skip tutorial", () => { GameRoot.I.CloseModal(); I.SkipAll(); }, BtnStyle.Dark, 28), 320, 104);
            if (!Tutorial.Active && Game.Save.tutorialVersion >= 1 && Game.Save.tutorialSkipped && !Game.Save.allUnlocked)
                UI.Size(UI.Button(br, "Turn guidance on", () => { Game.Save.tutorialSkipped = false; Game.Commit(); GameRoot.I.CloseModal(); GameRoot.I.Toast("Tezca will guide you again"); }, BtnStyle.Dark, 28), 400, 104);
            // the battle lesson again, as a practice fight without rewards (not while a fight or a lesson is on)
            if (GameRoot.I.CurrentId == ScreenId.Account && (!Tutorial.Active || Tutorial.Done("battle")) && (I == null || I.lesson == null) && Game.DB.Stage("1-1") != null)
                UI.Size(UI.Button(br, "Battle lesson", () => { GameRoot.I.CloseModal(); BattleStageScreen.PracticeNext = true; GameRoot.I.Navigate(ScreenId.BattleStage); }, BtnStyle.Dark, 28), 330, 104);
            UI.Size(UI.Button(br, "Close", GameRoot.I.CloseModal, BtnStyle.Gold, 30), 300, 104);
        }

        /// <summary>A page of plain sentences, each a line of its own.</summary>
        static void Lines(RectTransform page, string words)
        {
            foreach (var raw in words.Split(new[] { ". " }, StringSplitOptions.RemoveEmptyEntries))
            {
                string s = raw.Trim(); if (s.Length == 0) continue;
                if (!s.EndsWith(".")) s += ".";
                Row(page, null, null, s);
            }
        }

        static void BattlePage(RectTransform page)
        {
            var cfg = Game.DB.battle;
            Row(page, null, null, "Heroes act in speed order. Tap an enemy to target it, and hold anything for details.");
            Move(page, "attack", "Attack", "Builds " + Mathf.RoundToInt(cfg.energyOnAttack) + " energy.");
            Move(page, "skill", "Skill", "Hits harder, then waits 3 to 5 turns.");
            Move(page, "ultimate", "Ultimate", "His strongest move. It needs full energy.");
            Move(page, "defend", "Guard", "Takes " + Mathf.RoundToInt(cfg.defendDamageReduction * 100) + "% less damage until his next turn, and builds " + Mathf.RoundToInt(cfg.energyOnDefend) + " energy.");
        }

        static void Move(RectTransform page, string slug, string name, string what)
        {
            var disc = Row(page, Resources.Load<Sprite>("BattleHud/hud_disc_" + slug), name, what);
            if (disc == null) return;
            var mark = UI.Image(disc.transform, Color.white, Resources.Load<Sprite>("BattleHud/hud_icon_" + slug), "Mark"); mark.preserveAspect = true; mark.raycastTarget = false;
            UI.Fill(mark.rectTransform, 9, 9, 9, 9);
        }

        static void ElementsPage(RectTransform page)
        {
            Row(page, Game.DB.ElementIcon(Element.Ember), "Ember", "Beats Verdant.");
            Row(page, Game.DB.ElementIcon(Element.Verdant), "Verdant", "Beats Tide.");
            Row(page, Game.DB.ElementIcon(Element.Tide), "Tide", "Beats Ember.");
            Row(page, Game.DB.ElementIcon(Element.Solar), "Solar and Arcane", "Beat each other.");
            Row(page, null, null, "A weak hit deals 150% damage; a resisted hit deals 75%.");
        }

        static void ClassesPage(RectTransform page)
        {
            foreach (Personality p in Enum.GetValues(typeof(Personality)))
            {
                var icons = Game.DB.personalityIcons; int k = (int)p;
                string name = ClassInfo.Name(ClassInfo.Of(p)), what;
                switch (name)
                {
                    case "Guardian": what = "Protects the team."; break;
                    case "Striker": what = "Hits hard."; break;
                    case "Afflictor": what = "Poisons and paralyzes."; break;
                    case "Controller": what = "Slows enemies."; break;
                    case "Support": what = "Boosts the team."; break;
                    case "Healer": what = "Heals."; break;
                    case "Duelist": what = "Lands critical hits and counters."; break;
                    default: what = "Adapts to the fight."; break;
                }
                Row(page, icons != null && k < icons.Length ? icons[k] : null, name, what);
            }
        }

        /// <summary>One line of a page: a picture with a name and what it does, or a plain sentence with a gold diamond.</summary>
        static Image Row(RectTransform page, Sprite icon, string name, string what)
        {
            var row = UI.Node("Row", page);
            Image ic = null;
            if (name == null)
            {
                UI.Size(row, -1, 16f + Mathf.CeilToInt(what.Length / 52f) * 38f);
                var dot = UI.Image(row, UI.Gold, UI.Diamond, "Dot"); dot.raycastTarget = false;
                UI.Place(dot.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -18), new Vector2(18, 18));
                var t = UI.Text(row, what, 28, UI.Ink, TextAnchor.UpperLeft);
                UI.Fill(t.rectTransform, 38, 6, 6, 0);
                Shrinks(t);
                return null;
            }
            UI.Size(row, -1, 110);
            var rule = UI.Image(row, new Color(UI.Gold.r, UI.Gold.g, UI.Gold.b, 0.28f), UI.White, "Rule"); rule.raycastTarget = false;
            rule.rectTransform.anchorMin = new Vector2(0, 1); rule.rectTransform.anchorMax = Vector2.one; rule.rectTransform.pivot = new Vector2(0.5f, 1);
            rule.rectTransform.anchoredPosition = Vector2.zero; rule.rectTransform.sizeDelta = new Vector2(0, 2);
            if (icon != null)
            {
                ic = UI.Image(row, Color.white, icon, "Icon"); ic.preserveAspect = true; ic.raycastTarget = false;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(88, 88));
            }
            var n = UI.Text(row, name, 31, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Fill(n.rectTransform, 118, 10, 6, 60);
            var w = UI.Text(row, what, 27, UI.Ink, TextAnchor.UpperLeft);
            UI.Fill(w.rectTransform, 118, 52, 6, 4);
            Shrinks(w);
            return ic;
        }

        static void Shrinks(Text t) { t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate; }
    }
}
