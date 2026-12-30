using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Hero ascension with Totems: duplicates and the Totem Hall give Totems, Totems buy ranks.</summary>
    public static partial class Ascension
    {
        static GachaConfig Cfg { get { return Game.DB.gacha; } }

        public static int Totems(string heroId)
        {
            foreach (var p in Game.Save.totems) if (p.id == heroId) return p.count;
            return 0;
        }

        public static void AddTotems(string heroId, int n)
        {
            foreach (var p in Game.Save.totems) if (p.id == heroId) { p.count = Mathf.Max(0, p.count + n); return; }
            Game.Save.totems.Add(new PurchaseCount { id = heroId, count = Mathf.Max(0, n) });
        }

        public static int General(int rarity) { var s = Game.Save; return rarity >= 5 ? s.totem5 : rarity == 4 ? s.totem4 : s.totem3; }
        public static void AddGeneral(int rarity, int n)
        {
            var s = Game.Save;
            if (rarity >= 5) s.totem5 = Mathf.Max(0, s.totem5 + n); else if (rarity == 4) s.totem4 = Mathf.Max(0, s.totem4 + n); else s.totem3 = Mathf.Max(0, s.totem3 + n);
            // spare (tradeable) Totems are part of the total: spending Totems uses the spare ones last
            s.spare5 = Mathf.Min(s.spare5, s.totem5); s.spare4 = Mathf.Min(s.spare4, s.totem4); s.spare3 = Mathf.Min(s.spare3, s.totem3);
        }

        /// <summary>Totems of a rarity that came from duplicates of fully ascended heroes (the Totem Hall exchange takes only these).</summary>
        public static int Spare(int rarity) { var s = Game.Save; return rarity >= 5 ? s.spare5 : rarity == 4 ? s.spare4 : s.spare3; }
        static void AddSpare(int rarity, int n)
        {
            var s = Game.Save;
            if (rarity >= 5) s.spare5 = Mathf.Clamp(s.spare5 + n, 0, s.totem5); else if (rarity == 4) s.spare4 = Mathf.Clamp(s.spare4 + n, 0, s.totem4); else s.spare3 = Mathf.Clamp(s.spare3 + n, 0, s.totem3);
        }

        /// <summary>The Totem Hall exchange (owner, 22 Dec): spare Totems for tickets, Fang Crystals and Honey Treats.</summary>
        public class Trade { public int rarity, cost; public ShopItemKind gives; public string label; }
        [NoAutoStaticsCleanup] public static readonly Trade[] Trades =
        {
            new Trade { rarity = 5, cost = 10, gives = ShopItemKind.SummonTicket, label = "Summon Ticket" },
            new Trade { rarity = 4, cost = 20, gives = ShopItemKind.SummonTicket, label = "Summon Ticket" },
            new Trade { rarity = 3, cost = 40, gives = ShopItemKind.SummonTicket, label = "Summon Ticket" },
            new Trade { rarity = 5, cost = 12, gives = ShopItemKind.FangCrystal, label = "Fang Crystal" },
            new Trade { rarity = 4, cost = 2, gives = ShopItemKind.BondTreat, label = "Honey Treat" },
            new Trade { rarity = 3, cost = 3, gives = ShopItemKind.BondTreat, label = "Honey Treat" },
        };

        public static bool CanTrade(Trade t) { return t != null && Spare(t.rarity) >= t.cost && General(t.rarity) >= t.cost; }

        /// <summary>Makes one trade. Returns what it gave, or null.</summary>
        public static string DoTrade(Trade t)
        {
            if (!CanTrade(t)) return null;
            var s = Game.Save;
            AddSpare(t.rarity, -t.cost);
            AddGeneral(t.rarity, -t.cost);
            switch (t.gives)
            {
                case ShopItemKind.SummonTicket: s.tickets++; break;
                case ShopItemKind.FangCrystal: s.fangCrystals++; break;
                case ShopItemKind.BondTreat: s.treats++; break;
            }
            Game.Commit();
            return "+1 " + t.label;
        }

        public static string GeneralName(int rarity) { return rarity >= 5 ? "Gold Totem" : rarity == 4 ? "Silver Totem" : "Bronze Totem"; }
        public static string HeroTotemName(CharacterData c) { return c.ShortName + " Totem"; }

        /// <summary>The hero's star tier: its birth rarity, raised by ascension (a 3-star at max rank becomes a 4-star, then a 5-star).</summary>
        public static int Tier(CharacterData c)
        {
            var h = c != null ? Game.Owned(c.id) : null;
            return c == null ? 3 : Mathf.Clamp(Mathf.Max(c.rarity, h != null ? h.stars : 0), c.rarity, 5);
        }

        /// <summary>True once a hero has climbed past its birth rarity.</summary>
        public static bool Climbed(CharacterData c) { return c != null && Tier(c) > c.rarity; }

        /// <summary>Fully ascended: an owned hero at the 5-star tier and its last rank (born 5-star or climbed there).</summary>
        public static bool FullyMaxed(CharacterData c)
        {
            var h = c != null ? Game.Owned(c.id) : null;
            return h != null && Tier(c) >= 5 && h.awakening >= BattleConfig.RanksIn(c.rarity, 5);
        }

        /// <summary>How many of the three milestones are open (owner, 21 Dec; ranks Kyle, 30 Dec). Born 5-star: ranks 3, 10, 20. Born 4-star: rank 5 of the
        /// 4-star tier, turning 5-star, full Ascension. Born 3-star: turning 4-star, turning 5-star, full Ascension.</summary>
        public static int Milestones(int rarity, int tier, int rank)
        {
            tier = Mathf.Clamp(Mathf.Max(rarity, tier), 3, 5);
            if (tier >= 5 && rank >= BattleConfig.RanksIn(rarity, 5)) return 3;
            if (rarity >= 5) return rank >= 10 ? 2 : rank >= 3 ? 1 : 0;
            if (tier >= 5) return 2;
            if (rarity == 4) return rank >= 5 ? 1 : 0;
            return tier >= 4 ? 1 : 0;
        }

        /// <summary>The max rank in the hero's current star tier.</summary>
        public static int Max(CharacterData c) { return BattleConfig.RanksIn(c != null ? c.rarity : 5, Tier(c)); }

        /// <summary>Every rank climbed so far, across star tiers (for missions and records).</summary>
        public static int TotalRanks(CharacterData c, HeroSave h)
        {
            if (c == null || h == null) return 0;
            return BattleConfig.ClimbAt(c.rarity, Mathf.Max(c.rarity, h.stars), h.awakening);
        }

        /// <summary>Set by Ascend when the last rank of a tier turned the hero into the next star (the new tier), else 0.</summary>
        [AutoStaticsCleanup] public static int LastStarUp;

        /// <summary>Checks the next rank. Uses the hero's own Totems first, then general Totems of the hero's current star tier.</summary>
        public static bool CanAscend(CharacterData c, out int cost, out string why)
        {
            why = null;
            var h = Game.Owned(c.id);
            cost = -1;
            if (h == null) { why = "Not recruited"; return false; }
            int tier = Tier(c);
            cost = Cfg.AscCost(c.rarity, tier, h.awakening);
            if (cost < 0) { why = "Max rank"; return false; }
            if (Totems(c.id) + General(tier) < cost) { why = "Need " + cost + " Totems"; return false; }
            return true;
        }

        /// <summary>Buys the next rank. The last rank of a 3- or 4-star tier makes the hero the next star at +0 (LastStarUp).</summary>
        public static bool Ascend(CharacterData c)
        {
            LastStarUp = 0;
            int cost; string why;
            if (!CanAscend(c, out cost, out why)) return false;
            int tier = Tier(c);
            int own = Mathf.Min(cost, Totems(c.id));
            AddTotems(c.id, -own);
            AddGeneral(tier, -(cost - own));
            var h = Game.Owned(c.id);
            h.awakening++;
            WeeklyQuests.Count("ascend");
            if (tier < 5 && h.awakening >= BattleConfig.RanksIn(c.rarity, tier))
            {
                h.stars = tier + 1;
                h.awakening = 0;
                LastStarUp = h.stars;
            }
            Game.Commit();
            return true;
        }

        /// <summary>Colour of star i (0-based) for a hero of this rarity at this rank: gold, then red, purple, rainbow.</summary>
        public static Color StarColor(int rarity, int asc, int i)
        {
            int tier = asc / rarity + (i < asc % rarity ? 1 : 0);
            switch (Mathf.Clamp(tier, 0, 3))
            {
                case 1: return new Color32(255, 84, 84, 255);
                case 2: return new Color32(186, 104, 255, 255);
                case 3: return Color.HSVToRGB((i / (float)Mathf.Max(1, rarity) * 0.8f) % 1f, 0.55f, 1f);
            }
            return UI.Gold;
        }

        /// <summary>Star colour steps reached in his tier (three for each star, all of them at its last rank), however many ranks the tier has.</summary>
        public static int StarSteps(CharacterData c)
        {
            var h = c != null ? Game.Owned(c.id) : null;
            return h == null ? 0 : Tier(c) * 3 * Mathf.Clamp(h.awakening, 0, Max(c)) / Max(c);
        }

        /// <summary>A saved rank from the old climb (9, 12 and 15 ranks a tier) in the 20-rank one: the same share of the climb, rounded up,
        /// and never a star or an ability fewer than he had (Kyle, 30 Dec).</summary>
        public static void ConvertRank(int birth, ref int stars, ref int rank)
        {
            birth = Mathf.Clamp(birth, 3, 5);
            int tier = Mathf.Clamp(Mathf.Max(birth, stars), birth, 5), was = Mathf.Clamp(rank, 0, tier * 3), all = 0;
            int had = tier >= 5 && was >= 15 ? 3 : birth == 5 ? (was >= 10 ? 2 : was >= 5 ? 1 : 0) : tier >= 5 ? 2 : birth == 4 ? (was >= 6 ? 1 : 0) : tier - 3;
            int n = was;
            for (int t = birth; t <= 5; t++) { all += t * 3; if (t < tier) n += t * 3; }
            n = Mathf.Max(BattleConfig.ClimbAt(birth, tier, 0), (n * BattleConfig.ClimbRanks + all - 1) / all);
            int nt, nr;
            for (; ; n++) { BattleConfig.ClimbTo(birth, n, out nt, out nr); if (n >= BattleConfig.ClimbRanks || Milestones(birth, nt, nr) >= had) break; }
            stars = nt > birth || stars > birth ? nt : stars; rank = nr;
        }

        /// <summary>Colour of a hero's star i: a hero climbed to 4 stars shows them in the 4-star colour (silver); otherwise
        /// (birth tier, or climbed to 5 stars, which start gold) the stars step with rank as before.</summary>
        public static Color StarColor(CharacterData c, int i)
        {
            var h = Game.Owned(c.id);
            int tier = Tier(c), asc = h != null ? h.awakening : 0;
            if (Climbed(c) && tier < 5) return UI.RarityColor(tier);
            return StarColor(tier, StarSteps(c), i);
        }

        /// <summary>A 5-star tier at max rank (born or climbed) gets the rainbow border.</summary>
        public static bool Rainbow(CharacterData c)
        {
            if (c == null || Tier(c) < 5) return false;
            var h = Game.Owned(c.id);
            return h != null && h.awakening >= Max(c);
        }

        /// <summary>A duplicate summon: Totems for that hero (gold if already at max rank). Returns a short label.</summary>
        public static string Duplicate(CharacterData c)
        {
            var h = Game.Owned(c.id);
            if (h != null && Tier(c) >= 5 && h.awakening >= Max(c))
            {
                // fully ascended: 10 Totems of his birth rarity, spare (tradeable in the Totem Hall) (owner, 22 Dec; was gold)
                int k = Cfg.DupTotems(c.rarity);
                AddGeneral(c.rarity, k);
                AddSpare(c.rarity, k);
                return "+" + k + " " + GeneralName(c.rarity) + "s";
            }
            int n = Cfg.DupTotems(c.rarity);
            AddTotems(c.id, n);
            return "+" + n + " Totems";
        }
    }

    /// <summary>The weapon banner, weapon copies and equipping.</summary>
    public static class Weapons
    {
        static GachaConfig Cfg { get { return Game.DB.gacha; } }

        public static WeaponItem Item(string uid)
        {
            if (string.IsNullOrEmpty(uid)) return null;
            foreach (var w in Game.Save.weapons) if (w.uid == uid) return w;
            return null;
        }

        public static WeaponData Data(WeaponItem w) { return w != null ? Game.DB.Weapon(w.id) : null; }

        public static List<WeaponData> Pool(int rarity)
        {
            var l = new List<WeaponData>();
            foreach (var w in Game.DB.weapons) if (w != null && w.rarity == rarity && Cfg.WeaponInPool(w)) l.Add(w);
            return l;
        }

        /// <summary>The weapon banner pulls go to when none is named: the first open one.</summary>
        public static WeaponBannerData DefaultBanner { get { var l = Cfg.OpenWeaponBanners(); return l.Count > 0 ? l[0] : null; } }

        public static WeaponData Roll(PitySave p, System.Random rng, out bool featured) { return Roll(DefaultBanner, p, rng, out featured); }

        public static WeaponData Roll(WeaponBannerData b, PitySave p, System.Random rng, out bool featured)
        {
            featured = false;
            var up5 = Cfg.Featured5(b);
            var up4 = b != null && b.featured4 != null ? b.featured4 : new List<WeaponData>();
            p.pity5++; p.pity4++;
            double r = rng.NextDouble();
            float p5 = Cfg.WeaponRate5At(p.pity5);
            int rarity = r < p5 ? 5 : (p.pity4 >= Cfg.weaponPity4 || r < p5 + Cfg.weaponRate4) ? 4 : 3;
            WeaponData w = null;
            if (rarity == 5)
            {
                p.pity5 = 0;
                // the guarantee only moves on a banner with a featured 5-star: the standard Fangforge never spends or wipes it
                if (up5 != null && (p.guaranteed || rng.NextDouble() < Cfg.weaponFeatured5Chance)) { w = up5; featured = true; p.guaranteed = false; }
                else { var pool = Pool(5); if (pool.Count > 0) w = pool[rng.Next(pool.Count)]; if (up5 != null) p.guaranteed = w != up5; if (up5 != null && w == up5) featured = true; }
                if (w == null) rarity = 4;
            }
            if (rarity == 4 && w == null)
            {
                p.pity4 = 0;
                if (up4.Count > 0 && rng.NextDouble() < 0.5) { w = up4[rng.Next(up4.Count)]; featured = true; }
                else { var pool = Pool(4); if (pool.Count > 0) w = pool[rng.Next(pool.Count)]; }
                if (w == null) rarity = 3;
            }
            if (w == null) { var pool = Pool(3); if (pool.Count > 0) w = pool[rng.Next(pool.Count)]; }
            return w;
        }

        /// <summary>Adds a weapon: a duplicate ascends the copy you own (up to the cap); otherwise a new copy. Returns a label.</summary>
        public static string Grant(WeaponData w)
        {
            if (w == null) return "";
            // duplicates stay as copies: the player forges them into a weapon in the Armory (owner, 18 Dec)
            bool had = Copies(w.id).Count > 0;
            Game.Save.weapons.Add(new WeaponItem { uid = "w" + (Game.Save.itemCounter++), id = w.id });
            return had ? "Duplicate" : "New";
        }

        // ---------- Armory: forging and melding ----------

        /// <summary>Every copy of a weapon the player owns.</summary>
        public static List<WeaponItem> Copies(string id)
        {
            var l = new List<WeaponItem>();
            foreach (var it in Game.Save.weapons) if (it.id == id) l.Add(it);
            return l;
        }

        /// <summary>The copy to forge: the equipped one, else the highest +, else the first.</summary>
        public static WeaponItem Best(string id)
        {
            WeaponItem best = null;
            foreach (var it in Copies(id))
            {
                bool eq = EquippedBy(it.uid) != null, beq = best != null && EquippedBy(best.uid) != null;
                if (best == null || (eq && !beq) || (eq == beq && it.asc > best.asc)) best = it;
            }
            return best;
        }

        /// <summary>A copy that can be fed or melded: not the one being forged, not equipped. Lowest + first.</summary>
        public static WeaponItem Spare(string id, WeaponItem keep)
        {
            WeaponItem s = null;
            foreach (var it in Copies(id))
                if (it != keep && EquippedBy(it.uid) == null && !TestMode.Untouchable(it) && (s == null || it.asc < s.asc)) s = it;
            return s;
        }

        public static int Temper(int rarity) { var s = Game.Save; return rarity >= 5 ? s.temper5 : rarity == 4 ? s.temper4 : s.temper3; }
        static void AddTemper(int rarity, int n) { var s = Game.Save; if (rarity >= 5) s.temper5 += n; else if (rarity == 4) s.temper4 += n; else s.temper3 += n; }

        /// <summary>Feeds a copy into a weapon: +1, plus any + the copy carried (up to +10).</summary>
        public static bool Forge(WeaponItem target, WeaponItem fodder)
        {
            if (target == null || fodder == null || target == fodder || target.id != fodder.id) return false;
            if (target.asc >= WeaponData.MaxAscension || EquippedBy(fodder.uid) != null || TestMode.Untouchable(fodder)) return false;
            target.asc = Mathf.Min(WeaponData.MaxAscension, target.asc + 1 + fodder.asc);
            Game.Save.weapons.Remove(fodder);
            WeeklyQuests.Count("forge");
            Game.Commit();
            return true;
        }

        /// <summary>Forges +1 with a Temper Stone of the weapon's rarity.</summary>
        public static bool ForgeWithStone(WeaponItem target)
        {
            var d = Data(target);
            if (d == null || target.asc >= WeaponData.MaxAscension || Temper(d.rarity) <= 0) return false;
            AddTemper(d.rarity, -1);
            target.asc++;
            WeeklyQuests.Count("forge");
            Game.Commit();
            return true;
        }

        /// <summary>Forge Embers for melding a weapon (each + it carries counts as another copy).</summary>
        public static int MeldValue(WeaponItem w)
        {
            var d = Data(w);
            return d == null ? 0 : Cfg.MeldEmbers(d.rarity) * (1 + w.asc);
        }

        /// <summary>Melds a weapon into Forge Embers. Equipped weapons are never melded.</summary>
        public static int Meld(WeaponItem w)
        {
            if (w == null || EquippedBy(w.uid) != null || TestMode.Untouchable(w) || !Game.Save.weapons.Contains(w)) return 0;
            int e = MeldValue(w);
            Game.Save.weapons.Remove(w);
            Game.Save.forgeEmbers += e;
            Game.Commit();
            return e;
        }

        /// <summary>Copies beyond what each weapon still needs to reach +10 (its best copy plus enough copies to forge it to max are kept; equipped ones are always kept).</summary>
        public static List<WeaponItem> Extras()
        {
            var l = new List<WeaponItem>();
            if (TestMode.Lending) return l;   // test mode's lent weapons are out: the real copies are not extras
            var seen = new HashSet<string>();
            foreach (var it in Game.Save.weapons)
            {
                if (!seen.Add(it.id)) continue;
                var best = Best(it.id);
                int keep = WeaponData.MaxAscension - best.asc;
                var rest = Copies(it.id);
                rest.Remove(best);
                rest.Sort((a, b) => b.asc.CompareTo(a.asc)); // keep the highest copies for forging
                foreach (var c in rest)
                {
                    if (EquippedBy(c.uid) != null) continue;
                    if (keep > 0) { keep -= 1 + c.asc; continue; }
                    l.Add(c);
                }
            }
            return l;
        }

        /// <summary>Melds every extra copy; returns the embers gained.</summary>
        public static int MeldAllExtras()
        {
            int e = 0;
            foreach (var w in Extras()) { e += MeldValue(w); Game.Save.weapons.Remove(w); }
            Game.Save.forgeEmbers += e;
            Game.Commit();
            return e;
        }

        public static bool BuyTemper(int rarity)
        {
            int cost = Cfg.TemperCost(rarity);
            if (Game.Save.forgeEmbers < cost) return false;
            Game.Save.forgeEmbers -= cost; AddTemper(rarity, 1); Game.Commit();
            return true;
        }

        public static bool BuyFangCrystal()
        {
            if (Game.Save.forgeEmbers < Cfg.fangCrystalEmbers) return false;
            Game.Save.forgeEmbers -= Cfg.fangCrystalEmbers; Game.Save.fangCrystals++; Game.Commit();
            return true;
        }

        public class Result { public WeaponData weapon; public string label; public bool featured; }

        /// <summary>Notes a weapon summon in the Fangforge history (newest first, kept to 60).</summary>
        public static void Record(WeaponData w)
        {
            if (w == null) return;
            if (Game.Save.weaponHistory == null) Game.Save.weaponHistory = new List<string>();
            Game.Save.weaponHistory.Insert(0, w.id);
            WeeklyQuests.Count("wsummon");
            while (Game.Save.weaponHistory.Count > 60) Game.Save.weaponHistory.RemoveAt(Game.Save.weaponHistory.Count - 1);
        }

        public static List<Result> Pull(int n) { return Pull(DefaultBanner, n); }

        public static List<Result> Pull(WeaponBannerData b, int n)
        {
            var list = new List<Result>();
            int cost = n * Cfg.weaponCost;
            if (Game.Save.fangCrystals < cost) return list;
            Game.Save.fangCrystals -= cost;
            var rng = new System.Random(Environment.TickCount);
            for (int i = 0; i < n; i++)
            {
                bool f;
                var w = Roll(b, Game.Save.weaponPity, rng, out f);
                list.Add(new Result { weapon = w, featured = f, label = Grant(w) });
                Record(w);
            }
            Game.Save.forgeRebate += n * Cfg.forgeRebatePerPull;
            Game.Commit();
            return list;
        }

        public static bool RedeemRebate()
        {
            if (Game.Save.forgeRebate < Cfg.forgeRebatePerTicket) return false;
            Game.Save.forgeRebate -= Cfg.forgeRebatePerTicket;
            Game.Save.tickets++;
            Game.Commit();
            return true;
        }

        public static HeroSave EquippedBy(string uid)
        {
            foreach (var h in Game.Save.heroes) if (h.weapon == uid && !string.IsNullOrEmpty(uid)) return h;
            return null;
        }

        public static bool Equip(CharacterData c, WeaponItem w)
        {
            var h = Game.Owned(c.id);
            var d = Data(w);
            if (h == null || d == null || !d.CanEquip(c)) return false;
            var other = EquippedBy(w.uid);
            if (other != null) other.weapon = "";
            h.weapon = w.uid;
            Game.Commit();
            Tutorial.Signal(d.IsSignature ? "equip_signature" : "equip_class");
            return true;
        }
    }

    /// <summary>Relics: random effects, made by the dungeon.</summary>
    public static class Relics
    {
        /// <summary>The tint a relic's picture is drawn with: white, since the relic pictures are painted in their own colours
        /// (the rarity shows in its stars and name).</summary>
        public static Color Tint(RelicItem r) { return Color.white; }

        static readonly ModKind[] Kinds = (ModKind[])Enum.GetValues(typeof(ModKind));
        static readonly string[] Prefix = { "Heartwood", "Fang", "Ironbark", "Windrunner", "Hawk-eye", "Bloodmoon", "Emberheart", "Wildlore", "Starfall", "Lifebloom", "Thickhide", "Nightshade", "Stillwater" };
        static readonly string[] Nouns = { "Charm", "Talisman", "Idol", "Locket" };
        public const int MaxLevel = 5, MaxSides = 4;
        static GachaConfig Cfg { get { return Game.DB.gacha; } }

        public static float Base(ModKind k)
        {
            switch (k)
            {
                case ModKind.HPPct: return 0.05f;
                case ModKind.ATKPct: return 0.05f;
                case ModKind.DEFPct: return 0.06f;
                case ModKind.SPD: return 3f;
                case ModKind.CritRate: return 0.04f;
                case ModKind.CritDamage: return 0.10f;
                case ModKind.StartEnergy: return 8f;
                case ModKind.SkillPower: return 0.06f;
                case ModKind.UltPower: return 0.07f;
                case ModKind.Healing: return 0.07f;
                case ModKind.DamageReduction: return 0.025f;
                case ModKind.StatusChance: return 0.05f;
                case ModKind.Resolve: return 0.075f;
            }
            return 0.05f;
        }

        // ---------- types (relics overhaul, owner-approved option B, 22 Dec 2026) ----------

        /// <summary>The main effects a type can have.</summary>
        public static ModKind[] Mains(RelicType t)
        {
            switch (t)
            {
                case RelicType.Charm: return new[] { ModKind.ATKPct, ModKind.CritRate, ModKind.CritDamage };
                case RelicType.Talisman: return new[] { ModKind.HPPct, ModKind.DEFPct, ModKind.DamageReduction, ModKind.Resolve };
                case RelicType.Idol: return new[] { ModKind.SPD, ModKind.StartEnergy, ModKind.UltPower };
                default: return new[] { ModKind.SkillPower, ModKind.Healing, ModKind.StatusChance };
            }
        }

        /// <summary>The type whose main effects include this kind (every kind belongs to one).</summary>
        public static RelicType TypeOf(ModKind k)
        {
            foreach (RelicType t in Enum.GetValues(typeof(RelicType))) if (Array.IndexOf(Mains(t), k) >= 0) return t;
            return RelicType.Charm;
        }

        /// <summary>The type built for a class (the dungeon leans toward these).</summary>
        public static RelicType TypeFor(Role r)
        {
            switch (r)
            {
                case Role.Tank: return RelicType.Talisman;
                case Role.Support: case Role.Controller: return RelicType.Idol;
                case Role.Healer: case Role.Afflictor: return RelicType.Locket;
                default: return RelicType.Charm;   // Striker, Vanguard, Specialist
            }
        }

        public static string TypeName(RelicType t) { return t.ToString(); }
        public static string TypeBlurb(RelicType t)
        {
            switch (t)
            {
                case RelicType.Charm: return "Offense: ATK, crit rate or crit damage. Built for Strikers, Vanguards and Specialists.";
                case RelicType.Talisman: return "Guard: HP, DEF, damage taken or Resolve. Built for Guardians and the front row.";
                case RelicType.Idol: return "Tempo: SPD, starting energy or ultimate power. Built for Supports and Controllers.";
                default: return "Craft: skill power, healing or status chance. Built for Healers and Afflictors.";
            }
        }

        public static RelicType Type(RelicItem r) { Convert(r); return (RelicType)r.type; }

        /// <summary>A relic from before the overhaul: its first effect becomes the main one and sets the type; it starts at +0. Nothing else changes.</summary>
        public static bool Convert(RelicItem r)
        {
            if (r == null || r.typed) return false;
            r.typed = true;
            r.type = (int)(r.mods.Count > 0 ? TypeOf(r.mods[0].kind) : RelicType.Charm);
            r.level = 0; r.rerolls = 0;
            return true;
        }

        /// <summary>Converts every saved relic once (Game.AfterLoad).</summary>
        public static bool ConvertAll(SaveData s)
        {
            bool any = false;
            if (s != null && s.relics != null) foreach (var r in s.relics) if (Convert(r)) any = true;
            return any;
        }

        static float Scale(int rarity) { return rarity >= 5 ? 2.1f : rarity == 4 ? 1.5f : 1f; }

        static float Roll(ModKind k, int rarity, bool main, System.Random rng)
        {
            float v = Base(k) * Scale(rarity) * (main ? 1.6f : 1f) * (0.8f + (float)rng.NextDouble() * 0.4f);
            return ModInfo.Flat(k) ? Mathf.Max(1, Mathf.Round(v)) : Mathf.Round(v * 1000f) / 1000f;
        }

        static ModKind NewSide(RelicItem r, System.Random rng, int skip = -1)
        {
            var free = new List<ModKind>();
            foreach (var k in Kinds)
            {
                bool used = false;
                for (int i = 0; i < r.mods.Count; i++) if (i != skip && r.mods[i].kind == k) used = true;
                if (!used) free.Add(k);
            }
            return free[rng.Next(free.Count)];
        }

        /// <summary>A new relic: a 3-star has its main effect and 1 side effect, a 4-star 2, a 5-star 3.</summary>
        public static RelicItem Make(int rarity, System.Random rng) { return Make(rarity, (RelicType)rng.Next(4), rng); }

        public static RelicItem Make(int rarity, RelicType type, System.Random rng)
        {
            rarity = Mathf.Clamp(rarity, 3, 5);
            var r = new RelicItem { uid = "r" + (Game.Save.itemCounter++), rarity = rarity, icon = rng.Next(Mathf.Max(1, Game.DB.relicIcons.Count)), typed = true, type = (int)type };
            var mains = Mains(type);
            var main = mains[rng.Next(mains.Length)];
            r.mods.Add(new StatMod(main, Roll(main, rarity, true, rng)));
            for (int i = 0; i < rarity - 2; i++) { var k = NewSide(r, rng); r.mods.Add(new StatMod(k, Roll(k, rarity, false, rng))); }
            r.name = Prefix[(int)main] + " " + Nouns[(int)type];
            return r;
        }

        /// <summary>The dungeon's relic: about relicClassLean of the time a type the team's classes use, otherwise any type.</summary>
        public static RelicType DropType(IList<string> team, System.Random rng)
        {
            var lean = new List<RelicType>();
            if (team != null) foreach (var id in team) { var c = Game.DB.Character(id); if (c != null) lean.Add(TypeFor(c.Class)); }
            if (lean.Count > 0 && rng.NextDouble() < Cfg.relicClassLean) return lean[rng.Next(lean.Count)];
            return (RelicType)rng.Next(4);
        }

        /// <summary>An effect's value as it works now: the main effect grows relicMainPerLevel a level.</summary>
        public static float Value(RelicItem r, int i)
        {
            if (r == null || i < 0 || i >= r.mods.Count) return 0f;
            float v = r.mods[i].value;
            if (i == 0) { v *= 1f + Cfg.relicMainPerLevel * r.level; if (ModInfo.Flat(r.mods[0].kind)) v = Mathf.Round(v); }
            return v;
        }

        /// <summary>Every effect at its current value (what the hero gets).</summary>
        public static List<StatMod> Effective(RelicItem r)
        {
            var l = new List<StatMod>();
            if (r != null) for (int i = 0; i < r.mods.Count; i++) l.Add(new StatMod(r.mods[i].kind, Value(r, i)));
            return l;
        }

        // ---------- upgrade, reroll, salvage ----------

        public static int UpgradeCost(RelicItem r) { return r == null || r.level >= MaxLevel ? 0 : Cfg.RelicLevelCost(r.rarity); }

        /// <summary>One level: the main effect grows; at +1, +3 and +5 a side effect is added (or, with 4 already, one is raised by half a roll).</summary>
        public static bool Upgrade(RelicItem r, System.Random rng = null)
        {
            if (r == null || r.level >= MaxLevel) return false;
            int cost = UpgradeCost(r);
            if (Game.Save.forgeEmbers < cost) return false;
            rng = rng ?? new System.Random(Environment.TickCount);
            Game.Save.forgeEmbers -= cost;
            r.level++;
            if (r.level % 2 == 1)
            {
                if (r.mods.Count - 1 < MaxSides) { var k = NewSide(r, rng); r.mods.Add(new StatMod(k, Roll(k, r.rarity, false, rng))); }
                else
                {
                    var m = r.mods[1 + rng.Next(r.mods.Count - 1)];
                    float add = Base(m.kind) * Scale(r.rarity) * 0.5f;
                    m.value = ModInfo.Flat(m.kind) ? m.value + Mathf.Max(1, Mathf.Round(add)) : Mathf.Round((m.value + add) * 1000f) / 1000f;
                }
            }
            Game.Commit();
            return true;
        }

        public static int RerollCost(RelicItem r) { return r == null ? 0 : Mathf.RoundToInt(Cfg.RelicRerollBase(r.rarity) * Mathf.Pow(Cfg.relicRerollGrowth, r.rerolls)); }

        /// <summary>Rolls side effect i (1 and up) again: a new kind and value. The main effect can't be rerolled.</summary>
        public static bool Reroll(RelicItem r, int i, System.Random rng = null)
        {
            if (r == null || i < 1 || i >= r.mods.Count) return false;
            int cost = RerollCost(r);
            if (Game.Save.forgeEmbers < cost) return false;
            rng = rng ?? new System.Random(Environment.TickCount);
            Game.Save.forgeEmbers -= cost;
            r.rerolls++;
            var k = NewSide(r, rng, i);
            r.mods[i] = new StatMod(k, Roll(k, r.rarity, false, rng));
            Game.Commit();
            return true;
        }

        /// <summary>Forge Embers from melting a relic: its base, plus part of what levelling it cost.</summary>
        public static int SalvageValue(RelicItem r)
        {
            if (r == null) return 0;
            return Cfg.RelicSalvageBase(r.rarity) + Mathf.RoundToInt(Cfg.relicSalvageRefund * Cfg.RelicLevelCost(r.rarity) * r.level);
        }

        /// <summary>Melts an unequipped relic into Forge Embers.</summary>
        public static int Salvage(RelicItem r)
        {
            if (r == null || EquippedBy(r.uid) != null || !Game.Save.relics.Contains(r)) return 0;
            int e = SalvageValue(r);
            Game.Save.relics.Remove(r);
            Game.Save.forgeEmbers += e;
            Game.Commit();
            return e;
        }

        public static RelicItem Item(string uid)
        {
            if (string.IsNullOrEmpty(uid)) return null;
            foreach (var r in Game.Save.relics) if (r.uid == uid) return r;
            return null;
        }

        public static HeroSave EquippedBy(string uid)
        {
            foreach (var h in Game.Save.heroes) if (h.relic == uid && !string.IsNullOrEmpty(uid)) return h;
            return null;
        }

        public static bool Equip(CharacterData c, RelicItem r)
        {
            var h = Game.Owned(c.id);
            if (h == null || r == null) return false;
            var other = EquippedBy(r.uid);
            if (other != null) other.relic = "";
            h.relic = r.uid;
            Game.Commit();
            return true;
        }

        public static Sprite Icon(RelicItem r)
        {
            var l = Game.DB.relicIcons;
            return l.Count == 0 ? null : l[Mathf.Clamp(r.icon, 0, l.Count - 1)];
        }
    }

    /// <summary>The 7-day login calendar. Rewards Fang Crystals each day, plus gems on day 7.</summary>
    public static class Login
    {
        /// <summary>Claims today's reward if not yet claimed. Returns the day (1-7) claimed, or 0.</summary>
        public static int Check()
        {
            var s = Game.Save;
            if (s.loginDate == Game.Today) return 0;
            s.loginDate = Game.Today;
            s.loginDay = s.loginDay % 7 + 1;
            s.loginsEver++;
            var fangs = Game.DB.loginFangs;
            int f = fangs != null && fangs.Length >= s.loginDay ? fangs[s.loginDay - 1] : 2;
            s.fangCrystals += f;
            s.gems += Game.DB.dailyGems; // the daily supply comes with the login reward
            s.lastDaily = Game.Today;
            if (s.loginDay == 7) s.gems += Game.DB.loginDay7Gems;
            Game.Commit();
            return s.loginDay;
        }
    }
}
