"""The new campaign, Chapter 1: The Rising Sun (owner-approved script, 25 Dec 2026;
doc "Chapter 1 script: The Rising Sun", https://claude.ai/artifact/PSznz4M95PRMkrnYWwKdeo).

Rewrites default_content.json: the old campaign's stages and stage scenes go; Chapter 1's 16 stages and their scenes
come in (1-1 and its scenes are kept as they were). Run once from the repo root:

    python3 -I Tools/story/campaign_ch1.py

Script lines: ("N", text) narration; ("S", speaker, emotion, text) a line (speaker = hero id, or "Name" with a capital
for a named person with Story/Cast art); ("C", asker, [(choice, reply), ...]) a Weaver choice; ("CB", asker,
[(choice, [lines...]), ...]) a choice whose answers are whole branches; ("BG", key) a background change; ("L", {...}) a line written out in full.
"""
import json, os, sys
import loans   # trial fighters: who the story puts in a fight, and who may be borrowed

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
CONTENT = os.path.join(ROOT, "Assets", "Aetherweave", "Content", "default_content.json")

POS = ["left", "right", "centerleft", "centerright", "center"]


def scene(sid, title, bg, script):
    lines, on, nxt, lab = [], {}, [0], [0]

    def who(sp):
        return ("", sp) if sp[:1].isupper() else (sp, None)

    def say(sp, emo, text):
        hero, name = who(sp)
        key = sp
        l = {"kind": "Say", "speaker": hero, "text": text, "choices": []}
        if name: l["name"] = name
        if emo: l["emotion"] = emo
        if key not in on:
            if len(on) >= len(POS):   # stage full: the one who spoke longest ago steps off
                old = min(on, key=lambda k: on[k][1]); pos = on.pop(old)[0]
                lines.append({"kind": "Stage", "speaker": who(old)[0], "name": who(old)[1] or "", "exit": "fade"} if who(old)[1] else {"kind": "Stage", "speaker": old, "exit": "fade"})
            else:
                used = {v[0] for v in on.values()}
                pos = next(p for p in POS if p not in used)
            l["enter"] = "fade"; l["at"] = pos
            on[key] = [pos, nxt[0]]
        on[key][1] = nxt[0]; nxt[0] += 1
        lines.append(l)

    def run(items):
        for it in items:
            k = it[0]
            if k == "N":
                lines.append({"kind": "Narrate", "speaker": "", "text": it[1], "choices": []})
            elif k == "S":
                say(it[1], it[2], it[3])
            elif k == "X":   # somebody leaves the stage
                hero, name = who(it[1]); on.pop(it[1], None)
                lines.append(dict({"kind": "Stage", "speaker": hero, "text": "", "exit": "fade", "choices": []}, **({"name": name} if name else {})))
            elif k == "L":   # a line written out in full (staging and all)
                lines.append(dict(it[1]))
            elif k == "BG":
                lines.append({"kind": "Background", "speaker": "", "text": "", "bg": it[1], "choices": []}); on.clear()
            elif k == "C":
                hero, name = who(it[1])
                l = {"kind": "Choice", "speaker": hero, "text": "", "choices": [{"text": c, "reply": r} for c, r in it[2]]}
                if name: l["name"] = name
                lines.append(l)
            elif k == "CB":
                hero, name = who(it[1])
                lab[0] += 1; base = "b%d" % lab[0]
                l = {"kind": "Choice", "speaker": hero, "text": "", "choices": [{"text": c, "reply": "", "jump": "%s_%d" % (base, i)} for i, (c, _) in enumerate(it[2])]}
                if name: l["name"] = name
                lines.append(l)
                for i, (_, branch) in enumerate(it[2]):
                    lines.append({"kind": "Label", "speaker": "", "text": "", "label": "%s_%d" % (base, i), "choices": []})
                    run(branch)
                    lines.append({"kind": "Jump", "speaker": "", "text": "", "label": base + "_end", "choices": []})
                lines.append({"kind": "Label", "speaker": "", "text": "", "label": base + "_end", "choices": []})

    run(script)
    return {"id": sid, "owner": "", "episode": -1, "title": title, "background": bg, "lines": lines}


M, C, B, T, G = "mossling", "cinderbat", "reefjaw", "thornboar", "gloommoth"

# (id, name, level, power, waves, intro (title, bg, script) or None, outro or None)
STAGES = []


def stage(sid, name, level, power, waves, intro=None, outro=None):
    STAGES.append((sid, name, level, power, waves, intro, outro))


# 1-1 is kept as it is (stage_1-1 and stage_1-1_out)

stage("1-2", "The Canal Gardens", 2, 0.75, [[C, M], [M, C]],
      ("The Canal Gardens", "sanctum", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Morning in the sanctum. Sunlight falls through the roof onto the Sunstone, still faintly glowing. Itzel, the High Priestess, circles the Weaver slowly, her white feathers rustling.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "No fur. No feathers. No scales. And the Sunstone chose this.", "choices": [], "name": "Itzel", "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "The Sunstone chose them. I just woke it.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "You woke what no one has woken since before this city had a name. Your father has forgiven you. The sun may take longer.", "choices": [], "name": "Itzel", "emotion": "angry"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A drum sounds from the palace. Itzel turns away.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The council sits. You will stay inside the palace, Prince. Both of you, until it is decided what this stranger is.", "choices": [], "name": "Itzel", "emotion": "serious"}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "stride", "choices": [], "name": "Itzel"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "She sweeps out. Tezca lets out a long breath.", "choices": []}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "palace_day", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Later that morning, in the guest loft. A pebble skips across the floor. Reyn is crouched on the ledge outside the open window.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "More tracks at the canal gardens. Beasts again. Fresh ones.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I'm not allowed out.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "I didn't ask you. I'm telling Tlachi. You can do what you like.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "reyn", "text": "", "exit": "drop", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He drops out of sight. Tezca looks at the Weaver, then at the curtain over the doorway.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...The council always takes all morning.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Let's go.", "reply": ""}, {"text": "(Nod.)", "reply": ""}]}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "palace_court", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the corridor, Ollin is folding linens. He looks at them. He looks at the window. He sighs.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "ollin", "text": "I didn't see anything. Be back before the council ends, master. Please.", "choices": [], "emotion": "sad", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "chinampas", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the garden gate, Mazātl is waiting with his satchel, as if he'd been invited.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Beasts means bites. Bites means you need me.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "How did you even know?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "The flowers told me. ...And Reyn walked past the clinic muttering.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tochin pops up behind him, broom in hand.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "And me!", "choices": [], "emotion": "happy", "enter": "run", "from": "left", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi is already there, tepoztopilli on his shoulder, Reyn beside him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Young lord. You're meant to be in the palace.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then you'd better come with us, so I'm safe.", "choices": [], "emotion": "happy", "exit": "stay"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tlachi closes his eyes, just for a moment.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Shouts from the gardens.", "choices": []}),
          ("L", {"kind": "Stage", "speaker": "", "react": "quake"}),
          ("L", {"kind": "Stage", "speaker": "", "name": "Deer Servant Woman", "enter": "pass", "from": "right", "react": "flip"}),
          ("L", {"kind": "Stage", "speaker": "", "name": "Opossum Girl", "enter": "pass", "from": "right", "react": "flip"}),
          ("L", {"kind": "Stage", "speaker": "", "name": "Farmer", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "", "text": "Beasts in the rows! Run!", "choices": [], "emotion": "surprised", "name": "Farmer"}),
          ("L", {"kind": "Stage", "speaker": "", "name": "Farmer", "exit": "fade"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "You're bleeding! Go to Renzo's, he'll see to you!", "choices": [], "emotion": "surprised"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Stay close, young lord.", "choices": [], "emotion": "serious"}),
      ]),
      ("The Arrowhead in the Reeds", "chinampas", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, Mazātl kneels by a wounded Mossling, one hand on its moss. Reyn eases something from its side: a black arrowhead, heavy and sharp.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Iron. Nobody here works iron.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "Then who does?", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "And look at the tracks. They didn't wander in. Something was behind them, pushing. They weren't fleeing. They were driven.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca turns the arrowhead over in his hand. Far off, the council drum sounds again.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...The council.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Ollin is going to be so upset.", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "centerright"}),
      ]))

stage("1-3", "The Arrowhead", 3, 0.8, [],
      ("The Arrowhead", "council", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The council chamber, open to the sky. Huemac sits at the head of the ring of stone seats, broad and still, a jade sword across his knees. Around him Itzel, Yaotl the war chief and old Ameyal argue over the fires on the coast and the beasts in the market.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Double the watch on the causeways. Whatever is coming, it comes from the east.", "choices": [], "name": "Yaotl", "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "", "text": "And the stranger in the guest loft? Do we double the watch on them too?", "choices": [], "name": "Ameyal", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Footsteps on the stone. Tezca walks in, muddy to the knees, with Tlachi, Reyn, Mazātl, Tochin and the Weaver behind him. The chamber goes silent.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca crosses the floor and lays the black arrowhead at his father's feet.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I went out. I took the Weaver. The others came because I asked. Blame me.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The councillors murmur. Tezca stands very straight and waits for the storm. It doesn't come. Huemac picks up the arrowhead and turns it over.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Where?", "choices": [], "name": "Huemac", "emotion": "serious", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "The canal gardens, Great Chief. In a beast's side. Foreign iron. The beasts weren't fleeing the jungle. They were driven out of it.", "choices": [], "emotion": "serious", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Huemac looks at the arrowhead for a long time.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "And the stranger walks where it pleases, the day after it stepped out of the Sunstone. It cannot wander unwatched, Huemac.", "choices": [], "name": "Yaotl", "emotion": "angry"}),
          ("L", {"kind": "Say", "speaker": "", "text": "No. It cannot. You brought the Weaver here, Tezca. You found this. Then you'll carry what comes with it.", "choices": [], "name": "Huemac", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "From today you are the Weaver's keeper. Whatever they do is on your head.", "choices": [], "name": "Huemac", "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "Then I'll stay close to him.", "reply": "", "jump": "b1_0"}, {"text": "Then let's find who's driving the beasts.", "reply": "", "jump": "b1_1"}, {"text": "(Nod in silence.)", "reply": "", "jump": "b1_2"}]}),
          ("L", {"kind": "Label", "speaker": "", "text": "", "label": "b1_0", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "...You don't have to sound so sure.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Jump", "speaker": "", "text": "", "label": "b1_end", "choices": []}),
          ("L", {"kind": "Label", "speaker": "", "text": "", "label": "b1_1", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "At least one of you is thinking ahead.", "choices": [], "name": "Huemac", "emotion": "happy"}),
          ("L", {"kind": "Jump", "speaker": "", "text": "", "label": "b1_end", "choices": []}),
          ("L", {"kind": "Label", "speaker": "", "text": "", "label": "b1_2", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "It doesn't even speak.", "choices": [], "name": "Yaotl", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "They speak when they have something to say.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Jump", "speaker": "", "text": "", "label": "b1_end", "choices": []}),
          ("L", {"kind": "Label", "speaker": "", "text": "", "label": "b1_end", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Huemac holds the arrowhead out to his son.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "name": "Huemac", "text": "Keep it. Show it to anyone who might know where it was made.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "The city needs calming, and you need to learn it. Help where you're needed. Take the Weaver with you. And come back before dark.", "choices": [], "name": "Huemac", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Yes, Father.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Stage", "speaker": "", "text": "", "exit": "fade", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "As they leave, Tlachi lets out a breath he has been holding since they walked in.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "He didn't shout.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "I know. That was worse.", "choices": [], "emotion": "sad"}),
      ]))

stage("1-4", "Herbs for the Clinic", 3, 0.8, [[M, M], [C, M]],
      ("Herbs for the Clinic", "renzo_stall", [
          ("L", {"kind": "Stage", "speaker": "rowan", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Stage", "speaker": "", "name": "Farmer", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Behind Renzo's market stall, every mat in the clinic is taken by people hurt in the market and the canal gardens. Renzo, a big capybara with a bandaged arm and his sleeves rolled up, spoons broth into one patient. Beside him, Mazātl wraps a farmer's leg.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "renzo", "text": "Mind your feet. If you're not bleeding, sit down and I'll feed you. If you are, sit down and I'll feed you after.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left", "exit": "stay"}),
          ("L", {"kind": "Say", "speaker": "", "text": "I can walk. The maize won't wait.", "choices": [], "emotion": "serious", "name": "Farmer"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "It'll have to. That bite's as big as my hand. Hold still.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "", "text": "They came through the rows like a flood. Didn't even stop to eat. They just ran.", "choices": [], "emotion": "serious", "name": "Farmer"}),
          ("L", {"kind": "Say", "speaker": "", "text": "And there was a horn, out past the trees. Not one of ours.", "choices": [], "emotion": "serious", "name": "Farmer"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mazātl ties off the bandage. The farmer tests his leg, then sets an ear of maize beside Renzo's pot.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "For the next one.", "choices": [], "emotion": "happy", "name": "Farmer"}),
          ("L", {"kind": "Stage", "speaker": "", "name": "Farmer", "exit": "fade"}),
          ("L", {"kind": "Stage", "speaker": "hector", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Stage", "speaker": "reyn", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "My father told us to help where we're needed. So we all came: Tlachi, Reyn, Tochin and the Weaver too.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft", "exit": "stay"}),
          ("L", {"kind": "Say", "speaker": "renzo", "text": "The Weaver can carry a basket? Good. We're out of feverleaf and marigold. They grow on the herb plots out by the west causeway.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "I'll take you! I know which leaves are which!", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "renzo", "text": "Then go. And mind the beasts. They've been nosing round out there since yesterday.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He marks a tally on a post of the stall.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "renzo", "text": "That's twenty-three patched up so far. Twenty-three fed, too.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "chinampas", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "On the path to the herb plots, the reeds shake. Mosslings push out and block the way.", "choices": []}),
      ]))

stage("1-5", "Among the Herb Plots", 4, 0.8, [[M, C], [M, M, C]],
      ("Among the Herb Plots", "chinampas", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The herb plots, early afternoon. The Weaver holds an empty basket.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Marigold first, to clean the wounds. Then feverleaf, for the fevers. Renzo's mats are full.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Um. Something's eating the marigolds.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
      ]),
      ("Among the Herb Plots", "chinampas", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, Mazātl gathers the marigolds that are left and lays them in the Weaver's basket.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "That's the marigold. Now the feverleaf. It likes the shade.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Same tracks as yesterday. Still running from the coast.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Can I carry it? I won't drop it.", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "You'll drop it.", "choices": []}),
      ]))

stage("1-6", "Lanu's Patch", 4, 0.85, [[M, C, M], [T, M]],
      ("Lanu's Patch", "chinampas", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "In the shade at the end of the plots, a woolly opossum hangs by his tail from a branch, glaring at them upside down.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "Off. My. Plants.", "choices": [], "emotion": "angry", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We only need some feverleaf, for the clinic...", "choices": [], "emotion": "embarrassed", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "Everyone only needs some. Then there's none.", "choices": [], "emotion": "angry"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Mazātl kneels and looks closely at the patch, then gently straightens a crushed stem.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "You've been keeping the beetles off these. That's why they're the best ones here.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Lanu blinks.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "...Take three. Only three. From the edge.", "choices": [], "emotion": "embarrassed"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A rustle in the brush. Beasts.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "lanu", "text": "And get THOSE off my plants too.", "choices": [], "emotion": "angry"}),
      ]),
      ("Lanu's Patch", "chinampas", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, Lanu has gone back up his tree. A fourth stem of feverleaf lies on the path, neatly cut.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "He likes us.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "He tolerates us.", "choices": [], "enter": "fade", "at": "right"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "renzo_stall", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Back at the clinic, Renzo counts the stems and sets the water to boil.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "renzo", "text": "Four stems. He only ever gives three.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "renzo", "text": "Sit. Eat. Then there's an owl up by the temple with an empty schoolroom, and he could use some help.", "choices": [], "emotion": "happy"}),
      ]))

stage("1-7", "The Empty Schoolroom", 5, 0.85, [[C, M, C], [T, C]],
      ("The Empty Schoolroom", "school", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "A small schoolroom off the temple plaza. Rows of practice boards, and no children. Elden, an old owl with ink on his fingers, stands at the front lecturing to empty mats.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "...and that is why the planting calendar has twenty days in each... ah. Visitors. That's more than I've had all day.", "choices": [], "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Where is everyone?", "choices": [], "emotion": "confused", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "At home, and their parents won't let them out. The beasts came through the schoolyard yesterday. Frankly, I can't blame them.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He smooths the feathers over his brow.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "If someone were to walk them in, and clear the yard first, I might even get to teach.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then we'll do it. The Weaver and I.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "Splendid. I'll prepare a lesson on bravery. Short, I think. They'll have just seen some.", "choices": [], "emotion": "happy"}),
      ]))

stage("1-8", "Cuica's Dance", 6, 0.85, [[T, C, M], [C, T, C]],
      ("Cuica's Dance", "school", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Door to door, the crew gathers the children, but they won't walk past the broken fence. One starts to cry, then all of them.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "I saw a light on the water last night. It was too big for a canoe.", "choices": [], "emotion": "sad", "name": "Opossum Girl", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Stage", "speaker": "", "name": "Opossum Girl", "exit": "fade"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Then a beat of stamping feet: a coyote in feathers, fire-red fans open, comes spinning up the lane, already dancing.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "cuica", "text": "Twelve sad faces? On my street? Absolutely not.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He stamps a rhythm, claps twice, and fans out a step even the smallest child can copy. One giggles. Then they're all dancing behind him in a line, through the yard and into the schoolroom.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "How did you do that?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "cuica", "text": "Nobody stays scared while they're dancing, Prince. They're too busy watching their feet.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Inside, Elden starts the lesson. Before they go, he catches Tezca at the door.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "One more thing. I've been reading in the palace archive. An old record says that long ago, when the Sunstone was broken, one piece went south, as a gift between kings.", "choices": [], "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "A gift? Itzel said the shards were scattered.", "choices": [], "emotion": "awe"}),
          ("L", {"kind": "Say", "speaker": "elden", "text": "So it says. I mean to find out more. Come and see me again soon. I'll have it worked out by then.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "A last pack of beasts noses at the fence. Cuica keeps dancing, just out of reach.", "choices": []}),
      ]))

stage("1-9", "Ore for the Forge", 8, 0.9, [[T, C], [T, C, "glassfang_viper"]],
      ("Ore for the Forge", "garrick_forge", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Garrick's forge on the edge of the market: heat, sparks and humming. Garrick, a big lion, is hammering a bronze spearhead.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "garrick", "text": "The chief wants every guard on the walls armed by the next moon. Bronze, copper, obsidian. Can't forge what I haven't got, and my ore's stuck at the quarry gate.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "We'll bring it.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "garrick", "text": "Through the rough quarter? Beasts and worse. Keep your head down, Prince, and bring it back in one piece.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tezca shows him the arrowhead. Garrick stops humming.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "garrick", "text": "Iron. I couldn't make that if I tried. That came off a ship.", "choices": [], "emotion": "serious"}),
      ]),
      ("Breno's Mask", "market_rooftops", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "On a wall above the rough quarter, a weasel with a dark mask across his eyes is eating a guava.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "Before you say anything: no.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "You're the one with the mask.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "I was born with the mask. Nobody ever believes that.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He points the guava down the lane.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "Quarry gate's that way. Go right at the well. The beasts like the left.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "And if you see boot prints with nails in them, walk the other way.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Stage", "speaker": "breno", "exit": "dark"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He's gone before anyone can thank him. So is Tlachi's lunch.", "choices": []}),
      ]))

stage("1-10", "Mapach's Orders", 9, 0.95, [[G, B], ["iron_boar"]],
      ("Mapach's Orders", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "At the quarry gate, a raccoon with a courier's satchel is waiting with the ore porters.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "Ore for Garrick, order of the chief, forty baskets, deliver by sundown, and yes, before you ask, I've read it.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "You read the chief's orders?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "I read everything I carry. How else would I know which ones are urgent?", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He hands Tezca a letter.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "jasper", "text": "This one's yours, by the way. From Ollin. It says, and I'm quoting, 'Please come home before dark.'", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The quarry gate shudders. Something huge hits it from the other side.", "choices": []}),
          ("L", {"kind": "Stage", "react": "quake"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Bram comes running up the lane, rolling his bad shoulder.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "I heard something big was loose! Stand back, Weaver. This one's mine!", "choices": [], "emotion": "happy", "enter": "run", "from": "right", "at": "centerleft"}),
          ("L", {"kind": "Stage", "react": "quake"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The gate bursts. A boar the size of a house stands in the dust, foreign iron buried in its side.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "...All right. This one's ours.", "choices": [], "emotion": "surprised"}),
      ]),
      ("Mapach's Orders", "dusk", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The boar sinks to its knees, breathing hard.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "There, in its side. Hold him steady.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Easy. Easy. It's nearly out.", "choices": [], "emotion": "sad", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The iron comes free. The boar looks at Tochin for a long moment, then walks off toward the trees.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "Iron. The same as the arrowhead. Somebody's hurting them on purpose, to drive them at the city.", "choices": [], "emotion": "angry", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Say", "speaker": "bram", "text": "Three summers in the Pit, and that's the best fight I've ever had. I'm coming with you, Weaver.", "choices": [], "emotion": "happy", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The porters carry the ore back to the forge. You can hear Garrick humming from the end of the street.", "choices": []}),
      ]))

stage("1-11", "The Runner", 9, 0.95, [],
      ("The Runner", "palace_hall_night", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Evening. The council is sitting late, and Tezca and the Weaver are waiting beyond the pillars, reporting the day to Ollin, who is mostly relieved they're home.", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Feet slap on stone. A small mouse in a runner's sash comes flying up the corridor and nearly crashes into them.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "The Chief! I have to... the Chief!", "choices": [], "emotion": "surprised", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "council_eve", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He bursts in between the pillars. Tezca and the Weaver follow him.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "tavi", "text": "Great Chief! Raiders! They hit a village on the jungle road, one that pays you tribute. Broke into the granary. Took the young ones' food. Its chief says she'll speak only to the royal house.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "The council erupts.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "The east again. I said so.", "choices": [], "name": "Yaotl", "emotion": "angry", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "", "text": "I cannot leave the council. Not now.", "choices": [], "name": "Huemac", "emotion": "serious", "enter": "fade", "at": "centerleft"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He looks across the ring of seats at his son. Something passes over his face: the chief and the father arguing, and the chief winning.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "Tezca. You will go, in my name. Tlachi goes with you. Reyn. Mazātl, to heal. And the Weaver, since you are their keeper and they are yours.", "choices": [], "name": "Huemac", "emotion": "serious"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Me? You're sending me?", "choices": [], "emotion": "surprised", "enter": "fade", "at": "centerright"}),
          ("L", {"kind": "Say", "speaker": "", "text": "You carried the Weaver through a whole day without losing them. Carry this.", "choices": [], "name": "Huemac"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He grips Tezca's shoulder, briefly.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "", "text": "And come home.", "choices": [], "name": "Huemac", "emotion": "sad"}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Weaver... will you come?", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Choice", "speaker": "tezca_prince", "text": "", "choices": [{"text": "I stand beside you.", "reply": ""}, {"text": "(Step forward beside him.)", "reply": ""}]}),
          ("L", {"kind": "Say", "speaker": "tezca_prince", "text": "Then we leave at dawn.", "choices": [], "emotion": "happy"}),
      ]))

if __name__ == "__main__":
    main()
