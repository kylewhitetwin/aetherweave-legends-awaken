#!/usr/bin/env python3
"""Add or replace single pictures in a hero's chibi set, leaving the rest as they are (29 Dec, for the farm pictures).
  python3 Tools/art/chibi_add.py <folder with hero_chibi/...png> [--scale renzo_chibi=1.2]
Feet points in Tools/art/chibi_overrides/<set>.json win over the measured ones (a digging stick reaches past the feet)."""
import argparse, glob, json, os, sys
import cv2, numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import chibi_import as ci
from defringe import defringe
def cut_gaps(rgba, spots):
    """White paper left between an arm and a tool becomes see-through: only at the spots (x, y, w, h) someone has looked at, since white fur looks the same."""
    if not spots: return rgba
    c = rgba[..., :3].astype(int); mn = c.min(-1)
    n, lab, st, _ = cv2.connectedComponentsWithStats(((mn > 240) & (c.max(-1) - mn < 12) & (rgba[..., 3] > 200)).astype(np.uint8), connectivity=8)
    kill = np.zeros(mn.shape, np.uint8)
    for i in range(1, n):
        x, y, w, h = st[i, :4]
        if any(x < a + c and a < x + w and y < b + d and b < y + h and w <= c + 12 and h <= d + 12 for a, b, c, d in spots): kill[lab == i] = 1
    if not kill.any(): return rgba
    near = (cv2.dilate(kill, np.ones((5, 5), np.uint8)) > 0) & (mn > 200); out = rgba.copy()
    a = out[..., 3].astype(np.float32); a[(kill > 0) | near] = 0; a = np.minimum(out[..., 3], cv2.GaussianBlur(a, (3, 3), 0)); out[..., 3] = a.astype(np.uint8)
    return out

def load(f):
    """Muse's pictures come already cut out: used as they are (chibi_import's floor remover eats white fur)."""
    a = np.array(Image.open(f).convert("RGBA"))
    return a if a.shape[:2] == (ci.CANVAS, ci.CANVAS) and (a[..., 3] < 250).mean() > .05 else ci.load_pose(f)

FARM_SIZE = 512   # the farm shows a hero about 350 dots tall: half size keeps the phone build small
ap = argparse.ArgumentParser(); ap.add_argument("folder"); ap.add_argument("--scale", action="append", default=[]); ap.add_argument("--out", help="another BattleSprites folder (the later forms: Private/Resources/BattleSprites on the PC, never the repo)"); ap.add_argument("--overrides"); a = ap.parse_args()
if a.out: ci.OUT_ROOT = a.out
if a.overrides: ci.OVR_ROOT = a.overrides
scale = dict(s.split("=") for s in a.scale)
for d in sorted(glob.glob(os.path.join(a.folder, "*_chibi"))):
    sid = os.path.basename(d); out = os.path.join(ci.OUT_ROOT, sid); sj = os.path.join(out, "set.json")
    if not os.path.exists(sj): print("no set", sid); continue
    js = json.load(open(sj)); op = os.path.join(ci.OVR_ROOT, sid + ".json"); ovr = json.load(open(op)) if os.path.exists(op) else {}
    for f in sorted(glob.glob(os.path.join(d, "*.png"))):
        pid = os.path.basename(f)[:-4]
        if pid not in ci.POSES: print("unknown pose", f); continue
        rgba = defringe(cut_gaps(load(f), ovr.get(pid, {}).get("gaps")))[0]; k = float(scale.get(sid, 1))
        if k != 1:
            p = ci.measure(pid, rgba); n = round(ci.CANVAS * k); big = Image.fromarray(rgba).resize((n, n), Image.LANCZOS); im = Image.new("RGBA", (ci.CANVAS, ci.CANVAS))
            b = p["bbox"]; cx = (b[0] + b[2]) / 2 * k; im.paste(big, (round(ci.CANVAS / 2 - cx), round(985 - b[3] * k))); rgba = np.array(im)
        im = Image.fromarray(rgba); farm = pid.startswith("farm_")
        (im.resize((FARM_SIZE, FARM_SIZE), Image.LANCZOS) if farm else im).save(os.path.join(out, pid + ".png"), optimize=True)
        p = ci.measure(pid, rgba)
        if farm: p["anchor"][0] = float(np.median(np.nonzero(rgba[..., 3] > 128)[1])); p["lying"] = False   # his body's middle: a coa's blade isn't a foot
        if pid == "farm_dig":   # the blade digs in lower than his feet: he stands on his feet
            ys, xs = np.nonzero(rgba[..., 3] > 128); tip = float(np.median(xs[ys >= ys.max() - 4]))
            if tip > p["anchor"][0] + 60: p["anchor"][1] = int(ys[xs < tip - 45].max())
        p.update({x: v for x, v in ovr.get(pid, {}).items() if x not in ("holes", "gaps")})
        js["poses"] = [q for q in js["poses"] if q["id"] != pid] + [p]
        if pid == "idle": js["poses"].sort(key=lambda q: q["id"] != "idle")
        print(sid, pid, "anchor", p["anchor"], "bbox", p["bbox"], "lying", p["lying"])
    json.dump(js, open(sj, "w"), indent=1)
