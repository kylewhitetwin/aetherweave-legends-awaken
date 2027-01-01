"""python3 siege_check.py LOOK : reads a look's own game files back and shows them as the game's camera will, flames and smoke as the shader draws them."""
import sys,struct,re;L=int(sys.argv[1]);src=open('/tmp/cm/check.py').read().replace("city_model.bytes","city_model_%d.bytes"%L).replace("city_ground.bytes","city_ground_%d.bytes"%L).replace("assert p==len(d);","")
src=src.replace("V.append(v);I.append(i+b);b+=nv","(V.append(v),I.append(i+b)) if ch//30!=(1 if L>1 or DRY else 2) else None;b+=nv if ch//30!=(1 if L>1 or DRY else 2) else 0")
DRY=len(sys.argv)>2;g={'__name__':'c','L':L,'DRY':DRY};exec(src,g);import bpy,math;from mathutils import Euler,Vector
d,p=g['d'],g['p'];S=[]
for k in range(2):
    n=struct.unpack_from('<i',d,p)[0];p+=4;S.append([struct.unpack_from('<4f',d,p+i*16) for i in range(n)]);p+=n*16
assert p==len(d);print('tris',len(g['T']),'flames',len(S[0]),'plumes',len(S[1]));sc=g['sc'];sc.cycles.transparent_max_bounces=40;sc.cycles.samples=12
im=bpy.data.images.load('/tmp/cm/city_fire.png');cards=[]
def mat(k):
    m=bpy.data.materials.new('f');m.use_nodes=True;t=m.node_tree;t.nodes.clear();o=t.nodes.new('ShaderNodeOutputMaterial');i=t.nodes.new('ShaderNodeTexImage');i.image=im;e=t.nodes.new('ShaderNodeEmission');tr=t.nodes.new('ShaderNodeBsdfTransparent');x=t.nodes.new('ShaderNodeMixShader');ml=t.nodes.new('ShaderNodeMath');ml.operation='MULTIPLY';ml.inputs[1].default_value=k
    l=t.links.new;l(i.outputs[0],e.inputs[0]);l(i.outputs[1],ml.inputs[0]);l(ml.outputs[0],x.inputs[0]);l(tr.outputs[0],x.inputs[1]);l(e.outputs[0],x.inputs[2]);l(x.outputs[0],o.inputs[0]);return m
def shot(name,x,y,s,yaw,pitch):
    for o in cards:bpy.data.objects.remove(o)
    cards.clear();R=Euler((math.radians(90-pitch),0,-math.radians(yaw))).to_matrix();r,u=R@Vector((1,0,0)),R@Vector((0,1,0));up=(u+Vector((0,0,.55))).normalized();sm=.95+(.5-.95)*min(1,max(0,(s-.5)/.9));B={}
    def card(k,c,w,h,up,mid,fr,row):
        V,F,U=B.setdefault(k,([],[],[]));b=len(V);lo=-.5*h if mid else 0;V+=[c-r*w/2+up*lo,c+r*w/2+up*lo,c+r*w/2+up*(lo+h),c-r*w/2+up*(lo+h)];F.append((b,b+1,b+2,b+3));q=fr/4;U+=[(q,row),(q+.25,row),(q+.25,row+.5),(q,row+.5)]
    for i,(a,b,z,q) in enumerate(S[0]):card(1,Vector((a+32.5,b-2.5,z)),q*1.15,q*1.35,up,0,i%4,.5)
    for i,(a,b,z,q) in enumerate(S[1]):
        for j in range(7):
            t=(i*.381+j/7)%1;f=min(1,t/.16);al=round(f*f*(3-2*f)*(1-t)*.92*sm,2)
            if al>.02:card(al,Vector((a+32.5,b-2.5,z))+Vector((.22,.5,1))*(t*6.2*q),q*1.7*(.75+t*2.3),q*1.5*(.75+t*2),u,1,int((((i*.381+j/7)%1)*7.31)%1*4),0)
    for k,(V,F,U) in B.items():
        me=bpy.data.meshes.new('f');me.from_pydata(V,[],F);uv=me.uv_layers.new();uv.data.foreach_set('uv',[a for c in U for a in c]);me.materials.append(mat(k));o=bpy.data.objects.new('f',me);sc.collection.objects.link(o);cards.append(o)
    g['shot'](name,x,y,s,yaw,pitch,W=1280,H=640)
if L==3:   # the game's red dusk
    for m in bpy.data.materials:
        if m.name.startswith('m') and m.node_tree:
            e=[q for q in m.node_tree.nodes if q.type=='EMISSION'][0];l=e.inputs[0].links[0];a=l.from_socket;x=m.node_tree.nodes.new('ShaderNodeMix');x.data_type='RGBA';x.blend_type='MULTIPLY';x.inputs[0].default_value=1;x.inputs[7].default_value=(.79,.57,.47,1);m.node_tree.links.new(a,x.inputs[6]);m.node_tree.links.new(x.outputs[2],e.inputs[0])
n='/tmp/cm/c%d'%L
shot(n+'0.jpg',0,-10,.5,0,50);shot(n+'1.jpg',95,-10,1.1,4,50);shot(n+'2.jpg',0,-130,1.1,0,52);shot(n+'3.jpg',-190,0,1.0,-6,50)
from PIL import Image
s=Image.new('RGB',(2560,1280))
for i in range(4):s.paste(Image.open(n+'%d.jpg'%i),(i%2*1280,i//2*640))
s.save(n+'.jpg',quality=90)
