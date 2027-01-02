using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Follow the Bean, the cup trick (Kyle, 1 Jan 2027: faster and harder ones with other characters, Hildergrant last and hardest): who
    /// shuffles, in order, each with a trick of his own, and whom you have beaten. CupsGame below has the rules; FollowTheBeanScreen draws them.
    /// Never a chore: nothing of it is on the Today panel. Played for points only.
    /// </summary>
    public static class FollowTheBean
    {
        public class Dealer
        {
            /// <summary>His card id, and what to expect of him.</summary>
            public string id, trick;
            /// <summary>Cups at first and from two points on, swaps in the first shuffle, seconds for a swap and how much quicker with each point.</summary>
            public int cups, later, swaps; public float secs, quicker;
            /// <summary>How often: a swap is only begun, two pairs go at once, he takes the bean in a shuffle, the bean changes cups in a shuffle.</summary>
            public float feint, twin, steal, pass;
            /// <summary>The face he makes as he takes it.</summary>
            public Emotion guilty;
            public string hello, right, wrong, caught, rude, beaten, wins;
            public bool Cheats { get { return steal > 0f; } }
        }

        [NoAutoStaticsCleanup] static readonly Dealer[] dealers =
        {
            new Dealer { id = "renzo", trick = "Slow and honest. He'd feel bad otherwise.", cups = 3, later = 3, swaps = 4, secs = 0.66f, quicker = 0.035f,
                hello = "My own beans. Follow this one.", right = "Good eyes. Good appetite too, I hope.", wrong = "Not that one. Take your time.", beaten = "Well earned. Take the bean home.", wins = "Another go? I'm in no hurry." },
            new Dealer { id = "kesh", trick = "He starts a swap, then thinks better of it.", cups = 3, later = 3, swaps = 5, secs = 0.54f, quicker = 0.03f, feint = 0.3f,
                hello = "Watch this end. No, the other end.", right = "Tch. You didn't flinch.", wrong = "Stung. That's how I do it.", beaten = "Fine. You can keep up.", wins = "Too slow. Everyone is." },
            new Dealer { id = "ozric", trick = "Four cups, and two pairs at once.", cups = 4, later = 4, swaps = 5, secs = 0.54f, quicker = 0.03f, feint = 0.08f, twin = 0.3f,
                hello = "Four cups. One's a hex. I'll tell you which. Eventually.", right = "Hm. The toad said you would.", wrong = "Not that one. That one's the hex.", beaten = "A fair win. I don't like it, but it's fair.", wins = "The bog always gets its bean." },
            new Dealer { id = "breno", trick = "Sometimes the bean goes home with him.", cups = 3, later = 4, swaps = 6, secs = 0.42f, quicker = 0.022f, feint = 0.1f, twin = 0.22f, steal = 0.32f, guilty = Emotion.Happy,
                hello = "Nothing up my sleeve. Look, if you like.", right = "Sharp eyes. I don't like sharp eyes.", wrong = "Oh dear. Where did it go?", caught = "...It fell into my pocket. It happens.", rude = "Me? Cheat? I'm hurt.", beaten = "Fine. Keep your bean.", wins = "Pleasure doing business." },
            new Dealer { id = "hildergrant", trick = "Everything they know, and he taught them half of it.", cups = 3, later = 4, swaps = 7, secs = 0.38f, quicker = 0.022f, feint = 0.15f, twin = 0.25f, steal = 0.27f, pass = 0.45f, guilty = Emotion.Embarrassed,
                hello = "I never cheat, Weaver. I improve the odds.", right = "Lucky. Or paying attention.", wrong = "The house thanks you.", caught = "Ah. You noticed. How delightful.", rude = "Now that was simply rude.", beaten = "Well. The house doesn't always win.", wins = "The house always wins." },
        };
        public static List<Dealer> All { get { return new List<Dealer>(dealers); } }

        /// <summary>Those of them you have, in order.</summary>
        public static List<Dealer> Ladder() { var own = Game.OwnedCharacters(); return All.FindAll(d => own.Exists(c => Game.Card(c.id) == d.id)); }
        public static CharacterData Hero(Dealer d) { return Game.OwnedCharacters().Find(c => Game.Card(c.id) == d.id); }

        // ---------- whom you have beaten ----------

        static List<string> Beat
        {
            get
            {
                if (GameLab.On) { if (GameLab.Cups == null) GameLab.Cups = new List<string>(); return GameLab.Cups; }
                if (Game.Save.cups == null) Game.Save.cups = new List<string>(); return Game.Save.cups;
            }
        }
        public static bool Beaten(string id) { return Beat.Contains(id); }
        /// <summary>Beaten without a single miss.</summary>
        public static bool Clean(string id) { return Beat.Contains(id + "+"); }
        /// <summary>He plays you once you have beaten the one before him (in the lab they all do).</summary>
        public static bool Open(Dealer d) { var l = Ladder(); int i = l.FindIndex(x => x.id == d.id); return i == 0 || (i > 0 && (GameLab.On || Beaten(l[i - 1].id))); }

        /// <summary>The bond for the day's first game, won or lost, with whoever shuffled.</summary>
        public const int GameBond = 30;
        /// <summary>A game is over. Returns what to say about the bond, or "".</summary>
        public static string Finish(Dealer d, bool won, int misses)
        {
            if (won) { if (!Beaten(d.id)) Beat.Add(d.id); if (misses == 0 && !Clean(d.id)) Beat.Add(d.id + "+"); }
            if (GameLab.On) return ""; string says = ""; var c = Hero(d);
            if (c != null && Game.Save.cupsDay != Game.Today)
            {
                Game.Save.cupsDay = Game.Today; var own = Game.Owned(c.id);
                if (own != null && own.bond < Game.BondCap(own.id)) { bool up = Game.AddBond(c.id, GameBond); says = "+" + GameBond + " bond with " + c.ShortName + (up ? ". It rose to " + own.bond + "!" : "."); }
            }
            Game.Commit(); return says;
        }
    }

    /// <summary>
    /// The rules (no Unity objects, seeded for the tests). Each turn the bean goes under a cup and the cups are shuffled: a list of moves
    /// between places on the table, done one by one. Then you point at a place, or say he has the bean. Five points win, three misses lose;
    /// catching him is worth two.
    /// </summary>
    public class CupsGame
    {
        public const int Goal = 5, Misses = 3, Catch = 2;
        /// <summary>a and b change places (begun only, when it's a feint), and c and d with them when there are two pairs. steals: he takes the bean
        /// from the cup at a. passes: the bean goes from the cup at a into the one at b as they meet.</summary>
        public class Move { public int a, b, c = -1, d = -1; public bool feint, steals, passes; public float secs; }

        public readonly FollowTheBean.Dealer dealer; public int points, misses, turn, cups;
        /// <summary>Which cup stands at each place; the cup the bean is under (-1: he has it).</summary>
        public int[] at; public int bean; public readonly List<Move> moves = new List<Move>();
        readonly System.Random dice; int sinceSteal;

        public bool Won { get { return points >= Goal; } }
        public bool Lost { get { return misses >= Misses; } }
        public bool Over { get { return Won || Lost; } }
        /// <summary>The place with the bean, or -1.</summary>
        public int Place { get { return bean < 0 ? -1 : Array.IndexOf(at, bean); } }

        public CupsGame(FollowTheBean.Dealer dealer, int seed) { this.dealer = dealer; dice = new System.Random(seed); }
        float R() { return (float)dice.NextDouble(); }

        /// <summary>The bean under a cup, and the shuffle made up. bean and at are as they stand before it.</summary>
        public void Deal()
        {
            turn++; cups = points >= 2 ? dealer.later : dealer.cups; at = new int[cups]; for (int i = 0; i < cups; i++) at[i] = i; bean = dice.Next(cups); moves.Clear();
            float secs = Mathf.Max(0.2f, dealer.secs - dealer.quicker * Mathf.Min(points, Goal)) / GameLab.By("cups.speed"); int n = Mathf.Max(2, Mathf.RoundToInt((dealer.swaps + Mathf.Min(points, Goal) * 0.8f) * GameLab.By("cups.swaps")));
            // never in his first turn; sure to come when he hasn't for four
            bool steal = turn > 1 && dealer.steal > 0f && (sinceSteal >= 4 || R() < dealer.steal * GameLab.By("cups.cheat")); sinceSteal = steal ? 0 : sinceSteal + 1; int when = steal ? Mathf.Clamp(Mathf.RoundToInt(n * (0.35f + 0.5f * R())), 1, n - 1) : -1;
            int pass = !steal && turn > 1 && R() < dealer.pass * GameLab.By("cups.cheat") ? dice.Next(1, n) : -1, where = bean, la = -1, lb = -1;
            for (int i = 0; i < n; i++)
            {
                bool special = i == when || i == pass; int a, b, tries = 0;
                do { a = special || (where >= 0 && R() < 0.5f) ? where : dice.Next(cups); b = dice.Next(cups); } while ((a == b || (!special && ((a == la && b == lb) || (a == lb && b == la)))) && ++tries < 60);
                if (a == b) b = (a + 1) % cups;
                var m = new Move { a = a, b = b, secs = secs, steals = i == when, passes = i == pass, feint = !special && R() < dealer.feint }; moves.Add(m); la = a; lb = b;
                if (!special && !m.feint && cups >= 4 && R() < dealer.twin) { var rest = new List<int>(); for (int k = 0; k < cups; k++) if (k != a && k != b) rest.Add(k); m.c = rest[0]; m.d = rest[1]; }
                if (m.steals) where = -1; else if (m.feint || where < 0) { } else if (m.passes) where = a;   // it changes cups as they cross, so it ends where it was
                else if (where == a) where = b; else if (where == b) where = a; else if (where == m.c) where = m.d; else if (where == m.d) where = m.c;
            }
        }

        /// <summary>Does a move: the cups change places, and the bean may leave its cup.</summary>
        public void Do(Move m)
        {
            if (m.feint) return; if (m.passes && bean == at[m.a]) bean = at[m.b]; if (m.steals) bean = -1;
            int t = at[m.a]; at[m.a] = at[m.b]; at[m.b] = t; if (m.c >= 0) { t = at[m.c]; at[m.c] = at[m.d]; at[m.d] = t; }
        }

        /// <summary>You point at a place.</summary>
        public bool Pick(int place) { bool ok = bean >= 0 && at[place] == bean; if (ok) points++; else misses++; return ok; }
        /// <summary>You say he has it.</summary>
        public bool Accuse() { bool ok = bean < 0; if (ok) points += Catch; else misses++; return ok; }
    }
}
