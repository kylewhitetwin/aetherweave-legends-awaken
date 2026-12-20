using UnityEngine;

namespace Aetherweave
{
    /// <summary>Rooms you can walk into: the market tavern (Griff's), a scroll archive on the temple plaza, and more
    /// inside the Sunwheel room (benches, offering bowls, a sun medallion in the floor).</summary>
    public partial class LodgeCityScreen
    {
        Transform Holder(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        void BuildRooms(Transform root)
        {
            var rooms = Holder(root, "Rooms");
            TavernRoom(rooms);
            NameRoom("The Tavern", 34.3f, 43.3f, 14.3f, 23.3f);
            NameRoom("Scroll Archive", -35.3f, -29.9f, -69.7f, -58.3f);
            ArchiveRoom(rooms);
            SunwheelExtras(rooms);
        }

        // ---------- the tavern: x 34..43.6, z 14..23.6, door in the west wall at z 18.5 ----------

        void TavernRoom(Transform rooms)
        {
            var s = Holder(rooms, "Tavern");
            const float x0 = 34f, x1 = 43.6f, z0 = 14f, z1 = 23.6f, h = 5.5f, t = 0.3f, dz0 = 17.6f, dz1 = 19.4f, dh = 2.8f;
            // walls, the doorway left open
            LBlock("WallW", mPlaster, s, x0, x0 + t, 0f, h, z0, dz0, 3f, true);
            LBlock("WallW", mPlaster, s, x0, x0 + t, 0f, h, dz1, z1, 3f, true);
            LBlock("WallW", mPlaster, s, x0, x0 + t, dh, h, dz0, dz1, 3f, true);
            LBlock("WallE", mPlaster, s, x1 - t, x1, 0f, h, z0, z1, 3f, true);
            LBlock("WallS", mPlaster, s, x0 + t, x1 - t, 0f, h, z0, z0 + t, 3f, true);
            LBlock("WallN", mPlaster, s, x0 + t, x1 - t, 0f, h, z1 - t, z1, 3f, true);
            LBlock("Ceiling", mWood, s, x0 + t, x1 - t, h - 0.45f, h - 0.3f, z0 + t, z1 - t, 2f);
            LBlock("Roof", mStone, s, x0 - 0.1f, x1 + 0.1f, h, h + 0.15f, z0 - 0.1f, z1 + 0.1f, 2f, true);   // solid: Pip's favourite place is up here
            // the red band round the outside, a strip on each face
            LBlock("Band", mRed, s, x0 - 0.05f, x0, 4.6f, h - 0.02f, z0 - 0.05f, z1 + 0.05f, 2f);
            LBlock("Band", mRed, s, x1, x1 + 0.05f, 4.6f, h - 0.02f, z0 - 0.05f, z1 + 0.05f, 2f);
            LBlock("Band", mRed, s, x0, x1, 4.6f, h - 0.02f, z0 - 0.05f, z0, 2f);
            LBlock("Band", mRed, s, x0, x1, 4.6f, h - 0.02f, z1, z1 + 0.05f, 2f);
            LBlock("DoorLintel", mWood, s, x0 - 0.2f, x0 + t + 0.1f, dh, dh + 0.25f, dz0 - 0.3f, dz1 + 0.3f, 1f);
            // Griff's counter outside, in two halves either side of the way in
            LBlock("Counter", mWood, s, 32f, 33f, 0f, 1.1f, 15.2f, 17.3f, 1f, true);
            LBlock("Counter", mWood, s, 32f, 33f, 0f, 1.1f, 19.7f, 21.8f, 1f, true);
            // inside: plank floor, a bar along the north wall with jars behind, a hearth on the east wall, tables and stools
            LBlock("Floor", mWood, s, x0 + t, x1 - t, 0f, 0.03f, z0 + t, z1 - t, 2f);
            LBlock("Bar", mWood, s, 36.2f, 41.4f, 0f, 1.1f, 21.6f, 22.4f, 1f, true);
            LBlock("BarTop", mGold, s, 36.1f, 41.5f, 1.1f, 1.16f, 21.55f, 22.45f, 1f);
            LBlock("BackShelf", mWood, s, 36.2f, 41.4f, 1.5f, 1.6f, 22.9f, 23.3f, 1f);
            for (int k = 0; k < 8; k++)
                Round("Jar", Lit(CityTex.Plaster(), k % 3 == 0 ? C(170, 92, 60) : k % 3 == 1 ? C(110, 140, 120) : C(196, 150, 90)), s, new Vector3(36.6f + k * 0.64f, 1.6f, 23.1f), 0.16f, 0.42f, 10, 1f, false);
            LBlock("Hearth", mStone, s, 42.3f, x1 - t, 0f, 2.6f, 17.2f, 19.8f, 1.5f, true);
            LBlock("HearthMouth", Lit(null, C(24, 14, 10)), s, 42.28f, 42.32f, 0.2f, 1.4f, 17.8f, 19.2f, 1f);
            LBlock("HearthHood", mStone, s, 41.9f, x1 - t, 2.6f, 3.4f, 16.9f, 20.1f, 1.5f);
            Torch(s, new Vector3(42.1f, 0.7f, 18.5f), 9f, 0.6f, 0f);
            Vector3[] tables = { new Vector3(37f, 0f, 16.3f), new Vector3(40.2f, 0f, 16.3f), new Vector3(38.4f, 0f, 19.2f) };
            for (int i = 0; i < tables.Length; i++)
            {
                Round("Table", mWood, s, tables[i], 0.75f, 0.8f, 14, 1f);
                for (int k = 0; k < 3; k++)
                {
                    float a = k * 2.1f + i;
                    var sp = tables[i] + new Vector3(Mathf.Cos(a) * 1.25f, 0f, Mathf.Sin(a) * 1.25f);
                    Round("Stool", mWood, s, sp, 0.24f, 0.48f, 10, 1f);
                    AddSeat(sp + new Vector3(0, 0.48f, 0), Quaternion.LookRotation(tables[i] - sp).eulerAngles.y);
                }
                Round("Cup", Lit(CityTex.Plaster(), C(190, 120, 80)), s, tables[i] + new Vector3(0.2f, 0.8f, 0.1f), 0.08f, 0.16f, 8, 1f, false);
            }
            var rug = Piece("Rug", Meshes.FlatQuad(3.2f, 2.2f), BannerCloth(), s);
            rug.transform.position = new Vector3(38.6f, 0.04f, 18.5f);
            for (int k = 0; k < 2; k++) Round("Barrel", mWood, s, new Vector3(35f, 0f, 22.6f - k * 1.0f), 0.42f, 0.95f, 12, 1f);
            Torch(s, new Vector3(34.6f, 2.6f, 15.2f), 7f, 0.35f, 0f);
            Torch(s, new Vector3(38.8f, 2.6f, 23.1f), 7f, 0.35f, 0f);
        }

        // ---------- the scroll archive on the temple plaza's north-west corner, door facing north ----------

        void ArchiveRoom(Transform rooms)
        {
            var s = Holder(rooms, "Archive");
            const float x0 = -35.6f, x1 = -29.6f, z0 = -70f, z1 = -58f, h = 4.6f, t = 0.3f, dx0 = -33.4f, dx1 = -31.8f, dh = 2.7f;
            LBlock("WallN", mStone, s, x0, dx0, 0f, h, z1 - t, z1, 3f, true);
            LBlock("WallN", mStone, s, dx1, x1, 0f, h, z1 - t, z1, 3f, true);
            LBlock("WallN", mStone, s, dx0, dx1, dh, h, z1 - t, z1, 3f, true);
            LBlock("WallS", mStone, s, x0, x1, 0f, h, z0, z0 + t, 3f, true);
            LBlock("WallW", mStone, s, x0, x0 + t, 0f, h, z0 + t, z1 - t, 3f, true);
            LBlock("WallE", mStone, s, x1 - t, x1, 0f, h, z0 + t, z1 - t, 3f, true);
            LBlock("Ceiling", mWood, s, x0 + t, x1 - t, h - 0.4f, h - 0.25f, z0 + t, z1 - t, 2f);
            LBlock("RoofSlab", mStone, s, x0 - 0.15f, x1 + 0.15f, h, h + 0.14f, z0 - 0.15f, z1 + 0.15f, 2f);
            Parapet(s, mStone, x0 - 0.15f, x1 + 0.15f, z0 - 0.15f, z1 + 0.15f, h + 0.14f, 0.45f);
            LBlock("Cornice", mFrieze, s, x0 - 0.04f, x1 + 0.04f, h - 0.75f, h - 0.1f, z0 - 0.04f, z1 + 0.04f, 0.65f);
            LBlock("DoorLintel", mGold, s, dx0 - 0.3f, dx1 + 0.3f, dh, dh + 0.25f, z1 - 0.05f, z1 + 0.12f, 1f);
            LBlock("Floor", mTile, s, x0 + t, x1 - t, 0f, 0.03f, z0 + t, z1 - t, 2f);
            // pigeonhole shelves of scrolls down both long walls
            var scroll = Lit(CityTex.Plaster(), C(236, 220, 180));
            var hole = Lit(null, C(36, 26, 18));
            for (int side = 0; side < 2; side++)
            {
                float wx0 = side == 0 ? x0 + t : x1 - t - 0.7f, wx1 = wx0 + 0.7f;
                LBlock("Shelves", mWood, s, wx0, wx1, 0f, 3.2f, z0 + 1.2f, z1 - 1.4f, 1f, true);
                float face = side == 0 ? wx1 + 0.01f : wx0 - 0.01f;
                for (int r = 0; r < 5; r++)
                    for (float z = z0 + 1.5f; z < z1 - 1.6f; z += 0.75f)
                    {
                        LBlock("Hole", hole, s, Mathf.Min(face, face + (side == 0 ? 0.02f : -0.02f)), Mathf.Max(face, face + (side == 0 ? 0.02f : -0.02f)), 0.3f + r * 0.58f, 0.75f + r * 0.58f, z, z + 0.6f, 1f);
                        LBlock("Scroll", scroll, s, Mathf.Min(face, face + (side == 0 ? 0.06f : -0.06f)), Mathf.Max(face, face + (side == 0 ? 0.06f : -0.06f)), 0.4f + r * 0.58f, 0.62f + r * 0.58f, z + 0.1f, z + 0.5f, 1f);
                    }
            }
            // a long reading table, benches, a lectern with an open book, a lamp
            LBlock("ReadingTable", mWood, s, -33.4f, -31.8f, 0f, 0.85f, -67f, -61.5f, 1f, true);
            LBlock("Bench", mWood, s, -34.3f, -33.8f, 0f, 0.48f, -66.5f, -62f, 1f, true);
            LBlock("Bench", mWood, s, -31.4f, -30.9f, 0f, 0.48f, -66.5f, -62f, 1f, true);
            AddSeat(new Vector3(-34.05f, 0.48f, -65.2f), 90f); AddSeat(new Vector3(-34.05f, 0.48f, -63.2f), 90f);
            AddSeat(new Vector3(-31.15f, 0.48f, -65.2f), -90f); AddSeat(new Vector3(-31.15f, 0.48f, -63.2f), -90f);
            for (int k = 0; k < 3; k++)
            {
                var sc = Piece("OpenScroll", Meshes.FlatQuad(0.9f, 0.5f), Lit(CityTex.Plaster(), C(240, 226, 190)), s);
                sc.transform.position = new Vector3(-32.6f, 0.87f, -66f + k * 1.8f);
            }
            LBlock("Lectern", mWood, s, -32.9f, -32.3f, 0f, 1.2f, -69.2f, -68.6f, 1f, true);
            LBlock("Book", mRed, s, -33.0f, -32.2f, 1.2f, 1.28f, -69.3f, -68.5f, 1f);
            Torch(s, new Vector3(-32.6f, 3.4f, -64f), 9f, 0.4f, 0f);
            Torch(s, new Vector3(-33.6f, 2.2f, -58.6f), 5f, 0.3f, 0f);   // the porch lamp
        }

        // ---------- the Sunwheel room (round, centre (0, TempleTop, TZ), door to the north, the wheel to the south) ----------

        void SunwheelExtras(Transform rooms)
        {
            var s = Holder(rooms, "SunwheelExtras");
            float y = TempleTop;
            // stone benches against the wall, east and west
            float[] angles = { 10f, 170f, 35f, 145f };
            foreach (var deg in angles)
            {
                float a = deg * Mathf.Deg2Rad;
                var b = Piece("Bench", Meshes.Box(2.2f, 0.45f, 0.6f, 1f), mStone, s);
                b.transform.position = new Vector3(Mathf.Cos(a) * 6.3f, y, TZ + Mathf.Sin(a) * 6.3f);
                b.transform.rotation = Quaternion.Euler(0, -deg - 90f, 0);   // lies along the wall
                AddSeat(b.transform.position + new Vector3(0, 0.45f, 0), Quaternion.LookRotation(new Vector3(0, 0, TZ) - new Vector3(b.transform.position.x, 0, b.transform.position.z)).eulerAngles.y);
            }
            // offering bowls on little pedestals before the wheel
            for (int k = -1; k <= 1; k++)
            {
                float a = (-90f + k * 20f) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Cos(a) * 4.2f, y, TZ + Mathf.Sin(a) * 4.2f);
                Round("Pedestal", mStone, s, at, 0.28f, 0.9f, 12, 1f);
                Round("Bowl", mGold, s, at + new Vector3(0, 0.9f, 0), 0.36f, 0.14f, 14, 1f, false);
            }
            // the sun medallion set in the middle of the floor
            var medal = CityTex.Load("plaza_medallion");
            if (medal != null)
            {
                var md = Piece("FloorSun", Meshes.FlatQuad(5.2f), Unlit(medal, Dim(Color.white), 2001), s);
                md.transform.position = new Vector3(0f, y + 0.04f, TZ);
            }
        }
    }
}
