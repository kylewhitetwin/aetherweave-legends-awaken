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
      ("Atlaco's Legend", "council", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Morning in Chalchapan. The harbour rings with hammers. Bram left at first light. In the throne room, old Atlaco has the crew sit on the blue tiles, like children at a story.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "My grandmother told me this, and her grandmother told her. Down the coast, the land turns to water, and the water turns to trees. In there lies a city older than any other. Stone heads as tall as houses. A people so old that nobody remembers their name.", "choices": [], "name": "Atlaco", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "And it sank.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Into the mud.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Wonderful.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "", "text": "They say it took a piece of the sun down with it.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "A shard!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Maybe. Maybe just a story.", "choices": [], "name": "Atlaco"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "The mangroves. Nobody goes in there. Or rather, nobody comes out. ...I know a way in. Two days down the coast.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Of course you do.", "choices": [], "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then we go now, before Neli's lord hears the same story.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Choice", "speaker": "", "text": "", "choices": [{"text": "We'll find it.", "reply": "I believe you will. That's what worries me."}, {"text": "Is it dangerous?", "reply": "Everything old is dangerous. That's how it got old."}], "name": "Atlaco"}),
      ]))

stage("7-2", "Into the Mangroves", 50, 1.2, [[RJ, G], [RJ, G, RW]], "road",
      ("Into the Mangroves", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Two days later. The shore has dissolved into grey roots like fingers, and water the colour of cacao. Somewhere in the middle of it, if Atlaco's grandmother was right, is a sunken city.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "This is as far as she goes. I'll wait at the river mouth. From here, you wade.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's waist-deep for most of them. It's chest-deep for Pizo, who says nothing at all, very loudly.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Pizo? Are you all right?", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "I'm counting.", "choices": [], "emotion": "frightened", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "An hour in, the birds stop.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Something just went past my leg.", "choices": [], "emotion": "frightened", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "It's a root.", "choices": [], "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Roots don't go past.", "choices": [], "emotion": "frightened"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Behind them, a grey fin cuts the water, as tall as a child. It sinks without a sound.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "That's not a fish. I know every smell in the sea. That's what the fish are afraid of.", "choices": [], "emotion": "frightened"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Stay close together. Nobody splash.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then, on both sides, the roots begin to move.", "choices": []}),
      ]),
      ("Into the Mangroves", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The beasts are gone. But they didn't run from the crew. Something pulled the last one under, and it never came up.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The fin goes round them in a circle. Once. Twice. Closer. Pizo climbs up onto Xico's shoulders, shaking, and Xico lets him.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It stops. The water goes flat. Then a shark rises out of it, an arm's length from Tezca: grey, scarred, and full of teeth. Nobody breathes.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "finn", "text": "I've been behind you since the river mouth. If I wanted to eat you, you'd be eaten.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Is that supposed to help?", "choices": [], "emotion": "frightened", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The shark thinks about it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "finn", "text": "...I'm out of practice. At talking.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Who are you?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "finn", "text": "Xook Chak, from the reef coast. I had a crew. We took what we wanted from fishing villages. One night I looked at what I was carrying, and who I'd taken it from. So I swam. This is as far as I got.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "And now?", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "finn", "text": "Now there are worse things in this swamp than me. I know where they sleep. Let me go in front.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "finn", "text": "", "choices": [{"text": "Why should we trust you?", "reply": "You shouldn't. Watch me. That's what I'd do."}, {"text": "Go in front, then.", "reply": "Stay close. Step where I swim."}]}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "I'm watching him.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Can you do it from the ground?", "choices": [], "enter": "fade", "at": "center"}),
      ]))

stage("7-3", "The Stone Heads", 52, 1.2, [[RJ, DM], [RW, DM, RJ]], "",
      ("The Stone Heads", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xook swims in front, and the crew wades behind. By noon there's cut stone under their feet, just below the water. Somebody built a road here, a very long time ago.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then the trees open. In a clearing of black water stand giant heads of dark stone, taller than houses, sunk to the chin in the mud. Their blank eyes stare over the water.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Who were they?", "choices": [], "emotion": "awe", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Somebody who wanted to be remembered.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca wades to the nearest one. On its stone helmet, worn almost smooth, is a jaguar's face. He knows it. It's on his father's banner.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...That's ours. That's my family's jaguar.", "choices": [], "emotion": "awe", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Your family had time to carve mountains?", "choices": [], "emotion": "confused", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "My family has never been here. Nobody's been here.", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Behind them, the water stirs. Something with too many legs climbs onto a stone chin.", "choices": []}),
      ]),
      ("The Stone Heads", "jungle_river", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The last beast goes under, and takes Pizo with it. There isn't even time to shout. A grey fin goes past like a thrown spear.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then Xook comes up with Pizo under one arm, like a parcel, and sets him down on a stone chin, very gently.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "...You've got a lot of teeth.", "choices": [], "emotion": "frightened", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xook shuts his mouth at once, and talks without opening it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "finn", "text": "Shorry. People don't like them.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Show me.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xook opens his mouth, slowly. Pizo leans in, and sniffs.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "You've eaten nothing but mud for days.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Pizo digs in his net bag. At the very bottom is one last dried fish. He looks at it for a long time. Then he holds it out.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Everybody who knows Pizo stops talking.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xook takes it in both hands, as if it were made of gold.", "choices": []}),
      ]))

stage("7-4", "The Guardians Wake", 53, 1.2, [[ST, ST], [ST, SG]], "",
      ("The Guardians Wake", "depths", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Evening. Past the heads lie courtyards of fallen stone, choked with roots. Every pillar carries Tezca's jaguar. As the light goes, pale flowers open between the stones, one by one, and begin to glow.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Oh, they're beautiful.", "choices": [], "emotion": "awe", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He bends down to pick one.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "Off. My. Plants.", "choices": [], "emotion": "angry", "enter": "drop", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Two enormous eyes are looking at them from a branch. They're upside down.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "...Lanu?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "I came six days through a swamp to get away from people. And here you are. Standing on them.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The ground hums, the way the Sunstone hums.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "Now look what you've done. They were asleep.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "All round the courtyard, stone figures in jaguar helmets turn their heads.", "choices": []}),
      ]),
      ("The Guardians Wake", "depths", [
          ("L", {"kind": "Say", "speaker": "lanu", "text": "Nine nights I've been here. They never looked at me once. They woke up for him.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He points at Tezca.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "They know me?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "There's a hall under the hill, with paintings. There's a jaguar in them with your nose. ...It's dark down there. You'll walk into things. You'll step on things.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He drops out of the tree with a long, unhappy sigh.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "I'll show you.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "lanu", "text": "", "choices": [{"text": "Thank you, Lanu.", "reply": "Don't."}, {"text": "Why are you helping us?", "reply": "So you'll leave sooner."}]}),
      ]))

stage("7-5", "The Mural Hall", 53, 1.0, [], "",
      ("The Mural Hall", "sanctum", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "A long hall under the hill. Lanu walks ahead without a torch, and doesn't bump into anything. The walls are painted from floor to roof, still bright after more years than anyone can count. Tzayul copies each one onto bark paper as fast as he can.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The first wall: people in jaguar helmets, building a great round stone, carved with rings. Figures step out of it, made of light.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "They built it. These people built the Sunstone.", "choices": [], "emotion": "awe", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The next wall: the Sunstone's heroes raise cities, drive back monsters, and stand between the people and the storm.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "It was meant to help.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The next: more heroes. Then rows and rows of them, in chains, kneeling before rulers with hungry faces.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "And then it wasn't.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The next: cities burning, hero against hero, and the Sunstone glowing red. A handful of priests in jaguar helmets smash it with stone hammers. Eight pieces fly from it. One stays here, in the chest of a stone guardian. One goes south across the sea, to mountains that touch the clouds.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Eight. Itzel said eight.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Picture", "label": "cg_14_last_mural"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The last wall: one priest, alone, carries the heart of the Sunstone north, toward a lake. In his hand is a jade sword.", "choices": []}),
          ("L", {"kind": "Picture"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "That sword. It looks like my father's. It's jade. It's the same green, like deep water.", "choices": [], "emotion": "awe"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Then your family were the last priests. The ones who broke it.", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "They broke it so nobody could ever do this again. And then I woke it.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks at the painted heroes in their chains. Then, slowly, he looks at the Weaver.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I pulled you out of your home. I never asked. How am I any different from them?", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "You never put a chain on me.", "reply": "...No. And I never will."}, {"text": "I chose to stay.", "reply": "...I know. I think that's the difference."}]}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "The man with the ships is painting this wall all over again. Chains on every hero he can find.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then we don't let him finish it.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tzayul holds up the last copy, the ink still wet.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "I got all of it. Your father has to see this.", "choices": [], "emotion": "serious"}),
      ]))

stage("7-6", "The Sealed Door", 55, 1.25, [[ST, HG], [ST, HG, SG]], "",
      ("The Sealed Door", "black_sanctuary", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "A stair goes down from the last painting, into the dark. Lanu goes first.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "Step. Step. Big step. Don't touch the wall.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Why not?", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "It's asleep.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the bottom stands a round door of solid jade, taller than Xico with Pizo on his shoulders. No handle. In the middle is a carved jaguar's face.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xico puts his shoulder to it and shoves. Nothing happens. Pizo sniffs along the edge.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Hot stone after rain. It's right behind this.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca lays his hand on the jaguar's face. The jade is warm. It hums under his palm, and the door rolls aside.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "It knew you.", "choices": [], "emotion": "awe", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "It knew my family. I think it's been waiting for one of us.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Beyond it, in the dark, a great many stone eyes open at once.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "...It was nicer when it was just flowers.", "choices": [], "emotion": "sad"}),
      ]),
      ("The Sealed Door", "black_sanctuary", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The last guardian falls across the stair, and the torch goes out. It's completely dark. Everybody shouts at once.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "Stop. Shouting.", "choices": [], "emotion": "angry", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Silence.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "This is my tail. Hold on to it. Everybody hold on to the one in front. ...Not so tight.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He leads them through the dark, one behind the other, round holes they never see.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "Lanu? Aren't you scared, living in the dark all by yourself?", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "The dark's never the trouble. It's quiet, the dark.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A few more steps.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "...It was very quiet. These nine nights.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Far ahead, there's a green light. Nobody needs to hold his tail any more. Tzayul forgets to let go. Lanu doesn't mention it.", "choices": []}),
      ]))

stage("7-7", "Boss: the Jadeheart Golem", 55, 1.3, [[HG, HG], [JG]], "",
      ("Boss: the Jadeheart Golem", "black_sanctuary", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The heart of the ruins: a round chamber, open to the sky through a shaft in the hill. In the middle stands a figure of green stone, twice as tall as the door, with fists like boulders. A shard glows in its chest, like a heart.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "It isn't a hero. There's no chain. It's just stone that never got told to stop.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "The shard keeps it moving. If we get it out, everything here can rest.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The golem's head turns. The hum fills the room.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "xico", "text": "", "choices": [{"text": "Go for the chest!", "reply": "Finally, something I can hit."}, {"text": "Watch its fists!", "reply": "I'm watching everything."}]}),
      ]),
      ("The Jadeheart Golem", "black_sanctuary", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Xico's spear finds the crack in its chest. Tezca reaches in, and pulls the shard free. The golem stops in the middle of a step, one fist raised.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "All through the ruins, the hum dies away. Far above, through the shaft in the hill, a bird starts to sing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tzayul", "text": "It's so quiet.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "It was guarding this. All that time, for nobody.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Not for nobody. For us. We just took a very long time to come back.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He puts his hand on the great stone fist for a moment.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Thank you. You can stop now.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He wraps the shard in cloth, beside the one from the reef.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We take these home. And then we go south, to the mountains in the last painting.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "More water?", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Less water. More mountains.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "Better.", "choices": [], "emotion": "happy"}),
      ]))

stage("7-8", "Boss: Mateo again", 57, 1.3, [[KA]], "",
      ("Boss: Mateo again", "fishers_dock", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The mouth of the mangroves, at dusk. Kanek's boat waits on open water. Between it and the crew, on a spit of white sand, stands a tiger in black-and-steel armour, sword drawn.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "He's been standing there since noon! He didn't touch the boat! He just waited! It's very unsettling!", "choices": [], "emotion": "frightened", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Stone.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "On the bridge you let us go. You said next time you wouldn't.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Yes.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "Then we do this properly.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Together, everyone.", "reply": "Together."}, {"text": "Tezca, stay back.", "reply": "Not a chance."}]}),
      ]),
      ("Mateo", "fishers_dock", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo goes down on one knee in the sand, breathing hard. In the fight, Tzayul's satchel has spilled. Bark-paper copies of the paintings lie all round the tiger's boots. He picks one up.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Heroes in chains, kneeling in rows. He looks at it for a long time. Then he picks up another: the broken Sunstone, and one piece flying south, to mountains in the clouds.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Now you know where we're going. You'll tell your lord.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo holds the papers out to Tzayul, carefully, by the edges.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He will ask if I fought you. I did.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He stands, and sheathes his sword.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He won't ask what I read.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He walks away along the beach without turning round.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pizo", "text": "He knows a lot more words than one.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "He's starting to use them.", "choices": [], "enter": "fade", "at": "centerright"}),
      ]))

stage("7-9", "Third Homecoming", 58, 1.0, [], "home",
      ("Third Homecoming", "steps", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tonatitlan, days later. The crew comes up the palace steps straight off Kanek's boat, salt still on them. Bram is waiting at the top, and Tlachi beside him, dusty from the training yard.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "The Pit loved the fountain.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "xico", "text": "I'm not talking to you.", "choices": [], "emotion": "angry", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "You're late. The guards can almost fight steel now.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "council", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca doesn't stop to change. He walks into the council chamber, where his father sits with Itzel and Yaotl, and sets two shards on Itzel's cushion beside the three already there.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Five.", "choices": [], "name": "Itzel", "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "My son. You've been gone...", "choices": [], "name": "Balam", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Father. Before anything else, before the ruins, I need to speak to the council. About Chalchapan.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A pause. Balam lifts a hand: speak.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Chalchapan has paid us tribute for sixty years. Lord Atlaco gave us his stone for nothing. He asked one thing back: an end to the tribute.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Tribute pays for spears, prince. The foreign lord is still out there, and we will need every spear we can buy.", "choices": [], "name": "Yaotl", "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "And tribute is not only salt. It is an offering. The gods keep the sun rising because the people keep giving.", "choices": [], "name": "Itzel"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca doesn't argue with Itzel. He tells them what he saw.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I saw children on the docks so thin you could count their ribs. Fishing boats taxed until they rot at their moorings. Nets mended with thread, because the rope comes here. And I saw those same people bleeding beside me on the reef, for our stone.", "choices": [], "emotion": "teary"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Did you promise this in my name?", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "No. In mine.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The chamber goes very quiet. Balam looks at his son for a long moment, and something old passes behind his eyes: a promise made to Tlaxcatlan in his name when he was a boy chief, by the regents who ruled for him, and broken by them too, and the forty years of war that followed.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...Chalchapan's tribute ends. From today.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Great Chief!", "choices": [], "name": "Yaotl", "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "", "text": "With a price. If the treasury runs short, my son answers for it. Not Atlaco. Not his fishers. My son.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I'll answer for it.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Yaotl bows and says nothing. But his talons dig into the floor, deep enough to mark the stone.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "You did the right thing, Tezca.", "reply": "I hope so."}, {"text": "That was brave.", "reply": "That was terrifying."}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "As the council breaks up, Kanek leans against a pillar.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "I'll carry the news to Atlaco myself. For a small fee.", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Later, the council leaves. Only father and son are left in the chamber.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "marrek", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "fade", "choices": [], "name": "Yaotl"}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "fade", "choices": [], "name": "Itzel"}),
          ("L", {"kind": "Say", "speaker": "", "text": "You've grown.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Father, the ruins. There's something you have to see.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He unrolls Tzayul's copies across the floor: the Sunstone, the heroes, the chains, the burning, the eight pieces, and last of all a jaguar priest carrying the heart north, with a jade sword in his hand. Balam looks at the drawing, then at the sword across his own knees.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "This came from my father, and his, and his. Nobody ever told me where it began.", "choices": [], "name": "Balam", "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "It began there. And the law, never wake the Sunstone. You always told me it was the law. You never told me why.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Because nobody ever told me.", "choices": [], "name": "Balam", "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "This is why. Not because the Sunstone is evil. Because of what we become when we use it. They called heroes to help them, and then they couldn't stop. They chained them. And it tore them apart.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam is quiet for a long time. For the first time, the son is teaching the father.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...And you woke it.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I know.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "", "text": "You woke it, and you've carried it across half the world, and you are still carrying it.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "His eye stops on one last drawing: a single piece carried across the sea, to mountains in the clouds.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "And this one?", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "That's where we go next.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks at the five shards on the cushion, and his pride turns, slowly, into something closer to fear.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Go to bed, Tezca.", "choices": [], "name": "Balam", "emotion": "sad"}),
      ]))

stage("7-10", "By the Door", 58, 1.0, [], "home",
      ("By the Door", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "That night. In the dark corridor outside Tezca's room, Balam sits on the floor in his armour, the jade sword across his knees, the way he did when Tezca was small and sick. He talks quietly, to nobody.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "You used to fit in the crook of one arm. Now you argue with my council, and win.", "choices": [], "name": "Balam", "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Your mother would have laughed at me. An old jaguar on a cold floor.", "choices": [], "name": "Balam", "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "", "text": "She gave everything so you could be here. I will not let that stone take what she paid for.", "choices": [], "name": "Balam", "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the other side of the door, Tezca lies awake and listens to every word.", "choices": []}),
          ("L", {"kind": "Picture", "label": "cg_04_blanket"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At dawn he opens the door. His father is asleep against the wall in his armour, the sword still across his knees. Tezca fetches the blanket from his bed and lays it over him, and goes quietly down to breakfast. Neither of them ever speaks of it.", "choices": []}),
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
