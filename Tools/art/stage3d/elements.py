"""Paints Resources/Textures/Lodge3D/tex_fx_elements.png: the shapes the element hits are made of (8 x 8: cells 0-31 fill the left half, four across; 32 on the right half).
0-2 flame, full to dying  3 smoke | 4 water crown  5 drop  6 water slash  7 foam | 8 claw of leaves' green  9-10 leaves  11 plain swing | 12 sun rays  13 lance of light  14 threads pulled tight  15 needle
16 woven shield  17 its broken thread  18 carved arrow up, gold  19 carved arrow down, wine | 20 jade flower  21 petal  22 twinkle  23 poison bubble | 24 dizzy star  25 seal knot  26 binding thread  27 ward feather | 28 ring of leaves  29 ring of rays, gold  30 ring of rays, wine  31 crackle
32 feathered shield (taunt)  33 crossed obsidian swords (counter)  34 hunter's mark  35 ring of thorns | 36 warning ring  37 dark flame  38 crack of light  39 rose flame | 40 weak to you  41 resists you"""
import numpy as np, sys
from PIL import Image
from scipy.ndimage import gaussian_filter as G, map_coordinates
N = 512; out = np.zeros((N*8, N*8, 4), 'f4'); Y, X = np.mgrid[0:N, 0:N].astype('f4'); X = (X+.5)/N*2-1; Y = 1-(Y+.5)/N*2   # x right, y up, -1..1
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
def put(i, im): r, c = i % 32//4, i % 4+i//32*4; out[r*N:(r+1)*N, c*N:(c+1)*N] = im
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

# ---- what sits on a fighter: shields, heals, buffs, statuses
def flat(c, a): return np.dstack([np.ones((N, N, 3), 'f4')*np.array(c, 'f4'), np.clip(a, 0, 1)])
def mix(c0, c1, t): return np.array(c0, 'f4')+(np.array(c1, 'f4')-np.array(c0, 'f4'))*np.clip(t, 0, 1)[..., None]
# the shield: a round cloth of light, its weave clear at the rim and gone in the middle
g_ = 4.5; bulge = 1+.55*R**2; wu = (X+Y)*g_*.5*bulge; wv = (X-Y)*g_*.5*bulge
thr = np.maximum(ss(.17, .09, np.abs((wu % 1)-.5)), ss(.17, .09, np.abs((wv % 1)-.5))); inn = ss(.96, .93, R)
two = ss(.030, .012, np.abs(R-.955))+ss(.022, .008, np.abs(R-.885)); a = np.maximum.reduce([np.clip(two, 0, 1), thr*inn*.95*ss(.42, .80, R), inn*.42*ss(.50, 1, R)]); put(16, np.dstack([mix((.10, .42, .92), (.66, .90, 1), np.clip(two, 0, 1)*.9+thr*.75), a]))   # cloth, not glass: no shine on it
d = (.15*(1-np.abs(X)**3)-np.abs(Y-.20*np.sin(X*2.6)))/.12; put(17, layers(np.where(np.abs(X) < .93, d, -1), [(0, (.16, .40, .74)), (.25, (.45, .78, 1)), (.6, (.94, .99, 1))]))
# arrows: two chevrons, cut square at the ends
def arrow(cols, down):
    y = -Y if down else Y; best = np.full((N, N), -1., 'f4')
    for cy, k in ((.50, 1.), (-.18, .74)): best = np.maximum(best, np.minimum(.21*k-np.abs(y-cy+np.abs(X)*.70), .80*k-np.abs(X))/.15)
    return layers(best, cols)
put(18, arrow([(0, (.42, .20, .02)), (.16, (.93, .58, .10)), (.45, (1, .83, .32)), (.8, (1, .97, .74))], False)); put(19, arrow([(0, (.17, .02, .12)), (.16, (.56, .07, .26)), (.45, (.86, .20, .36)), (.8, (1, .62, .58))], True))
def bloom(n, cols, heart, r0=.90):
    k = np.abs(np.cos(A*n/2)); rr_ = r0*(.50+.50*k**.55); im = layers((rr_-R)/.42, cols); im[..., :3] *= (1-.20*ss(.25, .0, k)*ss(.15, .4, R))[..., None]
    return over(im, layers((.20-R)/.12, heart))
put(20, bloom(5, [(0, (.04, .36, .27)), (.14, (.16, .70, .50)), (.5, (.56, .93, .70)), (.85, (.94, 1, .90))], [(0, (.66, .40, .04)), (.3, (1, .80, .24)), (.7, (1, .97, .72))]))
put(21, leaf(.34, .10, [(0, (.05, .40, .30)), (.2, (.30, .80, .58)), (.6, (.82, 1, .84))], 120))
tw = np.maximum(np.clip(1-np.abs(X)/.95-np.sqrt(np.abs(Y)*2.3), 0, 1), np.clip(1-np.abs(Y)/.95-np.sqrt(np.abs(X)*2.3), 0, 1)); put(22, flat((1, 1, 1), ss(0, .18, tw)+.5*np.exp(-(R/.20)**2)))
# poison: a bubble, dark rimmed
d = (.74-R)/.30; b = layers(d, [(0, (.14, .24, .05)), (.20, (.36, .62, .10)), (.55, (.60, .88, .22)), (.9, (.80, .98, .42))]); b[..., 3] *= 1-.42*ss(.3, .9, d); b = over(b, flat((1, 1, .92), .95*ss(.15, .08, np.hypot(X+.24, (Y-.28)*1.3)))); put(23, over(b, flat((.50, .22, .66), .55*ss(.10, .0, np.abs(np.hypot(X-.06, Y+.06)-.58))*ss(.2, .9, np.cos(A+.9)))))
# the dizzy star: four long points and four short, a carved eye
k8 = np.abs(((A/(np.pi/4)+.5) % 1)-.5)*2; long_ = np.cos(4*A) > 0; rs = np.where(long_, .30+.62*(1-k8)**1.5, .30+.26*(1-k8)**1.5); st = layers((rs-R)/.26, [(0, (.48, .24, .02)), (.16, (1, .70, .14)), (.5, (1, .91, .45)), (.85, (1, 1, .88))]); st = over(st, layers((.13-R)/.09, [(0, (.70, .34, .04)), (.5, (1, .98, .80))])); put(24, st)
# the seal: a knot of purple thread over a dark disc
disc_ = layers((.86-R)/.20, [(0, (.10, .02, .20)), (.25, (.26, .09, .46)), (.7, (.34, .14, .58))]); pu = [(0, (.14, .03, .28)), (.22, (.58, .28, .95)), (.55, (.84, .62, 1)), (.85, (1, .95, 1))]
im = over(disc_, layers((.085-np.abs(R-.80))/.075, pu))
for q in range(2): rot_ = q*np.pi/2+np.pi/4; x_ = X*np.cos(rot_)+Y*np.sin(rot_); y_ = -X*np.sin(rot_)+Y*np.cos(rot_); im = over(im, layers((.085-np.abs(np.hypot(x_/.66, y_/.30)-1)*.30)/.075, pu))
im = over(im, layers((.17-np.abs(X)-np.abs(Y))/.12, pu)); put(25, im)
# a binding thread: two strands twisted, along x, sagging like something wound round a body
sag = -.42*(1-X**2)+.20; best = np.full((N, N), -1., 'f4'); tone = np.zeros((N, N), 'f4')
for q in range(2): v_ = Y-sag-.055*np.sin(X*15+q*np.pi); e_ = (.075-np.abs(v_))/.065; front = np.cos(X*15+q*np.pi)*.12; tone = np.where(e_+front > best, e_, tone); best = np.maximum(best, e_+np.where(e_ > 0, front, 0))
im = layers(np.where(np.abs(X) < .97, tone, -1), pu); im[..., 3] *= ss(.97, .80, np.abs(X)); put(26, im)
# the ward: one long feather, jade to gold, standing up
u = (Y+.95)/1.9; cx = .10*np.sin(u*2.4); h = .30*np.sin(np.pi*np.clip((u-.22)/.78, 0, 1)**.80)**.75; d = np.where((u > .22) & (u < 1), (h-np.abs(X-cx))/.24, -1); d = d-.30*ss(.30, .46, noise(4.2, 131, 2, .4, 2.4))*ss(.45, .1, d)
f = layers(d, [(0, (.02, .24, .24)), (.16, (.05, .52, .46)), (.5, (.22, .80, .62)), (.9, (.70, .98, .78))]); barb = ss(.06, .0, np.abs(((u*13-np.abs(X-cx)*9) % 1)-.5)*.3)*ss(.05, .3, d); f[..., :3] *= (1-.22*barb)[..., None]
eye_ = np.hypot((X-cx)/.15, (Y-.44)/.24); f = over(f, layers((1-eye_)/.6, [(0, (.55, .30, .03)), (.25, (1, .78, .22)), (.8, (.10, .25, .50))])); put(27, over(f, layers(np.where((u > .02) & (u < .96), (.030-np.abs(X-cx))/.022, -1), [(0, (.45, .36, .16)), (.5, (1, .96, .78))])))
# rings for the floor, drawn from above (the quad is squashed flat)
im = flat((.30, .85, .55), .55*ss(.06, .0, np.abs(R-.74)))
for q in range(18):
    t = q*np.pi/9; cx_, cy_ = np.cos(t)*.74, np.sin(t)*.74; ang = t+np.pi/2+(.55 if q % 2 else -.55); x_ = (X-cx_)*np.cos(ang)+(Y-cy_)*np.sin(ang); y_ = -(X-cx_)*np.sin(ang)+(Y-cy_)*np.cos(ang)
    w_ = (x_+.03)/.27; im = over(im, layers(np.where((w_ > 0) & (w_ < 1), (.075*np.sin(np.pi*np.clip(w_, 0, 1)**.7)-np.abs(y_))/.06, -1), [(0, (.05, .34, .20)), (.25, (.24, .74, .42)), (.7, (.78, 1, .66))]))
put(28, im)
def rays(cols):   # the edge of a carved sun: pointed rays and a dot between each (never square teeth: that is a gear)
    c_ = np.abs(((A/(2*np.pi)*12) % 1)-.5)*2; out_ = .70+.26*np.clip(1-(1-c_)/.62, 0, 1)**1.1; d = np.maximum(np.minimum(R-.60, out_-R)/.06, (.045-np.abs(R-.50))/.04)
    th_ = (np.floor(A/(2*np.pi)*12)+.5)*np.pi/6; d = np.maximum(d, (.045-np.hypot(X-np.cos(th_)*.86, Y-np.sin(th_)*.86))/.04); return layers(d, cols)
put(29, rays([(0, (.45, .22, .02)), (.3, (.98, .66, .14)), (.8, (1, .92, .50))])); put(30, rays([(0, (.16, .02, .12)), (.3, (.60, .08, .28)), (.8, (.95, .32, .42))]))
zz = np.array([.0, .30, -.16, .24, -.34, .18, -.22, .10, 0]); yy_ = np.interp(X, np.linspace(-.95, .95, 9), zz); d = (.085*ss(.97, .5, np.abs(X))-np.abs(Y-yy_)*.72)/.07; put(31, layers(np.where(np.abs(X) < .96, d, -1), [(0, (.62, .34, .02)), (.2, (1, .76, .16)), (.6, (1, .98, .76))]))

# ---- the right half: the last statuses, and a boss's moments
gold_ = [(0, (.40, .19, .02)), (.18, (.92, .58, .10)), (.5, (1, .83, .32)), (.85, (1, .97, .74))]; red_ = [(0, (.26, .03, .04)), (.2, (.70, .10, .10)), (.55, (.95, .30, .20)), (.9, (1, .72, .52))]
# 32 a round war shield with a fringe of feathers
im = np.zeros((N, N, 4), 'f4'); im[..., :3] = .5
for k in range(9):
    a = -.95+k*.2375; x0, y0 = np.sin(a)*.42, .16-np.cos(a)*.42; x1, y1 = np.sin(a)*.72, .16-np.cos(a)*1.02; e, t = seg(x0, y0, x1, y1); im = over(im, layers((.105*np.sin(np.pi*np.clip(t*.85+.12, 0, 1))**.6-e)/.07, [(0, (.03, .26, .22)), (.2, (.10, .60, .46)), (.6, (.45, .92, .68))] if k % 2 else [(0, (.34, .05, .05)), (.2, (.82, .16, .12)), (.6, (1, .48, .32))]))
Y0 = Y-.24; R0 = np.hypot(X, Y0); im = over(im, layers((.66-R0)/.10, gold_)); im = over(im, layers((.54-R0)/.06, red_)); im = over(im, layers((.045-np.abs(R0-.36))/.035, gold_))
for k in range(4): a = k*np.pi/2; u, v = X*np.cos(a)+Y0*np.sin(a), -X*np.sin(a)+Y0*np.cos(a); im = over(im, layers(np.minimum.reduce([u-.02, .27-u, .035+.05*(np.floor((.27-u)/.085) % 2)-np.abs(v)])/.03, gold_))
put(32, im)
# 33 two crossed wooden swords edged with obsidian
im = np.zeros((N, N, 4), 'f4'); im[..., :3] = .3
for sd in (-1, 1):
    a = np.pi/2-sd*.72; u = X*np.cos(a)+Y*np.sin(a); v = -X*np.sin(a)+Y*np.cos(a)
    for k in range(6):
        for q in (-1, 1): uc = -.22+k*.19; im = over(im, layers((.135-np.abs(u-uc)*1.15-np.abs(v-q*.115)*.95)/.06, [(0, (.03, .03, .07)), (.3, (.16, .17, .28)), (.6, (.52, .60, .80)), (.9, (.94, .98, 1))]))
    im = over(im, layers(np.minimum(np.where(u > -.34, .115-np.abs(v), .055-np.abs(v)), np.minimum(u+.93, .92-u))/.06, [(0, (.24, .11, .03)), (.25, (.62, .34, .12)), (.7, (.90, .62, .30))])); im = over(im, layers(np.minimum(.075-np.abs(v), .05-np.abs(u+.40))/.03, gold_))
put(33, im)
# 34 the hunter's mark: an eye in a broken ring
d = (.075-np.abs(R-.74))/.06; d = np.where(np.abs(np.abs(((A/(np.pi/2)) % 1)-.5)) > .40, -1, d); im = layers(d, red_)
for k in range(4): a = k*np.pi/2+np.pi/2; u, v = X*np.cos(a)+Y*np.sin(a), -X*np.sin(a)+Y*np.cos(a); im = over(im, layers(np.where((u > .46) & (u < .98), (.15*(u-.46)/.52-np.abs(v))/.07, -1), red_))
im = over(im, layers((.50-np.hypot(np.abs(X)*.0+X, np.abs(Y)+.26))/.06, [(0, (.26, .03, .04)), (.3, (.98, .86, .74)), (.8, (1, .97, .90))])); im = over(im, layers((.19-R)/.06, red_)); put(34, over(im, layers((.085-R)/.05, [(0, (.10, .01, .02)), (1, (.20, .02, .03))])))
# 35 a ring of thorns on the floor
im = layers((.050-np.abs(R-.70-.03*np.sin(A*9)))/.045, [(0, (.10, .14, .03)), (.25, (.26, .44, .10)), (.7, (.56, .76, .24))])
for k in range(22):
    a = k*np.pi/11; q = 1 if k % 2 else -1; x0, y0 = np.cos(a)*.70, np.sin(a)*.70; r1 = .70+q*.22; x1, y1 = np.cos(a+.10)*r1, np.sin(a+.10)*r1; e, t = seg(x0, y0, x1, y1); im = over(im, layers((.060*(1-t)+.003-e)/.035, [(0, (.12, .16, .03)), (.25, (.42, .58, .14)), (.7, (.95, .98, .60))]))
put(35, im)
# 36 the warning on the floor: teeth pointing in
c_ = np.abs(((A/(2*np.pi)*14) % 1)-.5)*2; d = np.minimum(.94-R, R-(.86-.34*np.clip(1-c_/.62, 0, 1)**1.1))/.06; im = flat((.80, .05, .05), .50*ss(.15, .9, R)*ss(.95, .90, R)); im = over(im, layers(d, red_)); put(36, over(im, layers((.022-np.abs(R-.42))/.02, red_)))
# 37 a dark flame: the ember flame's shape in blood and black
up = (Y+.9)/1.8; wob = (noise(1.6, 141, 4, 1, .8)-.5)*.55*1.5*up; body = .58*np.sqrt(np.clip(up*2.6, 0, 1))*np.clip(1-up, 0, 1)**.72*1.35; d = (body-np.abs(X+wob+.10*np.sin(up*5+2)))/.50-.30*ss(.40, .78, noise(3.4, 142, 4, 1, .5))*(.4+up); d = np.where((up > 0) & (up < 1), d, -1)*ss(0, .06, up)
im = layers(np.clip(d, -1, 1), [(0, (.10, .01, .04)), (.14, (.34, .02, .08)), (.34, (.76, .06, .12)), (.58, (1, .30, .16)), (.80, (1, .78, .50))]); im[..., 3] *= ss(-.90, -.28, Y+(noise(3, 143)-.5)*.5); put(37, im)
# 38 a crack of light, thin at the left and opening to the right
u = (X+1)/2; h = .02+.34*u**1.3; e = np.abs(Y)/h; a = (np.exp(-(e/.55)**2)*.8+np.exp(-(e/.16)**2)*.9)*ss(1, .55, u)*ss(0, .03, u); put(38, flat((1, 1, 1), a))
# 39 a rose flame, for fire that is a gift
up = (Y+.9)/1.8; wob = (noise(1.6, 151, 4, 1, .8)-.5)*.35*1.5*up; body = .50*np.sqrt(np.clip(up*2.6, 0, 1))*np.clip(1-up, 0, 1)**.75*1.35; d = (body-np.abs(X+wob+.08*np.sin(up*5)))/.44; d = np.where((up > 0) & (up < 1), d, -1)*ss(0, .06, up)
im = layers(np.clip(d, -1, 1), [(0, (.50, .04, .22)), (.12, (.96, .22, .44)), (.34, (1, .54, .44)), (.58, (1, .84, .50)), (.8, (1, .99, .88))]); im[..., 3] *= ss(-.90, -.40, Y); put(39, im)
# 40, 41 the battle screen's arrows: weak to you, resists you
for i, up_, rim_, face in ((40, 1, (.30, .78, .32), [(0, (.10, .40, .12)), (.3, (.42, .92, .40)), (.8, (.86, 1, .78))]), (41, -1, (.58, .52, .46), [(0, (.28, .24, .20)), (.3, (.66, .60, .53)), (.8, (.90, .86, .80))])):
    y = Y*up_; head = np.minimum((.64-y)-np.abs(X)*1.12, y-.02); stem = np.minimum.reduce([.17-np.abs(X), .10-y, y+.58]); im = flat((.07, .045, .035), ss(.97, .94, R)*.97); im = over(im, layers((.075-np.abs(R-.88))/.05, [(0, tuple(c*.5 for c in rim_)), (.4, rim_)])); put(i, over(im, layers(np.maximum(head, stem)/.12, face)))

# 42 a crab's shut shell: a low dome of ridges with spines, the lip closed tight   43 a quill   44 the scent: a paw print in a broken ring   45 a raised blade, its edge hot
jade_ = [(0, (.02, .14, .14)), (.16, (.05, .42, .38)), (.5, (.12, .66, .56)), (.85, (.62, .95, .82))]; ice_ = [(0, (.16, .24, .40)), (.25, (.50, .68, .86)), (.7, (.90, .97, 1))]
im = np.zeros((N, N, 4), 'f4'); im[..., :3] = (.1, .4, .36)
for k in range(9): a = -1.25+k*.3125; x0, y0 = np.sin(a)*.66, -.42+np.cos(a)*.86; x1, y1 = np.sin(a)*.92, -.42+np.cos(a)*1.22; e, t = seg(x0, y0, x1, y1); im = over(im, layers((.095*(1-t)+.004-e)/.05, ice_))
dome = 1-np.hypot(X/.90, np.where(Y > -.42, (Y+.42)/1.0, (Y+.42)/.34)); im = over(im, layers(dome/.62, [(0, (.02, .12, .12)), (.07, (.04, .36, .33)), (.4, (.08, .52, .45)), (.95, (.30, .80, .66))]))
for k in (-3, -2, -1, 0, 1, 2, 3): r_ = np.abs(X-k*.25*np.sqrt(np.clip(1-((Y+.42)/1.0)**2, 0, 1))); g_ = np.exp(-(r_/.022)**2)*ss(.05, .2, dome)*(Y > -.36); im[..., :3] = im[..., :3]*(1-.62*g_[..., None])
im = over(im, layers(np.where(np.abs(X) < .86, .075-np.abs(Y+.44+.045*np.sin(X*16)), -1)/.045, [(0, (.02, .08, .10)), (.3, (.30, .16, .52)), (.8, (.72, .48, .96))])); put(42, im)
e, t = seg(-.88, 0, .88, 0); w_ = .085*np.sin(np.pi*np.clip(t*.92+.08, 0, 1))**.8*(1.15-t); im = layers((w_-e)/.05, [(0, (.12, .06, .03)), (.22, (.62, .40, .20)), (.6, (.98, .86, .62))]); im[..., :3] = np.where(t[..., None] > .72, im[..., :3]*.35+np.array((1, .96, .86))*.65, im[..., :3]); put(43, im)
d = (.070-np.abs(R-.80))/.05; d = np.where(np.abs(np.abs(((A/(np.pi/1.5)+.25) % 1)-.5)) > .41, -1, d); im = layers(d, red_); pad = np.maximum.reduce([.30-np.hypot(X/1.18, (Y+.22)/.86), .17-np.hypot(X-.19, Y+.33), .17-np.hypot(X+.19, Y+.33)]); im = over(im, layers(pad/.11, red_))
for x, y, w in ((-.40, .08, -.35), (-.15, .32, -.10), (.15, .32, .10), (.40, .08, .35)): u, v = (X-x)*np.cos(w)-(Y-y)*np.sin(w), (X-x)*np.sin(w)+(Y-y)*np.cos(w); im = over(im, layers((1-np.hypot(u/.115, v/.165))*.9, red_)); im = over(im, layers(np.where(v > .12, (.055*(1-(v-.12)/.20)-np.abs(u))/.03, -1), [(0, (.20, .04, .03)), (.4, (1, .90, .78))]))
put(44, im)
v_ = Y; half = np.where(v_ > .62, .135*np.clip(1-(v_-.62)/.34, 0, 1), .135); glow = np.exp(-(np.abs(X)/.34)**2)*ss(-.62, -.1, Y)*ss(1, .55, np.abs(Y)); im = flat((1, .36, .10), glow*.55); im = over(im, layers(np.where((v_ > -.46) & (v_ < .96), (half-np.abs(X))/.085, -1), [(0, (.22, .08, .05)), (.22, (.95, .42, .12)), (.5, (1, .82, .46)), (.85, (1, .99, .92))]))
im = over(im, layers(np.minimum(.34-np.abs(X), .060-np.abs(Y+.49))/.035, gold_)); im = over(im, layers(np.minimum(.060-np.abs(X), np.minimum(Y+.84, -.52-Y))/.04, [(0, (.16, .07, .03)), (.4, (.52, .26, .12))])); put(45, over(im, layers((.095-np.hypot(X, Y+.88))/.05, gold_)))


im = out.copy(); m = G(im[..., 3:], (3, 3, 0)) if 0 else None
rgb = im[..., :3]; a = im[..., 3:]; blur = G(rgb*a, (6, 6, 0))/np.maximum(G(a, (6, 6, 0)), 1e-3); rgb = np.where(a > .02, rgb, blur)   # colour under the clear parts, so edges don't go dark
q = Image.fromarray(np.uint8(np.clip(np.dstack([rgb, a]), 0, 1)*255+.5)).resize((2048, 2048), Image.LANCZOS); q.save(sys.argv[1] if len(sys.argv) > 1 else 'Assets/Aetherweave/Resources/Textures/Lodge3D/tex_fx_elements.png')
