using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Button roles (Sun Temple Relic): Gold = selected/premium, Dark = secondary obsidian tablet, Ghost = quiet tablet,
    /// Chip/ChipOn = filter chips, Teal = aether (Summon only), Forge = ember (weapon forge), Free = jade (free/claim),
    /// Banner = red woven banner (limited, alerts, the one main action per screen).</summary>
    public enum BtnStyle { Gold, Dark, Ghost, Chip, ChipOn, Teal, Forge, Free, Banner }

    /// <summary>Builds the Sun Temple Relic UI from code: stepped Aztec tablets, text, buttons, layouts and tweens.</summary>
    public static partial class UI
    {
        [AutoStaticsCleanup] public static Font Body, Title, Quote;
        /// <summary>The kit's real weights: bold and italic body, and the heavy display cut for bold titles.</summary>
        [AutoStaticsCleanup] public static Font BodyBold, BodyItalic, TitleHeavy;

        /// <summary>Set by Aetherweave > Android > Preview Phone Layout, so the phone layout can be checked in the editor.</summary>
        [NoAutoStaticsCleanup] public static bool ForcePhone;
        /// <summary>True on phones and tablets (or when previewing): bigger text, bigger touch areas, touch wording.</summary>
        /// <remarks>The owner wants PC and phone to look the same, so every platform uses the phone layout.</remarks>
        public static bool Phone { get { return true; } }
        /// <summary>The size a text starts at: small text grows by up to 7 points, to 28 at most (32 with Settings > Large text).
        /// Where the bigger words don't fit, GrowText brings them back toward LeastSize.</summary>
        public static int PhoneSize(int size)
        {
            if (Settings.LargeText) return size < 32 ? Mathf.Min(32, size + 10) : size;
            return Phone && size < 28 ? Mathf.Min(28, size + 7) : size;
        }
        /// <summary>The size a text never goes below: what it was before 27 Dec 2026.</summary>
        public static int LeastSize(int size)
        {
            if (Settings.LargeText) return size < 26 ? Mathf.Min(26, size + 5) : size;
            return Phone && size < 22 ? Mathf.Min(22, size + 3) : size;
        }
        /// <summary>Picks the phone or the desktop wording.</summary>
        public static string ByDevice(string phone, string desktop) { return Phone ? phone : desktop; }
        // ---------- Sun Temple Relic design tokens (aetherweave-hud.css). Reference these, never scattered hex values. ----------
        public static readonly Color Obsidian = new Color32(23, 19, 16, 255);       // panel base, text backing
        public static readonly Color Panel1 = new Color32(34, 26, 20, 255);        // panel gradient (dark)
        public static readonly Color Panel2 = new Color32(44, 33, 24, 255);        // panel gradient (light)
        public static readonly Color Sandstone = new Color32(200, 155, 98, 255);   // borders, carved trim
        public static readonly Color SandstoneDark = new Color32(138, 101, 56, 255);
        public static readonly Color GoldBright = new Color32(255, 217, 112, 255);
        public static readonly Color GoldDeep = new Color32(168, 123, 36, 255);
        public static readonly Color Jade = new Color32(28, 123, 71, 255);         // HP, nature, free/claimable
        public static readonly Color JadeBright = new Color32(53, 196, 141, 255);
        public static readonly Color Aether = new Color32(46, 211, 198, 255);      // Summon / magic ONLY
        public static readonly Color AetherDeep = new Color32(14, 125, 120, 255);
        public static readonly Color BannerRed = new Color32(179, 34, 40, 255);    // limited, alerts, bond, main CTA
        public static readonly Color BannerRedDeep = new Color32(124, 20, 27, 255);
        public static readonly Color Parchment = new Color32(242, 230, 216, 255);  // primary text, spoken text panels
        public static readonly Color ParchmentDim = new Color32(203, 185, 158, 255);
        public static readonly Color Amethyst = new Color32(139, 61, 255, 255);    // the old 4-star colour (no longer the rarity colour)
        public static readonly Color StarBlue = new Color32(74, 127, 165, 255);    // the old 3-star colour (no longer the rarity colour)
        public static readonly Color Silver4 = new Color32(212, 220, 232, 255);   // 4-star: bright cool silver
        public static readonly Color Bronze3 = new Color32(214, 138, 82, 255);    // 3-star: warm copper bronze
        public static readonly Color Ember = new Color32(255, 122, 47, 255);       // weapon forge
        public static readonly Color Disabled = new Color32(90, 83, 76, 255);

        // Older names, kept so every screen picks up the new palette without edits.
        public static readonly Color Gold = new Color32(227, 179, 65, 255);
        public static readonly Color GoldLight = GoldBright;
        public static readonly Color GoldDark = GoldDeep;
        public static readonly Color Ink = Parchment;
        public static readonly Color Mute = ParchmentDim;
        public static readonly Color Bg = Obsidian;
        public static readonly Color PanelColor = new Color32(34, 26, 20, 240);
        public static readonly Color PanelLight = new Color32(44, 33, 24, 245);
        public static readonly Color Line = new Color32(200, 155, 98, 150);
        public static readonly Color Red = new Color32(255, 90, 110, 255);         // readable red for warning text
        public static readonly Color Green = JadeBright;
        public static readonly Color Pink = new Color32(255, 90, 110, 255);        // bond hearts (red gems)
        public static readonly Color DarkText = new Color32(22, 13, 2, 255);   // words on gold (Kyle, 29 Dec: the brown was hard to read)

        /// <summary>One stair of a stepped corner, in reference pixels: tablets 10, buttons and small tablets 7, chips and plaques 6.</summary>
        public const int Step = 10, StepSmall = 7, StepChip = 6;

        [AutoStaticsCleanup] public static Sprite Rounded, RoundedSmall, Pill, Circle, Soft, Ring, Star, Heart, Diamond, White, Shield, Hexagon, HexRing, Triangle;
        /// <summary>Stepped outline rings matching Rounded, RoundedSmall and Pill: the carved gold trim laid over a tablet.</summary>
        [AutoStaticsCleanup] public static Sprite TrimRounded, TrimSmall, TrimPill;
        [AutoStaticsCleanup] static Sprite TrimRoundedPlain, TrimSmallPlain, TrimPillPlain;
        /// <summary>Owner, 23 Dec ("too gold and busy"): gold carving only on big frames and on what is picked out or
        /// important; everyday buttons, tabs and chips wear the carving in dark bronze. Labs can switch it off to compare.</summary>
        public static bool QuietRims = true;
        /// <summary>The plain stepped tablet with no stone texture: parchment speech bubbles and captions.</summary>
        [AutoStaticsCleanup] public static Sprite ParchmentTablet;
        public const string TrimName = "AW_Trim";
        /// <summary>Texture slots (Resources/UI/Relic, see Tools/art/ART_SLOTS.md): jade corner inlays laid on the trim,
        /// the gold meander strip, a plain stone tile and the carved temple wall. Null when a file is missing.</summary>
        [AutoStaticsCleanup] public static Sprite InlayLarge, InlaySmall, Meander, StoneTile, WallTile, TopBar;
        /// <summary>Painted ornaments (own colours): sun medallion, glyph ring, battle skill rims, red banner, settings gear,
        /// and hero card frames by rarity (index 0 = 3-star, 1 = 4-star, 2 = 5-star). Null when missing.</summary>
        [AutoStaticsCleanup] public static Sprite GemIcon, GoldIcon, StaminaIcon;
        // painted controls and symbols (each falls back to the drawn shape or text when missing)
        [AutoStaticsCleanup] public static Sprite StarFilled, StarEmpty, HeartFilled, HeartEmpty, NotifDot, Advantage, LockIcon;
        [AutoStaticsCleanup] public static Sprite CtlClose, CtlBack, CtlNext, CtlPlus, CtlInfo, CtlCheck, CtlAuto, CtlSpeed, CtlRetreat, CtlSkip, CtlHide, CtlAdvance;
        [AutoStaticsCleanup] public static Sprite ToggleOn, ToggleOff, SliderThumb;
        // part 5: mail, results, event frame, ascension pips, team pedestal, stat icons
        [AutoStaticsCleanup] public static Sprite MenuMail, MailSeal, ResultBanner, ResultStarOn, ResultStarOff, RewardRing, EventFrame, AscOrbOn, AscOrbOff, Pedestal;
        [AutoStaticsCleanup] public static Sprite StatHp, StatAtk, StatDef, StatSpd;   // painted currency marks for counters and prices
        [AutoStaticsCleanup] public static Sprite SunMedallion, GlyphRing, SkillRim, SkillRimReady, BannerArt, SettingsIcon;
        [AutoStaticsCleanup] public static Sprite[] CardFrames = new Sprite[3];
        /// <summary>The painted card frame for a rarity, or null.</summary>
        /// <summary>Max ascension (5-star tier, last rank): its own frame, the shine mask without the nameplate, the glint and the shine band.</summary>
        [AutoStaticsCleanup] public static Sprite CardFrameMax, CardFrameMaxFx, CardFrame5Fx, Sparkle, ShineBand;
        /// <summary>The hero's card frame: the max-ascension frame once he is fully ascended, else his birth rarity's frame.</summary>
        public static Sprite CardFrameFor(CharacterData c)
        {
            if (c == null) return null;
            if (CardFrameMax != null && Ascension.FullyMaxed(c)) return CardFrameMax;
            return CardFrame(c.rarity);
        }
        public static Sprite CardFrame(int rarity) { int i = Mathf.Clamp(rarity - 3, 0, 2); return CardFrames != null && i < CardFrames.Length ? CardFrames[i] : null; }
        /// <summary>Sprites drawn Tiled (their stone repeats instead of stretching).</summary>
        [AutoStaticsCleanup] static readonly HashSet<Sprite> tiledSprites = new HashSet<Sprite>();

        static Sprite Slot(string name, Sprite fallback, bool tiled = false)
        {
            var s = Resources.Load<Sprite>("UI/Relic/" + name);
            if (s == null) return fallback;
            if (tiled) tiledSprites.Add(s);
            return s;
        }

        public static Color RarityColor(int r)
        {
            // 5-star gold, 4-star bright cool silver, 3-star warm copper bronze (owner, 20 Dec; was amethyst and star-blue)
            return r >= 5 ? Gold : r == 4 ? Silver4 : Bronze3;
        }

        public static void Init()
        {
            var builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var kitBody = Resources.Load<Font>("Fonts/AlegreyaSans-Regular");
            var kitTitle = Resources.Load<Font>("Fonts/Cinzel-Bold");
            if (kitTitle == null) kitTitle = Resources.Load<Font>("Fonts/Cinzel");
            bool dbBody = Game.DB != null && Game.DB.bodyFont != null, dbTitle = Game.DB != null && Game.DB.titleFont != null;
            Body = dbBody ? Game.DB.bodyFont : kitBody != null ? kitBody : builtin;
            Title = dbTitle ? Game.DB.titleFont : kitTitle != null ? kitTitle : Body;
            // real bold and italic cuts (a font set on the database keeps Unity's own bold and italic)
            BodyBold = dbBody ? null : Resources.Load<Font>("Fonts/AlegreyaSans-Bold");
            BodyItalic = dbBody ? null : Resources.Load<Font>("Fonts/AlegreyaSans-Italic");
            TitleHeavy = dbTitle ? null : Resources.Load<Font>("Fonts/Cinzel-Black");
            Quote = Resources.Load<Font>("Fonts/Alegreya-MediumItalic"); // quotes and spoken lines (Cinzel has no italic)
            if (Quote == null) Quote = Resources.Load<Font>("Fonts/Alegreya-Italic");
            // the drawn sprites are made at run time; the editor destroys them when Play Mode stops, while static fields
            // (and loaded art) can survive into the next Play, so check a drawn one, not Rounded (which is now loaded art)
            if (White != null) return;
            tiledSprites.Clear(); paintedRims.Clear(); glowArt = null; glowLooked = false;
            Rounded = SteppedRect(64, Step, 0);
            RoundedSmall = SteppedRect(48, StepSmall, 0);
            Pill = SteppedRect(32, StepChip, 0);
            TrimRounded = SteppedRect(64, Step, 3);
            TrimSmall = SteppedRect(48, StepSmall, 2);
            TrimPill = SteppedRect(32, StepChip, 2);
            ParchmentTablet = Rounded;
            // carved stone and gold textures, where the art files are present (each falls back to the drawn shape)
            Rounded = Slot("face_large", Rounded, true);
            RoundedSmall = Slot("face_small", RoundedSmall, true);
            Pill = Slot("face_chip", Pill, true);
            TrimRounded = Slot("rim_large", TrimRounded);
            TrimSmall = Slot("rim_small", TrimSmall);
            TrimPill = Slot("rim_chip", TrimPill);
            TrimRoundedPlain = TrimRounded; TrimSmallPlain = TrimSmall; TrimPillPlain = TrimPill;   // the thin trims, for quiet pieces
            // owner, 23 Dec: Muse's painted carved borders replace the thin tinted ones wherever they're present
            var pl = Slot("rim_large_painted", null); if (pl != null) { TrimRounded = pl; paintedRims.Add(pl); }
            var ps = Slot("rim_small_painted", null); if (ps != null) { TrimSmall = ps; paintedRims.Add(ps); }
            var pc = Slot("rim_chip_painted", null); if (pc != null) { TrimPill = pc; paintedRims.Add(pc); }
            InlayLarge = Slot("inlay_large", null);
            InlaySmall = Slot("inlay_small", null);
            Meander = Slot("meander", null, true);
            StoneTile = Slot("stone_tile", null, true);
            TopBar = Slot("top_bar", null, true);
            SunMedallion = Slot("sun_medallion", null);
            GlyphRing = Slot("glyph_ring", null);
            SkillRim = Slot("skill_disc_rim", null);
            SkillRimReady = Slot("skill_disc_rim_ready", null);
            BannerArt = Slot("banner_red", null);
            SettingsIcon = Slot("nav_settings", null);
            CardFrames = new[] { Slot("card_frame_3", null), Slot("card_frame_4", null), Slot("card_frame_5", null) };
            CardFrameMax = Slot("card_frame_max", null); CardFrameMaxFx = Slot("card_frame_max_fx", null); CardFrame5Fx = Slot("card_frame_5_fx", null);
            Sparkle = Slot("sparkle", null); ShineBand = Slot("shine_band", null);
            WallTile = Slot("temple_wall", null, true);
            GemIcon = Slot("cur_gem", null); GoldIcon = Slot("cur_gold", null); StaminaIcon = Slot("cur_stamina", null);
            StarFilled = Slot("sym_star_filled", null); StarEmpty = Slot("sym_star_empty", null);
            HeartFilled = Slot("sym_heart_filled", null); HeartEmpty = Slot("sym_heart_empty", null); LockIcon = Slot("sym_lock", null);
            // owner, 23 Dec: a flat red dot in a gold ring (Rail/notif_dot, option B; the faceted ruby read as clutter on phones)
            NotifDot = Resources.Load<Sprite>("Rail/notif_dot") ?? Resources.Load<Sprite>("Rail/banner_charm_dot") ?? Slot("sym_notif_dot", null);
            Advantage = Slot("sym_advantage", null);   // (this sat inside the comment above and never loaded)
            CtlClose = Slot("ctl_close", null); CtlBack = Slot("ctl_back", null); CtlNext = Slot("ctl_chevron_right", null);
            CtlPlus = Slot("ctl_plus", null); CtlInfo = Slot("ctl_info", null); CtlCheck = Slot("ctl_check", null);
            CtlAuto = Slot("ctl_auto", null); CtlSpeed = Slot("ctl_speed", null); CtlRetreat = Slot("ctl_retreat", null);
            CtlSkip = Slot("ctl_skip", null); CtlHide = Slot("ctl_hide", null); CtlAdvance = Slot("ctl_advance", null);
            ToggleOn = Slot("ctl_toggle_on", null); ToggleOff = Slot("ctl_toggle_off", null); SliderThumb = Slot("ctl_slider_thumb", null);
            MenuMail = Slot("menu_mail", null); MailSeal = Slot("mail_seal", null); ResultBanner = Slot("result_banner", null);
            ResultStarOn = Slot("result_star_on", null); ResultStarOff = Slot("result_star_off", null); RewardRing = Slot("reward_ring", null);
            EventFrame = Slot("event_frame", null); AscOrbOn = Slot("asc_orb_on", null); AscOrbOff = Slot("asc_orb_off", null); Pedestal = Slot("pedestal", null);
            StatHp = Slot("stat_hp", null); StatAtk = Slot("stat_atk", null); StatDef = Slot("stat_def", null); StatSpd = Slot("stat_spd", null);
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

        /// <summary>True inside a rectangle of w by h pixels whose corners are cut in two stairs of `step` pixels (the kit's clip-path).</summary>
        static bool InStepped(float px, float py, float w, float h, float step)
        {
            if (px < 0 || py < 0 || px >= w || py >= h) return false;
            float dx = Mathf.Min(px, w - px), dy = Mathf.Min(py, h - py);
            return !((dx < step * 2 && dy < step) || (dx < step && dy < step * 2));
        }

        /// <summary>A white stepped-corner tablet, 9-sliced so the stairs never stretch. With ring > 0, only a band of that
        /// width along the stepped edge (the carved trim drawn over a tablet's face).</summary>
        static Sprite SteppedRect(int size, int step, int ring)
        {
            int border = step * 2 + ring + 1;
            return Make(size, (x, y) =>
            {
                float px = x * size, py = y * size;
                if (!InStepped(px, py, size, size, step)) return 0f;
                if (ring <= 0) return 1f;
                return InStepped(px - ring, py - ring, size - ring * 2, size - ring * 2, step) ? 0f : 1f;
            }, border);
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
            // owner, 23 Dec: Muse's painted borders repeat their carved edges instead of stretching them (StoneFill tiles when the box is roomy)
            if (s != null && (tiledSprites.Contains(s) || paintedRims.Contains(s))) { img.type = UnityEngine.UI.Image.Type.Tiled; img.gameObject.AddComponent<StoneFill>(); }
            else if (s != null && s.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            img.raycastTarget = false;
            return img;
        }

        public static Image Panel(Transform parent, Color? fill = null, bool frame = true, string name = "Panel")
        {
            var img = Image(parent, fill ?? PanelColor, Rounded, name);
            img.raycastTarget = true;
            if (frame) Trim(img, Sandstone);
            return img;
        }

        /// <summary>The stepped trim sprite that matches a tablet sprite, or null if the sprite isn't a stepped tablet.</summary>
        [AutoStaticsCleanup] static readonly System.Collections.Generic.HashSet<Sprite> paintedRims = new System.Collections.Generic.HashSet<Sprite>();

        /// <summary>A trim colour on a painted border: the art's own gold shows, the asked colour only hints (selected
        /// trims read a little brighter, plain ones a little warmer); its alpha still applies.</summary>
        static Color PaintedTint(Color c)
        {
            return new Color(Mathf.Lerp(1f, c.r, 0.18f), Mathf.Lerp(1f, c.g, 0.18f), Mathf.Lerp(1f, c.b, 0.18f), c.a);
        }

        static bool Near(Color a, Color b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.06f; }

        /// <summary>The colour a trim image shows for a trim colour asked of it. Thin drawn trims take it as it is. Painted
        /// borders keep their gold, except small ones in an everyday colour (gold, sandstone, disabled), which turn dark
        /// bronze while QuietRims is on, so gold means "big frame, important or picked out".</summary>
        public static Color TrimColorFor(Image trim, Color c)
        {
            if (trim == null || !paintedRims.Contains(trim.sprite)) return c;
            bool small = trim.sprite != TrimRounded;
            if (QuietRims && small)
            {
                if (Near(c, Disabled)) return new Color(0.3f, 0.26f, 0.22f, c.a);
                if (Near(c, Gold) || Near(c, Sandstone) || Near(c, SandstoneDark)) return new Color(0.5f, 0.4f, 0.31f, c.a);
            }
            return PaintedTint(c);
        }

        public static Sprite TrimFor(Sprite s)
        {
            if (s == null) return null;
            if (s == Rounded || s == ParchmentTablet) return TrimRounded;
            if (s == RoundedSmall) return TrimSmall;
            if (s == Pill) return TrimPill;
            return null;
        }

        /// <summary>Lays the carved stepped trim over a tablet (a child named AW_Trim, outside layouts, ignored by Clear).
        /// Calling it again just recolours the trim.</summary>
        public static Image Trim(Image host, Color c) { return Trim(host, c, false); }

        /// <summary>plain: the thin drawn trim even where Muse's carved border is installed (info chips, bars, slots,
        /// the speech box: things inside a frame shouldn't carry a frame of their own).</summary>
        public static Image Trim(Image host, Color c, bool plain)
        {
            var sprite = TrimFor(host.sprite);
            if (plain && QuietRims && sprite != null)
                sprite = sprite == TrimRounded ? TrimRoundedPlain : sprite == TrimSmall ? TrimSmallPlain : sprite == TrimPill ? TrimPillPlain : sprite;
            if (sprite == null) return null;
            var existing = host.transform.Find(TrimName);
            Image trim = existing != null ? existing.GetComponent<Image>() : null;
            if (trim == null)
            {
                trim = Image(host.transform, c, sprite, TrimName);
                Fill(trim.rectTransform);
                trim.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                // on a masked picture the trim must sit over the art, or the art covers it
                if (host.GetComponent<Mask>() != null) trim.transform.SetAsLastSibling();
                else trim.transform.SetAsFirstSibling();
                // jade inlays in the stepped corners of tablets and buttons (their own colours, never tinted)
                var inlay = paintedRims.Contains(sprite) ? null : host.sprite == Rounded ? InlayLarge : host.sprite == RoundedSmall ? InlaySmall : null;   // painted borders carry their own inlays
                if (inlay != null)
                {
                    var j = Image(trim.transform, Color.white, inlay, "AW_Inlay");
                    Fill(j.rectTransform);
                }
            }
            trim.color = TrimColorFor(trim, c);
            SelectGlow(trim, c == GoldBright);
            return trim;
        }

        [AutoStaticsCleanup] static Sprite glowArt; [AutoStaticsCleanup] static bool glowLooked;
        /// <summary>Owner, 23 Dec: Muse's soft warm glow behind a painted border that is picked out (the current tab,
        /// the chosen card). Shown when on, hidden when off; nothing happens on the thin drawn trims or without the art.</summary>
        public static void SelectGlow(Image trim, bool on)
        {
            if (trim == null) return;
            var host = trim.transform.parent;
            var existing = host.Find("AW_Glow");
            if (!on || !paintedRims.Contains(trim.sprite))
            {
                if (existing != null) existing.gameObject.SetActive(false);
                return;
            }
            if (!glowLooked) { glowLooked = true; glowArt = Slot("rim_selected_glow", null); }
            if (glowArt == null) return;
            Image g = existing != null ? existing.GetComponent<Image>() : null;
            if (g == null)
            {
                g = Image(host, Color.white, glowArt, "AW_Glow");
                Fill(g.rectTransform, -6, -6, -6, -6);
                g.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            }
            g.gameObject.SetActive(true);
            g.transform.SetSiblingIndex(trim.transform.GetSiblingIndex());   // just behind the border
        }

        /// <summary>Brings a tablet's trim back in front of everything added since (framed pictures, banners).</summary>
        public static void TrimToFront(Component host)
        {
            var t = host.transform.Find(TrimName);
            if (t != null) t.SetAsLastSibling();
        }

        /// <summary>A border. On a stepped tablet this is the carved trim; on anything else (text, circles) a plain outline.</summary>
        public static void Outline(Graphic g, Color c, float w)
        {
            var img = g as Image;
            if (img != null && TrimFor(img.sprite) != null) { Trim(img, c); return; }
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

        /// <summary>Small print set inside a line ("&lt;size=18>") grows with it: up to 4 points, to 24 at most (27 Dec).</summary>
        static string SmallPrint(string s)
        {
            if (!Phone || string.IsNullOrEmpty(s) || s.IndexOf("<size=", StringComparison.Ordinal) < 0) return s;
            var sb = new System.Text.StringBuilder(s.Length + 8);
            int at = 0;
            while (true)
            {
                int i = s.IndexOf("<size=", at, StringComparison.Ordinal), end = i < 0 ? -1 : s.IndexOf('>', i), n;
                if (end < 0) { sb.Append(s, at, s.Length - at); return sb.ToString(); }
                sb.Append(s, at, i + 6 - at);
                if (int.TryParse(s.Substring(i + 6, end - i - 6), out n)) sb.Append(n < 24 ? Mathf.Min(24, n + 4) : n); else sb.Append(s, i + 6, end - i - 6);
                at = end;
            }
        }

        public static Text Text(Transform parent, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool title = false, FontStyle style = FontStyle.Normal)
        {
            var rt = Node("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = title ? Title : Body;
            t.text = SmallPrint(s);
            t.fontSize = PhoneSize(size);
            t.color = c;
            t.alignment = a;
            SetFontStyle(t, title, style);
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (LeastSize(size) < t.fontSize) { var g = rt.gameObject.AddComponent<GrowText>(); g.least = LeastSize(size); g.most = t.fontSize; }
            return t;
        }

        /// <summary>Sets a text's weight or slant, using the kit's real bold, black and italic cuts where they are loaded
        /// (Unity's own bold and italic otherwise). Display text in italics is a quote or a spoken line: Alegreya Italic.</summary>
        public static void SetFontStyle(Text t, bool title, FontStyle style)
        {
            Font f = title ? Title : Body;
            if (title && style == FontStyle.Italic && Quote != null) { f = Quote; style = FontStyle.Normal; }
            else if (title && style == FontStyle.Bold && TitleHeavy != null) { f = TitleHeavy; style = FontStyle.Normal; }
            else if (!title && style == FontStyle.Bold && BodyBold != null) { f = BodyBold; style = FontStyle.Normal; }
            else if (!title && style == FontStyle.Italic && BodyItalic != null) { f = BodyItalic; style = FontStyle.Normal; }
            t.font = f; t.fontStyle = style;
        }

        public static Button Button(Transform parent, string label, Action onClick, BtnStyle style = BtnStyle.Gold, int fontSize = 26, string sound = null)
        {
            if (sound == null) sound = UiSound.Of(label);
            var img = Image(parent, Color.white, style == BtnStyle.Chip || style == BtnStyle.ChipOn ? Pill : RoundedSmall, "Button");
            img.raycastTarget = true;
            var g = img.gameObject.AddComponent<UIGradient>();
            Color top, bottom, trim, textColor;
            StyleColors(style, out top, out bottom, out trim, out textColor);
            g.top = top; g.bottom = bottom;
            Trim(img, trim);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = ColorBlock.defaultColorBlock;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            cb.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
            cb.colorMultiplier = 1.2f;
            b.colors = cb;
            var nav = Navigation.defaultNavigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            if (onClick != null) b.onClick.AddListener(() => { UiSound.Play(sound); Haptics.Tick(); onClick(); });
            img.gameObject.AddComponent<PressScale>();
            img.gameObject.AddComponent<DisabledLabel>();
            if (Phone) TouchPad(img.transform, 6); // 6 keeps clear of neighbours in the tightest layouts (6 apart)
            if (!string.IsNullOrEmpty(label))
            {
                bool chip = style == BtnStyle.Chip || style == BtnStyle.ChipOn; // chips use the body face, like the kit
                var t = Text(img.transform, label, fontSize, textColor, TextAnchor.MiddleCenter, !chip, FontStyle.Bold);
                Fill(t.rectTransform, 10, 2, 10, 2);
                ControlIcon(b, t, label);
            }
            return b;
        }

        /// <summary>Puts the painted control mark on buttons whose label names a common control:
        /// "‹" and "›" become arrows alone; "‹ Heroes" gets a back arrow; Close, Auto, Skip, Retreat and Hide text get their marks.</summary>
        static void ControlIcon(Button b, Text t, string label)
        {
            string l = label.Trim();
            Sprite only = l == "‹" ? CtlBack : l == "›" ? CtlNext : null;
            if (only != null)
            {
                t.text = "";
                var ic = Image(b.transform, Color.white, only, "Arrow"); ic.preserveAspect = true; ic.raycastTarget = false;
                ic.rectTransform.anchorMin = new Vector2(0.18f, 0.18f); ic.rectTransform.anchorMax = new Vector2(0.82f, 0.82f);
                ic.rectTransform.offsetMin = ic.rectTransform.offsetMax = Vector2.zero;
                return;
            }
            Sprite mark = null;
            if (l.StartsWith("‹ ") && CtlBack != null) { mark = CtlBack; t.text = l.Substring(2); }
            else if (l == "Close") mark = CtlClose;
            else if (l == "Auto") mark = CtlAuto;
            else if (l == "Retreat") mark = CtlRetreat;
            else if (l == "Hide text") mark = CtlHide;
            else if ((l == "Skip" || l == "Skip  ›") && CtlSkip != null) { mark = CtlSkip; t.text = "Skip"; }
            if (mark != null) IconLabel(b, mark, Phone ? 36 : 30);
        }

        /// <summary>Face gradient, trim and label colours for each button role, straight from the kit.</summary>
        public static void StyleColors(BtnStyle style, out Color top, out Color bottom, out Color trim, out Color text)
        {
            switch (style)
            {
                case BtnStyle.Gold: // selected / premium
                    top = GoldBright; bottom = GoldDeep; trim = new Color32(255, 240, 189, 255); text = DarkText; break;
                case BtnStyle.Dark: // secondary obsidian tablet
                    top = Panel2; bottom = Obsidian; trim = Gold; text = Parchment; break;
                case BtnStyle.ChipOn:
                    top = GoldBright; bottom = Gold; trim = GoldDeep; text = DarkText; break;
                case BtnStyle.Chip:
                    top = Panel2; bottom = Obsidian; trim = SandstoneDark; text = Parchment; break;
                case BtnStyle.Teal: // aether: Summon only
                    top = new Color32(125, 242, 228, 255); bottom = new Color32(23, 169, 156, 255); trim = new Color32(184, 255, 246, 255); text = new Color32(6, 48, 44, 255); break;
                case BtnStyle.Forge: // weapon forge: ember, never aether
                    top = new Color32(224, 123, 36, 255); bottom = new Color32(156, 61, 14, 255); trim = GoldBright; text = new Color32(255, 247, 232, 255); break;
                case BtnStyle.Free: // free / claimable
                    top = new Color32(125, 232, 187, 255); bottom = Jade; trim = new Color32(200, 255, 233, 255); text = new Color32(6, 48, 42, 255); break;
                case BtnStyle.Banner: // red woven banner: limited, alerts, the main call to action
                    top = BannerRed; bottom = BannerRedDeep; trim = GoldBright; text = Parchment; break;
                default: // Ghost: a quiet obsidian tablet with sandstone trim
                    top = new Color(Panel2.r, Panel2.g, Panel2.b, 0.92f); bottom = new Color(Obsidian.r, Obsidian.g, Obsidian.b, 0.92f); trim = Sandstone; text = Parchment; break;
            }
        }

        /// <summary>Restyles an existing button to another role (on/off toggles, selected tabs).</summary>
        public static void SetStyle(Button b, BtnStyle style)
        {
            if (b == null) return;
            Color top, bottom, trim, text;
            StyleColors(style, out top, out bottom, out trim, out text);
            var img = b.GetComponent<Image>();
            var g = b.GetComponent<UIGradient>();
            if (g != null) { g.top = top; g.bottom = bottom; }
            if (img != null) { Trim(img, trim); img.SetVerticesDirty(); }
            var lbl = b.GetComponentsInChildren<Text>(true);
            if (lbl.Length > 0) lbl[0].color = text;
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
            // one Button per GameObject: Unity refuses a second and returns null, so reuse one already there (a tap area)
            var b = g.GetComponent<Button>();
            if (b == null) b = g.gameObject.AddComponent<Button>();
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
            var hub = Image(root, Obsidian, Circle, "Hub");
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

        /// <summary>A speech bubble's pointer: a triangle just outside the bubble's top or bottom edge (outside, so a
        /// see-through bubble doesn't show a darker overlap).</summary>
        public static Image Tail(Image bubble, Color c, bool up)
        {
            const float len = 22, width = 38;
            var t = Image(bubble.transform, c, Triangle, "Tail");
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, up ? 1 : 0);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(len, width);   // the sprite points right: turn it up or down
            rt.localEulerAngles = new Vector3(0, 0, up ? 90 : -90);
            rt.anchoredPosition = new Vector2(0, up ? len * 0.5f - 1 : -len * 0.5f + 1);
            t.raycastTarget = false;
            return t;
        }

        /// <summary>The shortest a button may be on a phone (in 1920x1080 units).</summary>
        public const float PhoneButtonMin = 64;
        /// <summary>The name of a popup's row of buttons, and how tall they are (6.5 mm on a phone).</summary>
        public const string PopupRow = "Buttons";
        public const float PopupButtonH = 100;

        public static LayoutElement Size(Component c, float w = -1, float h = -1, float flexW = -1, float flexH = -1)
        {
            var le = c.gameObject.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            // phones: no button is shorter than a comfortable thumb press
            if (Phone && h > 0 && h < PhoneButtonMin && c.GetComponent<Button>() != null) h = PhoneButtonMin;
            // a popup's row of buttons (GameRoot.ButtonRow): thumb-tall, and a fifth wider where the row has the room (27 Dec)
            bool popup = Phone && h > 0 && c.transform.parent != null && c.transform.parent.name == PopupRow && c.GetComponent<Button>() != null;
            if (popup) h = Mathf.Max(h, PopupButtonH);
            if (w >= 0) { le.preferredWidth = popup ? w * 1.2f : w; le.minWidth = w; }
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

        /// <summary>Gives a list made by Scroll a slim bar down its right side (drag it, or swipe the list). It hides when everything fits.</summary>
        /// <summary>The game's carved scrollbar (FastScroll: gold handle with the sun disc) down the right of a scroll view;
        /// the list keeps clear of it. Owner, 23 Dec: every scroll bar in the game looks the same.</summary>
        public static FastScroll AddScrollBar(RectTransform content)
        {
            if (content == null) return null;
            var vl = content.GetComponent<VerticalLayoutGroup>();
            if (vl != null) vl.padding.right = Mathf.Max(vl.padding.right, Phone ? 46 : 38);
            return FastScroll.Add(content, null);
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var ch = t.GetChild(i);
                if (ch.name == TrimName) continue; // a tablet keeps its carved trim when its contents are rebuilt
                UnityEngine.Object.Destroy(ch.gameObject);
            }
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
                var s = StarImage(row, c ?? RarityColor(5));
                Size(s, size, size);
            }
            Size(row, n * (size + 1), size);
            return row;
        }

        /// <summary>A star: the painted gold star (tinted toward c when c isn't gold), or the drawn one.</summary>
        public static Image StarImage(Transform parent, Color c)
        {
            if (StarFilled == null) return Image(parent, c, Star, "Star");
            bool gold = Mathf.Abs(c.r - Gold.r) + Mathf.Abs(c.g - Gold.g) + Mathf.Abs(c.b - Gold.b) < 0.08f;
            var s = Image(parent, gold ? Color.white : Color.Lerp(Color.white, c, 0.7f), StarFilled, "Star");
            s.preserveAspect = true;
            return s;
        }

        /// <summary>A heart: the painted filled or empty heart, or the drawn one.</summary>
        /// <summary>Muse's art for a frame (Resources/Rail/name), 9-sliced at about borderShare of the graphic's height
        /// when the art has borders in its meta; the drawn gradient and trim are put away. False if the art isn't there.</summary>
        /// <summary>Owner, 23 Dec: the speech bubble's paper: a warm parchment gradient in place of the flat cream.</summary>
        public static void BubblePaper(Image bubble, float height)
        {
            if (bubble == null) return;
            // owner, 23 Dec: "I liked the parchment look of the previous bubble": the gradient stays; Muse's bubble_paper is not used
            var g = bubble.GetComponent<UIGradient>(); if (g == null) g = bubble.gameObject.AddComponent<UIGradient>();
            float a = bubble.color.a;
            bubble.color = Color.white;
            g.top = new Color(1f, 0.98f, 0.93f, a); g.bottom = new Color(0.91f, 0.85f, 0.74f, a);
        }

        /// <summary>Owner, 23 Dec: a name tag on the bubble's top-left edge, wide enough for the whole name. Muse's
        /// Rail/bubble_nametag when it's there, else a red cloth tab with a gold rim.</summary>
        [AutoStaticsCleanup] static Sprite popHeart; [AutoStaticsCleanup] static bool popHeartLooked;
        /// <summary>The heart that floats up when you tap a hero (owner, 23 Dec): Muse's painted badge heart
        /// (Resources/Rail/nav_interact_small), else null and the callers use the plain pink one.</summary>
        public static Sprite PopHeart { get { if (!popHeartLooked) { popHeartLooked = true; popHeart = Resources.Load<Sprite>("Rail/nav_interact_small"); } return popHeart; } }
        /// <summary>Owner, 25 Dec: tapping a hero under 18 sends up one gold sparkle instead of a heart (adults keep the heart).</summary>
        public static bool TapSparkle(string heroId) { return Sparkle != null && HeroAge.IsMinor(heroId); }
        /// <summary>The tap effect's picture for this hero: the sparkle for the younger heroes, else the heart.</summary>
        public static Sprite TapFx(string heroId) { return TapSparkle(heroId) ? Sparkle : (PopHeart ?? Heart); }
        /// <summary>The tap effect's colour at a given fade: warm gold for the sparkle, else the heart's.</summary>
        public static Color TapFxColor(string heroId, float alpha) { if (TapSparkle(heroId)) return new Color(1f, 0.86f, 0.45f, alpha); return PopHeartColor(alpha); }
        /// <summary>The floating heart's colour at a given fade: white over Muse's painted heart, pink over the plain one.</summary>
        public static Color PopHeartColor(float alpha) { var c = PopHeart != null ? Color.white : Pink; c.a = alpha; return c; }

        public static Text NameTag(Image bubble, string name, int fontSize = 21)
        {
            var tag = Image(bubble.transform, Color.white, Pill, "NameTag");
            tag.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var t = Text(tag.transform, name, fontSize, Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            Fill(t.rectTransform, 18, 0, 18, 2);
            float w = Mathf.Max(110f, t.preferredWidth + 44f);   // the whole name, with room either side
            tag.rectTransform.anchorMin = tag.rectTransform.anchorMax = new Vector2(0, 1);
            tag.rectTransform.pivot = new Vector2(0, 0.5f);
            tag.rectTransform.anchoredPosition = new Vector2(22, 2);   // straddles the top edge
            tag.rectTransform.sizeDelta = new Vector2(w, 36);
            if (!SkinFrame(tag, "bubble_nametag", 36, 0.5f))
            {
                var g = tag.gameObject.AddComponent<UIGradient>(); g.top = BannerRed; g.bottom = BannerRedDeep;
                Trim(tag, GoldBright);
            }
            return t;
        }

        public static bool SkinFrame(Image img, string name, float height, float borderShare = 0.45f)
        {
            if (img == null) return false;
            var art = Resources.Load<Sprite>("Rail/" + name);
            if (art == null) return false;
            var g = img.GetComponent<UIGradient>(); if (g != null) UnityEngine.Object.Destroy(g);
            var tr = img.transform.Find(TrimName); if (tr != null) tr.gameObject.SetActive(false);
            img.sprite = art; img.color = Color.white;
            if (art.border.w > 0f && height > 0f)
            {
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = art.border.w / (height * borderShare) * (100f / art.pixelsPerUnit);
            }
            else img.type = UnityEngine.UI.Image.Type.Simple;
            return true;
        }

        /// <summary>A long carved bar (Rail/namebar, Rail/currencybar; Tools/art/bar_prep.py): its ends keep their shape and the carved
        /// middle repeats, so nothing is stretched at any width (Kyle, 29 Dec).</summary>
        public static bool SkinBar(Image img, string name, float height)
        {
            var art = img != null ? Resources.Load<Sprite>("Rail/" + name) : null;
            if (art == null || height <= 0f || art.border.x <= 0f) return false;
            var g = img.GetComponent<UIGradient>(); if (g != null) UnityEngine.Object.Destroy(g);
            var tr = img.transform.Find(TrimName); if (tr != null) tr.gameObject.SetActive(false);
            img.sprite = art; img.color = Color.white;
            img.type = UnityEngine.UI.Image.Type.Tiled;
            img.pixelsPerUnitMultiplier = art.rect.height / (height * 1.002f) * (100f / art.pixelsPerUnit);   // a hair over the height: one row of tiles, never a second
            return true;
        }

        /// <summary>Muse's jewel badge (Resources/Rail/notif_dot or notif_heart) on a plain red dot or pink heart badge,
        /// when the art is there (owner, 23 Dec); the badge keeps its size and place.</summary>
        public static Image Badge(Image img, bool heart)
        {
            if (img == null) return img;
            // owner, 23 Dec: the flat red dot in its gold ring (Rail/notif_dot) for notifications, Muse's jewel heart for visits
            var art = Resources.Load<Sprite>(heart ? "Rail/notif_heart" : "Rail/notif_dot");
            if (art == null) art = Resources.Load<Sprite>(heart ? "Rail/heart_on" : "Rail/banner_charm_dot");
            if (art != null) { img.sprite = art; img.color = Color.white; img.preserveAspect = true; img.rectTransform.sizeDelta *= 1.15f; }
            return img;
        }

        public static Image HeartImage(Transform parent, bool filled)
        {
            var sp = filled ? HeartFilled : HeartEmpty;
            if (sp == null) return Image(parent, filled ? Pink : new Color(1, 1, 1, 0.18f), Heart, "Heart");
            var h = Image(parent, Color.white, sp, "Heart"); h.preserveAspect = true;
            return h;
        }

        public static RectTransform Hearts(Transform parent, int filled, int total, float size)
        {
            var row = Node("Hearts", parent);
            HLayout(row, 3);
            for (int i = 0; i < total; i++)
            {
                var s = HeartImage(row, i < filled);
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
            Size(b, width, Phone ? 64 : 50);
            if (string.IsNullOrEmpty(label) && icon != null)
            {
                // icon only: the picture fills the chip
                float s = Phone ? 50 : 40;
                var only = Image(b.transform, iconTint, icon, "Icon");
                only.preserveAspect = true; only.raycastTarget = false;
                Place(only.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(s, s));
                return b;
            }
            var ts = b.GetComponentsInChildren<Text>(true);
            var t = ts.Length > 0 ? ts[0] : null;
            if (icon != null && t != null)
            {
                var ic = Image(b.transform, iconTint, icon, "Icon");
                ic.preserveAspect = true;
                ic.raycastTarget = false;
                float s = Phone ? 44 : 36;
                Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(s, s));
                t.rectTransform.offsetMin = new Vector2(s + 8, t.rectTransform.offsetMin.y);
                t.alignment = TextAnchor.MiddleLeft;
            }
            return b;
        }

        public static Text Tag(Transform parent, string s, Color? c = null)
        {
            // a small stepped obsidian plaque with sandstone trim (the kit's stock/totem plaque)
            var bg = Image(parent, new Color(Obsidian.r, Obsidian.g, Obsidian.b, 0.92f), Pill, "Tag");
            if (QuietRims && c.HasValue)
            {
                // owner, 23 Dec: a slim flat pill in its own colour (Tide blue, Healer green…), no carved frame
                var k = c.Value;
                bg.color = new Color(Mathf.Lerp(Obsidian.r, k.r, 0.22f), Mathf.Lerp(Obsidian.g, k.g, 0.22f), Mathf.Lerp(Obsidian.b, k.b, 0.22f), 0.95f);
                Trim(bg, new Color(k.r, k.g, k.b, 0.7f), true);
            }
            else Trim(bg, SandstoneDark, true);
            var t = Text(bg.transform, s, 18, c ?? Gold, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Fill(t.rectTransform, 12, 0, 12, 0);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            Size(bg, Mathf.Max(60, s.Length * 10 + 30), 34);
            return t;
        }

        // ---------- faded portraits ----------

        [AutoStaticsCleanup] static readonly Dictionary<Sprite, Texture2D> fadeCache = new Dictionary<Sprite, Texture2D>();

        /// <summary>A copy of the sprite with a soft radial fade, used for companion, story and cut-in art.
        /// Portraits are compressed and not readable (APK size, 22 Dec): their pixels are copied through the GPU once
        /// (<see cref="ReadPixelsViaGpu"/>), then cached. Returns the plain texture if even that fails.</summary>
        public static Texture Faded(Sprite s)
        {
            if (s == null) return null;
            Texture2D cached;
            if (fadeCache.TryGetValue(s, out cached) && cached != null) return cached;
            var src = s.texture;
            if (src == null) return src;
            var r = s.textureRect;
            int w = (int)r.width, h = (int)r.height;
            Color[] px = null;
            if (src.isReadable) { try { px = src.GetPixels((int)r.x, (int)r.y, w, h); } catch (Exception) { px = null; } }
            if (px == null) px = ReadPixelsViaGpu(src, (int)r.x, (int)r.y, w, h);
            if (px == null) return src;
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

        /// <summary>The pixels of part of any texture, compressed or not: drawn into a temporary render texture and
        /// read back. Null if the GPU copy fails.</summary>
        static Color[] ReadPixelsViaGpu(Texture2D src, int x, int y, int w, int h)
        {
            RenderTexture rt = null;
            var prev = RenderTexture.active;
            try
            {
                rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(x, y, w, h), 0, 0);
                copy.Apply();
                var px = copy.GetPixels();
                UnityEngine.Object.Destroy(copy);
                return px;
            }
            catch (Exception) { return null; }
            finally
            {
                RenderTexture.active = prev;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
            }
        }

        public static RawImage FadedArt(Transform parent, Sprite s, Color tint)
        {
            var rt = Node("Art", parent);
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = Faded(s);
            raw.color = raw.texture != null ? tint : new Color(0, 0, 0, 0);   // no art yet (Lin, 26 Dec): nothing, not a white box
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

    /// <summary>Tiled stone repeats on large tablets; on pieces smaller than the texture's corners it switches to
    /// sliced, which scales the corners down cleanly.</summary>
    [DisallowMultipleComponent]
    public class StoneFill : UnityEngine.EventSystems.UIBehaviour
    {
        Image img;
        protected override void OnEnable() { base.OnEnable(); Apply(); }
        protected override void OnRectTransformDimensionsChange() { Apply(); }

        void Apply()
        {
            if (img == null) img = GetComponent<Image>();
            if (img == null || img.sprite == null) return;
            var b = img.sprite.border; float ppu = Mathf.Max(0.01f, img.pixelsPerUnit);   // corners in UI units
            var r = ((RectTransform)transform).rect;
            bool roomy = r.width >= (b.x + b.z) / ppu + 4 && r.height >= (b.y + b.w) / ppu + 4;
            var want = roomy ? UnityEngine.UI.Image.Type.Tiled : UnityEngine.UI.Image.Type.Sliced;
            if (img.type != want) img.type = want;
        }
    }

    /// <summary>A button that can't be pressed (too few gems, nothing to claim) dims its face; this keeps its label
    /// readable by turning it a soft parchment grey, and gives the label its colour back when it can be pressed again.</summary>
    public class DisabledLabel : MonoBehaviour
    {
        static readonly Color Off = new Color(0.86f, 0.82f, 0.76f, 0.92f);
        Button b; Text t; Color on; bool was = true;

        void LateUpdate()
        {
            if (b == null) { b = GetComponent<Button>(); if (b == null) return; }
            if (t == null) { t = GetComponentInChildren<Text>(true); if (t == null) return; on = t.color; }
            bool i = b.interactable;
            if (i) { if (!was) t.color = on; else on = t.color; }
            else if (was) { on = t.color; t.color = Off; }
            was = i;
        }
    }
}
