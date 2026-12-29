using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>
    /// The Chinampa Fields' world (owner, 23 Dec: real materials, living chinampas, better crops, life and light; the look
    /// of 29 Dec is in FarmWorld.cs). Ten plots on the lake with crops as painted plants (FarmArt), lily pads, reeds and
    /// egrets between them, and the painted lake and city behind. The light follows the clock (dawn, day, dusk, night) with
    /// butterflies by day, fireflies and the glowing Metzxochitl at night, mist at dawn, fish rings in the canals and a
    /// sparkle over every ready plot. Fewer extras on Low graphics or battery saver.
    /// New World things only (Kyle, 29 Dec): pine torches, gourds, clay, reed and cane; no paper lanterns, metal or clover.
    /// </summary>
    public partial class FarmScreen
    {
        enum Tod { Dawn, Day, Dusk, Night }
        Tod tod;
        Color shade = Color.white;   // unlit pictures (plants, workers, birds) take the light by hand
        int quality;
        Material mWater; Vector2 waterDrift; bool urpWater;

        static Tod TodNow()
        {
            if (TodOverride >= 0 && TodOverride <= 3) return (Tod)TodOverride;   // Labs: Farm: time of day
            int h = DateTime.Now.Hour;
            return h >= 5 && h < 8 ? Tod.Dawn : h >= 8 && h < 17 ? Tod.Day : h >= 17 && h < 20 ? Tod.Dusk : Tod.Night;
        }

        void SetupLight()
        {
            tod = TodNow();
            quality = Settings.BatterySaver ? 0 : Settings.LodgeQuality;
            Color zenith, horizon, fogC, sunC, sky, eq, ground; float sunI, pitch, yaw;
            switch (tod)
            {
                case Tod.Dawn:
                    zenith = new Color(0.42f, 0.5f, 0.76f); horizon = new Color(0.98f, 0.76f, 0.58f); fogC = new Color(0.92f, 0.8f, 0.7f);
                    sunC = new Color(1f, 0.8f, 0.6f); sunI = 0.95f; pitch = 22f; yaw = -60f;
                    sky = new Color(0.62f, 0.62f, 0.74f); eq = new Color(0.66f, 0.56f, 0.5f); ground = new Color(0.3f, 0.26f, 0.22f);
                    shade = new Color(1f, 0.92f, 0.86f); break;
                case Tod.Dusk:
                    zenith = new Color(0.3f, 0.32f, 0.6f); horizon = new Color(0.98f, 0.62f, 0.42f); fogC = new Color(0.86f, 0.62f, 0.5f);
                    sunC = new Color(1f, 0.66f, 0.42f); sunI = 0.9f; pitch = 18f; yaw = 60f;
                    sky = new Color(0.52f, 0.48f, 0.66f); eq = new Color(0.66f, 0.5f, 0.42f); ground = new Color(0.28f, 0.22f, 0.2f);
                    shade = new Color(1f, 0.86f, 0.78f); break;
                case Tod.Night:
                    zenith = new Color(0.03f, 0.05f, 0.12f); horizon = new Color(0.1f, 0.14f, 0.26f); fogC = new Color(0.08f, 0.11f, 0.2f);
                    sunC = new Color(0.6f, 0.7f, 1f); sunI = 0.55f; pitch = 52f; yaw = -25f;   // a brighter moon (24 Dec: the lamps carry the warmth)
                    sky = new Color(0.2f, 0.24f, 0.38f); eq = new Color(0.16f, 0.19f, 0.3f); ground = new Color(0.08f, 0.08f, 0.1f);
                    shade = new Color(0.56f, 0.62f, 0.8f); break;
                default:
                    zenith = new Color(0.32f, 0.56f, 0.86f); horizon = new Color(0.74f, 0.86f, 0.94f); fogC = new Color(0.72f, 0.82f, 0.88f);
                    sunC = new Color(1f, 0.96f, 0.86f); sunI = 1.15f; pitch = 50f; yaw = -30f;
                    sky = new Color(0.66f, 0.74f, 0.86f); eq = new Color(0.6f, 0.6f, 0.56f); ground = new Color(0.32f, 0.3f, 0.24f);
                    shade = Color.white; break;
            }
            cam.orthographic = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = fogC;
            cam.fieldOfView = 42f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
            // lower and nearer than before, so the lake and the city show behind the plots (Kyle, 29 Dec); a narrow window sees wider
            float wide = Screen.height > 0 ? Screen.width / (float)Screen.height : 16f / 9f;
            if (wide < 1.77f) cam.fieldOfView = 2f * Mathf.Atan2(Mathf.Tan(21f * Mathf.Deg2Rad) * 1.778f, Mathf.Max(1f, wide)) * Mathf.Rad2Deg;
            cam.transform.position = OverPos;
            cam.transform.rotation = Quaternion.Euler(OverTilt, 0f, 0f);

            var sunGo = new GameObject("Sun"); sunGo.transform.SetParent(world.transform, false);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = sunC; sun.intensity = sunI;
            sunGo.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            RenderKit.SunShadows(sun, Mathf.Max(1, quality), Settings.BatterySaver, tod == Tod.Night ? 0.45f : 0.7f);
            RenderKit.SetAmbient(sky, eq, ground);
            RenderKit.SetReflection(RenderKit.SkyCube(zenith, horizon, ground, -sunGo.transform.forward, sunC), tod == Tod.Night ? 0.6f : 1f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = fogC;
            RenderSettings.fogStartDistance = 24f; RenderSettings.fogEndDistance = tod == Tod.Night ? 62f : 78f;
            RenderKit.CameraFX(cam, quality, true);
        }

        // =====================================================================
        // the world
        // =====================================================================

        Material mSoil, mSunSoil, mWattle, mGrass, mWood, mBark, mWillow, mThatch, mPlaster, mStone;
        readonly Dictionary<Texture2D, Material> plantMats = new Dictionary<Texture2D, Material>();
        readonly List<Transform> willows = new List<Transform>();

        Material PlantMat(Texture2D t)
        {
            if (t == null) return null;
            Material m;
            if (!plantMats.TryGetValue(t, out m)) plantMats[t] = m = RenderKit.Unlit(t, shade, 2505);   // owner, 23 Dec: after the water (2501), which drew over the plant cards (they write no depth)
            return m;
        }

        void BuildScene()
        {
            var root = world.transform;
            mSoil = FarmArt.Surface("farm_soil", FarmArt.Soil(), new Color(0.42f, 0.31f, 0.21f), 1.5f, 0.06f, 1.4f, new Color(0.85f, 0.8f, 0.76f));
            mSunSoil = FarmArt.Surface("farm_soil", FarmArt.Soil(), new Color(0.72f, 0.52f, 0.24f), 2.5f, 0.3f, 1.2f, new Color(1.2f, 0.95f, 0.6f));
            RenderKit.Emit(mSunSoil, new Color(0.18f, 0.1f, 0f));
            mWattle = FarmArt.Surface("farm_wattle", FarmArt.Wattle(), Color.white, 1f, 0.08f, 1.6f);
            mGrass = FarmArt.Surface("grass_chinampa", ProtoTextures.Grass(), new Color(0.5f, 0.78f, 0.4f), 4f, 0.08f, 0.9f);
            mBank = FarmArt.Surface("farm_grass", ProtoTextures.Grass(), new Color(0.5f, 0.7f, 0.35f), 1.6f, 0.06f, 1f);
            mWood = FarmArt.Surface("wood_planks", CityTex.Wood(), new Color(0.72f, 0.5f, 0.34f), 1f, 0.2f, 1.2f);
            mBark = FarmArt.Surface(null, ProtoTextures.Bark(), new Color(0.5f, 0.42f, 0.34f), 0.6f, 0.06f, 1.5f);
            mWillow = FarmArt.Surface(null, ProtoTextures.Leaves(), new Color(0.48f, 0.7f, 0.36f), 0.8f, 0.2f, 1.2f);
            mThatch = FarmArt.Surface("farm_thatch", FarmArt.Thatch(), Color.white, 1f, 0.05f, 1.4f);
            mPlaster = FarmArt.Surface("plaster_wall", CityTex.Plaster(), new Color(0.95f, 0.88f, 0.74f), 3f, 0.06f, 0.6f);
            mStone = FarmArt.Surface("stone_block_wall", CityTex.Stone(), new Color(0.86f, 0.78f, 0.66f), 3f, 0.12f, 1.1f);

            // the lake: the Lodge's animated water over a muddy bed (URP), else the painted tile drifting
            var lakeTex = CityTex.Load("water_lake");
            mWater = RenderKit.Water(lakeTex ?? CityTex.Water(), new Color(0.3f, 0.6f, 0.56f), new Color(0.07f, 0.26f, 0.3f), new Vector2(0.03f, 0.06f), 3.5f, 0.35f, quality);
            urpWater = mWater != null;
            if (urpWater) mWater.SetFloat("_PatternStrength", lakeTex != null ? 0.28f : 0.12f);
            else { mWater = RenderKit.Lit(lakeTex ?? CityTex.Water(), new Color(0.5f, 0.72f, 0.72f), 0.8f); mWater.mainTextureScale = new Vector2(0.15f, 0.15f); }
            var water = Piece("Water", Meshes.FlatQuad(160f, 40f), mWater, root, new Vector3(0f, WaterY, BackZ - 20f));
            water.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Piece("LakeBed", Meshes.FlatQuad(160f, 40f), RenderKit.Lit(ProtoTextures.Dirt(), new Color(0.2f, 0.18f, 0.12f)), root, new Vector3(0f, -1.3f, BackZ - 20f));

            // your plots
            for (int i = 0; i < Farm.PlotSlots; i++)
            {
                var v = new PlotView { i = i, seed = Random.value * 10f };
                var go = new GameObject("Plot" + i);
                go.transform.SetParent(root, false);
                go.transform.localPosition = PlotPos(i);
                v.root = go.transform;
                bool open = Farm.Unlocked(i), sunPlot = i == Farm.SunPlot;
                Chinampa(go.transform, 2.75f, 3.3f, sunPlot ? mSunSoil : mSoil, i * 7 + 1, open);
                if (sunPlot && open)
                {
                    var glow = RenderKit.Lit(null, new Color(1f, 0.8f, 0.3f), 0.6f);
                    RenderKit.Emit(glow, new Color(0.6f, 0.4f, 0.05f));
                    Piece("SunStone", Meshes.Cylinder(0.22f, 0.45f, 10, 1f), glow, go.transform, new Vector3(-1.18f, 0.24f, 1.4f));
                }
                var crops = new GameObject("Crops"); crops.transform.SetParent(go.transform, false); v.crops = crops.transform;
                views[i] = v;
            }

            Backdrop(root);
            Torches(root);
            CanalLife(root);
            BuildLife(root);
            RefreshAll();
        }

        /// <summary>A floating garden: woven reed sides held by stakes, the top surface just under 0.25 m.</summary>
        void Raft(Transform parent, float w, float d, Material top, bool stakes, int seed)
        {
            var side = Piece("Raft", Meshes.Box(w, 0.64f, d, 1f), mWattle, parent, new Vector3(0f, -0.42f, 0f));   // boxes stand on their base
            side.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Piece("Soil", Meshes.Box(w - 0.14f, 0.05f, d - 0.14f, 1f), top, parent, new Vector3(0f, 0.18f, 0f));
            if (!stakes || quality == 0) return;
            var stake = Meshes.Cylinder(0.035f, 0.5f, 5, 1f);
            for (float x = -w / 2f + 0.15f; x <= w / 2f; x += 0.6f)
                foreach (float z in new[] { -d / 2f - 0.02f, d / 2f + 0.02f })
                    Piece("Stake", stake, mBark, parent, new Vector3(x, -0.12f, z));
        }

        /// <summary>A standing picture leaning back a little towards the camera (plants, reeds, birds).</summary>
        Mesh unitCard;
        Transform Card(Transform parent, Material m, float w, float h, Vector3 at)
        {
            var g = new GameObject("Card");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = at;
            var q = new GameObject("Pic"); q.transform.SetParent(g.transform, false);
            q.transform.localScale = new Vector3(w, h, 1f);
            q.AddComponent<MeshFilter>().sharedMesh = unitCard ?? (unitCard = Meshes.Quad(1f, 1f, 0f));   // one mesh for every plant
            var r = q.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var d = cam.transform.position - g.transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) g.transform.rotation = Quaternion.LookRotation(-d) * Quaternion.Euler(9f, 0f, 0f);
            facing.Add(g.transform);
            return g.transform;
        }

        void Willow(Transform root, Vector3 at, int seed)
        {
            var g = new GameObject("Willow"); g.transform.SetParent(root, false); g.transform.localPosition = at;
            var rng = new System.Random(seed);
            float h = 2.0f + (float)rng.NextDouble() * 0.6f;
            Piece("Trunk", Meshes.Cylinder(0.1f, h + 1.2f, 7, 1f), mBark, g.transform, Vector3.zero);
            // a tall, slender crown (the ahuejote's column shape)
            for (int k = 0; k < 2; k++)
            {
                var c = Piece("Crown", Meshes.Rock(0.48f - k * 0.1f, seed * 3 + k, 0.3f), mWillow, g.transform, new Vector3(((float)rng.NextDouble() - 0.5f) * 0.15f, h - 0.3f + k * 1.1f, 0f));
                c.transform.localScale = new Vector3(1f, 2.1f, 1f);
            }
            willows.Add(g.transform);
        }

        /// <summary>The neighbours' fields behind yours, fading into the haze, and the far shore's tree line.</summary>
        void Neighbours(Transform root)
        {
            var kinds = new[] { "maize", "beans", "squash", "amaranth", "chili", "tule", "marigold", "maize" };
            var rng = new System.Random(77);
            int rows = quality == 0 ? 2 : 3;
            for (int r = 0; r < rows; r++)
            {
                float z = 10.4f + r * 4.5f;
                for (float x = -23.1f; x <= 23.2f; x += 3.3f)
                {
                    var g = new GameObject("Field"); g.transform.SetParent(root, false); g.transform.localPosition = new Vector3(x, 0f, z);
                    Raft(g.transform, 2.7f, 3.2f, mSoil, false, 0);
                    string crop = kinds[rng.Next(kinds.Length)];
                    var m = PlantMat(FarmArt.Plant(crop, rng.Next(3) == 0 ? 1 : 2));
                    float h = FarmArt.CardHeight(crop) * 1.25f;
                    for (int k = 0; k < 6; k++) Card(g.transform, m, h * FarmArt.CardAspect, h, new Vector3(k % 2 == 0 ? -0.6f : 0.6f, 0.22f, -1f + (k / 2) * 1f));
                }
            }
            // the far shore with its trees
            float shoreZ = 10.4f + rows * 4.5f + 1.2f;
            Piece("Shore", Meshes.Box(120f, 0.8f, 30f, 1f), mGrass, root, new Vector3(0f, -0.3f, shoreZ + 15f));
            for (float x = -30f; x <= 30f; x += 3.1f) Willow(root, new Vector3(x + Mathf.Sin(x) * 0.8f, 0.1f, shoreZ + 1.5f + Mathf.Cos(x * 1.3f)), 500 + (int)(x * 3));
        }

        readonly List<Transform> egrets = new List<Transform>();
        void CanalLife(Transform root)
        {
            // reeds along the front canal and round the homestead and shrine
            var reed = PlantMat(FarmArt.ReedCard());
            var reedAt = new[] { new Vector3(-9.1f, -0.12f, -1.2f), new Vector3(9.1f, -0.12f, -1.0f), new Vector3(-9.6f, -0.12f, 9.4f), new Vector3(9.8f, -0.12f, 9.3f),
                                 new Vector3(-12.4f, -0.12f, 9.6f), new Vector3(12.8f, -0.12f, 9.5f), new Vector3(-10.3f, -0.12f, 9.2f), new Vector3(10.6f, -0.12f, 9.1f) };
            for (int k = 0; k < reedAt.Length; k++) Card(root, reed, 1.0f, 1.3f, reedAt[k]).localScale = new Vector3(k % 2 == 0 ? 1f : -1f, 1f, 1f);
            // lily pads in the canals between the plots
            var lily = RenderKit.Unlit(FarmArt.Lily(), shade, 2504);
            var rng = new System.Random(11);
            var pads = new[] { new Vector3(-1.65f, 0f, 1.2f), new Vector3(1.65f, 0f, 3.6f), new Vector3(-4.95f, 0f, 4.8f), new Vector3(4.95f, 0f, 0.4f), new Vector3(0f, 0f, 2.2f),
                               new Vector3(-3.3f, 0f, 2.3f), new Vector3(6.6f, 0f, 2.1f), new Vector3(-8.4f, 0f, 2.6f), new Vector3(3.1f, 0f, -2.6f), new Vector3(-2.2f, 0f, -2.8f) };
            foreach (var p in pads)
            {
                var pad = Piece("Lily", Meshes.FlatQuad(0.55f + (float)rng.NextDouble() * 0.3f), lily, root, new Vector3(p.x + (float)rng.NextDouble() * 0.3f, -0.09f, p.z + (float)rng.NextDouble() * 0.4f));
                pad.transform.localRotation = Quaternion.Euler(0f, rng.Next(360), 0f);
                pad.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // egrets wading (by day)
            if (tod != Tod.Night)
            {
                var em = RenderKit.Unlit(FarmArt.Egret(), shade, 2506);   // after the water too
                foreach (var p in new[] { new Vector3(-4.95f, -0.2f, 2.3f), new Vector3(8.6f, -0.2f, -2.9f) })
                    egrets.Add(Card(root, em, 0.62f, 0.82f, p));
            }
        }

        // ---------- crops ----------

        void BuildCrops(PlotView v)
        {
            foreach (Transform t in v.crops) Object.Destroy(t.gameObject);
            v.cards.Clear();
            var p = Farm.Plot(v.i);
            var c = Farm.Crop(p.crop);
            if (c == null || v.stage < 0) return;
            var m = PlantMat(FarmArt.Plant(c.id, FarmArt.ArtStage(v.stage)));
            if (m == null) return;
            float h = FarmArt.CardHeight(c.id) * new[] { 0.6f, 0.72f, 0.85f, 0.9f, 0.95f }[Mathf.Clamp(v.stage, 0, 4)];
            var rng = new System.Random(v.i * 31 + v.stage);
            // two double rows with the tender's path between them, thick as a real field (Kyle, 29 Dec: they looked thin)
            var across = quality == 0 ? new[] { -0.85f, 0.85f } : new[] { -1.06f, -0.7f, 0.7f, 1.06f };
            int deep = quality == 0 ? 4 : 5;
            for (int r = 0; r < deep; r++)
                for (int k = 0; k < across.Length; k++)
                {
                    var at = new Vector3(across[k] + ((float)rng.NextDouble() - 0.5f) * 0.12f, 0.235f, Mathf.Lerp(-0.72f, 1.2f, r / (deep - 1f)) + ((float)rng.NextDouble() - 0.5f) * 0.14f);
                    float s = 0.88f + (float)rng.NextDouble() * 0.24f;
                    var card = Card(v.crops, m, h * FarmArt.CardAspect * s, h * s, at);
                    card.localScale = new Vector3(rng.Next(2) == 0 ? 1f : -1f, 1f, 1f);
                    v.cards.Add(card);
                }
            // the moonflowers glow when they're open at night
            if (c.id == "metz" && v.stage >= 3 && tod == Tod.Night)
                Glow(v.crops, new Vector3(0f, 0.8f, 0f), 2.6f, new Color(0.7f, 0.8f, 1f, 0.5f));
        }

        // =====================================================================
        // life and light
        // =====================================================================

        void Glow(Transform parent, Vector3 at, float size, Color c)
        {
            var g = Piece("Glow", Meshes.Quad(size, size, 0.5f), RenderKit.Unlit(UI.Soft != null ? UI.Soft.texture : null, c, 3000), parent, at);
            var d = cam.transform.position - g.transform.position;
            g.transform.rotation = Quaternion.LookRotation(-d);
            g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        class Mote { public Transform t; public Vector3 home; public float seed, speed; public Material m; public Color c; }
        readonly List<Mote> butterflies = new List<Mote>(), fireflies = new List<Mote>(), sparkles = new List<Mote>(), drops = new List<Mote>(), rings = new List<Mote>(), smoke = new List<Mote>(), mist = new List<Mote>();
        float nextRing;

        void BuildLife(Transform root)
        {
            bool rich = quality >= 1;
            var soft = UI.Soft != null ? UI.Soft.texture : null;
            if (tod == Tod.Day || tod == Tod.Dawn)
            {
                var cols = new[] { new Color(1f, 0.82f, 0.2f), new Color(1f, 0.55f, 0.15f), new Color(0.45f, 0.65f, 1f), new Color(1f, 1f, 0.95f), new Color(0.95f, 0.5f, 0.7f), new Color(1f, 0.82f, 0.2f) };
                for (int k = 0; k < (rich ? 6 : 3); k++)
                {
                    var c = cols[k] * shade; c.a = 1f;
                    var m = RenderKit.Unlit(FarmArt.Butterfly(), c, 3001);
                    var b = Piece("Butterfly", Meshes.FlatQuad(0.28f), m, root, Vector3.zero);
                    b.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    butterflies.Add(new Mote { t = b.transform, home = PlotPos(k % 10) + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-1f, 1f)), seed = Random.value * 50f, speed = Random.Range(0.6f, 1f) });
                }
            }
            if (tod == Tod.Night || tod == Tod.Dusk)
            {
                int n = tod == Tod.Night ? (rich ? 26 : 12) : (rich ? 8 : 4);
                for (int k = 0; k < n; k++)
                {
                    var m = RenderKit.Unlit(soft, new Color(0.85f, 1f, 0.45f, 0f), 3002);
                    var f = Piece("Firefly", Meshes.Quad(0.22f, 0.22f, 0.5f), m, root, Vector3.zero);
                    f.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    fireflies.Add(new Mote { t = f.transform, m = m, home = new Vector3(Random.Range(-10f, 10f), Random.Range(0.5f, 1.8f), Random.Range(-2.5f, 8f)), seed = Random.value * 50f, speed = Random.Range(0.5f, 1.2f) });
                }
            }
            if (tod == Tod.Dawn && rich)
                for (int k = 0; k < 6; k++)
                {
                    var m = RenderKit.Unlit(soft, new Color(1f, 0.95f, 0.92f, 0.22f), 3003);
                    var q = Piece("Mist", Meshes.FlatQuad(9f, 4f), m, root, new Vector3(-14f + k * 5.6f, 0.15f, Random.Range(-2f, 9f)));
                    mist.Add(new Mote { t = q.transform, home = q.transform.localPosition, seed = Random.value * 50f, speed = Random.Range(0.15f, 0.3f), m = m });
                }
        }

        void UpdateLife(float t, float dt)
        {
            Vector3 toCam = cam.transform.position;
            // the plants sway a little in the breeze
            foreach (var v in views)
            {
                if (v == null) continue;
                for (int k = 0; k < v.cards.Count; k++)
                {
                    var c = v.cards[k];
                    if (c == null) continue;
                    var pic = c.GetChild(0);
                    pic.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f + v.seed + k * 0.7f) * 2.2f);
                }
                // a sparkle rising over every ready plot
                if (v.stage == 4 && Random.value < dt * 2.2f) Sparkle(v.root.position + new Vector3(Random.Range(-1.1f, 1.1f), 0.4f, Random.Range(-1.3f, 1.3f)));
            }
            for (int i = 0; i < willows.Count; i++)
                if (willows[i] != null) willows[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f + i) * 0.8f, 0f, Mathf.Sin(t * 0.55f + i * 1.3f) * 1.1f);
            for (int i = 0; i < egrets.Count; i++)
            {
                var pic = egrets[i].GetChild(0);
                float peck = Mathf.Max(0f, Mathf.Sin(t * 0.8f + i * 2f) - 0.85f) * 6f;
                pic.localRotation = Quaternion.Euler(0f, 0f, -peck * 12f);
            }
            foreach (var b in butterflies)
            {
                float s = t * b.speed + b.seed;
                var p = b.home + new Vector3(Mathf.Sin(s * 0.7f) * 1.8f + Mathf.Sin(s * 1.9f) * 0.4f, 0.9f + Mathf.Sin(s * 1.3f) * 0.35f, Mathf.Cos(s * 0.5f) * 1.4f);
                var vel = p - b.t.localPosition;
                b.t.localPosition = p;
                if (vel.sqrMagnitude > 1e-6f) b.t.localRotation = Quaternion.LookRotation(new Vector3(vel.x, 0f, vel.z)) * Quaternion.Euler(0f, 0f, 0f);
                b.t.localScale = new Vector3(0.25f + Mathf.Abs(Mathf.Sin(t * 14f + b.seed)) * 0.75f, 1f, 1f);
                // drift to a new plot now and then
                if (Mathf.Sin(s * 0.13f) > 0.995f) b.home = PlotPos(Random.Range(0, 10)) + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
            }
            foreach (var f in fireflies)
            {
                float s = t * f.speed + f.seed;
                f.t.localPosition = f.home + new Vector3(Mathf.Sin(s * 0.6f) * 1.2f, Mathf.Sin(s * 0.9f) * 0.4f, Mathf.Cos(s * 0.5f) * 1.2f);
                f.t.rotation = Quaternion.LookRotation(f.t.position - toCam);
                float blink = Mathf.Max(0f, Mathf.Sin(s * 2.1f));
                f.m.color = new Color(0.85f, 1f, 0.45f, blink * blink * 0.9f);
            }
            foreach (var m in mist)
            {
                float s = t * m.speed + m.seed;
                m.t.localPosition = m.home + new Vector3(Mathf.Sin(s * 0.3f) * 3f, 0f, Mathf.Cos(s * 0.2f) * 1f);
            }
            // fish rising in the canals
            nextRing -= dt;
            if (nextRing <= 0f)
            {
                nextRing = Random.Range(1.5f, 4f);
                var canal = Random.value < 0.5f ? new Vector3(Random.Range(-8f, 8f), -0.1f, 2.2f) : new Vector3(Random.Range(-14f, 14f), -0.1f, Random.value < 0.5f ? -2.9f : 7.9f);
                Ring(canal);
            }
            // copal smoke from the shrine by day
            if ((tod == Tod.Day || tod == Tod.Dawn) && quality >= 1 && Random.value < dt * 1.4f) Smoke(shrineFire);
            Step(sparkles, dt, (m, a) => { m.t.position += Vector3.up * dt * 0.7f; m.t.rotation = Quaternion.LookRotation(m.t.position - toCam); m.m.color = new Color(1f, 0.9f, 0.5f, Mathf.Sin(a * Mathf.PI) * 0.9f); });
            Step(drops, dt, (m, a) => { m.t.position += Vector3.down * dt * 1.9f; m.t.rotation = Quaternion.LookRotation(m.t.position - toCam); m.m.color = new Color(0.62f, 0.86f, 1f, (1f - a * a) * 0.9f); });
            Step(rings, dt, (m, a) => { float sc = 0.3f + a * 1.5f; m.t.localScale = new Vector3(sc, 1f, sc); var c = Color.white * shade; c.a = (1f - a) * 0.45f; m.m.color = c; });
            Step(smoke, dt, (m, a) => { m.t.position += new Vector3(0.12f, 0.45f, 0.05f) * dt; m.t.rotation = Quaternion.LookRotation(m.t.position - toCam); float sc = 0.3f + a * 0.9f; m.t.localScale = Vector3.one * sc; m.m.color = new Color(0.9f, 0.88f, 0.84f, Mathf.Sin(a * Mathf.PI) * 0.3f); });
        }

        /// <summary>Advances short-lived effects (speed = 1 / lifetime); removes the finished ones.</summary>
        void Step(List<Mote> list, float dt, Action<Mote, float> f)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var m = list[i];
                m.seed += dt * m.speed;
                if (m.seed >= 1f || m.t == null) { if (m.t != null) Object.Destroy(m.t.gameObject); list.RemoveAt(i); continue; }
                f(m, m.seed);
            }
        }

        Mote Effect(List<Mote> list, string name, Mesh mesh, Texture tex, Vector3 at, float life, int queue)
        {
            var m = RenderKit.Unlit(tex, new Color(1f, 1f, 1f, 0f), queue);
            var g = Piece(name, mesh, m, world.transform, at);
            g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mo = new Mote { t = g.transform, m = m, seed = 0f, speed = 1f / life };
            list.Add(mo);
            return mo;
        }

        static Mesh sparkleMesh, ringMesh, smokeMesh;
        void Sparkle(Vector3 at)
        {
            if (sparkles.Count > 40) return;
            if (sparkleMesh == null) sparkleMesh = Meshes.Quad(0.22f, 0.22f, 0.5f);
            Effect(sparkles, "Sparkle", sparkleMesh, CityTex.Glint(), at, 1.4f, 3004);
        }
        void Ring(Vector3 at)
        {
            if (ringMesh == null) ringMesh = Meshes.FlatQuad(1f);
            Effect(rings, "FishRing", ringMesh, FarmArt.Ripple(), at, 2.2f, 2503);
        }
        void Smoke(Vector3 at)
        {
            if (smokeMesh == null) smokeMesh = Meshes.Quad(1f, 1f, 0.5f);
            Effect(smoke, "Smoke", smokeMesh, UI.Soft != null ? UI.Soft.texture : null, at, 3.2f, 3005);
        }

        void UpdateWater(float dt)
        {
            if (urpWater || mWater == null) return;
            waterDrift += new Vector2(0.004f, 0.01f) * dt;
            mWater.mainTextureOffset = waterDrift;
        }
    }
}
