"""3D Lodge sounds: footsteps (stone, wood) and seamless ambience loops (market, canal, temple, courtyard day/night).
Writes Assets/Aetherweave/Resources/Audio/Lodge3D/*.wav. Run from the project root: python3 Tools/audio/lodge3d_sounds.py"""
import numpy as np, scipy.signal as sg, scipy.io.wavfile as wf, os
sr = 44100
OUT = 'Assets/Aetherweave/Resources/Audio/Lodge3D'
rng = np.random.default_rng(7)
def bp(x, lo, hi, o=2): b, a = sg.butter(o, [lo/(sr/2), hi/(sr/2)], 'band'); return sg.lfilter(b, a, x)
def lp(x, f, o=2): b, a = sg.butter(o, f/(sr/2)); return sg.lfilter(b, a, x)
def env(n, att, dec): t = np.arange(n)/sr; return np.minimum(t/att, 1)*np.exp(-t/dec)
def write(name, x, peak=0.6):
    x = x - np.mean(x); x = x/np.max(np.abs(x))*peak
    wf.write(os.path.join(OUT, name), sr, (x*32767).astype(np.int16))

# footsteps: one step each (the game varies the pitch)
n = int(0.3*sr); t = np.arange(n)/sr
stone = bp(rng.standard_normal(n), 300, 1800)*env(n, 0.004, 0.035)*0.5 + np.sin(2*np.pi*95*t)*env(n, 0.002, 0.03)*0.5
stone += bp(rng.standard_normal(n), 2500, 6000)*env(n, 0.02, 0.05)*0.08*np.clip((t-0.03)/0.02, 0, 1)
fo = int(0.03*sr); stone[-fo:] *= np.linspace(1, 0, fo)
write('step_stone.wav', stone, 0.7)
wood = np.sin(2*np.pi*180*t)*env(n, 0.002, 0.06)*0.6 + np.sin(2*np.pi*410*t)*env(n, 0.001, 0.03)*0.3 + bp(rng.standard_normal(n), 600, 2600)*env(n, 0.002, 0.02)*0.35
wood[-fo:] *= np.linspace(1, 0, fo)
write('step_wood.wav', wood, 0.7)

def loop(make, seconds=16, xf=2.0):
    """Makes seconds + xf of sound and folds the tail over the head, so the loop has no seam."""
    total = int((seconds + xf)*sr); x = make(total)
    k = int(xf*sr); ramp = np.linspace(0, 1, k)
    head = x[:k]*ramp + x[-k:]*(1-ramp)
    return np.concatenate([head, x[k:-k]])

def market(n):
    out = np.zeros(n)
    for v in range(28):
        f1 = rng.uniform(350, 800); f2 = rng.uniform(1000, 2200); amp = rng.uniform(0.3, 1)*(0.4 if v > 9 else 1)
        s = np.zeros(n); i = int(rng.uniform(0, 1)*sr)
        while i < n:
            L = int(rng.uniform(0.08, 0.22)*sr)
            if i+L > n: break
            s[i:i+L] += rng.standard_normal(L)*np.hanning(L)
            i += L + int(rng.uniform(0.02, 0.18)*sr if rng.random() < 0.85 else rng.uniform(0.6, 1.8)*sr)
        out += (bp(s, f1*0.8, f1*1.25) + 0.6*bp(s, f2*0.85, f2*1.15))*amp
    out = lp(out, 2600)
    for k in range(12):
        i = int(rng.uniform(0.3, n/sr-0.5)*sr); L = int(0.4*sr); tt = np.arange(L)/sr
        out[i:i+L] += np.sin(2*np.pi*rng.uniform(1800, 3200)*tt)*np.exp(-tt*18)*np.max(np.abs(out))*0.15
    return out

def canal(n):
    t = np.arange(n)/sr
    lap = bp(rng.standard_normal(n), 150, 900)*(0.5+0.5*np.maximum(0, np.sin(2*np.pi*0.35*t+np.sin(2*np.pi*0.11*t)*2)))**2
    out = lap + bp(rng.standard_normal(n), 2500, 7000)*0.15*(0.5+0.5*np.sin(2*np.pi*0.35*t+0.6))**3
    for k in range(9):
        i = int(rng.uniform(0.3, n/sr-0.3)*sr); L = int(0.15*sr); tt = np.arange(L)/sr
        f = np.linspace(900, 1600, L)*rng.uniform(0.8, 1.3)
        out[i:i+L] += np.sin(2*np.pi*np.cumsum(f)/sr)*np.exp(-tt*35)*0.5*np.max(np.abs(lap))
    return out

def temple(n):
    t = np.arange(n)/sr
    wind = bp(rng.standard_normal(n), 300, 1800, 1)*(0.35+0.65*(0.5+0.5*np.sin(2*np.pi*0.07*t+np.sin(2*np.pi*0.03*t)*3)))
    wind += bp(rng.standard_normal(n), 900, 2400, 2)*0.4*(0.5+0.5*np.sin(2*np.pi*0.11*t+1))**2
    out = wind*0.6; notes = [523.25, 587.33, 659.25, 783.99, 880.0, 1046.5]
    for k in range(10):
        i = int((0.6+k*1.6+rng.uniform(-0.3, 0.3))*sr); L = min(int(3*sr), n-i)
        if L <= 0: continue
        tt = np.arange(L)/sr; f = rng.choice(notes)
        ch = (np.sin(2*np.pi*f*tt)+0.4*np.sin(2*np.pi*f*2.76*tt)*np.exp(-tt*3)+0.2*np.sin(2*np.pi*f*5.4*tt)*np.exp(-tt*6))*np.exp(-tt*1.4)
        out[i:i+L] += ch*0.35*np.max(np.abs(wind))
    return out

def fountain(n):
    t = np.arange(n)/sr
    sm = lp(rng.standard_normal(n), 8); sm /= np.max(np.abs(sm))
    f = bp(rng.standard_normal(n), 600, 6000)*(0.8+0.2*sm) + bp(rng.standard_normal(n), 180, 500)*0.5*(0.7+0.3*np.sin(2*np.pi*0.5*t))
    return f*0.45

def courtyard_day(n):
    out = fountain(n); base = np.max(np.abs(out))
    for k in range(18):
        i = int(rng.uniform(0.3, n/sr-1)*sr); L = int(rng.uniform(0.08, 0.18)*sr); tt = np.arange(L)/sr
        sweep = rng.uniform(2800, 4200)*(1+0.25*np.sin(2*np.pi*rng.uniform(15, 30)*tt))
        chirp = np.sin(2*np.pi*np.cumsum(sweep)/sr)*np.sin(np.pi*tt/tt[-1])**2
        for r in range(rng.integers(1, 4)):
            j = i + r*int(0.13*sr)
            if j+L < n: out[j:j+L] += chirp*0.6*base
    return out

def courtyard_night(n):
    out = fountain(n)*0.8; base = np.max(np.abs(out)); t = np.arange(n)/sr
    for c in range(3):   # crickets: fast pulses of a high tone, each cricket at its own rate
        f = rng.uniform(4200, 5200); rate = rng.uniform(14, 20); ph = rng.uniform(0, 6)
        gate = (np.sin(2*np.pi*rate*t+ph) > 0.3).astype(float) * (np.sin(2*np.pi*rng.uniform(0.4, 0.7)*t+ph) > -0.2)
        out += np.sin(2*np.pi*f*t)*lp(gate, 300)*0.25*base
    return out

for name, fn in [('amb_market.wav', market), ('amb_canal.wav', canal), ('amb_temple.wav', temple), ('amb_courtyard_day.wav', courtyard_day), ('amb_courtyard_night.wav', courtyard_night)]:
    write(name, loop(fn), 0.5)
print('ok')
