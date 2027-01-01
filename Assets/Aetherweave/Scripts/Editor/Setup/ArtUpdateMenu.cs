using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// Unpacks the art bundles Claude copies into the project's ArtUpdate folder (beside Assets). Each bundle (.art)
    /// is its list's length, the list (old MD5, new MD5, size, path) and then the pictures one after another: a picture that is neither that version nor the new one has been changed
    /// here, so it is left alone and named in the Console.
    /// </summary>
    static class ArtUpdateMenu
    {
        [MenuItem("Aetherweave/Unpack art update")]
        static void Unpack()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..")), box = Path.Combine(root, "ArtUpdate");
            string assets = Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar;
            var bundles = Directory.Exists(box) ? Directory.GetFiles(box, "*.art") : new string[0];
            if (bundles.Length == 0) { Debug.Log("Art update: no bundles in " + box); return; }
            int changed = 0, already = 0, kept = 0;
            try
            {
                for (int b = 0; b < bundles.Length; b++)
                {
                    EditorUtility.DisplayProgressBar("Art update", Path.GetFileName(bundles[b]), b / (float)bundles.Length);
                    using (var file = File.OpenRead(bundles[b]))
                    using (var r = new BinaryReader(file))
                    {
                        string list = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                        foreach (var line in list.Split('\n'))
                        {
                            var p = line.Trim().Split('\t');
                            if (p.Length != 4) continue;
                            byte[] d = r.ReadBytes(int.Parse(p[2]));
                            string to = Path.GetFullPath(Path.Combine(root, p[3]));
                            if (!to.StartsWith(assets, StringComparison.OrdinalIgnoreCase)) continue;
                            string now = File.Exists(to) ? Md5(File.ReadAllBytes(to)) : "";
                            if (now == p[1]) { already++; continue; }
                            if (now != p[0]) { kept++; Debug.LogWarning("Art update: left alone, it was changed here: " + p[3]); continue; }
                            if (Md5(d) != p[1]) { kept++; Debug.LogError("Art update: damaged in the bundle: " + p[3]); continue; }
                            File.WriteAllBytes(to, d); changed++;
                        }
                    }
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            Debug.Log("Art update: " + changed + " pictures updated, " + already + " already up to date, " + kept + " left alone.");
            AssetDatabase.Refresh();
        }

        static string Md5(byte[] d) { using (var h = MD5.Create()) return BitConverter.ToString(h.ComputeHash(d)).Replace("-", "").ToLowerInvariant(); }
    }
}
