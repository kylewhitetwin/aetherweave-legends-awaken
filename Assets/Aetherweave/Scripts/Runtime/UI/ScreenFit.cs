using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Fits the 1920x1080 layout to any screen, phones included.
    /// The canvas is scaled so that a full 1920x1080 box always fits inside the safe area
    /// (the part of the screen not covered by a notch, camera hole or rounded corner).
    /// Wider or taller screens get extra room instead of squeezing the layout.
    /// The <see cref="content"/> rect is kept on the safe area; everything but the
    /// full-screen background is parented to it.
    /// </summary>
    public class ScreenFit : MonoBehaviour
    {
        public static readonly Vector2 Reference = new Vector2(1920, 1080);

        /// <summary>The shape of a long phone held sideways (20:9), and how much of its width the camera hole takes at one end.</summary>
        public const float PhoneShape = 20f / 9f, PhoneHole = 0.036f;

        /// <summary>The computer is showing the game inside a phone-shaped screen (Settings > Display; Kyle, 27 Dec 2026).</summary>
        public static bool PhoneView { get { return !Application.isMobilePlatform && Settings.PhoneView; } }

        /// <summary>The part of the window the game is drawn in: all of it, or the phone's screen in the middle.</summary>
        public static Rect Area { get { return PhoneView ? PhoneIn(Screen.width, Screen.height) : new Rect(0, 0, Screen.width, Screen.height); } }

        /// <summary>The biggest phone screen that fits a window.</summary>
        public static Rect PhoneIn(float w, float h)
        {
            float pw = Mathf.Min(w, h * PhoneShape), ph = pw / PhoneShape;
            return new Rect((w - pw) * 0.5f, (h - ph) * 0.5f, pw, ph);
        }

        /// <summary>The part of the window that is safe to put buttons in.</summary>
        static Rect Safe
        {
            get
            {
                if (PhoneView) { var a = Area; return new Rect(a.x + a.width * PhoneHole, a.y, a.width * (1f - PhoneHole), a.height); }
                Rect safe = Screen.safeArea;
                return safe.width <= 0 || safe.height <= 0 ? new Rect(0, 0, Screen.width, Screen.height) : safe;
            }
        }

        /// <summary>How far the safe area sits in from each screen edge, in canvas units (x = left, y = bottom, z = right, w = top).
        /// A screen can bleed past the safe area by these amounts, e.g. a full-screen backdrop.</summary>
        public static Vector4 Insets
        {
            get
            {
                int w = Screen.width, h = Screen.height;
                Rect safe = Safe, all = Area;
                if (w <= 0 || h <= 0 || safe.width <= 0 || safe.height <= 0) return Vector4.zero;
                float scale = Mathf.Max(0.01f, Mathf.Min(safe.width / Reference.x, safe.height / Reference.y));
                return new Vector4((safe.x - all.x) / scale, (safe.y - all.y) / scale, (all.xMax - safe.xMax) / scale, (all.yMax - safe.yMax) / scale);
            }
        }

        /// <summary>The width of the safe area in canvas units: 1920 on a 16:9 screen, wider on long phones.</summary>
        public static float Width
        {
            get
            {
                Rect safe = Safe;
                float scale = Mathf.Max(0.01f, Mathf.Min(safe.width / Reference.x, safe.height / Reference.y));
                return safe.width / scale;
            }
        }

        public CanvasScaler scaler;
        public RectTransform content;

        Rect lastSafe;
        int lastW, lastH;

        void Start() { Apply(); }
        void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH || Safe != lastSafe) Apply();
            FrameCamera();
        }

        public void Apply()
        {
            int w = Screen.width, h = Screen.height;
            if (w <= 0 || h <= 0 || scaler == null) return;
            Rect safe = Safe;
            lastW = w; lastH = h; lastSafe = safe;

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = Mathf.Max(0.01f, Mathf.Min(safe.width / Reference.x, safe.height / Reference.y));

            if (content != null)
            {
                content.anchorMin = new Vector2(safe.x / w, safe.y / h);
                content.anchorMax = new Vector2((safe.x + safe.width) / w, (safe.y + safe.height) / h);
                content.offsetMin = Vector2.zero;
                content.offsetMax = Vector2.zero;
            }
            DrawPhone(w, h);
        }

        // ---------- the phone's edge around the game (computer only) ----------

        RectTransform phone;
        bool framed;

        /// <summary>The 3D scenes are drawn inside the phone's screen too, so taps and floating bars stay in step.</summary>
        void FrameCamera()
        {
            bool on = PhoneView;
            if (!on && !framed) return;
            var cam = Camera.main;
            if (cam == null || Screen.width <= 0 || Screen.height <= 0) return;
            var a = Area;
            var r = on ? new Rect(a.x / Screen.width, a.y / Screen.height, a.width / Screen.width, a.height / Screen.height) : new Rect(0, 0, 1, 1);
            if (cam.rect != r) cam.rect = r;
            framed = on;
        }

        /// <summary>Dark surrounds above and below (or at the sides), a thin gold edge and the camera hole.</summary>
        void DrawPhone(int w, int h)
        {
            if (phone != null) { Destroy(phone.gameObject); phone = null; }
            if (!PhoneView) return;
            var a = Area;
            float x0 = a.x / w, x1 = a.xMax / w, y0 = a.y / h, y1 = a.yMax / h;
            phone = UI.Fill(UI.Node("PhoneView", transform));
            phone.SetAsLastSibling();
            Part("Below", new Color(0.03f, 0.026f, 0.022f, 1f), 0, 0, 1, y0, true);
            Part("Above", new Color(0.03f, 0.026f, 0.022f, 1f), 0, y1, 1, 1, true);
            Part("Left", new Color(0.03f, 0.026f, 0.022f, 1f), 0, y0, x0, y1, true);
            Part("Right", new Color(0.03f, 0.026f, 0.022f, 1f), x1, y0, 1, y1, true);
            foreach (float y in new[] { y0, y1 })
            {
                var line = Part("Edge", UI.GoldDeep, x0, y, x1, y, false);
                line.offsetMin = new Vector2(0, -2); line.offsetMax = new Vector2(0, 2);
            }
            var hole = UI.Image(phone, Color.black, UI.Circle, "Camera");
            hole.raycastTarget = false;
            var hr = hole.rectTransform;
            hr.anchorMin = hr.anchorMax = new Vector2(x0 + (x1 - x0) * PhoneHole * 0.5f, (y0 + y1) * 0.5f);
            hr.sizeDelta = new Vector2(48, 48); hr.anchoredPosition = Vector2.zero;
        }

        RectTransform Part(string name, Color c, float x0, float y0, float x1, float y1, bool blocks)
        {
            var im = UI.Image(phone, c, UI.White, name);
            im.raycastTarget = blocks;   // the game under the surround can't be tapped
            var r = im.rectTransform;
            r.anchorMin = new Vector2(x0, y0); r.anchorMax = new Vector2(x1, y1);
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }
    }
}
