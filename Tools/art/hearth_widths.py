"""Measures how wide each hero stands in his home-screen cut-out and writes the table in Core/HearthFit.cs, so the Hearth can
space the three by the fire (Kyle, 28 Dec 2026). Run it again after adding or replacing a picture in Resources/HomeCutouts:

    python3 Tools/art/hearth_widths.py

His body is where at least a quarter of the picture's height is filled: capes, tails and feathers may brush the next hero."""
import glob, os, re
import numpy as np
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Aetherweave')
CODE = os.path.join(ROOT, 'Scripts', 'Runtime', 'Core', 'HearthFit.cs')

rows = []
for path in sorted(glob.glob(os.path.join(ROOT, 'Resources', 'HomeCutouts', '*.png'))):
    solid = np.asarray(Image.open(path).convert('RGBA'))[:, :, 3] > 100
    cols = np.where(solid.mean(0) > 0.25)[0]
    if len(cols) == 0:
        print('no body found in', path)
        continue
    w = solid.shape[1]
    rows.append('%s:%d:%d' % (os.path.basename(path)[:-4], round(100 * cols[0] / w), round(100 * (cols[-1] + 1) / w)))

lines, line = [], ''
for r in rows:
    if len(line) + len(r) > 110:
        lines.append(line); line = ''
    line += r + ' '
lines.append(line)
table = ' +\n'.join('            "%s"' % l for l in lines)
code = open(CODE, encoding='utf-8', newline='').read()
new = re.sub(r'(// widths: begin\n).*?(\n\s*// widths: end)', lambda m: m.group(1) + table + ';' + m.group(2), code, flags=re.S)
open(CODE, 'w', encoding='utf-8', newline='').write(new)
print(len(rows), 'pictures measured')
