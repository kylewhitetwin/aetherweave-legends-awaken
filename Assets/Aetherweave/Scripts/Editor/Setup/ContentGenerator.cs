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

        static ContentGenerator()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (AssetDatabase.LoadAssetAtPath<GameDatabase>(DbPath) != null) return;
                if (!File.Exists(Root + "/Content/default_content.json")) return;
                Generate(false);
            };
        }

        // ---------- JSON shape ----------
        [Serializable] public class JChoice { public string text, reply; }
        [Serializable] public class JLine { public string kind, speaker, text; public List<JChoice> choices = new List<JChoice>(); }
        [Serializable] public class JStory { public string id, owner, title, background; public int episode; public List<JLine> lines = new List<JLine>(); }
        [Serializable] public class JChar { public string id, name, title, element, role, weapon, personality, quote, skillName, skillType, ultName, ultType; public int rarity; public bool limited; public float voicePitch; public List<string> tapLines = new List<string>(); }
        [Serializable] public class JEnemy { public string id, name, element; public float hpMul, atkMul; public int speed; public bool boss; }
        [Serializable] public class JWave { public List<string> enemies = new List<string>(); }
        [Serializable] public class JStage { public string id, name, intro; public int chapter, level; public bool boss; public List<JWave> waves = new List<JWave>(); }
        [Serializable] public class JGreet { public string personality, morning, afternoon, evening, night; }
        [Serializable] public class JBanner { public string id, name, subtitle, image, featured5; public List<string> featured4 = new List<string>(); public bool limited; }
        [Serializable] public class JContent { public List<JChar> characters; public List<JEnemy> enemies; public List<JStage> stages; public List<string> chapters; public List<JGreet> greetings; public List<JStory> stories; public List<JBanner> banners; }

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

        public static void Generate(bool interactive)
        {
            string json = File.ReadAllText(Root + "/Content/default_content.json");
            var c = JsonUtility.FromJson<JContent>(json);
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var f in new[] { Data + "/Characters", Data + "/Enemies", Data + "/Stages", Data + "/Stories/Episodes", Data + "/Stories/Stages", Data + "/Effects", Root + "/Resources", Root + "/Scenes" }) Folder(f);
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();

            var db = Asset<GameDatabase>(DbPath);
            var battle = Asset<BattleConfig>(Data + "/BattleConfig.asset");
            var gacha = Asset<GachaConfig>(Data + "/GachaConfig.asset");
            db.battle = battle; db.gacha = gacha;

            // backgrounds, icons, key art, audio
            db.backgrounds.Clear();
            foreach (var k in new[] { "ruins", "sky", "dawn", "dusk", "night", "camp" })
                db.backgrounds.Add(new NamedSprite { key = k, sprite = LoadSprite(Root + "/Art/Backgrounds/bg_" + k + ".png") });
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
            db.effects.Clear();
            var skillFx = new Dictionary<Element, BattleEffect>();
            var ultFx = new Dictionary<Element, BattleEffect>();
            foreach (var e in elements)
            {
                var s = Asset<BattleEffect>(Data + "/Effects/" + e + "Burst.asset");
                s.displayName = e + " Burst"; s.color = ElementInfo.Color(e); s.burstScale = 1.4f; s.duration = 0.5f; s.particles = 10; s.screenShake = 0.25f; s.screenFlash = false; s.soundKey = "skill";
                EditorUtility.SetDirty(s); skillFx[e] = s; db.effects.Add(s);
                var u = Asset<BattleEffect>(Data + "/Effects/" + e + "Cataclysm.asset");
                u.displayName = e + " Cataclysm"; u.color = ElementInfo.Color(e); u.burstScale = 2.4f; u.duration = 0.7f; u.particles = 22; u.screenShake = 0.8f; u.screenFlash = false; u.soundKey = "hit";
                EditorUtility.SetDirty(u); ultFx[e] = u; db.effects.Add(u);
            }

            // enemies
            db.enemies.Clear();
            foreach (var je in c.enemies)
            {
                var e = Asset<EnemyData>(Data + "/Enemies/" + je.id + ".asset");
                e.id = je.id; e.displayName = je.name; e.element = Parse(je.element, Element.Fire);
                e.hpMultiplier = je.hpMul; e.atkMultiplier = je.atkMul; e.speed = je.speed; e.isBoss = je.boss;
                e.portrait = LoadSprite(Root + "/Art/Enemies/" + je.id + ".png");
                e.bossSkillName = je.id == "nyx" ? "Hollow Eclipse" : je.id == "moloch" ? "Brass Inferno" : je.id == "gravemaw" ? "Ashen Cleave" : "Crushing Blow";
                e.weakenChance = je.id == "acolyte" ? 0.35f : 0f;
                e.effect = skillFx[e.element];
                EditorUtility.SetDirty(e);
                db.enemies.Add(e);
            }

            // characters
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

            // stories
            db.stories.Clear();
            foreach (var js in c.stories)
            {
                bool episode = js.episode >= 0;
                var s = Asset<StoryScene>(Data + "/Stories/" + (episode ? "Episodes/" : "Stages/") + js.id + ".asset");
                s.id = js.id; s.title = js.title; s.music = MusicTrack.Story;
                s.background = db.Background(js.background);
                s.owner = episode ? db.Character(js.owner) : null;
                s.lines = new List<StoryLine>();
                foreach (var jl in js.lines)
                {
                    var l = new StoryLine { kind = Parse(jl.kind, StoryLineKind.Say), text = jl.text, choices = new List<StoryChoice>() };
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
                st.introScene = null;
                if (!string.IsNullOrEmpty(jst.intro)) foreach (var s in db.stories) if (s.id == jst.intro) st.introScene = s;
                EditorUtility.SetDirty(st);
                db.stages.Add(st);
            }
            db.chapterNames = new List<string>(c.chapters);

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

            EditorUtility.SetDirty(db); EditorUtility.SetDirty(battle); EditorUtility.SetDirty(gacha);
            AssetDatabase.SaveAssets();
            CreateScene();
            Debug.Log("[Aetherweave] Default content generated: " + db.characters.Count + " heroes, " + db.enemies.Count + " enemies, " + db.stages.Count + " stages, " + db.stories.Count + " story scenes.");
            if (interactive) EditorUtility.DisplayDialog("Aetherweave", "Default content generated. Open the Main scene and press Play.", "OK");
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
