#!/usr/bin/env python3
"""Garrick's forge by night (11-10): the day painting with the daylight taken out of the doorway and windows and the room
lit by its fire. A stand-in until Muse paints it. Run from the repo root."""
import cv2, numpy as np
D = 'Assets/Aetherweave/Art/Backgrounds/'
a = cv2.imread(D + 'bg_garrick_forge.jpg'); H, W = a.shape[:2]; f = a.astype(np.float32) / 255
def P(pts): return (np.array(pts, np.float32) * [W / 900, H / 506]).astype(np.int32)
out = np.zeros((H, W), np.uint8)
cv2.fillPoly(out, [P([(670, 146), (716, 142), (722, 170), (738, 200), (760, 222), (770, 236), (770, 262), (740, 300), (722, 318), (664, 303)])], 255)   # doorway
cv2.fillPoly(out, [P([(0, 0), (66, 0), (72, 95), (0, 52)])], 255); cv2.fillPoly(out, [P([(70, 0), (188, 0), (190, 132), (112, 112), (72, 92)])], 255)   # windows
out = cv2.GaussianBlur(out, (0, 0), W / 260).astype(np.float32)[..., None] / 255
g = cv2.cvtColor(f, cv2.COLOR_BGR2GRAY)[..., None]
night = g ** 1.25 * np.array([0.46, 0.27, 0.17], np.float32)          # moonlit blue
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); cx, cy = W * 0.335, H * 0.50
glow = np.exp(-(((xx - cx) / (W * 0.30)) ** 2 + ((yy - cy) / (H * 0.55)) ** 2))[..., None]
room = f * (0.30 + 0.62 * glow) * np.array([0.80, 0.90, 1.06], np.float32)
room = room + (1 - glow) * 0.10 * g * np.array([1.0, 0.6, 0.4], np.float32)
warm = ((f[..., 2:3] > 0.80) & (f[..., 0:1] < 0.45) & (f[..., 2:3] - f[..., 0:1] > 0.45)).astype(np.float32)   # flames and coals keep their light
warm = cv2.GaussianBlur(warm, (0, 0), W / 900)[..., None] * (1 - out)
low = (yy > H * 0.40).astype(np.float32)[..., None]; warm = warm * low
room = room * (1 - warm) + f * warm
r = room * (1 - out) + night * out
cv2.imwrite(D + 'bg_garrick_forge_night.jpg', np.clip(r * 255, 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 92])
