"""The six everyday enemies' tricks (Kyle, 1 Jan 2027). Made things, not chimes: nothing here slides down like a bell.
shell: two stone-hard halves clap shut   moth: a flutter, then a sip   quills: a flurry of pricks   glow: a warm hum that swells
burst: a roar of light   out: a hiss and a puff   scent: two sniffs and a low growl   sword: steel drawn up   swing: a heavy swish and a blow
No argument: into the game. An outdir: there instead."""
import numpy as np, sys
from status_sounds import SR, T, put, band, drum, wood, done
rng = np.random.default_rng(33); N = lambda n: rng.standard_normal(n)
new = lambda d: np.zeros(int(SR*d))
def nz(d, lo, hi, a, k): t = T(d); return band(N(len(t)), lo, hi)*np.clip(t/a, 0, 1)*np.exp(-t/k)
def shell():
    m = new(.75)
    for at, v in ((0, .8), (.085, 1.1)): put(m, wood(250, .25), at, v); put(m, wood(640, .2), at, .5*v); put(m, drum(96), at, .9*v); put(m, nz(.08, 700, 4000, .001, .014), at, .8*v)
    put(m, nz(.3, 300, 1400, .03, .08), .10, .5); return m
def moth():
    m = new(.95)
    for i in range(9): put(m, nz(.05, 500, 2200, .010, .014), .035*i, .5+.05*i)
    t = T(.34); u = t/.34; f = 300+520*u**2; put(m, (np.sin(2*np.pi*np.cumsum(f)/SR)*.5+band(N(len(t)), 700, 2600)*.5)*np.sin(np.pi*u)**1.2*(.7+.3*np.sin(2*np.pi*26*t)), .34, .9); put(m, wood(520, .12), .70, .3); return m
def quills():
    m = new(.6); put(m, nz(.16, 1200, 5000, .01, .05), 0, .8)
    for i in range(11): put(m, nz(.03, 2200, 8000, .0005, .005), .10+.022*i+.008*rng.random(), .6+.6*rng.random()); put(m, wood(700+300*rng.random(), .06), .10+.022*i, .22)
    return m
def glow():
    t = T(1.1); u = t/1.1; e = np.clip(u/.55, 0, 1)**1.6*np.clip((1-u)/.35, 0, 1); m = sum(np.sin(2*np.pi*f*(1+.02*u)*t+p)/k for k, (f, p) in enumerate(((147, 0), (220, 1), (294, 2), (441, .5), (588, 1.4)), 1))*e; return m*(1+.18*np.sin(2*np.pi*7*t))+band(N(len(t)), 2500, 6500)*e*.10
def burst():
    m = new(1.3); put(m, drum(70, .9), .02, 1.3); put(m, nz(1.1, 250, 2600, .05, .26), 0, 1.3); put(m, nz(.7, 2600, 8000, .03, .14), .02, .55); t = T(1.); put(m, sum(np.sin(2*np.pi*f*t) for f in (196, 294, 392, 588))*np.clip(t/.05, 0, 1)*np.exp(-t/.28), .03, .22); return m
def out_():
    m = new(.85); put(m, nz(.7, 2200, 7000, .01, .16), 0, 1.); put(m, nz(.4, 250, 900, .02, .09), .03, .9); put(m, drum(110), .0, .5); return m
def scent():
    m = new(1.15)
    for at in (0, .17): t = T(.13); put(m, band(N(len(t)), 900, 3600)*np.sin(np.pi*t/.13)**.8, at, .9)
    t = T(.62); g = np.tanh(2.5*np.sin(2*np.pi*(74+6*np.sin(2*np.pi*3*t))*t)+band(N(len(t)), 120, 700)*1.1)*(.6+.4*np.sin(2*np.pi*27*t))*np.sin(np.pi*np.clip(t/.62, 0, 1))**.7; put(m, band(g, 110, 1500), .36, 1.); return m
def sword():
    m = new(1.); t = T(.42); u = t/.42; f = 1500+1500*u; put(m, (band(N(len(t)), 1800, 7000)*.8+.35*np.sin(2*np.pi*np.cumsum(f)/SR)*(.6+.4*np.sin(2*np.pi*90*t)))*np.clip(u/.2, 0, 1)*np.clip((1-u)/.12, 0, 1), 0, .7)
    t = T(.55); put(m, sum(np.sin(2*np.pi*f*t)*a for f, a in ((2510, 1), (3770, .6), (5230, .35)))*np.exp(-t/.13), .40, .30); put(m, drum(120), .40, .7); return m
def swing():
    m = new(1.); t = T(.24); u = t/.24; put(m, band(N(len(t)), 300, 1800)*np.sin(np.pi*u)**1.6, 0, 1.); put(m, drum(66, .8), .20, 1.5); put(m, nz(.2, 800, 5000, .001, .03), .20, 1.3); t = T(.5); put(m, sum(np.sin(2*np.pi*f*t) for f in (420, 1130, 1870))*np.exp(-t/.07), .20, .35); return m
d = sys.argv[1] if len(sys.argv) > 1 else 'Assets/Aetherweave/Resources/Audio/Elements'
for n, f, g in (('shell', shell, .75), ('moth', moth, .55), ('quills', quills, .6), ('glow', glow, .6), ('burst', burst, .9), ('out', out_, .6), ('scent', scent, .75), ('sword', sword, .6), ('swing', swing, .9)): done(f(), '%s/trick_%s.wav' % (d, n), g)
