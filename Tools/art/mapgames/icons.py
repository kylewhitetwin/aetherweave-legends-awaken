#!/usr/bin/env python3
"""The minigames' badges on the Hearth's city map: Resources/UI/City/game_<id>.png, 256 x 256, made from the games' own pictures.
   python3 Tools/art/mapgames/icons.py   (needs pillow, numpy, scipy)   A painted badge of the same name replaces one."""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/'); H = ROOT + 'Hearth/'; OUT = ROOT + 'UI/City/'; S = 1024
def pic(name): im = Image.open(H + name).convert('RGBA'); return im.crop(im.getbbox())
def base(top, low):
    """A rounded plaque with a gold rim: the places' pins are round, the games' are not."""
    im = Image.new('RGBA', (S, S)); d = ImageDraw.Draw(im); d.rounded_rectangle((24, 24, S - 24, S - 24), 210, fill='#2a160a'); d.rounded_rectangle((44, 44, S - 44, S - 44), 192, fill='#c98f2e'); d.rounded_rectangle((58, 58, S - 74, S - 74), 180, fill='#ffdd84'); d.rounded_rectangle((72, 72, S - 72, S - 72), 168, fill='#e2ae48'); d.rounded_rectangle((100, 100, S - 100, S - 100), 142, fill='#2a160a')
    a, b = (np.array([int(c[i:i + 2], 16) for i in (1, 3, 5)], float) for c in (top, low)); y, x = np.mgrid[0:S, 0:S] / S; k = np.clip(y * 1.25 - .12, 0, 1)[..., None]; glow = np.exp(-(((x - .5) / .32) ** 2 + ((y - .42) / .3) ** 2))[..., None]; c = (a * (1 - k) + b * k) * (1 + .28 * glow)
    face = Image.fromarray(np.dstack([c.clip(0, 255), np.full((S, S), 255)]).astype(np.uint8), 'RGBA'); m = Image.new('L', (S, S)); ImageDraw.Draw(m).rounded_rectangle((116, 116, S - 116, S - 116), 128, fill=255); im.paste(face, (0, 0), m); return im, m
def put(im, mask, p, cx, cy, size, turn=0, by='h'):
    k = size / (p.height if by == 'h' else p.width); p = p.resize((int(p.width * k), int(p.height * k)), Image.LANCZOS).rotate(turn, expand=True, resample=Image.BICUBIC); l = Image.new('RGBA', (S, S)); l.paste(p, (int(cx - p.width / 2), int(cy - p.height / 2)), p)
    a = l.getchannel('A'); rim = a.filter(ImageFilter.MaxFilter(15)); sh = Image.new('RGBA', (S, S), (20, 8, 4, 0)); sh.putalpha(rim.filter(ImageFilter.GaussianBlur(5)))
    for q in (sh, l): q.putalpha(Image.fromarray(np.minimum(np.array(q.getchannel('A')), np.array(mask)))); im.alpha_composite(q)
def save(im, n): im.resize((256, 256), Image.LANCZOS).save(OUT + 'game_' + n + '.png', optimize=True)
def go():
    os.makedirs(OUT, exist_ok=True)
    im, m = base('#58b8d8', '#15506e'); d = ImageDraw.Draw(im); d.line([(660, 116), (660, 330)], fill='#f6ead0', width=12); put(im, m, pic('Fish/golden.png'), 505, 540, 640, 14, 'w'); save(im, 'fishing')
    im, m = base('#e0b070', '#7a4a2a'); ring = Image.new('RGBA', (600, 600)); d = ImageDraw.Draw(ring); d.ellipse((10, 10, 590, 590), fill='#b9b3a0', outline='#3a2f22', width=18); d.ellipse((60, 60, 540, 540), outline='#7d7767', width=12)
    for i in range(12): a = i * np.pi / 6; x, y = 300 + 210 * np.cos(a), 300 + 210 * np.sin(a); d.ellipse((x - 24, y - 24, x + 24, y + 24), fill='#8c3a22', outline='#3a2f22', width=6)
    d.ellipse((165, 165, 435, 435), fill='#3a2f22'); hole = np.array(ring); yy, xx = np.mgrid[0:600, 0:600]; hole[(xx - 300) ** 2 + (yy - 300) ** 2 < 118 ** 2] = 0; ring = Image.fromarray(hole); put(im, m, ring, 450, 450, 560)
    ball = Image.new('RGBA', (300, 300)); d = ImageDraw.Draw(ball); d.ellipse((6, 6, 294, 294), fill='#2c211c', outline='#120a06', width=10); d.ellipse((60, 46, 150, 116), fill='#6d574a'); d.arc((40, 60, 260, 330), 200, 340, fill='#5a463a', width=10); put(im, m, ball, 690, 690, 300); save(im, 'court')
    im, m = base('#c8643a', '#5c2414'); cup, bean = pic('Beans/cup.png'), pic('Beans/bean.png'); put(im, m, cup, 480, 430, 430, 24); put(im, m, bean, 400, 745, 170, 20, 'w'); put(im, m, bean, 590, 765, 170, -14, 'w'); put(im, m, bean, 735, 690, 150, 60, 'w'); save(im, 'beans')
    im, m = base('#6fae5a', '#254a2c'); [put(im, m, cup, x, y, 270) for x, y in ((290, 440), (734, 440))]; put(im, m, bean, 512, 770, 200, 0, 'w'); put(im, m, cup, 512, 520, 330); save(im, 'cups')
    im, m = base('#f0c060', '#a8622a'); put(im, m, pic('Turkeys/turkey.png'), 512, 520, 690, 0, 'w'); save(im, 'turkey')
    im, m = base('#8a5aa8', '#33204e'); put(im, m, pic('Drums/rattle.png'), 700, 400, 430, -24); put(im, m, pic('Drums/low.png'), 430, 560, 600); save(im, 'drums')
    im, m = base('#f2dfb8', '#c99a62'); d = ImageDraw.Draw(im)
    for c, y in (('#b4381f', 250), ('#f2bd3a', 330), ('#2d9a86', 410)): d.line([(230 + (y % 70), y), (800 - (y % 50), y - 24)], fill=c, width=58)
    pot, paint = Image.open(H + 'Mural/pot.png').convert('RGBA'), np.array(Image.open(H + 'Mural/paint.png').convert('RGBA')).astype(float); paint[..., :3] *= np.array([74, 159, 196]) / 255; pot.alpha_composite(Image.fromarray(paint.astype(np.uint8))); put(im, m, pot.crop(pot.getbbox()), 512, 640, 430); save(im, 'mural')
    im, m = base('#9ad0c8', '#2f6e4a'); put(im, m, pic('Garden/bed_cool_wet.png'), 512, 512, 640); save(im, 'garden')
go()
