"""The new campaign, Chapter 8: Intipacha (owner-approved script, 26 Dec 2026;
doc "Sunweaver Chapter VIII script", https://claude.ai/artifact/V64XDrcfPxaVhRv58JsMQM).

Adds Chapter 8's 19 stages (after Chapter 7, before the hidden trial stage), their scenes, their map places, the
Intipacha Warrior, the Ironshod War-Hound and the Caelum and Leoncio bosses. Run after campaign_ch7.py:

    python3 -I Tools/story/campaign_ch8.py

The first chapter that names Aldent, the Sable Crown and the Ironshod Company. Script lines as in campaign_ch1.py.
Running it again replaces Chapter 8 rather than adding it twice.
"""
import json, os, sys
import loans   # trial fighters: who the story puts in a fight, and who may be borrowed

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT

C, G, W, SD = "cinderbat", "gloommoth", "direwolf", "stormdrake"
RJ, TB, RW, DH, NM, HD = "reefjaw", "tidebreaker", "rootwyrm", "duskhorn", "nightmaw", "warhound_tracker"
IW, IH, CA, LE = "intipacha_warrior", "ironshod_hound", "boss_caelum_bound", "boss_leoncio"

ENEMIES = [
    {"id": IW, "name": "Intipacha Warrior", "element": "solar", "hpMul": 2.3, "atkMul": 1.55, "defMul": 1.35, "speed": 108, "boss": False, "tier": 10,
     "trait": "Sunder", "traitChance": 0.35, "traitPower": 0.25,
     "desc": "A guanaco slinger of the mountain kingdom in a red-and-white checked tunic. Loyal to a crown, but whose?",
     "art": "direwolf", "tint": [0.96, 0.84, 0.7]},
    {"id": IH, "name": "Ironshod War-Hound", "element": "ember", "hpMul": 2.2, "atkMul": 1.75, "defMul": 1.25, "speed": 118, "boss": False, "tier": 10,
     "trait": "TwinStrike", "traitChance": 0.4, "traitPower": 0.5,
     "desc": "An armoured hound of the Ironshod Company, its steel collar stamped with an iron boot.",
     "art": "warhound_tracker"},
    {"id": CA, "name": "Caelum, Threadbound", "element": "arcane", "hpMul": 8.4, "atkMul": 2.0, "defMul": 1.35, "speed": 124, "boss": True, "tier": 12,
     "hero": "caelum", "trait": "TwinStrike", "traitChance": 0.45, "traitPower": 0.5,
     "desc": "A charming duelist from a fallen court, held on a king's chain. He apologises for the rudeness, then draws."},
    {"id": LE, "name": "Leoncio, the War-Hound", "element": "ember", "hpMul": 9.0, "atkMul": 2.05, "defMul": 1.45, "speed": 112, "boss": True, "tier": 13,
     "trait": "Enrage", "traitChance": 1.0, "traitPower": 0.4,
     "desc": "Lord Aldent's war-hound lieutenant, paid a share like a soldier. Exposed, he turns on everyone.",
     "art": "warhound_tracker", "tint": [0.62, 0.56, 0.52]},
]

STAGES = []


def stage(sid, name, level, power, waves, place, intro=None, outro=None, boss=False):
    STAGES.append((sid, name, level, power, waves, place, intro, outro, boss))


def card(name, bg, text):
    return (name, bg, [("N", text)])


stage("8-1", "South by Sea", 59, 1.0, [], "home",
      ("South by Sea", "council", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "A few days later, the council chamber. Five shards on Itzel's cushion. Tzayul's copy of the last painting lies open on the floor.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Father. The next shard is there. South, across the sea, in the mountains that touch the clouds.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Huemac looks at the painting for a long time. There's a blanket folded on the seat beside him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...Go.", "choices": [], "name": "Huemac", "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "That's all?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "", "text": "That's all. And Tlachi goes with you. The guards can finish learning without him.", "choices": [], "name": "Huemac", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "My pack's been ready since Chalchapan, Great Chief.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Bring him back.", "choices": [], "name": "Huemac", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I always do.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "I'm coming too. Mountains need a scout.", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Reyn! When did you get back?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Last night. Cacamatl's steel soldiers have gone. All of them, down to the coast.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The east. I said so.", "choices": [], "name": "Yaotl", "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...Did you jump off any more roofs?", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "One.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "And I'm...", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Staying, fawn. There's a fever coming in from the coast. The healers need every pair of hands.", "choices": [], "name": "Itzel", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Stage", "speaker": "tezca_prince", "text": "", "emotion": "sad", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mazātl opens his mouth, and closes it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "...Then come back with all your fingers. I'll be counting.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "If you meet the one who sells the steel, bring me his name.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kanek is leaning on a pillar, as if he's always been there.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "I'll take you as far as the land gets narrow. After that, you walk. Boats don't climb mountains.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Choice", "speaker": "marrek", "text": "", "choices": [{"text": "What's the fee this time?", "reply": "I'll think of one. I always do."}, {"text": "Thank you, Kanek.", "reply": "Don't thank me. It makes me nervous."}]}),
      ]))

stage("8-2", "The Roadless Country", 60, 1.25, [[DH, G], [DH, DH, G]], "road",
      ("The Roadless Country", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "South by sea for many days, until the land narrows to a thin neck between two oceans. There Kanek puts them ashore.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Try not to die. You still owe me a favour.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Stage", "speaker": "marrek", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then there's only jungle. No road, no path, no village. Tlachi cuts the vines. The vines cut back.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "How far?", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Walk until it gets cold. Then walk up.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He stops, and puts up one hand.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "...And be quiet. We're in somebody's dinner.", "choices": [], "emotion": "serious"}),
      ]),
      ("The Roadless Country", "high_road", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "More days. The trees thin out. The air turns cold, and there isn't enough of it. Then the clouds open, and there they are: mountains behind mountains, white at the top.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "It's the painting. It's exactly the painting.", "choices": [], "emotion": "awe", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Did the painting... mention... the stairs?", "choices": [], "emotion": "frightened", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A road of cut stone climbs the mountainside in front of them, thousands of steps. Reyn isn't looking at it. He's looking at the valley below.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Smoke. A lot of it. That's not a village, prince. That's an army.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
      ]))

stage("8-3", "Wayra's Camp", 61, 1.0, [], "",
      ("Wayra's Camp", "general_tent", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Soldiers in red-and-white tunics stop the crew at spear-point. Thousands of tents, thousands of fires. They're marched to the biggest tent of all.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Inside, a young puma in a general's cap stands over a map. Beside him is a huge armoured mastiff with a scarred muzzle. And at the back sits a great bull in black and red, his horns tipped with gold, pulling on his gloves. There's a slim grey mockingbird at his shoulder.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca stops dead.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Prince Tezca. My lord said we would meet you somewhere unexpected. This is Lord Aldent, of the Sable Crown.", "choices": [], "name": "Neli", "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A small boy is bringing the bull a cup. His paws are shaking. One drop falls on the black glove.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The whole tent goes silent.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent puts the cup down. He speaks, slow and deep, in his own tongue. Neli gives them his words a moment later.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "What is your name?", "choices": [], "name": "Aldent", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "T-Tupo, lord.", "choices": [], "name": "Tupo", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "You were frightened, Tupo. That's all right. Frightened people make mistakes.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He wipes the boy's cheek with his thumb, very gently. Then he turns to the mastiff.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "His father is one of your spearmen. Have the father whipped. The boy will be careful now.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Those are my soldiers.", "choices": [], "name": "Wayra", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Of course they are.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Wayra looks at the map. He doesn't say anything else.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Now. The boy with my stones. Mateo tells me you fight well. He doesn't tell me everything. I have noticed.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He gets up. He's even bigger than he looked. He walks round Tezca, slowly, the way a buyer walks round a bale of cloth. His boots have nails in them. Each step clicks.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Huemac's son. You're smaller than I expected. Good shoulders. You don't look at the floor. I like that.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Click. Click.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Do you know what you have, little prince? I have walked through nine capitals. I've seen towers, and gold, and gardens. I have never seen anything like your city.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You've never been there.", "choices": [], "emotion": "angry", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "A city that floats on a lake. Three roads across the water, straight as spears. Sweet water carried in from the hills, over the heads of the fish. Sixty thousand people in one market, and not one of them shouting. Four hundred and twelve guards. Fewer at night.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca goes cold. Those aren't stories. Somebody has been counting.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "It's the heart, you see. Everything in this land runs to it: the salt, the maize, the roads, the prayers. Take forty other cities, and you have forty cities. Take that one, and the rest will come and kneel by themselves.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He stops in front of Tezca, and bends down until their eyes are level.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I won't burn it. I want you to know that. I would sooner cut off my own hand. It's the most beautiful thing I have ever wanted.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "They aren't your stones. And it isn't your city! You put people in chains!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Stage", "speaker": "tezca_prince", "text": "", "emotion": "angry", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Everything is mine eventually. I am only early. Now sit down. You are a prince, so I will explain it to you once.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Where I was born, there were a hundred little kings, and they burned each other's fields for a hundred years. I buried two brothers before I could shave. Then one man took all of it, every crown, and the burning stopped. Children slept. I have never forgotten that.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Say", "speaker": "", "text": "You have forty cities here, and forty wars. I will make it one city, and no wars. Some people will wear chains. And then, one day, nobody will remember that there was ever anything to fight about.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You sold them the steel! You're the one making them fight!", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Naturally. It's quicker.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "His eyes move past Tezca, and reach the Weaver, and stop. For the first time, he looks interested.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Ah. So that is what came out of the stone. My family has one old page about a creature like you. A hand from the other side of the door.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi steps in front of the Weaver. The bull talks over his head, quite kindly.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Has anybody told you that the door opens both ways?", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody answers. Tezca looks at the Weaver, and then quickly away.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...No. I see that they haven't.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca turns to Neli. Not to the bull. To her.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Ix Kanul kept your brushes. They're waiting for you.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Neli's face doesn't move. But her fingers do, just once, as if they were holding one.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent sees it. He says something to her, short and soft. She opens her mouth, and nothing comes out. He waits, like a patient teacher.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "My lord says... he says I should tell you what I cost.", "choices": [], "name": "Neli", "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Her voice is perfectly even.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "He says I was a gift. He says that nobody asked for anything in return.", "choices": [], "name": "Neli", "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody in the tent can look at her.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "So here is my offer. Give me the stones, and your father keeps his lake. Refuse, and I will take them out of his hands. And then the hands.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Tezca, don't answer him.", "reply": "I wasn't going to."}, {"text": "Tell him no.", "reply": "No."}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent straightens up. He doesn't seem angry. He seems like somebody crossing something off a list.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I have priests to visit in the north. Leoncio. The prince is your share.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "stride", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He walks out. Neli follows him. At the edge of the tent she stops, for half a breath, with her back to them.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...Were they clean? The brushes?", "choices": [], "name": "Neli", "emotion": "sad"}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "fade", "choices": [], "name": "Neli"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She's gone before Tezca can answer.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I don't know who you are, little prince, and I don't care. In a few days I take my brother's city. Stay out of my way.", "choices": [], "name": "Wayra"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Let them go, general. The mountains are dangerous at night.", "choices": [], "name": "Leoncio", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The mastiff grins. It isn't a nice grin.", "choices": []}),
      ]))

stage("8-4", "Leoncio's Hounds", 62, 1.25, [[IH, IH], [IH, IH, HD]], "",
      ("Leoncio's Hounds", "night_ridge", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night, on the stone road above the camp. The moon keeps slipping behind the clouds, and the steps are wet.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Aldent. His name is Aldent. I've got what Xico asked for.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Good. Now live long enough to tell him. Listen.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Claws, on stone. A lot of them. War-hounds come up out of the dark in steel collars, and on every collar is the mark of an iron boot.", "choices": []}),
      ]),
      ("Leoncio's Hounds", "high_road", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Dawn. The crew is bandaging bites when a tall llama in a red-and-cream tunic comes running down the steps, a long knotted cord swinging from his belt. He sees the blood, and stops.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Hounds. I heard them from the third bridge. Sit.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He kneels down by Tlachi, washes the bite with water from his gourd, and winds a clean strip of cloth round it, quick and tight.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "You've done that before.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "The road bites too.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Thank you. I'm Tezca, from Tonatitlan, in the north.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Kusi. I run this road. I carry the messages. Where are you going?", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "To the king. There's a shard in these mountains, and we have to find it before Lord Aldent does.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Left at the third bridge, right at the singing rock. You'll fall off something. I'd better come.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Why would you help us?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Stage", "speaker": "hector", "text": "", "emotion": "serious", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi looks down at the army. The smile goes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "King Rumi and Prince Wayra are brothers. In a few days they're going to kill each other. That war-hound writes to both of them. I've carried the messages. I tried to tell them. Nobody listens to a runner.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks at Tezca.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "They might listen to a prince.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "kusi", "text": "", "choices": [{"text": "Come with us, Kusi.", "reply": "I was hoping you'd say that. I'd already started."}, {"text": "Can you fight?", "reply": "No. But I'm very hard to catch."}]}),
      ]))

stage("8-5", "The Great Road", 63, 1.25, [[W, NM], [W, NM, NM]], "",
      ("The Great Road", "high_road", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Noon, on the great road. Stone steps climb the mountainside, with potato terraces falling away on both sides. Kusi walks in front, counting under his breath. Tezca walks at the back.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He hasn't eaten. He's holding his own wrist, because his hand won't stop shaking.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "You should have some bread, young lord.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I'm not hungry.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "It's very... flat. The bread.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody knows what to do with that. Tlachi looks to Reyn for help.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "He was only a bull. I've been chased by worse.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He knew how many guards we have. He wiped that boy's face, and then he... and he was kind about it, Reyn. He was kind the whole time.", "choices": [], "emotion": "frightened"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "His voice cracks.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I shouted at him. He didn't even mind. It was like shouting at the weather.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They all stop walking. Even Kusi.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I thought when I finally saw him I'd be angry. I'm not. I'm just scared. My father's scared too, and I didn't... I don't know what to do.", "choices": [], "emotion": "teary"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody has an answer. Then Kusi points at a great bare cliff on the other side of the valley.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "That's the singing rock. Runners stop here when a road gets too heavy. You shout the thing you're afraid of. The mountain gives it back smaller.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "That's silly.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "ALDENT HAS STUPID CLOTHES!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Everybody stares at him. Across the valley, the mountain says it back: stupid clothes... stupid clothes... clothes...", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "...Well, he does.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca makes a noise. It takes them a moment to realise he's laughing.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn cups his paws round his mouth.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "YOUR BOOTS CLICK!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "NOBODY LIKES YOUR DOG!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "...like your dog... your dog... dog...", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca wipes his eyes, climbs up on the wall, and fills his chest.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "YOU CAN'T HAVE MY CITY!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Stage", "speaker": "reyn", "text": "", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The mountain takes it, and turns it over, and gives it back. Can't have my city... my city... my city...", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It doesn't sound smaller at all. He listens until it's gone. His hand has stopped shaking.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...Is there any of that bread left?", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Porters come running down the road toward them. They've dropped their baskets.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Porters don't run. Not ever. Something's behind them.", "choices": [], "emotion": "serious"}),
      ]),
      ("The Great Road", "high_road", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "They rest on a wall, with their legs hanging over the clouds.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "When the old king died, he left one crown and two sons. Rumi's the older one. Wayra's the better soldier. When they were small they used to race me down these steps. Wayra always won. Rumi always said he'd let him.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What happened to them?", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Somebody told each of them that the other one was laughing at him.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The others start walking again. Tezca waits for the Weaver.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What he said, in the tent. About the door. ...Never mind.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "What about the door?", "reply": "Nothing. Mind the step."}, {"text": "I'm not going anywhere.", "reply": "...You can't know that. But thank you."}]}),
      ]))

stage("8-6", "The Rope Bridges", 63, 1.25, [[C, C], [C, SD]], "",
      ("The Rope Bridges", "great_bridge", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "A bridge of woven grass, swaying over a gorge so deep that the river is a thread. Kusi crosses at a run. Tlachi crosses with his eyes shut.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Halfway over, somebody is already sitting on the edge: a raccoon in a mask, swinging his feet over the drop, reading somebody else's letter.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "\"To Tezca, wherever he's got to.\" That's you, isn't it? Nineteen days I've been walking. And that's the only address they gave me.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Mapach?!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "Sign here. And here. And you might want to duck.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Wings. Something comes up out of the gorge, screaming.", "choices": []}),
      ]),
      ("The Rope Bridges", "runners_hut", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night, in a runners' hut by the road. A small fire. Mapach tips his bag out on the floor.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Nineteen days? I'd have done it in twelve.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "I use rooftops.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "There aren't any rooftops on a mountain.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "...That's why it took nineteen.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi picks up one of the letters, and turns it upside down.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "We use knots. How do you get words out of this?", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "You don't get words. You get pictures, and they tell you the rest. See the footprints? That's a road. The curl by his mouth means he's talking. Two curls, he's talking too much. That's you.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "And this bit?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "A little jaguar with a rising sun. That's the prince's name. Then footprints, going up, and up... and then they just stop. Because nobody at home knew where you'd be.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It goes quiet round the fire.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Who taught you?", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "An old scribe. I was fourteen, and new in the city, and I didn't know anybody. He couldn't pay me in beans, so he paid me in lessons. He said a messenger who can't read is only feet.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "There's a cloak from Ollin, with a note pinned to it. Tezca reads it out.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "\"You forgot this. It's cold up there. Write back. WRITE BACK.\"", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Stage", "speaker": "tezca_prince", "text": "", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "There's a drawing from Tochin: everybody in the crew, in a row, with a tick beside each one who's home. Four of them don't have a tick yet.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "\"I check my list every night.\"", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi folds it up very small, and puts it inside his armour.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The last one has the Great Chief's seal on it. Tezca opens it slowly. There's one line.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "\"The house is very quiet.\"", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He reads it again. He doesn't say anything. Reyn puts another stick on the fire, and nobody looks at Tezca for a while.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mapach is shaking out the empty bag. One more letter falls out of the lining. He picks it up to read the address, and stops.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "...This one's for me.", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What does it say?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "\"To the raccoon who's carrying this. Thank you. It's a long way. Come home with them. There's soup.\" It's from the kitchen. They all signed it.", "choices": [], "emotion": "teary"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He reads it a second time. Then he turns round and looks at the wall.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "Very dusty, these mountains.", "choices": [], "emotion": "teary"}),
      ]))

stage("8-7", "Rumi's Capital", 64, 1.3, [[IW, IW], [IW, IW, IW]], "",
      ("Rumi's Capital", "cloud_city", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The road climbs over one last pass, and there it is: a city of fitted stone on a mountaintop, so high that clouds drift through its streets. There's gold on the temple walls, and a great sun over the palace gate.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "I take it back. There are rooftops.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the gate, warriors in red-and-white tunics level their spears.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Runner of the road! I have visitors from the north, with a warning for the king. Friends!", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A voice comes from the tower above the gate, proud and cold.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Friends of my brother, you mean. They were seen coming out of his tent.", "choices": [], "name": "Rumi", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We were prisoners in his tent!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Take them!", "choices": [], "name": "Rumi"}),
      ]),
      ("Rumi's Capital", "cloud_city", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The guards fall back through the gate, up the palace terraces, past fountains fed by melted snow.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "We didn't come here to fight his guards.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I know. But we have to get close enough for him to hear us.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "He used to listen. He used to come down to the road and ask us how our feet were.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
      ]))

stage("8-8", "Caelum", 65, 1.35, [[CA]], "",
      ("Caelum", "cloud_throne", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The throne room. On a stone seat sits an older puma with a fringe of red wool across his brow. He looks as if he hasn't slept for a month. On his chest, set in a disc of gold, a shard is glowing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Your Majesty. It's me. You know me.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "I thought I did.", "choices": [], "name": "Rumi", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He doesn't look at them while he talks. He looks at the window, and the road below it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Every night I hear them down there. My own brother's drums. My father died holding both our hands. He said, \"Look after your brother.\" And then he was gone, and I have never known which one of us he was talking to.", "choices": [], "name": "Rumi"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Great King, somebody is lying to you both...", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Everybody is lying to me. My captains. My priests. My runners. I went to the stone, and I asked it for one person who wouldn't. And it sent me him.", "choices": [], "name": "Rumi"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In front of the throne stands a snow leopard in a long dark coat, a slim sword at his hip, and a small silver pin at his throat. He's smiling. The smile doesn't move at all, not even when he blinks. A thread of light runs from his chest to the shard.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "He never sleeps. He never leaves. Champion. Show them out.", "choices": [], "name": "Rumi"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The snow leopard bows, deep and elegant, as if he were asking them to dance.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "Forgive the rudeness. I'm not quite myself.", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "This one's in a coat as well. Nobody laugh.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He walks toward them. One, two, three. One, two, three. His boots tap it out on the stone, and his free hand is held out, as if somebody were holding it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "It's the stone on the king. If somebody took it off him...", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He's your king, Kusi. You don't have to be the one.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Yes, I do. He'd only be angry with a stranger. With me, he might be sorry.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Choice", "speaker": "kusi", "text": "", "choices": [{"text": "Kusi, go for the shard!", "reply": "Going!"}, {"text": "Everyone, hold the leopard!", "reply": "Hold him! I'll do the running!"}]}),
      ]),
      ("Caelum", "cloud_throne", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "He should have fallen by now. Anybody would. But the thread won't let him. Every time his knees give way, it pulls him up again, a little faster than before.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn's blade is on the far side of the room. Mapach is on the floor, with one arm folded under him. Tezca swings, and the leopard isn't there. He's behind him. One, two, three.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi is three steps from the throne when a guard's spear comes down in front of him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Finish it!", "choices": [], "name": "Rumi", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He closes his fist round the shard. The thread of light snaps tight, and the slim sword comes up toward Tezca's heart.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It stops on Tlachi's shield. The shield splits from top to bottom. Tlachi stays where he is, with half a shield and the point of a sword at his throat.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "Do move. Please. I would so hate to.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "No.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "Everyone moves. When I smile at them, they always move.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "He's behind me.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "For the first time, the smile slips. His arm is shaking. He's holding the sword back with everything he has, and he's losing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "Then whoever is going to be clever... be clever now.", "choices": [], "emotion": "frightened"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi goes under the spear, on his knees, and slides. He comes up behind the throne with one hand on the gold disc. The king grabs his wrist. For a moment they look at each other.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Kusi. Don't.", "choices": [], "name": "Rumi"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "I'm sorry.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He pulls. The disc flies, end over end, to the Weaver. The Weaver presses the shard against the thread, and it breaks with a sound like a small copper bell.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The sword drops. The smile goes out like a torch. What's left is a much nicer face, and a very tired one.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "...What a terribly beautiful place to have been a prisoner.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He sits down on the steps of the throne, all at once. His fingers find the silver pin at his throat, and hold on to it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "We had a house with forty windows. My father laughed at the wrong man's hat, and one by one the invitations stopped. By spring they'd carried out the chairs. My mother wore this to breakfast every morning, so that nobody would notice the rest was gone. \"Smile, darling,\" she said. \"As long as you're smiling, they can't see.\"", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Did it work?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "Beautifully. Nobody has seen me since I was nine.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks up at Tlachi, at the split shield, and the scratch on his throat.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "You were frightened. And you let me see it. You're the honest one. Don't lose it. You've no idea how rare it is.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Light is rising round him, like mountain mist.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "Oh, I'm leaving. How rude. Would somebody hum something? Quickly?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody knows what to hum. Then Tlachi, staring very hard at the floor, hums the rowing song that Ari sings. Badly.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "caelum", "text": "", "exit": "light", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The snow leopard closes his eyes, and gets up, and holds out his hand to nobody. One, two, three. One, two, three. And he's gone.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's very quiet. The Weaver puts the gold disc into Kusi's hands. Kusi walks to the throne, slowly, for once in his life. He kneels, and holds it out.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Your Majesty. Your stone. I only borrowed it.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Rumi snatches it back. His paws are shaking.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Eight years you've carried my messages. I asked for one person who wouldn't lie to me. It should have been you.", "choices": [], "name": "Rumi"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "It was. Read them again. Please. All of them.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "For a moment, it looks as if the king might answer. Then his face closes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Guards. The tower.", "choices": [], "name": "Rumi"}),
      ]))

stage("8-9", "The Cord-Keeper", 66, 1.0, [], "",
      ("The Cord-Keeper", "cord_tower", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night, in a cell at the top of the cord-keepers' tower. Thousands of knotted cords hang from the rafters, like the roots of a forest. A bar scrapes back, the cloth over the doorway lifts, and an old condor comes in, bent and slow, with a torch in one claw.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Master Yupanqui!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Kusi. I taught you to tie knots. Not to steal from kings.", "choices": [], "name": "Yupanqui", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "I tied a good one this time.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The old condor holds his torch up to the Weaver, and goes very still.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...There you are.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You know the Weaver?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "We have a cord about someone like this. It's older than the city. Look.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He lifts the torch. For a moment, in its light, the Weaver sees them: threads, as thin as spider silk. One runs from the Weaver's own chest to Tezca's. Others go out of the window into the night, toward an old teacher, a warrior, a panther, a lion, a snow leopard.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "When the Sunstone calls somebody, it ties a thread to their heart. Pull that thread tight, and it's a chain. But the Weaver comes from outside. They can see the threads. They can cut them, and tie them again, gently. That's all a weaver is. Somebody who doesn't pull.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You said somebody like this. There was another one?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "", "text": "One. A very long time ago. Sit down. This is the oldest cord in the tower. Kusi, tell them what it says.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi takes it. Its knots have gone grey. He looks at it for a long time, and his ears go down.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "...I can't. I've never been able to read the old ones, Master. I just nod.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Say", "speaker": "", "text": "I know. You nod beautifully.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He takes it back, kindly, and runs it through his claws.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The jaguar people carved the Sunstone. But they didn't make what it's carved from. The cord says it was cut out of the sun itself, and that the gods gave it.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Why? What was it for?", "choices": [], "emotion": "awe"}),
          ("L", {"kind": "Say", "speaker": "", "text": "There is a knot there that I have never been able to open. Sixty years I've tried. Why it was given, and what for, is beyond my understanding. I only know what came after.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "", "text": "There was a young priest of the jaguar people. He was lonely, and he woke the stone, and somebody stepped out. They became friends. The best of friends.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca has stopped breathing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then the rulers wanted more heroes. And more. And the heroes got tired, and wanted to go home. So the rulers told the Weaver: pull the threads tight. And the Weaver said no.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "What did they do?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "They tried to take the Weaver's hands. So the Weaver asked the priests for one last thing. Break it. The priests held the hammers. But the Weaver was the one who asked.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "", "text": "When the stone breaks, the door closes. A person has to choose which side to be on. The Weaver went home. The young priest stayed. He picked up the heart of the stone, and his jade sword, and he walked north until he found a lake. And he made a law. Never wake it.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...That's my family's law.", "choices": [], "emotion": "awe"}),
          ("L", {"kind": "Say", "speaker": "", "text": "People think it was made out of fear. The cord says it was made out of two things. One was power. He had watched good rulers, who only wanted to keep their people safe, ask for a little more, and a little more, until there were chains. The stone didn't do that to them. Wanting did.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "And the other one?", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Grief. He didn't want anybody, ever again, to have to say that goodbye.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody speaks. The cords turn slowly in the dark. Tezca is looking at his own hands.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Lord Aldent said the door opens both ways.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "", "text": "It does. And now you know why he said it to you. Think, little prince. With one shard he can call one hero. With all eight in the Sunstone, and his hand on it, he can call anyone. As many as he likes. Every one of them already in chains. An army that never sleeps, and never says no.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "And only a Weaver can break a chain.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "So he doesn't need to kill your friend. He only needs to send your friend home.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca's hand has found the Weaver's sleeve. He doesn't seem to know it's there.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "I'm not leaving you.", "reply": "...That's what the first one said, I expect."}, {"text": "Then we don't let him near it.", "reply": "No. We don't. ...We don't."}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The old condor lays one claw on the thread between them. It hums, very softly.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I'll tell you what I tell my runners. A thread can go slack. That isn't the same as cut. Remember it. There may be a day when you need to.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He takes two newer cords from his robe.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Now. The other reason I climbed all these stairs. These came through my tower in the same moon, both from the war-hound. One went to the king. One went to the general. These ones you can read, Kusi.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi runs the first cord through his fingers, and then the second. He stops. He goes back to the first.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "It's the same message.", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Two brothers. One lie. And at dawn, both armies meet on the great bridge.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "And the shards? Does the old cord say where they went?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Two of them came over the sea with one of the priests.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "The painting only showed one.", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The painter stayed at home. The one who tied this cord was on the boat. One stayed in these mountains. The other went down the rivers, east, to the people of the great water.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then that's the next one.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The old condor unties the cord that holds the bar across the doorway.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "A cord-keeper ties more than messages. Go. And Kusi... read those two out loud. Loud enough for both sides.", "choices": [], "name": "Yupanqui"}),
      ]))

stage("8-10", "The Bridge Between Armies", 66, 1.35, [[IW, IH], [IW, IH, IW]], "",
      ("The Bridge Between Armies", "cloud_city_night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Down from the tower before dawn. The city is awake already. In every doorway, somebody is saying goodbye.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "An old woman ties a red thread round her grandson's wrist. He's about Tochin's age, and his helmet is too big. Children pass stones up to the wall, hand to hand, in a long line. Nobody is crying. That's the worst part.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "That's Asto. He bakes the bread. That's Illa, she teaches the little ones. They aren't soldiers. The soldiers are all on the other side, with Wayra.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What happens if the bridge falls?", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "It's the only road up. Everything comes over it: the potatoes, the salt, the firewood. If the bridge goes, nobody has to burn the city. We'd just sit up here in the clouds, and wait for winter.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "And if Wayra loses?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Then nobody's left to bring in the harvest. Those are farmers down there. Eleven valleys of them. They left the fields standing.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He stops. A long way below, the drums have started.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "My mother's in the third valley.", "choices": [], "emotion": "frightened"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Hounds, on the road ahead. Leoncio doesn't want anybody getting there in time.", "choices": []}),
      ]),
      ("The Bridge Between Armies", "great_bridge", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Dawn. The great bridge is one long span of rope, hung over a gorge full of cloud. On one side stand the king's bakers and teachers and old men, holding slings. On the other stands Prince Wayra's army, rank behind rank, right back to the edge of the sky.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Here and there, somebody on one side sees somebody he knows on the other. A hand goes up to wave. Then it comes down again.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the middle, on the planks, Leoncio walks up and down like a dog between two butchers.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A horn sounds. Four thousand slings begin to turn. It sounds like a storm coming.", "choices": []}),
          ("L", {"kind": "Picture", "label": "cg_15_great_bridge"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Six people walk out onto the bridge, and stop in the middle.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The little prince! I told you to stay out of my way! Get off the bridge!", "choices": [], "name": "Wayra", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "NO!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Somebody's hand slips. A single stone comes out of the grey air, and hits him above the eye. His head snaps back. There's blood on his face.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi has half a shield. He holds up the half. Tezca puts a hand on his arm, and moves it down.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He doesn't step back. Slowly, on both sides, the slings stop turning.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I'm in your way. Both of you. And I'm not moving until you've heard this. Kusi. Read them.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi has carried other people's words up and down this road for eight years. Nobody has ever stopped to listen. Now there are nine thousand people, and you could hear a feather land.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "To the king! \"Your brother is coming to burn your city! Take my steel, and strike first!\"", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "To the general! \"Your brother has chained a demon! It will eat your valleys! Take my steel, and strike first!\"", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It goes down both sides of the gorge, and comes back. Strike first... strike first... first...", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Same moon. Same paw. Same hound.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the army's side, a spearman lowers his spear. He moves as if his back hurts. A small boy is holding on to his tunic. It's Tupo.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "They told us there was a demon, my prince. That's why we left the harvest.", "choices": [], "name": "Spearman", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "...Wayra. Did you come to burn my city?", "choices": [], "name": "Rumi", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "I came to save it. From you. I thought... Rumi, I thought it had already eaten you.", "choices": [], "name": "Wayra"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody on either side makes a sound.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "There's one man doing this to all of us. City by city. He told me so himself. I asked him why he makes us fight, and he said it was quicker.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He wipes the blood out of his eye, so that he can see them both.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "If you throw that next stone, he wins, and he isn't even here. He's gone north already. He didn't think you were worth watching.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Look at each other, not at us.", "reply": "You heard the Weaver. Look at him. He's your brother."}, {"text": "Look at the hound.", "reply": "Look at him. He's the only one here who was smiling."}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the planks, Leoncio has stopped walking. His grin is gone.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Clever little prince. My lord said you were my share.", "choices": [], "name": "Leoncio", "enter": "fade", "at": "centerleft"}),
      ]))

stage("8-11", "Leoncio", 67, 1.4, [[IH, IH], [LE]], "",
      ("Leoncio", "great_bridge", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The mastiff throws back his head and howls. War-hounds pour onto the bridge from both ends, and into both armies at once.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Two halves, or nothing. It's all the same to my lord.", "choices": [], "name": "Leoncio", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Weaver! Behind me!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "The bridge won't hold all of them!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Stop Leoncio, and we stop the hounds!", "reply": "Together, then!"}, {"text": "Hold the bridge!", "reply": "Holding!"}]}),
      ]),
      ("Leoncio", "great_bridge", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The mastiff goes down on one knee, his armour split open. He looks up at Tezca, and grins. Then he brings his axe down on the great rope beside him.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The rope goes with a crack like thunder. The whole bridge drops on one side. Planks spin away into the cloud, and nobody hears them land.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the king's side, the broken end is whipping across the stones. Rumi throws himself on it. It drags him toward the edge, on his knees, with his crown gone.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Another pair of hands closes over his.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "You always let GO!", "choices": [], "name": "Wayra", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "I LET you WIN!", "choices": [], "name": "Rumi", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "And then there are more hands. The baker. The teacher. A spearman with a bad back. Farmers and old men and soldiers, one behind the other, all the way back to the gate, on one rope.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi runs out along the last cable with nothing under him but sky. He catches the other end. His fingers fly.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "It's only a very! Big! KNOT!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It holds.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Under the bridge, something growls. Leoncio is hanging over the drop by one paw. Tlachi is flat on the planks with both hands on his collar. The mastiff weighs three of him, and he's sliding.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Let go, boy. I would.", "choices": [], "name": "Leoncio", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I know you would.", "choices": [], "emotion": "determined", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn grabs Tlachi's legs. It isn't enough. They're all sliding now.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then somebody kneels down beside them, slowly, because it hurts. It's Tupo's father. He looks at the hound who had him whipped. He looks for quite a long time.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He reaches down, and takes hold, and pulls.", "choices": []}),
      ]))

stage("8-12", "Peace", 68, 1.0, [], "",
      ("Peace", "cloud_throne", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Three days later the throne room is full, and nobody is standing in the right place. Bakers are sitting with captains. Rumi is on the steps, not on the seat, with his hands bandaged. So are Wayra's.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Our father died holding both our hands. He said, \"Look after your brother.\" I never knew which one of us he meant.", "choices": [], "name": "Rumi", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Wayra looks at his bandages.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...He said it to me, too.", "choices": [], "name": "Wayra", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It takes a while before either of them can say anything else.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I keep the crown. He keeps the army. Together, we keep the kingdom. ...Little prince. How did you know to stand in the middle?", "choices": [], "name": "Rumi"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "My father says a ruler keeps his people safe. I think it's more than that. I think a ruler keeps them together.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Rumi lifts the gold disc from his chest, and holds it out.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I asked this stone for one honest friend. I had a whole road full of them, and I never looked. Take it, before it gives anybody else what they ask for.", "choices": [], "name": "Rumi"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Thank you, Great King.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "", "text": "If you ever need an army, send a runner. The great road runs both ways.", "choices": [], "name": "Wayra"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "And Leoncio?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The hound's in the tower. Tupo's father brings him his dinner. He says he likes to look him in the eye.", "choices": [], "name": "Wayra"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "There's shouting at the door. A small, round llama with a pot under one arm is pushing past two guards.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "EIGHT YEARS! Eight years you run past my door, and you never once STOP!", "choices": [], "name": "Kusi's Mother", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Mama! I was carrying messages!", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Carry this.", "choices": [], "name": "Kusi's Mother"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's soup. She looks at his torn fingers, and at the crew, and at the bag he has already packed and tried to hide behind a pillar. She sighs.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The harvest's coming in. All of them, the soldiers too. They're hopeless. ...Where is it this time?", "choices": [], "name": "Kusi's Mother"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "East. Down the rivers. All the way to the big water. Nobody's run it in a hundred years.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She pulls his tunic straight, and ties one small red knot in the end of his cord.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "That one says \"come home\". You can read that one, I hope.", "choices": [], "name": "Kusi's Mother"}),
          ("L", {"kind": "Choice", "speaker": "", "text": "", "choices": [{"text": "We'll look after him.", "reply": "He'll talk. Let him. It means he's happy."}, {"text": "Thank you for the soup.", "reply": "You're too thin. All of you. Even the raccoon."}], "name": "Kusi's Mother"}),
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
        st = {"id": sid, "name": name, "chapter": 7, "level": level, "boss": boss,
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
    print("chapter 8 stages:", [s["id"] for s in new_stages])
    print("scenes added:", len(new_scenes), " enemies:", len(ENEMIES))


if __name__ == "__main__":
    main()
