"""Paints tex_trodden_earth.png and its normal map: a farmyard's hard earth, seamless. Run from the repo root."""
import numpy as np,random,math
from PIL import Image,ImageDraw,ImageFilter
N=1024; R=random.Random(5); rs=np.random.RandomState(5); D='Assets/Aetherweave/Resources/Textures/Lodge3D/'
def noise(cells,seed):
    g=np.random.RandomState(seed).rand(cells,cells); g=np.pad(g,((0,1),(0,1)),mode='wrap'); y,x=np.mgrid[0:N,0:N]*cells/N; a=x.astype(int);b=y.astype(int);u=x-a;v=y-b;u=u*u*(3-2*u);v=v*v*(3-2*v); return (g[b,a]*(1-u)+g[b,a+1]*u)*(1-v)+(g[b+1,a]*(1-u)+g[b+1,a+1]*u)*v
def fb(c,o,s): return sum(noise(c*2**i,s+i)*.5**i for i in range(o))/sum(.5**i for i in range(o))
h=.55*fb(4,7,1)+.30*fb(24,4,20)+.15*fb(128,2,40); tone=fb(3,4,60); red=fb(5,3,80)
# dry cracks: edges between scattered cells, only where the ground is bare and high
P=rs.rand(150,2)*N; y,x=np.mgrid[0:N,0:N]; wx=x+26*(fb(16,3,90)-.5)*2; wy=y+26*(fb(16,3,95)-.5)*2; d1=np.full((N,N),1e9); d2=d1.copy()
for px,py in P:
    dx=np.abs(wx-px);dx=np.minimum(dx,N-dx);dy=np.abs(wy-py);dy=np.minimum(dy,N-dy);d=np.hypot(dx,dy); m=d<d1; d2=np.where(m,d1,np.minimum(d2,d)); d1=np.where(m,d,d1)
crack=np.clip(1-(d2-d1)/5.5,0,1)*np.clip((fb(4,3,110)-.47)*7,0,1); h=h-.10*crack
col=np.stack([.60+.16*(tone-.5)+.05*(red-.5),.445+.14*(tone-.5),.295+.12*(tone-.5)-.05*(red-.5)],2)*(.80+.42*h[...,None])*(1-.42*crack[...,None]); H=h.copy()
def wrapd(cx,cy): dx=x-cx;dx-=np.round(dx/N)*N;dy=y-cy;dy-=np.round(dy/N)*N; return dx,dy
for i in range(420):
    cx,cy=R.random()*N,R.random()*N; r=R.choice([3,4,4,5,6,7,9,12] if i<400 else [16,20]); s=int(r*1.6)+2; ix=(np.arange(int(cx)-s,int(cx)+s+1))%N; iy=(np.arange(int(cy)-s,int(cy)+s+1))%N; gy,gx=np.mgrid[-s:s+1,-s:s+1]; a=R.random()*3.14; u=(gx*math.cos(a)+gy*math.sin(a))/r; v=(-gx*math.sin(a)+gy*math.cos(a))/(r*R.uniform(.6,.9)); q=np.clip(1-u*u-v*v,0,1); hit=q>0; z=np.sqrt(q); sh=np.clip(1-((gx-r*.35)/r)**2-((gy-r*.45)/r)**2,0,1); I=np.ix_(iy,ix); c=np.array(R.choice([(.56,.52,.48),(.66,.60,.52),(.46,.40,.36),(.72,.58,.44)])); col[I]*=(1-.34*sh[...,None]); col[I]=np.where(hit[...,None],c*(.62+.5*np.clip(z*.7-gx/r*.25-gy/r*.30,0,1))[...,None],col[I]); H[I]=np.where(hit,H[I]+z*.10,H[I])
im=Image.fromarray((np.clip(col,0,1)*255).astype(np.uint8)); dr=ImageDraw.Draw(im)
for i in range(260):
    cx,cy=R.random()*N,R.random()*N; a=R.random()*6.28; l=R.uniform(8,30); c=R.choice([(206,172,104),(184,146,82),(120,92,54),(222,192,128)])
    for ox in(-N,0,N):
        for oy in(-N,0,N): dr.line([cx+ox,cy+oy,cx+ox+math.cos(a)*l,cy+oy+math.sin(a)*l],fill=c,width=R.choice([1,2]))
im.save(D+'tex_trodden_earth.png'); g=H*9; gx=(np.roll(g,-1,1)-np.roll(g,1,1))*2.2; gy=(np.roll(g,-1,0)-np.roll(g,1,0))*2.2; n=np.stack([-gx,gy,np.ones_like(g)],2); n/=np.linalg.norm(n,axis=2,keepdims=True); Image.fromarray(((n*.5+.5)*255).astype(np.uint8)).save(D+'nrm_trodden_earth.png')
