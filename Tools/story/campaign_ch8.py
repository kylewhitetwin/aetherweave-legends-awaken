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
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam looks at the painting for a long time. There's a blanket folded on the seat beside him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...Go.", "choices": [], "name": "Balam", "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "That's all?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "", "text": "That's all. And Tlachi goes with you. The guards can finish learning without him.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "My pack's been ready since Chalchapan, Great Chief.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Bring him back.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I always do.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "I'm coming too. Mountains need a scout.", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "And I'm...", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Staying, fawn. There's a fever coming in from the coast. The healers need every pair of hands.", "choices": [], "name": "Itzel", "enter": "fade", "at": "left"}),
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
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then there's only jungle. No road, no path, no village. Tlachi cuts the vines. The vines cut back.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "How far?", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Walk until it gets cold. Then walk up.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He stops, and puts up one hand.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "...And be quiet. We're in somebody's dinner.", "choices": [], "emotion": "serious"}),
      ]),
      ("The Roadless Country", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "More days. The trees thin out. The air turns cold, and there isn't enough of it. Then the clouds open, and there they are: mountains behind mountains, white at the top.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "It's the painting. It's exactly the painting.", "choices": [], "emotion": "awe", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Did the painting... mention... the stairs?", "choices": [], "emotion": "frightened", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A road of cut stone climbs the mountainside in front of them, thousands of steps. Reyn isn't looking at it. He's looking at the valley below.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Smoke. A lot of it. That's not a village, prince. That's an army.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
      ]))

stage("8-3", "Wayra's Camp", 61, 1.0, [], "",
      ("Wayra's Camp", "camp", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The great road at last: wide stone steps cut into the mountainside, and across the valley below it, an army. Thousands of tents, red-and-white banners, cooking fires. Soldiers in checked tunics stop the crew at spear-point and march them to the biggest tent.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Inside, a young puma in a general's feathered cap stands over a map. Beside him, a huge armoured mastiff with a scarred muzzle. And at the back of the tent, putting on his gloves as if he is just leaving, a great bull in black and silver, horns capped with steel. At his shoulder stands a slim grey mockingbird.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca stops dead.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Prince Tezca. My lord said we would meet you somewhere unexpected. This is Lord Aldent, of the Sable Crown.", "choices": [], "name": "Neli", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The bull speaks in his own tongue, slow and deep. Tezca knows that voice: Neli used it across the water at Chalchapan. A beat behind him, Neli gives his words in theirs.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The boy with my stones. Mateo tells me you fight well. He doesn't tell me everything. I have noticed.", "choices": [], "name": "Aldent", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "They aren't your stones.", "choices": [], "emotion": "angry", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Everything is mine eventually, prince. I am only early.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You chained a warrior to a lord's wrist. A panther in a cellar. A prince in a harbour.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "", "text": "And they served. Which is more than most men do.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks Tezca over, slowly, the way a buyer looks over a horse. When he speaks again his voice is warm.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Look at you. Fifteen, and you have crossed half the world, freed my servants, turned a king's own heir against him. I could use a prince like that. Come with me. I will give you more than a lake. I will give you a crown that reaches the sea.", "choices": [], "name": "Aldent", "emotion": "happy"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Tezca, don't answer him.", "reply": "I wasn't going to."}, {"text": "Tell him no.", "reply": "No."}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The warmth goes out of the bull's face all at once. His voice does not rise.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then hear my other offer. Give me the stones, all of them, and your father keeps his lake. Refuse, and I will take them from his hands. And the hands too.", "choices": [], "name": "Aldent", "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Neli's voice catches on the last words. She says them anyway.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent finishes with his gloves.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I have priests to visit in the north. Leoncio.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The mastiff straightens.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The boy is your share.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He walks out past them. Neli follows. At the tent flap she pauses, as if she might look back at Tezca. She doesn't.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "stride", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "walk", "choices": [], "name": "Neli"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The young puma has watched all of it with his arms folded.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I don't know who you are, little prince, and I don't care. I am Wayra, and in a few days I take my brother's capital. Stay out of my way.", "choices": [], "name": "Wayra", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Let them go, general. The mountains are dangerous at night.", "choices": [], "name": "Leoncio", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The mastiff grins. It is not a nice grin.", "choices": []}),
      ]))

stage("8-4", "Leoncio's Hounds", 62, 1.25, [[IH, IH], [IH, IH, HD]], "",
      ("Leoncio's Hounds", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The mountains are dangerous at night. Armoured war-hounds come out of the dark on the road below the camp, steel collars stamped with an iron boot: the same mark as on the steel crates in Tlaxcatlan and Chalchapan. The mark of the Ironshod Company.", "choices": []}),
      ]),
      ("Leoncio's Hounds", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Dawn on the great road. The crew is bandaging bites when a tall llama in a red-and-cream tunic comes running down the steps, a long knotted cord swinging from his belt, and nearly runs straight into Tlachi.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Sorry! Sorry. Morning! Was that the hounds? That was the hounds. I heard them from the third bridge. You're not from the army. You're not from the capital. You're not from anywhere I know, and I know everywhere the road goes.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We're from Tonatitlan. In the north.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "North of the north? Wonderful. Kusi. I run the road. Messages, mostly. Sometimes soup. I'm carrying a cord for the king from the general, which I shouldn't tell you, so I haven't.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "He talks a lot.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "I do! It saves time. Where are you going?", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "The capital. To King Rumi.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Then you need me. Left at the third bridge, right at the singing rock. I could run it asleep. You can't. You'd fall off something.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "And why would you help us?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi looks back up the road toward the army camp, and for a moment he isn't smiling.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Because the two brothers are about to fight over a crown, and the war-hound is in both their ears, and nobody listens to runners. Maybe they'll listen to a prince.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "kusi", "text": "", "choices": [{"text": "Welcome aboard, Kusi.", "reply": "Aboard! Like a boat! I've never been on a boat. Tell me everything."}, {"text": "Can you fight?", "reply": "I can tie a knot that closes a wound. That's better."}]}),
      ]))

stage("8-5", "The Great Road", 63, 1.25, [[W, NM], [W, NM, NM]], "",
      ("The Great Road", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Stone steps cut up the mountainsides, carved terraces of maize and potatoes falling away below. Kusi tells them about every single step. Something up ahead has been eating the llama herds.", "choices": []}),
      ]))

stage("8-6", "The Rope Bridges", 63, 1.25, [[C, C], [C, SD]], "",
      ("The Rope Bridges", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Bridges of woven grass rope sway over gorges so deep the river is a thread. Tlachi crosses with his eyes shut. Kusi crosses at a run, talking.", "choices": []}),
      ]))

stage("8-7", "Rumi's Capital", 64, 1.3, [[IW, IW], [IW, IW, IW]], "",
      ("Rumi's Capital", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The road climbs over a pass, and there it is: a city of fitted stone on a mountaintop, so high the clouds drift through its streets. Gold on the temple walls. A great sun disc over the palace gate.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "It's the mural. It's exactly the mural.", "choices": [], "emotion": "awe", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the palace gate, warriors in red-and-white checked tunics level spears and slings.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Runner of the road! Message for the king, and visitors from the north. Friends!", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A voice from the gate tower above, proud and cold.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Friends of my brother, you mean. Spies with a runner for a guide. Take them.", "choices": [], "name": "Rumi", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Your Majesty, no, I swear on my cord...", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Take them!", "choices": [], "name": "Rumi"}),
      ]),
      ("Rumi's Capital", "sky", [
          ("L", {"kind": "Say", "speaker": "hector", "text": "We didn't come here to fight his guards.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then we'll have to get close enough to talk to him.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
      ]))

stage("8-8", "Boss: Caelum (freed)", 65, 1.35, [[CA]], "",
      ("Boss: Caelum (freed)", "palace", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The throne room. On a stone seat sits an older puma with a fringe of red wool across his brow, the royal tassel, and on his chest, on a disc of gold, a glowing shard. In front of the throne stands a snow leopard in a long dark coat, a slim sword at his hip, silver at his throat. His eyes are empty. A thread of light runs from his chest to the shard on the king's chest.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "You see? The stone of the sun called me a champion. He holds my city while my brother marches on it. Champion. Show them.", "choices": [], "name": "Rumi", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The snow leopard bows to the crew, deep and elegant, as if they had just been introduced at a ball.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "Forgive the rudeness. I'm not quite myself.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then he draws.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "The stone on the king. If somebody took it off him...", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Can you?", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "I run. Taking things is just running with your hands.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Choice", "speaker": "kusi", "text": "", "choices": [{"text": "Kusi, go for the shard!", "reply": "Going!"}, {"text": "Everyone, hold the leopard!", "reply": "Hold him! I'll do the running!"}]}),
      ]),
      ("Caelum", "palace", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the last of the clash, Kusi darts behind the throne, snatches the gold disc off the king's chest and throws it, end over end, to the Weaver. It is warm, and it hums; a thread of light runs from it to the snow leopard, pulled tight like a chain. The Weaver presses the shard to the chain, and it breaks with a sound like a small copper bell.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The snow leopard blinks. Colour comes back into his eyes. He looks round the throne room, at the clouds drifting past the windows.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "...What a terribly beautiful place to have been a prisoner.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks at Tlachi.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "You must be the honest one. You have the face for it.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I...", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "Don't lose it.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Light rises round him like mountain mist, and he fades, still smiling.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "caelum", "text": "", "exit": "light", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The room goes quiet. The Weaver puts the gold disc in Kusi's hands, and Kusi, very slowly, walks to the throne, kneels, and holds it out to his king.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Your Majesty. Your stone. I only borrowed it.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Rumi snatches it back. His paws are shaking.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "You come into my city, you take my champion... Guards. All of them. The tower.", "choices": [], "name": "Rumi", "enter": "fade", "at": "centerright"}),
      ]))

stage("8-9", "The Cord-Keeper", 66, 1.0, [], "",
      ("The Cord-Keeper", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night, in a cell at the top of the cord-keepers' tower. Through the window, thousands of knotted cords hang from the rafters below like a forest of roots. The curtain lifts, and an old condor comes in, bent and slow, a torch in one claw.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Master Yupanqui!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Kusi. I taught you to tie knots, not to steal from kings.", "choices": [], "name": "Yupanqui", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "I tied a good one this time.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The old condor holds the torch up to the Weaver, and goes very still.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...There you are.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You know the Weaver?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "I know what it is. We have a cord about it, older than this city. Look.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He lifts the torch, and for a moment, in its light, the Weaver can see them too: threads. Thin as spider silk, everywhere. A thread from the Weaver to Tezca. Faint threads running out of the window into the night, north, toward an old teacher, a warrior, a panther, a lion prince, a snow leopard.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Every soul called through the Sunstone is tied to whoever called it. A thread, here, through the heart. The Sunstone works by pulling on those threads. A cruel hand pulls them tight, and you get a chain.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "And the Weaver breaks them.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The Weaver is from outside this world. It can see the threads, cut them, and tie them again. That is why chains break in its hands. That is why the ones it frees stay tied to it, and not to the stone. And that is why the old ones called such a person a weaver. We did not name it. It named itself, by what it did.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Choice", "speaker": "", "text": "", "choices": [{"text": "I didn't know.", "reply": "Now you do. Knowing is a knot too. It holds."}, {"text": "What am I, then?", "reply": "A pair of hands, outside the cloth. Use them kindly."}], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then every hero Aldent chains...", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Is a knot someone like you can untie. Yes. Now, the other reason I climbed all these stairs.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He takes two cords from his robe, knotted in different colours.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Runners bring every message in the kingdom through this tower. These two came in the same moon. One from the war-hound to the king: \"Your brother marches to burn your city; take my steel and strike first.\" One from the war-hound to the general: \"Your brother has chained a demon from the sun; take my steel and strike first.\"", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "He's telling them both the same thing.", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "", "text": "He is telling them both to kill each other. And tomorrow at dawn, both armies meet at the great bridge.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He lifts a third cord, so old its knots have gone grey.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "And this. The oldest cord in the tower. Two pieces of the sun came over the sea, long ago. One stayed here, in the mountains. The other went down the rivers, east, to the people of the great rivers. Nobody has run that way in a hundred years.", "choices": [], "name": "Yupanqui"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then that's the next one.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He unknots the cord that ties the bar across the doorway.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The king's cord-keeper ties more than messages. Go.", "choices": [], "name": "Yupanqui"}),
      ]))

stage("8-10", "Two Armies", 66, 1.35, [[IW, IH], [IW, IH, IW]], "",
      ("The Bridge Between Armies", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Out of the tower before dawn and down the road to the great bridge, against skirmishers from both armies who don't care whose side the strangers are on, and hounds that do.", "choices": []}),
      ]),
      ("The Bridge Between Armies", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Dawn. The great bridge: a rope span longer than any they have seen, slung across a gorge full of cloud. On one side, King Rumi's warriors. On the other, Prince Wayra's army. Between them, on the planks, the war-hound Leoncio walks back and forth like a dog between two butchers, waiting.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then five figures walk out onto the bridge from the king's side, and stop in the middle.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The spies! Who let them out?", "choices": [], "name": "Rumi", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The little prince. I told you to stay out of my way.", "choices": [], "name": "Wayra", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Picture", "label": "cg_15_great_bridge"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I'm in your way. Both of you. And I'm not moving until you hear me.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He holds up the two knotted cords.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Kusi. Read them.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi reads them aloud, in a voice that carries down both sides of the gorge. Both messages. Same hound, same steel, same lie.", "choices": []}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Silence on both sides. The two brothers look at each other across the bridge for the first time in years.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He wants you to fight. A kingdom split in two is easy to swallow. That's all you are to his lord. A meal, in two halves.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "...Is it true, brother? That I chained a demon?", "choices": [], "name": "Rumi"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Is it true that I came to burn your city?", "choices": [], "name": "Wayra"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "No. And no. But it'll be true by tonight, if you let it.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Talk to each other.", "reply": "You heard the Weaver. Talk."}, {"text": "Look at the hound.", "reply": "Look at him. He's the only one smiling."}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the planks, Leoncio has stopped walking. His grin is gone. His hackles rise.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Clever little prince. My lord said you were. My share is my share.", "choices": [], "name": "Leoncio", "enter": "fade", "at": "centerright"}),
      ]))

stage("8-11", "Boss: Leoncio", 67, 1.4, [[IH, IH], [LE]], "",
      ("Boss: Leoncio", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The mastiff throws back his head and howls, and war-hounds pour onto the bridge from both ends, hitting both armies at once.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Weaver! Behind me!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "The bridge won't hold all of them!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Choice", "speaker": "hector", "text": "", "choices": [{"text": "Stop Leoncio, stop the hounds!", "reply": "Together, then!"}, {"text": "Hold the bridge!", "reply": "Holding!"}]}),
      ]),
      ("Leoncio", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards: the mastiff goes down on the planks, his armour split, and the hounds turn tail. Rumi's warriors and Wayra's soldiers, on the same side for the first time, drive them off the bridge together. Leoncio is dragged away in chains. Real ones.", "choices": []}),
      ]))

stage("8-12", "Peace", 68, 1.0, [], "",
      ("Peace", "palace", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Noon, in the throne room, with the clouds drifting past the windows. Rumi sits on the stone seat. Wayra stands beside it, not in front of it. They are not quite looking at each other, but they are both in the room.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Our father left one crown and two sons. We have spent three years deciding which of us deserved it.", "choices": [], "name": "Rumi", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "And neither of us noticed the dog under the table.", "choices": [], "name": "Wayra", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "I keep the crown. My brother keeps the army. Together, we keep the kingdom.", "choices": [], "name": "Rumi"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He lifts the gold disc from his chest, the shard glowing in it, and holds it out to Tezca.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "And this is yours. It brought me a champion and nearly cost me a brother. I think it is safer in the hands of a prince who stands in the middle of bridges.", "choices": [], "name": "Rumi"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Thank you, Great King.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "What did you learn, Tezca?", "reply": "My father always says a ruler keeps people safe. I think it's more than that. A ruler keeps people together."}, {"text": "You did well.", "reply": "I just stood in the middle. They did the hard part."}]}),
          ("L", {"kind": "Say", "speaker": "", "text": "If you ever need an army, little prince, send a runner. The great road runs both ways.", "choices": [], "name": "Wayra"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "I'll run it.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Everyone looks at him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "What? I will. And you need a guide home. The fastest way back to the north isn't the way you came. It's down: east, through the cloud forest, to the rivers, and the rivers go to the sea. I've never been. I'd love to.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "He's coming, isn't he.", "choices": [], "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "He's already packed.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi holds up a bag. He is.", "choices": []}),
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
