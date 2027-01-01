"""Brushes the battle places' picture sheets are painted with (goods.py, leaves.py, garden.py)."""
import numpy as np, math, random
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import gaussian_filter
S=512;Q=2;N=S*Q
class Cv:
    def __init__(s): s.im=Image.new('RGBA',(N,N)); s.r=random.Random(1)
    def shape(s,mask,col,light=None,line=3.2):
        """A filled shape with soft painted light from the upper left and a dark edge."""
        m=np.asarray(mask,'f4')/255; ys,xs=np.where(m>0)
        if len(ys)==0: return
        y0,y1,x0,x1=max(0,ys.min()-9),min(N,ys.max()+10),max(0,xs.min()-9),min(N,xs.max()+10); m=m[y0:y1,x0:x1]
        sz=max(4,min(y1-y0,x1-x0)*.16); h=gaussian_filter(m,sz); gy,gx=np.gradient(h); l=(gx*.75+gy*.95)*sz*1.5 if light is None else light[y0:y1,x0:x1]
        v=np.clip(.86+l,.42,1.32); inner=gaussian_filter(m,line*Q*.55); v*=.50+.50*np.clip((inner-.55)*3.2,0,1)
        c=np.array(col,'f4')[None,None]*v[...,None]; c+=np.clip(l-.16,0,1)[...,None]*np.array([90,76,40]); c*=np.array([1,1,1])-np.clip(.86-v,0,1)[...,None]*np.array([.05,.12,.0])
        s.im.alpha_composite(Image.fromarray(np.dstack([np.clip(c,0,255),m*255]).astype('u1'),'RGBA'),(int(x0),int(y0)))
    def new(s): m=Image.new('L',(N,N)); return m,ImageDraw.Draw(m)
    def ell(s,x,y,rx,ry,col,a=0):
        R=int(max(rx,ry)*1.5)+4; t=Image.new('L',(2*R,2*R)); ImageDraw.Draw(t).ellipse([R-rx,R-ry,R+rx,R+ry],fill=255)
        if a: t=t.rotate(a,Image.BICUBIC)
        m=Image.new('L',(N,N)); m.paste(t,(int(x-R),int(y-R))); s.shape(m,col)
    def poly(s,p,col): m,d=s.new(); d.polygon(p,fill=255); s.shape(m,col)
    def line(s,p,w,col): m,d=s.new(); d.line(p,fill=255,width=int(w),joint='curve'); s.shape(m,col,line=1.5)
    def over(s,f):
        t=Image.new('RGBA',(N,N)); f(ImageDraw.Draw(t)); a=np.asarray(s.im)[...,3]; b=np.array(t); b[...,3]=np.minimum(b[...,3],a); s.im.alpha_composite(Image.fromarray(b,'RGBA'))
def basket(c,x,y,w,h,col=(186,134,70)):
    """A woven basket whose rim is at y; w half width."""
    c.poly([(x-w,y),(x+w,y),(x+w*.78,y+h),(x+w*.5,y+h*1.07),(x-w*.5,y+h*1.07),(x-w*.78,y+h)],col)
    def weave(d):
        for j in range(6):
            yy=y+h*(j+.4)/6
            for i in range(13):
                k=(i+.5*(j%2))/13; q=w*(1-.2*(j/6)); xx=x-q+2*q*k; d.arc([xx-2,yy-h*.05,xx+2*q/13,yy+h*.11],180,360,fill=(96,58,26,150),width=5)
    c.over(weave); c.ell(x,y,w*1.05,w*.20,(208,158,88)); c.ell(x,y-2,w*.92,w*.14,(74,46,26))
def heap(c,x,y,w,h,n,f):
    """Things piled on a basket: back ones first."""
    p=[]
    for i in range(n):
        u=c.r.uniform(-1,1); top=h*(1-abs(u)**1.8); v=c.r.uniform(0,1)**.7; p.append((u*w*.9,-top*(1-v)*1.0))
    for a,b in sorted(p,key=lambda q:q[1]): f(x+a,y+b)
def cob(c,x,y):
    a=c.r.uniform(-75,75); c.ell(x,y,N*.030,N*.078,c.r.choice([(244,196,62),(238,178,50),(250,214,96),(150,60,70)]),a)
    r=math.radians(a); ex,ey=x+math.sin(r)*N*.06*1,y+math.cos(r)*N*.06; c.ell(ex,ey,N*.022,N*.045,(132,160,70),a)
def chilli(c,x,y): c.ell(x,y,N*.017,N*.064,c.r.choice([(206,40,26),(186,26,22),(226,66,28),(150,20,22)]),c.r.uniform(-85,85))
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
def bleed(im):
    a=np.asarray(im,'f4'); al=a[...,3:]/255; rgb=a[...,:3]; out=rgb.copy(); done=al[...,0]>.5; col=rgb*(al>.5)
    for r in(1.5,4,10,30):
        w=gaussian_filter((al[...,0]>.5).astype('f4'),r); f=np.dstack([gaussian_filter(col[...,i],r) for i in range(3)])/np.maximum(w,1e-4)[...,None]; n=(~done)&(w>.01); out[n]=f[n]; done|=n
    out[~done]=(96,70,48); return Image.fromarray(np.dstack([out,a[...,3]]).clip(0,255).astype('u1'),'RGBA')
