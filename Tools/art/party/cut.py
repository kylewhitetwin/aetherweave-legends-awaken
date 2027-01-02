from PIL import Image
import numpy as np
from scipy import ndimage as nd
I='/home/claude/muse_in/'
def clean(im):
    a=np.array(im.convert('RGBA')).astype(float); al=a[...,3]
    # white left over from the paper: near-white, unsaturated, touching the edge of the picture
    edge=nd.distance_transform_edt(al>40)
    rgb=a[...,:3]; mn=rgb.min(-1); mx=rgb.max(-1)
    white=(mn>205)&((mx-mn)<38)&(edge<9)
    al=np.where(white,0,al)
    solid=(al>235)&(nd.distance_transform_edt(al>235)>2)
    idx=nd.distance_transform_edt(~solid,return_distances=False,return_indices=True)
    near=rgb[idx[0],idx[1]]; m=(~solid)[...,None]; rgb=np.where(m,near,rgb)
    al=np.clip((nd.gaussian_filter(al,0.7)-70)*1.45,0,255)
    lab,n=nd.label(al>20); 
    if n: 
        s=nd.sum(np.ones_like(al),lab,range(1,n+1)); small=np.isin(lab,1+np.where(np.array(s)<260)[0]); al[small]=0
    return Image.fromarray(np.dstack([rgb,al]).astype('uint8'),'RGBA')
def grid(f,c,r):
    im=clean(Image.open(I+f)); w,h=im.size; out=[]
    a=np.array(im)[...,3]>20; lab,n=nd.label(nd.binary_dilation(a,iterations=14)); cells=[np.zeros(a.shape,bool) for _ in range(c*r)]
    for k in range(1,n+1):
        m=lab==k; y,x=nd.center_of_mass(m); cells[min(r-1,int(y/h*r))*c+min(c-1,int(x/w*c))]|=m
    for m in cells:
        b=np.array(im); b[...,3]=np.where(m,b[...,3],0); p=Image.fromarray(b,'RGBA'); out.append(p.crop(p.getbbox()))
    return out
if __name__=='__main__':
    names=dict(gifts_1=(2,2,'garlands turkeys monster kiln'),gifts_2=(3,2,'baskets water supper traders blankets atole'),gifts_3=(2,2,'gate moss bigwords dance'),party_small=(2,2,'jar reeds knot nets'),party_food=(3,2,'tamales cake fruit cups burner tortillas'),party_table=(1,1,'table'),party_garland=(1,1,'garland'))
    for f,(c,r,n) in names.items():
        for p,k in zip(grid(f+'.png',c,r),n.split()): p.save('/home/claude/cut/%s.png'%k); print(k,p.size)
