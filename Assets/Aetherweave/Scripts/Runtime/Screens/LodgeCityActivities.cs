using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>
    /// Things to do in the 3D Lodge: hero routines through the day, seats you can sit on (a hero sometimes comes
    /// over), fishing (with a log, and fish as gifts), Honey Treats for Gold at a market stall, and dice for Gold
    /// at Hildergrant's table (capped each day).
    /// </summary>
    public partial class LodgeCityScreen
    {
        // =====================================================================
        // nearby activities: anything you can use with the Talk button
        // =====================================================================

        class Act { public string label; public Vector3 at; public float reach; public Action use; }
        readonly List<Act> acts = new List<Act>();
        Act nearAct;

        void AddAct(string label, Vector3 at, float reach, Action use) { acts.Add(new Act { label = label, at = at, reach = reach, use = use }); }

        /// <summary>The closest activity within reach (only when no hero, canoe or board is closer to hand).</summary>
        void UpdateNearAct()
        {
            nearAct = null;
            if (sitting != null || fishing != FishState.Off || ballGame) return;
            if (talkingTo != null || riding != null || scene != null || near != null || nearBoard != null || dockCanoe != null) return;
            float best = float.MaxValue;
            var p = player.position;
            foreach (var a in acts)
            {
                if (Mathf.Abs(a.at.y - p.y) > 1.2f) continue;
                var d = a.at - p; d.y = 0;
                float m = d.magnitude;
                if (m < a.reach && m < best) { best = m; nearAct = a; }
            }
        }

        // =====================================================================
        // hero routines
        // =====================================================================

        /// <summary>Open places a hero can spend the afternoon (12:00 to 16:59).</summary>
        static readonly Vector3[] AfternoonSpots =
        {
            new Vector3(4.6f, 0f, 1.2f), new Vector3(-4.6f, 0f, -1.4f), new Vector3(9f, 0f, -10f), new Vector3(-9.5f, 0f, -12.5f),
            new Vector3(34.5f, 0f, -17f), new Vector3(34.5f, 0f, 4.5f), new Vector3(26f, 0f, 1f),
            new Vector3(-26f, 0f, -6f), new Vector3(-25f, 0f, 9f), new Vector3(-26.5f, 0f, 17.6f),
            new Vector3(-20.5f, 0f, -50.5f), new Vector3(12f, 0f, -50.5f), new Vector3(2.2f, 0f, -31f),
            new Vector3(38.4f, 0f, 17.4f), new Vector3(-32.6f, 0f, -60.6f), new Vector3(-2.5f, 0f, -38f),
            new Vector3(37f, 0.03f, -100f), new Vector3(41f, 0.03f, -64f), new Vector3(-4.5f, 0f, 29f), new Vector3(4.5f, 0f, 30.5f)
        };

        static bool Afternoon { get { int h = DateTime.Now.Hour; return h >= 12 && h < 17; } }

        /// <summary>Where a hero is right now: his day spot in the morning, his night spot after dark, and for half
        /// the cast an afternoon spot somewhere else in the city.</summary>
        /// <summary>A hero's personal-area hours (his room, camp, loft, yard...). These win over hangouts and his usual spot.
        /// The hours themselves are in HeroCityHours (the Profile tab shows them).</summary>
        static bool PersonalSpot(string id, bool night, out SpotDef sp)
        {
            id = Game.Card(id);
            sp = default(SpotDef);
            if (MatchSpot(id, out sp)) return true;   // today's match at the Great Ball Court
            if (BathSpot(id, out sp)) return true;   // his bath visit today (LodgeCityBaths)
            int hour = DateTime.Now.Hour;
            // Kanek at home in the morning (8:00 to 10:59); Xook fishing off the end of the dock (5:00 to 8:59)
            if (id == "ollin" && HeroCityHours.IsOut(id)) { sp = new SpotDef(10.4f, Upper, 27.6f, 270f, 0.4f); return true; }   // his steward's room
            if (id == "kusi" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-131.6f, 0f, -15.6f, 270f, 0.6f); return true; }   // Kusi stretching at the West Gate at dawn
            if (id == "marrek" && HeroCityHours.IsOut(id)) { sp = new SpotDef(74.6f, 0f, 97.4f, 180f, 0.4f); return true; }
            if (id == "finn" && HeroCityHours.IsOut(id)) { sp = new SpotDef(99.5f, 0f, 162.6f - NorthCut, 0f, 0.2f); return true; }
            // Garrick at his forge late in the evening (20:00 to 22:59); Durgan lifting stones in the Carving Yard (13:00 to 15:59)
            if (id == "garrick" && HeroCityHours.IsOut(id)) { sp = new SpotDef(63.0f, 0f, -33.4f, 90f, 0.4f); return true; }
            if (id == "durgan" && HeroCityHours.IsOutAt(id, "The Great Bathhouse")) { sp = new SpotDef(34f, BathFloorY, -126.6f, 180f, 0.6f); return true; }   // cannonballs at the Great Bathhouse
            if (id == "durgan" && HeroCityHours.IsOutAt(id, "The Carving Yard")) { sp = new SpotDef(89.5f, 0f, -50.5f, 0f, 1.0f); return true; }
            // Jasper at home writing in the evening (19:00 to 20:59)
            if (id == "jasper" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-97.4f, 0f, 2.6f, 0f, 0.4f ); return true; }
            // Ozric at home over his kettle in the evening (18:00 to 20:59); Toma in his lantern workshop in the morning (9:00 to 11:59)
            if (id == "ozric" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-56.4f, 0f, -77.6f, 180f, 0.4f ); return true; }
            if (id == "toma" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-96.4f, 0f, -34.2f, 0f, 0.4f ); return true; }
            // Suamo at his guest house hearth at dawn (5:00 to 6:59); Nsaku cooks his stew at home (15:00 to 16:59); Ishan on his star platform (21:00 to 22:59)
            if (id == "brannoc" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-43.4f, 0f, 164f - NorthCut, 90f, 0.4f); return true; }
            if (id == "griff" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-15.4f, 0f, 164f - NorthCut, 90f, 0.4f); return true; }
            if (id == "ishan" && HeroCityHours.IsOut(id)) { sp = new SpotDef(78.6f, 2.4f, 164.8f - NorthCut, 0f, 0.3f); return true; }
            // Bartholomew in his workshop in the quiet morning and the evening; Lucien on his moon terrace at night
            if (id == "bartholomew" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-40.5f, 0f, -155.5f + SouthCut, 0f, 0.4f); return true; }
            if (id == "lucien" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-178.4f + WestCut, CityWallH, 108f, 90f, 0.3f); return true; }
            // Lumen on his stage in the late afternoon; Caelum dancing in his pavilion into the evening (they share 17:00)
            if (id == "lumen" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-77f, 0.6f, 166.5f - NorthCut, 180f, 0.6f); return true; }
            if (id == "caelum" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-67f, 0.15f, 165f - NorthCut, 180f, 1.6f); return true; }
            // Hildergrant at cards in his parlour after the market closes; Vesper hiding from the midday sun under his arch
            if (id == "hildergrant" && HeroCityHours.IsOut(id)) { sp = new SpotDef(164.4f - EastCut, 0f, 4.25f, 90f, 0.4f); return true; }
            if (id == "vesper" && HeroCityHours.IsOut(id)) { sp = new SpotDef(73.6f, -0.5f, WallZS + 8.45f, 0f, 0.2f); return true; }
            // Mateo's morning drills in his salle; Noct in his bell tower at dusk
            if (id == "kael" && HeroCityHours.IsOut(id)) { sp = new SpotDef(164f - EastCut, 0f, -66f, 90f, 0.8f); return true; }
            if (id == "noct" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-67f, CityWallH, WallZS + 1.6f, 0f, 0.3f); return true; }
            // Corin opens his clinic in the morning
            if (id == "corin" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-17f, 0f, -155.6f + SouthCut, 0f, 0.4f); return true; }
            // Kesh haggles at the east market in the evening; Aurelian sits on his water steps in the afternoon
            if (id == "kesh" && HeroCityHours.IsOutAt(id, "The Great Bathhouse")) { sp = new SpotDef(26f, BathFloorY, -126.6f, 180f, 0.3f); return true; }   // a soak before the market
            if (id == "kesh" && HeroCityHours.IsOutAt(id, "The East Ring Market")) { sp = new SpotDef(161f - EastCut, 0f, 32f, 90f, 0.5f); return true; }
            if (id == "aurelian" && HeroCityHours.IsOut(id)) { sp = new SpotDef(174.6f - EastCut, 0f, 65f, 270f, 0.3f); return true; }
            // Elden teaches at the school in the morning (9:00 to 10:59); Thane tends his grove at dawn (5:00 to 6:59)
            if (id == "elden" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-167.9f + WestCut, 0.4f, 11f, 90f, 0.3f); return true; }
            if (id == "thane" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-175.6f + WestCut, 0f, 53f, 270f, 0.4f); return true; }
            // Linden waters his herb garden in the west fields early in the morning (5:00 to 7:59)
            if (id == "rowan" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-201.6f + WestCut, 0f, -29f, 270f, 0.5f ); return true; }
            // Tlachi closes up the gate at dusk (17:00 to 19:59) in his warden's room in the gatehouse
            if (id == "hector" && HeroCityHours.IsOut(id)) { sp = new SpotDef(-9.6f, 0f, -49.6f, 90f, 0.4f ); return true; }
            // Bram trains in his yard on the mainland at dawn (5:00 to 7:59)
            if (id == "bram" && HeroCityHours.IsOut(id)) { sp = new SpotDef(BramRing.x - 1f, 0f, BramRing.z, 90f, 0.6f ); return true; }
            // Pip is in his loft at bedtime (20:00 to 21:59), finding reasons not to sleep
            if (id == "pip" && HeroCityHours.IsOut(id)) { sp = new SpotDef(38.6f, LoftY, -35.6f, 200f, 0.4f ); return true; }
            // Reyn keeps watch from his island camp late at night (21:00 to 4:59)
            if (id == "reyn" && night && HeroCityHours.IsOut(id)) { sp = new SpotDef(ReynIsle.x + 1.5f, 0f, ReynIsle.z + 1.2f, 230f, 0.4f ); return true; }
            // Tezca spends the evening (17:00 to 19:59) in his room, practising speeches at the mirror
            if (id == "tezca" && !night && HeroCityHours.IsOut(id)) { sp = new SpotDef(27.4f, 0f, 87.6f, 250f, 0.5f ); return true; }
            // the newest heroes (23 Dec): Tzayul oils the drums up in the Drum Loft in the afternoon (his outing's own seat,
            // which the reachability check covers). The others already stand at their hours' place
            if (id == "tzayul" && HeroCityHours.IsOutAt(id, "The Drum Loft")) { sp = new SpotDef(31.1f, HHLoft, -62.2f, 80f, 0.3f); return true; }
            return false;
        }

        static SpotDef RoutineSpot(string id, bool night)
        {
            id = Game.Card(id);
            SpotDef ps;
            if (PersonalSpot(id, night, out ps)) return ps;
            var sp = Spot(id, night);
            if (night || !Afternoon) return sp;
            int hash = 0;
            foreach (char ch in id) hash = hash * 31 + ch;
            hash = Mathf.Abs(hash);
            if (hash % 2 == 1) return sp;   // this one keeps to his usual place all day
            var at = AfternoonSpots[(hash / 2) % AfternoonSpots.Length];
            return new SpotDef(at.x, at.y, at.z, sp.face, 0.8f);
        }

        int routineHour = -1;

        /// <summary>When the afternoon starts or ends while you play, heroes you can't see move to their new places.</summary>
        void UpdateRoutines()
        {
            int h = DateTime.Now.Hour;
            if (h == routineHour) return;
            bool first = routineHour == -1;   // -2 means "an hour change is waiting to be applied"
            routineHour = h;
            if (first) return;
            foreach (var s in standees)
            {
                if (s.talking || s == comer) continue;
                var sp = RoutineSpot(s.c.id, tod == Tod.Night);
                if ((sp.at - s.home).sqrMagnitude < 0.5f) continue;
                if ((s.root.position - player.position).magnitude < 25f || (sp.at - player.position).magnitude < 25f) { routineHour = -2; continue; }   // try again later
                s.home = s.target = sp.at; s.radius = sp.wander;
                s.root.position = sp.at;
            }
        }

        // =====================================================================
        // seats
        // =====================================================================

        class Seat { public Vector3 at; public float face; }
        Seat sitting;
        float sitTime;
        Standee comer; Vector3 comerHome; float comerRadius; bool comerTried;

        /// <summary>A seat: its top at "at", facing "face" degrees (0 = north) when you sit.</summary>
        void AddSeat(Vector3 at, float face)
        {
            var seat = new Seat { at = at, face = face };
            var stand = at + Quaternion.Euler(0, face, 0) * Vector3.forward * 0.7f;
            stand.y = at.y - 0.45f < 0.3f ? 0f : at.y - 0.45f;
            AddAct("Sit down", new Vector3(at.x, stand.y, at.z), 1.4f, () => SitDown(seat));
        }

        void SitDown(Seat s)
        {
            sitting = s; sitTime = 0f; comerTried = false;
            yaw = s.face; pitch = 4f;
        }

        void StandUp()
        {
            if (sitting == null) return;
            var at = sitting.at + Quaternion.Euler(0, sitting.face, 0) * Vector3.forward * 0.8f;
            at.y = Mathf.Max(0f, sitting.at.y - 0.45f) + 0.05f;
            sitting = null;
            PlacePlayer(at, yaw);
            if (comer != null) { comer.home = comerHome; comer.target = comerHome; comer.radius = comerRadius; comer = null; }
        }

        /// <summary>While you sit: after a while a hero nearby may wander over to keep you company.</summary>
        void UpdateSit(float dt)
        {
            sitTime += dt;
            if (comerTried || sitTime < 6f) return;
            comerTried = true;
            if (Random.value > 0.45f) return;
            Standee best = null; float bd = 12f;
            foreach (var s in standees)
            {
                if (s.talking) continue;
                var d = s.root.position - sitting.at;
                if (Mathf.Abs(d.y) > 1.2f) continue;
                d.y = 0;
                if (d.magnitude < bd) { bd = d.magnitude; best = s; }
            }
            if (best == null) return;
            comer = best; comerHome = best.home; comerRadius = best.radius;
            var spot = sitting.at + Quaternion.Euler(0, sitting.face, 0) * Vector3.forward * 1.5f;
            spot.y = best.home.y;
            best.home = best.target = spot; best.radius = 0.05f;   // a tiny radius so he still walks
        }

        // =====================================================================
        // fishing
        // =====================================================================

        enum FishState { Off, Waiting, Bite }
        FishState fishing = FishState.Off;
        float fishTimer;
        Vector3 fishFacing;
        Transform bobber;
        RectTransform fishPanel;
        Text fishText;
        Button fishReel;

        struct FishKind { public string id, name; public int rarity, bond; public bool nightOnly; public FishKind(string id, string name, int rarity, int bond, bool night = false) { this.id = id; this.name = name; this.rarity = rarity; this.bond = bond; nightOnly = night; } }

        /// <summary>The lake's fish. rarity: 0 common, 1 uncommon, 2 rare, 3 very rare. bond: what it gives as a gift.</summary>
        [NoAutoStaticsCleanup] static readonly FishKind[] Fishes =
        {
            new FishKind("minnow", "Lake Minnow", 0, 20), new FishKind("charal", "Silver Charal", 0, 20), new FishKind("carp", "Mud Carp", 0, 25),
            new FishKind("perch", "Jade Perch", 1, 40), new FishKind("sunscale", "Sunscale Carp", 2, 80),
            new FishKind("moonpike", "Moon Pike", 2, 80, true), new FishKind("golden", "Golden Charal", 3, 150)
        };

        static string FishKey(string id) { return "aw.lodge3d.fish." + id; }
        static int FishCount(string id) { return PlayerPrefs.GetInt(FishKey(id), 0); }
        static int FishCaught(string id) { return PlayerPrefs.GetInt(FishKey(id) + ".total", 0); }

        void AddFishingSpot(Vector3 at, float faceYaw)
        {
            AddAct("Fish", at, 1.6f, () => StartFishing(at, faceYaw));
        }

        void BuildFishUi()
        {
            fishPanel = UI.Node("Fishing", hud);
            UI.Place(fishPanel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(900, 170));
            var bg = UI.Panel(fishPanel, new Color(0.08f, 0.05f, 0.04f, 0.88f));
            UI.Fill(bg.rectTransform); UI.Trim(bg, UI.Gold);
            fishText = UI.Text(fishPanel, "", 28, UI.Ink, TextAnchor.UpperCenter);
            UI.Fill(fishText.rectTransform, 20, 14, 20, 90);
            fishReel = UI.Button(fishPanel, "Reel in!", Reel, BtnStyle.Gold, 26);
            UI.Place(fishReel.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(260, 66));
            var log = UI.Button(fishPanel, "Fish log", ShowFishLog, BtnStyle.Dark, 22);
            UI.Place(log.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(150, 16), new Vector2(220, 60));
            var stop = UI.Button(fishPanel, "Stop", StopFishing, BtnStyle.Dark, 22);
            UI.Place(stop.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-150, 16), new Vector2(220, 60));
            fishPanel.gameObject.SetActive(false);
        }

        void StartFishing(Vector3 at, float faceYaw)
        {
            fishFacing = Quaternion.Euler(0, faceYaw, 0) * Vector3.forward;
            yaw = faceYaw; pitch = 18f;
            if (bobber == null)
            {
                var b = Piece("Bobber", Meshes.Cylinder(0.09f, 0.22f, 10, 1f), Lit(null, C(220, 60, 40)), world.transform);
                bobber = b.transform;
            }
            var w = at + fishFacing * 3.4f; w.y = -1.62f;
            bobber.position = w;
            bobber.gameObject.SetActive(true);
            fishPanel.gameObject.SetActive(true);
            Cast();
        }

        void Cast()
        {
            fishing = FishState.Waiting;
            fishTimer = Random.Range(2.5f, 7f);
            fishText.text = "Waiting for a bite...";
            fishReel.interactable = false;
        }

        void StopFishing()
        {
            fishing = FishState.Off;
            if (bobber != null) bobber.gameObject.SetActive(false);
            if (fishPanel != null) fishPanel.gameObject.SetActive(false);
        }

        void UpdateFishing(float dt)
        {
            if (fishing == FishState.Off) return;
            if (moveInput.sqrMagnitude > 0.25f) { StopFishing(); return; }
            fishTimer -= dt;
            var p = bobber.position;
            if (fishing == FishState.Waiting)
            {
                p.y = -1.62f + Mathf.Sin(Time.time * 2.4f) * 0.025f;
                if (fishTimer <= 0f)
                {
                    fishing = FishState.Bite; fishTimer = 0.95f;
                    fishText.text = "A bite! Reel in!";
                    fishReel.interactable = true;
                    AudioManager.I.Sfx("click");
                }
            }
            else
            {
                p.y = -1.62f - 0.12f - Mathf.Abs(Mathf.Sin(Time.time * 20f)) * 0.05f;
                if (fishTimer <= 0f) { fishText.text = "It got away. Casting again..."; Cast(); fishTimer += 1.2f; }
            }
            bobber.position = p;
        }

        void Reel()
        {
            if (fishing != FishState.Bite) return;
            var f = RollFish();
            PlayerPrefs.SetInt(FishKey(f.id), FishCount(f.id) + 1);
            bool firstTime = FishCaught(f.id) == 0;
            PlayerPrefs.SetInt(FishKey(f.id) + ".total", FishCaught(f.id) + 1);
            PlayerPrefs.Save();
            AudioManager.I.Sfx(f.rarity >= 2 ? "buff" : "heart");
            GameRoot.I.Toast("You caught a " + f.name + "!" + (firstTime ? " New in your fish log." : ""));
            Cast();
            fishText.text = "You caught a " + f.name + ". Casting again...";
        }

        FishKind RollFish()
        {
            bool night = tod == Tod.Night;
            float r = Random.value;
            int rarity = r < 0.03f ? 3 : r < 0.15f ? 2 : r < 0.42f ? 1 : 0;
            var pool = new List<FishKind>();
            foreach (var f in Fishes) if (f.rarity == rarity && (!f.nightOnly || night)) pool.Add(f);
            if (pool.Count == 0) foreach (var f in Fishes) if (f.rarity == 0) pool.Add(f);
            return pool[Random.Range(0, pool.Count)];
        }

        void ShowFishLog()
        {
            var m = GameRoot.I.Modal(760);
            GameRoot.ModalTitle(m, "Fish log");
            int kinds = 0;
            foreach (var f in Fishes) if (FishCaught(f.id) > 0) kinds++;
            GameRoot.ModalText(m, kinds + " of " + Fishes.Length + " kinds caught. Fish make gifts for heroes.", 22, UI.Mute);
            foreach (var f in Fishes)
            {
                int total = FishCaught(f.id);
                string stars = f.rarity == 0 ? "common" : f.rarity == 1 ? "uncommon" : f.rarity == 2 ? "rare" : "very rare";
                string line = total > 0
                    ? f.name + "  " + stars + "   caught " + total + ", have " + FishCount(f.id) + "   ·  +" + f.bond + " bond as a gift" + (f.nightOnly ? "  (night)" : "")
                    : "???  " + stars + (f.nightOnly ? "  (bites at night)" : "");
                GameRoot.ModalText(m, line, 22, total > 0 ? UI.Ink : UI.Mute);
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        /// <summary>Adds a button for each fish you have to the gift menu.</summary>
        void AddFishGifts(RectTransform m, CharacterData c, bool maxed)
        {
            foreach (var f in Fishes)
            {
                int have = FishCount(f.id);
                if (have <= 0) continue;
                var ff = f;
                var b = UI.Button(m, f.name + "  (you have " + have + ")  ·  +" + f.bond + " bond", () => { GameRoot.I.CloseModal(); GiftFish(ff); }, BtnStyle.Dark, 24);
                UI.Size(b, -1, 60); b.interactable = !maxed;
            }
        }

        void GiftFish(FishKind f)
        {
            if (talkingTo == null || FishCount(f.id) <= 0) return;
            var c = talkingTo.c;
            var h = Game.Owned(c.id);
            if (h == null || h.bond >= Game.BondCap(h.id)) return;
            PlayerPrefs.SetInt(FishKey(f.id), FishCount(f.id) - 1); PlayerPrefs.Save();
            bool up = Game.AddBond(c.id, f.bond);
            Game.Commit();
            AudioManager.I.Sfx("heart");
            talkingTo.hop = 1f;
            GameRoot.I.Toast("+" + f.bond + " bond with " + c.ShortName + (up ? ". Bond rose to " + Game.Owned(c.id).bond + "! New stories may be open." : ""));
            if (up) AudioManager.I.Sfx("buff");
            Say(pool.Count > 0 ? pool[Random.Range(0, pool.Count)].text : "For me? Thank you!", Emotion.Happy);
        }

        // =====================================================================
        // the treat stall and the dice table
        // =====================================================================

        const int TreatPrice = 90;   // the Shop's price for a Honey Treat

        void ShowTreatStall()
        {
            var m = GameRoot.I.Modal(720);
            GameRoot.ModalTitle(m, "Honey Treats");
            GameRoot.ModalText(m, "Sweet cakes heroes love, " + TreatPrice.ToString("N0") + " beans each. +" + Shop.GiftBond("", true) + " bond as a gift. You have " + Game.Save.treats + ".", 22, UI.Mute);
            foreach (int n in new[] { 1, 5 })
            {
                int cost = TreatPrice * n, count = n;
                var b = UI.Button(m, "Buy " + n + "  ·  " + cost.ToString("N0") + " beans", () =>
                {
                    if (Game.Save.gold < cost) return;
                    Game.Save.gold -= cost; Game.Save.treats += count; Game.Commit();
                    GameRoot.I.RefreshTopBar(); GameRoot.I.CloseModal();
                    AudioManager.I.Sfx("click");
                    GameRoot.I.Toast("+" + count + " Honey Treat" + (count > 1 ? "s" : "") + ". Give them to heroes when you talk.");
                }, n == 1 ? BtnStyle.Gold : BtnStyle.Dark, 24);
                UI.Size(b, -1, 62); b.interactable = Game.Save.gold >= cost;
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        const int DiceRollsPerDay = 10;
        static string DiceDayKey { get { return "aw.lodge3d.dice." + DateTime.Now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture); } }
        static int DiceRollsLeft { get { return DiceRollsPerDay - PlayerPrefs.GetInt(DiceDayKey, 0); } }

        void ShowDice(string result = null)
        {
            var m = GameRoot.I.Modal(780);
            GameRoot.ModalTitle(m, "Dice");
            GameRoot.ModalText(m, result ?? "You and the house each roll two dice. Higher total wins the bet; a tie gives it back.", 22, result != null ? UI.Ink : UI.Mute);
            GameRoot.ModalText(m, "Rolls left today: " + DiceRollsLeft + " of " + DiceRollsPerDay + "   ·   Beans: " + Game.Save.gold.ToString("N0"), 22, UI.Mute);
            foreach (int bet in new[] { 10, 50, 100 })
            {
                int stake = bet;
                var b = UI.Button(m, "Bet " + bet.ToString("N0") + " beans", () => { GameRoot.I.CloseModal(); RollDice(stake); }, bet == 10 ? BtnStyle.Gold : BtnStyle.Dark, 24);
                UI.Size(b, -1, 60); b.interactable = Game.Save.gold >= bet && DiceRollsLeft > 0;
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        void RollDice(int bet)
        {
            if (Game.Save.gold < bet || DiceRollsLeft <= 0) return;
            PlayerPrefs.SetInt(DiceDayKey, PlayerPrefs.GetInt(DiceDayKey, 0) + 1); PlayerPrefs.Save();
            int a1 = Random.Range(1, 7), a2 = Random.Range(1, 7), b1 = Random.Range(1, 7), b2 = Random.Range(1, 7);
            int you = a1 + a2, house = b1 + b2;
            string res = "You rolled " + a1 + " + " + a2 + " = " + you + ". The house rolled " + b1 + " + " + b2 + " = " + house + ". ";
            if (you > house) { Game.Save.gold += bet; res += "You win " + bet.ToString("N0") + " beans!"; AudioManager.I.Sfx("buff"); }
            else if (you < house) { Game.Save.gold -= bet; res += "You lose " + bet.ToString("N0") + " beans."; AudioManager.I.Sfx("click"); }
            else res += "A tie. Your bet comes back.";
            Game.Commit();
            GameRoot.I.RefreshTopBar();
            ShowDice(res);
        }

        // =====================================================================
        // setting up
        // =====================================================================

        void BuildActivities()
        {
            // fishing from the bridges and over the causeway walls
            AddFishingSpot(new Vector3(-33f, 1.25f, -12.9f), 180f);
            AddFishingSpot(new Vector3(-33f, 1.25f, 14.9f), 0f);
            AddFishingSpot(new Vector3(-3.5f, 0f, -36.8f), -90f);
            AddFishingSpot(new Vector3(3.5f, 0f, -40f), 90f);
            // the treat stall (front of the north-east stall) and the dice table
            AddAct("Buy Honey Treats", new Vector3(39.9f, 0f, 10f), 1.8f, () => ShowTreatStall());
            AddAct("Play dice", new Vector3(27f, 0f, -24f), 2.6f, () => ShowDice());
            BuildFarmActs();   // the farm, the kitchen, the Tianguis (LodgeCityFarm.cs)
            // seats: the dice table's stools
            for (int k = 0; k < 3; k++)
            {
                float a = k * 2.1f + 0.5f;
                var at = new Vector3(27f + Mathf.Cos(a) * 1.7f, 0.5f, -24f + Mathf.Sin(a) * 1.7f);
                AddSeat(at, Quaternion.LookRotation(new Vector3(27f, 0f, -24f) - new Vector3(at.x, 0f, at.z)).eulerAngles.y);
            }
            BuildFishUi();
        }
    }
}
