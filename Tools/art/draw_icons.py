"""Draws the flat UI icons (top bar, shop tabs, event tabs) and the app icon.
Run from the project root:  python3 Tools/art/draw_icons.py
Needs: pip install cairocffi pillow
Style matches the existing menu icons: flat colours, thick dark outlines, 256 x 256 with a transparent background.
"""
import math, os
import cairocffi as cairo

OUT = "Assets/Aetherweave/Art/Icons"
S = 256
INK = (0.17, 0.10, 0.19)  # outline colour, same as the menu icons
LW = 9


def hexc(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def new():
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S)
    c = cairo.Context(surf)
    c.set_line_join(cairo.LINE_JOIN_ROUND)
    c.set_line_cap(cairo.LINE_CAP_ROUND)
    return surf, c


def fill_stroke(c, col, lw=LW, ink=INK):
    c.set_source_rgb(*hexc(col) if isinstance(col, str) else col)
    c.fill_preserve()
    c.set_source_rgb(*ink)
    c.set_line_width(lw)
    c.stroke()


def fill(c, col, a=1.0):
    r, g, b = hexc(col)
    c.set_source_rgba(r, g, b, a)
    c.fill()


def rrect(c, x, y, w, h, r):
    c.new_sub_path()
    c.arc(x + w - r, y + r, r, -math.pi / 2, 0)
    c.arc(x + w - r, y + h - r, r, 0, math.pi / 2)
    c.arc(x + r, y + h - r, r, math.pi / 2, math.pi)
    c.arc(x + r, y + r, r, math.pi, 3 * math.pi / 2)
    c.close_path()


def star(c, cx, cy, ro, ri, n=5, rot=-math.pi / 2):
    for i in range(n * 2):
        r = ro if i % 2 == 0 else ri
        a = rot + i * math.pi / n
        x, y = cx + r * math.cos(a), cy + r * math.sin(a)
        (c.move_to if i == 0 else c.line_to)(x, y)
    c.close_path()


def save(surf, name):
    os.makedirs(OUT, exist_ok=True)
    surf.write_to_png(os.path.join(OUT, name + ".png"))


# ---------------- top bar ----------------

def campaign():
    """A wilderness with a winding path."""
    s, c = new()
    cx, cy, R = 128, 128, 112
    c.arc(cx, cy, R, 0, 2 * math.pi)
    c.save(); c.clip()
    c.rectangle(0, 0, S, S); fill(c, '#8fd0f0')
    c.arc(178, 78, 22, 0, 2 * math.pi); fill(c, '#ffe28a')
    # far hills
    c.move_to(0, 150); c.curve_to(60, 100, 110, 120, 140, 140); c.curve_to(180, 110, 230, 105, 256, 130); c.line_to(256, 256); c.line_to(0, 256); c.close_path()
    fill(c, '#6bbf7a')
    c.move_to(0, 150); c.curve_to(60, 100, 110, 120, 140, 140); c.curve_to(180, 110, 230, 105, 256, 130)
    c.set_source_rgb(*INK); c.set_line_width(6); c.stroke()
    # near meadow
    c.move_to(0, 190); c.curve_to(80, 165, 170, 170, 256, 185); c.line_to(256, 256); c.line_to(0, 256); c.close_path()
    fill(c, '#3f9a5a')
    c.move_to(0, 190); c.curve_to(80, 165, 170, 170, 256, 185)
    c.set_source_rgb(*INK); c.set_line_width(6); c.stroke()
    # winding path to the horizon
    c.move_to(96, 256); c.curve_to(110, 210, 170, 205, 140, 172); c.curve_to(125, 156, 132, 146, 138, 140)
    c.line_to(146, 140); c.curve_to(146, 150, 150, 160, 162, 172); c.curve_to(196, 210, 150, 230, 168, 256); c.close_path()
    fill_stroke(c, '#f0d79a', 6)
    # pines
    for (x, y, h) in [(62, 168, 70), (200, 160, 58)]:
        c.move_to(x, y - h); c.line_to(x + h * 0.38, y); c.line_to(x - h * 0.38, y); c.close_path()
        fill_stroke(c, '#2f7a48', 6)
        c.rectangle(x - 5, y, 10, 14); fill_stroke(c, '#7a4b2a', 5)
    c.restore()
    c.arc(cx, cy, R, 0, 2 * math.pi); c.set_source_rgb(*INK); c.set_line_width(LW); c.stroke()
    save(s, "ui_nav_campaign")


def summon():
    """A fantasy portal: a stone arch with a swirling glow."""
    s, c = new()
    # swirl inside
    c.save()
    c.move_to(70, 230); c.line_to(70, 120); c.arc(128, 120, 58, math.pi, 0); c.line_to(186, 230); c.close_path()
    c.clip()
    g = cairo.RadialGradient(128, 150, 6, 128, 150, 110)
    g.add_color_stop_rgb(0, 1, 1, 1)
    g.add_color_stop_rgb(0.25, *hexc('#8ff3e6'))
    g.add_color_stop_rgb(0.65, *hexc('#6b4fd8'))
    g.add_color_stop_rgb(1, *hexc('#2a1a6a'))
    c.rectangle(0, 0, S, S); c.set_source(g); c.fill()
    c.set_line_width(7)
    for k in range(3):
        c.new_path()
        for t in range(0, 220):
            a = t / 18.0 + k * 2.09
            r = 4 + t * 0.32
            x, y = 128 + r * math.cos(a), 150 + r * math.sin(a) * 1.1
            (c.move_to if t == 0 else c.line_to)(x, y)
        c.set_source_rgba(1, 1, 1, 0.55); c.stroke()
    c.restore()
    # stone arch
    c.move_to(46, 238); c.line_to(46, 120); c.arc(128, 120, 82, math.pi, 0); c.line_to(210, 238); c.line_to(186, 238)
    c.line_to(186, 120); c.arc_negative(128, 120, 58, 0, math.pi); c.line_to(70, 238); c.close_path()
    fill_stroke(c, '#9a8bb0')
    # keystone and stones
    c.set_source_rgb(*INK); c.set_line_width(5)
    for a in (200, 240, 300, 340):
        r = math.radians(a)
        c.move_to(128 + 58 * math.cos(r), 120 + 58 * math.sin(r)); c.line_to(128 + 82 * math.cos(r), 120 + 82 * math.sin(r)); c.stroke()
    for y in (160, 200):
        c.move_to(46, y); c.line_to(70, y); c.stroke(); c.move_to(186, y); c.line_to(210, y); c.stroke()
    star(c, 128, 46, 22, 9); fill_stroke(c, '#ffc54a', 6)
    # sparkles
    for (x, y, r) in [(30, 70, 10), (224, 80, 12), (222, 190, 8)]:
        star(c, x, y, r, r * 0.35, 4, 0); fill(c, '#bff6ff')
    save(s, "ui_nav_summon")


def shop():
    """A coin purse."""
    s, c = new()
    # pouch
    c.move_to(92, 92); c.curve_to(30, 130, 34, 232, 128, 234); c.curve_to(222, 232, 226, 130, 164, 92); c.close_path()
    fill_stroke(c, '#b97a3e')
    # neck and ruffle
    c.move_to(86, 72); c.curve_to(100, 96, 156, 96, 170, 72); c.curve_to(176, 92, 160, 104, 128, 104); c.curve_to(96, 104, 80, 92, 86, 72); c.close_path()
    fill_stroke(c, '#8e5a2a', 7)
    c.move_to(94, 102); c.curve_to(110, 112, 146, 112, 162, 102)
    c.set_source_rgb(*hexc('#ffc54a')); c.set_line_width(10); c.stroke()
    # drawstring bow
    c.move_to(128, 106); c.curve_to(100, 130, 92, 120, 104, 110); c.close_path(); fill_stroke(c, '#ffc54a', 5)
    c.move_to(128, 106); c.curve_to(156, 130, 164, 120, 152, 110); c.close_path(); fill_stroke(c, '#ffc54a', 5)
    # stitch highlight
    c.move_to(70, 170); c.curve_to(72, 200, 92, 216, 112, 220)
    c.set_source_rgba(1, 1, 1, 0.35); c.set_line_width(8); c.stroke()
    # coin badge
    c.arc(150, 176, 34, 0, 2 * math.pi); fill_stroke(c, '#ffc54a', 7)
    c.arc(150, 176, 22, 0, 2 * math.pi); c.set_source_rgb(*hexc('#d99a2a')); c.set_line_width(5); c.stroke()
    star(c, 150, 176, 13, 5.5); fill(c, '#d99a2a')
    # spilled coins
    c.arc(56, 226, 16, 0, 2 * math.pi); fill_stroke(c, '#ffc54a', 6)
    c.arc(206, 222, 13, 0, 2 * math.pi); fill_stroke(c, '#ffc54a', 6)
    save(s, "ui_nav_shop")


def events():
    """A festival lantern with a star."""
    s, c = new()
    c.move_to(128, 8); c.line_to(128, 40); c.set_source_rgb(*hexc('#5a3a2a')); c.set_line_width(8); c.stroke()
    rrect(c, 88, 36, 80, 22, 6); fill_stroke(c, '#5a3a2a', 7)
    c.move_to(84, 60); c.curve_to(36, 100, 36, 190, 84, 212); c.line_to(172, 212); c.curve_to(220, 190, 220, 100, 172, 60); c.close_path()
    fill_stroke(c, '#ff8a3d')
    c.move_to(110, 62); c.curve_to(96, 110, 96, 160, 110, 210); c.set_source_rgba(1, 1, 1, 0.25); c.set_line_width(8); c.stroke()
    star(c, 128, 136, 44, 19); fill_stroke(c, '#fff09a', 7)
    rrect(c, 92, 208, 72, 22, 6); fill_stroke(c, '#5a3a2a', 7)
    for x in (110, 128, 146):
        c.move_to(x, 232); c.line_to(x, 250); c.set_source_rgb(*hexc('#ffc54a')); c.set_line_width(6); c.stroke()
    save(s, "ui_nav_events")


def heroes():
    """A paw print on a small crest."""
    s, c = new()
    c.move_to(128, 14); c.line_to(222, 48); c.curve_to(224, 150, 190, 210, 128, 244); c.curve_to(66, 210, 32, 150, 34, 48); c.close_path()
    fill_stroke(c, '#5a4a9a')
    c.move_to(128, 36); c.line_to(200, 62); c.curve_to(200, 144, 174, 192, 128, 220); c.curve_to(82, 192, 56, 144, 56, 62); c.close_path()
    fill(c, '#7b67c8')
    c.save(); c.translate(128, 140); c.scale(0.62, 0.62); c.translate(-128, -128)
    c.arc(128, 160, 52, 0, 2 * math.pi); fill_stroke(c, '#ffc54a', 12)
    for (x, y, rx, ry) in [(62, 104, 20, 26), (102, 66, 21, 28), (154, 66, 21, 28), (194, 104, 20, 26)]:
        c.save(); c.translate(x, y); c.scale(rx, ry); c.arc(0, 0, 1, 0, 2 * math.pi); c.restore()
        fill_stroke(c, '#ffc54a', 12)
    c.restore()
    save(s, "ui_nav_heroes")


def home():
    """A white house; the game tints it gold like the settings gear."""
    s, c = new()
    c.set_fill_rule(cairo.FILL_RULE_EVEN_ODD)
    c.move_to(128, 22); c.line_to(238, 120); c.line_to(212, 120); c.line_to(212, 232); c.line_to(44, 232); c.line_to(44, 120); c.line_to(18, 120); c.close_path()
    rrect(c, 104, 150, 48, 82, 10)        # door cut out
    rrect(c, 160, 136, 32, 30, 4)          # window cut out
    c.set_source_rgb(1, 1, 1); c.fill()
    c.rectangle(168, 34, 26, 56); c.set_source_rgb(1, 1, 1); c.fill()  # chimney
    save(s, "ui_home")


# ---------------- shop tabs ----------------

def deals():
    """A price tag with a star."""
    s, c = new()
    c.save(); c.translate(128, 128); c.rotate(math.radians(-30)); c.translate(-128, -128)
    c.move_to(40, 96); c.line_to(80, 52); c.line_to(226, 52); c.line_to(226, 204); c.line_to(80, 204); c.line_to(40, 160); c.close_path()
    fill_stroke(c, '#ff6b5e')
    c.arc(76, 128, 14, 0, 2 * math.pi); fill_stroke(c, '#fff4e0', 7)
    star(c, 158, 128, 46, 20); fill_stroke(c, '#ffc54a', 7)
    c.restore()
    c.move_to(40, 60); c.curve_to(20, 30, 60, 10, 74, 40); c.set_source_rgb(*INK); c.set_line_width(7); c.stroke()
    save(s, "ui_shop_deals")


def summoning():
    """A summon ticket."""
    s, c = new()
    c.save(); c.translate(128, 128); c.rotate(math.radians(-14)); c.translate(-128, -128)
    c.move_to(24, 70); c.line_to(232, 70); c.line_to(232, 110); c.arc_negative(232, 128, 18, -math.pi / 2, math.pi / 2)
    c.line_to(232, 186); c.line_to(24, 186); c.line_to(24, 146); c.arc_negative(24, 128, 18, math.pi / 2, -math.pi / 2); c.close_path()
    fill_stroke(c, '#8a62e0')
    c.set_dash([10, 10]); c.move_to(176, 78); c.line_to(176, 178); c.set_source_rgba(1, 1, 1, 0.7); c.set_line_width(5); c.stroke(); c.set_dash([])
    star(c, 104, 128, 40, 17); fill_stroke(c, '#ffc54a', 7)
    c.arc(206, 128, 10, 0, 2 * math.pi); fill(c, '#c9b4ff')
    c.restore()
    save(s, "ui_shop_summoning")


def totems():
    """A small carved totem pole."""
    s, c = new()
    # wings
    c.move_to(84, 92); c.curve_to(30, 80, 16, 50, 26, 40); c.curve_to(50, 60, 70, 62, 90, 66); c.close_path(); fill_stroke(c, '#3fa9f5', 7)
    c.move_to(172, 92); c.curve_to(226, 80, 240, 50, 230, 40); c.curve_to(206, 60, 186, 62, 166, 66); c.close_path(); fill_stroke(c, '#3fa9f5', 7)
    # three carved blocks
    cols = ['#e05a4a', '#ffc54a', '#3fbf8a']
    for i, col in enumerate(cols):
        y = 30 + i * 70
        rrect(c, 84, y, 88, 70, 12); fill_stroke(c, col, 8)
        # eyes and mouth
        for ex in (108, 148):
            c.arc(ex, y + 28, 9, 0, 2 * math.pi); fill_stroke(c, '#fff4e0', 5)
        c.move_to(110, y + 50); c.line_to(146, y + 50); c.set_source_rgb(*INK); c.set_line_width(7); c.stroke()
    rrect(c, 70, 226, 116, 22, 8); fill_stroke(c, '#7a4b2a', 7)
    save(s, "ui_shop_totems")


def supplies():
    """A potion flask."""
    s, c = new()
    rrect(c, 104, 20, 48, 28, 6); fill_stroke(c, '#a3714a', 7)
    c.move_to(108, 48); c.line_to(108, 92); c.curve_to(48, 116, 40, 236, 128, 238); c.curve_to(216, 236, 208, 116, 148, 92); c.line_to(148, 48); c.close_path()
    fill_stroke(c, '#dff3ff')
    c.save()
    c.move_to(108, 48); c.line_to(108, 92); c.curve_to(48, 116, 40, 236, 128, 238); c.curve_to(216, 236, 208, 116, 148, 92); c.line_to(148, 48); c.close_path(); c.clip()
    c.move_to(0, 150); c.curve_to(80, 136, 170, 166, 256, 146); c.line_to(256, 256); c.line_to(0, 256); c.close_path(); fill(c, '#4fd18a')
    for (x, y, r) in [(104, 186, 9), (150, 200, 7), (128, 170, 6)]:
        c.arc(x, y, r, 0, 2 * math.pi); fill(c, '#c8ffd8')
    c.restore()
    c.move_to(108, 48); c.line_to(108, 92); c.curve_to(48, 116, 40, 236, 128, 238); c.curve_to(216, 236, 208, 116, 148, 92); c.line_to(148, 48)
    c.set_source_rgb(*INK); c.set_line_width(LW); c.stroke()
    c.move_to(84, 140); c.curve_to(72, 170, 78, 196, 92, 210); c.set_source_rgba(1, 1, 1, 0.7); c.set_line_width(8); c.stroke()
    save(s, "ui_shop_supplies")


def exchange():
    """Two arrows trading a coin and a gem."""
    s, c = new()
    c.set_line_width(16); c.set_source_rgb(*INK)
    # arrows as thick arcs
    for (a0, a1, col) in [(200, 330, '#3fbf8a'), (20, 150, '#3fa9f5')]:
        c.new_path(); c.arc(128, 128, 92, math.radians(a0), math.radians(a1))
        c.set_source_rgb(*INK); c.set_line_width(26); c.stroke()
        c.new_path(); c.arc(128, 128, 92, math.radians(a0), math.radians(a1))
        c.set_source_rgb(*hexc(col)); c.set_line_width(14); c.stroke()
        a = math.radians(a1); x, y = 128 + 92 * math.cos(a), 128 + 92 * math.sin(a)
        t = a + math.pi / 2
        c.move_to(x + 30 * math.cos(t), y + 30 * math.sin(t))
        c.line_to(x + 22 * math.cos(t + 2.1), y + 22 * math.sin(t + 2.1))
        c.line_to(x + 22 * math.cos(t - 2.1), y + 22 * math.sin(t - 2.1)); c.close_path()
        fill_stroke(c, col, 7)
    c.arc(96, 120, 34, 0, 2 * math.pi); fill_stroke(c, '#ffc54a', 8)
    c.arc(96, 120, 20, 0, 2 * math.pi); c.set_source_rgb(*hexc('#d99a2a')); c.set_line_width(5); c.stroke()
    c.move_to(166, 112); c.line_to(186, 128); c.line_to(166, 168); c.line_to(146, 128); c.close_path()
    c.move_to(166, 112); c.line_to(146, 128); c.line_to(186, 128)
    fill_stroke(c, '#7ad8ff', 7)
    save(s, "ui_shop_exchange")


def armory():
    """Crossed swords."""
    s, c = new()
    for sgn in (1, -1):
        c.save(); c.translate(128, 128); c.rotate(sgn * math.radians(45)); c.translate(-128, -128)
        c.move_to(128, 20); c.line_to(144, 44); c.line_to(144, 164); c.line_to(112, 164); c.line_to(112, 44); c.close_path(); fill_stroke(c, '#dfe8f2')
        rrect(c, 88, 164, 80, 18, 6); fill_stroke(c, '#ffc54a', 7)
        rrect(c, 118, 182, 20, 44, 6); fill_stroke(c, '#7a4b2a', 7)
        c.arc(128, 234, 12, 0, 2 * math.pi); fill_stroke(c, '#ffc54a', 6)
        c.restore()
    save(s, "ui_shop_armory")


# ---------------- event tabs ----------------

def story():
    """An open storybook with a ribbon."""
    s, c = new()
    c.move_to(128, 72); c.curve_to(96, 52, 52, 50, 20, 62); c.line_to(20, 206); c.curve_to(52, 194, 96, 196, 128, 216); c.close_path()
    fill_stroke(c, '#fff4e0')
    c.move_to(128, 72); c.curve_to(160, 52, 204, 50, 236, 62); c.line_to(236, 206); c.curve_to(204, 194, 160, 196, 128, 216); c.close_path()
    fill_stroke(c, '#fff4e0')
    c.move_to(20, 206); c.curve_to(52, 194, 96, 196, 128, 216); c.curve_to(160, 196, 204, 194, 236, 206); c.line_to(236, 222)
    c.curve_to(204, 210, 160, 212, 128, 232); c.curve_to(96, 212, 52, 210, 20, 222); c.close_path(); fill_stroke(c, '#8a62e0', 7)
    c.set_source_rgba(*INK, 0.45); c.set_line_width(5)
    for i in range(4):
        y = 92 + i * 24
        c.move_to(40, y + 2); c.curve_to(70, y - 6, 96, y - 4, 112, y + 4); c.stroke()
        c.move_to(144, y + 4); c.curve_to(160, y - 4, 186, y - 6, 216, y + 2); c.stroke()
    c.move_to(180, 58); c.line_to(180, 150); c.line_to(192, 138); c.line_to(204, 150); c.line_to(204, 56); c.close_path(); fill_stroke(c, '#e05a4a', 6)
    save(s, "ui_ev_story")


def store():
    """A market stall with a striped awning."""
    s, c = new()
    rrect(c, 46, 120, 164, 110, 8); fill_stroke(c, '#c98a4a')
    rrect(c, 70, 150, 116, 50, 6); fill_stroke(c, '#7a4b2a', 7)
    for (x, col) in [(92, '#ffc54a'), (128, '#ff6b5e'), (164, '#7ad8ff')]:
        c.arc(x, 150, 14, math.pi, 0); fill_stroke(c, col, 6)
    c.move_to(30, 60); c.line_to(226, 60); c.line_to(240, 120); c.line_to(16, 120); c.close_path(); fill_stroke(c, '#fff4e0')
    c.save(); c.move_to(30, 60); c.line_to(226, 60); c.line_to(240, 120); c.line_to(16, 120); c.close_path(); c.clip()
    for i in range(0, 7, 2):
        x0 = 30 + i * 28; c.move_to(x0, 60); c.line_to(x0 + 28, 60); c.line_to(x0 + 28 + (i + 1 - 3.5) * 4, 120); c.line_to(x0 + (i - 3.5) * 4, 120); c.close_path(); fill(c, '#e05a4a')
    c.restore()
    c.move_to(30, 60); c.line_to(226, 60); c.line_to(240, 120); c.line_to(16, 120); c.close_path(); c.set_source_rgb(*INK); c.set_line_width(LW); c.stroke()
    for i in range(7):
        c.arc(16 + 16 + i * 32, 122, 16, 0, math.pi); fill_stroke(c, '#e05a4a' if i % 2 == 0 else '#fff4e0', 6)
    star(c, 128, 34, 22, 9); fill_stroke(c, '#ffc54a', 6)
    save(s, "ui_ev_store")


def minigame():
    """A basket catching a falling star."""
    s, c = new()
    star(c, 128, 62, 44, 19); fill_stroke(c, '#ffc54a', 8)
    c.set_source_rgba(*hexc('#ffe28a'), 0.9); c.set_line_width(8)
    for x in (86, 170):
        c.move_to(x, 20); c.line_to(x + (128 - x) * 0.3, 40); c.stroke()
    star(c, 48, 110, 16, 7); fill_stroke(c, '#7ad8ff', 5)
    star(c, 212, 100, 14, 6); fill_stroke(c, '#ff9be0', 5)
    c.move_to(36, 140); c.line_to(220, 140); c.line_to(196, 236); c.line_to(60, 236); c.close_path(); fill_stroke(c, '#c98a4a')
    c.set_source_rgb(*INK); c.set_line_width(5)
    for y in (172, 204):
        c.move_to(44 + (y - 140) * 0.25, y); c.line_to(212 - (y - 140) * 0.25, y); c.stroke()
    for x in (90, 128, 166):
        c.move_to(x, 140); c.line_to(x + (128 - x) * 0.2, 236); c.stroke()
    rrect(c, 28, 128, 200, 22, 10); fill_stroke(c, '#a3714a', 7)
    save(s, "ui_ev_minigame")


def lock():
    """A padlock for features that open later."""
    s, c = new()
    c.new_path(); c.arc(128, 112, 52, math.pi, 0); c.line_to(180, 128); c.line_to(156, 128); c.line_to(156, 112); c.arc_negative(128, 112, 28, 0, math.pi); c.line_to(100, 128); c.line_to(76, 128); c.close_path()
    fill_stroke(c, '#c9c2d8')
    rrect(c, 52, 120, 152, 116, 18); fill_stroke(c, '#ffc54a')
    c.arc(128, 166, 16, 0, 2 * math.pi); fill(c, '#5a3a2a')
    c.move_to(120, 172); c.line_to(136, 172); c.line_to(132, 204); c.line_to(124, 204); c.close_path(); fill(c, '#5a3a2a')
    save(s, "ui_lock")


def pointer():
    """The tutorial's pointer: a chunky gold arrow pointing down."""
    s, c = new()
    c.move_to(96, 16); c.line_to(160, 16); c.line_to(160, 120); c.line_to(214, 120); c.line_to(128, 236); c.line_to(42, 120); c.line_to(96, 120); c.close_path()
    fill_stroke(c, '#ffc54a', 12)
    c.move_to(112, 32); c.line_to(112, 132); c.set_source_rgba(1, 1, 1, 0.55); c.set_line_width(12); c.stroke()
    save(s, "ui_pointer")


# ---------------- battle status icons ----------------

def st_taunt():
    """Taunt: a red-and-gold target, 'hit me'."""
    s, c = new()
    for r, col in ((110, '#ff6b5e'), (78, '#fff4e0'), (46, '#ff6b5e')):
        c.arc(128, 128, r, 0, 2 * math.pi); fill_stroke(c, col, 10)
    c.arc(128, 128, 16, 0, 2 * math.pi); fill_stroke(c, '#ffc54a', 8)
    save(s, "ui_st_taunt")


def st_guard():
    """Guard: a blue shield."""
    s, c = new()
    c.move_to(128, 16); c.line_to(226, 52); c.curve_to(226, 150, 194, 206, 128, 242); c.curve_to(62, 206, 30, 150, 30, 52); c.close_path()
    fill_stroke(c, '#5ab4ff', 12)
    c.move_to(128, 44); c.line_to(198, 70); c.curve_to(198, 140, 174, 182, 128, 210); c.close_path(); fill(c, '#bfe4ff')
    save(s, "ui_st_guard")


def st_enraged():
    """Enraged: a red anger mark."""
    s, c = new()
    c.set_line_width(34); c.set_line_cap(cairo.LINE_CAP_ROUND)
    for ang in (0, 90, 180, 270):
        c.save(); c.translate(128, 128); c.rotate(math.radians(ang))
        c.move_to(-86, -30); c.curve_to(-40, -34, -32, -40, -30, -86)
        c.set_source_rgb(*INK); c.set_line_width(46); c.stroke_preserve(); c.set_source_rgb(*hexc('#ff4a3a')); c.set_line_width(28); c.stroke()
        c.restore()
    save(s, "ui_st_enraged")


def st_poison():
    """Poison: a green drop with bubbles."""
    s, c = new()
    c.move_to(128, 18); c.curve_to(170, 90, 212, 130, 212, 168); c.curve_to(212, 216, 174, 244, 128, 244); c.curve_to(82, 244, 44, 216, 44, 168); c.curve_to(44, 130, 86, 90, 128, 18); c.close_path()
    fill_stroke(c, '#7ad84a', 12)
    c.arc(104, 178, 18, 0, 2 * math.pi); fill(c, '#d4ffb0')
    c.arc(148, 204, 11, 0, 2 * math.pi); fill(c, '#d4ffb0')
    c.arc(154, 150, 8, 0, 2 * math.pi); fill(c, '#d4ffb0')
    save(s, "ui_st_poison")


def st_paralyze():
    """Paralyzed: a yellow lightning bolt."""
    s, c = new()
    c.move_to(150, 12); c.line_to(52, 146); c.line_to(118, 146); c.line_to(96, 244); c.line_to(204, 100); c.line_to(136, 100); c.close_path()
    fill_stroke(c, '#ffe45a', 12)
    save(s, "ui_st_paralyze")


def st_counter():
    """Counter: a pink arrow that turns back."""
    s, c = new()
    c.new_path(); c.arc_negative(128, 140, 72, math.radians(200), math.radians(-20))
    c.set_source_rgb(*INK); c.set_line_width(48); c.stroke()
    c.new_path(); c.arc_negative(128, 140, 72, math.radians(200), math.radians(-20))
    c.set_source_rgb(*hexc('#ff8fd0')); c.set_line_width(28); c.stroke()
    a = math.radians(200); x, y = 128 + 72 * math.cos(a), 140 + 72 * math.sin(a)
    c.move_to(x - 44, y - 8); c.line_to(x + 34, y - 26); c.line_to(x + 10, y + 52); c.close_path(); fill_stroke(c, '#ff8fd0', 10)
    save(s, "ui_st_counter")


def grad_fill_stroke(c, top, bot, lw=10, rim='#7a4a12', ink=INK):
    """Glossy fill like the painted status icons: a top-to-bottom gradient, a gold rim inside the dark outline."""
    x0, y0, x1, y1 = c.fill_extents()
    g = cairo.LinearGradient(0, y0, 0, y1); g.add_color_stop_rgb(0, *hexc(top)); g.add_color_stop_rgb(1, *hexc(bot))
    c.set_source(g); c.fill_preserve()
    c.set_source_rgb(*ink); c.set_line_width(lw + 6); c.stroke_preserve()
    c.set_source_rgb(*hexc(rim)); c.set_line_width(max(3, lw * 0.45)); c.stroke()


def shine(c, x, y, w, h):
    c.save(); rrect(c, x, y, w, h, h / 2); c.set_source_rgba(1, 1, 1, 0.45); c.fill(); c.restore()


def st_seal():
    """Sealed (skill locked): a violet padlock bound by a band of golden light."""
    s, c = new()
    c.new_path(); c.arc(128, 104, 54, math.pi, 0); c.line_to(182, 124); c.line_to(156, 124); c.line_to(156, 104); c.arc_negative(128, 104, 28, 0, math.pi); c.line_to(100, 124); c.line_to(74, 124); c.close_path()
    grad_fill_stroke(c, '#fff4d0', '#c99a3a', 8, '#8a5a1a')
    rrect(c, 46, 116, 164, 124, 22); grad_fill_stroke(c, '#c9a6ff', '#5a2aa8', 10, '#e8c46a')
    shine(c, 62, 128, 100, 14)
    c.move_to(40, 190); c.line_to(216, 158); c.line_to(216, 182); c.line_to(40, 214); c.close_path(); grad_fill_stroke(c, '#fff8d8', '#f0b640', 6, '#a8741c')
    c.arc(128, 160, 15, 0, 2 * math.pi); fill(c, '#2c1a4a')
    c.move_to(121, 166); c.line_to(135, 166); c.line_to(131, 186); c.line_to(125, 186); c.close_path(); fill(c, '#2c1a4a')
    save(s, "ui_st_seal")


def st_ultseal():
    """Ultimate sealed: a gold star with a violet padlock over it."""
    s, c = new()
    star(c, 116, 112, 104, 46); grad_fill_stroke(c, '#fff0a0', '#e8901a', 10, '#fff2b0')
    c.new_path(); c.arc(176, 158, 32, math.pi, 0); c.line_to(208, 170); c.line_to(192, 170); c.line_to(192, 158); c.arc_negative(176, 158, 16, 0, math.pi); c.line_to(160, 170); c.line_to(144, 170); c.close_path()
    grad_fill_stroke(c, '#fff4d0', '#c99a3a', 6, '#8a5a1a')
    rrect(c, 130, 164, 92, 80, 14); grad_fill_stroke(c, '#c9a6ff', '#5a2aa8', 8, '#e8c46a')
    shine(c, 140, 172, 56, 10)
    c.arc(176, 200, 10, 0, 2 * math.pi); fill(c, '#2c1a4a')
    save(s, "ui_st_ultseal")


def st_ward():
    """Ward: a sun-gold shield with a white dawn ray, the next debuff bounces off."""
    s, c = new()
    c.move_to(128, 18); c.line_to(222, 52); c.curve_to(222, 150, 192, 206, 128, 240); c.curve_to(64, 206, 34, 150, 34, 52); c.close_path()
    grad_fill_stroke(c, '#fff3b8', '#e89a1c', 12, '#fff2b0')
    star(c, 128, 118, 58, 24, 8); grad_fill_stroke(c, '#ffffff', '#ffe08a', 6, '#d89a2a')
    shine(c, 70, 52, 70, 12)
    save(s, "ui_st_ward")


def st_burn():
    """Burn: a fierce orange flame with a yellow heart."""
    s, c = new()
    c.move_to(128, 14); c.curve_to(150, 70, 214, 96, 210, 164); c.curve_to(206, 214, 170, 244, 128, 244); c.curve_to(86, 244, 50, 214, 46, 166)
    c.curve_to(44, 124, 70, 104, 84, 82); c.curve_to(88, 112, 100, 124, 112, 126); c.curve_to(104, 86, 112, 50, 128, 14); c.close_path()
    grad_fill_stroke(c, '#ffd25a', '#e8401a', 12, '#ffb040')
    c.move_to(128, 112); c.curve_to(150, 150, 168, 168, 164, 196); c.curve_to(160, 222, 146, 232, 128, 232); c.curve_to(108, 232, 92, 220, 92, 196); c.curve_to(92, 170, 116, 150, 128, 112); c.close_path()
    grad_fill_stroke(c, '#fffbe0', '#ffd23a', 4, '#ffe680')
    save(s, "ui_st_burn")


def st_atk():
    """ATK: a sword."""
    s, c = new()
    c.save(); c.translate(128, 128); c.rotate(math.radians(45)); c.translate(-128, -128)
    c.move_to(128, 14); c.line_to(148, 40); c.line_to(148, 160); c.line_to(108, 160); c.line_to(108, 40); c.close_path(); fill_stroke(c, '#e8eef6', 10)
    rrect(c, 78, 158, 100, 22, 8); fill_stroke(c, '#ffc54a', 9)
    rrect(c, 116, 180, 24, 52, 8); fill_stroke(c, '#8e5a2a', 9)
    c.restore()
    save(s, "ui_st_atk")


def st_def():
    """DEF: a steel shield."""
    s, c = new()
    c.move_to(128, 16); c.line_to(226, 52); c.curve_to(226, 150, 194, 206, 128, 242); c.curve_to(62, 206, 30, 150, 30, 52); c.close_path()
    fill_stroke(c, '#c9d2de', 12)
    c.move_to(128, 16); c.line_to(128, 242); c.set_source_rgb(*INK); c.set_line_width(8); c.stroke()
    save(s, "ui_st_def")


def st_spd():
    """SPD: a feathered wing."""
    s, c = new()
    c.move_to(40, 200); c.curve_to(40, 100, 120, 30, 230, 34); c.curve_to(214, 80, 190, 96, 160, 104); c.curve_to(196, 110, 204, 120, 210, 134)
    c.curve_to(170, 150, 150, 150, 132, 148); c.curve_to(160, 162, 168, 176, 170, 190); c.curve_to(120, 206, 80, 206, 40, 200); c.close_path()
    fill_stroke(c, '#7ad8ff', 11)
    save(s, "ui_st_spd")


def st_hp():
    """HP: a heart."""
    s, c = new()
    c.move_to(128, 230); c.curve_to(30, 160, 20, 100, 50, 66); c.curve_to(80, 34, 118, 46, 128, 82); c.curve_to(138, 46, 176, 34, 206, 66); c.curve_to(236, 100, 226, 160, 128, 230); c.close_path()
    fill_stroke(c, '#ff6a8a', 12)
    save(s, "ui_st_hp")


def st_arrow(up):
    """The small arrow added to a stat icon: green up for a buff, red down for a debuff."""
    s, c = new()
    c.save()
    if not up: c.translate(128, 128); c.rotate(math.pi); c.translate(-128, -128)
    c.move_to(128, 20); c.line_to(232, 140); c.line_to(170, 140); c.line_to(170, 236); c.line_to(86, 236); c.line_to(86, 140); c.line_to(24, 140); c.close_path()
    c.restore()
    fill_stroke(c, '#5ee07a' if up else '#ff5a5a', 16)
    save(s, "ui_st_up" if up else "ui_st_down")


def app_icon():
    """The featured hero's face (Tezca) for the launcher."""
    from PIL import Image
    src = Image.open("Assets/Aetherweave/Art/Portraits/tezca.png").convert("RGBA")
    crop = src.crop((30, 40, 370, 380)).resize((1024, 1024), Image.LANCZOS)
    icon = Image.new("RGBA", (1024, 1024), (0, 0, 0, 255))
    icon.paste(crop, (0, 0))
    # no frame: Android crops launcher icons to circles and squircles
    os.makedirs("Assets/Aetherweave/Art/AppIcon", exist_ok=True)
    icon.convert("RGB").save("Assets/Aetherweave/Art/AppIcon/app_icon.png")


if __name__ == "__main__":
    for f in (campaign, summon, shop, events, heroes, home, deals, summoning, totems, supplies, exchange, armory, story, store, minigame, lock, pointer, st_taunt, st_guard, st_enraged, st_poison, st_paralyze, st_seal, st_ultseal, st_ward, st_burn, st_counter, st_atk, st_def, st_spd, st_hp):
        f()
    for up in (True, False):
        st_arrow(up)
    app_icon()
    print("icons drawn")
