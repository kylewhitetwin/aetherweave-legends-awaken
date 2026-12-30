#!/usr/bin/env python3
"""Muse's Home banner icons (29 Dec) made ready for the game: python3 Tools/art/icon_prep.py <her folder>
Loose dots round the edge go, and each is trimmed to fill a 256 square, as the Mail packet does."""
import os, sys
import cv2, numpy as np
from PIL import Image
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Aetherweave/Resources/Rail")
for n in ("icon_towers", "icon_codex"):
    a = np.array(Image.open(f"{sys.argv[1]}/{n}.png").convert("RGBA"))
    k, lab, st, _ = cv2.connectedComponentsWithStats((a[..., 3] > 128).astype(np.uint8)); keep = cv2.dilate((lab == 1 + st[1:, 4].argmax()).astype(np.uint8), np.ones((3, 3)))
    a[..., 3] = a[..., 3] * keep; i = Image.fromarray(a); i = i.crop(i.getchannel("A").point(lambda v: 255 * (v > 20)).getbbox())
    s = 248 / max(i.size); i = i.convert("RGBa").resize((round(i.width * s), round(i.height * s)), Image.LANCZOS).convert("RGBA")
    o = Image.new("RGBA", (256, 256), (0, 0, 0, 0)); o.paste(i, ((256 - i.width) // 2, (256 - i.height) // 2)); o.save(f"{R}/{n}.png", optimize=True)
