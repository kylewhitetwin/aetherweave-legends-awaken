import sys,math,time;sys.path.insert(0,'/tmp/wm')
import bpy;bpy.ops.wm.read_factory_settings(use_empty=True)
import world3 as w,city,numpy as np
from mathutils import Vector,Euler,noise
from PIL import Image,ImageDraw,ImageFilter
sc=bpy.context.scene;D=bpy.data
import random as _r;R0=_r.Random(3)
def mat(n,img=None,col=(.8,.8,.8),rough=.85,spec=.15,metal=0,vc=False,emit=0,bump=0,scale=8,var=.25):
    m=D.materials.new(n);m.use_nodes=True;t=m.node_tree;b=t.nodes['Principled BSDF'];b.inputs['Roughness'].default_value=rough;b.inputs['Specular IOR Level'].default_value=spec;b.inputs['Metallic'].default_value=metal;L=t.links.new
    if img:
        i=t.nodes.new('ShaderNodeTexImage');i.image=D.images.load(img);o=i.outputs[0]
        if vc:
            a=t.nodes.new('ShaderNodeVertexColor');a.layer_name='c';x=t.nodes.new('ShaderNodeMix');x.data_type='RGBA';x.blend_type='MULTIPLY';x.inputs[0].default_value=1;L(o,x.inputs[6]);L(a.outputs[0],x.inputs[7]);o=x.outputs[2]
        L(o,b.inputs['Base Color'])
        if emit:L(o,b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value=emit
    elif vc:
        a=t.nodes.new('ShaderNodeVertexColor');a.layer_name='c';L(a.outputs[0],b.inputs['Base Color'])
        if emit:
            q=t.nodes.new('ShaderNodeVertexColor');q.layer_name='e';L(q.outputs[0],b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value=emit
    else:
        b.inputs['Base Color'].default_value=(*col,1)
        if emit:b.inputs['Emission Color'].default_value=(*col,1);b.inputs['Emission Strength'].default_value=emit
        elif bump:
            g=t.nodes.new('ShaderNodeTexNoise');g.inputs['Scale'].default_value=scale;g.inputs['Detail'].default_value=8;c=t.nodes.new('ShaderNodeMix');c.data_type='RGBA';c.inputs[6].default_value=(*[k*(1-var) for k in col],1);c.inputs[7].default_value=(*[min(1,k*(1+var)) for k in col],1);u=t.nodes.new('ShaderNodeTexCoord');L(u.outputs['Object'],g.inputs['Vector']);L(g.outputs[0],c.inputs[0]);L(c.outputs[2],b.inputs['Base Color']);p=t.nodes.new('ShaderNodeBump');p.inputs['Strength'].default_value=bump;L(g.outputs[0],p.inputs['Height']);L(p.outputs[0],b.inputs['Normal'])
    return m
def obj(n,V,F,m,uv=None,smooth=False,cols=None):
    me=D.meshes.new(n);me.from_pydata(V,[],F)
    if uv:u=me.uv_layers.new(name='u');u.data.foreach_set('uv',[k for q in uv for k in q])
    for nm,c in (cols or {}).items():a=me.color_attributes.new(nm,'FLOAT_COLOR','CORNER' if len(c)!=len(V) else 'POINT');a.data.foreach_set('color',[k for q in c for k in q])
    if smooth:me.polygons.foreach_set('use_smooth',[True]*len(F))
    me.materials.append(m);o=D.objects.new(n,me);sc.collection.objects.link(o);return o
def volmat():
    m=mat('vol',vc=True,emit=1.2,rough=.95);t=m.node_tree;g=t.nodes.new('ShaderNodeTexNoise');g.inputs['Scale'].default_value=9;g.inputs['Detail'].default_value=9;p=t.nodes.new('ShaderNodeBump');p.inputs['Strength'].default_value=.9;p.inputs['Distance'].default_value=.08;u=t.nodes.new('ShaderNodeTexCoord');L=t.links.new;L(u.outputs['Object'],g.inputs['Vector']);L(g.outputs[0],p.inputs['Height']);L(p.outputs[0],t.nodes['Principled BSDF'].inputs['Normal']);return m
tr=0
for n,(V,F,U,C,_) in city.M.items():obj(n,V,F,mat(n,'/tmp/cm/tex/%s.png'%n,vc=True),U,n=='leaf',{'c':C});tr+=sum(len(f)-2 for f in F)
print('TRIS',tr)
# the land and the water, coloured corner by corner
lin=lambda c:np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
T=w.T;h=T['h'];NY,NX=h.shape;C=T['c'].copy();sc_=lambda *q:np.array(q)[:,None,None]
gy,gx=np.gradient(h*w.ZB,2*w.HZ/w.S/(NY-1),2*w.HX/w.S/(NX-1));sl=np.hypot(gx,gy)
import terra as t3
nz=t3.fbm(w.WXs*3.1,w.WYs*3.1,81,3)
def mixa(A,B_,t):return A*(1-t)+B_*t
clf=t3.ss((sl-1.0+.35*nz)/.45)*(T['mesa']<.08)*(T['pk']<.35);C=mixa(C,sc_(.62,.48,.34)*(1+.18*nz),clf)
sand=t3.ss((.46+.12*nz-T['sd'])/.10)*t3.ss((.24-h)/.08);C=mixa(C,sc_(.97,.87,.63)*(1+.05*nz),sand)
bank=(T['sd']>.5)*t3.ss((.075-h)/.03);C=mixa(C,sc_(.80,.70,.46),bank*.8)
rw=.15 if w.WHOLE else .11;road=t3.ss((rw+.03*nz-T['rod'])/.05);C=mixa(C,sc_(.95,.84,.62)*(1+.07*nz),road*.95);rim_=np.exp(-((T['rod']-rw-.03)/.03)**2)*.45;C=mixa(C,sc_(.55,.40,.25),rim_*(h>0))
C=np.clip(C*1.13,0,1);F=(np.arange(NY-1)[:,None]*NX+np.arange(NX-1)[None]).reshape(-1);F=np.stack([F,F+1,F+NX+1,F+NX],1)
def sheet(n,z,col,m,keep=None):
    f=F if keep is None else F[keep.reshape(-1)[F].any(1)];me=D.meshes.new(n);V=np.stack([w.gx_,w.gy_,z],-1).reshape(-1,3);me.vertices.add(len(V));me.vertices.foreach_set('co',V.reshape(-1));me.loops.add(len(f)*4);me.loops.foreach_set('vertex_index',f.reshape(-1));me.polygons.add(len(f));me.polygons.foreach_set('loop_start',np.arange(len(f))*4);me.polygons.foreach_set('use_smooth',np.ones(len(f),bool));me.update(calc_edges=True)
    a=me.color_attributes.new('c','FLOAT_COLOR','POINT');a.data.foreach_set('color',np.concatenate([lin(np.clip(col,0,1)),np.ones((1,NY,NX))]).transpose(1,2,0).reshape(-1));me.materials.append(m);o=D.objects.new(n,me);sc.collection.objects.link(o)
def bumpy(m,scale,st,dist):
    t=m.node_tree;g=t.nodes.new('ShaderNodeTexNoise');g.inputs['Scale'].default_value=scale;g.inputs['Detail'].default_value=4;p=t.nodes.new('ShaderNodeBump');p.inputs['Strength'].default_value=st;p.inputs['Distance'].default_value=dist;u=t.nodes.new('ShaderNodeTexCoord');L=t.links.new;L(u.outputs['Object'],g.inputs['Vector']);L(g.outputs[0],p.inputs['Height']);L(p.outputs[0],t.nodes['Principled BSDF'].inputs['Normal']);return m
sheet('land',.012+h*w.ZB*w.S,C,bumpy(mat('land',vc=True,rough=.95),9 if w.WHOLE else 5,.35,.02),h>-.12)
W_=t3.water(w.WXs,w.WYs,T);sheet('sea',np.full_like(h,.012),W_,bumpy(mat('sea',vc=True,rough=.16,spec=.5),7 if w.WHOLE else 3.2,.22,.03),(h<.03))
for V_,F_,zz,yy in w.SMOOTH:   # the carved heads, darker in the hollows, a little moss below
    cc=[]
    for z_,y_ in zip(zz,yy):q=min(1,max(0,z_/4.5));cc.append((.13+.10*q-.05*max(0,.22-q),.16+.10*q,.18+.10*q-.10*max(0,.25-q),1))
    obj('head',V_,F_,bumpy(mat('head',vc=True,rough=.9),14,.5,.02),None,True,{'c':cc})
LK=False;VO=w.seen(*w.VOL,2.4)
import os
if LK:
    la,lb=w.paper(*w.LAKE);q=72;rw=[(3.75 if w.WHOLE else 2.62)*(1+.035*math.sin(i*.61)+.025*math.sin(i*.27+1)) for i in range(q)];obj('lake',[(la+math.cos(i*6.28319/q)*rw[i]*w.S,lb+math.sin(i*6.28319/q)*rw[i]*.97*w.S,.024) for i in range(q)],[tuple(range(q))],mat('lake','/tmp/wm/paint.jpg',rough=.25,spec=.4),[(.375+math.cos(i*6.28319/q)*.045,.33+math.sin(i*6.28319/q)*.07) for i in range(q)]);obj('shore',[(la+math.cos(i*6.28319/q)*rw[i]*1.045*w.S,lb+math.sin(i*6.28319/q)*rw[i]*1.02*w.S,.020) for i in range(q)],[tuple(range(q))],mat('shore',col=(.62,.42,.18)))
def rockmesh(q):
    v,f,col,k=q;obj('vol',v,f,volmat(),None,True,{'c':[(*c,1) for c,l in col],'e':[(*(np.array((1,.2,.02))*l),1) for c,l in col]});return k
if VO:
    va,vb,vh=rockmesh(w.mountain(*w.VOL,2.9*(1.1 if w.WHOLE else 1),3.1*(1.4 if w.WHOLE else 1),0,True))
    if w.seen(*t3.VOL2,2):rockmesh(w.mountain(*t3.VOL2,2.0,1.9*(1.3 if w.WHOLE else 1),4.4,False,.86,80,24))
    u=w.S*w.BIG
    obj('crater',[(va+math.cos(i*.4488)*.31*u,vb+math.sin(i*.4488)*.31*u,vh+.004) for i in range(14)],[tuple(range(14))],mat('lava',col=(1,.28,.03),emit=2.2))
sm=mat('smoke',col=(.72,.68,.66));sm.node_tree.nodes['Principled BSDF'].inputs['Alpha'].default_value=.55
def ball(n,x,y,z,r,m,sq=1):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20,ring_count=12,radius=r,location=(x,y,z));o=bpy.context.object;o.scale.z=sq;o.data.materials.append(m);bpy.ops.object.shade_smooth();return o
z_=w.S/.58*(1.4 if w.WHOLE else 1)
import os
FX=os.environ.get('FX')=='1'   # the moving mist, smoke and cloud are drawn by fx.py instead
if VO and not FX:
    for i in range(8):ball('s',va+(.05*i+.05*i*i*.35)*z_,vb+.03*i*z_,vh+(.10+i*.15)*z_,(.09+i*.027)*z_,sm)
cl=mat('cloud',col=(.93,.93,.95));cl.node_tree.nodes['Principled BSDF'].inputs['Alpha'].default_value=.5
for i,(u,v_) in enumerate(((.695,.31),(.672,.25),(.640,.215),(.655,.15),(.628,.12))):
    x,y=(u-.5)*64,(v_-.5)*40
    if w.inside(x,y)>.25 and not FX:
        a,b=w.paper(x,y)
        for k in range(6):ball('cl',a+(k-2.5)*.42*w.S,b+R0.uniform(-.15,.15)*w.S,(2.9+R0.uniform(-.1,.25))*w.S,(.34-.07*abs(k-2.5))*w.S,cl,.42)
# ---------------- paper ----------------
W,H=2048,1280;P=Image.new('RGB',(W,H),(196,152,96));d=ImageDraw.Draw(P);import random;R=random.Random(2)
for i in range(9000):x,y=R.random()*W,R.random()*H;l=R.uniform(10,60);a=R.random()*6.28;k=R.choice([(214,172,114),(176,130,78),(204,160,102)]);d.line([x,y,x+math.cos(a)*l,y+math.sin(a)*l],fill=k,width=R.randint(1,4))
P=P.filter(ImageFilter.GaussianBlur(1.2));d=ImageDraw.Draw(P);u=W/16
def fret(x,y,s,c):
    for a,b,e,g in((0,0,1,6),(0,0,5,1),(4,0,1,4.6),(1.9,3.7,3,1),(1.9,2,1,2.5)):d.rectangle([x+a*s,y+b*s,x+(a+e)*s,y+(b+g)*s],fill=c)
for x in np.arange(.13*u,W-.3*u,.29*u):
    for y in(.14*u,H-.40*u):fret(x,y,.042*u,(116,36,24))
for y in np.arange(.5*u,H-.6*u,.29*u):
    for x in(.14*u,W-.38*u):fret(x,y,.042*u,(116,36,24))
P.save('/tmp/wm/paper.png');n=60;V=[];UV=[]
for i in range(n+1):
    for j in(0,1):
        a=i/n*16-8;V.append((a,(j*2-1)*(5+.05*noise.noise(Vector((a*1.3,j*9,0)))),.006));UV.append((i/n,j))
F=[(i*2,i*2+2,i*2+3,i*2+1) for i in range(n)];obj('paper',V,F,mat('paper','/tmp/wm/paper.png'),[UV[k] for f in F for k in f])
rope=mat('gold',col=(.85,.56,.16),rough=.35,metal=.9,spec=.5)
def bx(n,x0,y0,x1,y1,z0,z1,m,bev=.03):
    bpy.ops.mesh.primitive_cube_add(size=1,location=((x0+x1)/2,(y0+y1)/2,(z0+z1)/2));o=bpy.context.object;o.scale=(x1-x0,y1-y0,z1-z0);bpy.ops.object.transform_apply(scale=True,location=False)
    if bev:k=o.modifiers.new('b','BEVEL');k.width=bev;k.segments=2
    o.data.materials.append(m);return o
for a in((-7.52,-4.52,7.52,-4.45),(-7.52,4.45,7.52,4.52),(-7.52,-4.45,-7.45,4.45),(7.45,-4.45,7.52,4.45)):bx('rim',*a,0,.05,rope,.01)
# ---------------- the council table ----------------
T=Image.new('RGB',(1024,1024));d=ImageDraw.Draw(T)
for j in range(16):
    for i in range(16):
        x,y=i*64,j*64;h=(i+j)%2
        for k in range(8):
            c=R.choice([(196,150,84),(180,134,70),(208,164,98),(170,122,62)]);
            if h:d.rectangle([x,y+k*8,x+63,y+k*8+6],fill=c)
            else:d.rectangle([x+k*8,y,x+k*8+6,y+63],fill=c)
T.save('/tmp/wm/mat.png')
def quad(n,x0,y0,x1,y1,z,m,s):obj(n,[(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)],[(0,1,2,3)],m,[(x0/s,y0/s),(x1/s,y0/s),(x1/s,y1/s),(x0/s,y1/s)])
from PIL import ImageEnhance
k=Image.open('/tmp/cm/tex/darkstone.png');k=ImageEnhance.Brightness(ImageEnhance.Color(k).enhance(.75)).enhance(.52);k.save('/tmp/wm/slab.png');stone=mat('basalt',col=(.03,.02,.016),rough=.6);bx('top',-24,-14,24,16,-.8,-.06,stone,0)
quad('petate',-9.0,-5.95,9.0,5.95,-.028,mat('petate','/tmp/wm/mat.png',rough=.95),2.0);quad('slab',-24,-14,24,16,-.052,mat('slab','/tmp/wm/slab.png',rough=.45,spec=.5),4.2)
def strip(x0,y0,x1,y1,z,h,tex):
    l=math.dist((x0,y0),(x1,y1));nx,ny=-(y1-y0)/l*h,(x1-x0)/l*h;n=round(l/h/2);obj('st',[(x0,y0,z),(x1,y1,z) if 0 else (x1,y1,z),(x1+nx,y1+ny,z),(x0+nx,y0+ny,z)],[(0,1,2,3)],mat(tex+'t','/tmp/cm/tex/%s.png'%tex,rough=.8),[(0,0),(n,0),(n,1),(0,1)])
for k,h,t,z in((9.0,.34,'fret',-.02),(11.1,.62,'fretg',-.044)):
    a,b=k,k-3.05-(k>10)*.5;strip(-a,-b,a,-b,z,-h if 0 else h,t);strip(a,-b,a,b,z+.001,h,t);strip(a,b,-a,b,z,h,t);strip(-a,b,-a,-b,z+.001,h,t)
clay=mat('clay',col=(.50,.17,.07),rough=.7,bump=.15,scale=9,var=.18);cream=mat('cream',col=(.82,.70,.48),rough=.7);redp=mat('redp',col=(.45,.05,.03),rough=.6);tealp=mat('tealp',col=(.03,.30,.27),rough=.5)
jade=mat('jade',col=(.03,.34,.18),rough=.16,spec=.7,bump=.05,scale=5,var=.4);obs=mat('obs',col=(.008,.008,.012),rough=.07,spec=1)
def lathe(n,x,y,prof,m,seg=40,z=0,band=None):
    V=[];F=[]
    for r,h in prof:V+=[(x+math.cos(i*2*math.pi/seg)*r,y+math.sin(i*2*math.pi/seg)*r,z+h) for i in range(seg)]
    for j in range(len(prof)-1):F+=[(j*seg+i,j*seg+(i+1)%seg,(j+1)*seg+(i+1)%seg,(j+1)*seg+i) for i in range(seg)]
    return obj(n,V,F,m,None,True)
flame=[mat('fl0',col=(1,.13,.01),emit=1.5),mat('fl1',col=(1,.36,.04),emit=1.6),mat('fl2',col=(1,.72,.22),emit=1.7)]
def fire(x,y,s=1):
    lathe('b',x,y,[(.35*s,0),(.55*s,.02),(.42*s,.16*s),(.62*s,.34*s),(1.0*s,.62*s),(1.08*s,.86*s),(1.0*s,.9*s),(.86*s,.7*s),(.3*s,.5*s),(.01,.5*s)],clay);lathe('b2',x,y,[(1.005*s,.6*s),(1.10*s,.78*s)],cream);lathe('b3',x,y,[(1.03*s,.65*s),(1.095*s,.74*s)],redp)
    for i in range(14):ball('coal',x+R.uniform(-.55,.55)*s,y+R.uniform(-.55,.55)*s,.66*s,.14*s,flame[0] if i%3 else obs)
    for k,(r,h,m) in enumerate(((.42,1.25,0),(.30,1.0,1),(.17,.72,2))):
        for i in range(5 if k<2 else 3):
            q=i*2*math.pi/5+k;o=.26*s if k<2 else .1*s;lathe('f',x+math.cos(q)*o,y+math.sin(q)*o-.02*k,[(r*.5*s,0),(r*s*.62,.18*s*h),(r*s*.42,.5*s*h),(r*s*.14,.85*s*h),(.005,R.uniform(1,1.2)*s*h)],flame[m],10,.62*s)
    l=D.lights.new('p','POINT');l.energy=230*s;l.color=(1,.52,.18);l.shadow_soft_size=.35;o=D.objects.new('p',l);o.location=(x,y,2.1*s);sc.collection.objects.link(o)
fire(-9.9,4.4,.85);fire(9.9,4.4,.85);fire(-10.1,-4.0,.8)
# the obsidian knife with its mosaic handle, holding the paper's edge
kx,ky,t=9.55,-.9,1.35;c,q=math.cos(t),math.sin(t);tp=lambda a,b,z:(kx+a*c-b*q,ky+a*q+b*c,z)
N=14;V=[];pr=[(i/N,.33*math.sin(math.pi*(i/N)**.62)*(1+.10*(i%2))) for i in range(N+1)]
for a,h in pr:V+=[tp(a*2.1,-h,.10),tp(a*2.1,0,.24-.1*a),tp(a*2.1,h,.10),tp(a*2.1,0,.03)]
F=[];[F.extend([(i*4+k,i*4+(k+1)%4,i*4+4+(k+1)%4,i*4+4+k)]) for i in range(N) for k in range(4)];obj('blade',V,F,obs)
wood=mat('wd',col=(.16,.06,.03),rough=.5,bump=.2,scale=14)
for i in range(7):
    m=[jade,rope,redp,tealp][i%4] if i%2 else wood;a=-.05-i*.17;b=.17+.05*math.sin(i*.9);V=[tp(a+(-.165 if e&1 else 0),b*math.cos(g),.16+b*.8*math.sin(g)) for g in [k*math.pi/6 for k in range(12)] for e in(0,1)];obj('h',V,[(k*2,k*2+1,(k*2+3)%24,(k*2+2)%24) for k in range(12)],m,None,True)
ball('pm',*tp(-1.32,0,.17),.2,jade)
# cacao in a painted bowl, marigolds, a jade jaguar, feathers in a pot, a screenfold of bark paper
bean=mat('bean',col=(.13,.045,.02),rough=.35,spec=.4)
def bowl(x,y,s):lathe('c',x,y,[(.4*s,0),(.7*s,.12*s),(.98*s,.42*s),(1.02*s,.6*s),(.94*s,.6*s),(.6*s,.28*s),(.01,.24*s)],clay);lathe('c2',x,y,[(.86*s,.28*s),(1.015*s,.5*s)],tealp)
bowl(-9.75,.75,.72)
for i in range(75):
    a=R.random()*6.28;r=math.sqrt(R.random())*.6;o=ball('bn',-9.75+math.cos(a)*r,.75+math.sin(a)*r,.33+.22*(1-r)+R.uniform(0,.06),.075,bean,.6);o.scale.x=1.6;o.rotation_euler=(R.random(),R.random(),R.random()*6)
for i in range(11):o=ball('bn',-9.2+R.uniform(-.35,.45),-.55+R.uniform(-.6,.4),.045,.07,bean,.6);o.scale.x=1.6;o.rotation_euler=(0,0,R.random()*6)
jx,jy=9.7,-3.7
for x,y,z,r,sq in((0,.05,.34,.40,.85),(0,-.34,.78,.30,.9),(0,-.60,.70,.17,.8),(-.2,-.28,1.03,.09,1),(.2,-.28,1.03,.09,1),(-.26,-.35,.12,.14,.9),(.26,-.35,.12,.14,.9),(-.3,.3,.14,.17,.9),(.3,.3,.14,.17,.9)):ball('jg',jx+x,jy+y,z,r,jade,sq)
for s in(-1,1):ball('je',jx+s*.12,jy-.60,.86,.045,rope)
lathe('jb',jx,jy,[(.0,.0),(.72,0),(.72,.1),(.0,.1)],rope,30,-.05)
lathe('pt',9.95,1.95,[(.3,0),(.52,.15),(.6,.5),(.42,.9),(.34,1.05),(.44,1.18),(.36,1.18),(.3,1.0)],clay);lathe('pt2',9.95,1.95,[(.605,.42),(.585,.62)],cream)
fc=[mat('q%d'%i,col=k,rough=.45,spec=.4) for i,k in enumerate(((.0,.36,.20),(.02,.42,.34),(.55,.04,.03),(.75,.38,.03),(.02,.18,.42)))]
for i in range(13):
    a=i*.49;l=R.uniform(1.5,2.2);V=[];F=[]
    for k in range(9):
        t=k/8;o=.75*t**1.7*l*.55;x=9.95+math.cos(a)*(.1+o);y=1.95+math.sin(a)*(.1+o);z=1.0+l*(t-.28*t*t);wd=.19*math.sin(math.pi*min(1,t*.86+.1))**.8;V+=[(x-math.sin(a)*wd,y+math.cos(a)*wd,z),(x+math.sin(a)*wd,y-math.cos(a)*wd,z)]
    obj('fe',V,[(k*2,k*2+1,k*2+3,k*2+2) for k in range(8)],fc[i%5],None,True)
bark=mat('bark',col=(.74,.55,.32),rough=.95)
for i in range(6):
    x=-10.55+i*.33;z0,z1=(.02,.16) if i%2 else (.16,.02);obj('cx',[(x,-1.75-.75,z0),(x+.33,-2.5,z1),(x+.33,-1.35,z1),(x,-1.35,z0)],[(0,1,2,3)],bark)
    for k in range(3):o=bx('gl',x+.08,-2.32+k*.34,x+.25,-2.12+k*.34,.10,.115,[redp,tealp,rope][(i+k)%3],0)
mg=mat('mg',col=(1,.36,.02),rough=.8)
for x,y in((7.7,4.75),(-7.75,-4.8),(8.6,-4.6),(8.95,-4.3),(8.75,-4.95)):
    for i in range(16):a=i*2.4;r=.045*math.sqrt(i);ball('m',x+math.cos(a)*r,y+math.sin(a)*r,.12+.05*(1-i/16),.055,mg)
# Tezca in jade, on Tonatitlan's shore stone
T_=[s for s in w.STONES if s[2]]
if T_ or w.WHOLE:
    sx,sy=T_[0][:2] if T_ else (-7.6,5.4);ax,ay=w.paper(sx,sy);z=(.12 if T_ else 0)+w.hgt(sx,sy)*w.S;lathe('tz',ax,ay,[(.13,0),(.135,.05),(.07,.1),(.10,.2),(.075,.30),(.03,.36)],jade,20,z);ball('th',ax,ay-.01,z+.40,.085,jade)
    for s in(-1,1):lathe('te',ax+s*.045,ay,[(.032,0),(.004,.09)],jade,8,z+.45)
# ---------------- light and camera ----------------
L=D.lights.new('s','SUN');L.energy=2.9;L.angle=.05;L.color=(1,.88,.70);lo=D.objects.new('s',L);lo.rotation_euler=(math.radians(46),0,math.radians(-48));sc.collection.objects.link(lo)
wd=D.worlds.new('w');sc.world=wd;wd.use_nodes=True;bg=wd.node_tree.nodes['Background'];bg.inputs[0].default_value=(.72,.66,.72,1);bg.inputs[1].default_value=.30
cam=D.cameras.new('c');co=D.objects.new('c',cam);sc.collection.objects.link(co);sc.camera=co;cam.sensor_fit='VERTICAL';cam.sensor_height=24;cam.lens=12/math.tan(math.radians(21));cam.clip_end=300
sc.render.engine='CYCLES';sc.cycles.use_denoising=True;sc.cycles.max_bounces=3;sc.cycles.diffuse_bounces=2;sc.cycles.glossy_bounces=2;sc.cycles.transparent_max_bounces=12;sc.cycles.sample_clamp_indirect=4;sc.view_settings.view_transform='Standard';sc.render.use_persistent_data=True;sc.render.image_settings.file_format='PNG'
def shot(name,yaw=0,pitch=50,dist=16.1,look=(-.85,-.95),W=1307,H=735,spp=32):
    e=Euler((math.radians(90-pitch),0,-math.radians(yaw)));co.rotation_euler=e;co.location=Vector((*look,0))-(e.to_matrix()@Vector((0,0,-1)))*dist;sc.render.resolution_x=W;sc.render.resolution_y=H;sc.cycles.samples=spp;sc.render.filepath=name;t=time.time();bpy.ops.render.render(write_still=True);print('SHOT',name,round(time.time()-t,1))
V=w.VIEW
from bpy_extras.object_utils import world_to_camera_view as wc
def film(name,p,i,n,**k):
    yaw,pit,d,(x,y),sw,mv=p;q=i/(n-1)-.5;shot(name,yaw+q*sw,pit-q*1.5,d*(1-q*.03),(x+q*mv,y),**k)
P={'whole':[(0,53,14.9,(-.75,-.75),5,.4)],**{'c%d'%k:[(0,50,11.6,(0,-.35),6,.4)] for k in range(1,13)}}[V]
if __name__=='__main__':
    m=sys.argv[1]
    for j,p in enumerate(P):
        if m=='pics':film('/tmp/wm/k_%s%d.png'%(V,j),p,4,9,spp=48 if V=='whole' else 26)
        elif m=='quick':film('/tmp/wm/k_%s%d.png'%(V,j),p,4,9,W=1024,H=576,spp=8)
        else:
            for i in range(8):film('/tmp/wm/j/%s%d_%d.png'%(V,j,i),p,i,8,W=1024,H=576,spp=9)
        if V!='whole' and m!='film':
            import json;bpy.context.view_layer.update();o={}
            for x,y,nx_,k_ in w.STONES:
                a,b=w.paper(x,y);q=wc(sc,co,Vector((a,b,.05+w.hgt(x,y)*w.S)));o[k_]=(q.x,1-q.y)
            for k_,(x,y) in w.SP.SPOTS.items():
                if w.inside(x,y)>.2:a,b=w.paper(x,y);q=wc(sc,co,Vector((a,b,.05+w.hgt(x,y)*w.S)));o['*'+k_]=(q.x,1-q.y)
            json.dump(o,open('/tmp/wm/lab_%s.json'%V,'w'))
            # can every stone be seen? a ray from each back to the camera
            dg=bpy.context.evaluated_depsgraph_get();hid=[]
            for x,y,nx_,k_ in w.STONES:
                a,b=w.paper(x,y);z=.05+w.hgt(x,y)*w.S+.12*w.S;ok=0
                for u,v in((0,0),(.12,0),(-.12,0),(0,.1),(0,-.1)):
                    p0=Vector((a+u*w.S,b+v*w.S,z));d_=(co.location-p0).normalized();h_=sc.ray_cast(dg,p0+d_*.05*w.S,d_);ok+=not h_[0]
                if ok<4:hid.append((k_,ok))
            print('HIDDEN',V,hid)
        if V=='whole' and j==0 and m!='film':
            import json;bpy.context.view_layer.update();o={}
            for nm,(x,y) in dict(w.P3).items():
                a,b=w.paper(x,y);k=wc(sc,co,Vector((a,b,.1)));o[nm]=(k.x,1-k.y)
            json.dump(o,open('/tmp/wm/badges4.json','w'))
