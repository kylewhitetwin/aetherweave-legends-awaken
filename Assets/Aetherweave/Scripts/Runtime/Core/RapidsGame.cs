using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The rules of Fast Water (The Great Regatta, Ari's event, 27 Dec 2026), without any drawing, so the checks can play it.
    /// The canoe runs down the rapids by itself; the player steers left and right (it is long and heavy, so it takes a moment to
    /// come round) and taps on Ari's beat. StreakFull good strokes running are a Full Stroke: a burst of speed. Every rock or
    /// log hit is a bump, and after Bumps of them nobody believes the story any more. The tale grows in four parts, and so does
    /// what is in the river. Three levels (Kyle, 28 Dec 2026): each tells more of the tale, on a longer and narrower river. Across the river x runs from -1 (left bank) to 1; z is metres ahead of the bow.
    /// </summary>
    public class RapidsGame
    {
        public enum Kind { Rock, Log, BigRock, Whirl, Caiman, King, Stone, Fruit, Moon }
        public enum What { Beat, Stroke, Missed, FullStroke, FullOver, Bump, Fruit, Part, Close, Finish, Sunk, Upfall }
        public class Thing { public Kind kind; public float x, z, half, vx, seed, home; public bool passed, gone; }
        public struct Event { public What what; public int points, part; public Thing thing; }

        /// <summary>One telling of the tale. open and beat: at the start and at the lake.</summary>
        public class Level
        {
            public string name, line; public float length, openFrom, openTo, beatFrom, beatTo, slow, fast; public int parts, bumps, seconds;
        }
        public static readonly Level[] Levels =
        {
            new Level { name = "Easy", line = "What happened", length = 720f, openFrom = 0.36f, openTo = 0.285f, beatFrom = 1.6f, beatTo = 1.45f, slow = 12f, fast = 14.5f, parts = 2, bumps = 4, seconds = 45 },
            new Level { name = "Medium", line = "A bit bigger", length = 1120f, openFrom = 0.335f, openTo = 0.225f, beatFrom = 1.35f, beatTo = 1.05f, slow = 13.5f, fast = 18.5f, parts = 3, bumps = 3, seconds = 60 },
            new Level { name = "Hard", line = "THIS big", length = 1480f, openFrom = 0.29f, openTo = 0.195f, beatFrom = 1.2f, beatTo = 0.9f, slow = 14.5f, fast = 20f, parts = 4, bumps = 3, seconds = 75 },
        };
        /// <summary>The most bumps for a level's second prize.</summary>
        public const int CleanBumps = 1;
        public readonly int level; readonly Level L;

        public const float CanoeHalf = 0.11f, FullTime = 3.2f, FullSpeed = 1.45f, Window = 0.17f, Grace = 1.2f;
        /// <summary>How far a caiman swims to either side of its place: never into the way through.</summary>
        public const float Roam = 0.11f;
        public const int StreakFull = 4, DistancePoints = 60, SafePoints = 5;
        public int Bumps { get { return L.bumps; } }
        public int Parts { get { return L.parts; } }
        public float Length { get { return L.length; } }
        public bool Clean { get { return Finished && bumps <= CleanBumps; } }
        /// <summary>The waterfall that goes up is running (the last level only).</summary>
        public bool Upfall { get { return upfall && Share < 0.9f; } }

        public readonly List<Thing> things = new List<Thing>();
        /// <summary>What happened in the last Step.</summary>
        public readonly List<Event> events = new List<Event>();
        public float x, vx, dist, speed, curve, fullLeft, safeLeft;
        /// <summary>Where the player is steering to; the canoe follows.</summary>
        public float goal;
        public int bumps, strokes, streak, bestStreak, fruit;
        /// <summary>Seconds until the next thump, and how long this beat is (the closing ring).</summary>
        public float beatIn, beatLen;
        public bool Over { get; private set; }
        public bool Finished { get; private set; }
        public float Share { get { return Mathf.Clamp01(dist / Length); } }
        public int Part { get { return Mathf.Min(Parts - 1, (int)(Share * Parts)); } }
        public bool Full { get { return fullLeft > 0f; } }
        public int Left { get { return Mathf.Max(0, Bumps - bumps); } }
        public int Score { get { return Mathf.FloorToInt(Share * DistancePoints) + strokes + fruit * 2 + (Finished ? Left * SafePoints : 0); } }

        readonly System.Random rng;
        float nextRow = 45f, gap, curveGoal, curveIn = 3f, sinceBeat = 9f;
        bool struck, upfall;

        public RapidsGame(int seed, int level = 1) { this.level = Mathf.Clamp(level, 0, Levels.Length - 1); L = Levels[this.level]; beatLen = L.beatFrom; rng = new System.Random(seed); beatIn = beatLen + 0.8f; speed = 9f; }

        float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
        void Say(What w, Thing t = null, int pts = 0) { events.Add(new Event { what = w, thing = t, points = pts, part = Part }); }

        /// <summary>A tap: a stroke if it lands on the beat (a little early or late is fine), otherwise the rhythm is lost.</summary>
        public void Tap()
        {
            if (Over) return;
            if (!struck && beatIn <= Window) { struck = true; Stroke(); return; }           // just before the thump
            if (sinceBeat <= Window && !struck) { struck = true; Stroke(); return; }        // just after it
            if (struck && (beatIn <= Window || sinceBeat <= Window)) return;                 // a second tap on the same beat
            Lose();
        }

        void Stroke()
        {
            strokes++; streak++; bestStreak = Mathf.Max(bestStreak, streak);
            Say(What.Stroke, null, 1);
            if (streak % StreakFull == 0) { fullLeft = FullTime; Say(What.FullStroke); }
        }

        void Lose() { if (streak > 0) Say(What.Missed); streak = 0; }

        /// <summary>One moment of play. move: how far the player steered since the last one, in half river widths.</summary>
        public void Step(float dt, float move)
        {
            events.Clear();
            if (Over) return;
            int was = Part;

            // the beat, a little quicker as the tale goes on
            float before = beatIn; beatIn -= dt; sinceBeat += dt;
            if (before > 0f && beatIn <= 0f)
            {
                Say(What.Beat); sinceBeat = -beatIn;
                beatLen = Mathf.Lerp(L.beatFrom, L.beatTo, Share); beatIn += beatLen;
                if (struck) sinceBeat = 9f;   // already answered, early
                struck = false;
            }
            else if (sinceBeat > Window && sinceBeat - dt <= Window && !struck) { Lose(); }   // nobody pulled on that one
            if (sinceBeat > Window && beatIn > Window) struck = false;

            // the bends push the canoe outward
            curveIn -= dt;
            if (curveIn <= 0f) { curveIn = R(3f, 5f); curveGoal = R(-1f, 1f); }
            curve = Mathf.MoveTowards(curve, curveGoal, 0.6f * dt);
            goal = Mathf.Clamp(goal + move + curve * 0.10f * dt, -0.92f, 0.92f);
            vx += ((goal - x) * 26f - vx * 8.5f) * dt;
            x = Mathf.Clamp(x + vx * dt, -0.95f, 0.95f);

            if (fullLeft > 0f && (fullLeft -= dt) <= 0f) { fullLeft = 0f; Say(What.FullOver); }
            if (safeLeft > 0f) safeLeft -= dt;
            float cruise = Mathf.Lerp(L.slow, L.fast, Share) * (Full ? FullSpeed : 1f);
            speed = Mathf.MoveTowards(speed, cruise, (speed < cruise ? 9f : 14f) * dt);
            float ds = speed * dt; dist += ds;
            if (!upfall && level == 2 && Share >= 0.8f) { upfall = true; Say(What.Upfall); }

            while (nextRow < dist + 110f && nextRow < Length - 30f) Row();
            for (int i = things.Count - 1; i >= 0; i--)
            {
                var t = things[i]; float z0 = t.z;
                t.z -= ds;
                if (t.vx != 0f) { t.x += t.vx * dt; if (Mathf.Abs(t.x - t.home) > Roam) { t.x = t.home + Mathf.Sign(t.x - t.home) * Roam; t.vx = -t.vx; } }
                if (t.kind == Kind.Whirl && t.z < 12f && t.z > -2f && Mathf.Abs(t.x - x) < 0.5f) goal = Mathf.MoveTowards(goal, t.x, 0.42f * dt);
                if (z0 > 0f && t.z <= 0f) Meet(t);
                if (t.z < -8f || t.gone) things.RemoveAt(i);
            }
            if (Over) return;
            if (Part != was) Say(What.Part);
            if (dist >= Length) { dist = Length; Finished = Over = true; Say(What.Finish, null, Left * SafePoints); }
        }

        void Meet(Thing t)
        {
            t.passed = true;
            float d = Mathf.Abs(t.x - x) - t.half - CanoeHalf;
            if (t.kind == Kind.Fruit) { if (d < 0.05f) { fruit++; t.gone = true; Say(What.Fruit, t, 2); } return; }
            if (d >= 0f) { if (d < 0.08f) Say(What.Close, t); return; }
            if (safeLeft > 0f) return;
            bumps++; safeLeft = Grace; speed *= 0.45f; fullLeft = 0f; streak = 0;
            Say(What.Bump, t);
            if (bumps >= Bumps) { Over = true; Say(What.Sunk); }
        }

        /// <summary>The next line of trouble. There is always a way through, near enough to the last one to reach.</summary>
        void Row()
        {
            float share = nextRow / Length; int part = Mathf.Min(Parts - 1, (int)(share * Parts));
            float reach = Mathf.Lerp(0.6f, 0.68f, share);
            gap = Mathf.Clamp(gap + R(-reach, reach), -0.75f, 0.75f);
            float open = Mathf.Lerp(L.openFrom, L.openTo, share);   // half the way through
            double r = rng.NextDouble();
            float z = nextRow - dist;
            bool big = part >= 1 && level > 0;   // rocks like houses and whirlpools aren't in the first telling
            if (part >= 3 && r < 0.28) { Add(Kind.Moon, gap > 0f ? gap - open - 0.55f : gap + open + 0.55f, z, 0.55f); }
            else if (part >= 2 && r < 0.45) { var k = Add(Kind.King, Side(open + 0.24f + Roam), z, 0.24f); k.vx = R(0.12f, 0.24f) * (rng.Next(2) == 0 ? 1f : -1f); }
            else if (part == 1 && r < 0.35) { var c = Add(Kind.Caiman, Side(open + 0.17f + Roam), z, 0.17f); c.vx = level == 0 ? 0f : R(0.06f, 0.14f) * (rng.Next(2) == 0 ? 1f : -1f); }
            else if (big && r < 0.6) Add(Kind.Whirl, Side(open + 0.12f), z, 0.1f);
            else if (r < 0.75) Add(Kind.Log, Side(open + 0.27f), z, 0.27f);
            else { var k = big ? Kind.BigRock : Kind.Rock; float h = big ? 0.19f : 0.12f; Add(k, Side(open + h), z, h); }
            // more beside it, always clear of the way through
            int more = part == 0 || level == 0 ? 1 : 2;
            for (int i = 0; i < more; i++)
            {
                float px = R(-0.95f, 0.95f); var k = part >= 2 && level == 2 && rng.NextDouble() < 0.5 ? Kind.Stone : Kind.Rock;
                if (Mathf.Abs(px - gap) > open + 0.12f) Add(k, px, z + R(-3f, 3f), 0.1f);
            }
            if (part >= 2 && rng.NextDouble() < 0.7) Add(Kind.Fruit, Mathf.Clamp(gap + R(-0.12f, 0.12f), -0.85f, 0.85f), z + R(5f, 9f), 0.08f);
            nextRow += Mathf.Lerp(30f, 24f, share) * R(0.9f, 1.15f);
        }

        /// <summary>A place beside the way through, on whichever side has room.</summary>
        float Side(float off) { float a = gap + off, b = gap - off; bool left = a > 0.95f || (b > -0.95f && rng.Next(2) == 0); return left ? b : a; }

        Thing Add(Kind k, float px, float z, float half) { var t = new Thing { kind = k, x = px, home = px, z = z, half = half, seed = R(0f, 10f) }; things.Add(t); return t; }
    }
}
