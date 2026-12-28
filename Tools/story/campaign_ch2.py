"""The new campaign, Chapter 2: The Jungle Road (owner-approved script, 25 Dec 2026;
doc "Sunweaver Chapter II script", https://claude.ai/artifact/NRHsi4KG536kTDBZ4UtNxY).

Adds Chapter 2's 16 stages (after 1-16, before the hidden trial stage), their scenes, their map places, and the
raiders: Cacamatl's coyotes and the Ironshod Company's soldiers (their art waits in Art/Enemies). Run once from the
repo root, after campaign_ch1.py:

    python3 -I Tools/story/campaign_ch2.py

Script lines as in campaign_ch1.py. Running it again replaces Chapter 2 rather than adding it twice.
"""
import json, os, sys
import loans   # trial fighters: who the story puts in a fight, and who may be borrowed

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT   # the same scene builder

M, C, B, T, G, W = "mossling", "cinderbat", "reefjaw", "thornboar", "gloommoth", "direwolf"
CO, IB, IR, IG, HD, CP = "coyote_raider", "ironshod_boar", "ironshod_ram", "ironshod_badger", "warhound_tracker", "ironshod_captain"

# new enemies: Cacamatl's coyotes (the direwolf art, sandy, until their own) and the Ironshod Company (their own art)
ENEMIES = [
    {"id": CO, "name": "Coyote Raider", "element": "ember", "hpMul": 1.2, "atkMul": 1.2, "defMul": 0.95, "speed": 112, "boss": False, "tier": 5,
     "trait": "TwinStrike", "traitChance": 0.3, "traitPower": 0.5, "desc": "Knows every trail in Tetzcatlan's hills, and drives beasts down them with a goad.",
     "art": "direwolf", "tint": [1.0, 0.86, 0.66]},
    {"id": IB, "name": "Steel-Clad Boar", "element": "verdant", "hpMul": 1.5, "atkMul": 1.25, "defMul": 1.2, "speed": 94, "boss": False, "tier": 6,
     "trait": "Sunder", "traitChance": 0.35, "traitPower": 0.25, "desc": "A foreign soldier in iron. Charges like the boars of the forest, and hits harder.", "art": "raider_boar"},
    {"id": IR, "name": "Steel-Clad Ram", "element": "solar", "hpMul": 1.6, "atkMul": 1.0, "defMul": 1.5, "speed": 86, "boss": False, "tier": 6,
     "trait": "Harden", "traitChance": 0.4, "traitPower": 0.15, "desc": "Iron helm, iron horns, iron patience.", "art": "raider_ram"},
    {"id": IG, "name": "Steel-Clad Badger", "element": "arcane", "hpMul": 1.25, "atkMul": 1.35, "defMul": 1.1, "speed": 108, "boss": False, "tier": 6,
     "trait": "TwinStrike", "traitChance": 0.35, "traitPower": 0.55, "desc": "Small, armoured and furious.", "art": "raider_badger"},
    {"id": HD, "name": "War-Hound Tracker", "element": "ember", "hpMul": 1.45, "atkMul": 1.4, "defMul": 1.05, "speed": 124, "boss": False, "tier": 7,
     "trait": "Weaken", "traitChance": 0.4, "traitPower": 0.2, "desc": "One of the foreign war hounds, in steel. It never loses a scent.", "art": "warhound_tracker"},
    {"id": CP, "name": "Steel-Clad Captain", "element": "solar", "hpMul": 2.2, "atkMul": 1.5, "defMul": 1.3, "speed": 100, "boss": False, "tier": 8,
     "trait": "Enrage", "traitChance": 1.0, "traitPower": 0.3, "desc": "Leads the raiders' last stand in the hills, in steel from ears to tail.", "art": "raider_captain"},
    {"id": "boss_becerro", "name": "Captain Becerro", "element": "solar", "hpMul": 4.2, "atkMul": 1.5, "defMul": 1.3, "speed": 100, "boss": True, "tier": 8, "trait": "Enrage", "traitChance": 1.0, "traitPower": 0.3, "desc": "Leads the raiders in the hills, in black steel from ears to tail. The hounds answer to his horn.", "art": "raider_captain", "special": "Loose the Hounds"},   # 2-10 (Kyle, 28 Dec)
]

STAGES = []


def stage(sid, name, level, power, waves, place, intro=None, outro=None):
    STAGES.append((sid, name, level, power, waves, place, intro, outro))


def card(sid, name, bg, text):
    return (name, bg, [("N", text)])


stage("2-1", "Leaving at Dawn", 9, 0.95, [], "home",
      ("Leaving at Dawn", "fishers_dock", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Dawn at the East Gate's water stairs. Mist lies on the lake. The crew's packs sit on the steps; Ollin has packed far too much.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "Dried fish. Maize cakes. Spare sandals. Two pairs of spare sandals. Master, you'll write?", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Ollin, nobody carries letters on a jungle road.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "Then you'll come home and tell me. Every word.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "The Great Chief needs Bram here, in case the beasts come back. He says to come home safe, or he'll be very cross.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Cuauhtla. Two days' walk past the far shore. Raiders took their food, and their chief will only speak to the royal house. So Father is sending me.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi checks every strap twice. Reyn stands on the bottom step, looking east across the water.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "The longer we stand here, the colder those tracks get.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Tracks don't get cold. Well. They get rained on.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Ollin turns to the Weaver and lowers his voice.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "He's never been past the far shore. Not once. Keep him... keep him sensible.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "ollin", "text": "", "choices": [{"text": "I'll keep him safe.", "reply": ""}, {"text": "I'll try. No promises on sensible.", "reply": ""}]}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "That's all I ask.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "High on the temple steps, a figure in red and gold stands watching the boat. He doesn't wave. He doesn't leave, either.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The crew go down to the boat. Ollin waves from the gate until they are small against the water, and keeps waving after that.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...Is he still waving?", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Yes.", "choices": [], "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Don't tell me if he stops.", "choices": [], "emotion": "embarrassed"}),
      ]))

stage("2-2", "The Far Shore", 9, 0.95, [[B, B], [B, C, B]], "road",
      ("The Far Shore", "fishers_dock", [
          ("N", "A long canoe rocks below the stairs. A coatimundi with a pole across his shoulders is sniffing the wind."),
          ("S", "pizo", None, "Wind's from the south. Fish are low. Good day to cross, bad day to fish. I'll take you."),
          ("S", "hector", "serious", "The palace sent for a boatman."),
          ("S", "pizo", "happy", "Palace boatmen go round the reeds. I go through them. You want to be there by noon or by supper?"),
          ("BG", "reeds"),
          ("N", "Halfway across, the canoe sits low. Lower than it should."),
          ("S", "pizo", "serious", "Five of you, a pile of packs... and something that smells like honey and amaranth cakes."),
          ("N", "He flips back a fishing net. A small rabbit in a pot-lid helmet blinks up at them."),
          ("S", "pip", "embarrassed", "...I can explain."),
          ("S", "hector", "angry", "Tochin. The Great Chief told you to stay home."),
          ("S", "pip", "happy", "You need a shield-bearer! Every eagle warrior has a shield-bearer. I can polish things. I can carry things. I'm very good at carrying things."),
          ("S", "hector", "serious", "Tochin, you're twelve."),
          ("S", "pip", "happy", "Not for long!"),
          ("S", "tezca_prince", "serious", "We can't turn back now. We'd lose the whole morning."),
          ("S", "hector", "serious", "Then he stays behind me. Always behind me."),
          ("S", "pip", "happy", "Behind you. Like a shield-bearer. Your shield-bearer?"),
          ("S", "hector", "serious", "I don't take shield-bearers. I'm only one myself."),
          ("S", "pip", None, "Then I'll stay behind you until I find one."),
          ("N", "He salutes with the wrong hand. The far shore rises out of the mist: mud flats, reeds, and something big moving in them."),
          ("S", "pizo", "surprised", "Ah. That's why the fish are low."),
      ]),
      ("The Far Shore", "reeds", [
          ("N", "Afterwards, the last crab scuttles off. Pizo pushes the canoe back out."),
          ("S", "pizo", None, "The road starts past the old stone marker. Follow it east and don't eat the red berries."),
          ("S", "rowan", "surprised", "The red berries are fine!"),
          ("S", "pizo", "happy", "Then eat them and tell me how you feel."),
          ("S", "pizo", None, "When the lake runs low I fish the whole coast. If you need a good nose down there, follow the smell of grilled fish."),
          ("N", "He poles away, already watching the water for fish."),
      ]))

stage("2-3", "Hildergrant's Cart", 10, 1.0, [[T, M], [T, T, M]], "road",
      ("Hildergrant's Cart", "jungle_road", [
          ("N", "A handcart sunk to its axles in red mud, and a fox in a fine coat sitting on top of it, shuffling a deck of cards."),
          ("S", "hildergrant", "happy", "Travellers! Wonderful. I'll wager you a silver piece you can't get my handcart out of that mud."),
          ("S", "reyn", "serious", "Why would we bet on that?"),
          ("S", "hildergrant", "happy", "Because if you lose, you've helped me, and if you win, you've helped me and earned a silver piece. Best odds you'll hear all week."),
          ("L", {"kind": "Say", "speaker": "pip", "text": "It has... round feet?", "choices": [], "emotion": "confused", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "Wheels, little one. Where I come from, everything rolls.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "This one doesn't.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "pip", "exit": "fade"}),
          ("S", "hector", "serious", "Why are you sitting on top of it?"),
          ("S", "hildergrant", "embarrassed", "Ah. Because of the boars."),
          ("N", "The undergrowth heaves."),
      ]),
      ("Hildergrant's Cart", "jungle_road", [
          ("N", "Afterwards, the cart rolls free with a sucking sound. Hildergrant dusts off his sleeves, which never got dirty."),
          ("S", "hildergrant", "happy", "Hildergrant. Trader, gambler, terrible loser. Bound for Tetzcatlan with blades, cloth and anything else that sells."),
          ("S", "tezca_prince", None, "We're going east too."),
          ("S", "hildergrant", "happy", "Then we travel together. You keep the boars off my cart, and I keep my prices honest. Mostly honest. And I sharpen blades in the back, if you've the coin."),
          ("N", "Tochin, in a whisper:"),
          ("S", "pip", "awe", "He has swords. Real ones."),
          ("S", "hildergrant", "happy", "And for you, little shield-bearer, a discount. Come and look whenever we stop."),
      ]))

stage("2-4", "Empty Fields", 12, 1.0, [[W, G], [T, W, G]], "road",
      ("Empty Fields", "empty_fields", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Maize fields east of the forest. No one is working them. Farmhouse doors hang open.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "No cooking fires. They've been gone two days, maybe three.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Stage", "speaker": "reyn", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tochin has stopped at a bean patch, its poles knocked flat. He starts standing them back up, one by one.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "We grew these in my village. My father said beans are stubborn. They grow anywhere.", "choices": [], "emotion": "sad", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Then the raiders burned it. All of it. I walked for two days, and Lord Tlachi found me in a ditch.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I remember.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mazātl kneels down beside Tochin and holds the next pole steady.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "They burned our glade too. It was the dry season. They came at night, with torches.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Did it grow back?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Not yet. I planted a tree there last year.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Then we should fix these. For when the farmers come home.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi sets the last pole straight.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Beside me today, Tochin. Not behind.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The maize shakes. Boars come crashing out of the rows, running straight at the crew, not away from them.", "choices": []}),
      ]),
      None)

stage("2-5", "Raider Tracks", 13, 1.0, [[W, T], [W, W, T]], "road",
      ("Raider Tracks", "jungle_road", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Burned bundles and broken carrying frames lie across the road. These were porters from Cuauhtla, carrying maize to Tonatitlan.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Where are they?", "choices": [], "emotion": "frightened", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn crouches over the mud.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Sandals. Running. They got away into the trees. But look at these: boots, with iron nails. And some are far too big for a coyote.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Breno told us to walk the other way if we saw those.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "The village is this way. Come on.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The raiders' beasts have doubled back to guard the trail.", "choices": []}),
      ]))

stage("2-6", "Smoke on the Jungle Road", 13, 1.05, [[CO, T, CO], [IB, CO, HD]], "",
      ("Smoke on the Jungle Road", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Smoke over the treetops. Then voices, and the crack of a goad on hide.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "From the ridge, the crew look down on the village of Cuauhtla. Coyote raiders haul sacks out of the granary while their beasts circle the square.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Foreign soldiers in steel march among them: boars, rams and badgers. Three huge armoured hounds give the orders.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "They came back for the rest. The coyotes are from the hills. But look at the big ones. Steel, head to foot. Same as the arrowhead.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "I know that armour. Where I come from, every lord's guard wears it. I sell blades here. I never thought the soldiers would come too.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "They're taking the seed maize. That's next year's food.", "choices": [], "emotion": "angry", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Look at the beasts. They're bleeding where the goads hit them. They don't even want to be here.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "There are thirty of them, young lord. We're six.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He glances at Tochin.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Six and a half.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "I heard that.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the square, a raider kicks over a basket. A small armadillo girl darts out to grab the spilled maize, and a beast swings its horns toward her.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We're going.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Go, Tezca!", "reply": ""}, {"text": "Tlachi, cover him!", "reply": ""}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi is already drawing his tepoztopilli.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Already on it.", "choices": [], "emotion": "serious"}),
      ]),
      ("Smoke on the Jungle Road", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, the raiders scatter into the trees, dragging what sacks they can. One of the hounds stops at the edge of the square, looks back at Tezca's orange feather, and is gone.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "They're not running far. They're regrouping.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Then we have until they do. The granary's on fire!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
      ]))

stage("2-7", "The Village Burns", 14, 1.05, [[CO, IR, CO], [IG, HD, CO]], "",
      ("The Village Burns", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The village granary is on fire. Villagers pass jars of water from hand to hand, but it isn't enough.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "My children hid in there when the raiders came! All three of them!", "choices": [], "name": "Village Woman", "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Above the doorway, the main roof beam cracks. If it falls, nobody gets out.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "fade", "choices": [], "name": "Village Woman"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A huge old badger strides out of the smoke with a wooden shield as tall as Tochin. The villagers back away. Some of the raiders in steel are badgers too.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Stop there! Are you with them?", "choices": [], "emotion": "angry", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "thane", "text": "No. Move. That beam's coming down.", "choices": [], "name": "Old Badger", "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks at the flames, and his paws start to shake. He goes in anyway. He gets his shield under the cracked beam and holds the whole roof up.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "thane", "text": "I've got the roof. Somebody get the children.", "choices": [], "name": "Old Badger", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "I'm fastest.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Stage", "speaker": "reyn", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn runs in under the badger's arm. Behind the crew, the raiders' beasts come back for the last of the maize.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Keep them away from that door!", "choices": [], "emotion": "yelling"}),
      ]),
      ("The Village Burns", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The beasts are gone. Reyn comes out of the smoke with a child under each arm and a third on his back.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "One, two, three. That's everyone. You can let go!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The badger steps back. The roof comes down with a roar, and nobody is under it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Show me your paws. Are you burned?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "thane", "text": "No. They're only shaking. I'm afraid of fire.", "choices": [], "name": "Old Badger", "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Then why did you go in?", "choices": [], "emotion": "confused", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "thane", "text": "The children were more afraid.", "choices": [], "name": "Old Badger"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Who are you?", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "thane", "text": "Thane. The soldiers in steel burned my forest, across the sea. I've followed them ever since. I always get there too late.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You weren't too late today.", "choices": [], "emotion": "happy"}),
      ]))

stage("2-8", "The Chief", 14, 1.0, [], "",
      ("The Chief", "camp", [
          ("N", "Evening. The granary is a black shell. Villagers sit among what they saved: a few sacks, some scorched baskets. The three children from the granary are asleep against Thane's side."),
          ("N", "An old tamandua sits on the step of the council house, straight-backed, a carved staff across her knees. She does not stand when Tezca comes."),
          ("S", "Chief Yaretzi", "serious", "So the royal house remembered us."),
          ("S", "tezca_prince", "serious", "Chief Yaretzi. I'm Tezca, son of Balam. He sent me in his name."),
          ("S", "Chief Yaretzi", None, "His son. Not his warriors."),
          ("N", "She looks over the crew."),
          ("S", "Chief Yaretzi", None, "A boy, two shield-bearers, a hyena, a fawn, a trader, a badger who walks into fire, and... whatever that is."),
          ("C", "Chief Yaretzi", [("I'm the Weaver.", ""), ("A friend.", "")]),
          ("S", "Chief Yaretzi", None, "Hm."),
          ("S", "Chief Yaretzi", "serious", "Every harvest we send your father a fifth of our maize and a fifth of our cotton, and our strongest young people carry it to him. In return, he promises us protection."),
          ("S", "Chief Yaretzi", "angry", "The raiders came down from Tetzcatlan's hills four times this year. Coyotes, we know. The ones in steel, we do not."),
          ("S", "Chief Yaretzi", "angry", "We sent runners to Tetzcatlan. Their lord sent nothing. We sent runners to Tonatitlan. Your father sent you. Today."),
          ("S", "tezca_prince", "teary", "...We came as fast as we could."),
          ("S", "Chief Yaretzi", "sad", "I know. That is what frightens me."),
          ("N", "Silence. Mazātl kneels to bind a villager's burned hand."),
          ("S", "tezca_prince", "serious", "What do you need?"),
          ("S", "Chief Yaretzi", "serious", "Seed for the spring. Walls not made of reeds. And someone to make Tetzcatlan answer for its hills."),
          ("S", "thane", "serious", "I can build walls. But first I want to see who keeps burning them."),
          ("S", "Chief Yaretzi", "serious", "Then come back when you have, badger. There will be work."),
          ("S", "Chief Yaretzi", "serious", "I will not bow to your father for help he already owes us, boy. But tell him this from me: a promise unkept is only a price."),
          ("S", "tezca_prince", "serious", "I'll tell him. Word for word."),
          ("S", "Chief Yaretzi", None, "Good."),
          ("N", "At last, she stands."),
          ("S", "Chief Yaretzi", "happy", "Then you can eat with us. There isn't much. You'll eat it anyway."),
          ("N", "Hildergrant leans over to Reyn."),
          ("S", "hildergrant", None, "I've sat at a lot of tables. She's the first to beat me without cards."),
      ]))

stage("2-9", "The White Warrior", 14, 1.0, [], "",
      ("The White Warrior", "night_ridge", [
          ("N", "Night. Tezca can't sleep. He sits on the rocks above the village, turning the iron arrowhead over in his fingers. A small armadillo girl climbs up beside him without asking."),
          ("S", "Tochi", None, "You're the prince."),
          ("S", "tezca_prince", None, "I'm the prince."),
          ("S", "Tochi", "happy", "You saved my maize."),
          ("N", "She shows him a fistful of kernels."),
          ("S", "Tochi", "happy", "I'm going to plant it."),
          ("S", "tezca_prince", "happy", "That's a good plan."),
          ("S", "Tochi", "serious", "The warrior didn't help."),
          ("S", "tezca_prince", "surprised", "...What warrior?"),
          ("S", "Tochi", None, "On the ridge, when the raiders came. A warrior in white armour, all shiny, up on the rocks. He watched the whole time."),
          ("S", "tezca_prince", None, "Maybe he was too far away to..."),
          ("S", "Tochi", "sad", "He wasn't far. I saw his eyes. They were empty. Like nobody was inside."),
          ("N", "Tezca looks up at the ridge: dark rocks, and the hills rising behind them toward Tetzcatlan. The Weaver climbs up to join them."),
          ("C", "tezca_prince", [("Did you see something?", ""), ("You should both be asleep.", "")]),
          ("S", "tezca_prince", "serious", "Tochi says there was a warrior on the ridge. Watching."),
          ("N", "Reyn's voice comes from below. He isn't asleep either."),
          ("S", "reyn", "serious", "There was. I found the tracks at dusk. Heavy, iron-shod, walking alone. Up into the hills, toward Tetzcatlan. I was letting you sleep first."),
          ("S", "tezca_prince", "determined", "Then that's where we go. At first light."),
          ("S", "thane", "determined", "I'm coming too. I've followed boots like those across a sea. I can follow them up a hill."),
          ("N", "Tlachi, from inside a blanket:"),
          ("S", "hector", "serious", "Young lord. Your father said go to the village and come home."),
          ("S", "tezca_prince", "serious", "My father said go in his name. Chief Yaretzi says his name has a price. I want to know who's making her pay it."),
          ("S", "tezca_prince", None, "Tochi, ask your chief to send her fastest runner to my father. He should hear her words, and where I've gone."),
          ("S", "Tochi", "happy", "I can do that. Can I come?"),
          ("N", "Every voice within earshot, at once: No."),
          ("N", "Tochin, half asleep:"),
          ("X", "thane"),
          ("S", "pip", None, "She can have my helmet."),
      ]))

stage("2-10", "The Hills of Tetzcatlan", 16, 1.1, [[CO, HD, IR], [CO, "boss_becerro"]], "",
      ("The Hills of Tetzcatlan", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Pine and cold stone. The crew climb after the white warrior's tracks, up into Tetzcatlan's hills. Tezca has hardly spoken since the village.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Weaver. Chief Yaretzi said a promise unkept is only a price. Is that all we are to her?", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Not if you keep it.", "reply": ""}, {"text": "Is that what you want to be?", "reply": ""}]}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "No. So we keep it.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A horn sounds, close by. A huge hound in black steel steps onto the path, with raiders on both sides of him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "enemy:boss_becerro", "text": "Orange feather. My tracker said you'd come.", "choices": [], "emotion": "angry", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "thane", "text": "Those boots. I know those boots.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "enemy:boss_becerro", "text": "An oakwarden? I thought we'd burned all of those.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Behind me, young lord.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Beside you.", "choices": [], "emotion": "determined"}),
      ]),
      ("Tetzcatlan Below", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The captain drops to one knee. The other raiders throw down their goads and run.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "enemy:boss_becerro", "text": "You think this matters? My lord has more ships than you have trees.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "thane", "text": "I know. He made them out of mine.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Who is your lord?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The captain only laughs.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "thane", "text": "I'll walk him back to Chief Yaretzi. She'll have questions. And I promised her walls.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Stage", "speaker": "enemy:boss_becerro", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "You're leaving?", "choices": [], "emotion": "sad", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "thane", "text": "Only down the hill. Call, and I'll come.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "dusk", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Below the pines a lake opens out, gold in the last light, and on it a city of white walls and dark towers: Tetzcatlan.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "The warrior's tracks go straight down. To the gate.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "Tetzcatlan. Cold lord, colder halls, best prices this side of the mountains. Smile when we go in. They charge extra for frowns.", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We go in under my father's name. Someone in there owes Chief Yaretzi an answer.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "And if they don't want to give one?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then we ask louder.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Can I do the asking?", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "No.", "choices": []}),
      ]))

def main():
    raw = open(CONTENT, encoding="utf-8").read()
    d = json.loads(raw)
    ids = {sid for sid, *_ in STAGES}
    gone = set()
    for s in d["stages"]:
        if s["id"] in ids:
            for k in ("intro", "outro"):
                if s.get(k): gone.add(s[k])
    stages = [s for s in d["stages"] if s["id"] not in ids]
    at = next((i for i, s in enumerate(stages) if s["id"] == "trial"), len(stages))
    new_stages, new_scenes = [], []
    for sid, name, level, power, waves, place, intro, outro in STAGES:
        st = {"id": sid, "name": name, "chapter": 1, "level": level, "boss": False,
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
    print("chapter 2 stages:", [s["id"] for s in new_stages])
    print("scenes added:", len(new_scenes), " enemies:", len(ENEMIES))


if __name__ == "__main__":
    main()
