"""The new campaign, Chapter 9: Paranatuba (owner-approved script, 26 Dec 2026;
doc "Sunweaver Chapter IX script", https://claude.ai/artifact/T9z1ccmLbp7byTsVZz7GNJ).

Adds Chapter 9's 16 stages (after Chapter 8, before the hidden trial stage), their scenes, their map places, the
Ironshod Soldier, the River Warrior and the Captain Carrasco boss. Run after campaign_ch8.py:

    python3 -I Tools/story/campaign_ch9.py

Mateo turns and joins the crew; Queen Jaci (Ari's aunt) gives Tezca the river shard; Ari sails everyone home.
Script lines as in campaign_ch1.py. Running it again replaces Chapter 9 rather than adding it twice.
"""
import json, os, sys
import loans   # trial fighters: who the story puts in a fight, and who may be borrowed

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT

C, G, W, SD = "cinderbat", "gloommoth", "direwolf", "stormdrake"
RJ, TB, RW, NM, DM = "reefjaw", "tidebreaker", "rootwyrm", "nightmaw", "duskmoss"
HD, IH = "warhound_tracker", "ironshod_hound"
IS, RV, CR = "ironshod_soldier", "river_warrior", "boss_carrasco"

ENEMIES = [
    {"id": IS, "name": "Ironshod Soldier", "element": "ember", "hpMul": 2.45, "atkMul": 1.8, "defMul": 1.45, "speed": 108, "boss": False, "tier": 11,
     "trait": "Sunder", "traitChance": 0.35, "traitPower": 0.25,
     "desc": "One of Captain Carrasco's company, iron boots and a torch. Takes what he can carry and burns the rest.",
     "art": "raider_boar", "tint": [0.62, 0.6, 0.64]},
    {"id": RV, "name": "River Warrior", "element": "tide", "hpMul": 2.35, "atkMul": 1.7, "defMul": 1.35, "speed": 120, "boss": False, "tier": 11,
     "trait": "TwinStrike", "traitChance": 0.35, "traitPower": 0.5,
     "desc": "A giant otter of Queen Jaci's warriors. Comes out of the flooded forest without a sound.",
     "art": "reefjaw", "tint": [0.72, 0.56, 0.42]},
    {"id": CR, "name": "Captain Carrasco", "element": "ember", "hpMul": 9.6, "atkMul": 2.15, "defMul": 1.5, "speed": 120, "boss": True, "tier": 14,
     "trait": "Drain", "traitChance": 0.5, "traitPower": 0.35,
     "desc": "A griffon vulture of the Ironshod Company in a red coat. Picks a village clean, then burns what's left.",
     "art": "ev_quetzal", "tint": [0.5, 0.36, 0.34]},
]

STAGES = []


def stage(sid, name, level, power, waves, place, intro=None, outro=None, boss=False):
    STAGES.append((sid, name, level, power, waves, place, intro, outro, boss))


def card(name, bg, text):
    return (name, bg, [("N", text)])


stage("9-1", "The Cloud Forest", 69, 1.35, [[G, C], [G, G, C]], "road",
      ("The Cloud Forest", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "East from the city in the clouds, and down, and down. The great road ends at the last runners' hut. After it, a path of mossy steps drops into fog. Kusi stops with his toes on the very last stone.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "This is it. The end of the road. I've never been past here.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "You said.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "I've never...", "choices": [], "emotion": "frightened"}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "Twelve times.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi shuts his eyes, and steps off. Nothing happens.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "...It's just more ground.", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The trees have beards of moss, and there are flowers on every branch. The mist is so thick that Tlachi keeps one hand on Tezca's shoulder. Things move in it, close and quiet. They aren't birds.", "choices": []}),
      ]),
      ("The Cloud Forest", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Lower down, the little streams run together and become a river, brown and fast, going east. Reyn crouches over the mud, and holds up one paw. Everybody stops.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Iron boots. Forty pairs, maybe more. Hounds. And something with claws like hands, that hops. A bird. A very big one.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Aldent's men. How did they get in front of us?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "The cords. Leoncio could read whatever came through the tower. He must have read the old one, too.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn isn't listening. He's walked away from the big trail, to a little cold fire under a tree, all by itself.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "One of them doesn't sleep with the others.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "Maybe he snores.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "He walks behind them, too. A long way behind. See? His prints are on top of theirs. And he puts his feet down like he doesn't want to wake anybody.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi has stopped in front of the tree. In the thick moss on its trunk are lines, thin and perfectly straight, one under the other. Dozens of them.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "These are sword cuts. Somebody practises here. Every morning.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He puts his finger in one of the cuts. Then, slowly, he puts the same finger in the long scratch across his own chest plate. He's had it since the bridge.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's the same width. It's the same angle.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "...I know this sword.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Mateo.", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "So why's he walking behind?", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody has an answer.", "choices": []}),
      ]))

stage("9-2", "Down the River", 70, 1.35, [[RJ, TB], [RJ, TB, TB]], "road",
      ("Down the River", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi ties logs together with everything he's got: his spare cord, Mapach's bag strap, and Tlachi's belt.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "I've never tied a boat. But it's only a very big knot.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It floats. Mostly. The river takes them, and the trees close over it like a roof.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "How do you steer it?", "choices": [], "emotion": "confused", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "...How do you what it?", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Ahead of them, the river starts to roar. And between them and the white water, long shapes slide off the bank.", "choices": []}),
      ]),
      ("Down the River", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The raft lasts exactly as far as the first big rock. The river throws them out, one by one, onto a sandbank.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi counts everybody. Then he counts again. Six. Mapach is standing in water up to his chin, holding the letters above his head.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "They're dry. Nobody panic. The letters are dry.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I would like my belt back.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody laughs for long. Reyn is looking downstream, above the trees.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Smoke. That's not somebody's supper.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
      ]))

stage("9-3", "The Burned Village", 71, 1.4, [[IS, IS], [IS, IS, HD]], "",
      ("The Burned Village", "jungle_road", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "It used to stand on stilts over the river. Now it's black posts in the water, still smoking. A cooking pot is still hanging over a fire that isn't there. A small wooden boat, a toy, bumps against a post, over and over.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the bank sit the people who are left: giant otters, two old turtles, children wrapped in leaves. They don't look up. They've stopped being surprised by strangers.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "...I'll need more bandages.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the middle of the ash, a tiger in a dark coat is filling a clay pot from the river, carrying it to the last hut that still has a roof, and pouring it over the flames. Then he goes back for more. His hands are burned.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Mateo.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi steps in front of Tezca. The tiger doesn't turn round. He fills the pot again.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Not today.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Did you do this?", "choices": [], "emotion": "angry", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He pours. He stops.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "...I told them it was here.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "An old otter gets up from the bank, leaning on her paddle.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "He came five days ago, alone, asking for food. We gave him fish. He tried to pay in iron. \"You can't eat iron,\" we said, and we gave him more fish. He taught my grandson to bow. The next day the others came down the river behind him. A great bald bird in a red coat.", "choices": [], "name": "Moema", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Carrasco.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "He wanted the way to the sacred lagoon. We wouldn't tell him. So he burned a house. And he asked again. And he burned another one.", "choices": [], "name": "Moema"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Her voice doesn't change at all.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "He was very polite about it. He asked eleven times.", "choices": [], "name": "Moema"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "And then somebody told him.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Moema looks along the bank. A very small otter is sitting at the end of it, with her back to everybody, holding the string of a toy boat that isn't there any more.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "It was her house next.", "choices": [], "name": "Moema"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca can't say anything.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo puts the pot down. He walks along the bank, and gets down on one knee in the mud beside the little one, so that his face is lower than hers.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "It was not you.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She doesn't look at him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "You said one word, to stop a fire. I said the first word. I said, \"There is a village.\" So it was me. You can put it down now. I will carry it.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He wades out into the river, up to his chest, in his good coat. He comes back with the little boat, and puts it in her lap.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's the most any of them has ever heard him say.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then there's shouting, from the far end of the village. Men in iron boots are dragging away the last canoes, with torches in their hands. They've come back for what's left.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo stands up, and draws his sword. For the first time, it isn't pointing at Tezca.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Fight beside him!", "reply": "Together, then. Just this once."}, {"text": "Don't trust him.", "reply": "I don't! But they're taking the canoes!"}]}),
      ]),
      ("The Burned Village", "jungle_road", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The looters run for their boats. They leave three canoes behind.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi catches Mateo by the wrist as he goes past, and turns his hands over. The palms are raw.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Sit.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "There is still a fire.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "There are six of us. Sit.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo looks at the hut. Tezca has found a cracked bowl in the ash, and he's already on his way to the river. Mapach has a boot. Reyn, who doesn't trust anybody, has picked up the pot.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He sits.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They carry water until it's dark. When the last flame goes out, the roof is still there.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It isn't much. It's one roof. That night, forty people sleep under it.", "choices": []}),
      ]))

stage("9-4", "Mateo Turns", 72, 1.0, [], "",
      ("Mateo Turns", "camp", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night, on the riverbank. Moema's people are asleep under the one roof that's left. In the morning the crew goes on down the river, to reach the sacred lagoon before Carrasco does. So everybody ought to be asleep. Nobody is.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo sits just outside the firelight, with Kusi's bandages round both hands, trying to sharpen his sword. He can't hold the stone.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca sits down next to him, takes the stone, and holds it still. After a moment, Mateo draws the blade along it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Is this right?", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "No.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He moves Tezca's wrist, just a little.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "...Now, yes.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They do that for a while. There's no other sound but the river.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "On the beach, you looked at Tzayul's picture for a long time. The heroes in chains. What were you looking for?", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Me.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You weren't in chains.", "choices": [], "emotion": "Confused"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "No. That was the worst part.", "choices": [], "emotion": "Sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The blade stops.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Somebody has to hold the other end.", "choices": [], "emotion": "Sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then why did you stay with him?", "choices": [], "emotion": "Sad"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I owed him a life. I paid with this. One cut, and one cut, and one cut. I never asked what he was buying.", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "And now?", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo looks at the black posts in the water.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "A little girl's boat.", "choices": [], "emotion": "Sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He slides the sword into its sheath. It clicks.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Debt. Paid.", "choices": [], "emotion": "Determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Across the river, a branch cracks like a bone. Reyn is on his feet before anyone else.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Across the river, something huge climbs up into a dead tree, claw over claw: a vulture in a red coat, bald-headed. He shouts over the water in his own tongue. Mateo doesn't get up.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Carrasco. He wants to know where his canoes are.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "Tell him we're sitting on them.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He says I'm a traitor. He says my lord will hear of it before the moon is full.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The vulture leans out over the water, and says the next part slowly.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He says he knows the way to the lagoon now. Two days through the forest, and his men are already walking.", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Is that all?", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He says something about my mother.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "What?", "choices": [], "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I dare not repeat it.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The vulture laughs, a sound like gravel, and climbs down into the dark.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The noise has woken Moema. She's standing in the doorway of the last hut.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "How long is it by water?", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Two days. If you don't stop.", "choices": [], "name": "Moema", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She looks at the roof over her head. It's still wet.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Take the canoe. Follow the river until the trees are standing in it. Then stop, and let the Queen's people find you. They'll come with spears. Don't run.", "choices": [], "name": "Moema"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I know how he camps. I know when he sleeps. I can be useful.", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "The last time you were useful, a village burned.", "choices": [], "emotion": "Angry"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Yes.", "choices": [], "emotion": "Sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn was ready for an argument. He wasn't ready for that.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "I don't trust him, Tezca.", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I know. So trust me.", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "He comes with us.", "reply": "He comes with us. That's my call, Reyn."}, {"text": "Let Mateo choose.", "reply": "Nobody's ordering you, Mateo. What do you want?"}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo takes so long to answer that Mapach puts another stick on the fire.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "With you. If there's room.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mapach moves his bag over.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Then I'll watch him.", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Good.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "...Good?", "choices": [], "emotion": "Confused"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I would.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn sits down across the fire from him, and watches him. He watches him all night.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Some time before dawn, the tiger falls asleep sitting up. Reyn gets up, puts a blanket round him, and goes back to his place. Then he goes on watching.", "choices": []}),
      ]))

stage("9-5", "Warriors of the River", 73, 1.45, [[RV, RV], [RV, RV, RV]], "",
      ("Warriors of the River", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Two days by canoe, and they hardly stop. On the second afternoon the river forgets where its banks are. It spreads out under the trees, black and still as glass, until the whole forest is standing in it up to the knees.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "\"Then stop,\" Moema said, \"and let them find you.\" So they stop. There's no wind. Kusi has stopped talking, which has never happened before.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "So when do they find us?", "choices": [], "emotion": "Frightened", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "They already have. Look up.", "choices": [], "emotion": "Serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Harpy eagles are sitting on the branches overhead, grey and silent, with spears across their knees. Then canoes slide out from behind the trees on every side, full of giant otters. Pink river dolphins come up out of the black water. Every spear turns toward the tiger in the dark coat.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Iron at his belt. We counted forty like him in the forest this morning.", "choices": [], "name": "River Warrior", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "He's not with them. He's with us!", "choices": [], "emotion": "Determined", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then you're with them.", "choices": [], "name": "River Warrior"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Moema sent us! We're friends of Ari Riverdrum!", "choices": [], "emotion": "Surprised", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "That makes it worse. A growl goes round the ring of canoes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Three summers he's been gone. And now strangers come with iron, and say his name to get past us.", "choices": [], "name": "River Warrior"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Don't hurt them!", "reply": "Nobody gets hurt! Just hold them off!"}, {"text": "Stay in the canoe!", "reply": "I'd love to! They're tipping it over!"}]}),
      ]),
      ("Warriors of the River", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The canoe is upside down. The crew stands back to back, up to their chests in black water, and the ring is closing again. There are twice as many as before.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He's loud! He feeds everybody! He tells the one about the caiman!", "choices": [], "emotion": "Yelling", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Everyone on this river knows the one about the caiman.", "choices": [], "name": "River Warrior", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca has nothing else.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then, behind him, somebody starts to sing.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's the Weaver. It isn't a good voice, and it's shaking with cold. And it isn't the rowing song. It's the quiet one, the one Ari sings by the canoe at night, when he thinks everybody's asleep.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's only names. One, and then a stop. Another one, and a stop, as if somebody were supposed to answer.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A spear goes down into the water. Then another.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the ninth name, one of the paddlers puts his hand over his mouth. Nobody interrupts. The Weaver sings all twenty.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...That's his crew. That's the order they sit in.", "choices": [], "name": "River Warrior"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca turns round and stares at the Weaver.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "How do you know that?", "choices": [], "emotion": "Surprised"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "He sings it every night.", "reply": "Every night? ...I was always asleep."}, {"text": "I was awake. On the beach.", "reply": "By the white cliffs? I didn't hear a thing."}]}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He never told us he had a crew. He only said that he likes to sing.", "choices": [], "emotion": "Sad"}),
          ("L", {"kind": "Say", "speaker": "", "text": "My brother's in that song. Second bench. He's been at the river's mouth for three summers, waiting for that loud idiot to come home.", "choices": [], "name": "River Warrior"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "His voice goes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "He's alive? Ari?", "choices": [], "name": "River Warrior"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "I've never met him! But everybody says he's VERY alive!", "choices": [], "emotion": "Happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The warrior laughs as if he'd forgotten how. He reaches down, and pulls the Weaver up out of the water.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Spears up! And somebody turn that canoe over. The Queen has to hear this.", "choices": [], "name": "River Warrior"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks at Mateo.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "And him?", "choices": [], "name": "River Warrior"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "He's mine. I'm watching him.", "choices": [], "enter": "fade", "at": "centerright"}),
      ]))

stage("9-6", "Queen Jaci", 73, 1.0, [], "",
      ("Queen Jaci", "reeds", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Deep in the flooded forest, the trees stop. There's a black lake with the evening sky lying in it, and on the lake there's a city: houses on great rafts, and bridges of vine between them. Harpy eagles sit on the carved posts like guards. Dolphins slide along under the boardwalks, to get a better look at the visitors.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "My teachers said this place wasn't real.", "choices": [], "emotion": "Awe", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Good.", "choices": [], "name": "River Warrior", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "People come out of their houses to see. When Mateo walks past, a mother pulls her little boy indoors. He keeps his eyes on the boards.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On a platform of polished wood sits a giant otter, grey at the muzzle, with a collar of river pearls, and a spear taller than Tlachi across her knees. The warrior bends down and says one thing in her ear.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She doesn't move. But the pearls have started to shake.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "They tell me that one of you knows a song. Who taught it to you?", "choices": [], "name": "Queen Jaci", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Choice", "speaker": "", "text": "", "choices": [{"text": "Ari did. He doesn't know it.", "reply": "No. He'd have told you it was a rowing song."}, {"text": "Nobody. I heard him at night.", "reply": "At night. Yes. He never could sleep without saying goodnight to all of them."}], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Ari is my sister's son. Three summers ago a light came down on the river at dawn, and lifted him out of his own canoe. He was in the middle of a verse.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "", "text": "His crew went down to the river's mouth, and lit a fire, so that he could find his way back. I've ordered them home four times. They send me back a fish.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She's holding the spear very tightly.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "So tell me the truth, boy, even if it's hard. Is he well?", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He sang all the way to Ek'chan. I couldn't hear out of this ear for two days.", "choices": [], "emotion": "Happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Something in the Queen's face breaks. Then she laughs, until she has to wipe her eyes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "That's him.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Queen Jaci, there's a vulture on his way to your lagoon. Carrasco.", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The laugh goes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I know. My eagles have counted his men. And I know what he wants. What do you want?", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca could say it nicely. He thinks about it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "The same thing.", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "All round the platform, the spears come up again.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "That stone has slept in our water since before my grandmother's grandmother. It never hurt anybody. Why should it leave, because strangers want it?", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I'm not asking you to give it to me. I'm asking who pays for it, if it stays.", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's very quiet.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We came past a village. He asked them the way eleven times. There's one roof left. And it wasn't even their stone.", "choices": [], "emotion": "Sad"}),
          ("L", {"kind": "Say", "speaker": "", "text": "We saw the smoke. ...Whose village?", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Moema's.", "choices": [], "emotion": "Sad", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The Queen shuts her eyes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Moema taught me to paddle.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "When she opens them, she's looking at Mateo.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "And this one came with the vulture.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Yes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "And now?", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He unbuckles his sword, and lays it on the boards at her feet.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I ate their fish, and I brought them fire. I won't ask your pardon. Let me stand in front of your lagoon.", "choices": [], "emotion": "Determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She doesn't answer him. She looks at Reyn.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "They say you watch him. What have you seen?", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn takes his time.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "He carried water until his hands bled. ...I'm still watching.", "choices": [], "emotion": "Serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The Queen pushes the sword back to Mateo with her foot.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Stand, then.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "", "text": "I promise you nothing about the stone, little prince. Get the vulture out of my water. Then ask me again.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "That's fair.", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He'll reach the lagoon tonight. He'll start at first light. He doesn't like deep water in the dark.", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then eat, and sleep. We leave before the sun does.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She stands up, and she's even taller than the spear.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Outsiders say my city doesn't exist. Good. Let the vulture find out that it does.", "choices": [], "name": "Queen Jaci"}),
      ]))

stage("9-7", "The Sacred Lagoon", 75, 1.45, [[IS, IS], [IS, IS, IH]], "",
      ("The Sacred Lagoon", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Before sunrise, a line of canoes slides between the flooded trees without a single torch. They have to reach the sacred lagoon before Carrasco gets the shard out of it. Nobody paddles hard enough to splash.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They push through one last curtain of roots, and there it is: a perfectly round lagoon, so still that the last stars are lying in it. One of the lights isn't a star. It's gold, and it's very far down.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "My mother brought me here when I was small. \"You may look,\" she said. \"You mustn't want.\"", "choices": [], "name": "Queen Jaci", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "An axe rings out. On the far shore, Carrasco's men have cut down a whole row of trees. They've tied them into rafts, and they're letting iron hooks down into the water on long ropes. Every time a hook goes in, the light shivers.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "How deep is it?", "choices": [], "emotion": "Awe", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Deeper than their ropes. But they've got more rope.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Crossbows on the left. They're watching the water, not the trees. So we go by the trees.", "choices": [], "emotion": "Serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn doesn't take his word for it. He looks for himself. It takes him a while.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "...He's right.", "choices": [], "emotion": "Serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Cut the ropes first!", "reply": "The ropes! Don't let them pull anything up!"}, {"text": "Stay together!", "reply": "Together! And quietly, until we can't be!"}]}),
      ]),
      ("The Sacred Lagoon", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The last rope slides into the water. The rafts drift apart, empty, turning slowly. On the shore, the men in iron boots are backing away.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "There's a crossbow bolt stuck in what's left of Tlachi's shield. Mateo looks at it. Then he looks at where he was standing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "That one was mine.", "choices": [], "emotion": "Surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "You were in front of me.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I cut you. On the bridge.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I know. It still itches.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo thinks about this. Then he bows to him, just a little, the way you bow to an equal.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the shore, the men have stopped backing away. They're all looking at a dead tree at the edge of the water. Somebody is sitting at the very top of it. He must have climbed up there in the night. And the men are starting to grin.", "choices": []}),
      ]))

stage("9-8", "Boss: Captain Carrasco", 76, 1.5, [[IS, IS], [CR]], "",
      ("Boss: Captain Carrasco", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The dead tree leans out over the lagoon, white as bone. Carrasco is sitting at the very top in his red coat, with his shoulders hunched, watching his men lose. He's been there the whole time. He shouts down, and Mateo translates.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He says thank you for coming. It saves him the walk.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He says the stone is his. The river is his. And the Queen can be his supper.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Tell him I'm old, and I'm tough, and he'll choke.", "choices": [], "name": "Queen Jaci", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo tells him. It takes a lot longer than it took her.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Carrasco stops laughing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "What did you say to him?", "choices": [], "emotion": "Surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I dare not repeat it.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The vulture comes down the tree head first, claw under claw, tearing off long strips of white bark, and jumps the last of the way. The ground shakes. He isn't looking at the stone any more. He's looking at Mateo.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He says my lord gave me a life. He's come to fetch it back.", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Tell him it's been paid for.", "choices": [], "emotion": "Determined", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Keep them off the lagoon!", "reply": "Nobody touches the water!"}, {"text": "Stand with Mateo!", "reply": "All of us! He's not taking anybody!"}]}),
      ]),
      ("Captain Carrasco", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Carrasco goes over backwards into the shallows, with his coat in ribbons. He looks round for his men. But in every tree round the lagoon, the harpy eagles are standing up on their branches, all at once, with their spears. His men are already running.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He drags himself out of the water, and goes up the bank in three great ugly hops. He climbs into the trees, and scrambles away, claw over claw, from branch to branch, until all that's left is a scrap of red cloth on a twig. From somewhere behind it, he shouts one last thing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "What did he say?", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "That this isn't finished.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "That's all he said?", "choices": [], "emotion": "Serious"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "No. But that's the part you need.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It gets quiet. The water goes still again. Then everybody looks at the Queen.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You said I should ask you again.", "choices": [], "emotion": "Serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "So ask.", "choices": [], "name": "Queen Jaci", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca looks at the light, a long way down. He doesn't ask.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "If we take it, does that go out?", "choices": [], "emotion": "Sad"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Yes.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...It's so beautiful.", "choices": [], "emotion": "Sad"}),
          ("L", {"kind": "Say", "speaker": "", "text": "\"You mustn't want.\" I've told every child in my city the same thing. And I've come here every week of my life, to look at it. I never once noticed that I wanted it, too.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Queen Jaci sets down her spear, takes off her pearls, and walks into the lagoon until the water closes over her head.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It takes a long time. Far down, the light begins to move. Then she comes up in the middle of the lagoon with the shard in both paws, and gold running down her arms like water.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "For longer than anyone remembers, it slept here, and harmed no one. Now it brings vultures to my rivers, and fire to my villages. You asked me who pays for it, if it stays. Not them. Not again. Take it a long way from here. And don't want it too much.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I promise. And if I forget, send Ari to shout at me.", "choices": [], "emotion": "Determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Behind her, the lagoon has gone dark. It's only water now. Nobody says so.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then the sun comes up over the trees, and shines straight down into it, all the way to the bottom. For a moment it looks as if nothing has been taken at all.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...Well. That's where it came from.", "choices": [], "name": "Queen Jaci"}),
      ]))

stage("9-9", "Ari Comes Upriver", 76, 1.0, [], "",
      ("Ari Comes Upriver", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Next morning, drums from downriver. Then singing, a lot of it, very loud. Round the bend comes a canoe so big it has its own painted eyes, twenty paddlers driving it, and in the stern, steering and roaring the song louder than all of them put together, a giant otter.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "WEAVER! Little prince! There you are!", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The canoe slams into the jetty. Ari leaps out and the whole jetty bounces.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "For a whole moon something's been tugging at my ribs. South, south, south, like a fishhook. And I said, Ari, that's the Weaver. They've gone and got lost at the bottom of the world, and they need a captain! So I paddled my little canoe all the way down the coast, and at the river mouth, there was a fire...", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "The thread! Master Yupanqui said! The ones the Weaver ties stay tied to...", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "Who are you? I love you already.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then Ari sees who is standing at the end of the jetty, and stops. His huge voice goes small.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "...Auntie.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Three summers. Three summers, nephew, and not one message.", "choices": [], "name": "Queen Jaci", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "There was a light! And a lake! And a merchant prince, and a race...", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Queen Jaci drops her spear and hugs him. It takes both her arms and most of his.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "And look, Auntie! My crew! They were at the river mouth with a fire going, three summers on. I told everyone they'd be fine. Didn't I say?", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "That night, Ari sings his crew's names, all twenty of them, the way he has every night in the north. This time they sing back.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the morning, Ari looks Mateo up and down.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "Who's the tiger?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Mateo.", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "The mockingbird's sword?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Was.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "Can you row?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "No.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "You'll learn! She takes thirty. Pick your... oh, just get in.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Sail them home, nephew. Then come back and tell me everything. Slowly.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Choice", "speaker": "ari", "text": "", "choices": [{"text": "How long to home?", "reply": "Down to the sea, up the coast, up the rivers. A moon, if we sing."}, {"text": "Welcome home, Ari.", "reply": "Home's a big word, Weaver. I've got two now."}]}),
      ]))

stage("9-10", "The Long Sail Home", 77, 1.5, [[RJ, TB], [TB, TB, SD]], "sea",
      ("The Long Sail Home", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Down the great river to the sea, so wide the far bank is only a rumour, then north along the coast for days and days. Things in the brown water bump the hull to see what it is. Ari's crew sings. Mateo learns to row. Badly.", "choices": []}),
      ]))

stage("9-11", "Home Waters", 77, 1.0, [], "home",
      ("Home Waters", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Dawn on the lake. The great canoe comes in across the water to Tonatitlan with twenty paddlers singing, and half the city comes down to the docks to see what on earth is making that noise. Mazātl pushes to the front.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Hands. Now.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca holds out his hands. Mazātl counts, out loud.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "...Ten. Good. Tlachi?", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Ten.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "I'm counting myself, thank you.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi stands on the dock with his mouth open, looking at the temples, the canals, the market, the crowds.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "It's bigger than the capital in the clouds. Don't tell the king I said so.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "council", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The council chamber. Tezca holds up the two new shards, and their light moves over the pillars. Itzel reaches for them; Balam lifts a hand.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "At dawn, with the whole council.", "choices": [], "name": "Balam", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam looks at the shards. Then at his son.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Brought him back, Great Chief.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Two stones. Two kingdoms at peace. ...You're late.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then Balam looks past them both, at the tiger standing at the back of the chamber in a dark coat.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Great Chief, he...", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "I know who he is.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam walks down the chamber until he is face to face with Mateo.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "You fought my son. Twice.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Lost. Twice.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then you know what he is.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Yes. That's why I'm here.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A long silence. Then Balam turns away.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Tlachi. Find him a room near yours.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "I'm already watching him, Great Chief.", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Something that might almost be a smile crosses Balam's face, and is gone.", "choices": []}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "steps", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Later, on the palace steps, Reyn falls in beside Tezca.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "On the river, you made a call and I didn't like it.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I know.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "You were right. I'll follow your calls from now on. Most of them.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Most of them?", "reply": "Only most?"}, {"text": "Thank you, Reyn.", "reply": "Thank you, Reyn. That means a lot."}]}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Don't let it go to your head, prince.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the foot of the steps, someone is waiting for them: Kanek, turning his tally book over in his hands. He isn't smiling.", "choices": []}),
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
        st = {"id": sid, "name": name, "chapter": 8, "level": level, "boss": boss,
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
    print("chapter 9 stages:", [s["id"] for s in new_stages])
    print("scenes added:", len(new_scenes), " enemies:", len(ENEMIES))


if __name__ == "__main__":
    main()
