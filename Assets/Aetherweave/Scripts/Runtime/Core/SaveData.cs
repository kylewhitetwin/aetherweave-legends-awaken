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
    }
}
