"""Prepares the story text box art (aetherweave-vn-assets) for Unity.

The supplied vn_dialogue_box.png and vn_nameplate.png are flat (no alpha): the mockup's scene
shows above the fret band and around the plate. This cuts that away:
  - box: rows above the fret band become transparent, except the stepped gold corner pillars
  - nameplate: the olive background around the plate is flood-filled away

Usage: python3 vn_box_cutout.py <asset folder> <out folder>
"""
import sys
from collections import deque
import numpy as np
from PIL import Image, ImageFilter

src, out = sys.argv[1].rstrip('/') + '/', sys.argv[2].rstrip('/') + '/'

# ---- dialogue box ----
im = np.array(Image.open(src + 'vn_dialogue_box.png').convert('RGB')).astype(int)
H, W, _ = im.shape
r, g, b = im[..., 0], im[..., 1], im[..., 2]
mx, mn = im.max(2), im.min(2)
sat = (mx - mn) / np.maximum(mx, 1)
gold = (sat > 0.42) & (r > g) & (g > b) & (r > 135) & ((g - b) > 35)
mid = gold[:, 300:1300].mean(1)
band = [y for y in range(H) if mid[y] > 0.5][0]
alpha = np.full((H, W), 255, np.uint8)
alpha[:band, :] = 0
for x0, x1 in [(0, 215), (1420, W)]:
    for x in range(x0, x1):
        top = band
        for y in range(band):
            if gold[y:y + 6, x].mean() > 0.8:
                top = y
                break
        alpha[top:band, x] = 255
Image.fromarray(np.dstack([im.astype(np.uint8), alpha]), 'RGBA').save(out + 'vn_dialogue_box.png')

# ---- nameplate ----
im = np.array(Image.open(src + 'vn_nameplate.png').convert('RGB')).astype(int)
H, W, _ = im.shape
d = np.sqrt(((im - np.array([103, 87, 56])) ** 2).sum(2))
mask = np.zeros((H, W), bool)
seen = np.zeros((H, W), bool)
q = deque([(0, x) for x in range(W)] + [(y, W - 1) for y in range(50)] + [(y, 0) for y in range(8)])
while q:
    y, x = q.popleft()
    if y < 0 or x < 0 or y >= H or x >= W or seen[y, x]:
        continue
    seen[y, x] = True
    if d[y, x] > 30:
        continue
    mask[y, x] = True
    q.extend([(y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)])
a = Image.fromarray(np.where(mask, 0, 255).astype(np.uint8))
a = a.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.6))
Image.fromarray(np.dstack([im.astype(np.uint8), np.array(a)]), 'RGBA').save(out + 'vn_nameplate.png')
print('band top', band)

# ---- remove the mockup's chevron remnant baked into the box (the game draws its own) ----
boxim = Image.open(out + 'vn_dialogue_box.png')
patch = boxim.crop((1128, 256, 1156, 279))
boxim.paste(patch, (1170, 256))
boxim.save(out + 'vn_dialogue_box.png')
