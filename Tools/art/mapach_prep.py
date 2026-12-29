#!/usr/bin/env python3
"""Mends Muse's corrected Mapach package (29 Dec: knives and bark paper) before mapach_redesign.py and chibi_add.py.
  python3 Tools/art/mapach_prep.py <a copy of the unzipped mapach-redesign folder>
White paper left between his limbs is cut out at the looked-at spots, and a black patch in the pleased picture is cleared. His strike, guard,
skill, victory and ultimate come from Muse's second package (mapach_fixes_section1): chibi_add.py on it, after this."""
import os, shutil, sys
import cv2, numpy as np
D = sys.argv[1]; p = lambda n: os.path.join(D, n); rd = lambda n: cv2.imread(p(n), -1)

def gaps(n, spots):
    a = rd(n); b = a[..., :3].astype(int); mn = b.min(2)
    k, l, st, _ = cv2.connectedComponentsWithStats(((mn > 236) & (b.max(2) - mn < 16) & (a[..., 3] > 180)).astype(np.uint8), connectivity=8)
    kill = np.zeros(mn.shape, np.uint8)
    for i in range(1, k):
        x, y, w, h = st[i][:4]
        if any(abs(x - sx) < 6 and abs(y - sy) < 6 for sx, sy in spots): kill[l == i] = 1
    near = (cv2.dilate(kill, np.ones((7, 7), np.uint8)) > 0) & (mn > 170); al = a[..., 3].astype(np.float32); al[near | (kill > 0)] = 0
    a[..., 3] = np.minimum(a[..., 3], cv2.GaussianBlur(al, (3, 3), 0)).astype(np.uint8); cv2.imwrite(p(n), a)

gaps("jasper_full.png", [(782, 853)]); gaps("jasper_side_l.png", [(139, 755)]); gaps("jasper_side_r.png", [(355, 752)])
gaps("jasper_chibi_idle.png", [(694, 756)]); gaps("jasper_chibi_windup.png", [(368, 643)])
h, q = rd("jasper_home.png"), rd("jasper_pleased.png"); hole = (h[..., 3] < 60) & (q[..., :3].max(2) < 60); hole[:, :455] = hole[:, 605:] = hole[480:] = False
hole = cv2.dilate(hole.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0; q[..., 3][hole] = np.minimum(q[..., 3], h[..., 3])[hole]; cv2.imwrite(p("jasper_pleased.png"), q)
a = rd("jasper_chibi_downed.png"); b = a[..., :3].astype(int); stone = (b.max(2) - b.min(2) < 34) & (b.min(2) > 84); stone[:, :640] = stone[:930] = False   # a sliver of stone under the fallen knives
k, l, st, _ = cv2.connectedComponentsWithStats(stone.astype(np.uint8)); m = np.isin(l, [i for i in range(1, k) if st[i][4] > 60]); m = cv2.dilate(m.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0; m[:, :640] = False
print("stone sliver", int(m.sum())); a[..., 3][m] = 0; cv2.imwrite(p("jasper_chibi_downed.png"), a)
# the entrance: its blade was cut flat with a chip of stone under it; the hurt pose's whole blade goes on, matched at the two corners of its base
e, u = rd("jasper_chibi_entrance.png"), rd("jasper_chibi_hurt.png"); to, fr = np.float32([[716, 740], [751, 714]]), np.float32([[760, 829], [796, 797]])
third = lambda q: np.vstack([q, [q[0][0] - (q[1] - q[0])[1], q[0][1] + (q[1] - q[0])[0]]]).astype(np.float32); W = cv2.getAffineTransform(third(fr), third(to))
yy, xx = np.mgrid[0:1024, 0:1024]; past = lambda q: (xx - q[0][0]) * -(q[1] - q[0])[1] + (yy - q[0][1]) * (q[1] - q[0])[0] > 0   # the blade's side of its base
keep = (past(fr) & (xx > 748) & (yy > 780) & (u[..., 3] > 0)).astype(np.uint8); k, l, st, _ = cv2.connectedComponentsWithStats(keep)
keep = (l == max(range(1, k), key=lambda i: st[i][4])).astype(np.float32)[..., None]; f = u.astype(np.float32); al = f[..., 3:] / 255 * keep
b = cv2.warpAffine(np.dstack([f[..., :3] * al, al * 255]), W, (1024, 1024), flags=cv2.INTER_AREA)
e[past(to) & (xx > 712) & (yy > 708) & (yy < 835)] = 0; e[(xx > 664) & (yy > 795) & (yy < 835) & (xx < 802)] = 0
ba = b[..., 3:] / 255; ea = e[..., 3:].astype(np.float32) / 255; oa = ba + ea * (1 - ba)
e = np.dstack([(b[..., :3] + e[..., :3] * ea * (1 - ba)) / np.maximum(oa, 1e-3), oa * 255]).clip(0, 255).astype(np.uint8); e[741:771, 699:718] = 0; cv2.imwrite(p("jasper_chibi_entrance.png"), e)
os.makedirs(p("jasper_chibi"), exist_ok=True)
for n in "idle windup hurt downed entrance".split(): shutil.copy(p("jasper_chibi_%s.png" % n), p("jasper_chibi/%s.png" % n))
