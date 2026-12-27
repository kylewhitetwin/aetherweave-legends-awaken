"""Full-body story poses by feeling (Tezca, 27 Dec; Tochin, Mazatl and Tlachi the same day; Xico, Mateo, Bram, Reyn,
Kanek and Tzayul after them): clears white gaps and floor
patches, then puts every pose of a hero in the same window, so he keeps his size and place on the story stage when his
feeling changes.
  <src>/<id>_<emotion>.png (1136x2032, transparent) -> Art/FullBody/<id>_<emotion>.png
  and, for feelings with no bust yet, Art/Expressions/<id>_<emotion>.png (head and shoulders, for the text box).
  Muse's files for Mazatl are named linden_*: ALIAS turns them into rowan_*.
Usage: python3 Tools/art/fullbody_emotions.py <source folder>"""
import os, sys, glob
import cv2, numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from chibi_import import cut_holes
ART = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets/Aetherweave/Art")
ALIAS = {"linden": "rowan"}
HOLES = {
    "tezca_frightened": [(754,495),(676,559),(950,1324),(907,1464),(835,1629),(654,1626)],
    "tezca_grieving": [(927,1598)],
    "tezca_prince_angry": [(919,1175),(274,1166),(772,1257)],
    "tezca_prince_awe": [(297,1154)],
    "tezca_prince_confused": [(312,1208)],
    "tezca_prince_determined": [(677,1154)],
    "tezca_prince_embarrassed": [(344,617),(296,634),(360,644)],
    "tezca_prince_frightened": [(847,1356)],
    "tezca_prince_grieving": [(568,1661)],
    "tezca_prince_happy": [(273,520),(942,1044),(746,1141),(738,1228)],
    "tezca_prince_neutral": [(674,1107),(348,1120)],
    "tezca_prince_sad": [(557,1637)],
    # Tochin, Mazatl and Tlachi: white between arm and body, ear and shoulder, the legs, fingers, antlers; not eye highlights
    "hector_angry": [(756,1028)],
    "hector_awe": [(746,1009),(324,1074)],
    "hector_confused": [(418,581),(344,1009),(742,1035)],
    "hector_determined": [(735,1005),(1107,1445)],
    "hector_embarrassed": [(431,578),(369,586),(347,1014),(746,1040)],
    "hector_frightened": [(389,946)],
    "hector_grieving": [(730,929),(342,1171),(331,1231),(571,1718)],
    "hector_happy": [(82,472),(369,1015),(753,1040)],
    "hector_neutral": [(729,1014),(281,1240)],
    "hector_sad": [(739,966)],
    "hector_serious": [(655,952),(227,1071),(224,1167)],
    "hector_surprised": [(145,673),(129,699),(385,974)],
    "hector_yelling": [(419,998)],
    "pip_angry": [(674,298),(430,949),(747,982)],
    "pip_awe": [(658,528),(681,966),(344,1151)],
    "pip_confused": [(445,616),(275,759),(270,772),(691,986)],
    "pip_determined": [(345,923),(721,974)],
    "pip_embarrassed": [(311,483),(407,611),(690,980)],
    "pip_frightened": [(678,539),(478,574),(287,745)],
    "pip_grieving": [(656,575),(465,616),(429,667),(688,974)],
    "pip_happy": [(261,501),(330,914),(409,926),(707,977)],
    "pip_neutral": [(675,548),(482,573),(366,918),(694,975),(662,997)],
    "pip_sad": [(651,553),(448,599),(397,690),(353,949),(687,980)],
    "pip_serious": [(659,554),(466,579),(683,982),(651,1000),(349,1166)],
    "pip_surprised": [(245,1219)],
    "pip_teary": [(680,562),(683,992),(558,1548)],
    "pip_yelling": [(351,616),(801,1307)],
    "rowan_angry": [(407,239)],
    "rowan_confused": [(356,314)],
    "rowan_embarrassed": [(1047,1111)],
    "rowan_frightened": [(446,284),(396,348)],
    "rowan_happy": [(457,221),(144,535),(98,548)],
    "rowan_neutral": [(460,199),(327,1225)],
    "rowan_sad": [(402,1282)],
    "rowan_serious": [(465,196),(349,1117),(342,1204)],
    "rowan_surprised": [(576,274)],
    "rowan_teary": [(475,219)],
    "rowan_yelling": [(371,355)],
    # Mateo and Kanek (27 Dec): listed one by one, because their white shirt, beads, belt rings and eyes must stay
    "kael_confused": [(339,332)], "kael_embarrassed": [(708,1018)], "kael_grieving": [(833,1053)], "kael_happy": [(877,144)],
    "marrek_angry": [(497,418),(459,817)], "marrek_awe": [(434,465),(245,613),(263,969)],
    "marrek_confused": [(560,282),(489,504),(821,595),(270,821)], "marrek_determined": [(881,1073),(354,1347)],
    "marrek_embarrassed": [(531,395)], "marrek_frightened": [(434,418),(238,964)], "marrek_grieving": [(249,950)],
    "marrek_happy": [(253,965),(254,1399)], "marrek_neutral": [(308,955)], "marrek_sad": [(512,388),(267,974)],
    "marrek_serious": [(511,412)], "marrek_surprised": [(239,967)], "marrek_teary": [(359,958)], "marrek_yelling": [(230,961)],
}
# Xico, Bram, Reyn and Tzayul (27 Dec): every pure-white pocket of at least this many pixels that does not touch the
# clear background is a gap the keyer missed (between fingers, arrows, tail feathers, arm and body); none of them has
# white of his own that size (their eye highlights are smaller). Checked by eye on a contact sheet.
AUTO_HOLES = {"xico": 40, "bram": 40, "reyn": 40, "tzayul": 40}
FLOOR = {"tezca_prince_determined": 1690, "tezca_prince_yelling": 1690, "tezca_prince_surprised": 1690}   # floor patches lie below this row
# warm off-white gaps the near-white fill above misses (between Mazatl's antler and his hair...): a looser fill from each point
PALE_GAPS = {
    "rowan_determined": [(390,255)], "rowan_sad": [(427,315)], "rowan_surprised": [(568,292)],
    "hector_angry": [(692,374)], "hector_sad": [(320,1275),(779,1514)], "hector_serious": [(663,895),(694,1436)],
}
# every pose of these heroes: pale floor shadows joined to the clear background in the bottom 230 rows, and thin white
# rims along the edge. Tochin's feet are cream-white, as pale as the shadows: there the pale area must sit below his
# outline (r: the dark outline is widened by r pixels, so a gap in it doesn't let the fill into his toes) and below
# the lowest bit of him in its column.
FLOOR_ALL = {"pip": dict(r=3, below=True), "rowan": dict(r=0, below=False), "hector": dict(r=0, below=False),
             "xico": dict(r=0, below=False), "kael": dict(r=0, below=False), "bram": dict(r=0, below=False),
             "reyn": dict(r=0, below=False), "marrek": dict(r=0, below=False), "tzayul": dict(r=0, below=False)}
# Muse drew a few poses smaller or higher than the rest: scale, then dx, dy, so he stands the size of his neutral pose
# with his feet on its line (the scale from matching the clothes to the neutral pose, by SIFT)
FIT = {"pip_grieving": (1.071, -40, -54), "pip_surprised": (1.056, -16, -81),
       "rowan_awe": (1, 0, -16), "rowan_determined": (1, 0, 16), "rowan_frightened": (1.043, -50, -11),
       "rowan_sad": (1.062, -96, -96), "rowan_serious": (1.039, -24, -92), "rowan_surprised": (1.06, -79, -66),
       "rowan_yelling": (1, 0, 52),
       "hector_determined": (1, 0, 22), "hector_grieving": (1, 0, 48), "hector_sad": (1, 0, 18),
       "hector_serious": (1.042, 49, 24), "hector_surprised": (1.165, -118, -153), "hector_yelling": (1, 0, 221),
       # 27 Dec: scaled about the feet (bottom row and the feet's middle stay)
       "xico_frightened": (0.95, 29, 100), "xico_yelling": (1.035, -19, -70), "kael_grieving": (0.965, 19, 70),
       "bram_frightened": (1.07, -43, -140), "tzayul_frightened": (0.95, 26, 100), "tzayul_surprised": (1.03, -11, -60)}
# the shared window in the source picture: left, top, right, bottom (padding on the left puts his middle near the middle)
WINDOW = {"tezca": (-60, 86, 1136, 2004), "tezca_prince": (-100, 126, 1136, 1890),
          "pip": (17, -18, 1053, 2000), "rowan": (-39, -3, 1139, 1968), "hector": (-109, 139, 1139, 2008),
          "xico": (-12, 9, 1148, 2016), "kael": (-3, 41, 1138, 2015), "bram": (-8, 229, 1143, 2003),
          "reyn": (48, 124, 1087, 1997), "marrek": (41, 250, 1095, 1999), "tzayul": (-12, 228, 1147, 2007)}
HEIGHT = 1500
# head and shoulders for the text box: the window's width, then the centre x of the head in each pose
HEAD = {
    "tezca": dict(w=690, awe=430, determined=450, frightened=420, grieving=480, teary=440, yelling=420),
    "tezca_prince": dict(w=560, awe=470, determined=470, frightened=470, grieving=500, teary=460, yelling=440),
    "pip": dict(w=700, awe=550, determined=524, frightened=531, grieving=501, teary=539, yelling=524),
    "rowan": dict(w=680, awe=621, determined=493, frightened=502, grieving=513, teary=564, yelling=522),
    "hector": dict(w=560, awe=535, determined=525, frightened=630, grieving=490, teary=510, yelling=479),
    # (x, top): the bust starts at this row, not at the top of the column (Bram's raised hands are higher than his head)
    "xico": dict(w=700, awe=600, determined=560, frightened=630, grieving=540, teary=530, yelling=570),
    "kael": dict(w=520, awe=513, determined=510, frightened=527, grieving=527, teary=510, yelling=568),
    "bram": dict(w=620, awe=591, determined=585, frightened=(600, 405), grieving=631, teary=623, yelling=616),
    "reyn": dict(w=520, awe=485, determined=455, frightened=535, grieving=470, teary=445, yelling=560),
    "marrek": dict(w=480, awe=562, determined=625, frightened=580, grieving=625, teary=640, yelling=578),
    "tzayul": dict(w=560, awe=502, determined=538, frightened=495, grieving=558, teary=492, yelling=534),
}

def floor(a, y0):
    c = a[y0:, :, :3].astype(int); al = a[y0:, :, 3]
    pale = ((c.min(2) > 150) & (c.max(2) - c.min(2) < 34) & (al > 0)) | (al <= 8)
    n, lab = cv2.connectedComponents(pale.astype(np.uint8), connectivity=4)
    seen = np.unique(lab[(al <= 8)])
    kill = np.isin(lab, seen[seen > 0])
    out = a.copy(); p = out[y0:]
    edge = (cv2.dilate(kill.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0) & ~kill
    was = (al > 8) & kill
    near = edge & (cv2.dilate(was.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0)
    p[was] = 0
    p[near, 3] = (p[near, 3] * 0.6).astype(np.uint8)
    # specks left on the floor
    n, lab, st, _ = cv2.connectedComponentsWithStats((out[..., 3] > 8).astype(np.uint8), connectivity=8)
    for k in range(1, n):
        if st[k, cv2.CC_STAT_AREA] < 400 and st[k, 1] >= y0 - 5: out[lab == k] = 0
    return out

def floor_all(a, r, below):
    """Pale floor shadows and white rims (see FLOOR_ALL)."""
    c = a[..., :3].astype(int); al = a[..., 3]; tr = al <= 8
    ys = np.nonzero(~tr)[0]; y0 = ys.max() - 230
    out = a.copy()
    # thin white rims and specks along the edge: neutral white joined to the clear background (never his warm fur)
    white = (c.min(2) > 215) & (c.max(2) - c.min(2) <= 12) & ~tr
    n, lab = cv2.connectedComponents((white | tr).astype(np.uint8), connectivity=8)
    seen = np.unique(lab[tr]); rim = np.isin(lab, seen[seen > 0]) & white
    # floor shadows: pale, unsaturated, joined to the clear background, in the bottom rows
    pale = (c.min(2) > 140) & (c.max(2) - c.min(2) < 70) & ~tr
    wall = cv2.dilate((~pale & ~tr).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * r + 1, 2 * r + 1))) > 0 if r else np.zeros_like(tr)
    reg = (pale & ~wall) | tr; reg[:y0] = False
    n, lab = cv2.connectedComponents(reg.astype(np.uint8), connectivity=4)
    seen = np.unique(lab[tr & (lab > 0)]); kill = np.isin(lab, seen[seen > 0]) & ~tr
    lim = pale.copy(); lim[:y0] = False
    for _ in range(r + 1 if r else 0): kill = (cv2.dilate(kill.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0) & lim
    if below:   # only below the lowest bit of him in each column (not the fronts of his toes)
        fig = ~tr & ~kill
        low = np.where(fig, np.arange(a.shape[0])[:, None], -1).max(0)
        kill &= np.arange(a.shape[0])[:, None] > low[None, :]
        # then the thin pale slivers left along his soles: two more passes with a narrower wall
        # (a little darker too: the shadow's tan edge along the sole)
        tan = (c.min(2) > 95) & (c.max(2) - c.min(2) < 75) & ~tr; lim = tan.copy(); lim[:y0] = False
        for _ in range(2):
            t2 = (out[..., 3] <= 8) | kill
            wall2 = cv2.dilate((~tan & ~tr).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
            reg2 = (tan & ~wall2) | t2; reg2[:y0] = False
            n, lab = cv2.connectedComponents(reg2.astype(np.uint8), connectivity=4)
            seen = np.unique(lab[t2 & (lab > 0)]); k2 = np.isin(lab, seen[seen > 0]) & tan
            for _ in range(2): k2 = (cv2.dilate(k2.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0) & lim
            fig = ~tr & ~kill & ~k2
            low = np.where(fig, np.arange(a.shape[0])[:, None], -1).max(0)
            kill |= k2 & (np.arange(a.shape[0])[:, None] > low[None, :])
    kill |= rim
    # the light halo the keyer left outside his dark outline (up to 3 px): pale pixels nearer the edge than an outline beside them
    dt = cv2.distanceTransform((~tr & ~kill).astype(np.uint8), cv2.DIST_L2, 3)
    dark = c.mean(2) < 100
    deeper = cv2.dilate(np.where(dark, dt, 0).astype(np.float32), np.ones((7, 7), np.uint8))
    kill |= (c.min(2) > 190) & (c.max(2) - c.min(2) < 40) & (dt > 0) & (dt <= 3) & (deeper > dt)
    edge = (cv2.dilate(kill.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0) & ~kill & ~tr
    out[kill] = 0
    out[edge, 3] = (out[edge, 3] * 0.6).astype(np.uint8)
    # specks left on the floor
    n, lab, st, _ = cv2.connectedComponentsWithStats((out[..., 3] > 8).astype(np.uint8), connectivity=8)
    for k in range(1, n):
        if st[k, cv2.CC_STAT_AREA] < 400 and st[k, 1] >= y0 - 5: out[lab == k] = 0
    return out

def cut_pale(a, points):
    """PALE_GAPS: the off-white region (4-connected) at each point becomes clear, with a soft edge."""
    if not points: return a
    c = a[..., :3].astype(int)
    pale = ((c.min(2) > 195) & (c.max(2) - c.min(2) < 34) & (a[..., 3] > 8)).astype(np.uint8)
    n, lab = cv2.connectedComponents(pale, connectivity=4)
    kill = np.zeros(pale.shape, bool)
    for x, y in points:
        ys, xs = np.nonzero(lab[max(0, y - 6):y + 7, max(0, x - 6):x + 7])
        if len(ys) == 0: print("  no gap at", (x, y)); continue
        k = np.argmin((ys + max(0, y - 6) - y) ** 2 + (xs + max(0, x - 6) - x) ** 2)
        m = lab == lab[ys[k] + max(0, y - 6), xs[k] + max(0, x - 6)]
        if m.sum() > 20000: print("  gap too big at", (x, y)); continue
        kill |= m
    out = a.copy()
    edge = (cv2.dilate(kill.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0) & ~kill
    out[kill] = 0; out[edge, 3] = (out[edge, 3] * 0.55).astype(np.uint8)
    return out

def auto_holes(a, mina):
    """AUTO_HOLES: the near-white pockets (as in cut_holes) of mina pixels or more that don't touch the clear background."""
    c = a[..., :3].astype(np.int16); mn, mx = c.min(-1), c.max(-1)
    pale = ((mn > 228) & (mx - mn < 18) & (a[..., 3] > 8)).astype(np.uint8)
    n, lab, st, cen = cv2.connectedComponentsWithStats(pale, connectivity=8)
    clear = cv2.dilate((a[..., 3] <= 8).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    touch = np.bincount(lab[clear], minlength=n)
    pts = []
    for k in range(1, n):
        if st[k, cv2.CC_STAT_AREA] < mina or touch[k]: continue
        ys, xs = np.nonzero(lab == k); pts.append((xs[0], ys[0]))
    return cut_holes(a, pts)

def fit(im, f):
    s, dx, dy = f
    if s != 1: im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    w = Image.new("RGBA", (1136, 2032)); w.paste(im, (dx, dy)); return w

def window(im, box):
    l, t, r, b = box
    w = Image.new("RGBA", (r - l, b - t)); w.paste(im, (-l, -t)); return w

def clean(f):
    """The pose cleaned and fitted, in the source's 1136x2032 frame: (name, hero id, emotion, picture)."""
    name = os.path.splitext(os.path.basename(f))[0]; hid, emo = name.rsplit("_", 1)
    hid = ALIAS.get(hid, hid); name = hid + "_" + emo
    a = cut_holes(np.array(Image.open(f).convert("RGBA")), HOLES.get(name, []))
    if hid in AUTO_HOLES: a = auto_holes(a, AUTO_HOLES[hid])
    a = cut_pale(a, PALE_GAPS.get(name, []))
    if name in FLOOR: a = floor(a, FLOOR[name])
    if hid in FLOOR_ALL: a = floor_all(a, **FLOOR_ALL[hid])
    im = Image.fromarray(a)
    if name in FIT: im = fit(im, FIT[name])
    return name, hid, emo, im

def main(src):
    for f in sorted(glob.glob(src + "/**/*.png", recursive=True)):
        hid = os.path.splitext(os.path.basename(f))[0].rsplit("_", 1)[0]
        if ALIAS.get(hid, hid) not in WINDOW: continue
        name, hid, emo, im = clean(f)
        w = window(im, WINDOW[hid])
        w.resize((round(w.width * HEIGHT / w.height), HEIGHT), Image.LANCZOS).save(ART + "/FullBody/" + name + ".png")
        h = HEAD[hid]
        if emo in h:
            x, t = h[emo] if isinstance(h[emo], tuple) else (h[emo], None)
            b = im.crop((x - h["w"] // 2, 0, x + h["w"] // 2, im.height)); t = b.getbbox()[1] if t is None else t
            b = b.crop((0, t, b.width, t + round(h["w"] * 1.12)))   # taller than wide: the text box shows its top square
            b.save(ART + "/Expressions/" + name + ".png")
        print(name)

if __name__ == "__main__": main(sys.argv[1])
