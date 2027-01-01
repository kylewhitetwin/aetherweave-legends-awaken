"""Paints tex_market_goods.png (4 x 4 market goods, drawn by code) and packs tex_market_folk.png (the game's own townsfolk, small, on one
sheet). Run from the repo root. Cells count from the lower left: see CELLS."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from paintkit import *
CELLS=['maize','chilli','squash','cacao','flowers','pots','feathers','blankets','crates','fruit','rug','strings','reeds','shards','frieze','sacks']
def draw(kind):
    c=Cv(); r=c.r; F=N*.97
    if kind=='maize': heap(c,N/2,N*.60,N*.38,N*.34,46,lambda x,y:cob(c,x,y)); basket(c,N/2,N*.66,N*.40,N*.29); heap(c,N/2,N*.66,N*.34,N*.10,14,lambda x,y:cob(c,x,y))
    if kind=='chilli': heap(c,N/2,N*.60,N*.38,N*.36,120,lambda x,y:chilli(c,x,y)); basket(c,N/2,N*.66,N*.40,N*.29,(170,120,66)); heap(c,N/2,N*.66,N*.35,N*.10,46,lambda x,y:chilli(c,x,y))
    if kind=='squash':
        for x,y,w,col in((.30,.66,.17,(222,126,40)),(.68,.64,.19,(206,104,34)),(.50,.52,.15,(120,140,62)),(.20,.84,.15,(150,156,70)),(.50,.80,.20,(232,142,48)),(.80,.84,.15,(226,176,70))):
            for k in(-1,1,-.5,.5,0): c.ell(x*N+k*w*N*.55,y*N,w*N*.46,w*N*.70,tuple(int(q*(1-.08*abs(k))) for q in col))
            c.poly([(x*N-14,y*N-w*N*.62),(x*N+10,y*N-w*N*.62),(x*N+26,y*N-w*N*.92),(x*N+6,y*N-w*N*.94)],(112,96,48))
    if kind in('cacao','sacks'):
        for x,y,w in((.30,.70,.25),(.70,.70,.25),(.5,.77,.27)) :
            X,Y,W=x*N,y*N,w*N; c.poly([(X-W*.82,Y-W*.75),(X+W*.82,Y-W*.75),(X+W*1.0,Y+W*.3),(X+W*.86,F),(X-W*.86,F),(X-W*1.0,Y+W*.3)],(206,180,128) if kind=='cacao' else (190,160,112)); c.ell(X,Y-W*.75,W*.88,W*.24,(222,198,148))
            if kind=='cacao': heap(c,X,Y-W*.72,W*.74,W*.34,40,lambda a,b:c.ell(a,b,N*.021,N*.014,r.choice([(112,60,34),(92,46,28),(134,76,42)]),r.uniform(0,180)))
            else: c.ell(X,Y-W*.86,W*.72,W*.26,r.choice([(240,226,190),(226,170,70),(170,70,40)]))
            c.over(lambda d:[d.line([(X-W*.7+q*W*.35,Y-W*.3),(X-W*.62+q*W*.33,Y+W*.5)],fill=(120,90,52,90),width=7) for q in range(5)])
    if kind=='flowers':
        for i in range(34):
            a=r.uniform(-1,1); x=N/2+a*N*.36; y=N*.56-(1-abs(a)**2)*N*.40*r.uniform(.3,1); c.line([(N/2+a*N*.16,N*.68),(x,y)],9,(74,116,48)); c.ell(x+r.uniform(-20,20),y+50,N*.02,N*.05,(86,136,56),r.uniform(-60,60))
            col=r.choice([(244,150,28),(250,178,44),(238,118,24),(216,60,90),(246,222,120)]); R=N*r.uniform(.045,.07)
            for k in range(9): t=k*.698; c.ell(x+math.cos(t)*R*.62,y+math.sin(t)*R*.55,R*.44,R*.40,col)
            c.ell(x,y,R*.42,R*.38,tuple(int(q*.8) for q in col))
        c.poly([(N*.30,N*.64),(N*.70,N*.64),(N*.76,N*.80),(N*.66,F),(N*.34,F),(N*.24,N*.80)],(186,96,58)); c.ell(N/2,N*.645,N*.21,N*.035,(206,118,76)); c.over(lambda d:[d.line([(N*.26+i*N*.06,N*.80),(N*.29+i*N*.06,N*.76),(N*.32+i*N*.06,N*.80)],fill=(244,214,160,220),width=10) for i in range(8)])
    def pot(x,y,w,col,pat):
        X,Y,W=x*N,y*N,w*N; c.ell(X,Y,W,W*.92,col); c.poly([(X-W*.42,Y-W*.8),(X+W*.42,Y-W*.8),(X+W*.52,Y-W*1.22),(X-W*.52,Y-W*1.22)],col); c.ell(X,Y-W*1.22,W*.56,W*.13,tuple(min(255,int(q*1.12)) for q in col)); c.ell(X,Y-W*1.22,W*.42,W*.08,(60,34,26))
        def p(d):
            for i in range(-5,6):
                u=X+i*W*.2; q=(70,36,28,210) if pat==0 else (246,226,180,220)
                d.line([(u-W*.1,Y+W*.05),(u,Y-W*.12),(u+W*.1,Y+W*.05)],fill=q,width=9)
            for v in(-.28,.2): d.line([(X-W,Y+W*v),(X+W,Y+W*v)],fill=(70,36,28,200) if pat==0 else (246,226,180,200),width=8)
        c.over(p)
    if kind=='pots':
        for a in((.28,.56,.15,(190,104,62),0),(.68,.52,.17,(168,78,50),1),(.48,.44,.12,(214,150,96),0),(.20,.84,.135,(206,128,78),1),(.52,.82,.165,(184,92,58),1),(.82,.84,.13,(224,178,120),0)): pot(*a)
    if kind=='feathers':
        for i in range(30):
            a=math.radians(-50+100*((i*7)%30)/29); L=N*r.uniform(.60,.78); x0,y0=N/2+math.sin(a)*N*.05,N*.82; x,y=x0+math.sin(a)*L,y0-math.cos(a)*L; mx,my=(x0+x*1.4)/2.4,(y0+y*1.4)/2.4
            col=r.choice([(36,150,96),(28,120,140),(60,176,90),(200,40,44),(240,180,50),(40,90,180)]); c.ell(mx,my,N*.032,L*.40,col,-math.degrees(a)); c.line([(x0,y0),(x,y)],4,(230,220,180))
            c.ell(x-math.sin(a)*N*.05,y+math.cos(a)*N*.05,N*.022,N*.030,(246,214,90),-math.degrees(a)) if i%3==0 else None
        c.poly([(N*.40,N*.74),(N*.60,N*.74),(N*.66,F),(N*.34,F)],(150,96,52)); c.over(lambda d:[d.line([(N*.3,N*(.79+.06*i)),(N*.7,N*(.79+.06*i))],fill=(220,60,40,230),width=14) for i in range(3)])
    STR=[((196,44,34),(244,200,80)),((30,120,130),(246,230,190)),((232,160,40),(120,40,30)),((84,60,130),(244,190,90)),((240,226,196),(190,50,40)),((50,130,80),(246,220,120))]
    if kind=='blankets':
        for col in(0,1):
            X=N*(.27+.46*col)
            for i in range(7 if col==0 else 5):
                a,b=STR[(i*2+col*3)%6]; y=F-i*N*.088; w=N*(.21+.012*math.sin(i*2.2)); m,d=c.new(); d.rounded_rectangle([X-w,y-N*.084,X+w,y],radius=34,fill=255); c.shape(m,a); c.over(lambda d:[d.line([(X-w+20,y-N*q),(X+w-16,y-N*q)],fill=b+(235,),width=9) for q in(.026,.056)]+[d.rectangle([X-w+50+j*64,y-N*.046,X-w+74+j*64,y-N*.036],fill=b+(235,)) for j in range(6)])
    if kind=='crates':
        for X,Y,w,h in((.28,.97,.25,.34),(.74,.97,.24,.30),(.36,.63,.23,.28)):
            x0,x1,y1,y0=(X-w)*N,(X+w)*N,Y*N,(Y-h)*N; c.poly([(x0,y0),(x1,y0),(x1,y1),(x0,y1)],(94,62,38))
            for j in range(4): yy=y0+(y1-y0)*j/4; c.poly([(x0,yy+4),(x1,yy+4),(x1,yy+(y1-y0)/4-8),(x0,yy+(y1-y0)/4-8)],r.choice([(170,120,74),(154,106,64),(184,132,82)]))
            for x in(x0,x1-N*.045): c.poly([(x,y0-6),(x+N*.045,y0-6),(x+N*.045,y1),(x,y1)],(132,88,52))
        heap(c,N*.74,N*.68,N*.20,N*.15,20,lambda x,y:c.ell(x,y,N*.045,N*.045,r.choice([(214,60,34),(226,92,40),(120,150,50)])))
        heap(c,N*.36,N*.36,N*.18,N*.13,16,lambda x,y:c.ell(x,y,N*.036,N*.056,r.choice([(74,104,48),(92,124,54),(56,82,42)]),r.uniform(-60,60)))
    if kind=='fruit':
        g=[lambda x,y:c.ell(x,y,N*.05,N*.05,r.choice([(222,64,38),(236,96,44),(206,44,34)])),lambda x,y:c.ell(x,y,N*.055,N*.052,r.choice([(244,168,50),(248,190,70)]))]
        for i,x in enumerate((.27,.73)): heap(c,x*N,N*.66,N*.20,N*.26,34,g[i]); basket(c,x*N,N*.70,N*.22,N*.25,(196,144,78)); heap(c,x*N,N*.70,N*.18,N*.07,9,g[i])
    if kind=='rug':
        a,b,e=(188,42,36),(246,214,130),(28,104,116); m,d=c.new(); d.polygon([(N*.06,N*.03),(N*.94,N*.03),(N*.92,N*.90),(N*.08,N*.90)],fill=255); yy,xx=np.mgrid[0:N,0:N]; c.shape(m,a,.10*np.sin(xx/N*26)+.02,2.2)
        def p(d):
            for j in range(7):
                y=N*(.09+j*.118); col=(b,e,(240,150,50))[j%3]+(240,); d.line([(0,y),(N,y)],fill=col,width=16)
                for i in range(9):
                    x=N*(.10+i*.1)
                    if j%2==0: d.polygon([(x-32,y+62),(x,y+24),(x+32,y+62),(x,y+100)],fill=b+(240,)); d.polygon([(x-14,y+62),(x,y+46),(x+14,y+62),(x,y+78)],fill=e+(255,))
                    else: d.line([(x-34,y+84),(x-34,y+40),(x+14,y+40),(x+14,y+66),(x-8,y+66)],fill=b+(240,),width=12)
        c.over(p); [c.line([(N*(.10+i*.042),N*.89),(N*(.10+i*.042)+r.uniform(-9,9),N*.97)],9,b) for i in range(20)]
    if kind=='strings':
        for i in range(7):
            x=N*(.10+i*.133); L=N*r.uniform(.66,.94); c.line([(x,0),(x,L)],6,(150,120,70)); q=i%3
            for j in range(26): y=N*.03+L*.95*j/26; (chilli(c,x+r.uniform(-32,32),y+20) if q==0 else c.ell(x+r.uniform(-16,16),y+10,N*.030,N*.030,(244,162,36) if j%2 else (232,116,24)) if q==1 else c.ell(x+(j%2*2-1)*26,y+10,N*.018,N*.05,(104,140,64),(j%2*2-1)*-40))
    if kind=='reeds':
        for i in range(70):
            a=r.uniform(-.26,.26); x=N*.5+r.uniform(-.36,.36)*N; L=N*r.uniform(.45,.92); k=i/70; c.poly([(x-9,N),(x+9,N),(x+a*L+2,N-L)],tuple(int(q*(.55+.5*k)) for q in r.choice([(104,140,70),(132,150,74),(86,124,66)])))
            if i%6==0: c.ell(x+a*L,N-L+20,N*.014,N*.05,(120,76,42),-a*50)
    if kind=='shards':
        for i in range(15):
            x,y=N*r.uniform(.12,.88),N*r.uniform(.70,.93); q=N*r.uniform(.04,.10); t=r.uniform(0,6); c.poly([(x+math.cos(t+k*2.1)*q,y+math.sin(t+k*2.1)*q*.6) for k in range(3)],r.choice([(190,104,62),(168,78,50),(214,150,96)]))
        c.ell(N*.34,N*.80,N*.17,N*.13,(184,92,58)); c.ell(N*.43,N*.79,N*.07,N*.10,(58,32,24)); [chilli(c,N*r.uniform(.5,.9),N*r.uniform(.8,.94)) for _ in range(9)]
    if kind=='frieze':
        m,d=c.new(); d.rectangle([0,N*.36,N,N*.97],fill=255); c.shape(m,(188,54,38),np.zeros((N,N),'f4'),.1)
        def p(d):
            for y in(.40,.93): d.line([(0,N*y),(N,N*y)],fill=(246,222,160,255),width=20)
            for i in range(4):
                x=N*i/4; z=N/4; L=[(x+z*.04,N*.86),(x+z*.04,N*.74),(x+z*.22,N*.74),(x+z*.22,N*.62),(x+z*.40,N*.62),(x+z*.40,N*.48),(x+z*.90,N*.48),(x+z*.90,N*.78),(x+z*.62,N*.78),(x+z*.62,N*.62)]; d.line(L,fill=(246,222,160,255),width=26,joint='curve')
        c.over(p)
    return c.im.resize((S,S),Image.LANCZOS)
D='Assets/Aetherweave/Resources/Textures/Lodge3D/'
sheet=Image.new('RGBA',(4*S,4*S))
for i,k in enumerate(CELLS):
    im=draw(k); p=6; t=Image.new('RGBA',(S,S)); t.paste(im.resize((S-2*p,S-p)),(p,0 if k in('rug','strings') else p)); sheet.paste(im if k=='frieze' else t,(i%4*S,(3-i//4)*S))
bleed(sheet).save(D+'tex_market_goods.png')
FOLK=['adult_coati_woman','servant_rabbit_man','merchant_armadillo','adult_peccary_man','adult_kinkajou_woman','adult_coati_man','child_opossum_girl','fisherman_otter','servant_deer_woman','adult_kinkajou_man','child_squirrel_boy','adult_peccary_woman']
W,H=340,512; f=Image.new('RGBA',(2048,1024))
for i,n in enumerate(FOLK):
    im=Image.open('Assets/Aetherweave/Resources/Citizens/Full/'+n+'.png').convert('RGBA'); im=im.crop(im.getchannel('A').point(lambda v:255*(v>20)).getbbox()); k=min((W-12)/im.width,(H-12)/im.height); im=im.resize((int(im.width*k),int(im.height*k)),Image.LANCZOS); f.paste(im,(i%6*W+(W-im.width)//2,(1-i//6)*H+H-im.height-2))
bleed(f).save(D+'tex_market_folk.png')
