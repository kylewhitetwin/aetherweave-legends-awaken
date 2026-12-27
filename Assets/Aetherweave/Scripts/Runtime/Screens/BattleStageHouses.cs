using UnityEngine;

namespace Aetherweave
{
    /// <summary>The town houses the battle places share (the city itself, and the island city behind the causeway).</summary>
    public abstract partial class StagePlace
    {
        /// <summary>What a town is painted with. night is the glowing window; null keeps every window dark.</summary>
        protected class HousePaint
        {
            public Material wallA, wallB, trim, wood, window, night, door;
            /// <summary>How many windows glow, 0 to 1.</summary>
            public float lit;
            /// <summary>How far from the camera a window still glows: past it the air has swallowed the house, and lit windows hung in the sky (owner's screenshot, 27 Dec).</summary>
            public float reach = 999f;
            public bool Glows(Vector3 at, float roll) { return night != null && roll < lit && (at - RestCamera).magnitude < reach; }
        }

        /// <summary>The usual paints: cream and ochre plaster, red (or another colour) trim, the painted windows and doors.</summary>
        protected HousePaint TownPaint(Color a, Color b, Color trim, float lit, bool plainTrim = false)
        {
            var p = new HousePaint
            {
                wallA = Mat("plaster_wall", a, a, 0.06f, 0f, 0.6f), wallB = Mat("plaster_wall", b, b, 0.06f, 0f, 0.6f),
                // the red comes from its own painting; any other colour is painted over plaster
                trim = Mat(plainTrim ? "plaster_wall" : "roof_red", plainTrim ? trim : new Color(0.66f, 0.20f, 0.14f), trim, 0.1f, 0f, 0.5f), wood = Mat("wood_planks", new Color(0.42f, 0.29f, 0.19f), new Color(0.72f, 0.62f, 0.54f), 0.06f, 0f, 0.8f),
                window = Mat("window", new Color(0.16f, 0.14f, 0.15f), new Color(0.80f, 0.78f, 0.76f), 0.2f, 0f, 0f), door = Mat("door_wood_carved", new Color(0.36f, 0.22f, 0.14f), new Color(0.82f, 0.74f, 0.66f), 0.08f, 0f, 0f), lit = lit,
                reach = FogStart + (FogEnd - FogStart) * 0.6f
            };
            var t = CityTex.Load("window_night");
            if (lit > 0f) p.night = Unlit(t != null ? (Texture)t : SoftDotTexture(), t != null ? new Color(1f, 0.92f, 0.80f) : new Color(1f, 0.72f, 0.34f), 2003);
            return p;
        }

        /// <summary>A town on isles seen across the water, as IslandCity lays it out (isles are centre x, z, width, depth; roads run
        /// from x, z to x, z with a width) but with real houses: windows, doors, cornices, some lit after dark. It goes into the place's own builders, so stone, grass and wood cost nothing more.</summary>
        protected void TownOnIsles(Near k, Material stone, Material green, float[,] isles, float[,] roads, int seed, float least, float most, HousePaint p)
        {
            foreach (var m in new[] { p.wallA, p.wallB, p.trim, p.window }) k.flat.Add(m);      // too far off to cast
            if (p.night != null) k.flat.Add(p.night);
            var r = new System.Random(seed); int n = seed;
            for (int i = 0; i < isles.GetLength(0); i++)
            {
                var c = new Vector3(isles[i, 0], 0f, isles[i, 1]); float iw = isles[i, 2], id = isles[i, 3], yaw = (float)(r.NextDouble() * 12.0 - 6.0);
                var q = Quaternion.Euler(0f, 30f + yaw, 0f);
                k[stone].Box(c + new Vector3(0f, -0.3f, 0f), new Vector3(iw + 1.2f, 1f, id + 1.2f), q, 2.4f);
                k[green].Box(c + new Vector3(0f, 0.22f, 0f), new Vector3(iw, 0.1f, id), q, 3f);
                bool temple = i % 3 == 1;
                for (float lz = -id * 0.5f + 2.2f; lz < id * 0.5f - 1.4f; lz += 5f)
                    for (float lx = -iw * 0.5f + 0.5f; ;)
                    {
                        float w = 3.2f + (float)r.NextDouble() * 2.2f, h = least + (float)r.NextDouble() * (most - least); n++;
                        if (lx + w > iw * 0.5f - 0.3f) break;
                        if (r.NextDouble() > 0.12 && !(temple && Mathf.Abs(lx + w * 0.5f) < 5f)) House(k, p, c + new Vector3(0f, 0.25f, 0f) + q * new Vector3(lx + w * 0.5f, 0f, lz), yaw, w, h, 3.2f, n, 1);
                        lx += w + 0.15f + (float)r.NextDouble() * 0.9f;
                    }
                if (temple) SmallTemple(k, stone, p, c + new Vector3(0f, 0.25f, 0f), yaw, 8.4f, 3, 0.8f);
            }
            for (int i = 0; i < roads.GetLength(0); i++) Causeway(k[stone], new Vector3(roads[i, 0], 0f, roads[i, 1]), new Vector3(roads[i, 2], 0f, roads[i, 3]), roads[i, 4]);
        }

        /// <summary>
        /// A flat-roofed plaster house: a painted foot and cornice, windows, a door, beam ends; some have a second storey set back.
        /// at is the middle of its foot; it looks toward the camera, turned by yaw. near 2 has everything, 1 no parapet or beams,
        /// 0 only walls, cornice and windows.
        /// </summary>
        protected static void House(Near k, HousePaint p, Vector3 at, float yaw, float w, float h, float d, int seed, int near)
        {
            var q = Quaternion.Euler(0f, 30f + yaw, 0f);
            var wall = k[Hash(seed * 1.31f) < 0.58f ? p.wallA : p.wallB];
            var up = new Vector3(0f, 1f, 0f);
            wall.Box(at + up * (h * 0.5f), new Vector3(w, h, d), q, 3f);
            bool upper = Hash(seed * 2.17f) < 0.38f && near > 0;
            // the foot is painted on some, the cornice on all
            if (Hash(seed * 3.7f) < 0.6f && near > 0) k[p.trim].Box(at + up * 0.32f, new Vector3(w + 0.05f, 0.64f, d + 0.05f), q, 2f, false, false);
            k[p.trim].Box(at + up * (h - 0.05f), new Vector3(w + 0.22f, 0.24f, d + 0.22f), q, 2f);
            if (near > 0)
            {
                // the roof itself, a step down behind a low parapet
                wall.Box(at + up * (h + 0.10f), new Vector3(w - 0.1f, 0.06f, d - 0.1f), q, 3f);
                if (near > 1)
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        wall.Box(at + up * (h + 0.24f) + q * new Vector3(0f, 0f, s * (d * 0.5f - 0.09f)), new Vector3(w, 0.36f, 0.18f), q, 3f);
                        wall.Box(at + up * (h + 0.24f) + q * new Vector3(s * (w * 0.5f - 0.09f), 0f, 0f), new Vector3(0.18f, 0.36f, d - 0.36f), q, 3f);
                    }
                    int beams = Mathf.Max(3, Mathf.RoundToInt(w / 0.8f));
                    for (int i = 0; i < beams; i++) k[p.wood].Box(at + up * (h - 0.42f) + q * new Vector3((i + 0.5f) / beams * w - w * 0.5f, 0f, -d * 0.5f - 0.10f), new Vector3(0.15f, 0.15f, 0.24f), q, 1f);
                }
            }
            float front = -d * 0.5f - 0.03f, doorAt = (Hash(seed * 4.3f) - 0.5f) * (w - 1.9f);
            var right = q * new Vector3(1f, 0f, 0f);
            if (near > 0)
            {
                k[p.trim].Box(at + up * 1.0f + q * new Vector3(doorAt, 0f, front + 0.02f), new Vector3(1.34f, 2.02f, 0.10f), q, 2f);
                k[p.door].Card(at + q * new Vector3(doorAt, 0f, front - 0.05f), 1.02f, 1.84f, right, Vector2.zero, Vector2.one);
            }
            int floors = h > 3.7f ? 2 : 1, across = Mathf.Max(1, Mathf.FloorToInt(w / 1.7f));
            for (int f = 0; f < floors; f++)
                for (int i = 0; i < across; i++)
                {
                    float x = (i + 0.5f) / across * w - w * 0.5f, y = floors == 2 && f == 1 ? h * 0.60f : Mathf.Min(h * 0.42f, 1.25f), size = Mathf.Min(0.86f, h * 0.27f);
                    if (near > 0 && f == 0 && Mathf.Abs(x - doorAt) < 1.15f) continue;
                    bool glow = p.Glows(at, Hash(seed * 5.9f + i * 1.7f + f * 3.1f));
                    k[glow ? p.night : p.window].Card(at + up * y + q * new Vector3(x, 0f, front - (glow ? 0.03f : 0f)), size, size, right, Vector2.zero, Vector2.one);
                }
            if (!upper) return;
            float uw = w * 0.52f, ud = d * 0.6f, uh = Mathf.Min(2.1f, h * 0.55f), ux = (Hash(seed * 6.1f) < 0.5f ? -1f : 1f) * w * 0.2f;
            var u = at + up * h + q * new Vector3(ux, 0f, d * 0.12f);
            wall.Box(u + up * (uh * 0.5f), new Vector3(uw, uh, ud), q, 3f);
            k[p.trim].Box(u + up * uh, new Vector3(uw + 0.2f, 0.2f, ud + 0.2f), q, 2f);
            k[p.Glows(at, Hash(seed * 7.7f)) ? p.night : p.window].Card(u + up * (uh * 0.32f) + q * new Vector3(0f, 0f, -ud * 0.5f - 0.05f), 0.8f, 0.8f, right, Vector2.zero, Vector2.one);
        }

        /// <summary>A small stepped temple with its shrine on top, three to five steps, a stair down the front.</summary>
        protected static void SmallTemple(Near k, Material stone, HousePaint p, Vector3 at, float yaw, float wide, int steps, float rise)
        {
            var q = Quaternion.Euler(0f, 30f + yaw, 0f); var up = new Vector3(0f, 1f, 0f); float cut = wide * 0.62f / steps;
            for (int i = 0; i < steps; i++)
            {
                float w = wide - i * cut;
                k[stone].Box(at + up * ((i + 0.5f) * rise), new Vector3(w, rise, w * 0.86f), q, 2.4f);
                k[p.trim].Box(at + up * ((i + 1f) * rise - 0.09f), new Vector3(w + 0.12f, 0.18f, w * 0.86f + 0.12f), q, 2f);
                k[p.wallA].Box(at + up * ((i + 0.5f) * rise) + q * new Vector3(0f, 0f, -w * 0.43f - 0.3f), new Vector3(wide * 0.2f, rise, 0.9f), q, 2f);
            }
            float top = steps * rise, sw = wide * 0.27f;
            k[p.wallA].Box(at + up * (top + sw * 0.35f), new Vector3(sw, sw * 0.7f, sw * 0.8f), q, 2f);
            k[p.trim].Box(at + up * (top + sw * 0.78f), new Vector3(sw * 1.14f, sw * 0.2f, sw * 0.92f), q, 2f);
        }
    }
}
