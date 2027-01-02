using System;
using System.Collections.Generic;

namespace Aetherweave
{
    [Serializable]
    public class HeroSave
    {
        public string id;
        public int level = 1, xp, awakening, bond, bondPoints, costume;
        /// <summary>Battles won with him in the team (counted since 1 Jan 2027): who fought beside you most comes to your birthday party.</summary>
        public int fights;
        /// <summary>Star tier reached by ascension (0 = the hero's birth rarity). A 3-star at its max rank becomes 4 (then 5),
        /// and its ascension rank (awakening) starts again at +0. See Ascension.Tier.</summary>
        public int stars;
        public string weapon = "", relic = "";
        public string petDate = "";
        public int petCount;
        public int atkLv = 1, skillLv = 1, ultLv = 1;

        public int MoveLevel(MoveKind k) { return Math.Max(1, k == MoveKind.Attack ? atkLv : k == MoveKind.Skill ? skillLv : ultLv); }
        public void SetMoveLevel(MoveKind k, int v) { if (k == MoveKind.Attack) atkLv = v; else if (k == MoveKind.Skill) skillLv = v; else ultLv = v; }
    }

    /// <summary>The form a hero with several forms (shifts) shows as: his card, and the form chosen on it.</summary>
    [Serializable]
    public class FormPick
    {
        public string card, form;
    }

    [Serializable]
    public class WeaponItem
    {
        public string uid, id;
        public int asc;
    }

    [Serializable]
    public class RelicItem
    {
        public string uid, name;
        public int rarity = 3, icon;
        /// <summary>mods[0] is the main effect (its value at +0); the rest are side effects.</summary>
        public List<StatMod> mods = new List<StatMod>();
        /// <summary>Relics overhaul (owner, 22 Dec 2026): type (RelicType), level +0..+5 and how often it was rerolled.
        /// typed is false on relics saved before the overhaul; Relics.Convert sets the type from the first effect.</summary>
        public bool typed;
        public int type, level, rerolls;
    }

    [Serializable]
    public class DungeonSave
    {
        public string date = "";
        public bool started, finished;
        public int cleared;
        public List<string> team = new List<string>();
        public List<float> hp = new List<float>();
        public List<float> energy = new List<float>();
        public List<int> blessings = new List<int>();
        public List<int> offer = new List<int>();
        public string relicUid = "";
    }

    /// <summary>The heroes who fought a stage's last clear (only for a stage another stage's excludeTeamOf names).</summary>
    [Serializable]
    public class StageTeam
    {
        public string id;
        public List<string> heroes = new List<string>();
    }

    [Serializable]
    public class TeamPreset
    {
        public string name = "";
        public List<string> members = new List<string>();
        /// <summary>The preset's formation (Formation as a number: 0 Shield Wall, 1 Arrow Line).</summary>
        public int formation;
    }

    [Serializable]
    public class TowerSave
    {
        public string id;
        public int cleared;
    }

    [Serializable]
    public class PurchaseCount
    {
        public string id;
        public int count;
    }

    [Serializable]
    public class EventSave
    {
        public string id;
        public int currency, bestScore;
        /// <summary>The event's game: rounds played, and whether one was ever finished (scenes that wait for it).</summary>
        public int miniPlays;
        public bool miniDone;
        /// <summary>A game with levels: how many were finished in order, and the best score on each.</summary>
        public int miniLevel;
        public List<int> miniBest = new List<int>();
        public List<string> cleared = new List<string>();
        public List<string> firstClaimed = new List<string>();
        public List<PurchaseCount> bought = new List<PurchaseCount>();
        public List<int> miniClaimed = new List<int>();
        /// <summary>Goals reached, "mission:0" to "mission:2" (EventGoals).</summary>
        public List<string> goals = new List<string>();
    }

    [Serializable]
    public class PitySave
    {
        public string bannerId;
        public int pity5, pity4;
        public bool guaranteed;
        /// <summary>Standard banner: the wishlisted 5-star's id (null = none). Each 5-star is 50% the wish; lose once and the next one is (`guaranteed`).</summary>
        public string wish;
        /// <summary>Standard banner: summons made here since the choice letter began (20 Dec); every 300th brings a 5-Star Choice Letter.</summary>
        public int pulls;
        /// <summary>Banners that mix in weapons: a 4-star weapon makes the next 4-star a hero.</summary>
        public bool next4Hero;
    }

    /// <summary>Your matches at the Great Ball Court (BallCourt): against this hero (card id), and side by side with him.</summary>
    [Serializable]
    public class CourtScore
    {
        public string id; public int won, lost, withWon, withLost; public bool ring;
    }

    /// <summary>A fish in your fish book (Fishing): how many you have kept, how many you ever caught, and the biggest in cm.</summary>
    [Serializable]
    public class FishLog
    {
        public string id; public int have, total, best;
    }

    /// <summary>What you have noticed at Liar's Beans (LiarsBeans) about a hero (card id): how often he had little (none or one) or more under his cup, when his habit showed and when it didn't.</summary>
    [Serializable]
    public class BeanNote
    {
        public string id; public int habitLow, habitHigh, calmLow, calmHigh;
    }

    /// <summary>One of Thirsty Garden's gardens (from 0): its water is through and the pond waits, or it has been finished.</summary>
    [Serializable]
    public class GardenSave
    {
        public int n; public bool watered, done;
    }

    /// <summary>A picture of Nilo's Mural (NilosMural): a 1 for each painted patch and a 0 for the others, until it is done.</summary>
    [Serializable]
    public class MuralSave
    {
        public string id, painted; public bool done;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int gems, gold;
        public List<HeroSave> heroes = new List<HeroSave>();
        public List<string> team = new List<string>();
        /// <summary>The team's formation (Formation as a number: 0 Shield Wall 3 front + 2 back, 1 Arrow Line 2 front + 3 back).</summary>
        public int formation;
        public List<PitySave> pity = new List<PitySave>();
        public List<string> cleared = new List<string>();
        public List<string> readStories = new List<string>();
        /// <summary>Stories already shown to the player in a hero's Bonds tab, read or not: one that opens later is New (Kyle, 29 Dec).</summary>
        public List<string> storiesShown = new List<string>();
        public bool storiesShownSet;
        /// <summary>Lodge outing scenes watched to the end, "&lt;scene set&gt;:&lt;outing&gt;" (owner, 25 Dec: ticks and Scenes watched).</summary>
        public List<string> seenScenes = new List<string>();
        /// <summary>3D Lodge invitation choices, "hero/outing/n=answer" (n counts the choices in that scene from 1; answer 1 or 2). The latest play of a scene wins.</summary>
        public List<string> sceneChoices = new List<string>();
        /// <summary>Costumes the player owns, "hero id/costume id" (given by event rewards).</summary>
        public List<string> costumesOwned = new List<string>();
        public List<string> seenIntros = new List<string>();
        public List<string> history = new List<string>();
        /// <summary>Weapon ids from the Fangforge banner, newest first (up to 60). Shown in its Rates and history.</summary>
        public List<string> weaponHistory = new List<string>();
        public string lastDaily = "", talkDate = "", companion = "";
        public int talkCount;

        // shop and items
        public int tickets, tonics, treats;
        public string shopDate = "";
        public List<PurchaseCount> purchases = new List<PurchaseCount>();
        public int selectors, staminaDrinks;
        public List<PurchaseCount> boughtEver = new List<PurchaseCount>();

        // stamina and account
        public int stamina = -1;
        public long staminaStamp;
        /// <summary>True once staminaStamp counts in UTC ticks (23 Dec); older saves stored local time and are converted once.</summary>
        public bool staminaUtc;
        /// <summary>The wallet was divided by 10 when gold became cacao beans (owner, 26 Dec). New saves start with it set.</summary>
        public bool beansDeflated;
        /// <summary>The campaign this save's progress belongs to: 0 the old campaign, 2 the new two-act campaign (25 Dec).
        /// Older saves restart the story at 1-1 once, keep the features they had opened, and get a thank-you mail.</summary>
        public int campaign;
        /// <summary>Features opened in the old campaign, kept open after the story restarted (Feature names).</summary>
        public List<string> keptUnlocks = new List<string>();
        /// <summary>The latest local time this save has seen (ticks). Daily resets never go back before it, so setting the
        /// phone's clock back can't pay a day twice (owner, 23 Dec).</summary>
        public long latestSeen;
        public string refillDate = "";
        public int refillCount;
        public int accountXp, battlesWon, staminaSpent, summons;

        // stage star ratings (id = stage id, count = best stars 1-3) and daily missions
        public List<PurchaseCount> stageStars = new List<PurchaseCount>();
        public string missionDate = "";
        public int missionWinsStart, missionStaminaStart, missionClearsStart;
        public List<string> missionClaimed = new List<string>();
        public string playerName = "Weaver", title = "Last Weaver", created = "";
        public List<string> redeemed = new List<string>();
        public List<EventSave> events = new List<EventSave>();

        // move items, presets, towers
        public int scrolls, tomes;
        public List<TeamPreset> presets = new List<TeamPreset>();
        public int presetPage;
        public List<TowerSave> towers = new List<TowerSave>();

        // profile card
        public string avatar = "", cardBg = "dawn", signature = "", birthday = "";
        public int frame, accent;
        public List<string> favorites = new List<string>();
        public bool showBirthday = true, showRecords = true, showFavorites = true;

        // ascension, weapons, relics, rebates, login
        public List<PurchaseCount> totems = new List<PurchaseCount>();
        /// <summary>Shifts: the form each multi-form hero shows as (see Game.ActiveForm).</summary>
        public List<FormPick> formPicks = new List<FormPick>();
        public int totem3, totem4, totem5;
        public int spare3, spare4, spare5;   // of those, Totems from duplicates of fully ascended heroes: the Totem Hall trades these
        public int fangCrystals, moonglints, forgeRebate;
        public List<WeaponItem> weapons = new List<WeaponItem>();
        /// <summary>Armory: Forge Embers from melding weapons, and Temper Stones (stand-in duplicates) for 3-, 4- and 5-star weapons.</summary>
        public int forgeEmbers, temper3, temper4, temper5;
        public List<RelicItem> relics = new List<RelicItem>();
        public int itemCounter = 1;
        public PitySave weaponPity = new PitySave { bannerId = "weapon" };
        public string loginDate = "";
        public int loginDay;
        /// <summary>The daily gift's greeter (Greeter): who it is, the day he was picked, who has had his turn this round, and the
        /// heroes seen so far (a new one is next).</summary>
        public string greeter = "", greetDate = "";
        /// <summary>The player's last birthday that brought letters (yyyy-MM-dd), so changing the date doesn't bring them twice.</summary>
        public string lastBirthday = "";
        public List<string> greeted = new List<string>(), greetKnown = new List<string>();
        public string homeBg = "";
        public DungeonSave dungeon = new DungeonSave();
        public int migrated;
        /// <summary>1 once weapon ranks were doubled for the +10 cap (owner, 23 Dec; old +N became +2N, same power).</summary>
        public int weaponScale;
        /// <summary>1 once ranks are on the 20-rank climb.</summary>
        public int ascensionScale;
        /// <summary>Weekly Quests: lifetime counters (hero levels, forges, dungeon floors...), the Monday the week began,
        /// each counter where it stood then, and the chests opened this week.</summary>
        public List<PurchaseCount> stats = new List<PurchaseCount>();
        public string weekStart = "";
        public List<PurchaseCount> weekBase = new List<PurchaseCount>();
        public List<int> weekClaimed = new List<int>();
        /// <summary>1 once gems were rescaled for the 100-gem summon (old balances x0.625).</summary>
        public int economy;
        /// <summary>Hearts collected today across every hero (the daily pool), and the day they count for.</summary>
        public string heartDay = "";
        public int heartsToday;

        // Weaver's Path (the 7-day beginner missions) and the lifetime counters it checks
        public string pathStart = "";
        public List<string> pathClaimed = new List<string>();
        public bool pathFinal;
        /// <summary>Repeat campaign clears that paid gems today, and the day they count for.</summary>
        /// <summary>Banners whose trial battle has been won (the first win pays gems).</summary>
        /// <summary>The last day Home was opened (for the returning-player recap).</summary>
        public string lastSeen = "";
        public List<string> trialsDone = new List<string>();
        public List<StageTeam> stageTeams = new List<StageTeam>();   // Chapter XI's split teams (StageRules)
        public List<string> mapFinds = new List<string>();   // war room hidden finds already found (25 Dec): each once, never refilled
        public string repeatGemsDate = "", repeatFangsDate = "";
        /// <summary>Repeat campaign wins today that paid hero EXP (Kyle, 31 Dec: ten a day).</summary>
        public string repeatXpDate = "";
        public int repeatXpToday;
        public int repeatGemsToday;
        public int selectors4, heartsEver, shopBuys, loginsEver;

        // ---------- tutorial and unlocks ----------
        /// <summary>0: a save from before the tutorial (everything unlocked, no guidance). 1: plays the tutorial.</summary>
        public int tutorialVersion;
        public bool allUnlocked, tutorialSkipped, beginnerDone, freeForgeDone;
        /// <summary>The 4-star chosen for the beginner banner's tenth summon.</summary>
        public string beginnerPick = "";
        public List<string> tutDone = new List<string>();
        public List<string> unlockSeen = new List<string>();
        public List<MailSave> mail = new List<MailSave>();
        public List<string> mailDelivered = new List<string>();
        public List<string> liked = new List<string>();   // favourite heroes (sort first)
        public List<string> locked = new List<string>();  // heroes Auto team keeps in place
        // Chinampa Fields (Farm.cs): the plots, seeds/crops/dishes ("seed:maize", "crop:maize", "dish:atole"),
        // tending bond given today per hero, Jasper's daily seed, stamina items used today (drinks and Chileatole)
        public List<FarmPlot> farmPlots = new List<FarmPlot>();
        public List<PurchaseCount> farmItems = new List<PurchaseCount>();
        public List<PurchaseCount> farmBondToday = new List<PurchaseCount>();
        public string farmBondDay = "", farmJasperDay = "", staminaDay = "";
        public int staminaUses;
        public bool farmSeen;
        /// <summary>The farm's small daily things (Kyle, 29 Dec): the day they count for, who has been talked to, and how many finds were caught.</summary>
        public string farmVisitDay = "";
        public List<string> farmTalked = new List<string>();
        public int farmFinds;
        /// <summary>Ari's Steering Oar has been given (Act1Gift; once per save). It was the gift for finishing Act 1 until 29 Dec.</summary>
        public bool act1Gift;
        /// <summary>The stages whose hero rewards have been given (MissionHeroes; once per save).</summary>
        public List<string> heroRewards = new List<string>();
        /// <summary>Bound from Beyond (BeyondShop, 26 Dec): Beyond Threads, the Act 1 chapters (indices) that have paid theirs,
        /// whether the one-time back pay ran, the shop items bought (ids, once each) and whether the title was given.</summary>
        public int beyondThreads;
        public List<int> beyondPaid = new List<int>();
        public bool beyondBackPay;
        public List<string> beyondBought = new List<string>();
        public bool beyondTitle;
        /// <summary>The Hearth (HearthDay): the favourite pinned by the fire (card id), the scenes known to be open at the last
        /// visit and those that are news ("card id:outing"), and whether the Hearth was ever visited.</summary>
        public string hearthPin = "";
        public List<string> hearthKnown = new List<string>();
        public List<string> hearthNews = new List<string>();
        /// <summary>The heroes found at their own places today on the Hearth's city map (HearthCity; card ids), and the day.</summary>
        public List<string> cityFound = new List<string>();
        public string cityFoundDay = "";
        /// <summary>The ball court's record, and the day its first match last gave bond (BallCourt).</summary>
        public List<CourtScore> court = new List<CourtScore>();
        public string courtDay = "";
        /// <summary>Fishing: the fish book, where and with whom (card id, or "alone") you fished last, the day its first catch last gave bond, and who had a fish from you today.</summary>
        public List<FishLog> fish = new List<FishLog>();
        public int fishSpot;
        public string fishPal = "", fishDay = "", fishGaveDay = "";
        public List<string> fishGave = new List<string>();
        /// <summary>Liar's Beans: what you have noticed, whether the first game has explained itself, and the day a game last gave bond.</summary>
        public List<BeanNote> beans = new List<BeanNote>(); public bool beansTaught; public string beansDay = "";
        /// <summary>Turkey Roundup: the best time for each round (0: not cleared), and the day a round last gave bond.</summary>
        public List<float> turkeys = new List<float>(); public string turkeyDay = "";
        /// <summary>Follow the Bean: whom you have beaten (card id; with a + when you never missed), and the day a game last gave bond.</summary>
        public List<string> cups = new List<string>(); public string cupsDay = "";
        /// <summary>Drum Circle: with whom you have finished a song (card id; with a + when you never missed), and the day a song last gave bond.</summary>
        public List<string> songs = new List<string>(); public string songDay = "";
        /// <summary>Nilo's Mural: the pictures you have begun or finished, the day a finished one last gave bond, and the one in Your Room.</summary>
        public List<MuralSave> murals = new List<MuralSave>(); public string muralDay = "", muralShown = "";
        /// <summary>Thirsty Garden: the gardens you have watered or finished, and the day a finished one last gave bond.</summary>
        public List<GardenSave> gardens = new List<GardenSave>(); public string gardenDay = "";
        /// <summary>Your room (YourRoom): the keepsakes in its eight places (card ids), the ones you have looked at, and whether you've been in.</summary>
        public List<string> roomShelf = new List<string>(), roomSeen = new List<string>();
        public bool roomReady;
        /// <summary>The day's visitor there, the last day somebody came, whose room scene has brought him already, and the bond levels that are no news ("card:level").</summary>
        public string roomDay = "", roomVisitor = "", roomLast = "", roomMet = "";
        /// <summary>Your birthday parties (RoomParty): the years that have a reed in the bundle, the day of the last wish, and the day's guests.</summary>
        public List<int> yearReeds = new List<int>();
        public string partyDay = "", partyListDay = "";
        public List<string> partyGuests = new List<string>();
        public List<string> roomCalled = new List<string>(), roomBonds = new List<string>();
        public bool hearthVisited;
        /// <summary>Heroes (card ids) whose keepsake you've been told about (Keepsakes; having one is read from the scenes watched).</summary>
        public List<string> keepsakesTold = new List<string>();
        /// <summary>Favours (Favours.cs): the day they count for, the ones done and the heroes (card ids) who helped that day, and how
        /// often each pair has done its own pair favours together ("kusi+tavi"; kept for good, it opens their pair scenes).</summary>
        public string favourDay = "";
        /// <summary>The town story that waits (Favours.Now) and the day from which it does.</summary>
        public string storyNow = "", storyFrom = "";
        public List<string> favoursDone = new List<string>();
        public List<string> favourHelpers = new List<string>();
        public List<PurchaseCount> favourPairs = new List<PurchaseCount>();
    }
}
