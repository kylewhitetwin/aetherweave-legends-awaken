"""Clear a white fringe from a cut-out whose own outline has NO white fur, feathers or cloth on it (Reyn, 27 Dec).

Usage: python3 Tools/art/clean_white_fringe.py [--check out_dir] file.png ...
Stronger than clean_white_edges.py (made for art with real white feathers): every pale, colourless pixel reached from
the outside goes, enclosed pure-white gaps go, and the edge takes the art's own colour with a soft alpha.
Eyes, teeth and beads inside the figure are not reached. Look at the result before saving; run it once, on original art."""
import os, sys
import cv2
import numpy as np

def spread(im):
    c = im[..., :3].astype(np.int16); return c.min(-1), c.max(-1) - c.min(-1)

def drop_small(im, share):
    n, lab, st, _ = cv2.connectedComponentsWithStats((im[..., 3] >= 12).astype(np.uint8), connectivity=8)
    if n > 2: im[np.array([True] + [st[i, 4] < share * st[1:, 4].max() for i in range(1, n)])[lab]] = 0

def clean(im, gap=26):
    im = im.copy(); im[im[..., 3] < 24] = 0
    # pale and colourless, joined to the outside
    mn, sp = spread(im); solid = im[..., 3] > 0
    pale = solid & (mn >= 158) & (sp <= 42)
    n, lab, st, _ = cv2.connectedComponentsWithStats(pale.astype(np.uint8), connectivity=4)
    out = cv2.dilate(np.pad((~solid).astype(np.uint8), 1, constant_values=0), np.ones((3, 3), np.uint8))[1:-1, 1:-1] > 0
    kill = np.bincount(lab[out & pale], minlength=n) > 0; kill[0] = False
    # closed gaps: flat pure white
    pure = np.bincount(lab[pale & (mn >= 240) & (sp <= 10)], minlength=n)
    for i in range(1, n):
        if pure[i] >= gap and pure[i] >= 0.5 * st[i, 4]: kill[i] = True
    im[kill[lab]] = 0
    # what is left of the blend: the art's own colour, and an alpha from how near white the pixel was
    for k in range(3):
        solid = im[..., 3] > 0
        dist = cv2.distanceTransform(np.pad(solid.astype(np.uint8), 1, constant_values=1), cv2.DIST_L2, 5)[1:-1, 1:-1]
        f = im[..., :3].astype(np.float32)
        inner = (solid & (dist > 2.2) & (dist < 7)).astype(np.float32)
        den = cv2.blur(inner, (9, 9)); I = cv2.blur(f * inner[..., None], (9, 9)) / np.maximum(den, 1e-4)[..., None]
        band = solid & (dist <= 2.2) & (den > 0.03)
        dI, dC = 255 - I, 255 - f
        t = np.clip((dI * dC).sum(-1) / np.maximum((dI * dI).sum(-1), 1), 0, 1)
        fix = band & (f.min(-1) > I.min(-1) + 24) & (f.mean(-1) > I.mean(-1) + 20)
        im[..., :3][fix] = np.clip(I, 0, 255)[fix].astype(np.uint8)
        im[..., 3][fix] = (im[..., 3][fix] * np.clip((t[fix] - 0.1) / 0.8, 0.15, 1)).astype(np.uint8)
        im[im[..., 3] < 24] = 0
    drop_small(im, 0.0006)
    return im

if __name__ == "__main__":
    a = sys.argv[1:]; o = None
    if a and a[0] == "--check": o = a[1]; a = a[2:]; os.makedirs(o, exist_ok=True)
    for p in a:
        im = cv2.imread(p, cv2.IMREAD_UNCHANGED); r = clean(im)
        print(os.path.basename(p), "cleared", int(((im[..., 3] > 0) & (r[..., 3] == 0)).sum()), "px")
        cv2.imwrite(os.path.join(o, os.path.basename(p)) if o else p, r)
