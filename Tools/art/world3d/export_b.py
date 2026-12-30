"""Step C: bakes light and shade into the buildings' colours and writes the game's files: world_model, world_model_tex, world_land."""
import sys,math,gzip,struct,pickle,time,json;sys.path[:0]=['/tmp/cm','/tmp/wm']
import bpy,numpy as np,spots as SP,terra as t3
from mathutils import Vector,Euler;from mathutils.bvhtree import BVHTree
from PIL import Image
OUT=(sys.argv[1] if len(sys.argv)>1 else '/tmp/wx/out')+'/';import os;os.makedirs(OUT,exist_ok=True)
d=pickle.load(open('/tmp/wx/objs.pkl','rb'));O,ANC,Y0=d['O'],d['A'],d['Y0'];h=d['h'];gx,gy=d['gx'],d['gy']
# what casts shade: everything, and the ground
V=[];F=[];n=0
for o in O.values():V.append(o['V']);F+=[tuple(int(i)+n for i in f) for f in o['F']];n+=len(o['V'])
st=3;X,Y=np.meshgrid(gx[::st],gy[::st]);H=np.maximum(h[::st,::st],0)+.012/.8;nx,ny=X.shape[1],X.shape[0];V.append(np.stack([X,Y,H],-1).reshape(-1,3));q=(np.arange(ny-1)[:,None]*nx+np.arange(nx-1)[None]).reshape(-1)
F+=[(int(a)+n,int(a)+n+1,int(a)+n+nx+1,int(a)+n+nx) for a in q];VV=np.concatenate(V).tolist();BV=BVHTree.FromPolygons(VV,F);print('bvh',len(F))
sun=Euler((math.radians(46),0,math.radians(-48))).to_matrix()@Vector((0,0,1));dirs=[]
for i in range(9):
    z=(i+.5)/9;a=i*2.39996;q=math.sqrt(1-z*z);dirs.append(Vector((math.cos(a)*q,math.sin(a)*q,z)))
NAMES=sorted({k for k in O if O[k]['U'] is not None}|{k for q in d['P'].values() for k in q})+['plain'];print(len(NAMES),NAMES);SM={'leaf'}
def light(p,N,e):
    o=p+N*e;lam=max(0,N.dot(sun));vis=0
    if lam>0:vis=0 if BV.ray_cast(o,sun,30)[0] else 1
    ao=0;w=0
    for dd in dirs:
        if dd.dot(N)<=0:dd=dd-2*dd.dot(N)*N
        c=dd.dot(N);w+=c;hh=BV.ray_cast(o,dd,1.2)
        if dd.z>0:ao+=c if hh[0] is None else c*min(1,hh[3]/1.2)*.8
        else:ao+=c*(.45 if hh[0] is None else .25)
    ao/=w;return [.86*lam*vis*s+.50*a*ao+.10*b*(.4+.6*ao) for s,a,b in zip((1,.93,.80),(.72,.78,.92),(1,.85,.6))]
def bake(O):
    rows=[];tris=[];nv=0;t0=time.time();cache={}
    for name,o in O.items():
        P=o['V'];smooth=name in SM or o['U'] is None;si=NAMES.index(name) if o['U'] is not None else NAMES.index('plain')
        A=[Vector(p) for p in P.tolist()];k=0
        if smooth:
            N=[Vector() for _ in A]
            for f in o['F']:
                c=(A[f[1]]-A[f[0]]).cross(A[f[2]]-A[f[0]])
                for i in f:N[i]=N[i]+c
            # tree clumps are open below: their normals must point out and up
            Lt=[light(p,(m.normalized() if m.length>1e-12 else Vector((0,0,1))),.012) for p,m in zip(A,N)]
        vid={}
        for fi,f in enumerate(o['F']):
            a=int(o['A'][fi]);ids=[];uu=o['U'][k:k+len(f)] if o['U'] is not None else None;cc=o['C'][k:k+len(f)] if o['C'] is not None else None;k+=len(f)
            if uu is not None:fu=np.floor(uu.min(0))
            if not smooth:
                nn=Vector()
                for i in range(len(f)):nn+=A[f[i]].cross(A[f[(i+1)%len(f)]])
                c=sum((A[i]-A[f[0]] for i in f),Vector())/len(f)+A[f[0]];nn=(A[f[1]]-A[f[0]]).cross(A[f[2]]-A[f[0]]) if len(f)<5 else nn
                if nn.length<1e-13:continue
                nn.normalize()
            for j,i in enumerate(f):
                if smooth:L=Lt[i]
                else:
                    p=A[i]+(c-A[i])*.12;key=(round(A[i].x*250),round(A[i].y*250),round(A[i].z*250),round(nn.x*4),round(nn.y*4),round(nn.z*4));L=cache.get(key)
                    if L is None:L=cache[key]=light(p,nn,.006)
                if cc is not None:col=[cc[j][q]*L[q] for q in range(3)];u,v=((uu[j]-fu)*512)
                else:
                    b=o['VC'][i];g=1.35;lv=o['lava'][i] if 'lava' in o else 0;col=[b[q]*L[q]*g*(1-min(1,lv))+min(1,lv)*(1.1,.30,.04)[q] for q in range(3)];u=v=128
                r=(round(A[i].x*1000),round(A[i].y*1000),round(A[i].z*1000),int(np.clip(round(float(u)),-32768,32767)),int(np.clip(round(float(v)),-32768,32767)),a,si,*[min(255,int(round(max(0,q)**(1/2.2)*127.5))) for q in col])
                if smooth:
                    kk=(i,r[3],r[4],a)
                    if kk in vid:ids.append(vid[kk]);continue
                    vid[kk]=nv
                rows.append(r);ids.append(nv);nv+=1
            for j in range(1,len(ids)-1):tris.append((a,ids[0],ids[j],ids[j+1]))
        print(name,len(o['F']),round(time.time()-t0),flush=True)
    return np.array(rows,np.int32),np.array(tris,np.int32)
R,TR=bake(O)
from shade import shade
def shaded(R):
    c=(R[:,7:10]/127.5)**2.2;c=shade(c,R[:,0]/1000,R[:,1]/1000);R[:,7:10]=np.clip(np.round(np.clip(c,0,None)**(1/2.2)*127.5),0,255)
lv=np.array([0])
R0=R.copy();shaded(R)
hot=(R0[:,7]>120)&(R0[:,8]<R0[:,7]*.62)&(R0[:,6]==NAMES.index('plain'));R[hot]=R0[hot]   # the lava keeps its glow
# chunks: 8 x 5 squares, the trees and maize that go when zoomed out apart
ax=ANC[TR[:,0]];ch=np.clip(((ax[:,0]+32)/8).astype(int),0,7)+8*np.clip(((ax[:,1]+20)/8).astype(int),0,4)+40*(ax[:,2]==2)
def write(name,parts,ANC,Y0,R):
    out=bytearray(b'WRLD1');out+=struct.pack('<i',len(parts));tot=0
    for t in parts:
        v,inv=np.unique(R[t.reshape(-1)],axis=0,return_inverse=True) if len(t) else (np.zeros((0,10),int),np.zeros(0,int));inv=inv.reshape(-1);tot+=len(v);first=np.full(len(v),len(inv));np.minimum.at(first,inv,np.arange(len(inv)));o_=np.argsort(first);re_=np.empty(len(v),int);re_[o_]=np.arange(len(v));v=v[o_];inv=re_[inv];an=ANC[v[:,5]] if len(v) else np.zeros((0,3));y0=Y0[v[:,5]] if len(v) else np.zeros(0)
        out+=struct.pack('<ii',len(v),len(inv))
        for q in range(5):out+=v[:,q].astype('<i2').tobytes()
        out+=np.round(an[:,0]*1000).astype('<i2').tobytes()+np.round(an[:,1]*1000).astype('<i2').tobytes()+np.round(y0*1000).astype('<i2').tobytes()+an[:,2].astype('u1').tobytes()
        for q in range(6,10):out+=v[:,q].astype('u1').tobytes()
        out+=inv.astype('<i4').tobytes()
    z=gzip.compress(bytes(out),9);open(OUT+name,'wb').write(z);print(name,'verts',tot,'tris',sum(map(len,parts)),'packed',len(z)//1024,'KB')
write('world_model.bytes',[TR[ch==c][:,1:] for c in range(80)],ANC,Y0,R)
parts=[];RS=[];base=0
for n in('ship','camp','canoe','whale'):
    q=d['P'][n];V=[];F=[];m=0
    for o in q.values():V.append(o['V']);F+=[tuple(int(i)+m for i in f) for f in o['F']];m+=len(o['V'])
    BV=BVHTree.FromPolygons(np.concatenate(V).tolist(),F);r,t=bake(q);RS.append(r);parts.append(t[:,1:]+base);base+=len(r)
write('world_props.bytes',parts,np.array([[0,0,4.]]),np.zeros(1),np.concatenate(RS))
sh=Image.new('RGB',(2048,256*((len(NAMES)+7)//8)),(255,255,255))
for i,n in enumerate(NAMES):
    if n!='plain':sh.paste(Image.open('/tmp/cm/tex/%s.png'%n).convert('RGB').resize((256,256),Image.LANCZOS),(i%8*256,i//8*256))
sh.save(OUT+'world_model_tex.bytes','JPEG',quality=90,subsampling=0)
