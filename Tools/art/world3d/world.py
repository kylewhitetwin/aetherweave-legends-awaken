import sys,math,random;sys.path.insert(0,'/tmp/cm')
import bpy,city,numpy as np
from mathutils import Vector,Euler,noise
from PIL import Image,ImageDraw,ImageFilter
R=random.Random(5);city.R=random.Random(9);A='/home/claude/aetherweave-legends-awaken/Assets/Aetherweave/Resources/MapArt/'
import os
VIEW=os.environ.get('VIEW','whole')   # which part of the world lies on the paper
C,S={'whole':((0,0),.2328),'middle':((-11.6,3.7),.58),'north':((-2.6,10.4),.62),'south':((17.6,-10.6),.62),'east':((19.5,5.5),.62),'coast':((4.6,3.4),.62)}[VIEW];HX,HZ=7.45,4.45;WHOLE=VIEW=='whole'
BIG=2.0 if WHOLE else 1.0;TB=1.65 if WHOLE else 1.0
IM=Image.open(A+'world_painting.bytes').convert('RGB');PX=np.asarray(IM.filter(ImageFilter.GaussianBlur(5)),float);PW,PH=IM.size
def pix(x,y):return PX[min(PH-1,max(0,int((.5-y/40)*PH))),min(PW-1,max(0,int((x/64+.5)*PW)))]
def paper(x,y):return (x-C[0])*S,(y-C[1])*S
def inside(x,y,m=.12):
    a,b=paper(x,y);return min(HX-abs(a),HZ-abs(b))-m
PLACES=[((-21.6,.8),1.5),((-1.7,9.2),1.0),((-1.9,3.0),1.6),((-10.9,13.6),1.5),((5.4,11.6),1.5),((7.8,2.4),1.4),((20.8,6.6),1.6),((11.9,-11.9),1.7),((24.6,-12.6),1.5)]
LAKE=(-12.8,4.8);VOL=(-18.75,5.5)
def land(x,y):p=pix(x,y);return p[2]<p[0]*.95+8 or p[1]>p[2]*1.08
def hgt(x,y):
    if not land(x,y):return 0
    d=min(1,max(0,(math.dist((x,y),LAKE)-3.1)/1.4));v=min(1,max(0,(math.dist((x,y),VOL)-2)/1.2));e=min(1,max(0,inside(x,y,0)/.9))
    tan=min(1,max(0,(x+9.5)/3))*min(1,max(0,(6.2-y)/2.5))*min(1,max(0,(y+6.5)/2))
    n=noise.noise(Vector((x*.55,y*.8,1)));r=(1-abs(noise.noise(Vector((x*.45,y*.75,7)))*2))**2
    k=1
    for q,w in PLACES:k*=min(1,max(0,(math.dist((x,y),q)-w*BIG*.8)/1.0))
    return d*v*e*k*(.10+.10*n+tan*.62*max(0,r-.15))
# --- city.py's pieces, placed small on the paper
_add=city.add;XF=[0,0,0,1,0];BG=[1]
def add(mat,vs,fs,*a,**k):
    _add(mat,vs,fs,*a,**k);V=city.M[mat][0];n=len(vs);ox,oy,oz,s,t=XF;c,q=math.cos(t),math.sin(t)
    V[-n:]=[(ox+s*(x*c-y*q),oy+s*(x*q+y*c),oz+s*z) for x,y,z in V[-n:]]
city.add=add
def at(x,y,s,turn=0,lift=0):a,b=paper(x,y);XF[:]=[a,b,hgt(x,y)*S+lift*S,s*S*BG[0],turn]
city.M.clear()
def isle(r,mat,col,h=.5,n=26,wob=.08):
    p=[(math.cos(i*2*math.pi/n)*r*(1+R.uniform(-wob,wob)),math.sin(i*2*math.pi/n)*r*(1+R.uniform(-wob,wob))) for i in range(n)]
    v=[(a*1.08,b*1.08,0) for a,b in p]+[(a,b,h) for a,b in p];city.add(mat,v,[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]+[tuple(range(n,2*n))],col)
def tonatitlan():
    k=.0128*(1.5 if WHOLE else 1);at(*LAKE,k);isle(134,'roof',(1.05,1,.8),h=7,wob=.04);XF[2]+=7*k*S;c=city;base=list(XF);c.KEEP=[(0,-116),(0,-113)]
    c.cyl(0,0,0,4,122,121,'stone',30,(1.05,1.03,.98))
    for i in range(30):   # a low white wall round the island, towers at the four roads
        a0,a1=i*2*math.pi/30,(i+1)*2*math.pi/30;p,q=(math.cos(a0)*121,math.sin(a0)*121),(math.cos(a1)*121,math.sin(a1)*121);k2=.955
        v=[(*p,3),(*q,3),(q[0]*k2,q[1]*k2,3),(p[0]*k2,p[1]*k2,3)];v+=[(x,y,12) for x,y,_ in v];c.add('plaster',v,[(0,1,5,4),(2,3,7,6)]);c.add('red',v,[(4,5,6,7)])
    def put(f,x,y,z,s):XF[:]=[base[0]+x*k*S,base[1]+y*k*S,base[2]+z*k*S,k*s*S,0];f()
    put(c.temple,0,168,4,2.45)
    yard=c.crowd;c.crowd=lambda *a,**q:None
    for f,x,y in((c.potters,-82,-48),(c.feathers,-72,72),(c.masons,82,-48),(c.fishers,72,72)):put(lambda:f(0,0),x,y,4,1.5)
    c.crowd=yard
    def hall():
        c.box(-26,-11,26,14,0,2.5,'stone');c.fr(-22,-3,22,11,2.5,10,.3,'plaster')
        for i in range(8):c.box(-20+i*5.2,-6,-17.6+i*5.2,-4,2.5,9,'plaster')
        c.box(-24,-7,24,13,9,12,'stone');c.band(-24.1,-7.1,24.1,13.1,9,12);c.fr(-23,-6,23,12,12,14,1,'red')
    put(hall,0,82,4,1.35)
    for i in range(400):
        q,rr=R.uniform(0,6.283),110*math.sqrt(R.random());x,y=math.cos(q)*rr,math.sin(q)*rr
        if (abs(x)<60 and -110<y<48) or (abs(x)<38 and y>40) or any(abs(x-a)<30 and abs(y-b)<31 for a,b in((-82,-50),(-72,72),(82,-50),(72,72))) or any(math.dist((x,y),q)<17 for q in HS):continue
        HS.append((x,y));put(lambda:R.choice([c.house,c.house,c.thatched,c.garden_house])(0,0),x,y,4,1.35)
    for i in range(40):
        q=i*2*math.pi/40+.07
        if min(abs(math.cos(q)),abs(math.sin(q)))<.12:continue
        put(lambda:c.tree(0,0,R.uniform(3.4,4.8)),math.cos(q)*130,math.sin(q)*130,0,1.7)
    for ang in(0,math.pi/2,math.pi,-math.pi/2):
        XF[:]=[base[0]+math.cos(ang)*118*k*S,base[1]+math.sin(ang)*118*k*S,base[2]-6*k*S,k*S,ang];c.box(0,-7,92 if ang in(0,math.pi) else 78,7,0,8,'stone')
        for sg in(-1,1):XF[2]=base[2];c.fr(-9,sg*13-6,3,sg*13+6,0,22,1,'stone');c.fr(-11,sg*13-8,5,sg*13+8,22,30,6,'red')
HS=[]
def mountain(x0,y0,Rw,Hw,seed,lava_on,snow=.80,n=110,m=34):
    a,b=paper(x0,y0);v=[];col=[];Rb=Rw*S;H=Hw*S;cr=.30*S*(BIG if lava_on else .16)
    for j in range(m+1):
        t=j/m
        for i in range(n):
            q=i*2*math.pi/n;rid=noise.noise(Vector((math.cos(q)*3.2+seed,math.sin(q)*3.2,t*1.3)))+.5*noise.noise(Vector((math.cos(q)*8+seed,math.sin(q)*8,t*2)))
            r=Rb*(1-t)**(1.45 if lava_on else 1.15)*(1+(.30 if lava_on else .48)*rid*(1-t*.6))+cr*t**.6;z=H*t+.05*rid*S*2*(t*(1-t)*4)*Rw/2.7
            v.append((a+math.cos(q)*r,b+math.sin(q)*r,z));lava=0
            if lava_on:
                lava=max(0,1-abs(((q-4.3+.35*math.sin(t*7))%6.283)-.0)*7) if t>.42 else 0;lava=max(lava,max(0,1-abs((q-5.35-.25*math.sin(t*9)))*8) if t>.62 else 0)
            base=np.array((.150,.075,.045)) if lava_on else np.array((.22,.15,.10));rock=base*(1+1.5*rid)+np.array((.045,.025,.018));gr=np.array((.20,.26,.08))
            c=rock*(1-max(0,.22-t)*4)+gr*max(0,.22-t)*4 if t<.22 else rock
            if t>snow+.22*rid and lava<.3:c=np.array((.60,.57,.56) if lava_on else (.80,.82,.88))*(1+.2*rid)
            col.append((np.clip(c*(1-lava)+np.array((2.4,.42,.05))*lava,0.01,3),lava))
    f=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(m) for i in range(n)]+[tuple(range(m*n,m*n+n))];return v,f,col,(a,b,H)
PEAKS=[(.689,.352,1.5,2.9),(.671,.305,1.7,3.0),(.660,.262,1.6,2.6),(.640,.222,1.8,3.2),(.643,.165,1.7,3.0),(.612,.170,1.4,2.0),(.628,.108,1.7,2.7),(.602,.112,1.3,1.8),(.662,.088,1.4,2.0),(.70,.075,1.3,1.7)]
def peaks():
    o=[]
    for i,(u,w,r,h) in enumerate(PEAKS):
        x,y=(u-.5)*64,(w-.5)*40
        if inside(x,y)>r*S*.8:o.append(mountain(x,y,r*1.15,h,i*3.7,False,.60,64,20))
    return o
def seen(x,y,w=1.2):return inside(x,y)>w*BIG*S*.75
def ring(b,s,n,rad,lo,hi,skip=lambda a:False,palmy=.25):
    c=city
    for i in range(n):
        a=i*2*math.pi/n+.13
        if skip(a):continue
        XF[:]=[b[0]+math.cos(a)*rad*s*S,b[1]+math.sin(a)*rad*s*S,b[2],s*S,0];(c.palm(0,0,hi*1.7) if R.random()<palmy else c.tree(0,0,R.uniform(lo,hi)))
def pyramid(ss,H,mat,col,z=1,lip='plaster',lipc=(1,1,1),w=4,bal='plaster',front=0):
    c=city;z0=z
    for q in ss:c.fr(-q,-q,q,q,z,z+H-1,.8,mat,col);p=q-.5;c.box(-p,-p,p,p,z+H-1,z+H,lip,lipc);z+=H
    st=int((z-z0)/.9);y0=-ss[0]-7;y1=-ss[-1]+.4
    for i in range(st):c.box(-w,y0+(y1-y0)*i/st,w,y1,z0+(z-z0)*i/st-z0,z0+(z-z0)*(i+1)/st,'stone',(1.2,1.13,1),shade=.6)
    for sg in(-1,1):p,q=sorted((sg*w,sg*(w+1.9)));c.add(bal,[(p,y0-1,0),(q,y0-1,0),(q,y1,0),(p,y1,0),(p,y0-1,2),(q,y0-1,2),(q,y1,z+1.2),(p,y1,z+1.2)],[(0,1,5,4),(1,2,6,5),(3,0,4,7),(4,5,6,7)])
    return z
def tetzcatlan(x,y):
    s=.030*BIG;c=city;at(x,y,s);isle(42,'roof',(1.08,1.02,.86),h=2,wob=.08);XF[2]+=2*s*S;b=list(XF);W=(1.05,1.03,.98)
    XF[1]+=10*s*S;z=pyramid([17,13.4,9.8,6.4],4.2,'plaster',(1,.97,.9),0,'white',(1,1,1),3.6);c.fr(-4.6,-3.8,4.6,4.6,z,z+5.6,.3,'plaster');c.band(-4.5,-3.7,4.5,4.5,z+4,z+5.6,'fretb');c.box(-5,-4.2,5,5,z+5.6,z+6.8,'white');c.door(0,-3.8,2.4,3.6,z)
    H=[]
    for i in range(300):
        q,w=R.uniform(-36,27),R.uniform(-34,34)
        if math.hypot(q,w)>37 or(abs(q)<23 and -16<w<30) or any(math.dist((q,w),k)<10.4 for k in H):continue
        H.append((q,w));XF[:]=[b[0]+q*s*S,b[1]+w*s*S,b[2],s*.82*S,0];R.choice([c.house,c.garden_house,c.house])(0,0)
    for w in(-12,-2,8):XF[:]=b;c.box(34,w-1.2,50,w+1.2,1,1.8,'wood',(1.3,1.1,.9))
    ring(b,s,26,42,3.4,5,lambda a:math.cos(a)>.75)
def chalchapan(x,y):
    s=.040*BIG;c=city;at(x,y,s);n=30;v=[(math.cos(i*.2094)*33*(1+R.uniform(-.06,.06)),math.sin(i*.2094)*31*(1+R.uniform(-.06,.06)),.5) for i in range(n)]
    c.add('roof',[(p*1.06,q*1.06,.3) for p,q,_ in v],[tuple(range(n))],(1,.9,.6));c.add('teal',v,[tuple(range(n))],(1.2,1.9,1.9));b=list(XF)
    def hut(q,w,k,t):
        XF[:]=[b[0]+q*s*S,b[1]+w*s*S,b[2],s*k*S,t]
        for i in(-5,0,5):
            for j in(-3.6,3.6):c.cyl(i,j,0,5,.35,.35,'wood',5)
        c.box(-6.4,-5.4,6.4,5,4.4,5,'wood',(1.5,1.25,1));c.fr(-5,-3.4,5,3.6,5,8.6,.1,'wood',(1.2,.95,.75));c.door(0,-3.35,2,2.9,5)
        c.add('thatch',[(-6.6,-5,8.2),(6.6,-5,8.2),(6.6,5.2,8.2),(-6.6,5.2,8.2),(-5.6,.1,14),(5.6,.1,14)],[(0,1,5,4),(1,2,5),(2,3,4,5),(3,0,4)],(1.25,1.2,1.05));c.box(-5.7,-.4,5.7,.6,13.7,14.4,'wood')
    for q in((-9,14,1.45,.1),(12,15,.8,-.1),(18,1,1.05,.15),(-1,0,.95,-.05),(-19,-4,1.1,.1),(10,-14,1.1,-.1)):hut(*q)
    XF[:]=b;P=[(-22,-15),(-12,-10),(-3,-8),(6,-5),(14,-3)]
    for p,q in zip(P,P[1:]):
        for i in range(5):t=(i+.5)/5;c.box(p[0]+(q[0]-p[0])*t-1,p[1]+(q[1]-p[1])*t-1.5,p[0]+(q[0]-p[0])*t+.9,p[1]+(q[1]-p[1])*t+1.5,4,4.5,'wood',(1.6,1.3,1))
    c.canoe(-6,-22,.4);c.canoe(24,-12,1.2);ring(b,s,20,33,3.4,5,lambda a:-2.2<a-6.283*(a>3.6)<-.9,.5)
def olmec(x,y):
    s=.064*BIG;c=city;at(x,y,s);isle(27,'leaf',(1.15,1.05,.8),h=.8,wob=.1);b=list(XF);G=(.36,.42,.47);D2=(.19,.23,.27)
    for q,w,t,k in((-14,-4,.12,1.0),(0,3,0,1.1),(14,-2,-.12,1.0)):
        XF[:]=[b[0]+q*s*S,b[1]+w*s*S,b[2],s*2.05*k*S,t];m='white'
        c.ell(0,.6,2.6,3.3,2.8,2.9,m,G);c.ell(0,-1.9,2.7,1.8,1.6,1.05,m,G);c.ell(0,-1.7,.65,1.5,1.6,.6,m,G);c.box(-1.1,-3.1,1.1,-.6,1.1,1.75,'dark')
        for sg in(-1,1):
            c.ell(sg*2.35,1.2,4.9,.85,.55,.85,m,G);c.ell(sg*2.3,.75,4.9,.42,.3,.45,m,D2);c.ell(sg*1.25,-1.5,3.75,.62,.4,.34,m,D2);c.ell(sg*1.25,-1.35,4.2,.85,.5,.26,m,G);c.box(sg*.85-.2,-3.4,sg*.85+.2,-2.95,.95,2.0,m,(1,1,.95))
            for a,e,f,r in((2.75,-.6,3.1,.42),(3.05,.5,2.4,.45),(2.5,.2,4.05,.4),(1.35,-.2,5.1,.4),(.5,.5,5.4,.36)):c.ell(sg*a*.93,e,f*.95,r,r*.9,r*.6,m,D2)
        c.ell(0,-3.45,3.05,.6,.35,.36,m,D2);c.blob(R.uniform(-1.5,1.5),1.6,5.1,.9,'leaf');c.blob(2.4,2,3.8,.8,'leaf')
    for i in range(16):XF[:]=b;c.blob(R.uniform(-23,23),R.uniform(-20,-12),1,R.uniform(.8,1.8),'leaf',(1.2,1.2,.8))
    ring(b,s,18,27,3,4.4,lambda a:-2.6<a-6.283*(a>3.6)<-.5)
def ekchan(x,y):
    s=.038*BIG;c=city;at(x,y,s);isle(36,'roof',(1.12,1.05,.88),h=1,wob=.08);b=list(XF)
    XF[0]-=10*s*S;XF[1]+=4*s*S;z=pyramid([18,14.8,11.6,8.4],4.4,'white',(1,.95,.85),1,'white',(1.05,1.02,.95),3.8,'plaster')
    c.fr(-6.4,-5,6.4,5.6,z,z+5,.2,'white',(1,.95,.85))
    for i in(-4.4,-1.5,1.5,4.4):c.box(i-.8,-5.4,i+.8,-4.9,z,z+3.6,'dark' if abs(i)<2 else 'red')
    c.box(-7,-5.8,7,6.2,z+5,z+6.6,'white',(1.05,1.02,.95));c.band(-7.1,-5.9,7.1,6.3,z+5.1,z+6.5,'fretg')
    XF[:]=b;XF[0]+=20*s*S;XF[1]+=6*s*S
    c.cyl(0,0,1,3.4,10.5,10.2,'white',22,(1,.96,.88));c.cyl(0,0,3.4,5.4,8.6,8.4,'white',22,(1,.96,.88));c.cyl(0,0,5.4,13,6.3,6,'white',22,(1,.96,.88));c.cyl(0,0,13,14.4,6.8,6.8,'plaster',22);c.cyl(0,0,11.4,12.8,6.12,6.05,'blue',22,cap=False);c.dome(0,0,14.4,6.2,'white',(1.02,1,.95),20);c.box(-.7,-6.4,.7,0,15,19.8,'dark');c.door(0,-6.3,2,3.2,5.4)
    XF[:]=b
    for q,w in((8,-18),(20,-14),(28,-6),(-24,-20)):XF[:]=[b[0]+q*s*S,b[1]+w*s*S,b[2],s*.75*S,0];c.thatched(0,0)
    ring(b,s,24,35,3.4,5,palmy=.4)
def intipacha(x,y):
    s=.040*BIG;c=city;at(x,y,s);n=26;b=list(XF);wob=[1+R.uniform(-.09,.09) for i in range(n)];z=0;K=7
    for t in range(K):   # terraces: stone wall, green step
        r0=34-t*3.3;v=[(math.cos(i*2*math.pi/n)*r0*wob[i],math.sin(i*2*math.pi/n)*r0*.92*wob[i],z) for i in range(n)];h=3.0;v+=[(p*.975,q*.975,z+h) for p,q,_ in v]
        c.add('stone' if t else 'darkstone',v,[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],(.95,.9,.82));c.add('leaf' if t<K-1 else 'stone',v[n:],[tuple(range(n))],(1.35,1.35,.75) if t<K-1 else (1.05,1,.9));z+=h
    H=[]
    for i in range(200):
        a,q=R.uniform(0,6.28),12.5*math.sqrt(R.random());p,w=math.cos(a)*q,math.sin(a)*q
        if any(math.dist((p,w),k)<6.6 for k in H):continue
        H.append((p,w));XF[:]=[b[0]+p*s*S,b[1]+w*s*S,b[2]+z*s*S,s*.8*S,R.uniform(-.2,.2)];c.fr(-3.4,-2.3,3.4,2.3,0,3.2,.15,'stone',(.95,.9,.85));c.add('thatch',[(-4.1,-3.2,2.9),(4.1,-3.2,2.9),(4.1,3.2,2.9),(-4.1,3.2,2.9),(-3.4,0,7),(3.4,0,7)],[(0,1,5,4),(1,2,5),(2,3,4,5),(3,0,4)]);c.door(0,-2.25,1.4,2.2)
    for t in(1,3,5):
        for i in range(9):a=i*.7+t;rr=33-t*3.3;XF[:]=[b[0]+math.cos(a)*rr*s*S,b[1]+math.sin(a)*rr*.92*s*S,b[2]+(t*3)*s*S,s*S,0];c.blob(0,0,.8,1.5,'leaf',(1,1.05,.8))
    XF[:]=b   # the rope bridge to the lone rock
    v=[];m=12
    for j,(rr,zz) in enumerate(((9,0),(7.5,8),(5,16),(4,22))):v+=[(50+math.cos(i*.5236)*rr*(1+R.uniform(-.12,.12)),4+math.sin(i*.5236)*rr*(1+R.uniform(-.12,.12)),zz) for i in range(m)]
    c.add('darkstone',v,[(j*m+i,j*m+(i+1)%m,(j+1)*m+(i+1)%m,(j+1)*m+i) for j in range(3) for i in range(m)],(1,.95,.9));c.add('leaf',v[3*m:],[tuple(range(m))],(1.3,1.3,.8))
    for i in range(16):
        t=(i+.5)/16;p=14+(46-14)*t;zz=21.6-5*math.sin(math.pi*t);w=1+3*t;c.box(p-.75,w-1.7,p+.75,w+1.7,zz,zz+.4,'wood',(1.6,1.3,1))
        for e in(-1.7,1.7):c.box(p-1.05,w+e-.12,p+1.05,w+e+.12,zz+2.2,zz+2.5,'thatch')
    for p,w in((13.6,1),(46.5,4)):
        for e in(-2.2,2.2):c.box(p-.8,w+e-.8,p+.8,w+e+.8,20,26,'stone')
def paranatuba(x,y):
    s=.036*BIG;c=city;at(x,y,s);isle(32,'leaf',(1.05,.95,.7),h=.8,wob=.1);b=list(XF);G=(.92,.92,.66)
    XF[1]+=4*s*S;z=pyramid([19,15.8,12.6,9.4,6.4],4.0,'stone',G,1,'stone',(1,1,.75),4,'stone')
    c.fr(-4.6,-4,4.6,4.4,z,z+4.4,.3,'stone',G);c.door(0,-4,2.4,3.2,z);c.box(-5,-4.4,-1,4.8,z+4.4,z+5.8,'stone',G);c.box(1.6,-2,5,4.8,z+4.4,z+5.2,'stone',G);p=list(XF)
    for i in range(46):   # the forest has grown over it
        t=R.randint(0,4);q=[19,15.8,12.6,9.4,6.4][t]-1.2;a=R.choice([(-q,R.uniform(-q,q)),(q,R.uniform(-q,q)),(R.uniform(-q,q),-q),(R.uniform(-q,q),q)]);zz=1+4*(t+1)
        if abs(a[0])<5.5 and a[1]<0:continue
        c.blob(a[0],a[1],zz+.3,R.uniform(.9,2.2),'leaf',(R.uniform(.8,1.2),R.uniform(1,1.3),.8))
        if i%3==0:c.box(a[0]-.4,a[1]-.9 if a[1]<0 else a[1],a[0]+.4,a[1]-.6 if a[1]<0 else a[1]+.3,zz-3,zz,'leaf')
    for k,(rad,n) in enumerate(((31,24),(37,28))):ring(b,s,n,rad,4.4,7,(lambda a:-2.0<a-6.283*(a>3.6)<-1.1) if k==0 else (lambda a:-2.2<a-6.283*(a>3.6)<-.9),.3)
def tlaxcatlan(x,y):
    s=.030*BIG;c=city;at(x,y,s);isle(44,'roof',(1.02,.98,.5),h=7,wob=.1);XF[2]+=7*s*S;b=list(XF)
    XF[4]=.75;c.box(-9,-27,9,27,0,.6,'plaster',(1,.93,.75))
    for sg in(-1,1):
        p,q=sorted((sg*9,sg*17));c.box(p,-24,q,24,0,5,'stone',(1.05,1,.85));p,q=sorted((sg*12,sg*17));c.box(p,-24,q,24,5,8,'stone',(1.05,1,.85));p,q=sorted((sg*8.8,sg*9.6));c.box(p,-24,q,24,3.2,4.4,'red');c.banner(sg*15,-22,8,8,2.6,5);c.banner(sg*15,22,8,8,2.6,5)
    XF[4]=0
    for i in range(13):
        a=i*2*math.pi/13;q,w=math.cos(a)*35,math.sin(a)*34;XF[:]=[b[0]+q*s*S,b[1]+w*s*S,b[2],s*.85*S,0]
        if i==4:XF[3]=s*.62*S;z=c.tiers(0,0,[10,7,4.4],3.6,'stone',['fret'],(1.05,1,.85));c.fr(-3,-3,3,3,z,z+5,.3,'red')
        else:R.choice([c.house,c.garden_house,c.thatched])(0,0)
    for i in range(22):
        a=i*2*math.pi/22+.1;XF[:]=[b[0]+math.cos(a)*45*s*S,b[1]+math.sin(a)*44*s*S,b[2]-5*s*S,s*S,0];c.tree(0,0,R.uniform(4,6))
def village(x,y):
    s=.046*BIG;c=city;at(x,y,s);isle(20,'dark',(1.5,1.2,1),h=.5,wob=.12);b=list(XF)
    for q,w,t,k in((-9,5,.3,1),(5,8,-.25,1.35),(-6,-7,.15,1),(10,-4,-.3,.95)):
        XF[:]=[b[0]+q*s*S,b[1]+w*s*S,b[2],s*k*S,t];c.fr(-4,-2.6,4,2.6,0,3,.1,'wood',(.7,.55,.5));c.add('thatch',[(-5,-3.8,2.7),(5,-3.8,2.7),(5,3.8,2.7),(-5,3.8,2.7),(-3.6,0,6.6),(3.6,0,6.6)],[(0,1,5,4),(1,2,5),(2,3,4,5),(3,0,4)],(.42,.30,.24));c.door(0,-2.55,1.6,2.2)
    XF[:]=b
    for i in range(14):c.blob(R.uniform(-13,13),R.uniform(-13,13),.4,R.uniform(.5,1),'aw_gold' if i%4==0 else 'dark',(2.4,.9,.3) if i%4==0 else (1.2,1,1))
def ehecatepec(x,y):
    s=.043*BIG;c=city;at(x,y,s);isle(36,'roof',(1.0,.98,.6),h=1,wob=.09);z=1;G=(1.0,.98,.90);n=6;H=4.6
    for i in range(n):
        q=26-i*3.6;c.fr(-q,-q,q,q,z,z+H-1,.9,'darkstone',(1.05,1,.95));p=q-.5;c.box(-p,-p,p,p,z+H-1,z+H,'plaster',G);c.box(-p+1,-p+1,p-1,p-1,z+H,z+H+.05,'stone',(1.05,1,.9));z+=H
        for sg in(-1,1):c.pot(sg*(p-1.2),-p+1.2,z,.9)
    st=26;y0=-33;y1=-7
    for i in range(st):c.box(-4.4,y0+(y1-y0)*i/st,4.4,y1,z*i/st,z*(i+1)/st,'stone',(1.2,1.12,1),shade=.6)
    for sg in(-1,1):
        p,q=sorted((sg*4.4,sg*6.6));c.add('blue',[(p,y0-1,0),(q,y0-1,0),(q,y1,0),(p,y1,0),(p,y0-1,2),(q,y0-1,2),(q,y1,z+1.2),(p,y1,z+1.2)],[(0,1,5,4),(1,2,6,5),(3,0,4,7),(4,5,6,7)])
    c.cyl(0,.5,z,z+6,6.2,5.9,'plaster',18);c.cyl(0,.5,z+4,z+6,6.25,6.05,'fretb' if 0 else 'blue',18,cap=False);c.door(0,-5.6,2.8,4,z);c.cone(0,.5,z+6,7.4,7.5,'thatch',18);c.ell(0,.5,z+14,1.2,1.2,1.2,'white')
    b=list(XF)
    for i in range(16):
        a=i*.3927+.2
        if math.sin(a)<-.8:continue
        XF[:]=[b[0]+math.cos(a)*35*s*S,b[1]+math.sin(a)*35*s*S,b[2],s*S,0];(c.tree(0,0,R.uniform(3,4.6)) if R.random()<.7 else c.palm(0,0,8))
def ship(x,y,turn,s=.034):
    if inside(x,y)<.05:return
    c=city;a,b=paper(x,y);XF[:]=[a,b,.01,s*S*(1.7 if WHOLE else 1),turn];n=12;v=[]
    for i in range(n+1):
        t=i/n*2-1;w=3.4*(1-max(0,t)**2.2)*(1-.25*max(0,-t)**3);up=4.2+1.6*max(0,t)**2+3.6*max(0,-t-.35)**1.2*1.5
        for p,q in((-w,up),(-w*1.05,up*.5),(-w*.55,0),(w*.55,0),(w*1.05,up*.5),(w,up)):v.append((t*12,p,q))
    f=[(i*6+k,i*6+k+1,i*6+k+7,i*6+k+6) for i in range(n) for k in range(5)]+[(0,1,2,3,4,5)[::-1]];c.add('wood',v,[q[::-1] for q in f],(1.25,.95,.7))
    d=[];[d.extend([(i/n*24-12,-v[i*6][1]*-.95,3.4 if i>3 else 5.8),(i/n*24-12,v[i*6+5][1]*.95,3.4 if i>3 else 5.8)]) for i in range(n+1)]
    c.add('wood',d,[(i*2,i*2+2,i*2+3,i*2+1) for i in range(n)],(1.7,1.4,1.05))
    c.box(-12,-2.8,-7.5,2.8,5,8,'wood',(1.4,1,.7));c.band(-11.9,-3.1,-7.4,3.1,6.6,7.6,'fret')
    for mx,h,w in((4.5,17,4.6),(-3,21,5.6),(-9.5,15,3.6)):
        c.cyl(mx,0,3,h+3,.38,.2,'wood',7)
        for z0,z1,k in((5.4,h*.62,1),(h*.66,h,.72)):
            g=[];m=6
            for j in range(m+1):
                for i in range(m+1):p=i/m*2-1;q=j/m;g.append((mx+.5+2.3*(1-p*p)*math.sin(math.pi*min(1,q*.9+.1)),p*w*k*(1-.12*q),z0+(z1-z0)*q))
            c.add('plaster',g,[(j*(m+1)+i,j*(m+1)+i+1,(j+1)*(m+1)+i+1,(j+1)*(m+1)+i) for j in range(m) for i in range(m)],(1.05,1,.88));c.box(mx+.1,-w*k,mx+.45,w*k,z1-.1,z1+.25,'wood')
        c.add('red',[(mx,0,h+3),(mx-3.6,0,h+2.4),(mx,0,h+1.5)],[(0,1,2)],(1.3,1,1))
    c.add('wood',[(11,-.3,5.6),(17,0,8),(11,.3,5.6)],[(0,1,2)])
def camp(x,y):
    if inside(x,y)<.2:return
    BG[0]=1.45 if WHOLE else 1
    c=city;at(x,y,.062)
    for a in(.6,2.5,4.4):
        t=a+R.uniform(-.2,.2);q,w=math.cos(t)*7,math.sin(t)*6;m='red' if a<4 else 'plaster';v=[(q-3.6,w-2.6,0),(q+3.6,w-2.6,0),(q+3.6,w+2.6,0),(q-3.6,w+2.6,0),(q-3.6,w,4.6),(q+3.6,w,4.6)];c.add(m,v,[(0,1,5,4),(2,3,4,5)]);c.add('dark',v,[(1,2,5),(3,0,4)]);c.cyl(q+3.6,w,4,7.4,.12,.1,'wood',5);c.add('red',[(q+3.6,w,7.4),(q+6,w,6.7),(q+3.6,w,6)],[(0,1,2)])
    for i in range(6):c.cyl(math.cos(i)*1.4,math.sin(i)*1.4,0,.7,.5,.4,'stone',6)
    c.cyl(0,0,.2,2.6,1.0,.05,'aw_gold',6,(3,1.2,.3));c.person(3,-1.5);c.person(-3,1);BG[0]=1
PATHS=[[(-9.7,5.0),(-8.6,5.5),(-7.2,6.6),(-5.2,7.6),(-3.3,8.9)],[(-15.0,2.75),(-15.9,1.9),(-17.2,1.2),(-19.4,.7)],[(-10.1,3.4),(-8.4,2.3),(-6.4,1.4),(-4.0,1.9)],
[(-3.2,10.2),(-5.4,11.6),(-7.4,12.2)],[(0,9.8),(1.6,10.6),(3.6,11.2)],[(.2,2.4),(2.4,1.7),(4.4,1.9),(6.1,2.0)],[(9.6,1.6),(11.2,-.6),(12.0,-3.0),(12.6,-5.2)],[(14.0,-11.0),(16.6,-10.4),(19.6,-11.6),(22.6,-12.4)]]
SEA=[[(6.9,11.0),(10.5,11.4),(14.5,9.4),(18.4,7.6)],[(21.5,3.6),(20.5,-1),(18.4,-4.6),(15.4,-6.2)]]
def spline(p,step):
    o=[];P=[p[0]]+p+[p[-1]]
    for i in range(1,len(P)-2):
        for k in range(40):
            t=k/40;o.append(tuple(.5*((2*P[i][j])+(-P[i-1][j]+P[i+1][j])*t+(2*P[i-1][j]-5*P[i][j]+4*P[i+1][j]-P[i+2][j])*t*t+(-P[i-1][j]+3*P[i][j]-3*P[i+1][j]+P[i+2][j])*t**3) for j in(0,1)))
    r=[o[0]];d=0
    for a,b in zip(o,o[1:]):
        d+=math.dist(a,b)
        if d>=step:r.append(b);d=0
    return r
STONES=[]
def paths():
    c=city;FS=1.9 if WHOLE else 1
    for p in SEA:
        for x,y in spline(p,.8 if WHOLE else .45):
            if inside(x,y)<0:continue
            a,b=paper(x,y);XF[:]=[a,b,.02,.1*S*FS,0];c.cyl(0,0,0,.4,1.0,.9,'aw_gold',8,(1.5,1.25,.8))
    for pi,p in enumerate(PATHS):
        q=spline(p,.34*FS)
        for i in range(1,len(q)-1):
            (x,y),(u,w)=q[i],q[i+1];t=math.atan2(w-y,u-x);sd=(-1)**i*.12*FS;
            if inside(x,y)<0:continue
            x-=math.sin(t)*sd;y+=math.cos(t)*sd;a,b=paper(x,y);XF[:]=[a,b,hgt(x,y)*S+.018,.1*S*FS,t]
            for r,z,m,k in((1.28,0,'plaster',(1.05,.95,.8)),(1.0,.12,'red',(.62,.45,.4))):
                c.add(m,[(math.cos(j*.7854)*r*1.15,math.sin(j*.7854)*r*.72,z) for j in range(8)],[tuple(range(8))],k)
                for j in range(3):c.add(m,[(1.55+math.cos(l*1.047)*.34*r,(j-1)*.55+math.sin(l*1.047)*.26*r,z) for l in range(6)],[tuple(range(6))],k)
        s=spline(p,1.55 if pi else 1.7)[1:]
        if not WHOLE:
            for i,(x,y) in enumerate(s):
                if inside(x,y)>.1:STONES.append((x,y,pi==0 and i==0))
    for x,y,nxt in STONES:
        a,b=paper(x,y);XF[:]=[a,b,hgt(x,y)*S,.1*S,.52];c.cyl(0,0,0,.9,3.3,3.1,'darkstone',6,(.5,.45,.45));c.cyl(0,0,.9,1.15,3.0,2.9,'roof',6,(1.25,.95,.35));c.cyl(0,0,1.15,1.35,2.3,2.25,'teal' if nxt else 'dark',6,(1.3,1.6,1.4) if nxt else (1.1,1.1,1.2))
PV=[tuple(q) for p in PATHS for q in spline(p,.3)]
def woods():
    c=city;P={};n=0;busy=[(LAKE,3.0*(1.4 if WHOLE else 1.05)),(VOL,2.3)]+[(q,w*(1.05 if not WHOLE else .95)*BIG*(.86 if WHOLE else 1)) for q,w in PLACES]+[((x,y),.75) for x,y,_ in STONES]+[(q,.8*(1.4 if WHOLE else 1)) for q in CAMPS]+[(((u-.5)*64,(w-.5)*40),r*.8) for u,w,r,h in PEAKS]
    x0,x1=C[0]-HX/S,C[0]+HX/S;y0,y1=C[1]-HZ/S,C[1]+HZ/S;pw=.6 if not WHOLE else .75
    for i in range(int(90 if not WHOLE else 16)*int((x1-x0)*(y1-y0))):
        x,y=R.uniform(x0,x1),R.uniform(y0,y1)
        if inside(x,y)<.03:continue
        p=pix(x,y);g=p[1]>p[0]*1.04 and p[1]>p[2]*1.25;b=p.mean()
        if not g and R.random()>.004:continue
        if any(pix(x+a,y+e)[2]>pix(x+a,y+e)[0]*.9 and pix(x+a,y+e)[2]>pix(x+a,y+e)[1]*.8 for a,e in((0,0),(.3,0),(-.3,0),(0,.3),(0,-.3))):continue
        if b>150 and R.random()<.8:continue
        d=(.46 if b<92 else .56)*TB;k=(int(x//1),int(y//1))
        if any(math.dist((x,y),q)<r for q,r in busy) or any(abs(x-a)<pw and math.dist((x,y),(a,e))<pw for a,e in PV):continue
        if any(math.dist((x,y),q)<d for i in(-1,0,1) for j in(-1,0,1) for q in P.get((k[0]+i,k[1]+j),())):continue
        P.setdefault(k,[]).append((x,y));n+=1;at(x,y,.1*TB*R.uniform(.85,1.2))
        if b<62 or R.random()<.06:
            for q in range(3):c.cone(0,0,1+q*1.7,2.3-q*.6,2.7,'leaf',7,(.62,.8,.7),.05)
        elif R.random()<.13:c.palm(0,0,6)
        else:c.tree(0,0,2.7)
    print('trees',n)
    if inside(*LAKE)>0:
        for i in range(130 if not WHOLE else 60):
            a=R.random()*6.283;r=R.uniform(2.72,3.2)*(1.35 if WHOLE else 1);x,y=LAKE[0]+math.cos(a)*r*1.02,LAKE[1]+math.sin(a)*r*.95
            if any(math.dist((x,y),q)<.5 for q in PV):continue
            at(x,y,.1*TB)
            for k in range(4):c.cyl(R.uniform(-1,1),R.uniform(-1,1),0,R.uniform(2,3.6),.22,.03,'leaf',4,(1.3,1.35,.7),cap=False)
    n=0
    for gx in np.arange(-24,-15,.42*TB):
        for gy in np.arange(-5,2.2,.34*TB):
            x,y=gx+.2*gy,gy
            if inside(x,y)<.03 or any(pix(x+a,y+e)[2]>pix(x+a,y+e)[0]*.8 for a,e in((0,0),(.4,0),(-.4,0),(0,-.4))) or math.dist((x,y),(-21.6,.8))<2.1*(BIG*.8 if WHOLE else 1) or noise.noise(Vector((x*.7,y*.7,3)))<-.02 or any(math.dist((x,y),q)<.5 for q in PV) or any(math.dist((x,y),q)<.9 for q in CAMPS):continue
            at(x,y,.1*TB);n+=1
            for k in(-1.1,1.1):c.cyl(k,0,0,2.3,.75,.12,'leaf',5,(1.35,1.3,.6),cap=False);c.blob(k,0,2.2,.38,'thatch',(1.2,1.05,.6))
    print('maize',n)
CAMPS=[(-15.6,.0),(-9.3,.3),(-6.2,4.3),(-9.0,8.6),(-15.4,8.9),(-5.0,-.4)]
if WHOLE:CAMPS=[(-15.2,-.6),(-8.0,-.2),(-6.4,4.6),(-9.4,9.6),(-17.0,10.2)]
paths()
if seen(*LAKE,1.6):tonatitlan()
for f,q in((tlaxcatlan,(-21.6,.8)),(village,(-1.7,9.2)),(ehecatepec,(-1.9,3.0)),(tetzcatlan,(-10.9,13.6)),(chalchapan,(5.4,11.6)),(olmec,(7.8,2.4)),(ekchan,(20.8,6.6)),(intipacha,(11.9,-11.9)),(paranatuba,(24.6,-12.6))):
    if seen(*q):f(*q)
for q in CAMPS:camp(*q)
e=1.45 if WHOLE else 1
if seen(*LAKE,1.6):
    for x,y,t in((-14.35,6.35,.9),(-11.25,6.35,2.3),(-14.4,3.2,-.75),(-11.2,3.2,3.8)):ship(LAKE[0]+(x-LAKE[0])*e,LAKE[1]+(y-LAKE[1])*e,t,.026 if WHOLE else .034)
for x,y,t in((-13.5,-3.0,2.7),(-10.2,-4.4,2.9),(12.8,10.6,-.3),(16.6,8.6,-.6),(20.0,-3.2,-1.9),(-24,-7,.4),(2,-7.4,.2),(6.5,-8.8,.3),(27.6,-3,2.4)):ship(x,y,t,.046)
woods()
