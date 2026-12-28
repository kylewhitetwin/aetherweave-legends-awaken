using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Enterable townsfolk houses (owner's plan, 20 Dec, "Enterable houses: lines for approval", all approved; atmosphere
    /// only, no shop menus or bond). On each ring side, the two plain courtyard houses nearest that side's market open
    /// up as a shop and a family home: a walk-in room like the heroes' homes, two Looks, and a townsperson with their own
    /// lines (two by day, one at night).
    /// </summary>
    public partial class LodgeCityScreen
    {
        class TownKeeper { public string kind, room, citizen, title, night; public string[] day; public string lookA, textA, lookB, textB; }

        [NoAutoStaticsCleanup] static readonly Dictionary<string, TownKeeper> TownKeepers = new Dictionary<string, TownKeeper>
        {
            // west
            { "town_tortilla", new TownKeeper { room = "The Tortilla Shop", citizen = "farmer_deer", title = "Tortilla maker",
                lookA = "Look at the comal", textA = "A clay griddle as wide as a war shield, never quite cold. The tortillas on it puff up one by one like they've had a fright.",
                lookB = "Look at the maize baskets", textB = "Blue, yellow, red and a speckled kind nobody can name. A sign in charcoal: \"Ask before you touch. Ask twice before you squeeze.\"",
                day = new[] { "Fresh from the comal. Mind your fingers, they bite back.", "The school children come at noon like a flock of crows. I hide the good ones." },
                night = "Mm. Dough's resting. So am I. Come at dawn." } },
            { "town_farmhome", new TownKeeper { room = "A Farming Family's Home", citizen = "farmer_deer", title = "Farmer",
                lookA = "Look at the hearth", textA = "Three hearthstones and a pot of beans that has been simmering, in one way or another, for three generations.",
                lookB = "Look at the tools", textB = "A digging stick worn smooth, a seed bag, and a child's smaller digging stick leaning beside it exactly the same way.",
                day = new[] { "We go out to the fields at first light and come back when the herons do.", "Elden teaches our youngest his letters. Now he labels everything. The dog is labelled." },
                night = "Shh. The little ones are finally asleep. Good night." } },
            // north
            { "town_cacao", new TownKeeper { room = "The Cacao House", citizen = "noblewoman_macaw", title = "Cacao seller",
                lookA = "Look at the pouring jars", textA = "Two tall jars and a long fall of chocolate poured from one into the other until the foam stands up on its own.",
                lookB = "Look at the cacao beans", textB = "A bowl of beans on the counter. In the market they're money; in here they're breakfast. The owner counts them either way.",
                day = new[] { "Foam first, then flavour. Anyone who drinks it flat deserves it flat.", "The guest house sends roasted maize over and I send chocolate back. We both pretend it's a trade." },
                night = "The jars are washed and I'm off my feet. Tomorrow, dear." } },
            { "town_drummer", new TownKeeper { room = "A Drummer's Home", citizen = "fisherman_otter", title = "Fisher and drummer",
                lookA = "Look at the drum", textA = "A big upright drum with a jaguar-hide head, a little scuffed where the hands always land.",
                lookB = "Look at the nets", textB = "Fishing nets folded neatly on a shelf. Beside them, a pair of drumsticks in exactly the same careful fold.",
                day = new[] { "Fish in the morning, drum in the evening. The dancers say I keep good time. I say the fish do.", "When the stage plays, the whole north side taps its feet. Even the gulls." },
                night = "Can't drum now, the neighbours would have my hide. And the drum's." } },
            // east
            { "town_kites", new TownKeeper { room = "The Fan and Kite Maker's", citizen = "merchant_armadillo", title = "Fan and kite maker",
                lookA = "Look at the fans", textA = "Feather fans in every colour, pinned to the wall like a flock that stopped to rest. One sways in a breeze that isn't there.",
                lookB = "Look at the kites", textB = "Paper kites shaped like birds, a serpent, a sun. A half-finished one on the table has only one eye painted so far.",
                day = new[] { "Ehecatl's own wind blows down this side of the city. Bad for hats, wonderful for business.", "The children fly them on the causeway. I mend them by evening. Then they fly them into the lake again." },
                night = "No wind tonight. Kites are sulking, and so am I." } },
            { "town_gardener", new TownKeeper { room = "A Gardener's Home", citizen = "farmer_deer", title = "Gardener",
                lookA = "Look at the seedlings", textA = "Little clay pots of seedlings on every sill, each with a pebble on top to say which day it was planted.",
                lookB = "Look at the water jar", textB = "A big jar of canal water with a gourd ladle. The ladle has been patched so often it's more patch than gourd.",
                day = new[] { "Aurelian buys my water lilies. He never says thank you, but he always comes back.", "Flowers on the left, herbs on the right, and don't ask about the pot in the middle." },
                night = "The moonflowers are out. Look, quietly, then let an old gardener sleep." } },
            // south
            { "town_herbs", new TownKeeper { room = "The Herbalist's", citizen = "fisherman_cormorant", title = "Herbalist",
                lookA = "Look at the drying herbs", textA = "Bunches of herbs hung upside down from every beam, so the whole room smells green. You have to duck.",
                lookB = "Look at the jars", textB = "Rows of clay jars, each with a painted sign: a leaf, a tooth, a sad stomach, a sleeping face.",
                day = new[] { "The clinic sends me the ones who need a hot drink, and I send back the ones who need more than that.", "I fished for twenty years. Now I sell leaves. The leaves never get away." },
                night = "If you can't sleep, the jar with the sleeping face. Now let me use it myself." } },
            { "town_bathkeeper", new TownKeeper { room = "A Bath Attendant's Home", citizen = "nobleman_macaw", title = "Bath attendant",
                lookA = "Look at the towels", textA = "Cotton towels folded into perfect squares and stacked higher than is wise.",
                lookB = "Look at the firewood", textB = "A neat pile of split wood for the sweat-baths, and a pair of sandals with soot on the soles.",
                day = new[] { "I keep the temazcalli fires. Too hot and they complain; too cool and they complain louder.", "The porters come every noon, like the sun. The fishermen come every evening, like the rain." },
                night = "The fires are banked and the stones are sleeping. So should you be." } },
        };

        static bool IsTownShop(string kind) { return kind == "town_tortilla" || kind == "town_cacao" || kind == "town_kites" || kind == "town_herbs"; }

        /// <summary>The two plain courtyard houses nearest a market, by seed: the first gets the shop, the second the home.</summary>
        static Dictionary<int, string> TownRooms(List<HouseSlot> houses, Vector3 market, string shop, string home)
        {
            var map = new Dictionary<int, string>();
            int a = -1, b = -1; float da = float.MaxValue, db = float.MaxValue;
            for (int i = 0; i < houses.Count; i++)
            {
                var h = houses[i];
                if (h.special != null || h.w < 5f || h.d < 4f) continue;
                float d = (h.front - market).sqrMagnitude;
                if (d < da) { b = a; db = da; a = i; da = d; }
                else if (d < db) { b = i; db = d; }
            }
            if (a >= 0) map[houses[a].seed] = shop;
            if (b >= 0) map[houses[b].seed] = home;
            return map;
        }

        /// <summary>Builds a town room (the shell and props through HeroHome), its two Looks and its keeper.</summary>
        void TownRoom(Transform st, Transform live, HouseSlot h, Material wall, string kind)
        {
            HeroHome(st, live, h.front, h.yaw, h.w, h.d, h.h, wall, kind);
            TownKeeper k;
            if (!TownKeepers.TryGetValue(kind, out k)) return;
            var rot = Quaternion.Euler(0f, h.yaw, 0f);
            float hw = h.w * 0.5f;
            LookAt(k.lookA, h.front + rot * new Vector3(hw - 1.6f, 0f, h.d - 1.6f), k.textA);
            LookAt(k.lookB, h.front + rot * new Vector3(-hw + 1.4f, 0f, h.d * 0.5f), k.textB);
            var w = PlaceCitizenW(live, k.citizen, h.front + rot * new Vector3(-0.9f, 0f, h.d * 0.55f), 0.35f);
            if (w != null) { w.title = k.title; w.dayLines = k.day; w.nightLine = k.night; }
        }

        /// <summary>The things in a town room (called from HeroHome's switch).</summary>
        void TownProps(Transform hs, string kind, float hw, float d, float t)
        {
            float tx = hw - t - 1.0f;
            switch (kind)
            {
                case "town_tortilla":
                    Round("Comal", Lit(null, C(120, 80, 60)), hs, hs.TransformPoint(new Vector3(tx, 0.81f, d - t - 1.1f)), 0.45f, 0.05f, 18, 1f, false);   // on the table
                    for (int i = 0; i < 4; i++) Round("MaizeBasket", Lit(CityTex.Wood(), i % 2 == 0 ? C(70, 90, 160) : C(220, 180, 60)), hs, hs.TransformPoint(new Vector3(-hw + t + 0.5f, 0f, 0.9f + i * 0.7f)), 0.28f, 0.42f, 12, 1f);
                    break;
                case "town_farmhome":
                    for (int i = 0; i < 3; i++) Round("Hearthstone", mStoneDark, hs, hs.TransformPoint(new Vector3(Mathf.Cos(i * 2.1f) * 0.28f, 0f, d - t - 0.9f + Mathf.Sin(i * 2.1f) * 0.28f)), 0.13f, 0.2f, 8, 1f);
                    Round("BeanPot", Lit(CityTex.Plaster(), C(170, 100, 70)), hs, hs.TransformPoint(new Vector3(0f, 0.2f, d - t - 0.9f)), 0.24f, 0.3f, 12, 1f, false);
                    LBlock("DiggingStick", mWood, hs, -hw + t + 0.1f, -hw + t + 0.16f, 0f, 1.6f, 1.2f, 1.26f, 1f);
                    LBlock("SmallStick", mWood, hs, -hw + t + 0.1f, -hw + t + 0.16f, 0f, 1.0f, 1.5f, 1.56f, 1f);
                    break;
                case "town_cacao":
                    for (int i = 0; i < 2; i++) Round("PouringJar", Lit(CityTex.Plaster(), C(150, 90, 60)), hs, hs.TransformPoint(new Vector3(tx - 0.3f + i * 0.6f, 0.8f, d - t - 1.1f)), 0.14f, 0.5f, 12, 1f, false);
                    Round("BeanBowl", Lit(CityTex.Wood(), C(110, 70, 40)), hs, hs.TransformPoint(new Vector3(-hw + t + 0.6f, 0f, 1.2f)), 0.3f, 0.6f, 12, 1f);
                    break;
                case "town_drummer":
                    Round("Drum", Lit(CityTex.Wood(), C(150, 100, 60)), hs, hs.TransformPoint(new Vector3(0.9f, 0f, d - t - 0.8f)), 0.32f, 0.9f, 16, 1f);
                    Round("DrumHead", Lit(null, C(210, 170, 110)), hs, hs.TransformPoint(new Vector3(0.9f, 0.9f, d - t - 0.8f)), 0.3f, 0.03f, 16, 1f, false);
                    LBlock("FoldedNets", mCloth, hs, -hw + t, -hw + t + 0.35f, 1.3f, 1.45f, 0.9f, 2.4f, 1f, false);
                    break;
                case "town_kites":
                    Color[] cols = { C(40, 150, 110), C(220, 170, 40), C(200, 60, 50), C(60, 110, 190) };
                    for (int i = 0; i < 6; i++)
                    {
                        var fan = Piece("Fan", Meshes.Quad(0.5f, 0.6f, 0.5f), Lit(null, cols[i % 4]), hs);
                        fan.transform.localPosition = new Vector3(-hw + 0.9f + i * 0.75f, 1.6f, d - t - 0.02f);
                        fan.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    }
                    LBlock("Kite", Lit(CityTex.Cloth(), C(230, 210, 170)), hs, tx - 0.5f, tx + 0.5f, 0.81f, 0.83f, d - t - 1.5f, d - t - 0.7f, 1f, false);
                    break;
                case "town_gardener":
                    for (int i = 0; i < 6; i++) Round("SeedlingPot", Lit(CityTex.Plaster(), C(176, 110, 76)), hs, hs.TransformPoint(new Vector3(-hw + 0.8f + i * 0.5f, 1.2f, t + 0.15f)), 0.1f, 0.16f, 8, 1f, false);
                    Round("WaterJar", Lit(CityTex.Plaster(), C(176, 110, 76)), hs, hs.TransformPoint(new Vector3(-hw + t + 0.5f, 0f, d * 0.5f)), 0.35f, 0.8f, 12, 1f);
                    break;
                case "town_herbs":
                    for (int i = 0; i < 7; i++)
                    {
                        var bunch = Piece("HerbBunch", Meshes.Rock(0.16f, 3100 + i, 0.3f), mLeaves, hs);
                        bunch.transform.localPosition = new Vector3(-hw + 0.7f + i * 0.6f, 2.5f, d * 0.4f + (i % 2) * 0.8f);
                    }
                    for (int i = 0; i < 5; i++) Round("HerbJar", Lit(CityTex.Plaster(), C(190, 160, 120)), hs, hs.TransformPoint(new Vector3(-hw + t + 0.18f, 1.3f, 0.9f + i * 0.35f)), 0.1f, 0.22f, 8, 1f, false);
                    break;
                case "town_bathkeeper":
                    LBlock("Towels", Lit(CityTex.Plaster(), C(236, 226, 206)), hs, tx - 0.35f, tx + 0.35f, 0.8f, 1.25f, d - t - 1.3f, d - t - 0.8f, 1f, false);
                    for (int i = 0; i < 4; i++) LBlock("Firewood", mWood, hs, -hw + t + 0.1f, -hw + t + 1.1f, i * 0.16f, i * 0.16f + 0.15f, 1.0f, 1.9f, 1f, i == 0);
                    break;
            }
        }
    }
}
