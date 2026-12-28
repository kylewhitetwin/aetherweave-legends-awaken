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
      card("The Cloud Forest", "sky", "East from the capital, and down, and down. The great road ends at a last way station; past it, a path of mossy steps drops into cloud. Kusi has never been beyond the station. He mentions this twelve times."))

stage("9-2", "Mist and Moss", 69, 1.35, [[DM, NM], [DM, NM, NM]], "road",
      card("Mist and Moss", "dawn", "Trees bearded with moss, orchids on every branch, mist so thick that Tlachi keeps one hand on Tezca's shoulder. Things move in the cloud, close and quiet, and they are not birds."))

stage("9-3", "The River's Head", 70, 1.35, [[W, RW], [W, W, RW]], "road",
      card("The River's Head", "dusk", "The streams run together and become a river, brown and fast, going east. On the bank, Reyn crouches over the mud for a long time. Forty pairs of iron boots. Hounds. A big bird's feet, clawed like hands. And one set, light and careful, that he knows. \"Mateo.\" Someone is going down this river ahead of them."))

stage("9-4", "Down the River", 70, 1.35, [[RJ, TB], [RJ, TB, TB]], "road",
      card("Down the River", "sky", "Kusi lashes balsa logs together with his knot-cord. \"I've never tied a boat,\" he says. \"It's only a very big knot.\" It floats. Mostly. The river carries them east, and the trees close over it like a roof."))

stage("9-5", "The Rapids", 71, 1.4, [[TB, TB], [TB, SD]], "road",
      card("The Rapids", "dusk", "White water. The raft comes apart on the rocks and spits them out one by one onto a sandbank. Nobody is lost; Kusi counts twice to be sure. Downstream, above the trees, smoke is rising."))

stage("9-6", "The Burned Village", 71, 1.4, [[IS, IS], [IS, IS, HD]], "",
      ("The Burned Village", "dusk", [
          ("N", "The village stood on stilts over the river. Now it is black posts in the water, still smoking. Burned nets hang from the poles. On the bank sit the survivors: giant otters, a pair of old river turtles, children wrapped in leaves."),
          ("N", "In the middle of the ash, a tiger in a dark coat is carrying river water in a clay pot from the ruins and pouring it over the last hut that still has a roof."),
          ("S", "reyn", "serious", "Mateo."),
          ("N", "Tlachi steps in front of Tezca. Mateo doesn't turn round. He fills the pot again."),
          ("S", "kael", None, "Not today."),
          ("S", "tezca_prince", "angry", "Did you do this?"),
          ("N", "Mateo pours. Stops."),
          ("S", "kael", "serious", "No."),
          ("N", "An old giant otter gets up from the bank, leaning on a paddle."),
          ("S", "Moema", None, "He came four days ago, alone, in a little boat, asking for food. We gave him fish. He paid in iron, which nobody can eat. The next day the others came down the river behind him. The vulture."),
          ("S", "kusi", "surprised", "Vulture?"),
          ("S", "Moema", None, "A great bald bird in a red coat, who talks like stones in a pot. He wanted the way to the sacred lagoon. We wouldn't give it. So he burned our houses, one at a time, until somebody did."),
          ("N", "Silence. Tezca looks at Mateo."),
          ("S", "kael", None, "Carrasco."),
          ("S", "reyn", "angry", "Your friend."),
          ("S", "kael", "serious", "No."),
          ("N", "Shouts from the far end of the village: men in iron boots dragging the last canoes off the bank, torches in their hands. Carrasco's rearguard, come back for what's left. Mateo draws his sword. For the first time, its point is not toward Tezca."),
          ("C", "tezca_prince", [("Fight beside him!", "Together, then. Just this once."),
                                 ("Don't trust him.", "I don't. But they're burning the canoes!")]),
      ]),
      ("The Burned Village", "dusk", [
          ("N", "Afterwards, the looters run for their boats. Mateo wipes his blade on the grass and sheathes it. He doesn't leave. Kusi kneels among the children, his cord already out."),
          ("S", "kusi", None, "Hold still, little one. A good knot fixes almost anything."),
      ]))

stage("9-7", "Carrasco's Men", 72, 1.4, [[IS, IS, HD], [IS, IS, IS]], "",
      card("Carrasco's Men", "dusk", "At dusk more boats come up the river with torches lit, to finish what the rearguard started. Mateo stands on the bank beside Tlachi and doesn't say a word. He doesn't need to."))

stage("9-8", "Mateo Turns", 72, 1.0, [], "",
      ("Mateo Turns", "night", [
          ("N", "Night. A fire on the bank. The survivors sleep under the one roof left. Moema has given the crew a canoe, one of three the looters didn't take. Mateo sits apart from the fire, sharpening his sword. Tezca sits down next to him."),
          ("S", "tezca_prince", "serious", "You could have gone back to him. You didn't."),
          ("N", "For a long time Mateo says nothing."),
          ("S", "kael", None, "The company was starving in the mountains. Carrasco sent me down the river to find food. I found these people. They fed me. They asked for nothing."),
          ("S", "kael", "sad", "I went back and told him. Fish, and canoes, and a village that knew the forest. He came for the fish. He stayed for the fire."),
          ("S", "tezca_prince", "sad", "You didn't know he would."),
          ("S", "kael", "serious", "I knew him."),
          ("S", "tezca_prince", None, "How did you even get here before us?"),
          ("S", "kael", None, "Leoncio had your old condor's cords read before you did. My lord sent us east the day he left the camp."),
          ("N", "Reyn's voice comes out of the dark, from the edge of the firelight."),
          ("S", "reyn", "serious", "And now?"),
          ("S", "kael", "determined", "Now I don't go back."),
          ("N", "He sets the whetstone down."),
          ("S", "kael", None, "Across the Ashen Sea, when I was young, Lord Aldent gave me my life. I owed it to him. I paid him with this blade, cut by cut. Tonight I counted what my cuts bought."),
          ("S", "kael", "serious", "Debt. Paid."),
          ("N", "Across the river, a huge shape drops out of the dark onto a dead tree: a griffon vulture in a red coat, bald-headed, his wings as wide as a canoe is long. He shouts across the water in his own tongue. Mateo listens, and translates without turning his head."),
          ("S", "kael", None, "He says I'm a traitor."),
          ("S", "kael", None, "He says my lord will hear it in every port from here to the sea."),
          ("S", "kael", None, "He says he knows the way to the lagoon now, and he'll be there first."),
          ("S", "reyn", None, "Is that all?"),
          ("S", "kael", None, "He says something about my mother. I won't translate it."),
          ("N", "The vulture laughs, a sound like gravel, and lifts away over the trees."),
          ("S", "reyn", "angry", "So that's it? He burns a village, he feels bad, and now he's one of us?"),
          ("S", "kael", None, "I don't feel bad. I feel awake."),
          ("S", "reyn", "serious", "I don't trust him, Tezca."),
          ("S", "tezca_prince", "serious", "I know. I'm asking you to trust me."),
          ("C", "tezca_prince", [("He comes with us.", "He comes with us. That's my call, Reyn."),
                                 ("Let Mateo choose.", "Mateo? It's your choice.")]),
          ("S", "kael", None, "With you."),
          ("N", "Reyn looks at Mateo for a long moment."),
          ("S", "reyn", None, "...Then I'll watch him. That's mine."),
          ("S", "kael", None, "Good."),
      ]))

stage("9-9", "Warriors of the River", 73, 1.45, [[RV, RV], [RV, RV, RV]], "",
      ("Warriors of the River", "sky", [
          ("N", "Day. The river spreads out into a forest that stands in water to its knees, black and still as glass. No birds. No wind. Kusi stops talking, which has never happened before."),
          ("N", "Then canoes slide out of the trees on every side: giant otters with spears, river dolphins rising pink out of the black water round the canoe, harpy eagles silent on the branches overhead. Every spear turns toward the tiger in the dark coat."),
          ("S", "River Warrior", None, "A tiger with iron at his belt. The vulture sends his kittens now?"),
          ("S", "hector", "yelling", "We're not with him!"),
          ("S", "River Warrior", None, "Then you won't mind dying apart from him."),
      ]),
      ("Warriors of the River", "sky", [
          ("N", "Afterwards, the warriors circle again, spears up. Tezca shouts the only name he knows from this part of the world."),
          ("S", "tezca_prince", "serious", "We're friends of Ari Riverdrum!"),
          ("N", "Every canoe stops."),
          ("S", "River Warrior", None, "...Ari? Ari the loud? Ari who sings at the stern so the whole river has to listen?"),
          ("S", "kusi", "happy", "That's him! I've never met him, but that's him!"),
          ("S", "River Warrior", None, "Take them to the Queen."),
      ]))

stage("9-10", "Queen Jaci", 73, 1.0, [], "",
      ("Queen Jaci", "palace", [
          ("N", "Deep in the flooded forest, the trees open on a black lake, and on the lake there is a city: houses on great rafts lashed together, bridges of vine between them, carved poles where harpy eagles sit like guards, dolphins sliding under the boardwalks. A city outsiders swear isn't there."),
          ("N", "On a platform of polished wood sits a giant otter, grey at the muzzle, with a collar of river pearls and a spear taller than Tlachi."),
          ("S", "Queen Jaci", None, "My warriors say you speak the name of my sister's son. Say it again."),
          ("S", "tezca_prince", None, "Ari Riverdrum. He's a canoe captain on our lake, in the north. He took us across the sea to Ek'chan."),
          ("N", "The Queen sits back, slowly."),
          ("S", "Queen Jaci", None, "Three summers ago, a light came down on the river at dawn and took him out of the stern of his own canoe. His crew have waited at the river's mouth ever since. They light a fire every night so he can find his way home."),
          ("S", "Queen Jaci", None, "And he is... well?"),
          ("S", "tezca_prince", "happy", "He's the loudest person I know."),
          ("N", "Something in the Queen's face breaks, and then she laughs."),
          ("S", "Queen Jaci", None, "Then it is him."),
          ("S", "tezca_prince", "serious", "Queen Jaci, a vulture called Carrasco is going to your lagoon. We came to stop him."),
          ("N", "The laugh goes. She looks past Tezca, at Mateo."),
          ("S", "Queen Jaci", None, "So you want the sun's stone too. Everyone does. And this one came with the vulture."),
          ("S", "kael", None, "Yes."),
          ("S", "Queen Jaci", None, "And now?"),
          ("N", "Mateo unbuckles his sword and lays it on the boards at her feet."),
          ("S", "kael", "determined", "I ate your people's fish and brought them fire. I won't ask your pardon. Let me stand in front of your lagoon."),
          ("N", "For a long moment the Queen says nothing. Then she pushes the sword back to him with her foot."),
          ("S", "Queen Jaci", None, "Stand, then. And you, prince. Why should I let a boy from the north anywhere near the sun's stone?"),
          ("C", "tezca_prince", [("We'll fight beside you.", "I'm not here to take it from you. I'm here to stand with you."),
                                 ("Because Ari would.", "Because Ari would. You know he would.")]),
          ("S", "Queen Jaci", None, "...My sister's son always did pick his crew well."),
          ("S", "kael", None, "Carrasco is one day ahead."),
          ("S", "Queen Jaci", None, "Outsiders say my city doesn't exist. Good. Let the vulture find out it does."),
      ]))

stage("9-11", "The Deep Forest", 74, 1.45, [[IS, RW], [IS, IS, RW]], "",
      card("The Deep Forest", "dusk", "Jaci's warriors lead them through forest so deep that noon is a green dusk, on paths only the harpy eagles can see from above. Carrasco's men have cut their own road through it with steel: a scar of stumps that points straight at the lagoon."))

stage("9-12", "The Sacred Lagoon", 75, 1.45, [[IS, IS], [IS, IS, IH]], "",
      card("The Sacred Lagoon", "sky", "A round lagoon so still it holds the whole sky. Far down in its centre, something glows like a sunken sun. On the shore, Carrasco's men are lashing rafts together and lowering ropes and iron hooks into the water."))

stage("9-13", "Boss: Captain Carrasco", 76, 1.5, [[IS, IS], [CR]], "",
      ("Boss: Captain Carrasco", "sky", [
          ("N", "Over the lagoon stands one dead tree, white as bone. Carrasco sits on its highest branch in his red coat, wings half open, watching his men fish for the sun. He sees the crew, and Jaci's canoes behind them, and shouts down in his own tongue. Mateo translates."),
          ("S", "kael", None, "He says thank you for coming. It saves him hunting us."),
          ("S", "kael", None, "He says the stone is his. The river is his. And the queen can be his supper."),
          ("S", "Queen Jaci", None, "Tell him to come down and try."),
          ("S", "kael", None, "I already did."),
          ("N", "Carrasco drops out of the tree like a falling stone."),
          ("S", "hector", "yelling", "Kusi, stay with the Weaver!"),
          ("C", "hector", [("Keep them off the lagoon!", "Nobody touches the water!"),
                           ("Bring him down!", "Then we bring him down together!")]),
      ]),
      ("Captain Carrasco", "sky", [
          ("N", "Afterwards, Carrasco crashes into the shallows with his coat torn and half his feathers gone. Jaci's harpy eagles come down out of the canopy all at once. He beats his great wings, rises above the trees screaming in his own tongue, and is gone. His men run after him down their road of stumps."),
          ("S", "reyn", None, "What did he say?"),
          ("S", "kael", None, "That this isn't finished."),
          ("S", "reyn", "serious", "That's all he said?"),
          ("S", "kael", None, "No. But that's the part you need."),
          ("N", "Queen Jaci sets down her spear, walks into the lagoon, and dives. A long time later she comes up in the middle of it with the light in her paws. She swims back and holds it out to Tezca: a shard, glowing gold."),
          ("S", "Queen Jaci", None, "For longer than anyone remembers, this stone slept in my water and harmed no one. Now it brings vultures to my rivers and fire to my villages. A stone like that is no gift to keep. Take it far from here, prince, and keep it better than the vulture would have."),
          ("S", "tezca_prince", "determined", "I will, Queen Jaci. I promise."),
      ]), boss=True)

stage("9-14", "Ari Comes Upriver", 76, 1.0, [], "",
      ("Ari Comes Upriver", "dawn", [
          ("N", "Next morning, drums from downriver. Then singing, a lot of it, very loud. Round the bend comes a canoe so big it has its own painted eyes, twenty paddlers driving it, and in the stern, steering and roaring the song louder than all of them put together, a giant otter."),
          ("S", "ari", "happy", "WEAVER! Little prince! There you are!"),
          ("N", "The canoe slams into the jetty. Ari leaps out and the whole jetty bounces."),
          ("S", "ari", "happy", "For a whole moon something's been tugging at my ribs. South, south, south, like a fishhook. And I said, Ari, that's the Weaver. They've gone and got lost at the bottom of the world, and they need a captain! So I paddled my little canoe all the way down the coast, and at the river mouth, there was a fire..."),
          ("S", "kusi", "surprised", "The thread! Master Yupanqui said! The ones the Weaver ties stay tied to..."),
          ("S", "ari", "happy", "Who are you? I love you already."),
          ("N", "Then Ari sees who is standing at the end of the jetty, and stops. His huge voice goes small."),
          ("S", "ari", "sad", "...Auntie."),
          ("S", "Queen Jaci", None, "Three summers. Three summers, nephew, and not one message."),
          ("S", "ari", "embarrassed", "There was a light! And a lake! And a merchant prince, and a race..."),
          ("N", "Queen Jaci drops her spear and hugs him. It takes both her arms and most of his."),
          ("S", "ari", "happy", "And look, Auntie! My crew! They were at the river mouth with a fire going, three summers on. I told everyone they'd be fine. Didn't I say?"),
          ("N", "That night, Ari sings his crew's names, all twenty of them, the way he has every night in the north. This time they sing back."),
          ("N", "In the morning, Ari looks Mateo up and down."),
          ("S", "ari", None, "Who's the tiger?"),
          ("S", "kael", None, "Mateo."),
          ("S", "ari", "surprised", "The mockingbird's sword?"),
          ("S", "kael", None, "Was."),
          ("S", "ari", None, "Can you row?"),
          ("S", "kael", None, "No."),
          ("S", "ari", "happy", "You'll learn! She takes thirty. Pick your... oh, just get in."),
          ("S", "Queen Jaci", None, "Sail them home, nephew. Then come back and tell me everything. Slowly."),
          ("C", "ari", [("How long to home?", "Down to the sea, up the coast, up the rivers. A moon, if we sing."),
                        ("Welcome home, Ari.", "Home's a big word, Weaver. I've got two now.")]),
      ]))

stage("9-15", "The Long Sail Home", 77, 1.5, [[RJ, TB], [TB, TB, SD]], "sea",
      card("The Long Sail Home", "sky", "Down the great river to the sea, so wide the far bank is only a rumour, then north along the coast for days and days. Things in the brown water bump the hull to see what it is. Ari's crew sings. Mateo learns to row. Badly."))

stage("9-16", "Home Waters", 77, 1.0, [], "home",
      ("Home Waters", "dawn", [
          ("N", "Dawn on the lake. The great canoe comes in across the water to Tonatitlan with twenty paddlers singing, and half the city comes down to the docks to see what on earth is making that noise. Mazātl pushes to the front."),
          ("S", "rowan", "serious", "Hands. Now."),
          ("N", "Tezca holds out his hands. Mazātl counts, out loud."),
          ("S", "rowan", "happy", "...Ten. Good. Tlachi?"),
          ("S", "hector", None, "Ten."),
          ("S", "rowan", None, "I'm counting myself, thank you."),
          ("N", "Kusi stands on the dock with his mouth open, looking at the temples, the canals, the market, the crowds."),
          ("S", "kusi", "surprised", "It's bigger than the capital in the clouds. Don't tell the king I said so."),
          ("BG", "council"),
          ("N", "The council chamber. Tezca holds up the two new shards, and their light moves over the pillars. Itzel reaches for them; Balam lifts a hand."),
          ("S", "Balam", None, "At dawn, with the whole council."),
          ("N", "Balam looks at the shards. Then at his son."),
          ("S", "hector", None, "Brought him back, Great Chief."),
          ("S", "Balam", None, "Two stones. Two kingdoms at peace. ...You're late."),
          ("N", "Then Balam looks past them both, at the tiger standing at the back of the chamber in a dark coat."),
          ("S", "hector", "serious", "Great Chief, he..."),
          ("S", "Balam", "serious", "I know who he is."),
          ("N", "Balam walks down the chamber until he is face to face with Mateo."),
          ("S", "Balam", "serious", "You fought my son. Twice."),
          ("S", "kael", None, "Lost. Twice."),
          ("S", "Balam", None, "Then you know what he is."),
          ("S", "kael", "serious", "Yes. That's why I'm here."),
          ("N", "A long silence. Then Balam turns away."),
          ("S", "Balam", None, "Tlachi. Find him a room near yours."),
          ("S", "reyn", None, "I'm already watching him, Great Chief."),
          ("N", "Something that might almost be a smile crosses Balam's face, and is gone."),
          ("BG", "steps"),
          ("N", "Later, on the palace steps, Reyn falls in beside Tezca."),
          ("S", "reyn", None, "On the river, you made a call and I didn't like it."),
          ("S", "tezca_prince", None, "I know."),
          ("S", "reyn", "serious", "You were right. I'll follow your calls from now on. Most of them."),
          ("C", "tezca_prince", [("Most of them?", "Only most?"),
                                 ("Thank you, Reyn.", "Thank you, Reyn. That means a lot.")]),
          ("S", "reyn", "happy", "Don't let it go to your head, prince."),
          ("N", "At the foot of the steps, someone is waiting for them: Kanek, turning his tally book over in his hands. He isn't smiling."),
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
