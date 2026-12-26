"""Placeholder story backgrounds for the new opening (Tonatitlan), drawn flat in the Sun Temple palette.

Writes Assets/Aetherweave/Art/Backgrounds/bg_<key>.png at 1920x1080 for:
  void     the moment between worlds
  sanctum  the Sun Temple's sanctum and the Sunwheel
  council  the open-sky council chamber
  steps    the view from the temple steps over the city
  market   the market plaza
  market_eve  the same plaza at evening, after the battle
  palace   the guest room in the palace at night

Run from the repo root: python3 Tools/art/story_backgrounds.py
Needs cairocffi (pip install cairocffi). Replace any of them with painted art later under the same file name.
"""
import math, os, random
import cairocffi as cairo

W, H = 1920, 1080
OUT = os.path.join("Assets", "Aetherweave", "Art", "Backgrounds")


def hexc(h, a=1.0):
    h = h.lstrip('#')
    return (int(h[0:2], 16) / 255, int(h[2:4], 16) / 255, int(h[4:6], 16) / 255, a)


SAND, SAND_D, SAND_L = hexc('c9a46c'), hexc('8f6a3e'), hexc('e6cc98')
OBS, OBS_L = hexc('1c1714'), hexc('2e2620')
JADE, JADE_D, JADE_L = hexc('2f8f6b'), hexc('1d5c45'), hexc('5cc49a')
GOLD, GOLD_L = hexc('e3b341'), hexc('ffd77a')
RED, RED_D = hexc('b8322a'), hexc('7a1f1a')
TURQ = hexc('3fd6c8')


def surface():
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H)
    return s, cairo.Context(s)


def vgrad(c, x0, y0, x1, y1, stops):
    g = cairo.LinearGradient(x0, y0, x1, y1)
    for o, col in stops: g.add_color_stop_rgba(o, *col)
    return g


def rect(c, x, y, w, h, col):
    c.rectangle(x, y, w, h)
    c.set_source_rgba(*col) if isinstance(col, tuple) else c.set_source(col)
    c.fill()


def poly(c, pts, col):
    c.move_to(*pts[0])
    for p in pts[1:]: c.line_to(*p)
    c.close_path()
    c.set_source_rgba(*col) if isinstance(col, tuple) else c.set_source(col)
    c.fill()


def glow(c, x, y, r, col, a=0.6):
    g = cairo.RadialGradient(x, y, 0, x, y, r)
    g.add_color_stop_rgba(0, col[0], col[1], col[2], a)
    g.add_color_stop_rgba(1, col[0], col[1], col[2], 0)
    c.set_source(g); c.arc(x, y, r, 0, math.tau); c.fill()


def fret_band(c, x, y, w, h, col, step=60):
    """A stepped-fret (xicalcoliuhqui-like) frieze band."""
    rect(c, x, y, w, h, col)
    dark = (col[0] * 0.6, col[1] * 0.6, col[2] * 0.6, 1)
    u = h / 5
    for i in range(int(w // step) + 1):
        ox = x + i * step
        c.set_source_rgba(*dark)
        c.set_line_width(u * 0.8)
        c.move_to(ox + u, y + h - u)
        c.line_to(ox + u, y + u); c.line_to(ox + step - u * 2, y + u)
        c.line_to(ox + step - u * 2, y + h - u * 2); c.line_to(ox + step * 0.45, y + h - u * 2)
        c.line_to(ox + step * 0.45, y + u * 2.6)
        c.stroke()


def sunwheel(c, cx, cy, r, glow_a=0.55, lit=True):
    if lit:
        glow(c, cx, cy, r * 2.2, GOLD_L, glow_a)
        glow(c, cx, cy, r * 1.4, TURQ, 0.25)
    rings = [(1.0, SAND_D), (0.86, SAND), (0.62, SAND_D), (0.48, SAND_L), (0.22, GOLD)]
    for f, col in rings:
        c.arc(cx, cy, r * f, 0, math.tau); c.set_source_rgba(*col); c.fill()
    c.set_line_width(4)
    # twenty day-sign cells on the outer ring
    for i in range(20):
        a = i * math.tau / 20
        c.set_source_rgba(*OBS_L)
        c.move_to(cx + math.cos(a) * r * 0.86, cy + math.sin(a) * r * 0.86)
        c.line_to(cx + math.cos(a) * r, cy + math.sin(a) * r); c.stroke()
        ma = a + math.pi / 20
        c.arc(cx + math.cos(ma) * r * 0.93, cy + math.sin(ma) * r * 0.93, r * 0.025, 0, math.tau)
        c.set_source_rgba(*(GOLD_L if lit else SAND_L)); c.fill()
    # sun rays on the middle ring
    for i in range(8):
        a = i * math.tau / 8 + math.pi / 8
        pts = [(cx + math.cos(a - 0.12) * r * 0.5, cy + math.sin(a - 0.12) * r * 0.5),
               (cx + math.cos(a) * r * 0.82, cy + math.sin(a) * r * 0.82),
               (cx + math.cos(a + 0.12) * r * 0.5, cy + math.sin(a + 0.12) * r * 0.5)]
        poly(c, pts, GOLD if lit else SAND_D)
    for f in (1.0, 0.86, 0.62, 0.48, 0.22):
        c.arc(cx, cy, r * f, 0, math.tau); c.set_source_rgba(*OBS_L); c.set_line_width(5); c.stroke()
    c.arc(cx, cy, r * 0.1, 0, math.tau); c.set_source_rgba(*(TURQ if lit else JADE_D)); c.fill()


def save(s, key):
    os.makedirs(OUT, exist_ok=True)
    s.write_to_png(os.path.join(OUT, "bg_" + key + ".png"))
    print("wrote bg_" + key + ".png")


def bg_void():
    s, c = surface()
    rect(c, 0, 0, W, H, vgrad(c, 0, 0, 0, H, [(0, hexc('0b0a12')), (1, hexc('1a1020'))]))
    rnd = random.Random(3)
    for _ in range(220):
        c.arc(rnd.uniform(0, W), rnd.uniform(0, H), rnd.uniform(0.6, 2.2), 0, math.tau)
        c.set_source_rgba(1, 0.9, 0.7, rnd.uniform(0.2, 0.8)); c.fill()
    cx, cy = W / 2, H * 0.46
    for i in range(24):
        a = i * math.tau / 24
        c.move_to(cx, cy)
        c.line_to(cx + math.cos(a - 0.03) * 1400, cy + math.sin(a - 0.03) * 1400)
        c.line_to(cx + math.cos(a + 0.03) * 1400, cy + math.sin(a + 0.03) * 1400)
        c.close_path(); c.set_source_rgba(1, 0.84, 0.48, 0.06); c.fill()
    glow(c, cx, cy, 700, GOLD_L, 0.35)
    for k, r in enumerate((420, 330, 240, 150)):
        c.arc(cx, cy, r, 0, math.tau); c.set_line_width(6 - k)
        c.set_source_rgba(1, 0.84, 0.48, 0.55 - k * 0.08); c.stroke()
    save(s, "void")


def bg_sanctum():
    s, c = surface()
    rect(c, 0, 0, W, H, vgrad(c, 0, 0, 0, H, [(0, hexc('15110e')), (1, hexc('2a2119'))]))
    # back wall in big stone blocks
    for row in range(9):
        for col in range(12):
            x = col * 170 - (85 if row % 2 else 0); y = row * 86
            rect(c, x + 3, y + 3, 164, 80, (0.20 + 0.02 * (col % 3), 0.16, 0.12, 1))
    # the mural band wrapping the room
    fret_band(c, 0, 150, W, 64, SAND_D)
    rect(c, 0, 214, W, 150, hexc('3a2d22'))
    rnd = random.Random(7)
    for i in range(16):  # carved figures, warriors walking toward the wheel
        x = 60 + i * 120
        if 760 < x < 1160: continue
        poly(c, [(x, 350), (x + 26, 250), (x + 52, 350)], hexc('5a4532'))
        c.arc(x + 26, 238, 16, 0, math.tau); c.set_source_rgba(*hexc('5a4532')); c.fill()
    # the chiselled-away last panel
    rect(c, 1690, 222, 200, 136, hexc('241c16'))
    for _ in range(40):
        c.arc(1690 + rnd.uniform(0, 200), 222 + rnd.uniform(0, 136), rnd.uniform(2, 7), 0, math.tau)
        c.set_source_rgba(0.36, 0.28, 0.2, 1); c.fill()
    fret_band(c, 0, 364, W, 40, SAND_D, 44)
    # floor
    rect(c, 0, 760, W, 320, vgrad(c, 0, 760, 0, H, [(0, hexc('4a3a2a')), (1, hexc('1e1812'))]))
    for i in range(-10, 30):
        c.move_to(W / 2 + i * 40, 760); c.line_to(W / 2 + i * 160, H)
        c.set_source_rgba(0, 0, 0, 0.18); c.set_line_width(3); c.stroke()
    # dais and the Sunwheel
    poly(c, [(560, 770), (1360, 770), (1300, 720), (620, 720)], SAND_D)
    poly(c, [(620, 720), (1300, 720), (1250, 680), (670, 680)], SAND)
    sunwheel(c, W / 2, 430, 250)
    # braziers
    for x in (260, 1660):
        poly(c, [(x - 50, 700), (x + 50, 700), (x + 30, 760), (x - 30, 760)], OBS_L)
        glow(c, x, 670, 160, GOLD_L, 0.5)
        poly(c, [(x - 36, 700), (x, 610), (x + 36, 700)], GOLD)
        poly(c, [(x - 18, 700), (x, 645), (x + 18, 700)], GOLD_L)
    save(s, "sanctum")


def bg_council():
    s, c = surface()
    rect(c, 0, 0, W, H, vgrad(c, 0, 0, 0, H * 0.6, [(0, hexc('5fa8d8')), (1, hexc('f2d9a6'))]))
    for i, (x, y, w) in enumerate([(220, 120, 260), (980, 80, 340), (1500, 170, 220)]):
        for k in range(3):
            c.arc(x + k * w * 0.3, y + (k % 2) * 10, w * 0.22, 0, math.tau)
        c.set_source_rgba(1, 1, 1, 0.75); c.fill()
    # distant mountains and city roofs
    poly(c, [(0, 560), (300, 420), (520, 520), (860, 380), (1180, 500), (1500, 400), (1920, 540), (1920, 640), (0, 640)], hexc('8aa3a0'))
    # floor and the ring of stone seats
    rect(c, 0, 600, W, 480, vgrad(c, 0, 600, 0, H, [(0, SAND), (1, SAND_D)]))
    for k, (ry, col) in enumerate([(150, SAND_L), (118, SAND), (88, SAND_D)]):
        c.save(); c.translate(W / 2, 840); c.scale(1, 0.32)
        c.arc(0, 0, 800 - k * 120, math.pi, math.tau); c.restore()
        c.set_source_rgba(*col); c.set_line_width(46); c.stroke()
    # the Great Chief's seat on its dais
    poly(c, [(860, 640), (1060, 640), (1030, 590), (890, 590)], SAND_D)
    rect(c, 920, 470, 80, 120, RED)
    rect(c, 900, 450, 120, 30, GOLD)
    glow(c, 960, 520, 160, GOLD_L, 0.25)
    # jade pillars with gold capitals, red banners between
    for x in (120, 420, 1440, 1740):
        rect(c, x, 140, 110, 560, vgrad(c, x, 0, x + 110, 0, [(0, JADE_D), (0.5, JADE_L), (1, JADE_D)]))
        rect(c, x - 16, 120, 142, 34, GOLD)
        rect(c, x - 16, 690, 142, 30, GOLD)
        fret_band(c, x, 300, 110, 30, JADE_D, 36)
    for x in (300, 1590):
        poly(c, [(x, 150), (x + 90, 150), (x + 90, 470), (x + 45, 430), (x, 470)], RED)
        rect(c, x, 150, 90, 16, GOLD)
    save(s, "council")


def stepped_pyramid(c, cx, base_y, base_w, tiers, tier_h, col, top_col):
    for t in range(tiers):
        w = base_w * (1 - t / (tiers + 1.2))
        rect(c, cx - w / 2, base_y - (t + 1) * tier_h, w, tier_h, col if t % 2 == 0 else (col[0] * 0.9, col[1] * 0.9, col[2] * 0.9, 1))
    tw = base_w * (1 - tiers / (tiers + 1.2)) * 0.7
    rect(c, cx - tw / 2, base_y - tiers * tier_h - tier_h * 1.4, tw, tier_h * 1.4, top_col)


def smoke(c, x, y, rnd, n=7):
    for i in range(n):
        c.arc(x + rnd.uniform(-18, 18) + i * 9, y - i * 42, 24 + i * 7, 0, math.tau)
        c.set_source_rgba(0.35, 0.3, 0.3, 0.5 - i * 0.05); c.fill()


def bg_steps():
    s, c = surface()
    rect(c, 0, 0, W, H, vgrad(c, 0, 0, 0, H * 0.55, [(0, hexc('6a4f86')), (0.6, hexc('e38a5a')), (1, hexc('f6c784'))]))
    glow(c, 1500, 420, 300, GOLD_L, 0.5)
    poly(c, [(0, 470), (260, 350), (540, 430), (900, 320), (1260, 420), (1640, 330), (1920, 420), (1920, 520), (0, 520)], hexc('7a6b8c'))
    # the lake and the city on it
    rect(c, 0, 500, W, 300, vgrad(c, 0, 500, 0, 800, [(0, hexc('7fb6c4')), (1, hexc('4a8a9a'))]))
    rnd = random.Random(11)
    for i in range(60):  # roofs on terraces
        x = rnd.uniform(0, W); y = rnd.uniform(560, 780); w = rnd.uniform(40, 90)
        rect(c, x, y, w, w * 0.45, SAND if i % 3 else SAND_L)
        rect(c, x - 4, y - 8, w + 8, 10, RED if i % 4 == 0 else SAND_D)
    for y in (620, 700, 760):  # canals
        c.move_to(0, y); c.curve_to(600, y - 20, 1300, y + 20, W, y - 10)
        c.set_source_rgba(*hexc('3f8fa3')); c.set_line_width(8); c.stroke()
    stepped_pyramid(c, 1520, 640, 240, 5, 22, SAND, RED)
    for x, y in [(420, 600), (520, 640), (360, 680)]:  # smoke over the market, to the west
        smoke(c, x, y, rnd)
    # the temple steps in the foreground
    for i in range(6):
        y = 800 + i * 48
        rect(c, 0, y, W, 50, SAND_D if i % 2 else SAND)
        rect(c, 0, y, W, 6, SAND_L)
    rect(c, 820, 800, 280, 280, (0, 0, 0, 0.08))
    for x in (60, 1760):
        rect(c, x, 560, 100, 240, SAND_D)
        rect(c, x - 10, 540, 120, 30, GOLD)
    save(s, "steps")


def bg_market(evening=False):
    s, c = surface()
    if evening:
        rect(c, 0, 0, W, H, vgrad(c, 0, 0, 0, H * 0.5, [(0, hexc('3a2d5c')), (0.55, hexc('c4607a')), (1, hexc('f0a35a'))]))
        glow(c, 1500, 470, 260, GOLD_L, 0.55)
    else:
        rect(c, 0, 0, W, H, vgrad(c, 0, 0, 0, H * 0.5, [(0, hexc('8fc4e4')), (1, hexc('f4e1b8'))]))
    stepped_pyramid(c, 960, 520, 520, 7, 40, SAND, RED)
    rnd = random.Random(5)
    for x in range(0, W, 140):  # houses ringing the plaza
        h = rnd.uniform(90, 150)
        rect(c, x, 520 - h, 130, h, SAND_L if x % 280 else SAND)
        rect(c, x - 6, 520 - h - 12, 142, 14, SAND_D)
    rect(c, 0, 520, W, 560, vgrad(c, 0, 520, 0, H, [(0, SAND_L), (1, SAND_D)]))
    for i in range(14):  # plaza paving
        c.move_to(0, 540 + i * 40); c.line_to(W, 540 + i * 40)
        c.set_source_rgba(0, 0, 0, 0.06); c.set_line_width(3); c.stroke()
    # canal at the back left with the stairs down to it
    rect(c, 0, 528, 520, 40, hexc('3f8fa3'))
    for i in range(5): rect(c, 520 + i * 18, 528 + i * 8, 18, 40 - i * 8, SAND_D)
    # stalls with striped awnings, some knocked over
    for i, x in enumerate([120, 420, 1260, 1560]):
        tilt = (-0.12 if i == 1 else 0.0)
        c.save(); c.translate(x + 120, 640); c.rotate(tilt); c.translate(-(x + 120), -640)
        rect(c, x + 10, 600, 220, 110, hexc('8a5a34'))
        for k in range(6):
            poly(c, [(x + k * 40, 560), (x + k * 40 + 40, 560), (x + k * 40 + 44, 600), (x + k * 40 - 4, 600)], RED if k % 2 else JADE)
        c.restore()
        rect(c, x + 6, 600, 8, 120, hexc('5a3a22')); rect(c, x + 226, 600, 8, 120, hexc('5a3a22'))
    # spilled baskets and maize
    for x, y in [(700, 760), (760, 790), (1150, 770), (980, 820)]:
        c.save(); c.translate(x, y); c.scale(1, 0.55); c.arc(0, 0, 34, 0, math.tau); c.restore()
        c.set_source_rgba(*hexc('b07a3c')); c.fill()
        for k in range(5):
            c.arc(x + rnd.uniform(-60, 60), y + rnd.uniform(10, 40), 7, 0, math.tau)
            c.set_source_rgba(*GOLD); c.fill()
    for x, y in [(300, 560), (1400, 540)]:
        smoke(c, x, y, rnd, 6)
    if evening:
        # dusk falls over everything, with lanterns lit along the stalls and houses
        rect(c, 0, 0, W, H, vgrad(c, 0, 0, 0, H, [(0, (0.12, 0.06, 0.2, 0.25)), (1, (0.08, 0.04, 0.12, 0.55))]))
        for x, y in [(130, 590), (440, 585), (1270, 590), (1570, 590), (700, 470), (1210, 470), (90, 430), (1820, 440)]:
            glow(c, x, y, 90, GOLD_L, 0.55)
            c.arc(x, y, 9, 0, math.tau); c.set_source_rgba(*GOLD_L); c.fill()
        save(s, "market_eve")
    else:
        save(s, "market")


def bg_palace():
    s, c = surface()
    rect(c, 0, 0, W, H, hexc('5a3f2a'))
    rect(c, 0, 0, W, 760, vgrad(c, 0, 0, 0, 760, [(0, hexc('6b4a30')), (1, hexc('8a6440'))]))
    fret_band(c, 0, 90, W, 50, RED_D, 52)
    fret_band(c, 0, 690, W, 40, JADE_D, 40)
    # the window, open to the night and the canals
    wx, wy, ww, wh = 1180, 190, 520, 440
    rect(c, wx, wy, ww, wh, vgrad(c, 0, wy, 0, wy + wh, [(0, hexc('0e1430')), (1, hexc('22305a'))]))
    rnd = random.Random(9)
    for _ in range(90):
        c.arc(wx + rnd.uniform(0, ww), wy + rnd.uniform(0, wh * 0.6), rnd.uniform(0.8, 2.6), 0, math.tau)
        c.set_source_rgba(1, 0.95, 0.8, rnd.uniform(0.5, 1)); c.fill()
    rect(c, wx, wy + wh * 0.68, ww, wh * 0.32, hexc('1a2a48'))
    for k in range(4):
        rect(c, wx + 30 + k * 120, wy + wh * 0.62, 70, 30, hexc('2c2a3a'))
        c.arc(wx + 60 + k * 120, wy + wh * 0.6, 4, 0, math.tau); c.set_source_rgba(*GOLD_L); c.fill()
    c.move_to(wx, wy + wh * 0.82); c.curve_to(wx + 200, wy + wh * 0.78, wx + 340, wy + wh * 0.88, wx + ww, wy + wh * 0.8)
    c.set_source_rgba(*hexc('5f8fc4', 0.6)); c.set_line_width(5); c.stroke()
    for side in (wx - 30, wx + ww):  # stepped frame
        rect(c, side, wy - 30, 30, wh + 60, SAND)
    rect(c, wx - 30, wy - 30, ww + 60, 30, SAND)
    rect(c, wx - 30, wy + wh, ww + 60, 30, SAND)
    # lantern and its glow
    glow(c, 420, 330, 380, GOLD_L, 0.45)
    rect(c, 405, 160, 4, 120, OBS)
    poly(c, [(380, 280), (440, 280), (450, 380), (370, 380)], hexc('d1913c'))
    # floor, woven mat, water jug
    rect(c, 0, 760, W, 320, vgrad(c, 0, 760, 0, H, [(0, hexc('7a5536')), (1, hexc('3e2a1a'))]))
    c.save(); c.translate(760, 900); c.scale(1, 0.35)
    c.arc(0, 0, 420, 0, math.tau); c.restore()
    c.set_source_rgba(*hexc('c8a050')); c.fill()
    for k in range(5):
        c.save(); c.translate(760, 900); c.scale(1, 0.35)
        c.arc(0, 0, 380 - k * 70, 0, math.tau); c.restore()
        c.set_source_rgba(*(RED if k % 2 else JADE)); c.set_line_width(14); c.stroke()
    c.arc(1500, 820, 46, 0, math.tau); c.set_source_rgba(*hexc('b8643a')); c.fill()
    rect(c, 1486, 760, 28, 30, hexc('b8643a'))
    save(s, "palace")


if __name__ == "__main__":
    bg_void(); bg_sanctum(); bg_council(); bg_steps(); bg_market(); bg_market(evening=True); bg_palace()
