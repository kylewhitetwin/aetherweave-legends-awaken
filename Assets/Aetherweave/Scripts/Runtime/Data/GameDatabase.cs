using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>A gift code the player can redeem (Account.cs): what it gives and how much.</summary>
    [System.Serializable]
    public class RedeemCode
    {
        public string code = "CODE";
        public ShopItemKind kind = ShopItemKind.Gems;
        public int amount = 100;
    }

    /// <summary>Root of all game content. Lives at Resources/GameDatabase.asset.</summary>
    [CreateAssetMenu(menuName = "Aetherweave/Game Database", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        [Tooltip("Mail delivered once to every save (edit in Aetherweave > Labs > Mail Lab).")]
        public List<MailDef> mail = new List<MailDef>();
        public string gameTitle = "Sunweaver";
        [Tooltip("Title screen: logo art (optional), subtitle and background music.")]
        public Sprite titleLogo;
        public Sprite titleBackground;
        public string titleSubtitle = "Threads of Dawn";
        public AudioClip titleMusic;
        AudioClip titleOverride; bool titleLooked;
        /// <summary>The title screen's music: Resources/Music/title if present (Kyle's Suno Pro cover of Tools/music/themes.py title; overrides the slot), else the Title Music slot.</summary>
        public AudioClip TitleMusic
        {
            get
            {
                if (!titleLooked) { titleOverride = Resources.Load<AudioClip>("Music/title"); titleLooked = true; }
                return titleOverride != null ? titleOverride : titleMusic;
            }
        }
        public string gameSubtitle = "Threads of Dawn";
        public List<CharacterData> characters = new List<CharacterData>();
        /// <summary>Fighters who are only ever lent for a fight (Huemac at 11-27). They are kept out of characters on purpose: every
        /// hero list, pool, count, bond, farm and Hearth table walks characters or asks Character(id), so none of them can meet one.
        /// Only StageRules asks for them, by Lent(id).</summary>
        public List<CharacterData> lent = new List<CharacterData>();
        [System.NonSerialized] Dictionary<string, CharacterData> lentReady;

        /// <summary>A lend-only fighter by id (null: none), with his art: files in a Resources folder first (Lent/&lt;id&gt;_portrait and
        /// Lent/&lt;id&gt;_full, which may be in the PC-only Private folder), else the story picture the content update gave him.
        /// A copy, so the asset itself never points at a private file.</summary>
        public CharacterData Lent(string id)
        {
            if (string.IsNullOrEmpty(id) || lent == null) return null;
            CharacterData r;
            if (lentReady != null && lentReady.TryGetValue(id, out r) && r != null) return r;
            var src = lent.Find(x => x != null && x.id == id);
            if (src == null) return null;
            r = Instantiate(src);
            r.hideFlags = HideFlags.DontSave;
            var face = Resources.Load<Sprite>("Lent/" + id + "_portrait");
            var full = Resources.Load<Sprite>("Lent/" + id + "_full");
            if (face != null) r.portrait = face;
            if (full != null) { r.battleSprite = full; r.fullBody = new[] { full }; }
            // with a chibi set he doesn't need the full body to stand as his figure: the turn order and party card get his face instead
            if (ChibiSet.Load(id + "_chibi") != null) r.battleSprite = null;
            if (lentReady == null) lentReady = new Dictionary<string, CharacterData>();
            lentReady[id] = r;
            return r;
        }
        public List<EnemyData> enemies = new List<EnemyData>();
        public List<StageData> stages = new List<StageData>();
        public List<string> chapterNames = new List<string>();
        [Tooltip("The story so far, shown to returning players: before each chapter, then one more for after the last.")]
        [TextArea(2, 6)] public List<string> chapterRecaps = new List<string>();
        public List<StoryScene> stories = new List<StoryScene>();
        public List<BattleEffect> effects = new List<BattleEffect>();
        public BattleConfig battle;
        public GachaConfig gacha;
        public ShopConfig shop;
        [Tooltip("Limited events. The first active one is shown in the Events tab.")]
        public List<EventData> events = new List<EventData>();
        [Tooltip("Battle towers shown in the Events tab.")]
        public List<TowerData> towers = new List<TowerData>();
        public List<DungeonData> dungeons = new List<DungeonData>();
        [Tooltip("Every weapon in the game: signature weapons and general ones.")]
        public List<WeaponData> weapons = new List<WeaponData>();
        [Tooltip("Icons for relics, picked at random when a relic is made.")]
        public List<Sprite> relicIcons = new List<Sprite>();
        [Tooltip("Home menu icons: campaign, events, summon, heroes, team, shop, daily, background.")]
        public List<NamedSprite> menuIcons = new List<NamedSprite>();
        [Tooltip("Totem icons: hero, 3-star, 4-star, 5-star.")]
        public Sprite totemIcon, totem3Icon, totem4Icon, totem5Icon, fangIcon, moonglintIcon;
        [Tooltip("Fang Crystals for each day of the 7-day login calendar.")]
        public int[] loginFangs = { 3, 3, 4, 3, 3, 4, 6 };
        public int loginDay7Gems = 200;
        [Tooltip("Icons for each archetype, in Personality order: Cheerful, Stoic, Brooding, Fierce, Suave, Gracious, Honorable, Roguish.")]
        public Sprite[] personalityIcons = new Sprite[0];
        [Tooltip("Icons for the move-level items.")]
        public Sprite scrollIcon, tomeIcon;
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
        [Tooltip("Volume of the home (main menu) music, as a share of the music volume. The menu plays a little quieter.")]
        [Range(0f, 1f)] public float homeMusicVolume = 0.75f;
        [Tooltip("The Wild Bazaar's music. Empty: Resources/Music/shop_theme, else the home music.")]
        public AudioClip shopMusic;
        [Tooltip("Battle music. Resources/Music/battle (the owner's track, kept out of git) plays instead when it's there.")]
        public AudioClip battleMusic;
        AudioClip battleOverride; bool battleLooked;
        /// <summary>The battle music: Resources/Music/battle if present (overrides the slot, like the home music), else the Battle Music slot.</summary>
        public AudioClip BattleMusic
        {
            get
            {
                if (!battleLooked) { battleOverride = Resources.Load<AudioClip>("Music/battle"); battleLooked = true; }
                return battleOverride != null ? battleOverride : battleMusic;
            }
        }
        [Tooltip("Campaign battle music by chapter (an empty slot uses Battle Music).")]
        public List<AudioClip> chapterBattleMusic = new List<AudioClip>();
        [Tooltip("Music for campaign boss stages and trial battles. Resources/Music/boss (the owner's track) plays instead when it's there.")]
        public AudioClip bossMusic;
        AudioClip bossOverride; bool bossLooked;
        /// <summary>The boss music: Resources/Music/boss if present (overrides the slot, like the battle music), else the Boss Music slot.</summary>
        public AudioClip BossMusic
        {
            get
            {
                if (!bossLooked) { bossOverride = Resources.Load<AudioClip>("Music/boss"); bossLooked = true; }
                return bossOverride != null ? bossOverride : bossMusic;
            }
        }
        /// <summary>A chapter's battle music (0 = Chapter 1): its slot, else the battle music. The generated placeholders
        /// (music_battle_ch2 to ch5) give way to the owner's battle track when there is one (owner, 27 Dec).</summary>
        public AudioClip ChapterMusic(int chapter)
        {
            var c = chapter >= 0 && chapter < chapterBattleMusic.Count ? chapterBattleMusic[chapter] : null;
            if (c == null || c == battleMusic) return BattleMusic;
            var own = BattleMusic;
            return own != battleMusic && c.name.StartsWith("music_battle_ch") ? own : c;
        }

        /// <summary>The music for a campaign stage: the boss theme on boss stages, else the chapter's theme.</summary>
        public AudioClip StageMusic(StageData s)
        {
            if (s == null) return null;
            if (s.isBoss && BossMusic != null) return BossMusic;
            return ChapterMusic(s.chapter);
        }
        public AudioClip storyMusic;
        [Tooltip("The lodge's music (Interact screens). Empty: Resources/Music/lodge, else the home music.")]
        public AudioClip lodgeMusic;
        [Tooltip("The summon screen's music. Empty: Resources/Music/summon, else the home music.")]
        public AudioClip summonMusic;
        [Tooltip("The campaign screen's music. Empty: Resources/Music/campaign, else the home music.")]
        public AudioClip campaignMusic;
        AudioClip lodgeFallback, summonFallback, campaignFallback, homeOverride;
        bool homeLooked;
        /// <summary>The home (main menu) music: Resources/Music/home when that file exists (the owner's track, kept out of git), else the slot above.</summary>
        public AudioClip HomeMusic
        {
            get
            {
                if (!homeLooked) { homeOverride = Resources.Load<AudioClip>("Music/home"); homeLooked = true; }
                return homeOverride != null ? homeOverride : homeMusic;
            }
        }
        /// <summary>The lodge's music: the slot above, else Resources/Music/lodge (our own, from Tools/music/themes.py), else null (home music).</summary>
        public AudioClip LodgeMusic { get { return ScreenMusic(lodgeMusic, ref lodgeFallback, "lodge"); } }
        /// <summary>The summon screen's music: the slot above, else Resources/Music/summon (our own, from Tools/music/themes.py), else null (home music).</summary>
        public AudioClip SummonMusic { get { return ScreenMusic(summonMusic, ref summonFallback, "summon"); } }
        /// <summary>The campaign screen's music: the slot above, else Resources/Music/campaign (our own, from Tools/music/themes.py), else null (home music).</summary>
        public AudioClip CampaignMusic { get { return ScreenMusic(campaignMusic, ref campaignFallback, "campaign"); } }

        static AudioClip ScreenMusic(AudioClip slot, ref AudioClip cache, string resource)
        {
            if (slot != null) return slot;
            if (cache == null) cache = Resources.Load<AudioClip>("Music/" + resource);
            return cache;
        }
        public List<SoundEntry> sounds = new List<SoundEntry>();

        [Header("Companion and stories")]
        public List<PersonalityGreeting> greetings = new List<PersonalityGreeting>();
        public int[] episodeBondRequirements = { 0, 2, 4, 6, 8, 10 };   // owner, 21 Dec: six bond stories, the last (the finale) at Bond 10
        [Tooltip("Act 2 starts once this stage is cleared (the end of Act 1): bonds 6-10 open for every hero who isn't a child.")]
        public string act2StartsAfter = "11-30";   // the last stage of Act 1 (Chapter XI, the siege, ends at 11-30)
        [Tooltip("Act 2 ends once this stage is cleared. Empty until Act 2's last stage exists: scenes that wait for it stay locked.")]
        public string act2EndsAfter = "";   // owner, 25 Dec: Aurelian's room scene (Tezca crowned) waits for it
        public int storyFirstReadGems = 30;
        public int storyBondReward = 20;
        public int talkBond = 4;
        public int talksPerDay = 5;

        [Header("Stamina and account")]
        [Tooltip("Maximum stamina at account level 1. Story (campaign) missions never cost stamina.")]
        public int staminaBase = 80;
        [Tooltip("Extra maximum stamina per account level.")]
        public int staminaPerLevel = 2;
        [Tooltip("Minutes to regain one stamina.")]
        public float staminaRegenMinutes = 4f;
        [Tooltip("Overflow: how many days stamina keeps refilling past the maximum. 0 = it stops at full.")]
        public float staminaOverflowDays = 14f;
        [Tooltip("Overflow refills this many times slower than the normal bar.")]
        public float staminaOverflowSlow = 2f;
        [Tooltip("Gem price of a full stamina refill.")]
        public int staminaRefillGems = 100;   // was 40, three a day: spent in an event a refill earned back more than it cost (Kyle, 31 Dec)
        public int staminaRefillsPerDay = 1;
        [Tooltip("Account EXP needed for level 2. Each level needs this much more.")]
        public int accountXpBase = 100;
        public int accountXpStep = 25;
        public int maxAccountLevel = 60;
        public List<RedeemCode> redeemCodes = new List<RedeemCode>();

        [Header("Interact")]
        [Tooltip("Background of the Interact room. Falls back to the 'home' background.")]
        public Sprite interactBackground;
        [Tooltip("Hearts (bond taps) a single hero can give per day.")]
        public int interactTapsPerDay = 5;
        [Tooltip("Hearts per day shared by all heroes together.")]
        public int interactDailyTotal = 15;
        [Tooltip("Bond points per heart. 100 points = one bond level.")]
        public int interactBondPerTap = 6;

        [Header("Economy")]
        public int startingGems = 3000;
        public int startingGold = 600;   // ÷10 with cacao beans (owner, 26 Dec)
        public List<CharacterData> startingHeroes = new List<CharacterData>();
        public int dailyGems = 200;   // Kyle, 30 Dec: was 300; the login gives one more Fang Crystal a day instead
        public int giftCost = 60;
        public int giftBond = 35;
        public int trainCostPerLevel = 25;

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

        [Header("Bonus stories")]
        [Tooltip("Free extra stories for heroes who were campaign bosses. Each opens when its stage is first cleared, with no bond needed.")]
        public List<BonusStory> bonusStories = new List<BonusStory>();

        public BonusStory Bonus(CharacterData c)
        {
            foreach (var b in bonusStories) if (b != null && b.hero == c) return b;
            return null;
        }

        public StoryScene Story(string id)
        {
            foreach (var s in stories) if (s != null && s.id == id) return s;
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

        public Sprite MenuIcon(string key)
        {
            foreach (var m in menuIcons) if (m != null && m.key == key) return m.sprite;
            return null;
        }

        public WeaponData Weapon(string id)
        {
            foreach (var w in weapons) if (w != null && w.id == id) return w;
            return null;
        }

        public WeaponData Signature(CharacterData c)
        {
            foreach (var w in weapons) if (w != null && w.signatureOwner == c) return w;
            return null;
        }

        public EventData ActiveEvent
        {
            // several can run at once: the one that opened last. A small event has no currency or store, so it is never this one
            get
            {
                EventData best = null;
                foreach (var e in events)
                    if (e != null && e.active && !e.IsSmall && (Game.Save == null || EventSys.Open(e)) && (best == null || string.CompareOrdinal(e.startDate ?? "", best.startDate ?? "") > 0)) best = e;
                return best;
            }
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

        /// <summary>His four greetings (morning, afternoon, evening, night): his own set if he has one, else his personality's.</summary>
        public string[] Greetings(CharacterData c)
        {
            if (c == null) return null;
            if (c.greetings != null && c.greetings.Count >= 4) return new[] { c.greetings[0], c.greetings[1], c.greetings[2], c.greetings[3] };
            foreach (var g in greetings)
                if (g.personality == c.personality) return new[] { g.morning, g.afternoon, g.evening, g.night };
            return null;
        }

        /// <summary>His greeting for this hour (morning 5-12, afternoon 12-17, evening 17-21, night).</summary>
        public string Greeting(CharacterData c, int hour)
        {
            var g = Greetings(c);
            if (g == null) return "Hello, Weaver.";
            int i = hour >= 5 && hour < 12 ? 0 : hour >= 12 && hour < 17 ? 1 : hour >= 17 && hour < 21 ? 2 : 3;
            return g[i] ?? "Hello, Weaver.";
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
