"""The new campaign, Chapter 3: Tetzcatlan (owner-approved script, 26 Dec 2026;
doc "Sunweaver Chapter III script", https://claude.ai/artifact/RY45YpCRxra1YNUKeLiUPF).

Adds Chapter 3's 17 stages (after Chapter 2, before the hidden trial stage), their scenes, their map places, the
Tetzcatlan Guard and the bound-Bartholomew boss. Run after campaign_ch2.py:

    python3 -I Tools/story/campaign_ch3.py

Script lines as in campaign_ch1.py. Running it again replaces Chapter 3 rather than adding it twice.
"""
import json, os, sys
import loans   # trial fighters: who the story puts in a fight, and who may be borrowed

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT

B, W = "reefjaw", "direwolf"
CO, IB, IR, IG, HD, CP = "coyote_raider", "ironshod_boar", "ironshod_ram", "ironshod_badger", "warhound_tracker", "ironshod_captain"
TG, BOSS = "tetzcatlan_guard", "boss_bartholomew"

ENEMIES = [
    {"id": TG, "name": "Tetzcatlan Guard", "element": "verdant", "hpMul": 1.4, "atkMul": 1.2, "defMul": 1.35, "speed": 100, "boss": False, "tier": 6,
     "trait": "Harden", "traitChance": 0.35, "traitPower": 0.15, "desc": "Lord Cacamatl's palace spearmen, in jade-scale armour. They guard the lord, not the city.",
     "art": "direwolf", "tint": [0.74, 0.95, 0.84]},
    {"id": BOSS, "name": "The White Warrior", "element": "solar", "hpMul": 6.0, "atkMul": 1.6, "defMul": 1.45, "speed": 104, "boss": True, "tier": 9,
     "hero": "bartholomew", "trait": "Enrage", "traitChance": 1.0, "traitPower": 0.3,
     "desc": "A warrior from beyond the world, held on a chain of light by a stolen shard. His eyes are empty."},
]

STAGES = []


def stage(sid, name, level, power, waves, place, intro=None, outro=None, boss=False):
    STAGES.append((sid, name, level, power, waves, place, intro, outro, boss))


def card(name, bg, text):
    return (name, bg, [("N", text)])


stage("3-1", "Under the Prince's Banner", 16, 1.0, [], "",
      ("Under the Prince's Banner", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Morning. The causeway into Tetzcatlan is white stone, swept clean. Black and green banners hang from the walls, and guards in jade-scale armour watch the crew come, spears level.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi unfurls Balam's jaguar banner on his tepoztopilli.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I am Tezca, son of Balam of Tonatitlan. Raiders burned a village under my father's protection, and their trail ends at your gate. I'm here to speak with Lord Cacamatl.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The lord knows who you are. He has known since yesterday.", "choices": [], "name": "Gate guard", "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "fade", "choices": [], "name": "Gate guard"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn, low:", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Yesterday. That's when Becerro's raiders ran. Downhill. This way.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Then we smile, and we count the doors.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "And this is where I leave you.", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "You're leaving?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "Traders use the market gate, princes the front door. Cacamatl's steward buys blades from me. Lots of blades. Lately, more than any city needs.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You're selling him swords?", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "I sell to anyone who pays. Today that's him. Tomorrow, who knows? Maybe you.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He flips Tochin a silver piece. Tochin nearly drops it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "You won the bet, little shield-bearer. The cart came out of the mud.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "And a word, free of charge. Lord Cacamatl smiles with his mouth. Watch his hands.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "hildergrant", "text": "", "choices": [{"text": "Thank you, Hildergrant.", "reply": ""}, {"text": "Why warn us?", "reply": "Because I'd rather bet on you than on him."}]}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "Good luck, little prince. If you need me, I'll be wherever the money is.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He turns his handcart toward the market gate. The great gates swing open.", "choices": []}),
      ]))

stage("3-2", "The Cold Hall", 16, 1.0, [], "",
      ("The Cold Hall", "palace_hall_night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Lord Cacamatl's hall is long and cold, lit by narrow windows. At the far end, on a seat of black stone, sits an axolotl with olive skin and dark red gills, wrapped in green. He does not rise.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Behind his seat stands a warrior in white armour, as still as a statue. His eyes are empty.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca, in a whisper:", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Weaver, that's him. The white warrior Tochi saw.", "choices": [], "emotion": "frightened", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The son of Balam, in my hall, with a handful of strays and a stranger. Your father must think very little of me.", "choices": [], "name": "Cacamatl", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "We're not strays.", "choices": [], "emotion": "angry", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Of course not. Sit. Eat. You've come a long way to scold me.", "choices": [], "name": "Cacamatl", "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "The village of Cuauhtla pays tribute to my father. Raiders came down from your hills four times this year. Chief Yaretzi sent runners to you, a day's climb. You sent nothing.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Raiders. Coyotes. Hill trash. They come down from everyone's hills, boy.", "choices": [], "name": "Cacamatl"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Am I to chase every coyote because your father takes a fifth of a village's maize? Let him protect what he taxes.", "choices": [], "name": "Cacamatl"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "They weren't only coyotes. There were soldiers in steel. We caught their captain.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The smallest pause.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "You've had a long road. Long roads make shadows look like soldiers.", "choices": [], "name": "Cacamatl", "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "This shadow has a name, my lord. Captain Becerro.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Something moves behind Cacamatl's smile, and is gone.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then you'll stay as my guests tonight. All of you. We will talk again in the morning, when you are rested, and perhaps less sure of what you saw.", "choices": [], "name": "Cacamatl"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He lifts one hand. Under his sleeve, something glows on a cord at his wrist: a sliver of stone carved with sun-rays. The warrior's empty eyes flicker with the same light.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca, under his breath:", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "His hands, Weaver.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Across the hall, the Weaver feels it: a hum, like the Sunwheel's, pulling.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "(Say nothing.)", "reply": ""}, {"text": "(Look at the warrior.)", "reply": ""}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi leans close and whispers.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Young lord, this is a trap.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I know. But the warrior is here, and so is that stone. If we leave now, we'll never get this close again.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He raises his voice.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Thank you, Lord Cacamatl. We accept.", "choices": [], "emotion": "serious"}),
      ]))

stage("3-3", "Tzayul's Warning", 16, 1.0, [], "",
      ("Tzayul's Warning", "palace", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night. The guest rooms open onto a long corridor, with guards at both ends. A young quetzal with a long green tail and a herald's sash stumbles in, arms full of scrolls.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Sorry! Sorry. Herald's apprentice. Officially, I'm delivering these. Very loudly.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He drops his voice to a whisper that is still too loud.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Prince Tezca?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Who's asking?", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Tzayul. I've copied every proclamation in this city for two years, and I've never been allowed to read one out loud. But you have to hear tonight's.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He unrolls a scroll with shaking hands.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "\"At first light, the son of Balam will be held as a guest of Tetzcatlan, until Balam gives up his eastern villages.\" And if he refuses, the prince goes to the lord's friends from across the sea.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "A hostage.", "choices": [], "emotion": "angry", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "A guest. Officially. ...A hostage.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Who are the friends from across the sea?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "The ones in steel. They come at night, by the lake gate. Three moons ago they brought him the warrior. And the stone.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "He doesn't eat. He doesn't sleep. The lord says a word, and he moves. Every night in the temple, the lord holds up that stone, and it burns brighter.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Whatever that stone is, it's hurting him.", "choices": [], "emotion": "sad", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Weaver, you felt it in the hall. What is it?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "It's a piece of the Sunwheel.", "reply": ""}, {"text": "It's calling to me.", "reply": ""}]}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Elden said the wheel was broken once. And here's a piece of it, holding a man on a chain.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We're not leaving it here. Or him.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Young lord, there are guards at both ends of this corridor.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "That's why heralds have their own passages. Behind the walls. I know every one of them.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Why help us?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Because nobody in Tetzcatlan agreed to sell a prince. And because someone has to say it out loud.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A beat.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "That was my first proclamation. How was it?", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Stage", "speaker": "reyn", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Loud.", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Thank you!", "choices": [], "emotion": "happy"}),
      ]))

stage("3-4", "The Herald's Passages", 17, 1.05, [[TG, CO], [TG, CO, TG]], "",
      ("The Herald's Passages", "palace_hall_night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tzayul pushes a painted panel in the guest room wall. It swings open. Behind it, a dark passage runs between the walls of the palace, so narrow that Tlachi has to turn sideways.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Heralds use these to get around the palace without being seen. This one goes all the way down to the temple.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "And that's where Cacamatl takes the warrior?", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Every night. He'll be there now, with the stone.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then we take the stone from him, and the warrior goes free.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "And then we leave this city. Quickly.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They come to a place where three passages meet.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Left goes to the kitchens. Down goes to the temple. Right goes to the lord's bath. Never go right.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Why not?", "choices": [], "emotion": "confused", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "I went right once. Lord Cacamatl was in the bath, singing a love song. To his own reflection.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Quiet. I hear boots.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Torchlight moves on the stairs below. Guards are coming up the passage, and there's no other way down.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Guards never come in here! Somebody must have found our rooms empty.", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Then they know we're gone. Get behind me.", "choices": [], "emotion": "serious"}),
      ]))

stage("3-5", "The Temple Guards", 18, 1.05, [[TG, IR], [TG, IG, TG]], "",
      ("The Temple Guards", "temple_court", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The passage ends behind a stone carving. The crew step out into the temple court. It's midnight. Across the court is the doorway to the sanctuary, and a golden light shines out of it, the same light that glowed at Cacamatl's wrist.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "That's the sanctuary. The lord is in there with the warrior and the stone.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The light flares. From inside comes a low, tired groan.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "That's him. He's hurting him right now.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Guards stand in front of the doorway. Some wear Tetzcatlan's green. The others wear steel.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Why are steel soldiers guarding a temple?", "choices": [], "emotion": "confused", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "They don't care about the temple. They're guarding the stone. They gave it to him.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "I know the two in green. They save me honey cakes on feast days.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then we won't hurt them more than we have to. We only need to get through that doorway.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Stage", "speaker": "rowan", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Stay together. Go!", "choices": [], "emotion": "determined", "enter": "fade", "at": "right"}),
      ]))

stage("3-6", "Boss: The White Warrior", 19, 1.1, [[TG, TG], [BOSS]], "",
      ("Boss: The White Warrior", "black_sanctuary", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The sanctuary. A great sun carved in black stone fills the far wall. Lord Cacamatl stands in front of it, holding up the glowing stone. The warrior in white kneels in its light.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Guests should stay in their rooms.", "choices": [], "name": "Cacamatl", "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Guests shouldn't be sold.", "choices": [], "emotion": "angry", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Ah. The herald's boy talks. I wondered where my proclamations were going.", "choices": [], "name": "Cacamatl"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What are you doing to him?", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Making him useful. My friends called him here from another world. While I hold this stone, he does whatever I say.", "choices": [], "name": "Cacamatl", "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Warrior. Keep them here.", "choices": [], "name": "Cacamatl", "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The warrior rises. His sword comes up. His empty eyes do not blink.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "He's not choosing this. It's the stone.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then we don't have to beat him. Keep him busy. When I see a gap, I'm going for that stone. Be ready, Weaver.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Go for the stone!", "reply": ""}, {"text": "Hold him off, everyone!", "reply": ""}]}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Tochin. Behind me.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
      ]),
      ("Boss: The White Warrior", "black_sanctuary", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The warrior staggers. For one moment, nobody stands between Tezca and Cacamatl.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Now!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He leaps over a fallen bench and strikes Cacamatl's wrist. The cord snaps. The stone spins across the floor, and the Weaver gets to it first.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's warm. It hums. A thread of light runs from the stone to the warrior, pulled tight like a chain.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "That's what's holding him! Break it, Weaver!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "(Pull.)", "reply": ""}, {"text": "(Set him free.)", "reply": ""}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The chain of light snaps. Colour comes back into the warrior's eyes: grey, tired, alive.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bartholomew", "text": "Where... am I?", "choices": [], "emotion": "confused", "enter": "fade", "at": "centerleft", "name": "White Warrior"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks at his own gauntlets as if they belong to someone else. Then at Tochin, small and wide-eyed in front of him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bartholomew", "text": "Child. What is this place? Whose sun is that?", "choices": [], "name": "White Warrior"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Tetzcatlan, sir. You were... they had you...", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Picture", "label": "cg_03_white_plume"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Light rises round the warrior like morning mist. He fades, a little at a time, and is gone. Only a white plume from his helmet drifts down. Tochin catches it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Where did he go?!", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Not dead. He went somewhere. Like a candle carried into another room.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Cacamatl clutches his wrist.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Thieves! Guards! Sound the conches!", "choices": [], "name": "Cacamatl", "emotion": "angry", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Stage", "speaker": "tezca_prince", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "The whole city will be awake! The lake gate, quickly. There are canoes!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "left"}),
      ]))

stage("3-7", "The Lake Gate at Dawn", 20, 1.1, [[CO, IB], [CO, CP, IB]], "",
      ("The Lake Gate at Dawn", "fishers_dock", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Every drum in Tetzcatlan is beating. The crew run through the dark streets behind Tzayul, down to the lake gate: a wide white stairway that leads down into the water. The sky is starting to turn grey.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "There! Canoes, at the bottom of the steps. The road home is on the other side of the lake.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Coyotes and soldiers in steel are standing on the steps.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Of course. This is the gate they use at night. They were already here.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Tzayul, what about you? You can't stay here now.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "I'll go back to my room and pretend I slept through it.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "With your tail feathers in every passage between here and the temple?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "...Fair.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Talk later. We have to clear those steps!", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerright"}),
      ]),
      ("The Lake Gate at Dawn", "fishers_dock", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The steps are clear. The crew pile into a canoe. Tzayul stays on the stairs, looking back at his city. Its drums are still beating.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Tzayul. Come with us.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "To Tonatitlan? I've never been further than the market.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Neither had I, a week ago.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "My master will be furious. ...My master is always furious.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He jumps, misses the canoe by half a length, and Tlachi hauls him in by the sash.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Proclamation! The herald's apprentice leaves Tetzcatlan forever!", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Not so loud.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tzayul, quieter:", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Forever.", "choices": [], "emotion": "happy"}),
      ]))

stage("3-8", "Cacamatl's Pursuit", 20, 1.1, [[IB, B], [IG, IB, B]], "",
      ("Cacamatl's Pursuit", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The canoe is halfway across the lake when long war canoes slide out of the gate behind it. On the shore path, soldiers in steel are running to cut the crew off.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "They're catching up!", "choices": [], "emotion": "frightened", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Those are the lord's war canoes. They have twenty paddlers each. We have four. And I've never paddled before.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Then we can't win on the water. Land there, in the reeds. We'll lose them in the fields.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Something bumps the canoe from below. A wet black hand reaches up and grabs the edge.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "The lake has hands!", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "It's an ahuizotl! A water beast. It has a hand on its tail, and it pulls people under!", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Get to the shore, everyone! We fight where we can stand!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Weaver, hold on to that stone. Don't let go of it, whatever happens.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
      ]))

stage("3-9", "No Time to Rest", 21, 1.1, [[W, HD], [CO, HD, W]], "",
      ("No Time to Rest", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The crew have left the lake behind. They walk home through the maize fields all night, because Cacamatl's war hounds have their scent. Every time they stop, something finds them.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Tzayul hasn't said a word for an hour. It's scarier than the hounds.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Tzayul? Are you hurt?", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "No. I just worked it out. I can't ever go home.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody says anything for a while.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "I can't either. You get new people. It's not the same. But it's good.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "...Are they always this tired?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Only when they're saving somebody.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Behind them, a hound howls. Then another, much closer.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "That's the last pack. If we stop them here, nobody follows us home.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Then we stop them here.", "choices": [], "emotion": "determined", "enter": "fade", "at": "center"}),
      ]),
      ("No Time to Rest", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The howling has stopped. At sunrise the road comes out of the maize. Across the water are the causeways of Tonatitlan.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We're home.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "It's so bright. Is it always this bright?", "choices": [], "emotion": "awe", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Every morning.", "choices": [], "emotion": "happy"}),
      ]))

stage("3-10", "Homecoming", 22, 1.0, [], "home",
      ("Homecoming", "council", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The council chamber. Balam stands as they come in, and so does everyone else. Ollin is by the pillars, trying very hard not to cry, and failing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Father. The raiders attacked Cuauhtla while we were there. They work for Lord Cacamatl. So do soldiers in steel, from across the sea. We caught their captain, and Chief Yaretzi has him.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Iron. From the east. I said so.", "choices": [], "name": "Yaotl", "emotion": "angry", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Chief Yaretzi's runner already brought me her words. But I want to hear them from you.", "choices": [], "name": "Balam", "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Chief Yaretzi gave me words for you, and I said I'd bring them word for word. She said: \"I will not bow for help he already owes us. A promise unkept is only a price.\"", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Silence. Elder Ameyal looks at Balam. Balam looks at the floor, then at his son.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "She's right.", "choices": [], "name": "Balam", "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Yaotl. Grain and seed to Cuauhtla before the next moon. And build her walls. Stone, not reeds.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Somebody's already started. A badger named Thane. He held up a burning roof so three children could get out.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then send him fifty pairs of hands.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Fifty! From the causeways?", "choices": [], "name": "Yaotl", "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "", "text": "From the causeways. A promise kept costs less than one broken.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "There's more. Weaver?", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The Weaver sets the carved stone on the floor, in the middle of the ring. It glows. Itzel goes very still.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Where did you get that?", "choices": [], "name": "Itzel", "emotion": "surprised", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "From Lord Cacamatl's wrist. The soldiers in steel gave it to him. He used it to chain a warrior and make him obey. The Weaver broke the chain, and the warrior... faded.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Into the wheel.", "choices": [], "name": "Itzel"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She lifts the stone in both hands.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "This is a shard of the Sunwheel. There are eight.", "choices": [], "name": "Itzel", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Whoever holds one can call a hero here from another world. And if they're cruel enough, they can keep him on a chain.", "choices": [], "name": "Itzel", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Your warrior is not gone, Prince. He waits in the wheel. When it has strength enough, it can call him again. Freely, this time.", "choices": [], "name": "Itzel"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tochin holds up the white plume.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Then we can get him back?!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "In time. With more of these.", "choices": [], "name": "Itzel"}),
          ("L", {"kind": "Say", "speaker": "", "text": "And this one? He wears Tetzcatlan's sash.", "choices": [], "name": "Yaotl", "emotion": "serious"}),
          ("L", {"kind": "Stage", "speaker": "", "name": "Balam", "exit": "fade"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Tzayul, herald's apprentice, late of Tetzcatlan, now of wherever the prince is.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "I copied the proclamation that would have made him a hostage, to be traded for your eastern villages. For the record, I didn't agree with it.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam goes very still.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "tezca_prince", "exit": "fade"}),
          ("L", {"kind": "Say", "speaker": "", "text": "He meant to sell my son.", "choices": [], "name": "Balam", "emotion": "angry", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A long breath. Then, more quietly:", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then Tonatitlan thanks you, herald.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tzayul turns to Tochin, overjoyed.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "He called me herald.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "council", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Later. The chamber has emptied. Balam stays in his seat, with only Tezca and the Weaver before him.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "tezca_prince", "text": "", "enter": "fade", "choices": [], "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "I sent a boy to that village.", "choices": [], "name": "Balam", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks at his son for a long moment.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "A prince came home.", "choices": [], "name": "Balam", "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca opens his mouth, and nothing comes out.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "", "text": "", "choices": [{"text": "He did well.", "reply": ""}, {"text": "He kept his promise.", "reply": ""}], "name": "Balam"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Yes. He did. Get some sleep, rising sun. Tomorrow we decide what to do about Tetzcatlan, and about friends from across the sea.", "choices": [], "name": "Balam", "emotion": "happy"}),
      ]))

stage("3-11", "The Envoy", 22, 1.0, [], "home",
      ("The Envoy", "council", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Morning. The council again. The shard rests on a cushion before the Sunwheel's sketch.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "First, Tetzcatlan. Cacamatl will say the coyotes are outlaws and the captain is a liar. He pays us no tribute, so I can't punish him alone. The other cities would have to agree.", "choices": [], "name": "Balam", "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then we watch him.", "choices": [], "name": "Yaotl", "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "We watch him.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Eight shards. One here. One went south long ago, Elden says, a gift between kings. The rest... in the hands of lords like Cacamatl, perhaps. Or of the ones who gave him his.", "choices": [], "name": "Itzel", "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Cacamatl's friends gave him this shard. You don't give away your only one.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then they have more. And they're looking for the rest.", "choices": [], "name": "Itzel", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "And if they find all eight?", "choices": [], "name": "Ameyal", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then they can call every hero there is, and put a chain on each one. No city could stand against that.", "choices": [], "name": "Itzel", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then let me find the shards first. Before anyone else ends up on a chain.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Send a boy who has barely been past the far shore across every city-state?", "choices": [], "name": "Yaotl", "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Not a boy.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He stands.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Tezca, son of Balam. From today you are my envoy to the city-states. You speak in my name. Seek the shards, keep the tribute towns safe, and learn who our friends are, and who is buying iron.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "And you, Weaver. Keep him, as he keeps you.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Choice", "speaker": "", "text": "", "choices": [{"text": "Always.", "reply": ""}, {"text": "We keep each other.", "reply": ""}], "name": "Balam"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Envoy. ...Ollin is going to need a bigger pack.", "choices": [], "emotion": "happy"}),
      ]))

stage("3-12", "Setting Out", 22, 1.0, [], "home",
      ("Setting Out", "fishers_dock", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The East Gate's water stairs again. Ollin is there with a pack bigger than he is.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "I'm coming.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Ollin...", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "Who packs? Who cooks? Who makes sure you eat and sleep and write? Nobody wrote, by the way.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "There was nobody to carry letters!", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "Then I'll carry them myself.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A huge shape shoulders through the crowd: a grinning alligator.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "The beasts have gone quiet. So I asked the Great Chief if I could come along. He said he'd be very cross if I didn't.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Bram. What about the Pit?", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "The Pit will keep. Word down there is that Tlaxcatlan's lord is buying steel. More steel than maize.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Steel means the people who gave Cacamatl his shard. If they're in Tlaxcatlan, there may be another shard there too.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "I'm staying.", "choices": [], "emotion": "determined", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Reyn?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Someone has to watch Cacamatl's hills, and your father needs eyes on the east. If I find anything, I'll find you.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Don't jump off any more roofs.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "No promises.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He grips Tezca's arm, nods to the Weaver, and is gone up the stairs.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "reyn", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Garrick comes down after him, a long bundle under each arm, humming.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "ollin", "exit": "fade"}),
          ("L", {"kind": "Say", "speaker": "garrick", "text": "The chief never ordered these. I made them anyway. A blade for every hero who walks out of this gate. They've been up in my rafters for years.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "garrick", "text": "Come back to the forge when they need sharpening.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "South, then. Tlaxcatlan.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Stage", "speaker": "hector", "exit": "fade"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Proclamation! The envoy of Tonatitlan sets out!", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Stage", "speaker": "bram", "exit": "fade"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Not so loud.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Are there eagle warriors in Tlaxcatlan?", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Behind me, Tochin.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Behind you!", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The canoes push off. Ollin doesn't wave this time. He's in the boat.", "choices": []}),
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
        st = {"id": sid, "name": name, "chapter": 2, "level": level, "boss": boss,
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
    print("chapter 3 stages:", [s["id"] for s in new_stages])
    print("scenes added:", len(new_scenes), " enemies:", len(ENEMIES))


if __name__ == "__main__":
    main()
