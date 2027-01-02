#!/usr/bin/env python3
"""A cup for each who plays the bean games, turned on a wheel by numpy and lit by the hearth (right): Resources/Hearth/Beans/cup_<card id>, and
cup (everybody else's). Also bean, lamp and glow-free plate of food (meal). Muse's pictures of the same names replace them.
   python3 Tools/art/beans/cups.py   (needs pillow, numpy, scipy)"""
import os
import numpy as np
from PIL import Image
from scipy import ndimage as nd
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/Beans/'); rng = np.random.default_rng(31); Z = 2
def n(h, w, s): a = nd.gaussian_filter(rng.standard_normal((h, w)), s); return a / a.std()
def save(p, c, a, size): Image.fromarray(np.dstack([np.clip(c, 0, 255), np.clip(a, 0, 1) * 255]).astype(np.uint8), 'RGBA').resize(size, Image.LANCZOS).save(OUT + p + '.png', optimize=True)
w, h = 336 * Z, 394 * Z; y, x = np.mgrid[0:h, 0:w] / float(Z); x = x - 167.5
W = lambda v: 106 + 54 * v + 7 * np.sin(np.pi * np.clip(v, 0, 1)) + 5 * np.exp(-((v - .97) / .035) ** 2); TILT = .2
v = np.clip((y - 30) / 320, 0, 1)
for _ in range(14): u = np.clip(x / W(v), -1, 1); v = np.clip((y - 30 - W(v) * TILT * np.sqrt(1 - u * u)) / 318, 0, 1)
u = x / W(v); body = (abs(u) < 1) & (y - 30 - W(v) * TILT * np.sqrt(np.clip(1 - u * u, 0, 1)) < 318.8) & (y > 30); uu = np.clip(u, -1, 1); nz = np.sqrt(1 - uu * uu); th = np.arcsin(uu)
cap = (x / W(np.zeros(1))[0]) ** 2 + ((y - 30) / (W(np.zeros(1))[0] * TILT)) ** 2; top = cap < 1; n1, n2, n3 = n(h, w, 2 * Z), n(h, w, 9 * Z), n(h, w, .8 * Z); turn = nd.gaussian_filter(rng.standard_normal(4000), 3); turn /= turn.std()
def bandline(a, k): return np.exp(-((v - a) / k) ** 2)
def mix(c, d, m): m = np.clip(m, 0, 1)[..., None]; return c * (1 - m) + np.array(d, float) * m
def soft(d, k=.02): return np.clip(.5 + d / k, 0, 1)
def saw(a): return abs((a % 1) * 2 - 1)
def cup(name, base, paint, gloss=.35, rough=1., rim=None):
    c = np.zeros((h, w, 3)) + np.array(base, float); c, ridge = paint(c); grooves = turn[(v * 900).astype(int) % 4000]
    H = ridge * 3.2 + rough * (.5 * n1 + .25 * n3) + .5 * grooves; H = nd.gaussian_filter(H, .8 * Z); gy, gx = np.gradient(H * Z); nx, ny, nn = uu - gx * .30, -.17 - gy * .30, nz; q = np.sqrt(nx * nx + ny * ny + nn * nn); nx, ny, nn = nx / q, ny / q, nn / q
    L = np.array([.60, -.52, .61]); d = np.clip(nx * L[0] + ny * L[1] + nn * L[2], 0, 1); cool = np.clip(-nx * .8 + nn * .3, 0, 1); spec = np.clip(nx * .36 + ny * -.52 + nn * .78, 0, 1) ** 46
    lit = c * (.26 + .96 * d)[..., None] * np.array([1.05, .98, .88]) + c * (.16 * cool)[..., None] * np.array([.75, .9, 1.25]); lit *= (1 + .07 * n2 + .04 * n3)[..., None]; lit += (spec * 190 * gloss)[..., None] * np.array([1, .9, .72])
    lit *= (1 - .55 * np.clip((v - .86) / .14, 0, 1) ** 2)[..., None]; lit += (np.exp(-((v - .005) / .012) ** 2) * 46)[..., None] * np.array([1, .85, .6])
    t = np.zeros((h, w, 3)) + np.array(rim or base, float); rr = np.sqrt(cap); ring = np.exp(-((rr - .93) / .05) ** 2); inner = np.clip((.84 - rr) / .06, 0, 1); tl = .92 + .16 * x / 106 - .11 * inner * (1 - .9 * np.clip((y - 30) / 20, -1, 1)) + .16 * ring; t = t * (tl * (1 + .05 * n2 + .05 * n3))[..., None] * np.array([1.08, 1, .9])
    im = np.where(top[..., None], t, lit); a = nd.gaussian_filter((body | top).astype(float), .7 * Z); m = body | top; e = m & ~nd.binary_erosion(m, iterations=2 * Z); im[e] *= .5; save(name, im, np.where(m, 1, 0) * 1. if False else a, (336, 394))
def plain(c):
    m = soft(.10 - abs(v - .47), .02); c = mix(c, (226, 196, 144), m * .9); r = .8 * bandline(.36, .012) + .8 * bandline(.58, .012); z = .47 + .055 * (2 * saw(th * 2.6) - 1); k = soft(.016 - abs(v - z), .012); c = mix(c, (134, 40, 24), k); c = mix(c, (104, 38, 22), r); return c, r + .5 * k
def flames(c):
    f = .62 - .34 * saw(th * 2.2 + .12 * np.sin(v * 12)) ** 1.6; g = .74 - .30 * saw(th * 2.2 + .12 * np.sin(v * 12)) ** 1.5; a, b = soft(v - f, .02), soft(v - g, .02); c = mix(c, (236, 132, 36), a); c = mix(c, (252, 208, 96), b); r = bandline(.13, .014) + bandline(.18, .014); return mix(c, (70, 18, 12), r), .6 * a + .5 * b + .7 * r
def waves(c):
    r = 0
    for i, a in enumerate((.66, .76, .86)): k = soft(.020 - abs(v - a - .026 * np.sin(th * 7 + i * 1.3)), .012); c = mix(c, (146, 214, 226), k); r = r + .6 * k
    px, py = th * 130, (v - .36) * 300; q = np.hypot(px, py); ang = np.arctan2(py, px); s = soft(44 - q, 4) * (.5 + .5 * np.cos(q * .62 - ang)) ; fan = soft(.5 - abs(s - .8), .3) * (q < 46); c = mix(c, (240, 228, 200), fan); k = bandline(.12, .012); return mix(c, (226, 186, 92), k), r + .7 * fan + .7 * k
def tail(c):
    r = 0
    for a in (.24, .44, .64, .84): k = soft(.052 - abs(v - a - .012 * np.sin(th * 9)), .02); c = mix(c, (238, 224, 198), k); r = r + .4 * k
    k = bandline(.12, .012); return mix(c, (222, 178, 84), k), r + .7 * k
def cobs(c):
    px = ((th * 1.35 + .5) % 1 - .5) * 2; py = (v - .48) / .27; cob = soft(1 - np.hypot(px / .36, py), .1); rows = (np.sin(px * 26) * np.sin(v * 120)); c = mix(c, (250, 206, 74), cob); husk = soft(1 - np.hypot((abs(px) - .34) / .2, (v - .62) / .17), .15); c = mix(c, (86, 128, 52), husk); k = bandline(.13, .013) + bandline(.86, .013); return mix(c, (134, 58, 24), k), cob * (.9 + .3 * rows) + .6 * husk + .6 * k
def dunes(c):
    r = 0
    for i, (a, d) in enumerate((((.40, (226, 176, 112))), ((.55, (200, 128, 72))), ((.72, (152, 84, 50))))): k = soft(v - a - .05 * np.sin(th * (2.2 + i * .5) + i * 2), .012); c = mix(c, d, k); r = r + .5 * k
    q = np.hypot((th - .35) * 125, (v - .22) * 300); s = soft(21 - q, 3); c = mix(c, (216, 92, 44), s); k = bandline(.09, .011); return mix(c, (120, 62, 36), k), r + .5 * s + .6 * k
def scales(c):
    a, b = th * 5.2, v * 15; row = np.floor(b); px = (a + .5 * (row % 2)) % 1 - .5; py = b - row; q = np.hypot(px * 1.9, (py - .1)); k = soft(.92 - q, .12) * soft(abs(q - .74) - .05, .05); m = soft(.34 - abs(v - .5), .02); c = mix(c, (122, 178, 84), k * m); z = .5 + .09 * np.sin(th * 4.4); s = soft(.028 - abs(v - z), .012); c = mix(c, (238, 202, 86), s); l = bandline(.13, .012) + bandline(.87, .012); return mix(c, (224, 176, 70), l), .5 * k * m + .8 * s + .6 * l
def mask(c):
    k = soft(.10 - abs(v - .44), .02); c = mix(c, (232, 218, 190), k); r = .4 * k
    for s in (-1, 1): e = soft(1 - np.hypot((th - s * .36) / .2, (v - .44 - .012 * s * 0) / .055), .2); c = mix(c, (34, 28, 32), e); g = soft(1 - np.hypot((th - s * .36) / .07, (v - .44) / .022), .3); c = mix(c, (238, 178, 62), g); r = r - .5 * e + .8 * g
    z = soft(.014 - abs(v - .74 - .045 * (2 * saw(th * 3.1) - 1)), .01); c = mix(c, (190, 52, 40), z); l = bandline(.13, .012); return mix(c, (190, 52, 40), l), r + .6 * z + .6 * l
def lacquer(c):
    r = 0; gold = (236, 190, 84)
    for a in (.14, .30, .70, .86): k = bandline(a, .010); c = mix(c, gold, k); r = r + k
    s = ((th * 3.4) % 1); st = ((s > .12) & (s < .88) & (abs(v - .78) < .045) & ~((s > .28) & (s < .72) & (v - .78 > -.012))).astype(float); st = nd.gaussian_filter(st, 1.2); c = mix(c, gold, st); px, py = th * 130, (v - .5) * 300; q = np.hypot(px, py); ang = np.arctan2(py, px); sun = soft(24 - q, 2) + soft(50 * (.72 + .28 * np.cos(ang * 12)) - q, 2) * soft(q - 29, 2); sun = np.clip(sun, 0, 1); c = mix(c, gold, sun); e = soft(5 - q, 2); c = mix(c, (160, 34, 30), e); return c, r + .7 * st + .9 * sun
cup('cup', (186, 104, 58), plain); cup('cup_griff', (168, 46, 30), flames, .5); cup('cup_marrek', (34, 62, 122), waves, .9, .5); cup('cup_jasper', (92, 54, 122), tail, .5); cup('cup_renzo', (196, 124, 56), cobs, .3); cup('cup_kesh', (236, 206, 154), dunes, .15, 1.5); cup('cup_ozric', (44, 104, 62), scales, .7, .5); cup('cup_breno', (76, 66, 72), mask, .3); cup('cup_hildergrant', (30, 24, 26), lacquer, 1.3, .3, (52, 42, 40))
# ---- a bean: two lobes, a shine, the same outline as before
S = 346; hh = 218; y, x = np.mgrid[0:hh, 0:S].astype(float); X, Y = (x - 173) / 165, (y - 100) / 100; d = np.minimum(1.9, 1) * 0 + 1 - np.hypot(X, (Y - .06) / (.92)); bite = np.hypot(X / .36, (Y - 1.10) / .34) - 1; f = np.minimum(d * 1.0, bite * .5); m = f > 0; H = np.sqrt(np.clip(nd.distance_transform_edt(m) / 92, 0, 1)) * 92; H = nd.gaussian_filter(H, 7); gy, gx = np.gradient(H); q = np.sqrt(gx * gx + gy * gy + 1); nx, ny, nn = -gx / q, -gy / q, 1 / q; dl = np.clip(nx * .45 - ny * .55 * -1 * -1 + nn * .62, 0, 1); dl = np.clip(nx * .45 + ny * -.55 + nn * .66, 0, 1); sp = np.clip(nx * .25 + ny * -.52 + nn * .80, 0, 1) ** 40; c = np.array([186, 36, 26.]) * (.28 + .95 * dl)[..., None] * (1 + .05 * n(hh, S, 12))[..., None] + (sp * 210)[..., None] * np.array([1, .88, .78]); e = m & ~nd.binary_erosion(m, iterations=3); c[e] *= .5; save('bean', c, nd.gaussian_filter(m.astype(float), 1.2), (173, 109))
# ---- a little oil lamp of clay, its spout to the left
w, h = 560, 300; y, x = np.mgrid[0:h, 0:w].astype(float); X, Y = (x - 320) / 190, (y - 170) / 96; bowl = (np.hypot(X, Y * (1.25 if True else 1)) < 1) & (y > 128); sp = (x > 40) & (x < 330) & (abs(y - (150 + .00045 * (x - 40) ** 2 * 0 + (x - 40) * .10)) < 15 + (x - 40) * .12); rimt = np.hypot((x - 320) / 178, (y - 130) / 40) < 1; hand = (abs(np.hypot((x - 506) / 42, (y - 150) / 44) - 1) < .30); foot = (abs(x - 320) < 92 + (y - 236) * .5) & (y > 236) & (y < 258 + 8 * np.sqrt(np.clip(1 - ((x - 320) / 104) ** 2, 0, 1))); m = bowl | sp | rimt | hand | foot; H = nd.gaussian_filter(np.minimum(nd.distance_transform_edt(m), 60) ** .8 * 2.1, 5) + .35 * n(h, w, 5); gy, gx = np.gradient(H); q = np.sqrt(gx * gx + gy * gy + 1); dl = np.clip((-gx * -.45 + -gy * -.6 + .62) / q, 0, 1); c = np.array([188, 102, 58.]) * (.3 + .85 * dl)[..., None]; c *= (1 + .07 * n(h, w, 14))[..., None]
inn = np.hypot((x - 320) / 150, (y - 130) / 29) < 1; c[inn] = np.array([66, 30, 16.]) * (1.0 + .5 * ((320 - x[inn]) / 150))[..., None]; band = m & (abs(y - 192 - 14 * np.sqrt(np.clip(1 - X * X, 0, 1))) < 7) & bowl; c[band] = c[band] * .35 + np.array([40, 120, 112.]) * .65; wick = (np.hypot((x - 52) / 15, (y - 146) / 10) < 1); c[wick] = (34, 18, 12); e = m & ~nd.binary_erosion(m, iterations=3); c[e] *= .5; save('lamp', c, nd.gaussian_filter((m | wick).astype(float), 1.1), (280, 150))
