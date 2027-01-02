using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Fits the 1920x1080 layout to any screen, phones included.
    /// The canvas is scaled so that a full 1920x1080 box always fits inside the safe area
    /// (the part of the screen not covered by a notch, camera hole or rounded corner).
    /// On a phone or tablet the game is always 16:9 (Kyle, 2 Jan 2027: everybody sees the same picture): what is left of the screen is carved
    /// wall, and the camera hole falls in it. A computer's window keeps its own shape: wider or taller ones get extra room.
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

        /// <summary>The shape the game keeps on phones and tablets. 0: each screen shows as much as it has room for, as before 2 Jan 2027.</summary>
        public const float MobileShape = 16f / 9f;
        static bool Boxed { get { return MobileShape > 0f && (Application.isMobilePlatform || PhoneView); } }

        /// <summary>The phone's whole screen (a computer's window, or the phone drawn in the middle of it).</summary>
        static Rect Device { get { return PhoneView ? PhoneIn(Screen.width, Screen.height) : new Rect(0, 0, Screen.width, Screen.height); } }

        /// <summary>The part of the window the game is drawn in.</summary>
        public static Rect Area { get { return Boxed ? BoxIn(Device, DeviceSafe) : Device; } }

        /// <summary>The biggest 16:9 picture clear of the camera hole: in the middle of the screen if the bars beside it are wide enough for the
        /// hole, otherwise in the middle of what is safe.</summary>
        public static Rect BoxIn(Rect all, Rect safe)
        {
            float w = Mathf.Min(safe.width, safe.height * MobileShape), h = w / MobileShape, y = safe.y + (safe.height - h) * 0.5f, x = all.x + (all.width - w) * 0.5f;
            if (x < safe.x - 0.5f || x + w > safe.xMax + 0.5f) x = safe.x + (safe.width - w) * 0.5f;
            return new Rect(x, y, w, h);
        }

        /// <summary>The biggest phone screen that fits a window.</summary>
        public static Rect PhoneIn(float w, float h)
        {
            float pw = Mathf.Min(w, h * PhoneShape), ph = pw / PhoneShape;
            return new Rect((w - pw) * 0.5f, (h - ph) * 0.5f, pw, ph);
        }

        /// <summary>The part of the window that is safe to put buttons in.</summary>
        static Rect Safe { get { return Boxed ? Area : DeviceSafe; } }

        static Rect DeviceSafe
        {
            get
            {
                if (PhoneView) { var a = Device; return new Rect(a.x + a.width * PhoneHole, a.y, a.width * (1f - PhoneHole), a.height); }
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
            bool on = Boxed;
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
            if (!Boxed) return;
            phone = UI.Fill(UI.Node("PhoneView", transform));
            phone.SetAsLastSibling();
            // the wall beside the game (or above and below it, on a tablet), with a thin gold edge where the picture starts
            var d = Device; var b = Area;
            Wall("WallLeft", d.x / w, d.y / h, b.x / w, d.yMax / h); Wall("WallRight", b.xMax / w, d.y / h, d.xMax / w, d.yMax / h);
            Wall("WallBelow", b.x / w, d.y / h, b.xMax / w, b.y / h); Wall("WallAbove", b.x / w, b.yMax / h, b.xMax / w, d.yMax / h);
            if (b.x - d.x > 2f || d.xMax - b.xMax > 2f) foreach (float x in new[] { b.x / w, b.xMax / w }) { var line = Part("Edge", UI.GoldDeep, x, b.y / h, x, b.yMax / h, false); line.offsetMin = new Vector2(-2, 0); line.offsetMax = new Vector2(2, 0); }
            if (b.y - d.y > 2f || d.yMax - b.yMax > 2f) foreach (float y in new[] { b.y / h, b.yMax / h }) { var line = Part("Edge", UI.GoldDeep, b.x / w, y, b.xMax / w, y, false); line.offsetMin = new Vector2(0, -2); line.offsetMax = new Vector2(0, 2); }
            if (!PhoneView) return;
            var a = Device;
            float x0 = a.x / w, x1 = a.xMax / w, y0 = a.y / h, y1 = a.yMax / h;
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

        void Wall(string name, float x0, float y0, float x1, float y1)
        {
            if (x1 - x0 < 0.0005f || y1 - y0 < 0.0005f) return;
            Part(name, new Color(0.03f, 0.026f, 0.022f, 1f), x0, y0, x1, y1, true); if (UI.WallTile == null) return;
            var carved = Part(name + "Carved", Color.white, x0, y0, x1, y1, false).GetComponent<Image>(); carved.sprite = UI.WallTile; carved.type = Image.Type.Tiled; carved.color = new Color(0.34f, 0.32f, 0.3f, 1f);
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
