using UnityEditor;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Play-mode helpers for the home screen (automated clicks don't reach the Game view, so these test what a tap would).</summary>
    public static class HomeLabMenu
    {
        [MenuItem("Aetherweave/Labs/Home: roll the summon card")]
        static void RollCard()
        {
            var r = Object.FindFirstObjectByType<CardRoll>();
            if (r == null) { Debug.Log("[HomeLab] no CardRoll on screen"); return; }
            r.Toggle();
            Debug.Log("[HomeLab] CardRoll toggled");
        }

        [MenuItem("Aetherweave/Labs/Home: roll the menu banners")]
        static void RollBanners()
        {
            var b = Object.FindFirstObjectByType<CardBanners>();
            if (b == null) { Debug.Log("[HomeLab] no CardBanners on screen"); return; }
            b.Toggle();
        }
    }
}
