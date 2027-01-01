"""The new campaign, Chapter 4: Tlaxcatlan (owner-approved script, 26 Dec 2026;
doc "Sunweaver Chapter IV script", https://claude.ai/artifact/3rSDSy1t69JkUpE1XcrF28).

Adds Chapter 4's 22 stages (after Chapter 3, before the hidden trial stage), their scenes, their map places, the
Tlaxcatlan Warrior and four bosses. Run after campaign_ch3.py:

    python3 -I Tools/story/campaign_ch4.py

Script lines as in campaign_ch1.py. Running it again replaces Chapter 4 rather than adding it twice.
"""
import json, os, sys
import loans   # trial fighters: who the story puts in a fight, and who may be borrowed

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT

M, C, G, T, W = "mossling", "cinderbat", "gloommoth", "thornboar", "direwolf"
IB, IR, IG, HD = "ironshod_boar", "ironshod_ram", "ironshod_badger", "warhound_tracker"
TW = "tlaxcatlan_warrior"
VB, VF, DU, XI, KA = "boss_vesper", "boss_vesper_free", "boss_durgan_free", "boss_xico", "boss_kael"

ENEMIES = [
    {"id": TW, "name": "Tlaxcatlan Warrior", "element": "ember", "hpMul": 1.45, "atkMul": 1.3, "defMul": 1.2, "speed": 106, "boss": False, "tier": 7,
     "trait": "Sunder", "traitChance": 0.35, "traitPower": 0.25, "desc": "A spearman of Tlaxcatlan in quilted cotton armour, carrying a new steel blade he hasn't learned to trust.",
     "art": "direwolf", "tint": [0.98, 0.76, 0.5]},
    {"id": VF, "name": "Shadow Panther, Unchained", "element": "arcane", "hpMul": 5.5, "atkMul": 1.85, "defMul": 1.1, "speed": 132, "boss": True, "tier": 10,
     "hero": "vesper", "trait": "TwinStrike", "traitChance": 0.5, "traitPower": 0.6,
     "desc": "The chain is broken and he is only half awake. Everyone in the room looks like his captor."},
    {"id": DU, "name": "Durgan Ironhide", "element": "ember", "hpMul": 6.5, "atkMul": 1.7, "defMul": 1.35, "speed": 96, "boss": True, "tier": 10,
     "hero": "durgan", "trait": "Enrage", "traitChance": 1.0, "traitPower": 0.35,
     "desc": "The envoy's champion. Not bound; he fights for whoever keeps his table full, and he is having the time of his life."},
    {"id": XI, "name": "Xico, War Captain", "element": "verdant", "hpMul": 6.0, "atkMul": 1.75, "defMul": 1.25, "speed": 118, "boss": True, "tier": 10,
     "hero": "xico", "trait": "Sunder", "traitChance": 0.5, "traitPower": 0.3,
     "desc": "He doesn't follow anyone he hasn't fought."},
    {"id": KA, "name": "Mateo, the Ashen Duelist", "element": "ember", "hpMul": 6.8, "atkMul": 1.9, "defMul": 1.3, "speed": 120, "boss": True, "tier": 11,
     "hero": "kael", "trait": "Weaken", "traitChance": 0.5, "traitPower": 0.25,
     "desc": "The envoy's sword, alone on the bridge. One word, one cut."},
]

STAGES = []


def stage(sid, name, level, power, waves, place, intro=None, outro=None, boss=False):
    STAGES.append((sid, name, level, power, waves, place, intro, outro, boss))


def card(name, bg, text):
    return (name, bg, [("N", text)])


stage("4-1", "The Road South", 22, 1.1, [[T, W], [T, W, C]], "road",
      ("The Road South", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The road south climbs out of the lake country. Tonatitlan is already small behind the crew. Bram leads, because Bram says he knows the way. He does not.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "Bram? We've passed that rock before.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "That's a different rock.", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "It has my drawing on it.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Let's try left this time. We have to reach Tlaxcatlan before Cacamatl's friends sell them any more steel. And if they brought a shard with them, we need to find it.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Tlaxcatlan has fought your father for forty years, young lord. They won't be happy to see us.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Should I announce us when we get there? Loudly?", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Everyone, at once: No.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Something growls behind the rock with Tochin's drawing on it.", "choices": []}),
      ]),
      ("The Low Fire", "camp", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night, on the hill road. The fire has burned low. Bram is snoring like a landslide, and Ollin has fallen asleep sitting up, still holding the spoon. That leaves the boys.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "What does everybody miss? I'll go first. My bed. It has a roof over it.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Honey tamales.", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "The west gate. At night, when it's quiet.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "You miss work?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "...I like the gate.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Stage", "speaker": "tezca_prince", "text": "", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "We had a house on a hill. You could see the smoke from everybody's cooking.", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Ours had a pond.", "choices": [], "emotion": "sad", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody says anything. They all know what happened to the village on the hill, and to the glade.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "It's all right. It's just strange. I keep missing a place that isn't there.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi takes off his blanket and drops it round the two of them. He doesn't mention it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then miss ours. You live there too. Both of you. I mean it.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "...Can I have the room with the balcony?", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "No.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "That gets a laugh, and it's easier after that.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "All right. Important question. Is there a girl?", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Suddenly everybody is very interested in the fire.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "There's a drummer back home, at the lake gate. She's my age. I've written her eleven proclamations.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What did she say?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "I've never read her any! ...Your turn, Mazātl.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Me? No. I don't... I've got seedlings.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Seedlings?", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mazātl goes red to the tips of his ears, and tries to hide behind his satchel.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Leave him alone. He doesn't have to have one.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "...Thank you. They're very good seedlings.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "There's a girl who gathers greens out on the garden islands. She's my age. She's really nice.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Oh?", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "She'd bring me a basket. Every market day. Little cakes, and berries, and one time a whole roasted squash. And she'd give me the biggest smile I've ever seen.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Every market day?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Every one! I never thought anything of it. I mean, she's nice to everybody.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "She's never brought me a basket.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Or me.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Or anybody, Tochin.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tochin thinks about this very hard. His ears go slowly up.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "...I'd just really like a basket right now.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Tlachi's got one too. The girl with the sticks.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Everyone expects Tlachi to say no. He looks at the fire for a while.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "It's not like that. She lives by the west gate. When we were small we fought with sticks every day, until it got dark. She was better than me.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Better than you?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "She broke my thumb once. She laughed so hard she fell in the canal.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Stage", "speaker": "tzayul", "text": "", "emotion": "sad", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He's nearly smiling. Then he isn't.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "One day she came to the gate without her stick. She said she couldn't play any more. She didn't say why. I knew why. It was because she's a girl.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What did you do?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I asked my father to just let her play. He said women only fight when the men are weak. He said she stays home because she believes in us.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The fire pops.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Did anybody ask her?", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi opens his mouth. Nothing comes out.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "...No.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I see her at the well sometimes. She says \"good morning, shield-bearer\", as if we'd never met. I miss playing with her. Even if it was against the rules.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody makes a joke. Even Tzayul.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "When we get home, take her a stick.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "It's against the rules, young lord.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I know. Take her a good one.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi doesn't answer. But he picks a long, straight branch out of the firewood, looks down the length of it, and puts it by his pack instead of on the fire.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "What about you, Tezca? You're a prince. They must line up.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "They bow. That's all they do. They look at the floor until I've gone. I don't even know what any of them sounds like. You're the first people who ever told me to shut up.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Shut up, young lord.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "See? Like that. ...I never had friends. I had guards.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I'm your guard.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You're my best friend, you idiot.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "...You too.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "I miss home too.", "reply": "Then you can miss ours, until you find yours."}, {"text": "This feels like home.", "reply": "...Yeah. It does, doesn't it?"}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The snoring stops.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Some of us are trying to sleep. ...Read her the proclamation, lad.", "choices": [], "enter": "fade", "at": "center"}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "By the time the fire is out, Tochin is asleep against Tlachi's shoulder, with his helmet over his eyes. Tlachi's arm has gone numb. He doesn't move it until morning.", "choices": []}),
      ]))

stage("4-2", "Xico in the Maize", 23, 1.0, [], "",
      ("Xico in the Maize", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Maize on every terrace, taller than Bram. The rows rustle on both sides. Then they go silent.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Why did it go quiet?", "choices": [], "emotion": "frightened", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "An obsidian-tipped spear stops a finger's width from Tezca's nose. Behind it, an ocelot grins out of the maize.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Tonatitlan. I can smell your lake from here. Come for your tribute early?", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Tlaxcatlan pays us no tribute.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "And it never will. So what are you doing in my maize?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I'm Tezca, son of Huemac. His envoy. I've come to see your lord.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "An envoy. Your father sends envoys now instead of armies. That's either clever or desperate.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks past Tezca, at Bram.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "And you. I know you. The Pit. Three summers.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Undefeated.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Until you fight me.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Any time.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Not now.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xico lowers the spear, still grinning.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Xico. War captain of Tlaxcatlan. If you want Lord Maxixcatl, you'll wait. He's busy getting ready for guests.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What guests?", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The grin goes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Important ones. From across the sea. Come on. If you walk my fields alone, the patrols will have your tails for trophies.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca looks at Tlachi.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "From across the sea. They're here already.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "xico", "text": "", "choices": [{"text": "Thank you, Xico.", "reply": ""}, {"text": "Why help us?", "reply": "I'm not helping. I'm watching."}]}),
      ]))

stage("4-3", "Between the Rows", 23, 1.1, [[TW, TW], [TW, IG, TW]], "",
      ("Between the Rows", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xico leads the crew along the terraces toward the city. A patrol steps out of the maize and blocks the path. Their blades are bright and new. One of them isn't from here at all: a badger in steel.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Lower those. They're with me.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The soldiers don't move. They look at the badger. The badger shakes his head.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "I'm your captain. Since when do you look at him first?", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Are those swords steel?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Steel. My lord's new toys. They came with new teachers.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "So you don't like it either.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "I didn't say that.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He steps out of the way.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "But I'd love to see how good the toys are. After you, envoy.", "choices": [], "emotion": "happy"}),
      ]))

stage("4-4", "The Ballgame", 24, 1.0, [], "",
      ("The Ballgame", "ball_court", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlaxcatlan's ball court: two sloping stone walls, a stone ring high on each, and what looks like the whole city on the terraces above. On a shaded bench sits an old sloth in a crown of golden maize leaves.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Huemac's son. Here. In my court. ...Speak slowly. I am old, and you are young, and the young talk too fast.", "choices": [], "name": "Maxixcatl", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Lord Maxixcatl. My father sends greetings, and a question. Why is Tlaxcatlan buying steel?", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A long, slow pause.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Because Tonatitlan has asked us for tribute for forty years, and for forty years we have said no with obsidian. Obsidian breaks, envoy. Steel does not.", "choices": [], "name": "Maxixcatl", "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xico calls up from the court.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Then say no the old way, on the court! Envoy, I challenge you. One game. If you're still standing at the end, you stay as our guests. If not, you go home.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Young lord, you don't even know the rules.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "And here the challenged plays alone. Unless he's afraid.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...I'll play.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "You can do this.", "reply": ""}, {"text": "This is a terrible idea.", "reply": ""}]}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Probably both.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Stage", "speaker": "tezca_prince", "text": "", "emotion": "determined", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The game is fast and brutal. The rubber ball cracks off hips and walls. Tezca falls more often than he stands, and gets up every time. Slowly, the crowd starts to cheer for the one who keeps getting up.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "xico", "text": "", "emotion": "serious", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then the crowd goes quiet. At the top of the terraces, a party of strangers has arrived.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A slim mockingbird in fine grey robes. A boar the size of a hut, laughing at something. A tiger in red and gold, silent. And behind them, a black panther in chains of light, his eyes empty.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The ball rolls to a stop at Tezca's feet.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Lord Maxixcatl. I am Neli. I speak for my lord across the sea. His gifts have arrived a day early. I hope we are welcome.", "choices": [], "name": "Neli", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Two of her servants carry a long crate forward; steel gleams between its slats. Neli herself places a small carved box in Maxixcatl's slow hands. Behind her, the panther's chains of light flicker, and turn toward the old lord.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "And the rest of my lord's gift. Tomorrow night, at the feast, we set it in your crown for all to see.", "choices": [], "name": "Neli"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xico has stopped playing.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xico, under his breath:", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Gifts.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The game is over. Tomorrow night, we feast.", "choices": [], "name": "Maxixcatl"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Maxixcatl's slow eyes move from Tezca to Xico. The panther's empty eyes follow them, and stop. The Weaver feels the hum again, the same as in Cacamatl's hall.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca, quietly:", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Another one. Another chain.", "choices": [], "emotion": "serious"}),
      ]))

stage("4-5", "Shadow on the Wall", 24, 1.1, [[VB]], "",
      ("Shadow on the Wall", "palace", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night, in the guest rooms. Everyone is asleep. Almost everyone.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A shutter swings open without a sound. A shadow comes over the sill, darker than the dark, and crosses the floor to where Tezca sleeps. Steel slides from a sheath.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The Weaver wakes to a hum like the Sunstone's, very close.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Tezca, wake up!", "reply": ""}, {"text": "(Shout for Tlachi.)", "reply": ""}]}),
          ("L", {"kind": "Picture", "label": "cg_10_tochin_waves"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tochin sits up, half asleep, sees a shape standing over Tezca, and does what he does with every shape he doesn't know. He waves.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "...Hello?", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The shadow freezes. One heartbeat. Two.", "choices": []}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It is enough. Tlachi's tepoztopilli comes through the dark, the blade meant for Tezca's throat bites into the mat instead, and the room explodes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Torches! Somebody light a torch!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the sudden light: the black panther from the ballgame, eyes empty, chains of light trailing off through the window toward the palace.", "choices": []}),
      ]),
      ("Shadow on the Wall", "palace", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, the chains of light pull tight, as if someone far away has tugged a leash. The panther goes out of the window the way he came, over the rooftops, gone.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca stares at the cut in his mat.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He was going to...", "choices": [], "emotion": "frightened", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "He didn't. Tochin waved at him.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Was that bad?", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "No. That was the best thing anyone's ever done.", "choices": [], "enter": "fade", "at": "centerright"}),
      ]))

stage("4-6", "Xico's Secret", 24, 1.0, [], "",
      ("Xico's Secret", "palace", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Minutes later, a knock at the broken shutter. Xico climbs in, bruised from the ballgame, and stops dead at the wreckage.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "The panther. He was here.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He came for me. Tochin saw him first.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xico, low:", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "My lord doesn't climb stairs. He sends others.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "You got up eleven times today. I counted. Nobody gets up eleven times. Someone else noticed too.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Listen. That box the mockingbird gave him is a stone. She says it's a piece of your Sunstone, and whoever holds it holds the panther. Tomorrow night at the feast, he sets it in the Maize Crown, in front of everyone.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "And you don't want that.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Tlaxcatlan has never knelt. Not to your father, not to anyone. Steel bought with our maize, a foreign stone in our crown, a chained assassin in our storerooms... that's kneeling. It just takes longer.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "I swore never to raise my spear against my own lord. But I can show you a door.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He draws in the dust: the granary, and a line from it to the feast hall.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Under the old granary there's a tunnel. Grain-carriers dug it in my grandfather's time, to feed the hall in a siege. It comes out in the storerooms under the feast, where they keep the steel. And the panther.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "You've seen him?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Stage", "speaker": "rowan", "text": "", "emotion": "sad", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "I took him water. He didn't drink it. He didn't see me.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then this is the plan. Tomorrow night I go to the feast by the front door, as envoy. He won't send his panther in front of the whole city, and they'll all be watching me. Weaver, you take the others through the tunnel.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Leave it to us.", "reply": ""}, {"text": "Be careful up there.", "reply": ""}]}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You too.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "And me?", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "An envoy needs a herald.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tzayul's face does something complicated and wonderful.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "I'll take the tunnel. Feasts are for sitting still.", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "You won't fit in a tunnel.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "We'll see.", "choices": [], "emotion": "happy"}),
      ]))

stage("4-7", "Shadow in the Granary", 25, 1.1, [[TW, IR], [TW, IR, TW]], "",
      ("Shadow in the Granary", "storehouse", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The next evening. The feast drums are starting. Tezca and Tzayul walk up to the front doors of the feast hall, where everyone can see them.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "That's the distraction. On the other side of the city, everyone else slips into the old granary to find Xico's tunnel. But somebody is already inside. They hear a grunt of pain, and a body hitting sacks of maize.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the last light from the hole in the roof, Xico is fighting for his life. The panther moves round him like smoke, and every pass leaves a new cut.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xico spits blood, grinning anyway.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Someone told my lord I came to your rooms!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Xico!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Palace guards pour in behind the panther, to finish whatever he leaves.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "hector", "text": "", "choices": [{"text": "Get to Xico!", "reply": ""}, {"text": "Hold the doorway!", "reply": ""}]}),
      ]),
      ("Shadow in the Granary", "storehouse", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, the chains of light tug again. The panther stops mid-stride and is gone up through the roof-hole without a sound.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xico sits down hard on a sack of maize. Mazātl is already at his side.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "My own lord. My own lord sent his knife for me.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Hold still.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "I've been his captain since I could hold a spear. He chose me as his heir.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "And tonight he chose a panther.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xico looks at the tunnel mouth in the floor. Then at the Weaver.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "I'm still under oath. Until he says it to my face, I'm still under oath. ...Go. The tunnel's there. I'm going to the feast, to stand behind his chair where he can see me.", "choices": [], "emotion": "determined"}),
      ]))

stage("4-8", "The Tight Bend", 25, 1.1, [[G, W], [G, W, G]], "",
      ("The Tight Bend", "depths", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The tunnel runs under the whole city, from the granary to the storerooms below the feast. It's cold and wet, and tree roots hang from the ceiling. Then it narrows to a crack between two shoulders of rock.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi goes through sideways. Mazātl and Ollin slip after him. Tochin doesn't even duck. Then Bram.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "It's fine. It's fine. I'm mostly tail.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He is stuck. Very stuck.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Breathe out.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "I am breathing out! I've never breathed out this much in my life!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Wait! Ollin, the chia oil!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "That's for the torches!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "He's the torch now!", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A splash of oil, a heave, and Bram pops through like a cork, landing on Tlachi.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "...Good shield-bearer.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "I'm not anybody's shield-bearer. Yet.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Something hisses in the dark ahead.", "choices": []}),
      ]),
      ("The Tight Bend", "depths", [
          ("L", {"kind": "Say", "speaker": "bram", "text": "Nobody tells the Pit about the oil.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Everybody's telling the Pit about the oil.", "choices": [], "enter": "fade", "at": "right"}),
      ]))

stage("4-9", "Well Done", 26, 1.1, [[W, G], [W, W, G]], "",
      ("Well Done", "depths", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The tunnel ends at the bottom of an old dry well. High above: a square of torchlight, and the sound of a great many people eating.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "The storerooms are above us. Someone has to climb up and drop a rope.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Me. I'm the smallest.", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "No.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "You always say stay behind you. If I climb, I'm above you. That's different.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi looks at the shaft. At Tochin. At the shaft.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "...If you fall, I catch you. Go.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tochin climbs. Halfway up a stone slips, and he hangs by one paw while Tlachi forgets to breathe. Then he is over the lip. A rope comes snaking down.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Lord Tlachi! I did it!", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi, quietly:", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Well done. ...And stop calling me lord.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Behind them, something is coming up the tunnel.", "choices": []}),
      ]))

stage("4-10", "Glowmoss", 27, 1.15, [[TW, IR], [TW, HD, IR]], "",
      ("Glowmoss", "depths", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The rope leads up into the storerooms under the feast hall. Somebody has put out every torch, and it's completely dark. Ollin's oil pot is empty. It all went on Bram.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "I packed four spare torches. A fire drill. A blanket. Honey cakes. And not one drop of extra oil.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "There. Look.", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the wall, a patch of moss glows the palest green. Mazātl scrapes it gently into the clay pot, murmuring to it, and it glows brighter.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Glowmoss. It lives on old grain dust. It'll last till morning if we're kind to it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "You talked to it.", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "You talk to linen.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "Linen listens.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the green light: rows of crates stamped with a foreign mark, and the gleam of steel between the slats. At the far end of the room is a black shape in chains of light. He doesn't move. Nobody has told him to.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "It's him. Can't we free him now?", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Not without the stone. And the stone is upstairs, with Tezca.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Between them and the stairs, the storeroom guards turn round.", "choices": []}),
      ]),
      ("Glowmoss", "depths", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The guards are down. Through the ceiling come the drums of the feast, and then a voice, shaking a little, but very loud.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "That's Tzayul!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Then we're right under them. We should be up there.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "The stairs are over there, Bram.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Bram looks up at the wooden ceiling. He starts to smile.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Bram. No.", "choices": [], "emotion": "serious"}),
      ]))

stage("4-11", "Durgan at the Feast", 28, 1.2, [[IB, IB], [DU]], "",
      ("Durgan at the Feast", "palace_hall_night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Upstairs, the feast hall blazes with torches: long tables, roast meat, maize beer. Lord Maxixcatl sits at the head with Neli beside him. The enormous boar eats like three people. The tiger in red and gold stands by the wall. Xico stands behind his lord's chair, very still, a fresh bandage on his arm. His lord does not look at him.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tzayul steps forward. His voice shakes on the first word, then fills the hall.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Hear me, people of Tlaxcatlan! Tezca, son of Huemac, envoy of Tonatitlan, greets your lord, and asks him one thing: who sells you your steel, and what do they want for it?", "choices": [], "emotion": "yelling", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Silence. Tzayul's tail feathers tremble. He whispers:", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "I said it out loud.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The envoy asks good questions. My lord asks only friendship: steel for maize. And tonight, his gift is set in the crown.", "choices": [], "name": "Neli", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Maxixcatl passes her the small carved box. She opens it: a sliver of carved sun-stone, glowing, ready for the Maize Crown. Far below their feet, the panther's chains of light flare.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Set it in the crown.", "choices": [], "name": "Maxixcatl", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Lord Maxixcatl, before you wear it, everyone here should know what that stone is for. Your panther came for me last night, in my bed.", "choices": [], "emotion": "angry", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Behind the lord's chair, Xico steps forward.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "And for me. An hour ago, in the granary.", "choices": [], "emotion": "angry", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The hall goes very quiet. Every face turns to Xico's bandaged arm, then to his lord.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Maxixcatl answers slowly.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "An heir who carries tales to my enemies is no heir.", "choices": [], "name": "Maxixcatl", "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xico takes the captain's feathers from his hair and lays them on the table in front of his lord.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Then I'm no captain. My oath was to a lord. Not to a knife in the dark.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Neli studies Tezca carefully.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "You know what the stone is, envoy. You know a great deal.", "choices": [], "name": "Neli"}),
          ("L", {"kind": "Picture", "label": "cg_11_floor_bursts"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The floor bursts. Up through the planks comes an alligator covered in chia oil and grain dust, with everyone else behind him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Sorry! Wrong room!", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The boar stands. He is enormous. He is delighted.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "The Pit champion! I've heard of you, little lizard! Three summers! Let's make it four! Loser buys the mead!", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Little?", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Durgan. Keep them busy.", "choices": [], "name": "Neli", "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Bram, he's yours!", "reply": ""}, {"text": "Everyone, together!", "reply": ""}]}),
      ]),
      ("Durgan", "palace_hall_night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, Durgan sits down hard on what's left of a table, laughing so loudly the torches shake.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "HA! A real fight! Not one of those polite duels! Lizard, I'll remember you.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Bram. Remember it right.", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the smoke, Neli steps up to Tezca. For a moment the hall is very quiet around them. Then she bows, deeply, the way one envoy bows to another.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Very low:", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I gave him the leash. I did not choose what he did with it.", "choices": [], "name": "Neli", "emotion": "sad", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Envoy. My lord will want to meet you.", "choices": [], "name": "Neli"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Tell your lord...", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "fade", "choices": [], "name": "Neli"}),
          ("L", {"kind": "Stage", "speaker": "durgan", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She is already gone, out into the night with Durgan and the tiger. On the table, the little carved box lies open. Maxixcatl reaches for it. It is empty.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In Tezca's fist, snatched from the box while the tables were flying, the shard glows.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Thief. ...Guards!", "choices": [], "name": "Maxixcatl", "emotion": "angry", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Everyone, down! Back through the floor!", "choices": [], "emotion": "yelling"}),
      ]))

stage("4-12", "Shadow Panther", 29, 1.2, [[VB], [VF]], "",
      ("Shadow Panther", "depths", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The whole crew drops back down through the broken floor, Xico with them. In the storeroom, the chains of light pull tight. The black panther rises without a sound. The last order the old lord gave him still holds: nobody leaves.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "He's not looking at us. He's looking through us.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "He came for both of us. Let me have him.", "choices": [], "emotion": "angry", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He didn't choose it. The chain did. And now we have the stone.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He throws the shard to the Weaver.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Get close, and press it to his chain. We'll keep him busy.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "And if he's angry when he wakes up?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "I would be.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "hector", "text": "", "choices": [{"text": "Hold him off.", "reply": ""}, {"text": "Get me to his chain.", "reply": ""}]}),
      ]),
      ("Shadow Panther", "depths", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The chain snaps, but he keeps fighting, wild and terrified. He thinks everyone in the room was holding the leash. Then, at last, he stops. He blinks.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "vesper", "text": "...Tch. Don't look at me like that. I'm fine.", "choices": [], "enter": "fade", "at": "left", "name": "Shadow Panther"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "You're fading.", "choices": [], "emotion": "teary", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "vesper", "text": "Am I.", "choices": [], "name": "Shadow Panther"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "His eyes find Tochin.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "vesper", "text": "You're the one who waved.", "choices": [], "name": "Shadow Panther"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "...Hello.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks at his hands, going thin as smoke.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "vesper", "text": "Whoever put me in that... make them regret it.", "choices": [], "emotion": "serious", "name": "Shadow Panther"}),
          ("L", {"kind": "Say", "speaker": "vesper", "text": "Vesper. That's my name. ...Remember it.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "vesper", "text": "", "exit": "dark", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He is gone like a shadow at noon. Tochin waves at the empty air, just in case.", "choices": []}),
      ]))

stage("4-13", "Xico", 30, 1.2, [[XI]], "",
      ("Xico", "storehouse", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "They run back through the tunnel, all of them now, while Tlaxcatlan's guards search the city above. They climb out into the old granary, breathing hard. Starlight falls through the hole in the roof. Xico stops in the doorway, spear in hand, and doesn't let anyone past.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Before we go one step further. My lord isn't my lord any more.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then come with us.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Maybe. But I don't follow anyone I haven't fought.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A beat.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Fight me. If you win, I follow you. If I win...", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "If you win?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Then you get up a twelfth time.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Choice", "speaker": "xico", "text": "", "choices": [{"text": "Fight him, Tezca.", "reply": ""}, {"text": "All of us, together.", "reply": "All of you? Good. It'll make a better story."}]}),
      ]),
      ("Xico", "storehouse", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, Xico goes down on one knee, and laughs, out of breath.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Twelve.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He touches the empty place in his hair where his captain's feathers were.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "I left my feathers on his table. I'll need new ones.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You'll earn them.", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "My lord keeps his steel. He's lost his stone, his panther and his heir. He'll have to think about that. Slowly.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca holds out a hand. Xico takes it and pulls himself up.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Your father wants allies. Mine wanted an assassin. I'd rather be an ally. Somebody has to keep you getting up.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "And I still owe you a fight.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Best thing anyone's said to me all day.", "choices": [], "emotion": "happy"}),
      ]))

stage("4-14", "Mateo on the Bridge", 31, 1.25, [[KA]], "",
      ("Mateo on the Bridge", "great_bridge", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "They run through the maize until sunrise. The city's drums beat behind them, but Xico knows every row. Then the maize ends at a deep gorge, with one rope bridge across it. It's the fastest way north.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the middle of the bridge stands the tiger in red and gold, sword drawn.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He has been standing there all night. There is dew on his sleeves.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Stone.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You want the shard.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Yes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "That's Mateo, the mockingbird's sword. I watched him duel three of our captains at the gate. Three cuts. One each.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Then we don't duel him. We cross.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Choice", "speaker": "hector", "text": "", "choices": [{"text": "Cross together.", "reply": ""}, {"text": "Stay close to me.", "reply": ""}]}),
      ]),
      ("Mateo", "great_bridge", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, Mateo steps back along the swaying planks, breathing hard, sword low. He looks at Tezca. At the shard. At the Weaver, for a long moment.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "...Go.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Why?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo sheathes his sword and walks off the far end of the bridge without answering. Then, without turning round:", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Next time, no.", "choices": [], "emotion": "serious", "exit": "walk"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Does he only know one word at a time?", "choices": [], "emotion": "confused", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "I think he knows a lot of words. He just picks one.", "choices": [], "enter": "fade", "at": "centerright"}),
      ]))

stage("4-15", "Second Homecoming", 31, 1.0, [], "home",
      ("Second Homecoming", "council", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The council chamber. A second shard rests beside the first on Itzel's cushion. Together they glow brighter, humming against each other.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Two. The Sunstone grows stronger. I felt it wake a little more, the night you freed your panther.", "choices": [], "name": "Itzel", "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "His name was Vesper. I'm going to remember it.", "choices": [], "emotion": "determined", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "So will the Sunstone. One day it can call him again. Him and your warrior both.", "choices": [], "name": "Itzel"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Yaotl is staring at Xico.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "And this is Maxixcatl's heir. In our council chamber.", "choices": [], "name": "Yaotl", "emotion": "angry", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Maxixcatl's former favourite. Hello.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Xico of Tlaxcatlan. Your city has fought mine for forty years.", "choices": [], "name": "Huemac", "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Forty-one, great chief. And we've never lost.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Huemac laughs, once, short.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "No. You haven't. Why are you here?", "choices": [], "name": "Huemac", "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Because your son got up twelve times. And because my lord, who refused your tribute for forty years, now fills a stranger's baskets instead, and sends knives in the dark. Nobody sells steel out of friendship. Whoever wants Tlaxcatlan and Tonatitlan armed against each other, I'd like to know their name before I fight their war.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "The envoy at the feast, Neli, the mockingbird... she said her lord wants to meet me.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Huemac goes very still.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then he already knows your face.", "choices": [], "name": "Huemac", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "And Elden has been asking for you. He has found something in the palace archive, about the shard that went south.", "choices": [], "name": "Itzel"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Rest first. Both of you. Envoy. ...Captain.", "choices": [], "name": "Huemac", "emotion": "happy"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "palace_court", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Later, on the palace terrace, Xico and Bram arm-wrestle across a stone bench while Ollin hovers with a cloth. Neither of them wins. Both of them say they did.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the terrace wall, a weasel with a dark mask is eating a guava. Nobody saw him arrive. A cloth bundle lands in Tlachi's lap.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "Your lunch. Well, a lunch. I'm even now.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "That was three weeks ago.", "choices": [], "emotion": "confused", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "Interest takes time.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "This is the palace. There are guards on every stair. How did you get up here?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "Your guards look down. Nobody ever looks up. That's what I came to tell you.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He stops smiling.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "I know every rooftop in this city. Somebody else has been up there. He has nails in his boots, and he's been counting your guards. Three nights now.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody on the terrace is laughing any more.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Why bring this to us?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "Because it's my city too. People forget that when they see the mask.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "And why should we believe a thief?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Breno holds up a carved armband. Xico looks at his own bare arm.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "...When did you do that?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "While you were losing to the alligator.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He tosses it back.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "I can open what's shut, hear what's whispered, and be gone before anyone counts the spoons. Right now I do it for guavas. I'd like to do it for something better.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Bram laughs so hard he has to sit down.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Can you find the one with the nailed boots?", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "Alone? Maybe. With you? Yes.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "If anything goes missing...", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "Then you'll know exactly who to ask. That's more than most people can say.", "choices": [], "emotion": "happy"}),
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
        st = {"id": sid, "name": name, "chapter": 3, "level": level, "boss": boss,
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
    print("chapter 4 stages:", [s["id"] for s in new_stages])
    print("scenes added:", len(new_scenes), " enemies:", len(ENEMIES))


if __name__ == "__main__":
    main()
