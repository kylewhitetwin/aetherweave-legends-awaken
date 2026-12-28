"""The new campaign, Chapter 8: Intipacha (owner-approved script, 26 Dec 2026;
doc "Sunweaver Chapter VIII script", https://claude.ai/artifact/V64XDrcfPxaVhRv58JsMQM).

Adds Chapter 8's 19 stages (after Chapter 7, before the hidden trial stage), their scenes, their map places, the
Intipacha Warrior, the Ironshod War-Hound and the Caelum and Leoncio bosses. Run after campaign_ch7.py:

    python3 -I Tools/story/campaign_ch8.py

The first chapter that names Aldent, the Sable Crown and the Ironshod Company. Script lines as in campaign_ch1.py.
Running it again replaces Chapter 8 rather than adding it twice.
"""
import json, os, sys
import loans   # trial fighters: who the story puts in a fight, and who may be borrowed

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT

C, G, W, SD = "cinderbat", "gloommoth", "direwolf", "stormdrake"
RJ, TB, RW, DH, NM, HD = "reefjaw", "tidebreaker", "rootwyrm", "duskhorn", "nightmaw", "warhound_tracker"
IW, IH, CA, LE = "intipacha_warrior", "ironshod_hound", "boss_caelum_bound", "boss_leoncio"

ENEMIES = [
    {"id": IW, "name": "Intipacha Warrior", "element": "solar", "hpMul": 2.3, "atkMul": 1.55, "defMul": 1.35, "speed": 108, "boss": False, "tier": 10,
     "trait": "Sunder", "traitChance": 0.35, "traitPower": 0.25,
     "desc": "A guanaco slinger of the mountain kingdom in a red-and-white checked tunic. Loyal to a crown, but whose?",
     "art": "direwolf", "tint": [0.96, 0.84, 0.7]},
    {"id": IH, "name": "Ironshod War-Hound", "element": "ember", "hpMul": 2.2, "atkMul": 1.75, "defMul": 1.25, "speed": 118, "boss": False, "tier": 10,
     "trait": "TwinStrike", "traitChance": 0.4, "traitPower": 0.5,
     "desc": "An armoured hound of the Ironshod Company, its steel collar stamped with an iron boot.",
     "art": "warhound_tracker"},
    {"id": CA, "name": "Caelum, Threadbound", "element": "arcane", "hpMul": 8.4, "atkMul": 2.0, "defMul": 1.35, "speed": 124, "boss": True, "tier": 12,
     "hero": "caelum", "trait": "TwinStrike", "traitChance": 0.45, "traitPower": 0.5,
     "desc": "A charming duelist from a fallen court, held on a king's chain. He apologises for the rudeness, then draws."},
    {"id": LE, "name": "Leoncio, the War-Hound", "element": "ember", "hpMul": 9.0, "atkMul": 2.05, "defMul": 1.45, "speed": 112, "boss": True, "tier": 13,
     "trait": "Enrage", "traitChance": 1.0, "traitPower": 0.4,
     "desc": "Lord Aldent's war-hound lieutenant, paid a share like a soldier. Exposed, he turns on everyone.",
     "art": "warhound_tracker", "tint": [0.62, 0.56, 0.52]},
]

STAGES = []


def stage(sid, name, level, power, waves, place, intro=None, outro=None, boss=False):
    STAGES.append((sid, name, level, power, waves, place, intro, outro, boss))


def card(name, bg, text):
    return (name, bg, [("N", text)])


stage("8-1", "South by Sea", 59, 1.0, [], "home",
      ("South by Sea", "council", [
          ("N", "The council chamber, a few days after the homecoming. Five shards on Itzel's cushion. Tzayul's mural copy of the mountains in the clouds lies open on the floor."),
          ("S", "tezca_prince", "serious", "Father. The next piece is there. South, across the sea, in the mountains."),
          ("N", "Balam looks at the drawing for a long time. Since the night by the door, he has said nothing about the wheel."),
          ("S", "Balam", None, "...Go."),
          ("S", "tezca_prince", "surprised", "That's all?"),
          ("S", "Balam", "serious", "That's all. And Tlachi goes with you. Tlachi, the guards can finish learning without you."),
          ("S", "hector", "serious", "Yes, Great Chief."),
          ("S", "Balam", "serious", "Bring him back."),
          ("S", "hector", None, "I always do."),
          ("S", "reyn", None, "I'm coming. Mountains need a scout."),
          ("S", "rowan", "happy", "And I'm..."),
          ("S", "Itzel", None, "Staying, fawn. The healers are full of sick from the coast, and they need every pair of hands."),
          ("N", "Mazātl opens his mouth, then closes it."),
          ("S", "rowan", "sad", "...Then come back with all your fingers. I'm counting."),
          ("S", "xico", "serious", "If you meet the one who sells the steel, bring me back his name."),
          ("N", "Kanek leans against a pillar, as if he's always been there."),
          ("S", "marrek", "happy", "I'll take you as far as the land narrows. After that you walk. Boats don't climb mountains. Small fee."),
          ("C", "marrek", [("What's the fee this time?", "I'll think of one. I always do."),
                           ("Thank you, Kanek.", "Don't thank me. It makes me nervous.")]),
      ]))

stage("8-2", "The Sailing Trek", 59, 1.25, [[RJ, TB], [RJ, TB, TB]], "sea",
      card("The Sailing Trek", "sky", "South along the coast for days, the shore turning greener and wilder. Things in the warm water have never seen a boat before, and want to find out what it tastes like."))

stage("8-3", "The Isthmus", 60, 1.25, [[RW, C], [RW, C, RW]], "road",
      card("The Isthmus", "sky", "Where the land narrows to a neck between two seas, Kanek puts them ashore, salutes, and is gone. \"Try not to die,\" he calls. \"You still owe me a favour.\""))

stage("8-4", "The Roadless Country", 60, 1.25, [[DH, G], [DH, DH, G]], "road",
      card("The Roadless Country", "dusk", "No road, no path, no village. Only jungle, rivers to wade and Reyn's nose for the way. Tlachi cuts the vines; the vines cut back."))

stage("8-5", "The Foothills", 61, 1.25, [[W, W], [W, SD]], "road",
      card("The Foothills", "dawn", "The trees thin. The air turns cold and thin, and every breath counts. Ahead, mountains climb into the clouds."))

stage("8-6", "Wayra's Camp", 61, 1.0, [], "",
      ("Wayra's Camp", "camp", [
          ("N", "The great road at last: wide stone steps cut into the mountainside, and across the valley below it, an army. Thousands of tents, red-and-white banners, cooking fires. Soldiers in checked tunics stop the crew at spear-point and march them to the biggest tent."),
          ("N", "Inside, a young puma in a general's feathered cap stands over a map. Beside him, a huge armoured mastiff with a scarred muzzle. And at the back of the tent, putting on his gloves as if he is just leaving, a great bull in black and silver, horns capped with steel. At his shoulder stands a slim grey mockingbird."),
          ("N", "Tezca stops dead."),
          ("S", "Neli", None, "Prince Tezca. My lord said we would meet you somewhere unexpected. This is Lord Aldent, of the Sable Crown."),
          ("N", "The bull speaks in his own tongue, slow and deep. Tezca knows that voice: Neli used it across the water at Chalchapan. A beat behind him, Neli gives his words in theirs."),
          ("S", "Aldent", None, "The boy with my stones. Mateo tells me you read old walls."),
          ("S", "tezca_prince", "angry", "They aren't your stones."),
          ("S", "Aldent", None, "Everything is mine eventually, prince. I am only early."),
          ("S", "tezca_prince", "angry", "You chained a warrior to a lord's wrist. A panther in a cellar. A prince in a harbour."),
          ("S", "Aldent", None, "And they served. Which is more than most men do."),
          ("N", "He looks Tezca over, slowly, the way a buyer looks over a horse. When he speaks again his voice is warm."),
          ("S", "Aldent", "happy", "Look at you. Fifteen, and you have crossed half the world, freed my servants, turned a king's own heir against him. I could use a prince like that. Come with me. I will give you more than a lake. I will give you a crown that reaches the sea."),
          ("C", "tezca_prince", [("Tezca, don't answer him.", "I wasn't going to."), ("Tell him no.", "No.")]),
          ("N", "The warmth goes out of the bull's face all at once. His voice does not rise."),
          ("S", "Aldent", "serious", "Then hear my other offer. Give me the stones, all of them, and your father keeps his lake. Refuse, and I will take them from his hands. And the hands too."),
          ("N", "Neli's voice catches on the last words. She says them anyway."),
          ("N", "Aldent finishes with his gloves."),
          ("S", "Aldent", None, "I have priests to visit in the north. Leoncio."),
          ("N", "The mastiff straightens."),
          ("S", "Aldent", None, "The boy is your share."),
          ("N", "He walks out past them. Neli follows. At the tent flap she pauses, as if she might look back at Tezca. She doesn't."),
          ("N", "The young puma has watched all of it with his arms folded."),
          ("S", "Wayra", None, "I don't know who you are, little prince, and I don't care. I am Wayra, and in a few days I take my brother's capital. Stay out of my way."),
          ("S", "Leoncio", None, "Let them go, general. The mountains are dangerous at night."),
          ("N", "The mastiff grins. It is not a nice grin."),
      ]))

stage("8-7", "Leoncio's Hounds", 62, 1.25, [[IH, IH], [IH, IH, HD]], "",
      card("Leoncio's Hounds", "night", "The mountains are dangerous at night. Armoured war-hounds come out of the dark on the road below the camp, steel collars stamped with an iron boot: the same mark as on the steel crates in Tlaxcatlan and Chalchapan. The mark of the Ironshod Company."))

stage("8-8", "Kusi", 62, 1.0, [], "",
      ("Kusi", "dawn", [
          ("N", "Dawn on the great road. The crew is bandaging bites when a tall llama in a red-and-cream tunic comes running down the steps, a long knotted cord swinging from his belt, and nearly runs straight into Tlachi."),
          ("S", "kusi", "surprised", "Sorry! Sorry. Morning! Was that the hounds? That was the hounds. I heard them from the third bridge. You're not from the army. You're not from the capital. You're not from anywhere I know, and I know everywhere the road goes."),
          ("S", "tezca_prince", None, "We're from Tonatitlan. In the north."),
          ("S", "kusi", "happy", "North of the north? Wonderful. Kusi. I run the road. Messages, mostly. Sometimes soup. I'm carrying a cord for the king from the general, which I shouldn't tell you, so I haven't."),
          ("S", "reyn", None, "He talks a lot."),
          ("S", "kusi", "happy", "I do! It saves time. Where are you going?"),
          ("S", "tezca_prince", "serious", "The capital. To King Rumi."),
          ("S", "kusi", "happy", "Then you need me. Left at the third bridge, right at the singing rock. I could run it asleep. You can't. You'd fall off something."),
          ("S", "hector", "serious", "And why would you help us?"),
          ("N", "Kusi looks back up the road toward the army camp, and for a moment he isn't smiling."),
          ("S", "kusi", "serious", "Because the two brothers are about to fight over a crown, and the war-hound is in both their ears, and nobody listens to runners. Maybe they'll listen to a prince."),
          ("C", "kusi", [("Welcome aboard, Kusi.", "Aboard! Like a boat! I've never been on a boat. Tell me everything."),
                         ("Can you fight?", "I can tie a knot that closes a wound. That's better.")]),
      ]))

stage("8-9", "The Great Road", 63, 1.25, [[W, NM], [W, NM, NM]], "",
      card("The Great Road", "sky", "Stone steps cut up the mountainsides, carved terraces of maize and potatoes falling away below. Kusi tells them about every single step. Something up ahead has been eating the llama herds."))

stage("8-10", "The Rope Bridges", 63, 1.25, [[C, C], [C, SD]], "",
      card("The Rope Bridges", "sky", "Bridges of woven grass rope sway over gorges so deep the river is a thread. Tlachi crosses with his eyes shut. Kusi crosses at a run, talking."))

stage("8-11", "The Way Stations", 64, 1.3, [[IH, HD], [IH, IH, HD]], "",
      card("The Way Stations", "dusk", "The runners' rest houses along the road should be full of runners. They are full of Leoncio's hounds instead."))

stage("8-12", "Rumi's Capital", 64, 1.3, [[IW, IW], [IW, IW, IW]], "",
      ("Rumi's Capital", "sky", [
          ("N", "The road climbs over a pass, and there it is: a city of fitted stone on a mountaintop, so high the clouds drift through its streets. Gold on the temple walls. A great sun disc over the palace gate."),
          ("S", "tezca_prince", "awe", "It's the mural. It's exactly the mural."),
          ("N", "At the palace gate, warriors in red-and-white checked tunics level spears and slings."),
          ("S", "kusi", "happy", "Runner of the road! Message for the king, and visitors from the north. Friends!"),
          ("N", "A voice from the gate tower above, proud and cold."),
          ("S", "Rumi", None, "Friends of my brother, you mean. Spies with a runner for a guide. Take them."),
          ("S", "kusi", "surprised", "Your Majesty, no, I swear on my cord..."),
          ("S", "Rumi", None, "Take them!"),
      ]),
      ("Rumi's Capital", "sky", [
          ("S", "hector", "serious", "We didn't come here to fight his guards."),
          ("S", "tezca_prince", "serious", "Then we'll have to get close enough to talk to him."),
      ]))

stage("8-13", "The Palace Guards", 65, 1.3, [[IW, IW], [IW, IW, IW]], "",
      card("The Palace Guards", "palace", "Up through the palace terraces, past fountains fed by mountain snow. The guards fall back, and fall back, toward the throne room, where something waits that isn't a guard."))

stage("8-14", "Boss: Caelum (freed)", 65, 1.35, [[CA]], "",
      ("Boss: Caelum (freed)", "palace", [
          ("N", "The throne room. On a stone seat sits an older puma with a fringe of red wool across his brow, the royal tassel, and on his chest, on a disc of gold, a glowing shard. In front of the throne stands a snow leopard in a long dark coat, a slim sword at his hip, silver at his throat. His eyes are empty. A thread of light runs from his chest to the shard on the king's chest."),
          ("S", "Rumi", None, "You see? The stone of the sun called me a champion. He holds my city while my brother marches on it. Champion. Show them."),
          ("N", "The snow leopard bows to the crew, deep and elegant, as if they had just been introduced at a ball."),
          ("S", "caelum", None, "Forgive the rudeness. I'm not quite myself."),
          ("N", "Then he draws."),
          ("S", "kusi", "serious", "The stone on the king. If somebody took it off him..."),
          ("S", "tezca_prince", None, "Can you?"),
          ("S", "kusi", "happy", "I run. Taking things is just running with your hands."),
          ("C", "kusi", [("Kusi, go for the shard!", "Going!"), ("Everyone, hold the leopard!", "Hold him! I'll do the running!")]),
      ]),
      ("Caelum", "palace", [
          ("N", "In the last of the clash, Kusi darts behind the throne, snatches the gold disc off the king's chest and throws it, end over end, to the Weaver. It is warm, and it hums; a thread of light runs from it to the snow leopard, pulled tight like a chain. The Weaver presses the shard to the chain, and it breaks with a sound like a small copper bell."),
          ("N", "The snow leopard blinks. Colour comes back into his eyes. He looks round the throne room, at the clouds drifting past the windows."),
          ("S", "caelum", "sad", "...What a terribly beautiful place to have been a prisoner."),
          ("N", "He looks at Tlachi."),
          ("S", "caelum", "happy", "You must be the honest one. You have the face for it."),
          ("S", "hector", "embarrassed", "I..."),
          ("S", "caelum", None, "Don't lose it."),
          ("N", "Light rises round him like mountain mist, and he fades, still smiling."),
          ("N", "The room goes quiet. The Weaver puts the gold disc in Kusi's hands, and Kusi, very slowly, walks to the throne, kneels, and holds it out to his king."),
          ("S", "kusi", "sad", "Your Majesty. Your stone. I only borrowed it."),
          ("N", "Rumi snatches it back. His paws are shaking."),
          ("S", "Rumi", None, "You come into my city, you take my champion... Guards. All of them. The tower."),
      ]), boss=True)

stage("8-15", "The Cord-Keeper", 66, 1.0, [], "",
      ("The Cord-Keeper", "night", [
          ("N", "Night, in a cell at the top of the cord-keepers' tower. Through the window, thousands of knotted cords hang from the rafters below like a forest of roots. The curtain lifts, and an old condor comes in, bent and slow, a torch in one claw."),
          ("S", "kusi", "surprised", "Master Yupanqui!"),
          ("S", "Yupanqui", None, "Kusi. I taught you to tie knots, not to steal from kings."),
          ("S", "kusi", "embarrassed", "I tied a good one this time."),
          ("N", "The old condor holds the torch up to the Weaver, and goes very still."),
          ("S", "Yupanqui", None, "...There you are."),
          ("S", "tezca_prince", "surprised", "You know the Weaver?"),
          ("S", "Yupanqui", None, "I know what it is. We have a cord about it, older than this city. Look."),
          ("N", "He lifts the torch, and for a moment, in its light, the Weaver can see them too: threads. Thin as spider silk, everywhere. A thread from the Weaver to Tezca. Faint threads running out of the window into the night, north, toward an old teacher, a warrior, a panther, a lion prince, a snow leopard."),
          ("S", "Yupanqui", None, "Every soul called through the Sunwheel is tied to whoever called it. A thread, here, through the heart. The wheel works by pulling on those threads. A cruel hand pulls them tight, and you get a chain."),
          ("S", "hector", "serious", "And the Weaver breaks them."),
          ("S", "Yupanqui", None, "The Weaver is from outside this world. It can see the threads, cut them, and tie them again. That is why chains break in its hands. That is why the ones it frees stay tied to it, and not to the stone. And that is why the old ones called such a person a weaver. We did not name it. It named itself, by what it did."),
          ("C", "Yupanqui", [("I didn't know.", "Now you do. Knowing is a knot too. It holds."),
                             ("What am I, then?", "A pair of hands, outside the cloth. Use them kindly.")]),
          ("S", "tezca_prince", "serious", "Then every hero Aldent chains..."),
          ("S", "Yupanqui", None, "Is a knot someone like you can untie. Yes. Now, the other reason I climbed all these stairs."),
          ("N", "He takes two cords from his robe, knotted in different colours."),
          ("S", "Yupanqui", None, "Runners bring every message in the kingdom through this tower. These two came in the same moon. One from the war-hound to the king: \"Your brother marches to burn your city; take my steel and strike first.\" One from the war-hound to the general: \"Your brother has chained a demon from the sun; take my steel and strike first.\""),
          ("S", "kusi", "surprised", "He's telling them both the same thing."),
          ("S", "Yupanqui", None, "He is telling them both to kill each other. And tomorrow at dawn, both armies meet at the great bridge."),
          ("N", "He lifts a third cord, so old its knots have gone grey."),
          ("S", "Yupanqui", None, "And this. The oldest cord in the tower. Two pieces of the sun came over the sea, long ago. One stayed here, in the mountains. The other went down the rivers, east, to the people of the great rivers. Nobody has run that way in a hundred years."),
          ("S", "tezca_prince", "serious", "Then that's the next one."),
          ("N", "He unknots the cord that ties the bar across the doorway."),
          ("S", "Yupanqui", None, "The king's cord-keeper ties more than messages. Go."),
      ]))

stage("8-16", "Two Armies", 66, 1.35, [[IW, IH], [IW, IH, IW]], "",
      card("Two Armies", "dawn", "Out of the tower before dawn and down the road to the great bridge, against skirmishers from both armies who don't care whose side the strangers are on, and hounds that do."))

stage("8-17", "The Bridge Between Armies", 67, 1.0, [], "",
      ("The Bridge Between Armies", "dawn", [
          ("N", "Dawn. The great bridge: a rope span longer than any they have seen, slung across a gorge full of cloud. On one side, King Rumi's warriors. On the other, Prince Wayra's army. Between them, on the planks, the war-hound Leoncio walks back and forth like a dog between two butchers, waiting."),
          ("N", "Then five figures walk out onto the bridge from the king's side, and stop in the middle."),
          ("S", "Rumi", None, "The spies! Who let them out?"),
          ("S", "Wayra", None, "The little prince. I told you to stay out of my way."),
          ("S", "tezca_prince", "determined", "I'm in your way. Both of you. And I'm not moving until you hear me."),
          ("N", "He holds up the two knotted cords."),
          ("S", "tezca_prince", "serious", "Kusi. Read them."),
          ("N", "Kusi reads them aloud, in a voice that carries down both sides of the gorge. Both messages. Same hound, same steel, same lie."),
          ("N", "Silence on both sides. The two brothers look at each other across the bridge for the first time in years."),
          ("S", "tezca_prince", "serious", "He wants you to fight. A kingdom split in two is easy to swallow. That's all you are to his lord. A meal, in two halves."),
          ("S", "Rumi", None, "...Is it true, brother? That I chained a demon?"),
          ("S", "Wayra", None, "Is it true that I came to burn your city?"),
          ("S", "tezca_prince", "determined", "No. And no. But it'll be true by tonight, if you let it."),
          ("C", "tezca_prince", [("Talk to each other.", "You heard the Weaver. Talk."),
                                 ("Look at the hound.", "Look at him. He's the only one smiling.")]),
          ("N", "On the planks, Leoncio has stopped walking. His grin is gone. His hackles rise."),
          ("S", "Leoncio", None, "Clever little prince. My lord said you were. My share is my share."),
      ]))

stage("8-18", "Boss: Leoncio", 67, 1.4, [[IH, IH], [LE]], "",
      ("Boss: Leoncio", "dawn", [
          ("N", "The mastiff throws back his head and howls, and war-hounds pour onto the bridge from both ends, hitting both armies at once."),
          ("S", "hector", "yelling", "Weaver! Behind me!"),
          ("S", "reyn", "yelling", "The bridge won't hold all of them!"),
          ("C", "hector", [("Stop Leoncio, stop the hounds!", "Together, then!"), ("Hold the bridge!", "Holding!")]),
      ]),
      ("Leoncio", "dawn", [
          ("N", "Afterwards: the mastiff goes down on the planks, his armour split, and the hounds turn tail. Rumi's warriors and Wayra's soldiers, on the same side for the first time, drive them off the bridge together. Leoncio is dragged away in chains. Real ones."),
      ]), boss=True)

stage("8-19", "Peace", 68, 1.0, [], "",
      ("Peace", "palace", [
          ("N", "Noon, in the throne room, with the clouds drifting past the windows. Rumi sits on the stone seat. Wayra stands beside it, not in front of it. They are not quite looking at each other, but they are both in the room."),
          ("S", "Rumi", None, "Our father left one crown and two sons. We have spent three years deciding which of us deserved it."),
          ("S", "Wayra", None, "And neither of us noticed the dog under the table."),
          ("S", "Rumi", None, "I keep the crown. My brother keeps the army. Together, we keep the kingdom."),
          ("N", "He lifts the gold disc from his chest, the shard glowing in it, and holds it out to Tezca."),
          ("S", "Rumi", None, "And this is yours. It brought me a champion and nearly cost me a brother. I think it is safer in the hands of a prince who stands in the middle of bridges."),
          ("S", "tezca_prince", "happy", "Thank you, Great King."),
          ("C", "tezca_prince", [("What did you learn, Tezca?", "My father always says a ruler keeps people safe. I think it's more than that. A ruler keeps people together."),
                                 ("You did well.", "I just stood in the middle. They did the hard part.")]),
          ("S", "Wayra", None, "If you ever need an army, little prince, send a runner. The great road runs both ways."),
          ("S", "kusi", "happy", "I'll run it."),
          ("N", "Everyone looks at him."),
          ("S", "kusi", "happy", "What? I will. And you need a guide home. The fastest way back to the north isn't the way you came. It's down: east, through the cloud forest, to the rivers, and the rivers go to the sea. I've never been. I'd love to."),
          ("S", "reyn", None, "He's coming, isn't he."),
          ("S", "hector", "happy", "He's already packed."),
          ("N", "Kusi holds up a bag. He is."),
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
        st = {"id": sid, "name": name, "chapter": 7, "level": level, "boss": boss,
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
    print("chapter 8 stages:", [s["id"] for s in new_stages])
    print("scenes added:", len(new_scenes), " enemies:", len(ENEMIES))


if __name__ == "__main__":
    main()
