"""The climbing tower's floors (Screens/TowerScreen.cs; Kyle, 1 Jan 2027), cut and lit from the game's own stone, gold, torches and curtain.
Writes Resources/BattleHud/tower_floor_<night|day>_<dark|lit>.png (920 x 192, the steps on the right; the game flips every other one) and
tower_boss_<night|day>_<dark|lit>.png (920 x 280). dark: not climbed yet, torches out, curtain down. lit: torches burning, the door open."""
import os, numpy as np
from PIL import Image, ImageDraw, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__)); A = os.path.join(HERE, '../../../Assets/Aetherweave/'); OUT = A + 'Resources/BattleHud/tower_'
op = lambda p: Image.open(A + 'Resources/' + p).convert('RGBA'); T = 'Textures/Lodge3D/tex_'; W = 920; CX = W // 2
fit = lambda im, h: im.resize((max(1, int(im.width * h / im.height)), h), Image.LANCZOS)
def tile(t, w, h, s, ox=0, oy=0):
    q = t.resize((s, s), Image.LANCZOS); o = Image.new('RGBA', (w, h)); [o.paste(q, (x, y)) for x in range(-(ox % s), w, s) for y in range(-(oy % s), h, s)]; return o
def strip(w, h): s = fit(op('BattleHud/banner_gold.png'), h); o = Image.new('RGBA', (w, h)); [o.paste(s, (x, 0)) for x in range(0, w, s.width)]; return o
def glow(d, c, a): y, x = np.mgrid[0:d, 0:d]; v = np.clip(1 - np.hypot(x - d / 2, y - d / 2) / (d / 2), 0, 1) ** 2 * 255 * a; return Image.fromarray(np.dstack([np.broadcast_to(np.array(c, 'uint8'), (d, d, 3)), v.astype('uint8')]))
def put(b, im, x, y):
    x, y = int(x), int(y); im = im.crop((max(0, -x), max(0, -y), min(im.width, b.width - x), min(im.height, b.height - y)))
    if im.width > 0 and im.height > 0: b.alpha_composite(im, (max(0, x), max(0, y)))
def floor(day, lit, boss):
    H = 280 if boss else 192; led = 30; h = H - led; half = 424; x0 = CX - half; w = half * 2; alb = Image.new('RGBA', (W, H)); em = Image.new('RGBA', (W, H)); lights = []
    a = np.asarray(tile(op(T + 'stone_block_wall.png'), w, h, 300, 97, 53), float).copy(); l = a[..., :3].mean(2, keepdims=True); a[..., :3] = (l * .72 + a[..., :3] * .28) * np.array([.96, .93, .90])
    if boss: a[..., :3] = np.clip(np.asarray(tile(op(T + 'temple_stone_dark.png'), w, h, 420, 30, 60), float)[..., :3] * 2.3 + 8, 0, 255)
    yy = np.arange(h)[:, None, None]; a[..., :3] *= (.62 + .45 * yy / h) * np.where(yy < 46, .55 + .45 * yy / 46, 1); a[..., :3] *= 1 - .35 * np.abs(np.linspace(-1, 1, w))[None, :, None] ** 4; alb.paste(Image.fromarray(a.clip(0, 255).astype('uint8')), (x0, led))
    for s in (-1, 1):
        p = tile(op(T + 'beam_painted.png').crop((60, 0, 166, 512)).resize((512, 512)), 44, h, 150); x = x0 - 6 if s < 0 else CX + half - 38; alb.alpha_composite(p, (x, led)); ImageDraw.Draw(alb).rectangle((x, led, x + 44, led + h), outline=(30, 14, 8, 255), width=3)
    alb.alpha_composite(tile(op(T + 'stone_block_wall.png'), W, 18, 260, 31, 40), (0, 0)); alb.alpha_composite(strip(W, led - 6), (0, 14)); sh = Image.new('RGBA', (w + 20, 26)); ImageDraw.Draw(sh).rectangle((0, 0, w + 20, 12), fill=(0, 0, 0, 190)); put(alb, sh.filter(ImageFilter.GaussianBlur(7)), x0 - 10, led + 2)
    dw, dh = (190, h - 50) if boss else (118, h - 34); dx, dy = CX - dw // 2, H - dh; d = ImageDraw.Draw(alb); d.rectangle((dx - 16, dy - 16, dx + dw + 16, H), fill=(96, 70, 52, 255), outline=(24, 12, 8, 255), width=3); alb.alpha_composite(strip(dw + 52, 20), (dx - 26, dy - 22))
    inn = Image.new('RGBA', (dw, dh), (14, 9, 10, 255))
    if lit or boss: g = glow(int(dh * 2.2), (255, 52, 30) if boss else (255, 166, 76), .9 if lit else .5); inn.alpha_composite(g.crop((g.width // 2 - dw // 2, g.height // 2 - dh // 3, g.width // 2 - dw // 2 + dw, g.height // 2 - dh // 3 + dh)))
    else: inn = Image.blend(op(T + 'door_cloth.png').resize((dw, dh), Image.LANCZOS), Image.new('RGBA', (dw, dh), (8, 8, 22, 255)), .45 if day else .62)
    em.alpha_composite(inn, (dx, dy))
    for s in (-1, 1):
        tp = fit(op('Farm/farm_torch.png'), 158 if boss else 128); tx = CX + s * (dw // 2 + 56); ty = H - tp.height - 18
        if lit: alb.alpha_composite(tp, (int(tx - tp.width / 2), ty)); em.alpha_composite(tp.crop((0, 0, tp.width, int(tp.height * .36))), (int(tx - tp.width / 2), ty)); lights.append((tx, ty + 24, (1., .34, .18) if boss else (1., .60, .26), 1.45, 300 if boss else 250)); put(em, glow(180, (255, 70, 34) if boss else (255, 140, 50), .5), tx - 90, ty - 66)
        else: q = np.asarray(tp).copy(); q[:int(tp.height * .27), :, 3] = 0; alb.alpha_composite(Image.fromarray(q), (int(tx - tp.width / 2), ty))
    if boss:
        for s in (-1, 1): hd = fit(op(T + 'ruins_head_a.png'), int(h * .82)); x = CX + s * (half - 118) - hd.width // 2; put(alb, hd, x, H - hd.height + 14); lights.append((x + hd.width // 2, H - 30, (1., .3, .16), .8 if lit else .3, 190))
    else:   # the steps up to the next ledge
        N, sw = 9, 26; tot = h + led - 4; st = Image.new('RGBA', (N * sw + 4, tot + 4)); m = Image.new('L', st.size); dd = ImageDraw.Draw(m); [dd.rectangle((i * sw, tot - int(tot * (i + 1) / N), (i + 1) * sw, tot + 4), fill=255) for i in range(N)]
        st.paste(tile(op(T + 'stone_block_wall.png'), N * sw + 4, tot + 4, 210, 11, 9), (0, 0), m); dd = ImageDraw.Draw(st)
        for i in range(N): y = tot - int(tot * (i + 1) / N); dd.rectangle((i * sw, y, (i + 1) * sw + 3, y + 6), fill=(236, 206, 172, 255)); dd.rectangle((i * sw, y + 6, (i + 1) * sw, y + 9), fill=(60, 34, 24, 255)); dd.line((i * sw, y, i * sw, y + int(tot / N)), fill=(60, 34, 24, 255), width=3)
        x = CX + half - 64 - st.width; k = Image.new('L', (st.width + 80, st.height + 80)); k.paste(st.getchannel('A'), (40, 40)); q = Image.new('RGBA', k.size); q.putalpha(k.filter(ImageFilter.GaussianBlur(13)).point(lambda v: int(v * .85))); q.paste((0, 0, 0, 0), (0, q.height - 40, q.width, q.height)); put(alb, q, x - 50, 4 - 34)
        b = np.asarray(st, float).copy(); b[..., :3] = np.clip(b[..., :3] * np.array([1.16, 1.06, .90]), 0, 255); put(alb, Image.fromarray(b.astype('uint8')), x, 4)
    c = np.asarray(alb, float) / 255; yy, xx = np.mgrid[0:H, 0:W]; amb = np.ones((H, W, 3)) * (np.array([1.0, .96, .90]) * (.95 if lit else .72) if day else np.array([.30, .36, .56]) * (1. if lit else .92))
    for x, y, k, s, r in lights: amb = amb + (np.clip(1 - np.hypot(xx - x, (yy - y) * 1.1) / r, 0, 1) ** 1.7 * s * (.55 if day else 1))[..., None] * np.array(k)
    c = c.copy(); c[..., :3] = 1 - np.exp(-c[..., :3] * amb * 1.35); o = Image.fromarray(np.uint8(np.clip(c, 0, 1) * 255)); o.alpha_composite(em); o.save(OUT + '%s_%s_%s.png' % ('boss' if boss else 'floor', 'day' if day else 'night', 'lit' if lit else 'dark'))
for day in (0, 1):
    for lit in (0, 1):
        for boss in (0, 1): floor(day, lit, boss)
print('done')
