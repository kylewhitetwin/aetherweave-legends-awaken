using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    public enum BtnStyle { Gold, Dark, Ghost, Chip, ChipOn, Teal }

    /// <summary>Builds the gold-framed fantasy UI from code: procedural sprites, text, buttons, layouts and tweens.</summary>
    public static class UI
    {
        public static Font Body, Title;

        /// <summary>Set by Aetherweave > Android > Preview Phone Layout, so the phone layout can be checked in the editor.</summary>
        public static bool ForcePhone;
        /// <summary>True on phones and tablets (or when previewing): bigger text, bigger touch areas, touch wording.</summary>
        public static bool Phone { get { return Application.isMobilePlatform || ForcePhone; } }
        /// <summary>On phones, small text grows by up to 3 points, to a minimum of about 19 and at most 22.</summary>
        public static int PhoneSize(int size)
        {
            if (Settings.LargeText) return size < 26 ? Mathf.Min(26, size + 5) : size; // Settings > Large text, any platform
            return Phone && size < 22 ? Mathf.Min(22, size + 3) : size;
        }
        /// <summary>Picks the phone or the desktop wording.</summary>
        public static string ByDevice(string phone, string desktop) { return Phone ? phone : desktop; }
        public static readonly Color Gold = new Color32(232, 196, 108, 255);
        public static readonly Color GoldLight = new Color32(246, 221, 146, 255);
        public static readonly Color GoldDark = new Color32(168, 129, 58, 255);
        public static readonly Color Ink = new Color32(246, 236, 216, 255);
        public static readonly Color Mute = new Color32(189, 176, 201, 255);
        public static readonly Color Bg = new Color32(16, 10, 28, 255);
        public static readonly Color PanelColor = new Color32(22, 13, 36, 238);
        public static readonly Color PanelLight = new Color32(60, 36, 92, 240);
        public static readonly Color Line = new Color32(232, 196, 108, 115);
        public static readonly Color Red = new Color32(255, 90, 106, 255);
        public static readonly Color Green = new Color32(126, 224, 160, 255);
        public static readonly Color Pink = new Color32(255, 106, 138, 255);
        public static readonly Color DarkText = new Color32(43, 22, 6, 255);

        public static Sprite Rounded, RoundedSmall, Pill, Circle, Soft, Ring, Star, Heart, Diamond, White, Shield, Hexagon, HexRing, Triangle;

        public static Color RarityColor(int r)
        {
            return r >= 5 ? (Color)new Color32(255, 197, 74, 255) : r == 4 ? (Color)new Color32(184, 107, 255, 255) : (Color)new Color32(90, 160, 255, 255);
        }

        public static void Init()
        {
            var builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Body = Game.DB != null && Game.DB.bodyFont != null ? Game.DB.bodyFont : builtin;
            Title = Game.DB != null && Game.DB.titleFont != null ? Game.DB.titleFont : Body;
            if (Rounded != null) return;
            Rounded = RoundRect(64, 18);
            RoundedSmall = RoundRect(32, 8);
            Pill = RoundRect(64, 31);
            Circle = Make(128, (x, y) => Edge(0.5f - Len(x - 0.5f, y - 0.5f), 128));
            Soft = Make(128, (x, y) => { float d = Len(x - 0.5f, y - 0.5f) * 2f; return Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d); });
            Ring = Make(256, (x, y) => { float d = Len(x - 0.5f, y - 0.5f); return Mathf.Min(Edge(0.5f - d, 256), Edge(d - 0.47f, 256)); });
            Diamond = Make(64, (x, y) => Edge(0.5f - (Mathf.Abs(x - 0.5f) + Mathf.Abs(y - 0.5f)), 64));
            Star = Make(128, StarShape);
            Heart = Make(128, HeartShape);
            Shield = Make(128, ShieldShape);
            Triangle = Make(64, (x, y) => { float ty = Mathf.Abs(y - 0.5f); return Mathf.Clamp01(((1f - x) * 0.5f - ty) * 64f + 0.5f) * (x > 0.02f ? 1f : 0f); });
            Hexagon = Make(256, (x, y) => Edge(0.47f - Hex(x - 0.5f, y - 0.5f), 256));
            HexRing = Make(256, (x, y) => { float d = Hex(x - 0.5f, y - 0.5f); return Mathf.Min(Edge(0.47f - d, 256), Edge(d - 0.43f, 256)); });
            var tex = new Texture2D(4, 4);
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            tex.SetPixels(px); tex.Apply();
            White = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        }

        static float Len(float x, float y) { return Mathf.Sqrt(x * x + y * y); }
        static float Edge(float d, int size) { return Mathf.Clamp01(d * size + 0.5f); }

        static Sprite Make(int size, Func<float, float, float> alpha, int border = 0)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float a = 0;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                            a += alpha((x + 0.25f + sx * 0.5f) / size, (y + 0.25f + sy * 0.5f) / size);
                    px[y * size + x] = new Color(1, 1, 1, a / 4f);
                }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        static Sprite RoundRect(int size, int radius)
        {
            float r = radius / (float)size;
            return Make(size, (x, y) =>
            {
                float dx = Mathf.Max(Mathf.Max(r - x, x - (1 - r)), 0);
                float dy = Mathf.Max(Mathf.Max(r - y, y - (1 - r)), 0);
                return Edge(r - Len(dx, dy), size);
            }, radius + 1);
        }

        static float StarShape(float x, float y)
        {
            float px = x - 0.5f, py = y - 0.47f;
            float ang = Mathf.Atan2(py, px), d = Len(px, py);
            float k = (ang / (2 * Mathf.PI) * 5f + 0.25f);
            float f = Mathf.Abs(Mathf.Repeat(k, 1f) - 0.5f) * 2f;
            float rad = Mathf.Lerp(0.2f, 0.48f, f * f);
            return Mathf.Clamp01((rad - d) * 128 + 0.5f);
        }

        /// <summary>Distance to the edge of a flat-topped hexagon of "radius" 1 (scaled to the unit square).</summary>
        static float Hex(float x, float y)
        {
            x = Mathf.Abs(x); y = Mathf.Abs(y);
            return Mathf.Max(x * 0.8660254f + y * 0.5f, y);
        }

        static float ShieldShape(float x, float y)
        {
            float px = x - 0.5f, py = y - 0.5f;
            // texture y runs bottom to top: flat top edge, rounded point at the bottom
            if (py > 0.38f || Mathf.Abs(px) > 0.4f) return 0f;
            if (py >= 0f) return 1f;
            float w = 0.4f * Mathf.Sqrt(Mathf.Clamp01(1f - (py * py) / (0.46f * 0.46f)));
            return Mathf.Clamp01((w - Mathf.Abs(px)) * 128 + 0.5f) * (py > -0.46f ? 1f : 0f);
        }

        static float HeartShape(float x, float y)
        {
            float px = (x - 0.5f) * 2.6f, py = (y - 0.45f) * 2.6f;
            float v = Mathf.Pow(px * px + py * py - 1, 3) - px * px * py * py * py;
            return v <= 0 ? 1f : 0f;
        }

        // ---------- nodes ----------

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Fill(RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static Image Image(Transform parent, Color c, Sprite s = null, string name = "Image")
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s;
            img.color = c;
            if (s != null && s.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            img.raycastTarget = false;
            return img;
        }

        public static Image Panel(Transform parent, Color? fill = null, bool frame = true, string name = "Panel")
        {
            var img = Image(parent, fill ?? PanelColor, Rounded, name);
            img.raycastTarget = true;
            if (frame) Outline(img, Line, 2);
            return img;
        }

        public static void Outline(Graphic g, Color c, float w)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = c;
            o.effectDistance = new Vector2(w, -w);
        }

        public static void Shadow(Graphic g, float d = 3)
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.75f);
            s.effectDistance = new Vector2(d * 0.5f, -d);
        }

        public static Text Text(Transform parent, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool title = false, FontStyle style = FontStyle.Normal)
        {
            var rt = Node("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = title ? Title : Body;
            t.text = s;
            t.fontSize = PhoneSize(size);
            t.color = c;
            t.alignment = a;
            t.fontStyle = style;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string label, Action onClick, BtnStyle style = BtnStyle.Gold, int fontSize = 26)
        {
            var img = Image(parent, Color.white, style == BtnStyle.Chip || style == BtnStyle.ChipOn ? Pill : Rounded, "Button");
            img.raycastTarget = true;
            var g = img.gameObject.AddComponent<UIGradient>();
            Color textColor;
            switch (style)
            {
                case BtnStyle.Gold: g.top = GoldLight; g.bottom = new Color32(185, 138, 53, 255); textColor = DarkText; Outline(img, new Color(1, 0.95f, 0.75f, 0.6f), 1.5f); break;
                case BtnStyle.Dark: g.top = new Color32(69, 48, 95, 255); g.bottom = new Color32(29, 18, 49, 255); textColor = Gold; Outline(img, Line, 1.5f); break;
                case BtnStyle.ChipOn: g.top = GoldLight; g.bottom = Gold; textColor = DarkText; break;
                case BtnStyle.Teal: g.top = new Color32(92, 214, 214, 255); g.bottom = new Color32(22, 112, 138, 255); textColor = Color.white; Outline(img, new Color(0.75f, 1f, 1f, 0.6f), 1.5f); break;
                case BtnStyle.Chip: g.top = new Color(0, 0, 0, 0.45f); g.bottom = new Color(0, 0, 0, 0.45f); textColor = Mute; Outline(img, Line, 1f); break;
                default: g.top = new Color(1, 1, 1, 0.05f); g.bottom = new Color(1, 1, 1, 0.02f); textColor = Ink; Outline(img, Line, 1f); break;
            }
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = ColorBlock.defaultColorBlock;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            cb.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
            cb.colorMultiplier = 1.2f;
            b.colors = cb;
            var nav = Navigation.defaultNavigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            if (onClick != null) b.onClick.AddListener(() => { if (AudioManager.I != null) AudioManager.I.Sfx("click"); Haptics.Tick(); onClick(); });
            img.gameObject.AddComponent<PressScale>();
            if (Phone) TouchPad(img.transform, 6); // 6 keeps clear of neighbours in the tightest layouts (6 apart)
            if (!string.IsNullOrEmpty(label))
            {
                var t = Text(img.transform, label, fontSize, textColor, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                Fill(t.rectTransform, 10, 2, 10, 2);
            }
            return b;
        }

        /// <summary>Puts an icon on the left side of a button, with the label beside it.</summary>
        public static Image IconLabel(Button b, Sprite icon, float size, Color? tint = null)
        {
            if (b == null) return null;
            var t = b.GetComponentInChildren<Text>(true);
            var ic = Image(b.transform, tint ?? Color.white, icon, "Icon");
            ic.preserveAspect = true;
            ic.raycastTarget = false;
            if (icon == null) ic.color = Color.clear;
            Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(size, size));
            if (t != null)
            {
                t.alignment = TextAnchor.MiddleLeft;
                Fill(t.rectTransform, 10 + size + 6, 2, 6, 2);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(12, t.fontSize - 8); t.resizeTextMaxSize = t.fontSize;
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            return ic;
        }

        /// <summary>Makes any graphic clickable.</summary>
        public static Button Click(Graphic g, Action onClick, bool sound = true)
        {
            g.raycastTarget = true;
            var b = g.gameObject.AddComponent<Button>();
            b.targetGraphic = g;
            b.transition = Selectable.Transition.None;
            var nav = Navigation.defaultNavigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            b.onClick.AddListener(() => { if (sound && AudioManager.I != null) AudioManager.I.Sfx("click"); onClick(); });
            return b;
        }

        /// <summary>An invisible area a little larger than a button, so a thumb that lands just outside it still counts.</summary>
        public static Image TouchPad(Transform button, float margin)
        {
            var pad = Image(button, new Color(0, 0, 0, 0), null, "TouchPad");
            pad.raycastTarget = true;
            Fill(pad.rectTransform, -margin, -margin, -margin, -margin);
            pad.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            pad.transform.SetAsFirstSibling();
            return pad;
        }

        /// <summary>Hold for about half a second to run onHold (details popups). A hold doesn't also count as a tap.</summary>
        public static HoldInfo Hold(Graphic g, Action onHold)
        {
            g.raycastTarget = true;
            var lp = g.gameObject.GetComponent<HoldInfo>();
            if (lp == null) lp = g.gameObject.AddComponent<HoldInfo>();
            lp.onHold = onHold;
            return lp;
        }

        /// <summary>A simple drawn gear icon (ring, eight teeth, hub).</summary>
        public static RectTransform Gear(Transform parent, float size, Color c)
        {
            var root = Node("Gear", parent);
            Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            for (int i = 0; i < 8; i++)
            {
                var tooth = Image(root, c, White, "Tooth");
                var rt = tooth.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(size * 0.2f, size * 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.localEulerAngles = new Vector3(0, 0, i * 45f);
            }
            var body = Image(root, c, Circle, "Body");
            Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.78f, size * 0.78f));
            var hub = Image(root, new Color32(29, 18, 49, 255), Circle, "Hub");
            Place(hub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.34f, size * 0.34f));
            return root;
        }

        public static Image Hit(Transform parent, Action onClick)
        {
            var img = Image(parent, new Color(0, 0, 0, 0), null, "Hit");
            Fill(img.rectTransform);
            Click(img, onClick, false);
            return img;
        }

        public static LayoutElement Size(Component c, float w = -1, float h = -1, float flexW = -1, float flexH = -1)
        {
            var le = c.gameObject.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (w >= 0) { le.preferredWidth = w; le.minWidth = w; }
            if (h >= 0) { le.preferredHeight = h; le.minHeight = h; }
            if (flexW >= 0) le.flexibleWidth = flexW;
            if (flexH >= 0) le.flexibleHeight = flexH;
            return le;
        }

        public static VerticalLayoutGroup VLayout(Component c, float spacing, int pad = 0, TextAnchor align = TextAnchor.UpperLeft)
        {
            var l = c.gameObject.AddComponent<VerticalLayoutGroup>();
            l.spacing = spacing; l.padding = new RectOffset(pad, pad, pad, pad); l.childAlignment = align;
            l.childControlWidth = true; l.childControlHeight = true; l.childForceExpandWidth = true; l.childForceExpandHeight = false;
            return l;
        }

        public static HorizontalLayoutGroup HLayout(Component c, float spacing, int pad = 0, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var l = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            l.spacing = spacing; l.padding = new RectOffset(pad, pad, pad, pad); l.childAlignment = align;
            l.childControlWidth = true; l.childControlHeight = true; l.childForceExpandWidth = false; l.childForceExpandHeight = false;
            return l;
        }

        public static GridLayoutGroup Grid(Component c, Vector2 cell, Vector2 spacing)
        {
            var g = c.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = cell; g.spacing = spacing;
            return g;
        }

        public static void FitHeight(Component c)
        {
            var f = c.gameObject.AddComponent<ContentSizeFitter>();
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        /// <summary>A vertical scroll area filling the parent. Returns the content node (with a vertical layout).</summary>
        public static RectTransform Scroll(RectTransform parent, float spacing = 16, int pad = 24)
        {
            var view = Node("Scroll", parent);
            Fill(view);
            var sr = view.gameObject.AddComponent<ScrollRect>();
            var bg = view.gameObject.AddComponent<Image>(); bg.color = new Color(0, 0, 0, 0);
            var vp = Node("Viewport", view); Fill(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            var content = Node("Content", vp);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            VLayout(content, spacing, pad);
            FitHeight(content);
            sr.viewport = vp; sr.content = content; sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40;
            return content;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        public static Image Cover(Transform parent, Sprite s, Color tint)
        {
            var holder = Node("Cover", parent);
            Fill(holder);
            holder.gameObject.AddComponent<RectMask2D>();
            var img = Image(holder, tint, s, "Art");
            img.type = UnityEngine.UI.Image.Type.Simple;
            var f = img.gameObject.AddComponent<AspectRatioFitter>();
            f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            f.aspectRatio = s != null ? s.rect.width / s.rect.height : 16f / 9f;
            return img;
        }

        public static RectTransform Stars(Transform parent, int n, float size, Color? c = null)
        {
            var row = Node("Stars", parent);
            HLayout(row, 1);
            for (int i = 0; i < n; i++)
            {
                var s = Image(row, c ?? RarityColor(5), Star, "Star");
                Size(s, size, size);
            }
            Size(row, n * (size + 1), size);
            return row;
        }

        public static RectTransform Hearts(Transform parent, int filled, int total, float size)
        {
            var row = Node("Hearts", parent);
            HLayout(row, 3);
            for (int i = 0; i < total; i++)
            {
                var s = Image(row, i < filled ? Pink : new Color(1, 1, 1, 0.18f), Heart, "Heart");
                Size(s, size, size);
            }
            Size(row, total * (size + 3), size);
            return row;
        }

        public static Image ElementIcon(Transform parent, Element e, float size)
        {
            var s = Game.DB != null ? Game.DB.ElementIcon(e) : null;
            var img = Image(parent, s != null ? Color.white : ElementInfo.Color(e), s != null ? s : Circle, "Element");
            Size(img, size, size);
            img.rectTransform.sizeDelta = new Vector2(size, size);
            return img;
        }

        public static Image PersonalityIcon(Transform parent, Personality p, float size)
        {
            var icons = Game.DB != null ? Game.DB.personalityIcons : null;
            Sprite s = icons != null && (int)p < icons.Length ? icons[(int)p] : null;
            var img = Image(parent, s != null ? Color.white : Mute, s != null ? s : Circle, "Archetype");
            Size(img, size, size);
            img.rectTransform.sizeDelta = new Vector2(size, size);
            return img;
        }

        /// <summary>A chip button with an icon on the left.</summary>
        public static Button IconChip(Transform parent, Sprite icon, Color iconTint, string label, bool on, Action onClick, float width)
        {
            var b = Button(parent, label, onClick, on ? BtnStyle.ChipOn : BtnStyle.Chip, 20);
            Size(b, width, 50);
            var ts = b.GetComponentsInChildren<Text>(true);
            var t = ts.Length > 0 ? ts[0] : null;
            if (icon != null && t != null)
            {
                var ic = Image(b.transform, iconTint, icon, "Icon");
                ic.preserveAspect = true;
                ic.raycastTarget = false;
                Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(36, 36));
                t.rectTransform.offsetMin = new Vector2(44, t.rectTransform.offsetMin.y);
                t.alignment = TextAnchor.MiddleLeft;
            }
            return b;
        }

        public static Text Tag(Transform parent, string s, Color? c = null)
        {
            var bg = Image(parent, new Color(0.91f, 0.77f, 0.42f, 0.14f), Pill, "Tag");
            Outline(bg, Line, 1);
            var t = Text(bg.transform, s, 18, c ?? Gold, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Fill(t.rectTransform, 12, 0, 12, 0);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            Size(bg, Mathf.Max(60, s.Length * 10 + 30), 34);
            return t;
        }

        // ---------- faded portraits ----------

        static readonly Dictionary<Sprite, Texture2D> fadeCache = new Dictionary<Sprite, Texture2D>();

        /// <summary>A copy of the sprite with a soft radial fade, used for companion, story and cut-in art.
        /// Needs Read/Write enabled on the texture; otherwise returns the plain texture.</summary>
        public static Texture Faded(Sprite s)
        {
            if (s == null) return null;
            Texture2D cached;
            if (fadeCache.TryGetValue(s, out cached) && cached != null) return cached;
            var src = s.texture;
            if (src == null || !src.isReadable) return src;
            var r = s.textureRect;
            int w = (int)r.width, h = (int)r.height;
            Color[] px;
            try { px = src.GetPixels((int)r.x, (int)r.y, w, h); }
            catch (Exception) { return src; }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x / (float)w - 0.5f, dy = y / (float)h - 0.52f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.68f, 0.98f, d));
                    if (y < h * 0.12f) a *= Mathf.SmoothStep(0f, 1f, y / (h * 0.12f));
                    var c = px[y * w + x]; c.a *= a; px[y * w + x] = c;
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels(px); tex.Apply();
            fadeCache[s] = tex;
            return tex;
        }

        public static RawImage FadedArt(Transform parent, Sprite s, Color tint)
        {
            var rt = Node("Art", parent);
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = Faded(s);
            raw.color = tint;
            raw.raycastTarget = false;
            if (s != null && raw.texture == s.texture && s.texture != null)
            {
                var tr = s.textureRect;
                raw.uvRect = new Rect(tr.x / s.texture.width, tr.y / s.texture.height, tr.width / s.texture.width, tr.height / s.texture.height);
            }
            return raw;
        }

        // ---------- tweens ----------

        public static Coroutine Tween(float seconds, Action<float> step, Action done = null)
        {
            return GameRoot.I.StartCoroutine(TweenRoutine(seconds, step, done));
        }

        public static IEnumerator TweenRoutine(float seconds, Action<float> step, Action done = null)
        {
            float t = 0;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                step(Mathf.Clamp01(t / seconds));
                yield return null;
            }
            step(1f);
            if (done != null) done();
        }

        public static float EaseOut(float t) { return 1f - (1f - t) * (1f - t); }
        public static float EaseOutBack(float t) { float c = 1.7f; t -= 1; return 1 + (c + 1) * t * t * t + c * t * t; }
    }
}
