"""The Threadbound's edge: now, and brighter (Kyle, 2 Jan 2027: his dark heroes looked like the shadows). The same sums as ChibiSprite.shader's _Bound."""
import sys; sys.argv = ['x', 'none']
exec(open('/home/claude/aetherweave-legends-awaken/Tools/art/tower/cards.py').read().split("def starlit():")[0])
SET = {'Now': (.0045, 1.5, None, .55, (.045, .03, .10), (.48, .35, .84), .011, .024), 'A': (.0085, 2.2, (.90, .74, 1.), 1.15, (.045, .03, .10), (.48, .35, .84), .013, .032), 'B': (.0085, 2.2, (.90, .74, 1.), 1.15, (.17, .09, .36), (.62, .46, .86), .013, .032)}
def look(id, side, k):
    r, g, E, h, base, span, h1, h2 = SET[k]; p = Image.open(RS + 'BattleSprites/%s_chibi/idle.png' % id).convert('RGBA'); a = np.asarray(p, float) / 255; al = a[..., 3]; rgb = a[..., :3]; n = al.shape[0]; L = (rgb @ np.array([.3, .59, .11]))[..., None]; V = np.array([.62, .36, 1.])
    N = lambda r: np.mean([np.roll(al, (int(round(math.sin(t) * r * n)), int(round(math.cos(t) * r * n))), (0, 1)) for t in np.arange(8) * math.pi / 4], 0)
    ln = (np.clip((1 - N(r)) * g, 0, 1) * np.clip((al - .5) * 2, 0, 1))[..., None]; o = np.array(base) + np.clip((L - .06) * 1.25, 0, 1) ** 1.25 * np.array(span); o = o * .86 + rgb * .14; o = o + V * ln * .72 if E is None else o * (1 - ln * .9) + np.array(E) * ln * .95
    out = V * (1 - al[..., None]) + o * al[..., None]; ab = np.clip(al + (N(h1) * .5 + N(h2) * .35) * h * (1 - al), 0, 1); return Image.fromarray(np.uint8(np.clip(np.dstack([out, ab]), 0, 1) * 255)).transpose(Image.FLIP_LEFT_RIGHT).resize((side, side), Image.LANCZOS)
im = Image.new('RGBA', (1920, 1180), (20, 16, 14, 255)); HS = ['vesper', 'noct', 'kemmet']; cw = 460
for c, k in enumerate(('yours', 'Now', 'A', 'B')):
    x0 = 20 + c * 474
    for r, bg in enumerate(('snow_pass.jpg', 'snow_pass_night.jpg')):
        b = cover(B(bg), cw, 540, .36, 1., 1.7).filter(ImageFilter.GaussianBlur(3)); im.paste(b, (x0, 90 + r * 548))
        for j, h in enumerate(HS):
            x = x0 + [120, 330, 215][j]; y = 90 + r * 548 + [20, 20, 235][j]; soft(im, x - 110, y + 240, 220, 46, (0, 0, 0), .8); q = Image.open(RS + 'BattleSprites/%s_chibi/idle.png' % h).convert('RGBA').resize((280, 280), Image.LANCZOS) if k == 'yours' else look(h, 280, k); put(im, q, x - 140, y)
    text(im, {'yours': 'Your heroes', 'Now': 'Shadows now', 'A': 'A  ·  Bright edge', 'B': 'B  ·  Edge and glow'}[k], x0 + cw / 2, 46, 38, GOLD if k in 'AB' else MUTE, 'mm')
im.convert('RGB').save(OUT + 'Shadow_Edge.jpg', quality=93)
