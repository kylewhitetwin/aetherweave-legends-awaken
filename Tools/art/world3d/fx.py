"""Moving mist, light and shade over the stills of fxpass.py, done the way the game would do it:
flat sheets of drifting mist at a few heights, soft where they meet the ground; pools of light; a sliding cloud shadow."""
import sys,math,cv2,subprocess,numpy as np
sys.path.insert(0,'/tmp/wm');import spots as SP
cv2.setNumThreads(2)
n=sys.argv[1];mode=sys.argv[2] if len(sys.argv)>2 else 'still'
A=np.load('/tmp/wm/fx_%s.npz'%n);Z=A['Z'];D=A['D'];o=A['o'];M=A['M'];S=float(A['S']);C=A['C'];HX,HZ=float(A['HX']),float(A['HZ']);H,W=Z.shape;WH=n=='whole'
P=o+D*Z[...,None];X=(P[...,0]/S+C[0]).astype(np.float32);Y=(P[...,1]/S+C[1]).astype(np.float32);HT=(P[...,2]/S).astype(np.float32)
ON=((abs(P[...,0])<HX)&(abs(P[...,1])<HZ)&(P[...,2]>-.02)).astype(np.float32);ON=cv2.GaussianBlur(ON,(0,0),1)
SRC=(cv2.imread('/tmp/wm/fx_%s.png'%n)[...,::-1]/255.).astype(np.float32)**2.2
rng=np.random.default_rng(4);ss=lambda t:(lambda q:q*q*(3-2*q))(np.clip(t,0,1))
def tile(seed,N=512):
    f=np.fft.fftfreq(N)*N;r=np.hypot(*np.meshgrid(f,f));r[0,0]=1;q=np.random.default_rng(seed).normal(size=(N,N));a=np.fft.ifft2(np.fft.fft2(q)*np.where(r>1.5,r**-1.75,0)*(r<90)).real;a-=a.mean();return np.clip(.5+a/a.std()*.21,0,1).astype(np.float32)
T1,T2=tile(1),tile(2)
def nz(T,x,y,f):   # a repeating noise picture, f repeats a unit
    return cv2.remap(T,((x*f*512)%512).astype(np.float32),((y*f*512)%512).astype(np.float32),cv2.INTER_LINEAR,borderMode=cv2.BORDER_WRAP)
def plane(z):
    t=(z*S-o[2])/D[...,2];return ((o[0]+t*D[...,0])/S+C[0]).astype(np.float32),((o[1]+t*D[...,1])/S+C[1]).astype(np.float32),t.astype(np.float32)
STN=np.array([p for k,p in SP.ST.items()])
def clear(x,y,r=.62,k=.88):
    m=np.ones_like(x)
    for a,b in STN:
        if abs(a-C[0])<HX/S+1 and abs(b-C[1])<HZ/S+1:m*=1-k*np.exp(-(((x-a)**2+(y-.12-b)**2)/r**2))
    return m
PRE={}
def sheet(c,key,z,mask,t,col,dens,f=.16,wind=(.05,.02),lo=.42,hi=.78,soft=.30,ston=True,stretch=(1,1)):
    if key not in PRE:
        x,y,d=plane(z);inn=ss(np.minimum(HX-abs((x-C[0])*S),HZ-abs((y-C[1])*S))/.7);m=mask(x,y)*inn*(STONE if ston else 1)*ss((Z-d)/(soft*S));PRE[key]=(x,y,m.astype(np.float32),np.where(m>.004))
    x,y,m,_=PRE[key];u,v=x*stretch[0],y*stretch[1]
    q=.62*nz(T1,u-wind[0]*t,v-wind[1]*t,f)+.38*nz(T2,u-wind[0]*1.9*t+3,v+wind[1]*1.4*t,f*2.3);a=(m*dens*ss((q-lo)/(hi-lo)))[...,None];return c*(1-a)+np.array(col,np.float32)*a
disc=lambda cx,cy,r,e:lambda x,y:ss((r-np.hypot(x-cx,y-cy))/e)
def proj(p):   # world point -> pixel, depth
    q=(np.array([(p[0]-C[0])*S,(p[1]-C[1])*S,p[2]*S])-o)@M;k=math.tan(math.radians(21));return (q[0]/-q[2]/(k*W/H)+1)/2*W,(1-q[1]/-q[2]/k)/2*H,np.linalg.norm(q)
STONE=np.ones((H,W),np.float32)   # the mist opens round every stone, as seen from the camera
if not WH:
    for a,b in STN:
        if abs((a-C[0])*S)<HX-.1 and abs((b-C[1])*S)<HZ-.1:
            i=int(np.argmin(np.hypot(X-a,Y-b)*1.0+(HT>1.6)*9));z=float(HT.flat[i]);x,y,d=proj((a,b,z));q=S/d*H/(2*math.tan(math.radians(21)));yy,xx=np.ogrid[0:H,0:W];STONE*=(1-.93*np.exp(-(((xx-x)/(.50*q))**2+((yy-y+.05*q)/(.40*q))**2)**1.5)).astype(np.float32)
def glow(c,p,r,col,amt):   # a lamp on the ground and walls round it
    k=np.exp(-((X-p[0])**2+(Y-p[1])**2+(HT-p[2])**2)/r**2)[...,None]*amt*ON[...,None];return c*(1+k*np.array(col,np.float32))+k*np.array(col,np.float32)*.035
def halo(c,p,rad,col,amt):   # soft light in the air
    x,y,d=proj(p);r=rad*S/d*H/(2*math.tan(math.radians(21)));yy,xx=np.ogrid[0:H,0:W];return c+np.exp(-((xx-x)**2+(yy-y)**2)/r**2)[...,None].astype(np.float32)*np.array(col,np.float32)*amt
def dot(c,p,s,col,a):
    x,y,d=proj(p)
    if not(3<x<W-3 and 3<y<H-3) or Z[int(y),int(x)]<d-.02:return
    r=max(.8,s*S/d*H/(2*math.tan(math.radians(21))));R_=int(r*4)+1;x0,x1,y0,y1=max(0,int(x)-R_),min(W,int(x)+R_+1),max(0,int(y)-R_),min(H,int(y)+R_+1);yy,xx=np.mgrid[y0:y1,x0:x1];c[y0:y1,x0:x1]+=(np.exp(-((xx-x)**2+(yy-y)**2)/r**2)*a)[...,None]*np.array(col,np.float32)
def plume(c,key,p,t,h,w0,w1,lean,col,dens,rise=.5):   # smoke on one upright sheet
    if key not in PRE:
        d=((p[1]-C[1])*S-o[1])/D[...,1];x=((o[0]+d*D[...,0])/S+C[0]-p[0]).astype(np.float32);z=((o[2]+d*D[...,2])/S-p[2]).astype(np.float32);PRE[key]=(x,z,ss((Z-d)/(.15*S))*(z>0)*(z<h)*(d>0))
    x,z,m=PRE[key];q=np.clip(z/h,0,1);wd=w0+(w1-w0)*q**.8;dx=(x-lean*z*(.5+.5*q)-.10*np.sin(z*2.2-t*1.1)*q)/wd
    e=nz(T1,x*.5+7,z*.5-rise*t*.5,.55/max(w1,.5));a=(m*dens*np.exp(-dx*dx*2.2)*ss(q/.05)*(1-q)**.75*(.42+1.0*ss((e-.3)/.4)))[...,None].clip(0,.92);return c*(1-a)+np.array(col,np.float32)*a
SUNX,SUNY=.55,-.42   # how far a shadow slides per unit of height
def clouds(c,t,amt,f=.045):
    q=nz(T1,X-.32*t+SUNX*HT,Y-.10*t-SUNY*HT,f);return c*(1-amt*ss((q-.50)/.20)*ON)[...,None]
def shafts(c,discs,t,amt,col,top=1.9,N=14,sl=(.42,-.30)):   # sunbeams: walk each sight line and add up the light it crosses
    if 'sh' not in PRE:
        zt=np.minimum(((top*S-o[2])/D[...,2]),Z);acc=[]
        for i in range(N):
            k=(i+.5)/N;d=zt+(Z-zt)*k;p=o+D*d[...,None];z=p[...,2]/S;x=p[...,0]/S+C[0]+sl[0]*z;y=p[...,1]/S+C[1]+sl[1]*z;acc.append(np.stack([np.exp(-((x-a)**2+(y-b)**2)/(r*r)*1.6)*(1-z/top*.75) for a,b,r in discs]))
        PRE['sh']=(np.mean(acc,0)*((Z-zt)/S/2)[None]).astype(np.float32);PRE['pool']=np.stack([np.exp(-((X+sl[0]*HT-a)**2+(Y+sl[1]*HT-b)**2)/(r*r)*1.6) for a,b,r in discs]).astype(np.float32)
    w=np.array([.72+.28*math.sin(t*.7+i*2.1) for i in range(len(discs))],np.float32);a=np.tensordot(w,PRE['sh'],1)[...,None];p=np.tensordot(w,PRE['pool'],1)[...,None]*ON[...,None];return c*(1+1.15*p*amt)+a*np.array(col,np.float32)*amt
OL,IN,VI,VO,FO,DE,TO=(9.6,2.0),(13.1,-10.7),(-2.6,10.8),(-19.4,7.6),(24.0,-13.4),(-1.2,1.9),(-12.2,5.0);k=2 if WH else 1
eye=ss((np.minimum(SRC[...,1],SRC[...,2])-SRC[...,0]*1.9-.012)/.05)*(np.hypot(X-OL[0],Y-OL[1])<1.5*k)*(HT>.12)*ON
lava=ss((SRC[...,0]-.42)/.25)*ss((.55-SRC[...,1]/np.maximum(SRC[...,0],.01))/.12)*ss((.35-SRC[...,2]/np.maximum(SRC[...,0],.01))/.1)*(np.hypot(X-VO[0],Y-VO[1])<1.95*k)*(HT>.55)*ON;lava=np.maximum(lava,(np.hypot(X-VO[0],Y-VO[1])<.34*k**.5)*(HT>(2.0 if not WH else 2.9))*ON)
eyeb=sum(cv2.GaussianBlur(eye.astype(np.float32),(0,0),s)*g for s,g in((2.5,1.6),(8,2.2)));lavab=sum(cv2.GaussianBlur(lava.astype(np.float32),(0,0),s)*g for s,g in((5,.7),(22,.9),(60,.8)))
if WH:eyeb*=.5
E_=[(rng.random(),rng.uniform(-.25,.25),rng.uniform(-.25,.25),rng.uniform(.5,1.2),rng.random()*6.3) for _ in range(46)];M_=[(rng.uniform(-3.2,3.2),rng.uniform(-2.6,2.2),rng.uniform(.3,1.5),rng.random()*6.3) for _ in range(60)]
def olmec(c,t):
    m=lambda x,y:ss((4.3-np.hypot((x-OL[0]-.3)/1.12,(y-OL[1])))/2.5)*ss((x-6.4)/1.3)
    G=(.50,.57,.52);k_=(ss((3.6-np.hypot(X-OL[0],Y-OL[1]))/2.2)*ON)[...,None];c=c*(1-k_*np.array((.42,.30,.30),np.float32))
    for i,(z,d) in enumerate(((.16,.62),(.30,.58),(.46,.46),(.66,.34),(.95,.20))):c=sheet(c,'o%d'%i,z*(1.0 if not WH else 1.6),m,t+i*9,tuple(q*(.86+.05*i) for q in G),d,.17,(.10+.03*i,.035*(-1)**i),.34,.70)
    return c+(eyeb*(.75+.25*math.sin(t*1.3)))[...,None]*np.array((.10,.95,.72),np.float32)*.55
def intipacha(c,t):
    m=lambda x,y:ss((1-np.hypot((x-14.2)/4.6,(y+11.6)/5.4))/.25)*(1-.8*np.exp(-((x-IN[0])**2+(y-IN[1])**2)/2.0))
    for i,(z,d) in enumerate(((.18,.62),(.34,.55),(.50,.45),(.66,.30))):c=sheet(c,'i%d'%i,z,m,t+i*7,(.86,.89,.95),d,.17,(.13+.03*i,.05),.34,.70,.22)
    p=lambda x,y:np.maximum(ss((2.9-np.hypot((x-10.4)/1.3,(y+9.8)/1.3))/2),ss((2.6-np.hypot((x-10.2)/1.2,(y+15.6)/1.2))/2))
    for i,(z,d) in enumerate(((1.75,.42),(2.05,.52),(2.35,.36))):c=sheet(c,'j%d'%i,z,p,t+i*5+20,(.95,.96,1.0),d,.13,(.17+.03*i,.03),.44,.74,.5)
    return c
def village(c,t):
    F=[(VI[0]-9*.04*k,VI[1]+5*.04*k,.35),(VI[0]+7*.04*k,VI[1]-8*.04*k,.35)]
    dk=(ss((3.2*k-np.hypot(X-VI[0],Y-VI[1]))/2.4)*ON)[...,None];c=c*(1-dk*np.array((.52,.58,.50),np.float32))
    for i,p in enumerate(F):
        f=.78+.13*math.sin(t*9.1+i*2)+.10*math.sin(t*14.7+i)+.07*math.sin(t*23+i*4);c=glow(c,p,.85*k,(1.0,.30,.04),1.0*f);c=glow(c,p,.24*k,(1.0,.42,.08),2.6*f);c=halo(c,p,.24*k,(1.0,.30,.04),.34*f)
    for j in range(14):   # tongues of flame
        p=F[j%2];q=(t*(1.5+.13*j)+j*.37)%1;dot(c,(p[0]+.17*k*math.sin(j*2.4),p[1]-.05*k+.10*k*math.cos(j*1.7),.42+q*.34*k),(.075-.045*q)*k,(1.0,.34*(1-.4*q),.03),1.5*(1-q)*min(1,q*6))
    for i,p in enumerate(F):c=plume(c,'v%d'%i,(p[0],p[1],.3),t+i*4,2.6*k,.16*k,.70*k,.42,(.035,.030,.032),1.9,.55)
    for a,dx,dy,sp,ph in E_:
        q=(a+t*sp*.32)%1;p=F[int(ph*10)%2];dot(c,(p[0]+dx*k+.35*q*k+.10*math.sin(t*3+ph),p[1]+dy*k,.3+q*1.9*k),.014*k,(1.0,.30,.03),2.4*(1-q)**1.3)
    return c
def volcano(c,t):
    d=np.hypot(X-VO[0],Y-VO[1]);a=(ss((4.4-d)/2.4)*1.25*ON)[...,None];g=c.mean(-1,keepdims=True);c=c*(1-.55*a)+(g*np.array((.62,.52,.50),np.float32))*.55*a
    f=.88+.12*math.sin(t*2.1)+.05*math.sin(t*5.3);top=2.35 if not WH else 3.3;lk=(.92*lava*(.78+.32*nz(T2,X*2,Y*2+HT*2+t*.35,.5)))[...,None];c=c*(1-lk)+lk*np.array((1.35,.25,.02),np.float32)*f+lavab[...,None]*np.array((1.0,.20,.02),np.float32)*.45*f
    c=glow(c,(*VO,top),.85*k,(1.0,.26,.04),1.1*f);c=halo(c,(*VO,top+.1),.55*k**.5,(1.0,.24,.03),.30*f);return plume(c,'vo',(*VO,top),t,3.6 if not WH else 5.2,.42*k**.5,1.25*k**.5,.62,(.25,.215,.21),1.9,.42)
BE=[(22.0,-12.9,.30),(24.2,-14.9,.34),(25.4,-12.7,.36),(23.4,-16.4,.34),(21.4,-15.2,.32),(26.9,-15.2,.36),(24.0,-13.5,.42),(27.4,-13.4,.40),(22.5,-10.6,.32),(20.3,-13.3,.30)]
def forest(c,t):
    a=(ss((6.2-np.hypot((X-FO[0])/1.15,Y-FO[1]))/2.6)*ON)[...,None];c=c*(1-a*np.array((.62,.46,.52),np.float32));c=shafts(c,BE,t,2.1 if not WH else 1.3,(1.0,.70,.20))
    if not WH:
        for x,y,z,ph in M_:dot(c,(FO[0]+x+.25*math.sin(t*.5+ph),FO[1]+y+.2*math.cos(t*.4+ph*2),z+.1*math.sin(t*.8+ph)),.012,(1.0,.85,.4),.55*max(0,math.sin(t*1.1+ph)))
    return c
def desert(c,t):
    m=lambda x,y:ss((7.0-np.hypot((x+1.2)/1.15,(y-.9)/.62))/2.4)
    for i,(z,d) in enumerate(((.24,.46),(.42,.38),(.66,.26))):c=sheet(c,'d%d'%i,z,m,t+i*6,(.93,.60,.34),d,.16,(.62+.2*i,.02),.47,.80,.3,True,(.42,1.5))
    return c
def city(c,t):
    d=np.hypot(X-TO[0],Y-TO[1]);a=(ss((d-1.0*k)/1.6)*ss((5.2*k-d)/2)*ON)[...,None];c=c*(1-.24*a);y=TO[1]+.55*k
    if 'c' not in PRE:PRE['c']=1
    c=shafts(c,[(TO[0]+.10,TO[1]+.25*k,1.15*k)],t*.6,.50,(1.0,.66,.18),2.6);return glow(c,(TO[0],TO[1]+.35*k,.9),.65*k,(1.0,.72,.26),.9)
def whole(c,t):
    for f in(olmec,village,volcano,forest,desert):c=f(c,t)
    for q in('sh','pool'):PRE.pop(q,None)
    return clouds(c,t,.42)
def tone(c):return (np.clip(c,0,None)/(1+np.clip(c-.8,0,None)*.7)).clip(0,1)**(1/2.2)
def frame(t):
    c=SRC.copy()
    if n!='whole':c=clouds(c,t,.22)
    if WH:
        # beams keep their own store between frames
        for f in(olmec,village,volcano,desert):c=f(c,t)
        c=forest(c,t);s1=PRE.pop('sh'),PRE.pop('pool');
        if 'k2' in PRE:PRE['sh'],PRE['pool']=PRE['k2']
        c=city(c,t);PRE['k2']=PRE.pop('sh'),PRE.pop('pool');PRE['sh'],PRE['pool']=s1
        for i,(z,d) in enumerate(((.45,.55),(1.9,.5))):c=sheet(c,'wi%d'%i,z*1.3,lambda x,y:ss((3.6-np.hypot((x-13.4),(y+12)/1.35))/2)*(1-.85*np.exp(-((x-IN[0])**2+(y-IN[1])**2)/5)),t+i*7,(.9,.93,.98),d,.12,(.15,.04),.40,.70,.3,False)
        c=clouds(c,t,.55,.04)
    else:c=globals()[n](c,t)
    return (tone(c)*255).astype(np.uint8)
if mode=='still':
    cv2.imwrite('/tmp/wm/fxs_%s.jpg'%n,frame(3.0)[...,::-1],[1,93])
else:
    fps,sec=24,float(mode);p=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s','%dx%d'%(W,H),'-r',str(fps),'-i','-','-c:v','libx264','-crf','17','-pix_fmt','yuv420p','/tmp/wm/fxv_%s.mp4'%n],stdin=subprocess.PIPE)
    for i in range(int(fps*sec)):p.stdin.write(frame(3+i/fps).tobytes())
    p.stdin.close();p.wait()
