using System;
using System.Collections.Generic;
using System.Globalization;

namespace Aetherweave
{
    /// <summary>
    /// Birthdays (Kyle, 29 Dec). On the player's, Mapach brings one tied bundle with a letter from every hero he owns, the Home hero's
    /// on top, and one gift for the lot. On a hero's, he writes, greets at the Tribute, and gifts to him give twice the bond. A few days
    /// late still counts. Each comes once a year, whatever the player's birthday is changed to.
    /// </summary>
    public static class Birthdays
    {
        /// <summary>How many days late a letter may still come, and the least days between two of the player's birthdays.</summary>
        public const int LateYours = 14, LateHis = 7, YearApart = 330;
        public const string YoursId = "bday-yours-", HisId = "bday-his-";
        public const int GiftBondTimes = 2;

        // Mid-Autumn, the 15th of the eighth moon (Ming), 2026 to 2045
        static readonly string[] MidAutumn =
        {
            "09-25", "09-15", "10-03", "09-22", "09-12", "10-01", "09-19", "09-08", "09-27", "09-16",
            "10-04", "09-24", "09-13", "10-02", "09-20", "09-10", "09-28", "09-17", "10-05", "09-25",
        };

        /// <summary>The day in a given year.</summary>
        public static DateTime On(BirthdayLetters.Of o, int year)
        {
            if (o.month > 0) return Day(year, o.month, o.day);
            var p = MidAutumn[Math.Max(0, Math.Min(MidAutumn.Length - 1, year - 2026))].Split('-');
            return Day(year, int.Parse(p[0], CultureInfo.InvariantCulture), int.Parse(p[1], CultureInfo.InvariantCulture));
        }

        // someone born on 29 February has the 28th in other years
        static DateTime Day(int y, int m, int d) { return new DateTime(y, m, Math.Min(d, DateTime.DaysInMonth(y, m))); }

        /// <summary>The player's birthday in a given year; false when it isn't set.</summary>
        public static bool Yours(SaveData s, int year, out DateTime on)
        {
            on = default(DateTime);
            var p = (s.birthday ?? "").Split('-'); int m, d;
            if (p.Length != 2 || !int.TryParse(p[0], out m) || !int.TryParse(p[1], out d) || m < 1 || m > 12 || d < 1 || d > 31) return false;
            on = Day(year, m, d);
            return true;
        }

        public static bool IsYours(DateTime now) { DateTime on; return Game.Save != null && Yours(Game.Save, now.Year, out on) && on == now.Date; }
        public static bool IsHis(string card, DateTime now) { var o = BirthdayLetters.Get(card); return o != null && On(o, now.Year) == now.Date; }

        /// <summary>The owned heroes whose birthday it is.</summary>
        public static List<CharacterData> Today(List<CharacterData> owned, DateTime now) { return owned.FindAll(c => IsHis(c.FormGroup, now)); }

        /// <summary>What a hero says when he greets the player: a birthday's own line, else his usual greeting for the hour.</summary>
        public static string Greeting(CharacterData c)
        {
            var now = Game.Clock; var o = BirthdayLetters.Get(c.FormGroup);
            if (o != null && IsHis(c.FormGroup, now)) return o.hisSay;
            if (o != null && IsYours(now)) return o.yoursSay;
            return Game.DB.Greeting(c, DateTime.Now.Hour);
        }

        // ---------- the letters ----------

        /// <summary>Puts any birthday letters that are due in the mailbox. Returns how many came.</summary>
        public static int Deliver() { return Deliver(Game.Save, Game.OwnedCharacters(), Game.Clock); }

        public static int Deliver(SaveData s, List<CharacterData> owned, DateTime now)
        {
            int n = 0; var today = now.Date;
            foreach (var c in owned)
            {
                var o = BirthdayLetters.Get(c.FormGroup);
                if (o == null) continue;
                for (int y = today.Year - 1; y <= today.Year; y++)
                {
                    double late = (today - On(o, y)).TotalDays;
                    if (late >= 0 && late <= LateHis && MailSys.DeliverOnce(His(c, HisId + c.FormGroup + "-" + y))) n++;
                }
            }
            for (int y = today.Year - 1; y <= today.Year; y++)
            {
                DateTime on, last;
                if (!Yours(s, y, out on)) break;
                double late = (today - on).TotalDays;
                if (late < 0 || late > LateYours) continue;
                if (DateTime.TryParseExact(s.lastBirthday, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out last) && (on - last).TotalDays < YearApart) continue;
                var d = Bundle(owned, YoursId + y);
                if (d == null || !MailSys.DeliverOnce(d)) continue;
                s.lastBirthday = on.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                n++;
            }
            return n;
        }

        /// <summary>The bundle for the player's birthday: the Home hero first, then the closest friends.</summary>
        public static MailDef Bundle(List<CharacterData> owned, string id)
        {
            var from = owned.FindAll(c => BirthdayLetters.Get(c.FormGroup) != null);
            if (from.Count == 0) return null;
            var home = Game.Companion(); string first = home != null ? home.FormGroup : "";
            var rank = new Dictionary<CharacterData, int>();   // the list's own order settles ties
            for (int i = 0; i < from.Count; i++) { var h = Game.Owned(from[i].id); rank[from[i]] = (from[i].FormGroup == first ? 1000000 : 0) + (h != null ? h.bond * 1000 : 0) - i; }
            from.Sort((a, b) => rank[b].CompareTo(rank[a]));
            var d = new MailDef
            {
                id = id, from = from.Count == 1 ? from[0].ShortName : from.Count + " friends", title = "Happy birthday, Weaver", glyph = "heart",
                rewards = new List<MailReward> { new MailReward { kind = ShopItemKind.Gems, amount = 1000 }, new MailReward { kind = ShopItemKind.SummonTicket, amount = 5 } },
            };
            foreach (var c in from) d.letters.Add(c.FormGroup);
            return d;
        }

        public static MailDef His(CharacterData c, string id)
        {
            var o = BirthdayLetters.Get(c.FormGroup);
            return new MailDef
            {
                id = id, from = c.ShortName, hero = c.FormGroup, title = "It's my birthday", glyph = Sign(c), body = o.his + "\n\n" + c.ShortName,
                rewards = new List<MailReward> { new MailReward { kind = ShopItemKind.Gems, amount = 100 }, new MailReward { kind = ShopItemKind.BondTreat, amount = 1 } },
            };
        }

        /// <summary>One letter of the bundle.</summary>
        public static string YoursBody(CharacterData c) { return BirthdayLetters.Get(c.FormGroup).yours + "\n\n" + c.ShortName; }

        /// <summary>The sign a hero paints on his letters: his element's.</summary>
        public static string Sign(CharacterData c)
        {
            switch (c.element)
            {
                case Element.Ember: return "fire";
                case Element.Verdant: return "maize";
                case Element.Tide: return "water";
                case Element.Solar: return "sun";
            }
            return "star";
        }

        /// <summary>The hero as the player has him now (his active form), by card.</summary>
        public static CharacterData Hero(string card)
        {
            foreach (var c in Game.OwnedCharacters()) if (c.FormGroup == card) return c;
            return Game.DB.Character(card);
        }
    }
}
