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
      ("The Cloud Forest", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "East from the capital, and down, and down. The great road ends at a last way station; past it, a path of mossy steps drops into cloud. Kusi has never been beyond the station. He mentions this twelve times.", "choices": []}),
      ]))

stage("9-2", "Mist and Moss", 69, 1.35, [[DM, NM], [DM, NM, NM]], "road",
      ("Mist and Moss", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Trees bearded with moss, orchids on every branch, mist so thick that Tlachi keeps one hand on Tezca's shoulder. Things move in the cloud, close and quiet, and they are not birds.", "choices": []}),
      ]))

stage("9-3", "The River's Head", 70, 1.35, [[W, RW], [W, W, RW]], "road",
      ("The River's Head", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The streams run together and become a river, brown and fast, going east. On the bank, Reyn crouches over the mud for a long time. Forty pairs of iron boots. Hounds. A big bird's feet, clawed like hands. And one set, light and careful, that he knows. \"Mateo.\" Someone is going down this river ahead of them.", "choices": []}),
      ]))

stage("9-4", "Down the River", 70, 1.35, [[RJ, TB], [RJ, TB, TB]], "road",
      ("Down the River", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi lashes balsa logs together with his knot-cord. \"I've never tied a boat,\" he says. \"It's only a very big knot.\" It floats. Mostly. The river carries them east, and the trees close over it like a roof.", "choices": []}),
      ]))

stage("9-5", "The Rapids", 71, 1.4, [[TB, TB], [TB, SD]], "road",
      ("The Rapids", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "White water. The raft comes apart on the rocks and spits them out one by one onto a sandbank. Nobody is lost; Kusi counts twice to be sure. Downstream, above the trees, smoke is rising.", "choices": []}),
      ]))

stage("9-6", "The Burned Village", 71, 1.4, [[IS, IS], [IS, IS, HD]], "",
      ("The Burned Village", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The village stood on stilts over the river. Now it is black posts in the water, still smoking. Burned nets hang from the poles. On the bank sit the survivors: giant otters, a pair of old river turtles, children wrapped in leaves.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the middle of the ash, a tiger in a dark coat is carrying river water in a clay pot from the ruins and pouring it over the last hut that still has a roof.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Mateo.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi steps in front of Tezca. Mateo doesn't turn round. He fills the pot again.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Not today.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Did you do this?", "choices": [], "emotion": "angry", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo pours. Stops.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "No.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "An old giant otter gets up from the bank, leaning on a paddle.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "He came four days ago, alone, in a little boat, asking for food. We gave him fish. He paid in iron, which nobody can eat. The next day the others came down the river behind him. The vulture.", "choices": [], "name": "Moema", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Vulture?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "A great bald bird in a red coat, who talks like stones in a pot. He wanted the way to the sacred lagoon. We wouldn't give it. So he burned our houses, one at a time, until somebody did.", "choices": [], "name": "Moema"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Silence. Tezca looks at Mateo.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Carrasco.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Your friend.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "No.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Shouts from the far end of the village: men in iron boots dragging the last canoes off the bank, torches in their hands. Carrasco's rearguard, come back for what's left. Mateo draws his sword. For the first time, its point is not toward Tezca.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Fight beside him!", "reply": "Together, then. Just this once."}, {"text": "Don't trust him.", "reply": "I don't. But they're burning the canoes!"}]}),
      ]),
      ("The Burned Village", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, the looters run for their boats. Mateo wipes his blade on the grass and sheathes it. He doesn't leave. Kusi kneels among the children, his cord already out.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Hold still, little one. A good knot fixes almost anything.", "choices": [], "enter": "fade", "at": "left"}),
      ]))

stage("9-7", "Carrasco's Men", 72, 1.4, [[IS, IS, HD], [IS, IS, IS]], "",
      ("Carrasco's Men", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "At dusk more boats come up the river with torches lit, to finish what the rearguard started. Mateo stands on the bank beside Tlachi and doesn't say a word. He doesn't need to.", "choices": []}),
      ]))

stage("9-8", "Mateo Turns", 72, 1.0, [], "",
      ("Mateo Turns", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night. A fire on the bank. The survivors sleep under the one roof left. Moema has given the crew a canoe, one of three the looters didn't take. Mateo sits apart from the fire, sharpening his sword. Tezca sits down next to him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You could have gone back to him. You didn't.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "For a long time Mateo says nothing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "The company was starving in the mountains. Carrasco sent me down the river to find food. I found these people. They fed me. They asked for nothing.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I went back and told him. Fish, and canoes, and a village that knew the forest. He came for the fish. He stayed for the fire.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You didn't know he would.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I knew him.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "How did you even get here before us?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Leoncio had your old condor's cords read before you did. My lord sent us east the day he left the camp.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn's voice comes out of the dark, from the edge of the firelight.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "And now?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Now I don't go back.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He sets the whetstone down.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Across the Ashen Sea, when I was young, Lord Aldent gave me my life. I owed it to him. I paid him with this blade, cut by cut. Tonight I counted what my cuts bought.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Debt. Paid.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Across the river, a huge shape drops out of the dark onto a dead tree: a griffon vulture in a red coat, bald-headed, his wings as wide as a canoe is long. He shouts across the water in his own tongue. Mateo listens, and translates without turning his head.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He says I'm a traitor.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He says my lord will hear it in every port from here to the sea.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He says he knows the way to the lagoon now, and he'll be there first.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Is that all?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He says something about my mother. I won't translate it.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The vulture laughs, a sound like gravel, and lifts away over the trees.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "So that's it? He burns a village, he feels bad, and now he's one of us?", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I don't feel bad. I feel awake.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "I don't trust him, Tezca.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I know. I'm asking you to trust me.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "He comes with us.", "reply": "He comes with us. That's my call, Reyn."}, {"text": "Let Mateo choose.", "reply": "Mateo? It's your choice."}]}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "With you.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn looks at Mateo for a long moment.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "...Then I'll watch him. That's mine.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Good.", "choices": []}),
      ]))

stage("9-9", "Warriors of the River", 73, 1.45, [[RV, RV], [RV, RV, RV]], "",
      ("Warriors of the River", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Day. The river spreads out into a forest that stands in water to its knees, black and still as glass. No birds. No wind. Kusi stops talking, which has never happened before.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then canoes slide out of the trees on every side: giant otters with spears, river dolphins rising pink out of the black water round the canoe, harpy eagles silent on the branches overhead. Every spear turns toward the tiger in the dark coat.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "A tiger with iron at his belt. The vulture sends his kittens now?", "choices": [], "name": "River Warrior", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "We're not with him!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then you won't mind dying apart from him.", "choices": [], "name": "River Warrior"}),
      ]),
      ("Warriors of the River", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, the warriors circle again, spears up. Tezca shouts the only name he knows from this part of the world.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We're friends of Ari Riverdrum!", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Every canoe stops.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...Ari? Ari the loud? Ari who sings at the stern so the whole river has to listen?", "choices": [], "name": "River Warrior", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "That's him! I've never met him, but that's him!", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Take them to the Queen.", "choices": [], "name": "River Warrior"}),
      ]))

stage("9-10", "Queen Jaci", 73, 1.0, [], "",
      ("Queen Jaci", "palace", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Deep in the flooded forest, the trees open on a black lake, and on the lake there is a city: houses on great rafts lashed together, bridges of vine between them, carved poles where harpy eagles sit like guards, dolphins sliding under the boardwalks. A city outsiders swear isn't there.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On a platform of polished wood sits a giant otter, grey at the muzzle, with a collar of river pearls and a spear taller than Tlachi.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "My warriors say you speak the name of my sister's son. Say it again.", "choices": [], "name": "Queen Jaci", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Ari Riverdrum. He's a canoe captain on our lake, in the north. He took us across the sea to Ek'chan.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The Queen sits back, slowly.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Three summers ago, a light came down on the river at dawn and took him out of the stern of his own canoe. His crew have waited at the river's mouth ever since. They light a fire every night so he can find his way home.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "", "text": "And he is... well?", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He's the loudest person I know.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Something in the Queen's face breaks, and then she laughs.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then it is him.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Queen Jaci, a vulture called Carrasco is going to your lagoon. We came to stop him.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The laugh goes. She looks past Tezca, at Mateo.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "So you want the sun's stone too. Everyone does. And this one came with the vulture.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Yes.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "And now?", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo unbuckles his sword and lays it on the boards at her feet.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I ate your people's fish and brought them fire. I won't ask your pardon. Let me stand in front of your lagoon.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "For a long moment the Queen says nothing. Then she pushes the sword back to him with her foot.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Stand, then. And you, prince. Why should I let a boy from the north anywhere near the sun's stone?", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "We'll fight beside you.", "reply": "I'm not here to take it from you. I'm here to stand with you."}, {"text": "Because Ari would.", "reply": "Because Ari would. You know he would."}]}),
          ("L", {"kind": "Say", "speaker": "", "text": "...My sister's son always did pick his crew well.", "choices": [], "name": "Queen Jaci"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Carrasco is one day ahead.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Outsiders say my city doesn't exist. Good. Let the vulture find out it does.", "choices": [], "name": "Queen Jaci"}),
      ]))

stage("9-11", "The Deep Forest", 74, 1.45, [[IS, RW], [IS, IS, RW]], "",
      ("The Deep Forest", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Jaci's warriors lead them through forest so deep that noon is a green dusk, on paths only the harpy eagles can see from above. Carrasco's men have cut their own road through it with steel: a scar of stumps that points straight at the lagoon.", "choices": []}),
      ]))

stage("9-12", "The Sacred Lagoon", 75, 1.45, [[IS, IS], [IS, IS, IH]], "",
      ("The Sacred Lagoon", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "A round lagoon so still it holds the whole sky. Far down in its centre, something glows like a sunken sun. On the shore, Carrasco's men are lashing rafts together and lowering ropes and iron hooks into the water.", "choices": []}),
      ]))

stage("9-13", "Boss: Captain Carrasco", 76, 1.5, [[IS, IS], [CR]], "",
      ("Boss: Captain Carrasco", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Over the lagoon stands one dead tree, white as bone. Carrasco sits on its highest branch in his red coat, wings half open, watching his men fish for the sun. He sees the crew, and Jaci's canoes behind them, and shouts down in his own tongue. Mateo translates.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He says thank you for coming. It saves him hunting us.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He says the stone is his. The river is his. And the queen can be his supper.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Tell him to come down and try.", "choices": [], "name": "Queen Jaci", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I already did.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Carrasco drops out of the tree like a falling stone.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Kusi, stay with the Weaver!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Choice", "speaker": "hector", "text": "", "choices": [{"text": "Keep them off the lagoon!", "reply": "Nobody touches the water!"}, {"text": "Bring him down!", "reply": "Then we bring him down together!"}]}),
      ]),
      ("Captain Carrasco", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, Carrasco crashes into the shallows with his coat torn and half his feathers gone. Jaci's harpy eagles come down out of the canopy all at once. He beats his great wings, rises above the trees screaming in his own tongue, and is gone. His men run after him down their road of stumps.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "What did he say?", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "That this isn't finished.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "That's all he said?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "No. But that's the part you need.", "choices": []}),
          ("L", {"kind": "Picture", "label": "cg_16_lagoon_shard"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Queen Jaci sets down her spear, walks into the lagoon, and dives. A long time later she comes up in the middle of it with the light in her paws. She swims back and holds it out to Tezca: a shard, glowing gold.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "For longer than anyone remembers, this stone slept in my water and harmed no one. Now it brings vultures to my rivers and fire to my villages. A stone like that is no gift to keep. Take it far from here, prince, and keep it better than the vulture would have.", "choices": [], "name": "Queen Jaci", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I will, Queen Jaci. I promise.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerright"}),
      ]))

stage("9-14", "Ari Comes Upriver", 76, 1.0, [], "",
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

stage("9-15", "The Long Sail Home", 77, 1.5, [[RJ, TB], [TB, TB, SD]], "sea",
      ("The Long Sail Home", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Down the great river to the sea, so wide the far bank is only a rumour, then north along the coast for days and days. Things in the brown water bump the hull to see what it is. Ari's crew sings. Mateo learns to row. Badly.", "choices": []}),
      ]))

stage("9-16", "Home Waters", 77, 1.0, [], "home",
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
