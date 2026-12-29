#!/usr/bin/env python3
"""Mapach's redesign (Kyle, 29 Dec 2026): puts Muse's package in place of all his older art.
  python3 Tools/art/mapach_redesign.py <unzipped mapach-redesign folder>
Then: python3 Tools/art/chibi_add.py <folder of jasper_chibi/> and python3 Tools/art/bust_frames.py"""
import os, sys
import cv2, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prince_wave import A
SRC = sys.argv[1]
rd = lambda n: cv2.imread(os.path.join(SRC, n), -1)
def wr(p, a, *k): cv2.imwrite(os.path.join(A, p), a, *k)

def floor(a, top, low=200, tint=26):
    """The white paper left under his sandals, from row `top` down (nothing of his is white there)."""
    a = a.copy(); b = a[..., :3].astype(np.float32); mn = b.min(2); sat = b.max(2) - mn; H = a.shape[0]
    w = ((mn > low) & (sat < tint) & (a[..., 3] > 10)).astype(np.uint8); w[:int(H * top)] = 0
    k, l, st, _ = cv2.connectedComponentsWithStats(w, connectivity=8); big = np.isin(l, [i for i in range(1, k) if st[i][4] >= 12]).astype(np.uint8)
    m = cv2.dilate(big, np.ones((5, 5), np.uint8)) > 0; m[:int(H * top)] = False
    t = np.clip((244 - mn) / (244 - 110), 0, 1); rgb = np.clip((b - 244 * (1 - t[..., None])) / np.maximum(t[..., None], .25), 0, 255)
    if low < 200: a[big > 0] = 0
    a[..., :3][m] = rgb[m].astype(np.uint8); al = a[..., 3].astype(np.float32); al[m] *= t[m]; al[al < 40] = 0; a[..., 3] = al.astype(np.uint8); return a

def tidy(a, n=400):
    """Drops specks and slivers of a neighbouring picture; keeps the figure."""
    a = a.copy(); k, l, st, _ = cv2.connectedComponentsWithStats((a[..., 3] > 24).astype(np.uint8), connectivity=8); big = max(range(1, k), key=lambda i: st[i][4])
    for i in range(1, k):
        if i != big and st[i][4] < n: a[l == i] = 0
    keep = cv2.dilate((l == big).astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
    a[~keep & (a[..., 3] <= 24)] = 0; return a

def trim(a, pad=2):
    ys, xs = np.where(a[..., 3] > 16); return a[max(0, ys.min() - pad):ys.max() + 1 + pad, max(0, xs.min() - pad):xs.max() + 1 + pad]

def size(a, w, h):
    f = a.astype(np.float32)
    if a.shape[2] == 4: al = f[..., 3:] / 255; f = np.dstack([f[..., :3] * al, f[..., 3:]])
    f = cv2.resize(f, (w, h), interpolation=cv2.INTER_AREA)
    if a.shape[2] == 4: f[..., :3] /= np.maximum(f[..., 3:] / 255, 1e-3)
    return f.clip(0, 255).round().astype(np.uint8)

def home(a):
    a = size(a, 768, 768); n = int(768 * .14); u = np.linspace(1, 0, n); f = np.ones((768, 1)); f[768 - n:, 0] = u * u * (3 - 2 * u)
    a[..., 3] = (a[..., 3] * f).round().astype(np.uint8); return a

wr("Art/FullBody/jasper.png", trim(tidy(floor(rd("jasper_full.png"), .82))))
wr("Art/Portraits/jasper.png", size(rd("jasper_portrait.png")[114:1024, 0:910], 768, 768))   # closer, his face in the middle: narrow cards cut the sides
wr("Resources/HomeCutouts/jasper.png", home(rd("jasper_home.png"))); wr("Resources/Reactions/jasper_pleased.png", home(rd("jasper_pleased.png")))
for e in ("neutral", "happy", "serious", "surprised", "angry", "sad", "embarrassed", "confused"): wr("Art/Expressions/jasper_%s.png" % e, tidy(rd("jasper_%s.png" % e), 900))
b = rd("jasper_battle.png"); wr("Art/BattleArt/jasper.png", size(b[:, 330:330 + b.shape[0]], 768, 768))
wr("Art/Weapons/wpn_sig_jasper.png", size(rd("wpn_sig_jasper.png"), 512, 512))
wr("Resources/Gallery/jasper/Reference sheet.jpg", rd("jasper_sheet.png")[..., :3], [cv2.IMWRITE_JPEG_QUALITY, 92])
for s in "lr":
    wr("Resources/Sides/jasper_full_%s.png" % s, trim(tidy(floor(rd("jasper_side_%s.png" % s), .88, 150, 45)), 0)); wr("Resources/Sides/jasper_bust_%s.png" % s, tidy(rd("jasper_bust_%s.png" % s)))
