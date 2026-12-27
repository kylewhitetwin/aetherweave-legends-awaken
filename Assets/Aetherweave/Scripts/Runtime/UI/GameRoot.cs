using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    public enum ScreenId { Home, Campaign, Summon, Heroes, HeroDetail, Team, Battle, Interact, InteractRoom, Shop, Events, Event, Account, Tower, Dungeon, Title, Battle3D, Armory, Lodge3D, CampaignMap3D, CampaignBoard3D, Tactics, Farm, SpriteTest, BattleStage, Lodge2D, EventGame }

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

        RectTransform canvasRoot, screenLayer, topBar, overlayLayer, modalLayer, toastLayer, loadLayer;
        GameScreen current;
        public ScreenId CurrentId { get; private set; }
        public StoryPlayer Story { get; private set; }
        readonly Stack<GameObject> modals = new Stack<GameObject>();
        Text gemsText, goldText;
        RectTransform testBadge;   // TEST MODE (remove before release)
        readonly Dictionary<ScreenId, Button> navButtons = new Dictionary<ScreenId, Button>();
        Image heroesDot, interactDot, avatar;   // Daily Missions' red dot is on the home screen's Missions button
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
                topBar.gameObject.SetActive(false);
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

            screenLayer = UI.Fill(UI.Node("Screens", canvasRoot), FrameLeft, FrameTop, 0, 0);
            BuildChrome();   // the top bar, or the side rail with Layout Beta on (GameRootRail)
            overlayLayer = UI.Fill(UI.Node("Overlays", canvasRoot));
            modalLayer = UI.Fill(UI.Node("Modals", canvasRoot));
            toastLayer = UI.Fill(UI.Node("Toasts", canvasRoot));
            loadLayer = UI.Fill(UI.Node("Loading", canvasRoot));   // the loading card covers everything, top bar too
            // the tutorial's spotlight and guide sit above everything except tap ripples
            go.AddComponent<TutorialCoach>().Build(canvasRoot);

            // tap ripples sit above everything, on the whole screen
            var tapLayer = UI.Fill(UI.Node("TapFX", canvasRect));
            go.AddComponent<TapFX>().layer = tapLayer;
            go.AddComponent<TapAssist>().canvas = go.GetComponent<Canvas>();
        }

        // ---------- top bar ----------

        /// <summary>The top bar's height: taller on phones, for thumb-sized tabs.</summary>
        public static float BarH { get { return UI.Phone ? 148 : 112; } }

        void BuildTopBar()
        {
            topBar = UI.Node("TopBar", canvasRoot);
            topBar.anchorMin = new Vector2(0, 1); topBar.anchorMax = new Vector2(1, 1); topBar.pivot = new Vector2(0.5f, 1);
            topBar.sizeDelta = new Vector2(0, BarH); topBar.anchoredPosition = Vector2.zero;
            // the temple frieze: carved stone across the top, a gold meander running along its foot
            var bg = UI.Image(topBar, Color.white, UI.TopBar != null ? UI.TopBar : UI.StoneTile != null ? UI.StoneTile : UI.White, "Bar");
            UI.Fill(bg.rectTransform);
            var gr = bg.gameObject.AddComponent<UIGradient>();
            if (UI.TopBar != null) { gr.top = Color.white; gr.bottom = new Color(0.78f, 0.78f, 0.78f, 1f); } // the painted frieze, darkening toward its foot
            else { gr.top = new Color(UI.Panel2.r, UI.Panel2.g, UI.Panel2.b, 0.98f); gr.bottom = new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.94f); }
            var line = UI.Image(topBar, UI.Meander != null ? Color.white : UI.SandstoneDark, UI.Meander != null ? UI.Meander : UI.White, "Line");
            float lh = UI.Meander != null ? 16 : 2;
            line.rectTransform.anchorMin = new Vector2(0, 0); line.rectTransform.anchorMax = new Vector2(1, 0);
            line.rectTransform.pivot = new Vector2(0.5f, 1f); line.rectTransform.sizeDelta = new Vector2(0, lh); line.rectTransform.anchoredPosition = new Vector2(0, lh * 0.5f);

            var row = UI.Node("Row", topBar);
            bool phone = UI.Phone;
            UI.Fill(row, phone ? 20 : 28, phone ? 10 : 0, phone ? 20 : 28, 0);   // phones: clear of the meander at the foot
            UI.HLayout(row, 10, 0, TextAnchor.MiddleLeft);
            // account chip: companion avatar, player name and level
            var chip = UI.Button(row, null, () => NavTap(ScreenId.Account), BtnStyle.Dark);
            UI.Size(chip, phone ? 300 : 250, phone ? 122 : 80).minWidth = phone ? 230 : 250;
            float rs = phone ? 96 : 64;
            var ring = UI.Image(chip.transform, UI.Gold, UI.Circle, "Ring");
            UI.Place(ring.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(rs, rs));
            var avMask = UI.Image(ring.transform, Color.white, UI.Circle, "Mask");
            UI.Fill(avMask.rectTransform, 3, 3, 3, 3);
            avMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            avatar = UI.Image(avMask.transform, Color.white, null, "Avatar");
            avatar.preserveAspect = true;
            UI.Fill(avatar.rectTransform, -4, -10, -4, 2);
            playerText = UI.Text(chip.transform, "", phone ? 29 : 23, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Fill(playerText.rectTransform, rs + 18, 6, 8, 6);
            playerText.resizeTextForBestFit = true; playerText.resizeTextMinSize = 14; playerText.resizeTextMaxSize = playerText.fontSize;
            navButtons[ScreenId.Account] = chip;
            chip.gameObject.AddComponent<PressedLook>();
            // Home: a drawn house next to the account chip, styled like the settings gear
            var home = UI.Button(row, null, () => NavTap(ScreenId.Home), BtnStyle.Dark);
            UI.Size(home, phone ? 122 : 70, phone ? 122 : 70);
            var house = UI.Image(home.transform, UI.Gold, Game.DB != null ? Game.DB.MenuIcon("home") : null, "House");
            house.preserveAspect = true; house.raycastTarget = false;
            UI.Place(house.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(phone ? 82 : 44, phone ? 82 : 44));
            if (house.sprite == null) house.sprite = UI.Diamond;
            home.gameObject.AddComponent<PressedLook>();
            navButtons[ScreenId.Home] = home;
            // the Armory joined the tabs once the currencies became one slim strip (owner, 18 Dec)
            // Events moved into the Story screen, a button at its top (owner, 23 Dec)
            var navs = new[] { ScreenId.Campaign, ScreenId.Heroes, ScreenId.Armory, ScreenId.Summon, ScreenId.Shop };   // owner, 23 Dec: play, your team, then spending
            var icons = new[] { "nav_campaign", "nav_heroes", "shop_armory", "nav_summon", "nav_shop" };
            for (int n = 0; n < navs.Length; n++)
            {
                var sid = navs[n];
                // phones get taller, thumb-sized tabs; the bar is 96 tall either way
                // Events hangs as a red woven banner; Summon is the only aether (turquoise) tablet in the bar
                var style = sid == ScreenId.Events ? BtnStyle.Banner : sid == ScreenId.Summon ? BtnStyle.Teal : BtnStyle.Ghost;
                var b = UI.Button(row, sid == ScreenId.Shop ? "Market" : sid == ScreenId.Campaign ? "Story" : sid.ToString(), () => NavTap(sid), style, NavLabelSize);   // the Shop tab reads Market, the Campaign tab Story (owner, 22 Dec)
                // the label sits under the icon (owner, 21 Dec): narrower tabs, one label size for all six
                UI.Size(b, phone ? 156 : 116, phone ? 122 : 70).minWidth = phone ? 130 : 104;
                StackLabel(b, Game.DB != null ? Game.DB.MenuIcon(icons[n]) : null, phone);
                b.gameObject.AddComponent<PressedLook>();
                navButtons[sid] = b;
                TutorialCoach.Mark("nav_" + sid, b);
                if (sid == ScreenId.Heroes)
                {
                    // red: unread hero stories; heart: heroes who would like a visit (Interact lives under Heroes)
                    heroesDot = UI.Image(b.transform, UI.Red, UI.Circle, "Dot");
                    UI.Place(heroesDot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -10), new Vector2(16, 16));
                    UI.Badge(heroesDot, false);
                    interactDot = UI.Image(b.transform, UI.Pink, UI.Heart, "Heart");
                    UI.Place(interactDot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-34, -10), new Vector2(18, 18));
                    UI.Badge(interactDot, true);
                }
            }
            var spacer = UI.Node("Spacer", row); UI.Size(spacer, -1, -1, 1);
            // currencies: one slim strip (stamina | gems | gold) instead of three wide counters (owner, 18 Dec)
            var strip = UI.Image(row, UI.Panel1, UI.Pill, "Currencies");
            UI.Trim(strip, UI.Sandstone);
            UI.Size(strip, -1, phone ? 90 : 54);
            bool carved = UI.SkinFrame(strip, "currency_bar", phone ? 90 : 54, 0.5f);   // Muse's carved bar, when it comes
            var shl = strip.gameObject.AddComponent<HorizontalLayoutGroup>();
            shl.padding = carved ? new RectOffset(phone ? 52 : 34, phone ? 54 : 36, 0, 0) : new RectOffset(phone ? 12 : 10, phone ? 16 : 12, 0, 0);   // clear of the carved ends
            shl.spacing = phone ? 10 : 8;
            shl.childAlignment = TextAnchor.MiddleCenter;
            shl.childControlWidth = true; shl.childControlHeight = true;
            shl.childForceExpandWidth = false; shl.childForceExpandHeight = false;
            RectTransform stSeg;
            staminaText = Segment(strip.transform, UI.StaminaIcon, UI.JadeBright, out stSeg);
            var stBtn = stSeg.gameObject.AddComponent<Button>();
            stBtn.transition = Selectable.Transition.None;
            stBtn.onClick.AddListener(() => { AudioManager.I.Sfx("click"); StaminaUI.ShowDropdown(stSeg); });
            if (phone) UI.TouchPad(stSeg, 6);
            LongPress.Add(stSeg, () => ItemInfo.ShowCurrency("Stamina", UI.StaminaIcon, Account.Stamina + " / " + Account.MaxStamina)); // hold: the inventory's details card (owner, 22 Dec)
            // the stamina number carries a small second line (Full, or the time to the next point)
            staminaText.verticalOverflow = VerticalWrapMode.Overflow;
            staminaText.lineSpacing = 0.8f;
            staminaText.fontSize = phone ? 29 : 21;
            Divider(strip.transform);
            RectTransform gemSeg;
            gemsText = Segment(strip.transform, UI.GemIcon, UI.Aether, out gemSeg);
            var gBtn = gemSeg.gameObject.AddComponent<Button>();
            gBtn.transition = Selectable.Transition.None;
            gBtn.onClick.AddListener(() => { AudioManager.I.Sfx("click"); if (Game.Save.gems > 99999) Toast("Aether Gems  " + Game.Save.gems.ToString("N0")); if (CurrentId != ScreenId.Shop) Navigate(ScreenId.Shop); });
            LongPress.Add(gemSeg, () => ItemInfo.ShowCurrency("Aether Gems", UI.GemIcon, Game.Save.gems.ToString("N0")));
            Divider(strip.transform);
            RectTransform goldSeg;
            goldText = Segment(strip.transform, UI.GoldIcon, UI.Gold, out goldSeg);
            var gdBtn = goldSeg.gameObject.AddComponent<Button>();
            gdBtn.transition = Selectable.Transition.None;
            gdBtn.onClick.AddListener(() => { AudioManager.I.Sfx("click"); if (Game.Save.gold > 99999) Toast("Cacao Beans  " + Game.Save.gold.ToString("N0")); if (CurrentId != ScreenId.Shop) Navigate(ScreenId.Shop); });
            LongPress.Add(goldSeg, () => ItemInfo.ShowCurrency("Cacao Beans", UI.GoldIcon, Game.Save.gold.ToString("N0")));
            // settings (sound lives inside): a drawn gear, in the old sound button's spot
            var gear = UI.Button(row, null, ShowSettings, BtnStyle.Dark);
            UI.Size(gear, phone ? 122 : 70, phone ? 122 : 70);
            if (UI.SettingsIcon != null)
            {
                var gi = UI.Image(gear.transform, Color.white, UI.SettingsIcon, "Gear"); gi.preserveAspect = true;
                UI.Place(gi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(phone ? 90 : 52, phone ? 90 : 52));
            }
            else UI.Gear(gear.transform, phone ? 74 : 44, UI.Gold);
        }

        /// <summary>One currency in the top bar's slim strip: its painted mark and the number, sized to fit.</summary>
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

        /// <summary>The stamina counter: the number, then a small line with Full or the time to the next point.</summary>
        static string StaminaLabel()
        {
            int s = Account.SecondsToNext;
            string sub = s <= 0 ? "<color=#78dc8c>Full</color>" : "<color=#cbb99e>next " + (s / 60) + ":" + (s % 60).ToString("00") + "</color>";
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

        static int NavLabelSize { get { return UI.Phone ? 28 : 19; } }

        /// <summary>A top-bar tab with its icon on top and its label underneath.</summary>
        static void StackLabel(Button b, Sprite icon, bool phone)
        {
            var t = b.GetComponentInChildren<Text>(true);
            var ic = UI.Image(b.transform, Color.white, icon, "Icon");
            ic.preserveAspect = true; ic.raycastTarget = false;
            if (icon == null) ic.color = Color.clear;
            float isz = phone ? 60 : 32;
            UI.Place(ic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, phone ? -8 : -4), new Vector2(isz, isz));
            if (t == null) return;
            t.alignment = TextAnchor.MiddleCenter;
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(4, phone ? 6 : 3); rt.offsetMax = new Vector2(-4, (phone ? 6 : 3) + (phone ? 38 : 26));
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.resizeTextForBestFit = false;
            t.fontSize = NavLabelSize;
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

        /// <summary>Owner screenshot: big amounts ran out of the top bar. Up to 99,999 in full; then 123.4K, 1.2M (tap for the full amount).</summary>
        public static string Short(int n)
        {
            if (n <= 99999) return n.ToString("N0");
            if (n < 1000000) return (Mathf.Floor(n / 100f) / 10f).ToString("0.0") + "K";
            return (Mathf.Floor(n / 100000f) / 10f).ToString("0.0") + "M";
        }

        /// <summary>Owner screenshot: "Campaign" broke into "Campaig / n" (best fit shrinks text only to fit the height,
        /// so a long word wraps). Each tab's label now stays on one line, made smaller until it fits the tab's width.</summary>
        bool navFitted;
        void FitNavLabels()
        {
            bool all = navButtons.Count > 0;
            int shared = NavLabelSize;
            foreach (var kv in navButtons)
            {
                if (kv.Key == ScreenId.Account || kv.Key == ScreenId.Home || kv.Value == null) continue;
                var bt = kv.Value.GetComponentInChildren<Text>(true);
                if (bt == null) continue;
                float w = bt.rectTransform.rect.width;
                if (w < 20f) { all = false; continue; }   // not laid out yet
                bt.resizeTextForBestFit = false;
                bt.horizontalOverflow = HorizontalWrapMode.Overflow;
                bt.fontSize = NavLabelSize;
                while (bt.fontSize > 12 && bt.preferredWidth > w) bt.fontSize--;
                shared = Mathf.Min(shared, bt.fontSize);
            }
            // every tab uses the smallest size any of them needed, so the six labels match (owner, 21 Dec)
            if (all)
                foreach (var kv in navButtons)
                {
                    if (kv.Key == ScreenId.Account || kv.Key == ScreenId.Home || kv.Value == null) continue;
                    var bt = kv.Value.GetComponentInChildren<Text>(true);
                    if (bt != null) bt.fontSize = shared;
                }
            navFitted = all;
        }

        public void RefreshTopBar()
        {
            if (Game.Save == null || gemsText == null) return;
            gemsText.text = Short(Game.Save.gems);
            staminaText.text = StaminaLabel();
            Pin(staminaText);
            playerText.text = Game.Save.playerName + "\n<size=" + (UI.Phone ? 21 : 17) + "><color=#e3b341>Lv " + Account.Level + "</color></size>";
            var comp = Account.AvatarHero();
            avatar.sprite = comp != null ? comp.portrait : null;
            avatar.color = comp != null ? Color.white : Color.clear;
            goldText.text = Short(Game.Save.gold);
            Pin(gemsText); Pin(goldText);
            FitNavLabels();
            // TEST MODE (remove before release): a red badge just under the top bar while it's on
            if (testBadge == null && topBar != null)
            {
                var tb = UI.Image(topBar, new Color(0.78f, 0.12f, 0.1f, 0.95f), UI.Pill, "TestBadge");
                testBadge = tb.rectTransform;
                // owner screenshot: in the middle it covered the home speech bubble; now a small tag under the player plate
                UI.Place(testBadge, new Vector2(0, 0), new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(150, 28));
                // the side rail (Layout Beta): across the foot of the avatar tile, at the top of the rail
                if (LayoutBeta) UI.Place(testBadge, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, UI.Phone ? -114 : -82), new Vector2(RailW - 16, 26));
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
            if (navButtons.TryGetValue(ScreenId.Armory, out nb)) Unlocks.Badge(nb, Feature.Weapons);
            var group = NavGroup(CurrentId);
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
                case ScreenId.Events: case ScreenId.Event: case ScreenId.EventGame: case ScreenId.Tower: case ScreenId.Dungeon: case ScreenId.CampaignBoard3D: return ScreenId.Campaign;   // Events live under Story now
                default: return id;
            }
        }

        /// <summary>A top bar tab: does nothing while you are already on that screen (no reload), otherwise goes there.</summary>
        void NavTap(ScreenId id)
        {
            if (CurrentId == id) return;
            Navigate(id);
        }

        bool loadingNow;   // set while the loading card's build runs (that Navigate goes straight through)

        public void Navigate(ScreenId id, object arg = null)
        {
            if (LoadingScreen.BeforeBuild && !loadingNow) return;   // a second tap while the card is up
            if (Game.Save != null && Game.DB != null && Game.DB.battle != null) { DailyMissions.Tick(); WeeklyQuests.Tick(); }   // a new day or week starts before anything counts toward it
            // a battle started from a 3D map comes back to it (CampaignScreen.Return3D, in place of the screen the
            // battle would go back to, Return3DFor: the Campaign, or the event); going anywhere but a battle or that map ends that
            if (CampaignScreen.Return3D != ScreenId.Campaign && id == CampaignScreen.Return3DFor) id = CampaignScreen.Return3D;
            else if (id != ScreenId.Battle && id != CampaignScreen.Return3D) CampaignScreen.Return3D = ScreenId.Campaign;
            // the 3D lodge city and the 2D city prototype are switched off (Hearth.Lodge3DEnabled, City2DEnabled, owner 26 Dec): every way into them opens the Hearth instead,
            // the hero's room when a hero is given (the hero page, an invitation), else the hero list
            if ((id == ScreenId.Lodge3D && !Hearth.Lodge3DEnabled) || (id == ScreenId.Lodge2D && !Hearth.City2DEnabled))
            {
                var hc = arg as CharacterData;
                if (hc != null && Game.Save != null && Game.Owned(hc.id) != null) { id = ScreenId.InteractRoom; arg = hc; }
                else { id = ScreenId.Interact; arg = null; }
            }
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
                case ScreenId.EventGame: { var gev = (EventData)arg ?? Game.DB.ActiveEvent; current = gev != null && gev.miniGame == MiniGameKind.Scales ? (GameScreen)new ScalesScreen(gev) : new FeatherCatchScreen(gev); break; }
                case ScreenId.Account: current = new AccountScreen(); break;
                case ScreenId.Tower: current = new TowerScreen((TowerData)arg); break;
                case ScreenId.Interact: current = new HearthScreen(); break;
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
            UI.Size(UI.Button(row, yes, () => { CloseModal(); onYes(); }, BtnStyle.Gold, 30), 260, 104);
            UI.Size(UI.Button(row, no, CloseModal, BtnStyle.Dark, 30), 260, 104);
        }

        public void Toast(string s)
        {
            var p = UI.Panel(toastLayer, new Color32(23, 19, 16, 245));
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

        /// <summary>Settings: sound, display, feedback, notifications and save backups. Opened from the gear in the top bar.</summary>
        public void ShowSettings()
        {
            var a = AudioManager.I;
            bool largeBefore = Settings.LargeText;
            var m = Modal(1500);
            ModalTitle(m, "Settings");
            // owner, 20 Dec: the panel grew taller than the screen and its buttons went out of reach. Now a fixed close X in
            // the title bar, tabs down the left, and one short page at a time, so the panel always fits.
            Action close = () =>
            {
                CloseModal();
                if (Settings.LargeText != largeBefore) RefreshScreen();
            };
            var x = UI.Button(m, "X", () => close(), BtnStyle.Dark, 30);
            x.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UI.Place((RectTransform)x.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -28), new Vector2(74, 74));

            const float pageH = 700f;
            var body = UI.Node("Body", m);
            UI.HLayout(body, 30, 0, TextAnchor.UpperLeft);
            UI.Size(body, -1, pageH);
            var tabs = UI.Node("Tabs", body); UI.VLayout(tabs, 12); UI.Size(tabs, 300, pageH);
            var pagesNode = UI.Node("Pages", body); UI.Size(pagesNode, 1090, pageH);
            // the 3D page: while the 3D lodge is off (Hearth.Lodge3DEnabled) it keeps only the graphics quality the other 3D screens use
            string[] names = { "Sound", "Display", "Game", Hearth.Lodge3DEnabled ? "3D Lodge" : "3D graphics", "Save data" };
            var pages = new RectTransform[names.Length];
            var holders = new RectTransform[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                // owner, 23 Dec: the Game page grew past the panel and Test mode went out of reach. Each page now scrolls, with a bar.
                holders[i] = UI.Fill(UI.Node(names[i], pagesNode));
                pages[i] = SettingsScrollPage(holders[i]);
            }

            // Sound
            var pg = pages[0];
            SettingsHeader(pg, "Sound");
            ToggleRow(pg, "Sound", "Mutes all music and effects when off.", a.SoundOn, v => a.SoundOn = v);
            SliderRow(pg, "Music", a.MusicVolume, v => a.MusicVolume = v);
            SliderRow(pg, "Effects", a.SfxVolume, v => { a.SfxVolume = v; a.Sfx("click"); });
            ToggleRow(pg, "Hero voices", "Heroes speak their recorded lines (a new voice pack is coming; until then dialogue is silent).", a.VoicesEnabled, v =>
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
            SettingsHeader(pg, "Display");
            ToggleRow(pg, "Large text", "Bigger text on every screen.", Settings.LargeText, v => Settings.LargeText = v);
            ToggleRow(pg, "Battery saver", "Runs at 30 frames a second instead of 60.", Settings.BatterySaver, v => Settings.BatterySaver = v);
            ToggleRow(pg, "Tap effect", "A gold ripple wherever you touch.", Settings.TapEffect, v => Settings.TapEffect = v);

            // Game: summons, battle, phone and (for now) testing
            pg = pages[2];
            bool android = Application.platform == RuntimePlatform.Android;
            SettingsHeader(pg, "Summons");
            CycleRow(pg, "Summon intros", "Each hero's own cinematic when you summon him (4- and 3-star repeats skip it). Skip jumps to his name card.", new[] { "Always", "New heroes only", "Off" }, Settings.SummonIntros, v => Settings.SummonIntros = v);
            SettingsHeader(pg, "Battle");
            ToggleRow(pg, "Reduce motion", "Softer battles: no white flashes, faint screen cracks, little shaking, steady camera and no hit freezes.", Settings.ReduceMotion, v => Settings.ReduceMotion = v);
            ToggleRow(pg, "HD-2D battles", "Heroes leap across a painted stage. Off: the flat 2D battle (lighter on older phones).", Settings.StageBattle, v => Settings.StageBattle = v);
            ToggleRow(pg, "Chibi battle style", "Heroes fight as animated chibis instead of cards (heroes whose chibi isn't drawn yet keep their card). Off: cards.", Settings.ChibiBattle, v => Settings.ChibiBattle = v);
            ToggleRow(pg, "Ultimate videos", "Each hero's ultimate video plays the first time he uses it in a mission. Skip cuts it short.", Settings.UltimateVideos, v => Settings.UltimateVideos = v);
            SettingsHeader(pg, "Phone");
            ToggleRow(pg, "Vibration", android ? "Buzz on hits, ultimates, 5-stars and taps." : "Works on Android phones.", Settings.Vibration, v => { Settings.Vibration = v; if (v) Haptics.Big(); });
            ToggleRow(pg, "Notifications", android ? "Stamina full, new day, event ending." : "Works on Android phones.", Settings.Notifications, v => Settings.Notifications = v);
            // TEST MODE (remove before release)
            SettingsHeader(pg, "Testing");
            ToggleRow(pg, "Test mode", "Unlimited gems, cacao beans, tickets, Fang Crystals, Forge Embers, scrolls, tomes, tonics and Hearth hearts, every hero recruited, and everything unlocked at once: features, campaign stages, event missions, tower floors, bond stories and frames. Unticking puts your real amounts, heroes and locks back. Removed in the final game.", TestMode.On, v =>
            {
                TestMode.Set(v);
                // the screen behind the settings shows its locks at once (the 3D screens and battles pick it up when next opened)
                var id = CurrentId;
                if (id != ScreenId.Battle && id != ScreenId.Battle3D && id != ScreenId.BattleStage && id != ScreenId.Lodge3D && id != ScreenId.CampaignMap3D && id != ScreenId.CampaignBoard3D && id != ScreenId.Tactics) RefreshScreen(); else RefreshTopBar();
            });

            // 3D Lodge
            pg = pages[3];
            SettingsHeader(pg, names[3]);
            CycleRow(pg, "Graphics quality", Hearth.Lodge3DEnabled ? "Building detail, shadows and city life in the 3D Lodge. Lower it if your phone runs warm or slow."
                : "Detail and shadows in the 3D views (the farm, the story map). Lower it if your phone runs warm or slow.", new[] { "Auto", "Low", "Medium", "High" }, Settings.AutoQuality ? 0 : Settings.LodgeQuality + 1,
                v => { if (v == 0) Settings.AutoQuality = true; else Settings.LodgeQuality = v - 1; });
            if (Hearth.Lodge3DEnabled) ToggleRow(pg, "Head bob", "The view bobs gently as you walk in the 3D Lodge.", Settings.HeadBob, v => Settings.HeadBob = v);
            if (Hearth.Lodge3DEnabled) ToggleRow(pg, "Weather effects", "Rain, storms and morning mist on some days. Turn off for a clear sky every day and a smoother phone.", Settings.LodgeWeather, v => Settings.LodgeWeather = v);

            // Save data: set apart, a red-trimmed tablet with a warning glyph
            pg = pages[4];
            var save = UI.Panel(pg, new Color(0.13f, 0.06f, 0.05f, 0.96f));
            UI.Trim(save, UI.BannerRed);
            save.raycastTarget = false;
            var sv = UI.VLayout(save, 10, 0); sv.padding = new RectOffset(22, 22, 12, 18);
            var head = UI.Image(save.transform, Color.white, UI.Pill, "Head");
            var hg = head.gameObject.AddComponent<UIGradient>(); hg.top = UI.BannerRed; hg.bottom = UI.BannerRedDeep;
            UI.Size(head, -1, 52);
            var ht = UI.Text(head.transform, "Save data", 30, UI.Parchment, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Fill(ht.rectTransform, 64, 0, 10, 0);
            Medallion(head.transform, 46).anchoredPosition = new Vector2(30, 0);
            var irow = UI.Node("Info", save.transform); UI.HLayout(irow, 14, 0, TextAnchor.MiddleLeft); UI.Size(irow, -1, 104);
            var warn = UI.Image(irow, UI.BannerRed, UI.Diamond, "Warning"); UI.Size(warn, 44, 44);
            var bang = UI.Text(warn.transform, "!", 30, UI.Parchment, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Fill(bang.rectTransform);
            var info = UI.Text(irow, "Progress is saved on this device only. Uninstalling the game or clearing its data erases it. Make a backup code and keep it somewhere safe, like a notes app or an email to yourself.", 20, UI.Ink, TextAnchor.MiddleLeft);
            UI.Size(info, 900, 104);
            var brow = UI.Node("Backup", save.transform); UI.HLayout(brow, 14, 0); UI.Size(brow, -1, 70);
            UI.Size(UI.Button(brow, "Back up progress", () => { CloseModal(); MakeBackup(); }, BtnStyle.Gold, 24), 300, 66);
            UI.Size(UI.Button(brow, "Restore from backup", () => { CloseModal(); RestoreBackup(); }, BtnStyle.Dark, 24), 300, 66);

            // the tabs: the open one in gold; it opens on Sound every time
            Action<int> show = null;
            show = sel =>
            {
                for (int i = 0; i < holders.Length; i++) holders[i].gameObject.SetActive(i == sel);
                for (int i = tabs.childCount - 1; i >= 0; i--) { var c = tabs.GetChild(i).gameObject; c.SetActive(false); Destroy(c); }
                for (int i = 0; i < names.Length; i++)
                {
                    int k = i;
                    var style = i == sel ? BtnStyle.Gold : BtnStyle.Dark;
                    UI.Size(UI.Button(tabs, names[i], () => { if (k != sel) { AudioManager.I.Sfx("click"); show(k); } }, style, 26), 300, 76);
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

        /// <summary>A setting with a few named levels: tapping the button steps to the next one.</summary>
        static void CycleRow(Transform parent, string label, string sub, string[] names, int value, Action<int> set)
        {
            var row = UI.Node(label, parent);
            UI.Size(row, -1, 72);
            var t = UI.Text(row, label + "\n<size=18><color=#cbb99e>" + sub + "</color></size>", 26, UI.Ink, TextAnchor.MiddleLeft);
            UI.Fill(t.rectTransform, 0, 0, 170, 0);
            int cur = Mathf.Clamp(value, 0, names.Length - 1);
            Button b = null;
            b = UI.Button(row, names[cur], () =>
            {
                cur = (cur + 1) % names.Length;
                set(cur);
                var lbl = b.GetComponentsInChildren<Text>(true);
                if (lbl.Length > 0) lbl[0].text = names[cur];
            }, BtnStyle.Gold, 24);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(150, 58));
        }

        static void ToggleRow(Transform parent, string label, string sub, bool value, Action<bool> set)
        {
            var row = UI.Node(label, parent);
            UI.Size(row, -1, 72);
            var t = UI.Text(row, label + "\n<size=18><color=#cbb99e>" + sub + "</color></size>", 26, UI.Ink, TextAnchor.MiddleLeft);
            UI.Fill(t.rectTransform, 0, 0, 170, 0);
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
            }, on ? BtnStyle.Gold : BtnStyle.Dark, 24);
            UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(150, 58));
            if (painted)
            {
                // the painted sun disc: lit gold for On, dark bronze for Off
                disc = UI.Image(b.transform, Color.white, on ? UI.ToggleOn : UI.ToggleOff, "Disc"); disc.preserveAspect = true; disc.raycastTarget = false;
                UI.Place(disc.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(30, 0), new Vector2(50, 50));
                var lt = b.GetComponentsInChildren<Text>(true);
                if (lt.Length > 0) lt[0].rectTransform.offsetMin = new Vector2(52, lt[0].rectTransform.offsetMin.y);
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
            var row = UI.Node(label, parent);
            UI.HLayout(row, 20, 0);
            UI.Size(row, -1, 56);
            var l = UI.Text(row, label, 28, UI.Ink);
            UI.Size(l, 160, 56);
            var holder = UI.Node("Slider", row);
            UI.Size(holder, 460, 40);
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
            handle.rectTransform.sizeDelta = UI.SliderThumb != null ? new Vector2(60, 60) : new Vector2(46, 46);
            handle.raycastTarget = true;
            handle.preserveAspect = true;
            if (UI.SliderThumb == null)
            {
                var thumb = Relic.Sun(handle.transform, 56);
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
            UI.Size(plaque, 74, 46);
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
                case ScreenId.Interact: Navigate(ScreenId.Heroes); return true;
                case ScreenId.Team: Navigate(ScreenId.Heroes); return true;
                case ScreenId.EventGame: { var fc = current as FeatherCatchScreen; var sc = current as ScalesScreen; EventScreen.StartTab = 2; Navigate(ScreenId.Event, fc != null ? fc.Event : sc != null ? sc.Event : null); return true; }
                case ScreenId.Event:
                case ScreenId.Tower:
                case ScreenId.Dungeon: Navigate(ScreenId.Events); return true;
                case ScreenId.CampaignMap3D: CampaignMapScreen.LeaveToCampaign(); return true;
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
            if (!navFitted) FitNavLabels();   // once the top bar has its size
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
                if (k == KeyCode.Escape && ModalOpen) { if (current == null || !current.LockModals) CloseModal(); continue; }
                if (k == KeyCode.Escape && !ModalOpen && Back()) continue;
                if (!ModalOpen && current != null) current.OnKey(k);
            }
        }
    }
}
