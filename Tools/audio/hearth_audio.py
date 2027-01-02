"""Makes the Hearth's own music and place sounds (samples for Kyle, 1 Jan 2027), all from noise and sines: nothing is sampled.
usage: hearth_audio.py OUTDIR [names...]   writes .wav (44.1 kHz stereo); every piece ends where it began, so it loops."""
import numpy as np, sys, os, wave, zlib
from scipy.signal import butter, sosfilt, fftconvolve
SR = 44100
R = np.random.default_rng(5)
T = lambda s: np.arange(int(s*SR))/SR
def filt(x, kind, f, n=2): return sosfilt(butter(n, f, kind, fs=SR, output='sos'), x)
lp = lambda x, f, n=2: filt(x, 'low', f, n); hp = lambda x, f, n=2: filt(x, 'high', f, n); bp = lambda x, a, b, n=2: filt(x, 'band', [a, b], n)
noise = lambda s: R.standard_normal(int(s*SR))
unit = lambda x: x/max(1e-9, np.abs(x).max())
hz = lambda m: 440*2**((m-69)/12)

# ---- instruments (mono, one note) ----
def flute(m, d, soft=.0, breath=.16):
    """a clay flute: nearly a sine, breath on the edge, vibrato that comes in late, a small scoop into the note"""
    t = T(d+.18); f = hz(m)*(1-.025*np.exp(-t/.035)); vib = 1+.0065*np.clip((t-.22)/.35, 0, 1)*np.sin(2*np.pi*5.1*t+R.uniform(0, 6))
    p = 2*np.pi*np.cumsum(f*vib)/SR; x = np.sin(p)+.20*np.sin(2*p+.4)+.09*np.sin(3*p)+.03*np.sin(4*p)
    n = bp(noise(d+.18)[:len(t)], hz(m)*.85, min(hz(m)*2.6, 16000)); x += breath*unit(n)*(1+2.2*np.exp(-t/.05))
    e = np.clip(t/(.05+soft), 0, 1)**1.2*np.clip((d+.18-t)/.18, 0, 1)**1.4*(1-.12*np.cos(2*np.pi*.9*t)); return x*e*.5
def ocarina(m, d): return lp(flute(m, d, .05, .09), 2600)
def bar(m, d=1.4, hard=.5):
    """a wooden bar (marimba): the note, its fourth harmonic, a knock"""
    t = T(d); f = hz(m); x = np.sin(2*np.pi*f*t)*np.exp(-t/(.55*(262/f)**.5))+.28*np.sin(2*np.pi*3.93*f*t)*np.exp(-t/.07)+.10*hard*np.sin(2*np.pi*9.5*f*t)*np.exp(-t/.02)
    return x*np.minimum(t/.0025, 1)*np.minimum((d-t)/.05, 1)*.6
def huehuetl(f=62, d=.9, slap=.25):
    t = T(d); p = 2*np.pi*np.cumsum(f*(1+.9*np.exp(-t/.028)))/SR; x = np.sin(p)*np.exp(-t/.24)+.4*np.sin(1.59*p)*np.exp(-t/.10); return (x+slap*unit(bp(noise(d), 500, 2600))*np.exp(-t/.018))*np.minimum(t/.002, 1)
def tepo(hi, d=.45):
    """a slit drum: two tongues, a fifth apart"""
    t = T(d); f = 293.7 if hi else 196.; return (np.sin(2*np.pi*f*t)*np.exp(-t/.09)+.45*np.sin(2*np.pi*f*2.42*t)*np.exp(-t/.035)+.18*unit(bp(noise(d), 900, 3000))*np.exp(-t/.008))*np.minimum(t/.0015, 1)
def rattle(d=.12, g=1.): t = T(d); return unit(bp(noise(d), 3600, 9500))*np.exp(-((t-d*.3)/(d*.22))**2)*g
def conch(m, d):
    t = T(d); f = hz(m)*(1-.06*np.exp(-t/.12)); p = 2*np.pi*np.cumsum(f*(1+.003*np.sin(2*np.pi*4.3*t)))/SR; op = np.clip(t/.5, 0, 1)
    x = sum(np.sin(k*p)/k**(1.9-.5*op) for k in range(1, 8)); return lp(x+.05*noise(d)[:len(t)], 1500)*np.clip(t/.28, 0, 1)*np.clip((d-t)/.5, 0, 1)*.5
def pad(ms, d, bright=700):
    """low voices humming a chord"""
    t = T(d); x = np.zeros(len(t))
    for m in ms:
        for det in (-.07, .0, .06): p = 2*np.pi*hz(m+det)*t*(1)+R.uniform(0, 6); x += np.sin(p+.25*np.sin(2*np.pi*.21*t+R.uniform(0, 6)))+.35*np.sin(2*p)+.12*np.sin(3*p)
    return lp(x, bright)*np.clip(t/1.1, 0, 1)*np.clip((d-t)/1.1, 0, 1)/len(ms)/3
def bell(f, d=3.): t = T(d); return sum(g*np.sin(2*np.pi*f*r*t)*np.exp(-t/q) for r, g, q in ((1, 1, 1.1), (2.76, .5, .5), (5.4, .25, .22), (.5, .25, 1.4)))*np.minimum(t/.003, 1)*.5

class Mix:
    """a stereo loop: what runs past the end comes in again at the start"""
    def __init__(s, sec, room=1.6, wet=.22): s.n = int(sec*SR); s.L = np.zeros(s.n); s.R = np.zeros(s.n); s.wl = np.zeros(s.n); s.wr = np.zeros(s.n); s.room, s.wet = room, wet
    def put(s, at, x, g=1., pan=0., wet=None):
        i = (int(at*SR)+np.arange(len(x))) % s.n; a = (pan+1)*np.pi/4; l, r = np.cos(a)*g*x, np.sin(a)*g*x
        np.add.at(s.L, i, l); np.add.at(s.R, i, r); w = s.wet if wet is None else wet; np.add.at(s.wl, i, l*w); np.add.at(s.wr, i, r*w)
    def out(s, rms, top=.89):
        k = int(s.room*2*SR); d = np.exp(-np.arange(k)/SR/(s.room/2.6))
        for w, o in ((s.wl, 'L'), (s.wr, 'R')):
            ir = lp(hp(R.standard_normal(k), 180), 4200)*d; ir[:int(.012*SR)] = 0; ir /= np.sqrt((ir**2).sum()); m = s.n; spec = np.fft.rfft(w)*np.fft.rfft(np.bincount(np.arange(k) % m, ir, m)); setattr(s, o, getattr(s, o)+np.fft.irfft(spec, m))
        x = np.stack([s.L, s.R], 1); x -= x.mean(0); x *= rms/np.sqrt((x**2).mean()); x = np.tanh(x*1.05)/1.05; return x*min(1, top/np.abs(x).max())
hum = lambda: R.normal(0, .007)   # nobody plays exactly on the beat
def line(mx, play, notes, beat, at=0., g=1., pan=0., up=0, legato=.96):
    """notes: (midi or None, beats)"""
    b = at
    for m, l in notes:
        if m is not None: mx.put(b*beat+hum(), play(m+up, l*beat*legato), g*R.uniform(.9, 1.06), pan)
        b += l
    return b

# ---- music ----
def map_day():   # 88 bpm, G pentatonic, open and easy: the city at work under a big sky
    q = 60/88; m = Mix(q*64, 1.5, .26)
    ch = [(43, 50, 59), (40, 52, 59), (45, 52, 57), (43, 50, 55)]*2+[(48, 52, 55), (43, 50, 59), (45, 52, 60), (38, 50, 57)]*2
    for i, c in enumerate(ch): m.put(i*4*q, pad(c, 4*q+1.2), .42)
    fig = [(0, 0), (1, 1.5), (2, 2), (1, 3), (2, 3.5)]
    for i, c in enumerate(ch):
        for k, b in fig: m.put((i*4+b)*q+hum(), bar(c[k]+12, 1.3, .4), .30*R.uniform(.8, 1.1), -.35)
        m.put(i*4*q+hum(), huehuetl(58, .8, .12), .42); m.put((i*4+2.5)*q+hum(), huehuetl(74, .6, .18), .22)
        for b in (1, 3): m.put((i*4+b)*q+hum(), rattle(.13), .055, .45)
        if i >= 4:
            for b, h in ((.5, 1), (1.5, 0), (2, 1), (3.5, 1)): m.put((i*4+b)*q+hum(), tepo(h), .13, .3)
    A = [(74, 1.5), (76, .5), (79, 2), (76, 1), (74, 1), (71, 2), (69, 1.5), (71, .5), (74, 1), (76, 1), (74, 3), (None, 1)]
    B = [(79, 1), (81, 1), (83, 2), (81, 1.5), (79, .5), (76, 2), (79, 1), (76, 1), (74, 1), (71, 1), (74, 3), (None, 1)]
    C = [(76, 1.5), (79, .5), (76, 1), (74, 1), (71, 2), (74, 2), (69, 1), (71, 1), (74, 1), (76, 1), (74, 3), (None, 1)]
    line(m, flute, A, q, 0, .42, .1); line(m, flute, B, q, 16, .42, .1); line(m, flute, C, q, 32, .40, .1); line(m, flute, B, q, 48, .42, .1)
    line(m, ocarina, [(None, 2), (71, 2), (69, 2), (67, 2), (None, 1), (66, 1), (69, 2), (67, 3), (None, 1)], q, 48, .20, -.5)
    return m.out(.115)
def map_night():   # 66 bpm, E minor pentatonic: lamps on the water, one flute
    q = 60/66; m = Mix(q*40, 2.6, .42)
    for i, c in enumerate([(40, 47, 55), (43, 50, 59), (45, 52, 57), (47, 50, 54), (40, 47, 55), (48, 55, 59), (45, 52, 60), (43, 50, 59), (47, 54, 57), (40, 47, 52)]):
        m.put(i*4*q, pad(c, 4*q+1.6, 520), .5)
        for b, k in ((0, 0), (1, 1), (2, 2), (3, 1)): m.put((i*4+b)*q+hum(), bar(c[k]+12, 1.9, .15), .20*R.uniform(.8, 1.1), -.3 if b % 2 else .3)
        if i % 2 == 0: m.put(i*4*q+hum(), huehuetl(50, 1.1, .03), .30)
    line(m, flute, [(None, 2), (71, 2), (74, 1), (76, 3), (None, 2), (74, 1), (71, 1), (69, 3), (None, 1), (67, 1), (69, 1), (71, 4), (None, 2), (76, 1), (79, 1), (76, 3), (None, 1), (74, 1.5), (71, .5), (69, 2), (67, 3), (64, 4), (None, 1)], q, 0, .36, .1)
    for at in (5.5, 15, 24.5, 33): m.put(at*q, bell(hz(R.choice([88, 91, 95])), 3), .035, R.uniform(-.7, .7))
    return m.out(.095)
def tavern():   # 120 bpm, 6/8 over 3/4: stamping, clapping, two flutes trying to outdo each other
    q = .25; bars = 24; m = Mix(q*6*bars, .7, .16)
    for i in range(bars):
        s = i*6
        m.put(s*q+hum(), huehuetl(66, .6, .3), .55); m.put((s+3)*q+hum(), huehuetl(66, .5, .3), .42); m.put((s+4)*q+hum(), huehuetl(92, .4, .4), .28)
        for b, h in ((0, 0), (1, 1), (2, 1), (3, 0), (4, 1), (5, 1)) if i % 4 != 3 else ((0, 0), (1, 1), (2, 0), (3, 1), (4, 0), (5, 1)): m.put((s+b)*q+hum(), tepo(h, .3), .22*(1.2 if b in (0, 3) else .8), .35)
        for b in range(6): m.put((s+b)*q+hum(), rattle(.07), .05*(1.5 if b in (1, 4) else 1), -.5)
        if i >= 8:
            for b in (2, 4): [m.put((s+b)*q+R.normal(0, .012), unit(bp(noise(.09), 900, 3400))*np.exp(-T(.09)/.014), .075, R.uniform(-.8, .8)) for _ in range(4)]   # hands
        c = [(50, 57, 62), (50, 57, 62), (48, 55, 64), (45, 57, 60)][i % 4]
        for b, k in ((0, 0), (2, 1), (3, 2), (5, 1)): m.put((s+b)*q+hum(), bar(c[k]+12, .7, .8), .26, -.25)
    A = [(74, 1), (77, 1), (79, 1), (81, 2), (79, 1), (77, 1), (79, 1), (77, 1), (74, 3), (72, 1), (74, 1), (77, 1), (79, 2), (77, 1), (74, 1), (72, 1), (69, 1), (72, 3)]
    B = [(81, 1), (79, 1), (81, 1), (84, 3), (81, 1), (79, 1), (77, 1), (79, 3), (77, 1), (79, 1), (77, 1), (74, 2), (72, 1), (74, 3), (None, 3)]
    for at, n, p, g, pan, up in ((0, A, flute, .36, .1, 0), (24, A, flute, .38, .1, 0), (48, B, flute, .38, .15, 0), (72, A, flute, .36, .15, 0), (72, A, ocarina, .22, -.4, -5), (96, B, flute, .38, .15, 0), (96, B, ocarina, .22, -.4, -5), (120, A, flute, .38, .1, 0), (120, A, flute, .16, -.5, 12)): line(m, p, n, q, at, g, pan, up, .82)
    return m.out(.13)
def your_room():   # 72 bpm, C major pentatonic, wooden bars and a low ocarina: home
    q = 60/72; m = Mix(q*48, 1.8, .30); ch = [(48, 55, 64), (45, 52, 60), (41, 53, 60), (43, 55, 62)]*3
    for i, c in enumerate(ch):
        m.put(i*4*q, pad(c, 4*q+1.2, 480), .32)
        for b, k, o in ((0, 0, 12), (.5, 1, 12), (1, 2, 12), (2, 1, 12), (2.5, 2, 12), (3, 1, 24)): m.put((i*4+b)*q+hum(), bar(c[k]+o, 1.7, .12), .26*R.uniform(.75, 1.05), .25*np.sin(i+b))
    line(m, lambda n, d: bar(n, 1.8, .2), [(76, 2), (79, 1), (76, 1), (74, 2), (72, 2), (69, 1), (72, 1), (74, 2), (74, 4)], q, 0, .30, .15)
    line(m, ocarina, [(67, 1.5), (69, .5), (72, 2), (76, 2), (74, 1), (72, 1), (69, 3), (72, 1), (74, 3), (None, 1)], q, 16, .36, -.05)
    line(m, ocarina, [(76, 2), (74, 1), (72, 1), (69, 1.5), (67, .5), (69, 2), (72, 1), (69, 1), (67, 1), (64, 1), (67, 3), (None, 1)], q, 32, .36, -.05)
    return m.out(.09)
def temple():   # 54 bpm, D dorian: conch, a great drum, a long hall
    q = 60/54; m = Mix(q*32, 3.6, .55)
    for i, c in enumerate([(38, 45, 50), (38, 45, 53), (36, 43, 52), (38, 45, 50), (43, 50, 58-1), (41, 48, 57), (36, 48, 55), (38, 45, 50)]):
        m.put(i*4*q, pad(c, 4*q+2, 600), .6); m.put(i*4*q+hum(), huehuetl(44, 1.5, .05), .6); m.put((i*4+2.5)*q+hum(), huehuetl(44, 1.2, .03), .25); m.put((i*4+3)*q+hum(), huehuetl(44, 1.2, .03), .32)
        for k in range(5): m.put((i*4+1+k*.06)*q, rattle(.2), .018, .6)
    m.put(0, conch(50, 5.2), .34, -.4); m.put(16*q, conch(45, 5.2), .32, .4)
    line(m, flute, [(None, 5), (69, 2), (72, 1), (74, 4), (72, 1), (69, 1), (67, 2), (69, 4), (None, 2), (74, 1), (76, 1), (77, 2), (74, 2), (72, 1), (69, 3)], q, 0, .27, 0)
    for at in (3, 11, 19, 27): m.put(at*q, bell(hz(86), 4), .03, .5)
    return m.out(.105)
def court():   # 138 bpm, A minor pentatonic: drums first
    q = 60/138; bars = 20; m = Mix(q*4*bars, .9, .18)
    for i in range(bars):
        s = i*4
        for b, f, g in ((0, 56, .7), (.75, 84, .36), (1.5, 84, .42), (2, 56, .6), (2.75, 84, .36), (3, 70, .46), (3.5, 84, .42)) if i % 4 != 3 else ((0, 56, .7), (.5, 84, .4), (1, 84, .4), (1.5, 70, .5), (2, 70, .5), (2.5, 84, .5), (3, 56, .6), (3.25, 70, .5), (3.5, 84, .55), (3.75, 84, .6)): m.put((s+b)*q+hum()*.6, huehuetl(f, .55, .35), g, 0 if f == 56 else .2)
        for b in range(8): m.put((s+b*.5)*q+hum()*.6, tepo([0, 1, 1, 0, 1, 0, 1, 1][b], .28), .2*(1.2 if b in (0, 3, 6) else .8), .4); m.put((s+b*.5)*q, rattle(.06), .06*(1.5 if b % 2 else 1), -.45)
        c = [(45, 52), (45, 52), (43, 50), (40, 52)][i % 4]
        if i >= 4:
            for b, k in ((0, 0), (.5, 1), (1.5, 0), (2, 1), (3, 0), (3.5, 1)): m.put((s+b)*q, bar(c[k]+12, .5, 1), .28, -.3)
    A = [(69, .5), (72, .5), (74, 1), (76, 1.5), (74, .5), (72, 1), (74, .5), (72, .5), (69, 2), (67, .5), (69, .5), (72, 1), (74, 1.5), (72, .5), (69, 1), (67, .5), (64, .5), (69, 2)]
    B = [(76, 1), (79, .5), (81, 1.5), (79, .5), (76, .5), (79, 1), (76, .5), (74, .5), (76, 2), (74, 1), (76, .5), (79, 1.5), (76, .5), (74, .5), (72, 1), (74, .5), (72, .5), (69, 2)]
    line(m, flute, A, q, 16, .42, .1, 12-12, .8); line(m, flute, B, q, 32, .42, .1, 0, .8); line(m, ocarina, A, q, 32, .2, -.4, -5, .8); line(m, flute, A, q, 48, .40, .1, 0, .8); line(m, flute, B, q, 64, .42, .1, 0, .8); line(m, flute, B, q, 64, .15, -.4, -12, .8)
    for b in (0, 32): m.put(b*q, conch(57, 2.6), .30, -.5)
    return m.out(.14)

# ---- places ----
def bed(s, mk):
    """steady noise that loops: its last second is folded over its first"""
    f = int(1.0*SR); x = mk(s+1.0); n = int(s*SR); k = np.sqrt(np.linspace(0, 1, f)); y = x[:n].copy(); y[:f] = x[:f]*k+x[n:n+f]*k[::-1]; return y
def slow(s, lo, hi, cyc): t = T(s); return lo+(hi-lo)*(.5+.5*sum(np.sin(2*np.pi*c*t/s+p)*g for c, p, g in zip(cyc, R.uniform(0, 6, 9), (.5, .3, .2))))
def fire(m, s, g=1.):
    for pan in (-.5, .5): m.put(0, unit(bed(s, lambda d: lp(noise(d), 240)))*slow(s, .5, 1, (5, 11, 17)), .22*g, pan, 0); m.put(0, unit(bed(s, lambda d: bp(noise(d), 500, 2400)))*slow(s, .3, 1, (7, 13, 23)), .05*g, pan, 0)
    for at in np.cumsum(R.exponential(.085, int(s/.085))):
        if at < s: d = R.uniform(.003, .016); q = T(d*4); m.put(at, unit(bp(noise(d*4), R.uniform(900, 2500), R.uniform(4000, 11000)))[:len(q)]*np.exp(-q/d), g*.16*R.pareto(2.6)**.8 if True else 0, R.uniform(-.6, .6), .1)
def voice(f0, d):
    """one person, no words: a buzzing throat and two vowels' worth of mouth, in syllables"""
    t = T(d); f = f0*(1+.10*np.sin(2*np.pi*R.uniform(.5, 1.1)*t+R.uniform(0, 6))+.05*np.sin(2*np.pi*R.uniform(1.6, 2.6)*t)); ph = np.cumsum(f)/SR; src = 2*(ph % 1)-1; out = np.zeros(len(t)); i = 0
    while i < len(t):
        n = int(R.uniform(.10, .24)*SR); e = min(len(t), i+n)
        if R.random() > .2: a = (R.uniform(330, 750), R.uniform(900, 2100)); w = np.sin(np.pi*np.linspace(0, 1, e-i))**.7; z = src[i:e]; out[i:e] += (bp(z, a[0]*.8, a[0]*1.25)+.5*bp(z, a[1]*.88, a[1]*1.14))*w
        i = e
    return unit(out)
def crowd(m, s, people, g, lo=1700):
    for _ in range(people):
        at = R.uniform(0, s); pan = R.uniform(-.9, .9); f0 = R.choice([R.uniform(95, 140), R.uniform(170, 230)]); far = R.uniform(.35, 1)
        for _ in range(3): d = R.uniform(1.0, 2.8); m.put(at, lp(voice(f0, d), lo), g*far, pan, .5); at += d+R.uniform(.8, 3.5)
def drops(m, s, n, g, lo=500, hi=1500):
    for at in R.uniform(0, s, n): d = R.uniform(.03, .08); q = T(d); f = R.uniform(lo, hi); m.put(at, np.sin(2*np.pi*np.cumsum(f*(1+R.uniform(.4, 1.2)*q/d))/SR)*np.sin(np.pi*q/d)**2, g*R.uniform(.2, 1), R.uniform(-.8, .8))
def bird(f, kind):
    if kind == 0: d = .32; t = T(d); return np.sin(2*np.pi*np.cumsum(f*(1+.25*np.sin(2*np.pi*13*t)*np.exp(-t/.2)))/SR)*np.sin(np.pi*t/d)**.8
    if kind == 1: return np.concatenate([np.sin(2*np.pi*np.cumsum(f*(1.35-.5*T(.09)/.09))/SR)*np.hanning(len(T(.09))) if k % 2 == 0 else np.zeros(int(.05*SR)) for k in range(7)])
    d = .55; t = T(d); return (np.sin(2*np.pi*f*.22*t*(1-.1*t/d))+.2*np.sin(2*np.pi*f*.44*t))*np.sin(np.pi*t/d)**1.5
def birds(m, s, n, g):
    for at in R.uniform(0, s, n):
        f = R.uniform(2300, 4300); k = R.integers(0, 3); pan = R.uniform(-.9, .9)
        for j in range(R.integers(1, 4)): m.put(at+j*.5, bird(f, k), g*R.uniform(.3, 1), pan, .5)
def wind(m, s, g, lo=180, hi=900):
    for pan in (-.7, .7): m.put(0, unit(bed(s, lambda d: bp(noise(d), lo, hi)))*slow(s, .25, 1, (2, 3, 5)), g, pan, .2)
def water(m, s, g):
    for pan in (-.7, .7): m.put(0, unit(bed(s, lambda d: bp(noise(d), 250, 1400)))*slow(s, .15, 1, (5, 7, 9)), g, pan, .15); m.put(0, unit(bed(s, lambda d: hp(noise(d), 2500)))*slow(s, .05, 1, (6, 9, 11))**2, g*.16, pan, .1)
def crickets(m, s, g):
    for f, r, pan in ((4150, 2.0, -.7), (4480, 1.5, .6), (3900, 2.5, .1)):
        for k in range(int(s*r)):
            if R.random() < .85:
                for j in range(3): q = T(.022); m.put(k/r+j*.038, np.sin(2*np.pi*f*q)*np.hanning(len(q)), g*R.uniform(.6, 1), pan, .15)
def amb_fire(): s = 24; m = Mix(s, .5, .1); fire(m, s); return m.out(.055)
def amb_tavern():
    s = 28; m = Mix(s, .8, .25); fire(m, s, .45); crowd(m, s, 20, .11)
    for at in R.uniform(0, s, 9): q = T(.16); m.put(at, (np.sin(2*np.pi*R.uniform(700, 1300)*q)*np.exp(-q/.02)+.6*unit(bp(noise(.16), 1500, 5000))*np.exp(-q/.006)), .10*R.uniform(.4, 1), R.uniform(-.8, .8), .6)   # clay cups
    for at in (6.5, 19.2):   # somebody laughs
        for k in range(5): m.put(at+k*.17, lp(voice(150*(1-.04*k), .15), 2200), .17*(1-.13*k), .4 if at < 10 else -.5, .6)
    return m.out(.075)
def amb_forge():
    s = 24; m = Mix(s, .9, .25); fire(m, s, 1.1)
    for at in np.arange(0, s, 6): t = T(2.6); m.put(at+3.1, bp(noise(2.6), 150, 700)[:len(t)]*np.sin(np.pi*t/2.6)**2, .5, -.3, .1)   # the bellows
    for st in (1.0, 9.0, 16.8):
        for k in range(R.integers(4, 7)):
            t = T(.9); f = 1180*R.uniform(.985, 1.015); x = sum(g*np.sin(2*np.pi*f*r*t)*np.exp(-t/d) for r, g, d in ((1, .6, .16), (2.32, .7, .11), (3.87, .5, .07), (5.9, .3, .04)))+unit(hp(noise(.9), 2000))*np.exp(-t/.004)*.8; m.put(st+k*.62+R.normal(0, .015), lp(x, 7000), .20*(1 if k % 2 == 0 else .55), .25, .6); m.put(st+k*.62, huehuetl(95, .3, 0), .18, .25)
    return m.out(.065)
def amb_baths():
    s = 26; m = Mix(s, 2.4, .8); water(m, s, .11); drops(m, s, 70, .10); crowd(m, s, 5, .035, 1000)
    for pan in (-.5, .5): m.put(0, unit(bed(s, lambda d: hp(noise(d), 3000))), .025, pan, .2)   # steam
    for at in (4, 13, 20.5): t = T(.9); m.put(at, unit(bp(noise(.9), 300, 2600))*np.minimum(t/.03, 1)*np.exp(-t/.2), .16, R.uniform(-.6, .6), .9); drops(m, s, 3, .05)
    return m.out(.055)
def amb_market():
    s = 30; m = Mix(s, .6, .15); crowd(m, s, 30, .09, 2400); birds(m, s, 8, .03)
    for at in (3.5, 11, 18.5, 25): m.put(at, lp(voice(R.uniform(180, 260), 1.1), 2800), .15, R.uniform(-.9, .9), .8)   # a seller calls
    for at in R.uniform(0, s, 16): q = T(.12); m.put(at, unit(bp(noise(.12), 400, 2500))*np.exp(-q/.015), .05, R.uniform(-.8, .8))
    for at in (8, 21.5):   # a turkey has an opinion
        for k in range(9): q = T(.06); m.put(at+k*.07, np.sign(np.sin(2*np.pi*(620-25*k)*q))*np.hanning(len(q)), .022, .7, .3)
    return m.out(.065)
def amb_water():
    s = 26; m = Mix(s, .6, .1); water(m, s, .2); drops(m, s, 26, .07, 300, 800); birds(m, s, 7, .025); wind(m, s, .05)
    for at in (5, 12.5, 20): t = T(.7); m.put(at, unit(lp(noise(.7), 500))*np.exp(-t/.12)+.5*np.sin(2*np.pi*130*t)*np.exp(-t/.05), .16, -.4)   # water under a hull
    return m.out(.055)
def amb_temple():
    s = 30; m = Mix(s, 3.2, .5); wind(m, s, .2, 120, 600); wind(m, s, .05, 900, 2200)
    for at in (2, 9.5, 15, 24): [m.put(at+R.uniform(0, 1.6), bell(f, 2.5), .025, R.uniform(-.8, .8)) for f in R.choice([1245, 1480, 1661, 2217, 2489], 3)]
    fire(m, s, .25); return m.out(.05)
def amb_garden_day(): s = 28; m = Mix(s, .8, .2); wind(m, s, .07, 400, 3000); birds(m, s, 24, .06); water(m, s, .05); drops(m, s, 50, .02, 700, 1900); return m.out(.045)
def amb_garden_night(): s = 28; m = Mix(s, 1.2, .2); wind(m, s, .06); crickets(m, s, .035); water(m, s, .035); [m.put(at+k*.7, bird(1900, 2), .07, .6, .8) for at in (7, 21) for k in range(2)]; return m.out(.04)

MUSIC = dict(music_map_day=map_day, music_map_night=map_night, music_tavern=tavern, music_your_room=your_room, music_temple=temple, music_ball_court=court)
PLACES = {f.__name__: f for f in (amb_fire, amb_tavern, amb_forge, amb_baths, amb_market, amb_water, amb_temple, amb_garden_day, amb_garden_night)}
if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True); every = dict(MUSIC, **PLACES)
    for n in sys.argv[2:] or every:
        R = np.random.default_rng(zlib.crc32(n.encode())); x = every[n]()
        with wave.open(out+'/'+n+'.wav', 'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(np.int16(x*32767).tobytes())
        print(n, round(len(x)/SR, 1), 's  rms', round(float(np.sqrt((x**2).mean())), 3), 'peak', round(float(np.abs(x).max()), 2), 'seam', round(float(np.abs(x[0]-x[-1]).max()), 3), flush=True)
