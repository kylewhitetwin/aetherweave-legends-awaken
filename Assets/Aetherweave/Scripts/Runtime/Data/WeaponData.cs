using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    public enum WeaponType { Claws, Blade, Greatsword, Axe, Hammer, Spear, Bow, Staff, Tome, Dagger, Shield, Fan, Lute, Cards, Gauntlets, Scales }  // append only: saved as numbers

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

        public const int MaxAscension = 5;
        public const float AscStep = 0.12f;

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
