"""The burning city by night: python3 Tools/art/siege_night.py (bg_steps_siege.jpg -> bg_steps_siege_night.jpg).
night_of.py keeps only bright flames; here the small fires across the city must glow. Needs numpy and Pillow."""
import os, numpy as np
from PIL import Image, ImageFilter
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Aetherweave", "Art", "Backgrounds")
a = np.asarray(Image.open(os.path.join(D, "bg_steps_siege.jpg")).convert("RGB")).astype(np.float32) / 255
H, W = a.shape[:2]
lum = a @ np.array([.299, .587, .114], np.float32)
night = (a * .5 + lum[..., None] * .5) * np.array([.72, .84, 1.2], np.float32) * .78
warm = np.clip((a[..., 0] - a[..., 2] - .27) * 5, 0, 1) * np.clip((a[..., 0] - .42) * 5, 0, 1)
y, x = np.mgrid[0:H, 0:W].astype(np.float32); y /= H; x /= W
city = (y > .33) & (y < .62) & (x > .2) & (x < .88)
warm = np.maximum(warm, city * np.clip((a[..., 0] - a[..., 2] - .17) * 9, 0, 1) * np.clip((a[..., 0] / (a[..., 1] + .01) - 1.32) * 6, 0, 1) * np.clip((a[..., 0] - .3) * 5, 0, 1))
sun = np.clip(1.6 - np.hypot((x - .626) * W / H, y - .2) / .03, 0, 1)[..., None]
night = night * (1 - sun) + np.array([.235, .25, .33], np.float32) * sun
warm[y < .30] = 0                                                                         # the sun is down
warm *= 1 - np.clip((a[..., 0] - a[..., 1] - .22) * 8, 0, 1) * (a[..., 1] < .25)          # red banners are not fire
def blur(m, r): return np.asarray(Image.fromarray((np.clip(m, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(np.float32) / 255
glow = blur(warm, 14) * 1.6 + blur(warm, 45) * 2.2 + blur(warm, 120) * 2.6
glow = np.clip(glow + blur(warm * city, 30) * 3.2 + blur(warm * city, 90) * 6, 0, 1.15)
out = night + glow[..., None] * np.array([1.0, .42, .10], np.float32) * (.18 + lum[..., None] * .95) + (warm[..., None] * a * np.array([1.25, 1.05, .8], np.float32))
out *= 1 - .18 * np.clip((y - .75) * 3, 0, 1)[..., None]
Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).save(os.path.join(D, "bg_steps_siege_night.jpg"), quality=90)
