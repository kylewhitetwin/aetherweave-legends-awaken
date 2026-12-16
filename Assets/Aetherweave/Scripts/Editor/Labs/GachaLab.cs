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
            tab = GUILayout.Toolbar(tab, new[] { "Rates & Pity", "Banners", "Hero Pool", "Simulator" }, GUILayout.Height(26));
            scroll = EditorGUILayout.BeginScrollView(scroll);
            so.Update();
            switch (tab)
            {
                case 0: RatesGUI(cfg); break;
                case 1: BannersGUI(cfg); break;
                case 2: PoolGUI(); break;
                case 3: SimGUI(cfg); break;
            }
            if (so.ApplyModifiedProperties()) LabUtil.Dirty(cfg);
            EditorGUILayout.EndScrollView();
        }

        void RatesGUI(GachaConfig cfg)
        {
            foreach (var n in new[] { "costPerPull", "multiPullCount", "baseRate5", "softPityStart", "softPityStep", "hardPity", "rate4", "pity4", "maxAwakening", "overflowGoldPerStar" })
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
