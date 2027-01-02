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
for el, lo, hi, f in (('ember', 300, 2600, 70), ('tide', 250, 3400, 64), ('verdant', 500, 3000, 74), ('solar', 900, 7000, 80), ('arcane', 200, 1800, 62)):   # a Skill: the hit plays as well, this is its weight and tail
    sr, h = wavfile.read(D+el+'_hit.wav'); h = unit(h.astype(float)); m = np.zeros(int(.95*SR)); put(m, 0, unit(slow(h, .82)), .9); put(m, .09, unit(slow(h, .70)), .4); put(m, 0, drum(f, .11), .40); put(m, 0, unit(bp(R.standard_normal(int(.20*SR)), lo, hi)*np.exp(-T(.20)[:int(.20*SR)]/.06)), .4); finish(el+'_skill', m, .16)
def clay(f, d, v): t = T(d*5); return v*(np.sin(2*np.pi*f*t)+.4*np.sin(2*np.pi*f*2.01*t)*np.exp(-t/(d*.5))+.2*np.sin(2*np.pi*f*3.9*t)*np.exp(-t/(d*.2)))*np.clip(t/.004, 0, 1)*np.exp(-t/d)
# a boss: the low horn and drums of his warning, a roar of fire when he is angry, and his fall (the blow is StageFx.FallAt in)
t = T(.9); g = 128*(1+.06*np.clip(t/.7, 0, 1)); ph = 2*np.pi*np.cumsum(g)/SR; horn = sum(np.sin(k*ph+k)/k**.8 for k in range(1, 9))*np.clip(t/.25, 0, 1)**1.5*np.clip((.9-t)/.12, 0, 1); m = np.zeros(int(1.0*SR)); horn = bp(np.tanh(unit(horn)*2.2), 200, 2600); put(m, 0, unit(horn), .8)
for i in range(4): put(m, .05+.19*i, drum(88, .07), .35+.12*i); put(m, .05+.19*i, unit(bp(R.standard_normal(2600), 500, 2600)*np.exp(-np.arange(2600)/500)), .12+.05*i)
finish('boss_warn', m, .15)
m = np.zeros(int(1.5*SR)); t = T(1.2); n = bp(R.standard_normal(len(t)), 260, 2400)*np.clip(t/.06, 0, 1)*np.exp(-t/.38)*(1+.5*np.sin(2*np.pi*31*t)); gr = 2*np.pi*np.cumsum(120*(1-.35*t/1.2))/SR; growl = np.sign(np.sin(gr))*.3+np.sin(gr*2); growl = bp(np.tanh(growl*2)*(1+.6*np.sin(2*np.pi*27*t)), 340, 2600)*np.clip(t/.08, 0, 1)*np.exp(-t/.40); put(m, .10, unit(n), .55); put(m, .10, unit(growl), .55); put(m, .10, drum(70, .12), .32); finish('boss_rage', m, .20)
m = np.zeros(int(2.4*SR))
for i in range(7): put(m, .085*i+.02, clay(620*1.09**i, .05, .30+.05*i), 1); put(m, .085*i+.02, unit(bp(R.standard_normal(1800), 1200, 6000)*np.exp(-np.arange(1800)/260)), .25)
sr, h = wavfile.read(D+'ember_hit.wav'); h = unit(h.astype(float)); put(m, .75, unit(slow(h, .55)), .9); put(m, .75, drum(60, .26), .6); put(m, .75, unit(bp(R.standard_normal(int(.5*SR)), 300, 3000)*np.exp(-T(.5)[:int(.5*SR)]/.16)), .5)
for i, f_ in enumerate((880, 1175, 1320, 1760)): put(m, 1.0+.09*i, clay(f_, .22, .12), 1)
finish('boss_fall', m, .21)
# a boss arrives: a roar out of the fire (Kyle's pick of three; he is there .85 s in), and one clear clay note when a hero's Ultimate is ready
def war(f,d,v): x=drum(f,d)*.8; n=bp(R.standard_normal(len(x)),180,1500)*np.exp(-np.arange(len(x))/SR/(d*.45)); return v*(unit(x)*.38+unit(n)*.55+.5*unit(np.sin(2*np.pi*f*4.1*np.arange(len(x))/SR)*np.exp(-np.arange(len(x))/SR/(d*.5))))
def roar(d):
    t=T(d);gr=2*np.pi*np.cumsum(118*(1+.25*np.sin(np.pi*t/d)))/SR;x=np.tanh(3*(np.sin(gr)+.6*np.sin(2*gr+1)+.5*np.sin(3.02*gr)))*(1+.7*np.sin(2*np.pi*33*t));n=bp(R.standard_normal(len(t)),500,2600);return unit(bp(x+.9*n,260,2600)*np.clip(t/.10,0,1)*np.clip((d-t)/(d*.5),0,1)**1.3)
m = np.zeros(int(2.2*SR)); t = T(.85); put(m, 0, unit(bp(R.standard_normal(len(t)), 220, 1700)*(t/.85)**1.6*(1+.4*np.sin(2*np.pi*23*t))), .50); put(m, .85, roar(1.1), .95); put(m, .85, war(66, .2, 1), .7); finish('boss_arrive', m, .21)
m = np.zeros(int(.9*SR)); put(m, 0, clay(1175, .28, .8), 1); put(m, .006, clay(1762, .20, .35), 1); put(m, 0, unit(bp(R.standard_normal(900), 2000, 8000)*np.exp(-np.arange(900)/120)), .18); finish('ult_ready', m, .09)
m = np.zeros(int(1.5*SR))   # a new wave: three knocks on the slit drum and a shell horn
for i, (f, v) in enumerate(((294, .7), (294, .8), (440, 1.))): put(m, .13*i, clay(f, .10, v), 1); put(m, .13*i, unit(bp(R.standard_normal(1500), 700, 4000)*np.exp(-np.arange(1500)/180)), .25); put(m, .13*i, drum(100, .07), .35)
t = T(.95); g = 294*(1+.03*np.clip(t/.2, 0, 1)); ph = 2*np.pi*np.cumsum(g)/SR; put(m, .30, unit(sum(np.sin(k*ph)/k**1.3 for k in range(1, 7))*np.clip(t/.12, 0, 1)*np.clip((.95-t)/.35, 0, 1)), .42); finish('wave_start', m, .15)
m = np.zeros(int(1.9*SR))   # the blessing: clay flutes opening upward over a soft drum
for i, n in enumerate((392, 494, 587, 784)): t = T(1.3); a = np.clip(t/.10, 0, 1)*np.exp(-np.clip(t-.35, 0, None)/.30); v = 1+.005*np.sin(2*np.pi*5*t); ph = 2*np.pi*np.cumsum(n*v)/SR; put(m, .05+.11*i, (np.sin(ph)+.25*np.sin(2*ph)+.08*bp(R.standard_normal(len(t)), n, n*2.4))*a, .5)
put(m, .05, drum(98, .25), .6); finish('bless_ult', m, .15)

# the game's own weak-spot and impact sounds were never in its sound list; here the battle can find them
for a, b, v in (('weak', 'weak_hit', 1.), ('impact', 'boss_land', 1.)): sr, x = wavfile.read('Assets/Aetherweave/Audio/SFX/sfx_%s.wav' % a); x = x.astype(float)/32768; x = x if x.ndim < 2 else x.mean(1); wavfile.write(O+b+'.wav', sr, np.int16(x*v*32767))
