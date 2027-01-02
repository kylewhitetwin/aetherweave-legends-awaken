import sys;sys.path.insert(0,'/tmp')
from banner3 import *
from PIL import ImageChops,ImageEnhance
RS=R+'Resources/'
op=lambda p:Image.open(RS+p).convert('RGBA')
def fade(im,a): im=im.copy();im.putalpha(im.getchannel('A').point(lambda v:int(v*a)));return im
def tint(im,c,k=1.): g=np.asarray(im.convert('L'),float)/255;a=np.asarray(im.getchannel('A'));c=np.array(c)/255;rgb=np.clip(g[...,None]*c*k*1.25,0,1);return Image.fromarray(np.uint8(np.dstack([rgb*255,a])),'RGBA')
def greca(w,h):
    """the carved gold key pattern, from the rail's own tab frame, laid end to end"""
    t=op('Rail/rail_tab_on.png');s=t.crop((96,7,456,37));s=s.resize((int(360*h/30),h),Image.LANCZOS);o=Image.new('RGBA',(w,h))
    for i,x in enumerate(range(0,w,s.width)): o.paste(s if i%2==0 else s.transpose(Image.FLIP_LEFT_RIGHT),(x,0))
    return o
def rays(n,w,h,cx,cy,col,a,seed=3):
    yy,xx=np.mgrid[0:h//2,0:w//2]*2.;an=np.arctan2(yy-cy,xx-cx);r=np.hypot(xx-cx,yy-cy)/h;rng=np.random.default_rng(seed);v=np.zeros_like(r)
    for k in range(n): c=rng.uniform(-np.pi,np.pi);wd=rng.uniform(.03,.10);v+=rng.uniform(.4,1)*np.exp(-(((an-c+np.pi)%(2*np.pi)-np.pi)/wd)**2)
    v=np.clip(v,0,1)*np.exp(-r/1.5)*np.clip(r/.25,0,1)*a*255;return Image.fromarray(np.dstack([np.broadcast_to(np.array(col,'uint8'),v.shape+(3,)),v.astype('uint8')])).resize((w,h),Image.BICUBIC)
def streak(w,h,col,a):
    x=np.linspace(0,1,w)[None];y=np.linspace(-1,1,max(3,h))[:,None];v=(x**.7*(1-x)**.25*1.5)*np.exp(-(y/.55)**2)*a*255;v=np.clip(v,0,255);return Image.fromarray(np.dstack([np.broadcast_to(np.array(col,'uint8'),v.shape+(3,)),v.astype('uint8')]))
def goldtext(txt,f,S):
    w=int(f.getlength(txt))+int(60*S);h=int(f.size*1.7);m=Image.new('L',(w,h));ImageDraw.Draw(m).text((int(30*S),h//2),txt,font=f,fill=255,anchor='lm');o=Image.new('RGBA',(w,h))
    sh=Image.new('L',(w,h));ImageDraw.Draw(sh).text((int(33*S),h//2+int(7*S)),txt,font=f,fill=255,anchor='lm',stroke_width=int(6*S));o.paste((0,0,0),(0,0),sh.filter(ImageFilter.GaussianBlur(7*S)).point(lambda v:int(v*.8)))
    k=Image.new('L',(w,h));ImageDraw.Draw(k).text((int(30*S),h//2),txt,font=f,fill=255,anchor='lm',stroke_width=int(4*S));o.paste((58,26,8),(0,0),k)
    k=Image.new('L',(w,h));ImageDraw.Draw(k).text((int(30*S),h//2),txt,font=f,fill=255,anchor='lm',stroke_width=int(1.6*S));o.paste((168,96,28),(0,0),k)
    y=np.linspace(0,1,h);st=[(0,(255,252,226)),(.34,(255,246,200)),(.47,(255,222,120)),(.52,(224,150,48)),(.60,(246,190,84)),(.75,(255,232,150)),(1,(255,240,180))];g=np.array([[np.interp(v,[s[0] for s in st],[s[1][c] for s in st]) for c in range(3)] for v in y]);g=Image.fromarray(np.uint8(np.broadcast_to(g[:,None],(h,w,3))));o.paste(g,(0,0),m);return o
def gems(im,col):
    import colorsys
    a=np.asarray(im,float)/255;r_,g_,b_=a[...,0],a[...,1],a[...,2];mx=a[...,:3].max(2);mn=a[...,:3].min(2);cool=np.clip((np.minimum(g_,b_)-r_)*5,0,1)[...,None]
    c=np.array(col)/255;L=mx[...,None];shade=np.clip(c*L*1.15+np.clip(L-.72,0,1)*1.1,0,1);o=a.copy();o[...,:3]=a[...,:3]*(1-cool)+shade*cool;return Image.fromarray(np.uint8(o*255),'RGBA')
def near_bit(e,s,rng,S):
    """what passes close to the lens, out of focus"""
    if e in('arcane','solar'):
        w=int(s*1.7);h=int(s*.34);c=(214,170,255) if e=='arcane' else (255,214,120);xs_=np.sin(np.pi*np.linspace(0,1,w))[None]**1.6;ys_=np.exp(-(np.linspace(-1,1,h)[:,None]/.42)**2);v_=(xs_*ys_*235);p=Image.fromarray(np.dstack([np.broadcast_to(np.array(c,'uint8'),v_.shape+(3,)),v_.astype('uint8')]));o=Image.new('RGBA',(w,w));o.alpha_composite(p,(0,(w-h)//2));g=soft(w*.5,w*.5,c,.5);o.alpha_composite(g,((w-g.width)//2,(w-g.height)//2));return o.rotate(rng.uniform(-28,8),Image.BICUBIC,expand=True)
    return None
def banner_c(id,bg,S=1.):
    c=CH[id];W_,H_=int(W*S),int(H*S);col=cols[order.index(c['element'])];base=(226,132,30) if c['element']=='solar' else col;bright=mix(col,(255,255,255),.35);bh=int(H_*.45);bw=int(W_*1.35);pad=int(400*S);fr=FR.get(id,[0,0,1]);cy=bh/2+pad;hx=-W_*.20
    def on(dst,im,x,y):
        X,Y=int(bw/2+x-im.width/2),int(dst.height/2-y-im.height/2)
        if X>=bw or Y>=dst.height or X+im.width<=0 or Y+im.height<=0: return
        dst.alpha_composite(im.crop((max(0,-X),max(0,-Y),min(im.width,bw-X),min(im.height,dst.height-Y))),(max(0,X),max(0,Y)))
    # the band: painted plaster in his colour, lit from behind him, darker at the ends and edges
    st=op('Rail/rail_tab.png').crop((70,60,480,205)).convert('L').resize((bw//2,int(bw/2*145/410)),Image.BICUBIC);st=np.asarray(st,float);st=(st-st.mean())/st.std();st=np.tile(st,(2,2))[:bh,:bw];st=np.pad(st,((0,bh-st.shape[0]),(0,bw-st.shape[1])),mode='reflect') if st.shape!=(bh,bw) else st
    x=(np.arange(bw)-bw/2)/W_;y=(np.arange(bh)-bh/2)/bh;X,Y=np.meshgrid(x,y);lit=np.exp(-((X+.20)/.34)**2-(Y/.75)**2);v=(.17+.52*lit)*(1-.55*(np.abs(Y)*2)**3)*(1-.45*np.clip(np.abs(X)/.66,0,1)**2);b=np.array(base,float);rgb=b[None,None]*v[...,None]+np.array(mix(base,(255,255,255),.45),float)*(.20*lit**2)[...,None];rgb*=(1+.10*st)[...,None]
    body=Image.fromarray(np.uint8(np.dstack([np.clip(rgb,0,255),np.full((bh,bw),255)])))
    me=op('UI/Relic/meander.png');mh=int(bh*.30);me=tint(me.resize((int(me.width*mh/me.height),mh),Image.LANCZOS),bright);mw=me.width
    for yy_ in (.335,-.335):
        for i in range(-int(bw/2/mw)-1,int(bw/2/mw)+2): on(body,fade(me,.10),i*mw,yy_*bh)
    on(body,rays(16,bw,bh,bw/2+hx,bh/2,mix(base,(255,255,255),.55),.42),0,0)
    # his emblem as a carved sun-stone: the game's own ring, the emblem glowing inside it
    D_=int(bh*1.72);ring=gems(op('BattleHud/hud_rim_ready.png'),col).resize((D_,D_),Image.LANCZOS);disc=Image.new('RGBA',(D_,D_));ImageDraw.Draw(disc).ellipse((D_*.09,)*2+(D_*.91,)*2,fill=mix(base,(4,8,10),.86)+(250,));on(body,soft(D_*1.5,D_*1.5,bright,.55),hx,0);on(body,disc.filter(ImageFilter.GaussianBlur(2*S)),hx,0)
    e=int(D_*.80);em=uc(emblem(id)).resize((e,e),Image.LANCZOS).rotate(12,Image.BICUBIC);gl=Image.new('RGBA',em.size,bright+(0,));gl.putalpha(em.getchannel('A').filter(ImageFilter.GaussianBlur(20*S)).point(lambda q:int(q*.45)));on(body,gl,hx,0);eg=np.asarray(em.filter(ImageFilter.GaussianBlur(1.6*S)),float).copy();el=eg[...,:3].mean(2,keepdims=True)/255;yy0,xx0=np.mgrid[-1:1:eg.shape[0]*1j,-1:1:eg.shape[1]*1j];core=np.exp(-(np.hypot(xx0,yy0)/.62)**2)[...,None];eg[...,:3]=np.clip((eg[...,:3]*.62+np.array(mix(col,(255,240,200),.45))*el*.38)*(.42+.75*core),0,255);on(body,fade(Image.fromarray(eg.astype('uint8')),.92),hx,0);on(body,ring.rotate(8,Image.BICUBIC),hx,0)
    rng=np.random.default_rng(5)
    for i in range(20): L=int(W_*rng.uniform(.18,.62));on(body,streak(L,int(rng.choice([6,8,12,18])*S),mix(col,(255,255,255),.7),rng.uniform(.14,.42)),rng.uniform(-.6,.6)*bw,rng.uniform(-.42,.42)*bh)
    full=Image.new('RGBA',(bw,bh+2*pad));sh=Image.new('RGBA',(bw,bh+int(80*S)),(0,0,0,0));ImageDraw.Draw(sh).rectangle((0,int(40*S),bw,bh+int(40*S)),fill=(0,0,0,235));full.alpha_composite(sh.filter(ImageFilter.GaussianBlur(22*S)),(0,pad-int(28*S)));g=soft(bw,150*S,col,.55);full.alpha_composite(g,(0,pad-int(75*S)));full.alpha_composite(g,(0,pad+bh-int(75*S)));full.alpha_composite(body,(0,pad))
    gh=int(38*S);gr=greca(bw,gh);shade=np.zeros((int(46*S),bw,4),'uint8');shade[...,3]=(np.linspace(1,0,int(46*S))**1.6*170).astype('uint8')[:,None];sd=Image.fromarray(shade)
    full.alpha_composite(sd,(0,pad+gh//2));full.alpha_composite(sd.transpose(Image.FLIP_TOP_BOTTOM),(0,pad+bh-gh//2-sd.height))
    xl=np.linspace(-1,1,bw)[None];gleam=np.clip(.72+.5*np.exp(-((xl+.30)/.16)**2)+.25*np.exp(-((xl-.34)/.10)**2),0,1.3)
    ga=np.asarray(gr,float).copy();ga[...,:3]=np.clip(ga[...,:3]*gleam[...,None],0,255);gr=Image.fromarray(ga.astype('uint8'));full.alpha_composite(gr,(0,pad-gh//2))
    # him
    a,_=art_of(id);ah=int(bh*2.10*fr[2]);a=a.resize((int(ah*a.width/a.height),ah),Image.LANCZOS).rotate(8,Image.BICUBIC,expand=True);al=a.getchannel('A');ay=bh*.5+bh*.28+fr[1]*bh-ah*.47;ax=hx+fr[0]*W_;L=Image.new('RGBA',full.size)
    ds=Image.new('RGBA',a.size,(0,0,0,0));ds.putalpha(al.filter(ImageFilter.GaussianBlur(16*S)).point(lambda q:int(q*.72)));on(L,ds,ax+20*S,ay-16*S)
    gl=Image.new('RGBA',a.size,mix(col,(255,255,255),.45)+(0,));gl.putalpha(al.filter(ImageFilter.GaussianBlur(5*S)).point(lambda q:int(q*.55)));on(L,gl,ax-3*S,ay+3*S)
    # a lit edge from his emblem, and the band's colour in his shadows toward the bottom
    A=np.asarray(a,float).copy();AL=A[...,3]/255;sf=np.asarray(al.filter(ImageFilter.GaussianBlur(7*S)),float)/255;edge=np.clip((1-sf)*2.2,0,1)*AL;lum=A[...,:3].mean(2)/255;k=(edge*.58)[...,None];A[...,:3]=A[...,:3]*(1-k)+np.array(mix(col,(255,255,255),.55))*k
    yy=np.linspace(0,1,A.shape[0])[:,None];q=np.clip((yy-.34)/.30,0,1)**1.4*.55;A[...,:3]=A[...,:3]*(1-q[...,None])+np.array(mix(base,(4,8,10),.72))*q[...,None];A[...,:3]=np.clip((A[...,:3]/255-.5)*1.06+.515,0,1)*255;on(L,Image.fromarray(A.astype('uint8')),ax,ay)
    Z=np.array(L);Z[pad+bh:,:,3]=0;full.alpha_composite(Image.fromarray(Z));full.alpha_composite(gr.transpose(Image.FLIP_TOP_BOTTOM),(0,pad+bh-gh//2))
    # the name
    tx=bw/2+W_*.055;tw=W_*.415;sz=92
    while F(sz*S).getlength(c['ultName'])>tw: sz-=2
    pl=soft(W_*.86,bh*.92,(0,0,0),.85);on(full,pl,W_*.27,-4*S);n0=c['name'].split();nm=(' '.join(n0[:2]) if n0[0] in('The','Sir','Lord') else n0[0]).rstrip(',')
    gt=goldtext(c['ultName'],F(sz*S),S);full.alpha_composite(gt,(int(tx-30*S),int(cy-gt.height/2+12*S)));top=cy-sz*S*.62-2*S
    ic=None
    for p in ('UI/Relic/el_%s.png'%c['element'],'Icons/%s.png'%c['element']):
        if os.path.exists(RS+p): ic=op(p)
    d=ImageDraw.Draw(full);fx=F(42*S);nx=tx+4*S;d.text((nx+2*S,top+4*S),nm,font=fx,fill=(0,0,0,190),anchor='ls',stroke_width=int(4*S));d.text((nx,top),nm,font=fx,fill=(246,250,246),anchor='ls',stroke_width=max(1,int(2*S)),stroke_fill=mix(base,(4,8,10),.6));x1=nx+fx.getlength(nm)+22*S
    d.text((x1,top-3*S),c['name'].split(' ',1)[1] if False else c.get('title',''),font=F(25*S,'Cinzel-Bold'),fill=mix(col,(255,255,255),.55),anchor='ls',stroke_width=max(1,int(2*S)),stroke_fill=(10,14,14))
    yb=cy+sz*S*.62+34*S;ln=Image.new('RGBA',(int(W_*.40),int(6*S)));aa=np.zeros((ln.height,ln.width,4),'uint8');aa[...,:3]=(238,186,88);aa[...,3]=(np.clip(1.25-np.linspace(0,1.25,ln.width),0,1)*255).astype('uint8')[None];aa[:max(1,int(2*S)),:,:3]=(255,240,190);aa[-max(1,int(2*S)):,:,:3]=(140,84,26);full.alpha_composite(Image.fromarray(aa),(int(tx+18*S),int(yb+1*S)))
    gem=gems(op('Rail/currency_divider.png'),col).crop((0,104,35,152));gem=gem.resize((int(44*S),int(60*S)),Image.LANCZOS);full.alpha_composite(gem,(int(tx-22*S),int(yb-26*S)))
    # leaves, near ones large and out of focus
    rng=np.random.default_rng(21);bits=BITS[c['element']]
    for i in range(24):
        near=i>=19;s=(rng.uniform(190,300) if near else rng.uniform(34,104))*S;p=ec(int(bits[i%3])).resize((int(s),)*2,Image.LANCZOS).rotate(rng.uniform(0,360) if c['element'] not in('ember',) else 10,Image.BICUBIC,expand=True);xx=rng.uniform(-.56,.52)*W_;yy_=rng.uniform(-.62,.72)*bh
        if near: xx=[-.50,-.02,.50,.30,-.40][i-19]*W_;yy_=[-.50,.62,-.55,.70,.66][i-19]*bh;nb=near_bit(c['element'],s,rng,S);p=fade(nb.filter(ImageFilter.GaussianBlur(5*S)),.85) if nb else fade(p.filter(ImageFilter.GaussianBlur(9*S)),.80)
        else:
            if abs(xx-hx)<W_*.10 and yy_>-.15*bh or xx>W_*.02 and abs(yy_)<bh*.33: continue
            p=ImageEnhance.Brightness(p).enhance(rng.uniform(.75,1.1));shd=Image.new('RGBA',p.size);shd.putalpha(p.getchannel('A').filter(ImageFilter.GaussianBlur(5*S)).point(lambda q:int(q*.55)));on(full,shd,xx+8*S,yy_-10*S)
            if s<56*S: p=p.filter(ImageFilter.GaussianBlur(1.2*S))
        on(full,p,xx,yy_)
    if c['rarity']>=5:
        rng=np.random.default_rng(31)
        for i in range(90):
            z=rng.uniform(3,15)*S*(1 if rng.random()<.85 else 1.9);dx,dy=rng.normal(hx+W_*.05,W_*.24),rng.uniform(-.52,.95)*bh;on(full,soft(z*3,z*3,(255,196,90),rng.uniform(.4,.9)),dx,dy);on(full,soft(z,z,(255,250,220),rng.uniform(.6,1)),dx,dy)
    full=full.rotate(-8,Image.BICUBIC,expand=True);im=bg.copy().convert('RGBA');vg=np.zeros((H_,W_,4),'uint8');yy,xx=np.mgrid[-1:1:H_*1j,-1:1:W_*1j];vg[...,:3]=mix(base,(0,0,0),.90);vg[...,3]=np.uint8(np.clip(.35+.45*np.hypot(xx,yy)**1.6,0,.88)*255);im.alpha_composite(Image.fromarray(vg))
    ox,oy=(W_-full.width)//2,(H_-full.height)//2;im.alpha_composite(full.crop((-ox,max(0,-oy),-ox+W_,max(0,-oy)+min(H_,full.height))),(0,max(0,oy)));return im.convert('RGB')
if __name__=='__main__':
    bg=Image.open('/tmp/fa/0060.jpg').resize((W,H),Image.LANCZOS);banner_c(sys.argv[1] if len(sys.argv)>1 else 'lin',bg).save('/tmp/c_%s.jpg'%(sys.argv[1] if len(sys.argv)>1 else 'lin'),quality=94)
