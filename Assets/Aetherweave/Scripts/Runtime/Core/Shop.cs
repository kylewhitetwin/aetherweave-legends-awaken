using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Shop rules: daily limits, purchases and the items they grant.</summary>
    public static class Shop
    {
        static ShopConfig Cfg { get { return Game.DB.shop; } }

        /// <summary>Resets daily limits when the day changes.</summary>
        public static void Daily()
        {
            var s = Game.Save;
            if (s.shopDate == Game.Today) return;
            s.shopDate = Game.Today;
            s.purchases.Clear();
        }

        // Totem Hall: a hero's own Totems are no longer sold (owner, 20 Dec); they come from duplicates, 10 each.

        public static List<ShopItem> Section(ShopSection sec)
        {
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

        /// <summary>One-time selectors (the free Starlight Selector) leave the store once claimed and used.</summary>
        public static bool Hidden(ShopItem i)
        {
            return i != null && i.kind == ShopItemKind.Selector && i.lifetimeLimit > 0 && Left(i) == 0 && Game.Save.selectors <= 0;
        }

        public static bool CanBuy(ShopItem i) { return Left(i) != 0 && CanAfford(i); }

        /// <summary>Spends the price and grants the item. Returns a line describing what was received, or null.</summary>
        public static string Buy(ShopItem i)
        {
            Daily();
            if (!CanBuy(i)) return null;
            if (i.kind == ShopItemKind.EventCurrency && Game.DB.ActiveEvent == null) return null;   // nothing to give: don't charge
            if (i.currency == Currency.Gems) Game.Save.gems -= i.price; else Game.Save.gold -= i.price;
            Game.Save.shopBuys++;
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
                case ShopItemKind.Selector4: s.selectors4 += i.amount; return "+" + i.amount + " 4-Star Selector. Use it in Account > Inventory";
                case ShopItemKind.FangCrystal: s.fangCrystals += i.amount; return "+" + i.amount + " Fang Crystal" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.Moonglint: s.moonglints += i.amount; return "+" + i.amount + " Moonglints";
                case ShopItemKind.Totem3: Ascension.AddGeneral(3, i.amount); return "+" + i.amount + " Bronze Totem" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.Totem4: Ascension.AddGeneral(4, i.amount); return "+" + i.amount + " Silver Totem" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.Totem5: Ascension.AddGeneral(5, i.amount); return "+" + i.amount + " Gold Totem" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.SkillScroll: s.scrolls += i.amount; return "+" + i.amount + (i.amount > 1 ? " Painted Codices" : " Painted Codex");
                case ShopItemKind.ElderTome: s.tomes += i.amount; return "+" + i.amount + (i.amount > 1 ? " Old Codices" : " Old Codex");
                case ShopItemKind.StaminaDrink: s.staminaDrinks += i.amount; return "+" + i.amount + " Stamina Drink" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.EventCurrency:
                    if (ev == null) return null;
                    EventSys.Save(ev).currency += i.amount;
                    return "+" + i.amount + " " + ev.currencyName + "s";
                case ShopItemKind.Gems: s.gems += i.amount; s.fangCrystals += i.fangs; return "+" + i.amount.ToString("N0") + " Aether Gems" + (i.fangs > 0 ? " and " + i.fangs + " Fang Crystal" + (i.fangs > 1 ? "s" : "") : "");
                case ShopItemKind.Gold: s.gold += i.amount; return "+" + i.amount.ToString("N0") + " beans";
                case ShopItemKind.SummonTicket: s.tickets += i.amount; return "+" + i.amount + " Summon Ticket" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.XpTonic: Farm.Add(Farm.DishId("atole"), i.amount); return "+" + i.amount + " Atole";   // dishes replaced Wild Tonics
                case ShopItemKind.FarmSeeds: return Farm.GiveSeedBag(i.amount);
                case ShopItemKind.RareSeeds: return Farm.GiveRareSeeds(i.amount);
                case ShopItemKind.BondTreat: s.treats += i.amount; return "+" + i.amount + " Honey Treat" + (i.amount > 1 ? "s" : "");
                case ShopItemKind.Costume: return Game.GrantCostume(i.costume);
            }
            return null;
        }

        /// <summary>The item's icon; a costume without one shows the costume's portrait.</summary>
        public static Sprite Icon(ShopItem i)
        {
            if (i == null) return null;
            switch (i.kind)   // the farm's painted icons (Resources/Farm) over the content's old tonic art
            {
                case ShopItemKind.XpTonic: { var a = Farm.Art("dish_atole"); if (a != null) return a; break; }
                case ShopItemKind.FarmSeeds: { var a = Farm.Art("seed_bag"); if (a != null) return a; break; }
                case ShopItemKind.RareSeeds: { var a = Farm.Art("seed_rare"); if (a != null) return a; break; }
            }
            if (i.icon != null || i.kind != ShopItemKind.Costume || string.IsNullOrEmpty(i.costume) || Game.DB == null) return i.icon;
            int slash = i.costume.IndexOf('/');
            var c = slash > 0 ? Game.DB.Character(i.costume.Substring(0, slash)) : null;
            if (c == null) return null;
            for (int k = 1; k < c.CostumeCount; k++) if (c.CostumeKey(k) == i.costume) return c.GetPortrait(k);
            return null;
        }

        public static string PriceText(ShopItem i) { return i.price <= 0 ? "Free" : i.price.ToString("N0"); }

        public static string Effect(ShopItem i)
        {
            if (i.kind == ShopItemKind.Selector) return "Choose a 5-star";
            if (i.kind == ShopItemKind.Costume) return "Costume";
            switch (i.kind)
            {
                case ShopItemKind.Gems: return "×" + i.amount.ToString("N0") + " gems" + (i.fangs > 0 ? " · ×" + i.fangs + " Fangs" : "");
                case ShopItemKind.Gold: return "×" + i.amount.ToString("N0") + " beans";
                default: return "×" + i.amount;
            }
        }

        // ---------- using items ----------

        // Wild Tonics are gone: dishes from the Chinampa Fields (Farm.Feed, FarmUI.Feed) do their job.

        /// <summary>Gives a Honey Treat. Returns true if bond rose a level.</summary>
        public static bool UseTreat(string heroId, out bool used)
        {
            used = false;
            var h = Game.Owned(heroId);
            if (h == null || Game.Save.treats <= 0 || h.bond >= Game.BondCap(h.id)) return false;
            Game.Save.treats--;
            used = true;
            bool up = Game.AddBond(heroId, GiftBond(heroId, true));
            Game.Commit();
            return up;
        }

        /// <summary>Bond points a gift gives: a Honey Treat or the gold gift. Every hero takes them the same.</summary>
        public static int GiftBond(string heroId, bool treat)
        {
            int times = !string.IsNullOrEmpty(heroId) && Birthdays.IsHis(Game.Card(heroId), Game.Clock) ? Birthdays.GiftBondTimes : 1;   // twice on his birthday (Kyle, 29 Dec)
            return times * (treat ? Cfg.treatBond : Game.DB.giftBond);   // not a treat: the gold gift
        }

        /// <summary>The 5-star heroes a selector can choose from: the standard banner's pool.</summary>
        public static List<CharacterData> SelectorPool() { return Gacha.Pool(Game.DB, 5); }

        /// <summary>The 4-star heroes a 4-Star Selector can choose from: the standard pool's 4-stars.</summary>
        public static List<CharacterData> Selector4Pool() { return Gacha.Pool(Game.DB, 4); }

        public static bool UseSelector4(CharacterData c)
        {
            if (c == null || Game.Save.selectors4 <= 0 || !Selector4Pool().Contains(c)) return false;
            Game.Save.selectors4--;
            Gacha.Grant(new PullResult { hero = c });
            Game.Commit();
            return true;
        }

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
