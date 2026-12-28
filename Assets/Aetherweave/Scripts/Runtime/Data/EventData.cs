using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    [Serializable]
    public class EventMission
    {
        public string id = "m1";
        public string displayName = "Mission";
        public EventMissionKind kind = EventMissionKind.Battle;
        [TextArea(1, 3)] public string description;
        [Tooltip("Stamina spent to start. Story missions are always free.")]
        public int staminaCost = 10;
        [Tooltip("Battle and Trial missions: the waves, level and background. Its intro and outro scenes play too.")]
        public StageData stage;
        [Tooltip("Story missions: the scene to play.")]
        public StoryScene scene;
        [Tooltip("Opens once the event's game has been finished, or tried EventSys.Tries times, so nobody misses it.")]
        public bool afterGame;
        [Tooltip("Event currency for every win (repeatable).")]
        public int currencyReward = 30;
        [Tooltip("Once cleared, the mission can be skipped: stamina is spent and the repeatable rewards are given at once.")]
        public bool canSkip = true;
        [Tooltip("The third goal of this fight, like rounds:10, catch:2 or element:ember (see EventGoals). The first two are always: win, and nobody knocked out. Empty: no goals.")]
        public string goal = "";
        [Tooltip("Event currency for each of the three goals, once.")]
        public int goalReward = 20;
        [Header("First clear only")]
        public int firstClearTickets;
        public int firstClearGems;
    }

    /// <summary>Which game an event has. None: the event has no mini-game tab. Append only.</summary>
    public enum MiniGameKind { FeatherCatch, None, Scales, FastWater, OneCut }

    [Serializable]
    public class MiniGameReward
    {
        public int score = 10;
        [Tooltip("A game with levels (Fast Water, One Cut): 1 to 3, given for finishing that level. 0: the score gives it.")]
        public int level;
        [Tooltip("With a level: only for finishing it well: one bump or none in Fast Water, enough perfect cuts in One Cut.")]
        public bool clean;
        public ShopItemKind kind = ShopItemKind.EventCurrency;
        public int amount = 100;
    }

    /// <summary>A limited event: story missions that cost stamina, trials, an event store and a mini-game. Edit in Aetherweave > Labs > Event Lab.</summary>
    [CreateAssetMenu(menuName = "Aetherweave/Event", fileName = "Event")]
    public class EventData : ScriptableObject
    {
        public string id = "event";
        public string displayName = "Event";
        public string subtitle;
        [TextArea(2, 4)] public string description;
        public bool active = true;
        [Tooltip("The day the event opens, yyyy-MM-dd: it shows on the Events page before that, but shut. Empty: open now.")]
        public string startDate = "";
        [Tooltip("Shown as the end date, yyyy-MM-dd. Leave empty for no end.")]
        public string endDate = "";
        [Tooltip("Campaign stage that opens this event, like 4-3 (win it once). Empty opens it with the Events tab. Use it when the story needs something to have happened.")]
        public string needStage = "";
        public CharacterData featuredHero;
        [Tooltip("What the featured hero says beside the missions: at the start, on the way, once only the trials are left, and when everything is cleared.")]
        public List<string> talk = new List<string>();
        public Sprite background;
        [Tooltip("Music for the event screen and its battles.")]
        public AudioClip music;

        [Header("Currency")]
        public string currencyName = "Sunfeather";
        /// <summary>More than one of them: Sunfeathers, Willow Leaves.</summary>
        public string CurrencyNames { get { var n = currencyName ?? ""; return n.EndsWith("eaf") ? n.Substring(0, n.Length - 1) + "ves" : n + "s"; } }
        public Sprite currencyIcon;

        [Header("Missions")]
        public List<EventMission> missions = new List<EventMission>();

        [Header("Event store")]
        [Tooltip("Price is in event currency. Lifetime Limit is the limit for the whole event.")]
        public List<ShopItem> store = new List<ShopItem>();

        [Header("Mini-game")]
        public MiniGameKind miniGame = MiniGameKind.FeatherCatch;
        public string miniGameName = "Feather Catch";
        [Range(10, 120)] public float miniGameSeconds = 30f;
        [Tooltip("Items falling per second at the start and at the end of a round.")]
        public Vector2 spawnRate = new Vector2(1.6f, 3.4f);
        [Tooltip("Fall speed in pixels per second at the start and at the end.")]
        public Vector2 fallSpeed = new Vector2(320f, 560f);
        [Range(0, 1)] public float thornChance = 0.22f;
        [Range(0, 1)] public float rainbowChance = 0.08f;
        [Tooltip("One-time rewards for reaching each score.")]
        public List<MiniGameReward> miniGameRewards = new List<MiniGameReward>();

        public bool HasStore { get { return store != null && store.Count > 0; } }
        /// <summary>A small event: scenes and one game, with no fights, store or currency.</summary>
        public bool IsSmall { get { return missions.Count > 0 && HasGame && !HasStore && !HasFights; } }
        /// <summary>The game has three levels, each opened by finishing the one before.</summary>
        public bool HasLevels { get { return miniGame == MiniGameKind.FastWater || miniGame == MiniGameKind.OneCut; } }
        public bool HasGame { get { return miniGame != MiniGameKind.None; } }
        public bool HasFights { get { return missions.Exists(m => m != null && m.kind != EventMissionKind.Story); } }

        public EventMission Mission(string mid)
        {
            foreach (var m in missions) if (m != null && m.id == mid) return m;
            return null;
        }

        public int DaysLeft
        {
            get
            {
                DateTime end;
                if (string.IsNullOrEmpty(endDate) || !DateTime.TryParse(endDate, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out end)) return -1;
                return Mathf.Max(0, (int)Math.Ceiling((end.Date.AddDays(1) - DateTime.Now).TotalDays));
            }
        }
    }
}
