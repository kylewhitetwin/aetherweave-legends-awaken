# Muse's sheets (2 Jan 2027) into the game's pictures. cut.py first: it leaves the single things in C. Change I, C and R to your folders.
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from cut import *
import os,json
C='/home/claude/cut/'; R='/home/claude/aetherweave-legends-awaken/Assets/Aetherweave/Resources/'
def op(n): return Image.open(C+n+'.png')
def dewhite(im,t=205,s=40):
    a=np.array(im); rgb=a[...,:3].astype(int); w=(rgb.min(-1)>t)&(rgb.max(-1)-rgb.min(-1)<s); a[...,3]=np.where(nd.binary_dilation(w,iterations=2),0,a[...,3]); im=Image.fromarray(a,'RGBA'); return im.crop(im.getbbox())
rects={}
for k in 'nets baskets water garlands supper turkeys traders blankets atole gate moss bigwords monster kiln dance'.split():
    p=op(k)
    if k in('garlands','nets'): p=dewhite(p)
    if k=='baskets':
        a=np.array(p); rgb=a[...,:3].astype(int); w=(rgb.min(-1)>232)&(rgb.max(-1)-rgb.min(-1)<14); lab,n=nd.label(w)
        for i in range(1,n+1):
            m=lab==i
            if m.sum()>60: a[...,3][nd.binary_dilation(m,iterations=3)]=0
        p=Image.fromarray(a,'RGBA')
    s=min(480/p.width,440/p.height); p=p.resize((round(p.width*s),round(p.height*s)),3)
    c=Image.new('RGBA',(512,512)); x=(512-p.width)//2; y=508-p.height; c.alpha_composite(p,(x,y)); c.save(R+'Keepsakes/town_%s.png'%k); rects[k]=(x/512,4/512,p.width/512,p.height/512)
json.dump(rects,open('/tmp/rects.json','w'))
P=R+'Hearth/Party/'
# garland: two lengths of it side by side
g=dewhite(op('garland')); n3=856; g=g.resize((n3,round(g.height*n3/g.width)),3); b=Image.new('RGBA',(2560,g.height)); [b.alpha_composite(g.crop((0,0,min(n3,2560-int(i*853.3)),g.height)),(int(i*853.3),0)) for i in range(3)]; b.save(P+'garland.png'); print('garland',b.size)
# table: its top made deeper, so the food has room to stand
t=op('table').resize((2560,round(524)),3); top=78; a=t.crop((0,4,2560,top)).resize((2560,142),3); rest=t.crop((0,top,2560,top+250)); tb=Image.new('RGBA',(2560,392)); tb.paste(a,(0,0)); tb.paste(rest,(0,142)); tb.save(P+'table.png'); print('table',tb.size)
# food
F=Image.new('RGBA',(2280,340)); base=332
def put(n,cx,w,sq=1.0,up=0,flip=False):
    p=op(n); p=p.resize((w,round(p.height*w/p.width*sq)),3)
    if flip: p=p.transpose(0)
    sh=Image.new('L',(w+40,60)); 
    from PIL import ImageDraw,ImageFilter
    ImageDraw.Draw(sh).ellipse((30,14,w+10,46),fill=150); sh=sh.filter(ImageFilter.GaussianBlur(9)); s=Image.new('RGBA',sh.size,(30,6,4,0)); s.putalpha(sh)
    y=base-up; F.alpha_composite(s,(int(cx-w/2-20),min(280,y-40))); F.alpha_composite(p,(int(cx-w/2),y-p.height))
put('tamales',235,380,up=22); put('cups',530,210,up=34); put('fruit',800,360,up=6); put('cake',1140,400,.62,up=24); put('burner',1500,260,up=16); put('cups',1760,210,up=34,flip=True); put('tortillas',2040,360,up=14)
F.save(P+'food.png')
# reeds
rd=op('reeds'); al=np.array(rd)[...,3]>40; lab,n=nd.label(al); obj=sorted([o for o in nd.find_objects(lab) if (o[0].stop-o[0].start)>300],key=lambda o:o[1].start)
for i,o in enumerate(obj): p=rd.crop((o[1].start,o[0].start,o[1].stop,o[0].stop)); p=p.resize((round(p.width*.62),round(p.height*.62)),3); p.save(P+'reed_%d.png'%i); print('reed',p.size)
k=op('knot'); k=k.resize((300,round(k.height*300/k.width)),3); k.save(P+'knot.png'); print('knot',k.size)
j=op('jar'); j=j.resize((296,round(j.height*296/j.width)),3); j.save(P+'jar.png'); print('jar',j.size)
a=np.array(j); h,w=a.shape[:2]; yy,xx=np.mgrid[0:h,0:w]; cx,cy,rx,ry=446/888*w,133/942*h,268/888*w,108/942*h
inside=((xx-cx)/rx)**2+((yy-cy)/ry)**2<1; a[...,3]=np.where(inside|(yy<cy),0,a[...,3]); Image.fromarray(a,'RGBA').save(P+'jar_front.png')
