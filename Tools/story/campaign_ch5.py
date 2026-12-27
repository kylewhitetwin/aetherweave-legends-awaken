"""The new campaign, Chapter 5: Ek'chan (owner-approved script, 26 Dec 2026;
doc "Sunweaver Chapter V script", https://claude.ai/artifact/7AKKt9zN2jdwjLxLcKTtxy).

Adds Chapter 5's 18 stages (after Chapter 4, before the hidden trial stage), their scenes, their map places, the
Lakamtun Guard and the Elden boss. Run after campaign_ch4.py:

    python3 -I Tools/story/campaign_ch5.py

Script lines as in campaign_ch1.py. Running it again replaces Chapter 5 rather than adding it twice.
"""
import json, os, sys
import loans   # trial fighters: who the story puts in a fight, and who may be borrowed

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT

M, C, G, W = "mossling", "cinderbat", "gloommoth", "direwolf"
RJ, TB, SD, RW, DM = "reefjaw", "tidebreaker", "stormdrake", "rootwyrm", "duskmoss"
GM, HG, SS, NM = "gravemoth", "hollow_golem", "silk_sentinel", "nightmaw"
LG, EL = "lakamtun_guard", "boss_elden_star"

ENEMIES = [
    {"id": LG, "name": "Lakamtun Guard", "element": "tide", "hpMul": 1.55, "atkMul": 1.3, "defMul": 1.25, "speed": 102, "boss": False, "tier": 8,
     "trait": "Harden", "traitChance": 0.3, "traitPower": 0.12,
     "desc": "A white-lipped peccary spearman of Lakamtun in white cotton armour. Since the white-winged ships came, no stranger lands here.",
     "art": "direwolf", "tint": [0.72, 0.68, 0.66]},
    {"id": EL, "name": "Elden, Starbound", "element": "verdant", "hpMul": 7.2, "atkMul": 1.85, "defMul": 1.3, "speed": 112, "boss": True, "tier": 11,
     "hero": "elden", "trait": "Drain", "traitChance": 0.5, "traitPower": 0.35,
     "desc": "A teacher chained to a star calendar in another country. Between blows, he begs you to stop him."},
]

STAGES = []


def stage(sid, name, level, power, waves, place, intro=None, outro=None, boss=False):
    STAGES.append((sid, name, level, power, waves, place, intro, outro, boss))


def card(name, bg, text):
    return (name, bg, [("N", text)])


stage("5-1", "Elden's Desk", 32, 1.0, [], "home",
      ("Elden's Desk", "palace", [
          ("N", "Morning, the day after the homecoming. The palace archive: shelves of folded bark-paper books, a long desk buried in notes, and a cup of cacao gone cold. Elden's chair is pushed back, and Elden is not in it."),
          ("S", "tezca_prince", "confused", "Elden? He asked for us. He's never late for anything."),
          ("N", "A yellow gecko drops from the painted ceiling beams, light as a leaf, a brush in his tail."),
          ("S", "nilo", None, "He's not late. He's gone. Nilo, by the way. I paint the walls. He had me up there copying an old picture for him."),
          ("S", "rowan", "surprised", "Gone where?"),
          ("S", "nilo", "sad", "I don't know. Last night he was reading out loud, the way he does, arguing with the book. Then the whole room went white. When I could see again, his chair was empty."),
          ("N", "Tezca looks at the Weaver. They both know that light."),
          ("C", "tezca_prince", [("Someone summoned him.", "That's what I'm afraid of."),
                                 ("Could it be the Sunwheel?", "The wheel's under guard, and Itzel would know. Someone else did this.")]),
          ("N", "Running feet. A small mouse in a palace runner's sash skids round the shelves and stops dead at the sight of the empty chair."),
          ("S", "tavi", "surprised", "Prince Tezca! Itzel sent me to fetch... oh. He's not here. Good. I mean, not good. I mean, she wants you, now. She says the wheel moved in the night. Not ours. One far away, to the south."),
          ("N", "Mazātl has been reading the notes on the desk."),
          ("S", "rowan", "serious", "Tezca. It's his writing, and the ink's still fresh. \"When the Sunwheel was broken, one piece went south as a gift between kings, to the star-watchers of Ek'chan. Their city is Lakamtun. Their stone sits where they watch the sky.\""),
          ("S", "rowan", None, "And underneath, smaller: \"Ask the prince. He will want to go.\""),
          ("S", "tezca_prince", "serious", "He was right. Someone in Ek'chan turned their shard last night. And it took him."),
          ("S", "nilo", "happy", "Then we go and get him back. ...We. I said we. I'm coming. He still owes me for the ceiling."),
          ("S", "tavi", "happy", "And me! I'm the fastest at finding things. Ask anyone."),
          ("S", "tezca_prince", None, "Ek'chan is across the sea. Nobody runs there."),
          ("S", "tavi", "serious", "Then I'll find someone who rows."),
      ]))

stage("5-2", "Ari at the Oar", 32, 1.0, [], "home",
      ("Ari at the Oar", "dawn", [
          ("N", "Dawn, the eastern landing. A canoe as long as a house sits low in the water. Beside it stands a giant otter, an oar over one shoulder, singing a rowing song to nobody."),
          ("S", "tavi", "happy", "Found someone who rows. And your father says go, and Itzel says hurry."),
          ("S", "ari", "happy", "Ari Riverdrum, captain of the finest canoe this side of anywhere! The runner says you want Ek'chan. Good. I like Ek'chan. Their fruit is enormous."),
          ("S", "tezca_prince", None, "You know the way?"),
          ("S", "ari", None, "Down the rivers to the sea, south along the coast past the cliffs, then up the Lakamtun river until the pyramids come out of the trees. Five days if the wind likes us. More if it doesn't."),
          ("N", "He looks them over, counting."),
          ("S", "ari", "happy", "She takes six. I'm one. Pick your five, little prince."),
          ("S", "rowan", "happy", "Somebody has to patch everyone up."),
          ("N", "Tlachi has followed them down, armour on, pack already packed."),
          ("S", "hector", "serious", "That's four. I'm the fifth."),
          ("S", "tezca_prince", "sad", "Tlachi... not this time."),
          ("S", "hector", "angry", "I've walked every road you have."),
          ("S", "tezca_prince", "serious", "That's why. Maxixcatl is angry, and the envoy's lord knows my face. If anything comes to the city while I'm gone, I want you here."),
          ("N", "A long pause. Tlachi unbuckles the pack. Then he puts a hand on Tezca's shoulder."),
          ("S", "hector", None, "Bring the owl back. Bring yourself back."),
          ("C", "ari", [("How fast is she?", "Faster than gossip!"),
                        ("Can she really carry all of us?", "I once carried a tapir, his canoe, and his opinion of my singing. You're nothing.")]),
          ("N", "They push off. Out on the water, Ari's grin fades a little."),
          ("S", "ari", "serious", "One more thing, since your father's paying. Those foreign ships, the ones with sails like white wings? I heard it in three harbours. They stopped at Ek'chan before they ever came near your city. Stayed a few days. Left lighter than they came."),
          ("S", "tezca_prince", "confused", "Lighter?"),
          ("S", "ari", None, "Traded something. Nobody would say what."),
          ("S", "tezca_prince", "serious", "If they know about Ek'chan's shard..."),
          ("S", "ari", "happy", "Then we row fast. ROW! ...I mean, I row. You sit. Sit nicely."),
      ]))

stage("5-3", "Down the Coast", 32, 1.1, [[RJ, RJ], [RJ, TB, RJ]], "sea",
      card("Down the Coast", "sky", "The rivers widen, then open onto the sea. Ari keeps close to the shore, singing to the waves, and the waves send crabs back."))

stage("5-4", "Jungle Cliffs", 33, 1.1, [[RW, C], [RW, C, C]], "sea",
      card("Jungle Cliffs", "dusk", "The coast rises into white cliffs wrapped in jungle. Where the crew beaches for the night, things come down out of the vines to see what smells so good."),
      ("Jungle Cliffs", "camp", [
          ("N", "Night on a narrow beach under the cliffs. Ari grills fish wrapped in leaves. The stars are out, thick as spilled maize."),
          ("S", "nilo", None, "How do you steer at night, Ari? By the stars?"),
          ("S", "ari", "happy", "By feel! And by singing. The sea likes a good song."),
          ("S", "tavi", "confused", "That's not how steering works."),
          ("S", "ari", "happy", "It's how my steering works. Eat your fish."),
          ("N", "Mazātl notices that the big otter doesn't look up at the sky once."),
      ]))

stage("5-5", "The River Mouth", 33, 1.1, [[RJ, RJ], [RJ, SD]], "sea",
      card("The River Mouth", "sky", "A brown river pours into the sea through a maze of sandbars. Something large is waiting where the fresh water meets the salt."))

stage("5-6", "Up the River", 34, 1.1, [[W, M, W], [W, RW]], "",
      card("Up the River", "sky", "Under the trees, Ari poles against the current. Tavi runs ahead along the bank to scout, and comes back a lot faster than he left."))

stage("5-7", "Under the Canopy", 34, 1.15, [[G, DM], [G, DM, G]], "",
      card("Under the Canopy", "dusk", "The river narrows. Branches close overhead and the light turns green. Vines hang to the water. Not all of them are vines."))

stage("5-8", "The Docks of Lakamtun", 35, 1.15, [[LG, LG], [LG, LG, LG]], "",
      ("The Docks of Lakamtun", "sky", [
          ("N", "The trees part. White step-pyramids rise out of the canopy, painted red and blue, and on the tallest stands a round tower with a dome: the sky-house. Below, stone docks crowded with canoes."),
          ("S", "nilo", "surprised", "Oh. Oh, look at the walls. Somebody painted the whole city."),
          ("N", "Horns sound. Peccary spearmen in white cotton armour pour onto the dock, shields up."),
          ("S", "Lakamtun Captain", None, "Strange canoe! Turn back or be sunk!"),
          ("S", "ari", "happy", "Friendly canoe! Very friendly! Best canoe you'll ever..."),
          ("N", "The first spear thuds into the prow."),
      ]),
      ("The Docks of Lakamtun", "sky", [
          ("N", "Afterwards, the fight stops all at once: spearmen on one side, the crew on the other, everyone breathing hard. Nobody lowers anything."),
          ("S", "Lakamtun Captain", None, "Since the white-winged ships, no strangers land here. Who are you?"),
          ("C", "Lakamtun Captain", [("Tezca, tell them.", ""), ("You lower yours first.", "You first.")]),
          ("S", "tezca_prince", None, "...All right. Me first."),
          ("N", "Tezca sets his weapon down on the stones and steps forward with empty hands."),
          ("S", "tezca_prince", "determined", "I am Tezca, son of Balam, prince of Tonatitlan. I've come to speak to King K'inich, one royal house to another. And I've come for a friend."),
          ("N", "The spearmen look at one another. Slowly, the captain lowers his spear."),
          ("S", "Lakamtun Captain", None, "Tonatitlan. ...The king will want to see this. Come. The canoe stays."),
          ("S", "ari", "happy", "The canoe always stays. I stay with the canoe. Shout if you need me. I'm very good at shouting."),
      ]))

stage("5-9", "The Owl in the Sky-House", 35, 1.0, [], "",
      ("The Owl in the Sky-House", "steps", [
          ("N", "The road up to the palace climbs between painted walls: kings in feathered headdresses, gods with star-eyes, rows of carved glyphs. Nilo keeps stopping. Tavi keeps pulling him on. From the doorways, people watch them and whisper."),
          ("S", "Fruit Seller", None, "More from the north. And the guardian still up there."),
          ("S", "rowan", "confused", "What guardian?"),
          ("S", "Fruit Seller", None, "The priests called down a spirit from the stars, six nights ago. It sits on the sky-house and never sleeps. Owl-faced, eyes like two moons. It turned its head right round and looked at my cousin."),
          ("S", "tavi", "sad", "An owl. Of course it's an owl."),
          ("N", "Tezca looks up. High on the sky-house roof, small against the white sky, a figure sits motionless beside a great ring of carved stone, wings half open. A thin glint runs from it to the stone: a chain."),
          ("S", "tezca_prince", "serious", "Elden."),
          ("S", "nilo", "angry", "They've chained him up there like a weathervane."),
          ("S", "tezca_prince", None, "Then we ask the king. Politely. First."),
      ]))

stage("5-10", "King K'inich", 36, 1.0, [], "",
      ("King K'inich", "palace", [
          ("N", "A throne room open to the sky, its ceiling painted with stars. On a stone bench sits an old scarlet macaw, his feathers faded at the edges, his eyes sharp. Priests in blue stand behind him."),
          ("S", "K'inich", None, "The son of Balam. Our houses spoke once, long ago, when yours sent us a gift. Never since. Why has Tonatitlan remembered Ek'chan?"),
          ("S", "tezca_prince", "serious", "Great King, the guardian on your sky-house is called Elden Marrow. He's a teacher in my city. Six nights ago he vanished from his desk."),
          ("N", "Murmurs among the priests. K'inich does not blink."),
          ("S", "K'inich", None, "We asked the stars for a protector. The stars chose. I did not ask whose he was."),
          ("S", "tezca_prince", "serious", "Now you know. Let him go."),
          ("S", "K'inich", None, "No."),
          ("S", "rowan", "yelling", "He's a teacher! He teaches children to read!"),
          ("S", "K'inich", None, "And now he teaches my city to sleep at night. The ships came back, prince. Three of them, a moon ago. They sat off my coast for two days, watching, and then they left. My priests waited for the right night under the stars. When the ships come again, they will find something on my roof that frightens them."),
          ("C", "K'inich", [("Chaining someone isn't protection.", "Easy words, from a prince with an army behind him."),
                            ("We can help you against the ships.", "Help from the north? Tonatitlan's help has always come with a tribute basket.")]),
          ("S", "tezca_prince", None, "The ships have an envoy. A mockingbird called Neli. She..."),
          ("N", "The old macaw goes very still. Something passes behind his eyes."),
          ("S", "K'inich", None, "This audience is over. Sleep in the guest house tonight and sail in the morning. Do not go near the sky-house."),
          ("N", "The guards close in, polite and immovable."),
          ("S", "tavi", "surprised", "Did you see his face?"),
          ("S", "tezca_prince", "serious", "I saw it. He knows that name."),
      ]))

stage("5-11", "Gonzalo", 36, 1.0, [], "",
      ("Gonzalo", "market_eve", [
          ("N", "Evening, in the market below the palace, on the way to the guest house. Behind a stall of carved toys, an old ibex with a grey beard and great curled horns sits whittling, three small grandchildren climbing over him."),
          ("S", "Gonzalo", None, "You're the ones from the north. The ones who asked the king about the mockingbird."),
          ("S", "tezca_prince", "surprised", "News travels fast."),
          ("S", "Gonzalo", None, "In Lakamtun, news is the only thing faster than the river. Sit. Mind the children. They bite."),
          ("S", "Gonzalo", None, "I'm Gonzalo. I came from across the sea too, thirty years ago. My ship broke on the reef out there. I swam ashore, married a weaver, and never went back."),
          ("S", "nilo", "surprised", "Across the sea? Like the ships?"),
          ("S", "Gonzalo", None, "The same sea. Not the same people. But I know the kind who sail like that. I sailed with men like that when I was young and stupid. Now I'm old and only a little stupid."),
          ("S", "Gonzalo", None, "When those white sails came, four moons ago, the king went down to the beach to meet them. He gave them jade. Cotton. Feathers. They wanted more. So he gave them the scribe."),
          ("S", "rowan", "confused", "What scribe?"),
          ("S", "Gonzalo", None, "The young scribe from the palace, the best they had. When she was small she used to run down to the docks and ask me for words in my old tongue. \"What's this called, Gonzalo? And this?\" She learned them faster than I could remember them. Then she learned every bird in the king's garden. They called her the mockingbird."),
          ("N", "He stops whittling."),
          ("S", "Gonzalo", None, "When the ships came, she was the only one in Lakamtun who could talk to them. So the king sent her out to the boats, and the boats left with her. Neli, her name was."),
          ("S", "tezca_prince", "serious", "She speaks for their lord now."),
          ("S", "Gonzalo", None, "...Does she. Then that's my words in her mouth."),
          ("C", "Gonzalo", [("It isn't your fault.", "Kind of you. They're still my words."),
                            ("Who else knew her?", "One person knew her better than anyone.")]),
          ("S", "Gonzalo", None, "Come with me. There's someone you should meet. She taught the mockingbird everything I didn't, and she hasn't spoken to the king since."),
      ]))

stage("5-12", "Neli's Teacher", 37, 1.0, [], "",
      ("Neli's Teacher", "night", [
          ("N", "The scribes' house, after dark: bark-paper books, pots of red and black ink, one torch. An old kinkajou with ink-stained fingers looks up from her writing, and does not smile."),
          ("S", "Ix Kanul", None, "Gonzalo. You've brought me northerners."),
          ("S", "Gonzalo", None, "They know Neli."),
          ("N", "The brush stops."),
          ("S", "Ix Kanul", None, "...Is she alive?"),
          ("S", "tezca_prince", "serious", "She is. She speaks for the lord of the ships. At a feast in Tlaxcatlan she stood beside a king, and then she bowed to me, envoy to envoy."),
          ("S", "Ix Kanul", None, "Then she is still in there somewhere. Good."),
          ("S", "Ix Kanul", None, "Do you know where she came from, prince? Not from here. Traders brought her down the coast road when she was small, a child sold far from home. Sold out of your country."),
          ("S", "tezca_prince", "surprised", "Out of... ours?"),
          ("S", "Ix Kanul", None, "Which city, she never knew. The court bought her, and I taught her to read the stars and write the kings. She was the best student I ever had. And when the ships came, the king gave her away to save his city."),
          ("S", "rowan", "sad", "She was ours. Then she was yours. And then..."),
          ("S", "Ix Kanul", None, "And then she was nobody's. That is what kings do with the people they can spare."),
          ("N", "Tezca is quiet for a long time."),
          ("S", "tezca_prince", "serious", "He's doing it again. Elden, on that roof. Giving someone up to save the city. Only this time he's keeping them."),
          ("S", "Ix Kanul", None, "Yes."),
          ("N", "She sets down her brush."),
          ("S", "Ix Kanul", None, "The king's guards hold the stair. But the great pyramid is older than its stair. Inside it lie the tombs of the old kings, and a way up through them that nobody has walked in a hundred years. The paintings show the way, to those who can read them."),
          ("S", "nilo", "happy", "I can read them. I mean, I can read paintings. Mostly. I'll work it out."),
          ("S", "Ix Kanul", None, "Then go tonight, while the king thinks you're asleep."),
          ("C", "Ix Kanul", [("Why are you helping us?", "I let one student go without a word. I will not be quiet twice."),
                             ("Come with us.", "My knees are older than the pyramid. Go.")]),
      ]))

stage("5-13", "Into the Tombs", 37, 1.15, [[GM, GM], [GM, HG]], "",
      card("Into the Tombs", "night", "Behind a painted king, a door no wider than a gecko. Down into the dark, where the old kings sleep, and the things that live in the dark don't."))

stage("5-14", "The Painted Halls", 38, 1.15, [[SS, GM], [SS, GM, SS]], "",
      card("The Painted Halls", "night", "Nilo leads by torchlight, reading the walls under his breath: the old kings of Ek'chan counting the stars, and the hidden stairs they climbed to do it. Something in the shadows doesn't want them reading."))

stage("5-15", "The Upper Tombs", 38, 1.2, [[NM, NM], [NM, HG]], "",
      card("The Upper Tombs", "night", "The stairs climb through the pyramid's heart. Far above, faint through the stone, comes the sound of a chain."))

stage("5-16", "Boss: Elden on the observatory roof", 39, 1.25, [[EL]], "",
      ("Boss: Elden on the observatory roof", "night", [
          ("N", "Night. The crew climbs through a hatch onto the roof of the sky-house. Stars everywhere, close enough to touch. In the middle stands the great star calendar, a ring of carved stone with a glowing shard set at its centre."),
          ("N", "Chained to the calendar is an old owl with ink-stained fingers. He turns his head all the way round, and sees them."),
          ("S", "elden", "surprised", "Tezca. Oh, no. No, no, no. You shouldn't have come."),
          ("S", "tezca_prince", None, "You asked for us."),
          ("S", "elden", "angry", "In the archive! Not on a roof in another country! Listen to me. When anyone comes near the stone, it makes me..."),
          ("N", "The chain pulls tight. Elden's wings snap open. His eyes go pale and empty."),
          ("S", "elden", "sad", "Stop me. Please. Before I hurt someone I've taught."),
          ("S", "tavi", "surprised", "That's an owl. That is a very large, very angry owl."),
          ("S", "tezca_prince", "serious", "Nilo! While he's on us, get the shard out of that stone. Weaver, be ready."),
          ("S", "nilo", "happy", "Climbing! Climbing is what I'm for!"),
          ("C", "elden", [("Hold on, Elden.", "I am trying, dear. I am trying."),
                          ("We'll get you home.", "Home. Yes. Hold on to that for me.")]),
      ]),
      ("Elden", "night", [
          ("N", "Afterwards, Nilo wrenches the glowing shard out of the calendar and throws it down to the Weaver. It is warm, and it hums; a thread of light runs from it to the old owl, pulled tight like a chain. The Weaver presses the shard to the chain, and it breaks with a sound like a small copper bell. Then the Weaver puts the shard in Tezca's hand."),
          ("N", "Elden sways, blinks his great eyes, and sits down very suddenly."),
          ("S", "elden", None, "...Ah. That is much better. Tezca. Mazātl. The young man from my ceiling. And..."),
          ("N", "He looks down at Tavi. Tavi looks up at him. Neither of them moves."),
          ("S", "tavi", None, "Hello."),
          ("S", "elden", None, "Hello. You're the runner who always takes the long way round the archive."),
          ("S", "tavi", "surprised", "...I didn't know you'd noticed."),
          ("S", "elden", None, "I notice everything. It's a curse."),
          ("S", "rowan", "confused", "Elden, how did you get here?"),
          ("S", "elden", None, "I haven't the faintest idea. One moment I was at my desk, correcting a very bad book. Then a light, and a pull, as if someone had hooked me under the ribs, and I was standing in front of strangers in blue robes. They chained me before I'd finished my sentence. Most rude."),
          ("S", "tezca_prince", "serious", "Someone summoned you. The way I summoned the Weaver."),
          ("S", "elden", "serious", "Then one day you and I will have a very long talk about that, young man."),
          ("N", "The shard is warm in Tezca's hand. He could tell the old owl anything now. He doesn't."),
      ]), boss=True)

stage("5-17", "Friendship Between Nations", 39, 1.0, [], "",
      ("Friendship Between Nations", "night", [
          ("N", "Torches on the stair. King K'inich comes up onto the roof with his guards, slowly, out of breath, and stops. His guardian sits free, smoothing his ruffled feathers. The shard glows in the northern prince's hand."),
          ("S", "K'inich", None, "...Ix Kanul showed you the old way."),
          ("S", "tezca_prince", "serious", "Don't punish her."),
          ("S", "K'inich", None, "Punish her? She has punished me for four moons. Every day she does not speak to me."),
          ("N", "He looks at the empty heart of the calendar."),
          ("S", "K'inich", None, "So. Now you have my city's stone and my city's guardian. When the ships come back, what do I have?"),
          ("S", "tezca_prince", "serious", "The same thing you had before you chained a teacher to your roof. Great King, the ships will come back whether he's up here or not. You gave them jade. You gave them Neli. They still came back."),
          ("N", "The old macaw flinches at the name."),
          ("S", "K'inich", None, "I told myself she would be a voice between us. That they would not burn a city whose words they needed."),
          ("S", "tezca_prince", None, "She's their voice now. Not yours."),
          ("N", "Tezca holds out the shard."),
          ("S", "tezca_prince", "serious", "It's yours. I won't take it from you like this."),
          ("C", "tezca_prince", [("Are you sure, Tezca?", "No. But I'm doing it anyway."),
                                 ("That's the right thing.", "I hope so. It's also the hard thing.")]),
          ("N", "K'inich looks at the shard for a long time. Then he closes Tezca's fingers over it with his old claws."),
          ("S", "K'inich", None, "Our records say it came from your house long ago, a gift between kings. Let it go back the same way. And take a word to your father. If the ships come for Tonatitlan, Ek'chan will remember who climbed our pyramid for a friend."),
          ("S", "tezca_prince", "happy", "And if they come for Ek'chan, Tonatitlan will remember who gave the stone back. Friends, Great King. Not tribute. Friends."),
          ("S", "K'inich", None, "Friends. I have not had many. I will have to learn."),
          ("N", "Elden clears his throat."),
          ("S", "elden", None, "Now. If nobody minds, I would very much like to go home. I have a class on the second day of the week, and they will have forgotten everything."),
          ("S", "tavi", None, "Ari's canoe takes six."),
          ("S", "elden", None, "Five days in a canoe with a singing otter? Thank you, no."),
          ("N", "The shard in Tezca's hand flares white, the same white as the archive. When they can see again, the old owl is gone. Far to the north, an archive chair is not empty any more."),
          ("S", "nilo", "surprised", "...Did he just leave us to row home?"),
          ("S", "rowan", "happy", "He did say \"thank you, no\"."),
          ("S", "tavi", None, "Owls."),
      ]))

stage("5-18", "Home Again", 40, 1.0, [], "home",
      ("Home Again", "palace", [
          ("N", "Five days later, the palace archive. The crew comes in sunburnt, salty and very tired, and stops."),
          ("N", "Elden is at his desk, sorting his notes, a fresh cup of cacao at his elbow. He looks up, one great eye at a time."),
          ("S", "elden", "happy", "There you are! Five days! I've been home for five days, worried sick. I couldn't mark a single board."),
          ("S", "rowan", "surprised", "You were worried?"),
          ("S", "elden", None, "Of course I was worried. You were in a canoe, on the open sea, with an otter who sings at it."),
          ("S", "nilo", "confused", "How do you know about Ari?"),
          ("S", "elden", None, "Every boatman on the lake knows Ari. I asked."),
          ("BG", "council"),
          ("N", "Later, in the council chamber, a third shard joins the other two on Itzel's cushion. The three hum together, a little louder than before."),
          ("S", "Itzel", None, "Three. And this one was given, not taken. The wheel feels the difference, I think."),
          ("S", "rowan", "confused", "Elden didn't fade, though. The warrior did. The panther did. Elden just... went home."),
          ("S", "Itzel", "serious", "Your warrior and your panther were pulled from beyond the world. The wheel holds them until it can call them again. Elden was only pulled from across the sea. All the stone had to do was let him go home."),
          ("S", "Balam", "happy", "K'inich of Ek'chan, calling us friends. My grandfather would have fallen off his seat."),
          ("S", "tezca_prince", None, "Will you take it, Father? The friendship?"),
          ("S", "Balam", None, "...I'll take it. I'll even mean it. Don't tell Yaotl I said so."),
          ("N", "The curtain sweeps aside. Xico comes in fast, still dusty from the south gate, a trader's painted message in his hand. Bram is right behind him."),
          ("S", "xico", "serious", "You're back. Good. My people's traders came through the south gate this morning. The steel my lord got, the new blades? It didn't come overland. It came off ships. At Chalchapan."),
          ("S", "hector", "serious", "Chalchapan pays us tribute. Its harbour is ours."),
          ("S", "xico", "happy", "Not any more. The traders say the harbour's sealed with chains, and there's a boar sitting on Lord Atlaco's palace steps eating Lord Atlaco's dinners. A big one. Loud."),
          ("S", "bram", "serious", "Durgan."),
          ("S", "xico", "happy", "Durgan."),
          ("N", "They grin at each other, then glare at each other."),
          ("S", "Balam", "serious", "Rest. One night. Then we talk about Chalchapan."),
          ("N", "Later, Tavi takes the long way round the archive. Then, after a moment, he turns back and takes the short way."),
      ]))


def main():
    raw = open(CONTENT, encoding="utf-8").read()
    d = json.loads(raw)
    ids = {s[0] for s in STAGES}
    gone = set()
    for s in d["stages"]:
        if s["id"] in ids:
            for k in ("intro", "outro"):
                if s.get(k): gone.add(s[k])
    stages = [s for s in d["stages"] if s["id"] not in ids]
    at = next((i for i, s in enumerate(stages) if s["id"] == "trial"), len(stages))
    new_stages, new_scenes = [], []
    for sid, name, level, power, waves, place, intro, outro, boss in STAGES:
        st = {"id": sid, "name": name, "chapter": 4, "level": level, "boss": boss,
              "intro": "", "outro": "", "power": power, "place": place,
              "waves": [{"enemies": w} for w in waves]}
        if intro: st["intro"] = "stage_" + sid; new_scenes.append(scene("stage_" + sid, *intro))
        if outro: st["outro"] = "stage_" + sid + "_after"; new_scenes.append(scene("stage_" + sid + "_after", *outro))
        new_stages.append(loans.apply(st))
    d["stages"] = stages[:at] + new_stages + stages[at:]
    d["stories"] = [s for s in d["stories"] if s["id"] not in gone] + new_scenes
    eids = {e["id"] for e in ENEMIES}
    d["enemies"] = [e for e in d["enemies"] if e["id"] not in eids] + ENEMIES
    with open(CONTENT, "w", encoding="utf-8") as f:
        f.write(json.dumps(d, ensure_ascii=False, indent=1) + ("\n" if raw.endswith("\n") else ""))
    print("chapter 5 stages:", [s["id"] for s in new_stages])
    print("scenes added:", len(new_scenes), " enemies:", len(ENEMIES))


if __name__ == "__main__":
    main()
