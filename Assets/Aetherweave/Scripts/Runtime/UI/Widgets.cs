using Unity.Scripting.LifecycleManagement;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Reusable pieces: hero cards, portrait boxes, bars.</summary>
    public static partial class Widgets
    {
        public static Image PortraitBox(Transform parent, Sprite art, Color tint, string name = "Portrait")
        {
            var mask = UI.Image(parent, Color.white, UI.Rounded, name);
            var m = mask.gameObject.AddComponent<Mask>();
            m.showMaskGraphic = false;
            var img = UI.Image(mask.transform, art != null ? tint : new Color(0.273f, 0.226f, 0.19f, 1f), art, "Art");
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            UI.Fill(img.rectTransform);
            if (art != null)
            {
                // crop to fill the frame instead of stretching
                var f = img.gameObject.AddComponent<AspectRatioFitter>();
                f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                f.aspectRatio = art.rect.width / Mathf.Max(1f, art.rect.height);
            }
            return mask;
        }

        /// <summary>Muse's carved mini-card frame (Rail/minicard_frame_3 bronze, _4 silver, _5 gold) round a small picture, in place of a
        /// flat coloured edge (Kyle, 29 Dec: Summon's 4-stars, the stage card's monsters and heroes). Call it before adding icons, so they lie on top.</summary>
        public static void CarvedFrame(Image box, Image picture, int rarity, Color? tint = null)
        {
            var art = Resources.Load<Sprite>("Rail/minicard_frame_" + Mathf.Clamp(rarity, 3, 5));
            if (art == null) return;
            box.sprite = null; box.type = Image.Type.Simple; box.color = new Color(0.05f, 0.04f, 0.035f, 0f);
            UI.Fill(picture.rectTransform, 7, 7, 7, 7);
            var fr = UI.Image(box.transform, tint ?? Color.white, art, "Carved"); fr.raycastTarget = false;
            if (art.border.w > 0f) { fr.type = Image.Type.Sliced; fr.pixelsPerUnitMultiplier = art.border.w / 22f * (100f / art.pixelsPerUnit); }
            UI.Fill(fr.rectTransform);
        }

        public static Button HeroCard(Transform parent, CharacterData c, Action onClick, bool locked = false, bool selected = false, bool isNew = false, bool showLevel = true, bool bigStars = false)
        {
            var root = UI.Image(parent, UI.Panel1, UI.Rounded, "Card_" + c.id);
            root.raycastTarget = true;
            AscensionUI.Border(root, c, 3);
            var owned = Game.Owned(c.id);
            int costume = owned != null ? owned.costume : 0;
            var pb = PortraitBox(root.transform, c.GetPortrait(costume), locked ? new Color(0.25f, 0.25f, 0.25f) : c.GetTint(costume));
            // a painted rarity frame (3/4/5-star) carries its own portrait window, nameplate and crest
            bool maxed = !locked && owned != null && Ascension.FullyMaxed(c);
            var painted = maxed ? UI.CardFrameFor(c) : UI.CardFrame(c.rarity);
            if (painted != null)
            {
                pb.rectTransform.anchorMin = new Vector2(FrameWindow.x, FrameWindow.y); pb.rectTransform.anchorMax = new Vector2(FrameWindow.z, FrameWindow.w);
                pb.rectTransform.offsetMin = Vector2.zero; pb.rectTransform.offsetMax = Vector2.zero;
                var frame = UI.Image(root.transform, locked ? new Color(0.42f, 0.4f, 0.38f, 1f) : Color.white, painted, "PaintedFrame");
                UI.Fill(frame.rectTransform, -2, -2, -2, -2);
                frame.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                if (maxed && painted == UI.CardFrameMax) MaxFrameFX.Attach(frame);   // shine and glints
                else if (!locked && painted == UI.CardFrame(5) && c.rarity >= 5) MaxFrameFX.AttachGold(frame);   // 5-star gold: a softer shine
                CardBadges(root, c, owned, locked, selected, isNew, showLevel, true, bigStars);
                return onClick != null ? UI.Click(root, onClick) : null;
            }
            pb.rectTransform.anchorMin = new Vector2(0, 1); pb.rectTransform.anchorMax = new Vector2(1, 1); pb.rectTransform.pivot = new Vector2(0.5f, 1);
            pb.rectTransform.offsetMin = new Vector2(4, 0); pb.rectTransform.offsetMax = new Vector2(-4, -4);
            var fitter = pb.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fitter.aspectRatio = 1;
            // obsidian nameplate across the foot of the card
            var plate = UI.Image(root.transform, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.94f), UI.Pill, "Nameplate");
            plate.rectTransform.anchorMin = new Vector2(0, 0); plate.rectTransform.anchorMax = new Vector2(1, 0); plate.rectTransform.pivot = new Vector2(0.5f, 0);
            plate.rectTransform.offsetMin = new Vector2(6, 6); plate.rectTransform.offsetMax = new Vector2(-6, 62);
            UI.Trim(plate, locked ? UI.Disabled : UI.SandstoneDark);
            if (c.rarity >= 5 && !locked)
            {
                // the 5-star sunburst crest
                var crest = Relic.Sun(root.transform, 40);
                crest.anchorMin = crest.anchorMax = new Vector2(0.5f, 1f); crest.anchoredPosition = new Vector2(0, -2);
            }
            CardBadges(root, c, owned, locked, selected, isNew, showLevel, false, bigStars);
            RarityFrame(root, c.rarity, locked); // laid over the portrait's edge, like a frame
            return onClick != null ? UI.Click(root, onClick) : null;
        }

        /// <summary>Where the big result-card stars sit (anchor height on the card, just above the nameplate).</summary>
        const float StarsY = 0.222f;

        /// <summary>The 4-star frame has a large oval gem in the middle of its nameplate (owner, 23 Dec: it covered the
        /// stars): true when this hero's card wears it.</summary>
        public static bool GemFrame(CharacterData c) { return c != null && c.rarity == 4 && Ascension.Tier(c) <= 4 && UI.CardFrame(4) != null; }

        /// <summary>Splits a row of stars into two halves either side of the gem: the first half ends at the gem's left
        /// edge, the rest starts at its right edge (gap = the gem's share of the card's width). Star order and colours stay.</summary>
        public static void SplitAroundGem(RectTransform stars, float y, float size, float gap = 0.22f)
        {
            if (stars == null) return;
            var parent = stars.parent;
            int n = stars.childCount, half = n / 2;
            var left = UI.Node("StarsL", parent); UI.HLayout(left, 1, 0, TextAnchor.MiddleRight);
            UI.Place(left, new Vector2(0.5f - gap * 0.5f, y), new Vector2(1, 0.5f), Vector2.zero, new Vector2(half * (size + 1), size));
            var right = UI.Node("StarsR", parent); UI.HLayout(right, 1, 0, TextAnchor.MiddleLeft);
            UI.Place(right, new Vector2(0.5f + gap * 0.5f, y), new Vector2(0, 0.5f), Vector2.zero, new Vector2((n - half) * (size + 1), size));
            for (int i = 0; i < n; i++) stars.GetChild(0).SetParent(i < half ? left : right, false);
            UnityEngine.Object.Destroy(stars.gameObject);
        }

        internal static void OutlineStars(RectTransform stars)
        {
            foreach (var g in stars.GetComponentsInChildren<Graphic>())
            {
                var o = g.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0.04f, 0.03f, 0.02f, 0.95f);
                o.effectDistance = new Vector2(1.5f, -1.5f);
            }
        }

        /// <summary>
        /// A weapon on a summon or forge results screen, built like a hero card (owner, 21 Dec): the painted rarity frame,
        /// the weapon on a glow of its rarity colour, a one-line tag (whose signature, or what kind), big stars, the name on the
        /// nameplate, and a plaque on top ("New", or "+1 Copy" for a duplicate, which waits in the Armory to be forged in).
        /// </summary>
        public static Image WeaponResultCard(Transform parent, WeaponData w, string label)
        {
            var root = UI.Image(parent, UI.Panel1, UI.Rounded, "Weapon_" + w.id);
            var col = UI.RarityColor(w.rarity);
            var painted = UI.CardFrame(w.rarity);
            var win = UI.Image(root.transform, new Color(0.075f, 0.06f, 0.048f, 1f), UI.White, "Window");
            if (painted != null)
            {
                win.rectTransform.anchorMin = new Vector2(FrameWindow.x, FrameWindow.y); win.rectTransform.anchorMax = new Vector2(FrameWindow.z, FrameWindow.w);
                win.rectTransform.offsetMin = win.rectTransform.offsetMax = Vector2.zero;
            }
            else UI.Fill(win.rectTransform, 4, 4, 4, 4);
            var glow = UI.Image(win.transform, new Color(col.r, col.g, col.b, 0.5f), UI.Soft, "Glow");
            glow.rectTransform.anchorMin = new Vector2(-0.1f, 0.12f); glow.rectTransform.anchorMax = new Vector2(1.1f, 1.02f);
            glow.rectTransform.offsetMin = glow.rectTransform.offsetMax = Vector2.zero;
            glow.raycastTarget = false;
            if (w.signatureOwner != null)
            {
                // a signature weapon: a faint sun turning slowly behind it, and a soft gold breath (owner, 21 Dec)
                var sun = Relic.Sun(win.transform, 210, 7f);
                sun.anchorMin = sun.anchorMax = new Vector2(0.5f, 0.62f);
                sun.anchoredPosition = Vector2.zero;
                foreach (var im in sun.GetComponentsInChildren<Image>()) { im.color = new Color(im.color.r, im.color.g, im.color.b, im.color.a * 0.2f); im.raycastTarget = false; }
                var breath = UI.Image(win.transform, new Color(1f, 0.85f, 0.45f, 0.38f), UI.Soft, "SignatureGlow");
                breath.raycastTarget = false;
                breath.rectTransform.anchorMin = new Vector2(0.05f, 0.3f); breath.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);
                breath.rectTransform.offsetMin = breath.rectTransform.offsetMax = Vector2.zero;
                breath.gameObject.AddComponent<RelicPulse>().period = 2.6f;
            }
            var ic = UI.Image(win.transform, Color.white, w.icon, "Icon");
            ic.preserveAspect = true; ic.raycastTarget = false;
            ic.rectTransform.anchorMin = new Vector2(0.12f, 0.3f); ic.rectTransform.anchorMax = new Vector2(0.88f, 0.94f);
            ic.rectTransform.offsetMin = ic.rectTransform.offsetMax = Vector2.zero;
            UI.Shadow(ic, 6);
            // one short line: whose signature it is, or what kind of weapon
            string tag = w.signatureOwner != null ? w.signatureOwner.ShortName + "'s signature" : w.anyClass ? "Any class" : ClassInfo.Name(w.forClass) + " weapon";
            var tp = UI.Image(win.transform, new Color(0.055f, 0.04f, 0.03f, 0.88f), UI.Pill, "Tag");
            UI.Trim(tp, col);
            tp.rectTransform.anchorMin = new Vector2(0.08f, 0.14f); tp.rectTransform.anchorMax = new Vector2(0.92f, 0.225f);
            tp.rectTransform.offsetMin = tp.rectTransform.offsetMax = Vector2.zero;
            var tt = UI.Text(tp.transform, tag, 15, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Fill(tt.rectTransform, 8, 1, 8, 1);
            tt.resizeTextForBestFit = true; tt.resizeTextMinSize = 10; tt.resizeTextMaxSize = 15;
            if (painted != null)
            {
                var frame = UI.Image(root.transform, Color.white, painted, "PaintedFrame");
                UI.Fill(frame.rectTransform, -2, -2, -2, -2);
                frame.raycastTarget = false;
                frame.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            }
            else UI.Outline(root, col, 3);
            var st = UI.Stars(root.transform, w.rarity, 22, col);
            UI.Place(st, new Vector2(0.5f, StarsY), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w.rarity * 23, 22));
            OutlineStars(st);
            var name = UI.Text(root.transform, w.displayName, 20, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            name.rectTransform.anchorMin = new Vector2(0.13f, 0.108f); name.rectTransform.anchorMax = new Vector2(0.87f, 0.168f);
            name.rectTransform.offsetMin = name.rectTransform.offsetMax = Vector2.zero;
            name.resizeTextForBestFit = true; name.resizeTextMinSize = 11; name.resizeTextMaxSize = 20;
            name.verticalOverflow = VerticalWrapMode.Truncate;
            UI.Shadow(name, 2);
            if (!string.IsNullOrEmpty(label))
            {
                bool fresh = label == "New";
                var pl = UI.Image(root.transform, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.92f), UI.Pill, "Plaque");
                UI.Trim(pl, UI.GoldDeep);
                UI.Place(pl.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(150, 32));
                var pt = UI.Text(pl.transform, fresh ? "New" : label == "Duplicate" ? "+1 Copy" : label, 17, fresh ? UI.Green : UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Fill(pt.rectTransform);
            }
            return root;
        }

        /// <summary>The painted card frames' portrait window, as anchors (minX, minY, maxX, maxY) of the card.</summary>
        public static readonly Vector4 FrameWindow = new Vector4(80f / 768f, 1f - 840f / 1024f, 687f / 768f, 1f - 92f / 1024f);

        /// <summary>Element, favourite, level, rank, story gem, NEW ribbon, name, stars and selection on a hero card.
        /// On a painted frame they sit inside its window and on its nameplate.</summary>
        static void CardBadges(Image root, CharacterData c, HeroSave owned, bool locked, bool selected, bool isNew, bool showLevel, bool painted, bool bigStars = false)
        {
            float ix = painted ? 16 : 8, iy = painted ? 20 : 8;   // inset from the corners (inside the painted window)
            // owner, 23 Dec: on the painted cards in lists, element and class sit together top-left (element above class,
            // same size) and the name, level and stars share one plate across the foot, over the frame's gem
            bool plate = painted && !bigStars;
            float below = plate ? 40f : 0f;   // the favourite and bond hearts move down under the class
            var el = UI.ElementIcon(root.transform, c.element, 36);
            UI.Place(el.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(ix, -iy), new Vector2(36, 36));
            if (plate)
            {
                var pi = UI.PersonalityIcon(root.transform, ClassInfo.Archetype(c.Class), 36);
                pi.raycastTarget = false;
                if (locked) pi.color = new Color(pi.color.r * 0.38f, pi.color.g * 0.36f, pi.color.b * 0.34f, pi.color.a);
                UI.Place(pi.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(ix, -iy - 40), new Vector2(36, 36));
            }
            if (owned != null && HeroExtras.IsFavorite(c.id))
            {
                var fav = UI.HeartImage(root.transform, true); fav.name = "Favorite";
                UI.Place(fav.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(ix + 5, -iy - 42 - below), new Vector2(26, 26));
                UI.Outline(fav, Color.white, 1.5f);
            }
            // owner, 21 Dec: Bond 10's gold crest (a gold heart on the left, under the favourite heart)
            if (owned != null && !locked && owned.bond >= Game.MaxBond)
            {
                var crest = UI.HeartImage(root.transform, true); crest.name = "BondCrest";
                crest.color = UI.GoldBright;
                bool fav2 = HeroExtras.IsFavorite(c.id);
                UI.Place(crest.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(ix + 3, -iy - (fav2 ? 74 : 42) - below), new Vector2(30, 30));
                UI.Outline(crest, UI.GoldDeep, 1.5f);
            }
            if (owned != null && showLevel && !plate)
            {
                var lv = UI.Image(root.transform, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.88f), UI.Pill, "Level");
                UI.Trim(lv, UI.GoldDeep);
                UI.Place(lv.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-ix, -iy - 2), new Vector2(76, 30));
                var lt = UI.Text(lv.transform, "Lv " + owned.level, 18, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Fill(lt.rectTransform);
                if (owned.awakening > 0)
                {
                    var ab = UI.Image(root.transform, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.88f), UI.Pill, "Asc");
                    UI.Trim(ab, UI.GoldDeep);
                    if (painted) UI.Place(ab.rectTransform, new Vector2(FrameWindow.z, FrameWindow.y), new Vector2(1, 0), new Vector2(-4, 4), new Vector2(54, 26));
                    else UI.Place(ab.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-8, 8), new Vector2(54, 26));
                    var at = UI.Text(ab.transform, "+" + owned.awakening, 17, Ascension.StarColor(c, 0), TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    UI.Fill(at.rectTransform);
                }
            }
            bool story = owned != null && !isNew && Game.HasNewStory(c);   // a story opened since you last looked (Kyle, 29 Dec)
            if (story)
            {
                var n = UI.Image(root.transform, UI.BannerRed, UI.RoundedSmall, "NewStory"); n.raycastTarget = false;
                UI.Trim(n, UI.GoldBright, true);
                UI.Place(n.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-ix, -iy), new Vector2(78, 34));
                var nt = UI.Text(n.transform, "New", 22, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Fill(nt.rectTransform);
            }
            if (isNew)
            {
                var n = UI.Image(root.transform, UI.BannerRed, UI.RoundedSmall, "New"); // red banner ribbon
                UI.Trim(n, UI.GoldBright);
                UI.Place(n.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -48), new Vector2(70, 28));
                var nt = UI.Text(n.transform, "NEW", 17, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Fill(nt.rectTransform);
            }
            if (plate)
            {
                PlateFoot(root, c, owned, locked, showLevel);
                if (selected) SelectedMark(root);
                return;
            }
            var name = UI.Text(root.transform, c.displayName, 20, locked ? UI.Mute : UI.Ink, painted ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, false, FontStyle.Bold);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (painted)
            {
                // the painted nameplate runs across the foot of the frame: the name above, the stars below
                // 3- and 5-star frames: the stars sit just above the small diamond at the foot (owner, 23 Dec), so the name moves up a little
                bool lift = !bigStars && !GemFrame(c) && UI.CardFrame(c.rarity) != null;
                name.rectTransform.anchorMin = new Vector2(0.13f, lift ? 0.142f : 0.108f); name.rectTransform.anchorMax = new Vector2(0.87f, lift ? 0.198f : 0.168f);
                name.rectTransform.offsetMin = Vector2.zero; name.rectTransform.offsetMax = Vector2.zero;
            }
            else UI.Place(name.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(10, 30), new Vector2(180, 28));
            name.resizeTextForBestFit = true; name.resizeTextMinSize = 11; name.resizeTextMaxSize = 20; name.horizontalOverflow = HorizontalWrapMode.Wrap;
            name.verticalOverflow = VerticalWrapMode.Truncate; // lets best fit shrink a long name onto one line instead of wrapping over the stars
            UI.Shadow(name, 2);
            float ss = painted ? (bigStars ? 22 : 13) : 16;
            var stars = AscensionUI.Stars(root.transform, c, ss);
            if (painted && bigStars)
            {
                // summon results: big outlined stars just above the nameplate, readable on any art (owner, 21 Dec)
                UI.Place(stars, new Vector2(0.5f, StarsY), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(c.rarity * (ss + 1), ss));
                OutlineStars(stars);
            }
            else if (painted && GemFrame(c)) SplitAroundGem(stars, 0.082f, ss);   // two either side of the 4-star gem
            else if (painted) UI.Place(stars, new Vector2(0.5f, UI.CardFrame(c.rarity) != null ? 0.122f : 0.082f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(c.rarity * (ss + 1), ss));   // clear of the diamond
            else UI.Place(stars, new Vector2(0, 0), new Vector2(0, 0), new Vector2(10, 8), new Vector2(c.rarity * 17, 16));
            if (locked)
            {
                var lt = UI.Text(root.transform, "Not recruited", 18, UI.Mute, TextAnchor.MiddleCenter);
                UI.Place(lt.rectTransform, new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(190, 30));
            }
            if (selected) SelectedMark(root);
        }

        static void SelectedMark(Image root)
        {
            var sel = UI.Image(root.transform, new Color(1, 1, 1, 0), UI.Rounded, "Selected");
            UI.Fill(sel.rectTransform, -4, -4, -4, -4);
            UI.Trim(sel, UI.GoldBright);
            var check = UI.Image(root.transform, UI.Gold, UI.Circle, "Check");
            UI.Place(check.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(26, 26));
        }

        /// <summary>The list card's foot (owner, 23 Dec): a dark plate over the frame's nameplate and gem, the portrait window
        /// untouched. The name on top (a long title gives the first name), level on the left and stars on the right below.</summary>
        static void PlateFoot(Image root, CharacterData c, HeroSave owned, bool locked, bool showLevel)
        {
            var plate = UI.Image(root.transform, new Color(0.06f, 0.048f, 0.04f, 0.97f), UI.Pill, "NamePlate");
            plate.raycastTarget = false;
            var prt = plate.rectTransform;
            prt.anchorMin = new Vector2(FrameWindow.x + 0.005f, 0.028f); prt.anchorMax = new Vector2(FrameWindow.z - 0.005f, FrameWindow.y - 0.004f);
            prt.offsetMin = prt.offsetMax = Vector2.zero;
            plate.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UI.Trim(plate, locked ? UI.Disabled : UI.GoldDeep, true);
            // owner, 23 Dec (mock-up B): first names only, a size smaller, so the stars below can be bigger
            var name = UI.Text(plate.transform, c.ShortName, 18, locked ? UI.Mute : UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            name.rectTransform.anchorMin = new Vector2(0.04f, 0.5f); name.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            name.rectTransform.offsetMin = name.rectTransform.offsetMax = Vector2.zero;
            name.resizeTextForBestFit = true; name.resizeTextMinSize = 11; name.resizeTextMaxSize = 18;
            name.horizontalOverflow = HorizontalWrapMode.Wrap; name.verticalOverflow = VerticalWrapMode.Truncate;
            UI.Shadow(name, 2);
            if (owned != null && showLevel)
            {
                string lvTxt = "Lv " + owned.level + (owned.awakening > 0 ? "  <color=#" + ColorUtility.ToHtmlStringRGB(Ascension.StarColor(c, 0)) + ">+" + owned.awakening + "</color>" : "");
                var lt = UI.Text(plate.transform, lvTxt, 15, UI.Mute, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                lt.rectTransform.anchorMin = new Vector2(0.06f, 0.04f); lt.rectTransform.anchorMax = new Vector2(0.36f, 0.52f);
                lt.rectTransform.offsetMin = lt.rectTransform.offsetMax = Vector2.zero;
            }
            // owner, 23 Dec: bigger stars (22, were 13) filling the plate's lower half, outlined so they read on the dark plate
            float ss = 22;
            int nStars = Mathf.Max(c.rarity, Ascension.Tier(c));
            var stars = AscensionUI.Stars(plate.transform, c, ss);
            bool lv = owned != null && showLevel;
            UI.Place(stars, new Vector2(lv ? 0.96f : 0.5f, 0.28f), new Vector2(lv ? 1f : 0.5f, 0.5f), Vector2.zero, new Vector2(nStars * (ss + 1), ss));
            OutlineStars(stars);
            if (locked)
            {
                var lt2 = UI.Text(root.transform, "Not recruited", 18, UI.Mute, TextAnchor.MiddleCenter);
                UI.Place(lt2.rectTransform, new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(190, 30));
            }
        }

        /// <summary>A carved rarity frame: an inner band inside the outer trim. 3-star bronze, 4-star silver,
        /// 5-star gold; not-recruited heroes are dark carvings.</summary>
        public static void RarityFrame(Image card, int rarity, bool locked)
        {
            var c = locked ? UI.Disabled : UI.RarityColor(rarity);
            var inner = UI.Image(card.transform, new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f, 1f), UI.TrimRounded, "FrameInner");
            UI.Fill(inner.rectTransform, 4, 4, 4, 4);
            inner.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            if (locked)
            {
                var t = card.transform.Find(UI.TrimName);
                if (t != null && t.GetComponent<Image>() != null) t.GetComponent<Image>().color = new Color(0.32f, 0.29f, 0.26f, 1f);
            }
        }

        /// <summary>A carved groove with a fill, stepped like the kit's bars. The fill is lit at the top.</summary>
        public static Image Bar(Transform parent, float value, Color color, float height = 10)
        {
            var bg = UI.Image(parent, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.92f), UI.Pill, "Bar");
            UI.Trim(bg, UI.SandstoneDark, true);   // bars keep the thin trim (owner, 23 Dec)
            var fill = UI.Image(bg.transform, color, UI.White, "Fill");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = Mathf.Clamp01(value);
            var shade = fill.gameObject.AddComponent<UIGradient>(); shade.top = Color.white; shade.bottom = new Color(0.7f, 0.7f, 0.7f, 1f);
            UI.Fill(fill.rectTransform, 4, 3, 4, 3);
            UI.Size(bg, -1, height);
            return fill;
        }

        [AutoStaticsCleanup] static Texture2D rainbowTex;
        /// <summary>A full bar of slowly drifting rainbow colours: a hero at max level (owner, 20 Dec).</summary>
        public static Image RainbowBar(Transform parent, float height)
        {
            var fill = Bar(parent, 1f, Color.white, height);
            if (rainbowTex == null)
            {
                rainbowTex = new Texture2D(128, 1, TextureFormat.RGBA32, false);
                var px = new Color[128];
                for (int i = 0; i < 128; i++) px[i] = Color.HSVToRGB(i / 128f, 0.62f, 1f);
                rainbowTex.SetPixels(px); rainbowTex.Apply();
                rainbowTex.wrapMode = TextureWrapMode.Repeat; rainbowTex.filterMode = FilterMode.Bilinear;
            }
            var ri = new GameObject("Rainbow", typeof(RectTransform)).AddComponent<RawImage>();
            ri.transform.SetParent(fill.transform, false);
            ri.texture = rainbowTex; ri.raycastTarget = false;
            ri.uvRect = new Rect(0, 0, 1, 1);
            UI.Fill(ri.rectTransform, 0, 0, 0, 0);
            ri.gameObject.AddComponent<RainbowDrift>().img = ri;
            return fill;
        }

        public static Text Header(Transform parent, string title, string sub)
        {
            var t = UI.Text(parent, title, 46, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(t, -1, 60);
            if (!string.IsNullOrEmpty(sub))
            {
                var s = UI.Text(parent, sub, 24, UI.Mute);
                UI.Size(s, -1, 34);
            }
            return t;
        }

        public static RectTransform Row(Transform parent, float height, float spacing = 12)
        {
            var r = UI.Node("Row", parent);
            UI.HLayout(r, spacing);
            UI.Size(r, -1, height);
            return r;
        }

        /// <summary>How many columns of cells fit a menu screen, given the margins the screen keeps (27 Dec: more on long phones,
        /// one fewer where the side menu leaves less room).</summary>
        public static int Across(float cell, float gap, float margins) { return Mathf.Max(1, Mathf.FloorToInt((GameRoot.Room(margins) + gap) / (cell + gap))); }

        /// <summary>A hero's face in a gold ring: his side bust, framed so the whole head shows (Kyle, 29 Dec: a portrait cut to a
        /// circle lost the tall heroes' heads); his portrait when he has no bust. Returns the ring's node.</summary>
        public static RectTransform RoundFace(Transform parent, CharacterData c, float size, bool ring = true)
        {
            var node = UI.Node("Face", parent);
            node.sizeDelta = new Vector2(size, size);
            var back = UI.Image(node, new Color32(62, 44, 74, 255), UI.Circle, "Back"); back.raycastTarget = false;
            UI.Fill(back.rectTransform);
            back.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var art = UI.Image(back.transform, Color.white, null, "Art"); art.raycastTarget = false;
            FrameFace(art, c, size);
            if (ring)
            {
                var r = UI.Image(node, UI.Gold, UI.Ring, "Ring"); r.raycastTarget = false; UI.Fill(r.rectTransform);
                var r2 = UI.Image(node, UI.GoldDeep, UI.Ring, "Ring2"); r2.raycastTarget = false; UI.Fill(r2.rectTransform, 2, 2, 2, 2);
            }
            return node;
        }

        /// <summary>Puts a hero's face into a picture that sits in a round window of this size.</summary>
        public static void FrameFace(Image art, CharacterData c, float size)
        {
            var bust = SideArt.Get(c, true, true);
            art.sprite = bust != null ? bust : c != null ? c.GetPortrait(0) : null;
            art.color = art.sprite != null ? Color.white : Color.clear;
            art.type = Image.Type.Simple;
            art.preserveAspect = true;
            if (bust == null) { UI.Fill(art.rectTransform); return; }
            // a little smaller and lower than the square frame, so the ears stay inside the circle
            var f = SideArt.HeadFrame(c.id, bust.rect.size, size, size, size * 0.08f);
            float k = 0.9f;
            UI.Place(art.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(f.x * k + size * 0.05f, -size * 0.1f), f.size * k * 1.02f);
        }

        /// <summary>A grid with a fixed number of columns.</summary>
        public static RectTransform GridCols(Transform parent, Vector2 cell, int count, int cols, float spacing = 16)
        {
            var g = UI.Node("Grid", parent);
            var grid = UI.Grid(g, cell, new Vector2(spacing, spacing));
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Mathf.Max(1, cols);
            int rows = Mathf.CeilToInt(count / (float)Mathf.Max(1, cols));
            UI.Size(g, -1, Mathf.Max(0, rows * (cell.y + spacing) - spacing));
            return g;
        }

        /// <summary>Team / Presets / Interact tabs shown at the top of the team screens.</summary>
        /// <summary>Today's shared hearts: a heart, a bar and "N / 15 left". Returns the panel so callers can size it.</summary>
        public static RectTransform HeartPool(Transform parent, float height = 64)
        {
            int total = Mathf.Max(1, Game.DB.interactDailyTotal), left = Game.HeartsLeftToday();
            var panel = UI.Panel(parent, new Color(0.18f, 0.05f, 0.1f, 0.85f));
            UI.Size(panel, -1, height);
            UI.Outline(panel, new Color(1f, 0.55f, 0.75f, 0.5f), 1.5f);
            var hi = UI.HeartImage(panel.transform, left > 0);
            UI.Place(hi.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(height * 0.55f, height * 0.55f));   // clear of the frame's corner gems
            var label = UI.Text(panel.transform, "Today's hearts", 22, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Place(label.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(height * 0.55f + 44, 0), new Vector2(150, height));
            var barHolder = UI.Node("Bar", panel.transform);
            barHolder.anchorMin = new Vector2(0, 0.5f); barHolder.anchorMax = new Vector2(1, 0.5f); barHolder.pivot = new Vector2(0, 0.5f);
            barHolder.offsetMin = new Vector2(height * 0.55f + 200, -7); barHolder.offsetMax = new Vector2(-180, 7);   // label, bar and count sit close together
            var fill = Bar(barHolder, left / (float)total, UI.Pink, 14);
            UI.Fill(fill.transform.parent.GetComponent<RectTransform>());
            var count = UI.Text(panel.transform, left > 0 ? "<b>" + left + "</b> / " + total + " left" : "All " + total + " given today", 22, left > 0 ? UI.Ink : UI.Mute, TextAnchor.MiddleRight, false);
            UI.Place(count.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-36, 0), new Vector2(136, height));
            count.resizeTextForBestFit = true; count.resizeTextMinSize = 14; count.resizeTextMaxSize = 22;   // stays inside the frame
            return panel.rectTransform;
        }

        /// <summary>
        /// The Heroes area's tabs: the hero list, Build Team (team and presets) and Interact (the lodge).
        /// active: 0 Heroes, 1 Build Team, 2 Interact. The current tab looks pressed and does nothing when tapped.
        /// </summary>
        public static RectTransform HeroTabs(Transform parent, int active)
        {
            var row = Row(parent, 100, 12);
            string[] names = { "Heroes", "Build Team", "Hearth" };   // the Hearth, once "Interact" (owner, 26 Dec: Lodge is renamed the Hearth)
            string[] icons = { "nav_heroes", "team", null };
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                var b = UI.Button(row, names[i], () =>
                {
                    if (k == active) return;
                    if (k == 0) GameRoot.I.Navigate(ScreenId.Heroes);
                    else if (k == 1) { TeamScreen.Tab = 0; GameRoot.I.Navigate(ScreenId.Team); }
                    else GameRoot.I.Navigate(ScreenId.Interact);
                }, i == active ? BtnStyle.Gold : BtnStyle.Dark, 28);
                UI.Size(b, i == 1 ? 270 : 224, 100);
                // owner, 23 Dec: Muse's painted tab family (Resources/Rail/nav_heroes, nav_team, nav_interact), else the old icons
                string[] painted = { "nav_heroes", "nav_team", "nav_interact" };
                var tabArt = Resources.Load<Sprite>("Rail/" + painted[i]);
                var ic = UI.IconLabel(b, tabArt != null ? tabArt : icons[i] != null ? Game.DB.MenuIcon(icons[i]) : UI.Heart, 44, tabArt == null && icons[i] == null ? UI.Pink : (Color?)null);
                if (i == active) b.gameObject.AddComponent<PressedLook>().Apply(true);
                TutorialCoach.Mark("herotab_" + i, b);
                if (k == 1) Unlocks.Badge(b, Feature.BuildTeam, 30);
                if (k == 2) Unlocks.Badge(b, Feature.Interact, 30);
                if (k == 0 && Game.AnyNewStory())
                {
                    var dot = UI.Image(b.transform, UI.Red, UI.Circle, "Dot");
                    UI.Place(dot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-14, -12), new Vector2(18, 18));
                    UI.Badge(dot, false);
                }
                if (k == 2 && i != active && HearthDay.Calls())
                {
                    var news = UI.Image(b.transform, UI.Red, UI.Circle, "News");   // the heart has the other corner
                    UI.Place(news.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(14, -12), new Vector2(18, 18));
                    UI.Badge(news, false);
                }
                if (k == 2 && Game.PetsLeftAll() > 0)
                {
                    var small = Resources.Load<Sprite>("Rail/nav_interact_small");
                    var dot = UI.Image(b.transform, small != null ? Color.white : UI.Pink, small != null ? small : UI.Heart, "Dot");
                    dot.preserveAspect = true;
                    UI.Place(dot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-14, -12), new Vector2(20, 20));
                    UI.Badge(dot, true);
                }
            }
            return row;
        }

        /// <summary>
        /// A compact team strip for menus before battle: the current team plus preset shortcuts (two pages of five),
        /// so the team can be swapped without leaving. check (optional) marks heroes that break a rule (badLabel: what their mark says).
        /// stage (optional, the campaign): shows the team as it fights there, with the story's hero or the trial fighter in his place;
        /// when someone sits out for him, tapping another hero sits that one out instead.
        /// </summary>
        public static RectTransform MiniTeam(Transform parent, Action onChanged, Func<CharacterData, bool> check = null, string badLabel = null, StageData stage = null, bool big = false, bool bare = false)   // bare: no buttons beside it
        {
            // Kyle, 28 Dec: names stand on a plate inside each picture (they ran into the gold frame); big: the story card's larger cards
            float cw = big ? 172f : 122f, ch = big ? 252f : 178f, step = cw + 10f;
            var box = UI.Image(parent, new Color(0, 0, 0, 0f), UI.White, "MiniTeam");
            UI.Size(box, -1, ch + 4f);
            var team = UI.Node("Team", box.transform);
            UI.Place(team, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -2), new Vector2(step * 5f, ch));
            UI.HLayout(team, 10);
            var t = Game.Save.team;
            // hold a hero and drag him to another place (Kyle, 28 Dec); the trial fighters below are dropped here too
            var drop = box.gameObject.AddComponent<MiniTeamDrop>();
            CharacterData sitsOut = null;
            var story = stage != null ? StageRules.Extra(stage) : null;
            var loans = stage != null ? StageRules.AllPicked(stage) : null;
            var lineup = story != null || loans != null && loans.Count > 0 ? StageRules.Lineup(stage, out sitsOut) : null;
            for (int i = 0; i < 5; i++)
            {
                var c = string.IsNullOrEmpty(t[i]) ? null : Game.DB.Character(t[i]);
                var fighter = lineup != null ? lineup.Find(e => e.slot == i) : null;
                bool lent = fighter != null && story == null && loans.Contains(fighter.character);   // a borrowed hero stands here
                bool added = lent || fighter != null && story != null && fighter.character == story.character;   // or the story's own
                if (lineup != null) c = fighter != null ? fighter.character : null;   // someone may have moved to an empty place
                var cell = UI.Node("Slot" + i, team);
                UI.Size(cell, cw, ch);
                drop.cells.Add(cell);
                if (c == null)
                {
                    var e = UI.Image(cell, new Color(1, 1, 1, 0.06f), UI.Rounded, "Empty");
                    UI.Fill(e.rectTransform);
                    continue;
                }
                bool ok = added || check == null || check(c);
                var fr = UI.Image(cell, ok ? UI.RarityColor(c.rarity) : (Color)UI.Red, UI.Rounded, "Frame");
                UI.Fill(fr.rectTransform);
                var h = Game.Owned(c.id);
                var pb = PortraitBox(fr.transform, c.GetPortrait(h != null ? h.costume : 0), c.GetTint(h != null ? h.costume : 0));
                UI.Fill(pb.rectTransform, 3, 3, 3, 3);
                CarvedFrame(fr, pb, c.rarity, ok ? (Color?)null : new Color(1f, 0.45f, 0.42f, 1f));
                float es = big ? 38f : 30f;
                var ei = UI.ElementIcon(fr.transform, c.element, es);
                UI.Place(ei.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(9, -9), new Vector2(es, es));
                float plateH = big ? 66f : 52f;
                var plate = UI.Image(fr.transform, new Color(0.045f, 0.03f, 0.02f, 0.9f), UI.White, "Plate"); plate.raycastTarget = false;
                plate.rectTransform.anchorMin = Vector2.zero; plate.rectTransform.anchorMax = new Vector2(1, 0); plate.rectTransform.pivot = new Vector2(0.5f, 0);
                plate.rectTransform.offsetMin = new Vector2(11, 11); plate.rectTransform.offsetMax = new Vector2(-11, plateH + 4f);
                if (!ok)
                {
                    // Kyle, 29 Dec: his face stays clear; he's dimmed, with a red strip over his name
                    var off = UI.Image(fr.transform, new Color(0.03f, 0.02f, 0.02f, 0.5f), UI.White, "Off"); off.raycastTarget = false;
                    UI.Fill(off.rectTransform, 11, 11, 11, plateH + 4f);
                    var x = UI.Image(fr.transform, new Color32(178, 38, 44, 255), UI.White, "Bad"); x.raycastTarget = false;
                    x.rectTransform.anchorMin = Vector2.zero; x.rectTransform.anchorMax = new Vector2(1, 0); x.rectTransform.pivot = new Vector2(0.5f, 0);
                    x.rectTransform.offsetMin = new Vector2(11, plateH + 4f); x.rectTransform.offsetMax = new Vector2(-11, plateH + 34f);
                    var xt = UI.Text(x.transform, string.IsNullOrEmpty(badLabel) ? "Not allowed" : badLabel, 18, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    UI.Fill(xt.rectTransform); xt.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
                if (added)
                {
                    var tag = UI.Tag(cell, fighter.loan ? "On loan" : "Story", UI.Gold);
                    UI.Place((RectTransform)tag.transform.parent, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, plateH + 2f), new Vector2(92, 28));   // the plaque (Tag returns its text), low, so his face shows
                }
                else if (story != null && sitsOut != null) { var who = c; UI.Click(fr, () => { StageRules.SitOut(stage, who); if (onChanged != null) onChanged(); }); }
                if (lent)
                {
                    var g = c;   // to another place, or off the team: back he goes
                    drop.Drag(fr.gameObject, g.id, i, null, 1f, to => { if (to >= 0) StageRules.PlaceLoan(stage, g, to); else StageRules.Unpick(stage, g); AudioManager.I.Sfx("click"); if (onChanged != null) onChanged(); });
                }
                else if (!added)
                {
                    var own = c.id;
                    drop.Drag(fr.gameObject, own, i, null, 1f, to => { if (to < 0 || !StageRules.MoveOwn(stage, own, to)) return; Game.Commit(); AudioManager.I.Sfx("click"); if (onChanged != null) onChanged(); });
                }
                int level = added && fighter.loan ? fighter.level : h != null ? h.level : 0;
                var lv = UI.Text(plate.transform, c.ShortName + (level > 0 ? "\n<color=#ffd970>Lv " + level + "</color>" : ""), big ? 25 : 20, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Fill(lv.rectTransform, 4, 1, 4, 1); lv.lineSpacing = 0.85f;
                lv.resizeTextForBestFit = true; lv.resizeTextMinSize = 13; lv.resizeTextMaxSize = big ? 26 : 22; lv.verticalOverflow = VerticalWrapMode.Truncate;
            }

            if (bare) return box.rectTransform;
            var right = UI.Node("Presets", box.transform);
            right.anchorMin = new Vector2(0, 0); right.anchorMax = new Vector2(1, 1);
            right.offsetMin = new Vector2(step * 5f + 14f, 0); right.offsetMax = new Vector2(0, 0);
            if (!Unlocks.Has(Feature.Presets))
            {
                // before presets open: Auto and Edit team (once Build Team is open), and when presets arrive
                UI.VLayout(right, 10);
                if (Unlocks.Has(Feature.BuildTeam)) TeamButtons(right, onChanged, false);
                var lt = UI.Text(right, "Team presets: " + Unlocks.LockText(Feature.Presets).Replace("Clear", "clear") + ".", 20, UI.Mute, TextAnchor.MiddleLeft, false, FontStyle.Italic);
                UI.Size(lt, -1, 60);
                return box.rectTransform;
            }
            // three thumb-sized buttons (Kyle, 27 Dec); the ten presets were 3.5 mm chips here, and are a window of their own now
            UI.VLayout(right, big ? 16 : 6);
            TeamButtons(right, onChanged, true, big ? 116f : 86f);
            return box.rectTransform;
        }

        static void TeamButtons(RectTransform right, Action onChanged, bool presets, float height = 88f)
        {
            var row = Row(right, height, 12);
            Action<Button> wide = b => UI.Size(b, 0, height, 1);
            wide(UI.Button(row, "Auto", () =>
            {
                Game.AutoTeam(); AudioManager.I.Sfx("buff");
                GameRoot.I.Toast("Strongest team set · Power " + Game.TeamPower().ToString("N0"));
                if (onChanged != null) onChanged();
            }, BtnStyle.Gold, 28));
            if (presets) { wide(UI.Button(row, "Presets", () => PresetWindow(onChanged), BtnStyle.Dark, 28)); row = Row(right, height, 12); }
            wide(UI.Button(row, "Edit team", () => { TeamScreen.Tab = 0; GameRoot.I.Navigate(ScreenId.Team); }, BtnStyle.Dark, 28));
        }

        /// <summary>The ten presets as big buttons: tap one and it is the team.</summary>
        static void PresetWindow(Action onChanged)
        {
            var m = GameRoot.I.Modal(1340);
            GameRoot.ModalTitle(m, "Team presets");
            var presets = Game.Presets();
            var grid = GridCols(m, new Vector2(622, 100), 10, 2, 12);
            for (int i = 0; i < 10; i++)
            {
                int idx = i; bool empty = Game.PresetEmpty(i); int power = 0;
                foreach (var id in presets[i].members) if (!string.IsNullOrEmpty(id) && Game.Owned(id) != null) power += Game.Power(id);
                var b = UI.Button(grid, (i + 1) + ".  " + presets[i].name + (empty ? "   <size=24>empty</size>" : "   <size=24>power " + power.ToString("N0") + "</size>"), () =>
                {
                    if (empty) { GameRoot.I.Toast("Preset " + (idx + 1) + " is empty. Save one in Build Team > Presets."); return; }
                    if (!Game.LoadPreset(idx)) { GameRoot.I.Toast("None of that preset's heroes are owned"); return; }
                    AudioManager.I.Sfx("click");
                    GameRoot.I.CloseModal();
                    if (onChanged != null) onChanged();
                }, BtnStyle.Dark, 28);
                if (empty) { var cg = b.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.5f; }
            }
            UI.Size(UI.Button(GameRoot.ButtonRow(m), "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 260, 100);
        }

        public static RectTransform GridOf(Transform parent, Vector2 cell, int count, float width = 1760)
        {
            var g = UI.Node("Grid", parent);
            var grid = UI.Grid(g, cell, new Vector2(16, 16));
            grid.childAlignment = TextAnchor.UpperCenter;   // rows sit centred, not hard left with a gap on the right
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            int cols = Mathf.Max(1, Mathf.FloorToInt((width + 16) / (cell.x + 16)));
            grid.constraintCount = cols;
            int rows = Mathf.CeilToInt(count / (float)cols);
            UI.Size(g, -1, Mathf.Max(0, rows * (cell.y + 16) - 16));
            return g;
        }
    }

    /// <summary>The small team row's places as somewhere to drop a held portrait (Kyle, 28 Dec). The place under the finger lights up.</summary>
    public class MiniTeamDrop : MonoBehaviour
    {
        public readonly System.Collections.Generic.List<RectTransform> cells = new System.Collections.Generic.List<RectTransform>();
        Image glow;

        int SlotAt(Vector2 at)
        {
            for (int i = 0; i < cells.Count; i++) if (cells[i] != null && RectTransformUtility.RectangleContainsScreenPoint(cells[i], at, null)) return i;
            return -1;
        }

        void Light(int slot, int from)
        {
            if (slot < 0 || slot == from) { if (glow != null) glow.gameObject.SetActive(false); return; }
            if (glow == null) { glow = UI.Image(cells[slot], new Color(1f, 0.82f, 0.36f, 0.42f), UI.Rounded, "Glow"); glow.raycastTarget = false; }
            glow.gameObject.SetActive(true);
            glow.transform.SetParent(cells[slot], false); glow.transform.SetAsLastSibling();
            UI.Fill(glow.rectTransform);
        }

        /// <summary>Makes something draggable onto the row. lift: the part that follows the finger (null: all of it).
        /// done: the place he was dropped on, -1 off the team; not called when he is put back where he was.</summary>
        public void Drag(GameObject what, string heroId, int from, RectTransform lift, float scale, Action<int> done)
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            var g = what.GetComponent<Graphic>(); if (g != null) g.raycastTarget = true;
            var d = what.AddComponent<TeamDrag>();
            d.heroId = heroId; d.fromSlot = from; d.layer = (RectTransform)canvas.rootCanvas.transform; d.lift = lift; d.liftScale = scale * 1.12f;
            d.slotAt = SlotAt;
            d.onHover = slot => Light(slot, from);
            d.onDrop = (x, slot) => { if (slot != from || from < 0) done(slot); };
        }
    }

    /// <summary>Scrolls a rainbow bar's colours slowly sideways.</summary>
    public class RainbowDrift : MonoBehaviour
    {
        public RawImage img;
        void Update() { if (img != null) { var r = img.uvRect; r.x = (Time.unscaledTime * 0.05f) % 1f; img.uvRect = r; } }
    }
}
