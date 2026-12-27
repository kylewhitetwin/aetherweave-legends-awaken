using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Pair scenes and written banter (owner, 26 Dec 2026: "The Hearth plan", step 6; the approved text is in the review doc under
    /// "Pair scenes"). A pair has three scenes, a small arc of meeting, friction and friendship. Each opens once the two have done
    /// that many of their own pair favours together (Favours.PairCount) and both have the bond for it. They are listed under
    /// "With ..." in either hero's Spend time, don't use up the day's invitation, and give both heroes bond the first time.
    ///
    /// Lines use the outings' marks (Sc in LodgeInviteScenes.cs): the first hero's lines are bare ("H:"), the second's are
    /// "@id|H:". Part of LodgeCityScreen for that parser only; nothing here is the 3D city's.
    /// </summary>
    public partial class LodgeCityScreen
    {
        public const int PairBond = 60;

        /// <summary>need: a later stage this scene waits for than the pair does (null: the pair's).</summary>
        class PairScene { public string title, place, need; public bool day, dusk, night; public HangLine[] lines; }

        class PairSet
        {
            /// <summary>The two card ids, and the stage their scenes wait for (null: none).</summary>
            public string a, b, need;
            public PairScene[] scenes;
            /// <summary>Written banter by the hearth: who speaks first (his id), his line, and the other's answer.</summary>
            public string[][] banter;
            /// <summary>How many of their scenes you must have watched before a banter line can come up (0 unless listed here by index).</summary>
            public Dictionary<int, int> banterAfter = new Dictionary<int, int>();
        }

        /// <summary>One pair scene as Spend time offers it. outing is its save key.</summary>
        public class PairOption : InviteOption { public string partner; public int number; }

        /// <summary>The bond both heroes need for scenes 1, 2 and 3 (owner, 26 Dec).</summary>
        static int PairBondNeed(int number) { return number + 1; }

        [NoAutoStaticsCleanup] static readonly List<PairSet> Pairs = BuildPairs();

        static List<PairSet> BuildPairs()
        {
            var kusiTavi = new PairSet
            {
                a = "kusi", b = "tavi", need = "9-16",   // Kusi first sees Tonatitlan at 9-16
                scenes = new[]
                {
                    new PairScene { title = "Eleven to nothing", place = "The Palace Stair", day = true, lines = Sc("kusi",
                        "~Morning at the Palace Stair. Tavi comes down it three steps at a time, with a painted message under his arm. At the bottom, Kusi is bent over with his hands on his knees.",
                        "H:There he is! Eleven. That's eleven!",
                        "@tavi|C:Eleven what? Is somebody hurt?",
                        "~Kusi straightens up and puts one hand behind his back. He isn't quick enough. There's a cord in it, with a row of little knots.",
                        "@tavi|C:What's that?",
                        "E:It's a list. Of things.",
                        "@tavi|C:What things?",
                        "E:...Races.",
                        "~Tavi looks at the cord. Then he looks up the hill, and back at the cord.",
                        "@tavi|U:We've been RACING?",
                        "N:Since the full moon. You take the roofs and I take the road. I didn't like to say. You might have tried harder.",
                        "@tavi|S:Eleven races. ...Who's winning?",
                        "E:Well. It depends how you count.",
                        "@tavi|S:How do YOU count?",
                        "E:Eleven to nothing. ...To you.",
                        "?Tavi turns to you. He's trying very hard not to look pleased.|\"You didn't notice?\"|\"Ask him why he kept going.\"",
                        "1>@tavi|H:I didn't know I was PLAYING! ...Eleven! I've got to tell my father. No. I've got to tell everyone.",
                        "2>H:Because he's good! On the great road there's nobody beside you. There's just the next station. I'd forgotten what it's like, having somebody to lose to.",
                        "~Tavi bounces once on his toes. Then he stops, and his ears go pink.",
                        "@tavi|E:There's an old conch-blower, up on the temple. I race him every morning. ...He doesn't know, either.",
                        "U:You do it TOO?",
                        "@tavi|H:Four hundred wins.",
                        "~For a moment neither of them says anything. It may be the first time.",
                        "H:Tomorrow, then. A proper one. You'll know about it and everything.",
                        "@tavi|S:Then we start again from nothing. It doesn't count if the other one doesn't know.",
                        "C:What about the conch-blower?",
                        "@tavi|E:...We're not talking about the conch-blower.",
                        "~He's gone, straight up the wall and over the roof. Kusi sets off after him at a run, in the wrong direction.") },
                    new PairScene { title = "The second bridge", place = "The West Gate", dusk = true, lines = Sc("kusi",
                        "~Sundown at the West Gate. Tavi stands in the middle of the road, holding his staff in both hands. He isn't bouncing.",
                        "@tavi|A:He had one message. ONE. There's a baby in the lower city with a fever, and the healer's out in the far fields. I gave it to him myself. He said he knew the road.",
                        "~Kusi comes through the arch at a jog. He sees Tavi's face, and slows down.",
                        "H:She's coming! She's got her bag, she's right behind me, she's...",
                        "@tavi|A:The sun's DOWN.",
                        "C:It's only just down.",
                        "@tavi|A:I'd have been there and back twice! You stopped. A farmer saw you, sitting at the second bridge.",
                        "S:...Yes. I stopped.",
                        "@tavi|A:You don't STOP! You run until it's out of your hands! If it's late, it isn't a message any more. It's just bad news!",
                        "~Kusi opens his mouth. For once, nothing comes out of it.",
                        "D:That's the thing I'm afraid of. You ought to know that. It's the only thing.",
                        "@tavi|S:Then why did you stop?",
                        "~Kusi looks at his feet. There's a puddle round them. His tunic is wet to the chest.",
                        "?Tavi hasn't noticed.|\"Kusi, why are you wet?\"|\"Tavi. Look at his tunic.\"",
                        "1>E:There was a boy in the canal, under the second bridge. He'd gone in after a ball. ...I don't like water. There wasn't time to not like it.",
                        "2>@tavi|C:...You don't even like canoes.",
                        "2>E:There was a boy under the second bridge. He'd gone in after a ball. It isn't very deep. It is if you're small.",
                        "~Tavi's ears go slowly down.",
                        "@tavi|D:You could have SAID.",
                        "D:You were right, though. It was late. He was in the water, and it was late. They're both true. I hate that.",
                        "~Tavi turns his staff round in his hands.",
                        "@tavi|D:I'd have been on time. ...I'd have gone straight over that bridge. I don't look down when I've got a message. I'd never have known he was there.",
                        "~Neither of them seems to like that very much.",
                        "S:At home, nobody runs the whole road. You run your piece as hard as you can, because somebody's waiting at the end of it. Then he runs his. So if one of you has to stop, the message doesn't.",
                        "@tavi|S:Two runners. For one message.",
                        "N:It's not because one of them's slow.",
                        "~Tavi thinks about it. It takes him nearly three breaths.",
                        "@tavi|S:...Next time, I'm at the second bridge.",
                        "~A torch comes along the causeway, moving fast. It's the healer. She lifts one hand as she goes by, and doesn't stop.",
                        "H:She's quick, isn't she? ...I could beat her.",
                        "@tavi|H:No, you couldn't.",
                        "~The baby's fever breaks before midnight. Tavi is first with the news. He takes it straight to Kusi.") },
                    new PairScene { title = "Somebody at the other end", place = "The West Gate", night = true, lines = Sc("kusi",
                        "~Night on the canal road. The old ceiba stands between you and the West Gate, black against the stars. Something in it says \"hoo\".",
                        "@tavi|E:The gate wants the watch list by midnight. I could go round. It's only twice as far.",
                        "~Kusi is looking up at the tree with great interest.",
                        "C:What's in it?",
                        "@tavi|D:Owls.",
                        "C:How many?",
                        "@tavi|D:ALL of them.",
                        "~Kusi doesn't laugh. He looks at the tree, and then at the road on the far side of it.",
                        "S:Well, it's two pieces, isn't it? I can take it past the tree. That's one. Or I can go and stand on the other side, and then you'd have somebody to run to. They're both proper pieces.",
                        "~Tavi is quiet for a long time.",
                        "@tavi|S:...The other side. Stand where I can see you.",
                        "N:You won't see me. It's dark. You'll hear me, though.",
                        "~That has never been in doubt. He jogs off under the branches, talking. His voice gets smaller and smaller, but it doesn't stop.",
                        "H:...so the THIRD station has the good soup, but you have to ask about the chili, because one time...",
                        "?Tavi's holding his staff so tightly that it shakes.|\"I'll walk on the tree side.\"|\"He's still on the soup.\"",
                        "1>@tavi|S:You did that before. ...No. Stay here. I'd like somebody at this end, too.",
                        "2>@tavi|S:He's not going to stop, is he? He's just going to keep going until I get there. ...All right. All right!",
                        "~He runs. Overhead, something very large opens its wings. Tavi's tail goes out straight, and he doesn't look up.",
                        "H:...and LOOK at the sky, it's a good one! Not the stars! Look in between! In the dark bits!",
                        "~Halfway across, Tavi looks up.",
                        "@tavi|U:...There's a LLAMA! In the SKY!",
                        "~By the time you catch up, the list has been delivered, and they're both lying flat on their backs in the middle of the causeway, out of breath.",
                        "N:Those are her eyes. That dark bit's her baby.",
                        "@tavi|N:I always thought the dark bits were owls.",
                        "H:Some of them are owls.",
                        "~Tavi laughs until he gets the hiccups.",
                        "@tavi|H:So who won?",
                        "H:Nobody! It was one message. You can't win half of it.",
                        "@tavi|C:Then what goes on the cord?",
                        "~Kusi takes out the cord and ties something new at the end of it: two strands, each one through the other.",
                        "E:That one's not a number. It means \"there was somebody at the other end\". It's one of the old knots. ...I'm almost sure.",
                        "~Tavi holds the end of the cord up against the sky, and looks at it for a while.",
                        "@tavi|N:The conch-blower gets up soon.",
                        "H:Does he know yet?",
                        "@tavi|H:No.",
                        "~They look at each other. Then they're both running.") },
                },
                banter = new[]
                {
                    new[] { "kusi", "Left at the fish stall. I've got it now.", "The fish stall moved." },
                    new[] { "kusi", "Palace to the West Gate, three hundred breaths!", "You talked for two hundred of them." },
                    new[] { "tavi", "Who tied a knot in my sash?", "It says \"lunch\"." },
                    new[] { "kusi", "Does this city have any stairs that only go down?", "Not when you're late." },
                    new[] { "tavi", "Twelve owls last night. I counted.", "Did you say hello?" },
                },
            };
            kusiTavi.banterAfter[4] = 3;   // the owls: only after "Somebody at the other end"
            var kanekHildergrant = new PairSet
            {
                a = "marrek", b = "hildergrant", need = "7-16",   // Kanek first reaches Tonatitlan at 7-16; the third speaks of his charts (10-1)
                scenes = new[]
                {
                    new PairScene { title = "Three of a kind", place = "The Tavern", night = true, lines = Sc("marrek",
                        "~Evening at the Tavern. Hildergrant has the best table. Kanek is sitting across from him with five cards, a heap of dried beans and a very innocent face.",
                        "@hildergrant|H:Weaver! Sit, sit. I'm teaching this gentleman to play. He's a natural.",
                        "H:Never touched a card before tonight. Lovely little things. So many pictures.",
                        "~He scratches his ear. One of the cards in his hand is not the card that was there before.",
                        "@hildergrant|N:And what have you got?",
                        "H:Three of these. With the little waves on.",
                        "~He lays them down proudly. Hildergrant looks at them for some time.",
                        "@hildergrant|N:Three twos of tides.",
                        "H:Is that good?",
                        "@hildergrant|N:There's one two of tides in the deck.",
                        "~Nobody says anything. A fourth one slides out of Kanek's sleeve and lands in the beans.",
                        "E:...Beginner's luck?",
                        "?They both look at you.|\"You knew he was cheating.\"|\"Did he at least cheat well?\"",
                        "1>@hildergrant|H:Since the first hand. He's got wonderful paws. I'd have stopped him, but I wanted to see how it came out.",
                        "2>@hildergrant|H:Beautifully! I've seen men hanged who couldn't do it half so well. It's the lowest card there is. That's the only trouble.",
                        "C:Wait. The lowest?",
                        "@hildergrant|N:You threw away a king to make room for it. Twice.",
                        "~Kanek puts his head down slowly on the table.",
                        "D:I cheated my way into LOSING?",
                        "@hildergrant|H:Four times. I've never seen anything like it. I was nearly in tears.",
                        "C:So how do YOU do it? You've won every hand. Where do you keep them?",
                        "@hildergrant|N:I don't. I just look at people. Your whiskers go up when you're about to be clever.",
                        "~Kanek puts a paw over his whiskers.",
                        "E:That's worse. That's much worse than cheating.",
                        "@hildergrant|N:I've always thought so.",
                        "~Kanek starts pushing the beans across the table. Then he stops, and pushes half of them back to his own side.",
                        "N:Those are for the lesson. These are for the four cards. They took me all afternoon to paint.",
                        "~Hildergrant picks one up and holds it to the lamp. He turns it over. He turns it back.",
                        "@hildergrant|U:...You PAINTED these?",
                        "H:Same time tomorrow?",
                        "@hildergrant|H:Oh, I wouldn't miss it for a fleet.") },
                    new PairScene { title = "The grandmother from Chalchapan", place = "The East Ring Market", day = true, lines = Sc("marrek",
                        "~Late afternoon in the East Ring Market. The stalls are packing up. Hildergrant takes your elbow and steers you behind a stack of baskets.",
                        "@hildergrant|S:I need a witness. Somebody's robbing our otter.",
                        "@hildergrant|S:He sells forty beans' worth of fish a day. I've counted. He goes home with none. Every day, for a month! I've been watching to see who takes it.",
                        "~Across the way, Kanek ties up a small sack, looks both ways, and leaves it on the step of a house with a mended roof.",
                        "@hildergrant|H:There! Kanek! You've dropped your...",
                        "~The door opens. A woman looks out, with three children behind her. She looks at the sack. She looks at Kanek.",
                        "E:...It's from the grandmother. In Chalchapan. Like always. I only carry it.",
                        "@hildergrant|C:What grandmother? He's been putting his own...",
                        "~He hears himself say it. It's too late. The woman has put her hand over her mouth.",
                        "~Kanek walks away, quite fast, and doesn't stop until there's a wall between him and the street.",
                        "A:You COUNTED me?",
                        "@hildergrant|C:I thought you were being robbed.",
                        "A:They lost their house. They lost everything they had. They'd never have taken it from me. They'd take it from an old woman they'd never have to thank! And now they'll have to look at me and be GRATEFUL!",
                        "@hildergrant|D:I was trying to help.",
                        "A:You were reading me. Like a mark. I thought we were friends, and I was a TABLE!",
                        "~Hildergrant has an answer ready. You can see it. He looks at it, and puts it away again.",
                        "?Neither of them will look at the other.|\"He was worried about you, Kanek.\"|\"Tell him why you count, Hildergrant.\"",
                        "1>A:Then he could have asked! It's three words. \"Are you all right?\" ...Four words.",
                        "1>@hildergrant|D:It didn't cross my mind. To ask. It honestly didn't.",
                        "2>@hildergrant|S:Because if I know what everybody's got, nobody can surprise me. ...It's a very good way to win. I've been told it's not much of a way to have supper.",
                        "@hildergrant|S:I'll give you one back. That's fair, isn't it? I've not lost at cards for eleven years. It's because I never sit down with anyone who might beat me.",
                        "S:You sat down with me.",
                        "@hildergrant|E:...Yes.",
                        "~Kanek stares at him.",
                        "S:That's the rudest thing anyone's ever said to me.",
                        "@hildergrant|S:It's the truest thing I've got. I don't have many. I thought you should have one.",
                        "~There's a small cough. The oldest of the three children is standing at the corner, holding something folded.",
                        "~\"It's for the grandmother,\" she says, looking very hard at Kanek. \"Mama made it. She says to tell her thank you, and that we won't say anything.\"",
                        "~It's a shawl. It has fish on it. Kanek holds it, and for once he can't seem to find his grin.",
                        "D:...I'll see that she gets it.",
                        "~The next morning there are two sacks on the step. The second one has a silver piece in it. Nobody in Tonatitlan has the least idea what to do with a silver piece.") },
                    new PairScene { title = "One fair hand", place = "The Fishers' Dock", need = "11-15", night = true, lines = Sc("marrek",
                        "~Night on the Fishers' Dock. There's an upturned basket with a lamp on it. Kanek is wearing the shawl. Neither of them has dealt the cards.",
                        "N:Sit down, Weaver. We're not playing. We're just sitting near it.",
                        "@hildergrant|N:He asked me what the worst sale I ever made was. As a joke.",
                        "~He squares the deck. It was square already.",
                        "@hildergrant|S:Blades. To Lord Cacamatl's steward. Far more than any city needs, and I noticed. I notice everything! I sold them to him anyway, and gave him a very good price for taking the lot.",
                        "@hildergrant|D:I told the prince to watch that man's hands. I didn't tell him who'd filled them.",
                        "~The water slaps under the boards.",
                        "S:Charts. Every reef and every harbour. A sack of beans and some gold dust. She said they were for a friend who liked the sea.",
                        "@hildergrant|S:Did you believe her?",
                        "D:I didn't ask. That's how you do it. You don't ask, and then you never knew.",
                        "@hildergrant|S:...Yes. That's exactly how you do it.",
                        "S:I've tried to mark it down. What I owe. I don't know how you'd write it. It's all the pages.",
                        "?The lamp gutters. They both look tired.|\"You both told the truth in the end.\"|\"You're both still here.\"",
                        "1>@hildergrant|D:At the end. It's a terrible time for it. Everyone else has already paid.",
                        "1>N:...Better than after the end, though.",
                        "2>S:I had a boat. I had a boat the whole time. I kept thinking I'd get in it.",
                        "2>@hildergrant|N:I had a cart. I even greased the wheels.",
                        "~Nobody says anything for a while. It isn't a bad sort of quiet.",
                        "N:Deal the cards.",
                        "@hildergrant|N:What are we playing for?",
                        "H:Nothing. No beans. And I've got nothing up my sleeve. I haven't even got sleeves. I've got a shawl.",
                        "@hildergrant|N:Then I won't look at you.",
                        "~He turns himself all the way round on his stool, until he's facing the lake, and holds his cards up in front of him.",
                        "~It's the worst game of cards you have ever seen. Kanek keeps asking what beats what. Hildergrant has to ask him what he's put down.",
                        "C:Four of the ones with fire on. Is that good?",
                        "~Hildergrant turns round. He looks at Kanek's cards. He looks at his own. He looks at Kanek's again.",
                        "@hildergrant|U:...I've lost.",
                        "S:You let me.",
                        "@hildergrant|U:I did NOT. I had three kings! I was going to be kind about it!",
                        "~His ears have gone straight up. He looks horrified. Then, slowly, he starts to laugh, and it isn't the laugh he uses on people.",
                        "@hildergrant|H:Eleven years! It's HORRIBLE! Is this what it's like for everybody?",
                        "H:Every day. You get used to it.",
                        "~He takes out his tally book from habit. He looks at it, and puts it away again without opening it.",
                        "@hildergrant|C:You're not going to mark it down? You WON.",
                        "N:I'll remember.",
                        "~Hildergrant gathers up the cards, and holds out the deck to him.",
                        "@hildergrant|H:Again. And I want you to know, I haven't the faintest idea who's going to win.") },
                },
                banter = new[]
                {
                    new[] { "marrek", "I've got a feeling about tonight.", "It's in your left sleeve." },
                    new[] { "hildergrant", "What do you call an honest smuggler?", "Late for supper." },
                    new[] { "marrek", "Pearl for your coat?", "That's my pearl." },
                    new[] { "hildergrant", "Never trust a man who smiles too much.", "You're smiling." },
                    new[] { "marrek", "That's two you've lost now.", "I'm told it builds character." },
                },
            };
            kanekHildergrant.banterAfter[4] = 3;   // only after "One fair hand"
            var tezcaTlachi = new PairSet
            {
                a = "tezca", b = "hector",    // no lock on the first; the second follows Tezca's return from the sea, the third their trip to the mountains
                scenes = new[]
                {
                    new PairScene { title = "A basket of marigolds", place = "The West Gate", day = true, lines = Sc("tezca",
                        "~Morning at the West Gate. The farmers are going home across the causeway with their empty baskets. One of the baskets is walking along on a pair of legs you know. A jaguar's tail is sticking out behind.",
                        "@hector|S:Name and reason.",
                        "~The basket stops.",
                        "E:...Old Tenoch. My knee.",
                        "~Just behind it, Old Tenoch looks down at his knee, and then at the basket.",
                        "@hector|S:Young lord.",
                        "S:There's no young lord here. There's only Tenoch.",
                        "~Tlachi lifts the basket off with the end of his tepoztopilli. Tezca is underneath it, with a petal on his nose.",
                        "U:How did you KNOW?",
                        "@hector|N:You waved at me.",
                        "E:I was being polite!",
                        "@hector|S:You're meant to be in the palace.",
                        "A:I'm always meant to be in the palace! I only want to go to the fields. Every flower on the temple steps, somebody grew out there, and I've never said thank you. Not once. Do you know what it's like, never being allowed through a gate?",
                        "@hector|S:I'm not allowed to leave one.",
                        "~They look at each other. It doesn't seem to be something either of them had thought about before.",
                        "?The farmers are waiting. So is Tlachi's rule.|\"What does the rule say, exactly?\"|\"He did give you a reason.\"",
                        "1>@hector|S:\"Name and reason. A true name and a true reason, and the gate opens.\" ...That's all of it. It doesn't say anything about princes.",
                        "2>@hector|N:He gave me a wrong name and a wrong knee. ...But the second reason was a good one. I've let people out for worse.",
                        "~Tlachi thinks it over for a long time. Then he puts his feet together and lowers the tepoztopilli across the road.",
                        "@hector|S:Name and reason.",
                        "~Tezca takes the petal off his nose. He stands up very straight.",
                        "S:Tezca. To say thank you.",
                        "@hector|H:...Enter. I mean, leave. I mean, be back before the second conch, and don't wave at anybody.",
                        "~Tezca is through the gate before he's finished. He runs a little way along the causeway, and stops, and runs all the way back.",
                        "H:What do you want? From out there? I'll bring you something!",
                        "~Nobody seems to have asked Tlachi this before.",
                        "@hector|E:...A fig. If there is one.",
                        "~He's back well after the second conch, with mud to his knees and nine figs. That evening Tlachi's father paints the day's names in the gate book. He gets as far as \"Tezca. To say thank you.\" He looks at it for some time, and then he takes a fig.") },
                    new PairScene { title = "The fifth one", place = "Gatehouse Lookout", need = "7-16", night = true, lines = Sc("tezca",
                        "~Night on the gatehouse. Tlachi has the watch. There are little scratches on the parapet beside him, in neat rows. There are a lot of rows.",
                        "~Tezca comes up the stairs two at a time, with something behind his back.",
                        "H:I brought you a shell! It's got the whole sea in it. You put it on your ear. Xico says it's just your own blood going round, but he's wrong.",
                        "@hector|S:Thank you, young lord.",
                        "~He puts it down on the parapet. He doesn't put it on his ear.",
                        "C:...You're being a guard at me.",
                        "@hector|S:I'm on watch.",
                        "C:You've been on watch since I got home! What are all those scratches?",
                        "@hector|S:Days.",
                        "~Tezca looks at the rows. He starts to count them, and gives up.",
                        "D:I TOLD you why. I needed somebody here. I needed it to be you.",
                        "@hector|S:You told me at the landing. I had my pack on. There were people watching.",
                        "C:I thought you'd be pleased! You love this gate!",
                        "@hector|A:I do love it! I stood on it every night and looked at the road, and I didn't know if you were dead!",
                        "~It's very quiet. Down on the causeway, one of the torches goes out.",
                        "@hector|A:You broke the only rule your father ever made, and you got a crew and a boat and the sea. I've kept every rule there is. I got left behind.",
                        "A:You think I wanted to go without you? I was frightened the WHOLE TIME! You always know what to do next. I kept turning round to ask you, and it was only Xico!",
                        "?Neither of them seems to know what to do with that.|\"Did you tell him that, Tezca?\"|\"What should he have done, Tlachi?\"",
                        "1>E:...No. I said, \"Not this time.\" I'd practised a longer one. It was good. I got to the landing, and it all fell out of my head.",
                        "2>@hector|S:Asked me. The night before. I'd have said yes. I'd have hated it, and I'd have said yes. But I'd have been the one who said it.",
                        "~Tezca sits down against the parapet, under the scratches.",
                        "D:I'm sorry. I'm not sorry you were here. I'm sorry I didn't ask. ...I get those mixed up a lot.",
                        "~Tlachi doesn't answer. After a while he pours out a second cup of chocolate and holds it down to him. It's stone cold.",
                        "E:That's horrible.",
                        "@hector|N:It's a tradition.",
                        "N:Can I stay for the watch?",
                        "@hector|S:You have to stand up. You can't talk. And you have to look at the road, even when there's nothing on it.",
                        "~Tezca stands up. He doesn't talk. He looks at the road. He lasts for nearly a hundred breaths, and then he's asleep standing up, with his chin on the parapet.",
                        "~Tlachi puts his father's cloak round him. Then, when he thinks you're not looking, he picks up the shell and puts it on his ear.",
                        "~In the morning there's a line through all the scratches, from one end to the other.") },
                    new PairScene { title = "Half a length", place = "The Racing Reach", need = "9-16", day = true, lines = Sc("tezca",
                        "~Early morning on the Racing Reach. Two narrow canoes. Tlachi is kneeling in one of them, very straight. The other one is going round in a slow circle with Tezca in it.",
                        "E:The lake's crooked again!",
                        "@hector|S:Pull from the hip. Not the arms. The HIP.",
                        "U:How do you know all this? You're good. You're really good!",
                        "~Tlachi looks at the bank. He looks at the reeds. There's nobody there but you.",
                        "@hector|E:I won the cup last summer. The junior one. Nobody knows. My father thinks I was sharpening things.",
                        "U:You broke a RULE?",
                        "@hector|E:I was late for drills. Six times.",
                        "~Tezca is so delighted that he lets go of his paddle, and has to lean out a long way to get it back.",
                        "H:That's the best thing I've ever heard. I won't tell. I'll take it to my GRAVE.",
                        "~He drifts for a bit. The mist is coming off the water.",
                        "S:I have to ask you something. I'm doing it the night before. Well, the years before.",
                        "@hector|C:Before what?",
                        "S:When I'm Great Chief, everybody's going to say yes to me. They're already practising. You're the only one who ever says no. I wanted to ask if you'd stay. Next to me. In the palace.",
                        "~Tlachi doesn't say anything for a long time.",
                        "@hector|S:I'm going to be the warden. Like my father. I want to paint my name on that line more than anything.",
                        "D:Oh. ...Yes. I know. I knew that, really.",
                        "?His paddle trails in the water.|\"A warden can say no to anybody.\"|\"It isn't very far from the palace to the gate.\"",
                        "1>@hector|N:That's true. That's nearly all it is. ...It's most of the job, saying no.",
                        "2>N:Three hundred breaths. Tavi told me. ...I could do it in four.",
                        "@hector|S:The warden asks everyone. Traders and priests. Everyone who comes. If you were chief, I'd still ask you.",
                        "C:Even if I was in a hurry?",
                        "@hector|S:Even if you had an army behind you. ...Most of all then. Name and reason. And if it wasn't a good reason, I wouldn't open it.",
                        "~Tezca thinks about that. Slowly, his whole face changes.",
                        "H:That's better. That's MUCH better than next to me!",
                        "@hector|N:You'd be furious.",
                        "H:I'd be so furious! Promise you'll do it anyway.",
                        "~Tlachi puts his paddle across his knees and lays one paw flat on it, the way the wardens do.",
                        "@hector|S:I promise. ...Tezca.",
                        "~Not \"young lord\". Tezca hears it. You can tell by his ears. He has the sense not to say anything about it, for very nearly three breaths.",
                        "H:You said my NAME!",
                        "@hector|H:Race you to the last post.",
                        "~It isn't close. Then it is, because Tlachi has slowed down to shout advice. Then Tezca pulls from the hip for the first time in his life, and goes straight into the side of him.",
                        "~A little after the second conch, the warden of the West Gate looks down from his wall at two boys and two paddles and a great deal of water.",
                        "~\"Name and reason,\" he says.",
                        "E:Tezca. I fell in.",
                        "@hector|E:...Tlachi. So did I.",
                        "~The warden looks at the paddles. He looks at them for a long while. Then he opens the gate, and paints it in the book exactly as they said it.") },
                },
                banter = new[]
                {
                    new[] { "hector", "Name and reason.", "Tezca. I'm cold." },
                    new[] { "tezca", "Could you beat me up the temple steps?", "I'd be on duty." },
                    new[] { "hector", "You've got honey on your ear.", "That's for later." },
                    new[] { "tezca", "What do you think about on watch?", "Tamales. Don't put that in the book." },
                    new[] { "tezca", "The lake was straight this morning!", "You pulled from the hip." },
                },
            };
            tezcaTlachi.banterAfter[4] = 3;   // only after the third scene
            return new List<PairSet> { kusiTavi, kanekHildergrant, tezcaTlachi };
        }

        static PairSet PairOf(string x, string y)
        {
            x = Game.Card(x); y = Game.Card(y);
            return Pairs.Find(p => (p.a == x && p.b == y) || (p.a == y && p.b == x));
        }

        static string PairKey(PairSet p, int number) { return "pair:" + Favours.PairKey(p.a, p.b) + "#" + number; }

        static bool PairSeen(PairSet p, int number) { return Game.Save.seenScenes != null && Game.Save.seenScenes.Contains(PairKey(p, number)); }

        static int PairsWatched(PairSet p) { int n = 0; for (int i = 1; i <= p.scenes.Length; i++) if (PairSeen(p, i)) n++; return n; }

        static CharacterData OwnedCard(string card) { return Game.OwnedCharacters().Find(c => Game.Card(c.id) == card); }

        /// <summary>The pairs written so far, as card ids (the tests, and the favours' pairs still to come).</summary>
        public static List<string[]> WrittenPairs() { return Pairs.ConvertAll(p => new[] { p.a, p.b }); }

        /// <summary>The pair scenes this hero shares with heroes you own, told from his side: his lines are his, the other's a guest's.
        /// why says what a shut one waits for: the story, favours together, or bond.</summary>
        public static List<PairOption> PairOptions(string heroId, bool withLines = true)
        {
            var list = new List<PairOption>();
            var c = Game.DB.Character(heroId);
            if (c == null || Game.Owned(c.id) == null) return list;
            var me = Game.Card(c.id);
            foreach (var p in Pairs)
            {
                if (p.a != me && p.b != me) continue;
                var other = OwnedCard(p.a == me ? p.b : p.a);
                if (other == null) continue;
                int bond = Mathf.Min(Game.Owned(c.id).bond, Game.Owned(other.id).bond), together = Favours.PairCount(p.a, p.b);
                for (int i = 0; i < p.scenes.Length; i++)
                {
                    var s = p.scenes[i];
                    int n = i + 1;
                    var need = s.need ?? p.need;
                    string why = need != null && !Game.Save.cleared.Contains(need) ? "(" + NeedLabel(need) + ")"
                        : together < n ? (n == 1 ? "(after a favour together)" : "(after " + n + " favours together)")
                        : bond < PairBondNeed(n) ? "(both at bond " + PairBondNeed(n) + ")" : "";
                    if (TestMode.On) why = "";   // TEST MODE (remove before release): every pair scene is open
                    var o = new PairOption { partner = other.id, number = n, outing = PairKey(p, n), name = s.title, place = s.place, why = why, seen = PairSeen(p, n),
                                             day = s.day, dusk = s.dusk, night = s.night, flashback = Hearth.Act2, lines = new List<SceneLine>() };
                    if (withLines)
                        foreach (var l in s.lines)
                        {
                            bool said = !string.IsNullOrEmpty(l.who);
                            bool his = said && l.who == me;
                            o.lines.Add(new SceneLine { who = his ? c.id : said ? other.id : "", guest = said && !his, name = said && !his ? other.ShortName : null, text = l.text, mood = l.mood, branch = l.branch, options = l.options });
                        }
                    list.Add(o);
                }
            }
            return list;
        }

        /// <summary>A pair scene watched to the end: ticked, with bond for both the first time. Returns what to say about it.</summary>
        public static string FinishPair(string heroId, PairOption o)
        {
            if (Game.Save.seenScenes == null) Game.Save.seenScenes = new List<string>();
            if (Game.Save.seenScenes.Contains(o.outing)) return "";
            Game.Save.seenScenes.Add(o.outing);
            Game.AddBond(heroId, PairBond); Game.AddBond(o.partner, PairBond);
            Game.Commit();
            return "+" + PairBond + " bond with " + Game.DB.Character(heroId).ShortName + " and " + Game.DB.Character(o.partner).ShortName;
        }

        /// <summary>A written exchange for two heroes by the hearth, or null when none is written (Act 2's come with the camp).</summary>
        public static List<HearthDay.Said> PairBanter(CharacterData x, CharacterData y, int roll)
        {
            var p = x == null || y == null || Hearth.Act2 ? null : PairOf(x.id, y.id);
            if (p == null || p.banter == null) return null;
            int watched = PairsWatched(p), after;
            var open = new List<string[]>();
            for (int i = 0; i < p.banter.Length; i++) if (!p.banterAfter.TryGetValue(i, out after) || watched >= after) open.Add(p.banter[i]);
            if (open.Count == 0) return null;
            var b = open[roll % open.Count];
            var first = Game.Card(x.id) == b[0] ? x : y;
            return new List<HearthDay.Said> { new HearthDay.Said { who = first, line = b[1] }, new HearthDay.Said { who = first == x ? y : x, line = b[2] } };
        }
    }
}
