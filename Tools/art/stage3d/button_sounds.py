"""Button sounds (Kyle, 1 Jan 2027: he chose C). Each set: tap, back, big, no. Very short and soft; nothing chimes or slides down.
A carved wood   B river stones   C gourd and seeds
No argument: C into the game. An outdir: every sound, to compare."""
import numpy as np, sys
from scipy.io import wavfile
from status_sounds import SR, T, put, band
rng = np.random.default_rng(51); new = lambda d: np.zeros(int(SR*d))
def knock(f, d, parts, k, tick, lo=1500, hi=6000):
    t = T(d); m = sum(a*np.sin(2*np.pi*f*r*t)*np.exp(-t/(k/r**.8)) for r, a in parts)*np.clip(t/.0008, 0, 1); return m+tick*band(rng.standard_normal(len(t)), lo, hi)*np.exp(-t/.0025)
WOOD = ((1, 1), (2.76, .42), (5.4, .16)); STONE = ((1, .8), (1.58, .7), (2.32, .5), (3.9, .25)); GOURD = ((1, 1), (1.9, .25), (3.1, .10))
def seeds(d, v, n=14):
    m = new(d)
    for i in range(n): at = d*.75*rng.random()**1.3; put(m, band(rng.standard_normal(int(SR*.012)), 3500, 9000)*np.exp(-T(.012)[:int(SR*.012)]/.002), at, v*(1-at/d))
    return m
def A(k):
    m = new(.35)
    if k == 'tap': put(m, knock(720, .16, WOOD, .030, .5), 0)
    if k == 'back': put(m, knock(520, .18, WOOD, .032, .35), 0, .8)
    if k == 'big': put(m, knock(400, .3, WOOD, .060, .7), 0, 1.2); put(m, knock(600, .22, WOOD, .045, .5), .075, 1.1); put(m, knock(200, .3, ((1, 1), (2.1, .3)), .07, 0), .075, .8)
    if k == 'no': put(m, knock(235, .16, ((1, .7), (1.9, .9), (2.9, .45)), .026, .5, 400, 1600), 0, 1.0); put(m, knock(235, .16, ((1, .7), (1.9, .9), (2.9, .45)), .026, .5, 400, 1600), .085, .8)
    return m
def B(k):
    m = new(.35)
    if k == 'tap': put(m, knock(1250, .12, STONE, .014, .9, 2500, 9000), 0)
    if k == 'back': put(m, knock(880, .14, STONE, .016, .6, 2000, 7000), 0, .8)
    if k == 'big': put(m, knock(560, .25, STONE, .034, 1.2, 1500, 7000), 0, 1.3); put(m, knock(150, .3, ((1, 1), (2.2, .4)), .06, 0), 0, .9); put(m, knock(980, .15, STONE, .016, .6), .07, .6)
    if k == 'no': t = T(.16); put(m, band(rng.standard_normal(len(t)), 350, 1500)*np.sin(np.pi*np.clip(t/.16, 0, 1))**.7, 0, .8); put(m, knock(300, .12, STONE, .016, .2, 400, 1500), .11, .7)
    return m
def C(k):
    m = new(.4)
    if k == 'tap': put(m, knock(560, .14, GOURD, .026, .25), 0); put(m, seeds(.07, .28, 7), .006)
    if k == 'back': put(m, knock(400, .15, GOURD, .028, .18), 0, .85); put(m, seeds(.05, .16, 5), .006)
    if k == 'big': put(m, knock(330, .28, GOURD, .055, .4), 0, 1.2); put(m, knock(495, .25, GOURD, .050, .3), .08, 1.1); put(m, seeds(.22, .42, 26), .08)
    if k == 'no': put(m, knock(205, .16, ((1, .7), (2.0, .9), (3.1, .4)), .034, .4, 400, 1500), 0, 1.1); put(m, seeds(.10, .12, 6), .01)
    return m
LOUD = dict(tap=.16, back=.115, big=.26, no=.16)   # peak level: a tap is heard a thousand times
SETS = dict(A=A, B=B, C=C)
def make(s, k): m = SETS[s](k); m = m*np.clip((len(m)-np.arange(len(m)))/(.03*SR), 0, 1); q = np.sqrt((m[:int(.06*SR)]**2).mean()); m = np.tanh(m/q*LOUD[k]*.42*1.2)/1.2; return m*min(1, .75/np.abs(m).max())
if __name__ == '__main__':
    for s in SETS:   # always all of them, so a pick is the very sound he heard
        for k in LOUD:
            m = make(s, k); p = '%s/button_%s_%s.wav' % (sys.argv[1], s, k) if len(sys.argv) > 1 else 'Assets/Aetherweave/Resources/Audio/UI/button_%s.wav' % k if s == 'C' else None
            if p is None: continue
            wavfile.write(p, SR, np.int16(m*32767)); F = np.abs(np.fft.rfft(m))**2; q = np.fft.rfftfreq(len(m), 1/SR); print(s, k, 'peak %.2f' % np.abs(m).max(), 'above 300 Hz %d%%' % (100*F[q > 300].sum()/F.sum()))
