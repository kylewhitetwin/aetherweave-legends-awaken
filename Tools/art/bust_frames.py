"""Where each hero's head sits in his right-facing bust (Resources/Sides/<id>_bust_r.png), for the battle's party cards.
Rewrites the table in SideArt.cs; run it after adding or replacing a bust.  python3 Tools/art/bust_frames.py"""
import glob, os, re
import cv2, numpy as np
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Aetherweave")
CS = os.path.join(ROOT, "Scripts", "Runtime", "Data", "SideArt.cs")


def frame(p):
    a = cv2.imread(p, -1)[..., 3].astype(np.float32) / 255; h, w = a.shape
    top = a[:int(h * .45)]; cx = float((top.sum(0) * np.arange(w)).sum() / top.sum() / w)
    cols = np.where((a[:int(h * .55)] > .3).sum(0) > h * .015)[0]
    return round(cx, 3), round(float(cols.max() + 1) / w, 3)


if __name__ == "__main__":
    rows = []
    for p in sorted(glob.glob(os.path.join(ROOT, "Resources", "Sides", "*_bust_r.png"))):
        rows.append('{ "%s", new Vector2(%.3ff, %.3ff) }' % ((os.path.basename(p)[:-11],) + frame(p)))
    body = "".join("            " + ", ".join(rows[i:i + 4]) + ",\n" for i in range(0, len(rows), 4))
    s = open(CS, encoding="utf-8", newline="").read(); nl = "\r\n" if "\r\n" in s else "\n"
    s2 = re.sub(r"(// bust frames: start[^\n]*\n).*?([ \t]*// bust frames: end)", lambda m: m.group(1) + body.replace("\n", nl) + m.group(2), s, flags=re.S)
    assert "bust frames: start" in s2
    open(CS, "w", encoding="utf-8", newline="").write(s2); print(len(rows), "busts")
