"""The new campaign, Chapter 7: the Olmec ruins (owner-approved script, 26 Dec 2026;
doc "Sunweaver Chapter VII script", https://claude.ai/artifact/Rc5QGmZ9482c6Gs2e5KEoP).

Adds Chapter 7's 17 stages (after Chapter 6, before the hidden trial stage), their scenes, their map places, the
Stone Guardian and the Jadeheart Golem boss. Run after campaign_ch6.py:

    python3 -I Tools/story/campaign_ch7.py

Script lines as in campaign_ch1.py. Running it again replaces Chapter 7 rather than adding it twice.
"""
import json, os, sys
import loans   # trial fighters: who the story puts in a fight, and who may be borrowed

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT

M, C, G, RJ = "mossling", "cinderbat", "gloommoth", "reefjaw"
RW, DM, DH = "rootwyrm", "duskmoss", "duskhorn"
SG, HG = "sungolem", "hollow_golem"
ST, JG, KA = "stone_guardian", "boss_jadeheart", "boss_kael"

ENEMIES = [
    {"id": ST, "name": "Stone Guardian", "element": "solar", "hpMul": 2.6, "atkMul": 1.5, "defMul": 1.6, "speed": 84, "boss": False, "tier": 10,
     "trait": "Harden", "traitChance": 0.35, "traitPower": 0.15,
     "desc": "A statue in a jaguar helmet that was a statue a moment ago. The old shard keeps it moving.",
     "art": "sungolem", "tint": [0.62, 0.72, 0.64]},
    {"id": JG, "name": "The Jadeheart Golem", "element": "verdant", "hpMul": 9.0, "atkMul": 1.9, "defMul": 1.6, "speed": 92, "boss": True, "tier": 12,
     "trait": "Harden", "traitChance": 0.5, "traitPower": 0.25,
     "desc": "The ruins' oldest guardian, a shard set in its chest like a heart. It isn't a summoned hero. It's stone that won't stop.",
     "art": "ev_golem"},
]

STAGES = []


def stage(sid, name, level, power, waves, place, intro=None, outro=None, boss=False):
    STAGES.append((sid, name, level, power, waves, place, intro, outro, boss))


def card(name, bg, text):
    return (name, bg, [("N", text)])


stage("7-1", "Atlaco's Legend", 50, 1.0, [], "",
      ("Atlaco's Legend", "palace", [
          ("N", "Morning in Chalchapan. The harbour rings with hammers: boats being mended, the chain boom hauled out of the water in pieces. Bram left at first light on the shore road north. In the throne room, old Atlaco has the crew sit on the blue tiles like children at a story."),
          ("S", "Atlaco", None, "My grandmother told me this, and her grandmother told her. Down the coast, past where the fishing boats go, the land turns to water and the water turns to trees. In those swamps there are ruins older than any city. Stone heads as tall as houses, half sunk in the mud. A people so old nobody remembers their name."),
          ("S", "pizo", "sad", "Sunk in mud. Wonderful."),
          ("S", "Atlaco", None, "And they say those people kept a piece of the sun."),
          ("S", "tezca_prince", "surprised", "A shard."),
          ("S", "Atlaco", "happy", "Maybe. Maybe just a story. My grandmother also said turtles could fly."),
          ("S", "tzayul", "confused", "Could they?"),
          ("S", "Atlaco", None, "Once. Badly."),
          ("S", "marrek", None, "The mangroves. Nobody goes into the mangroves. Or rather, nobody comes out. ...I know a way in."),
          ("S", "xico", None, "Of course you do."),
          ("S", "marrek", "happy", "Flat bottom, shallow keel and a smuggler's memory. Two days down the coast."),
          ("S", "tezca_prince", "serious", "Does the boar's lord know about it?"),
          ("S", "Atlaco", None, "Nobody knows about it. That's what makes it a legend."),
          ("C", "Atlaco", [("We'll find it.", "I believe you will. That's what worries me."),
                           ("Is it dangerous?", "Everything old is dangerous, Weaver. That's how it got old.")]),
          ("S", "tezca_prince", None, "Then we bring both shards home together. This one and that one."),
      ]))

stage("7-2", "Into the Mangroves", 50, 1.2, [[RJ, G], [RJ, G, RW]], "road",
      card("Into the Mangroves", "sky", "Kanek's flat boat slides between roots like grey fingers. The water is the colour of cacao, and something under it is following."))

stage("7-3", "Pizo in the Water", 51, 1.2, [[DM, M], [DM, DM, M]], "road",
      card("Pizo in the Water", "sky", "The channel runs out. Kanek takes the boat back out to wait in deeper water at the river mouth. From here it's wading: waist-deep for most, chest-deep for Pizo, who says nothing at all, very loudly."))

stage("7-4", "The Drowned Path", 51, 1.2, [[RW, G], [RW, G, RW]], "road",
      card("The Drowned Path", "dusk", "A causeway of cut stone runs just under the surface, straight into the swamp. Someone built this. A very long time ago."))

stage("7-5", "The Stone Heads", 52, 1.2, [[RJ, DM], [RW, DM, RJ]], "",
      ("The Stone Heads", "sky", [
          ("N", "The trees open. In a clearing of black water stand giant heads of dark stone, taller than houses, sunk to the chin in the mud: broad noses, heavy lips, helmets carved like close caps. Their eyes are closed, as if they are sleeping."),
          ("N", "Tzayul whispers:"),
          ("S", "tzayul", None, "Who were they?"),
          ("S", "rowan", None, "Someone who wanted to be remembered."),
          ("N", "Tezca wades to the nearest head. On its helmet, worn almost smooth, is a carving he knows: a jaguar's face, the same one on his father's banner."),
          ("S", "tezca_prince", "surprised", "...That's ours. That's my family's jaguar."),
          ("S", "xico", "confused", "Your family had time to carve mountains?"),
          ("S", "tezca_prince", "confused", "My family has never been here. Nobody's been here."),
          ("N", "Behind them the water stirs. Something with too many legs climbs onto a stone chin."),
      ]))

stage("7-6", "The Outer Courts", 52, 1.2, [[DH, RW], [DH, DH, RW]], "",
      card("The Outer Courts", "sky", "Beyond the heads, courtyards of fallen stone, choked with roots. Every pillar carries the same jaguar."))

stage("7-7", "The Guardians Wake", 53, 1.2, [[ST, ST], [ST, SG]], "",
      card("The Guardians Wake", "dusk", "A low hum rises from the ground, like the Sunwheel's. Stone figures in jaguar helmets, statues a moment ago, turn their heads."))

stage("7-8", "The Mural Hall", 53, 1.0, [], "",
      ("The Mural Hall", "sanctum", [
          ("N", "A long hall under the hill, its walls covered floor to roof in paintings, still bright after more years than anyone can count. Tezca walks along them slowly, lamp held high. Tzayul copies each wall onto bark paper as fast as he can."),
          ("N", "The first wall: a great stone wheel carved with rings of days, and people in jaguar helmets kneeling before it. Out of the wheel, figures step from the light."),
          ("S", "tezca_prince", "surprised", "They built it. The Sunwheel. These people built it."),
          ("N", "The next wall: the wheel's heroes building cities, driving back monsters, standing between the people and the storms."),
          ("S", "rowan", None, "It was meant to help."),
          ("N", "The next: more heroes, then more, then rows of them in chains of light, kneeling before rulers on thrones. The rulers' faces are hungry."),
          ("S", "xico", "serious", "And then it wasn't."),
          ("N", "The next: cities burning, heroes turned on heroes, the wheel glowing red. Then a handful of priests in jaguar helmets smashing the wheel with stone hammers. Eight pieces fly from it. One stays behind, set into the chest of a great stone guardian to keep the temple; the other seven are carried away in seven directions. One goes across the sea, south, to mountains so high they touch the clouds."),
          ("S", "tzayul", "surprised", "Eight. Itzel said eight."),
          ("N", "The last wall: one priest alone, carrying the wheel's heart north toward a lake. He wears a jaguar helmet. In his hand is a jade sword."),
          ("N", "Tezca stops. The lamp shakes."),
          ("S", "tezca_prince", "surprised", "That's my father's sword. Mazātl, that's my father's sword."),
          ("S", "rowan", "confused", "Are you sure?"),
          ("S", "tezca_prince", "serious", "I've seen it every day of my life. The green, like deep water. The chip in the third blade. That's it."),
          ("C", "tezca_prince", [("Your family were the last priests.", "Then the heart came to us from them."),
                                 ("This is why the wheel is forbidden.", "Then my father has been guarding this his whole life without knowing why.")]),
          ("S", "tezca_prince", "serious", "They broke it so nobody could do this again. And now the envoy's lord is doing it. Chains on every hero he can find. Exactly what they did."),
          ("S", "pizo", "confused", "Then he ends like them?"),
          ("S", "tezca_prince", "serious", "...Not if we finish this first."),
          ("N", "Tzayul holds up the last copy, ink still wet."),
          ("S", "tzayul", "happy", "I got all of it. Every wall. Your father should see this."),
      ]))

stage("7-9", "Living Statues", 54, 1.2, [[ST, HG], [ST, ST, HG]], "",
      card("Living Statues", "night", "The hall ends in a stair going down. The statues on it are not statues."))

stage("7-10", "The Sealed Door", 54, 1.0, [], "",
      ("The Sealed Door", "sanctum", [
          ("N", "At the bottom of the stair stands a round door of solid jade, taller than Xico standing on Pizo's shoulders. No handle, no hinge. In its centre, a carved jaguar face."),
          ("N", "Xico puts his shoulder to it and shoves. Nothing."),
          ("S", "xico", "angry", "Locked. Of course it's locked."),
          ("N", "Pizo sniffs along the seam."),
          ("S", "pizo", "serious", "Hot stone after rain. It's behind this. Close."),
          ("N", "Tezca puts his hand on the jaguar's face. The jade is warm. Under his palm it hums, the way the shards hum on Itzel's cushion when they sit together, and the door rolls aside."),
          ("S", "rowan", "surprised", "It knew you."),
          ("S", "tezca_prince", "serious", "It knew my blood."),
          ("S", "tzayul", "happy", "That's going in the copy."),
          ("C", "tezca_prince", [("Stay close, everyone.", "Close as you can."),
                                 ("Tezca, you go first.", "I think I have to.")]),
      ]))

stage("7-11", "The Inner Sanctum", 55, 1.25, [[ST, HG], [ST, HG, SG]], "",
      card("The Inner Sanctum", "sanctum", "Beyond the door, the oldest guardians wake all at once."))

stage("7-12", "Boss: the Jadeheart Golem", 55, 1.3, [[HG, HG], [JG]], "",
      ("Boss: the Jadeheart Golem", "sanctum", [
          ("N", "The heart of the ruins: a round chamber open to the sky through a shaft in the hill. In its centre stands a figure of green stone twice as tall as the door, its fists like boulders. Set in its chest, like a heart, a shard glows."),
          ("S", "pizo", "surprised", "There. In its chest."),
          ("S", "rowan", "serious", "It isn't a summoned hero. There's no chain. It's just stone that won't stop."),
          ("S", "tezca_prince", "serious", "The shard keeps it moving. Get it out, and everything here stops."),
          ("N", "The golem's head turns. The hum fills the room."),
          ("C", "xico", [("Go for the chest!", "Finally, something I can hit."), ("Watch its fists!", "I'm watching everything.")]),
      ]),
      ("The Jadeheart Golem", "sanctum", [
          ("N", "Afterwards: the golem staggers. Xico's spear finds the crack in its chest, and Tezca reaches in and pulls the shard free."),
      ]), boss=True)

stage("7-13", "Stillness", 56, 1.0, [], "",
      ("Stillness", "sanctum", [
          ("N", "The golem stops mid-step, one stone fist raised. All through the ruins the hum dies. Statues freeze where they stand. Far above, through the shaft in the hill, a bird starts to sing."),
          ("S", "tzayul", "sad", "It's so quiet."),
          ("S", "rowan", "sad", "They were guarding it. All this time, for nobody."),
          ("N", "Tezca turns the shard over in his hand."),
          ("S", "tezca_prince", None, "The one they kept. The only piece that never left. It's lighter than I thought."),
          ("S", "xico", "serious", "Nothing about it feels light to me."),
          ("N", "Tezca wraps it in cloth beside the one from the reef. Two shards. He looks back up the stair, toward the painted walls."),
          ("S", "tezca_prince", "serious", "We take these home, both of them. And then we go south. To the mountains in the clouds."),
          ("S", "pizo", "confused", "More water?"),
          ("S", "tezca_prince", "happy", "Less water. More mountains."),
          ("S", "pizo", "happy", "Better."),
      ]))

stage("7-14", "Back Through the Swamp", 56, 1.25, [[RW, DM], [RW, DM, RJ]], "",
      card("Back Through the Swamp", "dusk", "Back through the mangroves, faster now, with two shards and every beast in the swamp deciding it wants them."))

stage("7-15", "Boss: Mateo again", 57, 1.3, [[KA]], "",
      ("Boss: Mateo again", "dusk", [
          ("N", "The mouth of the mangroves, at dusk. Kanek's boat waits on open water. Between the crew and the boat, on a spit of white sand, stands a tiger in black-and-steel armour, sword drawn."),
          ("N", "Kanek calls from the boat:"),
          ("S", "marrek", "surprised", "He's been standing there since noon! He didn't touch the boat. He just waited. He must have followed us down the coast. It's very unsettling."),
          ("S", "kael", None, "Stone."),
          ("S", "tezca_prince", "serious", "You said next time, no."),
          ("S", "kael", "serious", "Yes."),
          ("S", "xico", "serious", "Then we do this properly."),
          ("C", "tezca_prince", [("Together, everyone.", "Together."), ("Tezca, stay back.", "Not a chance.")]),
      ]),
      ("Mateo", "dusk", [
          ("N", "Afterwards, Mateo goes down on one knee in the sand, breathing hard. In the fight, Tzayul's satchel has spilled: bark-paper copies of the murals lie scattered round Mateo's boots. He picks one up. Eight pieces flying from a broken wheel; one carried south across the sea, to mountains in the clouds."),
          ("N", "He looks at it for a long time. Then he holds it out to Tzayul."),
          ("S", "kael", None, "South."),
          ("S", "tzayul", "confused", "That's... mine. Thank you?"),
          ("S", "tezca_prince", "serious", "You'll tell your lord."),
          ("N", "Mateo stands and sheathes his sword. He looks at Tezca the way he looked at the Weaver on the bridge."),
          ("S", "kael", "serious", "...I said no. I meant it."),
          ("N", "He walks away along the beach without turning round."),
          ("S", "pizo", None, "He knows a lot more words than one."),
          ("S", "rowan", None, "He's starting to use them."),
      ]), boss=True)

stage("7-16", "Third Homecoming", 58, 1.0, [], "home",
      ("Third Homecoming", "steps", [
          ("N", "Tonatitlan, days later. The crew comes up the palace steps straight off Kanek's boat, salt still on them. Bram is waiting at the top, and Tlachi beside him, dusty from the training yard."),
          ("S", "bram", "happy", "The Pit loved the fountain."),
          ("S", "xico", "angry", "I'm not talking to you."),
          ("S", "hector", "happy", "You're late. The guards can almost fight steel now."),
          ("BG", "council"),
          ("N", "Tezca doesn't stop to change. He walks into the council hall, where his father sits with Itzel and Yaotl, and sets two shards on Itzel's cushion beside the three already there."),
          ("S", "Itzel", "surprised", "Five."),
          ("S", "Balam", None, "My son. You've been gone..."),
          ("S", "tezca_prince", "serious", "Father. Before anything else, before the ruins, I need to speak to the council. About Chalchapan."),
          ("N", "A pause. Balam lifts a hand: speak."),
          ("S", "tezca_prince", "serious", "Chalchapan has paid us tribute for sixty years. Lord Atlaco gave us his stone for nothing. He asked one thing back: an end to the tribute."),
          ("S", "Yaotl", "serious", "Tribute pays for spears, prince. The foreign lord is still out there, and we will need every spear we can buy."),
          ("S", "Itzel", None, "And tribute is not only salt. It is an offering. The gods keep the sun rising because the people keep giving."),
          ("N", "Tezca doesn't argue with Itzel. He tells them what he saw."),
          ("S", "tezca_prince", "sad", "I saw children on the docks so thin you could count their ribs. Fishing boats taxed until they rot at their moorings. Nets mended with thread, because the rope comes here. And I saw those same people bleeding beside me on the reef, for our stone."),
          ("S", "Balam", "serious", "Did you promise this in my name?"),
          ("S", "tezca_prince", "serious", "No. In mine."),
          ("N", "The hall goes very quiet. Balam looks at his son for a long moment, and something old passes behind his eyes: a promise made to Tlaxcatlan in his name when he was a boy chief, by the regents who ruled for him, and broken by them too, and the forty years of war that followed."),
          ("S", "Balam", "serious", "...Chalchapan's tribute ends. From today."),
          ("S", "Yaotl", "surprised", "Great Chief!"),
          ("S", "Balam", "serious", "With a price. If the treasury runs short, my son answers for it. Not Atlaco. Not his fishers. My son."),
          ("S", "tezca_prince", "serious", "I'll answer for it."),
          ("N", "Yaotl bows and says nothing. But his talons dig into the floor, deep enough to mark the stone."),
          ("C", "tezca_prince", [("You did the right thing, Tezca.", "I hope so."), ("That was brave.", "That was terrifying.")]),
          ("N", "As the council breaks up, Kanek leans in the doorway."),
          ("S", "marrek", "happy", "I'll carry the news to Atlaco myself. For a small fee."),
          ("N", "Later, the council leaves. Only father and son are left in the hall."),
          ("S", "Balam", None, "You've grown."),
          ("S", "tezca_prince", None, "Father, the ruins. There's something you have to see."),
          ("N", "He unrolls Tzayul's copies across the floor: the wheel, the heroes, the chains, the burning, the eight pieces, and last of all a jaguar priest carrying the heart north, with a jade sword in his hand. Balam looks at the drawing, then at the sword across his own knees."),
          ("S", "Balam", "surprised", "This came from my father, and his, and his. Nobody ever told me where it began."),
          ("S", "tezca_prince", "serious", "It began there. And the law, never turn the wheel. You always told me it was the law. You never told me why."),
          ("S", "Balam", "sad", "Because nobody ever told me."),
          ("S", "tezca_prince", "serious", "This is why. Not because the wheel is evil. Because of what we become when we use it. They called heroes to help them, and then they couldn't stop. They chained them. And it tore them apart."),
          ("N", "Balam is quiet for a long time. For the first time, the son is teaching the father."),
          ("S", "Balam", None, "...And you turned it."),
          ("S", "tezca_prince", "sad", "I know."),
          ("S", "Balam", "serious", "You turned it, and you've carried it across half the world, and you are still carrying it."),
          ("N", "His eye stops on one last drawing: a single piece carried across the sea, to mountains in the clouds."),
          ("S", "Balam", None, "And this one?"),
          ("S", "tezca_prince", "serious", "That's where we go next."),
          ("N", "He looks at the five shards on the cushion, and his pride turns, slowly, into something closer to fear."),
          ("S", "Balam", "sad", "Go to bed, Tezca."),
      ]))

stage("7-17", "By the Door", 58, 1.0, [], "home",
      ("By the Door", "night", [
          ("N", "That night. In the dark corridor outside Tezca's room, Balam sits on the floor in his armour, the jade sword across his knees, the way he did when Tezca was small and sick. He talks quietly, to nobody."),
          ("S", "Balam", "sad", "You used to fit in the crook of one arm. Now you argue with my council, and win."),
          ("S", "Balam", "happy", "Your mother would have laughed at me. An old jaguar on a cold floor."),
          ("S", "Balam", "sad", "She gave everything so you could be here. I will not let that wheel take what she paid for."),
          ("N", "On the other side of the door, Tezca lies awake and listens to every word."),
          ("N", "At dawn he opens the door. His father is asleep against the wall in his armour, the sword still across his knees. Tezca fetches the blanket from his bed and lays it over him, and goes quietly down to breakfast. Neither of them ever speaks of it."),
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
        st = {"id": sid, "name": name, "chapter": 6, "level": level, "boss": boss,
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
    print("chapter 7 stages:", [s["id"] for s in new_stages])
    print("scenes added:", len(new_scenes), " enemies:", len(ENEMIES))


if __name__ == "__main__":
    main()
