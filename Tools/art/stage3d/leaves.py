"""Paints tex_jungle_leaves.png: four clumps on one sheet (lower left elephant ears, lower right banana, upper left a thick
bank of undergrowth, upper right leaves hanging from a bough). Ours, drawn by code. Run from the repo root."""
import numpy as np, math, random
from PIL import Image, ImageDraw, ImageFilter
S=1024; Q=2
def leaf(kind,L,W,hue,dark,rng):
    """One leaf pointing up, its stem at the bottom middle. Returns an RGBA picture."""
    w,h=int(W*2.3),int(L*1.08); im=Image.new('L',(w,h)); d=ImageDraw.Draw(im); cx=w/2; n=60; lp=[];rp=[]
    def half(t):
        if kind=='ear': return W*(math.sin(math.pi*min(1,t*1.02)**.62)**.85)*(1.08-.45*t)
        if kind=='banana': return W*.62*min(1,(t*7)**.6)*(1-t**5)**.9
        if kind=='round': return W*.8*math.sin(math.pi*t**.8)**.7
        return W*.5*math.sin(math.pi*t**.75)**.9
    bend=rng.uniform(-.16,.16)*W
    for i in range(n+1):
        t=i/n; y=h*.985-L*t*.97; c=cx+bend*math.sin(t*3.1); q=max(0,half(t)); j=1+.03*math.sin(t*23+W)
        lp.append((c-q*j,y)); rp.append((c+q*(2-j),y))
    if kind=='ear':      # two lobes behind the stem
        d.ellipse([cx-W*.62,h*.985-L*.24,cx-W*.02,h*.998],fill=255); d.ellipse([cx+W*.02,h*.985-L*.24,cx+W*.62,h*.998],fill=255)
    d.polygon(lp+rp[::-1],fill=255)
    if kind=='banana':   # torn by the wind
        for _ in range(7):
            t=rng.uniform(.2,.88);s=rng.choice((-1,1));y=h*.985-L*t*.97;c=cx+bend*math.sin(t*3.1);q=half(t)
            d.polygon([(c+s*q*1.1,y-L*.045),(c+s*q*1.1,y-L*.02),(c+s*q*.25,y+L*.012)],fill=0)
    if kind=='ear' and rng.random()<.25:
        for _ in range(5):
            t=rng.uniform(.3,.8);s=rng.choice((-1,1));y=h*.985-L*t*.97;q=half(t); d.ellipse([cx+s*q*.5-W*.07,y-L*.02,cx+s*q*.5+W*.07,y+L*.03],fill=0)
    m=np.asarray(im,float)/255; yy,xx=np.mgrid[0:h,0:w]; t=np.clip((h*.985-yy)/(L*.97),0,1); c=cx+bend*np.sin(t*3.1); u=(xx-c)/max(W,1)
    base=np.array(hue,float)
    v=.66+.26*t+.20*(u<0)*(1-np.abs(u))+.10*np.sin(np.abs(u)*3)        # the side toward the sun is lighter
    ribs=np.abs(((t*9-np.abs(u)*(1.9 if kind!='banana' else .8))%1)-.5)*2; v+=.10*(ribs-.5); vein=np.clip((ribs-.90)*10,0,1)*.16
    mid=np.exp(-(np.abs(xx-c)/(W*.035+1))**2)
    edge=np.asarray(Image.fromarray((m*255).astype('u1')).filter(ImageFilter.GaussianBlur(max(2,W*.05))),float)/255; v*=.62+.42*np.clip((edge-.45)*2,0,1)
    v*=dark; rgb=base[None,None]*v[...,None]; rgb+=np.array([70,84,24])*(vein*dark*(m>0))[...,None]; rgb=rgb*(1-mid[...,None]*.55)+np.array([176,190,96])*dark*mid[...,None]*.55
    rgb+=np.array([34,30,-10])*np.clip(t-.55,0,1)[...,None]*dark
    return Image.fromarray(np.dstack([np.clip(rgb,0,255),m*255]).astype('u1'),'RGBA')
GREENS=[(104,164,66),(82,146,66),(70,138,82),(132,176,62),(58,122,70)]
def place(cv,im,x,y,ang):
    """The leaf's stem goes to x, y; ang turns it (0 up, + to the right)."""
    w,h=im.size; big=Image.new('RGBA',(2*h+4,2*h+4)); big.paste(im,(h+2-w//2,2)); big=big.rotate(-ang,Image.BICUBIC,center=(h+2,h+2)); cv.alpha_composite(big,(0,0)) if 0 else paste(cv,big,int(x-h-2),int(y-h-2))
def paste(cv,im,x,y):
    x0,y0=max(0,-x),max(0,-y); x1,y1=min(im.width,cv.width-x),min(im.height,cv.height-y)
    if x1>x0 and y1>y0: cv.alpha_composite(im.crop((x0,y0,x1,y1)),(x+x0,y+y0))
def stem(cv,pts,w,col): ImageDraw.Draw(cv).line(pts,fill=col+(255,),width=int(w),joint='curve')
def clump(kind,seed):
    r=random.Random(seed); N=S*Q; cv=Image.new('RGBA',(N,N)); g=lambda:r.choice(GREENS)
    if kind=='ears':
        for i in range(17):
            k=i/16; back=1-k; a=(i*137%120-60)*(.55+.45*back); reach=N*(.62*back+.16+r.uniform(-.05,.05)); x=N/2+math.sin(math.radians(a))*reach*.50; y=N-math.cos(math.radians(a))*reach-10
            dark=.46+.54*k; q=(N/2+(i%5-2)*N*.012,N); m=((q[0]+x)/2-math.sin(math.radians(a))*N*.04,(q[1]+y)/2); stem(cv,[q,m,(x,y)],9*Q*.8,tuple(int(c*dark*.8) for c in (110,150,70)))
            L=N*r.uniform(.24,.33); place(cv,leaf('ear',L,L*.40,g(),dark,r),x,y,a*1.15+r.uniform(-14,14)+(60 if a>0 else -60)*.35)
    if kind=='banana':
        for i in range(15):
            k=i/14; a=(i*97%108-54)*(.62+.38*(1-k)); L=N*(.90-.34*k)*r.uniform(.88,1.0); place(cv,leaf('banana',L,L*.17,r.choice(GREENS[:2]+GREENS[3:4]),.48+.52*k,r),N/2+r.uniform(-.05,.05)*N,N*1.01,a)
    if kind=='bank':
        for i in range(210):
            k=i/149; x=r.uniform(.10,.90)*N; top=.93+.12*math.sin(x/N*9+1)+.08*math.sin(x/N*23)-1.1*max(0,abs(x/N-.5)-.28); y=N*(1-top*(1-k)*.84*r.uniform(.75,1.0))+N*.04
            kd=r.choice(['ear','blade','round','banana','blade','round']); L=N*r.uniform(.13,.24)*(1.25 if kd in('blade','banana') else 1); ed=min(x,N-x)/N; 
            if ed<.0: continue
            a=r.uniform(-58,58); place(cv,leaf(kd,L,L*{'ear':.40,'blade':.24,'round':.36,'banana':.2}[kd],g(),.34+.62*k*r.uniform(.8,1.1)+.06,r),x,min(y,N*1.02),a)
    if kind=='roof':
        for i in range(210):
            k=i/149; x=r.uniform(.10,.90)*N; low=.84+.20*math.sin(x/N*8+2)+.10*math.sin(x/N*19+1)-1.0*max(0,abs(x/N-.5)-.28); y=N*low*(1-k)*.78*r.uniform(.7,1.05)
            kd=r.choice(['blade','round','blade','ear']); L=N*r.uniform(.12,.21); ed=min(x,N-x)/N
            if ed<.0: continue
            place(cv,leaf(kd,L,L*{'ear':.38,'blade':.26,'round':.34}[kd],g(),.60-.24*k+r.uniform(0,.22),r),x,y-4,180+r.uniform(-50,50))
    return cv.resize((S,S),Image.LANCZOS)
sheet=Image.new('RGBA',(2*S,2*S))
for kind,seed,at in(('ears',5,(0,S)),('banana',8,(S,S)),('bank',3,(0,0)),('roof',4,(S,0))):
    c=clump(kind,seed); pad=10; c=c.resize((S-2*pad,S-pad if kind in('ears','banana','bank') else S-pad)); t=Image.new('RGBA',(S,S)); t.paste(c,(pad,pad if kind!='roof' else 0)); sheet.paste(t,at)
# colour under the clear parts, so edges don't go white or black when it's far off
a=np.asarray(sheet,float); al=a[...,3:]/255; rgb=a[...,:3]*al; acc=rgb.copy(); wt=al.copy()
for r in(2,6,18,60):
    b=np.dstack([np.asarray(Image.fromarray(acc[...,i].astype('f4')).filter(ImageFilter.GaussianBlur(r))) if 0 else __import__('scipy.ndimage',fromlist=['x']).gaussian_filter(rgb[...,i],r) for i in range(3)]); w=__import__('scipy.ndimage',fromlist=['x']).gaussian_filter(al[...,0],r)[...,None]; hole=wt<.02; f=b/np.maximum(w,1e-4); acc=np.where(hole&(w>.003),f*1,acc); wt=np.where(hole&(w>.003),1,wt)
full=np.where(al>.5,a[...,:3],np.where(wt>.02,acc/np.where(al>.02,np.maximum(al,.02),1),[50,84,44])); out=np.dstack([np.clip(full,0,255),a[...,3]]).astype('u1')
Image.fromarray(out).save('Assets/Aetherweave/Resources/Textures/Lodge3D/tex_jungle_leaves.png')
