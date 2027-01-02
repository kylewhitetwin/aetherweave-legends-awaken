using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Drum Circle on the Festival Steps (Kyle, 1 Jan 2027): he drums, you answer. Who leads, in order, how each one drums, and with whom you
    /// have finished a song. DrumGame below has the rules, DrumSounds the sounds, DrumCircleScreen draws it. Never a chore: nothing of it is on
    /// the Today panel.
    /// </summary>
    public static class DrumCircle
    {
        public class Leader
        {
            /// <summary>His card id, and what to expect of him.</summary>
            public string id, trick;
            /// <summary>Beats a minute, hits in the first beat, and how many beats grow from one another before he starts another.</summary>
            public float tempo; public int first, grow;
            /// <summary>How often a hit comes after half a beat, and after a rest.</summary>
            public float quick, rest;
            /// <summary>From which beat the rattle and both drums at once come in (0: never).</summary>
            public int rattle, both;
            public string hello, right, wrong, done, over;
        }

        [NoAutoStaticsCleanup] static readonly Leader[] leaders =
        {
            new Leader { id = "toma", trick = "Short and slow. He waits for you.", tempo = 92f, first = 3, grow = 4, quick = 0f, rest = 0f, rattle = 5,
                hello = "Soft hands. Listen first.", right = "That's it. Hear how it carries?", wrong = "Almost. Once more, gently.", done = "You kept us all together.", over = "Rest. The drums will wait." },
            new Leader { id = "lumen", trick = "Catchy, with silences in it.", tempo = 100f, first = 3, grow = 4, quick = 0.2f, rest = 0.3f, rattle = 3,
                hello = "A little song. Mind the silences.", right = "Oh, the crickets liked that.", wrong = "That was a different song.", done = "Again! They're asking for you.", over = "We'll try it again tomorrow night." },
            new Leader { id = "bram", trick = "Loud. Often both drums at once.", tempo = 104f, first = 4, grow = 4, quick = 0.25f, rest = 0.05f, both = 1,
                hello = "Hit it like it owes you beans!", right = "HA! Felt that in my teeth!", wrong = "Nah! That's not it!", done = "You kept up with the champion!", over = "Three summers undefeated!" },
            new Leader { id = "noct", trick = "Strange and slow. Never the same twice.", tempo = 76f, first = 4, grow = 1, quick = 0.2f, rest = 0.35f, rattle = 2,
                hello = "A song for the dead. Do not hurry it.", right = "...Yes. Like that.", wrong = "No. The dead are wincing.", done = "You play as if you had grieved.", over = "Silence, then. It also suits us." },
            new Leader { id = "cuica", trick = "The festival's star. Fast, long and everything at once.", tempo = 126f, first = 5, grow = 3, quick = 0.4f, rest = 0.1f, rattle = 1, both = 2,
                hello = "Last dance, Weaver. Don't blink.", right = "Hotter! Faster!", wrong = "You'll burn your feet like that.", done = "You danced me off the coals. Take a bow.", over = "The festival's mine. Tonight." },
        };
        public static List<Leader> All { get { return new List<Leader>(leaders); } }

        /// <summary>Those of them you have, in order.</summary>
        public static List<Leader> Ladder() { var own = Game.OwnedCharacters(); return All.FindAll(d => own.Exists(c => Game.Card(c.id) == d.id)); }
        public static CharacterData Hero(Leader d) { return Game.OwnedCharacters().Find(c => Game.Card(c.id) == d.id); }

        /// <summary>Who can join the circle: your other heroes. Until the story reaches Act 2 nobody dances as his grown-up form (Kyle, 1 Jan), not
        /// even in test mode: his young self comes instead. Hearth.Act2 follows the story, and in test mode the Hearth's act button.</summary>
        public static List<CharacterData> Dancers(Leader d)
        {
            var l = new List<CharacterData>();
            foreach (var c in Game.OwnedCharacters())
            {
                string card = Game.Card(c.id); if (card == d.id) continue;
                var who = !c.adult || Hearth.Act2 ? c : Game.OwnedForms(card).Find(f => !f.adult) ?? Game.FormsOf(card).Find(f => !f.adult); if (who != null) l.Add(who);
            }
            return l;
        }

        static List<string> Songs
        {
            get
            {
                if (GameLab.On) { if (GameLab.Songs == null) GameLab.Songs = new List<string>(); return GameLab.Songs; }
                if (Game.Save.songs == null) Game.Save.songs = new List<string>(); return Game.Save.songs;
            }
        }
        /// <summary>A song with him was played to its end; and without one miss.</summary>
        public static bool Played(string id) { return Songs.Contains(id); }
        public static bool Clean(string id) { return Songs.Contains(id + "+"); }
        public static bool Open(Leader d) { var l = Ladder(); int i = l.FindIndex(x => x.id == d.id); return i == 0 || (i > 0 && (GameLab.On || Played(l[i - 1].id))); }

        /// <summary>The bond for the day's first song, finished or not, with whoever led it.</summary>
        public const int SongBond = 30;
        public static string Finish(Leader d, bool won, int misses)
        {
            if (won) { if (!Played(d.id)) Songs.Add(d.id); if (misses == 0 && !Clean(d.id)) Songs.Add(d.id + "+"); }
            if (GameLab.On) return ""; string says = ""; var c = Hero(d);
            if (c != null && Game.Save.songDay != Game.Today)
            {
                Game.Save.songDay = Game.Today; var own = Game.Owned(c.id);
                if (own != null && own.bond < Game.BondCap(own.id)) { bool up = Game.AddBond(c.id, SongBond); says = "+" + SongBond + " bond with " + c.ShortName + (up ? ". It rose to " + own.bond + "!" : "."); }
            }
            Game.Commit(); return says;
        }
    }

    /// <summary>
    /// The rules (no Unity objects, seeded for the tests). He plays a beat; you play it back: the right drums in the right order, and roughly in
    /// time. You are timed from one of your own hits to the next, so a phone that plays sound late does no harm. Eight beats make the song,
    /// three misses end it. After a miss he plays the same beat again.
    /// </summary>
    public class DrumGame
    {
        public const int Low = 0, High = 1, Rattle = 2, Both = 3, Goal = 8, Misses = 3;
        /// <summary>A hit, and when: in beats from the first.</summary>
        public struct Note { public int hit; public float at; }
        public enum Tap { Good, Waiting, Done, Wrong, Early, Late }
        /// <summary>The seconds in which two drums count as both at once.</summary>
        public const float Together = 0.3f;

        public readonly DrumCircle.Leader leader; public readonly List<Note> beat = new List<Note>(); public int done, misses;
        /// <summary>How many of the beat's hits you have answered.</summary>
        public int heard; public float drift; public int timed;
        readonly System.Random dice; readonly float ease, longer; float lastAt, halfAt; int half = -1; bool again;

        public bool Won { get { return done >= Goal; } }
        public bool Over { get { return Won || misses >= Misses; } }
        /// <summary>Seconds for one beat.</summary>
        public float Second { get { return 60f / (leader.tempo * GameLab.By("drum.speed")); } }
        /// <summary>How many of the circle have joined in, 0 to Goal; a miss sends some off.</summary>
        public int Circle { get; private set; }
        /// <summary>How well in time you have been, 0 to 1.</summary>
        public float InTime { get { return timed == 0 ? 1f : Mathf.Clamp01(1f - drift / timed); } }

        public DrumGame(DrumCircle.Leader leader, int seed) { this.leader = leader; dice = new System.Random(seed); ease = GameLab.By("drum.ease"); longer = GameLab.By("drum.long"); }
        float R() { return (float)dice.NextDouble(); }

        bool Has(int from) { return from > 0 && done + 1 >= from; }

        int Pick(bool quick)
        {
            for (int tries = 0; ; tries++)
            {
                float r = R(); int h = Has(leader.both) && !quick && r < 0.2f ? Both : Has(leader.rattle) && r < 0.42f ? Rattle : R() < 0.5f ? Low : High; int n = beat.Count;
                if (tries > 20 || n < 2 || beat[n - 1].hit != h || beat[n - 2].hit != h) return h;   // never three alike in a row
            }
        }

        void Add()
        {
            float at = 0f; if (beat.Count > 0) { float r = R(); bool wasQuick = beat.Count > 1 && beat[beat.Count - 1].at - beat[beat.Count - 2].at < 0.75f; at = beat[beat.Count - 1].at + (r < leader.quick || (wasQuick && R() < 0.5f) ? 0.5f : r > 1f - leader.rest ? 2f : 1f); }
            int h = Pick(beat.Count > 0 && at - beat[beat.Count - 1].at < 0.75f); beat.Add(new Note { hit = h, at = at });   // both hands at once need a moment
        }

        /// <summary>The next beat: one hit more than the last, or another one; the same again after a miss.</summary>
        public void Next()
        {
            heard = 0; half = -1; if (again) { again = false; return; }
            int inPhrase = done % leader.grow, phrase = done / leader.grow, want = Mathf.Max(2, Mathf.RoundToInt((leader.first + (leader.grow == 1 ? done * 0.5f : phrase + inPhrase)) * longer));
            if (inPhrase == 0) beat.Clear(); while (beat.Count < want) Add();
        }

        /// <summary>The seconds from the hit before to this one.</summary>
        float Gap(int i) { return i <= 0 ? 0f : (beat[i].at - beat[i - 1].at) * Second; }
        float Slack(int i) { return (0.14f + 0.5f * Gap(i)) * ease; }

        Tap Miss(Tap why) { misses++; Circle = Mathf.Max(0, Circle - 1); again = true; half = -1; return why; }

        /// <summary>You hit a drum (Low, High or Rattle; Both is the two drums within Together).</summary>
        public Tap Hit(int hit, float now)
        {
            if (heard >= beat.Count) return Tap.Done; int want = beat[heard].hit;
            if (want == Both && (hit == Low || hit == High || hit == Both))
            {
                if (hit != Both) { if (half < 0) { half = hit; halfAt = now; return Tap.Waiting; } if (half == hit) return Miss(Tap.Wrong); now = halfAt; half = -1; }
            }
            else if (hit != want) return Miss(Tap.Wrong);
            if (heard > 0)
            {
                float off = now - lastAt - Gap(heard); if (off < -Slack(heard)) return Miss(Tap.Early); if (off > Slack(heard) + 0.35f) return Miss(Tap.Late);
                drift += Mathf.Min(1f, Mathf.Abs(off) / (0.45f * Gap(heard))); timed++;
            }
            lastAt = now; heard++; if (heard < beat.Count) return Tap.Good; done++; Circle++; return Tap.Done;
        }

        /// <summary>Time passes while you answer: too long, or only one drum of two, is a miss. Good when nothing is the matter.</summary>
        public Tap Wait(float now)
        {
            if (half >= 0 && now - halfAt > Together) return Miss(Tap.Wrong);
            if (half < 0 && heard > 0 && heard < beat.Count && now - lastAt - Gap(heard) > Slack(heard) + 0.5f) return Miss(Tap.Late);
            return Tap.Good;
        }
    }
}
