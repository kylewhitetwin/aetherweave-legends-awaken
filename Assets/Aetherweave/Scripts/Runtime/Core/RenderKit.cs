using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if AW_URP
using UnityEngine.Rendering.Universal;
#endif

namespace Aetherweave
{
    /// <summary>One place for how the 3D screens (the 3D Lodge and the battle prototype) make materials, light,
    /// shadows, ambient and reflections, so they work under both render pipelines. With URP active (Aetherweave >
    /// Graphics > Switch to URP, which also defines AW_URP) surfaces use URP Lit with smoothness, normal maps and
    /// emission, the water uses the Aetherweave/WaterURP shader, and the camera gets post-processing (a Volume made in
    /// code), SMAA and soft cascaded shadows. Under the built-in pipeline everything falls back to what the game
    /// did before (Legacy Diffuse, Sprites/Default, QualitySettings shadows).</summary>
    public static partial class RenderKit
    {
        /// <summary>True when a render pipeline asset (URP) is active.</summary>
        public static bool Urp { get { return GraphicsSettings.currentRenderPipeline != null; } }

        [AutoStaticsCleanup] static RenderRefs refs; [AutoStaticsCleanup] static bool refsLooked;
        public static RenderRefs Refs
        {
            get
            {
                if (!refsLooked) { refsLooked = true; refs = Resources.Load<RenderRefs>("Render/RenderRefs"); }
                return refs;
            }
        }

        /// <summary>URP with the setup's template materials in place (otherwise the built-in path is used).</summary>
        public static bool Ready { get { return Urp && Refs != null && Refs.lit != null; } }

        [AutoStaticsCleanup] static Shader legacyLit, sprite;
        public static Shader LegacyLit
        {
            get
            {
                if (legacyLit == null) { legacyLit = Shader.Find("Legacy Shaders/Diffuse"); if (legacyLit == null) legacyLit = SpriteShader; }
                return legacyLit;
            }
        }
        public static Shader SpriteShader { get { if (sprite == null) sprite = Shader.Find("Sprites/Default"); return sprite; } }

        // =====================================================================
        // materials
        // =====================================================================

        /// <summary>A lit, opaque surface. smooth 0 = chalky, 0.5 = polished; metal 0..1 (gold leaf ~0.8).
        /// Smoothness and metal only show under URP.</summary>
        public static Material Lit(Texture tex, Color c, float smooth = 0.12f, float metal = 0f)
        {
            Material m;
            if (Ready)
            {
                m = new Material(Refs.lit);
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_Metallic", metal);
            }
            else m = new Material(LegacyLit);
            m.color = c;
            if (tex != null) { m.mainTexture = tex; tex.wrapMode = TextureWrapMode.Repeat; }
            return m;
        }

        /// <summary>Adds a normal map to a Lit material (URP only; no change otherwise).</summary>
        public static void Bump(Material m, Texture normal, float scale = 1f)
        {
            if (m == null || normal == null || !Ready || Refs.litBump == null) return;
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", scale);
            normal.wrapMode = TextureWrapMode.Repeat;
        }

        /// <summary>Makes a Lit material glow (windows, embers, lanterns) under URP; bloom picks the glow up.</summary>
        public static void Emit(Material m, Color glow)
        {
            if (m == null || !Ready || Refs.litEmit == null) return;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", glow);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
        }

        /// <summary>An unlit, alpha-blended material (sky, cut-outs, glows): Sprites/Default in both pipelines.</summary>
        public static Material Unlit(Texture tex, Color c, int queue)
        {
            var m = new Material(SpriteShader);
            m.color = c;
            if (tex != null) m.mainTexture = tex;
            m.renderQueue = queue;
            return m;
        }

        /// <summary>The animated water (URP only; null otherwise, so the caller keeps its old water).
        /// flow is the drift in world x/z (metres a second); calm 0..1 (1 = a still pool).</summary>
        public static Material Water(Texture baseTex, Color shallow, Color deep, Vector2 flow, float waveScale, float calm, int quality)
        {
            if (!Ready || Refs.water == null) return null;
            var m = new Material(Refs.water);
            m.SetTexture("_NormalA", WaterNormals());
            m.SetTexture("_Foam", FoamNoise());
            if (baseTex != null) { m.SetTexture("_BaseMap", baseTex); baseTex.wrapMode = TextureWrapMode.Repeat; }
            m.SetColor("_Shallow", shallow);
            m.SetColor("_Deep", deep);
            m.SetVector("_Flow", new Vector4(flow.x, flow.y, 0f, 0f));
            m.SetFloat("_WaveScale", waveScale);
            m.SetFloat("_Calm", calm);
            m.SetFloat("_Refract", quality >= 1 ? 1f : 0f);
            m.renderQueue = 2501;   // just after the opaque pass, so it can read the scene behind it
            return m;
        }

        // =====================================================================
        // code-made textures
        // =====================================================================

        [AutoStaticsCleanup] static readonly Dictionary<Texture2D, Texture2D> normals = new Dictionary<Texture2D, Texture2D>();

        /// <summary>A normal map from a texture's brightness (bright = raised), for code-made textures that are
        /// readable. Cached per texture. Returns null if the texture can't be read.</summary>
        public static Texture2D NormalFrom(Texture2D src, float strength = 2f)
        {
            if (src == null || !src.isReadable) return null;
            Texture2D n;
            if (normals.TryGetValue(src, out n) && n != null) return n;
            int w = src.width, h = src.height;
            var px = src.GetPixels32();
            if (px == null || px.Length < w * h) return null;
            var height = new float[w * h];
            for (int i = 0; i < w * h; i++) height[i] = (px[i].r * 0.3f + px[i].g * 0.59f + px[i].b * 0.11f) / 255f;
            n = new Texture2D(w, h, TextureFormat.RGBA32, true, true);
            var outPx = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // wraps at the edges, so tiled surfaces have no seams
                    float l = height[y * w + (x + w - 1) % w], r = height[y * w + (x + 1) % w];
                    float d = height[((y + h - 1) % h) * w + x], u = height[((y + 1) % h) * w + x];
                    var v = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                    outPx[y * w + x] = new Color32((byte)((v.x * 0.5f + 0.5f) * 255f), (byte)((v.y * 0.5f + 0.5f) * 255f), (byte)((v.z * 0.5f + 0.5f) * 255f), 255);
                }
            n.SetPixels32(outPx);
            n.wrapMode = TextureWrapMode.Repeat;
            n.filterMode = FilterMode.Trilinear;
            n.anisoLevel = 4;
            n.Apply(true, true);
            normals[src] = n;
            return n;
        }

        [AutoStaticsCleanup] static Texture2D waterNormals, foam;

        /// <summary>A tileable ripple normal map: a sum of waves whose wave numbers are whole, so it repeats seamlessly.</summary>
        public static Texture2D WaterNormals()
        {
            if (waterNormals != null) return waterNormals;
            const int S = 256;
            var rng = new System.Random(4242);
            const int Waves = 28;
            var kx = new float[Waves]; var ky = new float[Waves]; var amp = new float[Waves]; var ph = new float[Waves];
            for (int i = 0; i < Waves; i++)
            {
                int k = 1 + i / 3;                                   // longer waves first, then finer ones
                double a = rng.NextDouble() * System.Math.PI * 2.0;
                kx[i] = Mathf.Round((float)System.Math.Cos(a) * k * 2f);
                ky[i] = Mathf.Round((float)System.Math.Sin(a) * k * 2f);
                if (kx[i] == 0 && ky[i] == 0) kx[i] = 1;
                amp[i] = 1f / (1f + k * 0.9f);
                ph[i] = (float)(rng.NextDouble() * System.Math.PI * 2.0);
            }
            var px = new Color32[S * S];
            float twoPi = Mathf.PI * 2f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)S, v = y / (float)S, gx = 0f, gy = 0f;
                    for (int i = 0; i < Waves; i++)
                    {
                        float c = Mathf.Cos(twoPi * (kx[i] * u + ky[i] * v) + ph[i]) * amp[i];
                        gx += c * kx[i]; gy += c * ky[i];
                    }
                    var nrm = new Vector3(-gx * 0.045f, -gy * 0.045f, 1f).normalized;
                    px[y * S + x] = new Color32((byte)((nrm.x * 0.5f + 0.5f) * 255f), (byte)((nrm.y * 0.5f + 0.5f) * 255f), (byte)((nrm.z * 0.5f + 0.5f) * 255f), 255);
                }
            waterNormals = new Texture2D(S, S, TextureFormat.RGBA32, true, true);
            waterNormals.SetPixels32(px);
            waterNormals.wrapMode = TextureWrapMode.Repeat;
            waterNormals.filterMode = FilterMode.Trilinear;
            waterNormals.anisoLevel = 4;
            waterNormals.Apply(true, true);
            return waterNormals;
        }

        /// <summary>A tileable blotchy noise for foam (white = foam).</summary>
        public static Texture2D FoamNoise()
        {
            if (foam != null) return foam;
            const int S = 128;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = Tile(x, y, S, 6f, 3.1f) * 0.6f + Tile(x, y, S, 14f, 7.7f) * 0.4f;
                    byte b = (byte)(Mathf.Clamp01((n - 0.38f) * 2.4f) * 255f);
                    px[y * S + x] = new Color32(b, b, b, 255);
                }
            foam = new Texture2D(S, S, TextureFormat.RGBA32, true, true);
            foam.SetPixels32(px);
            foam.wrapMode = TextureWrapMode.Repeat;
            foam.Apply(true, true);
            return foam;
        }

        static float Tile(int x, int y, int size, float freq, float seed)
        {
            float fx = x / (float)size * freq, fy = y / (float)size * freq, u = x / (float)size, v = y / (float)size;
            float a = Mathf.PerlinNoise(seed + fx, seed * 1.37f + fy), b = Mathf.PerlinNoise(seed + fx - freq, seed * 1.37f + fy);
            float c = Mathf.PerlinNoise(seed + fx, seed * 1.37f + fy - freq), d = Mathf.PerlinNoise(seed + fx - freq, seed * 1.37f + fy - freq);
            return Mathf.Clamp01(0.5f + (Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v) - 0.5f) * 1.5f);
        }

        // =====================================================================
        // sky, ambient and reflections
        // =====================================================================

        /// <summary>A small cubemap of the sky (zenith to horizon, ground below, a glow towards the sun), used as the
        /// reflection on glossy surfaces and the water. sunDir points from the scene towards the sun.</summary>
        public static Cubemap SkyCube(Color zenith, Color horizon, Color ground, Vector3 sunDir, Color sun)
        {
            const int S = 32;
            var cube = new Cubemap(S, TextureFormat.RGBA32, true);
            sunDir = sunDir.normalized;
            var faces = new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY, CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ };
            var px = new Color[S * S];
            foreach (var f in faces)
            {
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        // cubemap faces are stored from the top row down
                        float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                        Vector3 d;
                        switch (f)
                        {
                            case CubemapFace.PositiveX: d = new Vector3(1f, -v, -u); break;
                            case CubemapFace.NegativeX: d = new Vector3(-1f, -v, u); break;
                            case CubemapFace.PositiveY: d = new Vector3(u, 1f, v); break;
                            case CubemapFace.NegativeY: d = new Vector3(u, -1f, -v); break;
                            case CubemapFace.PositiveZ: d = new Vector3(u, -v, 1f); break;
                            default: d = new Vector3(-u, -v, -1f); break;
                        }
                        d.Normalize();
                        Color c;
                        if (d.y >= 0f) c = Color.Lerp(horizon, zenith, Mathf.Pow(d.y, 0.55f));
                        else c = Color.Lerp(horizon, ground, Mathf.Clamp01(-d.y * 4f));
                        float s = Mathf.Max(0f, Vector3.Dot(d, sunDir));
                        c += sun * (Mathf.Pow(s, 400f) * 3f + Mathf.Pow(s, 24f) * 0.45f + Mathf.Pow(s, 4f) * 0.12f);
                        c.a = 1f;
                        px[y * S + x] = c;
                    }
                cube.SetPixels(px, f);
            }
            cube.Apply(true);
            return cube;
        }

        /// <summary>Hemispheric ambient light: sky from above, equator from the sides, ground from below.</summary>
        public static void SetAmbient(Color sky, Color equator, Color ground)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.ambientLight = equator;
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(equator);
            sh.AddDirectionalLight(Vector3.up, sky - equator, 1f);
            sh.AddDirectionalLight(Vector3.down, ground - equator, 1f);
            RenderSettings.ambientProbe = sh;
        }

        /// <summary>Uses the cubemap as the reflection for every glossy surface.</summary>
        public static void SetReflection(Cubemap cube, float intensity = 1f)
        {
            if (cube == null) return;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = cube;
            RenderSettings.reflectionIntensity = intensity;
            Shader.SetGlobalTexture("_AwSkyCube", cube);
        }

        // =====================================================================
        // shadows, camera, post-processing
        // =====================================================================

        /// <summary>Sun (or moon) shadows by graphics quality: none on Low (or battery saver), hard and near on
        /// Medium, soft, far and cascaded on High.</summary>
        public static void SunShadows(Light sun, int quality, bool batterySaver, float strength)
        {
            bool on = quality >= 1 && !batterySaver;
            if (sun != null)
            {
                sun.shadows = !on ? LightShadows.None : quality >= 2 ? LightShadows.Soft : LightShadows.Hard;
                sun.shadowStrength = strength;
            }
#if AW_URP
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                if (on) { urp.shadowDistance = quality >= 2 ? 90f : 50f; urp.shadowCascadeCount = quality >= 2 ? 4 : 2; }
                if (sun != null)
                {
                    var ld = sun.GetComponent<UniversalAdditionalLightData>();
                    if (ld == null) ld = sun.gameObject.AddComponent<UniversalAdditionalLightData>();
                    ld.softShadowQuality = quality >= 2 ? SoftShadowQuality.High : SoftShadowQuality.Medium;
                }
                return;
            }
#endif
            if (on)
            {
                QualitySettings.shadows = quality >= 2 ? UnityEngine.ShadowQuality.All : UnityEngine.ShadowQuality.HardOnly;
                QualitySettings.shadowDistance = quality >= 2 ? 70f : 40f;
                QualitySettings.shadowCascades = quality >= 2 ? 2 : 1;
                QualitySettings.shadowResolution = quality >= 2 ? UnityEngine.ShadowResolution.VeryHigh : UnityEngine.ShadowResolution.High;
                if (sun != null) { sun.shadowBias = 0.06f; sun.shadowNormalBias = 0.5f; }
            }
            else QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
        }

        /// <summary>Turns on the camera's URP extras for a 3D screen: post-processing, anti-aliasing, and the depth
        /// and colour textures the water reads. quality 0 = none of it.</summary>
        public static void CameraFX(Camera cam, int quality, bool water)
        {
            if (cam == null) return;
            cam.allowHDR = quality >= 1;
#if AW_URP
            if (!Urp) return;
            var d = cam.GetComponent<UniversalAdditionalCameraData>();
            if (d == null) d = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            d.renderPostProcessing = quality >= 1;
            d.antialiasing = quality >= 2 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : quality == 1 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
            d.antialiasingQuality = AntialiasingQuality.High;
            d.requiresDepthOption = water ? CameraOverrideOption.On : CameraOverrideOption.Off;
            d.requiresColorOption = water && quality >= 1 ? CameraOverrideOption.On : CameraOverrideOption.Off;
            d.renderShadows = quality >= 1;
            SetAO(quality >= 2);
#endif
        }

        /// <summary>Switches the renderer's ambient occlusion feature on or off (URP, when the setup added it).</summary>
        public static void SetAO(bool on)
        {
#if AW_URP
            if (Refs == null) return;
            var f = Refs.ssao as ScriptableRendererFeature;
            if (f != null) f.SetActive(on);
#endif
        }

        /// <summary>The look of a scene's colour grade.</summary>
        public class Grade
        {
            public float exposure, contrast = 10f, saturation = 8f, temperature, tint;
            public float bloom = 0.6f, bloomThreshold = 0.95f, vignette = 0.22f;
            public Color filter = Color.white, splitShadows = new Color(0.5f, 0.5f, 0.5f), splitHighlights = new Color(0.5f, 0.5f, 0.5f);
            public float splitBalance;
        }

        /// <summary>A global post-processing volume (URP, quality 1+): neutral tonemapping, colour grade, split toning,
        /// bloom (soft on High) and a vignette. Returns the profile so the screen can destroy it; null otherwise.</summary>
        public static ScriptableObject PostFX(Transform root, Grade g, int quality)
        {
#if AW_URP
            if (!Urp || quality < 1 || g == null) return null;
            var go = new GameObject("PostFX");
            go.transform.SetParent(root, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 50f; vol.weight = 1f;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            p.name = "AwPostFX";
            vol.sharedProfile = p;
            var tm = p.Add<Tonemapping>(false); tm.mode.Override(TonemappingMode.Neutral);
            var ca = p.Add<ColorAdjustments>(false);
            ca.postExposure.Override(g.exposure); ca.contrast.Override(g.contrast); ca.saturation.Override(g.saturation); ca.colorFilter.Override(g.filter);
            var wb = p.Add<WhiteBalance>(false); wb.temperature.Override(g.temperature); wb.tint.Override(g.tint);
            var st = p.Add<SplitToning>(false); st.shadows.Override(g.splitShadows); st.highlights.Override(g.splitHighlights); st.balance.Override(g.splitBalance);
            var bl = p.Add<Bloom>(false);
            bl.intensity.Override(g.bloom); bl.threshold.Override(g.bloomThreshold); bl.scatter.Override(0.72f);
            bl.highQualityFiltering.Override(quality >= 2);
            var vg = p.Add<Vignette>(false); vg.intensity.Override(g.vignette); vg.smoothness.Override(0.45f);
            return p;
#else
            return null;
#endif
        }

        /// <summary>Renders a camera into its render texture (the battle floor reflections). URP needs a render
        /// request; the built-in pipeline renders directly.</summary>
        public static void RenderTo(Camera c, RenderTexture rt)
        {
            if (c == null || rt == null) return;
#if AW_URP
            if (Urp)
            {
                var req = new UniversalRenderPipeline.SingleCameraRequest();
                req.destination = rt;
                if (RenderPipeline.SupportsRenderRequest(c, req)) { RenderPipeline.SubmitRenderRequest(c, req); return; }
                return;
            }
#endif
            c.Render();
        }

        // =====================================================================
        // saving and restoring what a 3D screen changes
        // =====================================================================

        /// <summary>Everything global a 3D screen changes (ambient, reflections, fog, shadows, pipeline and camera
        /// settings), captured on entering and put back on leaving.</summary>
        public class SceneState
        {
            AmbientMode ambientMode; Color ambientLight, sky, equator, ground; SphericalHarmonicsL2 probe;
            DefaultReflectionMode reflMode; Texture reflTex; float reflIntensity;
            bool fog; Color fogColor; FogMode fogMode; float fogStart, fogEnd;
            int pixelLights; UnityEngine.ShadowQuality shadows; UnityEngine.ShadowResolution shadowRes; float shadowDist; int shadowCasc;
            Camera cam; bool hdr;
#if AW_URP
            bool urpSaved; float urpShadowDist; int urpCasc;
            bool camSaved, post, camShadows; AntialiasingMode aa; AntialiasingQuality aaQ; CameraOverrideOption depth, color;
#endif

            public static SceneState Capture(Camera cam)
            {
                var s = new SceneState();
                s.ambientMode = RenderSettings.ambientMode; s.ambientLight = RenderSettings.ambientLight;
                s.sky = RenderSettings.ambientSkyColor; s.equator = RenderSettings.ambientEquatorColor; s.ground = RenderSettings.ambientGroundColor;
                s.probe = RenderSettings.ambientProbe;
                s.reflMode = RenderSettings.defaultReflectionMode; s.reflTex = RenderSettings.customReflectionTexture; s.reflIntensity = RenderSettings.reflectionIntensity;
                s.fog = RenderSettings.fog; s.fogColor = RenderSettings.fogColor; s.fogMode = RenderSettings.fogMode;
                s.fogStart = RenderSettings.fogStartDistance; s.fogEnd = RenderSettings.fogEndDistance;
                s.pixelLights = QualitySettings.pixelLightCount; s.shadows = QualitySettings.shadows; s.shadowRes = QualitySettings.shadowResolution;
                s.shadowDist = QualitySettings.shadowDistance; s.shadowCasc = QualitySettings.shadowCascades;
                s.cam = cam;
                if (cam != null) s.hdr = cam.allowHDR;
#if AW_URP
                var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if (urp != null) { s.urpSaved = true; s.urpShadowDist = urp.shadowDistance; s.urpCasc = urp.shadowCascadeCount; }
                var d = cam != null ? cam.GetComponent<UniversalAdditionalCameraData>() : null;
                if (d != null)
                {
                    s.camSaved = true; s.post = d.renderPostProcessing; s.aa = d.antialiasing; s.aaQ = d.antialiasingQuality;
                    s.depth = d.requiresDepthOption; s.color = d.requiresColorOption; s.camShadows = d.renderShadows;
                }
#endif
                return s;
            }

            public void Restore()
            {
                RenderSettings.ambientMode = ambientMode; RenderSettings.ambientLight = ambientLight;
                RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = equator; RenderSettings.ambientGroundColor = ground;
                RenderSettings.ambientProbe = probe;
                RenderSettings.defaultReflectionMode = reflMode; RenderSettings.customReflectionTexture = reflTex; RenderSettings.reflectionIntensity = reflIntensity;
                RenderSettings.fog = fog; RenderSettings.fogColor = fogColor; RenderSettings.fogMode = fogMode;
                RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
                QualitySettings.pixelLightCount = pixelLights; QualitySettings.shadows = shadows; QualitySettings.shadowResolution = shadowRes;
                QualitySettings.shadowDistance = shadowDist; QualitySettings.shadowCascades = shadowCasc;
                if (cam != null) cam.allowHDR = hdr;
#if AW_URP
                var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if (urp != null && urpSaved) { urp.shadowDistance = urpShadowDist; urp.shadowCascadeCount = urpCasc; }
                SetAO(false);
                var d = cam != null ? cam.GetComponent<UniversalAdditionalCameraData>() : null;
                if (d != null)
                {
                    if (camSaved)
                    {
                        d.renderPostProcessing = post; d.antialiasing = aa; d.antialiasingQuality = aaQ;
                        d.requiresDepthOption = depth; d.requiresColorOption = color; d.renderShadows = camShadows;
                    }
                    else { d.renderPostProcessing = false; d.antialiasing = AntialiasingMode.None; d.requiresDepthOption = CameraOverrideOption.Off; d.requiresColorOption = CameraOverrideOption.Off; }
                }
#endif
            }
        }
    }
}
