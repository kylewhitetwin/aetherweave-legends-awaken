using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>
    /// Tonatitlan's map as a simple 3D city standing on Muse's painting (Kyle, 29-30 Dec): the Temple of the Sun, the four quarters'
    /// own temples, the palace, the market, the ball court, the bathhouse and the rest, built offline (Tools/art/city3d) on the same
    /// streets as the plan. Its light and shade are baked into its colours and its shadows into the ground, so a phone only draws one
    /// material with no lights. The shader folds each building down near the paper's edge and stands it up behind the roll.
    /// On a device that can't draw it the painting lies flat. The camera turns and tips a little with where you are in town.
    /// </summary>
    public partial class CampaignMapScreen
    {
        const float CityPitch = 50f, CityTurn = 6f, CityTip = 2.5f;   // degrees: the city map is seen a little lower than the world map, and how far it leans
        [AutoStaticsCleanup] static Mesh[] cityChunks; [AutoStaticsCleanup] static Texture2DArray cityStuff; [AutoStaticsCleanup] static string cityModelId; [AutoStaticsCleanup] static Mesh[] cityWhole;   // the whole city's are kept beside a look of Chapter XI
        Material cityModelMat, cityGroundMat; Transform cityModel;
        float leanTurn, leanTip;

        /// <summary>Whether the open city has its 3D model and this device can draw it (any quality: it is one unlit material).</summary>
        static bool HasModel(int quality)
        {
            if (city == null || !SystemInfo.supports2DArrayTextures) return false;
            var a = Resources.Load<Shader>("Shaders/CityMap"); var b = Resources.Load<Shader>("Shaders/CityGround");
            return a != null && a.isSupported && b != null && b.isSupported && Resources.Load<TextAsset>("MapArt/city_model") != null;
        }

        bool BuildCityModel()
        {
            if (!HasModel(quality)) return false;
            try { if (cityChunks == null || cityChunks.Length == 0 || cityChunks[0] == null || cityModelId != city.id + cityLook) LoadCityModel(); }
            catch (System.Exception e) { Debug.LogWarning("The city's model didn't load: " + e.Message); cityChunks = null; cityModelId = null; return false; }
            cityModelMat = new Material(Resources.Load<Shader>("Shaders/CityMap"));
            cityModelMat.SetTexture("_Stuff", cityStuff);
            cityGroundMat = new Material(Resources.Load<Shader>("Shaders/CityGround"));
            cityGroundMat.mainTexture = CityTexture(quality);
            cityPlane.GetComponent<MeshRenderer>().sharedMaterial = cityGroundMat;
            if (cityLook == 3) { cityModelMat.SetColor("_Tint", new Color(0.90f, 0.77f, 0.71f)); cityGroundMat.SetColor("_Tint", new Color(0.92f, 0.79f, 0.73f)); }   // a red dusk under the smoke
            var t = cityModel = new GameObject("CityModel").transform; t.SetParent(worldRoot, false);
            foreach (var m in cityChunks)
            {
                if (m.name.EndsWith(cityDry ? "before" : "after")) continue;   // the aqueduct and the basin, whole or broken
                var r = Piece(m.name, m, cityModelMat, t).GetComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            BuildCityFires(t);
            cityGateMat = null; cityGateAt = CityPoint(city.gate); cityGateAt.y = 0.05f;
            UpdateCityModel();
            return true;
        }

        /// <summary>Tells the shader where the paper's window is over the city.</summary>
        void UpdateCityModel()
        {
            if (cityModelMat == null) return;
            cityModel.localPosition = new Vector3(0f, 0.008f / Mathf.Max(0.05f, viewS), 0f);   // on the ground, which floats just over the paper (UpdateCityPlane)
            var view = new Vector4(viewC.x, viewC.y, viewS, Mathf.Min(riseR, lookRise));
            var win = new Vector4(HalfX, HalfZ, Mathf.Min(HalfX, contactR - 0.15f), 0.6f);
            cityModelMat.SetVector("_View", view); cityModelMat.SetVector("_Win", win);
            if (cityFireMat == null) return;
            cityFireMat.SetVector("_View", view); cityFireMat.SetVector("_Win", win);
            cityFireMat.SetFloat("_Smoke", Mathf.Lerp(0.95f, 0.5f, Mathf.Clamp01((viewS - 0.5f) / 0.9f)));   // thinner close to, so the streets and stones show
        }

        /// <summary>The lean: turned towards the side of town in view, and tipped lower towards the north. Upright when zoomed right out.</summary>
        void LeanCity(float dt)
        {
            StepLook(dt);
            float turn = 0f, tip = 0f;
            if (cityModelMat != null && !unrolling)
            {
                float near = Mathf.Clamp01((viewS - MinS) / 0.35f);
                turn = Mathf.Clamp(viewC.x / (city.w * 0.3f), -1f, 1f) * CityTurn * near;
                tip = -Mathf.Clamp(viewC.y / (city.h * 0.3f), -1f, 1f) * CityTip * near;
            }
            float k = 1f - Mathf.Exp(-dt * 3.5f);
            leanTurn = Mathf.Lerp(leanTurn, turn, k); leanTip = Mathf.Lerp(leanTip, tip, k);
        }

        void FreeCityModel()
        {
            if (cityModelMat != null) Object.Destroy(cityModelMat);
            if (cityGroundMat != null) Object.Destroy(cityGroundMat);
            FreeCityFires();
            cityModelMat = null; cityGroundMat = null;   // the meshes are kept for the session
        }

        // a look of Chapter XI (city_model_1..3.bytes, by siege_export.py) has its chunks three times over (always there; before the aqueduct
        // breaks; after), then its flames and its smoke: a count, then x, y, z, size in metres of the plan
        // city_model.bytes (gzip; written by Tools/art/city3d/export.py): "CITY1", chunks, then for each its corners as columns of
        // shorts (x, y, z in 1/130 m from the plan's middle; u, v in 1/512; the foot's x, y), bytes (which stuff, r, g, b) and triangles
        static void LoadCityModel()
        {
            // one look is kept at a time, and the whole city beside it
            if (cityChunks != null && cityChunks != cityWhole) foreach (var old in cityChunks) if (old != null) Object.Destroy(old);
            cityChunks = null; cityModelId = null; cityFlames = cityPlumes = null;
            if (cityLook == 0 && cityWhole != null && cityWhole.Length > 0 && cityWhole[0] != null) { cityChunks = cityWhole; cityModelId = city.id + cityLook; return; }
            var file = Resources.Load<TextAsset>(cityLook > 0 ? "MapArt/city_model_" + cityLook : "MapArt/city_model");
            byte[] d = Unpacked(file.bytes);
            Resources.UnloadAsset(file);
            if (d.Length < 9 || d[0] != 'C' || d[4] != '1') throw new System.Exception("not a city");
            int at = 5, chunks = System.BitConverter.ToInt32(d, at); at += 4;
            float k = CityM / 130f;
            var made = new List<Mesh>();
            for (int c = 0; c < chunks; c++)
            {
                int n = System.BitConverter.ToInt32(d, at), ni = System.BitConverter.ToInt32(d, at + 4); at += 8;
                if (n == 0) continue;
                int b = at + n * 14;
                var v = new List<Vector3>(n); var uv = new List<Vector3>(n); var foot = new List<Vector2>(n); var col = new List<Color32>(n);
                for (int i = 0; i < n; i++)
                {
                    v.Add(new Vector3(Short(d, at + i * 2) * k, Short(d, at + (n * 2 + i) * 2) * k, Short(d, at + (n + i) * 2) * k));
                    uv.Add(new Vector3(Short(d, at + (n * 3 + i) * 2) / 512f, Short(d, at + (n * 4 + i) * 2) / 512f, d[b + i]));
                    foot.Add(new Vector2(Short(d, at + (n * 5 + i) * 2) * k, Short(d, at + (n * 6 + i) * 2) * k));
                    col.Add(new Color32(d[b + n + i], d[b + n * 2 + i], d[b + n * 3 + i], 255));
                }
                at = b + n * 4;
                var tri = new int[ni];
                System.Buffer.BlockCopy(d, at, tri, 0, ni * 4); at += ni * 4;
                var m = new Mesh { name = "City " + c + (c < 30 ? "" : c < 60 ? " before" : " after") };
                m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(v); m.SetUVs(0, uv); m.SetUVs(1, foot); m.SetColors(col);
                m.triangles = tri;
                m.RecalculateBounds();
                m.UploadMeshData(true);
                made.Add(m);
            }
            if (cityLook > 0)
                for (int set = 0; set < 2; set++)
                {
                    var l = new Vector4[System.BitConverter.ToInt32(d, at)]; at += 4;
                    for (int i = 0; i < l.Length; i++, at += 16)
                    {
                        var p = CityPoint(new Vector2(System.BitConverter.ToSingle(d, at), System.BitConverter.ToSingle(d, at + 4)));
                        l[i] = new Vector4(p.x, System.BitConverter.ToSingle(d, at + 8) * CityM, p.z, System.BitConverter.ToSingle(d, at + 12) * CityM);
                    }
                    if (set == 0) cityFlames = l; else cityPlumes = l;
                }
            cityChunks = made.ToArray(); cityModelId = city.id + cityLook;
            if (cityLook == 0) cityWhole = cityChunks;
            if (cityStuff != null) return;   // the same stuff in every look
            // the stuff things are made of: one sheet, eight tiles to a row from the top left, each its own layer so it can repeat
            var sheetFile = Resources.Load<TextAsset>("MapArt/city_model_tex");
            var sheet = new Texture2D(2, 2, TextureFormat.RGB24, false);
            sheet.LoadImage(sheetFile.bytes); Resources.UnloadAsset(sheetFile);
            var px = sheet.GetPixels32(); int w = sheet.width, tile = w / 8, rows = sheet.height / tile;
            Object.Destroy(sheet);
            cityStuff = new Texture2DArray(tile, tile, 8 * rows, TextureFormat.RGBA32, true);
            var one = new Color32[tile * tile];
            for (int s = 0; s < 8 * rows; s++)
            {
                int x0 = s % 8 * tile, y0 = (rows - 1 - s / 8) * tile;
                for (int y = 0; y < tile; y++) System.Array.Copy(px, (y0 + y) * w + x0, one, y * tile, tile);
                cityStuff.SetPixels32(one, s);
            }
            cityStuff.wrapMode = TextureWrapMode.Repeat; cityStuff.filterMode = FilterMode.Trilinear; cityStuff.anisoLevel = 4;
            cityStuff.Apply(true, true);
        }

        static short Short(byte[] d, int at) { return (short)(d[at] | (d[at + 1] << 8)); }
    }
}
