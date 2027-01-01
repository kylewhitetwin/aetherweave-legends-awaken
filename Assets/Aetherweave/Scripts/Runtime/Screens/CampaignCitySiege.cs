using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>
    /// Tonatitlan in Chapter XI (Kyle, 1 Jan: "a seized and burning city map with the bridges destroyed", "the water drained"): the
    /// same streets and the same houses in three looks, shown only while Chapter XI is the chapter picked. 1 under siege (to 11-19),
    /// 2 the city breaks (11-20 to 11-24), 3 burning (from 11-25, and after the chapter is done). Built by Tools/art/city3d/siege.py,
    /// siege_ground.py and siege_export.py. The water is very low, never gone: 11-24 and 11-29 need it. Tezca's ways change with it:
    /// over the mud, across the wrecks of the bridges, by dugout where there is water still, and over Aldent's line of boats.
    /// </summary>
    public partial class CampaignMapScreen
    {
        const int SiegeChapter = 10;                                     // Chapter XI
        [AutoStaticsCleanup] static int cityLook;                        // the look shown: 0 the whole city
        [AutoStaticsCleanup] static int lookTest = -1;                   // the map's test button: a look whatever the progress (-1: none)
        [AutoStaticsCleanup] static bool cityDry;                        // the aqueduct is broken and the square's basin empty (from 11-15)
        [AutoStaticsCleanup] static Vector4[] cityFlames, cityPlumes;    // of the look loaded: where (x, height, z in map units) and how big
        Material cityFireMat; Mesh cityFireMesh; Texture2D cityFireTex;
        float lookRise = 99f;                                            // how far over the paper a city just changed has stood up again

        /// <summary>The first of Chapter XI's missions not cleared yet, as its number (31: all are).</summary>
        static int SiegeStage()
        {
            int first = 31;
            foreach (var s in MapStages)
            {
                int n;
                if (s == null || s.chapter != SiegeChapter || Game.Save.cleared.Contains(s.id)) continue;
                if (int.TryParse(s.id.Substring(s.id.IndexOf('-') + 1), out n) && n < first) first = n;
            }
            return first;
        }

        /// <summary>The look for a stage of Chapter XI.</summary>
        public static int SiegeLook(int stage) { return stage >= 25 ? 3 : stage >= 20 ? 2 : 1; }

        static int LookFor(int chapter)
        {
            if (city == null || city.id != TonatitlanPlan.id) return 0;
            int look = lookTest >= 0 ? lookTest : chapter == SiegeChapter ? SiegeLook(SiegeStage()) : 0;
            return look > 0 && Resources.Load<TextAsset>("MapArt/city_ground_" + look) == null ? 0 : look;
        }

        static bool DryFor(int look) { return look > 1 || (look == 1 && lookTest < 0 && SiegeStage() >= 15); }

        /// <summary>Which chapter the map will show when it opens; <see cref="StartFocus"/> decides the same once the stones are laid.</summary>
        int ChapterToShow()
        {
            var st = MapStages; int next = CampaignScreen.NextIndex();
            if (cityFocusNext == next && cityFocus >= 0) return cityFocus;
            if (next >= 0 && next < st.Count && CityOf(st[next]) == city) return st[next].chapter;
            return tokenAt >= 0 && tokenAt < st.Count && CityOf(st[tokenAt]) == city ? st[tokenAt].chapter : -1;
        }

        void PickLook(int chapter) { cityLook = LookFor(chapter); cityDry = DryFor(cityLook); }

        /// <summary>Another chapter is shown: when the city looks different in it, it folds away and stands up again from the west.</summary>
        void ChangeLook()
        {
            int was = cityLook; bool dry = cityDry;
            PickLook(cityFocus);
            if (cityPlane == null || (was == cityLook && dry == cityDry)) return;
            if (cityModel != null) Object.Destroy(cityModel.gameObject);
            bool had = cityModelMat != null;
            FreeCityModel();
            if (!had || !BuildCityModel()) cityPlane.GetComponent<MeshRenderer>().sharedMaterial.mainTexture = CityTexture(quality);
            else if (!unrolling) lookRise = -HalfX - 1f;
            lastS = -1f;
        }

        void StepLook(float dt)
        {
            if (cityFireMat != null) cityFireMat.SetFloat("_Now", Mathf.Repeat(Time.unscaledTime, 4000f));
            if (lookRise > HalfX + 3f) return;
            lookRise += dt * (HalfX * 2f + 4f) / 1.1f;
            UpdateCityModel();
        }

        // the flames and the smoke: cards in one mesh, drawn with one material
        void BuildCityFires(Transform parent)
        {
            var sh = Resources.Load<Shader>("Shaders/CityFire"); var sheet = Resources.Load<TextAsset>("MapArt/city_fire");
            if (cityLook == 0 || cityFlames == null || cityFlames.Length + cityPlumes.Length == 0 || sh == null || !sh.isSupported || sheet == null) return;
            cityFireTex = new Texture2D(2, 2, TextureFormat.RGBA32, true); cityFireTex.LoadImage(sheet.bytes); Resources.UnloadAsset(sheet);
            cityFireTex.wrapMode = TextureWrapMode.Clamp;
            int puffs = quality >= 2 ? 7 : quality == 1 ? 5 : 4;
            var v = new List<Vector3>(); var uv = new List<Vector4>(); var foot = new List<Vector4>(); var tri = new List<int>();
            System.Action<Vector4, float, float, int, float> card = (f, w, h, puff, seed) =>
            {
                int b = v.Count;
                for (int c = 0; c < 4; c++)
                {
                    v.Add(new Vector3(f.x, f.y, f.z));
                    uv.Add(new Vector4(c == 0 || c == 3 ? -1f : 1f, c < 2 ? 0f : 1f, w, h));
                    foot.Add(new Vector4(f.x, f.z, puff, seed));
                }
                tri.Add(b); tri.Add(b + 2); tri.Add(b + 1); tri.Add(b); tri.Add(b + 3); tri.Add(b + 2);
            };
            for (int i = 0; i < cityFlames.Length; i++) card(cityFlames[i], cityFlames[i].w * 1.15f, cityFlames[i].w * 1.35f, 0, i * 0.618f % 1f);
            for (int i = 0; i < cityPlumes.Length; i++)
                for (int p = 0; p < puffs; p++) card(cityPlumes[i], cityPlumes[i].w * 1.7f, cityPlumes[i].w * 1.5f, 1, (i * 0.381f + p / (float)puffs) % 1f);
            var m = cityFireMesh = new Mesh { name = "City fires" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetUVs(1, foot); m.SetTriangles(tri, 0);
            m.bounds = new Bounds(Vector3.up * 2f, new Vector3(city.w + 8f, 12f, city.h + 8f));
            cityFireMat = new Material(sh); cityFireMat.mainTexture = cityFireTex;
            var r = Piece("City fires", m, cityFireMat, parent).GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        void FreeCityFires()
        {
            if (cityFireMat != null) Object.Destroy(cityFireMat);
            if (cityFireMesh != null) Object.Destroy(cityFireMesh);
            if (cityFireTex != null) Object.Destroy(cityFireTex);
            cityFireMat = null; cityFireMesh = null; cityFireTex = null;
        }

        static byte[] Unpacked(byte[] packed)
        {
            using (var from = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress))
            using (var to = new MemoryStream()) { from.CopyTo(to); return to.ToArray(); }
        }

        // =====================================================================
        // the ways through it
        // =====================================================================

        /// <summary>For the tests, which have no Resources: a look's streets file.</summary>
        [AutoStaticsCleanup] public static System.Func<int, byte[]> StreetsFile;

        // city_streets_<look>.bytes (gzip): a byte for each 2 m cell, row by row from the south-west (0 as on the whole city's plan,
        // 1 mud, 2 water), then the fallen stone lying in the streets (count; x, y, radius in metres)
        static byte[] SiegeGround(int look, out Vector3[] fallen)
        {
            fallen = new Vector3[0];
            if (look <= 0) return null;
            byte[] d = null;
            if (StreetsFile != null) d = StreetsFile(look);
            else { var f = Resources.Load<TextAsset>("MapArt/city_streets_" + look); if (f != null) { d = f.bytes; Resources.UnloadAsset(f); } }
            if (d == null) return null;
            d = Unpacked(d);
            int cells = streetW * streetH;
            if (d.Length < cells + 4) return null;
            fallen = new Vector3[System.BitConverter.ToInt32(d, cells)];
            for (int i = 0; i < fallen.Length; i++) { int at = cells + 4 + i * 12; fallen[i] = new Vector3(System.BitConverter.ToSingle(d, at), System.BitConverter.ToSingle(d, at + 4), System.BitConverter.ToSingle(d, at + 8)); }
            return d;
        }

        static readonly Rect LastBridge = Rect.MinMaxRect(-8f, -126f, 8f, -116f);       // stands until 11-24
        static readonly Rect LineOfBoats = Rect.MinMaxRect(54f, -28f, 69f, -24f);        // 11-26: laid side by side over the canal
        static readonly Rect Breach = Rect.MinMaxRect(136f, -78f, 144f, 52f);            // where the eastern wall came down

        /// <summary>What a step costs in a look of Chapter XI, where that differs from the whole city (-1: it doesn't).</summary>
        static int SiegeStep(int look, int kind, float x, float z, bool ground, bool bridge, bool canal, out bool wet)
        {
            wet = false;
            if (look == 3 && In(LineOfBoats, x, z)) return 10;
            if (bridge) return look == 1 || (look == 2 && In(LastBridge, x, z)) ? 8 : 26;   // over what is left of it, from beam to beam
            if (canal)
            {
                if (look == 1 || kind != 2) return 0;
                wet = true; return 20;
            }
            if (look >= 2 && In(Breach, x, z)) return 30;
            if (kind == 2) { wet = true; return ground ? 26 : x >= 152f && x <= 200f && z >= -94f && z <= 82f ? 10 : 26; }
            if (kind == 1) return 24;
            if (!ground) { wet = true; return 26; }
            return -1;
        }
    }
}
