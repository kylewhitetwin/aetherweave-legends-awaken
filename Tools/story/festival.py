"""The Dawnfeather Festival, rebuilt (Kyle approved the plan and the scenes, 27 Dec 2026; docs "Dawnfeather Festival" and
"Dawnfeather Festival: scenes to approve", https://claude.ai/artifact/3THWQuTeZxzC4VoeMqAZt8).

Writes the festival's enemies, fifteen fights with their goals, texts and scenes into the content file. The store, the
mini-game's prizes and the mission ids stay, so old saves keep their Sunfeathers and purchases. Safe to run again: enemy
HP and ATK found by the balance fit ("power", "attack") are kept.

    python3 -I Tools/story/festival.py
"""
import json, os, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT

M, C, B, G, SG = "mossling", "cinderbat", "reefjaw", "gloommoth", "sungolem"
V, A, R = "glassfang_viper", "ahuizotl", "cragroller"
SN, KING, EHE, STORM = "ev_plume_snatcher", "ev_plume_king", "ev_ehe_big", "ev_plumed_storm"

# "art" and "tint" are stand-ins until Muse's pictures are in (Art/Enemies/<id>.png)
ENEMIES = [
    {"id": SN, "name": "Plume Snatcher", "element": "ember", "hpMul": 0.85, "atkMul": 0.8, "defMul": 1.0, "speed": 128, "tier": 3, "boss": False,
     "trait": "Snatch", "traitChance": 1, "traitPower": 0.12, "art": "raider_badger", "tint": [1.0, 0.8, 0.55],
     "desc": "Small paws, a painted mask and a bundle bigger than itself. It takes one feather, hides, and runs for home."},
    {"id": KING, "name": "The Plume King", "element": "ember", "hpMul": 5.2, "atkMul": 1.4, "defMul": 1.1, "speed": 88, "tier": 8, "boss": True,
     "trait": "Plumage", "traitChance": 1, "traitPower": 0.1, "art": "raider_badger", "tint": [1.0, 0.86, 0.4], "special": "Hat Avalanche",
     "desc": "The oldest Snatcher of them all, under every hat in the city. He isn't angry. He is very, very busy."},
    {"id": EHE, "name": "Ehe, Grown", "element": "tide", "hpMul": 6.5, "atkMul": 1.55, "defMul": 1.15, "speed": 116, "tier": 9, "boss": True,
     "trait": "Sneeze", "traitChance": 0.3, "traitPower": 0, "art": "stormdrake", "cutout": True, "tint": [0.6, 1.0, 0.95], "special": "The Big Sneeze",
     "desc": "Eh-eh! He has grown. He has not noticed. He would like to play the game where you fall over."},
    {"id": STORM, "name": "The Plumed Storm", "element": "verdant", "hpMul": 7.5, "atkMul": 1.6, "defMul": 1.2, "speed": 112, "tier": 9, "boss": True,
     "trait": "TwinStrike", "traitChance": 0.35, "traitPower": 0.6, "art": "stormdrake", "cutout": True, "tint": [0.62, 1.0, 0.6], "special": "Thunder on the Steps",
     "desc": "A sky serpent as long as the causeway, feathered in green and gold. She has been looking for something for a week."},
]

EVENT = {
    "subtitle": "The Night of No Feathers",
    "desc": "On the eve of the dawn feast, every feather in Tonatitlan is stolen. Tezca has one headdress left, and it was his mother's. Catch the thieves, find the nest, and look up. Something is searching the sky.",
    "talk": ["The city looks so good tonight, Weaver. Come and see!", "Keep up, keep up! That trail won't wait for us.", "They came back to play! Ready? I'm ready. Are you ready?", "Best birthday I've ever had. Same time next year?"],
}


# battle stages: place, hour, air and dressing (BattleStagePlaces.Parse)
PLACES = {
    "b01": "City Dusk Clear+Festival",
    "b02": "City Dusk Clear+Festival",
    "b03": "City Night Clear+Festival",
    "b04": "City Night Clear+Festival",
    "b05": "Causeway Night Clear",
    "b06": "Jungle Night Clear",
    "b07": "Jungle Night Mist",
    "b08": "Jungle Dawn Mist",
    "b09": "Gardens Day Clear",
    "b10": "Causeway Dusk Storm",
    "b11": "Temple Dusk Storm",
    "b12": "Temple Dusk Storm+Summit",
    "t1": "Jungle Night Clear",
    "t2": "HighPass Day Clear",
    "t3": "Temple Dawn Clear+Summit"
}


def fight(mid, name, desc, level, stamina, currency, bg, goal, waves, **x):
    return dict({"id": mid, "name": name, "kind": "Trial" if mid[0] == "t" else "Battle", "desc": desc, "level": level, "power": 1.0, "attack": 1.0,
                 "waves": [{"enemies": w} for w in waves], "stamina": stamina, "currency": currency, "bg": bg, "intro": "", "goal": goal, "goalReward": 20, "place": PLACES[mid]}, **x)


def story(mid, name, desc, sid):
    return {"id": mid, "name": name, "kind": "Story", "desc": desc, "scene": sid, "stamina": 0, "currency": 0, "waves": []}


MISSIONS = [
    story("s1", "The Night of No Feathers", "The eve of the dawn feast. Tezca opens an old cedar box.", "ev_dawn_prologue"),
    fight("b01", "Garland Street", "The braziers are out and the garlands are bare. Small things with teeth have moved in.", 5, 10, 30, "festival", "element:ember",
          [[M, C], [C, M, M]]),
    fight("b02", "Honey Stalls", "Something in a painted mask is licking the honey pots. Don't let it run.", 6, 10, 30, "festival", "catch:1",
          [[C, M], [SN, B]]),
    fight("b03", "The Turkey Yard", "The turkeys want their feathers back. They are being very loud about it.", 7, 10, 35, "night", "skills:3",
          [[M, G], [SN, M, C]]),
    fight("b04", "Rooftop Chase", "Two of them, over the rooftops, with the council's hats.", 8, 10, 35, "night", "catch:2",
          [[SN, C], [C, SN, G]]),
    story("s2", "Out the East Gate", "A trail of feathers, and too many paw prints.", "ev_dawn_road"),
    fight("b05", "The Night Causeway", "The trail runs over the water, and the water has company. Be quick.", 10, 12, 40, "night", "rounds:10",
          [[B, A], [A, B, G]]),
    fight("b06", "A Trail of Feathers", "Feathers on every branch. Go quietly, and go with few.", 11, 12, 40, "night", "heroes:4",
          [[V, G], [V, SN, M]]),
    fight("b07", "The Snatchers' Den", "So many masks. Catch all you can before they scatter.", 12, 12, 45, "night", "catch:3",
          [[SN, M, SN], [SN, V, SN]]),
    fight("b08", "The Plume King", "He wears every hat in the city, and he won't get up. His feathers soften your hits: knock them off.", 14, 12, 45, "night", "without:Healer",
          [[SN, V], [SN, KING, SN]]),
    story("s3", "The Nest", "What the Plume King was sitting on.", "ev_dawn_story1"),
    fight("b09", "Breakfast for a Serpent", "He has eaten the honey stall. The garden plots are next, and other mouths had the same idea.", 15, 15, 50, "dawn", "elements:3",
          [[A, B], [SN, A, B]], outro="ev_dawn_story2"),
    fight("b10", "Thunder on the Causeway", "The storm has come down to the lake, and the lake is coming up to meet it.", 17, 15, 50, "dusk", "ults:2",
          [[A, C], [A, B, G]]),
    fight("b11", "The Long Stair", "Wet steps, loose stones, and the whole sky leaning on your back.", 18, 15, 55, "steps", "health:50",
          [[R, G], [R, SG, G]]),
    fight("b12", "The Plumed Storm", "She isn't here to fight. She doesn't know that you aren't, either. Hold on until she can see him.", 20, 15, 55, "steps", "hero:tezca",
          [[G, SG], [G, STORM, G]], intro="ev_dawn_story3", outro="ev_dawn_finale"),
    fight("t1", "Trial of Paws", "The Plume King would like his hats back. He has brought everybody.", 25, 20, 100, "night", "catch:all",
          [[SN, V, SN], [SN, KING, SN]], tickets=3),
    fight("t2", "Trial of Play", "Ehe came back to visit. He is bigger now, and he still thinks it's funny when you fall over.", 35, 25, 120, "sky", "without:Tank",
          [[A, V], [G, EHE, G]], tickets=3),
    fight("t3", "Trial of the Sky", "The Plumed Storm asks the Dawn Herald to dance. This time she isn't holding back.", 45, 30, 150, "dawn", "rounds:14",
          [[R, SG], [G, STORM, G]], tickets=4),
]

P, T, H = "tezca_prince", "tezca", "hector"   # P: before he puts the headdress on; T: wearing it; H: Tlachi
PIP = "pip"                                    # Tochin

SCENES = [
    ("ev_dawn_prologue", "The Night of No Feathers", "festival", [
        ("N", "The eve of the dawn feast. Every street in Tonatitlan wears its best: garlands, paper flags, and feathers, feathers everywhere."),
        ("S", "cuica", "happy", "Weaver! Prince! I have forty dancers, ten drums and no Dawn Herald."),
        ("S", P, "surprised", "The old potter always does it."),
        ("S", "cuica", None, "The old potter slipped on the practice steps. His knee says no. The whole city says you."),
        ("S", P, "embarrassed", "Me? In front of everyone?"),
        ("N", "Nobody answers. Ollin has come in with a long cedar box, and he is carrying it as if it might wake up."),
        ("S", "ollin", None, "The palace has kept it dry for fifteen years, master. I've only had it for the last four. I checked it every week."),
        ("N", "Inside lies a headdress of red and orange and gold, and a cape the color of morning."),
        ("S", P, "awe", "That's my mother's work."),
        ("S", "ollin", "happy", "She sewed it before you were born. For the year you'd be old enough."),
        ("S", P, "sad", "The dawn feast is my birthday, Weaver. It's the day she died, too. Father never comes to it."),
        ("C", P, [("You don't have to wear it.", "I know. ...I want to."), ("She made it for today.", "Then she's been waiting longer than I have.")]),
        ("X", P),
        ("N", "He puts it on. It fits."),
        ("S", T, "embarrassed", "...Well? Say something."),
        ("S", "cuica", None, "Well. There's my Herald."),
        ("BG", "night"),
        ("N", "He practises the steps until the braziers burn low, and falls asleep sitting up, still wearing every feather."),
        ("N", "Near midnight, somebody screams about a hat."),
        ("S", H, "serious", "Young lord! Weaver! Every feather in the city is gone. The garlands. The dancers' fans. The council's hats."),
        ("S", PIP, "sad", "And the turkeys! They're all bald! They're so embarrassed!"),
        ("S", "elden", "serious", "I have counted mine. Twice. I shall be sleeping with my back to a wall."),
        ("N", "On the roof across the canal, something small in a painted mask hugs a bundle as big as itself. It has a long, ringed tail. It looks at Tezca's headdress. It licks its lips."),
        ("S", T, "yelling", "Oh no you DON'T!"),
    ]),
    ("ev_dawn_road", "Out the East Gate", "night", [
        ("N", "The east gate, long after midnight. A line of feathers runs out over the causeway, one every few steps, all the way into the dark."),
        ("S", H, "serious", "Paw prints. Small. A great many, and all of them in a hurry."),
        ("S", PIP, "surprised", "This one's carrying a hat. See? It keeps tripping on it."),
        ("S", "cuica", "angry", "Tell me it isn't my good fan I just stepped on. ...It's my good fan."),
        ("N", "Tezca holds a blue feather up to the moon. It is as long as his arm, and no bird he knows ever dropped it."),
        ("S", T, "confused", "Who'd need this many feathers in one night?"),
        ("C", T, [("Someone cold?", "It's a warm night. ...Isn't it?"), ("Someone with a lot of hats.", "Then he's got the council's, and they'll want them by dawn.")]),
        ("N", "Very far off, over the sea, there is one long roll of thunder. There isn't a cloud in the sky."),
        ("S", T, "determined", "Come on. The trail's still warm."),
    ]),
    ("ev_dawn_story1", "The Nest", "night", [
        ("N", "The Plume King sits down, very suddenly, on top of a hill of feathers. Small masked faces peer out all over it."),
        ("S", PIP, "surprised", "Um. Is he crying?"),
        ("N", "He isn't guarding the feathers. He's sitting on something. He shuffles aside, pats it, looks at Tezca, and pats it again."),
        ("S", T, "awe", "It's an egg."),
        ("S", H, "serious", "It's cold."),
        ("N", "It is as big as a melon, and blue as the sky just before sunrise. The old thief blows on it. Nothing happens. He looks at them with his paws held out."),
        ("S", PIP, "sad", "He wasn't stealing treasure. He was making a nest."),
        ("S", "cuica", None, "So you took every feather in my city. Even my fans. ...I respect it. Give them back."),
        ("S", T, "determined", "Wait. Let me try."),
        ("N", "He takes the egg in both arms and wraps his mother's cape around it. For a while there is only the sound of everyone not breathing."),
        ("N", "Tap."),
        ("N", "The shell cracks. A damp little head pushes out, with a piece of eggshell still on top. Two enormous eyes look up, past Tezca's chin, at the red and orange and gold."),
        ("S", "Hatchling", None, "Ma-ma!"),
        ("S", T, "frightened", "No. No, no, no. I'm not... Weaver, tell him!"),
        ("C", T, [("Congratulations.", "That is NOT helpful!"), ("He likes your feathers.", "They're not mine! I mean, they are mine. I mean...")]),
        ("N", "The hatchling sneezes. A spark jumps, and the nearest Snatcher's mask falls off."),
        ("S", H, "surprised", "Young lord. That is a sky serpent."),
        ("S", T, "happy", "...He's so warm."),
        ("N", "The hatchling burrows under the red cape and laughs. It is a tiny sound, like wind through reeds. \"Eh-eh. Eh-eh.\""),
        ("S", T, "happy", "Ehe. All right. Hello, Ehe."),
    ]),
    ("ev_dawn_story2", "Everything Is Food", "palace", [
        ("N", "Morning. The honey stall is empty. The rest of the stall is gone, too."),
        ("S", "cuica", "angry", "He ate a DRUM, Prince! The big one! And then he burped in time!"),
        ("S", T, "happy", "Did you hear that, Ehe? You burped in time!"),
        ("S", "ollin", "surprised", "Master, he was this long at dawn. Now he's this long. And he's eaten the Great Chief's breakfast."),
        ("S", "Huemac", None, "He has."),
        ("N", "Huemac is standing in the doorway. He looks at his son: red feathers, honey to the elbows, a small serpent asleep around his neck."),
        ("S", "Huemac", "serious", "You haven't slept."),
        ("S", T, "embarrassed", "He wakes up when I put him down."),
        ("S", "Huemac", "sad", "Yes. You did that."),
        ("N", "For a moment he almost comes in. Then he looks at the headdress, properly, and his face closes."),
        ("S", "Huemac", None, "The council is waiting."),
        ("X", "Huemac"),
        ("N", "He goes. Elden, at the window, has not turned round."),
        ("S", "elden", "serious", "Prince. Those clouds have gone around the city three times. Clouds don't search."),
        ("S", T, "serious", "What does?"),
        ("S", "elden", None, "The old books agree on very little about sky serpents. They all agree on this. She never stops looking."),
        ("N", "Tezca pulls the cape a little tighter."),
        ("C", T, [("She must be so frightened.", "I know. ...I know she is."), ("You want to keep him.", "I only wanted one more day.")]),
        ("S", T, "teary", "He's happy here, Elden."),
        ("S", "elden", "sad", "He is. I never said he wasn't."),
        ("N", "Far away, the thunder calls, one long note. Under the cape, Ehe lifts his head."),
    ]),
    ("ev_dawn_story3", "The Sky Comes Looking", "steps", [
        ("N", "The storm breaks. Wind strips the paper flags from every street. Above the temple, something vast and green turns over in the clouds."),
        ("S", H, "yelling", "Everyone inside! Young lord, that means you!"),
        ("S", PIP, "awe", "She isn't attacking. Look. She's looking in all the windows."),
        ("N", "A golden eye as tall as a door slides past, and is gone. Ehe has never seen her. He only sees the lightning. He hides his face in the red feathers."),
        ("S", "cuica", "serious", "The steps are soaked and the feast is finished, Prince. Nobody would blame you for staying in."),
        ("N", "Tezca doesn't answer for a moment."),
        ("S", T, "sad", "When I was little, I got up before the sun every day. I thought if I was early enough, one morning she'd be there. My mother."),
        ("S", T, "teary", "She can't come. It isn't her fault. She'd come if she could."),
        ("N", "The thunder calls again. It sounds much closer, and much more tired."),
        ("S", T, "determined", "But his can. She's right there."),
        ("C", T, [("We're coming with you.", "Good. I was about to say please."), ("Are you sure?", "No. Hold his tail.")]),
        ("S", H, "serious", "Then we clear the way. And young lord? Those steps are wet. Don't slip."),
        ("S", T, "happy", "No promises."),
        ("N", "He tucks Ehe under his cape, against his heart, and starts to climb."),
    ]),
    ("ev_dawn_finale", "Good Morning, Sun", "steps", [
        ("N", "The storm lowers her head. Rain runs off every plume. At last she is close enough to see what he is carrying."),
        ("S", T, "determined", "He's all right! Look! He's all right. He ate a drum."),
        ("N", "He holds Ehe out to her. Ehe looks at the enormous face. Then he turns around, climbs back up Tezca's arm, and pushes his nose into the red feathers."),
        ("S", "Ehe", None, "Mama."),
        ("N", "Nobody on the steps moves."),
        ("S", T, "grieving", "...No. Ehe. Listen."),
        ("X", T),
        ("N", "Very carefully, he lifts off his mother's headdress and lays it down on the top step. Without it, he is only a wet boy with flat hair."),
        ("S", P, "teary", "See? It's just me. I only borrowed the feathers. My mother made them, so I'd have something of hers."),
        ("S", P, "teary", "But that's her. She's got your eyes. That's yours."),
        ("N", "Ehe looks at the boy. He looks at the storm. And she makes a sound far too small for something her size."),
        ("S", "The Plumed Storm", None, "Eh-eh."),
        ("N", "Ehe laughs. Then he flies. Badly, and then not badly."),
        ("BG", "dawn"),
        ("N", "Her wings close around him, and the clouds open."),
        ("S", P, "awe", "...Good morning, sun."),
        ("N", "And the feathers come down. The storm has carried every one of them home: garlands, fans and hats, turning over and over in the light."),
        ("S", "cuica", "yelling", "MY FANS! Drums! Somebody! Anybody! DRUMS!"),
        ("N", "Behind Tezca, someone picks up the headdress. Huemac is soaked to the skin. He must have climbed the whole way in the storm."),
        ("S", P, "surprised", "Father? You never come."),
        ("S", "Huemac", "sad", "No. She made me promise to see you wear it. I have been afraid of this day for fifteen years."),
        ("X", P),
        ("N", "He sets it on his son's head, and straightens one feather with his thumb."),
        ("S", "Huemac", "happy", "It fits. She said it would. Happy birthday, rising sun."),
        ("S", T, "teary", "...Father."),
        ("N", "Tezca throws himself at his father. The top step is still wet. The Great Chief and the Dawn Herald go down together, in front of the entire city."),
        ("N", "There is one terrible second of silence. Then Tezca starts to laugh, and then Huemac does, and then everyone."),
        ("N", "At the foot of the steps sits the Plume King with his hats in his paws. He looks very small, for someone that size."),
        ("C", T, [("He was only trying to help.", "I know. Hey! You! Do you like breakfast?"), ("What about him?", "He's coming too. He sat on that egg for a week. He must be starving.")]),
        ("S", "ollin", "embarrassed", "Master, there isn't any breakfast. He ate it."),
        ("N", "One last feather drifts down, small and gold, and lands on Tezca's nose. High above the city, something laughs."),
    ]),
]

# the scene that opens the Events tab for the first time
TUTORIAL = [("S", "cuica", "happy", "WEAVER! The city's dressing up for the dawn feast! There are garlands, and honey, and a game, and I need everybody!"),
            ("S", P, "happy", "An event has its own story and its own fights. They use stamina, and they pay in something you can spend at its store. Here it's Sunfeathers."),
            ("S", P, None, "Every fight has three goals, and each one pays once. Stamina fills up again by itself. Tap it at the top if you can't wait.")]


def main():
    raw = open(CONTENT, encoding="utf-8").read(); d = json.loads(raw)
    ids = {e["id"] for e in ENEMIES}
    at = next(i for i, e in enumerate(d["enemies"]) if e["id"] == "ev_golem")
    d["enemies"] = [e for e in d["enemies"] if e["id"] not in ids]
    d["enemies"][at:at] = ENEMIES
    ev = next(e for e in d["events"] if e["id"] == "dawnfeather")
    old = {m["id"]: m for m in ev["missions"] if m.get("goal")}   # only this version's own fits
    for m in MISSIONS:
        for k in ("power", "attack"):
            if m["id"] in old and k in old[m["id"]]: m[k] = old[m["id"]][k]
    ev["missions"] = MISSIONS; ev.update(EVENT)
    new = {sid: scene(sid, title, bg, script) for sid, title, bg, script in SCENES + [("tut_events", "Festivals", "festival", TUTORIAL)]}
    out = [new.pop(s["id"], s) for s in d["stories"]]
    i = next(i for i, s in enumerate(out) if s["id"] == "ev_dawn_prologue") + 1
    out[i:i] = new.values()
    d["stories"] = out
    open(CONTENT, "w", encoding="utf-8").write(json.dumps(d, ensure_ascii=False, indent=1) + ("\n" if raw.endswith("\n") else ""))
    print("Festival:", len(MISSIONS), "missions,", len(SCENES), "scenes")


if __name__ == "__main__":
    main()
