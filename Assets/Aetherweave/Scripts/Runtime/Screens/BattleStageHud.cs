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

    /// <summary>The HD-2D stage battle's HUD (step 4): turn order strip (top centre), the party in arches on a
    /// carved ledge (bottom left), the action discs in a row ending in a big Ultimate (bottom right; Kyle, 29 Dec, "mix 2" with
    /// round corner buttons), speed/auto/pause (top
    /// right), a boss bar under them, and small HP bars that follow each enemy's feet. Damage numbers and skill banners
    /// live elsewhere. Everything is drawn at the old size and scaled by <see cref="TargetScale"/> (the Battle Stage
    /// Layout's HUD slider, 2 by default), each row only as far as it fits the screen. Muse's art for it goes in
    /// Resources/BattleHud (hud_*.png); any picture that isn't there yet falls back to the drawn version.</summary>
    public partial class StageHud
    {
        // ------------------------------------------------------------------ public API
        public Action<ActionKind> OnCommand;
        public Action<BattleUnit> OnUltimateTap;
        /// <summary>A command is held down: the aim shows that move until it is let go.</summary>
        public Action<ActionKind> OnPeek;
        public Action OnSpeed, OnAuto, OnPause;

        // ---------- what the bars show ----------
        // The engine works a whole turn out at once; its hits are played one by one afterwards. While a turn plays (Hold), a bar
        // shows the health he had before it and changes only as each hit, heal or shield lands on him (Landed).
        class Shown { public float hp, shield; public bool dead, seen; }
        readonly Dictionary<BattleUnit, Shown> shown = new Dictionary<BattleUnit, Shown>();
        bool hold;
        public bool Hold
        {
            get { return hold; }
            set
            {
                hold = value;
                foreach (var kv in shown) { kv.Value.seen = false; if (!hold) Match(kv.Key, kv.Value); }
            }
        }
        static void Match(BattleUnit u, Shown s) { s.hp = u.hp; s.shield = u.shield; s.dead = u.dead; }
        Shown Of(BattleUnit u)
        {
            Shown s;
            if (!shown.TryGetValue(u, out s)) { s = new Shown(); shown[u] = s; Match(u, s); }
            else if (!hold) Match(u, s);
            return s;
        }
        /// <summary>Whether he has fallen as far as the player has seen.</summary>
        public bool Down(BattleUnit u) { return u != null && Of(u).dead; }
        /// <summary>One event of the turn has just been played: the bar of whoever it happened to follows.</summary>
        public void Landed(BattleEvent e)
        {
            if (e == null || e.target == null) return;
            var s = Of(e.target);
            s.seen = true;
            switch (e.type)
            {
                case BattleEventType.Damage: case BattleEventType.Heal: case BattleEventType.Shield: s.hp = e.hpNow; s.shield = e.shieldNow; break;
                case BattleEventType.Death: s.hp = 0; s.shield = 0; s.dead = true; break;
                case BattleEventType.Revive: s.hp = e.hpNow; s.shield = e.shieldNow; s.dead = false; break;
                case BattleEventType.Trait: if (!e.deadNow && e.hpNow > s.hp) s.hp = e.hpNow; break;   // held on at 1 HP
            }
        }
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
        const float PartyMaxW = 540f, CardMaxW = 118f, CardGap = 8f;
        // the four discs, in enum order as built (Attack, Skill, Ultimate, Guard): size, and the middle from the block's bottom right
        static readonly float[] DiscSizes = { 160f, 160f, 225f, 132f };
        static readonly Vector2[] DiscAt = { new Vector2(-648f, 150f), new Vector2(-426f, 150f), new Vector2(-152f, 192f), new Vector2(-862f, 133f) };
        const float CmdBase = 0.5f, CmdW = 960f, CmdH = 362f;
        const float TopBtn = 82f, TopGap = 9f;
        /// <summary>The top corners are drawn this much larger (Kyle, 27 Dec: buttons big enough for a phone; 109 units is 7 mm).</summary>
        public const float TopZoom = 1.4f;
        const float TopSide = 588f;   // the room kept for each corner: the stage tablet on the left is the wider one
        const float NowSize = 104f, NextSize = 72f, OrderGap = 10f;
        const float EnemyBarW = 150f, EnemyBarH = 18f;
        const float BossBarW = 560f;

        static readonly Color EnemyRed = new Color32(222, 72, 58, 255);
        static readonly Color HeroTeal = new Color32(70, 200, 186, 255);
        static readonly Color HpGreen = new Color32(74, 214, 120, 255);
        static readonly Color HpBack = new Color(0.05f, 0.04f, 0.035f, 0.92f);
        static readonly Color ShieldBlue = new Color(0.72f, 0.88f, 1f, 0.75f);
        static readonly Color EnergyBlue = new Color32(110, 200, 255, 255);
        static readonly Color EnergyGold = new Color32(255, 200, 64, 255);
        static readonly Color InkPanel = new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.86f);

        readonly RectTransform root;
        RectTransform hud, orderStrip, partyRow, cmdBlock, topRight, enemyLayer, descPanel, bossBar;
        Text descText, speedLabel, bossName, bossHpText;
        Image bossFill, bossShield, bossMark, bossGhost, bossEdge, bossEnergy;
        RectTransform bossDots;   // the boss's effects, under his long bar (his small bars are hidden; owner, 23 Dec: "Top bar only")
        string bossDotKey = "";
        float bossScale = 3f;
        Button speedBtn, autoBtn, pauseBtn;
        int autoMode; RectTransform autoKeep;
        /// <summary>Whose Ultimate the player asked for while Auto is saving them.</summary>
        public BattleUnit asked;
        float descLeft;
        BattleUnit acting, cmdUnit, bossUnit;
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
            public Image trailFill, flash, rim, ko, star;
            public Text hpText;
            public int hpShown = -1;
            public float trail = 1f, lastHp = -1f, hit, shake;
        }

        // the party bar: a bust in an arch per hero, on one carved gold ledge that holds their health and energy (Kyle, 29 Dec)
        const float WinW = 90f, WinH = 80f, WinGap = 10f, BarPad = 14f, LedgeH = 56f, Tuck = 14f;   // Tuck: how far an arch goes down behind the ledge
        RectTransform partyFrame, partySun;

        class EnemyBar
        {
            public BattleUnit u;
            public RectTransform rt;
            public Image fill, shield, ghost, arrow, energy;   // energy: a Threadbound's way to his Ultimate
            public RectTransform dots;
            public string dotKey = "";
            public Text name;
            public CanvasGroup group;
            public Vector2 at;      // under his feet, this frame
            public float drop;      // pushed down this far to clear another bar
            public float tall = 20f; // how far down it reaches now: its name and his statuses
        }

        class Cmd
        {
            public ActionKind kind;
            public Button btn;
            public Text label, sub, moveName;
            public Image lockIcon, glow, disc, rim, icon, charge;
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
            float trW = TopBtn * 3 + TopGap * 2;
            UI.Place(topRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Margin, -10), new Vector2(trW, TopBtn));
            speedBtn = TopButton("1x", 0, () => { if (OnSpeed != null) OnSpeed(); });
            speedLabel = speedBtn.GetComponentInChildren<Text>(true);
            autoBtn = TopButton("Auto", 1, () => { if (OnAuto != null) OnAuto(); });
            TutorialCoach.Mark("battle_auto", autoBtn);
            pauseBtn = TopButton("", 2, () => { if (OnPause != null) OnPause(); });
            for (int i = -1; i <= 1; i += 2)
            {
                var bar = UI.Image(pauseBtn.transform, UI.Parchment, UI.White, "Bar"); bar.raycastTarget = false;
                UI.Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(i * 8f, 0), new Vector2(8, 28));
            }
            autoKeep = UI.Node("Keep", autoBtn.transform); UI.Place(autoKeep, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 21), new Vector2(50, 26));
            var ks = UI.Image(autoKeep, Color.white, Art("hud_icon_ultimate") ?? UI.Star, "Sun"); ks.raycastTarget = false; ks.preserveAspect = true; UI.Place(ks.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(28, 28));
            for (int i = 0; i < 2; i++) { var kb = UI.Image(autoKeep, new Color32(120, 30, 20, 255), UI.White, "Wait"); kb.raycastTarget = false; UI.Place(kb.rectTransform, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-13 + i * 7, 0), new Vector2(4, 15)); }
            SetAuto(autoMode);

            // ---- top right, under the buttons: boss bar (hidden until a boss is on the field)
            bossBar = UI.Node("BossBar", hud);
            UI.Place(bossBar, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Margin, -10 - TopBtn - 6), new Vector2(BossBarW, 76));
            var bTab = UI.Image(bossBar, InkPanel, UI.RoundedSmall, "Tablet");
            UI.Fill(bTab.rectTransform);
            UI.Trim(bTab, new Color32(150, 46, 40, 255));
            bossName = UI.Text(bossBar, "", 27, UI.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Place(bossName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -8), new Vector2(BossBarW - 350, 38)); bossName.resizeTextForBestFit = true; bossName.resizeTextMinSize = 14; bossName.resizeTextMaxSize = bossName.fontSize; bossName.verticalOverflow = VerticalWrapMode.Truncate;
            bossHpText = UI.Text(bossBar, "", 20, UI.Ink, TextAnchor.MiddleRight); bossHpText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UI.Place(bossHpText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -8), new Vector2(150, 32));
            var bBack = FlatBack(bossBar, "Back");   // thin-edged like the team's bars: his panel has the carved border
            UI.Place(bBack.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(BossBarW - 36, 20));
            var bIn = UI.Node("Inside", bBack.transform); UI.Fill(bIn, 2f, 2f, 2f, 2f); bossGhost = BarIn(bIn, Color.white, "Ghost"); bossGhost.raycastTarget = false; bossGhost.enabled = false;   // behind the red
            bossFill = BarIn(bIn, EnemyRed, "Fill");
            bossEdge = UI.Image(bossBar, Color.white, Pic(PicWeak), "Edge"); bossEdge.raycastTarget = false; bossEdge.preserveAspect = true; UI.Place(bossEdge.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(200, -26), new Vector2(34, 34)); bossEdge.gameObject.SetActive(false);
            bossShield = BarIn(bIn, ShieldBlue, "Shield"); var over = UI.Node("Over", bBack.transform); UI.Fill(over, 2f, 0f, 2f, 0f);
            bossMark = UI.Image(over, UI.GoldBright, UI.White, "WinMark");
            bossMark.gameObject.SetActive(false);
            bossEnergy = EnergyLine(bossBar, 6f); UI.Place(bossEnergy.transform.parent.parent as RectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(BossBarW - 36, 6));
            bossDots = UI.Node("Effects", bossBar);
            UI.Place(bossDots, new Vector2(0, 0), new Vector2(0, 1), new Vector2(16, -5), new Vector2(BossBarW - 32, 42));
            BuildFlames();
            bossBar.gameObject.SetActive(false);

            // ---- bottom left: party cards
            partyRow = UI.Node("Party", hud);
            UI.Place(partyRow, new Vector2(0, 0), new Vector2(0, 0), new Vector2(Margin, Margin), new Vector2(PartyMaxW, 190));

            // ---- bottom right: Guard, Attack, Skill and a big Ultimate in one row (Kyle, 29 Dec: Guard at the left end)
            cmdBlock = UI.Node("Commands", hud);
            cmdW = CmdW; cmdH = CmdH;
            UI.Place(cmdBlock, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-Margin, Margin), new Vector2(cmdW, cmdH));
            var kinds = new[] { ActionKind.Attack, ActionKind.Skill, ActionKind.Ultimate, ActionKind.Defend };
            string[] labels = { "Attack", "Skill", "Ultimate", "Guard" };   // owner, 23 Dec: "Guard" (matches its description)
            for (int i = 0; i < 4; i++) AddCmd(kinds[i], labels[i], DiscAt[i], DiscSizes[i]);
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
        }

        Button TopButton(string label, int i, Action a)
        {
            // round, with a gold ring (Kyle, 29 Dec)
            var img = UI.Image(topRight, Color.white, UI.Circle, "Top" + i);
            img.raycastTarget = true;
            UI.Place(img.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(i * (TopBtn + TopGap), 0), new Vector2(TopBtn, TopBtn));
            img.gameObject.AddComponent<UIGradient>();
            var edge = UI.Image(img.transform, new Color32(34, 21, 11, 255), UI.Ring, "Edge"); edge.raycastTarget = false;
            UI.Fill(edge.rectTransform, -2, -2, -2, -2);
            var ring = UI.Image(img.transform, UI.Gold, UI.Ring, "Ring"); ring.raycastTarget = false;
            UI.Fill(ring.rectTransform);
            var ring2 = UI.Image(img.transform, new Color32(150, 104, 40, 255), UI.Ring, "Ring2"); ring2.raycastTarget = false;
            UI.Fill(ring2.rectTransform, 2, 2, 2, 2);
            var t = UI.Text(img.transform, label, 25, UI.Parchment, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Fill(t.rectTransform, 9, 6, 9, 6);
            t.raycastTarget = false;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = 25; t.verticalOverflow = VerticalWrapMode.Truncate;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(() => { AudioManager.I.Sfx("click"); if (a != null) a(); });
            img.gameObject.AddComponent<PressScale>();
            UI.SetStyle(b, BtnStyle.Dark);
            return b;
        }

        /// <summary>A bar fill inside a bar back: anchored left, its width set by anchorMax.x.</summary>
        static Image BarFill(RectTransform back, Color c, string name, bool flat = false)
        {
            var f = UI.Image(back, c, flat ? UI.White : UI.Pill, name);
            var rt = f.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 1);
            rt.offsetMin = new Vector2(2, 2); rt.offsetMax = new Vector2(-2, -2);
            if (flat) { f.raycastTarget = false; var g = f.gameObject.AddComponent<UIGradient>(); g.top = Color.white; g.bottom = new Color(0.72f, 0.72f, 0.72f, 1f); }
            else f.type = Image.Type.Sliced;
            return f;
        }

        /// <summary>The carved gold frame around a health bar, on top of everything inside it; returns the space inside (Kyle, 1 Jan: the colours
        /// used to be tablets of their own, ends and all, lying over the frame). The frame's opening is pointed, 8 in from each end.</summary>
        static RectTransform BarInside(Image back, float h)
        {
            var area = UI.Node("Inside", back.transform); float y = h * 0.19f; UI.Fill(area, 8f, y, 8f, y);
            var rim = UI.Trim(back, UI.Gold); if (rim != null) { rim.raycastTarget = false; rim.transform.SetAsLastSibling(); }
            return area;
        }
        static Image BarIn(RectTransform area, Color c, string name) { var f = BarFill(area, c, name, true); f.rectTransform.offsetMin = f.rectTransform.offsetMax = Vector2.zero; return f; }

        /// <summary>A plain dark bar with a thin bronze edge: the party's small bars (the carved bar's stepped ends ate a third of them).</summary>
        static Image FlatBack(RectTransform parent, string name)
        {
            var b = UI.Image(parent, HpBack, UI.White, name); b.raycastTarget = false;
            var o = b.gameObject.AddComponent<Outline>(); o.effectColor = new Color32(150, 108, 48, 255); o.effectDistance = new Vector2(1, -1);
            return b;
        }

        /// <summary>A Threadbound's thin energy line, and how it fills: violet on the way, gold and pulsing when his Ultimate is next.
        /// It is colour > Inside > EnergyBack: the one to place or hide is the back, two up.</summary>
        static Image EnergyLine(RectTransform parent, float h)
        {
            var back = UI.Image(parent, HpBack, UI.White, "EnergyBack"); back.raycastTarget = false;
            var area = UI.Node("Inside", back.transform); UI.Fill(area, 1f, 1f, 1f, 1f); return BarIn(area, EnergyViolet, "Energy");
        }
        static readonly Color EnergyViolet = new Color32(176, 120, 255, 255);
        static void Charge(Image line, BattleUnit u, float time)
        {
            float k = u.ultCost > 0f ? Mathf.Clamp01(u.energy / u.ultCost) : 0f; SetBar(line, k); bool full = k >= 0.999f && u.ultSealed <= 0;
            line.color = full ? Color.Lerp(EnergyGold, Color.white, 0.25f + 0.25f * Mathf.Sin(time * 7f)) : u.ultSealed > 0 ? new Color(0.45f, 0.4f, 0.5f, 1f) : EnergyViolet;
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
        void AddCmd(ActionKind k, string label, Vector2 at, float size)
        {
            var c = new Cmd { kind = k, size = size };
            int idx = (int)k;
            var cell = UI.Node(label, cmdBlock);
            float whole = size * 1.3f + 6;
            UI.Place(cell, new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(at.x, at.y - whole / 2 - 40), new Vector2(whole, whole + 40));

            c.glow = UI.Image(cell, new Color(1f, 0.82f, 0.35f, 0f), UI.Soft, "Glow");
            UI.Place(c.glow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -whole / 2), new Vector2(size * 2.1f, size * 2.1f));
            c.glow.raycastTarget = false;
            c.glow.gameObject.SetActive(false);

            if (k == ActionKind.Ultimate)
            {
                // the charge runs round the edge of the disc
                var back = UI.Image(cell, new Color(0.1f, 0.07f, 0.045f, 0.9f), UI.Circle, "ChargeBack"); back.raycastTarget = false;
                UI.Place(back.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -whole / 2), new Vector2(whole + 34, whole + 34));
                c.charge = UI.Image(cell, UI.GoldBright, UI.Circle, "Charge"); c.charge.raycastTarget = false;
                UI.Place(c.charge.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -whole / 2), new Vector2(whole + 30, whole + 30));
                c.charge.type = Image.Type.Filled; c.charge.fillMethod = Image.FillMethod.Radial360; c.charge.fillOrigin = 2; c.charge.fillClockwise = true; c.charge.fillAmount = 0;
            }

            var face = Art("hud_disc_" + Slug(k));
            c.disc = UI.Image(cell, Color.white, face != null ? face : UI.Circle, "Disc");
            c.discRt = c.disc.rectTransform;
            UI.Place(c.discRt, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -whole / 2), new Vector2(size, size));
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
            c.btn.transition = Selectable.Transition.None;   // RefreshCommands darkens what can't be used
            c.btn.onClick.AddListener(() => { HideDesc(); if (OnCommand != null) OnCommand(k); });
            TutorialCoach.Mark("battle_" + (k == ActionKind.Attack ? "attack" : k == ActionKind.Skill ? "skill" : k == ActionKind.Ultimate ? "ult" : "defend"), c.btn);
            c.disc.gameObject.AddComponent<PressScale>();
            var hold = c.disc.gameObject.AddComponent<StageHudHold>();
            hold.onHold = () => { ShowDesc(Describe(k)); if (OnPeek != null) OnPeek(k); };   // and what it would do to them
            hold.onRelease = () => { descLeft = Mathf.Min(descLeft, 0.6f); if (OnPeek != null) OnPeek(ActionKind.Attack); };

            // the name stands under the disc on its own, with a dark edge (no plate: Kyle's pick, 29 Dec)
            c.label = UI.Text(cell, label, 34, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(c.label.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(Mathf.Max(whole, 230f), 42));
            c.label.raycastTarget = false;
            var lo = c.label.gameObject.AddComponent<Outline>(); lo.effectColor = new Color(0.06f, 0.035f, 0.02f, 0.95f); lo.effectDistance = new Vector2(2.5f, -2.5f);
            if (k == ActionKind.Skill || k == ActionKind.Ultimate)
            {
                c.moveName = UI.Text(cell, "", 30, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold); c.moveName.raycastTarget = false; c.moveName.resizeTextForBestFit = true; c.moveName.resizeTextMinSize = 20; c.moveName.resizeTextMaxSize = 30; c.moveName.verticalOverflow = VerticalWrapMode.Truncate;
                UI.Place(c.moveName.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, 4), new Vector2(k == ActionKind.Ultimate ? 300f : 222f, 36));
                var mo = c.moveName.gameObject.AddComponent<Outline>(); mo.effectColor = new Color(0.06f, 0.035f, 0.02f, 0.95f); mo.effectDistance = new Vector2(2.5f, -2.5f);
            }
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
            float sb = Mathf.Min(s, (W - Margin * 3f) / (PartyMaxW + CmdW * CmdBase));
            // top: the turn order is centred; Back + wave on the left, the three buttons on the right
            // measured for a full row, however few are left to act: the faces grew as the turn went on (Kyle, 29 Dec)
            float half = OrderWidth(OrderMost()) * 0.5f;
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
            bossBar.anchoredPosition = new Vector2(-Margin, -10 - TopBtn * sc - 6);

            partyRow.localScale = vb;
            var cb = cmdBlock.localScale.x;
            float cs = sb * CmdBase;
            if (Mathf.Abs(cb - cs) > 0.0001f) { cmdBlock.localScale = new Vector3(cs, cs, 1f); cmdBlock.anchoredPosition = new Vector2(-Margin, Margin + 24f * cs); }   // room for the moves' names under it
            float ds = Mathf.Min(sb, 1.6f);
            descPanel.localScale = new Vector3(ds, ds, 1f);
            descPanel.anchoredPosition = new Vector2(-Margin, Margin + cmdH * cs + 12);
            foreach (var b in bars) if (b.rt != null) b.rt.localScale = vb;
            BottomHeight = Margin + Mathf.Max(LedgeH + WinH + 24f, CmdH * CmdBase) * sb;
        }

        // ================================================================== top right

        public void SetSpeed(float s)
        {
            Build();
            if (speedLabel != null) speedLabel.text = s.ToString("0.#") + "x";
            if (speedBtn != null) UI.SetStyle(speedBtn, s > 1.01f ? BtnStyle.ChipOn : BtnStyle.Dark);
        }

        /// <summary>0: you play. 1: Auto. 2: Auto that saves Ultimates (a tap on a glowing portrait uses his).</summary>
        public void SetAuto(int mode)
        {
            autoMode = mode; if (mode != 2) asked = null;
            Build();
            if (autoBtn == null) return;
            UI.SetStyle(autoBtn, mode > 0 ? BtnStyle.Gold : BtnStyle.Dark);
            autoKeep.gameObject.SetActive(mode == 2);
            var t = autoBtn.GetComponentInChildren<Text>(true); if (t != null) UI.Fill(t.rectTransform, 9, 6, 9, mode == 2 ? 28 : 6);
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
            float wide = BarPad * 2 + n * w + (n - 1) * WinGap;
            // the sun behind whoever acts
            if (partySun != null) UnityEngine.Object.Destroy(partySun.gameObject);
            var sun = UI.Image(partyRow, UI.SunMedallion != null ? Color.white : new Color(1f, 0.82f, 0.35f, 0.7f), UI.SunMedallion != null ? UI.SunMedallion : UI.Soft, "Sun");
            sun.raycastTarget = false; sun.preserveAspect = true;
            partySun = sun.rectTransform;
            UI.Place(partySun, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(WinW * 1.72f, WinW * 1.72f));
            partySun.gameObject.SetActive(false);
            // the ledge, drawn at half size so its carving stays slim
            partyFrame = UI.Node("Ledge", partyRow);
            UI.Place(partyFrame, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(wide, LedgeH));
            var fr = UI.Image(partyFrame, new Color32(32, 23, 16, 255), UI.RoundedSmall, "Stone");
            fr.raycastTarget = false;
            UI.Place(fr.rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(wide * 2f, LedgeH * 2f));
            fr.rectTransform.localScale = new Vector3(0.5f, 0.5f, 1f);
            UI.Trim(fr, Color.white);
            for (int i = 0; i < n; i++)
            {
                var u = heroes[i];
                if (u == null) continue;
                cards.Add(MakeCard(u, BarPad + i * (w + WinGap), w));
            }
            partyFrame.SetAsLastSibling();   // the arches stand behind the ledge
            SetActing(acting);
        }

        /// <summary>One hero of the party: his right-facing bust (Resources/Sides/&lt;id&gt;_bust_r, else his battle art) in an
        /// arch; on the ledge under it his health with its number (green, amber, red, with a trail that drains after a hit) and
        /// his energy. Tap: his pop-up (or his ultimate when it's ready on his turn).</summary>
        Card MakeCard(BattleUnit u, float x, float w)
        {
            var c = new Card { u = u };
            float h = WinH + Tuck;
            c.rt = UI.Node("Card_" + u.name, partyRow);
            UI.Place(c.rt, Vector2.zero, Vector2.zero, new Vector2(x, LedgeH - Tuck), new Vector2(w, h));
            c.group = c.rt.gameObject.AddComponent<CanvasGroup>();

            c.glow = UI.Image(c.rt, new Color(1f, 0.82f, 0.35f, 0f), UI.Soft, "UltGlow");
            UI.Place(c.glow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -WinH * 0.5f), new Vector2(w * 1.6f, WinH * 1.6f));
            c.glow.raycastTarget = false;
            c.glow.gameObject.SetActive(false);

            // the window: his element's colour behind the bust
            var ec = ElementInfo.Color(u.element);
            c.tablet = UI.Image(c.rt, new Color(ec.r * 0.36f, ec.g * 0.36f, ec.b * 0.36f, 1f), Art("hud_arch") != null ? Art("hud_arch") : UI.White, "Window");
            c.tablet.raycastTarget = true;
            var wrt = c.tablet.rectTransform;
            UI.Place(wrt, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(w, h));
            c.tablet.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Sprite bust = u.hero != null ? Resources.Load<Sprite>("Sides/" + u.hero.id + "_bust_r") : null;
            var art = UI.Image(wrt, u.Tint, bust != null ? bust : u.Art, "Bust");
            art.raycastTarget = false; art.preserveAspect = true;
            var art2 = art.sprite;
            var art_rt = art.rectTransform;
            if (bust != null)
            {
                var fr = SideArt.HeadFrame(u.hero.id, bust.rect.size, w, WinH, 0f);
                art_rt.anchorMin = art_rt.anchorMax = art_rt.pivot = new Vector2(0, 1);
                art_rt.sizeDelta = fr.size;
                art_rt.anchoredPosition = new Vector2(fr.x, -fr.y - 7f);   // his ears stay under the arch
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

            // the arch's own rim (bright gold on his turn), and his element at its top
            var rimArt = Art("hud_arch_rim");
            c.rim = UI.Image(c.rt, rimArt != null ? Color.white : Color.clear, rimArt, "Rim");
            c.rim.raycastTarget = false;
            UI.Place(c.rim.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(w, h));
            var el = UI.ElementIcon(c.rt, u.element, 26);
            el.raycastTarget = false;
            UI.Place(el.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -1), new Vector2(26, 26));

            c.dots = UI.Node("Effects", c.rt);
            UI.Place(c.dots, Vector2.zero, Vector2.zero, new Vector2(-2, Tuck + 1), new Vector2(w, 25));   // on his chest, clear of his face

            c.star = UI.Image(c.rt, Color.white, Pic(PicStar), "Ready"); c.star.raycastTarget = false;
            UI.Place(c.star.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-9, -9), new Vector2(42, 42));
            c.star.gameObject.SetActive(false);

            // on the ledge: health (a trail of what the last hit took, draining, under the colour), its number, and energy
            var hpBack = FlatBack(partyFrame, "HpBack");
            UI.Place(hpBack.rectTransform, Vector2.zero, Vector2.zero, new Vector2(x, 24), new Vector2(w, 20));
            c.trailFill = BarFill(hpBack.rectTransform, new Color32(255, 236, 200, 255), "Trail", true);
            c.hpFill = BarFill(hpBack.rectTransform, HpGreen, "Hp", true);
            c.shieldFill = BarFill(hpBack.rectTransform, ShieldBlue, "Shield", true);
            c.hpText = UI.Text(hpBack.transform, "", 28, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);   // drawn at half size, so it is sharp
            c.hpText.raycastTarget = false;
            UI.Place(c.hpText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w * 2f, 40));
            c.hpText.rectTransform.localScale = new Vector3(0.5f, 0.5f, 1f);
            var ho = c.hpText.gameObject.AddComponent<Outline>(); ho.effectColor = new Color(0, 0, 0, 0.9f); ho.effectDistance = new Vector2(2, -2);
            var enBack = FlatBack(partyFrame, "EnergyBack");
            UI.Place(enBack.rectTransform, Vector2.zero, Vector2.zero, new Vector2(x + 4, 12), new Vector2(w - 8, 10));
            c.energyFill = BarFill(enBack.rectTransform, EnergyBlue, "Energy", true);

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
            if (canUlt || autoMode == 2 && UltReady(u)) { if (OnUltimateTap != null) OnUltimateTap(u); return; }
            OpenCard(u);
        }

        public void SetActing(BattleUnit u)
        {
            acting = u;
        }

        void RefreshCard(Card c, float time)
        {
            var u = c.u;
            if (u == null || c.rt == null) return;
            var v = Of(u);
            float dt = Time.unscaledDeltaTime;
            float max = Mathf.Max(1f, u.maxHp);
            float hp = v.dead ? 0f : v.hp / max;
            // a hit: flash red, a quick shake, and the trail holds the old health then drains down to it
            if (c.lastHp >= 0f && hp < c.lastHp - 0.001f) { c.hit = 1f; c.shake = 1f; }
            if (hp > c.trail) c.trail = hp;
            c.lastHp = hp;
            c.hit = Mathf.MoveTowards(c.hit, 0f, dt * 3f);
            if (c.hit <= 0.5f) c.trail = Mathf.MoveTowards(c.trail, hp, dt * 0.6f);
            SetBar(c.hpFill, hp);
            SetBar(c.trailFill, c.trail);
            SetBar(c.shieldFill, v.dead ? 0 : v.shield / max);
            c.hpFill.color = hp > 0.5f ? HpGreen : hp > 0.25f ? (Color)new Color32(240, 180, 60, 255) : (Color)new Color32(230, 70, 60, 255);
            if (c.flash != null) c.flash.color = new Color(1f, 0.15f, 0.1f, 0.45f * c.hit);
            c.shake = Mathf.MoveTowards(c.shake, 0f, dt * 4f);
            float sx = Mathf.Sin(time * 60f) * 4f * c.shake;

            float ult = u.ultCost > 0 ? u.energy / u.ultCost : 0;
            SetBar(c.energyFill, v.dead ? 0 : ult);
            int hpNow = v.dead ? 0 : Mathf.CeilToInt(Mathf.Max(0, v.hp));
            if (hpNow != c.hpShown) { c.hpShown = hpNow; c.hpText.text = hpNow.ToString("N0"); }

            // lifted on his turn
            bool now = u == acting && !v.dead;
            float target = now ? 10f : 0f;
            c.raise = Mathf.MoveTowards(c.raise, target, dt * 80f);
            var p = c.rt.anchoredPosition; p.y = LedgeH - Tuck + c.raise; c.rt.anchoredPosition = p;
            if (now && partySun != null) partySun.anchoredPosition = new Vector2(p.x + c.rt.sizeDelta.x * 0.5f, LedgeH + WinH * 0.5f + c.raise);
            if (c.tablet != null) { var tp = c.tablet.rectTransform.anchoredPosition; tp.x = sx; c.tablet.rectTransform.anchoredPosition = tp; }

            // knocked out: grey with KO
            c.group.alpha = v.dead ? 0.7f : 1f;
            if (c.art != null) c.art.color = v.dead ? new Color(0.32f, 0.32f, 0.32f, 1f) : u.Tint;
            if (c.ko != null && c.ko.gameObject.activeSelf != v.dead) c.ko.gameObject.SetActive(v.dead);

            // a full ultimate: the gauge pulses gold, a soft glow behind the window
            bool ready = UltReady(u);
            if (c.glow.gameObject.activeSelf != ready) c.glow.gameObject.SetActive(ready);
            if (c.star.gameObject.activeSelf != ready) c.star.gameObject.SetActive(ready);
            if (ready) { float tw = (u == asked ? 1.3f : 1f) + 0.12f * Mathf.Sin(time * 4f); c.star.rectTransform.localScale = new Vector3(tw, tw, 1f); c.star.rectTransform.localRotation = Quaternion.Euler(0, 0, u == asked ? time * 90f : 8f * Mathf.Sin(time * 1.5f)); }
            var bronze = new Color(0.72f, 0.62f, 0.52f, 1f);
            if (ready)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(time * 5f);
                c.glow.color = new Color(1f, 0.82f, 0.35f, 0.3f + 0.4f * pulse);
                if (c.energyFill != null) c.energyFill.color = Color.Lerp(EnergyGold, Color.white, pulse * 0.5f);
                if (c.rim.sprite != null) c.rim.color = Color.Lerp(bronze, Color.white, now ? 1f : pulse);
            }
            else
            {
                if (c.energyFill != null) c.energyFill.color = EnergyBlue;
                if (c.rim.sprite != null) c.rim.color = now ? Color.white : bronze;
            }

            if (!hold || v.seen) UpdateMarks(u, c.dots, ref c.dotKey, 24f, 2);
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
            bool kit = bossUnit != null && bossUnit.Kit; bossEnergy.transform.parent.parent.gameObject.SetActive(kit); if (flames != null) foreach (var f in flames) f.gameObject.SetActive(!kit);   // a Threadbound leader charges an Ultimate instead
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
            var inside = BarInside(back, EnemyBarH);
            b.ghost = BarIn(inside, Color.white, "Ghost"); b.ghost.raycastTarget = false; b.ghost.enabled = false;   // behind the red
            b.fill = BarIn(inside, EnemyRed, "Hp");
            b.shield = BarIn(inside, ShieldBlue, "Shield");
            if (u.Kit) { b.energy = EnergyLine(b.rt, 5f); UI.Place(b.energy.transform.parent.parent as RectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -EnemyBarH - 1), new Vector2(w - 14, 6)); }
            var el = UI.ElementIcon(b.rt, u.element, 22);
            el.raycastTarget = false;
            UI.Place(el.rectTransform, new Vector2(0, 1), new Vector2(1, 0.5f), new Vector2(-4, -EnemyBarH / 2), new Vector2(22, 22));
            b.arrow = UI.Image(b.rt, Color.white, Pic(PicWeak), "Edge"); b.arrow.raycastTarget = false; b.arrow.preserveAspect = true;
            UI.Place(b.arrow.rectTransform, new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(3, -EnemyBarH / 2), new Vector2(26, 26));
            b.arrow.gameObject.SetActive(false);
            b.dots = UI.Node("Effects", b.rt);
            UI.Place(b.dots, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -EnemyBarH - 3), new Vector2(w, 25));
            b.name = UI.Text(b.rt, u.Shadow ? u.hero.ShortName : u.name, 30, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);   // drawn at half size, so it is sharp
            b.name.raycastTarget = false;
            b.name.resizeTextForBestFit = true; b.name.resizeTextMinSize = 20; b.name.resizeTextMaxSize = 30; b.name.verticalOverflow = VerticalWrapMode.Truncate;
            b.name.rectTransform.localScale = new Vector3(0.5f, 0.5f, 1f);
            var no = b.name.gameObject.AddComponent<Outline>(); no.effectColor = new Color(0, 0, 0, 0.9f); no.effectDistance = new Vector2(2, -2);
            b.rt.gameObject.SetActive(false);
            return b;
        }

        // ================================================================== turn order

        /// <summary>As many faces as fit between the corners at a size worth looking at (six on a 16:9 screen, up to ten on a long phone).</summary>
        static int OrderMost()
        {
            float room = (Mathf.Max(ScreenFit.Width, 1920f) * 0.5f - Margin - 16f - TopSide) * 2f / 1.1f;
            return Mathf.Clamp(Mathf.FloorToInt((room - 56f - NowSize) / (NextSize + OrderGap)) + 1, 5, 10);
        }

        /// <summary>The strip's width with n faces and the next round's divider.</summary>
        public static float OrderWidth(int n) { return NowSize + (n - 1) * (NextSize + OrderGap) + 16f + OrderGap + 40f; }

        public void SetTurnOrder(List<BattleUnit> order, int nextRoundAt)
        {
            Build();
            foreach (var t in orderItems) if (t != null) UnityEngine.Object.Destroy(t.gameObject);
            orderItems.Clear();
            if (order == null || order.Count == 0) return;
            int n = Mathf.Min(order.Count, OrderMost());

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

            var back = UI.Image(orderStrip, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.9f), UI.RoundedSmall, "Back");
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

            bool warned = false;   // a boss's big attack is on his next turn
            for (int i = 0; i < n; i++)
            {
                var u = order[i];
                if (u == null) continue;
                float s = i == 0 ? NowSize : NextSize;
                var item = UI.Node("T" + i, orderStrip);
                UI.Place(item, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(left + xs[i], -NowSize / 2), new Vector2(s, s));
                orderItems.Add(item);

                if (i == 0 && UI.SunMedallion != null)
                {
                    var sun = UI.Image(item, Color.white, UI.SunMedallion, "Sun"); sun.raycastTarget = false; sun.preserveAspect = true;
                    UI.Fill(sun.rectTransform, -16, -16, -16, -16);   // the sun marks whose turn it is
                }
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

                if (!warned && BigNext(u))
                {
                    warned = true; if (rim != null) rim.color = new Color32(255, 110, 70, 255);
                    var fl = UI.Image(item, Color.white, Pic(PicRage), "BigAttack"); fl.raycastTarget = false; fl.preserveAspect = true;
                    UI.Place(fl.rectTransform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-6, 16), new Vector2(s * 0.72f, s * 0.72f));
                }

                var hit = UI.Image(item, new Color(0, 0, 0, 0), null, "Hit");
                UI.Fill(hit.rectTransform, -4, -4, -4, -4);
                var uu = u;
                UI.Click(hit, () => OpenCard(uu));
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
            foreach (var c in cmds) if (c.moveName != null) c.moveName.text = u.hero == null ? "" : c.kind == ActionKind.Skill ? (u.hero.skill != null ? u.hero.skill.name : "") : u.hero.ultimate != null ? u.hero.ultimate.name : "";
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
            c.label.color = on ? UI.GoldBright : c.ready ? UI.GoldLight : UI.Ink;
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
                // what can't be used now is dark but solid (it used to turn see-through and vanish against the ground)
                c.disc.color = can ? Color.white : new Color(0.42f, 0.4f, 0.38f, 1f);
                c.rim.color = can ? Color.white : new Color(0.66f, 0.62f, 0.56f, 1f);
                if (c.charge != null) c.charge.fillAmount = u.ultCost > 0 ? Mathf.Clamp01(u.energy / u.ultCost) : 0f;
                bool sealedNow = false;
                string sub = "";
                int subSize = 38;
                switch (c.kind)
                {
                    case ActionKind.Skill:
                        sealedNow = u.sealLeft > 0;
                        if (sealedNow) sub = u.sealLeft.ToString();
                        else if (u.cooldown > 0) { sub = u.cooldown + (u.cooldown == 1 ? " turn" : " turns"); subSize = 38; }
                        break;
                    case ActionKind.Ultimate:
                        sealedNow = u.ultSealed > 0;
                        int pct = u.ultCost > 0 ? Mathf.Clamp(Mathf.FloorToInt(u.energy / u.ultCost * 100f), 0, 100) : 0;
                        if (sealedNow) sub = u.ultSealed.ToString();
                        else if (pct < 100) { sub = pct + "%"; subSize = 50; }
                        break;
                }
                if (c.sub.text != sub) c.sub.text = sub;
                c.sub.fontSize = subSize;
                // the mark fades back while a number sits on it
                float ia = string.IsNullOrEmpty(sub) ? 1f : 0.3f;
                var ic = c.icon.color; if (Mathf.Abs(ic.a - ia) > 0.001f) { ic.a = ia; c.icon.color = ic; }
                if (c.lockIcon.gameObject.activeSelf != sealedNow) c.lockIcon.gameObject.SetActive(sealedNow);

                bool ready = c.kind == ActionKind.Ultimate && can;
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

        static string Hex(Color c) { return "#" + ColorUtility.ToHtmlStringRGB(c); }

        // ================================================================== per frame

        public void Tick(float dt, Camera cam, Func<BattleUnit, Vector3?> feet)
        {
            if (hud == null) return;
            float time = Time.unscaledTime;
            float udt = Time.unscaledDeltaTime;

            Fit();
            foreach (var c in cards) RefreshCard(c, time);
            if (partySun != null)
            {
                bool lit = acting != null && !acting.dead && cards.Exists(c => c.u == acting);
                if (partySun.gameObject.activeSelf != lit) partySun.gameObject.SetActive(lit);
            }
            if (cmdUnit != null && cmdBlock.gameObject.activeSelf) RefreshCommands(time);

            // bars under the enemies
            foreach (var b in bars)
            {
                var u = b.u;
                Vector3? w = u != null && !Of(u).dead && feet != null ? feet(u) : null;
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
                var v = Of(u);
                SetBar(b.fill, v.hp / max);
                SetBar(b.shield, v.shield / max);
                if (!hold || v.seen) UpdateMarks(u, b.dots, ref b.dotKey, 32f, 3);
                SetGhost(b.ghost, b.fill, v.hp / max, Loses(u), time);
                // your turn: an arrow on everyone who is weak to you or resists you, a name only on the one you aim at
                bool yours = aimBy != null && !hold, picked = yours && u == aimShown; int edge = !yours ? 0 : ElementInfo.Beats(aimBy.element, u.element) ? 1 : ElementInfo.Resists(aimBy.element, u.element) ? -1 : 0;
                if (b.arrow.gameObject.activeSelf != (edge != 0)) b.arrow.gameObject.SetActive(edge != 0);
                if (edge != 0) { b.arrow.sprite = Pic(edge > 0 ? PicWeak : PicResist); float bob = edge > 0 ? 1f + 0.08f * Mathf.Sin(time * 5f) : 1f; b.arrow.rectTransform.localScale = new Vector3(bob, bob, 1f); }
                if (b.name.gameObject.activeSelf != picked) b.name.gameObject.SetActive(picked);
                float low = b.energy != null ? 7f : 0f; if (b.energy != null && !hold) Charge(b.energy, u, time);
                b.tall = EnemyBarH + 6f + low + (picked ? 20f : 0f) + (b.dotKey != "" ? 27f : 0f);
                UI.Place(b.name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -EnemyBarH - 1 - low), new Vector2(b.rt.sizeDelta.x * 2f, 40));
                b.dots.anchoredPosition = new Vector2(0, -EnemyBarH - 3 - low - (picked ? 20f : 0f));
            }

            SeparateBars(udt);

            // the boss's long bar
            if (bossUnit != null && bossBar.gameObject.activeSelf)
            {
                var v = Of(bossUnit);
                float max = Mathf.Max(1f, bossUnit.maxHp);
                SetBar(bossFill, v.dead ? 0 : v.hp / max);
                SetBar(bossShield, v.dead ? 0 : v.shield / max);
                if (!hold || v.seen) UpdateMarks(bossUnit, bossDots, ref bossDotKey, 40f, 5, true);
                SetGhost(bossGhost, bossFill, v.hp / max, Loses(bossUnit), time); if (bossUnit.Kit) { if (!hold) Charge(bossEnergy, bossUnit, time); } else TickFlames(time);
                bool byYou = aimBy != null && !hold; int edge = !byYou ? 0 : ElementInfo.Beats(aimBy.element, bossUnit.element) ? 1 : ElementInfo.Resists(aimBy.element, bossUnit.element) ? -1 : 0;   // the same arrow as the small bars have, after his name
                if (bossEdge.gameObject.activeSelf != (edge != 0)) bossEdge.gameObject.SetActive(edge != 0);
                if (edge != 0) { bossEdge.sprite = Pic(edge > 0 ? PicWeak : PicResist); bossEdge.rectTransform.anchoredPosition = new Vector2(24f + Mathf.Min(bossName.preferredWidth, BossBarW - 350f), -26f); }
                bossHpText.text = Mathf.CeilToInt(Mathf.Max(0, v.hp)).ToString("N0") + " / " + Mathf.CeilToInt(bossUnit.maxHp).ToString("N0");
                if (v.dead) bossBar.gameObject.SetActive(false);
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
            float wide = (EnemyBarW + 52f) * BottomScale;
            for (int i = 0; i < barOrder.Count; i++)
            {
                var b = barOrder[i];
                float y = b.at.y;
                for (int j = 0; j < i; j++)
                {
                    var o = barOrder[j];
                    float oy = o.at.y - o.drop;
                    float tall = o.tall * BottomScale, mine = b.tall * BottomScale;
                    if (Mathf.Abs(o.at.x - b.at.x) < wide && y > oy - tall && y < oy + mine) y = oy - tall;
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
            if (Over(descPanel, screenPos)) return true;
            if (Over(partyFrame, screenPos)) return true;
            foreach (var c in cards) if (Over(c.rt, screenPos)) return true;
            foreach (var c in cmds) if (Over(c.discRt, screenPos)) return true;   // each disc: an enemy may stand between them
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
            orderStrip = partyRow = partyFrame = partySun = cmdBlock = topRight = enemyLayer = descPanel = bossBar = null; flames = null; aim = null; aimBy = aimAt = aimShown = null;
            speedBtn = autoBtn = pauseBtn = null;
            speedLabel = null;
            cards.Clear(); bars.Clear(); cmds.Clear(); orderItems.Clear();
            acting = cmdUnit = bossUnit = null;
            eng = null;
            lit = null;
        }
    }
}
