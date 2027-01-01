"""Paints tex_court_carvings.png: carved stone, banners and temple things (4 x 4, drawn by code). Run from the repo root."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from paintkit import *
CELLS=['suns','serpents','glyphs','skulls','snakehead','mask','bannersun','bannerbird','fan','offering','burner','vines','ivy','planter','rubble','spoils']
ST=(206,186,152); DK=(150,126,98); RED=(176,52,40); TEAL=(44,128,122); GOLD=(236,178,66); CREAM=(244,224,178)
def draw(kind):
    c=Cv(); r=c.r=random.Random(ord(kind[0])*13+len(kind)); F=N*.985; pick=r.choice
    def rect(x0,y0,x1,y1,col,rad=0,line=3.2): m,d=c.new(); d.rounded_rectangle([x0*N,y0*N,x1*N,y1*N],radius=rad*N,fill=255); c.shape(m,col,line=line)
    def disc(x,y,R,col): c.ell(x*N,y*N,R*N,R*N,col)
    def pol(p,col): c.poly([(a*N,b*N) for a,b in p],col)
    def slab(y0=.34,col=ST): m,d=c.new(); d.rectangle([0,y0*N,N,N],fill=255); c.shape(m,col,np.zeros((N,N),'f4')-.10,.1)
    def rim(y0=.34): rect(-.02,y0,1.02,y0+.075,RED,line=1.2); rect(-.02,.925,1.02,1.0,RED,line=1.2)
    if kind=='suns':
        slab(); rim()
        for i in range(3):
            x=(i+.5)/3; y=.665
            for k in range(12): t=k*math.pi/6; pol([(x+math.cos(t-.17)*.085,y+math.sin(t-.17)*.085),(x+math.cos(t)*.150,y+math.sin(t)*.150),(x+math.cos(t+.17)*.085,y+math.sin(t+.17)*.085)],GOLD if k%2==0 else RED)
            disc(x,y,.098,CREAM); disc(x,y,.074,TEAL); disc(x,y,.050,GOLD); disc(x,y,.030,RED); disc(x,y,.014,CREAM)
            if i<2: rect(x+.160,.52,x+.174,.82,DK,.006)
    if kind=='serpents':
        slab(); rim(); pts=[(N*(i/60),N*(.67+.13*math.sin(i/60*math.pi*4))) for i in range(-2,63)]; c.line(pts,N*.090,(104,148,92)); c.line(pts,N*.030,(178,196,116))
        for i in range(0,60,3): x,y=pts[i+2]; c.ell(x,y-N*.052,N*.020,N*.034,pick([TEAL,(60,140,90),RED]),r.uniform(-20,20))
        for x in(.125,.625): disc(x,.84,.042,CREAM); disc(x,.84,.022,RED)
        for x in(.375,.875): disc(x,.50,.042,CREAM); disc(x,.50,.022,TEAL)
    if kind=='glyphs':
        rect(.04,.03,.96,.99,DK,.02); rect(.075,.065,.925,.955,ST,.012)
        for j in range(4):
            for i in range(4):
                x,y=.19+i*.207,.18+j*.215; rect(x-.085,y-.088,x+.085,y+.088,pick([(192,170,134),(214,194,158)]),.030); q=(i*3+j*5)%6; col=pick([RED,TEAL,(120,92,66),(196,136,50)])
                if q==0: disc(x,y,.050,col); disc(x,y,.026,CREAM)
                if q==1: [disc(x-.045+.045*k,y-.040,.016,col) for k in range(3)]; rect(x-.058,y+.002,x+.058,y+.022,col,.006); rect(x-.058,y+.036,x+.058,y+.056,col,.006)
                if q==2: c.line([((x-.05)*N,(y+.05)*N),((x-.05)*N,(y-.045)*N),((x+.05)*N,(y-.045)*N),((x+.05)*N,(y+.02)*N),((x-.005)*N,(y+.02)*N)],N*.020,col)
                if q==3: pol([(x-.055,y+.05),(x,y-.055),(x+.055,y+.05)],col); disc(x,y+.016,.014,CREAM)
                if q==4: c.ell(x*N,(y+.022)*N,N*.036,N*.030,col); [disc(x+u*.044,y-.014-.020*(1-abs(u)),.016,col) for u in(-1,-.36,.36,1)]
                if q==5: [c.ell((x+math.cos(t)*.034)*N,(y+math.sin(t)*.034)*N,N*.020,N*.020,col) for t in(.8,2.35,3.9,5.5)]; disc(x,y,.018,CREAM)
    if kind=='skulls':      # jaguar skulls: no human bones in this world
        slab(.34,DK); rim(); B=(222,204,168); H=(74,50,38)
        for i in range(5):
            x=(i+.5)/5; y=.60; [pol([(x+s*.030,y-.075),(x+s*.085,y-.085),(x+s*.070,y-.005)],B) for s in(-1,1)]; c.ell(x*N,y*N,N*.080,N*.095,B); rect(x-.046,y+.030,x+.046,y+.190,B,.03)
            for s in(-1,1): c.ell((x+s*.038)*N,(y-.004)*N,N*.024,N*.030,H,-s*24); pol([(x+s*.040,y+.165),(x+s*.016,y+.165),(x+s*.030,y+.265)],CREAM)
            pol([(x-.020,y+.085),(x+.020,y+.085),(x,y+.125)],H); [pol([(x-.014+k*.014,y+.175),(x-.002+k*.014,y+.175),(x-.008+k*.014,y+.205)],CREAM) for k in range(2)]
    if kind=='snakehead':
        rect(.20,.80,.98,.99,DK,.015); c.ell(N*.60,N*.56,N*.33,N*.27,(112,154,104),-6); pol([(.07,.50),(.18,.36),(.46,.33),(.52,.60),(.20,.62)],(122,164,110)); pol([(.13,.80),(.20,.68),(.52,.66),(.60,.80)],(100,140,96)); pol([(.16,.62),(.52,.60),(.54,.69),(.19,.70)],(150,40,40))
        for i in range(5): x=.18+i*.070; pol([(x,.615),(x+.050,.612),(x+.026,.690)],CREAM); pol([(x+.01,.710),(x+.055,.705),(x+.034,.645)],CREAM)
        disc(.37,.45,.060,CREAM); disc(.37,.45,.036,(190,60,30)); disc(.36,.445,.016,(30,20,18)); c.ell(N*.13,N*.47,N*.020,N*.014,(50,60,44)); c.line([(N*.30,N*.36),(N*.46,N*.34)],N*.030,GOLD)
        for i in range(11): a=math.radians(-40+i*17); x0,y0=.66,.50; L=.30+.04*(i%2); c.ell((x0+math.sin(a)*L*.62)*N,(y0-math.cos(a)*L*.62)*N,N*.040,N*L*.42,[TEAL,RED,(70,160,96),GOLD][i%4],-math.degrees(a))
        c.ell(N*.68,N*.56,N*.15,N*.13,(112,154,104)); [c.ell((.60+.06*(i%3))*N,(.53+.05*(i//3))*N,N*.022,N*.020,(150,184,118)) for i in range(6)]
    if kind=='mask':        # a jaguar's face, feathers over its brow
        rect(.10,.14,.90,.99,DK,.05)
        for s in(-1,1): disc(.5+s*.27,.37,.105,ST); disc(.5+s*.27,.37,.060,(196,104,84))
        for k in range(9): a=math.radians(-56+k*14); c.ell((.5+math.sin(a)*.24)*N,(.33-math.cos(a)*.17)*N,N*.036,N*.120,[RED,GOLD,TEAL][k%3],-math.degrees(a))
        c.ell(N*.5,N*.60,N*.335,N*.300,ST); rect(.30,.325,.70,.385,GOLD,.02); disc(.5,.355,.040,TEAL)
        for s in(-1,1):
            c.ell((.5+s*.155)*N,.520*N,N*.088,N*.062,CREAM,-s*14); disc(.5+s*.150,.522,.050,TEAL); c.ell((.5+s*.148)*N,.522*N,N*.014,N*.040,(40,30,26)); c.line([((.5+s*.06)*N,N*.455),((.5+s*.26)*N,N*.425)],N*.034,RED)
            for x,y in((.24,.60),(.29,.68),(.21,.69)): disc(.5+s*x,y,.030,(150,98,60)); disc(.5+s*x,y,.014,ST)
        for s in(-1,1): c.ell((.5+s*.085)*N,.735*N,N*.112,N*.085,(238,222,190))
        pol([(.43,.615),(.57,.615),(.53,.690),(.47,.690)],(120,60,50)); pol([(.33,.79),(.67,.79),(.62,.900),(.38,.900)],(120,34,30)); c.ell(N*.5,N*.872,N*.065,N*.026,(214,96,90))
        for s in(-1,1): pol([(.5+s*.155,.785),(.5+s*.085,.785),(.5+s*.118,.895)],CREAM); [pol([(.5+s*(.012+k*.032),.785),(.5+s*(.038+k*.032),.785),(.5+s*(.025+k*.032),.825)],CREAM) for k in range(2)]; [disc(.5+s*(.07+k*.035),.725+.016*(k%2),.008,DK) for k in range(3)]; [c.line([((.5+s*.17)*N,(.72+k*.022)*N),((.5+s*.33)*N,(.70+k*.042)*N)],N*.009,CREAM) for k in range(3)]
    if kind in('bannersun','bannerbird'):
        base=RED if kind=='bannersun' else TEAL; yy,xx=np.mgrid[0:N,0:N]; m,d=c.new(); d.polygon([(N*.20,N*.05),(N*.80,N*.05),(N*.80,N*.84),(N*.65,N*.78),(N*.5,N*.95),(N*.35,N*.78),(N*.20,N*.84)],fill=255); c.shape(m,base,.10*np.sin(xx/N*24+yy/N*3)+.02,2.5); rect(.15,.02,.85,.065,GOLD,.02)
        c.over(lambda d:[d.line([(N*x,N*.07),(N*x,N*.80)],fill=GOLD+(255,),width=12) for x in(.235,.765)]+[d.line([(N*.24,N*y),(N*.76,N*y)],fill=CREAM+(255,),width=10) for y in(.14,.66)])
        if kind=='bannersun':
            for k in range(12): t=k*math.pi/6; pol([(.5+math.cos(t-.2)*.09,.40+math.sin(t-.2)*.09),(.5+math.cos(t)*.19,.40+math.sin(t)*.19),(.5+math.cos(t+.2)*.09,.40+math.sin(t+.2)*.09)],GOLD)
            disc(.5,.40,.105,CREAM); disc(.5,.40,.075,(214,110,40)); disc(.5,.40,.030,CREAM)
        else:
            c.ell(N*.5,N*.42,N*.085,N*.135,GOLD,18); disc(.445,.285,.052,GOLD); pol([(.40,.27),(.345,.30),(.41,.315)],CREAM); disc(.435,.277,.011,(30,24,20))
            for k in range(5): c.ell((.60+k*.012)*N,(.40+k*.045)*N,N*.10,N*.020,[CREAM,RED,GOLD][k%3],-24+k*11)
        [c.ell(N*(.28+k*.11),N*.72,N*.028,N*.028,CREAM) for k in range(5)]
    if kind=='fan':
        c.line([(N*.5,F),(N*.5,N*.42)],N*.030,(150,104,58))
        for ring,(L,cols) in enumerate(((.46,(TEAL,(40,150,90))),(.33,(RED,(226,110,40))),(.21,(GOLD,CREAM)))):
            for k in range(17): a=math.radians(-96+k*12); x=.5+math.sin(a)*L*.56; y=.50-math.cos(a)*L*.56; c.ell(x*N,y*N,N*(.034-.004*ring),N*L*.46,cols[k%2],-math.degrees(a))
        disc(.5,.50,.085,GOLD); disc(.5,.50,.050,TEAL); rect(.455,.58,.545,.64,RED,.01)
    if kind=='offering':
        rect(.06,.84,.94,.99,DK,.02); rect(.10,.78,.90,.86,ST,.01)
        for x,col in((.24,(222,126,40)),(.76,(206,64,40))): c.ell(x*N,N*.70,N*.11,N*.085,(190,110,64)); [c.ell((x+r.uniform(-.08,.08))*N,(.62+r.uniform(-.04,.02))*N,N*.035,N*.034,col) for _ in range(9)]
        for i in range(40): c.ell((.5+r.uniform(-.34,.34))*N,(.77+r.uniform(-.05,.03))*N,N*.026,N*.022,pick([(246,160,36),(240,126,24),(250,196,70)]))
        pol([(.44,.78),(.56,.78),(.54,.70),(.46,.70)],(172,98,62)); pol([(.41,.58),(.59,.58),(.55,.70),(.45,.70)],(196,116,72)); c.ell(N*.5,N*.58,N*.095,N*.026,(66,38,26)); c.ell(N*.5,N*.49,N*.040,N*.100,(255,146,50)); c.ell(N*.5,N*.52,N*.022,N*.060,(255,224,130)); [disc(.45+k*.05,.64,.011,CREAM) for k in range(3)]
        for x in(.345,.655): pol([(x-.024,.79),(x+.024,.79),(x+.040,.73),(x-.040,.73)],(206,126,78)); c.ell(x*N,N*.73,N*.040,N*.012,(66,38,26)); c.ell(x*N,N*.690,N*.015,N*.040,(255,160,60))
    if kind=='burner':
        pol([(.30,.99),(.70,.99),(.60,.72),(.40,.72)],(172,98,62)); c.ell(N*.5,N*.58,N*.27,N*.20,(186,108,68)); rect(.20,.36,.80,.46,(204,126,80),.03); c.ell(N*.5,N*.37,N*.28,N*.040,(60,34,26))
        for s in(-1,1): disc(.5+s*.10,.55,.046,CREAM); disc(.5+s*.10,.55,.022,(40,26,22)); disc(.5+s*.27,.56,.055,GOLD); disc(.5+s*.27,.56,.022,TEAL)
        [pol([(.5+s*.19,.475),(.5+s*.36,.395),(.5+s*.285,.545)],(186,108,68)) or pol([(.5+s*.225,.475),(.5+s*.325,.425),(.5+s*.275,.520)],(110,52,40)) for s in(-1,1)]; c.ell(N*.5,N*.668,N*.105,N*.068,(226,164,118)); c.ell(N*.5,N*.625,N*.030,N*.018,(80,36,30)); c.line([(N*.43,N*.685),(N*.5,N*.700),(N*.57,N*.685)],N*.012,(110,40,34)); [pol([(.5+s*.045-.014,.692),(.5+s*.045+.014,.692),(.5+s*.045,.740)],CREAM) for s in(-1,1)]; [c.ell((.5+r.uniform(-.18,.18))*N,N*(.345+r.uniform(-.01,.012)),N*.030,N*.020,pick([(255,150,50),(240,100,34),(120,50,30)])) for _ in range(18)]
    if kind in('vines','ivy'):
        n=11 if kind=='vines' else 0
        for i in range(n):
            x=.07+i*.086; L=r.uniform(.40,.96); p=[(N*(x+.018*math.sin(t*9+i)),N*L*t) for t in [k/18 for k in range(19)]]; c.line(p,9,(92,104,58))
            for j in range(int(26*L)): t=j/(26*L); q=N*r.uniform(.055,.085); place(c.im,leaf('ear' if j%3 else 'round',q,q*.46,pick([(86,140,62),(112,164,70),(70,120,66),(134,170,76)]),r.uniform(.55,1.05),r),N*(x+.018*math.sin(t*9+i)),N*L*t,pick((-1,1))*r.uniform(70,130))
            if i%3==1: [c.ell(N*(x+r.uniform(-.03,.03)),N*L*r.uniform(.3,.95),N*.020,N*.020,pick([(226,90,140),(246,170,60)])) for _ in range(4)]
        if kind=='ivy':
            for i in range(330):
                k=i/330; x=r.uniform(.05,.95); top=.90*(1-abs(x-.35)*.95)*(.75+.25*math.sin(x*17)); y=1-top*r.random()**.8; q=N*r.uniform(.06,.10); place(c.im,leaf(pick(('ear','round')),q,q*.46,pick([(80,132,62),(104,154,66),(64,114,62),(130,166,74)]),.42+.60*k,r),x*N,min(y*N+q*.4,N),r.uniform(-120,120))
    if kind=='planter':
        for i in range(26): k=i/26; a=(i*9%26-12.5)*6.2; q=N*(.60-.24*k); place(c.im,leaf('blade',q,q*.17,pick([(96,156,82),(120,172,84),(78,134,78)]),.5+.5*k,r),N*.5,N*.66,a)
        for i in range(7): a=r.uniform(-.9,.9); c.ell(N*(.5+math.sin(a)*.34),N*(.62-math.cos(a)*.44),N*.036,N*.050,pick([(226,60,60),(246,150,40)]),-50*a)
        pol([(.24,.62),(.76,.62),(.70,.99),(.30,.99)],ST); rect(.20,.58,.80,.67,(216,198,164),.015); [pol([(.31+k*.10,.90),(.355+k*.10,.78),(.40+k*.10,.90)],RED if k%2==0 else TEAL) for k in range(4)]
    if kind=='rubble':
        for i in range(30):
            k=i/30; x=r.uniform(.08,.92); h=(1-abs(x-.5)*1.7)*.52; y=1-h*(1-k)*r.uniform(.5,1); q=r.uniform(.05,.12); t=r.uniform(0,6); pol([(x+math.cos(t+j*1.26+r.uniform(-.2,.2))*q,min(.99,y+math.sin(t+j*1.26)*q*.72)) for j in range(5)],pick([ST,DK,(184,160,126),(160,92,70)]))
        pol([(.34,.96),(.46,.46),(.58,.50),(.52,.98)],ST); rect(.60,.78,.86,.90,RED,.01)
    if kind=='spoils':
        for a,x in((-26,.34),(14,.52),(31,.66),(-8,.46)):
            q=math.radians(a); x1,y1=x+math.sin(q)*.80,.98-math.cos(q)*.80; c.line([(x*N,F),(x1*N,y1*N)],N*.020,(132,92,56)); pol([(x1-.03,y1+.01),(x1+math.sin(q)*.12,y1-math.cos(q)*.12),(x1+.03,y1+.01)],(70,66,76))
        for x,y,R,col in((.30,.78,.17,RED),(.68,.80,.16,TEAL)): disc(x,y,R,DK); disc(x,y,R*.86,col); disc(x,y,R*.50,GOLD); disc(x,y,R*.22,(60,40,34)); [c.ell((x-R*.6+k*R*.3)*N,(y+R*1.0)*N,N*.016,N*.060,[GOLD,CREAM][k%2]) for k in range(5)]
        pol([(.06,.99),(.22,.86),(.50,.91),(.74,.88),(.95,.99)],(150,40,36))
    return c.im.resize((S,S),Image.LANCZOS)
sheet=Image.new('RGBA',(4*S,4*S))
for i,k in enumerate(CELLS):
    im=draw(k); p=6; t=Image.new('RGBA',(S,S))
    if k in('suns','serpents','skulls'): t=im
    else: t.paste(im.resize((S-2*p,S-p)),(p,0 if k in('vines','bannersun','bannerbird') else p))
    sheet.paste(t,(i%4*S,(3-i//4)*S))
bleed(sheet).save('Assets/Aetherweave/Resources/Textures/Lodge3D/tex_court_carvings.png')
