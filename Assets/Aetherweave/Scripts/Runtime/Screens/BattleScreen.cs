using Unity.Scripting.LifecycleManagement;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Presents a <see cref="BattleEngine"/>: standees, HP and energy bars, targeting, actions, effects and cut-ins.</summary>
    public partial class BattleScreen : GameScreen
    {
        class UnitView
        {
            public BattleUnit unit;
            public RectTransform rt;
            public Image art, frame, hp, shield, energy, marker, weak, glow, ultGlow, ultRim, aura, auraRim;
            public RectTransform status;
            public string statusKey = "";
            public float width;
            public CanvasGroup group;
            public Color chibiTint = Color.white;
            public bool standing;   // an enemy whose picture is a full figure: he stands freely, with no card
            public Vector2 home;
            public float phase, bob, w, h;
            public bool ultWasReady;
            public Image turnArrow;
            public Image reachShade;   // enemies the acting melee hero can't reach (behind a standing front row)
            public Vector2 knock;
            public bool skillWasReady = true, skillJustReady;
            public ChibiGraphic chibi;   // a hero with a chibi set fights as his chibi (owner, 22 Dec 2026); null = his card
            public ChibiUltFx chibiFx;   // his skill glow and Ultimate effect (card ring, sun disc, clover, fountain)
            public ChibiFxGraphic[] chibiFxG;   // drawn behind (soft, cards) and in front (soft, cards) of him
            public float moteClock;
        }

        [AutoStaticsCleanup] static bool auto, fast;
        readonly StageData stage;
        BattleEngine eng;
        RectTransform field, units, fx, dock, timeline;
        Text waveText, whoText, hintText, skillLabel, ultLabel, skillCd;
        Button atkBtn, skillBtn, ultBtn, defBtn, autoBtn, fastBtn;
        RectTransform ultSun;
        Image ultFill, skillShade;
        readonly Dictionary<int, UnitView> views = new Dictionary<int, UnitView>();
        BattleUnit selected;
        int chosen = -1;
        bool waiting, ended;
        Coroutine loop;
        Vector2 shakeOffset;
        float shakeTime, shakeAmount;

        static readonly Vector2[] HeroSlots = { new Vector2(0.33f, 0.70f), new Vector2(0.39f, 0.28f), new Vector2(0.19f, 0.72f), new Vector2(0.25f, 0.28f), new Vector2(0.11f, 0.48f) };

        readonly EventData ev;
        readonly EventMission mission;

        readonly BattleOutcome outcome;
        UltimateShow ults;
        public BattleScreen(StageData s) { stage = s; outcome = new BattleOutcome(new BattleRequest { stage = s }); }
        readonly TowerData tower;
        readonly int floor;

        readonly DungeonData dungeon;

        public BattleScreen(BattleRequest r) { stage = r.stage; ev = r.ev; mission = r.mission; tower = r.tower; floor = r.floor; dungeon = r.dungeon; trial = r.trial; outcome = new BattleOutcome(r); }
        readonly BannerData trial;
        bool IsTrial { get { return outcome.IsTrial; } }
        bool IsEvent { get { return outcome.IsEvent; } }
        bool IsTower { get { return outcome.IsTower; } }
        bool IsDungeon { get { return outcome.IsDungeon; } }
        string StageLabel { get { return outcome.StageLabel; } }
        public override AudioClip MusicClip { get { return outcome.MusicClip; } }
        void Leave() { outcome.Leave(); }
        public override bool ShowTopBar { get { return false; } }
        public override MusicTrack Music { get { return MusicTrack.Battle; } }
        BattleConfig Cfg { get { return Game.DB.battle; } }
        float Speed { get { return fast ? Mathf.Max(1f, Cfg.fastSpeed) : 1f; } }

        public override void Build()
        {
            var team = outcome.Team();   // trials, the Depths, the campaign's guests, duels and trial fighters, or your team
            eng = new BattleEngine(stage, team, Cfg, System.Environment.TickCount, IsTrial ? Formation.ShieldWall : Game.Formation);
            eng.heroesHold = StoryOpeningBattle;
            outcome.eng = eng; outcome.root = root;
            ults = new UltimateShow(() => Speed, () => ended);
            Sprite bgSprite = stage.background != null ? stage.background : Game.DB.Background(stage.chapter == 0 ? "ruins" : "sky");
            UI.Cover(root, bgSprite, Color.white);

            field = UI.Fill(UI.Node("Field", root), 0, 90, 0, 226);
            units = UI.Fill(UI.Node("Units", field));
            fx = UI.Fill(UI.Node("FX", root));
            BuildHud();
            BuildDock();
            foreach (var u in eng.heroes) AddView(u);
            PrepareUltimateVideos();
            loop = GameRoot.I.StartCoroutine(Loop());
        }

        // ---------- layout ----------

        void BuildHud()
        {
            var hud = UI.Node("Hud", root);
            hud.anchorMin = new Vector2(0, 1); hud.anchorMax = new Vector2(1, 1); hud.pivot = new Vector2(0.5f, 1);
            hud.sizeDelta = new Vector2(-40, 80); hud.anchoredPosition = new Vector2(0, -14);
            UI.HLayout(hud, 12, 0, TextAnchor.MiddleLeft);
            var wv = UI.Panel(hud, new Color(0.07f, 0.058f, 0.049f, 0.85f));
            UI.Size(wv, 760, 66);
            waveText = UI.Text(wv.transform, "", 32, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Italic);
            UI.Fill(waveText.rectTransform, 24, 0, 60, 0);
            var wsun = Relic.Sun(wv.transform, 60, 4f);
            wsun.anchorMin = wsun.anchorMax = new Vector2(1, 0.5f); wsun.anchoredPosition = new Vector2(-8, 0);
            var spacer = UI.Node("Spacer", hud); UI.Size(spacer, -1, -1, 1);
            UI.Size(UI.Button(hud, "♪", GameRoot.I.ShowSoundSettings, BtnStyle.Dark, 30), 76, 66);
            BuildElementChart();
            if (Coaching) { coachStep = 0; auto = false; }
            autoBtn = UI.Button(hud, "Auto", ToggleAuto, auto ? BtnStyle.Gold : BtnStyle.Dark, 24);
            UI.Size(autoBtn, UI.CtlAuto != null ? 140 : 110, 66);
            TutorialCoach.Mark("battle_auto", autoBtn);
            fastBtn = UI.Button(hud, "×" + Cfg.fastSpeed.ToString("0.#"), ToggleFast, fast ? BtnStyle.Gold : BtnStyle.Dark, 24);
            UI.Size(fastBtn, UI.CtlSpeed != null ? 130 : 100, 66);
            if (UI.CtlSpeed != null) UI.IconLabel(fastBtn, UI.CtlSpeed, 30);
            UI.Size(retreatBtn = UI.Button(hud, "Retreat", () =>
            {
                if (IsDungeon) GameRoot.I.Confirm("Retreat?", "This ends today's run. You keep the relic for the floors already cleared.", "End run", () => { DungeonSys.Lose(eng.heroes); Leave(); }, "Keep fighting");
                else GameRoot.I.Confirm("Retreat?", "You will leave this battle without rewards" + (IsEvent && !IsTower ? " and the stamina is not returned." : "."), "Retreat", Leave, "Keep fighting");
            }, BtnStyle.Dark, 22), UI.CtlRetreat != null ? 180 : 150, 66);
            // the first market battle is part of the opening story: no retreating from it
            if (StoryOpeningBattle) retreatBtn.gameObject.SetActive(false);
        }

        /// <summary>The tutorial's first battle (stage 1-1, never cleared, guidance on). Its lessons may finish mid-fight, so
        /// this is fixed when the battle starts rather than following Coaching.</summary>
        bool StoryOpeningBattle { get { return !IsEvent && !IsTower && !IsDungeon && stage != null && stage.id == "1-1" && Tutorial.Active && !Game.Save.cleared.Contains("1-1"); } }

        /// <summary>A small chart of elemental advantage: arrows point from each element to the one it beats.</summary>
        void BuildElementChart()
        {
            var box = UI.Image(root, new Color(0, 0, 0, 0), null, "ElementChart");
            UI.Place(box.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -92), new Vector2(220, 192));
            box.raycastTarget = false;
            // the calendar wheel: an obsidian disc in a carved gold ring
            var wheel = UI.Image(box.transform, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.86f), UI.Circle, "Wheel");
            UI.Place(wheel.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(110, -100), new Vector2(208, 208)); // kept clear of the front-row fighter
            var outer = UI.Image(wheel.transform, UI.GoldDeep, UI.Ring, "Ring");
            UI.Fill(outer.rectTransform, -6, -6, -6, -6);
            var inner = UI.Image(wheel.transform, UI.Gold, UI.Ring, "RingInner");
            UI.Fill(inner.rectTransform, 2, 2, 2, 2);
            for (int i = 0; i < 20; i++)
            {
                var notch = UI.Image(wheel.transform, UI.SandstoneDark, UI.White, "Notch");
                var nr = notch.rectTransform;
                nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 0.5f); nr.pivot = new Vector2(0.5f, 0f);
                nr.sizeDelta = new Vector2(3, 10);
                nr.localEulerAngles = new Vector3(0, 0, i * 18f);
                float ang = i * 18f * Mathf.Deg2Rad;
                nr.anchoredPosition = new Vector2(-Mathf.Sin(ang) * 92f, Mathf.Cos(ang) * 92f);
            }
            var pos = new Dictionary<Element, Vector2>
            {
                { Element.Ember, new Vector2(110, -34) },
                { Element.Verdant, new Vector2(174, -110) },
                { Element.Tide, new Vector2(46, -110) },
                { Element.Solar, new Vector2(60, -164) },
                { Element.Arcane, new Vector2(160, -164) },
            };
            foreach (var kv in pos)
                foreach (var kv2 in pos)
                    if (kv.Key != kv2.Key && ElementInfo.Beats(kv.Key, kv2.Key))
                    {
                        bool mutual = ElementInfo.Beats(kv2.Key, kv.Key);
                        Vector2 a = kv.Value, b = kv2.Value;
                        if (mutual) { var off = new Vector2(0, kv.Key < kv2.Key ? 7 : -7); a += off; b += off; }
                        Arrow(box.transform, a, b, ElementInfo.Color(kv.Key), 22);
                    }
            foreach (var kv in pos)
            {
                var ic = UI.ElementIcon(box.transform, kv.Key, 38);
                ic.raycastTarget = false;
                UI.Place(ic.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), kv.Value, new Vector2(38, 38));
            }
        }

        static void Arrow(Transform parent, Vector2 from, Vector2 to, Color c, float trim)
        {
            Vector2 d = to - from;
            float len = d.magnitude;
            if (len < 1) return;
            Vector2 dir = d / len;
            Vector2 a = from + dir * trim, b = to - dir * (trim + 4);
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            var line = UI.Image(parent, c, UI.White, "Arrow");
            line.raycastTarget = false;
            var lr = line.rectTransform;
            lr.anchorMin = lr.anchorMax = new Vector2(0, 1); lr.pivot = new Vector2(0, 0.5f);
            lr.sizeDelta = new Vector2((b - a).magnitude - 8, 4); lr.anchoredPosition = a;
            lr.localEulerAngles = new Vector3(0, 0, ang);
            var head = UI.Image(parent, c, UI.Triangle, "Head");
            head.raycastTarget = false;
            var hr = head.rectTransform;
            hr.anchorMin = hr.anchorMax = new Vector2(0, 1); hr.pivot = new Vector2(1, 0.5f);
            hr.sizeDelta = new Vector2(16, 16); hr.anchoredPosition = b;
            hr.localEulerAngles = new Vector3(0, 0, ang);
        }

        void BuildDock()
        {
            dock = UI.Node("Dock", root);
            dock.anchorMin = new Vector2(0, 0); dock.anchorMax = new Vector2(1, 0); dock.pivot = new Vector2(0.5f, 0);
            dock.sizeDelta = new Vector2(0, 236); dock.anchoredPosition = Vector2.zero;
            var bg = UI.Image(dock, Color.white, UI.White, "Bg");
            UI.Fill(bg.rectTransform);
            var g = bg.gameObject.AddComponent<UIGradient>(); g.top = new Color(0.032f, 0.027f, 0.023f, 0f); g.bottom = new Color(0.032f, 0.027f, 0.023f, 0.92f);
            var who = UI.Image(dock, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.88f), UI.Rounded, "WhoTablet");
            UI.Trim(who, UI.GoldDeep);
            UI.Place(who.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 112), new Vector2(1130, 92));
            whoText = UI.Text(dock, "", 32, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Place(whoText.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 150), new Vector2(1100, 44));
            hintText = UI.Text(dock, "", 22, UI.Mute);
            UI.Place(hintText.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 120), new Vector2(1100, 30));
            timeline = UI.Node("Timeline", dock);
            UI.Place(timeline, new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 10), new Vector2(1100, 104));
            UI.HLayout(timeline, 10, 0, TextAnchor.MiddleLeft);

            var acts = UI.Node("Actions", dock);
            UI.Place(acts, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 10), new Vector2(720, 190));
            UI.HLayout(acts, 22, 0, TextAnchor.LowerRight);
            Text dummy;
            atkBtn = ActionButton(acts, "Attack", 116, new Color32(200, 168, 255, 255), 0, out dummy);
            skillBtn = ActionButton(acts, "Skill", 116, UI.Gold, 1, out skillLabel);
            ultBtn = ActionButton(acts, "Ultimate", 156, new Color32(255, 208, 96, 255), 2, out ultLabel);
            defBtn = ActionButton(acts, "Guard", 104, new Color32(150, 205, 255, 255), 3, out dummy);
            var sb = skillBtn.GetComponent<Image>();
            skillShade = UI.Image(sb.transform, new Color(0, 0, 0, 0.7f), UI.Circle, "Cooldown");
            UI.Fill(skillShade.rectTransform);
            skillCd = UI.Text(skillShade.transform, "", 44, Color.white, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Fill(skillCd.rectTransform);
            var ub = ultBtn.GetComponent<Image>();
            // the gold sun ring that blazes behind the ultimate once it's ready
            if (UI.SkillRimReady != null)
            {
                // the painted rim blazing gold, laid over the ultimate's own rim when it is ready
                var blaze = UI.Image(ub.transform.parent, Color.white, UI.SkillRimReady, "UltReady");
                blaze.rectTransform.sizeDelta = new Vector2(156 * 1.45f, 156 * 1.45f); // its opening matches the plain rim's
                ultSun = blaze.rectTransform;
            }
            else ultSun = Relic.Sun(ub.transform.parent, 230, 8f);
            ultSun.anchorMin = ultSun.anchorMax = new Vector2(0.5f, 1); ultSun.anchoredPosition = new Vector2(0, -10 - 78);
            if (UI.SkillRimReady != null) ultSun.SetSiblingIndex(ub.transform.GetSiblingIndex() + 1); // over the disc, under its name
            else ultSun.SetAsFirstSibling();
            ultSun.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            ultSun.gameObject.SetActive(false);
            var ring = UI.Image(ub.transform, new Color(0.184f, 0.152f, 0.128f, 1f), UI.Ring, "Ring");
            UI.Fill(ring.rectTransform, -10, -10, -10, -10);
            ultFill = UI.Image(ub.transform, new Color32(255, 208, 96, 255), UI.Ring, "Energy");
            UI.Fill(ultFill.rectTransform, -10, -10, -10, -10);
            ultFill.type = Image.Type.Filled; ultFill.fillMethod = Image.FillMethod.Radial360; ultFill.fillOrigin = 2; ultFill.fillClockwise = true;
            SetActionsVisible(false);
            TutorialCoach.Mark("battle_attack", atkBtn);
            TutorialCoach.Mark("battle_skill", skillBtn);
            TutorialCoach.Mark("battle_ult", ultBtn);
            TutorialCoach.Mark("battle_defend", defBtn);
        }

        // ---------- the tutorial's first battle (stage 1-1) ----------

        int coachStep = -1, required = -1;
        bool Coaching { get { return !IsEvent && !IsTower && !IsDungeon && stage != null && stage.id == "1-1" && Tutorial.Active && !Tutorial.Done("battle"); } }

        /// <summary>One lesson per hero turn: Attack, Skill, Ultimate, Defend, then tips on elements and Auto.</summary>
        void CoachTurn(BattleUnit u)
        {
            required = -1;
            var coach = TutorialCoach.I;
            if (coach == null || coachStep < 0) return;
            switch (coachStep)
            {
                case 0: required = 0; coach.Hint("battle_attack", "Attack hits the targeted enemy and builds energy for the ultimate. Tap Attack.", true); break;
                case 1:
                    if (!eng.CanUse(u, ActionKind.Skill)) { coachStep++; CoachTurn(u); return; }
                    required = 1; coach.Hint("battle_skill", "Skills hit harder, then need a few turns to recharge: 3 to 5, by how strong they are. Tap Skill.", true); break;
                case 2:
                    u.energy = u.ultCost; // Tezca lends his strength for the lesson
                    required = 2; coach.Hint("battle_ult", "I've lent " + u.hero.ShortName + " my strength: energy is full! An Ultimate is each hero's strongest move. Tap Ultimate.", true); break;
                case 3: required = 3; coach.Hint("battle_defend", "Guard halves the damage this hero takes until his next turn, and builds energy. Tap Guard.", true); break;
                case 4: coach.Hint(null, "Elements matter. An enemy marked WEAK takes 150% damage from this hero. Tap an enemy to target it, then pick any move. Hold anything for details.", false); break;
                case 5: coach.Hint("battle_auto", "Auto lets your heroes fight on their own. Turn it on whenever you like.", false); break;
                default: coach.ClearHint(); coachStep = -1; Tutorial.Finish("battle"); break;
            }
        }

        void CoachDone(bool all)
        {
            required = -1;
            if (TutorialCoach.I != null) TutorialCoach.I.ClearHint();
            if (coachStep < 0) return;
            coachStep++;
            if (all || coachStep > 5) { coachStep = -1; if (Coaching) Tutorial.Finish("battle"); }
        }

        Button ActionButton(Transform parent, string label, float size, Color accent, int kind, out Text labelText)
        {
            var col = UI.Node(label, parent);
            UI.Size(col, size + 20, 190);
            var circle = UI.Image(col, Color.white, UI.Circle, "Circle");
            UI.Place(circle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(size, size));
            var g = circle.gameObject.AddComponent<UIGradient>(); g.top = accent; g.bottom = UI.Obsidian;
            if (UI.SkillRim != null)
            {
                // the painted carved rim, a little larger than the disc so its inner edge sits on the disc's edge
                var rim = UI.Image(circle.transform, Color.white, UI.SkillRim, "Rim");
                float pad = size * 0.2f;
                UI.Fill(rim.rectTransform, -pad, -pad, -pad, -pad);
            }
            else
            {
                // the carved disc rim: deep gold outside, bright gold inside
                var rimOut = UI.Image(circle.transform, UI.GoldDeep, UI.Ring, "Rim");
                UI.Fill(rimOut.rectTransform, -7, -7, -7, -7);
                var rimIn = UI.Image(circle.transform, UI.GoldBright, UI.Ring, "RimInner");
                UI.Fill(rimIn.rectTransform, -1, -1, -1, -1);
            }
            var ic = UI.Image(circle.transform, Color.white, kind == 2 ? UI.Star : kind == 1 ? UI.Diamond : UI.Diamond, "Icon");
            UI.Fill(ic.rectTransform, size * 0.28f, size * 0.28f, size * 0.28f, size * 0.28f);
            if (kind == 0) { ic.sprite = UI.Diamond; ic.color = new Color(1, 1, 1, 0.85f); ic.rectTransform.localEulerAngles = new Vector3(0, 0, 0); }
            if (kind == 3) { ic.sprite = UI.Shield; ic.color = new Color(1, 1, 1, 0.92f); }
            var lplate = UI.Image(col, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.9f), UI.Pill, "LabelPlate");
            UI.Trim(lplate, UI.SandstoneDark);
            UI.Place(lplate.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(size + 44, 40));
            labelText = UI.Text(col, label, 24, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Italic);
            UI.Place(labelText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(size + 40, 40));
            labelText.resizeTextForBestFit = true; labelText.resizeTextMinSize = 14; labelText.resizeTextMaxSize = UI.PhoneSize(24);
            UI.Shadow(labelText, 2);
            int k = kind;
            var btn = UI.Click(circle, () => Choose(k));
            UI.Hold(circle, () => MoveInfo(k));
            return btn;
        }

        /// <summary>Long-press on an action button: what the current hero's move does.</summary>
        void MoveInfo(int kind)
        {
            var u = eng.current;
            if (u == null || !u.isHero || u.hero == null) return;
            string title, body;
            switch (kind)
            {
                case 0:
                    title = "Attack";
                    body = "A basic hit on the targeted enemy. Gains " + Mathf.RoundToInt(Cfg.energyOnAttack) + " energy toward the ultimate.";
                    break;
                case 1:
                    title = u.hero.skill.name;
                    body = Cfg.DescribeSkill(u.hero.skill) + (u.sealLeft > 0 ? "\n\n<color=" + "#" + ColorUtility.ToHtmlStringRGB(UI.Amethyst) + ">Sealed</color> for " + u.sealLeft + " more turn" + (u.sealLeft > 1 ? "s" : "") + "." : u.cooldown > 0 ? "\n\n<color=#ff9a8a>Ready in " + u.cooldown + " turn" + (u.cooldown > 1 ? "s" : "") + ".</color>" : "\n\n<color=#35c48d>Ready.</color>");
                    break;
                case 2:
                    title = u.hero.ultimate.name;
                    body = Cfg.DescribeUltimate(u.hero.ultimate) + "\n\nEnergy <b>" + Mathf.FloorToInt(u.energy) + " / " + Mathf.RoundToInt(u.ultCost) + "</b>";
                    break;
                default:
                    title = "Guard";
                    body = "Takes " + Mathf.RoundToInt(Cfg.defendDamageReduction * 100) + "% less damage until " + u.name + "'s next turn, and gains " + Cfg.energyOnDefend + " energy.";
                    break;
            }
            GameRoot.I.Info(title, u.hero.portrait, Color.white, "<color=#cbb99e>" + u.name + "</color>\n\n" + body);
        }

        /// <summary>Long-press on a fighter: element, class, stats and what each status means.</summary>
        void UnitInfo(BattleUnit u)
        {
            var sb = new System.Text.StringBuilder();
            string beats = "";
            foreach (Element e in System.Enum.GetValues(typeof(Element))) if (e != u.element && ElementInfo.Beats(u.element, e)) beats += (beats != "" ? ", " : "") + ElementInfo.Name(e);
            sb.Append("<color=#cbb99e>" + ElementInfo.Name(u.element) + (u.isHero ? "  ·  " + ClassInfo.Name(u.cls) : u.isBoss ? "  ·  Boss" : "") + "</color>");
            if (beats != "") sb.Append("\n<color=#cbb99e>Strong against " + beats + "</color>");
            sb.Append("\n\nHP <b>" + Mathf.CeilToInt(u.hp).ToString("N0") + " / " + Mathf.CeilToInt(u.maxHp).ToString("N0") + "</b>" + (u.shield > 0 ? "  ·  shield " + Mathf.CeilToInt(u.shield) : ""));
            sb.Append("\nATK " + Mathf.RoundToInt(u.Stat(StatKind.ATK)) + "  ·  DEF " + Mathf.RoundToInt(u.Stat(StatKind.DEF)) + "  ·  SPD " + Mathf.RoundToInt(u.Stat(StatKind.SPD)));
            if (u.isHero) sb.Append("\n\n<color=#e3b341><b>Class passive</b></color>\n" + ClassInfo.Passive(u.cls));
            else if (u.enemy != null)
            {
                if (u.enemy.trait != MonsterTrait.None) sb.Append("\n\n<color=#e3b341><b>Trait</b></color>\n" + EnemyData.TraitText(u.enemy.trait, u.enemy.traitChance, u.enemy.traitPower));
                if (u.isBoss) sb.Append("\n\n<color=#e3b341><b>Special · " + u.enemy.SpecialName + "</b></color>\nEvery " + Cfg.bossSpecialEvery + " turns.");
            }
            var st = new System.Text.StringBuilder();
            if (u.taunt > 0) st.Append("\n<color=#ffe08a>Taunt</color>: enemies usually attack this fighter.");
            if (u.defending) st.Append("\n<color=#bfe4ff>Guard</color>: takes " + Mathf.RoundToInt(Cfg.defendDamageReduction * 100) + "% less damage until its next turn.");
            if (u.enraged) st.Append("\n<color=#ff7a5a>Enraged</color>: hits much harder.");
            if (u.poisonTurns > 0) st.Append("\n<color=#b4f06a>Poison</color>: takes damage each turn" + (u.rot > 0f ? "" : " for " + u.poisonTurns + " more turn" + (u.poisonTurns > 1 ? "s" : "")) + ".");
            if (u.sealLeft > 0) st.Append("\n<color=" + "#" + ColorUtility.ToHtmlStringRGB(UI.Amethyst) + ">Sealed</color>: " + (u.isHero ? "can't use his Skill" : "its trait and special are off") + " (" + u.sealLeft + " turn" + (u.sealLeft > 1 ? "s" : "") + " left).");
            if (u.ultSealed > 0) st.Append("\n<color=" + "#" + ColorUtility.ToHtmlStringRGB(UI.Amethyst) + ">Ultimate sealed</color>: energy keeps building (" + u.ultSealed + " turn" + (u.ultSealed > 1 ? "s" : "") + " left).");
            if (u.wardTurns > 0) st.Append("\n<color=" + "#" + ColorUtility.ToHtmlStringRGB(UI.GoldBright) + ">Ward</color>: blocks the next debuff (" + u.wardTurns + " turn" + (u.wardTurns > 1 ? "s" : "") + " left).");
            if (u.regrowth.Count > 0) st.Append("\n<color=" + "#" + ColorUtility.ToHtmlStringRGB(UI.Amethyst) + ">Regrowth</color>: heals at the start of his turns (" + u.RegrowTurns + " turn" + (u.RegrowTurns > 1 ? "s" : "") + " left).");
            if (u.Burning) st.Append("\n<color=" + "#" + ColorUtility.ToHtmlStringRGB(UI.Ember) + ">Burning</color> x" + u.burnStacks + ": fire each turn, healing halved (" + u.burnTurns + " turn" + (u.burnTurns > 1 ? "s" : "") + " left).");
            if (u.fireKissTurns > 0) st.Append("\n<color=" + "#" + ColorUtility.ToHtmlStringRGB(UI.Ember) + ">Fire-kissed</color>: his attacks may Burn (" + Mathf.RoundToInt(u.fireKissChance * 100) + "% chance, " + u.fireKissTurns + " turn" + (u.fireKissTurns > 1 ? "s" : "") + " left).");
            if (u.paralyzed > 0) st.Append("\n<color=#ffe45a>Paralyzed</color>: may lose its turns (" + u.paralyzed + " left).");
            if (u.counter) st.Append("\n<color=#ffd0f0>Counter</color>: strikes back at the next enemy hit.");
            foreach (var b in u.buffs) st.Append("\n" + (b.value > 0 ? "<color=#9f9>" : "<color=#f99>") + b.stat + (b.value > 0 ? " up " : " down ") + Mathf.RoundToInt(Mathf.Abs(b.value) * 100) + "%</color> for " + b.turns + " turn" + (b.turns != 1 ? "s" : "") + ".");
            if (st.Length > 0) sb.Append("\n\n<color=#e3b341><b>Status</b></color>" + st);
            Sprite art = u.isHero && u.hero != null ? u.hero.portrait : u.enemy != null ? u.enemy.portrait : null;
            GameRoot.I.Info(u.name, art, Color.white, sb.ToString());
        }

        void SetActionsVisible(bool v)
        {
            atkBtn.transform.parent.parent.gameObject.SetActive(v);
        }

        void AddView(BattleUnit u)
        {
            var v = new UnitView { unit = u, phase = Random.Range(0f, 6f) };
            bool boss = u.isBoss;
            float w = boss ? 270 : u.isHero ? 190 : 200;
            float h = w * 4f / 3f;
            v.rt = UI.Node(u.name, units);
            Vector2 a = Slot(u);
            v.rt.anchorMin = v.rt.anchorMax = a;
            v.rt.pivot = new Vector2(0.5f, 0.5f);
            v.rt.sizeDelta = new Vector2(w, h + 60);
            v.home = Vector2.zero;
            v.group = v.rt.gameObject.AddComponent<CanvasGroup>();
            Color ec = ElementInfo.Color(u.element);
            v.glow = UI.Image(v.rt, ec * new Color(1, 1, 1, 0.5f), UI.Soft, "Glow");
            UI.Place(v.glow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -h / 2), new Vector2(w * 1.6f, h * 1.4f));
            var shadow = UI.Image(v.rt, new Color(0, 0, 0, 0.55f), UI.Soft, "Shadow");
            UI.Place(shadow.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 52), new Vector2(w * 1.1f, 40));
            v.w = w; v.h = h;
            if (u.isHero)
            {
                // ultimate-ready glow: a soft halo plus a bright rim behind the frame
                v.ultGlow = UI.Image(v.rt, Cfg.ultimateReadyGlow, UI.Soft, "UltGlow");
                UI.Place(v.ultGlow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -h / 2), new Vector2(w * 2f, h * 1.7f));
                v.ultRim = UI.Image(v.rt, Cfg.ultimateReadyGlow, UI.Rounded, "UltRim");
                UI.Place(v.ultRim.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 8), new Vector2(w + 16, h + 16));
                v.ultGlow.gameObject.SetActive(false); v.ultRim.gameObject.SetActive(false);
            }
            bool chibiMirror = false; Color chibiTint = Color.white;
            var chibiSet = u.isHero ? ChibiSet.ForHero(u.hero) : ChibiSet.ForEnemy(u.enemy, out chibiMirror, out chibiTint);   // enemies with a set fight as chibis too (owner, 22 Dec)
            v.standing = chibiSet == null && u.enemy != null && u.enemy.cutout && u.Art != null;
            v.frame = UI.Image(v.rt, chibiSet != null || v.standing ? Color.clear : ec, UI.Rounded, "Frame");
            if (chibiSet == null && !v.standing) UI.Trim(v.frame, UI.GoldDeep);
            UI.Place(v.frame.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(w, h));
            var box = Widgets.PortraitBox(v.frame.transform, u.Art, Color.white);
            UI.Fill(box.rectTransform, 4, 4, 4, 4);
            if (chibiSet != null)
            {
                // the chibi stands on the card's bottom edge, above the nameplate; the frame stays as an invisible
                // tap target and the portrait is hidden
                box.gameObject.SetActive(false);
                v.chibi = ChibiGraphic.Make(v.rt, new ChibiActor(chibiSet), h * 1.3f);
                v.chibi.mirror = chibiMirror; v.chibi.color = v.chibiTint = chibiTint;
                var crt = v.chibi.rectTransform;
                crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0); crt.pivot = new Vector2(0.5f, 0);
                crt.sizeDelta = new Vector2(w, h * 1.3f); crt.anchoredPosition = new Vector2(0, 62);
                if (v.ultRim != null) v.ultRim.enabled = false;   // a card-shaped rim would draw a box around him
                v.chibiFx = new ChibiUltFx(chibiSet);
                v.chibiFxG = new ChibiFxGraphic[4];
                int at = crt.GetSiblingIndex();
                for (int i = 0; i < 4; i++)
                {
                    var g = ChibiFxGraphic.Make(v.rt, i % 2 == 1, h * 1.3f);
                    g.rectTransform.anchoredPosition = new Vector2(0, 62);
                    g.quads = i < 2 ? v.chibiFx.Back : v.chibiFx.Front;
                    if (i < 2) g.transform.SetSiblingIndex(at + i); else g.transform.SetSiblingIndex(at + i + 1);
                    v.chibiFxG[i] = g;
                }
                crt.SetSiblingIndex(at + 2);
            }
            if (!u.isHero)
            {
                v.reachShade = UI.Image(v.frame.transform, new Color(0.03f, 0.025f, 0.02f, 0.55f), UI.Rounded, "OutOfReach");
                v.reachShade.raycastTarget = false;
                UI.Fill(v.reachShade.rectTransform, 4, 4, 4, 4);
                v.reachShade.gameObject.SetActive(false);
            }
            v.art = box.transform.GetChild(0).GetComponent<Image>();
            if (v.standing)
            {
                // feet on the card's bottom edge, like a chibi; the empty frame stays as the tap target
                Object.Destroy(box.gameObject);
                var stand = UI.Node("Standing", v.rt);
                UI.Place(stand, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 58), Vector2.one * h * 1.12f);
                var shaker = UI.Node("Shaker", stand); UI.Fill(shaker);   // Hurt shakes the picture's parent
                v.art = UI.Image(shaker, Color.white, u.Art, "Art");
                v.art.type = Image.Type.Simple; v.art.preserveAspect = true; v.art.raycastTarget = false;
                UI.Fill(v.art.rectTransform);
            }
            v.art.color = u.Tint;
            BuildAura(v);
            // an obsidian nameplate tablet under each fighter, holding the name and bars
            var tab = UI.Image(v.rt, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.86f), UI.Pill, "PlateTablet");
            UI.Trim(tab, u.isHero ? UI.SandstoneDark : (Color)new Color32(124, 40, 36, 255));
            UI.Place(tab.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -4), new Vector2(w + 30, 66));
            var plate = UI.Node("Plate", v.rt);
            UI.Place(plate, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(w + 20, 26));
            UI.HLayout(plate, 4, 0, TextAnchor.MiddleLeft);
            UI.ElementIcon(plate, u.element, 22);
            var nm = UI.Text(plate, u.name, 19, Color.white, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Shadow(nm, 2);
            UI.Size(nm, w, 26);
            var hpHolder = UI.Node("HP", v.rt);
            UI.Place(hpHolder, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(w, 12));
            var hpBg = UI.Image(hpHolder, new Color(0, 0, 0, 0.7f), UI.Pill, "Bg"); UI.Fill(hpBg.rectTransform);
            v.hp = UI.Image(hpHolder, u.isHero ? UI.JadeBright : (Color)new Color32(230, 70, 60, 255), UI.White, "Fill"); // HP jade, enemy red
            v.hp.type = Image.Type.Filled; v.hp.fillMethod = Image.FillMethod.Horizontal;
            UI.Fill(v.hp.rectTransform, 2, 2, 2, 2);
            if (u.isBoss && stage.winAt > 0f)
            {
                // where the fight is won (StageData.winAt)
                var mark = UI.Image(hpHolder, UI.GoldBright, UI.White, "WinMark");
                UI.Place(mark.rectTransform, new Vector2(stage.winAt, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4, 20));
            }
            v.shield = UI.Image(hpHolder, new Color(0.78f, 0.9f, 1f, 0.85f), UI.White, "Shield");
            v.shield.type = Image.Type.Filled; v.shield.fillMethod = Image.FillMethod.Horizontal;
            UI.Fill(v.shield.rectTransform, 2, 2, 2, 2);
            if (u.isHero)
            {
                var enHolder = UI.Node("Energy", v.rt);
                UI.Place(enHolder, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(w, 8));
                var enBg = UI.Image(enHolder, new Color(0, 0, 0, 0.7f), UI.Pill, "Bg"); UI.Fill(enBg.rectTransform);
                v.energy = UI.Image(enHolder, new Color32(255, 196, 70, 255), UI.White, "Fill");
                v.energy.type = Image.Type.Filled; v.energy.fillMethod = Image.FillMethod.Horizontal;
                UI.Fill(v.energy.rectTransform, 1, 1, 1, 1);
            }
            v.marker = UI.Image(v.rt, new Color32(255, 90, 74, 255), UI.Diamond, "Target");
            UI.Place(v.marker.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(30, 30));
            UI.Outline(v.marker, Color.white, 2);
            // whose turn it is: a gold arrow bobbing over the acting fighter
            v.turnArrow = UI.Image(v.rt, UI.Gold, UI.Triangle, "TurnArrow");
            UI.Place(v.turnArrow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 52), new Vector2(34, 40));
            v.turnArrow.rectTransform.localEulerAngles = new Vector3(0, 0, -90);
            UI.Shadow(v.turnArrow, 3);
            v.turnArrow.raycastTarget = false;
            v.turnArrow.gameObject.SetActive(false);
            v.weak = UI.Image(v.rt, new Color32(255, 208, 74, 255), UI.RoundedSmall, "Weak");
            UI.Place(v.weak.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(10, -8), new Vector2(78, 28));
            var wt = UI.Text(v.weak.transform, "WEAK", 17, new Color32(58, 26, 0, 255), TextAnchor.MiddleCenter, false, FontStyle.Bold); UI.Fill(wt.rectTransform);
            // status effects as a row of icons (hold the fighter for what each one means)
            v.status = UI.Node("Status", v.rt);
            UI.Place(v.status, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -6), new Vector2(w - 12, 40));
            v.status.pivot = new Vector2(0, 1);
            UI.HLayout(v.status, 3, 0, TextAnchor.UpperLeft);
            v.width = w;
            if (!u.isHero) UI.Click(v.frame, () => Select(u));
            UI.Hold(v.frame, () => UnitInfo(u));
            views[u.uid] = v;
            Refresh(v);
        }

        // battle rows: the front row stands nearer the middle, the back row nearer the edge
        static readonly Vector2[][] HeroFront = { new[] { new Vector2(0.40f, 0.50f) }, new[] { new Vector2(0.42f, 0.72f), new Vector2(0.36f, 0.28f) }, new[] { new Vector2(0.43f, 0.76f), new Vector2(0.34f, 0.50f), new Vector2(0.43f, 0.24f) } };
        static readonly Vector2[][] HeroBack = { new[] { new Vector2(0.18f, 0.50f) }, new[] { new Vector2(0.21f, 0.72f), new Vector2(0.15f, 0.28f) }, new[] { new Vector2(0.24f, 0.76f), new Vector2(0.15f, 0.50f), new Vector2(0.24f, 0.24f) } };
        static readonly Vector2[][] EnemyFront = { new[] { new Vector2(0.62f, 0.50f) }, new[] { new Vector2(0.60f, 0.72f), new Vector2(0.66f, 0.28f) }, new[] { new Vector2(0.57f, 0.76f), new Vector2(0.67f, 0.50f), new Vector2(0.57f, 0.24f) } };
        static readonly Vector2[][] EnemyBack = { new[] { new Vector2(0.84f, 0.50f) }, new[] { new Vector2(0.84f, 0.70f), new Vector2(0.80f, 0.30f) }, new[] { new Vector2(0.88f, 0.76f), new Vector2(0.80f, 0.50f), new Vector2(0.88f, 0.24f) } };

        /// <summary>Where a unit stands: by its row and its place in that row (heroes by formation slot, enemies by wave order).</summary>
        static Vector2 RowSpot(List<BattleUnit> side, BattleUnit u, Vector2[][] front, Vector2[][] back)
        {
            var row = side.FindAll(x => x.backRow == u.backRow);
            var table = u.backRow ? back : front;
            int n = Mathf.Clamp(row.Count, 1, table.Length);
            int i = Mathf.Clamp(row.IndexOf(u), 0, n - 1);
            return table[n - 1][i];
        }

        Vector2 Slot(BattleUnit u)
        {
            if (u.isHero)
            {
                bool rows = eng.heroes.Exists(x => x.backRow) && eng.heroes.Exists(x => !x.backRow)
                    && eng.heroes.FindAll(x => x.backRow).Count <= 3 && eng.heroes.FindAll(x => !x.backRow).Count <= 3;
                if (rows) return RowSpot(eng.heroes, u, HeroFront, HeroBack);
                return HeroSlots[Mathf.Clamp(eng.heroes.IndexOf(u), 0, HeroSlots.Length - 1)];
            }
            int n = eng.enemies.Count;
            // a wave with a back row stands in two rows (up to three in each)
            bool hasBack = eng.enemies.Exists(x => x.backRow) && eng.enemies.Exists(x => !x.backRow);
            if (hasBack && eng.enemies.FindAll(x => x.backRow).Count <= 3 && eng.enemies.FindAll(x => !x.backRow).Count <= 3)
                return RowSpot(eng.enemies, u, EnemyFront, EnemyBack);
            bool bossWave = false;
            foreach (var e in eng.enemies) if (e.isBoss) bossWave = true;
            Vector2[] slots;
            if (bossWave && n == 3) slots = new[] { new Vector2(0.60f, 0.72f), new Vector2(0.79f, 0.50f), new Vector2(0.60f, 0.28f) };
            else if (n == 1) slots = new[] { new Vector2(0.74f, 0.50f) };
            else if (n == 2) slots = new[] { new Vector2(0.66f, 0.68f), new Vector2(0.82f, 0.32f) };
            else slots = new[] { new Vector2(0.64f, 0.70f), new Vector2(0.84f, 0.66f), new Vector2(0.74f, 0.28f), new Vector2(0.56f, 0.28f) };
            return slots[Mathf.Clamp(u.slot, 0, slots.Length - 1)];
        }

        void Refresh(UnitView v)
        {
            var u = v.unit;
            v.hp.fillAmount = u.HpRatio;
            v.shield.fillAmount = Mathf.Clamp01(u.shield / Mathf.Max(1, u.maxHp));
            if (v.energy != null) v.energy.fillAmount = u.energy / u.ultCost;
            bool cur = eng.current == u && !u.dead;
            if (v.standing) { }   // the glow behind him shows his turn
            else if (v.chibi == null) v.frame.color = cur ? Color.white : ElementInfo.Color(u.element);
            else { v.chibi.actor.Low = !u.dead && u.HpRatio < 0.3f; v.chibi.actor.Stunned = !u.dead && u.paralyzed > 0; }
            v.glow.color = ElementInfo.Color(u.element) * new Color(1, 1, 1, cur ? 0.85f : 0.4f);
            v.marker.gameObject.SetActive(!u.isHero && u == selected && !u.dead);
            if (v.turnArrow != null) v.turnArrow.gameObject.SetActive(cur && !ended);
            if (u.isHero)
            {
                bool sready = !u.dead && u.cooldown <= 0 && u.sealLeft <= 0;
                if (sready && !v.skillWasReady) SkillReady(v);
                v.skillWasReady = sready;
            }
            if (v.aura != null) v.aura.gameObject.SetActive(u.defending && !u.dead);
            if (v.ultGlow != null)
            {
                bool ready = !u.dead && u.energy >= u.ultCost;
                v.ultGlow.gameObject.SetActive(ready); v.ultRim.gameObject.SetActive(ready);
                if (ready && !v.ultWasReady) { Popup(v, "Ultimate ready!", Cfg.ultimateReadyGlow, 24); AudioManager.I.Sfx("buff"); }
                v.ultWasReady = ready;
            }
            if (v.reachShade != null)
            {
                // a melee hero can't reach the back row while the front row stands: those enemies dim on its turn
                var actor = eng.current;
                bool far = !u.dead && !ended && !auto && actor != null && actor.isHero && !actor.dead && !eng.CanTarget(actor, ActionKind.Attack, u);
                var dim = far ? new Color(0.42f, 0.4f, 0.44f, 1f) : Color.white;   // a figure darkens; a card gets the shade
                if (v.chibi != null) v.chibi.color = v.chibiTint * dim;
                else if (v.standing) v.art.color = u.Tint * dim;
                v.reachShade.gameObject.SetActive(far && v.chibi == null && !v.standing);
            }
            bool weak = !u.isHero && eng.current != null && eng.current.isHero && ElementInfo.Beats(eng.current.element, u.element);
            v.weak.gameObject.SetActive(weak && !u.dead);
            StatusIcons(v);
        }

        /// <summary>One icon per status: taunt, guard, enraged, poison (turns), paralyzed, counter, and a stat icon with a green or red arrow per buff.</summary>
        void StatusIcons(UnitView v)
        {
            var u = v.unit;
            var list = new List<string>();
            if (!u.dead)
            {
                if (u.taunt > 0) list.Add("st_taunt|" + u.taunt);
                if (u.defending) list.Add("st_guard|");
                if (u.enraged) list.Add("st_enraged|");
                if (u.poisonTurns > 0) list.Add("st_poison|" + u.poisonTurns);
                if (u.paralyzed > 0) list.Add("st_paralyze|" + u.paralyzed);
                if (u.sealLeft > 0) list.Add("st_seal|" + u.sealLeft);
                if (u.ultSealed > 0) list.Add("st_ultseal|" + u.ultSealed);
                if (u.wardTurns > 0) list.Add("st_ward|" + u.wardTurns);
                if (u.regrowth.Count > 0) list.Add((Game.DB.MenuIcon("st_regrow") != null ? "st_regrow|" : "st_hp|") + u.RegrowTurns);
                if (u.Burning) list.Add("st_burn|" + u.burnStacks);
                if (u.fireKissTurns > 0) list.Add((Game.DB.MenuIcon("st_firekiss") != null ? "st_firekiss|" : "st_burn|") + u.fireKissTurns);   // Fire-kissed (Cuica); the Burn icon until it gets its own
                if (u.counter) list.Add("st_counter|");
                foreach (var b in u.buffs) list.Add("st_" + b.stat.ToString().ToLowerInvariant() + "|" + b.turns + "|" + (b.value > 0 ? "up" : "down"));
            }
            string key = string.Join(",", list.ToArray());
            if (key == v.statusKey) return;
            v.statusKey = key;
            for (int i = v.status.childCount - 1; i >= 0; i--) { var old = v.status.GetChild(i).gameObject; old.SetActive(false); old.transform.SetParent(null, false); Object.Destroy(old); }
            if (list.Count == 0) return;
            float size = Mathf.Min(38f, (v.width - 12f) / list.Count - 3f);
            foreach (var entry in list)
            {
                var parts = entry.Split('|');
                var cell = UI.Node("S", v.status);
                UI.Size(cell, size, size);
                var ic = UI.Image(cell, Color.white, Game.DB.MenuIcon(parts[0]), "Icon");
                ic.preserveAspect = true; ic.raycastTarget = false;
                UI.Fill(ic.rectTransform);
                if (parts.Length > 2)
                {
                    var ar = UI.Image(cell, Color.white, Game.DB.MenuIcon(parts[2] == "up" ? "st_up" : "st_down"), "Arrow");
                    ar.preserveAspect = true; ar.raycastTarget = false;
                    UI.Place(ar.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(4, 4), new Vector2(size * 0.55f, size * 0.55f));
                }
                if (parts.Length > 1 && parts[1] != "")
                {
                    var n = UI.Text(cell, parts[1], Mathf.RoundToInt(size * 0.46f), Color.white, TextAnchor.LowerRight, false, FontStyle.Bold);
                    n.raycastTarget = false;
                    UI.Fill(n.rectTransform, 0, -4, -2, 0);
                    UI.Shadow(n, 2);
                }
            }
        }

        void RefreshAll()
        {
            foreach (var v in views.Values) Refresh(v);
            waveText.text = StageLabel + "    Wave " + (eng.wave + 1) + "/" + eng.WaveCount + " · Turn " + Mathf.Max(1, eng.round);
            UI.Clear(timeline);
            var order = eng.TurnOrder(10);
            for (int i = 0; i < order.Count; i++)
            {
                var u = order[i];
                float s = i == 0 ? 100 : 78;
                var holder = UI.Image(timeline, UI.Panel1, UI.RoundedSmall, "T");
                UI.Size(holder, s, s);
                var pb = Widgets.PortraitBox(holder.transform, u.Art, u.Tint);
                UI.Fill(pb.rectTransform, 5, 5, 5, 5);
                // trim over the portrait edge: gold for whoever acts now, else jade (ally) or red (enemy)
                var tt0 = UI.Image(holder.transform, i == 0 ? UI.GoldBright : u.isHero ? UI.JadeBright : (Color)new Color32(230, 70, 60, 255), UI.TrimSmall, "Side");
                UI.Fill(tt0.rectTransform);
                if (i < 2)
                {
                    var tag = UI.Image(holder.transform, i == 0 ? (Color)UI.Gold : new Color(0.091f, 0.076f, 0.064f, 0.9f), UI.Pill, "Tag");
                    tag.raycastTarget = false;
                    UI.Place(tag.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(i == 0 ? 76 : 62, 24));
                    var tt = UI.Text(tag.transform, i == 0 ? "NOW" : "NEXT", i == 0 ? 17 : 15, i == 0 ? (Color)new Color32(58, 26, 0, 255) : Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    UI.Fill(tt.rectTransform);
                }
                if (i == 0 && order.Count > 1)
                {
                    // a chevron after the acting fighter: everything to its right waits in line
                    var ch = UI.Image(timeline, new Color(1, 1, 1, 0.55f), UI.Triangle, "Then");
                    UI.Size(ch, 18, 26); ch.raycastTarget = false;
                }
                var ei = UI.ElementIcon(holder.transform, u.element, i == 0 ? 30 : 24);
                ei.raycastTarget = false;
                UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(3, -3), new Vector2(i == 0 ? 30 : 24, i == 0 ? 30 : 24));
            }
        }

        // ---------- input ----------

        void Select(BattleUnit u)
        {
            if (u.dead) return;
            var actor = eng.current;
            if (actor != null && actor.isHero && !actor.dead && !ended
                && !eng.CanTarget(actor, ActionKind.Attack, u) && !eng.CanTarget(actor, ActionKind.Skill, u) && !eng.CanTarget(actor, ActionKind.Ultimate, u))
            {
                // a melee hero can't reach the back row while the enemy front row stands
                AudioManager.I.Sfx("debuff");
                GameRoot.I.Toast(actor.hero.ShortName + " fights up close: clear the front row first");
                return;
            }
            selected = u;
            AudioManager.I.Sfx("click");
            RefreshAll();
        }

        void Choose(int kind)
        {
            if (!waiting) return;
            var u = eng.current;
            var k = (ActionKind)kind;
            if (required >= 0 && kind != required && Tutorial.Active) { AudioManager.I.Sfx("debuff"); return; } // the lesson asks for one move
            if (!eng.CanUse(u, k)) { AudioManager.I.Sfx("debuff"); return; }
            if (BattleEngine.SingleTarget(u, k) && (selected == null || !eng.CanTarget(u, k, selected)))
            {
                // the move can't reach the chosen enemy: it goes for the nearest one it can reach instead
                var to = eng.DefaultTarget(u, k);
                if (to != null && selected != null && !selected.dead) GameRoot.I.Toast("Out of reach: aiming at " + to.name);
                selected = to;
                RefreshAll();
            }
            chosen = kind;
        }

        void ToggleAuto()
        {
            if (coachStep >= 0 && coachStep < 5 && Tutorial.Active) { GameRoot.I.Toast("Finish Tezca's lesson first"); return; }
            if (coachStep >= 0) CoachDone(true);
            auto = !auto;
            SetStyle(autoBtn, auto);
        }

        void ToggleFast()
        {
            fast = !fast;
            SetStyle(fastBtn, fast);
        }

        static void SetStyle(Button b, bool on)
        {
            UI.SetStyle(b, on ? BtnStyle.Gold : BtnStyle.Dark);
        }

        Button retreatBtn;
        public override bool LockModals { get { return ended; } }

        public override void OnKey(KeyCode k)
        {
            // Escape, and Android's Back button, asks to retreat
            if (k == KeyCode.Escape && !ended && retreatBtn != null && retreatBtn.interactable && retreatBtn.gameObject.activeInHierarchy) { retreatBtn.onClick.Invoke(); return; }
            if (k == KeyCode.Alpha1) Choose(0);
            if (k == KeyCode.Alpha2) Choose(1);
            if (k == KeyCode.Alpha3) Choose(2);
            if (k == KeyCode.Alpha4) Choose(3);
        }

        // ---------- loop ----------

        IEnumerator Wait(float seconds)
        {
            float t = 0;
            while (t < seconds / Speed) { if (!GameRoot.I.ModalOpen) t += Time.unscaledDeltaTime; yield return null; }
        }

        IEnumerator Loop()
        {
            yield return StartWave();
            while (!ended)
            {
                while (GameRoot.I.ModalOpen) yield return null;
                var step = eng.Advance();
                if (step == BattleStep.WaveCleared) { yield return Wait(0.6f); yield return StartWave(); continue; }
                if (step == BattleStep.Victory || step == BattleStep.Defeat) { yield return End(step == BattleStep.Victory); yield break; }
                var u = eng.current;
                if (selected == null || selected.dead) selected = eng.DefaultTarget(u.isHero ? u : null);
                RefreshAll();
                if (eng.turnStart.Count > 0) { yield return PlayEvents(new List<BattleEvent>(eng.turnStart)); RefreshAll(); }
                List<BattleEvent> events;
                if (step == BattleStep.HeroTurn)
                {
                    whoText.text = u.hero.displayName;
                    if (!auto)
                    {
                        if (coachStep >= 0 && Tutorial.Active) CoachTurn(u); else required = -1;
                        ShowActions(u);
                        waiting = true; chosen = -1;
                        while (chosen < 0 && !auto) yield return null;
                        waiting = false;
                        SetActionsVisible(false);
                        if (coachStep >= 0) CoachDone(false);
                    }
                    ActionKind kind;
                    BattleUnit target = selected;
                    if (chosen < 0) { yield return Wait(0.35f); kind = eng.AutoAction(u, out target); }
                    else kind = (ActionKind)chosen;
                    events = eng.HeroAct(u, kind, target);
                }
                else
                {
                    whoText.text = "<color=#ff9a8a>" + u.name + "</color>";
                    hintText.text = "";
                    yield return Wait(Cfg.turnDelay);
                    events = eng.EnemyAct(u);
                }
                yield return PlayEvents(events);
                eng.EndTurn(u);
                RefreshAll();
                yield return Wait(0.25f);
            }
        }

        bool entered;

        IEnumerator StartWave()
        {
            foreach (var v in new List<UnitView>(views.Values))
                if (!v.unit.isHero) { Object.Destroy(v.rt.gameObject); views.Remove(v.unit.uid); }
            eng.NextWave();
            foreach (var e in eng.enemies) AddView(e);
            if (!entered)
            {
                // the first wave: the chibi heroes leap in
                entered = true;
                foreach (var hv in views.Values) if (hv.chibi != null && !hv.unit.dead) hv.chibi.actor.Play("entrance");
            }
            selected = eng.DefaultTarget(null);
            RefreshAll();
            BattleUnit boss = null;
            foreach (var e in eng.enemies) if (e.isBoss) boss = e;
            Banner(boss != null ? "Wave " + (eng.wave + 1) + " · " + boss.name : "Wave " + (eng.wave + 1), boss != null);
            AudioManager.I.Sfx(boss != null ? "boss" : "wave");
            yield return Wait(1.1f);
        }

        void ShowActions(BattleUnit u)
        {
            SetActionsVisible(true);
            hintText.text = UI.ByDevice("Tap an enemy to target, hold a move or fighter for details. ", "Tap an enemy to target. Keys 1-4. Hold for details. ") + "Guard: " + Mathf.RoundToInt(Cfg.defendDamageReduction * 100) + "% less damage until your next turn, +" + Cfg.energyOnDefend + " energy.";
            skillLabel.text = u.hero.skill.name;
            ultLabel.text = u.hero.ultimate.name;
            skillShade.gameObject.SetActive(u.cooldown > 0 || u.sealLeft > 0);
            skillCd.text = u.sealLeft > 0 ? "Sealed\n" + u.sealLeft : u.cooldown.ToString();
            skillCd.color = u.sealLeft > 0 ? UI.Amethyst : UI.Parchment;
            UnitView me;
            if (views.TryGetValue(u.uid, out me) && me.skillJustReady && u.cooldown <= 0) { me.skillJustReady = false; PulseButton(skillBtn, ElementInfo.Color(u.element)); }
            skillBtn.transform.parent.GetComponentsInChildren<UIGradient>(true)[0].top = ElementInfo.Color(u.element);
            skillBtn.GetComponent<Image>().SetVerticesDirty();
            ultFill.fillAmount = u.energy / u.ultCost;
            ultBtn.GetComponent<Image>().color = eng.CanUse(u, ActionKind.Ultimate) ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1);
            if (ultSun != null) ultSun.gameObject.SetActive(eng.CanUse(u, ActionKind.Ultimate));
        }

        // ---------- events ----------

        IEnumerator PlayEvents(List<BattleEvent> events)
        {
            int damageInRow = 0;
            foreach (var e in events)
            {
                UnitView tv = e.target != null && views.ContainsKey(e.target.uid) ? views[e.target.uid] : null;
                UnitView sv = e.source != null && views.ContainsKey(e.source.uid) ? views[e.source.uid] : null;
                Color col = e.effect != null ? e.effect.color : ElementInfo.Color(e.element);
                switch (e.type)
                {
                    case BattleEventType.Lunge:
                        if (sv != null) yield return sv.chibi != null ? ChibiLunge(sv) : Lunge(sv);
                        damageInRow = 0;
                        break;
                    case BattleEventType.SkillCast:
                        if (e.effect != null) AudioManager.I.PlayEffect(e.effect); else AudioManager.I.Sfx("skill");
                        if (e.source != null) VoiceLines.Skill(e.source.isHero ? e.source.hero : e.source.enemy != null ? e.source.enemy.bossHero : null);   // his recorded skill line
                        if (sv != null) { Popup(sv, e.text, UI.GoldLight, 28); CastCharge(sv, col); if (sv.chibi != null) { sv.chibi.actor.Play("skill"); sv.chibiFx.Play("skill"); } }
                        yield return Wait(0.32f);
                        break;
                    case BattleEventType.UltimateCast:
                        yield return CutIn(e.source, e.text);
                        if (sv != null && sv.chibi != null) { sv.chibi.actor.Play("ultimate"); sv.chibiFx.Play("ultimate"); }
                        Flash(); Shake(0.8f);
                        break;
                    case BattleEventType.BossSpecial:
                        if (e.source != null && e.source.enemy != null && e.source.enemy.bossHero != null && Cfg.heroBossCutIn)
                        {
                            var bh = e.source.enemy.bossHero;
                            yield return CutInArt(e.source.Art, e.source.Tint, e.source.name, e.text, e.source.element, bh.ultimate.effect, true);
                            Flash(); Shake(0.6f);
                        }
                        else
                        {
                            Banner(e.text, true);
                            AudioManager.I.Sfx("boss");
                            yield return Wait(0.5f);
                        }
                        break;
                    case BattleEventType.Defend:
                        if (tv == null) break;
                        if (e.effect != null) AudioManager.I.PlayEffect(e.effect); else AudioManager.I.Sfx("shield");
                        Burst(tv, col, e.effect);
                        if (tv.chibi != null) tv.chibi.actor.Play("guard");
                        Popup(tv, "Guard  +" + e.amount + " energy", new Color32(191, 228, 255, 255), 26);
                        Refresh(tv);
                        yield return Wait(0.35f);
                        break;
                    case BattleEventType.Trait:
                        if (tv != null) Popup(tv, e.text, new Color32(255, 170, 120, 255), 26);
                        AudioManager.I.Sfx("debuff");
                        yield return Wait(0.25f);
                        break;
                    case BattleEventType.Damage:
                        if (tv == null) break;
                        Burst(tv, col, e.effect);
                        Popup(tv, e.amount + (e.crit ? "!" : "") + (e.weak ? "  WEAK" : "") + (e.guarded ? "  GUARD" : ""), e.crit ? new Color32(255, 208, 74, 255) : e.guarded ? new Color32(191, 228, 255, 255) : e.resisted ? new Color32(170, 170, 187, 255) : (Color32)Color.white, e.crit ? 44 : 34);
                        if (e.guarded && tv.aura != null) PulseAura(tv);
                        if (e.effect != null && !string.IsNullOrEmpty(e.effect.soundKey) && e.effect.soundKey != "hit") AudioManager.I.PlayEffect(e.effect);
                        AudioManager.I.Sfx(e.crit ? "crit" : "hit");
                        Haptics.Hit(e.crit);
                        if (e.weak) AudioManager.I.Sfx("weak");
                        if (tv.chibi != null) tv.chibi.actor.Play(e.guarded ? "guard" : "hurt"); else Hurt(tv);
                        if (e.target != null && e.target.isHero && !e.target.dead) VoiceLines.Hit(e.target.hero);   // now and then, with a cooldown
                        Impact(tv, sv, col, e.crit, e.weak);
                        AudioManager.I.Sfx("impact", e.crit ? 0.85f : Random.Range(0.95f, 1.1f));
                        if (e.crit || (e.effect != null && e.effect.screenShake > 0.3f)) Shake(e.effect != null ? e.effect.screenShake : 0.4f);
                        Refresh(tv);
                        damageInRow++;
                        // hit-stop: a beat's pause makes the blow land
                        if (damageInRow == 1 || e.crit) yield return Wait(e.crit ? 0.1f : 0.05f);
                        yield return Wait(damageInRow > 1 ? 0.12f : 0.08f);
                        break;
                    case BattleEventType.Heal:
                        if (tv == null) break;
                        Burst(tv, col, null); Rising(tv, UI.Green, false, 7); Popup(tv, "+" + e.amount, UI.Green, 32); AudioManager.I.Sfx("heal"); Refresh(tv);
                        Cheer(tv, e);
                        yield return Wait(0.06f);
                        break;
                    case BattleEventType.Shield:
                        if (tv == null) break;
                        Popup(tv, "Shield " + e.amount, new Color32(191, 228, 255, 255), 26); AudioManager.I.Sfx("shield"); Refresh(tv);
                        yield return Wait(0.05f);
                        break;
                    case BattleEventType.Buff:
                        if (tv == null) break;
                        Popup(tv, e.text + (e.amount > 0 ? " ↑" : " ↓"), new Color32(255, 176, 224, 255), 22);
                        Rising(tv, e.amount > 0 ? new Color32(126, 224, 160, 255) : new Color32(255, 120, 110, 255), true, 4, e.amount < 0);
                        AudioManager.I.Sfx(e.amount > 0 ? "buff" : "debuff"); Refresh(tv);
                        if (e.amount > 0) Cheer(tv, e);
                        break;
                    case BattleEventType.Taunt:
                        if (tv != null) Popup(tv, "TAUNT", new Color32(255, 224, 138, 255), 26);
                        break;
                    case BattleEventType.Death:
                        if (e.target != null && e.target.isHero) VoiceLines.KO(e.target.hero);
                        if (tv != null) Die(tv);
                        break;
                    case BattleEventType.Revive:   // Aurelian's full-Ascension Ultimate brings a fallen ally back
                        if (tv != null)
                        {
                            var rg = tv.group; var rr = tv.rt;
                            if (tv.chibi != null) { rg.alpha = 1f; tv.chibi.actor.Play("revive"); }   // he was lying there, not faded out
                            else UI.Tween(0.5f / Speed, k => { if (rg == null) return; rg.alpha = k; rr.localScale = Vector3.one * (0.9f + 0.1f * k); });
                            rg.blocksRaycasts = true;
                            Popup(tv, "+" + e.amount, UI.Green, 32); AudioManager.I.Sfx("heal"); Refresh(tv);
                        }
                        yield return Wait(0.3f);
                        break;
                }
            }
            yield return Wait(0.2f);
        }

        /// <summary>A chibi's attack: he winds up and springs in (his own move, the view stays put); the blow lands at ImpactAt.</summary>
        IEnumerator ChibiLunge(UnitView v)
        {
            AudioManager.I.Sfx("swing");
            v.chibi.actor.Play("attack");
            yield return Wait(v.chibi.actor.ImpactAt);
        }

        /// <summary>A chibi hero healed or buffed by someone else cheers, if he isn't busy with another move.</summary>
        void Cheer(UnitView tv, BattleEvent e)
        {
            if (tv.chibi == null || tv.unit.dead || e.source == e.target || tv.chibi.actor.Action != "") return;
            tv.chibi.actor.Play("cheer");
        }

        IEnumerator Lunge(UnitView v)
        {
            AudioManager.I.Sfx("swing");
            float dir = v.unit.isHero ? 1 : -1;
            float d = 0.22f / Speed, t = 0;
            while (t < d)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(t / d) * Mathf.PI);
                v.home = new Vector2(dir * 90 * k, 0);
                v.rt.localScale = Vector3.one * (1 + 0.06f * k);
                yield return null;
            }
            v.home = Vector2.zero;
            v.rt.localScale = Vector3.one;
        }

        /// <summary>A blow landing: a white flash on the portrait, a shockwave ring, a slash streak (two on a crit) and a knock back.</summary>
        void Impact(UnitView tv, UnitView sv, Color c, bool crit, bool weak)
        {
            if (tv.chibi == null && !tv.standing)
            {
                // a white flash over the card (a chibi flashes in his own shader instead)
                var frame = tv.frame != null ? tv.frame.rectTransform : tv.rt;
                var white = UI.Image(frame, Color.white, UI.Rounded, "HitFlash");
                UI.Fill(white.rectTransform, 4, 4, 4, 4); white.raycastTarget = false;
                UI.Tween(0.16f, k => { if (white != null) white.color = new Color(1, 1, 1, 0.75f * (1 - k)); }, () => { if (white != null) Object.Destroy(white.gameObject); });
            }
            var ring = UI.Image(tv.rt, c, UI.Ring, "Shock");
            ring.raycastTarget = false;
            ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
            float big = crit ? 360 : weak ? 290 : 230;
            UI.Tween(0.32f / Speed, k =>
            {
                if (ring == null) return;
                ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(50, big, UI.EaseOut(k));
                ring.color = new Color(Mathf.Min(1, c.r + 0.4f), Mathf.Min(1, c.g + 0.4f), Mathf.Min(1, c.b + 0.4f), 0.9f * (1 - k));
            }, () => { if (ring != null) Object.Destroy(ring.gameObject); });
            for (int i = 0; i < (crit ? 2 : 1); i++)
            {
                var sl = UI.Image(tv.rt, Color.white, UI.Pill, "Slash");
                sl.raycastTarget = false;
                sl.rectTransform.anchorMin = sl.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
                sl.rectTransform.localEulerAngles = new Vector3(0, 0, (i == 0 ? 35 : -35) + Random.Range(-8f, 8f));
                float delay = i * 0.06f;
                UI.Tween((0.2f + delay) / Speed, k =>
                {
                    if (sl == null) return;
                    float q = Mathf.Clamp01((k * (0.2f + delay) - delay) / 0.2f);
                    sl.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(20, tv.w * 1.5f, UI.EaseOut(q)), Mathf.Lerp(14, 4, q));
                    sl.color = new Color(1, 1, 0.92f, q <= 0 ? 0 : 1 - q * q);
                }, () => { if (sl != null) Object.Destroy(sl.gameObject); });
            }
            float dir = tv.unit.isHero ? -1 : 1;
            float push = crit ? 46 : 26;
            UI.Tween(0.24f / Speed, k => { if (tv.rt != null) tv.knock = new Vector2(dir * push * Mathf.Sin(Mathf.PI * Mathf.Sqrt(k)) * (1 - k * 0.3f), 0); }, () => tv.knock = Vector2.zero);
        }

        /// <summary>The caster gathers power: sparks rush in, a ring rises at their feet and they swell for a moment.</summary>
        void CastCharge(UnitView v, Color c)
        {
            float d = 0.3f / Speed;
            for (int i = 0; i < 10; i++)
            {
                var p = UI.Image(v.rt, c, UI.Circle, "Charge");
                p.raycastTarget = false;
                p.rectTransform.anchorMin = p.rectTransform.anchorMax = new Vector2(0.5f, 0.6f);
                float s = Random.Range(10f, 20f);
                p.rectTransform.sizeDelta = new Vector2(s, s);
                float ang = i * Mathf.PI * 2 / 10 + Random.Range(-0.2f, 0.2f), dist = Random.Range(170f, 240f);
                var from = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
                UI.Tween(d, k =>
                {
                    if (p == null) return;
                    p.rectTransform.anchoredPosition = from * (1 - UI.EaseOut(k));
                    p.color = new Color(Mathf.Min(1, c.r + 0.3f), Mathf.Min(1, c.g + 0.3f), Mathf.Min(1, c.b + 0.3f), Mathf.Sin(k * Mathf.PI));
                }, () => { if (p != null) Object.Destroy(p.gameObject); });
            }
            var ring = UI.Image(v.rt, c, UI.Ring, "CastRing");
            ring.raycastTarget = false;
            ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0.5f, 0.1f);
            UI.Tween(d * 1.6f, k =>
            {
                if (ring == null) return;
                ring.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(v.w * 1.4f, v.w * 0.6f, k), Mathf.Lerp(60, 26, k));
                ring.rectTransform.anchoredPosition = new Vector2(0, Mathf.Lerp(0, v.h * 0.9f, UI.EaseOut(k)));
                ring.color = new Color(c.r, c.g, c.b, 1 - k);
            }, () => { if (ring != null) Object.Destroy(ring.gameObject); });
            var rt = v.rt;
            UI.Tween(d * 1.4f, k => { if (rt != null) rt.localScale = Vector3.one * (1 + 0.12f * Mathf.Sin(Mathf.PI * k)); }, () => { if (rt != null) rt.localScale = Vector3.one; });
        }

        /// <summary>Small shapes drifting up (heals, buffs) or down (debuffs) from a fighter.</summary>
        void Rising(UnitView v, Color c, bool arrows, int n, bool down = false)
        {
            for (int i = 0; i < n; i++)
            {
                var p = UI.Image(v.rt, c, arrows ? UI.Triangle : UI.Circle, "Rise");
                p.raycastTarget = false;
                p.rectTransform.anchorMin = p.rectTransform.anchorMax = new Vector2(0.5f, down ? 0.85f : 0.25f);
                float s = arrows ? 30 : Random.Range(10f, 18f);
                p.rectTransform.sizeDelta = new Vector2(s, arrows ? s * 1.1f : s);
                if (arrows) p.rectTransform.localEulerAngles = new Vector3(0, 0, down ? -90 : 90);
                float x = Random.Range(-v.w * 0.4f, v.w * 0.4f), delay = i * 0.08f, rise = Random.Range(120f, 200f) * (down ? -1 : 1);
                float d = (0.6f + delay) / Mathf.Sqrt(Speed);
                UI.Tween(d, k =>
                {
                    if (p == null) return;
                    float q = Mathf.Clamp01((k * (0.6f + delay) - delay) / 0.6f);
                    p.rectTransform.anchoredPosition = new Vector2(x, rise * UI.EaseOut(q));
                    p.color = new Color(c.r, c.g, c.b, q <= 0 ? 0 : Mathf.Sin(q * Mathf.PI));
                }, () => { if (p != null) Object.Destroy(p.gameObject); });
            }
        }

        /// <summary>The skill is off cooldown: a two-ring flare, a burst of light and a banner over the hero.</summary>
        void SkillReady(UnitView v)
        {
            v.skillJustReady = true;
            var c = ElementInfo.Color(v.unit.element);
            for (int i = 0; i < 2; i++)
            {
                var ring = UI.Image(v.rt, i == 0 ? UI.Gold : c, UI.Ring, "ReadyRing");
                ring.raycastTarget = false;
                ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0.5f, 0.6f);
                float delay = i * 0.12f;
                UI.Tween(0.7f + delay, k =>
                {
                    if (ring == null) return;
                    float q = Mathf.Clamp01((k * (0.7f + delay) - delay) / 0.7f);
                    ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(v.w * 0.5f, v.w * 2.2f, UI.EaseOut(q));
                    ring.color = new Color(ring.color.r, ring.color.g, ring.color.b, q <= 0 ? 0 : 1 - q);
                }, () => { if (ring != null) Object.Destroy(ring.gameObject); });
            }
            Burst(v, UI.Gold, null);
            Rising(v, UI.GoldLight, false, 8);
            Popup(v, "Skill ready!", UI.Gold, 30);
            AudioManager.I.Sfx("ready");
        }

        /// <summary>A button that has just become usable bounces and throws off a ring.</summary>
        void PulseButton(Button b, Color c)
        {
            if (b == null) return;
            var rt = b.GetComponent<RectTransform>();
            var ring = UI.Image(rt, c, UI.Ring, "Pulse");
            ring.raycastTarget = false;
            UI.Fill(ring.rectTransform);
            UI.Tween(0.7f, k =>
            {
                if (rt == null) return;
                rt.localScale = Vector3.one * (1 + 0.18f * Mathf.Sin(Mathf.PI * Mathf.Min(1, k * 2)) );
                if (ring != null) { ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.9f, UI.EaseOut(k)); ring.color = new Color(c.r, c.g, c.b, 1 - k); }
            }, () => { if (rt != null) rt.localScale = Vector3.one; if (ring != null) Object.Destroy(ring.gameObject); });
        }

        void Popup(UnitView v, string s, Color c, int size)
        {
            var t = UI.Text(fx, s, size, c, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Shadow(t, 3);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rt = t.rectTransform;
            rt.SetParent(v.rt, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.75f);
            rt.sizeDelta = new Vector2(400, 60);
            var start = new Vector2(Random.Range(-30f, 30f), 0);
            rt.anchoredPosition = start;
            UI.Tween(1f / Mathf.Sqrt(Speed), k =>
            {
                if (t == null) return;
                rt.anchoredPosition = start + new Vector2(0, 90 * UI.EaseOut(k));
                float sc = k < 0.15f ? Mathf.Lerp(0.6f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 1f, (k - 0.15f) * 3);
                rt.localScale = Vector3.one * sc;
                t.color = new Color(c.r, c.g, c.b, k > 0.6f ? 1 - (k - 0.6f) / 0.4f : 1);
            }, () => { if (t != null) Object.Destroy(t.gameObject); });
        }

        void Burst(UnitView v, Color c, BattleEffect fxData)
        {
            float scale = fxData != null ? fxData.burstScale : 1.4f;
            float dur = (fxData != null ? fxData.duration : 0.5f) / Speed;
            int particles = fxData != null ? fxData.particles : 8;
            var b = UI.Image(v.rt, c, UI.Soft, "Burst");
            b.rectTransform.anchorMin = b.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
            b.rectTransform.sizeDelta = new Vector2(80, 80);
            UI.Tween(dur, k =>
            {
                if (b == null) return;
                b.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(80, 260 * scale, UI.EaseOut(k));
                b.color = new Color(Mathf.Min(1, c.r + 0.3f), Mathf.Min(1, c.g + 0.3f), Mathf.Min(1, c.b + 0.3f), 1 - k);
            }, () => { if (b != null) Object.Destroy(b.gameObject); });
            for (int i = 0; i < particles; i++)
            {
                var p = UI.Image(v.rt, c, UI.Circle, "Spark");
                p.rectTransform.anchorMin = p.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
                float s = Random.Range(8f, 18f);
                p.rectTransform.sizeDelta = new Vector2(s, s);
                float ang = Random.Range(0f, Mathf.PI * 2), dist = Random.Range(80f, 180f) * scale;
                var dirv = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
                UI.Tween(dur * 1.2f, k =>
                {
                    if (p == null) return;
                    p.rectTransform.anchoredPosition = dirv * UI.EaseOut(k);
                    p.color = new Color(c.r, c.g, c.b, 1 - k);
                }, () => { if (p != null) Object.Destroy(p.gameObject); });
            }
            if (fxData != null && fxData.screenFlash) Flash();
        }

        void Hurt(UnitView v)
        {
            var art = v.art;
            var baseColor = v.unit.Tint;
            // shake sideways only: the portrait box is stretched inside its frame, so its anchored position rests at zero
            var box = (RectTransform)art.transform.parent;
            UI.Tween(0.3f, k =>
            {
                if (art == null || box == null) return;
                art.color = Color.Lerp(new Color(1f, 0.35f, 0.35f, 1), baseColor, k);
                box.anchoredPosition = new Vector2(Mathf.Sin(k * 30) * 8 * (1 - k), 0);
            }, () => { if (box != null) box.anchoredPosition = Vector2.zero; });
        }

        void Die(UnitView v)
        {
            if (v.chibi != null)
            {
                // a chibi falls and stays lying, greyed, instead of fading away
                v.chibi.actor.Play("downed");
                v.group.blocksRaycasts = false;
                if (v.unit == selected) selected = null;
                return;
            }
            var g = v.group; var rt = v.rt;
            UI.Tween(0.6f / Speed, k => { if (g == null) return; g.alpha = 1 - k; rt.localScale = Vector3.one * (1 - 0.1f * k); });
            g.blocksRaycasts = false;
            if (v.unit == selected) selected = null;
        }

        void Shake(float amount)
        {
            if (Settings.ReduceMotion) amount *= 0.25f;
            shakeAmount = Mathf.Max(shakeAmount, 24 * amount);
            shakeTime = 0.35f;
        }

        void Flash()
        {
            var f = UI.Image(fx, Color.white, UI.White, "Flash");
            UI.Fill(f.rectTransform);
            float peak = Settings.ReduceMotion ? 0.15f : 0.85f;
            UI.Tween(0.4f, k => { if (f != null) f.color = new Color(1, 1, 1, peak * (1 - k)); }, () => { if (f != null) Object.Destroy(f.gameObject); });
        }

        void Banner(string text, bool small)
        {
            var t = UI.Text(fx, text, small ? 56 : 96, new Color32(255, 243, 200, 255), TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Outline(t, new Color(0.9f, 0.6f, 0.2f, 0.8f), 3);
            UI.Place(t.rectTransform, new Vector2(0.5f, small ? 0.75f : 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1800, 140));
            UI.Tween(1.3f, k =>
            {
                if (t == null) return;
                float a = k < 0.2f ? k / 0.2f : k > 0.8f ? (1 - k) / 0.2f : 1;
                t.color = new Color(1, 0.95f, 0.78f, a);
                t.rectTransform.localScale = Vector3.one * (k < 0.2f ? Mathf.Lerp(1.4f, 1f, k / 0.2f) : 1);
            }, () => { if (t != null) Object.Destroy(t.gameObject); });
        }

        // ultimate cut-ins and videos: shared with the 3D battle (UltimateShow)
        IEnumerator CutIn(BattleUnit u, string ultName) { return ults.Hero(fx, u, ultName); }
        IEnumerator CutInArt(Sprite artSprite, Color tint, string whoName, string ultName, Element element, BattleEffect effect, bool enemy) { return ults.Art(fx, artSprite, tint, whoName, ultName, element, effect, enemy); }
        void PrepareUltimateVideos() { ults.Prepare(eng.heroes, StageLabel); }
        void DisposeUltimateVideos() { ults.Dispose(); }

        // ---------- defend aura ----------

        BattleEffect DefendFx { get { return Cfg.defendEffect; } }

        static Sprite AuraFill(AuraShape s) { return s == AuraShape.Hexagon ? UI.Hexagon : s == AuraShape.Ring ? UI.Ring : UI.Circle; }
        static Sprite AuraEdge(AuraShape s) { return s == AuraShape.Hexagon ? UI.HexRing : UI.Ring; }

        void BuildAura(UnitView v)
        {
            if (!v.unit.isHero) return;
            var fxd = DefendFx;
            if (fxd != null && !fxd.showAura) return;
            var shape = fxd != null ? fxd.auraShape : AuraShape.Bubble;
            float size = Mathf.Max(v.w, v.h) * (fxd != null ? fxd.auraScale : 1.15f);
            v.aura = UI.Image(v.rt, Color.white, AuraFill(shape), "DefendAura");
            UI.Place(v.aura.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -v.h / 2), new Vector2(size, size));
            v.aura.raycastTarget = false;
            v.auraRim = UI.Image(v.aura.transform, Color.white, AuraEdge(shape), "Rim");
            UI.Fill(v.auraRim.rectTransform);
            v.auraRim.gameObject.SetActive(fxd == null || fxd.auraRim);
            v.aura.gameObject.SetActive(false);
        }

        void AnimateAura(UnitView v, float t)
        {
            var fxd = DefendFx;
            Color c = fxd != null ? fxd.color : new Color(0.6f, 0.85f, 1f, 1f);
            float op = fxd != null ? fxd.auraOpacity : 0.55f;
            float speed = fxd != null ? fxd.auraPulseSpeed : 2f;
            float grow = fxd != null ? fxd.auraPulseSize : 0.06f;
            float k = speed > 0 ? 0.5f + 0.5f * Mathf.Sin(t * speed * Mathf.PI * 2f) : 0.5f;
            bool ringOnly = fxd != null && fxd.auraShape == AuraShape.Ring;
            v.aura.color = new Color(c.r, c.g, c.b, ringOnly ? op : op * Mathf.Lerp(0.35f, 0.55f, k));
            v.auraRim.color = new Color(Mathf.Min(1, c.r + 0.25f), Mathf.Min(1, c.g + 0.25f), Mathf.Min(1, c.b + 0.25f), Mathf.Clamp01(op * 1.6f));
            v.aura.rectTransform.localScale = Vector3.one * (1f + grow * k);
        }

        void PulseAura(UnitView v)
        {
            var a = v.aura;
            UI.Tween(0.25f, k => { if (a != null) a.rectTransform.localScale = Vector3.one * (1.18f - 0.18f * k); });
        }

        // ---------- end ----------

        IEnumerator End(bool won)
        {
            if (coachStep >= 0 || Coaching) CoachDone(true);
            ended = true;
            SetActionsVisible(false);
            bool quiet = won && eng.Yielded;   // the story takes over (11-27): no fanfare
            Banner(eng.EndText(won), quiet);
            if (won) UltimateShow.MissionWon();   // mission over: the next one (even this stage again) shows the videos again
            if (!quiet) AudioManager.I.Sfx(won ? "victory" : "defeat");
            if (won && !quiet)
            {
                foreach (var hv in views.Values) if (hv.chibi != null && !hv.unit.dead) hv.chibi.actor.Play("victory");
                var alive = eng.heroes.FindAll(h => h != null && !h.dead && h.hero != null);
                if (alive.Count > 0) VoiceLines.Win(alive[Random.Range(0, alive.Count)].hero);
            }
            yield return new WaitForSecondsRealtime(1.4f);
            yield return outcome.Finish(won);   // rewards and results (shared with the 3D battle)
        }

        public override void Update()
        {
            if (field == null) return;
            float t = Time.unscaledTime;
            if (shakeTime > 0)
            {
                shakeTime -= Time.unscaledDeltaTime;
                shakeOffset = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * shakeAmount * Mathf.Clamp01(shakeTime / 0.35f);
                if (shakeTime <= 0) { shakeOffset = Vector2.zero; shakeAmount = 0; }
            }
            field.anchoredPosition = shakeOffset;
            var cfg = Cfg;
            float dt = Time.unscaledDeltaTime;
            var cur = eng != null ? eng.current : null;
            bool heroTurn = cur != null && cur.isHero && !ended;
            foreach (var v in views.Values)
            {
                if (v.rt == null) continue;
                var u = v.unit;
                // the acting unit (and, on a hero's turn, the targeted enemy) bobs; everyone else breathes gently
                bool active = !u.dead && !ended && (u == cur || (heroTurn && u == selected));
                v.bob = Mathf.MoveTowards(v.bob, active ? 1f : 0f, dt * 3f);
                float speed = Mathf.Lerp(0.3f, Mathf.Max(0.05f, cfg.activeBobSpeed), v.bob);
                v.phase += dt * speed * Mathf.PI * 2f;
                float amp = Mathf.Lerp(cfg.idleBobHeight, cfg.activeBobHeight, v.bob);
                v.rt.anchoredPosition = v.home + v.knock + new Vector2(0, Mathf.Sin(v.phase) * amp);
                if (v.turnArrow != null && v.turnArrow.gameObject.activeSelf) v.turnArrow.rectTransform.anchoredPosition = new Vector2(0, 52 + Mathf.Abs(Mathf.Sin(t * 3.5f)) * 14);
                if (v.marker.gameObject.activeSelf) v.marker.rectTransform.anchoredPosition = new Vector2(0, 8 + Mathf.Abs(Mathf.Sin(t * 4)) * 8);
                if (v.ultGlow != null && v.ultGlow.gameObject.activeSelf)
                {
                    float k = 0.5f + 0.5f * Mathf.Sin(t * cfg.ultimateGlowPulse * Mathf.PI * 2f);
                    var c = cfg.ultimateReadyGlow;
                    v.ultGlow.color = new Color(c.r, c.g, c.b, Mathf.Lerp(0.35f, 0.9f, k));
                    v.ultGlow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.95f, 1.08f, k);
                    v.ultRim.color = new Color(c.r, c.g, c.b, Mathf.Lerp(0.55f, 1f, k));
                }
                if (v.aura != null && v.aura.gameObject.activeSelf) AnimateAura(v, t);
                if (v.chibi != null)
                {
                    v.chibi.speed = Speed; HandMotes(v, dt);
                    if (v.chibiFx != null && (v.chibiFx.Active || v.chibiFx.Back.Count + v.chibiFx.Front.Count > 0))
                    {
                        v.chibiFx.Step(dt * Speed);
                        foreach (var g in v.chibiFxG) g.Refresh();
                    }
                }
            }
        }

        /// <summary>While a chibi casts (skill wind-up, skill, ultimate), small motes in his set's colour rise from his hands.</summary>
        void HandMotes(UnitView v, float dt)
        {
            var f = v.chibi.Frame;
            if (f.pose != "skill" && f.pose != "ultimate" && f.pose != "skill_windup") { v.moteClock = 0f; return; }
            var set = v.chibi.actor.set; SpritePoseJson p;
            if (!set.poses.TryGetValue(f.pose, out p) || p.claws == null || p.claws.Length < 2) return;
            v.moteClock += dt * Speed;
            if (v.moteClock < 0.06f) return;
            v.moteClock = 0f;
            var c = set.FxColor;
            for (int i = 0; i + 1 < p.claws.Length; i += 2)
            {
                var at = v.chibi.ToLocal(ChibiMesh.Hand(p, f, i)) + new Vector2(Random.Range(-12f, 12f), Random.Range(-12f, 12f));
                var m = UI.Image(v.chibi.rectTransform, c, UI.Circle, "Mote");
                m.raycastTarget = false;
                var mr = m.rectTransform; mr.anchorMin = mr.anchorMax = new Vector2(0.5f, 0); mr.anchoredPosition = at;
                float s = Random.Range(7f, 14f), rise = Random.Range(50f, 110f), drift = Random.Range(-20f, 20f);
                mr.sizeDelta = new Vector2(s, s);
                UI.Tween(0.6f / Mathf.Sqrt(Speed), k =>
                {
                    if (m == null) return;
                    mr.anchoredPosition = at + new Vector2(drift * k, rise * UI.EaseOut(k));
                    m.color = new Color(Mathf.Min(1, c.r + 0.25f), Mathf.Min(1, c.g + 0.25f), Mathf.Min(1, c.b + 0.25f), 1 - k);
                }, () => { if (m != null) Object.Destroy(m.gameObject); });
            }
        }

        public override void OnClose()
        {
            ended = true;
            if (loop != null && GameRoot.I != null) GameRoot.I.StopCoroutine(loop);
            DisposeUltimateVideos();
        }
    }
}
