"""The big moments: victory, defeat, and a hero turning over in a summon (3, 4 and 5 stars). Three sets for Kyle to choose from (2 Jan 2027).
A conch and war drums    B clay flutes and slit drums    C plucked threads and voices
His rule: nothing falls down a scale like a chime. Defeat goes quiet instead. Names: victory, defeat, reveal3, reveal4, reveal5.
moment_sounds.py <outdir> : all fifteen, as <set>_<name>.wav"""
import numpy as np, sys
from scipy.io import wavfile
from scipy.signal import butter, sosfilt, fftconvolve
from status_sounds import SR, T, band, wood
rng = np.random.default_rng(12); N = lambda n: rng.standard_normal(n)
NOTE = {n: i for i, n in enumerate(('C', 'C#', 'D', 'D#', 'E', 'F', 'F#', 'G', 'G#', 'A', 'A#', 'B'))}
def hz(s): return 440 * 2 ** ((NOTE[s[:-1]] + 12 * (int(s[-1]) + 1) - 69) / 12)
class Mix:
    def __init__(s, d): s.m = np.zeros((int(SR * d), 2)); s.w = np.zeros_like(s.m)
    def put(s, a, at, v=1., pan=0., wet=.3):
        i = int(at * SR); a = a[:max(0, len(s.m) - i)]; l, r = np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4); st = np.column_stack([a * l, a * r]) * v * 1.2; s.m[i:i + len(a)] += st; s.w[i:i + len(a)] += st * wet
    def out(s, size=1.3, peak=.30):
        n = int(SR * size * 1.4); t = np.arange(n) / SR; ir = np.column_stack([band(N(n), 180, 5200) * np.exp(-t / (size * .24)) * np.clip(t / .012, 0, 1) for _ in (0, 1)]); ir /= np.sqrt((ir ** 2).sum(0)); w = np.column_stack([fftconvolve(s.w[:, c], ir[:, c])[:len(s.m)] for c in (0, 1)])
        m = s.m + w * .9; m = m * np.clip((len(m) - np.arange(len(m))) / (.35 * SR), 0, 1)[:, None] ** 1.5; k = max(np.sqrt((m[i:i + 8820] ** 2).mean()) for i in range(0, len(m) - 8820, 2205)); return np.tanh(m * peak / k * 1.1) / 1.1
def adsr(d, a, r, curve=1.): t = T(d); return np.clip(t / a, 0, 1) ** curve * np.clip((d - t) / r, 0, 1)
def conch(f, d, v=1., bright=1.):
    """A shell trumpet: the breath first, the note sliding up into its pitch, brighter as it is blown harder."""
    t = T(d); ph = 2 * np.pi * np.cumsum(f * (1 - .06 * np.exp(-t / .045)) * (1 + .004 * np.sin(2 * np.pi * 5.1 * t) * np.clip((t - .25) / .3, 0, 1))) / SR; e = adsr(d, .07, min(.35, d * .5), .8) * (.82 + .18 * np.clip(t / (d * .6), 0, 1)); o = np.zeros(len(t))
    for h in range(1, 13): o += np.sin(h * ph + h * .7) / h ** 1.15 * np.exp(-np.maximum(0, h * f - 900 * bright) / (700 * bright)) * e ** (1 + h * .18)
    return (o * .55 + band(N(len(t)), f * 1.2, min(f * 6, 9000)) * .09 * np.exp(-t / .09) + band(N(len(t)), 500, 2600) * .025 * e) * v
def big(f=58, d=1.1, v=1.): t = T(d); return (np.sin(2 * np.pi * (f * t + f * .9 * .045 * (1 - np.exp(-t / .045)))) * np.exp(-t / .30) + .5 * np.sin(2 * np.pi * f * 1.59 * t) * np.exp(-t / .14) + .35 * np.sin(2 * np.pi * f * 2.9 * t) * np.exp(-t / .06) + .45 * band(N(len(t)), 200, 1500) * np.exp(-t / .018)) * v
def rattle(d, up=True): t = T(d); g = (t / d) ** 2 if up else np.exp(-t / (d * .3)); return band(N(len(t)), 3800, 10500) * g * (.55 + .45 * np.sign(np.sin(2 * np.pi * 19 * t))) * np.clip((d - t) / .03, 0, 1)
def flute(f, d, v=1., trill=0.):
    t = T(d); tr = (1 + trill * (.5 + .5 * np.sign(np.sin(2 * np.pi * 11 * t)))); ph = 2 * np.pi * np.cumsum(f * tr * (1 + .007 * np.sin(2 * np.pi * 5.6 * t) * np.clip((t - .14) / .2, 0, 1)) * (1 - .05 * np.exp(-t / .02))) / SR; e = adsr(d, .03, min(.14, d * .5))
    return (np.sin(ph) + .24 * np.sin(2 * ph) + .12 * np.sin(3 * ph) + .05 * np.sin(4 * ph) + .20 * band(N(len(t)), f * .9, min(f * 2.6, 12000)) + .7 * band(N(len(t)), 1800, 7000) * np.exp(-t / .012)) * e * v * .55
def string(f, d=1.6, v=1., soft=.5):
    """A plucked thread (Karplus-Strong): warm, no bell in it."""
    n = int(SR * d); p = SR / f + .5; L = int(p); x = np.zeros(n + 2); b = band(N(L * 3), 120, 2200 + 5200 * (1 - soft))[L:2 * L]; x[:L] = b / (np.abs(b).max() + 1e-9); fr = p - L; g = .5 ** (1 / (f * d * .30))
    for i in range(L + 1, n): x[i] += g * (.5 * ((1 - fr) * x[i - L] + fr * x[i - L - 1]) + .5 * ((1 - fr) * x[i - L + 1 if L > 1 else i - L] + fr * x[i - L]))
    return x[:n] * np.clip((n - np.arange(n)) / (.05 * SR), 0, 1) * v
def voices(f, d, v=1., a=.25, r=.5, open_=1.):
    """A few low voices on "ah", close together."""
    t = T(d); o = np.zeros(len(t))
    for k in range(5): fk = f * (1 + rng.normal(0, .0035)); ph = 2 * np.pi * np.cumsum(fk * (1 + .006 * np.sin(2 * np.pi * (4.6 + .3 * k) * t + k))) / SR; o += sum(np.sin(h * ph + k * h) * sum(g * np.exp(-((h * fk - c) / w) ** 2) for c, w, g in ((640, 130, 1.), (1080, 150, .6 * open_), (2500, 300, .22 * open_), (fk, 90, .5))) for h in range(1, 20) if h * fk < 5200)
    return (o * .22 + band(N(len(t)), 700, 3500) * .012) * adsr(d, a, r, 1.2) * v
# ---------------------------------------------------------------- A: conch and war drums
def A_victory():
    m = Mix(3.6); [m.put(big(62), at, v) for at, v in ((0, .9), (.19, .5), (.38, .7), (.57, 1.), (1.30, .8), (1.47, .6), (1.64, 1.1))]; m.put(rattle(.5), .10, .10)
    for n, at, d in (('D3', 0, .22), ('D3', .19, .18), ('A3', .38, .2), ('D4', .57, 1.0), ('F#4', 1.64, 1.3)): m.put(conch(hz(n), d, 1, 1.5), at, .62, -.25)
    for n, p in (('D3', -.5), ('A3', .5), ('D4', 0)): m.put(conch(hz(n), 1.45, 1, 1.1), 1.64, .38, p)
    m.put(rattle(.9, False), 1.64, .16); return m.out()
def A_defeat():
    m = Mix(4.0); [m.put(big(50, 1.4), at, v) for at, v in ((0, 1.), (.95, .62), (2.05, .34))]; m.put(conch(hz('D3'), 2.1, 1, .55), .10, .55, -.2); m.put(conch(hz('A2'), 2.3, 1, .5), .14, .5, .25); t = T(3.2); m.put(band(N(len(t)), 250, 900) * np.sin(np.pi * t / 3.2) ** 2, .5, .10); return m.out(1.7, .24)
def A_reveal(s):
    m = Mix((1.2, 1.9, 3.0)[s - 3]); m.put(big(72), 0, .8)
    if s == 3: m.put(conch(hz('D4'), .42, 1, 1.1), .02, .45)
    if s == 4: m.put(conch(hz('D4'), .20, 1, 1.3), .02, .5); m.put(big(72), .20, .8); m.put(conch(hz('A4'), .75, 1, 1.3), .20, .5); m.put(conch(hz('D4'), .75), .20, .3, .3); m.put(rattle(.5, False), .20, .12)
    if s == 5:
        m.put(big(54, 1.4), 0, 1.1); [m.put(conch(hz(n), d, 1, 1.6), at, .52) for n, at, d in (('D4', .02, .16), ('A4', .17, .16), ('D5', .32, 1.5))]; [m.put(conch(hz(n), 1.55, 1, 1.2), .32, .34, p) for n, p in (('D3', -.5), ('A3', .5), ('F#4', .1))]; m.put(big(54, 1.4), .32, 1.2); m.put(rattle(1.1, False), .32, .2); [m.put(big(84, .5), .95 + .11 * i, .3 + .06 * i) for i in range(4)]; m.put(big(54, 1.2), 1.39, .9)
    return m.out(1.3, (.20, .25, .30)[s - 3])
# ---------------------------------------------------------------- B: clay flutes and slit drums
def B_victory():
    m = Mix(3.3); line = (('G4', 0, .15), ('A4', .15, .15), ('B4', .30, .15), ('D5', .45, .28), ('B4', .75, .15), ('D5', .90, .15), ('G5', 1.05, 1.15))
    for n, at, d in line: m.put(flute(hz(n), d + .05), at, .6, -.15); m.put(wood(hz(n) / 2), at, .42, .3)
    for n, at, d in (('D5', .45, .28), ('B4', 1.05, 1.1), ('D5', 1.05, 1.1)): m.put(flute(hz(n), d), at, .3, .35)
    [m.put(big(80, .5), at, v) for at, v in ((0, .6), (.45, .6), (.75, .4), (1.05, 1.))]; m.put(rattle(.40), .65, .16); m.put(rattle(.8, False), 1.05, .22); [m.put(wood(hz(n) / 2), 1.35 + .1 * i, .3 + .05 * i, .3) for i, n in enumerate(('D4', 'G4', 'D4', 'G4'))]; m.put(big(80, .6), 1.75, .7); return m.out(1.0)
def B_defeat():
    m = Mix(3.6); m.put(flute(hz('E4'), .85), .05, .5, -.1); m.put(flute(hz('E4'), 1.5), 1.05, .36, -.1); m.put(flute(hz('B3'), 1.5), 1.07, .30, .3); [m.put(wood(hz('E3')), at, v, .2) for at, v in ((0, .7), (1.02, .45), (2.1, .25))]; m.put(big(56, 1.2), 0, .6); m.put(big(56, 1.2), 1.02, .35); return m.out(1.6, .21)
def B_reveal(s):
    m = Mix((1.0, 1.6, 2.7)[s - 3]); seq = {3: ('G4', 'D5'), 4: ('G4', 'B4', 'D5', 'G5'), 5: ('D4', 'G4', 'B4', 'D5', 'G5', 'B5', 'D6')}[s]; st = .075 if s < 5 else .062
    for i, n in enumerate(seq): end = i == len(seq) - 1; m.put(wood(hz(n) / 2), i * st, .5, -.3 + .1 * i); m.put(flute(hz(n), ((.3, .6, 1.2)[s - 3]) if end else st + .03, 1, 0), i * st, .55, .1)
    at = (len(seq) - 1) * st; m.put(big(84, .6), 0 if s == 3 else at, .6)
    if s >= 4: m.put(rattle(.5, False), at, .18); m.put(flute(hz('B4' if s == 4 else 'G5'), .6 if s == 4 else 1.2), at, .3, .4)
    if s == 5: m.put(big(58, 1.3), at, 1.2); m.put(flute(hz('B5'), .9, 1), at, .25, -.5); [m.put(wood(hz(n) / 2), at + .28 + .085 * i, .4, .4 - .15 * i) for i, n in enumerate(('G4', 'B4', 'D5', 'G5', 'B5', 'D6'))]; m.put(big(80, .6), at + .80, .8); m.put(rattle(.7, False), at + .80, .2)
    return m.out(.9, (.18, .23, .29)[s - 3])
# ---------------------------------------------------------------- C: plucked threads and voices
def C_victory():
    m = Mix(4.0); [m.put(string(hz(n), 2.0, 1, .35), .07 * i, .7, -.5 + .14 * i) for i, n in enumerate(('D3', 'A3', 'D4', 'F#4', 'A4', 'D5'))]; m.put(big(56, 1.3), .42, 1.); [m.put(voices(hz(n), 2.5, 1, .30, .9), .42, .55, p) for n, p in (('D3', -.3), ('A3', .3), ('D4', 0), ('F#4', .15))]
    [m.put(string(hz(n), 1.8, 1, .25), 1.25 + .085 * i, .5, .5 - .14 * i) for i, n in enumerate(('A4', 'D5', 'F#5', 'A5'))]; m.put(big(56, 1.2), 1.59, .7); m.put(rattle(.8), .0, .05); return m.out(1.7)
def C_defeat():   # one pluck only: a second one at 1.5 s made it sound as if it played twice (Kyle, 2 Jan)
    m = Mix(3.8); [m.put(string(hz(n), 3.0, 1, .8), at, .6, p) for n, at, p in (('D3', 0, -.3), ('A2', .03, .3))]; [m.put(voices(hz(n), 3.1, 1, .55, 1.9, .35), .12, .5, p) for n, p in (('D3', -.3), ('A2', .3), ('F3', 0))]; m.put(big(48, 1.5), 0, .55); return m.out(1.8, .22)
def C_reveal(s):
    m = Mix((1.4, 2.1, 3.3)[s - 3]); seq = {3: ('A4', 'D5'), 4: ('D4', 'A4', 'D5', 'F#5'), 5: ('D3', 'A3', 'D4', 'F#4', 'A4', 'D5', 'F#5', 'A5')}[s]; st = (.08, .07, .05)[s - 3]
    [m.put(string(hz(n), 1.6, 1, .3), i * st, .65, -.5 + i / len(seq)) for i, n in enumerate(seq)]; at = (len(seq) - 1) * st
    if s >= 4: m.put(big(62, 1.1), at, .6 if s == 4 else 1.15); [m.put(voices(hz(n), (1.2, 2.4)[s - 4], 1, .10, .7), at, .42 if s == 4 else .6, p) for n, p in ((('D4', -.2), ('A4', .2)) if s == 4 else (('D3', -.4), ('A3', .4), ('D4', -.1), ('F#4', .2), ('A4', 0)))]
    if s == 5: m.put(rattle(.35), .0, .12); [m.put(string(hz(n), 1.5, 1, .2), at + .45 + .07 * i, .42, .6 - .2 * i) for i, n in enumerate(('D5', 'F#5', 'A5', 'D6'))]
    return m.out(1.6, (.17, .22, .29)[s - 3])
if __name__ == '__main__':
    d = sys.argv[1]
    for k in 'ABC':
        for n, f in (('victory', globals()[k + '_victory']), ('defeat', globals()[k + '_defeat'])) + tuple(('reveal%d' % s, (lambda s=s, k=k: globals()[k + '_reveal'](s))) for s in (3, 4, 5)): wavfile.write('%s/%s_%s.wav' % (d, k, n), SR, np.int16(f() * 32767))
