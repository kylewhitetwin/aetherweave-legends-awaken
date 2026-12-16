using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Root of all game content. Lives at Resources/GameDatabase.asset.</summary>
    [CreateAssetMenu(menuName = "Aetherweave/Game Database", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        public string gameTitle = "Aetherweave";
        public string gameSubtitle = "Legends Awaken";
        public List<CharacterData> characters = new List<CharacterData>();
        public List<EnemyData> enemies = new List<EnemyData>();
        public List<StageData> stages = new List<StageData>();
        public List<string> chapterNames = new List<string>();
        public List<StoryScene> stories = new List<StoryScene>();
        public List<BattleEffect> effects = new List<BattleEffect>();
        public BattleConfig battle;
        public GachaConfig gacha;
        public ShopConfig shop;
        [Tooltip("Version of the default content this database was built from. Used to offer content updates.")]
        public int contentVersion;

        [Header("Art")]
        public Sprite keyArt;
        public List<NamedSprite> backgrounds = new List<NamedSprite>();
        public Sprite[] elementIcons = new Sprite[5];
        public Font titleFont;
        public Font bodyFont;

        [Header("Audio")]
        public AudioClip homeMusic;
        public AudioClip battleMusic;
        public AudioClip storyMusic;
        public List<SoundEntry> sounds = new List<SoundEntry>();

        [Header("Companion and stories")]
        public List<PersonalityGreeting> greetings = new List<PersonalityGreeting>();
        public int[] episodeBondRequirements = { 0, 2, 4 };
        public int storyFirstReadGems = 50;
        public int storyBondReward = 20;
        public int talkBond = 4;
        public int talksPerDay = 5;

        [Header("Interact")]
        [Tooltip("Background of the Interact room. Falls back to the 'home' background.")]
        public Sprite interactBackground;
        [Tooltip("Taps per hero per day that give hearts (bond).")]
        public int interactTapsPerDay = 3;
        [Tooltip("Bond points per heart. 100 points = one bond level.")]
        public int interactBondPerTap = 6;

        [Header("Economy")]
        public int startingGems = 4800;
        public int startingGold = 6000;
        public List<CharacterData> startingHeroes = new List<CharacterData>();
        public int dailyGems = 800;
        public int giftCost = 600;
        public int giftBond = 35;
        public int trainCostPerLevel = 250;

        public CharacterData Character(string id)
        {
            foreach (var c in characters) if (c != null && c.id == id) return c;
            return null;
        }

        public EnemyData Enemy(string id)
        {
            foreach (var e in enemies) if (e != null && e.id == id) return e;
            return null;
        }

        public StageData Stage(string id)
        {
            foreach (var s in stages) if (s != null && s.id == id) return s;
            return null;
        }

        public SoundEntry Sound(string key)
        {
            foreach (var s in sounds) if (s != null && s.key == key) return s;
            return null;
        }

        public Sprite Background(string key)
        {
            foreach (var b in backgrounds) if (b != null && b.key == key) return b.sprite;
            return backgrounds.Count > 0 ? backgrounds[0].sprite : null;
        }

        public Sprite ElementIcon(Element e)
        {
            int i = (int)e;
            return elementIcons != null && i < elementIcons.Length ? elementIcons[i] : null;
        }

        public string Greeting(Personality p, int hour)
        {
            foreach (var g in greetings)
            {
                if (g.personality != p) continue;
                if (hour >= 5 && hour < 12) return g.morning;
                if (hour < 17 && hour >= 12) return g.afternoon;
                if (hour >= 17 && hour < 21) return g.evening;
                return g.night;
            }
            return "Hello, Weaver.";
        }

        public string ChapterName(int i)
        {
            return i >= 0 && i < chapterNames.Count ? chapterNames[i] : "Chapter " + (i + 1);
        }
    }
}
