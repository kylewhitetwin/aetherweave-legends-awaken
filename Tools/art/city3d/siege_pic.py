"""python3 siege_pic.py <ground.png> name x y dist yaw pitch [...]  : a Cycles picture of the siege model with its flames and smoke."""
import sys,math,json;sys.path.insert(0,'/tmp/cm');A=sys.argv[1:];sys.argv=['render.py','none']
import city,siege
city.build_whole=city.build;_orig=city.build
src=open('/tmp/cm/render.py').read().replace("M=city.build(bl)","M=siege.build(bl)").replace('/tmp/city/city_painting.png',A[0]).replace("import bpy,city","import bpy,city,siege")
g={'__name__':'pic'};exec(src,g);bpy=g['bpy'];sc=g['sc'];from mathutils import Euler,Vector
P=lambda a,b,c:(a,b,c)[siege.LOOK-1]
g['L'].energy=P(2.0,1.8,1.55);g['L'].color=P((1,.9,.74),(1,.77,.56),(1,.66,.45));g['lo'].rotation_euler=(math.radians(52),0,math.radians(-52));b=g['w'].node_tree.nodes['Background'];b.inputs[0].default_value=P((.66,.72,.84,1),(.64,.58,.62,1),(.62,.45,.47,1));b.inputs[1].default_value=.55
im=bpy.data.images.load('/tmp/cm/city_fire.png')
def emit(n,k,al):
    m=bpy.data.materials.new(n);m.use_nodes=True;t=m.node_tree;t.nodes.clear();o=t.nodes.new('ShaderNodeOutputMaterial');i=t.nodes.new('ShaderNodeTexImage');i.image=im;e=t.nodes.new('ShaderNodeEmission');e.inputs[1].default_value=k;tr=t.nodes.new('ShaderNodeBsdfTransparent');x=t.nodes.new('ShaderNodeMixShader');ml=t.nodes.new('ShaderNodeMath');ml.operation='MULTIPLY';ml.inputs[1].default_value=al
    t.links.new(i.outputs[0],e.inputs[0]);t.links.new(i.outputs[1],ml.inputs[0]);t.links.new(ml.outputs[0],x.inputs[0]);t.links.new(tr.outputs[0],x.inputs[1]);t.links.new(e.outputs[0],x.inputs[2]);t.links.new(x.outputs[0],o.inputs[0]);return m
mf,ms=emit('fire',1.25,1),emit('smoke',.66,.6);sc.cycles.transparent_max_bounces=24;cards=[]
def face(yaw,pitch):
    for o in cards:bpy.data.objects.remove(o)
    cards.clear();R=Euler((math.radians(90-pitch),0,-math.radians(yaw))).to_matrix();r,u,n=R@Vector((1,0,0)),R@Vector((0,1,0)),R@Vector((0,0,1));up=(u*.8+Vector((0,0,.45)))
    def card(name,m,L):
        V=[];F=[];U=[]
        for (x,y,z,w,h,k,row) in L:
            p=Vector((x,y,z));b=len(V);V+=[p-r*w/2,p+r*w/2,p+r*w/2+up*h,p-r*w/2+up*h];F.append((b,b+1,b+2,b+3));c=k/4;q=.5*(1-row);U+=[(c,q),(c+.25,q),(c+.25,q+.5),(c,q+.5)]
        me=bpy.data.meshes.new(name);me.from_pydata(V,[],F);uv=me.uv_layers.new();uv.data.foreach_set('uv',[a for p in U for a in p]);me.materials.append(m);o=bpy.data.objects.new(name,me);o.visible_shadow=False;sc.collection.objects.link(o);cards.append(o)
    card('f',mf,[(x,y,z,s*1.15,s*1.35,i%4,0) for i,(x,y,z,s) in enumerate(siege.FIRES)])
    S=[]
    for i,(x,y,z,s) in enumerate(siege.SMOKE):
        for j in range(7):S.append((x+j*s*.16,y+j*s*.34,z+j*s*.7,s*(1.1+j*.42),s*(1.0+j*.36),(i+j)%4,1))
    card('s',ms,S)
for i in range(1,len(A),6):
    n,x,y,d,yw,pt=A[i],*map(float,A[i+1:i+6]);face(yw,pt);g['shot'](n,x,y,d,yw,pt,spp=12)
