using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    public enum WeaponType { Claws, Blade, Greatsword, Axe, Hammer, Spear, Bow, Staff, Tome, Dagger, Shield, Fan, Lute, Cards, Gauntlets }

    /// <summary>
    /// A weapon banner (owner, 21 Dec): the permanent standard Fangforge (no featured 5-star) and a limited signature
    /// banner for each featured hero, running with his hero banner. All weapon banners share one pity
    /// (Save.weaponPity); a lost 50/50 on a signature banner carries its guarantee to the next one.
    /// </summary>
    [System.Serializable]
    public class WeaponBannerData
    {
        public string id = "forge";
        public string name = "Weapon Banner";
        public string subtitle = "";
        [Tooltip("Optional 16:9 art behind the banner. Without it the banner shows the featured hero and weapon.")]
        public Sprite art;
        public bool enabled = true;
        [Tooltip("Limited banners close the day after their end date.")]
        public bool limited;
        [Tooltip("Optional: the first day it opens (yyyy-MM-dd). Before then it's hidden.")]
        public string startDate = "";
        [Tooltip("Limited only: the last day it runs (yyyy-MM-dd).")]
        public string endDate = "";
        [Tooltip("The featured 5-star (a signature weapon), or none for the standard banner.")]
        public WeaponData featured5;
        public List<WeaponData> featured4 = new List<WeaponData>();
    }

    /// <summary>A weapon from the weapon banner. Signature weapons can only be equipped by their owner.</summary>
    [CreateAssetMenu(menuName = "Aetherweave/Weapon", fileName = "Weapon")]
    public class WeaponData : ScriptableObject
    {
        public string id = "weapon";
        public string displayName = "Weapon";
        [Range(3, 5)] public int rarity = 4;
        public WeaponType type;
        public Sprite icon;
        [Tooltip("Flat ATK added to the wielder.")]
        public int baseAtk = 30;
        [Tooltip("Extra effects. Each ascension raises ATK and these by Asc Step.")]
        public List<StatMod> mods = new List<StatMod>();
        [Tooltip("If set, only this hero can equip it.")]
        public CharacterData signatureOwner;
        [Tooltip("General weapons: the class that can wield it. Specialists can wield any class's weapon.")]
        public Role forClass;
        [Tooltip("General weapons: tick to let every class wield it.")]
        public bool anyClass;
        [Tooltip("Shown on the weapon: who it suits best.")]
        public string bestFor = "";
        [TextArea(2, 3)] public string description;
        public bool inGachaPool = true;

        // owner, 23 Dec: +10 at +6% a rank (was +5 at +12%): the same +60% at the top, copies useful twice as long
        public const int MaxAscension = 10;
        public const float AscStep = 0.06f;

        public float Scale(int asc) { return 1f + AscStep * Mathf.Clamp(asc, 0, MaxAscension); }
        public int Atk(int asc) { return Mathf.RoundToInt(baseAtk * Scale(asc)); }
        public bool CanEquip(CharacterData c)
        {
            if (c == null) return false;
            // a signature belongs to its hero alone
            if (signatureOwner != null) return signatureOwner == c;
            // class weapons fit their whole class; Specialists can wield any class's weapon
            return anyClass || c.Class == forClass || c.Class == Role.Specialist;
        }

        /// <summary>Who can wield it, for labels.</summary>
        public string WielderText { get { return signatureOwner != null ? signatureOwner.ShortName + " only" : anyClass ? "Any class" : ClassInfo.Name(forClass) + " weapon"; } }
        public bool IsSignature { get { return signatureOwner != null; } }
    }
}
