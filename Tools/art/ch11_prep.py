#!/usr/bin/env python3
"""Muse's Chapter XI paintings (29 Dec 2026) into the game: the ten backgrounds as JPEGs, cg_21 as it came. Mends two things:
the clinic street's garlic (Old World) becomes chilli strings, and `aqueduct_gap` is the hill before Reyn's repair (no planks).
Night versions for the aqueduct (the ambush) and the broken Sun Chamber (11-30).   python3 Tools/art/ch11_prep.py <unzipped folder>"""
import cv2, numpy as np, os, shutil, sys
SRC = sys.argv[1]; R = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Aetherweave/")
def rd(n): return cv2.imread(os.path.join(SRC, "bg_" + n + ".png"))
def wr(n, a): cv2.imwrite(R + "Art/Backgrounds/bg_" + n + ".jpg", np.clip(a, 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 93])

def clinic(a):
    ox, oy = 0, 360                      # marks were read off a crop at twice the size
    def box(x0, y0, x1, y1): return ox + x0//2, oy + y0//2, ox + x1//2, oy + y1//2
    b = a.copy(); m = np.zeros(a.shape[:2], np.uint8)
    for q in ([(355, 92), (395, 92), (436, 200), (432, 380), (405, 556), (350, 556), (318, 420), (320, 200)],
              [(655, 190), (722, 190), (738, 330), (738, 575), (690, 590), (608, 580), (630, 330)]):
        cv2.fillPoly(m, [np.array([(ox + x//2, oy + y//2) for x, y in q], np.int32)], 255)
    b = cv2.inpaint(b, m, 7, cv2.INPAINT_TELEA)
    n = np.random.default_rng(3).normal(0, 3.0, a.shape[:2]); n = cv2.GaussianBlur(n, (0, 0), 1.1)[..., None] * 2
    k = cv2.GaussianBlur(m, (0, 0), 3)[..., None] / 255.0
    b = np.clip(b + n * k, 0, 255).astype(np.uint8)
    # the left chilli string, laid where each garlic string hung
    x0, y0, x1, y1 = box(112, 60, 266, 520); s = a[y0:y1, x0:x1]
    hsv = cv2.cvtColor(s, cv2.COLOR_BGR2HSV); red = (((hsv[..., 0] < 7) | (hsv[..., 0] > 172)) & (hsv[..., 1] > 165)).astype(np.uint8) * 255
    red = cv2.morphologyEx(red, cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8)); red = cv2.morphologyEx(red, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
    c, lab, st, _ = cv2.connectedComponentsWithStats(red); red = np.where(lab == 1 + st[1:, 4].argmax(), 255, 0).astype(np.uint8)
    al = cv2.GaussianBlur(red, (0, 0), 0.8)[..., None] / 255.0
    for cx, ty, w, flip, br in ((377, 130, .84, True, .95), (680, 200, .84, False, 1.0)):
        p = s[:, ::-1] if flip else s; q = al[:, ::-1] if flip else al
        W, H = int(s.shape[1] * w), int(s.shape[0] * w); p = cv2.resize(p, (W, H), interpolation=cv2.INTER_AREA); q = cv2.resize(q, (W, H))[..., None]
        X, Y = ox + cx//2 - W//2, oy + ty//2
        sh = cv2.GaussianBlur(q[..., 0], (0, 0), 5)[..., None] * .35
        t = b[Y:Y+H, X:X+W].astype(np.float32) * (1 - sh); b[Y:Y+H, X:X+W] = (t * (1 - q) + p * br * q).astype(np.uint8)
    # two scraps at the post and the edge: dried chilli red
    for r in ((1212, 205, 1302, 445), (0, 265, 40, 395)):
        x0, y0, x1, y1 = box(*r); p = b[y0:y1, x0:x1].astype(np.float32); g = p.mean(2, keepdims=True)
        pale = np.clip((p[..., 1:2] - p[..., 2:3] * .42) / 10, 0, 1); pale = cv2.GaussianBlur(pale, (0, 0), 1.5)[..., None]
        edge = np.zeros(p.shape[:2], np.float32); edge[4:-4, 0 if r[0] == 0 else 4:-4] = 1; pale = pale * cv2.GaussianBlur(edge, (0, 0), 2)[..., None]
        b[y0:y1, x0:x1] = np.clip(p * (1 - pale) + g * np.array([.22, .26, 1.0], np.float32) * pale, 0, 255).astype(np.uint8)
    return b

def gap(a):
    """the planks out: sky meets the haze over the far hills"""
    q = [(112, 190), (165, 172), (222, 172), (255, 136), (485, 142), (700, 184), (950, 228), (1100, 248), (1200, 305), (1150, 338), (1085, 375), (1050, 410), (900, 395), (735, 385), (560, 326), (250, 256), (208, 284), (150, 262)]
    m = np.zeros(a.shape[:2], np.uint8); cv2.fillPoly(m, [np.array([(1000 + x//2, 560 + y//2) for x, y in q], np.int32)], 255)
    f = a.astype(np.float32); o = f.copy(); sm = cv2.GaussianBlur(f, (0, 0), 3)
    for x in range(1050, 1605):
        ys = np.flatnonzero(m[:, x])
        if len(ys) == 0: continue
        t, u = ys[0] - 4, ys[-1] + 5; k = np.linspace(0, 1, u - t + 1)[:, None]; k = k * k * (3 - 2 * k)
        o[t:u+1, x] = sm[t, x] * (1 - k) + sm[u, x] * k
    s = cv2.GaussianBlur(o, (0, 0), sigmaX=16, sigmaY=3); k = cv2.GaussianBlur(cv2.erode(m, np.ones((5, 5), np.uint8)), (0, 0), 3)[..., None] / 255.0
    # a breath of the sky's own brushwork, so it isn't flat
    tex = f[470:470+240, 1050:1605] - cv2.GaussianBlur(f[470:470+240, 1050:1605], (0, 0), 10); T = np.zeros_like(f); T[600:840, 1050:1605] = tex
    hard = (m > 0)[..., None]; base = np.where(hard, s, f)
    return base * (1 - k) + (s + T * .55) * k

def night(a, keep=.62):
    f = a.astype(np.float32) / 255; g = cv2.cvtColor(f, cv2.COLOR_BGR2GRAY)[..., None]
    n = (.45 * f + .55 * g) ** 1.18 * np.array([.62, .42, .32], np.float32)
    warm = ((f[..., 2:3] > .78) & (f[..., 0:1] < .42)).astype(np.float32); warm = cv2.GaussianBlur(warm, (0, 0), 3)[..., None]
    return n, warm, f

if __name__ == "__main__":
    for n in ("archive_night", "causeway_siege", "city_wall_night", "great_plaza_basin", "aqueduct_hill", "hill_road", "house_of_wood", "last_bridge", "sun_chamber_broken"): wr(n, rd(n))
    wr("clinic_street", clinic(rd("clinic_street")))
    a = rd("aqueduct_hill"); wr("aqueduct_gap", gap(a))
    n, w, f = night(a); H = a.shape[0]; low = np.clip((np.arange(H) / H - .50) / .06, 0, 1)[:, None, None]   # the city's lights and fire bowls burn on, the sunset doesn't
    wr("aqueduct_night", (n * 1.45 * (1 - w * low) + f * .85 * w * low) * 255)
    n, w, f = night(rd("sun_chamber_broken")); wr("sun_chamber_night", n * 2.1 * 255)
    shutil.copy(os.path.join(SRC, "cg_21_city_from_the_temple.png"), R + "Resources/Story/Pictures/")
