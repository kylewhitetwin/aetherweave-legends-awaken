"""The story's city map in simple 3D (metres; x east, y north, z up)."""
import math,random
R=random.Random(11)
SC=dict(stone=8,darkstone=8,plaster=7,roof=8,red=6,teal=6,wood=3,thatch=4,leaf=5,dark=4,white=4,aw_red=4,aw_gold=4,aw_teal=4,fret=2,fretg=2,fretc=2,fretb=2,terra=8,blue=8,sun=4,banner=4)
EXPORT=False   # True: thin things get a back face too (Unity draws one side)
two=lambda f:f+[p[::-1] for p in f] if EXPORT else f
ANCHOR=None
M={}   # material -> verts, faces, uvs(per loop), cols(per loop)
def add(mat,vs,fs,col=(1,1,1),uvs=None,shade=None):
    V,F,U,C,A=M.setdefault(mat,([],[],[],[],[]));A.extend([ANCHOR]*len(fs));b=len(V);V.extend(vs);s=SC[mat]
    zs=[v[2] for v in vs];z0,z1=min(zs),max(zs)
    for i,f in enumerate(fs):
        F.append([b+k for k in f]);p=[vs[k] for k in f]
        n=[0,0,0]
        for a in range(len(p)):
            q,r=p[a],p[(a+1)%len(p)];n[0]+=(q[1]-r[1])*(q[2]+r[2]);n[1]+=(q[2]-r[2])*(q[0]+r[0]);n[2]+=(q[0]-r[0])*(q[1]+r[1])
        l=math.sqrt(sum(k*k for k in n)) or 1;n=[k/l for k in n]
        for j,v in enumerate(p):
            if uvs:U.append(uvs[i][j])
            elif abs(n[2])>.6:U.append((v[0]/s,v[1]/s))
            else:U.append(((v[0]*-n[1]+v[1]*n[0])/s,v[2]/s))
            k=1.0
            if shade is not None and abs(n[2])<.6 and z1>z0:k=shade+(1-shade)*min(1,(v[2]-z0)/(z1-z0)*1.6)
            C.append((col[0]*k,col[1]*k,col[2]*k,1))
SIDES=[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
def fr(x0,y0,x1,y1,z0,z1,inset,mat,col=(1,1,1),top=None,tcol=None,shade=.72):   # a box whose walls lean in
    i=inset;v=[(x0,y0,z0),(x1,y0,z0),(x1,y1,z0),(x0,y1,z0),(x0+i,y0+i,z1),(x1-i,y0+i,z1),(x1-i,y1-i,z1),(x0+i,y1-i,z1)]
    add(mat,v,SIDES,col,shade=shade);add(top or mat,v[4:],[(0,1,2,3)],tcol or col)
def box(x0,y0,x1,y1,z0,z1,mat,col=(1,1,1),top=None,shade=.85):fr(x0,y0,x1,y1,z0,z1,0,mat,col,top,shade=shade)
def band(x0,y0,x1,y1,z0,z1,mat='fret'):   # a patterned strip round four walls
    h=z1-z0;p=[(x0,y0),(x1,y0),(x1,y1),(x0,y1)]
    for a in range(4):
        q,r=p[a],p[(a+1)%4];l=math.dist(q,r);n=max(1,round(l/(h*2)))
        add(mat,[q+(z0,),r+(z0,),r+(z1,),q+(z1,)],[(0,1,2,3)],uvs=[[(0,0),(n,0),(n,1),(0,1)]])
def cyl(x,y,z0,z1,r0,r1,mat,n=8,col=(1,1,1),cap=True,shade=.8):
    v=[(x+math.cos(a*2*math.pi/n)*r,y+math.sin(a*2*math.pi/n)*r,z) for z,r in((z0,r0),(z1,r1)) for a in range(n)]
    add(mat,v,[(a,(a+1)%n,n+(a+1)%n,n+a) for a in range(n)],col,shade=shade)
    if cap:add(mat,v[n:],[tuple(range(n))],col)
def blob(x,y,z,r,mat='leaf',col=(1,1,1),flat=.85):
    n,m=8,4;v=[];o=R.random()*6
    for j in range(m+1):
        t=math.pi*j/m
        for a in range(n):
            k=r*(1+R.uniform(-.13,.13));v.append((x+math.cos(a*2*math.pi/n+o)*math.sin(t)*k,y+math.sin(a*2*math.pi/n+o)*math.sin(t)*k,z-math.cos(t)*k*flat))
    add(mat,v,[(j*n+a,j*n+(a+1)%n,(j+1)*n+(a+1)%n,(j+1)*n+a) for j in range(m) for a in range(n)],col,shade=.6)
def ell(x,y,z,a,b,c,mat,col=(1,1,1)):
    n,m=10,6;v=[(x+math.cos(i*2*math.pi/n)*math.sin(math.pi*j/m)*a,y+math.sin(i*2*math.pi/n)*math.sin(math.pi*j/m)*b,z-math.cos(math.pi*j/m)*c) for j in range(m+1) for i in range(n)]
    add(mat,v,[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(m) for i in range(n)],col)
def tree(x,y,r,dead=0):
    h=r*.9;cyl(x,y,0,h+r*.4,r*.17,r*.1,'wood',6,cap=False)
    g=R.uniform(.85,1.15);c=(g*R.uniform(.9,1.15),g,g*.95)
    blob(x,y,h+r*.7,r*.8,col=c)
    for i in range(4):
        a=i*1.57+R.random();blob(x+math.cos(a)*r*.55,y+math.sin(a)*r*.55,h+r*R.uniform(.35,.75),r*R.uniform(.45,.62),col=tuple(k*R.uniform(.9,1.12) for k in c))
def willow(x,y,r):
    cyl(x,y,0,r*1.3,r*.16,r*.1,'wood',6,cap=False);blob(x,y,r*1.5,r*.75,col=(1.25,1.25,.9))
    for i in range(9):
        a=i*.7;cx,cy=x+math.cos(a)*r*.72,y+math.sin(a)*r*.72;cyl(cx,cy,r*.35,r*1.6,r*.12,r*.34,'leaf',5,(1.2,1.25,.85),shade=.75)
def pot(x,y,z,r=.45,flower=True):
    cyl(x,y,z,z+r*1.4,r*.7,r,'darkstone',7)
    blob(x,y,z+r*2,r*1.15,col=(1.1,1.1,.9))
    if flower:
        for i in range(4):
            a=i*1.6;blob(x+math.cos(a)*r*.8,y+math.sin(a)*r*.8,z+r*2.5,r*.42,'red',(1.5,1,1) if R.random()<.7 else (1.3,3,1))
def rim(x0,y0,x1,y1,z,h=.7,t=.55,mat='plaster',col=(1,1,1)):
    box(x0,y0,x1,y0+t,z,z+h,mat,col);box(x0,y1-t,x1,y1,z,z+h,mat,col);box(x0,y0+t,x0+t,y1-t,z,z+h,mat,col);box(x1-t,y0+t,x1,y1-t,z,z+h,mat,col)
def merlons(x0,y0,x1,y1,z,step=2.4,s=.9,h=1.1,mat='stone'):
    for a,b,n in(((x0,y0),(x1,y0),(x1-x0)/step),((x0,y1),(x1,y1),(x1-x0)/step),((x0,y0),(x0,y1),(y1-y0)/step),((x1,y0),(x1,y1),(y1-y0)/step)):
        n=max(1,round(n))
        for i in range(n+1):
            if a[0]==b[0] and i in(0,n):continue   # the corners belong to the long sides
            x=a[0]+(b[0]-a[0])*i/n;y=a[1]+(b[1]-a[1])*i/n;box(x-s/2,y-s/2,x+s/2,y+s/2,z,z+h*.55,mat);box(x-s/4,y-s/4,x+s/4,y+s/4,z+h*.55,z+h,mat)
def door(x,y,w,h,z=0,frame='fret'):   # faces south
    box(x-w/2-.35,y-.3,x+w/2+.35,y+.1,z,z+h+.45,'red' if frame=='red' else 'stone');box(x-w/2,y-.36,x+w/2,y-.2,z,z+h,'dark')
WALLS=[(1,1,1),(1,.96,.88),(1,.86,.74),(1,.76,.64),(1,.8,.5),(.98,.98,1)]
def block(x0,y0,x1,y1,z,h,col,deco):
    fr(x0,y0,x1,y1,z,z+h,.18,'plaster',col,'roof');rim(x0+.1,y0+.1,x1-.1,y1-.1,z+h,.7,.6,'plaster',col)
    if deco:band(x0+.08,y0+.08,x1-.08,y1-.08,z+h-.75,z+h+.05)
    else:box(x0+.02,y0+.02,x1-.02,y1-.02,z+h-.35,z+h-.05,'red')
def house(cx,cy):
    s=R.uniform(4.9,5.5);k=R.random();col=R.choice(WALLS);d=R.random()<.45;h=R.uniform(4.4,5.6)
    x0,y0,x1,y1=cx-s,cy-s,cx+s,cy+s
    if k<.36:   # one block, a shade or flowers on the roof
        block(x0,y0,x1,y1,0,h,col,d);door(cx+R.uniform(-2,2),y0+.1,1.7,2.9,frame='red')
        if R.random()<.5:
            for a,b in((-3,-2),(3,-2),(-3,3.4),(3,3.4)):cyl(cx+a,cy+b,h,h+2.6,.16,.16,'wood',5)
            m=R.choice(['thatch','aw_red','aw_gold','aw_teal','thatch']);v=[(cx-3.6,cy-2.7,h+2.4),(cx+3.6,cy-2.7,h+2.4),(cx+3.6,cy+.7,h+3.4),(cx-3.6,cy+.7,h+3.4),(cx+3.6,cy+4.1,h+2.4),(cx-3.6,cy+4.1,h+2.4)];add(m,v,[(0,1,2,3),(3,2,4,5)])
        else:
            for a in((-1,-1),(1,-1),(1,1),(-1,1)):pot(cx+a[0]*(s-1.5),cy+a[1]*(s-1.5),h,.6)
            box(cx-1.6,cy-1,cx+1.6,cy+1,h,h+.12,R.choice(['aw_red','aw_teal','aw_gold']))
    elif k<.72:   # two storeys, a stair up the side
        t=R.choice([-1,1]);block(x0,y0,x1,y1,0,h*.85,col,False);xa,xb=(cx-1,x1) if t>0 else (x0,cx+1);block(xa,cy-1.2,xb,y1,h*.85,h*.8,col,d)
        door(cx-t*2,y0+.1,1.7,2.8,frame='red');door((xa+xb)/2,cy-1.1,1.4,2.3,h*.85,frame='red')
        for i in range(6):
            a=cy-1+i*.8;box(*( (x0+.8,a,cx-1.2,a+.8) if t>0 else (cx+1.2,a,x1-.8,a+.8)),h*.85,h*.85+.55*(i+1),'stone')
        pot(cx-t*(s-1.5),y0+1.6,h*.85,.6)
        if R.random()<.6:pot(cx-t*(s-3.2),y0+1.5,h*.85,.5)
    else:   # four wings round a small court with a tree
        w=2.9;h*=.9
        for a in((x0,y0,x1,y0+w),(x0,y1-w,x1,y1),(x0,y0+w,x0+w,y1-w),(x1-w,y0+w,x1,y1-w)):fr(*a,0,h,0,'plaster',col,'roof')
        rim(x0-.15,y0-.15,x1+.15,y1+.15,h,.6,.5,'plaster',col)
        rim(x0+w-.4,y0+w-.4,x1-w+.4,y1-w+.4,h,.35,.4,'red');band(x0-.04,y0-.04,x1+.04,y1+.04,h-.8,h)
        door(cx,y0+.05,1.8,2.9,frame='red');tree(cx,cy,2.4)
def disc(x,y,z,r,lean,thick=1.0,mat='sun',n=28):   # a carved wheel facing south, leaning back
    c,q=math.cos(lean),math.sin(lean);P=lambda a,k,d:(x+math.sin(a)*k,y+math.cos(a)*k*q+d*c,z+math.cos(a)*k*c-d*q)
    f=[P(i*2*math.pi/n,r,0) for i in range(n)];b=[P(i*2*math.pi/n,r,thick) for i in range(n)]
    add(mat,f,[tuple(range(n))[::-1]],uvs=[[(.5+.49*math.sin(k*2*math.pi/n),.5+.49*math.cos(k*2*math.pi/n)) for k in range(n)][::-1]])
    add('stone',f+b,[(k,(k+1)%n,n+(k+1)%n,n+k) for k in range(n)]);add('stone',b,[tuple(range(n))])
def flat_disc(x,y,z,r,mat='sun',n=28):
    v=[(x+math.sin(i*2*math.pi/n)*r,y+math.cos(i*2*math.pi/n)*r,z) for i in range(n)][::-1]
    add(mat,v,[tuple(range(n))],uvs=[[(.5+.49*(a-x)/r,.5+.49*(b-y)/r) for a,b,_ in v]])
def banner(x,y,z,h=5,w=1.7,l=3.4):
    cyl(x,y,z,z+h,.13,.1,'wood',5);box(x-w/2-.2,y-.1,x+w/2+.2,y+.1,z+h-.3,z+h-.1,'wood')
    add('banner',[(x-w/2,y-.14,z+h-.3-l),(x,y-.14,z+h-.7-l),(x+w/2,y-.14,z+h-.3-l),(x+w/2,y-.14,z+h-.3),(x-w/2,y-.14,z+h-.3)],[(0,1,2,3,4)],uvs=[[(0,.08),(.5,0),(1,.08),(1,1),(0,1)]])
def brazier(x,y,z,s=1):
    cyl(x,y,z,z+1.3*s,.5*s,.95*s,'darkstone',8);blob(x,y,z+1.8*s,.62*s,'aw_gold',(1.7,1.0,.35))
def person(x,y,z=0,k=1):
    c=R.choice([('aw_red',(1,1,1)),('aw_teal',(1,1,1)),('aw_gold',(1,1,1)),('plaster',(1,1,1)),('leaf',(1,1,1)),('blue',(1,1,1.2))]);f=R.choice([(1,.8,.6),(1.2,1,.8),(.8,.55,.4),(.6,.5,.5),(1.3,1.2,1.1)])
    cyl(x,y,z,z+1.5*k,.52*k,.26*k,c[0],6,c[1],shade=.75);n=.36*k;blob(x,y,z+1.8*k,n,'terra',f)
    for s in(-1,1):cyl(x+s*.2*k,y,z+1.95*k,z+2.4*k,.12*k,.02,'terra',4,f)
def crowd(n,x0,y0,x1,y1,z=0):
    for i in range(n):
        x,y=R.uniform(x0,x1),R.uniform(y0,y1)
        if clear(x,y,4.5):person(x,y,z)
def palm(x,y,h=6):
    cyl(x,y,0,h,.35,.22,'wood',6,cap=False)
    for i in range(8):
        a=i*.785+R.random()*.3;c,q=math.cos(a),math.sin(a);v=[(x,y,h)];L=h*.55
        for t,w,dz in((.45,.5,.5),(1,.12,-1.1)):
            v+=[(x+c*L*t-q*w,y+q*L*t+c*w,h+dz),(x+c*L*t+q*w,y+q*L*t-c*w,h+dz)]
        f=[(0,2,1),(1,2,4,3)];add('leaf',v,two(f),(1.15,1.15,.8))
def maguey(x,y,r=1.2):
    for i in range(9):
        a=i*.7;c,q=math.cos(a),math.sin(a);v=[(x-q*.25*r,y+c*.25*r,0),(x+q*.25*r,y-c*.25*r,0),(x+c*r,y+q*r,r*1.05)];add('leaf',v,two([(0,1,2)]),(.95,1.2,1.35))
def cone(x,y,z,r,h,mat='thatch',n=12,col=(1,1,1),r2=.15):
    cyl(x,y,z,z+h,r,r2,mat,n,col,shade=.8);cyl(x,y,z-.35,z,r*.97,r,mat,n,(.8,.8,.8),cap=False)
def temple():   # the Temple of the Sun: one hall, the great sun stone over it
    cx,cy=0,-80;t=[23,19.2,15.6,12.2];H=4.5;z=.9
    box(cx-25.5,cy-25.5,cx+25.5,cy+25.5,0,.9,'stone')
    for i,s in enumerate(t):
        fr(cx-s,cy-s,cx+s,cy+s,z,z+H-1.5,.8,'stone',(1.03,1,.95));q=s-.4
        box(cx-q,cy-q,cx+q,cy+q,z+H-1.5,z+H,'stone',(1.08,1.05,1));band(cx-q-.05,cy-q-.05,cx+q+.05,cy+q+.05,z+H-1.45,z+H-.1,'fret' if i%2==0 else 'fretg')
        rim(cx-q,cy-q,cx+q,cy+q,z+H,.45,.6,'stone',(1.12,1.1,1.05));box(cx-q+.6,cy-q+.6,cx+q-.6,cy+q-.6,z+H,z+H+.05,'stone',(1.02,.95,.86))
        z+=H
        for sx in(-1,1):
            if i<3:
                for sy in(-1,1):brazier(cx+sx*(q-1.6),cy+sy*(q-1.6),z)
                pot(cx+sx*(q-6),cy-q+1.7,z,.7);banner(cx+sx*(q-3.8),cy-q+1.2,z,5.4)
                for sy in(-6,0,6):blob(cx+sx*(q-1.5),cy+sy,z+.6,.8,col=(1,1.1,.85))
    n=28;y0=cy-t[0]-6.4;y1=cy-t[-1]+.6;zt=z
    for i in range(n):
        a=y0+(y1-y0)*i/n;box(cx-5.4,a,cx+5.4,y1,zt*i/n,zt*(i+1)/n,'stone',(1.12,1.08,1.0),shade=.6)
    for sg in(-1,1):
        x0,x1=(5.4,7.6) if sg>0 else (-7.6,-5.4);v=[(x0,y0-.8,0),(x1,y0-.8,0),(x1,y1,0),(x0,y1,0),(x0,y0-.8,1.7),(x1,y0-.8,1.7),(x1,y1,zt+.8),(x0,y1,zt+.8)]
        add('stone',v,[(0,1,5,4),(1,2,6,5),(3,0,4,7)]);L=16
        add('fret' if 1 else '',v[4:],[(0,1,2,3)],uvs=[[(0,0),(0,1),(L/2,1),(L/2,0)]])
        xm=(x0+x1)/2;box(xm-1.5,y0-3.4,xm+1.5,y0-.5,0,2.4,'stone');brazier(xm,y0-2,2.4,1.2);brazier(xm,y1-.6,zt+.8,.9)
    # the hall of the Sun Chamber
    a,b,c,d=cx-9.8,cy-5.2,cx+9.8,cy+7.2;fr(a,b,c,d,zt,zt+6.2,.5,'stone',(1.08,1.04,.98))
    band(a+.2,b+.2,c-.2,d-.2,zt+4.3,zt+5.5,'fretg');box(a-.3,b-.3,c+.3,d+.3,zt+6.2,zt+7.3,'stone',(1.12,1.08,1.02));band(a-.36,b-.36,c+.36,d+.36,zt+6.25,zt+7.25,'fret')
    rim(a-.3,b-.3,c+.3,d+.3,zt+7.3,.7,.8,'stone',(1.12,1.1,1.04));box(a+.5,b+.5,c-.5,d-.5,zt+7.3,zt+7.4,'terra',(1.05,1,.95));merlons(a+.3,b+.3,c-.3,d-.3,zt+8,3.1,1,1.3,'stone')
    box(-2.6,b-.35,2.6,b+.5,zt,zt+4.3,'fretg' if 0 else 'red');box(-1.8,b-.45,1.8,b,zt,zt+3.6,'dark');add('plaster',[(-1.8,b-.5,zt+1.5),(1.8,b-.5,zt+1.5),(1.8,b-.5,zt+3.6),(-1.8,b-.5,zt+3.6)],[(0,1,2,3)])
    for x in(-7.4,-4.4,4.4,7.4):cyl(x,b-.9,zt,zt+4.6,.65,.55,'red' if abs(x)>5 else 'stone',8)
    # the sun stone, standing on the roof and leaning back so it reads from above
    box(-4.2,cy+.6,4.2,cy+5.4,zt+7.4,zt+9.6,'stone',(1.1,1.05,1));band(-4.25,cy+.55,4.25,cy+5.45,zt+8.2,zt+9.5,'fret');disc(0,cy+1.6,zt+13.2,6.6,.62,1.3)
    for i in range(12):
        an=i*math.pi/6;r=7.4;q=math.sin(.62);w=math.cos(.62);blob(math.sin(an)*r,cy+1.9+math.cos(an)*r*q,zt+13.2+math.cos(an)*r*w-.3,.62,'aw_gold',(1.5,1.2,.7))
    # the pattern in the paving round it
    for k,m,w in((29.3,'fret',1.3),(31.0,'fretg',1.3)):
        y0,y1=-80-k-4.5,-80+k-5
        for A,B,(nx,ny) in(((-k-w,y0),(k+w,y0),(0,-w)),((k+w,y1),(-k-w,y1),(0,w)),((k,y0),(k,y1),(w,0)),((-k,y1),(-k,y0),(-w,0))):
            l=math.dist(A,B);add(m,[(A[0]+nx,A[1]+ny,.07),(B[0]+nx,B[1]+ny,.07),B+(.07,),A+(.07,)],[(0,1,2,3)],(.95,.92,.88),uvs=[[(0,0),(l/2.6,0),(l/2.6,1),(0,1)]])
    crowd(6,-5,-122,5,-113);crowd(3,-4,-90,4,-86.5,zt)
# ---- the four quarters' own temples (names from the 3D city: Potters', Feather-workers', Stonemasons', Fishers') ----
def tiers(cx,cy,ss,H,mat,bands,col=(1,1,1),z=.7,lip='plaster',top=None):
    s=ss[0]+1.2;box(cx-s,cy-s,cx+s,cy+s,0,.7,'stone')
    for i,s in enumerate(ss):
        fr(cx-s,cy-s,cx+s,cy+s,z,z+H,.5,mat,col,top);q=s-.28;band(cx-q,cy-q,cx+q,cy+q,z+H-1.45,z+H,bands[i%len(bands)]);rim(cx-q-.02,cy-q-.02,cx+q+.02,cy+q+.02,z+H-.02,.4,.6,lip);z+=H
    n=int(z/.6);y0=cy-ss[0]-3.4;y1=cy-ss[-1]+.3
    for i in range(n):box(cx-2.6,y0+(y1-y0)*i/n,cx+2.6,y1,z*i/n,z*(i+1)/n,'stone',(1.12,1.08,1),shade=.65)
    for sg in(-1,1):
        x0,x1=sorted((cx+sg*2.6,cx+sg*3.6));add('red' if mat!='blue' else 'plaster',[(x0,y0-.4,0),(x1,y0-.4,0),(x1,y1,0),(x0,y1,0),(x0,y0-.4,1),(x1,y0-.4,1),(x1,y1,z+.6),(x0,y1,z+.6)],[(0,1,5,4),(1,2,6,5),(3,0,4,7),(4,5,6,7)])
    return z
def potters(cx,cy):
    z=tiers(cx,cy,[12,9.2,6.6],3.6,'terra',['fretc','fretg']);block(cx-4,cy-3,cx+4,cy+4,z,4.2,(1,.8,.62),False);band(cx-3.9,cy-2.9,cx+3.9,cy+3.9,z+3,z+4.2,'fretc');door(cx,cy-2.9,1.8,2.7,z)
    k=z+4.4   # the first pot of the year, giant
    for a,b,r0,r1,m in((0,.8,1.5,2.7,'terra'),(.8,1.7,2.7,3.2,'fretc'),(1.7,3,3.2,2.5,'terra'),(3,3.8,2.5,1.4,'terra'),(3.8,4.5,1.4,2.0,'fretg')):cyl(cx,cy+.5,k+a*1.15,k+b*1.15,r0,r1,m if m[:4]!='fret' else ('plaster' if m=='fretc' else 'red'),14,cap=False)
    cyl(cx,cy+.5,k+5,k+5.05,1.7,1.7,'dark',14)
    for sx in(-1,1):
        for i in range(3):pot(cx+sx*(10.6-i*2.7),cy-10.6+i*2.7,.7+3.6*(i+1),.75)
    x,y=cx+22,cy   # the yard: kilns, drying pots, a loom's cloth
    for a,b in((-3,8),(3,6),(-2,0)):blob(x+a,y+b,.8,2.4,'terra',(1,.95,.9),1);cyl(x+a,y+b,2.4,3.9,.7,.55,'terra',8);box(x+a-.6,y+b-2.6,x+a+.6,y+b-1.5,0,1.2,'dark')
    for i in range(5):
        for j in range(3):cyl(x-4+i*1.9,y-5-j*1.8,0,1.1,.35,.65,R.choice(['terra','terra','red','plaster']),8);
    crowd(4,x-5,y-4,x+5,y-2.5)
def plume(x,y,z,a,l,mat,col):   # one tall feather, leaning out
    c,s=math.cos(a),math.sin(a);w=.62;v=[(x-s*.15,y+c*.15,z),(x+s*.15,y-c*.15,z)]
    for t,o in((.45,.25),(.8,.6),(1,1.0)):v+=[(x+c*l*.5*o-s*w*(1.1-t*.6),y+s*l*.5*o+c*w*(1.1-t*.6),z+l*t),(x+c*l*.5*o+s*w*(1.1-t*.6),y+s*l*.5*o-c*w*(1.1-t*.6),z+l*t)]
    f=[(0,1,3,2),(2,3,5,4),(4,5,7,6)];add(mat,v,two(f),col)
def feathers(cx,cy):
    z=tiers(cx,cy,[12,9.2,6.6],3.5,'plaster',['fretg','fretb'],(1,.97,.9));cyl(cx,cy,z,z+3.6,3.9,3.7,'plaster',14);cyl(cx,cy,z+2.7,z+3.6,3.95,3.95,'teal',14,cap=False);door(cx,cy-3.7,1.7,2.5,z)
    cone(cx,cy,z+3.8,5.0,4.6,'thatch',14)
    C=[('teal',(1.2,1.5,1.4)),('red',(1.3,1,1)),('aw_gold',(1.3,1.2,.8)),('leaf',(1.2,1.6,1)),('blue',(.8,1.2,1.8))]
    for i in range(14):m,c=C[i%5];plume(cx+math.cos(i*.449)*.35,cy+math.sin(i*.449)*.35,z+7.6,i*.449,4.6,m,c)
    for i,q in enumerate((11.2,8.4)):
        for sx in(-1,1):
            for sy in(-1,1):
                for k in range(5):m,c=C[k];plume(cx+sx*q,cy+sy*q,.7+3.5*(i+1),k*1.257,3.0,m,c)
    x,y=cx+22,cy
    for j in range(3):   # racks of plumes, and tall banners
        yy=y-7+j*6;box(x-4.5,yy-.1,x+4.5,yy+.1,2.3,2.55,'wood')
        for a in(-4.4,4.4):cyl(x+a,yy,0,2.8,.14,.14,'wood',5)
        for i in range(9):m,c=C[(i+j)%5];plume(x-4+i,yy,2.4,1.57,2.4,m,c)
    for a in(-6,6):banner(x+a,y+9,0,8,2.2,5)
    crowd(5,x-4,y-9,x+4,y+4)
def masons(cx,cy):
    z=tiers(cx,cy,[12.4,10,7.6,5.4],3.1,'darkstone',['fret'],(.82,.8,.8),lip='stone')
    for x in(-3.6,-1.2,1.2,3.6):   # an open pillared shrine
        for y in(-3.4,3.4):box(cx+x-.45,cy+y-.45,cx+x+.45,cy+y+.45,z,z+4,'stone')
    box(cx-4.6,cy-4.4,cx+4.6,cy+4.4,z+4,z+5.2,'stone');band(cx-4.65,cy-4.45,cx+4.65,cy+4.45,z+4.05,z+5.15,'fret');zz=z+5.2
    # a great carved jaguar head on top: flat brow, square muzzle, open jaw, rosettes
    J=(1.15,.88,.5);y=cy+.4
    ell(cx,y+.6,zz+2.7,3.3,2.7,2.3,'roof',J);ell(cx,y-1.9,zz+2.55,1.75,1.7,1.0,'roof',(1.35,1.1,.75))
    ell(cx,y-1.7,zz+.75,1.45,1.6,.55,'roof',J);box(cx-1.05,y-3.0,cx+1.05,y-.6,zz+1.15,zz+1.3,'red',(1.3,.9,.9))
    for sg in(-1,1):
        ell(cx+sg*2.35,y+1.2,zz+4.75,.8,.55,.8,'roof',J);ell(cx+sg*2.3,y+.75,zz+4.75,.42,.3,.45,'red')
        ell(cx+sg*1.3,y-1.45,zz+3.75,.55,.45,.38,'teal',(1.6,1.8,1.6));ell(cx+sg*1.3,y-1.85,zz+3.75,.18,.15,.3,'dark',(.3,.3,.3))
        box(cx+sg*.95-.2,y-3.35,cx+sg*.95+.2,y-2.95,zz+.95,zz+2.0,'white')
        for a,b,c,r in((2.75,-.6,3.1,.42),(3.05,.5,2.4,.45),(2.5,.2,4.05,.4),(1.35,-.7,4.62,.36),(.55,.3,4.98,.36),(1.7,.9,4.75,.34),(2.2,-1.35,2.7,.3)):ell(cx+sg*a,y+b,zz+c,r,r,r*.8,'dark',(1.6,1.0,.7))
    ell(cx,y-3.5,zz+2.95,.62,.35,.38,'dark',(.6,.5,.5))
    x,y=cx-22,cy   # the yard: cut blocks, a sun stone half carved, a standing figure
    for i in range(9):a,b=x-5+(i%3)*2.6,y+4+(i//3)*2.4;box(a,b,a+2,b+1.7,0,R.choice([1.2,1.2,2.4]),'stone',R.choice([(1,1,1),(.9,.88,.86),(1.1,1.08,1.04)]))
    cyl(x+1,y-4,0,1.1,4.1,4.1,'stone',24);flat_disc(x+1,y-4,1.13,3.9)
    box(x+3.6,y+4.5,x+6,y+6.7,0,1,'stone');box(x+4,y+4.8,x+5.6,y+6.3,1,4.6,'darkstone');blob(x+4.8,y+5.4,5.4,1.1,'darkstone');box(x+3.7,y+4.9,x+5.9,y+6,6,6.6,'red');crowd(4,x-5,y-9,x+5,y+2)
def fishers(cx,cy):   # round tiers, the only round temple
    cyl(cx,cy,0,.7,13,13,'stone',24);z=.7
    for i,r in enumerate((12,9.3,6.7)):
        cyl(cx,cy,z,z+3.5,r,r-.5,'blue',24,shade=.7);cyl(cx,cy,z+2.5,z+3.6,r-.25,r-.25,'plaster',24,cap=False);cyl(cx,cy,z+2.8,z+3.3,r-.2,r-.2,'teal',24,cap=False)
        cyl(cx,cy,z+3.5,z+3.56,r-.6,r-.6,'stone',24,(.9,1.05,1));
        for k in range(16):
            a=k*math.pi/8+.2
            if abs(math.sin(a)+1)>.25:blob(cx+math.cos(a)*(r-.7),cy+math.sin(a)*(r-.7),z+3.9,.5,'white')
        z+=3.5
    n=17
    for i in range(n):box(cx-2.4,cy-15+(9.2)*i/n,cx+2.4,cy-5.6,z*i/n,z*(i+1)/n,'stone',(1.12,1.1,1.05),shade=.65)
    cyl(cx,cy,z,z+3.8,3.9,3.7,'plaster',16);door(cx,cy-3.7,1.7,2.5,z);cyl(cx,cy,z+2.8,z+3.8,3.95,3.95,'teal',16,cap=False)
    cone(cx,cy,z+4,5.1,6.2,'blue',16,(.75,1.05,1.25));cyl(cx,cy,z+6,z+6.5,3.55,3.3,'white',16,cap=False);cyl(cx,cy,z+8,z+8.4,1.95,1.7,'white',16,cap=False)
    # a leaping fish at the point
    b=[(0,.15),(.7,.75),(1.7,.95),(2.7,.55),(3.3,.18)];zz=z+10
    for (h,r),(h2,r2) in zip(b,b[1:]):cyl(cx+math.sin(h)*.5,cy,zz+h,zz+h2,r,r2,'aw_gold',8,(1.4,1.2,.8),cap=False)
    add('aw_gold',[(cx+.2,cy,zz+3.1),(cx-1.1,cy,zz+4.6),(cx+1.6,cy,zz+4.6)],two([(0,1,2)]),(1.4,1.2,.8))
    x,y=cx-22,cy   # nets drying, canoes hauled out, baskets of fish
    for j in range(2):
        yy=y+3+j*5
        for a in(-5,0,5):cyl(x+a,yy,0,3.4,.15,.12,'wood',5)
        for i in range(11):add('thatch',[(x-5+i,yy-.05,.3),(x-4.9+i,yy-.05,.3),(x-4.9+i,yy,3.1),(x-5+i,yy,3.1)],[(0,1,2,3)])
        for i in range(5):add('thatch',[(x-5,yy-.06,.5+i*.6),(x+5,yy-.06,.5+i*.6),(x+5,yy-.06,.6+i*.6),(x-5,yy-.06,.6+i*.6)],[(0,1,2,3)])
    for i in range(3):canoe(x-4+i*4,y-6,1.57,4)
    crowd(4,x-5,y-1,x+5,y+2)
# ---- places of their own ----
def ballcourt():   # the great tlachtli beside the temple
    x0,x1,y0,y1=34.5,55,-105,-59;xm=(x0+x1)/2
    box(x0,y0,x1,y1,0,.12,'plaster',(.98,.93,.84))
    for sg in(-1,1):
        a,b=sorted((xm+sg*4.2,xm+sg*10.2));ya,yb=y0+8,y1-8
        inner=xm+sg*4.2;mid=xm+sg*6.6;out=xm+sg*10.2;V=[(inner,ya,1.2),(mid,ya,3.0),(mid,yb,3.0),(inner,yb,1.2)]
        box(a,ya,b,yb,0,1.2,'stone');c1,c2=sorted((mid,out));box(c1,ya,c2,yb,1.2,3.0,'stone');add('red',V if sg>0 else V[::-1],[(0,1,2,3)],(1,.95,.9))
        for i in range(3):d1,d2=sorted((mid+sg*(i*1.2),out));box(d1,ya,d2,yb,3+i*.8,3.8+i*.8,'stone',(1.1,1.06,1))
        band(c1-.02,ya-.02,c2+.02,yb+.02,1.9,2.9,'fretg');disc(inner+sg*1.4,(ya+yb)/2-.6,4.2,1.1,.1,.4)
        for i in range(12):person(mid+sg*R.choice([.7,1.9,3.0]),R.uniform(ya+1,yb-1),3.8+0*i)
        for y in(ya,yb):banner(out-sg*.8,y,0,8,1.8,4)
    for e in(y0,y1-1):box(x0,e,x1,e+1,0,1.6,'stone')
    for x in(x0,x1-1):box(x,y0+1,x+1,y0+7,0,1.6,'stone');box(x,y1-7,x+1,y1-1,0,1.6,'stone')
    blob(xm+1,-80,.6,.5,'dark');person(xm-1.5,-84);person(xm+1.5,-77)
def dome(x,y,z,r,mat,col=(1,1,1),n=16):
    p=[(r*math.cos(a),r*.8*math.sin(a)) for a in(0,.4,.8,1.2,1.5)]
    for (r0,h0),(r1,h1) in zip(p,p[1:]):cyl(x,y,z+h0,z+h1,r0,r1,mat,n,col,cap=False,shade=.93)
def baths():   # the Great Bathhouse: white halls with sweat-bath domes round a pool
    x0,x1,y0,y1=20,52,-141.5,-126.5
    box(x0,y0,x1,y1,0,.6,'white')
    for a,b in((x0,x0+9),(x1-9,x1)):
        fr(a,y0+.5,b,y1-.5,.6,5.6,.15,'white',(1,1,1));band(a+.02,y0+.52,b-.02,y1-.52,4.4,5.6,'fretb')
        for y in(y0+4.2,y1-4.2):dome((a+b)/2,y,5.6,2.9,'white',(1.05,1.05,1.05));cyl((a+b)/2,y,7.8,8.3,.5,.5,'teal',8)
    box(x0+10,y0+3,x1-10,y1-3,.6,1.4,'white');box(x0+10.8,y0+3.8,x1-10.8,y1-3.8,1.4,1.45,'teal',(1.3,1.6,1.7))
    for i in range(5):cyl(x0+10+i*3,y1-1.2,.6,4.6,.4,.36,'white',8)
    box(x0+9,y1-2.2,x1-9,y1-.2,4.6,5.3,'teal');
    for x in(x0+11,x1-11):pot(x,y0+1.8,.6,.7)
    person(34,-133,.9);person(38,-135,.9)
def star_tower(cx,cy):   # Ishan's star platform
    box(cx-7,cy-6.5,cx+7,cy+6.5,0,2.2,'stone');rim(cx-7,cy-6.5,cx+7,cy+6.5,2.2,.6,.5,'stone');cyl(cx,cy,2.2,9,4.6,4.0,'stone',18);cyl(cx,cy,7.4,8.7,4.25,4.12,'blue',18,cap=False);cyl(cx,cy,9,9.5,4.7,4.7,'plaster',18);dome(cx,cy,9.5,4.1,'blue',(.5,.75,1.3),18)
    for i in range(22):
        a=R.random()*6.28;t=R.uniform(.25,1.3);blob(cx+math.cos(a)*4.12*math.cos(t),cy+math.sin(a)*4.12*math.cos(t),9.5+4.1*.8*math.sin(t),.2,'aw_gold',(1.8,1.5,.9))
    door(cx,cy-4.4,1.6,2.6,2.2)
def archive(x0,y0,x1,y1):   # Elden's archive: a long blue-banded house with a pillared porch
    fr(x0,y0+3,x1,y1,0,6.4,.2,'plaster',(1,.98,.93),'roof');band(x0+.05,y0+3.05,x1-.05,y1-.05,5.2,6.4,'fretb');rim(x0,y0+3,x1,y1,6.4,.8,.6,'blue')
    box(x0,y0,x1,y0+3.4,4.3,5.0,'blue')
    for i in range(9):box(x0+.6+i*(x1-x0-2)/8,y0+.2,x0+1.4+i*(x1-x0-2)/8,y0+1,0,4.3,'plaster')
    fr(x0+8,y0+5,x1-8,y1-.8,6.4,10.6,.2,'plaster',(1,.98,.93),'roof');band(x0+8.1,y0+5.1,x1-8.1,y1-.9,9.5,10.6,'fretb');rim(x0+8,y0+5,x1-8,y1-.8,10.6,.7,.5,'blue')
    door((x0+x1)/2,y0+3,2.2,3.2)
def tavern(x0,y0,x1,y1):   # a big thatched hall, tables outside
    fr(x0+1,y0+2.5,x1-1,y1,0,4.2,.1,'terra',(1.1,1,.95));door((x0+x1)/2,y0+2.5,2.4,3)
    ym=(y0+2+y1)/2;v=[(x0,y0+1.4,3.8),(x1,y0+1.4,3.8),(x1,y1+.8,3.8),(x0,y1+.8,3.8),(x0+4,ym,9.4),(x1-4,ym,9.4)];add('thatch',v,[(0,1,5,4),(1,2,5),(2,3,4,5),(3,0,4)]);box(x0+3.6,ym-.5,x1-3.6,ym+.5,9.1,9.8,'red')
    for i in range(4):cyl(x0+4+i*6,y0-1,0,.9,1.0,1.1,'wood',8);person(x0+5.4+i*6,y0-.8);person(x0+2.7+i*6,y0-1.3)
def thatched(cx,cy):
    s=R.uniform(4.6,5.2);col=R.choice(WALLS);fr(cx-s,cy-s*.85,cx+s,cy+s*.85,0,3.8,.12,'plaster',col);box(cx-s-.02,cy-s*.85-.02,cx+s+.02,cy+s*.85+.02,0,.8,'red');door(cx,cy-s*.85+.05,1.7,2.7,frame='red')
    e=s+.9;f=s*.85+.9;add('thatch',[(cx-e,cy-f,3.4),(cx+e,cy-f,3.4),(cx+e,cy+f,3.4),(cx-e,cy+f,3.4),(cx-e*.35,cy,7.6),(cx+e*.35,cy,7.6)],[(0,1,5,4),(1,2,5),(2,3,4,5),(3,0,4)]);box(cx-e*.38,cy-.25,cx+e*.38,cy+.25,7.4,7.9,'wood')
def garden_house(cx,cy):
    s=5.2;col=R.choice(WALLS);h=R.uniform(4.6,5.8);block(cx-s,cy-s,cx+s,cy+s,0,h,col,True);door(cx+1.5,cy-s+.1,1.7,2.9,frame='red')
    for i in range(3):
        box(cx-s+1.2,cy-3.4+i*2.6,cx+s-1.2,cy-2+i*2.6,h,h+.5,'wood')
        for k in range(5):blob(cx-s+2.1+k*1.6,cy-2.7+i*2.6,h+.9,.75,col=(1,R.uniform(1,1.3),.8))
def palace():
    P=(-45,35,45,103)
    for x0,y0,x1,y1 in((-46,34,-9,36.5),(9,34,46,36.5),(-46,101.5,46,104),(-46,36.5,-43.5,101.5),(43.5,36.5,46,101.5)):
        box(x0,y0,x1,y1,0,4.4,'plaster',(1,.95,.86));box(x0-.2,y0-.2,x1+.2,y1+.2,3.5,4.1,'red');box(x0-.2,y0-.2,x1+.2,y1+.2,4.4,4.9,'stone')
    for x in range(-44,45,4):
        if abs(x)>10:box(x-.7,34.2,x+.7,36,4.9,5.9,'stone')
        box(x-.7,102,x+.7,103.8,4.9,5.9,'stone')
    for x,y in((-45,35),(45,35),(-45,103),(45,103)):
        fr(x-3,y-3,x+3,y+3,0,8.5,.4,'stone');merlons(x-2.4,y-2.4,x+2.4,y+2.4,8.5,2.4,1,1.2)
    for sg in(-1,1):fr(sg*9-2.2,32.6,sg*9+2.2,37.6,0,8,.3,'stone');box(sg*9-2.4,32.4,sg*9+2.4,37.8,7,8.4,'red');blob(sg*9,35,9.3,1.1,'aw_gold',(1.5,1.2,.7))
    # the great hall
    for i in range(4):box(-24+i*.9,45.6+i*.9,24-i*.9,68-i*.5,i*.55,(i+1)*.55,'stone',(1.06,1.04,1))
    z=2.2;fr(-19,53,19,65,z,z+6,.2,'plaster')
    for i in range(11):
        x=-19+i*3.8;box(x-.65,49.8,x+.65,51.1,z,z+5.5,'plaster',(1.03,1.02,1));box(x-.95,49.5,x+.95,51.4,z,z+.7,'red');box(x-.95,49.5,x+.95,51.4,z+4.9,z+5.6,'red')
    for i in range(5):door(-15+i*7.5,53.1,2.6,3.7,z)
    box(-20.8,48.9,20.8,66,z+5.6,z+7.6,'stone');band(-20.9,48.8,20.9,66.1,z+5.8,z+7.5)
    fr(-20,49.7,20,65.2,z+7.6,z+8.5,.8,'red');rim(-20.8,48.9,20.8,66,z+7.6,1.0,.7,'stone');merlons(-20.2,49.4,20.2,65.4,z+8.5,3.6,1.1,1.4)
    cyl(-32,78,0,1,8.2,8.2,'stone',22);cyl(-32,78,1,5.6,6.9,6.7,'plaster',22);cyl(-32,78,4.3,5.6,6.95,6.9,'red',22,cap=False);cyl(-32,78,5.6,6.2,7.5,7.5,'stone',22);dome(-32,78,6.2,6.9,'red',n=22);dome(-32,78,8.1,5.3,'leaf',(1,1.3,1.2),22);blob(-32,78,12.9,.8,'aw_gold',(1.5,1.2,.7));door(-32,71.2,2.4,3.2,1)
    box(-15,69.5,12,77.5,0,.6,'stone');box(-14,70.5,11,76.5,.6,.65,'teal',(1.2,1.5,1.6))
    for a in(-39,-26):pot(a,72.8,0,.8)
    # the House of Birds: posts, a net roof, bright birds
    for x in range(16,31,2):
        for y in(72,80):cyl(x,y,0,4.4,.14,.14,'wood',5)
    box(15.6,71.6,30.4,72.1,4.3,4.7,'wood');box(15.6,79.9,30.4,80.4,4.3,4.7,'wood')
    for x in range(16,31,2):box(x-.12,72,x+.12,80,4.35,4.6,'wood')
    for i in range(10):blob(R.uniform(17,29),R.uniform(73,79),R.uniform(1,3.6),.4,R.choice(['red','teal','aw_gold']),(1.4,1.3,1.2))
    for i in range(16):tree(-37+i*5,90+R.uniform(-3,6),R.uniform(2.3,3.6))
    tree(-37,45,3.6);tree(37,45,3.6);tree(36,62,3)
def cloth(x0,y0,x1,y1,z,sag,mat):
    n=6;v=[];u=[]
    for j in range(n+1):
        for i in range(n+1):
            a,b=i/n,j/n;v.append((x0+(x1-x0)*a,y0+(y1-y0)*b,z+.9*b-sag*4*a*(1-a)*.7-sag*2*b*(1-b)))
    f=[(j*(n+1)+i,j*(n+1)+i+1,(j+1)*(n+1)+i+1,(j+1)*(n+1)+i) for j in range(n) for i in range(n)]
    add(mat,v,f,uvs=[[(v[k][0]/4,v[k][1]/4) for k in q] for q in f])
    w=[(x0+(x1-x0)*i/n,y0,z-sag*4*(i/n)*(1-i/n)*.7) for i in range(n+1)]
    add(mat,w+[(a,b-.05,c-.8-(.25 if i%2 else 0)) for i,(a,b,c) in enumerate(w)],[(n+1+i,n+2+i,i+1,i) for i in range(n)],(.85,.85,.85))
def market():
    c=0;aw=['aw_red','aw_gold','aw_teal']
    for r,y in enumerate((19.8,11.8,4.2,-3.7,-11.5,-19.2,-27.2)):
        for k,x in enumerate((25,33.5,41.8)):
            m=aw[(k-r)%3] if (r,k)!=(3,0) else 'aw_red'
            if (r,k) in((3,0),(3,1),(5,1)):   # a mat with goods
                for i in range(7):cyl(x+R.uniform(-2.6,2.6),y+R.uniform(-1.8,1.8),.05,R.uniform(.6,1.1),.35,.45,R.choice(['darkstone','stone','thatch','red']),7)
                continue
            w,d=3.7,2.9
            for a,b,h in((-w,-d,3.4),(w,-d,3.4),(-w,d,4.3),(w,d,4.3)):cyl(x+a,y+b,0,h+.3,.15,.12,'wood',5)
            cloth(x-w-.2,y-d-.3,x+w+.2,y+d+.2,3.5,.35,m)
            box(x-w+.4,y-d+.1,x+w-.4,y-d+1.5,0,1.15,'wood')
            for i in range(6):blob(x-w+1+i*1.1,y-d+.7,1.4,.36,R.choice(['red','aw_gold','leaf','darkstone','aw_teal']),(1.3,1.2,1))
            for i in range(2):cyl(x+R.uniform(-2.6,2.6),y-d-1,0,.9,.4,.55,'thatch',8)
def places():
    # the clinic, the forge, the school
    block(47.5,9.5,56.5,19,0,5,(1,1,1),True);door(52,9.6,1.8,2.9,frame='red')
    for i in range(4):pot(48.6+i*2.1,8.2,0,.55,i%2==0)
    for i in range(5):blob(49+i*1.5,18,6.1,.6,col=(1,1.1,.8))
    fr(47.5,-31.5,56.5,-24.5,0,4.6,.2,'darkstone',(1.1,1.05,1),'roof');box(48.5,-31.8,53,-31.2,0,3,'dark');cyl(54.3,-27,4,10.5,1.7,1.1,'darkstone',10);cyl(54.3,-27,10.5,10.9,1.4,1.4,'red',10)
    add('thatch',[(47,-35,3.2),(54,-35,3.2),(54,-31,4.9),(47,-31,4.9)],[(0,1,2,3)]);cyl(47.4,-34.7,0,3.3,.16,.16,'wood',5);cyl(53.6,-34.7,0,3.3,.16,.16,'wood',5)
    blob(50.5,-33.4,.9,.7,'aw_gold',(2.2,1.1,.4))
    x0,y0,x1,y1=-68,-76,-46,-58;h=5
    box(x0-.6,y0-.6,x1+.6,y1+.6,0,.7,'stone')
    for a in((x0,y0,-60,y0+5),(-54,y0,x1,y0+5),(x0,y1-5,x1,y1),(x0,y0+5,x0+5,y1-5),(x1-5,y0+5,x1,y1-5)):fr(*a,.7,h+.7,0,'plaster',(1,1,1),'roof')
    band(x0-.05,y0-.05,-59.95,y0+5.05,h-.4,h+.7);band(-54.05,y0-.05,x1+.05,y0+5.05,h-.4,h+.7);band(x0-.05,y1-5.05,x1+.05,y1+.05,h-.4,h+.7)
    for a in((x0,y0+.6,x0+.6,y1-.6),(x1-.6,y0+.6,x1,y1-.6),(x0,y1-.6,x1,y1),(x0,y0,-60,y0+.6),(-54,y0,x1,y0+.6)):box(*a,h+.7,h+1.4,'plaster')
    tree(-57,-67,3.2)
    # the square's fountain, and benches
    cyl(0,-2,0,1.3,7.4,7.4,'stone',24);cyl(0,-2,1.32,1.36,6.5,6.5,'teal',24,(1.2,1.5,1.6));band(-1.6,-3.6,1.6,-.4,1.3,2.6);box(-1.6,-3.6,1.6,-.4,1.2,2.62,'stone');cyl(0,-2,2.6,4,.7,.5,'stone',8);cyl(0,-2,4,4.5,2,2,'stone',14);flat_disc(0,-2,4.53,1.9)
    for k,m in((14.5,'fret'),):
        for e in range(8):
            a0,a1=(e+.5)*math.pi/4,(e+1.5)*math.pi/4;A=(math.cos(a0)*k,-2+math.sin(a0)*k*1.25);B=(math.cos(a1)*k,-2+math.sin(a1)*k*1.25);A2=(A[0]*.91,-2+(A[1]+2)*.91);B2=(B[0]*.91,-2+(B[1]+2)*.91);add(m,[A+(.07,),B+(.07,),B2+(.07,),A2+(.07,)],[(0,1,2,3)],(.95,.92,.88),uvs=[[(0,0),(5,0),(5,1),(0,1)]])
    for x in(-20,20):
        for y in(-29,30):banner(x*(1 if x<0 else .8),y,0,7,2,4.4)
    crowd(16,-14,-28,14,28);crowd(14,23,-31,45,24);crowd(8,-10,37,10,46)
    for x,y in((-57,-61),):pass
    for i in range(4):
        for k in range(2):box(-62.5+i*2.6,-74-k*2,-60.8+i*2.6,-73-k*2,.7,.76,R.choice(['aw_red','aw_teal','aw_gold'])) if False else None
    for i in range(6):person(-61+i*1.5,-73.5 if i%2 else -72.4,.7,.75)
    banner(-61.5,-77.2,0,7.5,2.4,5);banner(-52.5,-77.2,0,7.5,2.4,5);pass
    for i in range(5):cyl(48.4+i*1.8,11,5,5.05,.6,.6,'leaf',6)
    box(47.6,7.2,56.4,9.4,3.3,3.45,'leaf',(1.1,1.3,.9))
    for x in(-17,17):
        for y in(-24,-8,8,24):tree(x*(1 if x<0 else .94),y,2.5)
def bridge(x0,y0,x1,y1,alongx):
    n=6
    for i in range(n):
        t=(i+.5)/n;z=.35+1.3*math.sin(math.pi*t)
        if alongx:a=x0-1.5+(x1-x0+3)*i/n;box(a+.06,y0,a+(x1-x0+3)/n-.06,y1,z-.35,z,'wood',(1.35,1.2,1.0))
        else:a=y0-1.5+(y1-y0+3)*i/n;box(x0,a+.06,x1,a+(y1-y0+3)/n-.06,z-.35,z,'wood',(1.35,1.2,1.0))
    for e in(0,1):
        for i in range(n+1):
            t=i/n;z=1.3*math.sin(math.pi*t)
            if alongx:x,y=x0-1.5+(x1-x0+3)*t,(y0,y1)[e]
            else:x,y=(x0,x1)[e],y0-1.5+(y1-y0+3)*t
            box(x-.2,y-.2,x+.2,y+.2,0,z+1.5,'red')
def canals():
    q=lambda *a:box(*a,0,.75,'stone',(1.05,1.02,.96))
    for sx in(-61,61):
        for e in(-3.5,2.9):
            x=sx+e
            cuts=[(-126,-116),(-88,-82),(-21,-11) if sx<0 else (-15,-5),(66,72),(116,126)]+([(-78,-57)] if sx<0 else [])+([(-2,5)] if sx>0 and e<0 else [])
            y=-140
            for a,b in sorted(cuts)+[(148,148)]:
                while y<a:
                    n=min(a,y+12);q(x,y,x+.7,n);y=n
                y=b
    for sy in(-121,121):
        for e in(-3.5,2.9):
            y=sy+e;cuts=[(-96,-90),(-65,-57),(-9,9),(57,65),(86,92)];x=-134
            for a,b in cuts+[(134,134)]:
                while x<a:
                    n=min(a,x+12);q(x,y,n,y+.7);x=n
                x=b
    for b in((-64,-20,-58,-12,1),(58,-14,64,-6,1),(-64,-87,-58,-83,1),(58,-87,64,-83,1),(-64,67,-58,71,1),(58,67,64,71,1),(-8,-124,8,-118,0),(-8,118,8,124,0),(-95,-124,-91,-118,0),(87,-124,91,-118,0),(-95,118,-91,124,0),(87,118,91,124,0)):bridge(*b)
def canoe(x,y,a,l=4.6):
    c,s=math.cos(a),math.sin(a);n=8;v=[]
    for i in range(n+1):
        t=i/n*2-1;w=1.15*(1-t*t)**.6 if abs(t)<1 else 0;z=.25+.75*t*t
        for px,pz in((-w,z+.75),(-w*.55,.15+.4*t*t),(w*.55,.15+.4*t*t),(w,z+.75)):v.append((x+c*t*l-s*px,y+s*t*l+c*px,pz))
    f=[]
    for i in range(n):
        for k in range(3):q=(i*4+k,i*4+k+1,i*4+k+5,i*4+k+4);f+=two([q])
    add('wood',v,[q[::-1] for q in f],(1.35,1.1,.9));blob(x-c*1.4,y-s*1.4,.9,.8,R.choice(['red','aw_gold','thatch','leaf']),flat=.6)
def walls():
    def seg(x0,y0,x1,y1):
        box(x0,y0,x1,y1,0,7,'stone');box(x0-.3,y0-.3,x1+.3,y1+.3,5.6,6.4,'red')
        L=(x1-x0) if x1-x0>y1-y0 else (y1-y0);n=int(L/3)
        for i in range(n+1):
            t=i/n;x=x0+1+(x1-x0-2)*t;y=y0+1+(y1-y0-2)*t;box(x-.8,y-.8,x+.8,y+.8,7,8.3,'stone')
    seg(-142,-148,-10,-144.5);seg(10,-148,142,-144.5);seg(-142,152.5,-10,156);seg(10,152.5,142,156)
    seg(-142,-144,-138.5,-24);seg(-142,-8,-138.5,152);seg(138.5,-144,142,-18);seg(138.5,-2,142,152)
    def tower(x,y,s=4.6,h=12):
        fr(x-s,y-s,x+s,y+s,0,h,.7,'stone');band(x-s+.55,y-s+.55,x+s-.55,y+s-.55,h-1.7,h);merlons(x-s+1,y-s+1,x+s-1,y+s-1,h,3,1.2,1.5)
        for a in(-1.7,1.7):
            for b in(-1.7,1.7):cyl(x+a,y+b,h,h+3,.16,.16,'wood',5)
        v=[(x-3,y-3,h+2.8),(x+3,y-3,h+2.8),(x+3,y+3,h+2.8),(x-3,y+3,h+2.8),(x,y,h+5.4)];add('thatch',v,[(0,1,4),(1,2,4),(2,3,4),(3,0,4)])
    for x in(-140,140):
        for y in(-146,-85,60,107,154):tower(x,y)
    for x in(-100,-48,48,100):tower(x,-146);tower(x,154)
    for y in(-26,-6):tower(-140,y,3.6,10)
    for y in(-20,0):tower(140,y,3.6,10)
    for y in(-146,154):
        for sg in(-1,1):fr(sg*11.5-3.6,y-4.5,sg*11.5+3.6,y+4.5,0,12,.5,'stone')
        box(-12,y-3.6,12,y+3.6,8.6,12.6,'stone');band(-12.1,y-3.7,12.1,y+3.7,10.4,12.3);merlons(-14,y-3.6,14,y+3.6,12.6,2.8,1.1,1.5);blob(0,y-3.8,10.6,1.2,'aw_gold',(1.5,1.2,.7),1)
def anchored(f,at):
    def g(*a,**k):
        global ANCHOR
        own=ANCHOR is None
        if own:ANCHOR=at(*a)
        try:return f(*a,**k)
        finally:
            if own:ANCHOR=None
    return g
_xy=lambda x,y,*r:(x,y)
for _n in('house','thatched','garden_house','tree','willow','palm','person','canoe','maguey','banner','brazier','pot','blob','potters','feathers','masons','fishers','star_tower'):globals()[_n]=anchored(globals()[_n],_xy)
for _n,_p in(('temple',(0,-80)),('baths',(36,-134)),('ballcourt',(44.7,-82))):globals()[_n]=anchored(globals()[_n],lambda *a,_p=_p:_p)
for _n in('archive','tavern','block'):globals()[_n]=anchored(globals()[_n],lambda a,b,c=0,d=0,*r:((a+c)/2,(b+d)/2))
globals()['door']=anchored(door,_xy)
KEEP=[]   # mission stones (x,y): loose things stay clear of them
def clear(x,y,d=5.5):return all(math.dist((x,y),k)>d for k in KEEP)
def build(blocks):
    temple();palace();market();places();canals();walls();ballcourt();baths();star_tower(124,133)
    archive(90,-56.5,117,-43.5);tavern(-50.5,-10,-24,16) if False else tavern(-51,3.5,-25.5,17)
    Q=[(-121,-99,1,potters),(-121,97,1,feathers),(117,-99,-1,masons),(117,97,-1,fishers)]
    for x,y,e,f in Q:
        a,b=sorted((x+e*13.2,x+e*29.6));box(a,y-13,b,y+13,0,.1,'stone',(1.04,1.0,.9));box(x-13.6,y-13.6,x+13.6,y+13.6,0,.08,'stone',(1.04,1,.9));f(x,y)
        if y>0:
            box(x-13.6,y-28,x+13.6,y-13.7,0,.08,'stone',(1.04,1,.9));band(x-4.5,y-25,x+4.5,y-19,0,.9,'fretg');box(x-4.4,y-24.9,x+4.4,y-19.1,0,.85,'leaf',(1,1.1,.8))
            for k in range(7):blob(x-3.6+k*1.2,y-22+R.uniform(-1.6,1.6),1.2,.6,R.choice(['red','aw_gold','leaf']),(1.4,1.2,1))
            palm(x-10,y-22,6.5);palm(x+10,y-22,7.2);crowd(4,x-9,y-19,x+9,y-15.5)
    shut=[(x-13.5,y-22,x+13.5,y+13.5) for x,y,e,f in Q]+[tuple(sorted((x+e*13.5,x+e*30)))[:1]+(y-13.5,)+tuple(sorted((x+e*13.5,x+e*30)))[1:]+(y+13.5,) for x,y,e,f in Q]
    shut+=[(90,-57,117,-43),(-52,2,-25,18),(18,-143,54,-125),(116,125,132,141),(34,-106,56,-58)]
    for x,z in blocks:
        cx,cy=x+6,z+6
        if 45<cx<58 and -36<cy<22:continue
        if any(a<cx<c and b<cy<d for a,b,c,d in shut):continue
        k=R.random()
        (thatched if k<.16 else garden_house if k<.3 else house)(cx,cy)
        if R.random()<.35:person(cx+R.uniform(-5,5),cy-6.6)
        if R.random()<.12:maguey(cx+6.7,cy+R.uniform(-4,4),1.1)
    for x,y in((-30,-20),(-40,-28),(-52,-22),(26,-44),(40,-48),(-26,-46),(52,-52),(-46,24),(-30,26),(74,-10),(96,-12),(120,-14),(-74,-14),(-100,-16),(-126,-12),(72,8),(-72,4)):(palm if R.random()<.5 else tree)(x,y+R.uniform(-2,2),*([R.uniform(6,8)] if 0 else [])) if False else None if not clear(x,y,7) else (palm(x,y,R.uniform(6,8)) if R.random()<.55 else tree(x,y,R.uniform(2.4,3.4)))
    crowd(14,-132,-19,-68,-13);crowd(12,68,-13,134,-7);crowd(8,-6,-60,6,-36);crowd(6,-6,106,6,116)
    for a,b in((-122,-14),(-86,-18),(82,-6),(112,-13)):
        for i in range(5):cyl(a+R.uniform(-2,2),b+R.uniform(-1.5,1.5),0,.9,.45,.6,R.choice(['thatch','terra']),7)
    for i in range(8):willow(151 if i%2==0 else 199,-84+i*22,5)
    for i in range(22):
        x=-262+R.random()*46;y=-172+i*16+R.random()*6
        if abs(y+10)<52 or abs(y-34)<18:continue
        tree(x,y,R.uniform(4,6.5))
    for x,y in((-151,-42),(-176,-14)):tree(x,y,5)
    for a in((-61,30,1.57),(61,40,1.6),(-61,-45,1.5),(61,-55,1.6),(-61,95,1.57),(30,-121,0),(-35,-121,.05),(100,121,0),(-190,60,.6),(-185,-90,-.5),(170,100,.4),(75,176,.3),(-80,-172,.2),(61,-105,1.57),(51,1.5,0)):canoe(*a)
    return M
