"""Puts Muse's One Cut pictures together the way Screens/OneCutScreen.cs does: the three level cards
(Resources/EventGame/cut_level1-3.jpg), and mock-ups.   python3 Tools/art/onecut_scene.py"""
import math, os
from PIL import Image, ImageDraw
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Aetherweave', 'Resources', 'EventGame')
art = lambda n: Image.open(os.path.join(OUT, 'cut_%s.png' % n)).convert('RGBA')


def draw(W, H, bats=(), pose='lin_ready', facing=1, dawn=0., mist=1., slash=None, halves=None, fly=None):
    b = art('mist'); k = max(W / b.width, H / b.height); b = b.resize((int(b.width * k) + 1, int(b.height * k) + 1), 1); l, t = (b.width - W) // 2, (b.height - H) // 2
    im = b.crop((l, t, l + W, t + H)); im.alpha_composite(Image.new('RGBA', im.size, (255, 189, 128, int(255 * .34 * dawn))))
    def put(a, x, y, w, h, flip=False, rot=0, al=1., wide=False):
        k = min(w / a.width, h / a.height); a = a.resize((int(w), int(h)) if wide else (max(1, int(a.width * k)), max(1, int(a.height * k))), 1)
        if flip: a = a.transpose(0)
        if rot: a = a.rotate(rot, 2, True)
        if al < 1: a.putalpha(a.getchannel('A').point(lambda v: int(v * al)))
        o = Image.new('RGBA', im.size); o.paste(a, (int(W / 2 + x - a.width / 2), int(H - y - a.height / 2))); im.alpha_composite(o)
    put(art(pose), 0, 330, 640, 640, facing < 0)
    for side, p, glow in bats:
        s = 330 + (170 - 330) * p; put(art('bat_glow' if glow else 'bat'), side * (150 + p * 1050), 440 + math.sin(p * 2.6) * 150, s, s, side > 0, al=max(0, min(1, (1.02 - p) * 3.2)))
        if glow:   # both eyes blaze
            o = Image.new('RGBA', im.size); q = s / 330.
            for e in (-1, 1):
                for size, col, al in ((130, (255, 199, 77), .75), (46, (255, 247, 204), 1)):
                    r = int(size * q / 2); g = Image.new('L', (2 * r, 2 * r)); g.putdata([int(255 * al * max(0, 1 - math.hypot(x - r, y - r) / r) ** 1.6) for y in range(2 * r) for x in range(2 * r)])
                    c = Image.new('RGBA', (2 * r, 2 * r), col); c.putalpha(g); o.alpha_composite(c, (int(W / 2 + side * (150 + p * 1050) + e * 15.5 * q - r), int(H - 440 - math.sin(p * 2.6) * 150 - 18 * q - r)))
            im.alpha_composite(o)
    n = art('mist_near')
    for i in range(4): put(n, (-1 if i % 2 == 0 else 1) * (920 + (1 - mist) * 1500), 250 + i * 150, 2100, 620, al=.62 * mist, wide=True)
    im.alpha_composite(Image.new('RGBA', im.size, (191, 209, 242, int(25 * mist))))
    if slash: put(art('slash'), slash * 170, 440, 620, 310, slash < 0)
    if halves: s, x, y = halves; put(art('bat_top'), x - 20, y + 60, 300, 300, rot=-s * 14); put(art('bat_bottom'), x - 20, y - 70, 300, 300, rot=s * 14)
    if fly: put(art('firefly'), fly[0], fly[1], 150, 150)
    return im


if __name__ == '__main__':
    for n, kw in ((1, dict(bats=[(1, .3, True)])), (2, dict(bats=[(-1, .34, False), (1, .2, True)], fly=(130, 640))), (3, dict(bats=[(-1, .2, True), (1, .12, True), (1, .42, False)], dawn=.8))):
        im = draw(1920, 1080, **kw); o = Image.new('RGB', (600, 1100), (16, 20, 30)); o.paste(im.convert('RGB').crop((440, 200, 1480, 1080)).resize((600, 508), 1), (0, 0)); o.save(os.path.join(OUT, 'cut_level%d.jpg' % n), quality=90)
