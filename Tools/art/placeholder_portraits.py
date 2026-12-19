"""Placeholder hero portraits (768x768) until the real art arrives.

A species silhouette in the hero's outfit colours over an element glow, with his name and "Art coming soon".
Usage: python3 Tools/art/placeholder_portraits.py [id ...]   (default: every hero listed below)
       python3 Tools/art/placeholder_portraits.py --weapons   (signature weapon icons, Art/Weapons/wpn_<id>.png)
Writes Assets/Aetherweave/Art/Portraits/<id>.png. Replace the file with the real art later; nothing else changes.
"""
import math, sys, os
import cairocffi as cairo

ROOT = os.path.join(os.path.dirname(__file__), "..", "..")
OUT = os.path.join(ROOT, "Assets/Aetherweave/Art/Portraits")
FONT = "Cinzel"  # falls back to a serif if Cinzel isn't installed

ELEMENT = {"ember": (255, 106, 61), "verdant": (56, 211, 159), "tide": (61, 155, 255), "solar": (255, 201, 61), "arcane": (176, 107, 255)}

# id: name, element, outfit, outfit2, ear style, fur colour
HEROES = {
    "corin":   ("Corin Ashvale",      "ember",   "#c8553d", "#f2e3c6", "round_big",  "#b4532a"),
    "kesh":    ("Kesh Sandmaw",       "solar",   "#d9a441", "#3b2a1a", "tufted",     "#c48a4e"),
    "thane":   ("Thane Mossback",     "verdant", "#4f6b3a", "#8a6a45", "small",      "#6d6d6d"),
    "lumen":   ("Lumen Pell",         "arcane",  "#3b2f6b", "#c9b8ff", "round_big",  "#8a7f74"),
    "garrick": ("Garrick Cindermane", "ember",   "#8c2f1b", "#3a3a3a", "mane",       "#d08a3c"),
    "bram":    ("Bram Mudjaw",        "ember",   "#7a1a1a", "#2a1a12", "croc",       "#4f7a3a"),
}


def hexrgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def ear(cx, cy, w, h, tilt, ctx):
    ctx.save(); ctx.translate(cx, cy); ctx.rotate(tilt)
    ctx.move_to(-w / 2, 0); ctx.curve_to(-w / 2, -h * 0.7, -w * 0.15, -h, 0, -h)
    ctx.curve_to(w * 0.15, -h, w / 2, -h * 0.7, w / 2, 0); ctx.close_path(); ctx.restore()


def draw(hid):
    name, el, o1, o2, ears, fur = HEROES[hid]
    S = 768
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S)
    ctx = cairo.Context(surf)
    er, eg, eb = [c / 255 for c in ELEMENT[el]]
    # dark backdrop with an element glow behind the head
    ctx.set_source_rgb(0.07, 0.06, 0.09); ctx.paint()
    g = cairo.RadialGradient(S / 2, S * 0.38, 20, S / 2, S * 0.42, S * 0.62)
    g.add_color_stop_rgba(0, er, eg, eb, 0.75); g.add_color_stop_rgba(1, er, eg, eb, 0)
    ctx.set_source(g); ctx.paint()
    cx, hy, hr = S / 2, S * 0.36, S * 0.15
    fr = hexrgb(fur)
    # mane (lion) sits behind the head
    if ears == "mane":
        ctx.set_source_rgb(*[c * 0.75 for c in fr])
        for i in range(14):
            a = i / 14 * 2 * math.pi
            ctx.arc(cx + math.cos(a) * hr * 1.05, hy + math.sin(a) * hr * 1.05, hr * 0.45, 0, 2 * math.pi); ctx.fill()
    # ears (a crocodile has none)
    ctx.set_source_rgb(*fr)
    spec = {"croc": (0, 0, 0), "round_big": (0.75, 0.8, 0.55), "tall": (0.55, 1.25, 0.32), "tufted": (0.6, 1.05, 0.42), "small": (0.45, 0.45, 0.7), "mane": (0.45, 0.45, 0.75)}[ears]
    for side in (-1, 1):
        if ears == "croc": break
        ear(cx + side * hr * spec[2] * 1.15, hy - hr * 0.55, hr * spec[0], hr * spec[1], side * 0.35, ctx); ctx.fill()
    if ears == "tufted":  # caracal: black ear tufts
        ctx.set_source_rgb(0.1, 0.08, 0.07); ctx.set_line_width(S * 0.012)
        for side in (-1, 1):
            bx = cx + side * hr * spec[2] * 1.15; by = hy - hr * 0.55
            tx, ty = bx + math.sin(side * 0.35) * hr * spec[1], by - math.cos(side * 0.35) * hr * spec[1]
            ctx.move_to(tx, ty); ctx.line_to(tx + side * hr * 0.12, ty - hr * 0.3); ctx.stroke()
    # shoulders and outfit
    ctx.set_source_rgb(*hexrgb(o1))
    ctx.move_to(S * 0.12, S); ctx.curve_to(S * 0.14, S * 0.66, S * 0.3, S * 0.56, cx, S * 0.56)
    ctx.curve_to(S * 0.7, S * 0.56, S * 0.86, S * 0.66, S * 0.88, S); ctx.close_path(); ctx.fill()
    ctx.set_source_rgb(*hexrgb(o2))  # collar / sash
    ctx.move_to(cx - S * 0.11, S * 0.56); ctx.line_to(cx, S * 0.7); ctx.line_to(cx + S * 0.11, S * 0.56); ctx.close_path(); ctx.fill()
    ctx.set_line_width(S * 0.035); ctx.move_to(S * 0.27, S * 0.62); ctx.line_to(S * 0.62, S); ctx.stroke()
    # neck and head
    ctx.set_source_rgb(*fr)
    ctx.rectangle(cx - hr * 0.45, hy + hr * 0.6, hr * 0.9, hr * 0.9); ctx.fill()
    ctx.arc(cx, hy, hr, 0, 2 * math.pi); ctx.fill()
    if ears == "croc":
        # long snout, eye bumps on top, a row of teeth and scale ridges on the head
        ctx.set_source_rgb(*fr)
        ctx.save(); ctx.translate(cx, hy + hr * 0.75); ctx.scale(hr * 0.5, hr * 0.95); ctx.arc(0, 0, 1, 0, 2 * math.pi); ctx.restore(); ctx.fill()
        for side in (-1, 1):
            ctx.arc(cx + side * hr * 0.42, hy - hr * 0.62, hr * 0.26, 0, 2 * math.pi); ctx.fill()
        ctx.set_source_rgb(0.95, 0.75, 0.2)
        for side in (-1, 1):
            ctx.arc(cx + side * hr * 0.42, hy - hr * 0.62, hr * 0.13, 0, 2 * math.pi); ctx.fill()
        ctx.set_source_rgb(0.08, 0.06, 0.05)
        for side in (-1, 1):
            ctx.rectangle(cx + side * hr * 0.42 - hr * 0.025, hy - hr * 0.72, hr * 0.05, hr * 0.2); ctx.fill()
            ctx.arc(cx + side * hr * 0.14, hy + hr * 1.45, hr * 0.06, 0, 2 * math.pi); ctx.fill()
        ctx.set_source_rgb(0.96, 0.94, 0.86)
        for i in range(-3, 4):
            x = cx + i * hr * 0.13; y = hy + hr * (0.75 + 0.6 * (1 - abs(i) / 4))
            ctx.move_to(x - hr * 0.05, y); ctx.line_to(x, y + hr * 0.12); ctx.line_to(x + hr * 0.05, y); ctx.close_path(); ctx.fill()
        ctx.set_source_rgb(*[c * 0.7 for c in fr])
        for i in range(-2, 3):
            ctx.arc(cx + i * hr * 0.22, hy - hr * 0.2, hr * 0.08, 0, 2 * math.pi); ctx.fill()
    else:
        # muzzle (lighter) and nose
        ctx.set_source_rgb(*[min(1, c * 1.35 + 0.12) for c in fr])
        ctx.save(); ctx.translate(cx, hy + hr * 0.35); ctx.scale(hr * 0.55, hr * 0.42); ctx.arc(0, 0, 1, 0, 2 * math.pi); ctx.restore(); ctx.fill()
        ctx.set_source_rgb(0.12, 0.09, 0.08)
        ctx.save(); ctx.translate(cx, hy + hr * 0.18); ctx.scale(hr * 0.14, hr * 0.1); ctx.arc(0, 0, 1, 0, 2 * math.pi); ctx.restore(); ctx.fill()
        for side in (-1, 1):
            ctx.arc(cx + side * hr * 0.38, hy - hr * 0.12, hr * 0.09, 0, 2 * math.pi); ctx.fill()
    # name and label
    ctx.select_font_face(FONT, cairo.FONT_SLANT_NORMAL, cairo.FONT_WEIGHT_BOLD)
    for text, size, y, alpha in ((name, 46, S * 0.885, 1.0), ("ART COMING SOON", 24, S * 0.94, 0.75)):
        ctx.set_font_size(size); xb, _, tw = ctx.text_extents(text)[:3]
        ctx.move_to(cx - tw / 2 - xb, y)
        ctx.set_source_rgba(0, 0, 0, 0.6); ctx.text_path(text); ctx.set_line_width(6); ctx.stroke_preserve()
        ctx.set_source_rgba(1, 0.96, 0.88, alpha); ctx.fill()
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, hid + ".png"); surf.write_to_png(path); print("wrote", os.path.relpath(path, ROOT))


if __name__ == "__main__" and "--weapons" not in sys.argv:
    for h in (sys.argv[1:] or HEROES):
        draw(h)


# ---------- placeholder weapon icons (256x256, transparent) ----------
# id: element, weapon shape, main colour, accent colour
WEAPONS = {
    "sig_corin":   ("ember",   "censer", "#b08d57", "#ff8a3d"),
    "sig_kesh":    ("solar",   "darts",  "#6b6f78", "#d9a441"),
    "sig_thane":   ("verdant", "shield", "#6b4f2e", "#5f8f3e"),
    "sig_lumen":   ("arcane",  "lyre",   "#c9a64a", "#c9b8ff"),
    "sig_garrick": ("ember",   "hammer", "#4a4a4f", "#ff6a3d"),
}
WOUT = os.path.join(ROOT, "Assets/Aetherweave/Art/Weapons")


def draw_weapon(wid):
    el, shape, main, acc = WEAPONS[wid]
    S = 256
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S)
    ctx = cairo.Context(surf)
    er, eg, eb = [c / 255 for c in ELEMENT[el]]
    g = cairo.RadialGradient(S / 2, S / 2, 10, S / 2, S / 2, S * 0.48)
    g.add_color_stop_rgba(0, er, eg, eb, 0.55); g.add_color_stop_rgba(1, er, eg, eb, 0)
    ctx.set_source(g); ctx.paint()
    m, a = hexrgb(main), hexrgb(acc)
    ctx.set_line_join(cairo.LINE_JOIN_ROUND); ctx.set_line_cap(cairo.LINE_CAP_ROUND)
    outline = lambda: (ctx.set_source_rgba(0.05, 0.04, 0.04, 0.85), ctx.set_line_width(6), ctx.stroke_preserve())
    if shape == "shield":
        ctx.move_to(128, 34); ctx.curve_to(170, 52, 200, 52, 206, 60); ctx.curve_to(206, 150, 170, 200, 128, 224)
        ctx.curve_to(86, 200, 50, 150, 50, 60); ctx.curve_to(56, 52, 86, 52, 128, 34); ctx.close_path()
        outline(); ctx.set_source_rgb(*m); ctx.fill()
        ctx.set_source_rgb(*a)
        for dx, dy in ((-24, -10), (20, 8), (-6, 40), (26, -34)):
            ctx.save(); ctx.translate(128 + dx, 120 + dy); ctx.scale(14, 8); ctx.arc(0, 0, 1, 0, 2 * math.pi); ctx.restore(); ctx.fill()
    elif shape == "hammer":
        ctx.save(); ctx.translate(128, 128); ctx.rotate(-0.6)
        ctx.rectangle(-9, -20, 18, 120); outline(); ctx.set_source_rgb(0.45, 0.3, 0.18); ctx.fill()
        ctx.rectangle(-52, -78, 104, 58); outline(); ctx.set_source_rgb(*m); ctx.fill()
        ctx.rectangle(-52, -78, 104, 10); ctx.set_source_rgb(*a); ctx.fill(); ctx.restore()
    elif shape == "lyre":
        ctx.move_to(78, 60); ctx.curve_to(50, 120, 80, 200, 128, 210); ctx.curve_to(176, 200, 206, 120, 178, 60)
        ctx.set_line_width(22); ctx.set_source_rgba(0.05, 0.04, 0.04, 0.85); ctx.stroke_preserve(); ctx.set_line_width(14); ctx.set_source_rgb(*m); ctx.stroke()
        ctx.move_to(70, 66); ctx.line_to(186, 66); ctx.set_line_width(12); ctx.stroke()
        ctx.set_source_rgb(*a); ctx.set_line_width(3)
        for x in (104, 120, 136, 152):
            ctx.move_to(x, 70); ctx.line_to(x, 196); ctx.stroke()
    elif shape == "censer":
        ctx.move_to(128, 24); ctx.line_to(128, 92); ctx.set_line_width(5); ctx.set_source_rgb(*m); ctx.stroke()
        ctx.arc(128, 150, 54, math.pi * 0.05, math.pi * 0.95); ctx.close_path()
        outline(); ctx.set_source_rgb(*m); ctx.fill()
        ctx.move_to(74, 150); ctx.curve_to(80, 96, 176, 96, 182, 150); ctx.close_path(); outline(); ctx.set_source_rgb(*[c * 0.8 for c in m]); ctx.fill()
        ctx.set_source_rgb(*a)
        for x, y, r in ((110, 128, 7), (140, 122, 6), (126, 106, 5), (150, 92, 4)):
            ctx.arc(x, y, r, 0, 2 * math.pi); ctx.fill()
    elif shape == "darts":
        for ang in (-0.45, 0, 0.45):
            ctx.save(); ctx.translate(128, 200); ctx.rotate(ang)
            ctx.move_to(0, -170); ctx.line_to(9, -130); ctx.line_to(4, -130); ctx.line_to(4, -20); ctx.line_to(-4, -20); ctx.line_to(-4, -130); ctx.line_to(-9, -130); ctx.close_path()
            outline(); ctx.set_source_rgb(*m); ctx.fill()
            ctx.move_to(-10, -20); ctx.line_to(10, -20); ctx.line_to(0, 0); ctx.close_path(); ctx.set_source_rgb(*a); ctx.fill(); ctx.restore()
    path = os.path.join(WOUT, "wpn_" + wid + ".png"); surf.write_to_png(path); print("wrote", os.path.relpath(path, ROOT))


if __name__ == "__main__" and "--weapons" in sys.argv:
    for w in WEAPONS:
        draw_weapon(w)
