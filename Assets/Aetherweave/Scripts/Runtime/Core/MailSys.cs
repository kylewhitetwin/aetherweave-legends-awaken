using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    [Serializable]
    public class MailReward
    {
        public ShopItemKind kind = ShopItemKind.Gems;
        public int amount = 100;
    }

    /// <summary>A mail as authored: built into the game (<see cref="MailSys.BuiltIn"/>) or added in the Mail Lab (GameDatabase.mail).</summary>
    [Serializable]
    public class MailDef
    {
        [Tooltip("Unique. Each id is delivered to a save once.")] public string id = "";
        public string from = "Aetherweave";
        public string title = "";
        [TextArea(3, 10)] public string body = "";
        [Tooltip("The sign painted on it: sun, fire, maize, water, road, heart, star or feather. Empty: chosen from the sender and the gift.")] public string glyph = "";
        public List<MailReward> rewards = new List<MailReward>();
        /// <summary>The hero who stands beside it, and for the birthday bundle whose letters are in it (hero cards, see Birthdays).</summary>
        [HideInInspector] public string hero = "";
        [HideInInspector] public List<string> letters = new List<string>();
    }

    /// <summary>A mail in the player's mailbox.</summary>
    [Serializable]
    public class MailSave
    {
        public string id = "", from = "", title = "", body = "", date = "", glyph = "", hero = "";
        public List<string> letters = new List<string>();   // a birthday bundle: whose letters are in it
        public List<MailReward> rewards = new List<MailReward>();
        public bool read, claimed;
        public bool HasRewards { get { return rewards != null && rewards.Count > 0; } }
    }

    /// <summary>
    /// The mailbox: messages with optional rewards. Mail arrives once per id, from the built-in list below
    /// and from the database (Aetherweave > Labs > Mail Lab). There is no server: mail ships with the build.
    /// </summary>
    public static class MailSys
    {
        [NoAutoStaticsCleanup] public static readonly MailDef[] BuiltIn =
        {
            new MailDef
            {
                id = "test-welcome-gems-1",
                from = "Tezca",
                title = "A gift for the Weaver",
                body = "Weaver,\n\nI asked the temple treasury for a little Aether to help the Sunstone call new friends. Well, I asked after I took it. Itzel says that still counts.\n\nUse it well, and come back safe.\n\nTezca",
                rewards = new List<MailReward> { new MailReward { kind = ShopItemKind.Gems, amount = 1000 } },
            },
            new MailDef
            {
                id = "gift-fang-crystals-1",
                from = "Garrick",
                title = "Something for the forge",
                body = "Weaver,\n\nI was banking the fire behind the Fangforge and found these glinting in the ashes. Ten of them. That's a full round at the anvil.\n\nWhatever you forge, I hope it keeps you and the others safe out there.\n\nMind the edges. I sharpened the anvil twice.\n\nGarrick",
                rewards = new List<MailReward> { new MailReward { kind = ShopItemKind.FangCrystal, amount = 10 } },
            },
        };

        /// <summary>The thank-you for players whose story restarted in the new campaign (25 Dec). Words and gift owner-approved, 25 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly MailDef CampaignRestart = new MailDef
        {
            id = "campaign-restart-1",
            from = "Tezca",
            title = "The story begins again",
            body = "Weaver,\n\nThe tale has been retold from the very start, and it's bigger now: more cities, more roads, more friends to meet. Your heroes, weapons and treasures are all still here.\n\nThank you for walking it with me. Here's something for the road.\n\nTezca",
            rewards = new List<MailReward> { new MailReward { kind = ShopItemKind.Gems, amount = 1500 }, new MailReward { kind = ShopItemKind.SummonTicket, amount = 5 } },
        };

        /// <summary>The sign on a letter: its own, else by who wrote it, else by what comes with it.</summary>
        public static string GlyphOf(MailSave m)
        {
            if (m == null) return "sun";
            if (!string.IsNullOrEmpty(m.glyph)) return m.glyph;
            if (m.id == CampaignRestart.id) return "road";
            if (m.from == "Garrick") return "fire";
            if (m.from == "Tezca") return "sun";
            if (!m.HasRewards) return "road";
            switch (m.rewards[0].kind)
            {
                case ShopItemKind.Gems: return "star";
                case ShopItemKind.FangCrystal: return "fire";
                case ShopItemKind.FarmSeeds: case ShopItemKind.RareSeeds: case ShopItemKind.Gold: case ShopItemKind.XpTonic: return "maize";
                case ShopItemKind.StaminaDrink: return "water";
                case ShopItemKind.BondTreat: return "heart";
                case ShopItemKind.SummonTicket: case ShopItemKind.EventCurrency: return "feather";
            }
            return "sun";
        }

        /// <summary>Delivers a mail unless its id has arrived before.</summary>
        public static bool DeliverOnce(MailDef d) { return Deliver(d); }

        static List<MailSave> Box
        {
            get
            {
                if (Game.Save.mail == null) Game.Save.mail = new List<MailSave>();
                if (Game.Save.mailDelivered == null) Game.Save.mailDelivered = new List<string>();
                return Game.Save.mail;
            }
        }

        /// <summary>Newest first.</summary>
        public static List<MailSave> All { get { return Box; } }

        /// <summary>Mails that are unread or still have rewards waiting.</summary>
        public static int Waiting
        {
            get
            {
                if (Game.Save == null) return 0;
                int n = 0;
                foreach (var m in Box) if (!m.read || (m.HasRewards && !m.claimed)) n++;
                return n;
            }
        }

        /// <summary>Delivers any built-in or database mail this save hasn't had yet. Returns how many arrived.</summary>
        public static int DeliverPending()
        {
            if (Game.Save == null) return 0;
            int n = 0;
            foreach (var d in BuiltIn) if (Deliver(d)) n++;
            if (Game.DB != null && Game.DB.mail != null) foreach (var d in Game.DB.mail) if (Deliver(d)) n++;
            if (Unlocks.Has(Feature.Login) || TestMode.On) n += Birthdays.Deliver();
            if (n > 0) Game.Commit();
            return n;
        }

        static bool Deliver(MailDef d)
        {
            if (d == null || string.IsNullOrEmpty(d.id)) return false;
            var box = Box;
            if (Game.Save.mailDelivered.Contains(d.id)) return false;
            Game.Save.mailDelivered.Add(d.id);
            box.Insert(0, Make(d));
            return true;
        }

        /// <summary>Puts a mail straight into the mailbox (used by the Mail Lab "send now"), even if its id arrived before.</summary>
        public static void Send(MailDef d)
        {
            var m = Make(d);
            if (string.IsNullOrEmpty(m.id)) m.id = "lab-" + DateTime.Now.Ticks;
            Box.Insert(0, m);
            Game.Commit();
        }

        static MailSave Make(MailDef d)
        {
            var m = new MailSave { id = d.id, from = d.from, title = d.title, body = d.body, glyph = d.glyph, date = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) };
            m.hero = d.hero ?? ""; if (d.letters != null) m.letters.AddRange(d.letters);
            if (d.rewards != null) foreach (var r in d.rewards) if (r != null && r.amount > 0) m.rewards.Add(new MailReward { kind = r.kind, amount = r.amount });
            return m;
        }

        public static string RewardText(MailReward r) { return EventSys.RewardText(Game.DB.ActiveEvent, r.kind, r.amount); }

        /// <summary>Pays out a mail's rewards. Returns the lines to show ("+1,000 Aether Gems").</summary>
        public static List<string> Claim(MailSave m)
        {
            var lines = new List<string>();
            if (m == null || m.claimed || !m.HasRewards) return lines;
            foreach (var r in m.rewards)
            {
                var got = Shop.Grant(new ShopItem { kind = r.kind, amount = r.amount, displayName = r.kind.ToString() }, Game.DB.ActiveEvent);
                if (!string.IsNullOrEmpty(got)) lines.Add(got);
            }
            m.claimed = true; m.read = true;
            Game.Commit();
            return lines;
        }

        public static List<string> ClaimAll()
        {
            var lines = new List<string>();
            foreach (var m in Box) if (m.HasRewards && !m.claimed) lines.AddRange(Claim(m));
            foreach (var m in Box) m.read = true;
            Game.Commit();
            return lines;
        }

        /// <summary>Removes read mails whose rewards are claimed (or that had none).</summary>
        public static int DeleteRead()
        {
            int n = Box.RemoveAll(m => m.read && (!m.HasRewards || m.claimed));
            Game.Commit();
            return n;
        }
    }
}
