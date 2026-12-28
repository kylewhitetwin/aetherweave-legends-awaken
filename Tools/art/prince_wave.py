"""Prince Tezca's card, Home cut-out and tap face from his waving full body (owner, 27 Dec 2026).
  python3 Tools/art/prince_wave.py        writes Art/Portraits, Resources/HomeCutouts and Resources/Reactions"""
import os
import cv2, numpy as np
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Aetherweave")
S, SPAN, TOP = 768, 950, 57
SRC = cv2.imread(os.path.join(A, "Art/FullBody/tezca_prince_happy.png"), -1)


def pleased(a):
    """The same picture with his eyes closed in a big grin, and a blush."""
    a = a.copy(); ox, oy = 250, 60
    m = np.zeros(a.shape[:2], np.uint8)
    for pts in ([(158, 310), (164, 294), (180, 287), (208, 291), (221, 304), (222, 324), (214, 338), (194, 338), (178, 330), (168, 318)],
                [(276, 290), (284, 274), (302, 263), (326, 259), (352, 256), (354, 266), (344, 280), (340, 304), (322, 314), (302, 315), (284, 306)]):
        cv2.fillPoly(m, [np.array(pts) + (ox, oy)], 255)
    # every dark lash pixel near the eyes goes too, but not the two spots above his brows
    near = cv2.dilate(m, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (31, 31)))
    for c, r in (((203, 274), (15, 15)), ((281, 249), (15, 16))): cv2.ellipse(near, (c[0] + ox, c[1] + oy), r, 0, 0, 360, 0, -1)
    near[:, 222 + ox:270 + ox] = 0; near[334 + oy:, :] = 0; near[318 + oy:, 270 + ox:] = 0
    dark = ((a[..., :3].max(2) < 175) & (near > 0)).astype(np.uint8) * 255
    m = cv2.dilate(m | dark, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7)))
    for c, r in (((203, 274), (13, 14)), ((281, 249), (13, 15))): cv2.ellipse(m, (c[0] + ox, c[1] + oy), r, 0, 0, 360, 0, -1)
    y0, y1, x0, x1 = 300, 420, 380, 640
    a[y0:y1, x0:x1, :3] = cv2.inpaint(a[y0:y1, x0:x1, :3].copy(), m[y0:y1, x0:x1], 7, cv2.INPAINT_TELEA)
    soft = cv2.GaussianBlur(a[..., :3], (0, 0), 3); w = cv2.GaussianBlur(cv2.erode(m, np.ones((5, 5), np.uint8)), (0, 0), 2)[..., None] / 255.0
    f = a[..., :3] * (1 - w) + soft * w
    yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]].astype(np.float32)
    for cx, cy, rx, ry in ((192, 348, 30, 13), (334, 322, 34, 15)):
        b = np.exp(-(((xx - cx - ox) / rx) ** 2 + ((yy - cy - oy) / ry) ** 2))[..., None] * 0.5
        f = f * (1 - b) + np.array([70, 88, 238], np.float32) * b
    K = 4; big = np.zeros(((y1 - y0) * K, (x1 - x0) * K), np.uint8)
    for p0, p1, p2, flick in (((166, 322), (188, 288), (219, 316), (158, 313)), ((284, 302), (306, 260), (345, 282), (354, 272))):   # the lids
        t = np.linspace(0, 1, 160)[:, None]; P = (1 - t) ** 2 * np.array(p0) + 2 * t * (1 - t) * np.array(p1) + t ** 2 * np.array(p2)
        for q, s in zip(P, t[:, 0]): cv2.circle(big, tuple(int(v) for v in ((q + (ox - x0, oy - y0)) * K)), int(K * (1.1 + 1.9 * np.sin(np.pi * s))), 255, -1, cv2.LINE_AA)
        end = np.array(p0 if flick[0] < p0[0] else p2)
        for s in np.linspace(0, 1, 40): q = end * (1 - s) + np.array(flick) * s; cv2.circle(big, tuple(int(v) for v in ((q + (ox - x0, oy - y0)) * K)), int(K * (1.7 - 1.2 * s)), 255, -1, cv2.LINE_AA)
    l = cv2.resize(big, (x1 - x0, y1 - y0), interpolation=cv2.INTER_AREA)[..., None] / 255.0
    f[y0:y1, x0:x1] = f[y0:y1, x0:x1] * (1 - l) + np.array([22, 26, 40], np.float32) * l
    a[..., :3] = f.clip(0, 255).astype(np.uint8); return a


def frame(a):
    a = a.astype(np.float32); al = a[..., 3:] / 255; pm = np.dstack([a[..., :3] * al, al])
    xs = np.where((a[75:75 + SPAN, :, 3] > 40).any(0))[0]; x0 = int(round((xs[0] + xs[-1]) / 2 - SPAN / 2))
    c = np.zeros((SPAN, SPAN, 4), np.float32); a0, a1 = max(0, x0), min(a.shape[1], x0 + SPAN)
    c[:, a0 - x0:a1 - x0] = pm[TOP:TOP + SPAN, a0:a1]
    return cv2.resize(c, (S, S), interpolation=cv2.INTER_AREA)


def card(w):
    y, x = np.mgrid[0:S, 0:S].astype(np.float32); t = np.clip(1 - np.hypot(x - S * .5, y - S * .42) / (S * .62), 0, 1)[..., None] ** 1.3
    g = np.array([20, 14, 16], np.float32) * (1 - t) + np.array([30, 92, 122], np.float32) * t
    return (w[..., :3] + g * (1 - w[..., 3:])).clip(0, 255).round().astype(np.uint8)


def cut(w):
    f = np.ones((S, 1), np.float32); n = int(S * .14); u = np.linspace(1, 0, n); f[S - n:, 0] = u * u * (3 - 2 * u)
    al = w[..., 3] * f; rgb = w[..., :3] / np.maximum(w[..., 3:], 1e-3)
    return np.dstack([np.where(al[..., None] > 0.002, rgb, 0), al * 255]).clip(0, 255).round().astype(np.uint8)


if __name__ == "__main__":
    w, p = frame(SRC), frame(pleased(SRC))
    cv2.imwrite(os.path.join(A, "Art/Portraits/tezca_prince.png"), card(w))
    cv2.imwrite(os.path.join(A, "Resources/HomeCutouts/tezca_prince.png"), cut(w))
    cv2.imwrite(os.path.join(A, "Resources/Reactions/tezca_prince_pleased.png"), cut(p))
