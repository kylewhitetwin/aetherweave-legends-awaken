#!/usr/bin/env python3
"""The name bar and the currency bar with carved edges (Kyle, 29 Dec 2026): Muse's carved ends kept in their own shape, the key
pattern of her buttons along the edges, and a gold collar over each joint. Each picture is end + a middle that repeats + end; the
game repeats the middle (UI.SkinBar), so nothing is stretched. python3 Tools/art/bar_prep.py
With a folder of Muse's own pieces (<bar>_end.png, <bar>_middle.png) it puts those together instead."""
import os, re, sys, hashlib
import numpy as np
from PIL import Image, ImageDraw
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

muse = sys.argv[1] if len(sys.argv) > 1 else None
build("nameplate", "namebar", 256, 118, .17, muse)
build("currency_bar", "currencybar", 160, 101, .13, muse)
