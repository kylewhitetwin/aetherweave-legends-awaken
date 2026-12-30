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
        [Tooltip("How strong it is: the wielder's ATK and HP rise by a third of this, in %, at +0 (60 gives 20%, 42 gives 14%, 28 gives 9%). A 3-star signature gives half of it instead (28 gives 14%), as much as a 4-star weapon.")]
        public int baseAtk = 30;
        [Tooltip("Extra effects. Each ascension raises these by Asc Step.")]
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
        /// <summary>Each + adds this share of the +0 bonus to ATK and HP (Kyle, 30 Dec): a +10 weapon gives four times what it did new.</summary>
        public const float BoostStep = 0.30f;
        /// <summary>The share of the wielder's ATK and HP it adds (0.2 = +20%), so it counts the same at every level.</summary>
        public float Boost(int asc) { return baseAtk / (rarity == 3 && IsSignature ? 200f : 300f) * (1f + BoostStep * Mathf.Clamp(asc, 0, MaxAscension)); }
        public string BoostText(int asc) { return "ATK & HP +" + Mathf.RoundToInt(Boost(asc) * 100f) + "%"; }
        /// <summary>His stats with this weapon in hand. The percent effects (mods) come after, worked in by the caller.</summary>
        public HeroStats Arm(HeroStats s, int asc)
        {
            float k = 1f + Boost(asc);
            s.hp = Mathf.RoundToInt(s.hp * k); s.atk = Mathf.RoundToInt(s.atk * k);
            return s;
        }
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
