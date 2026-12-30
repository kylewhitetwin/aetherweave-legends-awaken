"""Places the 27 story pictures in the campaign's scenes as Picture lines (label = file name; empty = put away).
Safe to run again, and to run after a campaign_ch*.py script has rebuilt its chapter: old Picture lines are removed first.
Each entry: scene, picture, the line it comes up before, the last line it stays for (None: to the end of the scene).
Usage: python3 Tools/story/pictures.py [--check]"""
import json, os, sys
CONTENT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets/Aetherweave/Content/default_content.json")
PLACES = [
 ("tut_prologue", "cg_01_first_sight", "You lie at the foot of a great round stone", "You're not what I asked for."),
 ("tut_prologue", "cg_27_mural_weaver", "A great ring of light.", "And I just pulled one out of it."),
 ("stage_1-1_out", "cg_02_father_kneels", "I'm sorry. I'm so sorry.", "We will make this right, together."),
 ("stage_2-8", "cg_09_yaretzi", "An old tamandua sits on the step", "His son. Not his warriors."),
 ("stage_3-6_after", "cg_03_white_plume", "Light rises round the warrior", "Where did he go?!"),
 ("stage_4-5", "cg_10_tochin_waves", "Tochin sits up, half asleep", "The shadow freezes."),
 ("stage_4-11", "cg_11_floor_bursts", "The floor bursts.", "Sorry! Wrong room!"),
 ("stage_5-9", "cg_12_star_calendar", "Chained to the calendar is", "You asked for us."),
 ("stage_5-8_after", "cg_29_mural_two_kings", "He wets his brush and wipes", "Look at their hands."),
 ("stage_6-9", "cg_13_drum_tower", "He climbs. At the top", "For a heartbeat, nothing."),
 ("stage_7-5", "cg_22_mural_builders", "The first wall: people in jaguar helmets", "They built it."),
 ("stage_7-5", "cg_23_mural_helpers", "The next wall: the Sunstone's heroes", "It was meant to help."),
 ("stage_7-5", "cg_24_mural_chains", "The next: more heroes.", "And then it wasn't."),
 ("stage_7-5", "cg_25_mural_breaking", "The next: cities burning", "Eight. Itzel said eight."),
 ("stage_7-5", "cg_26_mural_heart_north", "The last wall: one priest, alone", "That sword. It looks like my father's."),
 ("stage_7-10", "cg_04_blanket", "At dawn, Tezca looks out.", None),
 ("stage_8-10_after", "cg_15_great_bridge", "Six people walk out onto the bridge", "I'm in your way. Both of you."),
 ("stage_9-8_after", "cg_16_lagoon_shard", "Queen Jaci sets down her spear", "For longer than anyone remembers"),
 ("stage_10-5", "cg_17_empty_plaza", "Bram has gone ahead, alone", "This is the boar's."),
 ("stage_10-11", "cg_05_ring_of_spears", "Aldent walks through the ring", "My lord says: you carried his stones"),
 ("stage_11-4", "cg_06_six_in_chains", "A grey wolf warrior in white armour", "...The white warrior."),
 ("stage_11-23_after", "cg_18_a_hair_away", "The Weaver closes both hands round the shard", "The Weaver closes both hands round the shard"),
 ("stage_11-25", "cg_21_city_from_the_temple", "Later that night, at the top of the Sun Temple", "They watch the fires for a while."),
 ("stage_11-25", "cg_19_last_embrace", "Huemac stands, and pulls his son up", "Huemac stands, and pulls his son up"),
 ("stage_11-27b_after", "cg_07_father_falls", "Huemac's eyes are open.", None),
 ("stage_11-28b_after", "cg_20_wheel_breaks", "But the Sunstone is still burning", "Half of the Sunstone vanishes into light"),
 ("stage_11-30", "cg_08_far_shore", "The far shore of the lake, at sunrise.", "End of Act 1."),
]

# faces low in the picture: it slides up while the text box is open
UP = {"cg_21_city_from_the_temple": "up", "cg_07_father_falls": "up", "cg_08_far_shore": "up", "cg_02_father_kneels": "nudge", "cg_05_ring_of_spears": "nudge"}

def place(lines, name, first, last, blank):
    def find(t, a=0):
        hits = [i for i, l in enumerate(lines) if i >= a and (l.get("text") or "").startswith(t)]
        assert len(hits) == 1, (name, t, len(hits))
        return hits[0]
    a = find(first); b = len(lines) - 1 if last is None else find(last, a)
    # nothing may jump out of the picture past its closing line, or into the middle of it
    labels = {l["label"]: i for i, l in enumerate(lines) if l["kind"] == "Label"}
    for i, l in enumerate(lines):
        for t in [l.get("label")] * (l["kind"] == "Jump") + [c.get("jump") for c in l.get("choices") or [] if c.get("jump")]:
            assert (a <= i <= b) == (a <= labels[t] <= b), (name, "a jump crosses the picture", t)
    assert not any(l["kind"] == "Background" for l in lines[a:b + 1]), name
    if last is not None: lines.insert(b + 1, dict(blank, kind="Picture"))
    lines.insert(a, dict(blank, kind="Picture", label=name, **({"at": UP[name]} if name in UP else {})))

def main(check=False):
    raw = open(CONTENT, encoding="utf-8").read(); d = json.loads(raw)
    S = {s["id"]: s for s in d["stories"]}
    for s in d["stories"]: s["lines"] = [l for l in s["lines"] if l["kind"] != "Picture"]
    for sid, name, first, last in PLACES: place(S[sid]["lines"], name, first, last, {})
    out = json.dumps(d, ensure_ascii=False, indent=1) + ("\n" if raw.endswith("\n") else "")
    if check:
        assert out == raw, "story pictures are out of place: run python3 Tools/story/pictures.py"
        print("PASS Story pictures: all", len(PLACES), "are in their scenes, each put away or kept to the end"); return
    open(CONTENT, "w", encoding="utf-8").write(out)
    print(len(PLACES), "pictures placed")

if __name__ == "__main__": main("--check" in sys.argv)
