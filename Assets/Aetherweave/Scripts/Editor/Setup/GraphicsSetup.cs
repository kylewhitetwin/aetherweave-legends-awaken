using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
#if AW_URP
using UnityEngine.Rendering.Universal;
#endif

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// Moves the game to the Universal Render Pipeline and back.
    /// Aetherweave > Graphics > Switch to URP: installs the URP package (first time), defines AW_URP so the game's
    ///   URP code compiles, then (after Unity recompiles, automatically) makes Settings/URP/AW_URP.asset with its
    ///   renderer (Forward, ambient occlusion), the template materials and RenderRefs in Resources/Render, normal maps
    ///   for the 3D Lodge's painted textures, and makes URP the active pipeline. Safe to run again.
    /// Aetherweave > Graphics > Switch back to Built-in: makes the built-in pipeline active again and removes AW_URP
    ///   (the URP files stay, so switching back to URP is quick).
    /// Aetherweave > Graphics > Make Lodge Normal Maps: (re)makes nrm_*.png beside the 3D Lodge's tex_*.png.
    /// The UI and 2D screens draw the same under both; the 3D Lodge and the battle prototype use RenderKit.
    /// </summary>
    [InitializeOnLoad]
    public static class GraphicsSetup
    {
        const string Package = "com.unity.render-pipelines.universal";
        const string Define = "AW_URP";
        const string ContinueKey = "aw.urp.continue";
        const string SettingsFolder = "Assets/Aetherweave/Settings/URP";
        const string RenderFolder = "Assets/Aetherweave/Resources/Render";
        const string ShaderFolder = "Assets/Aetherweave/Resources/Shaders/URP";
        const string LodgeTextures = "Assets/Aetherweave/Resources/Textures/Lodge3D";
        const string AssetPath = SettingsFolder + "/AW_URP.asset";
        const string RendererPath = SettingsFolder + "/AW_URP_Renderer.asset";

        static readonly NamedBuildTarget[] Targets = { NamedBuildTarget.Android, NamedBuildTarget.Standalone };

        static GraphicsSetup()
        {
            if (SessionState.GetBool(ContinueKey, false)) EditorApplication.delayCall += Continue;
        }

        [MenuItem("Aetherweave/Graphics/Switch to URP", false, 300)]
        public static void SwitchToUrp()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Aetherweave", "Stop Play mode first.", "OK"); return; }
            if (!PackageInstalled())
            {
                if (!EditorUtility.DisplayDialog("Aetherweave: Switch to URP",
                    "This installs Unity's Universal Render Pipeline package, then sets the game up to use it.\n\n" +
                    "Unity will import and recompile a couple of times (a few minutes). The setup carries on by itself; " +
                    "a message says when it's done. You can switch back with Aetherweave > Graphics > Switch back to Built-in.",
                    "Install URP", "Cancel")) return;
                SessionState.SetBool(ContinueKey, true);
                var req = UnityEditor.PackageManager.Client.Add(Package);
                EditorApplication.CallbackFunction poll = null;
                poll = () =>
                {
                    if (!req.IsCompleted) return;
                    EditorApplication.update -= poll;
                    EditorUtility.ClearProgressBar();
                    if (req.Status == UnityEditor.PackageManager.StatusCode.Success)
                    {
                        Debug.Log("Aetherweave: URP " + req.Result.version + " installed.");
                        AddDefine();
                    }
                    else
                    {
                        SessionState.SetBool(ContinueKey, false);
                        EditorUtility.DisplayDialog("Aetherweave", "Couldn't install URP:\n\n" + (req.Error != null ? req.Error.message : "unknown error"), "OK");
                    }
                };
                EditorUtility.DisplayProgressBar("Aetherweave", "Installing the Universal Render Pipeline…", 0.3f);
                EditorApplication.update += poll;
                return;
            }
            if (!HasDefine())
            {
                SessionState.SetBool(ContinueKey, true);
                AddDefine();   // Unity recompiles, then Continue() runs the setup
                return;
            }
            Setup();
        }

        static void Continue()
        {
            if (!SessionState.GetBool(ContinueKey, false)) return;
            EditorUtility.ClearProgressBar();
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Continue; return; }
            if (!PackageInstalled()) return;                         // still importing; the next reload calls again
            if (!HasDefine()) { AddDefine(); return; }
#if AW_URP
            SessionState.SetBool(ContinueKey, false);
            Setup();
#endif
        }

        [MenuItem("Aetherweave/Graphics/Switch back to Built-in", false, 301)]
        public static void SwitchToBuiltIn()
        {
            if (!EditorUtility.DisplayDialog("Aetherweave", "Use the built-in render pipeline again? The URP files stay in the project, so you can switch back.", "Switch back", "Cancel")) return;
            SessionState.SetBool(ContinueKey, false);
            GraphicsSettings.defaultRenderPipeline = null;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = null; }
            QualitySettings.SetQualityLevel(current, false);
            AssetDatabase.SaveAssets();
            RemoveDefine();
            EditorUtility.DisplayDialog("Aetherweave", "Back on the built-in pipeline. Unity recompiles now.", "OK");
        }

        [MenuItem("Aetherweave/Graphics/Make Lodge Normal Maps", false, 320)]
        public static void MakeLodgeNormalsMenu()
        {
            int made = MakeLodgeNormals(true);
            EditorUtility.DisplayDialog("Aetherweave", made + " normal map(s) made in " + LodgeTextures + ".", "OK");
        }

        // ---------------------------------------------------------------------

        static bool PackageInstalled() { return UnityEditor.PackageManager.PackageInfo.FindForPackageName(Package) != null; }

        static bool HasDefine()
        {
            foreach (var d in PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Split(';')) if (d.Trim() == Define) return true;
            return false;
        }

        static void AddDefine()
        {
            foreach (var t in Targets)
            {
                var list = new List<string>(PlayerSettings.GetScriptingDefineSymbols(t).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
                if (!list.Contains(Define)) { list.Add(Define); PlayerSettings.SetScriptingDefineSymbols(t, string.Join(";", list.ToArray())); }
            }
        }

        static void RemoveDefine()
        {
            foreach (var t in Targets)
            {
                var list = new List<string>(PlayerSettings.GetScriptingDefineSymbols(t).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
                if (list.Remove(Define)) PlayerSettings.SetScriptingDefineSymbols(t, string.Join(";", list.ToArray()));
            }
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Sets a serialized field by name if it exists; notes it otherwise (URP renames fields now and then).</summary>
        static void Set(SerializedObject so, string name, object value, List<string> notes)
        {
            var p = so.FindProperty(name);
            if (p == null) { notes.Add("no field " + name + " on " + so.targetObject.name); return; }
            if (value is bool) p.boolValue = (bool)value;
            else if (value is int) p.intValue = (int)value;
            else if (value is float) p.floatValue = (float)value;
            else if (value is UnityEngine.Object) p.objectReferenceValue = (UnityEngine.Object)value;
        }

#if AW_URP
        static void Setup()
        {
            var notes = new List<string>();
            try
            {
                EditorUtility.DisplayProgressBar("Aetherweave", "Setting up URP…", 0.1f);
                Folder(SettingsFolder); Folder(RenderFolder);
                AssetDatabase.ImportAsset(ShaderFolder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);

                // the renderer: Forward (up to 8 lights a surface, like before), post-processing, ambient occlusion
                var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
                if (rd == null)
                {
                    rd = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(rd, RendererPath);
                }
                if (rd.postProcessData == null)
                {
                    rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/" + Package + "/Runtime/Data/PostProcessData.asset");
                    if (rd.postProcessData == null) notes.Add("post-processing data not found: set it on " + RendererPath);
                }
                var rso = new SerializedObject(rd);
                Set(rso, "m_RenderingMode", 0, notes);
                rso.ApplyModifiedProperties();
                var ssao = EnsureSSAO(rd, notes);
                EditorUtility.SetDirty(rd);

                // the pipeline asset
                EditorUtility.DisplayProgressBar("Aetherweave", "Pipeline asset…", 0.3f);
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetPath);
                if (asset == null)
                {
                    asset = UniversalRenderPipelineAsset.Create(rd);
                    AssetDatabase.CreateAsset(asset, AssetPath);
                }
                var so = new SerializedObject(asset);
                Set(so, "m_SupportsHDR", true, notes);
                Set(so, "m_MSAA", 4, notes);
                Set(so, "m_RenderScale", 1f, notes);
                Set(so, "m_RequireDepthTexture", false, notes);      // the 3D Lodge camera asks for these itself
                Set(so, "m_RequireOpaqueTexture", false, notes);
                Set(so, "m_MainLightRenderingMode", 1, notes);
                Set(so, "m_MainLightShadowsSupported", true, notes);
                Set(so, "m_MainLightShadowmapResolution", 2048, notes);
                Set(so, "m_AdditionalLightsRenderingMode", 1, notes);
                Set(so, "m_AdditionalLightsPerObjectLimit", 8, notes);
                Set(so, "m_AdditionalLightShadowsSupported", false, notes);
                Set(so, "m_ShadowDistance", 70f, notes);
                Set(so, "m_ShadowCascadeCount", 2, notes);
                Set(so, "m_SoftShadowsSupported", true, notes);
                Set(so, "m_UseSRPBatcher", true, notes);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(asset);

                // template materials (so builds keep URP Lit's variants and the water shader) and RenderRefs
                EditorUtility.DisplayProgressBar("Aetherweave", "Materials…", 0.5f);
                var refs = AssetDatabase.LoadAssetAtPath<RenderRefs>(RenderFolder + "/RenderRefs.asset");
                if (refs == null) { refs = ScriptableObject.CreateInstance<RenderRefs>(); AssetDatabase.CreateAsset(refs, RenderFolder + "/RenderRefs.asset"); }
                var lit = Shader.Find("Universal Render Pipeline/Lit");
                if (lit == null) notes.Add("URP Lit shader not found");
                refs.lit = Template("AW_Lit", lit, null);
                var flat = FlatNormal();
                refs.litBump = Template("AW_LitBump", lit, m => { m.SetTexture("_BumpMap", flat); m.EnableKeyword("_NORMALMAP"); });
                refs.litEmit = Template("AW_LitEmit", lit, m =>
                {
                    m.SetColor("_EmissionColor", new Color(1f, 0.6f, 0.3f));
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                    m.EnableKeyword("_EMISSION");
                });
                // cut-out leaves: nothing else in the project uses URP Lit's alpha clip, so without this material a build drops it
                // and every plant shows as a black square on the phone (Kyle, 27 Dec)
                Template("AW_LitCut", lit, m =>
                {
                    m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.45f); m.SetFloat("_Cull", 0f);
                    m.EnableKeyword("_ALPHATEST_ON"); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = 2450;
                });
                var water = Shader.Find("Aetherweave/WaterURP");
                if (water == null) notes.Add("Aetherweave/WaterURP shader didn't import");
                refs.water = water != null ? Template("AW_Water", water, null) : null;
                var refl = Shader.Find("Aetherweave/PlanarReflectionURP");
                refs.reflect = refl != null ? Template("AW_Reflect", refl, null) : null;
                refs.ssao = ssao;
                EditorUtility.SetDirty(refs);

                // normal maps for the 3D Lodge's painted textures
                EditorUtility.DisplayProgressBar("Aetherweave", "Normal maps…", 0.7f);
                int normalsMade = MakeLodgeNormals(false);

                // make it the active pipeline (every quality level uses the default)
                GraphicsSettings.defaultRenderPipeline = asset;
                int current = QualitySettings.GetQualityLevel();
                for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = null; }
                QualitySettings.SetQualityLevel(current, false);
                AssetDatabase.SaveAssets();
                EditorUtility.ClearProgressBar();

                string msg = "URP is on.\n\n" +
                             "Pipeline: " + AssetPath + "\n" +
                             "Ambient occlusion: " + (ssao != null ? "added (on at High graphics quality)" : "not added") + "\n" +
                             "Lodge normal maps made: " + normalsMade + "\n\n" +
                             "Press Play and open the 3D Lodge. If anything looks pink or broken, send a screenshot and the red Console lines.";
                if (notes.Count > 0) msg += "\n\nNotes:\n- " + string.Join("\n- ", notes.ToArray());
                Debug.Log("Aetherweave: " + msg.Replace("\n\n", "\n"));
                EditorUtility.DisplayDialog("Aetherweave: Switch to URP", msg, "OK");
            }
            catch (Exception e)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Aetherweave", "The URP setup stopped with an error (see the Console):\n\n" + e.Message, "OK");
            }
        }

        /// <summary>Adds URP's Screen Space Ambient Occlusion to the renderer (the class is internal, so by name).</summary>
        static ScriptableRendererFeature EnsureSSAO(UniversalRendererData rd, List<string> notes)
        {
            foreach (var f in rd.rendererFeatures) if (f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion") return f;
            var type = typeof(ScriptableRendererFeature).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
            if (type == null) { notes.Add("ambient occlusion feature not found in this URP version"); return null; }
            var feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type);
            feature.name = "ScreenSpaceAmbientOcclusion";
            AssetDatabase.AddObjectToAsset(feature, rd);
            rd.rendererFeatures.Add(feature);
            // the renderer keeps a list of its features' file ids beside the list itself
            string guid; long localId;
            var so = new SerializedObject(rd);
            var map = so.FindProperty("m_RendererFeatureMap");
            if (map != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out guid, out localId))
            {
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
                so.ApplyModifiedProperties();
            }
            // gentle, cheap settings: half resolution, depth only, a radius in metres that suits buildings
            var fso = new SerializedObject(feature);
            Set(fso, "m_Settings.Intensity", 1.1f, notes);
            Set(fso, "m_Settings.Radius", 0.35f, notes);
            Set(fso, "m_Settings.DirectLightingStrength", 0.2f, notes);
            Set(fso, "m_Settings.Downsample", true, notes);
            fso.ApplyModifiedProperties();
            feature.SetActive(false);   // RenderKit turns it on in the 3D screens at High quality
            EditorUtility.SetDirty(rd);
            return feature;
        }

        static Material Template(string name, Shader shader, Action<Material> extra)
        {
            if (shader == null) return null;
            string path = RenderFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            else m.shader = shader;
            if (extra != null) extra(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D FlatNormal()
        {
            string path = RenderFolder + "/AW_FlatNormal.png";
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t != null) return t;
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            var px = new Color32[64];
            for (int i = 0; i < 64; i++) px[i] = new Color32(128, 128, 255, 255);
            tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
#else
        static void Setup()
        {
            SessionState.SetBool(ContinueKey, true);
            Debug.Log("Aetherweave: waiting for Unity to recompile with AW_URP before finishing the URP setup.");
        }
#endif

        /// <summary>The lodge surfaces that take a normal map (LodgeCityScreen.Surface's names, and the palace's carved stone).</summary>
        static readonly string[] NormalMapped = { "stone_block_wall", "temple_stone_dark", "plaza_stone", "stone_paving", "plaster_wall", "fret_trim",
                                                   "roof_red", "gold_leaf", "wood_planks", "banner_fabric_red", "door_wood_carved", "grass_chinampa", "stone_relief",
                                                   "farm_wattle", "farm_soil", "farm_thatch" };   // the farm's surfaces (23 Dec)

        /// <summary>Makes nrm_&lt;name&gt;.png (a normal map from the picture's brightness, wrapping at the edges) for every
        /// tex_&lt;name&gt;.png in the 3D Lodge's texture folder. Existing ones are kept unless redo.</summary>
        static int MakeLodgeNormals(bool redo)
        {
            if (!Directory.Exists(LodgeTextures)) return 0;
            int made = 0;
            foreach (var file in Directory.GetFiles(LodgeTextures, "tex_*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(file).Substring(4);
                if (System.Array.IndexOf(NormalMapped, name) < 0) continue;   // only surfaces that use one (each adds to the build)
                string outPath = LodgeTextures + "/nrm_" + name + ".png";
                if (!redo && File.Exists(outPath)) continue;
                var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!src.LoadImage(File.ReadAllBytes(file))) { UnityEngine.Object.DestroyImmediate(src); continue; }
                int w = src.width, h = src.height;
                var px = src.GetPixels32();
                var hgt = new float[w * h];
                for (int i = 0; i < w * h; i++) hgt[i] = (px[i].r * 0.3f + px[i].g * 0.59f + px[i].b * 0.11f) / 255f;
                // a little blur first, so paint strokes read as relief rather than noise
                var blur = new float[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float s = 0f;
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++) s += hgt[((y + dy + h) % h) * w + (x + dx + w) % w];
                        blur[y * w + x] = s / 9f;
                    }
                float k = 3.0f * Mathf.Max(1f, w / 512f);
                var outPx = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float l = blur[y * w + (x + w - 1) % w], r = blur[y * w + (x + 1) % w];
                        float d = blur[((y + h - 1) % h) * w + x], u = blur[((y + 1) % h) * w + x];
                        var n = new Vector3((l - r) * k, (d - u) * k, 1f).normalized;
                        outPx[y * w + x] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255f), (byte)((n.y * 0.5f + 0.5f) * 255f), (byte)((n.z * 0.5f + 0.5f) * 255f), 255);
                    }
                var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                outTex.SetPixels32(outPx); outTex.Apply();
                File.WriteAllBytes(outPath, outTex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(outTex); UnityEngine.Object.DestroyImmediate(src);
                AssetDatabase.ImportAsset(outPath);
                var imp = AssetImporter.GetAtPath(outPath) as TextureImporter;
                if (imp != null) { imp.textureType = TextureImporterType.NormalMap; imp.wrapMode = TextureWrapMode.Repeat; imp.anisoLevel = 4; imp.SaveAndReimport(); }
                made++;
            }
            return made;
        }
    }
}
