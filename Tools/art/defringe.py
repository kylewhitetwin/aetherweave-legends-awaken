"""Trim the thin white halo a white-background cut-out leaves along the art's edge.
Usage: python3 Tools/art/defringe.py [--dry] file.png ...
A pixel is trimmed when it is pale (min channel > 200, little colour), lies within 3.5 px of transparency
sits within
3 px of coloured art, and has no pale surface behind it (no pale pixel 5-9 px in from the edge nearby).
That keeps real white edges: white fur, feathers, smoke, blades. A pale run that strays more than 3 px from the art
(whiskers, smoke wisps, line icons) is kept whole. The new edge is softened.
Prints the number of trimmed pixels per file. Skips mostly-white art. Not for designed graphics (Icons, UI, Textures). Run it once on art that has a halo."""
import sys
import numpy as np, cv2
from PIL import Image

def defringe(rgba):
    a = rgba[..., 3]
    c = rgba[..., :3].astype(np.int16); mn, mx = c.min(-1), c.max(-1)
    solid = a >= 30
    if (solid & (mn > 200) & (mx - mn < 30)).sum() > 0.25 * max(1, solid.sum()):
        return rgba.copy(), 0      # mostly white art (white fur, feathers): a halo can't be told from the art
    tr = (~solid).astype(np.uint8)
    dist = cv2.distanceTransform(1 - tr, cv2.DIST_L2, 5)
    pale = solid & (mn > 200) & (mx - mn < 30)
    band = pale & (dist <= 3.5)
    # pale surface behind the edge (white fur, feathers, smoke): keep its edge
    inner = (pale & (dist >= 4) & (dist <= 9)).astype(np.uint8)
    behind = cv2.dilate(inner, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (13, 13))) > 0
    art = (solid & ~pale).astype(np.uint8)
    near_art = cv2.dilate(art, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7))) > 0
    cand = (band & ~behind).astype(np.uint8)
    # a halo hugs the art all along; a thin pale thing of its own (whiskers, smoke wisps, line icons) runs away from it
    n, lab, st, _ = cv2.connectedComponentsWithStats(cand, connectivity=8)
    if n <= 1: return rgba.copy(), 0
    tot = np.bincount(lab.ravel(), minlength=n)
    hug = np.bincount(lab[near_art].ravel(), minlength=n)
    ok = (hug >= 0.9 * tot); ok[0] = False
    kill = ok[lab] & near_art
    out = rgba.copy()
    if not kill.any(): return out, 0
    al = out[..., 3].astype(np.float32); al[kill] = 0
    ring = (cv2.dilate(kill.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0) & ~kill & solid & (mn > 170)
    al[ring] *= 0.6
    out[..., 3] = al.astype(np.uint8); out[kill] = 0
    return out, int(kill.sum())


if __name__ == "__main__":
    dry = "--dry" in sys.argv
    for f in [x for x in sys.argv[1:] if x != "--dry"]:
        a = np.array(Image.open(f).convert("RGBA"))
        b, n = defringe(a)
        if n:
            print(n, f)
            if not dry: Image.fromarray(b).save(f)
