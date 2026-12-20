"""Imports the owner's costume pack (one folder per hero: <hero>_<costume>_fullbody.webp and
<hero>_<costume>_reference-sheet.webp) into the game, the same way fullbody_import.py does the base art.

For each costume:
  - Resources/Costumes/Full/<id>_<costume>.png       the whole figure, cut out and trimmed (3D Lodge, art viewer)
  - Resources/Costumes/Portraits/<id>_<costume>.png  768x768 head-to-waist portrait on the element glow (menus, battle)
  - Resources/Costumes/Sheets/<id>_<costume>.jpg     the reference sheet (View sheet, art viewer)
and prints the costume list for default_content.json ("costumes" on each hero, in ORDER below).

Usage: python3 Tools/art/costume_import.py <pack folder> [preview.jpg]
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fullbody_import as fb

ROOT = fb.ROOT
OUT = os.path.join(ROOT, "Assets/Aetherweave/Resources/Costumes")
# costume order on the Costumes tab (anything not listed follows, by name)
ORDER = {"bram": ["pirate-brawler", "spanish-pit-fighter", "aztec-pit-champion"]}
# white outfits on the white backdrop: only near-pure white counts as background (the coat's fur edges have no line art),
# and stray specks left on the floor are cleared
STRICT = {"caelum_winter-waltz-sovereign"}


def cutout(im, strict=False):
    """fullbody_import.cutout with the edge flood fill done by connected components (same result, much faster)."""
    a = np.array(im.convert("RGB")).astype(np.int16)
    if strict: light = (a.min(2) > 249) & ((a.max(2) - a.min(2)) < 5)
    else: light = (a.min(2) > 226) & ((a.max(2) - a.min(2)) < 18)
    lab, n = ndimage.label(light)   # 4-connected, like the flood fill
    edge = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    bg = np.isin(lab, edge[edge > 0])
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
        core = ndimage.binary_erosion(np.isin(lab, cand), iterations=5)
        thick = np.unique(lab[core])
        bg |= np.isin(lab, thick[thick > 0])
    if strict:
        lab, n = ndimage.label(~bg)
        if n:
            size = ndimage.sum(np.ones_like(lab), lab, np.arange(1, n + 1))
            bg |= np.isin(lab, np.arange(1, n + 1)[size < 4000])
    alpha = Image.fromarray(np.where(bg, 0, 255).astype(np.uint8))
    alpha = alpha.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.8))
    al = np.array(alpha).astype(np.float32) / 255.0
    rgb = a.astype(np.float32)
    k = np.clip(al, 0.15, 1.0)[..., None]
    rgb = np.clip((rgb - (1 - k) * 252.0) / k, 0, 255)
    img = Image.fromarray(np.dstack([rgb.astype(np.uint8), (al * 255).astype(np.uint8)]), "RGBA")
    bbox = img.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox()
    return img.crop(bbox)


def title(slug):
    words = slug.split("-")
    return " ".join(w[:1].upper() + w[1:] for w in words).replace("Blacksmiths", "Blacksmith's")


def main():
    src = sys.argv[1]
    preview = sys.argv[2] if len(sys.argv) > 2 else None
    heroes = {h["id"]: h["element"].lower() for h in json.load(open(fb.CONTENT, encoding="utf-8"))["characters"]}
    for d in ("Full", "Portraits", "Sheets"):
        os.makedirs(os.path.join(OUT, d), exist_ok=True)
    listing, done = {}, []
    for folder in sorted(os.listdir(src)):
        path = os.path.join(src, folder)
        if not os.path.isdir(path):
            continue
        hid = fb.RENAME.get(folder, folder)
        if hid not in heroes:
            print("skip (no hero):", folder); continue
        slugs = sorted({f.split("_")[1] for f in os.listdir(path) if f.endswith("_fullbody.webp")})
        order = ORDER.get(folder, [])
        slugs.sort(key=lambda s: (order.index(s) if s in order else len(order), s))
        listing[hid] = []
        for slug in slugs:
            key = hid + "_" + slug
            fig = cutout(Image.open(os.path.join(path, folder + "_" + slug + "_fullbody.webp")), key in STRICT)
            if fig.height > 2048:
                k = 2048 / fig.height
                fig = fig.resize((int(fig.width * k), 2048), Image.LANCZOS)
            fig.save(os.path.join(OUT, "Full", key + ".png"))
            fb.portrait(fig, heroes[hid]).save(os.path.join(OUT, "Portraits", key + ".png"))
            sheet = os.path.join(path, folder + "_" + slug + "_reference-sheet.webp")
            if os.path.exists(sheet):
                Image.open(sheet).convert("RGB").save(os.path.join(OUT, "Sheets", key + ".jpg"), quality=88)
            listing[hid].append({"id": slug, "name": title(slug)})
            done.append(key)
            print("wrote", key, "(sheet)" if os.path.exists(sheet) else "(no sheet)", flush=True)
    json.dump(listing, open(os.path.join("/tmp", "costume_list.json"), "w"), indent=1)
    if preview:
        cols, t = 10, 160
        rows = (len(done) + cols - 1) // cols
        sh = Image.new("RGB", (cols * t, rows * (t + 16)), (30, 30, 30))
        dr = ImageDraw.Draw(sh)
        for i, key in enumerate(done):
            im = Image.open(os.path.join(OUT, "Portraits", key + ".png")).convert("RGB").resize((t, t))
            x, y = (i % cols) * t, (i // cols) * (t + 16)
            sh.paste(im, (x, y)); dr.text((x + 3, y + t + 2), key[:26], fill=(230, 230, 230))
        sh.save(preview, quality=88)


if __name__ == "__main__":
    main()
