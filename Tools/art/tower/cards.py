"""New pictures for the three boxes of the tower menu (Kyle, 2 Jan 2027), and a drawing of the menu with them: cards.py
Each picture is 720 x 1230, from the game's own art: a hero against his own shadow; one hero of each element; the gate under the roots."""
import sys; sys.argv = ['x', 'none']
exec(open('/home/claude/aetherweave-legends-awaken/Tools/art/tower/page.py').read().split("if __name__ == '__main__':")[0].replace('__file__', "'/home/claude/aetherweave-legends-awaken/Tools/art/tower/page.py'"))
CW, CH_ = 720, 1230
B = lambda n: Image.open(R + 'Art/Backgrounds/bg_%s' % n).convert('RGBA')
def cover(im, w, h, cx=.5, cy=.5, z=1.):
    k = max(w / im.width, h / im.height) * z; im = im.resize((int(im.width * k) + 1, int(im.height * k) + 1), Image.LANCZOS); x = int((im.width - w) * cx); y = int((im.height - h) * cy); return im.crop((x, y, x + w, y + h))
def tone(im, mul, add=(0, 0, 0)): a = np.asarray(im, float).copy(); a[..., :3] = np.clip(a[..., :3] * np.array(mul) + np.array(add), 0, 255); return Image.fromarray(a.astype('uint8'))
def body(id, h, flip=False):
    p = Image.open(R + 'Art/FullBody/%s.png' % id).convert('RGBA'); p = p.crop(p.getchannel('A').point(lambda v: 255 * (v > 20)).getbbox()); p = fit(p, h=h); return p.transpose(Image.FLIP_LEFT_RIGHT) if flip else p
def rim(p, col, r=3, a=.9):
    """A thin line of light round him, so he stands off the picture."""
    al = p.getchannel('A'); g = Image.new('L', (p.width + 60, p.height + 60)); g.paste(al, (30, 30)); o = Image.new('RGBA', g.size, col + (0,)); o.putalpha(Image.fromarray(np.uint8(np.clip(np.asarray(g.filter(ImageFilter.GaussianBlur(14)), float) * a, 0, 255)))); o.alpha_composite(p, (30, 30)); return o
def shade(p):
    """The Threadbound look of ChibiSprite.shader's _Bound, for a full body."""
    a = np.asarray(p, float) / 255; al = a[..., 3]; rgb = a[..., :3]; L = (rgb @ np.array([.3, .59, .11]))[..., None]; V = np.array([.62, .36, 1.]); er = np.asarray(p.getchannel('A').filter(ImageFilter.GaussianBlur(4)), float) / 255
    o = np.array([.045, .03, .10]) + np.clip((L - .06) * 1.25, 0, 1) ** 1.25 * np.array([.42, .30, .78]); o = o * .9 + rgb * .1 + V * (np.clip((1 - er) * 1.7, 0, 1) * np.clip((al - .4) * 2, 0, 1))[..., None] * .8
    return Image.fromarray(np.uint8(np.clip(np.dstack([o, al]), 0, 1) * 255))
def tower(b, day, cx, y1, w0, w1, n, lit):
    """The climb seen from its foot: the same floors, smaller and smaller upward."""
    y = y1
    for i in range(n):
        k = i / (n - 1); w = int(w0 * (1 - k) ** 1.15 + w1 * (1 - (1 - k) ** 1.15)); q = op('BattleHud/tower_%s_%s_%s.png' % ('boss' if i % 5 == 4 else 'floor', 'day' if day else 'night', 'lit' if i < lit else 'dark')); q = q.transpose(Image.FLIP_LEFT_RIGHT) if i % 2 else q; q = fit(q, w=w)
        if not day: q = tone(q, (1.25, 1.25, 1.35))
        y -= q.height; put(b, q, cx - w / 2, y)
    return y
def beam(b, x, y, ang, ln, wd, c, a):
    im = Image.new('L', b.size); d = ImageDraw.Draw(im); t = math.radians(ang); ex, ey = x + math.cos(t) * ln, y + math.sin(t) * ln; nx, ny = -math.sin(t), math.cos(t); d.polygon([(x - nx * 4, y - ny * 4), (x + nx * 4, y + ny * 4), (ex + nx * wd, ey + ny * wd), (ex - nx * wd, ey - ny * wd)], fill=int(255 * a)); o = Image.new('RGBA', b.size, c + (0,)); o.putalpha(im.filter(ImageFilter.GaussianBlur(9))); b.alpha_composite(o)
def starlit():
    b = tone(cover(B('night_ridge.jpg'), CW, CH_, .70, 0, 1.0), (.95, .95, 1.15)); rs = np.random.RandomState(4); d = ImageDraw.Draw(b)
    for _ in range(170): x, y, r = rs.randint(0, CW), int(rs.rand() ** 1.6 * 620), rs.rand() * 1.9 + .6; d.ellipse((x - r, y - r, x + r, y + r), fill=(225, 230, 255, 255))
    soft(b, -40, -120, 800, 700, (120, 110, 230), .35); y = tower(b, False, 372, 960, 660, 150, 11, 6); soft(b, 372 - 150, y - 170, 300, 300, (255, 240, 200), .95); soft(b, 372 - 40, y - 60, 80, 80, (255, 255, 255), 1.)
    soft(b, -200, 700, 1100, 520, (40, 34, 90), .75); s = rim(shade(body('tavi', 800, True)), (158, 92, 255), a=1.); put(b, s, 262, 215); h = rim(body('tavi', 720), (255, 190, 90)); put(b, h, -40, 372); return b
def prism():
    b = cover(B('cloud_city.jpg'), CW, CH_, .12, 0, 1.0); b = Image.blend(b, cover(B('sky.png'), CW, CH_, .5, 0, 1.15), .75); y = 64; EL = ['arcane', 'verdant', 'solar', 'tide', 'ember']
    for i, e in enumerate(EL): beam(b, 360, y, [152, 122, 90, 58, 28][i], 1300, [110, 120, 150, 120, 110][i], EC[e], .75)
    y = tower(b, True, 360, 950, 640, 150, 11, 11)
    soft(b, 360 - 170, y - 170, 340, 340, (255, 255, 245), 1.)
    for id, x, h, y1, e in (('vesper', 118, 640, 960, 'arcane'), ('durgan', 560, 660, 975, 'ember'), ('lin', 250, 600, 1040, 'verdant'), ('ari', 545, 600, 1085, 'tide'), ('tezca', 372, 700, 1140, 'solar')): p = rim(body(id, h), EC[e], a=1.); put(b, p, x - p.width / 2, y1 - h)
    return b
def roots():
    b = cover(B('depths.png'), CW, CH_, .985, .78, 1.28); soft(b, 60, 260, 620, 620, (255, 190, 90), .28)
    # a relic in its own light: what the descent pays (Kyle, 2 Jan)
    x, y = 500, 268; soft(b, x - 380, y - 380, 760, 760, (30, 190, 170), .55); rs = np.random.RandomState(2)
    for k in range(14): beam(b, x, y, k * 360 / 14 + rs.randint(-6, 7), 300 + 110 * (k % 2), 26 + 12 * (k % 2), (255, 214, 120), .26)
    soft(b, x - 250, y - 250, 500, 500, (255, 206, 110), .85); q = Image.open(R + 'Art/Relics/relic_0.png').convert('RGBA'); q = fit(q.crop(q.getbbox()), h=340).filter(ImageFilter.UnsharpMask(2, 60, 2)); put(b, rim(q, (255, 226, 140), a=1.), x - q.width / 2 - 30, y - 170 - 30)
    d = ImageDraw.Draw(b)
    for _ in range(46): a, l, r = rs.rand() * 6.28, 170 + rs.rand() * 190, 1.2 + rs.rand() * 2.4; d.ellipse((x + math.cos(a) * l - r, y + math.sin(a) * l - r, x + math.cos(a) * l + r, y + math.sin(a) * l + r), fill=(255, 236, 170, 255))
    soft(b, -150, 800, 1000, 500, (4, 20, 22), .7); h = rim(body('xico', 760), (255, 190, 90)); put(b, h, -60, 330); return b
ART = {'starlit': starlit(), 'prism': prism(), 'roots': roots()}
if __name__ == '__main__':
    im = Image.new('RGBA', (W, H)); w = tile(op('UI/Relic/temple_wall.png') if os.path.exists(RS + 'UI/Relic/temple_wall.png') else op('Textures/Lodge3D/tex_temple_stone_dark.png'), W, H, 700) if 'tile' in globals() else Image.new('RGBA', (W, H), (38, 30, 26, 255)); im.alpha_composite(w)
    for q, x, on in (('Events', 30, 0), ('Towers', 290, 1)): put(im, nine(op('Rail/rail_tab%s.png' % ('_on' if on else '')), 246, 100, 64, .62), x, 22); text(im, q, x + 123, 72, 36, (255, 232, 180), 'mm')
    text(im, 'Drawn for you: the three boxes', 1890, 72, 30, PAR, 'rm', 'AlegreyaSans-Regular')
    cw, ch, gap = 604, 910, 24
    for k, (id, nm, ln, st, sh, bt) in enumerate((('starlit', 'Starlit Ascent', '3-star and 4-star heroes only', 'Floor 34 out of 100', .34, 'Climb'), ('prism', 'Prism Spire', 'A team for every element', None, 0, 'Climb'), ('roots', 'The Serpent Roots', 'A daily descent beneath the World-Tree', "Today's run is ready", 0, 'Enter'))):
        x = 30 + k * (cw + gap); y = 144; a = cover(ART[id], cw, ch, .5, 0); g = np.zeros((ch, cw, 4), 'uint8'); g[..., :3] = (9, 7, 6); t = np.clip((np.arange(ch) - (ch - 520)) / 260, 0, 1); g[..., 3] = (t ** 1.1 * 243)[:, None]; a.alpha_composite(Image.fromarray(g)); im.alpha_composite(a, (x, y))
        text(im, nm, x + 38, y + ch - 318, 46, GOLD, 'lm'); text(im, ln, x + 38, y + ch - 270, 27, PAR, 'lm', 'AlegreyaSans-Regular')
        if id == 'prism':
            for i, (e, n) in enumerate((('ember', 7), ('tide', 7), ('verdant', 6), ('solar', 6), ('arcane', 6))):
                cx = x + 38 + 53 + i * 105.5; put(im, fit(Image.open(R + 'Art/Icons/el_%s.png' % e).convert('RGBA'), w=48), cx - 24, y + ch - 250); d = ImageDraw.Draw(im); d.rounded_rectangle((cx - 45, y + ch - 196, cx + 45, y + ch - 182), 7, fill=(24, 17, 13), outline=(150, 108, 52), width=2); d.rounded_rectangle((cx - 42, y + ch - 193, cx - 42 + 84 * n / 10, y + ch - 185), 4, fill=EC[e]); text(im, '%d out of 10' % n, cx, y + ch - 166, 20, PAR, 'mm', 'AlegreyaSans-Bold', 2)
        else:
            text(im, st, x + 38, y + ch - 226, 27, (255, 246, 228), 'lm', 'AlegreyaSans-Bold'); d = ImageDraw.Draw(im); d.rounded_rectangle((x + 38, y + ch - 198, x + cw - 38, y + ch - 178), 9, fill=(24, 17, 13), outline=(150, 108, 52), width=2); sh and d.rounded_rectangle((x + 42, y + ch - 194, x + 42 + (cw - 84) * sh, y + ch - 182), 6, fill=(176, 130, 255))
        put(im, nine(op('Rail/rail_tab_summon_on.png'), cw - 64, 106, 64, .66), x + 32, y + ch - 142); text(im, bt, x + cw / 2, y + ch - 90, 38, (255, 240, 200), 'mm'); ImageDraw.Draw(im).rectangle((x, y, x + cw - 1, y + ch - 1), outline=(196, 142, 62), width=7); ImageDraw.Draw(im).rectangle((x + 8, y + 8, x + cw - 9, y + ch - 9), outline=(90, 58, 26), width=2)
    im.convert('RGB').save(OUT + 'Tower_Menu.jpg', quality=92)
