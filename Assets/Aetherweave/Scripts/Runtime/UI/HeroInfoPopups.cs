using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The hero page's explaining pop-ups (owner, 22 Dec 2026): tapping the element, class or personality tag dims the
    /// page and shows a card that says what it means for this hero. Tap Close or outside the card to close it.
    /// </summary>
    public static class HeroInfoPopups
    {
        /// <summary>Makes a UI.Tag tappable: a small › after its words, and the pop-up on tap.</summary>
        public static void Tappable(Text tag, string label, Action onTap)
        {
            if (tag == null) return;
            var bg = tag.transform.parent.GetComponent<Image>();
            if (bg == null) return;
            bg.raycastTarget = true;
            var b = bg.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { if (onTap != null) onTap(); });
            tag.text += "  ›";
            UI.Size(bg, Mathf.Max(60, label.Length * 10 + 30) + 22, 34);
        }

        public static void ShowElement(CharacterData c)
        {
            var cfg = Game.DB.battle;
            var e = c.element;
            var strong = new List<string>(); var weak = new List<string>(); var resisted = new List<string>();
            foreach (Element o in Enum.GetValues(typeof(Element)))
            {
                if (ElementInfo.Beats(e, o)) strong.Add(ElementInfo.Name(o));
                if (ElementInfo.Beats(o, e)) weak.Add(ElementInfo.Name(o));
                if (ElementInfo.Resists(e, o)) resisted.Add(ElementInfo.Name(o));
            }
            string x = "x" + cfg.advantageMultiplier.ToString("0.##");
            string box = "<b>Strong against:</b> " + (strong.Count > 0 ? string.Join(", ", strong.ToArray()) + " (deals " + x + " damage)" : "none") +
                         "\n<b>Weak against:</b> " + (weak.Count > 0 ? string.Join(", ", weak.ToArray()) + " (takes " + x + " damage" +
                             (resisted.Count > 0 ? ", and deals only x" + cfg.disadvantageMultiplier.ToString("0.##") : "") + ")" : "none");
            string foot = e == Element.Solar || e == Element.Arcane
                ? "Solar and Arcane hit each other hard both ways. "
                : "Ember beats Verdant, Verdant beats Tide, Tide beats Ember. ";
            foot += "Team bonus: 2 heroes of one element get +" + Mathf.RoundToInt(cfg.resonance2 * 100) + "% ATK, 3 or more +" + Mathf.RoundToInt(cfg.resonance3 * 100) + "%.";
            Show(ElementInfo.Name(e), ElementInfo.Color(e), "Element", box, foot);
        }

        public static void ShowClass(CharacterData c)
        {
            var cfg = Game.DB.battle;
            var r = c.Class;
            string passive = ClassInfo.Passive(r);
            int colon = passive.IndexOf(": ");
            if (colon >= 0) passive = passive.Substring(colon + 2);
            bool pure = ClassInfo.Of(c.personality) == r;
            string foot = pure
                ? c.ShortName + " is " + c.personality + ", the personality of his class, so this passive is " + Mathf.RoundToInt(cfg.pureBonus * 100) + "% stronger for him."
                : c.ShortName + " is " + c.personality + ", not " + ClassInfo.Archetype(r) + ", so this passive is its normal strength.";
            Show(ClassInfo.Name(r), UI.GoldBright, Blurb(r), "<b>Class passive</b>\n" + passive, foot);
        }

        public static void ShowPersonality(CharacterData c)
        {
            var cfg = Game.DB.battle;
            var p = c.personality;
            bool pure = ClassInfo.Of(p) == c.Class;
            string box = pure
                ? "<b>Pure " + ClassInfo.Name(c.Class) + "</b>\nHis personality matches his class: his class passive is " + Mathf.RoundToInt(cfg.pureBonus * 100) + "% stronger."
                : "<b>Subclass of the " + ClassInfo.Name(ClassInfo.Of(p)) + "</b>\n" + Cap(cfg.SubclassEffect(p)) + ".";
            string foot = (pure
                ? "Mixed heroes borrow a small effect from their personality's class instead."
                : "A hero whose personality matches his class is pure: his class passive is " + Mathf.RoundToInt(cfg.pureBonus * 100) + "% stronger instead.")
                + " His personality also sets his voice and greetings.";
            Show(p.ToString(), UI.GoldBright, PersonalityInfo.Describe(p), box, foot);
        }

        /// <summary>Makes any part of the page tappable (a stat row, a chip) without changing its look.</summary>
        public static void TapArea(Component c, Action onTap)
        {
            if (c == null) return;
            var g = c.GetComponent<Graphic>(); // a Text or Image already catches taps; one GameObject can't hold two Graphics
            if (g == null) { var img = c.gameObject.AddComponent<Image>(); img.color = new Color(0, 0, 0, 0); g = img; }
            g.raycastTarget = true;
            // one Button per GameObject (Unity refuses a second and returns null): reuse it if there is one
            var b = c.GetComponent<Button>();
            if (b == null) { b = c.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; }
            b.onClick.AddListener(() => { if (onTap != null) onTap(); });
        }

        // ---------- stats, Power, weapon (owner, 22 Dec) ----------

        /// <summary>One stat: what it does, and where his number comes from.</summary>
        public static void ShowStat(CharacterData c, string stat, int total, int fromLevel, int withoutGear, int level)
        {
            string what;
            switch (stat)
            {
                case "HP": what = "His health. At 0 he is knocked out for the rest of the battle unless a revive brings him back."; break;
                case "ATK": what = "How hard his attacks, skills and ultimates hit. The poison and burn he puts on enemies grow with it too."; break;
                case "DEF": what = "Lowers the damage he takes from every hit."; break;
                default: what = "Decides who acts first in each round. Slows lower it, some buffs raise it, and he is faster against enemies below his level."; break;
            }
            int gear = total - withoutGear, rest = withoutGear - fromLevel;
            string box = stat == "HP"
                ? "<b>Total " + total + "</b>" + (gear > 0 ? "\nGear adds " + gear + "." : "")
                : "<b>Total " + total + "</b>\nLevel " + level + ": " + fromLevel + "\nAscension, stars and bond: +" + Mathf.Max(0, rest) + (gear != 0 ? "\nGear: " + (gear > 0 ? "+" : "") + gear : "");
            Show(stat, UI.GoldBright, StatName(stat), box, what + " The gold part of the bar is what his level gives; the coloured part is what he earned on top.");
        }

        static string StatName(string stat)
        {
            switch (stat) { case "HP": return "Health"; case "ATK": return "Attack"; case "DEF": return "Defense"; default: return "Speed"; }
        }

        /// <summary>His Power: what it is made of and how to raise it.</summary>
        public static void ShowPower(CharacterData c, HeroSave h)
        {
            var s = Game.Stats(c.id);
            int moves = h != null ? h.atkLv + h.skillLv + h.ultLv - 3 : 0;
            string box = "<b>Power " + Game.Power(c.id).ToString("N0") + "</b>\nFrom his stats: " + s.Power.ToString("N0") + "\nMove levels: +" + (moves * 2) + "% (" + moves + " levels above 1)";
            Show("Power", UI.GoldBright, "A quick measure of his strength", box,
                "Power grows with every stat (ATK and SPD count most) and with his attack, skill and ultimate levels. Raise it fastest with levels, Ascension, gear and move levels.");
        }

        /// <summary>His weapon: the signature made for him and what else he can wield.</summary>
        public static void ShowWeapon(CharacterData c, HeroSave h)
        {
            WeaponData sig = null;
            foreach (var w in Game.DB.weapons) if (w != null && w.signatureOwner == c) { sig = w; break; }
            var eq = h != null ? Weapons.Data(Weapons.Item(h.weapon)) : null;
            string box = "<b>Signature weapon:</b> " + (sig != null ? sig.displayName + " (" + sig.rarity + "-star" + (Weapons.Best(sig.id) != null ? ", owned" : ", not owned yet") + ")" : "none yet") +
                         "\n<b>Equipped:</b> " + (eq != null ? eq.displayName : h != null ? "nothing" : "recruit him first");
            string foot = (c.Class == Role.Specialist ? "As a Specialist he can wield any class's weapon." : "Any " + ClassInfo.Name(c.Class) + " weapon fits him.") +
                          " A signature fits only its own hero. Weapons come from the Fangforge banners in Summon.";
            Show(c.weapon, UI.GoldBright, "His weapon", box, foot);
        }

        // ---------- move cards: status words and reach (owner, 22 Dec) ----------

        static readonly string[] StatusKeys = { "poison", "paraly", "slow", "seal", "burn", "ward", "cleanse", "judged", "shield", "taunt" };
        static readonly string[] StatusNames = { "Poison", "Paralyze", "Slow", "Seal", "Burn", "Ward", "Cleanse", "Judged", "Shield", "Taunt" };

        /// <summary>The status words a move's text mentions, in a fixed order.</summary>
        public static List<string> StatusesIn(string text)
        {
            var l = new List<string>();
            if (string.IsNullOrEmpty(text)) return l;
            string t = text.ToLowerInvariant();
            for (int i = 0; i < StatusKeys.Length; i++)
                if (t.Contains(StatusKeys[i]) && !(StatusKeys[i] == "ward" && !System.Text.RegularExpressions.Regex.IsMatch(t, @"\bwards?\b")) && !l.Contains(StatusNames[i])) l.Add(StatusNames[i]);
            // "lose ... SPD and are pushed to the back" is a slow too (Stasis)
            if (!l.Contains("Slow") && t.Contains("spd") && t.Contains("pushed to the back")) l.Insert(Mathf.Min(l.Count, 2), "Slow");
            return l;
        }

        /// <summary>The glossary card for one status.</summary>
        public static void ShowStatus(string name)
        {
            var cfg = Game.DB.battle;
            string box, foot = "";
            switch (name)
            {
                case "Poison": box = "Deals " + Mathf.RoundToInt(cfg.poisonPower * 100) + "% of the poisoner's ATK at the start of each of the target's turns, for " + cfg.poisonTurns + " turns. While poisoned, the target takes " + Mathf.RoundToInt(cfg.poisonOpens * 100) + "% more damage from everyone's hits."; foot = "Reduced by DEF like a hit, and never crits. A stronger poison replaces a weaker one."; break;
                case "Paralyze": box = "For " + cfg.paralyzeTurns + " turns, each of the enemy's turns has a " + Mathf.RoundToInt(cfg.paralyzeSkip * 100) + "% chance to be lost."; foot = "Bosses resist: " + Mathf.RoundToInt(cfg.bossParalyzeSkip * 100) + "% chance instead."; break;
                case "Slow": box = "Cuts SPD by " + Mathf.RoundToInt(cfg.slowAmount * 100) + "% and damage by " + Mathf.RoundToInt(cfg.slowDamageDown * 100) + "% for " + cfg.buffTurns + " turns, and pushes the target to the back of the round."; foot = "Controllers deal extra damage to slowed foes."; break;
                case "Seal": box = "Locks the target's skill and ultimate for " + cfg.sealTurns + " of its own turns."; foot = "Re-sealing refreshes it instead of stacking. Bosses shake it off in half the time, and after a seal ends the target can't be sealed again for " + cfg.sealImmuneTurns + " turn."; break;
                case "Burn": box = "Each stack deals " + Mathf.RoundToInt(cfg.burnPower * 100) + "% of the burner's ATK at the start of the target's turn, up to " + cfg.burnMaxStacks + " stacks, for " + cfg.burnTurns + " turns."; foot = "A burning unit gets " + Mathf.RoundToInt(cfg.burnHealCut * 100) + "% less healing. Each new stack resets the timer."; break;
                case "Ward": box = "Blocks the next debuff that would land on the hero, or fades after " + cfg.wardTurns + " of his turns."; foot = "Wards stop seals, stat cuts and burns."; break;
                case "Cleanse": box = "Removes one debuff from each ally: an ultimate seal first, then a seal, then the worst stat cut."; foot = "Healers also clear debuffs whenever they heal."; break;
                case "Judged": box = "Kemmet's ultimate judges enemies under " + Mathf.RoundToInt(50) + "% HP: they take extra damage from it and are paralyzed for " + cfg.judgeParalyzeTurns + " turn."; break;
                case "Shield": box = "Absorbs damage before HP is lost."; foot = "A unit's shield is capped at " + Mathf.RoundToInt(cfg.shieldCap * 100) + "% of its max HP."; break;
                default: box = "Forces enemies to attack the taunting hero."; foot = "Lasts " + cfg.buffTurns + " turns."; break;
            }
            Show(name, UI.GoldBright, "Status", box, foot);
        }

        /// <summary>Reach (melee or ranged) and how a move uses the enemy rows.</summary>
        public static void ShowReach(AttackReach reach, RowAttack row)
        {
            string box = reach == AttackReach.Melee
                ? "<b>Melee</b>\nHis basic attack hits the front row. The back row is in reach once the front row falls."
                : "<b>Ranged</b>\nHis basic attack can hit either row.";
            switch (row)
            {
                case RowAttack.Sweep: box += "\n<b>Sweep:</b> every enemy it hits comes from the front row."; break;
                case RowAttack.Pierce: box += "\n<b>Pierce:</b> the hit also strikes the enemy behind its target."; break;
                case RowAttack.Snipe: box += "\n<b>Snipe:</b> may aim at the back row, and auto prefers it (healers and casters stand there)."; break;
            }
            Show("Reach", UI.GoldBright, "Rows and range", box, "Enemies stand in a front row and a back row.");
        }

        // ---------- other screens (owner, 22 Dec: "all six") ----------

        /// <summary>A hero at a glance (summon banners): class, personality, skill and ultimate.</summary>
        public static void ShowHero(CharacterData c)
        {
            if (c == null) return;
            var cfg = Game.DB.battle;
            string sub = c.rarity + "-star " + ElementInfo.Name(c.element) + " " + ClassInfo.Name(c.Class) + " · " + c.personality;
            string box = "<b>Skill · " + c.skill.name + "</b>\n<size=21>" + cfg.DescribeSkill(c.skill) + "</size>\n<b>Ultimate · " + c.ultimate.name + "</b>\n<size=21>" + cfg.DescribeUltimate(c.ultimate) + "</size>";
            Show(c.displayName, UI.RarityColor(c.rarity), sub, box, ClassInfo.Passive(c.Class) + " " + cfg.DescribeSubclass(c), 300);
        }

        /// <summary>An enemy before or during a fight: what beats it, its trait, a boss's special.</summary>
        public static void ShowEnemy(EnemyData e)
        {
            if (e == null) return;
            var cfg = Game.DB.battle;
            var weak = new List<string>();
            foreach (Element a in Enum.GetValues(typeof(Element))) if (ElementInfo.Beats(a, e.element)) weak.Add(ElementInfo.Name(a));
            string box = "<b>Weak to:</b> " + (weak.Count > 0 ? string.Join(", ", weak.ToArray()) + " (x" + cfg.advantageMultiplier.ToString("0.##") + " damage)" : "nothing") +
                         "\n<b>Trait:</b> " + (e.trait != MonsterTrait.None ? EnemyData.TraitText(e.trait, e.traitChance, e.traitPower) : "none");
            if (e.isBoss) box += "\n<b>Special · " + e.SpecialName + ":</b> every " + cfg.bossSpecialEvery + " turns." + (e.ultSeal ? " Once, below half HP, it seals the Ultimate of your hero with the most energy." : "");
            Show(e.displayName, e.isBoss ? (Color)new Color32(255, 138, 120, 255) : ElementInfo.Color(e.element), (e.isBoss ? "Boss · " : "") + ElementInfo.Name(e.element), box,
                 string.IsNullOrEmpty(e.description) ? "Seal a monster to switch off its trait and special for a while." : e.description, e.isBoss ? 190 : 132);
        }

        /// <summary>A formation's rows and their bonuses (Build Team).</summary>
        public static void ShowFormation(Formation f)
        {
            var cfg = Game.DB.battle;
            int front = BattleConfig.FrontCount(f);
            var bonus = new List<string>();
            if (f == Formation.ShieldWall) bonus.Add("Front row takes " + Mathf.RoundToInt(cfg.shieldWallFrontReduction * 100) + "% less damage");
            else
            {
                if (cfg.arrowLineBackAtk > 0) bonus.Add("+" + Mathf.RoundToInt(cfg.arrowLineBackAtk * 100) + "% ATK");
                if (cfg.arrowLineBackHealing > 0) bonus.Add("+" + Mathf.RoundToInt(cfg.arrowLineBackHealing * 100) + "% healing");
                if (cfg.arrowLineBackSkillPower > 0) bonus.Add("+" + Mathf.RoundToInt(cfg.arrowLineBackSkillPower * 100) + "% skill and ultimate power");
                if (cfg.arrowLineBackStartEnergy > 0) bonus.Add("+" + cfg.arrowLineBackStartEnergy + " starting energy");
                if (cfg.arrowLineBackSpd > 0) bonus.Add("+" + cfg.arrowLineBackSpd + " SPD");
                if (cfg.arrowLineBackCrit > 0) bonus.Add("+" + Mathf.RoundToInt(cfg.arrowLineBackCrit * 100) + "% crit rate");
                if (bonus.Count > 0) bonus[0] = "Back row: " + bonus[0];
            }
            string box = "<b>" + front + " front, " + (5 - front) + " back</b>\n" + string.Join(", ", bonus.ToArray()) + ".";
            Show(f == Formation.ShieldWall ? "Shield Wall" : "Arrow Line", UI.GoldBright, "Formation", box,
                 "Melee attacks hit the front row first; the back row is safer. Put Guardians in front and healers and casters behind.");
        }

        /// <summary>An element in your team: how many share it and the bonus it gives.</summary>
        public static void ShowTeamElement(Element e, int count)
        {
            var cfg = Game.DB.battle;
            float b = count >= 3 ? cfg.resonance3 : count == 2 ? cfg.resonance2 : 0f;
            string box = "<b>" + count + " " + ElementInfo.Name(e) + (count == 1 ? " hero" : " heroes") + "</b>\n" + (b > 0 ? "They each get +" + Mathf.RoundToInt(b * 100) + "% ATK." : "No bonus yet: a second one gives +" + Mathf.RoundToInt(cfg.resonance2 * 100) + "% ATK.");
            Show(ElementInfo.Name(e), ElementInfo.Color(e), "Team element bonus", box,
                 "2 heroes of one element: +" + Mathf.RoundToInt(cfg.resonance2 * 100) + "% ATK each; 3 or more: +" + Mathf.RoundToInt(cfg.resonance3 * 100) + "%. Pick elements that beat the stage's enemies, too.");
        }

        /// <summary>What each of a weapon's effects does (the Armory).</summary>
        public static void ShowWeaponEffects(WeaponData d, int asc)
        {
            if (d == null) return;
            var lines = new List<string>();
            lines.Add("<b>" + d.BoostText(asc) + "</b>  <size=20>of the wielder's own</size>");
            foreach (var m in d.mods) lines.Add("<b>" + ModInfo.Text(m.kind, m.value * d.Scale(asc)) + "</b>  <size=20>" + ModMeaning(m.kind) + "</size>");
            Show(d.displayName, UI.RarityColor(d.rarity), d.rarity + "-star weapon · +" + asc, string.Join("\n", lines.ToArray()),
                 (d.IsSignature ? "A signature weapon: only its own hero can wield it." : d.WielderText + ".") + " Forging raises every number.", 40 + 44 * lines.Count);
        }

        /// <summary>A relic: its type, level and what each effect does (Armory, inventory).</summary>
        public static void ShowRelic(RelicItem r)
        {
            if (r == null) return;
            var type = Relics.Type(r);
            var eff = Relics.Effective(r);
            var lines = new List<string>();
            for (int i = 0; i < eff.Count; i++)
                lines.Add((i == 0 ? "<b>Main · " : "<b>") + ModInfo.Text(eff[i].kind, eff[i].value) + "</b>  <size=20>" + ModMeaning(eff[i].kind) + "</size>");
            string foot = r.level < Relics.MaxLevel
                ? "Upgrade it in the Armory: each level raises the main effect, and +1, +3 and +5 add a side effect (up to " + Relics.MaxSides + ")."
                : "Fully upgraded. A side effect can still be rerolled in the Armory.";
            Show(r.name, UI.RarityColor(r.rarity), r.rarity + "-star " + Relics.TypeName(type) + " · +" + r.level + " / +" + Relics.MaxLevel, string.Join("\n", lines.ToArray()),
                 Relics.TypeBlurb(type) + " " + foot, 40 + 44 * lines.Count);
        }

        /// <summary>One effect kind in plain words.</summary>
        public static string ModMeaning(ModKind k)
        {
            switch (k)
            {
                case ModKind.HPPct: return "more max HP";
                case ModKind.ATKPct: return "hits harder";
                case ModKind.DEFPct: return "takes less from every hit";
                case ModKind.SPD: return "acts earlier in each round";
                case ModKind.CritRate: return "more hits become critical hits";
                case ModKind.CritDamage: return "critical hits hit harder";
                case ModKind.StartEnergy: return "starts each battle closer to his ultimate";
                case ModKind.SkillPower: return "his skill hits (or heals) harder";
                case ModKind.UltPower: return "his ultimate hits (or heals) harder";
                case ModKind.Healing: return "his heals restore more";
                case ModKind.DamageReduction: return "takes less damage from everything";
                case ModKind.StatusChance: return "his statuses (poison, burn, seal, paralyze) land more often and poison hits harder";
                case ModKind.Resolve: return "a chance to shrug off an enemy's Seal, Burn or stat cut";
            }
            return "";
        }

        static string Cap(string s) { return string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1); }

        /// <summary>What each class does, in a few words.</summary>
        public static string Blurb(Role r)
        {
            switch (r)
            {
                case Role.Tank: return "The tank: protects the team";
                case Role.DPS: return "The hitter: big single hits and cleaves";
                case Role.Support: return "Powers up the party";
                case Role.Healer: return "Heals and shields the party";
                case Role.Vanguard: return "Fast strikes and counterattacks";
                case Role.Afflictor: return "Poison and paralysis";
                case Role.Controller: return "Slows foes and bends the turn order";
                case Role.Specialist: return "Skills that adapt to the fight";
            }
            return "";
        }

        /// <summary>The shared pop-up card: title, subtitle, a boxed answer and a footnote (other screens use it too).</summary>
        public static void Card(string title, Color titleColor, string subtitle, string box, string foot, float boxHeight = 132) { Show(title, titleColor, subtitle, box, foot, boxHeight); }

        static void Show(string title, Color titleColor, string subtitle, string box, string foot, float boxHeight = 132)
        {
            var m = GameRoot.I.Modal(760);
            // tapping outside the card closes it too
            var dim = m.parent.Find("Dim");
            if (dim != null) { var db = dim.gameObject.AddComponent<Button>(); db.transition = Selectable.Transition.None; db.onClick.AddListener(GameRoot.I.CloseModal); }
            var t = GameRoot.ModalTitle(m, title);
            t.color = titleColor;
            var sub = UI.Text(m, subtitle, 24, UI.Mute, TextAnchor.MiddleCenter, false, FontStyle.Italic);
            UI.Size(sub, -1, 34);
            var panel = UI.Panel(m, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.6f));
            UI.Size(panel, -1, boxHeight);
            var bt = UI.Text(panel.transform, box, 24, UI.Ink, TextAnchor.MiddleLeft);
            UI.Fill(bt.rectTransform, 20, 10, 20, 10);
            var f = UI.Text(m, foot, 21, UI.Mute, TextAnchor.UpperLeft);
            UI.Size(f, -1, 84);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
        }
    }
}
