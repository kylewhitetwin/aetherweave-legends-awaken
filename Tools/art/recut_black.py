"""Recuts art that was painted on black and cut out too hard (dark paint such as beans or berries eaten away).
Works only while the file still holds its paint under the transparent pixels. Reads originals, writes new files.

  python3 Tools/art/recut_black.py <in dir> <out dir> [size]
"""
import glob, os, sys
import cv2, numpy as np


def recut(a, solid_at=16, soft=70.0, close=11, hole=9000):
    rgb = a[..., :3].astype(np.float32)
    m = a[..., :3].max(2)
    m = cv2.medianBlur(m, 3)
    s = ((m > solid_at) | (a[..., 3] > 127)).astype(np.uint8)   # keep the old cut, add the paint it lost
    s = cv2.morphologyEx(s, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (close, close)))
    # dark paint closed in by lighter paint is part of the picture; a hole of true black is a gap
    k, l, st, _ = cv2.connectedComponentsWithStats(1 - s, connectivity=4)
    for i in range(1, k):
        x, y, w, h, n = st[i]
        if x == 0 or y == 0 or x + w == s.shape[1] or y + h == s.shape[0]: continue
        if n < 60 or (n < hole and np.median(m[l == i]) > 1): s[l == i] = 1
    # specks of light stay soft; only real pieces are solid
    k, l, st, _ = cv2.connectedComponentsWithStats(s, connectivity=8)
    for i in range(1, k):
        if st[i, 4] < 250: s[l == i] = 0
    core = cv2.GaussianBlur(cv2.erode(s, np.ones((3, 3), np.uint8)).astype(np.float32), (0, 0), 0.9)
    glow = np.clip((m.astype(np.float32) - 8) / soft, 0, 1)
    al = np.maximum(core, glow)
    out = np.where(al[..., None] > 0.02, rgb / np.maximum(al[..., None], 0.02), 0)
    return np.dstack([np.clip(out, 0, 255), al * 255]).round().astype(np.uint8)


def shrink(b, size):
    f = b.astype(np.float32); al = f[..., 3:] / 255
    p = cv2.resize(np.dstack([f[..., :3] * al, al]), (size, size), interpolation=cv2.INTER_AREA)
    return np.dstack([np.clip(p[..., :3] / np.maximum(p[..., 3:], 1e-3), 0, 255), p[..., 3] * 255]).round().astype(np.uint8)


if __name__ == "__main__":
    src, dst = sys.argv[1:3]; size = int(sys.argv[3]) if len(sys.argv) > 3 else 0
    os.makedirs(dst, exist_ok=True)
    for p in sorted(glob.glob(os.path.join(src, "*.png"))):
        b = recut(cv2.imread(p, -1))
        cv2.imwrite(os.path.join(dst, os.path.basename(p)), shrink(b, size) if size else b)
        print(os.path.basename(p))
