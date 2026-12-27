using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// The Event Maker's rules, without any window code: turns a short plan into a whole event with the Dawnfeather Festival's
    /// shape (3 story missions, 12 battles, 3 trials, a store and a mini-game), checks an event for problems, adds up its
    /// economy, and reads and writes events in default_content.json.
    /// </summary>
    public static class EventPlan
    {
        /// <summary>What the player of the lab fills in. Everything else is generated and can be changed after.</summary>
        public class Plan
        {
            public string id = "", name = "", subtitle = "", desc = "", hero = "tezca", currency = "", miniGame = "", costume = "", needStage = "";
            /// <summary>A small event: two scenes and a mini-game, no fights and no store (Ari's regatta).</summary>
            public bool small;
            public string background = "festival", trialBackground = "dawn", music = "";
            /// <summary>First battle's level, last battle's level, and the last trial's level.</summary>
            public int firstLevel = 5, lastLevel = 27, finalTrial = 47;
            public List<string> monsters = new List<string>();
            public string[] bosses = { "ev_golem", "ev_quetzal", "ev_shadowtezca" };
            /// <summary>Other outfits the store sells, "hero id/costume id", at half the main one's price.</summary>
            public List<string> moreCostumes = new List<string>();
            public string[] battles = new string[12];
            public string[] trials = new string[3];
            /// <summary>Five scenes: opening, twist, doubt, before the trials, finale. A title and what happens.</summary>
            public string[] sceneTitles = new string[5], sceneBeats = new string[5];
            /// <summary>Finished dialogue for the five scenes, or null where a draft should be made. A line is "*|narration",
            /// "hero/Expression|words", or a choice: "?who answers|choice|reply|choice|reply".</summary>
            public string[][] scripts = new string[5][];
            /// <summary>One line for each battle, then each trial (15).</summary>
            public string[] lines = new string[15];
        }

        // ---------- starting points ----------

        public static readonly string[] IdeaNames = { "Blank event", "The Thousand Lanterns (Ming)", "The Great Ball Game (Bram)", "The Pearl Tide (Aurelian)", "The Tidewell Treasure (Kanek, pirates)" };

        /// <summary>A filled-in plan to start from (0 = blank). Ideas of 22 Dec 2026: names and beats are drafts for the owner.</summary>
        public static Plan Idea(int i)
        {
            var p = new Plan();
            p.monsters.AddRange(new[] { "mossling", "cinderbat", "reefjaw", "thornboar", "gloommoth", "sungolem", "direwolf", "stormdrake" });
            p.battles = new[] { "First Steps", "The Path Ahead", "Trouble at the Stalls", "Hold the Line", "After the Thief", "The Long Road", "The Narrow Bridge", "The Den", "The Old Steps", "Storm Rising", "Into the Wind", "The Last Gate" };
            p.trials = new[] { "Trial of Strength", "Trial of Speed", "Trial of Heart" };
            p.sceneTitles = new[] { "The Night Before", "Something Is Wrong", "Doubt", "The Trials Open", "The Way Home" };
            p.sceneBeats = new[] { "Introduce the place, the hero and what he wants.", "The problem appears, and it touches the hero personally.", "The hero nearly gives up. A friend answers him.", "He chooses to go on, and says why.", "The problem is settled. A quiet, warm ending." };
            if (i == 1)
            {
                p.id = "lanterns"; p.name = "The Thousand Lanterns"; p.subtitle = "Ming's Street of Lights"; p.hero = "toma"; p.currency = "Lantern Spark"; p.miniGame = "Spark Catch"; p.costume = "toma/winter-lantern-bearer";
                p.desc = "Ming hangs a thousand lanterns so his grandmother's street won't be forgotten. One by one they go out, and the memory inside each goes with it. Clear the river road, gather Lantern Sparks and light them again.";
                p.background = "market_eve"; p.trialBackground = "night"; p.finalTrial = 43;
                p.monsters = new List<string> { "cinderbat", "reefjaw", "gloommoth", "embermaw", "moth_acolyte", "gravemoth", "tidebreaker" };
                p.battles = new[] { "The First String", "Paper and Paste", "Moths at the Lamps", "The Noodle Stall", "The Dark Canal", "Drifting Lights", "The Boatman's Landing", "Whispers on the Water", "Street of No Names", "The Unlit Bridge", "A Thousand Wings", "Grandmother's Door" };
                p.trials = new[] { "Trial of Paper", "Trial of Smoke", "Trial of Flame" };
                p.sceneTitles = new[] { "Hanging the Lanterns", "The Names Go Out", "What Did She Call Me?", "One Lamp Left", "The Street Remembers" };
                p.sceneBeats = new[] { "Ming strings lanterns along the canal and tells the Weaver who each one is for.", "A lantern goes dark, and Ming can't recall whose it was.", "He forgets his grandmother's nickname for him, and stops smiling.", "Tochin and Noct help him light the last lamp from other people's memories of him.", "The street is lit. Her nickname comes back, and he says it aloud." };
            }
            else if (i == 2)
            {
                p.id = "ballgame"; p.name = "The Great Ball Game"; p.subtitle = "Bram's Championship"; p.hero = "bram"; p.currency = "Victory Bead"; p.miniGame = "Bead Rush"; p.costume = "bram/aztec-pit-champion";
                p.desc = "Teams from every road fill Tonatitlan's great court. The night before the first match the sacred ball vanishes, and Bram's Ma has come to watch. Win your way up the bracket, gather Victory Beads and find who wants the games stopped.";
                p.background = "festival"; p.trialBackground = "steps"; p.finalTrial = 38;
                p.monsters = new List<string> { "mossling", "cinderbat", "thornboar", "gloommoth", "sungolem", "direwolf", "hollow_golem" };
                p.battles = new[] { "Sign-Up Day", "Warm-Up Match", "Rowdy Stands", "The Missing Ball", "Tracks in the Clay", "Backstreet Rematch", "The Water Carriers", "Under the Court", "The Quiet Team", "A Bribe Refused", "The Broken Ring", "Eve of the Final" };
                p.trials = new[] { "Quarter-Final", "Semi-Final", "The Final" };
                p.sceneTitles = new[] { "Ma's in the Stands", "The Ball Is Gone", "Champion of What?", "Pick Your Team", "The Last Point" };
                p.sceneBeats = new[] { "The court fills. Bram learns his Ma has come to see him play.", "The sacred ball is stolen, and people suspect the visitors.", "Bram loses a match and hides from his Ma.", "Durgan, his rival, offers to play on his side.", "The thief is caught mid-match, and Bram passes the winning shot to someone else." };
            }
            else if (i == 3)
            {
                p.id = "pearltide"; p.name = "The Pearl Tide"; p.subtitle = "Aurelian's Lost Ship"; p.hero = "aurelian"; p.currency = "Moon Pearl"; p.miniGame = "Pearl Dive"; p.costume = "aurelian/aztec-sea-emperor";
                p.desc = "The lowest tide in a hundred years lays bare a wreck on the reef: a ship from another world, flying the lilies of Aurelian's house, pulled through by the Sunwheel on the night it took him. Xook's old crew means to strip it before the water returns. Race them through the wreck, gather Moon Pearls and help Aurelian find his father's last letter.";
                p.background = "sky"; p.trialBackground = "depths"; p.finalTrial = 43;
                p.monsters = new List<string> { "reefjaw", "gloommoth", "tidebreaker", "stormdrake", "silk_sentinel", "loomwyrm" };
                p.battles = new[] { "Low Water", "The Bare Reef", "Wreckers' Beach", "The Coral Gate", "Xook's Old Flag", "The Flooded Stair", "The Flooded Hold", "The Singing Well", "The Strongroom", "Turning Tide", "The Captain's Offer", "The King's Cabin" };
                p.trials = new[] { "Trial of the Reef", "Trial of the Crew", "Trial of the Deep" };
                p.sceneTitles = new[] { "The Sea Goes Out", "An Old Flag", "The Empty Court", "Xook Chooses", "Before the Water Returns" };
                p.sceneBeats = new[] { "The tide falls and a lost roof rises. Aurelian knows it.", "The raiders fly the flag Xook once sailed under.", "Aurelian finds the court empty, and wonders what he is prince of.", "His old captain offers Xook his place back. He stands with Aurelian.", "Aurelian hears his people's song in the well, and leaves the crown where it lies." };
            }
            else if (i == 4)
            {
                // the pirate event (owner, 22 Dec): Kanek is the star, and the six pirate costumes plus his Tide Admiral are the prizes
                p.id = "tidewell"; p.name = "The Tidewell Treasure"; p.subtitle = "Captain Kanek's Grand Voyage"; p.hero = "marrek"; p.currency = "Doubloon"; p.miniGame = "Doubloon Rain"; p.needStage = "4-3";
                p.costume = "marrek/tide-admiral";
                p.moreCostumes.AddRange(new[] { "aurelian/pirate-king", "finn/pirate-captain", "durgan/pirate-marauder", "ishan/pirate-navigator", "bram/pirate-brawler", "pip/pirate-cabin-mouse" });
                p.desc = "Kanek has a map, a ship and a hat for everyone. All he needs is a crew. Raise the flag, race a ghost ship to the Tidewell treasure and fill your pockets with Doubloons. Just don't ask him where he got the map.";
                p.background = "night"; p.trialBackground = "dawn"; p.firstLevel = 26; p.lastLevel = 30; p.finalTrial = 41;
                p.monsters = new List<string> { "reefjaw", "gloommoth", "sungolem", "direwolf", "tidebreaker", "stormdrake" };
                p.bosses = new[] { "ev_golem", "ev_quetzal", "ev_ghostcaptain" };
                p.battles = new[] { "Hats for Everyone", "Raise the Flag", "Reef Runners", "Three Captains", "The Fog Bank", "Man Overboard", "Cannon Practice", "The Singing Rocks", "Mutiny, Politely", "Storm on the Bow", "The Ghost Ship", "X Marks the Wreck" };
                p.trials = new[] { "Trial of the Reef", "Trial of the Storm", "Trial of the Captain" };
                p.sceneTitles = new[] { "All Aboard!", "Too Many Captains", "Where He Got the Map", "The Captain's Vote", "The Best Haul He Ever Made" };
                p.sceneBeats = new[] {
                    "Kanek strides into the lodge dressed as an admiral, slaps down a treasure map and hands out hats. Tochin gets the smallest one and salutes.",
                    "Kanek, Xook and Aurelian all think they're in charge. Then a ship with no flag comes out of the fog, after the same treasure.",
                    "The map is in his father's handwriting. The treasure is the ship his father sank with. Kanek has known since the start, and he stops smiling.",
                    "He offers to turn back. The crew holds a vote. Every hat comes off for Captain Kanek, even Durgan's.",
                    "Kanek beats the ghost captain, who wears his own grin. In the wreck he gives away the gold and keeps one small thing: a toy boat with his name carved on it." };
                // the dialogue the owner approved on 22 Dec (doc "The Tidewell Treasure: scenes for approval")
                p.scripts = new[] {
                    new[] {
                        "*|The lodge doors bang open. Kanek strides in wearing an admiral’s coat, a map under one arm and a tower of hats under the other.",
                        "marrek/Happy|Good news, you lot! I have a ship, a map and a hat for everyone. Who wants to be rich by breakfast?",
                        "pip/Happy|Me! I mean, aye aye! Is that right? Do I say it twice?",
                        "*|Tochin gets a red bandana, the smallest thing in the pile. He salutes so hard it slides over his eyes.",
                        "durgan/Happy|Treasure? HA! I’m in. Is there lunch on this ship?",
                        "ishan|I shall navigate. North is that way. Probably.",
                        "?marrek|Where did you get the map?|Found it. In a drawer. My drawer. Rule one, Weaver: always smile. Rule two: never ask about maps.|Do I get a hat?|You get the best one. I kept it under my coat so Bram wouldn’t sit on it.",
                        "marrek/Embarrassed|We leave with the tide. Bring a coat. And nobody look too closely at the handwriting on this thing." },
                    new[] {
                        "*|Three officers stand at one ship’s wheel. None of them will let go.",
                        "finn/Happy|Captain’s hat. Captain’s coat. Captain. It’s not hard.",
                        "aurelian/Embarrassed|I believe a king outranks a captain. I would rather not, but the costume is quite clear.",
                        "marrek/Happy|Admiral! And it’s my ship. Well. It’s borrowed. Well.",
                        "bram|I could punch the wheel. That’d settle it.",
                        "*|The fog ahead goes dark. A ship slides out of it with no flag, no lamps and nobody on deck.",
                        "ishan/Serious|That ship isn’t lost. It’s on our course. Exactly on our course.",
                        "?marrek|Kanek, who is that?|Someone who wants what I want. That’s all I know. That’s... nearly all I know.|Everyone grab a rope!|You heard the Weaver! Ropes now, argue later!",
                        "marrek/Serious|It turns when we turn. Someone over there can read this map too." },
                    new[] {
                        "*|The sea goes flat. Kanek sits at the stern with the map on his knees. He hasn’t made a joke in an hour.",
                        "aurelian|Kanek. You keep touching the writing in the corner. Whose hand is it?",
                        "marrek/Sad|My father’s. That X is where his boat went down.",
                        "marrek/Serious|He had a hold full of things he shouldn’t have been carrying. The sea took all of it. Then one morning the Sunwheel’s light flickers, and his map washes up at our pier.",
                        "marrek/Sad|I told you it was gold. Gold’s easy to say.",
                        "?marrek|You could have told us.|I know. I’ve never told a crew the truth before. I didn’t know where I’d packed it.|We would have come anyway.|...Would you? Huh. I hadn’t planned for that.",
                        "finn/Serious|My old crew wouldn’t have. That’s why they’re my old crew." },
                    new[] {
                        "marrek|Right. We vote. We can turn around now, no hard feelings. You keep the hats.",
                        "durgan/Sad|Is this the part where we leave him? I don’t like this part.",
                        "bram/Serious|All in favour of turning back?",
                        "*|Nobody moves. Tochin sits on both his hands, just to be sure.",
                        "aurelian/Happy|Then I vote for one captain. A crown should go to the one who cares, not the one with the hat.",
                        "*|One by one, the hats come off. Durgan’s comes off last. It was stuck on a tusk.",
                        "finn/Happy|Captain Kanek. Don’t let it go to your head.",
                        "?marrek|Your orders, Captain?|Straight at them. No tricks. ...One trick.|Are you all right?|No. Let’s go anyway. That’s brave, isn’t it? It feels awful.",
                        "marrek/Serious|Everybody tie on! I’m not losing anyone to this water. Not one of you." },
                    new[] {
                        "*|The ghost captain comes apart like wet rope. Its grin goes last. It looks a lot like Kanek’s.",
                        "marrek/Serious|That’s me, if I’d kept sailing alone.",
                        "*|At low water, the wreck lies open. There’s gold everywhere. Kanek walks straight past it, to a small shelf beside the bunk.",
                        "marrek/Sad|It’s a toy boat. He carved my name on the side.",
                        "pip/Happy|It’s really good. He must have liked you a lot.",
                        "marrek/Sad|All that cargo down in the hold, and he kept this next to his bed.",
                        "?marrek|What about the gold?|A handful each. The rest goes to the families down at the docks. If they ask, it fell off a ship. It did!|Let’s go home.|Home. Yeah. I don’t even need a map for that one.",
                        "durgan/Happy|A handful each! HA! And then lunch!",
                        "*|At the pier, someone calls out to ask how it went. Kanek opens his mouth to make a joke, and doesn’t.",
                        "marrek/Happy|It went well. I’d do it again. Same crew." } };
                p.lines = new[] { "Something is nesting in the borrowed ship. Clear the deck.", "Bram sewed it himself. Defend it.", "The quick way out is through the reef. The reef disagrees.", "Three sets of orders, one fight.", "Ishan is navigating. Stay close.", "Durgan can’t swim. He jumped in anyway.", "Tochin lit the fuse. Everyone duck.", "Aurelian knows the tune. He wishes he didn’t.", "Someone ate the last of the lunch.", "The sky turns black, right on course.", "No flag, no lamps. Time to knock.", "The last mile of his father’s map.", "An old guardian sleeps in the shallows. Wake it gently.", "The Plumed Storm circles the wreck.", "The ghost captain wears Kanek’s grin." };
            }
            return p;
        }

        // ---------- making an event ----------

        static readonly int[] Stamina = { 10, 10, 10, 10, 12, 12, 12, 12, 15, 15, 15, 15 };
        static readonly int[] Reward = { 30, 30, 35, 35, 40, 40, 45, 45, 50, 50, 55, 55 };
        static readonly string[] SceneIds = { "prologue", "story1", "story2", "story3", "finale" };

        public static string SceneId(string eventId, int i) { return "ev_" + eventId + "_" + SceneIds[i]; }

        /// <summary>The marker on scenes nobody has written yet.</summary>
        public const string DraftMark = "[DRAFT]";

        /// <summary>A name turned into an id: "The Pearl Tide" gives "thepearltide".</summary>
        public static string Slug(string s)
        {
            var b = new StringBuilder();
            foreach (char ch in (s ?? "").ToLowerInvariant()) if ((ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9')) b.Append(ch);
            return b.ToString();
        }

        /// <summary>The item picture an event's currency uses: "Moon Pearl" is Art/Items/item_moonpearl.png.</summary>
        public static string IconKey(Plan p) { return Slug(p.currency); }

        static string Or(string s, string fallback) { return string.IsNullOrEmpty(s) ? fallback : s; }

        /// <summary>A goal for each battle and trial, to start from: change them in the Event Lab once the enemies are settled.</summary>
        static readonly string[] StartGoals = { "skills:3", "elements:3", "rounds:10", "health:50", "heroes:4", "ults:2", "without:Healer", "elements:4", "rounds:10", "health:50", "ults:2", "heroes:4", "without:Healer", "rounds:14", "rounds:14" };
        static readonly string[] StartPlaces = { "City Dusk Clear+Festival", "Jungle Day Clear", "Courtyard Day Clear" };

        // ---------- what a fight is like ----------

        /// <summary>How the test team does in one fight at the level it's meant for: wins, wins with nobody knocked out, and wins that meet the special goal, in percent, and the average rounds.</summary>
        public static int[] Try(EventMission m, Func<string, CharacterData> hero, BattleConfig cfg)
        {
            var team = new List<CharacterData>();
            foreach (var id in TestTeam) { var c = hero(id); if (c != null) team.Add(c); }
            if (m.stage == null || team.Count == 0 || m.stage.waves.Count == 0 || m.stage.waves.Exists(w => w.enemies.Count == 0 || w.enemies.Contains(null))) return null;
            int won = 0, clean = 0, met = 0, rounds = 0, lv = Mathf.Min(cfg.maxLevel, m.stage.level + 1), mv = 1 + lv / 10;
            for (int k = 0; k < TestBattles; k++)
            {
                var l = new List<HeroEntry>();
                foreach (var c in team) l.Add(new HeroEntry { character = c, stats = Game.BaseStats(c, cfg, lv, 0, 0), atkLv = mv, skillLv = mv, ultLv = mv });
                BattleEngine b;
                BattleEngine.Simulate(m.stage, l, cfg, 300 + k, out b);
                rounds += b.round;
                if (!b.won) continue;
                var g = EventGoals.Check(m, b);
                won++; if (g[1]) clean++; if (g[2]) met++;
            }
            return new[] { won * 100 / TestBattles, clean * 100 / TestBattles, met * 100 / TestBattles, rounds / TestBattles };
        }

        /// <summary>The whole event. tier gives a monster's difficulty (1 to 10), so early battles use the weakest of the chosen monsters.</summary>
        public static ContentGenerator.JEvent Make(Plan p, Func<string, int> tier, List<ContentGenerator.JShopItem> storeTemplate)
        {
            var e = new ContentGenerator.JEvent
            {
                id = p.id, name = p.name, subtitle = p.subtitle, desc = p.desc, endDate = "", needStage = p.needStage, hero = p.hero, background = p.background,
                currencyName = p.currency, currencyIcon = IconKey(p), music = p.music
            };
            var pool = new List<string>(p.monsters);
            pool.Sort((a, b) => { int d = tier(a).CompareTo(tier(b)); return d != 0 ? d : string.CompareOrdinal(a, b); });
            var titles = p.sceneTitles; var beats = p.sceneBeats;
            Action<string, int> story = (id, s) => e.missions.Add(new ContentGenerator.JMission { id = id, name = Or(titles[s], "Story"), kind = "Story", desc = Or(beats[s], ""), scene = SceneId(p.id, s) });
            e.talk.AddRange(new[] { "Ready when you are, Weaver.", "We're getting there. Keep going!", "Only the trials are left now.", "We did it, Weaver. All of it!" });
            story("s1", 0);
            if (p.small)
            {
                story("s2", 4);
                e.minigame = new ContentGenerator.JMini { name = Or(p.miniGame, "Catch"), seconds = 30 };
                e.minigame.rewards.Add(new ContentGenerator.JReward { score = 15, kind = "Gems", amount = 100 });
                e.minigame.rewards.Add(new ContentGenerator.JReward { score = 30, kind = "Gems", amount = 200 });
                e.minigame.rewards.Add(new ContentGenerator.JReward { score = 45, kind = "SummonTicket", amount = 2 });
                return e;
            }
            for (int i = 0; i < 12; i++)
            {
                if (i == 4) story("s2", 1);
                if (i == 8) story("s3", 2);
                float k = i / 11f;
                var m = new ContentGenerator.JMission
                {
                    id = "b" + (i + 1).ToString("00"), name = Or(p.battles[i], "Battle " + (i + 1)), kind = "Battle", desc = p.lines[i] ?? "", bg = p.background,
                    level = Mathf.RoundToInt(Mathf.Lerp(p.firstLevel, p.lastLevel, k)), stamina = Stamina[i], currency = Reward[i], goal = StartGoals[i], goalReward = 20, place = StartPlaces[i / 4]
                };
                // two waves (three on the ninth), like Dawnfeather: two enemies first, then up to three
                m.waves.Add(Wave(pool, k, i, 2));
                m.waves.Add(Wave(pool, k, i + 1, i == 0 ? 2 : 3));
                if (i == 8) m.waves.Add(Wave(pool, k, i + 2, 2));
                e.missions.Add(m);
            }
            int[] stam = { 20, 25, 30 }, cur = { 100, 120, 150 }, tix = { 3, 3, 4 };
            for (int i = 0; i < 3; i++)
            {
                // the trials keep Dawnfeather's spacing: 11 and 6 levels under the last
                int lv = p.finalTrial - (i == 0 ? 11 : i == 1 ? 6 : 0);
                var m = new ContentGenerator.JMission
                {
                    id = "t" + (i + 1), name = Or(p.trials[i], "Trial " + (i + 1)), kind = "Trial", desc = p.lines[12 + i] ?? "", bg = i == 2 ? p.trialBackground : p.background,
                    level = Mathf.Max(1, lv), stamina = stam[i], currency = cur[i], tickets = tix[i], goal = StartGoals[12 + i], goalReward = 20, place = StartPlaces[2],
                    intro = i == 0 ? SceneId(p.id, 3) : "", outro = i == 2 ? SceneId(p.id, 4) : ""
                };
                m.waves.Add(Wave(pool, 0.7f, i, i == 2 ? 3 : 2));   // not the very strongest: the boss is the fight
                var last = Wave(pool, 0.7f, i + 1, 2);
                last.enemies.Insert(1, p.bosses[i]);
                m.waves.Add(last);
                e.missions.Add(m);
            }
            foreach (var s in storeTemplate)
            {
                var c = Copy(s);
                if (c.kind == "SummonTicket") c.desc = "One summon on any banner.";
                e.store.Add(c);
            }
            if (!string.IsNullOrEmpty(p.costume))
                e.store.Insert(0, Outfit("es_costume", p.costume, 800));
            int at = string.IsNullOrEmpty(p.costume) ? 0 : 1;
            foreach (var k in p.moreCostumes) if (!string.IsNullOrEmpty(k) && k != p.costume) e.store.Insert(at++, Outfit("es_costume_" + Slug(k), k, 400));
            e.minigame = new ContentGenerator.JMini { name = Or(p.miniGame, "Catch"), seconds = 30 };
            e.minigame.rewards.Add(new ContentGenerator.JReward { score = 15, kind = "EventCurrency", amount = 200 });
            e.minigame.rewards.Add(new ContentGenerator.JReward { score = 30, kind = "Gems", amount = 200 });
            e.minigame.rewards.Add(new ContentGenerator.JReward { score = 45, kind = "SummonTicket", amount = 2 });
            e.minigame.rewards.Add(new ContentGenerator.JReward { score = 60, kind = "SummonTicket", amount = 3 });
            return e;
        }

        /// <summary>n monsters from a window of three that slides from the weakest to the strongest as the event goes on.</summary>
        static ContentGenerator.JWave Wave(List<string> pool, float k, int turn, int n)
        {
            var w = new ContentGenerator.JWave();
            if (pool.Count == 0) return w;
            int span = Mathf.Min(3, pool.Count), from = Mathf.RoundToInt(k * (pool.Count - span));
            for (int i = 0; i < n; i++) w.enemies.Add(pool[from + (turn + i) % span]);
            return w;
        }

        /// <summary>A costume for the store: "finn/pirate-captain" is sold as "Pirate Captain", for Xook.</summary>
        static ContentGenerator.JShopItem Outfit(string id, string key, int price)
        {
            int cut = key.IndexOf('/');
            string who = Title(cut > 0 ? key.Substring(0, cut) : ""), what = Title(key.Substring(cut + 1));
            if (who == "Rowan") who = "Mazātl";   // his id kept his first name
            return new ContentGenerator.JShopItem { id = id, name = what, desc = "A costume for " + who + ".", kind = "Costume", costume = key, price = price, amount = 1, lifetimeLimit = 1, icon = "" };
        }

        static string Title(string s)
        {
            var w = s.Split('-');
            for (int i = 0; i < w.Length; i++) if (w[i].Length > 0) w[i] = char.ToUpperInvariant(w[i][0]) + w[i].Substring(1);
            return string.Join(" ", w);
        }

        static ContentGenerator.JShopItem Copy(ContentGenerator.JShopItem s)
        {
            return new ContentGenerator.JShopItem { id = s.id, name = s.name, desc = s.desc, kind = s.kind, section = s.section, currency = s.currency, icon = s.icon, costume = s.costume, price = s.price, amount = s.amount, dailyLimit = s.dailyLimit, lifetimeLimit = s.lifetimeLimit };
        }

        /// <summary>The five scenes as drafts: what should happen, for whoever writes them. They play, so the event can be tested at once.</summary>
        public static List<ContentGenerator.JStory> Scenes(Plan p)
        {
            var l = new List<ContentGenerator.JStory>();
            for (int i = 0; i < 5; i++)
            {
                var s = new ContentGenerator.JStory { id = SceneId(p.id, i), owner = "", episode = -1, title = Or(p.sceneTitles[i], "Scene " + (i + 1)), background = i == 4 ? p.trialBackground : p.background };
                if (p.scripts[i] != null) foreach (var x in p.scripts[i]) s.lines.Add(ScriptLine(x));
                else s.lines.Add(new ContentGenerator.JLine { kind = "Narrate", speaker = "", text = DraftMark + " " + Or(p.sceneBeats[i], "Write this scene.") });
                l.Add(s);
            }
            return l;
        }

        static ContentGenerator.JLine ScriptLine(string x)
        {
            var a = x.Split('|');
            if (a[0] == "*") return new ContentGenerator.JLine { kind = "Narrate", speaker = "", text = a[1] };
            if (a[0].StartsWith("?"))
            {
                var c = new ContentGenerator.JLine { kind = "Choice", speaker = a[0].Substring(1), text = "" };
                for (int i = 1; i + 1 < a.Length; i += 2) c.choices.Add(new ContentGenerator.JChoice { text = a[i], reply = a[i + 1] });
                return c;
            }
            var who = a[0].Split('/');
            return new ContentGenerator.JLine { kind = "Say", speaker = who[0], emotion = who.Length > 1 ? who[1].ToLowerInvariant() : "", text = a[1] };
        }

        /// <summary>What stops a plan from being made, or null.</summary>
        public static string Problem(Plan p, Func<string, bool> eventExists, Func<string, bool> enemyExists)
        {
            if (string.IsNullOrEmpty(p.name)) return "Give the event a name.";
            if (string.IsNullOrEmpty(p.id) || p.id != Slug(p.id)) return "The id can only have small letters and numbers.";
            if (eventExists(p.id)) return "There is already an event with the id " + p.id + ".";
            if (string.IsNullOrEmpty(Slug(p.currency))) return "Name the event's currency (one of them, like Moon Pearl).";
            if (p.small) return null;
            if (p.monsters.Count == 0) return "Pick at least one monster.";
            foreach (var b in p.bosses) if (string.IsNullOrEmpty(b) || !enemyExists(b)) return "Pick a boss for each trial.";
            if (p.firstLevel < 1 || p.lastLevel < p.firstLevel) return "The last battle's level can't be under the first's.";
            if (p.finalTrial - 11 < p.lastLevel) return "The last trial should be at least 11 levels over the last battle, so the first trial isn't easier than it.";
            return null;
        }

        // ---------- checking ----------

        /// <summary>Things in an event that would look or play wrong. Empty when it's ready.</summary>
        public static List<string> Check(EventData e)
        {
            var l = new List<string>();
            if (string.IsNullOrEmpty(e.id) || e.id != Slug(e.id)) l.Add("Its id should only have small letters and numbers.");
            if (e.featuredHero == null) l.Add("No featured hero: his picture is missing from the event card and the mini-game.");
            if (e.background == null) l.Add("No background picture.");
            if (string.IsNullOrEmpty(e.currencyName)) l.Add("The currency has no name.");
            var ids = new HashSet<string>(); int last = 0, battles = 0, trials = 0, stories = 0;
            foreach (var m in e.missions)
            {
                if (m == null) continue;
                string n = m.displayName;
                if (!ids.Add(m.id)) l.Add("Two missions share the id " + m.id + ": clearing one would clear both.");
                if (m.kind == EventMissionKind.Story)
                {
                    stories++;
                    if (m.scene == null) l.Add(n + ": no scene to play."); else CheckScene(m.scene, n, l);
                    continue;
                }
                if (m.kind == EventMissionKind.Trial) trials++; else battles++;
                if (m.stage == null) { l.Add(n + ": no battle set up."); continue; }
                if (m.stage.waves.Count == 0) l.Add(n + ": no enemies.");
                bool boss = false;
                for (int w = 0; w < m.stage.waves.Count; w++)
                {
                    var en = m.stage.waves[w].enemies;
                    if (en.Count == 0 || en.Contains(null)) l.Add(n + ": wave " + (w + 1) + " is empty or has a missing enemy.");
                    if (en.Count > 4) l.Add(n + ": wave " + (w + 1) + " has " + en.Count + " enemies; the screen fits 4.");
                    foreach (var x in en) if (x != null && x.isBoss) boss = true;
                }
                if (m.kind == EventMissionKind.Trial && !boss) l.Add(n + ": a trial without a boss.");
                if (m.stage.level < last) l.Add(n + ": level " + m.stage.level + " is easier than the mission before it (" + last + ").");
                last = m.stage.level;
                if (string.IsNullOrEmpty(m.goal)) l.Add(n + ": no special goal, so its three goals aren't shown."); else if (EventGoals.Problem(m.goal) != null) l.Add(n + ": its goal doesn't work: " + EventGoals.Problem(m.goal) + ".");
                StageChoice place; if (!BattleStagePlaces.Parse(m.stage.battlePlace, out place)) l.Add(n + ": no battle place picked, so it plays in the courtyard.");
                if (m.staminaCost <= 0) l.Add(n + ": costs no stamina, so it can be farmed for free.");
                if (m.currencyReward <= 0) l.Add(n + ": gives no " + e.currencyName + "s.");
                if (m.stage.introScene != null) CheckScene(m.stage.introScene, n + " (before)", l);
                if (m.stage.outroScene != null) CheckScene(m.stage.outroScene, n + " (after)", l);
            }
            bool small = battles == 0 && trials == 0;   // a small event: scenes and a game, like Ari's regatta
            if (small && !e.HasGame) l.Add("No fights and no mini-game: there is nothing to do in it.");
            if (battles == 0 && !small) l.Add("No battles.");
            if (trials == 0 && !small) l.Add("No trials.");
            if (stories == 0) l.Add("No story missions.");
            if (e.store.Count == 0 && !small) l.Add("The event store is empty.");
            var sid = new HashSet<string>();
            foreach (var s in e.store)
            {
                if (s == null) continue;
                if (!sid.Add(s.id)) l.Add("Two store items share the id " + s.id + ": they would share one purchase limit.");
                if (s.price <= 0) l.Add(s.displayName + " is free.");
                if (s.kind == ShopItemKind.Costume)
                {
                    if (string.IsNullOrEmpty(s.costume)) l.Add(s.displayName + ": no costume chosen.");
                    if (s.lifetimeLimit != 1) l.Add(s.displayName + ": a costume needs a lifetime limit of 1.");
                }
                else if (s.icon == null) l.Add(s.displayName + ": no picture.");
                if (s.kind == ShopItemKind.EventCurrency) l.Add(s.displayName + ": sells the event's own currency.");
            }
            if (e.talk == null || e.talk.Count < 4) l.Add("The featured hero has no lines beside the missions (4: at the start, on the way, trials left, all done).");
            if (e.HasGame && e.miniGameRewards.Count == 0) l.Add("The mini-game has no rewards.");
            return l;
        }

        static void CheckScene(StoryScene s, string where, List<string> l)
        {
            if (s.lines.Count == 0) { l.Add(where + ": the scene is empty."); return; }
            foreach (var x in s.lines) if (x.text != null && x.text.Contains(DraftMark)) { l.Add(where + ": the scene \"" + s.title + "\" isn't written yet."); return; }
        }

        // ---------- economy ----------

        public class Economy
        {
            public int clearStamina, clearCurrency, clearTickets, clearGems, storeCost, miniCurrency, goalCurrency, leftToEarn, staminaToEmpty;
            public string bestMission = "";
            public float bestRate;
        }

        /// <summary>What one clear gives, what the limited store costs, and the stamina needed to buy all of it.</summary>
        public static Economy Add(EventData e)
        {
            var r = new Economy();
            foreach (var m in e.missions)
            {
                if (m == null || m.kind == EventMissionKind.Story) continue;
                r.clearStamina += m.staminaCost; r.clearCurrency += m.currencyReward; r.clearTickets += m.firstClearTickets; r.clearGems += m.firstClearGems;
                if (EventGoals.Has(m)) r.goalCurrency += m.goalReward * EventGoals.Count;
                float rate = m.staminaCost > 0 ? m.currencyReward / (float)m.staminaCost : 0f;
                if (rate > r.bestRate) { r.bestRate = rate; r.bestMission = m.displayName; }
            }
            foreach (var s in e.store) if (s != null && s.enabled) r.storeCost += s.price * Mathf.Max(0, s.lifetimeLimit);
            foreach (var x in e.miniGameRewards) if (x != null && x.kind == ShopItemKind.EventCurrency) r.miniCurrency += x.amount;
            r.leftToEarn = Mathf.Max(0, r.storeCost - r.clearCurrency - r.goalCurrency - r.miniCurrency);
            r.staminaToEmpty = r.clearStamina + (r.bestRate > 0 ? Mathf.CeilToInt(r.leftToEarn / r.bestRate) : 0);
            return r;
        }

        // ---------- difficulty ----------

        /// <summary>The team the difficulty test plays: the five starting heroes, without Ascension or weapons.</summary>
        static readonly string[] TestTeam = { "pip", "bram", "hector", "rowan", "reyn" };
        const int TestBattles = 40, TestTop = 60;

        /// <summary>The lowest hero level at which the starting team wins at least 8 in 10 auto battles (61 = not even at 60; 0 = can't be tested).
        /// Real players have better teams and gear, so compare the numbers with another event's instead of reading them as advice.</summary>
        public static int LevelNeeded(StageData st, Func<string, CharacterData> hero, BattleConfig cfg)
        {
            if (st == null || st.waves.Count == 0 || st.waves.Exists(w => w.enemies.Count == 0 || w.enemies.Contains(null))) return 0;
            var team = new List<CharacterData>();
            foreach (var id in TestTeam) { var c = hero(id); if (c != null) team.Add(c); }
            if (team.Count == 0) return 0;
            int lo = 1, hi = TestTop + 1;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2, won = 0;
                for (int k = 0; k < TestBattles; k++)
                {
                    var l = new List<HeroEntry>();
                    int mv = 1 + mid / 10;
                    foreach (var c in team) l.Add(new HeroEntry { character = c, stats = Game.BaseStats(c, cfg, mid, 0, 0), atkLv = mv, skillLv = mv, ultLv = mv });
                    if (BattleEngine.Simulate(st, l, cfg, 300 + k).won) won++;
                }
                if (won * 10 >= TestBattles * 8) hi = mid; else lo = mid + 1;
            }
            return lo;
        }

        // ---------- from the game's data to the content file ----------

        /// <summary>An event as content. Keys that can't be read back from the project (a picture that isn't there yet) come from old.</summary>
        public static ContentGenerator.JEvent From(EventData e, ContentGenerator.JEvent old, Func<UnityEngine.Object, string> fileName, Func<Sprite, string> backgroundKey)
        {
            var j = new ContentGenerator.JEvent
            {
                id = e.id, name = e.displayName, subtitle = e.subtitle, desc = e.description, startDate = e.startDate, endDate = e.endDate, needStage = e.needStage, hero = e.featuredHero != null ? e.featuredHero.id : "",
                background = Or(backgroundKey(e.background), old != null ? old.background : ""), currencyName = e.currencyName,
                currencyIcon = Or(ItemKey(e.currencyIcon, fileName), old != null ? old.currencyIcon : ""), music = Or(e.music != null ? fileName(e.music) : "", old != null ? old.music : "")
            };
            if (e.talk != null) j.talk.AddRange(e.talk);
            foreach (var m in e.missions)
            {
                if (m == null) continue;
                var om = old == null ? null : old.missions.Find(x => x.id == m.id);
                var jm = new ContentGenerator.JMission { id = m.id, name = m.displayName, kind = m.kind.ToString(), desc = m.description, scene = m.scene != null ? m.scene.id : "" };
                if (m.kind != EventMissionKind.Story)
                {
                    jm.stamina = m.staminaCost; jm.currency = m.currencyReward; jm.tickets = m.firstClearTickets; jm.gems = m.firstClearGems; jm.goal = m.goal ?? ""; jm.goalReward = m.goalReward;
                    if (m.stage != null)
                    {
                        jm.level = m.stage.level; jm.power = m.stage.enemyPower; jm.attack = m.stage.enemyAttack; jm.place = m.stage.battlePlace ?? ""; jm.soloHero = m.stage.soloHero ?? ""; jm.winAt = m.stage.winAt; if (m.stage.loans != null) jm.loans.AddRange(m.stage.loans);
                        jm.bg = Or(backgroundKey(m.stage.background), om != null ? om.bg : "");
                        jm.intro = m.stage.introScene != null ? m.stage.introScene.id : ""; jm.outro = m.stage.outroScene != null ? m.stage.outroScene.id : "";
                        foreach (var w in m.stage.waves) { var jw = new ContentGenerator.JWave(); foreach (var x in w.enemies) if (x != null) jw.enemies.Add(x.id); jm.waves.Add(jw); }
                    }
                }
                j.missions.Add(jm);
            }
            foreach (var s in e.store)
            {
                if (s == null) continue;
                var os = old == null ? null : old.store.Find(x => x.id == s.id);
                j.store.Add(new ContentGenerator.JShopItem { id = s.id, name = s.displayName, desc = s.description, kind = s.kind.ToString(), costume = s.costume, price = s.price, amount = s.amount, lifetimeLimit = s.lifetimeLimit, icon = Or(ItemKey(s.icon, fileName), os != null ? os.icon : "") });
            }
            j.minigame = new ContentGenerator.JMini { name = e.miniGameName, kind = e.miniGame.ToString(), seconds = e.miniGameSeconds };
            foreach (var r in e.miniGameRewards) if (r != null) j.minigame.rewards.Add(new ContentGenerator.JReward { score = r.score, kind = r.kind.ToString(), amount = r.amount });
            return j;
        }

        static string ItemKey(Sprite s, Func<UnityEngine.Object, string> fileName)
        {
            string n = s != null ? fileName(s) : "";
            return n != null && n.StartsWith("item_") ? n.Substring(5) : "";
        }

        /// <summary>Every scene an event plays, once each.</summary>
        public static List<StoryScene> ScenesOf(EventData e)
        {
            var l = new List<StoryScene>();
            Action<StoryScene> add = s => { if (s != null && !l.Contains(s)) l.Add(s); };
            foreach (var m in e.missions) if (m != null) { add(m.scene); if (m.stage != null) { add(m.stage.introScene); add(m.stage.outroScene); } }
            return l;
        }

        public static ContentGenerator.JStory From(StoryScene s, Func<Sprite, string> backgroundKey, string oldBackground)
        {
            var j = new ContentGenerator.JStory { id = s.id, owner = "", episode = -1, title = s.title, background = Or(backgroundKey(s.background), oldBackground) };
            foreach (var x in s.lines)
            {
                var l = new ContentGenerator.JLine
                {
                    kind = x.kind.ToString(), speaker = x.speaker != null ? x.speaker.id : x.enemySpeaker != null ? "enemy:" + x.enemySpeaker.id : "", text = x.text, name = x.speakerNameOverride, label = x.label,
                    bg = x.background != null ? backgroundKey(x.background) : "", emotion = x.emotion == Emotion.Neutral ? "" : x.emotion.ToString().ToLowerInvariant(), enter = x.enter, exit = x.exit, at = x.at, react = x.react
                };
                if (string.IsNullOrEmpty(x.enter) && !string.IsNullOrEmpty(x.exit)) l.to = x.side; else l.from = x.side;
                foreach (var c in x.choices) l.choices.Add(new ContentGenerator.JChoice { text = c.text, reply = c.reply, jump = c.jumpLabel });
                j.lines.Add(l);
            }
            return j;
        }

        // ---------- the content file's text ----------

        static string Q(string s)
        {
            var b = new StringBuilder("\"");
            foreach (char ch in s ?? "")
            {
                if (ch == '\\') b.Append("\\\\"); else if (ch == '"') b.Append("\\\""); else if (ch == '\n') b.Append("\\n"); else if (ch == '\r') { } else if (ch == '\t') b.Append("\\t");
                else if (ch < ' ') b.Append("\\u").Append(((int)ch).ToString("x4")); else b.Append(ch);
            }
            return b.Append('"').ToString();
        }

        /// <summary>Writes one JSON object, a field per line, leaving out empty optional fields.</summary>
        class Obj
        {
            readonly List<string> f = new List<string>(); readonly string pad;
            public Obj(int indent) { pad = new string(' ', indent); }
            public Obj S(string k, string v, bool always = false) { if (always || !string.IsNullOrEmpty(v)) f.Add(Q(k) + ": " + Q(v)); return this; }
            public Obj N(string k, int v, bool always = true) { if (always || v != 0) f.Add(Q(k) + ": " + v.ToString(CultureInfo.InvariantCulture)); return this; }
            public Obj F(string k, float v) { f.Add(Q(k) + ": " + v.ToString("0.####", CultureInfo.InvariantCulture)); return this; }
            public Obj Raw(string k, string v) { f.Add(Q(k) + ": " + v); return this; }
            public override string ToString() { return pad + "{\n" + pad + " " + string.Join(",\n" + pad + " ", f.ToArray()) + "\n" + pad + "}"; }
        }

        static string List(List<string> items, int indent)
        {
            return items.Count == 0 ? "[]" : "[\n" + string.Join(",\n", items.ToArray()) + "\n" + new string(' ', indent) + "]";
        }

        public static string Json(ContentGenerator.JEvent e)
        {
            var ms = new List<string>();
            foreach (var m in e.missions)
            {
                var o = new Obj(4).S("id", m.id, true).S("name", m.name, true).S("kind", m.kind, true).S("desc", m.desc, true);
                if (m.kind == "Story") o.S("scene", m.scene, true).N("stamina", 0).N("currency", 0);
                else
                {
                    var ws = new List<string>();
                    foreach (var w in m.waves) { var es = new List<string>(); foreach (var x in w.enemies) es.Add("        " + Q(x)); ws.Add(new Obj(6).Raw("enemies", List(es, 7)).ToString()); }
                    o.N("level", m.level).F("power", m.power > 0 ? m.power : 1f).F("attack", m.attack > 0 ? m.attack : 1f).Raw("waves", List(ws, 5)).N("stamina", m.stamina).N("currency", m.currency).N("tickets", m.tickets, false).N("gems", m.gems, false).S("bg", m.bg).S("intro", m.intro).S("outro", m.outro).S("goal", m.goal).N("goalReward", m.goalReward, false).S("place", m.place).S("soloHero", m.soloHero);
                    if (m.winAt > 0f) o.F("winAt", m.winAt);
                    if (m.loans != null && m.loans.Count > 0) { var ls = new List<string>(); foreach (var x in m.loans) ls.Add("      " + Q(x)); o.Raw("loans", List(ls, 5)); }
                }
                ms.Add(o.ToString());
            }
            var st = new List<string>();
            foreach (var s in e.store)
                st.Add(new Obj(4).S("id", s.id, true).S("name", s.name, true).S("desc", s.desc, true).S("kind", s.kind, true).S("costume", s.costume).N("price", s.price).N("amount", s.amount).N("lifetimeLimit", s.lifetimeLimit).S("icon", s.icon).ToString());
            var tk = new List<string>(); foreach (var t in e.talk) tk.Add("    " + Q(t));
            var o2 = new Obj(2).S("id", e.id, true).S("name", e.name, true).S("subtitle", e.subtitle, true).S("desc", e.desc, true).S("startDate", e.startDate).S("endDate", e.endDate, true).S("needStage", e.needStage).S("hero", e.hero, true).S("background", e.background, true)
                .S("currencyName", e.currencyName, true).S("currencyIcon", e.currencyIcon, true).Raw("talk", List(tk, 3)).Raw("missions", List(ms, 3)).Raw("store", List(st, 3));
            if (e.minigame != null)
            {
                var rs = new List<string>();
                foreach (var r in e.minigame.rewards) rs.Add(new Obj(5).N("score", r.score).S("kind", r.kind, true).N("amount", r.amount).ToString());
                o2.Raw("minigame", new Obj(3).S("name", e.minigame.name, true).S("kind", e.minigame.kind).F("seconds", e.minigame.seconds).Raw("rewards", List(rs, 4)).ToString().TrimStart());
            }
            return o2.S("music", e.music).ToString();
        }

        public static string Json(ContentGenerator.JStory s)
        {
            var ls = new List<string>();
            foreach (var l in s.lines)
            {
                var cs = new List<string>();
                foreach (var c in l.choices) cs.Add(new Obj(6).S("text", c.text, true).S("reply", c.reply, true).S("jump", c.jump).ToString());
                ls.Add(new Obj(4).S("kind", l.kind, true).S("speaker", l.speaker, true).S("name", l.name).S("text", l.text, true).S("label", l.label).S("bg", l.bg).S("emotion", l.emotion).S("enter", l.enter).S("exit", l.exit)
                    .S("from", l.from).S("to", l.to).S("at", l.at).S("react", l.react).Raw("choices", List(cs, 5)).ToString());
            }
            return new Obj(2).S("id", s.id, true).S("owner", s.owner, true).N("episode", s.episode).S("title", s.title, true).S("background", s.background, true).Raw("lines", List(ls, 3)).ToString();
        }

        /// <summary>The top-level array called key: where each of its items starts and ends (end is past the item).</summary>
        static bool Items(string text, string key, out int open, out int close, List<int[]> items)
        {
            open = close = -1;
            int depth = 0; bool str = false; int strStart = 0; string lastTop = null; int start = -1;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (str)
                {
                    if (c == '\\') i++;
                    else if (c == '"') { str = false; if (depth == 1) lastTop = text.Substring(strStart, i - strStart); }
                    continue;
                }
                if (c == '"') { str = true; strStart = i + 1; }
                else if (c == '{' || c == '[')
                {
                    depth++;
                    if (depth == 2 && c == '[' && open < 0 && lastTop == key) open = i;
                    if (depth == 3 && open >= 0) start = i;
                }
                else if (c == '}' || c == ']')
                {
                    depth--;
                    if (depth == 2 && open >= 0) items.Add(new[] { start, i + 1 });
                    if (depth == 1 && open >= 0) { close = i; return true; }
                }
            }
            return false;
        }

        static string IdOf(string item)
        {
            // the item's own id: the first "id" key directly inside it
            int depth = 0; bool str = false; int from = 0; string word = null; bool wantValue = false;
            for (int i = 0; i < item.Length; i++)
            {
                char c = item[i];
                if (str)
                {
                    if (c == '\\') i++;
                    else if (c == '"') { str = false; string w = item.Substring(from, i - from); if (depth == 1) { if (wantValue && word == "id") return w; word = w; wantValue = false; } }
                    continue;
                }
                if (c == '"') { str = true; from = i + 1; }
                else if (c == ':') wantValue = true;
                else if (c == '{' || c == '[') depth++;
                else if (c == '}' || c == ']') depth--;
            }
            return null;
        }

        /// <summary>Puts an item into a top-level array: over the one with the same id, else at the end. Nothing else in the file changes.</summary>
        public static string Put(string text, string key, string id, string json)
        {
            string nl = text.Contains("\r\n") ? "\r\n" : "\n";
            json = json.Replace("\r\n", "\n").Replace("\n", nl);
            int open, close; var items = new List<int[]>();
            if (!Items(text, key, out open, out close, items)) throw new Exception("The content file has no " + key + " list.");
            foreach (var it in items)
                if (IdOf(text.Substring(it[0], it[1] - it[0])) == id) return text.Substring(0, it[0]) + json.TrimStart() + text.Substring(it[1]);
            if (items.Count == 0) return text.Substring(0, open + 1) + nl + json + nl + " " + text.Substring(close);
            int end = items[items.Count - 1][1];
            return text.Substring(0, end) + "," + nl + json + text.Substring(end);
        }

        /// <summary>Takes an item out of a top-level array. Unchanged when it isn't there.</summary>
        public static string Take(string text, string key, string id)
        {
            int open, close; var items = new List<int[]>();
            if (!Items(text, key, out open, out close, items)) return text;
            for (int i = 0; i < items.Count; i++)
            {
                if (IdOf(text.Substring(items[i][0], items[i][1] - items[i][0])) != id) continue;
                if (i > 0) return text.Substring(0, items[i - 1][1]) + text.Substring(items[i][1]);
                return text.Substring(0, items[0][0]) + text.Substring(items.Count > 1 ? items[1][0] : items[0][1]);
            }
            return text;
        }

        // ---------- briefs ----------

        /// <summary>What Muse has to draw for an event, ready to paste.</summary>
        public static string ArtBrief(EventData e, Func<string, bool> exists)
        {
            var b = new StringBuilder();
            string cur = Slug(e.currencyName);
            b.Append("Art for the Sunweaver event \"" + e.displayName + "\" (" + e.subtitle + ")\n" + e.description + "\n");
            b.Append("Featured hero: " + (e.featuredHero != null ? e.featuredHero.displayName : "none yet") + "\n\nNeeded:\n");
            string bg = "bg_" + e.id + ".png", ic = "item_" + cur + ".png";
            if (!exists("Art/Backgrounds/" + bg)) b.Append("1. " + bg + ": the event's place, 16:9, 1920 x 1080, no people or text. Keep the left third calm; the title sits there.\n");
            if (!exists("Art/Items/" + ic)) b.Append("2. " + ic + ": one " + e.currencyName + ", PNG, transparent, square, 512 x 512. It must read clearly at 40 pixels.\n");
            var bosses = new List<string>();
            foreach (var m in e.missions) if (m != null && m.kind == EventMissionKind.Trial && m.stage != null) foreach (var w in m.stage.waves) foreach (var x in w.enemies) if (x != null && x.isBoss && !bosses.Contains(x.displayName)) bosses.Add(x.displayName);
            b.Append("\nThe trial bosses are set to: " + string.Join(", ", bosses.ToArray()) + ". If this event should have bosses of its own, propose them.\n");
            b.Append("Rules: male playable heroes only, no apes, no new bulls or jackals. Keep young heroes modest and age-appropriate.\n");
            return b.ToString();
        }

        /// <summary>What has to be written for an event, ready to paste.</summary>
        public static string WritingBrief(EventData e)
        {
            var b = new StringBuilder();
            b.Append("Write the scenes for the Sunweaver event \"" + e.displayName + "\" (id " + e.id + ").\n" + e.description + "\nFeatured hero: " + (e.featuredHero != null ? e.featuredHero.displayName : "none yet") + "\n\n");
            foreach (var s in ScenesOf(e))
            {
                b.Append(s.id + ", \"" + s.title + "\": ");
                var draft = s.lines.Find(x => x.text != null && x.text.Contains(DraftMark));
                b.Append(draft != null ? draft.text.Replace(DraftMark, "").Trim() + "\n" : "already written (" + s.lines.Count + " lines)\n");
            }
            b.Append("\nMissions that need a one-line description:");
            bool any = false;
            foreach (var m in e.missions) if (m != null && string.IsNullOrEmpty(m.description)) { b.Append("\n- " + m.displayName); any = true; }
            if (!any) b.Append(" none");
            b.Append("\n\nKyle approves the lines before they go in. No Act 2 spoilers.\n");
            return b.ToString();
        }
    }
}
