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
      ("Kanek's Confession", "mazatl_garden_night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The hour before dawn. The Weaver wakes Tezca. They step over the others, and go down to the gate between the marigolds.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "I was going to go away again. I've done that three times tonight.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What's wrong?", "choices": [], "emotion": "confused", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "You owe me a favour, little prince. I'm using it now.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Now? What is it? A boat?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "I'm using my favour. Hear me to the end.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kanek has never wasted anything in his life. Tezca sits down on the garden wall.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Before I ever met you, a grey mockingbird came to my boat, with a sack of cacao beans and gold dust. She bought my charts. Every reef, every channel, every safe harbour, from the islands to the coast below Ehecatepec. The best charts there are. I drew them myself.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody says anything. Behind Tezca, Tlachi has sat up on his mat. He's been a guard for too long to sleep through a voice at a gate.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "That's how the ships came so fast.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "That's how. Without them, ships that size break their backs on the first reef. I sold him the whole coast, for one sack.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Did you know what they were?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "I knew that they paid too much. I know what that means. I've always known. I just didn't ask.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca is thinking about a little wooden boat, bumping against a black post.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Why are you telling me now?", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "I write everything down. Every debt. The day I met you, I stopped, because I couldn't put you in the book.", "choices": [], "emotion": "teary"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He has to stop for a moment.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "And because tonight, in the harbour, a fisherman told me where the white sails are now. They're lying off Ehecatepec. I drew them the way there.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Is that the end?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "That's the end.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kanek waits. He's bargained with everybody on the coast, and he has no idea what this is going to cost.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I'm so angry with you.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "Yes.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Don't go anywhere.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "...What?", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I'm angry. I'm not finished with you. Those are different things. Don't go anywhere.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Running feet, in the lane. A small grey mouse comes round the corner so fast that he hits the gate.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Prince Tezca! The Great Chief wants you! Ehecatepec has opened its gates! To the lord of the ships!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Behind them in the garden, Mateo shuts his eyes.", "choices": []}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "council_eve", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The council chamber, by torchlight. Ehecatepec is three days' walk to the east, on the far side of the two snow mountains. It's the holy city of the wind, built round the greatest pyramid anybody has ever made.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "The priests let him in as a guest! With a feast, in the great plaza! That was four days ago. One trader got out over the wall. Nobody has come out since.", "choices": [], "emotion": "frightened", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Ehecatepec has never opened its gates to anyone. Not even to us.", "choices": [], "name": "Balam", "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He told me. In the tent. \"I have priests to visit in the north.\" He told me, and I didn't know what it meant.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Why priests? They have no army. They have no gold. They have a temple full of wind.", "choices": [], "name": "Itzel", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He doesn't visit people. He visits stones.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca is counting on his fingers.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Ek'chan. Chalchapan. The mountains. The river. Everywhere he's gone, there was a shard. And there's one that we've never found.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "...The wind priests let nobody up to their temple. Nobody. I asked them why once. They said that the wind doesn't like visitors.", "choices": [], "name": "Itzel"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What would you hide, if you never let anybody look?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody answers. Nobody knows. But they've all had the same thought.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Who will be with him, if you're right?", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Durgan. The boar. He is always at my lord's side.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Then you'll take Bram. He's the only man I know who was hit by that boar, and asked him to do it again. Somebody wake him. Stand well back.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam looks at Kusi.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "You've only just arrived, runner. This isn't your road.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "I carried his letters, Great Chief. A whole moon, up and down the mountain. I didn't know. By the time I got to the bridge, there were nine thousand people standing on it.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "For once, he isn't smiling.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "I'd like to get somewhere before he does. Just one time. And I'm the fastest you've got.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "...Then run in front.", "choices": [], "name": "Balam"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "If we leave now, we might not be too late.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam looks at his son for a long time. One day. He'd given him one day.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "...Go. All of you.", "choices": [], "name": "Balam", "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Itzel holds out her hands for the satchel. The two new shards are glowing through the cloth.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Leave those with me, prince.", "choices": [], "name": "Itzel"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Somebody's been counting our guards, Itzel. I don't want all seven in one room. Two of them stay with me.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's a good reason. That's the worst thing about it, later.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Balam turns to Kanek, who has come in last, and is standing by a pillar with his ears down.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "And this one?", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "He told us the truth.", "reply": "He told me the truth, Father. Nobody made him."}, {"text": "Keep him here.", "reply": "Keep him here, Father. I'm not finished being angry with him."}]}),
          ("L", {"kind": "Say", "speaker": "", "text": "He stays in the palace, under guard. When you come home, we'll talk about charts.", "choices": [], "name": "Balam", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "marrek", "text": "...That's fair. That's more than fair.", "choices": [], "emotion": "sad", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the top of the steps, Balam takes his son by the shoulder.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "You're always late. Be late again, if you have to. But come home.", "choices": [], "name": "Balam", "emotion": "sad"}),
      ]))

stage("10-4", "The Race East", 78, 1.4, [[W, W], [W, DH]], "road",
      ("The Race East", "night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "They run. The long causeway goes east across the lake, and behind them the city is still asleep. It's three days to Ehecatepec, or two and a half if nobody sits down. Kusi sets the pace.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "The runner said \"boar\". I had one boot on before he'd finished.", "choices": [], "emotion": "determined", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Don't look at how far it is! Look at the next stone!", "choices": [], "emotion": "happy", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Which one?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "That one!", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "I hate that one.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the shore road, Reyn throws up one paw. There are eyes in the dark, a lot of them, coming fast. Wolves, and boars, and things from the high woods that never come down to the lake.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "They're not hunting. They're running away.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "From what?", "choices": [], "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "From where we're going.", "choices": [], "emotion": "serious"}),
      ]),
      ("The Pass", "high_road", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The third morning. The pass between the two snow mountains. The air is so cold and so thin that it hurts to breathe it. Bram stopped complaining yesterday. That's how tired they are.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Isn't it LOVELY? Proper air!", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody else is able to answer him.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then they come over the top. Below them is a wide green plain, and in the middle of it there's a mountain with corners. It takes Tezca a moment to understand that somebody built it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...It's bigger than ours.", "choices": [], "emotion": "awe", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Beside it, a thin line of smoke is going up from the city.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Cooking fires?", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo looks at it for a long time. He was a soldier for many years, and he knows what a city's breakfast looks like.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "No.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "After that, Kusi doesn't need to set the pace.", "choices": []}),
      ]))

stage("10-5", "Too Late", 80, 1.0, [], "",
      ("Too Late", "market_eve", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Evening. The gates of Ehecatepec are standing open, and nobody is guarding them.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's the city of the wind. Every house has a little clay whistle on its roof, so that the wind can sing when it goes by. They're all still singing. It's the only sound there is.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In every doorway, the curtain is tied back. There's supper on the mats, days old. In one house, there's a board game on the floor, with the beans still on it. Somebody was winning. In another, there's a ball of maize dough with one small handprint in it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "Hello?", "choices": [], "emotion": "frightened", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It comes back to him off the walls. Four days ago, he was saying hello to a whole market.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn has crouched down in the middle of the street. He runs one finger along the stones, and looks at it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "This has been swept. Today.", "choices": [], "emotion": "confused", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Who'd sweep an empty city?", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Reyn doesn't know. But he stops putting his feet down so hard.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The closer they come to the great plaza, the quieter it gets. Even the whistles stop. Then the street ends.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Flower garlands, trodden into the stones. An overturned drum. A long feast table, on its side, and a whole roast turkey that nobody ever cut. There's still copal burning in one bowl, sweet and thin. And sandals. There are hundreds and hundreds of sandals, in every size.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Where is everyone?", "choices": [], "emotion": "frightened", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody answers him. Kusi sits down on the steps, very suddenly, as if his legs had stopped.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "I have seen this before. Across the sea. A city that opened its gates.", "choices": [], "emotion": "sad", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "And?", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "And then this. I was standing guard outside. I heard the music stop. I didn't go in to look.", "choices": [], "emotion": "grieving"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca has picked up a sandal. It's very small. He looks round for the other one. He goes on looking for quite a long time.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Young lord.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "There has to be another one.", "choices": [], "emotion": "grieving"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Bram has gone ahead, alone, to the middle of the plaza. He picks something up from the stones: a scabbard, long enough for a sword that's taller than Tochin. The strap has snapped.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "This is the boar's. He never takes it off.", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then they hear it. It's very low, and it's coming from the far side of the plaza. It isn't a drum, and it isn't a flute. None of them has ever heard anything like it.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A black hare in torn black and red is sitting on the temple steps, playing on something made of bone. One of his long ears is turned toward them. The other one is turned toward the plaza, as if somebody there were still talking. In front of him, the sandals have been put in rows. They're in pairs.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "noct", "text": "You'll be looking for this.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He's holding out one very small sandal.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca walks over, and puts the other one down next to it. He does it very carefully.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "noct", "text": "Thank you. Noct. I play for the dead. They were here first, so if you don't mind, I'll finish.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He finishes. Nobody moves until he does.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Did you see what happened?", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "noct", "text": "No. I come after. I always come after. I was up in the hills, and I heard a whole city go quiet at once. People think that quiet is nothing. It isn't.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "noct", "text": "I don't know their names. So I'm giving them a note each. I've been here for days. I'm about halfway.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "What are you playing them?", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "noct", "text": "That one was a baker. I think. He had flour in the straps. So it's a warm one. It goes up at the end.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He plays three notes. Somehow, it does sound like bread.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "noct", "text": "This one danced. Look at the heels.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Bram doesn't say anything. He sits down on the step beside him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Is anybody left alive?", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "noct", "text": "Listen.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He lays his hand flat on the strings. They listen. There's the wind. There's a loose curtain. And then, a long way off to the east, there's one tiny cough, with a hand over it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "noct", "text": "The storehouses. They're trying very hard not to be heard. I didn't go in. I'm told that I don't have a comforting face.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "noct", "text": "", "choices": [{"text": "Come and play for the living.", "reply": "...They're a much harder audience."}, {"text": "You can finish it after.", "reply": "After. Yes. There's usually an after. That's when I'm busy."}]}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He gets up, and looks back at the rows.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "noct", "text": "Excuse me. I won't be long.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He isn't talking to the crew.", "choices": []}),
      ]))

stage("10-6", "The Survivors", 80, 1.5, [[IS, IS], [IS, IS, HD]], "",
      ("The Survivors", "depths", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Night. Behind the temple there's a row of storehouses. Noct stops at the third one, and points at it with one ear.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Inside, it smells of maize and too many people. There are a few dozen of them, sitting in the dark among the sacks: temple servants, market sellers, children. An old grey fox stands up in front of them, holding a broom like a spear.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "If you're his, take what you want and go. There's nothing left to burn.", "choices": [], "name": "Coyolli", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We're not his. I'm Tezca, from Tonatitlan. We came to help.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She lowers the broom.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Tonatitlan. You came. ...You came late.", "choices": [], "name": "Coyolli"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He hasn't got an answer to that.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "You swept the street.", "choices": [], "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "I've swept that street every morning for forty years. I go out before it's light. I didn't know what else to do.", "choices": [], "name": "Coyolli"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A very small armadillo with a cough is looking up at Noct.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Are you Death?", "choices": [], "name": "Small Child", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "noct", "text": "No. I only do the music.", "choices": [], "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The child thinks about this, and moves over so that he can sit down. He plays so softly that you have to lean in to hear it. After a while, the coughing stops.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What happened here?", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The priests opened the gates. He came on foot, a great bull from over the sea. He bowed to them, and he called them fathers. And he asked for the stone in the temple. We never knew that there was a stone. He knew.", "choices": [], "name": "Coyolli"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "So they'd guessed right. Nobody is pleased about it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "They said, what's one stone, for peace? So they gave it to him. And a feast. Then his grey bird, the one who speaks for him, said that she'd heard whispers. An ambush. She was shaking when she said it. I don't know if it was true. I don't think she knew.", "choices": [], "name": "Coyolli"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "It didn't matter if it was true.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "", "text": "He called for his soldiers. And his boar, the big one, who'd been carrying the children round on his shoulders all night, threw his sword down on the stones. And he said no. \"They fed us,\" he said. Everybody heard him.", "choices": [], "name": "Coyolli"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Bram goes very still.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The bull wasn't even angry. He held up our stone. A light went out of it, into the boar's chest, and his eyes went empty. And he picked up his sword again.", "choices": [], "name": "Coyolli"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She looks at her broom. She doesn't tell them the rest.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Where is he?", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "On top of the pyramid, with the bull. All these days. He doesn't eat. He doesn't sit down.", "choices": [], "name": "Coyolli"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "They're waiting.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What for?", "choices": [], "emotion": "confused"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "For you. For what you carry. One trader got out over the wall, and ran to tell you. Nobody gets over a wall that my lord is watching.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca's hand goes to the satchel. It's very quiet.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then something scratches at the door-mat. It lifts a crack, and a fox slides in sideways. He has no coin, no cloak, and only one boot.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "Little shield-bearer! Oh, thank goodness. I mean... what a surprise.", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Hildergrant?!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "He's with us. He's been keeping them busy.", "choices": [], "name": "Coyolli"}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "Cards. With the soldiers, down by the gate. Every night. As long as I'm losing, nobody gets up from the game. And as long as nobody gets up, nobody looks in the storehouses.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks down at his foot.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "I've lost my coin, my cart, my cloak, and a boot. It's MUCH harder than winning. ...And I've just run out of things to lose. So they're coming to look.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Iron boots, in the courtyard.", "choices": []}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Hold the doorway!", "reply": "Nobody gets through it!"}, {"text": "Don't let the children hear.", "reply": "Noct, keep playing. Whatever happens."}]}),
      ]),
      ("The Survivors", "temple_court", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The courtyard is quiet. Inside, Noct is still playing. The children have slept through all of it.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Hildergrant has picked up a sword from the stones. There's a small mark near the handle. He turns it to the torchlight, and he goes on looking at it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "What is it?", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "It's mine. That's my mark. I sold him forty of these in the spring. He paid in advance. I thought, what a lovely customer.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nobody says anything.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "\"I sell to anyone who pays.\" I say it so well. It always gets a laugh.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Through the doorway he can see Coyolli. She's begun to sweep the storehouse floor.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "I'd like to buy them back. All forty. I don't suppose anybody can tell me what they cost.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi bends down, and pulls something out of a soldier's pack. It's a very good boot. He holds it out.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "You lost on purpose, every night. Put this on. We're not finished.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "depths", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They sit down in a ring on the storehouse floor. There are forty-three people in here, and one gate.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "It's a trap. We take these people, and we run.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He will see you. From up there, he sees every road.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...Then he has to be looking at something else.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He takes the satchel off his shoulder, and puts it on again, on the outside of his cloak, where anybody could see it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He's waiting for me. So I'll go up. The front way, slowly, with torches. And while he's looking at me, he isn't looking at you.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "At US, young lord. I'm coming.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "I was going anyway.", "choices": [], "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Kusi has already taken the long cord off his belt. He's tying a knot in it for every person in the room.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kusi", "text": "One knot each. Hold on to it, and don't let go. We're going to get there before he does.", "choices": [], "emotion": "determined", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He puts the small armadillo on his back. In the doorway, the old fox stops in front of Bram.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The boar said no. Remember that, when you meet him.", "choices": [], "name": "Coyolli", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "I will.", "choices": [], "emotion": "determined"}),
      ]))

stage("10-7", "The Great Plaza", 81, 1.5, [[IS, IS, IS], [IS, IS, IH]], "",
      ("The Great Plaza", "market_eve", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Just before dawn. They walk across the great plaza with torches in their hands, as slowly as they can bear to. Somewhere behind them, forty-three people are holding on to a cord.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They step between the rows of sandals. Nobody has to be told.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the far side, Aldent's soldiers are drawn up in front of the pyramid. One of them walks forward to meet the prince. He comes straight across the rows. A pair of small sandals goes skidding over the stones.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Noct stops playing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "noct", "text": "Pick those up.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The soldier laughs.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "noct", "text": "I'm not going to ask twice. I have such a lot to do.", "choices": [], "emotion": "angry"}),
      ]),
      ("The Great Plaza", "market_eve", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Noct walks back across the plaza until he finds them. He puts them where they were, side by side. Tezca gets down on his knees, and straightens the ones next to them.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "How many have you still got to do?", "choices": [], "emotion": "sad", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "noct", "text": "That depends on you, I think. I'd like it to stop at these.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Above them, the pyramid goes up and up into the dark. Right at the top, there's one light.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "He's seen us.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Good.", "choices": [], "emotion": "determined"}),
      ]))

stage("10-8", "The Pyramid Stair", 82, 1.55, [[IS, IS], [IS, IH, IS]], "",
      ("The Pyramid Stair", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "There are two hundred and sixty steps, one for every day of the priests' sacred year. Painted serpents with feathers watch from both sides. The wind gets stronger with every terrace, until the torches go out.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "War-hounds are chained to the first step, like guard dogs at a door. Above them there are soldiers. But not very many.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "He's got four hundred men in this city. I count twenty.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hildergrant", "text": "I know this game. That's what it looks like when somebody wants you to win the first hand.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then we win it slowly.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerleft"}),
      ]),
      ("The Pyramid Stair", "dawn", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Two hundred steps up, Tlachi stops, and turns round, and grabs Tezca's arm.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The sun is coming up. Far below, on the white road to the west, there's a line of tiny figures. They're all holding on to something. In front goes a tall one, with a small one on his back.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "They watch until the line goes in under the trees.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "...He got there before him.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "That's it, then. It worked. We can go down.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "It's true. They could. Nobody moves.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Bram is looking at the top of the stair.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "You lot go. I mean it. He said no, and there was nobody standing next to him.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca looks at the alligator. He looks at the light up there. Then he starts to climb again.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "There will be this time.", "choices": [], "emotion": "determined", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Choice", "speaker": "bram", "text": "", "choices": [{"text": "We're with you, Bram.", "reply": "...Don't make me cry on a staircase."}, {"text": "One more staircase, Bram.", "reply": "I hate that one, too."}]}),
      ]))

stage("10-9", "Boss: Durgan", 83, 1.6, [[DB]], "",
      ("Boss: Durgan", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The top of the pyramid. Kusi and the forty-three are safe on the road, so there's only one reason left to be here. He's standing in front of them.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Durgan the boar has fought Bram twice: once through a feast, and once into a fountain. Both times he laughed all the way down. He promised Bram a mead for it. He isn't laughing now. His great sword is in his hands, and his eyes are empty.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Behind him is the temple of the wind. It's round, so that the wind never has to turn a corner. Lord Aldent stands at its door in black and red, with his back to them, looking at the view. Neli is at his shoulder. On a silver chain at his belt hangs Ehecatepec's shard, and a thread of light runs from it, straight into Durgan's chest.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Boar.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Nothing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "It's me. It's the lizard.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Something moves, a long way down, behind Durgan's face. His jaw works, as if he had to dig out every word.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "Croc... odile. Run.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "ALLIGATOR.", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "For half a breath, one corner of the boar's mouth goes up. Then the thread pulls tight, and it's gone.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "He's still in there!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent speaks, without turning round. Neli puts it into their language. Her voice is very quiet.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "My lord says, good morning. He says, thank you for bringing him the stones yourself.", "choices": [], "name": "Neli", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Let Durgan go!", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "", "text": "He says that Durgan told him no, once, down there in the plaza. He says that it won't happen twice.", "choices": [], "name": "Neli", "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "That thread is the chain. It comes from the shard on his belt. Take the shard away from him, and the Weaver can break it.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Then I'll go and get it.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Choice", "speaker": "bram", "text": "", "choices": [{"text": "Bram, the belt!", "reply": "Keep the boar busy! And be gentle! He's a friend!"}, {"text": "Durgan, hold on!", "reply": "You heard the Weaver, boar! Hold on!"}]}),
      ]),
      ("Durgan", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Durgan is stronger than all of them. But every time his sword comes down on Bram, it comes down a little more slowly. His arms are shaking. He's fighting too. He's fighting his own hands.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "Now... croc... NOW...", "choices": [], "emotion": "yelling", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Bram goes past him, straight at Aldent. He gets one fist round the silver chain, and rips it off the bull's belt. He throws the shard. It goes up into the wind, end over end, and the Weaver catches it, and presses it against the thread.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The thread snaps.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The great sword hits the stones. Durgan blinks. He looks at his hands, and they do what he tells them. Then he looks down, over the edge, at the plaza far below, and the long rows of sandals.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "...I said no.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Everybody heard you.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "I said no. And then my own hands did it anyway.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Bram takes him by the shoulder, and turns him round to face the west. On the hills, a long way off, a line of people is climbing toward the trees.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "That's forty-three people who got out. One of them's an old fox with a broom. She told me, \"The boar said no. Remember that.\" And there's a little one, on the tall one's back.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Durgan shades his eyes with one big hand. He finds the little one.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "That one rode on my shoulder at the feast. He pulled my ear all night.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He laughs. It sounds as if it hurts. Light has started to rise round him, like heat over a fire. They've all seen this before. When a chain breaks, the hero goes back into the light he was called from.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Not yet. Come on. You still owe me a mead.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "durgan", "text": "I owe you two. ...You took your time, crocodile.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Bram has got hold of his arm, as if you could hold on to light. Then he's holding nothing.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "durgan", "text": "", "exit": "light", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "...Alligator.", "choices": [], "emotion": "grieving"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The shard is still glowing in the Weaver's hands. Then a black glove closes over them. Aldent takes it back, as easily as you'd take a cup from a child, and hangs it on his belt again. He's looking at the Weaver with great interest.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "My lord says, thank you. He has never seen anybody break one before. He always wondered how you did it.", "choices": [], "name": "Neli", "enter": "fade", "at": "centerleft"}),
      ]))

stage("10-10", "Boss: Aldent", 84, 1.65, [[IS, IS], [AL]], "",
      ("Boss: Aldent", "sky", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "So this is him, close up. Lord Aldent, of the Sable Crown. He sold steel to one city after another, so that they'd fight each other. He took Neli from her home. He put chains on heroes, and he wants to put them on everybody else. For that he needs the whole Sunstone.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He needs all eight shards. He has one. Tezca has two in his bag. The other five are at home, in Tonatitlan.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He takes off his gloves, one finger at a time, and gives them to Neli to hold. He draws a broad steel sword. He looks at the crew politely, one after another, like a man choosing from a tray. He stops at the tiger who used to stand behind his chair.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Mateo.", "choices": [], "name": "Aldent", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "Lord.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Aldent says something, long and low, in his own tongue. Neli doesn't translate it.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "What did he say?", "choices": [], "emotion": "confused", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "He says that I was the best thing he ever owned.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mateo draws his sword. His hands are quite steady.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "kael", "text": "You gave me my life once, Lord. I have paid you back for it, cut by cut. There is nothing left to pay.", "choices": [], "emotion": "determined"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "For a moment the bull looks almost sad. Then it's gone, and he lifts his sword.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We're not here to be bought, or owned, or counted. Everyone! Now!", "choices": [], "emotion": "yelling"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Together!", "reply": "All of us! He's only one bull!"}, {"text": "Guard the Weaver!", "reply": "Tlachi! Mateo! Don't let him near the Weaver!"}]}),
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
