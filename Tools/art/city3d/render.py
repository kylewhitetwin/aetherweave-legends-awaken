import sys,math,time;sys.path.insert(0,'/tmp/cm');import bpy,city
bl=[tuple(map(float,l.split())) for l in open('/tmp/blocks.txt')];M=city.build(bl)
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene
def mat(n,img,vc=True,rep=True):
    m=bpy.data.materials.new(n);m.use_nodes=True;t=m.node_tree;b=t.nodes['Principled BSDF'];b.inputs['Roughness'].default_value=.9;b.inputs['Specular IOR Level'].default_value=.1
    i=t.nodes.new('ShaderNodeTexImage');i.image=bpy.data.images.load(img)
    if vc:
        a=t.nodes.new('ShaderNodeVertexColor');a.layer_name='c';x=t.nodes.new('ShaderNodeMix');x.data_type='RGBA';x.blend_type='MULTIPLY';x.inputs[0].default_value=1;x.clamp_result=True
        t.links.new(i.outputs[0],x.inputs[6]);t.links.new(a.outputs[0],x.inputs[7]);t.links.new(x.outputs[2],b.inputs['Base Color'])
    else:t.links.new(i.outputs[0],b.inputs['Base Color'])
    return m
tris=0
for n,(V,F,U,C,A) in M.items():
    me=bpy.data.meshes.new(n);me.from_pydata(V,[],F);uv=me.uv_layers.new(name='u');uv.data.foreach_set('uv',[k for u in U for k in u])
    ca=me.color_attributes.new('c','FLOAT_COLOR','CORNER');ca.data.foreach_set('color',[k for c in C for k in c])
    if n=='leaf':me.polygons.foreach_set('use_smooth',[True]*len(F))
    o=bpy.data.objects.new(n,me);me.materials.append(mat(n,'/tmp/cm/tex/%s.png'%n));sc.collection.objects.link(o);tris+=sum(len(f)-2 for f in F)
print('TRIS',tris,'mats',len(M))
g=bpy.data.meshes.new('g');g.from_pydata([(-270,-185,0),(205,-185,0),(205,190,0),(-270,190,0)],[],[(0,1,2,3)]);u=g.uv_layers.new();u.data.foreach_set('uv',[0,0,1,0,1,1,0,1]);o=bpy.data.objects.new('g',g);g.materials.append(mat('ground','/tmp/city/city_painting.png',False));sc.collection.objects.link(o)
L=bpy.data.lights.new('s','SUN');L.energy=2.5;L.angle=.03;L.color=(1,.93,.8);lo=bpy.data.objects.new('s',L);lo.rotation_euler=(math.radians(44),0,math.radians(-52));sc.collection.objects.link(lo)
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;w.node_tree.nodes['Background'].inputs[0].default_value=(.7,.78,.95,1);w.node_tree.nodes['Background'].inputs[1].default_value=.5
c=bpy.data.cameras.new('c');co=bpy.data.objects.new('c',c);sc.collection.objects.link(co);sc.camera=co;c.sensor_width=36;c.clip_end=3000
sc.render.engine='CYCLES';sc.cycles.device='CPU';sc.cycles.use_denoising=True;sc.cycles.max_bounces=2;sc.cycles.diffuse_bounces=1;sc.view_settings.view_transform='Standard'
sc.render.use_persistent_data=True;sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=93
from mathutils import Euler,Vector
def shot(name,x,y,d,yaw,pitch,W=1280,H=720,spp=16,vfov=24):
    c.sensor_fit='VERTICAL';c.sensor_height=24;c.lens=12/math.tan(math.radians(vfov/2))
    e=Euler((math.radians(90-pitch),0,-math.radians(yaw)));co.rotation_euler=e;f=e.to_matrix()@Vector((0,0,-1));co.location=Vector((x,y,4))-f*d
    sc.render.resolution_x=W;sc.render.resolution_y=H;sc.cycles.samples=spp;sc.render.filepath=name;t=time.time();bpy.ops.render.render(write_still=True);print('SHOT',name,round(time.time()-t,1))

def ease(t):return t*t*(3-2*t)
KEYS=[(-20,-8,560,0,52),(-108,-96,120,-8,41),(-108,100,130,-9,42),(-4,-74,170,-3,41),(40,-60,140,6,41),(100,-98,125,8,41),(102,102,135,9,42),(-4,48,165,1,39),(-20,-8,560,0,52)]
N=112
def key(i):
    t=i/(N-1)*(len(KEYS)-1);k=min(int(t),len(KEYS)-2);e=ease(t-k);a,b=KEYS[k],KEYS[k+1]
    return [math.exp(math.log(a[j])*(1-e)+math.log(b[j])*e) if j==2 else a[j]*(1-e)+b[j]*e for j in range(5)]

PL=[(-15,-8,585,0,51),(-2,-74,172,0,41),(38,-58,135,3,42),(-108,-96,112,-7,41),(-108,97,118,-7,42),(-2,46,165,0,40),(104,98,122,7,42),(104,-97,112,7,41)]
if __name__=='__main__' and sys.argv[1]=='film2':
    for p,(x,y,d,w,h) in enumerate(PL):
        for i in range(9):
            q=i/8-.5;k=.012 if p==0 else .06;shot('/tmp/cm/g/%d_%d.jpg'%(p,i),x+q*d*k,y,d*(1-q*.03),w+q*(3 if p==0 else 7),h-q*2,W=1024,H=576,spp=8)
