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
            "Courtyard Day Clear 1-7 1-8 1-9 6-17",
            "Courtyard Night Clear 3-7 5-16",
            "Courtyard Dusk Smoke 10-7",
            "Courtyard Day Smoke 10-8 10-9 10-10 10-11 10-12",
            "Courtyard Dusk War 11-23",
            "Courtyard Dawn War 11-25",
            "Courtyard Day War 11-26",

            "Jungle Day Clear 2-4 2-5 5-6 5-7 7-2 7-3 8-3 9-11",
            "Jungle Dawn Mist 2-6 9-2",
            "Jungle Day Mist 9-1",
            "Jungle Dusk Clear 2-9 2-10 5-4 7-14 8-4 9-3",
            "Jungle Dusk Smoke 2-11 2-12 9-6 9-7",

            "Fields Day Clear 2-7 4-1 4-5",
            "Fields Dusk Clear 2-8 3-12",
            "Fields Night Clear 3-13",
            "Fields Dawn Clear 4-20",

            // the water's edge: on a stone causeway or dock with water on both sides...
            "Causeway Dawn Clear 3-10 3-14 6-15 11-2",
            "Causeway Day Clear 5-8 11-8 11-9 11-14 11-16",
            "Causeway Dusk Clear 11-11 11-12",
            "Causeway Night War 11-6",
            // ...or on a sand and mud shore: lake, river and sea; boats are met where they beach
            "Shore Dawn Mist 2-2",
            "Shore Dawn Clear 2-3 3-11 6-14",
            "Shore Day Clear 4-2 5-3 5-5 6-2 6-3 6-4 6-5 8-2 9-4 9-9 9-12 9-13 9-15 11-15",
            "Shore Dusk Clear 7-15 9-5",
            "Shore Night Clear 6-7 6-12 6-13 10-2 11-5 11-19",

            // the mountains: a stone road over a drop, terraced slopes across it...
            "Mountains Dawn Mist 2-15",
            "Mountains Dawn Clear 8-5 11-17",
            "Mountains Day Clear 8-9 8-12",
            "Mountains Dusk Clear 2-16 4-3 8-11 10-15",
            "Mountains Night Clear 8-7",
            // ...a rope bridge over a gorge, fought on the bridge itself...
            "RopeBridge Dawn Clear 4-21 8-16 8-18",
            "RopeBridge Day Clear 8-10",
            // ...and the snow-dusted high pass (the towers' summit too)
            "HighPass Day Clear 10-3",
            "HighPass Dawn Smoke 10-4",
            "HighPass Dusk Clear 10-14",

            // indoors and underground: a stone hall or passage...
            "Halls Night Clear 3-5 3-6 4-7 7-9 7-11",
            "Halls Dusk Clear 6-11 8-13",
            "Halls Day Clear 7-12",                       // open to the sky through a shaft
            // ...cellars and granaries, the painted tombs, the great halls with a seat of honour, the tunnels
            "Storeroom Night Clear 4-13 4-14 4-15 4-17 4-19",
            "Storeroom Night Clear+Flooded 6-8 6-9",      // under Chalchapan's palace, half under water
            "Storeroom Dusk Clear 4-9",
            "Tomb Night Clear 5-13 5-14 5-15",
            "Throne Night Clear 3-8",
            "Throne Dusk Clear 4-16 8-14",
            "Roots Night Clear 4-10 4-11 4-12 4-18",
            // the wheel chamber, where Act 1 ends (11-27 has no fight yet)
            "Sunwheel Dusk War 11-27 11-28",

            // the cities: a market street along a canal. After the air, "+" and what else shows (StageDress)
            "City Day Clear+Upset 1-1",
            "City Day Clear 1-13",
            "City Dawn Clear 1-10 1-11 1-12",
            "City Dusk Clear 1-14 1-15",
            "City Night Clear+Drums 3-9",                 // Tetzcatlan, drums beating
            "City Day Clear+Harbour+Held 6-16",           // Chalchapan, the steel soldiers falling back
            "City Night Smoke+Held+Upset 10-6",           // plundered: nothing left to burn
            "City Dusk War+Held+Upset 11-20 11-21 11-22",
            // ...and the garden plots on the water at the city's edge
            "Gardens Day Clear 1-2 1-4 1-5 1-6",

            "Ruins Dusk Mist 7-4",                        // the heads are only shapes in the mist yet
            "Ruins Dusk Clear 7-7",                       // the carvings glow: the guardians wake
            "Ruins Day Clear 7-5 7-6",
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
        public static bool Built(StageKind k) { return k == StageKind.Courtyard || k == StageKind.Jungle || k == StageKind.Fields || k == StageKind.Causeway || k == StageKind.Shore || HallStage.Mine(k) || MountainStage.Mine(k) || k == StageKind.Ruins || CityStage.Mine(k) || k == StageKind.Temple || k == StageKind.BlackRiver || k == StageKind.TwoTruths || k == StageKind.NorthGate || k == StageKind.CloudForest; }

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
            if (c.kind == StageKind.Jungle || c.kind == StageKind.Fields) return JungleStage.Build(root, quality, c);
            if (c.kind == StageKind.Causeway || c.kind == StageKind.Shore) return WaterStage.Build(root, quality, c);
            if (HallStage.Mine(c.kind)) return HallStage.Build(root, quality, c);
            if (c.kind == StageKind.NorthGate) return GateStage.Build(root, quality, c);
            if (c.kind == StageKind.CloudForest) return ForestStage.Build(root, quality, c);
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
