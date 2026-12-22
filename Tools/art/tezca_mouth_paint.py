import numpy as np, sys
from PIL import Image, ImageFilter
d=np.load('/tmp/rig/mouthdata.npy',allow_pickle=True).item(); v,uv,f=d['v'],d['uv'],d['f']
src=np.array(Image.open('/tmp/rig/headtex.jpg').convert('RGB')).astype(float); H,W=src.shape[:2]
out=src.copy()
cen=v[f].mean(1)
n=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]]); n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-12
region=(cen[:,2]>0.16)&(np.abs(cen[:,0])<0.06)&(cen[:,1]>0.725)&(cen[:,1]<0.79)&(n[:,2]>0.2)
print('faces',region.sum())
# texel density
A3=np.linalg.norm(np.cross(v[f[region,1]]-v[f[region,0]],v[f[region,2]]-v[f[region,0]]),axis=1)/2
P=uv[f[region]]*[W,H]; e1=P[:,1]-P[:,0]; e2=P[:,2]-P[:,0]; A2=np.abs(e1[:,0]*e2[:,1]-e1[:,1]*e2[:,0])/2
dens=np.sqrt(A2.sum()/A3.sum()); print('px per unit',dens.round(), 'px per mm(model)',(dens/1000).round(2))
# gather all pixels of region faces with their 3D positions
pix=[];pos=[]
for fi in np.where(region)[0]:
    T=uv[f[fi]]*[W,H]; V=v[f[fi]]
    x0,y0=np.floor(T.min(0)).astype(int); x1,y1=np.ceil(T.max(0)).astype(int)
    xs,ys=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1)); q=np.c_[xs.ravel()+.5,ys.ravel()+.5]
    a,b,c=T; den=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
    if abs(den)<1e-9: continue
    l1=((b[1]-c[1])*(q[:,0]-c[0])+(c[0]-b[0])*(q[:,1]-c[1]))/den
    l2=((c[1]-a[1])*(q[:,0]-c[0])+(a[0]-c[0])*(q[:,1]-c[1]))/den
    l3=1-l1-l2; m=(l1>=-0.02)&(l2>=-0.02)&(l3>=-0.02)
    q=q[m]; L=np.c_[l1[m],l2[m],l3[m]]
    pix.append(q.astype(int)); pos.append(L@V)
pix=np.vstack(pix); pos=np.vstack(pos)
pix[:,0]=np.clip(pix[:,0],0,W-1); pix[:,1]=np.clip(pix[:,1],0,H-1)
colr=src[pix[:,1],pix[:,0]]
R,G,B=colr.T
pinkish=(R-G>45)&(R>120)&(pos[:,1]<0.7795)            # tongue and its dark-red outline, below the nose
dark=(R+G+B<300)&(pos[:,1]<0.776)&(np.abs(pos[:,0])<0.03)  # mouth outline
fur=((R+G+B)>600)&((R-G)<35)&(pos[:,1]<0.776)&(pos[:,1]>0.735)
cream=np.median(colr[fur],0) if fur.sum()>20 else np.array([238,222,200.])
print('pink px',pinkish.sum(),'dark px',dark.sum(),'cream',cream.round(), 'fur px', fur.sum())
lum=colr@[0.3,0.59,0.11]
lipline=(pos[:,1]>0.738)&(pos[:,1]<0.7795)&(np.abs(pos[:,0])<0.050)&(lum<(np.array([235,203,167])@[0.3,0.59,0.11])-18)
rep=pinkish|dark|lipline
# fill with cream, with a soft blend weight by distance from the edge (simple: full replace, then blur later)
out[pix[rep,1],pix[rep,0]]=cream
# smile: front-projected curve (x,y)
def curve():
    pts=[np.array([0,0.7805]),np.array([0,0.7770])]
    path=[np.linspace(pts[0],pts[1],20)]
    for s in (-1,1):
        t=np.linspace(0,1,60)
        x=s*(0.0105-0.0105*np.cos(np.pi*t)); y=0.7770-0.0055*np.sin(np.pi*t)
        path.append(np.c_[x,y])
        # tiny upturn at the corner
        t2=np.linspace(0,1,10); path.append(np.c_[s*(0.021+0.002*t2),0.7770+0.0012*t2])
    return np.vstack(path)
C=curve()
xy=pos[:,:2]
from scipy.spatial import cKDTree
dist,_=cKDTree(C).query(xy)
lw=0.00085
DRAW=False  # owner, 21 Dec: tongue erased only, no smile line or fang
line=(dist<lw)&DRAW
# fang under the right lobe (+x), a small rounded triangle pointing down
fx,ftop,fbot,fw=0.0115,0.7715,0.7650,0.0034
in_fang=DRAW&(xy[:,1]<=ftop)&(xy[:,1]>=fbot)&(np.abs(xy[:,0]-fx)<=fw*(xy[:,1]-fbot)/(ftop-fbot)+0.0004)
fang_edge=DRAW&(xy[:,1]<=ftop+0.0007)&(xy[:,1]>=fbot-0.0007)&(np.abs(xy[:,0]-fx)<=fw*(xy[:,1]-fbot)/(ftop-fbot)+0.0011)&~in_fang
ink=np.array([70,40,38.])
out[pix[fang_edge,1],pix[fang_edge,0]]=out[pix[fang_edge,1],pix[fang_edge,0]]*0.35+ink*0.65
out[pix[in_fang,1],pix[in_fang,0]]=[252,250,244]
# antialiased line
a=np.clip(1-(dist-lw*0.5)/(lw*0.6),0,1)[:,None]
m=(dist<lw*1.2)&DRAW
out[pix[m,1],pix[m,0]]=out[pix[m,1],pix[m,0]]*(1-a[m])+ink*a[m]
# the gaps between texture pieces next to the tongue still hold its colour and bleed in at the seams: clean them
from PIL import ImageDraw
cov=Image.new('L',(W,H),0); dr=ImageDraw.Draw(cov)
for tri in uv[f]*[W,H]: dr.polygon([tuple(p) for p in tri],fill=255)
covered=np.array(cov)>0
repm=np.zeros((H,W),np.uint8); repm[pix[rep,1],pix[rep,0]]=255
band=(np.array(Image.fromarray(repm).filter(ImageFilter.MaxFilter(11)))>0)&~covered
Rr,Gg=out[...,0],out[...,1]
gap=band&(Rr-Gg>40)&(Rr>110)
out[gap]=cream
print('gap px',gap.sum())
# soften only the repainted area slightly
img=Image.fromarray(out.clip(0,255).astype(np.uint8))
mask=np.zeros((H,W),np.uint8); mask[pix[rep,1],pix[rep,0]]=255
blur=img.filter(ImageFilter.GaussianBlur(0.8)); mk=Image.fromarray(mask).filter(ImageFilter.MaxFilter(3))
final=Image.composite(blur,img,mk)
# re-stamp line and fang crisp over the blur
fa=np.array(final).astype(float)
fa[pix[m,1],pix[m,0]]=out[pix[m,1],pix[m,0]]; fa[pix[in_fang,1],pix[in_fang,0]]=out[pix[in_fang,1],pix[in_fang,0]]; fa[pix[fang_edge,1],pix[fang_edge,0]]=out[pix[fang_edge,1],pix[fang_edge,0]]
Image.fromarray(fa.clip(0,255).astype(np.uint8)).save('/tmp/rig/headtex_smile.jpg',quality=95)
zone=(pos[:,1]>0.752)&(pos[:,1]<0.7795)&(np.abs(pos[:,0])<0.034)
L2=fa[pix[zone,1],pix[zone,0]]@[0.3,0.59,0.11]
print('zone px',zone.sum(),'lum pct',np.percentile(L2,[1,5,25,50,75]).round(1))
# test: flat cream over the whole zone, to see if the traces are shading
t=fa.copy(); t[pix[zone,1],pix[zone,0]]=cream; Image.fromarray(t.clip(0,255).astype(np.uint8)).save('/tmp/rig/headtex_flat.jpg',quality=95)
print('line px',m.sum(),'fang px',in_fang.sum())

# the normal map has the old mouth's creases pressed in: flatten it over the mouth area (and its gaps between texture pieces)
nrm=np.array(Image.open('/tmp/rig/tex/tezca_mobile_glb_Mesh_0_normal.jpg').convert('RGB')).astype(float)
zm=np.zeros((H,W),np.uint8)
zone2=(pos[:,1]>0.736)&(pos[:,1]<0.7800)&(np.abs(pos[:,0])<0.052)
zm[pix[zone2,1],pix[zone2,0]]=255
zm=np.maximum(zm,np.array(Image.fromarray(repm).filter(ImageFilter.MaxFilter(11))))
soft=np.array(Image.fromarray(zm).filter(ImageFilter.GaussianBlur(2.5))).astype(float)/255.0
flat=np.array([128,128,255.])
nrm2=nrm*(1-soft[...,None])+flat*soft[...,None]
Image.fromarray(nrm2.clip(0,255).astype(np.uint8)).save('/tmp/rig/headnrm_clean.jpg',quality=95)
print('normal px flattened',int((soft>0.5).sum()))
