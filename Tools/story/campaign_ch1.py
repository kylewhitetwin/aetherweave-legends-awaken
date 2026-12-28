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
          ("N", "Morning in the sanctum. Sunlight falls through the roof onto the Sunwheel, still faintly glowing. Itzel, the High Priestess, circles the Weaver slowly, her white feathers rustling."),
          ("S", "Itzel", "serious", "No fur. No feathers. No scales. And the wheel chose this."),
          ("S", "tezca_prince", "embarrassed", "The wheel chose them. I just turned it."),
          ("S", "Itzel", "angry", "You turned what no one has turned in fifty years. Your father has forgiven you. The sun may take longer."),
          ("N", "A drum sounds from the palace. Itzel turns away."),
          ("S", "Itzel", "serious", "The council sits. You will stay inside the palace, Prince, both of you, until it is decided what this stranger is."),
          ("N", "She sweeps out. Tezca lets out a long breath."),
          ("BG", "palace_day"),
          ("N", "Later that morning, in the guest loft. A pebble skips across the floor. Reyn is crouched on the ledge outside the open window."),
          ("S", "reyn", "serious", "More tracks at the canal gardens. Beasts again. Fresh ones."),
          ("S", "tezca_prince", "sad", "I'm not allowed out."),
          ("S", "reyn", None, "I didn't ask you. I'm telling Tlachi. You can do what you like."),
          ("N", "He drops out of sight. Tezca looks at the Weaver, then at the door."),
          ("S", "tezca_prince", "happy", "...The council always takes all morning."),
          ("C", "tezca_prince", [("Let's go.", ""), ("(Nod.)", "")]),
          ("BG", "palace_court"),
          ("N", "In the corridor, Ollin is folding linens. He looks at them. He looks at the window. He sighs."),
          ("S", "ollin", "sad", "I didn't see anything. Be back before the council ends, master. Please."),
          ("BG", "chinampas"),
          ("N", "At the garden gate, Mazātl is waiting with his satchel, as if he'd been invited."),
          ("S", "rowan", "happy", "Beasts means bites. Bites means you need me."),
          ("S", "tezca_prince", "surprised", "How did you even know?"),
          ("S", "rowan", "happy", "The flowers told me. ...And Reyn walked past the clinic muttering."),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Tochin pops up behind him, broom in hand.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "And me!", "choices": [], "emotion": "happy", "enter": "run", "from": "left", "at": "centerright"}),
          ("N", "Tlachi is already there, tepoztopilli on his shoulder, Reyn beside him."),
          ("S", "hector", "serious", "Young lord. You're meant to be in the palace."),
          ("S", "tezca_prince", "happy", "Then you'd better come with us, so I'm safe."),
          ("N", "Tlachi closes his eyes, just for a moment."),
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
          ("N", "Afterwards, Mazātl kneels by a wounded Mossling, one hand on its moss. Reyn eases something from its side: a black arrowhead, heavy and sharp."),
          ("S", "reyn", "serious", "Iron. Nobody here works iron."),
          ("S", "hector", "serious", "Then who does?"),
          ("S", "reyn", "serious", "And look at the tracks. They didn't wander in. Something was behind them, pushing. They weren't fleeing. They were driven."),
          ("N", "Tezca turns the arrowhead over in his hand. Far off, the council drum sounds again."),
          ("S", "tezca_prince", "surprised", "...The council."),
          ("S", "rowan", "embarrassed", "Ollin is going to be so upset."),
      ]))

stage("1-3", "The Arrowhead", 3, 0.8, [],
      ("The Arrowhead", "council", [
          ("N", "The council chamber, open to the sky. Balam sits at the head of the ring of stone seats, broad and still, a jade sword across his knees. Around him Itzel, Yaotl the war chief and old Ameyal argue over the fires on the coast and the beasts in the market."),
          ("S", "Yaotl", "serious", "Double the watch on the causeways. Whatever is coming, it comes from the east."),
          ("S", "Ameyal", None, "And the stranger in the guest loft? Do we double the watch on them too?"),
          ("N", "Footsteps on the stone. Tezca walks in, muddy to the knees, with Tlachi, Reyn, Mazātl, Tochin and the Weaver behind him. The chamber goes silent."),
          ("N", "Tezca crosses the floor and lays the black arrowhead at his father's feet."),
          ("S", "tezca_prince", "serious", "I went out. I took the Weaver. The others came because I asked. Blame me."),
          ("N", "The councillors murmur. Tezca stands very straight and waits for the storm. It doesn't come. Balam picks up the arrowhead and turns it over."),
          ("S", "Balam", "serious", "Where?"),
          ("S", "reyn", "serious", "The canal gardens, Great Chief. In a beast's side. Foreign iron. The beasts weren't fleeing the jungle. They were driven out of it."),
          ("N", "Balam looks at the arrowhead for a long time."),
          ("S", "Yaotl", "angry", "And the stranger walks where it pleases, the day after it stepped out of the wheel. It cannot wander unwatched, Balam."),
          ("S", "Balam", "serious", "No. It cannot. You brought the Weaver here, Tezca. You found this. Then you'll carry what comes with it."),
          ("S", "Balam", "serious", "From today you are the Weaver's keeper. Whatever they do is on your head."),
          ("CB", "tezca_prince", [
              ("Then I'll stay close to him.", [("S", "tezca_prince", "embarrassed", "...You don't have to sound so sure.")]),
              ("Then let's find who's driving the beasts.", [("S", "Balam", "happy", "At least one of you is thinking ahead.")]),
              ("(Nod in silence.)", [("S", "Yaotl", "serious", "It doesn't even speak."), ("S", "tezca_prince", "serious", "They speak when they have something to say.")]),
          ]),
          ("N", "Balam holds the arrowhead out to his son."),
          ("S", "Balam", "serious", "Keep it. Show it to anyone who might know where it was made."),
          ("S", "Balam", "serious", "The city needs calming, and you need to learn it. Help where you're needed. Take the Weaver with you. And come back before dark."),
          ("S", "tezca_prince", "serious", "Yes, Father."),
          ("N", "As they leave, Tlachi lets out a breath he has been holding since they walked in."),
          ("S", "hector", "surprised", "He didn't shout."),
          ("S", "tezca_prince", "sad", "I know. That was worse."),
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
      ]), None)

stage("1-5", "Among the Herb Plots", 4, 0.8, [[M, C], [M, M, C]],
      ("Among the Herb Plots", "chinampas", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "The herb plots, early afternoon. The Weaver holds an empty basket.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "Marigold first, to clean the wounds. Then feverleaf, for the fevers. Renzo has twenty-three people waiting.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Um. Something's eating the marigolds.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "right"}),
      ]),
      ("Among the Herb Plots", "chinampas", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "Afterwards, Mazātl gathers the marigolds that are left and lays them in the Weaver's basket.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "rowan", "text": "That's the marigold. Now the feverleaf. It likes the shade.", "choices": [], "emotion": "happy", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "pip", "text": "Can I carry it? I won't drop it.", "choices": [], "emotion": "happy", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "reyn", "text": "You'll drop it.", "choices": [], "enter": "fade", "at": "right"}),
      ]))

stage("1-6", "Lanu's Patch", 4, 0.85, [[M, C, M], [T, M]],
      ("Lanu's Patch", "chinampas", [
          ("N", "In the shade at the end of the plots, a woolly possum hangs by his tail from a branch, glaring at them upside down."),
          ("S", "lanu", "angry", "Off. My. Plants."),
          ("S", "tezca_prince", "embarrassed", "We only need some feverleaf, for the clinic..."),
          ("S", "lanu", "angry", "Everyone only needs some. Then there's none."),
          ("N", "Mazātl kneels and looks closely at the patch, then gently straightens a crushed stem."),
          ("S", "rowan", "happy", "You've been keeping the beetles off these. That's why they're the best ones here."),
          ("N", "Lanu blinks."),
          ("S", "lanu", "embarrassed", "...Take three. Only three. From the edge."),
          ("N", "A rustle in the brush. Beasts."),
          ("S", "lanu", "angry", "And get THOSE off my plants too."),
      ]),
      ("Lanu's Patch", "chinampas", [
          ("N", "Afterwards, Lanu has gone back up his tree. A fourth stem of feverleaf lies on the path, neatly cut."),
          ("S", "rowan", "happy", "He likes us."),
          ("S", "reyn", None, "He tolerates us."),
          ("L", {"kind": "Background", "speaker": "", "text": "", "bg": "renzo_stall", "choices": []}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "Back at the clinic, Renzo counts the stems and sets the water to boil.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "renzo", "text": "Four stems. He only ever gives three.", "choices": [], "emotion": "surprised", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Say", "speaker": "renzo", "text": "Sit. Eat. Then there's an owl up by the temple with an empty schoolroom, and he could use some help.", "choices": [], "emotion": "happy"}),
      ]))

stage("1-7", "The Empty Schoolroom", 5, 0.85, [[C, M, C], [T, C]],
      ("The Empty Schoolroom", "school", [
          ("N", "A small schoolroom off the temple plaza. Rows of practice boards, and no children. Elden, an old owl with ink on his fingers, stands at the front lecturing to empty mats."),
          ("S", "elden", None, "...and that is why the planting calendar has twenty days in each... ah. Visitors. That's more than I've had all day."),
          ("S", "tezca_prince", "confused", "Where is everyone?"),
          ("S", "elden", "sad", "At home, and their parents won't let them out. The beasts came through the schoolyard yesterday. Frankly, I can't blame them."),
          ("N", "He smooths the feathers over his brow."),
          ("S", "elden", None, "If someone were to walk them in, and clear the yard first, I might even get to teach."),
          ("S", "tezca_prince", "serious", "Then we'll do it. The Weaver and I."),
          ("S", "elden", "happy", "Splendid. I'll prepare a lesson on bravery. Short, I think. They'll have just seen some."),
      ]), None)

stage("1-8", "Cuica's Dance", 6, 0.85, [[T, C, M], [C, T, C]],
      ("Cuica's Dance", "school", [
          ("N", "Door to door, the crew gathers the children, but they won't walk past the broken fence. One starts to cry, then all of them."),
          ("L", {"kind": "Say", "speaker": "", "text": "I saw a light on the water last night. It was too big for a canoe.", "choices": [], "emotion": "sad", "name": "Opossum Girl", "enter": "fade", "at": "center"}),
          ("L", {"kind": "Stage", "speaker": "", "name": "Opossum Girl", "exit": "fade"}),
          ("N", "Then a beat of stamping feet: a coyote in feathers, fire-red fans open, comes spinning up the lane, already dancing."),
          ("S", "cuica", "happy", "Twelve sad faces? On my street? Absolutely not."),
          ("N", "He stamps a rhythm, claps twice, and fans out a step even the smallest child can copy. One giggles. Then they're all dancing behind him in a line, through the yard and into the schoolroom."),
          ("S", "tezca_prince", "surprised", "How did you do that?"),
          ("S", "cuica", "happy", "Nobody stays scared while they're dancing, Prince. They're too busy watching their feet."),
          ("N", "Inside, Elden starts the lesson. Before they go, he catches Tezca at the door."),
          ("S", "elden", "serious", "One more thing. I've been reading in the palace archive. An old record says that long ago, when the Sunwheel was broken, one piece went south, as a gift between kings."),
          ("S", "tezca_prince", "awe", "A gift? Itzel said the shards were scattered."),
          ("S", "elden", None, "So it says. I mean to find out more. Come and see me again soon. I'll have it worked out by then."),
          ("N", "A last pack of beasts noses at the fence. Cuica keeps dancing, just out of reach."),
      ]), None)

# the Glassfang Viper comes last, alone (Kyle, 28 Dec)
stage("1-9", "Ore for the Forge", 8, 0.9, [[T, C], [T, C, "glassfang_viper"]],
      ("Ore for the Forge", "garrick_forge", [
          ("N", "Garrick's forge on the edge of the market: heat, sparks and humming. Garrick, a big lion, is hammering a bronze spearhead."),
          ("S", "garrick", "serious", "The chief wants every guard on the walls armed by the next moon. Bronze, copper, obsidian. Can't forge what I haven't got, and my ore's stuck at the quarry gate."),
          ("S", "tezca_prince", "serious", "We'll bring it."),
          ("S", "garrick", "happy", "Through the rough quarter? Beasts and worse. Mind your feet, Prince, and bring it back in one piece."),
          ("N", "Tezca shows him the arrowhead. Garrick stops humming."),
          ("S", "garrick", "serious", "Iron. I couldn't make that if I tried. That came off a ship."),
      ]),
      ("Breno's Mask", "market_rooftops", [
          ("L", {"kind": "Narrate", "speaker": "", "text": "On a wall above the rough quarter, a weasel with a dark mask across his eyes is eating a guava.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "Before you say anything: no.", "choices": [], "emotion": "serious", "enter": "fade", "at": "left"}),
          ("L", {"kind": "Say", "speaker": "hector", "text": "You're the one with the mask.", "choices": [], "emotion": "serious", "enter": "fade", "at": "right"}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "I was born with the mask. Nobody ever believes that.", "choices": [], "emotion": "sad"}),
          ("L", {"kind": "Narrate", "speaker": "", "text": "He points the guava down the lane.", "choices": []}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "Quarry gate's that way. Go right at the well. The beasts like the left.", "choices": [], "emotion": "happy"}),
          ("L", {"kind": "Say", "speaker": "breno", "text": "And if you see boot prints with nails in them, walk the other way.", "choices": [], "emotion": "serious"}),
          ("L", {"kind": "Stage", "speaker": "breno", "exit": "fade"}),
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
          ("N", "Evening. The council is sitting late, and Tezca and the Weaver are waiting beyond the pillars, reporting the day to Ollin, who is mostly relieved they're home."),
          ("N", "Feet slap on stone. A small mouse in a runner's sash comes flying up the corridor and nearly crashes into them."),
          ("S", "tavi", "surprised", "The Chief! I have to... the Chief!"),
          ("BG", "council"),
          ("N", "He bursts in between the pillars. Tezca and the Weaver follow him."),
          ("S", "tavi", "serious", "Great Chief! Raiders! They hit a village on the jungle road, one that pays you tribute. Broke into the granary. Took the young ones' food. Its chief says she'll speak only to the royal house."),
          ("N", "The council erupts."),
          ("S", "Yaotl", "angry", "The east again. I said so."),
          ("S", "Balam", "serious", "I cannot leave the council. Not now."),
          ("N", "He looks across the ring of seats at his son. Something passes over his face: the chief and the father arguing, and the chief winning."),
          ("S", "Balam", "serious", "Tezca. You will go, in my name. Tlachi goes with you. Reyn. Mazātl, to heal. And the Weaver, since you are their keeper and they are yours."),
          ("S", "tezca_prince", "surprised", "Me? You're sending me?"),
          ("S", "Balam", None, "You carried the Weaver through a whole day without losing them. Carry this."),
          ("N", "He grips Tezca's shoulder, briefly."),
          ("S", "Balam", "sad", "And come home."),
          ("S", "tezca_prince", "serious", "Weaver... will you come?"),
          ("C", "tezca_prince", [("I stand beside you.", ""), ("(Step forward beside him.)", "")]),
          ("S", "tezca_prince", "happy", "Then we leave at dawn."),
      ]), None)

CHAPTERS = [
    "Chapter I · The Rising Sun", "Chapter II · The Jungle Road", "Chapter III · Tetzcatlan", "Chapter IV · Tlaxcatlan",
    "Chapter V · Ek'chan", "Chapter VI · Chalchapan", "Chapter VII · The Olmec Ruins", "Chapter VIII · Intipacha",
    "Chapter IX · Paranatuba", "Chapter X · Ehecatepec", "Chapter XI · The Siege of Tonatitlan",
]


def main():
    raw = open(CONTENT, encoding="utf-8").read()
    d = json.loads(raw)
    old = d["stages"]
    trial = next((s for s in old if s["id"] == "3-5"), None)
    keep_ids = {"stage_1-1", "stage_1-1_out"}
    old_scenes = set()
    for s in old:
        for k in ("intro", "outro"):
            if s.get(k): old_scenes.add(s[k])
    new_stages = [next(s for s in old if s["id"] == "1-1")]
    new_scenes = []
    for sid, name, level, power, waves, intro, outro in STAGES:
        st = {"id": sid, "name": name, "chapter": 0, "level": level, "boss": False,
              "intro": "", "outro": "", "power": power,
              "waves": [{"enemies": w} for w in waves]}
        if intro: st["intro"] = "stage_" + sid; new_scenes.append(scene("stage_" + sid, *intro))
        if outro: st["outro"] = "stage_" + sid + "_after"; new_scenes.append(scene("stage_" + sid + "_after", *outro))
        new_stages.append(loans.apply(st))
    # the banner trials fight a fixed level-28 set of waves: kept as a hidden stage outside the campaign (chapter -1)
    if trial:
        t = dict(trial); t["id"] = "trial"; t["name"] = "Trial"; t["chapter"] = -1; t["intro"] = ""; t["outro"] = ""; t["boss"] = False
        new_stages.append(t)
    d["stages"] = new_stages
    d["stories"] = [s for s in d["stories"] if not (s["id"] in old_scenes and s["id"] not in keep_ids)] + new_scenes
    d["chapters"] = CHAPTERS
    d["recaps"] = []
    gates = {"hildergrant": "2-3", "marrek": "11-4"}
    for b in d["bonusStories"]:
        b["stage"] = gates.get(b["hero"], "")
    with open(CONTENT, "w", encoding="utf-8") as f:
        f.write(json.dumps(d, ensure_ascii=False, indent=1) + ("\n" if raw.endswith("\n") else ""))
    print("stages:", [s["id"] for s in new_stages])
    print("scenes added:", len(new_scenes), " removed:", len(old_scenes - keep_ids))


if __name__ == "__main__":
    main()
