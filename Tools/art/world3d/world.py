import sys,math,random;sys.path.insert(0,'/tmp/cm')
import bpy,city,numpy as np
from mathutils import Vector,Euler,noise
from PIL import Image,ImageDraw,ImageFilter
R=random.Random(5);city.R=random.Random(9);A='/home/claude/aetherweave-legends-awaken/Assets/Aetherweave/Resources/MapArt/'
C=(-11.6,3.7);S=.58;HX,HZ=7.45,4.45
IM=Image.open(A+'world_painting.bytes').convert('RGB');PX=np.asarray(IM.filter(ImageFilter.GaussianBlur(5)),float);PW,PH=IM.size
def pix(x,y):return PX[min(PH-1,max(0,int((.5-y/40)*PH))),min(PW-1,max(0,int((x/64+.5)*PW)))]
def paper(x,y):return (x-C[0])*S,(y-C[1])*S
def inside(x,y,m=.25):
    a,b=paper(x,y);return min(HX-abs(a),HZ-abs(b))-m
LAKE=(-12.8,4.8);VOL=(-18.75,5.5)
def land(x,y):p=pix(x,y);return p[2]<p[0]*.95+8 or p[1]>p[2]*1.08
def hgt(x,y):
    if not land(x,y):return 0
    d=min(1,max(0,(math.dist((x,y),LAKE)-3.1)/1.4));v=min(1,max(0,(math.dist((x,y),VOL)-2)/1.2));e=min(1,max(0,inside(x,y,0)/.9))
    tan=min(1,max(0,(x+9.5)/3))*min(1,max(0,(6.2-y)/2.5))
    n=noise.noise(Vector((x*.55,y*.8,1)));r=(1-abs(noise.noise(Vector((x*.45,y*.75,7)))*2))**2
    return d*v*e*(.10+.10*n+tan*.62*max(0,r-.15))
# --- city.py's pieces, placed small on the paper
_add=city.add;XF=[0,0,0,1,0]
def add(mat,vs,fs,*a,**k):
    _add(mat,vs,fs,*a,**k);V=city.M[mat][0];n=len(vs);ox,oy,oz,s,t=XF;c,q=math.cos(t),math.sin(t)
    V[-n:]=[(ox+s*(x*c-y*q),oy+s*(x*q+y*c),oz+s*z) for x,y,z in V[-n:]]
city.add=add
def at(x,y,s,turn=0,lift=0):a,b=paper(x,y);XF[:]=[a,b,hgt(x,y)*S+lift*S,s*S,turn]
city.M.clear()
def isle(r,mat,col,h=.5,n=26,wob=.08):
    p=[(math.cos(i*2*math.pi/n)*r*(1+R.uniform(-wob,wob)),math.sin(i*2*math.pi/n)*r*(1+R.uniform(-wob,wob))) for i in range(n)]
    v=[(a*1.08,b*1.08,0) for a,b in p]+[(a,b,h) for a,b in p];city.add(mat,v,[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]+[tuple(range(n,2*n))],col)
def tonatitlan():
    k=.0128;at(*LAKE,k);isle(134,'roof',(1.05,1,.8),h=7,wob=.04);XF[2]+=7*k*S;c=city;base=list(XF);c.KEEP=[(0,-116),(0,-113)]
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
def volcano():
    a,b=paper(*VOL);n,m=110,34;v=[];col=[];Rb=2.75*S;H=3.0*S
    for j in range(m+1):
        t=j/m
        for i in range(n):
            q=i*2*math.pi/n;rid=noise.noise(Vector((math.cos(q)*3.2,math.sin(q)*3.2,t*1.3)))+.5*noise.noise(Vector((math.cos(q)*8,math.sin(q)*8,t*2)))
            r=Rb*(1-t)**1.45*(1+.30*rid*(1-t*.6))+.30*S*t**.6;z=H*t+.05*rid*S*2*(t*(1-t)*4)
            v.append((a+math.cos(q)*r,b+math.sin(q)*r,z))
            lava=max(0,1-abs(((q-4.3+.35*math.sin(t*7))%6.283)-.0)*7) if t>.42 else 0;lava=max(lava,max(0,1-abs((q-5.35-.25*math.sin(t*9)))*8) if t>.62 else 0)
            rock=np.array((.150,.075,.045))*(1+1.5*rid)+np.array((.045,.025,.018));gr=np.array((.20,.26,.08))
            c=rock*(1-max(0,.22-t)*4)+gr*max(0,.22-t)*4 if t<.22 else rock
            if t>.80+.16*rid and lava<.3:c=np.array((.60,.57,.56))*(1+.3*rid)
            col.append((np.clip(c*(1-lava)+np.array((2.4,.42,.05))*lava,0.01,3),lava))
    f=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(m) for i in range(n)];return v,f,col,(a,b,H)
def tlaxcatlan(x,y):
    s=.030;c=city;at(x,y,s);isle(44,'roof',(1.02,.98,.5),h=7,wob=.1);XF[2]+=7*s*S;b=list(XF)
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
    s=.046;c=city;at(x,y,s);isle(20,'dark',(1.5,1.2,1),h=.5,wob=.12);b=list(XF)
    for q,w,t,k in((-9,5,.3,1),(5,8,-.25,1.35),(-6,-7,.15,1),(10,-4,-.3,.95)):
        XF[:]=[b[0]+q*s*S,b[1]+w*s*S,b[2],s*k*S,t];c.fr(-4,-2.6,4,2.6,0,3,.1,'wood',(.7,.55,.5));c.add('thatch',[(-5,-3.8,2.7),(5,-3.8,2.7),(5,3.8,2.7),(-5,3.8,2.7),(-3.6,0,6.6),(3.6,0,6.6)],[(0,1,5,4),(1,2,5),(2,3,4,5),(3,0,4)],(.30,.22,.2));c.door(0,-2.55,1.6,2.2)
    XF[:]=b
    for i in range(14):c.blob(R.uniform(-13,13),R.uniform(-13,13),.4,R.uniform(.5,1),'aw_gold' if i%4==0 else 'dark',(2.4,.9,.3) if i%4==0 else (1.2,1,1))
def ehecatepec(x,y):
    s=.043;c=city;at(x,y,s);isle(36,'roof',(1.0,.98,.6),h=1,wob=.09);z=1;G=(1.0,.98,.90);n=6;H=4.6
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
    c=city;a,b=paper(x,y);XF[:]=[a,b,.01,s*S,turn];n=12;v=[]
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
    c=city;at(x,y,.062)
    for a in(.6,2.5,4.4):
        t=a+R.uniform(-.2,.2);q,w=math.cos(t)*7,math.sin(t)*6;m='red' if a<4 else 'plaster';v=[(q-3.6,w-2.6,0),(q+3.6,w-2.6,0),(q+3.6,w+2.6,0),(q-3.6,w+2.6,0),(q-3.6,w,4.6),(q+3.6,w,4.6)];c.add(m,v,[(0,1,5,4),(2,3,4,5)]);c.add('dark',v,[(1,2,5),(3,0,4)]);c.cyl(q+3.6,w,4,7.4,.12,.1,'wood',5);c.add('red',[(q+3.6,w,7.4),(q+6,w,6.7),(q+3.6,w,6)],[(0,1,2)])
    for i in range(6):c.cyl(math.cos(i)*1.4,math.sin(i)*1.4,0,.7,.5,.4,'stone',6)
    c.cyl(0,0,.2,2.6,1.0,.05,'aw_gold',6,(3,1.2,.3));c.person(3,-1.5);c.person(-3,1)
PATHS=[[(-9.7,5.0),(-8.6,5.5),(-7.2,6.6),(-5.2,7.6),(-3.3,8.9)],[(-15.0,2.75),(-15.9,1.9),(-17.2,1.2),(-19.4,.7)],[(-10.1,3.4),(-8.4,2.3),(-6.4,1.4),(-4.0,1.9)]]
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
    c=city
    for pi,p in enumerate(PATHS):
        q=spline(p,.34)
        for i in range(1,len(q)-1):
            (x,y),(u,w)=q[i],q[i+1];t=math.atan2(w-y,u-x);sd=(-1)**i*.12;x-=math.sin(t)*sd;y+=math.cos(t)*sd;a,b=paper(x,y);XF[:]=[a,b,hgt(x,y)*S+.018,.1*S,t]
            for r,z,m,k in((1.28,0,'plaster',(1.05,.95,.8)),(1.0,.12,'red',(.62,.45,.4))):
                c.add(m,[(math.cos(j*.7854)*r*1.15,math.sin(j*.7854)*r*.72,z) for j in range(8)],[tuple(range(8))],k)
                for j in range(3):c.add(m,[(1.55+math.cos(l*1.047)*.34*r,(j-1)*.55+math.sin(l*1.047)*.26*r,z) for l in range(6)],[tuple(range(6))],k)
        s=spline(p,1.55 if pi else 1.7)[1:]
        for i,(x,y) in enumerate(s):STONES.append((x,y,pi==0 and i==0))
    for x,y,nxt in STONES:
        a,b=paper(x,y);XF[:]=[a,b,hgt(x,y)*S,.1*S,.52];c.cyl(0,0,0,.9,3.3,3.1,'darkstone',6,(.5,.45,.45));c.cyl(0,0,.9,1.15,3.0,2.9,'roof',6,(1.25,.95,.35));c.cyl(0,0,1.15,1.35,2.3,2.25,'teal' if nxt else 'dark',6,(1.3,1.6,1.4) if nxt else (1.1,1.1,1.2))
def woods():
    c=city;P=[]
    busy=[(LAKE,3.15),(VOL,2.3),((-1.7,9.2),1.35),((-1.9,3.0),2.0),((-21.6,.8),2.05)]+[((x,y),.62) for x,y,_ in STONES]+[(q,.42) for p in PATHS for q in spline(p,.3)]+[(q,.8) for q in CAMPS]
    for i in range(16000):
        x,y=R.uniform(-24.5,1.4),R.uniform(-4,11.4)
        if inside(x,y)<0:continue
        p=pix(x,y);g=p[1]>p[0]*1.04 and p[1]>p[2]*1.25;b=p.mean()
        if not g and not(b<150 and p[1]>p[2]*1.5 and R.random()<.012) and R.random()>.0035:continue
        if any(pix(x+a,y+e)[2]>pix(x+a,y+e)[0]*.9 and pix(x+a,y+e)[2]>pix(x+a,y+e)[1]*.8 for a,e in((0,0),(.35,0),(-.35,0),(0,.35),(0,-.35))):continue
        if not land(x,y) or b>150 and R.random()<.8:continue
        d=.46 if b<92 else .6
        if any(math.dist((x,y),q)<r for q,r in busy) or any(abs(x-a)<d and math.dist((x,y),(a,e))<d for a,e in P):continue
        P.append((x,y));at(x,y,.1*R.uniform(.85,1.2))
        if b<62 or R.random()<.06:
            for k in range(3):c.cone(0,0,1+k*1.7,2.3-k*.6,2.7,'leaf',8,(.62,.8,.7),.05)
        elif R.random()<.13:c.palm(0,0,6)
        else:c.tree(0,0,2.7)
    print('trees',len(P))
    for i in range(130):   # reeds round the lake
        a=R.random()*6.283;r=R.uniform(2.72,3.2);x,y=LAKE[0]+math.cos(a)*r*1.02,LAKE[1]+math.sin(a)*r*.95
        if any(math.dist((x,y),q)<.4 for p in PATHS for q in spline(p,.3)):continue
        at(x,y,.1)
        for k in range(4):c.cyl(R.uniform(-1,1),R.uniform(-1,1),0,R.uniform(2,3.6),.22,.03,'leaf',4,(1.3,1.35,.7),cap=False)
    n=0
    for gx in np.arange(-24,-15,.42):   # rows of maize on the patchwork fields
        for gy in np.arange(-4,2.2,.34):
            x,y=gx+.2*gy,gy
            if inside(x,y)<0 or any(pix(x+a,y+e)[2]>pix(x+a,y+e)[0]*.8 for a,e in((0,0),(.4,0),(-.4,0),(0,-.4))) or math.dist((x,y),(-21.6,.8))<2.1 or noise.noise(Vector((x*.7,y*.7,3)))<-.02 or any(math.dist((x,y),q)<.45 for p in PATHS for q in spline(p,.3)) or any(math.dist((x,y),q)<.9 for q in CAMPS):continue
            at(x,y,.1);n+=1
            for k in(-1.1,1.1):c.cyl(k,0,0,2.3,.75,.12,'leaf',5,(1.35,1.3,.6),cap=False);c.blob(k,0,2.2,.38,'thatch',(1.2,1.05,.6))
    print('maize',n)
CAMPS=[(-15.6,.0),(-9.3,.3),(-6.2,4.3),(-9.0,8.6),(-15.4,8.9),(-5.0,-.4)]
paths();tonatitlan();tlaxcatlan(-21.6,.8);village(-1.7,9.2);ehecatepec(-1.9,3.0)
for q in CAMPS:camp(*q)
for x,y,t in((-14.35,6.35,.9),(-11.25,6.35,2.3),(-14.4,3.2,-.75),(-11.2,3.2,3.8)):ship(x,y,t)
ship(-13.5,-2.6,2.7,.05);ship(-10.6,-3.0,2.9,.042);woods()
