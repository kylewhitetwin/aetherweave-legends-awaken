using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Turkey Roundup in the Palace Courtyard (Kyle, 1 Jan 2027: "lets try turkey roundup"): the rounds and your best times. RoundupGame below
    /// has the rules; TurkeyRoundupScreen draws them. Never a chore: nothing of it is on the Today panel, and only the day's first cleared round gives bond (Kyle, 1 Jan: yes).
    /// </summary>
    public static class TurkeyRoundup
    {
        /// <summary>How many turkeys each round has besides Captain, and the seconds for it.</summary>
        [NoAutoStaticsCleanup] static readonly int[] birds = { 5, 7, 9, 12, 15 }; [NoAutoStaticsCleanup] static readonly int[] seconds = { 60, 60, 65, 70, 75 };
        public static int Rounds { get { return birds.Length; } }
        public static int Birds(int round) { return birds[Mathf.Clamp(round, 0, Rounds - 1)]; }
        public static float Limit(int round) { return seconds[Mathf.Clamp(round, 0, Rounds - 1)] * GameLab.By("turkey.time"); }

        /// <summary>It's Tochin who left the gate open.</summary>
        public static CharacterData Tochin { get { return Game.OwnedCharacters().Find(c => Game.Card(c.id) == "pip"); } }

        /// <summary>The bond with Tochin for the day's first cleared round, as a ball match gives.</summary>
        public const int RoundBond = 30;
        /// <summary>A round was cleared: returns what to say about the bond, or "".</summary>
        public static string Reward()
        {
            var c = Tochin; if (GameLab.On || c == null || Game.Save.turkeyDay == Game.Today) return "";
            Game.Save.turkeyDay = Game.Today; var own = Game.Owned(c.id); bool room = own != null && own.bond < Game.BondCap(own.id), up = room && Game.AddBond(c.id, RoundBond); Game.Commit();
            return room ? "+" + RoundBond + " bond with " + c.ShortName + (up ? ". It rose to " + own.bond + "!" : ".") : "";
        }

        static List<float> Times
        {
            get
            {
                if (GameLab.On) { if (GameLab.Turkeys == null) GameLab.Turkeys = new List<float>(); return GameLab.Turkeys; }
                if (Game.Save.turkeys == null) Game.Save.turkeys = new List<float>(); return Game.Save.turkeys;
            }
        }
        /// <summary>Your best time for a round, 0 when it was never cleared.</summary>
        public static float Best(int round) { var t = Times; return round >= 0 && round < t.Count ? t[round] : 0f; }
        /// <summary>A round opens when the one before it is cleared (in the lab they all are).</summary>
        public static bool Open(int round) { return round <= 0 || GameLab.On || Best(round - 1) > 0f; }
        public static int Furthest { get { int r = 0; while (r + 1 < Rounds && Open(r + 1) && !GameLab.On) r++; return r; } }

        /// <summary>A round was cleared. True when it is your best.</summary>
        public static bool Record(int round, float time)
        {
            var t = Times; while (t.Count <= round) t.Add(0f); bool best = t[round] <= 0f || time < t[round]; if (best) t[round] = time;
            if (!GameLab.On) Game.Commit(); return best;
        }
    }

    /// <summary>
    /// One round (no Unity objects, seeded for the tests), in metres on the courtyard's floor: x from -8 to 8, y from 0 at the far side to 5.5
    /// before you. Turkeys run from your hand, and a little from Tochin. The pen is at the right with its gate to the left. Captain calls the
    /// others about, lets some out when he is left alone at the gate, and goes in last.
    /// </summary>
    public class RoundupGame
    {
        public class Bird { public Vector2 at, vel, goal; public bool captain, penned; public float panic, beat, think; public int way = 1, look; }
        public enum Mate { Runs, Trips, Cheers }

        public const float Wide = 8f, Deep = 5.5f, PenL = 4.5f, PenR = 7.7f, PenT = 1.5f, PenB = 4.5f, GateT = 1.9f, GateB = 4.1f;
        /// <summary>How far from your finger they start to run.</summary>
        public const float Reach = 3f;
        /// <summary>The fountain: its middle and how far it reaches.</summary>
        public const float FountX = 0.15f, FountY = -0.1f, FountW = 4.5f, FountH = 1.35f;
        public static Vector2 Gate { get { return new Vector2(PenL, (GateT + GateB) * 0.5f); } }

        public readonly List<Bird> birds = new List<Bird>(); public readonly Bird captain;
        public readonly float limit; public float time; public bool over, won;
        public Vector2 hand; public bool shoo;
        public Vector2 mate, mateVel; public Mate mood; public float moodLeft; public int mateWay = 1;
        /// <summary>How far the gate stands open, and how long Captain has been at it (1: it opens).</summary>
        public float gate, tamper;
        /// <summary>in, out, gobble, trip, flap, won, lost: where.</summary>
        public Action<string, Vector2> Happened;

        readonly System.Random dice; readonly float quick, fright, mischief; float captainCool = 9f, tripIn, lastFlap, gateHold;

        public int Loose { get { int n = 0; foreach (var b in birds) if (!b.penned) n++; return n; } }
        public int In { get { return birds.Count - Loose; } }
        public float Left { get { return Mathf.Max(0f, limit - time); } }

        public RoundupGame(int turkeys, float limit, int seed)
        {
            this.limit = limit; dice = new System.Random(seed); quick = GameLab.By("turkey.quick"); fright = GameLab.By("turkey.fright"); mischief = GameLab.By("turkey.captain");
            for (int i = 0; i <= turkeys; i++)
            {
                var b = new Bird { captain = i == turkeys, at = new Vector2(R(-7f, 3f), R(1.7f, 5f)), beat = R(0f, 9f), look = dice.Next(3), way = dice.Next(2) * 2 - 1 }; b.goal = b.at; birds.Add(b);
            }
            captain = birds[turkeys]; mate = new Vector2(3.2f, 4.8f); tripIn = R(12f, 18f);
        }

        float R(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }
        void Say(string what, Vector2 at) { if (Happened != null) Happened(what, at); }
        static Vector2 Away(Vector2 from, Vector2 to, out float d) { var v = to - from; d = v.magnitude; return d > 0.001f ? v / d : new Vector2(1f, 0f); }

        public void Tick(float dt)
        {
            if (over) return; time += dt; captainCool -= dt; bool near = false, last = Loose == 1 && !captain.penned;
            foreach (var b in birds) { if (b.penned) Peck(b, dt); else { Run(b, dt, last); if ((b.at - Gate).magnitude < 2.8f && (!b.captain || last)) near = true; } }   // calm or not (Kyle, 1 Jan: it had a hard time opening)
            Mischief(dt); Helper(dt);
            if (near || tamper > 0.55f) gateHold = 1.2f; gateHold -= dt; gate = Mathf.MoveTowards(gate, gateHold > 0f ? 1f : 0f, dt * 7f);
            if (Loose == 0) { over = won = true; mood = Mate.Cheers; moodLeft = 99f; Say("won", mate); }
            else if (time >= limit) { over = true; Say("lost", mate); }
        }

        /// <summary>In the pen: a few steps, a peck.</summary>
        void Peck(Bird b, float dt)
        {
            b.panic = Mathf.Max(0f, b.panic - dt); b.think -= dt; if (b.think <= 0f) { b.think = R(1.5f, 4f); b.goal = new Vector2(R(PenL + 0.7f, PenR - 0.4f), R(PenT + 0.3f, PenB - 0.3f)); }
            var v = b.goal - b.at; b.vel = v.magnitude > 0.15f ? v.normalized * 0.9f : Vector2.zero; Step(b, dt);
            b.at = new Vector2(Mathf.Clamp(b.at.x, PenL + 0.45f, PenR - 0.25f), Mathf.Clamp(b.at.y, PenT + 0.2f, PenB - 0.2f));
        }

        void Step(Bird b, float dt) { b.at += b.vel * dt; float s = b.vel.magnitude; b.beat += dt * (2f + s * 5.5f); if (Mathf.Abs(b.vel.x) > 0.25f) b.way = b.vel.x > 0f ? 1 : -1; }

        void Run(Bird b, float dt, bool last)
        {
            var push = Vector2.zero; float d; bool welcome = !b.captain || last;
            if (shoo)
            {
                float reach = Reach * fright * (b.captain ? 0.9f : 1f), g; var away = Away(hand, b.at, out d); var home = Away(b.at, Gate + new Vector2(0.5f, 0f), out g); float along = away.x * home.x + away.y * home.y;
                if (welcome && along > -0.1f && b.at.x < PenL) away = (away + home * 0.12f).normalized;   // pushed roughly the right way, it finds the gate
                if (d < reach) { float f = 1f - d / reach; push += away * (9f + 15f * f); if (b.panic < 0.15f && time - lastFlap > 0.25f) { lastFlap = time; Say("flap", b.at); } b.panic = Mathf.Max(b.panic, 0.45f + 0.55f * f); }
            }
            { var away = Away(mate, b.at, out d); float reach = mood == Mate.Trips ? 2.2f : 1.2f; if (d < reach && mood != Mate.Cheers) { float f = 1f - d / reach; push += away * (mood == Mate.Trips ? 20f : 9f) * f; b.panic = Mathf.Max(b.panic, f * (mood == Mate.Trips ? 1f : 0.5f)); } }
            foreach (var o in birds) { if (o == b || o.penned) continue; var away = Away(o.at, b.at, out d); if (d < 0.7f) push += away * 7f * (1f - d / 0.7f); else if (d < 3f && b.panic > 0.2f && o.panic > 0.1f && !o.captain) { push -= away * 0.5f; push += (o.vel - b.vel) * 0.1f; } }   // frightened, they keep together and run the same way
            b.think -= dt;
            if (b.panic < 0.12f)
            {
                if (b.think <= 0f && !(b.captain && captainCool < 0f && In > 0))
                {
                    b.think = R(1.5f, 4f); b.goal = b.captain || captain.penned || R(0f, 1f) > 0.55f ? new Vector2(R(-7.3f, 3.6f), R(1.7f, 5.1f)) : captain.at + new Vector2(R(-1.3f, 1.3f), R(-0.9f, 0.9f));
                }
                if (b.captain && captainCool < 0f && In > 0) b.goal = Gate + new Vector2(-0.55f, 0f);
                var to = b.goal - b.at; if (to.magnitude > 0.2f) push += to.normalized * (b.captain ? 5f : 2.6f);
            }
            else if (welcome)   // a frightened one sees the open gate
            {
                var to = Away(b.at, Gate + new Vector2(0.9f, 0f), out d); if (d < 3.4f && b.at.x < PenL + 0.3f) push += to * 18f * Mathf.Max(0.1f, b.panic) * (1f - d / 3.4f);
            }
            // the walls turn them, before they stick in a corner
            if (b.at.x < -Wide + 0.8f) push += new Vector2(14f * (-Wide + 0.8f - b.at.x), 0f); if (b.at.x > Wide - 0.8f) push += new Vector2(-14f * (b.at.x - Wide + 0.8f), 0f);
            if (b.at.y < 0.8f) push += new Vector2(0f, 14f * (0.8f - b.at.y)); if (b.at.y > Deep - 0.6f) push += new Vector2(0f, -14f * (b.at.y - Deep + 0.6f));
            b.panic = Mathf.Max(0f, b.panic - dt * 0.9f); b.vel += push * dt; b.vel *= Mathf.Exp(-3f * dt);
            float top = Mathf.Lerp(0.9f, b.captain ? 3.9f : 3.5f, b.panic) * quick, s = b.vel.magnitude; if (s > top) b.vel *= top / s;
            var was = b.at; Step(b, dt); Walls(b, was, welcome);
        }

        void Walls(Bird b, Vector2 was, bool welcome)
        {
            var p = Round(new Vector2(Mathf.Clamp(b.at.x, -Wide + 0.2f, Wide - 0.2f), Mathf.Clamp(b.at.y, 0.1f, Deep)));
            bool atGate = p.y > GateT && p.y < GateB && was.x < PenL + 0.4f;
            if (p.x > PenL - 0.3f && p.x < PenR + 0.3f && p.y > PenT - 0.3f && p.y < PenB + 0.3f)
            {
                if (atGate && welcome) { if (p.x > PenL + 0.35f) { b.at = p; b.penned = true; b.panic = 0.3f; b.think = 0f; Say("in", p); return; } }
                else p = Out(p, 0.3f, ref b.vel);
            }
            b.at = p;
        }

        /// <summary>Round the fountain's rim.</summary>
        static Vector2 Round(Vector2 p)
        {
            float x = (p.x - FountX) / FountW, y = (p.y - FountY) / FountH, d = Mathf.Sqrt(x * x + y * y);
            return d >= 1f ? p : d < 0.01f ? new Vector2(FountX, FountY + FountH) : new Vector2(FountX + x / d * FountW, FountY + y / d * FountH);
        }

        /// <summary>To the nearest side of the pen's fence.</summary>
        static Vector2 Out(Vector2 p, float gap, ref Vector2 vel)
        {
            float l = p.x - (PenL - gap), r = PenR + gap - p.x, t = p.y - (PenT - gap), b = PenB + gap - p.y, m = Mathf.Min(Mathf.Min(l, r), Mathf.Min(t, b));
            if (m == l) { vel.x = Mathf.Min(vel.x, 0f); return new Vector2(PenL - gap, p.y); }
            if (m == t) { vel.y = Mathf.Min(vel.y, 0f); return new Vector2(p.x, PenT - gap); }
            if (m == b) { vel.y = Mathf.Max(vel.y, 0f); return new Vector2(p.x, PenB + gap); }
            vel.x = Mathf.Max(vel.x, 0f); return new Vector2(PenR + gap, p.y);
        }

        /// <summary>Captain at the gate, with nobody near him.</summary>
        void Mischief(float dt)
        {
            bool at = !captain.penned && In > 0 && captainCool < 0f && captain.panic < 0.12f && (captain.at - Gate).magnitude < 0.95f;
            tamper = Mathf.MoveTowards(tamper, at ? 1f : 0f, dt * (at ? 0.7f : 2f)); if (tamper < 1f) return;
            tamper = 0f; captainCool = R(14f, 20f) / mischief; captain.think = 0f; int free = 0; Say("gobble", captain.at);
            foreach (var b in birds)
            {
                if (!b.penned || free >= 2) continue; free++; b.penned = false; b.at = Gate + new Vector2(-0.5f, R(-0.5f, 0.5f)); b.vel = new Vector2(-4f, R(-1.5f, 1.5f)); b.panic = 0.8f; Say("out", b.at);
            }
        }

        /// <summary>Tochin gets behind the nearest one and runs at it. He means well.</summary>
        void Helper(float dt)
        {
            moodLeft -= dt; if (mood == Mate.Trips) { mateVel *= Mathf.Exp(-5f * dt); mate += mateVel * dt; if (moodLeft <= 0f) { mood = Mate.Runs; tripIn = R(14f, 22f); } return; }
            tripIn -= dt; Bird b = null; float best = 99f; foreach (var o in birds) { if (o.penned || (o.captain && Loose > 1)) continue; float d = (o.at - mate).magnitude; if (d < best) { best = d; b = o; } }
            if (b == null) { mateVel = Vector2.zero; return; }
            float gap; var behind = b.at + Away(Gate, b.at, out gap) * 1.1f; var to = behind - mate; var want = to.magnitude > 0.25f ? to.normalized * 2.7f : Vector2.zero;
            mateVel = Vector2.Lerp(mateVel, want, dt * 5f); mate = Round(new Vector2(Mathf.Clamp(mate.x + mateVel.x * dt, -Wide + 0.3f, Wide - 0.3f), Mathf.Clamp(mate.y + mateVel.y * dt, 0.3f, Deep)));
            if (mate.x > PenL - 0.4f && mate.x < PenR + 0.4f && mate.y > PenT - 0.4f && mate.y < PenB + 0.4f) mate = Out(mate, 0.4f, ref mateVel);
            if (Mathf.Abs(mateVel.x) > 0.4f) mateWay = mateVel.x > 0f ? 1 : -1;
            if (tripIn <= 0f && mateVel.magnitude > 1.5f) { mood = Mate.Trips; moodLeft = 1.3f; Say("trip", mate); }
        }
    }
}
