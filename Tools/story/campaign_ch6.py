"""The new campaign, Chapter 6: Chalchapan (owner-approved script, 26 Dec 2026;
doc "Sunweaver Chapter VI script", https://claude.ai/artifact/RW3h1qAAM7BZ4LnU6sicai).

Adds Chapter 6's 18 stages (after Chapter 5, before the hidden trial stage), their scenes, their map places, the
Chain-Keeper and the Aurelian boss. Run after campaign_ch5.py:

    python3 -I Tools/story/campaign_ch6.py

Script lines as in campaign_ch1.py. Running it again replaces Chapter 6 rather than adding it twice.
"""
import json, os, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT

M, C, T, W, SD = "mossling", "cinderbat", "thornboar", "direwolf", "stormdrake"
RJ, TB = "reefjaw", "tidebreaker"
IB, IR, IG, HD, IC = "ironshod_boar", "ironshod_ram", "ironshod_badger", "warhound_tracker", "ironshod_captain"
DU = "boss_durgan_free"
CK, AU = "chain_keeper", "boss_aurelian_bound"

ENEMIES = [
    {"id": CK, "name": "The Chain-Keeper", "element": "ember", "hpMul": 2.4, "atkMul": 1.6, "defMul": 1.35, "speed": 110, "boss": False, "tier": 9,
     "trait": "Sunder", "traitChance": 0.4, "traitPower": 0.3,
     "desc": "A scarred war-hound in steel who holds the stone that binds the lion prince, wrapped round his fist on a cord.",
     "art": "warhound_tracker", "tint": [0.55, 0.52, 0.58]},
    {"id": AU, "name": "Aurelian, Tidebound", "element": "tide", "hpMul": 7.8, "atkMul": 1.95, "defMul": 1.35, "speed": 118, "boss": True, "tier": 12,
     "hero": "aurelian", "trait": "Harden", "traitChance": 0.45, "traitPower": 0.2,
     "desc": "A drowned prince guarding a harbour that isn't his. He bows before he strikes, and apologises after."},
]

STAGES = []


def stage(sid, name, level, power, waves, place, intro=None, outro=None, boss=False):
    STAGES.append((sid, name, level, power, waves, place, intro, outro, boss))


def card(name, bg, text):
    return (name, bg, [("N", text)])

stage("6-1", "The Steel Trail", 41, 1.0, [], "home",
      ("The Steel Trail", "council", [
          ("N", "Morning, the council hall. Three shards hum on Itzel's cushion. Xico's painted message lies open on the floor before the throne: a harbour drawn in red, a chain across its mouth, a boar on the steps."),
          ("S", "Balam", "serious", "Chalchapan has paid us tribute since my grandfather's day. Salt, fish, shell. If someone else sits on Atlaco's steps, someone else eats his tribute."),
          ("S", "Yaotl", "angry", "And sharpens our enemies' blades with it. Send soldiers."),
          ("S", "tezca_prince", "serious", "Send an envoy first. Send me."),
          ("S", "Itzel", None, "Old Atlaco would never hand his piece of the wheel to a boar. If he hid it, he hid it where only the sea could find it."),
          ("S", "Balam", None, "Then go, envoy. Take who you need."),
          ("S", "hector", None, "I'll get my pack."),
          ("S", "Balam", "serious", "Not you, Hector. Every guard in this city learned to fight obsidian. You've fought steel now. Teach them."),
          ("N", "Hector looks at Tezca. Then he nods, slowly."),
          ("S", "hector", "serious", "...Yes, Great Chief."),
          ("S", "xico", "serious", "I'm coming. It's my old lord's steel. I want to see the hand that sells it."),
          ("S", "bram", "happy", "I'm coming because the boar is there."),
          ("S", "tzayul", "happy", "And an envoy needs a herald! Still. Again. I practised on the pigeons."),
          ("S", "rowan", "happy", "And somebody has to patch you all up. Again."),
          ("C", "tezca_prince", [("Let's get that harbour back.", "Together, then."),
                                 ("Ready when you are.", "Then we leave now.")]),
          ("N", "As they go, Yaotl calls after them."),
          ("S", "Yaotl", None, "Bring back the harbour, prince. And its tribute."),
          ("N", "Tezca doesn't answer. On the jungle road, he saw what tribute meant to the people who paid it."),
      ]))

stage("6-2", "The Shore Path South", 41, 1.15, [[RJ, W], [RJ, W, W]], "road",
      card("The Shore Path South", "sky", "The path runs south along the coast between the dunes and the sea. Bram says he can smell the boar already. It's seaweed."))

stage("6-3", "The Salt Flats", 42, 1.15, [[T, C], [T, C, SD]], "road",
      card("The Salt Flats", "sky", "White salt pans, abandoned: the salt-rakers have fled. Their beasts haven't."))

stage("6-4", "The Fish Sheds", 42, 1.15, [[IB, IR], [IB, IR, IG]], "",
      ("The Fish Sheds", "sky", [
          ("N", "Chalchapan's harbour, seen from the dunes: a curved bay full of fishing boats going nowhere. Iron chains stretch across the harbour mouth. Soldiers in steel plate patrol the beach."),
          ("S", "xico", "angry", "There. My old lord's blades, on their belts."),
          ("N", "Below the dunes stand rows of fish-drying sheds. From one comes a smell of grilled fish, and a voice arguing with nobody."),
          ("S", "pizo", "angry", "...one fish. One. A whole bay full of them, and they let me take one a day. ...Who's there? I smell lake. I smell... a prince."),
          ("S", "tezca_prince", "surprised", "Pizo!"),
          ("S", "pizo", "happy", "Prince! And the one with the strange eyes! I came down the coast after the fish, like I told you. Then the boar came, and the chains came, and now nobody goes in or out. I've been living in this shed for a moon."),
          ("S", "rowan", "sad", "You look thin."),
          ("S", "pizo", None, "I look hungry. It's different."),
          ("N", "Steel boots on the boards outside. The patrol has heard them."),
      ]),
      ("The Fish Sheds", "sky", [
          ("S", "pizo", "happy", "Five of them, down. Can you do that every day? Because there are a lot more."),
          ("C", "pizo", [("Come with us.", "Into the city? Through the chains? ...Good. I was getting bored of this shed."),
                         ("We need a guide.", "You need a nose. Lucky you.")]),
      ]))

stage("6-5", "The Beach Patrol", 43, 1.15, [[IB, IR], [IB, HD, IR]], "",
      card("The Beach Patrol", "sky", "More steel on the beach. The patrol's friends have come looking for it."))

stage("6-6", "Marrek", 43, 1.0, [], "",
      ("Marrek", "dusk", [
          ("N", "Dusk. A hidden cove beyond the last fish shed. A long, low boat heaped with nets sits in the shallows. On the nets, ankles crossed, lies an otter with a grin, writing in a ledger."),
          ("S", "marrek", "happy", "Pizo Reedwhistle. Still nose-first into trouble."),
          ("S", "pizo", None, "Marrek. Still lying on other people's nets."),
          ("S", "marrek", None, "My nets. Mostly. And your friends? No, let me guess. A prince, a herald, a bandaged ocelot, the Pit's champion, a fawn, and..."),
          ("N", "He looks at the Weaver for a long time."),
          ("S", "marrek", "confused", "...something I've never seen before. I'll write that down."),
          ("S", "tezca_prince", "surprised", "You know who I am?"),
          ("S", "marrek", "happy", "I know everyone in every harbour. It's how I eat. Marrek Tidewell. I move things people would rather didn't move."),
          ("S", "xico", "serious", "A smuggler."),
          ("S", "marrek", "happy", "A merchant with flexible hours."),
          ("S", "tezca_prince", None, "We need to get into the palace. To Lord Atlaco."),
          ("S", "marrek", None, "Of course you do. Everyone wants the old turtle, because everyone wants what he hid. The boar's been tearing up my harbour for a moon looking for it. I can slip you in under my nets, through the water gate. The guards wave me through. I sell them their beer."),
          ("S", "tezca_prince", "serious", "What do you want for it?"),
          ("S", "marrek", None, "Not gold. Gold is heavy. A favour, owed to me by the prince of Tonatitlan. To be named later."),
          ("S", "rowan", "confused", "That sounds dangerous."),
          ("S", "marrek", "happy", "It's the safest kind. I always pay my debts, and I always collect them."),
          ("C", "marrek", [("Tezca, don't.", "He will, though. Look at his face."),
                           ("Take the deal.", "A sensible Weaver. I like you already.")]),
          ("S", "tezca_prince", "serious", "...Deal. One favour."),
          ("N", "Marrek writes it down, and his grin sharpens as he looks at Pizo."),
          ("S", "marrek", None, "And you've brought me a nose. The turtle hid his piece somewhere in the reef, and nobody knows where. But a nose like that could find a pearl in a whale."),
          ("S", "pizo", None, "I've found worse things in a whale."),
          ("S", "tezca_prince", "confused", "One thing. How did the boar's ships get through the reef at all? Everyone says nobody gets into this harbour without a Chalchapan pilot."),
          ("N", "The grin doesn't move. The pen does: it stops."),
          ("S", "marrek", None, "Lucky sailors. Now, everyone under the nets. Mind the hooks."),
      ]))

stage("6-7", "Under the Nets", 44, 1.15, [[IG, RJ], [IG, IG, RJ]], "",
      card("Under the Nets", "night", "Under a heap of wet nets, across the bay in the dark. A patrol boat comes alongside, and it turns out Marrek's beer doesn't work on everyone."))

stage("6-8", "The Water Gate", 44, 1.15, [[IB, RJ], [IB, IG, TB]], "",
      ("The Water Gate", "night", [
          ("N", "The palace's water gate is a low arch over black water. Beyond it the storerooms are half flooded: jars floating, steps disappearing down into the dark."),
          ("S", "marrek", None, "From here you swim. Ten strokes, then steps. I'll keep the boat warm."),
          ("N", "Pizo stops at the edge."),
          ("S", "pizo", "embarrassed", "...I'll go round."),
          ("S", "bram", None, "There's no round."),
          ("S", "pizo", "angry", "Then I'll wait here."),
          ("S", "rowan", "serious", "Pizo. Can you swim?"),
          ("S", "pizo", "sad", "I've never needed to. I don't go deeper than my knees. Nobody needs to go deeper than their knees."),
          ("N", "Linden sits down on the step beside him."),
          ("S", "rowan", None, "Then don't swim. Hold on to Bram's tail. He's the best swimmer here, and he's too proud to let you sink."),
          ("S", "bram", "happy", "That's true. Both parts."),
          ("S", "rowan", "happy", "Eyes on the steps, not the water. Ten strokes. I'll count them with you."),
          ("N", "Pizo grabs Bram's tail like a rope. Linden counts. On \"eight\", something moves in the dark water ahead."),
      ]),
      ("The Water Gate", "night", [
          ("N", "Afterwards, dripping and shaking:"),
          ("S", "pizo", "surprised", "...Ten. That was ten."),
          ("S", "rowan", "happy", "That was ten."),
          ("S", "pizo", "angry", "I'm never doing that again."),
          ("N", "Marrek calls from the boat:"),
          ("S", "marrek", "happy", "You're doing it again on the way out!"),
      ]))

stage("6-9", "The Flooded Storerooms", 45, 1.15, [[IB, IG], [IB, IG, HD]], "",
      card("The Flooded Storerooms", "night", "Up through the storerooms: crates of steel blades stacked to the ceiling, burned with the same foreign mark Xico saw in Tlaxcatlan. The guards don't like visitors."))

stage("6-10", "Atlaco", 45, 1.0, [], "",
      ("Atlaco", "palace", [
          ("N", "The throne room of Chalchapan: shell-white walls, a floor of blue tile like water. On a great seat carved like a breaking wave sits an old sea turtle, very still. Two steel guards stand outside his door, facing out. The crew comes in by the servants' door behind the throne. The old turtle doesn't turn his head."),
          ("S", "Atlaco", None, "More of the boar's men? I've told you. I don't know. I'm very old and very forgetful."),
          ("S", "tezca_prince", "serious", "We're not his. I'm Tezca, son of Balam."),
          ("N", "Now Atlaco turns, slowly. His eyes are sharp."),
          ("S", "Atlaco", "serious", "Balam's boy. Tonatitlan. Come to make sure your father's salt still arrives?"),
          ("S", "tezca_prince", None, "Come to help."),
          ("S", "Atlaco", "angry", "Tonatitlan has taken my city's salt and fish and shell for sixty years. My people mend their nets with thread, because the rope goes north to you. And now the son comes to help. What will Tonatitlan take for helping?"),
          ("N", "Tezca opens his mouth, and closes it. He heard the same thing on the jungle road, from a chief who wouldn't bow."),
          ("S", "tezca_prince", "sad", "You're right. We took. My father, and his father. I can't give it back, and I can't promise for my father."),
          ("S", "Atlaco", None, "Then what can you promise?"),
          ("C", "tezca_prince", [("Only what's yours, Tezca.", "Only what's mine, then."),
                                 ("Promise him the tribute ends.", "I can't. That isn't mine to give. But this is.")]),
          ("S", "tezca_prince", "serious", "My word. As long as I have any say, Chalchapan won't be traded away again. Not to the boar, not to his lord, not to anyone."),
          ("N", "A long silence. Then the old turtle laughs, a dry sound like sand."),
          ("S", "Atlaco", "happy", "An honest prince. The sea must be boiling."),
          ("S", "Atlaco", None, "Listen, then. The night the boar's ships came, I swam the stone out myself, the way I swam as a boy. There's a cave on the outer reef, under the black rocks. Its mouth only shows at the lowest tide, an hour before dawn, past a deep channel. I hid the stone at the back, in the dark."),
          ("S", "xico", None, "A cave only a turtle can reach."),
          ("S", "Atlaco", None, "A turtle, or a fool. Tomorrow's tide is the lowest of the moon. Go, before the boar's champion finds you."),
          ("S", "rowan", "surprised", "His champion?"),
          ("N", "Steel boots in the corridor outside, and a voice: soft, polite, and empty."),
      ]))

stage("6-11", "Aurelian in the Corridor", 46, 1.2, [[IB, IR], [IB, IR, IG]], "",
      ("Aurelian in the Corridor", "palace", [
          ("N", "The crew slips out by the servants' door. The corridor runs back toward the storerooms, and steel guards are coming up it, fast."),
          ("S", "xico", "angry", "Through them!"),
      ]),
      ("Aurelian in the Corridor", "palace", [
          ("N", "Afterwards, the corridor goes quiet. Then the lamps along the wall flicker, one by one."),
          ("N", "A young lion in a sea-green coat walks out of the shadows, a slim sword in his hand and a thin crown of coral in his mane. His eyes are empty. A chain of light runs from his chest back down the corridor, to a scarred war-hound in steel who holds a glowing stone on a cord wrapped round his fist."),
          ("S", "Chain-Keeper", None, "Champion. Nobody leaves."),
          ("N", "The lion bows to them, beautifully, the way a prince bows. Then he moves. Xico's spear goes flying. Bram hits the wall. Tezca's blow cuts nothing but air."),
          ("S", "aurelian", None, "Forgive me. I am not permitted to lose."),
          ("S", "tezca_prince", "serious", "We can't beat him here. Back to the water gate!"),
          ("C", "bram", [("Run for the water gate!", "Running!"), ("Bram, grab Pizo!", "Got him!")]),
          ("N", "They run: down the stairs, into the black water, ten strokes with Pizo shrieking on Bram's tail, and into Marrek's boat, which is already moving."),
          ("S", "marrek", "angry", "I said on the way out! Everyone down!"),
          ("N", "On the water gate's steps, the lion stands and watches them go. Behind him, the war-hound is shouting for boats."),
          ("S", "tezca_prince", "serious", "The tide. We have to reach the reef before they do."),
      ]))

stage("6-12", "The Reef at Low Tide", 46, 1.2, [[RJ, TB], [RJ, TB, RJ]], "",
      ("The Reef at Low Tide", "night", [
          ("N", "An hour before dawn. The sea has drained off the outer reef, leaving black rocks, pools and coral sharp as knives. Behind them, across the bay, lanterns: Durgan's boats, coming. Things are crawling out of the rock pools."),
      ]),
      ("The Reef at Low Tide", "night", [
          ("S", "marrek", None, "There. Under the black rocks. ...And there's the channel."),
          ("N", "The cave mouth sits beyond a narrow channel of deep, dark water, running fast with the tide."),
          ("S", "pizo", "sad", "...No."),
          ("S", "rowan", None, "Pizo..."),
          ("S", "pizo", "angry", "I did ten strokes. I'm not doing a river."),
          ("N", "Marrek uncoils a rope from his shoulder."),
          ("S", "marrek", None, "You don't swim it. I tie this end here. You tie the other round your middle. You walk the bottom if you can, you pull if you can't, and if you let go, I pull you back."),
          ("S", "pizo", "confused", "And if you let go?"),
          ("S", "marrek", "happy", "I never let go of anything valuable."),
          ("N", "Pizo looks at the channel. At the cave. He sniffs, and his ears go up."),
          ("S", "pizo", "serious", "...It's in there. I can smell it. Like a hot stone after rain. ...Fine. FINE. Tie the rope."),
      ]))

stage("6-13", "The Deep Channel", 47, 1.2, [[TB, RJ], [TB, TB, RJ]], "",
      card("The Deep Channel", "night", "Pizo goes into the channel on Marrek's rope, step by step along the bottom. The rest hold the rocks against everything the dark water sends up, and the tide is turning."))

stage("6-14", "Boss: Aurelian", 47, 1.25, [[CK, IB], [AU]], "",
      ("Boss: Aurelian", "dawn", [
          ("N", "Pizo comes up out of the cave mouth half drowned, coughing, grinning, and holding something that glows."),
          ("S", "pizo", "happy", "Found it! Hot stone after rain! I told you! I..."),
          ("N", "The water is rising fast. On the black rocks above them stands the lion in the sea-green coat, dripping, sword drawn. Behind him is the scarred war-hound with the glowing stone on his fist. Out on the water, Durgan's boats wait."),
          ("S", "Chain-Keeper", None, "The stone, little thief. Champion, take it."),
          ("S", "aurelian", None, "I am sorry. The tide is coming in, and you will all drown. Please put down the stone."),
          ("S", "tezca_prince", "serious", "The other stone, on the hound's fist. If we can get it off him..."),
          ("S", "marrek", "happy", "Taking things off people is my whole trade."),
          ("C", "marrek", [("Marrek, get that stone!", "Already on it."),
                           ("Everyone, hold the rocks!", "Hold them. I'll do the rest.")]),
      ]),
      ("Aurelian", "dawn", [
          ("N", "Afterwards, in the spray, Marrek's paw moves once. The glowing stone on the war-hound's fist is suddenly in the otter's paw, then in the air, then in the Weaver's hands. It is warm, and it hums; a thread of light runs from it to the lion, pulled tight like a chain. The Weaver presses the stone to the chain, and it breaks with a sound like a bell."),
          ("N", "The war-hound roars, crashes into the Weaver, tears the stone back and dives off the rocks into the channel. A moment later he is hauled, dripping, into one of Durgan's boats."),
          ("S", "xico", "angry", "He's got it back!"),
          ("S", "tezca_prince", "serious", "Let him. The chain's broken. Look."),
          ("N", "The lion lowers his sword. Colour comes back into his eyes: blue, and very tired. He looks at the sea rising round his boots."),
          ("S", "aurelian", "sad", "The water. The last thing I remember is the water. My father's ship, going down in the storm. And then a voice in my chest, telling me to guard a harbour that was not mine."),
          ("S", "rowan", None, "You don't have to guard it any more."),
          ("S", "aurelian", "serious", "No. I will not stand in someone else's harbour any longer."),
          ("N", "He bows again, properly this time."),
          ("S", "aurelian", None, "Prince. I owe you a kingdom, and I have none to give. Forgive me."),
          ("N", "Light rises round him like sea mist, and he fades, a little at a time, until only the drops of water where he stood are left."),
          ("S", "pizo", "confused", "Did he just bow and vanish? Is that allowed?"),
          ("S", "tzayul", None, "The panther did that too. It's a summoned-hero thing."),
          ("S", "tezca_prince", "surprised", "The water's at our knees. Marrek, the boat!"),
      ]), boss=True)

stage("6-15", "The Rising", 48, 1.2, [[IR, IG], [IR, IC, IG]], "",
      ("The Rising", "dawn", [
          ("N", "Dawn. Marrek's boat runs straight into the harbour, past the boar's boats, toward the bell tower at the end of the long pier."),
          ("S", "tezca_prince", "serious", "Durgan has more soldiers than we have. We can't take a city with eight of us."),
          ("S", "tzayul", None, "We don't have to. Chalchapan can take it back. It just needs someone to tell it to."),
          ("N", "Tzayul looks up at the bell tower, and swallows."),
          ("S", "tzayul", "embarrassed", "Herald-in-training. In training. ...Here I go."),
          ("N", "He climbs. At the top he rings the bell once, twice, three times. Then he fills his chest, and his voice rolls out across the water the way the bell did."),
          ("S", "tzayul", "serious", "PEOPLE OF CHALCHAPAN! Your lord is alive! His stone is safe! The boar's champion is gone! Pick up your oars and your nets and your fishing spears, and take back your harbour!"),
          ("N", "For a heartbeat, nothing. Then doors open all along the waterfront: fishers, salt-rakers, grandmothers with gutting knives. Out in the bay, Marrek's smugglers row for the chain boom with axes."),
          ("S", "marrek", "happy", "Cut it, lads! Cut it and the fish go free! ...And the boats. Mostly the boats."),
      ]))

stage("6-16", "The Harbour Streets", 48, 1.2, [[IB, IR, IG], [IB, HD, IC]], "",
      card("The Harbour Streets", "sky", "The whole city is in the streets. The steel soldiers fall back, street by street, toward the palace steps, where the boar is waiting."))

stage("6-17", "Boss: Durgan on the palace steps", 49, 1.3, [[DU]], "",
      ("Boss: Durgan on the palace steps", "sky", [
          ("N", "The palace steps. Durgan sits at the top, a roast fish in one hand and his claymore across his knees, laughing at the crowd."),
          ("S", "durgan", "happy", "The lizard! And the prince who doesn't stay down! You took my champion. That was rude."),
          ("S", "xico", "angry", "He's mine. I've waited since the feast."),
          ("N", "Bram steps in front of him."),
          ("S", "bram", "serious", "No. He's mine. You and me, boar. Round two. No weapons."),
          ("N", "Durgan drops the claymore with a clang, delighted."),
          ("S", "durgan", "happy", "HA! No weapons! Finally, someone civilised!"),
          ("S", "xico", "angry", "...I hate you both."),
          ("C", "bram", [("Go get him, Bram!", "Watch this."), ("We're right behind you.", "Stay there. Watch this.")]),
      ]),
      ("Durgan", "sky", [
          ("N", "Afterwards, Bram and Durgan go down the palace steps locked together, bellowing, and land in the fountain at the bottom. Durgan comes up laughing. Bram comes up laughing. Then Durgan staggers, and for the first time, he gives ground."),
          ("S", "durgan", "happy", "HA! Good! Good! Again!"),
          ("N", "A horn sounds from the harbour. On the deck of the largest ship, a slim grey figure stands at the rail. When she speaks, the voice that comes across the water is not hers: deep, slow and cold, a voice none of them has ever heard. Every steel soldier in the square goes still."),
          ("S", "Neli", "serious", "Durgan. Enough. Come back to the ship."),
          ("N", "Durgan's grin fades. He looks at the ship, at Bram, at the crowd."),
          ("S", "durgan", "serious", "...My lord calls."),
          ("N", "He picks up his claymore and backs away down the steps."),
          ("S", "durgan", "happy", "I owe you a mead, crocodile. I'll pay it on the next battlefield."),
          ("S", "bram", "angry", "Alligator!"),
          ("N", "As the ship begins to turn, Tezca runs to the edge of the harbour wall."),
          ("S", "tezca_prince", "angry", "NELI! I know where you came from! You were born one of us!"),
          ("N", "At the rail, the grey figure goes very still. For one beat she doesn't move at all. Then she turns away, and the ship sails out through the broken chain into the morning."),
      ]), boss=True)

stage("6-18", "Chalchapan Free", 49, 1.0, [], "",
      ("Chalchapan Free", "palace", [
          ("N", "The throne room, that evening. Atlaco is back on his wave-carved seat, and the room is full of fishers, salt-rakers and smugglers, all very loud. The old turtle raises one flipper, and the room goes quiet. Pizo steps forward and puts the glowing shard in it."),
          ("S", "Atlaco", "happy", "The boy who came to help. Sixty years we paid you in salt. Now I give you this for nothing."),
          ("S", "Atlaco", "serious", "...No. Not for nothing. I want one thing back. An end to the tribute. Chalchapan's salt for Chalchapan's children."),
          ("N", "Tezca is quiet for a moment."),
          ("S", "tezca_prince", "serious", "I can't promise that for my father. It isn't mine to give. But I'll ask him, in front of his whole council, with your salt still on my hands. You have my word."),
          ("S", "Atlaco", None, "Your word again. It held up well last time. Take the stone."),
          ("C", "Atlaco", [("He'll keep it.", "I'll hold him to it."), ("Tezca keeps his word.", "So I've noticed.")]),
          ("N", "In the corner, Marrek is writing in his ledger."),
          ("S", "marrek", None, "And one favour, still owed. I haven't forgotten, prince."),
          ("S", "tezca_prince", None, "I didn't think you would."),
          ("S", "marrek", "happy", "Good. Now. Who wants the best boat on the coast? Because I find, suddenly, that I'd like to see where you go next."),
          ("S", "xico", None, "He wants to come."),
          ("S", "marrek", "happy", "I want to come."),
          ("S", "pizo", None, "He always wants to come. He just makes you pay for it."),
          ("S", "Atlaco", None, "If it's adventure you want, smuggler, here's a story my grandmother told me. Down the coast, in the mangrove swamps, there are ruins older than any city. Stone heads as tall as houses. A people so old nobody remembers their name. And they say those people kept a piece of the sun."),
          ("S", "tezca_prince", "surprised", "A shard."),
          ("S", "Atlaco", "happy", "Maybe. Maybe just a story. My grandmother also said turtles could fly."),
          ("S", "bram", "happy", "I'm going home. Somebody has to tell the Pit about the fountain."),
          ("S", "xico", "angry", "You got Durgan. You got Durgan, and I got a corridor."),
          ("S", "bram", "happy", "Next time, little cat."),
          ("S", "xico", "serious", "Next time, I get him."),
          ("N", "Marrek glances at his ledger, at Tezca, at the Weaver. Then he closes it quickly, as if he'd rather nobody read the older pages."),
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
        st = {"id": sid, "name": name, "chapter": 5, "level": level, "boss": boss,
              "intro": "", "outro": "", "power": power, "place": place,
              "waves": [{"enemies": w} for w in waves]}
        if intro: st["intro"] = "stage_" + sid; new_scenes.append(scene("stage_" + sid, *intro))
        if outro: st["outro"] = "stage_" + sid + "_after"; new_scenes.append(scene("stage_" + sid + "_after", *outro))
        new_stages.append(st)
    d["stages"] = stages[:at] + new_stages + stages[at:]
    d["stories"] = [s for s in d["stories"] if s["id"] not in gone] + new_scenes
    eids = {e["id"] for e in ENEMIES}
    d["enemies"] = [e for e in d["enemies"] if e["id"] not in eids] + ENEMIES
    with open(CONTENT, "w", encoding="utf-8") as f:
        f.write(json.dumps(d, ensure_ascii=False, indent=1) + ("\n" if raw.endswith("\n") else ""))
    print("chapter 6 stages:", [s["id"] for s in new_stages])
    print("scenes added:", len(new_scenes), " enemies:", len(ENEMIES))


if __name__ == "__main__":
    main()
