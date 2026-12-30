"""Step A of the game's world: every building, tree and bridge once, in world units, with what it stands on. -> /tmp/wx/objs.pkl"""
import os,sys,math,pickle,time;os.environ.update(VIEW='full',LITE='1',GAME='1',FX='1');sys.path[:0]=['/tmp/cm','/tmp/wm']
import numpy as np,world3 as w,city,terra as t3
S=w.S;O={}
for n,(V,F,U,C,_) in city.M.items():
    O[n]=dict(V=(np.array(V,np.float32)/S),F=F,U=np.array(U,np.float32),C=np.array(C,np.float32)[:,:3],A=np.array(w.TAG[n]));assert len(w.TAG[n])==len(F),n
def lump(name,V,F,col,a,smooth=True):
    w.anchor(*a);V=np.array(V,np.float32)/S;O[name]=dict(V=V,F=[tuple(f) for f in F],U=None,C=None,VC=np.array(col,np.float32),A=np.full(len(F),len(w.ANC)-1))
for i,(V,F,zz,yy) in enumerate(w.SMOOTH):
    cc=[]
    for z_ in zz:q=min(1,max(0,z_/4.5));cc.append((.13+.10*q-.05*max(0,.22-q),.16+.10*q,.18+.10*q-.10*max(0,.25-q)))
    lump('head%d'%i,V,F,cc,(*t3.PL['VII'],0))
for i,(p,q) in enumerate(((t3.VOL,(2.9,3.1,0,True,.80,72,22)),(t3.VOL2,(2.0,1.9,4.4,False,.86,48,16)))):
    v,f,col,k=w.mountain(*p,*q);lump('vol%d'%i,v,f,[c for c,_ in col],(*p,0));O['vol%d'%i]['lava']=np.array([l for _,l in col],np.float32)
if 1:
    va,vb,vh=k0=w.mountain(*t3.VOL,2.9,3.1,0,True,.80,72,22)[3];lump('crater',[(va+math.cos(i*.4488)*.31*S,vb+math.sin(i*.4488)*.31*S,vh+.004) for i in range(14)],[tuple(range(14))],[(1.0,.25,.02)]*14,(*t3.VOL,0));O['crater']['lava']=np.ones(14,np.float32)
A=np.array(w.ANC,np.float32);Y0=np.array([w.hgt(x,y) for x,y,_ in w.ANC],np.float32)
# single pieces the game places itself: Aldent's ship, a camp of his, a canoe, a whale, each round its own middle
P={}
def piece(n,f,x,y,z0):
    city.M.clear();w.TAG.clear();w.GAME=False;f();q={}
    for m,(V,F,U,C,_) in city.M.items():
        V=np.array(V,np.float32)/S
        if len(V):V-=np.array([x,y,z0],np.float32);q[m]=dict(V=V,F=F,U=np.array(U,np.float32),C=np.array(C,np.float32)[:,:3],A=np.zeros(len(F),int))
    P[n]=q
piece('ship',lambda:w.ship(-9,-6.4,0,.046),-9,-6.4,0);cx,cy=-18.6,-2.6;piece('camp',lambda:w.camp(cx,cy),cx,cy,w.hgt(cx,cy))
def canoe():w.at(-9,-6.4,.075);city.canoe(0,0,0)
piece('canoe',canoe,-9,-6.4,0);piece('whale',lambda:w.whale(-7.4,-17.4,0),-7.4,-17.4,0)
for n,q in P.items():print(n,sum(sum(len(f)-2 for f in o['F']) for o in q.values()),[ (round(float(min(o['V'][:,i].min() for o in q.values())),2),round(float(max(o['V'][:,i].max() for o in q.values())),2)) for i in range(3)])
pickle.dump(dict(P=P,O=O,A=A,Y0=Y0,W=(w.HX/S,w.HZ/S),h=w.T['h']*w.ZB,sd=w.T['sd'],gx=w.gx_[0]/S,gy=w.gy_[:,0]/S),open('/tmp/wx/objs.pkl','wb'))
tot=0
for n,o in O.items():t=sum(len(f)-2 for f in o['F']);tot+=t
by={}
for n,o in O.items():
    for f,a in zip(o['F'],o['A']):by[int(A[a][2])]=by.get(int(A[a][2]),0)+len(f)-2
print('TOTAL',tot,'by kind',by,'anchors',len(A))
