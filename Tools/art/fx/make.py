#!/usr/bin/env python3
"""The minigames' small effects (Resources/Hearth/Fx: puff, spark, glint, petal, straw, leaf, drop, ripple; white or pale, the game tints them) and
Turkey Roundup's wood and straw (Resources/Hearth/Turkeys: post, rail, litter).   python3 Tools/art/fx/make.py   (needs pillow, numpy, scipy)"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd
H = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/'); rng = np.random.default_rng(12)
def n(h, w, sy, sx): a = nd.gaussian_filter(rng.standard_normal((h, w)), (sy, sx), mode='wrap'); return a / a.std()
def save(path, rgb, a): os.makedirs(os.path.dirname(H + path), exist_ok=True); Image.fromarray(np.dstack([np.clip(rgb, 0, 255), np.clip(a, 0, 1) * 255]).astype(np.uint8), 'RGBA').save(H + path + '.png', optimize=True)
def grid(s): y, x = np.mgrid[0:s, 0:s] / (s - 1) * 2 - 1; return x, y, np.hypot(x, y)
W = lambda s: np.full((s, s, 3), 255.)
x, y, r = grid(128); cloud = .5 * n(128, 128, 9, 9) + .3 * n(128, 128, 4, 4); edge = np.clip((.78 + .11 * cloud - r) / .42, 0, 1); save('Fx/puff', W(128) * (.86 + .14 * np.clip(.5 - .5 * y + .2 * cloud, 0, 1))[..., None], edge ** 1.3 * .85)
x, y, r = grid(64); save('Fx/spark', W(64), np.exp(-(r / .2) ** 2) + .45 * np.exp(-(r / .5) ** 2) * (r < 1) * np.clip((1 - r) * 3, 0, 1))
x, y, r = grid(96); star = np.exp(-(abs(x) / .05 + abs(y) / .5)) + np.exp(-(abs(y) / .05 + abs(x) / .5)) + np.exp(-(r / .12) ** 2); save('Fx/glint', W(96), star * np.clip((1 - r) * 3, 0, 1))
x, y, r = grid(128); save('Fx/ripple', W(128), np.exp(-((r - .84) / .045) ** 2) + .4 * np.exp(-((r - .62) / .04) ** 2))
def drawn(size, f, blur=.6):
    S = 4; im = Image.new('RGBA', (size[0] * S, size[1] * S)); f(ImageDraw.Draw(im), S); return im.resize(size, Image.LANCZOS)
def petal(d, S):
    p = [(4 + 56 * t, 20 - 15 * np.sin(np.pi * t) ** .8) for t in np.linspace(0, 1, 30)] + [(60 - 56 * t, 20 + 13 * np.sin(np.pi * t) ** .9) for t in np.linspace(0, 1, 30)]; d.polygon([(a * S, b * S) for a, b in p], fill=(246, 240, 236, 255)); d.line([(8 * S, 20 * S), (52 * S, 19 * S)], fill=(206, 190, 184, 255), width=S)
drawn((64, 40), petal).save(H + 'Fx/petal.png')
def leaf(d, S):
    p = [(4 + 56 * t, 20 - 12 * np.sin(np.pi * t ** .8)) for t in np.linspace(0, 1, 30)] + [(60 - 56 * t, 20 + 12 * np.sin(np.pi * (1 - t) ** .8)) for t in np.linspace(0, 1, 30)]; d.polygon([(a * S, b * S) for a, b in p], fill=(236, 240, 226, 255)); d.line([(2 * S, 20 * S), (58 * S, 20 * S)], fill=(170, 178, 150, 255), width=S + 2); [d.line([(k * S, 20 * S), ((k + 8) * S, (20 + q) * S)], fill=(190, 198, 170, 255), width=S - 1) for k in (14, 24, 34) for q in (-8, 8)]
drawn((64, 40), leaf).save(H + 'Fx/leaf.png')
drawn((64, 12), lambda d, S: (d.line([(3 * S, 8 * S), (30 * S, 5 * S), (61 * S, 6 * S)], fill=(255, 246, 214, 255), width=4 * S), d.line([(3 * S, 9 * S), (30 * S, 6 * S), (61 * S, 7 * S)], fill=(206, 184, 132, 255), width=S))).save(H + 'Fx/straw.png')
x, y, r = grid(64); q = np.hypot(x / np.clip(.16 + .36 * (y + 1) / 2, .05, 1), (y - .35) / .55); save('Fx/drop', W(64) * (.8 + .2 * (x < -.05))[..., None], np.clip((1 - np.minimum(q, 9)) * 4, 0, 1) * (y < .95))
# ---- wood: a round stake, sharpened, and the rail that ties them
def wood(h, w, light, grain, seed=0): g = .6 * n(h, w, 34, 1.3) + .4 * n(h, w, 60, 4); return np.array([154, 104, 62.])[None, None] * (light * (1 + .1 * g))[..., None] * np.array([1, .985, .96])
h, w = 240, 120; yy, xx = np.mgrid[0:h, 0:w].astype(float); cx, R = 60, 34; u = (xx - cx) / R; top = 16 + 46 * abs(u) ** 1.1; inside = (abs(u) < 1) & (yy > top) & (yy < 234 - 5 * u * u * 0)
light = .5 + .72 * np.exp(-((u + .42) / .5) ** 2) - .32 * np.clip(u, 0, 1) ** 1.6; c = wood(h, w, light, 1); cut = (yy < top + 26) & inside; c[cut] = c[cut] * 1.28 + 16
c *= (1 - .42 * np.clip((yy - 190) / 50, 0, 1))[..., None]; c *= (.9 + .1 * np.clip(n(h, w, 5, 5), -1, 1))[..., None]
a = nd.gaussian_filter(inside.astype(float), .8); rimm = inside & ~nd.binary_erosion(inside, iterations=2); c[rimm] *= .42; save('Turkeys/post', c, a)
h, w = 44, 256; yy, xx = np.mgrid[0:h, 0:w].astype(float); v = (yy - 22) / 13; inside = abs(v) < 1; g = .6 * n(h, w, 1.2, 40) + .4 * n(h, w, 3, 60); light = .55 + .7 * np.exp(-((v + .4) / .5) ** 2) - .35 * np.clip(v, 0, 1) ** 1.5; c = np.array([168, 116, 70.])[None, None] * (light * (1 + .1 * g))[..., None]
rimm = inside & ~nd.binary_erosion(inside, iterations=2, border_value=1); c[rimm] *= .42; a = nd.gaussian_filter(inside.astype(float), (.8, 0))
im = Image.fromarray(np.dstack([c.clip(0, 255), a * 255]).astype(np.uint8), 'RGBA'); d = ImageDraw.Draw(im)
for k in range(5): d.line([(114 + k * 6, 6), (120 + k * 6, 38)], fill=(74, 48, 26, 255), width=7); d.line([(114 + k * 6, 6), (120 + k * 6, 38)], fill=(214, 184, 130, 255), width=4)   # the rope
im.save(H + 'Turkeys/rail.png')
# ---- straw on the floor of the pen, seen as flat as the floor is
S = 2; w, h = 1024, 560; im = Image.new('RGBA', (w * S, h * S)); d = ImageDraw.Draw(im); py = np.random.default_rng(5)
for i in range(9000):
    a, q = py.uniform(0, 2 * np.pi), min(1.12, abs(py.normal(.5, .33))); x0, y0 = w / 2 + np.cos(a) * q * w * .47, h / 2 + np.sin(a) * q * h * .45; t = py.uniform(0, np.pi); L = py.uniform(16, 44); dx, dy = np.cos(t) * L / 2, np.sin(t) * L / 2 * .5
    b = py.uniform(.55, 1.08) * (.72 + .28 * i / 9000); col = tuple(int(min(255, v * b)) for v in ((226, 184, 96), (204, 156, 74), (240, 206, 128))[i % 3]); d.line([((x0 - dx) * S, (y0 - dy) * S + 3), ((x0 + dx) * S, (y0 + dy) * S + 3)], fill=(70, 42, 16, 90), width=4 * S // 2); d.line([((x0 - dx) * S, (y0 - dy) * S), ((x0 + dx) * S, (y0 + dy) * S)], fill=col + (255,), width=py.integers(3, 6))
im.resize((w, h), Image.LANCZOS).save(H + 'Turkeys/litter.png', optimize=True)
