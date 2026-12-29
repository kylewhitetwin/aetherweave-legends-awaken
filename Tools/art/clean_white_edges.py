"""Clear leftover white background from a cut-out whose own art also has white feathers and fur (Huemac, 27 Dec).

Usage: python3 Tools/art/clean_white_edges.py [--check out_dir] file.png ...
The background is pure, flat white; painted whites are creamier. So:
  1. specks floating off the figure are dropped;
  2. flat pure-white patches that touch the outside, or are big enough to be a trapped gap, become transparent;
  3. pixels on the edge that are a blend of the art and white get their real colour back and a soft alpha.
Eye highlights, teeth, gems and shaded white feathers inside the figure are kept. --check writes the results to
out_dir and leaves the files alone. Run it once on the original art."""
import os, sys
import cv2
import numpy as np

GAP = 40          # px: an enclosed pure-white patch at least this big is a trapped gap (at 1680 px tall)

# small gaps found by eye, where the white is too shaded for the rules: a point inside each
HOLES = {"balam_full.png": [(151, 904), (763, 355), (475, 408), (475, 378), (830, 412), (82, 927), (677, 90), (625, 92), (300, 1658)],
         "balam_sad.png": [(82, 347), (334, 209)]}

# a gap closed off by a stray thin line (beside Huemac's left braid): x0, y0, x1, y1; white and thin lines in it go
THIN = {"balam_full.png": (464, 396, 482, 424)}
BUST_THIN = (68, 322, 94, 360)

def clear_thin(im, box, r):
    x0, y0, x1, y1 = box; pad = 12
    Y, X = np.s_[y0 - pad:y1 + pad], np.s_[x0 - pad:x1 + pad]
    v = im[Y, X]; c = v[..., :3].astype(np.int16); mn, sp = c.min(-1), c.max(-1) - c.min(-1)
    inside = np.zeros(v.shape[:2], bool); inside[pad:-pad, pad:-pad] = True
    n, lab, st, _ = cv2.connectedComponentsWithStats(((v[..., 3] > 0) & (mn > 205) & (sp < 26)).astype(np.uint8), connectivity=4)
    for i in range(1, n):
        m = lab == i
        if inside[m].mean() > 0.8 and (mn[m] >= 236).mean() > 0.3: v[m] = 0
    s = (v[..., 3] > 0).astype(np.uint8)
    keep = cv2.morphologyEx(s, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (r, r)))
    v[inside & (keep == 0)] = 0

def clean(im, name=""):
    im = im.copy(); h = im.shape[0]
    if h < 700:       # busts: the crop left a near-white line along the frame
        g = im[..., :3].min(-1) > 205
        for edge in (np.s_[-2:, :], np.s_[:, :2], np.s_[:, -2:]): im[edge][g[edge]] = 0
    k = max(0.33, h / 1680.0)
    solid = (im[..., 3] >= 30).astype(np.uint8)
    n, lab, st, _ = cv2.connectedComponentsWithStats(solid, connectivity=8)
    if n > 2:
        big = st[1:, 4].max()
        drop = np.array([True] + [st[i, 4] < 0.002 * big for i in range(1, n)])
        im[drop[lab]] = 0
    im[im[..., 3] < 30] = 0
    # patches: pure white, joined up through nearly-pure white
    def patches(im, pure_min, near_min, near_sp, gap):
        c = im[..., :3].astype(np.int16); mn, sp = c.min(-1), c.max(-1) - c.min(-1)
        solid = im[..., 3] > 0
        pure = solid & (mn >= pure_min) & (sp <= 14)
        near = (solid & (mn >= near_min) & (sp <= near_sp)).astype(np.uint8)
        n, lab, st, _ = cv2.connectedComponentsWithStats(near, connectivity=8)
        if n < 2: return
        pcount = np.bincount(lab[pure], minlength=n)
        out = cv2.dilate((~solid).astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
        touch = np.bincount(lab[out], minlength=n) > 0
        kill = np.zeros(n, bool)
        for i in range(1, n):
            share = pcount[i] / float(st[i, 4])
            if touch[i] and pcount[i] >= 2 and share >= 0.25: kill[i] = True
            elif pcount[i] >= gap and share >= 0.55: kill[i] = True
        im[kill[lab]] = 0
    patches(im, 243, 232, 16, GAP * k * k * 2)
    patches(im, 236, 224, 24, 1e9)      # what is left of a gap once its middle is gone
    c = im[..., :3].astype(np.int16); mn, sp = c.min(-1), c.max(-1) - c.min(-1)
    n, lab, _, _ = cv2.connectedComponentsWithStats(((im[..., 3] > 0) & (mn >= 218) & (sp <= 26)).astype(np.uint8), connectivity=8)
    for x, y in HOLES.get(name, []):
        for i in np.unique(lab[max(0, y - 5):y + 6, max(0, x - 5):x + 6]):
            if i and (lab == i).sum() < 900: im[lab == i] = 0
    # soft edge: colour from just inside, alpha from how far the pixel is from white
    for _ in range(2):
        a = im[..., 3]; solid = a > 0
        dist = cv2.distanceTransform(np.pad(solid.astype(np.uint8), 1, constant_values=1), cv2.DIST_L2, 5)[1:-1, 1:-1]
        band = solid & (dist <= 2.6)
        core = solid & (dist > 2.6) & (dist < 9)
        f = im[..., :3].astype(np.float32)
        w = core.astype(np.float32)
        s = (9, 9)
        den = cv2.blur(w, s); num = cv2.blur(f * w[..., None], s)
        ok = band & (den > 0.04)
        F = np.where(den[..., None] > 0.04, num / np.maximum(den, 1e-4)[..., None], f)
        dF = 255 - F; dC = 255 - f
        t = (dF * dC).sum(-1) / np.maximum((dF * dF).sum(-1), 1.0)
        pale = (f.min(-1) > 150) & (f.max(-1) - f.min(-1) < 70)
        coloured = np.sqrt((dF * dF).sum(-1)) > 110       # the art just inside isn't itself white
        fix = ok & pale & coloured & (t < 0.8)
        t = np.clip((t - 0.12) / 0.75, 0, 1)
        im[..., :3][fix] = np.clip(F, 0, 255)[fix].astype(np.uint8)
        im[..., 3][fix] = (a[fix] * t[fix]).astype(np.uint8)
        im[im[..., 3] < 12] = 0
    box = THIN.get(name) or (BUST_THIN if name.startswith("balam_") else None)
    if box: clear_thin(im, box, 7 if h > 700 else 5)
    # a light line one pixel outside the drawn outline: take the outline's own colour, softly
    for _ in range(2):
        solid = im[..., 3] > 0
        dist = cv2.distanceTransform(np.pad(solid.astype(np.uint8), 1, constant_values=1), cv2.DIST_L2, 5)[1:-1, 1:-1]
        f = im[..., :3].astype(np.float32); inner = (solid & (dist > 1.5) & (dist < 4)).astype(np.float32)
        den = cv2.blur(inner, (5, 5)); I = cv2.blur(f * inner[..., None], (5, 5)) / np.maximum(den, 1e-4)[..., None]
        lum, il = f.mean(-1), I.mean(-1)
        halo = solid & (dist <= 1.5) & (den > 0.05) & (lum > il + 28) & (f.min(-1) > I.min(-1) + 22)
        im[..., :3][halo] = np.clip(I, 0, 255)[halo].astype(np.uint8)
        im[..., 3][halo] = (im[..., 3][halo] * 0.55).astype(np.uint8)
    # bits the clearing left floating
    n, lab, st, _ = cv2.connectedComponentsWithStats((im[..., 3] >= 12).astype(np.uint8), connectivity=8)
    if n > 2:
        drop = np.array([False] + [st[i, 4] < 0.0004 * st[1:, 4].max() for i in range(1, n)])
        im[drop[lab]] = 0
    return im

if __name__ == "__main__":
    args = sys.argv[1:]; outdir = None
    if args and args[0] == "--check": outdir = args[1]; args = args[2:]; os.makedirs(outdir, exist_ok=True)
    for p in args:
        im = cv2.imread(p, cv2.IMREAD_UNCHANGED)
        r = clean(im, os.path.basename(p))
        print(os.path.basename(p), "changed", int((im != r).any(-1).sum()), "px")
        cv2.imwrite(os.path.join(outdir, os.path.basename(p)) if outdir else p, r)
