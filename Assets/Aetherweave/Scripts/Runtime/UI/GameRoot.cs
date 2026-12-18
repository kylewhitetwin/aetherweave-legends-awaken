using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    public enum ScreenId { Home, Campaign, Summon, Heroes, HeroDetail, Team, Battle, Interact, InteractRoom, Shop, Events, Event, Account, Tower, Dungeon, Title }

    /// <summary>Base for every screen. Screens build their UI from code into <see cref="root"/>.</summary>
    public abstract class GameScreen
    {
        public RectTransform root;
        public virtual bool ShowTopBar { get { return true; } }
        public virtual MusicTrack Music { get { return MusicTrack.Home; } }
        /// <summary>A screen's own music clip (events, towers). When set it plays in place of Music.</summary>
        public virtual AudioClip MusicClip { get { return null; } }
        public abstract void Build();
        public virtual void OnKey(KeyCode k) { }
        /// <summary>True while Escape / Android Back must not close the open modal (battle results).</summary>
        public virtual bool LockModals { get { return false; } }
        public virtual void OnClose() { }
        public virtual void Update() { }
        public void Rebuild() { UI.Clear(root); Build(); }
    }

    /// <summary>
    /// Entry point. Creates the camera, event system, audio and UI canvas, then shows the home screen.
    /// Added automatically when you press Play in any scene.
    /// </summary>
    public class GameRoot : MonoBehaviour
    {
        public static GameRoot I { get; private set; }
        public const string PreviewStoryKey = "aw.preview.story";
        public const string PreviewStageKey = "aw.preview.stage";
        public const string PreviewMissionKey = "aw.preview.mission";
        public const string PreviewTowerKey = "aw.preview.tower";

        RectTransform canvasRoot, screenLayer, topBar, overlayLayer, modalLayer, toastLayer;
        GameScreen current;
        public ScreenId CurrentId { get; private set; }
        public StoryPlayer Story { get; private set; }
        readonly Stack<GameObject> modals = new Stack<GameObject>();
        Text gemsText, goldText;
        readonly Dictionary<ScreenId, Button> navButtons = new Dictionary<ScreenId, Button>();
        Image heroesDot, interactDot, avatar;
        Text staminaText, playerText;
        float staminaTick;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<GameRoot>() != null) return;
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
                topBar.gameObject.SetActive(false);
                return;
            }
            Story = new StoryPlayer();
            Settings.Apply();
            MailSys.DeliverPending();
            PhoneNotify.Init();
            Game.Changed += RefreshTopBar;
            bool preview = PlayerPrefs.HasKey(PreviewStoryKey) || PlayerPrefs.HasKey(PreviewStageKey) || PlayerPrefs.HasKey(PreviewMissionKey) || PlayerPrefs.HasKey(PreviewTowerKey);
            Navigate(preview ? ScreenId.Home : ScreenId.Title);
            RunEditorPreview();
        }

        void OnDestroy() { Game.Changed -= RefreshTopBar; }

        // phone notifications are scheduled while the game is away and cleared when it comes back
        void OnApplicationPause(bool paused)
        {
            if (Game.Save == null) return;
            if (paused) PhoneNotify.ScheduleAll(); else PhoneNotify.Clear();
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
            var bg = UI.Image(canvasRect, UI.Bg, null, "Background");
            UI.Fill(bg.rectTransform);
            canvasRoot = UI.Fill(UI.Node("SafeArea", canvasRect));
            var fit = go.AddComponent<ScreenFit>();
            fit.scaler = scaler;
            fit.content = canvasRoot;
            fit.Apply();

            screenLayer = UI.Fill(UI.Node("Screens", canvasRoot), 0, 96, 0, 0);
            BuildTopBar();
            overlayLayer = UI.Fill(UI.Node("Overlays", canvasRoot));
            modalLayer = UI.Fill(UI.Node("Modals", canvasRoot));
            toastLayer = UI.Fill(UI.Node("Toasts", canvasRoot));
            // the tutorial's spotlight and guide sit above everything except tap ripples
            go.AddComponent<TutorialCoach>().Build(canvasRoot);

            // tap ripples sit above everything, on the whole screen
            var tapLayer = UI.Fill(UI.Node("TapFX", canvasRect));
            go.AddComponent<TapFX>().layer = tapLayer;
        }

        // ---------- top bar ----------

        void BuildTopBar()
        {
            topBar = UI.Node("TopBar", canvasRoot);
            topBar.anchorMin = new Vector2(0, 1); topBar.anchorMax = new Vector2(1, 1); topBar.pivot = new Vector2(0.5f, 1);
            topBar.sizeDelta = new Vector2(0, 96); topBar.anchoredPosition = Vector2.zero;
            var bg = UI.Image(topBar, Color.white, UI.White, "Bar");
            UI.Fill(bg.rectTransform);
            var gr = bg.gameObject.AddComponent<UIGradient>();
            gr.top = new Color32(30, 17, 52, 255); gr.bottom = new Color32(18, 10, 32, 255);
            var line = UI.Image(topBar, UI.Line, UI.White, "Line");
            UI.Place(line.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(4000, 2));
            line.rectTransform.anchorMin = new Vector2(0, 0); line.rectTransform.anchorMax = new Vector2(1, 0); line.rectTransform.sizeDelta = new Vector2(0, 2);

            var row = UI.Node("Row", topBar);
            UI.Fill(row, 28, 0, 28, 0);
            UI.HLayout(row, 10, 0, TextAnchor.MiddleLeft);
            // account chip: companion avatar, player name and level
            bool phone = UI.Phone;
            var chip = UI.Button(row, null, () => NavTap(ScreenId.Account), BtnStyle.Dark);
            UI.Size(chip, 230, phone ? 80 : 70);
            var ring = UI.Image(chip.transform, UI.Gold, UI.Circle, "Ring");
            UI.Place(ring.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(56, 56));
            var avMask = UI.Image(ring.transform, Color.white, UI.Circle, "Mask");
            UI.Fill(avMask.rectTransform, 3, 3, 3, 3);
            avMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            avatar = UI.Image(avMask.transform, Color.white, null, "Avatar");
            avatar.preserveAspect = true;
            UI.Fill(avatar.rectTransform, -4, -10, -4, 2);
            playerText = UI.Text(chip.transform, "", 21, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Fill(playerText.rectTransform, 74, 6, 8, 6);
            navButtons[ScreenId.Account] = chip;
            chip.gameObject.AddComponent<PressedLook>();
            // Home: a drawn house next to the account chip, styled like the settings gear
            var home = UI.Button(row, null, () => NavTap(ScreenId.Home), BtnStyle.Dark);
            UI.Size(home, phone ? 72 : 58, phone ? 72 : 58);
            var house = UI.Image(home.transform, UI.Gold, Game.DB != null ? Game.DB.MenuIcon("home") : null, "House");
            house.preserveAspect = true; house.raycastTarget = false;
            UI.Place(house.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(phone ? 44 : 36, phone ? 44 : 36));
            if (house.sprite == null) house.sprite = UI.Diamond;
            home.gameObject.AddComponent<PressedLook>();
            navButtons[ScreenId.Home] = home;
            var navs = new[] { ScreenId.Campaign, ScreenId.Events, ScreenId.Summon, ScreenId.Heroes, ScreenId.Shop };
            var icons = new[] { "nav_campaign", "nav_events", "nav_summon", "nav_heroes", "nav_shop" };
            for (int n = 0; n < navs.Length; n++)
            {
                var sid = navs[n];
                // phones get taller, thumb-sized tabs; the bar is 96 tall either way
                // Events is gold so the live event stands out; Summon is teal
                var style = sid == ScreenId.Events ? BtnStyle.Gold : sid == ScreenId.Summon ? BtnStyle.Teal : BtnStyle.Ghost;
                var b = UI.Button(row, sid.ToString(), () => NavTap(sid), style, phone ? 25 : 22);
                UI.Size(b, phone ? 178 : 170, phone ? 76 : 58);
                UI.IconLabel(b, Game.DB != null ? Game.DB.MenuIcon(icons[n]) : null, phone ? 46 : 40);
                b.gameObject.AddComponent<PressedLook>();
                navButtons[sid] = b;
                TutorialCoach.Mark("nav_" + sid, b);
                if (sid == ScreenId.Heroes)
                {
                    // red: unread hero stories; heart: heroes who would like a visit (Interact lives under Heroes)
                    heroesDot = UI.Image(b.transform, UI.Red, UI.Circle, "Dot");
                    UI.Place(heroesDot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -10), new Vector2(16, 16));
                    interactDot = UI.Image(b.transform, UI.Pink, UI.Heart, "Heart");
                    UI.Place(interactDot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-34, -10), new Vector2(18, 18));
                }
            }
            var spacer = UI.Node("Spacer", row); UI.Size(spacer, -1, -1, 1);
            staminaText = Counter(row, new Color32(127, 224, 122, 255));
            var stPill = (RectTransform)staminaText.transform.parent;
            var stBtn = stPill.gameObject.AddComponent<Button>();
            stBtn.transition = Selectable.Transition.None;
            stBtn.onClick.AddListener(() => { AudioManager.I.Sfx("click"); StaminaUI.ShowDropdown(stPill); });
            if (phone) UI.TouchPad(stPill, 6);
            var plus = UI.Text(staminaText.transform.parent, "+", 26, UI.Green, TextAnchor.MiddleRight, false, FontStyle.Bold);
            UI.Fill(plus.rectTransform, 0, 0, 10, 2);
            gemsText = Counter(row, new Color32(122, 216, 255, 255));
            goldText = Counter(row, new Color32(240, 192, 80, 255));
            // settings (sound lives inside): a drawn gear, in the old sound button's spot
            var gear = UI.Button(row, null, ShowSettings, BtnStyle.Dark);
            UI.Size(gear, phone ? 72 : 58, phone ? 72 : 58);
            UI.Gear(gear.transform, phone ? 44 : 36, UI.Gold);
        }

        Text Counter(Transform row, Color dot)
        {
            var p = UI.Image(row, new Color(0, 0, 0, 0.4f), UI.Pill, "Counter");
            UI.Outline(p, UI.Line, 1);
            UI.Size(p, 158, UI.Phone ? 64 : 54);
            var d = UI.Image(p.transform, dot, UI.Diamond, "Icon");
            UI.Place(d.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(30, 30));
            var t = UI.Text(p.transform, "0", 23, UI.Ink, TextAnchor.MiddleRight, false, FontStyle.Bold);
            UI.Fill(t.rectTransform, 46, 0, 26, 0);
            return t;
        }

        public void RefreshTopBar()
        {
            if (Game.Save == null || gemsText == null) return;
            gemsText.text = Game.Save.gems.ToString("N0");
            staminaText.text = Account.Stamina + "/" + Account.MaxStamina;
            playerText.text = Game.Save.playerName + "\n<size=17><color=#e8c46c>Lv " + Account.Level + "</color></size>";
            var comp = Account.AvatarHero();
            avatar.sprite = comp != null ? comp.portrait : null;
            avatar.color = comp != null ? Color.white : Color.clear;
            goldText.text = Game.Save.gold.ToString("N0");
            // tabs that open later in the campaign wear a lock
            Button nb;
            if (navButtons.TryGetValue(ScreenId.Summon, out nb)) Unlocks.Badge(nb, Feature.Summon);
            if (navButtons.TryGetValue(ScreenId.Events, out nb)) Unlocks.Badge(nb, Feature.Events);
            if (navButtons.TryGetValue(ScreenId.Shop, out nb)) Unlocks.Badge(nb, Feature.Shop);
            var group = NavGroup(CurrentId);
            foreach (var kv in navButtons)
            {
                bool on = kv.Key == group;
                var look = kv.Value.GetComponent<PressedLook>();
                if (look != null && look.On != on) look.Apply(on);
                if (kv.Key == ScreenId.Account || kv.Key == ScreenId.Home) continue;
                var txt = kv.Value.GetComponentsInChildren<Text>(true);
                if (txt.Length == 0) continue;
                if (kv.Key == ScreenId.Events) txt[0].color = UI.DarkText;
                else if (kv.Key == ScreenId.Summon) txt[0].color = Color.white;
                else txt[0].color = on ? UI.Gold : UI.Ink;
            }
            if (heroesDot != null) heroesDot.gameObject.SetActive(Game.UnreadAll() > 0);
            if (interactDot != null) interactDot.gameObject.SetActive(Game.PetsLeftAll() > 0);
        }

        // ---------- navigation ----------

        /// <summary>The top bar tab a screen belongs to (the hero page, Build Team and Interact live under Heroes).</summary>
        public static ScreenId NavGroup(ScreenId id)
        {
            switch (id)
            {
                case ScreenId.HeroDetail: case ScreenId.Team: case ScreenId.Interact: case ScreenId.InteractRoom: return ScreenId.Heroes;
                case ScreenId.Event: case ScreenId.Tower: case ScreenId.Dungeon: return ScreenId.Events;
                default: return id;
            }
        }

        /// <summary>A top bar tab: does nothing while you are already on that screen (no reload), otherwise goes there.</summary>
        void NavTap(ScreenId id)
        {
            if (CurrentId == id) return;
            Navigate(id);
        }

        public void Navigate(ScreenId id, object arg = null)
        {
            // features open as the campaign goes on: a locked screen says which stage opens it
            var need = Unlocks.ForScreen(id, arg);
            if (need.HasValue && !Unlocks.Has(need.Value)) { Unlocks.Gate(need.Value); return; }
            if (current != null) current.OnClose();
            UI.Clear(screenLayer);
            CloseAllModals();
            CurrentId = id;
            switch (id)
            {
                case ScreenId.Home: current = new HomeScreen(); break;
                case ScreenId.Campaign: current = new CampaignScreen(); break;
                case ScreenId.Summon: current = new SummonScreen(); break;
                case ScreenId.Heroes: current = new HeroesScreen(); break;
                case ScreenId.HeroDetail: current = new HeroDetailScreen((CharacterData)arg); break;
                case ScreenId.Team: current = new TeamScreen(); break;
                case ScreenId.Battle: current = arg is BattleRequest ? new BattleScreen((BattleRequest)arg) : new BattleScreen((StageData)arg); break;
                case ScreenId.Events: current = new EventsScreen(); break;
                case ScreenId.Event: current = new EventScreen((EventData)arg ?? Game.DB.ActiveEvent); break;
                case ScreenId.Account: current = new AccountScreen(); break;
                case ScreenId.Tower: current = new TowerScreen((TowerData)arg); break;
                case ScreenId.Interact: current = new InteractScreen(); break;
                case ScreenId.InteractRoom: current = new InteractRoomScreen((CharacterData)arg); break;
                case ScreenId.Shop: current = new ShopScreen(); break;
                case ScreenId.Dungeon: current = new DungeonScreen(); break;
                case ScreenId.Title: current = new TitleScreen(); break;
            }
            // keep the phone awake through battles (Auto can run a long time without a touch)
            Screen.sleepTimeout = id == ScreenId.Battle ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
            topBar.gameObject.SetActive(current.ShowTopBar);
            UI.Fill(screenLayer, 0, current.ShowTopBar ? 96 : 0, 0, 0);
            current.root = UI.Fill(UI.Node(id.ToString(), screenLayer));
            current.Build();
            if (current.MusicClip != null) AudioManager.I.PlayMusicClip(current.MusicClip); else AudioManager.I.PlayMusic(current.Music);
            RefreshTopBar();
        }

        public void RefreshScreen()
        {
            if (current != null) current.Rebuild();
            RefreshTopBar();
        }

        public GameScreen Current { get { return current; } }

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
            var dim = UI.Image(o, new Color(0.02f, 0.01f, 0.05f, 0.8f), null, "Dim");
            UI.Fill(dim.rectTransform);
            dim.raycastTarget = true;
            var panel = UI.Panel(o);
            var rt = panel.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, 0);
            UI.VLayout(panel, 18, 40, TextAnchor.UpperCenter);
            UI.FitHeight(panel);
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
            var block = UI.Image(o, new Color(0.02f, 0.01f, 0.05f, 0.35f), null, "Outside");
            UI.Fill(block.rectTransform);
            UI.Click(block, CloseModal, false);
            modals.Push(o.gameObject);
            return o;
        }

        /// <summary>A dropdown panel hanging under a top bar element. It grows to fit what you add; tapping outside closes it.</summary>
        public RectTransform Dropdown(RectTransform anchor, float width)
        {
            var root = Popup();
            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners); // 0 bottom-left, 2 top-right
            Vector2 bl, tr;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(null, corners[0]), null, out bl);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(null, corners[2]), null, out tr);
            var half = root.rect.size * 0.5f;
            var panel = UI.Panel(root, new Color32(26, 16, 40, 252));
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
            UI.Size(t, -1, 60);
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
            var row = UI.Node("Buttons", m);
            UI.HLayout(row, 16, 0, TextAnchor.MiddleCenter);
            UI.Size(row, -1, 70);
            return row;
        }

        public void Confirm(string title, string body, string yes, Action onYes, string no = "Cancel")
        {
            var m = Modal(760);
            ModalTitle(m, title);
            ModalText(m, body);
            var row = ButtonRow(m);
            UI.Size(UI.Button(row, yes, () => { CloseModal(); onYes(); }), 240, 64);
            UI.Size(UI.Button(row, no, CloseModal, BtnStyle.Dark), 240, 64);
        }

        public void Toast(string s)
        {
            var p = UI.Panel(toastLayer, new Color32(20, 10, 30, 245));
            UI.Place(p.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -120 - toastLayer.childCount * 70), new Vector2(900, 60));
            p.raycastTarget = false;
            var t = UI.Text(p.transform, s, 26, UI.Ink, TextAnchor.MiddleCenter);
            UI.Fill(t.rectTransform, 16, 0, 16, 0);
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

        public void ShowSoundSettings() { ShowSettings(); }

        /// <summary>Settings: sound, display, feedback, notifications and save backups. Opened from the gear in the top bar.</summary>
        public void ShowSettings()
        {
            var a = AudioManager.I;
            bool largeBefore = Settings.LargeText;
            var m = Modal(1500);
            ModalTitle(m, "Settings");
            var cols = UI.Node("Columns", m);
            UI.HLayout(cols, 40, 0, TextAnchor.UpperCenter);
            var left = UI.Node("Left", cols); UI.VLayout(left, 10); UI.Size(left, 690, -1); UI.FitHeight(left);
            var right = UI.Node("Right", cols); UI.VLayout(right, 10); UI.Size(right, 690, -1); UI.FitHeight(right);

            SettingsHeader(left, "Sound");
            ToggleRow(left, "Sound", "Mutes all music and effects when off.", a.SoundOn, v => a.SoundOn = v);
            SliderRow(left, "Music", a.MusicVolume, v => a.MusicVolume = v);
            SliderRow(left, "Effects", a.SfxVolume, v => { a.SfxVolume = v; a.Sfx("click"); });
            float lastVoice = 0;
            SliderRow(left, "Voices", a.VoiceVolume, v =>
            {
                a.VoiceVolume = v;
                if (Time.unscaledTime - lastVoice < 0.6f) return; // a sample now and then while dragging
                lastVoice = Time.unscaledTime;
                var who = Account.AvatarHero();
                if (who != null) Voice.Speak(who, "Like this, Weaver?", VoiceMood.Happy);
            });
            SettingsHeader(left, "Display");
            ToggleRow(left, "Large text", "Bigger text on every screen.", Settings.LargeText, v => Settings.LargeText = v);
            ToggleRow(left, "Battery saver", "Runs at 30 frames a second instead of 60.", Settings.BatterySaver, v => Settings.BatterySaver = v);
            ToggleRow(left, "Tap effect", "A gold ripple wherever you touch.", Settings.TapEffect, v => Settings.TapEffect = v);

            bool android = Application.platform == RuntimePlatform.Android;
            SettingsHeader(right, "Phone");
            ToggleRow(right, "Vibration", android ? "Buzz on hits, ultimates, 5-stars and taps." : "Works on Android phones.", Settings.Vibration, v => { Settings.Vibration = v; if (v) Haptics.Big(); });
            ToggleRow(right, "Notifications", android ? "Stamina full, new day, event ending." : "Works on Android phones.", Settings.Notifications, v => Settings.Notifications = v);
            SettingsHeader(right, "Save data");
            var info = UI.Text(right, "Progress is saved on this device only. Uninstalling the game or clearing its data erases it. Make a backup code and keep it somewhere safe, like a notes app or an email to yourself.", 20, UI.Mute, TextAnchor.UpperLeft);
            UI.Size(info, -1, 92);
            var brow = UI.Node("Backup", right); UI.HLayout(brow, 14, 0); UI.Size(brow, -1, 70);
            UI.Size(UI.Button(brow, "Back up progress", () => { CloseModal(); MakeBackup(); }, BtnStyle.Gold, 24), 330, 66);
            UI.Size(UI.Button(brow, "Restore from backup", () => { CloseModal(); RestoreBackup(); }, BtnStyle.Dark, 24), 330, 66);

            var row = ButtonRow(m);
            UI.Size(UI.Button(row, "Done", () =>
            {
                CloseModal();
                if (Settings.LargeText != largeBefore) RefreshScreen();
            }, BtnStyle.Gold), 240, 64);
        }

        static void SettingsHeader(Transform parent, string s)
        {
            var t = UI.Text(parent, s, 30, UI.Gold, TextAnchor.LowerLeft, true, FontStyle.Bold);
            UI.Size(t, -1, 48);
        }

        static void ToggleRow(Transform parent, string label, string sub, bool value, Action<bool> set)
        {
            var row = UI.Node(label, parent);
            UI.Size(row, -1, 72);
            var t = UI.Text(row, label + "\n<size=18><color=#bdb0c9>" + sub + "</color></size>", 26, UI.Ink, TextAnchor.MiddleLeft);
            UI.Fill(t.rectTransform, 0, 0, 170, 0);
            bool on = value;
            Button b = null;
            b = UI.Button(row, on ? "On" : "Off", () =>
            {
                on = !on;
                set(on);
                var img = b.GetComponent<Image>().GetComponent<UIGradient>();
                if (img != null) { img.top = on ? UI.GoldLight : (Color)new Color32(69, 48, 95, 255); img.bottom = on ? new Color32(185, 138, 53, 255) : new Color32(29, 18, 49, 255); b.GetComponent<Image>().SetVerticesDirty(); }
                var lbl = b.GetComponentsInChildren<Text>(true);
                if (lbl.Length > 0) { lbl[0].text = on ? "On" : "Off"; lbl[0].color = on ? UI.DarkText : UI.Gold; }
            }, on ? BtnStyle.Gold : BtnStyle.Dark, 24);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(150, 58));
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

        static void SliderRow(RectTransform parent, string label, float value, Action<float> onChange)
        {
            var row = UI.Node(label, parent);
            UI.HLayout(row, 20, 0);
            UI.Size(row, -1, 56);
            var l = UI.Text(row, label, 28, UI.Ink);
            UI.Size(l, 160, 56);
            var holder = UI.Node("Slider", row);
            UI.Size(holder, 460, 40);
            var track = UI.Image(holder, new Color(1, 1, 1, 0.12f), UI.Pill, "Track");
            UI.Fill(track.rectTransform, 0, 12, 0, 12);
            var fillArea = UI.Fill(UI.Node("FillArea", holder), 0, 12, 0, 12);
            var fill = UI.Image(fillArea, UI.Gold, UI.Pill, "Fill");
            UI.Fill(fill.rectTransform);
            var handleArea = UI.Fill(UI.Node("HandleArea", holder), 14, 0, 14, 0);
            var handle = UI.Image(handleArea, UI.GoldLight, UI.Circle, "Handle");
            handle.rectTransform.sizeDelta = new Vector2(34, 34);
            handle.raycastTarget = true;
            var s = holder.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0; s.maxValue = 1;
            s.SetValueWithoutNotify(value);
            var valText = UI.Text(row, Mathf.RoundToInt(value * 100).ToString(), 26, UI.Mute, TextAnchor.MiddleRight);
            UI.Size(valText, 60, 56);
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
                    return false;
                case ScreenId.Title:
                case ScreenId.Home:
                    if (!UI.Phone) return false;
                    Confirm("Leave Aetherweave?", "Your progress is saved.", "Quit", Application.Quit, "Stay");
                    return true;
                case ScreenId.HeroDetail: { var hd = current as HeroDetailScreen; Navigate(hd != null ? hd.ReturnTo : ScreenId.Heroes); return true; }
                case ScreenId.InteractRoom: Navigate(ScreenId.Interact); return true;
                case ScreenId.Interact: Navigate(ScreenId.Heroes); return true;
                case ScreenId.Team: Navigate(ScreenId.Heroes); return true;
                case ScreenId.Event:
                case ScreenId.Tower:
                case ScreenId.Dungeon: Navigate(ScreenId.Events); return true;
                default: Navigate(ScreenId.Home); return true;
            }
        }

        void Update()
        {
            if (current != null) current.Update();
            staminaTick -= Time.unscaledDeltaTime;
            if (staminaTick <= 0 && staminaText != null && Game.Save != null)
            {
                staminaTick = 1f;
                int before = Game.Save.stamina;
                staminaText.text = Account.Stamina + "/" + Account.MaxStamina;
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
                if (k == KeyCode.Escape && ModalOpen) { if (current == null || !current.LockModals) CloseModal(); continue; }
                if (k == KeyCode.Escape && !ModalOpen && Back()) continue;
                if (!ModalOpen && current != null) current.OnKey(k);
            }
        }
    }
}
