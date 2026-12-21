using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Stylized nature models (owner's art pass, 20 Dec, "Stylized art pass: shopping list"): Quaternius's Stylized Nature
    /// MegaKit (CC0), imported under Resources/Models/Nature. Each model's imported materials are swapped for the game's
    /// own lit ones (leaves, flowers and grass cut out on their alpha), shared per texture, and each model is scaled to a
    /// height in metres from its bounds, so the pack's units don't matter. Without the models (or in a stripped build) the
    /// callers fall back to the old code-made trees and fronds.
    /// </summary>
    public partial class LodgeCityScreen
    {
        static readonly Dictionary<string, GameObject> natureModels = new Dictionary<string, GameObject>();
        readonly Dictionary<Texture, Material> natureMats = new Dictionary<Texture, Material>();

        static readonly string[] NatureTrees = { "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5" };
        static readonly string[] NaturePines = { "Pine_1", "Pine_2", "Pine_3", "Pine_4", "Pine_5" };
        static readonly string[] NaturePalms = { "ExoticPalmDefalt", "ExoticPalmCurve", "ExoticPalmYoung", "ExoticPalmOld" };   // OpenGameArt "Exotic palms lowpoly style", CC0
        static readonly string[] NaturePlants = { "Plant_1_Big", "Plant_7_Big", "Fern_1", "Bush_Common_Flowers", "Bush_Common" };

        static GameObject NatureModel(string name)
        {
            GameObject g;
            if (natureModels.TryGetValue(name, out g)) return g;
            g = Resources.Load<GameObject>("Models/Nature/" + name);
            natureModels[name] = g;
            return g;
        }

        static bool HasNature { get { return NatureModel("CommonTree_1") != null; } }

        static bool CutOut(Material src, Texture tex)
        {
            string n = ((src != null ? src.name : "") + " " + (tex != null ? tex.name : "")).ToLowerInvariant();
            return n.Contains("leaf") || n.Contains("leaves") || n.Contains("flower") || n.Contains("grass") || n.Contains("petal") || n.Contains("fern") || n.Contains("plant") || n.Contains("clover");
        }

        Material NatureMat(Material src)
        {
            var tex = src != null ? src.mainTexture : null;
            var key = tex != null ? tex : (Texture)Texture2D.whiteTexture;
            Material m;
            if (natureMats.TryGetValue(key, out m)) return m;
            m = Lit(tex, tex != null ? Color.white : (src != null ? src.color : Color.white));
            if (CutOut(src, tex))
            {
                // alpha-tested leaves, both sides
                m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.45f); m.EnableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cull", 0f);
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.renderQueue = 2450;
            }
            natureMats[key] = m;
            return m;
        }

        /// <summary>Places a nature model, scaled to the given height, turned by yaw. Returns null if the model is missing.</summary>
        Transform PlaceNature(string name, Transform parent, Vector3 at, float yaw, float height)
        {
            var prefab = NatureModel(name);
            if (prefab == null) return null;
            var g = (GameObject)Object.Instantiate(prefab, parent);
            g.name = name;
            var t = g.transform;
            t.position = at; t.rotation = Quaternion.Euler(0f, yaw, 0f); t.localScale = Vector3.one;
            var rs = g.GetComponentsInChildren<Renderer>(true);
            float top = 0f;
            foreach (var r in rs)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = NatureMat(mats[i]);
                r.sharedMaterials = mats;
                top = Mathf.Max(top, r.bounds.max.y - at.y);
            }
            if (top > 0.01f) t.localScale = Vector3.one * (height / top);
            return t;
        }

        /// <summary>A stylized tree (broadleaf by default, pine for the far hills), or false if the models aren't there.</summary>
        bool NatureTree(Transform parent, Vector3 at, int seed, float height, bool pine = false, bool palm = false)
        {
            var list = palm ? NaturePalms : pine ? NaturePines : NatureTrees;
            return PlaceNature(list[Mathf.Abs(seed) % list.Length], parent, at, (seed * 47) % 360, height) != null;
        }
    }
}
