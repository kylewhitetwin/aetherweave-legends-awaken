using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// A storm over any battle place (StageMood.Storm; Kyle's festival, 27 Dec): slate light, low dark cloud driving past, slanting
    /// rain in up to three layers, drops ringing on wet ground, gusts that take hold of whatever already sways (Gust, GustLean),
    /// and far lightning every 8 to 15 s that lifts only the back of the picture. Made for phones: each rain layer is one still
    /// mesh that slides along its own slant and wraps, so no drop is ever moved by itself. Indoors only the light changes.
    /// Everything is owned by the place and driven by its Tick: when the battle closes, it is gone.
    /// </summary>
    public abstract partial class StagePlace
    {
        /// <summary>How hard the wind takes hold of cloths and leaves: 1 in still weather.</summary>
        protected float Gust = 1f;
        /// <summary>How far things are blown over to the right, 0 (still) to 1.</summary>
        protected float GustLean = 0f;
        /// <summary>Where the low cloud and the lightning hang (a place that shows real sky sets it further back).</summary>
        protected float stormDepth = 44f;
        /// <summary>How much of a place's clear view is left in the rain.</summary>
        protected float stormReach = 0.6f;
        /// <summary>How flat the wind drives the rain (1 is an ordinary slant).</summary>
        protected float stormSlant = 1f;

        /// <summary>Whether a place has a roof (or a mountain) over it: no rain, wind or lightning there.</summary>
        public static bool Sheltered(StageKind k) { return HallStage.Mine(k) || k == StageKind.TwoTruths; }

        /// <summary>Under storm cloud nothing throws a sharp shadow: no shadow pass, which more than pays for the rain.</summary>
        bool overcast;

        // ---------------------------------------------------------------- light

        /// <summary>A sky or cloud colour as the storm makes it.</summary>
        protected static Color StormCloud(Color c, StageHour hour)
        {
            float grey = c.r * 0.3f + c.g * 0.55f + c.b * 0.15f, dark = hour == StageHour.Night ? 0.85f : hour == StageHour.Day ? 0.56f : 0.52f;
            var g = Color.Lerp(c, new Color(grey * 0.92f, grey, grey * 1.10f), 0.72f);
            return new Color(g.r * dark, g.g * dark, g.b * dark, c.a);
        }

        void StormLight(StageChoice c)
        {
            if (Sheltered(c.kind))
            {
                // under a roof: a little darker and cooler, no more
                if (Sun != null) Sun.intensity *= 0.8f;
                AmbientSky = Color.Lerp(AmbientSky, new Color(AmbientSky.r * 0.75f, AmbientSky.g * 0.82f, AmbientSky.b * 0.95f), 0.7f);
                return;
            }
            bool night = c.hour == StageHour.Night;
            if (Sun != null) { Sun.color = Color.Lerp(Sun.color, night ? new Color(0.55f, 0.68f, 0.95f) : new Color(0.72f, 0.80f, 0.92f), 0.65f); Sun.intensity *= night ? 1.05f : 0.58f; Sun.shadows = LightShadows.None; }
            overcast = true;
            float down = night ? 1.08f : 0.80f;
            AmbientSky = Wet(AmbientSky, down); AmbientEquator = Wet(AmbientEquator, down); AmbientGround = Wet(AmbientGround, down);
            FogColor = StormCloud(FogColor, c.hour); ClearColor = FogColor;
            FogEnd = Mathf.Max(56f, FogEnd * stormReach); FogStart = Mathf.Min(FogStart, FogEnd * 0.26f);
            Grade.saturation -= 9f; Grade.contrast += 3f; Grade.temperature = Mathf.Min(Grade.temperature, 0f) - 5f; Grade.vignette += 0.04f; Grade.bloomThreshold = Mathf.Max(Grade.bloomThreshold, 1f);
        }

        static Color Wet(Color c, float down)
        {
            float g = (c.r + c.g + c.b) / 3f;
            c = Color.Lerp(c, new Color(g * 0.90f, g, g * 1.14f), 0.55f);
            return new Color(c.r * down, c.g * down, c.b * down, c.a);
        }

        // ---------------------------------------------------------------- building it

        const float RainHigh = 8f;                         // a layer's pattern repeats every so many metres of fall
        static readonly Vector3 RainRight = new Vector3(0.8660254f, 0f, -0.5f), RainAway = new Vector3(0.5f, 0f, 0.8660254f);

        class RainLayer { public Transform t; public Vector3 slide; public float speed; }
        RainLayer[] rain;
        Drift[] scud, drops;
        StageMesh.QuadBatch scudB, dropB, flashB;
        Color scudTint, dropTint;
        float stormAt = -1f, flashStart, flashAdded; int flashCount; bool flashTwice, stormy;

        /// <summary>Called once the place stands. quality: 0 low, 1 medium, 2 high.</summary>
        public void StartStorm(Transform root, int quality, StageChoice c)
        {
            if (Sheltered(c.kind)) return;
            stormy = true;
            int q = Settings.BatterySaver ? 0 : Mathf.Clamp(quality, 0, 2);
            var soft = SoftDotTexture(); var dice = new System.Random(515);
            System.Func<float, float, float> roll = (a, b) => a + (float)dice.NextDouble() * (b - a);
            float light = Mathf.Clamp01((FogColor.r + FogColor.g + FogColor.b) / 3f);

            // rain: far and fine, middle, and (medium and high) a few near drops in front of the fighters
            var pale = Color.Lerp(FogColor, new Color(0.86f, 0.92f, 1f), 0.62f);
            float a0 = light < 0.2f ? 0.75f : 1f;
            rain = new RainLayer[q == 0 ? 2 : 3];
            rain[0] = Rain(root, dice, soft, q == 0 ? 90 : 170, 13f, 30f, 40f, 0.10f, 0.9f * stormSlant, 0.46f * a0, pale, 15f, 2996);
            rain[1] = Rain(root, dice, soft, q == 0 ? 70 : 120, 5.8f, 12f, 25f, 0.075f, 0.95f * stormSlant, 0.60f * a0, pale, 17f, 2997);
            if (q > 0) rain[2] = Rain(root, dice, soft, 34, -7f, -3f, 13f, 0.045f, 0.9f * stormSlant, 0.30f * a0, pale, 19f, 3070);

            // wet ground: darker, with the sky lying on it in long soft patches (kept to where every place has floor)
            var wet = new StageMesh.Builder();
            for (int i = 0; i < 3; i++) StageDraw.Lie(wet, -9f + i * 10f, 0.013f, 0f, 19f, 13f, new Color(0.01f, 0.02f, 0.04f, c.hour == StageHour.Day ? 0.34f : 0.20f));
            var shine = Color.Lerp(FogColor, new Color(0.80f, 0.88f, 1f), 0.35f);
            for (int i = 0; i < (q == 0 ? 9 : 20); i++)
            {
                float w = roll(1.6f, 4.6f); shine.a = roll(0.14f, 0.30f);
                StageDraw.Lie(wet, roll(-13f, 16f), 0.016f, roll(-6f, 5f), w, w * roll(0.12f, 0.24f), shine);
            }
            Piece("WetGround", wet.ToMesh("WetGround"), Unlit(soft, Color.white, 2002), root, false);
            drops = new Drift[q == 0 ? 10 : 26];
            for (int i = 0; i < drops.Length; i++) drops[i] = new Drift { p = new Vector3(roll(-12f, 15f), 0.02f, roll(-6f, 5.2f)), speed = roll(1.1f, 1.9f), phase = roll(0f, 6f), size = roll(0.22f, 0.46f) };
            dropTint = pale; dropB = Batch("RainRings", drops.Length, Unlit(FarmArt.Ripple(), Color.white, 2002), root);

            // low cloud driving past the top of the picture
            var bank = Resources.Load<Texture2D>("LodgeWeather/mist_bank");
            scud = new Drift[q == 0 ? 6 : 11];
            for (int i = 0; i < scud.Length; i++)
            {
                float d = stormDepth - 3f + i * 0.55f;
                scud[i] = new Drift { p = new Vector3(i * 0.381966f % 1f, PictureTop(d), d), speed = roll(0.022f, 0.036f), phase = roll(0f, 6.28f), size = (d + 18f) * roll(0.75f, 1.15f) };
            }
            System.Array.Sort(scud, (a, b) => b.p.z.CompareTo(a.p.z));
            scudTint = new Color(FogColor.r * 0.60f, FogColor.g * 0.63f, FogColor.b * 0.70f, 1f);
            scudB = Batch("StormCloud", scud.Length, Unlit(bank != null ? bank : soft, bank != null ? new Color(1.5f, 1.5f, 1.5f, 1f) : Color.white, 2985), root);
            flashB = Batch("FarLightning", 2, Unlit(soft, Color.white, 2986), root);
            TickStorm(0f, 0f, RestCamera);
        }

        /// <summary>One layer of rain: count streaks for every RainHigh metres of fall, between two depths, half as wide as "half" to
        /// each side. The pattern is there three times over, each a full period up its own slant, so sliding one period down loops.</summary>
        RainLayer Rain(Transform root, System.Random dice, Texture soft, int count, float near, float far, float half, float thick, float slant, float alpha, Color c, float speed, int queue)
        {
            var b = new StageMesh.Builder();
            var fall = RainRight * (slant * 0.34f * RainHigh) - new Vector3(0f, RainHigh, 0f); var dir = fall / RainHigh;
            for (int i = 0; i < count; i++)
            {
                float side = ((float)dice.NextDouble() * 2f - 1f) * half + 1f, y = (float)dice.NextDouble() * RainHigh, depth = near + (float)dice.NextDouble() * (far - near);
                float len = 0.9f + 0.9f * (float)dice.NextDouble(), w = thick * (0.7f + 0.6f * (float)dice.NextDouble()); c.a = alpha * (0.55f + 0.45f * (float)dice.NextDouble());
                for (int k = -1; k <= 1; k++)
                {
                    var foot = At(side, y, depth) - fall * k; var r = RainRight * (w * 0.5f); var up = dir * -len; int n = b.Count;
                    b.Quad(foot - r, foot - r + up, foot + r + up, foot + r, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
                    for (int j = 0; j < 4; j++) b.col[n + j] = c;
                }
            }
            var go = Piece("Rain", b.ToMesh("Rain" + queue), Unlit(soft, Color.white, queue), root, false);
            return new RainLayer { t = go.transform, slide = fall, speed = speed / RainHigh };
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>Seconds from flash n to the next: 8 to 15.</summary>
        public static float FlashGap(int n) { return 8f + 7f * Hash(n * 3.17f + 0.4f); }

        /// <summary>How bright a flash is t seconds after it starts, 0 to 1: up in a tenth of a second, fading over a second; a
        /// double one swells once more, weaker. Never a strobe.</summary>
        public static float Flash(float t, bool twice)
        {
            float a = OnePulse(t);
            return twice ? Mathf.Max(a, 0.6f * OnePulse(t - 0.42f)) : a;
        }
        static float OnePulse(float t)
        {
            if (t <= 0f || t >= 1.1f) return 0f;
            float up = Mathf.Clamp01(t / 0.10f), away = 1f - Mathf.Clamp01((t - 0.10f) / 1.0f);
            return up * away * away;
        }

        /// <summary>Whether this frame is inside a flash, and how strong (for tests and the lab).</summary>
        public float FlashNow { get; private set; }

        void TickStorm(float time, float dt, Vector3 eye)
        {
            if (!stormy) return;
            bool calm = Settings.ReduceMotion;
            // gusts: a restless wind with a hard blow now and then
            float n = Mathf.PerlinNoise(time * 0.55f, 3.7f), hard = Mathf.Clamp01((Mathf.PerlinNoise(7.1f, time * 0.23f) - 0.48f) * 4f);
            GustLean = (calm ? 0.4f : 1f) * Mathf.Clamp01(0.25f + 0.4f * n + 0.5f * hard);
            Gust = calm ? 1.4f : 1.5f + 0.7f * n + 1.1f * hard;

            if (rain != null)
                for (int i = 0; i < rain.Length; i++) rain[i].t.localPosition = rain[i].slide * Mathf.Repeat(time * rain[i].speed, 1f);
            if (dropB != null)
            {
                for (int i = 0; i < drops.Length; i++)
                {
                    var f = drops[i]; float cyc = time * f.speed + f.phase, life = cyc - Mathf.Floor(cyc), turn = Mathf.Floor(cyc), w = f.size * (0.25f + life);
                    var c = dropTint; c.a = 0.55f * (1f - life);
                    dropB.SetLean(i, At(-12f + 27f * Hash(turn * 1.3f + i * 2.9f), f.p.y, -6f + 11f * Hash(turn * 2.1f + i * 1.7f)) - RainAway * (w * 0.5f), w, 0f, RainRight, RainAway * w, c);
                }
                dropB.Apply();
            }
            // the next flash is set when the last has gone; a jump in time only starts a fresh wait
            if (stormAt < 0f || Mathf.Abs(time - stormAt) > 30f) { flashStart = time + 4f + 3f * Hash(flashCount + 0.9f); flashTwice = false; }
            stormAt = time;
            if (time > flashStart + 1.6f) { flashStart += FlashGap(flashCount); flashCount++; flashTwice = !calm && Hash(flashCount * 5.3f) < 0.4f; if (flashStart < time) flashStart = time + 8f; }
            float flash = Flash(time - flashStart, flashTwice) * (calm ? 0.35f : 1f); FlashNow = flash;
            if (scudB != null)
            {
                for (int i = 0; i < scud.Length; i++)
                {
                    var f = scud[i]; float wide = (f.p.z + 18f) * 1.35f, t = Mathf.Repeat(f.p.x + time * f.speed, 1f), s = -wide + t * wide * 2f;
                    var at = At(s, f.p.y - f.size * 0.10f + 0.25f * Mathf.Sin(time * 0.3f + f.phase), f.p.z);
                    var c = Color.Lerp(scudTint, new Color(0.62f, 0.70f, 0.86f), flash * 0.40f); c.a = 0.80f * Mathf.Clamp01(t * 6f) * Mathf.Clamp01((1f - t) * 6f);
                    scudB.Set(i, at, f.size, f.size * 0.20f, StageMesh.YawRight(at, eye), c);
                }
                scudB.Apply();
            }
            if (flashB != null)
            {
                // a wide soft glow behind the scenery, and a smaller heart in it; somewhere else each time
                float d = stormDepth - 6f, w = (d + 18f) * 1.5f, s = (Hash(flashCount * 2.3f + 0.2f) - 0.5f) * (d + 18f) * 0.7f;
                var at = At(s, PictureTop(d) - w * 0.26f, d); var right = StageMesh.YawRight(at, eye);
                flashB.Set(0, at, w, w * 0.5f, right, new Color(0.74f, 0.82f, 1f, 0.26f * flash));
                flashB.Set(1, at + new Vector3(0f, w * 0.14f, 0f), w * 0.4f, w * 0.24f, right, new Color(0.86f, 0.91f, 1f, 0.24f * flash));
                flashB.Apply();
            }
            if (Sun != null) { float add = 0.16f * flash; Sun.intensity += add - flashAdded; flashAdded = add; }
        }

        void StopStorm() { stormy = false; rain = null; scudB = dropB = flashB = null; Gust = 1f; GustLean = 0f; }
    }
}
