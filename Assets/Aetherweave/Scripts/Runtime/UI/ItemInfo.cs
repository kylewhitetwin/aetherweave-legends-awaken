using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// What each item and currency does and where it comes from, for the long-press details popup
    /// (inventory, mail rewards). Numbers come from the live config, so they stay right after rebalancing.
    /// </summary>
    public static class ItemInfo
    {
        public static string Name(ShopItemKind k)
        {
            switch (k)
            {
                case ShopItemKind.Gems: return "Aether Gems";
                case ShopItemKind.Gold: return "Cacao Beans";
                case ShopItemKind.SummonTicket: return "Summon Ticket";
                case ShopItemKind.Selector: return "5-Star Selector";
                case ShopItemKind.Selector4: return "4-Star Selector";
                case ShopItemKind.StaminaDrink: return "Stamina Drink";
                case ShopItemKind.XpTonic: return "Atole";
                case ShopItemKind.FarmSeeds: return "Seed Bag";
                case ShopItemKind.RareSeeds: return "Rare Seeds";
                case ShopItemKind.BondTreat: return "Honey Treat";
                case ShopItemKind.SkillScroll: return "Painted Codex";
                case ShopItemKind.ElderTome: return "Old Codex";
                case ShopItemKind.Totem3: return "Bronze Totem";
                case ShopItemKind.Totem4: return "Silver Totem";
                case ShopItemKind.Totem5: return "Gold Totem";
                case ShopItemKind.FangCrystal: return "Fang Crystal";
                case ShopItemKind.Moonglint: return "Moonglint";
                case ShopItemKind.EventCurrency: { var ev = Game.DB.ActiveEvent; return ev != null ? ev.currencyName : "Event currency"; }
            }
            return k.ToString();
        }

        /// <summary>"What it does" and "How to get it", as rich text.</summary>
        public static string Describe(ShopItemKind k)
        {
            var db = Game.DB;
            var cfg = db.battle;
            int pull = db.gacha != null ? db.gacha.costPerPull : 100;
            string does = "", get = "";
            switch (k)
            {
                case ShopItemKind.Gems:
                    does = "The premium currency. " + pull + " gems buy one summon on a hero banner (" + (pull * 10).ToString("N0") + " for ten). Also refills stamina and buys Totems and Fang Crystals in the Shop.";
                    get = "The daily " + LoginUI.Title.ToLowerInvariant() + " (" + db.dailyGems + " a day, more on day 7), first clears of stages, events, towers, redeem codes and mail."; break;
                case ShopItemKind.Gold:
                    does = "The money of Tonatitlan, \"beans\" for short: real cacao beans, counted out in every market. Levels up heroes and their moves, buys gifts that raise bond, and pays for many Shop items.";
                    get = "Daily missions, first wins in the campaign, events, towers, the Chinampa Fields, salvaging relics, and trading Aether Gems in the Shop."; break;
                case ShopItemKind.SummonTicket:
                    does = "Pays for one summon on any hero banner instead of " + pull + " Aether Gems.";
                    get = "The Shop, events and their mini-games, towers, redeem codes, the Moonglint rebate exchange and the forge rebate on the weapon banner."; break;
                case ShopItemKind.Selector:
                    does = "Choose any 5-star hero from the standard banner and recruit them. Use it from Account > Inventory.";
                    get = "The Shop."; break;
                case ShopItemKind.Selector4:
                    does = "Choose any 4-star hero from the standard banner and recruit him (a hero you own gets Totems instead). Use it from Account > Inventory.";
                    get = "Finishing the Weaver's Path."; break;
                case ShopItemKind.StaminaDrink:
                    does = "Restores " + (db.shop != null ? db.shop.staminaDrink : 60) + " stamina right away. Stamina can go over the maximum this way.";
                    get = "The Shop and events."; break;
                case ShopItemKind.XpTonic:
                    does = "A warm maize drink: 400 EXP and a little bond for one hero. Bigger dishes (Tamales, Milpa Stew, Xocolatl, Metzxochitl Tea) give more. Feed it on a hero's Stats tab.";
                    get = "Cooked in the Kitchen from maize grown in the Chinampa Fields; also the Shop and the Weaver's Path."; break;
                case ShopItemKind.FarmSeeds:
                    does = "Everyday seeds (maize, beans, squash, chili, tule reeds) to plant in the Chinampa Fields.";
                    get = "The Shop, and the Tianguis in the Market."; break;
                case ShopItemKind.RareSeeds:
                    does = "Rare seeds: cacao, maguey or Metzxochitl, for the best dishes.";
                    get = "Bosses, events and lucky harvests."; break;
                case ShopItemKind.BondTreat:
                    does = "Raises bond with one hero by " + (db.shop != null ? db.shop.treatBond : 60) + ". Bond unlocks their stories and makes them a little stronger.";
                    get = "The Shop, events and redeem codes."; break;
                case ShopItemKind.SkillScroll:
                    does = "Levels a hero's moves from 1 to " + cfg.moveTomeFromLevel + " (with some beans). Stronger moves hit harder and heal more.";
                    get = "Battle tower rewards."; break;
                case ShopItemKind.ElderTome:
                    does = "Levels a hero's moves from " + cfg.moveTomeFromLevel + " to " + cfg.moveMaxLevel + " (with some beans).";
                    get = "Battle tower rewards, on the higher floors."; break;
                case ShopItemKind.Totem3:
                case ShopItemKind.Totem4:
                case ShopItemKind.Totem5:
                    int r = k == ShopItemKind.Totem3 ? 3 : k == ShopItemKind.Totem4 ? 4 : 5;
                    does = "Ascends any " + r + "-star hero, like his own Totems. Every rank costs " + Game.DB.gacha.rankCost + " Totems and raises all stats, with a bigger jump every fifth rank.";
                    get = "The Shop's Totem Hall (a few a day, for beans) and events" + (r < 5 ? ", and battle towers" : "") + ". Every duplicate hero gives " + Game.DB.gacha.DupTotems(r) + " of his own Totems: one rank."; break;
                case ShopItemKind.FangCrystal:
                    does = "Pays for summons on the Fangforge weapon banner, which forges weapons and signature weapons.";
                    get = "The daily " + LoginUI.Title.ToLowerInvariant() + ", first clears of stages, events, towers, redeem codes, the Moonglint rebate exchange and the Shop."; break;
                case ShopItemKind.Moonglint:
                    does = "A rebate from summoning. Trade Moonglints for Summon Tickets and Fang Crystals in Summon > Rebate exchange.";
                    get = "Every hero summon earns some, and duplicates earn more."; break;
                case ShopItemKind.EventCurrency:
                    does = "Spend it in the event store before the event ends.";
                    get = "Event missions, trials and the mini-game."; break;
                default:
                    does = "A game item."; break;
            }
            return "<color=#e3b341><b>What it does</b></color>\n" + does + (get != "" ? "\n\n<color=#e3b341><b>How to get it</b></color>\n" + get : "");
        }

        /// <summary>How many the player holds, or -1 where a count means nothing (seeds, costumes, outside an event).</summary>
        public static int Owned(ShopItemKind k)
        {
            var s = Game.Save;
            switch (k)
            {
                case ShopItemKind.Gems: return s.gems;
                case ShopItemKind.Gold: return s.gold;
                case ShopItemKind.SummonTicket: return s.tickets;
                case ShopItemKind.Selector: return s.selectors;
                case ShopItemKind.Selector4: return s.selectors4;
                case ShopItemKind.StaminaDrink: return s.staminaDrinks;
                case ShopItemKind.XpTonic: return Farm.Count(Farm.DishId("atole"));
                case ShopItemKind.BondTreat: return s.treats;
                case ShopItemKind.SkillScroll: return s.scrolls;
                case ShopItemKind.ElderTome: return s.tomes;
                case ShopItemKind.Totem3: return s.totem3;
                case ShopItemKind.Totem4: return s.totem4;
                case ShopItemKind.Totem5: return s.totem5;
                case ShopItemKind.FangCrystal: return s.fangCrystals;
                case ShopItemKind.Moonglint: return s.moonglints;
                case ShopItemKind.EventCurrency: { var ev = Game.DB.ActiveEvent; return ev != null ? EventSys.Save(ev).currency : -1; }
            }
            return -1;
        }

        /// <summary>A shop card's details (hold the card): the full description, then the item's own entry.</summary>
        public static void ShowShopItem(ShopItem item)
        {
            if (item == null) return;
            int owned = Owned(item.kind);
            string body = (owned >= 0 ? "<color=#cbb99e>You have</color> <b>" + owned.ToString("N0") + "</b>\n\n" : "") +
                          (string.IsNullOrEmpty(item.description) ? "" : item.description + "\n\n") +
                          (item.kind == ShopItemKind.Costume ? "<color=#e3b341><b>What it does</b></color>\nChanges his look only. Pick it on his Costumes tab." : Describe(item.kind));
            GameRoot.I.Info(item.displayName, Shop.Icon(item), Color.white, body);
        }

        public static void Show(ShopItemKind k, int owned = -1)
        {
            string body = (owned >= 0 ? "<color=#cbb99e>You have</color> <b>" + owned.ToString("N0") + "</b>\n\n" : "") + Describe(k);
            Sprite icon = k == ShopItemKind.EventCurrency && Game.DB.ActiveEvent != null ? Game.DB.ActiveEvent.currencyIcon : AccountScreen.IconFor(k);
            GameRoot.I.Info(Name(k), icon, Color.white, body);
        }

        /// <summary>Details for the currency cards at the top of the inventory.</summary>
        public static void ShowCurrency(string name, Sprite icon, string value)
        {
            string body;
            switch (name)
            {
                case "Aether Gems": body = Describe(ShopItemKind.Gems); break;
                case "Gold": case "Cacao Beans": body = Describe(ShopItemKind.Gold); break;
                case "Fang Crystals": body = Describe(ShopItemKind.FangCrystal); break;
                case "Moonglints": body = Describe(ShopItemKind.Moonglint); break;
                case "Stamina":
                    body = "<color=#e3b341><b>What it does</b></color>\nEvent battles cost stamina. It refills by itself over time: " + Account.NextText + ". Once full it keeps filling at half speed for " + Game.DB.staminaOverflowDays.ToString("0.#") + " days, up to " + Account.StaminaTop.ToString("N0") + ".\n\n<color=#e3b341><b>How to get more</b></color>\nWait, level up your account (the maximum grows), drink a Stamina Drink, or tap + on the stamina counter to refill with Aether Gems.";
                    break;
                case "Forge rebate":
                    var g = Game.DB.gacha;
                    body = "<color=#e3b341><b>What it does</b></color>\nEach summon on the Fangforge weapon banner adds " + g.forgeRebatePerPull + ". At " + g.forgeRebatePerTicket + " you can redeem a free Summon Ticket on the weapon banner page.";
                    break;
                default: body = Describe(ShopItemKind.EventCurrency); break;
            }
            GameRoot.I.Info(name, icon, Color.white, "<color=#cbb99e>You have</color> <b>" + value + "</b>\n\n" + body);
        }
    }
}
