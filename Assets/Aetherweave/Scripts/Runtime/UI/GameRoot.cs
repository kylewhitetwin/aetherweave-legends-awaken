using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    public enum ScreenId { Home, Campaign, Summon, Heroes, HeroDetail, Team, Battle, Interact, InteractRoom, Shop, Events, Event, Account, Tower, Dungeon, Title, Battle3D, Armory, Lodge3D, CampaignMap3D, CampaignBoard3D, Tactics, Farm, SpriteTest, BattleStage, Lodge2D, EventGame, HearthMap, CityPlace, BallCourt, YourRoom, Fishing, GameLab, LiarsBeans, TurkeyRoundup, FollowTheBean, DrumCircle, Mural, ThirstyGarden }

    /// <summary>Base for every screen. Screens build their UI from code into <see cref="root"/>.</summary>
    public abstract class GameScreen
    {
        public RectTransform root;
        /// <summary>Whether the side menu and the currencies show on this screen (the name is from the old top bar).</summary>
        public virtual bool ShowTopBar { get { return true; } }
        public virtual MusicTrack Music { get { return MusicTrack.Home; } }
        /// <summary>A screen's own music clip (events, towers). When set it plays in place of Music.</summary>
        public virtual AudioClip MusicClip { get { return null; } }
        /// <summary>A place's own sound, softly under the music (the Hearth's city map), or null.</summary>
        public virtual AudioClip PlaceSound { get { return null; } }
        public abstract void Build();
        public virtual void OnKey(KeyCode k) { }
        /// <summary>True while Escape / Android Back must not close the open modal (battle results).</summary>
        public virtual bool LockModals { get { return false; } }
        public virtual void OnClose() { }
        public virtual void Update() { }
        public virtual void Rebuild() { UI.Clear(root); Build(); }
    }

    /// <summary>
    /// Entry point. Creates the camera, event system, audio and UI canvas, then shows the home screen.
    /// Added automatically when you press Play in any scene.
    /// </summary>
    public partial class GameRoot : MonoBehaviour
    {
        [AutoStaticsCleanup] public static GameRoot I { get; private set; }
        public const string PreviewStoryKey = "aw.preview.story";
        public const string PreviewStageKey = "aw.preview.stage";
        public const string PreviewMissionKey = "aw.preview.mission";
        public const string PreviewTowerKey = "aw.preview.tower";
        /// <summary>Battle Map Lab: "mapId|0" or "mapId|1" (boss) opens the 3D prototype on that map.</summary>
        public const string PreviewMapKey = "aw.preview.map3d";
        /// <summary>Battle Sprite Test lab: the sprite set id under Resources/BattleSprites opens the test screen.</summary>
        public const string PreviewSpriteKey = "aw.preview.sprite";

        RectTransform canvasRoot, screenLayer, sideMenu, overlayLayer, modalLayer, toastLayer, loadLayer;
        GameScreen current;
        public ScreenId CurrentId { get; private set; }
        public StoryPlayer Story { get; private set; }
        readonly Stack<GameObject> modals = new Stack<GameObject>();
        Text gemsText, goldText;
        RectTransform testBadge;   // TEST MODE (remove before release)
        readonly Dictionary<ScreenId, Button> navButtons = new Dictionary<ScreenId, Button>();
        Image heroesDot, farmDot, avatar;   // Daily Missions' red dot is on the home screen's Missions button
        Text staminaText, playerText;
        float staminaTick;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<GameRoot>() != null) return;
            if (FindAnyObjectByType<SpringBonesDemo>() != null) return;   // Aetherweave > 3D > Spring Bones Test: a bare 3D scene, no game UI
            new GameObject("Aetherweave").AddComponent<GameRoot>();
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            Application.targetFrameRate = 60;
            if (Camera.main == null)
            {
                var cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = UI.Bg;
                cam.orthographic = true;
                cam.gameObject.tag = "MainCamera";
                cam.gameObject.AddComponent<AudioListener>();
            }
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            gameObject.AddComponent<AudioManager>();

            bool ok = Game.Load();
            UI.Init();
            BuildCanvas();
            if (!ok)
            {
                var t = UI.Text(screenLayer, "No game content found.\n\nIn the Unity Editor, choose <b>Aetherweave > Setup > Generate Default Content</b>, then press Play again.", 36, UI.Ink, TextAnchor.MiddleCenter);
                UI.Fill(t.rectTransform, 200, 200, 200, 200);
                PlaceScreens(false);
                return;
            }
            Story = new StoryPlayer();
            Settings.Apply();
            MailSys.DeliverPending();
            PhoneNotify.Init();
            Game.Changed += RefreshTopBar;
            bool preview = PlayerPrefs.HasKey(PreviewStoryKey) || PlayerPrefs.HasKey(PreviewStageKey) || PlayerPrefs.HasKey(PreviewMissionKey) || PlayerPrefs.HasKey(PreviewTowerKey) || PlayerPrefs.HasKey(PreviewMapKey) || PlayerPrefs.HasKey(PreviewSpriteKey);
            Navigate(preview ? ScreenId.Home : ScreenId.Title);
            RunEditorPreview();
        }

        void OnDestroy() { Game.Changed -= RefreshTopBar; }

        // phone notifications are scheduled while the game is away and cleared when it comes back
        void OnApplicationPause(bool paused)
        {
            if (Game.Save == null) return;
            if (paused) { Game.Commit(); PhoneNotify.ScheduleAll(); } else PhoneNotify.Clear();
        }

        void OnApplicationQuit() { if (Game.Save != null) PhoneNotify.ScheduleAll(); }

        void RunEditorPreview()
        {
            string story = PlayerPrefs.GetString(PreviewStoryKey, "");
            string stage = PlayerPrefs.GetString(PreviewStageKey, "");
            string mission = PlayerPrefs.GetString(PreviewMissionKey, "");
            PlayerPrefs.DeleteKey(PreviewMissionKey);
            string towerKey = PlayerPrefs.GetString(PreviewTowerKey, "");
            PlayerPrefs.DeleteKey(PreviewTowerKey);
            string mapKey = PlayerPrefs.GetString(PreviewMapKey, "");
            PlayerPrefs.DeleteKey(PreviewMapKey);
            string spriteKey = PlayerPrefs.GetString(PreviewSpriteKey, "");
            PlayerPrefs.DeleteKey(PreviewSpriteKey);
            if (!string.IsNullOrEmpty(spriteKey))
            {
                PlayerPrefs.DeleteKey(PreviewStageKey); PlayerPrefs.DeleteKey(PreviewStoryKey);
                Navigate(ScreenId.SpriteTest, spriteKey);
                return;
            }
            if (!string.IsNullOrEmpty(mapKey))
            {
                var parts = mapKey.Split('|');
                ProtoSettings.MapId = parts[0];
                ProtoSettings.TimeOverride = -1;
                ProtoSettings.Stage = parts.Length > 1 && parts[1] == "1" ? 1 : 0;
                PlayerPrefs.DeleteKey(PreviewStageKey); PlayerPrefs.DeleteKey(PreviewStoryKey);
                Navigate(ScreenId.Battle3D);
                return;
            }
            if (!string.IsNullOrEmpty(towerKey))
            {
                var parts = towerKey.Split('|');
                int fl;
                foreach (var tw in Game.DB.towers)
                    if (tw != null && parts.Length == 2 && tw.id == parts[0] && int.TryParse(parts[1], out fl) && fl >= 0 && fl < tw.floors.Count && tw.floors[fl].stage != null)
                    { Navigate(ScreenId.Battle, new BattleRequest { stage = tw.floors[fl].stage, tower = tw, floor = fl }); return; } // lab test: rules not checked
            }
            if (!string.IsNullOrEmpty(mission))
            {
                var parts = mission.Split('|');
                foreach (var ev in Game.DB.events)
                {
                    if (ev == null || parts.Length < 2 || ev.id != parts[0]) continue;
                    var m = ev.Mission(parts[1]);
                    if (m == null) break;
                    if (m.kind == EventMissionKind.Story) { if (m.scene != null) Story.Play(m.scene, null, -1, null, ev.displayName); }
                    else if (m.stage != null) Navigate(ScreenId.Battle, new BattleRequest { stage = m.stage, ev = ev, mission = m }); // lab test: no stamina spent
                    return;
                }
            }
            PlayerPrefs.DeleteKey(PreviewStoryKey);
            PlayerPrefs.DeleteKey(PreviewStageKey);
            if (!string.IsNullOrEmpty(story))
            {
                foreach (var s in Game.DB.stories)
                    if (s != null && s.id == story) { Story.Play(s, null, -1, null); return; }
            }
            if (!string.IsNullOrEmpty(stage))
            {
                var st = Game.DB.Stage(stage);
                if (st != null) CampaignScreen.StartStage(st, true);
            }
        }

        void BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            var canvasRect = go.GetComponent<RectTransform>();

            // the background fills the whole screen; everything else stays inside the safe area (notches, camera holes)
            // the carved temple wall behind every screen (plain obsidian if the texture is missing)
            var bg = UI.Image(canvasRect, UI.WallTile != null ? new Color(0.85f, 0.85f, 0.85f, 1f) : UI.Bg, UI.WallTile, "Background");
            UI.Fill(bg.rectTransform);
            backdrop = bg;
            canvasRoot = UI.Fill(UI.Node("SafeArea", canvasRect));
            var fit = go.AddComponent<ScreenFit>();
            fit.scaler = scaler;
            fit.content = canvasRoot;
            fit.Apply();

            screenLayer = UI.Fill(UI.Node("Screens", canvasRoot), FrameLeft, 0, 0, 0);
            BuildChrome();   // the side menu and the currencies (GameRootRail)
            overlayLayer = UI.Fill(UI.Node("Overlays", canvasRoot));
            modalLayer = UI.Fill(UI.Node("Modals", canvasRoot));
            toastLayer = UI.Fill(UI.Node("Toasts", canvasRoot));
            loadLayer = UI.Fill(UI.Node("Loading", canvasRoot));   // the loading card covers everything, the side menu too
            // the tutorial's spotlight and guide sit above everything except tap ripples
            go.AddComponent<TutorialCoach>().Build(canvasRoot);

            // tap ripples sit above everything, on the whole screen
            var tapLayer = UI.Fill(UI.Node("TapFX", canvasRect));
            go.AddComponent<TapFX>().layer = tapLayer;
            go.AddComponent<TapAssist>().canvas = go.GetComponent<Canvas>();
        }

        // ---------- the menu frame (the side menu itself is in GameRootRail) ----------

        /// <summary>One currency in the slim strip at the top right: its painted mark and the number, sized to fit.</summary>
        Text Segment(Transform strip, Sprite icon, Color dot, out RectTransform seg)
        {
            bool phone = UI.Phone;
            seg = UI.Node("Segment", strip);
            var hl = seg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = phone ? 6 : 4; hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            var segImg = seg.gameObject.AddComponent<Image>(); segImg.color = Color.clear; // a tap target across the whole segment
            float ds = phone ? 50 : 36;
            var d = UI.Image(seg, icon != null ? Color.white : dot, icon != null ? icon : UI.Diamond, "Icon");
            d.preserveAspect = true; d.raycastTarget = false;
            UI.Size(d, ds, ds);
            var t = UI.Text(seg, "0", phone ? 31 : 23, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.raycastTarget = false;
            t.gameObject.AddComponent<LayoutElement>();
            return t;
        }

        /// <summary>The stamina counter: the number, then a small line: the time to the next point, Full, or the overflow saved, in gold. Kept short: a wider strip covers the map's Events button.</summary>
        static string StaminaLabel()
        {
            int s = Account.SecondsToNext;
            string sub = s <= 0 ? (Account.Stamina > Account.MaxStamina ? "<color=#ffc54a>+" + (Account.Stamina - Account.MaxStamina).ToString("N0") + "</color>" : "<color=#78dc8c>Full</color>") : "<color=#cbb99e>next " + (s / 60) + ":" + (s % 60).ToString("00") + "</color>";
            return Account.Stamina + "/" + Account.MaxStamina + "\n<size=" + (UI.Phone ? 20 : 14) + ">" + sub + "</size>";
        }

        static string Duration(int sec)
        {
            return sec >= 3600 ? (sec / 3600) + "h " + ((sec / 60) % 60) + "m" : (sec / 60) + "m " + (sec % 60).ToString("00") + "s";
        }

        RectTransform currencyTip;
        Coroutine currencyTipFade;

        /// <summary>Holding a currency shows its name and exact amount just under it for a moment.</summary>
        void CurrencyTip(RectTransform seg, string text)
        {
            AudioManager.I.Sfx("click");
            if (currencyTip != null) Destroy(currencyTip.gameObject);
            if (currencyTipFade != null) StopCoroutine(currencyTipFade);
            bool phone = UI.Phone;
            var bg = UI.Image(TipHost, new Color(0.157f, 0.122f, 0.086f, 0.97f), UI.Pill, "CurrencyTip");
            UI.Trim(bg, UI.Gold);
            bg.raycastTarget = false;
            currencyTip = bg.rectTransform;
            var t = UI.Text(currencyTip, text, phone ? 24 : 18, UI.Ink, TextAnchor.MiddleCenter);
            t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.Fill(t.rectTransform, 18, 4, 18, 4);
            currencyTip.anchorMin = currencyTip.anchorMax = new Vector2(0.5f, 0.5f);
            currencyTip.pivot = new Vector2(0.5f, 1f);
            currencyTip.sizeDelta = new Vector2(t.preferredWidth + 40, phone ? 48 : 34);
            var c = new Vector3[4];
            seg.GetWorldCorners(c);
            currencyTip.position = (c[0] + c[3]) * 0.5f;
            currencyTip.anchoredPosition += new Vector2(0, phone ? -14 : -10);
            // keep it on screen at the right edge
            var pc = new Vector3[4]; TipHost.GetWorldCorners(pc);
            var mine = new Vector3[4]; currencyTip.GetWorldCorners(mine);
            if (mine[3].x > pc[3].x) currencyTip.position += new Vector3(pc[3].x - mine[3].x - 8, 0, 0);
            currencyTip.SetAsLastSibling();
            currencyTipFade = StartCoroutine(HideCurrencyTip());
        }

        System.Collections.IEnumerator HideCurrencyTip()
        {
            yield return new WaitForSecondsRealtime(2.2f);
            if (currencyTip != null) Destroy(currencyTip.gameObject);
            currencyTip = null;
        }

        /// <summary>A strip number can't be squeezed narrower than its text (the bar shrinks something else instead).</summary>
        static void Pin(Text t)
        {
            if (t == null) return;
            var le = t.GetComponent<LayoutElement>();
            if (le == null) return;
            float w = (float)System.Math.Ceiling(t.preferredWidth);
            if (Mathf.Abs(le.minWidth - w) > 0.5f) le.minWidth = w;
        }

        static int NavLabelSize { get { return UI.Phone ? 32 : 19; } }

        /// <summary>A side menu tile with its icon on top and its label underneath.</summary>
        static void StackLabel(Button b, Sprite icon, bool phone)
        {
            var t = b.GetComponentInChildren<Text>(true);
            var ic = UI.Image(b.transform, Color.white, icon, "Icon");
            ic.preserveAspect = true; ic.raycastTarget = false;
            if (icon == null) ic.color = Color.clear;
            float isz = phone ? 64 : 32;
            UI.Place(ic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, phone ? -6 : -4), new Vector2(isz, isz));
            if (t == null) return;
            t.alignment = TextAnchor.MiddleCenter;
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(4, phone ? 13 : 3); rt.offsetMax = new Vector2(-4, (phone ? 13 : 3) + (phone ? 38 : 26));   // clear of the picked frame's foot (Kyle, 29 Dec)
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.resizeTextForBestFit = false;
            t.fontSize = NavLabelSize;
            UI.SetFontStyle(t, false, FontStyle.Bold);   // the plain face (Kyle, 28 Dec): the carved one ran edge to edge
            // light lettering with a black outline on every tab, so it reads on red, teal and dark alike (owner, 21 Dec)
            t.color = UI.Parchment;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0, 0, 0, 0.95f);
            o.effectDistance = phone ? new Vector2(2, -2) : new Vector2(1.5f, -1.5f);
        }

        static void Divider(Transform strip)
        {
            var line = UI.Image(strip, new Color(UI.Sandstone.r, UI.Sandstone.g, UI.Sandstone.b, 0.45f), null, "Divider");
            line.raycastTarget = false;
            var art = Resources.Load<Sprite>("Rail/currency_divider");   // Muse's carved divider, when it comes
            if (art != null) { line.sprite = art; line.color = Color.white; line.preserveAspect = true; UI.Size(line, UI.Phone ? 14 : 10, UI.Phone ? 56 : 38); }
            else UI.Size(line, 2, UI.Phone ? 52 : 32);
        }

        /// <summary>Owner screenshot: big amounts ran out of the strip. Up to 99,999 in full; then 123.4K, 1.2M (tap for the full amount).</summary>
        public static string Short(int n)
        {
            if (n <= 99999) return n.ToString("N0");
            if (n < 1000000) return (Mathf.Floor(n / 100f) / 10f).ToString("0.0") + "K";
            return (Mathf.Floor(n / 100000f) / 10f).ToString("0.0") + "M";
        }

        /// <summary>The side menu's names on one line, all at the largest size the longest of them fits (27 Dec: it measured the
        /// tiles before they had their size, so the names came out a third too small).</summary>
        bool navFitted;
        void FitNavLabels()
        {
            int shared = NavLabelSize; float w = RailW - 22f - 26f;   // inside the carved border
            for (int pass = 0; pass < 2; pass++)
                foreach (var kv in navButtons)
                {
                    if (kv.Key == ScreenId.Account || kv.Value == null) continue;
                    var bt = kv.Value.GetComponentInChildren<Text>(true);
                    if (bt == null) continue;
                    if (pass == 1) { bt.fontSize = shared; continue; }
                    bt.fontSize = NavLabelSize;
                    while (bt.fontSize > 12 && bt.preferredWidth > w) bt.fontSize--;
                    shared = Mathf.Min(shared, bt.fontSize);
                }
            navFitted = navButtons.Count > 0;
        }

        public void RefreshTopBar()
        {
            if (Game.Save == null || gemsText == null) return;
            gemsText.text = Short(Game.Save.gems);
            staminaText.text = StaminaLabel();
            Pin(staminaText);
            playerText.text = Game.Save.playerName + "\n<size=" + (UI.Phone ? 21 : 17) + "><color=#e3b341>Lv " + Account.Level + "</color></size>";
            var comp = Account.AvatarHero();
            Widgets.FrameFace(avatar, comp, ((RectTransform)avatar.transform.parent.parent).sizeDelta.x - 6f);
            goldText.text = Short(Game.Save.gold);
            Pin(gemsText); Pin(goldText);
            FitNavLabels();
            // TEST MODE (remove before release): a red tag across the foot of the portrait while it's on
            if (testBadge == null && sideMenu != null)
            {
                var tb = UI.Image(sideMenu, new Color(0.78f, 0.12f, 0.1f, 0.95f), UI.Pill, "TestBadge");
                testBadge = tb.rectTransform;
                UI.Place(testBadge, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -(RailPad + TileH - 4f)), new Vector2(RailW - 16, 26));
                tb.raycastTarget = false;
                var tt = UI.Text(tb.transform, "TEST MODE", 16, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Fill(tt.rectTransform); tt.raycastTarget = false;
            }
            if (testBadge != null) testBadge.gameObject.SetActive(TestMode.On);
            // tabs that open later in the campaign wear a lock
            Button nb;
            if (navButtons.TryGetValue(ScreenId.Summon, out nb)) Unlocks.Badge(nb, Feature.Summon);
            if (navButtons.TryGetValue(ScreenId.Events, out nb)) Unlocks.Badge(nb, Feature.Events);
            if (navButtons.TryGetValue(ScreenId.Shop, out nb)) Unlocks.Badge(nb, Feature.Shop);
            if (navButtons.TryGetValue(ScreenId.Farm, out nb)) Unlocks.Badge(nb, Feature.Farm);
            if (navButtons.TryGetValue(ScreenId.Armory, out nb)) Unlocks.Badge(nb, Feature.Weapons);
            var group = NavGroup(CurrentId);
            if (homeTrip && group == ScreenId.Campaign) group = ScreenId.Home;   // Towers and events opened from Home keep Home lit (Kyle, 29 Dec)
            foreach (var kv in navButtons)
            {
                bool on = kv.Key == group;
                var look = kv.Value.GetComponent<PressedLook>();
                if (look != null && look.On != on) look.Apply(on);
                var railArt = kv.Value.GetComponent<RailTabArt>(); if (railArt != null) railArt.Set(on);   // Muse's picked frame
                if (kv.Key == ScreenId.Account || kv.Key == ScreenId.Home) continue;
                var txt = kv.Value.GetComponentsInChildren<Text>(true);
                if (txt.Length == 0) continue;
                if (kv.Key == ScreenId.Events) txt[0].color = UI.Parchment;   // light on the red banner
                else if (kv.Key == ScreenId.Summon) txt[0].color = Color.white;
                else txt[0].color = on ? UI.Gold : UI.Ink;
            }
            if (heroesDot != null) heroesDot.gameObject.SetActive(Game.AnyNewStory() || HearthDay.Calls());
            if (farmDot != null) farmDot.gameObject.SetActive(Unlocks.Has(Feature.Farm) && Farm.ReadyCount() > 0);
        }

        // ---------- navigation ----------

        /// <summary>The side menu tile a screen belongs to (the hero page, Build Team and Interact live under Heroes).</summary>
        public static ScreenId NavGroup(ScreenId id)
        {
            switch (id)
            {
                case ScreenId.HeroDetail: case ScreenId.Team: case ScreenId.Interact: case ScreenId.InteractRoom: case ScreenId.HearthMap: case ScreenId.CityPlace: case ScreenId.BallCourt: case ScreenId.YourRoom: case ScreenId.Fishing: case ScreenId.LiarsBeans: case ScreenId.TurkeyRoundup: case ScreenId.FollowTheBean: case ScreenId.DrumCircle: case ScreenId.Mural: case ScreenId.ThirstyGarden: return ScreenId.Heroes;
                case ScreenId.Events: case ScreenId.Event: case ScreenId.EventGame: case ScreenId.Tower: case ScreenId.Dungeon: case ScreenId.CampaignBoard3D: case ScreenId.CampaignMap3D: return ScreenId.Campaign;   // Events live under Story now
                default: return id;
            }
        }

        bool homeTrip;   // the towers or an event were opened from Home

        /// <summary>A side menu tile: does nothing while you are already on that screen (no reload), otherwise goes there.</summary>
        void NavTap(ScreenId id)
        {
            if (CurrentId == id || (id == ScreenId.Campaign && CurrentId == ScreenId.CampaignMap3D)) return;   // the map is the Story screen
            Navigate(id);
        }

        bool loadingNow;   // set while the loading card's build runs (that Navigate goes straight through)

        public void Navigate(ScreenId id, object arg = null)
        {
            if (LoadingScreen.BeforeBuild && !loadingNow) return;   // a second tap while the card is up
            if (Game.Save != null && Game.DB != null && Game.DB.battle != null) { DailyMissions.Tick(); WeeklyQuests.Tick(); }   // a new day or week starts before anything counts toward it
            // a battle started from a 3D map comes back to it (CampaignScreen.Return3D, in place of the screen the
            // battle would go back to, Return3DFor: the Campaign, or the event); going anywhere but a battle or that map ends that
            if (CampaignScreen.Return3D != ScreenId.Campaign && id == CampaignScreen.Return3DFor && arg as string != "list") id = CampaignScreen.Return3D;
            else if (id != ScreenId.Battle && id != CampaignScreen.Return3D) CampaignScreen.Return3D = ScreenId.Campaign;
            // the Story screen is the 3D map (owner, 27 Dec); the mission list is a button on it
            if (id == ScreenId.Campaign && CampaignScreen.OpensMap(arg, CurrentId)) id = ScreenId.CampaignMap3D;
            if (id == ScreenId.CampaignMap3D && CurrentId != ScreenId.CampaignMap3D && CurrentId != ScreenId.Battle) CampaignMapScreen.Arrive();
            // the 3D lodge city and the 2D city prototype are switched off (Hearth.Lodge3DEnabled, City2DEnabled, owner 26 Dec): every way into them opens the Hearth instead,
            // the hero's room when a hero is given (the hero page, an invitation), else the hero list
            if ((id == ScreenId.Lodge3D && !Hearth.Lodge3DEnabled) || (id == ScreenId.Lodge2D && !Hearth.City2DEnabled))
            {
                var hc = arg as CharacterData;
                if (hc != null && Game.Save != null && Game.Owned(hc.id) != null) { id = ScreenId.InteractRoom; arg = hc; }
                else { id = ScreenId.Interact; arg = null; }
            }
            GameLab.Route(ref id, ref arg, CurrentId);   // the minigame lab (Test mode)
            HearthCity.Route(ref id, ref arg, CurrentId, current);   // the Hearth on the city map (beta)
            // features open as the campaign goes on: a locked screen says which stage opens it
            var need = Unlocks.ForScreen(id, arg);
            if (need.HasValue && !Unlocks.Has(need.Value)) { Unlocks.Gate(need.Value); return; }
            // the 3D screens build behind a loading card (LoadingScreen), so the old screen doesn't sit frozen
            if (!loadingNow && LoadingScreen.For(id, arg) && !LoadingScreen.BeforeBuild)
            {
                var lid = id; var larg = arg;
                StartCoroutine(LoadingScreen.Run(loadLayer, id, arg, () => { loadingNow = true; try { Navigate(lid, larg); } finally { loadingNow = false; } }));
                return;
            }
            if (current != null) current.OnClose();
            UI.Clear(screenLayer);
            CloseAllModals();
            // a tower or event opened from Home belongs to Home until you go somewhere else; its battles don't end that
            if (NavGroup(id) == ScreenId.Campaign && id != ScreenId.Campaign && id != ScreenId.CampaignMap3D) homeTrip |= CurrentId == ScreenId.Home;
            else if (id != ScreenId.Battle) homeTrip = false;
            CurrentId = id;
            switch (id)
            {
                case ScreenId.Home: current = new HomeScreen(); break;
                case ScreenId.Campaign: current = new CampaignScreen(); break;
                case ScreenId.Summon: current = new SummonScreen(); break;
                case ScreenId.Heroes: current = new HeroesScreen(); break;
                case ScreenId.HeroDetail: current = new HeroDetailScreen((CharacterData)arg); break;
                case ScreenId.Team: current = new TeamScreen(); break;
                case ScreenId.Battle:
                {
                    // owner, 27 Dec: every fight on the HD-2D stage, unless Settings > HD-2D battles is off (BattleRequest from a stage too)
                    var req = arg as BattleRequest ?? new BattleRequest { stage = arg as StageData };
                    current = Settings.StageBattle ? (GameScreen)new BattleStageScreen(req) : new BattleScreen(req);
                    break;
                }
                case ScreenId.Events: current = new EventsScreen(); break;
                case ScreenId.Event: current = new EventScreen((EventData)arg ?? Game.DB.ActiveEvent); break;
                case ScreenId.EventGame: { var gev = (EventData)arg ?? Game.DB.ActiveEvent; current = gev != null && gev.miniGame == MiniGameKind.Scales ? (GameScreen)new ScalesScreen(gev) : gev != null && gev.miniGame == MiniGameKind.FastWater ? (GameScreen)new RapidsScreen(gev) : new FeatherCatchScreen(gev); break; }
                case ScreenId.Account: current = new AccountScreen(); break;
                case ScreenId.Tower: current = new TowerScreen((TowerData)arg); break;
                case ScreenId.Interact: current = new HearthScreen(); break;
                case ScreenId.HearthMap: current = new CampaignMapScreen(true); break;
                case ScreenId.CityPlace: current = new CityPlaceScreen(arg as string); break;
                case ScreenId.YourRoom: current = new YourRoomScreen(); break;
                case ScreenId.GameLab: current = new GameLabScreen(); break;
                case ScreenId.ThirstyGarden: current = new GardenScreen(); break;
                case ScreenId.Mural: current = new MuralScreen(); break;
                case ScreenId.DrumCircle: current = new DrumCircleScreen(); break;
                case ScreenId.FollowTheBean: current = new FollowTheBeanScreen(); break;
                case ScreenId.TurkeyRoundup: current = new TurkeyRoundupScreen(); break;
                case ScreenId.LiarsBeans: current = new LiarsBeansScreen(); break;
                case ScreenId.Fishing: current = new FishingScreen(arg as string); break;
                case ScreenId.BallCourt: current = new BallCourtScreen(arg as CharacterData); break;
                case ScreenId.InteractRoom: current = new InteractRoomScreen((CharacterData)arg); break;
                case ScreenId.Shop: current = new ShopScreen(); break;
                case ScreenId.Dungeon: current = new DungeonScreen(); break;
                case ScreenId.Title: current = new TitleScreen(); break;
                case ScreenId.Battle3D: current = new Battle3DScreen(); break;
                case ScreenId.Armory: current = new ArmoryScreen(); break;
                case ScreenId.Lodge3D: current = new LodgeCityScreen(arg as CharacterData); break;
                case ScreenId.Lodge2D: current = new Lodge2DScreen(arg as Lodge2DScreen.Arrival); break;
                case ScreenId.Farm: current = new FarmScreen(arg as string == "lodge"); break;
                case ScreenId.SpriteTest: current = new SpriteTestScreen(arg as string); break;
                case ScreenId.BattleStage: current = new BattleStageScreen(); break;
                case ScreenId.CampaignMap3D: current = new CampaignMapScreen(); break;
                case ScreenId.Tactics: current = new TacticsScreen(); break;
                case ScreenId.CampaignBoard3D: current = new PatolliScreen((EventData)arg ?? Game.DB.ActiveEvent); break;
            }
            // keep the phone awake through battles (Auto can run a long time without a touch)
            Screen.sleepTimeout = id == ScreenId.Battle || id == ScreenId.Battle3D || id == ScreenId.BattleStage ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
            PlaceScreens(current.ShowTopBar);
            current.root = UI.Fill(UI.Node(id.ToString(), screenLayer));
            current.Build();
            if (current.MusicClip != null) AudioManager.I.PlayMusicClip(current.MusicClip); else AudioManager.I.PlayMusic(current.Music);
            AudioManager.I.PlayPlace(current.PlaceSound);
            RefreshTopBar();
        }

        public void RefreshScreen()
        {
            if (current != null) current.Rebuild();
            RefreshTopBar();
        }

        public GameScreen Current { get { return current; } }

        Image backdrop;
        /// <summary>Hides the stone wall behind every screen, so a 3D scene (the battle prototype) shows through.</summary>
        public void SetBackdrop(bool on) { if (backdrop != null) backdrop.gameObject.SetActive(on); }

        // ---------- overlays, modals, toasts ----------

        public RectTransform Overlay(string name)
        {
            var o = UI.Fill(UI.Node(name, overlayLayer));
            var block = UI.Image(o, new Color(0, 0, 0, 0), null, "Block");
            UI.Fill(block.rectTransform);
            block.raycastTarget = true;
            return o;
        }

        public bool ModalOpen { get { return modals.Count > 0; } }

        /// <summary>The topmost modal's root, or null (a controller's cursor moves over its buttons).</summary>
        public Transform TopModal { get { if (modals.Count == 0) return null; var m = modals.Peek(); return m != null ? m.transform : null; } }

        /// <summary>The Back action, as the Escape key does it: a controller's B on a modal, or its Start button.</summary>
        public void BackAction()
        {
            if (Story != null && Story.IsOpen) { Story.OnKey(KeyCode.Escape); return; }
            if (GachaSequence.Busy && OverlayOpen) { GachaSequence.Back(); return; }
            if (MilestoneReveal.Busy) { MilestoneReveal.Back(); return; }
            if (ModalOpen) { if (current == null || !current.LockModals) CloseModal(); return; }
            if (Back()) return;
            if (current != null) current.OnKey(KeyCode.Escape);
        }

        /// <summary>A full-screen overlay (story scene, summon animation) is showing.</summary>
        public bool OverlayOpen { get { return overlayLayer != null && overlayLayer.childCount > 0; } }

        /// <summary>True when something sits on top of t (a modal or overlay it isn't part of), so a tap can't reach it.</summary>
        public bool Blocked(Transform t)
        {
            if (t == null) return true;
            if (modals.Count > 0) { var top = modals.Peek(); return top == null || !t.IsChildOf(top.transform); }
            if (OverlayOpen && !t.IsChildOf(overlayLayer)) return true;
            return false;
        }

        /// <summary>Opens a centred dialog. Returns its content node (vertical layout).</summary>
        public RectTransform Modal(float width = 900)
        {
            var o = UI.Fill(UI.Node("Modal", modalLayer));
            var dim = UI.Image(o, new Color(0.026f, 0.022f, 0.018f, 0.8f), null, "Dim");
            UI.Fill(dim.rectTransform);
            dim.raycastTarget = true;
            var panel = UI.Panel(o, new Color(UI.Panel1.r, UI.Panel1.g, UI.Panel1.b, 0.98f));
            UI.Trim(panel, UI.Gold);
            var rt = panel.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, 0);
            // the temple tablet: a carved inner band and a sun crest on the top edge
            var band = UI.Image(panel.transform, new Color(UI.SandstoneDark.r, UI.SandstoneDark.g, UI.SandstoneDark.b, 0.75f), UI.TrimRounded, "Band");
            UI.Fill(band.rectTransform, 9, 9, 9, 9);
            band.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var crest = Relic.Sun(panel.transform, 84, 4f);
            crest.anchorMin = crest.anchorMax = new Vector2(0.5f, 1f); crest.anchoredPosition = new Vector2(0, 2);
            crest.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UI.VLayout(panel, 18, 40, TextAnchor.UpperCenter);
            UI.FitHeight(panel);
            panel.gameObject.AddComponent<FitPanel>();
            modals.Push(o.gameObject);
            panel.transform.localScale = Vector3.one * 0.92f;
            UI.Tween(0.18f, t => { if (panel != null) panel.transform.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, UI.EaseOutBack(t)); });
            return rt;
        }

        /// <summary>A full-screen layer (the art viewer). Back closes it like a modal.</summary>
        public RectTransform Sheet(Color bg)
        {
            var o = UI.Fill(UI.Node("Sheet", modalLayer));
            var block = UI.Image(o, bg, UI.White, "Back");
            UI.Fill(block.rectTransform);
            block.raycastTarget = true;
            modals.Push(o.gameObject);
            return o;
        }

        /// <summary>A bare popup layer (dropdown menus): tapping outside or pressing Back closes it.</summary>
        public RectTransform Popup()
        {
            var o = UI.Fill(UI.Node("Popup", modalLayer));
            var block = UI.Image(o, new Color(0.026f, 0.022f, 0.018f, 0.35f), null, "Outside");
            UI.Fill(block.rectTransform);
            UI.Click(block, CloseModal, false);
            modals.Push(o.gameObject);
            return o;
        }

        /// <summary>A dropdown panel hanging under a currency. It grows to fit what you add; tapping outside closes it.</summary>
        public RectTransform Dropdown(RectTransform anchor, float width)
        {
            var root = Popup();
            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners); // 0 bottom-left, 2 top-right
            Vector2 bl, tr;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(null, corners[0]), null, out bl);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(null, corners[2]), null, out tr);
            var half = root.rect.size * 0.5f;
            var panel = UI.Panel(root, new Color32(33, 27, 23, 252));
            UI.Outline(panel, UI.Gold, 2);
            var prt = panel.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0, 1);
            float x = Mathf.Clamp((bl.x + tr.x) * 0.5f - width * 0.5f, -half.x + 12f, half.x - 12f - width);
            prt.anchoredPosition = new Vector2(x, bl.y - 8f);
            prt.sizeDelta = new Vector2(width, 0);
            UI.VLayout(panel, 12, 22, TextAnchor.UpperCenter);
            UI.FitHeight(panel);
            // a small notch pointing at the anchor
            var notch = UI.Image(root, UI.Gold, UI.Diamond, "Notch");
            notch.raycastTarget = false;
            UI.Place(notch.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((bl.x + tr.x) * 0.5f, bl.y - 6f), new Vector2(18, 18));
            panel.transform.localScale = new Vector3(1f, 0.85f, 1f);
            UI.Tween(0.14f, t => { if (panel != null) panel.transform.localScale = new Vector3(1f, Mathf.Lerp(0.85f, 1f, t), 1f); });
            return prt;
        }

        public void CloseModal()
        {
            if (modals.Count == 0) return;
            var m = modals.Pop();
            if (m != null) Destroy(m);
        }

        public void CloseAllModals() { while (modals.Count > 0) CloseModal(); }

        public static Text ModalTitle(RectTransform m, string s)
        {
            var t = UI.Text(m, s, 44, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Size(t, -1, 70);
            // a gold rule with a diamond under every title
            var rule = UI.Image(t.transform, UI.GoldDeep, UI.White, "Rule");
            UI.Place(rule.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(380, 2));
            var gem = UI.Image(t.transform, UI.Gold, UI.Diamond, "RuleGem");
            UI.Place(gem.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(14, 14));
            return t;
        }

        public static Text ModalText(RectTransform m, string s, int size = 26, Color? c = null)
        {
            var t = UI.Text(m, s, size, c ?? UI.Ink, TextAnchor.UpperCenter);
            UI.Size(t, -1, Mathf.Max(36, (s.Length / 60 + 1) * (size + 10)));
            return t;
        }

        public static RectTransform ButtonRow(RectTransform m)
        {
            var row = UI.Node(UI.PopupRow, m);
            UI.HLayout(row, 16, 0, TextAnchor.MiddleCenter);
            UI.Size(row, -1, UI.Phone ? UI.PopupButtonH + 4f : 70);
            return row;
        }

        public void Confirm(string title, string body, string yes, Action onYes, string no = "Cancel")
        {
            var m = Modal(760);
            ModalTitle(m, title);
            ModalText(m, body);
            var row = ButtonRow(m);
            UI.Size(UI.Button(row, yes, () => { CloseModal(); onYes(); }, BtnStyle.Gold, 30, UiSound.Big), 260, 104);
            UI.Size(UI.Button(row, no, CloseModal, BtnStyle.Dark, 30, UiSound.Back), 260, 104);
        }

        public void Toast(string s)
        {
            // tall enough for its carved frame, and the small frame (Kyle's farm, 29 Dec: the words lay on the gold)
            var p = UI.Image(toastLayer, new Color32(23, 19, 16, 245), UI.RoundedSmall, "Toast");
            UI.Trim(p, UI.SandstoneDark);
            UI.Place(p.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -132 - toastLayer.childCount * 96), new Vector2(900, 86));
            p.raycastTarget = false;
            var t = UI.Text(p.transform, s, 26, UI.Ink, TextAnchor.MiddleCenter);
            UI.Fill(t.rectTransform, 30, 14, 30, 14);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate;
            var cg = p.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            StartCoroutine(ToastLife(p.gameObject, cg));
        }

        IEnumerator ToastLife(GameObject go, CanvasGroup cg)
        {
            yield return new WaitForSecondsRealtime(2f);
            float t = 0;
            while (t < 0.3f && go != null) { t += Time.unscaledDeltaTime; cg.alpha = 1 - t / 0.3f; yield return null; }
            if (go != null) Destroy(go);
        }

        /// <summary>One settings page: a scrolling list with the carved scrollbar on the right (drag it, tap the track, or swipe the list).</summary>
        static RectTransform SettingsScrollPage(RectTransform holder)
        {
            var view = holder.gameObject.AddComponent<ScrollRect>();
            var hit = holder.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            var vp = UI.Fill(UI.Node("Viewport", holder));
            vp.gameObject.AddComponent<RectMask2D>();
            var content = UI.Node("Content", vp);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            UI.VLayout(content, 10, 0, TextAnchor.UpperLeft);
            var fit = content.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            view.viewport = vp; view.content = content; view.horizontal = false; view.vertical = true;
            view.movementType = ScrollRect.MovementType.Clamped; view.scrollSensitivity = 40;
            // owner, 23 Dec: the game's own carved scrollbar (gold handle, sun disc), as on the hero lists; rows keep clear of it
            var vl = content.GetComponent<VerticalLayoutGroup>(); if (vl != null) vl.padding.right = UI.Phone ? 46 : 38;
            FastScroll.Add(content, null);
            return content;
        }

        public void ShowSoundSettings() { ShowSettings(); }

        /// <summary>Settings: sound, display, feedback, notifications and save backups. Opened from the account page (tap the portrait), on its Settings tab.</summary>
        public void ShowSettings()
        {
            var a = AudioManager.I;
            bool largeBefore = Settings.LargeText;
            var m = Modal(1640);
            ModalTitle(m, "Settings");
            // owner, 20 Dec: the panel grew taller than the screen and its buttons went out of reach. Now a fixed close X in
            // the title bar, tabs down the left, and one short page at a time, so the panel always fits.
            Action close = () =>
            {
                CloseModal();
                if (Settings.LargeText != largeBefore) RefreshScreen();
            };
            var x = UI.Button(m, "X", () => close(), BtnStyle.Dark, 36);
            x.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UI.Place((RectTransform)x.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(104, 104));

            const float pageH = 760f;
            var body = UI.Node("Body", m);
            UI.HLayout(body, 30, 0, TextAnchor.UpperLeft);
            UI.Size(body, -1, pageH);
            var tabs = UI.Node("Tabs", body); UI.VLayout(tabs, 12); UI.Size(tabs, 330, pageH);
            var pagesNode = UI.Node("Pages", body); UI.Size(pagesNode, 1200, pageH);
            // Kyle, 29 Dec: short pages with big text; Testing has its own, with the unfinished features under the test switches
            var names = new List<string> { "Sound", "Display", "Battle", "Phone", "Save data", "Testing", "Credits" };   // Testing goes before release; Credits stays last
            bool beta = sideMenu != null && sideMenu.gameObject.activeSelf;   // not in a battle: its buttons would leave the fight
            var pages = new RectTransform[names.Count];
            var holders = new RectTransform[names.Count];
            for (int i = 0; i < names.Count; i++)
            {
                // owner, 23 Dec: the Game page grew past the panel and Test mode went out of reach. Each page now scrolls, with a bar.
                holders[i] = UI.Fill(UI.Node(names[i], pagesNode));
                pages[i] = SettingsScrollPage(holders[i]);
            }

            // Sound
            var pg = pages[0];
            ToggleRow(pg, "Sound", "Mutes all music and effects when off.", a.SoundOn, v => a.SoundOn = v);
            SliderRow(pg, "Music", a.MusicVolume, v => a.MusicVolume = v);
            SliderRow(pg, "Effects", a.SfxVolume, v => { a.SfxVolume = v; a.Sfx("click"); });
            ToggleRow(pg, "Hero voices", "Heroes speak their recorded lines. More are coming.", a.VoicesEnabled, v =>
            {
                a.VoicesEnabled = v;
                var who = Account.AvatarHero();
                if (v && who != null) VoiceLines.Play(who, "tap1");
            });
            float lastVoice = 0;
            SliderRow(pg, "Voice volume", a.VoiceVolume, v =>
            {
                a.VoiceVolume = v;
                if (Time.unscaledTime - lastVoice < 0.6f) return; // a sample now and then while dragging
                lastVoice = Time.unscaledTime;
                var who = Account.AvatarHero();
                if (who != null) VoiceLines.Play(who, "tap1");
            });

            // Display
            pg = pages[1];
            if (!Application.isMobilePlatform)
                ToggleRow(pg, "Mobile layout", "Shows the game in a phone-shaped screen on this computer.", Settings.PhoneView, v =>
                {
                    Settings.PhoneView = v;
                    var fit = FindAnyObjectByType<ScreenFit>();
                    if (fit != null) fit.Apply();
                    RefreshScreen();   // the page behind lays itself out for the new width
                });
            ToggleRow(pg, "3D story map", "Off opens the mission list first. Lighter for older phones.", Settings.StoryMap, v => Settings.StoryMap = v);
            ToggleRow(pg, "Large text", "Bigger text on every screen.", Settings.LargeText, v => Settings.LargeText = v);
            ToggleRow(pg, "Battery saver", "Runs at 30 frames a second, not 60.", Settings.BatterySaver, v => Settings.BatterySaver = v);
            ToggleRow(pg, "Tap effect", "A gold ripple wherever you touch.", Settings.TapEffect, v => Settings.TapEffect = v);

            CycleRow(pg, "Graphics quality", Hearth.Lodge3DEnabled ? "Lower it if your phone runs warm or slow."
                : "Lower it if your phone runs warm or slow.", new[] { "Auto", "Low", "Medium", "High" }, Settings.AutoQuality ? 0 : Settings.LodgeQuality + 1,
                v => { if (v == 0) Settings.AutoQuality = true; else Settings.LodgeQuality = v - 1; });
            if (Hearth.Lodge3DEnabled) ToggleRow(pg, "Head bob", "The view bobs gently as you walk in the 3D Lodge.", Settings.HeadBob, v => Settings.HeadBob = v);
            if (Hearth.Lodge3DEnabled) ToggleRow(pg, "Weather effects", "Rain, storms and morning mist on some days. Turn off for a clear sky every day and a smoother phone.", Settings.LodgeWeather, v => Settings.LodgeWeather = v);

            CycleRow(pg, "Summon intros", "Each hero's own film when you summon him.", new[] { "Always", "New heroes only", "Off" }, Settings.SummonIntros, v => Settings.SummonIntros = v);

            // Battle
            pg = pages[2];
            bool android = Application.platform == RuntimePlatform.Android;
            if (Settings.UltimateVideosReady) ToggleRow(pg, "Ultimate videos", "The first time a hero uses his ultimate in a mission.", Settings.UltimateVideos, v => Settings.UltimateVideos = v);
            ToggleRow(pg, "Painted stage", "Heroes leap across the battlefield. Off is lighter for older phones.", Settings.StageBattle, v => Settings.StageBattle = v);
            ToggleRow(pg, "Chibi heroes", "Off shows them as cards.", Settings.ChibiBattle, v => Settings.ChibiBattle = v);
            ToggleRow(pg, "Reduce motion", "No flashes, shaking or hit freezes.", Settings.ReduceMotion, v => Settings.ReduceMotion = v);

            // Phone
            pg = pages[3];
            ToggleRow(pg, "Vibration", android ? "Buzz on hits, ultimates, 5-stars and taps." : "Works on Android phones.", Settings.Vibration, v => { Settings.Vibration = v; if (v) Haptics.Big(); });
            ToggleRow(pg, "Notifications", android ? "Stamina full, new day, event ending." : "Works on Android phones.", Settings.Notifications, v => Settings.Notifications = v);

            // Testing (TEST MODE: remove before release)
            pg = pages[5];
            ToggleRow(pg, "Test mode", "Unlimited everything, every hero, all unlocked. Off puts your real progress back.", TestMode.On, v =>
            {
                TestMode.Set(v);
                // the screen behind the settings shows its locks at once (the 3D screens and battles pick it up when next opened)
                var id = CurrentId;
                if (id != ScreenId.Battle && id != ScreenId.Battle3D && id != ScreenId.BattleStage && id != ScreenId.Lodge3D && id != ScreenId.CampaignMap3D && id != ScreenId.HearthMap && id != ScreenId.CampaignBoard3D && id != ScreenId.Tactics) RefreshScreen(); else RefreshTopBar();
            });
            Action again = () =>
            {
                if (!TestMode.On) Toast("It starts when test mode is on.");
                var id = CurrentId;   // the hero pages behind show it at once; battles and 3D screens when next opened
                if (id != ScreenId.Battle && id != ScreenId.Battle3D && id != ScreenId.BattleStage && id != ScreenId.Lodge3D && id != ScreenId.CampaignMap3D && id != ScreenId.HearthMap && id != ScreenId.CampaignBoard3D && id != ScreenId.Tactics) RefreshScreen(); else RefreshTopBar();
            };
            ToggleRow(pg, "Max level heroes", "Every hero at the top level. Off puts the real ones back.", TestMode.MaxLevels, v => { TestMode.MaxLevels = v; again(); });
            ToggleRow(pg, "Max signature weapons", "Every hero wears his own at +" + WeaponData.MaxAscension + ". Off puts back what he wore.", TestMode.MaxWeapons, v => { TestMode.MaxWeapons = v; again(); });
            CycleRow(pg, "Team build", "", new[] { "Off", "No duplicates", "Half-built", "Maxed" }, TestMode.Build, v => { TestMode.Build = v; again(); });
            ToggleRow(pg, "Match the fight's level", "Heroes fight one level above each stage.", TestMode.MatchLevel, v => { TestMode.MatchLevel = v; again(); });

            // Save data: set apart, a red-trimmed tablet with a warning glyph
            pg = pages[4];
            var save = UI.Panel(pg, new Color(0.13f, 0.06f, 0.05f, 0.96f));
            UI.Trim(save, UI.BannerRed);
            save.raycastTarget = false;
            var sv = UI.VLayout(save, 10, 0); sv.padding = new RectOffset(34, 34, 28, 34);
            var head = UI.Image(save.transform, Color.white, UI.Pill, "Head");
            var hg = head.gameObject.AddComponent<UIGradient>(); hg.top = UI.BannerRed; hg.bottom = UI.BannerRedDeep;
            UI.Size(head, -1, 64);
            var ht = UI.Text(head.transform, "Keep a copy", 32, UI.Parchment, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Fill(ht.rectTransform, 64, 0, 10, 0);
            Medallion(head.transform, 46).anchoredPosition = new Vector2(30, 0);
            var irow = UI.Node("Info", save.transform); UI.HLayout(irow, 14, 0, TextAnchor.MiddleLeft); UI.Size(irow, -1, 210);
            var warn = UI.Image(irow, UI.BannerRed, UI.Diamond, "Warning"); UI.Size(warn, 44, 44);
            var bang = UI.Text(warn.transform, "!", 30, UI.Parchment, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Fill(bang.rectTransform);
            var info = UI.Text(irow, "Your progress is saved on this device only. Removing the game or clearing its data erases it.\n\nMake a backup code and keep it somewhere safe, like a notes app or an email to yourself.", 29, UI.Ink, TextAnchor.MiddleLeft);
            UI.Size(info, 990, 210);
            var brow = UI.Node("Backup", save.transform); UI.HLayout(brow, 14, 0); UI.Size(brow, -1, 120);
            UI.Size(UI.Button(brow, "Back up progress", () => { CloseModal(); MakeBackup(); }, BtnStyle.Gold, 32), 480, 116);
            UI.Size(UI.Button(brow, "Restore from backup", () => { CloseModal(); RestoreBackup(); }, BtnStyle.Dark, 32), 520, 116);

            if (beta && TestMode.On)
            {
                pg = pages[5];
                var see = UI.Button(SettingRow(pg, LoginUI.Title, "See the next hero's greeting. It gives nothing."), "Show", () => { close(); LoginUI.Show(Mathf.Max(1, Game.Save.loginDay), true); }, BtnStyle.Dark, 32);
                UI.Place(see.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(230, 112));
                TestButton(pg, "Minigame lab", "Every minigame, with dials for how it feels. Nothing counts.", () => { close(); GameRoot.I.Navigate(ScreenId.GameLab); });
                TestButton(pg, "Your birthday", "The bundle of letters, as if it were today. Its gift is real.", () => { close(); MailSys.Send(Birthdays.Bundle(Game.OwnedCharacters(), "")); MailUI.Show(); });
                TestButton(pg, "A hero's birthday", "The next hero's letter. Its gift is real.", () => { close(); var who = Game.OwnedCharacters().FindAll(w => BirthdayLetters.Get(w.FormGroup) != null); MailSys.Send(Birthdays.His(who[testBorn++ % who.Count], "")); MailUI.Show(); });
                TestButton(pg, "A letter comes", "Mapach runs in with it at Home. It gives nothing.", () => { close(); MailRunner.Try(); });
            }
            // the unfinished features (Beta; moved here from Home, Kyle, 28 Dec)
            if (beta)
            {
                pg = pages[5];
                // Kyle's experiment (27 Dec): normal fights that are safe at the right level, or risky (TEST MODE, remove before release)
                if (TestMode.On) ToggleRow(pg, "Risky normal fights", "Off: about 99% wins. On: about 90%.", TestMode.Risky, v => TestMode.Risky = v);
                if (TestMode.On) ToggleRow(pg, "City map Hearth", "Off: the Hearth is the painted plaza, as it was.", HearthCity.Switch, v => HearthCity.Switch = v);
                SettingsHeader(pg, "Not finished yet");
                foreach (var e in BetaMenu.Entries())
                {
                    var open = e.open;
                    var row = SettingRow(pg, e.name, e.line);
                    var ob = UI.Button(row, "Open", () => { close(); open(); }, BtnStyle.Dark, 32);
                    UI.Place(ob.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(230, 112));
                }
            }

            // Credits (Kyle, 30 Dec): the names are in Core/Credits.cs
            foreach (var g in Credits.All) { SettingsHeader(pages[6], g.title); foreach (var c in g.entries) CreditRow(pages[6], c.name, c.line); }

            // the tabs: the open one in gold; it opens on Sound every time
            float tabH = names.Count > 6 ? 98 : 114;
            Action<int> show = null;
            show = sel =>
            {
                for (int i = 0; i < holders.Length; i++) holders[i].gameObject.SetActive(i == sel);
                for (int i = tabs.childCount - 1; i >= 0; i--) { var c = tabs.GetChild(i).gameObject; c.SetActive(false); Destroy(c); }
                for (int i = 0; i < names.Count; i++)
                {
                    int k = i;
                    var style = i == sel ? BtnStyle.Gold : BtnStyle.Dark;
                    UI.Size(UI.Button(tabs, names[i], () => { if (k != sel) { AudioManager.I.Sfx("click"); show(k); } }, style, 32), 330, tabH);
                }
            };
            show(0);
        }

        /// <summary>A section heading: a carved glyph medallion, the title and a gold rule beneath.</summary>
        public static void SettingsHeader(Transform parent, string s)
        {
            var t = UI.Text(parent, s, 32, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(t, -1, 60);
            // the text is pushed right by a leading gap so the medallion sits before it
            t.text = "      " + s;
            Medallion(t.transform, 50).anchoredPosition = new Vector2(25, 0);
            var rule = UI.Image(t.transform, UI.GoldDeep, UI.White, "Rule");
            rule.rectTransform.anchorMin = new Vector2(0, 0); rule.rectTransform.anchorMax = new Vector2(1, 0);
            rule.rectTransform.sizeDelta = new Vector2(-60, 2); rule.rectTransform.anchoredPosition = new Vector2(30, 0);
        }

        /// <summary>A small carved glyph medallion: obsidian disc, gold ring, sun at its heart.</summary>
        static RectTransform Medallion(Transform parent, float size)
        {
            var d = UI.Image(parent, UI.Obsidian, UI.Circle, "Medallion");
            d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(0, 0.5f);
            d.rectTransform.sizeDelta = new Vector2(size, size);
            d.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var r = UI.Image(d.transform, UI.Gold, UI.Ring, "Ring"); UI.Fill(r.rectTransform);
            Relic.Sun(d.transform, size * 0.62f);
            return d.rectTransform;
        }

        [AutoStaticsCleanup] static int testBorn;
        static void TestButton(Transform page, string label, string sub, System.Action go)
        {
            var b = UI.Button(SettingRow(page, label, sub), "Show", go, BtnStyle.Dark, 32);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(230, 112));
        }

        /// <summary>One name in the credits: like a setting, but the words have the whole row.</summary>
        static void CreditRow(Transform page, string name, string line)
        {
            var row = SettingRow(page, name, line); UI.Size(row, -1, 128);
            var t = row.GetComponentsInChildren<Text>(true);
            if (t.Length == 1) UI.Fill(t[0].rectTransform, 38, 0, 30, 0);
            else if (t.Length > 1) UI.Fill(t[0].rectTransform, 38, 12, 30, 66);
            if (t.Length > 1) UI.Fill(t[1].rectTransform, 38, 66, 30, 12);
        }

        /// <summary>One setting on its own tablet: its name, a short line under it, and room for its control on the right.</summary>
        static RectTransform SettingRow(Transform parent, string label, string sub)
        {
            var row = UI.Image(parent, new Color(0.055f, 0.04f, 0.028f, 0.9f), UI.RoundedSmall, label); row.raycastTarget = false;
            UI.Size(row, -1, 162);
            UI.Trim(row, UI.SandstoneDark);
            bool one = string.IsNullOrEmpty(sub);
            var t = UI.Text(row.transform, label, 36, UI.Ink, TextAnchor.LowerLeft, false, FontStyle.Bold);
            UI.Fill(t.rectTransform, 38, one ? 0 : 20, 290, one ? 0 : 92);
            if (one) t.alignment = TextAnchor.MiddleLeft;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 24; t.resizeTextMaxSize = 36;
            if (one) return row.rectTransform;
            var s = UI.Text(row.transform, sub, 28, UI.Parchment, TextAnchor.UpperLeft);
            UI.Fill(s.rectTransform, 38, 84, 290, 14);
            s.resizeTextForBestFit = true; s.resizeTextMinSize = 20; s.resizeTextMaxSize = 28; s.verticalOverflow = VerticalWrapMode.Truncate;
            return row.rectTransform;
        }

        /// <summary>A setting with a few named levels: tapping the button steps to the next one.</summary>
        static void CycleRow(Transform parent, string label, string sub, string[] names, int value, Action<int> set)
        {
            var row = SettingRow(parent, label, sub);
            int cur = Mathf.Clamp(value, 0, names.Length - 1);
            Button b = null;
            b = UI.Button(row, names[cur], () =>
            {
                cur = (cur + 1) % names.Length;
                set(cur);
                var lbl = b.GetComponentsInChildren<Text>(true);
                if (lbl.Length > 0) lbl[0].text = names[cur];
            }, BtnStyle.Gold, 32);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(230, 112));
        }

        static void ToggleRow(Transform parent, string label, string sub, bool value, Action<bool> set)
        {
            var row = SettingRow(parent, label, sub);
            bool on = value;
            Button b = null;
            RectTransform glyph = null;
            Image disc = null;
            bool painted = UI.ToggleOn != null && UI.ToggleOff != null;
            b = UI.Button(row, on ? "On" : "Off", () =>
            {
                on = !on;
                set(on);
                UI.SetStyle(b, on ? BtnStyle.Gold : BtnStyle.Dark); // On = lit gold tablet, Off = dark obsidian
                var lbl = b.GetComponentsInChildren<Text>(true);
                if (lbl.Length > 0) lbl[0].text = on ? "On" : "Off";
                if (glyph != null) glyph.gameObject.SetActive(on);
                if (disc != null) disc.sprite = on ? UI.ToggleOn : UI.ToggleOff;
            }, on ? BtnStyle.Gold : BtnStyle.Dark, 34);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(230, 112));
            if (painted)
            {
                // the painted sun disc: lit gold for On, dark bronze for Off
                disc = UI.Image(b.transform, Color.white, on ? UI.ToggleOn : UI.ToggleOff, "Disc"); disc.preserveAspect = true; disc.raycastTarget = false;
                UI.Place(disc.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(46, 0), new Vector2(64, 64));
                var lt = b.GetComponentsInChildren<Text>(true);
                if (lt.Length > 0) lt[0].rectTransform.offsetMin = new Vector2(76, lt[0].rectTransform.offsetMin.y);
            }
            else
            {
                // a sun lights the On tablet; Off is dark, so the state reads from brightness alone
                glyph = Relic.Sun(b.transform, 36, 0f, UI.GoldDeep);
                glyph.anchorMin = glyph.anchorMax = new Vector2(0, 0.5f); glyph.anchoredPosition = new Vector2(28, 0);
                glyph.gameObject.SetActive(on);
            }
        }

        void MakeBackup()
        {
            string code = Backup.Export();
            GUIUtility.systemCopyBuffer = code;
            Backup.WriteFile(code);
            var m = Modal(1000);
            ModalTitle(m, "Backup code copied");
            ModalText(m, "Your backup code is on the clipboard. Paste it into a notes app or an email to yourself now.\n\nTo restore it later, on this phone or a new one, copy the whole code, then open Settings and tap Restore from backup.", 24, UI.Ink);
            ModalText(m, "<size=18>" + code.Length.ToString("N0") + " characters, starting " + code.Substring(0, Mathf.Min(24, code.Length)) + "…</size>", 18, UI.Mute);
            var row = ButtonRow(m);
            UI.Size(UI.Button(row, "Copy again", () => { GUIUtility.systemCopyBuffer = code; Toast("Copied"); }, BtnStyle.Dark), 240, 64);
            UI.Size(UI.Button(row, "Done", CloseModal, BtnStyle.Gold), 240, 64);
        }

        void RestoreBackup()
        {
            string err;
            var s = Backup.Decode(GUIUtility.systemCopyBuffer, out err);
            if (s == null)
            {
                var m = Modal(900);
                ModalTitle(m, "No backup found");
                ModalText(m, err + "\n\nCopy your whole backup code first, then tap Restore from backup again.", 24, UI.Ink);
                var row = ButtonRow(m);
                UI.Size(UI.Button(row, "OK", CloseModal, BtnStyle.Gold), 240, 64);
                return;
            }
            Confirm("Restore this backup?", Backup.Summary(s) + "\n\nThis replaces all progress on this device.", "Restore", () =>
            {
                Game.Replace(s);
                MailSys.DeliverPending();
                Navigate(ScreenId.Home);
                Toast("Backup restored");
            }, "Cancel");
        }

        /// <summary>A details popup: icon, name and description. Used by long-presses.</summary>
        public void Info(string title, Sprite icon, Color iconTint, string body)
        {
            var m = Modal(900);
            if (icon != null)
            {
                var holder = UI.Node("Icon", m);
                UI.Size(holder, -1, 150);
                var ic = UI.Image(holder, iconTint, icon, "Icon");
                ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 150));
            }
            ModalTitle(m, title);
            var t = UI.Text(m, body, 24, UI.Ink, TextAnchor.UpperLeft);
            // the modal's vertical layout sizes the text to its wrapped height
            var row = ButtonRow(m);
            UI.Size(UI.Button(row, "Close", CloseModal, BtnStyle.Gold), 240, 64);
        }

        public static void SliderRow(RectTransform parent, string label, float value, Action<float> onChange)
        {
            var tab = UI.Image(parent, new Color(0.055f, 0.04f, 0.028f, 0.9f), UI.RoundedSmall, label); tab.raycastTarget = false;
            UI.Size(tab, -1, 118);
            UI.Trim(tab, UI.SandstoneDark);
            var row = UI.Node("Row", tab.transform); UI.Fill(row, 38, 12, 30, 12);
            UI.HLayout(row, 24, 0, TextAnchor.MiddleLeft);
            var l = UI.Text(row, label, 34, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Size(l, 230, 56);
            var holder = UI.Node("Slider", row);
            UI.Size(holder, 460, 40, 1).minWidth = 200;   // as long as its row allows
            // carved groove, gold fill, sun-disc thumb
            var track = UI.Image(holder, UI.Obsidian, UI.Pill, "Track");
            UI.Trim(track, UI.SandstoneDark);
            UI.Fill(track.rectTransform, 0, 10, 0, 10);
            var fillArea = UI.Fill(UI.Node("FillArea", holder), 3, 13, 3, 13);
            var fill = UI.Image(fillArea, Color.white, UI.Pill, "Fill");
            var fg = fill.gameObject.AddComponent<UIGradient>(); fg.top = UI.GoldBright; fg.bottom = UI.GoldDeep;
            UI.Fill(fill.rectTransform);
            var handleArea = UI.Fill(UI.Node("HandleArea", holder), 18, 0, 18, 0);
            var handle = UI.Image(handleArea, UI.SliderThumb != null ? Color.white : UI.GoldDeep, UI.SliderThumb != null ? UI.SliderThumb : UI.Circle, "Handle");
            handle.rectTransform.sizeDelta = UI.SliderThumb != null ? new Vector2(92, 92) : new Vector2(80, 80);
            handle.raycastTarget = true;
            handle.preserveAspect = true;
            if (UI.SliderThumb == null)
            {
                var thumb = Relic.Sun(handle.transform, 88);
                thumb.anchoredPosition = Vector2.zero;
            }
            var s = holder.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0; s.maxValue = 1;
            s.SetValueWithoutNotify(value);
            // the value on a stepped obsidian plaque, updated live
            var plaque = UI.Image(row, UI.Obsidian, UI.Pill, "ValuePlaque");
            UI.Trim(plaque, UI.GoldDeep);
            UI.Size(plaque, 96, 60);
            var valText = UI.Text(plaque.transform, Mathf.RoundToInt(value * 100).ToString(), 24, UI.Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(valText.rectTransform);
            s.onValueChanged.AddListener(v => { valText.text = Mathf.RoundToInt(v * 100).ToString(); onChange(v); });
        }

        // ---------- input ----------

        /// <summary>
        /// The Escape key, which is also Android's Back button, with no modal open: step back to the parent screen.
        /// Battle handles it itself (Retreat); on Home and the title screen it asks before closing the game (phones only).
        /// </summary>
        bool Back()
        {
            if (current == null) return false;
            switch (CurrentId)
            {
                case ScreenId.Battle:
                case ScreenId.Lodge3D:   // Esc ends a talk first, then leaves (LodgeCityScreen.OnKey)
                case ScreenId.Farm:      // Esc leaves the farm view (FarmScreen.OnKey)
                    return false;
                case ScreenId.Title:
                case ScreenId.Home:
                    if (!UI.Phone) return false;
                    Confirm("Leave Aetherweave?", "Your progress is saved.", "Quit", Application.Quit, "Stay");
                    return true;
                case ScreenId.HeroDetail: { var hd = current as HeroDetailScreen; Navigate(hd != null ? hd.ReturnTo : ScreenId.Heroes); return true; }
                case ScreenId.InteractRoom: Navigate(ScreenId.Interact); return true;
                case ScreenId.Interact: Navigate(HearthCity.On ? ScreenId.HearthMap : ScreenId.Heroes); return true;
                case ScreenId.HearthMap: Navigate(ScreenId.Heroes); return true;
                case ScreenId.CityPlace: case ScreenId.YourRoom: Navigate(ScreenId.HearthMap); return true;
                case ScreenId.GameLab: Navigate(ScreenId.Home); return true;
                case ScreenId.TurkeyRoundup: case ScreenId.FollowTheBean: case ScreenId.DrumCircle: case ScreenId.Mural: case ScreenId.ThirstyGarden: Navigate(ScreenId.HearthMap); return true;
                case ScreenId.LiarsBeans: { var beans = current as LiarsBeansScreen; if (beans == null || !beans.CloseSheet()) Navigate(ScreenId.HearthMap); return true; }
                case ScreenId.Fishing: { var fishing = current as FishingScreen; if (fishing == null || !fishing.CloseSheet()) Navigate(ScreenId.HearthMap); return true; }
                case ScreenId.BallCourt: { var court = current as BallCourtScreen; if (court == null || !court.StopPlaying()) Navigate(ScreenId.HearthMap); return true; }
                case ScreenId.Team: Navigate(ScreenId.Heroes); return true;
                case ScreenId.EventGame: { var fc = current as FeatherCatchScreen; var sc = current as ScalesScreen; EventScreen.StartTab = 2; Navigate(ScreenId.Event, fc != null ? fc.Event : sc != null ? sc.Event : null); return true; }
                case ScreenId.Event: EventsScreen.OpenEvents(); return true;
                case ScreenId.Tower:
                case ScreenId.Dungeon: EventsScreen.OpenTowers(); return true;
                case ScreenId.CampaignMap3D: CampaignMapScreen.Leave(); return true;
                case ScreenId.Tactics: TacticsScreen.Leave(); return true;
                case ScreenId.CampaignBoard3D: { var pb = current as PatolliScreen; CampaignScreen.Return3D = ScreenId.Campaign; Navigate(ScreenId.Event, pb != null ? pb.Event : null); return true; }
                default: Navigate(ScreenId.Home); return true;
            }
        }

        void Update()
        {
            Pad.Poll();   // game controllers (read once a frame; the city uses them)
            if (Story != null && Story.IsOpen && Pad.Connected)
            {
                if (Pad.A) Story.OnKey(KeyCode.Space);
                else if (Pad.B) Story.OnKey(KeyCode.Escape);
            }
            TestMode.TopUp();   // TEST MODE (remove before release)
            if (!navFitted) FitNavLabels();   // once the side menu has its size
            if (current != null) current.Update();
            staminaTick -= Time.unscaledDeltaTime;
            if (staminaTick <= 0 && staminaText != null && Game.Save != null)
            {
                staminaTick = 1f;
                int before = Game.Save.stamina;
                staminaText.text = StaminaLabel();
                Pin(staminaText);
                if (Game.Save.stamina != before) Game.Commit();
            }
            if (Story != null) Story.Tick();
            KeyCode[] keys = { KeyCode.Space, KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Escape, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4 };
            foreach (var k in keys)
            {
                bool down;
                try { down = Input.GetKeyDown(k); }
                catch (InvalidOperationException) { return; } // project set to the new Input System only
                if (!down) continue;
                if (Story != null && Story.IsOpen) { Story.OnKey(k); continue; }
                if (k == KeyCode.Escape && GachaSequence.Busy && OverlayOpen) { GachaSequence.Back(); continue; }
                if (MilestoneReveal.Busy) { MilestoneReveal.Back(); continue; }
                if (k == KeyCode.Escape && ModalOpen) { if (current == null || !current.LockModals) CloseModal(); continue; }
                if (k == KeyCode.Escape && !ModalOpen && Back()) continue;
                if (!ModalOpen && current != null) current.OnKey(k);
            }
        }
    }
}
