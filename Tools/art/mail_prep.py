#!/usr/bin/env python3
"""Muse's mail pictures (29 Dec) made ready for the game: python3 Tools/art/mail_prep.py <her folder>
Signs: trimmed to 384. The star's eyelid turns turquoise (red over white round a black middle looked like somebody else's ball).
Papers: the white rim left from their background goes; the folded letter is made as long as its row. The tied packet becomes
the Home Mail picture and Mapach's keepsake."""
import os, sys
import cv2, numpy as np
from PIL import Image
S = sys.argv[1]; R = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Aetherweave/Resources")
rd = lambda n: np.array(Image.open(f"{S}/{n}.png").convert("RGBA"))

def clean(a, cut, bleed):
    """Takes cut dots off the edge, and colours the next few from further in (no pale rim)."""
    m = (a[..., 3] > 128).astype(np.uint8); n, lab, st, _ = cv2.connectedComponentsWithStats(m); m = (lab == 1 + st[1:, 4].argmax()).astype(np.uint8)
    d = cv2.distanceTransform(cv2.copyMakeBorder(m, 1, 1, 1, 1, cv2.BORDER_CONSTANT), cv2.DIST_L2, 5)[1:-1, 1:-1]
    deep = (d > cut + bleed).astype(np.uint8); _, near = cv2.distanceTransformWithLabels(1 - deep, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    ys, xs = np.where(deep); look = np.zeros((near.max() + 1, 3), np.uint8); look[near[ys, xs]] = a[ys, xs, :3]
    o = a.copy(); rim = d <= cut + bleed; o[rim, :3] = look[near[rim]]; o[..., 3] = (np.clip(d - cut + .5, 0, 1) * 255).astype(np.uint8)
    return o

def trim(a): ys, xs = np.where(a[..., 3] > 20); return a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
def fit(a, size, pad):
    i = Image.fromarray(trim(a)); s = (size - pad * 2) / max(i.size); i = i.convert("RGBa").resize((round(i.width * s), round(i.height * s)), Image.LANCZOS).convert("RGBA")
    o = Image.new("RGBA", (size, size), (0, 0, 0, 0)); o.paste(i, ((size - i.width) // 2, (size - i.height) // 2)); return o
def wide(a): return Image.fromarray(trim(a)).convert("RGBa").resize((892, 284), Image.LANCZOS).convert("RGBA")
def put(i, path): i.save(f"{R}/{path}.png", optimize=True)
def row(i): o = Image.new("RGBA", (900, 288), (0, 0, 0, 0)); o.paste(i, (4, 2)); return o

for g in "sun fire maize water road heart star feather".split():
    a = rd("glyph_" + g)
    if g == "star":
        c = a[..., :3].astype(int); red = (c[..., 0] - c[..., 1] > 60) & (c[..., 0] - c[..., 2] > 60); f = np.clip((c[..., 0] - c[..., 1]) / 195., 0, 1)[..., None]
        a[..., :3] = np.where(red[..., None], (c * (1 - f) + np.array([24, 150, 146]) * f).clip(0, 255), c)
    put(fit(a, 384, 16), "Mail/glyph_" + g)
put(row(wide(clean(rd("paper_small"), 3, 7))), "Mail/paper_small")
a = rd("paper_folded"); hsv = cv2.cvtColor(a[..., :3], cv2.COLOR_RGB2HSV)
paper = ((a[..., 3] > 128) & (hsv[..., 1] > 48)).astype(np.uint8); paper = cv2.morphologyEx(cv2.morphologyEx(paper, cv2.MORPH_CLOSE, np.ones((9, 9))), cv2.MORPH_OPEN, np.ones((9, 9)))
a[..., 3] = paper * 255; a = trim(clean(a, 2, 5)); h, w = a.shape[:2]
x0, x1 = 90, 600   # the plain stretch between the left folds and the cord
add = int(h * 892 / 284) - w; mid = np.array(Image.fromarray(a[:, x0:x1]).convert("RGBa").resize((x1 - x0 + add, h), Image.LANCZOS).convert("RGBA"))
put(row(wide(np.hstack([a[:, :x0], mid, a[:, x1:]]))), "Mail/paper_folded")
t = clean(rd("letter_tied"), 1, 1); put(fit(t, 256, 4), "UI/Relic/menu_mail"); put(fit(t, 512, 14), "Keepsakes/jasper")
c = Image.fromarray(trim(clean(rd("mail_carry"), 1, 1))); c.thumbnail((400, 400), Image.LANCZOS); put(c, "Mail/mail_carry")   # he runs across Home when there is new mail
