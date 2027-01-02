using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Liar's Beans at the Tavern (Kyle, 1 Jan 2027; mocked up, then his notes): who plays, the habit that gives each one away, and what you
    /// have noticed about them. BeanGame below has the rules; LiarsBeansScreen draws them. Never a chore: nothing of it is on the Today panel,
    /// and it only gives a little bond for the day's first game (Kyle, 1 Jan: "sure").
    /// </summary>
    public static class LiarsBeans
    {
        public enum Mood { None, Cheer, Laugh, Smirk, Nod, Droop, Wince, Gasp }
        public class Table
        {
            /// <summary>His card id.</summary>
            public string id;
            /// <summary>How often he guesses higher than he believes.</summary>
            public float bold;
            /// <summary>The face he makes with little under his cup, and that habit in words ("When ...").</summary>
            public Emotion habit; public string when;
            /// <summary>What he says with a guess ({0}), with a guess when the habit shows, when he calls a liar, and when he gets or loses the point.</summary>
            /// <summary>How he takes it when a friend at the table wins, and when one loses (Kyle, 2 Jan 2027). Not his habit: this is after the cups are up.</summary>
            public Mood friendWins, friendLoses;
            public string[] guess, slip; public string call, win, lose;
        }

        // the lines are the mockup's (Kyle, 1 Jan: "its ok")
        [NoAutoStaticsCleanup] static readonly Table[] tables =
        {
            new Table { id = "griff", friendWins = Mood.Droop, friendLoses = Mood.Laugh, bold = 0.15f, habit = Emotion.Happy, when = "When he laughs first",
                guess = new[] { "{0}. I can smell them.", "I'll say {0}.", "{0}, or I'm a turkey." }, slip = new[] { "Ha ha! {0}!", "Heh-heh. {0}, easy." },
                call = "Liar! Lift them up!", win = "Pay up, friends!", lose = "Ow, my pride!" },
            new Table { id = "marrek", friendWins = Mood.Nod, friendLoses = Mood.Smirk, bold = 0.1f, habit = Emotion.Serious, when = "When his smile goes",
                guess = new[] { "{0}. Mark it down.", "Call it {0}.", "{0}. Fair trade." }, slip = new[] { "{0}.", "{0}. Next." },
                call = "Liar. I know the trade.", win = "Profit.", lose = "A loss. For now." },
            new Table { id = "jasper", friendWins = Mood.Cheer, friendLoses = Mood.Wince, bold = 0.1f, habit = Emotion.Embarrassed, when = "When he blushes and turns away",
                guess = new[] { "{0}! Special delivery.", "I count {0}.", "{0}. Trust your courier." }, slip = new[] { "Um. {0}.", "{0}? Yes. {0}." },
                call = "Liar! I read you like a letter.", win = "Saw it coming.", lose = "Didn't read that one." },
        };
        public static List<Table> All { get { return new List<Table>(tables); } }
        public static Table Of(string card) { return Array.Find(tables, t => t.id == card); }

        /// <summary>Whoever of them you have, in their order at the table.</summary>
        public static List<CharacterData> Players()
        {
            var l = new List<CharacterData>(); var own = Game.OwnedCharacters();
            foreach (var t in tables) { var c = own.Find(x => Game.Card(x.id) == t.id); if (c != null) l.Add(c); }
            return l;
        }
        /// <summary>It takes you and two more.</summary>
        public static bool Open { get { return Players().Count >= 2; } }

        // ---------- what you have noticed ----------

        /// <summary>How often a habit must have been seen, and his cup after it, before you have noticed it.</summary>
        public const int Twice = 2;

        static List<BeanNote> Notes
        {
            get
            {
                if (GameLab.On) { if (GameLab.Beans == null) GameLab.Beans = new List<BeanNote>(); return GameLab.Beans; }
                if (Game.Save.beans == null) Game.Save.beans = new List<BeanNote>(); return Game.Save.beans;
            }
        }
        /// <summary>What you know of him (never null).</summary>
        public static BeanNote Look(string card) { foreach (var n in Notes) if (n.id == card) return n; return new BeanNote { id = card }; }
        public static bool Noticed(string card) { var n = Look(card); return n.habitLow + n.habitHigh >= Twice; }

        /// <summary>The cups are up: each guess of his this round, against what he had. True when this is the time you notice his habit.</summary>
        public static bool Note(string card, bool habit, int beans)
        {
            bool had = Noticed(card); var n = Look(card); if (!Notes.Contains(n)) Notes.Add(n); bool low = BeanGame.Low(beans);
            if (habit) { if (low) n.habitLow++; else n.habitHigh++; } else { if (low) n.calmLow++; else n.calmHigh++; }
            return !had && Noticed(card);
        }

        /// <summary>The first game explains itself, once.</summary>
        public static bool Taught
        {
            get { return GameLab.On ? GameLab.BeansTaught : Game.Save.beansTaught; }
            set { if (GameLab.On) GameLab.BeansTaught = value; else Game.Save.beansTaught = value; }
        }
        /// <summary>The bond with each of them for the day's first game played to its end, won or lost (30 between three, as a ball match gives).</summary>
        public const int GameBond = 10;
        /// <summary>A game is over. Returns what to say about the bond, or "".</summary>
        public static string Finish(List<CharacterData> players)
        {
            if (GameLab.On || Game.Save.beansDay == Game.Today) return "";
            Game.Save.beansDay = Game.Today; int got = 0; string rose = "";
            foreach (var c in players)
            {
                var own = Game.Owned(c.id); if (own == null || own.bond >= Game.BondCap(own.id)) continue;
                got++; if (Game.AddBond(c.id, GameBond)) rose += " " + c.ShortName + "\u2019s rose to " + own.bond + "!";
            }
            Game.Commit(); return got == 0 ? "" : "+" + GameBond + " bond with everyone at the table." + rose;
        }
        public static void Keep() { if (!GameLab.On) Game.Commit(); }
    }

    /// <summary>
    /// The rules (no Unity objects, seeded for the tests). Everybody hides 0 to 3 beans; in turn each says how many lie under all the cups, at
    /// least, every time higher; or calls the last one a liar. Then the cups go up, and whichever of the two was right gets a point. First to 3.
    /// Seat 0 is you.
    /// </summary>
    public class BeanGame
    {
        public const int Most = 3, Goal = 3;
        public class Guess { public int seat, n; public bool habit; }
        public class End { public int caller, guesser, guess, total, winner, loser; public bool real; }

        public readonly string[] who; public readonly int[] hand, points; public readonly List<Guess> said = new List<Guess>();
        public int turn;
        int start; readonly System.Random dice; readonly float[] odds; readonly float bold, slack;

        public int Seats { get { return who.Length; } }
        /// <summary>The most beans there can be.</summary>
        public int Top { get { return Most * Seats; } }
        public Guess Last { get { return said.Count > 0 ? said[said.Count - 1] : null; } }
        public bool Over { get { return Winner >= 0; } }
        public int Winner { get { return Array.FindIndex(points, p => p >= Goal); } }
        public static bool Low(int beans) { return beans <= 1; }

        public BeanGame(IList<string> others, int seed)
        {
            who = new string[others.Count + 1]; who[0] = ""; for (int i = 0; i < others.Count; i++) who[i + 1] = others[i];
            hand = new int[Seats]; points = new int[Seats]; dice = new System.Random(seed);
            bold = GameLab.By("beans.bold"); slack = 1f / GameLab.By("beans.habit");
            odds = new[] { 1f };   // how likely the others have 0, 1, 2... beans between them
            for (int s = 1; s < Seats; s++) { var e = new float[odds.Length + Most]; for (int k = 0; k < odds.Length; k++) for (int j = 0; j <= Most; j++) e[k + j] += odds[k] / (Most + 1); odds = e; }
        }

        float R() { return (float)dice.NextDouble(); }

        public void Deal(int yours)
        {
            hand[0] = Mathf.Clamp(yours, 0, Most); for (int i = 1; i < Seats; i++) hand[i] = dice.Next(Most + 1);
            said.Clear(); turn = start;
        }

        float AtLeast(int k) { if (k <= 0) return 1f; float s = 0f; for (int i = k; i < odds.Length; i++) s += odds[i]; return s; }
        /// <summary>How likely the others have at least this many between them (parts of a bean count too).</summary>
        public float Likely(float x) { int f = Mathf.FloorToInt(x); return Mathf.Lerp(AtLeast(f), AtLeast(f + 1), x - f); }

        /// <summary>What whoever's turn it is does: a number, or 0 to call the last one a liar.</summary>
        public int Think()
        {
            var t = LiarsBeans.Of(who[turn]); int own = hand[turn], others = 0; foreach (var g in said) if (g.seat != turn) others++;
            float hint = Mathf.Min(1.1f, 0.2f * others); bool dares = R() < (t != null ? t.bold : 0.1f) * bold;
            Func<int, float> sure = n => Likely(n - own - hint);
            if (Last == null)
            {
                int first = Mathf.Max(1, Mathf.RoundToInt(own + 1f + R() * 1.5f)); if (dares) first = Mathf.Max(first, Mathf.RoundToInt(own + 3.6f + R() * 1.8f));
                return Mathf.Min(first, Top);
            }
            int last = Last.n; if (last >= Top) return 0;
            float doubt = 1f - sure(last);
            if (dares && doubt < 0.8f && last < Top - 3) return last + 1 + (R() < 0.5f ? 1 : 0);
            if (doubt > sure(last + 1) - 0.12f + (R() - 0.5f) * 0.2f) return 0;
            int next = last + 1; if (next < Top && sure(next + 1) > 0.62f && R() < 0.5f) next++;
            return next;
        }

        /// <summary>Whether his habit shows with this guess: nearly always with none or one under his cup, and now and then by chance.</summary>
        public bool Shows() { return turn != 0 && (Low(hand[turn]) ? R() > 0.1f * slack : R() < 0.05f * slack); }

        public Guess Say(int n, bool habit)
        {
            if (n > Top || n < 1 || (Last != null && n <= Last.n)) return null;
            var g = new Guess { seat = turn, n = n, habit = habit }; said.Add(g); turn = (turn + 1) % Seats; return g;
        }

        /// <summary>Whoever's turn it is calls the last one a liar.</summary>
        public End Call()
        {
            if (Last == null) return null;
            var e = new End { caller = turn, guesser = Last.seat, guess = Last.n }; foreach (var h in hand) e.total += h;
            e.real = e.total >= e.guess; e.winner = e.real ? e.guesser : e.caller; e.loser = e.real ? e.caller : e.guesser;
            points[e.winner]++; start = e.loser; return e;
        }
    }
}
