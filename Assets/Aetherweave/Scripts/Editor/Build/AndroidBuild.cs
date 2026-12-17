using System;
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
        public const string ProductName = "Aetherweave";
        const string ScenePath = "Assets/Aetherweave/Scenes/Main.unity";
        const string OutputFolder = "Builds/Android";
        /// <summary>The launcher icon: the featured hero's face (Tools/art/draw_icons.py makes it).</summary>
        public const string AppIconPath = "Assets/Aetherweave/Art/AppIcon/app_icon.png";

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
                "Version " + PlayerSettings.bundleVersion + " (code " + PlayerSettings.Android.bundleVersionCode + ")", "OK");
        }

        [MenuItem("Aetherweave/Android/Build APK", false, 201)]
        public static void BuildApkMenu()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog("Android Build Support is missing",
                    "This Unity install can't build for Android yet.\n\n" +
                    "In Unity Hub: Installs > (this Unity version) > Add modules > Android Build Support, " +
                    "with OpenJDK and Android SDK & NDK Tools ticked. Then restart Unity and try again.", "OK");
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
            Build();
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

            // the version code must go up for a new APK to install over an old one: 0.1 -> 100, 0.2 -> 200, 1.0.3 -> 10003
            int code = VersionCode(PlayerSettings.bundleVersion);
            if (code > PlayerSettings.Android.bundleVersionCode) PlayerSettings.Android.bundleVersionCode = code;

            // the app icon, used on every platform unless one is set for it
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            EditorUserBuildSettings.buildAppBundle = false;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        public static int VersionCode(string version)
        {
            var parts = (version ?? "").Split('.');
            int[] n = new int[3];
            for (int i = 0; i < 3 && i < parts.Length; i++) int.TryParse(parts[i], out n[i]);
            return Math.Max(1, n[0] * 10000 + n[1] * 100 + n[2]);
        }

        static void Build()
        {
            ApplySettings();
            Directory.CreateDirectory(OutputFolder);
            string path = OutputFolder + "/Aetherweave-" + PlayerSettings.bundleVersion + ".apk";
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
                double mb = summary.totalSize / (1024.0 * 1024.0);
                Debug.Log("Aetherweave: APK built at " + Path.GetFullPath(path) + " (" + mb.ToString("0.0") + " MB)");
                EditorUtility.RevealInFinder(path);
                EditorUtility.DisplayDialog("APK built",
                    path + "\n" + mb.ToString("0.0") + " MB\n\n" +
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
