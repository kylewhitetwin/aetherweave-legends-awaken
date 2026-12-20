using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The 3D Lodge's houses, built in code in the style of the lake city: a stone base course, plaster walls,
    /// doors and windows framed with stone jambs and wooden lintels, beam ends under the roof line, a fret
    /// cornice, a flat roof terrace behind a low parapet with red coping and stepped merlons, and now and then a
    /// second storey, an outside stair, a canopy or a potted plant up top.
    /// Detail: 0 far (shape, roof and parapet only), 1 middle (adds cornice, beams, doors and windows),
    /// 2 near (adds merlons, roof-terrace things, upper storeys and stairs). Settings.LodgeQuality picks the level.
    /// </summary>
    public partial class LodgeCityScreen
    {
        int Quality => Settings.LodgeQuality;

        Material winDayMat, winNightMat, winDarkMat, doorPlainMat;

        Material WindowMat()
        {
            bool night = tod == Tod.Night;
            var t = night ? (CityTex.Load("window_night") ?? CityTex.Load("window")) : CityTex.Load("window");
            if (t == null)
            {
                if (winDarkMat == null) winDarkMat = Lit(null, night ? C(255, 190, 110) : C(40, 30, 26));
                return winDarkMat;
            }
            if (night) { if (winNightMat == null) winNightMat = Unlit(t, Color.white, 2000); return winNightMat; }
            if (winDayMat == null) winDayMat = Lit(t, Color.white);
            return winDayMat;
        }

        /// <summary>A box in the parent's own space (so it turns with the house): x0..x1, y0..y1, z0..z1.</summary>
        GameObject LBlock(string name, Material mat, Transform parent, float x0, float x1, float y0, float y1, float z0, float z1, float uv = 2f, bool solid = false)
        {
            float w = x1 - x0, h = y1 - y0, d = z1 - z0;
            var go = Piece(name, Meshes.Box(w, h, d, uv), mat, parent);
            go.transform.localPosition = new Vector3((x0 + x1) * 0.5f, y0, (z0 + z1) * 0.5f);
            if (solid)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, h * 0.5f, 0); bc.size = new Vector3(w, h, d);
            }
            return go;
        }

        /// <summary>A flat panel in the parent's space, facing out of the front (local -z).</summary>
        GameObject LPanel(string name, Material mat, Transform parent, float x, float y0, float z, float w, float h)
        {
            var go = Piece(name, Meshes.Quad(w, h, 0f), mat, parent);
            go.transform.localPosition = new Vector3(x, y0, z);
            return go;
        }

        /// <summary>
        /// One house. front: the middle of its front wall at ground level; yaw turns it so the front faces
        /// (-sin yaw, 0, -cos yaw). w: width along the front, d: depth behind it, h: wall height.
        /// statics: where the parts that never move go (merged for speed); live: where swaying plants go.
        /// </summary>
        void House(Transform statics, Transform live, Vector3 front, float yaw, float w, float d, float h, Material wall, int seed, int detail, bool solid, bool stairOk = true)
        {
            var hs = new GameObject("House").transform;
            hs.SetParent(statics, false);
            hs.position = front;
            hs.rotation = Quaternion.Euler(0, yaw, 0);
            var rng = new System.Random(seed);
            float hw = w * 0.5f;

            // body, base course, roof slab, parapet with red coping
            LBlock("Walls", wall, hs, -hw, hw, 0f, h, 0f, d, 3f, solid);
            LBlock("BaseCourse", mStone, hs, -hw - 0.07f, hw + 0.07f, 0f, 0.45f, -0.07f, d + 0.07f, 2f);
            LBlock("RoofSlab", mStone, hs, -hw - 0.16f, hw + 0.16f, h, h + 0.14f, -0.16f, d + 0.16f, 2f);
            Parapet(hs, wall, -hw - 0.16f, hw + 0.16f, -0.16f, d + 0.16f, h + 0.14f, 0.5f);

            if (detail >= 1)
            {
                // the fret cornice wraps the top of the walls; beam ends poke out under the roof slab
                LBlock("Cornice", mFrieze, hs, -hw - 0.04f, hw + 0.04f, h - 0.7f, h - 0.1f, -0.04f, d + 0.04f, 0.6f);
                for (float x = -hw + 0.45f; x <= hw - 0.3f; x += 0.9f)
                    LBlock("Beam", mWood, hs, x - 0.09f, x + 0.09f, h - 0.06f, h + 0.12f, -0.5f, 0.2f, 1f);

                // the door (off-centre now and then) and a window either side when there's room
                float dx = w < 5f ? 0f : (float)(rng.NextDouble() - 0.5) * (w - 4.4f);
                DoorFrame(hs, dx);
                float wy = 2.3f;
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * (hw - 0.95f);
                    if (Mathf.Abs(x - dx) < 1.75f || w < 3.6f) continue;
                    WindowFrame(hs, x, wy);
                }
                if (h > 6.2f) WindowFrame(hs, dx, h - 2.3f);   // a tall house has a window above the door
            }

            if (detail >= 2)
            {
                // stepped merlons along the front parapet
                for (float x = -hw + 0.2f; x <= hw - 0.1f; x += 0.75f)
                {
                    LBlock("Merlon", wall, hs, x - 0.2f, x + 0.2f, h + 0.72f, h + 0.9f, -0.15f, 0.02f, 1f);
                    LBlock("MerlonTop", wall, hs, x - 0.11f, x + 0.11f, h + 0.9f, h + 1.08f, -0.15f, 0.02f, 1f);
                }

                int extra = rng.Next(4);
                float roofY = h + 0.14f;
                if (extra == 0 && d > 3.6f)
                {
                    // a second storey set back on the roof, with its own window, slab and parapet
                    float uz0 = d * 0.45f, uz1 = d - 0.15f, uh = 2.6f, ux = hw - 0.35f;
                    LBlock("Upper", wall, hs, -ux, ux, roofY, roofY + uh, uz0, uz1, 3f);
                    LBlock("UpperSlab", mStone, hs, -ux - 0.14f, ux + 0.14f, roofY + uh, roofY + uh + 0.12f, uz0 - 0.14f, uz1 + 0.14f, 2f);
                    Parapet(hs, wall, -ux - 0.14f, ux + 0.14f, uz0 - 0.14f, uz1 + 0.14f, roofY + uh + 0.12f, 0.4f);
                    WindowFrame(hs, 0f, roofY + 0.7f, uz0);
                    for (float x = -ux + 0.45f; x <= ux - 0.3f; x += 0.9f)
                        LBlock("Beam", mWood, hs, x - 0.08f, x + 0.08f, roofY + uh - 0.05f, roofY + uh + 0.1f, uz0 - 0.4f, uz0 + 0.2f, 1f);
                }
                else if (extra == 1)
                {
                    // a shade canopy on four posts
                    float cx = (float)(rng.NextDouble() - 0.5) * Mathf.Max(0f, w - 3.2f), cz = d * 0.55f;
                    for (int i = 0; i < 4; i++)
                    {
                        float px = cx + (i % 2 == 0 ? -1.1f : 1.1f), pz = cz + (i < 2 ? -0.9f : 0.9f);
                        LBlock("Post", mWood, hs, px - 0.06f, px + 0.06f, roofY, roofY + 2.1f, pz - 0.06f, pz + 0.06f, 1f);
                    }
                    LBlock("Canopy", mCloth, hs, cx - 1.3f, cx + 1.3f, roofY + 2.1f, roofY + 2.18f, cz - 1.1f, cz + 1.1f, 2f);
                }
                else if (extra == 2 && live != null)
                {
                    // potted plants up on the terrace (they sway, so they live outside the merged parts)
                    Pot(live, hs.TransformPoint(new Vector3(-hw + 0.8f, roofY, 0.6f)), seed);
                    if (w > 5f) Pot(live, hs.TransformPoint(new Vector3(hw - 0.8f, roofY, 0.6f)), seed + 1);
                }

                // an outside stair up the side wall to the roof, when the house is deep enough for it
                if (stairOk && rng.NextDouble() < 0.35)
                {
                    const float rise = 0.3f, run = 0.3f;
                    int n = Mathf.CeilToInt(roofY / rise);
                    if (n * run < d - 0.5f)
                    {
                        float x0 = hw, x1 = hw + 0.9f;
                        for (int i = 0; i < n; i++)
                            LBlock("Step", mStone, hs, x0, x1, 0f, (i + 1) * rise, 0.3f + i * run, 0.3f + (i + 1) * run, 1f);
                        LBlock("StairWall", wall, hs, x1, x1 + 0.12f, 0f, roofY + 0.5f, 0.3f, 0.3f + n * run, 2f);
                    }
                }
            }

            if (rng.NextDouble() < 0.2)
                LBlock("Pennant", mRed, hs, hw - 0.4f, hw - 0.25f, h + 0.14f, h + 2.8f, d - 0.6f, d - 0.45f, 1f);
        }

        /// <summary>A low wall round a roof edge (x0..x1, z0..z1 outer), its top capped with red coping.</summary>
        void Parapet(Transform hs, Material wall, float x0, float x1, float z0, float z1, float y, float ht)
        {
            const float t = 0.18f, c = 0.03f;
            LBlock("Parapet", wall, hs, x0, x1, y, y + ht, z0, z0 + t, 2f);
            LBlock("Parapet", wall, hs, x0, x1, y, y + ht, z1 - t, z1, 2f);
            LBlock("Parapet", wall, hs, x0, x0 + t, y, y + ht, z0 + t, z1 - t, 2f);
            LBlock("Parapet", wall, hs, x1 - t, x1, y, y + ht, z0 + t, z1 - t, 2f);
            LBlock("Coping", mRed, hs, x0 - c, x1 + c, y + ht, y + ht + 0.08f, z0 - c, z0 + t + c, 2f);
            LBlock("Coping", mRed, hs, x0 - c, x1 + c, y + ht, y + ht + 0.08f, z1 - t - c, z1 + c, 2f);
            LBlock("Coping", mRed, hs, x0 - c, x0 + t + c, y + ht, y + ht + 0.08f, z0 + t + c, z1 - t - c, 2f);
            LBlock("Coping", mRed, hs, x1 - t - c, x1 + c, y + ht, y + ht + 0.08f, z0 + t + c, z1 - t - c, 2f);
        }

        /// <summary>A door set in a stone frame under a wooden lintel, on the front wall at x.</summary>
        void DoorFrame(Transform hs, float x)
        {
            var t = CityTex.Load("door_wood_carved");
            if (t != null) { if (doorMat == null) doorMat = Lit(t, Color.white); LPanel("Door", doorMat, hs, x, 0.02f, -0.03f, 1.2f, 2.4f); }
            else LBlock("Door", mWood, hs, x - 0.6f, x + 0.6f, 0f, 2.4f, -0.05f, 0.02f, 1f);
            LBlock("Jamb", mStone, hs, x - 0.78f, x - 0.6f, 0f, 2.42f, -0.16f, 0.02f, 1f);
            LBlock("Jamb", mStone, hs, x + 0.6f, x + 0.78f, 0f, 2.42f, -0.16f, 0.02f, 1f);
            LBlock("Lintel", mWood, hs, x - 0.95f, x + 0.95f, 2.42f, 2.68f, -0.2f, 0.02f, 1f);
            LBlock("Step", mStone, hs, x - 0.9f, x + 0.9f, 0f, 0.12f, -0.45f, 0f, 1f);
        }

        /// <summary>A window at x with its sill at y, on the wall at depth z (the front by default).</summary>
        void WindowFrame(Transform hs, float x, float y, float z = 0f)
        {
            LPanel("Window", WindowMat(), hs, x, y, z - 0.03f, 1.1f, 1.3f);
            LBlock("Sill", mStone, hs, x - 0.7f, x + 0.7f, y - 0.14f, y, z - 0.16f, z + 0.02f, 1f);
            LBlock("Lintel", mWood, hs, x - 0.8f, x + 0.8f, y + 1.3f, y + 1.48f, z - 0.14f, z + 0.02f, 1f);
        }

        /// <summary>Merges everything under root that never moves, so a whole street draws in a handful of calls.</summary>
        static void Merge(Transform root)
        {
            if (root != null) StaticBatchingUtility.Combine(root.gameObject);
        }
    }
}
