"""The Night of the Weighing, Kemmet's event (Kyle approved the plan and the scenes, 27 Dec 2026; docs "The Night of the
Weighing: event plan" and "... scenes to approve", https://claude.ai/artifact/BMdUhvMnX7cKSdCXqfKmdw).

Writes the event's enemies, fifteen fights with their goals, store, mini-game, texts and scenes into the content file. Safe to
run again: enemy HP and ATK found by the balance fit ("power", "attack") are kept. Run it again when Muse's backdrops are in
(Art/Backgrounds/bg_black_river, bg_two_truths, bg_under_scale .png): the scenes then use them instead of the stand-ins.

    python3 -I Tools/story/weighing.py
"""
import json, os, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT

ART = os.path.join(os.path.dirname(CONTENT), "..", "Art", "Backgrounds")


def bg(key, stand_in):
    return key if os.path.exists(os.path.join(ART, "bg_%s.png" % key)) else stand_in


CITY, RIVER, HALL, BELOW = "night", bg("black_river", "depths"), bg("two_truths", "void"), bg("under_scale", "void")

C, B, G, SG = "cinderbat", "reefjaw", "gloommoth", "sungolem"
V, A, R = "glassfang_viper", "ahuizotl", "cragroller"
HS, SW, OWL, HUNGRY, UNW = "ev_heart_scarab", "ev_scarab_swarm", "ev_obsidian_owl", "ev_hungry_one", "ev_unweighed"

# "art" and "tint" are stand-ins until Muse's pictures are in (Art/Enemies/<id>.png)
ENEMIES = [
    {"id": HS, "name": "Heart Scarab", "element": "solar", "hpMul": 1.0, "atkMul": 0.85, "defMul": 1.05, "speed": 130, "tier": 4, "boss": False,
     "trait": "StealHeart", "traitChance": 1, "traitPower": 0, "art": "reefjaw", "tint": [0.8, 0.65, 0.35],
     "desc": "A fat black-and-gold beetle. It has very tidy feet, and it is carrying something that glows."},
    {"id": SW, "name": "Scarab Swarm", "element": "arcane", "hpMul": 1.5, "atkMul": 1.05, "defMul": 1.0, "speed": 96, "tier": 6, "boss": False,
     "trait": "Scatter", "traitChance": 1, "traitPower": 0.4, "art": "gloommoth", "tint": [0.5, 0.42, 0.32],
     "desc": "A crawling cloud in the shape of a hand. Hit one beetle and the rest don't mind at all."},
    {"id": OWL, "name": "Obsidian Owl", "element": "arcane", "hpMul": 4.6, "atkMul": 1.35, "defMul": 1.0, "speed": 118, "tier": 8, "boss": True,
     "trait": "Gale", "traitChance": 1, "traitPower": 0.45, "art": "ev_quetzal", "cutout": True, "tint": [0.35, 0.35, 0.48], "special": "Wind of Knives",
     "desc": "It keeps the high pass of Mictlan. Its feathers are black volcanic glass, and the wind goes where it looks."},
    {"id": HUNGRY, "name": "The Hungry One", "element": "tide", "hpMul": 6.0, "atkMul": 1.45, "defMul": 1.1, "speed": 92, "tier": 9, "boss": True,
     "trait": "Swallow", "traitChance": 1, "traitPower": 0, "art": "raider_boar", "tint": [0.7, 0.9, 0.6], "special": "One Big Bite",
     "desc": "The Hall's puppy. Part lion, part crocodile, part hippo, all stomach. In the old stories it eats heavy hearts. Mostly it eats sandals."},
    {"id": UNW, "name": "The Unweighed", "element": "arcane", "hpMul": 6.8, "atkMul": 1.4, "defMul": 1.1, "speed": 104, "tier": 10, "boss": True,
     "trait": "Hoard", "traitChance": 1, "traitPower": 0.15, "art": "moth_acolyte", "tint": [0.4, 0.32, 0.5], "special": "After You",
     "desc": "A tall robe of scarabs round nothing at all, holding a heart sewn out of other people's. He never stepped up to the scale."},
]

EVENT = {
    "id": "weighing",
    "name": "The Night of the Weighing",
    "subtitle": "Hearts Lost and Found",
    "desc": "At midnight the whole city turns rude, and Sir Lucien forgets to bow. Somebody is stealing hearts. Kemmet knows the tracks on the wall. They come from home, and he may have left the door open.",
    "startDate": "2027-01-21", "endDate": "", "hero": "kemmet", "background": HALL if HALL != "void" else "night",
    "currencyName": "Heartstone", "currencyIcon": "heartstone",
    "talk": ["Good evening. I'm on holiday. It has been a full day of it.", "Mind the step. It's older than you are. It's older than steps.",
             "The hearts are home. Some of the Hall's old residents would still like a word.", "Next, please. ...No? Nobody? How lovely."],
    "music": "music_depths",
}

STORE_NAMES = {"es_ticket": ("Summon Ticket", "One summon on any banner. Try for Kemmet!")}

MINI = {"name": "Balance the Scales", "kind": "Scales", "seconds": 45,
        "rewards": [{"score": 20, "kind": "EventCurrency", "amount": 200}, {"score": 40, "kind": "Gems", "amount": 200},
                    {"score": 60, "kind": "SummonTicket", "amount": 2}, {"score": 80, "kind": "SummonTicket", "amount": 3}]}

PLACES = {
    "b01": "City Night Clear", "b02": "City Night Clear", "b03": "City Night Clear", "b04": "City Night Clear",
    "b05": "BlackRiver Night Clear", "b06": "BlackRiver Night Clear+Marigold", "b07": "HighPass Night Storm", "b08": "TwoTruths Night Clear+Below",
    "b09": "TwoTruths Night Clear", "b10": "TwoTruths Night Clear+Below", "b11": "TwoTruths Night Clear", "b12": "TwoTruths Night Clear",
    "t1": "HighPass Night Storm", "t2": "BlackRiver Night Clear", "t3": "TwoTruths Night Clear",
}


def fight(mid, name, desc, level, stamina, currency, back, goal, waves, **x):
    return dict({"id": mid, "name": name, "kind": "Trial" if mid[0] == "t" else "Battle", "desc": desc, "level": level, "power": 1.0, "attack": 1.0,
                 "waves": [{"enemies": w} for w in waves], "stamina": stamina, "currency": currency, "bg": back, "intro": "", "goal": goal, "goalReward": 20, "place": PLACES[mid]}, **x)


def story(mid, name, desc, sid):
    return {"id": mid, "name": name, "kind": "Story", "desc": desc, "scene": sid, "stamina": 0, "currency": 0, "waves": []}


MISSIONS = [
    story("s1", "The Empty Pan", "Midnight at the night market. Nobody says good evening.", "ev_weigh_1"),
    fight("b01", "Bad Manners", "Nobody in the market minds about anything, so nobody is minding the stalls. Something else is.", 10, 10, 30, CITY, "element:solar",
          [[C, B], [C, G, C]]),
    fight("b02", "Gold on the Wall", "Small gold feet, running up the plaster. Whatever they steal, you can take back.", 11, 10, 30, CITY, "free:1",
          [[C, HS], [HS, B]]),
    fight("b03", "The Rudest Night", "A whole street is shouting, and none of it is kind. Settle this quickly.", 13, 10, 35, CITY, "rounds:8",
          [[G, C], [HS, B, C]]),
    fight("b04", "Behind the Tavern", "The tracks all end in the same place. One beetle is easy to hit. A thousand need something bigger.", 14, 10, 35, CITY, "skills:4",
          [[HS, B], [SW, HS]]),
    story("s2", "You Left It Open", "A doorway with no wall around it.", "ev_weigh_2"),
    fight("b05", "The Black River", "It makes no sound at all. The things swimming in it do.", 16, 12, 40, RIVER, "elements:3",
          [[A, B], [A, HS, A]]),
    fight("b06", "The Marigold Road", "Somebody planted every one of these. The scarabs are marching straight through them.", 17, 12, 40, RIVER, "free:2",
          [[HS, V], [HS, V, HS]]),
    fight("b07", "The Wind of Knives", "The Obsidian Owl keeps the high pass. Its wind takes your shields. Wait until it lands.", 18, 12, 45, RIVER, "without:DPS",
          [[G, R], [G, OWL, G]]),
    fight("b08", "The Murmuring Dark", "Hundreds of hearts are talking in here, and somebody is still bringing more.", 20, 12, 45, BELOW, "free:3",
          [[HS, SW, HS], [HS, SW, HS]]),
    story("s3", "Two Rings of Copper", "One voice in the dark is reading out a menu.", "ev_weigh_3"),
    fight("b09", "The Hungry One", "The Hall's puppy hasn't been walked since Kemmet left. Hurt it, and it gives back whoever it swallowed.", 21, 15, 50, HALL, "heroes:4",
          [[SG, G], [HS, HUNGRY, HS]]),
    fight("b10", "Every Voice at Once", "They're running with her. Follow the voice.", 23, 15, 50, BELOW, "ults:2",
          [[HS, SW], [SW, HS, SW]], outro="ev_weigh_4"),
    fight("b11", "The Long Counter", "Forty-two judges used to sit along here. Now it's only you, and a great many legs.", 24, 15, 55, HALL, "health:50",
          [[SG, G], [SW, SG, HS]]),
    fight("b12", "The Unweighed", "He is stronger for every heart he holds. Beat the scarabs that carry them, and he's only frightened.", 26, 15, 55, HALL, "hero:kesh",
          [[SW, G], [HS, HS, UNW, HS]], intro="ev_weigh_5", outro="ev_weigh_6", loans=["kesh"]),
    fight("t1", "Trial of the Wind", "The Owl has told a friend about you.", 32, 20, 100, RIVER, "rounds:14",
          [[R, G], [OWL, OWL]], tickets=3),
    fight("t2", "Trial of the Hungry One", "It followed you to the river. It has brought your sandal, and it would like the other one.", 40, 25, 120, RIVER, "without:Healer",
          [[A, A], [A, HUNGRY, A]], tickets=3),
    fight("t3", "Trial of the Scale", "Kemmet remembers how strong the fear was. He would like to face it from the front, this time.", 48, 30, 150, HALL, "hero:kemmet",
          [[SW, SG], [HS, HS, UNW, HS]], tickets=4, loans=["kemmet"]),
]

T, P, H = "tezca_prince", "pip", "hector"   # Tezca, Tochin, Tlachi
K, X, L = "kemmet", "kesh", "lucien"
MA, U, VOICE = "Kesh's mother", "The Unweighed", "The voice"

SCENES = [
    ("ev_weigh_1", "The Empty Pan", CITY, [
        ("N", "The night market, close to midnight. It ought to be loud. Tonight nobody is haggling. Nobody is singing. The old potter is standing in front of his own stall, looking at his pots as if somebody else had made them."),
        ("S", T, "happy", "Good evening! It's a lovely one!"),
        ("N", "The potter looks at him, says \"Is it?\", and turns his back."),
        ("S", T, "surprised", "...He gave me a bird whistle when I was four. He's never not said good evening."),
        ("S", P, "sad", "The honey lady told me I was in the way. I wasn't even near her!"),
        ("N", "Sir Lucien comes down the middle of the street. He passes the potter's dog. He passes the moon. He passes all of you, and he doesn't bow once."),
        ("S", T, "happy", "Sir Lucien! Have you had supper?"),
        ("S", L, None, "I have eaten. It was adequate."),
        ("S", P, "frightened", "He didn't bow. He didn't BOW."),
        ("S", T, "frightened", "Is he ill? Is he dying?"),
        ("S", K, None, "Neither. Forgive the hour."),
        ("N", "Kemmet has been standing beside you for some time. He puts one long dark hand flat on Lucien's breastplate, and listens. Lucien lets him, without any interest at all."),
        ("S", K, "serious", "There's nothing in there."),
        ("S", T, "surprised", "Nothing?"),
        ("S", K, "sad", "No heart. He can walk, and eat, and call soup adequate. He simply can't mind about anything. Somebody has taken it. Quite neatly."),
        ("C", K, [("Can you put it back?", "I can if I have it. I don't have it. That's rather the trouble with this one."),
                  ("Who steals a heart?", "In a thousand years, nobody. I find that I'm offended.")]),
        ("X", L),
        ("N", "He bends, and looks at the wall by the tavern. A line of tiny gold scratches runs along the plaster, up over the beam, and into the dark."),
        ("S", K, "surprised", "Oh dear. Those are from home."),
        ("S", X, None, "Scarab tracks. Dung beetles with ideas. Hundreds of them, all walking the same way. That's not natural."),
        ("N", "Kesh is sitting on the tavern roof. He looks as though he's been there all evening."),
        ("S", X, "serious", "I was only passing."),
        ("S", P, "confused", "You're on a roof."),
        ("S", X, None, "I was passing OVER."),
        ("S", K, None, "I was on holiday."),
        ("S", T, "determined", "Not any more. Sorry. Which way did they go?"),
    ]),
    ("ev_weigh_2", "You Left It Open", CITY, [
        ("N", "Behind the tavern, between the water jars and the wall, stands a doorway. It isn't in the wall. It isn't in anything. Cold air is coming out of it, and it smells of rain on stone."),
        ("S", X, None, "That's your door."),
        ("S", K, "embarrassed", "Yes."),
        ("S", X, None, "It's open."),
        ("S", K, "embarrassed", "Yes. I was rather excited about the holiday."),
        ("S", H, "serious", "How long has it been standing open?"),
        ("S", K, None, "Since I arrived. I did mean to go back and check. One always thinks that one's closed it."),
        ("N", "Through the doorway, a river goes by without a sound. It's perfectly black. On the near bank there are reeds. On the far bank, for as far as anyone can see, there are marigolds."),
        ("S", K, "confused", "The reeds are mine. I haven't got any marigolds."),
        ("N", "Tezca has gone very quiet."),
        ("S", T, "awe", "I know that river. Everybody's grandmother knows that river. That's Mictlan. That's where our people go."),
        ("S", K, "surprised", "Yours, and mine. Side by side, with the door open between them. Oh, I have been careless."),
        ("S", P, "frightened", "You need a dog to get across. It's in all the stories. A dog swims over, and you hold on."),
        ("N", "Everybody looks at Tlachi."),
        ("S", H, "serious", "I am a wolf."),
        ("S", P, "teary", "Please?"),
        ("S", H, "sad", "...For one river."),
        ("S", K, None, "One moment. It isn't made for the living. I shall have to hold it for you, or you'll walk straight out the other side, and be behind a tavern."),
        ("BG", RIVER),
        ("N", "By then you have already gone through. The river's cold around your ankles. You turn round, and they're all staring at you."),
        ("S", K, "surprised", "...Most people need me to hold the door. You didn't."),
        ("C", K, [("Was I not supposed to?", "You weren't supposed to be able to. It's a different thing. I shall think about it later, with a cup."),
                  ("It was open.", "Yes. It was. That has never once been enough.")]),
        ("S", X, "happy", "Weaver walks into the land of the dead by accident. Of course he does. Hold the door, old man. I'm not getting my tail wet for nothing."),
    ]),
    ("ev_weigh_3", "Two Rings of Copper", BELOW, [
        ("N", "The marigold road ends at a wall, and under the wall there's a gap, and under the gap it's dark. It isn't quiet, though. Something is murmuring in there, very softly, in every language there is."),
        ("S", P, "awe", "Is that... people?"),
        ("S", K, "sad", "Hearts. They talk, if you leave them alone together. There must be hundreds."),
        ("N", "They're piled against the wall like fruit, each one glowing a little. One is complaining about its knees. One is singing. One says \"How gracious! How gracious!\" to nobody."),
        ("S", T, "happy", "That's Sir Lucien!"),
        ("S", K, None, "Yes. Don't pick him up yet, he'll want to do a verse. ...Some of these are yours, and some of them are mine. He's taken from both roads."),
        ("N", "Tezca stands looking at the hearts. He takes a while to ask."),
        ("S", T, "sad", "Kemmet? All those people you weighed. Did you ever weigh my mother?"),
        ("S", K, "surprised", "No. ...No, Prince. She'd have gone by your road. Past the marigolds, and up."),
        ("S", T, "teary", "Is it a good road?"),
        ("S", K, "sad", "I only ever saw the end of mine. But I saw a great many flowers on yours. Somebody put them there. I don't think that people plant flowers on a bad road."),
        ("S", T, "happy", "...No. They don't."),
        ("C", T, [("(Put a hand on his shoulder.)", "I'm all right. I'm all right. ...Leave it there, though."),
                  ("She'd have liked the marigolds.", "She'd have picked them ALL. Father says so.")]),
        ("N", "Kesh has wandered off along the wall, flicking at the dark with one claw."),
        ("S", X, None, "Two hundred hearts, and not one of them has anything worth stealing. Aches. Regrets. Someone's recipe for..."),
        ("N", "He stops."),
        ("S", VOICE, None, "Bean stew, two rings of copper. Bread, one. Onions, free if you're crying already."),
        ("N", "Kesh doesn't move. His ears have gone up, all the way, like a kitten's."),
        ("S", VOICE, None, "Honey beer, three. Or two if you'll sing."),
        ("S", P, "confused", "Kesh? Do you know that one?"),
        ("S", X, "serious", "...Nobody say anything. Nobody say ANYTHING."),
        ("X", VOICE),
        ("N", "The voice moves. It's going away, deeper in, along with a long dry rustle of legs. And Kesh, who has never in his life run towards trouble, runs."),
    ]),
    ("ev_weigh_4", "The Thumbprint", BELOW, [
        ("N", "The last of the scarabs scatter. What they were carrying rolls to a stop against Kesh's foot. It's smaller than the others, and warmer, and it hasn't stopped talking."),
        ("S", VOICE, None, "...and you, with the barge, you still owe me an onion..."),
        ("S", X, "sad", "That's her. That's my mother."),
        ("X", VOICE),
        ("N", "He crouches down. He doesn't touch it. In the soft light, there's a mark on one side of the heart: a small, smooth oval, pressed into it in gold."),
        ("S", X, "confused", "What's that? What is that on her? Somebody's MARKED her."),
        ("N", "Nobody answers. Kemmet has stopped a few steps away. He's looking at his own right hand."),
        ("S", K, "sad", "She had a beer-house, by the river. She came in talking."),
        ("N", "Kesh stands up very slowly."),
        ("S", K, "sad", "She ought to have gone straight through. But there was one thing in it, like a stone in a shoe. Her boy had gone off to learn a trade, and nobody knew where to send word. And the pan went down."),
        ("S", X, "serious", "Down. What's down? What happens when it's down?"),
        ("S", K, None, "What sinks is lost. It's the rule. I have never broken it."),
        ("N", "He holds up his thumb. It's the same small, smooth oval."),
        ("S", K, "embarrassed", "Once."),
        ("S", X, "angry", "You cheated."),
        ("S", K, None, "Yes."),
        ("S", X, "angry", "You. The judge. You put your thumb on the..."),
        ("S", K, None, "Yes."),
        ("N", "He's furious. It lasts for about four seconds. You can see him looking for the rest of it, and not finding any."),
        ("S", X, "sad", "...For her."),
        ("S", K, "sad", "I've never told anybody. I'm not sorry. I've tried to be, on slow nights."),
        ("N", "It's a long time before Kesh says anything."),
        ("S", X, "sad", "Did she... did she say anything? When she came through?"),
        ("S", K, "happy", "She asked me if I was eating properly. Then she told me to put a shawl on."),
        ("N", "Kesh makes a noise. It might be a laugh. He puts his arm across his eyes, and leaves it there."),
        ("S", X, "sad", "That's her."),
        ("CB", X, [("(Stand next to him.)", [("S", X, "sad", "Don't look at me. Look at the wall. It's a good wall.")]),
                   ("You were the boy.", [("S", K, "sad", "I did wonder about the boy. I hoped he was loud.")])]),
        ("N", "There's a rustle, like dry leaves in a jar. The gold mark flares. Out of the dark comes a long black sleeve of scarabs, and it closes round the heart, and pulls."),
        ("S", X, "angry", "NO! Not twice!"),
        ("S", K, "serious", "He wants that one more than all the rest. She's the only heart that ever sank, and got through anyway. ...Oh. Oh, I know who this is."),
    ]),
    ("ev_weigh_5", "The One Who Never Stepped Up", HALL, [
        ("N", "The Hall is so big that it has its own weather. Black columns go up and don't come back. In the middle stands the great scale, twice as tall as the palace gate. One pan holds a feather. The other pan is empty."),
        ("N", "Between the columns, somebody is waiting. He's very tall. He's made of scarabs, thousands of them, all moving, in the shape of a robe. There's nobody inside it. Where a chest would be, he's holding something together with both sleeves: a big, lumpy, golden heart, sewn out of pieces of other people's."),
        ("S", P, "frightened", "He hasn't got a face."),
        ("S", K, "sad", "He had one. I remember it. I remember everybody."),
        ("N", "The robe turns towards him, and all the small legs go still."),
        ("S", K, None, "It was a busy night. There was a long line, and he was in it. When it came to his turn, he said, \"After you,\" to the woman behind him. And then again. And again. By morning the line was gone, and so was he."),
        ("X", P),
        ("S", U, None, "It would have sunk."),
        ("S", T, "sad", "You don't know that."),
        ("S", U, None, "I heard them go down. I was under the floor. I heard every one."),
        ("N", "Kemmet doesn't answer. He looks as if somebody has set something heavy down on his chest."),
        ("S", K, "sad", "Under the floor. All this time. You only had to knock."),
        ("S", U, None, "Now I have made one that will pass. Light things. Only light things. A knight's manners. A potter's whistle. A mother who got through."),
        ("S", X, "angry", "She's not a PATCH."),
        ("N", "Kesh's hand has gone to his darts. Kemmet puts his own hand over it, very gently, and steps in front."),
        ("S", K, None, "Would you like to try it? The pan's empty. There's nobody behind you. You may take as long as you want."),
        ("N", "The robe sways towards the scale. One sleeve comes up. For a moment, you truly think that he will."),
        ("S", U, None, "...After you."),
        ("N", "And every scarab in the Hall opens its wings."),
        ("C", K, [("Kemmet, get back!", "No, I think I'll stay in front. I ought to have done it the first time."),
                  ("He's just frightened.", "Yes. So was everybody. Most of them held my sleeve.")]),
        ("S", X, "serious", "Fine. We knock him over first, and THEN we're kind. I'm flexible."),
    ]),
    ("ev_weigh_6", "The Weighing", HALL, [
        ("N", "The golden heart comes apart at the seams. The pieces go up like sparks off a fire, and every one of them knows its own way home."),
        ("N", "One goes straight into Sir Lucien, who has been standing by a column, looking bored."),
        ("S", L, "surprised", "I say. I SAY. What a magnificent pillar."),
        ("N", "He bows to the pillar. He bows to the scale. He bows to Tochin, twice, and there are tears running into his fur."),
        ("S", L, "embarrassed", "I told the innkeeper that her soup was ADEQUATE. I must go to her at once. I must take flowers."),
        ("X", L),
        ("N", "When the light has gone, there's hardly anything left in the middle of the floor. A few tired scarabs. A thread of shadow, trying to be small. It creeps towards the dark under the scale."),
        ("S", MA, None, "And where are you going? Sit down. Look at you. You're thin as a paddle."),
        ("N", "The last heart hasn't gone anywhere. It's hanging in the air at about the height of a counter, and in its light you can nearly see her: a shawl, a pair of tufted ears, two hands on two hips."),
        ("S", U, None, "I..."),
        ("S", MA, None, "Who's been feeding you? Nobody. I can tell. How long have you been under that floor? In this draught! Come here. Up you get. It's only a scale, love. I've got a worse one for onions."),
        ("S", U, None, "It will sink."),
        ("S", MA, None, "Then it sinks, and we'll have a word with the management. I know him. He's soft."),
        ("S", K, "embarrassed", "I am standing right here."),
        ("N", "The shadow steps up. It takes a very long time. It holds on to Kemmet's sleeve, and Kemmet lets it. The great beam creaks, and starts to move."),
        ("N", "The pan goes down. It goes down slowly, and it doesn't stop, until it touches the floor. The sound is very small, in a Hall that size."),
        ("S", U, None, "...I knew."),
        ("N", "Nobody says anything. Kemmet is looking at the pan. He has looked at a great many like it."),
        ("S", K, "sad", "What sinks is..."),
        ("N", "He doesn't finish."),
        ("S", T, "determined", "Ours doesn't weigh you."),
        ("S", K, "confused", "I beg your pardon?"),
        ("S", T, "determined", "Our road. Nobody weighs you. It's long, and it's cold, and you walk it. And you put things down on the way. My grandmother said that everybody gets there light in the end. It just takes some people longer."),
        ("N", "Through the great door, across the black river, the marigolds are moving in the wind."),
        ("S", K, "awe", "You put things down. ...I never thought of that. In all this time. I only ever asked how heavy they were."),
        ("S", U, None, "How long is it?"),
        ("S", T, "happy", "Four years. You'll need a dog."),
        ("N", "Everybody looks at Tlachi."),
        ("S", H, "sad", "...One more river."),
        ("BG", RIVER),
        ("N", "Tlachi wades in. The shadow holds on to the fur at his neck with both hands. On the far bank it stands for a while, among the flowers. Then it takes something out of its sleeve, too small to see from here, and puts it down by the side of the road. And it goes on walking, a little straighter."),
        ("N", "Kemmet watches until there's nothing left to see but orange."),
        ("S", K, "happy", "...Next, please."),
        ("BG", HALL),
        ("S", MA, None, "There. That wasn't so bad. ...Now, then. YOU."),
        ("N", "Kesh is standing with his weight on one foot, as if he were twelve years old and had just come in late."),
        ("S", X, "sad", "Hello, Mama."),
        ("S", MA, None, "You've got thin."),
        ("S", X, "surprised", "I have NOT got thin!"),
        ("S", MA, None, "What are they charging for an onion, where you are?"),
        ("S", X, "serious", "...Three beans."),
        ("S", MA, None, "THREE? For ONE? And you PAY it?"),
        ("S", X, "angry", "It's a different market! There's transport! You can't just walk in and..."),
        ("S", MA, None, "I'd have had it for one, and a carrot."),
        ("S", X, "angry", "They haven't GOT carrots!"),
        ("X", MA),
        ("N", "They walk to the far door together, arguing. It's a long Hall. They argue the whole way. Neither of them says goodbye. She tells him that he's holding his shoulders wrong. He tells her that nobody asked. The door opens, and it's all light, and she goes in still talking."),
        ("N", "Kesh stands there with his mouth open, in the middle of a word. Then he shuts it."),
        ("S", X, "happy", "...She let me have the last one. She NEVER does that."),
        ("C", X, [("(Say nothing. Stay with him.)", "...Yeah. All right. A bit longer."),
                  ("What was the last word?", "Onion. It was \"onion\". Don't you dare laugh. ...Go on, then.")]),
        ("BG", "dawn"),
        ("N", "Behind the tavern, the sky's going grey. The doorway stands among the water jars. On one side of it, the Hall. On the other side, somebody's turkey, waking up."),
        ("S", T, "sad", "It has to be shut, doesn't it? Properly, this time."),
        ("S", K, None, "Yes. Somebody ought to be on the inside, to see to the lock. It's always been me."),
        ("N", "He has one foot on each side. He looks back at the great empty Hall. He looks at Kesh, who is pretending to examine a jar."),
        ("S", X, None, "I'm making stew. It's a big pot. I don't know how to make a small one. That's all. I'm just saying what size the pot is."),
        ("S", K, "surprised", "...It turns out that there's a handle on this side, too. I never thought to look."),
        ("N", "He steps through, and pulls the door shut behind him. It closes with a very small click. Where it stood, there's one marigold, growing out of the plaster."),
        ("S", K, "happy", "There. Now. What does one do on the second day of a holiday?"),
        ("S", X, "happy", "Peel."),
    ]),
]


def main():
    raw = open(CONTENT, encoding="utf-8").read(); d = json.loads(raw)
    ids = {e["id"] for e in ENEMIES}
    d["enemies"] = [e for e in d["enemies"] if e["id"] not in ids]
    at = next(i for i, e in enumerate(d["enemies"]) if e["id"] == "ev_golem")
    d["enemies"][at:at] = ENEMIES
    fest = next(e for e in d["events"] if e["id"] == "dawnfeather")
    was = next((e for e in d["events"] if e["id"] == EVENT["id"]), None)
    old = {m["id"]: m for m in was["missions"]} if was else {}
    for m in MISSIONS:
        for k in ("power", "attack"):
            if k in old.get(m["id"], {}): m[k] = old[m["id"]][k]
    # the same goods at the same prices as the festival's store, under ids of their own
    store = []
    for s in fest["store"]:
        name, desc = STORE_NAMES.get(s["id"], (s["name"], s["desc"]))
        store.append({**s, "id": "ws_" + s["id"][3:], "name": name, "desc": desc})
    music = EVENT.pop("music")
    ev = {**EVENT, "missions": MISSIONS, "store": store, "minigame": MINI, "music": music}
    if was: d["events"][d["events"].index(was)] = ev
    else: d["events"].append(ev)
    new = {sid: scene(sid, title, back, script) for sid, title, back, script in SCENES}
    out = [new.pop(s["id"], s) for s in d["stories"]]
    i = next(i for i, s in enumerate(out) if s["id"] == "ev_dawn_finale") + 1
    out[i:i] = new.values()
    d["stories"] = out
    open(CONTENT, "w", encoding="utf-8").write(json.dumps(d, ensure_ascii=False, indent=1) + ("\n" if raw.endswith("\n") else ""))
    print("The Weighing:", len(MISSIONS), "missions,", len(SCENES), "scenes")


if __name__ == "__main__":
    main()
