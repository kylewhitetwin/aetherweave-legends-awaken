using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>
    /// The 3D Lodge's weather (owner, 25 Dec; approved: light rain, storms with lightning, morning mist; not wind or
    /// seasons for now). Each real day has its own weather, the same for every visit that day: clear most days, light
    /// rain, now and then a storm, and mist on some mornings (at dawn only).
    /// - Rain: streaks round you (one mesh, light on phones), little splashes where it lands, wet paving with a sheen,
    ///   a greyer sky, softer sun and closer haze. A storm is darker and heavier, with lightning flashing over the hills.
    /// - Mist: low banks of fog drift round you, the haze closes in.
    /// - Settings > 3D Lodge > Weather effects turns it all off; Low graphics keeps the rain light.
    /// - An icon with the weather shows beside the place name.
    /// - Festivals (with the event dressing): lantern strings over the courtyard, and paper lanterns floating on the canal
    ///   after dark.
    /// Labs: Aetherweave > Labs > "3D Lodge: weather" cycles Auto, Clear, Rain, Storm, Mist.
    /// </summary>
    public partial class LodgeCityScreen
    {
        public enum Weather { Clear, Rain, Storm, Mist }
        /// <summary>-1 follows the day; else a Weather (the Labs menu sets it).</summary>
        public static int WeatherOverride = -1;
        Weather weather;
        const float CanalWaterY = -1.6f;   // the lake showing through the canal

        /// <summary>Today's weather: from the date, so every visit that day agrees.</summary>
        Weather WeatherToday()
        {
            if (!Settings.LodgeWeather) return Weather.Clear;
            if (WeatherOverride >= 0 && WeatherOverride <= 3) return (Weather)WeatherOverride;
            var d = DateTime.Now.Date;
            int h = (d.Year * 372 + d.Month * 31 + d.Day) * 2654435;
            float r = ((h >> 8) & 0xFFFF) / 65535f;
            if (r < 0.05f) return Weather.Storm;
            if (r < 0.23f) return Weather.Rain;
            if (r < 0.38f) return tod == Tod.Dawn ? Weather.Mist : Weather.Clear;
            return Weather.Clear;
        }

        /// <summary>Muse's weather art in Resources/LodgeWeather (the plain soft dot or ring until it lands).</summary>
        static Texture WeatherTex(string name, Texture fallback) { var t = Resources.Load<Texture2D>("LodgeWeather/" + name); return t != null ? (Texture)t : fallback; }

        bool Wet { get { return weather == Weather.Rain || weather == Weather.Storm; } }

        /// <summary>The time of day's look, made grey and soft for rain, darker for a storm, hazy for mist.</summary>
        void WeatherLook(ref Look l)
        {
            if (Wet)
            {
                bool storm = weather == Weather.Storm;
                var grey = storm ? C(70, 76, 86) : C(128, 134, 142);
                if (tod == Tod.Night) grey = storm ? C(12, 14, 20) : C(22, 26, 38);
                l.zenith = Color.Lerp(l.zenith, grey, 0.7f); l.horizon = Color.Lerp(l.horizon, grey, 0.75f);
                l.fog = Color.Lerp(l.fog, grey, 0.8f);
                l.ambient = Color.Lerp(l.ambient, grey * 0.9f, 0.4f);
                l.sunInt *= storm ? 0.3f : 0.5f;
                l.glow = Color.Lerp(l.glow, grey, 0.8f);
                l.torch *= 1.2f;
            }
            else if (weather == Weather.Mist)
            {
                var pale = C(214, 210, 206);
                l.fog = Color.Lerp(l.fog, pale, 0.6f); l.horizon = Color.Lerp(l.horizon, pale, 0.5f);
                l.sunInt *= 0.75f;
            }
        }

        void WeatherFog()
        {
            if (Wet) { RenderSettings.fogStartDistance *= weather == Weather.Storm ? 0.25f : 0.4f; RenderSettings.fogEndDistance *= weather == Weather.Storm ? 0.28f : 0.45f; }
            else if (weather == Weather.Mist) { RenderSettings.fogStartDistance = 8f; RenderSettings.fogEndDistance = 170f; }
        }

        void WeatherGrade(RenderKit.Grade g)
        {
            if (Wet) { g.saturation -= weather == Weather.Storm ? 22f : 14f; g.temperature -= 6f; g.contrast -= 2f; g.bloom *= 0.7f; }
            else if (weather == Weather.Mist) { g.saturation -= 6f; g.contrast -= 6f; g.bloom *= 1.2f; }
        }

        // ---------- rain, splashes, mist, lightning ----------

        Mesh rainMesh; MeshRenderer rainRenderer; float roofTimer, rainShow = 1f; bool underRoof; Vector3[] rainPos; float[] rainSpeed; Vector3[] rainVerts;
        class Splash { public Transform t; public Material m; public float age = 99f; }
        readonly List<Splash> splashes = new List<Splash>();
        float splashTimer;
        readonly List<Transform> mistCards = new List<Transform>();
        float boltTimer, flashT; Color ambSky, ambEq, ambGround; Light sunLight; float sunBase; Material boltMat; Transform boltCard;
        readonly HashSet<Material> wetDone = new HashSet<Material>();

        void BuildWeather(Transform root)
        {
            if (Wet)
            {
                int n = weather == Weather.Storm ? (Quality <= 0 ? 220 : Quality == 1 ? 420 : 650) : (Quality <= 0 ? 120 : Quality == 1 ? 260 : 420);
                rainPos = new Vector3[n]; rainSpeed = new float[n]; rainVerts = new Vector3[n * 4];
                var uv = new Vector2[n * 4]; var tri = new int[n * 6];
                for (int i = 0; i < n; i++)
                {
                    rainPos[i] = new Vector3(Random.Range(-18f, 18f), Random.Range(-2f, 14f), Random.Range(-18f, 18f));
                    rainSpeed[i] = Random.Range(13f, 17f) * (weather == Weather.Storm ? 1.25f : 1f);
                    uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(1, 1); uv[i * 4 + 3] = new Vector2(0, 1);
                    tri[i * 6] = i * 4; tri[i * 6 + 1] = i * 4 + 2; tri[i * 6 + 2] = i * 4 + 1; tri[i * 6 + 3] = i * 4; tri[i * 6 + 4] = i * 4 + 3; tri[i * 6 + 5] = i * 4 + 2;
                }
                rainMesh = new Mesh { name = "Rain" };
                rainMesh.vertices = rainVerts; rainMesh.uv = uv; rainMesh.triangles = tri;
                rainMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 5000f);
                var go = new GameObject("Rain");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = rainMesh;
                var mr = go.AddComponent<MeshRenderer>(); rainRenderer = mr;
                mr.sharedMaterial = Unlit(WeatherTex("rain_streak", Soft), new Color(0.82f, 0.86f, 0.92f, tod == Tod.Night ? 0.22f : 0.34f), 3005);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // splashes where it lands
                int ns = Quality <= 0 ? 12 : Quality == 1 ? 24 : 40;
                for (int i = 0; i < ns; i++)
                {
                    var m = Unlit(WeatherTex("rain_splash", UI.Ring != null ? UI.Ring.texture : null), new Color(0.85f, 0.9f, 0.95f, 0f), 2995);
                    var s = Piece("Splash", Meshes.FlatQuad(1f, 1f), m, root);
                    s.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    s.SetActive(false);
                    splashes.Add(new Splash { t = s.transform, m = m });
                }
                // the paving and the ground darken and shine
                WetSurfaces(root);
                // the sky dome goes grey, the sun's glow fades
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.name == "Sky" && r.sharedMaterial != null) r.sharedMaterial.color = weather == Weather.Storm ? new Color(0.42f, 0.45f, 0.5f) : new Color(0.66f, 0.7f, 0.74f);
                    if (r.name == "SunGlow" || r.name == "MoonDisc" || r.name == "Stars") r.gameObject.SetActive(false);
                }
                var dimmed = new HashSet<Material>();
                foreach (var w in waters) if (w != null && dimmed.Add(w)) w.color = new Color(w.color.r * 0.78f, w.color.g * 0.8f, w.color.b * 0.84f, w.color.a);
            }
            if (weather == Weather.Mist)
            {
                int nm = Quality <= 0 ? 6 : 12;
                for (int i = 0; i < nm; i++)
                {
                    var card = Piece("MistBank", Meshes.Quad(18f, 4.5f, 0f), Unlit(WeatherTex("mist_bank", Soft), new Color(0.92f, 0.9f, 0.88f, 0.22f), 2990), root);
                    card.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    card.transform.position = player.position + Quaternion.Euler(0, i * (360f / nm), 0) * Vector3.forward * Random.Range(12f, 36f);
                    mistCards.Add(card.transform);
                }
            }
            if (weather == Weather.Storm)
            {
                foreach (var l in root.GetComponentsInChildren<Light>(true)) if (l.type == LightType.Directional) { sunLight = l; sunBase = l.intensity; break; }
                ambSky = RenderSettings.ambientSkyColor; ambEq = RenderSettings.ambientEquatorColor; ambGround = RenderSettings.ambientGroundColor;
                boltMat = Unlit(WeatherTex("lightning_bolt", Soft), new Color(0.85f, 0.9f, 1f, 0f), 1002);
                boltCard = Piece("Lightning", Meshes.Quad(230f, 460f, 0.5f), boltMat, root).transform;
                boltTimer = Random.Range(5f, 12f);
            }
        }

        /// <summary>Flat ground-level surfaces get darker and glossier, like wet stone (each material once; districts as they build).</summary>
        void WetSurfaces(Transform root)
        {
            if (!Wet || root == null) return;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var b = r.bounds;
                if (b.min.y > 0.8f || b.size.y > 2.5f || b.size.x + b.size.z < 3f) continue;   // the floor and paving, not walls or props
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || wetDone.Contains(m) || m.shader == RenderKit.SpriteShader) continue;
                    wetDone.Add(m);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", Mathf.Max(m.GetFloat("_Smoothness"), 0.62f));
                    if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", Mathf.Max(m.GetFloat("_Glossiness"), 0.62f));
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * 0.8f);
                    else if (m.HasProperty("_Color")) m.SetColor("_Color", m.GetColor("_Color") * 0.8f);
                }
            }
        }

        void UpdateWeather(float dt)
        {
            if (player == null || cam == null) return;
            var pp = player.position;
            if (rainMesh != null)
            {
                var right = cam.transform.right; right.y = 0; right = right.normalized * 0.018f;
                var slant = new Vector3(0.12f, 0f, 0.05f);
                float len = weather == Weather.Storm ? 0.75f : 0.55f;
                for (int i = 0; i < rainPos.Length; i++)
                {
                    var p = rainPos[i];
                    p.y -= rainSpeed[i] * dt; p.x -= slant.x * rainSpeed[i] * dt * 0.3f;
                    if (p.y < -2f || Mathf.Abs(p.x) > 19f || Mathf.Abs(p.z) > 19f) p = new Vector3(Random.Range(-18f, 18f), Random.Range(10f, 15f), Random.Range(-18f, 18f));
                    rainPos[i] = p;
                    var w = pp + p;
                    var top = w + new Vector3(slant.x, len, slant.z);
                    rainVerts[i * 4] = w - right; rainVerts[i * 4 + 1] = w + right; rainVerts[i * 4 + 2] = top + right; rainVerts[i * 4 + 3] = top - right;
                }
                rainMesh.vertices = rainVerts;
                // under a roof (your room, the halls, the bathhouse): no rain falling inside
                roofTimer -= dt;
                if (roofTimer <= 0f) { roofTimer = 0.3f; underRoof = Physics.Raycast(cam.transform.position + Vector3.up * 0.3f, Vector3.up, 40f); }
                rainShow = Mathf.MoveTowards(rainShow, underRoof ? 0f : 1f, dt * 3f);
                if (rainRenderer != null) rainRenderer.enabled = rainShow > 0.02f;
                // splashes: a few each frame where a drop would land
                splashTimer -= dt;
                float rate = (weather == Weather.Storm ? 60f : 34f) * (splashes.Count / 40f);
                while (splashTimer <= 0f && splashes.Count > 0 && !underRoof)
                {
                    splashTimer += 1f / Mathf.Max(1f, rate);
                    Splash free = null;
                    foreach (var s in splashes) if (s.age > 0.4f) { free = s; break; }
                    if (free == null) break;
                    var from = pp + new Vector3(Random.Range(-12f, 12f), 12f, Random.Range(-12f, 12f));
                    RaycastHit hit;
                    if (!Physics.Raycast(from, Vector3.down, out hit, 30f) || hit.normal.y < 0.6f) continue;
                    free.t.position = hit.point + Vector3.up * 0.03f;
                    free.age = 0f; free.t.gameObject.SetActive(true);
                }
                foreach (var s in splashes)
                {
                    if (s.age > 0.4f) continue;
                    s.age += dt;
                    float k = Mathf.Clamp01(s.age / 0.4f);
                    s.t.localScale = Vector3.one * Mathf.Lerp(0.08f, 0.42f, k);
                    var c = s.m.color; c.a = 0.5f * (1f - k); s.m.color = c;
                    if (s.age > 0.4f) s.t.gameObject.SetActive(false);
                }
            }
            foreach (var m in mistCards)
            {
                var off = m.position - pp; off.y = 0;
                if (off.magnitude > 42f) m.position = pp + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(14f, 30f);
                var p = m.position; p.y = pp.y + 1.2f + Mathf.Sin(Time.time * 0.2f + p.x) * 0.3f; p.x += dt * 0.25f; m.position = p;
                var look = m.position - cam.transform.position; look.y = 0;
                if (look.sqrMagnitude > 0.01f) m.rotation = Quaternion.LookRotation(look);
            }
            if (boltCard != null)
            {
                boltTimer -= dt;
                if (boltTimer <= 0f)
                {
                    boltTimer = Random.Range(7f, 20f);
                    flashT = 0.45f;
                    // thunder follows the flash: a near crack soon after, or a far grumble a few seconds later
                    bool near = Random.value < 0.35f;
                    thunderAt = Time.time + (near ? Random.Range(0.3f, 0.9f) : Random.Range(1.8f, 4f));
                    thunderNear = near;
                    var dir = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
                    boltCard.position = pp + dir * 620f + Vector3.up * 170f;
                    boltCard.rotation = Quaternion.LookRotation(boltCard.position - cam.transform.position);
                }
                if (flashT > 0f)
                {
                    flashT -= dt;
                    // two quick flickers, then a fade
                    float t = 0.45f - flashT;
                    float k = t < 0.06f ? 1f : t < 0.12f ? 0.25f : t < 0.18f ? 0.85f : Mathf.Clamp01(flashT / 0.27f) * 0.6f;
                    var c = boltMat.color; c.a = k * 0.9f; boltMat.color = c;
                    var white = new Color(0.55f, 0.6f, 0.75f) * k;
                    RenderKit.SetAmbient(ambSky + white, ambEq + white * 0.8f, ambGround + white * 0.4f);
                    if (sunLight != null) sunLight.intensity = sunBase + k * 0.9f;
                    if (flashT <= 0f) { RenderKit.SetAmbient(ambSky, ambEq, ambGround); if (sunLight != null) sunLight.intensity = sunBase; c.a = 0f; boltMat.color = c; }
                }
            }
            UpdateWeatherSound(dt);
            UpdateFestivalLanterns(dt);
        }

        // ---------- weather sound (owner's sound brief, 25 Dec: Resources/Audio/Weather) ----------

        AudioSource wxOut, wxIn, wxShot;
        float thunderAt = -1f; bool thunderNear;
        static AudioClip WxClip(string name) { return Resources.Load<AudioClip>("Audio/Weather/" + name); }

        /// <summary>The day's weather loop under the district ambience: light rain or the storm outdoors, muffled rain
        /// under a roof (the two cross-fade as you walk in and out), the hushed dawn for mist; thunder after each flash.</summary>
        void BuildWeatherSound()
        {
            if (world == null || weather == Weather.Clear) return;
            string outKey = weather == Weather.Rain ? "wx_rain_light" : weather == Weather.Storm ? "wx_rain_storm" : "wx_mist_morning";
            wxOut = world.AddComponent<AudioSource>(); wxOut.loop = true; wxOut.playOnAwake = false; wxOut.volume = 0f; wxOut.clip = WxClip(outKey);
            if (wxOut.clip != null) wxOut.Play();
            if (Wet)
            {
                wxIn = world.AddComponent<AudioSource>(); wxIn.loop = true; wxIn.playOnAwake = false; wxIn.volume = 0f; wxIn.clip = WxClip("wx_rain_indoor");
                if (wxIn.clip != null) wxIn.Play();
            }
            wxShot = world.AddComponent<AudioSource>(); wxShot.playOnAwake = false;
        }

        void UpdateWeatherSound(float dt)
        {
            if (wxOut == null) return;
            float sfx = AudioManager.I.SfxVolume;
            // rainShow is 1 outdoors and 0 under a roof; the mist track is mastered quiet, so it plays fuller
            float outdoors = Wet ? rainShow : 1f;
            float full = (weather == Weather.Storm ? 0.6f : weather == Weather.Rain ? 0.5f : 0.9f) * sfx;
            wxOut.volume = full * outdoors;
            if (wxIn != null) wxIn.volume = 0.5f * sfx * (1f - outdoors);
            if (thunderAt > 0f && Time.time >= thunderAt)
            {
                thunderAt = -1f;
                var clip = thunderNear ? WxClip("wx_thunder_near_" + Random.Range(1, 3)) : WxClip("wx_thunder_far_" + Random.Range(1, 4));
                if (clip != null && wxShot != null) wxShot.PlayOneShot(clip, (thunderNear ? 0.8f : 0.6f) * (underRoof ? 0.6f : 1f) * sfx);
            }
        }

        /// <summary>Out in the rain, some steps splash.</summary>
        void PuddleStep(bool run)
        {
            if (!Wet || underRoof || wxShot == null || Random.value > 0.45f) return;
            var clip = WxClip("wx_puddle_step_" + Random.Range(1, 3));
            if (clip == null) return;
            wxShot.pitch = Random.Range(0.92f, 1.08f);
            wxShot.PlayOneShot(clip, (run ? 0.35f : 0.25f) * AudioManager.I.SfxVolume);
        }

        // ---------- the weather icon beside the place name ----------

        Image weatherIcon; Text weatherWord;

        void BuildWeatherIcon(RectTransform placeHolder)
        {
            string key = weather == Weather.Rain ? "rain" : weather == Weather.Storm ? "storm" : weather == Weather.Mist ? "mist" : (tod == Tod.Night || tod == Tod.Dusk ? "clear_night" : "clear_day");
            var spr = Resources.Load<Sprite>("LodgeWeather/weather_" + key);
            if (spr == null) return;
            weatherIcon = UI.Image(placeHolder, Color.white, spr, "Weather");
            weatherIcon.preserveAspect = true; weatherIcon.raycastTarget = false;
            weatherIcon.rectTransform.anchorMin = weatherIcon.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            weatherIcon.rectTransform.sizeDelta = new Vector2(46, 46);
            string word = weather == Weather.Rain ? "Light rain" : weather == Weather.Storm ? "Storm" : weather == Weather.Mist ? "Morning mist" : "Clear";
            weatherWord = UI.Text(weatherIcon.transform, word, 16, UI.GoldLight, TextAnchor.UpperCenter, false, FontStyle.Italic);
            UI.Place(weatherWord.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(160, 22));
            UI.Shadow(weatherWord, 2); weatherWord.raycastTarget = false;
        }

        /// <summary>Keeps the icon just left of the place name (its width changes with the name).</summary>
        void PlaceWeatherIcon()
        {
            if (weatherIcon == null || placeText == null) return;
            float w = Mathf.Min(placeText.preferredWidth, 900f);
            weatherIcon.rectTransform.anchoredPosition = new Vector2(-w * 0.5f - 40f, -26f);
            weatherIcon.enabled = placeText.text.Length > 0;
            if (weatherWord != null) weatherWord.enabled = weatherIcon.enabled;
        }

        // ---------- festival lanterns ----------

        class Floater { public Transform t; public Vector3 home; public float seed; }
        readonly List<Floater> floaters = new List<Floater>();

        /// <summary>On event days: strings of lanterns over the courtyard, and after dark paper lanterns floating on the canal.</summary>
        void BuildFestivalLanterns(Transform ev)
        {
            bool dark = tod == Tod.Night || tod == Tod.Dusk;
            var lanternTex = WeatherTex("festival_lantern", null);       // a painted paper lantern card (else coloured boxes)
            var floatTex = WeatherTex("floating_lantern", null);
            var colours = new[] { C(255, 120, 60), C(255, 196, 70), C(230, 70, 90), C(120, 210, 180) };
            int lights = dark ? (Quality <= 0 ? 0 : Quality == 1 ? 2 : 4) : 0;
            float[] rows = { -12f, -2f, 8f };
            for (int r = 0; r < rows.Length; r++)
            {
                for (int i = 0; i <= 16; i++)
                {
                    float t = i / 16f;
                    var p = new Vector3(Mathf.Lerp(-19.6f, 19.6f, t), 6.2f - Mathf.Sin(t * Mathf.PI) * 1.4f, rows[r]);
                    var col = colours[(i + r) % colours.Length];
                    Material mat;
                    if (lanternTex != null) mat = Unlit(lanternTex, dark ? Color.white : new Color(0.9f, 0.9f, 0.9f), 2460);
                    else { mat = RenderKit.Lit(null, col, 0.2f); RenderKit.Emit(mat, col * (dark ? 1.8f : 0.5f)); }
                    var box = Piece("FestLantern", lanternTex != null ? Meshes.Quad(0.5f, 0.7f, 0.5f) : Meshes.Box(0.32f, 0.4f, 0.32f, 1f), mat, ev);
                    if (lanternTex != null) flames.Add(box.transform);   // a card faces the camera
                    box.transform.position = p;
                    box.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (dark)
                    {
                        var halo = Piece("FestHalo", Meshes.Quad(1.3f, 1.3f, 0.5f), Unlit(Soft, new Color(col.r, col.g, col.b, 0.45f), 3000), ev);
                        halo.transform.position = p; flames.Add(halo.transform);
                        halo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                    if (lights > 0 && i == 8)
                    {
                        lights--;
                        var lg = new GameObject("FestLight"); lg.transform.SetParent(ev, false); lg.transform.position = p + Vector3.down * 0.4f;
                        var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = C(255, 180, 110); l.range = 14f; l.intensity = 1.6f; l.shadows = LightShadows.None;
                    }
                }
                // the cord
                var cord = Piece("FestCord", Meshes.Box(39.2f, 0.03f, 0.03f, 1f), RenderKit.Lit(null, C(60, 40, 30), 0f), ev);
                cord.transform.position = new Vector3(0, 6.35f - 0.7f, rows[r]);
            }
            if (!dark) return;
            // paper lanterns on the canal (x -36..-30) and at the market dock
            int n = Quality <= 0 ? 5 : 10;
            for (int i = 0; i < n; i++)
            {
                var home = i < n - 2 ? new Vector3(-33f + Random.Range(-1.6f, 1.6f), CanalWaterY + 0.08f, Mathf.Lerp(-26f, 26f, i / (float)(n - 3))) : MarketDock + new Vector3(2.5f + i, CanalWaterY + 0.08f, Random.Range(-3f, 3f));
                var col = colours[i % colours.Length];
                var lan = new GameObject("FloatLantern").transform; lan.SetParent(ev, false); lan.position = home;
                Material mat;
                if (floatTex != null) mat = Unlit(floatTex, Color.white, 2460);
                else { mat = RenderKit.Lit(null, col, 0.2f); RenderKit.Emit(mat, col * 1.7f); }
                var shade = Piece("Shade", floatTex != null ? Meshes.Quad(0.5f, 0.5f, 0f) : Meshes.Box(0.26f, 0.28f, 0.26f, 1f), mat, lan); shade.transform.localPosition = new Vector3(0, floatTex != null ? 0f : 0.14f, 0);
                if (floatTex != null) flames.Add(shade.transform);
                shade.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var halo = Piece("Halo", Meshes.Quad(1.2f, 1.2f, 0.5f), Unlit(Soft, new Color(col.r, col.g, col.b, 0.5f), 3000), lan);
                halo.transform.localPosition = new Vector3(0, 0.16f, 0); flames.Add(halo.transform);
                floaters.Add(new Floater { t = lan, home = home, seed = Random.value * 30f });
            }
        }

        void UpdateFestivalLanterns(float dt)
        {
            float t = Time.time;
            foreach (var f in floaters)
            {
                if (f.t == null) continue;
                f.t.position = f.home + new Vector3(Mathf.Sin(t * 0.15f + f.seed) * 0.6f, Mathf.Sin(t * 1.3f + f.seed) * 0.025f, Mathf.Sin(t * 0.07f + f.seed) * 1.5f);
                f.t.rotation = Quaternion.Euler(Mathf.Sin(t * 1.1f + f.seed) * 3f, t * 5f + f.seed * 12f, 0);
            }
        }
    }
}
