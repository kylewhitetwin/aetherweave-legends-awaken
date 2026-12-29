"""How much of each mission is narrated: python3 Tools/story/talk.py 9 10   (words; about 35-45% is good)"""
import json, os, sys
d = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets/Aetherweave/Content/default_content.json"), encoding="utf-8")); S = {s["id"]: s for s in d["stories"]}
for st in d["stages"]:
    if str(st["chapter"] + 1) not in sys.argv[1:]: continue
    w = {"Narrate": 0, "Say": 0}
    for k in ("intro", "outro"):
        for l in (S.get(st.get(k) or "") or {"lines": []})["lines"]:
            if l["kind"] in w: w[l["kind"]] += len((l.get("text") or "").split())
    if sum(w.values()): print("%-6s %-28s %3d%% narrated of %d words" % (st["id"], st["name"][:28], 100 * w["Narrate"] / sum(w.values()), sum(w.values())))
