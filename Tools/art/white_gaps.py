"""Clears white paper left in the closed gaps of finished cut-out art (between an arm and the body, in earrings, chains, nets,
between leaves and locks of hair), and takes the white out of the rim around each gap (Kyle, 1 Jan).

Usage: python3 Tools/art/white_gaps.py Tools/art/white_gaps.json [out_dir]
The JSON maps a PNG (under Assets/Aetherweave) to points [x, y], one inside each gap, all chosen by eye: white fur, teeth,
armour shine and eye lights look the same to a rule. Four numbers instead of two are a box round a fishing net. Run it once per list, on the art the list was made for."""
import json, os, sys
import cv2, numpy as np

def patches(im, lo=240, sp=9):
    c = im[..., :3].astype(np.int16); mn, mx = c.min(-1), c.max(-1)
    near = ((im[..., 3] > 120) & (mn >= lo) & (mx - mn <= sp)).astype(np.uint8)
    return cv2.connectedComponentsWithStats(near, connectivity=4)

def clear(im, pts):
    n, lab, st, _ = patches(im); h, w = lab.shape; kill = np.zeros((h, w), bool); miss = []
    for x, y in pts:
        y0, y1, x0, x1 = max(0, y - 4), y + 5, max(0, x - 4), x + 5; win = lab[y0:y1, x0:x1]; ys, xs = np.nonzero(win)
        if len(ys) == 0: miss.append((x, y)); continue
        k = np.argmin((ys + y0 - y) ** 2 + (xs + x0 - x) ** 2); kill |= lab == win[ys[k], xs[k]]
    if not kill.any(): return im, miss
    c = im[..., :3].astype(np.float32); mn = c.min(-1); mx = c.max(-1); k3 = np.ones((3, 3), np.uint8)
    for _ in range(2): kill |= (cv2.dilate(kill.astype(np.uint8), k3) > 0) & (mn > 222) & (mx - mn < 22)          # the paper's own grain, two pixels at most
    ring = (cv2.dilate(kill.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0) & ~kill & (im[..., 3] > 0)
    # each rim pixel is the art's colour mixed with white: find the art's colour just beyond, then how much of it there is
    src = (~ring) & (~kill) & (im[..., 3] > 200); _, near = cv2.distanceTransformWithLabels((~src).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    ys, xs = np.nonzero(src); order = np.zeros(near.max() + 1, np.int64); order[near[ys, xs]] = np.arange(len(ys))
    ry, rx = np.nonzero(ring); j = order[near[ry, rx]]; F = c[ys[j], xs[j]]; C = c[ry, rx]; d = 255 - F; q = (d * d).sum(-1)
    t = np.clip(((255 - C) * d).sum(-1) / np.maximum(q, 1), 0, 1); pale = q < 3 * 55 ** 2
    out = im.copy(); touch = cv2.dilate(kill.astype(np.uint8), k3)[ry, rx] > 0
    a = im[ry, rx, 3].astype(np.float32) * np.where(pale, np.where(touch, 0.6, 1.0), t); out[ry, rx, 3] = a.astype(np.uint8)
    fix = (~pale) & (t < 0.96); out[ry[fix], rx[fix], :3] = F[fix].astype(np.uint8); out[kill] = 0
    return out, miss

def net(im, box):
    """A fishing net: see-through cords. The paper between them goes by how white it is; dark things in the box are left alone."""
    x0, y0, x1, y1 = box; v = im[y0:y1, x0:x1].astype(np.float32); mn, mx = v[..., :3].min(-1), v[..., :3].max(-1)
    t = np.clip((250 - mn) / 95, 0, 1); t[t < 0.10] = 0; on = v[..., 3] > 0
    col = np.clip((v[..., :3] - 255 * (1 - t[..., None])) / np.maximum(t[..., None], 0.1), 0, 255)
    v[..., :3] = np.where(on[..., None], col, v[..., :3]); v[..., 3] = np.where(on, v[..., 3] * t, v[..., 3]); im[y0:y1, x0:x1] = v.astype(np.uint8)

def main(path, dest=None):
    root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Aetherweave/")
    for f, pts in json.load(open(path)).items():
        im = cv2.imread(root + f, cv2.IMREAD_UNCHANGED)
        for box in [p for p in pts if len(p) == 4]: net(im, box)
        new, miss = clear(im, [p for p in pts if len(p) == 2])
        if miss: print("  nothing white at", f, miss)
        to = os.path.join(dest, f) if dest else root + f; os.makedirs(os.path.dirname(to), exist_ok=True); cv2.imwrite(to, new, [cv2.IMWRITE_PNG_COMPRESSION, 9])

if __name__ == "__main__": main(*sys.argv[1:])
