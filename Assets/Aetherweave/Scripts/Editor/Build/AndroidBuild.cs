using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// Android (APK) build support.
    /// Aetherweave > Android > Apply Android Settings: sets the package ID, landscape-only orientation,
    ///   IL2CPP + ARM64 (needed by modern phones) and the version code.
    /// Aetherweave > Android > Build APK: applies the settings, switches to Android if needed and
    ///   builds Builds/Android/Aetherweave-&lt;version&gt;.apk, which can be copied to a phone and installed.
    /// Needs the "Android Build Support" module (with OpenJDK and Android SDK &amp; NDK Tools) in Unity Hub.
    /// </summary>
    [InitializeOnLoad]
    public static class AndroidBuild
    {
        const string PreviewKey = "Aetherweave.PreviewPhone";
        const string PreviewMenu = "Aetherweave/Android/Preview Phone Layout";

        static AndroidBuild() { UI.ForcePhone = EditorPrefs.GetBool(PreviewKey, false); }

        /// <summary>Plays in the editor with the phone layout: bigger text and tabs, touch wording, Back asks to quit.</summary>
        [MenuItem(PreviewMenu, false, 202)]
        static void TogglePreview()
        {
            bool on = !EditorPrefs.GetBool(PreviewKey, false);
            EditorPrefs.SetBool(PreviewKey, on);
            UI.ForcePhone = on;
            if (EditorApplication.isPlaying) Debug.Log("Aetherweave: phone layout preview " + (on ? "on" : "off") + ". Screens built from now on use it; restart Play mode for the top bar.");
        }

        [MenuItem(PreviewMenu, true)]
        static bool TogglePreviewCheck() { Menu.SetChecked(PreviewMenu, EditorPrefs.GetBool(PreviewKey, false)); return true; }

        public const string PackageId = "com.aetherweave.legendsawaken";
        public const string CompanyName = "Aetherweave";
        public const string ProductName = "Sunweaver";   // the app name on the phone (owner, 20 Dec); the package ID stays so installs update
        const string ScenePath = "Assets/Aetherweave/Scenes/Main.unity";
        const string OutputFolder = "Builds/Android";
        /// <summary>The launcher icon: the featured hero's face (Tools/art/draw_icons.py makes it).</summary>
        public const string AppIconPath = "Assets/Aetherweave/Art/AppIcon/app_icon.png";
        /// <summary>Android adaptive icon layers (Android 8+): a blurred backdrop, and Tezca's face in a gold ring inside the safe zone.</summary>
        public const string AppIconBgPath = "Assets/Aetherweave/Art/AppIcon/app_icon_bg.png";
        public const string AppIconFgPath = "Assets/Aetherweave/Art/AppIcon/app_icon_fg.png";
        /// <summary>The monochrome layer Android 13+ tints for themed icons (Unity 6.7 requires it on adaptive icons).</summary>
        public const string AppIconMonoPath = "Assets/Aetherweave/Art/AppIcon/app_icon_mono.png";
        /// <summary>The game version. Builds never go below it (Unity can keep an older value in memory).</summary>
        public const string Version = "0.7";

        [MenuItem("Aetherweave/Android/Apply Android Settings", false, 200)]
        public static void ApplySettingsMenu()
        {
            ApplySettings();
            EditorUtility.DisplayDialog("Aetherweave",
                "Android settings applied:\n\n" +
                "Package ID: " + PackageId + "\n" +
                "Orientation: landscape only\n" +
                "App icon: " + (AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath) != null ? "featured hero's face" : "missing (" + AppIconPath + ")") + "\n" +
                "Scripting: IL2CPP, ARM64\n" +
                "Textures: ASTC\n" +
                "Version " + PlayerSettings.bundleVersion + " (code " + PlayerSettings.Android.bundleVersionCode + ")", "OK");
        }

        /// <summary>A public build: Assets/Aetherweave/Private is hidden for the build (PrivateContentGuard).</summary>
        [MenuItem("Aetherweave/Android/Build APK", false, 201)]
        public static void BuildApkMenu() { BuildApk(false); }

        /// <summary>A test build for the owner's own phone, with the private content. Never share this APK.</summary>
        [MenuItem("Aetherweave/Android/Build Test APK (with private content)", false, 203)]
        public static void BuildTestApkMenu()
        {
            if (!EditorUtility.DisplayDialog("Test APK with private content",
                "This APK includes the unreleased content in the Private folder. Keep it on your own phone: don't post or share it.",
                "Build", "Cancel")) return;
            BuildApk(true);
        }

        static void BuildApk(bool withPrivate)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog("Android Build Support is missing",
                    "This Unity install can't build for Android yet.\n\n" +
                    "In Unity Hub: Installs > (this Unity version) > Add modules > Android Build Support, " +
                    "with OpenJDK and Android SDK & NDK Tools ticked. Then restart Unity and try again.", "OK");
                return;
            }
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Aetherweave", "Stop Play Mode first, then choose Build APK again.", "OK");
                return;
            }
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Aetherweave", "Main scene not found at " + ScenePath + ".\nRun Aetherweave > Setup > Generate Default Content first.", "OK");
                return;
            }
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUtility.DisplayDialog("Switch to Android?",
                    "The project has to switch to the Android platform before it can build. " +
                    "Unity re-imports the textures once, which can take several minutes the first time.", "Switch and build", "Cancel"))
                    return;
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                {
                    EditorUtility.DisplayDialog("Aetherweave", "Unity couldn't switch to Android. Check the Console for details.", "OK");
                    return;
                }
            }
            if (!EditorSceneManagerSave()) return;
            Build(withPrivate);
        }

        static bool EditorSceneManagerSave()
        {
            return UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        /// <summary>Sets every Android player setting the game needs. Safe to run more than once.</summary>
        public static void ApplySettings()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);

            // the UI is laid out for a wide screen: landscape either way round, never portrait
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.useAnimatedAutorotation = true;

            // modern phones are 64-bit only, which needs IL2CPP
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            // draw under notches; ScreenFit keeps the UI inside the safe area and the background fills the rest
            PlayerSettings.Android.renderOutsideSafeArea = true;

            if (VersionCode(Version) > VersionCode(PlayerSettings.bundleVersion)) PlayerSettings.bundleVersion = Version;
            // the version code must go up for a new APK to install over an old one: 0.1 -> 100, 0.2 -> 200, 1.0.3 -> 10003
            int code = VersionCode(PlayerSettings.bundleVersion);
            if (code > PlayerSettings.Android.bundleVersionCode) PlayerSettings.Android.bundleVersionCode = code;

            // the app icon, used on every platform unless one is set for it
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            // Android reads its own icon slots, not the default icon: fill Legacy, Round and Adaptive
            if (icon != null) SetAndroidIcons(icon, AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconBgPath), AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconFgPath), AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconMonoPath));

            // ASTC for every texture (22 Dec): the old ETC setting can't compress pictures whose sides aren't powers of two, and
            // most of the art isn't, so it all went in uncompressed (1.5 GB APK). Every phone since about 2016 reads ASTC.
            // Changing it re-imports every texture once.
            if (EditorUserBuildSettings.androidBuildSubtarget != MobileTextureSubtarget.ASTC) EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        /// <summary>Fills every square Android launcher icon slot this Unity version offers, giving each slot the layers it
        /// asks for: 1 = the icon, 2 = background + foreground, 3 = background + foreground + monochrome (themed icons).
        /// Non-square slots (the Android TV banner) are left alone. An icon problem is a Console warning, never a failed build.</summary>
        static void SetAndroidIcons(Texture2D icon, Texture2D bg, Texture2D fg, Texture2D mono)
        {
            PlatformIconKind[] kinds;
            try { kinds = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android); }
            catch (Exception e) { Debug.LogWarning("Aetherweave: couldn't read the Android icon kinds (" + e.Message + "). Icons left as they are."); return; }
            if (kinds == null || kinds.Length == 0) { Debug.LogWarning("Aetherweave: no Android icon kinds (is Android Build Support installed?)."); return; }
            int set = 0;
            foreach (var kind in kinds)
            {
                if (kind == null) continue;
                string name = kind.ToString();
                try
                {
                    var slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                    if (slots == null || slots.Length == 0) continue;
                    int filled = 0;
                    foreach (var slot in slots)
                    {
                        if (slot.width != slot.height) continue; // a banner, not a launcher icon
                        var layers = slot.minLayerCount >= 3 ? new[] { bg, fg, mono } : slot.minLayerCount == 2 ? new[] { bg, fg } : new[] { icon };
                        if (Array.IndexOf(layers, null) >= 0) { Debug.LogWarning("Aetherweave: an app icon layer is missing for '" + name + "'."); continue; }
                        slot.SetTextures(layers);
                        filled++;
                    }
                    if (filled == 0) continue;
                    PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, slots);
                    set++;
                    Debug.Log("Aetherweave: Android '" + name + "' icons set (" + filled + " sizes, " + slots[0].minLayerCount + " layer" + (slots[0].minLayerCount == 1 ? "" : "s") + ").");
                }
                catch (Exception e) { Debug.LogWarning("Aetherweave: skipped the Android '" + name + "' icons (" + e.Message + ")."); }
            }
            if (set == 0) Debug.LogWarning("Aetherweave: no Android launcher icons were set; the phone will show Unity's icon.");
        }

        public static int VersionCode(string version)
        {
            var parts = (version ?? "").Split('.');
            int[] n = new int[3];
            for (int i = 0; i < 3 && i < parts.Length; i++) int.TryParse(parts[i], out n[i]);
            return Math.Max(1, n[0] * 10000 + n[1] * 100 + n[2]);
        }

        static void Build(bool withPrivate)
        {
            bool hidden = false;
            try
            {
                if (!withPrivate) hidden = PrivateContentGuard.Hide();
                BuildNow(withPrivate);
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog("Build stopped", e.Message, "OK");
            }
            finally
            {
                if (hidden) PrivateContentGuard.Restore();
            }
        }

        /// <summary>What went into the build, by folder and the 80 biggest assets (sizes as packed, before the APK's zip).
        /// Written next to the APK so size problems can be read from any session.</summary>
        static void WriteSizeReport(BuildReport report, string file, double fileMb)
        {
            try
            {
                var byAsset = new Dictionary<string, ulong>();
                foreach (var pa in report.packedAssets)
                    foreach (var c in pa.contents)
                    {
                        string k = string.IsNullOrEmpty(c.sourceAssetPath) ? "(built-in)" : c.sourceAssetPath;
                        ulong v; byAsset.TryGetValue(k, out v); byAsset[k] = v + c.packedSize;
                    }
                var byFolder = new Dictionary<string, ulong>();
                foreach (var kv in byAsset)
                {
                    var parts = kv.Key.Split('/');
                    string f = string.Join("/", parts, 0, Math.Min(parts.Length - 1, 4));
                    if (f.Length == 0) f = kv.Key;
                    ulong v; byFolder.TryGetValue(f, out v); byFolder[f] = v + kv.Value;
                }
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("APK file " + fileMb.ToString("0.0") + " MB; unpacked total " + (report.summary.totalSize / 1048576.0).ToString("0.0") + " MB");
                sb.AppendLine(); sb.AppendLine("By folder (MB, unpacked):");
                var folders = new List<KeyValuePair<string, ulong>>(byFolder); folders.Sort((x, y) => y.Value.CompareTo(x.Value));
                foreach (var kv in folders) if (kv.Value > 1048576) sb.AppendLine((kv.Value / 1048576.0).ToString("0.0").PadLeft(9) + "  " + kv.Key);
                sb.AppendLine(); sb.AppendLine("Biggest assets (MB, unpacked):");
                var assets = new List<KeyValuePair<string, ulong>>(byAsset); assets.Sort((x, y) => y.Value.CompareTo(x.Value));
                for (int i = 0; i < assets.Count && i < 80; i++) sb.AppendLine((assets[i].Value / 1048576.0).ToString("0.00").PadLeft(9) + "  " + assets[i].Key);
                File.WriteAllText(file, sb.ToString());
            }
            catch (Exception e) { Debug.LogWarning("Aetherweave: size report not written: " + e.Message); }
        }

        static void BuildNow(bool withPrivate)
        {
            ApplySettings();
            Directory.CreateDirectory(OutputFolder);
            string path = OutputFolder + "/Sunweaver-" + PlayerSettings.bundleVersion + (withPrivate ? "-test-private" : "") + ".apk";
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                // the dialog's figure is Unity's total before the APK's zip; the file on disk is the real download size
                double mb = summary.totalSize / (1024.0 * 1024.0);
                double fileMb = File.Exists(path) ? new FileInfo(path).Length / (1024.0 * 1024.0) : 0;
                Debug.Log("Aetherweave: APK built at " + Path.GetFullPath(path) + " (" + fileMb.ToString("0.0") + " MB file, " + mb.ToString("0.0") + " MB unpacked)");
                WriteSizeReport(report, path + ".sizes.txt", fileMb);
                EditorUtility.RevealInFinder(path);
                EditorUtility.DisplayDialog("APK built",
                    path + "\n" + fileMb.ToString("0.0") + " MB (" + mb.ToString("0.0") + " MB unpacked)\nSizes: " + Path.GetFileName(path) + ".sizes.txt\n\n" +
                    "Copy it to your phone and open it to install (allow installs from unknown sources when asked).", "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Build " + summary.result,
                    summary.totalErrors + " error(s). Check the Console for details.", "OK");
            }
        }
    }
}
