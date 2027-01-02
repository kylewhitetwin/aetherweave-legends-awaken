using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// What each hero says in the 3D Lodge at his own spot: two lines by day and two by night, each with its expression.
    /// Approved by the owner on 19 Dec 2026 (the "3D Lodge location lines" draft). Mixed in with his tap lines when you talk.
    /// </summary>
    public static class LodgeLines
    {
        public struct Line
        {
            public string text; public Emotion mood;
            public Line(Emotion mood, string text) { this.mood = mood; this.text = text; }
        }

        static Line L(Emotion e, string t) { return new Line(e, t); }

        /// <summary>A line that names Bartholomew waits until he is freed (owner, 24 Dec): before then Pip hasn't met him,
        /// so it falls back to a line that names nobody.</summary>
        public static string Gate(string hero, string line)
        {
            if (line == null) return line;
            // owner, 24 Dec: Bram and Durgan first meet at the Tlaxcatlan feast, so their rivalry lines wait for it
            if ((hero == "bram" && line.Contains("Durgan")) || (hero == "durgan" && line.Contains("Bram")))
            {
                if (Game.Save != null && Game.Save.cleared.Contains(LodgeCityScreen.DurganFreed)) return line;
                return hero == "bram" ? "Of course I won." : "VICTORY!";
            }
            if (line.IndexOf("Bartholomew", System.StringComparison.Ordinal) < 0 || hero == "bartholomew") return line;
            if (Game.Save != null && Game.Save.cleared.Contains(LodgeCityScreen.BartholomewFreed)) return line;
            return hero == "pip" && line.StartsWith("I WON") ? "I WON! I'm telling everyone!" : "";
        }

        /// <summary>Tezca's lines in his own room (evenings). Approved 20 Dec 2026.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] TezcaRoom =
        {
            L(Emotion.Embarrassed, "Weaver! Don't look at the floor. Or the bed. Or anywhere, really. Just look at me."),
            L(Emotion.Neutral, "I'm practising a speech. For when I'm Great Chief. So far I've got \"Hello.\" It's a strong start."),
            L(Emotion.Happy, "She's called Huitzi. The hummingbird. She's faster than me, and she knows it."),
            L(Emotion.Serious, "Father's rooms are right through that wall. Some nights I can hear him pacing. I don't think he sleeps much either."),
        };

        /// <summary>Reyn's lines at his island camp (late at night). Approved 20 Dec 2026.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] ReynCamp =
        {
            L(Emotion.Surprised, "You found it. Not many would. Nobody else has."),
            L(Emotion.Neutral, "No city lights out here. I can see every star. I can see every canoe coming, too."),
            L(Emotion.Serious, "I sleep better out here. Well. I sleep. That's better than before."),
            L(Emotion.Happy, "Sit by the fire if you like. Keep your voice down. The lake carries sound."),
        };

        /// <summary>Pip's lines in his stable loft (bedtime). Approved by the owner 20 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] PipLoft =
        {
            L(Emotion.Happy, "Weaver! You came back! ...Hang on. Tick. There. Now you're officially home."),
            L(Emotion.Embarrassed, "I'm not going to bed. I'm resting my eyes while standing up. Warriors do it all the time."),
            L(Emotion.Neutral, "The turkeys are asleep. The dogs are pretending. I can always tell."),
            L(Emotion.Sad, "The rain sounds different on this roof. At home it went tap tap. Here it goes plip."),
        };

        /// <summary>Bram's lines in his training yard (dawn). Approved by the owner 20 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] BramYard =
        {
            L(Emotion.Happy, "Weaver! You're up! Good. The lake's still asleep. Best time to hit things."),
            L(Emotion.Serious, "Feet wide. Guard up. Breathe. Nobody remembers the punch. They remember who was still standing."),
            L(Emotion.Embarrassed, "The cold pool? Lovely. Warm as a bath. ...Don't check."),
            L(Emotion.Neutral, "Every morning I tell myself I'll stop and watch the sun come up over the water. Then I punch something instead."),
        };

        /// <summary>Tlachi's lines in his warden's room (dusk). Approved by the owner 20 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] HectorRoom =
        {
            L(Emotion.Serious, "Gate closes at sundown. Every night for a hundred and twelve years. Tonight too."),
            L(Emotion.Neutral, "Three arrivals today, two departures, and one turkey I am choosing not to write down."),
            L(Emotion.Happy, "You can sit if you like. The stool's my father's. He's on the wall till midnight, so tonight it's yours."),
            L(Emotion.Embarrassed, "The cup? Junior canoe. Last summer. Father doesn't know. ...You didn't hear that."),
        };

        /// <summary>Breno's lines by the market in his hours, under his rooftop. Approved by the owner 26 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] BrenoMarket =
        {
            L(Emotion.Happy, "The tavern roof's the best seat in the city. Nobody looks up. That's the whole trick."),
            L(Emotion.Neutral, "Torches on in the potters' quarter. That's my cue to stop working. I never started."),
            L(Emotion.Embarrassed, "See the cloth seller? Third discount this week. I'm keeping count."),
            L(Emotion.Happy, "Heads, I stay out till dark. Tails, I stay anyway."),
        };

        /// <summary>Cuica's lines on the festival steps (his hours). Approved by the owner 26 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] CuicaSteps =
        {
            L(Emotion.Happy, "The steps are warm from the braziers. Sit. Watch the feet."),
            L(Emotion.Embarrassed, "Tzayul's footprints are still here from this morning. He practises his bow. Badly. Don't tell him."),
            L(Emotion.Happy, "One more run, then I'll stop. ...Two more."),
            L(Emotion.Neutral, "The drums are late. Good. More time to fix my tail."),
        };

        /// <summary>Lanu's lines in his night garden in the palace garden's far corner (his hours). Approved by the owner 26 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] LanuGarden =
        {
            L(Emotion.Serious, "Shh. They're about to open."),
            L(Emotion.Neutral, "Mind the white ones. And the green ones. Just... mind."),
            L(Emotion.Embarrassed, "The moths come at the good hour. So do you, apparently."),
            L(Emotion.Neutral, "The gardeners gave up on this corner. Good. More dark for me."),
        };

        /// <summary>Tavi's lines by the Palace Stair, where the messengers wait (his early-morning hours). Approved by the owner 26 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] TaviStair =
        {
            L(Emotion.Neutral, "Waiting for a message. Waiting's the hard part. Running's the easy part."),
            L(Emotion.Happy, "Weaver! Anything to carry? I'll carry anything. Not owls."),
            L(Emotion.Neutral, "My father hands out the messages from the bottom step. If he calls my name, I'm already gone."),
        };

        /// <summary>Xico's lines at the Great Ball Court, at his dawn drills (his early-morning hours). Approved by the owner 26 Dec.</summary>
        /// <summary>Kusi's lines on the causeway inside the West Gate, at his dawn stretch (his early hours). Approved by the owner 26 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] KusiCauseway =
        {
            L(Emotion.Happy, "Morning! First one out on the causeway, as usual. Second one, now. You count."),
            L(Emotion.Neutral, "Stretch the legs, then the tail, then the mouth. That's the runner's order."),
            L(Emotion.Neutral, "The traders head south from here. Every one of them is going somewhere I've been."),
            L(Emotion.Happy, "Sun's coming up over the mountains. Wrong mountains. Still nice."),
            L(Emotion.Happy, "Race you to the end? ...No? I'll go anyway. Count how long!"),
        };

        /// <summary>Nilo's lines at the Dawn Mural, during his painting hours. Approved by the owner 26 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] NiloMural =
        {
            L(Emotion.Happy, "Up here! Mind the drip. That bit's still wet."),
            L(Emotion.Happy, "I've found a twelfth yellow. Don't tell the priests. They'll want it in the sun."),
            L(Emotion.Neutral, "Old Ixtli would hate this corner. Too busy. ...I'm keeping it."),
            L(Emotion.Happy, "You look good from up here. Everyone does. It's the height."),
            L(Emotion.Happy, "Pass me the brush in your hand. No, the other one. You haven't got one? Then pass me a smile."),
        };

        [NoAutoStaticsCleanup] public static readonly Line[] XicoCourt =
        {
            L(Emotion.Serious, "Feet wide. Weight low. ...Not you. I'm talking to myself."),
            L(Emotion.Neutral, "Dawn's the honest hour. Nobody's awake to lie to."),
            L(Emotion.Happy, "One more drill. Then another one. Then breakfast."),
        };

        /// <summary>Pizo's lines in the reed shallows by the pier (his early-morning hours). Approved by the owner 26 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] PizoReeds =
        {
            L(Emotion.Serious, "Shh. Low water. Everything down there is sitting still and thinking it's safe."),
            L(Emotion.Happy, "Want a crayfish? I've got three. ...Two. Hold on. One."),
            L(Emotion.Serious, "Mind the fifth stone. Don't ask. Just mind it."),
        };

        /// <summary>Renzo's lines at his stall at sunrise. Approved by the owner 26 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] RenzoStall =
        {
            L(Emotion.Happy, "Beans first, gossip second. That's the order at this stall."),
            L(Emotion.Neutral, "Front of the stall's for the hungry. The back's for the hurt. Most people are both."),
            L(Emotion.Embarrassed, "That basket at the end of the counter isn't for anyone. Don't look at it."),
            L(Emotion.Happy, "Sun's not up and I've fed eleven. Good morning."),
        };

        /// <summary>Ollin's lines in his steward's room beside the guest loft. Approved by the owner 26 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] OllinRoom =
        {
            L(Emotion.Happy, "The guest loft is next door. If you knock on the wall, I'll come. Even if it's late. Especially if it's late."),
            L(Emotion.Embarrassed, "Everything in this room is folded. I'm sorry. It calms me."),
            L(Emotion.Neutral, "My mother's shawl. She left it here \"by accident\". She does that."),
            L(Emotion.Serious, "Forty-two jars in the palace store. I counted them before bed. And after."),
        };

        /// <summary>Lin at his sword forms on the temple plaza (dawn). Approved by the owner 26 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] LinPlaza =
        {
            L(Emotion.Neutral, "You're early. Good. The stones are still cold."),
            L(Emotion.Serious, "The same form as yesterday. It isn't the same. I was a day younger."),
            L(Emotion.Embarrassed, "Somebody left me a tamale on the step. I don't know who. I've bowed in every direction."),
        };

        /// <summary>Linden's lines in his herb garden (early morning). Approved by the owner 20 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] LindenGarden =
        {
            L(Emotion.Happy, "Good morning, Weaver! The marigolds were asking about you. Well. I was asking about you. They agreed."),
            L(Emotion.Neutral, "Water before the sun gets high. Afterward it just runs off and the roots stay thirsty."),
            L(Emotion.Serious, "Mind the basket, please. Someone in there is very small and very cross."),
            L(Emotion.Embarrassed, "I talk to the seedlings. Tochin says it's normal. Tochin also talks to his shield, so."),
        };

        /// <summary>Acoatl (id ozric) at home in the potters' quarter (evening). Approved by the owner 20 Dec.</summary>
        // ball-court match lines, approved by the owner 20 Dec ("Ball court: match lines for approval"): he scores, you score, he wins, he loses
        [NoAutoStaticsCleanup] public static readonly Dictionary<string, string[]> Match = new Dictionary<string, string[]>
        {
            { "kemmet", new[] { "I'm sorry. I calculated again.", "Well struck. I didn't see that coming. How lovely.", "I appear to have won. What does one do now?", "I lost! I've never lost anything before. Again, please." } },   // Kemmet and Lin: owner, 26 Dec
            { "lin", new[] { "The wall did most of it.", "Good. You stopped thinking.", "I won. Or the ball did. It's hard to say.", "You were better. Show me that turn again." } },
            { "tezca", new[] { "A point for the prince! Er. For me.", "Good hip! I mean it. Well played.", "I won! Ollin will want to hear every second of this.", "You beat me fairly. A prince says so out loud." } },
            { "hildergrant", new[] { "The odds were always in my favour.", "Ah. I may have misjudged the odds.", "Pay up, my friend. In bragging rights.", "Well played. I'll want a rematch, and better odds." } },
            { "bartholomew", new[] { "Steady. Watch the ball, not my face.", "Good. That was a true hit.", "A fair match. Thank you for it.", "Well struck. I yield the court." } },
            { "elden", new[] { "Ha! Angles, Weaver. It's all angles.", "Oh dear. My hip is older than my theory.", "Victory! I shall write it down. Twice.", "Excellent. I've learned a great deal, mostly about losing." } },
            { "caelum", new[] { "Like a waltz. One, two, and point.", "Lovely footwork. I'm almost jealous.", "And the crowd adores me. As they should.", "Beaten with style. I'll allow it." } },
            { "aurelian", new[] { "I won? Are you certain? How extraordinary.", "Oh, well played!", "I won again. Please don't tell Durgan. He'll want a rematch in the water.", "...Again? Please? I was so nearly good." } },
            { "vesper", new[] { "You weren't watching. I was.", "Huh. Didn't see that coming.", "Quiet win. My favourite kind.", "You're better than you look. Good." } },
            { "kael", new[] { "Too wide. Keep your hips square.", "Bien. That's how it's done.", "Good match. Supper's at ten, if you want a rematch first.", "Well played. I'll practise. You'll regret it." } },
            { "rowan", new[] { "Oh! It went where I wanted. That never happens.", "Nicely done. The ball likes you.", "I won? Tochin will never believe it.", "That was fun. Can we just keep playing?" } },
            { "marrek", new[] { "Mine. Mark it in the tally book.", "Hm. A loss. For now.", "Profit. Good game.", "Fair trade. I'll win it back." } },
            { "lucien", new[] { "Forgive me. That was rather good.", "Splendid strike, Weaver!", "A gracious match. You honour the court.", "I bow to the better player." } },
            { "noct", new[] { "Tempo. You lost the tempo.", "Hm. A nice phrase, that one.", "A quiet victory. Like a closing chord.", "You played well. I'll write you a piece about it." } },
            { "ishan", new[] { "Ha! I calculated that. Mostly.", "Oh, I'd worked out the arc wrong.", "The sums win again!", "Well played. I need better maths." } },
            { "brannoc", new[] { "Forgive me. I was standing in the way. It's a habit.", "Ah. The ball went round me. Very few things do.", "A fair win. Sit. I'll bring water.", "Well struck! My ancestors saw that." } },
            { "griff", new[] { "HA! Drinks are on you!", "Ow, my pride! Nice hit.", "Victory! The tavern's open, everyone's invited!", "Beaten fair! Next round's on me anyway!" } },
            { "thane", new[] { "Slow and steady.", "Good. You moved like water.", "Hm. The old badger still has it.", "Well played. My hips aren't what they were." } },
            { "lumen", new[] { "And the bard scores! Write that down!", "Ooh, a key change! Lovely hit!", "Victory! I feel a ballad coming on.", "Defeated! Tragic! Inspiring! Verse three!" } },
            { "garrick", new[] { "Struck true. Like a hammer.", "Good. Clean.", "Good match. Honest work.", "Well forged. Well forged." } },
            { "pip", new[] { "I GOT ONE! Did you see? Did you SEE?", "Aww. That was a good one though.", "I WON! I'm telling Sir Bartholomew!", "That's okay. Warriors lose sometimes too. Right?" } },
            { "toma", new[] { "Oh! A lucky bounce. I'll take it.", "Beautiful hit! Like a lantern going up.", "I won! We should have a festival.", "Well played! That deserves a feast." } },
            { "bram", new[] { "Easy.", "Ha! Not bad, tiny.", "Of course I won. Tell Durgan.", "...Huh. Again. Now." } },
            { "hector", new[] { "Point. Noted.", "Noted.", "Match recorded. My win.", "Match recorded. Your win. Well played." } },
            { "breno", new[] { "Point! Clean. Mostly.", "That was my tail. I keep telling you, it does what it likes.", "Done. I'll take my winnings in squash seeds.", "You win. Fair and square. I checked." } },
            { "cuica", new[] { "Point! And a bow.", "That one I let go. Artistically.", "Done. Applause, please.", "You win. I'll allow it. Once." } },
            { "lanu", new[] { "...It went in? Huh.", "No. Again.", "Done. Shade now.", "You win. Obviously. I wasn't trying. ...I was trying." } },
            { "renzo", new[] { "Ha! Point to you. Have a guava.", "There. The court wall holds.", "Match done. Everybody eats.", "You win. You've earned seconds." } },
            { "ollin", new[] { "Point to you. I'll remember it.", "Oh! Sorry! Was that mine?", "Match done. Everybody drink some water.", "You won. Well done. Water." } },
            { "reyn", new[] { "Watch the ball.", "Hm. Good eye.", "Done.", "You earned that." } },
            { "finn", new[] { "Hehe. Gotcha.", "Hey! Okay, that was good.", "Ha! I win! Teeth and all!", "Fine. FINE. You're good. Again?" } },
            { "jasper", new[] { "Saw it coming. I always do.", "Hm. Didn't read that one.", "I'll be telling everyone about this win.", "Well played. Don't tell anyone." } },
            { "ozric", new[] { "Thirty years of practice. Well. Of something.", "Ah. My hips are mostly snake.", "Ha! The old snake wins!", "Hmph. A brew, then. Loser makes it." } },
            { "corin", new[] { "Watch your knees. And, point.", "Good. Nobody's hurt. That's the main thing.", "I won? I... won. Huh.", "Good match. Now, does anything ache?" } },
            { "durgan", new[] { "HA! Too strong!", "WHAT? No. Fine. Good hit.", "VICTORY! Someone tell Bram!", "...Best of five?" } },
            { "kesh", new[] { "I'd call that a bargain.", "Hm. You drive a hard game.", "Won! And for a very fair price.", "You win. But I'll haggle for a rematch." } },
            // approved by Kyle, 1 Jan 2027
            { "ari", new[] { "Ha! Straight down the river!", "Good arm, little Weaver! You should row.", "The whole crew heard that one!", "Sunk! Ha! Well played." } },
            { "kusi", new[] { "Delivered!", "Oh, that one got past me. Nice!", "I'm tying a knot for this one.", "Good game! Soup after?" } },
            { "nilo", new[] { "Did you see the light on that one?", "Lovely curve. I forgot to move.", "I won? I was mostly watching the wall.", "Gravity took their side." } },
            { "pizo", new[] { "Snatched it!", "Hey! I had that. Nearly.", "That's five! Or six. I win.", "I smelled that coming. Still missed." } },
            { "tavi", new[] { "It went in? It went in!", "Eep! Too fast!", "I won! Who do I tell first?", "My legs did their best." } },
            { "tzayul", new[] { "Hear ye! A point for me!", "Hear ye! A p-point for you.", "Hear ye! The winner is ME!", "Hear ye... I lost. That's all." } },
            { "xico", new[] { "Guard your left.", "Good. Do it again.", "I've had harder mornings in the maize.", "Fair beating. I'll remember it." } },
        };

        // Mateo and Noct, approved by the owner 20 Dec ("Mateo and Noct: personal areas")
        [NoAutoStaticsCleanup] public static readonly Line[] KaelSalle =
        {
            L(Emotion.Neutral, "En garde. ...That was a greeting, not a challenge. Mostly."),
            L(Emotion.Serious, "Footwork first. The blade only goes where the feet have already been."),
            L(Emotion.Neutral, "Cacao's on the shelf. Strong. Don't add honey to it."),
        };
        [NoAutoStaticsCleanup] public static readonly Line[] NoctTower =
        {
            L(Emotion.Neutral, "Ah. Company. Mind the stairs, they're older than they look."),
            L(Emotion.Neutral, "At home there were a hundred bells. Here there's one stone. I'm learning to make it enough."),
            L(Emotion.Neutral, "Listen. The city has a rhythm at dusk. Slower. Kinder. I'm trying to write it down."),
        };

        // Hildergrant and Vesper, approved by the owner 20 Dec ("Hildergrant and Vesper: personal areas")
        [NoAutoStaticsCleanup] public static readonly Line[] HildParlour =
        {
            L(Emotion.Happy, "Sit, sit. The first hand is free. The second is where the fun begins."),
            L(Emotion.Happy, "Everyone has a tell, Weaver. Yours is that you're honest. Terrible for cards. Lovely otherwise."),
            L(Emotion.Happy, "I love this hour. The market's closed, the pockets are full, and nobody's tired yet."),
        };
        [NoAutoStaticsCleanup] public static readonly Line[] VesperNook =
        {
            L(Emotion.Surprised, "You found me. Hm. Most people walk right over."),
            L(Emotion.Neutral, "Too bright out there. Sit. Mind the edge."),
            L(Emotion.Embarrassed, "Tochin waved at me from the bridge this morning. I didn't wave back. ...I waved a little."),
        };

        // Caelum and Lumen, approved by the owner 20 Dec ("Caelum and Lumen: personal areas")
        [NoAutoStaticsCleanup] public static readonly Line[] LumenStage =
        {
            L(Emotion.Happy, "Ladies, gentlemen, and that one dove! Welcome to the show!"),
            L(Emotion.Happy, "A stage of my own. After all those branches, Weaver. A stage of my OWN."),
            L(Emotion.Happy, "Cuica dances better when I play. I play better when he dances. It's very efficient."),
        };
        [NoAutoStaticsCleanup] public static readonly Line[] CaelumPavilion =
        {
            L(Emotion.Neutral, "At court, every dance was a little war. Here, it's only a dance. I'd forgotten how lovely that is."),
            L(Emotion.Happy, "Have you heard? No? Oh, sit down, you'll want to be sitting for this."),
            L(Emotion.Happy, "The flute-player next door goes a beat too fast when he's happy. I've learned to dance a beat too fast."),
        };

        // Bartholomew and Lucien, approved by the owner 20 Dec ("Bartholomew and Lucien: personal areas")
        [NoAutoStaticsCleanup] public static readonly Line[] BartWorkshop =
        {
            L(Emotion.Neutral, "A strap, a rivet, a little patience. Most broken things only want attention."),
            L(Emotion.Happy, "Tochin comes by after his lessons. He hands me the wrong tool every time. I use it anyway."),
            L(Emotion.Serious, "If your curtain cord frays, bring it to me. A fraying cord is a cord that will fail you."),
        };
        [NoAutoStaticsCleanup] public static readonly Line[] LucienTerrace =
        {
            L(Emotion.Happy, "Good evening, Weaver. And good evening to the moon, too."),
            L(Emotion.Happy, "An owl landed up here last night. It ignored me completely. I've never felt more welcome."),
            L(Emotion.Neutral, "Every bow I make here, I make because I want to. That's new. I'm still getting used to it."),
        };

        // bath visits, approved by the owner 20 Dec ("Bath visits: lines for approval")
        [NoAutoStaticsCleanup] public static readonly System.Collections.Generic.Dictionary<string, Line[]> Bath = new System.Collections.Generic.Dictionary<string, Line[]>
        {
            { "hildergrant", new[] { L(Emotion.Happy, "The water's warm, the company's fine, and nobody here can see my cards."), L(Emotion.Serious, "I left my good coat with the attendant. If it's gone, I'm robbing the bathhouse.") } },
            { "breno", new[] { L(Emotion.Happy, "A warm burrow. Don't move me."), L(Emotion.Embarrassed, "The towels are all still here. I counted. Twice.") } },
            { "cuica", new[] { L(Emotion.Serious, "Don't splash. My tail takes an hour."), L(Emotion.Happy, "Ash comes out. Pride takes longer.") } },
            { "lanu", new[] { L(Emotion.Embarrassed, "Don't look. My fur's flat. I look like a wet root."), L(Emotion.Happy, "Warm. Too warm. Don't make me leave.") } },
            { "renzo", new[] { L(Emotion.Happy, "A capybara in warm water is a happy capybara. Don't move me."), L(Emotion.Confused, "Something's sitting on my head again, isn't it.") } },
            { "ollin", new[] { L(Emotion.Embarrassed, "I brought spare towels. In case the bathhouse ran out. It didn't."), L(Emotion.Happy, "Five more minutes. Then I'll fold these.") } },
            { "bartholomew", new[] { L(Emotion.Neutral, "Armour's off for an hour. My shoulders don't know what to do with themselves."), L(Emotion.Serious, "Tochin asked if knights bathe. Of course we do. A knight smells of honour, not horse.") } },
            { "elden", new[] { L(Emotion.Happy, "I've brought a book. Yes, to the bath. The steam only curls the pages a little."), L(Emotion.Neutral, "Hot water clears the mind. Mine has many questions in it today.") } },
            { "caelum", new[] { L(Emotion.Happy, "At court we had perfumed baths. This is better. No one's listening at the doorway."), L(Emotion.Neutral, "Mind the robe, Weaver. It's silk. Probably.") } },
            { "aurelian", new[] { L(Emotion.Surprised, "Warm water. Strange. The sea was never warm."), L(Emotion.Happy, "Durgan isn't here, so I win the breath-holding by default.") } },
            { "vesper", new[] { L(Emotion.Neutral, "I check the doorways here too. Old habit. They're very good doorways. No doors in them."), L(Emotion.Neutral, "Steam's like a shadow you can sit in. I don't hate it.") } },
            { "kael", new[] { L(Emotion.Neutral, "Hot bath, cold water after. In Seville we'd call that a good afternoon."), L(Emotion.Serious, "Quiet, please. I'm practising doing nothing.") } },
            { "marrek", new[] { L(Emotion.Neutral, "Clean fur, clean tally book. Same feeling."), L(Emotion.Happy, "The attendant tried to charge me twice. I respect her.") } },
            { "lucien", new[] { L(Emotion.Embarrassed, "I bowed to the attendant. She bowed back. We may be here a while."), L(Emotion.Serious, "A knight keeps clean in body and in heart. The body is the easy part.") } },
            { "noct", new[] { L(Emotion.Embarrassed, "The echo in here is lovely. I'm trying not to sing. I'm failing."), L(Emotion.Neutral, "Warm water in winter. Even a minor key sounds kinder.") } },
            { "kemmet", new[] { L(Emotion.Happy, "No order to it. No prayers. One simply gets wet."), L(Emotion.Neutral, "If anyone needs judging, I'm not here.") } },
            { "lin", new[] { L(Emotion.Neutral, "Rain, but hot, and going up. I approve."), L(Emotion.Serious, "I'll sit at this end. I can hear the doorway from here.") } },
            { "ishan", new[] { L(Emotion.Embarrassed, "I came for a quick wash and stayed an hour. I got lost in the steam."), L(Emotion.Surprised, "The ceiling is almost like a sky. Almost.") } },
            { "brannoc", new[] { L(Emotion.Embarrassed, "The water rose when I got in. I apologised to everyone."), L(Emotion.Neutral, "No gold tonight. Just a bear.") } },
            { "griff", new[] { L(Emotion.Happy, "Wash off the tavern, then go back to the tavern. That's the circle of life."), L(Emotion.Happy, "One of my regulars says I talk too much in the bath. He can bathe somewhere quieter.") } },
            { "thane", new[] { L(Emotion.Neutral, "Old bones like warm water. So do young ones. They just won't admit it."), L(Emotion.Neutral, "I'll sit here a while. The willows can wait an hour.") } },
            { "lumen", new[] { L(Emotion.Surprised, "The acoustics! Weaver, listen. AHHH. Did you hear that? Magnificent."), L(Emotion.Happy, "Second verse: the Great Bathhouse. It rhymes with 'mouse'. I'm working on it.") } },
            { "garrick", new[] { L(Emotion.Neutral, "Forge soot comes off in the third rinse. Not before."), L(Emotion.Serious, "Good bronze and a good bath. Both take heat and patience.") } },
            { "toma", new[] { L(Emotion.Happy, "I want to paint a lantern for the bathhouse. Something with fish on it, for the steam to swim through."), L(Emotion.Happy, "At home we bathed before festivals. Every day here feels a little like a festival.") } },
            { "bram", new[] { L(Emotion.Happy, "Watch this. Eyes only. ...You can't see me, can you?"), L(Emotion.Serious, "Old habit from the canals. You learn patience, floating like this.") } },
            { "reyn", new[] { L(Emotion.Neutral, "Too many people. Too much steam. ...It's nice, though."), L(Emotion.Serious, "I'll take the corner. I like to see the door.") } },
            { "finn", new[] { L(Emotion.Surprised, "Fresh water's soft. Weird. I like it."), L(Emotion.Embarrassed, "I'm not allowed to race in the pool anymore. Long story. Mostly splashing.") } },
            { "jasper", new[] { L(Emotion.Neutral, "Bathhouses hear everything. I'm only listening. Professionally."), L(Emotion.Embarrassed, "The mask comes off for the bath. Don't look. ...Fine, you can look.") } },
            { "ozric", new[] { L(Emotion.Happy, "Warm and damp. Finally, a room that understands me."), L(Emotion.Neutral, "All this stone, and nobody thought to add reeds. It'll do.") } },
            { "corin", new[] { L(Emotion.Confused, "I'm here because you said doctor's orders. I'm the doctor. This is very confusing."), L(Emotion.Serious, "Ten minutes more. Then I'm checking everyone's toes for blisters.") } },
        };

        // the Great Bathhouse's regulars, approved by the owner 20 Dec ("The Great Bathhouse: regulars")
        [NoAutoStaticsCleanup] public static readonly Line[] KeshBath =
        {
            L(Emotion.Happy, "Hot water, then the market. A soft heart, then a hard bargain. That's the order."),
            L(Emotion.Happy, "I got the attendant down to half price. She says it's always half price. I'm choosing not to hear that."),
            L(Emotion.Neutral, "Sit. You look like someone who has never once been warm enough."),
        };
        [NoAutoStaticsCleanup] public static readonly Line[] DurganBath =
        {
            L(Emotion.Happy, "Stand back, Weaver. No, further. FURTHER."),
            L(Emotion.Happy, "The attendants have a rule now. One great splash a day. It's called the Durgan rule. I'm very proud."),
            L(Emotion.Angry, "The bathkeeper says I make the biggest splash in the city. The bathkeeper is very wise."),
        };

        // the south ring, approved by the owner 20 Dec ("The south ring: lines for approval")
        [NoAutoStaticsCleanup] public static readonly Line[] CorinClinic =
        {
            L(Emotion.Serious, "Sit. Show me. No, the other hand. The one you're hiding."),
            L(Emotion.Neutral, "Bram was here at dawn. Again. I've started keeping a cot with his name on it."),
            L(Emotion.Serious, "Wash your hands before you touch anything. Yes, even if you're the Weaver."),
        };

        // the east ring, approved by the owner 20 Dec ("The east ring: lines for approval")
        [NoAutoStaticsCleanup] public static readonly Line[] KeshMarket =
        {
            L(Emotion.Happy, "Never pay the first price. Never pay the second price either. The third price is where friendships begin."),
            L(Emotion.Happy, "She wants six beans for the cloth. I offered three and a compliment. We're nearly there."),
            L(Emotion.Neutral, "I don't need anything. That's the best time to shop. You can walk away."),
        };
        [NoAutoStaticsCleanup] public static readonly Line[] AurelianSteps =
        {
            L(Emotion.Neutral, "At home the sea was always moving. The canal is calmer. I'm learning to like that."),
            L(Emotion.Neutral, "Don't bow. Sit. The steps are cold, but the water's colder."),
            L(Emotion.Serious, "Durgan says he can hold his breath longer than me. Durgan is wrong."),
        };

        // the north ring, approved by the owner 20 Dec ("The north ring: lines for approval")
        /// <summary>Suamo at his guest house at dawn. Approved by the owner 26 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] SuamoHome =
        {
            L(Emotion.Happy, "Come in. The first cob is always the guest's."),
            L(Emotion.Embarrassed, "I made a small gold bird this morning. It looks like a potato with opinions."),
            L(Emotion.Neutral, "The bowl is from home. Put your hand over it. It's colder than it should be, isn't it?"),
        };
        [NoAutoStaticsCleanup] public static readonly Line[] GriffHome =
        {
            L(Emotion.Happy, "Stew's been going since noon. It's not ready. It's never ready. That's the secret."),
            L(Emotion.Happy, "A wild dog never eats alone. If you're here, you're having a bowl."),
            L(Emotion.Neutral, "No, you can't see the recipe. There isn't one. I just keep adding things."),
        };
        [NoAutoStaticsCleanup] public static readonly Line[] IshanPlatform =
        {
            L(Emotion.Happy, "There. Three stars in a row, then turn left. That's how my people found home."),
            L(Emotion.Confused, "I built the stones from memory. I'm fairly sure they're right. Mostly sure."),
            L(Emotion.Happy, "Lie back. The sky does all the work up here."),
        };

        // the west ring, approved by the owner 20 Dec ("The west ring: lines for approval")
        [NoAutoStaticsCleanup] public static readonly Line[] EldenSchool =
        {
            L(Emotion.Happy, "Today, the stars. Tomorrow, counting in twenties. The children prefer the stars. So do I, frankly."),
            L(Emotion.Happy, "Bram sits at the back and paints his glyphs with great care, as if each one were a vow. He's improving."),
            L(Emotion.Neutral, "No seals here, Weaver. No doors. Anyone who walks in gets a board."),
        };
        [NoAutoStaticsCleanup] public static readonly Line[] ThaneGrove =
        {
            L(Emotion.Sad, "Each one's named for someone from the old grove. Bad trade, a sapling for a friend. Still, it's a start."),
            L(Emotion.Neutral, "Oaks don't care for cities. This one's coming round."),
            L(Emotion.Neutral, "Quiet, please. Mornings are when they drink."),
        };

        [NoAutoStaticsCleanup] public static readonly Line[] OzricHome =
        {
            L(Emotion.Happy, "Ah, a guest! Sit, sit. Not on the toad. He bites when he's sat on, and frankly so would I."),
            L(Emotion.Neutral, "The pot's been on since dusk. It's ready when it's ready."),
            L(Emotion.Serious, "Don't open the jar with the knot on it. Or the one without. Actually, just admire them from there."),
            L(Emotion.Sad, "At home, Huitzil sweeps every morning. Badly. I've started leaving the corners for her. Habit."),
        };

        /// <summary>Toma in his lantern workshop in the potters' quarter (morning). Approved by the owner 20 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] TomaWorkshop =
        {
            L(Emotion.Happy, "Morning, Weaver! Mind the paper, it's still drying. And the glue. And the other glue."),
            L(Emotion.Neutral, "Every lantern in the market came through that doorway. Most of them came back through it too. Repairs."),
            L(Emotion.Embarrassed, "I name them all. That one's Ember. That one's also Ember. I ran out of names in the spring."),
            L(Emotion.Serious, "Hold it up to the light. See the little fox in the corner? That's how you know it's one of mine."),
        };

        /// <summary>Mapach (id jasper) at home in the feather-workers' quarter (evening). Approved by the owner 20 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] JasperHome =
        {
            L(Emotion.Happy, "Weaver! Come in, come in. Mind the string. And the messages on it. And the string."),
            L(Emotion.Neutral, "Every one of these is a message I painted and haven't sent. Yet. Some messages need to sit a while."),
            L(Emotion.Embarrassed, "The hat? Courier's hat. It's ugly. It's also seen every street in Tonatitlan, so it gets to stay."),
            L(Emotion.Serious, "The feather-workers hang their painted orders by their doors. I read them all. Professional habit. I never tell."),
        };

        /// <summary>Garrick at his forge in the stonemasons' quarter (late evening). Approved by the owner 20 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] GarrickForge =
        {
            L(Emotion.Happy, "Weaver! Come in, it's warm. Mind the sparks. They're just tiny stars that forgot to leave."),
            L(Emotion.Neutral, "Masons' chisels tonight. Forty of them. Nobody ever died of a chisel. I like that about them."),
            L(Emotion.Serious, "Twenty years ago I made blades. Now I make hoes and needles and chisels. My hands are happier."),
            L(Emotion.Embarrassed, "I hum to the copper. It doesn't care. I do it anyway. The walls taught me."),
        };

        /// <summary>Durgan in the Carving Yard (afternoon). Approved by the owner 20 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] DurganYard =
        {
            L(Emotion.Happy, "Weaver! Grab the other end. ...That was a joke. Don't grab the other end. It's two tons."),
            L(Emotion.Neutral, "Masons are like a war-band. Nobody talks much, everybody lifts, and you eat together after."),
            L(Emotion.Serious, "Every wall in this city was lifted by someone. I like knowing I'm one of them now."),
            L(Emotion.Angry, "The masons say I lift with my back. I lift with my GLORY. ...And a little with my back."),
        };

        /// <summary>Kanek at home in the fishers' quarter (morning). Approved by the owner 20 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] MarrekHome =
        {
            L(Emotion.Happy, "Weaver! Through the doorway, even. Look at us both, being honest."),
            L(Emotion.Neutral, "Every boat on that shelf, I sailed on. Most of them sank. Not my fault. Mostly."),
            L(Emotion.Serious, "The cord was my father's. It knows every star. He didn't, much. ...Still miss him."),
            L(Emotion.Embarrassed, "I'm thinking of building a boat. A legal one. With the harbour master's mark and everything. Don't laugh."),
        };

        /// <summary>Xook fishing off the fishers' dock (dawn and early morning). Approved by the owner 20 Dec.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] FinnDock =
        {
            L(Emotion.Happy, "Weaver! Sit, sit. Mind the basket. That's breakfast. And lunch, if he keeps biting."),
            L(Emotion.Neutral, "Lake fish are lazy. Reef fish fight. I miss the fight. Don't miss anything else about the reef."),
            L(Emotion.Serious, "The old fishers leave their first catch at the shrine. I do it too now. Feels right."),
            L(Emotion.Embarrassed, "Don't tell anyone a shark fishes. It's embarrassing for everybody."),
        };

        /// <summary>His lines for the time of day (null if he has none).</summary>
        public static Line[] For(string id, bool night)
        {
            Line[][] v;
            if (!(All.TryGetValue(id, out v) || All.TryGetValue(Game.Card(id), out v))) return null;
            var l = v[night ? 1 : 0];
            // owner, 26 Dec: Bram and Durgan first meet at the Tlaxcatlan feast; until then neither names the other
            string hero = Game.Card(id), other = hero == "bram" ? "Durgan" : hero == "durgan" ? "Bram" : null;
            if (other == null || Game.Save == null || Game.Save.cleared.Contains(LodgeCityScreen.DurganFreed)) return l;
            var keep = new List<Line>();
            foreach (var x in l) if (x.text.IndexOf(other, System.StringComparison.Ordinal) < 0) keep.Add(x);
            return keep.Count > 0 ? keep.ToArray() : null;
        }

        /// <summary>Ari's lines at the Racing Reach (afternoon). Approved by Kyle, 1 Jan 2027.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] AriReach =
        {
            L(Emotion.Happy, "There she is! Flat, straight, no rocks. A river for babies! I love it."),
            L(Emotion.Neutral, "Hear that? Thump, and pull. You don't learn it with your ears."),
            L(Emotion.Neutral, "I put my hand in first, always. You say hello before you climb in."),
            L(Emotion.Happy, "Twenty paddles at home. Here I count ducks. The ducks don't keep time."),
        };

        /// <summary>Tzayul's lines in the Drum Loft (afternoon). Approved by Kyle, 1 Jan 2027.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] TzayulLoft =
        {
            L(Emotion.Serious, "Mind the third drum. It's in a mood."),
            L(Emotion.Embarrassed, "I've got oil on my feathers again. It's a herald's shine. That's what I'm calling it."),
            L(Emotion.Happy, "You can see the whole plaza from here. Everyone looks like they need an announcement."),
            L(Emotion.Neutral, "I'm not allowed to hit the big one. I've asked. I ask every day."),
        };

        /// <summary>Kemmet's lines on the Palace Terrace (afternoon and late evening). Approved by Kyle, 1 Jan 2027.</summary>
        [NoAutoStaticsCleanup] public static readonly Line[] KemmetTerrace =
        {
            L(Emotion.Neutral, "Sit. There's nothing to do here. I recommend it."),
            L(Emotion.Happy, "I've been watching that cloud. It has no plans at all. I admire it."),
            L(Emotion.Neutral, "People wave from down there. I wave back. I'm told that's the whole of it."),
            L(Emotion.Happy, "I used to know people only at the end. It's nicer to start in the middle."),
        };

        // id -> { day lines, night lines }
        [NoAutoStaticsCleanup] static readonly Dictionary<string, Line[][]> All = new Dictionary<string, Line[][]>
        {
            // ---------- the seven who had none (approved by Kyle, 1 Jan 2027) ----------
            { "ari", new[] {
                new[] { L(Emotion.Happy, "Everyone here carries things on their backs. Get a boat! Get ten boats!"), L(Emotion.Happy, "I've been greeted nine times this morning. I've hugged eight. One got away.") },
                new[] { L(Emotion.Happy, "Quiet city tonight. I could fix that."), L(Emotion.Neutral, "Lights on the water. Now that looks like home.") } } },
            { "kusi", new[] {
                new[] { L(Emotion.Happy, "I took the long way. I also took the short way. I had time."), L(Emotion.Happy, "Ask me the quickest way anywhere. Go on. Anywhere!") },
                new[] { L(Emotion.Neutral, "Roads are best at night. Nobody in front of you but the moon."), L(Emotion.Happy, "My feet say stop. My feet don't get a vote.") } } },
            { "nilo", new[] {
                new[] { L(Emotion.Serious, "See that wall? Blank. It's keeping me up at night."), L(Emotion.Happy, "I walked here on the ceiling. Mostly.") },
                new[] { L(Emotion.Happy, "Torchlight's a good yellow. Wobbly, but good."), L(Emotion.Neutral, "Everything's blue now. I respect blue. We're not close.") } } },
            { "pizo", new[] {
                new[] { L(Emotion.Happy, "Somebody's grilling something. Three streets over. Walk faster."), L(Emotion.Embarrassed, "I'm not following that basket. It's going my way.") },
                new[] { L(Emotion.Neutral, "Market's shut. Smells aren't."), L(Emotion.Embarrassed, "I've got something in my pocket for you. ...It was in there earlier.") } } },
            { "tavi", new[] {
                new[] { L(Emotion.Embarrassed, "I can't stop long. I can stop a bit. How long is a bit?"), L(Emotion.Neutral, "I know every hole in every wall here. In case. Always in case.") },
                new[] { L(Emotion.Surprised, "Was that an owl? Tell me that wasn't an owl."), L(Emotion.Neutral, "All quiet. I checked. I'll check again in a minute.") } } },
            { "tzayul", new[] {
                new[] { L(Emotion.Happy, "Make way for the Weaver! ...Nobody's in the way. I just like saying it."), L(Emotion.Happy, "I've learned a new big word. I'm waiting for somewhere to put it.") },
                new[] { L(Emotion.Embarrassed, "Hear ye... it's late. That's my quiet one. Was it quiet?"), L(Emotion.Neutral, "The plaza's so big when it's empty. I practised in it once. It answered.") } } },
            { "xico", new[] {
                new[] { L(Emotion.Serious, "Good walls, this city. I've counted the ways over them. Habit."), L(Emotion.Neutral, "Everyone bows here. At home we just nod and get back to work.") },
                new[] { L(Emotion.Neutral, "I walk before I sleep. Learn a place in the dark and you know it."), L(Emotion.Serious, "Nobody's challenged me all day. It's very polite here. I hate it.") } } },
            // ---------- the market (owner, 26 Dec): Breno ----------
            { "breno", new[] {
                new[] { L(Emotion.Happy, "Market's busy. Watch your purse. ...Not because of me."), L(Emotion.Happy, "Need anything found? A lost sandal? A lost turkey? I'm good at lost.") },
                new[] { L(Emotion.Happy, "Everything looks better by torchlight. Me especially."), L(Emotion.Neutral, "Doors open, torches lit. This city is ruining my career.") } } },
            // ---------- the festival steps (owner, 26 Dec): Cuica ----------
            { "cuica", new[] {
                new[] { L(Emotion.Neutral, "Too bright for fire. I'm saving myself."), L(Emotion.Happy, "If you hear drums tonight, that's me. Come.") },
                new[] { L(Emotion.Happy, "The festival square's this way. Follow the sparks."), L(Emotion.Serious, "Stay. The best dance is always the last one.") } } },
            // ---------- the palace garden (owner, 26 Dec): Lanu ----------
            { "lanu", new[] {
                new[] { L(Emotion.Serious, "Too bright. I'm going back in the shade."), L(Emotion.Embarrassed, "People keep looking at the tail. It's a tail. Most people have one.") },
                new[] { L(Emotion.Happy, "Better. Much better. The city's quieter in the dark."), L(Emotion.Neutral, "Fireflies over the canal. Count them with me. Quietly.") } } },
            // ---------- the market (owner, 26 Dec): Renzo ----------
            { "renzo", new[] {
                new[] { L(Emotion.Serious, "Have you eaten? Don't answer. I can see you haven't."), L(Emotion.Happy, "Market's loud today. Good. Loud means full.") },
                new[] { L(Emotion.Happy, "Still out? Here. Last tamale. I always keep one."), L(Emotion.Neutral, "The clinic torch is still lit. Somebody's always sick at night.") } } },
            // ---------- the palace (owner, 26 Dec): Ollin ----------
            { "ollin", new[] {
                new[] { L(Emotion.Serious, "Have you eaten? You look like you haven't eaten."), L(Emotion.Confused, "Tezca's on a roof again, isn't he. I can feel it.") },
                new[] { L(Emotion.Neutral, "I'm counting the torches. There should be sixty."), L(Emotion.Serious, "If it rains, come inside. Please.") } } },
            // ---------- the temple ----------
            { "tezca", new[] {
                new[] { L(Emotion.Happy, "Race you to the top! …Okay, maybe walk. These steps are taller than me."), L(Emotion.Happy, "Every sunrise, I'm the first one up here. The sun and me, we have a deal.") },
                new[] { L(Emotion.Happy, "From up here the whole city looks like spilled embers. Pretty, huh?"), L(Emotion.Embarrassed, "I keep watch so the others can sleep. Don't tell them I yawn a lot.") } } },
            { "bartholomew", new[] {
                new[] { L(Emotion.Serious, "I made my oath before a ruined altar. This one still stands. I mean to keep it that way."), L(Emotion.Neutral, "Kneel if you wish, Weaver. Or don't. The gods here seem patient.") },
                new[] { L(Emotion.Serious, "No one passes this doorway after dark without my leave."), L(Emotion.Serious, "Quiet nights are the dangerous ones. That's when people stop watching.") } } },
            { "elden", new[] {
                new[] { L(Emotion.Happy, "Third shelf, second fold: the founding of Tonatitlan. I've corrected it. Twice."), L(Emotion.Serious, "Mind the books on the left. They're older than the city walls.") },
                new[] { L(Emotion.Happy, "The torch is nearly out and I've found three new questions. A good night."), L(Emotion.Neutral, "Knowledge keeps. Sleep, however, does not. Off you go.") } } },
            { "ishan", new[] {
                new[] { L(Emotion.Surprised, "The Sunstone's rings line up with the stars. Somebody planned this very carefully."), L(Emotion.Confused, "Eight slots for eight shards. I've measured them. Twice. Mostly.") },
                new[] { L(Emotion.Surprised, "There, the bright one low in the south. It wasn't there last week."), L(Emotion.Happy, "Lie back and look up. Getting lost is much harder when you know the sky.") } } },
            { "noct", new[] {
                new[] { L(Emotion.Neutral, "The temple stair has the best echo in the city. Listen…"), L(Emotion.Serious, "A requiem is only sad if you play it too slowly.") },
                new[] { L(Emotion.Neutral, "The steps are cold and the stars are listening. Perfect audience."), L(Emotion.Sad, "Sit, if you like. This one's for no one in particular.") } } },

            // ---------- the palace ----------
            { "kemmet", new[] {   // Kemmet and Lin: owner, 26 Dec
                new[] { L(Emotion.Neutral, "Good day. No, don't straighten up. I'm not working."), L(Emotion.Happy, "Everyone's in such a hurry, and they've so much time. I find it charming.") },
                new[] { L(Emotion.Happy, "The quiet part's coming. It's the best part. Don't tell the morning."), L(Emotion.Neutral, "I count the torches as they go out. It's nicer than counting the other thing.") } } },
            { "lin", new[] {
                new[] { L(Emotion.Serious, "That awning's torn. Somebody should mend it. ...I'll get a needle."), L(Emotion.Embarrassed, "They keep thanking me. I've started taking the back lanes.") },
                new[] { L(Emotion.Neutral, "I've walked the west wall twice. Nobody asked me to. That's why I did."), L(Emotion.Neutral, "Go on. I'll be a little way behind you. I'm not following. I'm facing the same way.") } } },
            { "aurelian", new[] {
                new[] { L(Emotion.Neutral, "From here you can see every canal. My father's palace had a canal as well. Nobody was allowed to put his feet in it."), L(Emotion.Serious, "A crown is heavy. A city that trusts you is heavier.") },
                new[] { L(Emotion.Sad, "Empty thrones are honest. They don't pretend to be anything."), L(Emotion.Sad, "Sit with me a moment, Weaver. Princes get lonely too.") } } },
            { "caelum", new[] {
                new[] { L(Emotion.Happy, "Three diplomats, two dancers and one very confused guard. Good morning so far."), L(Emotion.Happy, "Smile, Weaver. The court notices who smiles.") },
                new[] { L(Emotion.Happy, "Moonlight flatters everyone. It's the only courtier I ever trusted."), L(Emotion.Happy, "Shall we pretend we're plotting something? It keeps the guards alert.") } } },
            { "lucien", new[] {
                new[] { L(Emotion.Happy, "Good day! *bows* And good day to you as well, sir dove."), L(Emotion.Serious, "A knight greets everyone who passes. Even the ones who don't greet back.") },
                new[] { L(Emotion.Serious, "The White Rose keeps the gate till dawn. You may rest easy."), L(Emotion.Confused, "I've bowed to the moon twice now. It hasn't bowed back. Rude.") } } },
            { "hector", new[] {
                new[] { L(Emotion.Serious, "Name and reason. …Right, it's you. Go on, then."), L(Emotion.Neutral, "Nobody gets through this gate unless I know them. I know a lot of people now.") },
                new[] { L(Emotion.Serious, "Night watch. Quiet so far. Let's keep it that way."), L(Emotion.Serious, "If you're wandering this late, at least take a torch.") } } },
            { "corin", new[] {
                new[] { L(Emotion.Happy, "Sit, sit. Let me look at that. …Oh, you're fine. Sit anyway."), L(Emotion.Happy, "Twelve scrapes, two burns and one very dramatic splinter so far today.") },
                new[] { L(Emotion.Neutral, "I keep a brazier lit in here. Hurt people come at odd hours."), L(Emotion.Serious, "You should be asleep. Doctor's orders. Well, medic's orders.") } } },
            { "pip", new[] {
                new[] { L(Emotion.Happy, "I polished it until I could see my whiskers! Do you think an eagle warrior would notice?"), L(Emotion.Happy, "One day I'll have my own armor. For now I'm practising on everyone else's.") },
                new[] { L(Emotion.Confused, "Mm… five more minutes… the bronze's… not shiny yet…"), L(Emotion.Embarrassed, "Oh! I wasn't sleeping! I was… guarding. With my eyes closed.") } } },

            // ---------- the courtyard ----------
            { "rowan", new[] {
                new[] { L(Emotion.Happy, "The marigolds say the morning's been good to them. They're very chatty today."), L(Emotion.Surprised, "Careful where you step. That's a new sprout. She's shy.") },
                new[] { L(Emotion.Neutral, "The flowers close at night. I think they're listening to the water."), L(Emotion.Happy, "Everything grows a little in the dark. People too, I think.") } } },
            { "thane", new[] {
                new[] { L(Emotion.Neutral, "This tree was here before the palace. It'll be here after."), L(Emotion.Neutral, "Stand still a while. You learn more that way.") },
                new[] { L(Emotion.Neutral, "Roots don't sleep. Neither do I, much."), L(Emotion.Serious, "Listen. The leaves are talking. Slowly.") } } },
            { "lumen", new[] {
                new[] { L(Emotion.Happy, "A crowd of six! My biggest audience before noon all week!"), L(Emotion.Embarrassed, "Request a song! Any song! …Not that one, I don't know that one.") },
                new[] { L(Emotion.Happy, "The crickets keep perfect time. I'm just the harmony."), L(Emotion.Surprised, "Shh, they're about to start the second verse.") } } },
            { "durgan", new[] {
                new[] { L(Emotion.Angry, "Bram! Again! I wasn't ready that time! HA!"), L(Emotion.Happy, "Want a go, Weaver? I'll go easy. Mostly.") },
                new[] { L(Emotion.Happy, "Best of nine. Then best of nineteen."), L(Emotion.Happy, "Losing is just winning that hasn't happened yet!") } } },
            { "bram", new[] {
                new[] { L(Emotion.Happy, "Three summers champion. Durgan's trying to make it a fourth for me."), L(Emotion.Serious, "Keep your guard up. Don't watch the fists, watch the feet.") },
                new[] { L(Emotion.Happy, "His arm's like an anvil. Mine's like two."), L(Emotion.Happy, "Put ten beans on me. I'll split it with you.") } } },
            { "garrick", new[] {
                new[] { L(Emotion.Serious, "Loose stone here. Give me an hour and it'll outlast us both."), L(Emotion.Happy, "*hums* Walls listen when you hum to them. That's the trick.") },
                new[] { L(Emotion.Neutral, "Forge stays hot till midnight. Good time to think."), L(Emotion.Happy, "Sparks are just tiny stars that forgot to leave.") } } },

            // ---------- the market ----------
            { "hildergrant", new[] {
                new[] { L(Emotion.Happy, "Pick a card, Weaver. Any card. …No, not that one. Pick again."), L(Emotion.Happy, "The house always wins. Fortunately, I am the house.") },
                new[] { L(Emotion.Serious, "Night games pay better. And cost more, of course."), L(Emotion.Happy, "Double or nothing? You look like a 'double' sort of person.") } } },
            { "ozric", new[] {
                new[] { L(Emotion.Happy, "A brew? It's only a tiny hex. You'll barely notice the hiccups."), L(Emotion.Happy, "Marigold leaf, swamp-rose, a dash of curse. Bestseller.") },
                new[] { L(Emotion.Serious, "Night brews are stronger. Sip slowly. Or don't. I'll watch."), L(Emotion.Neutral, "The bog says hello. It always says hello.") } } },
            { "jasper", new[] {
                new[] { L(Emotion.Embarrassed, "Three messages for the palace, one for you. …I may have read it. It's lovely."), L(Emotion.Happy, "Any message, any time. Smaller fee if you don't ask questions.") },
                new[] { L(Emotion.Happy, "Best view of every window in the city. For delivery purposes."), L(Emotion.Surprised, "Shh. Someone down there is painting a message to a sweetheart. Riveting.") } } },
            { "griff", new[] {
                new[] { L(Emotion.Happy, "Drink's on you, Weaver! …What? I'm paid in beans, not generosity."), L(Emotion.Happy, "HA! Did you hear the one about the jaguar and the canoe? Neither did I.") },
                new[] { L(Emotion.Happy, "Tavern's best after dark. Louder. Better stories. Worse decisions."), L(Emotion.Happy, "Pull up a stool. I'll tell you how I lost that tooth. Version three.") } } },
            { "kesh", new[] {
                new[] { L(Emotion.Angry, "That merchant's prices are criminal. I'd know."), L(Emotion.Neutral, "Looking for something? I can find it. Probably not in this stall, though.") },
                new[] { L(Emotion.Happy, "Don't look up. …You looked up."), L(Emotion.Neutral, "Night market's quieter. Easier to hear the beans.") } } },
            { "kael", new[] {
                new[] { L(Emotion.Neutral, "Good steel."), L(Emotion.Serious, "Balance. Edge. Enough.") },
                new[] { L(Emotion.Neutral, "Water's still."), L(Emotion.Neutral, "Stay. If you like.") } } },

            // ---------- the streets and canals ----------
            { "brannoc", new[] {
                new[] { L(Emotion.Happy, "Have you eaten? You have the look of someone who said yes to be polite."), L(Emotion.Neutral, "This water has walked a long way. So have I. We're getting on.") },
                new[] { L(Emotion.Serious, "I count the torches. If one goes out, I like to know why."), L(Emotion.Neutral, "Still water. That's a good sign. Usually.") } } },
            { "marrek", new[] {
                new[] { L(Emotion.Happy, "Every boat here has a secret compartment. Some of them even know it."), L(Emotion.Happy, "Tide's coming in. Good tide for honest work. Or the other kind.") },
                new[] { L(Emotion.Embarrassed, "This boat's empty. Definitely empty. Don't lift that sack."), L(Emotion.Neutral, "Night canals are the best roads in the city. Nobody watches the water.") } } },
            { "finn", new[] {
                new[] { L(Emotion.Happy, "The water's perfect! You coming in or what?"), L(Emotion.Happy, "Bet I can swim the whole canal before you walk it. Ready? Go!") },
                new[] { L(Emotion.Happy, "*splash* Night swim! The fish are way friendlier now."), L(Emotion.Embarrassed, "Don't tell Tlachi I'm in here. He'll want my name and a reason.") } } },
            { "reyn", new[] {
                new[] { L(Emotion.Neutral, "From here I can see a sparrow land three streets over."), L(Emotion.Serious, "Wind from the east. Smells like the chinampas. Rain by evening.") },
                new[] { L(Emotion.Neutral, "City lights blind you to the stars. Out in the dry country, the stars blind you."), L(Emotion.Serious, "I'll keep watch. Scouts don't sleep, we just blink slowly.") } } },
            { "vesper", new[] {
                new[] { L(Emotion.Neutral, "You found me. Most don't."), L(Emotion.Serious, "Walk on. I'm not here.") },
                new[] { L(Emotion.Serious, "The dark is honest. It never pretends to be the day."), L(Emotion.Neutral, "Look away twice and I'm gone. Look away once and I'm curious.") } } },
            { "toma", new[] {
                new[] { L(Emotion.Happy, "This one's for the bridge. This one's for the stairs. This one's… for you!"), L(Emotion.Happy, "Every lantern I make has a little wish folded inside.") },
                new[] { L(Emotion.Happy, "One more street and the whole city's glowing. Want to help?"), L(Emotion.Serious, "Nobody gets lost on my watch. Not while I've got a spark.") } } },
        };
    }
}
