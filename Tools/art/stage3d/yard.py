"""Paints tex_yard_things.png (school, shore and trees) and tex_high_things.png (high country, temple and cave), 4 x 4 each. Run from the repo root."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from paintkit import *
YARD=['numbers','history','codices','toys','satchels','music','hoop','bench','net','fishrack','catch','gear','shells','crown','tree','bush']
HIGH=['pine','snowpine','cliff','snowrock','tussock','packs','blankets','shrine','idols','arms','gold','candles','jaguar','eagle','roots','glowcaps']
ST=(206,186,152); DK=(150,126,98); RED=(184,54,40); TEAL=(44,132,128); GOLD=(240,182,66); CREAM=(246,228,186); WOOD=(150,102,60); BLUE=(58,104,168)
GR=[(92,150,62),(76,132,58),(112,164,66),(66,122,66)]
def draw(kind):
    c=Cv(); r=c.r=random.Random(ord(kind[0])*17+len(kind)*5); F=N*.985; pick=r.choice
    def rect(x0,y0,x1,y1,col,rad=0,line=3.2): m,d=c.new(); d.rounded_rectangle([x0*N,y0*N,x1*N,y1*N],radius=rad*N,fill=255); c.shape(m,col,line=line)
    def disc(x,y,R,col): c.ell(x*N,y*N,R*N,R*N,col)
    def el(x,y,a,b,col,t=0): c.ell(x*N,y*N,a*N,b*N,col,t)
    def pol(p,col): c.poly([(a*N,b*N) for a,b in p],col)
    def ln(p,w,col): c.line([(a*N,b*N) for a,b in p],N*w,col)
    def jag(pts,seed=0): return [(x+r.uniform(-.012,.012),y+r.uniform(-.012,.012)) for x,y in pts]
    def fish(x,y,L,a,col): t=math.radians(a); el(x,y,L*.5,L*.17,col,-a); pol([(x-math.cos(t)*L*.44,y-math.sin(t)*L*.44),(x-math.cos(t)*L*.72-math.sin(t)*L*.16,y-math.sin(t)*L*.72+math.cos(t)*L*.16),(x-math.cos(t)*L*.72+math.sin(t)*L*.16,y-math.sin(t)*L*.72-math.cos(t)*L*.16)],col); disc(x+math.cos(t)*L*.34,y+math.sin(t)*L*.34-.004,.007,(30,26,24))
    if kind=='numbers':
        rect(.01,.02,.99,.99,RED,.02); rect(.045,.055,.955,.955,CREAM,.012,1.5)
        for j in range(3):
            for i in range(4):
                n=j*4+i+1; x,y=.155+i*.23,.20+j*.285; rect(x-.095,y-.115,x+.095,y+.125,[(238,214,160),(226,200,150)][(i+j)%2],.02,1.5); col=[RED,TEAL,BLUE,(200,110,36)][(i+j)%4]
                for k in range(n//5): rect(x-.066,y+.060-k*.045,x+.066,y+.088-k*.045,col,.008,1.5)
                m=n%5; [disc(x+(k-(m-1)/2)*.034,y+.030-(n//5)*.045,.0145,col) for k in range(m)]
                el(x,y-.056,.022,.018,GOLD); [disc(x+u*.027,y-.078-.012*(1-abs(u)),.010,GOLD) for u in(-1,-.36,.36,1)]
    if kind=='history':
        rect(.01,.02,.99,.99,TEAL,.02); rect(.045,.055,.955,.955,(244,222,174),.012,1.5); pol([(.05,.95),(.05,.78),(.30,.72),(.62,.79),(.95,.73),(.95,.95)],(134,170,96)); pol([(.60,.76),(.60,.66),(.655,.66),(.655,.56),(.71,.56),(.71,.46),(.83,.46),(.83,.56),(.885,.56),(.885,.66),(.94,.66),(.94,.76)],(222,150,92)); rect(.745,.34,.795,.46,RED,.005); disc(.20,.24,.085,GOLD)
        for k in range(10): t=k*.628; ln([(.20+math.cos(t)*.10,.24+math.sin(t)*.10),(.20+math.cos(t)*.14,.24+math.sin(t)*.14)],.014,RED)
        for i in range(4): x=.13+i*.115; col=[RED,TEAL,BLUE,(206,120,40)][i]; pol([(x-.038,.80),(x+.038,.80),(x+.022,.60),(x-.022,.60)],col); f=[(150,96,62),(214,170,96),(160,150,146),(196,110,62)][i]; [el(x+u*.022,.515-(.022 if i==2 else 0),.012,.030+(.020 if i==2 else 0),f,-u*16) for u in(-1,1)]; disc(x,.565,.036,f); el(x+.026,.578,.020,.014,CREAM); disc(x+.040,.572,.007,DK); disc(x+.008,.556,.006,DK); ln([(x-.030,.77),(x-.064,.71),(x-.060,.66)],.014,f); ln([(x+.03,.68),(x+.075,.63)],.014,f)
        el(.45,.20,.10,.028,(250,246,236)); el(.53,.22,.08,.024,(250,246,236)); [ln([(.07+k*.09,.90),(.115+k*.09,.87),(.16+k*.09,.90)],.013,(70,130,150)) for k in range(9)]
    if kind=='codices':
        rect(.03,.06,.09,.99,WOOD); rect(.91,.06,.97,.99,WOOD)
        for y in(.34,.66,.95): rect(.02,y,.98,y+.045,(172,122,74),.005)
        for s,y in enumerate((.34,.66,.95)):
            x=.11
            while x<.84:
                q=pick((0,0,1,2)); w=r.uniform(.045,.075)
                if q==0:       # a bark-paper book folded like a fan, standing half open
                    w=.15; h=r.uniform(.13,.17); col=pick([RED,TEAL,BLUE,GOLD]); z=[(x+k*w/6,y-h+(.014 if k%2 else 0)) for k in range(7)]
                    for k in range(6): pol([(z[k][0],z[k][1]),(z[k+1][0],z[k+1][1]),(z[k+1][0],y-(.0 if k%2 else .012)),(z[k][0],y-(.012 if k%2 else 0))],[CREAM,(222,198,150)][k%2]); el(x+(k+.5)*w/6,y-h*.62,.007,.012,col); rect(x+(k+.28)*w/6,y-h*.36,x+(k+.72)*w/6,y-h*.28,[RED,TEAL,GOLD][k%3],.002,1)
                elif q==1: w=.17; [rect(x+r.uniform(-.006,.01),y-.030*(k+1),x+w,y-.030*k,pick([CREAM,RED,(214,160,84),TEAL]),.008,1.5) for k in range(pick((3,4,5)))]
                else: w=.15; [disc(x+.04+.068*(k%2),y-.034-.056*(k//2),.034,CREAM) or disc(x+.04+.068*(k%2),y-.034-.056*(k//2),.013,(170,120,70)) for k in range(4)]
                x+=w+.012
        el(.22,.02+.0,.06,.04,GOLD) if 0 else None
    if kind=='toys':
        el(.24,.74,.15,.085,(196,110,62)); el(.37,.63,.065,.060,(196,110,62)); pol([(.33,.60),(.31,.50),(.37,.57)],(170,88,50)); pol([(.40,.58),(.42,.49),(.45,.58)],(170,88,50)); disc(.395,.625,.010,(30,22,20)); [ln([(x,.78),(x,.90)],.030,(180,96,56)) for x in(.14,.33)]; [ln([(x+.055,.79),(x+.055,.94)],.028,(160,84,48)) for x in(.14,.33)]; [el(x+.012,.955,.030,.018,(150,76,44)) for x in(.14,.33,.195,.385)]; rect(.27,.655,.36,.685,TEAL,.004); ln([(.10,.72),(.04,.60)],.022,(180,96,56))
        disc(.60,.87,.105,(60,44,40)); c.over(lambda d:[d.arc([N*.50,N*.77,N*.70,N*.97],a,a+60,fill=(140,100,80,255),width=12) for a in(20,200)]); pol([(.74,.74),(.96,.74),(.85,.985)],RED); el(.85,.74,.11,.032,GOLD); ln([(.85,.72),(.85,.62)],.022,WOOD)
        rect(.52,.50,.66,.74,TEAL,.03); [el(.59+s*.030,.345,.018,.065,(236,214,180),-s*8) for s in(-1,1)]; [el(.59+s*.030,.350,.008,.045,(226,150,130),-s*8) for s in(-1,1)]; disc(.59,.445,.062,(236,214,180)); [disc(.59+s*.022,.438,.009,(30,22,20)) for s in(-1,1)]; el(.59,.462,.012,.008,(206,90,90)); [ln([(.59+s*.07,.54),(.59+s*.13,.63)],.026,(236,214,180)) for s in(-1,1)]
        [rect(.74+.06*(k%3)-.0,.60-.07*(k//3)-.07,.795+.06*(k%3),.60-.07*(k//3),[RED,GOLD,BLUE,TEAL,CREAM][k%5],.006) for k in range(0)]
    if kind=='satchels':
        rect(.01,.08,.99,.15,WOOD,.01)
        for i in range(4): x=.14+i*.24; col=[RED,TEAL,GOLD,BLUE][i]; disc(x,.115,.022,(90,60,40)); ln([(x-.012,.12),(x-.07,.40)],.014,CREAM); ln([(x+.012,.12),(x+.07,.40)],.014,CREAM); h=r.uniform(.24,.32); rect(x-.095,.38,x+.095,.38+h,col,.03); rect(x-.095,.47,x+.095,.505,CREAM,.0,1.5); [pol([(x-.08+k*.055,.56),(x-.053+k*.055,.52),(x-.026+k*.055,.56)],CREAM) for k in range(3)]; [ln([(x-.07+k*.047,.38+h),(x-.07+k*.047,.43+h)],.011,CREAM) for k in range(4)]
    if kind=='music':
        for x,w,h,col in((.22,.16,.64,(150,92,56)),(.52,.12,.46,(172,110,66))):
            rect(x-w*.92,.98-h,x+w*.92,.90,col,.01); [pol([(x+s*w*.92,.88),(x+s*w*.30,.88),(x+s*w*.44,.985),(x+s*w*.86,.985)],col) for s in(-1,1)]; rect(x-w*.94,1.13-h,x+w*.94,1.16-h,GOLD,.004); rect(x-w*.94,.80,x+w*.94,.83,GOLD,.004)
            for k in range(3): cx=x+(k-1)*w*.58; cy=.98-h*.44; disc(cx,cy,w*.22,RED if k%2 else TEAL); disc(cx,cy,w*.10,CREAM)
            el(x,.985-h,w*.96,.040,(236,214,170))
        for i,a in enumerate((-20,8,30)): t=math.radians(a); x=.78+i*.06; ln([(x,.97),(x+math.sin(t)*.34,.97-math.cos(t)*.34)],.024,WOOD); el(x+math.sin(t)*.42,.97-math.cos(t)*.42,.055,.075,[GOLD,RED,TEAL][i],-a); [disc(x+math.sin(t)*.42+u*.02,.97-math.cos(t)*.42,.007,CREAM) for u in(-1,0,1)]
        el(.68,.93,.16,.030,(226,196,140),-8); [disc(.60+k*.035,.935-k*.005,.008,(60,40,30)) for k in range(5)]
    if kind=='hoop':
        rect(.34,.50,.66,.99,DK,.01); rect(.28,.92,.72,.995,ST,.01); rect(.30,.44,.70,.52,RED,.01); disc(.5,.26,.235,ST); disc(.5,.26,.185,TEAL); [el(.5+math.cos(t)*.155,.26+math.sin(t)*.155,.028,.028,GOLD if k%2 else CREAM) for k,t in enumerate([j*.5236 for j in range(12)])]; disc(.5,.26,.115,ST); disc(.5,.26,.080,(52,40,38)); rect(.40,.60,.60,.84,ST,.015); el(.5,.755,.052,.042,RED); [disc(.5+u*.064,.705-.026*(1-abs(u)),.021,RED) for u in(-1,-.36,.36,1)]
    if kind=='bench':
        rect(.03,.60,.97,.68,(176,122,72),.01); [rect(x,.68,x+.07,.985,WOOD,.008) for x in(.10,.83)]; rect(.10,.80,.90,.84,WOOD,.005)
        for i,(x,w) in enumerate(((.20,.15),(.48,.13),(.78,.15))): pol([(x-w*.58,.60),(x-w*.50,.47),(x-w*.02,.495),(x-w*.02,.60)],CREAM); pol([(x+w*.58,.60),(x+w*.50,.47),(x-w*.02,.495),(x-w*.02,.60)],(226,202,154)); [el(x-w*.36+k*w*.24,.545,.010,.013,[RED,TEAL,GOLD,BLUE][(k+i)%4]) for k in range(4)]; [rect(x-w*.40+k*w*.24,.572,x-w*.26+k*w*.24,.582,DK,.002,1) for k in range(4)]
        [rect(.31+k*.0,.575-k*.022,.39,.60-k*.022,[CREAM,RED,GOLD][k],.004,1.5) for k in range(3)]; el(.635,.565,.035,.040,(190,104,62)); [ln([(.635,.54),(.62+.02*k,.44)],.010,[RED,TEAL,GOLD][k]) for k in range(3)]
    if kind=='net':
        ln([(.04,.985),(.07,.06)],.032,WOOD); ln([(.96,.985),(.93,.06)],.032,WOOD); ln([(.02,.11),(.98,.09)],.028,WOOD)
        def mesh(d):
            pass
        for i in range(17):
            x=.08+i*.0525; ln([(x,.10),(x+.03*math.sin(i),.45),(x+.045*math.sin(i*1.7),.80-.10*math.sin(i*.4))],.0075,(206,190,140))
        for j in range(13): y=.14+j*.052; ln([(.07+.012*math.sin(j)+k*.043,y+.030*math.sin(k*.45+j*.3)+.02*math.sin(math.pi*k/20)) for k in range(21)],.0075,(206,190,140))
        [disc(.10+k*.09,.815+.03*math.sin(k*1.2),.024,(214,104,48)) for k in range(10)]; [fish(.3+.2*k,.45+.1*(k%2),.13,20-50*k,(176,196,206)) for k in range(3)]
    if kind=='fishrack':
        [ln([(x,.985),(x+.03*s,.10)],.030,WOOD) for x,s in((.06,1),(.94,-1))]
        for y in(.16,.52):
            ln([(.03,y),(.97,y)],.024,(170,120,72)); 
            for i in range(9): x=.11+i*.098; col=[(178,196,206),(226,150,104),(196,206,196)][(i+int(y*10))%3]; ln([(x,y),(x,y+.05)],.008,CREAM); fish(x,y+.165,.24,-90+r.uniform(-6,6),col)
    if kind=='catch':
        for x,y,w in((.27,.66,.20),(.72,.70,.19)): basket(c,x*N,y*N,w*N,N*.27); [fish(x+r.uniform(-w*.7,w*.7),y-.02-r.uniform(0,.10),.19,r.uniform(-30,210),pick([(180,200,210),(150,176,190),(232,156,110)])) for _ in range(9)]
        el(.50,.94,.07,.045,(206,70,50)); [ln([(.50+s*.05,.93),(.50+s*.12,.88)],.016,(206,70,50)) for s in(-1,1)]; [disc(.50+s*.13,.86,.022,(206,70,50)) for s in(-1,1)]
    if kind=='gear':
        for i,(x,a,col) in enumerate(((.16,-6,WOOD),(.27,5,(176,126,76)),(.37,14,WOOD))): t=math.radians(a); ln([(x,.98),(x+math.sin(t)*.60,.98-math.cos(t)*.60)],.022,col); el(x+math.sin(t)*.76,.98-math.cos(t)*.76,.050,.17,[RED,TEAL,GOLD][i],-a)
        el(.72,.80,.24,.165,(190,140,80)); c.over(lambda d:[d.arc([N*(.48+k*.045),N*.63,N*(.62+k*.045),N*.97],0,360,fill=(112,72,36,255),width=8) for k in range(8)]); el(.94,.80,.045,.13,(70,44,28)); [c.line([(N*(.56+.075*k),N*.655),(N*(.52+.085*k),N*.955)],7,(112,72,36)) for k in range(5)]
        el(.60,.56,.12,.06,(216,196,140)); [el(.60,.56-.012*k,.11-.016*k,.050-.008*k,pick([(206,184,128),(190,166,110)])) for k in range(5)]
    if kind=='shells':
        for i in range(26):
            k=i/26; x=r.uniform(.10,.90); y=.97-.30*(1-abs(x-.5)*1.9)*(1-k); q=r.uniform(.045,.085); col=pick([(250,226,206),(244,186,160),(236,214,180),(250,240,228),(220,150,130)])
            if i%3: m,d=c.new(); d.pieslice([(x-q)*N,(y-q)*N,(x+q)*N,(y+q)*N],200,340,fill=255); d.polygon([((x-q*.9)*N,(y-q*.3)*N),((x+q*.9)*N,(y-q*.3)*N),(x*N,(y+q*.5)*N)],fill=255); c.shape(m,col); [ln([(x,y+q*.4),(x+u*q*.7,y-q*.75)],.006,tuple(int(v*.82) for v in col)) for u in(-1,-.5,0,.5,1)]
            else: [pol([(x+math.cos(j*1.2566-1.57)*q*1.2,y+math.sin(j*1.2566-1.57)*q),(x+math.cos(j*1.2566-.94)*q*.45,y+math.sin(j*1.2566-.94)*q*.4),(x,y),(x+math.cos(j*1.2566-2.2)*q*.45,y+math.sin(j*1.2566-2.2)*q*.4)],(236,120,64)) for j in range(5)]
    if kind in('crown','tree','bush'):
        if kind=='tree':
            c.poly([(N*.44,F),(N*.57,F),(N*.535,N*.66),(N*.60,N*.45),(N*.52,N*.47),(N*.49,N*.56),(N*.40,N*.44),(N*.36,N*.47),(N*.47,N*.68)],(128,92,62)); [c.line([(N*(.47+.02*k),F),(N*(.485+.008*k),N*.66)],6,(96,66,44)) for k in range(4)]
        cx,cy,a,b={'crown':(.5,.52,.44,.42),'tree':(.5,.34,.44,.31),'bush':(.5,.72,.45,.30)}[kind]
        lobes=[(cx+math.cos(t)*a*.52,cy+math.sin(t)*b*.50,a*.50,b*.52) for t in[j*.9 for j in range(7)]]+[(cx,cy,a*.6,b*.6)]
        L=[]
        for i in range(620): lx,ly,la,lb=pick(lobes); t=r.uniform(0,6.283); q=math.sqrt(r.random()); x=lx+math.cos(t)*la*q; y=ly+math.sin(t)*lb*q; L.append((x,y,((ly-y)/lb*.5+(lx-x)/la*.25)+.55*(cy-y)/b))
        L.sort(key=lambda p:p[2]*.55+r.uniform(-.5,.5))
        for i,(x,y,l) in enumerate(L): k=i/len(L); q=N*r.uniform(.055,.085); place(c.im,leaf('round',q,q*.50,pick([(104,160,62),(86,142,60),(128,176,68),(74,130,66),(146,182,70)]),max(.26,min(1.14,.44+.42*k+.34*l)),r),x*N,min(F,y*N+q*.4),r.uniform(-115,115))
        if kind=='bush': [disc(r.uniform(.14,.86),r.uniform(.48,.88),.018,pick([(246,120,130),(250,200,90),(250,240,230)])) for _ in range(26)]
    if kind in('pine','snowpine'):
        snow=kind=='snowpine'; ln([(.5,.985),(.5,.10)],.045,(96,68,50))
        for j in range(15):
            k=j/14; y=.90-.80*(1-(1-k)**1.0); y=.90-.82*k; w=.40*(1-k*.93)
            for i in range(int(30-18*k)):
                u=r.uniform(-1,1); L=w*(.55+.45*abs(u)); x1=.5+u*w; y1=y+.055+.065*abs(u)*(1-k*.5)+r.uniform(-.01,.01); col=pick([(52,104,76),(40,88,70),(70,122,80),(34,76,64)]); g=.66+.42*(.5-.5*u)*.9; col=tuple(int(v*g) for v in col); m,d=c.new() if 0 else (None,None); dr=ImageDraw.Draw(c.im); x0=.5+u*w*.25; y0=y-.02
                dr.polygon([(x0*N-9,y0*N),(x0*N+9,y0*N),(x1*N+10,y1*N-6),(x1*N,y1*N+14),(x1*N-10,y1*N-6)],fill=col+(255,))
                for z in range(4): q=.35+.2*z; px,py=x0+(x1-x0)*q,y0+(y1-y0)*q; dr.line([(px*N,py*N),((px+.014*u)*N,(py+.030)*N)],fill=tuple(int(v*1.22) for v in col)+(255,),width=6)
                if snow and r.random()<.80: dr.polygon([(x0*N,y0*N-3),((x0*.35+x1*.65)*N,(y0*.35+y1*.65)*N-15),(x1*N,y1*N-5),(x1*N-4*u,y1*N+5),((x0+x1)/2*N,(y0+y1)/2*N+3)],fill=(int(226+18*(.5-.5*u)),int(234+14*(.5-.5*u)),250,255))
    if kind in('cliff','snowrock'):
        base=(150,140,136) if kind=='cliff' else (128,132,148)
        for i in range(52 if kind=='cliff' else 40):
            k=i/52; x=r.uniform(.06,.94); top=.94*(1-abs(x-.5)**2*1.9) if kind=='cliff' else .72*(1-abs(x-.52)*1.5); y=1-top*(1-k)*r.uniform(.72,1); w=r.uniform(.08,.17); h=r.uniform(.10,.22); g=r.uniform(.84,1.12); col=tuple(int(v*g) for v in base); col=(col[0]+pick((0,8,14)),col[1]+3,col[2])
            p=[(x-w*.8,y+h*.1),(x-w*.45,y-h*.5),(x+w*.25,y-h*.6),(x+w*.85,y-h*.1),(x+w*.65,y+h*.8),(x-w*.6,y+h*.85)]; pol([(a,min(.99,b)) for a,b in jag(p)],col)
            if kind=='snowrock' and k<.75 or kind=='cliff' and i%5==0: pol([(x-w*.62,min(.99,y-h*.12)),(x-w*.42,y-h*.56),(x+w*.25,y-h*.66),(x+w*.72,min(.99,y-h*.16)),(x+w*.1,min(.99,y-h*.28))],(238,244,252) if kind=='snowrock' else (112,140,74))
        if kind=='cliff': [place(c.im,leaf('blade',N*.10,N*.022,pick(GR),r.uniform(.6,1),r),N*r.uniform(.1,.9),N*(1-.9*r.random()*(1-abs(r.uniform(.1,.9)-.5))),r.uniform(-60,60)) for _ in range(46)]
    if kind=='tussock':
        for i in range(170): k=i/170; x=N*(.5+r.uniform(-1,1)*.42); a=(x/N-.5)*1.7+r.uniform(-.35,.35); L=N*r.uniform(.22,.50)*(1-abs(x/N-.5)*.8); col=tuple(int(q*(.5+.6*k)) for q in pick([(172,164,92),(146,154,84),(196,180,106),(120,140,78)])); c.poly([(x-7,F),(x+7,F),(x+math.sin(a)*L,F-math.cos(a)*L)],col)
        for i in range(26): x,y=r.uniform(.12,.88),r.uniform(.58,.90); col=pick([(150,120,220),(250,214,90),(246,246,240),(226,100,130)]); [disc(x+math.cos(t)*.018,y+math.sin(t)*.016,.014,col) for t in(0,1.26,2.5,3.8,5)]; disc(x,y,.010,(246,200,70))
    if kind=='packs':
        ln([(.14,.98),(.20,.22)],.030,WOOD); ln([(.60,.98),(.54,.22)],.030,WOOD); [rect(.13,y,.62,y+.15,col,.05) for y,col in((.80,(190,150,96)),(.64,RED),(.48,(214,180,120)),(.33,TEAL))]; [ln([(x,.33),(x,.95)],.012,(90,60,40)) for x in(.27,.48)]; [pol([(.17+k*.09,.72),(.215+k*.09,.67),(.26+k*.09,.72)],CREAM) for k in range(5)]
        el(.80,.84,.16,.145,(206,172,118)); rect(.74,.66,.86,.72,(120,80,50),.01); el(.80,.66,.07,.030,(226,196,140)); el(.70,.955,.06,.035,(190,100,60)); ln([(.94,.985),(.90,.24)],.020,(160,112,66)); disc(.90,.22,.030,GOLD)
    if kind=='blankets':
        ln([(.01,.07),(.99,.05)],.030,WOOD)
        for i in range(4):
            x=.03+i*.242; w=.215; h=r.uniform(.66,.90); A,B=[(RED,CREAM),(TEAL,GOLD),((236,206,150),RED),(BLUE,CREAM)][i]; yy,xx=np.mgrid[0:N,0:N]; m,d=c.new(); d.polygon([(N*x,N*.06),(N*(x+w),N*.055),(N*(x+w-.006),N*h),(N*(x+.006),N*h)],fill=255); c.shape(m,A,.08*np.sin(xx/N*40)+.02,2.2)
            def pat(d):
                for j in range(7):
                    y=.12+j*(h-.14)/7
                    if j%2: d.rectangle([N*(x+.006),N*y,N*(x+w-.006),N*(y+.018)],fill=B+(255,))
                    else: [d.polygon([(N*(x+.01+k*.04),N*(y+.035)),(N*(x+.03+k*.04),N*y),(N*(x+.05+k*.04),N*(y+.035)),(N*(x+.03+k*.04),N*(y+.07))],fill=B+(255,)) for k in range(5)]
            c.over(pat); [ln([(x+.01+k*.021,h),(x+.01+k*.021,h+.045)],.008,CREAM) for k in range(10)]
    if kind=='shrine':
        rect(.12,.80,.88,.99,DK,.01); rect(.18,.66,.82,.81,ST,.01); rect(.26,.24,.74,.67,DK,.01); rect(.32,.32,.68,.66,(70,50,44),.01); pol([(.18,.26),(.82,.26),(.66,.10),(.34,.10)],RED); [pol([(.5+s*.045,.44),(.5+s*.115,.375),(.5+s*.110,.49)],(104,154,128)) for s in(-1,1)]; el(.5,.53,.115,.115,(104,154,128)); [disc(.5+s*.046,.505,.036,(196,224,196)) or disc(.5+s*.046,.505,.020,GOLD) or disc(.5+s*.046,.505,.009,(30,30,26)) for s in(-1,1)]; pol([(.478,.535),(.522,.535),(.5,.580)],GOLD); [el(.46+k*.04,.605,.016,.012,(150,190,160)) for k in range(3)]; [el(.5+(k-2)*.045,.37,.018,.05,[RED,GOLD,TEAL][k%3],-(k-2)*14) for k in range(5)]
        for i in range(34): el(r.uniform(.14,.86),r.uniform(.74,.82),.022,.018,pick([(246,160,36),(240,120,30),(250,210,90),(226,80,110)])); 
        for x in(.22,.78): pol([(x-.026,.765),(x+.026,.765),(x+.044,.700),(x-.044,.700)],(196,110,66)); el(x,.700,.044,.013,(74,42,28)); el(x,.655,.016,.046,(255,150,50)); el(x,.668,.009,.028,(255,226,130)); [disc(.30+k*.1,.975,.03,(170,164,160)) for k in range(5)]
    if kind=='idols':       # four small guardians: frog, jaguar, rabbit, owl
        rect(.0,.90,1,.99,DK,.005); E=(40,28,24)
        for i,(x,h,col) in enumerate(((.13,.44,(110,166,128)),(.37,.56,(206,178,130)),(.62,.50,(196,120,80)),(.87,.54,(124,136,160)))):
            w=.098; hy=.90-h*.70; lo=tuple(int(v*.86) for v in col); hi=tuple(min(255,int(v*1.22)) for v in col)
            rect(x-w*.95,.90-h*.46,x+w*.95,.905,col,.045); el(x,.90-h*.18,w*.58,h*.17,hi); [el(x+s*w*.62,.888,w*.40,.026,lo) for s in(-1,1)]; [ln([(x+s*w*.86,.90-h*.38),(x+s*w*.40,.90-h*.16)],.028,lo) for s in(-1,1)]
            if i==0: [disc(x+s*w*.56,hy-h*.17,.040,col) or disc(x+s*w*.56,hy-h*.18,.026,CREAM) or disc(x+s*w*.56,hy-h*.18,.012,E) for s in(-1,1)]; el(x,hy,w*1.06,h*.19,col); ln([(x-w*.72,hy+h*.04),(x,hy+h*.10),(x+w*.72,hy+h*.04)],.012,(60,96,72))
            if i==1: [disc(x+s*w*.74,hy-h*.19,.036,col) or disc(x+s*w*.74,hy-h*.19,.018,(190,104,84)) for s in(-1,1)]; el(x,hy,w*1.02,h*.22,col); el(x,hy+h*.10,w*.50,h*.095,CREAM); el(x,hy+h*.05,.018,.012,(110,50,44)); [pol([(x+s*.030-.010,hy+h*.15),(x+s*.030+.010,hy+h*.15),(x+s*.030,hy+h*.23)],CREAM) for s in(-1,1)]; [disc(x+u*w*.7,hy+v*h,.012,(130,86,56)) for u,v in((-1,.02),(1,.02),(-.8,.09),(.8,.09),(0,-.16))]
            if i==2: [el(x+s*w*.42,hy-h*.34,.022,h*.22,col,-s*9) or el(x+s*w*.42,hy-h*.33,.010,h*.15,(238,176,150),-s*9) for s in(-1,1)]; el(x,hy,w*.92,h*.21,col); el(x,hy+h*.09,w*.42,h*.075,CREAM); el(x,hy+h*.05,.013,.009,(190,80,80)); rect(x-.014,hy+h*.14,x+.014,hy+h*.20,CREAM,.003)
            if i==3: [pol([(x+s*w*.30,hy-h*.16),(x+s*w*1.0,hy-h*.32),(x+s*w*.92,hy-h*.02)],col) for s in(-1,1)]; el(x,hy,w*1.0,h*.22,col); [disc(x+s*w*.42,hy-h*.03,.040,hi) for s in(-1,1)]; pol([(x-.018,hy+h*.03),(x+.018,hy+h*.03),(x,hy+h*.13)],GOLD)
            if i: [disc(x+s*w*.42,hy-h*.04,.023,CREAM) or disc(x+s*w*.42,hy-h*.04,.011,E) for s in(-1,1)]
            rect(x-w*.80,.90-h*.49,x+w*.80,.90-h*.43,GOLD,.01); disc(x,.90-h*.43,.016,[RED,TEAL,TEAL,RED][i])
    if kind=='arms':
        [ln([(x,.985),(x,.12)],.030,WOOD) for x in(.05,.95)]; [ln([(.02,y),(.98,y)],.026,WOOD) for y in(.34,.80)]
        for i in range(6): x=.15+i*.14; ln([(x,.98),(x+.01,.14)],.016,(176,126,76)); pol([(x-.028,.15),(x+.01,.02),(x+.048,.15)],(74,72,84)); [el(x+.01+s*.02,.19,.010,.035,[RED,TEAL][i%2],s*20) for s in(-1,1)]
        for x,col in((.28,RED),(.70,TEAL)): disc(x,.58,.175,DK); disc(x,.58,.155,col); disc(x,.58,.10,CREAM); disc(x,.58,.065,GOLD); disc(x,.58,.025,col); [el(x-.12+k*.06,.79,.014,.055,[GOLD,CREAM][k%2]) for k in range(5)]
        rect(.46,.42,.53,.88,(150,104,62),.02); [pol([(.455,.44+k*.07),(.425,.465+k*.07),(.455,.49+k*.07)],(50,50,60)) for k in range(5)]; [pol([(.535,.44+k*.07),(.565,.465+k*.07),(.535,.49+k*.07)],(50,50,60)) for k in range(5)]
    if kind=='gold':
        for i in range(150):
            k=i/150; x=r.uniform(.05,.95); y=.97-.42*(1-abs(x-.5)*1.8)*(1-k); q=i%5
            if q<3: q=r.uniform(.016,.026); disc(x,y,q,pick([(250,196,70),(236,168,46),(60,164,122),(90,190,150)])); disc(x,y,q*.30,(70,44,26))
            elif q==3: pol([(x-.030,y-.012),(x+.026,y-.020),(x+.034,y+.010),(x-.020,y+.020)],pick([(250,200,80),(226,156,44)]))
            else: el(x,y,.034,.013,pick([(60,164,122),(244,232,206)]),r.uniform(-40,40))
        el(.30,.56,.12,.105,(236,176,60)); el(.30,.47,.13,.032,(255,216,120)); el(.30,.47,.105,.020,(120,76,30)); rect(.27,.64,.33,.76,GOLD,.01); [el(.70+math.sin(a_)*.15,.635-math.cos(a_)*.15,.026,.105,[(60,160,110),RED,(44,140,132)][k%3],-math.degrees(a_)) for k,a_ in enumerate([math.radians(-66+j*16.5) for j in range(9)])]; rect(.57,.595,.83,.675,GOLD,.02); [disc(.61+k*.045,.635,.014,[(60,170,130),CREAM][k%2]) for k in range(5)]; 
        for i in range(16): disc(r.uniform(.12,.88),r.uniform(.74,.93),.020,pick([(60,170,130),(206,50,60),(70,120,210)]))
    if kind=='candles':
        for i in range(6):
            k=i/6; x=.12+.76*((i*5)%6)/5+(.03 if i%2 else -.02); b=.90+.07*k; w=.092+.030*k; col=pick([(190,104,62),(206,124,76),(166,88,54),(222,196,150)])
            pol([(x-w*.5,b),(x+w*.5,b),(x+w*.9,b-w*1.2),(x-w*.9,b-w*1.2)],col); el(x,b-w*1.2,w*.92,w*.28,(74,42,28)); el(x,b-w*2.45,w*.42,w*1.35,(255,146,46)); el(x,b-w*2.05,w*.25,w*.85,(255,228,136))
        for i in range(40): el(r.uniform(.03,.97),.975,.022,.014,pick([(246,160,36),(226,96,40),(250,210,90)]))
    if kind=='jaguar':
        rect(.08,.86,.92,.99,DK,.01); rect(.12,.80,.88,.87,RED,.005); c1=(178,150,106); el(.52,.60,.27,.21,c1); el(.72,.62,.17,.20,c1); rect(.24,.58,.34,.82,c1,.03); rect(.38,.60,.48,.82,c1,.03); rect(.70,.62,.82,.82,c1,.03); el(.30,.34,.19,.165,c1); el(.20,.40,.105,.080,(200,174,130)); [disc(.16+.27*k,.20,.050,c1) or disc(.16+.27*k,.205,.025,(120,80,64)) for k in range(2)]; disc(.33,.31,.034,(70,190,150)); disc(.33,.31,.014,(20,30,26)); disc(.20,.29,.030,(70,190,150)); disc(.20,.29,.013,(20,30,26)); el(.155,.365,.030,.020,(70,46,40)); rect(.11,.435,.27,.465,(110,36,32),.01); [pol([(.125+k*.05,.455),(.155+k*.05,.455),(.14+k*.05,.510)],CREAM) for k in range(3)]; ln([(.86,.62),(.95,.50),(.91,.36)],.046,c1)
        for i in range(24): x,y=pick([(r.uniform(.40,.82),r.uniform(.46,.70)),(r.uniform(.28,.44),r.uniform(.24,.40))]); disc(x,y,.021,(120,84,56)); disc(x,y,.010,c1)
        rect(.20,.475,.44,.52,GOLD,.01); disc(.32,.52,.026,TEAL)
    if kind=='eagle':
        rect(.14,.86,.86,.99,DK,.01); rect(.18,.80,.82,.87,TEAL,.005); el(.5,.58,.17,.25,ST)
        for s in(-1,1):
            for k in range(7): a=math.radians(s*(38+k*19)); el(.5+s*.10+math.sin(a)*.20,.46-math.cos(a)*.20,.040,.185,[RED,GOLD,TEAL,ST][k%4],-math.degrees(a))
            ln([(.5+s*.06,.78),(.5+s*.07,.83)],.040,GOLD)
        el(.5,.60,.12,.18,(226,206,170)); [el(.5+.05*(k%3-1),.52+.06*(k//3),.030,.026,pick([ST,DK])) for k in range(9)]; disc(.5,.28,.115,ST); pol([(.44,.27),(.56,.27),(.50,.42)],GOLD); [disc(.5+s*.055,.25,.026,CREAM) or disc(.5+s*.055,.25,.012,(40,28,24)) for s in(-1,1)]; [el(.5+(k-3)*.045,.145,.020,.065,[RED,GOLD,TEAL][k%3],-(k-3)*13) for k in range(7)]
    if kind=='roots':
        for i in range(26):
            x=.03+i*.0375; L=r.uniform(.35,.98); w=r.uniform(.010,.030); p=[(x+.035*math.sin(t*6+i)*t,L*t) for t in[k/16 for k in range(17)]]; col=pick([(112,84,62),(90,68,54),(132,102,74)])
            for k in range(16): c_=tuple(int(v*(1.08-.35*k/16)) for v in col); ln(p[k:k+2],w*(1.1-.85*k/16),c_)
            if i%3==0: [place(c.im,leaf('round',N*.06,N*.026,pick(GR),r.uniform(.5,.9),r),N*(x+.02),N*L*r.uniform(.2,.9),r.uniform(60,160)) for _ in range(5)]
    if kind=='glowcaps':
        for i in range(17):
            k=i/17; x=.08+.84*((i*5)%17)/16; h=r.uniform(.22,.66)*(1-.45*k)*(1-abs(x-.5)*.5); w=h*.26+.03; y=.985-h; ln([(x+.02,.985),(x,y)],w*.30,(206,240,226)); m,d=c.new(); d.pieslice([(x-w)*N,(y-w*.95)*N,(x+w)*N,(y+w*.95)*N],180,360,fill=255); d.ellipse([(x-w)*N,(y-w*.20)*N,(x+w)*N,(y+w*.20)*N],fill=255); col=pick([(70,226,196),(90,200,240),(180,130,246)]); c.shape(m,col); el(x,y+.006,w*.9,w*.14,(226,255,240)); [disc(x+r.uniform(-.6,.6)*w,y-w*r.uniform(.2,.65),w*.085,(240,255,250)) for _ in range(5)]
    return c.im.resize((S,S),Image.LANCZOS)
if __name__=='__main__':
    for cells,out in((YARD,'tex_yard_things.png'),(HIGH,'tex_high_things.png')):
        sheet=Image.new('RGBA',(4*S,4*S))
        for i,k in enumerate(cells): p=6; t=Image.new('RGBA',(S,S)); t.paste(draw(k).resize((S-2*p,S-p)),(p,0 if k in('roots',) else p)); sheet.paste(t,(i%4*S,(3-i//4)*S))
        bleed(sheet).save('Assets/Aetherweave/Resources/Textures/Lodge3D/'+out)
