using System;
using System.Collections.Generic;

namespace Aetherweave
{
    [Serializable]
    public class HeroSave
    {
        public string id;
        public int level = 1, xp, awakening, bond, bondPoints, costume;
        public string weapon = "", relic = "";
        public string petDate = "";
        public int petCount;
    }

    [Serializable]
    public class PurchaseCount
    {
        public string id;
        public int count;
    }

    [Serializable]
    public class EventSave
    {
        public string id;
        public int currency, bestScore;
        public List<string> cleared = new List<string>();
        public List<string> firstClaimed = new List<string>();
        public List<PurchaseCount> bought = new List<PurchaseCount>();
        public List<int> miniClaimed = new List<int>();
    }

    [Serializable]
    public class GearItem
    {
        public string id, name;
        public GearSlot slot;
        public int rarity;
        public StatKind stat;
        public int value;
    }

    [Serializable]
    public class PitySave
    {
        public string bannerId;
        public int pity5, pity4;
        public bool guaranteed;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int gems, gold;
        public List<HeroSave> heroes = new List<HeroSave>();
        public List<string> team = new List<string>();
        public List<PitySave> pity = new List<PitySave>();
        public List<string> cleared = new List<string>();
        public List<string> readStories = new List<string>();
        public List<string> seenIntros = new List<string>();
        public List<GearItem> gear = new List<GearItem>();
        public List<string> history = new List<string>();
        public string lastDaily = "", talkDate = "", companion = "";
        public int talkCount, gearCounter = 1;

        // shop and items
        public int tickets, tonics, treats, shards;
        public string shopDate = "";
        public List<PurchaseCount> purchases = new List<PurchaseCount>();
        public List<string> armoryStock = new List<string>();
        public List<string> armoryBought = new List<string>();
        public int armoryRefreshes;
        public int selectors, staminaDrinks;
        public List<PurchaseCount> boughtEver = new List<PurchaseCount>();

        // stamina and account
        public int stamina = -1;
        public long staminaStamp;
        public string refillDate = "";
        public int refillCount;
        public int accountXp, battlesWon, staminaSpent, summons;
        public string playerName = "Weaver", title = "Last Weaver", created = "";
        public List<string> redeemed = new List<string>();
        public List<EventSave> events = new List<EventSave>();
    }
}
