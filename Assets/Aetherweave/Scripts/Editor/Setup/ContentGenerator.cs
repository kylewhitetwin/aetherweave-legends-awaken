#pragma warning disable 0649
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// Builds every data asset (characters, enemies, stages, stories, effects, configs, the Game Database and the Main scene)
    /// from Content/default_content.json and the art and audio in the project. Runs once automatically on first open.
    /// </summary>
    [InitializeOnLoad]
    public static class ContentGenerator
    {
        const string Root = "Assets/Aetherweave";
        const string Data = Root + "/Data";
        const string DbPath = Root + "/Resources/GameDatabase.asset";
        const string ScenePath = Root + "/Scenes/Main.unity";
        /// <summary>Raise when default_content.json gains content that existing projects should pick up.</summary>
        public const int ContentVersion = 2;
        static readonly string[] ObsoleteEnemies = { "raider", "acolyte", "brute", "lurker", "sentinel", "gravemaw", "moloch", "nyx" };

        static ContentGenerator()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!File.Exists(Root + "/Content/default_content.json")) return;
                var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DbPath);
                if (db == null) { Generate(false); return; }
                if (db.contentVersion < ContentVersion && !SessionState.GetBool("aw.updateAsked", false))
                {
                    SessionState.SetBool("aw.updateAsked", true);
                    if (EditorUtility.DisplayDialog("Aetherweave content update",
                        "This version adds 8 monsters, heroes as campaign bosses, new stage cutscenes, the Defend shield effect, the Shop and the Interact room.\n\n" +
                        "Update now? Monsters, stages, stage cutscenes and the shop are rebuilt. Your heroes, hero stories, banners and battle rules are kept.",
                        "Update now", "Later"))
                        Update(true);
                }
            };
        }

        [MenuItem("Aetherweave/Setup/Apply Content Update", false, 102)]
        public static void UpdateMenu() { Update(true); }

        /// <summary>Adds the newest default content to an existing project without touching heroes, hero stories, banners or battle rules.</summary>
        public static void Update(bool interactive) { Generate(interactive, false); }

        // ---------- JSON shape ----------
        [Serializable] public class JChoice { public string text, reply; }
        [Serializable] public class JLine { public string kind, speaker, text, name; public List<JChoice> choices = new List<JChoice>(); }
        [Serializable] public class JStory { public string id, owner, title, background; public int episode; public List<JLine> lines = new List<JLine>(); }
        [Serializable] public class JChar { public string id, name, title, element, role, weapon, personality, quote, skillName, skillType, ultName, ultType; public int rarity; public bool limited; public float voicePitch; public List<string> tapLines = new List<string>(); }
        [Serializable] public class JEnemy { public string id, name, element, hero, trait, desc; public float hpMul, atkMul, defMul = 1, traitChance, traitPower; public int speed, tier = 1; public bool boss; }
        [Serializable] public class JWave { public List<string> enemies = new List<string>(); }
        [Serializable] public class JStage { public string id, name, intro, outro; public int chapter, level; public bool boss; public List<JWave> waves = new List<JWave>(); }
        [Serializable] public class JShopItem { public string id, name, desc, kind, section, currency, icon, slot, stat; public int price, amount = 1, dailyLimit, rarity = 3, value; }
        [Serializable] public class JShop { public int armorySlots = 6, refreshGems = 50, tonicXp = 400, treatBond = 60; public List<JShopItem> items = new List<JShopItem>(); public List<JShopItem> gear = new List<JShopItem>(); }
        [Serializable] public class JGreet { public string personality, morning, afternoon, evening, night; }
        [Serializable] public class JBanner { public string id, name, subtitle, image, featured5; public List<string> featured4 = new List<string>(); public bool limited; }
        [Serializable] public class JContent { public List<JChar> characters; public List<JEnemy> enemies; public List<JStage> stages; public List<string> chapters; public List<JGreet> greetings; public List<JStory> stories; public List<JBanner> banners; public JShop shop; }

        [MenuItem("Aetherweave/Setup/Generate Default Content", false, 100)]
        public static void GenerateMenu()
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameDatabase>(DbPath) != null;
            if (exists && !EditorUtility.DisplayDialog("Regenerate default content?",
                "This rebuilds characters, enemies, stages, stories, effects and configs from default_content.json and overwrites edits you made to those assets in the labs. Your own new assets are kept.", "Regenerate", "Cancel"))
                return;
            Generate(true);
        }

        [MenuItem("Aetherweave/Setup/Open Main Scene", false, 101)]
        public static void OpenScene()
        {
            if (File.Exists(ScenePath) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Sprite LoadSprite(string path)
        {
            if (!File.Exists(path)) return null;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null && (ti.textureType != TextureImporterType.Sprite || (AetherweaveImporter.NeedsReadable(path) && !ti.isReadable)))
            {
                AetherweaveImporter.ApplySettings(ti, path);
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static T Parse<T>(string s, T fallback) where T : struct
        {
            try { return (T)Enum.Parse(typeof(T), s, true); } catch (Exception) { return fallback; }
        }

        public static void Generate(bool interactive) { Generate(interactive, true); }

        /// <summary>
        /// Builds content from default_content.json. full = everything (first open, or the Regenerate menu).
        /// !full = an update: monsters, stages, stage cutscenes, the defend effect, the shop and backgrounds only.
        /// </summary>
        public static void Generate(bool interactive, bool full)
        {
            string json = File.ReadAllText(Root + "/Content/default_content.json");
            var c = JsonUtility.FromJson<JContent>(json);
            // Created one at a time (not inside StartAssetEditing), so each new folder is visible to the next check.
            foreach (var f in new[] { Data + "/Characters", Data + "/Enemies", Data + "/Stages", Data + "/Stories/Episodes", Data + "/Stories/Stages", Data + "/Effects", Root + "/Resources", Root + "/Scenes" }) Folder(f);
            AssetDatabase.Refresh();

            var db = Asset<GameDatabase>(DbPath);
            if (db.characters.Count == 0) full = true;
            var battle = Asset<BattleConfig>(Data + "/BattleConfig.asset");
            var gacha = Asset<GachaConfig>(Data + "/GachaConfig.asset");
            var shop = Asset<ShopConfig>(Data + "/ShopConfig.asset");
            db.battle = battle; db.gacha = gacha; db.shop = shop;

            // backgrounds, icons, key art, audio
            db.backgrounds.Clear();
            foreach (var k in new[] { "ruins", "sky", "dawn", "dusk", "night", "camp", "home" })
                db.backgrounds.Add(new NamedSprite { key = k, sprite = LoadSprite(Root + "/Art/Backgrounds/bg_" + k + ".png") });
            db.interactBackground = LoadSprite(Root + "/Art/Backgrounds/bg_home.png");
            var elements = (Element[])Enum.GetValues(typeof(Element));
            db.elementIcons = new Sprite[elements.Length];
            foreach (var e in elements) db.elementIcons[(int)e] = LoadSprite(Root + "/Art/Icons/el_" + e.ToString().ToLowerInvariant() + ".png");
            db.keyArt = LoadSprite(Root + "/Art/KeyArt/keyart.jpg");
            db.homeMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/music_home.wav");
            db.battleMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/music_battle.wav");
            db.storyMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/music_story.wav");
            db.sounds.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio/SFX" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                string key = Path.GetFileNameWithoutExtension(p).Replace("sfx_", "");
                db.sounds.Add(new SoundEntry { key = key, clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p), volume = key == "blip" ? 0.5f : key == "click" ? 0.6f : 1f });
            }

            // effects
            var skillFx = new Dictionary<Element, BattleEffect>();
            var ultFx = new Dictionary<Element, BattleEffect>();
            if (full) db.effects.Clear();
            foreach (var e in elements)
            {
                var s = Asset<BattleEffect>(Data + "/Effects/" + e + "Burst.asset");
                var u = Asset<BattleEffect>(Data + "/Effects/" + e + "Cataclysm.asset");
                if (full)
                {
                    s.displayName = e + " Burst"; s.color = ElementInfo.Color(e); s.burstScale = 1.4f; s.duration = 0.5f; s.particles = 10; s.screenShake = 0.25f; s.screenFlash = false; s.soundKey = "skill";
                    u.displayName = e + " Cataclysm"; u.color = ElementInfo.Color(e); u.burstScale = 2.4f; u.duration = 0.7f; u.particles = 22; u.screenShake = 0.8f; u.screenFlash = false; u.soundKey = "hit";
                    EditorUtility.SetDirty(s); EditorUtility.SetDirty(u);
                }
                skillFx[e] = s; ultFx[e] = u;
                if (!db.effects.Contains(s)) db.effects.Add(s);
                if (!db.effects.Contains(u)) db.effects.Add(u);
            }
            bool newDefend = AssetDatabase.LoadAssetAtPath<BattleEffect>(Data + "/Effects/DefendShield.asset") == null;
            var defend = Asset<BattleEffect>(Data + "/Effects/DefendShield.asset");
            if (full || newDefend)
            {
                defend.displayName = "Defend Shield"; defend.color = new Color(0.55f, 0.82f, 1f, 1f); defend.burstScale = 1.1f; defend.duration = 0.45f; defend.particles = 8;
                defend.screenShake = 0f; defend.screenFlash = false; defend.soundKey = "shield";
                defend.showAura = true; defend.auraShape = AuraShape.Bubble; defend.auraScale = 1.15f; defend.auraOpacity = 0.5f; defend.auraPulseSpeed = 1.6f; defend.auraPulseSize = 0.05f; defend.auraRim = true;
                EditorUtility.SetDirty(defend);
            }
            if (!db.effects.Contains(defend)) db.effects.Add(defend);
            if (battle.defendEffect == null) battle.defendEffect = defend;

            // characters
            if (full)
            {
                db.characters.Clear();
                foreach (var jc in c.characters)
                {
                    var ch = Asset<CharacterData>(Data + "/Characters/" + jc.id + ".asset");
                    ch.id = jc.id; ch.displayName = jc.name; ch.title = jc.title; ch.rarity = jc.rarity;
                    ch.element = Parse(jc.element, Element.Fire); ch.role = Parse(jc.role, Role.DPS); ch.weapon = jc.weapon;
                    ch.personality = Parse(jc.personality, Personality.Cool); ch.quote = jc.quote;
                    ch.portrait = LoadSprite(Root + "/Art/Portraits/" + jc.id + ".png");
                    ch.skill = new SkillData { name = jc.skillName, type = Parse(jc.skillType, SkillType.Strike), effect = skillFx[ch.element] };
                    ch.ultimate = new UltimateData { name = jc.ultName, type = Parse(jc.ultType, UltimateType.Nova), effect = ultFx[ch.element] };
                    ch.voicePitch = Mathf.Clamp(jc.voicePitch, 0.4f, 2f);
                    ch.tapLines = new List<string>(jc.tapLines);
                    ch.limited = jc.limited; ch.inGachaPool = true;
                    ch.costumes = new List<CostumeData> { new CostumeData { name = "Twilight Regalia", tint = new Color(0.72f, 0.8f, 1f, 1f), bondRequired = 3 } };
                    if (ch.rarity >= 4) ch.costumes.Add(new CostumeData { name = "Festival Whites", tint = new Color(1f, 0.93f, 0.78f, 1f), bondRequired = 5 });
                    ch.episodes = new List<StoryScene>();
                    EditorUtility.SetDirty(ch);
                    db.characters.Add(ch);
                }
            }

            // monsters and hero bosses
            var keep = new List<EnemyData>();
            foreach (var old in db.enemies)
            {
                if (old == null) continue;
                bool fromJson = false;
                foreach (var je in c.enemies) if (je.id == old.id) fromJson = true;
                if (!fromJson && Array.IndexOf(ObsoleteEnemies, old.id) < 0) keep.Add(old); // the user's own monsters stay
            }
            db.enemies.Clear();
            foreach (var je in c.enemies)
            {
                var e = Asset<EnemyData>(Data + "/Enemies/" + je.id + ".asset");
                e.id = je.id; e.displayName = je.name; e.element = Parse(je.element, Element.Fire); e.description = je.desc;
                e.tier = Mathf.Max(1, je.tier);
                e.hpMultiplier = je.hpMul; e.atkMultiplier = je.atkMul; e.defMultiplier = je.defMul > 0 ? je.defMul : 1f; e.speed = je.speed; e.isBoss = je.boss;
                e.trait = Parse(je.trait, MonsterTrait.None); e.traitChance = je.traitChance; e.traitPower = je.traitPower; e.weakenChance = 0f;
                e.bossHero = string.IsNullOrEmpty(je.hero) ? null : db.Character(je.hero);
                if (e.bossHero != null)
                {
                    e.portrait = e.bossHero.portrait;
                    e.tint = new Color(0.86f, 0.74f, 1f, 1f);
                    e.bossSkillName = e.bossHero.ultimate.name;
                    e.effect = e.bossHero.ultimate.effect != null ? e.bossHero.ultimate.effect : ultFx[e.element];
                }
                else
                {
                    e.portrait = LoadSprite(Root + "/Art/Enemies/" + je.id + ".png");
                    e.tint = Color.white;
                    e.bossSkillName = "Crushing Blow";
                    e.effect = skillFx[e.element];
                }
                EditorUtility.SetDirty(e);
                db.enemies.Add(e);
            }
            db.enemies.AddRange(keep);
            foreach (var id in ObsoleteEnemies)
            {
                string op = Data + "/Enemies/" + id + ".asset";
                if (AssetDatabase.LoadAssetAtPath<EnemyData>(op) != null) AssetDatabase.DeleteAsset(op);
            }

            // stories: everything on a full build; stage cutscenes only on an update
            if (full) db.stories.Clear();
            else db.stories.RemoveAll(st => st == null || (st.owner == null && st.id != null && st.id.StartsWith("stage_")));
            foreach (var js in c.stories)
            {
                bool episode = js.episode >= 0;
                if (episode && !full) continue;
                var s = Asset<StoryScene>(Data + "/Stories/" + (episode ? "Episodes/" : "Stages/") + js.id + ".asset");
                s.id = js.id; s.title = js.title; s.music = MusicTrack.Story;
                s.background = db.Background(js.background);
                s.owner = episode ? db.Character(js.owner) : null;
                s.lines = new List<StoryLine>();
                foreach (var jl in js.lines)
                {
                    var l = new StoryLine { kind = Parse(jl.kind, StoryLineKind.Say), text = jl.text, speakerNameOverride = jl.name, choices = new List<StoryChoice>() };
                    if (!string.IsNullOrEmpty(jl.speaker))
                    {
                        if (jl.speaker.StartsWith("enemy:")) l.enemySpeaker = db.Enemy(jl.speaker.Substring(6));
                        else l.speaker = db.Character(jl.speaker);
                    }
                    if (jl.choices != null) foreach (var jc in jl.choices) l.choices.Add(new StoryChoice { text = jc.text, reply = jc.reply });
                    s.lines.Add(l);
                }
                EditorUtility.SetDirty(s);
                db.stories.Add(s);
                if (episode && s.owner != null)
                {
                    while (s.owner.episodes.Count <= js.episode) s.owner.episodes.Add(null);
                    s.owner.episodes[js.episode] = s;
                    EditorUtility.SetDirty(s.owner);
                }
            }

            // stages
            db.stages.Clear();
            foreach (var jst in c.stages)
            {
                var st = Asset<StageData>(Data + "/Stages/Stage_" + jst.id + ".asset");
                st.id = jst.id; st.displayName = jst.name; st.chapter = jst.chapter; st.level = jst.level; st.isBoss = jst.boss;
                st.background = db.Background(jst.chapter == 0 ? "ruins" : "sky");
                st.waves = new List<EnemyWave>();
                foreach (var w in jst.waves)
                {
                    var wave = new EnemyWave();
                    foreach (var id in w.enemies) wave.enemies.Add(db.Enemy(id));
                    st.waves.Add(wave);
                }
                st.introScene = null; st.outroScene = null;
                foreach (var s in db.stories)
                {
                    if (s == null) continue;
                    if (!string.IsNullOrEmpty(jst.intro) && s.id == jst.intro) st.introScene = s;
                    if (!string.IsNullOrEmpty(jst.outro) && s.id == jst.outro) st.outroScene = s;
                }
                EditorUtility.SetDirty(st);
                db.stages.Add(st);
            }
            db.chapterNames = new List<string>(c.chapters);

            if (full)
            {
                db.greetings.Clear();
                foreach (var g in c.greetings)
                    db.greetings.Add(new PersonalityGreeting { personality = Parse(g.personality, Personality.Cool), morning = g.morning, afternoon = g.afternoon, evening = g.evening, night = g.night });

                gacha.banners.Clear();
                foreach (var jb in c.banners)
                {
                    var b = new BannerData { id = jb.id, name = jb.name, subtitle = jb.subtitle, limited = jb.limited, image = LoadSprite(Root + "/Art/KeyArt/" + jb.image + ".jpg") };
                    if (!string.IsNullOrEmpty(jb.featured5)) b.featured5 = db.Character(jb.featured5);
                    foreach (var f in jb.featured4) { var fc = db.Character(f); if (fc != null) b.featured4.Add(fc); }
                    gacha.banners.Add(b);
                }

                db.startingHeroes.Clear();
                foreach (var id in new[] { "pip", "bram", "hector", "rowan", "reyn" }) { var sc = db.Character(id); if (sc != null) db.startingHeroes.Add(sc); }
            }

            BuildShop(shop, c.shop, db);

            db.contentVersion = ContentVersion;
            EditorUtility.SetDirty(db); EditorUtility.SetDirty(battle); EditorUtility.SetDirty(gacha); EditorUtility.SetDirty(shop);
            AssetDatabase.SaveAssets();
            CreateScene();
            Debug.Log("[Aetherweave] " + (full ? "Default content generated: " : "Content updated: ") + db.characters.Count + " heroes, " + db.enemies.Count + " monsters and bosses, " + db.stages.Count + " stages, " + db.stories.Count + " story scenes, " + shop.items.Count + " shop items and " + shop.armory.Count + " armory pieces.");
            if (interactive) EditorUtility.DisplayDialog("Aetherweave", full ? "Default content generated. Open the Main scene and press Play." : "Content updated. Press Play to try the new monsters, bosses, Shop and Interact room.", "OK");
        }

        static void BuildShop(ShopConfig shop, JShop js, GameDatabase db)
        {
            if (js == null) return;
            shop.shopkeeper = db.Character("hildergrant");
            shop.shopName = "Wild Bazaar";
            shop.keeperLines = new List<string>
            {
                "Welcome, Weaver. Everything's for sale. Except me. Probably.",
                "Fresh stock in the Armory. Some of it is even legal.",
                "Feeling lucky? Tickets are on the Summoning shelf.",
                "Honey treats. Trust me, the big ones melt for these.",
                "Gold for gems, gems for gold. The house always wins. I am the house.",
            };
            shop.armorySlots = js.armorySlots; shop.refreshGems = js.refreshGems; shop.tonicXp = js.tonicXp; shop.treatBond = js.treatBond;
            shop.items = new List<ShopItem>();
            foreach (var j in js.items)
                shop.items.Add(new ShopItem
                {
                    id = j.id, displayName = j.name, description = j.desc, kind = Parse(j.kind, ShopItemKind.Gems), section = Parse(j.section, ShopSection.Supplies),
                    currency = Parse(j.currency, Currency.Gold), price = j.price, amount = Mathf.Max(1, j.amount), dailyLimit = j.dailyLimit,
                    icon = LoadSprite(Root + "/Art/Items/item_" + j.icon + ".png"), enabled = true
                });
            shop.armory = new List<ShopItem>();
            foreach (var j in js.gear)
                shop.armory.Add(new ShopItem
                {
                    id = j.id, displayName = j.name, description = j.rarity + "-star " + j.slot.ToLowerInvariant() + ".", kind = ShopItemKind.Gear, section = ShopSection.Armory,
                    currency = Parse(j.currency, Currency.Gold), price = j.price, amount = 1, slot = Parse(j.slot, GearSlot.Weapon), rarity = Mathf.Clamp(j.rarity, 3, 5),
                    stat = Parse(j.stat, StatKind.ATK), statValue = j.value, icon = LoadSprite(Root + "/Art/Items/item_" + j.icon + ".png"), enabled = true
                });
        }

        static void CreateScene()
        {
            if (File.Exists(ScenePath)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera");
            var camera = cam.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(16, 10, 28, 255);
            camera.orthographic = true;
            cam.tag = "MainCamera";
            cam.AddComponent<AudioListener>();
            new GameObject("Aetherweave").AddComponent<GameRoot>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
