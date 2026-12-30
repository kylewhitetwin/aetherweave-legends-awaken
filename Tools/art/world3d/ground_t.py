"""Step B: the ground of the game's world as 8 x 5 pictures, light and every shadow baked in, seen straight from above. -> /tmp/wx/g_X_Y.png"""
import os,sys,math,pickle,time;sys.path[:0]=['/tmp/cm','/tmp/wm']
import bpy,numpy as np,terra as t3
from mathutils import Euler
SIZE=int(os.environ.get('SIZE','1024'));SPP=int(os.environ.get('SPP','10'));only=sys.argv[1:]
d=pickle.load(open('/tmp/wx/objs.pkl','rb'));S=.8;ZB=1.0
for o in list(bpy.data.objects):bpy.data.objects.remove(o)
sc=bpy.context.scene;D=bpy.data
src=open('/tmp/wm/scene3.py').read();a=src.index("def mat(n,");b=src.index("def obj(n,");exec("import random as _r\n"+src[a:b])
a=src.index("def bumpy(");b=src.index("sheet('land'");exec(src[a:b])
V=[];F=[];n=0
for o in d['O'].values():V.append(o['V']*S);F+=[tuple(int(i)+n for i in f) for f in o['F']];n+=len(o['V'])
me=D.meshes.new('all');me.from_pydata(np.concatenate(V).tolist(),[],F);ob=D.objects.new('all',me);sc.collection.objects.link(ob);ob.visible_camera=False;me.materials.append(mat('grey',col=(.35,.30,.22)))
L=D.lights.new('s','SUN');L.energy=2.9;L.angle=.05;L.color=(1,.88,.70);lo=D.objects.new('s',L);lo.rotation_euler=(math.radians(46),0,math.radians(-48));sc.collection.objects.link(lo)
wd=D.worlds.new('w');sc.world=wd;wd.use_nodes=True;bg=wd.node_tree.nodes['Background'];bg.inputs[0].default_value=(.72,.66,.72,1);bg.inputs[1].default_value=.30
cam=D.cameras.new('c');cam.type='ORTHO';cam.ortho_scale=8*S;cam.clip_end=50;co=D.objects.new('c',cam);sc.collection.objects.link(co);sc.camera=co
sc.render.engine='CYCLES';sc.cycles.use_denoising=True;sc.cycles.max_bounces=3;sc.cycles.diffuse_bounces=2;sc.cycles.glossy_bounces=1;sc.cycles.sample_clamp_indirect=4;sc.view_settings.view_transform='Standard';sc.render.use_persistent_data=True;sc.render.image_settings.file_format='PNG';sc.render.resolution_x=sc.render.resolution_y=SIZE;sc.cycles.samples=SPP
lin=lambda c:np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
PR=dict(II=1.3,III=1.45,IV=1.6,V=1.75,VII=1.85,VIII=1.35,IX=1.5,X=1.85);FL=[(t3.PL[k],PR[k]) for k in PR]
def mixa(A,B_,t):return A*(1-t)+B_*t
mL=bumpy(mat('land',vc=True,rough=.95),5,.35,.02);mS=bumpy(mat('sea',vc=True,rough=1.0,spec=.0),3.2,.12,.03)
def ground(x0,y0,x1,y1,N):
    gx_,gy_=np.meshgrid(np.linspace(x0,x1,N),np.linspace(y0,y1,N));T=t3.build(gx_,gy_,1.0,FL);h=T['h'];C=T['c'].copy();sc_=lambda *q:np.array(q)[:,None,None];st=(x1-x0)/(N-1)
    gy,gx=np.gradient(h,st,st);sl=np.hypot(gx,gy);nz=t3.fbm(gx_*3.1,gy_*3.1,81,3);ss=t3.ss
    clf=ss((sl-1.0+.35*nz)/.45)*(T['mesa']<.08)*(T['pk']<.35);C=mixa(C,sc_(.62,.48,.34)*(1+.18*nz),clf)
    sand=ss((.46+.12*nz-T['sd'])/.10)*ss((.24-h)/.08);C=mixa(C,sc_(.97,.87,.63)*(1+.05*nz),sand)
    bank=(T['sd']>.5)*ss((.075-h)/.03);C=mixa(C,sc_(.80,.70,.46),bank*.8)
    rw=.11;road=ss((rw+.03*nz-T['rod'])/.05);C=mixa(C,sc_(.95,.84,.62)*(1+.07*nz),road*.95);rim_=np.exp(-((T['rod']-rw-.03)/.03)**2)*.45;C=mixa(C,sc_(.55,.40,.25),rim_*(h>0));C=np.clip(C*1.13,0,1)
    W_=t3.water(gx_,gy_,T);F=(np.arange(N-1)[:,None]*N+np.arange(N-1)[None]).reshape(-1);F=np.stack([F,F+1,F+N+1,F+N],1);out=[]
    for n,z,col,m,keep in(('land',.012+h*S,C,mL,h>-.12),('sea',np.full_like(h,.012),W_,mS,h<.03)):
        f=F[keep.reshape(-1)[F].any(1)]
        if not len(f):continue
        me=D.meshes.new(n);P=np.stack([gx_*S,gy_*S,z],-1).reshape(-1,3);me.vertices.add(len(P));me.vertices.foreach_set('co',P.reshape(-1).astype(np.float32));me.loops.add(len(f)*4);me.loops.foreach_set('vertex_index',f.reshape(-1));me.polygons.add(len(f));me.polygons.foreach_set('loop_start',np.arange(len(f))*4);me.polygons.foreach_set('use_smooth',np.ones(len(f),bool));me.update(calc_edges=True)
        a=me.color_attributes.new('c','FLOAT_COLOR','POINT');a.data.foreach_set('color',np.concatenate([lin(np.clip(col,0,1)),np.ones((1,N,N))]).transpose(1,2,0).reshape(-1).astype(np.float32));me.materials.append(m);o=D.objects.new(n,me);sc.collection.objects.link(o);out.append(o)
    return out
for ty in range(5):
    for tx in range(8):
        k='%d_%d'%(tx,ty)
        if only and k not in only:continue
        if not only and os.path.exists('/tmp/wx/g_%s.png'%k):continue
        t=time.time();x0,y0=-32+tx*8,-20+ty*8;M=1.2;os_=ground(x0-M,y0-M,x0+8+M,y0+8+M,760);co.location=((x0+4)*S,(y0+4)*S,20);ob.hide_render=False;sc.cycles.samples=SPP;sc.render.resolution_x=sc.render.resolution_y=SIZE;sc.render.filepath='/tmp/wx/a_%s.png'%k;bpy.ops.render.render(write_still=True)
        ob.hide_render=True;sc.cycles.samples=5;sc.render.resolution_x=sc.render.resolution_y=SIZE//2;sc.render.filepath='/tmp/wx/b_%s.png'%k;bpy.ops.render.render(write_still=True)
        from PIL import Image
        A_=np.asarray(Image.open('/tmp/wx/a_%s.png'%k).convert('RGB'),float);B_=np.asarray(Image.open('/tmp/wx/b_%s.png'%k).convert('RGB').resize((SIZE,SIZE),Image.BICUBIC),float)   # never black under a building: at least the ground in soft shade
        Image.fromarray(np.maximum(A_,B_*.62).clip(0,255).astype('uint8')).save('/tmp/wx/g_%s.png'%k)
        for o in os_:m=o.data;D.objects.remove(o);D.meshes.remove(m)
        print('TILE',k,round(time.time()-t,1),flush=True)
print('GROUND DONE',flush=True)
