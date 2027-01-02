#!/usr/bin/env python3
"""Nilo's tools, lit from the upper left: pot and paint (they replace pots.py's; the numbers stay its), brush and brush_tip (the hair, white: the game
gives it its colour; bristles at the bottom), scaffold (the end he sits on), run (a drop that runs down). Resources/Hearth/Mural.
   python3 Tools/art/mural/tools.py   (needs pillow, numpy, scipy)"""
import os
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.interpolate import PchipInterpolator as Pchip
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/Mural'); rng = np.random.default_rng(17)
def n(h, w, a, b=None): q = nd.gaussian_filter(rng.standard_normal((h, w)), (a, b or a)); return q / q.std()
def save(p, c, a, size): Image.fromarray(np.dstack([np.clip(c, 0, 255), np.clip(a, 0, 1) * 255]).astype(np.uint8), 'RGBA').resize(size, Image.LANCZOS).save(os.path.join(OUT, p + '.png'), optimize=True)
def col(c, l): return np.array(c, float)[None, None] * l[..., None]
# ---- the pot, 256 x 224, turned on a wheel
S = 3; H, W = 224 * S, 256 * S; y, x = np.mgrid[0:H, 0:W] / S; cx = 128; prof = Pchip([40, 54, 62, 72, 100, 126, 160, 190, 206, 216], [100, 104, 99, 102, 118, 121, 109, 84, 66, 60]); ry = .24
v = y.copy()
for _ in range(16): half = prof(np.clip(v, 40, 216)); u = np.clip((x - cx) / half, -1, 1); v = np.clip(y - half * ry * .55 * np.sqrt(1 - u * u) * np.clip((v - 54) / 60, 0, 1) * .6, 40, 216)
half = prof(v); u = (x - cx) / half; body = (abs(u) < 1) & (y > 54) & (y - 60 * ry * .33 * np.sqrt(np.clip(1 - u * u, 0, 1)) < 214); uu = np.clip(u, -1, 1); nz = np.sqrt(1 - uu * uu); slope = prof.derivative()(np.clip(v, 41, 215)) * -1
base = np.zeros((H, W, 3)) + np.array([190, 102, 58.]); ridge = np.zeros((H, W)); th = np.arcsin(uu)
def band(a, b, c):
    global base, ridge
    m = (np.clip(.5 + (v - a) / 1.2, 0, 1) * np.clip(.5 + (b - v) / 1.2, 0, 1))[..., None]; base = base * (1 - m) + np.array(c, float) * m; ridge = ridge + m[..., 0] * .6
band(92, 128, (236, 210, 160)); st = (((th * 4.2) % 1 < .5) & (v > 110) & (v < 123)) | (((th * 4.2) % 1 >= .5) & (v > 97) & (v < 110)); base[st & body] = (150, 44, 28); band(86, 91, (40, 122, 112)); band(129, 134, (40, 122, 112))
px, py = abs(x - cx), abs(y - 150); plate = np.hypot(np.maximum(px - 44, 0), np.maximum(py - 30, 0)); pl = np.clip(.5 + (15 - plate) / 1.2, 0, 1)[..., None]; rimp = np.exp(-((plate - 16) / 1.8) ** 2)[..., None]; base = base * (1 - pl) + np.array([246, 231, 196.]) * pl; base = base * (1 - .75 * rimp) + np.array([84, 40, 22.]) * .75 * rimp; ridge += pl[..., 0] * .8
h = nd.gaussian_filter(ridge * 3 + .35 * n(H, W, 5) + .3 * n(H, W, 2, 20), 1.6); gy, gx = np.gradient(h); nx, ny, nn = uu - gx * .8, slope * .55 * -1 * -1 - gy * .8, nz; ny = -prof.derivative()(np.clip(v, 41, 215)) * -.55 * -1 - gy * .8; q = np.sqrt(nx * nx + ny * ny + nn * nn); dl = np.clip((nx * -.48 + ny * -.5 + nn * .72) / q, 0, 1); sp = np.clip((nx * -.3 + ny * -.45 + nn * .84) / q, 0, 1) ** 36
c = base * (.3 + .88 * dl)[..., None] * (1 + .05 * n(H, W, 20))[..., None] + (sp * 46)[..., None]; c *= (1 - .45 * np.clip((y - 178) / 40, 0, 1))[..., None]
e = ((x - cx) / 104) ** 2 + ((y - 54) / 27) ** 2; lip = e < 1; rr = np.sqrt(e); c = np.where(lip[..., None], col((206, 118, 70), .82 + .34 * np.exp(-((rr - .94) / .05) ** 2) + .10 * (54 - y) / 27 - .1 * (x - cx) / 104), c); inn = np.clip((.885 - rr) / .012, 0, 1)[..., None]; c = c * (1 - inn) + col((64, 30, 17), .75 + .5 * np.clip((y - 44) / 30, 0, 1)) * inn
m = body | lip; ed = m & ~nd.binary_erosion(m, iterations=2 * S // 2 + 1); c[ed] *= .45; save('pot', c, nd.gaussian_filter(m.astype(float), 1.1), (256, 224))
# ---- the paint in it: thick, with a wet light on its skin
q = ((x - cx) / 90) ** 2 + ((y - 57) / 21.5) ** 2; r = np.sqrt(q); ang = np.arctan2((y - 57) / 21.5, (x - cx) / 90); sw = np.sin(ang * 1 + r * 9); vv = 214 + 12 * sw * np.clip(1 - r, 0, 1) * 2 - 60 * np.clip((r - .78) / .22, 0, 1) ** 2; vv += 60 * np.exp(-(((x - 96) / 30) ** 2 + ((y - 49) / 3.6) ** 2)) + 26 * np.exp(-(((x - 160) / 22) ** 2 + ((y - 66) / 2.6) ** 2)); vv = np.clip(vv, 0, 255); save('paint', np.dstack([vv] * 3), nd.gaussian_filter((q < 1).astype(float), 1.5), (256, 224))
# ---- the brush: 96 x 400, hair down
H, W = 800, 192; y, x = np.mgrid[0:H, 0:W].astype(float); hw = np.interp(y, [0, 12, 60, 300, 520, 560, 600], [5, 12, 15, 21, 25, 27, 27]); u = (x - 96) / hw; wood = (abs(u) < 1) & (y < 600); g = .5 * n(H, W, 50, 1.6) + .5 * n(H, W, 30, 5); l = .5 + .7 * np.exp(-((u + .4) / .5) ** 2) - .25 * np.clip(u, 0, 1); c = col((176, 116, 64), l * (1 + .09 * g)); tie = (y > 540) & (y < 606); cord = .78 + .3 * np.sin((y + x * .25) / 2.9); c[tie] = (np.array([228, 198, 140.]) * (l * cord)[..., None])[tie]
ring = (y > 90) & (y < 104) | (y > 112) & (y < 118); c[ring] = (np.array([178, 52, 36.]) * l[..., None])[ring]; ed = wood & ~nd.binary_erosion(wood, iterations=3); c[ed] *= .5; save('brush', c, nd.gaussian_filter(wood.astype(float), 1.1), (96, 400))
bw = np.interp(y, [590, 604, 650, 700, 750, 792], [26, 28, 36, 32, 18, 2]) + 2.2 * n(H, W, 14, 1)[:, :] * np.clip((y - 640) / 120, 0, 1); hair = (abs(x - 97 - 5 * np.clip((y - 680) / 110, 0, 1) ** 2) < bw) & (y > 596) & (y < 794); st = n(H, W, 30, 1.3); vv = np.clip(206 + 20 * st + 44 * np.exp(-(((x - 84) / 7) ** 2)) - 30 * np.clip((x - 96) / 34, 0, 1) * 2 - 26 * np.clip((620 - y) / 24, 0, 1), 60, 255); save('brush_tip', np.dstack([vv] * 3), nd.gaussian_filter(hair.astype(float), 1.1), (96, 400))
# ---- the end of the scaffold: two poles, a plank on a cross beam, all tied with rope; 560 x 520
H, W = 1040, 1120; y, x = np.mgrid[0:H, 0:W].astype(float); C = np.zeros((H, W, 3)); A = np.zeros((H, W)); ga, gb = n(H, W, 60, 3), n(H, W, 3, 60)
def log(x0, y0, x1, y1, r, tone):
    """A round pole from one end to the other, and its shadow on what is behind it."""
    global C, A
    L = np.hypot(x1 - x0, y1 - y0); tx, ty = (x1 - x0) / L, (y1 - y0) / L; t = (x - x0) * tx + (y - y0) * ty; s = (x - x0) * -ty + (y - y0) * tx; up = ty < .5 and tx > 0; s = s if not up else -s; s = -s if up else s; rag = r + 2.5 * np.interp(t, np.linspace(0, L, 40), nd.gaussian_filter(rng.standard_normal(40), 1.2)); m = (abs(s) < rag) & (t > 0) & (t < L); side = s / r * (1 if not up else 1); k = -side if abs(ty) > abs(tx) else side; lt = .5 + .72 * np.exp(-((side * (1 if abs(ty) > abs(tx) else 1) + (.42 if True else 0) * (1 if (abs(tx) > abs(ty)) or True else 1)) / .5) ** 2) - .3 * np.clip(side, 0, 1) ** 1.5; sh = nd.gaussian_filter(np.roll(m, (16, 12), (0, 1)).astype(float), 9); C *= (1 - .5 * sh)[..., None]; c = col(tone, lt * (1 + .09 * (ga if abs(ty) > abs(tx) else gb))); e = m & ~nd.binary_erosion(m, iterations=3); c[e] *= .45; C = np.where(m[..., None], c, C); A = np.maximum(A, m)
def rope(px, py, r):
    global C, A
    for a, b in ((1, 1), (1, -1)):
        for i in range(-3, 4):
            sx = (x - px) * .71 + (y - py) * .71 * b; sy = -(x - px) * .71 * b + (y - py) * .71 - i * 13; m = (abs(sy) < 6.6) & (abs(sx) < r); lt = .72 + .4 * np.cos(sy / 6.6 * 1.3) + .14 * np.sin(sx / 3.2 + sy); c = col((214, 180, 122), lt * .86); e = m & (abs(sy) > 5); c[e] *= .5; C = np.where(m[..., None], c, C); A = np.maximum(A, m)
log(150, 1040, 210, 60, 27, (150, 100, 60)); log(990, 1040, 930, 20, 27, (140, 92, 54)); log(170, 960, 960, 560, 17, (128, 84, 50)); log(60, 430, 1070, 424, 24, (150, 100, 60)); rope(190, 430, 50); rope(950, 425, 50)
for i, (py, tone) in enumerate(((330, (190, 134, 82)), (372, (170, 116, 68)))):   # the plank: its top, then its front edge
    m = (x > 24 + 8 * i) & (x < 1096 - 8 * i) & (y > py - (26 if i == 0 else 16)) & (y < py + (18 if i == 0 else 26)); c = col(tone, (1.06 - .1 * i) * (1 + .10 * gb) * (1 - .28 * (i == 1) * np.clip((y - 356) / 40, 0, 1))); e = m & ~nd.binary_erosion(m, iterations=3); c[e] *= .5; C = np.where(m[..., None], c, C); A = np.maximum(A, m)
for px, py, rr, cc in ((300, 322, 26, (74, 159, 196)), (350, 334, 12, (74, 159, 196)), (780, 318, 20, (242, 189, 58)), (640, 336, 10, (180, 56, 31)), (440, 384, 9, (45, 154, 134))):   # old spots of paint
    s = np.hypot((x - px) / rr, (y - py) / (rr * .42)) + .12 * n(H, W, 5) < 1; s &= A > 0; C[s] = C[s] * .25 + np.array(cc) * .75
for px, py, L, cc in ((300, 340, 76, (74, 159, 196)), (780, 336, 54, (242, 189, 58))): s = (abs(x - px) < 6 * (1 - .3 * (y - py) / L)) & (y > py) & (y < py + L) & (A > 0); C[s] = C[s] * .25 + np.array(cc) * .75
save('scaffold', C, nd.gaussian_filter(A, 1.2), (560, 520))
# ---- a drop that runs down the wall: 24 x 128
H, W = 256, 48; y, x = np.mgrid[0:H, 0:W].astype(float); hw = np.interp(y, [0, 30, 200, 232, 255], [15, 7, 7.5, 13, 1]); m = abs(x - 24) < hw; m |= np.hypot((x - 24) / 13, (y - 236) / 17) < 1; vv = 205 + 50 * np.exp(-(((x - 19) / 3) ** 2)) - 30 * np.clip((x - 24) / 12, 0, 1); save('run', np.dstack([vv] * 3), nd.gaussian_filter(m.astype(float), 1.2), (24, 128))
