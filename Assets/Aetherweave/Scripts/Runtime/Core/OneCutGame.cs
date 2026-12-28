using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The rules of One Cut (The Gate That Knocks, Lin's event; plan approved by Kyle 28 Dec 2026), without any drawing, so the
    /// checks can play it. Lin stands still and bats come at him out of the mist. One tap cuts whichever bat is about to reach
    /// him; a tap at nothing leaves his sword out for half a second. One bat that gets through ends the watch. A real strike
    /// is told by glowing eyes and one drum beat; a feint has neither. A cut in the last moment is a perfect one: time slows for
    /// a breath, and five running clear the mist. The watch is won when every bat has been cut and the sky turns light.
    /// </summary>
    public class OneCutGame
    {
        public class Level
        {
            public string name, line;
            public int bats, perfects, seconds;
            /// <summary>Seconds between strikes, and how long a strike takes, at the start and at the end.</summary>
            public float gapFrom, gapTo, strikeFrom, strikeTo;
            /// <summary>How long before the bat arrives a cut counts, and counts as perfect.</summary>
            public float window, perfect;
            public float stops, swerves, pairs, fireflies; public bool bothSides;
        }
        public static readonly Level[] Levels =
        {
            new Level { name = "Easy", line = "First Watch", bats = 12, perfects = 3, seconds = 30, gapFrom = 2.4f, gapTo = 1.8f, strikeFrom = 1.05f, strikeTo = 0.8f, window = 0.40f, perfect = 0.14f },
            new Level { name = "Medium", line = "Deep Night", bats = 20, perfects = 8, seconds = 35, gapFrom = 2.0f, gapTo = 1.3f, strikeFrom = 0.8f, strikeTo = 0.52f, window = 0.232f, perfect = 0.12f, bothSides = true, stops = 0.3f, fireflies = 0.18f },
            new Level { name = "Hard", line = "Before Dawn", bats = 30, perfects = 15, seconds = 40, gapFrom = 1.6f, gapTo = 0.95f, strikeFrom = 0.66f, strikeTo = 0.42f, window = 0.212f, perfect = 0.105f, bothSides = true, stops = 0.22f, swerves = 0.22f, pairs = 0.2f, fireflies = 0.12f },
        };

        public enum Feint { None, Stop, Swerve }
        public enum What { Drum, Lunge, Cut, Perfect, Clear, ClearOver, Miss, Firefly, FireflyCut, Won, Hit }
        public class Bat
        {
            public int side; public Feint feint; public float age, drift, hold, strike, seed;
            /// <summary>1: far away in the mist. 0: it has reached Lin.</summary>
            public float p = 1f;
            public bool struck, lunged, gone;
            /// <summary>Seconds until it arrives.</summary>
            public float Left { get { return drift + hold + strike - age; } }
            public bool Striking { get { return age >= drift + hold; } }
        }
        public class Fly { public float age, life, side, seed; public bool gone; public float Left { get { return life - age; } } }
        public struct Event { public What what; public Bat bat; public Fly fly; }

        public const float Recover = 0.5f, After = 0.1f, Late = 0.05f, SlowTime = 0.32f, SlowRate = 0.35f, ClearTime = 6f, FlyReach = 0.55f;
        public const int ClearAt = 5, FlyPoints = 2, FlyLoss = 3;

        public readonly int level; public readonly Level L;
        public readonly List<Bat> bats = new List<Bat>();
        public readonly List<Fly> flies = new List<Fly>();
        /// <summary>What happened in the last Step or Tap.</summary>
        public readonly List<Event> events = new List<Event>();
        public int cuts, perfects, run, caught, lost;
        /// <summary>Seconds until he can cut again, and whether that's because he cut at nothing.</summary>
        public float busy; public bool late;
        public float slowLeft, clearLeft;
        public bool Over { get; private set; }
        public bool Won { get; private set; }
        /// <summary>The level's own watch is over and he's still cutting, for the score.</summary>
        public bool Beyond { get; private set; }
        public bool Clean { get { return Won && perfects >= L.perfects; } }
        public float Share { get { return Mathf.Clamp01(cuts / (float)L.bats); } }
        public int Score { get { return Mathf.Max(0, cuts + perfects + caught * FlyPoints - lost * FlyLoss); } }

        readonly System.Random rng;
        float clock, nextHit; int sent, lastSide = 1;

        public OneCutGame(int seed, int level = 1) { this.level = Mathf.Clamp(level, 0, Levels.Length - 1); L = Levels[this.level]; rng = new System.Random(seed); nextHit = 3.4f; }

        float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
        void Say(What w, Bat b = null, Fly f = null) { events.Add(new Event { what = w, bat = b, fly = f }); }

        /// <summary>After winning: the bats keep coming, faster and faster, until one gets through.</summary>
        public void KeepOn() { if (!Won) return; Beyond = true; Over = false; nextHit = clock + 2.6f; }

        /// <summary>One moment of play, in real seconds. Time runs slower for a breath after a perfect cut.</summary>
        public void Step(float real)
        {
            events.Clear();
            if (Over) return;
            float dt = real;
            if (slowLeft > 0f) { slowLeft -= real; dt = real * SlowRate; }
            clock += dt;
            if (busy > 0f && (busy -= dt) <= 0f) { busy = 0f; late = false; }
            if (clearLeft > 0f && (clearLeft -= dt) <= 0f) { clearLeft = 0f; Say(What.ClearOver); }
            while ((Beyond || sent < L.bats) && nextHit < clock + 5f) Send();

            for (int i = bats.Count - 1; i >= 0; i--)
            {
                var b = bats[i]; b.age += dt;
                if (b.age < 0f) continue;
                b.p = Place(b);
                if (b.feint == Feint.Swerve && !b.lunged && b.age >= b.drift) { b.lunged = true; Say(What.Lunge, b); }
                if (!b.struck && b.Striking) { b.struck = true; Say(What.Drum, b); }
                if (b.Left <= -Late) { Over = true; bats.RemoveAt(i); Say(What.Hit, b); return; }
            }
            for (int i = flies.Count - 1; i >= 0; i--)
            {
                var f = flies[i]; f.age += dt;
                if (f.Left <= 0f) { caught++; f.gone = true; flies.RemoveAt(i); Say(What.Firefly, null, f); }
            }
            if (!Beyond && cuts >= L.bats) { Won = Over = true; Say(What.Won); }
        }

        /// <summary>A tap anywhere: he draws, cuts and puts the sword away.</summary>
        public void Tap()
        {
            events.Clear();
            if (Over || busy > 0f) return;
            Bat best = null;
            foreach (var b in bats) if (b.struck && b.Left <= L.window && (best == null || b.Left < best.Left)) best = b;
            if (best != null)
            {
                cuts++; best.gone = true; bats.Remove(best); busy = After; late = false;
                if (best.Left <= L.perfect)
                {
                    perfects++; run++; slowLeft = SlowTime; Say(What.Perfect, best);
                    if (run % ClearAt == 0) { clearLeft = ClearTime; Say(What.Clear); }
                }
                else { run = 0; Say(What.Cut, best); }
                return;
            }
            run = 0; busy = Recover; late = true;
            foreach (var f in flies) if (f.Left <= FlyReach) { lost++; f.gone = true; flies.Remove(f); Say(What.FireflyCut, null, f); return; }
            Say(What.Miss);
        }

        /// <summary>Sends the next bat (or two, or a firefly between them), timed by the moment it arrives.</summary>
        void Send()
        {
            float share = Beyond ? 1f : sent / (float)L.bats, faster = Beyond ? Mathf.Max(0.62f, 1f - (sent - L.bats) * 0.006f) : 1f;
            var b = Make(share, faster, nextHit, L.bothSides ? (rng.NextDouble() < 0.6 ? -lastSide : lastSide) : 1);
            float gap = Mathf.Lerp(L.gapFrom, L.gapTo, share) * faster * R(0.88f, 1.15f);
            if ((Beyond || sent < L.bats) && share > 0.25f && rng.NextDouble() < L.pairs)
            {
                nextHit += Mathf.Max(0.46f, 0.55f * faster); Make(share, faster, nextHit, -b.side, true);
            }
            if (rng.NextDouble() < L.fireflies)
            {
                // it lands in the quiet between two strikes, which is stretched to make room
                gap = Mathf.Max(gap, 1.5f); float life = 3.4f, at = nextHit + gap * 0.5f - clock;
                flies.Add(new Fly { age = life > at ? 0f : life - at, life = life > at ? at : life, side = R(-1f, 1f), seed = R(0f, 10f) });
            }
            nextHit += gap;
        }

        Bat Make(float share, float faster, float at, int side, bool plain = false)
        {
            var b = new Bat { side = side, seed = R(0f, 10f), strike = Mathf.Lerp(L.strikeFrom, L.strikeTo, share) * faster, drift = R(1.1f, 1.5f) };
            double r = rng.NextDouble();
            if (!plain && share > 0.1f) { if (r < L.stops) { b.feint = Feint.Stop; b.hold = R(0.5f, 1.1f); } else if (r < L.stops + L.swerves) { b.feint = Feint.Swerve; b.hold = 0.85f; } }
            b.age = clock + b.drift + b.hold + b.strike - at;   // starts so that it arrives at the right moment
            sent++; lastSide = side; bats.Add(b); return b;
        }

        /// <summary>Where a bat is between the mist (1) and Lin (0).</summary>
        static float Place(Bat b)
        {
            const float near = 0.55f;
            if (b.age < b.drift) return Mathf.Lerp(1f, near, b.age / b.drift);
            if (b.Striking) { float k = Mathf.Clamp01((b.age - b.drift - b.hold) / b.strike); return near * (1f - k * k * (3f - 2f * k) * 0.35f - k * 0.65f); }
            if (b.feint != Feint.Swerve) return near;
            float t = (b.age - b.drift) / b.hold;   // in, and away again
            return t < 0.36f ? Mathf.Lerp(near, 0.22f, t / 0.36f) : Mathf.Lerp(0.22f, near, (t - 0.36f) / 0.64f);
        }
    }
}
