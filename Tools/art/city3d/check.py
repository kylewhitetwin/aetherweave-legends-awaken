"""Reads the game's own files back and shows them as the game's camera will (paper 16x10 on the table)."""
import bpy,gzip,struct,math,numpy as np,sys
from mathutils import Euler,Vector
A='/home/claude/aetherweave-legends-awaken/Assets/Aetherweave/Resources/MapArt/';d=gzip.decompress(open(A+'city_model.bytes','rb').read());assert d[:5]==b'CITY1';n=struct.unpack_from('<i',d,5)[0];p=9
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene
import shutil;shutil.copy(A+'city_ground.bytes','/tmp/cm/gr.jpg');shutil.copy(A+'city_model_tex.bytes','/tmp/cm/sh.jpg')
V=[];I=[];b=0
for ch in range(n):
    nv,ni=struct.unpack_from('<ii',d,p);p+=8;v=np.zeros((nv,11))
    for c in range(7):v[:,c]=np.frombuffer(d,'<i2',nv,p);p+=nv*2
    for c in range(7,11):v[:,c]=np.frombuffer(d,'u1',nv,p);p+=nv
    i=np.frombuffer(d,'<i4',ni,p);p+=ni*4;V.append(v);I.append(i+b);b+=nv
assert p==len(d);V=np.concatenate(V);I=np.concatenate(I)
X=V[:,0]/130;Y=V[:,1]/130;Z=V[:,2]/130
import PIL.Image as PI
SH=PI.open('/tmp/cm/sh.jpg')
def emit(img,vc):
    m=bpy.data.materials.new('m');m.use_nodes=True;t=m.node_tree;t.nodes.clear();o=t.nodes.new('ShaderNodeOutputMaterial');e=t.nodes.new('ShaderNodeEmission');i=t.nodes.new('ShaderNodeTexImage');i.image=bpy.data.images.load(img)
    t.links.new(e.outputs[0],o.inputs[0])
    if not vc:t.links.new(i.outputs[0],e.inputs[0]);return m
    g=t.nodes.new('ShaderNodeGamma');g.inputs[1].default_value=1/2.2;a=t.nodes.new('ShaderNodeVertexColor');a.layer_name='c';x=t.nodes.new('ShaderNodeMix');x.data_type='RGBA';x.blend_type='MULTIPLY';x.inputs[0].default_value=1;h=t.nodes.new('ShaderNodeGamma');h.inputs[1].default_value=2.2
    L=t.links.new;L(i.outputs[0],g.inputs[0]);L(g.outputs[0],x.inputs[6]);L(a.outputs[0],x.inputs[7]);L(x.outputs[2],h.inputs[0]);L(h.outputs[0],e.inputs[0]);return m
T=I.reshape(-1,3);sl=V[T[:,0],7].astype(int)
for s in np.unique(sl):
    f=T[sl==s].reshape(-1);me=bpy.data.meshes.new('s');me.from_pydata(list(zip(X[f],Y[f],Z[f])),[],np.arange(len(f)).reshape(-1,3).tolist());u=me.uv_layers.new();u.data.foreach_set('uv',(V[f,3:5]/512).reshape(-1));c=me.color_attributes.new('c','FLOAT_COLOR','CORNER');c.data.foreach_set('color',np.c_[V[f,8:11]/127.5,np.ones(len(f))].reshape(-1))
    q='/tmp/cm/sl%d.png'%s;SH.crop((s%8*256,s//8*256,s%8*256+256,s//8*256+256)).save(q);me.materials.append(emit(q,True));sc.collection.objects.link(bpy.data.objects.new('s',me))
g=bpy.data.meshes.new('g');g.from_pydata([(-237.5,-187.5,0),(237.5,-187.5,0),(237.5,187.5,0),(-237.5,187.5,0)],[],[(0,1,2,3)]);u=g.uv_layers.new();u.data.foreach_set('uv',[0,0,1,0,1,1,0,1]);g.materials.append(emit('/tmp/cm/gr.jpg',False));sc.collection.objects.link(bpy.data.objects.new('g',g))
c=bpy.data.cameras.new('c');co=bpy.data.objects.new('c',c);sc.collection.objects.link(co);sc.camera=co;c.clip_end=9000;c.sensor_fit='VERTICAL';c.sensor_height=24;c.lens=12/math.tan(math.radians(21))
sc.render.engine='CYCLES';sc.cycles.samples=6;sc.cycles.max_bounces=0;sc.view_settings.view_transform='Standard';sc.render.image_settings.file_format='JPEG'
def shot(name,x,y,S,yaw,pitch,W=1200,H=560,dist=12.6):
    k=475/32/S;e=Euler((math.radians(90-pitch),0,-math.radians(yaw)));co.rotation_euler=e;co.location=Vector((x+32.5,y-2.5,0))-(e.to_matrix()@Vector((0,0,-1)))*dist*k;sc.render.resolution_x=W;sc.render.resolution_y=H;sc.render.filepath=name;bpy.ops.render.render(write_still=True)
if __name__=='__main__':
    shot('/tmp/cm/x0.jpg',0,-10,.5,0,50);shot('/tmp/cm/x1.jpg',-60,-70,1,-5,50);shot('/tmp/cm/x2.jpg',60,-30,1.45,5,48)
