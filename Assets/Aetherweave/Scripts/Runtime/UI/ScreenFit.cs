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

        /// <summary>How far the safe area sits in from each screen edge, in canvas units (x = left, y = bottom, z = right, w = top).
        /// A screen can bleed past the safe area by these amounts, e.g. a full-screen backdrop.</summary>
        public static Vector4 Insets
        {
            get
            {
                int w = Screen.width, h = Screen.height;
                Rect safe = Screen.safeArea;
                if (w <= 0 || h <= 0 || safe.width <= 0 || safe.height <= 0) return Vector4.zero;
                float scale = Mathf.Max(0.01f, Mathf.Min(safe.width / Reference.x, safe.height / Reference.y));
                return new Vector4(safe.x / scale, safe.y / scale, (w - safe.xMax) / scale, (h - safe.yMax) / scale);
            }
        }

        /// <summary>The width of the safe area in canvas units: 1920 on a 16:9 screen, wider on long phones.</summary>
        public static float Width
        {
            get
            {
                Rect safe = Screen.safeArea;
                if (safe.width <= 0 || safe.height <= 0) safe = new Rect(0, 0, Screen.width, Screen.height);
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
            if (Screen.width != lastW || Screen.height != lastH || Screen.safeArea != lastSafe) Apply();
        }

        public void Apply()
        {
            int w = Screen.width, h = Screen.height;
            if (w <= 0 || h <= 0 || scaler == null) return;
            Rect safe = Screen.safeArea;
            if (safe.width <= 0 || safe.height <= 0) safe = new Rect(0, 0, w, h);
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
        }
    }
}
