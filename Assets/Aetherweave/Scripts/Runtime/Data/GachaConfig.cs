using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    [CreateAssetMenu(menuName = "Aetherweave/Gacha Config", fileName = "GachaConfig")]
    public partial class GachaConfig : ScriptableObject
    {
        public int costPerPull = 100;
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
        [Header("Weapons in hero banners (owner, 23 Dec)")]
        [Tooltip("Every hero banner mixes weapons into its 3- and 4-star results. 5-stars are always heroes.")]
        public bool weaponsInHeroBanners = true;
        [Tooltip("Share of natural 4-star results that are a 4-star weapon. The every-10 guarantee always gives a hero.")]
        [Range(0, 1)] public float weaponShare4 = 1f / 3f;
        [Tooltip("Share of 3-star results that are a 3-star weapon.")]
        [Range(0, 1)] public float weaponShare3 = 1f / 3f;
        /// <summary>True when this hero banner mixes weapons in (all of them, or the old per-banner test switch).</summary>
        public bool MixesWeapons(BannerData b) { return b != null && (weaponsInHeroBanners || b.mixWeapons); }
        [Header("Duplicates")]
        [Tooltip("Standard banner: every this many summons, a 5-Star Choice Letter (a 5-Star Selector) arrives in Mail.")]
        public int choiceLetterEvery = 300;
        public int maxAwakening = 6;
        public int overflowGoldPerStar = 1000;
        [Header("Ascension (duplicates and Totems)")]
        [Tooltip("Totems for every ascension rank, any hero, any rank (owner, 20 Dec: one duplicate = one rank).")]
        public int rankCost = 10;
        [Tooltip("A hero's own Totems from a duplicate summon, any rarity.")]
        public int dupTotems = 10;
        [Tooltip("Old per-rank costs, no longer used (rankCost replaced them).")]
        public int[] ascCost3 = { 5, 5, 5, 8, 8, 8, 12, 12, 12 };
        public int[] ascCost4 = { 6, 6, 6, 6, 10, 10, 10, 10, 15, 15, 15, 15 };
        public int[] ascCost5 = { 8, 8, 8, 8, 8, 14, 14, 14, 14, 14, 20, 20, 20, 20, 20 };
        [Tooltip("Old per-rarity duplicate Totems, no longer used (dupTotems replaced them).")]
        public int dupTotems3 = 10, dupTotems4 = 20, dupTotems5 = 40;

        [Header("Summon rebate (Moonglints)")]
        public int rebate3 = 1, rebate4 = 5, rebate5 = 15;
        [Tooltip("Moonglints for one Summon Ticket in the rebate exchange.")]
        public int moonglintsPerTicket = 60;
        public int moonglintsPerFang = 40;

        /// <summary>The clock banners close by (tests replace it).</summary>
        [AutoStaticsCleanup] public static Func<DateTime> Clock = () => DateTime.Now;

        /// <summary>A limited banner whose end date has passed: hidden, and its featured hero is now standard.</summary>
        public static bool Ended(BannerData b)
        {
            DateTime end;
            return b != null && b.limited && !string.IsNullOrEmpty(b.endDate) && DateTime.TryParse(b.endDate, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out end) && Clock() >= end.Date.AddDays(1);
        }

        /// <summary>A banner with a start date still ahead: hidden until that day.</summary>
        public static bool Upcoming(BannerData b) { return b != null && Before(b.startDate); }

        /// <summary>True while today is before the given date (yyyy-MM-dd); false for no date.</summary>
        public static bool Before(string date)
        {
            DateTime start;
            return !string.IsNullOrEmpty(date) && DateTime.TryParse(date, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out start) && Clock() < start.Date;
        }

        /// <summary>True from the day after the given date (yyyy-MM-dd); false for no date.</summary>
        public static bool After(string date)
        {
            DateTime end;
            return !string.IsNullOrEmpty(date) && DateTime.TryParse(date, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out end) && Clock() >= end.Date.AddDays(1);
        }

        public static bool Ended(WeaponBannerData b) { return b != null && b.limited && After(b.endDate); }
        public static bool Upcoming(WeaponBannerData b) { return b != null && Before(b.startDate); }

        /// <summary>Open weapon banners, in order. With no list (an old project) the single Fangforge from the old fields.</summary>
        public List<WeaponBannerData> OpenWeaponBanners()
        {
            var l = new List<WeaponBannerData>();
            if (weaponBanners == null || weaponBanners.Count == 0)
            {
                if (legacyForge == null) legacyForge = new WeaponBannerData { id = "fangforge", name = weaponBannerName, art = weaponBannerArt };
                legacyForge.name = weaponBannerName; legacyForge.art = weaponBannerArt; legacyForge.featured5 = weaponFeatured5; legacyForge.featured4 = weaponFeatured4;
                l.Add(legacyForge);
                return l;
            }
            foreach (var b in weaponBanners) if (b != null && b.enabled && !Ended(b) && !Upcoming(b)) l.Add(b);
            return l;
        }
        [NonSerialized] WeaponBannerData legacyForge;

        /// <summary>A weapon banner's featured 5-star, or null: none set, or its hero's banner has ended and the weapon is standard now.</summary>
        public WeaponData Featured5(WeaponBannerData b)
        {
            if (b == null || b.featured5 == null) return null;
            var w = b.featured5;
            if (w.signatureOwner != null && w.signatureOwner.limited && InStandard(w.signatureOwner)) return null;
            return w;
        }

        /// <summary>A banner's own gate: test-only banners need test mode; opensAfter needs that stage cleared (test mode skips it).</summary>
        public static bool Unlocked(BannerData b)
        {
            if (b == null) return false;
            if (b.testOnly && !TestMode.On) return false;
            if (string.IsNullOrEmpty(b.opensAfter) || TestMode.On) return true;
            return Game.Save != null && Game.Save.cleared != null && Game.Save.cleared.Contains(b.opensAfter);
        }

        /// <summary>Open banners, in order (upcoming and ended limited banners are left out).</summary>
        public List<BannerData> OpenBanners()
        {
            var l = new List<BannerData>();
            foreach (var b in banners) if (b != null && b.enabled && !Ended(b) && !Upcoming(b) && Unlocked(b)) l.Add(b);
            return l;
        }

        /// <summary>In the standard summon pool: any pool hero that isn't limited, plus limited heroes whose featured banner has ended.</summary>
        public bool InStandard(CharacterData c)
        {
            if (c == null || !c.inGachaPool || c.unreleased) return false;
            if (c.act2Pool && !Game.Act2Started) return false;   // Lin Yunshan: the Act 1 gift, summonable from Act 2 (owner, 26 Dec)
            if (!c.limited) return true;
            foreach (var b in banners) if (b != null && b.featured5 == c && Ended(b)) return true;
            return false;
        }

        /// <summary>The standard banner's wishlist opens once the first featured hero has joined the standard banner (owner, 18 Dec).</summary>
        public bool WishlistOpen
        {
            get { foreach (var b in banners) if (b != null && b.featured5 != null && Ended(b)) return true; return false; }
        }

        /// <summary>In the standard weapon pool: pool weapons, plus the signature weapon of a past featured hero.</summary>
        public bool WeaponInPool(WeaponData w)
        {
            if (w == null) return false;
            if (w.inGachaPool) return true;
            return w.signatureOwner != null && w.signatureOwner.limited && InStandard(w.signatureOwner);
        }

        /// <summary>The featured 5-star weapon on the first open weapon banner that has one (null if none).</summary>
        public WeaponData WeaponRateUp5
        {
            get
            {
                if (weaponBanners != null && weaponBanners.Count > 0)
                {
                    foreach (var b in OpenWeaponBanners()) { var f = Featured5(b); if (f != null) return f; }
                    return null;
                }
                var w = weaponFeatured5;
                if (w != null && w.signatureOwner != null && w.signatureOwner.limited && InStandard(w.signatureOwner)) return null;
                return w;
            }
        }

        [Header("Weapon banners")]
        [Tooltip("Every weapon banner: the standard Fangforge and the signature banners, with their dates. Rates, cost and pity below are shared.")]
        public List<WeaponBannerData> weaponBanners = new List<WeaponBannerData>();
        [Tooltip("Old single-banner settings: used only while the list above is empty.")]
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

        [Header("Armory (placeholder numbers: the economy pass sets them)")]
        [Tooltip("Forge Embers from melding one 3-, 4- or 5-star weapon; each + it carries counts as another copy.")]
        public int meldEmbers3 = 1, meldEmbers4 = 5, meldEmbers5 = 25;
        [Tooltip("Forge Embers for one Temper Stone (a stand-in duplicate) of each rarity.")]
        public int temperCost3 = 4, temperCost4 = 20, temperCost5 = 100;
        [Tooltip("Forge Embers for one Fang Crystal.")]
        public int fangCrystalEmbers = 8;

        [Header("Relics (overhaul, 22 Dec 2026; placeholder numbers: the economy pass sets them)")]
        [Tooltip("Forge Embers for each relic level (+1 to +5) of a 3-, 4- or 5-star relic.")]
        public int relicLevelCost3 = 3, relicLevelCost4 = 8, relicLevelCost5 = 20;
        [Tooltip("Forge Embers for a relic's first reroll; each later reroll on the same relic costs relicRerollGrowth times more.")]
        public int relicRerollCost3 = 4, relicRerollCost4 = 10, relicRerollCost5 = 25;
        public float relicRerollGrowth = 1.5f;
        [Tooltip("Forge Embers from salvaging a 3-, 4- or 5-star relic at +0; it also returns relicSalvageRefund of the embers spent levelling it.")]
        public int relicSalvage3 = 1, relicSalvage4 = 3, relicSalvage5 = 8;
        [Range(0, 1)] public float relicSalvageRefund = 0.5f;
        [Tooltip("Each relic level raises its main effect by this share of its +0 value.")]
        public float relicMainPerLevel = 0.1f;
        [Tooltip("Chance the dungeon's relic is a type the team's classes use (otherwise any type).")]
        [Range(0, 1)] public float relicClassLean = 0.6f;

        public int RelicLevelCost(int rarity) { return rarity >= 5 ? relicLevelCost5 : rarity == 4 ? relicLevelCost4 : relicLevelCost3; }
        public int RelicRerollBase(int rarity) { return rarity >= 5 ? relicRerollCost5 : rarity == 4 ? relicRerollCost4 : relicRerollCost3; }
        public int RelicSalvageBase(int rarity) { return rarity >= 5 ? relicSalvage5 : rarity == 4 ? relicSalvage4 : relicSalvage3; }

        public int MeldEmbers(int rarity) { return rarity >= 5 ? meldEmbers5 : rarity == 4 ? meldEmbers4 : meldEmbers3; }
        public int TemperCost(int rarity) { return rarity >= 5 ? temperCost5 : rarity == 4 ? temperCost4 : temperCost3; }

        public int MaxAscension(int rarity) { return Mathf.Clamp(rarity, 3, 5) * 3; }

        /// <summary>Totems needed to go from rank asc to asc+1, or -1 at max.</summary>
        public int AscCost(int rarity, int asc)
        {
            if (asc < 0 || asc >= MaxAscension(rarity)) return -1;
            return Mathf.Max(1, rankCost);
        }

        public int DupTotems(int rarity) { return Mathf.Max(1, dupTotems); }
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
