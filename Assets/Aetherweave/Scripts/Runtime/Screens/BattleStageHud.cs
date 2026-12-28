using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Press and hold for a moment: onHold runs while still held, onRelease when the finger lifts or slides off.
    /// A hold that fired doesn't also count as a tap.</summary>
    public class StageHudHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action onHold, onRelease;
        public float delay = 0.4f;
        PointerEventData press;
        float held;
        bool fired;

        public void OnPointerDown(PointerEventData e) { press = e; held = 0; fired = false; }
        public void OnPointerUp(PointerEventData e) { End(); }
        public void OnPointerExit(PointerEventData e) { End(); }
        void OnDisable() { End(); }

        void End()
        {
            press = null;
            if (fired) { fired = false; if (onRelease != null) onRelease(); }
        }

        void Update()
        {
            if (press == null || fired) return;
            if (press.dragging || (press.position - press.pressPosition).sqrMagnitude > 28f * 28f) { press = null; return; }
            held += Time.unscaledDeltaTime;
            if (held < delay) return;
            press.eligibleForClick = false;   // letting go now won't also tap
            fired = true;
            Haptics.Tick();
            if (onHold != null) onHold();
        }
    }

    /// <summary>The HD-2D stage battle's HUD (step 4): turn order strip (top centre), party cards (bottom left),
    /// the four round action buttons (bottom right, the 3D battle's carved discs; owner, 23 Dec), speed/auto/pause (top
    /// right), a boss bar under them, and small HP bars that follow each enemy's feet. Damage numbers and skill banners
    /// live elsewhere. Everything is drawn at the old size and scaled by <see cref="TargetScale"/> (the Battle Stage
    /// Layout's HUD slider, 2 by default), each row only as far as it fits the screen. Muse's art for it goes in
    /// Resources/BattleHud (hud_*.png); any picture that isn't there yet falls back to the drawn version.</summary>
    public class StageHud
    {
        // ------------------------------------------------------------------ public API
        public Action<ActionKind> OnCommand;
        public Action<BattleUnit> OnUltimateTap;
        public Action OnSpeed, OnAuto, OnPause;
        /// <summary>How big the HUD should be (1 = the old size). Each row grows only as far as it fits.</summary>
        public float TargetScale = 2f;
        /// <summary>The screen's own top-left group (Back and the wave tablet): scaled with the top row.</summary>
        public RectTransform TopLeft;
        public const float TopLeftWidth = TopSide / TopZoom;
        /// <summary>The scales in use this frame, and how high the bottom row reaches (canvas units).</summary>
        public float TopScale { get; private set; }
        /// <summary>How far down the turn order reaches (canvas units).</summary>
        public float TopInset { get { return 14f + (NowSize + 40f) * TopScale; } }
        public float BottomScale { get; private set; }
        public float BottomHeight { get; private set; }

        // ------------------------------------------------------------------ layout (1920x1080 reference)
        const float Margin = 24f;
        const float PartyMaxW = 620f, CardMaxW = 118f, CardGap = 8f;
        // the four discs, built at the 3D battle's sizes and drawn at half that at scale 1 (so scale 2 = the 3D battle)
        static readonly float[] DiscSizes = { 112f, 112f, 150f, 100f };
        const float DiscGap = 30f, CmdBase = 0.5f;
        const float TopBtnW = 132f, TopBtnH = 78f, TopGap = 12f;
        /// <summary>The top corners are drawn this much larger (Kyle, 27 Dec: buttons big enough for a phone; 109 units is 7 mm).</summary>
        public const float TopZoom = 1.4f;
        const float TopSide = (TopBtnW * 3 + TopGap * 2) * TopZoom;   // the room each corner takes
        const float NowSize = 104f, NextSize = 72f, OrderGap = 10f;
        const float EnemyBarW = 150f, EnemyBarH = 14f;
        const float BossBarW = 560f;

        static readonly Color EnemyRed = new Color32(222, 72, 58, 255);
        static readonly Color HeroTeal = new Color32(70, 200, 186, 255);
        static readonly Color HpGreen = new Color32(74, 214, 120, 255);
        static readonly Color HpBack = new Color(0.05f, 0.04f, 0.035f, 0.92f);
        static readonly Color ShieldBlue = new Color(0.72f, 0.88f, 1f, 0.75f);
        static readonly Color EnergyGold = new Color32(255, 200, 64, 255);
        static readonly Color InkPanel = new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.86f);

        readonly RectTransform root;
        RectTransform hud, orderStrip, partyRow, cmdBlock, topRight, enemyLayer, popup, descPanel, bossBar;
        Text popupText, descText, speedLabel, bossName, bossHpText;
        Image bossFill, bossShield, bossMark;
        RectTransform bossDots;   // the boss's effects, under his long bar (his small bars are hidden; owner, 23 Dec: "Top bar only")
        string bossDotKey = "";
        float bossScale = 3f;
        Button speedBtn, autoBtn, pauseBtn;
        bool autoOn;
        float popupLeft, descLeft;
        BattleUnit popupUnit, acting, cmdUnit, bossUnit;
        BattleEngine eng;
        ActionKind? lit;

        class Card
        {
            public BattleUnit u;
            public RectTransform rt;
            public Image tablet, glow, art, hpFill, shieldFill, energyFill;
            public CanvasGroup group;
            public RectTransform dots;
            public string dotKey = "";
            public float raise;
            // owner, 23 Dec (party bar "B"): the hit trail, flash and shake, the window's rim, the KO mark
            public Image trailFill, flash, rim, ko;
            public float trail = 1f, lastHp = -1f, hit, shake;
        }

        // the party bar: one carved frame, a bust window per hero (owner, 23 Dec)
        const float WinW = 92f, WinH = 80f, WinGap = 6f, BarPad = 8f;
        RectTransform partyFrame;

        class EnemyBar
        {
            public BattleUnit u;
            public RectTransform rt;
            public Image fill, shield;
            public RectTransform dots;
            public string dotKey = "";
            public CanvasGroup group;
            public Vector2 at;      // under his feet, this frame
            public float drop;      // pushed down this far to clear another bar
        }

        class Cmd
        {
            public ActionKind kind;
            public Button btn;
            public Text label, sub;
            public string name; public bool banned;
            public Image lockIcon, glow, disc, rim, icon, plate;
            public CanvasGroup group;
            public RectTransform discRt;
            public float size;
            public bool ready, on;
        }

        // ------------------------------------------------------------------ Muse's art (Resources/BattleHud)
        [AutoStaticsCleanup] static Dictionary<string, Sprite> artCache;
        static Sprite Art(string name)
        {
            if (artCache == null) artCache = new Dictionary<string, Sprite>();
            Sprite sp;
            if (!artCache.TryGetValue(name, out sp)) { sp = Resources.Load<Sprite>("BattleHud/" + name); artCache[name] = sp; }
            return sp;
        }
        static string Slug(ActionKind k) { return k == ActionKind.Attack ? "attack" : k == ActionKind.Skill ? "skill" : k == ActionKind.Ultimate ? "ultimate" : "defend"; }
        float cmdW, cmdH;

        readonly List<Card> cards = new List<Card>();
        readonly List<EnemyBar> bars = new List<EnemyBar>();
        readonly List<Cmd> cmds = new List<Cmd>();
        readonly List<RectTransform> orderItems = new List<RectTransform>();

        static BattleConfig Cfg { get { return Game.DB != null ? Game.DB.battle : null; } }

        public StageHud(RectTransform root)
        {
            this.root = root;
            Build();
        }

        // ================================================================== building

        void Build()
        {
            if (hud != null || root == null) return;
            hud = UI.Fill(UI.Node("StageHud", root));

            // enemy bars sit lowest, under every panel
            enemyLayer = UI.Fill(UI.Node("EnemyBars", hud));

            // ---- top centre: turn order
            orderStrip = UI.Node("TurnOrder", hud);
            UI.Place(orderStrip, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(200, NowSize + 30));

            // ---- top right: speed, auto, pause
            topRight = UI.Node("TopRight", hud);
            float trW = TopBtnW * 3 + TopGap * 2;
            UI.Place(topRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Margin, -10), new Vector2(trW, TopBtnH));
            speedBtn = TopButton("1x", 0, () => { if (OnSpeed != null) OnSpeed(); });
            speedLabel = speedBtn.GetComponentInChildren<Text>(true);
            autoBtn = TopButton("Auto", 1, () => { if (OnAuto != null) OnAuto(); });
            TutorialCoach.Mark("battle_auto", autoBtn);
            pauseBtn = TopButton("Pause", 2, () => { if (OnPause != null) OnPause(); });
            SetAuto(autoOn);

            // ---- top right, under the buttons: boss bar (hidden until a boss is on the field)
            bossBar = UI.Node("BossBar", hud);
            UI.Place(bossBar, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Margin, -10 - TopBtnH - 6), new Vector2(BossBarW, 74));
            var bTab = UI.Image(bossBar, InkPanel, UI.RoundedSmall, "Tablet");
            UI.Fill(bTab.rectTransform);
            UI.Trim(bTab, new Color32(150, 46, 40, 255));
            bossName = UI.Text(bossBar, "", 22, UI.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Place(bossName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -4), new Vector2(BossBarW - 160, 32));
            bossHpText = UI.Text(bossBar, "", 18, UI.Ink, TextAnchor.MiddleRight);
            UI.Place(bossHpText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -4), new Vector2(150, 32));
            var bBack = UI.Image(bossBar, HpBack, UI.Pill, "Back");
            UI.Place(bBack.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(BossBarW - 32, 22));
            bossFill = BarFill(bBack.rectTransform, EnemyRed, "Fill");
            bossShield = BarFill(bBack.rectTransform, ShieldBlue, "Shield");
            bossMark = UI.Image(bBack.transform, UI.GoldBright, UI.White, "WinMark");
            bossMark.gameObject.SetActive(false);
            bossDots = UI.Node("Effects", bossBar);
            UI.Place(bossDots, new Vector2(0, 0), new Vector2(0, 1), new Vector2(16, -6), new Vector2(BossBarW - 32, 18));
            bossBar.gameObject.SetActive(false);

            // ---- bottom left: party cards
            partyRow = UI.Node("Party", hud);
            UI.Place(partyRow, new Vector2(0, 0), new Vector2(0, 0), new Vector2(Margin, Margin), new Vector2(PartyMaxW, 190));

            // ---- bottom right: the four round action buttons in a row (as the 3D battle)
            cmdBlock = UI.Node("Commands", hud);
            cmdW = -DiscGap; cmdH = 0;
            foreach (var d in DiscSizes) { cmdW += d * 1.3f + 6 + DiscGap; cmdH = Mathf.Max(cmdH, d * 1.3f + 46); }
            UI.Place(cmdBlock, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-Margin, Margin), new Vector2(cmdW, cmdH));
            float cx = 0;
            var kinds = new[] { ActionKind.Attack, ActionKind.Skill, ActionKind.Ultimate, ActionKind.Defend };
            string[] labels = { "Attack", "Skill", "Ultimate", "Guard" };   // owner, 23 Dec: "Guard" (matches its description)
            for (int i = 0; i < 4; i++) { AddCmd(kinds[i], labels[i], cx, DiscSizes[i]); cx += DiscSizes[i] * 1.3f + 6 + DiscGap; }
            cmdBlock.gameObject.SetActive(false);

            // ---- the long-press description line, just above the buttons
            descPanel = UI.Node("Describe", hud);
            UI.Place(descPanel, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-Margin, Margin + cmdH * CmdBase + 12), new Vector2(660, 78));
            var dTab = UI.Image(descPanel, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.94f), UI.RoundedSmall, "Tablet");
            UI.Fill(dTab.rectTransform);
            UI.Trim(dTab, UI.Gold);
            descText = UI.Text(descPanel, "", 21, UI.Ink, TextAnchor.MiddleLeft);
            UI.Fill(descText.rectTransform, 18, 6, 18, 6);
            descText.resizeTextForBestFit = true; descText.resizeTextMinSize = 15; descText.resizeTextMaxSize = descText.fontSize;
            descText.verticalOverflow = VerticalWrapMode.Truncate;
            descPanel.gameObject.SetActive(false);

            // ---- the unit popup (turn order / party card tap), under the strip
            popup = UI.Node("UnitPopup", hud);
            UI.Place(popup, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14 - NowSize - 40), new Vector2(460, 140));
            var pTab = UI.Image(popup, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.95f), UI.RoundedSmall, "Tablet");
            UI.Fill(pTab.rectTransform);
            UI.Trim(pTab, UI.Gold);
            popupText = UI.Text(popup, "", 20, UI.Ink, TextAnchor.UpperLeft);
            UI.Fill(popupText.rectTransform, 18, 10, 18, 10);
            popupText.verticalOverflow = VerticalWrapMode.Overflow;
            popup.gameObject.SetActive(false);
        }

        Button TopButton(string label, int i, Action a)
        {
            var b = UI.Button(topRight, label, a, BtnStyle.Dark, 24);
            UI.Place((RectTransform)b.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(i * (TopBtnW + TopGap), 0), new Vector2(TopBtnW, TopBtnH));
            return b;
        }

        /// <summary>A bar fill inside a bar back: anchored left, its width set by anchorMax.x.</summary>
        static Image BarFill(RectTransform back, Color c, string name)
        {
            var f = UI.Image(back, c, UI.Pill, name);
            var rt = f.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 1);
            rt.offsetMin = new Vector2(2, 2); rt.offsetMax = new Vector2(-2, -2);
            f.type = Image.Type.Sliced;
            return f;
        }

        static void SetBar(Image fill, float ratio)
        {
            if (fill == null) return;
            ratio = Mathf.Clamp01(ratio);
            fill.enabled = ratio > 0.001f;
            var rt = fill.rectTransform;
            rt.anchorMax = new Vector2(ratio, 1);
        }

        static readonly Color[] DiscTops = { new Color32(200, 168, 255, 255), UI.Gold, new Color32(255, 208, 96, 255), new Color32(150, 205, 255, 255) };

        /// <summary>One carved disc with its label plate underneath (the 3D battle's look): a coloured face, the gold
        /// rim, a mark (diamond, star, shield), and over it the cooldown, energy or seal when there is one.</summary>
        void AddCmd(ActionKind k, string label, float x, float size)
        {
            var c = new Cmd { kind = k, size = size, name = label };
            int idx = (int)k;
            var cell = UI.Node(label, cmdBlock);
            UI.Place(cell, Vector2.zero, Vector2.zero, new Vector2(x, 0), new Vector2(size * 1.3f + 6, size * 1.3f + 46));
            c.group = cell.gameObject.AddComponent<CanvasGroup>();

            c.glow = UI.Image(cell, new Color(1f, 0.82f, 0.35f, 0f), UI.Soft, "Glow");
            UI.Place(c.glow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -size * 0.15f - size / 2), new Vector2(size * 2.1f, size * 2.1f));
            c.glow.raycastTarget = false;
            c.glow.gameObject.SetActive(false);

            var face = Art("hud_disc_" + Slug(k));
            c.disc = UI.Image(cell, Color.white, face != null ? face : UI.Circle, "Disc");
            c.discRt = c.disc.rectTransform;
            UI.Place(c.discRt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -size * 0.15f), new Vector2(size, size));
            if (face == null) { var g = c.disc.gameObject.AddComponent<UIGradient>(); g.top = DiscTops[Mathf.Clamp(idx, 0, 3)]; g.bottom = UI.Obsidian; }
            c.disc.raycastTarget = true;

            var rimArt = Art("hud_rim") ?? UI.SkillRim;
            c.rim = UI.Image(c.discRt, Color.white, rimArt, "Rim");
            c.rim.raycastTarget = false;
            UI.Fill(c.rim.rectTransform, -size * 0.15f, -size * 0.15f, -size * 0.15f, -size * 0.15f);
            if (rimArt == null) { c.rim.sprite = UI.Ring; c.rim.color = UI.Gold; UI.Fill(c.rim.rectTransform, -4, -4, -4, -4); }

            var mark = Art("hud_icon_" + Slug(k));
            c.icon = UI.Image(c.discRt, mark != null ? Color.white : new Color(1f, 1f, 1f, 0.9f), mark ?? (k == ActionKind.Ultimate ? UI.Star : k == ActionKind.Defend ? UI.Shield : UI.Diamond), "Icon");
            c.icon.raycastTarget = false;
            c.icon.preserveAspect = true;
            float inset = size * (mark != null ? 0.1f : 0.28f);   // Muse's marks fill ~74% of their square
            UI.Fill(c.icon.rectTransform, inset, inset, inset, inset);

            // the cooldown / energy / seal, laid over the mark
            c.sub = UI.Text(c.discRt, "", 22, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(c.sub.rectTransform, 4, 4, 4, 4);
            c.sub.raycastTarget = false;
            var so = c.sub.gameObject.AddComponent<Outline>(); so.effectColor = new Color(0, 0, 0, 0.95f); so.effectDistance = new Vector2(2, -2);

            c.lockIcon = UI.Image(c.discRt, Color.white, UI.LockIcon, "Lock");
            c.lockIcon.preserveAspect = true;
            c.lockIcon.raycastTarget = false;
            if (UI.LockIcon == null) c.lockIcon.color = new Color(UI.Amethyst.r, UI.Amethyst.g, UI.Amethyst.b, 0.9f);
            UI.Place(c.lockIcon.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-size * 0.08f, -size * 0.08f), new Vector2(size * 0.36f, size * 0.36f));
            c.lockIcon.gameObject.SetActive(false);

            c.btn = c.disc.gameObject.AddComponent<Button>();
            c.btn.targetGraphic = c.disc;
            c.btn.onClick.AddListener(() => { HideDesc(); if (OnCommand != null) OnCommand(k); });
            TutorialCoach.Mark("battle_" + (k == ActionKind.Attack ? "attack" : k == ActionKind.Skill ? "skill" : k == ActionKind.Ultimate ? "ult" : "defend"), c.btn);
            c.disc.gameObject.AddComponent<PressScale>();
            var hold = c.disc.gameObject.AddComponent<StageHudHold>();
            hold.onHold = () => ShowDesc(Describe(k));
            hold.onRelease = () => descLeft = Mathf.Min(descLeft, 0.6f);

            var plateArt = Art("hud_plate");
            c.plate = UI.Image(cell, plateArt != null ? Color.white : new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.9f), plateArt ?? UI.Pill, "LabelPlate");
            if (plateArt == null) UI.Trim(c.plate, UI.SandstoneDark);
            c.plate.raycastTarget = false;
            UI.Place(c.plate.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(size + 44, 38));
            c.label = UI.Text(cell, label, 22, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(c.label.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(size + 40, 38));
            c.label.raycastTarget = false;
            UI.Shadow(c.label, 2);
            cmds.Add(c);
        }

        /// <summary>Scales each row (top: Back and wave, turn order, speed/auto/pause, boss bar; bottom: party cards,
        /// the action buttons) to TargetScale or as far as it fits, whichever is smaller. Runs every frame (cheap).</summary>
        void Fit()
        {
            if (hud == null) return;
            float W = hud.rect.width;
            if (W < 100f) return;
            float s = Mathf.Clamp(TargetScale, 0.5f, 3f);

            // bottom: the party (its full width, so a sixth hero never pushes into the buttons) and the buttons
            float sb = Mathf.Min(s, (W - Margin * 3f) / (PartyMaxW + cmdW * CmdBase));
            // top: the turn order is centred; Back + wave on the left, the three buttons on the right
            float half = orderStrip != null ? orderStrip.sizeDelta.x * 0.5f : 200f;
            float room = W * 0.5f - Margin - 16f;
            float st = Mathf.Min(s, Mathf.Min((room - TopSide) / half, room / (half + 488f)));   // never larger than it was before the corners grew: scenery stands beside it
            st = Mathf.Max(st, 0.6f); sb = Mathf.Max(sb, 0.6f);
            TopScale = st; BottomScale = sb;

            var vt = new Vector3(st, st, 1f);
            var vb = new Vector3(sb, sb, 1f);
            // the corners keep one size on every screen; the turn order takes what is left between them, up to the HUD scale
            float sc = TopZoom;
            var vc = new Vector3(sc, sc, 1f);
            if (TopLeft != null) TopLeft.localScale = vc;
            orderStrip.localScale = vt;
            topRight.localScale = vc;
            // the boss bar stops short of the turn order (27 Dec: it covered the next fighter's face); the smallest size this
            // fight has needed is kept, so it doesn't grow and shrink as the turn order does
            if (bossBar.gameObject.activeSelf) bossScale = Mathf.Min(bossScale, Mathf.Max(0.6f, Mathf.Min(st, (W * 0.5f - Margin - 16f - half * st) / BossBarW)));
            float sBoss = Mathf.Min(1.3f, Mathf.Min(st, bossScale));   // 1.3: it ends above the scenery's set pieces
            bossBar.localScale = new Vector3(sBoss, sBoss, 1f);
            bossBar.anchoredPosition = new Vector2(-Margin, -10 - TopBtnH * sc - 6);
            popup.localScale = vt;
            popup.anchoredPosition = new Vector2(0, -14 - (NowSize + 40) * st);

            partyRow.localScale = vb;
            var cb = cmdBlock.localScale.x;
            float cs = sb * CmdBase;
            if (Mathf.Abs(cb - cs) > 0.0001f) cmdBlock.localScale = new Vector3(cs, cs, 1f);
            float ds = Mathf.Min(sb, 1.6f);
            descPanel.localScale = new Vector3(ds, ds, 1f);
            descPanel.anchoredPosition = new Vector2(-Margin, Margin + cmdH * cs + 12);
            foreach (var b in bars) if (b.rt != null) b.rt.localScale = vb;
            BottomHeight = Margin + Mathf.Max(WinH + 24f + BarPad * 2f + 30f, cmdH * CmdBase) * sb;
        }

        // ================================================================== top right

        public void SetSpeed(float s)
        {
            Build();
            if (speedLabel != null) speedLabel.text = s.ToString("0.#") + "x";
            if (speedBtn != null) UI.SetStyle(speedBtn, s > 1.01f ? BtnStyle.ChipOn : BtnStyle.Dark);
        }

        public void SetAuto(bool on)
        {
            autoOn = on;
            Build();
            if (autoBtn != null) UI.SetStyle(autoBtn, on ? BtnStyle.Gold : BtnStyle.Dark);
        }

        // ================================================================== party

        public void SetParty(List<BattleUnit> heroes)
        {
            Build();
            foreach (var c in cards) if (c.rt != null) UnityEngine.Object.Destroy(c.rt.gameObject);
            cards.Clear();
            if (partyFrame != null) UnityEngine.Object.Destroy(partyFrame.gameObject);
            if (heroes == null || heroes.Count == 0) return;
            int n = heroes.Count;
            float w = Mathf.Min(WinW, (PartyMaxW - BarPad * 2 - (n - 1) * WinGap) / n);
            // one carved frame behind all the windows
            var fr = UI.Image(partyRow, InkPanel, UI.RoundedSmall, "PartyBar");
            fr.raycastTarget = false;
            partyFrame = fr.rectTransform;
            UI.Place(partyFrame, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(BarPad * 2 + n * w + (n - 1) * WinGap, WinH + 24f + BarPad * 2));
            UI.Trim(fr, UI.Gold);
            partyFrame.SetAsFirstSibling();
            for (int i = 0; i < n; i++)
            {
                var u = heroes[i];
                if (u == null) continue;
                cards.Add(MakeCard(u, BarPad + i * (w + WinGap), w));
            }
            SetActing(acting);
        }

        /// <summary>One hero in the party bar: his right-facing bust (Resources/Sides/&lt;id&gt;_bust_r, else his battle art) in
        /// a window, the ultimate gauge up its right edge, HP under it (green, amber, red) with a trail that drains after a
        /// hit, status icons over the top. Tap: his pop-up (or his ultimate when it's ready on his turn).</summary>
        Card MakeCard(BattleUnit u, float x, float w)
        {
            var c = new Card { u = u };
            float h = WinH + 24f;
            c.rt = UI.Node("Card_" + u.name, partyRow);
            UI.Place(c.rt, Vector2.zero, Vector2.zero, new Vector2(x, BarPad), new Vector2(w, h));
            c.group = c.rt.gameObject.AddComponent<CanvasGroup>();

            c.glow = UI.Image(c.rt, new Color(1f, 0.82f, 0.35f, 0f), UI.Soft, "UltGlow");
            UI.Place(c.glow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -WinH * 0.5f), new Vector2(w * 1.6f, WinH * 1.6f));
            c.glow.raycastTarget = false;
            c.glow.gameObject.SetActive(false);

            // the window: his element's colour behind the bust
            var ec = ElementInfo.Color(u.element);
            c.tablet = UI.Image(c.rt, new Color(ec.r * 0.32f, ec.g * 0.32f, ec.b * 0.32f, 1f), UI.White, "Window");
            c.tablet.raycastTarget = true;
            var wrt = c.tablet.rectTransform;
            UI.Place(wrt, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(w, WinH));
            c.tablet.gameObject.AddComponent<RectMask2D>();
            Sprite bust = u.hero != null ? Resources.Load<Sprite>("Sides/" + u.hero.id + "_bust_r") : null;
            var art = UI.Image(wrt, u.Tint, bust != null ? bust : u.Art, "Bust");
            art.raycastTarget = false; art.preserveAspect = true;
            var art2 = art.sprite;
            var art_rt = art.rectTransform;
            if (bust != null)
            {
                var fr = SideArt.HeadFrame(u.hero.id, bust.rect.size, w, WinH, 9f);   // 9: the ultimate gauge
                art_rt.anchorMin = art_rt.anchorMax = art_rt.pivot = new Vector2(0, 1);
                art_rt.sizeDelta = fr.size;
                art_rt.anchoredPosition = new Vector2(fr.x, -fr.y);
            }
            else
            {
                float aw = w * 1.35f, ah = art2 != null ? aw * art2.rect.height / Mathf.Max(1f, art2.rect.width) : WinH;
                art_rt.anchorMin = art_rt.anchorMax = new Vector2(1, 1); art_rt.pivot = new Vector2(1, 1);
                art_rt.sizeDelta = new Vector2(aw, ah);
                art_rt.anchoredPosition = new Vector2(w * 0.17f, 0);
            }
            c.art = art;

            c.ko = UI.Image(wrt, new Color(0, 0, 0, 0.55f), UI.White, "KO");
            UI.Fill(c.ko.rectTransform); c.ko.raycastTarget = false;
            var kt = UI.Text(c.ko.transform, "KO", 26, new Color32(255, 120, 100, 255), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(kt.rectTransform); UI.Shadow(kt, 2);
            c.ko.gameObject.SetActive(false);

            c.flash = UI.Image(wrt, new Color(1f, 0.15f, 0.1f, 0f), UI.White, "HitFlash");
            UI.Fill(c.flash.rectTransform); c.flash.raycastTarget = false;

            // the ultimate gauge up the right edge
            var gb = UI.Image(wrt, new Color(0, 0, 0, 0.6f), UI.White, "UltBack");
            gb.raycastTarget = false;
            var gbr = gb.rectTransform; gbr.anchorMin = new Vector2(1, 0); gbr.anchorMax = new Vector2(1, 1); gbr.pivot = new Vector2(1, 0.5f);
            gbr.offsetMin = new Vector2(-9, 4); gbr.offsetMax = new Vector2(-3, -4);
            c.energyFill = UI.Image(gbr, new Color32(110, 200, 255, 255), UI.White, "Ult");
            c.energyFill.raycastTarget = false;
            c.energyFill.type = Image.Type.Filled; c.energyFill.fillMethod = Image.FillMethod.Vertical; c.energyFill.fillOrigin = 0;
            UI.Fill(c.energyFill.rectTransform, 1, 1, 1, 1);

            var el = UI.ElementIcon(wrt, u.element, 22);
            el.raycastTarget = false;
            UI.Place(el.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(3, -3), new Vector2(22, 22));

            // the window's own rim (gold on his turn)
            c.rim = UI.Image(c.rt, Color.white, UI.White, "Rim");
            c.rim.raycastTarget = false;
            UI.Place(c.rim.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(w, WinH));
            c.rim.gameObject.AddComponent<Outline>();
            c.rim.color = new Color(0, 0, 0, 0.004f);
            var ro = c.rim.GetComponent<Outline>(); ro.effectDistance = new Vector2(2, -2); ro.effectColor = UI.SandstoneDark;

            c.dots = UI.Node("Effects", c.rt);
            UI.Place(c.dots, new Vector2(0, 1), new Vector2(0, 0), new Vector2(2, 4), new Vector2(w - 4, 18));

            // HP under the window: a trail (what the last hit took, draining) under the colour
            var hpBack = UI.Image(c.rt, HpBack, UI.Pill, "HpBack");
            UI.Place(hpBack.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 2), new Vector2(w, 18));
            c.trailFill = BarFill(hpBack.rectTransform, new Color32(255, 236, 200, 255), "Trail");
            c.hpFill = BarFill(hpBack.rectTransform, HpGreen, "Hp");
            c.shieldFill = BarFill(hpBack.rectTransform, ShieldBlue, "Shield");

            var cc = c;
            UI.Click(c.tablet, () => CardTapped(cc));
            RefreshCard(c, 0);
            return c;
        }

        bool UltReady(BattleUnit u) { return u != null && !u.dead && u.isHero && u.ultCost > 0 && u.energy >= u.ultCost && u.ultSealed <= 0; }

        void CardTapped(Card c)
        {
            var u = c.u;
            if (u == null) return;
            bool canUlt = UltReady(u) && u == acting && cmdUnit == u && cmdBlock != null && cmdBlock.gameObject.activeSelf
                          && (eng == null || eng.CanUse(u, ActionKind.Ultimate));
            if (canUlt) { if (OnUltimateTap != null) OnUltimateTap(u); return; }
            ShowPopup(u);
        }

        public void SetActing(BattleUnit u)
        {
            acting = u;
            foreach (var c in cards)
                if (c.rim != null) c.rim.GetComponent<Outline>().effectColor = c.u == u ? UI.GoldBright : UI.SandstoneDark;
        }

        void RefreshCard(Card c, float time)
        {
            var u = c.u;
            if (u == null || c.rt == null) return;
            float dt = Time.unscaledDeltaTime;
            float max = Mathf.Max(1f, u.maxHp);
            float hp = u.dead ? 0f : u.hp / max;
            // a hit: flash red, a quick shake, and the trail holds the old health then drains down to it
            if (c.lastHp >= 0f && hp < c.lastHp - 0.001f) { c.hit = 1f; c.shake = 1f; }
            if (hp > c.trail) c.trail = hp;
            c.lastHp = hp;
            c.hit = Mathf.MoveTowards(c.hit, 0f, dt * 3f);
            if (c.hit <= 0.5f) c.trail = Mathf.MoveTowards(c.trail, hp, dt * 0.6f);
            SetBar(c.hpFill, hp);
            SetBar(c.trailFill, c.trail);
            SetBar(c.shieldFill, u.dead ? 0 : u.shield / max);
            c.hpFill.color = hp > 0.5f ? HpGreen : hp > 0.25f ? (Color)new Color32(240, 180, 60, 255) : (Color)new Color32(230, 70, 60, 255);
            if (c.flash != null) c.flash.color = new Color(1f, 0.15f, 0.1f, 0.45f * c.hit);
            c.shake = Mathf.MoveTowards(c.shake, 0f, dt * 4f);
            float sx = Mathf.Sin(time * 60f) * 4f * c.shake;

            float ult = u.ultCost > 0 ? u.energy / u.ultCost : 0;
            if (c.energyFill != null) c.energyFill.fillAmount = Mathf.Clamp01(ult);

            // lifted on his turn
            float target = u == acting && !u.dead ? 8f : 0f;
            c.raise = Mathf.MoveTowards(c.raise, target, dt * 80f);
            var p = c.rt.anchoredPosition; p.y = BarPad + c.raise; c.rt.anchoredPosition = p;
            if (c.tablet != null) { var tp = c.tablet.rectTransform.anchoredPosition; tp.x = sx; c.tablet.rectTransform.anchoredPosition = tp; }

            // knocked out: grey with KO
            c.group.alpha = u.dead ? 0.7f : 1f;
            if (c.art != null) c.art.color = u.dead ? new Color(0.32f, 0.32f, 0.32f, 1f) : u.Tint;
            if (c.ko != null && c.ko.gameObject.activeSelf != u.dead) c.ko.gameObject.SetActive(u.dead);

            // a full ultimate: the gauge pulses gold, a soft glow behind the window
            bool ready = UltReady(u);
            if (c.glow.gameObject.activeSelf != ready) c.glow.gameObject.SetActive(ready);
            var ro = c.rim != null ? c.rim.GetComponent<Outline>() : null;
            if (ready)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(time * 5f);
                c.glow.color = new Color(1f, 0.82f, 0.35f, 0.3f + 0.4f * pulse);
                if (c.energyFill != null) c.energyFill.color = Color.Lerp(EnergyGold, Color.white, pulse * 0.5f);
                if (ro != null) ro.effectColor = Color.Lerp(UI.Gold, UI.GoldBright, pulse);
            }
            else
            {
                if (c.energyFill != null) c.energyFill.color = new Color32(110, 200, 255, 255);
                if (ro != null) ro.effectColor = u == acting && !u.dead ? UI.GoldBright : UI.SandstoneDark;
            }

            UpdateDots(u, c.dots, ref c.dotKey, 16f);
        }

        // ================================================================== enemies

        /// <summary>A gold line on the boss bar where the fight is won (StageData.winAt; 0 hides it).</summary>
        public void SetWinMark(float at)
        {
            bossMark.gameObject.SetActive(at > 0f);
            if (at > 0f) UI.Place(bossMark.rectTransform, new Vector2(at, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4, 30));
        }

        public void SetEnemies(List<BattleUnit> enemies)
        {
            Build();
            foreach (var b in bars) if (b.rt != null) UnityEngine.Object.Destroy(b.rt.gameObject);
            bars.Clear();
            bossUnit = null;
            if (enemies != null)
                foreach (var u in enemies)
                {
                    if (u == null) continue;
                    if (u.isBoss && bossUnit == null) bossUnit = u;
                    bars.Add(MakeEnemyBar(u));
                }
            bossBar.gameObject.SetActive(bossUnit != null);
            bossScale = 3f;
            bossDotKey = "";
            if (bossUnit != null) bossName.text = bossUnit.name;
        }

        EnemyBar MakeEnemyBar(BattleUnit u)
        {
            var b = new EnemyBar { u = u };
            float w = u.isBoss ? EnemyBarW * 1.3f : EnemyBarW;
            b.rt = UI.Node("Bar_" + u.name, enemyLayer);
            UI.Place(b.rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(w, EnemyBarH + 24));
            b.group = b.rt.gameObject.AddComponent<CanvasGroup>();
            b.group.blocksRaycasts = false; b.group.interactable = false;
            var back = UI.Image(b.rt, HpBack, UI.Pill, "Back");
            UI.Place(back.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(w, EnemyBarH));
            UI.Outline(back, new Color(0.45f, 0.12f, 0.1f, 0.9f), 1.5f);
            b.fill = BarFill(back.rectTransform, EnemyRed, "Hp");
            b.shield = BarFill(back.rectTransform, ShieldBlue, "Shield");
            var el = UI.ElementIcon(b.rt, u.element, 22);
            el.raycastTarget = false;
            UI.Place(el.rectTransform, new Vector2(0, 1), new Vector2(1, 0.5f), new Vector2(-4, -EnemyBarH / 2), new Vector2(22, 22));
            b.dots = UI.Node("Effects", b.rt);
            UI.Place(b.dots, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -EnemyBarH - 4), new Vector2(w, 16));
            b.rt.gameObject.SetActive(false);
            return b;
        }

        // ================================================================== turn order

        public void SetTurnOrder(List<BattleUnit> order, int nextRoundAt)
        {
            Build();
            foreach (var t in orderItems) if (t != null) UnityEngine.Object.Destroy(t.gameObject);
            orderItems.Clear();
            if (order == null || order.Count == 0) return;
            // as many faces as fit between the corners at a size worth looking at (seven on a 16:9 screen, ten on a long phone)
            float room = (Mathf.Max(ScreenFit.Width, 1920f) * 0.5f - Margin - 16f - TopSide) * 2f / 1.1f;
            int n = Mathf.Clamp(Mathf.FloorToInt((room - 56f - NowSize) / (NextSize + OrderGap)) + 1, 5, 10);
            n = Mathf.Min(order.Count, n);

            // lay it out left to right, centred
            var xs = new List<float>();
            float x = 0;
            float divX = -1;
            for (int i = 0; i < n; i++)
            {
                if (i == nextRoundAt && i > 0) { divX = x + 2; x += 16 + OrderGap; }
                float s = i == 0 ? NowSize : NextSize;
                xs.Add(x + s / 2);
                x += s + OrderGap;
            }
            float total = x - OrderGap;
            float left = -total / 2;
            orderStrip.sizeDelta = new Vector2(total + 40, NowSize + 30);

            var back = UI.Image(orderStrip, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.72f), UI.Pill, "Back");
            UI.Place(back.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -NowSize / 2), new Vector2(total + 34, NextSize + 18));
            UI.Trim(back, UI.SandstoneDark);
            orderItems.Add(back.rectTransform);

            if (divX >= 0)
            {
                var div = UI.Image(orderStrip, UI.Gold, UI.White, "NextRound");
                UI.Place(div.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(left + divX + 6, -NowSize / 2), new Vector2(4, NextSize + 6));
                orderItems.Add(div.rectTransform);
                var gem = UI.Image(orderStrip, UI.GoldBright, UI.Diamond, "Gem");
                UI.Place(gem.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(left + divX + 6, -NowSize / 2 - NextSize / 2 - 6), new Vector2(16, 16));
                orderItems.Add(gem.rectTransform);
            }

            for (int i = 0; i < n; i++)
            {
                var u = order[i];
                if (u == null) continue;
                float s = i == 0 ? NowSize : NextSize;
                var item = UI.Node("T" + i, orderStrip);
                UI.Place(item, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(left + xs[i], -NowSize / 2), new Vector2(s, s));
                orderItems.Add(item);

                var face = UI.Image(item, Color.white, UI.Circle, "Mask");
                UI.Fill(face.rectTransform, 5, 5, 5, 5);
                face.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                face.color = UI.Panel1;
                var art = UI.Image(face.transform, u.Art != null ? u.Tint : new Color(0.27f, 0.23f, 0.19f, 1f), u.Art, "Art");
                UI.Fill(art.rectTransform);
                if (u.Art != null)
                {
                    var f = art.gameObject.AddComponent<AspectRatioFitter>();
                    f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                    f.aspectRatio = u.Art.rect.width / Mathf.Max(1f, u.Art.rect.height);
                }
                if (u.dead) art.color = new Color(0.3f, 0.3f, 0.3f, 1f);

                // hero gold/teal, enemy red; the one acting now gets the bright gold ring
                Color ring = i == 0 ? UI.GoldBright : u.isHero ? Color.Lerp(UI.Gold, HeroTeal, 0.55f) : EnemyRed;
                var rim = UI.Image(item, ring, UI.Ring, "Ring");
                UI.Fill(rim.rectTransform);
                if (UI.Ring == null) UI.Outline(face, ring, 3);
                if (u.isHero)
                {
                    var inner = UI.Image(item, new Color(UI.Gold.r, UI.Gold.g, UI.Gold.b, 0.8f), UI.Ring, "Inner");
                    UI.Fill(inner.rectTransform, 4, 4, 4, 4);
                    if (UI.Ring == null) inner.enabled = false;
                }

                var ei = UI.ElementIcon(item, u.element, i == 0 ? 28 : 22);
                ei.raycastTarget = false;
                UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(s * 0.15f, -s * 0.15f), new Vector2(i == 0 ? 28 : 22, i == 0 ? 28 : 22));

                if (i == 0)
                {
                    var tag = UI.Image(item, UI.Gold, UI.Pill, "Now");
                    UI.Place(tag.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(70, 24));
                    var tt = UI.Text(tag.transform, "NOW", 16, UI.DarkText, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    UI.Fill(tt.rectTransform);
                }

                var hit = UI.Image(item, new Color(0, 0, 0, 0), null, "Hit");
                UI.Fill(hit.rectTransform, -4, -4, -4, -4);
                var uu = u;
                UI.Click(hit, () => ShowPopup(uu));
            }
        }

        // ================================================================== commands

        public void ShowCommands(BattleUnit u, BattleEngine eng)
        {
            Build();
            this.eng = eng;
            cmdUnit = u;
            if (u == null) { HideCommands(); return; }
            cmdBlock.gameObject.SetActive(true);
            RefreshCommands(0);
        }

        public void HideCommands()
        {
            cmdUnit = null;
            if (cmdBlock != null) cmdBlock.gameObject.SetActive(false);
            HideDesc();
        }

        public void Highlight(ActionKind? k)
        {
            lit = k;
            Build();
            foreach (var c in cmds) StyleCmd(c);
        }

        void StyleCmd(Cmd c)
        {
            bool on = lit.HasValue && lit.Value == c.kind;
            c.on = on;
            // the chosen move (waiting for a target) and a ready Ultimate get the bright rim and a gold label
            var ready = Art("hud_rim_ready") ?? UI.SkillRimReady;
            var plain = Art("hud_rim") ?? UI.SkillRim;
            if (plain != null) c.rim.sprite = (on || c.ready) && ready != null ? ready : plain;
            c.label.color = c.banned ? (Color)new Color32(255, 120, 100, 255) : on ? UI.GoldBright : c.ready ? UI.GoldLight : UI.Ink;
            if (c.plate.sprite == UI.Pill) UI.Trim(c.plate, on ? UI.GoldBright : c.ready ? UI.Gold : UI.SandstoneDark);
            c.discRt.localScale = on ? new Vector3(1.08f, 1.08f, 1f) : Vector3.one;
        }

        void RefreshCommands(float time)
        {
            var u = cmdUnit;
            if (u == null) return;
            foreach (var c in cmds)
            {
                bool can = eng != null ? eng.CanUse(u, c.kind) : !u.dead;
                if (c.btn.interactable != can) c.btn.interactable = can;
                float alpha = can ? 1f : 0.55f;
                if (Mathf.Abs(c.group.alpha - alpha) > 0.001f) c.group.alpha = alpha;
                bool sealedNow = false;
                string sub = "";
                int subSize = 22;
                switch (c.kind)
                {
                    case ActionKind.Skill:
                        sealedNow = u.sealLeft > 0;
                        if (sealedNow) sub = u.sealLeft.ToString();
                        else if (u.cooldown > 0) { sub = u.cooldown.ToString(); subSize = 46; }
                        break;
                    case ActionKind.Ultimate:
                        sealedNow = u.ultSealed > 0;
                        int pct = u.ultCost > 0 ? Mathf.Clamp(Mathf.FloorToInt(u.energy / u.ultCost * 100f), 0, 100) : 0;
                        if (sealedNow) sub = u.ultSealed.ToString();
                        else if (pct < 100) { sub = pct + "%"; subSize = 30; }
                        break;
                }
                if (c.sub.text != sub) c.sub.text = sub;
                c.sub.fontSize = subSize;
                // the mark fades back while a number sits on it
                float ia = string.IsNullOrEmpty(sub) ? 1f : 0.3f;
                var ic = c.icon.color; if (Mathf.Abs(ic.a - ia) > 0.001f) { ic.a = ia; c.icon.color = ic; }
                if (c.lockIcon.gameObject.activeSelf != sealedNow) c.lockIcon.gameObject.SetActive(sealedNow);

                // the Lord's Voice forbids this move: it still works, at a price (BattleGate.cs)
                bool banned = eng != null && eng.Order == c.kind;
                if (banned != c.banned) { c.banned = banned; c.label.text = banned ? "Forbidden" : c.name; StyleCmd(c); }
                // an Ultimate that's full; Guard, when the Gatekeeper can only be asked
                bool ready = c.kind == ActionKind.Ultimate && can || c.kind == ActionKind.Defend && eng != null && eng.AskNow;
                if (ready != c.ready) { c.ready = ready; StyleCmd(c); }
                if (c.glow.gameObject.activeSelf != ready) c.glow.gameObject.SetActive(ready);
                if (ready)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(time * 5f);
                    c.glow.color = new Color(1f, 0.82f, 0.35f, 0.3f + 0.45f * pulse);
                }
            }
        }

        string Describe(ActionKind k)
        {
            var u = cmdUnit;
            var cfg = Cfg;
            switch (k)
            {
                case ActionKind.Attack:
                    return "<b><color=#ffd970>Attack</color></b>  A basic hit on the target" + (cfg != null ? ", +" + Mathf.RoundToInt(cfg.energyOnAttack) + " energy." : ".");
                case ActionKind.Defend:
                    return "<b><color=#ffd970>Guard</color></b>  " + (cfg != null ? "Takes " + Mathf.RoundToInt(cfg.defendDamageReduction * 100) + "% less damage until the next turn, +" + cfg.energyOnDefend + " energy." : "Takes less damage until the next turn.");
                case ActionKind.Skill:
                    if (u == null || u.hero == null || u.hero.skill == null) return "<b><color=#ffd970>Skill</color></b>";
                    string sd = SafeDescribe(() => cfg != null ? cfg.DescribeSkill(u.hero.skill) : null, u.hero.skill.description);
                    return "<b><color=#ffd970>" + u.hero.skill.name + "</color></b>  " + sd;
                default:
                    if (u == null || u.hero == null || u.hero.ultimate == null) return "<b><color=#ffd970>Ultimate</color></b>";
                    string ud = SafeDescribe(() => cfg != null ? cfg.DescribeUltimate(u.hero.ultimate) : null, null);
                    return "<b><color=#ffd970>" + u.hero.ultimate.name + "</color></b>  " + ud;
            }
        }

        static string SafeDescribe(Func<string> f, string fallback)
        {
            string s = null;
            try { s = f(); } catch (Exception) { s = null; }
            if (string.IsNullOrEmpty(s)) s = fallback ?? "";
            return s.Replace("\n\n", "  ").Replace("\n", "  ");
        }

        void ShowDesc(string s)
        {
            if (descPanel == null) return;
            descText.text = s;
            descPanel.gameObject.SetActive(true);
            descPanel.SetAsLastSibling();
            descLeft = 6f;   // stays while held; fades soon after release
        }

        void HideDesc()
        {
            descLeft = 0;
            if (descPanel != null) descPanel.gameObject.SetActive(false);
        }

        // ================================================================== popup

        void ShowPopup(BattleUnit u)
        {
            if (u == null || popup == null) return;
            popupUnit = u;
            popupLeft = 2.2f;
            popup.gameObject.SetActive(true);
            popup.SetAsLastSibling();
            FillPopup();
        }

        void FillPopup()
        {
            var u = popupUnit;
            if (u == null) return;
            string nm = u.isHero && u.hero != null ? u.hero.displayName : u.name;
            string col = u.isHero ? "#ffd970" : "#ff8a78";
            var sb = new System.Text.StringBuilder();
            sb.Append("<b><color=").Append(col).Append(">").Append(nm).Append("</color></b>");
            if (u.isBoss) sb.Append("  <color=#ff8a78>Boss</color>");
            sb.Append("\nHP ").Append(Mathf.CeilToInt(Mathf.Max(0, u.hp))).Append(" / ").Append(Mathf.CeilToInt(u.maxHp));
            if (u.shield > 0) sb.Append("    <color=#bfe4ff>Shield ").Append(Mathf.CeilToInt(u.shield)).Append("</color>");
            if (u.isHero) sb.Append("    <color=#ffc840>Energy ").Append(Mathf.FloorToInt(u.energy)).Append("/").Append(Mathf.RoundToInt(u.ultCost)).Append("</color>");
            if (u.dead) sb.Append("    <color=#cbb99e>Fallen</color>");
            var st = StatusLines(u);
            sb.Append("\n").Append(st.Count > 0 ? string.Join("  ·  ", st.ToArray()) : "<color=#cbb99e>No effects</color>");
            popupText.text = sb.ToString();
            int lines = 2 + Mathf.Max(1, Mathf.CeilToInt(popupText.text.Length / 150f));
            popup.sizeDelta = new Vector2(460, 22 + lines * 30);
        }

        static string Hex(Color c) { return "#" + ColorUtility.ToHtmlStringRGB(c); }

        static List<string> StatusLines(BattleUnit u)
        {
            var l = new List<string>();
            foreach (var b in u.buffs)
            {
                if (b.turns > 999) continue;
                string pct = Mathf.RoundToInt(Mathf.Abs(b.value) * 100) + "%";
                l.Add((b.value >= 0 ? "<color=#7be0a0>" + b.stat + " +" : "<color=#ff8c78>" + b.stat + " −") + pct + "</color> (" + b.turns + "t)");
            }
            if (u.enraged) l.Add("<color=#ff6a4c>Enraged</color>");
            if (u.poisonTurns > 0) l.Add("<color=#8ee07a>Poisoned</color> (" + u.poisonTurns + "t)");
            if (u.Burning) l.Add("<color=" + Hex(UI.Ember) + ">Burning x" + u.burnStacks + "</color> (" + u.burnTurns + "t)");
            if (u.paralyzed > 0) l.Add("<color=#ffe066>Stunned</color>");
            if (u.sealLeft > 0) l.Add("<color=" + Hex(UI.Amethyst) + ">Sealed</color> (" + u.sealLeft + "t)");
            if (u.ultSealed > 0) l.Add("<color=" + Hex(UI.Amethyst) + ">Ultimate sealed</color> (" + u.ultSealed + "t)");
            if (u.wardTurns > 0) l.Add("<color=" + Hex(UI.GoldBright) + ">Ward</color> (" + u.wardTurns + "t)");
            if (u.fireKissTurns > 0) l.Add("<color=" + Hex(UI.Ember) + ">Fire-kissed</color> (" + u.fireKissTurns + "t)");
            if (u.regrowth.Count > 0) l.Add("<color=#7be0a0>Regrowth</color> (" + u.RegrowTurns + "t)");
            if (u.taunt > 0) l.Add("<color=#ffe08a>Taunting</color> (" + u.taunt + "t)");
            if (u.defending) l.Add("<color=#bfe4ff>Guarding</color>");
            if (u.counter) l.Add("<color=#ffd060>Counter stance</color>");
            return l;
        }

        // ================================================================== effect dots

        struct Dot { public Color c; public string t; public Dot(Color c, string t) { this.c = c; this.t = t; } }

        static List<Dot> Dots(BattleUnit u)
        {
            var l = new List<Dot>();
            if (u.dead) return l;
            bool up = false, down = false;
            foreach (var b in u.buffs) { if (b.turns > 999) continue; if (b.value >= 0) up = true; else down = true; }
            if (up) l.Add(new Dot(new Color32(74, 200, 120, 255), "+"));
            if (down) l.Add(new Dot(new Color32(214, 74, 60, 255), "−"));
            if (u.shield > 0) l.Add(new Dot(new Color32(150, 200, 240, 255), "S"));
            if (u.poisonTurns > 0) l.Add(new Dot(new Color32(110, 170, 60, 255), "P"));
            if (u.Burning) l.Add(new Dot(UI.Ember, "B"));
            if (u.sealLeft > 0 || u.ultSealed > 0) l.Add(new Dot(UI.Amethyst, "L"));
            if (u.paralyzed > 0) l.Add(new Dot(new Color32(230, 200, 60, 255), "Z"));
            if (u.enraged) l.Add(new Dot(new Color32(200, 40, 30, 255), "!"));
            return l;
        }

        static void UpdateDots(BattleUnit u, RectTransform holder, ref string key, float size)
        {
            if (holder == null) return;
            var dots = Dots(u);
            var sb = new System.Text.StringBuilder();
            foreach (var d in dots) sb.Append(d.t);
            string k = sb.ToString();
            if (k == key) return;
            key = k;
            for (int i = holder.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(holder.GetChild(i).gameObject);
            for (int i = 0; i < dots.Count && i < 6; i++)
            {
                var img = UI.Image(holder, dots[i].c, UI.Circle, "Dot");
                UI.Place(img.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(i * (size + 2), 0), new Vector2(size, size));
                UI.Outline(img, new Color(0, 0, 0, 0.8f), 1.2f);
                var t = UI.Text(img.transform, dots[i].t, 12, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                t.fontSize = Mathf.RoundToInt(size * 0.72f);
                UI.Fill(t.rectTransform);
            }
        }

        // ================================================================== per frame

        public void Tick(float dt, Camera cam, Func<BattleUnit, Vector3?> feet)
        {
            if (hud == null) return;
            float time = Time.unscaledTime;
            float udt = Time.unscaledDeltaTime;

            Fit();
            foreach (var c in cards) RefreshCard(c, time);
            if (cmdUnit != null && cmdBlock.gameObject.activeSelf) RefreshCommands(time);

            // bars under the enemies
            foreach (var b in bars)
            {
                var u = b.u;
                Vector3? w = u != null && !u.dead && feet != null ? feet(u) : null;
                bool show = w.HasValue && cam != null && !(u.isBoss && u == bossUnit);   // a boss shows only his long bar up top
                Vector2 local = Vector2.zero;
                if (show)
                {
                    var sp = cam.WorldToScreenPoint(w.Value);
                    show = sp.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(enemyLayer, new Vector2(sp.x, sp.y), null, out local);
                }
                if (b.rt.gameObject.activeSelf != show) b.rt.gameObject.SetActive(show);
                if (!show) continue;
                b.at = local + new Vector2(0, -14);
                float max = Mathf.Max(1f, u.maxHp);
                SetBar(b.fill, u.hp / max);
                SetBar(b.shield, u.shield / max);
                UpdateDots(u, b.dots, ref b.dotKey, 15f);
            }

            SeparateBars(udt);

            // the boss's long bar
            if (bossUnit != null && bossBar.gameObject.activeSelf)
            {
                float max = Mathf.Max(1f, bossUnit.maxHp);
                SetBar(bossFill, bossUnit.dead ? 0 : bossUnit.hp / max);
                SetBar(bossShield, bossUnit.dead ? 0 : bossUnit.shield / max);
                UpdateDots(bossUnit, bossDots, ref bossDotKey, 18f);
                bossHpText.text = Mathf.CeilToInt(Mathf.Max(0, bossUnit.hp)) + " / " + Mathf.CeilToInt(bossUnit.maxHp);
                if (bossUnit.dead) bossBar.gameObject.SetActive(false);
            }

            // timed popups
            if (popup.gameObject.activeSelf)
            {
                popupLeft -= udt;
                if (popupLeft <= 0) { popup.gameObject.SetActive(false); popupUnit = null; }
                else FillPopup();
            }
            if (descPanel.gameObject.activeSelf)
            {
                descLeft -= udt;
                if (descLeft <= 0) descPanel.gameObject.SetActive(false);
            }
        }

        /// <summary>No enemy bar covers another (27 Dec): the layout keeps them clear at rest, and when a leap or a camera
        /// shot brings two together the lower one slides down below the other, and back up afterwards.</summary>
        void SeparateBars(float udt)
        {
            barOrder.Clear();
            foreach (var b in bars) if (b.rt.gameObject.activeSelf) barOrder.Add(b);
            barOrder.Sort(HigherBarFirst);
            float wide = (EnemyBarW + 26f) * BottomScale, tall = (EnemyBarH + 10f) * BottomScale;
            for (int i = 0; i < barOrder.Count; i++)
            {
                var b = barOrder[i];
                float y = b.at.y;
                for (int j = 0; j < i; j++)
                {
                    var o = barOrder[j];
                    float oy = o.at.y - o.drop;
                    if (Mathf.Abs(o.at.x - b.at.x) < wide && y > oy - tall && y < oy + tall) y = oy - tall;
                }
                b.drop = Mathf.MoveTowards(b.drop, b.at.y - y, 600f * udt);
                b.rt.anchoredPosition = b.at + new Vector2(0, -b.drop);
            }
        }

        readonly List<EnemyBar> barOrder = new List<EnemyBar>();
        static int HigherBarFirst(EnemyBar a, EnemyBar b) { return b.at.y.CompareTo(a.at.y); }

        // ================================================================== hit testing

        public bool Blocks(Vector2 screenPos)
        {
            if (hud == null) return false;
            if (Over(orderStrip, screenPos) || Over(topRight, screenPos) || Over(bossBar, screenPos)) return true;
            if (Over(cmdBlock, screenPos) || Over(descPanel, screenPos) || Over(popup, screenPos)) return true;
            foreach (var c in cards) if (Over(c.rt, screenPos)) return true;
            return false;
        }

        static bool Over(RectTransform rt, Vector2 p)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(rt, p, null);
        }

        // ================================================================== teardown

        public void Clear()
        {
            if (hud != null) UnityEngine.Object.Destroy(hud.gameObject);
            hud = null;
            orderStrip = partyRow = cmdBlock = topRight = enemyLayer = popup = descPanel = bossBar = null;
            speedBtn = autoBtn = pauseBtn = null;
            speedLabel = null;
            cards.Clear(); bars.Clear(); cmds.Clear(); orderItems.Clear();
            acting = cmdUnit = popupUnit = bossUnit = null;
            eng = null;
            lit = null;
        }
    }
}
