"""Stun and Mark (Kyle, 1 Jan: he chose C for both; never the chime that slides down). Nothing here falls like a chime.
Stun: A a hollow gourd knock, then a shaky rattle   B a dull thud and a skull-ring that wobbles and dies   C crackling sparks, tight and dry
Mark: A two quick taps on a hide drum, like a hunter's signal   B a chalk slash across stone, then a tap   C one low heartbeat with a breath in
An outdir: all six, to compare. 'stun X' or 'mark X': writes that one into the game."""
import numpy as np, sys
import status_sounds as S
from status_sounds import SR, T, put, band, drum, wood, done
rng = np.random.default_rng(21)
N = lambda d: rng.standard_normal(int(SR*d))
def nz(d, lo, hi, a, k): t = T(d); return band(N(d)[:len(t)], lo, hi)*np.clip(t/a, 0, 1)*np.exp(-t/k)
def new(d): return np.zeros(int(SR*d))
def stunA():
    m = new(.95); t = T(.25); put(m, np.sin(2*np.pi*310*t)*np.exp(-t/.05)+.5*np.sin(2*np.pi*742*t)*np.exp(-t/.02), 0, 1.); put(m, drum(105), 0, .7)
    for i in range(13): put(m, nz(.05, 2600, 7000, .002, .010), .14+.045*i, .75*(1-i/15)*(1 if i % 2 else .6))
    return m
def stunB():
    m = new(1.2); put(m, drum(82), 0, 1.1); put(m, nz(.1, 200, 1200, .001, .02), 0, .7); t = T(1.05)
    put(m, (np.sin(2*np.pi*415*t)+.6*np.sin(2*np.pi*423*t)+.25*np.sin(2*np.pi*838*t))*(.55+.45*np.sin(2*np.pi*7*t))*np.clip(t/.04, 0, 1)*np.exp(-t/.28), .05, .8); return m
def stunC():
    m = new(.85); put(m, nz(.06, 900, 6000, .001, .012), 0, 1.4); at = .05
    while at < .6: put(m, nz(.03, 1500+2500*rng.random(), 8500, .0005, .004), at, (.3+.9*rng.random())*(1-at/.75)); at += .012+.03*rng.random()
    t = T(.6); put(m, np.tanh(3*np.sin(2*np.pi*98*t))*np.exp(-t/.16)*(.6+.4*np.sin(2*np.pi*31*t)), 0, .22); return m
def markA(): m = new(.7); put(m, drum(165), 0, .9); put(m, wood(430, .2), 0, .25); put(m, drum(205), .13, 1.1); put(m, wood(520, .2), .13, .35); return m
def markB():
    m = new(.75); t = T(.24); s = band(N(.24)[:len(t)], 1400, 5200)*np.sin(np.pi*t/.24)**.7*(.6+.4*np.sin(2*np.pi*95*t)); put(m, s, 0, 1.); put(m, wood(330, .25), .27, .9); put(m, drum(140), .27, .7); return m
def markC():
    m = new(1.); t = T(.28); put(m, band(N(.28)[:len(t)], 500, 2400)*(t/.28)**2*np.clip((.28-t)/.02, 0, 1), 0, 1.6); put(m, drum(68), .28, 1.3); put(m, drum(92), .28, .5); put(m, drum(64), .47, .9); put(m, drum(88), .47, .35); put(m, wood(360, .2), .28, .8); put(m, wood(330, .2), .47, .5); return m
ALL = dict(stunA=stunA, stunB=stunB, stunC=stunC, markA=markA, markB=markB, markC=markC)
if len(sys.argv) < 2: sys.exit(__doc__)
out = {k: f() for k, f in ALL.items()}   # always all, so a pick is the very sound he heard
if sys.argv[1] in ('stun', 'mark'): done(out[sys.argv[1]+sys.argv[2]], 'Assets/Aetherweave/Resources/Audio/Elements/%s.wav' % ('stunned' if sys.argv[1] == 'stun' else 'marked'), .7)
else:
    for k, m in out.items(): done(m, '%s/%s_%s.wav' % (sys.argv[1], k[:4].capitalize(), k[4]), .7)
