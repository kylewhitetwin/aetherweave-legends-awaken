using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Account level, stamina, titles and redeem codes.</summary>
    public static class Account
    {
        static GameDatabase DB { get { return Game.DB; } }
        static SaveData S { get { return Game.Save; } }
        static long Now { get { return DateTime.UtcNow.Ticks; } }   // UTC: daylight saving and travel don't move stamina

        // ---------- level ----------

        public static void Progress(out int level, out int into, out int need)
        {
            level = 1; into = Mathf.Max(0, S.accountXp); need = Mathf.Max(1, DB.accountXpBase);
            while (into >= need && level < DB.maxAccountLevel) { into -= need; level++; need += DB.accountXpStep; }
        }

        public static int Level { get { int l, a, b; Progress(out l, out a, out b); return l; } }

        /// <summary>Adds account EXP. Each level gained also adds a full bar of stamina.</summary>
        public static int AddXp(int n)
        {
            if (n <= 0) return 0;
            int before = Level;
            S.accountXp += n;
            int gained = Level - before;
            if (gained > 0) { Tick(); S.stamina += MaxStamina; }
            return gained;
        }

        // ---------- stamina ----------

        public static int MaxStamina { get { return DB.staminaBase + (Level - 1) * DB.staminaPerLevel; } }

        static long RegenTicks { get { return (long)(Mathf.Max(0.05f, DB.staminaRegenMinutes) * TimeSpan.TicksPerMinute); } }

        /// <summary>Where natural refill stops: the maximum, and then the overflow, 14 days of it (Kyle, 31 Dec). Drinks and level-ups can still go past it.</summary>
        public static int StaminaTop { get { return MaxStamina + (int)(Mathf.Max(0f, DB.staminaOverflowDays) * TimeSpan.TicksPerDay / OverTicks); } }

        static long OverTicks { get { return (long)(RegenTicks * (double)Mathf.Max(1f, DB.staminaOverflowSlow)); } }

        /// <summary>Applies regeneration since the last check: full speed up to the maximum, then slower up to StaminaTop, so time away isn't wasted.</summary>
        public static void Tick()
        {
            if (S == null || DB == null) return;
            long now = Now;
            if (S.stamina < 0 || S.staminaStamp <= 0 || S.staminaStamp > now) { if (S.stamina < 0) S.stamina = MaxStamina; S.staminaStamp = now; return; }
            int max = MaxStamina, top = StaminaTop;
            if (S.stamina >= top) { S.staminaStamp = now; return; }
            if (S.stamina < max)
            {
                long gained = Math.Min((now - S.staminaStamp) / RegenTicks, max - S.stamina);
                if (gained <= 0) return;
                S.stamina += (int)gained; S.staminaStamp += gained * RegenTicks;
                if (S.stamina < max) return;
            }
            long over = Math.Min((now - S.staminaStamp) / OverTicks, top - S.stamina);
            if (over > 0) { S.stamina += (int)over; S.staminaStamp += over * OverTicks; }
            if (S.stamina >= top) S.staminaStamp = now;
        }

        public static int Stamina { get { Tick(); return S.stamina; } }

        /// <summary>Seconds until the next point, or 0 when full.</summary>
        public static int SecondsToNext
        {
            get
            {
                Tick();
                if (S.stamina >= MaxStamina) return 0;
                long left = RegenTicks - (Now - S.staminaStamp);
                return Mathf.Max(0, (int)(left / TimeSpan.TicksPerSecond));
            }
        }

        /// <summary>Seconds until the next overflow point, or 0 below the maximum and when the overflow is full too.</summary>
        public static int SecondsToOverflow
        {
            get
            {
                Tick();
                if (S.stamina < MaxStamina || S.stamina >= StaminaTop) return 0;
                return Mathf.Max(1, (int)((OverTicks - (Now - S.staminaStamp)) / TimeSpan.TicksPerSecond));
            }
        }

        /// <summary>Seconds until stamina is full, or 0 when it already is.</summary>
        public static int SecondsToFull
        {
            get
            {
                int s = SecondsToNext;
                if (s <= 0) return 0;
                return s + (int)((MaxStamina - S.stamina - 1) * (RegenTicks / TimeSpan.TicksPerSecond));
            }
        }

        public static string NextText
        {
            get
            {
                int s = SecondsToNext;
                if (s <= 0)
                {
                    int o = SecondsToOverflow;
                    return o <= 0 ? "Full" : "Full  ·  overflow +1 in " + (o / 60) + ":" + (o % 60).ToString("00") + ", up to " + StaminaTop;
                }
                int full = s + (int)((MaxStamina - S.stamina - 1) * (RegenTicks / TimeSpan.TicksPerSecond));
                return "+1 in " + (s / 60) + ":" + (s % 60).ToString("00") + "  ·  full in " + (full / 3600 > 0 ? (full / 3600) + "h " : "") + ((full / 60) % 60) + "m";
            }
        }

        public static bool Spend(int n)
        {
            if (n <= 0) return true;
            Tick();
            if (S.stamina < n) return false;
            if (S.stamina >= MaxStamina && S.stamina - n < MaxStamina) S.staminaStamp = Now; // out of the overflow: the normal refill starts counting now
            S.stamina -= n;
            S.staminaSpent += n;
            AddXp(n);
            Game.Commit();
            return true;
        }

        public static void Add(int n) { Tick(); S.stamina += n; }

        public static int RefillsLeft
        {
            get { return S.refillDate != Game.Today ? DB.staminaRefillsPerDay : Mathf.Max(0, DB.staminaRefillsPerDay - S.refillCount); }
        }

        public static bool RefillWithGems()
        {
            if (RefillsLeft <= 0 || S.gems < DB.staminaRefillGems) return false;
            if (S.refillDate != Game.Today) { S.refillDate = Game.Today; S.refillCount = 0; }
            S.refillCount++;
            S.gems -= DB.staminaRefillGems;
            Add(MaxStamina);
            Game.Commit();
            return true;
        }

        public static bool UseDrink()
        {
            if (S.staminaDrinks <= 0 || Farm.StaminaItemsLeft() <= 0) return false;   // 3 stamina items a day, shared with Chileatole
            Farm.CountStaminaItem();
            S.staminaDrinks--;
            Add(DB.shop != null ? DB.shop.staminaDrink : 60);
            Game.Commit();
            return true;
        }

        // ---------- profile ----------

        public static string PlayerId
        {
            get
            {
                if (string.IsNullOrEmpty(S.created)) { S.created = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture); Game.Commit(); }
                uint h = 2166136261;
                foreach (char ch in S.created + SystemInfo.deviceUniqueIdentifier) { h ^= ch; h *= 16777619; }
                return (h % 900000000 + 100000000).ToString();
            }
        }

        // ---------- profile card ----------

        public static CharacterData AvatarHero()
        {
            var c = string.IsNullOrEmpty(S.avatar) ? null : DB.Character(S.avatar);
            if (c != null && Game.Owned(c.id) != null) return c;
            return Game.Companion();
        }

        public static readonly string[] FrameNames = { "Gilded", "Silver Moon", "Jade Vine", "Ember Crown", "Tidal Pearl", "Dawn Herald", "Tower Climber" };
        public static readonly Color[] FrameColors =
        {
            new Color32(232, 196, 108, 255), new Color32(210, 220, 240, 255), new Color32(80, 210, 150, 255), new Color32(255, 120, 70, 255),
            new Color32(110, 190, 255, 255), new Color32(255, 214, 110, 255), new Color32(190, 140, 255, 255)
        };
        public static readonly Color[] AccentColors =
        {
            new Color32(232, 196, 108, 255), new Color32(255, 128, 160, 255), new Color32(110, 200, 255, 255),
            new Color32(120, 224, 150, 255), new Color32(190, 140, 255, 255), new Color32(255, 140, 90, 255)
        };

        /// <summary>Frames 0-4 are free; 5 needs the Dawn Herald title; 6 needs a conquered tower.</summary>
        public static bool FrameUnlocked(int i, out string how)
        {
            how = null;
            if (TestMode.On) return i >= 0 && i < FrameNames.Length;
            if (i == 5)
            {
                foreach (var t in Titles()) if (t.name == "Dawn Herald" && !t.unlocked) { how = "Clear the Trial of the Sun"; return false; }
            }
            if (i == 6)
            {
                foreach (var t in DB.towers) if (t != null && t.floors.Count > 0 && TowerSys.Cleared(t) >= t.floors.Count) return true;
                how = "Conquer a battle tower";
                return false;
            }
            return i >= 0 && i < FrameNames.Length;
        }

        public static Sprite CardBackground()
        {
            if (S.cardBg == "keyart") return DB.keyArt;
            var bg = DB.Background(S.cardBg);
            return bg != null ? bg : DB.keyArt;
        }

        public static int BestTowerFloor()
        {
            int best = 0;
            foreach (var t in DB.towers) if (t != null) best = Mathf.Max(best, TowerSys.Cleared(t));
            return best;
        }

        public class TitleInfo { public string name, how; public bool unlocked; }

        public static List<TitleInfo> Titles()
        {
            // counted per hero card: a hero's forms are one hero
            var cards = new HashSet<string>(); var fiveCards = new HashSet<string>(); var maxCards = new HashSet<string>();
            foreach (var h in S.heroes)
            {
                var c = DB.Character(h.id);
                if (c == null) continue;
                cards.Add(c.FormGroup);
                if (c.rarity == 5) fiveCards.Add(c.FormGroup);
                if (h.bond >= 5) maxCards.Add(c.FormGroup);   // Bond 5 is Act 1's top (and a child's for good)
            }
            int owned = cards.Count, fives = fiveCards.Count, maxBond = maxCards.Count;
            // the Dawnfeather Festival's last mission, whichever event is running now
            bool herald = S.events.Exists(e => e != null && e.id == "dawnfeather" && e.cleared.Contains("t3"));
            bool thumb = S.events.Exists(e => e != null && e.id == "weighing" && e.cleared.Contains("t3"));
            var list = new List<TitleInfo>
            {
                new TitleInfo { name = "Last Weaver", how = "Where every story starts.", unlocked = true },
                new TitleInfo { name = "Threadbreaker", how = "Clear the whole campaign.", unlocked = LastCampaignStage() != null && S.cleared.Contains(LastCampaignStage().id) },
                new TitleInfo { name = "Dawn Herald", how = "Clear the final trial of the Dawnfeather Festival.", unlocked = herald },
                new TitleInfo { name = "Hand on the Scale", how = "Clear the final trial of The Night of the Weighing.", unlocked = thumb },
                new TitleInfo { name = "Pack Leader", how = "Own 15 heroes.", unlocked = owned >= 15 },
                new TitleInfo { name = "Starcaller", how = "Own three 5-star heroes.", unlocked = fives >= 3 },
                new TitleInfo { name = "Kindred Soul", how = "Reach max bond with a hero.", unlocked = maxBond >= 1 },
                new TitleInfo { name = "Veteran", how = "Win 100 battles.", unlocked = S.battlesWon >= 100 },
                new TitleInfo { name = "Skybreaker", how = "Clear floor 50 of a battle tower.", unlocked = BestTowerFloor() >= 50 },
                new TitleInfo { name = BeyondShop.Title, how = "Own Huo An, Sir Lucien and Lumen (the Bound from Beyond map).", unlocked = S.beyondTitle },
            };
            // owner, 21 Dec: Bond 10 with a hero gives a title of his own (one per card)
            var sworn = new HashSet<string>();
            foreach (var h in S.heroes)
            {
                var c = DB.Character(h.id);
                if (c == null || h.bond < Game.MaxBond || !sworn.Add(c.FormGroup)) continue;
                list.Add(new TitleInfo { name = c.ShortName + "'s Sworn Friend", how = "Reach Bond 10 with " + c.ShortName + ".", unlocked = true });
            }
            return list;
        }

        /// <summary>Redeems a code. Returns a message for the player.</summary>
        public static string Redeem(string code)
        {
            code = (code ?? "").Trim().ToUpperInvariant();
            if (code.Length == 0) return "Type a code first.";
            foreach (var rc in DB.redeemCodes)
            {
                if (rc == null || rc.code.ToUpperInvariant() != code) continue;
                if (S.redeemed.Contains(code)) return "You already redeemed this code.";
                S.redeemed.Add(code);
                string got = Shop.Grant(new ShopItem { kind = rc.kind, amount = rc.amount, displayName = rc.kind.ToString() }, DB.ActiveEvent);
                Game.Commit();
                return "Code redeemed: " + got;
            }
            return "That code doesn't exist.";
        }
    
        static StageData LastCampaignStage()
        {
            for (int i = DB.stages.Count - 1; i >= 0; i--) if (DB.stages[i] != null && DB.stages[i].InCampaign) return DB.stages[i];
            return null;
        }
    }
}
