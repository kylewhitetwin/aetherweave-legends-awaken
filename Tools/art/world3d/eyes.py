import os,sys,math;os.environ.update(VIEW='full',LITE='1',GAME='1',FX='1');sys.path[:0]=['/tmp/cm','/tmp/wm']
import world3 as w,terra as t3
S=w.S;x,y=t3.PL['VII'];s=.060;w.at(x,y,s);b=list(w.XF);o=[]
for q,ww,t,k in((-15,-3,.16,1.0),(0,4,0,1.16),(15,-3,-.16,1.0)):
    X=[b[0]+q*s*S,b[1]+ww*s*S,b[2],s*2.35*k*S,t]
    for sg in(-1,1):
        p=(sg*1.08,-2.35,3.42);g,k_=math.cos(.42),math.sin(.42);p=(p[0],p[1]*g+p[2]*k_,p[2]*g-p[1]*k_);c,q_=math.cos(t),math.sin(t);u=(X[0]+X[3]*(p[0]*c-p[1]*q_),X[1]+X[3]*(p[0]*q_+p[1]*c),X[2]+X[3]*p[2]);o.append(tuple(round(v/S,2) for v in u))
print('EYES',', '.join('new Vector3(%sf, %sf, %sf)'%(a,c,b_) for a,b_,c in o))
k=w.mountain(*t3.VOL,2.9,3.1,0,True,.80,72,22)[3];print('TOP',[round(v/S,2) for v in k])
print('village ground',w.hgt(-2.6,10.8),'city',w.hgt(-12.2,5.0))
