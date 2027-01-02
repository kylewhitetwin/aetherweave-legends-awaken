#!/usr/bin/env python3
"""Stand-ins for Nilo's Mural: six pictures in patches, each with its sketch, its painting and the map of its patches.
   python3 Tools/art/mural/stand_ins.py [picture ...]   (needs numpy, scipy, pillow)
For each picture <id> it writes, in Resources/Hearth/Mural (read by Core/NilosMural and MuralScreen):
   <id>_map.bytes   a PNG, 1280 x 800: red = the patch (1 to n) a pixel belongs to
   <id>_line.bytes  a JPG: the bare plaster with the sketch on it      <id>_art.bytes  a JPG: the finished painting
   <id>_small.bytes, <id>_small_art.bytes, <id>_small_map.bytes   the same at 320 x 200, for the wall of pictures and Your Room
   <id>.txt         "pot name #colour" lines, then "patch number x y room" lines (number = its pot, from 1; x, y from the top left)
To put a better painting in: keep the map, paint over <id>_art (same size, same outlines), save it under the same name."""
import io, os, sys
import numpy as np
from math import cos, sin, pi, hypot
from PIL import Image, ImageDraw
from scipy import ndimage as nd
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/Mural')
W, H, S = 1280, 800, 2
RED, DEEP, ORANGE, YELLOW, CREAM, GREEN, JADE, BLUE, NIGHT, BROWN, DARK, PINK, STONE = ('Red', '#b4381f'), ('Wine', '#7c2618'), ('Orange', '#e07a28'), ('Yellow', '#f2bd3a'), ('Cream', '#f3e3bd'), ('Green', '#54803a'), ('Jade', '#2d9a86'), ('Blue', '#4a9fc4'), ('Night blue', '#245683'), ('Earth', '#8f5a33'), ('Black', '#3a2620'), ('Rose', '#dc8c78'), ('Stone', '#c9a777')

def spline(p, n=14):
    """A smooth closed line through the points."""
    o = []; m = len(p)
    for i in range(m):
        a, b, c, d = (np.array(p[(i + j) % m], float) for j in (-1, 0, 1, 2))
        for t in np.linspace(0, 1, n, endpoint=False): o.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return o
def circle(x, y, r, ry=None, n=80): return [(x + r * cos(2 * pi * i / n), y + (ry or r) * sin(2 * pi * i / n)) for i in range(n)]
def box(x0, y0, x1, y1): return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
def petal(x, y, a, r0, r1, w, tip=.72):
    """A petal from r0 to r1 in the direction a (degrees, 0 = up), w wide."""
    a = np.radians(a); u = np.array([sin(a), -cos(a)]); v = np.array([cos(a), sin(a)]); c = np.array([x, y])
    at = lambda r, s: tuple(c + u * r + v * s)
    L = r1 - r0; return spline([at(r0, -w * .2), at(r0 + L * .35, -w * .43), at(r0 + L * tip, -w * .5), at(r0 + L * .95, -w * .26), at(r1, 0), at(r0 + L * .95, w * .26), at(r0 + L * tip, w * .5), at(r0 + L * .35, w * .43), at(r0, w * .2)])
def wedge(x, y, r0, r1, a0, a1, n=24):
    f = lambda r, a: (x + r * sin(np.radians(a)), y - r * cos(np.radians(a)))
    return [f(r1, a) for a in np.linspace(a0, a1, n)] + [f(r0, a) for a in np.linspace(a1, a0, n)]
def line(pts, w0, w1=None):
    """A band along the points, w0 wide at its start and w1 at its end."""
    w1 = w0 if w1 is None else w1; p = [np.array(q, float) for q in pts]; l, r = [], []
    for i, q in enumerate(p):
        d = p[min(i + 1, len(p) - 1)] - p[max(i - 1, 0)]; d /= max(1e-6, hypot(*d)); v = np.array([-d[1], d[0]]) * (w0 + (w1 - w0) * i / (len(p) - 1)) / 2; l.append(tuple(q + v)); r.append(tuple(q - v))
    return l + r[::-1]
def curve(pts, n=16):
    o = []; p = [np.array(q, float) for q in ([pts[0]] + list(pts) + [pts[-1]])]
    for i in range(1, len(p) - 2):
        a, b, c, d = p[i - 1:i + 3]
        for t in np.linspace(0, 1, n, endpoint=i == len(p) - 3): o.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return o

class Picture:
    def __init__(self, id, pots): self.id, self.pots, self.shapes, self.marks = id, pots, [], []
    def add(self, pot, pts): self.shapes.append((self.pots.index(pot), pts))
    def mark(self, colour, pts, w=4, fill=False, sketch=True): self.marks.append((colour, pts, w, fill, sketch, len(self.shapes)))   # a stroke, not a patch; shapes added later cover it
    def frame(self, pot, t=34, corner=None):
        self.add(pot, box(0, 0, W, t)); self.add(pot, box(0, H - t, W, H)); self.add(pot, box(0, t, t, H - t)); self.add(pot, box(W - t, t, W, H - t))
        if corner:
            for x in (0, W - t * 1.6):
                for y in (0, H - t * 1.6): self.add(corner, box(x, y, x + t * 1.6, y + t * 1.6))
    def fret(self, colour, y, x0, x1, step=64, h=18, w=5, flip=1):
        n = int((x1 - x0 + step * .38) // step); x0 = (x0 + x1 - n * step + step * .38) / 2
        for x in x0 + step * np.arange(n): self.mark(colour, [(x, y + flip * h / 2), (x, y - flip * h / 2), (x + step * .62, y - flip * h / 2), (x + step * .62, y + flip * h * .2), (x + step * .32, y + flip * h * .2)], w)

def noise(shape, sx, sy, seed):
    n = nd.gaussian_filter(np.random.default_rng(seed).standard_normal(shape).astype(np.float32), (sy, sx), mode='wrap'); return n / n.std()

def save(p):
    shape = Image.new('I', (W * S, H * S), 0); d = ImageDraw.Draw(shape)
    for i, (pot, pts) in enumerate(p.shapes): d.polygon([(x * S, y * S) for x, y in pts], fill=i + 1)
    sh = np.array(shape); sh[sh == 0] = 1   # whatever nothing covers is the first shape's
    # patches: every piece of a shape that is big enough to touch; crumbs go with the patch beside them
    ids = np.zeros_like(sh); pots, n = [], 0
    for i, (pot, _) in enumerate(p.shapes):
        where = nd.find_objects((sh == i + 1).astype(int));
        if not where: continue
        z = where[0]; lab, m = nd.label(sh[z] == i + 1)
        for j in range(1, m + 1):
            piece = lab == j
            if piece.sum() < 500 * S * S / 2: continue
            if nd.distance_transform_edt(np.pad(piece, 1)).max() < 9.5 * S: continue
            n += 1; ids[z][piece] = n; pots.append(pot)
    assert n < 250; near = nd.distance_transform_edt(ids == 0, return_distances=False, return_indices=True); ids = ids[tuple(near)]
    wob = noise(sh.shape, 9, 9, 3); edge = np.zeros(sh.shape, bool)
    edge[1:] |= sh[1:] != sh[:-1]; edge[:, 1:] |= sh[:, 1:] != sh[:, :-1]; far = nd.distance_transform_edt(~edge).astype(np.float32)
    hexs = lambda c: np.array([int(c[k:k + 2], 16) for k in (1, 3, 5)], np.float32)
    # the plaster
    grain = noise(sh.shape, .8, .8, 1) * .012 + noise(sh.shape, 60, 60, 2) * .025 + noise(sh.shape, 7, 5, 8) * .012
    wall = hexs('#ead3ad')[None, None] * (1 + grain[..., None])
    marks = Image.new('RGBA', (W * S, H * S), (0, 0, 0, 0)); md = ImageDraw.Draw(marks); faint = Image.new('L', (W * S, H * S), 0); fd = ImageDraw.Draw(faint)
    over = Image.new('I', (W * S, H * S), 0); od = ImageDraw.Draw(over)
    for colour, pts, w, fill, sk, top in p.marks:
        q = [(x * S, y * S) for x, y in pts]; c = tuple(int(v) for v in hexs(colour)) + (255,)
        if fill: md.polygon(q, fill=c); od.polygon(q, fill=top)
        else:
            md.line(q, fill=c, width=int(w * S), joint='curve'); od.line(q, fill=top, width=int(w * S) + 2, joint='curve'); r = w * S / 2
            for x, y in (q[0], q[-1]): md.ellipse((x - r, y - r, x + r, y + r), fill=c)
        if sk: fd.line(q + ([q[0]] if fill else []), fill=120, width=3, joint='curve')
    hide = np.array(over) < sh; marks = np.array(marks); marks[hide] = 0; faint = np.array(faint); faint[hide & (np.array(over) > 0)] = 0
    # the sketch: thin red earth lines
    k = np.clip(1 - (far - 1.1 * S - wob * .35) / 1.6, 0, 1) * (.62 + .1 * wob.clip(-2, 2)); k = np.maximum(k, np.array(faint) / 255 * .6)[..., None]
    sketch = wall * (1 - k) + hexs('#8c4a32') * k
    # the painting: pots, brush strokes that turn from patch to patch, darker towards the outline
    col = np.array([hexs(c[1]) for c in p.pots])[np.array([q for q, _ in p.shapes])[sh - 1]]
    fields = [noise(sh.shape, 42, 2.2, 11), noise(sh.shape, 2.2, 42, 12), None, None]; a, b = np.mgrid[0:H * S, 0:W * S]
    base = noise((H * S * 2, W * S * 2), 42, 2.2, 13)
    fields[2] = base[((a + b) // 1) % (H * S * 2), ((b - a) // 1) % (W * S * 2)]; fields[3] = base[(a - b) % (H * S * 2), (a + b) % (W * S * 2)]
    turn = (sh * 7 // 3) % 4; stroke = np.choose(turn, fields)
    col = col * .9 + hexs('#ead3ad') * .05; shade = .97 + .045 * stroke + .035 * noise(sh.shape, 26, 26, 14) - .2 * np.exp(-far / (11 * S)) + .05 * np.clip(far / (40 * S), 0, 1)
    art = col * shade[..., None]; art = art * (1 + grain[..., None] * 1.6); ma = np.array(marks).astype(np.float32); al = ma[..., 3:] / 255 * np.clip(.93 + .06 * stroke, .7, 1)[..., None]; art = art * (1 - al) + ma[..., :3] * (1 + .05 * stroke[..., None]) * al
    k = np.clip(1 - (far - (1.9 + .35 * wob.clip(-2, 2)) * S) / 2, 0, 1)[..., None] * .9; art = art * (1 - k) + hexs('#35190f') * k
    worn = np.clip((noise(sh.shape, 3, 3, 21) + .7 * noise(sh.shape, 40, 40, 22) - 2.9) * 1.2, 0, 1)[..., None] * .45; art = art * (1 - worn) + wall * worn   # old plaster showing through
    small = lambda x, size: Image.fromarray(x.clip(0, 255).astype(np.uint8)).resize(size, Image.LANCZOS)
    m = ids[S // 2::S, S // 2::S].astype(np.uint8); os.makedirs(OUT, exist_ok=True)
    def put(name, im, **kw):
        f = io.BytesIO(); im.save(f, **kw); open(os.path.join(OUT, name + '.bytes'), 'wb').write(f.getvalue())
    rgb = lambda x: Image.fromarray(np.dstack([x, x, x])); jpg = dict(format='JPEG', quality=90)
    put(p.id + '_map', rgb(m), format='PNG', optimize=True); put(p.id + '_line', small(sketch, (W, H)), **jpg); put(p.id + '_art', small(art, (W, H)), **jpg)
    put(p.id + '_small_map', rgb(m[2::4, 2::4]), format='PNG', optimize=True); put(p.id + '_small', small(sketch, (320, 200)), **jpg); put(p.id + '_small_art', small(art, (320, 200)), **jpg)
    txt = ['pot %s %s' % (c[0].replace(' ', '_'), c[1]) for c in p.pots]; least = 99
    for i in range(n):
        q = np.pad(m == i + 1, 1); dist = nd.distance_transform_edt(q); ys, xs = np.nonzero(dist >= .86 * dist.max()); cy, cx = (v.mean() for v in np.nonzero(q)); j = ((ys - cy) ** 2 + (xs - cx) ** 2).argmin(); y, x = ys[j], xs[j]; txt.append('patch %d %d %d %d' % (pots[i] + 1, x - 1, y - 1, round(dist.max()))); least = min(least, dist.max())
    open(os.path.join(OUT, p.id + '.txt'), 'w').write('\n'.join(txt) + '\n'); print(p.id, n, 'patches,', len(p.pots), 'pots, the narrowest', round(float(least), 1)); unused = [c[0] for i, c in enumerate(p.pots) if i not in pots]; assert not unused, unused
    return small(art, (W, H)), small(sketch, (W, H))

# ---------- the six ----------

def marigold():
    p = Picture('marigold', [RED, YELLOW, ORANGE, GREEN, BLUE, BROWN]); x, y = 640, 320
    p.add(BLUE, box(0, 0, W, H)); p.add(BROWN, spline([(-60, 700), (200, 640), (440, 668), (640, 640), (860, 668), (1100, 636), (1340, 700), (1340, 900), (-60, 900)]))
    p.add(GREEN, line(curve([(640, 360), (628, 520), (652, 700)]), 34, 44)); p.add(GREEN, spline([(636, 640), (560, 560), (430, 540), (290, 480), (330, 590), (440, 660), (560, 680)])); p.add(GREEN, spline([(648, 620), (720, 520), (850, 500), (985, 440), (950, 560), (850, 630), (730, 660)]))
    for a in range(8): p.add(YELLOW, petal(x, y, a * 45 + 22.5, 60, 268, 190))
    for a in range(6): p.add(ORANGE, petal(x, y, a * 60, 30, 170, 150))
    p.add(RED, circle(x, y, 62)); p.frame(RED, 40)
    for a in range(8): p.mark('#d98a1c', curve([(x + r * sin(np.radians(a * 45 + 22.5)), y - r * cos(np.radians(a * 45 + 22.5))) for r in (178, 214, 244)]), 5)
    for a in range(6): p.mark('#a8431a', curve([(x + r * sin(np.radians(a * 60)), y - r * cos(np.radians(a * 60))) for r in (78, 110, 142)]), 5)
    for r, n in ((18, 5), (40, 11)):
        for i in range(n): p.mark('#f2bd3a', circle(x + r * sin(2 * pi * i / n), y - r * cos(2 * pi * i / n), 5), fill=True)
    p.mark('#33521f', curve([(630, 655), (520, 612), (400, 560), (318, 500)]), 5); p.mark('#33521f', curve([(655, 634), (760, 574), (870, 530), (965, 462)]), 5)
    for fy in (20, H - 20): p.fret('#f2bd3a', fy, 60, 1230, 78)
    # hidden: a bee on the left leaf
    bx, by = 455, 604; p.mark('#3a2620', circle(bx, by, 12, 8), fill=True, sketch=False); p.mark('#f2bd3a', box(bx - 5, by - 7, bx - 1, by + 7), fill=True, sketch=False); p.mark('#f2bd3a', box(bx + 4, by - 6, bx + 8, by + 6), fill=True, sketch=False); p.mark('#f3e3bd', circle(bx - 3, by - 12, 7, 5), fill=True, sketch=False); p.mark('#f3e3bd', circle(bx + 6, by - 11, 6, 4), fill=True, sketch=False)
    return p

def dragonfly():
    p = Picture('dragonfly', [NIGHT, BLUE, JADE, CREAM, GREEN, BROWN, YELLOW]); 
    p.add(CREAM, box(0, 0, W, 430)); p.add(YELLOW, circle(1010, 190, 96))
    for i, y in enumerate((420, 510, 600, 690)): p.add([JADE, BLUE, JADE, NIGHT][i], [(-10, 820)] + curve([(-10, y)] + [(160 * j + 80, y + (14 if (j + i) % 2 else -14)) for j in range(8)] + [(1300, y)]) + [(1300, 820)])
    for x0, x1, top, w in ((120, 150, 130, 26), (215, 190, 210, 24), (1090, 1120, 250, 26), (1180, 1160, 150, 26)):
        p.add(GREEN, line(curve([(x0, 820), ((x0 + x1) / 2 + 12, 500), (x1, top)]), w + 8, w - 2)); p.add(BROWN, spline([(x1 - 24, top - 20), (x1, top - 46), (x1 + 24, top - 20), (x1 + 24, top + 74), (x1, top + 96), (x1 - 24, top + 74)]))
    p.add(GREEN, circle(900, 690, 130, 40)); p.add(CREAM, petal(900, 690, -46, 0, 100, 62)); p.add(CREAM, petal(900, 690, 46, 0, 100, 62)); p.add(YELLOW, petal(900, 690, 0, 0, 118, 66))
    c = np.array([610., 300.]); ang = 28
    def q(a, r0, r1, w): return petal(c[0], c[1], a + ang, r0, r1, w, .7)
    for a, r, w in ((-78, 400, 124), (78, 400, 124), (-112, 352, 128), (112, 352, 128)):
        p.add(BLUE if abs(a) < 90 else JADE, q(a, 18, r, w)); t = np.radians(a + ang); u = np.array([sin(t), -cos(t)]); v = np.array([cos(t), sin(t)]); mid = c + u * (r * .42)
        p.add(CREAM, petal(mid[0], mid[1], a + ang, 0, r * .47, w * .56)); 
        for s in (-.3, 0, .3): p.mark('#245683', curve([tuple(c + u * 60), tuple(c + u * r * .5 + v * w * s * .75), tuple(c + u * r * .9 + v * w * s * .5)]), 2.5)
    t = np.radians(ang + 180); u = np.array([sin(t), -cos(t)]); v = np.array([cos(t), sin(t)])
    for i in range(6):
        a, b = c + u * (64 + i * 52), c + u * (64 + i * 52 + 54); w0, w1 = 27 - i * 1.2, 26 - i * 1.3; p.add(NIGHT if i % 2 else BLUE, [tuple(a + v * w0), tuple(a - v * w0), tuple(b - v * w1), tuple(b + v * w1)])
    p.add(NIGHT, circle(*(c + u * 20), 52, 56)); h = c - u * 52; p.add(BLUE, circle(*h, 40)); p.add(YELLOW, circle(*(h - u * 10 + v * 32), 25)); p.add(YELLOW, circle(*(h - u * 10 - v * 32), 25))
    for s in (1, -1): p.mark('#3a2620', circle(*(h - u * 13 + v * s * 35), 8), fill=True)
    for i, y in enumerate((466, 556, 646)):
        for x in range(260 + 70 * i, 1060, 210): p.mark('#f3e3bd', curve([(x, y), (x + 30, y - 7), (x + 62, y)]), 4)
    p.mark('#33521f', [(900, 690), (1000, 672)], 4); p.mark('#33521f', [(900, 690), (985, 712)], 4); p.mark('#33521f', [(900, 690), (806, 706)], 4)
    # hidden: two frog's eyes in the water
    for x in (420, 444): p.mark('#54803a', circle(x, 733, 11), fill=True, sketch=False); p.mark('#f2bd3a', circle(x, 731, 7), fill=True, sketch=False); p.mark('#3a2620', circle(x, 731, 3), fill=True, sketch=False)
    return p

def turkey():
    p = Picture('turkey', [RED, BROWN, ORANGE, JADE, BLUE, YELLOW, DARK, CREAM]); x, y = 600, 470
    p.add(CREAM, box(0, 0, W, H)); p.add(ORANGE, [(-10, 810), (-10, 640)] + curve([(-10, 640), (300, 620), (640, 640), (1000, 616), (1290, 640)]) + [(1290, 810)]); p.add(YELLOW, circle(1090, 170, 84))
    for i in range(9):
        a = -96 + i * 24 - 8; p.add(BROWN if i % 2 else RED, petal(x, y, a, 60, 400, 150, .8)); t = np.radians(a); e = (x + 322 * sin(t), y - 322 * cos(t)); p.add(JADE, circle(*e, 46)); p.add(YELLOW, circle(*e, 20)); p.mark('#3a2620', [(x + 120 * sin(t), y - 120 * cos(t)), (x + 250 * sin(t), y - 250 * cos(t))], 4)
    for lx, s in ((560, -1), (680, 1)): p.add(YELLOW, line([(lx, 600), (lx + s * 4, 742)], 24)); p.add(YELLOW, [(lx + s * 4 - 46, 764), (lx + s * 4 - 8, 724), (lx + s * 4 + 8, 724), (lx + s * 4 + 64, 764)])
    p.add(DARK, spline([(470, 400), (540, 330), (650, 320), (760, 370), (790, 480), (730, 600), (610, 640), (500, 600), (446, 500)]))
    for i in range(4): p.add([JADE, RED, JADE, BROWN][i], spline([(520 + i * 12, 430 + i * 42), (610 + i * 6, 410 + i * 42), (690 - i * 4, 440 + i * 40), (640 - i * 8, 474 + i * 40), (550 + i * 4, 476 + i * 42)]))
    p.add(BLUE, spline([(688, 430), (716, 330), (744, 240), (768, 170), (836, 176), (844, 260), (836, 350), (806, 440), (748, 484)])); p.add(BLUE, circle(806, 168, 62, 56)); p.add(ORANGE, [(856, 150), (938, 176), (858, 196)]); p.add(RED, spline([(850, 190), (872, 220), (868, 290), (840, 320), (822, 280), (830, 220)])); p.add(RED, spline([(838, 128), (880, 92), (905, 110), (880, 138), (852, 148)]))
    p.mark('#f3e3bd', circle(816, 158, 15), fill=True); p.mark('#3a2620', circle(820, 158, 8), fill=True); p.mark('#3a2620', curve([(790, 136), (815, 133), (838, 142)]), 6)   # one proud eyebrow
    for i in range(5): p.mark('#f2bd3a', curve([(715 + 9 * (i % 2), 560 - i * 22), (735 + 9 * (i % 2), 568 - i * 22), (752, 556 - i * 22)]), 4)
    for gx in (150, 330, 900, 1120): p.mark('#b4381f', curve([(gx, 700), (gx + 40, 690), (gx + 90, 704)]), 5)
    p.frame(JADE, 36, RED); 
    for fy in (18, H - 18): p.fret('#f3e3bd', fy, 78, 1200, 72)
    # hidden: a chick behind his foot
    cx, cy = 776, 738; p.mark('#f2bd3a', circle(cx, cy, 17, 15), fill=True, sketch=False); p.mark('#f2bd3a', circle(cx + 11, cy - 15, 10), fill=True, sketch=False); p.mark('#3a2620', circle(cx + 14, cy - 17, 2.5), fill=True, sketch=False); p.mark('#b4381f', [(cx + 20, cy - 16), (cx + 29, cy - 13), (cx + 20, cy - 11)], fill=True, sketch=False); p.mark('#8f5a33', curve([(cx - 9, cy - 1), (cx - 1, cy + 4), (cx + 6, cy - 2)]), 3, sketch=False)
    return p

def ring():
    p = Picture('ring', [STONE, BROWN, RED, BLUE, CREAM, YELLOW, NIGHT, GREEN]); rows = [(70, 210), (210, 350), (350, 490), (490, 620)]
    p.add(BLUE, box(0, 0, W, 90)); tone = [CREAM, STONE]
    for r, (a, b) in enumerate(rows):
        xs = [0] + list(range(190 if r % 2 else 300, 1280, 250)) + [W]
        for i in range(len(xs) - 1): p.add(tone[(i + r) % 2], box(xs[i], a, xs[i + 1], b))
    p.add(RED, box(0, 60, W, 104)); p.add(GREEN, [(0, 620), (W, 620), (W, H), (0, H)]); p.add(BROWN, [(0, 600), (W, 600), (W, 668), (0, 668)])
    # its perfect round shadow, and the ring on its tenon
    sx, sy = 850, 388; p.add(NIGHT, circle(sx, sy, 176)); p.add(CREAM, circle(sx, sy, 76)); p.add(NIGHT, box(sx - 24, sy + 160, sx + 24, sy + 212)) if False else None
    x, y = 470, 330
    for i in range(10): p.add([STONE, RED][i % 2], wedge(x, y, 86, 206, i * 36 - 18, i * 36 + 18))
    p.add(YELLOW, wedge(x, y, 84, 112, 0, 180)); p.add(YELLOW, wedge(x, y, 84, 112, 180, 360)); p.add(BLUE, circle(x, y, 84))
    for i in range(10):
        a = np.radians(i * 36); cx, cy = x + 160 * sin(a), y - 160 * cos(a); p.mark('#3a2620' if i % 2 == 0 else '#f2bd3a', circle(cx, cy, 15), 5); p.mark('#3a2620' if i % 2 == 0 else '#f2bd3a', circle(cx, cy, 5), fill=True)
    p.fret('#f2bd3a', 82, 20, 1270, 78, 20); p.fret('#f3e3bd', 634, 20, 1270, 78, 26, 6, -1)
    p.add(YELLOW, circle(1120, 690, 62)); p.mark('#b4381f', curve([(1066, 668), (1110, 690), (1170, 672)]), 6); p.mark('#b4381f', curve([(1080, 730), (1118, 708), (1160, 734)]), 6)
    for bx, h in ((130, 74), (262, 92), (394, 66)):   # three who watch, from behind
        for a, c in ((-44, RED), (44, RED), (-15, GREEN), (15, GREEN)): p.add(c, petal(bx, 690, a, 20, 50 + h, 36, .6))
        p.add(RED if bx == 262 else BLUE, spline([(bx - 56, 800), (bx - 46, 742), (bx, 718), (bx + 46, 742), (bx + 56, 800), (bx, 850)])); p.add(BROWN, circle(bx, 694, 36)); p.mark('#f2bd3a', line(curve([(bx - 35, 690), (bx, 699), (bx + 35, 690)]), 13), fill=True)
    for gx in (560, 700, 850, 980): p.mark('#33521f', curve([(gx, 740), (gx + 30, 730), (gx + 70, 744)]), 5)
    # hidden: a small gecko on the wall
    gx, gy = 1158, 250; p.mark('#f2bd3a', line(curve([(gx, gy), (gx + 4, gy + 22), (gx - 8, gy + 44), (gx + 6, gy + 60)]), 13, 3), fill=True, sketch=False); p.mark('#f2bd3a', circle(gx, gy - 7, 9, 11), fill=True, sketch=False)
    for a, b in (((gx, gy + 6), (gx + 17, gy - 3)), ((gx, gy + 6), (gx - 16, gy + 1)), ((gx + 2, gy + 26), (gx + 18, gy + 32)), ((gx, gy + 26), (gx - 15, gy + 34))): p.mark('#f2bd3a', [a, b], 4, sketch=False)
    for s in (-5, 5): p.mark('#3a2620', circle(gx + s, gy - 10, 2), fill=True, sketch=False)
    return p
JADEISH = GREEN

def gate():
    p = Picture('gate', [RED, CREAM, BLUE, JADE, YELLOW, ORANGE, BROWN, NIGHT, STONE])
    p.add(BLUE, box(0, 0, W, 330)); p.add(CREAM, box(0, 330, W, 650)); p.add(STONE, box(0, 620, W, H)); p.add(YELLOW, circle(640, 128, 78))
    for x0, s in ((60, 1), (1220, -1)):   # the hills
        p.add(JADE, spline([(x0 - s * 120, 350), (x0 + s * 40, 210), (x0 + s * 150, 250), (x0 + s * 300, 360), (x0 + s * 120, 420)]))
    for s in (-1, 1):   # the towers
        f = lambda a: 640 + s * a; bx = lambda a, y0, b, y1: box(min(f(a), f(b)), y0, max(f(a), f(b)), y1)
        p.add(RED, bx(180, 250, 420, 640)); p.add(CREAM, bx(160, 214, 440, 262)); p.add(JADE, bx(200, 170, 400, 216)); p.add(YELLOW, bx(240, 130, 360, 172)); p.add(NIGHT, bx(180, 590, 420, 640))
        p.add(YELLOW, circle(f(300), 356, 62)); p.add(ORANGE, circle(f(300), 356, 32)); p.add(CREAM, bx(214, 446, 386, 572)); p.add(JADE, petal(f(300), 572, 0, 0, 112, 60)); p.add(ORANGE, petal(f(300), 572, -50, 0, 92, 44)); p.add(ORANGE, petal(f(300), 572, 50, 0, 92, 44))
        for i in range(4): p.add([RED, YELLOW][i % 2], [(f(450 + i * 42), 430), (f(492 + i * 42), 430), (f(500 + i * 46), 500), (f(454 + i * 46), 500)])   # an awning
        p.add(BROWN, bx(470, 500, 494, 690)); p.add(BROWN, bx(596, 500, 622, 690)) ; p.add(BROWN, spline([(f(500), 640), (f(590), 640), (f(578), 706), (f(512), 706)]))
        for i, c in enumerate((ORANGE, RED, YELLOW)): p.add(c, circle(f(517 + i * 29), 626, 20))
    p.add(YELLOW, box(430, 262, 850, 300)); p.add(NIGHT, box(440, 300, 840, 372)); p.add(STONE, box(452, 372, 828, 400))
    for i in range(5): p.add([RED, JADE][i % 2], box(456 + i * 74, 310, 456 + i * 74 + 72, 362))
    p.add(ORANGE, [(460, 400), (820, 400), (820, 640), (460, 640)]); p.add(BLUE, [(500, 400), (780, 400), (780, 520), (500, 520)]); p.add(JADE, spline([(480, 520), (560, 470), (640, 500), (730, 462), (800, 520), (800, 560), (480, 560)])); p.add(BROWN, box(540, 556, 740, 640))
    for i in range(3): p.add([CREAM, STONE, CREAM][i], [(430 - i * 50, 640 + i * 52), (850 + i * 50, 640 + i * 52), (880 + i * 50, 692 + i * 52), (400 - i * 50, 692 + i * 52)])
    for i in range(5): p.mark('#f2bd3a', circle(492 + i * 74, 336, 13), 5); p.mark('#f2bd3a', circle(492 + i * 74, 336, 4), fill=True)
    for s in (-1, 1):
        for i in range(8): a = 2 * pi * i / 8; p.mark('#b4381f', [(640 + s * 300 + 40 * sin(a), 356 - 40 * cos(a)), (640 + s * 300 + 54 * sin(a), 356 - 54 * cos(a))], 6)
        p.fret('#b4381f', 238, 640 + s * 300 - 130, 640 + s * 300 + 130, 52, 20)
    for i in range(3): p.fret('#8f5a33', 668 + i * 52, 440 - i * 50, 850 + i * 50, 70, 20, 4)
    p.mark('#245683', curve([(250, 90), (268, 78), (284, 92), (300, 78), (318, 88)]), 5); p.mark('#245683', curve([(930, 70), (948, 58), (964, 72), (980, 58), (998, 68)]), 5)
    # hidden: an old painter with his brush, on the lintel's ledge
    x, y = 770, 640; p.mark('#3a2620', [(x - 9, y - 2), (x - 7, y - 26), (x + 7, y - 26), (x + 9, y - 2)], fill=True, sketch=False); p.mark('#f3e3bd', circle(x, y - 33, 8), fill=True, sketch=False); p.mark('#f3e3bd', [(x + 5, y - 20), (x + 17, y - 30)], 4, sketch=False); p.mark('#8f5a33', [(x + 14, y - 27), (x + 24, y - 40)], 3, sketch=False); p.mark('#f2bd3a', circle(x + 25, y - 42, 4), fill=True, sketch=False)
    return p

def sunrise():
    Y = [('Yellow %d' % (i + 1), c) for i, c in enumerate(('#fff3c4', '#fde79a', '#fbd968', '#f7c93c', '#f2b726', '#e9a21e', '#f0a848', '#dd8d1c', '#c98a2e', '#e8c77c', '#b87418'))]
    p = Picture('sunrise', Y + [RED, NIGHT, JADE]); x, y = 640, 430
    p.add(Y[6], box(0, 0, W, H))
    for i in range(16):   # the sky, ray by ray
        a = -96 + i * 12; p.add([Y[9], Y[6], RED, Y[7]][i % 4], wedge(x, y, 200, 900, a, a + 12))
    for i in range(12): p.add([Y[4], Y[8]][i % 2], petal(x, y, -99 + i * 18, 150, 330, 74, .5))
    p.add(Y[5], circle(x, y, 212)); p.add(Y[3], circle(x, y, 172)); p.add(Y[2], circle(x, y, 132)); p.add(Y[1], circle(x, y, 92)); p.add(Y[0], circle(x, y, 50))
    for s in (-1, 1):   # the temples on either shore
        f = lambda a: x + s * a
        for bx, top, n, w in ((500, 300, 4, 230), (330, 410, 2, 130)):
            for i in range(n): hh = (470 - top) / n; w1 = w * (1 - i * .2); cx = f(bx); p.add([Y[10], Y[8]][i % 2], box(cx - w1 / 2, 470 - (i + 1) * hh, cx + w1 / 2, 470 - i * hh + 2))
        p.add(JADE, spline([(f(700), 430), (f(600), 440), (f(520), 470), (f(400), 462), (f(290), 486), (f(330), 512), (f(700), 520)]))
    p.add(NIGHT, [(0, 490), (W, 490), (W, H), (0, H)])
    for s in (-1, 1): p.add(JADE, box(min(x + s * 300, x + s * 700), 480, max(x + s * 300, x + s * 700), 506)) if False else None
    for i in range(6): w = 250 - i * 14 + (30 if i % 2 else 0); y0 = 492 + i * 42; p.add([Y[0], Y[3], Y[1], Y[5], Y[2], Y[7]][i], spline([(x - w, y0 + 20), (x - w * .6, y0 + 2), (x, y0 + 4), (x + w * .6, y0 + 2), (x + w, y0 + 20), (x + w * .6, y0 + 40), (x, y0 + 38), (x - w * .6, y0 + 40)]))
    for s in (-1, 1):
        for i, (bx, yy) in enumerate(((430, 560), (500, 640), (400, 700))): p.add(Y[9 if i % 2 else 6], spline([(x + s * bx - 74, yy), (x + s * bx, yy - 17), (x + s * bx + 74, yy), (x + s * bx, yy + 17)]))
        for bx, top in ((575, 470), (615, 540)): p.add(JADE, line(curve([(x + s * bx, 820), (x + s * (bx - 8), 660), (x + s * (bx - 24), top)]), 32, 24))
        fx, fy = x + s * 470, 760
        for a in range(5): p.add(Y[4], petal(fx, fy, -90 + a * 45, 14, 92, 66))
        p.add(RED, circle(fx, fy, 27))
    for i in range(24): a = 2 * pi * i / 24; p.mark('#b4381f', [(x + 184 * sin(a), y - 184 * cos(a)), (x + 200 * sin(a), y - 200 * cos(a))], 5) if cos(a) > -.25 else None
    for r, c in ((152, '#dd8d1c'), (112, '#f0a848')):
        for i in range(36): a = 2 * pi * i / 36; p.mark(c, circle(x + r * sin(a), y - r * cos(a), 5), fill=True) if y - r * cos(a) < 484 else None
    for s in (-1, 1):
        for bx, top, w in ((500, 300, 46), (330, 410, 30)): p.mark('#3a2620', box(x + s * bx - w / 4, 470 - 30, x + s * bx + w / 4, 470), fill=True)
    # hidden: you, with a golden thread, by the reeds on the right
    a, b = 1150, 640; p.mark('#b4381f', [(a - 9, b), (a - 6, b - 24), (a + 6, b - 24), (a + 9, b)], fill=True, sketch=False); p.mark('#f3e3bd', circle(a, b - 31, 7), fill=True, sketch=False); p.mark('#3a2620', curve([(a - 7, b - 33), (a, b - 40), (a + 7, b - 33)]), 4, sketch=False); p.mark('#fbd968', curve([(a - 5, b - 18), (a - 20, b - 26), (a - 30, b - 10), (a - 44, b - 20), (a - 56, b - 6)]), 3, sketch=False)
    return p

if __name__ == '__main__':
    prev = os.environ.get('PREVIEW')
    for f in (marigold, dragonfly, turkey, ring, gate, sunrise):
        if len(sys.argv) > 1 and f.__name__ not in sys.argv[1:]: continue
        art, sk = save(f())
        if prev: sheet = Image.new('RGB', (W, H // 2)); sheet.paste(art.resize((W // 2, H // 2)), (0, 0)); sheet.paste(sk.resize((W // 2, H // 2)), (W // 2, 0)); sheet.save(os.path.join(prev, f.__name__ + '.png'))
