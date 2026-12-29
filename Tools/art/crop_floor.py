#!/usr/bin/env python3
"""Takes the leftover floor (a pale grey patch and its thin dark outline) out from under the crop pictures (29 Dec).
  python3 Tools/art/crop_floor.py squash beans tule ...   (not the moonflower: white paper behind a white flower)"""
import sys, os, numpy as np, cv2
from PIL import Image
B = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Aetherweave/Resources/Farm/crop_")
for k in sys.argv[1:]:
    a = np.array(Image.open(B + k + ".png").convert("RGBA")); c = a[..., :3].astype(int); al = a[..., 3]
    chroma = c.max(-1) - c.min(-1); lum = c.mean(-1); n, W = al.shape
    H = np.arange(n)[:, None] > n * (0.735 if k == 'maguey' else 0.55)                                   # the floor is only ever low down
    pale = (((chroma < 34) & (lum > 78)) | ((lum > 150) & (chroma < 52)) | ((chroma < 16) & (lum < 78)) | (al < 200)) & H & (al > 0); out = al < 40
    # flood from the empty outside through the pale patch
    k3 = np.ones((3, 3), np.uint8); seen = cv2.dilate((out).astype(np.uint8), np.ones((5, 5), np.uint8)) > 0; seen &= pale | out
    while True:
        g = (cv2.dilate(seen.astype(np.uint8), k3) > 0) & (pale | out)
        if g.sum() == seen.sum(): break
        seen = g
    keep = al.copy(); keep[seen] = 0
    # thin bits left behind (the outline): what an opening removes and isn't part of the plant's colours
    body = cv2.morphologyEx((keep > 60).astype(np.uint8), cv2.MORPH_OPEN, np.ones((5, 5), np.uint8)); near = cv2.dilate(body, np.ones((3, 3), np.uint8)) > 0
    keep[(~near) & H & (chroma < 60)] = 0
    m, lab, st, _ = cv2.connectedComponentsWithStats((keep > 20).astype(np.uint8), connectivity=8)
    for i in range(1, m):
        if st[i, 4] < 60: keep[lab == i] = 0
    soft = np.minimum(keep, cv2.GaussianBlur(keep.astype(np.float32), (3, 3), 0)); a[..., 3] = np.where(H, soft, keep).astype(np.uint8)
    Image.fromarray(a).save(B + k + ".png", optimize=True); print(k, int(seen.sum() - out.sum()))
