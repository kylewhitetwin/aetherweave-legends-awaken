using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    [CreateAssetMenu(menuName = "Aetherweave/Gacha Config", fileName = "GachaConfig")]
    public class GachaConfig : ScriptableObject
    {
        public int costPerPull = 160;
        public int multiPullCount = 10;
        [Header("5-star")]
        [Range(0, 1)] public float baseRate5 = 0.016f;
        [Tooltip("Pull number after which the 5-star rate starts rising.")]
        public int softPityStart = 65;
        [Range(0, 1)] public float softPityStep = 0.06f;
        [Tooltip("A 5-star is guaranteed on this pull.")]
        public int hardPity = 80;
        [Header("4-star")]
        [Range(0, 1)] public float rate4 = 0.13f;
        [Tooltip("A 4-star or better is guaranteed every this many pulls.")]
        public int pity4 = 10;
        [Header("Duplicates")]
        public int maxAwakening = 6;
        public int overflowGoldPerStar = 1000;
        [Header("Banners")]
        public List<BannerData> banners = new List<BannerData>();

        public float Rate5At(int pullNumber)
        {
            if (pullNumber >= hardPity) return 1f;
            float r = baseRate5;
            if (pullNumber > softPityStart) r += (pullNumber - softPityStart) * softPityStep;
            return Mathf.Clamp01(r);
        }
    }
}
