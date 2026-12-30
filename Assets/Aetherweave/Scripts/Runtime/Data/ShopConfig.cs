using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    [Serializable]
    public class ShopItem
    {
        public string id = "item";
        public string displayName = "Item";
        [TextArea(2, 3)] public string description;
        public ShopItemKind kind = ShopItemKind.Gems;
        public ShopSection section = ShopSection.Supplies;
        public Currency currency = Currency.Gold;
        [Tooltip("0 makes the item free.")]
        public int price = 100;
        [Tooltip("How many gems, gold, tickets or items one purchase gives.")]
        public int amount = 1;
        [Tooltip("Fang Crystals that come with it, on top.")]
        public int fangs;
        [Tooltip("Purchases allowed per day. 0 means no limit.")]
        public int dailyLimit;
        [Tooltip("Purchases allowed ever (per account, or per event in an event store). 0 means no limit.")]
        public int lifetimeLimit;
        public Sprite icon;
        public bool enabled = true;
        [Tooltip("Costume items only: the costume to give, \"hero id/costume id\" (e.g. kael/ronin-ashwalker). Give it a Lifetime Limit of 1.")]
        public string costume;
    }

    /// <summary>Who runs one shop counter (section), with their own greeting and thank-you lines.</summary>
    [Serializable]
    public class ShopKeeper
    {
        public ShopSection section = ShopSection.Deals;
        public CharacterData character;
        [Tooltip("Said when the counter opens and when the keeper is tapped.")]
        public List<string> lines = new List<string>();
        [Tooltip("Said after a purchase.")]
        public List<string> thanks = new List<string>();
    }

    /// <summary>Shop catalogue and prices. Edit in Aetherweave > Labs > Shop Lab.</summary>
    [CreateAssetMenu(menuName = "Aetherweave/Shop Config", fileName = "ShopConfig")]
    public class ShopConfig : ScriptableObject
    {
        [Header("Shopkeeper")]
        public CharacterData shopkeeper;
        public string shopName = "Wild Bazaar";
        public List<string> keeperLines = new List<string>();
        [Tooltip("A keeper for each counter. A counter without one uses the shopkeeper and lines above.")]
        public List<ShopKeeper> keepers = new List<ShopKeeper>();

        [Header("Fixed stock")]
        [Tooltip("Deals, Summoning, Supplies and Exchange items. Daily limits reset at midnight.")]
        public List<ShopItem> items = new List<ShopItem>();

        [Header("Item effects")]
        [Tooltip("EXP given by one Atole (Wild Tonics are now dishes; see Farm.cs).")]
        public int tonicXp = 400;
        [Tooltip("Bond points given by one Honey Treat (100 points = one bond level).")]
        public int treatBond = 60;
        [Tooltip("Stamina restored by one Stamina Drink.")]
        public int staminaDrink = 60;

        public ShopKeeper Keeper(ShopSection s)
        {
            foreach (var k in keepers) if (k != null && k.section == s && k.character != null) return k;
            return null;
        }

        public ShopItem Find(string id)
        {
            foreach (var i in items) if (i != null && i.id == id) return i;
            return null;
        }
    }
}
