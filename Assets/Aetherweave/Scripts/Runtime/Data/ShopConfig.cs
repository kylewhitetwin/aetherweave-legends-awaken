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
        [Tooltip("Purchases allowed per day. 0 means no limit.")]
        public int dailyLimit;
        [Tooltip("Purchases allowed ever (per account, or per event in an event store). 0 means no limit.")]
        public int lifetimeLimit;
        public Sprite icon;
        public bool enabled = true;

        [Header("Gear (Armory items only)")]
        public GearSlot slot = GearSlot.Weapon;
        [Range(3, 5)] public int rarity = 3;
        public StatKind stat = StatKind.ATK;
        public int statValue = 20;

        public bool IsGear { get { return kind == ShopItemKind.Gear; } }
    }

    /// <summary>Shop catalogue and prices. Edit in Aetherweave > Labs > Shop Lab.</summary>
    [CreateAssetMenu(menuName = "Aetherweave/Shop Config", fileName = "ShopConfig")]
    public class ShopConfig : ScriptableObject
    {
        [Header("Shopkeeper")]
        public CharacterData shopkeeper;
        public string shopName = "Wild Bazaar";
        public List<string> keeperLines = new List<string>();

        [Header("Fixed stock")]
        [Tooltip("Deals, Summoning, Supplies and Exchange items. Daily limits reset at midnight.")]
        public List<ShopItem> items = new List<ShopItem>();

        [Header("Armory")]
        [Tooltip("Weapons and relics. A random selection is on sale each day; each can be bought once per rotation.")]
        public List<ShopItem> armory = new List<ShopItem>();
        [Range(1, 12)] public int armorySlots = 6;
        [Tooltip("Gem cost to refresh the Armory early. Each refresh on the same day costs this much more.")]
        public int refreshGems = 50;

        [Header("Item effects")]
        [Tooltip("EXP given by one Wild Tonic.")]
        public int tonicXp = 400;
        [Tooltip("Bond points given by one Honey Treat (100 points = one bond level).")]
        public int treatBond = 60;
        [Tooltip("Stamina restored by one Stamina Drink.")]
        public int staminaDrink = 60;

        public ShopItem Find(string id)
        {
            foreach (var i in items) if (i != null && i.id == id) return i;
            foreach (var i in armory) if (i != null && i.id == id) return i;
            return null;
        }
    }
}
