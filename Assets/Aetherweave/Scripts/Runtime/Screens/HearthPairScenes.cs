using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Pair scenes and written banter (owner, 26 Dec 2026: "The Hearth plan", step 6; the first three pairs' approved text is in the review
    /// doc under "Pair scenes"; the owner left the last two pairs to Claude, so theirs is only here). A pair has three scenes, a small arc of meeting, friction and friendship. Each opens once the two have done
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
        class PairScene { public string title, place, need; public bool day, dusk, night; public HangLine[] lines;
            /// <summary>Someone who isn't seen until a line of narration (else each comes on when he first speaks): his card id, and how the line starts.</summary>
            public string enterWho, enterLine; }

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
        public class PairOption : InviteOption { public string partner, enterWho, enterLine; public int number; }

        /// <summary>The bond both heroes need for scenes 1, 2 and 3 (owner, 26 Dec).</summary>
        static int PairBondNeed(int number) { return number + 1; }

        [NoAutoStaticsCleanup] static readonly List<PairSet> Pairs = BuildPairs();

        static List<PairSet> BuildPairs()
        {
            var kusiTavi = new PairSet
            {
                a = "kusi", b = "tavi", need = "9-11",   // Kusi first sees Tonatitlan at 9-11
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
                a = "marrek", b = "hildergrant", need = "7-9",   // Kanek first reaches Tonatitlan at 7-9; the third speaks of his charts (10-1)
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
                    new PairScene { title = "One fair hand", place = "The Fishers' Dock", need = "11-12", night = true, lines = Sc("marrek",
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
                    new PairScene { title = "The fifth one", place = "Gatehouse Lookout", need = "7-9", night = true, lines = Sc("tezca",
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
                    new PairScene { title = "Half a length", place = "The Racing Reach", need = "9-11", day = true, lines = Sc("tezca",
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
            var xookTochin = new PairSet
            {
                a = "finn", b = "pip",    // no lock: Xook isn't in the campaign, and Tochin is there from the start
                scenes = new[]
                {
                    new PairScene { title = "Eagle warriors don't float", place = "The Reed Shallows", day = true, lines = Sc("finn",
                        "~Morning at the Reed Shallows. Tochin is standing in the lake up to his knees, in all his bronze, with his short sword out. He's glaring at the water.",
                        "@pip|S:I can't swim. I have to learn it today. What if somebody needs saving, and they're in the lake?",
                        "~A large fin comes round the reeds and stops beside him. Xook's grin comes up after it.",
                        "H:Somebody order a shark?",
                        "@pip|U:AAH! ...I wasn't scared. That was my war cry.",
                        "H:It was a good one! Right. First lesson. Take off the bronze.",
                        "@pip|A:Eagle warriors NEVER take off their bronze!",
                        "C:What happens when they fall in the water?",
                        "~Tochin thinks about this. You can see him going through all the stories.",
                        "@pip|E:...The stories don't say.",
                        "N:I'll bet they don't.",
                        "?Tochin holds on to his shoulder plate with both paws.|\"I'll guard it for you.\"|\"Even a shark takes off his coat.\"",
                        "1>@pip|S:You have to hold it like a baby. And if anyone comes, you say, \"Halt.\"",
                        "2>@pip|U:Is that true? Do you? ...He DOES. It's on that bush.",
                        "~The bronze comes off, one piece at a time. It takes a while. Underneath it all there isn't very much of him.",
                        "N:Now lie back. I've got you. There's nothing to do. That's the hard part.",
                        "@pip|S:What if I sink?",
                        "S:Then I'll come and get you. It's the only thing I'm any good at.",
                        "~Tochin lies back. He's as stiff as a plank. His ears stick straight up out of the water, like two reeds.",
                        "N:You're thinking about it. Think about something else. What's the best kite you ever had?",
                        "@pip|H:Sir Flaps! He's an eagle! He's lopsided, but he's very brave, and one time he got stuck on a torch, and we had to...",
                        "~He goes on for some time. Xook takes away one hand, and then the other. He puts a finger to his lips.",
                        "@pip|H:...and THEN he went higher than the temple! ...Xook? Where are your hands?",
                        "H:Here.",
                        "~He waves them both. Tochin looks at the hands. He looks at the sky. He looks down at the water, and remembers that he's in it.",
                        "~He sinks like a stone. Xook has him out again before the ripples get to the reeds.",
                        "@pip|H:I FLOATED! I was floating the whole time! I didn't even KNOW!",
                        "H:Longest first float I ever saw! You're a shark now. Sorry. It can't be undone.",
                        "@pip|S:Can you be a shark AND an eagle warrior?",
                        "N:I don't see who'd stop you.",
                        "~Tochin goes home along the causeway in his dripping tunic, telling everyone he meets. You're still holding the bronze.") },
                    new PairScene { title = "What did you raid?", place = "Palace Courtyard", day = true, lines = Sc("finn",
                        "~Afternoon in the Palace Courtyard. Tochin has lined up five smaller children and given each of them a stick. Xook is sitting on the edge of the fountain with his feet in it, which isn't allowed.",
                        "@pip|H:This is my friend Xook! He's a shark! He taught me to float! Ask him anything!",
                        "~A small girl puts up her hand. \"My brother says he's a Reef Raider. What's that?\"",
                        "~The grin stays on Xook's face. It just stops moving.",
                        "@pip|H:It's like a... it's a kind of... Xook, what is it?",
                        "E:It's just a name. It's what we were called. It was a long time ago.",
                        "@pip|C:What did you raid?",
                        "~The children wait. The fountain is very loud all of a sudden.",
                        "S:Canoes. Trade canoes, mostly. We came at night, and we took what was in them.",
                        "@pip|C:But the people gave it to you.",
                        "D:...No, little shark. They didn't.",
                        "~Tochin's ears go down. He doesn't seem to notice them doing it. His paw has gone to the pouch on his belt.",
                        "@pip|S:Raiders came to my house.",
                        "D:I know.",
                        "@pip|D:Did you know when you taught me to float?",
                        "D:Yes. I should have told you. You were so pleased about the kite.",
                        "?Nobody has moved. Xook is looking at the wet stones.|\"Tell him why you stopped, Xook.\"|\"You can be angry with him, Tochin.\"",
                        "1>S:I could. It's true, and it'd make me sound better. ...I don't think I get to sound better today. He asked what I did. That's what I did.",
                        "2>@pip|D:I don't want to be angry. I want him to have been something else.",
                        "~Tochin takes the sticks back from the children, one by one. He's very careful about it. He puts them in a neat heap.",
                        "@pip|S:The lesson's finished. Everybody go home, please.",
                        "~They go. He looks at Xook for one more moment, as if there might be something else to say. Then he walks away across the courtyard. He doesn't run. Tochin always runs.",
                        "D:I've been shouted at by captains. I've been bitten. ...That was worse. He said \"please\".",
                        "~He takes his feet out of the fountain. For the rest of the day he does everything he's supposed to do.",
                        "~That night the old net-mender's torch burns on the dock until morning. Nobody swims home to it.") },
                    new PairScene { title = "Under the nets", enterWho = "pip", enterLine = "The thunder comes again, much nearer.", place = "The Fishers' Dock", night = true, lines = Sc("finn",
                        "~Night on the Fishers' Dock. There's thunder a long way off, over the mountains. Xook stops at the end of the planks and holds out an arm to stop you, too.",
                        "~One of the heaps of nets is shaking. There are two ears sticking out of the top.",
                        "S:...Under the nets.",
                        "~He says it very quietly, and not to you. Then he sits down on the planks with his back to the heap, so that he's facing the lake.",
                        "N:Nice night. Nobody here but me and the Weaver. And some nets.",
                        "~The nets sniff.",
                        "N:I'll tell the nets a story, then. I've told the Weaver some of it. I've never told anyone the end.",
                        "S:There was a canoe. Just a family. I was meant to look under the nets, in case there was anything good. So I lifted one up. And there was a boy under it, about as big as you. As big as these nets, I mean.",
                        "~The thunder rolls round the lake. The heap goes very still.",
                        "@pip|S:...What did you do?",
                        "S:I put it back. I tucked in the edge, so that his foot didn't show. I told the captain, \"It's only fish.\" Then I went over the side, and I swam until I couldn't hear them any more.",
                        "@pip|S:Did he get home?",
                        "D:I don't know. I think about it every night. I couldn't stay to see.",
                        "~It's a long time before the nets say anything.",
                        "@pip|D:I was in a ditch. Nobody put anything over me. But nobody looked, either. ...Maybe somebody did look. Maybe he said it was only grass.",
                        "?Xook's shoulders have started to shake. He still hasn't turned round.|\"I think the boy got home.\"|Sit down beside him.",
                        "1>@pip|S:I think so, too. I got home. It was just a different one.",
                        "2>~You sit down. A moment later there's a scuffling noise, and somebody small sits down on his other side with a net on his head.",
                        "~The thunder comes again, much nearer. Tochin takes hold of the nearest thing, which is Xook's arm.",
                        "@pip|E:I'm not scared. I'm holding on so that YOU don't fall in.",
                        "N:Thanks. I might have.",
                        "~Tochin digs in his pouch. He takes out a folded piece of bark paper, soft at the edges, covered with small painted pictures. Each one has a row of ticks.",
                        "@pip|S:It's my list. It's everybody. I check that they've all come back, and then I can go to sleep. You weren't home. You haven't been home for four days. I had to stay UP.",
                        "~He holds it out. Near the bottom is a grey fish with a great many teeth. It has been there for a long time. The last four squares are empty.",
                        "U:I'm on it? ...How long have I been on it?",
                        "@pip|N:Since you came. I didn't take you off. I was only cross.",
                        "~Xook looks at the little fish for so long that you wonder if he's heard.",
                        "D:Nobody ever counted me before. ...When I went over the side, they didn't even shout.",
                        "@pip|H:I'd have shouted. I'm really loud.",
                        "~He licks the end of his paint stick, and very carefully, with his tongue out, he makes a tick.",
                        "@pip|H:There. You're home. Now I can go to bed.",
                        "~He's asleep before he's finished saying it. Xook carries him all the way back through the rain, on his shoulders, with the net still on.") },
                },
                banter = new[]
                {
                    new[] { "pip", "Do sharks have bedtimes?", "Only the good ones." },
                    new[] { "finn", "How many teeth have you got?", "Enough. Two are on their way." },
                    new[] { "pip", "I floated in the bath! All by myself!", "The bath never stood a chance." },
                    new[] { "finn", "What's that in your pouch?", "Lunch. It might be yesterday's." },
                    new[] { "pip", "You were late last night. I saw.", "I know. Did I get my tick?" },
                },
            };
            xookTochin.banterAfter[4] = 3;   // only after the third scene
            var tochinMazatl = new PairSet
            {
                a = "pip", b = "rowan",    // no lock: both are there from the start
                scenes = new[]
                {
                    new PairScene { title = "A very serious wound", place = "Renzo's Clinic", day = true, lines = Sc("pip",
                        "~Late morning at Renzo's Clinic. Tochin marches in with one paw held behind his back, and stands to attention.",
                        "S:I'm fine. I'm only visiting.",
                        "@rowan|N:Hello, Tochin. What have you got behind you?",
                        "E:Nothing. A paw. It's my own.",
                        "@rowan|N:May I see it?",
                        "S:It's only a small wound. Eagle warriors don't even notice them. I noticed it a bit.",
                        "~He brings out the paw. There's a splinter in it, about as long as an eyelash.",
                        "@rowan|S:Goodness. What did this?",
                        "N:A broom. We were fighting. I won.",
                        "~Mazātl doesn't smile. It seems to be quite an effort. He fetches a bowl, a cloth, a needle of bone and a small stool, and sets them all out as if for a general.",
                        "?Tochin's ears are trembling. He's looking at the needle.|\"What do eagle warriors do now?\"|\"I think Mazātl needs a helper.\"",
                        "1>S:They look at the wall and think about glory. ...I'll look at the wall.",
                        "2>@rowan|H:I do. I need somebody brave to hold the bowl. With the other paw. You have to watch the water, and tell me if it moves.",
                        "@rowan|N:Tell me about the broom. Was it a big one?",
                        "H:It was HUGE. It came at me out of the corner, and I said, \"Halt,\" and it didn't halt, so I got my sword, and...",
                        "@rowan|H:There. It's out.",
                        "U:What? When?",
                        "@rowan|N:At \"halt\".",
                        "~He holds up the splinter. Tochin looks at it from very close, and then at his paw. He seems a little let down.",
                        "C:Will I have a scar?",
                        "@rowan|C:...I don't think so. I'm sorry.",
                        "D:Not even a small one?",
                        "~Mazātl considers this. Then he reaches for the bandages. He starts with one finger. He does the paw, and the wrist, and the elbow. He uses the whole roll, and ties it off at the shoulder in an enormous bow.",
                        "@rowan|S:You must rest it until supper. If anybody asks, you may say that it was very serious.",
                        "H:It's PERFECT. Can you do the other one?",
                        "@rowan|N:The other one isn't hurt.",
                        "H:Not YET!",
                        "~He salutes with the bandaged arm, hits himself on the nose with it, and marches out. A moment later you hear him telling the whole market.",
                        "@rowan|E:That was a whole roll. Renzo's going to ask me about it.",
                        "~He picks up the splinter and puts it in a little dish on the shelf. There are nine others in it, each with a name.") },
                    new PairScene { title = "Weeds", place = "Mazātl's Herb Garden", day = true, lines = Sc("pip",
                        "~Afternoon in Mazātl's Herb Garden. Tochin is waiting for you at the gate, covered in mud from his ears to his feet. He's never looked prouder.",
                        "H:Don't tell him! It's a surprise! He's been at the clinic for three days, and he's so tired, so I DEFENDED it!",
                        "~Behind him, the garden is very neat. It's neater than it has ever been. There's a ditch round it, and a wall of mud, and a flag.",
                        "H:There were weeds EVERYWHERE. Little green ones, all in rows! I got every single one! I was at it since dawn!",
                        "~By the gate there's a heap of tiny seedlings, already going limp. Beside it there's another heap, of small wooden name tags.",
                        "~Mazātl has come up the path behind you. He's still got his satchel on his shoulder. He looks at the heap.",
                        "@rowan|D:Those weren't...",
                        "H:SURPRISE!",
                        "@rowan|A:Those weren't WEEDS! Those were EVERYBODY!",
                        "~It's the first time you've ever heard him shout. It looks as if it's the first time he has, too. A bird leaves the wall.",
                        "@rowan|A:I planted one for every one of you! I sat up with them when it was cold! They were ALIVE, Tochin! Why didn't you ASK?",
                        "~Tochin's mouth opens and shuts. He looks at the heap, and at his own muddy paws, and puts them behind his back.",
                        "D:I was defending it.",
                        "@rowan|D:You were the only thing it needed defending from!",
                        "~He hears himself, and puts his hand over his mouth. But it's been said.",
                        "?Tochin's chin has started to wobble. Mazātl can't look at him.|\"Can any of them be saved?\"|\"He did it for you, Mazātl.\"",
                        "1>@rowan|S:I don't... let me see. The roots. Some of them still have their roots. If they go in now. If they go in NOW.",
                        "2>@rowan|D:I know. I know he did. That's why I don't know where to put it. ...Wait. Those ones have still got their roots.",
                        "~He drops to his knees in the mud. Then he looks up.",
                        "@rowan|S:I've only got two hands. I need somebody to make the holes. Two fingers. Not too deep.",
                        "D:I'm not allowed. I kill things.",
                        "@rowan|S:You dug for a whole day without stopping. I need somebody who does that. Please.",
                        "~They work until the light goes. Tochin makes the holes and doesn't say a word. It must be a record. When the last seedling is in, he picks up the name tags, one in each paw, and stops.",
                        "U:Which one's which?",
                        "~Mazātl looks at the rows. He looks at them for a long time. Something is happening at the corners of his mouth.",
                        "@rowan|N:I've no idea.",
                        "S:So that one might be Bram.",
                        "@rowan|H:That one might be ANYBODY. ...Bram might be a squash.",
                        "~It starts as a snort. Then they're both sitting in the mud, holding on to each other, laughing until they can't breathe.",
                        "@rowan|S:I'm sorry I shouted.",
                        "S:I'm sorry I pulled up everybody.",
                        "~The ditch stays. It turns out that the garden needed a ditch.") },
                    new PairScene { title = "One, two, three, four", place = "Palace Garden", night = true, lines = Sc("pip",
                        "~Night in the Palace Garden. The wind has got up, and there's a wall of black cloud over the lake. Mazātl is running along the rows, putting baskets over the seedlings.",
                        "@rowan|S:There's hail in it. I can smell it. There are thirty of them, and I've only done eleven!",
                        "~The first thunder comes. Under the stone bench, somebody squeaks.",
                        "D:I came to help. I got as far as the bench.",
                        "~Mazātl puts down his baskets. He gets under the bench as well, though there isn't really room for his antlers.",
                        "@rowan|N:Do you know what I do, when I'm frightened? I count.",
                        "C:Does it make it stop?",
                        "@rowan|S:No. But it gives you something to hold. Wait for the flash. ...Now. One. Two. Three. Four.",
                        "~The thunder rolls over.",
                        "@rowan|N:Four. That's how far away it is. Now we'll see if it's coming or going.",
                        "~The sky goes white. Tochin's lips are moving. One. Two. Three. Four. Five. Six.",
                        "U:SIX! It's going the other way! It's RUNNING AWAY!",
                        "@rowan|H:It must have heard that you were here.",
                        "~Tochin comes out from under the bench like a turkey through an open gate. He grabs a basket in each paw. For a while there's only wind, and running feet, and a small voice shouting numbers at the sky.",
                        "~Then there's a crack, much too close, and across the water a tall dead tree is burning.",
                        "~Mazātl stops where he is, with a basket in his arms. The light moves on his face. He doesn't seem to be breathing.",
                        "C:Mazātl? There are four left. ...Mazātl?",
                        "?Tochin looks at the fire, and at his friend, and then at you.|\"Stand where he can see you.\"|\"What did he do when you were scared?\"",
                        "1>~Tochin goes and stands in front of him, between him and the fire. He isn't nearly tall enough. He gets up on a basket.",
                        "2>S:He came under the bench. ...There isn't a bench for this. I'll have to be one.",
                        "S:Look at me. Don't look at that. It's got to get over the whole lake, and then it's got to get past ME.",
                        "@rowan|D:I can't... Tochin, I can't move my feet.",
                        "S:That's all right. You don't have to. I'll do the last four, and you count them. Out loud. You're the one who's good at it.",
                        "~He runs. Behind him there's a very small voice.",
                        "@rowan|D:...One.",
                        "@rowan|S:Two.",
                        "@rowan|S:Three.",
                        "~The hail comes down all at once, and the rain after it, so hard that it bounces. Across the water the fire hisses, and shrinks, and goes out.",
                        "@rowan|H:FOUR!",
                        "~They get back under the bench, which was not made for three. Everyone is soaked. Hail rattles on thirty baskets.",
                        "N:You don't have to tell me why. About fires.",
                        "@rowan|S:I will, one day. ...Not tonight.",
                        "N:I don't tell people about thunder, either.",
                        "~He leans his wet head against Mazātl's shoulder, and yawns so widely that you can see all of his teeth.",
                        "H:We're quite brave, aren't we? If you put us together.",
                        "~In the morning all thirty are standing. There's one that nobody remembers planting. Tochin says it's Bram.") },
                },
                banter = new[]
                {
                    new[] { "pip", "I've hurt my elbow. It's very serious.", "That's your knee, Tochin." },
                    new[] { "rowan", "Did you water the beans?", "I guarded them. Is that the same?" },
                    new[] { "pip", "What do the flowers say about me?", "They say you're loud. They like it." },
                    new[] { "rowan", "You've got a frog in your pocket.", "He's off duty." },
                    new[] { "pip", "I counted it last night. It got to nine!", "Then it was nearly home." },
                },
            };
            tochinMazatl.banterAfter[4] = 3;   // only after the third scene
            // ---------- pairs with talk only, no scenes (approved by Kyle, 1 Jan 2027): overheard where they meet on the city map, or by the fire ----------
            var all = new List<PairSet> { kusiTavi, kanekHildergrant, tezcaTlachi, xookTochin, tochinMazatl };
            Talk(all, "garrick", "jasper",
                new[] { "jasper", "Letter for you. Good news, mostly.", "You read it, then." },
                new[] { "garrick", "Hands off the blade. It's hot.", "I know that now." },
                new[] { "jasper", "What's the heaviest thing you've ever made?", "Your bill." },
                new[] { "garrick", "You've got soot round your eyes.", "That's just my face." },
                new[] { "jasper", "Can you make me a key?", "Whose door?" });
            Talk(all, "ollin", "renzo",
                new[] { "ollin", "I need forty tortillas by noon.", "I made fifty. I know you." },
                new[] { "renzo", "Have you eaten, lad?", "I fed everyone else first." },
                new[] { "ollin", "Tezca was here, wasn't he?", "So was the honey. Both gone." },
                new[] { "renzo", "Sit down a moment.", "I am sitting. On the inside." },
                new[] { "ollin", "I counted these beans twice.", "So did I. We're both right." });
            Talk(all, "lumen", "noct",
                new[] { "lumen", "Does it have to be so sad?", "It's a wedding. So, yes." },
                new[] { "noct", "Your song has forty verses.", "Forty-one. I had an idea on the stairs." },
                new[] { "lumen", "Smile! It's a duet!", "I am smiling. This is it." },
                new[] { "noct", "You came in early.", "You came in gloomy." },
                new[] { "lumen", "Clap along, everyone!", "Please don't." });
            Talk(all, "brannoc", "griff",
                new[] { "griff", "Heh! You're blocking the sun again.", "You are welcome. It is hot." },
                new[] { "brannoc", "Your stew has too much chilli.", "You had four bowls!" },
                new[] { "griff", "Ever laughed so hard you fell over?", "Once. We had to rebuild the wall." },
                new[] { "brannoc", "A guest should knock.", "I did! The door fell in." },
                new[] { "griff", "What's in the jar?", "Water from home. Put it down slowly." });
            Talk(all, "elden", "ishan",
                new[] { "ishan", "That star wasn't there yesterday.", "That's a lamp, my boy." },
                new[] { "elden", "I have a chart of the whole sky.", "So have I. Mine's got a hole in it. I call it north." },
                new[] { "ishan", "Which way is the school?", "You're in it." },
                new[] { "elden", "I slept through an eclipse once.", "I slept through a coastline." },
                new[] { "ishan", "What's an owl's favourite hour?", "The one with no questions in it." });
            Talk(all, "bram", "ari",
                new[] { "bram", "Arm wrestle?", "Again? We've run out of tables!" },
                new[] { "ari", "You'd make a fine anchor!", "Thanks! ...Hang on." },
                new[] { "bram", "I can hold my breath for an hour.", "Ha! I can talk for two!" },
                new[] { "ari", "Who's hungry?", "That's not a question. That's my name." },
                new[] { "bram", "We broke the bench.", "The bench was weak. The crew is strong!" });
            Talk(all, "lanu", "vesper",
                new[] { "vesper", "You heard me coming.", "I smelled you. You had fish." },
                new[] { "lanu", "That's my shadow.", "There's room." },
                new[] { "vesper", "Quiet night.", "It was." },
                new[] { "lanu", "You sleep on roofs.", "You live in a tree." },
                new[] { "vesper", "Do you ever smile?", "Fifty teeth. You don't want that." });
            Talk(all, "corin", "thane",
                new[] { "corin", "When did you last sleep?", "When did you?" },
                new[] { "thane", "It's only a splinter.", "It's a branch." },
                new[] { "corin", "Drink this. It's bitter.", "So is bark. I like bark." },
                new[] { "thane", "My knees say rain.", "Your knees said that yesterday." },
                new[] { "corin", "Sit still for one minute.", "I once sat still for a winter." });
            Talk(all, "kael", "xico",
                new[] { "xico", "One cut, you say. I counted three.", "The first was enough." },
                new[] { "kael", "Your guard is low.", "It's an invitation." },
                new[] { "xico", "Do you ever talk in a fight?", "Hm." },
                new[] { "kael", "Again.", "That's the nicest thing you've said all day." },
                new[] { "xico", "You fold your cloak before you fight?", "I only have the one." });
            Talk(all, "cuica", "caelum",
                new[] { "caelum", "You dance like fire.", "Fire dances like me." },
                new[] { "cuica", "Is that violet?", "It's evening. I merely wear it." },
                new[] { "caelum", "Shall I lead?", "You may try." },
                new[] { "cuica", "They're all staring at me.", "Naturally. I'm standing next to you." },
                new[] { "caelum", "In Vienna we waltz in circles.", "Here we do it on hot coals." });
            Talk(all, "toma", "nilo",
                new[] { "toma", "I made you a yellow one.", "That's eleven yellows. I love it." },
                new[] { "toma", "Mind the ladder!", "What ladder?" },
                new[] { "nilo", "Hold the light higher.", "This is as high as I go." },
                new[] { "toma", "Cacao? I made too much.", "Is it for drinking or painting?" },
                new[] { "nilo", "I painted your lantern on the wall.", "It's so good I tried to light it." });
            Talk(all, "reyn", "kemmet",
                new[] { "kemmet", "You are very quiet.", "You're quieter." },
                new[] { "reyn", "Third watch is mine.", "I shall keep it company." },
                new[] { "kemmet", "Do you ever sleep?", "Do you?" },
                new[] { "reyn", "You don't leave tracks.", "I was never in a hurry." },
                new[] { "kemmet", "A lovely evening. Nothing has happened.", "Don't say that out loud." });
            Talk(all, "ozric", "kesh",
                new[] { "kesh", "Is that poison?", "It's lunch." },
                new[] { "ozric", "Your darts need a better brew.", "Finally. Somebody with manners." },
                new[] { "kesh", "Did you just curse me?", "Only slightly." },
                new[] { "ozric", "Desert snakes. Good company?", "Terrible listeners." },
                new[] { "kesh", "What's in the pot?", "Don't wake it." });
            Talk(all, "breno", "pizo",
                new[] { "pizo", "That's my fish.", "Was it? Funny." },
                new[] { "breno", "Heads or tails?", "Where's my bean?" },
                new[] { "pizo", "I buried something here.", "Not any more." },
                new[] { "breno", "We'd make good partners.", "Hold on. I'm counting my spears." },
                new[] { "pizo", "Five for you, five for me.", "There were twelve." });
            Talk(all, "lin", "aurelian",
                new[] { "aurelian", "Would you guard my crown?", "From you? You've dropped it twice." },
                new[] { "lin", "Walk slower.", "I thought this was slower." },
                new[] { "aurelian", "The sea says hello.", "Tell her the rain says hello back." },
                new[] { "lin", "You don't have to thank me every time.", "Thank you for saying so." },
                new[] { "aurelian", "Is that hat heavy?", "Lighter than yours." });
            Talk(all, "tzayul", "lucien",
                new[] { "tzayul", "Hear ye! Sir Lucien approaches!", "I have been here an hour." },
                new[] { "lucien", "A splendid proclamation.", "I only said good evening." },
                new[] { "tzayul", "How do you bow like that?", "Slowly. And mean it." },
                new[] { "lucien", "After you, good herald.", "After YOU! ...We'll be here all night." },
                new[] { "tzayul", "Do knights get announced?", "Seldom this loudly." });
            Talk(all, "tezca", "ollin",
                new[] { "ollin", "Where are your sandals?", "On the roof. It's a long story." },
                new[] { "tezca", "I'm not hungry.", "I'll get the big bowl." },
                new[] { "ollin", "Did you jump off something?", "Only something little." },
                new[] { "tezca", "How do you always know when I'm fibbing?", "Your ears go flat." },
                new[] { "ollin", "Your speech is in an hour.", "I've got the first word!" });
            Talk(all, "elden", "pip",
                new[] { "pip", "What's the biggest number?", "Yours, plus one." },
                new[] { "elden", "Were you asleep in my lesson?", "I was guarding it with my eyes shut." },
                new[] { "pip", "Can owls turn all the way round?", "Far enough to see who's whispering." },
                new[] { "elden", "Who drew a beetle in this book?", "It walked in." },
                new[] { "pip", "Are you a hundred?", "Only on school days." });
            Talk(all, "garrick", "bram",
                new[] { "bram", "My gauntlet's bent.", "Again? What did you hit?" },
                new[] { "garrick", "I made it twice as thick.", "I'll hit it twice as hard!" },
                new[] { "bram", "Can I swing the hammer?", "Once. Outside." },
                new[] { "garrick", "That anvil's not for lifting.", "Nobody told the anvil." },
                new[] { "bram", "Ever fight in the Pit?", "I make what you hide behind." });
            Talk(all, "rowan", "renzo",
                new[] { "renzo", "Chilli, maize, and a bit of that.", "That's a flower. ...Actually, yes." },
                new[] { "rowan", "Is this for the pot or the clinic?", "Yes." },
                new[] { "renzo", "Your beans came up lovely.", "I sang to them." },
                new[] { "rowan", "Do you ever close the stall?", "When everybody's full." },
                new[] { "renzo", "There's a leaf in your antler.", "It's growing there." });
            Talk(all, "tezca", "cuica",
                new[] { "cuica", "Left foot. Your other left.", "I've only got the two!" },
                new[] { "tezca", "Was that better?", "It was braver." },
                new[] { "cuica", "You ran from my last lesson.", "I ran in time to the drum." },
                new[] { "tezca", "How do you not fall over?", "I wouldn't dare. People are watching." },
                new[] { "cuica", "Again, from the top.", "The top of the steps?" });
            Talk(all, "corin", "bram",
                new[] { "corin", "What was it this time?", "A wall. You should see the wall." },
                new[] { "bram", "It doesn't hurt.", "Then stop holding my sleeve." },
                new[] { "corin", "No fighting for three days.", "What if it's a small fight?" },
                new[] { "bram", "You're scarier than the Pit.", "Good. Sit." },
                new[] { "corin", "I keep this stool just for you.", "Aw. It's got my dent in it!" });
            Talk(all, "jasper", "tavi",
                new[] { "tavi", "I know a shorter way.", "Does it go through a wall?" },
                new[] { "jasper", "Race you to the palace?", "I've already been. Twice." },
                new[] { "tavi", "Do you ever forget a message?", "No. I read them." },
                new[] { "jasper", "Swap you two letters for a scroll.", "That's how the last one got to the turkeys." },
                new[] { "tavi", "What if it's bad news?", "Knock, smile, run." });
            Talk(all, "marrek", "breno",
                new[] { "marrek", "What's in the crate?", "What crate?" },
                new[] { "breno", "Half now, half later.", "Whose half?" },
                new[] { "marrek", "I've gone honest.", "Since when?" },
                new[] { "breno", "Nice boat. Yours?", "It is tonight." },
                new[] { "marrek", "Count it again.", "It gets smaller when I do." });
            Talk(all, "kemmet", "pip",
                new[] { "pip", "Are you a scary judge?", "Only to people who ask politely." },
                new[] { "kemmet", "What is that on your head?", "A helmet. It's also a bowl." },
                new[] { "pip", "How old are you?", "I stopped counting at the first thousand." },
                new[] { "kemmet", "Your pockets are very heavy.", "It's just beetles. They're light inside." },
                new[] { "pip", "Want to play?", "I don't know how. ...Yes." });
            return all;
        }

        /// <summary>A pair who only talk: who speaks first, his line, and the other's answer.</summary>
        static void Talk(List<PairSet> to, string a, string b, params string[][] banter)
        {
            to.Add(new PairSet { a = a, b = b, scenes = new PairScene[0], banter = banter });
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
        /// <summary>Those with scenes of their own as well.</summary>
        public static List<string[]> ScenePairs() { return Pairs.FindAll(p => p.scenes.Length > 0).ConvertAll(p => new[] { p.a, p.b }); }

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
                    var o = new PairOption { partner = other.id, enterWho = s.enterWho, enterLine = s.enterLine, number = n, outing = PairKey(p, n), name = s.title, place = s.place, why = why, seen = PairSeen(p, n),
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

        /// <summary>A written exchange for two heroes by the hearth, or null when none is written. In Act 2 it's the camp's own (Camp.Banter).</summary>
        public static List<HearthDay.Said> PairBanter(CharacterData x, CharacterData y, int roll)
        {
            if (x == null || y == null) return null;
            if (Hearth.Act2)
            {
                var cb = Camp.Banter(x.id, y.id, roll);
                if (cb == null) return null;
                var one = Game.Card(x.id) == cb[0] ? x : y;
                return new List<HearthDay.Said> { new HearthDay.Said { who = one, line = cb[1] }, new HearthDay.Said { who = one == x ? y : x, line = cb[2] } };
            }
            var p = PairOf(x.id, y.id);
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
