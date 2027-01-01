"""Chapter XI: the lake run very low in two scene paintings (causeway_siege, and reeds -> reeds_low).
The water is found in the picture, a bed of drying mud is laid in the same perspective, and the deepest channels keep
the painting's own water. Nothing but the water is touched. Run from the repository root:  python3 Tools/art/low_lake_scenes.py [out dir]"""
import sys, subprocess, io
import numpy as np, cv2
B = "Assets/Aetherweave/Art/Backgrounds/"; REV = "194170f"   # the paintings as they were before this script
OUT = sys.argv[1] + "/" if len(sys.argv) > 1 else B
step = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def original(n):
    return cv2.imdecode(np.frombuffer(subprocess.check_output(["git", "show", REV + ":" + B + n]), np.uint8), 1).astype(np.float32)[:, :, ::-1] / 255
def noise(X, Z, f, seed, octaves=4):
    r = np.random.default_rng(seed); out = 0; amp = 1; tot = 0
    for o in range(octaves):
        g = r.random((256, 256)).astype(np.float32); u = (X * f * 2 ** o + 1000.3 * (o + 1)) % 256; v = (Z * f * 2 ** o + 777.7 * (o + 1)) % 256
        out = out + amp * cv2.remap(g, u.astype(np.float32), v.astype(np.float32), cv2.INTER_CUBIC, borderMode=cv2.BORDER_WRAP); tot += amp; amp *= 0.5
    return out / tot
def poly(h, w, pts, soft=3):
    m = np.zeros((h, w), np.uint8); cv2.fillPoly(m, [np.int32([[x * w / 1920, y * h / 1080] for x, y in pts])], 255); return cv2.GaussianBlur(m, (0, 0), soft).astype(np.float32) / 255

def lower(im, water, horizon, keep, channel, sun, seed, haze, nearwater=0.0):
    """water: where the painting has water (0..1). keep: how much of it stays. channel: list of (x, y, radius x, radius y) the last water holds to."""
    h, w = im.shape[:2]; yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); px = 1920 / w; x = xx * px; y = yy * px
    Z = 260.0 / np.maximum(y - horizon, 2.0); X = (x - 960) * Z / 420.0
    shore = cv2.distanceTransform((water > 0.5).astype(np.uint8), cv2.DIST_L2, 5) * px / np.maximum((y - horizon) * 0.22, 2.5)   # in steps of depth, so far banks are thinner
    n = noise(X, Z, 1.15, seed, 5); ridge = noise(X * 0.5, Z * 1.7, 2.1, seed + 3, 4); deep = np.zeros_like(x)
    for cx, cy, rx, ry in channel: deep = np.maximum(deep, np.exp(-(((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2)))
    depth = (n - 0.5) * 1.5 + (ridge - 0.5) * 0.7 + 0.95 * deep - 0.06 + keep
    edge = 0.025; pond = step(depth, -edge, edge)
    # the bed: silt taken from the painted shore of bg_reeds, paler and finely cracked where it has dried, dark and shining where it is wet
    def laid(tex, size, lod):
        S = tex.shape[0]; out = np.zeros_like(im); tot = np.zeros((h, w, 1), np.float32); foot = np.maximum(Z / 420.0, Z * Z / 260.0 * 0.6) * S / size * px
        for k, blur in enumerate(lod):
            t = cv2.GaussianBlur(np.tile(tex, (3, 3, 1)), (0, 0), max(blur, 0.01))[S:2 * S, S:2 * S]; q = np.exp(-(np.log2(np.maximum(foot, 0.35) / max(blur * 1.6, 0.5)) / 0.9) ** 2)[:, :, None] + 1e-5
            out += q * cv2.remap(t, ((X * S / size) % S).astype(np.float32), ((Z * S / size) % S).astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP); tot += q
        return out / tot
    bedtex = laid(shore_tile(), 0.62, (0, 1.2, 3, 8, 20)); tex = cv2.imread(MUD)[:, :, ::-1].astype(np.float32) / 255; tex /= tex.reshape(-1, 3).mean(0); cracks = np.clip(laid(tex, 0.46, (0, 2, 5, 12, 30)).mean(2), 0.45, 1.15)[..., None]
    dry = step(-depth, 0.16, 0.66); wet = step(-depth, 0.20, 0.0); grain = bedtex * (1 - 0.42 * (1 - cracks) * dry[..., None])
    a, b, c = np.array([0.50, 0.37, 0.24]), np.array([0.70, 0.54, 0.36]), np.array([0.33, 0.26, 0.19])
    col = a * (1 - dry[..., None]) + b * dry[..., None]; col = col * (1 - 0.8 * wet[..., None]) + c * 0.8 * wet[..., None]; col = col * grain * (0.84 + 0.34 * noise(X, Z, 3.3, seed + 9, 4))[..., None] * np.array(sun)
    lit = cv2.Sobel(cv2.GaussianBlur(depth, (0, 0), 2.0 / px), cv2.CV_32F, 1, 0) * 5 - cv2.Sobel(cv2.GaussianBlur(depth, (0, 0), 2.0 / px), cv2.CV_32F, 0, 1) * 5; col = col * (1 + np.clip(lit, -0.16, 0.20))[..., None]
    # damp scum of green at the waterline; a skin of sky on the wet silt
    scum = step(noise(X, Z, 4.1, seed + 21, 4), 0.50, 0.68) * step(-depth, 0.34, 0.06) * 0.55; col = col * (1 - scum[..., None]) + np.array([0.36, 0.42, 0.17]) * grain * scum[..., None]
    sky = cv2.GaussianBlur(im, (0, 0), 14 / px); col = col * (1 - 0.34 * wet[..., None]) + sky * 0.34 * wet[..., None]
    far = np.exp(-(y - horizon) / 42.0)[..., None]; col = col * (1 - 0.62 * far) + np.array(haze) * 0.62 * far
    col = np.clip(col, 0, 1); paint = cv2.bilateralFilter(col.astype(np.float32), 0, 0.05, 1.6 / px)
    # what water is left: the painting's own, a little browner at its edges
    thin = step(depth, 0.30, 0.0)[..., None]; pool = im * (1 - 0.42 * thin) + np.array([0.42, 0.36, 0.24]) * 0.42 * thin
    bed = paint * (1 - pond[..., None]) + pool * pond[..., None]; rim = (pond * (1 - pond) * 4)[..., None]; bed = bed * (1 - 0.12 * rim)
    bank = step(shore, 1.1, 0.0)[..., None]; bed = bed * (1 - 0.06 * bank * (1 - pond[..., None]))   # the islands stand on their own shade now
    return np.clip(im * (1 - water[..., None]) + bed * water[..., None], 0, 1)

import glob
MUD = glob.glob("Assets/**/tex_mud_cracked.png", recursive=True)[0]
def shore_tile(S=1024, size=0.62):
    """The pebbled silt at the front of bg_reeds, seen from straight above, evened out, mirrored so it repeats."""
    global _tile
    if _tile is None:
        im = original("bg_reeds.jpg"); q = im.shape[1] / 1920; z0, z1 = 260.0 / (1062 - 490), 260.0 / (925 - 490); n = S // 2; Z, X = np.mgrid[0:n, 0:n].astype(np.float32) / n; Z = z0 + (z1 - z0) * Z; X = -0.62 + (z1 - z0) * 2.4 * X
        t = cv2.remap(im, ((960 + X / Z * 420) * q).astype(np.float32), ((490 + 260 / Z) * q).astype(np.float32), cv2.INTER_AREA); t = t / np.maximum(cv2.GaussianBlur(t, (0, 0), 60), 0.05); t = 1 + 0.7 * (t - 1); t = np.concatenate([t, t[:, ::-1]], 1); _tile = np.concatenate([t, t[::-1]], 0).astype(np.float32); _tile = np.clip(_tile, 0.5, 1.5)
    return _tile
_tile = None
def save(n, im): cv2.imwrite(OUT + n, np.uint8(im[:, :, ::-1] * 255 + 0.5), [cv2.IMWRITE_JPEG_QUALITY, 92])
def tidy(m, r=1.2): m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, np.ones((5, 5))); return cv2.GaussianBlur(m, (0, 0), r)

def causeway():
    im = original("bg_causeway_siege.jpg"); h, w = im.shape[:2]; r, g, b = im[..., 0], im[..., 1], im[..., 2]; lum = im.mean(2)
    area = np.maximum.reduce([poly(h, w, p) for p in ([(0, 522), (830, 519), (870, 600), (700, 660), (560, 720), (420, 800), (250, 850), (60, 760), (0, 640)], [(1100, 536), (1500, 540), (1920, 548), (1920, 690), (1720, 800), (1540, 820), (1400, 745), (1250, 650), (1110, 600)], [(950, 678), (1150, 678), (1150, 735), (1000, 720)])])
    blue = step(b - r, 0.02, 0.10) * step(b - g, -0.10, -0.035); spark = step(lum, 0.62, 0.78) * step(np.abs(r - b), 0.22, 0.08)
    m = tidy(np.maximum(blue, spark) * area); save("bg_causeway_siege.jpg", lower(im, m, 508, -0.27, [(120, 610, 250, 20), (480, 545, 330, 11), (330, 790, 170, 28), (1330, 575, 260, 12), (1800, 640, 210, 26), (1500, 760, 120, 18)], (1.12, 1.08, 1.0), 5, (0.62, 0.66, 0.62))); return m
def reeds():
    im = original("bg_reeds.jpg"); h, w = im.shape[:2]; r, g, b = im[..., 0], im[..., 1], im[..., 2]
    area = np.maximum.reduce([poly(h, w, p, 4) for p in ([(160, 520), (700, 528), (1150, 535), (1180, 548), (990, 572), (1000, 590), (1210, 600), (1215, 622), (1345, 615), (1400, 608), (1620, 636), (1600, 690), (1480, 720), (1560, 800), (1640, 850), (1600, 990), (1300, 1000), (800, 1000), (420, 1000), (250, 980), (230, 800), (250, 690), (560, 688), (712, 660), (800, 622), (770, 585), (560, 570), (420, 545), (200, 548)], [(1400, 505), (1660, 490), (1660, 520), (1470, 525), (1480, 550), (1420, 556)])])
    green = step(g - np.maximum(r * 0.97, b + 0.05), 0.025, 0.075); gold = step(r - b, 0.34, 0.46) * step(-y_of(h, w), -700, -640); Y = y_of(h, w); m = tidy(np.maximum(area * (1 - np.maximum(green, gold)), poly(h, w, [(600, 705), (1230, 705), (1390, 850), (1440, 990), (560, 990), (540, 800)], 16)), 1.5) * step(-Y, -965, -850)
    save("bg_reeds_low.jpg", lower(im, m, 490, -0.24, [(900, 590, 230, 14), (1050, 690, 330, 30), (560, 745, 160, 18), (1500, 530, 180, 9), (1450, 780, 110, 20)], (1.14, 1.02, 0.86), 12, (0.74, 0.66, 0.56))); return m
def y_of(h, w): return np.repeat(np.arange(h, dtype=np.float32)[:, None] * 1920 / w, w, 1)
if __name__ == "__main__": 
    for f, n in ((causeway, "a"), (reeds, "b")):
        m = f()
        if len(sys.argv) > 1: cv2.imwrite(OUT + "mask_" + n + ".png", np.uint8(m * 255))
