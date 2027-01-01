"""Tonatitlan in Chapter XI, on the same streets as city.py, in three looks (the LOOK environment variable):
1 under siege (11-1..11-19), 2 the city breaks (11-20..11-24), 3 burning (11-25..11-30). Run through siege_pic.py / siege_export.py.
Every builder of city.py that is replaced here still runs, silently, so its random draws and with them every house stay the same."""
import math,random,os,json,city
LOOK=int(os.environ.get('LOOK','3'));MUTE=0;GROUP=0;BLOCKED=[]   # BLOCKED: fallen stone in a street (x, y, r), for the routes
from city import box,fr,cyl,blob,band,cone,ell
Q=random.Random(5);FIRES=[];SMOKE=[]   # x,y,z,size
U=Q.uniform
CHAR=(.30,.25,.23);SOOT=None
_add=city.add
HEAL=True
class muted:
    def __enter__(s):
        global MUTE;MUTE+=1
    def __exit__(s,*a):
        global MUTE;MUTE-=1
def hush(f,*a,**k):
    with muted():return f(*a,**k)
class group:   # faces that only stand before (1) or after (2) the aqueduct is broken
    def __init__(s,g):s.g=g
    def __enter__(s):
        global GROUP;s.o=GROUP;GROUP=s.g
    def __exit__(s,*a):
        global GROUP;GROUP=s.o
def add(mat,vs,fs,col=(1,1,1),uvs=None,shade=None):
    if MUTE:return
    own=city.ANCHOR
    if GROUP:city.ANCHOR=(*(own or (vs[0][0],vs[0][1]))[:2],GROUP)
    try:add_(mat,vs,fs,col,uvs,shade)
    finally:city.ANCHOR=own
def add_(mat,vs,fs,col,uvs,shade):
    if mat in('teal','blue') and col[2]>1.45 and max(v[2] for v in vs)-min(v[2] for v in vs)<.4:   # pools: dry
        sq=abs(vs[0][0])<9 and abs(vs[0][1])<9
        if LOOK==1 and sq and not GROUP:
            with group(1):add(mat,vs,fs,tuple(c*.8 for c in col),uvs,shade)
            with group(2):add('dark',vs,fs,(1.7,1.25,1.0),uvs,shade)
            return
        if LOOK>1:mat,col='dark',(1.7,1.25,1.0)
    if LOOK==1:
        if mat=='leaf':col=(col[0]*1.45,col[1]*.84,col[2]*.68)
        if SOOT:col=tuple(c*k for c,k in zip(col,SOOT))
        return _add(mat,vs,fs,col,uvs,shade)
    if mat=='leaf':   # nothing has been watered in months: the temple hill's trees are yellow, the lower city's are brown
        k=2.7 if abs(vs[0][0])<66 and abs(vs[0][1])<126 else 1.35;col=(col[0]*k,col[1]*.30*k,col[2]*.62)
    elif mat=='white':col=tuple(c*k for c,k in zip(col,(.80,.74,.68)))
    if SOOT:
        s=SOOT;col=tuple(c*k for c,k in zip(col,s))
    _add(mat,vs,fs,col,uvs,shade)
city.add=add
class soot:
    def __init__(s,*c):s.c=c if len(c)==3 else c*3
    def __enter__(s):
        global SOOT;s.o=SOOT;SOOT=s.c if not s.o else tuple(a*b for a,b in zip(s.c,s.o))
    def __exit__(s,*a):
        global SOOT;SOOT=s.o
def at(x,y,f,*a,**k):   # folds with its own foot at the paper's edge
    own=city.ANCHOR is None
    if own:city.ANCHOR=(x,y)
    try:return f(*a,**k)
    finally:
        if own:city.ANCHOR=None
STONES=[]   # the chapter's missions: nothing may burn in front of one
def clear(x,y,d=5.5):return all(math.dist((x,y),k)>d for k in city.KEEP)
def fire(x,y,z,s):
    if MUTE or any(abs(a-x)<s*.5+2.6 and -3<b-y<s*1.2+3 for a,b in STONES):return
    FIRES.append((round(x,1),round(y,1),round(z,1),round(s,1)))
def smoke(x,y,z,s):SMOKE.append((round(x,1),round(y,1),round(z,1),round(s,1)))
def chunk(x,y,z,s,mat='stone',col=(1,1,1)):   # a fallen block, any way up
    a,b=U(0,3.1),U(-.5,.5);w,d,h=s*U(.6,1.2),s*U(.5,1),s*U(.4,.8);c,q=math.cos(a),math.sin(a);v=[]
    for k in(0,1):
        for i,j in((-1,-1),(1,-1),(1,1),(-1,1)):
            X,Y,Z=i*w/2,j*d/2,k*h;X,Z=X*math.cos(b)-Z*math.sin(b),X*math.sin(b)+Z*math.cos(b);v.append((x+X*c-Y*q,y+X*q+Y*c,z+Z+.1))
    add(mat,v,[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7)],col,shade=.75)
def beam(p,q,r=.22,mat='wood',col=(.35,.28,.25)):
    d=[b-a for a,b in zip(p,q)];l=math.sqrt(sum(k*k for k in d)) or 1;h=math.hypot(d[0],d[1]) or .01;n=(-d[1]/h*r,d[0]/h*r,0);u=(-d[0]/l*d[2]/h*r,-d[1]/l*d[2]/h*r,h/l*r);v=[]
    for e in(p,q):
        for a,b in((-1,-1),(1,-1),(1,1),(-1,1)):v.append(tuple(e[k]+n[k]*a+u[k]*b for k in range(3)))
    add(mat,v,[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7),(3,2,1,0)],col)
def heap(x,y,r,h,mat='plaster',n=None,col=(.50,.42,.36)):   # a mound of what came down
    m=9;v=[(x,y,h)]
    for k,t in((.55,.6),(1,0)):
        for i in range(m):a=i*6.2832/m;e=r*k*U(.75,1.2);v.append((x+math.cos(a)*e,y+math.sin(a)*e,h*t*U(.7,1.15)))
    add(mat,v,[(0,1+i,1+(i+1)%m) for i in range(m)]+[(1+i,1+m+i,1+m+(i+1)%m,1+(i+1)%m) for i in range(m)],tuple(c*.72 for c in col))
    for i in range(n or int(r*2.2)):
        a=U(0,6.28);e=r*U(.1,1.15);chunk(x+math.cos(a)*e,y+math.sin(a)*e,max(0,h*(1-e/r)*.8),U(.9,1.9),Q.choice([mat,mat,'stone','roof']),tuple(c*U(.7,1.15) for c in col))
import re as _re
_t=open('/home/claude/aetherweave-legends-awaken/Assets/Aetherweave/Scripts/Runtime/Screens/CampaignCityMap.cs',encoding='utf-8').read()
SPOTS=[(k,float(x),float(y)) for k,x,y in _re.findall(r'\{ "(\d+-\d+)",\s*new Vector2\((-?[\d.]+)f, (-?[\d.]+)f\)',_t)]
_h=_t[_t.index('TonatitlanHomes ='):];_h=_h[:_h.index('};')];HOMES=[(float(x),float(y)) for x,y in _re.findall(r'new Vector2\((-?[\d.]+)f, (-?[\d.]+)f\)',_h)]
city.KEEP=[(x,y) for _,x,y in SPOTS]+HOMES;STONES+=[(x,y) for k,x,y in SPOTS if k.startswith('11-')]
# ---- houses ----
def broken_wall(x0,y0,x1,y1,hi,lo,col,mat='plaster'):   # jagged along its top
    L=max(x1-x0,y1-y0);n=max(2,round(L/2.1));ax=x1-x0>y1-y0;h=U(lo,hi)
    for i in range(n):
        h=min(hi,max(lo*.5,h+U(-1.6,1.6)));g=.55+.35*(1-h/hi)+U(-.06,.06);c=tuple(k*g for k in col)
        a=(x0+(x1-x0)*i/n,y0,x0+(x1-x0)*(i+1)/n,y1) if ax else (x0,y0+(y1-y0)*i/n,x1,y0+(y1-y0)*(i+1)/n)
        box(*a,0,h,mat,c,top='dark',shade=1.0)
def ruin(cx,cy,burning):
    s=U(4.7,5.3);x0,y0,x1,y1=cx-s,cy-s,cx+s,cy+s;col=tuple(c*k for c,k in zip(Q.choice(city.WALLS),(.52,.41,.34)));w=.8
    add('dark',[(x0,y0,.14),(x1,y0,.14),(x1,y1,.14),(x0,y1,.14)],[(0,1,2,3)],(1.3,1.0,.9))
    open_=Q.randrange(4)
    for k,a in enumerate(((x0,y0,x1,y0+w),(x1-w,y0,x1,y1),(x0,y1-w,x1,y1),(x0,y0,x0+w,y1))):broken_wall(*a,5.0 if k!=open_ else 2.0,2.2 if k!=open_ else .4,col)
    if Q.random()<.6:broken_wall(cx-.3,y0+w,cx+.4,y1-w,3.6,.8,col)
    if Q.random()<.55:   # a corner of the roof still up
        q=Q.choice([-1,1]);r=Q.choice([-1,1]);a,b=sorted((cx+q*s,cx+q*.8));c,d=sorted((cy+r*s,cy+r*.8));box(a,c,b,d,4.1,4.6,'roof',(.42,.36,.33))
    for i in range(5):
        a=U(0,6.28);beam((cx+math.cos(a)*U(1,3),cy+math.sin(a)*U(1,3),.3),(cx+math.cos(a)*s*.95,cy+math.sin(a)*s*.95,U(2.6,5.4)),U(.16,.26))
    for i in range(6):chunk(cx+U(-4,4),cy+U(-4,4),.1,U(.8,1.7),Q.choice(['plaster','roof','stone']),tuple(.5*k for k in(1,.9,.85)))
    for i in range(3):a=U(0,6.28);chunk(cx+math.cos(a)*6.3,cy+math.sin(a)*6.3,0,U(.7,1.3),'plaster',(.52,.45,.39))
    if burning:fire(cx+U(-1,1),cy+U(-1,1),.6,U(6.5,9));fire(cx+U(-3.2,3.2),cy+U(-3.2,3.2),1,U(3.4,5))
def flat_heap(cx,cy):
    heap(cx,cy,U(4.4,5.2),U(1.8,2.8));broken_wall(cx-5,cy+4.4,cx+5,cy+5.1,3.4,.5,(1,.9,.8))
    for i in range(4):beam((cx+U(-3,3),cy+U(-3,3),.8),(cx+U(-5,5),cy+U(-5,5),U(1.6,3.6)))
def outer(x,y):return abs(x)>64 or abs(y)>124
def dwelling(f,x,y):   # what has become of this house: worse from look to look, never better
    if MUTE:return f(x,y)
    st=Q.getstate();Q.seed(int(x*31+y*977));k=Q.random();east=x>64
    try:
        if LOOK==1:return f(x,y)
        if LOOK==2:
            b,g,h=(.46,.20,.12) if x>92 else (.24,.06,0) if east else (0,0,0)
            if k<b+g+h:fate(f,x,y,Q.random()*(b+g+h) if k>=b else k,b,g,h)
            else:
                with soot(.86,.80,.75) if east else soot(.95,.9,.86):f(x,y)
            return
        fate(f,x,y,k,*((.46,.28,.18) if east else (.38,.25,.10)))
    finally:Q.setstate(st)
def fate(f,x,y,k,b,g,h):
    if outer(x,y):
        if k<b:hush(f,x,y);at(x,y,ruin,x,y,True)
        elif k<b+g:hush(f,x,y);at(x,y,ruin,x,y,False)
        elif k<b+g+h:hush(f,x,y);at(x,y,flat_heap,x,y)
        else:
            with soot(U(.42,.6),U(.38,.54),U(.36,.5)):f(x,y)
            if Q.random()<.5:fire(x+U(-3,3),y+U(-3,3),5,U(3.2,4.8))   # its roof has caught
    elif k<.13:hush(f,x,y);at(x,y,ruin,x,y,False)
    else:
        with soot(U(.7,.9),U(.66,.84),U(.62,.8)):f(x,y)
for _n in('house','thatched','garden_house'):
    _f=getattr(city,_n);setattr(city,_n,lambda x,y,_f=_f:dwelling(_f,x,y))
# ---- green things, people, colours ----
def snag(x,y,r):   # a burned tree
    h=r*2.1;beam((x,y,0),(x+U(-.3,.3),y+U(-.3,.3),h),r*.13,col=(.28,.22,.2))
    for i in range(6):a=i*1.05+U(0,.6);z=h*U(.45,.95);l=r*U(.6,1.05);beam((x,y,z),(x+math.cos(a)*l,y+math.sin(a)*l,z+l*U(.5,.9)),r*.06,col=(.26,.2,.18))
_tree=city.tree
def burnt(x,y):return LOOK==3 and outer(x,y) and -150<x or LOOK==2 and x>88
def tree(x,y,r,dead=0):
    if MUTE or LOOK==1:_tree(x,y,r)
    elif burnt(x,y):hush(_tree,x,y,r);at(x,y,snag,x,y,r)
    else:
        with soot(.72,.62,.5):_tree(x,y,r)
city.tree=tree;_willow,_palm=city.willow,city.palm
def willow(x,y,r):
    if MUTE or LOOK==1:return _willow(x,y,r)
    hush(_willow,x,y,r);at(x,y,snag,x,y,r*.95)
def palm(x,y,h=6):
    if MUTE or not burnt(x,y):return _palm(x,y,h)
    hush(_palm,x,y,h);at(x,y,snag,x,y,h*.55)
city.willow,city.palm=willow,palm
_person=city.person;_np=[0]
def person(*a,**k):   # under siege a third of them are still about; later nobody
    _np[0]+=1
    if MUTE or LOOK>1 or _np[0]%3 or abs(a[0])>136 or not -142<a[1]<150:return hush(_person,*a,**k)
    _person(*a,**k)
city.person=person
_maguey=city.maguey
def maguey(*a,**k):
    with soot(.85,.78,.66) if LOOK==1 else soot(.6,.5,.4):_maguey(*a,**k)
city.maguey=maguey
_banner=city.banner
def banner(x,y,z,h=5,w=1.7,l=3.4):
    if LOOK==3 and outer(x,y) or LOOK==2 and x>64:return hush(_banner,x,y,z,h,w,l)
    with soot(1 if LOOK==1 else .88):_banner(x,y,z,h,w,l)
city.banner=banner
def war_banner(x,y,z=0,h=9,w=2.2,l=5):   # Aldent's: black, red along the edge
    def go():
        cyl(x,y,z,z+h,.18,.12,'wood',5,(.5,.45,.45));box(x-w/2-.3,y-.1,x+w/2+.3,y+.1,z+h-.3,z+h-.05,'darkstone',(.5,.5,.5))
        for (a,b),m,c in(((1,.14),'dark',(.9,.8,.9)),((.62,.2),'red',(.9,.8,.8)),((.34,.26),'dark',(.9,.8,.9))):
            W=w*a/2;L=l*(.55+.45*a);add(m,[(x-W,y-b,z+h-.3-L),(x,y-b,z+h-.3-L-.8*a),(x+W,y-b,z+h-.3-L),(x+W,y-b,z+h-.35),(x-W,y-b,z+h-.35)],[(0,1,2,3,4)],c)
    at(x,y,go)
def soldier(x,y,k=1.15):
    def go():
        cyl(x,y,0,1.5*k,.55*k,.34*k,'dark',6,(1.2,1,1));blob(x,y,1.85*k,.4*k,'darkstone',(.55,.55,.6));beam((x+.5,y,0),(x+.5,y,3.4*k),.06,col=(.6,.5,.45));box(x-.55*k,y-.5*k,x+.1*k,y-.38*k,.5*k,1.4*k,'red',(.8,.7,.7))
    at(x,y,go)
# ---- water's edge ----
def broken_bridge(x0,y0,x1,y1,alongx):
    """Two stumps, the middle gone: planks hanging into the canal, charred posts, what floats."""
    L=(x1-x0) if alongx else (y1-y0);W=(y1-y0) if alongx else (x1-x0);P=lambda t,s,z:(x0+t,y0+s,z) if alongx else (x0+s,y0+t,z)
    wood=(.62,.5,.42);ch=(.34,.27,.24)
    for e in(0,1):
        d=lambda t:t if e==0 else L-t
        for i in range(3):   # the deck's stump, rotten towards the break
            a,b=-1.6+i*.95,-1.6+i*.95+.8
            for s in range(int(W/1.0)):
                if i==2 and Q.random()<.5:continue
                z=.55+.12*i;v=[P(d(a),s+.06,z),P(d(b),s+.06,z-.05),P(d(b),s+.94,z-.05),P(d(a),s+.94,z)];v+= [(p[0],p[1],p[2]-.3) for p in v];add('wood',v,[(0,1,2,3),(4,5,1,0),(5,6,2,1),(6,7,3,2),(7,4,0,3)],wood if i<2 else ch)
        for s in range(0,int(W),2):   # hanging planks
            t=U(1.2,1.7);beam(P(d(t),s+U(.2,1.4),.5),P(d(t+U(.8,1.5)),s+U(0,1.6),-.0),.24,col=ch)
        for s in(-.2,W+.2):beam(P(d(-1.4),s,0),P(d(-1.4),s,U(1.4,2.5)),.24,col=ch);beam(P(d(.6),s,-.1),P(d(.9),s,U(.9,1.9)),.2,col=ch)
    for i in range(3 if W<5 else 6):t,s=L/2+U(-1.3,1.3),U(0,W);a=U(0,3.1);p=P(t,s,.16);beam(p,(p[0]+math.cos(a)*2.1,p[1]+math.sin(a)*2.1,.2),.2,col=wood if i%2 else ch)
_bridge=city.bridge
def bridge(x0,y0,x1,y1,alongx):
    if MUTE:return _bridge(x0,y0,x1,y1,alongx)
    if LOOK==1 or LOOK==2 and y1<-117 and x0==-8:   # the last bridge stands until 11-24
        with soot(.86,.78,.72):return at((x0+x1)/2,(y0+y1)/2,_bridge,x0,y0,x1,y1,alongx)
    hush(_bridge,x0,y0,x1,y1,alongx);at((x0+x1)/2,(y0+y1)/2,broken_bridge,x0,y0,x1,y1,alongx)
city.bridge=bridge
def barge(x,y,a,l=5.5,w=1.5,mast=True,tilt=0):   # the shore-built war boats: planked, square-sailed
    def go():
        c,s=math.cos(a),math.sin(a);n=8;v=[];T=lambda u,p,z:(x+c*u-s*p,y+s*u+c*p,z+tilt*p)
        for i in range(n+1):
            t=i/n*2-1;k=w*(1-abs(t)**3)**.7 if abs(t)<1 else .05;z=.9*t*t*t*t
            for p,h in((-k,z+1.5),(-k*.62,.1+z*.5),(k*.62,.1+z*.5),(k,z+1.5)):v.append(T(t*l,p,h))
        f=[]
        for i in range(n):
            for k in range(3):q=(i*4+k,i*4+k+1,i*4+k+5,i*4+k+4);f+=[q[::-1]]
        add('wood',v,f,(.72,.5,.42));d=[T(u,p,.75) for u,p in((-l*.8,-w*.7),(l*.8,-w*.7),(l*.8,w*.7),(-l*.8,w*.7))];add('wood',d,[(0,1,2,3)],(.9,.7,.55))
        for sg in(-1,1):
            for i in range(5):p=T((i-2)*l*.33,sg*(w+.02),1.3);blob(*p,.42,'red' if i%2 else 'dark',(.9,.8,.8),.8)
        if mast:
            beam(T(0,0,.7),T(0,tilt*-4,8.5),.14,col=(.6,.48,.4));g=[T(.3,-2.6,7.6),T(.3,2.6,7.6),T(1.0,2.4,3.0),T(1.0,-2.4,3.0)];add('red',g,[(0,1,2,3),(3,2,1,0)],(.62,.5,.5));beam(T(.25,-2.8,7.7),T(.25,2.8,7.7),.1);h=[T(.24,-.8,7.2),T(.24,.8,7.2),T(.95,.8,3.4),T(.95,-.8,3.4)];add('dark',h,[(0,1,2,3),(3,2,1,0)],(1,.9,.9))
    at(x,y,go)
def boat_bridge(x,y):   # 11-26: boats side by side over the great canal, planks across them
    def go():
        for i in range(4):barge(x-4.5+i*3.0,y+U(-.5,.5),math.pi/2,6.6,1.25,False)
        for i in range(13):a=x-7.2+i*1.15;box(a,y-1.5,a+1.0,y+1.5,1.62,1.86,'wood',(1.0+.2*(i%2),.85,.7))
    at(x,y,go)
_canals=city.canals
EX0,EX1=(56.5,67) if LOOK==3 else (58,64)
def canals():
    if LOOK==1:return _canals()
    hush(_canals)
    for sx in(-61,61):
        for e in(-3.5,2.9):
            y=-134
            while y<134:
                if Q.random()<.72 and not any(abs(y+6-b)<9 for b in(121,-121,-10,-16,69,-85)) and not(sx>0 and abs(y+20)<8):
                    x=sx+e*(1.0 if sx<0 or LOOK<3 else 1.55);at(x,y+5,box,x,y+U(0,2),x+.7,y+U(7,11.5),0,U(.35,.8),'stone',(.72,.64,.58))
                y+=12
    for sy in(-121,121):
        for e in(-3.5,2.9):
            x=-132
            while x<132:
                if Q.random()<.7 and not any(abs(x+6-b)<9 for b in(-93,-61,0,61,89)):at(x+5,sy+e,box,x+U(0,2),sy+e,x+U(7,11.5),sy+e+.7,0,U(.35,.8),'stone',(.72,.64,.58))
                x+=12
    for b in((-64,-20,-58,-12,1),(EX0,-14,EX1,-6,1),(-64,-87,-58,-83,1),(EX0,-87,EX1,-83,1),(-64,67,-58,71,1),(EX0,67,EX1,71,1),(-8,-124,8,-118,0),(-8,118,8,124,0),(-95,-124,-91,-118,0),(87,-124,91,-118,0),(-95,118,-91,124,0),(87,118,91,124,0)):city.bridge(*b)
    if LOOK==3:boat_bridge(61.7,-26)
city.canals=canals
# ---- the walls: the east one is down ----
BREACH=(-78,52)
_walls=city.walls
def walls():
    if LOOK==1:return _walls()
    hush(_walls)
    st=(.74,.66,.6)
    def seg(x0,y0,x1,y1,h=7):
        box(x0,y0,x1,y1,0,h,'stone',st);box(x0-.3,y0-.3,x1+.3,y1+.3,h-1.4,h-.6,'red',(.6,.5,.5));L=max(x1-x0,y1-y0);n=max(1,int(L/3))
        for i in range(n+1):
            if Q.random()<.2:continue
            t=i/n;x=x0+1+(x1-x0-2)*t;y=y0+1+(y1-y0-2)*t;box(x-.8,y-.8,x+.8,y+.8,h,h+1.3,'stone',st)
    seg(-142,-148,-10,-144.5);seg(10,-148,142,-144.5);seg(-142,152.5,-10,156);seg(10,152.5,142,156);seg(-142,-144,-138.5,-24);seg(-142,-8,-138.5,152)
    seg(138.5,-144,142,BREACH[0]);seg(138.5,BREACH[1],142,152)
    y=BREACH[0]
    while y<BREACH[1]:   # stumps of it, and the slope of stone the army came in over
        n=U(4,7);t=abs(y-(-13))/65;h=max(.6,5.5*t*t+U(-.8,1.6))
        if not -18<y<-6 and clear(140,y+2,5):at(140,y+2,box,138.5,y,142,y+n*.9,0,h,'stone',tuple(k*.85 for k in st),'darkstone')
        at(140+U(-3,3),y+2,heap,140+U(-4,4),y+2,U(3.8,6.2),U(1.2,3.4),'stone',9,(.72,.63,.55));y+=n
    def tower(x,y,s=4.6,h=12):
        down=x>0 and BREACH[0]-10<y<BREACH[1]+12
        if down:
            fr(x-s,y-s,x+s,y+s,0,U(3.4,5.4),.3,'stone',(.66,.58,.52),'darkstone');q=U(5.5,8);box(x-s+.4,y+s*.2,x+s*.1,y+s-.3,3,q,'stone',(.6,.52,.48),'darkstone');heap(x-5,y-1,5.5,2.2,'stone',9,(.7,.6,.54));return
        with soot(*st):
            fr(x-s,y-s,x+s,y+s,0,h,.7,'stone');band(x-s+.55,y-s+.55,x+s-.55,y+s-.55,h-1.7,h);city.merlons(x-s+1,y-s+1,x+s-1,y+s-1,h,3,1.2,1.5)
        for a in(-1.7,1.7):
            for b in(-1.7,1.7):beam((x+a,y+b,h),(x+a,y+b,h+U(1,3)),.16)
        if LOOK==3 and Q.random()<.3:fire(x,y,h+.4,4)
        elif (LOOK==3 or x>100) and Q.random()<.5:war_banner(x,y,h,7)
        elif LOOK==2:city.banner(x,y,h,5,1.7,3.2)
    for x in(-140,140):
        for y in(-146,-85,60,107,154):at(x,y,tower,x,y)
    for x in(-100,-48,48,100):at(x,-146,tower,x,-146);at(x,154,tower,x,154)
    for y in(-26,-6):at(-140,y,tower,-140,y,3.6,10)
    for y in(-20,0):at(140,y,tower,140,y,3.6,10)
    for y in(-146,154):
        with soot(*st):
            for sg in(-1,1):fr(sg*11.5-3.6,y-4.5,sg*11.5+3.6,y+4.5,0,12,.5,'stone')
            if y>0 or LOOK==2:box(-12,y-3.6,12,y+3.6,8.6,12.6,'stone');band(-12.1,y-3.7,12.1,y+3.7,10.4,12.3);city.merlons(-14,y-3.6,14,y+3.6,12.6,2.8,1.1,1.5)
            else:box(-7.95,y-3.6,-4.4,y+3.6,8.8,11.9,'stone');heap(2,y,6,2.6,'stone',14,(1,.95,.9))
        if LOOK==3:
         for x in(-11.5,11.5):war_banner(x,y-4.9,1,11.5,3,7)
city.walls=walls
# ---- places ----
_market=city.market
def market():
    if LOOK==1:return _market()
    hush(_market)
    aw=['aw_red','aw_gold','aw_teal']
    for r,y in enumerate((19.8,11.8,4.2,-3.7,-11.5,-19.2,-27.2)):
        for k,x in enumerate((25,33.5,41.8)):
            def go():
                m=Q.random() if LOOK==3 else .9 if Q.random()<.7 else .2
                if m<.38:   # the stall is down, its cloth over it
                    for i in range(4):beam((x+U(-3,3),y+U(-2,2),.2),(x+U(-3.6,3.6),y+U(-2.6,2.6),U(.5,2.6)),.16,col=(.55,.42,.35))
                    w=U(2.4,3.4);v=[(x-w,y-2,.3),(x,y-2.3,1.3),(x+w,y-1.8,.2),(x-w*.9,y+2,.9),(x+.4,y+1.8,2.0),(x+w,y+2.2,.3)];add(aw[(k-r)%3],v,[(0,1,4,3),(1,2,5,4)],(.55,.48,.45))
                elif m<.72:   # burned to its posts
                    for a,b in((-3.7,-2.9),(3.7,-2.9),(-3.7,2.9),(3.7,2.9)):beam((x+a,y+b,0),(x+a+U(-.4,.4),y+b,U(1.2,4.2)),.17)
                    add('dark',[(x-3.4,y-2.4,.1),(x+3.4,y-2.4,.1),(x+3.4,y+2.4,.1),(x-3.4,y+2.4,.1)],[(0,1,2,3)])
                    if m>.62:fire(x,y,.3,U(3.5,5))
                else:
                    with soot(.66,.58,.54):
                        for a,b,h in((-3.7,-2.9,3.4),(3.7,-2.9,3.4),(-3.7,2.9,4.3),(3.7,2.9,4.3)):cyl(x+a,y+b,0,h+.3,.15,.12,'wood',5)
                        city.cloth(x-3.9,y-3.2,x+3.9,y+3.1,3.5,.5,aw[(k-r)%3])
                for i in range(4):cyl(x+U(-3.4,3.4),y-3.6+U(-.6,.6),0,U(.4,.9),.4,.5,Q.choice(['thatch','terra','darkstone']),7,(.6,.52,.48))
            at(x,y,go)
city.market=market
for _n,_c in(('temple',(.97,.9,.84)),('palace',(.92,.84,.78)),('ballcourt',(.8,.72,.66)),('baths',(.62,.55,.52)),('star_tower',(.6,.54,.52)),('archive',(.62,.54,.5)),('tavern',(.78,.68,.62)),('places',(.84,.76,.7)),
    ('potters',(.56,.48,.44)),('feathers',(.52,.46,.43)),('masons',(.55,.5,.5)),('fishers',(.56,.52,.54))):
    def w(*a,_f=getattr(city,_n),_c=_c,**k):
        c=_c if LOOK==3 else (1,1,1) if LOOK==1 else tuple(.4*q+.6 for q in _c)
        with soot(*c):return _f(*a,**k)
    setattr(city,_n,w)
def tent(x,y,r=3.4,col=(.62,.5,.46)):
    def go():
        h=r*1.25;add('plaster' if Q.random()<.6 else 'red',[(x-r,y-r*.8,0),(x+r,y-r*.8,0),(x+r,y+r*.8,0),(x-r,y+r*.8,0),(x-r*.1,y-r*.8,h),(x-r*.1,y+r*.8,h)],[(0,4,5,3)[::-1],(1,2,5,4),(0,1,4),(2,3,5)],col);add('dark',[(x-r*.4,y-r*.82,0),(x+r*.3,y-r*.82,0),(x-r*.1,y-r*.82,h*.7)],[(0,1,2)])
    at(x,y,go)
def stakes(x0,y0,x1,y1):
    n=int(math.dist((x0,y0),(x1,y1))/1.8)
    for i in range(n+1):
        t=i/n;x,y=x0+(x1-x0)*t,y0+(y1-y0)*t
        def go():
            for s in(-1,1):beam((x-s*.9,y-.5,0),(x+s*.8,y+.5,2.5),.15,col=(.7,.55,.45))
        at(x,y,go)
def aqueduct(pts,gap):   # on arches from the western springs; broken where they cut it
    d=0;st=(.8,.7,.62)
    for (ax,ay),(bx,by) in zip(pts,pts[1:]):
        L=math.dist((ax,ay),(bx,by));n=max(1,round(L/5));ux,uy=(bx-ax)/L,(by-ay)/L;nx,ny=-uy,ux
        for i in range(n):
            s=d+i*L/n;g=bool(gap) and gap[0]<s<gap[1];x,y=ax+ux*(i+.5)*L/n,ay+uy*(i+.5)*L/n;l=L/n/2
            def go():
                R=lambda a,b,z:(x+ux*a+nx*b,y+uy*a+ny*b,z)
                def slab(a0,a1,w,z0,z1,c=st):v=[R(a,b,z) for z in(z0,z1) for a,b in((a0,-w),(a1,-w),(a1,w),(a0,w))];add('stone',v,[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7)],c)
                if g:
                    if Q.random()<.6:slab(-l,-l+1.1,1.0,0,U(.8,3.4))
                    heap(x,y,2.6,1.2,'stone',5,(.8,.7,.62));return
                slab(-l-.55,-l+.55,1.05,0,5.2);slab(-l,l,1.15,4.6,5.5);slab(-l,l,.55,5.5,5.52,(.2,.17,.16))
                for b in(-1,1):v=[R(-l,b*.6,5.5),R(l,b*.6,5.5),R(l,b*1.15,5.5),R(-l,b*1.15,5.5)];v+=[(p[0],p[1],6.2) for p in v];add('stone',v,[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7)],st)
            at(x,y,go)
        d+=L
def ribs(x,y,a,l=6):   # a boat of his half built on the sand
    def go():
        c,q=math.cos(a),math.sin(a);T=lambda u,p,z:(x+c*u-q*p,y+q*u+c*p,z);beam(T(-l,0,.5),T(l,0,.5),.25,col=(.8,.6,.45))
        for i in range(8):
            u=-l*.85+i*l*.243;k=1.9*(1-abs(u/l)**3)
            for sg in(-1,1):beam(T(u,0,.5),T(u,sg*k,1.1),.12,col=(.95,.75,.55));beam(T(u,sg*k,1.1),T(u,sg*k*1.15,2.5),.12,col=(.95,.75,.55))
    at(x,y,go)
def timber(x,y):at(x,y,lambda:[box(x-3+.9*(i%3),y-2.6,x-2.2+.9*(i%3),y+2.6,.1+.6*(i//3),.6+.6*(i//3),'wood',(1,.8,.62)) for i in range(9)])
def lifted(x,y,dx,dy,w):   # the wooden bridge over a causeway's cut, pulled up on its ropes
    def go():
        n=int(w/1.1)
        for i in range(n):
            s=(i+.5)/n*w-w/2;p=(x+(0 if dx else s),y+(s if dx else 0));beam((p[0],p[1],.4),(p[0]+dx*2.6,p[1]+dy*2.6,7),.46,col=(.9,.72,.55))
        for sg in(-1,1):s=sg*(w/2+.3);p=(x+(0 if dx else s),y+(s if dx else 0));beam((p[0]-dx*2.5,p[1]-dy*2.5,0),(p[0]-dx*2.5,p[1]-dy*2.5,5),.25);beam((p[0]-dx*2.5,p[1]-dy*2.5,5),(p[0]+dx*2.6,p[1]+dy*2.6,7),.07,col=(.8,.7,.5))
    at(x,y,go)
def ram(x,y):   # the iron-headed ram on its raft, at the breach
    def go():
        for i in range(5):box(x-6,y-2.6+i*1.05,x+5,y-1.7+i*1.05,.1,.7,'wood',(.7,.55,.45))
        for a in(-3.5,2.5):
            for b in(-2,2):beam((x+a,y+b,.6),(x+a,y+b*.2,5),.2)
        beam((x-8,y,2.9),(x+5,y,2.9),.55,col=(.6,.45,.38));box(x-9.6,y-.8,x-7.8,y+.8,2.1,3.7,'darkstone',(.55,.55,.6))
    at(x,y,go)
def build(blocks):
    _c=city.canoe;n=[0]
    def canoe(x,y,a,l=4.6):
        n[0]+=1
        if MUTE or LOOK==1 and n[0]%2==0:return _c(x,y,a,l)
        if LOOK==1 or n[0]<=6 or abs(x)<66 or LOOK==2 and n[0]%2:return hush(_c,x,y,a,l)   # the lake is too low for these; some lie on the mud instead
        hush(_c,x,y,a,l)
        st=city.R.getstate()
        with soot(.7,.6,.55):_c(x,y,a,l)
        city.R.setstate(st)
    city.canoe=canoe;city.build(blocks);city.canoe=_c;far=[k for k in STONES]
    ok=lambda x,y,d=6:all(math.dist((x,y),k)>d for k in far)
    if LOOK>1:
        with soot(.66,.56,.5):
            for x,y,a in((-153,-66,1.2),(-158,-96,2.0),(-151,62,1.9),(-156,104,.9),(-166,34,2.6),(-60,163,.5),(-92,166,2.8),(62,165,.2),(96,163,2.5),(-70,-158,.4),(40,-157,2.7),(104,-158,.1),(-198,-110,1.2),(-196,70,1.7)):
                if ok(x,y):_c(x,y,a)
    B={1:((-170,-70,.5,1),(-176,-96,.9,1),(-168,-130,.2,1),(-172,60,2.4,1),(-180,96,2.0,1),(-166,124,2.7,1),(-90,-168,.15,1),(70,-170,3.0,1),(112,-166,.3,1),(60,176,.2,1),(-70,178,2.9,1),(190,120,2.5,1),(168,146,1.1,1),(192,-130,.6,1),(168,-150,2.2,1)),
       2:((196,-116,.4,1),(172,-142,1.1,1),(152,-32,.15,1),(153,-54,-.2,1),(152,26,.05,1),(150,44,.2,1),(184,118,2.6,1),(160,140,.9,1),(-176,112,2.2,1),(-172,-92,.7,1),(-170,-128,.3,1)),
       3:((196,-116,.4,1),(176,-140,1.1,1),(150,-34,.15,1),(152,-52,-.2,0),(150,22,.05,1),(184,118,2.6,1),(160,140,.9,1),(199,142,1.8,1),(-176,128,2.2,1))}[LOOK]
    for x,y,a,m in B:
        if ok(x,y,8):barge(x,y,a,5.6,1.7,bool(m),.06 if LOOK>1 and abs(x)<156 else 0)
    if LOOK==2:ram(147,-12)
    # his camp on the western shore, and what stands along the causeways
    for i in range(5):
        for j in range(4):
            x,y=-262+i*8.6+(j%2)*2,-70-j*10
            if ok(x,y):tent(x+U(-1,1),y+U(-1,1),U(2.8,3.8))
    for i in range(4):
        if ok(-258+i*9,92+(i%2)*9):tent(-258+i*9,92+(i%2)*9,3.6)
    tent(-240,-52,6.2,(.5,.3,.3));war_banner(-232,-50,0,13,3.4,8);war_banner(-250,-50,0,11,3,7);war_banner(-236,108,0,11,3,7)
    for x,y in((-246,-78),(-228,-94),(-244,100)):fire(x,y,.2,3.4);smoke(x,y,2,4.2 if LOOK<3 else 3.4)
    stakes(-214,-28,-214,-16);stakes(-214,4,-214,14)
    if LOOK<3:stakes(-3.6,-183.5,3.6,-183.5);stakes(-3.6,178,3.6,178);lifted(-153,-16,-1,0,7)
    else:stakes(-3.6,178,3.6,178)
    if LOOK==1:
        lifted(0,164.5,0,1,7)
        for q in((190,24,.3),(160,30,2.9)):ribs(*q)
        for q in((180,22),(184,-2),(158,2)):timber(*q)
    A=[(-268,62),(-246,50),(-228,34),(-226,-4),(-206,-10.5)]
    if LOOK==1:
        with group(1):aqueduct(A,None)
        with group(2):aqueduct(A,(44,70))
    else:aqueduct(A,(44,70))
    W=[(-216,-18),(-212,0),(-236,-62),(-246,-60),(-222,-70),(-250,88)]
    if LOOK>1:W+=[(132,-12),(126,-15),(146,-16),(146,-7),(128,-4),(136,-22),(122,-9)]
    if LOOK==3:W+=[(120,-12),(104,-15),(92,-9),(84,-14),(76,-8),(126,-6),(114,-20),(75,-27),(80,-31),(74,-23),(70.5,-28),(-20,-168),(-4,-172),(1,166)]
    for x,y in W:
        x,y=x+U(-1,1),y+U(-1,1)
        if ok(x,y,4.5):soldier(x,y)
    for x,y in((132,-16),(100,-4),(74,-18),(-14,-158),(16,162))[:{1:0,2:1,3:5}[LOOK]]:war_banner(x,y,0,10,2.6,6)
    if LOOK>1:   # streets blocked with what fell
        for x,y,r in((110,-10,3),(70,40,3),(70,-60,3.4),(100,128,2.6),(72,100,3),(-70,-50,3),(-96,-14,3.2),(-70,40,2.8),(-80,-128,2.8),(40,-127.5,2.2))[:5 if LOOK==2 else 10]:
            if clear(x,y,r+4.5):at(x,y,heap,x,y,r,r*.5);BLOCKED.append((x,y,r))
    # big smoke, from the worst fires
    F=sorted(FIRES,key=lambda f:-f[3]);got=[]
    for f in F:
        if f[3]>6 and abs(f[0])>70 and all(math.dist(f[:2],g[:2])>24 for g in got):got.append(f);smoke(f[0],f[1],f[2]+4,f[3]*U(1.15,1.5))
    return city.M
