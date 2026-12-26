using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// The Gacha Lab's Featured Banner tab (owner, 21 Dec): everything a new featured hero needs in one place.
    /// Pick the hero; a checklist shows which of his files exist; a form makes or edits his limited banner and his
    /// signature weapon banner (and the weapon itself); a calendar shows every limited banner with overlap and gap
    /// warnings; a preview shows his banner; "Import art folder" copies a character art package into the project.
    /// "Save to content file" writes the banners (and a new weapon) to default_content.json, so updates keep them.
    /// </summary>
    public static class BannerLab
    {
        const string Root = "Assets/Aetherweave";
        const string ContentPath = Root + "/Content/default_content.json";
        static readonly string[] Emotions = { "neutral", "happy", "serious", "surprised", "angry", "sad", "embarrassed", "confused" };
        static readonly string[] Sides = { "full_l", "full_r", "bust_l", "bust_r" };

        [NoAutoStaticsCleanup] static int heroIdx;
        [NoAutoStaticsCleanup] static Vector2 checkScroll;
        [NoAutoStaticsCleanup] static string importLog = "";
        // new signature weapon form
        [NoAutoStaticsCleanup] static string wName = "", wBestFor = "";
        [NoAutoStaticsCleanup] static WeaponType wType = WeaponType.Staff;
        [NoAutoStaticsCleanup] static int wAtk = 60;

        public static void GUI(GameDatabase db, GachaConfig cfg)
        {
            EditorGUILayout.HelpBox("Pick the featured hero. The checklist shows what he still needs; the form below makes his limited banner and his signature weapon banner. Changes apply at once; press Save to content file so content updates keep them.", MessageType.None);
            var heroes = new List<CharacterData>();
            foreach (var c in db.characters) if (c != null) heroes.Add(c);
            heroes.Sort((a, b) => b.rarity != a.rarity ? b.rarity.CompareTo(a.rarity) : string.Compare(a.displayName, b.displayName, StringComparison.Ordinal));
            if (heroes.Count == 0) { EditorGUILayout.HelpBox("No heroes yet. Make one in the Character Lab.", MessageType.Warning); return; }
            EditorGUILayout.BeginHorizontal();
            heroIdx = Mathf.Clamp(EditorGUILayout.Popup("Featured hero", heroIdx, LabUtil.Names(heroes, h => h.rarity + "★ " + h.displayName + (h.limited ? "  (limited)" : ""))), 0, heroes.Count - 1);
            if (GUILayout.Button("New hero: Character Lab", GUILayout.Width(190))) CharacterLab.Open();
            EditorGUILayout.EndHorizontal();
            var hero = heroes[heroIdx];
            var banner = cfg.banners.Find(b => b != null && b.featured5 == hero);
            var sig = db.weapons.Find(w => w != null && w.signatureOwner == hero);
            var forge = sig == null ? null : cfg.weaponBanners.Find(b => b != null && b.featured5 == sig);

            Checklist(db, cfg, hero, banner, sig, forge);
            HeroBannerForm(db, cfg, hero, ref banner);
            WeaponForm(db, cfg, hero, banner, ref sig, ref forge);
            Calendar(cfg);
            Preview(banner);
            Import(hero);

            LabUtil.Header("Save");
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Save to content file", GUILayout.Height(30), GUILayout.Width(220))) Save(db, cfg);
            GUILayout.Label("Writes every hero banner, weapon banner and signature weapon to default_content.json.", LabUtil.Wrap);
            EditorGUILayout.EndHorizontal();
        }

        // ---------- 1. checklist ----------

        struct Item { public string label, path; public bool ok; public string note; }

        static void Checklist(GameDatabase db, GachaConfig cfg, CharacterData hero, BannerData banner, WeaponData sig, WeaponBannerData forge)
        {
            string id = hero.id;
            var items = new List<Item>();
            Action<string, bool, string, string> add = (l, ok, p, n) => items.Add(new Item { label = l, ok = ok, path = p, note = n });
            add("Hero entry (limited)", hero.limited, Root + "/Data/Characters/" + id + ".asset", hero.rarity + "★ " + hero.element + " " + hero.Class + (hero.limited ? ", limited" : ": not limited yet, tick Limited in the Character Lab"));
            add("Portrait (768×768)", File.Exists(Root + "/Art/Portraits/" + id + ".png"), Root + "/Art/Portraits/" + id + ".png", "made from the full body by Claude (fullbody_import.py)");
            add("Full body", File.Exists(Root + "/Art/FullBody/" + id + ".png"), Root + "/Art/FullBody/" + id + ".png", "cut-out by Claude");
            int ex = 0; foreach (var e in Emotions) if (File.Exists(Root + "/Art/Expressions/" + id + "_" + e + ".png")) ex++;
            add("Expressions (" + ex + "/8)", ex == 8, Root + "/Art/Expressions/" + id + "_neutral.png", "neutral, happy, serious, surprised, angry, sad, embarrassed, confused");
            int sd = 0; foreach (var s in Sides) if (File.Exists(Root + "/Resources/Sides/" + id + "_" + s + ".png")) sd++;
            add("Side profiles (" + sd + "/4)", sd == 4, Root + "/Resources/Sides/" + id + "_full_l.png", "cut-out by Claude (side_import.py)");
            string gal = Root + "/Resources/Gallery/" + id;
            add("Reference sheet", Directory.Exists(gal) && Directory.GetFiles(gal, "*.jpg").Length > 0, gal, "Gallery/" + id + "/*.jpg");
            add("Profile tab entry", HeroProfiles.Get(id) != null, "", "HeroProfiles.cs (written by Claude)");
            add("Signature weapon", sig != null, sig != null ? AssetDatabase.GetAssetPath(sig) : "", sig != null ? sig.displayName + ", " + sig.type + ", ATK " + sig.baseAtk : "make it below");
            string icon = Root + "/Art/Weapons/wpn_sig_" + id + ".png";
            add("Weapon icon", File.Exists(icon), icon, "comes in his art folder (owner's rule, 21 Dec)");
            string img = banner != null && banner.image != null ? AssetDatabase.GetAssetPath(banner.image) : Root + "/Art/KeyArt/banner_" + id + ".jpg";
            add("Banner image (16:9, with text)", File.Exists(img), img, "Art/KeyArt/banner_" + id + ".jpg");
            add("Hero banner", banner != null, "", banner != null ? banner.name + "  " + Dates(banner.startDate, banner.endDate) : "make it below");
            add("Signature weapon banner", forge != null, "", forge != null ? forge.name + "  " + Dates(forge.startDate, forge.endDate) : "make it below");
            string sv = Root + "/Resources/Cinematics/Summon/summon_" + id + ".mp4", uv = Root + "/Resources/Cinematics/Ultimates/ult_" + id + ".mp4";
            add("Summon intro video", File.Exists(sv), sv, "8 s, 1280×720");
            add("Ultimate video", File.Exists(uv), uv, "8 s, 1280×720, carries his ultimate voice line");
            int vc = 0; foreach (var k in VoiceLines.Kinds) if (File.Exists(Root + "/Resources/" + VoiceLines.Path(id, k) + ".mp3")) vc++;
            add("Voice clips (" + vc + "/" + VoiceLines.Kinds.Length + ", optional: the pack was removed 26 Dec, new voices to come)", true, Root + "/Resources/Voice/Lines/" + id, "script by Claude: Tools/voice/" + id + "_lines.md");
            int eps = 0; if (hero.episodes != null) foreach (var s in hero.episodes) if (s != null) eps++;
            add("Bond stories (" + eps + ")", eps >= 3, "", "three episodes, written by Claude for review");

            int done = 0; foreach (var it in items) if (it.ok) done++;
            LabUtil.Header("What " + hero.displayName + " needs  ·  " + done + " / " + items.Count + " ready");
            foreach (var it in items)
            {
                EditorGUILayout.BeginHorizontal();
                var old = UnityEngine.GUI.color;
                UnityEngine.GUI.color = it.ok ? new Color(0.45f, 0.9f, 0.5f) : new Color(1f, 0.5f, 0.4f);
                GUILayout.Label(it.ok ? "✓" : "✗", GUILayout.Width(18));
                UnityEngine.GUI.color = old;
                GUILayout.Label(it.label, GUILayout.Width(230));
                GUILayout.Label(it.note, LabUtil.Wrap);
                if (!string.IsNullOrEmpty(it.path) && (File.Exists(it.path) || Directory.Exists(it.path)) && GUILayout.Button("Show", GUILayout.Width(60)))
                {
                    var o = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(it.path);
                    if (o != null) { Selection.activeObject = o; EditorGUIUtility.PingObject(o); }
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        static string Dates(string start, string end)
        {
            return (string.IsNullOrEmpty(start) ? "open now" : "from " + start) + (string.IsNullOrEmpty(end) ? "" : " to " + end);
        }

        // ---------- 2. the hero banner ----------

        static void HeroBannerForm(GameDatabase db, GachaConfig cfg, CharacterData hero, ref BannerData banner)
        {
            LabUtil.Header("His banner");
            if (banner == null)
            {
                DateTime s = NextStart(cfg);
                EditorGUILayout.LabelField("No banner features " + hero.displayName + ". A new one starts the day after the last limited banner ends (" + Iso(s) + ") and runs 4 weeks.", LabUtil.Wrap);
                if (GUILayout.Button("Make his banner", GUILayout.Width(200), GUILayout.Height(26)))
                {
                    banner = new BannerData { id = "banner_" + hero.id, name = hero.displayName.Split(' ')[0] + "'s Call", subtitle = "Limited · " + hero.displayName.Split(' ')[0] + " rate-up",
                        limited = true, startDate = Iso(s), endDate = Iso(s.AddDays(27)), featured5 = hero,
                        image = ContentGenerator.LoadSprite(Root + "/Art/KeyArt/banner_" + hero.id + ".jpg") };
                    foreach (var f in Suggest4(db, hero, 3)) banner.featured4.Add(f);
                    int std = cfg.banners.FindIndex(b => b != null && !b.limited);
                    if (std >= 0) cfg.banners.Insert(std, banner); else cfg.banners.Add(banner);
                    LabUtil.Dirty(cfg);
                }
                return;
            }
            EditorGUI.BeginChangeCheck();
            banner.name = EditorGUILayout.TextField("Name", banner.name);
            banner.subtitle = EditorGUILayout.TextField("Subtitle", banner.subtitle);
            banner.limited = EditorGUILayout.Toggle("Limited", banner.limited);
            banner.startDate = DateField("Start (yyyy-MM-dd)", banner.startDate);
            banner.endDate = DateField("End (last day)", banner.endDate);
            banner.image = (Sprite)EditorGUILayout.ObjectField("Banner image", banner.image, typeof(Sprite), false);
            var fours = new List<CharacterData>();
            foreach (var c in db.characters) if (c != null && c.rarity == 4) fours.Add(c);
            var names = LabUtil.Names(fours, c => c.displayName + "  (" + c.element + " " + c.Class + ")");
            for (int i = 0; i < 3; i++)
            {
                while (banner.featured4.Count <= i) banner.featured4.Add(null);
                int at = Mathf.Max(0, fours.IndexOf(banner.featured4[i]));
                banner.featured4[i] = fours.Count > 0 ? fours[EditorGUILayout.Popup("Rate-up 4★ " + (i + 1), at, names)] : null;
            }
            banner.featured4.RemoveAll(c => c == null);
            var sug = Suggest4(db, hero, 3);
            EditorGUILayout.LabelField("Suggested (same element, then class)", string.Join(", ", sug.ConvertAll(c => c.displayName).ToArray()));
            if (EditorGUI.EndChangeCheck()) LabUtil.Dirty(cfg);
        }

        static string DateField(string label, string v)
        {
            v = EditorGUILayout.TextField(label, v ?? "");
            DateTime d;
            if (!string.IsNullOrEmpty(v) && !DateTime.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                EditorGUILayout.HelpBox("Dates are written yyyy-MM-dd, like 2027-01-21.", MessageType.Warning);
            return v;
        }

        static string Iso(DateTime d) { return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }

        static bool Parse(string s, out DateTime d)
        {
            return DateTime.TryParseExact(s ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
        }

        /// <summary>The day after the last limited banner ends (or tomorrow).</summary>
        static DateTime NextStart(GachaConfig cfg)
        {
            DateTime last = DateTime.Today, d;
            foreach (var b in cfg.banners) if (b != null && b.limited && Parse(b.endDate, out d) && d >= last) last = d;
            return last.AddDays(1);
        }

        /// <summary>4-stars for the rate-up: his element first, then his class, then the rest.</summary>
        static List<CharacterData> Suggest4(GameDatabase db, CharacterData hero, int n)
        {
            var l = new List<CharacterData>();
            foreach (var c in db.characters) if (c != null && c.rarity == 4 && c.inGachaPool) l.Add(c);
            l.Sort((a, b) => Score(b, hero).CompareTo(Score(a, hero)));
            return l.GetRange(0, Mathf.Min(n, l.Count));
        }

        static int Score(CharacterData c, CharacterData hero) { return (c.element == hero.element ? 2 : 0) + (c.Class == hero.Class ? 1 : 0); }

        // ---------- 3. signature weapon and its banner ----------

        static void WeaponForm(GameDatabase db, GachaConfig cfg, CharacterData hero, BannerData banner, ref WeaponData sig, ref WeaponBannerData forge)
        {
            LabUtil.Header("Signature weapon and weapon banner");
            if (sig == null)
            {
                var like = Like(db, hero);
                if (string.IsNullOrEmpty(wName)) wName = hero.weapon;
                wName = EditorGUILayout.TextField("Weapon name", wName);
                wType = (WeaponType)EditorGUILayout.EnumPopup("Weapon type", wType);
                wAtk = EditorGUILayout.IntField("ATK", wAtk);
                if (string.IsNullOrEmpty(wBestFor)) wBestFor = "Best for " + hero.displayName.Split(' ')[0] + ": ";
                wBestFor = EditorGUILayout.TextField("Best for", wBestFor);
                EditorGUILayout.LabelField("Effects", like != null ? "copied from " + like.displayName + " (a 5★ " + like.forClass + " signature): " + ModText(like.mods) : "none yet: add them on the weapon after", LabUtil.Wrap);
                if (GUILayout.Button("Make signature weapon", GUILayout.Width(220), GUILayout.Height(26)))
                {
                    var w = LabUtil.CreateAsset<WeaponData>(Root + "/Data/Weapons", "sig_" + hero.id);
                    w.id = "sig_" + hero.id; w.displayName = wName; w.rarity = 5; w.type = wType; w.baseAtk = wAtk; w.signatureOwner = hero; w.forClass = hero.Class;
                    w.bestFor = wBestFor; w.description = hero.displayName.Split(' ')[0] + "'s signature " + wName + "."; w.inGachaPool = !hero.limited;
                    w.icon = ContentGenerator.LoadSprite(Root + "/Art/Weapons/wpn_sig_" + hero.id + ".png");
                    w.mods = new List<StatMod>();
                    if (like != null) foreach (var m in like.mods) w.mods.Add(new StatMod(m.kind, m.value));
                    LabUtil.Dirty(w);
                    db.weapons.Add(w); LabUtil.Dirty(db);
                    sig = w; wName = ""; wBestFor = "";
                }
                return;
            }
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(sig.displayName, sig.type + " · ATK " + sig.baseAtk + " · " + ModText(sig.mods));
            if (GUILayout.Button("Select weapon", GUILayout.Width(120))) { Selection.activeObject = sig; EditorGUIUtility.PingObject(sig); }
            EditorGUILayout.EndHorizontal();
            if (forge == null)
            {
                EditorGUILayout.LabelField("No weapon banner features " + sig.displayName + ".", LabUtil.Wrap);
                if (GUILayout.Button("Make his signature weapon banner", GUILayout.Width(260), GUILayout.Height(26)))
                {
                    forge = new WeaponBannerData { id = "forge_" + hero.id, name = sig.displayName + " Forge", subtitle = "Limited · " + hero.displayName.Split(' ')[0] + "'s signature",
                        limited = true, featured5 = sig, startDate = banner != null ? banner.startDate : "", endDate = banner != null ? banner.endDate : "" };
                    if (banner != null) foreach (var f in banner.featured4) { var fs = db.weapons.Find(w => w != null && w.signatureOwner == f); if (fs != null) forge.featured4.Add(fs); }
                    int std = cfg.weaponBanners.FindIndex(b => b != null && !b.limited);
                    if (std >= 0) cfg.weaponBanners.Insert(std, forge); else cfg.weaponBanners.Add(forge);
                    LabUtil.Dirty(cfg);
                }
                return;
            }
            EditorGUI.BeginChangeCheck();
            forge.name = EditorGUILayout.TextField("Weapon banner name", forge.name);
            forge.subtitle = EditorGUILayout.TextField("Subtitle", forge.subtitle);
            forge.startDate = DateField("Start", forge.startDate);
            forge.endDate = DateField("End (last day)", forge.endDate);
            forge.art = (Sprite)EditorGUILayout.ObjectField("Art (optional)", forge.art, typeof(Sprite), false);
            EditorGUILayout.LabelField("Rate-up 4★ weapons", forge.featured4.Count == 0 ? "none" : string.Join(", ", forge.featured4.ConvertAll(w => w != null ? w.displayName : "?").ToArray()));
            if (banner != null && (forge.startDate != banner.startDate || forge.endDate != banner.endDate))
            {
                EditorGUILayout.HelpBox("The weapon banner's dates differ from his hero banner's.", MessageType.Info);
                if (GUILayout.Button("Use the hero banner's dates", GUILayout.Width(220))) { forge.startDate = banner.startDate; forge.endDate = banner.endDate; }
            }
            if (EditorGUI.EndChangeCheck()) LabUtil.Dirty(cfg);
        }

        /// <summary>A 5-star signature of the same class to copy effects from.</summary>
        static WeaponData Like(GameDatabase db, CharacterData hero)
        {
            WeaponData any = null;
            foreach (var w in db.weapons)
            {
                if (w == null || w.rarity != 5 || w.signatureOwner == null) continue;
                if (w.forClass == hero.Class) return w;
                if (any == null) any = w;
            }
            return any;
        }

        static string ModText(List<StatMod> mods)
        {
            var l = new List<string>();
            if (mods != null) foreach (var m in mods) l.Add(m.kind + " " + m.value.ToString("0.##", CultureInfo.InvariantCulture));
            return l.Count > 0 ? string.Join(", ", l.ToArray()) : "no effects";
        }

        // ---------- 4. calendar ----------

        static void Calendar(GachaConfig cfg)
        {
            LabUtil.Header("Calendar of limited banners");
            var rows = new List<KeyValuePair<string, DateTime[]>>();
            DateTime lo = DateTime.Today, hi = DateTime.Today.AddDays(30), s, e;
            foreach (var b in cfg.banners)
                if (b != null && b.limited && Parse(b.endDate, out e)) { if (!Parse(b.startDate, out s)) s = DateTime.Today.AddDays(-7); rows.Add(new KeyValuePair<string, DateTime[]>("Hero · " + b.name, new[] { s, e })); if (e > hi) hi = e; if (s < lo) lo = s; }
            foreach (var b in cfg.weaponBanners)
                if (b != null && b.limited && Parse(b.endDate, out e)) { if (!Parse(b.startDate, out s)) s = DateTime.Today.AddDays(-7); rows.Add(new KeyValuePair<string, DateTime[]>("Weapon · " + b.name, new[] { s, e })); if (e > hi) hi = e; if (s < lo) lo = s; }
            if (rows.Count == 0) { EditorGUILayout.LabelField("No limited banners with dates."); return; }
            hi = hi.AddDays(7);
            double span = Math.Max(1, (hi - lo).TotalDays);
            var r0 = GUILayoutUtility.GetRect(10, 18 + rows.Count * 22, GUILayout.ExpandWidth(true));
            float lx = r0.x + 220, w = r0.width - 230;
            EditorGUI.DrawRect(new Rect(lx, r0.y, w, r0.height), new Color(0.12f, 0.12f, 0.14f));
            float tx = lx + (float)((DateTime.Today - lo).TotalDays / span) * w;
            EditorGUI.DrawRect(new Rect(tx, r0.y, 2, r0.height), new Color(1f, 0.8f, 0.3f));
            UnityEngine.GUI.Label(new Rect(tx + 4, r0.y, 80, 16), "today", EditorStyles.miniLabel);
            for (int i = 0; i < rows.Count; i++)
            {
                float y = r0.y + 18 + i * 22;
                UnityEngine.GUI.Label(new Rect(r0.x, y, 216, 20), rows[i].Key, EditorStyles.miniLabel);
                var d = rows[i].Value;
                float x0 = lx + (float)((d[0] - lo).TotalDays / span) * w, x1 = lx + (float)((d[1].AddDays(1) - lo).TotalDays / span) * w;
                bool weapon = rows[i].Key.StartsWith("Weapon");
                EditorGUI.DrawRect(new Rect(x0, y + 3, Mathf.Max(3, x1 - x0), 14), weapon ? new Color(0.95f, 0.5f, 0.25f) : new Color(0.55f, 0.4f, 0.95f));
                UnityEngine.GUI.Label(new Rect(x0 + 4, y + 2, 200, 16), Iso(d[0]) + " – " + Iso(d[1]), EditorStyles.miniLabel);
            }
            // warnings: overlapping or gapped limited hero banners
            var hb = new List<DateTime[]>(); var hn = new List<string>();
            foreach (var b in cfg.banners) if (b != null && b.limited && Parse(b.endDate, out e)) { if (!Parse(b.startDate, out s)) s = DateTime.MinValue; hb.Add(new[] { s, e }); hn.Add(b.name); }
            var order = new List<int>(); for (int i = 0; i < hb.Count; i++) order.Add(i);
            order.Sort((a, b) => hb[a][0].CompareTo(hb[b][0]));
            for (int k = 1; k < order.Count; k++)
            {
                var a = hb[order[k - 1]]; var b = hb[order[k]];
                if (b[0] <= a[1]) EditorGUILayout.HelpBox(hn[order[k]] + " starts before " + hn[order[k - 1]] + " ends: two limited banners at once.", MessageType.Warning);
                else if ((b[0] - a[1]).TotalDays > 1) EditorGUILayout.HelpBox("A gap of " + ((b[0] - a[1]).TotalDays - 1) + " days with no limited banner between " + hn[order[k - 1]] + " and " + hn[order[k]] + ".", MessageType.Warning);
            }
            foreach (var b in cfg.banners)
            {
                if (b == null || !b.limited || b.featured5 == null) continue;
                bool has = cfg.weaponBanners.Exists(f => f != null && f.featured5 != null && f.featured5.signatureOwner == b.featured5);
                if (!has) EditorGUILayout.HelpBox(b.name + " has no signature weapon banner.", MessageType.Info);
            }
        }

        // ---------- 5. preview ----------

        static void Preview(BannerData banner)
        {
            if (banner == null) return;
            LabUtil.Header("Preview");
            var r = GUILayoutUtility.GetRect(10, 270, GUILayout.ExpandWidth(true));
            r.width = Mathf.Min(r.width, 480); r.height = r.width * 9f / 16f;
            EditorGUI.DrawRect(r, new Color(0.08f, 0.07f, 0.1f));
            if (banner.image != null) LabUtil.DrawSprite(r, banner.image, Color.white);
            else UnityEngine.GUI.Label(new Rect(r.x + 10, r.y + r.height / 2 - 10, r.width - 20, 20), "No banner image yet: Art/KeyArt/banner_<id>.jpg", EditorStyles.whiteLabel);
            var cap = new Rect(r.x, r.yMax - 44, r.width, 44);
            EditorGUI.DrawRect(cap, new Color(0, 0, 0, 0.7f));
            UnityEngine.GUI.Label(new Rect(cap.x + 8, cap.y + 2, cap.width - 16, 20), banner.name, EditorStyles.whiteBoldLabel);
            UnityEngine.GUI.Label(new Rect(cap.x + 8, cap.y + 22, cap.width - 16, 18), banner.subtitle + "   ·   " + Dates(banner.startDate, banner.endDate), EditorStyles.whiteMiniLabel);
            float px = r.xMax + 10;
            for (int i = 0; i < banner.featured4.Count; i++)
            {
                var c = banner.featured4[i];
                if (c == null || c.portrait == null) continue;
                LabUtil.DrawSprite(new Rect(px, r.y + i * 84, 80, 80), c.portrait, Color.white);
            }
        }

        // ---------- 6. import an art folder ----------

        static void Import(CharacterData hero)
        {
            LabUtil.Header("Import art folder");
            EditorGUILayout.LabelField("Point at his art package (the folder with expressions/, his banner and his weapon icon). Ready-to-use files are copied in; the full body and side profiles need cutting out, so they're listed for Claude.", LabUtil.Wrap);
            if (GUILayout.Button("Choose folder and import…", GUILayout.Width(220)))
            {
                string dir = EditorUtility.OpenFolderPanel("Art folder for " + hero.displayName, "", "");
                if (!string.IsNullOrEmpty(dir)) importLog = ImportFolder(dir, hero.id);
            }
            if (!string.IsNullOrEmpty(importLog)) EditorGUILayout.HelpBox(importLog, MessageType.None);
        }

        /// <summary>Copies a character package into the project; returns what it did and what is left for Claude.</summary>
        public static string ImportFolder(string dir, string id)
        {
            var done = new List<string>(); var claude = new List<string>();
            foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
            {
                string n = Path.GetFileName(f).ToLowerInvariant();
                string ext = Path.GetExtension(n);
                if (!n.StartsWith(id) && !n.StartsWith("wpn_sig_" + id)) continue;
                foreach (var e in Emotions)
                    if (n == id + "_" + e + ".png") { Copy(f, Root + "/Art/Expressions/" + id + "_" + e + ".png"); done.Add("expression " + e); }
                if (n == "wpn_sig_" + id + ".png") { CopyImage(f, Root + "/Art/Weapons/wpn_sig_" + id + ".png", 512, false); done.Add("weapon icon (512)"); }
                else if (n == id + "_banner.png" || n == id + "_banner.jpg") { CopyImage(f, Root + "/Art/KeyArt/banner_" + id + ".jpg", 1952, true); done.Add("banner (1952 wide, JPG)"); }
                else if (n.Contains("reference-sheet") || n.Contains("reference_sheet"))
                {
                    if (ext == ".png" || ext == ".jpg") { Directory.CreateDirectory(Root + "/Resources/Gallery/" + id); CopyImage(f, Root + "/Resources/Gallery/" + id + "/Reference sheet.jpg", 0, true); done.Add("reference sheet"); }
                    else claude.Add(Path.GetFileName(f) + " (WebP: Claude converts it)");
                }
                else if (n.Contains("standing") || n.Contains("fullbody")) claude.Add(Path.GetFileName(f) + " → full body and portrait");
                else if (n.Contains("profiles")) claude.Add(Path.GetFileName(f) + " → side profiles");
                else if (n.Contains("t-pose") || n.Contains("tpose")) claude.Add(Path.GetFileName(f) + " → 3D model reference");
            }
            AssetDatabase.Refresh();
            return "Imported: " + (done.Count > 0 ? string.Join(", ", done.ToArray()) : "nothing") +
                   (claude.Count > 0 ? "\nFor Claude: " + string.Join("; ", claude.ToArray()) : "");
        }

        static void Copy(string from, string to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            File.Copy(from, to, true);
        }

        /// <summary>Copies a PNG/JPG, scaling it down to maxWidth (0 = keep) and writing JPG or PNG.</summary>
        static void CopyImage(string from, string to, int maxWidth, bool jpg)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            var tex = new Texture2D(2, 2);
            if (!tex.LoadImage(File.ReadAllBytes(from))) { File.Copy(from, to, true); return; }
            if (maxWidth > 0 && tex.width > maxWidth)
            {
                int h = Mathf.RoundToInt(tex.height * (float)maxWidth / tex.width);
                var rt = RenderTexture.GetTemporary(maxWidth, h);
                Graphics.Blit(tex, rt);
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var small = new Texture2D(maxWidth, h, TextureFormat.RGBA32, false);
                small.ReadPixels(new Rect(0, 0, maxWidth, h), 0, 0); small.Apply();
                RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(tex); tex = small;
            }
            File.WriteAllBytes(to, jpg ? tex.EncodeToJPG(90) : tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        // ---------- 7. save to the content file ----------

        static void Save(GameDatabase db, GachaConfig cfg)
        {
            string text = File.ReadAllText(ContentPath);
            oldImages = new Dictionary<string, string>();
            try { var old = JsonUtility.FromJson<ContentGenerator.JContent>(text); if (old != null && old.banners != null) foreach (var jb in old.banners) oldImages[jb.id] = jb.image; } catch (Exception) { }
            text = ReplaceArray(text, "banners", HeroBannersJson(cfg));
            text = ReplaceArray(text, "weaponBanners", WeaponBannersJson(cfg));
            // signature weapons made here that the file doesn't have yet
            foreach (var w in db.weapons)
            {
                if (w == null || w.signatureOwner == null || text.Contains("\"id\": \"" + w.id + "\"")) continue;
                text = AppendToArray(text, "weapons", WeaponJson(w));
            }
            File.WriteAllText(ContentPath, text);
            AssetDatabase.ImportAsset(ContentPath);
            EditorUtility.DisplayDialog("Banner Lab", "Saved the banners to the content file.", "OK");
        }

        static string Q(string s) { return "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }

        [NoAutoStaticsCleanup] static Dictionary<string, string> oldImages = new Dictionary<string, string>();

        static string ImageKey(Sprite s, string fallback)
        {
            if (s == null || string.IsNullOrEmpty(AssetDatabase.GetAssetPath(s))) return fallback;
            return Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(s));
        }

        static string HeroBannersJson(GachaConfig cfg)
        {
            var items = new List<string>();
            foreach (var b in cfg.banners)
            {
                if (b == null) continue;
                var f4 = new List<string>(); foreach (var c in b.featured4) if (c != null) f4.Add(Q(c.id));
                var sb = new StringBuilder();
                sb.Append("  {\n   \"id\": ").Append(Q(b.id)).Append(",\n   \"name\": ").Append(Q(b.name)).Append(",\n   \"subtitle\": ").Append(Q(b.subtitle))
                  .Append(",\n   \"image\": ").Append(Q(ImageKey(b.image, oldImages.ContainsKey(b.id ?? "") ? oldImages[b.id] : "banner_" + (b.featured5 != null ? b.featured5.id : b.id)))).Append(",\n   \"featured5\": ").Append(Q(b.featured5 != null ? b.featured5.id : ""))
                  .Append(",\n   \"featured4\": [").Append(f4.Count > 0 ? "\n    " + string.Join(",\n    ", f4.ToArray()) + "\n   " : "").Append("],\n   \"limited\": ").Append(b.limited ? "true" : "false");
                if (!string.IsNullOrEmpty(b.startDate)) sb.Append(",\n   \"startDate\": ").Append(Q(b.startDate));
                if (!string.IsNullOrEmpty(b.endDate)) sb.Append(",\n   \"endDate\": ").Append(Q(b.endDate));
                sb.Append("\n  }");
                items.Add(sb.ToString());
            }
            return "[\n" + string.Join(",\n", items.ToArray()) + "\n ]";
        }

        static string WeaponBannersJson(GachaConfig cfg)
        {
            var items = new List<string>();
            foreach (var b in cfg.weaponBanners)
            {
                if (b == null) continue;
                var f4 = new List<string>(); foreach (var w in b.featured4) if (w != null) f4.Add(Q(w.id));
                var sb = new StringBuilder();
                sb.Append("  {\n   \"id\": ").Append(Q(b.id)).Append(",\n   \"name\": ").Append(Q(b.name)).Append(",\n   \"subtitle\": ").Append(Q(b.subtitle))
                  .Append(",\n   \"limited\": ").Append(b.limited ? "true" : "false").Append(",\n   \"startDate\": ").Append(Q(b.startDate)).Append(",\n   \"endDate\": ").Append(Q(b.endDate))
                  .Append(",\n   \"featured5\": ").Append(Q(b.featured5 != null ? b.featured5.id : ""))
                  .Append(",\n   \"featured4\": [").Append(f4.Count > 0 ? "\n    " + string.Join(",\n    ", f4.ToArray()) + "\n   " : "").Append("]");
                if (b.art != null) sb.Append(",\n   \"image\": ").Append(Q(ImageKey(b.art, "")));
                sb.Append("\n  }");
                items.Add(sb.ToString());
            }
            return "[\n" + string.Join(",\n", items.ToArray()) + "\n ]";
        }

        static string WeaponJson(WeaponData w)
        {
            var mods = new List<string>();
            foreach (var m in w.mods) mods.Add("\n    {\n     \"kind\": " + Q(m.kind.ToString()) + ",\n     \"value\": " + m.value.ToString("0.0###", CultureInfo.InvariantCulture) + "\n    }");
            return "  {\n   \"id\": " + Q(w.id) + ",\n   \"name\": " + Q(w.displayName) + ",\n   \"rarity\": " + w.rarity + ",\n   \"type\": " + Q(w.type.ToString()) +
                   ",\n   \"atk\": " + w.baseAtk + ",\n   \"mods\": [" + string.Join(",", mods.ToArray()) + (mods.Count > 0 ? "\n   " : "") + "],\n   \"owner\": " + Q(w.signatureOwner != null ? w.signatureOwner.id : "") +
                   ",\n   \"cls\": " + Q(w.forClass.ToString()) + ",\n   \"any\": " + (w.anyClass ? "true" : "false") + ",\n   \"bestFor\": " + Q(w.bestFor) + ",\n   \"desc\": " + Q(w.description) +
                   ",\n   \"pool\": " + (w.inGachaPool ? "true" : "false") + ",\n   \"icon\": " + Q(w.icon != null ? Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(w.icon)) : "wpn_" + w.id) + "\n  }";
        }

        /// <summary>The [start, end] of a top-level array value, skipping strings (end is the closing bracket).</summary>
        static bool FindArray(string text, string key, out int start, out int end)
        {
            start = end = -1;
            int k = text.IndexOf("\n \"" + key + "\": [", StringComparison.Ordinal);
            if (k < 0) return false;
            start = text.IndexOf('[', k);
            int depth = 0; bool str = false;
            for (int i = start; i < text.Length; i++)
            {
                char c = text[i];
                if (str) { if (c == '\\') i++; else if (c == '"') str = false; continue; }
                if (c == '"') str = true;
                else if (c == '[' || c == '{') depth++;
                else if (c == ']' || c == '}') { depth--; if (depth == 0) { end = i; return true; } }
            }
            return false;
        }

        static string ReplaceArray(string text, string key, string json)
        {
            int s, e;
            if (FindArray(text, key, out s, out e)) return text.Substring(0, s) + json + text.Substring(e + 1);
            // a new key goes before the closing brace of the file
            int close = text.LastIndexOf('}');
            return text.Substring(0, close).TrimEnd() + ",\n \"" + key + "\": " + json + "\n}" + text.Substring(close + 1);
        }

        static string AppendToArray(string text, string key, string item)
        {
            int s, e;
            if (!FindArray(text, key, out s, out e)) return text;
            string body = text.Substring(s + 1, e - s - 1).TrimEnd();
            return text.Substring(0, s + 1) + body + (body.Trim().Length > 0 ? "," : "") + "\n" + item + "\n " + text.Substring(e);
        }
    }
}
