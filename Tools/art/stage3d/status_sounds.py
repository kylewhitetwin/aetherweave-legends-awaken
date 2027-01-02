"""The battle's own sound for a stat going up (Kyle, 1 Jan: change the buff sound; he chose C, 30% quieter).
A clay flute, two notes rising   B wooden slit drum, three notes climbing   C low drum and a swell of voices-like horn
No argument: writes the chosen one into the game. An outdir: all three, to compare."""
import numpy as np, sys
from scipy.io import wavfile
from scipy.signal import butter, sosfilt
SR = 44100; rng = np.random.default_rng(3)
T = lambda d: np.arange(int(SR*d))/SR
def put(m, a, at, v=1.): i = int(at*SR); m[i:i+len(a)] += a[:len(m)-i]*v
def band(a, lo, hi): return sosfilt(butter(2, [lo, hi], 'band', fs=SR, output='sos'), a)
def env(t, a, d, hold=0.): return np.clip(t/a, 0, 1)*np.exp(-np.clip(t-a-hold, 0, None)/d)
def flute(f, d, hold):
    t = T(d); vib = 1+.006*np.sin(2*np.pi*5.5*t)*np.clip((t-.10)/.15, 0, 1); ph = 2*np.pi*np.cumsum(f*vib*(1-.05*np.exp(-t/.018)))/SR
    return (np.sin(ph)+.22*np.sin(2*ph)+.10*np.sin(3*ph)+.16*band(rng.standard_normal(len(t)), f*.9, f*2.4))*env(t, .022, .10, hold)
def wood(f, d=.5): t = T(d); return (np.sin(2*np.pi*f*t)*np.exp(-t/.13)+.45*np.sin(2*np.pi*f*2.76*t)*np.exp(-t/.045)+.20*np.sin(2*np.pi*f*5.4*t)*np.exp(-t/.018))+.35*band(rng.standard_normal(len(t)), 900, 4200)*np.exp(-t/.006)
def drum(f, d=.6): t = T(d); return np.sin(2*np.pi*(f*t+f*.9*.03*(1-np.exp(-t/.03))))*np.exp(-t/.16)+.5*np.sin(2*np.pi*f*2.3*t)*np.exp(-t/.06)+.3*band(rng.standard_normal(len(t)), 300, 1800)*np.exp(-t/.012)
def shaker(d): t = T(d); return band(rng.standard_normal(len(t)), 4200, 9500)*(t/d)**1.5*np.clip((d-t)/.03, 0, 1)
def room(m, wet=.22): o = m.copy(); [o.__setitem__(slice(int(s*SR), None), o[int(s*SR):]+m[:len(m)-int(s*SR)]*wet*g) for s, g in ((.031, 1), (.053, .8), (.089, .55), (.137, .35))]; return o
def done(m, out, gain=1.): m = room(m); m *= np.clip((len(m)-np.arange(len(m)))/(.08*SR), 0, 1); m *= .17/max(np.sqrt((m[i:i+6600]**2).mean()) for i in range(0, len(m)-6600, 1100)); m = np.tanh(m*1.15)/1.15*gain; wavfile.write(out, SR, np.int16(m*32767)); F = np.abs(np.fft.rfft(m))**2; q = np.fft.rfftfreq(len(m), 1/SR); print(out, 'peak %.2f' % np.abs(m).max(), 'above 300 Hz %d%%' % (100*F[q > 300].sum()/F.sum()))
def A(): m = np.zeros(int(SR*.95)); put(m, flute(587, .45, .06), 0, .8); put(m, flute(880, .75, .20), .13); put(m, shaker(.16), 0, .10); return m
def B(): m = np.zeros(int(SR*.85)); [put(m, wood(f), .085*i, v) for i, (f, v) in enumerate(((392, .8), (523, .9), (784, 1.)))]; put(m, drum(150), .17, .5); put(m, shaker(.17), .0, .16); return m
def C():
    m = np.zeros(int(SR*1.0)); put(m, drum(130), 0, .8); t = T(.9); g = 330*(1+.33*np.clip(t/.22, 0, 1)**2); ph = 2*np.pi*np.cumsum(g)/SR
    h = sum(np.sin(k*ph+p)/k**(1.9-.9*np.clip(t/.22, 0, 1)) for k, p in ((1, 0), (2, .4), (3, 1.1), (4, .2), (5, 2), (6, 1)))*np.clip(t/.16, 0, 1)**1.5*np.exp(-np.clip(t-.30, 0, None)/.14); put(m, h, .02, .55); put(m, drum(175), .22, .6); return m
if __name__ == '__main__':
    if len(sys.argv) < 2: done(C(), 'Assets/Aetherweave/Resources/Audio/Elements/buff_up.wav', .70)
    else:
        for n, f in (('A', A), ('B', B), ('C', C)): done(f(), '%s/buff_%s.wav' % (sys.argv[1], n))
