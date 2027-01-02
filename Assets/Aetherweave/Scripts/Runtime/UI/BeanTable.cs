using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>What the two bean games share on their table (Kyle, 2 Jan 2027): a cup of his own for everyone (Resources/Hearth/Beans/cup_ and his
    /// card id; cup for whoever has none), and a burning oil lamp whose light moves.</summary>
    public class BeanTable
    {
        public static Texture2D Art(string n) { return Resources.Load<Texture2D>("Hearth/Beans/" + n); }
        public static Texture2D CupOf(string card) { return Art("cup_" + card) ?? Art("cup"); }

        /// <summary>The dark line where a cup stands on the cloth, inside its long shadow.</summary>
        public static Image Contact(RectTransform shadow, float right, float up, float w, float h) { var i = UI.Image(shadow, new Color(0.02f, 0.008f, 0f, 0.85f), UI.Soft, "Contact"); i.raycastTarget = false; UI.Place(i.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(right, up), new Vector2(w, h)); return i; }

        readonly Image pool, glow; readonly Fx fire; readonly Vector2 tip; readonly float size; float next, flare;
        /// <summary>How bright the light is just now, about 1; it trembles.</summary>
        public float Light { get; private set; }

        /// <summary>A lamp on the table: its middle and its width; its spout points left.</summary>
        public BeanTable(Transform parent, float x, float y, float w)
        {
            Light = 1f; size = w; tip = new Vector2(x - 0.407f * w, y + 0.03f * w); pool = Soft(parent, "LampLight", tip + new Vector2(-w * 0.6f, -w * 0.5f), new Vector2(w * 7f, w * 2.5f)); var s = Soft(parent, "LampShadow", new Vector2(x + w * 0.06f, y - w * 0.2f), new Vector2(w * 1.05f, w * 0.26f)); s.color = new Color(0.03f, 0.01f, 0f, 0.85f);
            var pic = UI.Node("Lamp", parent).gameObject.AddComponent<RawImage>(); pic.texture = Art("lamp"); pic.raycastTarget = false; UI.Place(pic.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(w, w * 0.536f)); glow = Soft(parent, "LampGlow", tip + new Vector2(0, w * 0.14f), new Vector2(w * 2f, w * 2f)); fire = new Fx(UI.Fill(UI.Node("LampFire", parent)), Color.white, 30); Tick(0f);
        }
        static Image Soft(Transform p, string name, Vector2 at, Vector2 size) { var i = UI.Image(p, Color.clear, UI.Soft, name); i.raycastTarget = false; UI.Place(i.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), at, size); return i; }

        /// <summary>A knock on the table, or a shout: the flame leaps.</summary>
        public void Flare() { flare = 1f; }

        public void Tick(float dt)
        {
            float now = Time.unscaledTime; flare = Mathf.MoveTowards(flare, 0f, dt * 1.5f); Light = Settings.ReduceMotion ? 1f : 0.93f + 0.05f * Mathf.Sin(now * 8.3f) * Mathf.Sin(now * 3.1f) + 0.04f * Mathf.Sin(now * 13.7f) + 0.35f * flare;
            pool.color = new Color(1f, 0.66f, 0.28f, 0.34f * Light); glow.color = new Color(1f, 0.7f, 0.32f, 0.5f * Light); next -= dt; if (next <= 0f)
            {
                next = 0.055f; float k = size / 200f * (1f + 0.5f * flare); fire.Add("flame", tip + new Vector2(Random.Range(-2f, 2f), 18f * k), new Vector2(Random.Range(-4f, 4f), 26f * k), Random.Range(0.3f, 0.45f), new Vector2(23f, 50f) * k * Random.Range(0.85f, 1.15f), new Color(1f, 0.86f, 0.62f, 0.8f), 0f, 0f, 0f, -0.35f, 0f, 0f, true); if (flare > 0.5f) fire.Add("spark", tip + new Vector2(0, 30f * k), new Vector2(Random.Range(-60f, 60f), Random.Range(70f, 190f)), 0.9f, Vector2.one * 9f, Fx.Gold, 120f);
            }
            fire.Tick(dt);
        }
    }
}
