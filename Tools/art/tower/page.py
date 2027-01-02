"""Draws the tower page (Screens/TowerScreen.cs) with the same numbers and pictures, for Kyle to look at: page.py stills | film."""
import json, math, sys, os, functools, subprocess, glob
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..'))
src = open('Tools/art/tower/mockup.py').read().split("# ---------------- the tower: painted")[0]; exec(src.replace("/home/claude/aetherweave-legends-awaken/", ''))
D = json.load(open(R + 'Content/default_content.json')); EN = {e['id']: e for e in D['enemies']}; CH = {c['id']: c for c in D['characters']}; TEAM = json.load(open('Tools/art/tower/tm.json')) if 'prism' not in sys.argv else ['lucien', 'tavi', 'toma', 'renzo', 'kesh']
def put(b, im, x, y):
    X, Y = int(x), int(y); x1, y1 = min(im.width, b.width - X), min(im.height, b.height - Y); x0, y0 = max(0, -X), max(0, -Y)
    if x1 > x0 and y1 > y0: b.alpha_composite(im.crop((x0, y0, x1, y1)), (max(0, X), max(0, Y)))
VX, VW, VH, FH, BH, SKY, FOOT, MID = 92, 920, 1080, 192, 280, 190, 96, 460
GOLD, GB, GL, PAR, MUTE = (255, 205, 104), (255, 226, 140), (255, 230, 170), (236, 222, 200), (170, 160, 150)
IC = {'SkillScroll': 'item_scroll', 'Gold': 'item_gold', 'Totem3': 'item_totem_3', 'Totem4': 'item_totem_4', 'Totem5': 'item_totem_5', 'Gems': 'item_gems_small', 'SummonTicket': 'item_ticket', 'ElderTome': 'item_tome'}
WORD = {'SkillScroll': ' Painted Codices', 'Gold': ' beans', 'Totem3': ' Bronze Totem', 'Totem4': ' Silver Totem', 'Totem5': ' Gold Totem', 'Gems': ' Aether Gems', 'SummonTicket': ' Summon Ticket', 'ElderTome': ' Old Codices'}
short = lambda n: (lambda p: ' '.join(p[:2]) if p[0] in ('Sir', 'Lord', 'The') else p[0])(n.split())
def soft(b, x, y, w, h, c, a): put(b, soft_(int(w), int(h), c, round(a, 2)), x, y)
@functools.lru_cache(400)
def soft_(w, h, c, a): return glow(256, c, a).resize((w, h))
def fitline(b, s, x, y, sz, c, a, f, w):
    while F(sz, f).getlength(s) > w and sz > 18: sz -= 1
    text(b, s, x, y, sz, c, a, f, 2)
@functools.lru_cache(None)
def figure(id, side, flip, kind, dim):
    fs = glob.glob(RS + 'BattleSprites/%s_chibi/idle.*' % id); fs = [f for f in fs if not f.endswith('meta')]
    if not fs: return None
    p = Image.open(fs[0]).convert('RGBA').resize((int(side * 1.5),) * 2, Image.LANCZOS); p = p.transpose(Image.FLIP_LEFT_RIGHT) if flip else p; a = np.asarray(p, float) / 255; al = a[..., 3]; rgb = a[..., :3]
    if kind == 'bound':
        L = (rgb @ np.array([.3, .59, .11]))[..., None]; V = np.array([.62, .36, 1.]); N = lambda r: np.mean([np.roll(al, (int(round(math.sin(t) * r * al.shape[0])), int(round(math.cos(t) * r * al.shape[0]))), (0, 1)) for t in np.arange(8) * math.pi / 4], 0)
        ln = np.clip((1 - N(.008)) * 1.5, 0, 1) * np.clip((al - .5) * 2, 0, 1); o = np.array([.045, .03, .10]) + np.clip((L - .06) * 1.25, 0, 1) ** 1.25 * np.array([.36, .26, .66]); o = o * .86 + rgb * .14 + V * ln[..., None] * .72
        ha = N(.02) * .5 + N(.04) * .35; rgb = V * (1 - al[..., None]) + o * al[..., None]; al = np.clip(al + ha * .55 * (1 - al), 0, 1)
    elif kind: rgb = rgb * np.array(kind)
    return Image.fromarray(np.uint8(np.clip(np.dstack([rgb * dim, al]), 0, 1) * 255)).resize((int(side),) * 2, Image.LANCZOS)
def face(b, eid, x, y, z, edge):
    e = EN[eid]; h = e.get('hero') or e.get('bossHero'); q = Image.open(R + 'Art/Portraits/%s.png' % h).convert('RGBA') if h else next((Image.open(f).convert('RGBA') for f in glob.glob(R + 'Art/Enemies/%s.*' % eid) if not f.endswith('meta')), Image.new('RGBA', (200, 200), (90, 60, 60, 255)))
    s = min(q.size); q = q.crop(((q.width - s) // 2, 0, (q.width + s) // 2, s)).resize((int(z),) * 2, Image.LANCZOS)
    if e.get('threadbound'): a = np.asarray(q, float).copy(); a[..., :3] *= np.array([.69, .42, 1.]) if 0 else np.array([.62, .50, .98]); q = Image.fromarray(a.astype('uint8'))
    k = 3; m = Image.new('L', (int(z) * k,) * 2); ImageDraw.Draw(m).ellipse((2, 2, z * k - 2, z * k - 2), fill=255); m = m.resize(q.size); c = Image.new('RGBA', q.size, (36, 26, 44, 255)); c.alpha_composite(q); c.putalpha(m)
    g = Image.new('RGBA', (int(z) * k,) * 2); ImageDraw.Draw(g).ellipse((3, 3, z * k - 3, z * k - 3), outline=edge + (255,), width=12); c.alpha_composite(g.resize(q.size, Image.LANCZOS)); put(b, c, x, y)
class Page:
    def __init__(s, tid, cleared):
        s.t = next(x for x in D['towers'] if x['id'] == tid); s.day = tid == 'prism'; s.fl = s.t['floors']; s.n = len(s.fl); s.cl = cleared; s.top = {}; s.drop = 0; y = SKY
        for i in range(s.n - 1, -1, -1): s.top[i] = y; y += s.h(i)
        s.total = y + FOOT; s.y1 = y
    boss = lambda s, i: (i + 1) % 5 == 0
    h = lambda s, i: BH if s.boss(i) else FH
    side = lambda s, i: 1 if i % 2 == 0 else -1
    def stand(s, i): return MID - (272 if s.boss(i) else s.side(i) * 196), s.top[i] + s.h(i) - 3
    def off(s, i): return min(max(s.top[i] + s.h(i) * .5 - VH * .60, 0), s.total - VH)
    def folk(s, v, i, y0):
        w = s.fl[i]['waves'][-1]['enemies']; lead = next((e for e in w if EN[e]['boss']), None) if 1 else None; l = []
        for e in w:
            if e == lead: continue
            if not EN[e].get('threadbound') and e in l: continue
            l.append(e)
        dim = 1 if i <= s.cl else .62; foot = y0 + s.h(i) - 3; n = len(l)
        def one(e, x, sd):
            E_ = EN[e]; id = e; fl = False; k = 'bound' if E_.get('threadbound') else None; he = E_.get('hero') or E_.get('bossHero')
            f = figure(id, sd, False, k, dim)
            if f is None and he: id = he; fl = True; f = figure(id, sd, True, k, dim)
            soft(v, x - sd * .3, foot - sd * .07, sd * .6, sd * .13, (0, 0, 0), .55)
            if f is None: z = sd * .62; face(v, e, x - z / 2, foot - z - 12, z, (150, 110, 50)); MISS.add(e); return
            put(v, f, x - sd / 2, foot - sd * .955)
        for k in range(n): one(l[k], MID + (-1 if k % 2 == 0 else 1) * (104 + 50 * (k // 2)) if lead else MID + s.side(i) * 34 + (k - (n - 1) * .5) * (52 if n > 3 else 74), 150 if lead else 142)
        if lead: one(lead, MID, 222)
    def draw(s, sel, off=None, cl=None, lit=None, hero=None, flip=False, t=0., folk=True):
        cl = s.cl if cl is None else cl; lit = lit or {}; off = s.off(sel) if off is None else off; oy = int(off)
        bg = op('Art/Backgrounds/%s.png' % ('bg_sky' if s.day else 'bg_night')); k = max(W / bg.width, H / bg.height); bg = bg_(s.day); im = bg.copy()
        v = Image.new('RGBA', (VW, VH)); soft(v, -120, SKY - 90 - oy, VW + 240, s.y1 - SKY + 260, (0, 0, 0), .35 if s.day else .6); ImageDraw.Draw(v).rectangle((30, s.y1 - oy, VW - 30, s.y1 - oy + 500), fill=(51, 38, 28, 255) if s.day else (13, 13, 23, 255)); hr = 'day_' if s.day else 'night_'
        for i in range(s.n - 1, -1, -1):
            y0 = s.top[i] - oy; h = s.h(i)
            if y0 > VH + 200 or y0 + h < -200: continue
            b = s.boss(i); L = lit.get(i, 1. if i < cl else 0.); kd = 'boss_' if b else 'floor_'
            for st, a in (('dark', 1.), ('lit', L)):
                if a <= .01 or (st == 'dark' and L >= 1): continue
                q = op('BattleHud/tower_%s%s%s.png' % (kd, hr, st)); q = q.transpose(Image.FLIP_LEFT_RIGHT) if not b and s.side(i) < 0 else q
                if a < 1: q = q.copy(); q.putalpha(q.getchannel('A').point(lambda p: int(p * a)))
                put(v, q, 0, y0)
            tx = 151 if b else 115; ty = y0 + h - (150 if b else 120)
            if L > .05: [soft(v, MID + g * tx - 110, ty - 110, 220, 220, (255, 140, 51), L * (.20 + .22 * (.5 + .28 * math.sin(t * 9 + i * 1.7 + q * 2.1) + .22 * math.sin(t * 15.3 + i + q)))) for q, g in enumerate((-1, 1))]
            if s.day: c = EC[s.fl[i]['element']]; soft(v, MID - 130, y0 + h - (250 if b else 190), 260, 290 if b else 220, c, .35 if i < cl else .55)
            if folk and i >= cl: s.folk(v, i, y0)
            done = i < cl; nx = i == cl; x = 96 if b else MID - s.side(i) * 302; y = y0 + (66 if b else h - 86); dd = ImageDraw.Draw(v); dd.ellipse((x - 48, y - 48, x + 48, y + 48), fill=(18, 13, 13, 247)); rg = fit(op('UI/Relic/reward_ring.png'), w=124)
            if not (done or nx): a = np.asarray(rg, float).copy(); a[..., :3] *= np.array([.95, .5, .42] if b else [.55, .57, .70]); rg = Image.fromarray(a.astype('uint8'))
            put(v, rg, x - 62, y - 62); text(v, str(i + 1), x, y, 44, GB if done or nx else (255, 176, 160) if b else (172, 174, 200), 'mm')
            if done or i > cl: put(v, fit(op('UI/Relic/ctl_check.png' if done else 'UI/Relic/sym_lock.png'), h=42), x + 26, y + 18)
            if b: text(v, 'Boss beaten' if done else 'Boss', 166, y0 + 64, 26, (255, 196, 176), 'lm')
            if s.day: put(v, fit(Image.open(R + 'Art/Icons/el_%s.png' % s.fl[i]['element']).convert('RGBA'), w=48), x - 66, y - 66)
            if i == sel: dd = Image.new('RGBA', (VW - 48, h - 36), (255, 214, 115, 10)); ImageDraw.Draw(dd).rectangle((0, 0, VW - 49, h - 37), outline=GOLD + (255,), width=4); put(v, dd, 24, y0 + 36)
        hx, hy = hero or s.stand(min(cl, s.n - 1)); hy -= oy; soft(v, hx - 149, hy - 218, 300, 260, (255, 189, 92), .6); soft(v, hx - 57, hy - 12, 114, 25, (0, 0, 0), .5); put(v, figure(TEAM[0], 178, flip, None, 1), hx - 89, hy - 178 * .955)
        put(im, v, VX, 0); g = np.zeros((186, 1920, 4), 'uint8'); g[..., :3] = (8, 6, 13); g[..., 3] = np.concatenate([np.full(126, 245), np.linspace(245, 0, 60)])[:, None]; put(im, Image.fromarray(g), 0, 0)
        put(im, nine(op('Rail/rail_tab.png'), 232, 104, 64, .62), 30, 22); text(im, '‹ Towers', 146, 73, 30, (255, 232, 180), 'mm'); text(im, s.t['name'], 288, 52, 54, GOLD, 'lm')
        text(im, ('A team for every element' if s.day else '3-star and 4-star heroes only') + '   ·   %d of %d floors cleared' % (cl, s.n), 290, 104, 26, PAR, 'lm', 'AlegreyaSans-Regular', 2)
        d = ImageDraw.Draw(im); T, B = 176, 1040; yb = lambda i: B - (B - T) * (i + .5) / s.n; d.rectangle((43, T, 49, B), fill=(20, 14, 12)); cl and d.rectangle((44, yb(min(cl, s.n - 1)), 48, B), fill=GOLD)
        many = s.n > 30
        for i in range(s.n):
            if many and not s.boss(i) and i != cl: continue
            r = (9 if many else 13) if s.boss(i) else 10 if i == cl else 6.5; c = GOLD if i < cl else GB if i == cl else (226, 70, 52) if s.boss(i) else (122, 118, 136); y = yb(i); d.ellipse((46 - r - 3, y - r - 3, 46 + r + 3, y + r + 3), fill=(18, 11, 10)); d.ellipse((46 - r, y - r, 46 + r, y + r), fill=c)
            if s.boss(i) and (not many or i % 10 == 9): text(im, str(i + 1), 62, y, 22 if many else 20, GL, 'lm', 'Cinzel-Bold', 2)
        im.alpha_composite(s.panel(sel, cl, s.drop), (1040 - 20, 30 - 20)); return im
    @functools.lru_cache(8)
    def panel(s, i, cl, drop=0):
        b = Image.new('RGBA', (870 + 20, 1050 + 20)); o = 20; f = s.fl[i]; done = i < cl; sh = Image.new('RGBA', b.size); ImageDraw.Draw(sh).rounded_rectangle((o, o, o + 850, o + 1020), 24, fill=(18, 13, 9, 245)); b.alpha_composite(sh); ImageDraw.Draw(b).rounded_rectangle((o + 3, o + 3, o + 847, o + 1017), 22, outline=(190, 140, 66, 255), width=4); X = 46; Wd = 758
        t_ = lambda q, x, y, sz, c, a, w, ti=False: fitline(b, q, x + o, y + o, sz, c, a, 'Cinzel-Black' if ti else 'AlegreyaSans-Regular', w); rule = lambda y: ImageDraw.Draw(b).rectangle((X + o, y + o, X + Wd + o, y + o + 1), fill=(190, 145, 75, 200)); head = lambda q, y: text(b, q, X + o, y + 18 + o, 27, GL, 'lm', 'Cinzel-Bold', 2)
        t_('Floor %d' % (i + 1) + ('  ·  Boss' if s.boss(i) else ''), X, 59, 54, (255, 170, 130) if s.boss(i) else GOLD, 'lm', 520, 1); t_('Cleared' if done else 'No stamina needed', X + Wd, 61, 27, (176, 226, 158), 'rm', 260); ti = f.get('title'); ti and t_(ti, X, 117, 38, GL, 'lm', Wd, 1)
        w = f['waves']; tb = EN[w[0]['enemies'][0]].get('threadbound'); t_('Enemy level %d   ·   ' % f['level'] + (f['element'].capitalize() + ' heroes only' if tb and s.day else '%d Threadbound' % len(w[0]['enemies']) if tb else '%d wave%s' % (len(w), 's' * (len(w) > 1))) + ('   ·   %s heroes only' % f['element'].capitalize() if s.day and not tb else ''), X, 160 if ti else 116, 27, PAR, 'lm', Wd - 290); rule(190)
        put(b, nine(op('Rail/rail_tab_on.png' if drop else 'Rail/rail_tab.png'), 270, 84, 64, .55), X + Wd - 270 + o, 96 + o); text(b, 'Close' if drop else 'Stats and boosts' if tb else 'Stats', X + Wd - 135 + o, 138 + o, 23, (255, 232, 180), 'mm')
        if drop: s.boosts(b, i, drop, o); return s.bottom(b, i, cl, o, t_)
        foes = []; [foes.append(e) for q in w for e in q['enemies'] if e not in foes]; foes.sort(key=lambda e: not EN[e]['boss']); foes = foes[:6]; n = len(foes); st = Wd / max(n, 5); z = min(118, st - 18); head('Waiting for you', 202)
        for k, e in enumerate(foes):
            x = X + Wd / 2 + (k - (n - 1) / 2) * st; E_ = EN[e]; face(b, e, x - z / 2 + o, 246 + o, z, (214, 64, 54) if E_['boss'] else (153, 107, 242) if E_.get('threadbound') else (170, 120, 50)); put(b, fit(Image.open(R + 'Art/Icons/el_%s.png' % E_['element']).convert('RGBA'), w=36), x + z / 2 - 32 + o, 242 + o); t_(short(CH[E_['hero']]['name']) if E_.get('threadbound') else E_['name'], x, 246 + z + 21, 23, PAR, 'mm', st - 6)
        rule(414); head('Prizes taken' if done else 'First clear', 424); rw = f['rewards']; m = len(rw); rs = Wd / max(m, 4)
        for k, r in enumerate(rw):
            x = X + Wd / 2 + (k - (m - 1) / 2) * rs; soft(b, x - 74 + o, 452 + o, 148, 120, (255, 190, 92), .1 if done else .3); p = R + 'Art/Items/%s.png' % IC.get(r['kind'], ''); q = fit(Image.open(p).convert('RGBA'), h=84) if os.path.exists(p) else MISS.add(r['kind'])
            if q and done: a = np.asarray(q, float).copy(); a[..., :3] *= .5; q = Image.fromarray(a.astype('uint8'))
            q and put(b, q, x - q.width / 2 + o, 466 + o); a = r['amount']; q = '%d%s%s' % (a, WORD.get(r['kind'], ' ' + r['kind']), 's' if a > 1 and ('Totem' in r['kind'] or 'Ticket' in r['kind']) else ''); two = F(21, 'AlegreyaSans-Regular').getlength(q) > rs - 6; cut = q.rfind(' '); [t_(l, x, 578 + dy, 21, MUTE if done else PAR, 'mm', rs - 6) for l, dy in ([(q[:cut], -12), (q[cut + 1:], 12)] if two else [(q, 0)])]
        rule(608); head('Your team', 618); x0 = X + (Wd - 650) / 2
        for k, id in enumerate(TEAM):
            x = int(x0 + k * 132) + o; y = 662 + o; c = CH[id]; bad = s.day and c['element'] != f['element']; q = Image.open(R + 'Art/Portraits/%s.png' % id).convert('RGBA'); q = fit(q, h=172); q = q.crop(((q.width - 116) // 2, 0, (q.width + 116) // 2, 172)); put(b, q, x + 3, y + 3); dd = ImageDraw.Draw(b); dd.rectangle((x, y, x + 121, y + 177), outline=(200, 60, 60) if bad else (232, 176, 80) if c['rarity'] > 3 else (120, 150, 200), width=5); dd.rectangle((x + 11, y + 115, x + 110, y + 166), fill=(12, 8, 5, 235)); text(b, short(c['name']), x + 61, y + 130, 20, PAR, 'mm', 'AlegreyaSans-Bold', 1); text(b, 'Lv 30', x + 61, y + 152, 20, (255, 217, 112), 'mm', 'AlegreyaSans-Bold', 1); put(b, fit(Image.open(R + 'Art/Icons/el_%s.png' % c['element']).convert('RGBA'), w=30), x + 9, y + 9)
            if bad: l = Image.new('RGBA', (100, 76), (8, 5, 5, 128)); b.alpha_composite(l, (x + 11, y + 11)); dd = ImageDraw.Draw(b); dd.rectangle((x + 11, y + 88, x + 110, y + 118), fill=(178, 38, 44)); text(b, 'Not allowed', x + 61, y + 102, 18, (255, 255, 255), 'mm', 'AlegreyaSans-Bold', 1)
        no = s.day and any(CH[q]['element'] != f['element'] for q in TEAM); msg = 'Clear floor %d first.' % i if i > cl else 'Only %s heroes may fight on this floor.' % f['element'].capitalize() if no else 'You have been here: no prizes the second time.' if done else 'Your team is ready.'; t_(msg, X + Wd / 2, 871, 25, MUTE if i > cl else (255, 154, 138) if no else (176, 226, 158), 'mm', Wd)
        return s.bottom(b, i, cl, o, t_)
    def bottom(s, b, i, cl, o, t_):
        X = 46; Wd = 758; f = s.fl[i]; done = i < cl; no = s.day and any(CH[q]['element'] != f['element'] for q in TEAM)
        for q, x, w_ in (('Auto', X, 130), ('Edit team', X + 142, 176)): put(b, nine(op('Rail/rail_tab.png'), w_, 96, 64, .62), x + o, 898 + o); text(b, q, x + w_ / 2 + o, 945 + o, 28, (255, 232, 180), 'mm')
        g = nine(op('Rail/rail_tab_summon_on.png'), Wd - 332, 108, 64, .66)
        if no or i > cl: a = np.asarray(g, float).copy(); a[..., :3] *= .45; g = Image.fromarray(a.astype('uint8'))
        put(b, g, X + 332 + o, 892 + o); q = 'Fight it again' if done else 'Climb to floor %d' % (i + 1) if i == cl else 'Fight floor %d' % (i + 1); text(b, q, X + 332 + (Wd - 332) / 2 + o, 945 + o, 36, (255, 240, 200), 'mm'); return b
def boosts(s, b, i, scroll, o):
    """The drop-down, from the numbers of Tools/art/tower/stats.json (the game's own battle code)."""
    X = 46; Wd = 758; f = s.fl[i]; st = json.load(open('/tmp/stats.json'))[s.t['id']][str(i + 1)]; bk = json.load(open('/tmp/book.json')); l = Image.new('RGBA', (Wd, 3000)); A = f['formation'] == 'ArrowLine'; m = f['moves']; fo = 'AlegreyaSans-Regular'; y = 4
    def wrap(q, x, y, sz, c, w, mx):
        for z in range(sz, 17, -1):
            rows = [[]]
            for a in q.split(' '):
                if F(z, fo).getlength(' '.join(rows[-1] + [a]).replace('*', '')) > w: rows.append([])
                rows[-1].append(a)
            if len(rows) <= mx: break
        bold = False; 
        for k, rw in enumerate(rows):
            xx = x
            for a in rw:
                if a.startswith('*'): bold = True
                t = a.strip('*'); ft = 'AlegreyaSans-Bold' if bold else fo; text(l, t, xx, y + k * 30, z, (201, 164, 255) if bold else c, 'la', ft, 2); xx += F(z, ft).getlength(t + ' ')
                if a.endswith('*'): bold = False
    text(l, 'Arrow Line' if A else 'Shield Wall', 0, y + 21, 30, GL, 'lm'); fitline(l, 'Two in front. The back row: +6% attack, +8% healing' if A else 'Three in front. The front row takes 8% less damage', 250, y + 21, 24, PAR, 'lm', fo, Wd - 250); y += 46
    text(l, 'Moves level %d' % m, 0, y + 21, 30, GL, 'lm'); fitline(l, 'The basic level, no bonus yet' if m < 2 else 'Attacks +%d%%, Skills +%d%%, Ultimates +%d%%' % ((m - 1) * 5, (m - 1) * 6, (m - 1) * 8), 250, y + 21, 24, PAR, 'lm', fo, Wd - 250); y += 54
    for q, (eid, cls, back, hp, atk, df, sp) in zip(f['waves'][0]['enemies'], st):
        e = EN[eid]; h = e['hero']; ImageDraw.Draw(l).rectangle((0, y, Wd, y + 1), fill=(190, 145, 75, 90)); y += 10; face(l, eid, 0, y, 92, (214, 64, 54) if e['boss'] else (153, 107, 242)); put(l, fit(Image.open(R + 'Art/Icons/el_%s.png' % e['element']).convert('RGBA'), w=32), 66, y - 4)
        text(l, short(CH[h]['name']) + ('  ·  Boss' if e['boss'] else ''), 112, y + 19, 30, (255, 170, 130) if e['boss'] else GOLD, 'lm'); text(l, cls + '  ·  ' + ('Back row' if back else 'Front row'), Wd - 8, y + 19, 24, MUTE, 'rm', fo, 2)
        for k, (nm, vl) in enumerate((('Health', hp), ('Attack', atk), ('Defense', df), ('Speed', sp))): text(l, nm, 112 + k * 161, y + 62, 25, PAR, 'lm', fo, 2); text(l, '{:,}'.format(round(vl)), 112 + k * 161 + F(25, fo).getlength(nm + '  '), y + 62, 25, (255, 230, 170), 'lm', 'AlegreyaSans-Bold', 2)
        y += 96; n = max(f['boosts'], f['leaderBoosts'] if e['boss'] else 0)
        if not n: text(l, 'No Ascension boosts on this floor.', 112, y, 24, MUTE, 'la', fo, 2); y += 35
        for k in range(n): wrap('*' + ('Skill' if k == 0 else bk[h][0] if k == 1 else 'Ultimate') + ':* ' + bk[h][k + 1], 112, y, 24, PAR, 640, 2); y += 66 if len(bk[h][k + 1]) + (len(bk[h][0]) if k == 1 else 8) > 64 else 35
        y += 8
    put(b, l.crop((0, scroll - 1, Wd, scroll - 1 + 680)), X + o, 200 + o)
Page.boosts = boosts
EC = {'ember': (255, 110, 60), 'tide': (70, 160, 255), 'verdant': (110, 220, 90), 'solar': (255, 220, 110), 'arcane': (170, 90, 240)}; MISS = set()
@functools.lru_cache(None)
def bg_(day):
    b = op('Art/Backgrounds/%s.png' % ('bg_sky' if day else 'bg_night')); k = max(W / b.width, H / b.height); b = b.resize((int(b.width * k * 1.12 + 1), int(b.height * k * 1.12 + 1)), Image.LANCZOS); x, y = (b.width - W) // 2, (b.height - H) // 2; b = b.crop((x, y, x + W, y + H)).copy()
    if not day: a = np.asarray(b, float).copy(); a[..., :3] *= (.8, .8, .92); b = Image.fromarray(a.astype('uint8'))
    return b
ease = lambda x: (lambda x: x * x * (3 - 2 * x))(min(max(x, 0), 1))
OUT = '/mnt/user-data/outputs/'
if __name__ == '__main__':
    if sys.argv[1] == 'stills':
        for n, tid, cl, sel, dr in (('Prism', 'prism', 7, 7, 0), ('Prism_Boosts', 'prism', 34, 34, 1)): P = Page(tid, cl); P.drop = dr; P.draw(sel).convert('RGB').save(OUT + 'Tower_Page_%s.jpg' % n, quality=92)
    else:
        P = Page('starlit', 7); fps = 30; tmp = '/tmp/pf'; os.makedirs(tmp, exist_ok=True); [os.remove(f) for f in glob.glob(tmp + '/*')]; fr = 1; a_ = 6; off = P.off(6); k = 0
        for q in range(int(fps * 8.2)):
            c = q / fps - .8; p0 = P.stand(6); p3 = P.stand(7); sd = P.side(6); h = P.h(6); t1, t2, t3 = 1.35, 2.3, 2.75; p1 = (MID + sd * 110, p0[1]); p2 = (MID + sd * 348, p0[1] - h + 4); L = lambda a, b, x: (a[0] + (b[0] - a[0]) * x, a[1] + (b[1] - a[1]) * x)
            p = p0 if c < 1 else L(p0, p1, ease((c - 1) / .35)) if c < t1 else L(p1, p2, (c - t1) / .95) if c < t2 else L(p2, p3, ease((c - t2) / .45)); w = 1 < c < t3
            if w: p = (p[0], p[1] - abs(math.sin(c * 15)) * 12)
            goal = P.off(7) if c < 4.2 else P.off(9) if c < 5.8 else P.off(7)
            if c > 1: off += (goal - off) * (1 - math.exp(-7 / fps))
            sel = 7 if c < 4.2 or c > 5.8 else 9
            P.draw(sel, off, 7, {6: ease((c - .35) / .5)}, p, w and (c >= t2 if sd > 0 else c < t2), q / fps).convert('RGB').resize((1280, 720), Image.LANCZOS).save(tmp + '/%04d.jpg' % q, quality=93)
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', str(fps), '-i', tmp + '/%04d.jpg', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '19', OUT + 'Tower_Page_Film.mp4'])
    print('missing', MISS)
