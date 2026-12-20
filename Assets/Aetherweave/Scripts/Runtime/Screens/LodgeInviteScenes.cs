using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// The invitation scenes. DRAFTS until the owner has gone over each hero's scenes with Claude and approved them:
    /// only heroes listed in Approved can be invited (batch 1: Tezca, Toma, Kael, drafted 19 Dec 2026, under review).
    /// Each line: "~" narration, else a mood letter and a colon, then his words:
    /// H happy, N neutral, E embarrassed, S serious, U surprised, A angry, C confused.
    /// </summary>
    public partial class LodgeCityScreen
    {
        static HangLine[] Sc(string who, params string[] lines)
        {
            var list = new HangLine[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                var l = lines[i];
                if (l.StartsWith("~")) { list[i] = new HangLine("", Emotion.Neutral, l.Substring(1).Trim()); continue; }
                Emotion m = Emotion.Neutral;
                switch (l[0])
                {
                    case 'H': m = Emotion.Happy; break;
                    case 'E': m = Emotion.Embarrassed; break;
                    case 'S': m = Emotion.Serious; break;
                    case 'U': m = Emotion.Surprised; break;
                    case 'A': m = Emotion.Angry; break;
                    case 'C': m = Emotion.Confused; break;
                }
                list[i] = new HangLine(who, m, l.Substring(2).Trim());
            }
            return list;
        }

        static Dictionary<string, Dictionary<string, HangLine[]>> BuildInviteScenes()
        {
            var d = new Dictionary<string, Dictionary<string, HangLine[]>>();

            d["tezca"] = new Dictionary<string, HangLine[]>
            {
                { "tavern", Sc("tezca",
                    "~Griff sets down two bowls of stew and a basket of warm flatbread.",
                    "H:Weaver, this smells AMAZING. I'm not waiting. I'm sorry. I'm not.",
                    "~He burns his tongue on the first bite and keeps going anyway.",
                    "E:Hot. Hot hot hot. Worth it.",
                    "H:Guardians aren't supposed to eat in taverns, you know. We're supposed to eat standing up, watching the horizon.",
                    "N:...I made that rule up. Nobody told me it. I just thought it sounded serious.",
                    "~He tears the last flatbread in half and pushes the bigger piece across the table.",
                    "H:You take that one. You do all the hard thinking. Thinking makes you hungry.",
                    "H:Same time tomorrow? Griff says if I come every day he'll name a stew after me.",
                    "E:He didn't say that. But he might!") },
                { "canoe", Sc("tezca",
                    "~The canoe slides out past the market pier. The city shrinks behind you to a ring of white walls.",
                    "U:Whoa. The temple looks so small from out here. Like I could pick it up.",
                    "H:Let me paddle! I'm a great paddler. I'm great at everything with arms.",
                    "~He paddles hard. The canoe turns in a slow, complete circle.",
                    "E:...The lake is crooked today.",
                    "~You reach the chinampa fields. Marigolds run in rows to the water's edge.",
                    "H:The farmers grow flowers for the temple steps. Every petal I sweep up, somebody grew out here.",
                    "N:I never thought about that before. That's a lot of people looking after one staircase.",
                    "H:I'm going to say thank you to all of them. One at a time. It might take a while.",
                    "H:You'll come with me, right? You can hold the flowers. I'll do the talking.") },
                { "ball", Sc("tezca",
                    "~The court is empty in the afternoon sun. Tezca bounces the rubber ball off his knee, then his elbow, then his head.",
                    "H:Rule one: no hands. Rule two: hips are allowed. Rule three: I win.",
                    "H:Okay, rule three is more of a hope.",
                    "~He sends the ball up the sloped wall. It rolls back down and bonks him on the ear.",
                    "U:That's \u2014 fine. That was on purpose. Ears are allowed.",
                    "~On the next try the ball arcs up and clacks against the stone ring, so close.",
                    "A:The ring MOVED. I saw it.",
                    "H:Your turn! Don't worry about getting it through. Nobody ever does. Well. Elden did, once. He won't stop telling people.",
                    "~You throw. It misses by a mile. Tezca laughs so hard he has to sit down on the bench.",
                    "H:Perfect. Now we're even. Best of a hundred?") },
                { "stars", Sc("tezca",
                    "~The lookout is cool and quiet. Below, the causeway torches run in two lines toward the temple.",
                    "N:I'm usually asleep by now. The sun and I have a deal. Early to bed, early up.",
                    "U:But look at that. There are so many. Were there always this many?",
                    "~He leans on the parapet, tail swaying slowly.",
                    "H:Ishan says every star has a name. I asked him the name of that one. He said it was the dog. I don't see a dog.",
                    "H:I see a bowl of stew. With a spoon in it.",
                    "N:...Weaver, do you ever feel too small for the things you're supposed to protect?",
                    "S:I do, sometimes. Then I remember I don't have to hold the whole sky. Just my bit of it.",
                    "~A long silence. A cricket somewhere below.",
                    "H:My bit of it has you in it, so. That's a good bit.",
                    "E:Don't tell anyone I said that. Guardians don't say soft things.") },
                { "bath", Sc("tezca",
                    "~Steam drifts off the warm pool. Tezca is already in up to his chin before you've set down your towel.",
                    "H:Weaver! It's perfect! It's like sitting inside a sunrise!",
                    "~He sinks until only his ears and nose are above the water, then blows bubbles.",
                    "H:My claws are going soft. This is a disaster for guardianship. I don't care.",
                    "N:Bartholomew comes here every morning before the rest of us wake up. I followed him once to see what was so important.",
                    "U:He was singing. Really badly. To nobody.",
                    "H:I didn't tell anyone. Except you. Just now. Oops.",
                    "~He floats on his back, staring at the beams of the ceiling.",
                    "N:Training makes your muscles tight. Watching makes your shoulders tight. Worrying makes everything tight.",
                    "H:Water fixes all three. That's my wisdom for today. You can write it down.",
                    "E:I'm going to stay in until I'm a raisin. You don't have to wait for me. But you can.") },
                { "room", Sc("tezca",
                    "~Tezca stops in the doorway and looks around your room like it's the inside of a temple.",
                    "U:So this is where you sleep. It's very... tidy. Mine has claw marks on the bedpost.",
                    "~He spots the window and climbs straight onto the sill, nose to the glass.",
                    "U:You can see my temple from here! The whole top of it!",
                    "H:So when I'm up there on watch, you could look out and see me. I'll wave every morning. You don't even have to wave back.",
                    "~He sits on the end of the bed, swinging his feet.",
                    "N:When you first came here, I thought you'd leave. Everyone important leaves eventually. That's how stories go.",
                    "S:But you stayed. And you keep coming back to listen to us. Even me, when I talk too much.",
                    "N:I don't really know how to say thank you for that. So I made something.",
                    "~He presses a small, clumsily carved wooden sun into your hand. One ray is shorter than the others.",
                    "E:I ran out of wood. It's still a sun. Mostly.",
                    "H:Put it by the window. Then every morning, you'll know I'm keeping watch.") },
            };

            d["toma"] = new Dictionary<string, HangLine[]>
            {
                { "tavern", Sc("toma",
                    "~Toma arrives with a lantern under one arm and a cloth bundle under the other.",
                    "H:I brought dumplings. I know it's a tavern. I know they have food. I panicked.",
                    "~Griff looks at the dumplings, then at Toma, then quietly brings a third plate.",
                    "H:See? Griff understands. Food is better when there's too much of it.",
                    "N:My grandmother used to say a full table is a kind of lantern. People find their way to it in the dark.",
                    "~He sets his little paper lantern in the middle of the table. It glows warm against the bowls.",
                    "H:There. Now it's a proper meal.",
                    "E:Try the round ones first. The square ones were an experiment. The experiment had... lessons.",
                    "~The square ones are, honestly, very good.",
                    "U:Really? You're not just saying that? I'm making a hundred more.") },
                { "canoe", Sc("toma",
                    "~Toma sits in the front of the canoe with a lantern on a pole, like a tiny lighthouse.",
                    "H:I always wanted to do this. Light the way across the water. Very official.",
                    "E:It's the middle of the day. I know. It's the thought that counts.",
                    "~Fish rise to look at the lantern's reflection, then dart away.",
                    "H:Oh! Hello! Sorry, we're just passing through!",
                    "~The chinampa fields come into view, long green rows striped with marigolds.",
                    "N:The farmers out here leave a lantern by the water every night. So the canoes coming home don't miss the landing.",
                    "H:I make them. They don't know it's me. I leave them on the dock with a note that says \"from a friend.\"",
                    "E:You won't tell them? It's nicer when it's a mystery.",
                    "H:Come on. Let's go see if last week's lantern is still lit.") },
                { "ball", Sc("toma",
                    "~Toma holds the heavy rubber ball in both arms like it might hatch.",
                    "U:You hit this with your HIPS? On purpose?",
                    "N:Okay. Okay. Tanuki are very bouncy. I can do this.",
                    "~He bumps the ball. It travels about a hand's length and stops.",
                    "E:...That counts as a pass, right?",
                    "~You send it back. He dives for it, misses, and rolls three times across the court.",
                    "H:I meant to do that! It's a tanuki technique! The Rolling Leaf!",
                    "H:Let's change the rules. If anyone laughs, they get a point.",
                    "~Within a few minutes the score is impossible to keep track of.",
                    "H:I think we both win. That's my favourite kind of game.") },
                { "stars", Sc("toma",
                    "~Toma sets a lantern on the parapet, then thinks better of it and blows it out.",
                    "N:Stars don't like competition. Best to let them have the sky tonight.",
                    "~Without the lantern, the sky blooms. The lake below holds every star twice.",
                    "U:Oh. Oh, look at that.",
                    "N:When I was small, I thought the stars were lanterns someone left out. Hundreds of them, for people who got lost really, really far away.",
                    "H:I still kind of think that. It's a nicer job than just being on fire.",
                    "~He hugs his knees and leans against your shoulder.",
                    "N:Weaver... I make lanterns so nobody gets lost. But I don't think anyone ever made one for me.",
                    "E:That sounded sad. I didn't mean it sad.",
                    "H:I think maybe you're my lantern. That's all I meant.") },
                { "bath", Sc("toma",
                    "~Toma tests the water with one toe, gasps, and then slides in with a happy sigh.",
                    "H:Oh, that's the good kind of warm. The kind that gets in your bones.",
                    "~His tail floats behind him like a striped cushion.",
                    "E:My tail does that. It's very buoyant. I can't help it.",
                    "H:I brought bath snacks. Don't look at me like that. Bath snacks are a real thing.",
                    "~He produces a small cloth parcel of honey biscuits, somehow still dry.",
                    "N:Paper and glue all week makes your paws ache. I come here on rest days and just float until I forget what day it is.",
                    "H:Last time I forgot for so long the bathkeeper put a towel over me. I think he thought I was asleep.",
                    "E:I was asleep.",
                    "H:Stay as long as you like. I'll keep the biscuits safe. Mostly.") },
                { "room", Sc("toma",
                    "~Toma steps in carefully, holding a lantern wrapped in coloured paper.",
                    "H:I made you something. I've been working on it for weeks. Don't peek yet.",
                    "~He looks around your room, ears twitching.",
                    "N:It's very quiet up here. Do you get lonely at night? With everyone down in the city?",
                    "S:I used to, before I came to Tonatitlan. A little house, lots of lanterns, nobody to show them to.",
                    "H:Now I have too many people to show them to. It's much better.",
                    "~He unwraps the lantern and sets it on your windowsill. Its paper is painted with tiny figures: every hero at the lodge, in a ring.",
                    "E:Everyone's on it. You're in the middle. I wasn't sure how to paint you, so I painted a light.",
                    "~He strikes a match. The ring of little figures glows on your walls.",
                    "H:Now you're never alone up here. We're all keeping you company.",
                    "E:It's okay if you cry. I did a bit when I finished it.") },
            };

            d["kael"] = new Dictionary<string, HangLine[]>
            {
                { "tavern", Sc("kael",
                    "~Kael takes the seat with his back to the wall and a clear view of the door. Habit.",
                    "N:Here.",
                    "~Griff brings two plates of grilled fish. Kael inspects his like it might challenge him.",
                    "N:Good char.",
                    "~He eats neatly and in silence. Across the room, Hildergrant waves a deck of cards at him. Kael does not look up.",
                    "S:No.",
                    "~A while later he slides his plate's last piece of fish onto yours without comment.",
                    "N:You train hard. Eat.",
                    "~When you stand to leave, he stays seated a moment longer.",
                    "N:...Again. Sometime.") },
                { "canoe", Sc("kael",
                    "~Kael takes the paddle without asking. His strokes are short, even, and exactly on time.",
                    "N:Sit. Balance.",
                    "~The city falls behind. Out on open water, his shoulders drop a fraction.",
                    "N:Quiet out here.",
                    "~He lifts the paddle and lets the canoe drift. Ripples spread and vanish.",
                    "S:Duels are like this. Still water. Then one ripple.",
                    "N:Most people make too many ripples.",
                    "~You reach the chinampa landing. He steadies the canoe against the dock with one hand and offers you the other.",
                    "N:Careful.",
                    "~He looks back across the lake at the white city for a long moment.",
                    "N:Good view. Worth the paddle.") },
                { "ball", Sc("kael",
                    "~Kael circles the court once, studying the slope of the walls and the height of the rings.",
                    "S:Angle. Speed. Spin.",
                    "~He bumps the ball off his hip. It climbs the wall in a clean arc and passes straight through the stone ring.",
                    "~He doesn't react at all.",
                    "N:Your turn.",
                    "~You try. It misses badly. He walks over and adjusts your stance with two fingers on your shoulder.",
                    "N:Lower. Turn from here. Not the arms.",
                    "~The next one doesn't go through, but it hits the ring with a satisfying crack.",
                    "H:Better.",
                    "~It might be the first time you've seen him almost smile.") },
                { "stars", Sc("kael",
                    "~Kael leans on the parapet with his arms crossed. The wind tugs at his coat.",
                    "N:Couldn't sleep?",
                    "~He doesn't wait for an answer. For a long time he just watches the lake.",
                    "N:Where I trained, we counted stars to stay awake on watch.",
                    "S:I always lost count. Started over. Every night.",
                    "~A shooting star crosses the sky. He follows it with his eyes, not his head.",
                    "N:Wish?",
                    "~You shrug. He nods, as if that's the right answer.",
                    "N:Me neither. Rather earn it.",
                    "~After a while, without turning, he says one more thing.",
                    "N:...Glad you came up.") },
                { "bath", Sc("kael",
                    "~Kael sits on the edge of the pool for a long time before getting in, as if the water needs to prove itself.",
                    "N:Warm.",
                    "~He lowers himself in up to the shoulders. Slowly, the line of his back unknots.",
                    "N:Old cut. Left shoulder. Aches when it's cold.",
                    "~It's more than he's ever told you about himself in one breath.",
                    "S:The one who gave it to me was faster. I was luckier.",
                    "N:I practise every day so I never need luck again.",
                    "~Steam rises between you. Somewhere outside, the canal laps at the quay.",
                    "N:This helps too. Don't tell Durgan.",
                    "N:He'd make it a contest.") },
                { "room", Sc("kael",
                    "~Kael stands just inside the door, as if he isn't sure he's allowed further.",
                    "N:You asked.",
                    "~He looks around once: the window, the shelves, the bed. His eyes stop on the window, where the causeway torches burn across the lake.",
                    "N:...Good view.",
                    "~He's quiet for a while. Then he unbuckles his rapier and lays it carefully across your desk.",
                    "S:Where I'm from, you don't put down your blade in someone else's house. Unless you trust them.",
                    "N:So.",
                    "~He sits on the windowsill with one knee up, the city lights behind him.",
                    "N:I'm bad at words. You know this.",
                    "N:But I'd stand in front of you. Any fight. Any day.",
                    "~He looks away, out the window, ears faintly red.",
                    "N:That's all. Don't make it a thing.") },
            };

            // only the heroes the owner has approved go into the game
            var approved = new HashSet<string>(ApprovedHeroes);
            foreach (var id in new List<string>(d.Keys)) if (!approved.Contains(id)) d.Remove(id);
            return d;
        }

        /// <summary>Heroes whose invitation scenes the owner has approved.</summary>
        /// (A plain list, not a static field read in an initializer: those run in no fixed order across files.)
        static string[] ApprovedHeroes { get { return new string[0]; } }
    }
}
