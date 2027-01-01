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
      ("Elden's Desk", "archive_night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Morning, the day after the homecoming. The palace archive: shelves of folded bark-paper books, and a long desk buried in notes. Elden asked them to come. His cacao has gone cold, and his chair is empty.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Elden? He asked for us. He's never late for anything.", "choices": [], "emotion": "confused", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Something yellow drops from the ceiling beams and lands on the desk: a gecko, with a paintbrush in his tail.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "He's not late. He's gone. I'm Nilo. I paint the palace walls. I was up there last night, copying an old picture for him.", "choices": [], "emotion": "serious", "enter": "drop", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Gone where?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "I don't know. He was reading out loud, arguing with the book, the way he does. Then the whole room went white. When I could see again, his chair was empty.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca looks at the Weaver. They both know that light. It's the light that brought the Weaver here.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Someone summoned him.", "reply": "That's what I'm afraid of."}, {"text": "Was it our Sunstone?", "reply": "It can't be. It's under guard, day and night."}]}),
          ("L", {"kind": "Stage", "speaker": "rowan", "text": "", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Running feet. A small mouse in a runner's sash skids round the shelves, can't stop, and slides under the desk.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Prince Tezca! Message from Itzel! The Sunstone hummed all night. She says it was answering another shard, far away to the south. Somebody used it.", "choices": [], "emotion": "surprised", "enter": "run", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nilo holds up a page from the desk. The ink is still fresh.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "This is what he wanted to show you. \"The shard that went south was a gift to the star-watchers of Ek'chan. It is in their city, Lakamtun, at the top of the tower where they watch the sky.\"", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "So somebody in Ek'chan used their shard last night. And it pulled Elden all the way there.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "There's a line at the bottom. \"Ask the prince. He will want to go.\"", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He was right. We're going to Lakamtun, and we're bringing him home.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "We are. ...I said we. I'm coming. He still owes me for the ceiling.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Me too! I'm the fastest runner in the city!", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Ek'chan is across the sea, Tavi. Nobody can run there.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Then I'll find somebody who rows.", "choices": [], "emotion": "determined"}),
      ]))

stage("5-2", "Ari at the Oar", 32, 1.0, [], "home",
      ("Ari at the Oar", "fishers_dock", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Dawn, the eastern landing. A canoe as long as a house sits low in the water. Beside it stands a giant otter with an oar over his shoulder, singing to nobody.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Found somebody who rows! Your father says go, and Itzel says hurry.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "Ari Riverdrum, captain of the finest canoe anywhere! The runner says you want Ek'chan. Good! Their fruit is enormous.", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You know the way?", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "Down the river to the sea. South along the coast, past the white cliffs. Then up another river, until pyramids come out of the trees. That's Lakamtun. Five days.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi comes down to the landing with his armour on and his pack on his back. He counts the seats. Ari, Tezca, the Weaver, Mazātl, Nilo, Tavi. Six seats. All full.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "You've miscounted.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I haven't.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I've walked every road you have.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "That's why it has to be you. The lord of those ships knows my face now. If anything comes to the city while I'm gone, I want you standing in front of it.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A long pause. Tlachi takes off his pack. He puts a hand on Tezca's shoulder.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Bring the owl back. Bring yourself back.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "ari", "text": "", "choices": [{"text": "How fast is she?", "reply": "Faster than gossip!"}, {"text": "Can she really carry all of us?", "reply": "I once carried a tapir, his canoe, and his opinion of my singing. You're nothing."}]}),
          ("L", {"kind": "Stage", "speaker": "hector", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They push off. Tlachi stands on the landing until he is very small. Out on the water, Ari's grin fades.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "One more thing. Those foreign ships, with sails like white wings? They stopped at Ek'chan before they ever came near your city. I heard it in three harbours.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What did they want there?", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "Nobody will say. But they sailed away with one more passenger than they came with.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Who?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "Nobody will say that either. So we row fast! ...I mean, I row. You sit. Sit nicely.", "choices": [], "emotion": "happy"}),
      ]))

stage("5-3", "Jungle Cliffs", 33, 1.1, [[RW, C], [RW, C, C]], "sea",
      ("Jungle Cliffs", "camp", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Three days out. The river became the sea, and the sea sent crabs. Now the coast has risen into white cliffs wrapped in jungle, and Ari pulls the canoe onto a narrow beach for the night.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "Two more days! Tomorrow we find the river mouth. Tonight, fish!", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Everybody lies down in the sand. Everybody but Tavi. His ears are up.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Something's coming down the vines.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "I don't hear anything.", "choices": [], "emotion": "confused", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Lots of somethings!", "choices": [], "emotion": "frightened"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He runs straight at the cliff and blows his alarm horn so loudly that the first bat falls out of the air.", "choices": []}),
      ]),
      ("Jungle Cliffs", "camp", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night. Ari grills fish wrapped in leaves. The stars are out, thick as spilled maize.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Tavi, your paws are shaking.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "They do that after. Never during.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You ran toward them. All the rest of us were lying down.", "choices": [], "emotion": "awe", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "An alarm's no good if it runs the other way.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "Ari, how do you steer at night? By the stars?", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "By singing! The sea likes a good song.", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "That's not how steering works.", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "It's how my steering works. Eat your fish.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Later, when the others are asleep, Tavi is still on watch. So is the Weaver. Down by the canoe, Ari is singing very quietly. It isn't a rowing song. It's a list of names. Twenty of them.", "choices": []}),
      ]))

stage("5-4", "Under the Canopy", 34, 1.15, [[G, DM], [G, DM, G]], "",
      ("Under the Canopy", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The fifth day. They have left the sea and turned up the river to Lakamtun. Branches close overhead and the light turns green. Vines hang down to the water.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He's been gone for six nights.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "He'll be cold. He always forgets his cloak.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "He'll be correcting somebody.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "That helps, a little. Nilo reaches up and takes hold of a vine, to steady himself.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "...That vine just blinked.", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "Then don't hold on to it!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "right"}),
      ]))

stage("5-5", "The Docks of Lakamtun", 35, 1.15, [[LG, LG], [LG, LG, LG]], "",
      ("The Docks of Lakamtun", "fishers_dock", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The trees part. White pyramids rise out of the jungle, painted red and blue. On the tallest stands a round tower with a dome, where the priests watch the stars. This is Lakamtun, and Elden is somewhere inside it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "Oh, look at the walls. Somebody painted the whole city.", "choices": [], "emotion": "awe", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Horns sound. Peccary spearmen in white cotton armour pour onto the stone docks.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Strangers on the river! Turn back, or be sunk!", "choices": [], "name": "Lakamtun Captain", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "Friendly canoe! Very friendly! Best canoe you'll ever...", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The first spear thuds into the bow.", "choices": []}),
      ]),
      ("The Docks of Lakamtun", "fishers_dock", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The fight stops all at once. Spearmen on one side, the crew on the other, everyone breathing hard. Nobody lowers anything.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The last strangers who landed here had white sails. They took someone from us. No one lands now. Who are you?", "choices": [], "name": "Lakamtun Captain", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Choice", "speaker": "", "text": "", "choices": [{"text": "Show him we mean no harm.", "reply": ""}, {"text": "You lower yours first.", "reply": "You first."}], "name": "Lakamtun Captain"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca puts his weapon down on the stones and walks forward with empty hands.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I'm Tezca, son of Huemac, prince of Tonatitlan. We're not here to take anyone. Somebody was taken from us. I'd like to ask your king to give him back.", "choices": [], "emotion": "determined", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The spearmen look at one another. Slowly, the captain lowers his spear.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...King K'inich will want to hear this. Come. The canoe stays.", "choices": [], "name": "Lakamtun Captain"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "Then I stay with the canoe. Shout if you need me. I'm very good at shouting.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
      ]))

stage("5-6", "King K'inich", 36, 1.0, [], "",
      ("King K'inich", "steps", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The road to the palace climbs between painted walls. Nilo keeps stopping to look. Tavi keeps pulling him on. From the doorways, people watch them and whisper.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "More strangers from the north. And the guardian still up there.", "choices": [], "name": "Fruit Seller", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "What guardian?", "choices": [], "emotion": "confused", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The priests called down a spirit from the stars, six nights ago. It sits on the star tower and never sleeps. Face like an owl, eyes like two moons. It turned its head all the way round and looked at my cousin.", "choices": [], "name": "Fruit Seller"}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "An owl. Of course it's an owl.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca looks up. High on the roof of the star tower, a small figure sits beside a ring of carved stone. Something thin glints between them. A chain.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Elden.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "They've chained him up there like a scarecrow!", "choices": [], "emotion": "angry", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then we ask the king to let him go. Politely. First.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "council", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A throne room open to the sky. On a stone bench sits an old scarlet macaw, his feathers faded at the edges, his eyes sharp. Priests in blue stand behind him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The son of Huemac. My captain says you've come to ask for someone.", "choices": [], "name": "K'inich", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "The guardian on your tower is a teacher from my city. His name is Elden. Six nights ago, your stone pulled him out of his own chair.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "We asked the stars for a protector, and one came. I did not ask whose he was.", "choices": [], "name": "K'inich"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Now you know. Please let him go.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "No.", "choices": [], "name": "K'inich"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "He teaches children to read!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Stage", "speaker": "rowan", "text": "", "emotion": "serious", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "And now he lets my city sleep at night. A moon ago the white ships came back. They sat off my coast for two days, watching us. When they come again, they will see something on my roof that frightens them.", "choices": [], "name": "K'inich"}),
          ("L", {"kind": "Choice", "speaker": "", "text": "", "choices": [{"text": "Chaining someone isn't protection.", "reply": "Easy words, from a prince with an army behind him."}, {"text": "We can help you against the ships.", "reply": "Tonatitlan's help has always come with a tribute basket."}], "name": "K'inich"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We've met the one who speaks for those ships. A mockingbird called Neli. She...", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The old king goes very still.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "This audience is over. Sleep in the guest house tonight, and sail in the morning. Do not go near the tower.", "choices": [], "name": "K'inich"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The guards walk them out.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Did you see his face?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I saw it. He knows that name.", "choices": [], "emotion": "serious"}),
      ]))

stage("5-7", "Neli's Teachers", 36, 1.0, [], "",
      ("Neli's Teachers", "market_eve", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Evening, in the market below the palace, on the way to the guest house. An old ibex with a grey beard sits carving toys while three grandchildren climb on him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "You're the ones who said Neli's name to the king.", "choices": [], "name": "Gonzalo", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "News travels fast.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Here, it's the only thing faster than the river. I'm Gonzalo. I knew her. Come with me. There's somebody you should meet.", "choices": [], "name": "Gonzalo"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "palace_hall_night", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The scribes' house, after dark. Painted books, pots of red and black ink, one torch. An old kinkajou looks up from her writing, and does not smile.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Ix Kanul. They've met Neli.", "choices": [], "name": "Gonzalo", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Her brush stops.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...Is she alive?", "choices": [], "name": "Ix Kanul", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "She is. She speaks for the lord of the white ships.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Traders brought her here when she was small, sold far from home. She came from your country, prince, though she never knew which city. I taught her to read the stars. She was the best student I ever had.", "choices": [], "name": "Ix Kanul"}),
          ("L", {"kind": "Say", "speaker": "", "text": "And I taught her my language. I came from across the sea thirty years ago. My ship broke on the reef, and I stayed. She used to run down to the docks. \"What's this called, Gonzalo? And this?\"", "choices": [], "name": "Gonzalo"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Then the white ships came.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Four moons ago. The king gave them jade and feathers to go away. They wanted more. And Neli was the only one in the palace who could talk to them.", "choices": [], "name": "Gonzalo"}),
          ("L", {"kind": "Say", "speaker": "", "text": "So he gave them Neli.", "choices": [], "name": "Ix Kanul"}),
          ("L", {"kind": "Choice", "speaker": "", "text": "", "choices": [{"text": "It isn't your fault.", "reply": "Kind of you. But those are my words in her mouth."}, {"text": "Did anyone try to stop him?", "reply": "No. Not even us."}], "name": "Gonzalo"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He's doing it again. He gave Neli away to save his city. Now he's keeping Elden to save it.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Yes. The first time, I was quiet. I will not be quiet twice.", "choices": [], "name": "Ix Kanul"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She unrolls an old painted map.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Guards hold the stair to the star tower. But under it lie the tombs of the old kings, and inside them is another way up. Nobody has walked it since the king's grandfather sealed it. The paintings on the walls show the way, if you can read them.", "choices": [], "name": "Ix Kanul"}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "I can read paintings! Mostly. I'll work it out.", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then go tonight, while the king thinks you're asleep. And prince... if you see her again, tell her I kept her brushes.", "choices": [], "name": "Ix Kanul"}),
      ]))

stage("5-8", "The Painted Halls", 38, 1.15, [[SS, GM], [SS, GM, SS]], "",
      ("The Painted Halls", "herald_passage", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Midnight, under the star tower. Behind a painted king, exactly where Ix Kanul's map says, is a gap barely wider than a gecko. The crew squeezes through into the tombs. They have to reach Elden before the king wakes.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "One torch. A narrow room with a steep stone ceiling. Five doorways, and a painted king beside each one.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Five ways. Which one goes up?", "choices": [], "emotion": "confused", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We could try them all.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tavi sniffs at the nearest doorway, and takes three steps back.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Not that one. Somebody tried that one. He's still in there.", "choices": [], "emotion": "frightened", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Everyone looks at Nilo. For once, he isn't joking.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "They're all counting stars. A dot is one, a bar is five. So this king says six. But there are only five stars over his head.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "So he's the wrong door?", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "He's the right one. That's how you hide a secret in a painting. You make one mistake, and you wait for somebody who cares enough to notice.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Through that doorway is a long room. An old king lies there under a jade mask, with cups of cacao beside him for the journey. Nobody breathes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Sorry. Sorry, sir. Just passing through.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nilo takes a little pot of blue paint from his belt, and leaves it with the cups.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "For the walls. They're beautiful.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They're nearly across when the torch bends, though there's no wind. All along the wall, the painted shadows turn their heads.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "I don't think it's the king who minds.", "choices": [], "emotion": "frightened"}),
      ]),
      ("The Painted Halls", "herald_passage", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The stairs climb, and stop at a blank white wall. No king. No stars. No way on.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "It's a dead end.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nilo sits down in front of it. The torch is burning low.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "I got us lost. I'm not a scholar. I just paint walls. People walk past them all day, and nobody looks.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I look. There's a hummingbird behind the pillar outside my room. It's no bigger than my thumb. I say good morning to it.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "...You found the hummingbird?", "choices": [], "emotion": "teary"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He wipes his eyes, and turns back to the wall. Then he leans in very close.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "Wait. This plaster's newer than the rest. Somebody covered something up.", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He wets his brush and wipes, gently, like washing a face. Colours come up out of the white: two kings, a jaguar and a macaw, holding one glowing stone between them.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "A jaguar. That's my family. And that's the shard.", "choices": [], "emotion": "awe"}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "Look at their hands. Nobody's taking. Nobody's paying. They're friends.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Under the painting is a row of signs. Mazātl finds the same signs on the edge of Ix Kanul's map, with the meaning written beside them.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "\"What is mine to hold is yours to ask for.\" ...She knew we'd find this.", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then why would anyone cover it up?", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "Maybe they stopped being friends, and it hurt to look at.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Behind the painted stone, something is hollow. They put their shoulders to the slab, all of them together, and it slides. Cold air. Stars. And just above them, the sound of a chain.", "choices": []}),
      ]))

stage("5-9", "Elden on the Star Tower", 39, 1.25, [[EL]], "",
      ("Elden on the Star Tower", "night_ridge", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The crew climbs out onto the roof of the star tower. Stars everywhere, close enough to touch. In the middle stands the great star calendar, a ring of carved stone with a glowing shard at its heart.", "choices": []}),
          ("L", {"kind": "Picture", "label": "cg_12_star_calendar"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Chained to the calendar is an old owl with ink-stained fingers. He turns his head all the way round, and sees them.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "Tezca. Oh, no. No, no, no. You shouldn't have come.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You asked for us.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "In the archive! Not on a roof in another country! Listen to me. When anyone comes near the stone, it makes me...", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The chain pulls tight. Elden's wings snap open. His eyes go pale and empty.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "Stop me. Please. Before I hurt someone I've taught.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "That is a very large, very angry owl.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Nilo! While he's busy with us, get the shard out of that stone!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "Climbing! Climbing is what I'm for!", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Choice", "speaker": "elden", "text": "", "choices": [{"text": "Hold on, Elden.", "reply": "I am trying, dear. I am trying."}, {"text": "We'll get you home.", "reply": "Home. Yes. Hold on to that for me."}]}),
      ]),
      ("Elden on the Star Tower", "night_ridge", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nilo pulls the shard free and throws it down to the Weaver. A thread of light runs from it to the old owl, tight as a chain. The Weaver presses the shard against it, and the thread breaks with a sound like a small copper bell.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Elden sways, blinks his great eyes, and sits down very suddenly.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "...Ah. That is much better. Tezca. Mazātl. The young man from my ceiling. And...", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks down at Tavi. Tavi looks up at him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Hello.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "You're the runner who always takes the long way round the archive.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "...I didn't know you'd noticed.", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "I notice everything. It's a curse.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Are you hurt?", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "Only my pride. One moment I was at my desk, correcting a very badly painted book. The next, I was standing in front of strangers in blue robes, and they chained me before I'd finished my sentence. Most rude.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We came as fast as we could.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "Five days by sea. With an otter who sings, if I know the harbour. For one old teacher.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks at each of them in turn for a long moment. His eyes are very bright.", "choices": []}),
      ]))

stage("5-10", "Friendship Between Nations", 39, 1.0, [], "",
      ("Friendship Between Nations", "night_ridge", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Torches on the stair. King K'inich comes up onto the roof with his guards, slowly, out of breath, and stops. His guardian is free, smoothing his ruffled feathers. The shard glows in Tezca's hand.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...Ix Kanul showed you the old way.", "choices": [], "name": "K'inich", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Please don't punish her.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Punish her? She has punished me. Four moons, and not one word.", "choices": [], "name": "K'inich"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks at the empty heart of the calendar.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "So. You have my city's stone and my city's guardian. When the ships come back, what do I have?", "choices": [], "name": "K'inich"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "The same as before. You gave them jade, and they came back. You gave them Neli, and they came back.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The old king flinches at the name.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I told myself she would be our voice among them. That nobody burns a city whose words they need.", "choices": [], "name": "K'inich"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "She's their voice now.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca looks at the shard for a long moment. Then he holds it out to the king.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "This is yours. I won't take it from you.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Are you sure, Tezca?", "reply": "No. But I'm doing it anyway."}, {"text": "That's the right thing.", "reply": "I hope so. It's also the hard thing."}]}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We found the painting, Great King. Behind the white wall.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "K'inich is silent for a long time.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "My grandfather had it covered. The stone came to us as a gift. Then one year, instead of a gift, your city sent a tribute basket, and told us to fill it.", "choices": [], "name": "K'inich"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "\"What is mine to hold is yours to ask for.\" That's what it says. So I'm not taking, and I'm not paying. I'm asking.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The old king closes Tezca's fingers over the shard with his own claws.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then the answer is the old answer. Take it. And tell your father this. If the ships come for Tonatitlan, Ek'chan will remember who climbed our pyramid for a friend.", "choices": [], "name": "K'inich"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "And if they come for Ek'chan, we'll remember who said yes. No baskets. Friends.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Friends. I have not had many. I will have to learn.", "choices": [], "name": "K'inich"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He turns to Nilo.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Painter. Can that wall be mended?", "choices": [], "name": "K'inich"}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "It was never broken. It only needed washing.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Elden clears his throat.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "If nobody minds, I would very much like to go home. I have a class on market day, and they will have forgotten everything.", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Ari's canoe takes six.", "choices": [], "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "Five days in a canoe with a singing otter? Thank you, no. The stone remembers the way I came. I'm afraid it won't carry anybody else.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "elden", "text": "", "exit": "light", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The shard flares white, the same white as in the archive. When they can see again, the old owl is gone. Far to the north, a chair is not empty any more.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca looks at the shard in his hand. Then he looks at the Weaver, and puts it away quickly.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "...Did he just leave us to row home?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "He did say \"thank you, no\".", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Owls.", "choices": []}),
      ]))

stage("5-11", "Home Again", 40, 1.0, [], "home",
      ("Home Again", "archive_night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Five days later, the palace archive. The crew comes in sunburnt, salty and very tired, and stops.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Elden is at his desk, with a fresh cup of cacao at his elbow. He looks up.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "There you are! Five days! I've been worried sick.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "You were worried?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "You were on the open sea, with an otter who sings at it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "nilo", "text": "You still owe me for the ceiling.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "I owe you for rather more than that, dear.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi is standing by the doorway. He has been waiting since the lookouts first saw the canoe. He counts them. Then he counts them again.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "You brought the owl back.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "And myself.", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "...I noticed.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "His tail won't stay still.", "choices": []}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "council", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Later, in the council chamber, a third shard joins the other two on Itzel's cushion. They hum together, a little louder than before.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Three. And this one was given, not taken. The Sunstone feels the difference, I think.", "choices": [], "name": "Itzel", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "When we freed the White Warrior and Vesper, they faded away. Elden didn't. Why?", "choices": [], "emotion": "confused", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "They were pulled from beyond the world. The Sunstone holds them until it can call them again. Elden was only pulled across the sea. He could simply go home.", "choices": [], "name": "Itzel", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "K'inich of Ek'chan calls us friends. What did you promise him?", "choices": [], "name": "Huemac", "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "No more tribute baskets.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A long pause. Then Huemac laughs.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I'll keep that promise. I'll even mean it. Don't tell Yaotl I said so.", "choices": [], "name": "Huemac", "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "There's something else, Father. Neli, the one who speaks for the ships. She was born here, in our country. Somebody sold her when she was small. Then a king gave her away.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then she has every reason to hate us.", "choices": [], "name": "Huemac", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "When I see her again, I don't want to beat her. I want to tell her she can come home.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The curtain sweeps aside. Xico comes in fast, still dusty from the road. Bram is right behind him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "You're back. Good. We've found out where the steel comes from. It didn't come by road. It came off the white ships, at Chalchapan.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Chalchapan is our harbour. It pays us tribute.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Not any more. They've stretched chains across the water. And there's a boar sitting in Lord Atlaco's palace, eating Lord Atlaco's dinners. A big one. Loud.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Durgan.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Durgan.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They grin at each other. Then they remember to glare.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Rest. One night. Then we talk about Chalchapan.", "choices": [], "name": "Huemac", "emotion": "serious"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "archive_night", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "That evening, Tavi takes the long way round the archive, as always. Then he stops, turns round, and takes the short way. Elden has left the curtain open, and there are two cups of cacao on the desk.", "choices": []}),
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
