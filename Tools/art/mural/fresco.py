#!/usr/bin/env python3
"""Makes real wall paintings of the six flat pictures of stand_ins.py: every patch gets a rounded form, light from the upper left, pigment that pools
at its edges and runs out in its middle, and all of it lies on plaster with a surface and fine cracks. No outline moves: the maps stay as they are.
   python3 Tools/art/mural/stand_ins.py && python3 Tools/art/mural/fresco.py   (once: a second time would do it twice)"""
import io, os
import numpy as np
from PIL import Image
from scipy import ndimage as nd
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/Mural'); W, H = 1280, 800
def read(n): return np.array(Image.open(os.path.join(OUT, n + '.bytes')).convert('RGB')).astype(float)
def write(n, a, q=88): b = io.BytesIO(); (a if isinstance(a, Image.Image) else Image.fromarray(a.clip(0, 255).astype(np.uint8))).save(b, 'JPEG', quality=q, subsampling=0); open(os.path.join(OUT, n + '.bytes'), 'wb').write(b.getvalue())
for k, name in enumerate('marigold dragonfly turkey ring gate sunrise'.split()):
    rng = np.random.default_rng(50 + k)
    def n(s, t=None): a = nd.gaussian_filter(rng.standard_normal((H, W)), (s, t or s)); return a / a.std()
    art, line = read(name + '_art'), read(name + '_line'); m = np.array(Image.open(os.path.join(OUT, name + '_map.bytes')).convert('RGB'))[..., 0].astype(int); y, x = np.mgrid[0:H, 0:W].astype(float)
    edge = (nd.maximum_filter(m, 3) != nd.minimum_filter(m, 3)); d = nd.distance_transform_edt(~edge); d = np.maximum(0, d - 1.5)
    # each patch a low cushion, as high as it is wide, at most 34 pixels to its top
    idx = np.arange(1, m.max() + 1); wide = np.ones(m.max() + 1); wide[1:] = np.clip(nd.maximum(d, m, idx), 6, 46); w = wide[m]; q = np.clip(d / w, 0, 1); h = np.sqrt(np.clip(1 - (1 - q) ** 2, 0, 1)) * w * .55; h = nd.gaussian_filter(h, 2.2); gy, gx = np.gradient(h); form = np.clip(-(gx * .62 + gy * .78) * -1, -1, 1)
    top = np.zeros(m.max() + 1); bot = np.ones(m.max() + 1); top[1:] = nd.minimum(y, m, idx); bot[1:] = nd.maximum(y, m, idx) + 1; fall = (y - top[m]) / (bot[m] - top[m])
    light = 1 + .34 * form + .13 * (q - .55) - .20 * np.exp(-d / 6.) + .11 * (.5 - fall) * np.clip(w / 30, .3, 1)
    wash = .045 * n(46) + .035 * n(15) + .022 * n(3, 11); bloom = np.clip(n(30) - 1.0, 0, 1) * .13   # thin places, where the plaster shows
    wall = .5 * n(1.1) + .8 * n(4) + .9 * n(13); vy, vx = np.gradient(wall); relief = np.clip((vx * .6 + vy * .8) * .17, -.14, .14)
    a, b = n(70), n(9); c1 = abs(a + .10 * b); gate = n(90) > .35; crack = np.exp(-(c1 / .006) ** 2) * gate; lip = np.roll(crack, (1, 1), (0, 1))
    lum = art @ [.3, .59, .11]; col = lum[..., None] + (art - lum[..., None]) * (1.10 + .16 * form)[..., None]; out = col * (light + wash)[..., None] + (np.clip(form, 0, 1) ** 2 * 26)[..., None] * np.array([1, .9, .68]); out = out * (1 - bloom[..., None]) + np.array([226, 204, 164.]) * bloom[..., None]
    for src, n2, s in ((out, '_art', 1.), (line, '_line', .8)):
        r = src * (1 + relief * s)[..., None]; r = r * (1 - .5 * crack * s)[..., None] + (lip * 20 * s)[..., None]; im = Image.fromarray(r.clip(0, 255).astype(np.uint8)); write(name + n2, im); write(name + ('_small_art' if n2 == '_art' else '_small'), im.resize((320, 200), Image.LANCZOS), 90)
