using Unity.Scripting.LifecycleManagement;
using System;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The farm in the 3D Lodge (Chinampa Fields plan, 22 Dec): your ten plots as raised beds on the landing field out
    /// east (where the flower rows were), crops growing in them by stage, but no workers (heroes keep their own daily
    /// routines; you see them working in the farm view). "Tend your plots" there opens Chinampa Fields (FarmScreen);
    /// "The Chinampas" on the map board brings you to the field. The palace kitchen (the ovens in the kitchen yard)
    /// cooks; the Tianguis (the market's middle stall on the east side) buys crops and sells seeds.
    /// </summary>
    public partial class LodgeCityScreen
    {
        /// <summary>Where the next Lodge visit starts (set when you come back from the farm view); used once.</summary>
        [AutoStaticsCleanup] public static Vector3? ArriveAt;
        /// <summary>The field's south edge by the farm's dock, wherever the fields sit (from the canoe's landing).</summary>
        public static Vector3 FarmArrival { get { return FarmLanding + new Vector3(4f, 0.05f, -0.5f); } }

        public static float HeroScale(string id) { return Scale(id); }

        /// <summary>Bed i's centre on the landing field: one row of ten along the old flower rows.</summary>
        static Vector3 BedPos(int i) { return new Vector3(FarmLanding.x - 3.6f + i * 1.85f, -1.2f, FarmLanding.z + 3.6f); }

        Transform farmCrops;   // the crops in the beds, rebuilt every minute while you're in the Lodge
        float farmCropsAt;
        readonly System.Collections.Generic.Dictionary<string, Material> farmPlantMats = new System.Collections.Generic.Dictionary<string, Material>();

        void BuildFarmPlots(Transform s)
        {
            // the farm view's surfaces (FarmArt): woven reed sides, furrowed soil
            var mud = FarmArt.Surface("farm_wattle", FarmArt.Wattle(), Color.white, 1f, 0.08f, 1.6f);
            var soil = FarmArt.Surface("farm_soil", FarmArt.Soil(), C(108, 80, 54), 1.4f, 0.06f, 1.4f, new Color(0.85f, 0.8f, 0.76f));
            var grass = Lit(null, C(98, 150, 76));
            var sunSoil = FarmArt.Surface("farm_soil", FarmArt.Soil(), C(190, 140, 60), 1.4f, 0.3f, 1.2f, new Color(1.2f, 0.95f, 0.6f));
            for (int i = 0; i < Farm.PlotSlots; i++)
            {
                var c = BedPos(i);
                bool open = Farm.Unlocked(i);
                LBlock("Bed", mud, s, c.x - 0.78f, c.x + 0.78f, -1.2f, -0.95f, c.z - 1.5f, c.z + 1.5f, 1f, true);
                LBlock("BedTop", open ? (i == Farm.SunPlot ? sunSoil : soil) : grass, s, c.x - 0.7f, c.x + 0.7f, -0.95f, -0.92f, c.z - 1.42f, c.z + 1.42f, 1f);
            }
            farmCrops = new GameObject("FarmCrops").transform;
            farmCrops.SetParent(s, false);
            BuildFarmCrops();
        }

        /// <summary>The crops in the beds at their stage right now.</summary>
        void BuildFarmCrops()
        {
            if (farmCrops == null) return;
            for (int k = farmCrops.childCount - 1; k >= 0; k--) UnityEngine.Object.Destroy(farmCrops.GetChild(k).gameObject);
            farmCropsAt = Time.time;
            for (int i = 0; i < Farm.PlotSlots; i++)
            {
                var c = BedPos(i);
                var p = Farm.Plot(i);
                var crop = Farm.Crop(p.crop);
                if (!Farm.Unlocked(i) || crop == null) continue;
                float prog = Farm.Ready(i) ? 1f : Farm.Progress(i);
                int art = prog < 0.25f ? 0 : prog < 0.85f ? 1 : 2;
                var tex = FarmArt.Plant(crop.id, art);
                if (tex == null) continue;
                Material m;
                string key = crop.id + art;
                if (!farmPlantMats.TryGetValue(key, out m)) farmPlantMats[key] = m = Unlit(tex, Dim(Color.white), 2450);
                float h = FarmArt.CardHeight(crop.id) * 0.8f, w = h * FarmArt.CardAspect;
                // the farm view's painted plants, as two crossed pictures so they read from any side
                for (int k = 0; k < 4; k++)
                {
                    var at = new Vector3(c.x + (k % 2 == 0 ? -0.35f : 0.35f), -0.93f, c.z - 0.9f + (k / 2) * 1.6f);
                    for (int x = 0; x < 2; x++)
                    {
                        var q = Piece("Crop", Meshes.Quad(w, h, 0f), m, farmCrops);
                        q.transform.position = at;
                        q.transform.rotation = Quaternion.Euler(0f, 30f + x * 90f + k * 17f, 0f);
                        q.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
            }
        }

        void UpdateFarmBeds()
        {
            if (farmCrops != null && Time.time - farmCropsAt >= 60f) BuildFarmCrops();
        }

        void BuildFarmActs()
        {
            AddAct("Tend your plots", FarmLanding + new Vector3(5f, 0f, 1.2f), 4.2f, () => GameRoot.I.Navigate(ScreenId.Farm, "lodge"));
            AddAct("Cook in the kitchen", new Vector3(-27.5f, 0f, 42.6f), 2.6f, FarmUI.Kitchen);
            AddAct("Tianguis: sell crops, buy seeds", new Vector3(39.9f, 0f, -12f), 1.8f, () => FarmUI.Tianguis(false));
        }
    }
}
