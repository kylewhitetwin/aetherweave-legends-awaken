using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>More places in the 3D Lodge: the palace throne hall behind the great door, a gatehouse tower with a
    /// lookout where the causeway meets the temple plaza, and a ballgame court on the plaza's east side with a
    /// throwing game (ten balls a round; get one through a stone ring).</summary>
    public partial class LodgeCityScreen
    {
        void BuildPlaces(Transform root)
        {
            var p = Holder(root, "Places");
            ThroneHall(p);
            Gatehouse(p);
            BallCourt(p);
            Bathhouse(p);
            ChinampaTrip(p);
            NameRoom("Throne Hall", -8.6f, 8.6f, 22.4f, 35.6f);
            NameRoom("Ballgame Court", 31f, 34f, CourtZ0, CourtZ1);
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

        // ---------- the ballgame court: the plaza's east strip, x 29.4..35.6, z -100..-72 ----------

        const float CourtZ0 = -100f, CourtZ1 = -72f, RingZ = -86f, RingY = 3.1f, RingR = 0.42f;
        static readonly float[] RingX = { 31.05f, 33.95f };

        void BallCourt(Transform root)
        {
            var s = Holder(root, "BallCourt");
            // sloped benches and upright walls either side of a 3 m alley
            for (int side = 0; side < 2; side++)
            {
                float xa = side == 0 ? 29.4f : 34f, xb = side == 0 ? 31f : 35.6f;
                float inner = side == 0 ? xb : xa;
                LBlock("CourtWall", mPlaster, s, xa, xb, 0f, 4.2f, CourtZ0, CourtZ1, 3f, true);
                LBlock("CourtBench", mStone, s, side == 0 ? inner : inner - 0.6f, side == 0 ? inner + 0.6f : inner, 0f, 0.7f, CourtZ0, CourtZ1, 2f, true);
                LBlock("CourtBand", mRed, s, xa - 0.03f, xb + 0.03f, 3.7f, 4.2f, CourtZ0 - 0.03f, CourtZ1 + 0.03f, 2f);
                LBlock("CourtFret", mFrieze, s, xa - 0.04f, xb + 0.04f, 1.4f, 2.0f, CourtZ0 - 0.04f, CourtZ1 + 0.04f, 0.6f);
                // the stone ring, standing out from the wall's face
                var ring = Piece("Ring", Meshes.Annulus(RingR, RingR + 0.28f, 24, 1f), mStoneDark, s);
                ring.transform.position = new Vector3(RingX[side] + (side == 0 ? 0.08f : -0.08f), RingY, RingZ);
                ring.transform.rotation = Quaternion.Euler(0, 0, 90f);
            }
            LBlock("CourtFloor", mPlaster, s, 31f, 34f, 0f, 0.03f, CourtZ0, CourtZ1, 3f);
            LBlock("CourtLine", mRed, s, 31f, 34f, 0.03f, 0.05f, RingZ - 0.1f, RingZ + 0.1f, 1f);
            for (int k = 0; k < 2; k++) Brazier(s, new Vector3(32.5f + (k == 0 ? -1.1f : 1.1f), 0f, CourtZ1 + 1.4f), 1.0f);
            AddAct("Play the ballgame", new Vector3(32.5f, 0f, -75f), 2.2f, StartBall);
        }

        // the throwing game
        bool ballGame;
        int ballsLeft, ballScore;
        Transform ball;
        Vector3 ballVel; bool ballFlying;
        RectTransform ballPanel; Text ballText;

        static int BallBest { get { return PlayerPrefs.GetInt("aw.lodge3d.ballBest", 0); } set { PlayerPrefs.SetInt("aw.lodge3d.ballBest", value); PlayerPrefs.Save(); } }

        void BuildBallUi()
        {
            ballPanel = UI.Node("BallGame", hud);
            UI.Place(ballPanel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(900, 150));
            var bg = UI.Panel(ballPanel, new Color(0.08f, 0.05f, 0.04f, 0.88f));
            UI.Fill(bg.rectTransform); UI.Trim(bg, UI.Gold);
            ballText = UI.Text(ballPanel, "", 26, UI.Ink, TextAnchor.UpperCenter);
            UI.Fill(ballText.rectTransform, 20, 12, 20, 80);
            var throwB = UI.Button(ballPanel, "Throw", ThrowBall, BtnStyle.Gold, 26);
            UI.Place(throwB.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(240, 62));
            var stop = UI.Button(ballPanel, "Stop", EndBall, BtnStyle.Dark, 22);
            UI.Place(stop.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-150, 14), new Vector2(220, 58));
            ballPanel.gameObject.SetActive(false);
        }

        void StartBall()
        {
            if (ball == null)
            {
                var b = Piece("Ball", Meshes.Rock(0.16f, 7, 0.02f), Lit(null, C(40, 30, 26)), world.transform);
                ball = b.transform;
            }
            ball.gameObject.SetActive(false);
            ballGame = true; ballsLeft = 10; ballScore = 0; ballFlying = false;
            ballPanel.gameObject.SetActive(true);
            BallText("Aim at a stone ring and throw. Ten balls.");
        }

        void BallText(string lead) { ballText.text = lead + "\nRings " + ballScore + "   ·   Balls left " + ballsLeft + "   ·   Best " + BallBest; }

        void EndBall()
        {
            ballGame = false; ballFlying = false;
            if (ball != null) ball.gameObject.SetActive(false);
            if (ballPanel != null) ballPanel.gameObject.SetActive(false);
        }

        void ThrowBall()
        {
            if (!ballGame || ballFlying || ballsLeft <= 0) return;
            ballsLeft--;
            var look = cam.transform.rotation;
            ball.position = cam.transform.position + look * new Vector3(0.25f, -0.25f, 0.6f);
            ballVel = look * Vector3.forward * 13f + Vector3.up * 2.2f;
            ball.gameObject.SetActive(true);
            ballFlying = true;
            AudioManager.I.Sfx("click");
        }

        void UpdateBall(float dt)
        {
            if (!ballGame) return;
            if (moveInput.sqrMagnitude > 0.25f && !ballFlying && (player.position - new Vector3(32.5f, 0f, -75f)).magnitude > 6f) { EndBall(); return; }
            if (!ballFlying) return;
            var before = ball.position;
            ballVel += Vector3.up * -9.8f * dt;
            var after = before + ballVel * dt;
            // through a ring: crossing a ring's plane close enough to its middle
            foreach (var rx in RingX)
                if ((before.x - rx) * (after.x - rx) <= 0f && Mathf.Abs(after.x - before.x) > 1e-4f)
                {
                    float t = (rx - before.x) / (after.x - before.x);
                    var hit = Vector3.Lerp(before, after, t);
                    var off = new Vector2(hit.y - RingY, hit.z - RingZ);
                    if (off.magnitude < RingR) { ballScore++; AudioManager.I.Sfx("buff"); LandBall("Through the ring!"); return; }
                    LandBall("It struck the wall."); return;
                }
            ball.position = after;
            ball.rotation = Quaternion.Euler(400f * dt, 0f, 0f) * ball.rotation;
            if (after.y < 0.15f || (after - player.position).magnitude > 40f) LandBall("Missed.");
        }

        void LandBall(string what)
        {
            ballFlying = false;
            ball.gameObject.SetActive(false);
            if (ballsLeft <= 0)
            {
                bool best = ballScore > BallBest;
                if (best) BallBest = ballScore;
                BallText(what + " Round over: " + ballScore + " ring" + (ballScore == 1 ? "" : "s") + (best ? ". A new best!" : "."));
                ballsLeft = 10; ballScore = 0;
            }
            else BallText(what);
        }
    }
}
