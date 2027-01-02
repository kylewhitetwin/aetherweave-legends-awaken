// Makes the ten gardens of Thirsty Garden, each solved before it goes in.
// Takes about ten minutes.
//   mcs -optimize -out:/tmp/make.exe Tools/garden/make.cs Assets/Aetherweave/Scripts/Runtime/Core/GardenPuzzles.cs && mono /tmp/make.exe > Assets/Aetherweave/Resources/Hearth/Garden/gardens.txt
using System; using System.Collections.Generic; using Aetherweave;
class Make
{
    static Random R;
    static Channels Solved(int w, int h, int springs, int beds, int cacti, int stones)
    {
        var c = new Channels { w = w, h = h, tiles = new int[w * h], stuck = new bool[w * h] }; var used = new HashSet<int>();
        Func<int, Channels.End> end = kind => { for (int i = 0; i < 99; i++) { int s = R.Next(4), a = R.Next(s % 2 == 0 ? w : h); if (used.Add(s * 10 + a)) return new Channels.End { side = s, at = a, kind = kind }; } return null; };
        for (int i = 0; i < springs; i++) { var e = end(i); e.side = e.side == 1 ? 3 : e.side == 2 ? 0 : e.side; e.at = Math.Min(e.at, (e.side == 0 ? w : h) - 1); used.Add(e.side * 10 + e.at); if (i == 1 && e.side == c.springs[0].side && Math.Abs(e.at - c.springs[0].at) < 2) return null; c.springs.Add(e); }
        for (int i = 0; i < beds; i++) c.beds.Add(end(i % springs)); foreach (var b in c.beds) foreach (var s in c.springs) if (b.side == s.side && b.at == s.at) return null;
        int hole = R.Next(w * h); c.tiles[hole] = Channels.Gap; var owner = new int[w * h]; for (int i = 0; i < owner.Length; i++) owner[i] = -1; owner[hole] = 99;
        for (int i = 0; i < stones; i++) { int s = R.Next(w * h); if (owner[s] != -1) return null; c.stuck[s] = true; if (R.Next(2) == 0) owner[s] = 98; }   // half of them have a channel
        foreach (var s in c.springs) { int a = c.Beside(s); if (owner[a] != -1) return null; owner[a] = s.kind; c.tiles[a] |= 1 << s.side; }
        foreach (var b in c.beds)
        {   // a winding way from what is wet already
            int goal = c.Beside(b); if (owner[goal] != -1 && owner[goal] != b.kind) return null; var from = new int[w * h]; var cost = new double[w * h]; for (int i = 0; i < cost.Length; i++) { cost[i] = owner[i] == b.kind ? R.NextDouble() * 3 : 1e9; from[i] = -1; }
            var weight = new double[w * h]; for (int i = 0; i < weight.Length; i++) weight[i] = .2 + R.NextDouble() * 3; bool more = true;
            while (more) { more = false; for (int i = 0; i < cost.Length; i++) if (cost[i] < 1e8) for (int d = 0; d < 4; d++) { int n = Channels.Step(i, d, w, h); if (n < 0 || owner[n] != -1) continue; if (cost[i] + weight[n] < cost[n] - 1e-9) { cost[n] = cost[i] + weight[n]; from[n] = d; more = true; } } }
            if (cost[goal] > 1e8) return null; for (int a = goal; owner[a] != b.kind;) { int d = from[a], p = Channels.Step(a, (d + 2) % 4, w, h); owner[a] = b.kind; c.tiles[a] |= 1 << (d + 2) % 4; c.tiles[p] |= 1 << d; a = p; } c.tiles[goal] |= 1 << b.side;
        }
        int[] others = { 5, 10, 3, 6, 12, 9, 7, 14, 0, 5, 10, 3, 9 }; for (int i = 0; i < owner.Length; i++) if (owner[i] == -1) c.tiles[i] = others[R.Next(others.Length)];
        for (int i = 0; i < owner.Length; i++) { int t = c.tiles[i]; if (t > 0 && (t & (t - 1)) == 0) return null; }
        for (int i = 0; i < cacti; i++) { var e = end(Channels.Cactus); foreach (var s in c.springs) if (e.side == s.side && e.at == s.at) return null; c.beds.Add(e); } return c.Done ? c : null;
    }
    static Channels Water(int w, int h, int springs, int beds, int cacti, int stones, int best, out List<int> way)
    {
        for (int t = 0; ; t++)
        {
            var c = Solved(w, h, springs, beds, cacti, stones); if (c == null) continue; int last = -1; for (int i = 0; i < (best > 12 ? best * 2 : best * 5) + 20; i++) { int hole = c.Hole, n = Channels.Step(hole, R.Next(4), w, h); if (n < 0 || n == last || c.stuck[n]) continue; c.Slide(n); last = hole; }
            way = c.Solve(w > 4 ? 250000 : best > 12 ? 60000 : 500000); if (way == null || (best > 12 ? way.Count < best || way.Count > best + 4 : way.Count != best)) continue; var f = c.Flow(); int wet = 0; foreach (int k in f.kind) if (k > 0) wet++; if (wet == 0) continue;   // something runs from the start
            if (cacti > 0) { var free = c.Copy(); free.beds.RemoveAll(b => b.kind == Channels.Cactus); var s = free.Solve(best > 12 ? 250000 : 500000); if (s != null && s.Count == best) continue; }   // the cactus must matter
            return c;
        }
    }
    static Pond Lilies(int w, int h, int herbs, int big, int drifting, double easy, double hard, int longest, out List<int> way)
    {
        for (; ; )
        {
            var p = new Pond { w = w, h = h, from = R.Next(h), to = R.Next(h), pads = new int[w * h], herbs = new bool[w * h] }; double dense = .55 + .25 * R.NextDouble(); var l = new List<int>(); for (int i = 0; i < w * h; i++) if (R.NextDouble() < dense) { p.pads[i] = 1; l.Add(i); }
            way = null; if (l.Count < herbs + big + drifting + 3) continue; for (int i = l.Count - 1; i > 0; i--) { int j = R.Next(i + 1), a = l[i]; l[i] = l[j]; l[j] = a; }
            for (int i = 0; i < herbs; i++) p.herbs[l[i]] = true; for (int i = 0; i < big; i++) p.pads[l[herbs - 1 + i]] = 2; for (int i = 0; i < drifting; i++) { int c = l[herbs + big + i]; p.pads[c] = 0; p.drift.Add(new Pond.Drift { cell = c, side = R.Next(4) }); }
            way = p.Solve(60000); if (way == null || way.Count < longest) continue; var q = p.Copy(); bool rode = false, twice = big == 0; var was = new HashSet<int>(); foreach (int d in way) { q.Hop(d); if (q.at >= 0 && q.Floating(q.at) != null) rode = true; if (q.at >= 0 && !was.Add(q.at)) twice = true; } if (drifting > 0 && !rode || !twice) continue;
            int won = 0; for (int g = 0; g < 400; g++) { var t = p.Copy(); while (!t.Stuck && t.at != Pond.Ashore) { int d = R.Next(4); t.Hop(d); } if (t.at == Pond.Ashore) won++; } double rate = won / 400.0; if (rate > easy || rate < hard) continue;
            bool moved = false; foreach (var d in p.drift) { var n = Channels.Step(d.cell, d.side, w, h); if (n >= 0 && !p.Pad(n)) moved = true; } if (drifting > 0 && !moved) continue; return p;
        }
    }
    static void Main(string[] only)   // a garden's number and a seed make just that one
    {
        //        w h springs beds cacti stones slides | pond w h herbs big drifting, a random player wins between, hops at least
        var a = new double[][] { new double[]{3,3,1,1,0,0,3, 4,3,1,0,0,.6,.25,5}, new double[]{3,3,1,1,0,0,6, 4,3,2,0,0,.3,.08,6}, new double[]{3,3,1,2,0,0,8, 5,3,2,0,0,.15,.04,8}, new double[]{4,4,1,2,0,1,8, 5,4,2,2,0,.1,.02,9}, new double[]{4,4,1,2,0,2,10, 5,4,3,2,0,.05,.01,10}, new double[]{4,4,1,3,0,2,11, 6,4,3,3,0,.03,.004,12}, new double[]{4,4,1,2,1,1,11, 5,4,2,0,2,.06,.01,8}, new double[]{4,4,2,2,0,1,12, 6,4,3,1,2,.03,.004,10}, new double[]{4,4,2,3,1,1,13, 6,5,3,2,3,.02,.002,12}, new double[]{5,5,2,3,1,2,14, 6,5,4,3,3,.012,.002,15} };
        Console.WriteLine("# Thirsty Garden's ten gardens, made and solved by Tools/garden/make.cs (the format is read in Core/GardenPuzzles.cs)");
        for (int i = 0; i < a.Length; i++)
        {
            if (only.Length > 0 && int.Parse(only[0]) != i + 1) continue; R = new Random(only.Length > 1 ? int.Parse(only[1]) : i == 8 ? 3 : i == 9 ? 1 : 2027 + i * 31); var s = a[i]; var g = new Garden(); g.channels = Water((int)s[0], (int)s[1], (int)s[2], (int)s[3], (int)s[4], (int)s[5], (int)s[6], out g.slides); Console.Error.Write("garden " + (i + 1) + " water,"); g.pond = Lilies((int)s[7], (int)s[8], (int)s[9], (int)s[10], (int)s[11], s[12], s[13], (int)s[14], out g.hops); Console.Error.WriteLine(" pond " + g.hops.Count + " hops"); Console.WriteLine(g.Write());
        }
    }
}
