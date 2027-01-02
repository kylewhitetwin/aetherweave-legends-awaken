#!/usr/bin/env python3
"""The Ball Court's moving things (Kyle, 2 Jan 2027: the minigames looked too simple). Writes Resources/Hearth/Court:
   ball.png, ball_gold.png   the rubber ball rolling, 24 pictures, 6 across and 4 down, 170 px each; the light stays where it is
   crowd.png                 24 of the townsfolk from the waist up, 6 by 4, 170 px each
   ledge_l.png, ledge_r.png  the vines, banners and ledge of bg_ballcourt.jpg that stand in front of the crowd (bg pixels 0..1060 and 1500..2560, 0..600)
   knob_l.png, knob_r.png    the two carved buttons, 256 px; the word goes on their lower half
   gloss.png                 light and wear over the timing bar, 760 by 44
   python3 Tools/art/court/make.py"""
import os
import numpy as np
from PIL import Image
from scipy import ndimage as nd
RES = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/'); OUT = RES + 'Hearth/Court/'; S = 170; rng = np.random.default_rng(5)

def ball(name, dark, mid, lit, gloss):
    Q = 2; n = S * Q; y, x = (np.mgrid[0:n, 0:n] + .5) / n * 2 - 1; y, x = y * 1.045, x * 1.045; r2 = x * x + y * y; z = np.sqrt(np.clip(1 - r2, 0, 1)); P = np.stack([x, -y, z], -1)
    N = rng.standard_normal((15, 3)); N /= np.linalg.norm(N, axis=1)[:, None]; wd = rng.uniform(.17, .27, 15); tone = rng.uniform(.82, 1.14, 15); waves = [(rng.standard_normal(3) * f, rng.uniform(0, 7), a) for f, a in [(3, .5), (5, .4), (9, .3), (17, .25), (30, .2), (30, .2), (55, .16), (55, .16)] for _ in (0, 1)]
    L = np.array([-.46, .66, .60]); L /= np.linalg.norm(L); diff = np.clip(P @ L, 0, 1); h = L + np.array([0, 0, 1.]); h /= np.linalg.norm(h); spec = np.clip(P @ h, 0, 1); rim = (1 - z) ** 2.6 * np.clip(.35 + .65 * (P @ np.array([.7, .35, 0])), 0, 1); sheet = Image.new('RGBA', (S * 6, S * 4)); ax = np.array([.96, .22, .16]); ax /= np.linalg.norm(ax)
    for k in range(24):
        t = k / 24 * 2 * np.pi; c, s = np.cos(t), np.sin(t); K = np.array([[0, -ax[2], ax[1]], [ax[2], 0, -ax[0]], [-ax[1], ax[0], 0]]); R = np.eye(3) + s * K + (1 - c) * K @ K; p = P @ R; v = np.full((n, n), .9); edge = np.zeros((n, n)); bump = np.zeros((n, n))
        for i in range(15):
            d = p @ N[i]; a = np.abs(d) / wd[i]; on = a < 1; v = np.where(on, tone[i], v); edge = np.where(on, np.clip((a - .86) / .14, 0, 1), np.maximum(edge, np.exp(-((a - 1) / .22) ** 2) * (a >= 1) * .8)); bump = np.where(on, np.clip(-d * 1.4, -.25, .25) * np.sign(N[i] @ R.T @ L), bump)
        g = sum(a * np.sin(p @ f + ph) for f, ph, a in waves) * .34; v = v * (1 + .16 * g); light = .16 + .98 * diff ** .9 * (1 + bump); col = np.array(dark) + (np.array(mid) - dark) * np.clip(light * v, 0, 1)[..., None] + (np.array(lit) - mid) * np.clip(light * v - .62, 0, 1)[..., None] * 1.5; col = col * (1 - .58 * edge)[..., None]; col += (spec ** 26 * gloss * (1 - .4 * edge) * (1 + .5 * g))[..., None] * np.array([1, .93, .80]) + (rim * 92)[..., None] * np.array([1, .66, .38])
        al = np.clip((1 - np.sqrt(r2)) * n / 2.2, 0, 1); im = np.concatenate([col.clip(0, 255), al[..., None] * 255], -1).astype(np.uint8); sheet.paste(Image.fromarray(im).resize((S, S), Image.LANCZOS), (k % 6 * S, k // 6 * S))
    sheet.save(OUT + name)

def crowd():
    who = 'adult_coati_man adult_coati_woman child_squirrel_girl adult_kinkajou_man adult_peccary_woman fisherman_otter noblewoman_macaw child_opossum_boy servant_deer_woman merchant_armadillo adult_kinkajou_woman servant_rabbit_boy nobleman_macaw servant_deer_girl adult_peccary_man child_squirrel_boy servant_rabbit_woman farmer_deer child_opossum_girl soldier_puma servant_rabbit_girl servant_xolo_man fisherman_cormorant servant_rabbit_man'.split(); assert len(who) == 24; sheet = Image.new('RGBA', (S * 6, S * 4))
    for i, w in enumerate(who):
        im = Image.open(RES + 'Citizens/Full/' + w + '.png').convert('RGBA'); im = im.crop((0, 0, im.width, int(im.height * .66))); k = min((S - 8) / im.width, (S - 4) / im.height); im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS); sheet.paste(im, (i % 6 * S + (S - im.width) // 2, i // 6 * S + S - im.height))
    sheet.save(OUT + 'crowd.png')

def ledges():
    bg = np.array(Image.open(RES + 'Hearth/bg_ballcourt.jpg').convert('RGB')); f = bg.astype(float)
    for name, x0, line, ban in (('ledge_l', 0, [(0, -60), (100, 45), (200, 75), (300, 130), (400, 185), (500, 232), (600, 300), (700, 365), (800, 425), (900, 505), (1000, 560), (1060, 600)], ((668, 757, 330), (853, 915, 470))), ('ledge_r', 1500, [(1500, 590), (1560, 545), (1660, 488), (1760, 440), (1860, 385), (1960, 300), (2060, 238), (2160, 160), (2260, 105), (2360, 55), (2460, 0), (2560, -60)], ((1795, 1880, 345), (1645, 1706, 445)))):
        c = f[:600, x0:x0 + 1060]; y, x = np.mgrid[0:600, 0:1060]; l = np.interp(np.arange(1060) + x0, *zip(*line)); d = y - l; r, g, b = c[..., 0], c[..., 1], c[..., 2]; green = nd.gaussian_filter(((g > r * .86) & (g > b * 1.12)).astype(float), 1.6) > .42; leaf = green & (d > -62); leaf = nd.binary_opening(leaf, iterations=1); m = leaf | (d > 0)
        for a, e, bot in ban: m |= (x + x0 >= a) & (x + x0 < e) & (y < bot)
        m &= d < 130; al = nd.gaussian_filter(m.astype(float), .8); Image.fromarray(np.concatenate([c, al[..., None] * 255], -1).astype(np.uint8)).save(OUT + name + '.png')

def soft(h, w, k): return nd.zoom(rng.standard_normal((h // k + 3, w // k + 3)), k, order=3)[:h, :w]
def knobs():
    n = 512; y, x = (np.mgrid[0:n, 0:n] + .5) / n * 2 - 1; r = np.hypot(x, y); a = np.arctan2(y, x); hgt = np.zeros((n, n))
    hgt += np.interp(r, [0, .66, .70, .73, .76, .90, .94, .985, 1], [.30, .36, .36, .14, .52, .52, .74, .56, 0]); u = (a / (2 * np.pi) * 24) % 1; v = (r - .775) / .115; key = ((np.abs(v - .5) < .5) & (((v < .22)) | ((u > .0) & (u < .17)) | ((v > .78) & (u < .72)) | ((u > .55) & (u < .72) & (v > .40)) | ((v > .40) & (v < .60) & (u > .36) & (u < .72)))); hgt += nd.gaussian_filter(key.astype(float), 2.2) * .15
    ax, ay = x + .02, y + .24; d = np.abs(ay); arrow = (np.abs(ax - (d * 1.0 - .15)) < .085) & (d < .27); arrow = nd.gaussian_filter(arrow.astype(float), 3); hgt = nd.gaussian_filter(hgt, 2.4)
    g = soft(n, n, 24) * .5 + soft(n, n, 7) * .35 + soft(n, n, 3) * .25; gy, gx = np.gradient((hgt * 46 - g * .32 - nd.gaussian_filter(arrow, 2) * 5)); lit = np.clip(.64 + gx * .42 + gy * .55, .12, 1.45); gold = r > .735; stone = np.array([58, 44, 34.]); face = np.array([222, 166, 62.]); col = np.where(gold[..., None], np.array([206, 146, 48.]), face * (1 - .10 * np.clip(r / .7, 0, 1) ** 2)[..., None]); col = col * (1 + .07 * g)[..., None] * (.42 + .84 * lit)[..., None]; col = np.where((gold & ~key & (r > .775) & (r < .89))[..., None], col * .46, col); hi = np.clip(lit - .92, 0, 1); col += hi[..., None] * np.array([190, 160, 90.]); col = col * (1 - arrow[..., None] * .84) + np.array([26, 15, 4.]) * arrow[..., None] * .84; col *= (1 - .45 * np.exp(-((r - .735) / .02) ** 2))[..., None]
    al = np.clip((1 - r) * n / 3, 0, 1); im = Image.fromarray(np.concatenate([col.clip(0, 255), al[..., None] * 255], -1).astype(np.uint8)).resize((256, 256), Image.LANCZOS); im.save(OUT + 'knob_l.png')
    # the other one points right; lit from the same side, so it is carved again and not turned round
    arrow2 = arrow[:, ::-1]; base = col; gy2, gx2 = np.gradient(hgt * 46 - g * .32 - nd.gaussian_filter(arrow2, 2) * 5); lit = np.clip(.64 + gx2 * .42 + gy2 * .55, .12, 1.45); col = np.where(gold[..., None], np.array([206, 146, 48.]), face * (1 - .10 * np.clip(r / .7, 0, 1) ** 2)[..., None]); col = col * (1 + .07 * g)[..., None] * (.42 + .84 * lit)[..., None]; col = np.where((gold & ~key & (r > .775) & (r < .89))[..., None], col * .46, col); col += np.clip(lit - .92, 0, 1)[..., None] * np.array([190, 160, 90.]); col = col * (1 - arrow2[..., None] * .84) + np.array([26, 15, 4.]) * arrow2[..., None] * .84; col *= (1 - .45 * np.exp(-((r - .735) / .02) ** 2))[..., None]
    Image.fromarray(np.concatenate([col.clip(0, 255), al[..., None] * 255], -1).astype(np.uint8)).resize((256, 256), Image.LANCZOS).save(OUT + 'knob_r.png')
def gloss():
    h, w = 44, 760; y = (np.arange(h) + .5)[:, None] / h * np.ones((1, w)); g = soft(h, w, 5) * .6 + soft(h, w, 2) * .5; v = np.interp(y, [0, .06, .16, .45, .8, .95, 1], [.5, .42, .24, .03, -.20, -.44, -.6]) + .05 * g; v *= 1; a = np.clip(np.abs(v), 0, 1); c = np.where(v > 0, 255, 0); Image.fromarray(np.stack([c, c, c * .9, a * 255], -1).astype(np.uint8)).save(OUT + 'gloss.png')

ball('ball.png', (20, 13, 10), (88, 58, 40), (150, 106, 74), 150); ball('ball_gold.png', (92, 50, 8), (226, 158, 44), (255, 232, 150), 230); crowd(); ledges(); knobs(); gloss()
