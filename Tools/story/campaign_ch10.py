"""The new campaign, Chapter 10: Ehecatepec (owner-approved script, 26 Dec 2026;
doc "Sunweaver Chapter X script", https://claude.ai/artifact/9QKdLkD1479bS6E3BREAVf).

Adds Chapter 10's 16 stages (after Chapter 9, before the hidden trial stage), their scenes, their map places and the
bound Durgan and Lord Aldent bosses. Run after campaign_ch9.py:

    python3 -I Tools/story/campaign_ch10.py

Kanek confesses he sold the charts; the holy city has opened its gates to Aldent; the crew arrives too late, frees
Durgan, loses to Aldent (he takes the shards Tezca carries) and races his army home. The killing is never shown.
Script lines as in campaign_ch1.py. Running it again replaces Chapter 10 rather than adding it twice.
"""
import json, os, sys
import loans   # trial fighters: who the story puts in a fight, and who may be borrowed

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT

C, W, SD, RW, DH, NM = "cinderbat", "direwolf", "stormdrake", "rootwyrm", "duskhorn", "nightmaw"
HD, IH, IS = "warhound_tracker", "ironshod_hound", "ironshod_soldier"
DB, AL = "boss_durgan_bound", "boss_aldent"

ENEMIES = [
    {"id": DB, "name": "Durgan, Bound", "element": "ember", "hpMul": 10.2, "atkMul": 2.25, "defMul": 1.55, "speed": 110, "boss": True, "tier": 15,
     "hero": "durgan", "trait": "Enrage", "traitChance": 1.0, "traitPower": 0.4,
     "desc": "Aldent's greatest soldier, bound by the holy city's own stone. He said no. It didn't matter."},
    {"id": AL, "name": "Lord Aldent", "element": "ember", "hpMul": 11.5, "atkMul": 2.35, "defMul": 1.7, "speed": 112, "boss": True, "tier": 16,
     "trait": "Sunder", "traitChance": 0.5, "traitPower": 0.3,
     "desc": "A great bull of the Sable Crown in black and silver. Everything is his eventually. He is only early.",
     "art": "raider_captain", "tint": [0.36, 0.34, 0.4]},
]

STAGES = []


def stage(sid, name, level, power, waves, place, intro=None, outro=None, boss=False):
    STAGES.append((sid, name, level, power, waves, place, intro, outro, boss))


def card(name, bg, text):
    return (name, bg, [("N", text)])


stage("10-1", "Kanek's Confession", 78, 1.0, [], "home",
      ("Kanek's Confession", "steps", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night, at the foot of the palace steps, on the evening they came home. Kanek turns his tally book over in his hands, and doesn't open it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Little prince. I need to tell you something, and I need to tell it before I lose my nerve. Again.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Again?", "choices": [], "emotion": "confused", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "I've lost it every night since Chalchapan.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He holds up the tally book.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Before I ever met you, a grey mockingbird came to my boat with a sack of cacao beans and gold dust. She bought my charts. The sea road from the islands to the coast below Ehecatepec: every reef, every channel, every safe harbour. The best charts on the coast. I drew them myself.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Silence on the steps.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "That's how the ships came so fast.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "That's how. I stopped marking this the day I met you. I couldn't put you in it.", "choices": [], "emotion": "teary"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Why tell us now?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Because tonight, in the harbour, a fisherman told me the white sails have been off that coast for a moon. And I drew them the way.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Running feet. A small grey mouse takes the palace steps three at a time and nearly falls up the last one.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Prince Tezca! The Great Chief! Ehecatepec! Ehecatepec has opened its gates to the lord of the ships!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "council", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The council chamber, minutes later. Balam, Itzel, the crew. Tavi is still out of breath.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "The priests welcomed him as a guest. A feast in the great plaza. That was four days ago. A trader who got out over the wall told the runners. Nobody else has come out since.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Ehecatepec has never opened its gates to anyone. Not even to us.", "choices": [], "name": "Balam", "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Durgan will be at his side.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Then I'm going.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "You're all going. Tonight.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Itzel looks at the satchel at Tezca's hip, where the two new shards glow through the cloth.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Those stones belong on the cushion with the others, prince.", "choices": [], "name": "Itzel", "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "There's no time to set them. I'll bring them back.", "choices": [], "emotion": "determined", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam looks at Kanek, who has not moved from his pillar.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "And this one?", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "He told us the truth.", "reply": "He didn't have to tell us, Father. He did."}, {"text": "Keep him here.", "reply": "Keep him here, Father. We'll decide when I'm back."}]}),
          ("L", {"kind": "Say", "speaker": "", "text": "He stays in the palace, under guard, until you come home. Then we'll talk about charts.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "...Fair. More than fair.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
      ]))

stage("10-2", "The Race Begins", 78, 1.4, [[W, W], [W, DH]], "road",
      ("The Race Begins", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Out over the causeway at midnight, at a run. Beasts on the shore road, driven out of the hills by the marching of something big.", "choices": []}),
      ]))

stage("10-3", "The Highland Road", 79, 1.45, [[SD, C], [SD, SD, C]], "road",
      ("The Highland Road", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Up out of the valley onto the high road east, between the two great snow mountains. The air is cold and thin. Kusi says it's nothing. Kusi is lying.", "choices": []}),
      ]))

stage("10-4", "Smoke on the Horizon", 79, 1.45, [[RW, NM], [RW, RW, NM]], "road",
      ("Smoke on the Horizon", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the third morning, from the top of the pass, they can see it: the great pyramid of Ehecatepec, a mountain made by hands in a green plain. Smoke is rising over the city at its foot.", "choices": []}),
      ]))

stage("10-5", "Too Late", 80, 1.0, [], "",
      ("Too Late", "market_eve", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Ehecatepec. The gates stand open. No guards, no traders, no music. The streets toward the great plaza are empty, and the closer they come, the quieter the crew goes.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The great plaza is empty too, except for what was left behind: flower garlands trodden into the stones, sandals, an overturned drum, a feast table on its side. Over everything, the pyramid, and on its summit a thin thread of smoke.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Where is everyone?", "choices": [], "emotion": "frightened", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody answers him. Kusi sits down on the steps of the plaza very suddenly, as if his legs have stopped.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I have seen this before. Across the sea. A city that opened its gates.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "And?", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "And then this.", "choices": [], "emotion": "grieving"}),
          ("L", {"kind": "Picture", "label": "cg_17_empty_plaza"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Bram has gone ahead, alone, to the middle of the plaza. He picks up something from the stones and turns it over: a long scabbard, big enough for a sword taller than Tochin, its strap snapped.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "This is the boar's. He never takes it off.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Movement. The storehouses, east side. Someone's hiding.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
      ]))

stage("10-6", "The Survivors", 80, 1.5, [[IS, IS], [IS, IS, HD]], "",
      ("The Survivors", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "In a storehouse behind the temple courts, among the sacks of maize, a few dozen people sit in the dark: temple servants, market sellers, children. An old grey fox with a broom across her knees gets up to face the crew.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "If you're his, take what you want and go. There's nothing left to burn.", "choices": [], "name": "Coyolli", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We're not his. I'm Tezca, of Tonatitlan. What happened here?", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Tonatitlan. You came. ...You came late.", "choices": [], "name": "Coyolli"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She sits back down. Her paws don't stop moving on the broom.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The high priests opened the gates to him. A great bull from over the sea, who bowed to them and called them fathers. They gave him a feast in the great plaza. He asked for the sun's stone from the temple, as the price of peace. They thought a stone was a small price. They gave it to him.", "choices": [], "name": "Coyolli"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then his grey bird, the one who speaks for him, said she had heard whispers. An ambush, she said. Our warriors waiting to fall on his men at the feast. She was shaking when she said it. I don't know if it was true. I don't think she knew either.", "choices": [], "name": "Coyolli"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "It didn't matter if it was true.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The bull called for his soldiers. And his great boar, the one who ate at our table and laughed with the children, threw his great sword down on the stones and said no. \"They fed us,\" he said. I heard him. Everyone heard him.", "choices": [], "name": "Coyolli"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Bram goes very still.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "So the bull held up our stone, and a light went out of it and into the boar's chest, and his eyes went empty. And the boar picked his sword up again. After that, the plaza was screaming. After that, the priests were gone.", "choices": [], "name": "Coyolli"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Where is he?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "On top of the pyramid. With the bull. He hasn't moved since.", "choices": [], "name": "Coyolli"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He's waiting.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "For what?", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "For you. For what you carry.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Iron boots in the courtyard outside. Soldiers searching the storehouses, one door at a time.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "They're coming for these people.", "choices": [], "emotion": "angry", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Hold the doorway!", "reply": "Nobody gets through this doorway!"}, {"text": "Kusi, stay with them.", "reply": "Kusi, stay with them. The rest of us, outside!"}]}),
      ]),
      ("The Survivors", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, the courtyard is clear. Kusi is already among the survivors with his cord, tying, talking, never stopping. For once nobody minds.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The boar said no. Remember that, when you meet him.", "choices": [], "name": "Coyolli", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "I will.", "choices": [], "emotion": "determined", "enter": "fade", "at": "right"}),
      ]))

stage("10-7", "The Great Plaza", 81, 1.5, [[IS, IS, IS], [IS, IS, IH]], "",
      ("The Great Plaza", "market_eve", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Back across the great plaza, past the overturned tables. Aldent's soldiers hold it now, and they don't expect anyone to come back.", "choices": []}),
      ]))

stage("10-8", "The Temple Courts", 81, 1.5, [[IS, IH], [IS, IS, IH]], "",
      ("The Temple Courts", "sanctum", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Up through the temple courts, one walled garden after another, each emptier than the last. Painted serpents with feathers watch from every wall.", "choices": []}),
      ]))

stage("10-9", "The Pyramid's Foot", 82, 1.55, [[IH, IH], [IH, IH, HD]], "",
      ("The Pyramid's Foot", "steps", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the foot of the pyramid, war-hounds in steel collars, chained to the first step like guard dogs at a door.", "choices": []}),
      ]))

stage("10-10", "The Pyramid Stair", 82, 1.55, [[IS, IS], [IS, IH, IS]], "",
      ("The Pyramid Stair", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The long stair, hundreds of steps straight up the side of a mountain made by hands. Soldiers above, the wind getting stronger, and at the top, the temple of the wind, and smoke.", "choices": []}),
      ]))

stage("10-11", "Boss: Durgan", 83, 1.6, [[DB]], "",
      ("Boss: Durgan", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The summit. The temple of the wind is round, open to the sky, and the wind tears at everything. Lord Aldent stands at its door in black and silver, watching the plain below. Neli is at his shoulder. At his belt, on a silver chain, hangs Ehecatepec's shard, and a thread of light runs from it to the great boar standing between them and the crew. Durgan's sword is in his hands. His eyes are empty.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Boar.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Something moves in Durgan's face. His jaw works, as if every word costs him a tooth.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "Croc... odile. Run.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Not a chance.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent speaks in his own tongue without turning round. Neli's voice follows, very quiet.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "My lord says: his best soldier said no to him once. He will not say it twice.", "choices": [], "name": "Neli", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "The shard is on his belt. Durgan won't be free while my lord holds it.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Then I'll go and get it.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Choice", "speaker": "bram", "text": "", "choices": [{"text": "Bram, the belt!", "reply": "Keep the boar busy for me!"}, {"text": "All of us, together!", "reply": "Together, then! Hit him where he's slow!"}]}),
      ]),
      ("Durgan", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards: Durgan staggers. In the gap, Bram goes past him, straight at Aldent, and rips the silver chain off the bull's belt. He throws the shard, glowing, end over end, to the Weaver. The Weaver closes both hands round it, and the thread of light between the stone and the boar snaps like a cord.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Durgan's sword hits the stones. He blinks. He looks down, over the edge of the summit, at the empty plaza far below.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "...I said no.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Everyone heard you.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "I said no, and it didn't matter.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "It mattered to them. The sweeper sent you a message. She said to remember you said no.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The boar laughs, once, and it sounds like it hurts. Light rises round him like heat over a fire.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "Took you long enough, crocodile.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He fades.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "durgan", "text": "", "exit": "light", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Before anyone can move, a gloved hand closes over the Weaver's. Aldent takes the shard back as easily as taking a cup from a child, and hangs it on his belt again.", "choices": []}),
      ]))

stage("10-12", "Boss: Aldent", 84, 1.65, [[IS, IS], [AL]], "",
      ("Boss: Aldent", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent draws a broad steel sword. He looks at the crew one by one, and stops at Mateo.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Mateo.", "choices": [], "name": "Aldent", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Lord.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent says something long and low in his own tongue. Neli doesn't translate it. She doesn't need to.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I know. Traitor. Debt. Paid.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Everyone! Now!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Together!", "reply": "All of us together. He's only one bull!"}, {"text": "Guard the Weaver!", "reply": "Tlachi, Mateo, keep him off the Weaver!"}]}),
      ]))

stage("10-13", "Beaten", 84, 1.0, [], "",
      ("Beaten", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards: Aldent goes down on one knee. For a moment the summit is silent. Then he gets up.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Iron boots on the stair, a great many of them. Soldiers pour onto the summit from every side, and war-hounds with them. In a few breaths the crew is surrounded by a ring of spears.", "choices": []}),
          ("L", {"kind": "Picture", "label": "cg_05_ring_of_spears", "at": "nudge"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent walks through the ring to Tezca, slowly, and looks him over the way he did in Wayra's tent. He lifts the satchel off Tezca's shoulder, opens it, and looks at the two shards glowing inside.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "My lord says: you carried his stones all the way to him. How thoughtful.", "choices": [], "name": "Neli", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "They're not yours!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "He says: everything is his eventually.", "choices": [], "name": "Neli"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent hangs the satchel at his own belt, beside Ehecatepec's shard. He looks at the Weaver for a long moment, and smiles. Then he speaks again, and Neli's voice goes flat.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "My lord says: go home, little prince. Tell your father he is coming. He wants him to wait for it.", "choices": [], "name": "Neli"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent turns and walks away down the stair. The ring of spears opens. As Neli passes Tezca, she says something else, not his words but her own, so quietly that only he can hear.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "stride", "choices": [], "name": "Aldent"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Go. Now. While he lets you.", "choices": [], "name": "Neli", "emotion": "sad"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "night", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night, on the pass above the plain. Nobody has spoken for a long time. Kusi is tying knots round Tlachi's arm. Bram sits apart, looking at nothing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Itzel told me to leave them. I didn't listen.", "choices": [], "emotion": "grieving", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "And I didn't make you.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He would have come for them anyway. Wherever they were.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "That was a bad call, prince. Make the next one better.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca looks up at him. Reyn holds his eyes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "I said I'd follow them. I didn't say they'd all be good.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Bram... I'm sorry about Durgan.", "choices": [], "emotion": "grieving"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "He said no. That's the bit I'm keeping.", "choices": [], "emotion": "grieving", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "We go home. Now.", "reply": "We go home. Tonight. We get there before he does."}, {"text": "Rest an hour first.", "reply": "An hour. Then we run, and we get there before he does."}]}),
      ]))

stage("10-14", "The Long Road Home", 85, 1.55, [[W, NM], [W, W, NM]], "road",
      ("The Long Road Home", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "West, back over the high road, as fast as wounded legs will go. Beasts on the road, and nobody in the mood for them.", "choices": []}),
      ]))

stage("10-15", "Aldent's Army", 85, 1.6, [[IS, IH], [IS, IS, IH]], "road",
      ("Aldent's Army", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Below the pass, the road is full: Aldent's army, marching west toward the lake. Iron, banners, war-hounds, and long carts loaded with cut timber. The crew has to fight its way past the scouts to get ahead of it.", "choices": []}),
      ]))

stage("10-16", "The Lake in Sight", 86, 1.0, [], "road",
      ("The Lake in Sight", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Dusk. From the last hill, they see it: the lake, and on the lake Tonatitlan, its temples catching the last of the light, its torches coming on one by one. Behind them, along the road, the army's campfires stretch back as far as they can see.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "It looks so peaceful from here.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I lost the stones. What do I tell my father?", "choices": [], "emotion": "teary", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "The truth. He's had worse news from you.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody laughs. But Tezca almost smiles.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then let's get home before he does.", "choices": [], "emotion": "serious"}),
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
        st = {"id": sid, "name": name, "chapter": 9, "level": level, "boss": boss,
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
    print("chapter 10 stages:", [s["id"] for s in new_stages])
    print("scenes added:", len(new_scenes), " enemies:", len(ENEMIES))


if __name__ == "__main__":
    main()
