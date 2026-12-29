#!/usr/bin/env python3
"""Add or replace single pictures in a hero's chibi set, leaving the rest as they are (29 Dec, for the farm pictures).
  python3 Tools/art/chibi_add.py <folder with hero_chibi/...png> [--scale renzo_chibi=1.2]
Feet points in Tools/art/chibi_overrides/<set>.json win over the measured ones (a digging stick reaches past the feet)."""
import argparse, glob, json, os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import chibi_import as ci
from defringe import defringe
ap = argparse.ArgumentParser(); ap.add_argument("folder"); ap.add_argument("--scale", action="append", default=[]); a = ap.parse_args()
scale = dict(s.split("=") for s in a.scale)
for d in sorted(glob.glob(os.path.join(a.folder, "*_chibi"))):
    sid = os.path.basename(d); out = os.path.join(ci.OUT_ROOT, sid); sj = os.path.join(out, "set.json")
    if not os.path.exists(sj): print("no set", sid); continue
    js = json.load(open(sj)); op = os.path.join(ci.OVR_ROOT, sid + ".json"); ovr = json.load(open(op)) if os.path.exists(op) else {}
    for f in sorted(glob.glob(os.path.join(d, "*.png"))):
        pid = os.path.basename(f)[:-4]
        if pid not in ci.POSES: print("unknown pose", f); continue
        rgba = defringe(ci.load_pose(f))[0]; k = float(scale.get(sid, 1))
        if k != 1:
            p = ci.measure(pid, rgba); n = round(ci.CANVAS * k); big = Image.fromarray(rgba).resize((n, n), Image.LANCZOS); im = Image.new("RGBA", (ci.CANVAS, ci.CANVAS))
            b = p["bbox"]; cx = (b[0] + b[2]) / 2 * k; im.paste(big, (round(ci.CANVAS / 2 - cx), round(985 - b[3] * k))); rgba = np.array(im)
        Image.fromarray(rgba).save(os.path.join(out, pid + ".png"), optimize=True)
        p = ci.measure(pid, rgba); p.update({x: v for x, v in ovr.get(pid, {}).items() if x != "holes"})
        js["poses"] = [q for q in js["poses"] if q["id"] != pid] + [p]
        if pid == "idle": js["poses"].sort(key=lambda q: q["id"] != "idle")
        print(sid, pid, "anchor", p["anchor"], "bbox", p["bbox"], "lying", p["lying"])
    json.dump(js, open(sj, "w"), indent=1)
