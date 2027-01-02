#!/usr/bin/env python3
"""The seaside until Muse paints it (Kyle, 2 Jan 2027: the flat one looked unfinished): the clouds of our own lake painting (bg_reeds), a sea worked
out wave by wave with that sky in it, hazy headlands and palms. Writes Resources/Hearth/bg_seaside.jpg and bg_seaside_dusk.jpg, 2560 x 1440.
   python3 Tools/art/fishing/seaside.py   (needs pillow, numpy, scipy)"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd
RES = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/'); W, H, HZ = 2560, 1440, 756; rng = np.random.default_rng(77)
def noise(h, w, sy, sx):
    gh, gw = int(h / sy) + 4, int(w / sx) + 4; g = rng.standard_normal((gh, gw)); return nd.map_coordinates(g, np.mgrid[0:h, 0:w] / np.array([sy, sx])[:, None, None] + 1, order=3, mode='wrap')
def fractal(h, w, sy, sx, o=5):
    a = np.zeros((h, w)); k = 1.; t = 0.
    for i in range(o): a += k * noise(h, w, max(1.2, sy / 2 ** i), max(1.2, sx / 2 ** i)); t += k * k; k *= .55
    return a / t ** .5
def mix(a, b, m): m = np.clip(m, 0, 1)[..., None]; return a * (1 - m) + np.asarray(b, float) * m
y, x = np.mgrid[0:H, 0:W].astype(float)
# ---- the sky: the lake's own clouds, the other way round, running out into haze above the horizon
src = Image.open(RES + 'bg_reeds.jpg').convert('RGB'); cut = src.crop((0, 0, 2190, 372)).transpose(Image.FLIP_LEFT_RIGHT).resize((W, 470), Image.LANCZOS); top = np.array(cut).astype(float); sky = np.zeros((H, W, 3)); sky[:470] = top
low = nd.gaussian_filter(top[300:470], (30, 420, 0)).mean(0)[None]; g = np.clip((y[330:HZ + 4] - 330) / (HZ - 330), 0, 1); haze = low * (1 - g[..., None] * .75) + np.array([226, 232, 226.]) * (g * .75)[..., None]; h = HZ + 4 - 330
c = fractal(h, W, 46, 210, 5) - .25 - .5 * abs(g - .45); cl = np.clip(c * 1.5, 0, 1) ** .8 * np.clip((1 - g) * 3, 0, 1); lit = np.clip(.5 + nd.sobel(nd.gaussian_filter(c, 5), 0) * .10, 0, 1); cloud = np.array([255, 246, 224.]) * (.70 + .30 * (1 - lit))[..., None] * np.array([1, .98, .99]); haze = mix(haze, cloud, cl * .85); m = np.clip((y[330:HZ + 4] - 330) / 130, 0, 1); m = m * m * (3 - 2 * m); sky[330:HZ + 4] = sky[330:HZ + 4] * (1 - m[..., None]) + haze * m[..., None]
SUN = 1660
def land(img, x0, x1, hgt, base, near, seed, temple=False):
    """A headland: a ridge of hills with woods on it, bluer the farther away."""
    n1 = fractal(1, W, 1, 300, 5)[0] * .22 + fractal(1, W, 1, 40, 4)[0] * .05; u = (np.arange(W) - x0) / (x1 - x0); env = np.clip(u, 0, 1) ** .55 * np.clip(1 - u, 0, 1) ** .55 * 1.55; ridge = HZ - hgt * env * (1 + n1) * ((u > 0) & (u < 1)); w = fractal(H, W, 26, 34, 5); t = np.clip((y - ridge) / np.maximum(1, HZ - ridge), 0, 1); m = (y > ridge + 1.6 * noise(H, W, 5, 6)) & (y < HZ + 1) & (ridge < HZ - 2)
    gy, gx = np.gradient(nd.gaussian_filter(w, 2.2)); l = np.clip(.62 + gx * 3.2 - gy * 4.2, .2, 1.3); col = np.array(base, float) * l[..., None]; rock = np.clip((t - .74 + .10 * w) * 5, 0, 1); col = mix(col, np.array([214, 184, 140.]) * (.62 + .45 * np.clip(.5 + .5 * noise(H, W, 30, 7), 0, 1))[..., None], rock * .8); col = mix(col, sky[HZ - 60:HZ - 20].mean((0, 1)) * np.array([.90, .97, 1.04]), np.full((H, W), 1 - near) + .22 * t * (1 - near)); a = nd.gaussian_filter(m.astype(float), .9)
    return mix(img, col, a)
pic = sky.copy(); pic = land(pic, 260, 1180, 150, (70, 104, 74), .30, 1); pic = land(pic, 1480, 2200, 104, (70, 104, 74), .24, 2); pic = land(pic, 1900, 2700, 190, (74, 108, 62), .52, 3); above = pic.copy()
# ---- the sea: rows of waves, smaller and closer together towards the horizon
yy = np.arange(H - HZ) + 1.; z = 1 / (yy / (H - HZ) * 1.0 + .0016); X = (x[HZ:] - W / 2) / W * z[:, None]; Z = np.broadcast_to(z[:, None], X.shape); hh = np.zeros_like(X); hx = np.zeros_like(X); hz = np.zeros_like(X)
for i in range(46):
    f = 2.2 * 1.17 ** i; th = rng.normal(0, .42); kx, kz = f * np.sin(th), f * np.cos(th); ph = rng.uniform(0, 7) + .9 * np.sin(X * 2.1 * (1 + i % 3) + i); amp = .30 / f ** 1.03; fade = np.clip(1.5 - f * Z ** 1.55 / (H - HZ) * 2.6, 0, 1); p = kx * X * 6 + kz * Z * 6 + ph; s = np.sin(p); hh += amp * s * fade; d = amp * np.cos(p) * (1 + .5 * s) * fade * 6; hx += kx * d; hz += kz * d
ny = 1.; slope = np.clip(hz * .52, -1.4, 1.4); side = np.clip(hx * .52, -1.4, 1.4); view = np.clip(yy / (H - HZ), 0, 1)[:, None]; fres = np.clip(.13 + (.84 - .34 * np.clip(view * 2, 0, 1)) * (1 - np.clip(view * 1.05 + .06 + slope * .34, 0, 1)) ** 2.3, .05, .96)
ry = np.clip(HZ - 6 - (np.abs(view) * 560 + slope * 190 + 60), 0, HZ - 4).astype(int); rx = np.clip(x[HZ:] + side * 210, 0, W - 1).astype(int); blur = nd.gaussian_filter(above, (7, 9, 0)); refl = blur[ry, rx]
deep, mid, shal = np.array([16, 84, 118.]), np.array([22, 132, 148.]), np.array([86, 196, 178.]); t = view; body = deep * (1 - np.clip(t * 2.6, 0, 1))[..., None] + mid * np.clip(t * 2.6, 0, 1)[..., None]; body = mix(body, shal, np.clip((t - .30) * 1.5 + .12 * fractal(H - HZ, W, 90, 420, 4), 0, 1) * .8); thin = np.clip(hh * 1.6 + .3, 0, 1); body = body * (.80 + .30 * np.clip(.5 + slope * .5, 0, 1))[..., None] + np.array([40, 92, 70.]) * (thin ** 2 * np.clip(t * 2, 0, 1) * .6)[..., None]
sea = body * (1 - fres[..., None]) + refl * fres[..., None] * np.array([.93, .98, 1.0]); dx = (x[HZ:] - SUN) / (200 + 900 * view); gl = np.exp(-dx ** 2) * np.clip(slope - .30 + .25 * noise(H - HZ, W, 3, 7), 0, 1) ** 1.5; sea += (gl * 300 * (1 - .9 * view) * (1 - .7 * np.clip(view * 3, 0, 1)))[..., None] * np.array([1, .96, .84])
crest = np.clip((slope - .62) * 2.2, 0, 1) * np.clip(hh * 3 + .2, 0, 1) * np.clip(fractal(H - HZ, W, 7, 26, 4) + .15, 0, 1); sea = mix(sea, (250, 252, 246), crest * .34 * np.clip(t * 5, .25, 1))
hz_ = np.exp(-(yy / 9.) ** 1.0)[:, None] * .55; sea = mix(sea, sky[HZ - 30:HZ].mean((0, 1)), np.broadcast_to(hz_, X.shape)); pic[HZ:] = sea
# ---- palms on the left, leaning out over the water
def palm(size, bx, by, tx, ty, s, seed, dark):
    r = np.random.default_rng(seed); Q = 2; im = Image.new('RGBA', (W * Q, H * Q)); d = ImageDraw.Draw(im); n = 64; P = [np.array([(1 - t) ** 2 * bx + 2 * t * (1 - t) * (bx + (tx - bx) * .18) + t * t * tx, (1 - t) ** 2 * by + 2 * t * (1 - t) * (by + (ty - by) * .62) + t * t * ty]) for t in np.linspace(0, 1, n)]
    for i in range(n - 1):
        a, b = P[i], P[i + 1]; w = s * (.150 - .085 * i / n + (.05 if i < 3 else 0)); nrm = np.array([-(b - a)[1], (b - a)[0]]); nrm = nrm / np.hypot(*nrm)
        for k in range(10): u0, u1 = k / 10 * 2 - 1, (k + 1) / 10 * 2 - 1; l = .46 + .62 * np.exp(-((u0 - .42) / .5) ** 2) - .12 * (i % 2); c = tuple(int(v * l * dark) for v in (176, 142, 104)); d.polygon([tuple((q + nrm * w * u) * Q) for q, u in ((a, u0), (a, u1), (b, u1), (b, u0))], fill=c + (255,))
    top = P[-1]
    def fan(ang, stalk, size, tone):
        """A leaf of a fan palm: its stalk, and blades spread from the end of it, drooping at their tips. (No coconuts: they came with the ships.)"""
        p = top.copy(); an = ang
        for i in range(12): q = p + np.array([np.cos(an), -np.sin(an)]) * stalk / 12; d.line([tuple(p * Q), tuple(q * Q)], fill=tuple(int(v * tone * dark) for v in (150, 156, 78)) + (255,), width=int(s * .030 * Q)); p = q; an -= .030 * (1 if np.cos(ang) > 0 else -1)
        n = 23; sq = .55 + .45 * abs(np.cos(ang * .9 + .5 * seed))
        for k in sorted(range(n), key=lambda k: -abs(k - n / 2)):
            f = (k / (n - 1) - .5) * 2; a2 = an + f * 2.05; L = size * (1 - .26 * abs(f) ** 1.6) * r.uniform(.93, 1.06); dr = np.array([np.cos(a2), -np.sin(a2) * sq - .0]); m = p + dr * L * .62; e = p + dr * L + np.array([0, L * (.20 + .16 * abs(f))]); nv = np.array([-dr[1], dr[0]]); nv = nv / np.hypot(*nv) * size * .066; l = tone * (.66 + .46 * (.5 - .5 * dr[1]) + .16 * (k % 2)) * r.uniform(.92, 1.08) * dark; c = tuple(int(np.clip(v * l, 0, 255)) for v in (134, 166, 74)); d.polygon([tuple(v * Q) for v in (p, m - nv, e, m + nv)], fill=c + (255,)); d.line([tuple(p * Q), tuple(m * Q), tuple(e * Q)], fill=tuple(int(np.clip(v * l * .72, 0, 255)) for v in (118, 150, 70)) + (255,), width=Q)
    for i in range(9): a = -1.57 + r.normal(0, .55); e = top + np.array([np.cos(a), -np.sin(a)]) * s * r.uniform(.5, .8); d.line([tuple(top * Q), tuple(e * Q)], fill=tuple(int(v * dark * r.uniform(.7, 1)) for v in (150, 116, 72)) + (255,), width=int(s * .05 * Q))   # last year's leaves
    A = [(-1.0, .62, .9), (4.1, .62, .9), (-.62, .80, 1.), (3.75, .80, 1.), (-.22, .92, 1.), (3.38, .92, 1.), (.16, .95, 1.), (2.95, .95, 1.), (.55, .92, 1.), (2.58, .92, 1.), (.98, .86, .95), (2.16, .86, .95), (1.57, .78, .9), (-.3, .34, .74), (3.5, .34, .74), (.5, .40, .78), (2.6, .38, .78), (1.3, .30, .74), (1.9, .42, .7), (.1, .10, .62), (3.0, .12, .62), (1.5, .06, .60)]
    for i, (a, st, l) in enumerate(A): fan(a + r.normal(0, .15), s * .78 * st * r.uniform(.84, 1.14), s * .62 * l * r.uniform(.86, 1.12), .50 + .030 * i)
    return im.resize((W, H), Image.LANCZOS)
def put(img, im): a = np.array(im).astype(float); return mix(img, a[..., :3], a[..., 3] / 255)
pic = put(pic, palm(1, 20, 1560, 96, 690, 150, 4, .74)); pic = put(pic, palm(1, 250, 1580, 330, 560, 172, 9, .92)); pic = put(pic, palm(1, 130, 1600, 60, 400, 205, 12, 1.))
g = noise(H, W, 2.2, 2.2); stroke = nd.gaussian_filter(rng.standard_normal((H, W)), (1.1, 4)); pic = pic * (1 + .012 * g + .05 * stroke)[..., None]
Image.fromarray(pic.clip(0, 255).astype(np.uint8)).save(RES + 'bg_seaside.jpg', quality=90)
# ---- dusk: the same, with the sun down by the headlands
lum = (pic @ [.3, .59, .11])[..., None]; u = np.clip(y / HZ, 0, 1)[..., None]; t = np.where(y[..., None] < HZ, u, 1 - .85 * np.clip((y[..., None] - HZ) / (H - HZ), 0, 1)); tint = np.array([96, 84, 158.]) * (1 - t) + np.array([255, 158, 92.]) * t; base = lum * .55 + pic * .45; dusk = base / 255 * tint * 1.22; sky_ = (y < HZ)[..., None] * (lum > 205) * np.clip((lum - 205) / 50, 0, 1); dusk = dusk + sky_ * np.array([60, 20, 6.]); sx, sy = SUN - 260, HZ - 62; r = np.hypot(x - sx, (y - sy)); land_ = nd.gaussian_filter((np.abs(above - sky).sum(-1) > 24).astype(float), 1); free = np.where(y < HZ, 1 - .9 * land_, .0); palmy = np.abs(pic - np.where(y[..., None] < HZ, above, pic)).sum(-1) > 90; free = free * (1 - nd.gaussian_filter((palmy & (y < HZ)).astype(float), 1)); dusk += (np.exp(-(r / 420) ** 1.3) * 95 * np.where(y < HZ, 1, .45))[..., None] * np.array([1, .62, .28]); dusk = mix(dusk, (255, 240, 200), np.clip((58 - r) / 4, 0, 1) * free)
sdx = (x - sx) / (60 + 2.0 * np.clip(y - HZ, 0, None) * .5); sl = np.zeros((H, W)); sl[HZ:] = np.clip(slope + .15 + .2 * noise(H - HZ, W, 3, 9), 0, 1); dusk += (np.exp(-sdx ** 2) * sl ** 1.6 * 150 * (1 - .8 * np.clip((y - HZ) / (H - HZ) * 1.5, 0, 1)) * (y > HZ))[..., None] * np.array([1, .72, .40])
Image.fromarray(dusk.clip(0, 255).astype(np.uint8)).save(RES + 'bg_seaside_dusk.jpg', quality=90)
