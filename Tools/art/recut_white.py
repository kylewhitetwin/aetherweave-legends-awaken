"""Recuts art painted on white and cut out too hard (pale specks round the edge, white left in small loops).
Works while the file still holds its white background under the transparent pixels. Not for art with white on its outline.

  python3 Tools/art/recut_white.py <in.png> <out.png> [size] [--wood]     --wood: black teeth become pale blunt wood (Tlachi's practice spear)
"""
import sys
import cv2, numpy as np
from recut_black import shrink


def recut(a, wood=False):
    rgb = a[..., :3].astype(np.float32)
    lo = a[..., :3].min(2)
    k, l, st, _ = cv2.connectedComponentsWithStats((lo > 238).astype(np.uint8), connectivity=4)
    bg = np.zeros(lo.shape, np.uint8)
    H, W = lo.shape
    for i in range(1, k):
        x, y, w, h, n = st[i]
        if x == 0 or y == 0 or x + w == W or y + h == H or (n > 25 and np.median(lo[l == i]) > 249): bg[l == i] = 1
    # the edge band: each pixel is a mix of white and the paint just inside it (the darkest neighbour)
    band = (cv2.dilate(bg, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7))) > 0) & (bg == 0)
    lum = rgb.sum(2); F = rgb.copy(); best = lum.copy()
    for dy in range(-3, 4):
        for dx in range(-3, 4):
            if dx * dx + dy * dy > 10: continue
            s = np.roll(lum, (dy, dx), (0, 1)); t = s < best
            best[t] = s[t]; F[t] = np.roll(rgb, (dy, dx), (0, 1))[t]
    d = 255 - F
    mix = np.clip(((255 - rgb) * d).sum(2) / np.maximum((d * d).sum(2), 1), 0, 1)
    mix = np.clip(mix * 1.35, 0, 1)   # lighter paint near the edge is still paint
    al = np.where(bg > 0, 0, np.where(band, mix, 1)).astype(np.float32)
    col = np.where(band[..., None], np.clip((rgb - 255 * (1 - al[..., None])) / np.maximum(al[..., None], 0.15), 0, 255), rgb)
    if wood:
        hi = col.max(2); sat = hi - col.min(2)
        m = ((hi < 125) & (sat < 45) & (al > 0.3)).astype(np.uint8)
        m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))
        m[540:, 430:660] = 0   # his feathers
        k, l, st, _ = cv2.connectedComponentsWithStats(m)
        keep = np.zeros_like(m)
        for i in range(1, k):
            if st[i, 4] > 700: keep[l == i] = 1
        keep = cv2.dilate(keep, np.ones((3, 3), np.uint8)) * (sat < 60)
        t = np.clip(hi / 110.0, 0, 1)[..., None] ** 0.8
        pale = np.array([48, 96, 150], np.float32) * (1 - t) + np.array([125, 188, 232], np.float32) * t   # BGR wood
        w = cv2.GaussianBlur(keep.astype(np.float32), (0, 0), 0.8)[..., None]
        col = col * (1 - w) + pale * w
    return np.dstack([col, al * 255]).round().astype(np.uint8)


if __name__ == "__main__":
    args = [x for x in sys.argv[1:] if not x.startswith("--")]
    b = recut(cv2.imread(args[0], -1), "--wood" in sys.argv)
    cv2.imwrite(args[1], shrink(b, int(args[2])) if len(args) > 2 else b)
