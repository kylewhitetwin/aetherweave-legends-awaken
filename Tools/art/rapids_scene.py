"""Draws a moment of Fast Water with the game's own numbers (UI/RiverGraphic.cs, Screens/RapidsScreen.cs), and its stand-in poster
into Resources/EventGame/rapids_poster.png and the three level cards, rapids_level1-3.png. Used for the poster and for mock-ups.   python3 Tools/art/rapids_scene.py"""
import math, os
import cairocffi as c
from PIL import Image
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Aetherweave', 'Resources', 'EventGame')
HOR, BOW, FOC, HALF, FAR = 690., 170., 7.5, 640., 115.
LIGHTS = [
    [(.38,.66,.86),(.86,.93,.88),(.10,.42,.50),(.50,.75,.76),(.28,.47,.20),(.50,.64,.44)], [(.52,.50,.72),(1,.78,.48),(.14,.36,.46),(.86,.66,.48),(.32,.38,.16),(.72,.56,.36)],
    [(.30,.16,.44),(.92,.42,.48),(.16,.20,.46),(.72,.36,.56),(.22,.24,.26),(.52,.30,.44)], [(.05,.05,.20),(.26,.36,.66),(.05,.12,.34),(.42,.56,.84),(.08,.13,.22),(.24,.32,.56)]]
KIND = {'bigrock': (.19, 1.1, 1), 'log': (.27, 1.06, 1/3), 'whirl': (.1, 2.6, .5), 'caiman': (.17, 1.25, 1), 'king': (.24, 1.25, 1), 'stone': (.1, 1.3, 1), 'moon': (.55, 1.06, 1), 'rock': (.12, 1.3, .83)}
mix = lambda a, b, k: tuple(p + (q - p) * k for p, q in zip(a, b))
clamp = lambda v: max(0., min(1., v))
def hsh(n): v = math.sin(n * 12.9898) * 43758.547; return v - math.floor(v)
def scale(z): return FOC / max(.8, z + FOC)


def draw(W, H, part, things, dist=60., x=0., curve=.3, lean=0., thump=False, tip=0., look=0.):
    L = LIGHTS[part]; su = c.ImageSurface(c.FORMAT_ARGB32, W, H); g = c.Context(su)
    sky = c.LinearGradient(0, 0, 0, H); sky.add_color_stop_rgb(0, *L[0]); sky.add_color_stop_rgb(1, *L[1]); g.set_source(sky); g.paint()
    def at(px, z):
        s = scale(z); hi = HOR + tip * 190; return (W / 2 - look + px * HALF * s + curve * 620 * (1 - s) ** 2, H - (hi - (hi - BOW) * s))
    def quad(a, b, d, e, col, al=1., col2=None, al2=None):
        g.move_to(*a); g.line_to(*b); g.line_to(*d); g.line_to(*e); g.close_path()
        if col2 is None: g.set_source_rgba(*col, al)
        else:
            q = c.LinearGradient(0, a[1], 0, d[1]); q.add_color_stop_rgba(0, *col, al); q.add_color_stop_rgba(1, *col2, al2); g.set_source(q)
        g.fill()
    z0 = -5.4; g.set_antialias(c.ANTIALIAS_NONE)
    for i in range(34):
        k = (i + 1) / 34; z1 = -5.4 + (FAR + 5.4) * (k * k * .92 + k * .08); f, h = math.sqrt(clamp(z0 / FAR)), math.sqrt(clamp(z1 / FAR))
        quad(at(-9, z0), at(9, z0), at(9, z1), at(-9, z1), mix(L[4], L[5], f), 1, mix(L[4], L[5], h), 1)
        quad(at(-1, z0), at(1, z0), at(1, z1), at(-1, z1), mix(L[2], L[3], f), 1, mix(L[2], L[3], h), 1); z0 = z1
    g.set_antialias(c.ANTIALIAS_DEFAULT); st = 5.5; z = -(dist % st) + st * 19
    while z > -5:
        n = round((z + dist) / st); fd = clamp(1 - z / 100) * clamp((z + 5) / 3); F = (.92, .98, 1)
        for s in (-1, 1):
            w = .05 + .05 * hsh(n * 1.7 + s); quad(at(s, z), at(s * (1 - w), z), at(s * (1 - w * .4), z + st * .9), at(s, z + st * .9), F, .75 * fd)
        for j in range(4):
            q = hsh(n * 3.1 + j * 7.7) * 1.8 - .9; ln = 1.2 + 2.6 * hsh(n + j * 2.3); hw = .012 + .02 * hsh(n * 2 + j); zz = z + st * hsh(n * 5 + j)
            quad(at(q - hw, zz), at(q + hw, zz), at(q + hw * .4, zz + ln), at(q - hw * .4, zz + ln), F, .42 * fd, F, 0)
        z -= st
    im = Image.frombuffer('RGBA', (W, H), bytes(su.get_data()), 'raw', 'BGRA', 0, 1).copy()
    art = lambda n: Image.open(os.path.join(OUT, 'rapids_%s.png' % n)).convert('RGBA')
    def put(a, cx, cy, w, h, px=.5, py=0., rot=0., tint=None, al=1.):
        k = min(w / a.width, h / a.height); a = a.resize((max(1, int(a.width * k)), max(1, int(a.height * k))), 1)
        if tint:
            r = a.split(); a = Image.merge('RGBA', [r[i].point(lambda v, i=i: int(v * tint[i])) for i in range(3)] + [r[3]])
        if al < 1: a.putalpha(a.getchannel('A').point(lambda v: int(v * al)))
        X, Y = cx - a.width / 2, cy - h * (1 - py) + (h - a.height) / 2
        if rot: o = a.size; a = a.rotate(rot, 2, True); X -= (a.width - o[0]) / 2; Y -= (a.height - o[1]) / 2
        t = Image.new('RGBA', im.size); t.paste(a, (int(X), int(Y))); im.alpha_composite(t)
    tr = []
    for i in range(22):
        sd = -1 if i % 2 == 0 else 1; z = (i // 2 * 10 + (5 if sd > 0 else 0) - dist) % 110 - 5; tr.append((z, i, sd))
    for z, i, sd in sorted(tr, reverse=True):
        s = scale(z); k = s * (.9 + .35 * abs(math.sin(i * 1.3))); p = at(sd * (1.32 + .35 * abs(math.sin(i * 2.7))), z)
        t = mix(mix((1, 1, 1), tuple(min(1, v * 1.9) for v in L[4]), .35), L[5], clamp(z / 90)); al = clamp((z + 5) / 3) * clamp((105 - z) / 12)
        if al > .02: put(art('tree1' if i % 2 == 0 else 'tree2'), p[0], p[1], 460 * k, 690 * k, py=.02, tint=t, al=al)
    for kind, tx, z in sorted(things, key=lambda t: -t[2]):
        s = scale(z); p = at(tx, z); half, wk, hk = KIND.get(kind, (.08, 0, 1)); w = 110 if kind == 'fruit' else half * 2 * HALF * wk; h = w * hk; up = 0
        if kind == 'whirl': up = -h * .25
        if kind == 'fruit': up = 60 + max(0, z - 14) * 22
        put(art(kind), p[0], p[1] - up * s, w * s, h * s, py=.1)
    cx = at(x, 0)[0]; b = Image.new('RGBA', (900, 900)); keep = im; im = b
    put(art('canoe'), 450, 800, 520, 416, py=.08); put(art('ari_thump' if thump else 'ari'), 450, 800 + 416 * .08 + 26, 270, 338)
    im = keep; b = b.rotate(lean, 2, center=(450, 800)); im.alpha_composite(b.crop((max(0, int(450 - cx)), 0, 900, 900)), (max(0, int(cx - 450)), H - 40 - 800)) if H - 840 >= 0 else None
    return im, (cx, H - 40 - 372)


if __name__ == '__main__':
    im, _ = draw(1920, 1080, 1, [('caiman', -.62, 13), ('bigrock', .72, 24), ('bigrock', -.5, 46), ('log', .1, 62), ('fruit', .15, 20)], x=.12, curve=.45, lean=-7)
    im.convert('RGB').quantize(255).save(os.path.join(OUT, 'rapids_poster.png'))
    # the level cards: the scene at the top, plain water below (the card's words cover it)
    for n, part, things, kw in ((1, 0, [('rock', -.55, 12), ('log', .5, 30), ('rock', .1, 55)], dict(x=0, curve=.1, lean=0)),
                                (2, 1, [('bigrock', -.55, 12), ('king', .5, 17), ('bigrock', .7, 40)], dict(x=-.05, curve=.2, lean=5)),
                                (3, 3, [('moon', -.35, 16), ('stone', .62, 9), ('fruit', .3, 14), ('king', .5, 34)], dict(x=.12, curve=-.1, lean=-9, dist=88))):
        im, (cx, _) = draw(1920, 1080, part, things, thump=n == 3, **kw); l = int(max(0, min(920, 960 - 500 + (cx - 960) * .5)))
        o = Image.new('RGB', (600, 1100), tuple(int(v * 255) for v in LIGHTS[part][2])); o.paste(im.convert('RGB').crop((l, 250, l + 1000, 1080)).resize((600, 498), 1), (0, 0))
        o.save(os.path.join(OUT, 'rapids_level%d.png' % n))
