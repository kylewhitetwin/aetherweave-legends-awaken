"""The painting under the city in Chapter XI (LOOK=1, 2 or 3, as siege.py), and where there is mud or water for the routes: Muse's own, with the lake run low (mud, cracks, pools, dark water left in the deep), dry canals, dead gardens, cut causeways, soot and firelight."""
import numpy as np,json,os
LOOK=int(os.environ.get('LOOK','3'));P=lambda a,b,c:(a,b,c)[LOOK-1]
from PIL import Image,ImageFilter
from scipy import ndimage as nd
from scipy.spatial import cKDTree
W,H=2560,2020;K=W/475;rg=np.random.default_rng(4)
a=np.asarray(Image.open('/tmp/city/city_painting.png').convert('RGB').resize((W,H)),np.float32)/255
yy,xx=np.mgrid[0:H,0:W].astype(np.float32);X=(xx+.5)/K-270;Y=190-(yy+.5)/H*375
def noise(s,seed,o=3):
    r=np.random.default_rng(seed);t=np.zeros((H,W),np.float32);w=0
    for i in range(o):
        n=max(2,int(H/K/s*2**i));g=r.random((n+3,int(n*W/H)+3)).astype(np.float32);z=np.asarray(Image.fromarray(g).resize((W,H),Image.BICUBIC));t+=z*.5**i;w+=.5**i
    return t/w
def mix(p,q,t):t=np.clip(t,0,1)[...,None] if t.ndim==2 else t;return p*(1-t)+np.asarray(q,np.float32)*t
def ss(e0,e1,x):t=np.clip((x-e0)/(e1-e0),0,1);return t*t*(3-2*t)
def rect(x0,y0,x1,y1,s=.6):return ss(-s,s,np.minimum(np.minimum(X-x0,x1-X),np.minimum(Y-y0,y1-Y)))
lum=a@np.array([.3,.59,.11],np.float32);blue=(a[...,2]-a[...,0]>.02)&(a[...,2]>a[...,1]*.72)
city=(X>-145)&(X<145)&(Y>-152)&(Y<160)
blue=nd.binary_opening(nd.binary_closing(blue,iterations=4),iterations=3)
shore=-205+6*np.sin(Y*.04)
lake=blue&~city;lab,n=nd.label(lake);big=np.bincount(lab.ravel());big[0]=0;lake=np.isin(lab,np.nonzero(big>3000)[0])
garden=(X>147)&(X<201)&(Y>-97)&(Y<83)
# ---- mud, and how deep the water still is ----
n1,n2,n3=noise(26,1),noise(7,2),noise(2.2,3)
D=nd.distance_transform_edt(lake)/K;d=D+P(7.5,4,0)+(n1-.5)*P(10,18,26)+(n2-.5)*P(5,6,7)
base=mix(np.full((H,W,3),(.47,.36,.26),np.float32),(.34,.255,.19),ss(3,17,d));base*=(.84+.34*n2+.16*n3)[...,None]
def cracks(cell,w,seed):
    r=np.random.default_rng(seed);gx,gy=np.meshgrid(np.arange(0,475,cell),np.arange(0,375,cell));p=np.c_[gx.ravel(),gy.ravel()]+r.uniform(-.48,.48,(gx.size,2))*cell+cell/2
    q=np.c_[(xx.ravel()+(n3.ravel()-.5)*9)/K,(yy.ravel()+(n2.ravel()-.5)*9)/K];dd,ii=cKDTree(p).query(q,2,workers=-1);return (1-ss(0,w,dd[:,1]-dd[:,0])).reshape(H,W),r.random(len(p))[ii[:,0]].reshape(H,W).astype(np.float32)
c1,t1=cracks(4.6,.55,6);c2,t2=cracks(1.7,.30,7)
dry=1-ss(6,13.5,d);mud=base*(1+(t1-.5)*.22*dry+(t2-.5)*.10*dry)[...,None];mud=mix(mud,(.17,.12,.09),c1*.85*dry);mud=mix(mud,(.20,.145,.11),c2*.5*dry)
wet=ss(6,12,d)*(1-ss(13,18,d));mud=mix(mud,(.36,.27,.24),wet*.45*ss(.45,.7,n2))   # a shine on the wet of it
deep=ss(12.5,16,d);wat=mix(np.full((H,W,3),(.155,.17,.165),np.float32),(.055,.085,.105),ss(15,30,d));wat0=wat if LOOK==3 else np.array([.045,.20,.25],np.float32)*(.45+1.1*noise(6,8))[...,None];wat=mix(wat,a*np.array([.62,.66,.66],np.float32),np.full((H,W),P(.8,.35,0),np.float32));wat*=(.8+.5*noise(9,8))[...,None];wat+=(ss(.60,.72,noise(3.4,9,2))*.05)[...,None]*np.array([1,.62,.45],np.float32)
pool=ss(.66,.71,n2*.6+noise(11,12)*.5)*ss(4,8,d)*(1-deep)
out=mix(a,mud,lake.astype(np.float32));out=mix(out,wat,np.maximum(deep,pool*.9)*lake)
edge=np.exp(-((d-13.6)/1.0)**2)*lake;out=mix(out,(.62,.50,.38),edge*.35)
WET=np.maximum(deep,pool*.0)*lake;MUD=lake*(1-deep)
# ---- canals: the ring round the temple hill still holds water, wider on the east where its banks have fallen in; the rest is mud ----
def canal(x0,y0,x1,y1,water,wide):
    global out,WET,MUD
    lx=(x1-x0)>(y1-y0);m=(y0+y1)/2 if lx else (x0+x1)/2;t=np.abs((Y if lx else X)-m-(noise(8,21)-.5)*1.6);e=((X>x0-.3)&(X<x1+.3)) if lx else ((Y>y0-.3)&(Y<y1+.3))
    bank=(1-ss(wide/2-.5,wide/2+.5,t+(n3-.5)*1.5))*e;q=mix(np.broadcast_to(mud*.92,mud.shape),(.25,.185,.14),.35*np.ones((H,W),np.float32));q=mix(q,(.15,.105,.08),c2*.7);out=mix(out,q,bank)
    w=(1-ss(water/2-.7,water/2+.5,t+(n2-.5)*2.4))*e if water>0 else ss(.60,.66,n2)*bank*.8
    out=mix(out,wat*1.05,w)
    if water>0:WET=np.maximum(WET,w)
    MUD=np.maximum(MUD,bank*(1-w))
sm=P(4.0,0,0)
for c in((-64,-142,-58,-119),(-64,119,-58,148),(58,-142,64,-119),(58,119,64,148),(-134,-124,-62,-118),(62,-124,134,-118),(-134,118,-62,124),(62,118,134,124)):canal(*c,sm,6.6)
canal(45,-2,60,4,P(2.6,0,0),6)
g=P(4.8,4.2,3.6)
for c in((-64,-123,-58,123,g,7.4),P((58,-123,64,123,g,7.4),(58,-123,64,123,g,7.4),(57.2,-123,66.2,123,6.6,10.6)),(-63,-124,64,-118,g,7),(-63,118,64,124,g,7)):canal(*c)
# ---- the garden islands: dead ----
g=garden&~lake;gl=(a@np.array([.3,.59,.11],np.float32));dead=np.stack([gl*.78+.12,gl*.62+.08,gl*.44+.05],-1);dead=mix(dead,(.20,.14,.11),c1*.6);dead=mix(dead,(.13,.10,.09),ss(.55,.7,n1)*.75);out=mix(out,dead,g.astype(np.float32)*P(.5,.85,1))
gc=garden&lake
if LOOK==1:gw=ss(.66,.60,n2);out=mix(out,mix(mud*.9,wat*1.3+.03,gw),gc);WET=np.where(gc,gw,WET);MUD=np.where(gc,1-gw,MUD)
if LOOK>1:
    gw=ss(.60,.66,n2) if LOOK==2 else ss(.68,.74,n2);out=mix(out,mud*.9,gc*(1-gw));WET*=1-gc;MUD=np.maximum(MUD,gc)
# ---- the western shore: trampled ----
land=(~lake)&(X<-196);L=np.stack([gl*.72+.10,gl*.60+.07,gl*.40+.05],-1);out=mix(out,L,land*.85);out=mix(out,(.30,.225,.165),land*ss(.5,.68,noise(18,31))*.7);r=rect(-268,-112,-218,-58,9);out=mix(out,(.33,.25,.185),land*r*.75)
herb=(X>-181)&(X<-147)&(Y>-49)&(Y<-19);out=mix(out,np.stack([gl*.6+.06,gl*.46+.04,gl*.34+.03],-1),herb*P(.4,.7,.9))
# ---- colours that had no business surviving: the palace garden, the market's cloths, the last of the blue ----
m=rect(-42,77,42,105,1.5);out=mix(out,np.stack([gl*.75+.10,gl*.60+.07,gl*.38+.04],-1)*(.7+.6*n2)[...,None],m*P(.3,.55,.8))
m=rect(20,-33,48,26,1);out=mix(out,np.stack([gl*.60+.14,gl*.50+.11,gl*.42+.09],-1),m*.85)
bl=ss(-.02,.06,out[...,1]-out[...,0])*(~lake)*(Y<175)*(X>-205);bl=nd.maximum_filter(bl,5);out=mix(out,mud*.9,bl*.95*((np.abs(X)>136)|(np.abs(Y)>142)))
# ---- causeways cut ----
for x0,y0,x1,y1 in((-4.8,166,4.8,173.5),(-4.8,-174,4.8,-166.5),(-190,-20.6,-181,-11.4),(-162,-20.6,-155,-11.4)):
    q=rect(x0,y0,x1,y1,.3);WET=np.maximum(WET,q*P(1,1,0));MUD=np.maximum(MUD,q)
    m=rect(x0,y0,x1,y1,.3);m=ss(.35,.65,m+(n3-.5)*.9*(m>0)*(m<1));out=mix(out,mix(np.broadcast_to(mud*.8,mud.shape),wat0,np.full((H,W),P(.95,.85,.35),np.float32)),m)
# ---- the city: ash, soot, firelight ----
J=json.load(open('/tmp/cm/fires_%d.json'%LOOK+''));inn=city&~blue
lw=((np.abs(X)>66)|(np.abs(Y)>126)).astype(np.float32)*inn;lw*=P(0,ss(66,104,X),1);lw=nd.gaussian_filter(lw,10)
c=out.copy();gr=c.mean(-1,keepdims=True);ash=(c*.5+gr*.5)*np.array([.70,.60,.55],np.float32);hs=P(.9,.82,.72);hill=(c*hs+gr*(1-hs))*np.array(P([.90,.85,.82],[.86,.78,.73],[.80,.71,.67]),np.float32);out=np.where(inn[...,None],ash*lw[...,None]+hill*(1-lw[...,None]),out)
sootm=np.zeros((H,W),np.float32);glow=np.zeros((H,W),np.float32)
def spot(arr,x,y,r,v):
    px,py=(x+270)*K,(190-y)/375*H;R=int(r*K*2.6);x0,x1,y0,y1=max(0,int(px-R)),min(W,int(px+R)),max(0,int(py-R)),min(H,int(py+R))
    if x1<=x0 or y1<=y0:return
    q=((xx[y0:y1,x0:x1]-px)**2+(yy[y0:y1,x0:x1]-py)**2)/(r*K)**2;arr[y0:y1,x0:x1]+=v*np.exp(-q)
for x,y,z,s in J['fires']:spot(sootm,x,y,s*1.5,.9);spot(glow,x,y,s*.8,.55);spot(glow,x,y,s*2.2,.13)
for i in range(P(0,70,150)):
    x,y=rg.uniform(-138,138),rg.uniform(-142,150)
    if abs(x)<62 and abs(y)<122 and rg.random()<.75 or LOOK==2 and x<70:continue
    spot(sootm,x,y,rg.uniform(3,9),.55)
sm=np.clip(sootm*(.55+.9*n2),0,1)*(~lake);out=mix(out,(.11,.085,.08),sm*.72);out=mix(out,(.55,.50,.47),ss(.62,.74,noise(5,41))*lw*(1-sm)*.35)   # drifts of ash
# evening: everything a little down and red, then the fires put their light back
v=.90+.10*ss(-190,60,-Y);v=v*.5+.5 if LOOK==1 else v;out=out*v[...,None]*np.array(P([.98,.95,.93],[.96,.86,.82],[.88,.73,.68]),np.float32)
gw=np.clip(glow,0,1.6)[...,None]*np.array([1.0,.42,.13],np.float32);out=out*(1+1.25*gw)+gw*.10
out=np.clip(out,0,1);im=Image.fromarray((out*255).astype('uint8')).filter(ImageFilter.UnsharpMask(1.2,40,2));im.save('/tmp/city/city_look%d.png'%LOOK);im.resize((1400,1105)).save('/tmp/cm/gb%d.png'%LOOK)
# the same for feet and paddles: 2 m cells from the plan's corner, 0 as the whole city's plan has it, 1 mud, 2 water
C=np.zeros((188,238),np.uint8)
for j in range(188):
    for i in range(238):
        px,py=int((i*2+1)*K),int((375-(j*2+1))/375*H);w=(slice(max(0,py-3),py+4),slice(max(0,px-3),px+4));w_=WET[w].mean() if py>=0 else 0;m_=MUD[w].mean() if py>=0 else 0
        C[j,i]=2 if w_>.5 else 1 if w_+m_>.5 else 0
C.tofile('/tmp/cm/wet_%d.u8'%LOOK);print('look',LOOK,'mud',(C==1).sum(),'water',(C==2).sum())
