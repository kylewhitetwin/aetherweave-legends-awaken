"""Four battle/UI sounds that shipped as silent placeholders (found by the 23 Dec bug check): coin, heal, shield, weak.
Synthesised here, 44.1 kHz 16-bit stereo like the other SFX.  Run from the repo root:  python3 Tools/audio/fill_sfx.py"""
import numpy as np, wave

SR = 44100
OUT = 'Assets/Aetherweave/Audio/SFX/'
rng = np.random.default_rng(23)


def t_(d): return np.arange(int(d * SR)) / SR


def tone(f, d, decay, harm=(1.0,), detune=0.0):
    t = t_(d); s = np.zeros_like(t)
    for k, a in enumerate(harm):
        s += a * np.sin(2 * np.pi * f * (k + 1) * (1 + detune * k) * t)
    return s * np.exp(-t / decay) * np.minimum(1, t / 0.004)


def place(buf, at, x):
    i = int(at * SR); n = min(len(x), len(buf) - i)
    buf[i:i + n] += x[:n]


def lowpass(x, a):
    y = np.empty_like(x); acc = 0.0
    for i in range(len(x)): acc += a * (x[i] - acc); y[i] = acc
    return y


def write(x, name, peak, width=0.0):
    x = x / max(1e-9, np.abs(x).max()) * peak
    n = int(0.008 * SR); x[-n:] *= np.linspace(1, 0, n)
    d = int(0.011 * SR * width)
    L = x; R = np.concatenate([np.zeros(d), x[:len(x) - d]]) if d else x
    st = (np.stack([L, R], 1) * 32767).astype(np.int16)
    w = wave.open(OUT + name, 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(st.tobytes()); w.close()


# coin: two bright metallic pings a fifth apart
b = np.zeros(int(0.55 * SR))
place(b, 0.0, tone(1975, 0.5, 0.09, (1, 0.35, 0.2, 0.12), 0.012))
place(b, 0.07, tone(2637, 0.45, 0.12, (1, 0.3, 0.15), 0.01))
write(b, 'sfx_coin.wav', 0.6, 0.4)

# heal: a soft rising shimmer of bell partials with a gentle swell
d = 0.9; b = np.zeros(int(d * SR))
for k, f in enumerate([523.25, 659.25, 783.99, 1046.5, 1318.5]):
    place(b, k * 0.07, 0.6 * tone(f, d - k * 0.07, 0.35, (1, 0.25)))
sw = np.sin(np.pi * np.minimum(1, t_(d) / d)) ** 0.5
b *= sw
write(b, 'sfx_heal.wav', 0.5, 0.6)

# shield: a hollow metallic clang over a short low thump
d = 0.7; b = np.zeros(int(d * SR))
place(b, 0.0, tone(330, d, 0.22, (1, 0.6, 0.45, 0.3, 0.2), 0.035))
place(b, 0.0, 1.4 * tone(95, 0.25, 0.06))
nz = rng.standard_normal(int(0.05 * SR)) * np.exp(-t_(0.05) / 0.01)
place(b, 0.0, 0.5 * nz)
write(b, 'sfx_shield.wav', 0.6, 0.3)

# weak (a weakness hit): a sharp crack, then a falling, slightly sour two-note sting
d = 0.6; b = np.zeros(int(d * SR))
nz = rng.standard_normal(int(0.08 * SR)) * np.exp(-t_(0.08) / 0.015)
place(b, 0.0, 0.9 * nz)
t = t_(0.5); f = 880 * np.exp(-t * 1.6)
sweep = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.16)
place(b, 0.01, 0.7 * sweep)
place(b, 0.03, 0.35 * tone(932.3, 0.45, 0.14, (1, 0.3)))
write(b, 'sfx_weak.wav', 0.65, 0.3)
print('wrote coin, heal, shield, weak')
