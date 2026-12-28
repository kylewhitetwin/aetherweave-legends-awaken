"""The new campaign, Chapter 11: The Siege of Tonatitlan (owner-approved script, 26 Dec 2026;
doc "Sunweaver Chapter XI script: The Siege of Tonatitlan", https://claude.ai/artifact/GsQa4m3U1gmc9hxJzi4o2v).

The end of Act 1. Adds Chapter 11's 30 stages (after Chapter 10, before the hidden trial stage), their scenes, their map
places and the returned-hero, Carrasco and Aldent bosses. Run after campaign_ch10.py:

    python3 -I Tools/story/campaign_ch11.py

The owner allowed this chapter into the public repo (26 Dec). Locals and narration say "warrior", never "knight";
only Bartholomew and Sir Lucien use "knight" themselves. After the Weaver is sent away (11-27) there are no choices.
Script lines as in campaign_ch1.py. Running it again replaces Chapter 11 rather than adding it twice.
"""
import json, os, sys
import loans   # trial fighters: who the story puts in a fight, and who may be borrowed

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT

W, NM, SD, DH = "direwolf", "nightmaw", "stormdrake", "duskhorn"
HD, IH, IS = "warhound_tracker", "ironshod_hound", "ironshod_soldier"
BB, BV, BA, BC, BE, BD = ("boss_bartholomew_returned", "boss_vesper_returned", "boss_aurelian_returned",
                          "boss_caelum_returned", "boss_elden_returned", "boss_durgan_returned")
CS, AF = "boss_carrasco_steps", "boss_aldent_final"


def returned(eid, name, hero, element, tier, trait, chance, power, desc, hp=10.5, atk=2.3, df=1.6, spd=112):
    return {"id": eid, "name": name, "element": element, "hpMul": hp, "atkMul": atk, "defMul": df, "speed": spd,
            "boss": True, "tier": tier, "hero": hero, "trait": trait, "traitChance": chance, "traitPower": power,
            "desc": desc}


# fighters who are only ever lent (the content file's "lent" list): never in a pool, a list or a save. His art isn't in the repo.
LENT = [
    {"id": "balam", "name": "Balam", "title": "Great Chief", "rarity": 5, "element": "solar", "role": "Tank",
     "weapon": "Jade Macuahuitl", "personality": "Honorable",
     "quote": "",
     "skillName": "The Jade Answer", "skillType": "riposte", "ultName": "He Comes Through Me", "ultType": "bulwark",
     "ultStrike": 2.2, "ultPower": 0.3, "limited": False, "voicePitch": 0.72, "tapLines": [], "reach": "Melee", "costumes": []},
]

ENEMIES = [
    returned(BB, "Bartholomew, Returned", "bartholomew", "solar", 16, "Harden", 0.5, 0.2,
             "The white warrior, called back by Aldent's stones and bound again. He leads the first day's column.", hp=11.0, df=1.75, spd=104),
    returned(BV, "Vesper, Returned", "vesper", "arcane", 16, "TwinStrike", 0.5, 0.6,
             "The panther, called back and bound again. Nobody hears him arrive on the west causeway.", hp=9.6, atk=2.45, spd=128),
    returned(BA, "Aurelian, Returned", "aurelian", "tide", 17, "Drain", 0.45, 0.3,
             "The lion with the gold crown, bound again, at the bow of Aldent's first boat.", hp=10.8, spd=116),
    returned(BC, "Caelum, Returned", "caelum", "arcane", 17, "TwinStrike", 0.45, 0.5,
             "The snow leopard, bound again. He apologises for the rudeness, again.", hp=10.2, atk=2.4, spd=124),
    returned(BE, "Elden, Returned", "elden", "verdant", 17, "Weaken", 0.5, 0.25,
             "The teacher, bound again in the streets behind his own archive.", hp=10.0, spd=110),
    returned(BD, "Durgan, Returned", "durgan", "ember", 18, "Enrage", 1.0, 0.4,
             "The boar at the temple hill gates, fighting his own arm.", hp=12.0, atk=2.5, df=1.65, spd=108),
    {"id": CS, "name": "Captain Carrasco", "element": "ember", "hpMul": 12.5, "atkMul": 2.5, "defMul": 1.7, "speed": 124,
     "boss": True, "tier": 18, "trait": "Drain", "traitChance": 0.55, "traitPower": 0.35,
     "desc": "The vulture who cut the city's water, on the temple steps. He came for the rest.",
     "art": "ev_quetzal", "tint": [0.42, 0.3, 0.28]},
    {"id": AF, "name": "Lord Aldent", "element": "ember", "hpMul": 14.0, "atkMul": 2.6, "defMul": 1.85, "speed": 114,
     "boss": True, "tier": 19, "trait": "Sunder", "traitChance": 0.55, "traitPower": 0.3,
     "desc": "Lord of the Sable Crown, at the Sunstone. Everything is his eventually.",
     "art": "raider_captain", "tint": [0.3, 0.28, 0.34]},
]

STAGES = []
PLACE = "home"   # set from the map check: the siege is all in Tonatitlan


def stage(sid, name, level, power, waves, intro=None, outro=None, boss=False, **extra):
    STAGES.append((sid, name, level, power, waves, PLACE, intro, outro, boss, extra))


def card(name, bg, text):
    return (name, bg, [("N", text)])


# ---------------------------------------------------------------- Part 1, the plan

stage("11-1", "The Warning", 87, 1.0, [],
      ("The Warning", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Dawn over the lake. The crew comes across the south causeway at a stumbling run, bandaged and filthy. Behind them, on the eastern water, the mist lifts, and the lookouts' drums begin to beat. The first of Aldent's boats ride on the eastern water, white sails like a wall, and on every shore, the smoke of an army's cooking fires.", "choices": []}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "steps", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The city wakes all at once. By the time the crew reaches the palace, the steps are packed with people, and Balam stands at the top of them.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Father. I lost them. The stones I carried. He has them, and Ehecatepec's, and he's...", "choices": [], "emotion": "teary", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam holds up a hand. He looks at his son for a long moment: the torn sash, the empty satchel, the crew behind him, every one of them standing. Then he turns to the crowd.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "My son brought them back alive. That's enough.", "choices": [], "name": "Balam", "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The crowd goes quiet. Balam puts a hand on Tezca's shoulder and says, low, only for him:", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Now help me keep the rest of them alive.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "I'm sorry, Father.", "reply": "I'm sorry. I'm so sorry."}, {"text": "Tell me what to do.", "reply": "Tell me what to do, Father."}]}),
          ("L", {"kind": "Say", "speaker": "", "text": "Stand up straight. They're watching you.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Behind Balam, Yaotl looks out at the sails on the water.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The east. I said so.", "choices": [], "name": "Yaotl", "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mazātl pushes through the crowd, takes one look at Tlachi's arm and starts unwrapping it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Who tied this?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Me!", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "...It's good. It's really good. You're the talking one, aren't you?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Great Chief! Scouts on the south causeway! Iron boots!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
      ]))

stage("11-2", "Scouts on the South Causeway", 87, 1.6, [[IS, IS], [IS, IS, IH]],
      ("Scouts on the South Causeway", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent's scouts come along the south causeway to see how hard the city will push back. Very hard, it turns out.", "choices": []}),
      ]))

stage("11-3", "The War Council", 88, 1.0, [],
      ("The War Council", "council", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The council chamber. There is no time for ceremony: Balam has drawn the lake on the floor in maize flour from Renzo's stall. The island city in the middle, three causeways like spokes, the aqueduct running in from the springs on the western hill. Everyone is there: the council, the crew, Ari, Xico, Tzayul with his tablets, Ollin with his worried face.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Something heavy drops through the roof opening and lands on the council floor: a soldier, tied up in his own bootlaces. His boots have nails in them. Breno climbs down after him, eating a guava.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "Sorry I'm late. He runs.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "The one with the nailed boots!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the soldier's pouch is a drawing of the city: every guard, every stair, and five red marks.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Three causeways. The water. The aqueduct. So that's how he'll come. He will try all five.", "choices": [], "name": "Balam", "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "There's a sixth mark, Great Chief. Under the temple. I know every way into this city, and I don't know that one. Somebody told him.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Leave him to me. I'll get the answer.", "choices": [], "name": "Yaotl", "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Yaotl's guards carry the soldier out. Balam turns back to the map.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The causeways have their cuts, with wooden bridges over them. We lift the bridges at night and drop them by day where we choose. Let them come along the causeway. Then lift the bridge behind them.", "choices": [], "name": "Yaotl", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "And put war canoes on both sides. They come along it two by two, we hit them from the water. That's how Tlaxcatlan fights in the marshes.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "Canoes I have. My twenty, and every fishing boat on the lake. A canoe turns in its own length. A ship with white wings turns like a fat old turtle.", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "The ships aren't the danger. The timber is.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Everyone looks at him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "The carts on the road. The boats on the water are only the first few. He's building the rest on the shore, low and fast, with sails and oars. Thirteen in all, if I know him. On the water, they'll beat every canoe you have.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "I saw the yard. East shore, past the reed beds. Guarded. But they think we're too frightened to come out.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then we go tonight, and we burn it.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Tezca...", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam looks at his son. Then at Reyn, who gives a small nod.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Tonight.", "choices": [], "name": "Balam", "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "Great Chief, there's grain for two moons. Water from the aqueduct. If the aqueduct goes, we have three days. I'm sorry. I counted twice.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "And the clinic's still full of fever from the coast. Renzo's feeding forty a day. If people get hurt on the causeways, we'll need every mat in the city.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "And the stones. The ones we still have.", "choices": [], "name": "Itzel", "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "I'll take them to the temple vault myself. Only I hold the key. Whatever happens on the causeways, he will not reach them.", "choices": [], "name": "Yaotl", "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Do it.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "And me? I can't fight like Xico.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You carry every order. Every causeway, every canoe. You're my voice, Tzayul.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tzayul stands up very straight.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "And me?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "You stay by Mazātl.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "I'm a shield-bearer!", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Then bear the water jars. Somebody has to.", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tochin opens his mouth, sees Tlachi's face, and closes it.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "We hold every bridge.", "reply": "We hold every bridge. Every street."}, {"text": "We make him pay for every step.", "reply": "We make him pay for every step he takes."}]}),
          ("L", {"kind": "Say", "speaker": "", "text": "Tonatitlan has stood on this lake for two hundred years. It will stand tomorrow.", "choices": [], "name": "Balam", "emotion": "serious", "enter": "fade", "at": "centerleft"}),
      ]))

stage("11-4", "Kanek's Chart", 88, 1.0, [],
      ("Kanek's Chart", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "A cell under the palace. The guard has given Kanek a torch and a stick of charcoal, and Kanek has covered the whole wall with the lake.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Couldn't sleep. So I drew.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam and Tezca stand in the doorway, looking at the wall.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "The shallows. The old chinampa beds, from before your grandfather's time, sunk under the water. A canoe floats over them. A ship with a deep keel doesn't. Lead them over here, and here, and here, and they'll sit there like ducks on a mudbank.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Why should I trust a chart of yours?", "choices": [], "name": "Balam", "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Because I drew him the way in. Let me draw you the way to drown him.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam takes the bar from the guard and lifts it from the doorway.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "There. We've talked about charts.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "...That's it?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "", "text": "My son says you told the truth when you didn't have to. That's worth a doorway.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kanek takes out his tally book, opens it for the first time since Chalchapan, and marks one line.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What did you write?", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "\"Tonatitlan. Paid in full.\" ...Well. Not yet. But I'm optimistic.", "choices": [], "emotion": "happy"}),
      ]))

stage("11-5", "The Timber Yard", 89, 1.65, [[IS, IS], [IS, HD, HD]],
      ("The Timber Yard", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night. Two canoes slide through the reed beds on the east shore with their paddles wrapped in cloth: Ari steering, and in the bows Tezca, the Weaver, Mateo, Reyn, Xico and Pizo. Ahead, through the reeds, the glow of the boat yard: stacks of cut timber, the ribs of half-built boats on the sand, lamps, soldiers.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Twelve. Two hounds by the far stack. They change the watch at the third drum.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then this is the plan. Pizo goes under the water and cuts their guard boats loose, so nobody follows us. Xico and Mateo take the fire pots to the big stacks. Reyn watches the hounds. When the boats drift, Reyn whistles, and we light everything at once.", "choices": [], "emotion": "determined", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "And you?", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I'm with the Weaver. Somebody has to fight the twelve.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "I'll be quick. Don't light anything while I'm under it.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Pizo slips over the side without a ripple. The canoes wait. The third bell rings across the water. On the far bank, a hound lifts its head, and sniffs, and turns toward the water where Pizo is.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "...The hound. It's smelled him.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Then the plan is now.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "GO!", "choices": [], "emotion": "angry", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Xico, Mateo, the stacks!", "reply": "Xico, Mateo, the stacks! Everyone else, with me!"}, {"text": "Protect Pizo!", "reply": "Get to Pizo before the hound does!"}]}),
      ]),
      ("The Timber Yard", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards: the first stack goes up with a roar, then the second. Mateo walks along the ribs of the half-built boats throwing torches into them as if he is planting seeds. Pizo comes up out of the shallows dragging three cut ropes and grinning. Then the moon goes out. A shadow as wide as a canoe drops over the yard.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "The vulture!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Carrasco screams from above, and every lamp in the soldiers' camp beyond the yard comes alight at once.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "That's a hundred of them, prince. Your call.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Back to the canoes! We've done enough!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerleft"}),
      ]))

stage("11-6", "Fire on the Water", 89, 1.65, [[SD, IS], [SD, SD, IS]],
      ("Fire on the Water", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Across the dark lake, with the yard burning behind them, half Aldent's boats on fire, and Carrasco diving at the canoes again and again. Ari roars the rowing song. Everyone rows, even Mateo.", "choices": []}),
      ]))

stage("11-7", "Aldent's Answer", 90, 1.0, [],
      ("Aldent's Answer", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Morning. The crew stands on the eastern wall, watching the boat yard smoke.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Half. He'll build with half.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Half is better than thirteen.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Breno drops down from the watchtower roof.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "The spy's gone. Yaotl says he got loose in the night and ran.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He escaped?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "Not with those knots, he didn't.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Out on the water, on the deck of Aldent's flagship, a light rises: gold, then many colours at once, like sun through a crowd of shards. On the far shore of the lake, six shapes stand up in the light where nobody was standing before.", "choices": []}),
          ("L", {"kind": "Picture", "label": "cg_06_six_in_chains"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A grey wolf warrior in white armour, with a white plume. A black panther. A lion with a gold crown. A snow leopard in a long dark coat. An owl with ink-stained fingers. A great boar with a sword taller than Tochin. Chains of light run from all six of them back across the water to the flagship.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "...The white warrior.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "No. No, no. We freed them. We freed every one of them.", "choices": [], "emotion": "teary"}),
          ("L", {"kind": "Say", "speaker": "", "text": "He called them back. With the stones.", "choices": [], "name": "Itzel", "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He had three stones. Three can't call six.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "...No. They can't.", "choices": [], "name": "Itzel"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then he had more than we knew.", "choices": [], "name": "Yaotl", "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A great horn sounds from the flagship. Then a voice comes across the water, deep and slow, and for the first time it is not Neli's. It is Aldent's own, in their own tongue.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Prince of Tonatitlan. I have learned your language. I wanted you to understand every word.", "choices": [], "name": "Aldent", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Here are your friends. They have come home to you. One a day, until you open your gates.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the deck beside him, Neli stands with her hands folded and says nothing at all.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "She isn't translating.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He doesn't need her any more. He learns everything he means to take.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then we fight our friends.", "choices": [], "name": "Balam", "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "We beat them once.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We freed them once. That's different.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "We'll free them again.", "reply": "We'll free them again. Every one of them."}, {"text": "He'll pay for this.", "reply": "He'll pay for this. I swear it."}]}),
      ]))

stage("11-8", "The North Causeway", 90, 1.7, [[IS, IS, IS], [IS, IS, IH]],
      ("The North Causeway", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The first day. Aldent's soldiers come along the north causeway in a long column with a warrior in white armour at their head. The bridges go up and down as Yaotl planned, and Xico's canoes hit the column from both sides.", "choices": []}),
      ]))

stage("11-9", "Boss: The White Warrior", 91, 1.75, [[IS, IS], [BB]],
      ("Boss: The White Warrior", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the last cut before the city, the column stops. The white warrior walks on alone across the bridge. His eyes are empty. On the wall above, Tochin drops his water jar.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "White warrior!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tochin is over the wall and down onto the causeway before anyone can grab him. He holds something up: a white plume, the one that drifted down in Tetzcatlan when the warrior faded.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "I kept it, sir. You asked me whose sun that was. Do you remember?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The warrior stops. Something moves behind his eyes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bartholomew", "text": "...Child. Stand... aside.", "choices": [], "enter": "fade", "at": "right", "name": "White Warrior"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "It's ours, sir. That sun is ours. And you're not taking it.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Tochin! Behind me! Now!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Choice", "speaker": "hector", "text": "", "choices": [{"text": "Tochin, get back!", "reply": "Back, Tochin! Shield up, and stay behind me!"}, {"text": "Tlachi, cover him!", "reply": "I've got him! Everyone, on the warrior!"}]}),
      ]),
      ("Boss: The White Warrior", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, the warrior goes down on one knee on the causeway stones. Tezca runs toward him, and the chain of light pulls tight. It drags the warrior backward along the causeway, armour scraping, toward the shore and Aldent's lines, while Tezca grabs at nothing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I can't hold it! The stone's not in anyone's hand but his!", "choices": [], "emotion": "frightened", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "We'll get you back, sir! I promise!", "choices": [], "emotion": "teary", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the wall, afterwards, Tlachi finds Tochin still holding the plume.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "You disobeyed me.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Yes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "A shield-bearer stands in front of his warrior.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "He isn't your warrior.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "He will be. When we get him back.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi looks at him for a long moment.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "...Then keep that plume dry, shield-bearer.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tochin nods so hard his helmet slips over his eyes.", "choices": []}),
      ]))

stage("11-10", "Night on the Walls", 91, 1.0, [],
      ("Night on the Walls", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night. The city doesn't sleep. Fires along the walls, and between them, the defenders in pairs.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the north wall, Bram and Xico sit with their backs to the parapet.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Tomorrow, or the day after, it'll be the boar.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "He's mine.", "choices": [], "emotion": "determined", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "I've wanted him since the feast in Tlaxcatlan.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "I know. He's still mine.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "...Before you went south, I asked the prince for the name of the one who sells the steel.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca, passing along the wall with a torch, stops.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Aldent. His name is Aldent.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Good. Now I know what to shout.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "garrick_forge_night", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the forge, the coals are white. A bronze spearhead lies on the anvil, folded over like a leaf. There are forty more on the floor.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "garrick", "text": "Good bronze. I made it. And it bends on their armour.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Then we fight with what bends.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Garrick looks at the heap by the wall: helmets, boots and broken swords, dragged in from the causeway. Nsaku sits beside it on an upturned basket.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "griff", "text": "You'll have to tell him some time, old friend. Might as well be while there's still a wall.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "garrick", "text": "...I can work that.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Nobody here works iron.", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Say", "speaker": "garrick", "text": "I'm not from here. I came on one of their ships, twelve years ago. I was the smith.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "griff", "text": "He heard me breaking my chain. All night, with a rock. He never called anybody.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "The arrowhead. You said you couldn't make that if you tried.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "garrick", "text": "I lied. I made swords once, for a lord who never left his castle. I swore I was done. If the palace knew, they'd have asked me for more.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "They'd have been right to.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "garrick", "text": "Maybe. But nobody's asking me tonight. I'm telling you. I want to make them.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi picks a dented helmet off the heap and holds it out to him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "What do you need?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "garrick", "text": "Hotter coals. And every one of these you can carry.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "By morning there are steel shields along the north wall, and they don't bend. From the end of the street, you can hear Garrick humming.", "choices": []}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "night", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the clinic behind Renzo's stall, every mat is full. Mazātl is wringing out a cloth for the hundredth time.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "It's the fever from the coast. It's in the north quarter now. Children, mostly.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "renzo", "text": "Then we feed them, and keep them cool, and we count.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "I'm tired of counting.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "renzo", "text": "Count anyway. Twenty-three yesterday. Twenty-five today. One more every day is still one more.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the east wall, Reyn hands Mateo a water gourd without looking at him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "You're still watching me.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Every night.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Good.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "You burned his yard. You rowed. Badly.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "...Is that trust?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "It's water. Drink it.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the palace roof, Tezca sits with the Weaver, looking out at the ships' lanterns on the lake.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "When this is over... will you go home? Back through the Sunstone?", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "I'm staying.", "reply": "Good."}, {"text": "(Say nothing.)", "reply": "You don't have to answer."}]}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I don't know who I'd be without you. I don't think I'd be anyone.", "choices": [], "emotion": "teary"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Down in the street, Kusi and Tavi run past with messages, one on each side of the canal, racing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Left at the third bridge, right at the... no, wrong city!", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "You run like you're on stairs!", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "I am always on stairs!", "choices": [], "emotion": "happy"}),
      ]))

stage("11-11", "The West Causeway", 92, 1.75, [[IS, IH], [IS, IS, IH]],
      ("The West Causeway", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The second day, at dusk. The west causeway, and the torches along it going out one by one, as if something is walking past them.", "choices": []}),
      ]))

stage("11-12", "Boss: Vesper", 92, 1.8, [[IH, IH], [BV]],
      ("Boss: Vesper", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The last torch goes out. A black panther steps out of the dark among the defenders, twin daggers drawn, his eyes empty. Nobody heard him come. Tochin, on the wall with Tlachi, knows him at once.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Vesper!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The panther doesn't stop.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Vesper! That's your name! You told me to remember it, and I did! I remembered!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The panther stops. Just for a breath. His mouth moves.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "vesper", "text": "...The one who waved.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then the chain of light pulls, and he moves again, faster than anything.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "He's still in there. Bring him down gently if you can!", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Choice", "speaker": "hector", "text": "", "choices": [{"text": "Surround him!", "reply": "Ring him with shields! Don't let him in the dark!"}, {"text": "Light the torches!", "reply": "Torches! Every torch! He can't hide in the light!"}]}),
      ]),
      ("Vesper", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, the panther falls among the torches, and the chain drags him back into the dark along the causeway. Tochin stands at the cut, shouting after him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "I'll keep remembering! Every day! You hear me?", "choices": [], "emotion": "yelling", "enter": "fade", "at": "left"}),
      ]))

stage("11-13", "The Split", 93, 1.0, [],
      ("The Split", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Dawn of the third day. Tzayul comes up the palace stairs so fast he has to hold the wall.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Two attacks! The new boats are coming across the lake, and the lion with the gold crown is on the first one! And the south causeway, the snow leopard!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Both at once. He's learned we can't be everywhere.", "choices": [], "name": "Balam", "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then we split. I take the lake, with Ari and Kanek, and Xico and Pizo. Kanek's shallows. We run the boats aground.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "My shallows. Finally, a chart I'm proud of.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Bram. You take the south causeway.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Me? I hit things, prince. I don't lead.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You were champion of the Pit for three summers. They'll follow you. Tlachi goes with you, and Mateo, and Reyn, and Kusi.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Tezca. I go where you go.", "choices": [], "emotion": "determined", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Not today. The snow leopard called you the honest one. He'll remember. Make him remember.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi looks at Balam. Balam nods.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Good call.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You said you'd tell me when they're bad.", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "I just did. The other way.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Meet back here at sunset.", "reply": "Sunset, here. All of you. That's an order."}, {"text": "Don't lose.", "reply": "Don't lose. I mean it."}]}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Ha! Now he gives orders. Come on, then. Let's go and hit a cat.", "choices": [], "emotion": "happy"}),
      ]))

stage("11-14", "War Canoes", 93, 1.8, [[SD, SD], [SD, IS, SD]],
      ("War Canoes", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The lake. A hundred canoes against Aldent's new boats, low and fast, with sails and oars. Ari roars the rowing song. Kanek stands in the bow with his chart, calling the turns. One by one the canoes lead the boats over the drowned chinampa beds, and the first keel hits the mud with a crunch.", "choices": []}),
      ]))

stage("11-15", "Boss: Aurelian on the lake", 94, 1.85, [[IS, IS], [BA]],
      ("Boss: Aurelian on the lake", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Team one. The lead boat is stuck fast on the shallows. On its bow stands a young lion with a gold crown in his mane and a slim sword in his hand. His eyes are empty.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "aurelian", "text": "Forgive me. I am not permitted to lose.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You said that in Chalchapan. And then you said you'd never stand in someone else's harbour again. Do you remember? You said it to me.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The lion's sword wavers.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "aurelian", "text": "...Prince. I owe you a kingdom.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then don't take mine!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Board the boat!", "reply": "Board her! Before she floats off the mud!"}, {"text": "Ari, ram her!", "reply": "Ari! Ram her!"}]}),
      ]),
      ("Aurelian", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, the lion goes down on the deck, and the chain drags him over the side and away across the water. The boat stays where it is, on the mud.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "One boat on the mud. Somebody mark that down. No, I'll mark it.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
      ]))

stage("11-16", "Boss: Caelum on the south causeway", 94, 1.85, [[IS, IH], [BC]],
      ("Boss: Caelum on the south causeway", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Team two. At the same hour, on the south causeway, a snow leopard in a long dark coat walks up to Bram's line and bows, deep and elegant.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "Forgive the rudeness. Again.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "His eyes find Tlachi, and something like a smile pulls at his empty face.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "The honest one. You still have the face for it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "And you still talk too much.", "choices": [], "emotion": "angry", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Everybody, on the cat!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Choice", "speaker": "bram", "text": "", "choices": [{"text": "Tlachi, take the front!", "reply": "Tlachi, front! Mateo, his left! I'll take the middle!"}, {"text": "Bram, hit him!", "reply": "Gladly!"}]}),
      ]),
      ("Caelum", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, the snow leopard falls on the causeway. As the chain drags him away, he looks back at Tlachi.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "Don't lose it.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At sunset, both teams come back to the palace. Every one of them.", "choices": []}),
      ]))

stage("11-17", "The Aqueduct", 95, 1.85, [[IS, IS, HD], [IS, IS, IS]],
      ("The Aqueduct", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Before dawn on the fourth day, the drums on the western hill. Carrasco's company has struck where the aqueduct leaves the springs. The crew races across the west causeway and up the hill, too late: the stone channel is broken open, the water pouring away into the hillside, and Carrasco perched on the broken arch, laughing like gravel.", "choices": []}),
      ]))

stage("11-18", "Thirst", 95, 1.0, [],
      ("Thirst", "market_eve", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Three days later. Lines at the last cisterns, from dawn to dark. Ollin stands at the front of one with a cup and a tally board.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "One cup each. Children two. The fever wards three. I'm sorry. I'm sorry. Next.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the clinic, Mazātl kneels between two mats with an empty jar.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "The fever's worse without water. They burn, and there's nothing to cool them with.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "renzo", "text": "Then we use what we have, fawn. And we count.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "steps", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the temple plaza, Itzel stands on the steps and speaks to a thirsty crowd. Yaotl stands beside her.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "For fifty years the Sunstone slept. For fifty years, no ships. The year it woke, the ships came. I only tell you what the stars tell me.", "choices": [], "name": "Itzel", "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She doesn't say his name. She doesn't have to. Heads turn, one after another, toward Tezca at the back of the crowd.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Don't listen to her.", "choices": [], "emotion": "angry", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "She isn't wrong.", "choices": [], "emotion": "grieving", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "She is. He would have come anyway. I was on his ships. I know.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "That evening, behind the council chamber, Balam catches Itzel by the arm.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Itzel. Not in front of the people.", "choices": [], "name": "Balam", "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The people are thirsty, Balam. They want a reason.", "choices": [], "name": "Itzel", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then give them water. Not a reason.", "choices": [], "name": "Balam", "emotion": "angry"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "night", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the north wall, the wind turns. Pizo lifts his nose, and lifts it again.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Prince. There's sweet water on the wind.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "The aqueduct's gone.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Not the aqueduct. Under it. There's an old spring at the foot of the hill, where the turtles go. I can smell it from here. It's right under their camp.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca looks at the dark shore, at the enemy's fires along it. Then he turns round, and his voice is different.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Tzayul. Get me Ari, Kusi, Tochin and Tavi. And every jar in the city.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "We go tonight.", "reply": "We go tonight. Quietly."}, {"text": "It's madness. Let's do it.", "reply": "It's mad. That's why they won't be watching."}]}),
      ]))

stage("11-19", "The Spring Run", 96, 1.9, [[IS, IH], [IS, IS, IH]],
      ("The Spring Run", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Midnight. A line of canoes creeps along the western shore under the enemy's fires, so close they can hear the soldiers snoring. Pizo in the first canoe, nose up.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Left. Left. Here.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Under the hill, between two roots, a spring bubbles up into a little pool, cold and sweet. Kusi is already tying jars together on a long cord, one after another, faster than anyone can count.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "A knot for every jar. Tochin, take the end. Tavi, run it to the canoes. Don't spill. Don't talk. Don't... sneeze, Ari.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "ari", "text": "I wasn't going to sneeze.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Ari sneezes. On the hill above them, a lamp turns.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Fill the last jars! Everyone else, hold them off!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Hold the spring!", "reply": "Hold the spring until the last jar's full!"}, {"text": "Protect the canoes!", "reply": "Guard the canoes! The water is all that matters!"}]}),
      ]),
      ("The Spring Run", "steps", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards: dawn on the palace steps. Children drinking from the jars, two hands round each cup. The crowd that turned to look at Tezca yesterday is looking at him again. Someone starts to cheer, then everyone. On the steps above, Balam watches his son.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "That was your plan.", "choices": [], "name": "Balam", "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "It was Pizo's nose.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "It was your plan.", "choices": [], "name": "Balam", "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Behind Balam, Itzel watches without a word. Beside her, Yaotl does not cheer.", "choices": []}),
      ]))

stage("11-20", "The Breach", 96, 1.9, [[IS, IS, IH], [IS, IH, IH]],
      ("The Breach", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The ninth day. Aldent's last boats, and a great iron-headed ram, hit the eastern wall at the same moment. It holds. It holds. It doesn't. Soldiers pour through into the temple district.", "choices": []}),
      ]))

stage("11-21", "Boss: Elden in the temple district", 97, 1.95, [[IS, IS], [BE]],
      ("Boss: Elden in the temple district", "market_eve", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The streets behind the archive, where the schoolroom is. A dozen students are hiding behind an overturned stall. In the middle of the street stands an old owl with ink-stained fingers, a book of spells open in one hand, and his eyes are empty.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "Children. Run. Run, I said. I can't... stop...", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Elden! It's us!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The owl's head turns. In the great round eyes, for a moment, he is there.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "Tezca. Stop me. Please. Before I hurt someone I've taught.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "...That's twice I've had to ask you. How tiresome.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Get the children behind us! Kusi, with me!", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Shield the students!", "reply": "Get between him and the children!"}, {"text": "Get the book!", "reply": "The book! Knock it out of his hands!"}]}),
      ]),
      ("Elden", "market_eve", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, the owl sits down in the middle of the street, very suddenly, the way he did on the star tower's roof. The chain pulls him backward over the stones toward the breach. One of the students runs after him with his painted book, which has fallen from his hands.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "Keep it, dear. I'll want it back.", "choices": [], "enter": "fade", "at": "left"}),
      ]))

stage("11-22", "The Hill Road", 97, 1.95, [[IS, IS, IS], [IS, IS, IH]],
      ("The Hill Road", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Up the hill road toward the temple, house by house, with the fever in half the houses and soldiers in the other half. Xico at the front, shouting the one name he has been waiting to shout.", "choices": []}),
      ]))

stage("11-23", "Boss: Durgan at the temple hill gates", 98, 2.0, [[BD]],
      ("Boss: Durgan at the temple hill gates", "steps", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The gates of the temple hill. In front of them, a great boar with a sword taller than Tochin, eyes empty, chain of light running back from his chest to a soldier behind him who holds a glowing stone on a pole like a lantern. Bram steps out alone.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Boar. Just you and me.", "choices": [], "emotion": "determined", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Bram, don't be...", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "He's mine, Xico.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The boar's jaw works. He is fighting the words out, one at a time.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "Hit harder, crocodile. I can't stop my arm.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
      ]),
      ("Durgan", "steps", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mid-fight: while the two of them crash back and forth across the gateway, Xico slips round the edge of the fight with the Weaver behind him. He reaches the soldier with the stone, knocks him flat, and holds the shard up. He could keep it. He could take the fight. He looks at Bram, and throws the shard to the Weaver.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Bram! He's all yours! Fair and square!", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Picture", "label": "cg_18_a_hair_away"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The Weaver closes both hands round the stone. The chain between it and the boar snaps. Durgan's sword stops in mid-swing, a hair from Bram's head. The boar looks down at his crocodile, and his eyes are his own.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "Still owe you... that mead.", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Next life. You're buying.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The boar laughs, the big laugh from the feast hall, and the light takes him, and he is gone.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "durgan", "text": "", "exit": "light", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "...Xico. You wanted him since Tlaxcatlan.", "choices": [], "emotion": "teary"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "You needed him more. Don't tell anyone.", "choices": [], "emotion": "embarrassed"}),
      ]))

stage("11-24", "The Last Night", 98, 1.0, [],
      ("The Last Night", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The city has fallen back to the temple hill. Night, on the great steps, with the lower city burning below. Balam sits on the top step with his jade sword across his knees. Tezca sits down beside him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "When I was your age, my father brought me up here to see the Sunstone. Asleep, covered in dust. He said, a chief keeps it sleeping. That's all. Keeps it sleeping.", "choices": [], "name": "Balam", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "And I woke it.", "choices": [], "emotion": "grieving", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "You woke it to find a friend. Not to start a war. Those aren't the same thing, whatever anyone tells you.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They watch the fires for a while.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I used to say a ruler keeps his people safe. In the mountains, you told a king that a ruler keeps them together. Tlachi told me. You were right, and I was too proud to say it.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You're saying it now.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I'm saying it now.", "choices": [], "name": "Balam", "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Footsteps on the steps below. The crew, and Yaotl with them.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Tomorrow they come up these steps. All of them. Tlachi, you hold the steps with my son. Whatever happens, bring him back.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I always do.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "And you, Great Chief?", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "I'll be at the Sunstone. If he wants it, he comes through me.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Every way into the Sun Chamber is guarded. I've seen to it myself.", "choices": [], "name": "Yaotl", "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Mateo. You fought my son twice and lost twice. Fight beside him once, and win.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Yes.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Stay with us, Father.", "reply": "Stay on the steps with us, Father. Please."}, {"text": "We'll hold.", "reply": "We'll hold, Father. I promise."}]}),
          ("L", {"kind": "Picture", "label": "cg_19_last_embrace"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam stands, and pulls his son up with him, and holds him for a long moment. He doesn't say anything else. He goes up into the dark toward the Sunstone.", "choices": []}),
          ("L", {"kind": "Picture"}),
      ]))

stage("11-25", "The Temple Steps", 99, 2.0, [[IS, IS, IH], [IS, IH, IH]],
      ("The Temple Steps", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Dawn. They come up the steps: soldiers, hounds, everything Aldent has left, wave after wave. The crew holds every step for as long as a step can be held.", "choices": []}),
      ]))

stage("11-26", "Boss: Captain Carrasco", 99, 2.05, [[IS, IS], [CS]],
      ("Boss: Captain Carrasco", "steps", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Halfway up, a shadow falls across the steps. Carrasco lands in front of the crew, wings wide, his red coat black with soot, and shrieks something in his own tongue.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He says he cut your water. He says he burned the river. He says he has come for the rest.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "And what do you say?", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I say, the village.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Weaver, stay close to Tezca. Everyone else, with Mateo!", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Choice", "speaker": "hector", "text": "", "choices": [{"text": "Bring him down!", "reply": "Bring him down! Don't let him get in the air!"}, {"text": "Hold the steps!", "reply": "Hold the steps! Make him come to us!"}]}),
      ]),
      ("Captain Carrasco", "steps", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, the vulture tumbles down the temple steps, over and over, and comes to rest at the bottom. He doesn't get up again.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "For the village.", "choices": [], "emotion": "determined", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Breno comes up the steps at a run. For once, he isn't smiling.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "The vault's empty. The stones are gone.", "choices": [], "emotion": "frightened", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Breno...", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "You said you'd ask me. So ask me.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "...Was it you?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "No. And nobody picked that lock. It was opened with a key.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then light, from the very top of the temple: gold, then every colour at once, pouring out of the Sun Chamber into the morning sky.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "The Sunstone. Father!", "choices": [], "emotion": "frightened", "enter": "fade", "at": "centerright"}),
      ]))

stage("11-27", "The Sunstone", 100, 0.134, [[AF]],
      ("The Sunstone", "sanctum", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The Sun Chamber. The guards Yaotl promised are not there. Tezca and the Weaver come through the door at a run.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The Sunstone is awake. Every shard is set in it, burning: the ones Aldent took at Ehecatepec, and others. Tezca knows them. They were in the vault.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Those are ours. Those were in the vault...", "choices": [], "emotion": "confused", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In front of the Sunstone stands Lord Aldent, who came in by a way that should not exist. Between Aldent and the Sunstone stands Balam, alone, jade sword in his hand.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Far below, all over the city, the chains of light snap at once. On the north causeway a grey wolf warrior lifts his head, and his eyes are his own.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "You're late, little prince. Your father isn't.", "choices": [], "name": "Aldent", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Tezca. Stay back.", "choices": [], "name": "Balam", "emotion": "serious", "enter": "fade", "at": "centerleft"}),
      ]),
      ("The Sunstone", "sanctum", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam has fought the way the city has fought for nine days, and for a moment he is winning. Then Aldent's broad sword goes past the jade one, and Balam falls in front of the Sunstone, and the jade sword rings on the floor.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "FATHER!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent steps over Balam. He looks at the Weaver, the way he looked at the Weaver on the pyramid, and smiles.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The Sunstone brought you here. The Sunstone can take you home.", "choices": [], "name": "Aldent", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He lays his hand on the Sunstone, and it obeys him. Light comes up through the floor around the Weaver, lifting, pulling. The thread between Tezca and the Weaver goes tight as a bowstring.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "(Hold on to Tezca.)", "reply": "Don't let go! Don't let go!"}, {"text": "(Reach for him.)", "reply": "I've got you! I've got you!"}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The light takes the Weaver anyway. Tezca's hands close on nothing. The thread goes slack, and then it is simply gone.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "There. Now you are only a boy.", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Picture", "label": "cg_07_father_falls", "at": "up"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca kneels by his father, and picks up the jade sword.", "choices": []}),
      ]))

stage("11-28", "Boss: Aldent, one on one", 100, 2.1, [[AF]],
      ("Boss: Aldent, one on one", "sanctum", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca stands up with his father's sword. Aldent laughs, deep and slow.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "You can't win, boy. Everything is mine eventually.", "choices": [], "name": "Aldent", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "My father said a chief keeps his people safe. I'm keeping them safe from you.", "choices": [], "emotion": "determined", "enter": "fade", "at": "right"}),
      ]),
      ("Aldent", "sanctum", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards: the jade sword goes in under the black and silver. Aldent looks down at it, surprised, as if it were the first thing in his whole life he hadn't expected.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...Early.", "choices": [], "name": "Aldent", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Picture", "label": "cg_20_wheel_breaks"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He falls. And the Sunstone, burning with every shard at once and no hand to hold it, cracks. The crack runs round its rim with a sound like the sky tearing. Half of the Sunstone vanishes into light, the way the Weaver went. The other half crashes to the floor, and most of the shards fly out of it like sparks, out of the windows, over the city, over the lake, far away in every direction. A few fall ringing to the floor. Tezca is thrown against the wall, and the world goes dark.", "choices": []}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "drop", "choices": [], "name": "Aldent"}),
      ]))

stage("11-29", "The Burning City", 101, 1.0, [],
      ("The Burning City", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Across the city, one by one, the freed heroes begin to fade.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the north causeway, the grey wolf warrior finds Tochin in the smoke and puts a gauntleted hand on his head.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bartholomew", "text": "Bartholomew. My name is Bartholomew. Keep the plume, shield-bearer.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the mud of the shallows, the lion with the gold crown bows toward the palace.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "aurelian", "text": "Aurelian. Remember the name, prince. I owe you a kingdom, and I'll find a way to pay it.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the west causeway, the black panther says his own name once, quietly, like someone who has finally remembered it. On the south causeway, the snow leopard looks at the burning city.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "caelum", "text": "Caelum. We were never properly introduced. Terribly beautiful, this city. Again.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They are gone. Only the owl stays, sitting in the archive street with his painted book in his lap, too hurt to stand, while Mazātl kneels beside him with a cloth. He was born here. He has nowhere else to fade to.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "bartholomew", "text": "", "exit": "light", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "aurelian", "text": "", "exit": "light", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "caelum", "text": "", "exit": "light", "choices": []}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "sanctum", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The Sun Chamber. Tezca wakes beside his father. Half the Sunstone lies cracked on the floor. Yaotl is standing in the doorway, and Tlachi and Mateo are behind him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Tlachi. The south causeway's burning, and the wounded are trapped. Get them out. Mateo, the steps. There are still soldiers on the steps.", "choices": [], "name": "Yaotl", "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Tezca...", "choices": [], "emotion": "grieving", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Go! I'll stay with the prince.", "choices": [], "name": "Yaotl", "emotion": "angry"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They go. Yaotl kneels beside Tezca. For a moment his voice is gentle.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "He fought well. Your father. He always did.", "choices": [], "name": "Yaotl"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca can't speak.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The Sunstone slept for fifty years, Tezca. You woke it.", "choices": [], "name": "Yaotl", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The ships only sat and waited, until you did. Then you carried the stones out to him, and he took them.", "choices": [], "name": "Yaotl", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Your father died at the stone you woke.", "choices": [], "name": "Yaotl", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "You called yourself its keeper. It kept you. Every chain it broke, it broke. Every door it opened, it opened. You only held its hand.", "choices": [], "name": "Yaotl", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "That's not... My friends, they...", "choices": [], "emotion": "teary", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "They followed the Weaver, boy. Not you.", "choices": [], "name": "Yaotl", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "It's gone now. And look what's left. A confused child in a burning city.", "choices": [], "name": "Yaotl", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "You said a ruler keeps his people together. Look at them.", "choices": [], "name": "Yaotl", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "They will never kneel to you. Not after tonight.", "choices": [], "name": "Yaotl", "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca is crying, hard, the way he hasn't since he was small.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then what do I do?", "choices": [], "emotion": "teary"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Yaotl puts a hand on his shoulder, softly, as if he is giving him a gift.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Go. Tonight, while they're still fighting the fires. Go far, and don't come back. It's the last thing you can do for them.", "choices": [], "name": "Yaotl"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "night", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night. The canals of the lower city, red with fire. A small canoe slips out from under the palace, with one paddler. Before he went, Tezca laid his one orange feather on his father's chest, and his father's sword beside him.", "choices": []}),
      ]))

stage("11-30", "The Exile", 101, 1.0, [],
      ("The Exile", "steps", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Dawn. Ash falling like snow. The people gather at the palace steps, the ones who are left. Yaotl stands at the top, holding half of the Sunstone. Itzel stands beside him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "People of Tonatitlan. Your Great Chief is dead. He died at the stone his son woke. The prince woke it, and the enemy came ashore. The prince carried our stones to the enemy. And last night, while you fought his fire, the prince ran.", "choices": [], "name": "Yaotl", "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A sound goes through the crowd.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "He has left the throne. He has left you. Until the Sunstone is whole again, I will hold this city.", "choices": [], "name": "Yaotl", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "It is true. The Sunstone answered a child who had no right to wake it. The stars told me so.", "choices": [], "name": "Itzel", "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the foot of the steps, Tlachi stands very still.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "He wouldn't.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He turns and runs. Down to the canals, shouting a name. Behind him the others follow: Tochin with a white plume in his fist, Bram, Xico, Kusi, Mazātl.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the Sun Chamber, Mateo finds Balam's jade sword on the floor beside the Great Chief, and picks it up.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the water stairs, Reyn crouches over the mud.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "One canoe. One paddler. West. In the night.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Then we go west!", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Tlachi. It's hours old. He doesn't want to be followed.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "I check my list every night. Everyone came back. Every night, everyone came back...", "choices": [], "emotion": "teary", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He runs his finger down the list, and stops at the name at the top.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "...There's one missing.", "choices": [], "emotion": "grieving"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi stands on the last step, looking out at the empty lake, and shouts it anyway, the order Balam gave him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I'll bring you back! I always do! Tezca!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody answers.", "choices": []}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "council", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the empty council chamber, Itzel lays the half of the Sunstone, and the few shards that fell, on the cushion where the stones always lay, and goes out to the wounded. Yaotl waits until her footsteps are gone. Then he looks at the stones on the cushion, and speaks to no one at all.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The boy took the blame. The stones are mine.", "choices": [], "name": "Yaotl", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "High in the roof beams, a weasel with a dark mask holds his breath. Nobody ever looks up.", "choices": []}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "dawn", "choices": []}),
          ("L", {"kind": "Picture", "label": "cg_08_far_shore", "at": "up"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The far shore of the lake, at sunrise. A small canoe pulled up in the reeds. A boy sits on the bank with no feather, no father, no friend, and no city, looking back across the water at the smoke.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He doesn't go back.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "End of Act 1.", "choices": []}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Stage", "speaker": "", "text": "A stone can break. Time does not stop for it.\nTezca's story does not end here.\nACT 2: THREADS OF RETURN\nThe story continues.", "react": "card", "choices": []}),
      ]))

def scene_with_title(sid, title, bg, lines):
    """scene(), plus the end-of-act title card: a ("TITLE", "row|row|...") tuple becomes a Stage line with react "card"
    (full-screen black, one row per line; an all-capitals row is large and gold)."""
    plain = [l for l in lines if l[0] != "TITLE"]
    s = scene(sid, title, bg, plain)
    for l in lines:
        if l[0] == "TITLE":
            s["lines"].append({"kind": "Stage", "speaker": "", "text": "\n".join(l[1].split("|")), "react": "card", "choices": []})
    return s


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
    for sid, name, level, power, waves, place, intro, outro, boss, extra in STAGES:
        st = {"id": sid, "name": name, "chapter": 10, "level": level, "boss": boss,
              "intro": "", "outro": "", "power": power, "place": place,
              "waves": [{"enemies": w} for w in waves]}
        st.update(extra)
        if intro: st["intro"] = "stage_" + sid; new_scenes.append(scene_with_title("stage_" + sid, *intro))
        if outro: st["outro"] = "stage_" + sid + "_after"; new_scenes.append(scene_with_title("stage_" + sid + "_after", *outro))
        new_stages.append(loans.apply(st))
    d["stages"] = stages[:at] + new_stages + stages[at:]
    d["stories"] = [s for s in d["stories"] if s["id"] not in gone] + new_scenes
    eids = {e["id"] for e in ENEMIES}
    d["enemies"] = [e for e in d["enemies"] if e["id"] not in eids] + ENEMIES
    lent = {c["id"] for c in LENT}
    d["lent"] = [c for c in d.get("lent", []) if c["id"] not in lent] + LENT
    with open(CONTENT, "w", encoding="utf-8") as f:
        f.write(json.dumps(d, ensure_ascii=False, indent=1) + ("\n" if raw.endswith("\n") else ""))
    print("chapter 11 stages:", [s["id"] for s in new_stages])
    print("scenes added:", len(new_scenes), " enemies:", len(ENEMIES))


if __name__ == "__main__":
    main()
