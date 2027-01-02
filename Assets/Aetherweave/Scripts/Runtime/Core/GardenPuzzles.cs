using System;
using System.Collections.Generic;
using System.Text;

namespace Aetherweave
{
    /// <summary>
    /// The channels of Thirsty Garden (Kyle, 1 Jan 2027): clay tiles in a box with one empty place. You slide them until the water from every
    /// spring reaches its beds, all round the box. No Unity objects: Tools/garden/make.cs makes the gardens with these same rules, and the tests
    /// play them.
    /// </summary>
    public class Channels
    {
        /// <summary>The sides of a tile or of the box: north, east, south, west. A tile's channels are the sum of 1, 2, 4 and 8 for them.</summary>
        public const int N = 0, E = 1, S = 2, W = 3, Cactus = 2;
        /// <summary>A spring or a bed: the side of the box, how far along (from the left or the top), and its water (0 cool, 1 warm; a bed of 2 is a cactus and wants none).</summary>
        public class End { public int side, at, kind; }

        public int w, h; public int[] tiles; public bool[] stuck; public readonly List<End> springs = new List<End>(), beds = new List<End>();
        public const int Gap = -1;

        public static int Step(int cell, int side, int w, int h) { int x = cell % w, y = cell / w; if (side == N) y--; else if (side == E) x++; else if (side == S) y++; else x--; return x < 0 || y < 0 || x >= w || y >= h ? -1 : y * w + x; }
        /// <summary>The tile a spring or bed touches.</summary>
        public int Beside(End e) { return e.side == N ? e.at : e.side == S ? (h - 1) * w + e.at : e.side == W ? e.at * w : e.at * w + w - 1; }

        public class Water { public int[] kind, far; public int[] beds; public bool mixed; }
        /// <summary>Where the water is: for each tile the sum of 1 (cool) and 2 (warm) and how many tiles it has come; the same sum for each bed.</summary>
        public Water Flow()
        {
            var f = new Water { kind = new int[tiles.Length], far = new int[tiles.Length], beds = new int[beds.Count] }; var q = new Queue<int>();
            foreach (var s in springs)
            {
                int c = Beside(s), bit = 1 << s.kind; if (tiles[c] == Gap || (tiles[c] & 1 << s.side) == 0 || (f.kind[c] & bit) != 0) continue;
                f.kind[c] |= bit; f.far[c] = 0; q.Enqueue(c);
                while (q.Count > 0) { c = q.Dequeue(); for (int d = 0; d < 4; d++) { if ((tiles[c] & 1 << d) == 0) continue; int n = Step(c, d, w, h); if (n < 0 || tiles[n] == Gap || (tiles[n] & 1 << (d + 2) % 4) == 0 || (f.kind[n] & bit) != 0) continue; if (f.kind[n] == 0) f.far[n] = f.far[c] + 1; f.kind[n] |= bit; q.Enqueue(n); } }
            }
            for (int i = 0; i < beds.Count; i++) { int c = Beside(beds[i]); f.beds[i] = tiles[c] != Gap && (tiles[c] & 1 << beds[i].side) != 0 ? f.kind[c] : 0; } foreach (int k in f.kind) if (k == 3) f.mixed = true; return f;
        }
        public static bool Happy(End bed, int water) { return bed.kind == Cactus ? water == 0 : water == 1 << bed.kind; }
        public bool Done { get { var f = Flow(); if (f.mixed) return false; for (int i = 0; i < beds.Count; i++) if (!Happy(beds[i], f.beds[i])) return false; return true; } }

        public int Hole { get { return Array.IndexOf(tiles, Gap); } }
        /// <summary>The tiles that move when this one is pushed, the one beside the empty place first; none if it can't.</summary>
        public List<int> Push(int cell)
        {
            var l = new List<int>(); int hole = Hole; if (cell < 0 || cell == hole || (cell % w != hole % w && cell / w != hole / w)) return l;
            int d = cell / w == hole / w ? (cell > hole ? E : W) : (cell > hole ? S : N); for (int c = Step(hole, d, w, h); ; c = Step(c, d, w, h)) { if (stuck[c]) { l.Clear(); return l; } l.Add(c); if (c == cell) return l; }
        }
        /// <summary>Moves one tile into the empty place beside it.</summary>
        public void Slide(int cell) { int hole = Hole; tiles[hole] = tiles[cell]; tiles[cell] = Gap; }

        /// <summary>The tiles as they lie, in a word.</summary>
        public string Now { get { return Key(tiles); } }
        static string Key(int[] t) { var b = new char[t.Length]; for (int i = 0; i < b.Length; i++) b[i] = (char)(t[i] + 66); return new string(b); }
        /// <summary>The fewest slides to the end: the tiles to move, in order. Null if there are none within so many positions.</summary>
        public List<int> Solve(int most)
        {
            if (Done) return new List<int>(); var start = tiles; var seen = new Dictionary<string, KeyValuePair<string, int>>(); string k0 = Key(start); seen[k0] = new KeyValuePair<string, int>(null, -1); var q = new Queue<int[]>(); q.Enqueue((int[])start.Clone());
            try
            {
                while (q.Count > 0 && seen.Count < most)
                {
                    var t = q.Dequeue(); string key = Key(t); int hole = Array.IndexOf(t, Gap);
                    for (int d = 0; d < 4; d++)
                    {
                        int c = Step(hole, d, w, h); if (c < 0 || stuck[c]) continue; var n = (int[])t.Clone(); n[hole] = n[c]; n[c] = Gap; string nk = Key(n); if (seen.ContainsKey(nk)) continue; seen[nk] = new KeyValuePair<string, int>(key, c); tiles = n;
                        if (Done) { var l = new List<int>(); for (string a = nk; seen[a].Key != null; a = seen[a].Key) l.Add(seen[a].Value); l.Reverse(); return l; }
                        q.Enqueue(n);
                    }
                }
                return null;
            }
            finally { tiles = start; }
        }
        public Channels Copy() { var c = new Channels { w = w, h = h, tiles = (int[])tiles.Clone(), stuck = (bool[])stuck.Clone() }; c.springs.AddRange(springs); c.beds.AddRange(beds); return c; }
    }

    /// <summary>
    /// The pond of Thirsty Garden: lily pads between two banks. Mazātl hops to the next pad north, east, south or west, or over one empty place to the
    /// pad behind it. A pad sinks once he leaves it (a big one the second time), and drifting pads float one place on after every hop, with him
    /// on them if he is there, and turn round where they can't go on. He may step ashore when he has every herb.
    /// </summary>
    public class Pond
    {
        public class Drift { public int cell, side; public bool sunk; }
        public int w, h, from, to;
        /// <summary>For each place how often its pad still holds (0: water), and whether a herb is on it. Drifting pads are in drift instead.</summary>
        public int[] pads; public bool[] herbs; public List<Drift> drift = new List<Drift>();
        /// <summary>Where he is: a place, Start or Ashore.</summary>
        public int at = Start; public const int Start = -1, Ashore = -2;

        public Drift Floating(int cell) { return drift.Find(d => !d.sunk && d.cell == cell); }
        public bool Pad(int cell) { return pads[cell] > 0 || Floating(cell) != null; }
        public int Left { get { int n = 0; foreach (var b in herbs) if (b) n++; return n; } }

        /// <summary>Where a hop that way ends: a place, Ashore, or Start if it can't be done.</summary>
        public int Landing(int side)
        {
            if (at == Ashore) return Start; int x = at == Start ? -1 : at % w, y = at == Start ? from : at / w; if (at == Start && side != Channels.E) return Start;
            for (int i = 1; i <= 2; i++)
            {
                if (side == Channels.N) y--; else if (side == Channels.E) x++; else if (side == Channels.S) y++; else x--;
                if (x == w && y == to && side == Channels.E) return Left == 0 ? Ashore : Start; if (x < 0 || y < 0 || x >= w || y >= h) return Start; if (Pad(y * w + x)) return y * w + x;
            }
            return Start;
        }
        public bool Stuck { get { if (at == Ashore) return false; for (int d = 0; d < 4; d++) if (Landing(d) != Start) return false; return true; } }

        /// <summary>Hops. Returns false if there is nowhere to land.</summary>
        public bool Hop(int side)
        {
            int land = Landing(side); if (land == Start) return false;
            if (at >= 0) { var d = Floating(at); if (d != null) d.sunk = true; else pads[at]--; } at = land; if (at == Ashore) return true; herbs[at] = false;
            foreach (var d in drift)
            {
                if (d.sunk) continue; int n = Channels.Step(d.cell, d.side, w, h); if (n < 0 || Pad(n)) { d.side = (d.side + 2) % 4; continue; }
                if (at == d.cell) { at = n; } d.cell = n;
            }
            return true;
        }

        public Pond Copy() { var p = new Pond { w = w, h = h, from = from, to = to, pads = (int[])pads.Clone(), herbs = (bool[])herbs.Clone(), at = at }; foreach (var d in drift) p.drift.Add(new Drift { cell = d.cell, side = d.side, sunk = d.sunk }); return p; }
        /// <summary>The pond as it is, in a word.</summary>
        public string Now { get { return Key(); } }
        /// <summary>The last Solve stopped looking before it had seen everything, so its null means nothing.</summary>
        public bool Unsure;
        string Key() { var b = new StringBuilder(); b.Append((char)(at + 40)); for (int i = 0; i < pads.Length; i++) b.Append((char)(65 + pads[i] * 2 + (herbs[i] ? 1 : 0))); foreach (var d in drift) b.Append((char)(d.sunk ? 33 : 40 + d.cell * 4 + d.side)); return b.ToString(); }

        /// <summary>A shortest way ashore from here with every herb (the sides to hop to); null if there is none any more.</summary>
        public List<int> Solve(int most = 400000)
        {
            var seen = new HashSet<string> { Key() }; var q = new Queue<KeyValuePair<Pond, string>>(); q.Enqueue(new KeyValuePair<Pond, string>(Copy(), ""));
            while (q.Count > 0 && seen.Count < most)
            {
                var c = q.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    if (c.Key.Landing(d) == Start) continue; var n = c.Key.Copy(); n.Hop(d); string way = c.Value + d; if (n.at == Ashore) { var l = new List<int>(); foreach (char a in way) l.Add(a - '0'); return l; }
                    if (seen.Add(n.Key())) q.Enqueue(new KeyValuePair<Pond, string>(n, way));
                }
            }
            Unsure = q.Count > 0; return null;
        }
    }

    /// <summary>One garden: its channels, its pond, and a way through both.</summary>
    public class Garden
    {
        public Channels channels; public Pond pond; public List<int> slides = new List<int>(), hops = new List<int>();

        /// <summary>Reads Resources/Hearth/Garden/gardens.txt (written by Tools/garden/make.cs).</summary>
        public static List<Garden> Read(string text)
        {
            var l = new List<Garden>(); Garden g = null; int row = 0; bool wet = false;
            foreach (var line in text.Split('\n'))
            {
                var a = line.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (a.Length == 0 || a[0][0] == '#') continue;
                if (a[0] == "garden") { g = new Garden { channels = new Channels { w = int.Parse(a[1]), h = int.Parse(a[2]) } }; g.channels.tiles = new int[g.channels.w * g.channels.h]; g.channels.stuck = new bool[g.channels.tiles.Length]; l.Add(g); row = 0; wet = false; }
                else if (a[0] == "spring" || a[0] == "bed") (a[0] == "bed" ? g.channels.beds : g.channels.springs).Add(new Channels.End { side = int.Parse(a[1]), at = int.Parse(a[2]), kind = int.Parse(a[3]) });
                else if (a[0] == "pond") { g.pond = new Pond { w = int.Parse(a[1]), h = int.Parse(a[2]), from = int.Parse(a[3]), to = int.Parse(a[4]) }; g.pond.pads = new int[g.pond.w * g.pond.h]; g.pond.herbs = new bool[g.pond.pads.Length]; row = 0; wet = true; }
                else if (a[0] == "slides") for (int i = 1; i < a.Length; i++) g.slides.Add(int.Parse(a[i]));
                else if (a[0] == "hops") for (int i = 1; i < a.Length; i++) g.hops.Add(int.Parse(a[i]));
                else if (a[0] == "row")
                {
                    for (int x = 1; x < a.Length; x++)
                    {
                        string t = a[x]; int c = row * (wet ? g.pond.w : g.channels.w) + x - 1;
                        if (!wet) { g.channels.stuck[c] = t.EndsWith("*"); g.channels.tiles[c] = t == "_" ? Channels.Gap : int.Parse(t.TrimEnd('*')); continue; }
                        int s = "^>v<".IndexOf(t[0]); if (s >= 0) g.pond.drift.Add(new Pond.Drift { cell = c, side = s }); else if (t != ".") { g.pond.pads[c] = t[0] - '0'; g.pond.herbs[c] = t.EndsWith("h"); }
                    }
                    row++;
                }
            }
            return l;
        }
        public string Write()
        {
            var b = new StringBuilder(); var c = channels; b.Append("garden " + c.w + " " + c.h + "\n"); foreach (var s in c.springs) b.Append("spring " + s.side + " " + s.at + " " + s.kind + "\n"); foreach (var s in c.beds) b.Append("bed " + s.side + " " + s.at + " " + s.kind + "\n");
            for (int y = 0; y < c.h; y++) { b.Append("row"); for (int x = 0; x < c.w; x++) { int i = y * c.w + x; b.Append(" " + (c.tiles[i] == Channels.Gap ? "_" : c.tiles[i] + (c.stuck[i] ? "*" : ""))); } b.Append("\n"); } b.Append("slides " + string.Join(" ", slides) + "\n");
            b.Append("pond " + pond.w + " " + pond.h + " " + pond.from + " " + pond.to + "\n"); for (int y = 0; y < pond.h; y++) { b.Append("row"); for (int x = 0; x < pond.w; x++) { int i = y * pond.w + x; var d = pond.Floating(i); b.Append(" " + (d != null ? "^>v<"[d.side].ToString() : pond.pads[i] == 0 ? "." : pond.pads[i] + (pond.herbs[i] ? "h" : ""))); } b.Append("\n"); } b.Append("hops " + string.Join(" ", hops) + "\n"); return b.ToString();
        }
    }
}
