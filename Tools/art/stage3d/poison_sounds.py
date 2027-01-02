"""Poison taking hold (Kyle, 1 Jan: the poison sound needs to change). Short, quiet, nothing musical.
A thick bubbles, three rising out of mud   B a dart's prick, then a wet sizzle   C a dry rattle, tail shaking, closing in
No argument: writes the chosen one into the game. An outdir: all three, to compare."""
import numpy as np, sys
from status_sounds import SR, T, put, band, done
rng = np.random.default_rng(9)
def bubble(f, d=.16): t = T(d); g = f*(1+1.5*(t/d)**1.6); return np.sin(2*np.pi*np.cumsum(g)/SR)*np.clip(t/.006, 0, 1)*np.exp(-t/(d*.34))
def hiss(d, lo, hi, a, k): t = T(d); return band(rng.standard_normal(len(t)), lo, hi)*np.clip(t/a, 0, 1)*np.exp(-t/k)
def A():
    m = np.zeros(int(SR*.85))
    for at, f, v in ((0, 210, .9), (.11, 290, .8), (.19, 250, .6), (.30, 380, .7), (.36, 520, .35), (.45, 330, .45)): put(m, bubble(f, .20 if f < 300 else .13), at, v)
    put(m, hiss(.6, 250, 900, .05, .18), 0, .35); return m
def B():
    m = np.zeros(int(SR*.85)); put(m, hiss(.05, 2500, 9000, .001, .010), 0, 1.6); t = T(.14); put(m, np.sin(2*np.pi*(170*t+6*(1-np.exp(-t/.02))))*np.exp(-t/.04), .01, .8)
    s = hiss(.7, 1800, 6500, .05, .20); s *= .55+.45*np.abs(np.interp(np.arange(len(s)), np.arange(0, len(s)+900, 900), rng.standard_normal(len(s)//900+2)[:len(np.arange(0, len(s)+900, 900))])); put(m, s, .07, .8)
    for i in range(5): put(m, bubble(420+90*rng.random(), .08), .12+.08*i, .28)
    return m
def C():
    m = np.zeros(int(SR*.85)); at = 0.
    while at < .55:
        u = at/.55; put(m, hiss(.03, 1900+900*u, 5200+1500*u, .001, .006), at, .5+.9*np.sin(np.pi*min(1, u*1.05))); at += .034-.012*u
    put(m, hiss(.6, 400, 1100, .15, .2), .05, .25); return m
if __name__ == '__main__':
    if len(sys.argv) < 2: done(A(), 'Assets/Aetherweave/Resources/Audio/Elements/poisoned.wav', .6)
    else:
        for n, f in (('A', A), ('B', B), ('C', C)): done(f(), '%s/Poison_%s.wav' % (sys.argv[1], n), .6)
