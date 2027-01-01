"""Paints tex_garden_plants.png: what grows in the canal gardens (4 x 4, drawn by code). Run from the repo root."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from paintkit import *
CELLS=['marigold','cosmos','amaranth','sunflower','maize','beans','squash','herbs','lilies','sedge','nopal','agave','willow','grass','dahlia','heron']
GR=[(92,150,62),(76,132,58),(112,164,66),(66,122,66)]
def draw(kind):
    c=Cv(); r=c.r=random.Random(len(kind)*7+ord(kind[0])); F=N*.985; pick=r.choice
    def bloom(x,y,R,col,mid,n=9,flat=.86):
        for k in range(n): t=k*2*math.pi/n+.3; c.ell(x+math.cos(t)*R*.62,y+math.sin(t)*R*.62*flat,R*.42,R*.40,tuple(int(q*r.uniform(.9,1.06)) for q in col))
        c.ell(x,y,R*.36,R*.34,mid)
    def pom(x,y,R,col):
        for q,m in((1,.80),(.72,.94),(.42,1.08)):
            for k in range(int(11*q)+3): t=k*2*math.pi/(int(11*q)+3)+q; c.ell(x+math.cos(t)*R*q*.72,y+math.sin(t)*R*q*.62,R*.30,R*.27,tuple(min(255,int(v*m)) for v in col))
    def bank(n,h,L,w=.30,kinds=('blade','round')):
        for i in range(n):
            k=i/n; x=N*r.uniform(.07,.93); edge=1-max(0,abs(x/N-.5)-.25)*1.7; y=F-N*h*edge*(1-k)*r.uniform(.6,1); q=N*L*r.uniform(.8,1.2); place(c.im,leaf(pick(kinds),q,q*w,pick(GR),.42+.55*k,r),x,y+q*.3,r.uniform(-60,60))
    if kind in('marigold','cosmos','dahlia'):
        bank(130,.80,.14,.30); P={'marigold':[(246,150,24),(252,176,40),(236,120,20)],'cosmos':[(226,92,150),(240,150,190),(250,232,240),(190,60,130)],'dahlia':[(200,36,48),(226,60,60),(238,110,60),(150,26,60)]}[kind]
        pts=sorted([(N*r.uniform(.10,.90),r.random()) for _ in range(34)],key=lambda q:-q[1])
        for x,v in pts:
            e=1-max(0,abs(x/N-.5)-.22)*1.5; y=F-N*(.12+.66*v)*e; R=N*r.uniform(.045,.068); c.line([(x+(N*.5-x)*.25,min(F,y+N*.30)),(x,y)],8,(92,138,58))
            pom(x,y,R,pick(P)) if kind!='cosmos' else bloom(x,y,R,pick(P),(244,196,60),8)
    if kind=='amaranth':
        for i in range(13):
            k=i/12; x=N*(.5+(i*5%13-6)*.062); h=N*r.uniform(.60,.92)*(1-abs(x/N-.5)*.5); c.line([(x,F),(x+r.uniform(-20,20),F-h*.8)],11,(150,70,70))
            for j in range(5): q=N*r.uniform(.15,.21); place(c.im,leaf('round',q,q*.34,pick([(120,140,62),(150,80,80),(96,140,64)]),.6+.4*k,r),x,F-h*(.15+.13*j),(-1)**j*r.uniform(40,80))
            for j in range(26): v=j/25; c.ell(x+r.uniform(-1,1)*N*.030*(1-v*.6),F-h*(.66+.34*v),N*.018,N*.026,pick([(196,34,76),(220,50,90),(168,24,66)]),r.uniform(-50,50))
    if kind=='sunflower':
        for i in range(9):
            x=N*(.5+(i*4%9-4)*.093); h=N*(.58+.34*((i*7)%9)/8); c.line([(x,F),(x+r.uniform(-26,26),F-h)],15,(96,140,56))
            for j in range(4): q=N*r.uniform(.18,.25); place(c.im,leaf('ear',q,q*.36,pick(GR),.55+.05*i,r),x,F-h*(.15+.17*j),(-1)**(i+j)*r.uniform(50,85))
            y=F-h; R=N*r.uniform(.075,.10)
            for ring in(0,1):
                for k in range(16): t=k*.3927+ring*.2; c.ell(x+math.cos(t)*R*.80,y+math.sin(t)*R*.76,R*.34,R*.15,(246,190,36) if ring else (226,150,24),-math.degrees(t))
            c.ell(x,y,R*.50,R*.47,(104,62,30)); c.ell(x,y,R*.30,R*.28,(74,42,24))
    if kind=='maize':
        for i in range(6):
            x=N*(.5+(i*5%6-2.5)*.125); h=N*r.uniform(.72,.93); c.line([(x,F),(x+r.uniform(-16,16),F-h)],22,(118,158,64))
            for j in range(8): q=N*r.uniform(.30,.42); place(c.im,leaf('blade',q,q*.20,pick([(104,158,58),(126,176,66),(86,142,58)]),.52+.07*i,r),x,F-h*(.10+.105*j),(-1)**j*r.uniform(38,86))
            for j in range(2): c.ell(x+(-1)**(i+j)*N*.03,F-h*(.42+.14*j),N*.022,N*.062,(206,206,96),(-1)**(i+j)*-16); c.ell(x+(-1)**(i+j)*N*.045,F-h*(.42+.14*j)-N*.06,N*.012,N*.022,(150,80,40))
            for j in range(7): a=math.radians(-48+16*j); c.line([(x,F-h),(x+math.sin(a)*N*.07,F-h-math.cos(a)*N*.075)],7,(214,186,104))
    if kind=='beans':
        for s in(-1,0,1): c.line([(N*(.5+s*.26),F),(N*(.5+s*.05),N*.04)],16,(150,112,66))
        for i in range(120): v=r.random(); s=r.choice((-1,0,1)); x=N*(.5+s*(.26-.21*v))+r.uniform(-36,36); q=N*r.uniform(.07,.11); place(c.im,leaf('round',q,q*.42,pick(GR),r.uniform(.6,1.05),r),x,F-v*N*.88,r.uniform(-100,100))
        for i in range(24): v=r.random(); s=r.choice((-1,0,1)); x=N*(.5+s*(.26-.21*v)); c.ell(x+r.uniform(-50,50),F-v*N*.82,N*.010,N*.045,(150,190,90)) if i%3 else c.ell(x+r.uniform(-50,50),F-v*N*.82,N*.018,N*.018,(226,70,60))
    if kind=='squash':
        for i in range(44): k=i/44; x=N*r.uniform(.10,.90); q=N*r.uniform(.15,.22); place(c.im,leaf('ear',q,q*.46,pick(GR),.5+.5*k,r),x,F-N*.34*(1-k)*r.uniform(.5,1),r.uniform(-75,75))
        for x,y,w,col in((.24,.90,.085,(226,130,44)),(.56,.93,.10,(214,110,36)),(.80,.90,.08,(206,160,66))): [c.ell(x*N+k*w*N*.55,y*N,w*N*.46,w*N*.62,col) for k in(-1,1,-.5,.5,0)]
        for i in range(7): bloom(N*r.uniform(.14,.86),F-N*r.uniform(.14,.36),N*.045,(248,186,40),(230,140,20),5)
    if kind=='herbs':
        for i in range(95): k=i/95; x=N*r.uniform(.06,.94); q=N*r.uniform(.09,.15); place(c.im,leaf(pick(('round','blade')),q,q*.34,pick([(126,172,96),(88,150,80),(150,182,80),(104,160,110)]),.5+.5*k,r),x,F-N*.30*(1-k)*r.uniform(.5,1),r.uniform(-65,65))
        for i in range(40): c.ell(N*r.uniform(.08,.92),F-N*r.uniform(.24,.44),N*.010,N*.026,pick([(150,110,200),(190,150,226),(250,250,240)]),r.uniform(-20,20))
    if kind=='lilies':
        for i in range(17):
            a=i*2.4; d=.40*math.sqrt(i/17); x,y=N*(.5+math.cos(a)*d),N*(.5+math.sin(a)*d); R=N*r.uniform(.075,.115); m,g=c.new(); t=r.uniform(0,360); g.pieslice([x-R,y-R,x+R,y+R],t,t+330,fill=255); c.shape(m,pick([(78,142,72),(98,160,74),(66,126,78)])); c.over(lambda q:[q.line([(x,y),(x+math.cos(math.radians(t+20+j*36))*R*.8,y+math.sin(math.radians(t+20+j*36))*R*.8)],fill=(160,200,110,120),width=5) for j in range(9)])
            if i%4==1: bloom(x+R*.2,y,R*.55,pick([(250,226,236),(240,150,190),(255,250,240)]),(246,200,70),9,1)
    if kind in('sedge','grass'):
        n=110 if kind=='sedge' else 190
        for i in range(n):
            k=i/n; x=N*(.5+r.uniform(-1,1)*(.20 if kind=='sedge' else .44)); a=(x/N-.5)*1.5+r.uniform(-.3,.3); L=N*(r.uniform(.5,.92) if kind=='sedge' else r.uniform(.18,.42)); tip=(x+math.sin(a)*L,F-math.cos(a)*L*.95); mid=(x+math.sin(a)*L*.35,F-L*.55); col=tuple(int(q*(.5+.55*k)) for q in pick([(112,150,66),(140,164,78),(92,134,62),(166,170,90)]))
            c.poly([(x-7,F),(x+7,F),(mid[0]+6,mid[1]),tip,(mid[0]-6,mid[1])],col)
    if kind=='nopal':
        def pad(x,y,a,R,d):
            X=x+math.sin(a)*R*.9; Y=y-math.cos(a)*R*.9; c.ell(X,Y,R*.62,R,tuple(int(v*(.72+.10*d)) for v in (96,156,92)),-math.degrees(a)); c.over(lambda q:[q.ellipse([X+u*R*.3-5,Y+v*R*.45-5,X+u*R*.3+5,Y+v*R*.45+5],fill=(232,226,170,220)) for u in(-1,0,1) for v in(-1,0,1)])
            tx,ty=x+math.sin(a)*R*1.8,y-math.cos(a)*R*1.8
            if d<3:
                for s in(-1,1): pad(tx,ty,a+s*r.uniform(.35,.75),R*r.uniform(.74,.88),d+1)
            else: c.ell(tx,ty,R*.17,R*.25,(214,50,80))
        pad(N*.5,F,0,N*.145,0); pad(N*.44,F,-.75,N*.125,1); pad(N*.57,F,.8,N*.125,1)
    if kind=='agave':
        for i in range(25): k=i/24; a=(i*9%25-12)*6.4*(.55+.45*(1-k)); q=N*(.74-.26*k); place(c.im,leaf('blade',q,q*.20,pick([(108,160,140),(92,146,128),(130,172,140)]),.5+.5*k,r),N*.5,F+N*.02,a)
    if kind=='willow':
        c.line([(N*.5,F),(N*.49,N*.5)],34,(112,92,66))
        for i in range(330):
            k=i/330; v=r.random()**.8; w=.27*math.sin(math.pi*v**.62)**.9; x=N*(.5+r.uniform(-1,1)*w+.02*math.sin(v*14)); y=N*(.13+.78*v); q=N*r.uniform(.10,.16); place(c.im,leaf('blade',q,q*.24,pick([(122,162,74),(96,144,70),(146,178,84),(84,130,70)]),(.44+.56*k)*(1.05-.3*v),r),x,y,r.uniform(-55,55)+(180 if r.random()<.35 else 0))
    if kind=='heron':
        W=(244,242,236); c.line([(N*.47,N*.66),(N*.46,F)],13,(206,150,70)); c.line([(N*.55,N*.66),(N*.57,F)],13,(206,150,70)); c.ell(N*.52,N*.56,N*.19,N*.10,W,-14); c.ell(N*.62,N*.60,N*.16,N*.055,(214,212,214),-22)
        c.line([(N*.36,N*.52),(N*.30,N*.40),(N*.37,N*.28),(N*.34,N*.17)],40,W); c.ell(N*.33,N*.155,N*.050,N*.036,W,8); c.poly([(N*.29,N*.145),(N*.29,N*.172),(N*.13,N*.178)],(238,176,60)); c.ell(N*.318,N*.148,N*.007,N*.007,(30,30,30)); c.line([(N*.36,N*.14),(N*.47,N*.17)],7,(210,210,214))
    return c.im.resize((S,S),Image.LANCZOS)
sheet=Image.new('RGBA',(4*S,4*S))
for i,k in enumerate(CELLS): p=6; t=Image.new('RGBA',(S,S)); t.paste(draw(k).resize((S-2*p,S-p)),(p,p)); sheet.paste(t,(i%4*S,(3-i//4)*S))
bleed(sheet).save('Assets/Aetherweave/Resources/Textures/Lodge3D/tex_garden_plants.png')
