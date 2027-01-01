"""city_fire: 4 tongues of flame (top row) and 4 puffs of smoke (bottom), 256 px each."""
import numpy as np;from PIL import Image
S=256;y,x=np.mgrid[0:S,0:S].astype(np.float32)/(S-1);x=x*2-1;u=1-y;out=np.zeros((2*S,4*S,4),np.float32)
def noise(n,seed,o=4,sx=1):
    r=np.random.default_rng(seed);t=0
    for i in range(o):k=n*2**i;t=t+np.asarray(Image.fromarray(r.random((k+2,max(2,int(k*sx))+2)).astype(np.float32)).resize((S,S),Image.BICUBIC))*.5**i
    return t/1.875
ss=lambda a,b,v:(lambda t:t*t*(3-2*t))(np.clip((v-a)/(b-a),0,1))
for k in range(4):
    n=noise(3,k+1,4,1.5);m=noise(5,k+11,3,1.8);w=(n-.5)*.9*u+.10*np.sin(u*9+k*1.7)*u
    f=np.zeros((S,S),np.float32);r_ok=np.full((S,S),-1.,np.float32)
    for c,hh,ww in((0,.95,.42),(-.38,.62,.26),(.36,.70,.28),(.12,.80,.22)):
        h=hh*(.86+.1*np.sin(k*2.1+c*9));p=np.clip(u/h,0,1);r=ww*(p+.06)**.35*(1-p)**.75*1.5;q=1-np.abs(x-c-w)/np.maximum(r,1e-3);f=np.maximum(f,q);r_ok=np.maximum(r_ok,np.where(q>0,h-u,-1))
    f=np.clip(f,0,1)*(1-ss(.02,0,u));f*=.55+.9*m;f=np.clip(f,0,1)*ss(0,.16,u-.05*np.abs(np.sin(x*5+k)))*ss(-.02,.06,r_ok)
    a=ss(.10,.42,f);core=ss(.35,.95,f*(1.15-.55*u));col=np.stack([np.full_like(f,1.0),.30+.62*core,.05+.55*core**2.4],-1);col*=(.82+.18*core)[...,None]
    out[:S,k*S:(k+1)*S]=np.dstack([col,a])
for k in range(4):
    n=noise(3,k+31,5);r=np.hypot(x,(y*2-1));a=ss(1.0,.25,r+(n-.5)*1.15);l=np.clip(.5+(.5-y)*.55+(n-.5)*1.2-.25*x,0,1);col=np.stack([.17+.30*l,.145+.245*l,.14+.225*l],-1);out[S:,k*S:(k+1)*S]=np.dstack([col,a*(.75+.25*n)])
Image.fromarray((np.clip(out,0,1)*255).astype('uint8'),'RGBA').save('/tmp/cm/city_fire.png')
