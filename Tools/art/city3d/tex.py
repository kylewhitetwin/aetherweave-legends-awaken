import random,math
from PIL import Image,ImageDraw,ImageFilter
random.seed(4);S=512
def mix(a,b,t):return tuple(int(a[i]*(1-t)+b[i]*t) for i in range(3))
def paint(base,alts,n=2600,L=(20,70),w=(4,13),ang=None,soft=.8):
    im=Image.new('RGB',(S,S),base);d=ImageDraw.Draw(im)
    for i in range(n):
        c=mix(base,random.choice(alts),random.random()*.8);x,y=random.random()*S,random.random()*S;l=random.uniform(*L);a=random.gauss(ang,.25) if ang is not None else random.random()*6.28
        dx,dy=math.cos(a)*l,math.sin(a)*l;ww=int(random.uniform(*w)*(1-.5*i/n))
        for ox in(-S,0,S):
            for oy in(-S,0,S):d.line([x+ox,y+oy,x+ox+dx,y+oy+dy],fill=c,width=max(1,ww))
    return im.filter(ImageFilter.GaussianBlur(soft))
def blocks(im,rows,cols,dark,light,wob=3):
    d=ImageDraw.Draw(im,'RGBA');h=S/rows
    for r in range(rows):
        off=(r%2)*.5*S/cols;y=r*h
        d.line([0,y,S,y],fill=dark+(200,),width=4);d.line([0,y+4,S,y+4],fill=light+(90,),width=3)
        for c in range(cols):
            x=(c*S/cols+off)%S;d.line([x,y,x+random.uniform(-wob,wob),y+h],fill=dark+(170,),width=4);d.line([x+4,y+4,x+4,y+h],fill=light+(70,),width=2)
            if random.random()<.4:
                k=random.choice([dark,light]);d.rectangle([x+4,y+4,min(S,x+S/cols-3),y+h-2],fill=k+(38,))
    return im
sv=lambda im,n:im.save('/tmp/cm/tex/%s.png'%n)
sv(blocks(paint((222,178,112),[(244,208,142),(196,146,84),(232,190,120),(210,160,104)]),6,4,(142,92,48),(255,232,176)),'stone')
sv(blocks(paint((176,112,70),[(204,140,88),(146,86,52),(188,120,70)]),6,4,(96,50,30),(236,176,116)),'darkstone')
sv(paint((243,233,212),[(255,250,238),(224,206,176),(248,238,218),(232,214,190)]),'plaster')
sv(paint((226,172,104),[(244,198,130),(204,146,84),(234,184,120)]),'roof')
sv(paint((186,44,34),[(214,66,44),(150,28,26),(200,52,36)],ang=0),'red')
sv(paint((24,128,130),[(44,164,158),(14,92,104),(34,142,138)],ang=0),'teal')
im=paint((150,96,50),[(186,126,68),(116,68,34),(166,108,58)],ang=math.pi/2,L=(60,200),w=(3,8));d=ImageDraw.Draw(im)
for i in range(8):d.line([i*64,0,i*64,S],fill=(74,40,20),width=5)
sv(im,'wood')
sv(paint((214,166,78),[(244,206,116),(166,116,48),(228,184,92)],n=5200,ang=math.pi/2,L=(30,90),w=(2,6),soft=.5),'thatch')
sv(paint((74,126,46),[(120,168,62),(38,84,38),(96,148,54),(58,108,44)],n=4200,L=(8,26),w=(6,14)),'leaf')
sv(paint((40,26,20),[(60,38,26),(24,14,12)]),'dark')
sv(paint((232,226,214),[(255,255,255),(200,190,176)]),'white')
for n,a,b,c in(('aw_red',(196,48,36),(236,172,64),(150,26,26)),('aw_gold',(222,154,40),(250,214,120),(176,104,26)),('aw_teal',(20,126,132),(94,200,186),(10,84,98))):
    im=paint(a,[c,mix(a,b,.3)],ang=math.pi/2,L=(40,120));d=ImageDraw.Draw(im,'RGBA')
    for i in range(4):x=i*128+30;d.rectangle([x,0,x+26,S],fill=b+(235,));d.rectangle([x+44,0,x+52,S],fill=c+(220,))
    sv(im.filter(ImageFilter.GaussianBlur(1)),n)
# stepped fret, gold on red: one motif per tile
im=paint((160,36,30),[(190,54,40),(126,24,24)]);d=ImageDraw.Draw(im);g=(240,186,72);k=S//16
for o in(0,8):
    for x,y,w,h in((0,2,1,12),(0,2,7,1.6),(5.4,2,1.6,9),(2.6,9.4,4.4,1.6),(2.6,5.6,1.4,5.2)):
        x0,y0=(x+o)*k,y*k;d.rectangle([x0+3,y0+5,x0+w*k+3,y0+h*k+5],fill=(96,16,16));d.rectangle([x0,y0,x0+w*k,y0+h*k],fill=g)
d.rectangle([0,0,S,k],fill=g);d.rectangle([0,S-k,S,S],fill=g);sv(im.filter(ImageFilter.GaussianBlur(1)),'fret')
sv(blocks(paint((204,104,58),[(226,132,76),(170,78,40),(214,116,66)]),6,4,(130,54,26),(248,176,120)),'terra')
sv(blocks(paint((92,138,150),[(124,168,172),(66,108,124),(96,150,140)]),6,4,(44,78,92),(180,214,210)),'blue')
def fretm(base,alts,name,g=(240,186,72),sh=(20,50,30)):
    im=paint(base,alts);d=ImageDraw.Draw(im);k=S//16
    for o in(0,8):
        for x,y,w,h in((0,2,1,12),(0,2,7,1.6),(5.4,2,1.6,9),(2.6,9.4,4.4,1.6),(2.6,5.6,1.4,5.2)):
            x0,y0=(x+o)*k,y*k;d.rectangle([x0+3,y0+5,x0+w*k+3,y0+h*k+5],fill=sh);d.rectangle([x0,y0,x0+w*k,y0+h*k],fill=g)
    d.rectangle([0,0,S,k],fill=g);d.rectangle([0,S-k,S,S],fill=g);sv(im.filter(ImageFilter.GaussianBlur(1)),name)
fretm((38,122,92),[(56,150,112),(22,92,70)],'fretg')
fretm((226,196,146),[(240,214,168),(206,170,120)],'fretc',g=(190,62,40),sh=(196,160,110))
fretm((34,92,140),[(52,120,168),(22,68,110)],'fretb',g=(244,236,214),sh=(16,46,76))
# the sun stone
im=paint((196,150,88),[(222,178,112),(166,118,62)]);d=ImageDraw.Draw(im);C=256
def ring(r,c):d.ellipse([C-r,C-r,C+r,C+r],fill=c)
def rays(n,r0,r1,w,c,o=0):
    for i in range(n):
        a=(i+o)*2*math.pi/n;p=lambda r,b:(C+math.sin(a+b)*r,C-math.cos(a+b)*r);d.polygon([p(r0,-w),p(r1,0),p(r0,w)],fill=c)
ring(254,(120,74,34));ring(246,(236,186,78));ring(226,(150,48,32))
for i in range(40):
    a=i*2*math.pi/40;x,y=C+math.sin(a)*215,C-math.cos(a)*215;d.rectangle([x-9,y-9,x+9,y+9],fill=(244,204,104))
ring(202,(236,186,78));ring(192,(38,122,104));rays(8,110,192,.2,(250,206,96));rays(8,110,186,.13,(196,58,36),.5);ring(128,(150,48,32));ring(118,(244,196,84));rays(16,70,116,.12,(206,84,40));ring(76,(150,48,32));ring(68,(255,222,122));ring(40,(240,170,58))
sv(im.filter(ImageFilter.GaussianBlur(1.2)),'sun')
im=paint((184,40,32),[(210,60,42),(150,26,24)],ang=math.pi/2);d=ImageDraw.Draw(im);d.rectangle([14,14,S-14,S-14],outline=(240,190,80),width=16)
for y in(110,210,310):d.line([80,y,256,y+90,432,y],fill=(246,206,110),width=34)
sv(im.filter(ImageFilter.GaussianBlur(1)),'banner')
