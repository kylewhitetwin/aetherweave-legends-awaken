"""Resources/Audio/Elements/<element>_ult.wav and bless_ult.wav: an Ultimate's blow. A rush of .35 s (StageFx.FinisherLead), then the element's own hit, slowed and doubled, over a deep drum."""
import numpy as np, sys
from scipy.io import wavfile
from scipy.signal import butter, sosfilt, fftconvolve
SR = 44100; D = 'Assets/Aetherweave/Resources/Audio/Elements/'; O = sys.argv[1] if len(sys.argv) > 1 else D; R = np.random.default_rng(4); L = int(.35*SR)
T = lambda s: np.arange(int(s*SR))/SR
bp = lambda x, a, b: sosfilt(butter(2, [a, b], 'band', fs=SR, output='sos'), x)
def put(m, at, x, g): i = int(at*SR); n = min(len(x), len(m)-i); m[i:i+n] += g*x[:n]
unit = lambda x: x/np.abs(x).max()
def slow(x, k): return np.interp(np.arange(0, len(x)-1, k), np.arange(len(x)), x)
def drum(f, d): t = T(d*5); return (np.sin(2*np.pi*(f*t+f*1.6*.05*(1-np.exp(-t/.05))))+.35*np.sin(2*np.pi*f*2.4*t)*np.exp(-t/.08))*np.exp(-t/d)
def finish(name, x, rms):
    t = T(.9); ir = R.standard_normal(len(t))*np.exp(-t/.26); ir = sosfilt(butter(2, 4200, 'low', fs=SR, output='sos'), ir); ir /= np.sqrt((ir**2).sum()); y = np.concatenate([x, np.zeros(int(.5*SR))]); y = y+.24*fftconvolve(y, ir)[:len(y)]
    y *= rms/max(np.sqrt((y[i:i+6600]**2).mean()) for i in range(0, len(y)-6600, 1100)); y = np.tanh(y*1.2)/1.2; y *= min(1, .92/np.abs(y).max()); y[-2000:] *= np.linspace(1, 0, 2000); wavfile.write(O+name+'.wav', SR, np.int16(y*32767)); F = np.abs(np.fft.rfft(y))**2; q = np.fft.rfftfreq(len(y), 1/SR); print(name, '%.1f s' % (len(y)/SR), 'peak %.2f' % np.abs(y).max(), 'above 300 Hz %d%%' % (100*F[q > 300].sum()/F.sum()))
for el, lo, hi, f in (('ember', 300, 2600, 58), ('tide', 250, 3400, 52), ('verdant', 500, 3000, 62), ('solar', 900, 7000, 66), ('arcane', 200, 1800, 50)):
    sr, h = wavfile.read(D+el+'_hit.wav'); h = unit(h.astype(float)); m = np.zeros(int(1.9*SR)); t = T(.35); rush = bp(R.standard_normal(L), lo, hi)*(t/.35)**2.4; put(m, 0, unit(rush), .30)
    put(m, .35, unit(slow(h, .70)), .95); put(m, .35, h, .90); put(m, .47, unit(slow(h, .84)), .45); put(m, .62, unit(slow(h, .60)), .28); put(m, .35, drum(f, .16), .42); put(m, .35, unit(bp(R.standard_normal(int(.30*SR)), 420, 3800)*np.exp(-T(.30)[:int(.30*SR)]/.07)), .55); finish(el+'_ult', m, .24)
m = np.zeros(int(1.9*SR))   # the blessing: clay flutes opening upward over a soft drum
for i, n in enumerate((392, 494, 587, 784)): t = T(1.3); a = np.clip(t/.10, 0, 1)*np.exp(-np.clip(t-.35, 0, None)/.30); v = 1+.005*np.sin(2*np.pi*5*t); ph = 2*np.pi*np.cumsum(n*v)/SR; put(m, .05+.11*i, (np.sin(ph)+.25*np.sin(2*ph)+.08*bp(R.standard_normal(len(t)), n, n*2.4))*a, .5)
put(m, .05, drum(98, .25), .6); finish('bless_ult', m, .15)
