using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    public class HeroesScreen : GameScreen
    {
        static string filter = "All";

        public override void Build()
        {
            var content = UI.Scroll(root, 16, 36);
            int owned = Game.Save.heroes.Count;
            Widgets.Header(content, "Heroes", owned + " of " + Game.DB.characters.Count + " recruited. Choose a hero for stats, stories, gear and costumes.");
            var chips = new List<string> { "All", "5-star", "4-star", "3-star" };
            foreach (Element e in Enum.GetValues(typeof(Element))) chips.Add(e.ToString());
            foreach (Personality p in Enum.GetValues(typeof(Personality))) chips.Add(p.ToString());
            var fr = UI.Node("Filters", content);
            var fg = UI.Grid(fr, new Vector2(140, 46), new Vector2(10, 10));
            fg.constraint = GridLayoutGroup.Constraint.FixedColumnCount; fg.constraintCount = 11;
            UI.Size(fr, -1, 102);
            foreach (var chip in chips)
            {
                string f = chip;
                UI.Button(fr, chip, () => { filter = f; Rebuild(); }, chip == filter ? BtnStyle.ChipOn : BtnStyle.Chip, 20);
            }
            var list = new List<CharacterData>();
            foreach (var c in Game.DB.characters) if (c != null && Match(c)) list.Add(c);
            list.Sort((a, b) =>
            {
                bool oa = Game.Owned(a.id) != null, ob = Game.Owned(b.id) != null;
                if (oa != ob) return oa ? -1 : 1;
                return b.rarity != a.rarity ? b.rarity - a.rarity : string.Compare(a.displayName, b.displayName, StringComparison.Ordinal);
            });
            var grid = Widgets.GridOf(content, new Vector2(200, 268), list.Count, 1800);
            foreach (var c in list)
            {
                var ch = c;
                Widgets.HeroCard(grid, c, () => GameRoot.I.Navigate(ScreenId.HeroDetail, ch), Game.Owned(c.id) == null);
            }
        }

        static bool Match(CharacterData c)
        {
            if (filter == "All") return true;
            if (filter.EndsWith("-star")) return c.rarity.ToString() == filter.Substring(0, 1);
            if (c.element.ToString() == filter) return true;
            return c.personality.ToString() == filter;
        }
    }

    public class HeroDetailScreen : GameScreen
    {
        public static int StartTab;
        readonly CharacterData c;
        int tab;

        public HeroDetailScreen(CharacterData c) { this.c = c; tab = StartTab; StartTab = 0; }

        public override void Build()
        {
            var h = Game.Owned(c.id);
            bool own = h != null;
            var back = UI.Button(root, "‹ Heroes", () => GameRoot.I.Navigate(ScreenId.Heroes), BtnStyle.Dark, 22);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -24), new Vector2(180, 52));

            var frame = UI.Image(root, new Color32(26, 16, 40, 255), UI.Rounded, "Frame");
            UI.Place(frame.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -96), new Vector2(620, 620));
            UI.Outline(frame, UI.RarityColor(c.rarity), 4);
            var art = Widgets.PortraitBox(frame.transform, c.GetPortrait(own ? h.costume : 0), c.GetTint(own ? h.costume : 0));
            UI.Fill(art.rectTransform, 6, 6, 6, 6);
            var st = UI.Stars(frame.transform, c.rarity, 38);
            UI.Place(st, new Vector2(0, 0), new Vector2(0, 0), new Vector2(22, 20), new Vector2(c.rarity * 39, 38));

            var right = UI.Node("Info", root);
            right.anchorMin = new Vector2(0, 0); right.anchorMax = new Vector2(1, 1);
            right.offsetMin = new Vector2(700, 20); right.offsetMax = new Vector2(-50, -30);
            UI.VLayout(right, 12);
            var nameRow = Widgets.Row(right, 70, 16);
            UI.ElementIcon(nameRow, c.element, 60);
            var nm = UI.Text(nameRow, c.displayName, 54, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(nm, 1000, 70);
            var title = UI.Text(right, c.title, 32, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Italic);
            UI.Size(title, -1, 44);
            var tags = Widgets.Row(right, 38, 10);
            UI.Tag(tags, c.element.ToString()); UI.Tag(tags, c.role.ToString()); UI.Tag(tags, c.weapon); UI.Tag(tags, c.personality.ToString());
            if (own) UI.Tag(tags, "Power " + Game.Power(c.id).ToString("N0")); else UI.Tag(tags, "Not recruited", UI.Red);
            var q = UI.Text(right, "“" + c.quote + "”", 28, UI.Ink, TextAnchor.UpperLeft, true, FontStyle.Italic);
            UI.Size(q, -1, 46);
            if (own)
            {
                var cr = Widgets.Row(right, 50, 10);
                if (Game.Companion() == c) UI.Tag(cr, "Home companion");
                else UI.Size(UI.Button(cr, "Set as home companion", () => { Game.Save.companion = c.id; Game.Commit(); GameRoot.I.Toast(c.displayName + " will greet you at home"); Rebuild(); }, BtnStyle.Dark, 20), 300, 48);
            }
            var tabs = Widgets.Row(right, 56, 8);
            string[] names = { "Stats", "Skills", "Bond & Stories", "Gear", "Costumes" };
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                UI.Size(UI.Button(tabs, names[i], () => { tab = k; Rebuild(); }, i == tab ? BtnStyle.Gold : BtnStyle.Dark, 22), i == 2 ? 230 : 160, 52);
            }
            var body = UI.Node("Body", right);
            UI.Size(body, -1, -1, -1, 1);
            var content = UI.Scroll(body, 12, 4);
            switch (tab)
            {
                case 0: StatsTab(content, h); break;
                case 1: SkillsTab(content); break;
                case 2: BondTab(content, h); break;
                case 3: GearTab(content, h); break;
                case 4: CostumeTab(content, h); break;
            }
        }

        void StatsTab(RectTransform p, HeroSave h)
        {
            var cfg = Game.DB.battle;
            var s = Game.Stats(c.id);
            if (h != null)
            {
                var lv = UI.Text(p, "Level " + h.level + " / " + cfg.maxLevel + "    <color=#bdb0c9><size=22>" + h.xp + " / " + cfg.XpNeed(h.level) + " EXP</size></color>", 30, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UI.Size(lv, -1, 44);
                Widgets.Bar(p, h.xp / (float)cfg.XpNeed(h.level), UI.Green, 10);
            }
            StatRow(p, "HP", s.hp, 3200);
            StatRow(p, "ATK", s.atk, 420);
            StatRow(p, "DEF", s.def, 260);
            StatRow(p, "SPD", s.spd, 140);
            int aw = h != null ? h.awakening : 0;
            var at = UI.Text(p, "Awakening  <color=#ffc54a><b>" + aw + " / " + Game.DB.gacha.maxAwakening + "</b></color>   <size=20><color=#bdb0c9>Duplicate summons awaken a hero: +" + Mathf.RoundToInt(cfg.awakeningBonus * 100) + "% stats each.</color></size>", 26, UI.Ink);
            UI.Size(at, -1, 44);
            if (h != null)
            {
                int cost = h.level * Game.DB.trainCostPerLevel;
                var row = Widgets.Row(p, 64, 16);
                var b = UI.Button(row, "Train · " + cost.ToString("N0") + " gold", () =>
                {
                    Game.Save.gold -= cost; h.level++; h.xp = 0; Game.Commit();
                    AudioManager.I.Sfx("buff");
                    GameRoot.I.Toast(c.displayName + " reached level " + h.level);
                    Rebuild();
                }, BtnStyle.Gold, 24);
                UI.Size(b, 300, 60);
                b.interactable = h.level < cfg.maxLevel && Game.Save.gold >= cost;
                var note = UI.Text(row, "Fills this level's EXP with gold.", 22, UI.Mute);
                UI.Size(note, 500, 60);
                var items = Widgets.Row(p, 64, 16);
                var tonic = UI.Button(items, "Use Wild Tonic  (" + Game.Save.tonics + ")", () =>
                {
                    int before = h.level;
                    if (!Shop.UseTonic(h)) return;
                    AudioManager.I.Sfx("buff");
                    GameRoot.I.Toast("+" + Game.DB.shop.tonicXp + " EXP" + (h.level > before ? ". " + c.ShortName + " reached level " + h.level + "!" : ""));
                    Rebuild();
                }, BtnStyle.Dark, 22);
                UI.Size(tonic, 300, 60);
                tonic.interactable = Game.Save.tonics > 0 && h.level < cfg.maxLevel && Game.DB.shop != null;
                var shard = UI.Button(items, "Awaken with Shard  (" + Game.Save.shards + ")", () =>
                {
                    if (!Shop.UseShard(h)) return;
                    AudioManager.I.Sfx("reveal5");
                    GameRoot.I.Toast(c.displayName + " awakened to " + h.awakening + "!");
                    Rebuild();
                }, BtnStyle.Dark, 22);
                UI.Size(shard, 340, 60);
                shard.interactable = Game.Save.shards > 0 && h.awakening < Game.DB.gacha.maxAwakening;
                if (Game.Save.tonics + Game.Save.shards == 0)
                {
                    var sh = UI.Button(items, "Shop", () => GameRoot.I.Navigate(ScreenId.Shop), BtnStyle.Ghost, 22);
                    UI.Size(sh, 120, 60);
                }
            }
        }

        static void StatRow(Transform p, string label, int value, int max)
        {
            var row = Widgets.Row(p, 34, 14);
            var l = UI.Text(row, label, 24, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold); UI.Size(l, 80, 34);
            var holder = UI.Node("BarHolder", row); UI.Size(holder, 800, 14);
            var bar = Widgets.Bar(holder, value / (float)max, UI.Gold, 14);
            UI.Fill(bar.transform.parent.GetComponent<RectTransform>());
            var v = UI.Text(row, value.ToString(), 26, UI.Ink, TextAnchor.MiddleRight, false, FontStyle.Bold); UI.Size(v, 100, 34);
        }

        void SkillsTab(RectTransform p)
        {
            var cfg = Game.DB.battle;
            SkillCard(p, "Basic", "Attack", "Basic strike for 100% ATK. Builds " + cfg.energyOnAttack + " energy.", UI.Mute);
            SkillCard(p, "Skill", c.skill.name, cfg.DescribeSkill(c.skill), ElementInfo.Color(c.element));
            SkillCard(p, "Ultimate", c.ultimate.name, cfg.DescribeUltimate(c.ultimate), UI.RarityColor(5));
        }

        static void SkillCard(Transform p, string kind, string name, string desc, Color accent)
        {
            var card = UI.Panel(p);
            UI.Size(card, -1, 130);
            var ic = UI.Image(card.transform, accent, UI.Circle, "Icon");
            UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(64, 64));
            var k = UI.Text(card.transform, kind, 20, UI.Mute); UI.Fill(k.rectTransform, 104, 12, 20, 90);
            var n = UI.Text(card.transform, name, 30, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Fill(n.rectTransform, 104, 34, 20, 54);
            var d = UI.Text(card.transform, desc, 22, UI.Ink, TextAnchor.UpperLeft); UI.Fill(d.rectTransform, 104, 76, 20, 6);
        }

        void BondTab(RectTransform p, HeroSave h)
        {
            int bond = h != null ? h.bond : 0;
            var row = Widgets.Row(p, 44, 18);
            UI.Hearts(row, bond, 5, 34);
            var bt = UI.Text(row, "Bond " + bond + " / 5" + (h != null && bond < 5 ? "   <size=22><color=#bdb0c9>" + h.bondPoints + "/100 to next</color></size>" : ""), 28, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Size(bt, 600, 44);
            var note = UI.Text(p, "Bond grows when " + c.ShortName + " fights in your team, when you chat on the home screen, or with gifts. Each level adds " + Mathf.RoundToInt(Game.DB.battle.bondBonus * 100) + "% to all stats and opens new story episodes.", 22, UI.Mute, TextAnchor.UpperLeft);
            UI.Size(note, -1, 64);
            for (int i = 0; i < c.episodes.Count; i++)
            {
                var ep = c.episodes[i];
                if (ep == null) continue;
                int idx = i;
                bool open = Game.EpisodeUnlocked(c, i);
                bool read = Game.Save.readStories.Contains(Game.EpisodeKey(c, i));
                var card = UI.Panel(p);
                UI.Size(card, -1, 100);
                var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = open ? 1 : 0.5f;
                var num = UI.Text(card.transform, (i + 1).ToString(), 40, UI.Gold, TextAnchor.MiddleCenter, true); UI.Fill(num.rectTransform, 10, 0, 0, 0); num.rectTransform.sizeDelta = new Vector2(70, 0); num.rectTransform.anchorMax = new Vector2(0, 1);
                var t = UI.Text(card.transform, ep.title, 30, UI.Ink, TextAnchor.LowerLeft, true, FontStyle.Bold); UI.Fill(t.rectTransform, 96, 10, 260, 50);
                string status = open ? (read ? "Read" : "<color=#ff8a9a><b>New</b></color> · first read gives " + Game.DB.storyFirstReadGems + " gems and bond") : h != null ? "Unlocks at Bond " + Game.EpisodeRequirement(i) : "Recruit to unlock";
                var s = UI.Text(card.transform, status, 21, UI.Mute, TextAnchor.UpperLeft); UI.Fill(s.rectTransform, 96, 54, 260, 8);
                if (open)
                {
                    var b = UI.Button(card.transform, read ? "Replay" : "Read", () => GameRoot.I.Story.Play(ep, () => GameRoot.I.RefreshScreen(), idx, c), read ? BtnStyle.Dark : BtnStyle.Gold, 24);
                    UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(200, 60));
                }
            }
            if (h != null && bond < 5)
            {
                var gr = Widgets.Row(p, 64, 16);
                var gift = UI.Button(gr, "Give gift · " + Game.DB.giftCost + " gold", () =>
                {
                    Game.Save.gold -= Game.DB.giftCost;
                    bool up = Game.AddBond(c.id, Game.DB.giftBond);
                    AudioManager.I.Sfx("heart");
                    if (up) GameRoot.I.Toast("Bond rose to " + Game.Owned(c.id).bond + ". New stories may be open.");
                    Game.Commit();
                    Rebuild();
                }, BtnStyle.Gold, 24);
                UI.Size(gift, 320, 60);
                gift.interactable = Game.Save.gold >= Game.DB.giftCost;
                var gn = UI.Text(gr, "+" + Game.DB.giftBond + " bond", 22, UI.Mute); UI.Size(gn, 140, 60);
                if (Game.DB.shop != null)
                {
                    var treat = UI.Button(gr, "Honey Treat  (" + Game.Save.treats + ")", () =>
                    {
                        bool used;
                        bool up = Shop.UseTreat(c.id, out used);
                        if (!used) return;
                        AudioManager.I.Sfx("heart");
                        GameRoot.I.Toast("+" + Game.DB.shop.treatBond + " bond" + (up ? ". Bond rose to " + Game.Owned(c.id).bond + "!" : ""));
                        Rebuild();
                    }, BtnStyle.Dark, 22);
                    UI.Size(treat, 270, 60);
                    treat.interactable = Game.Save.treats > 0;
                }
            }
            if (h != null)
            {
                var visit = UI.Button(p, "Visit " + c.ShortName + " at the lodge  (" + Game.PetsLeft(c.id) + " hearts today)", () => GameRoot.I.Navigate(ScreenId.InteractRoom, c), BtnStyle.Dark, 22);
                UI.Size(visit, -1, 58);
            }
        }

        void GearTab(RectTransform p, HeroSave h)
        {
            foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
            {
                var gid = h == null ? "" : slot == GearSlot.Weapon ? h.weapon : h.relic;
                var g = Game.Gear(gid);
                var card = UI.Panel(p);
                UI.Size(card, -1, 90);
                var t = UI.Text(card.transform, "<size=20><color=#bdb0c9>" + slot + "</color></size>\n" + (g != null ? g.name + "   <color=#e8c46c>+" + g.value + " " + g.stat + "</color>" : "Empty"), 26, UI.Ink);
                UI.Fill(t.rectTransform, 24, 8, 220, 8);
                if (g != null)
                {
                    var s = slot;
                    var b = UI.Button(card.transform, "Remove", () => { if (s == GearSlot.Weapon) h.weapon = ""; else h.relic = ""; Game.Commit(); Rebuild(); }, BtnStyle.Dark, 22);
                    UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(170, 54));
                }
            }
            var it = UI.Text(p, "Inventory", 30, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(it, -1, 50);
            if (Game.Save.gear.Count == 0)
            {
                var e = UI.Text(p, "No gear yet. Battles drop weapons and relics.", 24, UI.Mute); UI.Size(e, -1, 40);
                return;
            }
            foreach (var g in Game.Save.gear)
            {
                var item = g;
                string wearer = null;
                foreach (var o in Game.Save.heroes) if (o.weapon == g.id || o.relic == g.id) wearer = o.id;
                var card = UI.Panel(p);
                UI.Size(card, -1, 80);
                var wc = wearer != null ? Game.DB.Character(wearer) : null;
                var t = UI.Text(card.transform, "<color=#" + SummonScreen.ColorUtilityHex(UI.RarityColor(g.rarity)) + ">" + g.rarity + "-star" + "</color>  " + g.name + "   <color=#e8c46c>+" + g.value + " " + g.stat + "</color>" + (wc != null ? "   <size=20><color=#bdb0c9>on " + wc.displayName + "</color></size>" : ""), 24, UI.Ink);
                UI.Fill(t.rectTransform, 24, 0, 220, 0);
                if (h != null && wearer != c.id)
                {
                    var b = UI.Button(card.transform, "Equip", () =>
                    {
                        foreach (var o in Game.Save.heroes) { if (o.weapon == item.id) o.weapon = ""; if (o.relic == item.id) o.relic = ""; }
                        if (item.slot == GearSlot.Weapon) h.weapon = item.id; else h.relic = item.id;
                        Game.Commit(); AudioManager.I.Sfx("buff"); Rebuild();
                    }, BtnStyle.Gold, 22);
                    UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(170, 54));
                }
            }
        }

        void CostumeTab(RectTransform p, HeroSave h)
        {
            var note = UI.Text(p, "Costumes unlock with bond. Add new outfits and art in Aetherweave > Labs > Character Lab.", 22, UI.Mute);
            UI.Size(note, -1, 40);
            var grid = Widgets.GridOf(p, new Vector2(240, 300), c.CostumeCount, 1100);
            for (int i = 0; i < c.CostumeCount; i++)
            {
                int k = i;
                string name = i == 0 ? "Default" : c.costumes[i - 1].name;
                int req = i == 0 ? 0 : c.costumes[i - 1].bondRequired;
                bool open = h != null && h.bond >= req;
                var card = UI.Image(grid, new Color32(26, 16, 40, 255), UI.Rounded, "Costume");
                UI.Outline(card, h != null && h.costume == i ? Color.white : UI.Line, h != null && h.costume == i ? 4 : 2);
                var art = Widgets.PortraitBox(card.transform, c.GetPortrait(i), open ? c.GetTint(i) : c.GetTint(i) * new Color(0.35f, 0.35f, 0.35f, 1));
                UI.Place(art.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(228, 228));
                var t = UI.Text(card.transform, "<b>" + name + "</b>\n<size=18>" + (req == 0 ? "Owned" : "Bond " + req) + "</size>", 22, open ? UI.Ink : UI.Mute, TextAnchor.MiddleCenter);
                UI.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(230, 60));
                if (open) UI.Click(card, () => { h.costume = k; Game.Commit(); AudioManager.I.Sfx("heart"); Rebuild(); });
            }
        }
    }

    public class TeamScreen : GameScreen
    {
        public override void Build()
        {
            var content = UI.Scroll(root, 16, 36);
            var res = Game.Resonance(Game.Team());
            Widgets.Header(content, "Team", "Pick up to five heroes. Two of one element gives those heroes +" + Mathf.RoundToInt(Game.DB.battle.resonance2 * 100) + "% ATK; three or more gives +" + Mathf.RoundToInt(Game.DB.battle.resonance3 * 100) + "%.");
            var slots = Widgets.Row(content, 290, 20);
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                var id = Game.Save.team[i];
                var c = string.IsNullOrEmpty(id) ? null : Game.DB.Character(id);
                var holder = UI.Node("Slot" + i, slots);
                UI.Size(holder, 216, 290);
                if (c == null)
                {
                    var e = UI.Panel(holder, new Color(0, 0, 0, 0.3f));
                    UI.Fill(e.rectTransform);
                    var t = UI.Text(e.transform, "Empty", 28, UI.Mute, TextAnchor.MiddleCenter, true); UI.Fill(t.rectTransform);
                }
                else
                {
                    Widgets.HeroCard(holder, c, () => { Game.Save.team[idx] = ""; Game.Commit(); Rebuild(); });
                    UI.Fill(holder.GetChild(0).GetComponent<RectTransform>());
                }
            }
            var syn = UI.Panel(content);
            UI.Size(syn, -1, 70);
            UI.HLayout(syn, 24, 14);
            var pw = UI.Text(syn.transform, "Power " + Game.TeamPower().ToString("N0"), 32, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(pw, 300, 50);
            foreach (var kv in res)
            {
                UI.ElementIcon(syn.transform, kv.Key, 36);
                var t = UI.Text(syn.transform, "×" + kv.Value + (kv.Value >= 3 ? "  +" + Mathf.RoundToInt(Game.DB.battle.resonance3 * 100) + "% ATK" : kv.Value == 2 ? "  +" + Mathf.RoundToInt(Game.DB.battle.resonance2 * 100) + "% ATK" : ""), 24, UI.Ink);
                UI.Size(t, kv.Value >= 2 ? 170 : 50, 50);
            }
            var owned = Game.OwnedCharacters();
            var grid = Widgets.GridOf(content, new Vector2(200, 268), owned.Count, 1800);
            foreach (var c in owned)
            {
                var ch = c;
                bool inTeam = Game.Save.team.Contains(c.id);
                Widgets.HeroCard(grid, c, () => Toggle(ch), false, inTeam);
            }
        }

        void Toggle(CharacterData c)
        {
            var team = Game.Save.team;
            int i = team.IndexOf(c.id);
            if (i >= 0) team[i] = "";
            else
            {
                int j = team.IndexOf("");
                if (j < 0) { GameRoot.I.Toast("Team is full. Tap a hero in a slot to remove them."); return; }
                team[j] = c.id;
            }
            Game.Commit();
            Rebuild();
        }
    }
}
