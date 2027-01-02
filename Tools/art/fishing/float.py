#!/usr/bin/env python3
"""The float: a little painted gourd with a feather for a mast (Resources/Hearth/Fish/float.png, 96 x 192; the water comes to 30 from the bottom), and
the light that turns behind a catch (rays.png).   python3 Tools/art/fishing/float.py"""
import os
import numpy as np
from PIL import Image
from scipy import ndimage as nd
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/Fish/')
W, H = 384, 768; y, x = np.mgrid[0:H, 0:W].astype(float); rng = np.random.default_rng(3); n = lambda s: (lambda q: q / q.std())(nd.gaussian_filter(rng.standard_normal((H, W)), s)); c = np.zeros((H, W, 3)); a = np.zeros((H, W))
def put(m, col, l): global c, a; q = nd.gaussian_filter(m.astype(float), 1.5); c = c * (1 - q[..., None]) + np.array(col, float) * l[..., None] * q[..., None]; a = np.maximum(a, q)
def e(m): return m & ~nd.binary_erosion(m, iterations=5)
ax = 192 + (380 - y) * .10; f = np.clip((380 - y) / 360, 0, 1); hw = 44 * np.sin(np.pi * np.clip(f, 0, 1) ** .7) ** .8; s = (x - ax); feather = (abs(s) < hw) & (y > 20) & (y < 330); barb = .82 + .22 * np.sin((y + abs(s) * 1.5) / 5.5); put(feather, (226, 74, 46), barb * (1.05 - .25 * (s > 0))); tip = feather & (y < 110 + 14 * np.sin(s / 7)); put(tip, (250, 214, 110), barb); band = feather & (abs(y - 128) < 9); put(band, (36, 26, 24), barb); put((abs(s) < 5) & (y > 24) & (y < 420), (240, 226, 196), np.full((H, W), 1.))
r = np.interp(y, [380, 410, 470, 560, 640, 700, 726], [16, 40, 70, 100, 92, 48, 4]); u = (x - 192) / np.maximum(r, 1); g = (abs(u) < 1) & (y > 380) & (y < 726); l = .42 + .72 * np.exp(-((u + .34) / .5) ** 2 - ((y - 520) / 150) ** 2) + .16 * np.clip(-u, 0, 1) - .1 * np.clip(u, 0, 1) + .03 * n(8); put(g, (246, 226, 180), l); put(g & (y < 560 + 8 * np.sqrt(np.clip(1 - u * u, 0, 1)) * 4), (208, 52, 34), l); z = g & (abs(y - 560 - 32 * np.sqrt(np.clip(1 - u * u, 0, 1))) < 9); put(z, (240, 184, 66), l); t = g & (abs(y - 500 - 24 * np.sqrt(np.clip(1 - u * u, 0, 1)) - 12 * np.sign(np.sin(np.arcsin(np.clip(u, -1, 1)) * 9))) < 7); put(t, (250, 226, 170), l); sp = np.exp(-(((x - 160) / 13) ** 2 + ((y - 470) / 34) ** 2)); c += (sp * 190)[..., None]; m = a > .5; c[e(m)] *= .5
Image.fromarray(np.dstack([c.clip(0, 255), a * 255]).astype(np.uint8), 'RGBA').resize((96, 192), Image.LANCZOS).save(OUT + 'float.png', optimize=True)
S = 512; y, x = np.mgrid[0:S, 0:S] / (S - 1.) * 2 - 1; r = np.hypot(x, y); th = np.arctan2(y, x); ray = np.clip(.5 + .5 * np.cos(th * 11 + .5 * np.sin(th * 3)), 0, 1) ** 1.6; v = ray * np.clip(1 - r, 0, 1) ** 1.1 * np.clip(r * 5, 0, 1) + .55 * np.exp(-(r / .24) ** 2); Image.fromarray(np.dstack([np.full((S, S, 3), 255.), np.clip(v, 0, 1) * 255]).astype(np.uint8), 'RGBA').save(OUT + 'rays.png', optimize=True)
