using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The daily login (Kyle, 29 Dec, from the picture he approved): a different hero greets you each day (Greeter), and the week's seven gifts stand as
    /// tiles, today's glowing and the seventh the largest. The same tiles are the Codex's Login tab. Rewards: Login.Check.
    /// </summary>
    public static class LoginUI
    {
        /// <summary>What the daily login is called wherever the player sees it (Kyle, 29 Dec).</summary>
        public const string Title = "Tribute";

        /// <summary>next: Settings > Testing goes through the greeters one by one.</summary>
        public static void Show(int day, bool next = false)
        {
            var c = next ? Greeter.Next() : Greeter.Today();
            var m = GameRoot.I.Modal(900);
            var page = (RectTransform)m.parent;
            m.gameObject.SetActive(false);
            CoverScreen.On(UI.Image(page, new Color(0.09f, 0.065f, 0.05f, 1f), UI.White, "Back")).raycastTarget = true;
            UI.Cover(page, HomeScreen.HomeBackground(), new Color(0.5f, 0.46f, 0.43f, 1f)).raycastTarget = false;
            var f = ResultsUI.Frame(page, "Login");

            var h = c != null ? Game.Owned(c.id) : null;
            if (h != null)
            {
                var portrait = c.GetPortrait(h.costume); var tint = c.GetTint(h.costume);
                Sprite art = null;
                if (portrait != null)
                {
                    if (h.costume == 0) { art = Resources.Load<Sprite>("Reactions/" + portrait.name + "_pleased"); if (art == null) art = Resources.Load<Sprite>("Reactions/" + c.id + "_pleased"); }
                    if (art == null) art = Resources.Load<Sprite>("HomeCutouts/" + portrait.name);
                }
                var body = art != null ? HomeScreen.CutoutArt(f, art, tint) : UI.FadedArt(f, portrait, tint);
                body.raycastTarget = false;
                ResultsUI.At(body.rectTransform, -50, 250, 860, 860);
                var bub = UI.Image(f, new Color32(255, 248, 234, 250), UI.ParchmentTablet, "Bubble"); bub.raycastTarget = false; ResultsUI.At(bub.rectTransform, 50, 56, 610, 184);
                UI.BubblePaper(bub, 184); UI.Trim(bub, UI.Sandstone, true);
                ResultsUI.Line(bub.transform, c.ShortName, 27, new Color32(138, 74, 26, 255), 30, 16, 540, 34, false, TextAnchor.MiddleLeft, 0).fontStyle = FontStyle.Bold;
                ResultsUI.Line(bub.transform, Game.DB.Greeting(c, System.DateTime.Now.Hour), 31, new Color32(42, 26, 16, 255), 30, 52, 552, 116, false, TextAnchor.UpperLeft, 0).fontStyle = FontStyle.Italic;
            }
            var pan = UI.Image(f, new Color(0.098f, 0.078f, 0.066f, 0.97f), UI.Rounded, "Panel"); ResultsUI.At(pan.rectTransform, 700, 50, 1180, 980);
            UI.Trim(pan, Color.white);
            ResultsUI.Line(pan.transform, Title + " received", 58, UI.GoldBright, 60, 30, 1060, 74, true).fontStyle = FontStyle.Bold;
            ResultsUI.Line(pan.transform, "Day " + day + ". It's in your inventory.", 30, UI.Parchment, 60, 106, 1060, 44, false);
            Days(pan.transform, 40, 170, 1100, 610, day);
            var b = UI.Button(pan.transform, "Thank you!", GameRoot.I.CloseModal, BtnStyle.Gold, 42);
            ResultsUI.At((RectTransform)b.transform, 365, 812, 450, 130);
            AudioManager.I.Sfx("coin");
        }

        /// <summary>The Codex's Login tab: the week's gifts, and what a visit brings.</summary>
        public static void Body(RectTransform page)
        {
            GameRoot.ModalText(page, "Come by each day for " + Game.DB.dailyGems + " Aether Gems and Fang Crystals. After day 7 it starts again.", 28, UI.Parchment);
            var n = UI.Node("Days", page); UI.Size(n, -1, 640);
            var inner = UI.Node("Week", n); UI.Place(inner, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(1400, 640));
            Days(inner, 0, 6, 1400, 620, Game.Save.loginDay);
        }

        static void Days(Transform p, float x0, float y0, float w, float h, int day)
        {
            var db = Game.DB;
            const float gap = 14f;
            float tw = (w - gap * 3) / 4f, th = (h - gap) / 2f;
            var gem = UI.GemIcon != null ? UI.GemIcon : AccountScreen.IconFor(ShopItemKind.Gems);
            bool here = Game.Save.loginDate == Game.Today;
            for (int i = 1; i <= 7; i++)
            {
                bool today = i == day && here, got = i < day || i == day && !here, big = i == 7;
                float x = x0 + ((i - 1) % 4) * (tw + gap), y = y0 + ((i - 1) / 4) * (th + gap), mine = big ? tw * 2 + gap : tw;
                if (today)
                {
                    var glow = UI.Image(p, new Color(1f, 0.82f, 0.42f, 0.7f), UI.Soft, "Glow"); glow.raycastTarget = false; ResultsUI.At(glow.rectTransform, x - 60, y - 60, mine + 120, th + 120);
                }
                var t = UI.Image(p, today ? new Color(0.3f, 0.19f, 0.07f, 1f) : new Color(0.075f, 0.055f, 0.04f, 0.97f), UI.RoundedSmall, "Day" + i); t.raycastTarget = false;
                ResultsUI.At(t.rectTransform, x, y, mine, th);
                UI.Trim(t, today || big ? Color.white : UI.SandstoneDark);
                ResultsUI.Line(t.transform, today ? "Today" : "Day " + i, 32, today || big ? UI.GoldBright : UI.Parchment, 10, 18, mine - 20, 44, false).fontStyle = FontStyle.Bold;
                int fangs = db.loginFangs != null && db.loginFangs.Length >= i ? db.loginFangs[i - 1] : 2, gems = db.dailyGems + (big ? db.loginDay7Gems : 0);
                float s = big ? 140 : 110, half = mine * 0.5f, inset = big ? 40 : 8;
                for (int k = 0; k < 2; k++)
                {
                    float cx = k == 0 ? half * 0.5f + inset : half * 1.5f - inset;
                    var pic = k == 0 ? gem : db.fangIcon;
                    var ic = UI.Image(t.transform, got ? new Color(0.45f, 0.43f, 0.42f, 1f) : Color.white, pic != null ? pic : UI.Diamond, "Gift"); ic.preserveAspect = true; ic.raycastTarget = false;
                    ResultsUI.At(ic.rectTransform, cx - s * 0.5f, 70 + (110 - s) * 0.3f, s, s);
                    ResultsUI.Line(t.transform, k == 0 ? gems.ToString("N0") : "×" + fangs, 32, got ? UI.Mute : k == 0 ? (Color)new Color32(160, 228, 255, 255) : UI.GoldLight, cx - 70, th - 78, 140, 44, false).fontStyle = FontStyle.Bold;
                }
                if (!got) continue;
                var tick = UI.Image(t.transform, Color.white, UI.CtlCheck != null ? UI.CtlCheck : UI.Diamond, "Tick"); tick.preserveAspect = true; tick.raycastTarget = false;
                ResultsUI.At(tick.rectTransform, half - 50, 80, 100, 100);
            }
        }
    }
}
