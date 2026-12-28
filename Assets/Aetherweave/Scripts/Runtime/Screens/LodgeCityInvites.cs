using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>
    /// Invitations: once a day you can invite one hero to spend time with you. Each place has its own scene for
    /// each hero (8 to 15 lines, mostly him, with short narration). The screen fades to the place, the scene plays,
    /// he gains bond, and it fades back. A hero can be invited only once his scenes are written and approved
    /// (InviteScenes below). The bathhouse needs bond 3 and your room bond 5; stargazing is after dark, the
    /// ballgame in daylight.
    /// </summary>
    public partial class LodgeCityScreen
    {
        const int InviteBond = 90;

        class Outing
        {
            public string id, name, place; public int bondNeeded; public bool dayOnly, nightOnly, dawnOnly, duskOnly;   // duskOnly: at sundown, 17:00 to 20:00 (owner, 26 Dec)
            public Vector3 you, him; public float youFace, hisFace;
            /// <summary>You and he sit in a canoe, placed between your two seats along the line from his to yours.</summary>
            public bool boat;
        }

        /// <summary>An outing's name, place and when it can happen, for the Profile tab.</summary>
        public static bool OutingInfo(string id, out string name, out string place, out string when)
        {
            foreach (var o in Outings)
                if (o.id == id)
                {
                    name = o.name; place = o.place;
                    when = o.dawnOnly ? "At dawn (05:00 to 08:00)" : o.duskOnly ? "At sundown (17:00 to 20:00)" : o.nightOnly ? "After dark (from 20:00)" : o.dayOnly ? "In daylight (05:00 to 20:00)" : "Any time";
                    return true;
                }
            name = place = when = null; return false;
        }

        [NoAutoStaticsCleanup] static readonly Outing[] Outings =
        {
            new Outing { id = "tavern", name = "Share a meal at the tavern", place = "The Tavern", you = new Vector3(37f, 0f, 15.0f), youFace = 0f, him = new Vector3(37f, 0f, 17.6f), hisFace = 180f },
            new Outing { id = "canoe", name = "Canoe out to the chinampa fields", place = "Chinampa Fields", boat = true, you = new Vector3(200.05f - EastCut, -1.45f, -16.2f), youFace = 90f, him = new Vector3(201.95f - EastCut, -1.45f, -16.2f), hisFace = -90f },   // both in a canoe off the fields' landing (InviteBoat)
            new Outing { id = "ball", name = "A friendly ballgame", place = "The Great Ball Court", dayOnly = true, you = new Vector3(39f, 0.03f, -80.6f), youFace = 180f, him = new Vector3(39f, 0.03f, -83.4f), hisFace = 0f },
            new Outing { id = "stars", name = "Stargazing from the gatehouse", place = "Gatehouse Lookout", nightOnly = true, you = new Vector3(-8.2f, 7f, -48.2f), youFace = 120f, him = new Vector3(-6.4f, 7f, -49.6f), hisFace = -60f },
            new Outing { id = "bath", name = "The bathhouse", place = "Bathhouse", bondNeeded = 3, you = new Vector3(-25.0f, 0f, -24.8f), youFace = 180f, him = new Vector3(-24.3f, 0f, -27.2f), hisFace = 0f },
            new Outing { id = "room", name = "Your room", place = "Your Room", bondNeeded = 5, you = new Vector3(0f, Upper, 24.6f), youFace = 0f, him = new Vector3(0f, Upper, 27.4f), hisFace = 180f },
            // the younger heroes' own outings (bond 3), in place of the bathhouse
            new Outing { id = "summit", name = "Sunrise on the temple summit", place = "Temple Summit", bondNeeded = 3, dayOnly = true, you = new Vector3(8f, TempleTop, -70.5f), youFace = 90f, him = new Vector3(10f, TempleTop, -71.6f), hisFace = -70f },
            new Outing { id = "garden", name = "Planting in the garden", place = "Palace Courtyard", bondNeeded = 3, you = new Vector3(-12f, 0f, 2.6f), youFace = 0f, him = new Vector3(-10.6f, 0f, 3.1f), hisFace = -110f },
            // Tlachi (16) and Tzayul (17), owner-approved 23 Dec ("Young heroes' bond-3 spots: Tlachi and Tzayul")
            new Outing { id = "hector_reach", name = "Racing at the reach", place = "The Racing Reach", bondNeeded = 3, dawnOnly = true, boat = true, you = new Vector3(-33f, -1.45f, -20.05f), youFace = 180f, him = new Vector3(-33f, -1.45f, -21.95f), hisFace = 0f },   // a racing canoe on the west canal, outside the palace's west gate
            new Outing { id = "tzayul_steps", name = "Rehearsal on the festival steps", place = "The Festival Steps", bondNeeded = 3, dayOnly = true, you = new Vector3(0f, 0f, -43.6f), youFace = 180f, him = new Vector3(0f, 0.75f, -48.25f), hisFace = 0f },   // he's on the temple stair's third step, you at the causeway's end
            new Outing { id = "kites", name = "Kites on the causeway", place = "Causeway", bondNeeded = 3, dayOnly = true, you = new Vector3(-1.5f, 0f, -32f), youFace = 180f, him = new Vector3(1.2f, 0f, -33f), hisFace = -110f },
            // and their favourite places (bond 5), in place of your room: one per hero
            // a hero's own room or personal area (owner, 20 Dec: every hero will get one; Tezca's is first, approved 20 Dec)
            new Outing { id = "tezca_room", name = "Visit Tezca's room", place = "Tezca's Room", bondNeeded = 3, you = new Vector3(26.2f, 0f, 90.0f), youFace = 90f, him = new Vector3(28.4f, 0f, 89.6f), hisFace = -80f },
            // Reyn's island camp, after dark (approved 20 Dec)
            new Outing { id = "reyn_camp", name = "A night at Reyn's camp", place = "Reyn's Camp", bondNeeded = 3, nightOnly = true, you = new Vector3(-73.4f, 0f, -38.6f), youFace = 120f, him = new Vector3(-70.8f, 0f, -39.2f), hisFace = -70f },
            // Pip's stable loft, at bedtime (approved 20 Dec)
            // Bram's training yard on the mainland, at dawn (approved 20 Dec)
            new Outing { id = "bram_yard", name = "Dawn training at Bram's yard", place = "Bram's Training Yard", bondNeeded = 3, dawnOnly = true, you = new Vector3(BramRing.x + 1.4f, 0f, BramRing.z), youFace = 270f, him = new Vector3(BramRing.x - 1.2f, 0f, BramRing.z), hisFace = 90f },
            // night watch on the gatehouse lookout with Tlachi (approved 20 Dec)
            new Outing { id = "hector_watch", name = "Night watch with Tlachi", place = "Gatehouse Lookout", bondNeeded = 3, nightOnly = true, you = new Vector3(-8.2f, 7f, -48.2f), youFace = 120f, him = new Vector3(-6.4f, 7f, -49.6f), hisFace = -60f },
            // the night garden with Linden, in his herb garden in the west fields (approved 20 Dec)
            new Outing { id = "linden_garden", name = "The night garden with Mazātl", place = "Mazātl's Herb Garden", bondNeeded = 3, nightOnly = true, you = new Vector3(-208.8f + WestCut, 0f, -22.8f), youFace = 290f, him = new Vector3(-210.8f + WestCut, 0f, -22.2f), hisFace = 20f },
            // the potters' quarter: a brew at Acoatl's (evening) and lantern-making at Toma's workshop (daylight), approved 20 Dec
            new Outing { id = "kael_drills", name = "Drills with Mateo", place = "Mateo's Salle", bondNeeded = 3, dayOnly = true, you = new Vector3(163f - EastCut, 0f, -67.2f), youFace = 0f, him = new Vector3(163f - EastCut, 0f, -64.8f), hisFace = 180f },
            new Outing { id = "noct_bells", name = "Evening at the tower with Noct", place = "Noct's Tower", bondNeeded = 3, dayOnly = true, you = new Vector3(-66.8f, CityWallH, WallZS + 1.4f), youFace = 0f, him = new Vector3(-65.2f, CityWallH, WallZS + 1.4f), hisFace = 0f },
            new Outing { id = "hild_cards", name = "A hand of cards with Hildergrant", place = "Hildergrant's Parlour", bondNeeded = 3, dayOnly = true, you = new Vector3(163.5f - EastCut, 0f, 3.1f), youFace = 0f, him = new Vector3(163.5f - EastCut, 0f, 5.4f), hisFace = 180f },
            new Outing { id = "vesper_nook", name = "Under the bridge with Vesper", place = "Vesper's Nook", bondNeeded = 3, dayOnly = true, you = new Vector3(72.2f, -0.5f, WallZS + 8.45f), youFace = 0f, him = new Vector3(74.2f, -0.5f, WallZS + 8.45f), hisFace = 0f },
            new Outing { id = "lumen_stage", name = "An audience of one with Lumen", place = "Lumen's Stage", bondNeeded = 3, dayOnly = true, you = new Vector3(-77f, 0f, 162.6f - NorthCut), youFace = 0f, him = new Vector3(-77f, 0.6f, 165.5f - NorthCut), hisFace = 180f },
            new Outing { id = "caelum_pavilion", name = "A dance lesson with Caelum", place = "Caelum's Pavilion", bondNeeded = 3, dayOnly = true, you = new Vector3(-68.2f, 0.15f, 165f - NorthCut), youFace = 180f, him = new Vector3(-66.2f, 0.15f, 165f - NorthCut), hisFace = 180f },
            new Outing { id = "bart_workshop", name = "Mending with Bartholomew", place = "Bartholomew's Workshop", bondNeeded = 3, dayOnly = true, you = new Vector3(-41.5f, 0f, -155.2f + SouthCut), youFace = 90f, him = new Vector3(-39.5f, 0f, -155.2f + SouthCut), hisFace = 270f },
            new Outing { id = "lucien_terrace", name = "Under the moon with Lucien", place = "Lucien's Moon Terrace", bondNeeded = 3, nightOnly = true, you = new Vector3(-178.6f + WestCut, CityWallH, 107f), youFace = 90f, him = new Vector3(-178.6f + WestCut, CityWallH, 109f), hisFace = 90f },
            new Outing { id = "corin_bath", name = "Doctor's orders with Huo", place = "The Great Bathhouse", bondNeeded = 3, dayOnly = true, you = new Vector3(28.8f, 0.6f, -152.4f + SouthCut), youFace = 180f, him = new Vector3(31.2f, 0.6f, -152.4f + SouthCut), hisFace = 180f },
            new Outing { id = "kesh_market", name = "A haggling lesson with Kesh", place = "The East Ring Market", bondNeeded = 3, nightOnly = true, you = new Vector3(161f - EastCut, 0f, 30.8f), youFace = 0f, him = new Vector3(161f - EastCut, 0f, 33.2f), hisFace = 180f },
            new Outing { id = "aurelian_steps", name = "Cold water with Aurelian", place = "Aurelian's Water Steps", bondNeeded = 3, dayOnly = true, you = new Vector3(174.8f - EastCut, 0f, 63.9f), youFace = 270f, him = new Vector3(174.8f - EastCut, 0f, 66.1f), hisFace = 270f },
            new Outing { id = "suamo_home", name = "Breakfast at the guest house", place = "Suamo's Guest House", bondNeeded = 3, dawnOnly = true, you = new Vector3(-44.8f, 0f, 163f - NorthCut), youFace = 90f, him = new Vector3(-42.8f, 0f, 163f - NorthCut), hisFace = 270f },
            new Outing { id = "griff_stew", name = "Stew day at Nsaku's", place = "Nsaku's Home", bondNeeded = 3, dayOnly = true, you = new Vector3(-16.8f, 0f, 163f - NorthCut), youFace = 90f, him = new Vector3(-14.8f, 0f, 163f - NorthCut), hisFace = 270f },
            new Outing { id = "ishan_platform", name = "Finding the way with Ishan", place = "The Star Platform", bondNeeded = 3, nightOnly = true, you = new Vector3(77.2f, 2.4f, 164.6f - NorthCut), youFace = 0f, him = new Vector3(78.8f, 2.4f, 164.6f - NorthCut), hisFace = 0f },
            new Outing { id = "elden_school", name = "Marking slates with Elden", place = "The School", bondNeeded = 3, dayOnly = true, you = new Vector3(-165.5f + WestCut, 0f, 9.8f), youFace = 0f, him = new Vector3(-165.5f + WestCut, 0f, 12.2f), hisFace = 180f },
            new Outing { id = "thane_grove", name = "Planting with Thane", place = "Thane's Grove", bondNeeded = 3, dawnOnly = true, you = new Vector3(-175.6f + WestCut, 0f, 51f), youFace = 0f, him = new Vector3(-175.6f + WestCut, 0f, 53.4f), hisFace = 180f },
            new Outing { id = "ozric_home", name = "A brew at Acoatl's", place = "Acoatl's Home", bondNeeded = 4, nightOnly = true, you = new Vector3(-58.2f, 0f, -79.2f), youFace = 60f, him = new Vector3(-56.0f, 0f, -78.0f), hisFace = 240f },
            new Outing { id = "toma_workshop", name = "Lantern-making with Ming", place = "Ming's Lantern Workshop", bondNeeded = 3, dayOnly = true, you = new Vector3(-97.8f, 0f, -33.0f), youFace = 150f, him = new Vector3(-96.2f, 0f, -34.2f), hisFace = 330f },
            // letters with Jasper at his home in the feather-workers' quarter (evening, approved 20 Dec)
            new Outing { id = "jasper_home", name = "Messages with Mapach", place = "Mapach's Home", bondNeeded = 3, nightOnly = true, you = new Vector3(-96.4f, 0f, 3.6f), youFace = 200f, him = new Vector3(-97.6f, 0f, 2.4f), hisFace = 20f },
            // the stonemasons' quarter: at Garrick's forge (after dark) and in the Carving Yard with Durgan (daylight), approved 20 Dec
            new Outing { id = "garrick_forge", name = "At the forge with Garrick", place = "Garrick's Forge", bondNeeded = 3, nightOnly = true, you = new Vector3(64.8f, 0f, -32.4f), youFace = 200f, him = new Vector3(63.4f, 0f, -33.6f), hisFace = 30f },
            new Outing { id = "durgan_yard", name = "Stones with Durgan", place = "The Carving Yard", bondNeeded = 3, dayOnly = true, you = new Vector3(88.6f, 0f, -52.6f), youFace = 20f, him = new Vector3(89.6f, 0f, -50.8f), hisFace = 200f },
            // the fishers' quarter: Kanek's boat plans (daylight) and dawn on the dock with Xook, approved 20 Dec
            new Outing { id = "marrek_home", name = "A boat of his own", place = "Kanek's Home", bondNeeded = 3, dayOnly = true, you = new Vector3(73.2f, 0f, 96.8f), youFace = 90f, him = new Vector3(75.0f, 0f, 97.6f), hisFace = 250f },
            new Outing { id = "finn_dock", name = "Dawn on the dock with Xook", place = "The Fishers' Dock", bondNeeded = 3, dawnOnly = true, you = new Vector3(100.5f, 0f, 163.2f - NorthCut), youFace = 60f, him = new Vector3(102.3f, 0f, 163.4f - NorthCut), hisFace = 300f },   // on the boards east of the lake shrine (both seats used to stand inside its lower step; 23 Dec check)
            // Tzayul's drum loft in the Herald's House on the temple plaza (owner-approved 23 Dec, "Tzayul's personal area: the herald's bell loft")
            new Outing { id = "tzayul_loft", name = "Oiling drums with Tzayul", place = "The Drum Loft", bondNeeded = 3, dayOnly = true, you = new Vector3(32.6f, HHLoft, -61.8f), youFace = 270f, him = new Vector3(31.1f, HHLoft, -62.2f), hisFace = 80f },
            // Tavi's race across the market rooftops to the runners' conch on the tavern roof, at dawn (owner-approved 23 Dec, "Tavi's bond scenes: draft for approval")
            new Outing { id = "tavi_roofs", name = "Racing the rooftops with Tavi", place = "The Market Rooftops", bondNeeded = 3, dawnOnly = true, you = new Vector3(40.6f, 5.65f, 19.6f), youFace = 35f, him = new Vector3(41.6f, 5.65f, 21.0f), hisFace = 215f },
            // owner, 26 Dec: Tavi's final scene, at dawn by the Palace Stair with his father on the bottom step, after your room (its end follows your answer there)
            new Outing { id = "tavi_final1", name = "The bottom step", place = "The Palace Stair", bondNeeded = 5, dawnOnly = true, you = new Vector3(12.5f, 0f, 16.5f), youFace = 0f, him = new Vector3(12.5f, 0f, 18f), hisFace = 180f },
            new Outing { id = "tavi_final2", name = "The bottom step", place = "The Palace Stair", bondNeeded = 5, dawnOnly = true, you = new Vector3(12.5f, 0f, 16.5f), youFace = 0f, him = new Vector3(12.5f, 0f, 18f), hisFace = 180f },
            // owner, 26 Dec: Pizo's final scene, at dawn at the pier by the reeds, after your room (its end follows your answer there); the trip out past the fields is told
            new Outing { id = "pizo_final1", name = "Past the fields", place = "The Reed Shallows", bondNeeded = 5, dawnOnly = true, you = new Vector3(-29.0f, 0f, 9.0f), youFace = 337f, him = new Vector3(-29.6f, 0f, 10.4f), hisFace = 157f },
            new Outing { id = "pizo_final2", name = "Past the fields", place = "The Reed Shallows", bondNeeded = 5, dawnOnly = true, you = new Vector3(-29.0f, 0f, 9.0f), youFace = 337f, him = new Vector3(-29.6f, 0f, 10.4f), hisFace = 157f },
            // owner, 26 Dec: Tzayul's final scene, on festival morning at the Festival Steps, after the top step (its end follows your answer there)
            new Outing { id = "tzayul_final1", name = "The first proclamation", place = "The Festival Steps", bondNeeded = 5, dayOnly = true, you = new Vector3(0f, 0f, -43.6f), youFace = 180f, him = new Vector3(0f, 0.75f, -48.25f), hisFace = 0f },
            new Outing { id = "tzayul_final2", name = "The first proclamation", place = "The Festival Steps", bondNeeded = 5, dayOnly = true, you = new Vector3(0f, 0f, -43.6f), youFace = 180f, him = new Vector3(0f, 0.75f, -48.25f), hisFace = 0f },
            // owner, 26 Dec: Xico's final scene, at dawn at the Great Ball Court, after your room (one line follows your answer there)
            new Outing { id = "xico_final1", name = "New feathers", place = "The Great Ball Court", bondNeeded = 5, dawnOnly = true, you = new Vector3(39f, 0.03f, -80.6f), youFace = 180f, him = new Vector3(39f, 0.03f, -83.4f), hisFace = 0f },
            new Outing { id = "xico_final2", name = "New feathers", place = "The Great Ball Court", bondNeeded = 5, dawnOnly = true, you = new Vector3(39f, 0.03f, -80.6f), youFace = 180f, him = new Vector3(39f, 0.03f, -83.4f), hisFace = 0f },
            // owner, 26 Dec: Nilo's final scene, at noon at the market gate, after your room (one line follows your answer there)
            new Outing { id = "nilo_final1", name = "The big wall", place = "The Market Gate", bondNeeded = 5, dayOnly = true, you = new Vector3(27f, 0.03f, 0f), youFace = 270f, him = new Vector3(25.2f, 0.03f, 0.4f), hisFace = 90f },
            new Outing { id = "nilo_final2", name = "The big wall", place = "The Market Gate", bondNeeded = 5, dayOnly = true, you = new Vector3(27f, 0.03f, 0f), youFace = 270f, him = new Vector3(25.2f, 0.03f, 0.4f), hisFace = 90f },
            // owner, 26 Dec: Xook's final scene, at dawn at the end of the Fishers' Dock, after your room (it follows how the pendant went back)
            new Outing { id = "suamo_final1", name = "The First New Moon", place = "The Reed Shallows", bondNeeded = 5, nightOnly = true, you = new Vector3(-29.0f, 0f, 9.0f), youFace = 337f, him = new Vector3(-29.6f, 0f, 10.4f), hisFace = 157f },
            new Outing { id = "suamo_final2", name = "The First New Moon", place = "The Reed Shallows", bondNeeded = 5, nightOnly = true, you = new Vector3(-29.0f, 0f, 9.0f), youFace = 337f, him = new Vector3(-29.6f, 0f, 10.4f), hisFace = 157f },
            new Outing { id = "griff_final1", name = "Version Three", place = "The Tavern", bondNeeded = 5, nightOnly = true, you = new Vector3(37f, 0f, 15.0f), youFace = 0f, him = new Vector3(37f, 0f, 17.6f), hisFace = 180f },
            new Outing { id = "griff_final2", name = "Version Three", place = "The Tavern", bondNeeded = 5, nightOnly = true, you = new Vector3(37f, 0f, 15.0f), youFace = 0f, him = new Vector3(37f, 0f, 17.6f), hisFace = 180f },
            new Outing { id = "thane_final1", name = "A Home Worth Lighting", place = "Thane's Grove", bondNeeded = 5, duskOnly = true, you = new Vector3(-175.6f + WestCut, 0f, 51f), youFace = 0f, him = new Vector3(-175.6f + WestCut, 0f, 53.4f), hisFace = 180f },
            new Outing { id = "thane_final2", name = "A Home Worth Lighting", place = "Thane's Grove", bondNeeded = 5, duskOnly = true, you = new Vector3(-175.6f + WestCut, 0f, 51f), youFace = 0f, him = new Vector3(-175.6f + WestCut, 0f, 53.4f), hisFace = 180f },
            new Outing { id = "lumen_final1", name = "Somebody Else's Voice", place = "Palace Courtyard", bondNeeded = 5, nightOnly = true, you = new Vector3(-12f, 0f, 2.6f), youFace = 0f, him = new Vector3(-10.6f, 0f, 3.1f), hisFace = -110f },
            new Outing { id = "lumen_final2", name = "Somebody Else's Voice", place = "Palace Courtyard", bondNeeded = 5, nightOnly = true, you = new Vector3(-12f, 0f, 2.6f), youFace = 0f, him = new Vector3(-10.6f, 0f, 3.1f), hisFace = -110f },
            new Outing { id = "toma_final1", name = "The Worst Lanterns in the World", place = "Causeway", bondNeeded = 5, duskOnly = true, you = new Vector3(-1.5f, 0f, -32f), youFace = 180f, him = new Vector3(1.2f, 0f, -33f), hisFace = -110f },
            new Outing { id = "toma_final2", name = "The Worst Lanterns in the World", place = "Causeway", bondNeeded = 5, duskOnly = true, you = new Vector3(-1.5f, 0f, -32f), youFace = 180f, him = new Vector3(1.2f, 0f, -33f), hisFace = -110f },
            new Outing { id = "corin_final1", name = "The Other Tally", place = "Huo's Clinic", bondNeeded = 5, dawnOnly = true, you = new Vector3(-18.4f, 0f, -155.6f + SouthCut), youFace = 90f, him = new Vector3(-16.6f, 0f, -155.6f + SouthCut), hisFace = 270f },
            new Outing { id = "corin_final2", name = "The Other Tally", place = "Huo's Clinic", bondNeeded = 5, dawnOnly = true, you = new Vector3(-18.4f, 0f, -155.6f + SouthCut), youFace = 90f, him = new Vector3(-16.6f, 0f, -155.6f + SouthCut), hisFace = 270f },
            new Outing { id = "kesh_final1", name = "Prices and All", place = "The East Ring Market", bondNeeded = 5, nightOnly = true, you = new Vector3(161f - EastCut, 0f, 30.8f), youFace = 0f, him = new Vector3(161f - EastCut, 0f, 33.2f), hisFace = 180f },
            new Outing { id = "kesh_final2", name = "Prices and All", place = "The East Ring Market", bondNeeded = 5, nightOnly = true, you = new Vector3(161f - EastCut, 0f, 30.8f), youFace = 0f, him = new Vector3(161f - EastCut, 0f, 33.2f), hisFace = 180f },
            new Outing { id = "vesper_final1", name = "The One Who Waved", place = "The Great Ball Court", bondNeeded = 5, dayOnly = true, you = new Vector3(39f, 0.03f, -80.6f), youFace = 180f, him = new Vector3(39f, 0.03f, -83.4f), hisFace = 0f },
            new Outing { id = "vesper_final2", name = "The One Who Waved", place = "The Great Ball Court", bondNeeded = 5, dayOnly = true, you = new Vector3(39f, 0.03f, -80.6f), youFace = 180f, him = new Vector3(39f, 0.03f, -83.4f), hisFace = 0f },
            new Outing { id = "ari_final1", name = "Three Summers Late", place = "The Racing Reach", bondNeeded = 5, dayOnly = true, boat = true, you = new Vector3(-33f, -1.45f, -20.05f), youFace = 180f, him = new Vector3(-33f, -1.45f, -21.95f), hisFace = 0f },
            new Outing { id = "ari_final2", name = "Three Summers Late", place = "The Racing Reach", bondNeeded = 5, dayOnly = true, boat = true, you = new Vector3(-33f, -1.45f, -20.05f), youFace = 180f, him = new Vector3(-33f, -1.45f, -21.95f), hisFace = 0f },
            new Outing { id = "aurelian_final1", name = "A Great Many Times", place = "Aurelian's Water Steps", bondNeeded = 5, duskOnly = true, you = new Vector3(174.8f - EastCut, 0f, 63.9f), youFace = 270f, him = new Vector3(174.8f - EastCut, 0f, 66.1f), hisFace = 270f },
            new Outing { id = "aurelian_final2", name = "A Great Many Times", place = "Aurelian's Water Steps", bondNeeded = 5, duskOnly = true, you = new Vector3(174.8f - EastCut, 0f, 63.9f), youFace = 270f, him = new Vector3(174.8f - EastCut, 0f, 66.1f), hisFace = 270f },
            new Outing { id = "caelum_final1", name = "The Honest One", place = "The Festival Steps", bondNeeded = 5, nightOnly = true, you = new Vector3(-1.1f, 0f, -43.6f), youFace = 90f, him = new Vector3(1.1f, 0f, -43.6f), hisFace = 270f },
            new Outing { id = "caelum_final2", name = "The Honest One", place = "The Festival Steps", bondNeeded = 5, nightOnly = true, you = new Vector3(-1.1f, 0f, -43.6f), youFace = 90f, him = new Vector3(1.1f, 0f, -43.6f), hisFace = 270f },
            new Outing { id = "aurelian_crown", name = "After the coronation", place = "Your Room", bondNeeded = 5, you = new Vector3(0f, Upper, 24.6f), youFace = 0f, him = new Vector3(0f, Upper, 27.4f), hisFace = 180f },
            new Outing { id = "kemmet_final1", name = "The First Hour", place = "The Palace Roof", bondNeeded = 5, dawnOnly = true, you = new Vector3(-15.0f, 12f, 27.0f), youFace = 160f, him = new Vector3(-13.6f, 12f, 27.8f), hisFace = 200f },
            new Outing { id = "kemmet_final2", name = "The First Hour", place = "The Palace Roof", bondNeeded = 5, dawnOnly = true, you = new Vector3(-15.0f, 12f, 27.0f), youFace = 160f, him = new Vector3(-13.6f, 12f, 27.8f), hisFace = 200f },
            new Outing { id = "lin_dawn", name = "Sword forms with Lin", place = "The Temple Plaza", bondNeeded = 3, dawnOnly = true, you = new Vector3(-19.3f, 0f, -49f), youFace = 270f, him = new Vector3(-21.5f, 0f, -49f), hisFace = 180f },
            new Outing { id = "lin_final1", name = "Ask First", place = "The Temple Plaza", bondNeeded = 5, dawnOnly = true, you = new Vector3(-19.3f, 0f, -49f), youFace = 270f, him = new Vector3(-21.5f, 0f, -49f), hisFace = 180f },
            new Outing { id = "lin_final2", name = "Ask First", place = "The Temple Plaza", bondNeeded = 5, dawnOnly = true, you = new Vector3(-19.3f, 0f, -49f), youFace = 270f, him = new Vector3(-21.5f, 0f, -49f), hisFace = 180f },
            new Outing { id = "lucien_final1", name = "On Your Feet", place = "The West Gate", bondNeeded = 5, dawnOnly = true, you = new Vector3(-136.2f, 0f, -17.0f), youFace = 270f, him = new Vector3(-137.4f, 0f, -15.6f), hisFace = 150f },
            new Outing { id = "lucien_final2", name = "On Your Feet", place = "The West Gate", bondNeeded = 5, dawnOnly = true, you = new Vector3(-136.2f, 0f, -17.0f), youFace = 270f, him = new Vector3(-137.4f, 0f, -15.6f), hisFace = 150f },
            new Outing { id = "noct_final1", name = "The Naming Day", place = "The Temple Steps", bondNeeded = 5, dawnOnly = true, you = new Vector3(0f, 0f, -43.6f), youFace = 180f, him = new Vector3(0f, 0.75f, -48.25f), hisFace = 0f },
            new Outing { id = "noct_final2", name = "The Naming Day", place = "The Temple Steps", bondNeeded = 5, dawnOnly = true, you = new Vector3(0f, 0f, -43.6f), youFace = 180f, him = new Vector3(0f, 0.75f, -48.25f), hisFace = 0f },
            new Outing { id = "ishan_final1", name = "One Sky", place = "The Star Platform", bondNeeded = 5, nightOnly = true, you = new Vector3(77.2f, 2.4f, 164.6f - NorthCut), youFace = 0f, him = new Vector3(78.8f, 2.4f, 164.6f - NorthCut), hisFace = 0f },
            new Outing { id = "ishan_final2", name = "One Sky", place = "The Star Platform", bondNeeded = 5, nightOnly = true, you = new Vector3(77.2f, 2.4f, 164.6f - NorthCut), youFace = 0f, him = new Vector3(78.8f, 2.4f, 164.6f - NorthCut), hisFace = 0f },
            new Outing { id = "ozric_final1", name = "The Other Half", place = "The Lakeshore Reeds", bondNeeded = 5, duskOnly = true, you = new Vector3(-1.5f, 0f, -32f), youFace = 180f, him = new Vector3(1.2f, 0f, -33f), hisFace = -110f },
            new Outing { id = "ozric_final2", name = "The Other Half", place = "The Lakeshore Reeds", bondNeeded = 5, duskOnly = true, you = new Vector3(-1.5f, 0f, -32f), youFace = 180f, him = new Vector3(1.2f, 0f, -33f), hisFace = -110f },
            new Outing { id = "finn_final1", name = "She comes to the dock", place = "The Fishers' Dock", bondNeeded = 5, dawnOnly = true, you = new Vector3(100.5f, 0f, 163.2f - NorthCut), youFace = 60f, him = new Vector3(102.3f, 0f, 163.4f - NorthCut), hisFace = 300f },
            new Outing { id = "finn_final2", name = "She comes to the dock", place = "The Fishers' Dock", bondNeeded = 5, dawnOnly = true, you = new Vector3(100.5f, 0f, 163.2f - NorthCut), youFace = 60f, him = new Vector3(102.3f, 0f, 163.4f - NorthCut), hisFace = 300f },
            // owner, 26 Dec: Kusi's final scene, at dawn on the west causeway outside the West Gate, after your room (it follows your answer there)
            new Outing { id = "kusi_final1", name = "The message home", place = "The West Gate", bondNeeded = 5, dawnOnly = true, you = new Vector3(-136.2f, 0f, -17.0f), youFace = 270f, him = new Vector3(-137.4f, 0f, -15.6f), hisFace = 150f },
            new Outing { id = "kusi_final2", name = "The message home", place = "The West Gate", bondNeeded = 5, dawnOnly = true, you = new Vector3(-136.2f, 0f, -17.0f), youFace = 270f, him = new Vector3(-137.4f, 0f, -15.6f), hisFace = 150f },
            // owner, 26 Dec: Kanek's final scene, at dawn at the end of the fishers' dock, after your room (it follows the boat's name from his home scene)
            new Outing { id = "marrek_final1", name = "The first trip", place = "The Fishers' Dock", bondNeeded = 5, dawnOnly = true, you = new Vector3(98.4f, 0f, 132.4f), youFace = 90f, him = new Vector3(100.4f, 0f, 132.8f), hisFace = 270f },
            new Outing { id = "marrek_final2", name = "The first trip", place = "The Fishers' Dock", bondNeeded = 5, dawnOnly = true, you = new Vector3(98.4f, 0f, 132.4f), youFace = 90f, him = new Vector3(100.4f, 0f, 132.8f), hisFace = 270f },
            // owner, 26 Dec: Durgan's final scene (Act 2), an evening at the tavern with Bram, after your room (it follows your loud or quiet answer there)
            new Outing { id = "durgan_final1", name = "The mead", place = "The Tavern", bondNeeded = 5, nightOnly = true, you = new Vector3(37f, 0f, 15.0f), youFace = 0f, him = new Vector3(37f, 0f, 17.6f), hisFace = 180f },
            new Outing { id = "durgan_final2", name = "The mead", place = "The Tavern", bondNeeded = 5, nightOnly = true, you = new Vector3(37f, 0f, 15.0f), youFace = 0f, him = new Vector3(37f, 0f, 17.6f), hisFace = 180f },
            // owner, 26 Dec: Mateo's final scene, at dawn on the temple steps, after your room (one line follows which tortilla you ate first)
            new Outing { id = "kael_final1", name = "Cualli tonalli", place = "The Temple Steps", bondNeeded = 5, dawnOnly = true, you = new Vector3(0f, 0f, -43.6f), youFace = 180f, him = new Vector3(0f, 0.75f, -48.25f), hisFace = 0f },
            new Outing { id = "kael_final2", name = "Cualli tonalli", place = "The Temple Steps", bondNeeded = 5, dawnOnly = true, you = new Vector3(0f, 0f, -43.6f), youFace = 180f, him = new Vector3(0f, 0.75f, -48.25f), hisFace = 0f },
            // beans at sunrise at Renzo's stall in the palace market, the one nearest the tavern (owner-approved 23 Dec, "Renzo's bond scenes: draft for approval")
            new Outing { id = "renzo_stall", name = "Beans at sunrise with Renzo", place = "Renzo's Stall", bondNeeded = 3, dawnOnly = true, you = new Vector3(31.6f, 0f, 11.4f), youFace = 200f, him = new Vector3(31.0f, 0f, 9.3f), hisFace = 20f },
            // the Dawn Mural on the temple's lowest tier with Nilo, up on his scaffold at noon (owner-approved 23 Dec, "Nilo's bond scenes: draft for approval")
            new Outing { id = "nilo_mural", name = "Painting with Nilo", place = "The Dawn Mural", bondNeeded = 3, dayOnly = true, you = new Vector3(22.6f, 2.0f, -51.0f), youFace = 90f, him = new Vector3(24.2f, 2.0f, -51.2f), hisFace = 270f },
            // dusk with Breno on the tavern roof's south-west corner, over the market lanes (owner-approved 23 Dec, "Breno's bond scenes: draft for approval"); Tavi's bell is in the far corner
            new Outing { id = "breno_roof", name = "Dusk on the rooftops with Breno", place = "The Market Rooftops", bondNeeded = 3, nightOnly = true, you = new Vector3(35.4f, 5.65f, 15.0f), youFace = 340f, him = new Vector3(34.8f, 5.65f, 16.6f), hisFace = 160f },
            // the moonflowers opening in the palace garden with Lanu, under the trees where he keeps by day (owner-approved 23 Dec, "Lanu's bond scenes: draft for approval")
            new Outing { id = "lanu_garden", name = "Moonflowers with Lanu", place = "The Night Garden", bondNeeded = 3, nightOnly = true, you = new Vector3(-15.6f, 0f, 3.6f), youFace = 35f, him = new Vector3(-14.6f, 0f, 5.0f), hisFace = 215f },
            // the reed shallows on the west canal's east bank with Pizo, beside the pier where he fishes, at dawn (owner-approved 23 Dec, "Pizo's bond scenes: draft for approval")
            new Outing { id = "pizo_reeds", name = "Low water with Pizo", place = "The Reed Shallows", bondNeeded = 3, dawnOnly = true, you = new Vector3(-29.0f, 0f, 9.0f), youFace = 337f, him = new Vector3(-29.6f, 0f, 10.4f), hisFace = 157f },
            // spear sparring at dawn on the Great Ball Court with Xico (owner-approved 24 Dec, "Xico and Ari: Lodge and bond scenes, draft for approval")
            new Outing { id = "xico_court", name = "Dawn sparring with Xico", place = "The Great Ball Court", bondNeeded = 3, dawnOnly = true, you = new Vector3(39f, 0.03f, -80.6f), youFace = 180f, him = new Vector3(39f, 0.03f, -83.4f), hisFace = 0f },
            // rowing a racing canoe down the reach with Ari, his crew of one (same draft); Tlachi's racing canoe on the west canal
            new Outing { id = "ari_reach", name = "Rowing the reach with Ari", place = "The Racing Reach", bondNeeded = 3, dayOnly = true, boat = true, you = new Vector3(-33f, -1.45f, -20.05f), youFace = 180f, him = new Vector3(-33f, -1.45f, -21.95f), hisFace = 0f },
            // fire dancing on the festival steps at night with Cuica (owner-approved 24 Dec, "Cuica: Lodge and bond scenes, draft for approval"); Tzayul's steps, by night
            new Outing { id = "cuica_steps", name = "Fire dancing on the festival steps", place = "The Festival Steps", bondNeeded = 3, nightOnly = true, you = new Vector3(0f, 0f, -43.6f), youFace = 180f, him = new Vector3(0f, 0.75f, -48.25f), hisFace = 0f },
            // the last hour on the palace roof over the west wing with Kemmet (owner-approved 23 Dec, "Kemmet's bond scenes: draft for approval")
            new Outing { id = "kemmet_roof", name = "The last hour with Kemmet", place = "The Palace Roof", bondNeeded = 3, nightOnly = true, you = new Vector3(-15.0f, 12f, 27.0f), youFace = 160f, him = new Vector3(-13.6f, 12f, 27.8f), hisFace = 200f },
            new Outing { id = "pip_loft", name = "Bedtime at Tochin's loft", place = "Tochin's Loft", bondNeeded = 3, nightOnly = true, you = new Vector3(39.4f, LoftY, -36.2f), youFace = 235f, him = new Vector3(37.4f, LoftY, -37.2f), hisFace = 55f },
            // Bram's follow-ups to his room scene's title-bout choice (owner-approved 26 Dec; hidden until then, see OutingHidden):
            // the bout at the Pit, staged at the Great Ball Court's seats, and the belts going up over the tavern bar
            // owner, 26 Dec: the minors get scenes of their own in place of the bathhouse (bond 3) and your room (bond 5)
            new Outing { id = "tezca_story", name = "Story hour with Ollin", place = "Palace Courtyard", bondNeeded = 3, dayOnly = true, you = new Vector3(-12f, 0f, 2.6f), youFace = 0f, him = new Vector3(-10.6f, 0f, 3.1f), hisFace = -110f },
            new Outing { id = "tezca_shrine", name = "The marigold shrine", place = "Palace Garden", bondNeeded = 5, nightOnly = true, you = new Vector3(-12f, 0f, 2.6f), youFace = 0f, him = new Vector3(-10.6f, 0f, 3.1f), hisFace = -110f },
            new Outing { id = "rowan_clinic", name = "A day at the clinic", place = "Renzo's Clinic", bondNeeded = 3, dayOnly = true, you = new Vector3(29.6f, 0f, 10.6f), youFace = 90f, him = new Vector3(31f, 0f, 10f), hisFace = -90f },
            new Outing { id = "rowan_fire", name = "The watch-fire", place = "The Festival Steps", bondNeeded = 5, nightOnly = true, you = new Vector3(0f, 0f, -43.6f), youFace = 180f, him = new Vector3(0f, 0.75f, -48.25f), hisFace = 0f },
            new Outing { id = "rowan_final1", name = "Two rows", place = "Palace Courtyard", bondNeeded = 5, nightOnly = true, you = new Vector3(-12f, 0f, 2.6f), youFace = 0f, him = new Vector3(-10.6f, 0f, 3.1f), hisFace = -110f },
            new Outing { id = "rowan_final2", name = "Two rows", place = "Palace Courtyard", bondNeeded = 5, nightOnly = true, you = new Vector3(-12f, 0f, 2.6f), youFace = 0f, him = new Vector3(-10.6f, 0f, 3.1f), hisFace = -110f },
            new Outing { id = "pip_mossling", name = "The mossling in the reeds", place = "The Lakeshore Reeds", bondNeeded = 3, dayOnly = true, you = new Vector3(-1.5f, 0f, -32f), youFace = 180f, him = new Vector3(1.2f, 0f, -33f), hisFace = -110f },
            new Outing { id = "pip_road", name = "The road outside the gate", place = "Gatehouse Lookout", bondNeeded = 5, nightOnly = true, you = new Vector3(-8.2f, 7f, -48.2f), youFace = 120f, him = new Vector3(-6.4f, 7f, -49.6f), hisFace = -60f },
            new Outing { id = "pip_final1", name = "Behind you", place = "Gatehouse Lookout", bondNeeded = 5, nightOnly = true, you = new Vector3(-8.2f, 7f, -48.2f), youFace = 120f, him = new Vector3(-6.4f, 7f, -49.6f), hisFace = -60f },
            new Outing { id = "pip_final2", name = "Behind you", place = "Gatehouse Lookout", bondNeeded = 5, nightOnly = true, you = new Vector3(-8.2f, 7f, -48.2f), youFace = 120f, him = new Vector3(-6.4f, 7f, -49.6f), hisFace = -60f },
            // owner, 26 Dec: Tlachi's final scene, at sundown at the West Gate, after the warden's ledger (its opening follows your reason there)
            new Outing { id = "hector_final1", name = "Gate at sundown", place = "The West Gate", bondNeeded = 5, duskOnly = true, you = new Vector3(-135.4f, 0f, -13.4f), youFace = 221f, him = new Vector3(-136.8f, 0f, -15.0f), hisFace = 41f },
            new Outing { id = "hector_final2", name = "Gate at sundown", place = "The West Gate", bondNeeded = 5, duskOnly = true, you = new Vector3(-135.4f, 0f, -13.4f), youFace = 221f, him = new Vector3(-136.8f, 0f, -15.0f), hisFace = 41f },
            // owner, 26 Dec: Ollin's final scene, at dawn in the palace kitchens, after your room (its middle follows your choice there)
            new Outing { id = "ollin_final1", name = "The good bowl", place = "The Palace Kitchens", bondNeeded = 5, dawnOnly = true, you = new Vector3(-26.0f, 0f, 44.6f), youFace = 300f, him = new Vector3(-27.4f, 0f, 45.4f), hisFace = 120f },
            new Outing { id = "ollin_final2", name = "The good bowl", place = "The Palace Kitchens", bondNeeded = 5, dawnOnly = true, you = new Vector3(-26.0f, 0f, 44.6f), youFace = 300f, him = new Vector3(-27.4f, 0f, 45.4f), hisFace = 120f },
            // owner, 26 Dec: Renzo's final scene, at dawn at his stall, after your room (its middle follows your answer there)
            new Outing { id = "renzo_final1", name = "Your stool", place = "Renzo's Stall", bondNeeded = 5, dawnOnly = true, you = new Vector3(31.6f, 0f, 11.4f), youFace = 200f, him = new Vector3(31.0f, 0f, 9.3f), hisFace = 20f },
            new Outing { id = "renzo_final2", name = "Your stool", place = "Renzo's Stall", bondNeeded = 5, dawnOnly = true, you = new Vector3(31.6f, 0f, 11.4f), youFace = 200f, him = new Vector3(31.0f, 0f, 9.3f), hisFace = 20f },
            // owner, 26 Dec: Elden's final scene, his first evening class at sundown in the palace courtyard, after your room (its middle follows your answer there)
            new Outing { id = "elden_final1", name = "The first lesson", place = "Palace Courtyard", bondNeeded = 5, duskOnly = true, you = new Vector3(-12f, 0f, 2.6f), youFace = 0f, him = new Vector3(-10.6f, 0f, 3.1f), hisFace = -110f },
            new Outing { id = "elden_final2", name = "The first lesson", place = "Palace Courtyard", bondNeeded = 5, duskOnly = true, you = new Vector3(-12f, 0f, 2.6f), youFace = 0f, him = new Vector3(-10.6f, 0f, 3.1f), hisFace = -110f },
            new Outing { id = "reyn_final1", name = "Just sand", place = "Reyn's Camp", bondNeeded = 5, nightOnly = true, you = new Vector3(-73.4f, 0f, -38.6f), youFace = 120f, him = new Vector3(-70.8f, 0f, -39.2f), hisFace = -70f },
            new Outing { id = "reyn_final2", name = "Just sand", place = "Reyn's Camp", bondNeeded = 5, nightOnly = true, you = new Vector3(-73.4f, 0f, -38.6f), youFace = 120f, him = new Vector3(-70.8f, 0f, -39.2f), hisFace = -70f },
            new Outing { id = "tezca_father1", name = "What Father remembers", place = "Palace Garden", bondNeeded = 5, nightOnly = true, you = new Vector3(-12f, 0f, 2.6f), youFace = 0f, him = new Vector3(-10.6f, 0f, 3.1f), hisFace = -110f },
            new Outing { id = "tezca_father2", name = "What Father remembers", place = "Palace Garden", bondNeeded = 5, nightOnly = true, you = new Vector3(-12f, 0f, 2.6f), youFace = 0f, him = new Vector3(-10.6f, 0f, 3.1f), hisFace = -110f },
            new Outing { id = "bram_bout", name = "The title bout", place = "The Pit", bondNeeded = 5, nightOnly = true, you = new Vector3(39f, 0.03f, -80.6f), youFace = 180f, him = new Vector3(39f, 0.03f, -83.4f), hisFace = 0f },
            new Outing { id = "bram_belts", name = "Hanging the belts", place = "The Tavern", bondNeeded = 5, nightOnly = true, you = new Vector3(37f, 0f, 15.0f), youFace = 0f, him = new Vector3(37f, 0f, 17.6f), hisFace = 180f },
            new Outing { id = "fav_tezca", name = "His favourite place", place = "The Sunstone Ledge", bondNeeded = 5, you = new Vector3(-8.5f, TempleTop, -68.6f), youFace = 90f, him = new Vector3(-6.6f, TempleTop, -69.4f), hisFace = -90f },
            new Outing { id = "fav_rowan", name = "His favourite place", place = "The Garden at Night", bondNeeded = 5, nightOnly = true, you = new Vector3(-14f, 0f, 6.9f), youFace = 90f, him = new Vector3(-12f, 0f, 7.0f), hisFace = -90f },
            // Tlachi and Tzayul's favourite places, owner-approved 23 Dec ("Young heroes' bond-5 places: Tlachi and Tzayul")
            new Outing { id = "fav_hector", name = "His favourite place", place = "The Warden's Table", bondNeeded = 5, nightOnly = true, you = new Vector3(-18.4f, 0f, -3.6f), youFace = 250f, him = new Vector3(-19.5f, 0f, -4.5f), hisFace = 55f },   // inside the palace's west gate, by the gate ledger
            new Outing { id = "fav_tzayul", name = "His favourite place", place = "The Herald's Step", bondNeeded = 5, nightOnly = true, you = new Vector3(-0.9f, TempleTop, -67.6f), youFace = 20f, him = new Vector3(0.9f, TempleTop, -67.6f), hisFace = -20f },   // the top of the temple's grand stair, over the city
            new Outing { id = "fav_pip", name = "His favourite place", place = "The Tavern Roof", bondNeeded = 5, you = new Vector3(37f, 5.65f, 18f), youFace = 270f, him = new Vector3(38.6f, 5.65f, 19.2f), hisFace = -110f },
        };

        /// <summary>Follow-up outings that aren't listed at all until a scene's answer opens them (owner, 26 Dec): Bram's title
        /// bout after you tell him to fight in his room scene (choice 1), hanging his belts after you tell him to retire (choice 2).
        /// The room scene must be watched to the end; watching it again with the other answer swaps which one is offered.</summary>
        static bool OutingHidden(string outing)
        {
            switch (outing)
            {
                case "bram_bout": return !(SceneSeen("bram", "room") && SceneChoice("bram", "room") == 1);
                case "bram_belts": return !(SceneSeen("bram", "room") && SceneChoice("bram", "room") == 2);
                // owner, 26 Dec: Tezca's final scene opens after the marigold shrine; its opening follows that scene's answer
                // owner, 26 Dec: Reyn's final scene opens after his room scene; its opening follows that scene's answer
                // owner, 26 Dec: Tochin's final scene opens after the road outside the gate; its opening follows that scene's answer
                // owner, 26 Dec: Mazātl's final scene opens after the watch-fire; its opening follows that scene's answer
                case "rowan_final1": return !(SceneSeen("rowan", "rowan_fire") && SceneChoice("rowan", "rowan_fire") == 1);
                case "rowan_final2": return !(SceneSeen("rowan", "rowan_fire") && SceneChoice("rowan", "rowan_fire") == 2);
                case "pip_final1": return !(SceneSeen("pip", "pip_road") && SceneChoice("pip", "pip_road") == 1);
                case "pip_final2": return !(SceneSeen("pip", "pip_road") && SceneChoice("pip", "pip_road") == 2);
                // owner, 26 Dec: Tlachi's final scene opens after the warden's ledger; it follows your reason there
                case "hector_final1": return !(SceneSeen("hector", "fav_hector") && SceneChoice("hector", "fav_hector") == 1);
                case "hector_final2": return !(SceneSeen("hector", "fav_hector") && SceneChoice("hector", "fav_hector") == 2);
                // owner, 26 Dec: Ollin's final scene opens after your room; its middle follows your choice there
                case "ollin_final1": return !(SceneSeen("ollin", "room") && SceneChoice("ollin", "room") == 1);
                case "ollin_final2": return !(SceneSeen("ollin", "room") && SceneChoice("ollin", "room") == 2);
                // owner, 26 Dec: Renzo's final scene opens after your room; its middle follows your answer there
                // owner, 26 Dec: Tavi's final scene opens after your room; its end follows your answer there
                case "tavi_final1": return !(SceneSeen("tavi", "room") && SceneChoice("tavi", "room") == 1);
                case "tavi_final2": return !(SceneSeen("tavi", "room") && SceneChoice("tavi", "room") == 2);
                // owner, 26 Dec: Pizo's final scene opens after your room; its end follows your answer there
                case "pizo_final1": return !(SceneSeen("pizo", "room") && SceneChoice("pizo", "room") == 1);
                case "pizo_final2": return !(SceneSeen("pizo", "room") && SceneChoice("pizo", "room") == 2);
                // owner, 26 Dec: Tzayul's final scene opens after his top-step scene; its end follows your answer there
                case "tzayul_final1": return !(SceneSeen("tzayul", "fav_tzayul") && SceneChoice("tzayul", "fav_tzayul") == 1);
                case "tzayul_final2": return !(SceneSeen("tzayul", "fav_tzayul") && SceneChoice("tzayul", "fav_tzayul") == 2);
                // owner, 26 Dec: Xico's final scene opens after your room; one line follows your answer there
                // owner, 26 Dec: Nilo's final scene opens after your room; one line follows your answer there
                case "nilo_final1": return !(SceneSeen("nilo", "room") && SceneChoice("nilo", "room") == 1);
                case "nilo_final2": return !(SceneSeen("nilo", "room") && SceneChoice("nilo", "room") == 2);
                // owner, 26 Dec: Kanek's final scene opens after your room; it follows the boat's name from his home scene
                // owner, 26 Dec: Kusi's final scene opens after your room; one line follows your answer there
                // owner, 26 Dec: Xook's final scene opens after your room; its opening follows how the pendant went back
                // owner, 26 Dec: Acoatl's (id ozric) final scene opens after your room; it follows what you did with the curse
                // owner, 26 Dec: the final scenes of Lucien, Noct and Ishan open after your room; each follows your answer there
                // owner, 26 Dec: Suamo's (id brannoc) final scene opens after your room; it follows your answer about the rite
                case "suamo_final1": return !(SceneSeen("brannoc", "room") && SceneChoice("brannoc", "room") == 1);
                case "suamo_final2": return !(SceneSeen("brannoc", "room") && SceneChoice("brannoc", "room") == 2);
                // owner, 26 Dec: the final scenes of Nsaku (id griff), Thane, Lumen and Toma open after your room; each follows your answer there
                case "griff_final1": return !(SceneSeen("griff", "room") && SceneChoice("griff", "room") == 1);
                case "griff_final2": return !(SceneSeen("griff", "room") && SceneChoice("griff", "room") == 2);
                case "thane_final1": return !(SceneSeen("thane", "room") && SceneChoice("thane", "room") == 1);
                case "thane_final2": return !(SceneSeen("thane", "room") && SceneChoice("thane", "room") == 2);
                case "lumen_final1": return !(SceneSeen("lumen", "room") && SceneChoice("lumen", "room") == 1);
                case "lumen_final2": return !(SceneSeen("lumen", "room") && SceneChoice("lumen", "room") == 2);
                case "toma_final1": return !(SceneSeen("toma", "room") && SceneChoice("toma", "room") == 1);
                case "toma_final2": return !(SceneSeen("toma", "room") && SceneChoice("toma", "room") == 2);
                // owner, 26 Dec: the final scenes of Huo An (id corin) and Kesh open after your room; each follows your answer there
                case "corin_final1": return !(SceneSeen("corin", "room") && SceneChoice("corin", "room") == 1);
                case "corin_final2": return !(SceneSeen("corin", "room") && SceneChoice("corin", "room") == 2);
                case "kesh_final1": return !(SceneSeen("kesh", "room") && SceneChoice("kesh", "room") == 1);
                case "kesh_final2": return !(SceneSeen("kesh", "room") && SceneChoice("kesh", "room") == 2);
                // owner, 26 Dec: the final scenes of Vesper, Ari, Aurelian and Caelum open after your room; each follows your answer there
                case "aurelian_crown": return !(Game.DB != null && !string.IsNullOrEmpty(Game.DB.act2EndsAfter) && Game.Save.cleared.Contains(Game.DB.act2EndsAfter));   // its name gives the ending away: not listed until it opens (26 Dec)
                case "vesper_final1": return !(SceneSeen("vesper", "room") && SceneChoice("vesper", "room") == 1);
                case "vesper_final2": return !(SceneSeen("vesper", "room") && SceneChoice("vesper", "room") == 2);
                case "ari_final1": return !(SceneSeen("ari", "room") && SceneChoice("ari", "room") == 1);
                case "ari_final2": return !(SceneSeen("ari", "room") && SceneChoice("ari", "room") == 2);
                case "aurelian_final1": return !(SceneSeen("aurelian", "room") && SceneChoice("aurelian", "room") == 1);
                case "aurelian_final2": return !(SceneSeen("aurelian", "room") && SceneChoice("aurelian", "room") == 2);
                case "caelum_final1": return !(SceneSeen("caelum", "room") && SceneChoice("caelum", "room") == 1);
                case "caelum_final2": return !(SceneSeen("caelum", "room") && SceneChoice("caelum", "room") == 2);
                // owner, 26 Dec: the final scenes of Kemmet and Lin open after your room; each follows your answer there
                case "kemmet_final1": return !(SceneSeen("kemmet", "room") && SceneChoice("kemmet", "room") == 1);
                case "kemmet_final2": return !(SceneSeen("kemmet", "room") && SceneChoice("kemmet", "room") == 2);
                case "lin_final1": return !(SceneSeen("lin", "room") && SceneChoice("lin", "room") == 1);
                case "lin_final2": return !(SceneSeen("lin", "room") && SceneChoice("lin", "room") == 2);
                case "lucien_final1": return !(SceneSeen("lucien", "room") && SceneChoice("lucien", "room") == 1);
                case "lucien_final2": return !(SceneSeen("lucien", "room") && SceneChoice("lucien", "room") == 2);
                case "noct_final1": return !(SceneSeen("noct", "room") && SceneChoice("noct", "room") == 1);
                case "noct_final2": return !(SceneSeen("noct", "room") && SceneChoice("noct", "room") == 2);
                case "ishan_final1": return !(SceneSeen("ishan", "room") && SceneChoice("ishan", "room") == 1);
                case "ishan_final2": return !(SceneSeen("ishan", "room") && SceneChoice("ishan", "room") == 2);
                case "ozric_final1": return !(SceneSeen("ozric", "room") && SceneChoice("ozric", "room") == 1);
                case "ozric_final2": return !(SceneSeen("ozric", "room") && SceneChoice("ozric", "room") == 2);
                case "finn_final1": return !(SceneSeen("finn", "room") && SceneChoice("finn", "room") == 1);
                case "finn_final2": return !(SceneSeen("finn", "room") && SceneChoice("finn", "room") == 2);
                case "kusi_final1": return !(SceneSeen("kusi", "room") && SceneChoice("kusi", "room") == 1);
                case "kusi_final2": return !(SceneSeen("kusi", "room") && SceneChoice("kusi", "room") == 2);
                case "marrek_final1": return !(SceneSeen("marrek", "room") && SceneSeen("marrek", "marrek_home") && SceneChoice("marrek", "marrek_home") == 1);
                case "marrek_final2": return !(SceneSeen("marrek", "room") && SceneSeen("marrek", "marrek_home") && SceneChoice("marrek", "marrek_home") == 2);
                case "xico_final1": return !(SceneSeen("xico", "room") && SceneChoice("xico", "room") == 1);
                case "xico_final2": return !(SceneSeen("xico", "room") && SceneChoice("xico", "room") == 2);
                // owner, 26 Dec: Durgan's final scene opens after your room; it follows your loud or quiet answer there
                case "durgan_final1": return !(SceneSeen("durgan", "room") && SceneChoice("durgan", "room") == 1);
                case "durgan_final2": return !(SceneSeen("durgan", "room") && SceneChoice("durgan", "room") == 2);
                // owner, 26 Dec: Mateo's final scene opens after your room; one line follows which tortilla you ate first
                case "kael_final1": return !(SceneSeen("kael", "room") && SceneChoice("kael", "room") == 1);
                case "kael_final2": return !(SceneSeen("kael", "room") && SceneChoice("kael", "room") == 2);
                case "renzo_final1": return !(SceneSeen("renzo", "room") && SceneChoice("renzo", "room") == 1);
                case "renzo_final2": return !(SceneSeen("renzo", "room") && SceneChoice("renzo", "room") == 2);
                // owner, 26 Dec: Elden's final scene opens after your room; its middle follows your answer there
                case "elden_final1": return !(SceneSeen("elden", "room") && SceneChoice("elden", "room") == 1);
                case "elden_final2": return !(SceneSeen("elden", "room") && SceneChoice("elden", "room") == 2);
                case "reyn_final1": return !(SceneSeen("reyn", "room") && SceneChoice("reyn", "room") == 1);
                case "reyn_final2": return !(SceneSeen("reyn", "room") && SceneChoice("reyn", "room") == 2);
                case "tezca_father1": return !(SceneSeen("tezca", "tezca_shrine") && SceneChoice("tezca", "tezca_shrine") == 1);
                case "tezca_father2": return !(SceneSeen("tezca", "tezca_shrine") && SceneChoice("tezca", "tezca_shrine") == 2);
            }
            return false;
        }

        /// <summary>A hero under 18 (Data/HeroAge.cs): never offered the bathhouse or your room, whatever scenes exist.</summary>
        static bool IsYounger(string id) { return HeroAge.IsMinor(id); }

        static HangLine N(string text) { return new HangLine("", Emotion.Neutral, text); }   // narration

        /// <summary>The approved scenes: hero id, then outing id, then the lines (narration has no speaker).
        /// Empty until the owner approves each batch; a hero with no scenes can't be invited yet.</summary>
        [NoAutoStaticsCleanup] static readonly Dictionary<string, Dictionary<string, HangLine[]>> InviteScenes = BuildInviteScenes();   // LodgeInviteScenes.cs

        static string InviteKey { get { return "aw.lodge3d.invite." + DateTime.Now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture); } }
        /// <summary>TEST MODE (remove before release): which answer a final scene follows, as both versions are listed.</summary>
        static string TestVersion(string outing)
        {
            if (!TestMode.On || outing == null) return "";
            return outing.EndsWith("_final1") ? " [after answer 1]" : outing.EndsWith("_final2") ? " [after answer 2]" : "";
        }

        static bool InvitedToday { get { return !TestMode.On && PlayerPrefs.HasKey(InviteKey); } }   // TEST MODE (remove before release): no daily invitation limit

        Button inviteBtn;
        bool inviteActive;
        Standee invitee; Vector3 inviteeHome; float inviteeRadius; Vector3 inviteReturn; float inviteReturnYaw;

        bool CanInvite(Standee s) { return s != null && InviteScenes.ContainsKey(SceneKey(s.c.id)) && Game.Owned(s.c.id) != null; }

        /// <summary>Whose scenes a hero plays: a form with its own scenes (private content may add them) uses those, anyone else his card's.</summary>
        static string SceneKey(string id) { return id != null && InviteScenes.ContainsKey(id) ? id : Game.Card(id); }

        void AddInviteButton(RectTransform row)
        {
            inviteBtn = UI.Button(row, "Invite", ShowInvites, BtnStyle.Gold, 22);
            UI.Size(inviteBtn, 150, 60);
            inviteBtn.transform.SetSiblingIndex(1);
        }

        void RefreshInvite()
        {
            if (inviteBtn == null) return;
            inviteBtn.gameObject.SetActive(CanInvite(talkingTo));
        }

        /// <summary>What a locked outing waits for: an act, or a stage.</summary>
        static string NeedLabel(string need)
        {
            if (need == "" || (Game.DB != null && need == Game.DB.act2EndsAfter)) return "after Act 2";
            if (Game.DB != null && need == Game.DB.act2StartsAfter) return "in Act 2";
            if (need == LoreReview) return "later in the story";
            return "after stage " + need;
        }

        void ShowInvites()
        {
            if (talkingTo == null) return;
            var s = talkingTo;
            var c = s.c;
            var m = GameRoot.I.Modal(780);
            GameRoot.ModalTitle(m, "Invite " + c.ShortName);
            if (InvitedToday)
            {
                GameRoot.ModalText(m, "You've already spent time with someone today. Invite a hero again tomorrow.", 22, UI.Mute);
            }
            else
            {
                GameRoot.ModalText(m, "Once a day, spend time with one hero. +" + InviteBond + " bond.", 22, UI.Mute);
                int bond = Game.Owned(c.id) != null ? Game.Owned(c.id).bond : 0;
                bool night = tod == Tod.Night || tod == Tod.Dusk;
                Dictionary<string, HangLine[]> scenes;
                InviteScenes.TryGetValue(SceneKey(c.id), out scenes);
                foreach (var o in Outings)
                {
                    if (scenes == null || !scenes.ContainsKey(o.id)) continue;
                    if ((o.id == "bath" || o.id == "room" || o.place == "The Great Bathhouse" || o.place == "Your Room") && IsYounger(c.id)) continue;
                    if (OutingHidden(o.id) && !TestMode.On) continue;   // a follow-up outing a scene's choice hasn't opened yet (TEST MODE (remove before release): both versions show)
                    string need = StoryNeed(c.id, o.id);
                    string why = need != null && !Game.Save.cleared.Contains(need) ? "  (" + NeedLabel(need) + ")"
                        : bond < o.bondNeeded ? "  (bond " + o.bondNeeded + ")" : o.nightOnly && !night ? "  (after dark)" : o.dayOnly && night ? "  (in daylight)" : o.dawnOnly && tod != Tod.Dawn ? "  (at dawn)" : o.duskOnly && tod != Tod.Dusk ? "  (at sundown)" : "";
                    var oo = o;
                    var lines = scenes[o.id];
                    // Bram's yard: one line depends on his title-bout choice in his room scene (approved 20 Dec)
                    if (o.id == "bram_yard") { HangLine[] v; if (scenes.TryGetValue("bram_yard#" + SceneChoice("bram", "room"), out v)) lines = v; }
                    string tick = SceneSeen(c.id, o.id) ? "<color=#ffd36a>✓</color>  " : "";   // owner, 25 Dec: outings you've already watched
                    var b = UI.Button(m, tick + o.name + TestVersion(o.id) + why, () => { GameRoot.I.CloseModal(); GameRoot.I.StartCoroutine(Go(s, oo, lines)); }, why == "" ? BtnStyle.Gold : BtnStyle.Dark, 24);
                    UI.Size(b, -1, 62); b.interactable = why == "" || TestMode.On;   // TEST MODE (remove before release): bond, story and hour don't shut an outing
                }
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        IEnumerator Fade(float from, float to, float secs)
        {
            if (fader == null)
            {
                fader = UI.Image(hud, new Color(0, 0, 0, 0), UI.White, "Fade");
                UI.Fill(fader.rectTransform);
                fader.raycastTarget = false;
            }
            fader.transform.SetAsLastSibling();
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / secs) { if (fader == null) yield break; fader.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t)); yield return null; }
            if (fader != null) fader.color = new Color(0, 0, 0, to);
        }

        /// <summary>Which way you look when an outing starts: its own direction, turned toward him when he'd be out of the picture
        /// (seen in Unity 26 Dec: side-by-side scenes opened on an empty view). He then stands about a third in from the edge, with
        /// the scene's own view beside him. In a canoe the seats already face each other.</summary>
        static float OutingYaw(Outing o)
        {
            if (o.boat) return o.youFace;
            Vector3 to = o.him - o.you;
            if (to.x * to.x + to.z * to.z < 0.04f) return o.youFace;
            float at = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, off = Mathf.DeltaAngle(at, o.youFace);
            return Mathf.Abs(off) <= 24f ? o.youFace : at + Mathf.Sign(off) * 24f;
        }

        IEnumerator Go(Standee s, Outing o, HangLine[] lines)
        {
            if (InvitedToday || s == null) yield break;
            EndTalk();
            PlayerPrefs.SetString(InviteKey, s.c.id); PlayerPrefs.Save();
            inviteReturn = player.position; inviteReturnYaw = yaw;
            yield return Fade(0f, 1f, 0.45f);
            if (player == null) yield break;
            // both of you to the place
            invitee = s; inviteeHome = s.home; inviteeRadius = s.radius;
            s.home = s.target = o.him; s.radius = 0f;
            s.root.position = o.him;
            PlacePlayer(o.you + new Vector3(0, 0.05f, 0), OutingYaw(o));
            if (o.boat) { InviteBoat(true, o); body.enabled = false; seatedInBoat = true; }
            pitch = o.boat ? 14f : 0f;   // in the canoe, look down a little so the boat shows
            ShowPlace(o.place, "With " + s.c.ShortName);
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Fade(1f, 0f, 0.6f);
            // the scene
            inviteActive = true;
            inviteHero = s.c.id; inviteOuting = o.id; choiceCount = 0;
            scene = new List<HangLine>(lines);
            sceneIdx = 0; sceneBranch = 0; choosing = false;
            s.talking = true; s.hop = 1f;
            moveFinger = -1; lookFinger = -1; HideStick(); mouseLooking = false;
            talkBox.gameObject.SetActive(true);
            if (talkButtons != null) talkButtons.gameObject.SetActive(false);
            ShowSceneLine();
        }

        /// <summary>Called when the invitation's scene ends: bond, then back to where you were.</summary>
        IEnumerator FinishInvite()
        {
            var s = invitee;
            invitee = null;
            if (inviteHero != null) MarkSceneSeen(inviteHero, inviteOuting);   // watched to the end (owner, 25 Dec)
            if (s != null)
            {
                bool up = Game.AddBond(s.c.id, InviteBond);
                Game.Commit();
                AudioManager.I.Sfx(up ? "buff" : "heart");
                GameRoot.I.Toast("+" + InviteBond + " bond with " + s.c.ShortName + (up ? ". Bond rose to " + Game.Owned(s.c.id).bond + "! New stories may be open." : ""));
            }
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Fade(0f, 1f, 0.5f);
            if (player == null) yield break;
            seatedInBoat = false; InviteBoat(false, null);
            if (s != null) { s.home = s.target = inviteeHome; s.radius = inviteeRadius; s.root.position = inviteeHome; s.talking = false; }
            PlacePlayer(inviteReturn + new Vector3(0, 0.05f, 0), inviteReturnYaw);
            yield return Fade(1f, 0f, 0.5f);
        }

        GameObject inviteBoat;

        /// <summary>The canoe you and he sit in on a boat outing (the chinampa fields, Tlachi's racing reach): between your two
        /// seats, its length along the line from his seat to yours. (It used to sit at a fixed spot off the fields' landing,
        /// which the east wall moving in left 42 m from the seats.)</summary>
        void InviteBoat(bool show, Outing o)
        {
            if (!show) { if (inviteBoat != null) inviteBoat.SetActive(false); return; }
            if (inviteBoat == null)
            {
                var holder = new GameObject("InviteCanoe").transform;
                holder.SetParent(world.transform, false);
                var wood = Lit(CityTex.Wood(), C(150, 96, 60));
                var hull = Piece("Hull", Meshes.Box(1.0f, 0.42f, 3.8f, 1f), wood, holder);
                hull.transform.localPosition = new Vector3(0, -0.2f, 0);
                for (int e = -1; e <= 1; e += 2)
                {
                    var tip = Piece("Tip", Meshes.Pyramid(1.0f, 0.9f), wood, holder);
                    tip.transform.localPosition = new Vector3(0, 0.02f, e * 1.9f);
                    tip.transform.localRotation = Quaternion.Euler(e * 90f, 0, 0);
                    tip.transform.localScale = new Vector3(1f, 1f, 0.45f);
                }
                var band = Piece("Band", Meshes.Box(1.05f, 0.08f, 3.82f, 1f), mRed, holder);
                band.transform.localPosition = new Vector3(0, 0.12f, 0);
                var paddle = Piece("Paddle", Meshes.Box(0.08f, 0.06f, 1.6f, 1f), mWood, holder);
                paddle.transform.localPosition = new Vector3(0.62f, 0.14f, 0.7f); paddle.transform.localRotation = Quaternion.Euler(0, 12f, -20f);
                inviteBoat = holder.gameObject;
            }
            var mid = (o.you + o.him) * 0.5f; var along = o.you - o.him; along.y = 0f;
            inviteBoat.transform.position = new Vector3(mid.x, -1.45f, mid.z);
            inviteBoat.transform.rotation = along.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(along.normalized) : Quaternion.identity;
            inviteBoat.SetActive(true);
        }

        // a choice in a scene: two answers; the scene then plays the lines of the one you picked
        string inviteHero, inviteOuting;
        int choiceCount;

        /// <summary>Saves an invitation choice so later lines and scenes can refer to it.</summary>
        static void RememberChoice(string hero, string outing, int n, int pick)
        {
            var list = Game.Save.sceneChoices;
            if (list == null) list = Game.Save.sceneChoices = new List<string>();
            string key = hero + "/" + outing + "/" + n + "=";
            list.RemoveAll(e => e.StartsWith(key));
            list.Add(key + pick);
            Game.Commit();
        }

        /// <summary>The answer you gave to choice n (from 1) of a hero's invitation scene: 1 or 2, or 0 if you haven't made it yet.
        /// E.g. SceneChoice("hector", "room") is 1 for "For the city", 2 for "For all of you".</summary>
        public static int SceneChoice(string hero, string outing, int n = 1)
        {
            var list = Game.Save != null ? Game.Save.sceneChoices : null;
            if (list == null) return 0;
            string key = hero + "/" + outing + "/" + n + "=";
            foreach (var e in list) if (e.StartsWith(key)) { int v; return int.TryParse(e.Substring(key.Length), out v) ? v : 0; }
            return 0;
        }

        int sceneBranch;
        bool choosing;
        RectTransform choiceRow;

        void ShowChoice(string[] options)
        {
            choosing = true;
            if (choiceRow != null) Object.Destroy(choiceRow.gameObject);
            choiceRow = UI.Node("Choice", talkBox);
            UI.Place(choiceRow, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(900, 70));
            UI.HLayout(choiceRow, 24, 0, TextAnchor.MiddleCenter);
            for (int i = 0; i < options.Length; i++)
            {
                int pick = i + 1;
                var b = UI.Button(choiceRow, options[i], () => Choose(pick), i == 0 ? BtnStyle.Gold : BtnStyle.Dark, 26);
                UI.Size(b, 400, 66);
            }
        }

        void Choose(int pick)
        {
            if (!choosing) return;
            choosing = false;
            sceneBranch = pick;
            if (inviteActive && inviteHero != null) RememberChoice(inviteHero, inviteOuting, ++choiceCount, pick);
            if (choiceRow != null) { Object.Destroy(choiceRow.gameObject); choiceRow = null; }
            AudioManager.I.Sfx("click");
            if (inviteActive && inviteOuting == "noct_bells") RingBell(pick == 1 ? 0.45f : 1f);   // the stone in Noct's tower
            sceneIdx++;
            ShowSceneLine();
        }

        /// <summary>A narration line in the talk box: no name, no face.</summary>
        void Narrate(string text)
        {
            speaking = null; speakingC = null;
            ShowSpeakerFrame(false);
            nameText.text = "";
            emblemL.enabled = emblemR.enabled = false;
            // narration: the portrait frame holds the sun medallion instead of a face
            var sun = UI.SunMedallion;
            if (sun != null)
            {
                face.texture = sun.texture;
                var tr = sun.textureRect; float tw = sun.texture.width, th = sun.texture.height;
                face.uvRect = new Rect(tr.x / tw, tr.y / th, tr.width / tw, tr.height / th);
            }
            face.enabled = sun != null;
            if (typing != null) GameRoot.I.StopCoroutine(typing);
            typing = GameRoot.I.StartCoroutine(Type(text));
        }
    }
}
