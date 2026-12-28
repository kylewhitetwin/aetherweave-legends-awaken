using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// The Event Lab's "Make an Event" tab (owner, 22 Dec): fill in a short plan (or start from an idea) and it builds a whole
    /// event with the Dawnfeather Festival's shape. Below, for any event: what's missing, how long the store takes to empty,
    /// briefs for the art and the writing, and "Save to content file" so content updates keep it.
    /// The rules live in EventPlan.
    /// </summary>
    public static class EventMaker
    {
        const string Root = "Assets/Aetherweave";
        const string ContentPath = Root + "/Content/default_content.json";

        [NoAutoStaticsCleanup] static EventPlan.Plan plan;
        [NoAutoStaticsCleanup] static int idea, view;
        [NoAutoStaticsCleanup] static bool idTyped, showNames, showScenes = true;
        [NoAutoStaticsCleanup] static Vector2 scroll;

        /// <summary>Returns an event to open in the Events tab, or null.</summary>
        public static EventData GUI(GameDatabase db, EventData current)
        {
            view = GUILayout.Toolbar(view, new[] { "1. Plan a new event", "2. Check and save an event" }, GUILayout.Height(26));
            scroll = EditorGUILayout.BeginScrollView(scroll);
            var open = view == 0 ? PlanGUI(db) : CheckGUI(db, current);
            EditorGUILayout.EndScrollView();
            return open;
        }

        // ---------- 1. the plan ----------

        static EventData PlanGUI(GameDatabase db)
        {
            if (plan == null) plan = EventPlan.Idea(0);
            EditorGUILayout.HelpBox("Fill this in and press Make the event. You get 3 story missions, 12 battles, 3 trials, a store and a mini-game, like the Dawnfeather Festival. Everything can be changed after in the Events tab.", MessageType.Info);
            EditorGUILayout.BeginHorizontal();
            idea = EditorGUILayout.Popup("Start from", idea, EventPlan.IdeaNames);
            if (GUILayout.Button("Fill in", GUILayout.Width(90)) && (string.IsNullOrEmpty(plan.name) || EditorUtility.DisplayDialog("Start over?", "This replaces what you've typed in the plan.", "Replace", "Cancel")))
            { plan = EventPlan.Idea(idea); idTyped = idea > 0; UnityEngine.GUI.FocusControl(null); }
            EditorGUILayout.EndHorizontal();
            var p = plan;

            LabUtil.Header("The event");
            p.name = EditorGUILayout.TextField("Name", p.name);
            if (!idTyped) p.id = EventPlan.Slug(p.name);
            string typed = EditorGUILayout.TextField("Id (for files)", p.id);
            if (typed != p.id) { p.id = typed; idTyped = true; }
            p.subtitle = EditorGUILayout.TextField("Subtitle", p.subtitle);
            EditorGUILayout.LabelField("Description");
            p.desc = EditorGUILayout.TextArea(p.desc, GUILayout.Height(54));
            var heroes = new List<CharacterData>(); foreach (var c in db.characters) if (c != null) heroes.Add(c);
            heroes.Sort((a, b) => string.Compare(a.displayName, b.displayName, StringComparison.Ordinal));
            string hero = Pick("Featured hero", p.hero, heroes.ConvertAll(c => c.id), heroes.ConvertAll(c => c.displayName));
            if (hero != p.hero) { p.hero = hero; p.costume = ""; }   // the other costumes stay: they're other heroes'
            var sk = new List<string> { "" }; var sn = new List<string> { "With the Events tab" };
            foreach (var st in db.stages) if (st != null) { sk.Add(st.id); sn.Add("After stage " + st.id.Replace("stage_", "") + "  " + st.displayName); }
            p.needStage = Pick("Opens", p.needStage, sk, sn);
            p.currency = EditorGUILayout.TextField("Currency (just one, like Moon Pearl)", p.currency);
            p.miniGame = EditorGUILayout.TextField("Mini-game name", p.miniGame);
            EditorGUILayout.LabelField("The mini-game is the catching game with this event's hero, currency and background. A new kind of game needs code.", LabUtil.Wrap);
            var bgs = new List<string>(); foreach (var b in db.backgrounds) if (b != null && b.sprite != null) bgs.Add(b.key);
            p.background = Pick("Background", p.background, bgs, bgs);
            p.trialBackground = Pick("Last trial and ending background", p.trialBackground, bgs, bgs);

            p.small = EditorGUILayout.ToggleLeft("A small event: two scenes and a mini-game, no fights and no store", p.small);
            if (!p.small) BattlesGUI(db, p, bgs, heroes);
            else EditorGUILayout.LabelField("Only the opening and the ending scene are used.", LabUtil.Wrap);

            showScenes = EditorGUILayout.ToggleLeft("Story: what happens in each scene", showScenes);
            if (showScenes)
            {
                string[] when = { "Opening", "After battle 4", "After battle 8", "Before the trials", "Ending" };
                for (int i = 0; i < 5; i++)
                {
                    p.sceneTitles[i] = EditorGUILayout.TextField(when[i] + ": title", p.sceneTitles[i]);
                    if (p.scripts[i] != null) { EditorGUILayout.LabelField("     dialogue", "Written and approved, " + p.scripts[i].Length + " lines. Change it in the Story Lab once the event is made.", LabUtil.Wrap); continue; }
                    p.sceneBeats[i] = EditorGUILayout.TextField("     what happens", p.sceneBeats[i]);
                }
                EditorGUILayout.LabelField("The scenes are made as drafts that play your notes, so you can test the event before the dialogue is written.", LabUtil.Wrap);
            }
            if (!p.small) showNames = EditorGUILayout.ToggleLeft("Names of the battles and trials", showNames);
            if (showNames && !p.small)
            {
                for (int i = 0; i < 12; i++) p.battles[i] = EditorGUILayout.TextField("Battle " + (i + 1), p.battles[i]);
                for (int i = 0; i < 3; i++) p.trials[i] = EditorGUILayout.TextField("Trial " + (i + 1), p.trials[i]);
            }

            GUILayout.Space(8);
            string why = EventPlan.Problem(p, id => db.events.Exists(e => e != null && e.id == id), id => db.enemies.Exists(e => e != null && e.id == id));
            if (why != null) EditorGUILayout.HelpBox(why, MessageType.Warning);
            EditorGUI.BeginDisabledGroup(why != null || Application.isPlaying);
            bool make = GUILayout.Button(Application.isPlaying ? "Stop the game first" : "Make the event", GUILayout.Height(34));
            EditorGUI.EndDisabledGroup();
            if (!make) return null;
            var made = Create(db, p);
            if (made != null) { plan = null; idea = 0; idTyped = false; view = 1; }
            return null;
        }

        static void BattlesGUI(GameDatabase db, EventPlan.Plan p, List<string> bgs, List<CharacterData> heroes)
        {
            LabUtil.Header("Battles");
            p.firstLevel = EditorGUILayout.IntSlider("First battle's level", p.firstLevel, 1, 60);
            p.lastLevel = EditorGUILayout.IntSlider("Last battle's level", p.lastLevel, 1, 80);
            p.finalTrial = EditorGUILayout.IntSlider("Last trial's level", p.finalTrial, 12, 99);
            EditorGUILayout.LabelField("Dawnfeather is 5, 20 and 45. A second event can start a little higher.", LabUtil.Wrap);
            EditorGUILayout.LabelField("Monsters (weaker ones come first)");
            var mon = db.enemies.FindAll(x => x != null && !x.isBoss); mon.Sort((a, b) => a.tier.CompareTo(b.tier));
            for (int i = 0; i < mon.Count; i += 3)
            {
                EditorGUILayout.BeginHorizontal();
                for (int k = i; k < i + 3 && k < mon.Count; k++)
                {
                    bool on = p.monsters.Contains(mon[k].id);
                    if (EditorGUILayout.ToggleLeft(mon[k].displayName + "  (" + mon[k].element + ", tier " + mon[k].tier + ")", on, GUILayout.Width(290)) != on) { if (on) p.monsters.Remove(mon[k].id); else p.monsters.Add(mon[k].id); }
                }
                EditorGUILayout.EndHorizontal();
            }
            var bosses = db.enemies.FindAll(x => x != null && x.isBoss);
            var bid = bosses.ConvertAll(x => x.id); var bn = bosses.ConvertAll(x => x.displayName + "  (" + x.element + ", " + x.trait + ")");
            for (int i = 0; i < 3; i++) p.bosses[i] = Pick("Trial " + (i + 1) + " boss", p.bosses[i], bid, bn);
            EditorGUILayout.LabelField("Want a new boss? Make it in the Monster Lab first, then pick it here. The event can also start with a stand-in.", LabUtil.Wrap);

            LabUtil.Header("Store");
            EditorGUILayout.LabelField("Dawnfeather's items and prices are copied in.", LabUtil.Wrap);
            var ch = db.Character(p.hero); var ck = new List<string> { "" }; var cn = new List<string> { "No costume" };
            if (ch != null) for (int i = 1; i < ch.CostumeCount; i++) { ck.Add(ch.CostumeKey(i)); cn.Add(ch.CostumeName(i)); }
            p.costume = Pick("Costume to sell (800)", p.costume, ck, cn);
            // outfits for other heroes, like a whole pirate crew
            var ak = new List<string> { "" }; var an = new List<string> { "Add another costume (400)..." };
            foreach (var h in heroes) for (int i = 1; i < h.CostumeCount; i++) { string key = h.CostumeKey(i); if (key == p.costume || p.moreCostumes.Contains(key)) continue; ak.Add(key); an.Add(h.ShortName + ": " + h.CostumeName(i)); }
            string more = Pick("More costumes", "", ak, an);
            if (more != "") p.moreCostumes.Add(more);
            string drop = null;
            foreach (var k in p.moreCostumes)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("     " + k, LabUtil.Wrap);
                if (GUILayout.Button("Remove", GUILayout.Width(80))) drop = k;
                EditorGUILayout.EndHorizontal();
            }
            if (drop != null) p.moreCostumes.Remove(drop);
        }

        static string Pick(string label, string value, List<string> keys, List<string> names)
        {
            if (keys.Count == 0) { EditorGUILayout.LabelField(label, "nothing to choose from"); return value; }
            int at = Mathf.Max(0, keys.IndexOf(value));
            return keys[EditorGUILayout.Popup(label, at, names.ToArray())];
        }

        static EventData Create(GameDatabase db, EventPlan.Plan p)
        {
            string text = File.ReadAllText(ContentPath);
            var store = new List<ContentGenerator.JShopItem>();
            var c = JsonUtility.FromJson<ContentGenerator.JContent>(text);
            if (c != null && c.events != null) foreach (var e in c.events) if (e.id == "dawnfeather") store.AddRange(e.store);
            store.RemoveAll(s => s.kind == "Costume");
            var ev = EventPlan.Make(p, id => { var x = db.Enemy(id); return x != null ? x.tier : 1; }, store);
            string next = text;
            foreach (var s in EventPlan.Scenes(p)) next = EventPlan.Put(next, "stories", s.id, EventPlan.Json(s));
            next = EventPlan.Put(next, "events", ev.id, EventPlan.Json(ev));
            return Write(db, text, next, p.id) ? db.events.Find(e => e != null && e.id == p.id) : null;
        }

        /// <summary>Writes the content file (keeping a copy of the old one outside Assets), then builds the event from it, just as a content update would.</summary>
        static bool Write(GameDatabase db, string old, string next, string eventId)
        {
            var c = JsonUtility.FromJson<ContentGenerator.JContent>(next);
            var o = JsonUtility.FromJson<ContentGenerator.JContent>(old);
            // never replace the file with one that lost something
            if (c == null || c.events == null || !c.events.Exists(e => e.id == eventId) || c.characters.Count != o.characters.Count || c.enemies.Count != o.enemies.Count || c.stages.Count != o.stages.Count || c.stories.Count < o.stories.Count || c.weapons.Count != o.weapons.Count)
            { EditorUtility.DisplayDialog("Event Maker", "The event couldn't be written safely, so nothing was changed.", "OK"); return false; }
            Backup(old);
            File.WriteAllText(ContentPath, next);
            AssetDatabase.ImportAsset(ContentPath);
            ContentGenerator.BuildEvent(db, eventId);
            return true;
        }

        static void Backup(string text)
        {
            string dir = "Library/AetherweaveBackups";
            Directory.CreateDirectory(dir);
            File.WriteAllText(dir + "/default_content_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".json", text);
        }

        // ---------- 2. check and save ----------

        static EventData CheckGUI(GameDatabase db, EventData ev)
        {
            var list = db.events.FindAll(e => e != null);
            if (list.Count == 0) { EditorGUILayout.HelpBox("No events yet. Plan one in the first tab.", MessageType.Info); return null; }
            if (picked == null || !list.Contains(picked)) picked = ev != null && list.Contains(ev) ? ev : list[0];
            EditorGUILayout.BeginHorizontal();
            picked = list[EditorGUILayout.Popup("Event", list.IndexOf(picked), LabUtil.Names(list, e => e.displayName))];
            bool edit = GUILayout.Button("Edit in the Events tab", GUILayout.Width(180));
            EditorGUILayout.EndHorizontal();
            var x = picked;

            Art(db, x);

            var problems = EventPlan.Check(x);
            if (!string.IsNullOrEmpty(x.needStage) && !db.stages.Exists(s => s != null && s.id == x.needStage)) problems.Add("It opens after stage " + x.needStage + ", which doesn't exist, so it would never open.");
            LabUtil.Header(problems.Count == 0 ? "Ready: nothing is missing" : "To do (" + problems.Count + ")");
            foreach (var s in problems) EditorGUILayout.LabelField("•  " + s, LabUtil.Wrap);

            LabUtil.Header("Rewards and stamina");
            var r = EventPlan.Add(x); string cur = x.CurrencyNames + "";
            Line("Clearing everything once", r.clearStamina + " stamina, " + r.clearCurrency.ToString("N0") + " " + cur + ", " + r.clearTickets + " tickets" + (r.clearGems > 0 ? ", " + r.clearGems + " gems" : ""));
            if (r.goalCurrency > 0) Line("All the goals, once", r.goalCurrency.ToString("N0") + " " + cur);
            Line("Everything limited in the store", r.storeCost.ToString("N0") + " " + cur);
            Line("Best mission to repeat", r.bestMission + " (" + r.bestRate.ToString("0.0") + " per stamina)");
            float perDay = db.staminaRegenMinutes > 0 ? 1440f / db.staminaRegenMinutes : 0;
            Line("Stamina to buy it all", r.staminaToEmpty.ToString("N0") + (perDay > 0 ? ", about " + Mathf.CeilToInt(r.staminaToEmpty / perDay) + " days of natural stamina" : ""));
            var dawn = list.Find(e => e.id == "dawnfeather");
            if (dawn != null && dawn != x) { var d = EventPlan.Add(dawn); Line("Dawnfeather, to compare", d.staminaToEmpty.ToString("N0") + " stamina to buy it all, store " + d.storeCost.ToString("N0")); }

            Difficulty(db, x, dawn);

            LabUtil.Header("Briefs");
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Copy the art brief for Muse", GUILayout.Height(26))) Copy(EventPlan.ArtBrief(x, f => File.Exists(Root + "/" + f)));
            if (GUILayout.Button("Copy the writing brief for Claude", GUILayout.Height(26))) Copy(EventPlan.WritingBrief(x));
            EditorGUILayout.EndHorizontal();

            LabUtil.Header("Save");
            EditorGUILayout.LabelField("Changes in the Events tab and Story Lab work at once, but the next content update puts back what is in the content file. Save here so your changes stay.", LabUtil.Wrap);
            EditorGUI.BeginDisabledGroup(Application.isPlaying);
            if (GUILayout.Button("Save to content file", GUILayout.Height(32))) Save(db, x);
            EditorGUI.EndDisabledGroup();
            if (x.missions.Count > 0 && GUILayout.Button("Play the first mission (test)", GUILayout.Height(26))) LabUtil.PlayMission(x, x.missions[0]);
            return edit ? x : null;
        }

        [NoAutoStaticsCleanup] static EventData picked, tested;
        [NoAutoStaticsCleanup] static readonly List<string[]> levels = new List<string[]>();

        /// <summary>Plays every battle many times with the starting team and shows the hero level each one needs, beside Dawnfeather's.</summary>
        static void Difficulty(GameDatabase db, EventData x, EventData dawn)
        {
            LabUtil.Header("Difficulty");
            EditorGUILayout.LabelField("Plays each battle with the five starting heroes (no gear, no Ascension) and finds the hero level they need to win 8 times in 10. Compare it with Dawnfeather's; heroes stop at level " + db.battle.maxLevel + ".", LabUtil.Wrap);
            if (GUILayout.Button("Test the difficulty", GUILayout.Width(200), GUILayout.Height(26)))
            {
                levels.Clear(); tested = x;
                var a = x.missions.FindAll(m => m != null && m.kind != EventMissionKind.Story);
                var b = dawn != null && dawn != x ? dawn.missions.FindAll(m => m != null && m.kind != EventMissionKind.Story) : new List<EventMission>();
                try
                {
                    for (int i = 0; i < a.Count; i++)
                    {
                        EditorUtility.DisplayProgressBar("Testing " + x.displayName, a[i].displayName, i / (float)a.Count);
                        int n = EventPlan.LevelNeeded(a[i].stage, db.Character, db.battle), d = i < b.Count ? EventPlan.LevelNeeded(b[i].stage, db.Character, db.battle) : 0;
                        string note = n == 0 ? "can't be tested" : n > db.battle.maxLevel + 5 ? "TOO HARD: lower its level or swap enemies" : d > 0 && n > d + 8 ? "much harder than Dawnfeather's" : "";
                        var tr = EventPlan.Try(a[i], db.Character, db.battle);
                        if (tr != null) note = "at level " + Mathf.Min(db.battle.maxLevel, a[i].stage.level + 1) + ": wins " + tr[0] + "% in " + tr[3] + " rounds, nobody down " + tr[1] + "%" + (EventGoals.Has(a[i]) ? ", \"" + EventGoals.Text(a[i].goal) + "\" " + tr[2] + "%" : "") + (note != "" ? "   " + note : "");
                        levels.Add(new[] { a[i].displayName, n > 60 ? "over 60" : n.ToString(), d == 0 ? "" : d > 60 ? "over 60" : d.ToString(), note });
                    }
                }
                finally { EditorUtility.ClearProgressBar(); }
            }
            if (tested != x) return;
            foreach (var r in levels) Line(r[0], "level " + r[1] + (r[2] != "" ? "   (Dawnfeather " + r[2] + ")" : "") + (r[3] != "" ? "   " + r[3] : ""));
        }

        static void Line(string a, string b) { EditorGUILayout.LabelField(a, b, LabUtil.Wrap); }
        static void Copy(string s) { EditorGUIUtility.systemCopyBuffer = s; EditorUtility.DisplayDialog("Copied", "The brief is on the clipboard. Paste it into your chat.\n\n" + (s.Length > 500 ? s.Substring(0, 500) + "…" : s), "OK"); }

        /// <summary>The two pictures every event needs. Drop them in by name and press Use it.</summary>
        static void Art(GameDatabase db, EventData x)
        {
            LabUtil.Header("Its own pictures");
            string icon = Root + "/Art/Items/item_" + EventPlan.Slug(x.currencyName) + ".png", bg = Root + "/Art/Backgrounds/bg_" + x.id + ".png";
            Picture("Currency", icon, x.currencyIcon, () => { x.currencyIcon = ContentGenerator.LoadSprite(icon); LabUtil.Dirty(x); });
            Picture("Background", bg, x.background, () =>
            {
                var s = ContentGenerator.LoadSprite(bg); var was = x.background;
                var n = db.backgrounds.Find(b => b != null && b.key == x.id);
                if (n == null) db.backgrounds.Add(new NamedSprite { key = x.id, sprite = s }); else n.sprite = s;
                x.background = s;
                foreach (var m in x.missions) if (m != null && m.stage != null && (m.stage.background == was || m.stage.background == null)) { m.stage.background = s; LabUtil.Dirty(m.stage); }
                foreach (var sc in EventPlan.ScenesOf(x)) if (sc.background == was || sc.background == null) { sc.background = s; LabUtil.Dirty(sc); }
                LabUtil.Dirty(x); LabUtil.Dirty(db);
            });
        }

        static void Picture(string what, string path, Sprite now, Action use)
        {
            bool there = File.Exists(path), used = there && now != null && AssetDatabase.GetAssetPath(now) == path;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField((used ? "✓  " : "○  ") + what, used ? "using " + Path.GetFileName(path) : there ? Path.GetFileName(path) + " is ready to use" : (now != null ? "using a shared picture for now. " : "none. ") + "Its own goes in " + path, LabUtil.Wrap);
            if (there && !used && GUILayout.Button("Use it", GUILayout.Width(80))) use();
            EditorGUILayout.EndHorizontal();
        }

        static string FileName(UnityEngine.Object o)
        {
            string path = o != null ? AssetDatabase.GetAssetPath(o) : "";
            return string.IsNullOrEmpty(path) ? "" : Path.GetFileNameWithoutExtension(path);
        }

        static string BackgroundKey(GameDatabase db, Sprite s)
        {
            if (s != null) foreach (var b in db.backgrounds) if (b != null && b.sprite == s) return b.key;
            return "";
        }

        static void Save(GameDatabase db, EventData x)
        {
            string text = File.ReadAllText(ContentPath);
            var c = JsonUtility.FromJson<ContentGenerator.JContent>(text);
            var old = c.events != null ? c.events.Find(e => e.id == x.id) : null;
            string next = text;
            foreach (var s in EventPlan.ScenesOf(x))
            {
                // only the event's own scenes: a borrowed hero episode or campaign scene stays as it is
                if (string.IsNullOrEmpty(s.id) || s.owner != null) continue;
                if (!s.id.StartsWith("ev_")) { if (c.stories.Exists(j => j.id == s.id)) continue; EditorUtility.DisplayDialog("Event Maker", "The scene \"" + s.title + "\" needs an id that starts with ev_ (Story Lab). Nothing was saved.", "OK"); return; }
                var os = c.stories.Find(j => j.id == s.id);
                next = EventPlan.Put(next, "stories", s.id, EventPlan.Json(EventPlan.From(s, b => BackgroundKey(db, b), os != null ? os.background : "")));
            }
            next = EventPlan.Put(next, "events", x.id, EventPlan.Json(EventPlan.From(x, old, FileName, b => BackgroundKey(db, b))));
            if (Write(db, text, next, x.id)) EditorUtility.DisplayDialog("Event Maker", x.displayName + " is saved to the content file.", "OK");
        }

        /// <summary>Takes a deleted event (and its own scenes) out of the content file, so an update doesn't bring it back.</summary>
        public static void Forget(EventData x)
        {
            if (x == null || !File.Exists(ContentPath)) return;
            string text = File.ReadAllText(ContentPath), next = EventPlan.Take(text, "events", x.id);
            if (next == text) return;
            foreach (var s in EventPlan.ScenesOf(x)) if (s.id != null && s.id.StartsWith("ev_" + x.id + "_")) next = EventPlan.Take(next, "stories", s.id);
            Backup(text);
            File.WriteAllText(ContentPath, next);
            AssetDatabase.ImportAsset(ContentPath);
        }
    }
}
