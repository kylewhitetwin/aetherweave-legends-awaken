"""Paints the prints heroes leave on the wall when they join (Resources/Mural/print_<id>.png, MuralReveal.cs): 512 x 512, white with
worn patches, coloured in the game. python3 Tools/art/paw_print.py <id> [...]   Needs cairocffi, numpy and opencv."""
import cairocffi as cairo, numpy as np, cv2, math, sys, os
N = 512


def finger(c, x, y, a, length, w0, w1, claw=0):
    """A finger from its root, turned a degrees, w0 wide at the root and w1 at the tip, with a claw if it has one."""
    c.save(); c.translate(x, y); c.rotate(math.radians(a))
    c.move_to(-w0, 0); c.curve_to(-w0 * 1.05, -length * .4, -w1, -length * .7, -w1, -length); c.arc(0, -length, w1, math.pi, 2 * math.pi)
    c.curve_to(w1, -length * .7, w0 * 1.05, -length * .4, w0, 0); c.arc(0, 0, w0, 0, math.pi); c.fill()
    if claw:
        t = -length - w1 * .75; c.move_to(-w1 * .5, t); c.curve_to(-w1 * .5, t - claw * .5, 0, t - claw * .8, w1 * .25, t - claw)
        c.curve_to(w1 * .4, t - claw * .6, w1 * .6, t - claw * .4, w1 * .5, t); c.fill()
    c.restore()


def blob(c, x, y, rx, ry, a=0):
    c.save(); c.translate(x, y); c.rotate(math.radians(a)); c.scale(rx, ry); c.arc(0, 0, 1, 0, 2 * math.pi); c.restore(); c.fill()


def tzayul(c):   # a quetzal's hand: three long scaly fingers, a thumb and hooked talons
    blob(c, 262, 356, 62, 58)
    for x, y, a, l in ((222, 322, -30, 138), (262, 306, 0, 160), (302, 322, 28, 138)): finger(c, x, y, a, l, 21, 14, 48)
    finger(c, 214, 380, -78, 92, 20, 14, 40)


def ollin(c):   # an axolotl's hand: four short round fingers, no claws
    blob(c, 256, 350, 78, 68)
    for x, y, a, l, w in ((196, 316, -42, 78, 25), (234, 292, -13, 104, 26), (280, 292, 14, 104, 26), (318, 318, 44, 76, 25)): finger(c, x, y, a, l, w - 3, w + 2)


def cat(c, pad=1.0, toe=1.0):   # a big cat's paw: a three-lobed pad and four round toes, claws in
    c.move_to(256, 262); c.curve_to(330, 262, 372, 330, 372, 384); c.curve_to(372, 432, 320, 436, 300, 418); c.curve_to(280, 436, 232, 436, 212, 418)
    c.curve_to(192, 436, 140, 432, 140, 384); c.curve_to(140, 330, 182, 262, 256, 262); c.fill()
    for x, y, a in ((132, 262, -22), (206, 186, -8), (306, 186, 8), (380, 262, 22)): blob(c, x, y, 38 * toe, 54 * toe, a)


def xico(c):   # an ocelot's paw, with an old cut across the pad
    cat(c); c.set_operator(cairo.OPERATOR_CLEAR); c.set_line_width(7); c.set_line_cap(cairo.LINE_CAP_ROUND); c.move_to(214, 404); c.curve_to(222, 372, 262, 352, 268, 300); c.stroke(); c.set_operator(cairo.OPERATOR_OVER)


def breno(c):   # a weasel's paw: a small pad, five toes in a fan, short sharp claws
    blob(c, 256, 352, 66, 52); blob(c, 214, 372, 30, 30); blob(c, 298, 372, 30, 30)
    for x, y, a, l in ((186, 330, -52, 34), (214, 288, -24, 42), (256, 272, 0, 46), (298, 288, 24, 42), (326, 330, 52, 34)): finger(c, x, y, a, l, 19, 17, 32)


def tavi(c):   # a mouse's paw: tiny, four thin toes and a dot of a thumb
    blob(c, 256, 348, 50, 44)
    for x, y, a, l in ((212, 312, -36, 74), (240, 294, -11, 92), (274, 294, 11, 92), (302, 312, 36, 74)): finger(c, x, y, a, l, 11, 13, 14)
    blob(c, 196, 362, 15, 15)


def nilo(c):   # a gecko's hand: five toes with wide round tips
    blob(c, 256, 340, 50, 46)
    for x, y, a, l in ((214, 332, -76, 92), (222, 306, -38, 118), (256, 296, 0, 126), (290, 306, 38, 118), (298, 332, 76, 92)):
        finger(c, x, y, a, l, 13, 11); r = math.radians(a); blob(c, x + math.sin(r) * (l + 6), y - math.cos(r) * (l + 6), 30, 24, a)


def pizo(c):   # a coati's paw: a long narrow sole, five toes close together, very long digging claws
    c.move_to(200, 330); c.curve_to(200, 296, 312, 296, 312, 330); c.curve_to(318, 384, 296, 440, 256, 440); c.curve_to(216, 440, 194, 384, 200, 330); c.fill()
    for x, y, a, l in ((198, 312, -26, 40), (226, 294, -11, 54), (256, 288, 0, 58), (286, 294, 11, 54), (314, 312, 26, 40)): finger(c, x, y, a, l, 14, 14, 66)


def marrek(c):   # an otter's paw: five round toes in a wide fan, with the web between them
    P = ((186, 342, -64, 62), (212, 304, -33, 86), (256, 290, 0, 94), (300, 304, 33, 86), (326, 342, 64, 62)); tip = [(x + math.sin(math.radians(a)) * l * .8, y - math.cos(math.radians(a)) * l * .8) for x, y, a, l in P]
    c.push_group(); c.move_to(256, 380); c.line_to(*tip[0])
    for p, q in zip(tip, tip[1:]): c.curve_to((p[0] * 2 + 256) / 3, (p[1] * 2 + 360) / 3, (q[0] * 2 + 256) / 3, (q[1] * 2 + 360) / 3, *q)
    c.close_path(); c.fill(); c.pop_group_to_source(); c.paint_with_alpha(.42); c.set_source_rgba(1, 1, 1, 1)
    blob(c, 256, 366, 74, 58)
    for x, y, a, l in P: finger(c, x, y, a, l, 17, 21, 16)


def finn(c):   # a shark's hand: a broad smooth palm, four thick fingers held close and a thumb, no claws
    c.move_to(176, 300); c.curve_to(190, 268, 322, 268, 336, 300); c.curve_to(350, 380, 330, 440, 256, 442); c.curve_to(182, 440, 162, 380, 176, 300); c.fill()
    for x, y, a, l in ((200, 296, -15, 116), (238, 286, -5, 142), (276, 286, 5, 138), (312, 296, 15, 108)): finger(c, x, y, a, l, 22, 13)
    finger(c, 184, 372, -58, 92, 24, 15)


def lanu(c):   # an opossum's hand: small, five thin fingers spread like a star, the thumb far out to one side
    blob(c, 256, 340, 52, 46); blob(c, 226, 366, 24, 22); blob(c, 288, 366, 24, 22)
    for x, y, a, l in ((220, 316, -48, 84), (240, 300, -17, 102), (270, 298, 13, 104), (292, 314, 43, 88)): finger(c, x, y, a, l, 11, 13, 18)
    finger(c, 294, 360, 108, 82, 15, 17)


def jasper(c):   # a raccoon's hand: a small palm and five long thin fingers, almost like a person's
    blob(c, 256, 356, 58, 56); blob(c, 222, 388, 26, 24); blob(c, 290, 388, 26, 24)
    for x, y, a, l in ((206, 342, -50, 88), (226, 318, -22, 118), (256, 308, 0, 128), (286, 318, 22, 118), (306, 342, 50, 88)): finger(c, x, y, a, l, 12, 12, 24)


def kusi(c):   # a llama's foot: two long soft pads, side by side, with a blunt nail on each
    for s in (-1, 1):
        x = 256 + s * 48; c.move_to(x - s * 38, 400); c.curve_to(x - s * 44, 320, x - s * 30, 220, x + s * 4, 176); c.curve_to(x + s * 40, 210, x + s * 58, 320, x + s * 40, 396)
        c.curve_to(x + s * 26, 430, x - s * 30, 430, x - s * 38, 400); c.fill(); blob(c, x + s * 2, 172, 17, 26, s * 6)


def kael(c):   # a tiger's paw: the big cat's, broad and heavy, with the burns from the village across the pad
    cat(c, toe=1.12); c.set_operator(cairo.OPERATOR_CLEAR); c.set_line_cap(cairo.LINE_CAP_ROUND)
    for w, x0, y0, x1, y1, x2, y2 in ((13, 172, 366, 236, 336, 300, 350), (9, 206, 398, 262, 376, 336, 392), (6, 236, 300, 266, 292, 296, 304)):
        c.set_line_width(w); c.move_to(x0, y0); c.curve_to(x0 + 20, y0 - 14, x1, y1, x2, y2); c.stroke()
    c.set_operator(cairo.OPERATOR_OVER)


def noct(c):   # a hare's paw: long and narrow, four slim toes close together, fine claws, worn at the fingertips by the strings
    blob(c, 256, 372, 46, 74); blob(c, 256, 316, 52, 40)
    for x, y, a, l in ((218, 300, -22, 78), (242, 284, -7, 104), (270, 284, 7, 104), (294, 300, 22, 78)): finger(c, x, y, a, l, 17, 15, 30)


def hildergrant(c):   # a fox's paw: neat and narrow, a small three-cornered pad, four toes, short claws
    c.move_to(256, 300); c.curve_to(306, 306, 330, 356, 326, 388); c.curve_to(316, 408, 282, 398, 256, 398); c.curve_to(230, 398, 196, 408, 186, 388); c.curve_to(182, 356, 206, 306, 256, 300); c.fill()
    for x, y, a in ((166, 282, -20), (222, 216, -6), (290, 216, 6), (346, 282, 20)): finger(c, x, y + 26, a, 34, 26, 22, 30)


def elden(c):   # an owl's foot: three long toes spread forward, one short toe back, hooked talons
    blob(c, 256, 300, 50, 46)
    for x, y, a, l in ((224, 278, -44, 124), (256, 262, 0, 142), (288, 278, 44, 124), (256, 336, 180, 74)): finger(c, x, y, a, l, 27, 21, 58)


def dog(c, pad=1.0, toe=1.0, claw=30):   # a wolf's paw: a rounded three-cornered pad and four toes, claws out
    c.save(); c.translate(256, 356); c.scale(pad, pad); c.move_to(0, -62); c.curve_to(58, -58, 88, 4, 84, 42); c.curve_to(74, 66, 28, 54, 0, 54); c.curve_to(-28, 54, -74, 66, -84, 42); c.curve_to(-88, 4, -58, -58, 0, -62); c.fill(); c.restore()
    for x, y, a in ((150, 292, -20), (214, 226, -6), (298, 226, 6), (362, 292, 20)): finger(c, x, y, a, 32 * toe, 30 * toe, 26 * toe, claw)


def garrick(c):   # a lion's paw: broad, with the pocks a forge leaves across the pad
    cat(c, toe=1.06); c.set_operator(cairo.OPERATOR_CLEAR)
    for x, y, r in ((206, 344, 9), (238, 392, 6), (284, 330, 7), (318, 372, 10), (262, 364, 5), (190, 392, 5), (206, 178, 7), (376, 270, 6)): blob(c, x, y, r, r)
    c.set_operator(cairo.OPERATOR_OVER)


def griff(c):   # an African wild dog's paw: long and lean, the two middle toes joined at the base
    dog(c, .84, .86, 38); blob(c, 256, 246, 34, 14)


def bartholomew(c):   # a grey wolf's paw: big and square
    dog(c, 1.12, 1.1, 34)


def ishan(c):   # an arctic fox's paw: small and round, the fur showing between the toes
    dog(c, .72, .74, 20)
    for x, y, a in ((196, 330, -40), (232, 286, -14), (280, 286, 14), (316, 330, 40)): blob(c, x, y, 7, 15, a)


def ari(c):   # a giant otter's hand: as wide as a paddle, five toes with the web spread between them
    c.save(); c.translate(256, 300); c.scale(1.34, 1.34); c.translate(-256, -318); marrek(c); c.restore()


def paint(hero, out):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, N, N); c = cairo.Context(s); c.set_source_rgba(1, 1, 1, 1); globals()[hero](c)
    a = np.frombuffer(bytes(s.get_data()), np.uint8).reshape(N, N, 4)[:, :, 3].astype(np.float32) / 255
    r = np.random.default_rng(sum(map(ord, hero)))
    noise = lambda k: cv2.resize(r.random((k, k), dtype=np.float32), (N, N), interpolation=cv2.INTER_CUBIC)
    yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
    a = cv2.remap(a, xx + (noise(60) - .5) * 5, yy + (noise(60) - .5) * 5, cv2.INTER_LINEAR)
    n = noise(11) * .5 + noise(30) * .3 + noise(90) * .2
    body = np.clip(1.2 - np.clip((n - .46) * 2.6, 0, 1), .5, 1); worn = np.ones((N, N), np.float32)
    for _ in range(620):
        x, y = r.integers(0, N, 2); t = r.random() * math.pi; l = int(r.integers(1, 6))
        cv2.line(worn, (int(x), int(y)), (int(x + l * math.cos(t)), int(y + l * math.sin(t))), .2, int(r.integers(1, 3)), cv2.LINE_AA)
    o = np.full((N, N, 4), 255, np.uint8); o[:, :, 3] = (np.clip(a * body * worn, 0, 1) * 255).astype(np.uint8); cv2.imwrite(out, o)


if __name__ == "__main__":
    d = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Aetherweave", "Resources", "Mural")
    for h in sys.argv[1:]: paint(h, os.path.join(d, "print_%s.png" % h))
