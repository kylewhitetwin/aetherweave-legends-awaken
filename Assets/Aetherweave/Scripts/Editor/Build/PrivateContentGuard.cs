using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// Keeps Assets/Aetherweave/Private (content that is not public yet) out of a public build.
    /// Hide(): takes every hero, banner, starting hero and weapon (and weapon banner) whose asset lives under Private out of the game database,
    /// checks nothing the build includes still points into Private, then moves the folder to "Private~"
    /// (Unity ignores folders ending in ~) and its .meta into Temp, so neither its art, its data nor its scripts are built.
    /// Restore(): puts the folder and its .meta back and runs a content update, which adds the private heroes and banners again.
    /// </summary>
    public static class PrivateContentGuard
    {
        const string Root = "Assets/Aetherweave";
        const string PrivateDir = Root + "/Private";
        const string HiddenDir = Root + "/Private~";
        const string MetaFile = Root + "/Private.meta";
        const string HiddenMeta = "Temp/Private.meta.hidden";
        const string DbPath = Root + "/Resources/GameDatabase.asset";
        const string ScenePath = Root + "/Scenes/Main.unity";

        public static bool HasPrivate { get { return Directory.Exists(PrivateDir); } }

        static bool IsPrivate(UnityEngine.Object o)
        {
            if (o == null) return false;
            string p = AssetDatabase.GetAssetPath(o);
            return p.StartsWith(PrivateDir + "/", StringComparison.Ordinal);
        }

        /// <summary>Hides the Private folder. Returns false (and changes nothing) when there is none.
        /// Throws if something the build includes still depends on it.</summary>
        public static bool Hide()
        {
            if (!HasPrivate) return false;
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DbPath);
            if (db != null)
            {
                db.characters.RemoveAll(c => c == null || IsPrivate(c));
                db.startingHeroes.RemoveAll(c => c == null || IsPrivate(c));
                if (db.gacha != null)
                {
                    db.gacha.banners.RemoveAll(b => b == null || b.testOnly || IsPrivate(b.featured5)
                        || b.pool.Exists(IsPrivate) || b.featured4.Exists(IsPrivate));
                    // owner, 24 Dec: the private forms' signature weapons (sig_hector_adult, sig_tzayul_adult) live in Private too
                    db.gacha.weaponBanners.RemoveAll(b => b == null || IsPrivate(b.featured5) || b.featured4.Exists(IsPrivate));
                    if (IsPrivate(db.gacha.weaponFeatured5)) db.gacha.weaponFeatured5 = null;
                    db.gacha.weaponFeatured4.RemoveAll(w => w == null || IsPrivate(w));
                    EditorUtility.SetDirty(db.gacha);
                }
                db.weapons.RemoveAll(w => w == null || IsPrivate(w));
                foreach (var w in db.weapons) if (w != null && IsPrivate(w.signatureOwner)) { w.signatureOwner = null; EditorUtility.SetDirty(w); }
                EditorUtility.SetDirty(db);
                AssetDatabase.SaveAssets();
            }
            var leaks = new List<string>();
            foreach (var d in AssetDatabase.GetDependencies(new[] { DbPath, ScenePath }, true))
                if (d.StartsWith(PrivateDir + "/", StringComparison.Ordinal)) leaks.Add(d);
            if (leaks.Count > 0)
            {
                Restore();   // nothing was moved: this puts the private heroes and banners back in the database
                throw new Exception("The build still depends on private content: " + string.Join(", ", leaks.ToArray()));
            }
            Directory.CreateDirectory("Temp");
            if (File.Exists(HiddenMeta)) File.Delete(HiddenMeta);
            if (File.Exists(MetaFile)) File.Move(MetaFile, HiddenMeta);
            Directory.Move(PrivateDir, HiddenDir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("Aetherweave: private content hidden for this build.");
            return true;
        }

        /// <summary>Brings the Private folder back and (by default) re-adds its heroes and banners with a content update.</summary>
        public static void Restore(bool regenerate = true)
        {
            if (Directory.Exists(HiddenDir) && !Directory.Exists(PrivateDir)) Directory.Move(HiddenDir, PrivateDir);
            if (File.Exists(HiddenMeta) && !File.Exists(MetaFile)) File.Move(HiddenMeta, MetaFile);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (regenerate && HasPrivate) ContentGenerator.Generate(false, false);
            Debug.Log("Aetherweave: private content restored.");
        }

        /// <summary>Recovery if Unity closed during a build: Private~ left behind is moved back.</summary>
        [MenuItem("Aetherweave/Android/Restore Private Folder", false, 205)]
        static void RestoreMenu()
        {
            if (!Directory.Exists(HiddenDir)) { EditorUtility.DisplayDialog("Aetherweave", "Nothing to restore: the Private folder is in place.", "OK"); return; }
            Restore();
        }

        [InitializeOnLoadMethod]
        static void RestoreLeftovers()
        {
            // a build that never finished (Unity closed or crashed) leaves Private~ behind: bring it back at the next start
            if (Directory.Exists(HiddenDir) && !Directory.Exists(PrivateDir) && !BuildPipeline.isBuildingPlayer)
                EditorApplication.delayCall += () => Restore();
        }
    }
}
