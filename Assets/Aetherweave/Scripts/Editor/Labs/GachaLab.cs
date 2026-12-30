using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>Edit summon rates, pity and banners; see the odds curve; simulate thousands of pulls.</summary>
    public class GachaLab : EditorWindow
    {
        GameDatabase db;
        SerializedObject so;
        Vector2 scroll;
        int tab, simBanner, simPulls = 100000;
        GachaSimulation sim;
        string simBannerName;

        [MenuItem("Aetherweave/Labs/Gacha Lab", false, 3)]
        public static void Open() { GetWindow<GachaLab>("Gacha Lab").minSize = new Vector2(760, 600); }

        void OnGUI()
        {
            if (!LabUtil.RequireDB(out db)) return;
            var cfg = db.gacha;
            if (cfg == null) { EditorGUILayout.HelpBox("The Game Database has no Gacha Config.", MessageType.Error); return; }
            if (so == null || so.targetObject != cfg) so = new SerializedObject(cfg);
            tab = GUILayout.Toolbar(tab, new[] { "Rates & Pity", "Banners", "Hero Pool", "Simulator", "Ascension", "Weapon Banners", "Weapons", "Featured Banner" }, GUILayout.Height(26));
            scroll = EditorGUILayout.BeginScrollView(scroll);
            so.Update();
            switch (tab)
            {
                case 0: RatesGUI(cfg); break;
                case 1: BannersGUI(cfg); break;
                case 2: PoolGUI(); break;
                case 3: SimGUI(cfg); break;
                case 4: AscensionGUI(cfg); break;
                case 5: WeaponBannerGUI(cfg); break;
                case 6: WeaponsGUI(); break;
                case 7: BannerLab.GUI(db, cfg); break;
            }
            if (so.ApplyModifiedProperties()) LabUtil.Dirty(cfg);
            EditorGUILayout.EndScrollView();
        }

        void RatesGUI(GachaConfig cfg)
        {
            foreach (var n in new[] { "costPerPull", "multiPullCount", "baseRate5", "softPityStart", "softPityStep", "hardPity", "rate4", "pity4", "overflowGoldPerStar" })
                EditorGUILayout.PropertyField(so.FindProperty(n));
            Validate(cfg);
            LabUtil.Header("5-star chance on each pull since the last 5-star");
            var r = GUILayoutUtility.GetRect(position.width - 40, 160);
            EditorGUI.DrawRect(r, new Color(0.08f, 0.05f, 0.12f));
            int max = Mathf.Max(10, cfg.hardPity);
            float survive = 1f, expected = 0f;
            for (int n = 1; n <= max; n++)
            {
                float p = cfg.Rate5At(n);
                float h = p * (r.height - 10);
                float w = r.width / max;
                EditorGUI.DrawRect(new Rect(r.x + (n - 1) * w, r.yMax - h, Mathf.Max(1, w - 1), h), n > cfg.softPityStart ? new Color(1f, 0.75f, 0.3f) : new Color(0.55f, 0.45f, 0.95f));
                expected += n * survive * p;
                survive *= 1 - p;
            }
            float avg = expected;
            EditorGUILayout.LabelField("Base " + (cfg.baseRate5 * 100).ToString("0.0#") + "%   ·   soft pity from pull " + (cfg.softPityStart + 1) + " (+" + (cfg.softPityStep * 100).ToString("0.#") + "% each)   ·   certain at " + cfg.hardPity);
            EditorGUILayout.LabelField("Average pulls per 5-star: <b>" + avg.ToString("0.0") + "</b>   ·   about <b>" + (avg * cfg.costPerPull).ToString("N0") + "</b> gems", LabUtil.Wrap);
            EditorGUILayout.LabelField("Effective 5-star rate including pity: <b>" + (100f / Mathf.Max(1, avg)).ToString("0.00") + "%</b>", LabUtil.Wrap);
            if (GUILayout.Button("Reset rates to defaults", GUILayout.Width(200)) && EditorUtility.DisplayDialog("Reset rates", "Restore default rates and pity? Banners are kept.", "Reset", "Cancel"))
            {
                Undo.RecordObject(cfg, "Reset rates");
                var banners = cfg.banners;
                var fresh = CreateInstance<GachaConfig>();
                EditorUtility.CopySerialized(fresh, cfg);
                DestroyImmediate(fresh);
                cfg.banners = banners;
                LabUtil.Dirty(cfg);
                so = new SerializedObject(cfg);
            }
        }

        void AscensionGUI(GachaConfig cfg)
        {
            EditorGUILayout.HelpBox("Every rank costs Rank Cost Totems and every duplicate gives Dup Totems of the hero's own (one rank each by default); Gold, Silver and Bronze Totems work for any hero of that rarity. 3-star heroes stop at +9, 4-star at +12, 5-star at +15. Stars turn gold → red → purple → rainbow, one star per rank; a +15 five-star gets the rainbow border.", MessageType.None);
            foreach (var n in new[] { "rankCost", "dupTotems" })
                EditorGUILayout.PropertyField(so.FindProperty(n), true);
            var bso = new SerializedObject(db.battle);
            bso.Update();
            EditorGUILayout.PropertyField(bso.FindProperty("awakeningBonus"));
            if (bso.ApplyModifiedProperties()) LabUtil.Dirty(db.battle);
            LabUtil.Header("Totals");
            foreach (var r in new[] { 3, 4, 5 })
            {
                int total = 0, max = BattleConfig.RanksIn(r, r);
                for (int i = 0; i < max; i++) total += Mathf.Max(0, cfg.AscCost(r, r, i));
                EditorGUILayout.LabelField(r + "-star: +" + max + " needs " + total + " Totems (about " + Mathf.CeilToInt(total / (float)Mathf.Max(1, cfg.DupTotems(r))) + " duplicates) for +" + (db.battle.AscensionBonus(r, r, max) * 100).ToString("0.#") + "% stats; a full climb to 5 stars gives +" + (db.battle.AscensionBonus(r, 5, 15) * 100).ToString("0.#") + "%");
            }
            LabUtil.Header("Summon rebate (Moonglints)");
            foreach (var n in new[] { "rebate3", "rebate4", "rebate5", "moonglintsPerTicket", "moonglintsPerFang" })
                EditorGUILayout.PropertyField(so.FindProperty(n));
        }

        void WeaponBannerGUI(GachaConfig cfg)
        {
            EditorGUILayout.HelpBox("Weapon banners use Fang Crystals and share one pity. The standard Fangforge has no featured 5-star; each featured hero gets a limited signature banner with his dates (start and end, yyyy-MM-dd). Rates are higher than the hero banners. Content updates rebuild this list from the content file: edit it in the Banner Lab tab to keep changes.", MessageType.None);
            EditorGUILayout.PropertyField(so.FindProperty("weaponBanners"), true);
            foreach (var b in cfg.weaponBanners) if (b != null) EditorGUILayout.LabelField("  " + b.name, GachaConfig.Ended(b) ? "ended" : GachaConfig.Upcoming(b) ? "opens " + b.startDate : "open now" + (b.limited ? " until " + b.endDate : ""));
            LabUtil.Header("Shared settings");
            foreach (var n in new[] { "weaponCost", "weaponRate5", "weaponRate4", "weaponSoftPityStart", "weaponSoftPityStep", "weaponHardPity", "weaponPity4", "weaponFeatured5Chance", "forgeRebatePerPull", "forgeRebatePerTicket" })
                EditorGUILayout.PropertyField(so.FindProperty(n), true);
            if (cfg.weaponRate5 + cfg.weaponRate4 > 1f) EditorGUILayout.HelpBox("5-star and 4-star rates add up to more than 100%.", MessageType.Error);
            float survive = 1f, expected = 0f;
            for (int n = 1; n <= Mathf.Max(1, cfg.weaponHardPity); n++) { float pr = cfg.WeaponRate5At(n); expected += n * survive * pr; survive *= 1 - pr; }
            EditorGUILayout.LabelField("Average weapon summons per 5-star: " + expected.ToString("0.0") + "  ·  effective rate " + (100f / Mathf.Max(1, expected)).ToString("0.00") + "%");
            var dso = new SerializedObject(db);
            dso.Update();
            LabUtil.Header("Daily login (Fang Crystals)");
            EditorGUILayout.PropertyField(dso.FindProperty("loginFangs"), true);
            EditorGUILayout.PropertyField(dso.FindProperty("loginDay7Gems"));
            if (dso.ApplyModifiedProperties()) LabUtil.Dirty(db);
        }

        Vector2 wScroll;
        WeaponData wSel;
        SerializedObject wso;

        void WeaponsGUI()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(300));
            if (GUILayout.Button("+ New weapon"))
            {
                var w = LabUtil.CreateAsset<WeaponData>("Assets/Aetherweave/Data/Weapons", "NewWeapon");
                w.id = "weapon_" + db.weapons.Count; w.displayName = "New Weapon";
                db.weapons.Add(w); LabUtil.Dirty(db); wSel = w;
            }
            wScroll = EditorGUILayout.BeginScrollView(wScroll, GUILayout.Height(520));
            foreach (var w in db.weapons)
            {
                if (w == null) continue;
                string tag = w.rarity + "★ " + w.displayName + (w.signatureOwner != null ? "  (" + w.signatureOwner.ShortName + ")" : "");
                if (GUILayout.Toggle(wSel == w, tag, "Button")) wSel = w;
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical();
            if (wSel != null)
            {
                if (wso == null || wso.targetObject != wSel) wso = new SerializedObject(wSel);
                wso.Update();
                LabUtil.Preview(wSel.icon, 128, Color.white);
                foreach (var n in new[] { "id", "displayName", "rarity", "type", "icon", "baseAtk", "mods", "signatureOwner", "bestFor", "description", "inGachaPool" })
                    EditorGUILayout.PropertyField(wso.FindProperty(n), true);
                if (wso.ApplyModifiedProperties()) LabUtil.Dirty(wSel);
                EditorGUILayout.LabelField("At +" + WeaponData.MaxAscension + ": " + wSel.BoostText(WeaponData.MaxAscension) + " and effects ×" + wSel.Scale(WeaponData.MaxAscension).ToString("0.00"));
                if (GUILayout.Button("Remove from game", GUILayout.Width(180)) && EditorUtility.DisplayDialog("Remove weapon", "Remove " + wSel.displayName + " from the weapon list? The asset file stays.", "Remove", "Cancel"))
                { db.weapons.Remove(wSel); LabUtil.Dirty(db); wSel = null; }
            }
            else EditorGUILayout.HelpBox("Pick a weapon to edit it. Every hero has a signature weapon; general weapons can be used by anyone.", MessageType.Info);
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        void Validate(GachaConfig cfg)
        {
            if (cfg.baseRate5 + cfg.rate4 > 1f) EditorGUILayout.HelpBox("5-star and 4-star rates add up to more than 100%.", MessageType.Error);
            if (cfg.softPityStart >= cfg.hardPity) EditorGUILayout.HelpBox("Soft pity starts at or after hard pity, so it never applies.", MessageType.Warning);
            if (cfg.pity4 < 1) EditorGUILayout.HelpBox("4-star pity should be at least 1.", MessageType.Error);
            foreach (var r in new[] { 3, 4, 5 }) if (Gacha.Pool(db, r).Count == 0) EditorGUILayout.HelpBox("No " + r + "-star heroes in the summon pool.", MessageType.Warning);
        }

        void BannersGUI(GachaConfig cfg)
        {
            EditorGUILayout.HelpBox("Each banner has its own pity counter. The featured 5-star wins its 50/50 at the chance below; losing guarantees it next time. Limited heroes only appear as a banner's featured 5-star.", MessageType.None);
            var list = so.FindProperty("banners");
            for (int i = 0; i < list.arraySize; i++)
            {
                var b = cfg.banners[i];
                var p = list.GetArrayElementAtIndex(i);
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.BeginHorizontal();
                LabUtil.Preview(b.image, 120, Color.white);
                EditorGUILayout.BeginVertical();
                foreach (var n in new[] { "enabled", "id", "name", "subtitle", "image", "limited", "featured5", "featured5Chance", "featured4", "featured4Chance" })
                    EditorGUILayout.PropertyField(p.FindPropertyRelative(n), true);
                if (b.featured5 != null && b.featured5.rarity != 5) EditorGUILayout.HelpBox("The featured 5-star slot holds a " + b.featured5.rarity + "-star hero.", MessageType.Warning);
                foreach (var f in b.featured4) if (f != null && f.rarity != 4) EditorGUILayout.HelpBox(f.displayName + " is not a 4-star hero.", MessageType.Warning);
                EditorGUILayout.EndVertical();
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Simulate this banner", GUILayout.Width(170))) { simBanner = i; tab = 3; }
                if (GUILayout.Button("Remove", GUILayout.Width(80))) { list.DeleteArrayElementAtIndex(i); break; }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
            }
            if (GUILayout.Button("+ New banner", GUILayout.Height(28)))
            {
                list.InsertArrayElementAtIndex(list.arraySize);
                var p = list.GetArrayElementAtIndex(list.arraySize - 1);
                p.FindPropertyRelative("id").stringValue = "banner" + list.arraySize;
                p.FindPropertyRelative("name").stringValue = "New Banner";
                p.FindPropertyRelative("enabled").boolValue = true;
            }
        }

        void PoolGUI()
        {
            EditorGUILayout.HelpBox("Untick heroes to take them out of every banner's random pool.", MessageType.None);
            for (int r = 5; r >= 3; r--)
            {
                var pool = Gacha.Pool(db, r);
                LabUtil.Header(r + "-star  ·  " + pool.Count + " in pool" + (pool.Count > 0 ? "  ·  each " + (100f / pool.Count).ToString("0.0") + "% of off-banner " + r + "-star results" : ""));
                foreach (var c in db.characters)
                {
                    if (c == null || c.rarity != r) continue;
                    EditorGUILayout.BeginHorizontal();
                    bool on = EditorGUILayout.ToggleLeft(c.displayName + (c.limited ? "  (limited)" : ""), c.inGachaPool, GUILayout.Width(300));
                    if (on != c.inGachaPool) { Undo.RecordObject(c, "Pool"); c.inGachaPool = on; LabUtil.Dirty(c); }
                    bool lim = EditorGUILayout.ToggleLeft("Limited", c.limited, GUILayout.Width(90));
                    if (lim != c.limited) { Undo.RecordObject(c, "Limited"); c.limited = lim; LabUtil.Dirty(c); }
                    EditorGUILayout.EndHorizontal();
                }
            }
        }

        void SimGUI(GachaConfig cfg)
        {
            if (cfg.banners.Count == 0) { EditorGUILayout.HelpBox("Add a banner first.", MessageType.Info); return; }
            simBanner = EditorGUILayout.Popup("Banner", Mathf.Clamp(simBanner, 0, cfg.banners.Count - 1), LabUtil.Names(cfg.banners, b => b.name));
            simPulls = EditorGUILayout.IntSlider("Pulls", simPulls, 1000, 1000000);
            if (GUILayout.Button("Run simulation", GUILayout.Height(30)))
            {
                var b = cfg.banners[simBanner];
                sim = Gacha.Simulate(db, b, simPulls, System.Environment.TickCount);
                simBannerName = b.name;
            }
            if (sim == null) return;
            LabUtil.Header(simBannerName + " · " + sim.pulls.ToString("N0") + " pulls");
            EditorGUILayout.LabelField("5-star: <b>" + sim.count5 + "</b> (" + Pct(sim.count5, sim.pulls) + ")   ·   4-star: <b>" + sim.count4 + "</b> (" + Pct(sim.count4, sim.pulls) + ")   ·   3-star: " + sim.count3 + " (" + Pct(sim.count3, sim.pulls) + ")", LabUtil.Wrap);
            EditorGUILayout.LabelField("Average pulls per 5-star: <b>" + sim.averagePullsPer5.ToString("0.0") + "</b>   ·   longest wait " + sim.maxPullsFor5 + "   ·   gems per 5-star " + (sim.averagePullsPer5 * cfg.costPerPull).ToString("N0"), LabUtil.Wrap);
            if (sim.count5 > 0) EditorGUILayout.LabelField("Featured 5-star: " + sim.featured5 + " (" + Pct(sim.featured5, sim.count5) + " of 5-star)   ·   off-banner: " + sim.offBanner5, LabUtil.Wrap);
            LabUtil.Header("When each 5-star landed (pulls since the previous one)");
            int peak = 1;
            foreach (var v in sim.histogram) peak = Mathf.Max(peak, v);
            for (int i = 0; i < sim.histogram.Length; i++)
            {
                var r = EditorGUILayout.GetControlRect(false, 18);
                GUI.Label(new Rect(r.x, r.y, 90, 18), (i * 10 + 1) + "–" + (i == sim.histogram.Length - 1 ? "+" : ((i + 1) * 10).ToString()));
                LabUtil.Bar(new Rect(r.x + 95, r.y + 3, r.width - 180, 12), sim.histogram[i] / (float)peak, new Color(1f, 0.78f, 0.3f));
                GUI.Label(new Rect(r.xMax - 80, r.y, 80, 18), Pct(sim.histogram[i], Mathf.Max(1, sim.count5)));
            }
            LabUtil.Header("Most pulled heroes");
            var list = new List<KeyValuePair<string, int>>(sim.perHero);
            list.Sort((a, b) => b.Value.CompareTo(a.Value));
            for (int i = 0; i < list.Count && i < 12; i++)
            {
                var c = db.Character(list[i].Key);
                EditorGUILayout.LabelField((c != null ? c.rarity + "-star" + " " + c.displayName : list[i].Key) + "   " + list[i].Value.ToString("N0") + "  (" + Pct(list[i].Value, sim.pulls) + ")");
            }
        }

        static string Pct(int a, int b) { return (100f * a / Mathf.Max(1, b)).ToString("0.00") + "%"; }
    }
}
