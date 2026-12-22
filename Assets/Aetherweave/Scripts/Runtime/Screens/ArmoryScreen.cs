using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The Armory (Home menu): forge duplicate weapons into one (+1 a copy, up to +5), use Temper Stones as stand-in
    /// duplicates, and meld extra copies into Forge Embers for the Armory shop. A 3-star stays 3-star at +5.
    /// Logic lives in <see cref="Weapons"/> (Progression.cs).
    /// </summary>
    public class ArmoryScreen : GameScreen
    {
        static string selectedId;

        public override void Build()
        {
            // the armory's own forge hall; dimmed a little so the panels read, but the fire still glows
            var forge = Resources.Load<Sprite>("Backdrops/armory");
            UI.Cover(root, forge != null ? forge : Game.DB.keyArt, forge != null ? new Color(0.62f, 0.58f, 0.55f, 1f) : new Color(0.34f, 0.281f, 0.237f, 1f));
            var s = Game.Save;
            var cfg = Game.DB.gacha;

            // ---------- left: one row per weapon you own ----------
            var left = UI.Node("Left", root);
            left.anchorMin = new Vector2(0, 0); left.anchorMax = new Vector2(1, 1);
            left.offsetMin = new Vector2(40, 30); left.offsetMax = new Vector2(-900, -30);
            UI.VLayout(left, 12);
            Widgets.Header(left, "Armory", "Forge duplicate weapons into one (+1 a copy, up to +" + WeaponData.MaxAscension + "). Meld the extras into Forge Embers for Temper Stones and Fang Crystals. Equipped weapons are never melded.");
            var listBox = UI.Node("List", left);
            UI.Size(listBox, -1, -1, 1, 1);
            var content = UI.Scroll(listBox, 10, 8);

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
            foreach (var id in ids)
            {
                var d = Game.DB.Weapon(id);
                var best = Weapons.Best(id);
                int copies = Weapons.Copies(id).Count;
                bool sel = id == selectedId;
                var row = UI.Panel(content, sel ? UI.Panel2 : UI.PanelColor);
                UI.Size(row, -1, 132);
                UI.Outline(row, sel ? UI.Gold : UI.RarityColor(d.rarity), sel ? 3 : 2);
                var ic = UI.Image(row.transform, Color.white, d.icon, "Icon"); ic.preserveAspect = true;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(108, 108));
                float rightPad = HeroDetailScreen.WielderMark(row.transform, d, 124f);
                var t = UI.Text(row.transform, "<b>" + d.displayName + "</b>  <color=#" + Hex(UI.RarityColor(d.rarity)) + ">" + d.rarity + "-star</color>\n" +
                    "<size=22>+" + best.asc + " / +" + WeaponData.MaxAscension + "   ·   " + copies + (copies == 1 ? " copy" : " copies") + (Weapons.EquippedBy(best.uid) != null ? "   ·   equipped" : "") + "</size>", 26, UI.Ink, TextAnchor.MiddleLeft);
                UI.Fill(t.rectTransform, 132, 8, rightPad, 8);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = t.fontSize;
                var wid = id;
                UI.Click(row, () => { selectedId = wid; Rebuild(); });
            }

            // ---------- right: the selected weapon, then the embers and the shop ----------
            var right = UI.Node("Right", root);
            right.anchorMin = new Vector2(1, 0); right.anchorMax = new Vector2(1, 1); right.pivot = new Vector2(1, 0.5f);
            right.offsetMin = new Vector2(-860, 30); right.offsetMax = new Vector2(-40, -30);
            UI.VLayout(right, 14);
            BuildDetail(right);
            BuildEmbers(right, s, cfg);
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

            var glow = UI.Image(panel.transform, new Color(UI.Ember.r, UI.Ember.g, UI.Ember.b, 0.28f), UI.Soft, "Glow");
            UI.Place(glow.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(260, 260));
            var ic = UI.Image(panel.transform, Color.white, d.icon, "Icon"); ic.preserveAspect = true;
            UI.Place(ic.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(200, 200));
            var info = UI.Text(panel.transform, HeroDetailScreen.WeaponLine(d, best.asc) +
                (maxed ? "\n<color=#" + Hex(UI.Gold) + "><b>Fully forged.</b></color>" : "\n<size=20><color=#" + Hex(UI.Mute) + ">Next forge: +" + (best.asc + 1) + "</color></size>") +
                (d.rarity == 3 ? "\n<size=19><color=#" + Hex(UI.Mute) + ">3-star weapons max out at +" + WeaponData.MaxAscension + " and stay 3-star.</color></size>" : ""), 24, UI.Ink, TextAnchor.UpperLeft);
            UI.Fill(info.rectTransform, 250, 26, 26, 150);
            info.resizeTextForBestFit = true; info.resizeTextMinSize = 15; info.resizeTextMaxSize = info.fontSize;
            int curAsc = best.asc;
            HeroInfoPopups.TapArea(info, () => HeroInfoPopups.ShowWeaponEffects(d, curAsc)); // tap: what each effect does
            HeroInfoPopups.TapArea(ic, () => HeroInfoPopups.ShowWeaponEffects(d, curAsc));

            var row = UI.Node("Buttons", panel.transform);
            UI.Place(row, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(780, 110));
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 14; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            var forge = UI.Button(row, "Forge with a copy\n<size=18>" + (spare != null ? "uses 1 of " + (Weapons.Copies(selectedId).Count - 1) + " spare" : "no spare copy") + "</size>", () =>
            {
                if (Weapons.Forge(best, spare)) { AudioManager.I.Sfx("upgrade"); GameRoot.I.Toast(d.displayName + " forged to +" + best.asc); Rebuild(); }
            }, BtnStyle.Forge, 22);
            forge.interactable = spare != null && !maxed;

            int stones = Weapons.Temper(d.rarity);
            var temper = UI.Button(row, "Use Temper Stone\n<size=18>" + d.rarity + "-star · you have " + stones + "</size>", () =>
            {
                if (Weapons.ForgeWithStone(best)) { AudioManager.I.Sfx("upgrade"); GameRoot.I.Toast(d.displayName + " forged to +" + best.asc); Rebuild(); }
            }, BtnStyle.Dark, 22);
            temper.interactable = stones > 0 && !maxed;

            var meld = UI.Button(row, "Meld a spare copy\n<size=18>" + (spare != null ? "+" + Weapons.MeldValue(spare) + " Forge Embers" : "no spare copy") + "</size>", () =>
            {
                int e = Weapons.Meld(spare);
                if (e > 0) { AudioManager.I.Sfx("coin"); GameRoot.I.Toast("+" + e + " Forge Embers"); Rebuild(); }
            }, BtnStyle.Dark, 22);
            meld.interactable = spare != null;
            foreach (var b in new[] { forge, temper, meld }) SummonScreen.Fit(b);
        }

        void BuildEmbers(RectTransform right, SaveData s, GachaConfig cfg)
        {
            var panel = UI.Panel(right);
            UI.Size(panel, -1, -1, -1, 1);
            UI.VLayout(panel, 10, 22);
            var head = UI.Text(panel.transform, "<b>Forge Embers  " + s.forgeEmbers + "</b>   <size=20><color=#" + Hex(UI.Mute) + ">Temper Stones: 3-star " + s.temper3 + " · 4-star " + s.temper4 + " · 5-star " + s.temper5 + "</color></size>", 28, UI.Ember, TextAnchor.MiddleLeft);
            UI.Size(head, -1, 44);

            var extras = Weapons.Extras();
            int gain = 0; foreach (var w in extras) gain += Weapons.MeldValue(w);
            var all = UI.Button(panel.transform, extras.Count > 0 ? "Meld all extras  <size=20>(" + extras.Count + " weapons · +" + gain + " embers)</size>" : "No extras to meld", () =>
            {
                ConfirmMeldAll(extras.Count, gain);
            }, BtnStyle.Forge, 24);
            UI.Size(all, -1, 70);
            all.interactable = extras.Count > 0;
            var note = UI.Text(panel.transform, "Extras are copies beyond what each weapon still needs to reach +" + WeaponData.MaxAscension + ". Each + a copy carries melds as another copy.", 19, UI.Mute, TextAnchor.UpperLeft);
            UI.Size(note, -1, 52);

            var shopHead = UI.Text(panel.transform, "Armory shop", 26, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(shopHead, -1, 38);
            var grid = UI.Node("Shop", panel.transform);
            UI.Size(grid, -1, 160);
            var gl = UI.Grid(grid, new Vector2(390, 74), new Vector2(14, 12));
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 2;
            for (int r = 3; r <= 5; r++)
            {
                int rarity = r;
                var b = UI.Button(grid, "Temper Stone, " + rarity + "-star\n<size=18>" + cfg.TemperCost(rarity) + " embers</size>", () =>
                {
                    if (Weapons.BuyTemper(rarity)) { AudioManager.I.Sfx("coin"); Rebuild(); }
                }, BtnStyle.Dark, 21);
                b.interactable = s.forgeEmbers >= cfg.TemperCost(rarity);
            }
            var fang = UI.Button(grid, "Fang Crystal\n<size=18>" + cfg.fangCrystalEmbers + " embers</size>", () =>
            {
                if (Weapons.BuyFangCrystal()) { AudioManager.I.Sfx("coin"); Rebuild(); }
            }, BtnStyle.Dark, 21);
            fang.interactable = s.forgeEmbers >= cfg.fangCrystalEmbers;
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
    }
}
