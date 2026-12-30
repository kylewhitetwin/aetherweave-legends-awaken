"""The council table (Kyle, 30 Dec): its things as a small mesh file for the game, and the painted table top."""
import math,random,struct,gzip,sys
import bpy;bpy.ops.wm.read_factory_settings(use_empty=True)
import numpy as np
from mathutils import Vector
from PIL import Image,ImageDraw,ImageFilter
sc=bpy.context.scene;D=bpy.data;R=random.Random(2);P={}
def mat(n,img=None,col=(.8,.8,.8),rough=.85,spec=.15,metal=0,vc=False,emit=0,bump=0,scale=8,var=.25):
    m=D.materials.new(n);P[m.name]=(col,rough,metal,emit);m.use_nodes=True;t=m.node_tree;b=t.nodes['Principled BSDF'];b.inputs['Roughness'].default_value=rough;b.inputs['Specular IOR Level'].default_value=spec;b.inputs['Metallic'].default_value=metal;L=t.links.new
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
def ball(n,x,y,z,r,m,sq=1,sg=18):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=sg,ring_count=max(4,sg*2//3),radius=r,location=(x,y,z));o=bpy.context.object;o.scale.z=sq;o.data.materials.append(m);bpy.ops.object.shade_smooth();return o
def bx(n,x0,y0,x1,y1,z0,z1,m,bev=.03):
    bpy.ops.mesh.primitive_cube_add(size=1,location=((x0+x1)/2,(y0+y1)/2,(z0+z1)/2));o=bpy.context.object;o.scale=(x1-x0,y1-y0,z1-z0);bpy.ops.object.transform_apply(scale=True,location=False)
    if bev:k=o.modifiers.new('b','BEVEL');k.width=bev;k.segments=2
    o.data.materials.append(m);return o
rope=mat('gold',col=(.85,.56,.16),rough=.35,metal=.9,spec=.5)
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
    for i in range(14):ball('coal',x+R.uniform(-.55,.55)*s,y+R.uniform(-.55,.55)*s,.66*s,.14*s,flame[0] if i%3 else obs,1,8)
fire(-9.95,4.5,.85);fire(9.95,4.5,.85);fire(-10.1,-4.1,.8);fire(10.7,-6.2,.85)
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
    a=R.random()*6.28;r=math.sqrt(R.random())*.6;o=ball('bn',-9.75+math.cos(a)*r,.75+math.sin(a)*r,.33+.22*(1-r)+R.uniform(0,.06),.075,bean,.6,8);o.scale.x=1.6;o.rotation_euler=(R.random(),R.random(),R.random()*6)
for i in range(11):o=ball('bn',-9.2+R.uniform(-.35,.45),-.55+R.uniform(-.6,.4),.045,.07,bean,.6,8);o.scale.x=1.6;o.rotation_euler=(0,0,R.random()*6)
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
for x,y in((8.55,5.45),(-8.55,-5.45),(8.55,-5.4),(8.25,-5.6),(-8.5,5.45)):
    for i in range(16):a=i*2.4;r=.045*math.sqrt(i);ball('m',x+math.cos(a)*r,y+math.sin(a)*r,.12+.05*(1-i/16),.055,mg,1,6)

OUT='/home/claude/aetherweave-legends-awaken/Assets/Aetherweave/Resources/MapArt/'
bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();G={}
for o in D.objects:
    if o.type!='MESH':continue
    ev=o.evaluated_get(dg);me=ev.to_mesh();me.calc_loop_triangles();M=o.matrix_world;N=M.to_3x3().inverted().transposed();g=G.setdefault(me.materials[0].name,{});V=g.setdefault('v',{});T=g.setdefault('t',[])
    for t in me.loop_triangles:
        ids=[]
        for l in t.loops:
            p=M@me.vertices[me.loops[l].vertex_index].co;n=(N@me.corner_normals[l].vector).normalized()
            k=(round(p.x*2000),round(p.z*2000),round(p.y*2000),round(n.x*100),round(n.z*100),round(n.y*100));ids.append(V.setdefault(k,len(V)))
        if len(set(ids))==3:T+=[ids[0],ids[2],ids[1]]
out=bytearray(b'TABLE1')+struct.pack('<i',len(G));tot=0
srgb=lambda c:min(255,int(255*min(1,c)**(1/2.2)))
for n,g in G.items():
    col,ro,me,em=P[n];v=np.array(list(g['v']));t=np.array(g['t']);tot+=len(t)//3
    out+=struct.pack('<7B',*[srgb(c) for c in col],int((1-ro)*255),int(me*255),int(em>0),0)+struct.pack('<ii',len(v),len(t))+v[:,:3].astype('<i2').tobytes()+v[:,3:].astype('i1').tobytes()+t.astype('<i4').tobytes()
z=gzip.compress(bytes(out),9);open(OUT+'table_props.bytes','wb').write(z);print('mats',len(G),'tris',tot,'KB',len(z)//1024)
# ---- the top, painted: 36 x 24 units, stone, reed mat, step-fret bands, soft shade under everything
K=84;W,H=36*K,24*K;tx=lambda n:Image.open('/tmp/cm/tex/%s.png'%n).convert('RGB')
def tile(im,size,w,h):
    im=im.resize((int(size*K),)*2,Image.LANCZOS);o=Image.new('RGB',(w,h))
    for y in range(0,h,im.height):
        for x in range(0,w,im.width):o.paste(im,(x,y))
    return o
from PIL import ImageEnhance
top=tile(ImageEnhance.Brightness(ImageEnhance.Color(tx('darkstone')).enhance(.8)).enhance(.60),4.2,W,H)
X=lambda x:int((x+18)*K);Y=lambda y:int((12-y)*K)
m=tile(Image.open('/tmp/wm/mat.png'),2.0,int(18*K),int(11.9*K));top.paste(m,(X(-9),Y(5.95)))
def band(t,x,y,h):
    n=max(1,round(2*x/(2*h)));s=tx(t);L=int(2*x*K);hh=int(h*K);st=Image.new('RGB',(L,hh));w=L/n
    for i in range(n):st.paste(s.resize((int(w)+2,hh),Image.LANCZOS),(int(i*w),0))
    top.paste(st,(X(-x),Y(-y+h)));top.paste(st.transpose(Image.ROTATE_180),(X(-x),Y(y)))
    n=max(1,round(2*y/(2*h)));L=int(2*y*K);st=Image.new('RGB',(L,hh));w=L/n
    for i in range(n):st.paste(s.resize((int(w)+2,hh),Image.LANCZOS),(int(i*w),0))
    top.paste(st.transpose(Image.ROTATE_90),(X(x-h),Y(y)));top.paste(st.transpose(Image.ROTATE_270),(X(-x),Y(y)))
band('fretg',11.6,7.9,.62);band('fret',9.05,6.0,.36)
sh=Image.new('L',(W,H),255);d=ImageDraw.Draw(sh)
for x,y,r in((-9.95,4.5,1.0),(9.95,4.5,1.0),(-10.1,-4.1,.95),(10.7,-6.2,1.0),(-9.75,.75,.8),(9.7,-3.7,.85),(9.95,1.95,.72)):d.ellipse([X(x-r+.12),Y(y+r-.1),X(x+r+.12),Y(y-r-.1)],fill=95)
d.polygon([(X(9.25),Y(-2.4)),(X(9.6),Y(-2.4)),(X(10.35),Y(1.2)),(X(9.6),Y(1.0))],fill=120);d.rectangle([X(-10.55),Y(-1.3),X(-8.5),Y(-2.6)],fill=130);d.rectangle([X(-9.05)-6,Y(6.0)-6,X(9.05)+6,Y(-6.0)+6],outline=130,width=10)
sh=np.asarray(sh.filter(ImageFilter.GaussianBlur(15)),float)/255
yy,xx=np.mgrid[0:H,0:W];e=np.sqrt(((xx/W-.5)*2)**2+((yy/H-.5)*2)**2);vg=np.clip(1.12-.75*np.clip(e-.55,0,1)**1.1,.2,1)
Image.fromarray(np.clip(np.asarray(top,float)*(sh*vg)[...,None],0,255).astype('uint8')).save(OUT+'table_top.bytes','JPEG',quality=88);Image.open(OUT+'table_top.bytes').resize((1500,1000)).save('/tmp/tb/top.jpg')
