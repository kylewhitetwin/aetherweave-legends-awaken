"""Makes Resources/Audio/Elements/<element>_hit.wav and _shot.wav: our own sounds, from noise and sines. They play on top of the game's hit and crit."""
import numpy as np, wave, os, sys
from scipy.signal import butter, sosfilt, fftconvolve
SR = 44100; R = np.random.default_rng(11); O = sys.argv[1] if len(sys.argv) > 1 else 'Assets/Aetherweave/Resources/Audio/Elements'; os.makedirs(O, exist_ok=True)
T = lambda s: np.arange(int(s*SR))/SR
def bp(x, lo, hi, n=2): return sosfilt(butter(n, [lo, min(hi, 20000)], 'band', fs=SR, output='sos'), x)
def lp(x, f, n=2): return sosfilt(butter(n, f, 'low', fs=SR, output='sos'), x)
def hp(x, f, n=2): return sosfilt(butter(n, f, 'high', fs=SR, output='sos'), x)
noise = lambda s: R.standard_normal(int(s*SR))
env = lambda t, a, d: np.minimum(t/a, 1)*np.exp(-np.maximum(t-a, 0)/d)
def unit(x): return x/max(1e-9, np.abs(x).max())
def put(b, at, x, g=1.): i = int(at*SR); n = min(len(x), len(b)-i); b[i:i+n] += g*x[:n]
def sweep(t, f0, f1, c=1.): f = f0*(f1/f0)**(np.clip(t/t[-1], 0, 1)**c); return np.sin(2*np.pi*np.cumsum(f)/SR)
def moving(s, f0, f1, width, step=.012):
    """noise through a band that slides from f0 to f1"""
    n = noise(s); out = np.zeros(len(n)); h = int(step*SR); w = np.hanning(2*h)
    for i in range(0, len(n)-2*h, h): k = i/len(n); f = f0*(f1/f0)**k; out[i:i+2*h] += bp(n[max(0, i-400):i+2*h], f/width, f*width)[-2*h:]*w
    return unit(out)
def thump(f, d): t = T(d*5); return sweep(t, f*2.2, f, .35)*env(t, .002, d)
def finish(name, x, rms, tail=.18, wet=.16):
    ir = noise(tail*3)*np.exp(-T(tail*3)/tail); ir = lp(ir, 5200); ir /= np.sqrt((ir**2).sum()); y = np.concatenate([x, np.zeros(int(tail*2.2*SR))]); y = y+wet*fftconvolve(y, ir)[:len(y)]; y = hp(y, 35); y -= y.mean()
    r = max(np.sqrt((y[i:i+6600]**2).mean()) for i in range(0, max(1, len(y)-6600), 1100)); y *= rms/r; y = np.tanh(y*1.15)/1.15; y *= min(1, .86/np.abs(y).max()); f = int(.03*SR); y[-f:] *= np.linspace(1, 0, f)
    with wave.open(O+'/'+name+'.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(np.int16(y*32767).tobytes())
    return y

# ember: a thump, a roar of flame, and it crackles out
t = T(.75); x = np.zeros(len(t)); put(x, 0, thump(74, .05), .38); x += unit(bp(noise(.75), 240, 1900)*env(t, .012, .15)*(1+.5*np.sin(2*np.pi*(17+9*t)*t)))*.8; x += unit(bp(noise(.75), 1400, 5200)*env(t, .008, .07))*.55
for a in np.sort(R.exponential(.16, 34)):
    if a < .62: q = T(.010); put(x, .03+a, bp(noise(.010), 1800, 7500)*np.exp(-q/.0016), .26*R.uniform(.4, 1.4)*np.exp(-a*1.6))
finish('ember_hit', x, .17)
t = T(.36); finish('ember_shot', moving(.36, 380, 1300, 1.7)*env(t, .05, .17)*(1+.45*np.sin(2*np.pi*23*t))+.35*unit(lp(noise(.36), 260))*env(t, .03, .12), .13)
# tide: a slap of water, then drops and bubbles
t = T(.8); x = unit(hp(noise(.8), 900)*env(t, .002, .045))*.75+unit(bp(noise(.8), 350, 2600)*env(t, .012, .15))*.7; put(x, 0, thump(85, .045), .5)
for k in range(13): d = R.uniform(.025, .06); q = T(d); f = R.uniform(420, 1100); put(x, R.uniform(.05, .52), sweep(q, f, f*R.uniform(1.6, 2.4))*np.sin(np.pi*q/d)**2, .20*R.uniform(.4, 1))
finish('tide_hit', x, .17)
t = T(.36); x = moving(.36, 700, 2100, 1.9)*env(t, .06, .16)*.8
for k in range(6): d = .04; q = T(d); f = R.uniform(500, 900); put(x, R.uniform(.02, .28), sweep(q, f, f*2)*np.sin(np.pi*q/d)**2, .22)
finish('tide_shot', x, .12)
# verdant: three claws, a green stick snapping, leaves
t = T(.7); x = np.zeros(len(t))
for k in range(3): q = T(.10); put(x, .035*k, moving(.10, 5200, 1900, 1.5)*np.sin(np.pi*np.clip(q/.10, 0, 1))**.7, .75-.08*k)
q = T(.06); snap = sum(np.sin(2*np.pi*f*q)*np.exp(-q/d)*g for f, d, g in ((640, .010, 1), (1480, .007, .8), (2750, .004, .6)))+.6*noise(.06)*np.exp(-q/.0015); put(x, .085, unit(snap), .85); put(x, 0, thump(95, .035), .35)
for k in range(40): q = T(.014); put(x, .10+R.exponential(.14), hp(noise(.014), 3800)*np.hanning(len(q)), .035*R.uniform(.5, 1.3)) if True else 0
finish('verdant_hit', x[:len(t)], .165)
t = T(.36); x = moving(.36, 2400, 4600, 1.8)*env(t, .05, .17)*(.55+.45*np.sign(np.sin(2*np.pi*31*t))*np.abs(np.sin(2*np.pi*31*t))**.4); finish('verdant_shot', x, .10)
# solar: a warm copper bell struck hard, light rising off it
t = T(1.0); x = sum(g*np.sin(2*np.pi*523.25*f*t+p)*np.exp(-t/d) for f, d, g, p in ((.5, .30, .45, 0), (1, .34, 1, .3), (1.5, .22, .45, 1), (2.01, .20, .5, 2), (2.98, .12, .3, .5), (4.2, .07, .22, 1))); x = unit(x)*np.minimum(t/.002, 1)*.75; put(x, 0, thump(70, .06), .7); put(x, 0, unit(bp(noise(.12), 1200, 6000)*np.exp(-T(.12)/.018)), .35)
for k, f in enumerate((1046.5, 1318.5, 1568, 2093)): q = T(.30); put(x, .05+.035*k, np.sin(2*np.pi*f*q)*env(q, .004, .09), .13)
finish('solar_hit', x, .16, .25, .2)
t = T(.36); finish('solar_shot', sum(sweep(t, f, f*1.5)*g for f, g in ((620, 1), (930, .5), (1245, .35)))*env(t, .05, .12)*.5+moving(.36, 2500, 6000, 1.6)*env(t, .04, .12)*.35, .10)
# arcane: threads drawn tight (0.17 s, as the picture does), then they snap
def pluck(f, s, damp): 
    n = int(SR/f); b = R.uniform(-1, 1, n); y = np.zeros(int(s*SR))
    for i in range(len(y)): y[i] = b[i % n]; b[i % n] = damp*.5*(b[i % n]+b[(i+1) % n])
    return y
q = T(.17); x = np.zeros(int(.85*SR)); x[:len(q)] += unit(sum(sweep(q, f, f*2.6, 1.6)+.5*sweep(q, f*1.507, f*3.9, 1.6) for f in (210, 318)))*(q/.17)**1.3*.45+moving(.17, 900, 5000, 1.4)*(q/.17)**2*.3
for f, g in ((196, .8), (277.2, .6), (415.3, .5)): put(x, .17, unit(pluck(f, .55, .990)), g)
put(x, .17, unit(noise(.02)*np.exp(-T(.02)/.003)), .8); put(x, .17, thump(64, .05), .6)
for k in range(9): d = R.uniform(.05, .14); z = T(d*4); put(x, .18+R.exponential(.05), np.sin(2*np.pi*R.uniform(2300, 5600)*z)*np.exp(-z/d), .07)
finish('arcane_hit', x, .165, .22, .2)
t = T(.36); finish('arcane_shot', np.sin(2*np.pi*(430*t+380*t*t)+3.2*np.sin(2*np.pi*64*t))*env(t, .05, .14)*.6+moving(.36, 1500, 3800, 1.5)*env(t, .05, .14)*.35, .10)
