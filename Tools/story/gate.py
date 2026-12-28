"""The Gate That Knocks, Lin's event (Kyle approved the plan and the scenes, 27 Dec 2026; docs "The Gate That Knocks: event
plan" https://claude.ai/artifact/FZPVH2vh5fxEos7SgavCs3 and "... scenes to approve" https://claude.ai/artifact/65NzhA3SGp9Bek7x2UESH6).

Works like weighing.py: safe to run again, fitted HP and ATK are kept, and Muse's backdrops (bg_north_gate, bg_burned_street,
bg_gate_morning) take over from the stand-ins once they are in Art/Backgrounds.

    python3 -I Tools/story/gate.py
"""
import json, os, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT
from weighing import bg, story

GATE, TOWN, MORNING, FOREST = bg("north_gate", "night"), bg("burned_street", "void"), bg("gate_morning", "dawn"), bg("cloud_forest", "night")

G, V, R, W = "gloommoth", "glassfang_viper", "cragroller", "direwolf"
BAT, PAPER, LION, VOICE, KEEP = "ev_mist_bat", "ev_paper_soldier", "ev_stone_lion", "ev_lords_voice", "ev_gatekeeper"

# "art" and "tint" are stand-ins until Muse's pictures are in (Art/Enemies/<id>.png)
ENEMIES = [
    {"id": BAT, "name": "Mist Bat", "element": "tide", "hpMul": 0.95, "atkMul": 1.0, "defMul": 0.95, "speed": 124, "tier": 4, "boss": False,
     "trait": "Veil", "traitChance": 1, "traitPower": 0, "art": "cinderbat", "tint": [0.75, 0.82, 0.9],
     "desc": "A big soft bat with wings like torn cloud. You mostly notice it when it has already gone past."},
    {"id": PAPER, "name": "Paper Soldier", "element": "verdant", "hpMul": 1.1, "atkMul": 1.1, "defMul": 0.95, "speed": 104, "tier": 6, "boss": False,
     "trait": "Refold", "traitChance": 1, "traitPower": 0, "art": "ironshod_soldier", "tint": [1.0, 0.95, 0.85],
     "desc": "A guard folded out of stiff paper, with his armour painted on. He's very brave, for something you could post."},
    {"id": LION, "name": "Stone Lion", "element": "solar", "hpMul": 1.9, "atkMul": 1.15, "defMul": 1.15, "speed": 84, "tier": 7, "boss": False,
     "trait": "Pair", "traitChance": 1, "traitPower": 0, "art": "sungolem", "tint": [0.68, 0.72, 0.72],
     "desc": "One of two. They've sat on either side of the same step for four hundred years, and they've never had an argument."},
    {"id": VOICE, "name": "The Lord's Voice", "element": "ember", "hpMul": 6.4, "atkMul": 1.35, "defMul": 1.1, "speed": 98, "tier": 9, "boss": True,
     "trait": "Orders", "traitChance": 1, "traitPower": 0.55, "art": "moth_acolyte", "tint": [0.85, 0.35, 0.35], "special": "Kneel",
     "desc": "A great robe, a great drum, and nobody inside. Four hundred soldiers did whatever it said."},
    {"id": KEEP, "name": "The Gatekeeper", "element": "verdant", "hpMul": 6.0, "atkMul": 1.4, "defMul": 1.1, "speed": 116, "tier": 10, "boss": True,
     "trait": "Straight", "traitChance": 1, "traitPower": 0.5, "special": "Perfect Form",
     "desc": "Lin at twenty-three. He has his orders, a new robe, and the straightest back in the province."},
]

EVENT = {
    "id": "gate",
    "name": "The Gate That Knocks",
    "subtitle": "Is It Morning Yet?",
    "desc": "For three nights there has been mist on the lake. Now a shut gate stands on the causeway, with no wall on either side, and somebody behind it is knocking. The city has brought soup. Lin asks you, very politely, not to answer it.",
    "startDate": "2027-03-18", "endDate": "", "hero": "lin", "background": GATE,
    "currencyName": "Willow Leaf", "currencyIcon": "willowleaf",
    "talk": ["You came. I'd hoped that you wouldn't. I'm glad that you did.", "The path goes up. Mind the ninth step. It has always been loose.",
             "They're home. There are still some things in the mist that haven't been told.", "It's quiet. Listen. ...No. Nothing at all. Good."],
}
MUSIC = "music_starlit"

# three levels (Kyle, 28 Dec 2026; OneCutGame.Levels): a prize for lasting until first light, and one for enough perfect cuts as well
MINI = {"name": "One Cut", "kind": "OneCut", "seconds": 40, "rewards": [
    {"level": 1, "kind": "EventCurrency", "amount": 200}, {"level": 1, "clean": True, "kind": "Gems", "amount": 50},
    {"level": 2, "kind": "Gems", "amount": 150}, {"level": 2, "clean": True, "kind": "SummonTicket", "amount": 1},
    {"level": 3, "kind": "SummonTicket", "amount": 1}, {"level": 3, "clean": True, "kind": "SummonTicket", "amount": 3}]}

OUT, IN, CLOUD = "NorthGate Night Mist", "NorthGate Night Smoke+Inside", "CloudForest Night Mist"
PLACES = {"b01": "Causeway Night Mist", "b02": "City Night Mist", "b03": "Causeway Night Mist", "b04": OUT, "b05": CLOUD, "b06": CLOUD, "b07": CLOUD, "b08": OUT,
          "b09": IN, "b10": IN, "b11": IN, "b12": OUT, "t1": "CloudForest Dawn Mist", "t2": IN, "t3": OUT}


def fight(mid, name, desc, level, stamina, currency, back, goal, waves, **x):
    return dict({"id": mid, "name": name, "kind": "Trial" if mid[0] == "t" else "Battle", "desc": desc, "level": level, "power": 1.0, "attack": 1.0,
                 "waves": [{"enemies": w} for w in waves], "stamina": stamina, "currency": currency, "bg": back, "intro": "", "goal": goal, "goalReward": 20, "place": PLACES[mid]}, **x)


MISSIONS = [
    story("s1", "Somebody's Knocking", "Three knocks, and a wait. Three knocks, and a wait.", "ev_gate_1"),
    fight("b01", "Something on the Causeway", "You can hear wings. You can't see any. Keep them out of the soup.", 12, 10, 30, GATE, "element:verdant",
          [[BAT, G], [BAT, G, BAT]]),
    fight("b02", "Wings in the White", "The mist has got into the streets, and so have they. The first swing always seems to miss.", 13, 10, 30, "night", "rounds:8",
          [[BAT, W], [BAT, BAT, G]]),
    fight("b03", "Paper Soldiers", "The gate has guards. They're folded very neatly. If one falls down, watch it.", 15, 10, 35, GATE, "folds:none",
          [[PAPER, BAT], [PAPER, PAPER]]),
    fight("b04", "The Guard", "He has Lin's face, and Lin's sword. Lin says that he'd rather do this alone.", 16, 10, 35, GATE, "health:50",
          [[KEEP]], soloHero="lin", winAt=0.5),
    story("s2", "The Straightest Back in the Province", "He only says one thing. He says it very well.", "ev_gate_2"),
    fight("b05", "The Path That Wasn't There", "There were never any mountains behind the causeway. Go up.", 18, 12, 40, FOREST, "without:Tank",
          [[V, BAT], [BAT, PAPER, V]]),
    fight("b06", "Two Stone Lions", "They've always done everything together. It would be kinder to let them.", 19, 12, 40, FOREST, "lions:together",
          [[PAPER, BAT], [LION, LION]]),
    fight("b07", "The Hunting Party", "The lord wanted this valley for his hunting. Here come the hounds.", 20, 12, 45, FOREST, "elements:3",
          [[W, W], [PAPER, W, PAPER]]),
    fight("b08", "The Guard Again", "All the way up, and over, and down, and here he is. Lin has thought of a better cut. So has he.", 22, 12, 45, GATE, "rounds:10",
          [[KEEP]], soloHero="lin", winAt=0.5),
    story("s3", "Is It Morning Yet?", "Lin tells you what the order was.", "ev_gate_3"),
    fight("b09", "Smoke Under the Door", "The other side of the gate. It's very quiet, and it smells of somebody's supper, burned.", 23, 15, 50, TOWN, "heroes:4",
          [[PAPER, G], [LION, PAPER, G]]),
    fight("b10", "The Lord's Voice", "It tells you what you can't do. Do it anyway. It will hurt, and the drum will crack.", 25, 15, 50, TOWN, "disobey:3",
          [[PAPER, PAPER], [PAPER, VOICE, PAPER]], outro="ev_gate_4"),
    fight("b11", "The Last Hour of the Night", "The coldest one. Stay close together.", 26, 15, 55, TOWN, "health:50",
          [[BAT, PAPER], [LION, BAT, LION]]),
    fight("b12", "The Gatekeeper", "This time Lin isn't alone. You can't beat certainty with a sword. When he can't be hurt any more, guard with everyone, and ask.", 28, 15, 55, GATE, "hero:lin",
          [[PAPER, BAT], [PAPER, KEEP, PAPER]], intro="ev_gate_5", outro="ev_gate_6", loans=["lin"]),
    fight("t1", "Trial of Wings", "Somebody woke the whole roost. Bring something that hits everybody.", 34, 20, 100, FOREST, "rounds:12",
          [[BAT, BAT, G], [BAT, BAT, BAT, BAT]], tickets=3),
    fight("t2", "Trial of the Voice", "It has found another drum.", 42, 25, 120, TOWN, "without:Healer",
          [[LION, LION], [PAPER, VOICE, PAPER]], tickets=3),
    fight("t3", "Trial of the Straight Back", "Lin still practises against him, on some mornings. He says that it keeps them both honest.", 50, 30, 150, GATE, "hero:lin",
          [[PAPER, LION], [PAPER, KEEP, PAPER]], tickets=4, loans=["lin"]),
]

L, T, P, H, C = "lin", "tezca_prince", "pip", "hector", "cuica"   # Lin, Tezca, Tochin, Tlachi, Cuica
Y, SV, OM, PO = "The guard", "The small voice", "The old man", "The potter"
ORD = ("S", Y, None, "I have my orders.")

SCENES = [
    ("ev_gate_1", "Somebody's Knocking", GATE, [
        ("N", "The third night of mist. You can't see the lake. You can't see the end of your own arm. But you can hear it, somewhere out along the causeway: three knocks, and a wait. Three knocks, and a wait."),
        ("S", P, "frightened", "That's eleven. I've been counting. It never gets cross."),
        ("S", T, "confused", "What's it knocking ON? There's nothing out here."),
        ("N", "Then the mist moves over, and there is. A gate stands across the causeway, twice as high as a man, made of black wood and iron studs. There's no wall on either side of it. Along the bottom, in a neat row, somebody has set out nine bowls of soup."),
        ("S", C, "happy", "Oh, good, you've found it! The soup's from the fishermen. The tamales are mine. Well, somebody's outside, aren't they? You can't just leave them there."),
        ("S", P, "determined", "I'll go round and say hello."),
        ("N", "He goes round the left side, into the mist. He comes out of the mist on the right. He looks at the gate. He looks at you."),
        ("S", P, "surprised", "It's the front again!"),
        ("S", T, "confused", "What sort of doorway doesn't let you through? What's it FOR?"),
        ("S", L, "serious", "Please don't answer it."),
        ("N", "You hadn't seen him. He's been standing beside the gate the whole time, quite still, with the mist running off the brim of his hat."),
        ("S", T, "happy", "Lin! Is it yours?"),
        ("S", L, None, "...Yes. I'm afraid that it is."),
        ("X", C),
        ("N", "Three knocks. Then, from the other side, a voice. It's small, and very well brought up."),
        ("S", SV, None, "Excuse me. We're sorry to trouble you. Is it morning yet?"),
        ("X", SV),
        ("N", "Nobody says anything. Lin has shut his eyes."),
        ("C", L, [("Who's in there?", "A town. I never asked what it was called. I'd like you to remember that I said that."),
                  ("Why won't it open?", "Because somebody's guarding it. He's very good. I ought to know.")]),
        ("S", T, "determined", "Then we'll ask him to move."),
        ("S", L, "sad", "He'll say no. He'll be extremely polite about it."),
        ("N", "Overhead, in the white, something flaps. It sounds like wet cloth. There are a good many of them."),
        ("S", C, "serious", "Those are going to land in the soup."),
    ]),
    ("ev_gate_2", "The Straightest Back in the Province", GATE, [
        ("N", "The guard steps back to his post, and puts his feet exactly where they were before. He isn't out of breath. He's young. His robe is new, and still has the folds in it. There isn't one hair out of place, and he has Lin's face."),
        ("S", P, "surprised", "He's YOU!"),
        ("S", L, "embarrassed", "He was. I was twenty-three. I'd had the robe made specially."),
        ("S", T, "happy", "Hello! We'd like to go in, please. Or for them to come out. We don't mind which."),
        ORD,
        ("S", T, "confused", "Yes, but there are people in there."),
        ORD,
        ("X", P),
        ("S", C, "angry", "I've brought TAMALES."),
        ORD,
        ("N", "He doesn't say it rudely. He bows a little each time. He might be telling you the hour."),
        ("S", T, "sad", "Does he say anything else?"),
        ("S", L, None, "Not that night. I was rather pleased with it. I thought that it sounded strong."),
        ("X", C),
        ("N", "Tochin has gone to stand next to the guard. He's put his feet together. He's stuck his chest out, and his chin up, and his little shield straight down at his side."),
        ("S", P, "happy", "Look! Look, I can do it too! He's got the straightest back I've ever seen!"),
        ("N", "It's a very good likeness. Lin looks at it for longer than he looked at the sword."),
        ("S", L, "sad", "Tochin. Would you stop, please?"),
        ("S", P, "confused", "Am I doing it wrong?"),
        ("S", L, None, "No. You're doing it perfectly."),
        ("N", "Tochin lets his shoulders down, a bit at a time. He goes and stands by Tlachi instead, and leans on him."),
        ("C", L, [("You fought him, and he just went back.", "He isn't angry with me. He isn't thinking about me at all. He's thinking about his feet."),
                  ("Were you proud of it?", "Until about dawn.")]),
        ("N", "Three knocks. The guard doesn't turn his head. But you're standing close to him, and you see it. Every time they knock, he blinks."),
        ("X", Y),
        ("S", H, "serious", "If we can't go through it, and we can't go round it, then we go to where it came from."),
        ("S", L, "surprised", "It came from a mountain on the other side of the sea."),
        ("N", "Tlachi points with his spear. Behind the gate there was only mist. Now there are pine trees standing in it, very tall and very quiet, and a path going up."),
        ("S", L, "sad", "...That's my way home. That's the way that I walked down."),
    ]),
    ("ev_gate_3", "Is It Morning Yet?", GATE, [
        ("N", "The path went up through the pines, and over the top, and down. It came out in front of the gate. It was always going to. The guard is back at his post, and there are fourteen bowls now."),
        ("N", "Lin sits down on the causeway stones, with his back against nothing, and puts his sword on the ground."),
        ("S", L, "serious", "You've all been very patient. Nobody's asked me. I'd rather tell you than be asked."),
        ("S", L, None, "My temple was sworn to a lord. He sent for our best sword, and they sent me. He said, hold the north gate for one night. Nobody goes in. Nobody comes out."),
        ("S", T, "confused", "Why?"),
        ("N", "It's such a small word. Lin looks at him as if he'd drawn a knife."),
        ("S", L, "sad", "Yes. You see? It took you no time at all."),
        ("S", L, "sad", "He wanted the valley for his hunting. There was a town in it. About midnight they began to knock. I told them that it would be opened in the morning. I could smell smoke. I thought that somebody had burned their supper."),
        ("N", "Tochin's ears have gone flat. He gets it a moment after the others do. You see it arrive."),
        ("S", P, "teary", "But they're only asking if it's MORNING."),
        ("S", L, "sad", "Yes. I'd told them it would be opened in the morning."),
        ("N", "For a while, there's only the water under the causeway."),
        ("S", H, "serious", "I would have held it."),
        ("S", T, "surprised", "Tlachi! You wouldn't."),
        ("S", H, "serious", "If your father had said it to me, in that voice? At twenty-three? I'd have held it, young lord. I'd have stood very straight. I have been standing here trying to be sure that I wouldn't, and I can't do it."),
        ("N", "Lin looks up at him. It isn't comfort, exactly. But he moves over, and after a moment Tlachi sits down beside him."),
        ("X", P),
        ("N", "Three knocks."),
        ("S", SV, None, "Excuse me. We found the soup. Somebody pushed it underneath. Would you say thank you to whoever it was? It's still warm."),
        ("S", C, "teary", "It was the fishermen, love. There's more coming."),
        ("S", SV, None, "Oh, good. There are rather a lot of us. ...Is it morning yet?"),
        ("C", SV, [("Soon.", "That's what the other one says."), ("Not yet. But we're here.", "...Nobody's ever said that part before.")]),
        ("X", SV),
        ("N", "Something else is coming through the wood. It isn't a knock. It's slow, and deep, and it goes on and on, like a heart that belongs to somebody very big."),
        ("S", L, "surprised", "That's his drum. That's the lord's own drum. He's IN there."),
        ("S", T, "determined", "Then I'd like a word with him. How did that soup get in?"),
        ("N", "Everybody looks at the bottom of the gate. There's a gap underneath. It's just about as high as a bowl of soup. Then everybody looks at you."),
        ("N", "You put your hand to the gap, and the mist comes up round your wrist like water, and lets you through."),
    ]),
    ("ev_gate_4", "Nobody's Drum", TOWN, [
        ("N", "The great robe comes down slowly, all by itself, like washing off a line. The drum rolls out of the collar. It goes once round in the ash, and stops."),
        ("N", "Tochin pokes the robe with one toe. He lifts the hem and looks underneath."),
        ("S", P, "confused", "There's nobody in it."),
        ("S", L, "surprised", "No. He was... he had a voice. I heard him. I knelt."),
        ("S", P, "confused", "There's a stick. And a hat stand."),
        ("N", "Tezca picks up the drum. He turns it over, and looks at the bottom of it, and holds it up to his ear."),
        ("S", T, "serious", "Who beats it?"),
        ("S", L, None, "I don't know."),
        ("S", T, "confused", "Who did you all THINK beat it?"),
        ("S", L, "sad", "There was a man, once. There must have been. By my time, there was a gate, and a curtain, and the drum behind it. One didn't look behind the curtain. It wasn't forbidden. It simply would have been so very rude."),
        ("N", "He takes the drum out of Tezca's hands. He's quite gentle with it. He raps on it once with one knuckle. It's an ordinary sort of noise."),
        ("S", L, "angry", "Four hundred soldiers."),
        ("N", "He says it quietly. It's the first time that you've ever heard him angry, and it isn't with the drum."),
        ("S", H, "serious", "At home, the king beats his own."),
        ("S", T, "happy", "And he's terrible at it. You can always tell that it's him."),
        ("N", "All along the street, there are doorways with no doors. There's a well, and a cart, and a kite caught on a black beam. And there are people, sitting in rows in the ash with their hands in their laps. They're grey, and a bit thin at the edges, and every one of them is holding a soup bowl."),
        ("N", "They look at Lin. They know him. You can see that they know him."),
        ("C", L, [("(Stand beside him.)", "Don't let me bow to them. I'll want to. It would only make them feel that they had to be polite."),
                  ("Say something to them.", "What would I say? ...I haven't got anything the right size.")]),
        ("X", H),
        ("N", "A very small girl gets up out of the front row. She has one shoe. She holds her empty bowl out to him in both hands, the way that you'd hand something back to a neighbour."),
        ("S", SV, None, "You're the one from outside. You've got old. Is it morning?"),
        ("N", "Lin goes down on one knee, so that he's no taller than she is. It takes him two tries to answer."),
        ("S", L, "sad", "Not yet. I'm going to go and see about it."),
    ]),
    ("ev_gate_5", "What Is It For?", GATE, [
        ("N", "It's the last hour of the night. You're outside again. The mist has got into everybody's fur, and the row of bowls goes all the way back along the causeway and out of sight. The guard hasn't moved."),
        ("N", "There are people behind you, now. The fishermen have come. The potter has, and the honey lady, and half the market in their blankets. Nobody told them to."),
        ("S", C, "serious", "They heard that there were children in there."),
        ("S", L, "serious", "I've fought him twice. I know every cut that he has, and he's got five years fewer aches. I could do it until the spring. He'd go back to his post every time."),
        ("S", T, "sad", "Then how do you beat him?"),
        ("S", L, None, "I don't believe that one does."),
        ("X", C),
        ("N", "He walks up to the guard. They're exactly the same height. He's near enough to straighten the young man's collar, and for a moment you think that he's going to."),
        ("S", L, None, "You're tired. You won't say so. Your left knee hurts. You've been wondering for some time now about the smoke."),
        ORD,
        ("S", L, "sad", "I know. I know you have. They're very heavy, aren't they? I carried them for years. I never once looked to see what was in them."),
        ("N", "Three knocks. The guard blinks."),
        ("N", "And Lin turns round. He turns his back on the guard, and he faces the gate. He puts one hand flat on the black wood, as if it were the side of a horse. He's standing where the people are standing. He's only on the other side of it."),
        ("S", L, "serious", "I had it the wrong way round, all night. This is where I ought to have stood."),
        ("S", L, "serious", "Now I'm going to knock, too. You'll have to do something about it. I'm sorry. I remember how much you'll hate it."),
        ("N", "He knocks. It's a polite sort of knock. It's the loudest thing that you've ever heard."),
        ("CB", L, [("(Knock with him.)", [("N", "You knock. So does Tochin, down at the bottom. So does Tezca. Then, all the way back along the causeway, people start to knock on anything that they've brought.")]),
                   ("We're right behind you.", [("S", L, None, "...Yes. I can hear that you are. That's new.")])]),
        ("N", "Behind Lin, a sword comes out of its sheath. It's a perfect draw. There's only one small thing wrong with it. It's shaking."),
        ("S", Y, None, "I have. My orders."),
        ("S", T, "determined", "Don't hurt him. He's only stuck. When he's tired out, everybody put your swords down, and we'll ask him nicely."),
    ]),
    ("ev_gate_6", "Names in Water", GATE, [
        ("N", "Everybody has put their swords down. The guard is still standing, with his own held out in front of him in both hands. There's nobody left for him to point it at."),
        ("S", L, None, "What is it for?"),
        ("S", Y, None, "I have..."),
        ("N", "He stops. Three knocks. This time he doesn't blink. He turns his head, and looks at the gate, as if somebody had only just put it there."),
        ("S", Y, None, "...I didn't ask."),
        ("S", L, "sad", "No."),
        ("S", Y, None, "There are people knocking."),
        ("S", L, "sad", "Yes."),
        ("S", Y, None, "They've been knocking all NIGHT."),
        ("N", "He drops the sword. He gets both his hands on the bar, and it's too heavy for one man. It always was. Lin takes hold of the other end. They lift it together, without counting, because they both know when."),
        ("N", "The gate opens. It doesn't make any noise at all."),
        ("N", "The first one out is an old man with a goose under his arm. He looks at the lake, and the mist, and about two hundred people in blankets holding soup. He clears his throat."),
        ("S", OM, None, "Good evening. Bo Wen. I'm a cooper. This is only a goose."),
        ("S", L, "surprised", "I... good evening."),
        ("N", "The old man seems to be waiting. So does the woman behind him, and the two boys behind her. Lin looks at his empty hands. Then he takes a brush out of his sleeve, dips it in the lake, and kneels down. He writes it on the causeway in water, very carefully. \"Bo Wen. Cooper.\""),
        ("X", OM),
        ("N", "The old man reads it, and nods. He walks on, down the row of bowls. After a few steps you can see the lake through him. After a few more, there's only the lake."),
        ("S", Y, None, "I'll hold the gate."),
        ("S", L, None, "Yes. Open, this time."),
        ("X", Y),
        ("N", "They come out one after another. Mei, who mends nets. Old Fourth Uncle, who'd like it known that he won the kite contest. A baby who hasn't got a name yet. Lin writes \"somebody's daughter\", and her mother says yes, that will do very well."),
        ("N", "Lin writes, and writes. The line goes back through the gate, and up the street, and round the corner. The first names are already drying."),
        ("S", P, "teary", "There's too many. He'll never do it by morning."),
        ("N", "The potter grunts. He gets down on his bad knee, sticks one finger in his soup, and looks up at the next woman in the line."),
        ("S", PO, None, "Well? Speak up. How's it spelled?"),
        ("X", PO),
        ("N", "Then they're all down on the stones. The fishermen write with their thumbs. Cuica writes with the end of his tail. Half of them can't write at all, so they draw it: a kite, a goose, a cooking pot, a boat."),
        ("N", "By the time the sky goes grey, there are three hundred and eleven names on the causeway, all the way to the shore, and every one of them is shining."),
        ("N", "The last one out is very small, and has one shoe. She stops in front of Lin, and holds up her bowl."),
        ("S", SV, None, "It's empty. I've washed it. Is it morning?"),
        ("BG", MORNING),
        ("N", "Lin looks up. Behind her, the edge of the sun has just come over the lake."),
        ("S", L, "happy", "Yes. It's morning."),
        ("S", SV, None, "Oh, GOOD. ...I'm Xiao Yu. It means \"little rain\"."),
        ("N", "He knows how to write that one. It has eight strokes for the rain. He takes his time over every one of them."),
        ("X", SV),
        ("N", "She reads it. She gives him the bowl. Then she runs, the way that you'd run on any morning at all, with one shoe slapping on the stones."),
        ("C", L, [("(Help him up.)", "In a minute. I'd like to see them dry."),
                  ("Three hundred and twelve.", "Yes. I never knew that. It wasn't in the orders. I would have had to ask.")]),
        ("N", "The young man is still holding the gate open, with his back against it. His robe's filthy. He looks at Lin for a long moment. He isn't standing straight at all."),
        ("S", Y, None, "What do I do now?"),
        ("S", L, "sad", "You walk up into the mountains, and you're very unhappy for five years. ...Then somebody knocks. You'll do better."),
        ("X", Y),
        ("N", "He bows, not very neatly. The mist goes up off the water all at once, like a flock of something. When it's gone, there's no gate. There's a causeway, and the sun on it, and a great many people with wet knees."),
        ("N", "The names are drying, from the far end towards you. Nobody tries to stop them."),
        ("S", P, "sad", "They're going."),
        ("S", L, None, "Yes. That's how it's done. We'll write them again next year. ...I'll need somebody to help me remember the goose."),
        ("S", P, "happy", "I'll do the goose!"),
        ("N", "Somebody's brought more soup. Lin looks down at the bowl in his hands. It's very clean. He holds it out, and Cuica fills it right up to the top."),
        ("S", L, "embarrassed", "I'm not hungry. ...I'm quite hungry."),
        ("N", "Where the gate stood, there's a crack between two of the stones. A green twig's growing out of it, no longer than your finger. It has three leaves. It's a willow."),
    ]),
]


def main():
    raw = open(CONTENT, encoding="utf-8").read(); d = json.loads(raw)
    ids = {e["id"] for e in ENEMIES}
    d["enemies"] = [e for e in d["enemies"] if e["id"] not in ids]
    at = next(i for i, e in enumerate(d["enemies"]) if e["id"] == "ev_golem")
    d["enemies"][at:at] = ENEMIES
    was = next((e for e in d["events"] if e["id"] == EVENT["id"]), None)
    old = {m["id"]: m for m in was["missions"]} if was else {}
    for m in MISSIONS:
        for k in ("power", "attack"):
            if k in old.get(m["id"], {}): m[k] = old[m["id"]][k]
    fest = next(e for e in d["events"] if e["id"] == "dawnfeather")   # the same goods at the same prices, under ids of their own
    store = [{**s, "id": "gs_" + s["id"][3:], **({"desc": "One summon on any banner. Try for Lin!"} if s["id"] == "es_ticket" else {})} for s in fest["store"]]
    ev = {**EVENT, "missions": MISSIONS, "store": store, "minigame": MINI, "music": MUSIC}
    if was: d["events"][d["events"].index(was)] = ev
    else: d["events"].append(ev)
    new = {sid: scene(sid, title, back, script) for sid, title, back, script in SCENES}
    out = [new.pop(s["id"], s) for s in d["stories"]]
    i = next(i for i, s in enumerate(out) if s["id"] == "ev_weigh_6") + 1
    out[i:i] = new.values()
    d["stories"] = out
    open(CONTENT, "w", encoding="utf-8").write(json.dumps(d, ensure_ascii=False, indent=1) + ("\n" if raw.endswith("\n") else ""))
    print("The Gate:", len(MISSIONS), "missions,", len(SCENES), "scenes")


if __name__ == "__main__":
    main()
