import sys;sys.path.insert(0,'/tmp')
from banner import *
U=Image.open(R+'Resources/Textures/Lodge3D/tex_fx_ultimate.png').convert('RGBA');E8=Image.open(R+'Resources/Textures/Lodge3D/tex_fx_elements.png').convert('RGBA')
uc=lambda n:(lambda s:U.crop((n%4*s,n//4*s,n%4*s+s,n//4*s+s)))(U.width//4)
ec=lambda n:(lambda c,r:E8.crop((c*256,r*256,c*256+256,r*256+256)))(n%4+n//32*4,n%32//4)
EMB=['Sun','JadeFlower','Tree','Whirlpool','FireWreath','Loom','Bloom','Cards']
def emblem(id):
    p=R+'Resources/BattleSprites/%s_chibi/set.json'%id;u=json.load(open(p)).get('ultfx','') if os.path.exists(p) else '';e=CH[id]['element']
    r={'cardring':'FireWreath','jadeflower':'JadeFlower','clover':'Tree','sunburst':'FireWreath' if e=='ember' else 'Sun','splash':'Bloom' if e=='verdant' else 'Whirlpool'}.get(u)
    return EMB.index(r or {'ember':'FireWreath','tide':'Whirlpool','solar':'Sun','arcane':'Loom','verdant':'Bloom'}[e])
BITS={'ember':(0,1,2),'tide':(5,5,6),'verdant':(9,10,21),'solar':(22,13,22),'arcane':(15,15,22)}
FR=json.load(open('/tmp/frames.json')) if os.path.exists('/tmp/frames.json') else {}
OPEN=1.0
def banner_b(id,bg,t=.62,S=1.,seed=None):
    """t: seconds from the start; S: output scale"""
    c=CH[id];W_,H_=int(W*S),int(H*S);col=cols[order.index(c['element'])];bright=mix(col,(255,255,255),.35);base=(226,132,30) if c['element']=='solar' else col;deep=mix(base,(6,8,12),.78);mid=mix(base,(10,12,16),.34);bh=int(H_*.46);bw=int(W_*1.35);pad=int(400*S);fr=FR.get(id,[0,0,1])
    eo=lambda x:1-(1-min(1,max(0,x)))**3;ei=lambda x:min(1,max(0,x))**3
    sy=1. if t>=.13 else (lambda x:1+2.9*(x-1)**3+1.9*(x-1)**2)(t/.13)
    if t>=1.28: sy=1-ei((t-1.28)/.14)
    sy=max(.001,sy);x0,x1=-.20,.95
    hx=(-.85+(x0+.85)*eo((t-.03)/.24)) if t<.27 else x0+.04*(t-.27)/.87 if t<1.14 else x0+.04+(x1-x0)*ei((t-1.14)/.2);hx*=W_
    nx=.55-(.55-.045)*eo((t-.14)/.22) if t<.36 else .045-.02*(t-.36)/.78 if t<1.14 else .025+.6*ei((t-1.14)/.2)
    full=Image.new('RGBA',(bw,bh+2*pad),(0,0,0,0));cy=bh/2+pad
    def on(dst,im,x,y):
        X,Y=int(bw/2+x-im.width/2),int(dst.height/2-y-im.height/2)
        if X>=bw or Y>=dst.height or X+im.width<=0 or Y+im.height<=0: return
        dst.alpha_composite(im.crop((max(0,-X),max(0,-Y),min(im.width,bw-X),min(im.height,dst.height-Y))),(max(0,X),max(0,Y)))
    body=Image.new('RGBA',(bw,bh),deep+(248,));on(body,soft(W_*1.5,bh*3.4,mid,1.),-W_*.20,0);on(body,soft(W_*.55,bh*1.5,bright,.28),hx,0)
    ek=emblem(id);k=min(1,eo((t-.10)/.30));es=int(bh*(.5+1.32*k));still=EMB[ek]=='Tree';em=uc(ek).resize((es,es),Image.LANCZOS).rotate(0 if still else 25-28*t,Image.BICUBIC);em.putalpha(em.getchannel('A').point(lambda v:int(v*.62*k)));on(body,em,hx*.35-W_*.13,-bh*.02)
    rng=np.random.default_rng(7)
    for i in range(14):
        L,th,sp,ph,al,y=rng.uniform(.12,.5),int(rng.choice([2,3,4,6])),rng.uniform(2.4,4.6),rng.random(),rng.uniform(.12,.34),rng.uniform(-.46,.46);span=bw+W_*.6;p=(ph+t*sp*W_/span)%1;on(body,Image.new('RGBA',(int(W_*L),max(1,int(th*S))),bright+(int(al*255),)),span/2-p*span,y*bh)
    full.alpha_composite(body,(0,pad));g=soft(bw,90*S,col,.6);full.alpha_composite(g,(0,pad-int(45*S)));full.alpha_composite(g,(0,pad+bh-int(45*S)))
    d=ImageDraw.Draw(full);q=lambda y,a,f:d.rectangle((0,y-a,bw,y+a),fill=f);q(pad,4*S,bright);q(pad+17*S,1*S,(255,226,140,150));q(pad+bh-17*S,1*S,(255,226,140,150))
    a,_=art_of(id);ah=int(bh*2.05*fr[2]);a=a.resize((int(ah*a.width/a.height),ah),Image.LANCZOS).rotate(8,Image.BICUBIC,expand=True);ay=bh*.5+bh*.28+fr[1]*bh-ah*.47
    L=Image.new('RGBA',full.size,(0,0,0,0));al=a.getchannel('A').filter(ImageFilter.GaussianBlur(9*S));gl=Image.new('RGBA',a.size,bright+(0,));gl.putalpha(al.point(lambda v:int(v*.75)));ax=hx+fr[0]*W_;on(L,gl,ax,ay);on(L,a,ax,ay)
    A=np.array(L);A[pad+bh:,:,3]=0;full.alpha_composite(Image.fromarray(A));d=ImageDraw.Draw(full);q(pad+bh,4*S,bright)
    bits=BITS[c['element']];rng=np.random.default_rng(11)
    for i in range(16):
        s=rng.uniform(44,118)*S;cell=int(bits[i%3]);ph=rng.random();sp=rng.uniform(.55,1.1);y0=rng.uniform(-.62,.75);r0=rng.uniform(0,360);rs=rng.uniform(-220,220);p=(ph+t*sp)%1;x=(.62-1.3*p)*W_;y=(y0+.10*np.sin(p*9+i))*bh;al=min(1,t/.2)*min(1,max(0,(1.3-t)/.15))*np.sin(np.pi*min(1,p*1.02))**.4
        if abs(x-hx)<W_*.085 and y>-.05*bh: continue   # never over his face
        if x>W_*.02 and abs(y)<bh*.27: continue          # nor over the name
        b=ec(cell).resize((int(s),int(s)),Image.LANCZOS)
        b=b.rotate((8+15*np.sin(p*20+i)) if c['element'] in('ember',) else 180 if cell in(13,15,5) else r0+rs*t,Image.BICUBIC,expand=True);b.putalpha(b.getchannel('A').point(lambda v:int(v*al)));on(full,b,x,y)
    tx=bw/2+W_*nx;n0=c['name'].split();nm=' '.join(n0[:2]) if n0[0] in('The','Sir','Lord') else n0[0];nm=nm.rstrip(',');sz=86
    while d.textlength(c['ultName'],font=F(sz*S))>W_*.43: sz-=2
    sz*=S;d=ImageDraw.Draw(full);d.text((tx+6*S,cy-sz*.62-8*S),nm,font=F(40*S),fill=bright,anchor='ls',stroke_width=max(1,int(3*S)),stroke_fill=(0,0,0));d.text((tx,cy+8*S),c['ultName'],font=F(sz),fill=(255,226,140),anchor='lm',stroke_width=max(1,int(4*S)),stroke_fill=(31,15,5));bwid=W_*.38*eo((t-.28)/.2);d.rectangle((tx+4*S,cy+sz*.62+14*S,tx+4*S+bwid,cy+sz*.62+19*S),fill=bright)
    if sy<.995: q_=full.resize((bw,max(1,int(full.height*sy))),Image.BICUBIC);full=Image.new('RGBA',full.size,(0,0,0,0));full.alpha_composite(q_.crop((0,max(0,(q_.height-full.height)//2),bw,max(0,(q_.height-full.height)//2)+min(full.height,q_.height))),(0,max(0,(full.height-q_.height)//2)))
    full=full.rotate(-8,Image.BICUBIC,expand=True)
    fd=1-min(1,max(0,(t-1.32)/.14))
    if fd<1: full.putalpha(full.getchannel('A').point(lambda v:int(v*fd)))
    im=bg.copy().convert('RGBA');ox,oy=(W_-full.width)//2,(H_-full.height)//2;im.alpha_composite(full.crop((-ox,max(0,-oy),-ox+W_,max(0,-oy)+min(H_,full.height))),(0,max(0,oy)))
    if t<.1: im=Image.blend(im.convert('RGB'),Image.new('RGB',im.size,'white'),.5*(1-t/.1))
    return im.convert('RGB')
def sheets(out,ids=None,n=12):
    ids=ids or [c for c in CH];bg=stage().resize((960,540));res=[]
    for k in range(0,len(ids),n):
        g=ids[k:k+n];S_=Image.new('RGB',(3*640,((len(g)+2)//3)*360))
        for i,id in enumerate(g): S_.paste(banner_b(id,bg,S=.5).resize((640,360),Image.LANCZOS),(i%3*640,i//3*360))
        p='%s_%d.jpg'%(out,k//n+1);S_.save(p,quality=90);res.append(p)
    return res
if __name__=='__main__': print(sheets('/tmp/bs'))
