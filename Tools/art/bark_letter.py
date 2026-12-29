#!/usr/bin/env python3
"""A folded bark-paper letter tied with red maguey cord, cut from Muse's big sheet (Kyle, 29 Dec 2026: no envelopes or wax seals).
Makes the Home "Mail" picture (UI/Relic/menu_mail.png) and Mapach's keepsake (Keepsakes/jasper.png), until Muse paints them.
  python3 Tools/art/bark_letter.py"""
import os
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance, ImageChops
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Aetherweave/Resources")
W, H = 760, 540
sheet = Image.open(R + "/Mail/paper_large.png").convert("RGBA")
# a plain stretch of the sheet, clear of its painted bands
paper = sheet.crop((200, 330, 960, 870)).convert("RGB")

def cord(d, a, b, w):
    """a two-ply twisted cord from a to b"""
    import math
    L = math.dist(a, b); ux, uy = (b[0]-a[0])/L, (b[1]-a[1])/L; n = int(L / 15)
    d.line([a, b], fill=(58, 14, 10), width=w + 10)
    d.line([a, b], fill=(176, 40, 26), width=w)
    for i in range(n):
        x, y = a[0] + ux*(i+.5)*15, a[1] + uy*(i+.5)*15
        d.line([(x - uy*w*.45 - ux*5, y + ux*w*.45 - uy*5), (x + uy*w*.45 + ux*5, y - ux*w*.45 + uy*5)], fill=(226, 92, 58), width=5)

def letter(thick=14, light=1.08):
    c = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    x, y = (1024 - W)//2, (1024 - H)//2
    # the folded layers under the top one, each a little lower: a screenfold, not an envelope
    for k in range(3, -1, -1):
        m = Image.new("L", (1024, 1024), 0); md = ImageDraw.Draw(m)
        o = k * 17
        md.rounded_rectangle((x + k*5, y + o, x + W + k*5, y + H + o), 26, fill=255)
        edge = m.filter(ImageFilter.MaxFilter(thick//2*2 + 1))
        c.paste((52, 26, 12, 255), (0, 0), edge)
        p = ImageEnhance.Brightness(paper).enhance(light * (1 - k*0.10))
        lay = Image.new("RGB", (1024, 1024)); lay.paste(p, (x + k*5, y + o))
        c.paste(lay, (0, 0), m)
    d = ImageDraw.Draw(c, "RGBA")
    # the last leaf folded over the front: a straight edge with its shadow
    fx = x + int(W * .66)
    sh = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0)); ImageDraw.Draw(sh).rectangle((fx, y + 6, fx + 34, y + H - 6), fill=(60, 28, 8, 120))
    c.alpha_composite(sh.filter(ImageFilter.GaussianBlur(10)))
    d.line([(fx, y + 2), (fx, y + H - 2)], fill=(84, 46, 20, 255), width=9)
    d.line([(fx - 9, y + 6), (fx - 9, y + H - 6)], fill=(255, 236, 196, 150), width=5)
    # the cord both ways round, its knot and two loose ends
    kx, ky = x + int(W * .40), y + H//2 + 4
    cord(d, (kx, y - 8), (kx, y + H + 54), 26); cord(d, (x - 6, ky), (x + W + 10, ky), 26)
    cord(d, (kx, ky), (kx - 96, ky + 150), 22); cord(d, (kx, ky), (kx + 104, ky + 138), 22)
    for ex, ey in ((kx - 96, ky + 150), (kx + 104, ky + 138)): d.ellipse((ex - 19, ey - 19, ex + 19, ey + 19), fill=(140, 26, 18), outline=(58, 14, 10), width=6)
    d.ellipse((kx - 50, ky - 44, kx + 50, ky + 44), fill=(176, 40, 26), outline=(58, 14, 10), width=8)
    d.arc((kx - 30, ky - 30, kx + 34, ky + 26), 190, 350, fill=(236, 112, 74), width=9)
    return c.rotate(9, Image.BICUBIC)

def save(im, path, size, pad):
    im = im.crop(im.getbbox()); s = (size - pad*2) / max(im.size)
    im = im.resize((round(im.width*s), round(im.height*s)), Image.LANCZOS)
    o = Image.new("RGBA", (size, size), (0, 0, 0, 0)); o.paste(im, ((size - im.width)//2, (size - im.height)//2)); o.save(R + path)

if __name__ == "__main__":
    im = letter()
    save(im, "/UI/Relic/menu_mail.png", 256, 4)
    save(im, "/Keepsakes/jasper.png", 512, 14)
