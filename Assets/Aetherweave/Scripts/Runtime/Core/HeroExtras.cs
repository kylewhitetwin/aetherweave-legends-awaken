using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Hero page conveniences: favourites (sort first), locks (Auto team keeps locked heroes),
    /// best-fit scoring for weapons and relics, and "what if" stat previews.
    /// </summary>
    public static class HeroExtras
    {
        static List<string> Liked { get { if (Game.Save.liked == null) Game.Save.liked = new List<string>(); return Game.Save.liked; } }
        static List<string> LockedList { get { if (Game.Save.locked == null) Game.Save.locked = new List<string>(); return Game.Save.locked; } }

        public static bool IsFavorite(string id) { return Game.Save != null && Liked.Contains(id); }
        public static bool IsLocked(string id) { return Game.Save != null && LockedList.Contains(id); }
        public static bool ToggleFavorite(string id) { bool on = !IsFavorite(id); if (on) Liked.Add(id); else Liked.Remove(id); Game.Commit(); return on; }
        public static bool ToggleLock(string id) { bool on = !IsLocked(id); if (on) LockedList.Add(id); else LockedList.Remove(id); Game.Commit(); return on; }

        // ---------- best fit ----------

        /// <summary>The effects each class wants most, best first (used to rate relics).</summary>
        public static ModKind[] Wants(Role cls)
        {
            switch (cls)
            {
                case Role.Tank: return new[] { ModKind.HPPct, ModKind.DEFPct, ModKind.DamageReduction, ModKind.Resolve };
                case Role.DPS: return new[] { ModKind.ATKPct, ModKind.CritDamage, ModKind.CritRate };
                case Role.Afflictor: return new[] { ModKind.StatusChance, ModKind.SkillPower, ModKind.ATKPct };
                case Role.Controller: return new[] { ModKind.SPD, ModKind.SkillPower, ModKind.StatusChance };
                case Role.Support: return new[] { ModKind.StartEnergy, ModKind.UltPower, ModKind.SPD };
                case Role.Healer: return new[] { ModKind.Healing, ModKind.HPPct, ModKind.SkillPower };
                case Role.Vanguard: return new[] { ModKind.CritRate, ModKind.CritDamage, ModKind.SPD };
                default: return new[] { ModKind.SkillPower, ModKind.UltPower, ModKind.ATKPct };
            }
        }

        /// <summary>How many of a relic's effects this hero's class wants (0-5).</summary>
        public static int RelicFit(RelicItem r, CharacterData c)
        {
            if (r == null || c == null) return 0;
            var wants = Wants(c.Class);
            int n = 0;
            foreach (var m in r.mods) if (Array.IndexOf(wants, m.kind) >= 0) n++;
            if (Relics.Type(r) == Relics.TypeFor(c.Class)) n += 2;   // his class's relic type counts most (relics overhaul)
            return n;
        }

        /// <summary>0 = usable, 1 = class weapon, 2 = this hero's own signature.</summary>
        public static int WeaponFit(WeaponData d, CharacterData c)
        {
            if (d == null || c == null) return 0;
            if (d.signatureOwner == c) return 2;
            return !d.anyClass && d.forClass == c.Class ? 1 : 0;
        }

        public static string WeaponBadge(WeaponData d, CharacterData c)
        {
            int f = WeaponFit(d, c);
            return f == 2 ? "<color=#ff9be0><b>★ Signature</b></color>" : f == 1 ? "<color=#35c48d><b>Class fit</b></color>" : "";
        }

        public static string RelicBadge(RelicItem r, CharacterData c)
        {
            int f = RelicFit(r, c);
            return f >= 3 ? "<color=#35c48d><b>Best fit</b></color>" : f >= 1 ? "<color=#bfe4ff><b>Good fit</b></color>" : "";
        }

        // ---------- previews ----------

        /// <summary>Stats and power if this hero held another weapon or relic (null keeps the current one, "" means none). Nothing is saved.</summary>
        public static void Preview(CharacterData c, string weaponUid, string relicUid, out HeroStats stats, out int power)
        {
            var h = Game.Owned(c.id);
            string w0 = h.weapon, r0 = h.relic;
            if (weaponUid != null) h.weapon = weaponUid;
            if (relicUid != null) h.relic = relicUid;
            try { stats = Game.Stats(c.id); power = Game.Power(c.id); }
            finally { h.weapon = w0; h.relic = r0; }
        }

        /// <summary>"ATK +12 · HP −40 · Power +85", green for gains and red for losses. Empty when nothing changes.</summary>
        public static string Delta(HeroStats a, int powerA, HeroStats b, int powerB)
        {
            var parts = new List<string>();
            Add(parts, "Power", powerB - powerA);
            Add(parts, "HP", b.hp - a.hp);
            Add(parts, "ATK", b.atk - a.atk);
            Add(parts, "DEF", b.def - a.def);
            Add(parts, "SPD", b.spd - a.spd);
            return string.Join("  ", parts.ToArray());
        }

        static void Add(List<string> parts, string label, int d)
        {
            if (d == 0) return;
            parts.Add((d > 0 ? "<color=#35c48d>" : "<color=#ff8a8a>") + label + " " + (d > 0 ? "+" : "−") + Mathf.Abs(d).ToString("N0") + "</color>");
        }

        /// <summary>Base stat gains from the next level (equipment aside).</summary>
        public static string NextLevelGain(CharacterData c, HeroSave h)
        {
            var cfg = Game.DB.battle;
            var a = Game.BaseStats(c, cfg, h.level, h.awakening, h.bond, h.stars);
            var b = Game.BaseStats(c, cfg, h.level + 1, h.awakening, h.bond, h.stars);
            var parts = new List<string>();
            Add(parts, "HP", b.hp - a.hp);
            Add(parts, "ATK", b.atk - a.atk);
            Add(parts, "DEF", b.def - a.def);
            Add(parts, "SPD", b.spd - a.spd);
            return parts.Count > 0 ? string.Join("  ", parts.ToArray()) : "no stat change";
        }
    }

    /// <summary>Saves a photo-mode picture: PNG in the game's Photos folder, and on Android into the phone's gallery.</summary>
    public static class PhotoSaver
    {
        /// <summary>Returns where it went: "gallery" or the file path.</summary>
        public static string Save(Texture2D tex, string name)
        {
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.Destroy(tex);
            string dir = Path.Combine(Application.persistentDataPath, "Photos");
            Directory.CreateDirectory(dir);
            string file = "Aetherweave-" + name + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture) + ".png";
            string path = Path.Combine(dir, file);
            File.WriteAllBytes(path, png);
#if UNITY_ANDROID
            if (Application.platform == RuntimePlatform.Android)
            {
                try
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
                    using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
                    {
                        string uri = media.CallStatic<string>("insertImage", resolver, path, file, "Aetherweave photo");
                        if (!string.IsNullOrEmpty(uri)) return "gallery";
                    }
                }
                catch (Exception e) { Debug.LogWarning("Aetherweave: couldn't add the photo to the gallery. " + e.Message); }
            }
#endif
            return path;
        }
    }
}
