using System;
using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// Town stories since 1 Jan 2027 (Kyle found two errands a day a chore): one waits at a time, for as long as you like, each happens once, and
    /// whoever asked remembers it (After). They were:
    /// Favours (owner, 26 Dec 2026: "The Hearth plan", step 5; the first twelve are in the review doc under "Favours", the last three are only here): two a day at the
    /// Hearth, one of them for a pair (Kyle, 28 Dec: was three, at 20 beans each). Somebody asks, you pick who helps, he gets his line (or the favour's "anyone else" line),
    /// and one small choice changes the reply. The right hero earns more bond, and the right pair counts toward their pair scene
    /// (step 6). A hero helps once a day. These are Act 1's, set in the city; in Act 2 the camp's people ask their own (Camp.cs).
    /// </summary>
    public static class Favours
    {
        public class Favour
        {
            public string id, title, place;
            /// <summary>Who asks: a hero's id, or just a name for one of the townsfolk.</summary>
            public string hero, asker;
            /// <summary>What it needs ("Needs careful hands.") and the asking itself.</summary>
            public string needs, ask;
            public bool pair;
            /// <summary>The right heroes and their lines (a pair favour: exactly the two, in speaking order).</summary>
            public string[,] right;
            /// <summary>What happens when the right pair goes, and what happens with anyone else ({0}, {1}: their names).</summary>
            public string together, other;
            /// <summary>The choice: what's in front of you, the two answers and the asker's two replies.</summary>
            public string moment, a, b, replyA, replyB;
            /// <summary>Whether the moment is the asker speaking.</summary>
            public bool asked;
            /// <summary>Extra beans for the first answer (Tenoch's bag).</summary>
            public int beansA;
        }

        /// <summary>One story at a time and each only once, so they pay well (Kyle, 1 Jan 2027: no more daily errands; were 30, 15, 10 and 30). RestDays: until the next one.</summary>
        public const int RestDays = 3, RightBond = 80, OtherBond = 50, AskerBond = 30, Beans = 300;

        static readonly List<Favour> all = Build();
        public static List<Favour> All { get { return all; } }

        static List<Favour> Build()
        {
            return new List<Favour>
            {
                new Favour { id = "nets", title = "Forty holes", place = "The Fishers' Dock", asker = "The old net-mender", needs = "Needs someone who knows nets.",
                    ask = "Something with teeth went through this one. I've got two hands, forty holes, and until dark.",
                    right = new[,] { { "finn", "...Something with teeth. Huh. Weird. Pass me the cord." }, { "pizo", "I can smell who did it. Big fellow. He'll be back." }, { "marrek", "First honest knot I've tied all week. Don't spread it around." } },
                    other = "{0} mends eleven holes and makes four new ones. The net-mender counts them twice.",
                    moment = "One knot's crooked, and she hasn't noticed.", a = "Tell her", b = "Let it be",
                    replyA = "I know. I was waiting to see if you'd say so.", replyB = "There's a crooked one here. ...I'll leave it. It'll let the little ones out." },
                new Favour { id = "baskets", title = "Nine baskets, one knee", place = "Chinampa Fields", asker = "Old Tenoch", needs = "Needs someone strong.",
                    ask = "Nine baskets of beans, and the knee won't do the landing steps today. If they're not at the market by noon, they sit in the sun and sulk.",
                    right = new[,] { { "bram", "Nine? I thought you said it was a job." }, { "brannoc", "Nine baskets. And where shall I put you?" }, { "ari", "I'll take them all at once! Stand back! ...Further back!" } },
                    other = "{0} gets all nine there. It takes nine trips, and by the sixth he's stopped talking.",
                    moment = "Tenoch holds out a bag of beans to pay you.", a = "Take it", b = "He should keep it", beansA = 10,
                    replyA = "Good. I don't like owing people. I'm too old to remember who.", replyB = "Keep it? I've got nine baskets of them. ...Come to supper, then. It's beans." },
                new Favour { id = "water", title = "Before the water does", place = "Chinampa Fields", asker = "The widow Yoatzin", needs = "Needs two who are quick.", pair = true,
                    ask = "The water's coming up on my side. The other fields need telling, and there are two landings, one at each end. Somebody's got to reach both before it does.",
                    right = new[,] { { "kusi", "I'll take the far one. I like far." }, { "tavi", "I like far too! That's not fair!" } },
                    together = "They both come back saying that they got there first. They went to different landings.",
                    other = "{0} and {1} run to the same landing. Then, after a short talk, they run to the other one.",
                    moment = "Yoatzin looks at her field, which is already under. \"I plant it every year. Am I being foolish?\"", a = "\"Why plant it again?\"", b = "\"What will you plant next?\"",
                    replyA = "Because one year it won't flood, and I'd feel silly.", replyB = "Squash. It floats. ...For a bit." },
                new Favour { id = "garlands", title = "Forty garlands", place = "The East Ring Market", asker = "The flower-seller", needs = "Needs careful hands.",
                    ask = "Forty garlands for the temple by sundown, and my fingers stopped listening to me at twelve.",
                    right = new[,] { { "lanu", "Flowers are easy. You just don't rush them. Everyone rushes them." }, { "rowan", "You have to ask them first. ...They said yes!" }, { "nilo", "That's not orange. That's six oranges! Who's been calling this orange?" } },
                    other = "{0} strings one garland in the time she takes to do six. She hangs it at the back, where it's dark.",
                    moment = "She's kept one garland aside, and she hasn't said who it's for.", a = "Ask her", b = "Don't ask",
                    replyA = "My son. He always liked the small ones.", replyB = "You're not going to ask? ...It's for my boy. There. I found I wanted to tell you." },
                new Favour { id = "supper", title = "Thirty for supper", place = "The Tavern", asker = "The tavern keeper", needs = "Needs someone who can cook.",
                    ask = "Cook's got a fever, and I've got thirty for supper. I can do the stew or I can do the talking. I can't do both. I've tried. It gets in the stew.",
                    right = new[,] { { "renzo", "Thirty? That's a quiet morning. Where's your big pot?" }, { "ollin", "I've counted the bowls. You're two short. I've sent for two." }, { "kael", "I know eleven dishes. ...Twelve. One's my mother's." } },
                    other = "{0} burns the first pot. The tavern keeper calls it tonight's special. It sells out.",
                    moment = "There's one bowl left, and a porter asleep in the corner who can't pay.", a = "Wake him for it", b = "Leave it beside him",
                    replyA = "Gone in four breaths. Heh. Don't tell the others I've gone soft.", replyB = "He'll wake up and think he ordered it. He'll be trying to pay me for a week." },
                new Favour { id = "turkeys", title = "Only a little", place = "Palace Courtyard", hero = "pip", needs = "Needs someone quick, or very patient.",
                    ask = "The turkeys got out! All of them! I only opened the gate a little! ...There's one on the palace roof. He looks really pleased.",
                    right = new[,] { { "jasper", "A daring escape! Finally, a job that's worthy of me." }, { "reyn", "Don't chase them. Sit down. ...See? They hate being ignored." }, { "breno", "I know just how to get onto that roof. Don't ask how I know." } },
                    other = "{0} catches every turkey but one. The last one catches him.",
                    moment = "The one on the roof still won't come down.", a = "Leave him there", b = "Tempt him with maize",
                    replyA = "He's the lookout now. I'm giving him a rank.", replyB = "He came down! He ate it out of my hand! ...He bit me. It was friendly." },
                new Favour { id = "traders", title = "Too good a price", place = "The East Ring Market", asker = "The mask-seller", needs = "Needs two who know a trick when they see one.", pair = true,
                    ask = "Two traders from the coast are in my stall with a very good price. It's too good. I can smell the trick, but I can't see it.",
                    right = new[,] { { "marrek", "Smile at them. They hate that. It means you know." }, { "hildergrant", "The sack is light and the story is long. I've sold that sack." } },
                    together = "The traders remember that they're wanted somewhere else.",
                    other = "{0} and {1} look into it for an hour and buy a mask each. The traders leave anyway. Nobody's sure why.",
                    moment = "In the rush, they've left a sack behind.", a = "Send it after them", b = "Open it",
                    replyA = "You're better than I am. Quick, then, before I change my mind.", replyB = "Turkey feathers, painted green. He told me they were quetzal! ...They're rather well painted." },
                new Favour { id = "blankets", title = "Ninety-one", place = "The Palace Stair", hero = "ollin", needs = "Needs someone who notices things.",
                    ask = "There are ninety-one blankets. There were ninety-two. I've counted three times. I know it's only a blanket. But it's one of ours.",
                    right = new[,] { { "kesh", "Third balcony. A guard's got it. He snores. What? I notice things." }, { "vesper", "Kitchen roof. Somebody was sleeping up there. They folded it." }, { "jasper", "Found it! ...All right, I had it. I was about to find it." } },
                    other = "{0} brings back four blankets. None of them belong to the palace. Ollin returns them all, folded.",
                    moment = "Somebody took it because they were cold. What do I do about that?", asked = true, a = "\"Give it back to them.\"", b = "\"Put out a spare.\"",
                    replyA = "...Then ninety-one is the right number. I can live with ninety-one.", replyB = "A spare. By the back stair, where nobody has to ask. ...Yes. I'll fold it nicely." },
                new Favour { id = "atole", title = "An honest bowl", place = "The Palace Kitchens", asker = "Necahual", needs = "Needs someone who says what he thinks.",
                    ask = "Three pots of atole, and one festival. Everybody in this kitchen tells me they're all lovely. Bring me somebody who isn't afraid of me.",
                    right = new[,] { { "ozric", "That one's awful. That one's worse. ...Give me the third one again." }, { "xico", "The second. I won't say it twice." }, { "cuica", "The third. The others have no fire. I mean that. Put chilli in them." } },
                    other = "{0} says that they're all lovely. Necahual gives him a long look, and then a broom.",
                    moment = "She pushes a bowl across to you. \"Well?\"", a = "\"It needs honey.\"", b = "\"It's perfect.\"",
                    replyA = "It does. Thirty years, and nobody's dared to say so.", replyB = "Hm. You're as bad as the rest of them. ...Have another." },
                new Favour { id = "gate", title = "Name and reason", place = "The West Gate", asker = "The young guard", needs = "Needs two who can handle a crowd.", pair = true,
                    ask = "It's my first night on the gate alone, and there's a crowd coming back from the ballgame. I know the rule. I just don't know what to do when they all talk at once.",
                    right = new[,] { { "hector", "Name and reason. One at a time. Nobody shouts." }, { "tezca", "Name, reason, and who won! That's the new rule. I just made it." } },
                    together = "By midnight the line's longer than when they started, and nobody wants to go home.",
                    other = "{0} lets everybody in. {1} lets everybody out. It comes out about even.",
                    moment = "One got past me without a name. Do I tell the warden?", asked = true, a = "\"Tell him.\"", b = "\"Ask the next one twice.\"",
                    replyA = "I did. He said the ones who don't tell him are the ones he worries about.", replyB = "Twice. Right. ...Is that allowed? I'm going to say it's allowed." },
                new Favour { id = "moss", title = "Moss at dawn", place = "Palace Garden", hero = "elden", needs = "Needs two early risers.", pair = true,
                    ask = "I need moss from the old spring, and it must be picked at dawn. My knees and dawn aren't on speaking terms. Take two, please. One to pick, and one to hold the basket steady.",
                    right = new[,] { { "rowan", "Only take every third one. The others are busy growing." }, { "pip", "I guarded the basket! A frog tried it. I won." } },
                    together = "The basket comes back full. So do Tochin's pockets. That's the frog.",
                    other = "{0} and {1} bring back a full basket. About half of it is moss.",
                    moment = "There's a snail in here.", asked = true, a = "\"I'll take it back.\"", b = "\"Let it stay.\"",
                    replyA = "Quite right. It has a spring to get to. It'll want to start now.", replyB = "Very well. I shall call it Patience. It can live by the ink pots." },
                new Favour { id = "bigwords", title = "The big words", place = "The Temple Plaza", hero = "tzayul", needs = "Needs someone loud.",
                    ask = "The herald's lost his voice! He's only got the small words left. Somebody has to tell the whole plaza that the market's closing, and I'm not allowed to do the big ones yet.",
                    right = new[,] { { "ari", "MARKET'S CLOSING! ...Was that enough? I've got more." }, { "lumen", "What if it rhymed? It should rhyme. Give me a minute. Give me two." }, { "bram", "OI! GO HOME! ...Please." } },
                    other = "{0} says it perfectly, to the front row.",
                    moment = "There's one line left. It's only \"good night\". Do you think I could?", asked = true, a = "\"Go on.\"", b = "\"Wait for the herald.\"",
                    replyA = "GOOD NIGHT! ...They said it back. All of them. They said it BACK!", replyB = "Right. Yes. Rules. ...I'll whisper it. Nobody can tell me off for a whisper." },
                // step 6 (26 Dec; the owner left the text to Claude): one for Xook and Tochin, and two more for variety
                new Favour { id = "monster", title = "A hundred teeth", place = "Causeway", asker = "The schoolteacher", needs = "Needs two who aren't afraid of the water.", pair = true,
                    ask = "The little ones won't cross the bridge to school. They say there's a monster under it with a hundred teeth. I've told them there's no such thing. I'd like somebody to go and make sure.",
                    right = new[,] { { "finn", "Under the bridge? I swim there every morn... Oh. Oh no." }, { "pip", "It's all right, everybody! It's only Xook! He's on OUR side!" } },
                    together = "By noon there's a long line of children waiting to be pulled across the canal by the monster.",
                    other = "{0} and {1} look under the bridge all morning. They find one sandal, and a very surprised heron.",
                    moment = "The smallest one still won't put a foot on the bridge.", a = "Wait with her", b = "Hold out a hand",
                    replyA = "She went over last. She's told everyone that she was first.", replyB = "She took it. She hasn't let go of it since. You may have to stay for lessons." },
                new Favour { id = "kiln", title = "Sixty bowls", place = "The East Ring Market", asker = "The potter", needs = "Needs someone who understands a fire.",
                    ask = "My kiln's going cold with sixty bowls in it. Too cool and they're mud. Too hot and they're gravel. I've been up two nights with it, and I've started calling it names.",
                    right = new[,] { { "garrick", "Don't feed it. Let it breathe first. ...There. It was only sulking." }, { "toma", "Lots of little pieces, not one big one. Little fires add up." }, { "corin", "It's got a chill. I'd know one anywhere. Blankets on that side, please." } },
                    other = "{0} blows on it. It goes out. He blows on it again, and it comes back angry.",
                    moment = "Fifty-nine come out perfect. One has a dent in it, just the size of a thumb.", a = "Keep it", b = "Give it to the dog",
                    replyA = "That's my thumb. I fell asleep holding it. ...You keep it, then. Nobody else has got one.", replyB = "He's got eleven already. He's very proud of them." },
                new Favour { id = "dance", title = "The third step", place = "The Festival Steps", asker = "The dancing master", needs = "Needs someone who can dance.",
                    ask = "Twenty dancers, one festival, and they all go left on the third step except for one. I can't tell which one. I've begun to think that it's me.",
                    right = new[,] { { "cuica", "Stop looking at your feet! They know where they are. Look at ME." }, { "caelum", "The trick is to go the wrong way beautifully. The other nineteen will follow." } },
                    other = "{0} shows them how it's done. Now there are two who go the wrong way.",
                    moment = "It's the smallest dancer, at the back. She's been counting from the wrong foot, and she's mortified.", a = "Show her the right foot", b = "Turn the others round",
                    replyA = "She's got it! She's got it, and now she's telling everyone else.", replyB = "Twenty dancers, all going right. ...That's better. Why is that better? We'll keep it." },
            };
        }

        public static Favour Get(string id) { return all.Find(f => f.id == id) ?? Camp.AllFavours.Find(f => f.id == id); }

        // ---------- the day ----------

        /// <summary>A new day: the helpers are free again. What's been done stays done.</summary>
        static void Fresh()
        {
            var s = Game.Save;
            if (s.favoursDone == null) s.favoursDone = new List<string>();
            if (s.favourHelpers == null) s.favourHelpers = new List<string>();
            if (s.favourPairs == null) s.favourPairs = new List<PurchaseCount>();
            if (s.favourDay == Game.Today) return;
            s.favourDay = Game.Today; s.favourHelpers.Clear();
        }

        /// <summary>The city's stories, or the camp's in Act 2 (none when the camp's words aren't in this build).</summary>
        static List<Favour> Book { get { return !Hearth.Act2 ? all : Camp.Open ? Camp.AllFavours : none; } }
        static readonly List<Favour> none = new List<Favour>();

        /// <summary>The story that waits for you now, or null: one at a time, as long as you like; the next comes RestDays after you've helped.
        /// First those you have the right hero for.</summary>
        public static Favour Now()
        {
            Fresh();
            var s = Game.Save; var book = Book;
            if (book.Count == 0) return null;
            if (TestMode.On) return TestDone ? null : book[((TestStep % book.Count) + book.Count) % book.Count];
            var f = book.Find(x => x.id == s.storyNow && !s.favoursDone.Contains(x.id));
            if (f == null)
            {
                f = book.Find(x => !s.favoursDone.Contains(x.id) && Fits(x)) ?? book.Find(x => !s.favoursDone.Contains(x.id));
                s.storyNow = f != null ? f.id : "";
            }
            return f != null && string.CompareOrdinal(Game.Today, s.storyFrom ?? "") >= 0 ? f : null;
        }

        /// <summary>You have somebody who is right for it (both, for a pair).</summary>
        static bool Fits(Favour f)
        {
            int n = 0; for (int i = 0; i < f.right.GetLength(0); i++) if (Game.OwnedCharacters().Exists(c => Game.Card(c.id) == f.right[i, 0])) n++;
            return n >= (f.pair ? 2 : 1);
        }

        /// <summary>Test mode: which story waits, or all of them helped already (to hear what people say afterwards). Not saved.</summary>
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] public static int TestStep;
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] public static bool TestDone;

        /// <summary>What waits now: one story or none.</summary>
        public static List<Favour> Today() { var l = new List<Favour>(); var f = Now(); if (f != null) l.Add(f); return l; }
        public static List<Favour> Here() { return Today(); }

        // ---------- afterwards ----------

        /// <summary>The townsfolk you've helped who are at a place (HearthPlaces' names), with something to say; the heroes who asked say theirs
        /// among their own lines (After).</summary>
        public static List<Favour> Helped(string[] places)
        {
            return all.FindAll(f => string.IsNullOrEmpty(f.hero) && After(f.id).Length > 0 && Done(f) && System.Array.IndexOf(places, f.place) >= 0);
        }

        /// <summary>What a hero who asked has to say since you helped him.</summary>
        public static List<string> Since(string card)
        {
            var l = new List<string>();
            foreach (var f in all) if (f.hero == card && Done(f)) l.AddRange(After(f.id));
            return l;
        }

        /// <summary>What they say once you've helped (approved by Kyle, 1 Jan 2027). True whoever you sent and whatever you answered.</summary>
        public static string[] After(string id)
        {
            switch (id)
            {
                case "nets": return new[] { "Forty holes, and not one's come back. I check every morning.", "Something big goes round my nets now. Somebody must have had a word with it." };
                case "baskets": return new[] { "The knee's better. Don't tell anyone, or they'll want me to carry things.", "You're always welcome to supper. It's beans. It's always beans." };
                case "water": return new[] { "The squash came up. It floated for a bit, just like I said.", "Water's low today. I don't trust it." };
                case "garlands": return new[] { "I made a small one this morning. He'd have liked it.", "My fingers are listening again. Only until noon, but I'll take it." };
                case "supper": return new[] { "Cook's back on his feet. He says my stew's a crime. He's had three bowls.", "That porter came back to pay me. In squash. I've got so much squash." };
                case "turkeys": return new[] { "The turkeys have all got names now. That one's Captain.", "Nobody's escaped today! I've counted. Twice!" };
                case "traders": return new[] { "No more traders with good prices. I almost miss them.", "I've hung a scowling mask by the door. It's done wonders." };
                case "blankets": return new[] { "The blankets are all where they should be. Even the one that isn't.", "Somebody left a flower on the back stair. No name. I've put it in water." };
                case "atole": return new[] { "They've started telling me the truth in here. It's dreadful. Sit down.", "That pot's the honest one. Try it." };
                case "gate": return new[] { "Forty through today, and every one with a name. One of them had two.", "I said \"one at a time\", and they did it! They actually did it!" };
                case "moss": return new[] { "I pressed some of that moss in a book. It's still growing.", "Dawn came again this morning, I'm told. I slept through it, thank you." };
                case "bigwords": return new[] { "The herald's got his voice back! He let me do a medium word!", "I say good night to the plaza every evening now. Quietly. I think it likes it." };
                case "monster": return new[] { "They cross the bridge without me now. They wave at the water.", "Somebody's drawn the monster on my schoolroom wall. It's smiling." };
                case "kiln": return new[] { "The kiln's behaving. I've apologised for the names.", "Sixty more tomorrow. I've slept! You can tell, can't you?" };
                case "dance": return new[] { "Twenty dancers, one step. I cried. Don't tell them.", "The smallest one leads the line now. I follow her." };
            }
            return new string[0];
        }

        /// <summary>What the townsfolk who ask look like, by StoryPlayer.NpcKey (stand-ins from the city's citizens).</summary>
        static readonly Dictionary<string, string> looks = new Dictionary<string, string>
        {
            { "the_old_net-mender", "adult_kinkajou_woman" }, { "old_tenoch", "adult_peccary_man" }, { "the_widow_yoatzin", "adult_coati_woman" },
            { "the_flower-seller", "servant_rabbit_woman" }, { "the_tavern_keeper", "adult_kinkajou_man" }, { "the_mask-seller", "merchant_armadillo" },
            { "necahual", "servant_xolo_woman" }, { "the_young_guard", "soldier_ocelot" }, { "the_schoolteacher", "servant_deer_woman" },
            { "the_potter", "adult_coati_man" }, { "the_dancing_master", "nobleman_macaw" },
        };

        /// <summary>The citizen who stands for someone asking (his name as StoryPlayer.NpcKey writes it), in the city or the camp; or null.</summary>
        public static Citizens.Type Look(string npcKey)
        {
            string k;
            if (string.IsNullOrEmpty(npcKey)) return null;
            return Citizens.Get(looks.TryGetValue(npcKey, out k) ? k : Camp.LookKey(npcKey));
        }

        /// <summary>You've helped with it, for good.</summary>
        public static bool Done(Favour f) { Fresh(); return TestMode.On ? TestDone : Game.Save.favoursDone.Contains(f.id); }

        /// <summary>How many of today's are still to do.</summary>
        public static int Left() { int n = 0; foreach (var f in Today()) if (!Done(f)) n++; return n; }

        /// <summary>He asks one of today's favours, and it isn't done yet.</summary>
        public static bool AskedBy(CharacterData c)
        {
            if (c == null) return false;
            var card = Game.Card(c.id);
            foreach (var f in Today()) if (f.hero == card && !Done(f)) return true;
            return false;
        }

        public static string AskerName(Favour f)
        {
            if (string.IsNullOrEmpty(f.hero)) return f.asker;
            var c = Game.DB.Character(f.hero);
            return c != null ? c.ShortName : f.hero;
        }

        // ---------- who helps ----------

        /// <summary>He has already helped somebody today.</summary>
        public static bool Busy(CharacterData c) { Fresh(); return !TestMode.On && Game.Save.favourHelpers.Contains(Game.Card(c.id)); }

        /// <summary>The heroes who can be sent: not the one asking; not Nsaku to the tavern keeper (he is the tavern keeper); not
        /// Xook to the flower-seller while he still has her son's pendant (until his room scene).</summary>
        public static List<CharacterData> CanHelp(Favour f)
        {
            return Game.OwnedCharacters().FindAll(c =>
            {
                var card = Game.Card(c.id);
                if (card == f.hero) return false;
                if (f.id == "supper" && card == "griff") return false;
                if (f.id == "garlands" && card == "finn" && !LodgeCityScreen.SceneSeen(c.id, "room")) return false;
                return true;
            });
        }

        static string LineOf(Favour f, CharacterData c)
        {
            var card = Game.Card(c.id);
            for (int i = 0; i < f.right.GetLength(0); i++) if (f.right[i, 0] == card) return f.right[i, 1];
            return null;
        }

        /// <summary>The right hero for it, or both of the right pair.</summary>
        public static bool Right(Favour f, List<CharacterData> who)
        {
            if (who.Count != (f.pair ? 2 : 1)) return false;
            foreach (var c in who) if (LineOf(f, c) == null) return false;
            return !f.pair || Game.Card(who[0].id) != Game.Card(who[1].id);
        }

        // ---------- pairs ----------

        /// <summary>Two heroes' key, the same whichever comes first ("kusi+tavi").</summary>
        public static string PairKey(string a, string b)
        {
            a = Game.Card(a); b = Game.Card(b);
            return string.CompareOrdinal(a, b) <= 0 ? a + "+" + b : b + "+" + a;
        }

        /// <summary>How many of their own pair favours these two have done together (opens their pair scenes, step 6).</summary>
        public static int PairCount(string a, string b)
        {
            var k = PairKey(a, b);
            if (Game.Save.favourPairs != null) foreach (var p in Game.Save.favourPairs) if (p.id == k) return p.count;
            return 0;
        }

        // ---------- doing one ----------

        /// <summary>They've been picked: the favour is done for the day, and everyone gets his bond and you your beans at once (so
        /// leaving the scene part way loses nothing). Returns what to say about it, or null if it can't be done.</summary>
        public static string Send(Favour f, List<CharacterData> who)
        {
            Fresh();
            if (f == null || Done(f) || who == null || who.Count != (f.pair ? 2 : 1)) return null;
            var can = CanHelp(f);
            foreach (var c in who) if (Busy(c) || !can.Contains(c)) return null;
            if (f.pair && Game.Card(who[0].id) == Game.Card(who[1].id)) return null;
            bool right = Right(f, who);
            int bond = right ? RightBond : OtherBond;
            var s = Game.Save;
            if (TestMode.On) TestStep++;
            else { s.favoursDone.Add(f.id); s.storyNow = ""; s.storyFrom = Game.Clock.AddDays(RestDays).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture); }
            var names = new List<string>();
            foreach (var c in who)
            {
                if (!TestMode.On) s.favourHelpers.Add(Game.Card(c.id));
                Game.AddBond(c.id, bond);
                names.Add(c.ShortName);
            }
            if (f.pair && right)
            {
                var k = PairKey(who[0].id, who[1].id);
                var p = s.favourPairs.Find(x => x.id == k);
                if (p == null) s.favourPairs.Add(p = new PurchaseCount { id = k });
                p.count++;
            }
            if (!string.IsNullOrEmpty(f.hero))
                foreach (var c in Game.OwnedCharacters()) if (Game.Card(c.id) == f.hero) { Game.AddBond(c.id, AskerBond); break; }
            s.gold += Beans;
            Game.Commit();
            return "+" + bond + " bond with " + string.Join(" and ", names.ToArray()) + "  ·  +" + Beans + " beans" + (HearthCity.On && all.Contains(f) ? "  ·  A gift for Your Room" : "");
        }

        /// <summary>The answer you gave: Tenoch's bag is the only one that pays.</summary>
        public static int Answer(Favour f, int pick)
        {
            if (f == null || pick != 1 || f.beansA <= 0) return 0;
            Game.Save.gold += f.beansA; Game.Commit();
            return f.beansA;
        }

        /// <summary>The scene once they've gone: their lines or the "anyone else" one, the moment with its two answers, and the reply.</summary>
        public static List<LodgeCityScreen.SceneLine> Scene(Favour f, List<CharacterData> who)
        {
            var l = new List<LodgeCityScreen.SceneLine>();
            bool right = Right(f, who);
            if (right)
            {
                for (int i = 0; i < f.right.GetLength(0); i++)   // in the order they're written
                {
                    var c = who.Find(x => Game.Card(x.id) == f.right[i, 0]);
                    if (c != null) l.Add(new LodgeCityScreen.SceneLine { who = c.id, name = c == who[0] ? null : c.ShortName, guest = c != who[0], text = f.right[i, 1], mood = Emotion.Happy });
                }
                if (f.together != null) l.Add(Told(f.together));
            }
            else l.Add(Told(string.Format(f.other, who[0].ShortName, who.Count > 1 ? who[1].ShortName : "")));
            var m = f.asked ? Asker(f, f.moment, 0) : Told(f.moment);
            m.options = new[] { f.a, f.b };
            l.Add(m);
            l.Add(Asker(f, f.replyA, 1)); l.Add(Asker(f, f.replyB, 2));
            return l;
        }

        static LodgeCityScreen.SceneLine Told(string text) { return new LodgeCityScreen.SceneLine { who = "", text = text }; }

        static LodgeCityScreen.SceneLine Asker(Favour f, string text, int branch)
        {
            return new LodgeCityScreen.SceneLine { who = f.hero ?? "", name = AskerName(f), guest = true, text = text, branch = branch, mood = Emotion.Neutral };
        }
    }
}
