import numpy as np,json,math,functools,sys
from PIL import Image,ImageDraw,ImageFont,ImageFilter
R='/home/claude/aetherweave-legends-awaken/Assets/Aetherweave/';RS=R+'Resources/';W,H=1920,1080
op=functools.lru_cache(None)(lambda p:Image.open((RS if not p.startswith('Art') else R)+p).convert('RGBA'))
F=lambda n,f='Cinzel-Black':ImageFont.truetype(RS+'Fonts/%s.ttf'%f,int(n))
CUR=6   # floors cleared; floor 7 is next
def fit(im,w=None,h=None): k=(w/im.width) if w else h/im.height;return im.resize((max(1,int(im.width*k)),max(1,int(im.height*k))),Image.LANCZOS)
def tile(t,w,h,s,ox=0,oy=0):
    q=t.resize((s,s),Image.LANCZOS);o=Image.new('RGBA',(w,h))
    for x in range(-(ox%s),w,s):
        for y in range(-(oy%s),h,s): o.paste(q,(x,y))
    return o
def nine(im,w,h,c,k=1.):   # carved frame: corners kept, edges stretched
    im=im.resize((int(im.width*k),int(im.height*k)),Image.LANCZOS);c=int(c*k);o=Image.new('RGBA',(w,h));a,b=im.size
    for (x0,x1,X0,X1) in((0,c,0,c),(c,a-c,c,w-c),(a-c,a,w-c,w)):
        for (y0,y1,Y0,Y1) in((0,c,0,c),(c,b-c,c,h-c),(b-c,b,h-c,h)): o.paste(im.crop((x0,y0,x1,y1)).resize((X1-X0,Y1-Y0),Image.LANCZOS),(X0,Y0))
    return o
def glow(d,c,a): y,x=np.mgrid[0:d,0:d];r=np.hypot(x-d/2,y-d/2)/(d/2);v=np.clip(1-r,0,1)**2*255*a;return Image.fromarray(np.dstack([np.broadcast_to(np.array(c,'uint8'),(d,d,3)),v.astype('uint8')]))
def put(b,im,x,y): 
    X,Y=int(x),int(y);im=im.crop((max(0,-X),max(0,-Y),min(im.width,b.width-X),min(im.height,b.height-Y)))
    if im.width>0 and im.height>0: b.alpha_composite(im,(max(0,X),max(0,Y)))
def text(b,s,x,y,sz,c,a='la',f='Cinzel-Black',sh=3): d=ImageDraw.Draw(b);d.text((x+1,y+sh),s,font=F(sz,f),fill=(0,0,0,210),anchor=a,stroke_width=2);d.text((x,y),s,font=F(sz,f),fill=c,anchor=a)
def gold(b,s,x,y,sz,a='la'):
    f=F(sz);m=Image.new('L',b.size);ImageDraw.Draw(m).text((x,y),s,font=f,fill=255,anchor=a);bb=m.getbbox();d=ImageDraw.Draw(b);d.text((x+2,y+5),s,font=f,fill=(0,0,0,220),anchor=a,stroke_width=3);d.text((x,y),s,font=f,fill=(58,26,8,255),anchor=a,stroke_width=3)
    t=np.clip((np.arange(b.height)-bb[1])/(bb[3]-bb[1]),0,1);st=[0,.3,.46,.53,.62,.78,1];co=np.array([(255,252,226),(255,246,200),(255,222,120),(224,150,48),(246,190,84),(255,232,150),(255,240,180)]);g=np.stack([np.interp(t,st,co[:,i]) for i in range(3)],1);b.paste(Image.fromarray(np.uint8(np.broadcast_to(g[:,None],(b.height,b.width,3)))).convert('RGBA'),(0,0),m)
greca=op('BattleHud/banner_gold.png')
def strip(w,h): s=fit(greca,h=h);o=Image.new('RGBA',(w,h));[o.paste(s,(x,0)) for x in range(0,w,s.width)];return o
# ---------------- the tower: painted parts on one layer, lit by its own torches
alb=Image.new('RGBA',(W,H));lights=[];em=Image.new('RGBA',(W,H));front=Image.new('RGBA',(W,H));CX=505
wall=op('Textures/Lodge3D/tex_stone_block_wall.png');dark=op('Textures/Lodge3D/tex_temple_stone_dark.png');cloth=op('Textures/Lodge3D/tex_door_cloth.png')
def tier(n,top,h,half,boss=False):
    done=n<=CUR;cur=n==CUR+1;w=half*2;x0=CX-half;led=30
    t=tile(wall,w,h,300,n*97,n*53);a=np.asarray(t,float).copy();l=a[...,:3].mean(2,keepdims=True);a[...,:3]=(l*.72+a[...,:3]*.28)*np.array([.96,.93,.90]) ;
    if boss: q=np.asarray(tile(dark,w,h,420,30,60),float);a[...,:3]=np.clip(q[...,:3]*2.3+8,0,255)
    yy=np.arange(h)[:,None,None]/h;a[...,:3]*=(.62+.45*yy)*np.where(np.arange(h)[:,None,None]<46,.55+.45*np.arange(h)[:,None,None]/46,1);xx=np.abs(np.linspace(-1,1,w))[None,:,None];a[...,:3]*=1-.35*xx**4
    alb.paste(Image.fromarray(a.clip(0,255).astype('uint8')),(x0,top+led))
    # painted end posts
    for s in(-1,1):
        p=tile(op('Textures/Lodge3D/tex_beam_painted.png').crop((60,0,166,512)).resize((512,512)),44,h,150);p=p.resize((44,h));X=x0-6 if s<0 else CX+half-38;alb.alpha_composite(p,(X,top+led));ImageDraw.Draw(alb).rectangle((X,top+led,X+44,top+led+h),outline=(30,14,8,255),width=3)
    # the ledge: a stone lip seen a little from above, then the gold key strip
    lip=tile(wall,w+60,18,260,n*31,40);alb.alpha_composite(lip,(x0-30,top));alb.alpha_composite(strip(w+60,led-6),(x0-30,top+14));sh=Image.new('RGBA',(w+20,26));ImageDraw.Draw(sh).rectangle((0,0,w+20,12),fill=(0,0,0,190));alb.alpha_composite(sh.filter(ImageFilter.GaussianBlur(7)),(x0-10,top+led+2))
    # the doorway
    dw,dh=(176,h-52) if boss else (118,h-34);dx,dy=CX-dw//2,top+led+h-dh;d=ImageDraw.Draw(alb);d.rectangle((dx-16,dy-16,dx+dw+16,dy+dh),fill=(96,70,52,255),outline=(24,12,8,255),width=3);alb.alpha_composite(strip(dw+52,20),(dx-26,dy-22));inn=Image.new('RGBA',(dw,dh),(14,9,10,255))
    if done or cur: g=glow(int(dh*2.1),(255,176,82) if done else (255,120,60),.95);inn.alpha_composite(g.crop((g.width//2-dw//2,g.height//2-dh//3,g.width//2-dw//2+dw,g.height//2-dh//3+dh)))
    if boss: g=glow(int(dh*2.2),(255,52,30),.9);inn.alpha_composite(g.crop((g.width//2-dw//2,g.height//2-dh//3,g.width//2-dw//2+dw,g.height//2-dh//3+dh)))
    em.alpha_composite(inn,(dx,dy))
    if not done and not cur and not boss: em.alpha_composite(Image.blend(cloth.resize((dw,dh),Image.LANCZOS),Image.new('RGBA',(dw,dh),(8,8,22,255)),.66),(dx,dy))
    # torches: lit as he clears each floor, one pair beside the door of the next one
    for s in(-1,1):
        tx=CX+s*(dw//2+58);tp=fit(op('Farm/farm_torch.png'),h=132 if not boss else 158);ty=top+led+h-tp.height-18
        if done or cur or boss: alb.alpha_composite(tp,(int(tx-tp.width/2),ty));em.alpha_composite(tp.crop((0,0,tp.width,int(tp.height*.36))),(int(tx-tp.width/2),ty));lights.append((tx,ty+24,(1.,.60,.26) if not boss else (1.,.34,.18),1.5 if done else 1.25,250 if not boss else 300));em.alpha_composite(glow(190,(255,140,50) if not boss else (255,70,34),.55),(int(tx-95),ty-72))
        else: q=np.asarray(tp).copy();q[:int(tp.height*.27),:,3]=0;alb.alpha_composite(Image.fromarray(q),(int(tx-tp.width/2),ty))
    if boss:
        for s,nm in((-1,'b'),(1,'b')):
            hd=fit(op('Textures/Lodge3D/tex_ruins_head_a.png'),h=int(h*.82));X=CX+s*(half-118)-hd.width//2;alb.alpha_composite(hd,(X,top+led+h-hd.height+14))
            lights.append((X+hd.width//2,top+led+h-30,(1.,.3,.16),.8,190))
    # steps up to the next ledge, one side then the other
    if not boss:
        s=1 if n%2 else -1;N=9;sw=26;tot=h+led-4;st=Image.new('RGBA',(N*sw+4,tot+4));tt=tile(wall,N*sw+4,tot+4,210,n*11,9);m=Image.new('L',st.size);dd=ImageDraw.Draw(m)
        for i in range(N): dd.rectangle((i*sw,tot-int(tot*(i+1)/N),(i+1)*sw,tot+4),fill=255)
        st.paste(tt,(0,0),m);dd=ImageDraw.Draw(st)
        for i in range(N): y=tot-int(tot*(i+1)/N);dd.rectangle((i*sw,y,(i+1)*sw+3,y+6),fill=(236,206,172,255));dd.rectangle((i*sw,y+6,(i+1)*sw,y+9),fill=(60,34,24,255));dd.line((i*sw,y,i*sw,y+int(tot/N)),fill=(60,34,24,255),width=3)
        if s<0: st=st.transpose(Image.FLIP_LEFT_RIGHT)
        X=CX+(half-64-st.width if s>0 else -half+64);q=Image.new('RGBA',(st.width+80,st.height+80));k_=Image.new('L',q.size);k_.paste(st.getchannel('A'),(40,40));q.putalpha(k_.filter(ImageFilter.GaussianBlur(13)).point(lambda v:int(v*.85)));q.paste((0,0,0,0),(0,q.height-40,q.width,q.height));alb.alpha_composite(q,(X-40-s*10,top+4-40+6));a_=np.asarray(st,float).copy();a_[...,:3]=np.clip(a_[...,:3]*np.array([1.16,1.06,.90]),0,255);st=Image.fromarray(a_.astype('uint8'));alb.alpha_composite(st,(X,top+4))
        px=CX-s*(half-122)
    else: px=CX
    return dict(top=top,led=led,h=h,half=half,px=px,door=(dx,dy,dw,dh),base=top+led+h,boss=boss,n=n,s=0 if boss else s)
T={};y=158;T[10]=tier(10,y,248,372,True);y+=278
for n in(9,8,7,6): T[n]=tier(n,y,162,386+(9-n)*12);y+=192
# light it
A=np.asarray(alb,float)/255;yy,xx=np.mgrid[0:H,0:W];amb=np.ones((H,W,3))*np.array([.30,.36,.56])
for x,y_,c,s,r in lights: f=np.clip(1-np.hypot(xx-x,(yy-y_)*1.1)/r,0,1)**1.7*s;amb+=f[...,None]*np.array(c)
tw=A.copy();tw[...,:3]=1-np.exp(-A[...,:3]*amb*1.35);tower=Image.fromarray(np.uint8(np.clip(tw,0,1)*255))
bg=op('Art/Backgrounds/bg_night.png').resize((2240,1260),Image.LANCZOS).crop((120,0,2040,1080)).filter(ImageFilter.GaussianBlur(2.2));im=Image.blend(bg,Image.new('RGBA',bg.size,(8,10,30,255)),.28)
rng=np.random.default_rng(4)
for i in range(130): z=int(rng.choice([5,7,9,16],p=[.5,.3,.15,.05]));put(im,glow(z,(225,232,255),rng.uniform(.4,1)),rng.uniform(0,W),rng.uniform(0,420))
sh=Image.new('RGBA',(W,H));sh.putalpha(alb.getchannel('A').filter(ImageFilter.GaussianBlur(26)).point(lambda v:int(v*.75)));im.alpha_composite(sh);im.alpha_composite(tower);im.alpha_composite(em)
# ---------------- who stands there
def chibi(id,pose,h,flip=False,tintc=None,k=0.):
    p=op('BattleSprites/%s_chibi/%s.png'%(id,pose));p=p.crop(p.getbbox());p=fit(p,h=h);p=p.transpose(Image.FLIP_LEFT_RIGHT) if flip else p
    if tintc: a=np.asarray(p,float).copy();a[...,:3]=a[...,:3]*(1-k)+np.array(tintc)*k;p=Image.fromarray(a.astype('uint8'))
    return p
def stand(p,x,base,sc=1): s=Image.new('RGBA',(int(p.width*1.0),26));ImageDraw.Draw(s).ellipse((6,6,s.width-6,20),fill=(0,0,0,170));put(im,s.filter(ImageFilter.GaussianBlur(4)),x-s.width/2,base-15);put(im,p,x-p.width/2,base-p.height)
t7=T[7];put(im,glow(330,(255,190,90),.55),CX-62-165,t7['base']-250);stand(chibi('kael','idle',158),CX-58,t7['base']+4)
b=chibi('caelum','idle',186,True);stand(b,CX,T[10]['base']+2)
# what waits behind the next door
for id,x,hh in(('thornboar',CX+168,84),): stand(chibi(id,'idle',hh,False),x,t7['base']+4)
# floor plaques
for n,t in T.items():
    done=n<=CUR;cur=n==CUR+1;cy=t['base']-86 if not t['boss'] else t['top']+2
    if t['boss']:
        rb=op('UI/Relic/result_banner.png');rb=fit(rb,w=430);put(im,rb,CX-215,t['top']-50);text(im,'Floor 10  ·  Boss',CX,t['top']+27,33,(255,236,190),'mm');continue
    if t['base']>H+60: cy=min(cy,H-72)
    ring=fit(op('UI/Relic/reward_ring.png'),w=124);x=t['px'];d=Image.new('RGBA',(124,124));ImageDraw.Draw(d).ellipse((14,14,110,110),fill=(20,14,14,250));
    if done: d.alpha_composite(glow(124,(255,170,60),.45))
    if cur: put(im,glow(260,(255,200,90),.8),x-130,cy-130)
    d.alpha_composite(ring);d2=d
    if not done and not cur: a=np.asarray(d,float).copy();g=a[...,:3].mean(2,keepdims=True);a[...,:3]=(g*.7+a[...,:3]*.3)*np.array([.50,.53,.68]);d2=Image.fromarray(a.astype('uint8'))
    put(im,d2,x-62,cy-62)
    if cur or done: gold(im,str(n),x,cy+1,46,'mm')
    else: text(im,str(n),x,cy+1,44,(150,152,178),'mm')
    if done: ck=fit(op('UI/Relic/ctl_check.png'),w=44);put(im,ck,x+28,cy+22)
    if not done and not cur: lk=fit(op('UI/Relic/sym_lock.png'),w=38);put(im,lk,x+32,cy+22)
# darker sky behind the title and at the foot
v=Image.new('RGBA',(W,H));a=np.zeros((H,W,4),'uint8');a[...,:3]=(8,7,16);yy_=np.arange(H);a[...,3]=(np.clip(1-yy_/150,0,1)**1.2*225+np.clip((yy_-1000)/80,0,1)*130).clip(0,235).astype('uint8')[:,None];im.alpha_composite(Image.fromarray(a))
# the whole climb at a glance
x=40;tp,bt=176,1040;ln=Image.new('RGBA',(8,bt-tp),(20,14,12,230));put(im,ln,x-4,tp);yb=lambda n:bt-(bt-tp)*(n-.5)/25;d=ImageDraw.Draw(im);d.rectangle((x-3,yb(CUR+1),x+3,bt),fill=(255,190,80,255))
for n in range(1,26):
    r=12 if n%5==0 else 6;yy0=yb(n);c=(255,200,96) if n<=CUR else (226,66,50) if n%5==0 else (116,112,128);d.ellipse((x-r-3,yy0-r-3,x+r+3,yy0+r+3),fill=(18,11,10,255));d.ellipse((x-r,yy0-r,x+r,yy0+r),fill=c)
    if n%5==0: text(im,str(n),x+26,yy0,20,(255,222,160) if n<=CUR else (214,170,160),'lm','Cinzel-Bold',2)
put(im,glow(70,(255,220,120),1),x-35,yb(CUR+1)-35)
# ---------------- title
bb=nine(op('Rail/rail_tab.png'),230,100,64,.62);put(im,bb,30,16);text(im,'‹ Towers',145,66,30,(255,232,180),'mm');gold(im,'Starlit Ascent',290,18,54);text(im,'3-star and 4-star heroes only   ·   6 of 25 floors cleared',292,88,25,(236,222,200),'la','AlegreyaSans-Regular',2)
cb=fit(op('Rail/currency_bar.png'),w=330);put(im,cb,1560,22);put(im,fit(op('UI/Relic/cur_gold.png'),h=40),1604,35);text(im,'24,350',1740,55,27,(255,240,210),'mm','AlegreyaSans-Bold',2)
# ---------------- the floor you are looking at
PX,PY,PW,PH=1010,122,870,930;fr=nine(op('Rail/rail_tab_on.png'),PW,PH,70,1.);sd=Image.new('RGBA',(PW+80,PH+80));ImageDraw.Draw(sd).rectangle((40,44,PW+40,PH+44),fill=(0,0,0,200));put(im,sd.filter(ImageFilter.GaussianBlur(20)),PX-40,PY-40);put(im,fr,PX,PY)
gold(im,'Floor 7',PX+58,PY+44,60);text(im,'Enemy level 28   ·   3 waves',PX+62,PY+122,27,(232,216,190),'la','AlegreyaSans-Regular',2);text(im,'No stamina needed',PX+PW-60,PY+80,25,(190,226,170),'rm','AlegreyaSans-Regular',2)
def rule(y): a=np.zeros((4,PW-116,4),'uint8');a[...,:3]=(210,160,80);a[...,3]=(np.sin(np.linspace(0,np.pi,PW-116))**.6*210)[None];put(im,Image.fromarray(a),PX+58,y)
def head(s,y): text(im,s,PX+60,y,25,(255,206,110),'la','Cinzel-Bold',2)
rule(PY+172);head('Waiting for you',PY+190);EL={'cinderbat':'ember','mossling':'verdant','thornboar':'verdant','reefjaw':'tide'};EL.update(json.load(open('/tmp/el.json')))
for i,(id,nm) in enumerate((('mossling','Mossling'),('thornboar','Thornback Boar'),('reefjaw','Reefjaw Crab'),('cinderbat','Cinder Bat'))):
    X=PX+68+i*190;q=fit(op('Art/Enemies/%s.png'%id),w=122);m=Image.new('L',(122,122));ImageDraw.Draw(m).ellipse((4,4,118,118),fill=255);c=Image.new('RGBA',(122,122));c.paste(q,(0,0),m);put(im,c,X+16,PY+236);put(im,fit(op('UI/Relic/reward_ring.png'),w=156),X-1,PY+219);ei=fit(Image.open(R+'Art/Icons/el_%s.png'%EL[id]).convert('RGBA'),w=42);put(im,ei,X+110,PY+236);text(im,nm,X+77,PY+392,21,(236,224,204),'mm','AlegreyaSans-Regular',2)
rule(PY+410);head('First clear',PY+422)
for i,(ic,n) in enumerate((('item_scroll','3'),('item_gold','375'),('item_totem_3','2'),('item_totem_4','1'))):
    X=PX+68+i*190;q=fit(Image.open(R+'Art/Items/%s.png'%ic).convert('RGBA'),h=92);put(im,glow(150,(255,190,90),.35),X+2,PY+446);put(im,q,X+77-q.width/2,PY+466);text(im,'x '+n if n!='375' else n,X+118,PY+546,27,(255,244,220),'lm','AlegreyaSans-Bold',2)
rule(PY+578);head('Your team',PY+590)
TM=json.load(open('/tmp/tm.json'))
for i,id in enumerate(TM):
    X=PX+60+i*152;q=Image.open(R+'Art/Portraits/%s.png'%id).convert('RGBA');s=min(q.size);q=q.crop(((q.width-s)//2,0,(q.width+s)//2,s)).resize((118,118),Image.LANCZOS);f4=op('Rail/rail_tab_on.png');put(im,q,X+6,PY+634);put(im,nine(op('UI/Relic/rim_small_painted.png'),134,134,int(op('UI/Relic/rim_small_painted.png').width*.18),134/op('UI/Relic/rim_small_painted.png').width*1.25 if False else 1.) if False else Image.new('RGBA',(1,1)),0,0)
    fr_=op('UI/Relic/card_frame_4.png' if i!=3 else 'UI/Relic/card_frame_3.png');dd=ImageDraw.Draw(im);dd.rectangle((X+2,PY+630,X+127,PY+755),outline=(70,36,12,255),width=8);dd.rectangle((X+3,PY+631,X+126,PY+754),outline=(232,176,80,255),width=4)
cb=nine(op('Rail/rail_tab.png'),0 or 250,104,64,.62);put(im,cb,PX+56,PY+776);text(im,'Change team',PX+181,PY+828,26,(255,232,180),'mm')
gb=nine(op('Rail/rail_tab_summon_on.png'),500,112,64,.66);put(im,glow(700,(255,180,70),.28).resize((760,260)),PX+180,PY+706);put(im,gb,PX+318,PY+772);gold(im,'Climb to floor 7',PX+568,PY+828,37,'mm')
im.convert('RGB').save('/tmp/tower.jpg',quality=94)
