"""One sound to an element under the Ultimate banner's whoosh (Kyle, 1 Jan 2027). Each: something rushes in, the name lands at 0.38 s, and it
bursts away at the end. Nothing slides down like a bell.
ember: flames roll up and roar   verdant: a gust full of leaves   tide: a wave runs in and breaks   solar: a struck bronze bowl   arcane: a low hum of threads
No argument: into the game. An outdir: there instead."""
import numpy as np, sys
from status_sounds import SR, T, put, band, drum, wood, done
rng = np.random.default_rng(44); N = lambda n: rng.standard_normal(n); D = 1.9; new = lambda: np.zeros(int(SR*D))
def wash(lo, hi, rise, hold, fall, wob=0., w=9.):   # a swell of air, water or fire: in, held, out again at the burst
    t = T(D); e = np.clip(t/rise, 0, 1)**1.5*(hold+(1-hold)*np.exp(-np.clip(t-rise, 0, None)/.16)); b = np.clip((t-1.10)/.10, 0, 1)*np.exp(-np.clip(t-1.20, 0, None)/fall); e = np.where(t > 1.10, np.maximum(e*np.exp(-np.clip(t-1.10, 0, None)/.10), b), e)
    return band(N(len(t)), lo, hi)*e*(1+wob*np.sin(2*np.pi*w*t+2*np.sin(2*np.pi*2.3*t)))
def land(m, f=92, v=.9): put(m, drum(f, .5), .37, v); put(m, wood(f*2.6, .25), .37, v*.35)
def tone(fs, a, d, at=0.): t = T(D-at-.01); return sum(np.sin(2*np.pi*f*t+k)*g for k, (f, g) in enumerate(fs))*np.clip(t/a, 0, 1)*np.exp(-t/d)
def ember():
    m = new(); put(m, wash(160, 1100, .26, .34, .20, .35, 11), 0, 1.3); put(m, wash(1400, 5200, .22, .22, .14, .3, 17), 0, .5); land(m, 78)
    for i in range(34): put(m, band(N(260), 1500, 8000)*np.exp(-np.arange(260)/40), .12+1.45*rng.random(), .9*rng.random()+.3)   # crackle
    return m
def verdant():
    m = new(); put(m, wash(500, 2600, .24, .24, .22, .4, 7), 0, .9)
    for c, n in ((.20, 46), (.60, 26), (1.24, 60)):   # leaves: many small dry brushes
        for i in range(n): k = int(SR*rng.uniform(.006, .022)); put(m, band(N(k*3), 2600, 8500)*np.exp(-np.arange(k*3)/k), max(0, c+rng.normal(0, .11)), rng.uniform(.2, .8))
    land(m, 104, .7); put(m, wood(392, .35), .37, .4); return m
def tide():
    m = new(); put(m, wash(220, 1500, .30, .30, .26, .25, 5), 0, 1.2); put(m, wash(1800, 6500, .34, .16, .22), .03, .55); land(m, 84, .8)
    for i in range(22): t = T(.06); f = rng.uniform(480, 1150); put(m, np.sin(2*np.pi*(f*t+f*2.2*t*t))*np.exp(-t/.016)*np.clip(t/.002, 0, 1), .45+1.15*rng.random(), rng.uniform(.15, .4))   # drops, each rising
    return m
def solar():
    m = new(); put(m, wash(900, 4200, .24, .10, .18), 0, .5); land(m, 98, .7)   # a struck bronze bowl, steady in pitch
    bowl = lambda f: [(f, 1), (f*1.004, .8), (f*2.71, .45), (f*5.15, .18), (f*1.5, .30)]; put(m, tone(bowl(294), .003, .55, .37), .37, .50); put(m, tone(bowl(441), .05, .30, 1.14), 1.14, .34); return m
def arcane():
    m = new(); t = T(D); e = np.clip(t/.34, 0, 1)**1.4*(.45+.55*np.exp(-np.clip(t-.38, 0, None)/.25))*np.exp(-np.clip(t-1.24, 0, None)/.16)
    hum = sum(np.sin(2*np.pi*f*t+1.1*np.sin(2*np.pi*r*t))*g for f, g, r in ((165, .7, 3.1), (247, .8, 4.3), (330.7, 1., 5.2), (495, .6, 6.1), (742, .28, 7.))); put(m, hum*e, 0, .55); put(m, wash(1200, 5200, .28, .10, .18, .6, 23), 0, .42); land(m, 82, .8)
    for i in range(9): f = (660, 742, 880, 990, 1100, 1320)[i % 6]; u = T(.16); put(m, np.sin(2*np.pi*f*u)*np.exp(-u/.035), 1.12+.035*i, .16)   # threads plucked loose, going up
    return m
d = sys.argv[1] if len(sys.argv) > 1 else 'Assets/Aetherweave/Resources/Audio/Elements'
# two clips each, so the burst stays with the picture at 2x and 3x: banner_x rushes in and lands, banner_x_out bursts away
for n, f, g in (('ember', ember, .8), ('verdant', verdant, .7), ('tide', tide, .75), ('solar', solar, .65), ('arcane', arcane, .7)):
    m = f(); t = np.arange(len(m))/SR; k = np.clip((1.14-t)/.12, 0, 1); cut = int(SR*1.10)
    done((m*k)[:int(SR*1.3)], '%s/banner_%s.wav' % (d, n), g); o = m[cut:]*np.clip(np.arange(len(m)-cut)/(.02*SR), 0, 1); done(o, '%s/banner_%s_out.wav' % (d, n), g*.85)
