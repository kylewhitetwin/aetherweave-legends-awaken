"""Draws StageCutIn (the Ultimate banner) outside Unity, piece for piece, for films and hero sheets. Same pictures, places and times as
BattleStageCutIn.cs: change both together. frame(id, bg, t) -> picture."""
import os, sys, json, math, functools, numpy as np, cv2
from PIL import Image, ImageFilter
sys.path.insert(0, '/tmp'); HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from banner3 import CH, cols, order, emblem, EMB, FR, F, art_of, uc, ec, BITS, R
from PIL import ImageDraw
W, H = 1280, 720; S = H/1080; bh = H*.46; bw = W*1.35; TILT = -8.; HX, DR, NX, NW = -.20, .035, .055, .415
part = functools.lru_cache(None)(lambda n: np.asarray(Image.open(R+'Resources/BattleHud/%s.png' % n).convert('RGBA'), np.float32)/255)
def _soft(): y, x = np.mgrid[0:128, 0:128]; d = np.hypot((x+.5)/64-1, (y+.5)/64-1); a = np.clip(1-d, 0, 1)**2; return np.dstack([np.ones((128, 128, 3)), a]).astype(np.float32)
SOFT = _soft(); WHITE = np.ones((4, 4, 4), np.float32); arr = lambda im: np.asarray(im, np.float32)/255
c3 = lambda c: np.array(c, np.float32)[:3]/(255 if max(c) > 1 else 1); mix = lambda a, b, k: c3(a)*(1-k)+np.asarray(b, np.float32)*k; ONE = np.ones(3, np.float32); INK = np.array([.016, .031, .039], np.float32)
cl = lambda x: min(1., max(0., x)); eo = lambda x: 1-(1-cl(x))**3; ei = lambda x: cl(x)**3
def back(x): u = cl(x)-1; return 1+2.9*u**3+1.9*u*u
class Pic:
    def __init__(s, bg): s.a = arr(bg.convert('RGB').resize((W, H))).copy(); s.sy = 1.; yy, xx = np.mgrid[0:H, 0:W]; r = math.radians(-TILT); X, Y = xx-W/2, H/2-yy; s.v = -X*math.sin(-r)+Y*math.cos(r); s.u = X*math.cos(r)+Y*math.sin(-r); s.cx = X+Y*.45
    def put(s, tex, x, y, w, h, rot=0, col=ONE, a=1., clip=None, up=False, glint=None, lit=True):
        """x, y in the band (its middle 0, 0; up is plus); rot on top of the band's own tilt; clip 'body' or 'window'"""
        if a <= .003 or w < .5 or h < .5: return
        r = math.radians(-TILT); X = x*math.cos(r)+y*math.sin(r); Y = -x*math.sin(r)+y*math.cos(r)   # the band leans down to the right
        if up: X, Y, ang = x, y, rot
        else: ang = rot+TILT
        px, py = W/2+X, H/2-Y; th, tw = tex.shape[:2]; k = math.radians(ang); c, n = math.cos(k), math.sin(k); sx, sy = w/tw, h/th
        if sx < .5 and sy < .5 and min(tw, th) > 64: f = min(.5/sx, .5/sy); tex = mip(tex, f); th, tw = tex.shape[:2]; sx, sy = w/tw, h/th
        M = np.array([[c*sx, n*sy, px-c*sx*tw/2-n*sy*th/2], [-n*sx, c*sy, py+n*sx*tw/2-c*sy*th/2]], np.float64); q = M@np.array([[0, tw, 0, tw], [0, 0, th, th], [1, 1, 1, 1.]])
        x0, x1, y0, y1 = max(0, int(q[0].min())-1), min(W, int(q[0].max())+2), max(0, int(q[1].min())-1), min(H, int(q[1].max())+2)
        if x1 <= x0 or y1 <= y0: return
        M[0, 2] -= x0; M[1, 2] -= y0; p = premul(tex); o = cv2.warpAffine(p, M, (x1-x0, y1-y0), flags=cv2.INTER_LINEAR); al = o[..., 3:]*a; rgb = o[..., :3]*a*np.asarray(col, np.float32)
        if glint is not None: d = (s.cx[y0:y1, x0:x1]-glint)/(70*S); g = (np.exp(-d*d)*.75)[..., None]; rgb = np.minimum(rgb*(1+g)+np.array([1, .93, .72], np.float32)*g*.55*rgb.max(2, keepdims=True), np.maximum(al, rgb))
        if clip:
            v = s.v[y0:y1, x0:x1]; m = np.clip(bh/2*s.sy-np.abs(v)+.5, 0, 1) if clip == 'body' else np.clip(v+bh/2*s.sy+.5, 0, 1); m = m[..., None]; al = al*m; rgb = rgb*m
        d = s.a[y0:y1, x0:x1]; d *= 1-al; d += rgb
_pm = {}; _mp = {}
def premul(t):
    k = id(t)
    if k not in _pm: _pm[k] = (t, np.dstack([t[..., :3]*t[..., 3:], t[..., 3]]))
    return _pm[k][1]
def mip(t, f):
    k = (id(t), round(math.log2(max(f, 1))))
    if k not in _mp: n = 2**k[1]; p = cv2.resize(premul(t), (max(1, t.shape[1]//n), max(1, t.shape[0]//n)), interpolation=cv2.INTER_AREA); _mp[k] = (t, np.dstack([p[..., :3]/np.maximum(p[..., 3:], 1e-4), p[..., 3]]))
    return _mp[k][1]
def gems(t, c): L = t[..., :3].max(2, keepdims=True); cool = np.clip((np.minimum(t[..., 1], t[..., 2])-t[..., 0])*5, 0, 1)[..., None]; return np.dstack([t[..., :3]*(1-cool)+np.clip(c3(c)*L*1.15+np.clip(L-.72, 0, 1)*1.1, 0, 1)*cool, t[..., 3]]).astype(np.float32)
AT = [0, .30, .46, .53, .62, .78, 1]; TONE = np.array([(255, 252, 226), (255, 246, 200), (255, 222, 120), (224, 150, 48), (246, 190, 84), (255, 232, 150), (255, 240, 180)])/255
def words(txt, f, fill, edge=None, ew=0, shadow=0, gold=False):
    b = f.getbbox(txt, anchor='ls'); p = int(ew+shadow+6); w, h = b[2]-b[0]+2*p, b[3]-b[1]+2*p; at = (p-b[0], p-b[1]); o = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(o)
    if shadow: d.text((at[0]+shadow*.5, at[1]+shadow), txt, font=f, fill=(0, 0, 0, 190), anchor='ls', stroke_width=int(round(ew)))
    if edge: d.text(at, txt, font=f, fill=edge, anchor='ls', stroke_width=max(1, int(round(ew))))
    if fill is not None:
        m = Image.new('L', (w, h)); ImageDraw.Draw(m).text(at, txt, font=f, fill=255, anchor='ls')
        if gold: y = np.clip((np.arange(h)-p)/(h-2*p), 0, 1); g = np.stack([np.interp(y, AT, TONE[:, i]) for i in range(3)], 1)*255; o.paste(Image.fromarray(np.uint8(np.broadcast_to(g[:, None], (h, w, 3)))), (0, 0), m)
        else: o.paste(tuple(fill), (0, 0), m)
    return arr(o), -b[1]+p, p   # picture, its baseline from the top, its padding
def ripple(al, r): z = lambda dx, dy: cv2.warpAffine(al, np.float32([[1, 0, dx], [0, 1, dy]]), al.shape[::-1]); return z, r
def halo_of(al, sp):   # ArtGlowUI's taps
    r = sp*al.shape[0]; z = lambda dx, dy: cv2.warpAffine(al, np.float32([[1, 0, dx], [0, 1, dy]]), al.shape[::-1]); a = al*2
    for dx, dy, k in [(1, 0, 1), (-1, 0, 1), (0, 1, 1), (0, -1, 1)]+[(x*.7, y*.7, 1) for x in (1, -1) for y in (1, -1)]+[(1.9, 0, .5), (-1.9, 0, .5), (0, 1.9, .5), (0, -1.9, .5)]: a = a+z(dx*r, dy*r)*k
    return np.clip(a/12*1.35, 0, 1)
@functools.lru_cache(3)
def kit(id):
    c = CH[id]; e = c['element']; col = c3(cols[order.index(e)]); paint = c3((226, 132, 30)) if e == 'solar' else col; k = dict(col=col, paint=paint, bright=mix(col, ONE, .35), e=e, star=c['rarity'] >= 5)
    a, _ = art_of(id); q = 1100/a.height; a = arr(a.resize((int(a.width*q), 1100), Image.LANCZOS)) if q < 1 else arr(a); al = a[..., 3]; fr = FR.get(id, [0, 0, 1]); k['fr'] = fr; r = .008*a.shape[0]; z = lambda dx, dy: cv2.warpAffine(al, np.float32([[1, 0, dx], [0, 1, dy]]), al.shape[::-1])
    k['sh'] = np.dstack([np.zeros(a.shape[:2]+(3,), np.float32), np.pad(halo_of(al, .013), 0)]); k['gl'] = np.dstack([np.ones(a.shape[:2]+(3,), np.float32), halo_of(al, .006)])
    nb = sum(z(dx*r, dy*r) for dx, dy in [(1, 0), (-1, 0), (0, 1), (0, -1), (.7, .7), (-.7, -.7), (.7, -.7), (-.7, .7)])/8; ed = np.clip((1-nb)*1.9, 0, 1)[..., None]*.58; rgb = a[..., :3]*(1-ed)+mix(col, ONE, .55)*ed
    lo = (np.clip((np.linspace(0, 1, a.shape[0])-.34)/.30, 0, 1)**1.4*.55)[:, None, None]; rgb = rgb*(1-lo)+mix(paint, INK, .72)*lo; k['art'] = np.dstack([np.clip((rgb-.5)*1.06+.515, 0, 1), al]).astype(np.float32); k['h'] = bh*2.08*fr[2]; k['w'] = k['h']*a.shape[1]/a.shape[0]
    k['ring'] = gems(part('hud_rim_ready'), col); k['gem'] = gems(part('banner_gem'), col); k['em'] = arr(uc(emblem(id))); k['still'] = EMB[emblem(id)] == 'Tree'; k['gold'] = part('banner_gold'); k['goldf'] = k['gold'][::-1].copy(); k['cells'] = [arr(ec(int(b))) for b in BITS[e]]; k['cid'] = BITS[e]; i = ['ember', 'verdant', 'tide', 'solar', 'arcane'].index(e); n = part('banner_near'); k['near'] = n[:, i*128:i*128+128].copy(); k['el'] = i
    n0 = c['name'].split(); nm = (' '.join(n0[:2]) if n0[0] in ('The', 'Sir', 'Lord') else n0[0]).rstrip(','); sz = 92*S; w = F(200).getlength(c['ultName'])/200
    if w*sz > NW*W: sz = NW*W/w
    f = F(200).font_variant(size=sz); k['sz'] = sz; k['uw'] = f.getlength(c['ultName']); k['back'] = words(c['ultName'], f, (58, 26, 8, 255), (41, 18, 5, 255), 4*S, 9*S); k['face'] = words(c['ultName'], f, (255,)*4, gold=True); k['hot'] = words(c['ultName'], f, (255, 252, 237, 255))
    g = lambda q: tuple(int(v*255) for v in q)+(240,); fw = F(42*S); k['who'] = words(nm, fw, (246, 250, 246, 255), g(mix(paint, INK, .75)), 2.5*S, 5*S); k['ww'] = fw.getlength(nm)+24*S; ts = 26*S; tw = F(200, 'Cinzel-Bold').getlength(c['title'])/200; ts = min(ts, (NW*W-k['ww'])/tw); k['tagsz'] = ts/S; k['tag'] = words(c['title'], F(200, 'Cinzel-Bold').font_variant(size=ts), g(mix(col, ONE, .55)), (10, 13, 13, 230), 2*S)
    return k
def frame(id, bg, t, hud=None):
    """bg: the fight without its buttons; hud: the same with them (they fade out and back)"""
    k = kit(id); col, paint, bright = k['col'], k['paint'], k['bright']; ha = 1-cl(t/.10) if t < 1.16 else cl((t-1.33)/.22)
    if hud is not None and ha > 0: bg = Image.blend(bg, hud, ha)
    p = Pic(bg); away = cl((t-1.16)/.20); p.put(part('banner_dim'), 0, 0, W+6, H+6, col=paint*.10, a=cl(t/.12)*(1-away), up=True); shut = ei((t-1.19)/.14); sy = back(t/.13) if t < .13 else 1-shut; p.sy = max(0, sy); on = t < 1.33; U = lambda rng, a, b: rng.uniform(a, b); rng = np.random.default_rng(7)
    x = -.85+(HX+.85)*eo((t-.03)/.24) if t < .27 else HX+DR*(t-.27)/.89 if t < 1.16 else HX+DR+(.95-HX-DR)*ei((t-1.16)/.18); gx = (-.62+1.32*(t-.44)/.54)*W; span = bw+W*.9; L = [(U(rng, 5, 16), U(rng, .2, .5), U(rng, .3, .85), U(rng, -.4, .4), U(rng, 2.4, 4.6), rng.random()) for _ in range(12)]
    def gold(side):
        y = (.5 if side else -.5)*bh*sy; n = math.ceil(bw/(912*S))+1
        for i in range(n): p.put(k['gold'] if side else k['goldf'], (i-(n-1)/2)*912*S, y, 912*S+1, 38*S, glint=gx)
    if on:
        for s_ in (-1, 1): p.put(SOFT, 0, s_*bh/2*sy-12*S, bw*1.2, 190*S, col=ONE*0, a=.8)
        for s_ in (-1, 1): p.put(SOFT, 0, s_*bh/2*sy, bw, 150*S, col=col, a=.55)
        if sy > .01:
            r = eo((t-.06)/.36); z = .55+.45*r; big = bh*1.72*z; sx = (HX+.3*DR*cl((t-.27)/.89))*W; b = lambda tex, X, Y, w, h, **q: p.put(tex, X, Y*sy, w, h*sy, clip='body', **q)
            b(part('banner_body'), 0, 0, bw, bh, col=paint); b(part('banner_light'), 0, 0, bw, bh, col=mix(paint, ONE, .5), a=r*(.9+.1*math.sin(t*7))); b(SOFT, sx, 0, big*1.5, big*1.5, col=bright, a=.55); b(part('banner_disc'), sx, 0, big*.83, big*.83, col=mix(paint, INK, .86), a=.98); b(SOFT, sx, 0, big*.86, big*.86, col=bright, a=.34)
            b(k['em'], sx, 0, big*.8, big*.8, rot=0 if k['still'] else 12+16*t, col=mix(col, (1, .94, .78), .45), a=.52); b(k['ring'], sx, 0, big, big, rot=8+95*(1-r)-11*t, glint=gx)
            for th, a, ln, y, sp, ph in L: b(SOFT, span/2-((ph+t*sp*W/span) % 1)*span, y*bh, W*ln, th*S, col=mix(col, ONE, .7), a=a)
            b(SOFT, W*.27, -4*S, W*.9, bh*1.05, col=ONE*0, a=.85)
        gold(1)
        if sy > .01:
            fr = k['fr']; sc = 1+.025*cl(t/1.16); ay = (.78+fr[1])*bh-k['h']*.47+0*S; ax = (x+fr[0])*W; d = lambda X, Y: (ax+X, ay+Y); ay = (ay+bh/2)*sy-bh/2*sy
            for tex, (X, Y), c_, a in ((k['sh'], (20*S, -16*S), ONE, .72), (k['gl'], (-3*S, 3*S), mix(col, ONE, .45), .46), (k['art'], (0, 0), ONE, 1)): p.put(tex, ax+X, ay+bh*.5*0+Y, k['w']*sc, k['h']*sc*sy, rot=-TILT, col=c_, a=a, clip='window')
        gold(0)
    show = cl(t/.2)*cl((1.33-t)/.14); rng = np.random.default_rng(11); el = k['el']; lean = lambda c, sw, tu: 8+15*math.sin(sw) if el == 0 else 180 if c in (13, 15, 5) else tu
    for i in range(15):
        s_, ph, sp, y, ro, spn = U(rng, 40, 108)*S, rng.random(), U(rng, .45, .95), U(rng, -.62, .75), U(rng, 0, 360), U(rng, -220, 220); q = (ph+t*sp) % 1; bx = (.62-1.3*q)*W; by = (y+.1*math.sin(q*9+i))*bh
        if abs(bx-x*W) < W*.11 and by > -.05*bh or bx > W*.02 and abs(by) < bh*.33: continue
        p.put(k['cells'][i % 3], bx, by, s_, s_, rot=lean(k['cid'][i % 3], q*20+i, ro+spn*t), a=show*math.sin(math.pi*min(1, q*1.02))**.4)
    for i in range(34 if k['star'] else 0):
        z = U(rng, 10, 34)*(1.8 if i % 7 == 0 else 1)*S; X = (U(rng, -.62, .30)+U(rng, -.25, .25))*W; Y = U(rng, -.55, .85)*bh; p.put(SOFT, X+U(rng, -60, -15)*S*t, Y+U(rng, 12, 60)*S*t, z, z, col=(1, .84, .45), a=show*(.55+.45*math.sin(U(rng, 0, 6.3)+t*U(rng, 4, 9))))
    for i in range(5):   # and never a big soft one over his face
        z = U(rng, 190, 300)*(1.9 if el >= 3 else 1)*S; q = (i*.2+U(rng, 0, .1)+t*U(rng, 1, 1.5)) % 1; y = (.72 if i % 2 == 0 else -.64)+U(rng, -.06, .06); ro = {0: 8, 2: 180, 3: 0, 4: 0}.get(el, U(rng, 0, 360)); nx_ = (.8-1.6*q)*W; far = cl((abs(nx_-x*W)-W*.12)/(W*.06)) if y > 0 else 1; p.put(k['near'], nx_, (y+.05*math.sin(q*6+i))*bh, z, z, rot=ro+(U(rng, -120, 120)*t if el == 1 else 0), a=.75*show*far)
    # the names
    off = 0 if t < 1.16 else ei((t-1.16)/.16); nx = (NX+off*.5-.010*cl((t-.38)/.78))*W; land = cl((t-.26)/.12); press = 1.55-.55*land**2 if t < .38 else 1-.035*math.sin(math.pi*cl((t-.38)/.10)); glow = cl(1-(t-.38)/.26); leave = 1-cl((t-1.16)/.14); ia = cl((t-.26)/.05)*leave; sz, uw = k['sz'], k['uw']
    if t >= .38: p.put(SOFT, nx+uw/2, -12*S, uw*1.5, sz*3.2, col=mix(col, ONE, .6), a=.55*glow**2*ia)
    def word(w, X, Y, a, sc=1., cx=None, **q):   # X: left of the line, Y: its baseline
        tex, base, pad = w; h, wd = tex.shape[:2]; cx_ = X-pad+wd/2; cy = Y+base-h/2
        if cx is not None: cx_ = cx[0]+(cx_-cx[0])*sc; cy = cx[1]+(cy-cx[1])*sc
        p.put(tex, cx_, cy, wd*sc, h*sc, a=a, **q)
    if t > .26:
        bl = -12*S-sz*.35; c_ = (nx+uw/2, -12*S); word(k['back'], nx, bl, ia, press, c_); word(k['face'], nx, bl, ia, press, c_, glint=gx); word(k['hot'], nx, bl, ia if t < .38 else glow**2*ia, press, c_)
    w1 = eo((t-.34)/.18); top = sz*.5+4*S; un = -(sz*.62+34*S); word(k['who'], nx+4*S+(1-w1)*46*S, top+8*S, w1*leave); word(k['tag'], nx+k['ww']+(1-w1)*80*S, top+14*S, w1*leave); rw = W*.40*eo((t-.34)/.24); p.put(part('banner_line'), nx+6*S+rw/2, un, rw, 8*S, a=leave, glint=gx); gz = back((t-.38)/.16) if t >= .38 else 0; p.put(k['gem'], nx-12*S, un, 44*S*gz, 60*S*gz, a=leave, glint=gx)
    rng = np.random.default_rng(23); e0 = t-1.16
    for i in range(30):
        X = U(rng, -.58, .52); z, y, vx, vy, ro, spn, life = U(rng, 54, 170)*S, U(rng, -.34, .34), U(rng, .1, .95)*W, U(rng, -1.15, 1.15)*bh, U(rng, 0, 360), U(rng, -420, 420), U(rng, .26, .42); q = (e0-(X+.58)*.06)/life
        if q <= 0 or q >= 1: continue
        o = 1-(1-q)**2; z *= .7+.5*o; p.put(k['cells'][i % 3], X*W+vx*life*1.4*o, y*bh+vy*life*1.6*o, z, z, rot=lean(k['cid'][i % 3], i, ro+spn*q*life), a=cl(q/.12)*cl((1-q)/.55))
    sm = cl((t-1.19)/.10)*(1-cl((t-1.33)/.16)); p.put(SOFT, 0, 0, bw, (40+110*(1-shut))*S, col=mix(col, ONE, .75), a=.85*sm)
    if t < .10: p.a = p.a*(1-.4*(1-t/.1))+.4*(1-t/.1)
    return Image.fromarray(np.uint8(np.clip(p.a, 0, 1)*255))
if __name__ == '__main__':
    P = '/mnt/user-data/uploads/Aetherweave/StagePictures/'; bg = Image.open(P+'Jungle_Day_Clear.png').convert('RGB').resize((W, H), Image.LANCZOS); T_ = [.06, .14, .24, .30, .36, .42, .60, .75, .95, 1.15, 1.22, 1.28, 1.33, 1.40, 1.50]; im = Image.new('RGB', (3*640, 5*360))
    for i, t in enumerate(T_): im.paste(frame(sys.argv[1] if len(sys.argv) > 1 else 'lin', bg, t).resize((640, 360), Image.LANCZOS), (i % 3*640, i//3*360))
    im.save('/tmp/fb.jpg', quality=90)
