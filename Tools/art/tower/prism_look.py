"""Prism Spire, the look of its characters (a picture for Kyle before anything is built): heroes woven out of one colour of light."""
import sys; sys.argv = ['x', 'none']
exec(open('/home/claude/aetherweave-legends-awaken/Tools/art/tower/page.py').read().split("if __name__ == '__main__':")[0].replace('__file__', "'/home/claude/aetherweave-legends-awaken/Tools/art/tower/page.py'"))
DEEP = {'ember': (.34, .05, .02), 'tide': (.02, .12, .36), 'verdant': (.03, .22, .07), 'solar': (.40, .22, .02), 'arcane': (.20, .05, .36)}
LITE = {'ember': (1., .72, .46), 'tide': (.66, .93, 1.), 'verdant': (.84, 1., .62), 'solar': (1., .96, .68), 'arcane': (.93, .76, 1.)}
@functools.lru_cache(None)
def light(id, el, side, dim=1.):
    p = Image.open(RS + 'BattleSprites/%s_chibi/idle.png' % id).convert('RGBA').resize((int(side * 1.5),) * 2, Image.LANCZOS); a = np.asarray(p, float) / 255; al = a[..., 3]; rgb = a[..., :3]; n = al.shape[0]
    L = np.clip((rgb @ np.array([.3, .59, .11])), 0, 1)[..., None]; C = np.array(EC[el]) / 255; D = np.array(DEEP[el]); H = np.array(LITE[el]); m = np.where(L < .5, D + (C - D) * (L * 2), C + (H - C) * (L * 2 - 1))
    N = lambda r: np.mean([np.roll(al, (int(round(math.sin(t) * r * n)), int(round(math.cos(t) * r * n))), (0, 1)) for t in np.arange(8) * math.pi / 4], 0); ln = np.clip((1 - N(.007)) * 1.5, 0, 1) * np.clip((al - .5) * 2, 0, 1)
    o = m * .80 + rgb * .20 + H * ln[..., None] * .55; ha = N(.02) * .5 + N(.045) * .4; out = (C * (1 - al[..., None]) + o * al[..., None]) * dim
    return Image.fromarray(np.uint8(np.clip(np.dstack([out, np.clip(al + ha * .7 * (1 - al), 0, 1)]), 0, 1) * 255)).resize((int(side),) * 2, Image.LANCZOS)
TM = {1: 'bram kael tavi corin', 2: 'hector griff ozric toma', 0: 'pip xico nilo rowan', 3: 'lucien kesh noct renzo', 4: 'garrick finn lumen jasper'}
def folk(s, v, i, y0):
    e = s.fl[i]['element']; foot = y0 + s.h(i) - 3; dim = 1 if i <= s.cl else .72
    if s.boss(i): l = [('xico', MID - 104, 150), ('elden', MID + 104, 150), ('pip', MID - 156, 150), ('reyn', MID + 156, 150), ('hildergrant', MID, 222)]
    else: w = TM[i % 5].split(); l = [(h, MID + s.side(i) * 34 + (k - 1.5) * 52, 142) for k, h in enumerate(w)]
    for h, x, sd in l: soft(v, x - sd * .3, foot - sd * .07, sd * .6, sd * .13, (0, 0, 0), .55); put(v, light(h, e, sd, dim), x - sd / 2, foot - sd * .955)
Page.folk = folk; P = Page('prism', 7); Page.panel = lambda s, i, cl, drop=0: Image.new('RGBA', (8, 8)); im = P.draw(7)
b = Image.new('RGBA', (850, 1020), (18, 13, 9, 245)); im.alpha_composite(b, (1040, 30)); ImageDraw.Draw(im).rectangle((1040, 30, 1889, 1049), outline=(190, 140, 66), width=4)
text(im, 'One hero, five colors', 1465, 82, 44, GOLD, 'mm')
text(im, 'Each floor turns its team into that floor\'s element', 1465, 132, 28, PAR, 'mm', 'AlegreyaSans-Regular')
for k, e in enumerate(('ember', 'tide', 'verdant', 'solar', 'arcane')):
    x = 1190 + (k % 3) * 275 if k < 3 else 1327 + (k - 3) * 275; y = 480 if k < 3 else 860
    q = light('kael', e, 300); put(im, q, x - 150, y - 286); text(im, e.capitalize(), x, y + 28, 30, tuple(int(c * 255) for c in LITE[e]), 'mm')
put(im, figure('kael', 150, False, 'bound', 1), 1092 - 20, 870 - 143); text(im, 'Starlit', 1148, 888, 22, MUTE, 'mm')
im.convert('RGB').save(OUT + 'Prism_Spire_Look.jpg', quality=92)
