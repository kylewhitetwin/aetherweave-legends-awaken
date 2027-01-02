"""The three sets of big-moment sounds in one video, each named on screen, for Kyle to choose from. film_moments.py <dir of the wavs> <out.mp4>"""
import sys, os, subprocess, numpy as np
WD, OUTF = sys.argv[1], sys.argv[2]; sys.argv = ['x', 'none']
exec(open('/home/claude/aetherweave-legends-awaken/Tools/art/tower/cards.py').read().split("def starlit():")[0])
from scipy.io import wavfile
SETS = (('A', 'Conch and war drums'), ('B', 'Clay flutes and slit drums'), ('C', 'Plucked threads and voices')); HE = ['lucien', 'pizo', 'tavi', 'bram', 'noct']
def pose(id, p, h): q = Image.open(RS + 'BattleSprites/%s_chibi/%s.png' % (id, p)).convert('RGBA'); q = q.crop(q.getchannel('A').point(lambda v: 255 * (v > 20)).getbbox()); return fit(q, h=h)
def card(kind, k, nm, star=0):
    b = cover(B({'victory': 'steps.png', 'defeat': 'night_ridge.jpg', 'summon': 'sun_chamber_night.jpg'}[kind]), W, H, .5, .3); b = tone(b, {'victory': (.72, .70, .68), 'defeat': (.34, .36, .46), 'summon': (.40, .40, .48)}[kind])
    if kind == 'victory': [put(b, pose(h, 'victory', 400), 330 + i * 270, 560 - (40 if i == 2 else 0)) for i, h in enumerate(HE)]
    if kind == 'defeat': [put(b, tone(pose(h, 'downed', 190), (.62, .62, .74)), 230 + i * 300, 760 + 20 * (i % 2)) for i, h in enumerate(HE)]
    if kind == 'summon':
        id, c = {3: ('pip', (150, 180, 255)), 4: ('tavi', (226, 226, 240)), 5: ('durgan', (255, 206, 92))}[star]; r = 330 + 60 * star; soft(b, 960 - r, 640 - r, 2 * r, 2 * r, c, .35 + .12 * star); p = cover(Image.open(R + 'Art/Portraits/%s.png' % id).convert('RGBA'), 380, 500, .5, 0); bg = Image.new('RGBA', (380, 500), (26, 20, 30, 255)); bg.alpha_composite(p); put(b, bg, 770, 400); ImageDraw.Draw(b).rectangle((770, 400, 1149, 899), outline=c + (255,), width=10); text(b, '%d-star hero' % star, 960, 955, 48, c, 'mm')
    g = np.zeros((380, W, 4), 'uint8'); g[..., 3] = np.linspace(215, 0, 380)[:, None]; b.alpha_composite(Image.fromarray(g)); text(b, {'victory': 'Victory', 'defeat': 'Defeat', 'summon': 'Summon'}[kind], 960, 78, 60, PAR, 'mm'); text(b, k + '  ·  ' + nm, 960, 176, 74, GOLD, 'mm'); return b.convert('RGB')
seq = [('victory', k, n, 0, '%s_victory' % k) for k, n in SETS] + [('defeat', k, n, 0, '%s_defeat' % k) for k, n in SETS] + [('summon', k, n, s, '%s_reveal%d' % (k, s)) for k, n in SETS for s in (3, 4, 5)]
tmp = '/tmp/fm'; os.makedirs(tmp, exist_ok=True); au = []; lst = []
for i, (kind, k, n, s, w) in enumerate(seq):
    sr, a = wavfile.read('%s/%s.wav' % (WD, w)); lead = .7 if s in (0, 3) else .25; x = np.concatenate([np.zeros((int(sr * lead), 2), 'int16'), a, np.zeros((int(sr * (.5 if s in (0, 5) else .1)), 2), 'int16')]); fr = round(len(x) / sr * 30); x = np.pad(x, ((0, max(0, fr * 1470 - len(x))), (0, 0)))[:fr * 1470]; au.append(x); card(kind, k, n, s).resize((1280, 720), Image.LANCZOS).save('%s/%02d.jpg' % (tmp, i), quality=92); lst.append("file '%s/%02d.jpg'\nduration %.5f" % (tmp, i, fr / 30))
open(tmp + '/l.txt', 'w').write('\n'.join(lst) + "\nfile '%s/%02d.jpg'\n" % (tmp, len(seq) - 1)); wavfile.write(tmp + '/a.wav', 44100, np.concatenate(au)); subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'concat', '-safe', '0', '-i', tmp + '/l.txt', '-i', tmp + '/a.wav', '-vf', 'fps=30', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20', '-c:a', 'aac', '-b:a', '192k', '-shortest', '-movflags', '+faststart', OUTF], check=True)
