"""Ultimate-video whoosh (the game uses B, the longer and deeper one, as Audio/SFX/sfx_whoosh.wav). Samples: filtered noise sweeping up in pitch, panned left to right, with a soft low thump."""
import numpy as np, wave
from scipy.signal import butter, sosfilt

SR = 44100
rng = np.random.default_rng(7)

def bandpass_sweep(noise, f0, f1, n, q=2.0, bands=28):
    """Noise through a bank of fixed band-pass filters; each band's gain follows a moving centre from f0 to f1,
    so the sweep is smooth (no filter switching, no clicks)."""
    freqs = np.geomspace(80, 12000, bands)
    t = np.arange(n) / n
    centre = np.log(f0 * (f1 / f0) ** (t ** 1.6))
    out = np.zeros(n)
    for fc in freqs:
        lo, hi = fc / 1.25, min(fc * 1.25, SR / 2 * 0.98)
        sos = butter(2, [lo / (SR / 2), hi / (SR / 2)], btype="band", output="sos")
        band = sosfilt(sos, noise[:n])
        w = np.exp(-((np.log(fc) - centre) ** 2) / (2 * 0.45 ** 2))
        out += band * w
    return out

def whoosh(dur=0.65, f0=250, f1=5200, thump=True, shimmer=False, sub=1.0):
    n = int(SR * dur)
    t = np.arange(n) / SR
    noise = rng.standard_normal(n + 4096)[4096:]
    body = bandpass_sweep(rng.standard_normal(n + 4096), f0, f1, n + 4096)[4096:]
    # swell: grows, peaks near the end, cuts off quickly (the video takes over)
    env = (t / dur) ** 2.2 * np.clip((dur - t) / 0.07, 0, 1)
    sig = body * env
    sig /= np.max(np.abs(sig)) + 1e-9
    if shimmer:
        sh = np.sin(2 * np.pi * (900 + 2600 * (t / dur) ** 2) * t) * 0.18 * env
        sig = sig + sh
    left = sig.copy(); right = sig.copy()
    # pan left to right as it rises
    pan = np.clip(t / dur, 0, 1)
    left *= np.cos(pan * np.pi / 2) * 1.2
    right *= np.sin(pan * np.pi / 2) * 1.2
    tail = int(SR * 0.45)
    L = np.concatenate([left, np.zeros(tail)]); R = np.concatenate([right, np.zeros(tail)])
    if thump:
        tt = np.arange(tail + int(SR * 0.05)) / SR
        f = 90 * np.exp(-tt * 9) + 42
        ph = 2 * np.pi * np.cumsum(f) / SR
        th = np.sin(ph) * np.exp(-tt * 7) * 0.9 * sub
        start = n - int(SR * 0.05)
        L[start:start + len(th)] += th; R[start:start + len(th)] += th
    st = np.stack([L, R], 1)
    st /= np.max(np.abs(st)) / 0.89
    # 5 ms fade in, no clicks
    k = int(SR * 0.005); st[:k] *= np.linspace(0, 1, k)[:, None]
    return st

def save(path, st):
    data = (st * 32767).astype(np.int16)
    with wave.open(path, "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(data.tobytes())

save("/tmp/sfx/Whoosh A - airy rise and thump.wav", whoosh())
save("/tmp/sfx/Whoosh B - longer, deeper.wav", whoosh(dur=0.9, f0=160, f1=3800, sub=1.3))
save("/tmp/sfx/Whoosh C - bright with shimmer.wav", whoosh(dur=0.6, f0=400, f1=7000, shimmer=True, sub=0.6))
