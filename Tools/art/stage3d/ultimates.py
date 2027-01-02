"""Paints Resources/Textures/Lodge3D/tex_fx_ultimate.png: the emblems that open behind a hero and the finishers that land on the enemies (4 x 4, StageFx.Ultimate).
0 carved sun  1 jade flower  2 great tree  3 whirlpool | 4 wreath of fire  5 loom of threads  6 ring of leaves and bloom  7 card | 8 pillar of fire  9 breaking wave  10 thorn  11 shaft of light | 12 cracked ground  13 tall splash  14 web  15 great bloom"""
import os, sys
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'elements.py')).read(); exec(src[:src.index('# fire: a teardrop')])   # the same brushes as the element sheet
out = np.zeros((N*4, N*4, 4), 'f4'); cl = lambda a: np.clip(a, 0, 1)
def turn(a): return X*np.cos(a)+Y*np.sin(a), -X*np.sin(a)+Y*np.cos(a)
def flat(c, a): return np.dstack([np.ones((N, N, 3), 'f4')*np.array(c, 'f4'), cl(a)])
def light(im, a=.35, r=.95): g = flat(im[1], a*cl(1-R/r)**1.6) if isinstance(im, tuple) else im; return g
gold = [(0, (.38, .17, .02)), (.16, (.86, .50, .08)), (.45, (1, .78, .26)), (.85, (1, .96, .70))]; red = [(0, (.30, .05, .03)), (.25, (.66, .16, .06)), (.7, (.90, .34, .12))]
jade = [(0, (.02, .24, .18)), (.14, (.08, .56, .40)), (.5, (.40, .88, .62)), (.85, (.90, 1, .86))]; green = [(0, (.04, .22, .07)), (.14, (.12, .52, .15)), (.42, (.45, .84, .25)), (.72, (.93, 1, .66))]
water = [(0, (.03, .18, .40)), (.12, (.08, .46, .74)), (.38, (.34, .80, .95)), (.66, (.90, .99, 1))]; fire = [(0, (.50, .07, .02)), (.10, (.92, .24, .04)), (.30, (1, .55, .08)), (.52, (1, .84, .28)), (.74, (1, .98, .80))]
vio = [(0, (.14, .03, .30)), (.20, (.48, .18, .92)), (.5, (.78, .52, 1)), (.85, (1, .94, 1))]
band = lambda r, w: (w-np.abs(R-r))/w
# 0 the carved sun: rings of cut stone and gold, and rays between
im = flat((1, .62, .16), .50*cl(1-R)**1.3)
c_ = np.abs(((A/(2*np.pi)*16) % 1)-.5)*2; big_ = (np.floor(A/(2*np.pi)*16+.0) % 2) == 0; tip = np.where(big_, .97, .84); im = over(im, layers(np.minimum(R-.62, .62+(tip-.62)*cl((c_*-1+1)*1.0)-R)/.07, gold))
im = over(im, layers((.66-R)/.05, red))
for r_, w_ in ((.64, .028), (.50, .020), (.30, .024)): im = over(im, layers(band(r_, w_), gold))
for k in range(20): t = k*np.pi/10; im = over(im, layers((.030-np.hypot(X-np.cos(t)*.57, Y-np.sin(t)*.57))/.024, gold))
for k in range(8):   # stepped blocks between the rings, like a fret
    u, v = turn(k*np.pi/4+np.pi/8); im = over(im, layers(np.minimum.reduce([u-.34, .46-u, .085-np.abs(v)])/.022, gold)); im = over(im, layers(np.minimum.reduce([u-.375, .425-u, .045-np.abs(v)])/.018, red))
q8 = np.abs(np.cos(4*A)); im = over(im, layers((.115+.10*q8**3-R)/.06, gold)); im[..., :3] += (1-im[..., :3])*(cl(1-R/.34)**2*.75)[..., None]; put(0, im)
# 1 jade flower: four pointed petals, a gold vein, a gold heart
im = flat((.25, .95, .60), .42*cl(1-R)**1.3)
for a0, L, wd, pal in ((np.pi/4, .74, .17, green), (0, .97, .25, jade)):
    for k in range(4): u, v = turn(a0+k*np.pi/2); s = cl(u/L); w = wd*np.sin(np.pi*s**.72)**.85; p = layers(np.where((u > 0) & (u < L), (w-np.abs(v))/(wd*.62), -1), pal); im = over(im, p); im = over(im, layers(np.where((u > .1) & (u < L*.86), (.016*(1-s*.6)-np.abs(v))/.012, -1), gold))
im = over(im, layers(band(.20, .030), gold)); put(1, over(im, layers((.14-R)/.08, gold)))
# 2 the great tree (Kyle, 1 Jan: something other than a clover): a ceiba in a jade ring, its roots as wide as its crown
im = flat((.35, 1, .55), .42*cl(1-R)**1.2); im = over(im, layers(band(.90, .050), jade)); im = over(im, layers(band(.815, .014), gold))
for k in range(24): t = k*np.pi/12; im = over(im, layers((.020-np.hypot(X-np.cos(t)*.90, Y-np.sin(t)*.90))/.016, gold))
r = np.random.default_rng(12); wood = [(0, (.28, .15, .03)), (.2, (.80, .52, .14)), (.55, (1, .84, .42)), (.9, (1, .98, .80))]; limb = np.full((N, N), -1., 'f4'); tips = []
def grow(x0, y0, a, L, w, n, spread, lst):
    x1, y1 = x0+np.sin(a)*L, y0+np.cos(a)*L
    global limb; e, t = seg(x0, y0, x1, y1); limb = np.maximum(limb, (w*(1-.38*t)-e)/max(w*.9, .012))
    if n == 0: lst.append((x1, y1)); return
    for sd in (-1, 1): grow(x1, y1, a+sd*spread*r.uniform(.75, 1.15), L*r.uniform(.66, .80), w*.60, n-1, spread*.92, lst)
    if n > 1: lst.append((x1, y1))
e, t = seg(0, -.34, 0, .06); limb = np.maximum(limb, (.085+.05*np.abs(t-.35)**1.2-e)/.08)
for a in (-.78, 0., .78): grow(0, .04, a, .25, .055, 2, .46, tips)
for a in (-1.15, -.55, 0., .55, 1.15): grow(0, -.33, np.pi+a, .19, .048, 1, .42, [])
im = over(im, np.dstack([layers(limb, wood)[..., :3], layers(limb, wood)[..., 3]*(R < .80)]))
for x1, y1 in tips:
    for q in range(4): a = r.uniform(0, 2*np.pi); g = r.uniform(.02, .07); cx1, cy1 = x1+np.cos(a)*g, y1+np.sin(a)*g; im = over(im, layers(np.where(R < .79, r.uniform(.036, .060)-np.hypot(X-cx1, (Y-cy1)*1.15), -1)/.045, jade if q % 2 else green))
for x1, y1 in tips[::3]: im = over(im, layers((.026-np.hypot(X-x1, Y-y1))/.02, gold))
put(2, im)
# 3 whirlpool: three arms winding in
im = flat((.20, .70, 1), .42*cl(1-R)**1.2); sp = (A+5.2*np.log(R+.12))/(2*np.pi)*3; d_ = np.abs((sp % 1)-.5)*2; d = ((.86-d_*1.35)*cl(R*3)+(noise(3.2, 7)-.5)*.5)*1.0; d = np.where(R < .93-(noise(4, 9)-.5)*.16, d, -1); im = over(im, layers(d, water))
fo = (.10-np.abs(d_-.58)+(noise(7, 11)-.5)*.16)/.12; im = over(im, layers(np.where((R > .2) & (R < .90), fo, -1), [(0, (.62, .90, 1)), (.5, (1, 1, 1))])); put(3, over(im, layers((.10-R)/.10, [(0, (.02, .14, .34)), (.6, (.03, .22, .48))])))
# 4 wreath of fire: flames licking outward round a ring
im = flat((1, .45, .10), .45*cl(1-R)**1.1); an = A/(2*np.pi)
def ring_noise(f, rad, seed): r = np.random.default_rng(seed); g = r.random(64).astype('f4'); p = ((an+rad) % 1)*f; i = np.floor(p).astype(int); t = p-i; t = t*t*(3-2*t); g2 = r.random((64, f)).astype('f4'); j = R*9+seed; j0 = np.floor(j).astype(int); tj = j-j0; tj = tj*tj*(3-2*tj); G_ = lambda a, b: g2[a % 64, b % f]; return (G_(j0, i)*(1-t)+G_(j0, i+1)*t)*(1-tj)+(G_(j0+1, i)*(1-t)+G_(j0+1, i+1)*t)*tj
tw = R*.10; saw = np.abs((((an+tw)*13) % 1)-.5)*2; saw2 = np.abs((((an-tw*.6)*21+.3) % 1)-.5)*2; outr = .60+.37*(1-saw)**.8*(.62+.5*ring_noise(13, 0, 3)); inr = .60-.16*(1-saw2)**.9
d = np.minimum(outr-R, R-inr+.02)/.17+(ring_noise(26, .1, 5)-.5)*.35; put(4, over(im, layers(np.where((R < outr) & (R > inr), np.maximum(d, .02), -1), fire)))
# 5 the loom: threads strung across a ring in a star
im = flat((.55, .25, 1), .45*cl(1-R)**1.2); im = over(im, layers(band(.88, .030), vio)); im = over(im, layers(band(.80, .012), vio))
for st, wdt in ((5, .013), (4, .011)):
    for k in range(12): a0, a1 = k*np.pi/6, (k+st)*np.pi/6; e, t = seg(np.cos(a0)*.88, np.sin(a0)*.88, np.cos(a1)*.88, np.sin(a1)*.88); im = over(im, layers((wdt-e)/wdt*.95, vio))
for k in range(12): t = k*np.pi/6; im = over(im, layers((.055-np.abs(X-np.cos(t)*.88)-np.abs(Y-np.sin(t)*.88))/.03, vio))
put(5, over(im, layers((.10-np.abs(X)-np.abs(Y))/.06, vio)))
# 6 ring of leaves round a bloom
im = flat((.55, 1, .40), .40*cl(1-R)**1.2)
def leaf_at(im, t, r0, L, wd, pal, bend=0): u, v = X*np.cos(t)+Y*np.sin(t)-r0, -X*np.sin(t)+Y*np.cos(t); s = cl(u/L); v = v-bend*np.sin(np.pi*s); p = layers(np.where((u > 0) & (u < L), (wd*np.sin(np.pi*s**.8)**.9-np.abs(v))/(wd*.7), -1), pal); im = over(im, p); return over(im, layers(np.where((u > .02) & (u < L*.9), (.009-np.abs(v))/.008, -1), [(0, (.30, .60, .20)), (.5, (.94, 1, .70))]))
for k in range(16): im = leaf_at(im, k*np.pi/8+.2, .52, .42, .085, green if k % 2 else jade, .05)
for k in range(8): im = leaf_at(im, k*np.pi/4, .10, .46, .13, [(0, (.45, .08, .22)), (.18, (.92, .36, .48)), (.55, (1, .72, .74)), (.85, (1, .95, .90))])
put(6, over(im, layers((.15-R)/.09, gold)))
# 7 a card: bark paper, gold edge, a cut stone
cx, cy = np.abs(X)-.50, np.abs(Y)-.82; d = -(np.hypot(np.maximum(cx, 0), np.maximum(cy, 0))+np.minimum(np.maximum(cx, cy), 0)-.12); im = layers(d/.10, gold); im = over(im, layers((d-.085)/.06, [(0, (.12, .05, .10)), (.4, (.30, .10, .22)), (1, (.36, .13, .26))]))
dm = .30-np.abs(X)*.95-np.abs(Y)*.62; im = over(im, layers(dm/.07, gold)); im = over(im, layers((dm-.075)/.10, [(0, (.55, .05, .05)), (.5, (.95, .22, .14)), (1, (1, .70, .50))]))
for sx in (-1, 1):
    for sy in (-1, 1): im = over(im, layers((.055-np.abs(X-sx*.36)-np.abs(Y-sy*.68))/.03, gold))
put(7, im)
# 8 pillar of fire: a standing tongue, torn at the top, wide at the foot
up = (Y+.98)/1.94; wob = (noise(1.8, 61, 4, 1.4, .9)-.5)*.50*up; prof = .40+.26*np.exp(-up*9)+.05*np.sin(up*8+1); body = prof*cl((1-up)*1.55)**.75; d = (body-np.abs(X+wob))/.52-.62*ss(.44, .74, noise(3.2, 66, 4, 1.7, .6))*ss(.15, .9, up); fl = layers(np.where((up > 0) & (up < 1), np.clip(d, -1, 1), -1), fire); fl[..., 3] *= ss(-.99, -.86, Y); put(8, fl)
# 9 a breaking wave, curling to the right
wx, wy = X-.22, Y-.12; wr = np.hypot(wx, wy); wa = np.arctan2(wy, wx); wa = np.where(wa < -np.pi*.75, wa+2*np.pi, wa)   # right -0.2 .. top 1.57 .. left 3.14 .. lower left 3.9
along_ = cl((wa+.35)/(3.9+.35)); arc = np.where((wa > -.35) & (wa < 3.95), (.05+.27*along_**.8)-np.abs(wr-.60-.06*along_), -1)
foot = np.where(X < .22, np.minimum(1.05*np.exp(-((X+.30)/.40)**2)-.98-Y, wr-.40), -1); low = np.minimum(-.66-.16*cl(X)-Y+.05*np.sin(X*9), .92-np.abs(X))
d = np.maximum.reduce([arc, foot, low])/.26+(noise(3, 71)-.5)*.16; d = np.where(Y > -.97, d, -1); im = layers(d, water); st_ = np.abs((wr*8+(noise(2, 72)-.5)*1.1) % 1-.5)*2; im[..., :3] += (np.array([.10, .52, .82])-im[..., :3])*((ss(.70, .96, st_)*.60)*(d > .3))[..., None]
lip = (.085+(noise(6, 74)-.5)*.20-np.abs(wr-.60-.06*along_-(.05+.27*along_**.8)+.03))/.09; im = over(im, layers(np.where((wa > -.35) & (wa < 2.9), lip*ss(2.9, 2.2, wa)+ss(2.2, 2.9, wa)*-.2, -1), [(0, (.62, .90, 1)), (.4, (1, 1, 1))])); tip_ = (.15+(noise(5, 75)-.5)*.2-np.hypot(X-.79, Y+.06))/.12; im = over(im, layers(tip_, [(0, (.62, .90, 1)), (.4, (1, 1, 1))]))
for k in range(18): r = np.random.default_rng(200+k); a = r.uniform(-.4, 2.3); q = r.uniform(.78, .88); im = over(im, layers((r.uniform(.015, .04)-np.hypot(wx-np.cos(a)*q, wy-np.sin(a)*q))/.03, water))
im[..., 3] *= ss(-.97, -.78, Y+(noise(4, 77)-.5)*.2); put(9, im)
# 10 a thorn: a great curved spine with smaller ones on it
t_ = cl((Y+.98)/1.92); cxl = -.34+.62*t_**1.8; w = .21*(1-t_)**.75+.004; d = np.where((Y > -.98) & (Y < .94), (w-np.abs(X-cxl))/.10, -1); thorn_ = [(0, (.10, .14, .03)), (.18, (.24, .42, .10)), (.5, (.48, .70, .20)), (.85, (.90, .96, .58))]; im = flat((0, 0, 0), np.zeros((N, N)))
for k, (tt, sd) in enumerate(((.16, 1), (.28, -1), (.42, 1), (.55, -1), (.68, 1))):
    x0, y0 = -.34+.62*tt**1.8, -.98+1.92*tt; L = .52*(1-tt*.55); e, s = seg(x0, y0, x0+sd*L, y0+L*.55); im = over(im, layers((.085*(1-s)*(1-tt*.4)+.003-e)/.045, thorn_))
im = over(im, layers(d, thorn_)); im[..., 3] *= ss(-.99, -.88, Y); put(10, im)
# 11 a shaft of light
e = np.abs(X); a = .55*np.exp(-(e/.42)**2)+.55*np.exp(-(e/.20)**2); a = a*ss(-1, -.90, Y)*ss(1, .55, Y)*ss(1, .75, e); c = np.array([1, .76, .26])+(np.array([1, 1, .90])-np.array([1, .76, .26]))*np.exp(-(e/.26)**2)[..., None]; put(11, np.dstack([c, cl(a)]))
# 12 cracked ground, from above
d = np.full((N, N), -1., 'f4'); r = np.random.default_rng(8)
for k in range(11):
    a = k*2*np.pi/11+r.uniform(-.2, .2); p = np.array([0., 0.]); w0 = .060
    for s in range(4): a += r.uniform(-.5, .5); q = p+np.array([np.cos(a), np.sin(a)])*r.uniform(.18, .27); e, t = seg(*p, *q); d = np.maximum(d, (w0*(1-.25*t)-e)/.045); p = q; w0 *= .68
im = flat((1, 1, 1), .35*cl(1-R/.9)**1.5); put(12, over(im, np.dstack([np.ones((N, N, 3)), ss(0, .5, d)])))
# 13 a tall splash
best = np.full((N, N), -1., 'f4')
for k in range(11):
    a = (k-5)/5*.72; L = 1.55-.95*abs(a)+.22*np.sin(k*2.3); x1, y1 = np.sin(a)*L*.95, -.92+np.cos(a)*L; mx, my = np.sin(a)*.42, -.92+.62*np.cos(a)*L
    for p, q, r0, r1 in (((0, -.95), (mx, my), .20, .12), ((mx, my), (x1, y1), .12, .03)): e, t = seg(*p, *q); best = np.maximum(best, (r0+(r1-r0)*t-e)/.14)
    best = np.maximum(best, (.045+.02*(k % 3)-np.hypot(X-x1*1.08, Y-y1-.05))/.06)
im = layers(best+(noise(3, 81)-.5)*.4, water); im[..., 3] *= ss(-.98, -.72, Y); put(13, im)
# 14 a web to close over them: spokes and rings, heavy at the rim
im = np.zeros((N, N, 4), 'f4'); d = np.full((N, N), -1., 'f4')
for k in range(9): u, v = turn(k*np.pi/9+.1); d = np.maximum(d, (.016-np.abs(v))/.014)
for i_, r_ in enumerate((.20, .38, .56, .74, .92)): sag = r_*(1-.10*(1-np.abs(((A-.1)/(np.pi/9)) % 1-.5)*2)**1.5); d = np.maximum(d, (.013+.002*i_-np.abs(R-sag))/.013)
im = layers(np.where(R < .96, d, -1), vio); put(14, over(flat((.55, .25, 1), .25*ss(.3, .95, R)*ss(1, .94, R)), im))
# 15 a great bloom seen from the front
im = flat((1, .55, .65), .35*cl(1-R)**1.2)
for n_, r0, L, wd, pal in ((10, .24, .72, .20, [(0, (.42, .05, .22)), (.16, (.86, .22, .42)), (.55, (1, .58, .62)), (.9, (1, .88, .80))]), (8, .12, .56, .17, [(0, (.55, .12, .22)), (.16, (.98, .44, .46)), (.55, (1, .76, .66)), (.9, (1, .96, .86))])):
    for k in range(n_): im = leaf_at(im, k*2*np.pi/n_+(.3 if n_ == 8 else 0), r0-.1, L, wd, pal)
im = over(im, layers((.20-R)/.12, gold)); put(15, im)
im = out; rgb = im[..., :3]; a = im[..., 3:]; blur = G(rgb*a, (6, 6, 0))/np.maximum(G(a, (6, 6, 0)), 1e-3); rgb = np.where(a > .02, rgb, blur)
Image.fromarray(np.uint8(cl(np.dstack([rgb, a]))*255+.5)).save(sys.argv[1] if len(sys.argv) > 1 else 'Assets/Aetherweave/Resources/Textures/Lodge3D/tex_fx_ultimate.png', optimize=True)
