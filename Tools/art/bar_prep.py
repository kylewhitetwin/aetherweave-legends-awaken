#!/usr/bin/env python3
"""The name bar and the currency bar with carved edges (Kyle, 29 Dec 2026): Muse's carved ends kept in their own shape, the key
pattern of her buttons along the edges, and a gold collar over each joint. Each picture is end + a middle that repeats + end; the
game repeats the middle (UI.SkinBar), so nothing is stretched. python3 Tools/art/bar_prep.py
With a folder of Muse's own pieces (<bar>_end.png, <bar>_middle.png) it puts those together instead."""
import os, re, sys, hashlib
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Aetherweave/Resources/Rail/")
L = lambda n: Image.open(R + n + ".png").convert("RGBA")
btn = L("nameplate_button")

def loop(im, lo=200):
    """The stretch of a strip that joins best onto itself, its last dots blended into its first."""
    a = np.asarray(im).astype(float); w = a.shape[1]; F = 12; best = None
    for x0 in range(0, 40):
        for x1 in range(x0 + lo, w - F):
            e = np.abs(a[:, x0:x0 + F, :3] - a[:, x1:x1 + F, :3]).mean()
            if best is None or e < best[0]: best = (e, x0, x1)
    _, x0, x1 = best; o = a[:, x0:x1].copy(); k = np.linspace(0, 1, F)[None, :, None]
    o[:, :F] = a[:, x1:x1 + F] * (1 - k) + a[:, x0:x0 + F] * k
    return Image.fromarray(o.astype(np.uint8), "RGBA")

def collar(w, h):
    g = Image.new("RGBA", (w, h), (70, 38, 12, 255)); d = ImageDraw.Draw(g)
    for y in range(3, h - 3):
        k = y / h; c = (250 - 60 * k, 206 - 74 * k, 112 - 66 * k)
        d.line((3, y, w - 4, y), fill=tuple(int(v) for v in c) + (255,))
    d.line((4, 4, w - 5, 4), fill=(255, 234, 166, 255), width=2); d.rectangle((w - 7, 6, w - 4, h - 4), fill=(150, 92, 28, 255)); return g

def middle(H, t, inset, mean):   # mean: the ends' own dark, row by row, so the joint doesn't show
    top = loop(btn.crop((52, 1, 388, 29))); k = t / top.height; top = top.resize((round(top.width * k), t), Image.LANCZOS)
    foot = loop(btn.crop((52, 121, 388, 149)), top.width and 200).resize(top.size, Image.LANCZOS)
    w = top.width; o = Image.new("RGBA", (w, H), (0, 0, 0, 0))
    n = np.random.default_rng(5).normal(0, 1, (H, w)); n = sum(np.roll(np.roll(n, i, 0), j, 1) for i in range(-2, 3) for j in range(-2, 3)) / 5   # a fine grain that wraps round
    o.paste(Image.fromarray(np.clip(mean[:, None] + n[..., None] * 1.2, 0, 255).astype(np.uint8)).crop((0, inset, w, H - inset)), (0, inset))
    o.paste(top, (0, inset)); o.paste(foot, (0, H - inset - t))
    return o

def build(src, out, H, capw, rail, muse):
    inset = max(1, round(H * .02)); t = round(H * rail)
    if muse:
        cap, mid = (Image.open(f"{muse}/{out}_{p}.png").convert("RGBA") for p in ("end", "middle"))
        cap = cap.resize((round(cap.width * H / cap.height), H), Image.LANCZOS); mid = mid.resize((round(mid.width * H / mid.height), H), Image.LANCZOS); end = cap.transpose(Image.FLIP_LEFT_RIGHT); b = cap.width
    else:
        c = L(src); k = H / c.height
        edge = np.asarray(c.crop((capw - 9, 0, capw - 1, c.height)).resize((8, H), Image.LANCZOS).convert("RGB")).astype(float).mean(1)
        y0, y1 = inset + t + H // 12, H - inset - t - H // 12; edge[:y0] = edge[y0]; edge[y1:] = edge[y1 - 1]
        edge = np.stack([np.convolve(np.pad(edge[:, q], 12, "edge"), np.ones(25) / 25, "valid") for q in range(3)], -1); mid = middle(H, t, inset, edge); cw = max(10, round(H * .085))
        def side(im):
            """the carved end, its middle filled with the same slate, and the collars on its joint"""
            im = im.resize((round(im.width * k), H), Image.LANCZOS); o = Image.new("RGBA", (im.width + cw // 2, H), (0, 0, 0, 0))
            fill = mid.crop((0, 0, cw, H)); o.paste(fill, (im.width - cw // 2, 0)); o.alpha_composite(im, (0, 0))
            for y0, y1 in ((max(0, inset - 1), inset + t + 1), (H - inset - t - 1, H - max(0, inset - 1))): o.paste(collar(cw, y1 - y0), (im.width - cw // 2, y0))
            return o
        cap = side(c.crop((0, 0, capw, c.height))); end = side(c.crop((c.width - capw, 0, c.width, c.height)).transpose(Image.FLIP_LEFT_RIGHT)).transpose(Image.FLIP_LEFT_RIGHT); b = cap.width
    o = Image.new("RGBA", (b * 2 + mid.width, H), (0, 0, 0, 0)); o.paste(cap, (0, 0)); o.paste(mid, (b, 0)); o.paste(end, (b + mid.width, 0)); o.save(R + out + ".png", optimize=True)
    m = open(R + "nameplate.png.meta").read()
    m = re.sub(r"^guid: .*$", "guid: " + hashlib.md5(out.encode()).hexdigest(), m, count=1, flags=re.M)
    m = re.sub(r"spriteBorder: \{.*?\}", "spriteBorder: {x: %d, y: 0, z: %d, w: 0}" % (b, b), m, count=1)
    open(R + out + ".png.meta", "w").write(m); print(out, o.size, "ends", b, "middle", mid.width)

def whole(src, out, H, cap, period, turns, patch=None):
    """Muse's finished bar (29 Dec): its two ends and enough turns of its pattern (it repeats to the dot) for the longest the game
    draws it, so the middle is cut, never tiled: a tile's edge picked up the gold collar beside it as a faint line. patch: the blank gold
    beside the name bar's stone, made dark like the inside (Kyle agreed), with a soft shadow under its carved rim."""
    im = Image.open(src).convert("RGBA")
    if patch:
        S = 4; m = Image.new("L", (im.width * S, im.height * S)); d = ImageDraw.Draw(m)
        d.polygon([(x * S, y * S) for x, y in patch], fill=255); d.polygon([((im.width - x) * S, y * S) for x, y in patch], fill=255)
        m = m.resize(im.size, Image.LANCZOS); dark = im.getpixel((im.width // 2, im.height // 2))
        a = np.asarray(m.filter(ImageFilter.GaussianBlur(7))).astype(float)[..., None] / 255
        shade = np.asarray(im.convert("RGB")).astype(float) * 0; shade[:] = dark[:3]; shade *= 0.45 + 0.55 * a ** 1.5
        im.paste(Image.fromarray(shade.astype(np.uint8)), (0, 0), m)
    mid = period * turns; o = Image.new("RGBA", (cap * 2 + mid, im.height)); o.paste(im.crop((0, 0, cap, im.height)), (0, 0))
    for i in range(turns): o.paste(im.crop((cap, 0, cap + period, im.height)), (cap + i * period, 0))
    o.paste(im.crop((im.width - cap, 0, im.width, im.height)), (cap + mid, 0))
    k = H / im.height; o = o.resize((round(o.width * k), H), Image.LANCZOS); b = round(cap * k); o.save(R + out + ".png", optimize=True)
    m = open(R + out + ".png.meta").read(); m = re.sub(r"spriteBorder: \{.*?\}", "spriteBorder: {x: %d, y: 0, z: %d, w: 0}" % (b, b), m, count=1)
    open(R + out + ".png.meta", "w").write(m); print(out, o.size, "ends", b)

if len(sys.argv) > 2 and sys.argv[1] == "whole":   # bar_prep.py whole <folder with namebar, currencybar and bar_divider>: what the game uses
    z = sys.argv[2] + "/"
    rim = [(156, 132), (170, 132), (174, 102), (195, 100), (202, 79), (223, 79), (223, 318), (202, 318), (190, 295), (173, 295), (168, 265), (156, 263)]
    whole(z + "namebar.png", "namebar", 256, 264, 127, 18, rim)
    whole(z + "currencybar.png", "currencybar", 160, 225, 91, 26)
    d = Image.open(z + "bar_divider.png").convert("RGBA").crop((36, 0, 124, 640)); d.resize((35, 256), Image.LANCZOS).save(R + "currency_divider.png", optimize=True)
    sys.exit()
muse = sys.argv[1] if len(sys.argv) > 1 else None
build("nameplate", "namebar", 256, 118, .17, muse)
build("currency_bar", "currencybar", 160, 101, .13, muse)
