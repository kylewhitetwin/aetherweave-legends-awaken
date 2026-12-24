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
            // owner, 23 Dec (Armory overhaul): one short line here, the full rules behind the ? beside the tabs
            Widgets.Header(left, "Armory", "Forge, temper and meld your weapons.");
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
            if (ids.Count == 0)
            {
                var e = UI.Text(content, "No weapons yet. Summon some on the Fangforge banner.", 24, UI.Mute);
                UI.Size(e, -1, 60);
            }
            if (selectedId == null || !ids.Contains(selectedId)) selectedId = ids.Count > 0 ? ids[0] : null;
            foreach (var id in ids) WeaponRow(content, id);
            UI.AddScrollBar(content);

            // ---------- right: the selected weapon, then the embers and the shop ----------
            var right = UI.Node("Right", root);
            right.anchorMin = new Vector2(1, 0); right.anchorMax = new Vector2(1, 1); right.pivot = new Vector2(1, 0.5f);
            right.offsetMin = new Vector2(-860, 30); right.offsetMax = new Vector2(-40, -30 - GameRoot.PillClear);   // clear of the currency pill (Layout Beta)
            UI.VLayout(right, 14);
            BuildDetail(right);
            BuildEmbers(right, s, cfg);
        }

        /// <summary>
        /// One weapon in the list (owner, 23 Dec): the thin trim, not the carved border, so many fit; icon on a glow in its
        /// rarity colour, the name with its stars, the forge level as five pips, copies, who has it equipped, and the class
        /// symbol or signature hero on the right. The open weapon glows gold.
        /// </summary>
        void WeaponRow(RectTransform content, string id)
        {
            var d = Game.DB.Weapon(id);
            var best = Weapons.Best(id);
            int copies = Weapons.Copies(id).Count;
            bool sel = id == selectedId;
            var rc = UI.RarityColor(d.rarity);
            const float rowH = 96f;
            var row = UI.Panel(content, sel ? UI.Panel2 : UI.PanelColor, false);
            UI.Size(row, -1, rowH);
            UI.Trim(row, sel ? UI.GoldBright : UI.Sandstone, true);
            if (sel)
            {
                var halo = UI.Image(row.transform, new Color(1f, 0.8f, 0.35f, 0.16f), UI.Soft, "Selected");
                UI.Fill(halo.rectTransform, -10, -10, -10, -10); halo.raycastTarget = false;
                halo.transform.SetAsFirstSibling();
                var bar = UI.Image(row.transform, UI.GoldBright, UI.Pill, "Mark");
                UI.Place(bar.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(5, 0), new Vector2(6, rowH - 26));
            }
            var gl = UI.Image(row.transform, new Color(rc.r, rc.g, rc.b, 0.32f), UI.Soft, "Glow");
            UI.Place(gl.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(60, 0), new Vector2(120, 120)); gl.raycastTarget = false;
            var ic = UI.Image(row.transform, Color.white, d.icon, "Icon"); ic.preserveAspect = true; ic.raycastTarget = false;
            UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(80, 80));
            float rightPad = HeroDetailScreen.WielderMark(row.transform, d, 76f, 12f, false) + 10f;

            var nm = UI.Text(row.transform, d.displayName, 25, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            nm.rectTransform.anchorMin = new Vector2(0, 0.5f); nm.rectTransform.anchorMax = new Vector2(1, 1);
            nm.rectTransform.offsetMin = new Vector2(116, 0); nm.rectTransform.offsetMax = new Vector2(-(rightPad + 130), -10);
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 16; nm.resizeTextMaxSize = 25;
            var stars = AscensionUI.Stars(row.transform, d.rarity, 0, 20);
            foreach (var g in stars.GetComponentsInChildren<Image>()) g.color = rc;
            UI.Place(stars, new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-rightPad, -rowH * 0.27f), new Vector2(d.rarity * 21, 20));
            Widgets.OutlineStars(stars);

            // the forge level as pips, then copies and who wears it
            var low = UI.Node("Line2", row.transform);
            low.anchorMin = new Vector2(0, 0); low.anchorMax = new Vector2(1, 0.5f);
            low.offsetMin = new Vector2(116, 10); low.offsetMax = new Vector2(-rightPad, 0);
            UI.HLayout(low, 10, 0, TextAnchor.MiddleLeft);
            var pips = UI.Node("Pips", low); UI.HLayout(pips, 4, 0, TextAnchor.MiddleLeft); UI.Size(pips, WeaponData.MaxAscension * 15, 22);
            for (int i = 0; i < WeaponData.MaxAscension; i++)
            {
                var pip = UI.Image(pips, i < best.asc ? UI.GoldBright : new Color(0.3f, 0.25f, 0.2f, 1f), UI.Diamond, "Pip");
                UI.Size(pip, 12, 12);
            }
            var info = UI.Text(low, "+" + best.asc + "   ·   " + copies + (copies == 1 ? " copy" : " copies"), 19, UI.Mute, TextAnchor.MiddleLeft);
            UI.Size(info, 150, 28);
            var by = Weapons.EquippedBy(best.uid);
            var byc = by != null ? Game.DB.Character(by.id) : null;
            if (byc != null) UI.Tag(low, "Equipped by " + byc.ShortName, UI.JadeBright);
            else if (d.IsSignature) UI.Tag(low, "Signature · " + d.signatureOwner.ShortName, new Color32(255, 155, 224, 255));
            var wid = id;
            UI.Click(row, () => { selectedId = wid; Rebuild(); });
        }

        void BuildDetail(RectTransform right)
        {
            var panel = UI.Panel(right);
            UI.Size(panel, -1, 470);
            if (selectedId == null) return;
            var d = Game.DB.Weapon(selectedId);
            var best = Weapons.Best(selectedId);
            var spare = Weapons.Spare(selectedId, best);
            bool maxed = best.asc >= WeaponData.MaxAscension;
            var rc = UI.RarityColor(d.rarity);
            int curAsc = best.asc;

            // the weapon, big, on a glow in its rarity colour
            var glow = UI.Image(panel.transform, new Color(rc.r, rc.g, rc.b, 0.4f), UI.Soft, "Glow");
            UI.Place(glow.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(170, -160), new Vector2(330, 330));
            var ic = UI.Image(panel.transform, Color.white, d.icon, "Icon"); ic.preserveAspect = true;
            UI.Place(ic.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(170, -160), new Vector2(250, 250));
            HeroInfoPopups.TapArea(ic, () => HeroInfoPopups.ShowWeaponEffects(d, curAsc));

            var col = UI.Node("Info", panel.transform);
            col.anchorMin = new Vector2(0, 0); col.anchorMax = new Vector2(1, 1);
            col.offsetMin = new Vector2(330, 150); col.offsetMax = new Vector2(-34, -30);
            UI.VLayout(col, 6, 0, TextAnchor.UpperLeft);
            var nm = UI.Text(col, d.displayName + "  <color=#ffc54a>+" + best.asc + "</color>", 30, UI.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(nm, -1, 40); nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 20; nm.resizeTextMaxSize = 30;
            var by = Weapons.EquippedBy(best.uid);
            var byc = by != null ? Game.DB.Character(by.id) : null;
            string who = "<color=#" + Hex(rc) + ">" + new string('★', d.rarity) + "</color>   " +
                (d.IsSignature ? "<color=#ff9be0>Signature · " + d.signatureOwner.ShortName + " only</color>" : "<color=#9fd8ff>" + d.WielderText + "</color>") +
                (byc != null ? "   <color=#" + Hex(UI.JadeBright) + ">Equipped by " + byc.ShortName + "</color>" : "");
            var wl = UI.Text(col, who, 20, UI.Ink, TextAnchor.MiddleLeft); UI.Size(wl, -1, 28);

            // the stats, one per line, with what the next forge makes them
            var stats = UI.Node("Stats", col); UI.VLayout(stats, 2, 0, TextAnchor.UpperLeft);
            System.Func<string, string, string> nx = (now, next) => now + (maxed ? "" : "   <size=18><color=#35c48d>→ " + next + "</color></size>");
            var atk = UI.Text(stats, nx("<color=#e3b341><b>ATK +" + d.Atk(best.asc) + "</b></color>", "+" + d.Atk(best.asc + 1)), 22, UI.Ink, TextAnchor.MiddleLeft);
            UI.Size(atk, -1, 28);
            foreach (var m in d.mods)
            {
                var st = UI.Text(stats, nx(ModInfo.Text(m.kind, m.value * d.Scale(best.asc)), ModInfo.Text(m.kind, m.value * d.Scale(best.asc + 1))), 21, UI.Ink, TextAnchor.MiddleLeft);
                UI.Size(st, -1, 27);
            }
            UI.Size(stats, -1, 30 + 29 * d.mods.Count);
            HeroInfoPopups.TapArea(stats.gameObject.AddComponent<Image>(), () => HeroInfoPopups.ShowWeaponEffects(d, curAsc));
            stats.GetComponent<Image>().color = new Color(0, 0, 0, 0.004f);
            string about = !string.IsNullOrEmpty(d.description) ? d.description : !string.IsNullOrEmpty(d.bestFor) ? "Best for " + d.bestFor + "." : "";
            if (maxed) about = "<color=#" + Hex(UI.Gold) + "><b>Fully forged.</b></color>  " + about;
            else if (d.rarity == 3) about += (about.Length > 0 ? "  " : "") + "3-star weapons max out at +" + WeaponData.MaxAscension + " and stay 3-star.";
            if (about.Length > 0)
            {
                var ab = UI.Text(col, about, 19, UI.Mute, TextAnchor.UpperLeft, true, FontStyle.Italic);
                UI.Size(ab, -1, 60, -1, 1); ab.resizeTextForBestFit = true; ab.resizeTextMinSize = 14; ab.resizeTextMaxSize = 19;
            }

            // three short buttons, each with the reason it can't be used underneath
            var row = UI.Node("Buttons", panel.transform);
            UI.Place(row, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(770, 100));
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 16; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            int spares = Weapons.Copies(selectedId).Count - 1;
            var forge = UI.Button(row, "Forge\n<size=18>" + (maxed ? "fully forged" : spare != null ? "uses 1 of " + spares + " spare" : "need a spare copy") + "</size>", () =>
            {
                if (Weapons.Forge(best, spare)) { AudioManager.I.Sfx("upgrade"); GameRoot.I.Toast(d.displayName + " forged to +" + best.asc); Rebuild(); }
            }, BtnStyle.Forge, 26);
            forge.interactable = spare != null && !maxed;
            int stones = Weapons.Temper(d.rarity);
            var temper = UI.Button(row, "Temper\n<size=18>" + (maxed ? "fully forged" : stones > 0 ? "uses 1 of " + stones + " stones" : "no " + d.rarity + "-star stones") + "</size>", () =>
            {
                if (Weapons.ForgeWithStone(best)) { AudioManager.I.Sfx("upgrade"); GameRoot.I.Toast(d.displayName + " forged to +" + best.asc); Rebuild(); }
            }, BtnStyle.Dark, 26);
            temper.interactable = stones > 0 && !maxed;
            var meld = UI.Button(row, "Meld\n<size=18>" + (spare != null ? "+" + Weapons.MeldValue(spare) + " Forge Embers" : "need a spare copy") + "</size>", () =>
            {
                int e = Weapons.Meld(spare);
                if (e > 0) { AudioManager.I.Sfx("coin"); GameRoot.I.Toast("+" + e + " Forge Embers"); Rebuild(); }
            }, BtnStyle.Dark, 26);
            meld.interactable = spare != null;
            foreach (var b in new[] { forge, temper, meld }) SummonScreen.Fit(b);
        }

        void BuildEmbers(RectTransform right, SaveData s, GachaConfig cfg)
        {
            var panel = UI.Panel(right);
            UI.Size(panel, -1, -1, -1, 1);
            UI.VLayout(panel, 10, 26);
            var head = UI.Text(panel.transform, "<b>Forge Embers  " + s.forgeEmbers + "</b>   <size=20><color=#" + Hex(UI.Mute) + ">Temper Stones: 3-star " + s.temper3 + " · 4-star " + s.temper4 + " · 5-star " + s.temper5 + "</color></size>", 28, UI.Ember, TextAnchor.MiddleLeft);
            UI.Size(head, -1, 44);

            // owner, 23 Dec: Meld all shows only when there is something to meld
            var extras = Weapons.Extras();
            int gain = 0; foreach (var w in extras) gain += Weapons.MeldValue(w);
            if (extras.Count > 0)
            {
                var all = UI.Button(panel.transform, "Meld all extras  <size=20>(" + extras.Count + " weapons · +" + gain + " embers)</size>", () => ConfirmMeldAll(extras.Count, gain), BtnStyle.Forge, 24);
                UI.Size(all, -1, 66);
                var note = UI.Text(panel.transform, "Extras are copies beyond what each weapon still needs to reach +" + WeaponData.MaxAscension + ".", 19, UI.Mute, TextAnchor.UpperLeft);
                UI.Size(note, -1, 28);
            }

            var shopHead = UI.Text(panel.transform, "Armory shop", 26, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(shopHead, -1, 38);
            var grid = UI.Node("Shop", panel.transform);
            UI.Size(grid, -1, 172);
            var gl = UI.Grid(grid, new Vector2(384, 80), new Vector2(14, 12));
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 2;
            for (int r = 3; r <= 5; r++)
            {
                int rarity = r;
                var b = UI.Button(grid, "Temper Stone  " + new string('★', rarity) + "\n<size=19><color=#ff9a4a>" + cfg.TemperCost(rarity) + " embers</color></size>", () =>
                {
                    if (Weapons.BuyTemper(rarity)) { AudioManager.I.Sfx("coin"); Rebuild(); }
                }, BtnStyle.Dark, 21);
                UI.IconLabel(b, UI.Diamond, 40, UI.RarityColor(rarity));
                b.interactable = s.forgeEmbers >= cfg.TemperCost(rarity);
            }
            var fang = UI.Button(grid, "Fang Crystal\n<size=19><color=#ff9a4a>" + cfg.fangCrystalEmbers + " embers</color></size>", () =>
            {
                if (Weapons.BuyFangCrystal()) { AudioManager.I.Sfx("coin"); Rebuild(); }
            }, BtnStyle.Dark, 21);
            UI.IconLabel(fang, Game.DB.fangIcon, 44);
            fang.interactable = s.forgeEmbers >= cfg.fangCrystalEmbers;
        }

        /// <summary>The Armory's rules, behind the ? beside the tabs (owner, 23 Dec: they used to wrap under the title).</summary>
        static void ShowHelp()
        {
            var m = GameRoot.I.Modal(900);
            GameRoot.ModalTitle(m, "How the Armory works");
            GameRoot.ModalText(m, "<b>Forge</b>: put a duplicate copy into a weapon for +1, up to +" + WeaponData.MaxAscension + ". Each + makes its stats " + Mathf.RoundToInt(WeaponData.AscStep * 100) + "% stronger.\n\n" +
                "<b>Temper</b>: a Temper Stone of the weapon's rarity stands in for a copy.\n\n" +
                "<b>Meld</b>: melt a spare copy into Forge Embers. Spend embers in the Armory shop on Temper Stones and Fang Crystals. Equipped weapons are never melded.\n\n" +
                "<b>Relics</b>: upgrade them with Forge Embers, reroll a side effect, or salvage spares.", 23, UI.Ink);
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
            var row = Widgets.Row(left, 60, 12);
            UI.Size(UI.Button(row, "Weapons", () => { if (!relicTab) return; relicTab = false; Rebuild(); }, relicTab ? BtnStyle.Dark : BtnStyle.Gold, 24), 220, 56);
            UI.Size(UI.Button(row, "Relics  (" + Game.Save.relics.Count + ")", () => { if (relicTab) return; relicTab = true; Rebuild(); }, relicTab ? BtnStyle.Gold : BtnStyle.Dark, 24), 240, 56);
            UI.Size(UI.Button(row, "?", ShowHelp, BtnStyle.Dark, 26), 56, 56);
        }

        // ---------- the Relics tab ----------

        void BuildRelics(SaveData s, GachaConfig cfg)
        {
            var left = UI.Node("Left", root);
            left.anchorMin = new Vector2(0, 0); left.anchorMax = new Vector2(1, 1);
            left.offsetMin = new Vector2(40, 30); left.offsetMax = new Vector2(-900, -30);
            UI.VLayout(left, 12);
            Widgets.Header(left, "Armory", "Upgrade relics to +" + Relics.MaxLevel + " with Forge Embers, reroll a side effect, or melt spares into embers. New relics come from the daily dungeon.");
            Tabs(left);
            var listBox = UI.Node("List", left);
            UI.Size(listBox, -1, -1, 1, 1);
            var content = UI.Scroll(listBox, 10, 8);
            var list = new List<RelicItem>(s.relics);
            list.Sort((a, b) => a.rarity != b.rarity ? b.rarity.CompareTo(a.rarity) : a.level != b.level ? b.level.CompareTo(a.level) : string.CompareOrdinal(a.name, b.name));
            if (list.Count == 0)
            {
                var e = UI.Text(content, "No relics yet. Run the daily dungeon in Events: it gives one a day.", 24, UI.Mute);
                UI.Size(e, -1, 60);
            }
            if (Relics.Item(selectedRelic) == null) selectedRelic = list.Count > 0 ? list[0].uid : null;
            foreach (var r in list)
            {
                bool sel = r.uid == selectedRelic;
                var row = UI.Panel(content, sel ? UI.Panel2 : UI.PanelColor);
                UI.Size(row, -1, 132);
                UI.Outline(row, sel ? UI.Gold : UI.RarityColor(r.rarity), sel ? 3 : 2);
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
            right.offsetMin = new Vector2(-860, 30); right.offsetMax = new Vector2(-40, -30 - GameRoot.PillClear);   // clear of the currency pill (Layout Beta)
            UI.VLayout(right, 14);
            RelicDetail(right, cfg);
            BuildEmbers(right, s, cfg);
        }

        void RelicDetail(RectTransform right, GachaConfig cfg)
        {
            var panel = UI.Panel(right);
            UI.Size(panel, -1, 470);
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
            var info = UI.Text(panel.transform, sb.ToString(), 23, UI.Ink, TextAnchor.UpperLeft);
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
                }, BtnStyle.Dark, 24);
                UI.Size(b, -1, 64);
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
