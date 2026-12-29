"""Tavi's standing art (owner, 29 Dec 2026): cleans the new picture and makes his full body, card, Home cut-out and tap face
from it, so all four match.   python3 Tools/art/tavi_upright.py"""
import os
import cv2, numpy as np
from prince_wave import A, S, card, cut
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = cv2.imread(os.path.join(HERE, "painted_source/tavi_upright_neutral.png"), -1)
X0, Y0, SPAN = 230, 6, 570     # the bust on his card: his face in the middle, both ears inside the narrow card


def clean(a):
    """White paper left in the gaps (jade ring, tassel, neck, cape, kilt) and along the outline goes see-through."""
    a = a.copy(); al = a[..., 3]; b = a[..., :3].astype(np.float32); mn = b.min(2); sat = b.max(2) - mn
    near = cv2.distanceTransform((al > 40).astype(np.uint8), cv2.DIST_L2, 3)
    keep = np.zeros(al.shape, np.uint8)                        # pale paint that is really his: the conch, the wrist wrap, the cape's hem
    cv2.fillPoly(keep, [np.array([(160, 200), (284, 200), (290, 300), (290, 365), (312, 480), (312, 520), (222, 520), (205, 365), (160, 300)])], 1)
    cv2.fillPoly(keep, [np.array([(318, 520), (385, 460), (412, 492), (335, 562)])], 1)
    white = ((mn > 205) & (sat < 38) & (al > 40)).astype(np.uint8); k, l, st, _ = cv2.connectedComponentsWithStats(white, connectivity=8)
    gap = np.zeros(al.shape, np.uint8)
    for i in range(1, k):
        x, y, w, h, n = st[i]
        if n >= 25 and not keep[l == i].all() and not (x > 440 and x < 560 and 130 < y < 170): gap[l == i] = 1
    cv2.circle(gap, (706, 615), 5, 1, -1)
    gap = cv2.dilate(gap, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7)))
    whisk = np.zeros(al.shape, np.uint8); whisk[160:250, 380:452] = 1; whisk[195:225, 575:670] = 1     # his whiskers stay pale
    edge = ((near < 3.5) & (sat < 60) & (mn > 150) & (whisk == 0)).astype(np.uint8)
    m = ((gap | edge) & (1 - keep)) > 0
    t = np.clip((246 - mn) / (246 - 105), 0, 1)                # how much paint there is over the white
    rgb = (b - 246 * (1 - t[..., None])) / np.maximum(t[..., None], 0.25)
    b[m] = np.clip(rgb, 0, 255)[m]; na = al.astype(np.float32); na[m] *= t[m]; na[na < 14] = 0
    k, l, st, _ = cv2.connectedComponentsWithStats((na > 14).astype(np.uint8), connectivity=8)
    for i in range(1, k):
        if st[i][4] < 60: na[l == i] = 0                       # specks and a loose dash
    a[..., :3] = b.round().astype(np.uint8); a[..., 3] = na.round().astype(np.uint8); a[a[..., 3] == 0] = 0
    return a


def pleased(a):
    """Eyes closed in a smile, a wider mouth and a blush, drawn at 4 times the size."""
    a = a.copy(); x0, y0, x1, y1 = 420, 115, 580, 235; K = 4
    c = cv2.resize(a[y0:y1, x0:x1, :3], None, fx=K, fy=K, interpolation=cv2.INTER_CUBIC).astype(np.float32)
    P = lambda p: ((p[0] - x0) * K, (p[1] - y0) * K)
    H, W = c.shape[:2]; yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); mask = np.zeros((H, W), np.uint8)
    for (cx, cy), (rx, ry), ang in (((457, 151), (17, 17), 8), ((533, 149), (20, 16), -8), ((448, 134), (11, 8), 25), ((526, 133), (15, 8), -25)):   # his eyes, and his stern brows
        cv2.ellipse(mask, tuple(int(v) for v in P((cx, cy))), (rx * K, ry * K), ang, 0, 360, 255, -1)
    small = cv2.resize(mask, None, fx=.5, fy=.5, interpolation=cv2.INTER_AREA); half = cv2.resize(c.clip(0, 255).astype(np.uint8), None, fx=.5, fy=.5, interpolation=cv2.INTER_AREA)
    fill = cv2.resize(cv2.inpaint(half, (small > 20).astype(np.uint8) * 255, 9, cv2.INPAINT_TELEA), (W, H), interpolation=cv2.INTER_CUBIC).astype(np.float32)
    fill = cv2.GaussianBlur(fill, (0, 0), 3)
    # the fur's grain, borrowed from his forehead
    pat = cv2.resize(a[92:122, 470:530, :3], None, fx=K, fy=K, interpolation=cv2.INTER_CUBIC).astype(np.float32); pat -= cv2.GaussianBlur(pat, (0, 0), 14)
    grain = np.zeros_like(c)
    for cx, cy in ((457, 151), (533, 149)):
        px, py = P((cx, cy)); h, w = pat.shape[:2]; ty = int(py - h / 2); tx = int(px - w / 2); sx = max(0, -tx); ex = min(w, W - tx)
        grain[ty:ty + h, tx + sx:tx + ex] = pat[:, sx:ex]
    w = cv2.GaussianBlur(mask, (0, 0), 6)[..., None] / 255.0
    c = c * (1 - w) + (fill + grain * 0.55) * w
    # the corners of his mouth go up
    dy = np.zeros((H, W), np.float32)
    for (mx, my), up in (((466, 207), 3.2), ((512, 208), 3.6)):
        px, py = P((mx, my)); dy += up * K * np.exp(-(((xx - px) / (9 * K)) ** 2 + ((yy - py) / (8 * K)) ** 2))
    c = cv2.remap(c, xx, yy + dy, cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
    for (bx, by), rx, ry in (((446, 176), 12, 6), ((552, 175), 14, 6)):
        px, py = P((bx, by)); q = np.exp(-(((xx - px) / (rx * K)) ** 2 + ((yy - py) / (ry * K)) ** 2))[..., None] * 0.42
        c = c * (1 - q) + np.array([80, 92, 232], np.float32) * q
    lid = np.zeros((H, W), np.uint8)
    for p0, p1, p2, fl in (((445, 156), (457, 139), (470, 155), (441, 153)), ((519, 155), (533, 137), (549, 153), (553, 149))):
        t = np.linspace(0, 1, 300)[:, None]; Q = (1 - t) ** 2 * np.array(p0) + 2 * t * (1 - t) * np.array(p1) + t ** 2 * np.array(p2)
        for q, s in zip(Q, t[:, 0]): cv2.circle(lid, tuple(int(round(v)) for v in P(q)), int(round(K * (0.55 + 0.95 * np.sin(np.pi * s)))), 255, -1, cv2.LINE_AA)
        end = np.array(p0 if fl[0] < p0[0] else p2)
        for s in np.linspace(0, 1, 60): cv2.circle(lid, tuple(int(round(v)) for v in P(end * (1 - s) + np.array(fl) * s)), max(1, int(round(K * (0.75 - 0.5 * s)))), 255, -1, cv2.LINE_AA)
    q = lid[..., None] / 255.0; c = c * (1 - q) + np.array([20, 26, 40], np.float32) * q
    a[y0:y1, x0:x1, :3] = cv2.resize(c.clip(0, 255), (x1 - x0, y1 - y0), interpolation=cv2.INTER_AREA).round().astype(np.uint8)
    return a


def frame(a):
    a = a.astype(np.float32); al = a[..., 3:] / 255; pm = np.dstack([a[..., :3] * al, al])
    w = cv2.resize(pm[Y0:Y0 + SPAN, X0:X0 + SPAN], (S, S), interpolation=cv2.INTER_CUBIC)
    w[..., 3] = w[..., 3].clip(0, 1); w[..., :3] = np.minimum(w[..., :3].clip(0, 255), w[..., 3:] * 255); return w


if __name__ == "__main__":
    a = clean(SRC); ys, xs = np.where(a[..., 3] > 14)
    cv2.imwrite(os.path.join(A, "Art/FullBody/tavi.png"), a[max(0, ys.min() - 3):ys.max() + 4, max(0, xs.min() - 3):xs.max() + 4])
    w, p = frame(a), frame(pleased(a))
    cv2.imwrite(os.path.join(A, "Art/Portraits/tavi.png"), card(w))
    cv2.imwrite(os.path.join(A, "Resources/HomeCutouts/tavi.png"), cut(w))
    cv2.imwrite(os.path.join(A, "Resources/Reactions/tavi_pleased.png"), cut(p))
