using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Shop rules: daily limits, the rotating Armory, purchases and the items they grant.</summary>
    public static class Shop
    {
        static ShopConfig Cfg { get { return Game.DB.shop; } }

        /// <summary>Resets daily limits and rolls new Armory stock when the day changes.</summary>
        public static void Daily()
        {
            var s = Game.Save;
            if (s.shopDate == Game.Today && s.armoryStock.Count > 0) return;
            bool newDay = s.shopDate != Game.Today;
            s.shopDate = Game.Today;
            if (newDay) { s.purchases.Clear(); s.armoryRefreshes = 0; }
            RollArmory(Game.Today.GetHashCode());
        }

        static void RollArmory(int seed)
        {
            var s = Game.Save;
            s.armoryStock.Clear();
            s.armoryBought.Clear();
            if (Cfg == null) return;
            var pool = new List<ShopItem>();
            foreach (var i in Cfg.armory) if (i != null && i.enabled) pool.Add(i);
            var rng = new System.Random(seed);
            int n = Mathf.Min(Cfg.armorySlots, pool.Count);
            for (int k = 0; k < n; k++)
            {
                int j = rng.Next(pool.Count);
                s.armoryStock.Add(pool[j].id);
                pool.RemoveAt(j);
            }
        }

        public static int RefreshCost { get { return Cfg.refreshGems * (Game.Save.armoryRefreshes + 1); } }

        public static bool RefreshArmory()
        {
            int cost = RefreshCost;
            if (Game.Save.gems < cost) return false;
            Game.Save.gems -= cost;
            Game.Save.armoryRefreshes++;
            RollArmory(Environment.TickCount);
            Game.Commit();
            return true;
        }

        // ---------- Totem Hall: each hero's own Totems ----------
        public const int HeroTotemDaily = 10;

        public static int HeroTotemPrice(CharacterData c) { return c.rarity >= 5 ? 120 : c.rarity == 4 ? 60 : 30; }

        public static int HeroTotemLeft(CharacterData c)
        {
            return Mathf.Max(0, HeroTotemDaily - Bought("totem_" + c.id));
        }

        public static bool BuyHeroTotems(CharacterData c, int n)
        {
            Daily();
            int cost = HeroTotemPrice(c) * n;
            if (n <= 0 || HeroTotemLeft(c) < n || Game.Save.gems < cost) return false;
            Game.Save.gems -= cost;
            PurchaseCount pc = null;
            foreach (var x in Game.Save.purchases) if (x.id == "totem_" + c.id) pc = x;
            if (pc == null) { pc = new PurchaseCount { id = "totem_" + c.id }; Game.Save.purchases.Add(pc); }
            pc.count += n;
            Ascension.AddTotems(c.id, n);
            Game.Commit();
            return true;
        }

        public static List<ShopItem> ArmoryStock()
        {
            Daily();
            var list = new List<ShopItem>();
            foreach (var id in Game.Save.armoryStock)
                foreach (var i in Cfg.armory) if (i != null && i.id == id) { list.Add(i); break; }
            return list;
        }

        public static List<ShopItem> Section(ShopSection sec)
        {
            if (sec == ShopSection.Armory) return ArmoryStock();
            var list = new List<ShopItem>();
            foreach (var i in Cfg.items) if (i != null && i.enabled && i.section == sec) list.Add(i);
            return list;
        }

        public static int Bought(string id)
        {
            foreach (var p in Game.Save.purchases) if (p.id == id) return p.count;
            return 0;
        }

        /// <summary>Purchases left today, or -1 for no limit.</summary>
        public static int BoughtEver(string id)
        {
            foreach (var p in Game.Save.boughtEver) if (p.id == id) return p.count;
            return 0;
        }

        public static int Left(ShopItem i)
        {
            if (i.IsGear) return Game.Save.armoryBought.Contains(i.id) ? 0 : 1;
            int left = -1;
            if (i.dailyLimit > 0) left = Mathf.Max(0, i.dailyLimit - Bought(i.id));
            if (i.lifetimeLimit > 0)
            {
                int ever = Mathf.Max(0, i.lifetimeLimit - BoughtEver(i.id));
                left = left < 0 ? ever : Mathf.Min(left, ever);
            }
            return left;
        }

        public static int Wallet(Currency c) { return c == Currency.Gems ? Game.Save.gems : Game.Save.gold; }

        public static bool CanAfford(ShopItem i) { return Wallet(i.currency) >= i.price; }

        public static bool CanBuy(ShopItem i) { return Left(i) != 0 && CanAfford(i); }

        /// <summary>Spends the price and grants the item. Returns a line describing what was received, or null.</summary>
        public static string Buy(ShopItem i)
        {
            Daily();
            if (!CanBuy(i)) return null;
            if (i.currency == Currency.Gems) Game.Save.gems -= i.price; else Game.Save.gold -= i.price;
            if (i.IsGear) Game.Save.armoryBought.Add(i.id);
            else
            {
                PurchaseCount pc = null;
                foreach (var p in Game.Save.purchases) if (p.id == i.id) pc = p;
                if (pc == null) { pc = new PurchaseCount { id = i.id }; Game.Save.purchases.Add(pc); }
                pc.count++;
                PurchaseCount ever = null;
                foreach (var p in Game.Save.boughtEver) if (p.id == i.id) ever = p;
                if (ever == null) { ever = new PurchaseCount { id = i.id }; Game.Save.boughtEver.Add(ever); }
                ever.count++;
            }
            string got = Grant(i, Game.DB.ActiveEvent);
            Game.Commit();
            return got;
        }

        public static string Grant(ShopItem i, EventData ev)
        {
            var s = Game.Save;
            switch (i.kind)
            {
                case ShopItemKind.Selector: s.selectors += i.amount; return "+" + i.amount + " 5-Star Selector. Use it in Account > Inventory";
                case ShopItemKind.FangCrystal: s.fangCrystals += i.amount; return "+" + i.amount + " Fang Crystal" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.Moonglint: s.moonglints += i.amount; return "+" + i.amount + " Moonglints";
                case ShopItemKind.Totem3: Ascension.AddGeneral(3, i.amount); return "+" + i.amount + " Bronze Totem" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.Totem4: Ascension.AddGeneral(4, i.amount); return "+" + i.amount + " Silver Totem" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.Totem5: Ascension.AddGeneral(5, i.amount); return "+" + i.amount + " Gold Totem" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.SkillScroll: s.scrolls += i.amount; return "+" + i.amount + " Wildlore Scroll" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.ElderTome: s.tomes += i.amount; return "+" + i.amount + " Elder Tome" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.StaminaDrink: s.staminaDrinks += i.amount; return "+" + i.amount + " Stamina Drink" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.EventCurrency:
                    if (ev == null) return null;
                    EventSys.Save(ev).currency += i.amount;
                    return "+" + i.amount + " " + ev.currencyName + "s";
                case ShopItemKind.Gems: s.gems += i.amount; return "+" + i.amount.ToString("N0") + " Aether Gems";
                case ShopItemKind.Gold: s.gold += i.amount; return "+" + i.amount.ToString("N0") + " gold";
                case ShopItemKind.SummonTicket: s.tickets += i.amount; return "+" + i.amount + " Summon Ticket" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.XpTonic: s.tonics += i.amount; return "+" + i.amount + " Wild Tonic" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.BondTreat: s.treats += i.amount; return "+" + i.amount + " Honey Treat" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.AwakeningShard: s.totem5 += i.amount * 5; return "+" + (i.amount * 5) + " Gold Totems"; // retired item: paid out as Totems
                case ShopItemKind.Gear: // retired: weapons come from the Fangforge banner now; old gear items pay out gold
                    s.gold += Mathf.Max(3, i.rarity) * 800 * i.amount;
                    return "+" + (Mathf.Max(3, i.rarity) * 800 * i.amount).ToString("N0") + " gold";
            }
            return null;
        }

        public static string PriceText(ShopItem i) { return i.price <= 0 ? "Free" : i.price.ToString("N0"); }

        public static string Effect(ShopItem i)
        {
            if (i.IsGear) return "+" + i.statValue + " " + i.stat + " · " + i.slot;
            if (i.kind == ShopItemKind.Selector) return "Choose a 5-star";
            switch (i.kind)
            {
                case ShopItemKind.Gems: return "×" + i.amount.ToString("N0") + " gems";
                case ShopItemKind.Gold: return "×" + i.amount.ToString("N0") + " gold";
                default: return "×" + i.amount;
            }
        }

        // ---------- using items ----------

        public static bool UseTonic(HeroSave h)
        {
            if (h == null || Game.Save.tonics <= 0 || h.level >= Game.DB.battle.maxLevel) return false;
            Game.Save.tonics--;
            Game.AddXp(h, Cfg.tonicXp);
            Game.Commit();
            return true;
        }

        /// <summary>Gives a Honey Treat. Returns true if bond rose a level.</summary>
        public static bool UseTreat(string heroId, out bool used)
        {
            used = false;
            var h = Game.Owned(heroId);
            if (h == null || Game.Save.treats <= 0 || h.bond >= 5) return false;
            Game.Save.treats--;
            used = true;
            bool up = Game.AddBond(heroId, Cfg.treatBond);
            Game.Commit();
            return up;
        }

        /// <summary>The 5-star heroes a selector can choose from: the standard banner's pool.</summary>
        public static List<CharacterData> SelectorPool() { return Gacha.Pool(Game.DB, 5); }

        public static bool UseSelector(CharacterData c)
        {
            if (c == null || Game.Save.selectors <= 0 || !SelectorPool().Contains(c)) return false;
            Game.Save.selectors--;
            Gacha.Grant(new PullResult { hero = c });
            Game.Commit();
            return true;
        }


    }
}
