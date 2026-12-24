using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>
    /// The Great Ball Court (owner's plan, 20 Dec, "The tlachtli: plan for the great ball court"): an I-shaped tlachtli
    /// beside the temple, on the plaza's east strip and out over the water towards the stonemasons' quarter. Players keep
    /// the heavy ball up with their hips (ōllamalīztli): a ring shrinks round the incoming ball and you tap Hip as it meets
    /// it; every fifth ball glows gold, and a perfect hit then goes through the stone ring and wins outright. Solo practice,
    /// or a friendly match against a free hero (first to 5). Each afternoon two free heroes play each other (15:00–17:00),
    /// with a crowd in the stands; that match shows on their Profile cards. Kept light: a sport and a festival.
    /// </summary>
    public partial class LodgeCityScreen
    {
        const float GCx0 = 30f, GCx1 = 48f, GCz0 = -104f, GCz1 = -60f;          // the whole court
        const float GAx0 = 35f, GAx1 = 43f, GAz0 = -96f, GAz1 = -68f;           // the alley between the walls
        const float GCMidX = 39f, GCMidZ = -82f, GRingY = 3.4f, GRingR = 0.45f;
        static readonly Vector3[] GRings = { new Vector3(34.1f, GRingY, GCMidZ), new Vector3(43.9f, GRingY, GCMidZ) };
        public const int MatchFrom = 15, MatchTo = 17;
        const int MatchBond = 30;

        Transform courtCrowd;

        void GreatCourt(Transform root)
        {
            var s = Holder(root, "GreatCourt");
            var st = Holder(s, "GreatCourtStatic");
            var white = Lit(CityTex.Plaster(), C(244, 236, 220));
            var green = Lit(null, C(40, 150, 110));
            // the floor, a touch above the plaza so the two never fight
            Block("CourtFloor", mPlaster, st, GCx0, GCx1, -6f, 0.03f, GCz0, GCz1, 3f);
            Block("CourtLine", mRed, st, GAx0, GAx1, 0.03f, 0.05f, GCMidZ - 0.12f, GCMidZ + 0.12f, 1f, false);
            Round("CentreMarker", mStoneDark, st, new Vector3(GCMidX, 0.03f, GCMidZ), 0.7f, 0.05f, 20, 1f, false);
            // the two long walls: a sloped bench into the alley, an upright painted wall, a fret and serpent band, stands on top
            for (int side = 0; side < 2; side++)
            {
                float wx0 = side == 0 ? 31f : 44f, wx1 = side == 0 ? 34f : 47f;          // the upright wall
                float sx0 = side == 0 ? 34f : 43f, sx1 = side == 0 ? 35f : 44f;          // the slope
                Block("CourtWall", white, st, wx0, wx1, 0f, 5.2f, GAz0, GAz1, 3f);
                Block("CourtBand", mRed, st, wx0 - 0.03f, wx1 + 0.03f, 3.9f, 4.4f, GAz0 - 0.03f, GAz1 + 0.03f, 2f, false);
                Block("CourtFrieze", mFrieze, st, wx0 - 0.05f, wx1 + 0.05f, 4.4f, 5.2f, GAz0 - 0.05f, GAz1 + 0.05f, 0.7f, false);
                for (int i = 0; i < 4; i++)   // the slope, in four low steps falling towards the alley
                {
                    float a = side == 0 ? sx0 : sx0 + i * 0.25f, b = side == 0 ? sx1 - i * 0.25f : sx1;
                    Block("CourtSlope", mStone, st, a, b, 0f, 0.35f * (4 - i), GAz0, GAz1, 2f, false);
                }
                Barrier(side == 0 ? sx1 - 0.3f : sx0, side == 0 ? sx1 : sx0 + 0.3f, 0f, 2f, GAz0, GAz1);
                // the stands along the top: two steps of seats facing the alley
                float back0 = side == 0 ? wx0 : wx1 - 1.3f, back1 = side == 0 ? wx0 + 1.3f : wx1;
                Block("Stand", mStone, st, back0, back1, 5.2f, 5.8f, GAz0 + 1f, GAz1 - 1f, 2f, false);
                Block("Stand", mStone, st, side == 0 ? back1 : wx0, side == 0 ? wx1 : back0, 5.2f, 5.45f, GAz0 + 1f, GAz1 - 1f, 2f, false);
                // the stone ring, set high in the middle of the wall, with a feathered serpent round it
                var rp = GRings[side];
                var ring = Piece("StoneRing", Meshes.Annulus(GRingR, GRingR + 0.3f, 24, 1f), mStoneDark, st);
                ring.transform.position = rp + new Vector3(side == 0 ? 0.06f : -0.06f, 0f, 0f);
                ring.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                for (int k = 0; k < 10; k++)
                {
                    float a = k * Mathf.PI * 2f / 10f;
                    var plume = Piece("SerpentPlume", Meshes.Rock(0.12f, 2400 + k + side * 10, 0.3f), green, st);
                    plume.transform.position = rp + new Vector3(side == 0 ? 0.12f : -0.12f, Mathf.Sin(a) * (GRingR + 0.42f), Mathf.Cos(a) * (GRingR + 0.42f));
                }
                Block("SerpentHead", green, st, side == 0 ? wx1 : wx0 - 0.35f, side == 0 ? wx1 + 0.35f : wx0, GRingY - 0.25f, GRingY + 0.25f, GCMidZ + GRingR + 0.75f, GCMidZ + GRingR + 1.35f, 1f, false);
            }
            // the end zones' outer edges over the water (east) and across the ends east of the plaza
            Block("EndWall", mStone, st, GCx1 - 0.3f, GCx1, 0f, 0.6f, GCz0, GAz0, 1f); Block("EndWall", mStone, st, GCx1 - 0.3f, GCx1, 0f, 0.6f, GAz1, GCz1, 1f);
            Barrier(GCx1, GCx1 + 0.3f, 0f, 1.6f, GCz0, GCz1);
            Block("EndWall", mStone, st, 36f, GCx1, 0f, 0.6f, GCz0, GCz0 + 0.3f, 1f); Barrier(36f, GCx1, 0f, 1.6f, GCz0 - 0.3f, GCz0);
            Block("EndWall", mStone, st, 36f, GCx1, 0f, 0.6f, GCz1 - 0.3f, GCz1, 1f); Barrier(36f, GCx1, 0f, 1.6f, GCz1, GCz1 + 0.3f);
            // the shrine in the north end zone, facing the temple, with braziers
            var sh = new Vector3(46.4f, 0f, GCz1 + 3.5f);
            Block("ShrineBase", mStone, st, sh.x - 0.8f, sh.x + 0.8f, 0f, 0.6f, sh.z - 0.8f, sh.z + 0.8f, 1f);
            Block("ShrineNiche", mRed, st, sh.x - 0.5f, sh.x + 0.6f, 0.6f, 2.2f, sh.z - 0.6f, sh.z + 0.6f, 1f);
            var fig = Piece("ShrineFigure", Meshes.Rock(0.24f, 2420, 0.1f), Lit(CityTex.Plaster(), C(200, 150, 80)), st);
            fig.transform.position = sh + new Vector3(-0.55f, 1.2f, 0f);
            Brazier(st, sh + new Vector3(-1.4f, 0f, -1.6f), 1.0f); Brazier(st, sh + new Vector3(-1.4f, 0f, 1.6f), 1.0f);
            Merge(st);
            // the crowd in the stands, shown during the afternoon match
            courtCrowd = Holder(s, "Crowd");
            Color[] cloth = { C(200, 70, 60), C(230, 200, 90), C(60, 120, 180), C(240, 236, 220), C(90, 150, 80), C(170, 90, 150) };
            for (int side = 0; side < 2; side++)
                for (int k = 0; k < 9; k++)
                {
                    var f = new GameObject("Spectator").transform; f.SetParent(courtCrowd, false);
                    f.position = new Vector3(side == 0 ? 32.4f + (k % 2) * 1.0f : 45.6f - (k % 2) * 1.0f, (k % 2) == 0 ? 5.8f : 5.45f, GAz0 + 2.5f + k * 2.8f);
                    var body = Piece("Body", Meshes.Rock(0.32f, 2430 + k + side * 9, 0.15f), Lit(CityTex.Cloth(), cloth[(k + side * 2) % cloth.Length]), f);
                    body.transform.localPosition = new Vector3(0f, 0.4f, 0f); body.transform.localScale = new Vector3(1f, 1.4f, 1f);
                    var head = Piece("Head", Meshes.Rock(0.2f, 2450 + k + side * 9, 0.1f), Lit(null, C(150, 110, 80)), f);
                    head.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                }
            courtCrowd.gameObject.SetActive(false);
            AddAct("Play ōllamalīztli", new Vector3(37f, 0f, GAz0 + 2f), 2f, StartBall);
            AddAct("Challenge a hero", new Vector3(41f, 0f, GAz0 + 2f), 2f, OpenChallenge);
        }

        // ---------- today's hero match (one a day, 15:00 to 17:00) ----------

        [AutoStaticsCleanup] static int matchKey = -1, matchRosterCount = -1; [AutoStaticsCleanup] static string matchA, matchB;

        [NoAutoStaticsCleanup] static readonly Dictionary<string, float> BallSkill = new Dictionary<string, float>
        {
            { "bram", 0.92f }, { "durgan", 0.9f }, { "aurelian", 0.8f }, { "kael", 0.8f }, { "finn", 0.78f }, { "tezca", 0.75f },
            { "griff", 0.72f }, { "reyn", 0.72f }, { "vesper", 0.72f }, { "bartholomew", 0.66f }, { "lucien", 0.66f }, { "garrick", 0.62f },
            { "kesh", 0.58f }, { "hector", 0.6f }, { "corin", 0.45f }, { "pip", 0.35f }, { "ozric", 0.35f }, { "elden", 0.3f },
        };
        static float Skill(string id) { float v; return BallSkill.TryGetValue(id, out v) || BallSkill.TryGetValue(Game.Card(id), out v) ? v : 0.5f; }

        /// <summary>Today's afternoon match between two free heroes (the same all day), if two are free.</summary>
        public static bool MatchToday(out string a, out string b)
        {
            var now = DateTime.Now;
            int key = now.Year * 1000 + now.DayOfYear;
            var roster = new List<string>();
            if (Game.Save != null && Game.Save.heroes != null) foreach (var h in Game.ActiveHeroes()) if (!roster.Contains(h.id)) roster.Add(h.id);
            if (key != matchKey || roster.Count != matchRosterCount)
            {
                matchKey = key; matchRosterCount = roster.Count; matchA = matchB = null;
                roster.Sort(string.CompareOrdinal);
                var free = new List<string>();
                var hangoutBusy = new HashSet<string>();
                foreach (var hg in Hangouts)
                {
                    if (hg.night) continue;
                    bool all = true;
                    foreach (var m in hg.members) if (!roster.Contains(m)) { all = false; break; }
                    if (all) foreach (var m in hg.members) hangoutBusy.Add(m);
                }
                foreach (var id in roster)
                {
                    if (hangoutBusy.Contains(id)) continue;
                    bool busy = false;
                    foreach (var e in HeroCityHours.AllFor(id)) for (int h = MatchFrom; h < MatchTo; h++) if (HeroCityHours.InHours(e, h)) busy = true;
                    if (!busy) free.Add(id);
                }
                var rng = new System.Random(key * 104729 + 3);
                if (free.Count >= 2)
                {
                    int i = rng.Next(free.Count), j = rng.Next(free.Count - 1); if (j >= i) j++;
                    matchA = free[i]; matchB = free[j];
                }
            }
            a = matchA; b = matchB;
            return a != null;
        }

        /// <summary>His match today, if he has one (for the Profile tab).</summary>
        public static bool MatchFor(string id, out string opponent)
        {
            string a, b; opponent = null;
            if (!MatchToday(out a, out b)) return false;
            if (id == a) opponent = b; else if (id == b) opponent = a;
            return opponent != null;
        }

        /// <summary>His match line (0 he scores, 1 you score, 2 he wins, 3 he loses), shown with his name.</summary>
        static string MatchLine(Standee who, int k)
        {
            string[] l;
            if (who == null || !LodgeLines.Match.TryGetValue(Game.Card(who.c.id), out l)) return "";
            who.hop = 0.8f;
            string line = LodgeLines.Gate(Game.Card(who.c.id), l[k]);   // owner, 24 Dec: no Bartholomew before he is freed
            return line == "" ? "" : who.c.ShortName + ": \u201c" + line + "\u201d ";
        }

        static bool MatchHour() { int h = DateTime.Now.Hour; return h >= MatchFrom && h < MatchTo; }

        static bool MatchSpot(string id, out SpotDef sp)
        {
            sp = default(SpotDef);
            string a, b;
            if (!MatchHour() || !MatchToday(out a, out b)) return false;
            if (id == a) { sp = new SpotDef(GCMidX, 0.03f, GCMidZ + 6f, 180f, 0f); return true; }
            if (id == b) { sp = new SpotDef(GCMidX, 0.03f, GCMidZ - 6f, 0f, 0f); return true; }
            return false;
        }

        // ---------- the hip rally ----------

        enum RallyPhase { Off, Pause, Incoming, Outgoing, ToRing }
        bool ballGame;
        RallyPhase phase;
        float phaseT, flight, pauseLeft;
        Vector3 fromP, toP;
        int hits, rallyScore, youPts, himPts, pointHits;
        bool glow, tapped;
        Standee rival;
        Transform ball, ringMark; Material ringMat;
        RectTransform ballPanel, pickPanel; Text ballText; GameObject hipBtn, stopBtn;

        static int BallBest { get { return PlayerPrefs.GetInt("aw.lodge3d.hipBest", 0); } set { PlayerPrefs.SetInt("aw.lodge3d.hipBest", value); PlayerPrefs.Save(); } }

        void BuildBallUi()
        {
            ballPanel = UI.Node("BallGame", hud);
            UI.Place(ballPanel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(900, 160));
            var bg = UI.Panel(ballPanel, new Color(0.08f, 0.05f, 0.04f, 0.88f));
            UI.Fill(bg.rectTransform); UI.Trim(bg, UI.Gold);
            ballText = UI.Text(ballPanel, "", 26, UI.Ink, TextAnchor.UpperCenter);
            UI.Fill(ballText.rectTransform, 20, 12, 20, 84);
            var hip = UI.Button(ballPanel, "Hip", HipTap, BtnStyle.Gold, 30); hipBtn = hip.gameObject;
            UI.Place(hip.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(300, 70));
            var stop = UI.Button(ballPanel, "Stop", EndBall, BtnStyle.Dark, 22); stopBtn = stop.gameObject;
            UI.Place(stop.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-150, 14), new Vector2(220, 58));
            ballPanel.gameObject.SetActive(false);
            pickPanel = UI.Node("BallPick", hud);
            UI.Place(pickPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 520));
            pickPanel.gameObject.SetActive(false);
        }

        static bool InAlley(Vector3 p) { return p.x > GAx0 && p.x < GAx1 && p.z > GAz0 && p.z < GAz1 && p.y < 2f; }

        void EnsureBall()
        {
            if (ball != null) return;
            ball = Piece("RubberBall", Meshes.Rock(0.17f, 7, 0.02f), Lit(null, C(40, 30, 26)), world.transform).transform;
            ringMat = Unlit(null, new Color(1f, 1f, 1f, 0.9f), 2990);
            ringMark = Piece("TimingRing", Meshes.Annulus(0.3f, 0.36f, 32, 1f), ringMat, world.transform).transform;
            ball.gameObject.SetActive(false); ringMark.gameObject.SetActive(false);
        }

        void StartBall() { BeginRally(null); }

        void OpenChallenge()
        {
            for (int i = pickPanel.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(pickPanel.GetChild(i).gameObject);
            var bg = UI.Panel(pickPanel, new Color(0.08f, 0.05f, 0.04f, 0.94f));
            UI.Fill(bg.rectTransform); UI.Trim(bg, UI.Gold);
            var title = UI.Text(pickPanel, "Challenge a hero", 30, UI.Gold, TextAnchor.UpperCenter, true, FontStyle.Bold);
            UI.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(800, 50));
            // heroes who are free right now (not in their own hours, a bath visit or today's match), nearest first
            var free = new List<Standee>();
            foreach (var s in standees)
            {
                if (s.talking || s == comer) continue;
                SpotDef ps; if (PersonalSpot(s.c.id, tod == Tod.Night, out ps)) continue;
                if (MatchSpot(s.c.id, out ps)) continue;
                free.Add(s);
            }
            var court = new Vector3(GCMidX, 0f, GCMidZ);
            free.Sort((x, y) => (x.root.position - court).sqrMagnitude.CompareTo((y.root.position - court).sqrMagnitude));
            if (free.Count == 0)
            {
                var none = UI.Text(pickPanel, "Everyone is busy right now. Try again later.", 26, UI.Ink, TextAnchor.MiddleCenter);
                UI.Place(none.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 80));
            }
            for (int i = 0; i < free.Count && i < 8; i++)
            {
                var pick = free[i];
                var b = UI.Button(pickPanel, pick.c.ShortName, () => { pickPanel.gameObject.SetActive(false); BeginRally(pick); }, BtnStyle.Gold, 24);
                UI.Place(b.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((i % 2 == 0 ? -200f : 200f), -100f - (i / 2) * 80f), new Vector2(360, 64));
            }
            var close = UI.Button(pickPanel, "Close", () => pickPanel.gameObject.SetActive(false), BtnStyle.Dark, 22);
            UI.Place(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(240, 58));
            pickPanel.gameObject.SetActive(true);
        }

        void BeginRally(Standee opp)
        {
            if (!InAlley(player.position)) { GameRoot.I.Toast("Step into the alley between the walls to play."); return; }
            EnsureBall();
            rival = opp;
            if (rival != null)
            {
                // he walks onto the court, at the other end of the alley from you
                float z = player.position.z < GCMidZ ? GCMidZ + 8f : GCMidZ - 8f;
                var at = new Vector3(GCMidX, 0.03f, z);
                rival.talking = true; rival.home = rival.target = at; rival.radius = 0f; rival.root.position = at;
            }
            StopWatching();
            ballGame = true; youPts = himPts = 0; rallyScore = 0; hits = 0;
            ballPanel.gameObject.SetActive(true); hipBtn.SetActive(true); stopBtn.SetActive(true);
            Serve(rival != null ? "First to 5. " + HipVerb + " as the ring meets the ball." : "Keep it up with your hip. " + HipVerb + " as the ring meets the ball.");
        }

        Vector3 YouHip() { return player.position + Vector3.up * 0.9f + (cam != null ? cam.transform.forward * 0.4f : Vector3.zero); }
        Vector3 FarEnd()
        {
            if (rival != null) return rival.root.position + Vector3.up * 0.9f;
            float dir = player.position.z < GCMidZ ? 1f : -1f;   // in practice it runs up the west slope and back
            return new Vector3(GAx0 + 0.4f, 0.6f, player.position.z + dir * 7f);
        }

        void Serve(string lead)
        {
            pointHits = 0; flight = 1.6f; glow = false; tapped = false;
            fromP = FarEnd(); toP = YouHip();
            phase = RallyPhase.Pause; pauseLeft = 1.2f;
            ball.position = fromP; ball.gameObject.SetActive(true);
            Show(lead);
        }

        void Show(string lead)
        {
            string tally = rival != null ? "You " + youPts + "  ·  " + rival.c.ShortName + " " + himPts : "Hits " + hits + "  ·  Score " + rallyScore + "  ·  Best " + BallBest;
            ballText.text = lead + "\n" + tally;
        }

        void HipTap()
        {
            if (!ballGame || phase != RallyPhase.Incoming || tapped) return;
            tapped = true;
            float err = (phaseT - 1f) * flight;   // seconds early (-) or late (+)
            float a = Mathf.Abs(err);
            if (a > 0.22f) { Missed(err < 0f ? "Too early!" : "Too late!"); return; }
            bool perfect = a < 0.09f;
            hits++; pointHits++;
            rallyScore += perfect ? 2 : 1;
            AudioManager.I.Sfx(perfect ? "buff" : "click");
            if (perfect) Pad.PerfectHit();
            if (glow && perfect)
            {
                // through the stone ring: an outright win
                fromP = ball.position; toP = (GRings[0] - ball.position).sqrMagnitude < (GRings[1] - ball.position).sqrMagnitude ? GRings[0] : GRings[1];
                phase = RallyPhase.ToRing; phaseT = 0f; flight = 0.9f;
                Show("Perfect! It's heading for the ring!");
                return;
            }
            fromP = ball.position; toP = FarEnd();
            phase = RallyPhase.Outgoing; phaseT = 0f;
            Show(perfect ? "Perfect hit!" : "Good hit.");
        }

        void Missed(string what)
        {
            phase = RallyPhase.Pause; pauseLeft = 1.4f;
            ringMark.gameObject.SetActive(false);
            if (rival == null)
            {
                bool best = rallyScore > BallBest; if (best) BallBest = rallyScore;
                string end = what + " The ball drops. Score " + rallyScore + (best ? ". A new best!" : ".");
                hits = 0; rallyScore = 0; Serve(end); pauseLeft = 1.6f;
                return;
            }
            himPts++;
            if (himPts >= 5) { FinishMatch(false, MatchLine(rival, 2) + rival.c.ShortName + " wins the match."); return; }
            Serve(MatchLine(rival, 0));
        }

        void FinishMatch(bool youWon, string what)
        {
            var who = rival;
            ballGame = false; phase = RallyPhase.Off;
            ball.gameObject.SetActive(false); ringMark.gameObject.SetActive(false);
            ballPanel.gameObject.SetActive(false);
            if (who != null)
            {
                bool up = Game.AddBond(who.c.id, MatchBond);
                Game.Commit();
                GameRoot.I.Toast(what + "  +" + MatchBond + " bond with " + who.c.ShortName + (up ? ". Bond rose to " + Game.Owned(who.c.id).bond + "!" : ""));
                ReleaseRival();
            }
            else GameRoot.I.Toast(what);
        }

        void ReleaseRival()
        {
            if (rival == null) return;
            var sp = RoutineSpot(rival.c.id, tod == Tod.Night);
            rival.talking = false; rival.home = rival.target = sp.at; rival.radius = sp.wander;
            rival = null;
        }

        void EndBall()
        {
            ballGame = false; phase = RallyPhase.Off;
            if (ball != null) ball.gameObject.SetActive(false);
            if (ringMark != null) ringMark.gameObject.SetActive(false);
            if (ballPanel != null) ballPanel.gameObject.SetActive(false);
            if (rival == null && rallyScore > BallBest) BallBest = rallyScore;
            ReleaseRival();
        }

        static Vector3 Arc(Vector3 a, Vector3 b, float t, float h) { return Vector3.Lerp(a, b, t) + Vector3.up * h * 4f * t * (1f - t); }

        void UpdateBall(float dt)
        {
            UpdateCourtMatch(dt);
            if (!ballGame) return;
            if (!InAlley(player.position) && moveInput.sqrMagnitude > 0.1f) { EndBall(); return; }
            switch (phase)
            {
                case RallyPhase.Pause:
                    if ((pauseLeft -= dt) <= 0f) { phase = RallyPhase.Incoming; phaseT = 0f; tapped = false; glow = pointHits > 0 && (hits % 5) == 4; fromP = FarEnd(); }
                    return;
                case RallyPhase.Incoming:
                {
                    toP = YouHip();
                    phaseT += dt / flight;
                    ball.position = Arc(fromP, toP, Mathf.Min(phaseT, 1.15f), 2.2f);
                    ringMark.gameObject.SetActive(true);
                    ringMark.position = ball.position;
                    if (cam != null) ringMark.rotation = Quaternion.LookRotation(ringMark.position - cam.transform.position);
                    float k = Mathf.Clamp01((phaseT - 0.3f) / 0.7f);
                    ringMark.localScale = Vector3.one * Mathf.Lerp(4.5f, 1f, k);
                    ringMat.color = glow ? new Color(1f, 0.82f, 0.25f, 0.95f) : new Color(1f, 1f, 1f, 0.9f);
                    if (phaseT > 1f + 0.22f / flight) Missed("Missed!");
                    return;
                }
                case RallyPhase.Outgoing:
                    ringMark.gameObject.SetActive(false);
                    phaseT += dt / flight;
                    ball.position = Arc(fromP, toP, Mathf.Min(phaseT, 1f), 2.2f);
                    if (phaseT < 1f) return;
                    flight = Mathf.Max(0.6f, flight * 0.94f);
                    if (rival != null)
                    {
                        float miss = 0.06f + (1f - Skill(rival.c.id)) * 0.18f + pointHits * 0.012f;
                        rival.hop = 0.8f;
                        if (Random.value < miss)
                        {
                            youPts++;
                            AudioManager.I.Sfx("buff");
                            if (youPts >= 5) { FinishMatch(true, MatchLine(rival, 3) + "You win the match."); return; }
                            Serve(MatchLine(rival, 1));
                            return;
                        }
                    }
                    fromP = ball.position; phase = RallyPhase.Incoming; phaseT = 0f; tapped = false; glow = (hits % 5) == 4;
                    return;
                case RallyPhase.ToRing:
                    phaseT += dt / flight;
                    ball.position = Arc(fromP, toP, Mathf.Min(phaseT, 1f), 1.2f);
                    if (phaseT < 1f) return;
                    rallyScore += 10;
                    Pad.ThroughTheRing();
                    if (rival != null) { youPts = 5; FinishMatch(true, "Through the stone ring! " + MatchLine(rival, 3)); return; }
                    bool best = rallyScore > BallBest; if (best) BallBest = rallyScore;
                    string end = "Through the stone ring! Score " + rallyScore + (best ? ". A new best!" : ".");
                    hits = 0; rallyScore = 0; Serve(end);
                    return;
            }
        }

        // ---------- the heroes' afternoon match, played out while you watch ----------

        Transform watchBall;
        float watchT; int watchA, watchB; bool watchToA; System.Random watchRng; bool watchDone;
        bool watching;

        void UpdateCourtMatch(float dt)
        {
            string a, b;
            bool on = MatchHour() && MatchToday(out a, out b);
            if (courtCrowd != null && courtCrowd.gameObject.activeSelf != on) courtCrowd.gameObject.SetActive(on);
            if (!on || ballGame || player == null) { StopWatching(); return; }
            MatchToday(out a, out b);
            var sa = Member(a); var sb = Member(b);
            bool near = (player.position - new Vector3(GCMidX, 0f, GCMidZ)).magnitude < 22f;
            if (sa == null || sb == null || sa.talking || sb.talking || !near || !InAlley(sa.root.position) || !InAlley(sb.root.position)) { StopWatching(); return; }
            if (!watching)
            {
                watching = true; watchA = watchB = 0; watchT = 0f; watchToA = true; watchDone = false;
                var now = DateTime.Now; watchRng = new System.Random(now.Year * 1000 + now.DayOfYear);
                if (watchBall == null) watchBall = Piece("MatchBall", Meshes.Rock(0.17f, 8, 0.02f), Lit(null, C(40, 30, 26)), world.transform).transform;
                watchBall.gameObject.SetActive(true);
                ballPanel.gameObject.SetActive(true); hipBtn.SetActive(false); stopBtn.SetActive(false);
            }
            if (watchDone) return;
            watchT += dt / 1.3f;
            Vector3 pa = sa.root.position + Vector3.up * 0.9f, pb = sb.root.position + Vector3.up * 0.9f;
            watchBall.position = watchToA ? Arc(pb, pa, Mathf.Min(watchT, 1f), 2.2f) : Arc(pa, pb, Mathf.Min(watchT, 1f), 2.2f);
            if (watchT < 1f) { WatchText(sa, sb, ""); return; }
            watchT = 0f;
            var hitter = watchToA ? sa : sb;
            hitter.hop = 0.7f;
            float miss = 0.08f + (1f - Skill(hitter.c.id)) * 0.2f;
            if (watchRng.NextDouble() < miss)
            {
                if (watchToA) watchB++; else watchA++;
                if (watchA >= 5 || watchB >= 5)
                {
                    watchDone = true; watchBall.gameObject.SetActive(false);
                    var win = watchA >= 5 ? sa : sb; var lose = watchA >= 5 ? sb : sa;
                    WatchText(sa, sb, win.c.ShortName + " wins! " + MatchLine(win, 2) + " " + MatchLine(lose, 3));
                    return;
                }
                WatchText(sa, sb, hitter.c.ShortName + " misses!");
            }
            watchToA = !watchToA;
        }

        void WatchText(Standee sa, Standee sb, string lead)
        {
            if (ballText == null) return;
            ballText.text = (lead.Length > 0 ? lead : "The afternoon match") + "\n" + sa.c.ShortName + " " + watchA + "  ·  " + sb.c.ShortName + " " + watchB;
        }

        void StopWatching()
        {
            if (!watching) return;
            watching = false;
            if (watchBall != null) watchBall.gameObject.SetActive(false);
            if (!ballGame && ballPanel != null) ballPanel.gameObject.SetActive(false);
        }
    }
}
