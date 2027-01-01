import cv2,os,json,numpy as np
R='/home/claude/aetherweave-legends-awaken/Assets/Aetherweave/'; O='/tmp/wp/out/'
# box as shares of the picture: x0,y0,x1,y1
G={'Resources/Costumes/Full/marrek_lantern-boatman.png':[(.80,.20,1,.42,150)],'Resources/HomeCutouts/marrek_lantern-boatman.png':[(.78,.36,1,.64,165)],
'Resources/Costumes/Full/corin_sun-festival-medic.png':[(.88,.385,1,.50,185),(.70,.52,1,1,205)],'Resources/HomeCutouts/corin_sun-festival-medic.png':[(.89,.66,1,.90,185)],'Art/FullBody/corin.png':[(.86,.52,1,.685,185)],'Resources/Costumes/Full/corin_plague-doctor.png':[(.84,.50,1,.70,185)]}
def run(f):
    im=cv2.imread(O+f if os.path.exists(O+f) else R+f,-1); h,w=im.shape[:2]
    for x0,y0,x1,y1,lo in G[f]:
        s=np.s_[int(y0*h):int(y1*h),int(x0*w):int(x1*w)]; v=im[s].astype('f4'); mn=v[...,:3].min(-1); mx=v[...,:3].max(-1); m=((v[...,3]>0)&(mn>lo)&(mx>225)).astype('u1'); m=cv2.morphologyEx(m,cv2.MORPH_OPEN,np.ones((2,2),'u1')); n,lab,st,_=cv2.connectedComponentsWithStats(m,connectivity=4); k=np.isin(lab,[i for i in range(1,n) if st[i,4]>25])
        t=np.clip((252-mn)/255,0,1); a=np.clip(t*1.7,0,1); col=np.clip((v[...,:3]-255*(1-np.maximum(t,.02)[...,None]))/np.maximum(t,.02)[...,None],0,255); warm=np.array([90,170,255],'f4'); col=col*.5+warm*.5
        soft=cv2.GaussianBlur(k.astype('f4'),(0,0),1.0); v[k,:3]=col[k]; v[k,3]=(v[...,3]*a)[k]; o=im[s].astype('f4'); H=v.shape[0]; r=np.clip(np.arange(H)/(H*.22),0,1)[:,None,None]; im[s]=(o*(1-r)+v*r).astype('u1')
    os.makedirs(os.path.dirname(O+f),exist_ok=True); cv2.imwrite(O+f,im,[cv2.IMWRITE_PNG_COMPRESSION,9])
for f in G: run(f)
from PIL import Image
L=[(f,1) for f in G]+[(f,1) for f in('Resources/HomeCutouts/corin.png','Resources/HomeCutouts/corin_plague-doctor.png','Resources/HomeCutouts/corin_sun-festival-medic.png','Resources/Reactions/corin_pleased.png','Resources/Sides/corin_full_l.png','Resources/Sides/corin_full_r.png','Resources/BattleSprites/corin_chibi/idle.png','Resources/BattleSprites/corin_chibi/ultimate.png','Resources/Costumes/Full/toma_sun-festival-lantern.png')]
W=Image.new('RGB',(7*330,2*480))
for i,(f,_) in enumerate(L[:14]):
    p=O+f if os.path.exists(O+f) else R+f
    if not os.path.exists(p): continue
    im=Image.open(p).convert('RGBA'); q=Image.new('RGBA',im.size,(40,40,90,255)); q.alpha_composite(im); w,h=im.size; 
    if 'Full' in f or 'FullBody' in f: q=q.crop((int(.55*w),int(.15*h),w,int(.75*h)))
    q.thumbnail((326,476)); W.paste(q.convert('RGB'),(i%7*330,i//7*480))
W.save('m2.png')
