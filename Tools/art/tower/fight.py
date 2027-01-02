s=open('/tmp/shadow.py').read().replace("edge*V*.85","edge*V*.55").replace("*.9+gaussian_filter(al,4)*.35;ga=np.clip(gl,0,.8)","*.62+gaussian_filter(al,4)*.18;ga=np.clip(gl,0,.6)")
exec(s)
bg=Image.open('/tmp/stbg_Courtyard_Day_Clear_155.png').convert('RGB').crop((150,0,1174,576)).resize((1920,1080),Image.LANCZOS)
a=np.asarray(bg,float)/255;L=a.mean(2,keepdims=True);n=(a*.5+L*.5)*np.array([.36,.40,.78]);warm=np.clip((a[...,0]-a[...,2]-.42)*2.2,0,1)*np.clip((a.max(2)-.75)*4,0,1);n=n+gaussian_filter(warm,(26,26))[...,None]*np.array([1.,.55,.2])*1.1+warm[...,None]*np.array([.8,.5,.2])*.7
yy,xx=np.mgrid[-1:1:1080j,-1:1:1920j];n+=np.exp(-((xx-.5)/.5)**2-((yy-.35)/.5)**2)[...,None]*np.array([.16,.06,.30]);n*=(1-.4*np.clip(np.hypot(xx,yy)-.6,0,1))[...,None]
im=Image.fromarray(np.uint8(np.clip(n,0,1)*255)).convert('RGBA')
H1=[('brannoc','guard',640,640,300),('corin','idle',250,650,255),('lumen','skill',190,830,275),('kael','windup',560,850,300),('pip','idle',350,975,230)]
H2=[('elden','idle',1690,640,270),('bartholomew','guard',1290,650,310),('caelum','idle',1560,800,300),('durgan','idle',1270,870,330),('lin','windup',1660,985,290)]
# the threads that hold them, up into the dark
T=Image.new('RGBA',im.size);d=ImageDraw.Draw(T);rng=np.random.default_rng(8)
def threads(x,y,h):
    for k in range(5):
        x0=x+rng.uniform(-.24,.24)*h;y0=y-rng.uniform(.35,.92)*h;x1=1500+(x0-1500)*.72+rng.uniform(-16,16);N=60
        for i in range(N):
            u,v=i/N,(i+1)/N;f=lambda q:(x0+(x1-x0)*q+math.sin(q*7+k)*5*(1-q),y0*(1-q)-20*q);d.line([f(u),f(v)],fill=(196,150,255,int(215*(1-u)**.8+18)),width=2)
for id,p,x,y,h in H2: threads(x,y,h)
g=T.filter(ImageFilter.GaussianBlur(5));im.alpha_composite(g);im.alpha_composite(T)
for id,p,x,y,h in sorted(H1+H2,key=lambda q:q[3]): add(im,id,p,x,y,h*1.02,'B' if (id,p,x,y,h) in H2 else None)
rb=fit(op('UI/Relic/result_banner.png'),w=760);put(im,rb,580,4);text(im,'Floor 20',960,92,34,(255,226,160),'mm');text(im,'The Threadbound',960,138,46,(255,244,220),'mm')
im.convert('RGB').save('/tmp/fight.jpg',quality=94)
