using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    [CreateAssetMenu(menuName = "Aetherweave/Gacha Config", fileName = "GachaConfig")]
    public class GachaConfig : ScriptableObject
    {
        public int costPerPull = 160;
        public int multiPullCount = 10;
        [Header("5-star")]
        [Range(0, 1)] public float baseRate5 = 0.05f;
        [Tooltip("Pull number after which the 5-star rate starts rising.")]
        public int softPityStart = 40;
        [Range(0, 1)] public float softPityStep = 0.06f;
        [Tooltip("A 5-star is guaranteed on this pull.")]
        public int hardPity = 50;
        [Header("4-star")]
        [Range(0, 1)] public float rate4 = 0.13f;
        [Tooltip("A 4-star or better is guaranteed every this many pulls.")]
        public int pity4 = 10;
        [Header("Duplicates")]
        public int maxAwakening = 6;
        public int overflowGoldPerStar = 1000;
        [Header("Ascension (duplicates and Totems)")]
        [Tooltip("Totems needed for each ascension rank, by rarity. 3-star: 9 ranks, 4-star: 12, 5-star: 15.")]
        public int[] ascCost3 = { 5, 5, 5, 8, 8, 8, 12, 12, 12 };
        public int[] ascCost4 = { 6, 6, 6, 6, 10, 10, 10, 10, 15, 15, 15, 15 };
        public int[] ascCost5 = { 8, 8, 8, 8, 8, 14, 14, 14, 14, 14, 20, 20, 20, 20, 20 };
        [Tooltip("Hero Totems from a duplicate summon, by rarity.")]
        public int dupTotems3 = 10, dupTotems4 = 20, dupTotems5 = 40;

        [Header("Summon rebate (Moonglints)")]
        public int rebate3 = 1, rebate4 = 5, rebate5 = 15;
        [Tooltip("Moonglints for one Summon Ticket in the rebate exchange.")]
        public int moonglintsPerTicket = 60;
        public int moonglintsPerFang = 40;

        [Header("Weapon banner")]
        public string weaponBannerName = "Fangforge Armory";
        public Sprite weaponBannerArt;
        [Tooltip("Fang Crystals per weapon summon.")]
        public int weaponCost = 1;
        [Range(0, 1)] public float weaponRate5 = 0.08f;
        [Range(0, 1)] public float weaponRate4 = 0.25f;
        public int weaponSoftPityStart = 30;
        [Range(0, 1)] public float weaponSoftPityStep = 0.08f;
        public int weaponHardPity = 40;
        public int weaponPity4 = 8;
        [Range(0, 1)] public float weaponFeatured5Chance = 0.75f;
        public WeaponData weaponFeatured5;
        public List<WeaponData> weaponFeatured4 = new List<WeaponData>();
        [Tooltip("Rebate points per weapon summon, and points needed for one character Summon Ticket.")]
        public int forgeRebatePerPull = 1;
        public int forgeRebatePerTicket = 10;

        public int MaxAscension(int rarity) { return Mathf.Clamp(rarity, 3, 5) * 3; }

        /// <summary>Totems needed to go from rank asc to asc+1, or -1 at max.</summary>
        public int AscCost(int rarity, int asc)
        {
            var t = rarity >= 5 ? ascCost5 : rarity == 4 ? ascCost4 : ascCost3;
            if (t == null || asc < 0 || asc >= Mathf.Min(t.Length, MaxAscension(rarity))) return -1;
            return t[asc];
        }

        public int DupTotems(int rarity) { return rarity >= 5 ? dupTotems5 : rarity == 4 ? dupTotems4 : dupTotems3; }
        public int Rebate(int rarity) { return rarity >= 5 ? rebate5 : rarity == 4 ? rebate4 : rebate3; }

        public float WeaponRate5At(int pull)
        {
            if (pull >= weaponHardPity) return 1f;
            float r = weaponRate5;
            if (pull > weaponSoftPityStart) r += (pull - weaponSoftPityStart) * weaponSoftPityStep;
            return Mathf.Clamp01(r);
        }

        [Header("Banners")]
        public List<BannerData> banners = new List<BannerData>();

        public float Rate5At(int pullNumber)
        {
            if (pullNumber >= hardPity) return 1f;
            float r = baseRate5;
            if (pullNumber > softPityStart) r += (pullNumber - softPityStart) * softPityStep;
            return Mathf.Clamp01(r);
        }
    }
}
