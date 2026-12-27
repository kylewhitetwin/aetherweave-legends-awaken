using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The 2D city prototype (owner, 24 Dec): the palace courtyard seen from above, as in an old top-down JRPG. You walk
    /// it as your avatar's chibi (tap or hold to walk there, or WASD and the arrow keys), and the heroes stand where the
    /// 3D city puts them right now, drawn as their battle chibis (side view: they face left or right). Walk up to one
    /// and Talk.
    ///
    /// The map is Muse's painted district (Resources/Lodge2D/courtyard) when it is in, laid over the same ground the 3D
    /// city uses: one picture metre is <see cref="Ppm"/> pixels, x east and z north, so every hero spot carries over.
    /// Without the painting a plain stand-in is drawn from the walkable shapes below.
    /// </summary>
    public class Lodge2DScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return Game.DB.LodgeMusic; } }

        // ---------- the district ----------

        /// <summary>Picture pixels to a metre of the city.</summary>
        const float Ppm = 70f;
        const float Speed = 5.2f, Radius = 0.45f, TalkReach = 2.3f;
        /// <summary>
        /// A district of the 2D city. The owner's plan (24 Dec, by voice): nine districts on a three-by-three grid with the
        /// temple in the centre, each one step from its neighbours:
        ///     Palace Terrace  | Palace Courtyard | Artisans' Quarter
        ///     Docks and Reeds | Temple Plaza     | The Market
        ///     The Farms       | Causeway Gate    | Homes Quarter
        /// The courtyard, terrace, market, docks and temple are measured in the 3D city's own metres (x east, z north), so
        /// heroes stand exactly where the 3D city puts them. The artisans' and homes quarters, the farms and the causeway
        /// gather the places spread out across the 3D city: a hero at one of them stands at a stop signed with its name.
        /// map: its painting in Resources/Lodge2D (a plain stand-in until Muse paints it); walk: where you can go; solids
        /// and pools: what you bump into; exits: walk into one to go next door (you arrive at that district's way back).
        /// </summary>
        public class District
        {
            public string id, name, map;
            public Rect bounds, walk;
            public Rect[] solids = new Rect[0];
            public Vector3[] pools = new Vector3[0];   // x, z, radius
            public Exit[] exits = new Exit[0];
            public Vector2 start;
            public Vector2[] stops = new Vector2[0];   // where heroes at this district's places stand
            public bool measured;                      // in the 3D city's metres (heroes keep their spots)
        }
        public class Exit { public Rect zone; public string to, label; }

        /// <summary>Where you arrive: a district, and the district you came from (you arrive at its way back).</summary>
        public class Arrival { public string district, from; }

        static Exit X(float x0, float z0, float x1, float z1, string to, string label) { return new Exit { zone = R(x0, z0, x1, z1), to = to, label = label }; }

        /// <summary>The stops in a gathering district (its own 48 x 32 m), filled in order.</summary>
        static readonly Vector2[] QuarterStops =
        {
            new Vector2(10f, 24f), new Vector2(20f, 26f), new Vector2(30f, 26f), new Vector2(40f, 24f),
            new Vector2(42f, 14f), new Vector2(36f, 7f), new Vector2(24f, 6f), new Vector2(12f, 7f),
            new Vector2(18f, 16f), new Vector2(30f, 16f), new Vector2(24f, 20f), new Vector2(8f, 15f),
        };

        static District Quarter(string id, string name, Exit[] exits)
        {
            return new District { id = id, name = name, map = id, bounds = R(0f, 0f, 48f, 32f), walk = R(1f, 1f, 47f, 31f), exits = exits, start = new Vector2(24f, 16f), stops = QuarterStops };
        }

        static District[] Districts = Make();
        static District[] Make() { return new[] {
            new District
            {
                id = "temple", name = "The Temple Plaza", map = "temple", measured = true,
                bounds = R(-36f, -66f, 30f, -24f), walk = R(-35f, -65f, 29f, -25f),
                solids = new[] { R(-30f, -66f, 24f, -52f) },   // the temple's lowest tier (its steps and summit are upstairs)
                exits = new[]
                {
                    X(-2.3f, -25.4f, 2.3f, -25f, "courtyard", "The Palace Courtyard"),
                    X(-35f, -42f, -34.6f, -36f, "docks", "‹ The Docks"),
                    X(28.6f, -42f, 29f, -36f, "market", "The Market ›"),
                    X(24.5f, -65f, 29f, -64.6f, "causeway", "The Causeway Gate"),
                },
                // the summit's heroes (Ishan's stars, Tezca's ledge) wait at the foot of the grand stair
                stops = new[] { new Vector2(-3.5f, -49.6f), new Vector2(3.5f, -49.6f), new Vector2(-1f, -48.8f), new Vector2(1.5f, -48.8f) },
                start = new Vector2(0f, -27f),
            },
            new District
            {
                id = "courtyard", name = "The Palace Courtyard", map = "courtyard", measured = true,
                bounds = R(-26f, -24f, 26f, 22f),
                walk = R(-24.3f, -18.2f, 24.3f, 20f),   // traced from Muse's painting (24 Dec): palace steps to the gate's arch
                solids = new[]
                {
                    R(-26f, 11.6f, -23.5f, 22f), R(23.5f, 11.6f, 26f, 22f),   // the walls beside the palace front
                    R(-26f, 0.6f, -20.3f, 11.6f), R(20f, 0.6f, 26f, 11.6f),   // the pillared wall sections with torches
                    R(-20f, 1.2f, -10.8f, 4.7f),                              // the upper herb bed
                    R(-22.4f, -8.3f, -12.25f, -4f),                           // the lower herb bed
                    R(9.3f, 5.4f, 14.2f, 10.2f), R(13.8f, 1.5f, 21.7f, 11.5f), R(11.5f, 2.7f, 16.9f, 6.6f),   // the planter cluster
                    R(-19f, -12.5f, -14.6f, -9.25f),                          // the table and stools
                    R(-4.8f, -18.2f, -2.3f, -16.9f), R(2.3f, -18.2f, 4.9f, -16.9f),   // the gate's pillars
                },
                pools = new[] { new Vector3(0f, -1.3f, 3.6f) },   // the fountain
                exits = new[]
                {
                    X(-2.3f, -18.2f, 2.3f, -17.8f, "temple", "To the Temple"),
                    X(-3f, 19.6f, 3f, 20f, "terrace", "Up to the Palace Terrace"),
                    X(-24.3f, -3f, -23.9f, 3f, "terrace", "‹ The Palace Terrace"),
                    X(23.9f, -3f, 24.3f, 3f, "artisans", "The Artisans' Quarter ›"),
                },
                start = new Vector2(0f, -16f),
            },
            new District
            {
                // the palace's upper floor: its terrace and the grand stairs, where Aurelian, Caelum and Kemmet keep
                id = "terrace", name = "The Palace Terrace", map = "terrace", measured = true,
                bounds = R(-28f, 12f, 28f, 32f), walk = R(-27f, 13f, 27f, 31f),
                exits = new[]
                {
                    X(-3f, 13f, 3f, 13.4f, "courtyard", "Down to the Courtyard"),
                    X(26.6f, 20f, 27f, 24f, "courtyard", "The Courtyard ›"),
                    X(-27f, 20f, -26.6f, 24f, "docks", "‹ The Docks"),
                },
                stops = new[] { new Vector2(-18f, 26f), new Vector2(-10f, 27f), new Vector2(10f, 27f), new Vector2(18f, 26f) },
                start = new Vector2(0f, 15.2f),
            },
            new District
            {
                id = "market", name = "The Market", map = "market", measured = true,
                bounds = R(24f, -30f, 52f, 26f), walk = R(25f, -29f, 51f, 25f),
                solids = new[] { R(34f, 19.5f, 44f, 24f) },   // the tavern (its porch, south of z 19.5, is open: heroes stand there in the afternoon)
                exits = new[]
                {
                    X(46f, 24.6f, 50f, 25f, "artisans", "The Artisans' Quarter"),
                    X(25f, -22f, 25.4f, -16f, "temple", "‹ The Temple Plaza"),
                    X(36f, -29f, 40f, -28.6f, "homes", "The Homes Quarter"),
                },
                stops = new[] { new Vector2(28f, -6f), new Vector2(44f, 2f), new Vector2(46f, -18f), new Vector2(28f, 4f) },
                start = new Vector2(27f, -19f),
            },
            new District
            {
                id = "docks", name = "The Docks and Reeds", map = "docks", measured = true,
                bounds = R(-52f, -30f, -24f, 26f), walk = R(-51f, -29f, -25f, 25f),
                exits = new[]
                {
                    X(-40f, 24.6f, -36f, 25f, "terrace", "The Palace Terrace"),
                    X(-25.4f, -22f, -25f, -16f, "temple", "The Temple Plaza ›"),
                    X(-40f, -29f, -36f, -28.6f, "farms", "The Farms"),
                },
                stops = new[] { new Vector2(-40f, 14f), new Vector2(-44f, 4f), new Vector2(-38f, -8f), new Vector2(-42f, -22f) },
                start = new Vector2(-27f, -19f),
            },
            Quarter("artisans", "The Artisans' Quarter", new[] { X(1f, 13f, 1.4f, 19f, "courtyard", "‹ The Palace Courtyard"), X(21f, 1f, 27f, 1.4f, "market", "The Market") }),
            Quarter("homes", "The Homes Quarter", new[] { X(21f, 30.6f, 27f, 31f, "market", "The Market"), X(1f, 13f, 1.4f, 19f, "causeway", "‹ The Causeway Gate") }),
            Quarter("farms", "The Farms", new[] { X(21f, 30.6f, 27f, 31f, "docks", "The Docks"), X(46.6f, 13f, 47f, 19f, "causeway", "The Causeway Gate ›"), X(21f, 1f, 27f, 1.4f, "@farm", "Into the chinampa fields") }),
            Quarter("causeway", "The Causeway Gate", new[] { X(21f, 30.6f, 27f, 31f, "temple", "The Temple Plaza"), X(1f, 13f, 1.4f, 19f, "farms", "‹ The Farms"), X(46.6f, 13f, 47f, 19f, "homes", "The Homes Quarter ›") }),
        }; }

        /// <summary>Which gathering district holds each of the 3D city's own places (a hero there stands at one of its stops).</summary>
        static readonly Dictionary<string, string> PlaceDistrict = new Dictionary<string, string>
        {
            { "Garrick's Forge", "artisans" }, { "The Carving Yard", "artisans" }, { "Ming's Lantern Workshop", "artisans" },
            { "Bartholomew's Workshop", "artisans" }, { "Suamo's Guest House", "homes" }, { "Mateo's Salle", "artisans" },
            { "Huo's Clinic", "artisans" }, { "Noct's Tower", "artisans" }, { "The Bell Loft", "artisans" }, { "Lumen's Stage", "artisans" },
            { "Acoatl's Home", "homes" }, { "Mapach's Home", "homes" }, { "Nsaku's Home", "homes" }, { "Tochin's Loft", "homes" },
            { "Kanek's Home", "homes" }, { "Hildergrant's Parlour", "homes" }, { "The Warden's Room", "homes" }, { "Vesper's Nook", "homes" },
            { "Thane's Grove", "farms" }, { "Mazātl's Herb Garden", "farms" }, { "The Night Garden", "farms" }, { "Reyn's Camp", "farms" },
            { "Bram's Training Yard", "farms" }, { "The Reed Shallows", "farms" },
            { "Aurelian's Water Steps", "causeway" }, { "The Fishers' Dock", "causeway" }, { "The East Ring Market", "causeway" },
            { "The Star Platform", "temple" }, { "The School", "temple" }, { "The Dawn Mural", "temple" }, { "The Festival Steps", "temple" },
            { "Tezca's Room", "terrace" }, { "Caelum's Pavilion", "terrace" }, { "Lucien's Moon Terrace", "terrace" }, { "The Palace Stair", "terrace" },
            { "Renzo's Stall", "market" }, { "The Market", "market" },
        };

        /// <summary>Which district a hero is in, and whether he keeps his own spot there (else he stands at a stop).</summary>
        static string DistrictOf(string id, Vector3 at, out bool ownSpot)
        {
            ownSpot = true;
            var p = new Vector2(at.x, at.z);
            if (at.y > 0.5f && at.y < 8f && Find("terrace").bounds.Contains(p)) return "terrace";
            if (at.y <= 0.5f)
                foreach (var d in Districts)
                    if (d.measured && d.id != "terrace" && d.bounds.Contains(p)) return d.id;
            ownSpot = false;
            HeroCityHours.Entry e; string to;
            if (HeroCityHours.Current(id, out e) && e.place != null && PlaceDistrict.TryGetValue(e.place, out to)) return to;
            if (at.y > 12f) return "temple";   // up on the temple's summit
            return "homes";                    // somewhere in the city: at home
        }

        /// <summary>The name of the place a hero standing at a stop has gone to.</summary>
        static string AwayPlace(string id, Vector3 at)
        {
            HeroCityHours.Entry e;
            if (HeroCityHours.Current(id, out e)) return e.place;
            if (at.y > 12f) return "The Temple Summit";
            return "Out in the city";
        }

        static District Find(string id) { foreach (var d in Districts) if (d.id == id) return d; return Districts[1]; }

        readonly District D;
        readonly Vector2 arriveAt;
        Rect Bounds { get { return D.bounds; } }

        public Lodge2DScreen(Arrival a = null)
        {
            D = Find(a != null ? a.district : "courtyard");
            arriveAt = D.start;
            if (a != null && a.from != null)
                foreach (var e in D.exits)
                    if (e.to == a.from)
                    {
                        // arrive just inside this district's way back to where you came from
                        var c = e.zone.center; var inward = D.walk.center - c;
                        arriveAt = c + (inward.sqrMagnitude > 0f ? inward.normalized : Vector2.zero) * 2.4f;
                        break;
                    }
        }

        static Rect R(float x0, float z0, float x1, float z1) { return new Rect(x0, z0, x1 - x0, z1 - z0); }

        // ---------- state ----------

        RectTransform view, map, actors;
        Actor me;
        readonly List<Actor> heroes = new List<Actor>();
        Vector2? target;               // where a tap sent you (city metres)
        Actor walkTo;                  // a hero you tapped: talk when you reach him
        Button talkBtn, inviteBtn; Text talkText;
        bool inScene;   // an invitation is playing: no walking
        bool leaving;   // walked into a way out
        RectTransform bubble; Text bubbleText; float bubbleLeft; Actor bubbleOn;
        bool night;

        class Actor
        {
            public CharacterData c;
            public RectTransform rt, body;
            public Vector2 pos;   // city metres (x, z)
            public bool faceLeft;
            public float walkT, phase;
            public bool walking;
            public int line = -1;
        }

        public override void Build()
        {
            int hour = DateTime.Now.Hour;
            night = hour >= 20 || hour < 5;

            view = UI.Fill(UI.Node("View", root));
            view.gameObject.AddComponent<RectMask2D>();
            map = UI.Node("Map", view);
            map.anchorMin = map.anchorMax = new Vector2(0.5f, 0.5f);
            map.pivot = new Vector2(0.5f, 0.5f);
            map.sizeDelta = new Vector2(Bounds.width * Ppm, Bounds.height * Ppm);
            DrawGround();
            actors = UI.Node("Actors", map);
            actors.anchorMin = actors.anchorMax = new Vector2(0.5f, 0.5f);
            actors.sizeDelta = Vector2.zero;

            // the touch layer: tap or hold to walk (on the ground, under the heroes so they can be tapped)
            var pad = UI.Image(map, new Color(0, 0, 0, 0), UI.White, "Touch");
            UI.Fill(pad.rectTransform);
            pad.transform.SetSiblingIndex(actors.GetSiblingIndex());
            var tp = pad.gameObject.AddComponent<TouchPad>();
            tp.onPoint = sp => { walkTo = null; target = ScreenToCity(sp); };

            // you, and the heroes where the 3D city puts them now
            var avatar = Account.AvatarHero();
            me = MakeActor(avatar, arriveAt, false, true);
            var seen = new HashSet<string>();
            int stop = 0;
            foreach (var h in Game.Save.heroes)
            {
                string id = Game.Card(h.id);
                if (!seen.Add(id) || (avatar != null && Game.Card(avatar.id) == id)) continue;
                var c = Game.DB.Character(id);
                if (c == null) continue;
                Vector3 at; float face;
                LodgeCityScreen.HeroSpotNow(id, night, out at, out face);
                bool own;
                if (DistrictOf(id, at, out own) != D.id) continue;   // he's in another district
                var pos = new Vector2(at.x, at.z);
                if (!own)
                {
                    // at one of this district's places: a stop signed with its name
                    if (stop >= D.stops.Length) continue;
                    pos = D.stops[stop++];
                    var sign = UI.Text(map, AwayPlace(id, at), 22, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    UI.Shadow(sign, 2); sign.raycastTarget = false;
                    Box(sign.rectTransform, R(pos.x - 5f, pos.y + 2.3f, pos.x + 5f, pos.y + 3f));
                }
                var a = MakeActor(c, pos, Mathf.Repeat(face, 360f) > 180f, false);
                heroes.Add(a);
            }

            // night: the courtyard under a deep blue wash
            if (night)
            {
                var wash = UI.Image(view, new Color(UI.AetherDeep.r * 0.2f, UI.AetherDeep.g * 0.25f, 0.18f, 0.45f), UI.White, "Night");
                UI.Fill(wash.rectTransform); wash.raycastTarget = false;
            }

            // the speech bubble
            bubble = UI.Node("Bubble", view);
            var bimg = UI.Image(bubble, new Color32(255, 248, 234, 240), UI.ParchmentTablet, "Paper");
            UI.Fill(bimg.rectTransform); bimg.raycastTarget = false;
            UI.Trim(bimg, UI.Sandstone);
            bubbleText = UI.Text(bubble, "", 24, new Color32(42, 26, 16, 255), TextAnchor.MiddleCenter, true, FontStyle.Italic);
            UI.Fill(bubbleText.rectTransform, 18, 10, 18, 10); bubbleText.raycastTarget = false;
            bubble.sizeDelta = new Vector2(520, 110);
            bubble.gameObject.SetActive(false);

            // the bar across the top: back, where you are, the time
            var top = UI.Node("Top", root);
            top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.pivot = new Vector2(0.5f, 1);
            top.sizeDelta = new Vector2(0, 96);
            var back = UI.Button(top, "‹ Hearth", () => GameRoot.I.Navigate(ScreenId.Interact), BtnStyle.Dark, 24);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24 + GameRoot.FrameLeft, 0), new Vector2(180, 64));
            var title = UI.Text(top, D.name + "   <size=20><color=#" + ColorUtility.ToHtmlStringRGB(UI.Mute) + ">2D city prototype · " + (night ? "Night" : "Day") + " · " + DateTime.Now.ToString("HH:mm") + "</color></size>", 30, UI.Gold, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(title.rectTransform, 240, 0, 240, 0); title.raycastTarget = false;
            UI.Shadow(title, 2);

            // Talk, when a hero is near
            talkBtn = UI.Button(root, "Talk", () => { var n = Nearest(); if (n != null) Talk(n); }, BtnStyle.Gold, 28);
            UI.Place(talkBtn.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 40), new Vector2(300, 84));
            talkText = talkBtn.GetComponentInChildren<Text>();
            talkBtn.gameObject.SetActive(false);
            // Invite, beside it, when the hero near you has outings (owner, 24 Dec: invitations in the 2D city)
            inviteBtn = UI.Button(root, "Invite", () => { var n = Nearest(); if (n != null) ShowInvites(n); }, BtnStyle.Free, 28);
            UI.Place(inviteBtn.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-356, 40), new Vector2(200, 84));
            inviteBtn.gameObject.SetActive(false);

            Place(me); foreach (var a in heroes) Place(a);
            Follow(true);
        }

        // ---------- drawing ----------

        void DrawGround()
        {
            var art = Resources.Load<Texture2D>("Lodge2D/" + D.map);   // as a texture: it imports either way
            if (art != null)
            {
                var raw = UI.Node("Painting", map).gameObject.AddComponent<RawImage>();
                raw.texture = art; raw.raycastTarget = false;
                UI.Fill(raw.rectTransform);
                DrawExits();
                return;
            }
            if (D.id != "courtyard")
            {
                // a district Muse hasn't painted yet: plain paving, its buildings as blocks, its pools as water
                var g = UI.Image(map, Color.Lerp(UI.Sandstone, UI.Panel2, 0.35f), UI.White, "Paving");
                UI.Fill(g.rectTransform); g.raycastTarget = false;
                var w = UI.Image(map, Color.Lerp(UI.Sandstone, UI.Parchment, 0.2f), UI.White, "Walk");
                Box(w.rectTransform, D.walk); w.raycastTarget = false;
                foreach (var r in D.solids) Shape(r, UI.SandstoneDark, UI.RoundedSmall, "Building");
                foreach (var pl in D.pools) Shape(new Rect(pl.x - pl.z, pl.y - pl.z, pl.z * 2f, pl.z * 2f), UI.AetherDeep, UI.Circle, "Water");
                var note = UI.Text(map, D.name + "\n<size=26>(not painted yet)</size>", 40, new Color(UI.Ink.r, UI.Ink.g, UI.Ink.b, 0.35f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Box(note.rectTransform, R(D.walk.center.x - 10f, D.walk.center.y - 2f, D.walk.center.x + 10f, D.walk.center.y + 2f)); note.raycastTarget = false;
                DrawExits();
                return;
            }
            // a plain stand-in until the painting comes: paving, the palace front, the fountain, the beds and planters
            var ground = UI.Image(map, Color.Lerp(UI.Sandstone, UI.Panel2, 0.35f), UI.White, "Paving");
            UI.Fill(ground.rectTransform); ground.raycastTarget = false;
            var walk = UI.Image(map, Color.Lerp(UI.Sandstone, UI.Parchment, 0.25f), UI.White, "Walk");
            Box(walk.rectTransform, R(-3f, -24f, 3f, 21f)); walk.raycastTarget = false;
            var cross = UI.Image(map, Color.Lerp(UI.Sandstone, UI.Parchment, 0.25f), UI.White, "CrossWalk");
            Box(cross.rectTransform, R(-26f, -3f, 26f, 3f)); cross.raycastTarget = false;
            Shape(R(-26f, 21f, 26f, 22f), UI.SandstoneDark, UI.White, "PalaceFront");
            var palace = UI.Image(map, UI.Obsidian, UI.White, "Palace");
            Box(palace.rectTransform, R(-26f, 22f, 26f, 22f + 2f)); palace.raycastTarget = false;
            foreach (var pl in D.pools)
            {
                Shape(new Rect(pl.x - pl.z, pl.y - pl.z, pl.z * 2f, pl.z * 2f), UI.SandstoneDark, UI.Circle, "FountainRim");
                Shape(new Rect(pl.x - pl.z + 0.6f, pl.y - pl.z + 0.6f, pl.z * 2f - 1.2f, pl.z * 2f - 1.2f), UI.AetherDeep, UI.Circle, "FountainWater");
            }
            foreach (var r in D.solids) Shape(r, UI.Jade, UI.RoundedSmall, "Solid");
            DrawExits();
        }

        /// <summary>A sign at each way out: where it leads.</summary>
        void DrawExits()
        {
            foreach (var e in D.exits)
            {
                var t = UI.Text(map, e.label, 26, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Shadow(t, 3); t.raycastTarget = false;
                var c = e.zone.center;
                // set the sign a little inside the district, so it isn't cut off at the edge
                var inward = D.walk.center - c; inward = inward.sqrMagnitude > 0f ? inward.normalized : Vector2.zero;
                var at = c + inward * 2.6f;
                Box(t.rectTransform, R(at.x - 5f, at.y - 0.5f, at.x + 5f, at.y + 0.5f));
            }
        }

        void Shape(Rect r, Color c, Sprite s, string name)
        {
            var img = UI.Image(map, c, s, name);
            Box(img.rectTransform, r); img.raycastTarget = false;
        }

        void Box(RectTransform rt, Rect r)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = CityToMap(r.center);
            rt.sizeDelta = r.size * Ppm;
        }

        Vector2 CityToMap(Vector2 c) { return new Vector2((c.x - Bounds.center.x) * Ppm, (c.y - Bounds.center.y) * Ppm); }

        Vector2 ScreenToCity(Vector2 screen)
        {
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(map, screen, null, out local);
            return new Vector2(local.x / Ppm + Bounds.center.x, local.y / Ppm + Bounds.center.y);
        }

        Actor MakeActor(CharacterData c, Vector2 pos, bool faceLeft, bool player)
        {
            var a = new Actor { c = c, pos = pos, faceLeft = faceLeft, phase = UnityEngine.Random.value * 6f };
            a.rt = UI.Node(c != null ? c.id : "Weaver", actors);
            a.rt.anchorMin = a.rt.anchorMax = new Vector2(0.5f, 0.5f);
            a.rt.sizeDelta = Vector2.zero;
            // a soft shadow at his feet
            var sh = UI.Image(a.rt, new Color(0f, 0f, 0f, 0.28f), UI.Circle, "Shadow");
            sh.raycastTarget = false;
            UI.Place(sh.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0.9f * Ppm, 0.32f * Ppm));
            a.body = UI.Node("Body", a.rt);
            a.body.anchorMin = a.body.anchorMax = new Vector2(0.5f, 0.5f);
            var set = c != null ? ChibiSet.Load(c.id + "_chibi") : null;
            if (set != null && set.tex.ContainsKey("idle"))
            {
                var pose = set.poses["idle"];
                float scale = set.data.heightM * Ppm / Mathf.Max(1f, set.data.heightPx);
                var raw = UI.Node("Chibi", a.body).gameObject.AddComponent<RawImage>();
                raw.texture = set.tex["idle"]; raw.raycastTarget = !player;
                var rr = raw.rectTransform;
                rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f);
                float cv = set.data.canvas;
                rr.sizeDelta = new Vector2(cv, cv) * scale;
                rr.pivot = new Vector2(pose.anchor[0] / cv, 1f - pose.anchor[1] / cv);   // his feet on the spot
                rr.anchoredPosition = Vector2.zero;
                if (!player) UI.Click(raw, () => { walkTo = a; target = a.pos; }, false);
            }
            else
            {
                // no chibi yet: his portrait in a small round frame on a post
                var disc = UI.Image(a.body, Color.white, c != null ? c.GetPortrait(0) : null, "Portrait");
                disc.preserveAspect = true; disc.raycastTarget = !player;
                UI.Place(disc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1.2f * Ppm, 1.2f * Ppm));
                if (!player) UI.Click(disc, () => { walkTo = a; target = a.pos; }, false);
            }
            if (!player && c != null)
            {
                var nm = UI.Text(a.rt, c.ShortName, 20, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Shadow(nm, 2); nm.raycastTarget = false;
                UI.Place(nm.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -0.45f * Ppm), new Vector2(240, 28));
            }
            return a;
        }

        void Place(Actor a)
        {
            a.rt.anchoredPosition = CityToMap(a.pos);
            float flip = a.faceLeft ? -1f : 1f;
            // walking: a little hop with each step; standing: slow breathing
            float t = Time.unscaledTime + a.phase;
            float hop = a.walking ? Mathf.Abs(Mathf.Sin(a.walkT * 9f)) * 0.12f * Ppm : 0f;
            float breathe = a.walking ? 0f : Mathf.Sin(t * 2.1f) * 0.012f;
            float sq = a.walking ? 1f + Mathf.Sin(a.walkT * 18f) * 0.03f : 1f + breathe;
            a.body.localScale = new Vector3(flip / Mathf.Sqrt(sq), sq, 1f);
            a.body.anchoredPosition = new Vector2(0f, hop);
        }

        // ---------- moving ----------

        public override void Update()
        {
            if (me == null) return;
            float dt = Time.unscaledDeltaTime;
            if (inScene) { foreach (var a in heroes) Place(a); Place(me); return; }
            Vector2 dir = Vector2.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) dir.y += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) dir.y -= 1;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) dir.x -= 1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) dir.x += 1;
            if (dir.sqrMagnitude > 0f) { target = null; walkTo = null; dir = dir.normalized; }
            else if (target.HasValue)
            {
                var to = target.Value - me.pos;
                float stop = walkTo != null ? TalkReach * 0.7f : 0.08f;
                if (to.magnitude <= stop) { target = null; if (walkTo != null) { Talk(walkTo); walkTo = null; } }
                else dir = to.normalized;
            }
            me.walking = dir.sqrMagnitude > 0f;
            if (me.walking)
            {
                me.walkT += dt;
                if (Mathf.Abs(dir.x) > 0.15f) me.faceLeft = dir.x < 0f;
                var next = me.pos + dir * Speed * dt;
                // slide along walls: try both axes, then each alone
                if (Free(next)) me.pos = next;
                else if (Free(new Vector2(next.x, me.pos.y))) me.pos = new Vector2(next.x, me.pos.y);
                else if (Free(new Vector2(me.pos.x, next.y))) me.pos = new Vector2(me.pos.x, next.y);
                else { target = null; walkTo = null; }
            }
            Place(me);
            // walking into a way out takes you next door
            if (me.walking && !leaving)
                foreach (var e in D.exits)
                {
                    var z = e.zone; float m = Radius + 0.15f;
                    if (me.pos.x > z.xMin - m && me.pos.x < z.xMax + m && me.pos.y > z.yMin - m && me.pos.y < z.yMax + m)
                    {
                        leaving = true;
                        AudioManager.I.Sfx("click");
                        if (e.to == "@farm") GameRoot.I.Navigate(ScreenId.Farm);   // the chinampa farm you already have
                        else GameRoot.I.Navigate(ScreenId.Lodge2D, new Arrival { district = e.to, from = D.id });
                        return;
                    }
                }
            foreach (var a in heroes)
            {
                // heroes turn to look at you when you're close
                if ((a.pos - me.pos).magnitude < TalkReach * 1.4f) a.faceLeft = me.pos.x < a.pos.x;
                Place(a);
            }
            SortByDepth();
            Follow(false);

            var near = Nearest();
            talkBtn.gameObject.SetActive(near != null);
            if (near != null) talkText.text = "Talk to " + near.c.ShortName;
            inviteBtn.gameObject.SetActive(near != null && CanInvite(near));

            if (bubbleLeft > 0f)
            {
                bubbleLeft -= dt;
                if (bubbleOn != null)
                {
                    var p = (Vector2)view.InverseTransformPoint(bubbleOn.rt.position);
                    bubble.anchoredPosition = p + new Vector2(0, 2.1f * Ppm + 40f);
                }
                if (bubbleLeft <= 0f) bubble.gameObject.SetActive(false);
            }
        }

        bool Free(Vector2 p)
        {
            var w = D.walk;
            if (p.x - Radius < w.xMin || p.x + Radius > w.xMax || p.y - Radius < w.yMin || p.y + Radius > w.yMax) return false;
            foreach (var pl in D.pools) if ((p - new Vector2(pl.x, pl.y)).magnitude < pl.z + Radius) return false;
            foreach (var s in D.solids)
                if (p.x + Radius > s.xMin && p.x - Radius < s.xMax && p.y + Radius > s.yMin && p.y - Radius < s.yMax) return false;
            foreach (var a in heroes) if ((a.pos - p).sqrMagnitude < (Radius * 2f) * (Radius * 2f)) return false;
            return true;
        }

        /// <summary>Nearer the bottom of the screen draws in front.</summary>
        void SortByDepth()
        {
            var all = new List<Actor>(heroes) { me };
            all.Sort((x, y) => y.pos.y.CompareTo(x.pos.y));
            for (int i = 0; i < all.Count; i++) all[i].rt.SetSiblingIndex(i);
        }

        /// <summary>The map slides so you stay in the middle, without showing past the courtyard's edges.</summary>
        void Follow(bool snap)
        {
            var want = -CityToMap(me.pos);
            var vs = view.rect.size; var ms = map.sizeDelta;
            float hx = Mathf.Max(0f, (ms.x - vs.x) * 0.5f), hy = Mathf.Max(0f, (ms.y - vs.y) * 0.5f);
            want = new Vector2(Mathf.Clamp(want.x, -hx, hx), Mathf.Clamp(want.y, -hy, hy));
            map.anchoredPosition = snap ? want : Vector2.Lerp(map.anchoredPosition, want, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 8f));
        }

        Actor Nearest()
        {
            Actor best = null; float bd = TalkReach;
            foreach (var a in heroes) { float d = (a.pos - me.pos).magnitude; if (d < bd) { bd = d; best = a; } }
            return best;
        }

        // ---------- talking ----------

        void Talk(Actor a)
        {
            if (a == null || a.c == null) return;
            a.faceLeft = me.pos.x < a.pos.x;
            me.faceLeft = a.pos.x < me.pos.x;
            string line;
            var lines = a.c.tapLines;
            if (a.line < 0 || lines == null || lines.Count == 0) { line = Game.DB.Greeting(a.c, DateTime.Now.Hour); a.line = 0; }
            else { line = lines[a.line % lines.Count]; a.line++; }
            bubbleText.text = "<b>" + a.c.ShortName + "</b>\n" + line;
            bubble.gameObject.SetActive(true);
            bubble.SetAsLastSibling();
            bubbleOn = a; bubbleLeft = 4f;
            AudioManager.I.Sfx("blip");
        }

        // ---------- invitations: the outings and scenes (the 3D city's rules), played over the 2D city by HearthScene ----------

        readonly Dictionary<string, List<LodgeCityScreen.InviteOption>> inviteCache = new Dictionary<string, List<LodgeCityScreen.InviteOption>>();

        List<LodgeCityScreen.InviteOption> Options(Actor a)
        {
            List<LodgeCityScreen.InviteOption> l;
            if (!inviteCache.TryGetValue(a.c.id, out l)) inviteCache[a.c.id] = l = LodgeCityScreen.InviteOptions(a.c.id);
            return l;
        }

        bool CanInvite(Actor a) { return a != null && a.c != null && Options(a).Count > 0; }

        void ShowInvites(Actor a)
        {
            HearthScene.ShowInvites(a.c, Options(a), o => GameRoot.I.StartCoroutine(PlayInvite(a, o)));
        }

        HearthScene player;

        /// <summary>The outing's scene over the city (HearthScene, the Hearth's own player), then back to walking.</summary>
        IEnumerator PlayInvite(Actor a, LodgeCityScreen.InviteOption o)
        {
            if (LodgeCityScreen.InviteSpentToday || inScene) yield break;
            inScene = true; target = null; walkTo = null;
            talkBtn.gameObject.SetActive(false); inviteBtn.gameObject.SetActive(false); bubble.gameObject.SetActive(false);
            if (player == null) player = new HearthScene(root);
            yield return player.Play(a.c, o);
            inviteCache.Clear();
            inScene = false;
        }

        /// <summary>A place's backdrop file name (HearthScene.PlaceKey).</summary>
        public static string PlaceKey(string place) { return HearthScene.PlaceKey(place); }

        public override void OnKey(KeyCode k)
        {
            if (inScene) { if ((k == KeyCode.Space || k == KeyCode.Return || k == KeyCode.E) && player != null) player.Advance(); return; }
            if (k == KeyCode.Escape) GameRoot.I.Navigate(ScreenId.Interact);   // back to the Hearth
            else if (k == KeyCode.E || k == KeyCode.Space || k == KeyCode.Return) { var n = Nearest(); if (n != null) Talk(n); }
        }

        /// <summary>Tap or hold on the map to walk there.</summary>
        class TouchPad : MonoBehaviour, IPointerDownHandler, IDragHandler
        {
            public Action<Vector2> onPoint;
            public void OnPointerDown(PointerEventData e) { if (onPoint != null) onPoint(e.position); }
            public void OnDrag(PointerEventData e) { if (onPoint != null) onPoint(e.position); }
        }
    }
}
