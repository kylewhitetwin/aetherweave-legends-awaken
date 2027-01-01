using Unity.Scripting.LifecycleManagement;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The loading card (owner, 21 Dec 2026: look 1, "art + tip", for all four 3D screens). The 3D Lodge city, the war
    /// room, the event map and the 3D battle build their whole world in one go; before, the old screen froze for a
    /// moment on a phone. Now GameRoot shows this card first, lets it draw, builds the screen behind it, then fills the
    /// bar and fades it out. Each place has its own art and hero: the city and the hero you're visiting (or your
    /// companion); the council chamber and your team's leader; the event's art and featured hero; dusk and a hero from
    /// your team. A random gameplay tip sits under the name.
    /// </summary>
    public static partial class LoadingScreen
    {
        /// <summary>True while the card covers the screen. The 3D screens hold their openings (unroll, descent) till it lifts.</summary>
        [AutoStaticsCleanup] public static bool Covering { get; private set; }
        /// <summary>True from the card's start until the screen behind it is built: other navigation waits for that
        /// (after it, a screen may move on at once, e.g. back out if it can't open).</summary>
        [AutoStaticsCleanup] public static bool BeforeBuild { get; private set; }

        public static bool For(ScreenId id, object arg = null)
        {
            if (id == ScreenId.Battle) return Settings.StageBattle;
            if (id == ScreenId.HearthMap) return !CampaignMapScreen.CityLoaded;   // the city stays in memory: only the first visit waits
            return id == ScreenId.Lodge3D || id == ScreenId.CampaignMap3D || id == ScreenId.CampaignBoard3D || id == ScreenId.Battle3D || id == ScreenId.BattleStage || id == ScreenId.Tactics;
        }

        static readonly string[] Tips =
        {
            "Ember beats Verdant, Verdant beats Tide, Tide beats Ember.",
            "Solar and Arcane each hit the other harder.",
            "Front-row heroes take most enemy hits. Put Guardians there.",
            "Arrow Line puts three in the back row: +6% ATK and +8% healing there.",
            "Hearts from the Hearth raise bond: 15 a day, 5 from each hero.",
            "Cleared event missions can be skipped: the rewards, no battle.",
            "First clears of campaign stages give Aether Gems and double hero EXP.",
            "Painted Codices level a hero's Attack, Skill and Ultimate.",
            "Totems raise a hero's rank on his Ascend tab.",
            "Forge weapons with Fang Crystals, then equip them on the Stats tab.",
            "Save up to ten teams as presets and switch before any battle.",
            "Each account level raises max stamina and fills it.",
            "Every 300 summons on the standard banner sends a 5-Star Choice Letter.",
            "Bond opens each hero's own stories under Stories.",
            "Tap your home companion: he has something to say, and bond grows.",
        };

        class Look { public Sprite art; public CharacterData hero; public string title, sub; }

        static Look LookFor(ScreenId id, object arg)
        {
            var db = Game.DB;
            var team = Game.Team();
            CharacterData lead = team.Count > 0 ? team[0] : Game.Companion();
            switch (id)
            {
                case ScreenId.Lodge3D:
                    return new Look { art = db.Background("market"), hero = (arg as CharacterData) ?? Game.Companion(), title = "Tonatitlan", sub = "Entering the 3D Lodge" };
                case ScreenId.HearthMap:
                    return new Look { art = db.Background("market"), hero = Game.Companion(), title = "Tonatitlan", sub = "The Hearth" };
                case ScreenId.CampaignMap3D:
                    return new Look { art = db.Background("council"), hero = lead, title = "The War Room", sub = "Story" };
                case ScreenId.Tactics:
                    return new Look { art = db.Background("dusk"), hero = lead, title = "The Shattered Arches", sub = "Tactics  ·  beta" };
                case ScreenId.CampaignBoard3D:
                {
                    var ev = (arg as EventData) ?? db.ActiveEvent;
                    return new Look { art = ev != null && ev.background != null ? ev.background : db.Background("festival"), hero = ev != null && ev.featuredHero != null ? ev.featuredHero : lead, title = ev != null ? ev.displayName : "Event", sub = "Event map  ·  beta" };
                }
                case ScreenId.Battle:
                {
                    var req = arg as BattleRequest ?? new BattleRequest { stage = arg as StageData };
                    var o = new BattleOutcome(req);
                    var s = o.Stage;
                    return new Look { art = s != null && s.background != null ? s.background : db.Background("dusk"), hero = team.Count > 0 ? team[Random.Range(0, team.Count)] : lead, title = s != null && !o.IsEvent && !o.IsTower && !o.IsDungeon && !o.IsTrial ? s.displayName : o.StageLabel, sub = s != null && !o.IsEvent && !o.IsTower && !o.IsDungeon && !o.IsTrial ? "Stage " + s.id : "Into battle" };
                }
                default:
                    return new Look { art = db.Background("dusk"), hero = team.Count > 0 ? team[Random.Range(0, team.Count)] : lead, title = "Into Battle", sub = "Battle simulation  ·  prototype" };
            }
        }

        /// <summary>Shows the card, waits for it to be drawn, runs <paramref name="build"/> (the heavy part), then
        /// fills the bar and fades out. The card stays at least a moment, so it never just flickers.</summary>
        public static IEnumerator Run(RectTransform layer, ScreenId id, object arg, System.Action build)
        {
            Covering = true; BeforeBuild = true;
            var look = LookFor(id, arg);
            var root = UI.Fill(UI.Node("Loading", layer));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var block = UI.Image(root, new Color32(12, 8, 6, 255), null, "Block");
            UI.Fill(block.rectTransform); block.raycastTarget = true;   // nothing behind takes taps meanwhile
            if (look.art != null) UI.Cover(root, look.art, Color.white);
            // darker toward the foot, where the words are
            var shade = UI.Image(root, Color.white, null, "Shade");
            UI.Fill(shade.rectTransform); shade.raycastTarget = false;
            shade.sprite = Gradient(); shade.color = Color.white;
            if (look.hero != null)
            {
                var owned = Game.Owned(look.hero.id);
                var body = look.hero.Body(owned != null ? owned.costume : 0);
                if (body != null)
                {
                    var hb = UI.Image(root, Color.white, body, "Hero");
                    hb.preserveAspect = true; hb.raycastTarget = false;
                    var rt = hb.rectTransform;
                    rt.anchorMin = new Vector2(0.62f, 0.02f); rt.anchorMax = new Vector2(0.99f, 0.97f);
                    rt.offsetMin = rt.offsetMax = Vector2.zero;
                }
            }
            var title = UI.Text(root, look.title.ToUpperInvariant(), 64, UI.Gold, TextAnchor.LowerLeft, false, FontStyle.Bold);
            UI.Place(title.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(70, 300), new Vector2(1100, 80));
            title.rectTransform.pivot = new Vector2(0, 0); title.rectTransform.anchoredPosition = new Vector2(70, 250);
            UI.Shadow(title, 3);
            var sub = UI.Text(root, look.sub, 34, new Color32(230, 215, 190, 255), TextAnchor.UpperLeft, false, FontStyle.Italic);
            sub.rectTransform.pivot = new Vector2(0, 1);
            UI.Place(sub.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(72, 246), new Vector2(1000, 48));
            sub.rectTransform.pivot = new Vector2(0, 1); sub.rectTransform.anchoredPosition = new Vector2(72, 246);
            UI.Shadow(sub, 2);
            var tipBox = UI.Image(root, new Color(0.08f, 0.05f, 0.03f, 0.86f), UI.Rounded, "Tip");
            tipBox.rectTransform.pivot = new Vector2(0, 0);
            UI.Place(tipBox.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(70, 100), new Vector2(1060, 70));
            tipBox.rectTransform.pivot = new Vector2(0, 0); tipBox.rectTransform.anchoredPosition = new Vector2(70, 100);
            UI.Outline(tipBox, new Color32(150, 110, 55, 255), 2);
            var tip = UI.Text(tipBox.transform, "Tip: " + Tips[Random.Range(0, Tips.Length)], 28, new Color32(235, 225, 205, 255), TextAnchor.MiddleLeft);
            UI.Fill(tip.rectTransform, 22, 4, 16, 4);
            // the bar along the foot
            var track = UI.Image(root, new Color32(20, 14, 10, 230), UI.Pill, "Track");
            track.rectTransform.anchorMin = new Vector2(0, 0); track.rectTransform.anchorMax = new Vector2(1, 0);
            track.rectTransform.pivot = new Vector2(0.5f, 0);
            track.rectTransform.offsetMin = new Vector2(70, 46); track.rectTransform.offsetMax = new Vector2(-70, 72);
            UI.Outline(track, new Color32(120, 90, 50, 255), 2);
            var fill = UI.Image(track.transform, UI.Gold, UI.Pill, "Fill");
            var frt = fill.rectTransform; frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0f, 1f);
            frt.offsetMin = new Vector2(4, 4); frt.offsetMax = new Vector2(-4, -4);
            var pct = UI.Text(root, "0%", 26, UI.Gold, TextAnchor.LowerRight, false, FontStyle.Bold);
            pct.rectTransform.anchorMin = pct.rectTransform.anchorMax = new Vector2(1, 0); pct.rectTransform.pivot = new Vector2(1, 0);
            pct.rectTransform.anchoredPosition = new Vector2(-72, 78); pct.rectTransform.sizeDelta = new Vector2(160, 36);
            UI.Shadow(pct, 2);

            System.Action<float> set = k =>
            {
                k = Mathf.Clamp01(k);
                frt.anchorMax = new Vector2(k, 1f);
                pct.text = Mathf.RoundToInt(k * 100f) + "%";
            };
            float shown = Time.realtimeSinceStartup;
            // owner, 21 Dec: fade in over the old screen (it popped in too abruptly), the bar starting to fill
            group.alpha = 0f;
            for (float f = 0f; f < 1f; f += Time.unscaledDeltaTime / 0.35f)
            {
                float e = f * f * (3f - 2f * f);
                group.alpha = e; set(0.3f * e);
                yield return null;
            }
            group.alpha = 1f; set(0.3f);
            yield return null;   // drawn in full before the build (the frozen moment)
            try { build(); }
            catch (System.Exception e) { Debug.LogException(e); }
            BeforeBuild = false;
            set(0.82f);
            yield return null;
            // stay up at least 1.2 s in all (with the fade in), filling to the end
            float from = 0.82f, t = 0f, rest = Mathf.Max(0.25f, 1.2f - (Time.realtimeSinceStartup - shown));
            while (t < rest) { t += Time.unscaledDeltaTime; set(Mathf.Lerp(from, 1f, t / rest)); yield return null; }
            set(1f);
            Covering = false;
            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime / 0.35f)
            {
                if (group == null) yield break;
                group.alpha = a; yield return null;
            }
            if (root != null) Object.Destroy(root.gameObject);
        }

        [AutoStaticsCleanup] static Sprite gradient;
        /// <summary>Clear at the top, dark brown at the foot.</summary>
        static Sprite Gradient()
        {
            if (gradient != null) return gradient;
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[64];
            for (int y = 0; y < 64; y++)
            {
                float v = y / 63f;   // 0 at the foot
                float a = Mathf.Clamp01((0.68f - v) / 0.68f);
                px[y] = new Color32(10, 6, 4, (byte)(40 + 200 * a * a));
            }
            tex.SetPixels32(px); tex.Apply();
            gradient = Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f));
            return gradient;
        }
    }
}
