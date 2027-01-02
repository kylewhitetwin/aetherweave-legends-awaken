"""The painted parts of the Ultimate banner (version C), cut and mixed from the game's own carved art. Writes Resources/BattleHud/banner_*.png.
body: plaster, light and shade (tinted in the game with his element)   light: the glow and rays behind him   gold: the carved key strip
near: one soft, close-up bit per element   gem, line: under the name   disc: the dark inside of the sun-stone   dim: the darkened fight"""
import os, sys, numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
HERE = os.path.dirname(os.path.abspath(__file__)); RS = os.path.join(HERE, '../../../Assets/Aetherweave/Resources/'); OUT = RS + 'BattleHud/banner_'
op = lambda p: Image.open(RS + p).convert('RGBA')
white = lambda a: Image.fromarray(np.dstack([np.full(a.shape + (3,), 255, 'uint8'), np.uint8(np.clip(a, 0, 1) * 255)]))
W, H = 1920, 1080; bw, bh = int(W * 1.35), int(H * .46); hx = -.20
# body
st = np.asarray(op('Rail/rail_tab.png').crop((70, 60, 480, 205)).convert('L').resize((bw // 2, int(bw / 2 * 145 / 410)), Image.BICUBIC), float); st = (st - st.mean()) / st.std(); st = np.hstack([st, st[:, ::-1]])[:bh]; st = np.pad(st, ((0, bh - st.shape[0]), (0, bw - st.shape[1])), mode='reflect')
X, Y = np.meshgrid((np.arange(bw) - bw / 2) / W, (np.arange(bh) - bh / 2) / bh); lit = np.exp(-((X - hx) / .34) ** 2 - (Y / .75) ** 2)
v = (.17 + .52 * lit) * (1 - .55 * (np.abs(Y) * 2) ** 3) * (1 - .45 * np.clip(np.abs(X) / .66, 0, 1) ** 2) * (1 + .10 * st)
me = op('UI/Relic/meander.png'); mh = int(bh * .30); me = me.resize((int(me.width * mh / me.height), mh), Image.LANCZOS); M = np.zeros((bh, bw)); ma = np.asarray(me, float); ma = ma[..., :3].mean(2) / 255 * ma[..., 3] / 255
for c in (.165, .835):
    y0 = int(c * bh - mh / 2)
    for x0 in range(-(me.width // 2), bw, me.width):
        a, b = max(0, x0), min(bw, x0 + me.width); M[y0:y0 + mh, a:b] += ma[:, a - x0:b - x0]
v += .10 * M; e = np.minimum(np.arange(bh), np.arange(bh)[::-1]) - 19.; v *= 1 - .66 * np.clip(1 - e / 46, 0, 1)[:, None] ** 1.6
Image.fromarray(np.uint8(np.clip(v, 0, 1) * 255)).convert('RGB').resize((1024, 192), Image.LANCZOS).save(OUT + 'body.png')
# the light and the rays behind him
rng = np.random.default_rng(3); an = np.arctan2(Y * bh, (X - hx) * W); r = np.hypot(Y * bh, (X - hx) * W) / bh; q = np.zeros_like(r)
for k in range(16): c = rng.uniform(-np.pi, np.pi); wd = rng.uniform(.03, .10); q += rng.uniform(.4, 1) * np.exp(-(((an - c + np.pi) % (2 * np.pi) - np.pi) / wd) ** 2)
white(.22 * lit ** 2 + np.clip(q, 0, 1) * np.exp(-r / 1.5) * np.clip(r / .25, 0, 1) * .42).resize((1024, 192), Image.LANCZOS).save(OUT + 'light.png')
# the carved key strip, two lengths mirrored so it runs on without a seam
s = op('Rail/rail_tab_on.png').crop((96, 7, 456, 37)); g = Image.new('RGBA', (720, 30)); g.paste(s, (0, 0)); g.paste(s.transpose(Image.FLIP_LEFT_RIGHT), (360, 0)); g.save(OUT + 'gold.png')
# close-up bits, out of focus: ember, verdant, tide, solar, arcane
E8 = op('Textures/Lodge3D/tex_fx_elements.png'); cell = lambda n: (lambda c, r: E8.crop((c * 256, r * 256, c * 256 + 256, r * 256 + 256)))(n % 4 + n // 32 * 4, n % 32 // 4); near = Image.new('RGBA', (640, 128))
def streak(c): x = np.sin(np.pi * np.linspace(0, 1, 120)) ** 1.6; y = np.exp(-(np.linspace(-1, 1, 120) / .11) ** 2); a = np.outer(y, x) * 235; o = np.zeros((128, 128, 4), 'uint8'); o[..., :3] = c; o[4:124, 4:124, 3] = a; return Image.fromarray(o)
def blurred(im):   # blur colour and edge together, so no dark rim
    a = np.asarray(im, float) / 255; p = np.dstack([a[..., :3] * a[..., 3:], a[..., 3]]); p = gaussian_filter(p, (5, 5, 0)); return Image.fromarray(np.uint8(np.clip(np.dstack([p[..., :3] / np.maximum(p[..., 3:], 1e-3), p[..., 3]]), 0, 1) * 255))
for i, c in enumerate((0, 9, 5, (255, 214, 120), (214, 170, 255))):
    if isinstance(c, tuple): im = streak(c)
    else: im = Image.new('RGBA', (128, 128)); im.paste(cell(c).resize((104, 104), Image.LANCZOS), (12, 12)); im = blurred(im)
    near.paste(im, (i * 128, 0))
near.save(OUT + 'near.png')
op('Rail/currency_divider.png').crop((0, 104, 35, 152)).save(OUT + 'gem.png')
ln = np.zeros((8, 512, 4), 'uint8'); ln[..., :3] = (238, 186, 88); ln[1:3, :, :3] = (255, 240, 190); ln[5:7, :, :3] = (140, 84, 26); ln[1:7, :, 3] = np.clip(1.25 - np.linspace(0, 1.25, 512), 0, 1) * 255; Image.fromarray(ln).save(OUT + 'line.png')
yy, xx = np.mgrid[-1:1:256j, -1:1:256j]; white(np.clip((1 - np.hypot(xx, yy)) * 40, 0, 1)).save(OUT + 'disc.png')
yy, xx = np.mgrid[-1:1:128j, -1:1:128j]; white(np.clip(.35 + .45 * np.hypot(xx, yy) ** 1.6, 0, .88)).save(OUT + 'dim.png')
print([(f, os.path.getsize(RS + 'BattleHud/' + f)) for f in sorted(os.listdir(RS + 'BattleHud')) if f.startswith('banner_') and f.endswith('png')])
