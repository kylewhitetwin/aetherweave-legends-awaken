#!/usr/bin/env python3
"""The clay pot, the paint in it (white: the game gives it its colour) and the Maya numbers 1 to 14 for Nilo's Mural.
   python3 Tools/art/mural/pots.py   (needs pillow, scipy)"""
import os
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/Mural'); S = 4
def shrink(im, w, h): return im.resize((w, h), Image.LANCZOS)
# the pot: a round bowl with a lip, 256 x 224
W, H = 256 * S, 224 * S; y, x = np.mgrid[0:H, 0:W] / S; cx = 128
half = np.interp(y, [52, 70, 110, 150, 186, 208, 216], [104, 112, 120, 112, 88, 62, 54]); body = (abs(x - cx) < half) & (y > 52) & (y < 216) | (((x - cx) / 104) ** 2 + ((y - 54) / 30) ** 2 < 1)
u = np.clip((x - cx) / half, -1, 1); light = .62 + .5 * np.exp(-((u + .38) / .42) ** 2) - .3 * np.clip(u, 0, 1) ** 2 - .18 * np.clip((y - 150) / 66, 0, 1)
rng = np.random.default_rng(4); g = nd.gaussian_filter(rng.standard_normal((H, W)), (3, 22)); light = light * (1 + .035 * g / g.std())
clay = np.array([186, 98, 56.]); c = clay * light[..., None]
band = (y > 104) & (y < 142); c[band] = np.array([240, 212, 160.]) * light[band][:, None] * .92
t = (u * 7 + 20) % 1; step = band & (y > 111) & (y < 135) & (((t < .5) & (y > 123)) | ((t >= .5) & (y <= 123)) | (abs(y - 123) < 2.4)); c[step] = np.array([150, 44, 28.]) * light[step][:, None]
# a pale patch for its number
qx, qy = abs(x - cx), abs(y - 147); plate = np.hypot(np.maximum(qx - 48, 0), np.maximum(qy - 32, 0)); c[plate < 17] = [60, 28, 14]; n2 = plate < 14; c[n2] = np.array([243, 226, 188.]) * (.94 + .06 * light[n2])[:, None]
lip = ((x - cx) / 104) ** 2 + ((y - 54) / 30) ** 2; r = (lip < 1); c[r] = (clay * 1.18)[None] * (.9 + .2 * (54 - y[r]) / 30)[:, None]
well = ((x - cx) / 90) ** 2 + ((y - 56) / 23) ** 2 < 1; c[well] = [66, 32, 18]
edge = body & ~nd.binary_erosion(body, iterations=int(2.6 * S)); c[edge] = [52, 24, 14]
im = np.dstack([c.clip(0, 255), body * 255.]).astype(np.uint8); shrink(Image.fromarray(im, 'RGBA'), 256, 224).save(os.path.join(OUT, 'pot.png'))
# the paint: lies over the well
q = ((x - cx) / 86) ** 2 + ((y - 58) / 20) ** 2; p = q < 1; v = np.clip(226 + 24 * np.exp(-(((x - 100) / 34) ** 2 + ((y - 51) / 6) ** 2)) - 46 * np.clip(q, 0, 1) ** 3, 0, 255)
shrink(Image.fromarray(np.dstack([v, v, v, p * 255.]).astype(np.uint8), 'RGBA'), 256, 224).save(os.path.join(OUT, 'paint.png'))
# the numbers: a dot is one, a bar is five, bars below; white, as wide as needed in 128 x 128
for n in range(1, 15):
    im = Image.new('L', (128 * S, 128 * S), 0); d = ImageDraw.Draw(im); dots, bars = n % 5, n // 5; R, B, G = 12, 19, 9; h = (2 * R if dots else 0) + bars * B + G * (bars + (dots > 0) - 1); top = 64 - h / 2
    for i in range(dots): px = 64 + (i - (dots - 1) / 2) * 30; d.ellipse([(px - R) * S, top * S, (px + R) * S, (top + 2 * R) * S], fill=255)
    top += 2 * R + G if dots else 0
    for i in range(bars): d.rounded_rectangle([8 * S, top * S, 120 * S, (top + B) * S], 6 * S, fill=255); top += B + G
    a = np.array(shrink(im, 128, 128)); Image.fromarray(np.dstack([np.full_like(a, 255)] * 3 + [a]), 'RGBA').save(os.path.join(OUT, 'maya_%d.png' % n))
