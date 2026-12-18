using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Cycles an outline (or graphic) through the rainbow. Used for max-rank 5-star borders and rainbow stars.</summary>
    public class RainbowCycle : MonoBehaviour
    {
        public Outline outline;
        public Graphic graphic;
        public float speed = 0.25f, offset, sat = 0.6f;

        void Update()
        {
            var c = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * speed + offset, 1f), sat, 1f);
            if (outline != null) outline.effectColor = c;
            if (graphic != null) graphic.color = c;
        }
    }

    public static class AscensionUI
    {
        /// <summary>Stars for a hero: each star steps gold, red, purple then rainbow with ascension rank.</summary>
        public static RectTransform Stars(Transform parent, CharacterData c, float size)
        {
            var h = Game.Owned(c.id);
            int asc = h != null ? h.awakening : 0;
            return Stars(parent, c.rarity, asc, size);
        }

        public static RectTransform Stars(Transform parent, int rarity, int asc, float size)
        {
            var row = UI.Node("Stars", parent);
            UI.HLayout(row, 1);
            for (int i = 0; i < rarity; i++)
            {
                var s = UI.Image(row, Ascension.StarColor(rarity, asc, i), UI.Star, "Star");
                UI.Size(s, size, size);
                int tier = asc / rarity + (i < asc % rarity ? 1 : 0);
                if (tier >= 3) { var rc = s.gameObject.AddComponent<RainbowCycle>(); rc.graphic = s; rc.offset = i / (float)rarity; rc.sat = 0.45f; }
            }
            UI.Size(row, rarity * (size + 1), size);
            return row;
        }

        /// <summary>Adds the rarity border, or the animated rainbow border for a max-rank 5-star.</summary>
        public static void Border(Graphic g, CharacterData c, float w)
        {
            UI.Outline(g, UI.RarityColor(c.rarity), w);
            if (!Ascension.Rainbow(c)) return;
            // stepped tablets carry their border as a trim image: cycle that
            var trim = g.transform.Find(UI.TrimName);
            if (trim != null && trim.GetComponent<Image>() != null)
            {
                var rt = g.gameObject.AddComponent<RainbowCycle>();
                rt.graphic = trim.GetComponent<Image>();
                return;
            }
            var o = g.GetComponent<Outline>();
            if (o == null) return;
            var rc = g.gameObject.AddComponent<RainbowCycle>();
            rc.outline = o;
            o.effectDistance = new Vector2(w + 2, -(w + 2));
            var inner = g.gameObject.AddComponent<Outline>();
            inner.effectColor = new Color(1f, 1f, 1f, 0.7f);
            inner.effectDistance = new Vector2(1.5f, -1.5f);
        }

        public static string RankText(CharacterData c)
        {
            var h = Game.Owned(c.id);
            return "+" + (h != null ? h.awakening : 0);
        }
    }
}
