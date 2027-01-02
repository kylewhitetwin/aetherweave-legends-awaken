"""Paints Resources/Textures/Lodge3D/tex_fx_elements.png: the shapes the element hits are made of (4 x 4, StageFx.Elements).
0-2 flame, full to dying  3 smoke | 4 water crown  5 drop  6 water slash  7 foam | 8 claw of leaves' green  9-10 leaves  11 plain swing | 12 sun rays  13 lance of light  14 threads pulled tight  15 needle"""
import numpy as np, sys
from PIL import Image
from scipy.ndimage import gaussian_filter as G, map_coordinates
N = 512; out = np.zeros((N*4, N*4, 4), 'f4'); Y, X = np.mgrid[0:N, 0:N].astype('f4'); X = (X+.5)/N*2-1; Y = 1-(Y+.5)/N*2   # x right, y up, -1..1
R = np.hypot(X, Y); A = np.arctan2(Y, X); ss = lambda a, b, x: (lambda t: t*t*(3-2*t))(np.clip((x-a)/(b-a), 0, 1))
def noise(f, seed, oct=4, sx=1, sy=1):
    r = np.random.default_rng(seed); o = 0; a = 1; t = 0
    for k in range(oct): g = r.random((64, 64)).astype('f4'); q = f*2**k; o = o+a*map_coordinates(g, [(Y*sy+9)*q % 64, (X*sx+9)*q % 64], order=3, mode='grid-wrap'); t += a; a *= .5
    return o/t
def layers(d, cols):
    """d: 1 deep inside, 0 at the edge. Painted in bands, like the game's own inked art, with soft joins."""
    rgb = np.ones((N, N, 3), 'f4')*cols[0][1]; 
    for at, c in cols[1:]: rgb = rgb+(np.array(c)-rgb)*ss(at-.07, at+.07, d)[..., None]
    return np.dstack([rgb, ss(0, .07, d)])
def put(i, im): out[i//4*N:(i//4+1)*N, i % 4*N:(i % 4+1)*N] = im
def over(a, b): al = b[..., 3:]; o = al+a[..., 3:]*(1-al); return np.dstack([(b[..., :3]*al+a[..., :3]*a[..., 3:]*(1-al))/np.maximum(o, 1e-4), o])
def seg(x0, y0, x1, y1): dx, dy = x1-x0, y1-y0; t = np.clip(((X-x0)*dx+(Y-y0)*dy)/(dx*dx+dy*dy), 0, 1); return np.hypot(X-x0-t*dx, Y-y0-t*dy), t

# fire: a teardrop torn upward by the noise
fire = [(0, (.55, .08, .02)), (.10, (.93, .25, .04)), (.30, (1, .56, .08)), (.52, (1, .84, .28)), (.74, (1, .98, .80))]
for i, (w, tear, cut) in enumerate(((.62, .30, .0), (.60, .52, .16), (.56, .80, .40))):
    up = (Y+.9)/1.8; wob = (noise(1.6, 3+i, 4, 1, .8)-.5)*tear*1.5*up; body = w*np.sqrt(np.clip(up*2.6, 0, 1))*np.clip(1-up, 0, 1)**.75*1.35
    d = (body-np.abs(X+wob+.10*np.sin(up*5+i*2)))/.52-cut*1.3*ss(.35, .75, noise(3.4, 20+i, 4, 1, .5))*(.4+up); d = np.where((up > 0) & (up < 1), d, -1); d = d*ss(0, .06, up); fl = layers(np.clip(d, -1, 1), fire); fl[..., 3] *= ss(-.90, -.28, Y+(noise(3, 30+i)-.5)*.5); put(i, fl)   # no round bottom, so several join into one fire
# smoke: curls
d = (.78-R)*1.3+(noise(2.3, 40, 4)-.5)*1.5; s = layers(d*.9, [(0, (.16, .12, .11)), (.25, (.30, .25, .23)), (.55, (.45, .39, .36))]); s[..., 3] *= .85*ss(.98, .6, R); put(3, s)

water = [(0, (.05, .24, .42)), (.12, (.10, .50, .72)), (.38, (.36, .80, .92)), (.66, (.86, .98, 1))]
# the crown: fingers of water thrown out of a bowl
best = np.full((N, N), -1., 'f4')
for k in range(9):
    a = (k-4)/4*1.18; L = .95-.30*abs(a)+.16*np.sin(k*2.7); x1, y1 = np.sin(a)*L, -.62+np.cos(a)*L*1.35; mx, my = np.sin(a)*.25, -.5+.45*np.cos(a)
    for (p, q, r0, r1) in (((0, -.68), (mx, my), .24, .15), ((mx, my), (x1, y1), .15, .045)): e, t = seg(*p, *q); best = np.maximum(best, (r0+(r1-r0)*t-e)/.16)
    best = np.maximum(best, (.055+.03*((k*7) % 3)-np.hypot(X-x1*1.07, Y-y1-.03))/.10)
w = layers(best+(noise(3, 51)-.5)*.35, water); w[..., 3] *= ss(-.86, -.30, Y+(noise(4, 52)-.5)*.3); put(4, w)   # its foot melts away
# a drop, pointing along +x
d = (np.where(X > .25, np.sqrt(np.clip(.45**2-(X-.25)**2, 0, 1)), .45*np.clip((X+.92)/1.17, 0, 1)**1.5)-np.abs(Y))/.34; d = np.where((X > -.92) & (X < .7), d, -1); w = layers(d, water); put(5, over(w, np.dstack([np.ones((N, N, 3)), .9*ss(.10, .05, np.hypot(X-.33, Y-.18))])))
def crescent(r, thick, a0, a1, cy=-.55, rough=0, seed=1):
    q = np.hypot(X, Y-cy); a = np.arctan2(X, Y-cy); u = np.clip((a-a0)/(a1-a0), 0, 1); th = thick*np.sin(np.pi*u**.8)**.8
    return np.where((a > a0) & (a < a1), (th-np.abs(q-r+.10*(1-u)))/thick+(noise(4, seed)-.5)*rough, -1)
d = crescent(1.02, .24, -1.0, 1.0, rough=.7, seed=60); w = layers(d, water)
for k in range(7): a = -.7+k*.25; w = over(w, layers((.05+.02*(k % 3)-np.hypot(X-np.sin(a)*(1.34+.05*(k % 2)), Y+.55-np.cos(a)*(1.34+.06*(k % 2))))/.06, water))
put(6, w)
# foam: a broken ring
d = (.17+(noise(5, 70)-.5)*.34-np.abs(R-.72))/.17; w = layers(d, [(0, (.30, .68, .84)), (.3, (.74, .94, 1)), (.6, (1, 1, 1))]); put(7, w)

green = [(0, (.04, .22, .07)), (.14, (.12, .52, .15)), (.42, (.45, .84, .25)), (.72, (.93, 1, .66))]
put(8, layers(crescent(1.02, .15, -1.05, 1.05, rough=.25, seed=80), green))
def leaf(wide, bend, cols, seed):
    u = (X+.9)/1.8; cy = bend*np.sin(np.pi*np.clip(u, 0, 1)); h = wide*np.sin(np.pi*np.clip(u, 0, 1)**.8)**.9; y = Y-cy; d = np.where((u > 0) & (u < 1), (h-np.abs(y))/wide, -1)*1.0
    im = layers(np.clip(d*.9+(noise(4, seed)-.5)*.2, -1, 1), cols); side = ss(-.02, .02, y); im[..., :3] *= (.74+.30*side)[..., None]
    vein = np.maximum(ss(.030, .012, np.abs(y)), .7*ss(.05, .0, np.abs(((u*7-np.abs(y)*3.2) % 1)-.5)*.35)*ss(0, .1, d)); im[..., :3] += (np.array([.86, .96, .55])-im[..., :3])*(vein*.55)[..., None]; return im
put(9, leaf(.40, .16, [(0, (.05, .25, .08)), (.2, (.16, .52, .16)), (.6, (.36, .74, .24))], 90)); put(10, leaf(.30, -.22, [(0, (.16, .30, .05)), (.2, (.42, .62, .14)), (.6, (.72, .84, .28))], 91))
d = crescent(1.02, .17, -1.15, 1.05); put(11, np.dstack([np.ones((N, N, 3)), np.clip(d, 0, 1)**.8*ss(-1.1, .6, np.arctan2(X, Y+.55))]))

# sun rays: stepped and straight, long and short, like a carved sun
ray = np.zeros((N, N), 'f4')
for k in range(16):
    a = k*np.pi/8; L = .98 if k % 2 == 0 else .62; u = X*np.cos(a)+Y*np.sin(a); v = np.abs(-X*np.sin(a)+Y*np.cos(a)); h = (.115 if k % 2 == 0 else .08)*np.clip(1-(u-.16)/(L-.16), 0, 1); ray = np.maximum(ray, np.where((u > .12) & (u < L), ss(-.012, .03, h-v+.006)*1., 0)*(1.15-u/L*.5))
disc = ss(.34, .30, R); ringd = ss(.045, .02, np.abs(R-.44)); a = np.clip(np.maximum.reduce([ray, disc, ringd*.9]), 0, 1); c = np.array([1, .70, .16])+(np.array([1, .97, .76])-np.array([1, .70, .16]))*np.clip(1.15-R*1.5, 0, 1)[..., None]; put(12, np.dstack([c, a]))
u = (X+1)/2; h = .10+.34*np.exp(-((u-.86)/.09)**2)*ss(1, .9, u); d = np.clip(1-np.abs(Y)/(h*ss(0, .5, u)*ss(1, .93, u)+1e-3), 0, 1); put(13, np.dstack([np.array([1, .74, .22])+(np.array([1, .99, .86])-np.array([1, .74, .22]))*ss(.25, .7, d)[..., None], ss(0, .5, d)*ss(0, .35, u)]))
# threads: many, pulled tight across one knot; and a needle
a = np.zeros((N, N), 'f4'); hot = a.copy(); r = np.random.default_rng(5)
for k in range(9):
    t = k*np.pi/9+r.uniform(-.1, .1); off = r.uniform(-.10, .10); v = np.abs(-X*np.sin(t)+Y*np.cos(t)-off*(1-R)); e = ss(1, .72, R); a = np.maximum(a, (ss(.030, .008, v)+.30*np.exp(-v*26))*e); hot = np.maximum(hot, ss(.016, .004, v))
k = np.exp(-(R/.16)**2); a = np.clip(a+k, 0, 1); hot = np.clip(hot+k, 0, 1)[..., None]; put(14, np.dstack([np.array([.56, .22, 1])*(1-hot)+np.array([.97, .88, 1])*hot, a]))
d = (.20*np.clip(1-np.abs(X)/.92, 0, 1)-np.abs(Y))/.14; put(15, layers(d, [(0, (.26, .05, .55)), (.15, (.58, .24, 1)), (.45, (.84, .62, 1)), (.75, (1, .97, 1))]))

im = out.copy(); m = G(im[..., 3:], (3, 3, 0)) if 0 else None
rgb = im[..., :3]; a = im[..., 3:]; blur = G(rgb*a, (6, 6, 0))/np.maximum(G(a, (6, 6, 0)), 1e-3); rgb = np.where(a > .02, rgb, blur)   # colour under the clear parts, so edges don't go dark
q = Image.fromarray(np.uint8(np.clip(np.dstack([rgb, a]), 0, 1)*255+.5)).resize((1024, 1024), Image.LANCZOS); q.save(sys.argv[1] if len(sys.argv) > 1 else 'Assets/Aetherweave/Resources/Textures/Lodge3D/tex_fx_elements.png')
