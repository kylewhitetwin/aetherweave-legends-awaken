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
    /// the 2x2 command block (bottom right), speed/auto/pause (top right), a boss bar under them, and small HP bars
    /// that follow each enemy's feet. Damage numbers and skill banners live elsewhere.</summary>
    public class StageHud
    {
        // ------------------------------------------------------------------ public API
        public Action<ActionKind> OnCommand;
        public Action<BattleUnit> OnUltimateTap;
        public Action OnSpeed, OnAuto, OnPause;

        // ------------------------------------------------------------------ layout (1920x1080 reference)
        const float Margin = 24f;
        const float PartyMaxW = 620f, CardMaxW = 118f, CardGap = 8f;
        const float CmdW = 196f, CmdH = 152f, CmdGap = 12f;      // 2x2 block: 404 x 316
        const float TopBtnW = 132f, TopBtnH = 78f, TopGap = 12f;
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
        Image bossFill, bossShield;
        RectTransform bossDots;   // the boss's effects, under his long bar (his small bars are hidden; owner, 23 Dec: "Top bar only")
        string bossDotKey = "";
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
        }

        class EnemyBar
        {
            public BattleUnit u;
            public RectTransform rt;
            public Image fill, shield;
            public RectTransform dots;
            public string dotKey = "";
            public CanvasGroup group;
        }

        class Cmd
        {
            public ActionKind kind;
            public Button btn;
            public Text label, sub;
            public Image lockIcon, glow;
            public bool ready;
        }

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
            UI.Place(topRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Margin, -18), new Vector2(trW, TopBtnH));
            speedBtn = TopButton("1x", 0, () => { if (OnSpeed != null) OnSpeed(); });
            speedLabel = speedBtn.GetComponentInChildren<Text>(true);
            autoBtn = TopButton("Auto", 1, () => { if (OnAuto != null) OnAuto(); });
            pauseBtn = TopButton("Pause", 2, () => { if (OnPause != null) OnPause(); });
            SetAuto(autoOn);

            // ---- top right, under the buttons: boss bar (hidden until a boss is on the field)
            bossBar = UI.Node("BossBar", hud);
            UI.Place(bossBar, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Margin, -18 - TopBtnH - 14), new Vector2(BossBarW, 74));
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
            bossDots = UI.Node("Effects", bossBar);
            UI.Place(bossDots, new Vector2(0, 0), new Vector2(0, 1), new Vector2(16, -6), new Vector2(BossBarW - 32, 18));
            bossBar.gameObject.SetActive(false);

            // ---- bottom left: party cards
            partyRow = UI.Node("Party", hud);
            UI.Place(partyRow, new Vector2(0, 0), new Vector2(0, 0), new Vector2(Margin, Margin), new Vector2(PartyMaxW, 190));

            // ---- bottom right: the 2x2 command block
            cmdBlock = UI.Node("Commands", hud);
            float bw = CmdW * 2 + CmdGap, bh = CmdH * 2 + CmdGap;
            UI.Place(cmdBlock, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-Margin, Margin), new Vector2(bw, bh));
            AddCmd(ActionKind.Attack, "Attack", 0, 1);
            AddCmd(ActionKind.Skill, "Skill", 1, 1);
            AddCmd(ActionKind.Ultimate, "Ultimate", 0, 0);
            AddCmd(ActionKind.Defend, "Guard", 1, 0);
            cmdBlock.gameObject.SetActive(false);

            // ---- the long-press description line, just above the block
            descPanel = UI.Node("Describe", hud);
            UI.Place(descPanel, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-Margin, Margin + bh + 12), new Vector2(660, 78));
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

        void AddCmd(ActionKind k, string label, int col, int row)
        {
            var c = new Cmd { kind = k };
            var pos = new Vector2(col * (CmdW + CmdGap), row * (CmdH + CmdGap));
            c.glow = UI.Image(cmdBlock, new Color(1f, 0.82f, 0.35f, 0f), UI.Soft, label + "Glow");
            UI.Place(c.glow.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), pos + new Vector2(CmdW / 2, CmdH / 2), new Vector2(CmdW * 1.6f, CmdH * 1.6f));
            c.glow.gameObject.SetActive(false);
            c.btn = UI.Button(cmdBlock, label, () => { HideDesc(); if (OnCommand != null) OnCommand(k); }, BtnStyle.Dark, 32);
            var rt = (RectTransform)c.btn.transform;
            UI.Place(rt, Vector2.zero, Vector2.zero, pos, new Vector2(CmdW, CmdH));
            c.label = c.btn.GetComponentInChildren<Text>(true);
            c.label.rectTransform.anchorMin = new Vector2(0, 0.46f); c.label.rectTransform.anchorMax = new Vector2(1, 1);
            c.label.rectTransform.offsetMin = new Vector2(8, 0); c.label.rectTransform.offsetMax = new Vector2(-8, -8);
            c.sub = UI.Text(rt, "", 20, UI.ParchmentDim, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            c.sub.rectTransform.anchorMin = new Vector2(0, 0); c.sub.rectTransform.anchorMax = new Vector2(1, 0.48f);
            c.sub.rectTransform.offsetMin = new Vector2(10, 10); c.sub.rectTransform.offsetMax = new Vector2(-10, 0);
            c.sub.resizeTextForBestFit = true; c.sub.resizeTextMinSize = 14; c.sub.resizeTextMaxSize = 48;
            c.sub.horizontalOverflow = HorizontalWrapMode.Wrap; c.sub.verticalOverflow = VerticalWrapMode.Truncate;
            c.lockIcon = UI.Image(rt, Color.white, UI.LockIcon, "Lock");
            c.lockIcon.preserveAspect = true;
            if (UI.LockIcon == null) c.lockIcon.color = new Color(UI.Amethyst.r, UI.Amethyst.g, UI.Amethyst.b, 0.9f);
            UI.Place(c.lockIcon.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-10, -10), new Vector2(40, 40));
            c.lockIcon.gameObject.SetActive(false);
            var hold = c.btn.gameObject.AddComponent<StageHudHold>();
            hold.onHold = () => ShowDesc(Describe(k));
            hold.onRelease = () => descLeft = Mathf.Min(descLeft, 0.6f);
            cmds.Add(c);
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
            if (heroes == null || heroes.Count == 0) return;
            int n = heroes.Count;
            float w = Mathf.Min(CardMaxW, (PartyMaxW - (n - 1) * CardGap) / n);
            for (int i = 0; i < n; i++)
            {
                var u = heroes[i];
                if (u == null) continue;
                cards.Add(MakeCard(u, i * (w + CardGap), w));
            }
            SetActing(acting);
        }

        Card MakeCard(BattleUnit u, float x, float w)
        {
            var c = new Card { u = u };
            float portrait = w;          // square face
            float h = portrait + 44;      // + hp and energy bars
            c.rt = UI.Node("Card_" + u.name, partyRow);
            UI.Place(c.rt, Vector2.zero, Vector2.zero, new Vector2(x, 0), new Vector2(w, h));
            c.group = c.rt.gameObject.AddComponent<CanvasGroup>();

            c.glow = UI.Image(c.rt, new Color(1f, 0.82f, 0.35f, 0f), UI.Soft, "UltGlow");
            UI.Place(c.glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w * 1.7f, h * 1.5f));
            c.glow.gameObject.SetActive(false);

            c.tablet = UI.Image(c.rt, InkPanel, UI.RoundedSmall, "Tablet");
            UI.Fill(c.tablet.rectTransform);
            c.tablet.raycastTarget = true;
            UI.Trim(c.tablet, UI.SandstoneDark);

            var box = Widgets.PortraitBox(c.tablet.transform, u.Art, u.Tint);
            UI.Place(box.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -5), new Vector2(w - 10, portrait - 10));
            c.art = box.transform.childCount > 0 ? box.transform.GetChild(0).GetComponent<Image>() : null;
            UI.TrimToFront(c.tablet);

            var el = UI.ElementIcon(c.tablet.transform, u.element, 26);
            el.raycastTarget = false;
            UI.Place(el.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-6, -6), new Vector2(26, 26));

            c.dots = UI.Node("Effects", c.tablet.transform);
            UI.Place(c.dots, new Vector2(0, 0), new Vector2(0, 0), new Vector2(8, 46), new Vector2(w - 16, 20));

            // HP (green) with the shield laid over it in pale blue
            var hpBack = UI.Image(c.tablet.transform, HpBack, UI.Pill, "HpBack");
            UI.Place(hpBack.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(w - 12, 18));
            c.hpFill = BarFill(hpBack.rectTransform, HpGreen, "Hp");
            c.shieldFill = BarFill(hpBack.rectTransform, ShieldBlue, "Shield");
            // energy (gold) under it
            var enBack = UI.Image(c.tablet.transform, HpBack, UI.Pill, "EnergyBack");
            UI.Place(enBack.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(w - 12, 11));
            c.energyFill = BarFill(enBack.rectTransform, EnergyGold, "Energy");
            c.energyFill.rectTransform.offsetMin = new Vector2(1, 1); c.energyFill.rectTransform.offsetMax = new Vector2(-1, -1);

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
                if (c.tablet != null) UI.Trim(c.tablet, c.u == u ? UI.GoldBright : UI.SandstoneDark);
        }

        void RefreshCard(Card c, float time)
        {
            var u = c.u;
            if (u == null || c.rt == null) return;
            float max = Mathf.Max(1f, u.maxHp);
            SetBar(c.hpFill, u.dead ? 0 : u.hp / max);
            SetBar(c.shieldFill, u.dead ? 0 : u.shield / max);
            SetBar(c.energyFill, u.ultCost > 0 ? u.energy / u.ultCost : 0);

            // raised when acting
            float target = u == acting && !u.dead ? 18f : 0f;
            c.raise = Mathf.MoveTowards(c.raise, target, Time.unscaledDeltaTime * 140f);
            var p = c.rt.anchoredPosition; p.y = c.raise; c.rt.anchoredPosition = p;

            // dead: greyed
            c.group.alpha = u.dead ? 0.55f : 1f;
            if (c.art != null) c.art.color = u.dead ? new Color(0.32f, 0.32f, 0.32f, 1f) : u.Tint;

            // full Ultimate: a pulsing gold glow
            bool ready = UltReady(u);
            if (c.glow.gameObject.activeSelf != ready) c.glow.gameObject.SetActive(ready);
            if (ready)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(time * 5f);
                c.glow.color = new Color(1f, 0.82f, 0.35f, 0.35f + 0.45f * pulse);
                UI.Trim(c.tablet, Color.Lerp(UI.Gold, UI.GoldBright, pulse));
            }
            else UI.Trim(c.tablet, u == acting && !u.dead ? UI.GoldBright : UI.SandstoneDark);

            UpdateDots(u, c.dots, ref c.dotKey, 18f);
        }

        // ================================================================== enemies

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
            int n = Mathf.Min(order.Count, 10);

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
            UI.SetStyle(c.btn, on ? BtnStyle.Gold : c.ready && c.kind == ActionKind.Ultimate ? BtnStyle.Banner : BtnStyle.Dark);
            c.sub.color = on ? UI.DarkText : c.kind == ActionKind.Ultimate && c.ready ? UI.GoldBright : UI.ParchmentDim;
        }

        void RefreshCommands(float time)
        {
            var u = cmdUnit;
            if (u == null) return;
            foreach (var c in cmds)
            {
                bool can = eng != null ? eng.CanUse(u, c.kind) : !u.dead;
                if (c.btn.interactable != can) c.btn.interactable = can;
                bool sealedNow = false;
                string sub = "";
                int subSize = 20;
                switch (c.kind)
                {
                    case ActionKind.Attack:
                        sub = "Strike";
                        break;
                    case ActionKind.Skill:
                        sealedNow = u.sealLeft > 0;
                        if (sealedNow) sub = "Sealed " + u.sealLeft;
                        else if (u.cooldown > 0) { sub = u.cooldown.ToString(); subSize = 44; }
                        else sub = u.hero != null && u.hero.skill != null ? u.hero.skill.name : "Ready";
                        break;
                    case ActionKind.Ultimate:
                        sealedNow = u.ultSealed > 0;
                        int pct = u.ultCost > 0 ? Mathf.Clamp(Mathf.FloorToInt(u.energy / u.ultCost * 100f), 0, 100) : 0;
                        if (sealedNow) sub = "Sealed " + u.ultSealed;
                        else if (pct >= 100) sub = "READY";
                        else sub = pct + "%";
                        break;
                    case ActionKind.Defend:
                        var cfg = Cfg;
                        sub = cfg != null ? "-" + Mathf.RoundToInt(cfg.defendDamageReduction * 100) + "% dmg" : "Brace";
                        break;
                }
                if (c.sub.text != sub) c.sub.text = sub;
                c.sub.resizeTextMaxSize = subSize;
                c.sub.fontSize = subSize;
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
                b.rt.anchoredPosition = local + new Vector2(0, -14);
                float max = Mathf.Max(1f, u.maxHp);
                SetBar(b.fill, u.hp / max);
                SetBar(b.shield, u.shield / max);
                UpdateDots(u, b.dots, ref b.dotKey, 15f);
            }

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
