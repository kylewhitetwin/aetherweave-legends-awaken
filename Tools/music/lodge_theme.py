"""Lodge theme "Hearthlight": an original evening piece for the Interact lodge.

Mood reference: the owner's placeholder (gentle, warm, D major, plucked strings over a soft pad,
a borrowed bVII chord for the dusk colour). Nothing is copied from it; melody and arrangement are new.

Run from the repo root:  python3 Tools/music/lodge_theme.py [out.wav]
Writes 44.1 kHz stereo, 32 bars at 76 bpm (~101 s), loop-ready (the reverb tail is wrapped to the start).
"""
import sys
import numpy as np
from scipy.signal import lfilter, fftconvolve, butter

SR = 44100
BPM = 76
BEAT = 60.0 / BPM
BAR = 4 * BEAT
BARS = 32
LEN = int(BARS * BAR * SR)
rng = np.random.default_rng(7)


def hz(m):
    return 440.0 * 2 ** ((m - 69) / 12.0)


def lowpass(x, fc, order=2):
    b, a = butter(order, fc / (SR / 2), 'low')
    return lfilter(b, a, x)


def highpass(x, fc, order=2):
    b, a = butter(order, fc / (SR / 2), 'high')
    return lfilter(b, a, x)


class Track:
    def __init__(self):
        self.L = np.zeros(LEN + SR * 6)
        self.R = np.zeros(LEN + SR * 6)

    def add(self, t, sig, pan=0.0, gain=1.0):
        i = int(t * SR)
        if i < 0:
            sig = sig[-i:]; i = 0
        n = min(len(sig), len(self.L) - i)
        if n <= 0:
            return
        l = np.cos((pan + 1) * np.pi / 4) * gain
        r = np.sin((pan + 1) * np.pi / 4) * gain
        self.L[i:i + n] += sig[:n] * l
        self.R[i:i + n] += sig[:n] * r


# ---------------------------------------------------------------- instruments
def guitar(m, dur=2.6, vel=1.0):
    """Nylon-string pluck (Karplus-Strong through a linear IIR comb)."""
    f = hz(m)
    N = SR / f
    d = int(N)
    n = int(dur * SR)
    burst = np.zeros(n)
    k = d
    burst[:k] = lowpass(rng.standard_normal(k), 2500 + 2500 * vel, 1)
    g = 0.9965 if m < 60 else 0.995
    a = np.zeros(d + 2); a[0] = 1; a[d] = -0.5 * g; a[d + 1] = -0.5 * g
    y = lfilter([1.0], a, burst)
    y = lowpass(y, 3200, 1)
    y += 0.25 * lowpass(y, 260, 1)  # body warmth
    t = np.arange(n) / SR
    y *= np.minimum(1, (dur - t) / 0.15).clip(0, 1)
    return y / (np.abs(y).max() + 1e-9) * vel


def flute(m, dur, vel=1.0):
    """Soft wooden flute / ocarina with delayed vibrato and breath."""
    f = hz(m)
    n = int((dur + 0.25) * SR)
    t = np.arange(n) / SR
    vib = 1 + 0.0045 * np.sin(2 * np.pi * 5.0 * t) * np.clip((t - 0.25) / 0.5, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * vib) / SR
    s = np.sin(ph) + 0.18 * np.sin(2 * ph) + 0.05 * np.sin(3 * ph)
    breath = lowpass(highpass(rng.standard_normal(n), 900), 4000) * 0.05
    s += breath * (0.6 + 0.4 * np.sin(ph))
    att = np.clip(t / 0.09, 0, 1)
    rel = np.clip((dur + 0.25 - t) / 0.25, 0, 1)
    swell = 1 + 0.12 * np.sin(np.pi * np.clip(t / max(dur, 0.1), 0, 1))
    return s * att * rel * swell * 0.5 * vel


def celesta(m, vel=1.0, dur=2.5):
    f = hz(m)
    n = int(dur * SR)
    t = np.arange(n) / SR
    mod = np.sin(2 * np.pi * f * 4 * t) * 1.2 * np.exp(-t * 6)
    s = np.sin(2 * np.pi * f * t + mod) * np.exp(-t * 1.8)
    s += 0.2 * np.sin(2 * np.pi * f * 2 * t) * np.exp(-t * 4)
    return s * np.clip(t / 0.003, 0, 1) * 0.4 * vel


def pad(notes, dur):
    """Warm string pad: detuned saws, heavy lowpass, slow swell."""
    n = int((dur + 1.2) * SR)
    t = np.arange(n) / SR
    s = np.zeros(n)
    for m in notes:
        f = hz(m)
        for det in (-0.003, 0.0, 0.0035):
            ph = (f * (1 + det) * t + rng.random()) % 1.0
            s += 2 * ph - 1
    s = lowpass(s, 1100, 2)
    env = np.clip(t / 0.9, 0, 1) * np.clip((dur + 1.2 - t) / 1.2, 0, 1)
    return s * env / (len(notes) * 3) * 0.55


def bass(m, dur, vel=1.0):
    f = hz(m)
    n = int(dur * SR)
    t = np.arange(n) / SR
    s = np.sin(2 * np.pi * f * t) + 0.3 * np.sin(4 * np.pi * f * t) * np.exp(-t * 3)
    env = np.clip(t / 0.01, 0, 1) * np.exp(-t * 1.1) * np.clip((dur - t) / 0.08, 0, 1)
    return s * env * 0.55 * vel


def shaker(vel=1.0):
    n = int(0.09 * SR)
    t = np.arange(n) / SR
    s = highpass(rng.standard_normal(n), 5000) * np.clip(t / 0.012, 0, 1) * np.exp(-t * 55)
    return s * 0.04 * vel


def handdrum(vel=1.0, f0=150, f1=85):
    n = int(0.5 * SR)
    t = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-t * 28)
    s = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 7)
    s += 0.15 * lowpass(rng.standard_normal(n), 1800) * np.exp(-t * 40)
    return s * 0.35 * vel


# ---------------------------------------------------------------- harmony (bass, voicing)
C = {
    'D':    (50, [57, 62, 66, 69]),
    'A/C#': (49, [57, 61, 64, 69]),
    'Bm':   (47, [54, 59, 62, 66]),
    'F#m':  (42, [54, 57, 61, 66]),
    'G':    (43, [55, 59, 62, 67]),
    'D/F#': (42, [57, 62, 66, 69]),
    'Em7':  (40, [55, 59, 62, 64]),
    'Asus': (45, [57, 62, 64, 69]),
    'A':    (45, [57, 61, 64, 69]),
    'Em':   (40, [55, 59, 64, 67]),
    'C':    (48, [55, 60, 64, 67]),
    'Gm':   (43, [55, 58, 62, 67]),
    'D/A':  (45, [57, 62, 66, 69]),
    'A7':   (45, [55, 61, 64, 69]),
}
A_PROG = ['D', 'A/C#', 'Bm', 'F#m', 'G', 'D/F#', 'Em7', ['Asus', 'A']]
B_PROG = ['G', 'A', 'F#m', 'Bm', 'Em', 'C', 'G', ['Asus', 'A']]
END_PROG = ['D', 'A/C#', 'Bm', 'F#m', 'G', 'Gm', ['D/A', 'A7'], 'D']
PROG = A_PROG + A_PROG + B_PROG + END_PROG

# melody: (midi, beats); 0 = rest. Bars 9-32.
MEL_A = [
    [(78, 2), (76, 1), (74, 1)],
    [(73, 1.5), (76, .5), (69, 2)],
    [(71, 1), (74, 1), (78, 1.5), (76, .5)],
    [(73, 3), (69, 1)],
    [(71, 1), (74, 1), (79, 1.5), (78, .5)],
    [(76, 1), (74, 1), (69, 2)],
    [(67, 1), (71, 1), (74, 1), (76, 1)],
    [(76, 1.5), (73, .5), (69, 2)],
]
MEL_B = [
    [(74, 1), (79, 2), (78, 1)],
    [(76, 3), (73, 1)],
    [(73, 1), (78, 1), (76, 1), (73, 1)],
    [(74, 3), (71, 1)],
    [(71, 1), (74, 1), (79, 1.5), (78, .5)],
    [(76, 2), (72, 2)],
    [(71, 1), (74, 1), (79, 2)],
    [(76, 2), (74, 1), (73, 1)],
]
MEL_END = [
    [(78, 2), (76, 1), (74, 1)],
    [(73, 1.5), (76, .5), (69, 2)],
    [(71, 1), (74, 1), (78, 1.5), (76, .5)],
    [(73, 3), (69, 1)],
    [(71, 1), (74, 1), (79, 1.5), (78, .5)],
    [(76, 1), (74, 1), (70, 2)],
    [(69, 1), (78, 1), (76, 1), (73, 1)],
    [(74, 3), (0, 1)],
]
# celesta counter-line in the intro (bars 5-8) and answering phrases elsewhere
CEL_INTRO = {4: [(86, 0), (85, 1.5), (83, 3)], 5: [(81, 0), (78, 2)], 6: [(79, 0), (81, 1), (83, 2)], 7: [(85, 0), (81, 2)]}


def hum(x=0.008):
    return rng.uniform(-x, x)


def chord_at(bar):
    c = PROG[bar]
    return c if isinstance(c, list) else [c]


def render():
    tr = Track()
    for bar in range(BARS):
        t0 = bar * BAR
        names = chord_at(bar)
        per = 4 / len(names)
        sec = 0 if bar < 8 else 1 if bar < 16 else 2 if bar < 24 else 3
        for ci, name in enumerate(names):
            bs, tones = C[name]
            ct = t0 + ci * per * BEAT
            # pad
            tr.add(ct, pad(tones, per * BEAT), pan=0.0, gain=0.9 if sec else 0.7)
            # fingerpicked guitar: bass, then tones up and down in eighths
            up = tones + [tones[1] + 12]
            pattern = [bs, up[0], up[1], up[2], up[4], up[2], up[1], up[3]]
            steps = int(per * 2)
            for k in range(steps):
                m = pattern[k] if per == 4 else [bs, up[1], up[2], up[3]][k]
                vel = (0.9 if k == 0 else 0.55 + 0.1 * (k % 2 == 0)) * (0.85 if sec == 0 else 1.0)
                tr.add(ct + k * BEAT / 2 + hum(), guitar(m, 2.4, vel) * 0.28, pan=-0.25 + 0.05 * (k % 3))
            # bass from section 2
            if sec >= 1:
                tr.add(ct + hum(0.004), bass(bs - 12 if bs > 45 else bs, per * BEAT), pan=0.0, gain=0.5)
                if per == 4:
                    tr.add(ct + 2 * BEAT + hum(0.004), bass(bs - 12 + 7 if bs > 45 else bs + 7, 2 * BEAT, 0.7), gain=0.5)
        # percussion: soft shaker and hand drum from bar 9, lighter in the last two bars
        if 8 <= bar < BARS - 1:
            soft = 0.6 if sec == 3 and bar >= 29 else 1.0
            for k in range(8):
                tr.add(t0 + k * BEAT / 2 + hum(0.01), shaker((1.0 if k % 2 else 0.6) * soft), pan=0.35)
            tr.add(t0 + hum(0.005), handdrum(0.8 * soft), pan=-0.1)
            tr.add(t0 + 2.5 * BEAT + hum(0.005), handdrum(0.5 * soft, 170, 100), pan=-0.1)
            if sec == 2:
                tr.add(t0 + 3.5 * BEAT + hum(0.005), handdrum(0.35, 190, 120), pan=-0.1)
        # melody
        mel = None
        if 8 <= bar < 16: mel = MEL_A[bar - 8]
        elif 16 <= bar < 24: mel = MEL_B[bar - 16]
        elif bar >= 24: mel = MEL_END[bar - 24]
        if mel:
            b = 0.0
            for m, d in mel:
                if m:
                    vel = 0.95 if b == 0 else 0.85
                    tr.add(t0 + b * BEAT + hum(0.006), flute(m, d * BEAT * 0.97, vel), pan=0.12, gain=0.55)
                    if sec == 2:  # celesta doubles the bridge an octave up, quietly
                        tr.add(t0 + b * BEAT + hum(0.006), celesta(m + 12, 0.5), pan=0.35, gain=0.35)
                b += d
        # intro celesta counter-line
        if bar in CEL_INTRO:
            for m, b in CEL_INTRO[bar]:
                tr.add(t0 + b * BEAT + hum(0.006), celesta(m - 12, 0.8), pan=0.3, gain=0.5)
    return tr


def reverb(L, R, seconds=2.8):
    n = int(seconds * SR)
    t = np.arange(n) / SR
    env = np.exp(-t * 6.9 / seconds)
    irL = lowpass(rng.standard_normal(n), 5000) * env
    irR = lowpass(rng.standard_normal(n), 5000) * env
    for ir in (irL, irR):
        ir[:int(0.02 * SR)] *= np.linspace(0, 1, int(0.02 * SR))
        ir /= np.sqrt((ir ** 2).sum())
    wl = fftconvolve(L, irL)[:len(L)]
    wr = fftconvolve(R, irR)[:len(R)]
    return wl, wr


def main(out):
    tr = render()
    wl, wr = reverb(tr.L, tr.R)
    L = tr.L + 0.35 * wl
    R = tr.R + 0.35 * wr
    # wrap everything past the loop point onto the start so the loop is seamless
    for ch in (L, R):
        tail = ch[LEN:].copy()
        ch[:len(tail)] += tail
    L, R = L[:LEN], R[:LEN]
    st = np.stack([L, R], 1)
    st = highpass(st.T, 35, 2).T
    st /= np.abs(st).max()
    st = np.tanh(st * 1.4) / np.tanh(1.4)  # gentle glue
    st *= 10 ** (-3 / 20) / np.abs(st).max()
    import wave
    with wave.open(out, 'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((st * 32767).astype(np.int16).tobytes())
    print(out, round(LEN / SR, 1), 's')


if __name__ == '__main__':
    main(sys.argv[1] if len(sys.argv) > 1 else 'lodge_hearthlight.wav')
