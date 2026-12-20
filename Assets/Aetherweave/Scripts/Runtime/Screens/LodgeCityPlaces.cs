using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>More places in the 3D Lodge: the palace throne hall behind the great door, a gatehouse tower with a
    /// lookout where the causeway meets the temple plaza. (The ball court is in LodgeCityBallCourt.)</summary>
    public partial class LodgeCityScreen
    {
        void BuildPlaces(Transform root)
        {
            var p = Holder(root, "Places");
            ThroneHall(p);
            Gatehouse(p);
            GreatCourt(p);
            Bathhouse(p);
            ChinampaTrip(p);
            NameRoom("Throne Hall", -8.6f, 8.6f, 22.4f, 35.6f);
            NameRoom("The Great Ball Court", GCx0, GCx1, GCz0, GCz1, -1.5f, 7f);
            NameRoom("Gatehouse Lookout", GHx0 - 1.3f, GHx1, GHz0, GHz1, 5f, 10f);
            NameRoom("Hector's Warden Room", GHx0, GHx1, GHz0, GHz1, -1f, GHRoomH);
        }

        // ---------- the throne hall: x -9..9, z 22..36 under your room ----------

        void ThroneHall(Transform root)
        {
            var s = Holder(root, "ThroneHall");
            const float x0 = -9f, x1 = 9f, z0 = 22f, z1 = 36f, h = 4.6f;
            // the floor of your room above, which is the hall's ceiling
            LBlock("HallCeiling", mStone, s, x0, x1, h, Upper, z0, z1, 3f, true);
            LBlock("HallBeams", mWood, s, x0 + 0.3f, x1 - 0.3f, h - 0.25f, h, z0 + 0.4f, z1 - 0.4f, 2f);
            // the front wall with the great doorway, the back wall
            LBlock("HallFront", mStone, s, x0, -2.2f, 0f, h, z0, z0 + 0.4f, 3f, true);
            LBlock("HallFront", mStone, s, 2.2f, x1, 0f, h, z0, z0 + 0.4f, 3f, true);
            LBlock("HallFront", mStone, s, -2.2f, 2.2f, 4.2f, h, z0, z0 + 0.4f, 3f, true);
            // the back wall, with two doorways (x ±5.6..7.6) through to the Grand Audience Hall (LodgeCityPalace)
            LBlock("HallBack", mPlaster, s, x0, -7.6f, 0f, h, z1 - 0.4f, z1, 3f, true);
            LBlock("HallBack", mPlaster, s, -5.6f, 5.6f, 0f, h, z1 - 0.4f, z1, 3f, true);
            LBlock("HallBack", mPlaster, s, 7.6f, x1, 0f, h, z1 - 0.4f, z1, 3f, true);
            LBlock("HallBack", mPlaster, s, -7.6f, -5.6f, 3.2f, h, z1 - 0.4f, z1, 3f, true);
            LBlock("HallBack", mPlaster, s, 5.6f, 7.6f, 3.2f, h, z1 - 0.4f, z1, 3f, true);
            LBlock("BackDoorFrame", mGold, s, -7.8f, -5.4f, 3.2f, 3.4f, z1 - 0.45f, z1 + 0.05f, 1f);
            LBlock("BackDoorFrame", mGold, s, 5.4f, 7.8f, 3.2f, 3.4f, z1 - 0.45f, z1 + 0.05f, 1f);
            LBlock("HallFloor", mTile, s, x0 + 0.4f, x1 - 0.4f, 0f, 0.03f, z0 + 0.4f, z1 - 0.4f, 2f);
            LBlock("HallWainscot", mFrieze, s, x0 + 0.38f, -7.6f, 0.03f, 0.7f, z1 - 0.44f, z1 - 0.4f, 0.67f);
            LBlock("HallWainscot", mFrieze, s, -5.6f, 5.6f, 0.03f, 0.7f, z1 - 0.44f, z1 - 0.4f, 0.67f);
            LBlock("HallWainscot", mFrieze, s, 7.6f, x1 - 0.38f, 0.03f, 0.7f, z1 - 0.44f, z1 - 0.4f, 0.67f);
            // two rows of columns
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 3; k++)
                {
                    var at = new Vector3(side * 5f, 0f, 25.2f + k * 3.4f);
                    Round("HallColumn", mStone, s, at, 0.36f, h - 0.25f, 14, 1.5f);
                    LBlock("ColumnCap", mGold, s, at.x - 0.45f, at.x + 0.45f, h - 0.55f, h - 0.25f, at.z - 0.45f, at.z + 0.45f, 1f);
                }
            // the dais and throne, a sun on the wall behind, banners, braziers and a runner to the door
            LBlock("Dais", mStone, s, -3f, 3f, 0f, 0.3f, 32.2f, z1 - 0.4f, 1f, true);
            LBlock("Dais", mStoneDark, s, -2.2f, 2.2f, 0.3f, 0.6f, 33.2f, z1 - 0.4f, 1f, true);
            LBlock("ThroneSeat", mGold, s, -0.75f, 0.75f, 0.6f, 1.15f, 33.8f, 34.6f, 1f, true);
            LBlock("ThroneBack", mGold, s, -0.9f, 0.9f, 0.6f, 2.8f, 34.6f, 34.85f, 1f, true);
            LBlock("ThroneArm", mGold, s, -0.95f, -0.75f, 0.6f, 1.45f, 33.8f, 34.6f, 1f);
            LBlock("ThroneArm", mGold, s, 0.75f, 0.95f, 0.6f, 1.45f, 33.8f, 34.6f, 1f);
            var medal = CityTex.Load("plaza_medallion");
            if (medal != null)
            {
                var sun = Piece("HallSun", Meshes.Quad(2.6f, 2.6f, 0f), Unlit(medal, Dim(Color.white), 2001), s);
                sun.transform.position = new Vector3(0f, 1.6f, z1 - 0.42f);
            }
            Banner(s, new Vector3(-4f, 4.2f, z1 - 0.45f), 0f);
            Banner(s, new Vector3(4f, 4.2f, z1 - 0.45f), 0f);
            Brazier(s, new Vector3(-2.6f, 0.3f, 32.6f), 1.0f);
            Brazier(s, new Vector3(2.6f, 0.3f, 32.6f), 1.0f);
            var runner = Piece("Runner", Meshes.FlatQuad(2.2f, 9.6f), BannerCloth(), s);
            runner.transform.position = new Vector3(0f, 0.04f, 27.4f);
            Torch(s, new Vector3(-8.4f, 2.8f, 27f), 8f, 0.35f, 0f);
            Torch(s, new Vector3(8.4f, 2.8f, 27f), 8f, 0.35f, 0f);
            AddSeat(new Vector3(0f, 1.15f, 34.2f), 180f);   // you may sit on the throne
        }

        // ---------- the gatehouse: a tower west of where the causeway meets the plaza, with a stair to its lookout ----------

        const float GHx0 = -16.6f, GHx1 = -5.4f, GHz0 = -52f, GHz1 = -46.8f, GHRoomH = 3.4f, GHDoorZ0 = -50.0f, GHDoorZ1 = -48.8f;

        void Gatehouse(Transform root)
        {
            var s = Holder(root, "Gatehouse");
            // made bigger for Hector's warden's room (owner, 20 Dec): it grows west, the stair now climbs along the
            // north edge from the west, and the door is on the east face, toward the causeway
            const float x0 = GHx0, x1 = GHx1, z0 = GHz0, z1 = GHz1, h = 7f;
            LBlock("TowerN", mStone, s, x0, -7.3f, 0f, h, z1 - 0.3f, z1, 3f, true);
            LBlock("TowerN", mStone, s, -6.95f, x1, 0f, h, z1 - 0.3f, z1, 3f, true);
            LBlock("TowerSlitSill", mStone, s, -7.3f, -6.95f, 0f, 1.2f, z1 - 0.3f, z1, 1f, true);
            LBlock("TowerSlitHead", mStone, s, -7.3f, -6.95f, 2.2f, h, z1 - 0.3f, z1, 1f, true);
            LBlock("TowerS", mStone, s, x0, x1, 0f, h, z0, z0 + 0.3f, 3f, true);
            LBlock("TowerW", mStone, s, x0, x0 + 0.3f, 0f, h, z0, z1, 3f, true);
            LBlock("TowerE", mStone, s, x1 - 0.3f, x1, 0f, h, z0, GHDoorZ0, 3f, true);
            LBlock("TowerE", mStone, s, x1 - 0.3f, x1, 0f, h, GHDoorZ1, z1, 3f, true);
            LBlock("TowerE", mStone, s, x1 - 0.3f, x1, 2.4f, h, GHDoorZ0, GHDoorZ1, 1f, true);
            LBlock("TowerUpper", mStone, s, x0 + 0.3f, x1 - 0.3f, GHRoomH, h, z0 + 0.3f, z1 - 0.3f, 3f, true);
            LBlock("RoomFloor", mWood, s, x0 + 0.3f, x1 - 0.3f, 0f, 0.02f, z0 + 0.3f, z1 - 0.3f, 2f);
            LBlock("TowerFret", mFrieze, s, x0 - 0.04f, x1 + 0.04f, h - 0.9f, h - 0.2f, z0 - 0.04f, z1 + 0.04f, 0.7f);
            LBlock("TowerSlab", mStone, s, x0 - 0.15f, x1 + 0.15f, h - 0.02f, h, z0 - 0.15f, z1 + 0.15f, 2f);
            // the lookout's walls, open on the west by the north corner where the stair arrives
            LBlock("Parapet", mStone, s, x0 - 0.15f, x1 + 0.15f, h, h + 1.1f, z0 - 0.15f, z0 + 0.1f, 2f, true);
            LBlock("Parapet", mStone, s, x1 - 0.1f, x1 + 0.15f, h, h + 1.1f, z0 - 0.15f, z1 + 0.15f, 2f, true);
            LBlock("Parapet", mStone, s, x0 - 0.15f, x1 + 0.15f, h, h + 1.1f, z1 - 0.1f, z1 + 0.15f, 2f, true);
            LBlock("Parapet", mStone, s, x0 - 0.15f, x0 + 0.1f, h, h + 1.1f, z0 - 0.15f, z1 - 1.9f, 2f, true);
            for (float x = x0 + 0.2f; x < x1; x += 0.8f)
                LBlock("Merlon", mStone, s, x - 0.2f, x + 0.2f, h + 1.1f, h + 1.5f, z1 - 0.1f, z1 + 0.15f, 1f);
            LBlock("DoorLintel", mWood, s, x1, x1 + 0.2f, 2.4f, 2.65f, GHDoorZ0 - 0.3f, GHDoorZ1 + 0.3f, 1f);
            Torch(s, new Vector3(-5.6f, 2.8f, z1 + 0.25f), 6f, 0.3f, 0f);
            Banner(s, new Vector3(-7.5f, 6.4f, z1 + 0.17f), 180f);
            // the stair along the north edge, rising west to east to a landing beside the lookout's opening
            const int steps = 28; const float rise = 0.25f, run = 0.3f;
            float xs = x0 - 1.2f - steps * run;
            for (int i = 0; i < steps; i++)
                LBlock("TowerStep", mStoneDark, s, xs + i * run, xs + (i + 1) * run, 0f, (i + 1) * rise, z1 - 1.2f, z1, 1f, true);
            LBlock("Landing", mStoneDark, s, x0 - 1.2f, x0, 0f, h, z1 - 1.9f, z1, 2f, true);
            LBlock("LandingWall", mStone, s, x0 - 1.2f, x0, h, h + 1.1f, z1 - 0.15f, z1, 1f, true);
            LBlock("LandingWall", mStone, s, x0 - 1.2f, x0, h, h + 1.1f, z1 - 2.05f, z1 - 1.9f, 1f, true);
            // two guards either side of the door: a puma and a coyote soldier
            for (int k = 0; k < 2; k++) PlaceCitizen(s, k == 0 ? "soldier_puma" : "soldier_coyote", new Vector3(x1 + 0.6f, 0f, k == 0 ? GHDoorZ0 - 0.7f : GHDoorZ1 + 0.7f), 0.3f);
            BuildHectorRoom(s);
        }

    }
}
