"""One still per place plus, for every pixel, where in the world it lies: fx.py paints the moving effects on top."""
import os,sys
SH=dict(olmec=('c7',(9.6,1.75),42,6.6),intipacha=('c8',(14.1,-12.1),46,9.0),village=('c2',(-2.5,10.5),44,5.6),volcano=('c12',(-19.6,9.3),40,8.6),forest=('c9',(23.9,-13.7),46,7.2),desert=('c10',(-1.0,1.3),44,8.6),city=('c1',(-12.2,4.8),46,6.6),whole=('whole',(-3.2,-3.2),53,14.9))
n=sys.argv[1];v,(lx,ly),pit,dist=SH[n];os.environ.update(VIEW=v,FX='1',FINE='1');sys.argv=['x','none']
import scene3 as s,numpy as np,math,time
from mathutils import Vector
w=s.w;s.co.data.dof.use_dof=False
if n=='desert':s.lo.rotation_euler=(math.radians(62),0,math.radians(-58));s.L.energy=3.6;s.L.color=(1,.78,.52)
look=w.paper(lx,ly);W,H=1280,720;s.shot('/tmp/wm/fx_%s.png'%n,0,pit,dist,look,W,H,int(os.environ.get('SPP','40')))
s.bpy.context.view_layer.update();dg=s.bpy.context.evaluated_depsgraph_get();o=s.co.location.copy();M=s.co.matrix_world.to_3x3();T=math.tan(math.radians(21));Z=np.zeros((H,W),np.float32);t0=time.time()
D=np.zeros((H,W,3),np.float32)
for j in range(H):
    for i in range(W):
        d=(M@Vector((((i+.5)/W*2-1)*T*W/H,(1-(j+.5)/H*2)*T,-1))).normalized();D[j,i]=d;h=s.sc.ray_cast(dg,o,d);Z[j,i]=(h[1]-o).length if h[0] else 99
np.savez('/tmp/wm/fx_%s.npz'%n,Z=Z,D=D,o=np.array(o),M=np.array(M),S=w.S,C=np.array(w.C),HX=w.HX,HZ=w.HZ);print('RAYS',time.time()-t0)
