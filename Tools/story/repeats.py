"""Finds phrases a chapter leans on: python3 Tools/story/repeats.py 10 [least words, 4] [least times, 2]"""
import json, os, re, sys, collections
d = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets/Aetherweave/Content/default_content.json"), encoding="utf-8"))
ch = sys.argv[1]; n = int(sys.argv[2]) if len(sys.argv) > 2 else 4; k = int(sys.argv[3]) if len(sys.argv) > 3 else 2
seen = collections.defaultdict(list)
for s in d["stories"]:
    m = re.match(r"stage_(%s-\d+)" % ch, s["id"])
    if not m: continue
    for l in s["lines"]:
        for t in [l.get("text") or ""] + [c["reply"] for c in l.get("choices") or [] if c.get("reply")]:
            for part in re.split(r"[.!?:;\"]", t.lower()):
                w = re.findall(r"[\w'āī]+", part)
                for i in range(len(w) - n + 1): seen[" ".join(w[i:i + n])].append(m.group(1))
for p, at in sorted(seen.items(), key=lambda x: (-len(x[1]), x[0])):
    if len(at) >= k: print(len(at), p, "|", " ".join(at))
