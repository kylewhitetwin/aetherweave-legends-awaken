"""The Great Regatta, "It Was THIS Big": Ari's small event (Kyle approved the plan and both scenes, 27 Dec 2026; doc
https://claude.ai/artifact/QPbg3vpAu6JRPkde1jwHzw). Two scenes and Fast Water (Core/RapidsGame.cs): no fights, store or currency.
Writes the event, its prizes and scenes into the content file. Safe to run again.

    python3 -I Tools/story/regatta.py
"""
import json, os, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import scene, CONTENT

A, P, H = "ari", "pip", "hector"   # Ari, Tochin, Tlachi
TAVERN = "tavern_night"

EVENT = {
    "id": "regatta", "name": "The Great Regatta", "subtitle": "It Was THIS Big",
    "desc": "A wet evening in the tavern, and somebody has finally asked Ari how he won his freedom. He needs a crew to tell it properly. You're the crew. The story gets a bit bigger every time he looks up.",
    "startDate": "2027-02-18", "endDate": "", "hero": A, "background": TAVERN, "currencyName": "", "currencyIcon": "",
    "talk": ["Weaver! Front seat!", "When I thump, you pull!", "Ari's telling it again. He's added a bit.", "Ari's telling it again. He's added a bit."],
    "missions": [
        {"id": "s1", "name": "One Race", "kind": "Story", "desc": "Somebody asks Ari where he got his canoe.", "scene": "ev_regatta_1", "stamina": 0, "currency": 0, "gems": 100, "waves": []},
        {"id": "s2", "name": "The Part He Left Out", "kind": "Story", "desc": "Tlachi saw the real race.", "scene": "ev_regatta_2", "stamina": 0, "currency": 0, "gems": 100, "afterGame": True, "waves": []},
    ],
    "store": [],
    # three levels (Kyle, 28 Dec 2026; RapidsGame.Levels): a prize for reaching the lake, and one for doing it with one bump or none
    "minigame": {"name": "Fast Water", "kind": "FastWater", "seconds": 75, "rewards": [
        {"level": 1, "kind": "Gems", "amount": 50}, {"level": 1, "clean": True, "kind": "Gems", "amount": 50},
        {"level": 2, "kind": "Gems", "amount": 100}, {"level": 2, "clean": True, "kind": "SummonTicket", "amount": 1},
        {"level": 3, "kind": "Gems", "amount": 100}, {"level": 3, "kind": "SummonTicket", "amount": 1}, {"level": 3, "clean": True, "kind": "SummonTicket", "amount": 3}]},
    "music": "music_dawnfeather",
}

SCENES = [
    ("ev_regatta_1", "One Race", TAVERN, [
        ("N", "Rain on the thatch. The tavern's full, and most of it is full of Ari. There are nine empty bowls in front of him. He's got the tenth."),
        ("S", P, "happy", "Ari? Where did you GET your canoe?"),
        ("N", "The keeper puts down his ladle. Two old men turn their stools round. Ari puts down his bowl, very slowly, and looks at Tochin as if he'd been given a present."),
        ("S", A, "happy", "Nobody's ever asked me that!"),
        ("S", H, "serious", "I have. Twice. You were asleep."),
        ("S", A, "serious", "So! There was a merchant prince. He had a very big net and very small ears. And he carried me north, for moons and moons, to win his bets for him. And he said to me, one race, otter. From the high springs down to the lake. You win it, and you can go."),
        ("S", P, "surprised", "And did you win it?"),
        ("S", A, "happy", "Little shield! I've only just STARTED!"),
        ("N", "He stands up. The bench on the other side goes down like a drawbridge, with three people on it."),
        ("S", A, "serious", "Now. They gave me a canoe. Seats for twenty. And how many did they give me to put in it?"),
        ("S", P, "confused", "Twenty?"),
        ("S", A, "sad", "None."),
        ("N", "It's only one word, and he says it at an ordinary size. Then he claps his hands together, and the soup jumps."),
        ("S", A, "happy", "But a story can't have an empty canoe in it! It's bad luck! Weaver! Front seat!"),
        ("C", A, [("I wasn't there.", "You are now! That's how a story works! Somebody give the Weaver a paddle!"),
                  ("(Sit in front of him.)", "Ha! There's my crew! Straight back! Not THAT straight, you're rowing, not posing!")]),
        ("N", "The keeper gives you a wooden spoon. It's quite a big spoon."),
        ("S", A, "serious", "When I thump, you pull. When I don't, you don't. And mind the rocks. There were a LOT of rocks."),
        ("S", H, "serious", "There were four."),
        ("S", A, "happy", "There were four HUNDRED! Ready? All hands..."),
        ("N", "He thumps his oar on the floor. Somewhere in the rafters, a pot falls off a shelf. And you could swear that the bench has started to move."),
    ]),
    ("ev_regatta_2", "The Part He Left Out", TAVERN, [
        ("S", A, "happy", "...and we came over the TOP of the moon, and down into the lake, and the wave put out every cooking fire from here to the palace! And THAT is how I got my canoe!"),
        ("N", "The whole tavern's on its feet. Tochin is standing on the table. The keeper is crying into his ladle."),
        ("S", P, "happy", "Again! AGAIN!"),
        ("S", A, "happy", "Ha! After I've seen a man about some more soup!"),
        ("X", A),
        ("N", "He goes off towards the kitchen, singing. It takes a while for the floor to stop shaking. Tlachi hasn't stood up. He's turning his cup round and round."),
        ("S", H, "serious", "I was on the bank that day. I had the end of the rope."),
        ("S", P, "sad", "So it wasn't true? There wasn't a moon?"),
        ("S", H, "serious", "He won by half the lake. By himself, in a canoe for twenty. I've never seen anything like it. He doesn't need the moon."),
        ("N", "He looks at the kitchen doorway, and drops his voice."),
        ("S", H, "sad", "I'll tell you what he leaves out. Everyone was cheering. They were throwing flowers. And he didn't turn round and wave. He'd sat down in the stern, with his back to all of us, and he was looking at the seats."),
        ("S", H, "sad", "He was singing. One word, and then a stop. Another word, and a stop. I thought that it was some song from the south. I only counted it afterwards. There were twenty."),
        ("N", "The singing in the kitchen has stopped, too."),
        ("S", A, "embarrassed", "...You weren't supposed to see that bit."),
        ("N", "He's in the doorway with a bowl in each hand. He takes up all of it. He doesn't look very big."),
        ("S", P, "sad", "Was it their names?"),
        ("S", A, "happy", "They're FINE! Best crew on the river! They'll be sat round a fire somewhere, eating my share! They'll be fine!"),
        ("N", "He says it very loudly. Nobody argues. It's a while before anybody hears the rain again."),
        ("C", A, [("What are they called?", "...You really want to know? It's twenty names. Nobody ever wants all twenty."),
                  ("(Hold up the spoon.)", "What's that for? The race is over, little Weaver. We won.")]),
        ("N", "You go back to the bench, and you sit down in the front seat."),
        ("N", "Tochin looks at you. He climbs down off the table, drags a stool across, and sits down behind you. Then Tlachi gets up, and carries his own stool over without a word. Then the keeper does. The two old men come, and the woman who sells the peppers, and a porter who only came in to get out of the rain."),
        ("N", "The potter puts his head round the doorway to ask if anybody's seen his hat. He looks at nineteen people sitting in a row, in the middle of the tavern, holding spoons."),
        ("S", "The potter", None, "...Shove up, then."),
        ("X", "The potter"),
        ("N", "Ari looks at them for a long time. His mouth opens. It's the first time that you've ever seen nothing come out of it."),
        ("S", A, "sad", "You've got it all wrong. You're all leaning to the left."),
        ("S", A, "sad", "...It isn't them."),
        ("S", H, "serious", "No."),
        ("S", A, "embarrassed", "No. It's very good, though. It's very, very good. Don't anybody move."),
        ("N", "He puts the bowls down. He goes and stands behind the last stool, and picks up his oar, and thumps it. Not hard. You hardly feel it in the floor."),
        ("N", "He sings the first name. He waits. And twenty people who don't know it sing it back to him."),
        ("S", A, "happy", "Ha! Terrible! AGAIN!"),
    ]),
]


def main():
    raw = open(CONTENT, encoding="utf-8").read(); d = json.loads(raw)
    was = next((e for e in d["events"] if e["id"] == EVENT["id"]), None)
    if was: d["events"][d["events"].index(was)] = EVENT
    else: d["events"].append(EVENT)
    new = {sid: scene(sid, title, back, script) for sid, title, back, script in SCENES}
    out = [new.pop(s["id"], s) for s in d["stories"]]
    i = next(i for i, s in enumerate(out) if s["id"] == "ev_weigh_6") + 1
    out[i:i] = new.values()
    d["stories"] = out
    open(CONTENT, "w", encoding="utf-8").write(json.dumps(d, ensure_ascii=False, indent=1) + ("\n" if raw.endswith("\n") else ""))
    print("The Great Regatta:", len(EVENT["missions"]), "scenes and", EVENT["minigame"]["name"])


if __name__ == "__main__":
    main()
