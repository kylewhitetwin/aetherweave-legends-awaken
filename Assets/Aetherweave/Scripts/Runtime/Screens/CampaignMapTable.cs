using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>
    /// The council table under both maps (Kyle, 30 Dec: New World things only, so no candles, brass, ink pot or metal dagger): carved
    /// stone with step-fret bands, a reed mat, clay fire bowls, an obsidian knife, cacao, feathers, a jade jaguar and a bark-paper codex.
    /// The things are one small file and the top a painting (Tools/art/table3d/table.py); the fires' light plays over them. Without the
    /// files the old war room's table stands in.
    /// </summary>
    public partial class CampaignMapScreen
    {
        // where the fire bowls stand (x, z, size), as in table.py
        static readonly Vector3[] FireBowls = { new Vector3(-9.95f, 4.5f, 0.85f), new Vector3(9.95f, 4.5f, 0.85f), new Vector3(10.7f, -6.2f, 0.85f), new Vector3(-10.1f, -4.1f, 0.8f) };
        readonly List<Object> tableOwn = new List<Object>();   // made for this visit, freed on close

        bool BuildTable()
        {
            var topFile = Resources.Load<TextAsset>("MapArt/table_top"); var things = Resources.Load<TextAsset>("MapArt/table_props");
            if (topFile == null || things == null) return false;
            var t = world.transform;
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, true);
            if (!tex.LoadImage(topFile.bytes)) { Object.Destroy(tex); return false; }
            Resources.UnloadAsset(topFile);
            tex.anisoLevel = quality >= 1 ? 8 : 2; tableOwn.Add(tex);
            var m = new Mesh { name = "TableTop" }; tableOwn.Add(m);
            // a grid, so the fires' light falls well on it where lights are worked out at the corners
            const int GX = 36, GZ = 24; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int j = 0; j <= GZ; j++) for (int i = 0; i <= GX; i++) { v.Add(new Vector3(i - GX * 0.5f, 0f, j - GZ * 0.5f)); n.Add(Vector3.up); uv.Add(new Vector2(i / (float)GX, j / (float)GZ)); }
            for (int j = 0; j < GZ; j++) for (int i = 0; i < GX; i++) { int a = j * (GX + 1) + i, b = a + GX + 1; tri.Add(a); tri.Add(b); tri.Add(b + 1); tri.Add(a); tri.Add(b + 1); tri.Add(a + 1); }
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.triangles = tri.ToArray(); m.RecalculateBounds();
            var topMat = RenderKit.Lit(tex, new Color(0.66f, 0.62f, 0.60f), 0.18f); tex.wrapMode = TextureWrapMode.Clamp; tableOwn.Add(topMat);
            Piece("TableTop", m, topMat, t).transform.position = new Vector3(0f, -0.004f, 0f);
            try { LoadTableThings(things, t); } catch (System.Exception e) { Debug.LogWarning("The table's things didn't load: " + e.Message); }

            BuildKeyLight(t);
            var soft = UI.Soft != null ? UI.Soft.texture : null;
            var fireShader = Resources.Load<Shader>("Shaders/Fire");
            var fireMat = fireShader != null && fireShader.isSupported ? new Material(fireShader) : RenderKit.Unlit(soft, new Color(1f, 0.6f, 0.22f, 0.95f), 3005);
            fireMat.renderQueue = 3005; tableOwn.Add(fireMat);
            var glowMat = RenderKit.Unlit(soft, new Color(1f, 0.55f, 0.2f, 0.2f), 3004); tableOwn.Add(glowMat);
            for (int i = 0; i < FireBowls.Length; i++)
            {
                float s = FireBowls[i].z; var at = new Vector3(FireBowls[i].x, 0.55f * s, FireBowls[i].y);
                var c = new Candle { seed = i * 7.3f, baseI = quality >= 1 ? 2.3f : 1.7f, bowl = true };
                var fl = Piece("Fire", Meshes.Quad(1.9f * s, 2.5f * s, 0f), fireMat, t); fl.transform.position = at; c.flame = fl.transform;
                var gl = Piece("Glow", Meshes.Quad(4.4f, 4.4f, 0.5f), glowMat, t); gl.transform.position = at + Vector3.up * 0.7f; c.glow = gl.transform;
                var lg = new GameObject("FireLight"); lg.transform.SetParent(t, false); lg.transform.position = at + Vector3.up * 1.15f;
                c.light = lg.AddComponent<Light>(); c.light.type = LightType.Point; c.light.color = new Color32(255, 160, 84, 255);
                c.light.range = 17f; c.light.intensity = c.baseI; c.light.shadows = LightShadows.None;
                candles.Add(c);
            }
            return true;
        }

        // table_props.bytes (gzip): "TABLE1", how many stuffs, then for each: r, g, b, smoothness, metal, glows, 0; corners and indices;
        // x, y, z in 1/2000; normals in 1/100; triangles
        void LoadTableThings(TextAsset file, Transform t)
        {
            byte[] d;
            using (var from = new GZipStream(new MemoryStream(file.bytes), CompressionMode.Decompress))
            using (var to = new MemoryStream()) { from.CopyTo(to); d = to.ToArray(); }
            Resources.UnloadAsset(file);
            if (d.Length < 10 || d[0] != 'T' || d[5] != '1') throw new System.Exception("not a table");
            int at = 6, stuffs = System.BitConverter.ToInt32(d, at); at += 4;
            for (int s = 0; s < stuffs; s++)
            {
                var mat = RenderKit.Lit(null, new Color32(d[at], d[at + 1], d[at + 2], 255), d[at + 3] / 255f * 0.9f, d[at + 4] / 255f);
                if (d[at + 5] != 0) RenderKit.Emit(mat, new Color(1f, 0.3f, 0.05f) * 1.4f);
                at += 7;
                int n = System.BitConverter.ToInt32(d, at), ni = System.BitConverter.ToInt32(d, at + 4); at += 8;
                var v = new List<Vector3>(n); var nr = new List<Vector3>(n); int b = at + n * 6;
                for (int i = 0; i < n; i++)
                {
                    v.Add(new Vector3(Short(d, at + i * 6), Short(d, at + i * 6 + 2), Short(d, at + i * 6 + 4)) / 2000f);
                    nr.Add(new Vector3((sbyte)d[b + i * 3], (sbyte)d[b + i * 3 + 1], (sbyte)d[b + i * 3 + 2]).normalized);
                }
                at = b + n * 3;
                var tri = new int[ni]; System.Buffer.BlockCopy(d, at, tri, 0, ni * 4); at += ni * 4;
                var m = new Mesh { name = "TableThing " + s }; m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(v); m.SetNormals(nr); m.triangles = tri; m.RecalculateBounds();
                Piece(m.name, m, mat, t); tableOwn.Add(m); tableOwn.Add(mat);
            }
        }

        void FreeTable() { foreach (var o in tableOwn) if (o != null) Object.Destroy(o); tableOwn.Clear(); }
    }
}
