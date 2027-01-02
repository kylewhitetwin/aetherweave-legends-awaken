using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Fishing on the Hearth (Kyle, 1 Jan 2027; tried in the mockup first, Tools/art/fishing/mockup.html): the fish and when they bite, the
    /// three places (the canals, then the lake, then the seaside, each after about 70% of the freshwater fish before it), the fish book, and
    /// fish as gifts. FishingTrip below has the rules of a cast; FishingScreen draws it. Never a chore: nothing of it is on the Today panel.
    /// </summary>
    public static class Fishing
    {
        public enum Spot { Canals, Lake, Seaside }

        /// <summary>The bond for the day's first catch, with whoever sits beside you, and how many heroes take a fish from you in a day.</summary>
        public const int FirstBond = 20, GiftsADay = 3;
        /// <summary>The share of the fish before it that opens a place.</summary>
        public const float Share = 0.7f;

        [Flags] public enum When { Dawn = 1, Day = 2, Dusk = 4, Night = 8, Always = 15 }

        public class Kind
        {
            public string id, name; public Spot spot;
            /// <summary>0 common, 1 uncommon, 2 rare, 3 very rare, 4 a legend.</summary>
            public int rarity;
            public float small, big; public When when;
            /// <summary>It shines in the dark water.</summary>
            public bool glows;
        }

        static Kind K(Spot spot, string id, string name, int rarity, float small, float big, When when, bool glows = false)
        {
            return new Kind { spot = spot, id = id, name = name, rarity = rarity, small = small, big = big, when = when, glows = glows };
        }

        // real fish of Mexico and Central America, but for the Golden Charal (Kyle asked for the list, 1 Jan). No sharks: Xook is one.
        [NoAutoStaticsCleanup] static readonly List<Kind> all = new List<Kind>
        {
            K(Spot.Canals, "mexcl", "Mexclapique", 0, 3, 7, When.Dawn | When.Day),
            K(Spot.Canals, "sword", "Swordtail", 0, 7, 15, When.Day | When.Dusk),
            K(Spot.Canals, "juil", "Juil", 0, 15, 30, When.Dusk | When.Night),
            K(Spot.Canals, "mojarra", "Mojarra", 1, 14, 39, When.Dawn | When.Dusk),
            K(Spot.Canals, "fire", "Firemouth", 1, 9, 17, When.Day),
            K(Spot.Canals, "eel", "Marsh Eel", 1, 45, 100, When.Night),
            K(Spot.Canals, "knife", "Knifefish", 1, 18, 40, When.Night, true),
            K(Spot.Canals, "quetzal", "Quetzal Cichlid", 2, 18, 35, When.Dawn | When.Day),
            K(Spot.Lake, "charal", "Charal", 0, 7, 16, When.Always),
            K(Spot.Lake, "amilotl", "Amilotl", 1, 20, 38, When.Dawn | When.Night),
            K(Spot.Lake, "machaca", "Machaca", 1, 25, 50, When.Day | When.Dusk),
            K(Spot.Lake, "bay", "Bay Snook", 2, 22, 45, When.Dawn | When.Dusk),
            K(Spot.Lake, "jaguar", "Jaguar Guapote", 2, 30, 60, When.Day | When.Dusk),
            K(Spot.Lake, "cave", "Blind Cavefish", 3, 5, 11, When.Night),
            K(Spot.Lake, "golden", "Golden Charal", 3, 10, 18, When.Dawn, true),
            K(Spot.Lake, "gar", "Grandfather Gar", 4, 125, 150, When.Always),
            K(Spot.Seaside, "sergeant", "Sergeant Major", 0, 10, 22, When.Dawn | When.Day),
            K(Spot.Seaside, "flying", "Flying Fish", 0, 18, 35, When.Dusk | When.Night),
            K(Spot.Seaside, "parrot", "Parrotfish", 1, 25, 55, When.Day),
            K(Spot.Seaside, "snook", "Snook", 1, 45, 110, When.Dawn | When.Dusk),
            K(Spot.Seaside, "snapper", "Red Snapper", 1, 35, 80, When.Dusk | When.Night),
            K(Spot.Seaside, "lookdown", "Lookdown", 1, 18, 40, When.Night, true),
            K(Spot.Seaside, "moray", "Moray Eel", 1, 60, 150, When.Night),
            K(Spot.Seaside, "cuda", "Barracuda", 2, 60, 140, When.Dawn | When.Dusk),
            K(Spot.Seaside, "rooster", "Roosterfish", 2, 60, 130, When.Dawn),
            K(Spot.Seaside, "mahi", "Mahi-mahi", 2, 70, 140, When.Day),
            K(Spot.Seaside, "sail", "Sailfish", 3, 180, 300, When.Day),
            K(Spot.Seaside, "grouper", "Old Grouper", 4, 200, 250, When.Always),
        };
        public static List<Kind> All { get { return all; } }
        public static Kind Get(string id) { return all.Find(k => k.id == id); }
        public static List<Kind> At(Spot s) { return all.FindAll(k => k.spot == s); }

        [NoAutoStaticsCleanup] public static readonly string[] Rarities = { "Common", "Uncommon", "Rare", "Very rare", "A legend" };
        [NoAutoStaticsCleanup] static readonly int[] gift = { 20, 40, 80, 120, 150 };

        public static When Flag(HearthPlaces.Time t) { return t == HearthPlaces.Time.Dawn ? When.Dawn : t == HearthPlaces.Time.Dusk ? When.Dusk : t == HearthPlaces.Time.Night ? When.Night : When.Day; }

        /// <summary>When it bites, in words.</summary>
        public static string Times(Kind k)
        {
            if (k.when == When.Always) return "Any time";
            var l = new List<string>();
            foreach (var w in new[] { When.Dawn, When.Day, When.Dusk, When.Night }) if ((k.when & w) != 0) l.Add(l.Count == 0 ? w.ToString() : w.ToString().ToLowerInvariant());
            return string.Join(" and ", l.ToArray());
        }

        // ---------- the places ----------

        public static string Name(Spot s) { return s == Spot.Canals ? "The Canals" : s == Spot.Lake ? "The Lake" : "The Seaside"; }
        public static string About(Spot s) { return s == Spot.Canals ? "Small, quick fish close to home." : s == Spot.Lake ? "Bigger fish, and something that looks like a log." : "The strongest fish, and waves to fight too."; }

        /// <summary>The places on the city map you can fish from.</summary>
        public static bool From(HearthCity.Place p) { return p != null && (p.id == "dock" || p.id == "reeds" || p.id == "reach"); }

        public static int Caught(Spot s) { int n = 0; foreach (var k in all) if (k.spot == s && Look(k.id).total > 0) n++; return n; }

        /// <summary>How many different fish a place asks for first, and how many of those you have.</summary>
        public static int Needs(Spot s) { int n = 0; foreach (var k in all) if (k.spot < s && k.spot != Spot.Seaside) n++; return Mathf.CeilToInt(n * Share - 0.001f); }
        public static int Has(Spot s) { int n = 0; foreach (var k in all) if (k.spot < s && Look(k.id).total > 0) n++; return n; }

        /// <summary>Test mode: every place is open.</summary>
        [AutoStaticsCleanup] public static bool TestOpen;
        public static bool Open(Spot s) { return GameLab.On || (TestOpen && TestMode.On) || Has(s) >= Needs(s); }

        /// <summary>Where you fished last.</summary>
        public static Spot Last
        {
            get { var s = (Spot)Mathf.Clamp(GameLab.On ? GameLab.Spot : Game.Save.fishSpot, 0, 2); return Open(s) ? s : Spot.Canals; }
            set { if (GameLab.On) GameLab.Spot = (int)value; else Game.Save.fishSpot = (int)value; }
        }

        // ---------- who sits with you ----------

        /// <summary>The heroes who can come, and what each one does.</summary>
        [NoAutoStaticsCleanup] static readonly string[] pals = { "finn", "ari", "pizo", "marrek" };
        public static string Helps(string card)
        {
            switch (card)
            {
                case "finn": return "His teeth scare off most of the little ones.";
                case "ari": return "Once a visit, he dives in after one that got away.";
                case "pizo": return "His tail goes stiff when a rare one is near.";
                case "marrek": return "He keeps a good line. It can take more strain.";
            }
            return "";
        }

        public static List<CharacterData> Pals()
        {
            var l = new List<CharacterData>(); var own = Game.OwnedCharacters();
            foreach (var id in pals) { var c = own.Find(x => Game.Card(x.id) == id); if (c != null) l.Add(c); }
            return l;
        }

        /// <summary>Whoever came last, or whoever is fishing now, or the first.</summary>
        public static CharacterData Pal()
        {
            var l = Pals(); string with = GameLab.On ? GameLab.Pal : Game.Save.fishPal;
            if (with == "alone" || l.Count == 0) return null;
            return l.Find(c => Game.Card(c.id) == with) ?? l.Find(c => From(HearthCity.WhereIs(c))) ?? l[0];
        }

        /// <summary>Who comes from now on (a card id, or "alone").</summary>
        public static void Bring(string card) { if (GameLab.On) { GameLab.Pal = card; return; } Game.Save.fishPal = card; Game.Commit(); }

        // ---------- the fish book ----------

        /// <summary>The book being written in: yours, or the lab's, which is forgotten.</summary>
        static List<FishLog> Log
        {
            get
            {
                if (GameLab.On) { if (GameLab.Fish == null) GameLab.Fish = new List<FishLog>(); return GameLab.Fish; }
                if (Game.Save.fish == null) Game.Save.fish = new List<FishLog>(); return Game.Save.fish;
            }
        }

        /// <summary>What the book says of a fish (never null; only written to the save once one is caught).</summary>
        public static FishLog Look(string id)
        {
            foreach (var f in Log) if (f.id == id) return f;
            return new FishLog { id = id };
        }

        public class Catch { public Kind kind; public int cm; public bool isNew, biggest; public Spot? opened; public string bond = ""; }

        /// <summary>A fish is landed: into the book, and the day's first gives a little bond with whoever is beside you.</summary>
        public static Catch Land(Kind k, float cm, CharacterData pal)
        {
            var s = Game.Save; var c = new Catch { kind = k, cm = Mathf.Max(1, Mathf.RoundToInt(cm)) };
            bool lake = Open(Spot.Lake), sea = Open(Spot.Seaside);
            var log = Look(k.id); if (!Log.Contains(log)) Log.Add(log);
            c.isNew = log.total == 0; c.biggest = !c.isNew && c.cm > log.best;
            log.total++; log.best = Mathf.Max(log.best, c.cm);
            if (!lake && Open(Spot.Lake)) c.opened = Spot.Lake; else if (!sea && Open(Spot.Seaside)) c.opened = Spot.Seaside;
            var own = pal != null ? Game.Owned(pal.id) : null;
            if (own != null && !GameLab.On && s.fishDay != Game.Today && HearthCity.TestHour < 0)
            {
                s.fishDay = Game.Today;
                if (own.bond < Game.BondCap(own.id)) { bool up = Game.AddBond(pal.id, FirstBond); c.bond = "+" + FirstBond + " bond with " + pal.ShortName + (up ? ". It rose to " + own.bond + "!" : ""); }
            }
            Game.Commit();
            return c;
        }

        public static void Keep(Kind k) { var log = Look(k.id); if (!Log.Contains(log)) return; log.have++; Game.Commit(); }

        // ---------- fish as gifts ----------

        static void Fresh() { var s = Game.Save; if (s.fishGave == null) s.fishGave = new List<string>(); if (s.fishGaveDay == Game.Today) return; s.fishGaveDay = Game.Today; s.fishGave.Clear(); }

        public static int GiftsLeft { get { if (GameLab.On) return 0; Fresh(); return Mathf.Max(0, GiftsADay - Game.Save.fishGave.Count); } }

        /// <summary>What a fish gives (twice on his birthday, as every gift).</summary>
        public static int GiftBond(Kind k, CharacterData c) { return gift[k.rarity] * (c != null && Birthdays.IsHis(Game.Card(c.id), Game.Clock) ? Birthdays.GiftBondTimes : 1); }

        /// <summary>Who would take a fish today: not yet had one, and with bond still to gain.</summary>
        public static List<CharacterData> Takers()
        {
            Fresh(); var l = new List<CharacterData>();
            foreach (var c in Game.OwnedCharacters()) { var h = Game.Owned(c.id); if (h != null && h.bond < Game.BondCap(h.id) && !Game.Save.fishGave.Contains(Game.Card(c.id))) l.Add(c); }
            l.Sort((a, b) => { int d = Game.Owned(b.id).bond.CompareTo(Game.Owned(a.id).bond); return d != 0 ? d : string.CompareOrdinal(a.ShortName, b.ShortName); });
            return l;
        }

        /// <summary>Gives him one of the fish you kept. Returns what to say, or null when he can't take it.</summary>
        public static string Give(Kind k, CharacterData c)
        {
            var log = Look(k.id); if (c == null || log.have <= 0 || GiftsLeft <= 0 || !Takers().Contains(c)) return null;
            log.have--; Game.Save.fishGave.Add(Game.Card(c.id));
            int bond = GiftBond(k, c); bool up = Game.AddBond(c.id, bond); Game.Commit();
            return "+" + bond + " bond with " + c.ShortName + (up ? ". It rose to " + Game.Owned(c.id).bond + "!" : "");
        }
    }

    /// <summary>
    /// One visit to the water: the shadows, the cast, the bite and the fight (no Unity objects, seeded for the tests). Places are shares of the
    /// painting, 0 to 1 from its top left. Cast where you like; the nearest fish comes, nibbles a few times, then takes it: Tap in time and hold
    /// to reel, letting go while it fights. Too much strain and the line snaps; a slack line lets it slip off.
    /// </summary>
    public class FishingTrip
    {
        public enum State { Idle, Cast, Wait, Bite, Reel, Landed }

        public class Shadow { public Fishing.Kind kind; public float cm, x, y, speed, beat, shown; public int way; public bool busy, gone; }

        public readonly Fishing.Spot spot; public readonly HearthPlaces.Time time; public readonly string pal;
        public readonly List<Shadow> fish = new List<Shadow>();
        public State state; public float T;
        /// <summary>The water you can reach: its sides, its far edge and its near one.</summary>
        public float left, right, far = 0.6f, near;
        public float hookX, hookY, fromX, fromY;
        public Shadow on; public bool fighting, held; public float strain, away;
        /// <summary>When the float last dipped with a nibble (T), and whether Ari has had his dive.</summary>
        public float dipped = -9f; public bool dived;
        /// <summary>The last cast: 0 to 1, a fish taking the bait in time counts from Bite.</summary>
        public const float Flight = 0.5f;

        public Action<string, string> Said; public Action<float, float, int> Splash; public Action<string> Sound; public Action<Shadow> Landed;

        readonly float fight, tapTime, reelSpeed, rare;   // the lab's dials, 1 in the game
        readonly System.Random dice; Shadow pick; bool close; int nibbles; float wait, nextAt, slack, quietTill, foughtAt;

        public FishingTrip(Fishing.Spot spot, HearthPlaces.Time time, string pal, int seed, float seenLeft = 0f, float seenRight = 1f, float near = 0.8f)
        {
            this.spot = spot; this.time = time; this.pal = pal ?? ""; dice = new System.Random(seed);
            fight = GameLab.By("fish.fight"); tapTime = GameLab.By("fish.tap"); reelSpeed = GameLab.By("fish.reel"); rare = GameLab.By("fish.rare");
            left = Mathf.Max(spot == Fishing.Spot.Canals ? 0.3f : spot == Fishing.Spot.Lake ? 0.24f : 0.16f, seenLeft);
            right = Mathf.Min(spot == Fishing.Spot.Canals ? 0.72f : spot == Fishing.Spot.Lake ? 0.78f : 0.82f, seenRight);
            this.near = Mathf.Clamp(near, 0.66f, 0.82f);
            for (int i = 0; i < Shoal; i++) Add(Roll(), false);
        }

        public const int Shoal = 6;
        float R(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }
        void Say(string s, string sub) { if (Said != null) Said(s, sub); }
        void Ring(float x, float y, int n) { if (Splash != null) Splash(x, y, n); }
        void Play(string s) { if (Sound != null) Sound(s); }

        static readonly float[] odds = { 52f, 30f, 11f, 4f, 1.2f };
        float Odds(Fishing.Kind k) { return odds[k.rarity] * (k.rarity >= 2 ? rare * rare : 1f) * (pal == "finn" && k.rarity == 0 ? 0.35f : 1f); }

        /// <summary>A fish of this place at this hour, by how rare it is.</summary>
        public Fishing.Kind Roll()
        {
            var l = Fishing.All.FindAll(k => k.spot == spot && (k.when & Fishing.Flag(time)) != 0);
            float all = 0f; foreach (var k in l) all += Odds(k);
            float at = R(0f, all); foreach (var k in l) { at -= Odds(k); if (at <= 0f) return k; }
            return l[0];
        }

        public Shadow Add(Fishing.Kind k, bool edge)
        {
            int way = dice.Next(2) == 0 ? 1 : -1; float big = Mathf.Pow(R(0f, 1f), 1.6f);
            var f = new Shadow { kind = k, way = way, cm = k.small + (k.big - k.small) * big, x = edge ? (way > 0 ? left - 0.06f : right + 0.06f) : R(left, right), y = R(far + 0.02f, near - 0.02f), speed = R(0.02f, 0.045f), beat = R(0f, 9f) };
            if (pal == "finn") f.cm = Mathf.Min(k.big, f.cm * 1.15f);
            fish.Add(f); return f;
        }

        public void Start() { Idle("Drag on the water, then let go to cast", "Bigger shadow, bigger fish."); }

        void Idle(string s, string sub) { state = State.Idle; on = pick = null; close = false; fighting = held = false; Say(s, sub); }

        /// <summary>After a catch has been looked at.</summary>
        public void Again(string s, string sub) { Idle(s, sub); }

        static float Apart(float ax, float ay, float bx, float by) { float x = (ax - bx) * 1.78f, y = ay - by; return Mathf.Sqrt(x * x + y * y); }

        public float InX(float x) { return Mathf.Clamp(x, left, right); }
        public float InY(float y) { return Mathf.Clamp(y, far, near); }

        public void Cast(float x, float y)
        {
            if (state != State.Idle) return;
            state = State.Cast; T = 0f; dipped = -9f; hookX = fromX = InX(x); hookY = fromY = InY(y); Say("...", ""); Play("cast");
        }

        void Scare(Shadow f) { f.busy = false; f.gone = true; f.speed = 0.35f; f.way = f.x < hookX ? -1 : 1; }

        static readonly float[] patience = { 1.15f, 1.05f, 0.95f, 0.85f, 0.9f };
        static readonly float[] pull = { 0.42f, 0.34f, 0.27f, 0.24f, 0.13f };

        /// <summary>A press on the water (not the one that casts).</summary>
        public void Press()
        {
            if (state == State.Bite)
            {
                state = State.Reel; T = 0f; held = true; strain = 0.35f; away = 1f; slack = 0f; fighting = false; nextAt = R(0.9f, 1.6f); quietTill = 0f;
                Play("hook"); Say("Hold to reel", "Let go while it fights.");
            }
            else if (state == State.Wait)
            {
                if (on != null && close) { Scare(on); Idle("Too soon! It was only nibbling.", "Wait for the float to go right under."); }
                else { if (on != null) on.busy = false; Idle("You pull the line back in.", "Cast again whenever you like."); }
            }
            else if (state == State.Reel) held = true;
        }

        public void Release() { held = false; }

        void Lose(string s, string sub)
        {
            if (pal == "ari" && !dived)
            {
                dived = true; away = 0.3f; strain = 0.3f; slack = 0f; fighting = false; nextAt = T + 2f; quietTill = T + 1.6f;
                Ring(hookX, hookY, 4); Play("dive"); Say("Ari dives in and grabs it!", "Quick, keep reeling."); return;
            }
            on.x = hookX; on.y = InY(hookY); Scare(on); Play("lost"); Idle(s, sub);
        }

        /// <summary>How hard the line is to manage here, for whoever is with you.</summary>
        float Strain { get { return (pal == "marrek" ? 0.72f : 1f) * (spot == Fishing.Spot.Seaside ? 1.18f : 1f); } }

        public void Tick(float dt)
        {
            T += dt;
            foreach (var f in fish)
            {
                f.shown = Mathf.Min(1f, f.shown + dt); if (f.busy) continue;
                f.beat += dt * (f.gone ? 16f : 5f); f.x += f.way * f.speed * dt; f.y = InY(f.y + Mathf.Sin(f.beat * 0.23f) * 0.02f * dt);
                if (!f.gone && f.kind.rarity >= 3 && (f.x < left + 0.03f || f.x > right - 0.03f)) f.way = f.x < (left + right) * 0.5f ? 1 : -1;
            }
            fish.RemoveAll(f => !f.busy && (f.x < left - 0.12f || f.x > right + 0.12f));
            while (fish.Count < Shoal) Add(Roll(), true);
            if (state == State.Cast && T > Flight) Land();
            else if (state == State.Wait) Wait(dt);
            else if (state == State.Bite) { on.beat += dt * 14f; if (T > patience[on.kind.rarity] * tapTime) { Scare(on); Idle("It took the bait and left.", "Tap the moment the float goes under."); } }
            else if (state == State.Reel) Reel(dt);
        }

        void Land()
        {
            state = State.Wait; T = 0f; on = pick = null; close = false; Ring(hookX, hookY, 2); Play("plop");
            Say("Wait for it...", "Nibbles are teases. Tap when the float goes right under.");
            float best = 99f;
            foreach (var f in fish)
            {
                if (f.gone) continue; float d = Apart(f.x, f.y, hookX, hookY);
                if (d < 0.022f && f.kind.rarity < 4) { Scare(f); continue; }   // right on its head
                if (d < best) { best = d; pick = f; }
            }
            wait = best < 0.25f ? R(0.4f, 1.3f) : R(2.5f, 4.5f);
        }

        void Wait(float dt)
        {
            if (on == null)
            {
                if (T < wait) return;
                on = pick != null && fish.Contains(pick) && !pick.gone ? pick : fish.Find(f => !f.gone) ?? Add(Roll(), true);
                on.busy = true; close = false; nibbles = dice.Next(4);
            }
            float dx = hookX - on.x, dy = hookY - on.y, d = Apart(on.x, on.y, hookX, hookY); on.beat += dt * 6f;
            if (!close)
            {
                on.way = dx > 0f ? 1 : -1; float v = Mathf.Min(1f, 0.16f * dt / Mathf.Max(0.0001f, d)); on.x += dx * v; on.y += dy * v;
                if (d < 0.012f) { close = true; nextAt = T + R(0.5f, 1.1f); }
            }
            else if (T > nextAt)
            {
                if (nibbles-- > 0) { dipped = T; Ring(hookX, hookY, 1); Play("nibble"); nextAt = T + R(0.6f, 1.4f); }
                else { state = State.Bite; T = 0f; Ring(hookX, hookY, 3); Play("bite"); Say("Now! Tap!", ""); }
            }
        }

        void Reel(float dt)
        {
            int r = on.kind.rarity; on.beat += dt * (fighting ? 22f : 9f);
            if (T > nextAt) { fighting = !fighting; nextAt = T + (fighting ? R(0.7f, 1.1f + r * 0.18f) : R(1.1f, 2.2f)); if (fighting) { foughtAt = T; Ring(hookX, hookY, 3); Play("fight"); } }   // the pull builds up, so there is time to let go
            if (T >= quietTill) { if (fighting) Say("It fights! Let go!", "Too much strain and the line snaps."); else Say("Hold to reel", "A slack line lets it slip off."); }
            if (held) { strain += (fighting ? Mathf.Lerp(0.27f, 1.15f * fight, (T - foughtAt) / 0.35f) : 0.27f) * Strain * dt; if (!fighting) away -= pull[r] * reelSpeed * dt; }
            else { strain -= (fighting ? 0.2f : 0.55f) * dt; away = Mathf.Min(1f, away + (fighting ? 0.07f : 0.015f) * dt); }
            strain = Mathf.Max(0f, strain); slack = strain <= 0f ? slack + dt : 0f;
            float e = 1f - away; hookX = Mathf.Lerp(fromX, 0.5f, e * 0.8f) + Mathf.Sin(T * (fighting ? 7f : 2f)) * (fighting ? 0.02f : 0.007f); hookY = Mathf.Lerp(fromY, near + 0.02f, e);
            if (dice.NextDouble() < dt * (fighting ? 9f : 3f)) Ring(hookX, hookY, 1);
            if (away <= 0f) { state = State.Landed; held = false; fish.Remove(on); Play("caught"); if (Landed != null) Landed(on); }
            else if (strain >= 1f) Lose("Snap! The line broke.", "Let go sooner when it fights.");
            else if (slack > 1.1f) Lose("It slipped the hook.", "Keep a little strain on the line.");
        }
    }
}
