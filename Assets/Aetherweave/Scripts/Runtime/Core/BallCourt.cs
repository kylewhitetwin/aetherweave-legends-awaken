using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Ōllamalīztli at the Great Ball Court, on the Hearth's city map (Kyle, 1 Jan 2027; the 3D lodge's ballgame, played flat): who plays how,
    /// the record against each hero, and the bond for the day's first match. BallMatch below has the rules of a match; BallCourtScreen draws it.
    /// </summary>
    public static class BallCourt
    {
        public const int ToWin = 5, MatchBond = 30, TeamBond = 15;

        /// <summary>How he plays: how strong he is (0 to 1), his share of slow high lobs, quick low drives, hard shots and shots off the
        /// sloped wall, and how far to the sides he sends the ball.</summary>
        public class Style
        {
            public float skill, lob, drive, hard, bank, wide; public string says;
            public Style(float skill, float lob, float drive, float hard, float bank, float wide, string says = null)
            { this.skill = skill; this.lob = lob; this.drive = drive; this.hard = hard; this.bank = bank; this.wide = wide; this.says = says ?? Describe(this); }
        }

        static string Describe(Style s)
        {
            float top = Mathf.Max(Mathf.Max(s.lob, s.drive), Mathf.Max(s.hard * 1.5f, s.bank * 1.5f));
            if (top < 0.3f) return "A bit of everything.";
            return top == s.lob ? "High, slow balls." : top == s.drive ? "Low and quick." : top == s.hard * 1.5f ? "Steady, then one heavy hit." : "Off the walls. Watch the bounce.";
        }

        // DRAFT (Kyle to tune after playing): the strengths are the 3D lodge's where it had them; the first ten were tried in the mockup
        [NoAutoStaticsCleanup] static readonly Dictionary<string, Style> styles = new Dictionary<string, Style>
        {
            { "elden", new Style(0.30f, 0.50f, 0.05f, 0f, 0.25f, 140f, "High, slow balls off the walls.") },
            { "pip", new Style(0.35f, 0.30f, 0.25f, 0f, 0.08f, 230f, "All over the place, and so is he.") },
            { "rowan", new Style(0.42f, 0.35f, 0.10f, 0f, 0.05f, 150f, "Gentle and steady.") },
            { "garrick", new Style(0.60f, 0.10f, 0.05f, 0.25f, 0.06f, 120f, "Slow and steady, then one heavy hit.") },
            { "cuica", new Style(0.66f, 0.40f, 0.28f, 0.05f, 0.10f, 220f, "High, showy balls, then a quick one.") },
            { "reyn", new Style(0.72f, 0.05f, 0.50f, 0.05f, 0.10f, 170f, "Low and quick. No wasted moves.") },
            { "tezca", new Style(0.75f, 0.25f, 0.30f, 0.10f, 0.12f, 190f, "A bit of everything, all at once.") },
            { "finn", new Style(0.78f, 0.10f, 0.35f, 0.22f, 0.08f, 230f, "Fast, and wide to both sides.") },
            { "lin", new Style(0.84f, 0.34f, 0.34f, 0.10f, 0.16f, 200f, "You never know what\u2019s coming next.") },
            { "bram", new Style(0.92f, 0.05f, 0.20f, 0.36f, 0.10f, 170f, "Hits hard. Then harder.") },
            { "durgan", new Style(0.90f, 0.05f, 0.10f, 0.40f, 0.05f, 150f) },
            { "aurelian", new Style(0.80f, 0.10f, 0.25f, 0.28f, 0.05f, 180f) },
            { "kael", new Style(0.80f, 0.10f, 0.45f, 0.10f, 0.10f, 210f) },
            { "griff", new Style(0.72f, 0.20f, 0.35f, 0.15f, 0.10f, 180f) },
            { "vesper", new Style(0.72f, 0.05f, 0.45f, 0.10f, 0.15f, 220f) },
            { "thane", new Style(0.70f, 0.10f, 0.15f, 0.30f, 0.05f, 140f) },
            { "caelum", new Style(0.70f, 0.20f, 0.20f, 0.05f, 0.28f, 210f) },
            { "noct", new Style(0.68f, 0.10f, 0.25f, 0.05f, 0.30f, 200f) },
            { "bartholomew", new Style(0.66f, 0.15f, 0.10f, 0.25f, 0.05f, 140f) },
            { "lucien", new Style(0.66f, 0.35f, 0.15f, 0.10f, 0.12f, 190f) },
            { "tzayul", new Style(0.62f, 0.10f, 0.40f, 0.10f, 0.08f, 200f) },
            { "hector", new Style(0.60f, 0.10f, 0.15f, 0.25f, 0.06f, 150f) },
            { "brannoc", new Style(0.60f, 0.15f, 0.10f, 0.24f, 0.05f, 140f) },
            { "marrek", new Style(0.60f, 0.15f, 0.20f, 0.20f, 0.12f, 180f) },
            { "kesh", new Style(0.58f, 0.10f, 0.20f, 0.24f, 0.05f, 160f) },
            { "hildergrant", new Style(0.55f, 0.15f, 0.20f, 0.05f, 0.28f, 210f) },
            { "ari", new Style(0.55f, 0.35f, 0.20f, 0.05f, 0.10f, 190f) },
            { "breno", new Style(0.50f, 0.25f, 0.20f, 0.10f, 0.06f, 180f) },
            { "jasper", new Style(0.48f, 0.15f, 0.20f, 0f, 0.24f, 210f) },
            { "lumen", new Style(0.45f, 0.40f, 0.10f, 0f, 0.08f, 170f) },
            { "corin", new Style(0.45f, 0.35f, 0.10f, 0f, 0.05f, 140f) },
            { "lanu", new Style(0.45f, 0.20f, 0.20f, 0.05f, 0.10f, 170f) },
            { "xico", new Style(0.45f, 0.20f, 0.30f, 0f, 0.08f, 210f) },
            { "ishan", new Style(0.42f, 0.40f, 0.05f, 0f, 0.14f, 150f) },
            { "kusi", new Style(0.40f, 0.20f, 0.32f, 0f, 0.05f, 210f) },
            { "pizo", new Style(0.40f, 0.35f, 0.10f, 0f, 0.05f, 150f) },
            { "renzo", new Style(0.40f, 0.38f, 0.05f, 0.05f, 0.05f, 130f) },
            { "kemmet", new Style(0.38f, 0.15f, 0.10f, 0f, 0.25f, 150f) },
            { "ozric", new Style(0.35f, 0.20f, 0.10f, 0f, 0.25f, 170f) },
            { "ollin", new Style(0.35f, 0.40f, 0.05f, 0f, 0.05f, 140f) },
            { "tavi", new Style(0.35f, 0.20f, 0.32f, 0f, 0.05f, 220f) },
            { "toma", new Style(0.35f, 0.32f, 0.15f, 0f, 0.05f, 190f) },
            { "nilo", new Style(0.30f, 0.35f, 0.10f, 0f, 0.05f, 160f) },
        };
        [NoAutoStaticsCleanup] static readonly Style plain = new Style(0.5f, 0.20f, 0.20f, 0.08f, 0.08f, 180f);

        public static Style StyleOf(CharacterData c) { Style s; return c != null && (styles.TryGetValue(Game.Card(c.id), out s) || styles.TryGetValue(c.id, out s)) ? s : plain; }

        /// <summary>0 easy, 1 medium, 2 hard, 3 very hard.</summary>
        public static int Level(Style s) { return s.skill > 0.88f ? 3 : s.skill > 0.68f ? 2 : s.skill > 0.5f ? 1 : 0; }
        [NoAutoStaticsCleanup] public static readonly string[] Levels = { "Easy", "Medium", "Hard", "Very hard" };

        /// <summary>Everybody you can play: your heroes, one of each, the easiest first.</summary>
        public static List<CharacterData> Players()
        {
            var l = new List<CharacterData>(); var seen = new HashSet<string>();
            foreach (var h in Game.ActiveHeroes()) { var c = Game.DB.Character(h.id); if (c != null && seen.Add(Game.Card(c.id))) l.Add(c); }
            l.Sort((a, b) => { int k = StyleOf(a).skill.CompareTo(StyleOf(b).skill); return k != 0 ? k : string.CompareOrdinal(a.id, b.id); });
            return l;
        }

        // friends play side by side: the pairs with scenes or banter of their own first
        [NoAutoStaticsCleanup] static readonly string[][] pairs =
        {
            new[] { "pip", "rowan" }, new[] { "finn", "pip" }, new[] { "tezca", "hector" }, new[] { "tezca", "elden" }, new[] { "kusi", "tavi" },
            new[] { "marrek", "hildergrant" }, new[] { "lumen", "cuica" }, new[] { "bram", "reyn" }, new[] { "garrick", "cuica" }, new[] { "lin", "reyn" },
        };

        /// <summary>Who stands beside him against the two of you: a friend of his if you have one, else whoever plays about as well.</summary>
        public static CharacterData Beside(CharacterData foe, CharacterData mate, List<CharacterData> players)
        {
            string id = Game.Card(foe.id);
            Predicate<CharacterData> free = c => c != foe && c != mate;
            foreach (var p in pairs)
            {
                string other = p[0] == id ? p[1] : p[1] == id ? p[0] : null;
                var c = other == null ? null : players.Find(x => free(x) && Game.Card(x.id) == other);
                if (c != null) return c;
            }
            CharacterData best = null; float near = 9f;
            foreach (var c in players) if (free(c)) { float d = Mathf.Abs(StyleOf(c).skill - StyleOf(foe).skill); if (d < near) { near = d; best = c; } }
            return best;
        }

        // ---------- what the save keeps ----------

        public static CourtScore Score(CharacterData c)
        {
            var s = Game.Save; if (s.court == null) s.court = new List<CourtScore>();
            string id = Game.Card(c.id);
            var r = s.court.Find(x => x.id == id);
            if (r == null) { r = new CourtScore { id = id }; s.court.Add(r); }
            return r;
        }

        /// <summary>His score without writing anything (for the list).</summary>
        public static CourtScore Look(CharacterData c)
        {
            string id = Game.Card(c.id);
            return (Game.Save.court != null ? Game.Save.court.Find(x => x.id == id) : null) ?? new CourtScore { id = id };
        }

        public static bool BondToday { get { return !GameLab.On && Game.Save.courtDay != Game.Today; } }

        /// <summary>A match is over: the record, and the bond if it was the day's first. Returns what to say about the bond.</summary>
        public static string Finish(BallMatch m, bool won, bool ring)
        {
            if (GameLab.On) return "The lab: nothing is kept.";
            var s = Game.Save; var foe = m.Foes[0].c;
            if (m.Mate == null) { var r = Score(foe); if (won) r.won++; else r.lost++; if (ring) r.ring = true; }
            else { var r = Score(m.Mate); if (won) r.withWon++; else r.withLost++; }
            string says;
            if (!BondToday) says = "You\u2019ve had today\u2019s bond. This one was for fun.";
            else
            {
                s.courtDay = Game.Today;
                var who = new List<CharacterData>();
                if (m.Mate != null) who.Add(m.Mate);
                foreach (var f in m.Foes) who.Add(f.c);
                int each = m.Mate == null ? MatchBond : TeamBond;
                var names = new List<string>(); string up = "";
                foreach (var c in who) { names.Add(c.ShortName); if (Game.AddBond(c.id, each)) up += "\n" + c.ShortName + "\u2019s bond rose to " + Game.Owned(c.id).bond + "!"; }
                says = "+" + each + " bond with " + (names.Count > 2 ? names[0] + ", " + names[1] + " and " + names[2] : string.Join(" and ", names.ToArray())) + up;
            }
            Game.Commit();
            return says;
        }

        /// <summary>What he says: 0 he scores, 1 you score, 2 he wins, 3 he loses (LodgeLines.Match, approved 20 Dec).</summary>
        public static string Line(CharacterData c, int k)
        {
            string[] l; string id = Game.Card(c.id);
            return LodgeLines.Match.TryGetValue(id, out l) && k < l.Length ? LodgeLines.Gate(id, l[k]) ?? "" : "";
        }
    }

    /// <summary>
    /// One match, or a lesson. The ball comes at you while a ring closes round it: tap as they meet, on the side you want to send it. A perfect
    /// tap goes into the corner; the further he has to run, the likelier he misses. After four good hits in a row the ball glows gold, and a
    /// perfect tap sends it through the stone ring for two points. First to five. With a partner he takes some of the balls, and the closer
    /// you are the less he misses. All places are on a court 1280 wide and 720 high, measured from its top left, like the painting.
    /// </summary>
    public class BallMatch
    {
        public enum Mode { Match, Watch, Try }
        public enum Phase { Pause, In, Out, Ring, Over }
        public enum Tone { Plain, Gold, Good, Bad }
        public enum Mood { Happy, Sad, Surprised }

        public class Foe
        {
            public CharacterData c; public BallCourt.Style style;
            public float home, x, to, pace = 260f, lean, step, hop; public bool left;
        }

        [NoAutoStaticsCleanup] public static readonly Vector2[] Rings = { new Vector2(290f, 222f), new Vector2(991f, 222f) };   // where the painting has them
        [NoAutoStaticsCleanup] public static readonly Vector2 Beside = new Vector2(390f, 520f);
        const float FarY = 372f, NearY = 560f, Mid = 640f;

        public readonly Mode mode; public readonly List<Foe> Foes = new List<Foe>(); public readonly CharacterData Mate;
        readonly BallCourt.Style mateStyle; readonly int mateBond;
        public Foe By;                     // who hits it, or runs for it
        public Phase phase; public int You, Him, Rally;
        public float t, cur = 1f, flight = 1.6f, high = 215f, shake, burst, mateHop, beat;
        public Vector2 from, to, spot; public int bank;
        public bool tapped, glow, hard, pass, ringShot;
        float wait; bool fails, bounced, told;

        public Action<string, Tone> Said = (s, k) => { };
        public Action<float, bool> Struck = (power, perfect) => { };   // a hit, a bounce (weak), never null
        public Action<CharacterData, Mood> Felt = (c, m) => { };
        public Action<bool, bool> Point = (yours, ring) => { };
        public Action<float> Marked = e => { };                        // how early or late a tap was, in seconds
        public Action<bool, string, string> Ended = (won, title, line) => { };

        public BallMatch(Mode mode, CharacterData foe, CharacterData second = null, CharacterData mate = null, int seed = 0)
        {
            this.mode = mode; dice = seed == 0 ? new System.Random() : new System.Random(seed);
            bool two = second != null && mate != null;
            Foes.Add(new Foe { c = foe, style = BallCourt.StyleOf(foe), home = two ? -170f : 0f });
            if (two)
            {
                Foes.Add(new Foe { c = second, style = BallCourt.StyleOf(second), home = 170f, left = true });
                Mate = mate; mateStyle = BallCourt.StyleOf(mate);
                var own = Game.Owned(mate.id); mateBond = own != null ? Mathf.Min(own.bond, 5) : 0;
            }
            foreach (var f in Foes) f.x = f.to = f.home;
            By = Foes[0];
        }

        /// <summary>Once the callbacks are set.</summary>
        public void Start()
        {
            Serve(mode == Mode.Watch ? "Watch the ring close in. Don\u2019t tap yet." : mode == Mode.Try ? "Tap when the ring touches the ball." : "First to " + BallCourt.ToWin + ". Tap the side you want to hit it to.", Tone.Plain);
        }

        readonly System.Random dice; readonly float speed = GameLab.By("court.speed"), window = GameLab.By("court.window");   // the lab's dials, 1 in the game
        float Roll() { return (float)dice.NextDouble(); }
        float Between(float a, float b) { return a + (b - a) * Roll(); }

        bool Two { get { return Mate != null; } }
        /// <summary>How far off a tap may be, in seconds: stronger heroes leave you less. Perfect is two fifths of it.</summary>
        public float Good { get { return (0.26f - 0.15f * By.style.skill) * window; } }
        public const float PerfectShare = 0.4f;
        static float Pace(BallCourt.Style s) { return 1.75f - 0.4f * s.skill; }

        void Serve(string say, Tone tone)
        {
            By = Foes[dice.Next(Foes.Count)];
            phase = Phase.Pause; wait = 1.7f; t = 0f; flight = Pace(By.style) / speed; tapped = glow = hard = pass = false; bank = 0; Rally = 0;
            from = new Vector2(Mid + By.x, FarY); to = new Vector2(Mid, NearY);
            Said(say, tone);
        }

        void Next()
        {
            var s = By.style; bool play = mode != Mode.Watch;
            glow = Rally % 5 == 4; hard = false; bank = 0;
            pass = Two && !glow && Rally > 0 && Roll() < 0.35f;   // your partner's ball; the gold one is always yours
            float r = Roll(), time = 1f; high = 215f;
            if (play && !glow)   // never a hard shot or the wall first thing
            {
                float a = Rally > 0 ? s.hard : 0f, b = a + (Rally > 0 ? s.bank : 0f), c = b + s.drive, d = c + s.lob;
                if (r < a) { hard = true; time = 0.72f; high = 150f; }
                else if (r < b) { bank = Roll() < 0.5f ? -1 : 1; time = 1.12f; }
                else if (r < c) { time = 0.82f; high = 120f; }
                else if (r < d) { time = 1.32f; high = 275f; }
            }
            float side = !play ? 0f : Two ? Between(-10f, s.wide) : Between(-s.wide, s.wide);
            from = new Vector2(Mid + By.x, FarY); to = pass ? Beside : new Vector2(Mid + side, NearY);
            phase = Phase.In; t = 0f; tapped = pass; bounced = told = false; cur = Mathf.Max(0.55f / speed, flight * time);
            By.lean = to.x - Mid > By.x ? 14f : -14f; By.hop = 1f; burst = 0f; shake = hard ? 9f : 0f;
            foreach (var f in Foes) { f.to = f.home + (f.x - f.home) * (Two ? 0.35f : 0.5f); f.pace = 260f; }
            Struck(hard ? 0.95f : 0.4f, false);
        }

        /// <summary>The ball goes back over to x. Whoever is nearer runs for it.</summary>
        void Send(float x, bool perfect)
        {
            var f = Foes[0]; foreach (var o in Foes) if (Mathf.Abs(o.x - x) < Mathf.Abs(f.x - x)) f = o;
            float gap = x - f.x, far = Mathf.Abs(gap) / (Two ? 190f : 250f);
            fails = mode == Mode.Match && Roll() < 0.03f + (1f - f.style.skill) * 0.27f * (0.4f + 0.75f * far) + 0.05f * far + Rally * 0.01f + (perfect ? 0.03f : 0f);
            By = f; f.to = fails ? x - (gap < 0f ? -1f : 1f) * 125f : x; f.left = f.to < f.x;
            phase = Phase.Out; t = 0f; to = new Vector2(Mid + x, FarY); cur = flight; high = 215f; f.pace = Mathf.Max(240f, Mathf.Abs(f.to - f.x) / (cur * 0.85f));
        }

        /// <summary>You tap: side below 0 sends it left.</summary>
        public void Hit(int side)
        {
            if (phase != Phase.In || tapped) return;
            tapped = true;
            float err = (t - 1f) * cur, off = Mathf.Abs(err);
            Marked(err);
            if (off > Good) { Miss(err < 0f ? "Too early!" : "Too late!"); return; }
            bool perfect = off < Good * PerfectShare;
            spot = from = At(); bank = 0; burst = 1f; Rally++; shake = Mathf.Max(shake * 0.4f, hard ? 12f : perfect ? 6f : 2.5f);
            Struck(perfect ? 0.9f : 0.6f, perfect);
            if (glow && perfect)
            {
                phase = Phase.Ring; t = 0f; to = Rings[side < 0 ? 0 : 1]; cur = 0.9f;
                Said("Perfect! It\u2019s heading for the ring!", Tone.Gold);
                foreach (var f in Foes) Felt(f.c, Mood.Surprised);
                return;
            }
            Said(mode == Mode.Watch ? "There! The ring touched the ball." : perfect ? "Perfect! Right in the corner." : "Good hit.", perfect ? Tone.Gold : Tone.Plain);
            Send((side < 0 ? -1f : 1f) * (perfect ? 255f : 165f) + Between(-20f, 20f), perfect);
        }

        void PartnerHits()
        {
            from = spot = Beside; bank = 0;
            if (Roll() < 0.1f + (1f - mateStyle.skill) * 0.12f + (hard ? 0.05f : 0f) - 0.018f * mateBond) { Miss(Mate.ShortName + " missed it."); return; }
            Rally++; mateHop = 1f; burst = 1f; shake = 2f;
            Struck(0.55f, false); Said(Mate.ShortName + " has it!", Tone.Plain);
            float open = 0f; foreach (var f in Foes) open += f.x;
            Send((open > 0f ? -1f : 1f) * Between(120f, 240f), false);
        }

        void Score(int n, string what, bool ring)
        {
            You = Mathf.Min(BallCourt.ToWin, You + n); ringShot |= ring;
            foreach (var f in Foes) Felt(f.c, ring ? Mood.Surprised : Mood.Sad);
            if (Mate != null) { Felt(Mate, Mood.Happy); mateHop = 1f; }
            Point(true, ring);
            if (You >= BallCourt.ToWin) End(true); else Serve(what + Quote(1), ring ? Tone.Gold : Tone.Good);
        }

        void Miss(string what)
        {
            if (mode != Mode.Match) { Serve(what == "Missed!" ? "Missed! Tap when the ring touches the ball." : what + " Look at the bar below.", Tone.Bad); return; }
            Him++;
            foreach (var f in Foes) { f.hop = 1f; Felt(f.c, Mood.Happy); }
            if (Mate != null) Felt(Mate, Mood.Sad);
            Point(false, false);
            if (Him >= BallCourt.ToWin) End(false); else Serve(what + Quote(0), Tone.Bad);
        }

        string Quote(int k) { string l = BallCourt.Line(By.c, k); return l == "" ? "" : " " + By.c.ShortName + ": \u201c" + l + "\u201d"; }

        void End(bool won)
        {
            phase = Phase.Over;
            Ended(won, won ? "You win the match" : By.c.ShortName + (Two ? "\u2019s side wins" : " wins the match"), BallCourt.Line(By.c, won ? 3 : 2));
        }

        // ---------- time ----------

        static Vector2 Arc(Vector2 a, Vector2 b, float k, float high) { return new Vector2(a.x + (b.x - a.x) * k, a.y + (b.y - a.y) * k - high * 4f * k * (1f - Mathf.Min(k, 1f))); }

        public const float Bounce = 0.42f;

        /// <summary>Where the ball is.</summary>
        public Vector2 At()
        {
            float k = phase == Phase.Pause || phase == Phase.Over ? 0f : Mathf.Min(t, 1.15f);
            if (bank != 0 && phase == Phase.In)
            {
                var wall = new Vector2(Mid + bank * 335f, 392f);
                return k < Bounce ? Arc(from, wall, k / Bounce, 40f) : Arc(wall, to, (k - Bounce) / (1f - Bounce), 95f);
            }
            return Arc(from, to, k, phase == Phase.Ring ? 90f : high);
        }

        public void Tick(float dt)
        {
            if (phase == Phase.Over) return;
            beat += dt; shake = Mathf.Max(0f, shake - dt * 38f); burst = Mathf.Max(0f, burst - dt * 3.4f); mateHop = Mathf.Max(0f, mateHop - dt * 2.2f);
            for (int i = 0; i < Foes.Count; i++)   // he runs to where the ball is going, with a bounce in his step, and leans into his shot
            {
                var f = Foes[i]; float gap = f.to - f.x, run = f.pace * dt; bool going = Mathf.Abs(gap) > 2f;
                f.x += Mathf.Abs(gap) <= run ? gap : (gap < 0f ? -run : run);
                f.hop = Mathf.Max(0f, f.hop - dt * 2.6f);
                f.step = going ? Mathf.Abs(Mathf.Sin(beat * 13f + i)) * 12f : Mathf.Sin(f.hop * Mathf.PI) * 18f;
                f.lean += ((going ? (gap < 0f ? -7f : 7f) : 0f) - f.lean) * Mathf.Min(1f, dt * 7f);
                if (!going && phase != Phase.Out) f.left = At().x - Mid < f.x;
            }
            if (phase == Phase.Pause) { wait -= dt; if (wait <= 0f) Next(); return; }
            t += dt / cur;
            if (phase == Phase.In)
            {
                if (bank != 0 && !bounced && t > Bounce) { bounced = true; shake = 3f; burst = 0.8f; spot = At(); Struck(0.3f, false); }
                if (pass) { if (t >= 1f) PartnerHits(); }
                else if (mode == Mode.Watch)
                {
                    if (t >= 1f) { t = 1f; Hit(Roll() < 0.5f ? -1 : 1); }
                    else if (!told && t > 0.45f) { told = true; Said("Wait for it\u2026", Tone.Plain); }
                }
                else if (t > 1f + Good / cur) { tapped = true; Marked(0.35f); Miss("Missed!"); }
            }
            else if (phase == Phase.Out && t >= 1f)
            {
                flight = mode == Mode.Watch ? Pace(By.style) : Mathf.Max(0.85f - 0.3f * By.style.skill, flight * 0.94f);
                if (fails) Score(1, "Your point!", false); else Next();
            }
            else if (phase == Phase.Ring && t >= 1f)
            {
                shake = 10f;
                if (mode == Mode.Match) Score(2, "Through the stone ring! 2 points!", true);
                else { Point(true, true); Serve("Through the stone ring! In a match, that\u2019s 2 points.", Tone.Gold); }
            }
        }
    }
}
