import numpy as np, wave
SR=22050
def note(n): return 440*2**((n-69)/12)
def env(N, a=0.005, d=0.3, s=0.0, r=0.05, hold=None):
    t=np.arange(N)/SR
    e=np.minimum(1, t/max(a,1e-4))
    e*=np.exp(-t/max(d,1e-4))*(1-s)+s
    if r>0:
        rr=int(r*SR); 
        if rr<N: e[-rr:]*=np.linspace(1,0,rr)
    return e
def lp(x, a):  # one-pole lowpass
    y=np.empty_like(x); acc=0.0
    # vectorised approx via filter
    from scipy.signal import lfilter
    return lfilter([a],[1,-(1-a)],x)
def add(buf, start, sig):
    i=int(start*SR); n=len(sig)
    buf[i:i+n]+=sig[:max(0,len(buf)-i)] if i+n>len(buf) else sig
def marimba(f, dur):
    N=int(dur*SR); t=np.arange(N)/SR
    s=np.sin(2*np.pi*f*t)+0.35*np.sin(2*np.pi*f*4*t)*np.exp(-t*18)+0.15*np.sin(2*np.pi*f*10*t)*np.exp(-t*40)
    return s*env(N,0.002,0.35)
def flute(f, dur):
    N=int(dur*SR); t=np.arange(N)/SR
    vib=1+0.006*np.sin(2*np.pi*5.2*t)*np.minimum(1,t*3)
    ph=2*np.pi*np.cumsum(f*vib)/SR
    s=np.sin(ph)+0.25*np.sin(2*ph)+0.08*np.sin(3*ph)
    s+=0.06*lp(np.random.randn(N),0.1)
    e=np.minimum(1,t/0.05)*np.minimum(1,(dur-t)/0.08).clip(0,1)
    return s*e
def bell(f, dur):
    N=int(dur*SR); t=np.arange(N)/SR
    mod=np.sin(2*np.pi*f*3.5*t)*2.2*np.exp(-t*3)
    return np.sin(2*np.pi*f*t+mod)*env(N,0.002,1.2)
def pad(freqs, dur, bright=0.08):
    N=int(dur*SR); t=np.arange(N)/SR; s=np.zeros(N)
    for f in freqs:
        for det in (-0.004,0.0,0.004):
            ph=(f*(1+det)*t)%1.0
            s+=2*ph-1
    s=lp(s,bright)
    e=np.minimum(1,t/0.6)*np.minimum(1,(dur-t)/0.6).clip(0,1)
    return s*e/len(freqs)/3
def saw_bass(f, dur, cut=0.06):
    N=int(dur*SR); t=np.arange(N)/SR
    s=2*((f*t)%1)-1
    return lp(s,cut)*env(N,0.003,0.4,0.4,0.03)
def kick(dur=0.35, f0=110, f1=45):
    N=int(dur*SR); t=np.arange(N)/SR
    f=f1+(f0-f1)*np.exp(-t*30)
    return np.sin(2*np.pi*np.cumsum(f)/SR)*np.exp(-t*9)
def tom(f=140, dur=0.4):
    N=int(dur*SR); t=np.arange(N)/SR
    ff=f*(1+0.5*np.exp(-t*25))
    return (np.sin(2*np.pi*np.cumsum(ff)/SR)+0.2*np.random.randn(N)*np.exp(-t*40))*np.exp(-t*8)
def taiko(dur=0.8):
    N=int(dur*SR); t=np.arange(N)/SR
    ff=60*(1+0.8*np.exp(-t*20))
    return (np.sin(2*np.pi*np.cumsum(ff)/SR)*1.2+0.4*lp(np.random.randn(N),0.05)*np.exp(-t*12))*np.exp(-t*4.5)
def shaker(dur=0.08):
    N=int(dur*SR); n=np.random.randn(N); n=n-lp(n,0.3)
    return n*env(N,0.003,0.03)
def snare(dur=0.25):
    N=int(dur*SR); t=np.arange(N)/SR; n=np.random.randn(N); n=n-lp(n,0.15)
    return (n*0.7+0.4*np.sin(2*np.pi*190*t))*np.exp(-t*18)
def finish(buf, loop_len, name, gain=0.85):
    L=int(loop_len*SR)
    out=buf[:L].copy(); tail=buf[L:]
    out[:len(tail)]+=tail[:L]
    out=out/np.max(np.abs(out))*gain
    out=np.tanh(out*1.2)/np.tanh(1.2)
    data=(out*32767).astype(np.int16)
    with wave.open(name,'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(data.tobytes())
    print(name, round(loop_len,1),'s')

np.random.seed(3)
# ---------- Dawnfeather Festival: bright, festive, jungle percussion ----------
bpm=112; b=60/bpm; bars=16; L=bars*4*b; buf=np.zeros(int((L+3)*SR))
prog=[(60,[48,55,60,64]),(57,[45,52,57,60]),(53,[41,48,53,57]),(55,[43,50,55,59])]  # C Am F G
penta=[0,2,4,7,9]
for bar in range(bars):
    root,ch=prog[bar%4]; t0=bar*4*b
    add(buf,t0,0.18*pad([note(n) for n in ch[1:]],4*b,0.05))
    add(buf,t0,0.35*saw_bass(note(ch[0]),b*1.5,0.04)); add(buf,t0+2*b,0.3*saw_bass(note(ch[0]+7),b,0.04))
    for k in range(8):  # marimba ostinato
        n=ch[1+(k%3)]+12 if k%2==0 else ch[1+((k+1)%3)]+12
        add(buf,t0+k*b/2,0.22*marimba(note(n),0.6))
    for k in range(4):
        add(buf,t0+k*b,0.55*tom(110 if k%2==0 else 150,0.35))
        add(buf,t0+k*b+b/2,0.25*tom(220,0.2))
        for q in range(4): add(buf,t0+k*b+q*b/4,(0.12 if q%2 else 0.2)*shaker())
mel=[72,74,76,79,76,74,72,69, 72,76,79,81,79,76,74,76, 77,76,74,72,74,76,79,76, 79,81,84,81,79,76,74,72]
for bar in range(4,bars):
    i0=(bar-4)%4*8
    for k in range(8):
        n=mel[i0+k]; 
        if (bar+k)%7==3: continue
        add(buf,bar*4*b+k*b/2,0.2*flute(note(n),b*0.48))
finish(buf,L,'music_dawnfeather.wav')

# ---------- Starlit Ascent: mysterious, starry ----------
bpm=84; b=60/bpm; bars=16; L=bars*4*b; buf=np.zeros(int((L+4)*SR))
prog=[[45,57,60,64],[41,53,57,60],[43,55,59,62],[40,52,55,59]]  # Am F G Em
for bar in range(bars):
    ch=prog[bar%4]; t0=bar*4*b
    add(buf,t0,0.3*pad([note(n) for n in ch],4*b,0.03))
    add(buf,t0,0.3*saw_bass(note(ch[0]-12+12),4*b*0.9,0.02))
    arp=[ch[1]+12,ch[2]+12,ch[3]+12,ch[2]+24,ch[3]+12,ch[2]+12]
    for k in range(12):
        add(buf,t0+k*b/3,0.12*bell(note(arp[k%6]),1.4))
    add(buf,t0,0.45*kick()); add(buf,t0+2.5*b,0.3*kick())
    if bar>=4:
        for k in (1,3): add(buf,t0+k*b,0.12*snare(0.4))
mel=[76,74,72,71,72,74,76,79, 81,79,76,74,76,72,71,69]
for bar in range(8,bars):
    for k in range(2):
        n=mel[((bar-8)*2+k)%16]
        add(buf,bar*4*b+k*2*b,0.18*bell(note(n),2.4))
finish(buf,L,'music_starlit.wav')

# ---------- Prism Spire: driving, epic ----------
bpm=136; b=60/bpm; bars=16; L=bars*4*b; buf=np.zeros(int((L+3)*SR))
prog=[[38,50,53,57],[34,46,50,53],[36,48,52,55],[33,45,49,52]]  # Dm Bb C A
for bar in range(bars):
    ch=prog[bar%4]; t0=bar*4*b
    add(buf,t0,0.32*pad([note(n) for n in ch[1:]]+[note(ch[1]+12)],4*b,0.09))
    for k in range(8):
        add(buf,t0+k*b/2,0.32*saw_bass(note(ch[0]+(12 if k%4==3 else 0)),b*0.45,0.07))
    for k in range(4): add(buf,t0+k*b,(0.7 if k%2==0 else 0.45)*taiko(0.6))
    add(buf,t0+3.5*b,0.4*taiko(0.4))
    for k in (1,3): add(buf,t0+k*b,0.3*snare())
    if bar%2==1:
        for f in ch[1:]: add(buf,t0+3*b,0.12*pad([note(f+12)],b*0.6,0.2))
lead=[62,65,69,67,65,64,62,61, 62,65,69,72,70,69,67,65]
for bar in range(8,bars):
    for k in range(4):
        n=lead[((bar-8)*4+k)%16]
        add(buf,bar*4*b+k*b,0.16*pad([note(n+12)],b*0.95,0.25))
finish(buf,L,'music_prism.wav')
