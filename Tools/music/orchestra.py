"""A small orchestra of real recorded instruments for the game's music.

Samples: VSCO 2 Community Edition and VCSL (Versilian Studios), both public domain (CC0), so the music
made with them is free to ship and sell. They are not in git. To fetch them, clone into $AW_SAMPLES
(default /tmp/smp):  github.com/sgossner/VSCO-2-CE  and  github.com/sgossner/VCSL
Needs numpy, scipy, soundfile.
"""
import os, re, glob
import numpy as np
import soundfile as sf
from scipy.signal import fftconvolve, butter, sosfilt, resample_poly

SR = 44100
ROOT = os.environ.get('AW_SAMPLES', '/tmp/smp')
VS, VC = ROOT + '/VSCO-2-CE/', ROOT + '/VCSL/'
PC = {'C': 0, 'C#': 1, 'D': 2, 'D#': 3, 'E': 4, 'F': 5, 'F#': 6, 'G': 7, 'G#': 8, 'A': 9, 'A#': 10, 'B': 11,
      'Db': 1, 'Eb': 3, 'Gb': 6, 'Ab': 8, 'Bb': 10}
rng = np.random.default_rng(11)


def n(name):
    """'D5' -> midi 74 (C4 = 60)."""
    m = re.match(r'([A-G][#b]?)(-?\d)$', name)
    return PC[m.group(1)] + 12 * (int(m.group(2)) + 1)


def load(path):
    x, sr = sf.read(path, dtype='float32', always_2d=True)
    if x.shape[1] == 1: x = np.repeat(x, 2, 1)
    x = x[:, :2]
    if sr != SR:
        g = np.gcd(sr, SR); x = resample_poly(x, SR // g, sr // g, axis=0).astype('float32')
    e = np.abs(x).max(1); pk = e.max() + 1e-9
    i = max(0, int(np.argmax(e > 0.03 * pk)) - int(0.004 * SR))
    return x[i:] / pk


def pitch(x):
    """Midi pitch (float) of a steady note, by autocorrelation; None if unclear."""
    m = x.mean(1); a = int(min(0.35 * SR, len(m) * 0.25)); s = m[a:a + 8192]
    if len(s) < 8192: s = m[:8192]
    if len(s) < 4096: return None
    s = s - s.mean(); s = s * np.hanning(len(s)); N = len(s)
    r = np.fft.irfft(np.abs(np.fft.rfft(s, 4 * N)) ** 2)[:N]
    w = np.hanning(N); rw = np.fft.irfft(np.abs(np.fft.rfft(w, 4 * N)) ** 2)[:N]
    r = r / (rw + 1e-6 * rw[0]); r /= r[0] + 1e-12
    lo, hi = SR // 2500, SR // 30
    seg = r[lo:hi]; top = seg.max()
    for k in range(1, len(seg) - 1):
        if seg[k] > 0.9 * top and seg[k] >= seg[k - 1] and seg[k] >= seg[k + 1]:
            y0, y1, y2 = seg[k - 1:k + 2]; d = 0.5 * (y0 - y2) / (y0 - 2 * y1 + y2 + 1e-12)
            return 69 + 12 * np.log2(SR / (lo + k + d) / 440) if top > 0.5 else None
    return None


class Inst:
    """kind: 'sus' (held, loops when a note is longer than the recording) or 'hit' (rings out)."""
    def __init__(s, folder, pat='*.wav', kind='sus', lead=0.0, rel=0.25, note_re=r'_([A-G]#?)(\d)[_.]', shift=None, debug=None, peak=False, fine=False):
        s.kind, s.lead, s.rel = kind, lead, rel
        raw = {}
        for f in sorted(glob.glob(glob.escape(folder) + '/' + pat)):
            b = os.path.basename(f); m = re.search(note_re, b)
            if not m: continue
            v = re.search(r'_vl?(\d)', b); vl = int(v.group(1)) if v else {'pp': 1, 'p': 1, 'mp': 2, 'mf': 2, 'f': 3, 'ff': 3}.get((re.search(r'_(pp|p|mp|mf|ff|f)\d?\.', b) or [0, 'mf'])[1], 2)
            raw.setdefault((PC[m.group(1)] + 12 * (int(m.group(2)) + 1), vl), []).append(load(f))
        det = []
        for (k, vl), xs in raw.items():
            p = pitch(xs[0])
            if p is not None: det.append(p - k)
        # whole-library octave naming differs (C3 or C4 for middle C)
        s.oct = shift if shift is not None else 12 * int(round(np.median(det) / 12)) if det else 0
        s.z = {}
        for (k, vl), xs in raw.items():
            out = []
            for x in xs:
                p = pitch(x); c = 0.0
                if peak:   # tuned by its strongest partial; a take named for the wrong note is left out
                    q = x[2000:2000 + SR].mean(1); F = np.abs(np.fft.rfft(q * np.hanning(len(q)), 2 ** 18)); c = 69 + 12 * np.log2(np.argmax(F) * SR / 2 ** 18 / 440) - k - s.oct
                    if abs(c) > 1: continue
                elif p is not None:
                    c = (p - k - s.oct); c = c - 12 * round(c / 12)
                    if abs(c) > 0.45: c = 0.0
                if fine:   # tuned by its own lowest partial, for recordings the first method reads a little off
                    q = x[3000:3000 + SR].mean(1); F = np.abs(np.fft.rfft(q * np.hanning(len(q)), 2 ** 18)); fr = np.fft.rfftfreq(2 ** 18, 1 / SR)
                    f0 = 440 * 2 ** ((k + s.oct - 69) / 12); w = np.abs(fr - f0) < f0 * .035
                    if F[w].max() > .3 * F.max(): c = 12 * np.log2(fr[w][F[w].argmax()] / f0)
                if kind == 'sus':
                    a, b2 = int(len(x) * .2), int(len(x) * .7); r = np.sqrt((x[a:b2] ** 2).mean()) + 1e-6
                else:
                    r = np.sqrt((x[:int(.25 * SR)] ** 2).mean()) + 1e-6
                out.append((x * (0.12 / r), k + s.oct + c))
            if out: s.z.setdefault(k + s.oct, {})[vl] = out
        s.keys = sorted(s.z); s.rr = 0
        if debug: print(debug, 'octave', s.oct, 'range', s.keys[0], s.keys[-1], 'zones', len(s.keys), 'layers', sorted({v for z in s.z.values() for v in z}))

    def note(s, m, dur, vel=0.7, legato=False, att=None, bright=None):
        k = min(s.keys, key=lambda q: abs(q - m) + (0.1 if q > m else 0)); ly = sorted(s.z[k]); s.rr += 1
        v = ly[min(len(ly) - 1, int(vel * len(ly)))]; takes = s.z[k][v]; x, p = takes[s.rr % len(takes)]
        ratio = 2 ** ((m - p) / 12)
        if s.kind == 'hit':
            N = min(int(len(x) / ratio) - 2, int((dur + s.rel * 4) * SR))
        else:
            N = int((dur + s.rel) * SR)
        start = int(0.09 * SR) if legato and s.kind == 'sus' else 0
        need = int(N * ratio) + 4 + start
        if need > len(x) and s.kind == 'sus':
            a, b = int(len(x) * .3), int(len(x) * .82); xf = min(int(.35 * SR), (b - a) // 2)
            body = x[:b].copy(); w = np.linspace(0, 1, xf)[:, None]
            while len(body) < need:
                seg = x[a:b]; body[-xf:] = body[-xf:] * np.cos(w * np.pi / 2) + seg[:xf] * np.sin(w * np.pi / 2)
                body = np.concatenate([body, seg[xf:]])
            x = body
        t = start + np.arange(N) * ratio; t = t[t < len(x) - 2]; i = t.astype(int); f = (t - i)[:, None].astype('float32')
        y = x[i] * (1 - f) + x[i + 1] * f
        N = len(y); a = int((att if att is not None else (0.06 if legato else 0.004)) * SR)
        if a > 1: y[:a] *= (np.sin(np.linspace(0, np.pi / 2, a)) ** 2)[:, None][:N]
        r = min(N, int(s.rel * (4 if s.kind == 'hit' else 1) * SR))
        y[-r:] *= (np.cos(np.linspace(0, np.pi / 2, r)) ** 2)[:, None]
        g = vel ** 1.3
        if bright is None and s.kind == 'sus': bright = 3000 + 13000 * vel
        if bright: y = sosfilt(butter(1, min(bright, 18000) / (SR / 2), output='sos'), y, axis=0)
        return y * g


class Hits:
    """Drums: every file matching the patterns is one take."""
    def __init__(s, *pats, gain=1.0):
        s.x = [load(f) for p in pats for f in sorted(glob.glob(p))]; assert s.x, pats
        s.g = gain; s.i = 0
    def hit(s, vel=.8, tune=0.0, dur=None):
        x = s.x[s.i % len(s.x)]; s.i += 1; r = 2 ** (tune / 12); t = np.arange(int(len(x) / r) - 2) * r
        i = t.astype(int); f = (t - i)[:, None]; y = x[i] * (1 - f) + x[i + 1] * f
        if dur: k = int(dur * SR); y = y[:k]; q = min(len(y), k // 2); y[-q:] *= np.linspace(1, 0, q)[:, None] ** 2
        return sosfilt(butter(1, (1200 + 12000 * vel) / (SR / 2), output='sos'), y, axis=0) * vel ** 1.4 * s.g


class Choir:
    """A soft choir from FluidR3 GM's voices (gleitz/midi-js-soundfonts, CC BY 3.0: it must be credited), unpacked to $AW_SAMPLES/choir.
    Each note is sung by several 'singers': neighbouring recordings tuned to the same pitch, each with its own start, drift and place."""
    def __init__(s, kind):
        s.z = {}
        for f in glob.glob(ROOT + '/choir/%s/v_*.ogg' % kind):
            k = n(os.path.basename(f)[2:-4])
            if 50 <= k <= 88:
                x = load(f); p = pitch(x); c = (p - k) if p is not None and abs(p - k) < .5 else 0.
                a = x[int(.5 * SR):int(2.4 * SR)]; s.z[k] = (x * (.12 / np.sqrt((a ** 2).mean())), k + c)
        assert len(s.z) > 20, kind
    def note(s, m, dur, vel=.5, singers=(-3, -2, 1, 2, 4), att=1.2, rel=1.6):
        N = int((dur + rel) * SR); out = np.zeros((N, 2)); T = np.arange(N) / SR
        for j, o in enumerate(singers):
            x, p = s.z[min(max(m + o, 51), 88)]
            cents = rng.normal(0, 5) + rng.uniform(3, 7) * np.sin(2 * np.pi * (rng.uniform(4.3, 5.4) * T + rng.random())) * np.minimum(1, T / 1.5) + 4 * np.sin(2 * np.pi * (rng.uniform(.1, .25) * T + rng.random()))
            pos = np.cumsum(2 ** ((m - p + cents / 100) / 12)); A, B = int(.55 * SR), int(2.55 * SR); L = B - A; xf = int(.7 * SR)
            # loop the steady middle with a long crossfade, from a different place for each singer
            loop = x[A:B].copy(); w = np.linspace(0, 1, xf)[:, None]; loop[:xf] = loop[:xf] * np.sin(w * np.pi / 2) + x[B:B + xf][:xf] * np.cos(w * np.pi / 2) if len(x) >= B + xf else loop[:xf]
            q = (pos + rng.integers(0, L)) % (L - 1); i = q.astype(int); f = (q - i)[:, None]; y = loop[i] * (1 - f) + loop[np.minimum(i + 1, L - 1)] * f
            d = rng.uniform(0, .25); e = np.clip((T - d) / att, 0, 1); e = np.sin(e * np.pi / 2) ** 2
            pan = (j / (len(singers) - 1) * 2 - 1) * .8; mono = y.mean(1) * e
            out[:, 0] += mono * np.cos((pan + 1) * np.pi / 4); out[:, 1] += mono * np.sin((pan + 1) * np.pi / 4)
        r = int(rel * SR); out[-r:] *= (np.cos(np.linspace(0, np.pi / 2, r)) ** 2)[:, None]
        out = sosfilt(butter(1, 1800 + 5000 * vel, fs=SR, output='sos'), out, axis=0)
        return out / np.sqrt(len(singers)) * vel ** 1.3


def hall(rt=2.4, pre=.022, seed=3):
    r = np.random.default_rng(seed); N = int(rt * 1.3 * SR); t = np.arange(N) / SR; out = np.zeros((N, 2))
    for lo, hi, k in ((120, 500, 1.1), (500, 2000, 1.0), (2000, 5000, .7), (5000, 11000, .4)):
        nz = sosfilt(butter(2, [lo / (SR / 2), hi / (SR / 2)], 'band', output='sos'), r.standard_normal((N, 2)), axis=0)
        out += nz * (10 ** (-3 * t / (rt * k)))[:, None]
    out *= np.minimum(1, t / .03)[:, None]
    for d, g in ((.011, .5), (.019, .4), (.027, .35), (.041, .25)):
        for c in (0, 1): out[int((d + .003 * c) * SR), c] += g * 3
    out = np.concatenate([np.zeros((int(pre * SR), 2)), out]); return out / np.sqrt((out ** 2).sum(0)).mean()


class Mix:
    def __init__(s, length, tail=7.0):
        s.len = int(length * SR); N = s.len + int(tail * SR); s.dry = np.zeros((N, 2)); s.wet = np.zeros((N, 2)); s.stems = {}
    def put(s, t, y, gain=1., pan=0., send=.35, lead=0., who=None):
        i = int((t - lead) * SR)
        if i < 0: i += s.len   # before the start: it belongs to the end of the loop
        k = min(len(y), len(s.dry) - i); y = y[:k] * gain
        g = np.array([np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)]) * 1.414
        y = y * g; s.dry[i:i + k] += y; s.wet[i:i + k] += y * send
        if who: s.stems[who] = s.stems.get(who, 0) + float((y ** 2).sum())
    def master(s, rt=2.4, target=-17.0, drive=1.0, low=.5, air=.9, gain=None):
        w = np.stack([fftconvolve(s.wet[:, c], hall(rt)[:, c]) for c in (0, 1)], 1)[:len(s.dry)]
        w = sosfilt(butter(2, 180 / (SR / 2), 'high', output='sos'), w, axis=0)
        x = s.dry + w; out = x[:s.len].copy(); t = x[s.len:]; out[:len(t)] += t   # tail wraps to the start
        out = np.concatenate([out[-SR:], out]); out = sosfilt(butter(2, 32 / (SR / 2), 'high', output='sos'), out, axis=0)
        # a little warmth below 110 Hz and air above 3.5 kHz
        out = out + low * sosfilt(butter(1, 110 / (SR / 2), output='sos'), out, axis=0) + air * sosfilt(butter(1, 3500 / (SR / 2), 'high', output='sos'), out, axis=0)
        if gain is not None: return (out[SR:] * gain).clip(-.97, .97)   # a layer that must sit exactly on another: same path, fixed level, no level riding
        # gentle glue: slow level riding, 2:1 above the knee
        e = np.sqrt(sosfilt(butter(1, 3 / (SR / 2), output='sos'), (out ** 2).mean(1)).clip(1e-9)); ref = np.percentile(e, 70)
        out *= (np.maximum(1, e / ref) ** -.45)[:, None]; out = out[SR:]
        rms = np.sqrt((out ** 2).mean()); s.gain = 10 ** (target / 20) / rms; out *= s.gain
        return np.tanh(out * drive) / drive * .97
