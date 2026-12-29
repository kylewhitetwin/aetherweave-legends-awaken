#!/usr/bin/env python3
"""The grass on the chinampas' banks: tex_farm_grass + nrm_farm_grass (Kyle, 29 Dec: New World plants only; the old tile was
clover). Tiles both ways."""
import os, random, math, numpy as np, cv2
D=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/Aetherweave/Resources/Textures/Lodge3D/')
N=1024; K=2; rnd=random.Random(7)
img=np.full((N*K//2*1,N*K//2*1,3),(28,52,44),np.uint8); n=img.shape[0]; h=np.zeros((n,n),np.float32)
for i in range(9000):
    x,y=rnd.uniform(0,n),rnd.uniform(0,n); a=rnd.gauss(-math.pi/2,.75); L=rnd.uniform(34,92); d=i/9000; b=rnd.gauss(0,.5)
    g=rnd.random(); c=np.array([34+30*g,96+58*g,62+62*g])*(.5+.62*d); w=rnd.choice((3,4,5,6))
    p=[]
    for s in range(6): t=s/5; p.append((x+math.cos(a+b*t)*L*t,y+math.sin(a+b*t)*L*t))
    for ox in (-n,0,n):
        for oy in (-n,0,n):
            if not(-100<x+ox<n+100 and -100<y+oy<n+100): continue
            for s in range(5):
                q0=(int(p[s][0]+ox),int(p[s][1]+oy)); q1=(int(p[s+1][0]+ox),int(p[s+1][1]+oy)); t=s/5
                cv2.line(img,q0,q1,tuple(int(v) for v in np.clip(c*(.75+.45*t),0,255)),max(1,int(w*(1-t*.7))),cv2.LINE_AA); cv2.line(h,q0,q1,float(d*.7+.3*t),max(1,int(w*(1-t*.7))),cv2.LINE_AA)
cv2.imwrite(D+'tex_farm_grass.png',img)
b=cv2.GaussianBlur(np.pad(h,8,mode='wrap'),(0,0),1.6); gx=cv2.Sobel(b,cv2.CV_32F,1,0)[8:-8,8:-8]; gy=cv2.Sobel(b,cv2.CV_32F,0,1)[8:-8,8:-8]
v=np.dstack([np.ones_like(gx),gy*1.4,-gx*1.4]); v/=np.linalg.norm(v,axis=2,keepdims=True); cv2.imwrite(D+'nrm_farm_grass.png',((v*.5+.5)*255).astype(np.uint8))
