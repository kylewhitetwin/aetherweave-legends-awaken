"""Muse's item pictures (29 Dec) made ready for the game: python3 -I Tools/art/items_prep.py <folder with her ten pngs>
The Temper Stones in silver and gold are recoloured from her copper one, so the glowing crack stays clean on all three;
the tea loses the two loose paws that held it (the brief asked for "two hands"), and the bowl's sides are filled in behind them."""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
src = sys.argv[1]
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Aetherweave")
ITEMS, FARM, RAIL = "Art/Items", "Resources/Farm", "Resources/Rail"

def load(n): return Image.open(os.path.join(src, n + ".png")).convert("RGBA")
def save(im, where, n, size=(256, 256)): im.resize(size, Image.LANCZOS).save(os.path.join(root, where, n + ".png"), optimize=True)

def stone(stops):
    A = np.asarray(load("temper_3")).astype(float)
    R, G, B = A[..., 0], A[..., 1], A[..., 2]
    L = 0.45 * R + 0.4 * G + 0.15 * B
    t = np.clip((R - 0.6 * G - 0.3 * B - 125) / 45, 0, 1); m = t * t * (3 - 2 * t)
    yy, xx = np.mgrid[0:1024, 0:1024]
    m *= ((xx > 260) & (xx < 720) & (yy > 210) & (yy < 760))   # the crack, not the shine at the edge
    xs = [s[0] for s in stops]
    c = np.stack([np.interp(L, xs, [s[1][i] for s in stops]) for i in range(3)], -1)
    A[..., :3] = c * (1 - m[..., None]) + A[..., :3] * m[..., None]
    return Image.fromarray(A.clip(0, 255).astype("uint8"))

def curve(pts, n=24):
    out, P = [], [pts[0]] + pts + [pts[-1]]
    for i in range(1, len(P) - 2):
        a, b, c, d = map(np.array, (P[i - 1], P[i], P[i + 1], P[i + 2]))
        for j in range(n):
            u = j / n
            out.append(tuple(0.5 * ((2 * b) + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (3 * b - a - 3 * c + d) * u ** 3)))
    return out + [pts[-1]]

def tea():
    k = 1024 / 540
    t = np.asarray(load("dish_metztea")); a = t.astype(float)
    P = lambda pts: curve([((x - 1020) * k, (y - 10) * k) for x, y in pts])
    L = P([(1093, 215), (1101, 258), (1116, 300), (1142, 334), (1178, 358), (1184, 385), (1181, 424)])
    R = P([(1480, 215), (1472, 258), (1457, 300), (1431, 334), (1395, 358), (1389, 385), (1394, 424)])
    mask = Image.new("L", (1024, 1024)); ImageDraw.Draw(mask).polygon(L + R[::-1], fill=255)
    M = np.asarray(mask.filter(ImageFilter.GaussianBlur(1.2))) / 255.0
    for y in range(int(275 * k), int(414 * k)):
        d = np.interp(y / k + 10, [285, 310, 345, 362, 400, 424], [10, 52, 52, 12, 12, 6]) * k
        for sg, side in ((1, L), (-1, R)):
            ex = min((abs(q[1] - y), q[0]) for q in side)[1]
            for i in range(int(d)):
                x, sx = int(ex + sg * i), int(ex + sg * (2 * d - i))
                f = min(1, (d - i) / (6 * k))
                a[y, x, :3] = t[y, sx, :3] * (1 - 0.45 * (1 - i / d)) * f + a[y, x, :3] * (1 - f); a[y, x, 3] = 255
    y0 = int(222 * k)
    for y in range(y0 + 5, int(414 * k)): a[y, :, 3] *= M[y]
    a[int(405 * k):int(425 * k), int(382 * k):, 3] = 0; a[int(405 * k):int(425 * k), :int(150 * k), 3] = 0   # last hairs
    im = Image.fromarray(a.clip(0, 255).astype("uint8"))
    ed = Image.new("RGBA", im.size); dr = ImageDraw.Draw(ed)
    for c in (L, R): dr.line([q for q in c if q[1] > y0], fill=(70, 26, 14, 255), width=6)
    im = Image.alpha_composite(im, ed.filter(ImageFilter.GaussianBlur(1)))
    im = im.crop(im.getbbox()); s = 960 / max(im.size); im = im.resize((int(im.width * s), int(im.height * s)), Image.LANCZOS)
    o = Image.new("RGBA", (1024, 1024)); o.paste(im, ((1024 - im.width) // 2, (1024 - im.height) // 2)); return o

for n in ("item_scroll", "item_tome", "item_stamina", "item_gold"): save(load(n), ITEMS, n)
save(tea(), FARM, "dish_metztea")
save(load("temper_3"), RAIL, "temper_3")
save(stone([(0, (18, 20, 26)), (40, (62, 68, 80)), (90, (140, 148, 162)), (150, (214, 220, 230)), (220, (255, 255, 255))]), RAIL, "temper_4")
save(stone([(0, (26, 16, 4)), (40, (98, 62, 10)), (90, (196, 142, 28)), (150, (250, 210, 84)), (220, (255, 246, 190))]), RAIL, "temper_5")
save(load("item_forge_rebate"), RAIL, "item_forge_rebate")
save(load("farm_torch").crop((256, 0, 768, 2048)), FARM, "farm_torch", (256, 1024))
