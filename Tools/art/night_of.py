"""Darkens a day background into its night version: python3 Tools/art/night_of.py <day key> <night key> [brightness]
Lights stay warm; everything else turns blue. Needs numpy and Pillow."""
import sys, os, numpy as np
from PIL import Image
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Aetherweave", "Art", "Backgrounds")
a = np.asarray(Image.open(os.path.join(D, "bg_%s.jpg" % sys.argv[1])).convert("RGB")).astype(np.float32) / 255
b = float(sys.argv[3]) if len(sys.argv) > 3 else .42
lum = a @ np.array([.299, .587, .114], np.float32)
night = (a * .45 + lum[..., None] * .55) * np.array([.62, .8, 1.25], np.float32) * b
h = np.arange(a.shape[0], dtype=np.float32)[:, None] / a.shape[0]
fire = np.clip((a[..., 0] - a[..., 2] - .5) * 3, 0, 1) * np.clip((lum - .5) * 4, 0, 1) * np.clip((h - .42) * 12, 0, 1)   # flames, never the sky
out = night * (1 - fire[..., None]) + a * .95 * fire[..., None]
Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).save(os.path.join(D, "bg_%s.jpg" % sys.argv[2]), quality=88)
