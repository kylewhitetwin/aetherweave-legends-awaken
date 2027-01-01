import cv2,os,json,numpy as np,sys; sys.path.insert(0,'/home/claude/aetherweave-legends-awaken/Tools/art'); import white_gaps as g
R='/home/claude/aetherweave-legends-awaken/Assets/Aetherweave/'; O='/tmp/wp/out/'
def rd(f): return cv2.imread(O+f if os.path.exists(O+f) else R+f,-1)
def wr(f,im): os.makedirs(os.path.dirname(O+f),exist_ok=True); cv2.imwrite(O+f,im,[cv2.IMWRITE_PNG_COMPRESSION,9])
def soft(im,kill):
    im[kill]=0; e=(cv2.dilate(kill.astype('u1'),np.ones((3,3),'u1'))>0)&~kill; im[e,3]=(im[e,3]*.6).astype('u1'); return im
for f in json.load(open('slivers.json')):
    im=rd(f); a=im[...,3]; n,lab,st,_=cv2.connectedComponentsWithStats((a>20).astype('u1'),connectivity=8); w=a.shape[1]; big=st[1:,4].max(); k=np.zeros(a.shape,bool)
    for i in range(1,n):
        if st[i,4]<big*.02 and (st[i,0]<=1 or st[i,0]+st[i,2]>=w-1): k|=lab==i
    k=cv2.dilate(k.astype('u1'),np.ones((3,3),'u1'))>0; keep=cv2.dilate((lab==1+st[1:,4].argmax()).astype('u1'),np.ones((3,3),'u1'))>0; im[k&~keep]=0; wr(f,im)
def floor(f,y0,lo,sp):
    im=rd(f); c=im[...,:3].astype('i2'); mn,mx=c.min(-1),c.max(-1); m=(im[...,3]>0)&(mn>lo)&(mx-mn<sp); m[:int(y0*im.shape[0])]=False; n,lab,st,_=cv2.connectedComponentsWithStats(m.astype('u1'),connectivity=8); k=np.isin(lab,[i for i in range(1,n) if st[i,4]>12]); k=cv2.morphologyEx(k.astype('u1'),cv2.MORPH_CLOSE,np.ones((5,5),'u1'))>0; im=soft(im,k&(mn>lo-60)); n,lab,st,_=cv2.connectedComponentsWithStats((im[...,3]>15).astype('u1'),connectivity=8); s=[i for i in range(1,n) if st[i,4]<400 and st[i,1]>y0*im.shape[0]]; im[np.isin(lab,s)]=0; wr(f,im)
floor('Resources/Costumes/Full/garrick_arena-pit-champion.png',.925,92,100)
floor('Resources/Costumes/Full/jasper_aztec-temple-runner.png',.90,205,30)
f='Art/Weapons/wpn_sig_kusi.png'; im=rd(f); c=im[...,:3].astype('i2'); b,gg,r=c[...,0],c[...,1],c[...,2]; mn=c.min(-1); m=(im[...,3]>0)&(mn>150)&(b>=r-2); reach=(im[...,3]<40).astype('u1')
for _ in range(14): reach|=(cv2.dilate(reach,np.ones((3,3),'u1'))&m.astype('u1'))
wr(f,soft(im,(reach>0)&m))
f='Resources/BattleSprites/pip_chibi/downed.png'; im=rd(f); n,lab,st,_=cv2.connectedComponentsWithStats((im[...,3]>20).astype('u1'),connectivity=8); k=lab!=1+st[1:,4].argmax(); im[k&(lab>0)]=0; wr(f,im)
for f in('Resources/Costumes/Full/lumen_comet-herald.png','Resources/Costumes/Full/lumen_royal-court-minstrel.png'):
    im=rd(f); h,w=im.shape[:2]; print(f,w,h); x0,y0,x1,y1=(int(.70*w),int(.34*h),int(.99*w),int(.49*h)); c=im[...,:3].astype('i2'); hi=((c.max(-1)>=235)&(c.min(-1)>(190 if 'comet' in f else 150))&(im[...,3]>0)); B=np.zeros_like(hi); B[y0:y1,x0:x1]=True; n,lab,st,_=cv2.connectedComponentsWithStats((hi&B).astype('u1'),connectivity=8); k=np.isin(lab,[i for i in range(1,n) if i==1+st[1:,4].argmax() or (st[i,4]>10 and x0+0<=st[i,0] and st[i,0]+st[i,2]<(.90 if 'comet' in f else .86)*w)])
    v=im.astype('f4'); mnf=v[...,:3].min(-1); lo=170. if 'comet' in f else 130.; t=np.clip((253-mnf)/(253-lo),.0,1)**.8*.9+.06; col=np.clip((v[...,:3]-255*(1-t[...,None]))/t[...,None],0,255); tint=np.array([240,250,180] if 'comet' in f else [150,215,255],'f4'); col=np.maximum(col,tint*.85)
    v[k,:3]=col[k]; v[k,3]=v[k,3]*t[k]; im=v.astype('u1'); print(int(k.sum())); wr(f,im)
