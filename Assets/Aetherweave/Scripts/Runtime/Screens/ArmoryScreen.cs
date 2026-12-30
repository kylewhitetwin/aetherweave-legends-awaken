using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The Armory (Home menu): forge duplicate weapons into one (+1 a copy, up to +10), use Temper Stones as stand-in
    /// duplicates, and meld extra copies into Forge Embers for the Armory shop. A 3-star stays 3-star at +10.
    /// Logic lives in <see cref="Weapons"/> (Progression.cs).
    /// </summary>
    public partial class ArmoryScreen : GameScreen
    {
        [AutoStaticsCleanup] static string selectedId;
        /// <summary>The Relics tab (relics overhaul, 22 Dec 2026): upgrade, reroll and salvage relics.</summary>
        [AutoStaticsCleanup] static bool relicTab;
        [AutoStaticsCleanup] static string selectedRelic;

        public override void Build()
        {
            // the armory's own forge hall; dimmed a little so the panels read, but the fire still glows
            var forge = Resources.Load<Sprite>("Backdrops/armory");
            UI.Cover(root, forge != null ? forge : Game.DB.keyArt, forge != null ? new Color(0.62f, 0.58f, 0.55f, 1f) : new Color(0.34f, 0.281f, 0.237f, 1f));
            var s = Game.Save;
            var cfg = Game.DB.gacha;
            if (relicTab) { BuildRelics(s, cfg); return; }

            // ---------- left: one row per weapon you own ----------
            var left = UI.Node("Left", root);
            left.anchorMin = new Vector2(0, 0); left.anchorMax = new Vector2(1, 1);
            left.offsetMin = new Vector2(40, 30); left.offsetMax = new Vector2(-900, -30);
            UI.VLayout(left, 12);
            // (27 Dec: no heading; the side menu says where you are, and the rules are behind the ?)
            Tabs(left);
            var listBox = UI.Node("List", left);
            UI.Size(listBox, -1, -1, 1, 1);
            var content = UI.Scroll(listBox, 8, 8);

            var ids = new List<string>();
            foreach (var w in s.weapons) if (!ids.Contains(w.id) && Weapons.Data(w) != null) ids.Add(w.id);
            ids.Sort((a, b) =>
            {
                var da = Game.DB.Weapon(a); var db = Game.DB.Weapon(b);
                return da.rarity != db.rarity ? db.rarity.CompareTo(da.rarity) : string.CompareOrdinal(da.displayName, db.displayName);
            });
            if (selectedId == null || !ids.Contains(selectedId)) selectedId = ids.Count > 0 ? ids[0] : null;
            foreach (var id in ids) WeaponRow(content, id);
            UI.AddScrollBar(content);

            // ---------- right: the selected weapon, then the embers and the shop ----------
            var right = UI.Node("Right", root);
            right.anchorMin = new Vector2(1, 0); right.anchorMax = new Vector2(1, 1); right.pivot = new Vector2(1, 0.5f);
            right.offsetMin = new Vector2(-860, 30); right.offsetMax = new Vector2(-40, -30 - GameRoot.PillClear);   // clear of the currency pill
            UI.VLayout(right, 14);
            if (ids.Count == 0)
            {
                Sprite shape = null;
                foreach (var w in Game.DB.weapons) if (w != null && w.icon != null && !w.IsSignature) { shape = w.icon; break; }
                EmptyPanel(right, shape, "Your forge is waiting", "Weapons make your heroes stronger. Summon your first one on the weapon banner.", "Summon weapons",
                    () => { SummonScreen.OpenWeapons = true; GameRoot.I.Navigate(ScreenId.Summon); }, BtnStyle.Teal);
            }
            else BuildDetail(right);
            BuildEmbers(right, s, cfg);
        }

        const float DetailH = 654f;

        /// <summary>What the tab shows while you own nothing: what it is for, and where the first one comes from (Kyle, 28 Dec).</summary>
        static void EmptyPanel(RectTransform right, Sprite shape, string title, string body, string button, System.Action go, BtnStyle style)
        {
            var panel = UI.Panel(right);
            UI.Size(panel, -1, DetailH);
            var glow = UI.Image(panel.transform, new Color(1f, 0.67f, 0.2f, 0.3f), UI.Soft, "Glow"); glow.raycastTarget = false;
            UI.Place(glow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -190), new Vector2(420, 360));
            if (shape != null)
            {
                var im = UI.Image(panel.transform, new Color(0.09f, 0.065f, 0.045f, 1f), shape, "Shape"); im.preserveAspect = true; im.raycastTarget = false;
                UI.Place(im.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -190), new Vector2(230, 230));
            }
            var t = UI.Text(panel.transform, title, 42, UI.GoldBright, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -320), new Vector2(740, 60));
            var b = UI.Text(panel.transform, body, 29, UI.Ink, TextAnchor.UpperCenter);
            UI.Place(b.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -388), new Vector2(720, 84));
            var bt = UI.Button(panel.transform, button, go, style, 32);
            UI.Place(bt.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(400, 118));
        }

        /// <summary>A row of the lists: bright carved gold for the open one, dark bronze for the rest (Kyle, 28 Dec: the open one was hard to spot).</summary>
        static Image ListRow(RectTransform content, bool sel, float h)
        {
            var row = UI.Image(content, sel ? UI.Panel2 : UI.PanelColor, UI.RoundedSmall, "Row");
            UI.Size(row, -1, h);
            UI.Trim(row, sel ? Color.white : UI.SandstoneDark);
            if (!sel) return row;
            var halo = UI.Image(row.transform, new Color(1f, 0.8f, 0.35f, 0.3f), UI.Soft, "Selected");
            UI.Fill(halo.rectTransform, 14, 14, 14, 14); halo.raycastTarget = false;
            halo.transform.SetAsFirstSibling();
            return row;
        }

        /// <summary>
        /// One weapon in the list (Kyle, 28 Dec, from the picture he approved): its picture on a glow in its rarity colour, the name,
        /// then stars, forge level, copies and whose it is; the class symbol or signature hero on the right.
        /// </summary>
        void WeaponRow(RectTransform content, string id)
        {
            var d = Game.DB.Weapon(id);
            var best = Weapons.Best(id);
            int copies = Weapons.Copies(id).Count;
            bool sel = id == selectedId;
            var rc = UI.RarityColor(d.rarity);
            const float rowH = 114f;
            var row = ListRow(content, sel, rowH);
            var gl = UI.Image(row.transform, new Color(rc.r, rc.g, rc.b, 0.32f), UI.Soft, "Glow");
            UI.Place(gl.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(62, 0), new Vector2(120, 110)); gl.raycastTarget = false;
            var ic = UI.Image(row.transform, Color.white, d.icon, "Icon"); ic.preserveAspect = true; ic.raycastTarget = false;
            UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(84, 84));
            float rightPad = HeroDetailScreen.WielderMark(row.transform, d, 82f, 16f, false) + 10f;

            var nm = UI.Text(row.transform, d.displayName, 29, sel ? UI.GoldBright : UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            nm.rectTransform.anchorMin = new Vector2(0, 0.5f); nm.rectTransform.anchorMax = new Vector2(1, 1);
            nm.rectTransform.offsetMin = new Vector2(118, 0); nm.rectTransform.offsetMax = new Vector2(-rightPad, -12);
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 18; nm.resizeTextMaxSize = 29; nm.verticalOverflow = VerticalWrapMode.Truncate;

            var low = UI.Node("Line2", row.transform);
            low.anchorMin = new Vector2(0, 0); low.anchorMax = new Vector2(1, 0.5f);
            low.offsetMin = new Vector2(118, 14); low.offsetMax = new Vector2(-rightPad, 0);
            UI.HLayout(low, 14, 0, TextAnchor.MiddleLeft);
            var hold = UI.Node("Stars", low); UI.Size(hold, 5 * 25, 30);   // five wide on every row, so the levels line up
            var stars = AscensionUI.Stars(hold, d.rarity, 0, 24);
            foreach (var g in stars.GetComponentsInChildren<Image>()) g.color = rc;
            UI.Place(stars, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(d.rarity * 25, 24));
            Widgets.OutlineStars(stars);
            UI.Size(UI.Text(low, "+" + best.asc, 28, best.asc > 0 ? UI.GoldBright : UI.Mute, TextAnchor.MiddleLeft, false, FontStyle.Bold), 56, 36);
            UI.Size(UI.Text(low, copies + (copies == 1 ? " copy" : " copies"), 24, UI.Mute, TextAnchor.MiddleLeft), 116, 36);
            var by = Weapons.EquippedBy(best.uid);
            var byc = by != null ? Game.DB.Character(by.id) : null;
            string who = byc != null ? "Equipped by " + byc.ShortName : d.IsSignature && d.signatureOwner != null ? d.signatureOwner.ShortName : "";
            var wt = UI.Text(low, who, 24, byc != null ? UI.JadeBright : (Color)new Color32(255, 155, 224, 255), TextAnchor.MiddleRight, false, FontStyle.Bold);
            UI.Size(wt, 0, 36, 1); wt.resizeTextForBestFit = true; wt.resizeTextMinSize = 16; wt.resizeTextMaxSize = wt.fontSize; wt.verticalOverflow = VerticalWrapMode.Truncate;
            var wid = id;
            UI.Click(row, () => { selectedId = wid; Rebuild(); });
        }

        static string Boosted(WeaponData d, int asc) { return Mathf.RoundToInt(d.Boost(asc) * 100f) + "%"; }

        static string Number(ModKind k, float v)
        {
            return ModInfo.Flat(k) ? Mathf.RoundToInt(v).ToString() : (v * 100f).ToString(v * 100f < 10f ? "0.#" : "0") + "%";
        }

        string forgedUid;   // the weapon just forged: the next draw plays the burst (once)

        /// <summary>One stat: its name, what it is now and what the next forge makes it. Just after a forge it shows the gain in green first.</summary>
        void StatBox(Transform panel, float y, float h, string label, string was, string now, string next, bool grew)
        {
            var box = UI.Image(panel, UI.PanelColor, UI.Pill, "Stat"); box.raycastTarget = false;
            UI.Trim(box, UI.SandstoneDark);
            UI.Place(box.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(332, -y), new Vector2(464, h));
            var l = UI.Text(box.transform, label, 28, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold); UI.Fill(l.rectTransform, 24, 2, 220, 2);
            l.resizeTextForBestFit = true; l.resizeTextMinSize = 18; l.resizeTextMaxSize = 28; l.verticalOverflow = VerticalWrapMode.Truncate;
            var v = UI.Text(box.transform, "", 32, UI.Ink, TextAnchor.MiddleRight, false, FontStyle.Bold); UI.Fill(v.rectTransform, 210, 2, 24, 2);
            v.resizeTextForBestFit = true; v.resizeTextMinSize = 18; v.resizeTextMaxSize = 32; v.verticalOverflow = VerticalWrapMode.Truncate;
            string rest = now + (next == null || next == now ? "" : "  <color=#" + Hex(UI.Mute) + ">›</color>  <color=#" + Hex(UI.JadeBright) + ">" + next + "</color>");
            v.text = rest;
            if (!grew) return;
            v.text = "<color=#" + Hex(UI.Mute) + ">" + was + "  ›</color>  <color=#" + Hex(UI.JadeBright) + ">" + now + "</color>";
            UI.Tween(1.5f, k =>
            {
                if (v == null) return;
                float f = Settings.BatterySaver || Settings.ReduceMotion ? 0f : Mathf.Sin(Mathf.Clamp01(k / 0.25f) * Mathf.PI);
                v.transform.localScale = Vector3.one * (1f + 0.14f * f);
            }, () => { if (v != null) v.text = rest; });
        }

        /// <summary>The burst when a weapon is forged: light and sparks off its picture, about a second, never in the way of a tap.</summary>
        static void ForgeBurst(Transform panel, Vector2 at, RectTransform icon)
        {
            if (Settings.ReduceMotion) return;
            var hold = UI.Node("Burst", panel);
            UI.Place(hold, new Vector2(0, 1), new Vector2(0.5f, 0.5f), at, new Vector2(10, 10));
            var fan = UI.Node("Rays", hold); UI.Place(fan, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 860));
            var rays = fan.gameObject.AddComponent<SunRays>(); rays.count = 18; rays.share = 0.4f; rays.raycastTarget = false; rays.color = new Color(1f, 0.8f, 0.4f, 0f);
            var flash = UI.Image(hold, new Color(1f, 0.86f, 0.55f, 0f), UI.Soft, "Flash"); flash.raycastTarget = false;
            UI.Place(flash.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 560));
            var ring = UI.Image(hold, new Color(1f, 0.89f, 0.63f, 0f), UI.Ring, "Ring"); ring.raycastTarget = false;
            var bn = UI.Node("Sparks", hold); UI.Place(bn, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10));
            var bits = bn.gameObject.AddComponent<LeafFall>(); bits.raycastTarget = false; bits.shards = Settings.BatterySaver ? 22 : 48; bits.power = 520f;
            icon.SetAsLastSibling(); hold.SetSiblingIndex(icon.GetSiblingIndex());   // behind the weapon itself
            const float life = 1.2f;
            UI.Tween(life, k =>
            {
                if (hold == null) return;
                float t = k * life, open = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.45f), 3f), fade = 1f - Mathf.Clamp01((t - 0.3f) / 0.6f);
                rays.color = new Color(1f, 0.8f, 0.4f, 0.75f * fade); fan.localScale = Vector3.one * Mathf.Max(0.05f, open); fan.localEulerAngles = new Vector3(0, 0, -t * 30f);
                flash.color = new Color(1f, 0.86f, 0.55f, 0.9f * (1f - Mathf.Clamp01(t / 0.5f)));
                ring.color = new Color(1f, 0.89f, 0.63f, 1f - Mathf.Clamp01(t / 0.6f));
                UI.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (80f + 640f * open));
                bits.Step(t, 1f, -1f);
                if (icon != null) icon.localScale = Vector3.one * (1f + 0.22f * (1f - Mathf.Clamp01(t / 0.4f)));
            }, () => { if (hold != null) Object.Destroy(hold.gameObject); if (icon != null) icon.localScale = Vector3.one; });
        }

        void Forged(WeaponData d, WeaponItem best)
        {
            forgedUid = best.uid;
            AudioManager.I.Sfx("upgrade"); AudioManager.I.Sfx("impact"); Haptics.Hit(true);
            Rebuild();   // the numbers and the bar say what happened, so no message over the picture
        }

        /// <summary>The open weapon (Kyle, 28 Dec): big picture, one box per stat with what the next forge makes it, the forge level as ten
        /// bars, then Forge, Temper and Meld.</summary>
        void BuildDetail(RectTransform right)
        {
            var panel = UI.Panel(right);
            UI.Size(panel, -1, DetailH);
            if (selectedId == null) return;
            var d = Game.DB.Weapon(selectedId);
            var best = Weapons.Best(selectedId);
            var spare = Weapons.Spare(selectedId, best);
            bool maxed = best.asc >= WeaponData.MaxAscension, fresh = forgedUid == best.uid && best.asc > 0;
            forgedUid = null;
            var rc = UI.RarityColor(d.rarity);
            int curAsc = best.asc;

            // the weapon, big, on a glow in its rarity colour
            var at = new Vector2(176, -212);
            var glow = UI.Image(panel.transform, new Color(rc.r, rc.g, rc.b, 0.4f), UI.Soft, "Glow"); glow.raycastTarget = false;
            UI.Place(glow.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), at, new Vector2(330, 360));
            var ic = UI.Image(panel.transform, Color.white, d.icon, "Icon"); ic.preserveAspect = true;
            UI.Place(ic.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), at, new Vector2(284, 284));
            HeroInfoPopups.TapArea(ic, () => HeroInfoPopups.ShowWeaponEffects(d, curAsc));

            var nm = UI.Text(panel.transform, d.displayName, 34, UI.GoldBright, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Place(nm.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(334, -30), new Vector2(460, 46));
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 20; nm.resizeTextMaxSize = 34; nm.verticalOverflow = VerticalWrapMode.Truncate;
            var stars = AscensionUI.Stars(panel.transform, d.rarity, 0, 30);
            foreach (var g in stars.GetComponentsInChildren<Image>()) g.color = rc;
            UI.Place(stars, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(334, -103), new Vector2(d.rarity * 32, 30));
            Widgets.OutlineStars(stars);
            var by = Weapons.EquippedBy(best.uid);
            var byc = by != null ? Game.DB.Character(by.id) : null;
            var wl = UI.Text(panel.transform, byc != null ? "Equipped by " + byc.ShortName : d.IsSignature && d.signatureOwner != null ? d.signatureOwner.ShortName + " only" : d.WielderText, 26,
                byc != null ? UI.JadeBright : d.IsSignature ? (Color)new Color32(255, 155, 224, 255) : (Color)new Color32(159, 216, 255, 255), TextAnchor.MiddleRight, false, FontStyle.Bold);
            UI.Place(wl.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(510, -103), new Vector2(284, 36));
            wl.resizeTextForBestFit = true; wl.resizeTextMinSize = 16; wl.resizeTextMaxSize = 26; wl.verticalOverflow = VerticalWrapMode.Truncate;

            // the stats, one per box
            float pitch = Mathf.Min(76f, 232f / (1 + d.mods.Count)), sy = 134f;
            int a0 = Mathf.Max(0, best.asc - 1), a1 = best.asc, a2 = best.asc + 1;
            StatBox(panel.transform, sy, pitch - 8f, "ATK & HP", Boosted(d, a0), Boosted(d, a1), maxed ? null : Boosted(d, a2), fresh && Boosted(d, a0) != Boosted(d, a1));
            foreach (var m in d.mods)
            {
                sy += pitch;
                float v0 = m.value * d.Scale(a0), v1 = m.value * d.Scale(a1), v2 = m.value * d.Scale(a2);
                StatBox(panel.transform, sy, pitch - 8f, ModInfo.Name(m.kind) + (m.kind == ModKind.DamageReduction ? " −" : ""), Number(m.kind, v0), Number(m.kind, v1), maxed ? null : Number(m.kind, v2), fresh && Number(m.kind, v0) != Number(m.kind, v1));
            }

            // the forge level: ten bars that fill with gold
            var fl = UI.Text(panel.transform, maxed ? "Fully forged" : "Forge level", 28, UI.Gold, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Place(fl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -378), new Vector2(160, 40));
            var fn = UI.Text(panel.transform, "+" + best.asc + " <color=#" + Hex(UI.Mute) + ">/ +" + WeaponData.MaxAscension + "</color>", 32, UI.GoldBright, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Place(fn.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(194, -378), new Vector2(140, 40));
            string about = !string.IsNullOrEmpty(d.description) ? d.description : !string.IsNullOrEmpty(d.bestFor) ? "Best for " + d.bestFor + "." : "";
            if (about.Length > 0)
            {
                var ab = UI.Text(panel.transform, about, 24, UI.Mute, TextAnchor.MiddleRight, true, FontStyle.Italic);
                UI.Place(ab.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(338, -372), new Vector2(456, 54));
                ab.resizeTextForBestFit = true; ab.resizeTextMinSize = 16; ab.resizeTextMaxSize = 24; ab.verticalOverflow = VerticalWrapMode.Truncate;
            }
            const float barW = 68f; float gap = (764f - barW * WeaponData.MaxAscension) / (WeaponData.MaxAscension - 1);
            for (int i = 0; i < WeaponData.MaxAscension; i++)
            {
                var pos = new Vector2(30f + i * (barW + gap), -432f);
                var edge = UI.Image(panel.transform, UI.Sandstone, UI.White, "BarEdge"); edge.raycastTarget = false;
                UI.Place(edge.rectTransform, new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(barW, 24));
                var fill = UI.Image(edge.transform, i < best.asc ? UI.GoldBright : UI.Obsidian, UI.White, "Bar"); fill.raycastTarget = false;
                UI.Fill(fill.rectTransform, 3, 3, 3, 3);
                if (fresh && i == best.asc - 1)
                {
                    var f = fill.rectTransform;
                    UI.Tween(0.45f, k => { if (f != null) f.anchorMax = new Vector2(Mathf.Max(0.12f, UI.EaseOut(k)), 1f); });
                }
            }

            // three buttons, each with what it uses, or why it can't be used, underneath
            var row = UI.Node("Buttons", panel.transform);
            UI.Place(row, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(770, 144));
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 12; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            int spares = Weapons.Copies(selectedId).Count - 1;
            var forge = UI.Button(row, "Forge\n<size=24>" + (maxed ? "Fully forged" : spare != null ? "Uses 1 of " + spares + (spares == 1 ? " spare" : " spares") : "Needs a spare copy") + "</size>", () =>
            {
                if (Weapons.Forge(best, spare)) Forged(d, best);
            }, BtnStyle.Forge, 34);
            forge.interactable = spare != null && !maxed;
            int stones = Weapons.Temper(d.rarity);
            var temper = UI.Button(row, "Temper\n<size=24>" + (maxed ? "Fully forged" : stones > 0 ? "Uses 1 of " + stones + (stones == 1 ? " stone" : " stones") : "No " + d.rarity + "-star stones") + "</size>", () =>
            {
                if (Weapons.ForgeWithStone(best)) Forged(d, best);
            }, BtnStyle.Dark, 34);
            temper.interactable = stones > 0 && !maxed;
            var meld = UI.Button(row, "Meld\n<size=24>" + (spare != null ? "1 spare for " + Weapons.MeldValue(spare) + " embers" : "Needs a spare copy") + "</size>", () =>
            {
                GameRoot.I.Confirm("Meld a spare?", "This melts one spare " + d.displayName + " into " + Weapons.MeldValue(spare) + " Forge Embers for good. You keep your best copy.", "Meld it", () =>
                {
                    int e = Weapons.Meld(spare);
                    if (e > 0) { AudioManager.I.Sfx("coin"); GameRoot.I.Toast("+" + e + " Forge Embers"); }
                    Rebuild();
                });
            }, BtnStyle.Dark, 34);
            meld.interactable = spare != null;
            foreach (var b in new[] { forge, temper, meld }) SummonScreen.Fit(b);
            if (fresh) ForgeBurst(panel.transform, at, ic.rectTransform);
        }

        /// <summary>The shop, one row (Kyle, 28 Dec): each button says what you have and what it costs. With extras to melt, Meld all takes
        /// a place in the same row, so nothing else moves.</summary>
        void BuildEmbers(RectTransform right, SaveData s, GachaConfig cfg)
        {
            var panel = UI.Panel(right);
            UI.Size(panel, -1, -1, -1, 1);
            var t = UI.Text(panel.transform, "Armory shop", 30, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -24), new Vector2(330, 40));
            var em = UI.Text(panel.transform, "Forge Embers <color=#ff9a4a>" + s.forgeEmbers.ToString("N0") + "</color>", 28, UI.Ink, TextAnchor.MiddleRight, false, FontStyle.Bold);
            UI.Place(em.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-32, -24), new Vector2(420, 40));
            var row = UI.Node("Shop", panel.transform);
            row.anchorMin = Vector2.zero; row.anchorMax = Vector2.one; row.offsetMin = new Vector2(26, 24); row.offsetMax = new Vector2(-26, -70);
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 8; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            var extras = Weapons.Extras();
            int gain = 0; foreach (var w in extras) gain += Weapons.MeldValue(w);
            if (extras.Count > 0)
                Ware(row, null, 0, "×" + extras.Count, "Meld all", "+" + gain + " embers", true, BtnStyle.Forge, () => ConfirmMeldAll(extras.Count, gain));
            for (int r = 3; r <= 5; r++)
            {
                int rarity = r;
                Ware(row, Resources.Load<Sprite>("Rail/temper_" + r), r, "Have " + Weapons.Temper(r), "Temper Stone", cfg.TemperCost(r) + " embers", s.forgeEmbers >= cfg.TemperCost(r), BtnStyle.Dark,
                    () => { if (Weapons.BuyTemper(rarity)) { AudioManager.I.Sfx("coin"); Rebuild(); } });
            }
            Ware(row, Game.DB.fangIcon, 0, "Have " + s.fangCrystals, "Fang Crystal", cfg.fangCrystalEmbers + " embers", s.forgeEmbers >= cfg.fangCrystalEmbers, BtnStyle.Dark,
                () => { if (Weapons.BuyFangCrystal()) { AudioManager.I.Sfx("coin"); Rebuild(); } });
        }

        /// <summary>One button of the shop: picture, stars and how many you have on top; name and price below.</summary>
        static void Ware(Transform row, Sprite icon, int stars, string have, string name, string price, bool can, BtnStyle style, System.Action buy)
        {
            var b = UI.Button(row, null, buy, style);
            UI.Size(b, -1, 150);
            bool forge = style == BtnStyle.Forge;
            var ink = forge ? UI.DarkText : UI.Ink;
            if (icon != null)
            {
                var im = UI.Image(b.transform, stars > 0 && icon.name.StartsWith("temper") == false ? UI.RarityColor(stars) : Color.white, icon, "Icon"); im.preserveAspect = true; im.raycastTarget = false;
                im.rectTransform.anchorMin = new Vector2(0, 1); im.rectTransform.anchorMax = new Vector2(0.42f, 1); im.rectTransform.pivot = new Vector2(0.5f, 1);
                im.rectTransform.offsetMin = new Vector2(12, -78); im.rectTransform.offsetMax = new Vector2(0, -14);
            }
            if (stars > 0)
            {
                var st = UI.Text(b.transform, new string('★', stars), 16, UI.RarityColor(stars), TextAnchor.MiddleCenter);
                st.rectTransform.anchorMin = new Vector2(0.42f, 1); st.rectTransform.anchorMax = new Vector2(1, 1); st.rectTransform.offsetMin = new Vector2(2, -42); st.rectTransform.offsetMax = new Vector2(-10, -16);
                Shrink(st, 11);
            }
            var hv = UI.Text(b.transform, have, 24, forge ? UI.DarkText : UI.Mute, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            hv.rectTransform.anchorMin = new Vector2(icon != null ? 0.42f : 0f, 1); hv.rectTransform.anchorMax = new Vector2(1, 1);
            hv.rectTransform.offsetMin = new Vector2(4, stars > 0 ? -76 : -66); hv.rectTransform.offsetMax = new Vector2(-10, stars > 0 ? -44 : -24);
            Shrink(hv, 15);
            var nm = UI.Text(b.transform, name, 24, ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            nm.rectTransform.anchorMin = new Vector2(0, 0); nm.rectTransform.anchorMax = new Vector2(1, 0); nm.rectTransform.offsetMin = new Vector2(12, 44); nm.rectTransform.offsetMax = new Vector2(-12, 78);
            Shrink(nm, 16);
            var pr = UI.Text(b.transform, price, 25, forge ? UI.DarkText : (Color)new Color32(255, 154, 74, 255), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            pr.rectTransform.anchorMin = new Vector2(0, 0); pr.rectTransform.anchorMax = new Vector2(1, 0); pr.rectTransform.offsetMin = new Vector2(12, 12); pr.rectTransform.offsetMax = new Vector2(-12, 45);
            Shrink(pr, 16);
            b.interactable = can;
            if (!can) b.gameObject.AddComponent<CanvasGroup>().alpha = 0.6f;
        }

        static void Shrink(Text t, int least)
        {
            t.resizeTextForBestFit = true; t.resizeTextMinSize = least; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate; t.raycastTarget = false;
        }

        /// <summary>The Armory's rules, behind the ? beside the tabs (owner, 23 Dec: they used to wrap under the title).</summary>
        static void ShowHelp()
        {
            var m = GameRoot.I.Modal(900);
            GameRoot.ModalTitle(m, "How the Armory works");
            GameRoot.ModalText(m, "<b>Forge</b>: put a duplicate copy into a weapon for +1, up to +" + WeaponData.MaxAscension + ". Each + gives more ATK and HP, and makes its other effects " + Mathf.RoundToInt(WeaponData.AscStep * 100) + "% stronger.\n\n" +
                "<b>Temper</b>: a Temper Stone of the weapon's rarity stands in for a copy.\n\n" +
                "<b>Meld</b>: melt a spare copy into Forge Embers. Spend embers in the Armory shop on Temper Stones and Fang Crystals. Equipped weapons are never melded.\n\n" +
                "<b>Relics</b>: upgrade them to +" + Relics.MaxLevel + " with Forge Embers, reroll a side effect, or salvage spares. New ones come from the Depths, one a day.", 23, UI.Ink);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Got it", GameRoot.I.CloseModal, BtnStyle.Gold), 220, 60);
        }

        void ConfirmMeldAll(int count, int gain)
        {
            var m = GameRoot.I.Modal(860);
            GameRoot.ModalTitle(m, "Meld all extras?");
            var t = UI.Text(m, "Melds " + count + (count == 1 ? " weapon" : " weapons") + " for " + gain + " Forge Embers. Each weapon keeps its best copy and enough copies to reach +" + WeaponData.MaxAscension + "; equipped weapons are never melded. This can't be undone.", 24, UI.Ink, TextAnchor.UpperLeft);
            UI.Size(t, -1, 130);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
            UI.Size(UI.Button(row, "Meld " + count, () =>
            {
                int e = Weapons.MeldAllExtras();
                GameRoot.I.CloseModal();
                AudioManager.I.Sfx("coin");
                GameRoot.I.Toast("+" + e + " Forge Embers");
                Rebuild();
            }, BtnStyle.Forge), 260, 60);
        }

        static string Hex(Color c) { return ColorUtility.ToHtmlStringRGB(c); }

        // ---------- Weapons | Relics ----------

        void Tabs(RectTransform left)
        {
            var row = Widgets.Row(left, 100, 12);
            UI.Size(UI.Button(row, "Weapons", () => { if (!relicTab) return; relicTab = false; Rebuild(); }, relicTab ? BtnStyle.Dark : BtnStyle.Gold, 30), 270, 100);
            UI.Size(UI.Button(row, "Relics  (" + Game.Save.relics.Count + ")", () => { if (relicTab) return; relicTab = true; Rebuild(); }, relicTab ? BtnStyle.Gold : BtnStyle.Dark, 30), 300, 100);
            UI.Size(UI.Button(row, "?", ShowHelp, BtnStyle.Dark, 36), 100, 100);
        }

        // ---------- the Relics tab ----------

        void BuildRelics(SaveData s, GachaConfig cfg)
        {
            var left = UI.Node("Left", root);
            left.anchorMin = new Vector2(0, 0); left.anchorMax = new Vector2(1, 1);
            left.offsetMin = new Vector2(40, 30); left.offsetMax = new Vector2(-900, -30);
            UI.VLayout(left, 12);
            Tabs(left);
            var listBox = UI.Node("List", left);
            UI.Size(listBox, -1, -1, 1, 1);
            var content = UI.Scroll(listBox, 10, 8);
            var list = new List<RelicItem>(s.relics);
            list.Sort((a, b) => a.rarity != b.rarity ? b.rarity.CompareTo(a.rarity) : a.level != b.level ? b.level.CompareTo(a.level) : string.CompareOrdinal(a.name, b.name));
            if (Relics.Item(selectedRelic) == null) selectedRelic = list.Count > 0 ? list[0].uid : null;
            foreach (var r in list)
            {
                bool sel = r.uid == selectedRelic;
                var row = ListRow(content, sel, 132);
                var ic = UI.Image(row.transform, Relics.Tint(r), Relics.Icon(r), "Icon"); ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(108, 108));
                var by = Relics.EquippedBy(r.uid);
                var bc = by != null ? Game.DB.Character(by.id) : null;
                var t = UI.Text(row.transform, HeroDetailScreen.RelicLine(r) + (bc != null ? "\n<size=18><color=#" + Hex(UI.Mute) + ">equipped by " + bc.ShortName + "</color></size>" : ""), 22, UI.Ink, TextAnchor.MiddleLeft);
                UI.Fill(t.rectTransform, 132, 8, 16, 8);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 15; t.resizeTextMaxSize = t.fontSize;
                var uid = r.uid;
                UI.Click(row, () => { selectedRelic = uid; Rebuild(); });
            }

            var right = UI.Node("Right", root);
            right.anchorMin = new Vector2(1, 0); right.anchorMax = new Vector2(1, 1); right.pivot = new Vector2(1, 0.5f);
            right.offsetMin = new Vector2(-860, 30); right.offsetMax = new Vector2(-40, -30 - GameRoot.PillClear);   // clear of the currency pill
            UI.VLayout(right, 14);
            if (list.Count == 0)
                EmptyPanel(right, Game.DB.MenuIcon("shop_armory"), "No relics yet", "Relics give a hero extra strengths. The Depths, the daily dungeon in Events under Towers, gives one a day.", "Open Towers",
                    EventsScreen.OpenTowers, BtnStyle.Gold);
            else RelicDetail(right, cfg);
            BuildEmbers(right, s, cfg);
        }

        void RelicDetail(RectTransform right, GachaConfig cfg)
        {
            var panel = UI.Panel(right);
            UI.Size(panel, -1, DetailH);
            var r = Relics.Item(selectedRelic);
            if (r == null) return;
            var type = Relics.Type(r);
            var glow = UI.Image(panel.transform, new Color(UI.Ember.r, UI.Ember.g, UI.Ember.b, 0.28f), UI.Soft, "Glow");
            UI.Place(glow.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(220, 220));
            var ic = UI.Image(panel.transform, Relics.Tint(r), Relics.Icon(r), "Icon"); ic.preserveAspect = true;
            UI.Place(ic.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(160, 160));
            HeroInfoPopups.TapArea(ic, () => HeroInfoPopups.ShowRelic(r));

            var eff = Relics.Effective(r);
            var sb = new System.Text.StringBuilder();
            sb.Append("<color=#" + Hex(UI.RarityColor(r.rarity)) + ">" + r.rarity + "★</color> <b>" + r.name + "</b> <color=#" + Hex(UI.GoldBright) + ">+" + r.level + " / +" + Relics.MaxLevel + "</color>");
            sb.Append("\n<size=19><color=#" + Hex(UI.Mute) + ">" + Relics.TypeName(type) + " · " + Relics.TypeBlurb(type) + "</color></size>");
            for (int i = 0; i < eff.Count; i++)
                sb.Append("\n" + (i == 0 ? "<b>Main · " : "<size=21>") + ModInfo.Text(eff[i].kind, eff[i].value) + (i == 0 ? "</b>" : "</size>"));
            var info = UI.Text(panel.transform, sb.ToString(), 29, UI.Ink, TextAnchor.UpperLeft);
            UI.Fill(info.rectTransform, 210, 22, 26, 140);
            info.resizeTextForBestFit = true; info.resizeTextMinSize = 15; info.resizeTextMaxSize = info.fontSize;
            HeroInfoPopups.TapArea(info, () => HeroInfoPopups.ShowRelic(r));

            var row = UI.Node("Buttons", panel.transform);
            UI.Place(row, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(780, 110));
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 14; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            bool maxed = r.level >= Relics.MaxLevel;
            int up = Relics.UpgradeCost(r);
            var upgrade = UI.Button(row, maxed ? "Fully upgraded\n<size=18>+" + Relics.MaxLevel + "</size>" : "Upgrade to +" + (r.level + 1) + "\n<size=18>" + up + " Forge Embers" + (r.level % 2 == 0 ? " · adds a side effect" : "") + "</size>", () =>
            {
                if (Relics.Upgrade(r)) { AudioManager.I.Sfx("upgrade"); GameRoot.I.Toast(r.name + " upgraded to +" + r.level); Rebuild(); }
            }, BtnStyle.Forge, 22);
            upgrade.interactable = !maxed && Game.Save.forgeEmbers >= up;

            var reroll = UI.Button(row, "Reroll a side effect\n<size=18>" + Relics.RerollCost(r) + " Forge Embers</size>", () => PickReroll(r), BtnStyle.Dark, 22);
            reroll.interactable = r.mods.Count > 1 && Game.Save.forgeEmbers >= Relics.RerollCost(r);

            bool worn = Relics.EquippedBy(r.uid) != null;
            var melt = UI.Button(row, worn ? "Equipped\n<size=18>unequip to salvage</size>" : "Salvage\n<size=18>+" + Relics.SalvageValue(r) + " Forge Embers</size>", () => ConfirmSalvage(r), BtnStyle.Dark, 22);
            melt.interactable = !worn;
            foreach (var b in new[] { upgrade, reroll, melt }) SummonScreen.Fit(b);
        }

        void PickReroll(RelicItem r)
        {
            var m = GameRoot.I.Modal(860);
            GameRoot.ModalTitle(m, "Reroll which side effect?");
            GameRoot.ModalText(m, "It becomes a new random effect. Costs " + Relics.RerollCost(r) + " Forge Embers; each reroll on this relic costs more. The main effect stays.", 22, UI.Mute);
            var eff = Relics.Effective(r);
            for (int i = 1; i < eff.Count; i++)
            {
                int idx = i;
                var b = UI.Button(m, ModInfo.Text(eff[i].kind, eff[i].value), () =>
                {
                    GameRoot.I.CloseModal();
                    var old = ModInfo.Text(eff[idx].kind, eff[idx].value);
                    if (Relics.Reroll(r, idx)) { AudioManager.I.Sfx("upgrade"); var e2 = Relics.Effective(r); GameRoot.I.Toast(old + "  →  " + ModInfo.Text(e2[idx].kind, e2[idx].value)); Rebuild(); }
                }, BtnStyle.Dark, 28);
                UI.Size(b, -1, 100);
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
        }

        void ConfirmSalvage(RelicItem r)
        {
            var m = GameRoot.I.Modal(860);
            GameRoot.ModalTitle(m, "Salvage " + r.name + "?");
            var t = UI.Text(m, "It melts into " + Relics.SalvageValue(r) + " Forge Embers. This can't be undone.", 24, UI.Ink);
            UI.Size(t, -1, 80);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 60);
            UI.Size(UI.Button(row, "Salvage", () =>
            {
                int e = Relics.Salvage(r);
                GameRoot.I.CloseModal();
                if (e > 0) { AudioManager.I.Sfx("coin"); GameRoot.I.Toast("+" + e + " Forge Embers"); selectedRelic = null; }
                Rebuild();
            }, BtnStyle.Forge), 220, 60);
        }
    }
}
