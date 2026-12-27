using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The rules of Feather Catch (rebuilt 27 Dec 2026), without any drawing, so the checks can play it. The stolen feathers
    /// come down out of the storm: they sway and the gusts push them. A long one is worth 3, wasps cost 3. Catches in a row
    /// bring in the drums (every fourth feather then counts double) and, at 12, Ehe, who draws the feathers in for a while.
    /// A Snatcher dashes across and grabs what he can: bump into him for 5. In the last five seconds one golden feather falls,
    /// worth 10. Distances are canvas pixels, x from the middle, y up from the ground.
    /// </summary>
    public class FeatherGame
    {
        public enum Kind { Feather, Long, Wasp, Golden }
        public enum What { Caught, Stung, Missed, Drums, EheCame, EheLeft, SnatcherCame, SnatcherCaught, SnatcherStole, Golden, Gust }
        public class Drop { public Kind kind; public float x, y, baseX, speed, phase, sway, spin; public bool gone; }
        public struct Event { public What what; public int points; public float x, y; public Drop drop; }

        public const int StreakDrums = 6, StreakEhe = 12;
        public const float CatchLow = 60f, CatchHigh = 190f, Reach = 92f, GoldenLast = 5f, EheTime = 5f;

        public readonly List<Drop> drops = new List<Drop>();
        /// <summary>What happened in the last Step.</summary>
        public readonly List<Event> events = new List<Event>();
        public float timeLeft, x, wind;
        public int score, streak, bestStreak;
        public bool Over { get { return timeLeft <= 0f; } }
        public bool Drums { get { return streak >= StreakDrums; } }
        public float eheLeft;
        /// <summary>The Snatcher: running while snatchDir isn't 0.</summary>
        public float snatchX; public int snatchDir;

        readonly float seconds, half, height;
        readonly Vector2 rate, fall;
        readonly float waspChance, longChance;
        readonly System.Random rng;
        float spawn, gustIn = 3f, gustGoal, snatchIn;
        int drumCount, eheAt = StreakEhe;
        bool golden;

        public FeatherGame(float seconds, float half, float height, Vector2 rate, Vector2 fall, float waspChance, float longChance, int seed)
        {
            this.seconds = Mathf.Max(5f, seconds); this.half = half; this.height = height; this.rate = rate; this.fall = fall;
            this.waspChance = waspChance; this.longChance = longChance;
            rng = new System.Random(seed);
            timeLeft = this.seconds;
            snatchIn = this.seconds * 0.3f;
        }

        float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
        /// <summary>How far the round has come, 0 to 1 (the sky clears with it).</summary>
        public float Share { get { return Mathf.Clamp01(1f - timeLeft / seconds); } }

        void Say(What w, int points, float px, float py, Drop d = null) { events.Add(new Event { what = w, points = points, x = px, y = py, drop = d }); }

        /// <summary>One moment of play. move: how far the player went since the last one.</summary>
        public void Step(float dt, float move)
        {
            events.Clear();
            if (Over) return;
            x = Mathf.Clamp(x + move, -half, half);
            // gusts: a new wind every few seconds, calmer as the storm clears
            gustIn -= dt;
            if (gustIn <= 0f) { gustIn = R(2.5f, 4.5f); gustGoal = R(-1f, 1f) * Mathf.Lerp(150f, 50f, Share); if (Mathf.Abs(gustGoal) > 60f) Say(What.Gust, 0, gustGoal, height); }
            wind = Mathf.MoveTowards(wind, gustGoal, 160f * dt);

            spawn += dt * Mathf.Lerp(rate.x, rate.y, Share);
            while (spawn >= 1f) { spawn -= 1f; Add(Roll()); }
            if (!golden && timeLeft <= GoldenLast) { golden = true; Add(Kind.Golden); Say(What.Golden, 0, 0f, height); }

            if (eheLeft > 0f && (eheLeft -= dt) <= 0f) { eheLeft = 0f; Say(What.EheLeft, 0, x, 0f); }

            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.phase += dt * 2.4f;
                d.y -= d.speed * dt;
                if (d.kind != Kind.Wasp) d.baseX = Mathf.Clamp(d.baseX + wind * dt, -half, half);
                if (eheLeft > 0f && d.kind != Kind.Wasp && d.y < height * 0.65f) d.baseX = Mathf.MoveTowards(d.baseX, x, 420f * dt);
                d.x = Mathf.Clamp(d.baseX + Mathf.Sin(d.phase) * d.sway, -half, half);
                if (d.y < CatchHigh && d.y > CatchLow && Mathf.Abs(d.x - x) < Reach) { Catch(d); d.gone = true; drops.RemoveAt(i); }
                else if (d.y < -40f)
                {
                    Say(What.Missed, 0, d.x, d.y, d);
                    if (d.kind != Kind.Wasp) { streak /= 2; if (streak < eheAt - StreakEhe) eheAt = StreakEhe; }
                    d.gone = true; drops.RemoveAt(i);
                }
            }
            Snatcher(dt);
            timeLeft = Mathf.Max(0f, timeLeft - dt);
        }

        Kind Roll() { double r = rng.NextDouble(); return r < waspChance ? Kind.Wasp : r < waspChance + longChance ? Kind.Long : Kind.Feather; }

        void Add(Kind k)
        {
            float speed = Mathf.Lerp(fall.x, fall.y, Share) * R(0.85f, 1.15f) * (k == Kind.Long ? 1.1f : k == Kind.Golden ? 1.15f : 1f);
            float at = R(-half * 0.95f, half * 0.95f);
            drops.Add(new Drop { kind = k, baseX = at, x = at, y = height + 50f, speed = speed, phase = R(0f, 6f), sway = k == Kind.Wasp ? 26f : k == Kind.Golden ? 90f : R(30f, 70f), spin = R(-1f, 1f) });
        }

        void Catch(Drop d)
        {
            if (d.kind == Kind.Wasp)
            {
                score = Mathf.Max(0, score - 3); streak = 0; eheAt = StreakEhe; drumCount = 0;
                Say(What.Stung, -3, d.x, d.y, d);
                return;
            }
            bool had = Drums;
            streak++; bestStreak = Mathf.Max(bestStreak, streak);
            int pts = d.kind == Kind.Golden ? 10 : d.kind == Kind.Long ? 3 : 1;
            if (had && d.kind == Kind.Feather && ++drumCount % 4 == 0) pts = 2;
            score += pts;
            Say(What.Caught, pts, d.x, d.y, d);
            if (!had && Drums) Say(What.Drums, 0, x, 0f);
            if (streak >= eheAt) { eheAt = streak + StreakEhe; eheLeft = EheTime; Say(What.EheCame, 0, x, 0f); }
        }

        void Snatcher(float dt)
        {
            if (snatchDir == 0)
            {
                snatchIn -= dt;
                if (snatchIn > 0f || timeLeft < 3f) return;
                snatchDir = rng.Next(2) == 0 ? 1 : -1; snatchX = -snatchDir * (half + 160f);
                snatchIn = seconds * 0.38f;
                Say(What.SnatcherCame, 0, snatchX, 0f);
                return;
            }
            snatchX += snatchDir * 620f * dt;
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                if (d.kind == Kind.Wasp || d.kind == Kind.Golden || d.y > 230f || Mathf.Abs(d.x - snatchX) > 80f) continue;
                Say(What.SnatcherStole, 0, d.x, d.y, d); d.gone = true; drops.RemoveAt(i);
            }
            if (Mathf.Abs(snatchX - x) < 90f) { score += 5; Say(What.SnatcherCaught, 5, snatchX, 80f); snatchDir = 0; return; }
            if (Mathf.Abs(snatchX) > half + 200f) snatchDir = 0;
        }
    }
}
