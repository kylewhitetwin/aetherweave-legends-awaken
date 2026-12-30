"""The gold heart for a hero at his highest bond, and a clean empty one, from Muse's red one (Rail/heart_on; Kyle, 29 Dec).
python3 -I Tools/art/heart_prep.py"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Aetherweave/Resources/Rail/")
im = Image.open(R + "heart_on.png").convert("RGBA"); a = np.asarray(im).astype(float); r, g, b = a[..., 0], a[..., 1], a[..., 2]
# the gem: everything inside the rim, found by filling out from the middle over reds
red = Image.fromarray((((r - g > 45) & (g < 0.42 * r + 30) & (b > 0.55 * g)) * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3))
f = red.copy(); ImageDraw.floodfill(f, (48, 48), 128)
gem = Image.fromarray(((np.asarray(f) == 128) * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(3))
o = gem.copy(); ImageDraw.floodfill(o, (0, 0), 128); gem = Image.fromarray(((np.asarray(o) != 128) * 255).astype(np.uint8))   # the shine on it is part of it
m = np.asarray(gem.filter(ImageFilter.GaussianBlur(0.8))).astype(float)[..., None] / 255
L = np.clip((0.6 * r + 0.25 * g + 0.15 * b) / 190, 0, 1)
ramp = lambda s: np.stack([np.interp(L, [q[0] for q in s], [q[1][i] for q in s]) for i in range(3)], -1)
def save(fill, n):
    o = a.copy(); o[..., :3] = fill * m + a[..., :3] * (1 - m); Image.fromarray(o.clip(0, 255).astype(np.uint8)).save(R + n + ".png", optimize=True)
save(ramp([(0, (120, 62, 6)), (.35, (214, 140, 24)), (.65, (255, 205, 72)), (1, (255, 250, 214))]), "heart_gold")
save(ramp([(0, (22, 14, 14)), (1, (70, 48, 50))]), "heart_off")
