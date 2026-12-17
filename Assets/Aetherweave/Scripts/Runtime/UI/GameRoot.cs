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
            Game.Changed += RefreshTopBar;
            bool preview = PlayerPrefs.HasKey(PreviewStoryKey) || PlayerPrefs.HasKey(PreviewStageKey) || PlayerPrefs.HasKey(PreviewMissionKey) || PlayerPrefs.HasKey(PreviewTowerKey);
            Navigate(preview ? ScreenId.Home : ScreenId.Title);
            RunEditorPreview();
        }

        void OnDestroy() { Game.Changed -= RefreshTopBar; }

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
            canvasRoot = go.GetComponent<RectTransform>();

            var bg = UI.Image(canvasRoot, UI.Bg, null, "Background");
            UI.Fill(bg.rectTransform);
            screenLayer = UI.Fill(UI.Node("Screens", canvasRoot), 0, 96, 0, 0);
            BuildTopBar();
            overlayLayer = UI.Fill(UI.Node("Overlays", canvasRoot));
            modalLayer = UI.Fill(UI.Node("Modals", canvasRoot));
            toastLayer = UI.Fill(UI.Node("Toasts", canvasRoot));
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
            var chip = UI.Button(row, null, () => Navigate(ScreenId.Account), BtnStyle.Dark);
            UI.Size(chip, 230, 70);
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
            var navs = new[] { ScreenId.Home, ScreenId.Campaign, ScreenId.Events, ScreenId.Summon, ScreenId.Heroes, ScreenId.Team, ScreenId.Shop };
            foreach (var id in navs)
            {
                var sid = id;
                var b = UI.Button(row, id.ToString(), () => Navigate(sid), BtnStyle.Ghost, 22);
                UI.Size(b, 134, 58);
                navButtons[id] = b;
                if (id == ScreenId.Heroes)
                {
                    heroesDot = UI.Image(b.transform, UI.Red, UI.Circle, "Dot");
                    UI.Place(heroesDot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -10), new Vector2(16, 16));
                }
                if (id == ScreenId.Team)
                {
                    interactDot = UI.Image(b.transform, UI.Pink, UI.Heart, "Dot");
                    UI.Place(interactDot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -10), new Vector2(18, 18));
                }
            }
            var spacer = UI.Node("Spacer", row); UI.Size(spacer, -1, -1, 1);
            staminaText = Counter(row, new Color32(127, 224, 122, 255));
            var stBtn = staminaText.transform.parent.gameObject.AddComponent<Button>();
            stBtn.onClick.AddListener(() => StaminaUI.ShowRefill());
            var plus = UI.Text(staminaText.transform.parent, "+", 26, UI.Green, TextAnchor.MiddleRight, false, FontStyle.Bold);
            UI.Fill(plus.rectTransform, 0, 0, 10, 2);
            gemsText = Counter(row, new Color32(122, 216, 255, 255));
            goldText = Counter(row, new Color32(240, 192, 80, 255));
            var snd = UI.Button(row, "♪", ShowSoundSettings, BtnStyle.Dark, 32);
            UI.Size(snd, 58, 58);
        }

        Text Counter(Transform row, Color dot)
        {
            var p = UI.Image(row, new Color(0, 0, 0, 0.4f), UI.Pill, "Counter");
            UI.Outline(p, UI.Line, 1);
            UI.Size(p, 158, 54);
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
            foreach (var kv in navButtons)
            {
                if (kv.Key == ScreenId.Account) continue;
                bool on = kv.Key == CurrentId || (CurrentId == ScreenId.HeroDetail && kv.Key == ScreenId.Heroes) || ((CurrentId == ScreenId.InteractRoom || CurrentId == ScreenId.Interact) && kv.Key == ScreenId.Team) || ((CurrentId == ScreenId.Event || CurrentId == ScreenId.Tower || CurrentId == ScreenId.Dungeon) && kv.Key == ScreenId.Events);
                var txt = kv.Value.GetComponentsInChildren<Text>(true);
                if (txt.Length > 0) txt[0].color = on ? UI.Gold : UI.Mute;
            }
            if (heroesDot != null) heroesDot.gameObject.SetActive(Game.UnreadAll() > 0);
            if (interactDot != null) interactDot.gameObject.SetActive(Game.PetsLeftAll() > 0);
        }

        // ---------- navigation ----------

        public void Navigate(ScreenId id, object arg = null)
        {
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
        public bool OverlayOpen { get { return overlayLayer.childCount > 0; } }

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

        public void ShowSoundSettings()
        {
            var a = AudioManager.I;
            var m = Modal(760);
            ModalTitle(m, "Sound");
            var on = UI.Button(m, a.SoundOn ? "Sound: On" : "Sound: Off", null, BtnStyle.Dark);
            UI.Size(on, -1, 64);
            on.onClick.AddListener(() =>
            {
                a.SoundOn = !a.SoundOn;
                on.GetComponentsInChildren<Text>(true)[0].text = a.SoundOn ? "Sound: On" : "Sound: Off";
            });
            SliderRow(m, "Music", a.MusicVolume, v => a.MusicVolume = v);
            SliderRow(m, "Effects", a.SfxVolume, v => { a.SfxVolume = v; a.Sfx("click"); });
            var row = ButtonRow(m);
            UI.Size(UI.Button(row, "Done", CloseModal, BtnStyle.Gold), 240, 64);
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
                if (k == KeyCode.Escape && ModalOpen) { CloseModal(); continue; }
                if (!ModalOpen && current != null) current.OnKey(k);
            }
        }
    }
}
