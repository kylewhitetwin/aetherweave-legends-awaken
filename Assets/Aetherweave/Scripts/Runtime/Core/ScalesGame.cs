using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The rules of Balance the Scales (The Night of the Weighing, 27 Dec 2026), without any drawing, so the checks can play it.
    /// Hearts of three sizes drop into the two pans and stay a while before they find their way home. The player slides one gold
    /// weight along the beam to keep it level. Level time scores; after StreakLamps seconds of it the lamps are lit and it counts
    /// double. Scarabs land on a pan and add weight until they are tapped off. Kesh leans on one side now and then. In the last ten
    /// seconds a feather drifts down: a bonus for being level when it lands. A pan that touches the floor costs time, not the round.
    /// Tilt runs from -1 (left pan on the floor) to 1 (right pan on the floor); the weight's place from -1 to 1 along the beam.
    /// </summary>
    public class ScalesGame
    {
        public enum Size { Small, Medium, Large }
        public enum What { Landed, WentHome, ScarabCame, ScarabOff, KeshLeans, KeshGone, Lamps, LampsOut, Floor, FeatherCame, FeatherLanded, Point }
        /// <summary>A heart or a scarab on its way to a pan (fall counts down to 0) or on it (left: how long it stays).</summary>
        public class Load { public bool scarab; public Size size; public int side; public float fall, left, spot, weight; }
        public struct Event { public What what; public int points, side; public Load load; }

        public const float Level = 0.16f, StreakLamps = 6f, FallTime = 1.1f, WeightPull = 9f, KeshPull = 2.6f, KeshTime = 3.5f, FloorCost = 3f, FeatherTime = 10f, FeatherEnd = 0.6f;
        public const int FeatherBonus = 12;

        public readonly List<Load> loads = new List<Load>();
        /// <summary>What happened in the last Step.</summary>
        public readonly List<Event> events = new List<Event>();
        public float timeLeft, tilt, weight, levelFor, longest;
        public int score, keshSide;
        public float keshLeft;
        public bool Over { get { return timeLeft <= 0f; } }
        public bool IsLevel { get { return Mathf.Abs(tilt) <= Level; } }
        public bool Lamps { get { return levelFor >= StreakLamps; } }
        /// <summary>The feather's way down, 0 to 1 (below 0: not here yet; above 1: landed).</summary>
        public float feather = -1f;

        readonly float seconds;
        readonly System.Random rng;
        float spin, heartIn = 0.4f, scarabIn, keshIn, points;
        int lastSide = 1;

        public ScalesGame(float seconds, int seed)
        {
            this.seconds = Mathf.Max(20f, seconds); timeLeft = this.seconds;
            rng = new System.Random(seed);
            scarabIn = R(9f, 12f); keshIn = R(14f, 18f);
        }

        float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
        public float Share { get { return Mathf.Clamp01(1f - timeLeft / seconds); } }
        void Say(What w, int side = 0, Load l = null, int pts = 0) { events.Add(new Event { what = w, side = side, load = l, points = pts }); }

        public static float WeightOf(Size s) { return s == Size.Small ? 1f : s == Size.Medium ? 1.8f : 2.9f; }

        /// <summary>What pulls the right side down, less what pulls the left (the player's weight included).</summary>
        public float Pull
        {
            get
            {
                float p = weight * WeightPull + (keshLeft > 0f ? keshSide * KeshPull : 0f);
                foreach (var l in loads) if (l.fall <= 0f) p += l.side * l.weight;
                return p;
            }
        }

        /// <summary>One moment of play. move: how far the player slid the weight since the last one, in beam halves.</summary>
        public void Step(float dt, float move)
        {
            events.Clear();
            if (Over) return;
            weight = Mathf.Clamp(weight + move, -1f, 1f);
            Arrive(dt);

            // the beam: heavy, a little slow, and it swings
            float goal = Mathf.Clamp(Pull / 6f, -1.3f, 1.3f);
            spin += ((goal - tilt) * 7f - spin * 3.6f) * dt;
            tilt += spin * dt;
            if (Mathf.Abs(tilt) >= 1f)
            {
                int down = tilt > 0f ? 1 : -1;
                tilt = down * 0.55f; spin = -down * 0.6f;   // it bounces off the floor
                loads.RemoveAll(l => l.side == down && l.fall <= 0f);
                timeLeft = Mathf.Max(0.01f, timeLeft - FloorCost);
                if (Lamps) Say(What.LampsOut);
                levelFor = 0f;
                Say(What.Floor, down);
            }

            if (IsLevel)
            {
                bool had = Lamps;
                levelFor += dt; longest = Mathf.Max(longest, levelFor);
                if (!had && Lamps) Say(What.Lamps);
                points += dt * (Lamps ? 2f : 1f);
                while (points >= 1f) { points -= 1f; score++; Say(What.Point, 0, null, 1); }
            }
            else if (levelFor > 0f && Mathf.Abs(tilt) > Level * 1.5f) { if (Lamps) Say(What.LampsOut); levelFor = 0f; }

            timeLeft = Mathf.Max(0f, timeLeft - dt);
            if (timeLeft > FeatherTime) return;
            if (feather < 0f) { feather = 0f; Say(What.FeatherCame); }
            if (feather < 1f)
            {
                feather = Mathf.Clamp01(1f - (timeLeft - FeatherEnd) / (FeatherTime - FeatherEnd));
                if (feather >= 1f)
                {
                    int bonus = IsLevel ? FeatherBonus : 0;
                    score += bonus; Say(What.FeatherLanded, 0, null, bonus);
                }
            }
        }

        void Arrive(float dt)
        {
            heartIn -= dt;
            if (heartIn <= 0f)
            {
                heartIn = Mathf.Lerp(2.3f, 1.25f, Share) * R(0.85f, 1.15f);
                // mostly turn about, sometimes twice running, so nobody can settle down
                int side = rng.NextDouble() < 0.62 ? -lastSide : lastSide; lastSide = side;
                double r = rng.NextDouble(); var s = r < 0.45 - Share * 0.2 ? Size.Small : r < 0.8 - Share * 0.15 ? Size.Medium : Size.Large;
                loads.Add(new Load { size = s, side = side, weight = WeightOf(s), fall = FallTime, left = R(6.5f, 9.5f), spot = R(-1f, 1f) });
            }
            scarabIn -= dt;
            if (scarabIn <= 0f && timeLeft > 4f)
            {
                scarabIn = Mathf.Lerp(8f, 4.5f, Share) * R(0.85f, 1.15f);
                var l = new Load { scarab = true, side = rng.Next(2) == 0 ? 1 : -1, weight = 1.7f, fall = FallTime * 0.7f, left = 999f, spot = R(-1f, 1f) };
                loads.Add(l); Say(What.ScarabCame, l.side, l);
            }
            if (keshLeft > 0f) { keshLeft -= dt; if (keshLeft <= 0f) { keshLeft = 0f; Say(What.KeshGone, keshSide); } }
            else
            {
                keshIn -= dt;
                if (keshIn <= 0f && timeLeft > 6f) { keshIn = R(11f, 15f); keshLeft = KeshTime; keshSide = rng.Next(2) == 0 ? 1 : -1; Say(What.KeshLeans, keshSide); }
            }
            for (int i = loads.Count - 1; i >= 0; i--)
            {
                var l = loads[i];
                if (l.fall > 0f) { l.fall -= dt; if (l.fall <= 0f) { l.fall = 0f; Say(What.Landed, l.side, l); } continue; }
                l.left -= dt;
                if (l.left <= 0f) { loads.RemoveAt(i); Say(What.WentHome, l.side, l); }
            }
        }

        /// <summary>Flicks a scarab off, in the air or on the pan. False: it wasn't there any more.</summary>
        public bool Flick(Load l) { return l != null && l.scarab && loads.Remove(l); }
    }
}
