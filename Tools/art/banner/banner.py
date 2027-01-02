"""The Ultimate banner as StageCutIn draws it, paused at 0.6 s. banner(id) -> 1920x1080"""
import json,os,sys,re,numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
R='/home/claude/aetherweave-legends-awaken/Assets/Aetherweave/';W,H=1920,1080
D=json.load(open(R+'Content/default_content.json',encoding='utf-8-sig'));CH={c['id']:c for c in D['characters']}
src=open(R+'Scripts/Runtime/Data/DataTypes.cs').read();src=src[src.index('class ElementInfo'):]
cols=[tuple(int(x) for x in m) for m in re.findall(r'new Color32\((\d+), (\d+), (\d+), 255\)',src)[:5]];order=['ember','tide','verdant','solar','arcane']
EN=re.search(r'enum Element \{([^}]*)\}',open(R+'Scripts/Runtime/Data/DataTypes.cs').read()).group(1);order=[x.strip().split('=')[0].strip().lower() for x in EN.split(',')]
F=lambda n,f='Cinzel-Black':ImageFont.truetype(R+'Resources/Fonts/%s.ttf'%f,int(n))
mix=lambda a,b,t:tuple(int(x+(y-x)*t) for x,y in zip(a,b))
def soft(w,h,col,a):
    yy,xx=np.mgrid[0:64,0:64];r=np.hypot((xx+.5)/32-1,(yy+.5)/32-1);al=np.clip(1-r,0,1)**2*255*a;im=Image.new('RGBA',(64,64),col+(0,));im.putalpha(Image.fromarray(al.astype('uint8')));return im.resize((int(w),int(h)),Image.BICUBIC)
def art_of(id):
    for s in ('_serious','_angry','_neutral',''):
        p=R+'Art/FullBody/%s%s.png'%(id,s)
        if os.path.exists(p): return Image.open(p).convert('RGBA'),s
def banner(id,bg,nudge=(0,0,1.)):
    c=CH[id];col=cols[order.index(c['element'])];bright=mix(col,(255,255,255),.35);bh=H*.38;bw=W*1.35;t=.6
    B=Image.new('RGBA',(int(bw),int(bh)),(0,0,0,0));B.paste((11,9,13,240),(0,0,int(bw),int(bh)))
    cx,cy=bw/2,bh/2;pt=lambda im,x,y:B.alpha_composite(im.crop((max(0,int(-(cx+x-im.width/2))),max(0,int(-(cy-y-im.height/2))),im.width,im.height)),(max(0,int(cx+x-im.width/2)),max(0,int(cy-y-im.height/2))))
    pt(soft(W*.7,bh*1.6,col,.38),-W*.2,0);pt(soft(W*.6,bh*1.2,bright,.12),W*.25,0)
    for y,l,th,sp,ph,a in zip((.18,.31,.44,.57,.66,.79,.25,.88),(.42,.25,.55,.30,.48,.22,.36,.28),(3,2,4,2,3,2,5,2),(3.1,4.2,2.6,3.8,2.9,4.6,3.4,4.),(0,.37,.71,.15,.52,.86,.29,.63),(.22,.16,.28,.14,.20,.12,.18,.15)):
        span=bw+W*.6;p=(ph+t*sp*W/span)%1;x=span/2-p*span;ln=Image.new('RGBA',(int(W*l),th),(255,255,255,int(a*255)));pt(ln,x,y*bh-bh/2) if -bw/2-W*l/2<x<bw/2+W*l/2 else None
    a,which=art_of(id);ah=bh/.55*nudge[2];aw=ah*a.width/a.height;ay=bh*.5+ah*.04-ah*.5+nudge[1];ax=-W*.2+W*.045*(t-.24)/.64+nudge[0]
    a=a.resize((int(aw),int(ah)),Image.LANCZOS).rotate(8,Image.BICUBIC,expand=True);sh=Image.new('RGBA',a.size,(0,0,0,0));sh.putalpha(a.getchannel('A').point(lambda v:int(v*.5)));pt(sh,ax+8,ay-8);pt(a,ax,ay)
    full=Image.new('RGBA',(int(bw),int(bh)+80),(0,0,0,0));g=soft(bw,46,col,.45);full.alpha_composite(g,(0,40-23));full.alpha_composite(g,(0,40+int(bh)-23));full.alpha_composite(B,(0,40))
    d=ImageDraw.Draw(full);d.rectangle((0,37,bw,43),fill=bright);d.rectangle((0,37+int(bh),bw,43+int(bh)),fill=bright)
    tx=cx+W*.02-W*.02*(t-.32)/.56;yy=lambda y:40+bh/2-y;nm=c['name'].split()[0] if not c['name'].startswith('The ') else c['name'];
    d.text((tx+6,yy(40)),nm,font=F(30),fill=bright,anchor='ls',stroke_width=2,stroke_fill=(0,0,0))
    sz=64
    while sz>34 and d.textlength(c['ultName'],font=F(sz))>W*.5: sz-=2
    d.text((tx,yy(-8)),c['ultName'],font=F(sz),fill=(255,226,140),anchor='lm',stroke_width=3,stroke_fill=(31,15,5));d.rectangle((tx+4,yy(-60),tx+4+W*.3,yy(-64)),fill=bright)
    full=full.rotate(-8,Image.BICUBIC,expand=True);im=bg.copy().convert('RGBA');ox,oy=(W-full.width)//2,(H-full.height)//2;im.alpha_composite(full.crop((max(0,-ox),max(0,-oy),max(0,-ox)+min(W,full.width),max(0,-oy)+min(H,full.height))),(max(0,ox),max(0,oy)));return im.convert('RGB'),which
def stage():
    im=Image.open('/tmp/fa/0060.jpg').resize((W,H),Image.LANCZOS);return Image.blend(im,Image.new('RGB',(W,H),(10,8,14)),.55)
if __name__=='__main__':
    im,w=banner(sys.argv[1],stage());im.save('/mnt/user-data/outputs/Banner_%s.jpg'%sys.argv[1].capitalize(),quality=93);print(w,order,cols)
