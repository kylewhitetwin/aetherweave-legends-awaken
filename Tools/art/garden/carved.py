#!/usr/bin/env python3
"""Thirsty Garden's carved channels and its water, lit from the upper left (run after stand_ins.py, whose grooves and water these replace), and the
pond's life: caustic (light on the water, repeats), koi and koi_tail, shore (the bank's edge, water to the right), flow (a streak in a channel),
wood and soil (the box).   python3 Tools/art/garden/carved.py   (needs pillow, numpy, scipy)"""
import os
import numpy as np
from PIL import Image
from scipy import ndimage as nd
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/Garden/'); rng = np.random.default_rng(21)
def n(h, w, sy, sx=None): a = nd.gaussian_filter(rng.standard_normal((h, w)), (sy, sx or sy), mode='wrap'); return a / a.std()
def save(p, rgb, a=None, size=None):
    a = np.ones(rgb.shape[:2]) if a is None else a; im = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), np.clip(a, 0, 1) * 255]).astype(np.uint8), 'RGBA')
    if size: im = im.resize(size, Image.LANCZOS)
    im.save(OUT + p + '.png', optimize=True)
def col(c, l): return np.array(c, float)[None, None] * l[..., None]
S = 512; y, x = np.mgrid[0:S, 0:S].astype(float) + .5; ends = [(256, -40), (552, 256), (256, 552), (-40, 256)]
rough, fine, pebble = n(S, S, 9), n(S, S, 2), n(S, S, 5); glit = n(S, S, 14, 14)
for m in (m for m in range(3, 16) if bin(m).count('1') > 1):
    way = [ends[i] for i in range(4) if m >> i & 1]
    if len(way) == 2 and m not in (5, 10):
        t = np.linspace(0, 1, 160); a, b = [np.array({0: (256, 0), 1: (512, 256), 2: (256, 512), 3: (0, 256)}[i], float) for i in range(4) if m >> i & 1]; p = np.outer((1 - t) ** 2, a) + np.outer(2 * t * (1 - t), (256, 256)) + np.outer(t ** 2, b); p = np.vstack([a + (a - p[1]) * 12, p, b + (b - p[-2]) * 12]); segs = list(zip(p[:-1], p[1:]))
    else: segs = [((256., 256.), e) for e in way]
    d = np.full((S, S), 1e9)
    for a, b in segs:
        a, b = np.array(a, float), np.array(b, float); v = b - a; k = np.clip(((x - a[0]) * v[0] + (y - a[1]) * v[1]) / max(1e-6, v @ v), 0, 1); d = np.minimum(d, np.hypot(x - a[0] - k * v[0], y - a[1] - k * v[1]))
    d = nd.gaussian_filter(d, 3); rag = d + 2.2 * rough + .8 * fine; depth = np.clip((92 - rag) / 30, 0, 1); depth = depth * depth * (3 - 2 * depth)   # 0 on the tile, 1 on the channel's floor
    h = -34 * depth + 1.6 * pebble * depth + .8 * fine; gy, gx = np.gradient(nd.gaussian_filter(h, 1.2)); light = np.clip(1 + (gx * .62 + gy * .78) * .62, .28, 1.75); shade = nd.gaussian_filter(np.roll(1 - depth, (16, 13), (0, 1)), 7) * depth
    c = col((188, 112, 66), light) * (1 - depth[..., None]) + col((112, 66, 40), light) * depth[..., None]; c *= (1 - .55 * shade)[..., None] * (1 + .05 * rough + .05 * fine)[..., None]
    lip = np.exp(-((rag - 94) / 4.) ** 2) * np.clip(.5 + light - 1, 0, 1); c += (lip * 90)[..., None] * np.array([1, .86, .66]); save(f'groove_{m}', c, np.clip((101 - rag) / 7, 0, 1), (256, 256))
    edge = np.clip((72 - rag) / 9, 0, 1); mid = np.clip(1 - rag / 72, 0, 1); ridge = np.exp(-(glit / .22) ** 2); l = .74 + .2 * mid + .12 * ridge * mid ** .5 - .30 * shade; foam = np.exp(-((rag - 65) / 4.5) ** 2) * (.5 + .5 * np.clip(fine, -1, 1)); save(f'water_{m}', col((250, 253, 255), np.clip(l + .3 * foam, 0, 1)), edge * (.80 + .14 * mid + .1 * foam), (256, 256))
# a streak of light that runs down a channel
h, w = 40, 160; yy, xx = np.mgrid[0:h, 0:w].astype(float); u, v = (xx - 80) / 76, (yy - 20 - 3 * np.sin(xx / 24)) / 8; save('flow', np.full((h, w, 3), 255.), np.clip(1 - u * u, 0, 1) ** 1.2 * np.exp(-v * v * 2.2))
# light on the water: thin bright lines in a net, the same on all its sides
s = 512; a = n(s, s, 21) + .35 * n(s, s, 9); b = n(s, s, 27) + .35 * n(s, s, 11); net = np.exp(-(a / .13) ** 2) + np.exp(-(b / .13) ** 2); net = nd.gaussian_filter(net, 1.3, mode='wrap') * (.55 + .45 * np.clip(n(s, s, 40), -1, 1)); save('caustic', np.full((s, s, 3), 255.), np.clip(net, 0, 1) * .8)
# a fish from above, swimming to the right: body and tail
h, w = 96, 224; yy, xx = np.mgrid[0:h, 0:w].astype(float); u = (xx - 24) / 180; half = 27 * np.clip(np.sin(np.pi * np.clip(u, 0, 1) ** 1.25), 0, 1) ** .72 * (.55 + .5 * np.clip(u, 0, 1)) + .01; v = (yy - 48) / half; body = (abs(v) < 1) & (u > 0) & (u < 1); q = np.sqrt(np.clip(1 - v * v, 0, 1)); patch = np.clip((n(h, w, 9, 13) - .05) * 3, 0, 1); c = np.array([236, 108, 38.]) * (1 - patch[..., None]) + np.array([255, 236, 210.]) * patch[..., None]; c = c * (.55 + .5 * q)[..., None]; c += (np.exp(-((v + .1) / .16) ** 2) * 30)[..., None]
al = body.astype(float)
for sgn in (-1, 1):
    fx, fy = xx - 138, (yy - 48) * sgn - 18; fin = (fx < 4) & (fx > -44) & (fy > -4) & (fy < 26 * np.clip(-fx / 40, 0, 1) ** .6 + 3) & ~body; c[fin] = (255, 176, 104); al[fin] = .6
    e = np.hypot(xx - 182, (yy - 48) * sgn - 11.5) < 4; c[e] = (30, 16, 12)
save('koi', c, nd.gaussian_filter(al, .9)); h, w = 96, 96; yy, xx = np.mgrid[0:h, 0:w].astype(float); u = (88 - xx) / 80; half = 3 + 34 * np.clip(u, 0, 1) ** 1.3; v = (yy - 48) / half; notch = np.clip((u - .62) / .38, 0, 1) * .55; t = (abs(v) < 1) & (u > 0) & (u < 1) & (abs(v) > notch); c = col((255, 168, 92), .82 + .18 * np.sin(v * 11)); save('koi_tail', c, nd.gaussian_filter(t * (1 - .45 * np.clip(u, 0, 1)), 1))
# the shore: grass, a lip of wet earth, foam, then nothing
h, w = 1024, 160; yy, xx = np.mgrid[0:h, 0:w].astype(float); line = 74 + 9 * n(h, 1, 46, 1) + 5 * n(h, 1, 14, 1) + 2 * n(h, 1, 4, 1); q = xx - line; blade = 5 * n(h, w, 1.6, 9); grass = q + 26 + blade; g = n(h, w, 2.2, 1.6); e = n(h, w, 9); f = n(h, w, 2)
c = col((106, 142, 58), 1 + .09 * g + .07 * e); soil = np.clip(grass / 4, 0, 1); dark = np.clip((q + 24) / 34, 0, 1); c = c * (1 - soil[..., None]) + col((134, 92, 54), (1.06 - .5 * dark) * (1 + .1 * e + .07 * f)) * soil[..., None]; c *= (1 - .45 * np.exp(-((grass - 4) / 7) ** 2) * soil)[..., None]
foam = np.exp(-((q - 12 + 2 * e) / 3.2) ** 2) * .8 + .35 * np.exp(-((q - 27 + 4 * e) / 3) ** 2); land = np.clip((6 - q) / 5, 0, 1); wet = np.clip(1 - (q - 2) / 44, 0, 1) * .5; a = np.maximum(land, np.maximum(wet, foam)) * np.clip(xx / 46, 0, 1); c = c * land[..., None] + (1 - land[..., None]) * (np.array([30, 62, 58.]) * (1 - np.clip(foam, 0, 1)[..., None]) + np.array([226, 244, 236.]) * np.clip(foam, 0, 1)[..., None]); save('shore', c, a)
# the box: a beam, and the earth on its floor
h, w = 64, 512; yy, xx = np.mgrid[0:h, 0:w].astype(float); v = (yy - 32) / 30; g = .7 * n(h, w, 1.2, 60) + .3 * n(h, w, 4, 90); c = col((136, 84, 46), (1.0 - .5 * v * abs(v) + .1 * g)); c[:4] *= 1.25; c[-6:] *= .45; save('wood', c)
s = 512; e = .6 * n(s, s, 3) + .5 * n(s, s, 12); gy, gx = np.gradient(nd.gaussian_filter(e, 1, mode='wrap') * 6); save('soil', col((72, 46, 30), np.clip(1 + .45 * (gx + gy) * .5, .5, 1.6) * (1 + .1 * e)))
