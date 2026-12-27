#!/usr/bin/env python3
"""Puts full-figure enemy pictures (transparent PNGs named <enemy id>.png) into Art/Enemies.
Usage: enemy_import.py <folder>. Each figure fills a 1024 x 1024 canvas, feet on the bottom edge, facing left as drawn.
Set "cutout": true on the enemy in default_content.json so he stands freely in battle instead of on a card."""
import glob, os, re, sys, uuid
import numpy as np
from PIL import Image
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets/Aetherweave/Art/Enemies')
N, FIT = 1024, 996
meta = open(os.path.join(OUT, 'raider_boar.png.meta')).read()
for f in sorted(glob.glob(os.path.join(sys.argv[1], '*.png'))):
    a = np.array(Image.open(f).convert('RGBA')); a[a[..., 3] < 10] = 0
    im = Image.fromarray(a); im = im.crop(Image.fromarray((a[..., 3] > 40).astype('uint8') * 255).getbbox())
    k = FIT / max(im.size); w, h = round(im.width * k), round(im.height * k)
    p = im.convert('RGBa').resize((w, h), Image.LANCZOS).convert('RGBA')
    c = Image.new('RGBA', (N, N)); c.paste(p, ((N - w) // 2, N - 10 - h))
    out = os.path.join(OUT, os.path.basename(f)); c.save(out)
    if not os.path.exists(out + '.meta'): open(out + '.meta', 'w').write(re.sub(r'guid: \w+', 'guid: ' + uuid.uuid4().hex, meta, count=1))
    print(os.path.basename(f), w, h)
