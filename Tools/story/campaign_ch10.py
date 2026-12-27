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
          ("N", "Night, at the foot of the palace steps, on the evening they came home. Kanek turns his tally book over in his hands, and doesn't open it."),
          ("S", "marrek", "serious", "Little prince. I need to tell you something, and I need to tell it before I lose my nerve. Again."),
          ("S", "tezca_prince", "confused", "Again?"),
          ("S", "marrek", "sad", "I've lost it every night since Chalchapan."),
          ("N", "He holds up the tally book."),
          ("S", "marrek", "serious", "Before I ever met you, a grey mockingbird came to my boat with a sack of cacao beans and gold dust. She bought my charts. The sea road from the islands to the coast below Ehecatepec: every reef, every channel, every safe harbour. The best charts on the coast. I drew them myself."),
          ("N", "Silence on the steps."),
          ("S", "hector", "serious", "That's how the ships came so fast."),
          ("S", "marrek", "teary", "That's how. I stopped marking this the day I met you. I couldn't put you in it."),
          ("S", "tezca_prince", "serious", "Why tell us now?"),
          ("S", "marrek", "serious", "Because tonight, in the harbour, a fisherman told me the white sails have been off that coast for a moon. And I drew them the way."),
          ("N", "Running feet. A small grey mouse takes the palace steps three at a time and nearly falls up the last one."),
          ("S", "tavi", "surprised", "Prince Tezca! The Great Chief! Ehecatepec! Ehecatepec has opened its gates to the lord of the ships!"),
          ("BG", "council"),
          ("N", "The council chamber, minutes later. Balam, Itzel, the crew. Tavi is still out of breath."),
          ("S", "tavi", "serious", "The priests welcomed him as a guest. A feast in the great plaza. That was four days ago. A trader who got out over the wall told the runners. Nobody else has come out since."),
          ("S", "Balam", "serious", "Ehecatepec has never opened its gates to anyone. Not even to us."),
          ("S", "kael", "serious", "Durgan will be at his side."),
          ("S", "bram", "determined", "Then I'm going."),
          ("S", "Balam", "serious", "You're all going. Tonight."),
          ("N", "Itzel looks at the satchel at Tezca's hip, where the two new shards glow through the cloth."),
          ("S", "Itzel", "serious", "Those stones belong on the cushion with the others, prince."),
          ("S", "tezca_prince", "determined", "There's no time to set them. I'll bring them back."),
          ("N", "Balam looks at Kanek, who has not moved from his pillar."),
          ("S", "Balam", None, "And this one?"),
          ("C", "tezca_prince", [("He told us the truth.", "He didn't have to tell us, Father. He did."),
                                 ("Keep him here.", "Keep him here, Father. We'll decide when I'm back.")]),
          ("S", "Balam", "serious", "He stays in the palace, under guard, until you come home. Then we'll talk about charts."),
          ("S", "marrek", "sad", "...Fair. More than fair."),
      ]))

stage("10-2", "The Race Begins", 78, 1.4, [[W, W], [W, DH]], "road",
      card("The Race Begins", "night", "Out over the causeway at midnight, at a run. Beasts on the shore road, driven out of the hills by the marching of something big."))

stage("10-3", "The Highland Road", 79, 1.45, [[SD, C], [SD, SD, C]], "road",
      card("The Highland Road", "sky", "Up out of the valley onto the high road east, between the two great snow mountains. The air is cold and thin. Kusi says it's nothing. Kusi is lying."))

stage("10-4", "Smoke on the Horizon", 79, 1.45, [[RW, NM], [RW, RW, NM]], "road",
      card("Smoke on the Horizon", "dawn", "On the third morning, from the top of the pass, they can see it: the great pyramid of Ehecatepec, a mountain made by hands in a green plain. Smoke is rising over the city at its foot."))

stage("10-5", "Too Late", 80, 1.0, [], "",
      ("Too Late", "market_eve", [
          ("N", "Ehecatepec. The gates stand open. No guards, no traders, no music. The streets toward the great plaza are empty, and the closer they come, the quieter the crew goes."),
          ("N", "The great plaza is empty too, except for what was left behind: flower garlands trodden into the stones, sandals, an overturned drum, a feast table on its side. Over everything, the pyramid, and on its summit a thin thread of smoke."),
          ("S", "tezca_prince", "frightened", "Where is everyone?"),
          ("N", "Nobody answers him. Kusi sits down on the steps of the plaza very suddenly, as if his legs have stopped."),
          ("S", "kael", "serious", "I have seen this before. Across the sea. A city that opened its gates."),
          ("S", "hector", None, "And?"),
          ("S", "kael", "grieving", "And then this."),
          ("N", "Bram has gone ahead, alone, to the middle of the plaza. He picks up something from the stones and turns it over: a long scabbard, big enough for a sword taller than Tochin, its strap snapped."),
          ("S", "bram", "sad", "This is the boar's. He never takes it off."),
          ("S", "reyn", "serious", "Movement. The storehouses, east side. Someone's hiding."),
      ]))

stage("10-6", "The Survivors", 80, 1.5, [[IS, IS], [IS, IS, HD]], "",
      ("The Survivors", "night", [
          ("N", "In a storehouse behind the temple courts, among the sacks of maize, a few dozen people sit in the dark: temple servants, market sellers, children. An old grey fox with a broom across her knees gets up to face the crew."),
          ("S", "Coyolli", None, "If you're his, take what you want and go. There's nothing left to burn."),
          ("S", "tezca_prince", "serious", "We're not his. I'm Tezca, of Tonatitlan. What happened here?"),
          ("S", "Coyolli", None, "Tonatitlan. You came. ...You came late."),
          ("N", "She sits back down. Her paws don't stop moving on the broom."),
          ("S", "Coyolli", None, "The high priests opened the gates to him. A great bull from over the sea, who bowed to them and called them fathers. They gave him a feast in the great plaza. He asked for the sun's stone from the temple, as the price of peace. They thought a stone was a small price. They gave it to him."),
          ("S", "Coyolli", None, "Then his grey bird, the one who speaks for him, said she had heard whispers. An ambush, she said. Our warriors waiting to fall on his men at the feast. She was shaking when she said it. I don't know if it was true. I don't think she knew either."),
          ("S", "kael", "serious", "It didn't matter if it was true."),
          ("S", "Coyolli", None, "The bull called for his soldiers. And his great boar, the one who ate at our table and laughed with the children, threw his great sword down on the stones and said no. \"They fed us,\" he said. I heard him. Everyone heard him."),
          ("N", "Bram goes very still."),
          ("S", "Coyolli", None, "So the bull held up our stone, and a light went out of it and into the boar's chest, and his eyes went empty. And the boar picked his sword up again. After that, the plaza was screaming. After that, the priests were gone."),
          ("S", "bram", "serious", "Where is he?"),
          ("S", "Coyolli", None, "On top of the pyramid. With the bull. He hasn't moved since."),
          ("S", "kael", None, "He's waiting."),
          ("S", "tezca_prince", "confused", "For what?"),
          ("S", "kael", "serious", "For you. For what you carry."),
          ("N", "Iron boots in the courtyard outside. Soldiers searching the storehouses, one door at a time."),
          ("S", "hector", "angry", "They're coming for these people."),
          ("C", "tezca_prince", [("Hold the doorway!", "Nobody gets through this doorway!"),
                                 ("Kusi, stay with them.", "Kusi, stay with them. The rest of us, outside!")]),
      ]),
      ("The Survivors", "night", [
          ("N", "Afterwards, the courtyard is clear. Kusi is already among the survivors with his cord, tying, talking, never stopping. For once nobody minds."),
          ("S", "Coyolli", None, "The boar said no. Remember that, when you meet him."),
          ("S", "bram", "determined", "I will."),
      ]))

stage("10-7", "The Great Plaza", 81, 1.5, [[IS, IS, IS], [IS, IS, IH]], "",
      card("The Great Plaza", "market_eve", "Back across the great plaza, past the overturned tables. Aldent's soldiers hold it now, and they don't expect anyone to come back."))

stage("10-8", "The Temple Courts", 81, 1.5, [[IS, IH], [IS, IS, IH]], "",
      card("The Temple Courts", "sanctum", "Up through the temple courts, one walled garden after another, each emptier than the last. Painted serpents with feathers watch from every wall."))

stage("10-9", "The Pyramid's Foot", 82, 1.55, [[IH, IH], [IH, IH, HD]], "",
      card("The Pyramid's Foot", "steps", "At the foot of the pyramid, war-hounds in steel collars, chained to the first step like guard dogs at a door."))

stage("10-10", "The Pyramid Stair", 82, 1.55, [[IS, IS], [IS, IH, IS]], "",
      card("The Pyramid Stair", "sky", "The long stair, hundreds of steps straight up the side of a mountain made by hands. Soldiers above, the wind getting stronger, and at the top, the temple of the wind, and smoke."))

stage("10-11", "Boss: Durgan", 83, 1.6, [[DB]], "",
      ("Boss: Durgan", "sky", [
          ("N", "The summit. The temple of the wind is round, open to the sky, and the wind tears at everything. Lord Aldent stands at its door in black and silver, watching the plain below. Neli is at his shoulder. At his belt, on a silver chain, hangs Ehecatepec's shard, and a thread of light runs from it to the great boar standing between them and the crew. Durgan's sword is in his hands. His eyes are empty."),
          ("S", "bram", "serious", "Boar."),
          ("N", "Something moves in Durgan's face. His jaw works, as if every word costs him a tooth."),
          ("S", "durgan", "sad", "Croc... odile. Run."),
          ("S", "bram", "angry", "Not a chance."),
          ("N", "Aldent speaks in his own tongue without turning round. Neli's voice follows, very quiet."),
          ("S", "Neli", None, "My lord says: his best soldier said no to him once. He will not say it twice."),
          ("S", "kael", "serious", "The shard is on his belt. Durgan won't be free while my lord holds it."),
          ("S", "bram", "determined", "Then I'll go and get it."),
          ("C", "bram", [("Bram, the belt!", "Keep the boar busy for me!"),
                         ("All of us, together!", "Together, then! Hit him where he's slow!")]),
      ]),
      ("Durgan", "sky", [
          ("N", "Afterwards: Durgan staggers. In the gap, Bram goes past him, straight at Aldent, and rips the silver chain off the bull's belt. He throws the shard, glowing, end over end, to the Weaver. The Weaver closes both hands round it, and the thread of light between the stone and the boar snaps like a cord."),
          ("N", "Durgan's sword hits the stones. He blinks. He looks down, over the edge of the summit, at the empty plaza far below."),
          ("S", "durgan", "sad", "...I said no."),
          ("S", "bram", "serious", "Everyone heard you."),
          ("S", "durgan", "sad", "I said no, and it didn't matter."),
          ("S", "bram", "serious", "It mattered to them. The sweeper sent you a message. She said to remember you said no."),
          ("N", "The boar laughs, once, and it sounds like it hurts. Light rises round him like heat over a fire."),
          ("S", "durgan", "happy", "Took you long enough, crocodile."),
          ("N", "He fades."),
          ("N", "Before anyone can move, a gloved hand closes over the Weaver's. Aldent takes the shard back as easily as taking a cup from a child, and hangs it on his belt again."),
      ]), boss=True)

stage("10-12", "Boss: Aldent", 84, 1.65, [[IS, IS], [AL]], "",
      ("Boss: Aldent", "sky", [
          ("N", "Aldent draws a broad steel sword. He looks at the crew one by one, and stops at Mateo."),
          ("S", "Aldent", None, "Mateo."),
          ("S", "kael", "serious", "Lord."),
          ("N", "Aldent says something long and low in his own tongue. Neli doesn't translate it. She doesn't need to."),
          ("S", "kael", "serious", "I know. Traitor. Debt. Paid."),
          ("S", "tezca_prince", "yelling", "Everyone! Now!"),
          ("C", "tezca_prince", [("Together!", "All of us together. He's only one bull!"),
                                 ("Guard the Weaver!", "Tlachi, Mateo, keep him off the Weaver!")]),
      ]), boss=True)

stage("10-13", "Beaten", 84, 1.0, [], "",
      ("Beaten", "sky", [
          ("N", "Afterwards: Aldent goes down on one knee. For a moment the summit is silent. Then he gets up."),
          ("N", "Iron boots on the stair, a great many of them. Soldiers pour onto the summit from every side, and war-hounds with them. In a few breaths the crew is surrounded by a ring of spears."),
          ("N", "Aldent walks through the ring to Tezca, slowly, and looks him over the way he did in Wayra's tent. He lifts the satchel off Tezca's shoulder, opens it, and looks at the two shards glowing inside."),
          ("S", "Neli", None, "My lord says: you carried his stones all the way to him. How thoughtful."),
          ("S", "tezca_prince", "yelling", "They're not yours!"),
          ("S", "Neli", None, "He says: everything is his eventually."),
          ("N", "Aldent hangs the satchel at his own belt, beside Ehecatepec's shard. He looks at the Weaver for a long moment, and smiles. Then he speaks again, and Neli's voice goes flat."),
          ("S", "Neli", None, "My lord says: go home, little prince. Tell your father he is coming. He wants him to wait for it."),
          ("N", "Aldent turns and walks away down the stair. The ring of spears opens. As Neli passes Tezca, she says something else, not his words but her own, so quietly that only he can hear."),
          ("S", "Neli", "sad", "Go. Now. While he lets you."),
          ("BG", "night"),
          ("N", "Night, on the pass above the plain. Nobody has spoken for a long time. Kusi is tying knots round Tlachi's arm. Bram sits apart, looking at nothing."),
          ("S", "tezca_prince", "grieving", "Itzel told me to leave them. I didn't listen."),
          ("S", "hector", "sad", "And I didn't make you."),
          ("S", "kael", None, "He would have come for them anyway. Wherever they were."),
          ("S", "reyn", "serious", "That was a bad call, prince. Make the next one better."),
          ("N", "Tezca looks up at him. Reyn holds his eyes."),
          ("S", "reyn", None, "I said I'd follow them. I didn't say they'd all be good."),
          ("S", "tezca_prince", "grieving", "Bram... I'm sorry about Durgan."),
          ("S", "bram", "grieving", "He said no. That's the bit I'm keeping."),
          ("C", "tezca_prince", [("We go home. Now.", "We go home. Tonight. We get there before he does."),
                                 ("Rest an hour first.", "An hour. Then we run, and we get there before he does.")]),
      ]))

stage("10-14", "The Long Road Home", 85, 1.55, [[W, NM], [W, W, NM]], "road",
      card("The Long Road Home", "dusk", "West, back over the high road, as fast as wounded legs will go. Beasts on the road, and nobody in the mood for them."))

stage("10-15", "Aldent's Army", 85, 1.6, [[IS, IH], [IS, IS, IH]], "road",
      card("Aldent's Army", "dusk", "Below the pass, the road is full: Aldent's army, marching west toward the lake. Iron, banners, war-hounds, and long carts loaded with cut timber. The crew has to fight its way past the scouts to get ahead of it."))

stage("10-16", "The Lake in Sight", 86, 1.0, [], "road",
      ("The Lake in Sight", "dusk", [
          ("N", "Dusk. From the last hill, they see it: the lake, and on the lake Tonatitlan, its temples catching the last of the light, its torches coming on one by one. Behind them, along the road, the army's campfires stretch back as far as they can see."),
          ("S", "kusi", "sad", "It looks so peaceful from here."),
          ("S", "tezca_prince", "teary", "I lost the stones. What do I tell my father?"),
          ("S", "hector", None, "The truth. He's had worse news from you."),
          ("N", "Nobody laughs. But Tezca almost smiles."),
          ("S", "tezca_prince", "serious", "Then let's get home before he does."),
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
