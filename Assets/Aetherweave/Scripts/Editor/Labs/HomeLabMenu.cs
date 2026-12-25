using UnityEditor;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Play-mode helpers for the home screen (automated clicks don't reach the Game view, so these test what a tap would).</summary>
    public static class HomeLabMenu
    {
        [MenuItem("Aetherweave/Labs/3D Lodge: bake the city map")]
        static void BakeLodgeMap()
        {
            // with the 3D Lodge open in Play: builds every district, photographs the city from above and saves the map
            var lodge = LodgeCityScreen.OpenNow;
            if (!Application.isPlaying || lodge == null) { EditorUtility.DisplayDialog("City map", "Press Play and open the 3D Lodge first, then run this again.", "OK"); return; }
            string said = lodge.BakeCityMap();
            AssetDatabase.Refresh();
            Debug.Log("[LodgeMap] " + said);
            EditorUtility.DisplayDialog("City map", said, "OK");
        }

        [MenuItem("Aetherweave/Labs/Farm: time of day (Auto, Dawn, Day, Dusk, Night)")]
        static void FarmTime()
        {
            // cycles Auto > Dawn > Day > Dusk > Night > Auto and reopens the farm with it
            FarmScreen.TodOverride = FarmScreen.TodOverride >= 3 ? -1 : FarmScreen.TodOverride + 1;
            string[] names = { "Dawn", "Day", "Dusk", "Night" };
            Debug.Log("[FarmLab] time of day: " + (FarmScreen.TodOverride < 0 ? "Auto (the clock)" : names[FarmScreen.TodOverride]));
            if (GameRoot.I != null && Application.isPlaying) GameRoot.I.Navigate(ScreenId.Farm);
        }

        [MenuItem("Aetherweave/Labs/3D Lodge: weather (Auto, Clear, Rain, Storm, Mist)")]
        static void LodgeWeather()
        {
            // cycles Auto > Clear > Rain > Storm > Mist > Auto and reopens the 3D Lodge with it
            LodgeCityScreen.WeatherOverride = LodgeCityScreen.WeatherOverride >= 3 ? -1 : LodgeCityScreen.WeatherOverride + 1;
            string[] names = { "Clear", "Rain", "Storm", "Mist" };
            Debug.Log("[LodgeLab] weather: " + (LodgeCityScreen.WeatherOverride < 0 ? "Auto (the day's own)" : names[LodgeCityScreen.WeatherOverride]));
            if (GameRoot.I != null && Application.isPlaying) GameRoot.I.Navigate(ScreenId.Lodge3D);
        }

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

        [MenuItem("Aetherweave/Labs/Home: poke the companion (and report the reaction face)")]
        static void Poke()
        {
            var cur = typeof(GameRoot).GetField("current", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var home = GameRoot.I != null && cur != null ? cur.GetValue(GameRoot.I) as HomeScreen : null;
            if (home == null) { Debug.Log("[HomeLab] not on the home screen"); return; }
            var c = Game.Companion(); var h = c != null ? Game.Owned(c.id) : null;
            var portrait = c != null ? c.GetPortrait(h.costume) : null;
            string pn = portrait != null ? portrait.name : "(none)";
            var face = portrait != null ? Resources.Load<Sprite>("Reactions/" + pn + "_pleased") : null;
            var faceTex = portrait != null ? Resources.Load<Texture2D>("Reactions/" + pn + "_pleased") : null;
            var rf = typeof(HomeScreen).GetField("reaction", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var reaction = rf != null ? rf.GetValue(home) as CanvasGroup : null;
            Debug.Log("[HomeLab] companion " + (c != null ? c.id : "-") + " costume " + (h != null ? h.costume : -1) + " portrait '" + pn + "' face sprite " + (face != null) + " face texture " + (faceTex != null) + " reaction object " + (reaction != null));
            var cut = portrait != null ? Resources.Load<Sprite>("HomeCutouts/" + pn) : null;
            if (cut != null) Debug.Log("[HomeLab] cut-out texture " + cut.texture.width + "x" + cut.texture.height + " rect " + cut.rect + " textureRect " + cut.textureRect + " packed " + cut.packed);
            if (face != null) Debug.Log("[HomeLab] face texture " + face.texture.width + "x" + face.texture.height + " rect " + face.rect + " textureRect " + face.textureRect);
            var art = typeof(HomeScreen).GetField("companionArt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(home) as UnityEngine.UI.RawImage;
            if (art != null) Debug.Log("[HomeLab] shown uvRect " + art.uvRect + " size " + art.rectTransform.rect.size + " scale " + art.rectTransform.localScale);
            typeof(HomeScreen).GetMethod("Tap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(home, null);
        }

        [MenuItem("Aetherweave/Labs/UI: quiet rims on or off")]
        static void QuietRims()
        {
            UI.QuietRims = !UI.QuietRims;
            if (GameRoot.I != null) GameRoot.I.RefreshScreen();
            Debug.Log("[Labs] Quiet rims " + (UI.QuietRims ? "on (bronze everyday buttons, flat chips and slots)" : "off (gold everywhere)"));
        }
    }
}
