"""Draws the stand-in pictures of Fast Water (Ari's event) into Resources/EventGame, until Muse's replace them under the same names.
    pip install cairocffi; python3 Tools/art/rapids_standins.py"""
import cairocffi as c, math, os, random
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Aetherweave', 'Resources', 'EventGame')
INK = (.13, .08, .06)


class Pic:
    def __init__(s, name, w, h):
        s.name, s.w, s.h = name, w, h; s.s = c.ImageSurface(c.FORMAT_ARGB32, w, h); s.x = c.Context(s.s); s.x.set_line_join(c.LINE_JOIN_ROUND); s.x.set_line_cap(c.LINE_CAP_ROUND)
    def path(s, pts, close=True):
        """A smooth line through the points."""
        x = s.x; n = len(pts); x.new_path(); x.move_to(*pts[0])
        for i in range(n if close else n - 1):
            p0, p1, p2, p3 = (pts[(i + k) % n] if close else pts[max(0, min(n - 1, i + k))] for k in (-1, 0, 1, 2))
            x.curve_to(p1[0] + (p2[0] - p0[0]) / 6, p1[1] + (p2[1] - p0[1]) / 6, p2[0] - (p3[0] - p1[0]) / 6, p2[1] - (p3[1] - p1[1]) / 6, *p2)
        if close: x.close_path()
    def fill(s, top, bot, y0=0, y1=None, line=7):
        g = c.LinearGradient(0, y0, 0, y1 or s.h); g.add_color_stop_rgb(0, *top); g.add_color_stop_rgb(1, *bot); s.x.set_source(g)
        if line: s.x.fill_preserve(); s.x.set_source_rgb(*INK); s.x.set_line_width(line); s.x.stroke()
        else: s.x.fill()
    def oval(s, cx, cy, rx, ry, a=0):
        x = s.x; x.new_path(); x.save(); x.translate(cx, cy); x.rotate(a); x.scale(rx, ry); x.arc(0, 0, 1, 0, 2 * math.pi); x.restore()
    def flat(s, col, a=1): s.x.set_source_rgba(*col, a); s.x.fill()
    def line(s, pts, col, w, a=1): s.path(pts, False); s.x.set_source_rgba(*col, a); s.x.set_line_width(w); s.x.stroke()
    def foam(s, y, x0, x1, seed=1):
        r = random.Random(seed); n = int((x1 - x0) / 26)
        for i in range(n + 1): s.oval(x0 + (x1 - x0) * i / n, y + r.uniform(-7, 7), r.uniform(18, 30), r.uniform(10, 17)); s.flat((.93, .98, 1), .92)
    def save(s): s.s.write_to_png(os.path.join(OUT, s.name + '.png'))


def rock(name, w, h, pts, moss, seed):
    p = Pic(name, w, h); p.path(pts); p.fill((.62, .6, .58), (.3, .29, .33), 40, h - 30)
    p.x.save(); p.path(pts); p.x.clip()
    for a, b in moss: p.oval(a[0], a[1], *b); p.flat((.36, .56, .26), .9)
    p.path([(q[0] * .62 + w * .1, q[1] * .8 + 20) for q in pts]); p.flat((1, 1, 1), .13); p.x.restore()
    p.foam(h - 34, 40, w - 40, seed); p.save()


def main():
    os.makedirs(OUT, exist_ok=True)
    rock('rapids_rock', 384, 320, [(50, 280), (70, 150), (140, 70), (230, 50), (310, 130), (340, 280)], [((150, 70), (90, 28)), ((270, 110), (50, 20))], 1)
    rock('rapids_bigrock', 640, 640, [(50, 600), (70, 380), (150, 230), (190, 90), (330, 40), (450, 120), (500, 270), (580, 400), (600, 600)], [((330, 60), (150, 36)), ((150, 260), (70, 24)), ((520, 330), (80, 26))], 2)
    # a stone somebody threw, with its splash
    p = Pic('rapids_stone', 320, 320); p.oval(160, 170, 92, 82); p.fill((.7, .62, .56), (.38, .32, .34), 80, 260); p.oval(130, 140, 34, 22, -.5); p.flat((1, 1, 1), .25); p.foam(268, 40, 280, 3); p.save()
    # driftwood across the water
    p = Pic('rapids_log', 768, 256); body = [(40, 150), (60, 100), (300, 88), (700, 96), (735, 140), (700, 190), (300, 194), (60, 200)]
    p.path(body); p.fill((.58, .4, .26), (.32, .2, .13), 80, 200)
    for y in (122, 146, 170): p.line([(90, y), (300, y - 6), (660, y + 2)], INK, 4, .4)
    p.oval(62, 150, 26, 48); p.fill((.82, .64, .42), (.68, .48, .3), 100, 200, 6); p.oval(62, 150, 12, 24); p.x.set_source_rgba(*INK, .5); p.x.set_line_width(4); p.x.stroke()
    p.line([(480, 96), (520, 40), (560, 26)], (.4, .26, .16), 18); p.oval(575, 26, 26, 14, -.4); p.flat((.4, .62, .28)); p.foam(208, 50, 720, 4); p.save()
    # a whirlpool, lying flat
    p = Pic('rapids_whirl', 512, 256)
    for i in range(6):
        k = 1 - i / 6.5; p.x.save(); p.x.translate(256, 128); p.x.scale(240 * k, 112 * k); p.x.arc(0, 0, 1, i * .9, i * .9 + 5.2); p.x.restore(); p.x.set_source_rgba(.88, .97, 1, .35 + .1 * i); p.x.set_line_width(13 - i); p.x.stroke()
    p.oval(256, 134, 44, 20); p.flat((.03, .16, .26), .9); p.save()
    # the caiman's head and back, coming at you; the king has a crown
    for king in (False, True):
        p = Pic('rapids_king' if king else 'rapids_caiman', 512, 512); g1, g2 = ((.55, .7, .32), (.22, .36, .2)) if king else ((.48, .62, .36), (.2, .32, .2))
        for i in range(5): p.oval(256 + (i - 2) * 56, 250 - (30 if i % 2 else 44), 26, 34); p.fill(g1, g2, 190, 280, 6)
        p.path([(70, 460), (60, 330), (130, 250), (256, 236), (382, 250), (452, 330), (442, 460)]); p.fill(g1, g2, 230, 460)
        for sx in (-1, 1):
            p.oval(256 + sx * 96, 262, 44, 40); p.fill(g1, g2, 220, 300, 6); p.oval(256 + sx * 96, 262, 26, 26); p.fill((1, .92, .5), (.95, .7, .2), 236, 288, 4); p.oval(256 + sx * 90, 264, 8, 20); p.flat(INK)
        p.path([(120, 400), (150, 340), (256, 322), (362, 340), (392, 400), (330, 440), (182, 440)]); p.fill((.62, .76, .44), g2, 320, 440, 6)
        for sx in (-1, 1): p.oval(256 + sx * 34, 352, 11, 8); p.flat(INK)
        p.line([(130, 404), (256, 424), (382, 404)], INK, 7)
        for i in range(8): X = 152 + i * 30; p.path([(X - 9, 412), (X + 9, 412), (X, 436)]); p.fill((1, 1, .96), (.9, .9, .82), 400, 440, 3)
        if king:
            p.path([(166, 210), (150, 80), (208, 140), (256, 50), (304, 140), (362, 80), (346, 210), (256, 224)]); p.fill((1, .87, .4), (.8, .5, .12), 50, 220)
            for X, Y in ((150, 80), (256, 50), (362, 80)): p.oval(X, Y, 15, 15); p.fill((.4, .95, .85), (.1, .6, .6), Y - 15, Y + 15, 5)
        p.foam(470, 60, 452, 6); p.save()
    # fruit out of the sky
    p = Pic('rapids_fruit', 256, 256); p.oval(128, 142, 78, 86); p.fill((1, .72, .28), (.9, .3, .16), 60, 228); p.oval(100, 110, 18, 26, .5); p.flat((1, 1, 1), .5); p.line([(128, 60), (134, 30)], (.36, .24, .14), 10); p.path([(134, 44), (190, 14), (214, 40), (170, 62)]); p.fill((.55, .8, .32), (.25, .5, .2), 10, 60, 5); p.save()
    # the moon, sitting in the river
    p = Pic('rapids_moon', 1024, 1024); p.oval(512, 520, 470, 470); p.fill((1, .98, .86), (.86, .78, .6), 50, 990, 10)
    for X, Y, R in ((330, 330, 90), (650, 260, 60), (720, 560, 120), (380, 640, 70), (560, 430, 40), (250, 520, 44)): p.oval(X, Y, R, R * .9); p.flat((.72, .64, .5), .5)
    for sx in (-1, 1): p.path([(512 + sx * 150 - 44, 500), (512 + sx * 150, 480), (512 + sx * 150 + 44, 500)], False); p.x.set_source_rgb(*INK); p.x.set_line_width(12); p.x.stroke()
    p.line([(440, 600), (512, 630), (584, 600)], INK, 12); p.foam(960, 100, 924, 8); p.save()
    # trees and reeds of the banks
    for n, (a, b) in enumerate((((.42, .68, .3), (.12, .32, .2)), ((.55, .74, .32), (.16, .36, .2)))):
        p = Pic('rapids_tree%d' % (n + 1), 512, 768); p.path([(226, 760), (240, 420), (270, 420), (296, 760)]); p.fill((.46, .32, .2), (.26, .17, .12), 400, 760, 6); r = random.Random(n + 4)
        for X, Y, R in ((150, 330, 120), (360, 320, 126), (256, 210, 150), (200, 420, 90), (330, 430, 92), (256, 340, 120)):
            pts = [(X + math.cos(t) * R * r.uniform(.86, 1.06), Y + math.sin(t) * R * .84 * r.uniform(.86, 1.06)) for t in [k * math.pi / 6 for k in range(12)]]; p.path(pts); p.fill(a, b, Y - R, Y + R, 5)
        p.x.set_operator(c.OPERATOR_ATOP)   # the light on the leaves stays on the leaves
        for k in range(26): p.oval(r.uniform(90, 420), r.uniform(100, 440), 16, 8, r.uniform(-1, 1)); p.flat((.75, .9, .45), .35)
        p.save()
    # the canoe from behind, with Ari standing in the stern
    p = Pic('rapids_canoe', 640, 512); p.path([(300, 60), (340, 60), (430, 230), (520, 400), (470, 480), (320, 500), (170, 480), (120, 400), (210, 230)]); p.fill((.72, .48, .28), (.36, .21, .13), 60, 500, 9)
    p.path([(308, 96), (332, 96), (400, 240), (466, 396), (420, 436), (320, 446), (220, 436), (174, 396), (240, 240)]); p.fill((.34, .2, .13), (.22, .13, .09), 90, 440, 5)
    for y, w in ((180, 60), (250, 100), (325, 142)): p.path([(320 - w, y), (320 + w, y), (320 + w + 6, y + 20), (320 - w - 6, y + 20)]); p.fill((.8, .58, .36), (.56, .37, .22), y, y + 20, 5)
    for sx in (-1, 1): p.line([(320 + sx * 196, 392), (320 + sx * 150, 458)], (.98, .78, .3), 12); p.line([(320 + sx * 176, 350), (320 + sx * 120, 474)], (.16, .66, .62), 9)
    p.save()
    fur1, fur2 = (.42, .28, .21), (.2, .12, .1)
    for thump in (False, True):
        p = Pic('rapids_ari_thump' if thump else 'rapids_ari', 512, 640); oy = 46 if thump else 0
        p.path([(256, 420), (330, 520), (360, 620), (256, 640), (152, 620), (182, 520)]); p.fill(fur1, fur2, 420, 640)                                 # tail
        ox = 400; top, bot = (-10, 470) if not thump else (60, 560); p.line([(ox, top + 40), (ox, bot - 60)], INK, 30); p.line([(ox, top + 40), (ox, bot - 60)], (.62, .4, .22), 18)
        p.path([(ox - 40, bot - 80), (ox + 40, bot - 80), (ox + 46, bot + 20), (ox, bot + 70), (ox - 46, bot + 20)]); p.fill((.25, .7, .72), (.1, .36, .5), bot - 80, bot + 70); p.line([(ox - 26, bot), (ox, bot - 20), (ox + 26, bot)], (.98, .82, .4), 8)
        p.path([(120, 250), (170, 190), (256, 176), (342, 190), (392, 250), (380, 420), (330, 520), (256, 540), (182, 520), (132, 420)]); p.fill(fur1, fur2, 180, 540)           # back
        p.x.save(); p.path([(120, 250), (170, 190), (256, 176), (342, 190), (392, 250), (380, 420), (330, 520), (256, 540), (182, 520), (132, 420)]); p.x.clip()
        p.path([(120, 190), (230, 170), (400, 470), (330, 540)]); p.flat((.93, .72, .2)); p.path([(120, 210), (180, 180), (350, 520), (280, 550)]); p.flat((.22, .52, .26)); p.x.restore()
        p.path([(134, 430), (256, 456), (378, 430), (372, 470), (256, 496), (140, 470)]); p.fill((.8, .28, .18), (.5, .14, .12), 430, 496, 5)                                 # belt
        for sx, hy in ((-1, 380), (1, 300 + oy)): p.line([(256 + sx * 128, 250), (256 + sx * 160, (250 + hy) / 2 + 20), (256 + sx * 142, hy)], INK, 72); p.line([(256 + sx * 128, 250), (256 + sx * 160, (250 + hy) / 2 + 20), (256 + sx * 142, hy)], (.35, .22, .17), 58)
        for sx in (-1, 1): p.oval(256 + sx * 84, 78 + oy / 3, 24, 22); p.fill(fur1, fur2, 50, 110, 6)
        p.oval(256, 120 + oy / 3, 104, 88); p.fill((.46, .31, .23), (.26, .16, .12), 30, 210)                                                                            # head
        for sx in (-1, 1):
            for k, col in enumerate(((.86, .22, .16), (.96, .76, .2), (.25, .6, .28))): p.path([(256 + sx * 118, 250), (256 + sx * (160 + k * 16), 232 + k * 26), (256 + sx * (196 + k * 6), 244 + k * 34), (256 + sx * 140, 268)]); p.fill(col, tuple(v * .6 for v in col), 230, 320, 4)
        p.save()


if __name__ == '__main__': main()
