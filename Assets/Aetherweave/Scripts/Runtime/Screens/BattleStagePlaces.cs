using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Which place each fight happens in, and in what light (Kyle, 27 Dec: a stage per region, the light follows the
    /// story). What the fight is for comes first, because event, tower and Depths floors all carry chapter 9, the number of
    /// Chapter X. A campaign fight is looked up by its id; one missing from the table gets its chapter's place by day, and
    /// anything else the courtyard. Places not built yet show the courtyard in the fight's own light.
    /// </summary>
    public static class BattleStagePlaces
    {
        public enum Mode { Campaign, Event, Tower, Depths, Trial }

        /// <summary>Each line: place, hour, air, then the fights.</summary>
        [NoAutoStaticsCleanup] static readonly string[] Table =
        {
            "Courtyard Day Clear+School 1-7 1-8",
            "Courtyard Day Clear+Palace 6-10",
            "Courtyard Night Clear 3-5",
            "Courtyard Night Clear+Stars 5-9",
            "Courtyard Dusk Smoke 10-7",
            "Courtyard Day Smoke 10-8 10-9 10-10",

            // the siege (Chapter XI, 29 Dec); "b" is a mission's second fight
            "Shore Night Smoke 11-3",
            "Causeway Day Clear 11-6 11-13 11-14",
            "Causeway Dusk Clear 11-9",
            "Shore Dawn Mist 11-11",
            "Shore Day Clear 11-12",
            "Mountains Night Clear 11-16 11-16b",         // the aqueduct, on the western hill
            "Shore Night Clear 11-19",
            "City Dusk War+Held+Upset 11-20 11-21 11-22",
            "Courtyard Dusk War 11-23 11-23b",
            "Causeway Night War 11-24",                   // the last bridge
            "Courtyard Dawn War 11-26",
            "Courtyard Day War 11-26b",
            "Sunwheel Dusk War 11-27 11-27b 11-28 11-28b",   // the Sun Chamber, where Act 1 ends

            "Jungle Day Clear 2-3 5-4 7-2",
            "Jungle Day Mist 9-1",
            "Jungle Dusk Clear 2-5 5-3 8-2",
            "Jungle Dusk Smoke 2-6 2-7 9-3",

            "Fields Day Clear 4-1 4-3",
            "Fields Dusk Clear 2-4",
            "Fields Night Clear 3-9",

            // the water's edge: on a stone causeway or dock with water on both sides...
            "Causeway Dawn Clear 3-7 6-9",
            "Causeway Day Clear 5-5",
            // ...or on a sand and mud shore: lake, river and sea; boats are met where they beach
            "Shore Dawn Mist 2-2 9-7",
            "Shore Dawn Clear 3-8 6-8 9-8",
            "Shore Day Clear 6-2 9-2 9-5 9-10",
            "Shore Dusk Clear 7-8",
            "Shore Night Clear 6-7 10-4",

            // the mountains: a stone road over a drop, terraced slopes across it...
            "Mountains Day Clear 8-5 8-7",
            "Mountains Dusk Clear 2-10 10-13",
            "Mountains Night Clear 8-4",
            // ...a rope bridge over a gorge, fought on the bridge itself...
            "RopeBridge Dawn Clear 4-14 8-10 8-11",
            "RopeBridge Day Clear 8-6",
            // ...and the snow-dusted high pass (the towers' summit too)
            "HighPass Dusk Clear 10-12",

            // indoors and underground: a stone hall or passage...
            "Halls Night Clear 3-4 4-5 7-6",
            "Halls Dusk Clear 6-6",
            "Halls Day Clear 7-7",                       // open to the sky through a shaft
            // ...cellars and granaries, the painted tombs, the great halls with a seat of honour, the tunnels
            "Storeroom Night Clear 4-10 4-12 4-13",
            "Storeroom Night Clear+Flooded 6-4",      // under Chalchapan's palace, half under water
            "Storeroom Dusk Clear 4-7",
            "Tomb Night Clear 5-8",
            "Throne Night Clear 3-6",
            "Throne Dusk Clear 4-11 8-8",
            "Roots Night Clear 4-8 4-9",

            // the cities: a market street along a canal. After the air, "+" and what else shows (StageDress)
            "City Day Clear+Upset 1-1",
            "City Day Clear 1-9",
            "City Dusk Clear 1-10",
            "City Night Smoke+Held+Upset 10-6",           // plundered: nothing left to burn
            // ...and the garden plots on the water at the city's edge
            "Gardens Day Clear 1-2 1-4 1-5 1-6",

            "Ruins Dusk Clear 7-4",                       // the carvings glow: the guardians wake
            "Ruins Day Clear 7-3",
        };

        /// <summary>A chapter's usual place, for a fight the table doesn't name.</summary>
        [NoAutoStaticsCleanup] static readonly StageKind[] ByChapter =
        {
            StageKind.City, StageKind.Jungle, StageKind.Shore, StageKind.Fields, StageKind.Jungle, StageKind.Shore,
            StageKind.Ruins, StageKind.Mountains, StageKind.Jungle, StageKind.Courtyard, StageKind.Causeway,
        };

        [AutoStaticsCleanup] static Dictionary<string, StageChoice> campaign;

        static Dictionary<string, StageChoice> Read(string[] lines)
        {
            var d = new Dictionary<string, StageChoice>();
            foreach (var line in lines)
            {
                var w = line.Split(' ');
                var air = w[2].Split('+');
                var c = new StageChoice(Word<StageKind>(w[0]), Word<StageHour>(w[1]), Word<StageMood>(air[0]));
                for (int i = 1; i < air.Length; i++) c.dress |= Word<StageDress>(air[i]);
                for (int i = 3; i < w.Length; i++) d.Add(w[i], c);   // a fight named twice is an error
            }
            return d;
        }
        /// <summary>Reads "City Dusk Clear+Festival": place, hour, then the air and any dressing. False when a word isn't known.</summary>
        public static bool Parse(string s, out StageChoice c)
        {
            c = new StageChoice(StageKind.Courtyard, StageHour.Day);
            var w = (s ?? "").Trim().Split(' ');
            if (w.Length != 3) return false;
            StageKind k; StageHour h; StageMood m; StageDress d;
            var air = w[2].Split('+');
            if (!System.Enum.TryParse(w[0], out k) || !System.Enum.TryParse(w[1], out h) || !System.Enum.TryParse(air[0], out m)) return false;
            var got = new StageChoice(k, h, m);
            for (int i = 1; i < air.Length; i++) { if (!System.Enum.TryParse(air[i], out d)) return false; got.dress |= d; }
            c = got;
            return true;
        }

        /// <summary>The words Parse reads.</summary>
        public static string Words(StageChoice c)
        {
            string s = c.kind + " " + c.hour + " " + c.mood;
            foreach (StageDress d in System.Enum.GetValues(typeof(StageDress))) if (d != StageDress.None && (c.dress & d) != 0) s += "+" + d;
            return s;
        }

        static T Word<T>(string s) { return (T)System.Enum.Parse(typeof(T), s); }

        /// <summary>Whether the table names this campaign fight itself.</summary>
        public static bool Named(string stageId) { if (campaign == null) campaign = Read(Table); return stageId != null && campaign.ContainsKey(stageId); }

        /// <summary>The place and light of a fight.</summary>
        public static StageChoice For(Mode mode, StageData stage)
        {
            string id = stage != null && stage.id != null ? stage.id : "";
            var yard = new StageChoice(StageKind.Courtyard, StageHour.Day);
            StageChoice c;
            switch (mode)
            {
                case Mode.Trial: return yard;
                case Mode.Depths: return new StageChoice(StageKind.Roots, StageHour.Night);
                case Mode.Tower:
                    // the summit: Starlit Ascent by night, Prism Spire by day in its floor's colour
                    c = new StageChoice(StageKind.HighPass, id.StartsWith("starlit") ? StageHour.Night : StageHour.Day);
                    c.tint = FloorTint(stage);
                    return c;
                case Mode.Event:
                    return stage != null && Parse(stage.battlePlace, out c) ? c : yard;   // each event fight names its own (StageData.battlePlace)
            }
            if (stage == null) return yard;
            if (Named(id)) return campaign[id];
            return stage.chapter >= 0 && stage.chapter < ByChapter.Length ? new StageChoice(ByChapter[stage.chapter], StageHour.Day) : yard;
        }

        /// <summary>The colour of a one-element tower floor's element, or clear.</summary>
        static Color FloorTint(StageData stage)
        {
            if (stage != null && Game.DB != null && Game.DB.towers != null)
                foreach (var t in Game.DB.towers)
                    if (t != null && t.rule == TowerRule.SingleElement)
                        foreach (var f in t.floors) if (f != null && f.stage != null && f.stage.id == stage.id) return ElementInfo.Color(f.requiredElement);
            return new Color(0f, 0f, 0f, 0f);
        }

        /// <summary>What a fight is for (no outcome is the Beta menu's test fight: its campaign stage decides).</summary>
        public static Mode ModeOf(BattleOutcome o)
        {
            return o == null ? Mode.Campaign : o.IsTrial ? Mode.Trial : o.IsDungeon ? Mode.Depths : o.IsTower ? Mode.Tower : o.IsEvent ? Mode.Event : Mode.Campaign;
        }

        /// <summary>The places that have a builder.</summary>
        public static bool Built(StageKind k) { return k == StageKind.Courtyard || k == StageKind.Jungle || k == StageKind.Fields || k == StageKind.Causeway || k == StageKind.Shore || HallStage.Mine(k) || MountainStage.Mine(k) || k == StageKind.Ruins || CityStage.Mine(k) || k == StageKind.Temple || k == StageKind.BlackRiver || k == StageKind.TwoTruths; }

        /// <summary>What a choice really shows: a place not built yet is the courtyard, in the same light.</summary>
        public static StageChoice Shown(StageChoice c) { return Built(c.kind) ? c : new StageChoice(StageKind.Courtyard, c.hour, c.mood); }

        /// <summary>Builds the fight's place under root. quality: 0 low, 1 medium, 2 high.</summary>
        public static StagePlace Build(BattleOutcome outcome, StageData stage, Transform root, int quality)
        {
            return Build(For(ModeOf(outcome), stage), root, quality);
        }

        public static StagePlace Build(StageChoice c, Transform root, int quality)
        {
            c = Shown(c);
            var place = BuildPlace(c, root, quality);
            if (c.mood == StageMood.Storm) place.StartStorm(root, quality, c);     // rain, gusts and far lightning go over any place
            return place;
        }

        static StagePlace BuildPlace(StageChoice c, Transform root, int quality)
        {
            if (FreshStage.Mine(c.kind)) return FreshStage.Build(root, quality, c);      // rebuilt 31 Dec; what follows is the old look, for devices without the stage shaders
            if (c.kind == StageKind.Jungle || c.kind == StageKind.Fields) return JungleStage.Build(root, quality, c);
            if (c.kind == StageKind.Causeway || c.kind == StageKind.Shore) return WaterStage.Build(root, quality, c);
            if (HallStage.Mine(c.kind)) return HallStage.Build(root, quality, c);
            if (c.kind == StageKind.BlackRiver) return RiverStage.Build(root, quality, c);
            if (c.kind == StageKind.TwoTruths) return TruthsStage.Build(root, quality, c);
            if (c.kind == StageKind.Temple) return TempleStage.Build(root, quality, c);
            if (CityStage.Mine(c.kind)) return CityStage.Build(root, quality, c);
            if (c.kind == StageKind.Ruins) return RuinsStage.Build(root, quality, c);
            if (MountainStage.Mine(c.kind)) return MountainStage.Build(root, quality, c);
            return CourtyardStage.Build(root, quality, c);
        }
    }
}
