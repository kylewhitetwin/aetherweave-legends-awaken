"""My own world for the story map (Kyle, 30 Dec): land, water and biomes worked out as fields over 64 x 40 units."""
import numpy as np,math
from PIL import Image,ImageDraw
from scipy.ndimage import distance_transform_edt as edt,map_coordinates as mc,gaussian_filter as gf
Q=24;GW,GH=64*Q,40*Q
def spl(p,closed=True,n=14):
    o=[];m=len(p)
    for i in range(m if closed else m-1):
        g=lambda k:np.array(p[(i+k)%m] if closed else p[min(m-1,max(0,i+k))],float);a,b,c,d=g(-1),g(0),g(1),g(2)
        for k in range(n):t=k/n;o.append(tuple(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t**3)))
    return o
# Kyle's drawing, 30 Dec: the continent runs on off the map to the west and north, the southern one off the bottom
MAIN=[(-27.8,-2.7),(-29.6,-1.4),(-31.4,-.5),(-36,-.2),(-40,10),(-38,27),(-10,28),(12.5,26),(11.4,20.4),(9.4,18.4),(8.0,16.3),(7.6,14.2),(8.6,12.0),(12.6,9.6),(10.8,7.4),(13.8,5.0),(16.0,1.6),(15.4,-1.6),(14.0,-4.4),(12.2,-3.6),(9,-2.4),(5,-3.6),(0,-2.6),(-5,-3.2),(-10,-1.9),(-13.6,-2.6),(-16.6,-6.6),(-21.5,-8.4),(-25.6,-6.2)]
SOUTH=[(12.6,-3.8),(15.4,-5.0),(18.5,-4.6),(23,-5.8),(28.0,-7.4),(30.4,-11),(29.6,-15.6),(29.0,-18),(29.4,-26),(18,-30),(8.6,-26),(8.4,-20.4),(7.4,-17.6),(5.2,-13),(7.2,-9.2),(10,-6.0)]
EK=[(17.4,12.3),(20.5,14.9),(24.8,14.4),(28,11.5),(28.4,7.4),(25.6,3.8),(21.2,3.2),(18.2,5.4),(17.0,9)]
ISL=[(28.8,.4,1.35),(25.2,-1.6,1.1),(20.4,-.6,1.0),(-21.5,-14.6,1.9),(-13.6,-16.6,1.35),(-2.6,-12.4,1.2),(.2,-14.2,.7),(3.6,-9.0,.55),(17.0,17.0,.8)]
LAKE=(-12.2,5.0);LR=3.05;TLAKE=(-8.9,14.0);VOL=(-19.4,7.6);VOL2=(-23.6,11.4);LAG=(27.7,-13.4)
PL=dict(I=LAKE,II=(-2.6,10.8),III=(-11.6,13.9),IV=(-22.4,-1.4),V=(22.8,9.0),VI=(10.2,13.7),VII=(9.6,2.0),VIII=(13.1,-10.7),IX=(24.0,-13.4),X=(-1.2,1.9))
RIV=[([(-9.0,12.6),(-6.6,9.4),(-4.4,7.6),(0,7.8),(3.4,9.0),(7.0,8.6),(10.4,8.6),(13.6,8.6)],.15),([(11.6,-8.3),(14.2,-7.5),(17.0,-8.6),(19.0,-10.2),(21.4,-9.2),(24.2,-10.3),(27.2,-9.4),(32,-10.6)],.24),([(13.8,-15.2),(17.2,-15.6),(19.4,-13.6),(21.6,-12.2),(24.2,-10.3)],.16),([(17.6,-5.9),(18.6,-7.6),(19.0,-10.2)],.12),
 # the gorges of Intipacha
 ([(15.2,-8.0),(15.5,-9.7),(15.9,-11.3),(17.0,-12.5),(17.7,-13.8),(18.0,-15.2)],.13),([(10.4,-13.4),(12.2,-13.85),(13.5,-14.2),(13.9,-15.2)],.13)]
GORGE=RIV[1:3]+RIV[4:]
import spots as SP
ROAD,SEA=SP.ROAD,SP.SEA
def img(f):
    im=Image.new('L',(GW,GH),0);f(ImageDraw.Draw(im));return np.asarray(im)[::-1]>127     # row 0 = south
px=lambda p:[((x+32)*Q,GH-(y+20)*Q) for x,y in p]
def field(mask):return (edt(mask)-edt(~mask))/Q
rng=np.random.default_rng(7);TAB=rng.permutation(4096);ANG=rng.random(4096)*2*np.pi
def pn(x,y,s=0):
    x=np.asarray(x,float)+s*17.3;y=np.asarray(y,float)+s*9.1;xi=np.floor(x).astype(int);yi=np.floor(y).astype(int);u=x-xi;v=y-yi
    def g(i,j):a=ANG[TAB[(TAB[(xi+i)&4095]+yi+j)&4095]];return np.cos(a)*(u-i)+np.sin(a)*(v-j)
    f=lambda t:t*t*t*(t*(t*6-15)+10);a=g(0,0)*(1-f(u))+g(1,0)*f(u);b=g(0,1)*(1-f(u))+g(1,1)*f(u);return (a*(1-f(v))+b*f(v))*1.5
def fbm(x,y,s=0,o=4):return sum(pn(x*2**k,y*2**k,s+k*3)*.5**k for k in range(o))
ss=lambda t:(lambda q:q*q*(3-2*q))(np.clip(t,0,1))
def poly(d,p):d.polygon(px(spl(p)),fill=255)
def lm(d):
    poly(d,MAIN);poly(d,SOUTH);poly(d,EK)
    for x,y,r in ISL:d.ellipse([(x-r+32)*Q,GH-(y+r*.8+20)*Q,(x+r+32)*Q,GH-(y-r*.8+20)*Q],fill=255)
SD=field(img(lm))
def rivers(d):
    for p,w in RIV:
        q=px(spl(p,False));d.line(q,fill=255,width=3)
RD=edt(~img(rivers))/Q
RW=np.full((GH,GW),.15)   # how wide the nearest river is
yy,xx=np.mgrid[0:GH,0:GW];wx=(xx+.5)/Q-32;wy=(yy+.5)/Q-20
best=np.full((GH,GW),9e9)
for p,w in RIV:
    m=edt(~img(lambda d:d.line(px(spl(p,False)),fill=255,width=3)))/Q;k=m<best;RW[k]=w;best[k]=m[k]
ROD=edt(~img(lambda d:[d.line(px(spl(p,False)),fill=255,width=2) for p in ROAD]))/Q
RIDGE=[(12.6,-5.8),(10.8,-8.4),(9.2,-11.4),(8.9,-14.2),(9.8,-17.0),(10.4,-24)]
VIS=edt(~img(lambda d:[d.line(px([(x,y+.1),(x,y-1.35)]),fill=255,width=3) for x,y in list(SP.ST.values())+list(SP.SPOTS.values())+list(SP.FINDS.values())]))/Q   # keep what stands before a stone low
SIERRA=[(-29.6,17.2,2.6,1.6),(-26.4,18.8,2.4,1.3),(-31.4,13.4,2.3,1.4),(-23.0,20.0,2.0,.9),(-32,20,2.6,1.8)];PEAKS=[(12.7,-6.0,1.4,1.5),(12.2,-7.4,1.7,2.7),(10.7,-8.6,1.9,3.5),(10.5,-10.9,1.55,3.5),(8.9,-9.8,1.8,2.7),(8.6,-12.0,2.0,3.1),(9.8,-12.9,1.6,3.0),(8.0,-14.2,1.7,2.4),(10.6,-15.3,1.8,2.9),(8.7,-16.4,1.7,2.2),(12.3,-16.8,1.7,2.3),(10.0,-18.1,1.9,2.7),(14.7,-17.3,1.6,1.9),(12.2,-19.3,1.9,2.4),(16.8,-17.9,1.5,1.4),(9.9,-20.6,1.9,2.5),(14.6,-20.2,1.8,1.9),
 (13.4,-8.6,1.35,2.9),(14.7,-8.75,.95,1.9),(17.4,-6.9,1.3,1.8),(18.4,-9.0,1.05,1.4),(17.6,-11.2,.85,1.0)]
RG=edt(~img(lambda d:d.line(px(spl(RIDGE,False)),fill=255,width=2)))/Q
def smp(F,x,y):return mc(F,[(np.asarray(y)+20)*Q-.5,(np.asarray(x)+32)*Q-.5],order=1,mode='nearest')
B=dict(gold=[(-25,13),(-18.5,13.6),(-28,6),(-22,5.5),(-31,3),(-30,17),(-22,19)],farm=[(-22.5,-2.5),(-18,-3.4),(-26,-1.5)],green=[(-13.5,4.5),(-15.5,1.0),(-10,8)],pine=[(-11.5,15.6),(-7,14.6),(-14,13.6),(-12,19.6),(-5,19)],jungle=[(-3,11.4),(1.6,12.6),(-6.4,8.4),(1.0,8.6),(5.4,12.2),(4,18),(9,19.6)],desert=[(-1,1.4),(-6,-.4),(4.2,3.0),(3.4,-1.6)],swamp=[(10,2.0),(8.2,6.6),(13.4,2),(11,8.8)],lime=[(22.5,9),(27,0),(21,0)],rain=[(23,-12),(19,-7.5),(27,-15),(17,-16),(19,-20),(26,-20)],andes=[(9.4,-12),(12.0,-6.6),(9,-16.4),(10.5,-20),(13.5,-10),(16,-9),(15.5,-12),(13,-15),(15.5,-16.8),(14,-19)],isle=[(-21.5,-14.6),(-13.6,-16.6),(-2,-13)])
BN=list(B);REL=dict(gold=.34,farm=.14,green=.22,pine=.34,jungle=.30,desert=.12,swamp=.06,lime=.20,rain=.16,andes=.5,isle=.4)
def biomes(x,y):
    qx=x+fbm(x*.35,y*.35,1,3)*1.7;qy=y+fbm(x*.35,y*.35,5,3)*1.7
    D=np.stack([np.min([np.hypot(qx-a,qy-b) for a,b in B[n]],0) for n in BN]);W=np.exp(-(D-D.min(0))*2.4);return W/W.sum(0)
def build(x,y,BIG=1.0,places=()):
    """height, colour (sRGB), water depth, biome weights for arrays of points"""
    cx=x+fbm(x*.5,y*.5,2,3)*.55;cy=y+fbm(x*.5,y*.5,8,3)*.55;sd=smp(SD,cx,cy)+fbm(x*1.9,y*1.9,4,3)*.20
    W=biomes(x,y);w=lambda n:W[BN.index(n)]
    n1=fbm(x*.42,y*.42,11);n2=fbm(x*1.1,y*1.1,12);rel=sum(REL[n]*w(n) for n in BN)
    inl=ss(sd/2.2);shore=.10*ss(sd/.18)+.14*ss((sd-.3)/.35)*(1-.7*w('swamp'))
    h=shore+inl*rel*(1.0+1.9*fbm(x*.30,y*.30,11,2)+.35*n2)
    h=np.where(sd>.35,np.maximum(h,.07+.10*ss((sd-.35)/.8)),h)   # no stray ponds
    # canyon land: stepped mesas
    t=fbm(x*.42+3,y*.55,21,4)*1.25+.32;st=np.clip(t,0,1)*4;f=np.floor(st);ste=(f+ss((st-f-.72)/.28))/4;vis=ss((smp(VIS,x,y)-.55)/.9);mesa=ste*1.45*w('desert')*ss((sd-.6)/.8)*vis;h+=mesa
    # the great range
    r=smp(RG,x,y);pk=np.exp(-(r/2.2)**2);h+=pk*.55*ss(sd/1.0);top=np.zeros_like(h)
    for i,(a,b,R0,H0) in enumerate(PEAKS+SIERRA):
        dx,dy=x-a,y-b;d=np.hypot(dx,dy);an=np.arctan2(dy,dx);rg=pn(np.cos(an)*2.3+i*5,np.sin(an)*2.3+d*.25,33)+.45*pn(np.cos(an)*6+i*3,np.sin(an)*6+d*.5,34);q=d/(R0*(1+.42*rg));top=np.maximum(top,H0*np.clip(1-q,0,1)**1.12)
    top=top+.10*fbm(x*1.5,y*1.5,35,3)*ss(top/.5);top=top*(.12+.88*vis);h=np.where(top>.02,h+top*ss(sd/.5),h);pk=np.maximum(pk,ss(top/.6))
    # volcano skirts
    for (a,b),k in((VOL,.5),(VOL2,.35)):h+=k*np.exp(-(np.hypot(x-a,y-b)/3.0)**2)
    flat=np.ones_like(h)
    for (a,b),rr in places:
        d=np.hypot(x-a,y-b)-rr;k=ss(d/1.1+.12);h=h*k+.24*(1-k);flat=np.minimum(flat,k)
    wet=np.zeros_like(h)
    for (a,b),R0 in((LAKE,LR*(1.28 if BIG>1.2 else 1)),(TLAKE,1.45),(LAG,.85)):
        d=np.hypot((x-a),(y-b)*1.05)-R0*(1+.07*pn(np.arctan2(y-b,x-a)*2,R0,3));k=ss((d+.05)/1.3);h=np.where(d<1.3,h*k,h)-.35*ss(-d/.35+.2);wet=np.maximum(wet,-d)
    rv=smp(RD,x+fbm(x*1.3,y*1.3,41,2)*.22,y+fbm(x*1.3,y*1.3,42,2)*.22);rw=smp(RW,x,y)*(1.6 if BIG>1.2 else 1.15);k=ss((rv-rw*.8)/(.55+pk*.9));h=np.where(sd>0,h*k-.12*(1-ss((rv-rw*.55)/(rw*.5))),h)
    # swamp pools
    pool=ss((fbm(x*.8,y*.8,51,3)-.16)/.12)*w('swamp')*ss((sd-.5)/.5)*ss((smp(VIS,x,y)-.45)/.3)*ss((smp(ROD,x,y)-.3)/.3);pool=ss((pool-.35)/.25);h=h*(1-pool)-.08*pool
    rod=smp(ROD,x,y);k=ss((rod-.12)/.7);dry=h>0;h=np.where(dry,h*(.45+.55*k)+.03*(1-k),h);k=ss((smp(VIS,x,y)-.35)/.8);h=np.where(dry&(h>.26),.26+(h-.26)*(.2+.8*k),h)
    # the high shelf Intipacha stands on, cut by gorges
    base=h;pl=ss((1-np.hypot((x-13.9)/4.9,(y+11.6)/5.6)-.05*pn(x,y,71))/.24)*ss((sd-.2)/.9);cut=ss((rv-rw*1.05)/.30);h=np.where((h>0)|(rv<1),h+.85*pl*cut,h);gor=pl*(1-ss((rv-rw-.28)/.22))
    h=np.where(sd<0,np.minimum(h,0)-.25*ss(-sd/.5)-.02,h)
    # ---- colour
    c=lambda *q:np.array(q,float)[:,None] if h.ndim==1 else np.array(q,float).reshape(3,*([1]*h.ndim))
    v1=fbm(x*2.2,y*2.2,61,4);v2=fbm(x*.9,y*.9,62,3);mix=lambda a,b,t:a*(1-t)+b*t
    ang=.5;u_=(x*math.cos(ang)+y*math.sin(ang))/.95;q_=(-x*math.sin(ang)+y*math.cos(ang))/.72;cell=TAB[(TAB[np.floor(u_).astype(int)&4095]+np.floor(q_).astype(int))&4095]%6;pal=np.array([(.78,.68,.22),(.52,.64,.20),(.38,.55,.18),(.86,.74,.34),(.62,.50,.24),(.46,.62,.26)]).T[:,cell]
    edge=np.minimum(np.abs(u_-np.round(u_))*.95,np.abs(q_-np.round(q_))*.72);furrow=.5+.5*np.sin((np.where(cell%2==0,u_*.95,q_*.72))*44);pal=pal*(.93+.09*furrow);pal=mix(c(.50,.42,.20),pal,ss((edge-.02)/.03))
    BC=dict(gold=mix(c(.88,.70,.30),c(.70,.66,.28),ss(v2+.45)),farm=pal,green=mix(c(.50,.66,.22),c(.66,.72,.28),ss(v2+.5)),pine=mix(c(.26,.44,.24),c(.36,.50,.24),ss(v2+.5)),jungle=mix(c(.24,.52,.18),c(.36,.60,.20),ss(v2+.5)),swamp=mix(c(.38,.50,.24),c(.54,.58,.28),ss(v2+.5)),lime=mix(c(.42,.62,.24),c(.66,.70,.34),ss(v2+.4)),rain=mix(c(.17,.46,.18),c(.28,.56,.20),ss(v2+.5)),andes=mix(c(.58,.54,.30),c(.48,.56,.28),ss(v2+.5)),isle=mix(c(.36,.60,.22),c(.56,.68,.28),ss(v2+.5)))
    band=.5+.5*np.sin(h*21+n2*1.2);BC['desert']=mix(mix(c(.93,.66,.36),c(.88,.55,.28),ss(v2+.5)),mix(c(.76,.35,.19),c(.94,.72,.46),band),ss((mesa-.10)/.3)*.85)
    C=sum(BC[n]*w(n) for n in BN);C=C*(1+.10*v1)
    rock=mix(c(.50,.38,.30),c(.62,.50,.40),ss(v1+.5));up=np.maximum(ss((base-.85+.22*v1)/.4)*(pk>.05),gor*.9);C=mix(C,rock,up);snow=ss((base-2.3+.6*v1)/.3)*(pk>.05);C=mix(C,c(.95,.97,1.0),snow)
    return dict(h=h,c=np.clip(C,0,1),sd=sd,wet=wet,rv=rv,rw=rw,rod=rod,W=W,flat=flat,mesa=mesa,pk=pk,pool=pool,plat=pl)
def water(x,y,T):
    d=np.maximum(-T['sd'],0);inland=(T['sd']>0);v=fbm(x*.7,y*.7,71,3);c=lambda *q:np.array(q,float).reshape(3,*([1]*x.ndim));mix=lambda a,b,t:a*(1-t)+b*t
    C=mix(c(.55,.93,.84),c(.16,.76,.76),ss(d/.55));C=mix(C,c(.06,.56,.70),ss((d-.5+.4*v)/1.3));C=mix(C,c(.05,.36,.58),ss((d-1.7+.9*v)/2.6));C=mix(C,c(.04,.27,.48),ss((d-4.5+v)/4))
    lk=mix(c(.42,.84,.80),c(.08,.48,.66),ss(T['wet']/.7));rvc=c(.20,.66,.78);I=np.where(T['wet']>0,lk,np.where(T['pool']>.3,c(.26,.58,.52),rvc));C=np.where(inland,I,C)
    n=fbm(x*2.6,y*2.6,72,3);foam=np.exp(-((d-.10-.05*n)/.045)**2)+.55*np.exp(-((d-.36-.12*n)/.035)**2)*ss(n*2+.6)+.3*np.exp(-((d-.72-.2*n)/.03)**2)*ss(n*2+.2)
    foam=np.where(inland,.5*np.exp(-((T['wet']-.06)/.05)**2)*(T['wet']>0),foam);return np.clip(mix(C,c(1,1,1),np.clip(foam,0,1)*.85),0,1)
if __name__=='__main__':
    x,y=np.meshgrid(np.linspace(-32,32,1600),np.linspace(20,-20,1000));T=build(x,y,2,[(PL[k],2) for k in PL if k not in('I','VI')]);C=np.where(T['h']>0,T['c'],water(x,y,T))
    gy,gx=np.gradient(T['h'],.04);sh=np.clip(1+.55*(-gx*.7+gy*.7),.45,1.4);sh=np.where(T['h']>0,sh,1);sand=(T['sd']<.42)&(T['h']>0)&(T['h']<.2);C=np.where(sand,np.array((.96,.85,.60))[:,None,None],C);rd=(T['rod']<.13)&(T['h']>0);C=np.where(rd,np.array((.93,.82,.60))[:,None,None],C)
    Image.fromarray((np.clip(C*sh,0,1).transpose(1,2,0)*255).astype('uint8')).save('/tmp/wm/terra.png')
