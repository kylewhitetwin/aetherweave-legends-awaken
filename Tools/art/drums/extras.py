#!/usr/bin/env python3
"""Drum Circle's small pieces, until Muse's come: the carved stones of the beat (token_low, _high, _rattle, _both, _empty) and your drumstick, in
Resources/Hearth/Drums; and a flame for Resources/Hearth/Fx.   python3 Tools/art/drums/extras.py   (needs pillow, numpy, scipy)"""
import os
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
H = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/'); rng = np.random.default_rng(8)
def n(h, w, s): a = nd.gaussian_filter(rng.standard_normal((h, w)), s); return a / a.std()
def save(p, rgb, a, size): Image.fromarray(np.dstack([np.clip(rgb, 0, 255), np.clip(a, 0, 1) * 255]).astype(np.uint8), 'RGBA').resize(size, Image.LANCZOS).save(H + p + '.png', optimize=True)
S = 512; yy, xx = np.mgrid[0:S, 0:S]; r = np.hypot(xx - 255.5, yy - 255.5)
def glyph(f): im = Image.new('L', (S, S)); f(ImageDraw.Draw(im)); return np.array(im) / 255.
def drum(d):
    d.ellipse((150, 120, 362, 200), fill=255); d.polygon([(150, 190), (362, 190), (336, 330), (346, 392), (300, 392), (290, 350), (222, 350), (212, 392), (166, 392), (176, 330)], fill=255); d.ellipse((178, 136, 334, 184), fill=0); d.line([(160, 236), (352, 236)], fill=0, width=14); d.line([(168, 290), (344, 290)], fill=0, width=14)
def sun(d, c=256, R=150):
    for i in range(8):
        a = i * np.pi / 4; u, v = np.array([np.cos(a), np.sin(a)]), np.array([-np.sin(a), np.cos(a)]); p = [c + u * R, c + u * R * .6 + v * R * .2, c + u * R * .6 - v * R * .2]; d.polygon([tuple(q) for q in p], fill=255)
    d.ellipse((c - R * .5, c - R * .5, c + R * .5, c + R * .5), fill=255); d.ellipse((c - R * .25, c - R * .25, c + R * .25, c + R * .25), fill=0)
def shell(d):
    p = []
    for t in np.linspace(0, 5.2 * np.pi, 260): q = 14 + 8.4 * t; p.append((262 + q * np.cos(t), 250 + q * np.sin(t)))
    d.line(p, fill=255, width=24, joint='curve'); d.ellipse((246, 234, 278, 266), fill=255); d.polygon([(390, 236), (420, 330), (330, 372)], fill=255)
def stone(name, color, g, inner=None):
    h = np.clip((248 - r) / 16, 0, 1) * 16; ring = np.clip((r - 196) / 8, 0, 1); col = np.ones((S, S, 1)) * np.array(color, float); h = h - 14 * (1 - ring) + 13 * nd.gaussian_filter(g, 3)   # a raised rim, a sunk middle, the sign raised in it
    if inner is not None: m = np.clip((172 - r) / 4, 0, 1); col = col * (1 - m[..., None]) + np.array(inner, float) * m[..., None]; h += 9 * np.clip((172 - r) / 12, 0, 1)
    h += .9 * n(S, S, 3) + .5 * n(S, S, 1.2); h = nd.gaussian_filter(h, 1.5); gy, gx = np.gradient(h); light = np.clip(.8 + (gx * .6 + gy * .8) * .42, .22, 1.7)
    c = col * light[..., None] * (1 + .07 * n(S, S, 26))[..., None]; c = c + (g * 30)[..., None]; c *= (1 - .5 * np.clip((r - 240) / 9, 0, 1))[..., None]; save('Drums/token_' + name, c, np.clip(252 - r, 0, 1), (160, 160))
stone('low', (192, 66, 46), glyph(drum)); stone('high', (226, 166, 56), glyph(sun)); stone('rattle', (52, 158, 116), glyph(shell)); stone('both', (192, 66, 46), glyph(lambda d: sun(d, 256, 138)), (232, 172, 60)); stone('empty', (84, 76, 72), np.zeros((S, S)))
# ---- your stick: the grip at the left, a head wound with rubber at the right
w, h = 1440, 200; y, x = np.mgrid[0:h, 0:w].astype(float); half = 24 + 6 * (1 - x / w); v = (y - 100) / half; body = (abs(v) < 1) & (x > 20) & (x < 1330); grain = nd.gaussian_filter(rng.standard_normal((h, w)), (1.6, 60)); grain /= grain.std(); light = .5 + .75 * np.exp(-((v + .4) / .5) ** 2) - .3 * np.clip(v, 0, 1); c = np.array([196, 140, 82.]) * (light * (1 + .09 * grain))[..., None]
grip = (x > 250) & (x < 520); band = ((x + v * 16) % 30) < 15; c[grip & band] = np.array([150, 44, 32.]) * light[grip & band][:, None]; c[grip & ~band] = np.array([226, 196, 140.]) * light[grip & ~band][:, None]
q = np.hypot((x - 1334) / 92, (y - 100) / 84); head = q < 1; shade = .42 + .75 * np.exp(-(((x - 1306) / 60) ** 2 + ((y - 66) / 46) ** 2)); wind = .9 + .1 * np.sin((x * .5 + y * .9) / 5) ; c[head] = (np.array([74, 62, 60.]) * (shade * wind * 1.5)[..., None])[head]
a = body | head; rim = a & ~nd.binary_erosion(a, iterations=5); c[rim] *= .4; save('Drums/stick', c, nd.gaussian_filter(a.astype(float), 1.2), (720, 100))
# ---- a flame, white-hot at the foot; the game gives it its colour
s = 256; y, x = np.mgrid[0:s, 0:s] / (s - 1.) * 2 - 1; up = (1 - y) / 2; x = x + .12 * np.sin(up * 5) * up; wide = .62 * np.clip(up * 5, 0, 1) ** .5 * np.clip(1 - up, 0, 1) ** .8 + .001; q = abs(x) / wide; a = np.clip((1 - q) * 1.9, 0, 1) ** 1.2 * np.clip(up * 9, 0, 1) * np.clip((1 - up) * 2.2, 0, 1); hot = np.clip(1.25 - q * 1.1 - up * .75, 0, 1)
save('Fx/flame', np.dstack([np.full((s, s), 255.), 168 + 87 * hot, 90 + 150 * hot ** 1.6]), a, (64, 96))
