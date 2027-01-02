#!/usr/bin/env python3
"""The 28 fish, painted by numpy: scales, fin rays, a wet light, real eyes (Kyle, 2 Jan 2027: the flat ones looked too simple). They replace
stand_ins.py's in Resources/Hearth/Fish, heads to the right, until Muse's of the same names come.
   python3 Tools/art/fishing/fish.py [id ...]   (needs pillow, numpy, scipy)
A body runs from its tail (t 0) to its nose (t 1); v is 1 at its back and -1 at its belly. Heights are parts of its length."""
import os, sys, zlib
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.interpolate import PchipInterpolator as P
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/Fish'); W, H, L, X0, YC = 1700, 1300, 1120., 420., 690.
Y, X = np.mgrid[0:H, 0:W].astype(float)
C = lambda s: np.array([int(s[i:i + 2], 16) for i in (1, 3, 5)], float)
def soft(d, k=.02): return np.clip(.5 + d / k, 0, 1)
def mix(c, d, m): m = np.clip(m, 0, 1)[..., None]; return c * (1 - m) + (C(d) if isinstance(d, str) else d) * m
def saw(a): return abs((a % 1) * 2 - 1)
class Fish:
    def __init__(f, name, U, D, peak=.62, ped=.05, nose=.02, wave=0., cols=('#556', '#99a', '#fff'), full=.55):
        f.name, f.rng = name, np.random.default_rng(zlib.crc32(name.encode())); ts = [-.01, .0, .13, peak - .2, peak, min(.9, peak + .24), .975, 1.0]; k = lambda M: [ped * .98, ped, ped * 1.18 + M * .06, M * .86, M, M * full + nose, nose * 1.35, nose * .2]
        if full > .7: ts = [-.01, .0, .13, peak - .2, peak, .895, .95, .982, 1.0]; k = lambda M: [ped * .98, ped, ped * 1.18 + M * .06, M * .86, M, M * full, M * full * .80, M * full * .53, nose * .3]   # a blunt, round head
        f.U, f.D = P(ts, k(U)), P(ts, k(D)); f.wave = wave; f.rgb = np.zeros((H, W, 3)); f.a = np.zeros((H, W)); f.t = (X - X0) / L; f.cols = cols; f.mid = YC - wave * L * np.sin(np.clip(f.t, -.3, 1.05) * 5.2 + .6); f.noise = lambda s, q=None: (lambda n: n / n.std())(nd.gaussian_filter(f.rng.standard_normal((H, W)), (s, q or s)))
        tt = np.clip(f.t, 0, 1); f.hu, f.hd = np.maximum(f.U(tt), 1e-4) * L, np.maximum(f.D(tt), 1e-4) * L; dy = f.mid - Y; f.v = np.where(dy > 0, dy / f.hu, dy / f.hd); f.inn = (f.t > 0) & (f.t < 1)
    def over(f, c, a): a = np.clip(a, 0, 1); n = a + f.a * (1 - a); f.rgb = np.where(n[..., None] > 1e-4, (c * a[..., None] + f.rgb * (f.a * (1 - a))[..., None]) / np.maximum(n, 1e-4)[..., None], f.rgb); f.a = n
    def edge(f, t, top): t = np.clip(t, 0, 1); m = YC - f.wave * L * np.sin(t * 5.2 + .6); return m - f.U(t) * L if top else m + f.D(t) * L
    def fin(f, t0, t1, heights, top=True, sweep=-.5, rays=14, col='#889', tip=None, notch=0., alpha=.9, deep=.25):
        """Along the back or the belly from t0 to t1; heights at even steps, parts of the length; sweep: how far it leans back."""
        hh = P(np.linspace(0, 1, len(heights)), heights); s = 1 if top else -1; u = np.clip((f.t - t0) / (t1 - t0), 0, 1); q = np.zeros_like(u)
        for _ in range(9):
            uu = np.clip(u, 0, 1); hq = np.maximum(hh(uu), 1e-3) * L * (1 - notch * (1 - saw(uu * rays)) ** 1.5); q = s * (f.edge(t0 + uu * (t1 - t0), top) - Y) / hq; u = (f.t - t0 - sweep * np.clip(q, 0, 1.2) * hq / L) / (t1 - t0)
        m = soft(1 - q, .03) * (q > -deep) * soft(u, .012) * soft(1 - u, .012); f.ray(m, u * rays, q, col, tip, alpha)
    def ray(f, m, r, q, col, tip, alpha):
        c = np.zeros((H, W, 3)) + C(col); c = mix(c, tip or col, np.clip(q, 0, 1) ** 1.5); line = np.cos(r * 2 * np.pi); l = .80 + .24 * np.clip(line, 0, 1) ** 3 - .20 * np.clip(-line, 0, 1) ** 2 + .05 * np.cos(r * 6 * np.pi) + .05 * f.noise(9); l *= 1 - .28 * np.clip(.35 - q, 0, 1) / .35; c = c * l[..., None] + (np.clip(line, 0, 1) ** 8 * 22)[..., None]
        f.over(c, m * (alpha - .26 * alpha * np.clip(q, 0, 1) * np.clip(-line, 0, 1)))
    def tail(f, long=.2, high=.17, fork=.5, col='#889', tip=None, rays=13, low=1., up=1., alpha=.93):
        yc = f.edge(0., True) * .5 + f.edge(0., False) * .5; hb = (f.U(0.) + f.D(0.)) * L * .5; x = X0 + 10 - X; w = np.zeros((H, W))
        q = np.clip(x / (long * L), 0, 1.4)
        for _ in range(6):
            sp = hb + (high * L * np.where(Y < yc, up, low) - hb) * np.clip(q, 0, 1.2) ** .85; w = (Y - yc) / np.maximum(sp, 1); ln = long * L * (1 - fork * (1 - np.clip(abs(w), 0, 1) ** 1.25)) * np.where(w > 0, np.where(low > 1, 1 + (low - 1) * .0, 1), 1); q = x / ln
        f.ray(soft(1 - q, .03) * (x > 0) * soft(1 - abs(w), .04), w * rays * .5, q, col, tip, alpha)
    def skin(f, paint=None, scales=(.5, 44, 13), head=.77, sheen=1., metal=.3, rough=1.):
        t, v = f.t, f.v; a, m, b = f.cols; c = np.zeros((H, W, 3)) + C(m); c = mix(c, a, soft(v - .28, .75)); c = mix(c, b, soft(-.22 - v, .62)); c *= (1 + .055 * f.noise(26) + .035 * f.noise(7))[..., None]; z = np.sqrt(np.clip(1 - v * v, 0, 1)); hg = np.zeros((H, W))
        if scales[0] > 0:
            amp, nx, ny = scales; r = np.arcsin(np.clip(v, -1, 1)) / (np.pi / 2) * ny; best = np.full((H, W), -1e9); d = np.full((H, W), .5)   # round scales, each lying over the one behind it
            for dr in (-1, 0, 1):
                R0 = np.floor(r) + dr; off = .5 * (R0 % 2)
                for dc in (0, 1): cx = np.floor(t * nx - off) + dc + off; e = np.hypot((t * nx - cx) / 1.02, (r - R0 - .5) / .98); on = (e < 1) & (cx > best); best = np.where(on, cx, best); d = np.where(on, e, d)
            arc = np.clip((d - .55) / .45, 0, 1) ** 2; body = soft(head - t - .03 * np.cos(v * 2.2), .05) * soft(.95 - abs(v), .1); hg = (1 - arc) * 5 * amp * body; c *= (1 - .32 * amp * np.clip((d - .80) / .2, 0, 1) * body + .15 * amp * np.clip(1 - d * 2.2, 0, 1) * body)[..., None]
        if paint: c = paint(c, t, v, f)
        hg = nd.gaussian_filter(hg + .5 * rough * f.noise(3), 1.5); gy, gx = np.gradient(hg); sl = np.where(v > 0, f.U.derivative()(np.clip(t, 0, 1)), -f.D.derivative()(np.clip(t, 0, 1))) * abs(v); nx, ny, nz = np.clip(sl, -1, 1) * .7 - gx * .6, -v - gy * .6, z + .12; n = np.sqrt(nx * nx + ny * ny + nz * nz); nx, ny, nz = nx / n, ny / n, nz / n
        l = np.clip(nx * -.18 + ny * -.66 + nz * .72, 0, 1); sp = np.clip(nx * -.10 + ny * -.50 + nz * .86, 0, 1); rim = np.clip(ny, 0, 1) ** 2; c = c * (.40 + .78 * l)[..., None] + c * (rim * .20)[..., None] * np.array([.8, 1.05, 1.1]) + ((sp ** 26) * 120 * sheen + (sp ** 7) * 34 * metal)[..., None] * np.array([1, .99, .95])
        g = head; gill = t - g + .055 * (1 - np.clip(v * 1.15 + .08, -1, 1) ** 2) * -1 + .03; line = np.exp(-(gill / .0042) ** 2) * (abs(v + .05) < .80); c *= (1 - .55 * line)[..., None]; c += (np.exp(-((gill - .012) / .008) ** 2) * (abs(v + .05) < .74) * 26)[..., None]; f.gill = gill
        al = soft(1 - abs(v), .03) * f.inn; e = np.clip((abs(v) - .90) / .10, 0, 1); c *= (1 - .34 * e)[..., None]; f.over(c, nd.gaussian_filter(al, .8))
    def at(f, t, v): return X0 + t * L, (lambda m: m - v * (f.U(t) if v > 0 else f.D(t)) * L)(YC - f.wave * L * np.sin(t * 5.2 + .6))
    def eye(f, t, v, r, iris='#e8c860', pupil=.52, ring='#2a2420'):
        x, y = f.at(t, v); r *= L; d = np.hypot(X - x, Y - y) / r; an = np.arctan2(Y - y, X - x); c = np.zeros((H, W, 3)) + C(iris); c *= (1.02 - .38 * np.clip((d - .55) / .45, 0, 1) + .10 * np.sin(an * 23) * (d > pupil) - .22 * (Y - y) / r * -1 * -1)[..., None]; c = mix(c, ring, soft(d - .88, .12)); c = mix(c, '#0a0808', soft(pupil - d, .06)); h = np.hypot(X - x + .24 * r, Y - y + .30 * r) / r; c = mix(c, '#ffffff', soft(.20 - h, .08)); h2 = np.hypot(X - x - .26 * r, Y - y - .28 * r) / r; c = mix(c, '#bfe4ee', soft(.10 - h2, .10) * .6); s = np.exp(-((d - 1.12) / .13) ** 2) * (f.a > .5) * .45; f.rgb *= (1 - s)[..., None]; f.over(c, soft(1 - d, .05))
    def mouth(f, t, v=-.12, drop=.05, open_=0., lip=None, teeth=0, up=False):
        """From the nose back to t; drop: how far down it runs; open_: how wide, parts of the length."""
        x1, y1 = f.at(.994, 0); y1 += f.D(.985) * L * .2; x0 = X0 + t * L; k = np.clip((x1 - X) / (x1 - x0), 0, 1); yl = y1 + drop * L * k ** 1.25; on = (X > x0) & (X < x1 + 14); gap = open_ * L * (1 - k) ** .7 * (k < 1); m = on * soft((3.0 + gap * .5) - abs(Y - yl - gap * .5), 2.); f.rgb = mix(f.rgb, '#2a1014' if open_ else '#1c1210', m * (f.a > .3) * .92)
        for s, w in ((-1, .42), (1, .34)): f.rgb += (on * np.exp(-((Y - yl - (gap if s > 0 else 0) - s * 8) / 4.5) ** 2) * 255 * .14 * (f.a > .4))[..., None] * (1 if not lip else C(lip) / 190)
        if teeth:
            for s in (-1, 1): e = yl + (0 if s < 0 else gap); z = (X / (L * .0125)) % 1; hgt = L * .016 * (1 - abs(z * 2 - 1)) * teeth; m = on & (k < .93) & (((Y - e) * (-s) > -1) & ((Y - e) * (-s) < hgt)); f.rgb = mix(f.rgb, '#f6f1e0', nd.gaussian_filter(m.astype(float), .9) * (f.a > .3))
    def pect(f, t, v, long=.12, high=.055, turn=-25, col='#99a', tip=None, rays=9, alpha=.86):
        x, y = f.at(t, v); th = np.radians(turn); dx, dy = x - X, Y - y; q = (dx * np.cos(th) - dy * np.sin(th)) / (long * L); s = (dx * np.sin(th) + dy * np.cos(th)) / (high * L) ; w = s / np.maximum(.12 + .9 * np.sin(np.clip(q, 0, 1) * np.pi * .62) ** .9, .05); m = soft(q, .03) * soft(1 - q - .22 * w * w, .05) * soft(1 - abs(w), .07); sh = nd.gaussian_filter(np.roll(m, (11, -5), (0, 1)), 6) * (f.a > .5); f.rgb *= (1 - .34 * sh)[..., None]; f.ray(m, w * rays * .5, q, col, tip, alpha)
    def save(f, size=768):
        a = f.a; m = a > .5; e = np.exp(-(nd.distance_transform_edt(m) / 2.6) ** 2); f.rgb *= (1 - .42 * e)[..., None]; im = Image.fromarray(np.dstack([f.rgb.clip(0, 255), a * 255]).astype(np.uint8), 'RGBA'); bb = Image.fromarray((a > .04).astype(np.uint8) * 255).getbbox(); im = im.crop(bb); k = size / im.width; im = im.resize((size, max(1, round(im.height * k))), Image.LANCZOS); im.save(os.path.join(OUT, f.name + '.png'), optimize=True); _, y = f.at(.99, 0); print("%s %.2f" % (f.name, (y - bb[1]) / (bb[3] - bb[1])), end='  ', flush=True)
# ---------- markings
def bars(n, dark, lo=.16, hi=.78, k=.5, lean=0.):
    def p(c, t, v, f): z = saw((t - lo + lean * v) / (hi - lo) * n + .5); return mix(c, dark, soft(z - .56 + .05 * f.noise(8), .16) * (t > lo) * (t < hi) * np.clip(v * .9 + .95, 0, 1) * k)
    return p
def spots(dark, size=15, dens=.6, k=.85, lo=-.75, tmax=1.):
    def p(c, t, v, f): n = f.noise(size); return mix(c, dark, soft(n - dens, .22) * soft(v - lo, .3) * soft(tmax - t, .05) * k)
    return p
def dot(t0, v0, r, dark, ring=None):
    def p(c, t, v, f):
        x, y = f.at(t0, v0); d = np.hypot(X - x, Y - y) / (r * L) + .06 * f.noise(7); c = mix(c, ring, soft(1.45 - d, .3) * .8) if ring else c; return mix(c, dark, soft(1 - d, .2) * .92)
    return p
def stripe(v0, w, col, k=.9, a=.02, b=.97):
    return lambda c, t, v, f: mix(c, col, soft(w - abs(v - v0 - .06 * np.sin(t * 5)), w * .7) * soft(t - a, .03) * soft(b - t, .03) * k)
def flecks(col, n=5, d=1.25, k=.9): return lambda c, t, v, f: mix(c, col, soft(f.noise(n) - d, .2) * k)
def zone(fn, col, k=.9): return lambda c, t, v, f: mix(c, col, fn(t, v, f) * k)
def all_(*ps):
    def p(c, t, v, f):
        for q in ps: c = q(c, t, v, f)
        return c
    return p
# ---------- the fish
def mexcl(f): f.tail(.17, .12, 0., '#a39a66', '#d8cf9a'); f.fin(.20, .42, [.02, .10, .09, .05], True, -.35, 10, '#8f8752', '#cfc48c'); f.fin(.16, .36, [.02, .09, .06], False, -.5, 9, '#a79c68', '#d9cf9c'); f.skin(all_(bars(9, '#3a3820', .1, .74, .5), stripe(.12, .05, '#efe6b4', .5)), (.75, 30, 9), .76); f.pect(.70, -.25, .12, .05, -20, '#c9bf8c'); f.eye(.895, .30, .036, '#d9c56a'); f.mouth(.955, drop=.006)
def sword(f):
    yb = f.edge(0., False); q = (X0 + 30 - X) / (.50 * L); m = soft(q, .01) * soft(1 - q, .01) * soft(.022 * L * (1 - q * .82) - abs(Y - yb - .060 * L * np.clip(q * 3, 0, 1) ** .7), 3); f.ray(m, (Y - yb) / (L * .018), q, '#f0a02c', '#f7d23c', .98); e = np.exp(-((abs(Y - yb - .060 * L * np.clip(q * 3, 0, 1) ** .7) - .020 * L * (1 - q * .82)) / 4) ** 2) * (m > .2); f.rgb = mix(f.rgb, '#20120c', e * .8)
    f.tail(.17, .125, .05, '#e07a34', '#f7bd6a'); f.fin(.38, .64, [.10, .15, .14, .09], True, -.45, 11, '#dd6a2c', '#f6c06c'); f.fin(.24, .38, [.03, .09, .04], False, -.6, 8, '#e68a44', '#f8cf90'); f.skin(all_(stripe(.10, .07, '#8e1f16', .9), stripe(.26, .05, '#ffd88a', .6), zone(lambda t, v, f: soft(v + .1, .7) * .5, '#e2451e', .5)), (.8, 34, 9), .78); f.pect(.72, -.2, .12, .05, -20, '#f6c58c'); f.eye(.90, .26, .032, '#f0c65a'); f.mouth(.96, drop=.004)
def juil(f):
    f.tail(.19, .135, .55, '#5d554e', '#8c8276'); f.fin(.60, .72, [.13, .12, .04], True, -.5, 7, '#57504a', '#8a8074'); f.fin(.20, .36, [.02, .05, .03], True, -.9, 5, '#5b534c', '#857a6e'); f.fin(.20, .46, [.04, .08, .07, .03], False, -.5, 15, '#6c635a', '#9d9284'); f.skin(all_(flecks('#37312d', 12, .9, .35), zone(lambda t, v, f: soft(v - .5, .5), '#3b3532', .5)), (0, 1, 1), .76, 1.5, .2, .7); f.pect(.72, -.55, .13, .045, -28, '#6a6058', '#9a8f82'); f.eye(.905, .42, .017, '#c9b070'); f.mouth(.94, drop=.018)
    for (x1, y1), (cx, cy), (x0, y0), w in (((.66, .33), (.93, .35), (.975, .0), 7), ((.80, .30), (.96, .26), (.965, .03), 5), ((1.10, -.16), (1.06, -.02), (.985, -.03), 6)):
        T = np.linspace(0, 1, 120); px = (1 - T) ** 2 * x0 + 2 * T * (1 - T) * cx + T * T * x1; py = (1 - T) ** 2 * y0 + 2 * T * (1 - T) * cy + T * T * y1; d = np.full((H, W), 99.)
        for a, b, k in zip(px, py, T): bx, by = X0 + a * L, YC + b * L * .8; d = np.minimum(d, np.hypot(X - bx, Y - by) / (w * (1.15 - .85 * k)))
        f.over(np.zeros((H, W, 3)) + C('#b8a68e') * (.75 + .4 * np.clip(1 - d, 0, 1))[..., None], soft(1 - d, .3))
def cich(f, tailc, tip, paint, iris, big=1., th=.15, hump=0., eyev=.34, mouthd=.018, head=.74, sc=(.9, 27, 10), teeth=0, lip=None, mt=.93):
    f.tail(.19, th, .06, tailc, tip); f.fin(.10, .74, [.04, .15 * big, .105, .095, .05], True, -.42, 21, tailc, tip, .22); f.fin(.12, .44, [.04, .15 * big, .08, .03], False, -.5, 12, tailc, tip, .1); f.skin(paint, sc, head); f.fin(.60, .68, [.12, .09, .03], False, -1.1, 5, tailc, tip); f.pect(.68, -.22, .17, .06, -18, tip, None, 10, .7); f.eye(.865, eyev, .030, iris); f.mouth(mt, drop=mouthd, lip=lip, teeth=teeth)
def mojarra(f): cich(f, '#8d7c38', '#cbb45e', all_(bars(7, '#2e2612', .06, .74, .72), dot(.045, .05, .032, '#120e08', '#e9d37a')), '#e0a63c')
def fire(f): cich(f, '#6f7f92', '#c46a4a', all_(bars(6, '#323e50', .08, .72, .45), zone(lambda t, v, f: soft(-.02 - v + (t - .78) * 1.2, .35) * soft(t - .42, .22), '#e8301c', .96), dot(.40, .02, .030, '#10141c', '#8fc4cf'), dot(.735, -.32, .020, '#0d1016', '#79d6d0'), flecks('#7fd3da', 5, 1.5, .6)), '#e8543a')
def quetzal(f): cich(f, '#1b8f7d', '#4fd0b4', all_(zone(lambda t, v, f: soft(t - .60 + .10 * f.noise(22), .28), '#e0402f', .92), zone(lambda t, v, f: soft(-.3 - v, .6) * soft(.72 - t, .3), '#ef7a58', .6), dot(.44, .04, .034, '#0c1a2c', '#37c8c0'), flecks('#1f4fb0', 5, 1.02, .9), flecks('#9ff0e0', 3.4, 1.9, .8)), '#f0a83a', 1.1, .16)
def jaguar(f): cich(f, '#8f7c46', '#d9c686', all_(zone(lambda t, v, f: soft(v - .2, .9), '#a08a4c', .5), spots('#1a120a', 11, .48, .93, -.85), flecks('#e8d79c', 4, 1.7, .6)), '#c8402c', .95, .14, eyev=.42, mouthd=.040, teeth=.8, mt=.875)
def bay(f): cich(f, '#a8822e', '#e0bd5c', all_(dot(.05, .1, .026, '#171008', '#f4e29c'), *[dot(.19 + .135 * i, .08, .019, '#2a1d0a') for i in range(4)], zone(lambda t, v, f: soft(t - .80, .2), '#c99a34', .5)), '#e39a34', .85, .135, eyev=.46, mouthd=.055, sc=(.75, 32, 11), mt=.83)
def eelfin(f, a, b, hi, lo, col, tip): f.fin(a, b, [.001] + hi + [.001], True, -.3, 60, col, tip, 0, .92); f.fin(a, b - .1, [.001] + lo + [.001], False, -.3, 50, col, tip, 0, .92)
def eel(f): f.skin(all_(flecks('#2a1e10', 11, .7, .5), flecks('#8d6c3e', 5, 1.4, .5), zone(lambda t, v, f: soft(-.45 - v, .5), '#b89462', .6)), (0, 1, 1), .87, 1.8, .2, .8); f.eye(.955, .40, .0085, '#c9a860'); f.mouth(.93, drop=.006)
def knife(f): f.fin(.02, .74, [.012, .042, .055, .050, .02], False, -.35, 58, '#b9a486', '#efe2c4', .06, .8); f.skin(all_(bars(13, '#eadcbc', .05, .74, .62, .05), flecks('#3d3026', 8, 1.0, .5)), (.35, 70, 11), .82, 1.3, .6); f.pect(.79, -.25, .07, .026, -20, '#cdb998'); f.eye(.945, .34, .011, '#9fd6ff'); f.mouth(.955, drop=.006)
def moray(f): f.fin(.0, .80, [.02, .045, .05, .05, .03], True, -.3, 70, '#4b7a34', '#a7b350', 0, .97); f.skin(all_(spots('#22401a', 9, .35, .72, -1.2), flecks('#d2cf6a', 4, 1.15, .85), zone(lambda t, v, f: soft(-.5 - v, .5), '#b9bb62', .4)), (0, 1, 1), .80, 1.5, .2); f.eye(.925, .52, .0135, '#efe27a'); f.mouth(.885, drop=.012, open_=.026, teeth=1.1)
def slim(f, tc, tip, paint, iris, er=.028, sc=(.8, 48, 9), sheen=1.3, metal=1., d2=True, th=.115, pc=None, ev=.28):
    f.tail(.17, th, .62, tc, tip); f.fin(.34, .46, [.07, .065, .03], True, -.55, 8, tc, tip, 0, .8)
    if d2: f.fin(.60, .68, [.055, .05, .02], True, -.7, 5, tc, tip, .15, .8)
    f.fin(.16, .44, [.03, .065, .055, .02], False, -.55, 17, tc, tip, 0, .8); f.skin(paint, sc, .80, sheen, metal); f.pect(.77, .05, .13, .035, -12, pc or tip, None, 8, .75); f.eye(.905, ev, er, iris); f.mouth(.955, drop=.008)
def charal(f): slim(f, '#9fb0bb', '#d6e2e8', all_(stripe(.10, .13, '#f7feff', .95), stripe(.27, .03, '#5f7f92', .6), flecks('#6d8796', 3, 1.5, .5)), '#e6e2c0')
def golden(f): slim(f, '#e8a21c', '#ffe07a', all_(stripe(.10, .15, '#fff8cf', .95), stripe(.30, .03, '#b8700e', .6), flecks('#ffffff', 3, 1.7, .8), zone(lambda t, v, f: soft(v - .35, .5), '#d98a12', .45)), '#ffd24a', sheen=2.2, metal=1.6)
def amilotl(f): slim(f, '#bfc9be', '#eef4ec', all_(stripe(.12, .11, '#ffffff', .8), flecks('#8fa093', 3, 1.6, .5), zone(lambda t, v, f: np.exp(-((v + .1 - .04 * np.sin(t * 90)) / .05) ** 2) * (t < .74), '#e8b9ae', .35)), '#e9e6cf', .025)
def machaca(f): f.tail(.20, .17, .55, '#b8402c', '#e8765a'); f.fin(.40, .54, [.13, .12, .05], True, -.5, 10, '#7d8891', '#c4ccd0'); f.fin(.14, .42, [.04, .10, .08, .03], False, -.5, 20, '#a05046', '#dd8a74'); f.fin(.14, .19, [.03, .035, .01], True, -1.3, 3, '#a05046', '#d98a74'); f.skin(all_(zone(lambda t, v, f: soft(v - .5, .4), '#56636e', .6), dot(.03, 0, .030, '#33251f'), flecks('#ffffff', 4, 1.7, .5)), (1., 34, 11), .77, 1.5, 1.2); f.fin(.48, .55, [.07, .05, .02], False, -1.2, 5, '#a85a4c', '#dd9a84'); f.pect(.73, -.35, .13, .042, -16, '#c9cfd0'); f.eye(.895, .20, .032, '#e7d9a0'); f.mouth(.935, drop=.022, teeth=.5)
def cave(f): f.tail(.18, .13, .5, '#e0a49e', '#fbdcd6'); f.fin(.40, .54, [.11, .10, .04], True, -.5, 9, '#e0a49e', '#fbdcd6'); f.fin(.16, .40, [.03, .10, .07, .03], False, -.5, 14, '#e0a49e', '#fbdcd6'); f.skin(all_(zone(lambda t, v, f: np.exp(-((t - .80) / .05) ** 2) * soft(.5 - abs(v), .5), '#d4605e', .55), flecks('#fff6f2', 4, 1.6, .7), zone(lambda t, v, f: np.hypot((t - .905) / .03, (v - .22) / .3) < 1, '#d98f8a', .30)), (.55, 32, 10), .77, 1.7, .9); f.pect(.72, -.2, .13, .045, -20, '#f4c9c2'); f.mouth(.955, drop=.010)
def snout(f, t, hw, col, teeth=1., down=.0):
    """Long jaws in front of the head, from t 1 back into it."""
    return None
def gar(f): f.tail(.13, .105, 0., '#5d5a34', '#99905a', 11, .9, 1.); f.fin(.09, .20, [.07, .075, .04], True, -.5, 8, '#56532f', '#968c56'); f.fin(.10, .21, [.06, .07, .03], False, -.5, 8, '#5d5934', '#9a905a'); f.skin(all_(spots('#23220f', 12, 1.0, .8, -.8, .7), flecks('#6f8a3a', 16, 1.1, .6), zone(lambda t, v, f: (np.exp(-((t - .52 - .09 * v) / .004) ** 2) + np.exp(-((t - .56 - .07 * v) / .004) ** 2)) * soft(v, .2), '#d9cfa4', .8)), (1.5, 46, 8), .66, .8, .35, 2.); f.pect(.645, -.5, .08, .03, -20, '#6d6840', '#a99f68'); f.eye(.735, .46, .0125, '#d8a83c'); f.mouth(.70, drop=.004, teeth=.62)
def sergeant(f): cich(f, '#9aa23a', '#dfe3a4', all_(zone(lambda t, v, f: soft(v - .15, .6), '#eacb28', .9), zone(lambda t, v, f: soft(saw((t - .10) / .145 + .5) - .60, .12) * (t > .10) * (t < .80), '#12181e', .93), flecks('#ffffff', 4, 1.8, .4)), '#d9d2b0', .9, .15, eyev=.30, mouthd=.008, sc=(.9, 27, 11), mt=.955)
def flying(f): f.tail(.19, .12, .62, '#3a66a0', '#8fb4dc', 11, 1.55, 1.); f.fin(.16, .28, [.06, .05, .02], True, -.6, 7, '#3a66a0', '#8fb4dc'); f.fin(.16, .25, [.04, .035, .01], False, -.6, 6, '#8fb0cc', '#dbe9f4'); f.fin(.56, .74, [.44, .50, .42, .20], True, -.62, 13, '#2f62a8', '#a9d2f2', .05, .88); f.skin(all_(stripe(.02, .10, '#f4fbff', .7), flecks('#9fd0f0', 4, 1.6, .5)), (.8, 50, 9), .80, 1.6, 1.3); f.fin(.36, .46, [.12, .10, .03], False, -.9, 7, '#7fa8cc', '#dcecf8', 0, .8); f.pect(.745, .15, .46, .115, 33, '#3f78bc', '#d6ecfb', 12, .88); f.eye(.905, .22, .036, '#dfe6e0'); f.mouth(.96, drop=.004)
def parrot(f): f.tail(.19, .155, .16, '#e07aa0', '#35c0c4', 13); f.fin(.10, .74, [.05, .075, .07, .07, .03], True, -.3, 26, '#e884a6', '#2fb8c0'); f.fin(.12, .46, [.04, .075, .06, .03], False, -.4, 15, '#e884a6', '#2fb8c0'); f.skin(all_(zone(lambda t, v, f: soft(-.25 - v + .12 * f.noise(20), .5), '#f08fae', .85), zone(lambda t, v, f: soft(t - .80, .12), '#2fb4b0', .7), stripe(.34, .05, '#f27d9f', .9, .80, 1.), stripe(-.22, .05, '#f27d9f', .9, .80, 1.)), (1.5, 21, 7), .76, 1.3, .7); f.pect(.70, -.1, .16, .055, -14, '#49cfd0', '#f7c0d0'); f.eye(.885, .46, .022, '#f2b84a'); x, y = f.at(.985, 0); d = np.hypot((X - x + 6) / 38, (Y - y) / 27); f.over(np.zeros((H, W, 3)) + C('#d9f0e6') * (1.05 - .3 * d)[..., None], soft(1 - d, .1) * .97); f.mouth(.955, drop=.004)
def snook(f): f.tail(.19, .145, .5, '#b0a346', '#e0d68a'); f.fin(.52, .66, [.14, .13, .05], True, -.45, 7, '#8f8b56', '#d3cc90', .28); f.fin(.28, .44, [.10, .095, .03], True, -.5, 10, '#8f8b56', '#d3cc90'); f.fin(.22, .34, [.09, .08, .03], False, -.5, 8, '#c0b04c', '#ebe09a'); f.skin(all_(zone(lambda t, v, f: soft(v - .35, .5), '#77784a', .7), stripe(.09, .05, '#14130e', .97, 0., .80)), (.85, 52, 11), .75, 1.4, 1.); f.fin(.60, .67, [.09, .07, .02], False, -1.2, 5, '#c0b04c', '#ebe09a'); f.pect(.71, -.35, .11, .035, -16, '#d9cf8c'); f.eye(.885, .42, .019, '#e8c850'); f.mouth(.87, drop=.028)
def snapper(f): f.tail(.20, .165, .42, '#b8302a', '#ef6a58'); f.fin(.12, .74, [.05, .09, .09, .13, .10], True, -.4, 20, '#b8302a', '#f07a66', .34); f.fin(.15, .36, [.04, .12, .05], False, -.5, 10, '#c23a32', '#f48a74', .1); f.skin(all_(zone(lambda t, v, f: soft(v - .3, .5), '#a51f24', .6), flecks('#ffd6c8', 4, 1.6, .5), zone(lambda t, v, f: np.exp(-((v - .1 - .3 * np.sin(t * 9)) / .02) ** 2) * (t < .74), '#ffb49c', .3)), (1.1, 32, 11), .73, 1.4, .8); f.fin(.60, .68, [.13, .10, .03], False, -1.1, 6, '#c23a32', '#f48a74'); f.pect(.68, -.25, .20, .05, -12, '#f29a86', '#ffd3c4'); f.eye(.87, .38, .027, '#e8402c'); f.mouth(.90, drop=.040)
def lookdown(f): f.tail(.21, .20, .72, '#aebfce', '#e9f2f8'); f.fin(.30, .62, [.02, .07, .30, .10], True, -1.25, 15, '#9fb2c4', '#f4fbff', 0, .82); f.fin(.28, .58, [.02, .06, .24, .08], False, -1.25, 14, '#aebfce', '#f4fbff', 0, .82); f.skin(all_(zone(lambda t, v, f: soft(v - .45, .5), '#7f95aa', .6), flecks('#ffffff', 9, 1.1, .35), zone(lambda t, v, f: np.clip(np.sin(t * 46) * .5, 0, 1) * soft(.55 - abs(v), .5), '#ffffff', .25)), (.25, 60, 22), .72, 2., 1.8, .6); f.pect(.66, -.20, .22, .035, 12, '#d9e6ee', '#ffffff'); f.eye(.855, .18, .032, '#efe2b0'); f.mouth(.925, drop=.022)
def cuda(f): f.tail(.165, .135, .6, '#3f5566', '#8ba3b2'); f.fin(.22, .32, [.065, .055, .02], True, -.55, 7, '#4a6172', '#93aaba'); f.fin(.47, .55, [.055, .05, .02], True, -.6, 5, '#4a6172', '#93aaba', .28); f.fin(.20, .31, [.06, .05, .02], False, -.55, 8, '#8fa4b0', '#cfdde4'); f.skin(all_(bars(17, '#33485a', .05, .72, .55, .02), zone(lambda t, v, f: soft(v - .55, .4), '#3b5063', .6), zone(lambda t, v, f: soft(f.noise(13) - 1.5, .2) * (v < -.05) * (t < .5), '#1a2228', .9)), (.8, 84, 12), .73, 1.7, 1.5); f.fin(.545, .59, [.05, .04, .01], False, -1.2, 4, '#9fb2bd', '#d6e2e8'); f.pect(.70, -.2, .085, .025, -14, '#b9c9d2'); f.eye(.835, .34, .0165, '#e9dc9c'); f.mouth(.845, drop=.014, open_=.010, teeth=.9)
def rooster(f):
    f.tail(.22, .20, .66, '#3a4b5c', '#8494a2'); f.fin(.12, .42, [.03, .05, .06, .06], True, -.5, 15, '#46586a', '#8fa0ae')
    for i in range(7):
        t0 = .70 - i * .033; x0, y0 = X0 + t0 * L, f.edge(t0, True); hgt = (.50 - .045 * i - .012 * i * i) * L; T = np.linspace(0, 1, 110); px, py = x0 - (.16 + .035 * i) * L * T ** 1.7, y0 + 12 - hgt * (T - .18 * T ** 3); d = np.full((H, W), 99.)
        for a, b, k in zip(px, py, T): d = np.minimum(d, np.hypot(X - a, Y - b) / (13 - 9.5 * k))
        f.over(np.zeros((H, W, 3)) + C('#3b4c60') * (.8 + .7 * np.clip(1 - d, 0, 1))[..., None], soft(1 - d, .25))
    f.fin(.49, .71, [.05, .09, .12, .10], True, -.5, 7, '#3f5064', '#7f92a4', .2, .85); f.fin(.13, .42, [.03, .06, .10, .06], False, -.6, 15, '#8b98a2', '#c6d0d6')
    f.skin(all_(zone(lambda t, v, f: np.exp(-((v - (-.55 + 1.9 * np.clip(.74 - t, 0, 1) ** .62 * .62)) / .07) ** 2) * (t < .72) * (t > .05), '#1c2732', .85), zone(lambda t, v, f: np.exp(-((v - (-.15 + 1.9 * np.clip(.70 - t, 0, 1) ** .55 * .60)) / .06) ** 2) * (t < .68) * (t > .05), '#1c2732', .85), zone(lambda t, v, f: np.exp(-((t - .80 - .02 * v) / .016) ** 2) * (v > -.1), '#1c2732', .7)), (.6, 56, 14), .74, 1.6, 1.3); f.pect(.70, -.1, .18, .035, -6, '#9fb0bc', '#dfe8ec'); f.eye(.895, .30, .019, '#e6cf78'); f.mouth(.90, drop=.030)
def mahi(f): f.tail(.24, .19, .74, '#d8b428', '#f6e36a'); f.fin(.06, .93, [.035, .06, .075, .09, .11, .05], True, -.25, 48, '#1b6fb0', '#36b0d8', .04, .95); f.fin(.08, .46, [.03, .05, .045, .03], False, -.4, 22, '#d9b62e', '#f4e06c'); f.skin(all_(zone(lambda t, v, f: soft(v - .35 + .08 * f.noise(18), .55), '#17888c', .8), zone(lambda t, v, f: soft(-.15 - v + .08 * f.noise(18), .5), '#ffd838', .85), flecks('#1668c0', 5, 1.25, .9), flecks('#7ff0d0', 4, 1.9, .7)), (.55, 64, 15), .78, 1.5, .9); f.fin(.60, .66, [.12, .08, .02], False, -1.3, 5, '#1b7f9c', '#54c8d0'); f.pect(.72, -.1, .15, .035, -8, '#4fb4c4', '#e6e07a'); f.eye(.895, .02, .019, '#f2cf4e'); f.mouth(.925, drop=.020)
def sail(f): f.tail(.16, .175, .84, '#1c2f66', '#3f60a8', 11, 1., 1., .98); f.fin(.20, .665, [.10, .21, .255, .25, .20, .09], True, -.25, 34, '#24479c', '#3f74cc', .05, .95); f.fin(.06, .12, [.03, .03, .01], True, -.8, 4, '#22408a', '#4a70b8'); f.fin(.16, .26, [.06, .04, .01], False, -.6, 7, '#3a5596', '#7f9cd0'); f.rgb = mix(f.rgb, '#101f54', soft(f.noise(7) - 1.05, .2) * (Y < YC - .07 * L) * (f.a > .3) * .8); f.skin(all_(zone(lambda t, v, f: soft(v - .05, .3), '#16285f', .9), zone(lambda t, v, f: np.clip(np.sin(t * 74) * 1.4 - .5, 0, 1) * (t < .62) * soft(.75 - abs(v), .3), '#8fc0ee', .55)), (.3, 80, 12), .68, 1.7, 1.2); f.fin(.585, .62, [.19, .12, .02], False, -1.0, 3, '#1c2f66', '#35509a', 0, .98); f.pect(.645, -.3, .13, .022, -18, '#26407e', '#5a78b8'); f.eye(.745, .22, .0125, '#dfe6d0'); f.mouth(.725, drop=.004)
def grouper(f): cich(f, '#6b5a34', '#a8935c', all_(spots('#33260f', 24, .25, .75, -1.), spots('#e0cf98', 13, 1.15, .6, -1.), flecks('#1e1509', 6, 1.0, .75), zone(lambda t, v, f: (np.exp(-((t - .50 - .10 * v) / .0045) ** 2) + np.exp(-((t - .535 - .08 * v) / .0045) ** 2) + np.exp(-((t - .57 - .09 * v) / .004) ** 2)) * soft(v - .05, .2) * soft(.75 - v, .2), '#e8d9ac', .8)), '#e0a634', .72, .145, eyev=.56, mouthd=.062, head=.70, sc=(.75, 44, 15), lip='#c9a878', mt=.81)
S = {  # back, belly, where deepest, tail stem, nose, wave, colours (back, side, belly), how full the head is
 'mexcl': (mexcl, .125, .125, .55, .062, .020, 0, ('#5c5c38', '#a29a68', '#efe8bc')), 'sword': (sword, .105, .105, .58, .058, .016, 0, ('#b83a1c', '#ee8038', '#ffe0aa')), 'juil': (juil, .085, .095, .70, .040, .026, 0, ('#3f3a36', '#7d736a', '#dcd0bc')),
 'mojarra': (mojarra, .205, .185, .60, .070, .024, 0, ('#5d5224', '#ab964c', '#f2e2a2')), 'fire': (fire, .195, .175, .60, .068, .022, 0, ('#4b5a70', '#8c9cb0', '#ece0cc')), 'eel': (eel, .030, .030, .72, .007, .010, .030, ('#33261a', '#6b5232', '#b8945e')), 'knife': (knife, .050, .062, .74, .006, .016, 0, ('#4d3f34', '#86705a', '#d9c49c')),
 'quetzal': (quetzal, .215, .190, .61, .072, .024, 0, ('#10705e', '#26a98a', '#f0845e')), 'charal': (charal, .070, .080, .62, .034, .014, 0, ('#64808f', '#a6bcc8', '#fbffff')), 'amilotl': (amilotl, .082, .092, .62, .038, .016, 0, ('#a3afa2', '#d2dacd', '#ffffff')), 'machaca': (machaca, .150, .165, .60, .052, .022, 0, ('#616e78', '#a9b5bc', '#fafcf6')),
 'bay': (bay, .165, .145, .58, .062, .026, 0, ('#8a641c', '#d3a440', '#fff0ba')), 'jaguar': (jaguar, .180, .165, .58, .066, .026, 0, ('#84723c', '#cdbb7e', '#f8f0cc')), 'cave': (cave, .125, .135, .62, .046, .022, 0, ('#dd938d', '#f1b8b0', '#fff2ee')), 'golden': (golden, .076, .086, .62, .036, .015, 0, ('#c07a10', '#f2b92e', '#fff6c4')),
 'gar': (gar, .068, .068, .44, .040, .0125, 0, ('#3a3c20', '#767244', '#d6c894'), .30), 'sergeant': (sergeant, .225, .205, .58, .062, .020, 0, ('#b9a31e', '#cfdcdc', '#f4fafa')), 'flying': (flying, .070, .072, .62, .030, .016, 0, ('#1d437c', '#4d84bc', '#f2faff')), 'parrot': (parrot, .170, .165, .58, .070, .034, 0, ('#0f8088', '#22b4b4', '#f6a4ba'), .66),
 'snook': (snook, .112, .092, .56, .046, .018, 0, ('#6c6c3e', '#b9b684', '#fdfdf0')), 'snapper': (snapper, .180, .135, .60, .052, .020, 0, ('#96201f', '#db4a40', '#ffc8b6')), 'lookdown': (lookdown, .270, .240, .76, .026, .030, 0, ('#8ba0b4', '#cddbe6', '#ffffff'), .80), 'moray': (moray, .050, .055, .78, .010, .022, .028, ('#2c5a26', '#55893a', '#b9bd62'), .8),
 'cuda': (cuda, .062, .062, .50, .030, .012, 0, ('#3f5566', '#93a9b6', '#fafdfd'), .62), 'rooster': (rooster, .145, .135, .60, .034, .022, 0, ('#4a5d70', '#a3b0b6', '#fbf8ec')), 'mahi': (mahi, .115, .100, .78, .026, .045, 0, ('#12705c', '#33b07c', '#ffe25a'), .92), 'sail': (sail, .072, .072, .58, .022, .0055, 0, ('#16285f', '#5a80bc', '#eef4fa'), .16), 'grouper': (grouper, .190, .185, .62, .078, .034, 0, ('#4a3c1c', '#85713f', '#d9c78e'), .74)}
if __name__ == '__main__':
    for k, s in S.items():
        if len(sys.argv) > 1 and k not in sys.argv[1:]: continue
        np.seterr(invalid='ignore'); f = Fish(k, *s[1:7], s[7], *(s[8:] if len(s) > 8 else ())); s[0](f); f.save()
