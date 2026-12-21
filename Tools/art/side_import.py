"""Imports the owner's side-profile pack (one 1920x1920 sheet per hero, <firstname>_profiles_fullbody-and-busts.webp, a 2x2
grid on white: top = full body facing left / right, bottom = bust facing left / right) into
Resources/Sides/<hero id>_{full,bust}_{l,r}.png, cut out and trimmed. "l" faces the screen's left, "r" its right.
Full bodies are scaled to 900 px tall at most, busts to 640 px.

Usage: python3 Tools/art/side_import.py <pack folder> [preview.jpg]
"""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import costume_import as ci

ROOT = ci.ROOT
OUT = os.path.join(ROOT, "Assets/Aetherweave/Resources/Sides")
IDS = {"linden": "rowan"}   # file name -> game id


def fit(im, h):
    if im.height <= h: return im
    return im.resize((max(1, round(im.width * h / im.height)), h), Image.LANCZOS)


def gap(content, lo, hi):
    """The emptiest line between lo and hi (fractions), where two figures meet."""
    n = len(content)
    a, b = int(n * lo), int(n * hi)
    sm = np.convolve(content, np.ones(9) / 9, mode="same")
    return a + int(np.argmin(sm[a:b]))


def main_figure(im):
    """Keeps the figure and drops stray bits (a neighbour's foot or tail tip that crossed into this cell)."""
    a = np.array(im)
    solid = a[..., 3] > 40
    lab, n = ndimage.label(solid)
    if n <= 1: return im
    size = ndimage.sum(solid, lab, np.arange(1, n + 1))
    keep = np.arange(1, n + 1)[size >= size.max() * 0.15]
    mask = np.isin(lab, keep)
    mask = ndimage.binary_dilation(mask, iterations=3)   # keep the soft edge
    a[..., 3] = np.where(mask, a[..., 3], 0)
    out = Image.fromarray(a, "RGBA")
    return out.crop(out.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox())


def main():
    src = sys.argv[1]
    preview = sys.argv[2] if len(sys.argv) > 2 else None
    os.makedirs(OUT, exist_ok=True)
    done = []
    for f in sorted(os.listdir(src)):
        if not f.endswith("_profiles_fullbody-and-busts.webp"): continue
        name = f.split("_")[0]
        hid = IDS.get(name, name)
        sheet = Image.open(os.path.join(src, f)).convert("RGB")
        w, h = sheet.size
        arr = np.array(sheet).astype(np.int16)
        ink = (arr.min(2) < 230) | ((arr.max(2) - arr.min(2)) > 20)
        ys = gap(ink.sum(1), 0.40, 0.62)                       # between the full bodies and the busts
        xt = gap(ink[:ys].sum(0), 0.35, 0.65)                  # between the two full bodies
        xb = gap(ink[ys:].sum(0), 0.35, 0.65)                  # between the two busts
        panels = {"full_l": (0, 0, xt, ys), "full_r": (xt, 0, w, ys), "bust_l": (0, ys, xb, h), "bust_r": (xb, ys, w, h)}
        for key, box in panels.items():
            cut = main_figure(ci.cutout(sheet.crop(box)))
            cut = fit(cut, 900 if key.startswith("full") else 640)
            cut.save(os.path.join(OUT, "%s_%s.png" % (hid, key)), optimize=False)
            done.append((hid, key, cut))
        print(hid, "ok")
    if preview:
        cols = 8
        thumbs = [d[2].copy() for d in done if d[1] in ("full_l", "bust_r")]
        for t in thumbs: t.thumbnail((140, 180))
        rows = (len(thumbs) + cols - 1) // cols
        sheet = Image.new("RGB", (cols * 150, rows * 190), (40, 34, 30))
        for i, t in enumerate(thumbs):
            sheet.paste(t, ((i % cols) * 150 + (150 - t.width) // 2, (i // cols) * 190 + (190 - t.height) // 2), t)
        sheet.save(preview, quality=85)


if __name__ == "__main__":
    main()
