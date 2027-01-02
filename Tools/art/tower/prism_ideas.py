"""Three ideas for Prism Spire's box that don't show the tower (Kyle, 2 Jan 2027: "still too similar to starlight ascent")."""
exec(open('/home/claude/aetherweave-legends-awaken/Tools/art/tower/cards.py').read().split("ART = {")[0])
EL = ['ember', 'tide', 'verdant', 'solar', 'arcane']; WHO = {'ember': 'durgan', 'tide': 'ari', 'verdant': 'lin', 'solar': 'tezca', 'arcane': 'vesper'}
DK = {'ember': (92, 18, 8), 'tide': (8, 36, 92), 'verdant': (12, 62, 24), 'solar': (110, 66, 8), 'arcane': (48, 16, 86)}
def bands():
    """A: five slanted bands of colour, a hero in each."""
    b = Image.new('RGBA', (CW, CH_), (10, 8, 12, 255)); tex = tone(tile(op(T_ + 'stone_block_wall.png'), CW, CH_, 420), (1, 1, 1)); HH = 172; sl = 120
    for i, (e, hx, hh, dy) in enumerate((('ember', 470, 560, -62), ('tide', 200, 560, 20), ('solar', 500, 560, 4), ('verdant', 210, 560, 34), ('arcane', 500, 600, 20))):
        y0 = -60 + i * HH; l = Image.new('RGBA', (CW, CH_)); g = np.zeros((CH_, CW, 4), 'uint8'); k = np.linspace(0, 1, CW)[None, :, None]; c = np.array(DK[e]) * (1 - k) + np.array(EC[e]) * .82 * k; c = c if hx > 360 else c[:, ::-1]
        a = np.asarray(tex, float)[..., :3].mean(2, keepdims=True) / 120; g[..., :3] = np.clip(c * (.72 + .28 * a), 0, 255); g[..., 3] = 255; l = Image.fromarray(g); soft(l, hx - 300, y0 - 120, 600, 460, EC[e], .9)
        p = rim(body(WHO[e], hh), (255, 244, 220), a=.55); put(l, p, hx - p.width / 2, y0 + 34 + dy); m = Image.new('L', (CW * 2, CH_ * 2)); ImageDraw.Draw(m).polygon([(0, (y0 + sl) * 2), (CW * 2, y0 * 2), (CW * 2, (y0 + HH + (400 if i == 4 else 0)) * 2), (0, (y0 + HH + sl + (400 if i == 4 else 0)) * 2)], fill=255); b.paste(l, (0, 0), m.resize((CW, CH_), Image.LANCZOS))
    for i in range(1, 5):
        y = -60 + i * HH; o = Image.new('RGBA', (CW * 2, CH_ * 2)); d = ImageDraw.Draw(o); d.line([(0, (y + sl) * 2), (CW * 2, y * 2)], fill=(40, 22, 10, 255), width=22); d.line([(0, (y + sl) * 2), (CW * 2, y * 2)], fill=(232, 176, 80, 255), width=12); d.line([(0, (y + sl) * 2 - 3), (CW * 2, y * 2 - 3)], fill=(255, 232, 160, 255), width=4); b.alpha_composite(o.resize((CW, CH_), Image.LANCZOS))
    return b
def crystal():
    """B: one clear crystal, white light in, five colours out."""
    b = tone(cover(B('sun_chamber_night.jpg'), CW, CH_, .5, .2, 1.0), (.42, .40, .52)); x, y = 360, 300; beam(b, x, y, -128, 700, 60, (255, 255, 250), .9)
    for i, e in enumerate(('arcane', 'tide', 'verdant', 'solar', 'ember')): beam(b, x, y, 146 - 28 * i, 1100, 128, EC[e], .85)
    soft(b, x - 330, y - 330, 660, 660, (255, 250, 235), .8); q = Image.open(R + 'Art/Relics/relic_3.png').convert('RGBA'); q = fit(q.crop(q.getbbox()), h=470).filter(ImageFilter.UnsharpMask(2, 70, 2)); a = np.asarray(q, float).copy(); hs = (a[..., 1] + a[..., 2]) / 2 - a[..., 0]; L = a[..., :3].max(2); gem = np.clip(hs / 60, 0, 1)[..., None]
    a[..., :3] = a[..., :3] * (1 - gem) + np.clip(np.dstack([L * 1.08 + 20, L * 1.1 + 20, L * 1.16 + 26]), 0, 255) * gem; q = Image.fromarray(a.astype('uint8')); put(b, rim(q, (255, 255, 255), a=1.), x - q.width / 2 - 30, y - 235 - 30)
    for i, e in enumerate(('arcane', 'tide', 'verdant', 'solar', 'ember')): cx = 84 + i * 138; cy = [610, 690, 722, 690, 610][i]; soft(b, cx - 110, cy - 110, 220, 220, EC[e], .9); ic = fit(Image.open(R + 'Art/Icons/el_%s.png' % e).convert('RGBA'), w=126); put(b, ic, cx - 63, cy - 63)
    return b
def summit():
    """C: the view from the top in the morning, five banners in the wind."""
    b = cover(B('steps.png'), CW, CH_, .5, 0, 1.0); soft(b, -100, -200, 920, 760, (255, 226, 150), .4)
    for i, e in enumerate(('ember', 'tide', 'solar', 'verdant', 'arcane')):
        x = [70, 205, 360, 515, 650][i]; y = [150, 90, 40, 90, 150][i]; w, h = 112, [400, 420, 440, 420, 400][i]; f = Image.new('RGBA', (w, h)); cl = np.asarray(tile(op(T_ + 'banner_fabric_red.png'), w, h, 220), float); L = cl[..., :3].mean(2, keepdims=True) / max(1, cl[..., :3].mean()); yy, xx = np.mgrid[0:h, 0:w]; fold = .84 + .22 * np.sin(xx / 15. + yy / 90.)
        g = np.zeros((h, w, 4), 'uint8'); g[..., :3] = np.clip((np.array(DK[e]) * .35 + np.array(EC[e]) * .66) * np.clip(L, .6, 1.4) * fold[..., None], 0, 255); g[..., 3] = 255; f = Image.fromarray(g); m = Image.new('L', (w, h), 255); ImageDraw.Draw(m).polygon([(0, h), (w / 2, h - 54), (w, h)], fill=0); f.putalpha(m); d = ImageDraw.Draw(f); d.line([(3, 0), (3, h)], fill=(232, 176, 80, 255), width=5); d.line([(w - 4, 0), (w - 4, h)], fill=(232, 176, 80, 255), width=5); ic = fit(Image.open(R + 'Art/Icons/el_%s.png' % e).convert('RGBA'), w=86); f.alpha_composite(ic, (13, 130))
        sh = Image.new('RGBA', f.size); sh.putalpha(f.getchannel('A').point(lambda v: v // 2)); put(b, sh.filter(ImageFilter.GaussianBlur(6)), x - w / 2 + 10, y + 14); put(b, strip(w + 30, 22), x - w / 2 - 15, y - 14); put(b, f, x - w / 2, y)
    t = rim(body('tezca', 720), (255, 224, 140), a=1.); put(b, t, 360 - t.width / 2, 330); return b
def mix(place='steps.png', lit=True):
    """D: B and C together, no characters (Kyle, 2 Jan): the crystal on an altar at the summit, its five colours falling on five banners."""
    who = globals()['body']; globals()['body'] = lambda *a, **k: Image.new('RGBA', (4, 4)); b = summit() if lit else None; globals()['body'] = who
    x, y = 360, 560; y0 = 800; st = op(T_ + 'temple_stone_dark.png')
    for k, (w, h) in enumerate(((330, 64), (470, 74), (640, 96), (860, 320))):   # the altar's steps
        a = np.asarray(tile(st, w, h, 300), float).copy(); yy = np.arange(h)[:, None, None]; a[..., :3] = np.clip(a[..., :3] * np.array([2.5, 2.1, 1.7]) * (1.12 - .5 * yy / h) * (1 - .30 * np.abs(np.linspace(-1, 1, w))[None, :, None] ** 2), 0, 255); q = Image.fromarray(a.astype('uint8')); q.alpha_composite(strip(w, 20), (0, 0)); put(b, q, x - w / 2, y0); y0 += h
    for i, e in enumerate(EL_C):   # each colour to its own banner's medallion
        mx, my = [70, 205, 360, 515, 650][i], [150, 90, 40, 90, 150][i] + 173; dx, dy = mx - x, my - (y - 60); beam(b, x, y - 60, math.degrees(math.atan2(dy, dx)), math.hypot(dx, dy), 30, tuple(int(c + (255 - c) * .25) for c in EC[e]), .9); soft(b, mx - 95, my - 95, 190, 190, EC[e], 1.); ic = fit(Image.open(R + 'Art/Icons/el_%s.png' % e).convert('RGBA'), w=100); put(b, ic, mx - 50, my - 50)
    soft(b, x - 260, y - 300, 520, 520, (255, 250, 232), .95); b.alpha_composite(Image.new('RGBA', b.size)); put(b, gem(500), x - 500 * .36 - 30 + 20, 800 - 500 - 6); return b
EL_C = ('ember', 'tide', 'solar', 'verdant', 'arcane')
def gem(h):
    q = Image.open(R + 'Art/Relics/relic_3.png').convert('RGBA'); q = fit(q.crop(q.getbbox()), h=h).filter(ImageFilter.UnsharpMask(2, 70, 2)); a = np.asarray(q, float).copy(); hs = (a[..., 1] + a[..., 2]) / 2 - a[..., 0]; L = a[..., :3].max(2); g = np.clip(hs / 60, 0, 1)[..., None]; n, w = L.shape
    hue = np.array([EC[e] for e in EL_C], float); t = np.linspace(0, 4, w); col = np.stack([np.interp(t, range(5), hue[:, c]) for c in range(3)], 1)[None]; white = np.dstack([L * 1.08 + 20, L * 1.1 + 20, L * 1.16 + 26]); a[..., :3] = a[..., :3] * (1 - g) + np.clip(white * (.66 + .34 * col / 200), 0, 255) * g; return rim(Image.fromarray(a.astype('uint8')), (255, 255, 255), a=1.)
T_ = 'Textures/Lodge3D/tex_'
def strip(w, h): s = fit(op('BattleHud/banner_gold.png'), h=h); o = Image.new('RGBA', (w, h)); [o.paste(s, (x, 0)) for x in range(0, w, s.width)]; return o
def tile(t, w, h, s): q = t.resize((s, s), Image.LANCZOS); o = Image.new('RGBA', (w, h)); [o.paste(q, (x, y)) for x in range(0, w, s) for y in range(0, h, s)]; return o
if 'bake' in __import__('os').environ:   # the pictures the game uses: C for Prism (Kyle, 2 Jan)
    for n, f in (('starlit', starlit), ('prism', mix), ('roots', roots)): f().convert('RGB').resize((600, 1025), Image.LANCZOS).save(RS + 'BattleHud/towercard_%s.jpg' % n, quality=93)
    sys.exit()
im = Image.new('RGBA', (1920, 1000), (30, 24, 21, 255)); cw, ch = 450, 760
for k, (nm, a) in enumerate((('Starlit', starlit()), ('B  ·  The crystal', crystal()), ('C  ·  The summit', summit()), ('D  ·  B and C mixed', mix()))):
    x = 24 + k * (cw + 24); y = 96; text(im, nm, x + cw / 2, 50, 34, GOLD if k == 3 else MUTE, 'mm'); q = cover(a, cw, ch, .5, 0); g = np.zeros((ch, cw, 4), 'uint8'); g[..., :3] = (9, 7, 6); g[..., 3] = (np.clip((np.arange(ch) - (ch - 320)) / 190, 0, 1) ** 1.1 * 243)[:, None]; q.alpha_composite(Image.fromarray(g)); im.alpha_composite(q, (x, y)); text(im, 'Starlit Ascent' if k == 0 else 'Prism Spire', x + 28, y + ch - 170, 36, MUTE if k == 0 else GOLD, 'lm')
    if k: [(put(im, fit(Image.open(R + 'Art/Icons/el_%s.png' % e).convert('RGBA'), w=40), x + 44 + i * 80, y + ch - 140), text(im, '%d / 10' % [7, 7, 6, 6, 6][i], x + 64 + i * 80, y + ch - 82, 20, PAR, 'mm', 'AlegreyaSans-Bold', 2)) for i, e in enumerate(EL)]
    ImageDraw.Draw(im).rectangle((x, y, x + cw - 1, y + ch - 1), outline=(196, 142, 62), width=6)
text(im, 'The words at the foot stay as in the last picture', 960, 930, 26, PAR, 'mm', 'AlegreyaSans-Regular'); im.convert('RGB').save(OUT + 'Prism_Box_Mix.jpg', quality=92)
