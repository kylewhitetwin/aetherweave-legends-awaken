"""Imports the owner's full-body hero art (flat light backgrounds) into the game.

For each <name>_fullbody.(webp|png) in the source folder:
  - cuts the figure off its near-white background (flood fill from the edges, stopped by the line art)
  - writes Art/FullBody/<id>.png: the whole figure, trimmed, transparent (story stage)
  - writes Art/Portraits/<id>.png: 768x768 menu portrait, the upper half of the body (head to waist)
    on a dark backdrop with the hero's element glow (the Heroes tab and other hero menus)

Usage: python3 Tools/art/fullbody_import.py <source folder> [preview.jpg]
"""
import json, os, sys
from collections import deque
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
ART = os.path.join(ROOT, "Assets/Aetherweave/Art")
CONTENT = os.path.join(ROOT, "Assets/Aetherweave/Content/default_content.json")
ELEMENT = {"ember": (255, 106, 61), "verdant": (56, 211, 159), "tide": (61, 155, 255), "solar": (255, 201, 61), "arcane": (176, 107, 255)}
RENAME = {"linden": "rowan"}  # Linden's hero id is still rowan
S = 768
UPPER = 0.55   # the share of the figure's height shown in the portrait (head to waist)


def cutout(im):
    a = np.array(im.convert("RGB")).astype(np.int16)
    h, w, _ = a.shape
    # background: near white and grey-neutral, connected to the image edge
    light = (a.min(2) > 226) & ((a.max(2) - a.min(2)) < 18)
    bg = np.zeros((h, w), bool)
    q = deque()
    for x in range(w):
        q.append((0, x)); q.append((h - 1, x))
    for y in range(h):
        q.append((y, 0)); q.append((y, w - 1))
    while q:
        y, x = q.popleft()
        if bg[y, x] or not light[y, x]:
            continue
        bg[y, x] = True
        if y > 0: q.append((y - 1, x))
        if y < h - 1: q.append((y + 1, x))
        if x > 0: q.append((y, x - 1))
        if x < w - 1: q.append((y, x + 1))
    # enclosed gaps (between an arm and the body, inside a tail's curl): flat, pure-white pockets like the backdrop.
    # White fur is shaded, so it fails the flatness test and stays.
    from scipy import ndimage
    pocket = light & ~bg & (a.min(2) > 240)
    lab, n = ndimage.label(pocket)
    if n:
        idx = np.arange(1, n + 1)
        area = ndimage.sum(np.ones_like(lab), lab, idx)
        lum = a.mean(2).astype(np.float32)
        mean = ndimage.mean(lum, lab, idx)
        sq = ndimage.mean(lum * lum, lab, idx)
        std = np.sqrt(np.maximum(0, sq - mean * mean))
        cand = idx[(area > 1200) & (mean > 247) & (std < 3.0)]
        # a real gap is thick: it survives shrinking by 5 px (a sword's shine or a cheek highlight doesn't)
        core = ndimage.binary_erosion(np.isin(lab, cand), iterations=5)
        thick = np.unique(lab[core])
        bg |= np.isin(lab, thick[thick > 0])
    alpha = Image.fromarray(np.where(bg, 0, 255).astype(np.uint8))
    # soften the edge, and pull the white fringe out of edge pixels
    alpha = alpha.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.8))
    al = np.array(alpha).astype(np.float32) / 255.0
    rgb = a.astype(np.float32)
    k = np.clip(al, 0.15, 1.0)[..., None]
    rgb = np.clip((rgb - (1 - k) * 252.0) / k, 0, 255)
    out = np.dstack([rgb.astype(np.uint8), (al * 255).astype(np.uint8)])
    img = Image.fromarray(out, "RGBA")
    bbox = img.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox()
    return img.crop(bbox)


def figure_rows(fig):
    """Top and bottom rows of the figure itself (skipping a faint floor shadow)."""
    al = np.array(fig.getchannel("A"))
    rows = np.where((al > 200).sum(1) > max(3, fig.width * 0.01))[0]
    return int(rows[0]), int(rows[-1])


def portrait(fig, element):
    top, bottom = figure_rows(fig)
    fh = bottom - top
    crop_h = int(fh * UPPER)
    al = np.array(fig.getchannel("A")).astype(np.float32)
    band = al[top:top + crop_h]
    # centre on the body's mass in the upper half (weapons and tails don't pull the frame off the face)
    cols = band.sum(0)
    cx = float((cols * np.arange(len(cols))).sum() / max(1.0, cols.sum()))
    side = int(crop_h * 1.04)
    y0 = top - int(crop_h * 0.04)
    x0 = int(cx - side / 2)
    box = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    box.alpha_composite(fig, (-x0, -y0))
    box = box.resize((S, S), Image.LANCZOS)
    bg = Image.new("RGBA", (S, S), (18, 15, 23, 255))
    glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(glow)
    el = ELEMENT[element]
    d.ellipse((S * 0.08, S * 0.02, S * 0.92, S * 0.86), fill=el + (150,))
    glow = glow.filter(ImageFilter.GaussianBlur(110))
    bg = Image.alpha_composite(bg, glow)
    bg.alpha_composite(box)
    return bg.convert("RGB")


def main():
    src = sys.argv[1]
    preview = sys.argv[2] if len(sys.argv) > 2 else None
    heroes = {h["id"]: h["element"].lower() for h in json.load(open(CONTENT, encoding="utf-8"))["characters"]}
    done = []
    for f in sorted(os.listdir(src)):
        if "_fullbody" not in f:
            continue
        name = f.split("_fullbody")[0].split("-")[0].lower()
        hid = RENAME.get(name, name)
        if hid not in heroes:
            print("skip (no hero):", f); continue
        fig = cutout(Image.open(os.path.join(src, f)))
        if fig.height > 2048:
            k = 2048 / fig.height
            fig = fig.resize((int(fig.width * k), 2048), Image.LANCZOS)
        fig.save(os.path.join(ART, "FullBody", hid + ".png"))
        portrait(fig, heroes[hid]).save(os.path.join(ART, "Portraits", hid + ".png"))
        done.append(hid)
        print("wrote", hid)
    if preview:
        cols, t = 8, 180
        rows = (len(done) + cols - 1) // cols
        sheet = Image.new("RGB", (cols * t, rows * (t + 18)), (30, 30, 30))
        d = ImageDraw.Draw(sheet)
        for i, hid in enumerate(done):
            im = Image.open(os.path.join(ART, "Portraits", hid + ".png")).convert("RGB")
            # show the card window's share (0.81 wide) so the sheet looks like the Heroes tab
            ww = int(S * 0.81); im = im.crop(((S - ww) // 2, 0, (S + ww) // 2, S)).resize((int(t * 0.81), t))
            x, y = (i % cols) * t, (i // cols) * (t + 18)
            sheet.paste(im, (x + (t - im.width) // 2, y)); d.text((x + 4, y + t + 3), hid, fill=(230, 230, 230))
        sheet.save(preview, quality=90)


if __name__ == "__main__":
    main()
