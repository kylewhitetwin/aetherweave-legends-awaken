using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The schoolyard (1-7, 1-8), finished 1 Jan to the market's standard: a lesson out of doors, pupils at their benches with a teacher and a painted
    /// counting board; the thatched schoolroom with its murals and shelves of folded books; the children's own vegetable beds; a ball-game ring;
    /// toys, drums and satchels left where they fell; bunting; the school's two-storey wing and the street over the wall.
    /// </summary>
    public partial class FreshStage
    {
        void School(Transform root, int quality)
        {
            OpenAir(root, quality, 42f, 64f, new Color(0.84f, 0.87f, 0.88f)); FogStart = 48f; FogEnd = 210f; distance = 0.36f; sheetTint = new Color(1f, 0.98f, 0.94f); glowing = Dark ? 0.4f : 0f;
            var wall = Aged("plaster_wall", new Color(1.02f, 1.08f, 1.14f), 0.9f); var red = Aged("roof_red", new Color(0.90f, 0.90f, 0.92f), 0.6f); var thatch = Aged("farm_thatch", new Color(0.96f, 0.84f, 0.66f), 1f, 0.3f, 0.1f); var fret = Aged("fret_trim", new Color(1f, 0.98f, 0.94f), 0.4f, 0.4f, 0.1f); var block = Aged("stone_block_wall", new Color(0.94f, 0.90f, 0.82f)); var wood = Aged("wood_planks", new Color(0.86f, 0.70f, 0.56f), 0.8f, 0.6f, 0.1f);
            var floor = GroundMat(CityTex.Load("plaza_stone"), CityTex.LoadNormal("plaza_stone"), CityTex.Load("farm_grass"), new Color(1.95f, 2.04f, 3.15f), 1.7f, new Color(0.66f, 0.72f, 0.40f), new Vector4(0.30f, 0f, 1f, 0f), overhead); k.flat.Add(floor); k.flat.Add(fret); if (Few) k.flat.Add(red);
            // what stands on the yard darkens it
            Darken(-2.2f, 7.6f, 6.5f, 1.3f, 0.5f); Darken(-10.6f, 7.4f, 4.6f, 1.6f, 0.45f); Darken(11.8f, 8.4f, 2.6f, 1.2f, 0.5f); Darken(6.2f, 7.3f, 2.6f, 1f, 0.42f); Darken(-15f, 6.4f, 1.6f, 1.2f, 0.5f); Darken(17f, 5.4f, 1.6f, 1.2f, 0.5f); Darken(-3f, 10.6f, 13f, 1.4f, 0.55f);
            System.Func<float, float, Color> paint = (s, d) => { float edge = 0.60f * Ramp(d, 5.4f, 8f) + 0.75f * Ramp(Mathf.Abs(s - 1f), 9.4f, 14f) + 0.65f * Ramp(-d, 4.4f, 7.5f), grown = Mathf.Clamp01(0.02f + edge + 0.9f * Wob(s, d, 0.28f, 8f) + 0.5f * Wob(s, d, 0.9f, 3f)); return new Color(FloorLight(s, d, 0.62f) * Dappled(s, d, 0.25f + 0.55f * Ramp(-s, 0f, 9f) + 0.45f * Ramp(s, 7f, 13f)) * 0.94f, grown, 0f, 1f); };
            PaintedFloor(k[floor], -26f, 28f, -13f, 19f, Few ? 1f : 0.62f, 3.2f, paint); PaintedFloor(k[floor], -90f, -26f, -13f, 19f, 16f, 3.2f, (s, d) => new Color(0.6f, 0.9f, 0f, 1f)); PaintedFloor(k[floor], 28f, 92f, -13f, 19f, 16f, 3.2f, (s, d) => new Color(0.6f, 0.9f, 0f, 1f)); PaintedFloor(k[floor], -90f, 92f, 19f, 75f, 18f, 3.2f, (s, d) => new Color(0.72f, 0.35f, 0f, 1f));
            LeafShadows(root, new[,] { { -9.4f, 3.4f, 7.5f, 0f, 0.4f }, { -12.0f, -1.2f, 7.5f, 0f, 2.1f }, { -5.4f, 5.4f, 5.0f, 0f, 1.1f }, { 10.6f, 4.4f, 6.5f, 0f, 2.6f }, { 13.8f, -0.4f, 7.0f, 0f, 1.4f }, { -6.6f, -4.6f, 5.0f, 0f, 0.9f } }, 0.34f);
            Drawings(); Litter(k, -12f, 14f, -7f, 7f, Few ? 40 : 110, 5, new Color(0.62f, 0.66f, 0.24f), new Color(0.86f, 0.66f, 0.26f), new Color(0.74f, 0.40f, 0.20f), new Color(0.95f, 0.52f, 0.60f));

            // ---- the lesson ground: empty benches, some knocked over by the beasts that got in (1-7: no child has come in days)
            float[,] desks = { { -5.6f, 7.5f }, { -3.0f, 7.3f }, { -0.4f, 7.5f }, { -4.4f, 9.1f }, { -1.7f, 9.0f } }; for (int i = 4; i >= 0; i--) { float s = desks[i, 0], d = desks[i, 1]; if (i == 2) { Ashlar(k[wood], s, 0.05f, d, 2.0f, 0.12f, 0.5f, 1.2f, Color.white, 24f); Ashlar(k[wood], s + 0.9f, 0.05f, d - 0.2f, 0.12f, 0.7f, 0.12f, 1f, Color.white, 40f); continue; } Put(k, Yard.Bench, s, -0.03f, d, 1.75f, i % 2 == 1, 1f, 1.32f); }
            // the fence they came through
            for (int i = 0; i < 6; i++) { float s = 15.6f + i * 1.3f, d = 4.9f - i * 1.5f; if (i == 2) continue; Fence(s, d, 1.3f, 0.95f, i + 50); } for (int i = 0; i < 4; i++) Beam(S, At(17.2f + 0.5f * i, 0.06f, 2.2f - 0.3f * i), At(18.4f + 0.3f * i, 0.16f, 1.2f + 0.5f * i), 0.05f, 0.05f, 5, Shaded(Timber, 1f, 0.9f), Shaded(Timber, 1.1f, 1f));
            Ashlar(k[wood], 2.25f, 0f, 9.0f, 0.12f, 2.9f, 0.12f, 1f, Color.white); Ashlar(k[wood], 4.35f, 0f, 9.0f, 0.12f, 2.9f, 0.12f, 1f, Color.white); Put(k, Yard.Numbers, 3.3f, 0.75f, 8.9f, 2.15f, false, 1.02f);

            // ---- things left about: toys, drums, a hopping game's pebbles, a heap of satchels, a ball
            Put(k, Yard.Toys, 4.9f, 0f, 7.0f, 1.35f); Put(k, Yard.Music, 7.3f, 0f, 7.5f, 1.55f, true); Drum(S, At(8.7f, 0f, 7.9f), 1.05f, Few ? 8 : 12, new Color(0.62f, 0.34f, 0.19f), Gay[1]); Drum(S, At(9.5f, 0f, 7.5f), 0.8f, Few ? 8 : 12, new Color(0.54f, 0.28f, 0.16f), Gay[2]); Ball(S, At(10.2f, 0.24f, 6.6f), 0.24f, 8, new Color(0.30f, 0.20f, 0.17f)); Ball(S, At(-7.5f, 0.2f, 6.3f), 0.2f, 8, new Color(0.86f, 0.34f, 0.22f)); Basket(S, At(5.9f, 0f, 6.5f), 0.36f, Few ? 7 : 9, 3, new Color(0.96f, 0.58f, 0.18f)); Put(k, Goods.Crates, -12.9f, 0f, 3.9f, 1.3f); Put(k, Yard.Gear, -14.2f, 0f, 4.8f, 1.9f); Put(k, Yard.Toys, 13.7f, 0f, 3.1f, 1.25f, true); Put(k, Goods.Blankets, 15.2f, 0f, 4.2f, 1.3f);

            // ---- the ball ring, with nobody at it
            Ashlar(k[block], 12.1f, 0f, 9.6f, 3.4f, 1.0f, 1.0f, 2.4f, Color.white); Ashlar(k[red], 12.1f, 1.0f, 9.6f, 3.6f, 0.16f, 1.1f, 2f, Color.white); Put(k, Yard.Hoop, 12.1f, 0.9f, 9.0f, 3.5f);

            // ---- the children's beds: dark earth behind a wattle edge, the farm's own crops in rows
            var soil = Aged("farm_soil", new Color(0.70f, 0.60f, 0.52f), 1f, 0.2f, 0f); var wattle = Aged("farm_wattle", new Color(1f, 0.90f, 0.78f), 1f, 0.4f, 0.1f);
            for (int r = 1; r >= 0; r--) { float d = 7.1f + r * 1.9f, s0 = -15.2f, s1 = -7.6f; Ashlar(k[soil], (s0 + s1) * 0.5f, 0f, d + 0.6f, s1 - s0, 0.34f, 1.3f, 2f, Color.white); Ashlar(k[wattle], (s0 + s1) * 0.5f, 0f, d - 0.06f, s1 - s0 + 0.2f, 0.42f, 0.1f, 1.4f, Color.white); var row = r == 1 ? new[] { OwnCrop.Maize, OwnCrop.Beans, OwnCrop.Amaranth, OwnCrop.Maize } : new[] { OwnCrop.Squash, OwnCrop.Chilli, OwnCrop.Marigold, OwnCrop.Squash, OwnCrop.Chilli }; int n = row.Length * 2; for (int i = 0; i < n; i++) Put(k, row[i / 2], Mathf.Lerp(s0 + 0.5f, s1 - 0.5f, i / (n - 1f)), 0.28f, d + 0.5f + 0.2f * (i % 2), (r == 1 ? 2.1f : 1.2f) * (0.9f + 0.2f * Hash(i + r)), i % 2 == 0); }
            Put(k, OwnCrop.SeedBag, -8.3f, 0f, 6.5f, 0.85f); Jar(S, At(-9.3f, 0f, 6.5f), 0.7f, Few ? 7 : 10, Clay, Gay[1]);

            // ---- the schoolroom: murals and shelves under a thatched porch on a raised floor
            const float L = -13.5f, R = 5.6f, Z = 13.4f, T = 0.5f; float mid = (L + R) * 0.5f, len = R - L; Ashlar(k[block], mid, 0f, Z - 0.6f, len + 0.8f, T, 5.2f, 2.6f, Color.white); Ashlar(k[red], mid, T - 0.09f, Z - 3.23f, len + 0.84f, 0.1f, 0.06f, 2f, Color.white); Ashlar(k[block], mid, 0f, Z - 3.5f, len * 0.4f, 0.25f, 0.6f, 2.6f, Color.white);
            Ashlar(k[wall], mid, T, Z + 1.5f, len, 3.3f, 3f, 3f, new Color(0.92f, 0.82f, 0.68f, 0.62f), new Color(0.98f, 0.91f, 0.78f, 0.9f)); Ashlar(k[red], mid, T, Z + 1.5f, len + 0.04f, 0.62f, 3.06f, 2f, new Color(0.9f, 0.9f, 0.9f, 0.7f)); Ashlar(k[fret], mid, T + 2.62f, Z + 1.5f, len + 0.04f, 0.34f, 3.06f, 1.4f, new Color(1f, 1f, 1f, 0.8f));
            var order = new[] { 2, 0, 3, 1, 2, 3, 0 }; for (int i = 0; i < 7; i++)
            {
                float s = L + 1.5f + i * (len - 3f) / 6f; if (order[i] == 3) { Ashlar(k[wood], s, T, Z - 0.05f, 1.75f, 2.45f, 0.14f, 1.4f, Color.white); Ashlar(k[solid], s, T, Z - 0.13f, 1.35f, 2.2f, 0.06f, 1f, new Color(0.22f, 0.13f, 0.09f, 0.6f)); Stander(k, i == 2 ? Who.CoatiWoman : Who.RabbitMan, s, T, Z - 0.3f, 2.2f, i == 2, 0.72f); }
                else Put(k, order[i] == 0 ? Yard.History : order[i] == 1 ? Yard.Numbers : Yard.Codices, s, T + (order[i] == 2 ? 0f : 0.55f), Z - 0.14f, order[i] == 2 ? 2.5f : 2.05f, false, 0.84f);
                if (i < 6) Put(k, Yard.Satchels, s + (len - 3f) / 12f, T + 1.25f, Z - 0.2f, 1.25f, false, 0.82f, 0.82f);
            }
            for (int i = 0; i < 8; i++) { float s = L - 0.2f + i * (len + 0.4f) / 7f; var a = At(s, T, Z - 2.7f); Beam(S, a, a + Vector3.up * 3.0f, 0.15f, 0.12f, Few ? 6 : 8, new Color(0.56f, 0.24f, 0.17f, 0.6f), new Color(0.72f, 0.32f, 0.21f, 0.95f)); Ashlar(S, s, T, Z - 2.7f, 0.5f, 0.2f, 0.5f, 1f, Shaded(Rock, 1.2f, 0.9f)); foreach (float e in new[] { -1f, 1f }) Beam(S, a + Vector3.up * 2.35f, a + Vector3.up * 3.0f + StageDraw.Right * (e * 0.62f), 0.06f, 0.06f, 4, Shaded(Timber, 1f, 0.8f), Shaded(Timber, 1f, 0.8f)); if (i < 7) { float q = s + (len + 0.4f) / 14f; if (i % 3 == 0) Put(k, Goods.Flowers, q, T, Z - 2.5f, 0.95f); else if (i % 3 == 1) Put(k, Goods.Pots, q, T, Z - 2.4f, 1.0f); else Put(k, i == 2 ? PlantArt.Dahlia : PlantArt.Cosmos, q, T, Z - 2.5f, 1.0f); } }
            { var kids = new[] { Who.SquirrelGirl, Who.FawnBoy, Who.OpossumGirl, Who.XoloBoy, Who.RabbitGirl, Who.SquirrelBoy, Who.FawnGirl, Who.OpossumBoy, Who.XoloGirl, Who.RabbitBoy, Who.SquirrelBoy, Who.OpossumGirl }; for (int i = 0; i < 12; i++) Stander(k, kids[i], L + 2.1f + i * 1.45f, T, Z - 2.0f + 0.5f * (i % 2), 2.15f, i % 2 == 1, 0.88f); }      // 1-8: the twelve of them, safe on the porch
            Ashlar(k[wood], mid, T + 2.95f, Z - 2.7f, len + 1.2f, 0.2f, 0.22f, 1.5f, Color.white);
            for (int i = 0; i < 4; i++) { float d = Z - 2.9f + i * 1.25f, y = T + 2.80f + i * 0.36f; Ashlar(k[thatch], mid, y, d, len + 2f - i * 0.25f, 0.30f, 1.7f, 2.1f, new Color(0.62f, 0.56f, 0.48f, 0.5f), new Color(0.90f + 0.04f * (i % 2), 0.86f, 0.76f, 0.80f + 0.06f * i), 0f, -16f); } Fringe(mid, len + 2f, T + 2.76f, Z - 3.74f);
            Put(k, Yard.Crown, L - 1.8f, 2.0f, Z + 3.5f, 5.0f, false, 0.86f); Bunting(k, At(L - 0.6f, T + 3.1f, Z - 3.9f), At(R + 6.4f, 4.5f, 11.3f), 0.55f, Few ? 16 : 30, 0.42f, 1);

            // ---- the two-storey wing: painted bands, cloth in the doorways, an upper gallery with people leaning on it
            Wing(wall, red, fret, block, wood, 6.4f, 17.6f, 14.2f);

            // ---- trees at both ends, flower banks under everything, the yard's wall, the street and the city beyond
            ShadeTree(k, -17.2f, 6.8f, 7.6f, 6.4f, 3); ShadeTree(k, 19.4f, 7.8f, 7.8f, 6.4f, 8); for (int i = 0; i < (Few ? 10 : 22); i++) { float s = i % 2 == 0 ? Roll(-15f, -10.8f) : Roll(12.8f, 16f); Tuft(G, At(s, 0f, Roll(-6.5f, 4.5f)), Roll(0.25f, 0.5f), 0.22f, 7, i, GreenLow, new Color(0.56f, 0.70f, 0.30f)); } Jar(S, At(-13.4f, 0f, -1.6f), 1.0f, Few ? 8 : 12, Clay, Gay[2]); Put(k, PlantArt.Dahlia, -14.4f, 0f, -0.8f, 1.5f); Basket(S, At(14.2f, 0f, -1.9f), 0.55f, Few ? 7 : 10, 5, new Color(0.95f, 0.55f, 0.16f)); Put(k, PlantArt.Cosmos, 15.4f, 0f, -1.0f, 1.5f); Put(k, Yard.Satchels, 16.4f, 0.1f, 1.8f, 1.5f);
            Banked(-22f, -15.6f, 5.2f, 10f, 3, 1.5f, (s, d, z, i, l) => { if (i % 3 == 0) Put(k, Yard.Bush, s, -0.1f, d, 1.9f * z, i % 2 == 0, l, 1.3f); else Put(k, i % 2 == 0 ? PlantArt.Sunflower : PlantArt.Cosmos, s, 0f, d, (i % 2 == 0 ? 2.3f : 1.4f) * z, false, l); });
            Banked(15.6f, 24f, 5.6f, 10.5f, 3, 1.5f, (s, d, z, i, l) => { if (i % 3 == 0) Put(k, Yard.Bush, s, -0.1f, d, 2.0f * z, i % 2 == 0, l, 1.3f); else Put(k, i % 2 == 0 ? PlantArt.Dahlia : PlantArt.Amaranth, s, 0f, d, 1.6f * z, false, l); });
            Banked(9.4f, 15.6f, 10.9f, 11.6f, 1, 1.1f, (s, d, z, i, l) => Put(k, i % 2 == 0 ? PlantArt.Marigold : PlantArt.Cosmos, s, 0f, d, 0.95f * z, i % 3 == 0, l));
            foreach (int e in new[] { -1, 1 }) { float s = e < 0 ? -27f : 29f; Ashlar(k[wall], s, 0f, 13.5f, 20f, 2.1f, 0.7f, 3f, new Color(1f, 0.86f, 0.70f, 0.95f)); Ashlar(k[red], s, 2.1f, 13.5f, 20.2f, 0.2f, 0.9f, 2f, Color.white); Ashlar(k[fret], s, 1.5f, 13.13f, 20f, 0.36f, 0.04f, 1.4f, Color.white); }
            TreeLine(k, -34f, 38f, 17.6f, 5.0f, 4.2f, 5, 0.86f); TownRow(k, wall, red, -36f, 40f, 24f, 0f, 4.4f, 6.4f, 3, 0.96f); TownRow(k, wall, red, -44f, 50f, 33f, 0f, 6.0f, 9.5f, 31, 0.94f);
            for (int i = 0; i < 7; i++) Ashlar(k[block], 9f, i * 1.5f, 62f + i, 27f - i * 3.3f, 1.55f, 16f, 5f, new Color(0.86f, 0.78f, 0.68f, 0.72f), new Color(1.06f, 0.98f, 0.86f, 1f)); Ashlar(k[red], 9f, 10.5f, 69f, 5f, 2.6f, 5f, 3f, Color.white); SkyPanel(root, Color.white);

            // ---- close to us: the flower beds the picture looks over
            NearBeds(); SunGlow(root, -17f, 7f, 20f, 15f, 0.30f); Sunbeams(root, new[,] { { -12.5f, 8f, 2.2f }, { -7.5f, 10f, 2.6f }, { 15.5f, 8.5f, 2.2f } }, 0.16f);
            wings = Few ? null : MakeWings(root, new[,] { { -11f, 6.6f }, { -8f, 7f }, { 6f, 7f }, { 15f, 6f } }, 1.3f, 0.26f, new[] { new Color(1f, 0.7f, 0.2f), new Color(0.3f, 0.7f, 1f) });
        }

        void Fringe(float mid, float len, float y, float d) { int n = Mathf.RoundToInt(len * (Few ? 1.4f : 2.6f)); for (int i = 0; i < n; i++) Blade(G, At(mid + len * ((i + Hash(i)) / n - 0.5f), y, d), new Vector3(Hash(i * 2f) - 0.5f, -1f, -0.25f), Vector3.zero, 0.30f + 0.2f * Hash(i * 3f), 0.12f, SwordShape, 1, -StageDraw.Away, 0f, t => Lit01(new Color(0.78f, 0.60f, 0.32f), 0.9f)); }

        /// <summary>The school's other half: a ground floor of doors and painted walls, a gallery above behind a low wall, pots and washing on the roof.</summary>
        void Wing(Material wall, Material red, Material fret, Material block, Material wood, float s0, float s1, float Z)
        {
            float mid = (s0 + s1) * 0.5f, w = s1 - s0; var blue = new Color(0.56f, 0.86f, 0.90f, 0.95f); Ashlar(k[wall], mid, 0f, Z + 1.6f, w, 2.7f, 3.2f, 3f, new Color(0.96f, 0.74f, 0.58f, 0.66f), new Color(1.02f, 0.82f, 0.66f, 1f)); Ashlar(k[block], mid, 0f, Z + 1.6f, w + 0.1f, 0.55f, 3.3f, 2.4f, new Color(0.9f, 0.9f, 0.9f, 0.75f)); Ashlar(k[fret], mid, 2.24f, Z + 1.6f, w + 0.05f, 0.4f, 3.26f, 1.4f, Color.white);
            Ashlar(k[red], mid, 2.68f, Z + 0.6f, w + 0.5f, 0.2f, 3.4f, 2f, Color.white); Ashlar(k[wall], mid + 0.4f, 2.88f, Z + 2.6f, w - 0.8f, 2.5f, 3f, 3f, Shaded(blue, 0.92f, 0.66f), blue); Ashlar(k[red], mid + 0.4f, 5.3f, Z + 2.5f, w - 0.4f, 0.22f, 3.4f, 2f, Color.white);
            for (int i = 0; i < 5; i++) { float s = s0 + 1.2f + i * (w - 2.4f) / 4f; bool door = i == 1 || i == 3; Ashlar(k[wood], s, door ? 0f : 0.95f, Z - 0.03f, door ? 1.5f : 1.3f, door ? 2.05f : 1.15f, 0.1f, 1.3f, Color.white); Ashlar(S, s, door ? 0f : 1.05f, Z - 0.1f, door ? 1.15f : 0.95f, door ? 1.85f : 0.95f, 0.06f, 1f, new Color(0.22f, 0.14f, 0.11f, 0.7f)); { var cl = i % 2 == 0 ? new Color(0.14f, 0.50f, 0.52f, 1f) : Shaded(Gay[0], 1f, 1f); float cw = door ? 0.72f : 0.44f, x = s - (door ? 0.21f : 0.25f); Ashlar(S, x, door ? 0.06f : 1.08f, Z - 0.15f, cw, door ? 1.76f : 0.90f, 0.05f, 1f, cl * 0.82f, cl); Ashlar(S, x, door ? 0.40f : 1.24f, Z - 0.17f, cw, 0.10f, 0.04f, 1f, Shaded(Cream, 1f, 1f)); } if (door) Ashlar(S, s, 2.1f, Z - 0.7f, 2.0f, 0.07f, 1.4f, 1f, Shaded(Gay[i == 1 ? 0 : 2], 1f, 1f), Shaded(Gay[i == 1 ? 0 : 2], 1f, 1f), 0f, 18f); if (i % 2 == 0) { Ashlar(k[wood], s, 3.3f, Z + 1.05f, 1.1f, 1.25f, 0.1f, 1.2f, Color.white); Ashlar(S, s, 3.4f, Z + 0.98f, 0.8f, 1.05f, 0.06f, 1f, new Color(0.20f, 0.14f, 0.12f, 0.7f)); } else Put(k, i == 1 ? HighArt.Blankets : HighArt.Shrine, s, i == 1 ? 3.0f : 2.9f, Z + 0.9f, 1.8f, false, 0.94f, i == 1 ? 1.2f : 1f); }
            Ashlar(k[wall], mid, 2.88f, Z - 0.95f, w + 0.4f, 0.56f, 0.2f, 3f, Shaded(blue, 0.9f, 0.75f), blue); Ashlar(k[red], mid, 3.44f, Z - 0.95f, w + 0.5f, 0.12f, 0.3f, 2f, Color.white); for (int i = 0; i < 9; i++) Ashlar(S, s0 + 0.6f + i * (w - 1.2f) / 8f, 3.04f, Z - 1.07f, 0.24f, 0.24f, 0.04f, 1f, Shaded(i % 2 == 0 ? Gay[0] : Gay[1], 1f, 1f)); Stander(k, Who.KinkajouWoman, s0 + 2.5f, 2.88f, Z - 0.3f, 1.9f); Stander(k, Who.Nobleman, s0 + 3.7f, 2.88f, Z - 0.2f, 2.0f, true); Stander(k, Who.SquirrelBoy, s1 - 2.4f, 2.88f, Z - 0.3f, 2.1f);
            for (int i = 0; i < 6; i++) Put(k, i % 3 == 0 ? Goods.Flowers : i % 3 == 1 ? Goods.Pots : Goods.Flowers, s0 + 0.9f + i * (w - 1.8f) / 5f, i < 3 ? 2.88f : 5.5f, i < 3 ? Z - 0.6f : Z + 1.3f, 0.75f, i % 2 == 0); Bunting(k, At(s0, 5.1f, Z + 0.6f), At(s1 + 3f, 4.2f, Z - 2f), 0.4f, Few ? 12 : 20, 0.4f, 3);
        }

        /// <summary>Coloured chalk: a sun's face, hopping squares, a serpent, a stepped house and birds.</summary>
        void Drawings()
        {
            var m = Aged("plaza_stone", new Color(1.95f, 2.72f, 5.5f), 1f, 0f, 0f); k.flat.Add(m); var b = k[m]; const float Y = 0.012f; Color white = new Color(1.06f, 1.02f, 0.94f, 0.92f), rose = new Color(1.05f, 0.50f, 0.40f, 0.92f), sky = new Color(0.42f, 0.80f, 0.92f, 0.92f), gold = new Color(1.15f, 0.82f, 0.34f, 0.92f);
            System.Action<Color, float, float, float[]> line = (c, s0, d0, p) => { for (int i = 0; i + 3 < p.Length; i += 2) { Vector2 a = new Vector2(s0 + p[i], d0 + p[i + 1]), e = new Vector2(s0 + p[i + 2], d0 + p[i + 3]), n = (e - a).normalized * 0.095f, r = new Vector2(-n.y, n.x); a -= n * 0.6f; e += n * 0.6f; int q = b.Count; b.Quad(At(a.x - r.x, Y, a.y - r.y), At(a.x + r.x, Y, a.y + r.y), At(e.x + r.x, Y, e.y + r.y), At(e.x - r.x, Y, e.y - r.y), a / 1.3f, (a + r) / 1.3f, e / 1.3f, (e + r) / 1.3f); for (; q < b.Count; q++) { b.col[q] = c; b.n[q] = Vector3.up; } } };
            System.Func<float, float, float, int, float[]> arc = (r, a0, a1, n) => { var p = new float[(n + 1) * 2]; for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(a0, a1, i / (float)n); p[i * 2] = Mathf.Sin(a) * r; p[i * 2 + 1] = Mathf.Cos(a) * r; } return p; };
            line(gold, 0.6f, -0.6f, arc(1.25f, 0f, 6.2832f, 26)); for (int i = 0; i < 12; i++) { float a = i * 0.5236f, r = i % 2 == 0 ? 2.1f : 1.8f; line(i % 2 == 0 ? gold : rose, 0.6f, -0.6f, new[] { Mathf.Sin(a) * 1.42f, Mathf.Cos(a) * 1.42f, Mathf.Sin(a) * r, Mathf.Cos(a) * r }); } line(rose, 0.6f, -0.75f, arc(0.62f, 1.9f, 4.38f, 8)); foreach (float e in new[] { -0.45f, 0.45f }) line(sky, 0.6f + e, -0.25f, arc(0.14f, 0f, 6.2832f, 8));
            for (int i = 0; i < 7; i++) for (int j = 0; j < (i % 3 == 2 ? 2 : 1); j++) { float s = 6.6f + i * 0.86f, d = -3.6f + 0.12f * i + (i % 3 == 2 ? (j - 0.5f) * 0.86f : 0f); line(i % 2 == 0 ? white : sky, s, d, new[] { -0.40f, -0.40f, -0.40f, 0.40f, 0.40f, 0.40f, 0.40f, -0.40f, -0.40f, -0.40f }); }
            var snake = new float[40]; for (int i = 0; i < 20; i++) { snake[i * 2] = i * 0.3f; snake[i * 2 + 1] = 0.34f * Mathf.Sin(i * 0.95f); } line(sky, -9.4f, -3.8f, snake); line(gold, -9.55f, -3.8f, arc(0.2f, 0f, 6.2832f, 8)); line(rose, 8.8f, 3.0f, new[] { -1.2f, 0f, -1.2f, 0.4f, -0.8f, 0.4f, -0.8f, 0.8f, -0.4f, 0.8f, -0.4f, 1.2f, 0.4f, 1.2f, 0.4f, 0.8f, 0.8f, 0.8f, 0.8f, 0.4f, 1.2f, 0.4f, 1.2f, 0f, -1.2f, 0f }); line(white, -7.8f, 3.4f, new[] { -0.8f, 0.4f, -0.25f, 0.05f, 0f, 0.4f, 0.25f, 0.05f, 0.8f, 0.4f }); line(white, -6.0f, 4.2f, new[] { -0.6f, 0.35f, -0.2f, 0.05f, 0f, 0.35f, 0.2f, 0.05f, 0.6f, 0.35f });
        }

        /// <summary>The bottom corners: pots and garden flowers close to the camera.</summary>
        void NearBeds()
        {
            Banked(-13.5f, -7.4f, -8.0f, -5.6f, 2, 1.0f, (s, d, z, i, l) => { float h = Mathf.Min(1.15f * z, (-3.6f - d) * 0.5f); if (h > 0.35f) Put(k, i % 3 == 0 ? PlantArt.Marigold : i % 3 == 1 ? PlantArt.Cosmos : PlantArt.Dahlia, s, 0f, d, h, i % 2 == 0, 0.8f, 1.2f); });
            Banked(7.6f, 14.5f, -8.0f, -5.6f, 2, 1.0f, (s, d, z, i, l) => { float h = Mathf.Min(1.15f * z, (-3.6f - d) * 0.5f); if (h > 0.35f) Put(k, i % 3 == 0 ? PlantArt.Cosmos : i % 3 == 1 ? PlantArt.Dahlia : PlantArt.Marigold, s, 0f, d, h, i % 2 == 0, 0.8f, 1.2f); });
        }
    }
}
