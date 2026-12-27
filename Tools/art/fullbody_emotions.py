"""Full-body story poses by feeling (Tezca, 27 Dec): clears white gaps and floor patches, then puts every pose of a
hero in the same window, so he keeps his size and place on the story stage when his feeling changes.
  <src>/<id>_<emotion>.png (1136x2032, transparent) -> Art/FullBody/<id>_<emotion>.png
  and, for feelings with no bust yet, Art/Expressions/<id>_<emotion>.png (head and shoulders, for the text box).
Usage: python3 Tools/art/fullbody_emotions.py <source folder>"""
import os, sys, glob
import cv2, numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from chibi_import import cut_holes
ART = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets/Aetherweave/Art")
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
}
FLOOR = {"tezca_prince_determined": 1690, "tezca_prince_yelling": 1690, "tezca_prince_surprised": 1690}   # floor patches lie below this row
# the shared window in the source picture: left, top, right, bottom (padding on the left puts his middle near the middle)
WINDOW = {"tezca": (-60, 86, 1136, 2004), "tezca_prince": (-100, 126, 1136, 1890)}
HEIGHT = 1500
# head and shoulders for the text box: the window's width, then the centre x of the head in each pose
HEAD = {
    "tezca": dict(w=690, awe=430, determined=450, frightened=420, grieving=480, teary=440, yelling=420),
    "tezca_prince": dict(w=560, awe=470, determined=470, frightened=470, grieving=500, teary=460, yelling=440),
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

def window(im, box):
    l, t, r, b = box
    w = Image.new("RGBA", (r - l, b - t)); w.paste(im, (-l, -t)); return w

def main(src):
    for f in sorted(glob.glob(src + "/**/*.png", recursive=True)):
        name = os.path.splitext(os.path.basename(f))[0]; hid, emo = name.rsplit("_", 1)
        if hid not in WINDOW: continue
        a = cut_holes(np.array(Image.open(f).convert("RGBA")), HOLES.get(name, []))
        if name in FLOOR: a = floor(a, FLOOR[name])
        im = Image.fromarray(a)
        w = window(im, WINDOW[hid])
        w.resize((round(w.width * HEIGHT / w.height), HEIGHT), Image.LANCZOS).save(ART + "/FullBody/" + name + ".png")
        h = HEAD[hid]
        if emo in h:
            x = h[emo]; b = im.crop((x - h["w"] // 2, 0, x + h["w"] // 2, im.height)); t = b.getbbox()[1]
            b = b.crop((0, t, b.width, t + round(h["w"] * 1.12)))   # taller than wide: the text box shows its top square; b.save(ART + "/Expressions/" + name + ".png")
        print(name)

if __name__ == "__main__": main(sys.argv[1])
