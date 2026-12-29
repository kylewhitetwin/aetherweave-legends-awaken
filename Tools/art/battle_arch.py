#!/usr/bin/env python3
"""The party's arched windows in battle (Kyle, 29 Dec): hud_arch.png (the shape, a mask) and hud_arch_rim.png (its carved
gold edge) in Resources/BattleHud. Drawn stand-ins until Muse paints a rim; the same names replace them."""
import os, uuid
from PIL import Image, ImageDraw, ImageChops, ImageFilter
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Aetherweave/Resources/BattleHud/')
W, H, K = 360, 376, 4
def arch(inset):
    m = Image.new('L', (W*K, H*K), 0); d = ImageDraw.Draw(m); i = inset*K; r = W*K/2 - i
    d.ellipse((i, i, W*K - i - 1, i + 2*r), fill=255); d.rectangle((i, i + r, W*K - i - 1, H*K), fill=255)
    return m.resize((W, H), Image.LANCZOS)
def grad(a, b):
    g = Image.new('RGB', (1, H)); [g.putpixel((0, y), tuple(int(p + (q-p)*y/H) for p, q in zip(a, b))) for y in range(H)]
    return g.resize((W, H))
def ring(o, i): return ImageChops.subtract(arch(o), arch(i))
shape = Image.new('RGBA', (W, H), (255, 255, 255, 0)); shape.putalpha(arch(3))
rim = Image.new('RGBA', (W, H), (150, 105, 45, 0))
for (o, i, a, b) in ((0, 20, (52, 32, 12), (30, 18, 8)), (3, 17, (255, 232, 160), (176, 122, 44)), (7, 13, (214, 160, 66), (134, 88, 30))):
    layer = grad(a, b).convert('RGBA'); layer.putalpha(ring(o, i)); rim.alpha_composite(layer)
for n, im in (('hud_arch', shape), ('hud_arch_rim', rim)):
    im.save(D + n + '.png')
    if not os.path.exists(D + n + '.png.meta'):
        t = open(D + 'hud_plate.png.meta', encoding='utf-8').read(); old = t.split('guid: ')[1].split()[0]
        open(D + n + '.png.meta', 'w', encoding='utf-8').write(t.replace(old, uuid.uuid4().hex))
