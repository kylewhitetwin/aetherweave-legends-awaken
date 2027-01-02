using System;
using System.Collections.Generic;
using System.Globalization;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Nilo's Mural at the Dawn Mural (Kyle, 1 Jan 2027), the calm one: six pictures sketched on the plaster in patches, each with the Maya number of
    /// its paint pot. No clock, no score, no way to lose; a picture stays as you left it. What is painted, what hangs in Your Room, and the day's
    /// bond. MuralPaint below has the patches, MuralScreen draws it. Each picture hides one small thing: nobody in the game says so.
    /// </summary>
    public static class NilosMural
    {
        /// <summary>The pictures' size, and how large the small ones are (Resources/Hearth/Mural, drawn by Tools/art/mural/stand_ins.py).</summary>
        public const int Wide = 1280, High = 800, SmallWide = 320, SmallHigh = 200;

        public class Picture { public string id, title, hello, done; }
        [NoAutoStaticsCleanup] static readonly Picture[] pictures =
        {
            new Picture { id = "marigold", title = "The Marigold", hello = "Orange in the middle, yellow on the tips. You remember.", done = "Ha! It's already turning to face the sun." },
            new Picture { id = "dragonfly", title = "The Blue Dragonfly", hello = "He held still for me once. Now hold still for him.", done = "There. Now he can stay." },
            new Picture { id = "turkey", title = "The Proud Turkey", hello = "Give him every feather. He'll know if you skip one.", done = "Look at that chest. He thinks he painted himself." },
            new Picture { id = "ring", title = "The Ring's Shadow", hello = "A month I've chased that circle. Your turn.", done = "Perfect. Don't breathe. ...Perfect." },
            new Picture { id = "gate", title = "The Old Market Gate", hello = "My teacher painted this gate. I kept it in my head.", done = "That's how it was. Even the baskets. ...Thank you." },
            new Picture { id = "sunrise", title = "Eleven Yellows", hello = "All eleven. Don't tell me they look the same.", done = "Every one of them. Stand back. Look at it!" },
        };
        /// <summary>What he says now and then while you paint; the middle one at the half.</summary>
        [NoAutoStaticsCleanup] public static readonly string[] Asides = { "No hurry. The wall isn't going anywhere.", "Let it soak. Plaster gets thirsty.", "Halfway! I think. I don't count.", "Ooh. Do that again.", "I'm not looking. ...I'm looking." };

        public static List<Picture> All { get { return new List<Picture>(pictures); } }
        public static Picture Of(string id) { return Array.Find(pictures, p => p.id == id); }
        /// <summary>Nilo himself, if you have him: without him nobody mixes the paint.</summary>
        public static CharacterData Nilo { get { return Game.OwnedCharacters().Find(c => Game.Card(c.id) == "nilo"); } }

        // ---------- what the files say ----------

        public class Pot { public string name; public Color32 colour; }
        /// <summary>A patch: its pot (from 0), where its number goes (from the picture's top left) and the room there is around it.</summary>
        public class Patch { public int pot, x, y, room; }
        public class Sheet { public List<Pot> pots = new List<Pot>(); public List<Patch> patches = new List<Patch>(); }

        public static Sheet Read(string text)
        {
            var s = new Sheet();
            foreach (var l in text.Split('\n'))
            {
                var w = l.Trim().Split(' '); if (w.Length < 3) continue;
                if (w[0] == "pot") { int c = int.Parse(w[2].TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture); s.pots.Add(new Pot { name = w[1].Replace('_', ' '), colour = new Color32((byte)(c >> 16), (byte)(c >> 8 & 255), (byte)(c & 255), 255) }); }
                else if (w[0] == "patch" && w.Length >= 5) s.patches.Add(new Patch { pot = int.Parse(w[1]) - 1, x = int.Parse(w[2]), y = int.Parse(w[3]), room = int.Parse(w[4]) });
            }
            return s;
        }

        // ---------- what you have painted ----------

        static List<MuralSave> Walls
        {
            get
            {
                if (GameLab.On) { if (GameLab.Murals == null) GameLab.Murals = new List<MuralSave>(); return GameLab.Murals; }
                if (Game.Save.murals == null) Game.Save.murals = new List<MuralSave>(); return Game.Save.murals;
            }
        }
        static MuralSave Wall(string id) { return Walls.Find(w => w.id == id); }

        /// <summary>Which of its patches are painted.</summary>
        public static bool[] Painted(string id, int patches)
        {
            var b = new bool[patches]; var w = Wall(id); if (w == null) return b;
            for (int i = 0; i < patches; i++) b[i] = w.done || (w.painted != null && i < w.painted.Length && w.painted[i] == '1'); return b;
        }
        public static bool Started(string id) { var w = Wall(id); return w != null && !w.done && w.painted != null && w.painted.IndexOf('1') >= 0; }
        public static bool Done(string id) { var w = Wall(id); return w != null && w.done; }
        /// <summary>The first is open, and finishing one opens the next. All are in the lab.</summary>
        public static bool Open(string id) { int i = Array.FindIndex(pictures, p => p.id == id); return i == 0 || (i > 0 && (GameLab.On || Done(pictures[i - 1].id))); }

        /// <summary>Keeps the wall as it is now.</summary>
        public static void Keep(string id, bool[] painted)
        {
            var w = Wall(id); if (w == null) Walls.Add(w = new MuralSave { id = id }); if (w.done) return;
            var c = new char[painted.Length]; for (int i = 0; i < c.Length; i++) c[i] = painted[i] ? '1' : '0'; w.painted = new string(c); if (!GameLab.On) Game.Commit();
        }

        /// <summary>The bond with Nilo for the day's first finished picture.</summary>
        public const int PictureBond = 30;
        public static string Finish(string id)
        {
            var w = Wall(id); if (w == null) Walls.Add(w = new MuralSave { id = id }); if (w.done) return ""; w.done = true; w.painted = ""; if (GameLab.On) return "";
            string says = ""; var c = Nilo;
            if (c != null && Game.Save.muralDay != Game.Today)
            {
                Game.Save.muralDay = Game.Today; var own = Game.Owned(c.id);
                if (own != null && own.bond < Game.BondCap(own.id)) { bool up = Game.AddBond(c.id, PictureBond); says = "+" + PictureBond + " bond with " + c.ShortName + (up ? ". It rose to " + own.bond + "!" : "."); }
            }
            Game.Commit(); return says;
        }

        // ---------- in Your Room ----------

        /// <summary>The finished picture that stands in Your Room, or null.</summary>
        public static Picture Shown { get { var s = Game.Save.muralShown; return !string.IsNullOrEmpty(s) && Game.Save.murals != null && Game.Save.murals.Exists(w => w.id == s && w.done) ? Of(s) : null; } }
        public static void Show(string id) { if (GameLab.On || (id != "" && !Done(id))) return; Game.Save.muralShown = id; Game.Commit(); }
        /// <summary>The next finished picture after this one (round again from the first).</summary>
        public static Picture After(string id) { int i = Array.FindIndex(pictures, p => p.id == id); for (int n = 1; n <= pictures.Length; n++) { var p = pictures[(i + n + pictures.Length) % pictures.Length]; if (Done(p.id)) return p; } return null; }
    }

    /// <summary>
    /// The patches of one picture and the paint running into them (no Unity objects, for the tests). Pixels are counted along the rows of the map it
    /// is given, whichever way up that is.
    /// </summary>
    public class MuralPaint
    {
        public readonly int w, h, patches; readonly byte[] map; readonly int[] start, pixels;   // the pixels of patch i are pixels[start[i] .. start[i + 1]]

        /// <summary>map: for each pixel its patch, from 1.</summary>
        public MuralPaint(byte[] map, int w, int h, int patches)
        {
            this.map = map; this.w = w; this.h = h; this.patches = patches; start = new int[patches + 2]; pixels = new int[map.Length];
            foreach (var b in map) if (b >= 1 && b <= patches) start[b]++; for (int i = 1; i <= patches; i++) start[i] += start[i - 1];   // start[i] is now the end of patch i - 1
            var at = new int[patches + 1]; for (int i = 0; i < map.Length; i++) { int b = map[i]; if (b >= 1 && b <= patches) pixels[start[b - 1] + at[b]++] = i; }
        }

        public int Size(int patch) { return start[patch + 1] - start[patch]; }
        public void Each(int patch, Action<int> with) { for (int i = start[patch]; i < start[patch + 1]; i++) with(pixels[i]); }
        /// <summary>The patch at a place, or -1 off the picture.</summary>
        public int At(int x, int y) { return x < 0 || y < 0 || x >= w || y >= h ? -1 : map[y * w + x] - 1; }

        /// <summary>The nearest patch that is wanted, no further than reach from the finger; -1 if there is none. Where it was met comes back in x and y.</summary>
        public int Near(ref int x, ref int y, float reach, Func<int, bool> wanted)
        {
            int p = At(x, y); if (p >= 0 && wanted(p)) return p; int best = -1, bx = x, by = y, r = Mathf.CeilToInt(reach); float least = reach * reach + 0.01f;
            for (int dy = -r; dy <= r; dy += 2) for (int dx = -r; dx <= r; dx += 2) { float d = dx * dx + dy * dy; if (d >= least) continue; p = At(x + dx, y + dy); if (p < 0 || !wanted(p)) continue; least = d; best = p; bx = x + dx; by = y + dy; }
            x = bx; y = by; return best;
        }

        /// <summary>Paint running into one patch from where you touched it.</summary>
        public class Flow
        {
            public int patch; internal int[] order, until; internal int sent; internal float age;
            /// <summary>All of it is painted.</summary>
            public bool Done { get { return sent >= order.Length; } }
        }

        /// <summary>How much later the paint comes to a pixel than it would in a perfect circle; worked out once, since a patch has up to half a million.</summary>
        [NoAutoStaticsCleanup] static readonly byte[] uneven = Uneven();
        static byte[] Uneven() { var b = new byte[128 * 128]; const double t = Math.PI * 2 / 128; for (int i = 0; i < b.Length; i++) { int px = i & 127, py = i >> 7; b[i] = (byte)Math.Round(12 + 7 * Math.Sin(2 * t * px + 2 * Math.Sin(t * py)) + 5 * Math.Sin(3 * t * py + t * px)); } return b; }

        /// <summary>Starts at a place in or beside the patch. The edge of the paint is a little uneven.</summary>
        public Flow Pour(int patch, int x, int y)
        {
            int n = Size(patch), from = start[patch], most = 0; var far = new int[n];
            for (int i = 0; i < n; i++) { int p = pixels[from + i], px = p % w, py = p / w; int dx = px - x, dy = py - y, d = (int)Math.Sqrt(dx * dx + dy * dy) + uneven[(py & 127) << 7 | (px & 127)]; far[i] = d; if (d > most) most = d; }
            var until = new int[most + 1]; foreach (var d in far) until[d]++; for (int i = 1; i <= most; i++) until[i] += until[i - 1];
            var order = new int[n]; var left = (int[])until.Clone(); for (int i = n - 1; i >= 0; i--) order[--left[far[i]]] = pixels[from + i];
            return new Flow { patch = patch, order = order, until = until };
        }

        /// <summary>The same way once more, so many seconds later: how the wet paint dries (Kyle, 2 Jan 2027).</summary>
        public Flow Again(Flow f, float later) { return new Flow { patch = f.patch, order = f.order, until = f.until, age = f.age - later }; }

        /// <summary>How far the paint has run after some seconds: slowly at first.</summary>
        public static float Reach(float age) { return 130f * age + 620f * age * age; }

        /// <summary>Lets it run on; each newly painted pixel goes to with. Returns true if there were any.</summary>
        public bool Run(Flow f, float dt, Action<int> with)
        {
            f.age += dt; if (f.age < 0f) return false; int r = Mathf.FloorToInt(Reach(f.age)), to = r >= f.until.Length ? f.order.Length : f.until[r]; if (to <= f.sent) return false;
            for (int i = f.sent; i < to; i++) with(f.order[i]); f.sent = to; return true;
        }
    }
}
