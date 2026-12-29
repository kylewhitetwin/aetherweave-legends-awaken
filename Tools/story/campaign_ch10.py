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


stage("10-1", "One Day", 78, 1.0, [], "home",
      ("One Day", "bathhouse", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The next morning. There's one shard left to find, and nobody knows where Aldent is. But Balam gave them one day, so for one day, nobody is waiting for them anywhere.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn is asleep, with both eyes shut. Mapach is showing Kusi the city. That leaves five of them, and Mazātl marches them all to the temazcal.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's a low stone dome with a doorway you have to crawl through. They sit in a ring in cotton wraps, in the dark, with their knees touching. It smells of wet stone and herbs.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "My mother had a rule. One pour of water, one true thing. You say it out loud, and the steam takes it away. Tochin, you're the smallest. You start.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He pours. The hot stones roar.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "We had a blanket in our doorway. At home. I can't remember what colour it was.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He tries to say the next bit in a normal voice.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "I remember the hill, and the smoke. I've been trying all week. I think it was blue.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Then it was blue.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "You weren't there.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "No. But now I'll remember it too. If you forget, ask me. Blue.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He pours again.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "I put out two cups every morning. One's for my mother. I know she isn't coming. I just can't be the one who puts it away.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody tells him that he should. Somebody's shoulder leans against his in the dark, and stays there.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The third pour. It takes so long that they think Mateo has gone to sleep.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "My mother sweeps the steps. Every morning, before the bells. The day I left, she had just finished. I stepped over the clean part. I told her I'd be home for supper.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "When was that?", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Tochin was not born.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's very quiet.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "She'll have kept you some.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo makes a sound. It's short and rusty, and it takes them a moment to understand that it was a laugh.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "...Yes. She would.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The fourth pour. Tezca has his arms round his knees.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Everybody says, \"When you're chief\". When you're chief, you'll sit there. When you're chief, you'll know what to do. They say it as if it were a present.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He swallows.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "If I'm chief, it means that he's dead. So I don't want it. I don't ever want it. I've never told anybody that.", "choices": [], "emotion": "teary"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi doesn't say \"young lord\". He just puts his hand on the back of Tezca's neck, and leaves it there.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The last pour. There isn't much water left.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I don't think we can win.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He says it the way he'd report it at the gate.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I've counted. Ships. Steel. Dogs. We've got four hundred guards who learned last month where a sword breaks. I'll stand there anyway. I just don't know if it'll be enough. And I look at all of you, and I count again.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...Me neither.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Mateo? You know him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He has never lost.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The stones tick as they cool.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I ate at his table for years. It's a long table. Everybody at it is afraid. Nobody sits with their knees touching. If he were lost in the dark, a thousand men would look for him, because he'd have them whipped if they didn't.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "You counted ships. Count this too.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody says anything. But nobody moves his knees.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Tlachi? Is it true what you shouted on that mountain?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "...No.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "ALDENT HAS STUPID CLOTHES!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In a stone dome, it's extremely loud. They come out through the little doorway in a heap, pink and steaming and crying with laughter, and fall straight into the cold pool.", "choices": []}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "market", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody can be sad and that hungry at the same time. In the market, Tochin and Mazātl have found out that Mateo doesn't know what he likes to eat. They put something new in his hands every ten steps.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Well?", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "...The small one. With legs.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "The grasshopper? NOBODY says the grasshopper!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca isn't looking at the food. He's looking at everything else: the old woman shouting about peppers, two boys falling in the canal, the smoke going straight up from ten thousand kitchens.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He said that this was the heart. He'd counted the guards, and the roads, and the gold. He never said one word about anybody in it.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I want to remember it just like this. Today.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the greens stall, a girl of Tochin's age looks up. She's got a basket ready. It's bigger than usual.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "You didn't come last market day. I kept it for you. The cakes are new. I ate the old ones.", "choices": [], "name": "Girl with the Basket", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She smiles. It's the same smile as always. Tochin has seen it every market day for a year. He opens his mouth to say thank you, and then something happens to his ears.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Th. Thank. Basket.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He turns round, walks away with great dignity, and goes straight into a post.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "She's nice to EVERYBODY, I said!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Yes. You did say that.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "By the west gate there's a well. A girl is filling two big jars. Tlachi has been standing twenty steps away for some time, holding a stick. Behind the well, something with an orange feather is trying to look like a bush.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Good morning, shield-bearer.", "choices": [], "name": "The Girl from the West Gate", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Good m...", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He stops. Then he walks right up to her, and holds out the stick.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "When you stopped coming to play, I asked my father if you could. I asked everybody. I never asked you. I'm sorry. Did you want to stop?", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody has ever asked her that. It takes her a moment.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "No.", "choices": [], "name": "The Girl from the West Gate"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She takes the stick. She looks down the length of it. She spins it, once, so quickly that you can't see it, and it stops a hair away from his thumb. She knocks it on the stone of the well: tock. Tock-tock. Tock.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He knows that knock. It used to mean \"come out and play\".", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "It's a good one.", "choices": [], "name": "The Girl from the West Gate"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "I looked for a good one.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I can't play fight any more, Tlachi.", "choices": [], "name": "The Girl from the West Gate"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's the first time in years that she's said his name.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She looks at the stick a little longer. Then she bends down, and hangs one jar from each end of it. She gets her shoulder under the middle, and stands up. It balances perfectly. Not one drop spills.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "But look. It's stronger than it was. Now it can carry something.", "choices": [], "name": "The Girl from the West Gate"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She walks away with it across the square, very straight. At the corner she looks back at him, over the water, and smiles.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi stands there until long after she's gone.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The bush behind the well clears its throat.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Well? What did she say?", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "...She said my name.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Choice", "speaker": "hector", "text": "", "choices": [{"text": "I'm glad you asked her.", "reply": "So am I. It only took me nine years."}, {"text": "What about the bush?", "reply": "What bush? ...Oh. Yes. I saw him straight away. Don't tell him."}]}),
      ]))

stage("10-2", "The Whole Evening", 78, 1.0, [], "home",
      ("The Whole Evening", "ball_court", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Late afternoon, at the city's ball court. The rules are simple. The ball is solid rubber, and as heavy as a baby. You may only hit it with your hip. High on each wall is a stone ring, just wider than the ball. If you put it through the ring, you win on the spot. Nobody ever does.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "There are six of them, with the Weaver, so they draw straws for three pairs. Tezca and Tlachi draw the long one, so they'll wait in the final. The losers cook supper. The old tortoise who keeps the court climbs up on the wall to call the points. He's had nobody to shout at since the festival.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "MAZĀTL THE HEALER AND THE WEAVER! AGAINST TOCHIN THE BRAVE, AND... WHO'S THE STRIPY ONE?", "choices": [], "name": "Court Keeper", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Mateo.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The Weaver turns out to be quite good at it. But whenever somebody falls over, Mazātl stops the game to look at the knee.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "HE'S ON THE OTHER TEAM, HEALER!", "choices": [], "name": "Court Keeper"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "It's still a knee!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "So it's the final. Tezca and Tlachi against Tochin and Mateo. By now, half the market has come to watch. Up on the terrace, somebody is holding an empty basket.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They play until the sun is on the wall. Tezca falls down, and gets up, and falls down. Tlachi stands in front of the ring like a gate. Six to six. The next point wins.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo watches the ball come down. He's counted everything. He turns his hip, one cut, perfectly clean. It hits the wall just where he meant it to, and flies back toward the ring.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's going to miss, by the width of a hand.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then Tochin sees who is up on the terrace. He turns round to wave.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The ball hits him squarely on the bottom, goes straight up in the air, and drops through the ring.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody makes a sound.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...THROUGH THE RING! FIFTY YEARS, AND NOBODY EVER! AND HE DOES IT WITH HIS BOTTOM!", "choices": [], "name": "Court Keeper"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The whole court goes mad. Mateo picks Tochin up, and puts him on his shoulders. He doesn't seem to have thought about it first.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "I MEANT TO DO THAT!", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You did NOT!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "mazatl_garden_night", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mazātl lives at the end of a lane by the canal, in a small house full of drying herbs. There isn't room for six people. So they carry all the mats out, and lie down in the garden, between the marigolds.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca and Tlachi have cooked. Everybody has been very kind about it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "It's very... warm. The food. Well done.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "It's not that it's burned. It's that it's burned AND raw.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I'm a prince. I've never met an onion before.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It gets late. One by one, they stop talking. There are frogs in the canal. Somewhere in the city, a long way off, somebody is singing a child to sleep.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Was this the best day?", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody answers straight away. They're all really thinking about it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Yes.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Can we have another one?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "When it's over, we'll have one every week. I'll make it a law.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "I'd like that law.", "reply": "Good. It's your day too."}, {"text": "Every week?", "reply": "Twice a week. I'm the prince."}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mazātl gets up, and walks along the row in the dark, counting under his breath. He does it every night. Usually there are a lot of gaps.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "...Everybody. That's everybody.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He stands there a little longer than he needs to. Then he lies down, and pulls the end of Tochin's blanket over himself.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They sleep. For one whole night, nobody dreams about boots.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Or nearly the whole night. Long before dawn, the Weaver wakes up. Somebody is standing at the garden gate. He's been there for some time, watching them sleep. It's Kanek, turning his tally book over and over in his hands. He isn't smiling.", "choices": []}),
      ]))

stage("10-3", "Kanek's Confession", 78, 1.0, [], "home",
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

stage("10-4", "The Race Begins", 78, 1.4, [[W, W], [W, DH]], "road",
      ("The Race Begins", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Out over the causeway at midnight, at a run. Beasts on the shore road, driven out of the hills by the marching of something big.", "choices": []}),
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

stage("10-8", "The Pyramid Stair", 82, 1.55, [[IS, IS], [IS, IH, IS]], "",
      ("The Pyramid Stair", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The long stair, hundreds of steps straight up the side of a mountain made by hands. Soldiers above, the wind getting stronger, and at the top, the temple of the wind, and smoke.", "choices": []}),
      ]))

stage("10-9", "Boss: Durgan", 83, 1.6, [[DB]], "",
      ("Boss: Durgan", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The summit. The temple of the wind is round, open to the sky, and the wind tears at everything. Lord Aldent stands at its door in black and red, watching the plain below. Neli is at his shoulder. At his belt, on a silver chain, hangs Ehecatepec's shard, and a thread of light runs from it to the great boar standing between them and the crew. Durgan's sword is in his hands. His eyes are empty.", "choices": []}),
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

stage("10-10", "Boss: Aldent", 84, 1.65, [[IS, IS], [AL]], "",
      ("Boss: Aldent", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent draws a broad steel sword. He looks at the crew one by one, and stops at Mateo.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Mateo.", "choices": [], "name": "Aldent", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Lord.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent says something long and low in his own tongue. Neli doesn't translate it. She doesn't need to.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I know. Traitor. Debt. Paid.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Everyone! Now!", "choices": [], "emotion": "yelling", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Together!", "reply": "All of us together. He's only one bull!"}, {"text": "Guard the Weaver!", "reply": "Tlachi, Mateo, keep him off the Weaver!"}]}),
      ]))

stage("10-11", "Beaten", 84, 1.0, [], "",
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

stage("10-12", "The Long Road Home", 85, 1.55, [[W, NM], [W, W, NM]], "road",
      ("The Long Road Home", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "West, back over the high road, as fast as wounded legs will go. Beasts on the road, and nobody in the mood for them.", "choices": []}),
      ]))

stage("10-13", "Aldent's Army", 85, 1.6, [[IS, IH], [IS, IS, IH]], "road",
      ("Aldent's Army", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Below the pass, the road is full: Aldent's army, marching west toward the lake. Iron, banners, war-hounds, and long carts loaded with cut timber. The crew has to fight its way past the scouts to get ahead of it.", "choices": []}),
      ]))

stage("10-14", "The Lake in Sight", 86, 1.0, [], "road",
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
