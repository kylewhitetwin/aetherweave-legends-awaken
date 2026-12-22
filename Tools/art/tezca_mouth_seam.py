import numpy as np
from PIL import Image, ImageFilter
src_code=open('/tmp/mouth3.py').read()
exec(src_code.split("colr=src[pix[:,1],pix[:,0]]")[0])     # geometry: v,uv,f,pix,pos,W,H
base=np.array(Image.open('/tmp/rig/headtex_smile.jpg').convert('RGB')).astype(float)   # the erased face
# the fold, symmetric (averaged from the depth map), |x| -> y
ax=np.array([0.0,0.006,0.009,0.012,0.015,0.018,0.021,0.024,0.027,0.030,0.033])
ay=np.array([0.7748,0.7744,0.7734,0.7726,0.7724,0.7728,0.7736,0.7745,0.7762,0.7774,0.7781])
from scipy.interpolate import CubicSpline
cs=CubicSpline(ax,ay)
pts=[];alpha=[]
for s in (-1,1):
    t=np.linspace(0,0.033,160)
    pts.append(np.c_[s*t,cs(t)]); alpha.append(np.clip((0.033-t)/0.010,0,1))   # fades out toward the corners
t=np.linspace(0,1,40)
pts.append(np.c_[np.zeros_like(t),0.7748+(0.7803-0.7748)*t]); alpha.append(np.clip((1-t)/0.35,0,1))   # down from the nose, fading in
P=np.vstack(pts); A=np.concatenate(alpha)
from scipy.spatial import cKDTree
dist,idx=cKDTree(P).query(pos[:,:2])
lw=0.0008
a=np.clip(1-(dist-lw*0.4)/(lw*0.7),0,1)*A[idx]*0.6
ink=np.array([112,72,58.])
out=base.copy()
m=a>0.01
out[pix[m,1],pix[m,0]]=out[pix[m,1],pix[m,0]]*(1-a[m,None])+ink*a[m,None]
Image.fromarray(out.clip(0,255).astype(np.uint8)).save('/tmp/rig/headtex_seam.jpg',quality=95)
print('seam px',m.sum())
