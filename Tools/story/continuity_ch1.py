"""Chapter 1 continuity fixes (owner-approved 25 Dec 2026; doc "Chapters 1 and 2: continuity fixes",
https://claude.ai/artifact/NFQXYfW46iYaeLvfmSWqZW). Patches the Chapter 1 scenes in default_content.json in place
(campaign_ch1.py has the same changes for 1-3 and 1-4; 1-1's scenes live only in the content). Safe to run again.

    python3 -I Tools/story/continuity_ch1.py
"""
import json, os, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from campaign_ch1 import CONTENT

SWAPS = {
    "stage_1-1": [
        ("I'll explain later... he's new around here.", "I'll explain later... they're new around here."),
        ("A broad-shouldered wolf in metal armour", "A broad-shouldered wolf in bronze-studded armour"),
    ],
    "stage_1-1_out": [
        (" Long ago it was broken, and eight shards were lost. Until today they were all asleep.", " Until today, it had been asleep for a hundred years."),
    ],
    "stage_1-3": [
        ("I went out. I took the Weaver. Linden came too. That's all of it.", "I went out. I took the Weaver. The others came because I asked. Blame me."),
        ("the day after it fell out of the sky.", "the day after it stepped out of the wheel."),
    ],
    "stage_1-4": [
        ("My father sent us to help. I'm speaking for the Weaver.", "My father sent us to help. All of us, the Weaver too."),
        ("They grow on the herb plots past the chinampas.", "They grow on the herb plots out by the west causeway."),
    ],
}


def main():
    raw = open(CONTENT, encoding="utf-8").read()
    d = json.loads(raw)
    sc = {s["id"]: s for s in d["stories"]}
    n = 0
    for sid, swaps in SWAPS.items():
        for l in sc[sid]["lines"]:
            for a, b in swaps:
                if a in l.get("text", ""): l["text"] = l["text"].replace(a, b); n += 1
                for c in l.get("choices", []):
                    if a in c.get("reply", ""): c["reply"] = c["reply"].replace(a, b); n += 1
    # 1-1: Ollin looks the same in every scene (the young hero, not the adult cast art)
    for l in sc["stage_1-1_out"]["lines"]:
        if l.get("speaker") == "ollin" and l.get("name") == "Ollin": del l["name"]; n += 1
    # 1-3: Balam gives the arrowhead back, so Tezca still has it for Garrick (1-13) and Tochi (2-14)
    lines = sc["stage_1-3"]["lines"]
    if not any("Keep it. Show it" in l.get("text", "") for l in lines):
        at = next(i for i, l in enumerate(lines) if l.get("text", "").startswith("The city needs calming"))
        lines[at:at] = [
            {"kind": "Narrate", "speaker": "", "text": "Balam holds the arrowhead out to his son.", "choices": []},
            {"kind": "Say", "speaker": "", "name": "Balam", "text": "Keep it. Show it to anyone who might know where it was made.", "choices": [], "emotion": "serious"},
        ]
        n += 1
    with open(CONTENT, "w", encoding="utf-8") as f:
        f.write(json.dumps(d, ensure_ascii=False, indent=1) + ("\n" if raw.endswith("\n") else ""))
    print("changes:", n)


if __name__ == "__main__":
    main()
