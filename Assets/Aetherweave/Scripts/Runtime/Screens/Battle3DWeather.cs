using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Owner, 21 Dec (graphics questionnaire): weather, swaying plants and painted skies for the 3D battle arenas.
    /// Weather comes from the map's "weather" field (rain, snow, fog, ash, none; "" = the arena's own).
    /// A painted panorama dropped in Resources/Battle3D/Skies/&lt;map id&gt; (or &lt;arena name&gt;) replaces the painted cloud band.</summary>
    public partial class Battle3DScreen
    {
        enum Weather { None, Rain, Snow, Fog, Ash }

        class Drop { public Transform t; public Renderer r; public Vector3 p; public float speed, drift, phase; }
        class Swayer { public Transform t; public Quaternion rot; public Vector3 pos, scale; public float phase, amp; public int kind; }

        Weather weather;
        readonly List<Drop> drops = new List<Drop>();
        readonly List<Drop> splashes = new List<Drop>();
        readonly List<Drop> fogBanks = new List<Drop>();
        readonly List<Swayer> swayers = new List<Swayer>();
        readonly List<Transform> skyBands = new List<Transform>();
        float wind = 1f;
        int splashNext;

        Weather WeatherFor()
        {
            string w = map != null && map.weather != null ? map.weather.Trim().ToLowerInvariant() : "";
            switch (w)
            {
                case "rain": return Weather.Rain;
                case "snow": return Weather.Snow;
                case "fog": return Weather.Fog;
                case "ash": return Weather.Ash;
                case "none": return Weather.None;
            }
            switch (arena)
            {
                case ProtoArena.Jungle: return Weather.Rain;
                case ProtoArena.Summit: return Weather.Snow;
                case ProtoArena.Duskwood: return Weather.Fog;
                case ProtoArena.NightLoom: return Weather.Ash;
                case ProtoArena.ShatteredArches: return timeOfDay == ProtoTime.Noon ? Weather.None : Weather.Fog;
                default: return Weather.None;
            }
        }

        // ---------- build ----------

        void BuildAtmosphere(Transform root)
        {
            drops.Clear(); splashes.Clear(); fogBanks.Clear(); swayers.Clear(); skyBands.Clear();
            wind = arena == ProtoArena.RootHollow ? 0.15f : arena == ProtoArena.SkyIsles || arena == ProtoArena.Summit ? 1.6f : 1f;
            weather = Settings.BatterySaver && ProtoSettings.Quality == 0 ? Weather.None : WeatherFor();
            BuildPaintedSky(root);
            CollectSwayers(root);
            int q = ProtoSettings.Quality;
            switch (weather)
            {
                case Weather.Rain:
                {
                    int n = q == 0 ? 70 : q == 1 ? 150 : 260;
                    var col = timeOfDay == ProtoTime.Night ? new Color(0.7f, 0.78f, 0.95f, 0.35f) : new Color(0.85f, 0.9f, 1f, 0.42f);
                    for (int i = 0; i < n; i++) drops.Add(NewDrop(root, "Rain", ProtoTextures.Streak(), col, 0.05f, 1.1f, 15f + Random.value * 5f));
                    var sc = new Color(0.85f, 0.92f, 1f, 0f);
                    for (int i = 0; i < (q == 0 ? 10 : 24); i++)
                    {
                        var d = NewDrop(root, "Splash", Soft, sc, 0.35f, 0.12f, 0f);
                        d.phase = -1f; splashes.Add(d);
                    }
                    // the sky closes in: a dimmer sun and nearer fog
                    if (sunLight != null) sunLight.intensity *= 0.75f;
                    RenderSettings.fogEndDistance *= 0.8f;
                    break;
                }
                case Weather.Snow:
                {
                    int n = q == 0 ? 60 : q == 1 ? 120 : 200;
                    for (int i = 0; i < n; i++) drops.Add(NewDrop(root, "Snow", Soft, new Color(1f, 1f, 1f, 0.85f), 0.16f, 0.16f, 1.1f + Random.value * 0.8f));
                    break;
                }
                case Weather.Ash:
                {
                    int n = q == 0 ? 40 : q == 1 ? 80 : 140;
                    for (int i = 0; i < n; i++)
                    {
                        bool ember = i % 5 == 0;
                        drops.Add(NewDrop(root, ember ? "Cinder" : "Ash", Soft, ember ? new Color(1f, 0.55f, 0.25f, 0.9f) : new Color(0.32f, 0.3f, 0.34f, 0.8f),
                            ember ? 0.12f : 0.14f, ember ? 0.12f : 0.14f, 0.5f + Random.value * 0.5f));
                    }
                    break;
                }
            }
            if (weather == Weather.Fog || weather == Weather.Rain)
            {
                int n = q == 0 ? 5 : 10;
                var fc = RenderSettings.fogColor;
                for (int i = 0; i < n; i++)
                {
                    var r = Piece("FogBank", Meshes.Quad(14f, 4.5f, 0f), Unlit(ProtoTextures.CloudPuff(), new Color(fc.r, fc.g, fc.b, weather == Weather.Fog ? 0.4f : 0.22f), 2990), root).GetComponent<MeshRenderer>();
                    float a = i * Mathf.PI * 2f / n + Random.value * 0.3f;
                    fogBanks.Add(new Drop { t = r.transform, r = r, phase = a, drift = 11f + Random.value * 8f, speed = 0.015f + Random.value * 0.02f, p = new Vector3(0, Random.Range(-0.2f, 0.6f), 0) });
                }
            }
            for (int i = 0; i < drops.Count; i++) Respawn(drops[i], true);
            BuildSounds(root);
        }

        Drop NewDrop(Transform root, string name, Texture tex, Color c, float w, float h, float speed)
        {
            var r = Piece(name, Meshes.Quad(w, h, 0.5f), Unlit(tex, c, 3010), root).GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new Drop { t = r.transform, r = r, speed = speed, drift = Random.Range(-0.4f, 0.4f), phase = Random.value * 6.28f };
        }

        void Respawn(Drop d, bool anywhere)
        {
            var c = focus + new Vector3(0, 0, -2f);
            float a = Random.value * Mathf.PI * 2f, r = Mathf.Sqrt(Random.value) * 17f;
            d.p = new Vector3(c.x + Mathf.Cos(a) * r, anywhere ? Random.Range(0f, 14f) : 13f + Random.value * 2f, c.z + Mathf.Sin(a) * r);
        }

        /// <summary>Leaves, fronds, bushes, ivy and banners get a gentle wind sway (each with its own phase).</summary>
        void CollectSwayers(Transform root)
        {
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                int kind;
                switch (tr.name)
                {
                    case "Frond": kind = 0; break;
                    case "Leaves": case "Canopy": case "Bush": case "Ivy": kind = 1; break;
                    case "Banner": kind = 2; break;
                    default: continue;
                }
                var p = tr.position;
                swayers.Add(new Swayer { t = tr, rot = tr.localRotation, pos = tr.localPosition, scale = tr.localScale, kind = kind,
                    phase = p.x * 0.31f + p.z * 0.17f, amp = kind == 0 ? 4f : kind == 1 ? 0.07f : 0.05f });
            }
        }

        /// <summary>A band of painted clouds around the horizon (two layers that drift apart slowly), tinted for the time of
        /// day; or the owner's painted panorama when one is in Resources/Battle3D/Skies.</summary>
        void BuildPaintedSky(Transform root)
        {
            if (arena == ProtoArena.RootHollow) return;
            Texture2D pano = null;
            if (map != null) pano = Resources.Load<Texture2D>("Battle3D/Skies/" + map.id);
            if (pano == null) pano = Resources.Load<Texture2D>("Battle3D/Skies/" + arena);
            if (pano != null)
            {
                pano.wrapMode = TextureWrapMode.Repeat;
                var band = Piece("SkyPanorama", SkyBand(104f, 0f, 62f, 1f), Unlit(pano, Color.white, 1001), root);
                band.transform.position = new Vector3(0, -8f, 0);
                return;
            }
            Color tint = timeOfDay == ProtoTime.Noon ? new Color(1f, 1f, 1f, 0.8f)
                : timeOfDay == ProtoTime.Dusk ? new Color(1f, 0.74f, 0.66f, 0.85f) : new Color(0.32f, 0.36f, 0.55f, 0.7f);
            var tex = PaintedClouds();
            for (int k = 0; k < 2; k++)
            {
                var band = Piece("PaintedClouds", SkyBand(k == 0 ? 106f : 100f, 0f, k == 0 ? 26f : 18f, k == 0 ? 2f : 3f),
                    Unlit(tex, k == 0 ? tint : new Color(Mathf.Min(1f, tint.r * 1.06f), Mathf.Min(1f, tint.g * 1.04f), tint.b, tint.a * 0.8f), 1001), root);
                band.transform.position = new Vector3(0, k == 0 ? 6f : 2f, 0);
                band.transform.rotation = Quaternion.Euler(0, k * 77f, 0);
                skyBands.Add(band.transform);
            }
        }

        /// <summary>An open cylinder facing inward, with the texture repeated 'wraps' times around it.</summary>
        static Mesh SkyBand(float radius, float y0, float height, float wraps)
        {
            const int seg = 64;
            var v = new Vector3[(seg + 1) * 2]; var uv = new Vector2[v.Length]; var n = new Vector3[v.Length];
            var tri = new int[seg * 6];
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                v[i * 2] = d * radius + new Vector3(0, y0, 0); v[i * 2 + 1] = d * radius + new Vector3(0, y0 + height, 0);
                uv[i * 2] = new Vector2(i / (float)seg * wraps, 0f); uv[i * 2 + 1] = new Vector2(i / (float)seg * wraps, 1f);
                n[i * 2] = -d; n[i * 2 + 1] = -d;
                if (i < seg)
                {
                    int b = i * 2, t = i * 6;
                    // both windings, so the band shows from inside whatever the culling
                    tri[t] = b; tri[t + 1] = b + 1; tri[t + 2] = b + 3; tri[t + 3] = b; tri[t + 4] = b + 3; tri[t + 5] = b + 2;
                }
            }
            var m = new Mesh { vertices = v, uv = uv, normals = n, triangles = tri };
            m.RecalculateBounds();
            return m;
        }

        [AutoStaticsCleanup] static Texture2D paintedClouds;
        /// <summary>Soft brushy cloud banks, painted in code: puffy tops, flat bases, light from above.</summary>
        static Texture2D PaintedClouds()
        {
            if (paintedClouds != null) return paintedClouds;
            const int W = 512, H = 128;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W, vv = y / (float)H;
                    // tileable around the band: sample noise on a circle
                    float ang = u * Mathf.PI * 2f;
                    float cx = Mathf.Cos(ang) * 3f, cz = Mathf.Sin(ang) * 3f;
                    float top = 0.32f + 0.38f * Mathf.PerlinNoise(cx + 10f, cz + 10f) + 0.12f * Mathf.PerlinNoise(cx * 3f + 4f, cz * 3f + 7f);
                    float edge = Mathf.Clamp01((top - vv) * 9f);                 // the puffy top edge
                    float baseFade = Mathf.Clamp01(vv * 6f);                     // a soft flat base
                    float streak = 0.75f + 0.25f * Mathf.PerlinNoise(cx * 6f + vv * 14f, cz * 6f);   // brush strokes along the band
                    float a = edge * baseFade * streak;
                    float light = Mathf.Lerp(0.78f, 1f, Mathf.Clamp01(vv / Mathf.Max(0.05f, top)));   // lit from above
                    byte l = (byte)(255 * light);
                    px[y * W + x] = new Color32(l, l, (byte)Mathf.Min(255, l + 6), (byte)(255 * a));
                }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true);
            t.SetPixels32(px); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear; t.Apply(true);
            paintedClouds = t;
            return t;
        }

        // ---------- update ----------

        void UpdateAtmosphere(float dt, float time)
        {
            if (cam == null) return;
            UpdateSounds();
            var camPos = cam.transform.position;
            // swaying plants and banners
            float gust = wind * (0.75f + 0.25f * Mathf.Sin(time * 0.37f));
            foreach (var s in swayers)
            {
                if (s.t == null) continue;
                float w = Mathf.Sin(time * 1.3f + s.phase) * gust;
                switch (s.kind)
                {
                    case 0: s.t.localRotation = s.rot * Quaternion.Euler(w * s.amp, 0, Mathf.Sin(time * 0.9f + s.phase * 1.7f) * s.amp * 0.6f * gust); break;
                    case 1: s.t.localPosition = s.pos + new Vector3(w * s.amp, 0, Mathf.Sin(time * 1.1f + s.phase) * s.amp * 0.6f * gust); break;
                    default: s.t.localScale = new Vector3(s.scale.x * (1f + w * s.amp), s.scale.y, s.scale.z); break;
                }
            }
            for (int i = 0; i < skyBands.Count; i++)
                if (skyBands[i] != null) skyBands[i].rotation = Quaternion.Euler(0, i * 77f + time * (i == 0 ? 0.25f : -0.4f), 0);
            // falling weather
            foreach (var d in drops)
            {
                if (d.t == null) continue;
                d.p.y -= d.speed * dt;
                if (weather == Weather.Snow || weather == Weather.Ash) { d.p.x += Mathf.Sin(time * 0.8f + d.phase) * 0.5f * dt * wind; d.p.z += d.drift * dt; }
                else d.p.x += 1.2f * dt * wind;
                if (d.p.y < 0f)
                {
                    if (weather == Weather.Rain && splashes.Count > 0)
                    {
                        var sp = splashes[splashNext++ % splashes.Count];
                        sp.p = new Vector3(d.p.x, 0.08f, d.p.z); sp.phase = 0f;
                    }
                    Respawn(d, false);
                }
                d.t.position = d.p;
                var to = d.p - camPos;
                if (weather == Weather.Rain) { to.y = 0; if (to.sqrMagnitude > 0.001f) d.t.rotation = Quaternion.LookRotation(to) * Quaternion.Euler(0, 0, -6f * wind); }
                else if (to.sqrMagnitude > 0.001f) d.t.rotation = Quaternion.LookRotation(to);
            }
            foreach (var s in splashes)
            {
                if (s.t == null) continue;
                if (s.phase < 0f) { if (s.t.gameObject.activeSelf) s.t.gameObject.SetActive(false); continue; }
                if (!s.t.gameObject.activeSelf) s.t.gameObject.SetActive(true);
                s.phase += dt / 0.25f;
                float k = Mathf.Clamp01(s.phase);
                s.t.position = s.p;
                s.t.rotation = Quaternion.Euler(90f, 0, 0);
                s.t.localScale = Vector3.one * (0.4f + k * 1.2f);
                var c = s.r.material.color; c.a = 0.5f * (1f - k); s.r.material.color = c;
                if (s.phase >= 1f) s.phase = -1f;
            }
            foreach (var f in fogBanks)
            {
                if (f.t == null) continue;
                float a = f.phase + time * f.speed;
                f.t.position = new Vector3(Mathf.Cos(a) * f.drift, f.p.y, Mathf.Sin(a) * f.drift);
                var to = f.t.position - camPos; to.y = 0;
                if (to.sqrMagnitude > 0.001f) f.t.rotation = Quaternion.LookRotation(to);
            }
        }
    }
}
