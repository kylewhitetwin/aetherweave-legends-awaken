"""LOOK=1|2|3 python3 siege_export.py : bakes one look of the city in Chapter XI for the game, as export.py does the whole one:
MapArt/city_model_<look>.bytes (the chunks three times over: always there, before the aqueduct breaks, after; then the fires and smoke),
city_ground_<look>.bytes (the painting with the shadows) and city_streets_<look>.bytes (mud, water and fallen stone for the routes)."""
import sys,math,gzip,struct,json,time,random;sys.argv=['x','y'];sys.path.insert(0,'/tmp/cm')
import numpy as np,city,siege,bpy
from mathutils import Vector,Euler;from mathutils.bvhtree import BVHTree
REPO='/home/claude/aetherweave-legends-awaken/';OUT=REPO+'Assets/Aetherweave/Resources/MapArt/';LOOK=siege.LOOK;P=lambda a,b,c:(a,b,c)[LOOK-1]
bl=[tuple(map(float,l.split())) for l in open('/tmp/blocks.txt')]
def bvh(M):
    V=[];F=[]
    for n,(v,f,u,c,a) in M.items():
        b=len(V);V+=v;F+=[tuple(b+k for k in q) for q in f]
    return BVHTree.FromPolygons(V,F)
M=siege.build(bl);T=bvh(M);HOT=np.array([(x,y,z+s*.4,s) for x,y,z,s in siege.FIRES],float)
SUN=P((.78,.70,.57),(.68,.51,.35),(.55,.34,.20));SKY=P((.44,.48,.57),(.37,.33,.37),(.29,.215,.24));BOUNCE=P((.1,.085,.06),(.1,.07,.05),(.1,.06,.04))
NAMES=sorted(M);print('slices',len(NAMES),NAMES)
rnd=np.random.default_rng(3)
sun=Vector((0,0,1));from mathutils import Euler
sun=Euler((math.radians(44),0,math.radians(-52))).to_matrix()@Vector((0,0,1));print('sun',tuple(round(k,2) for k in sun))
dirs=[]
for i in range(14):
    z=(i+.5)/14;a=i*2.39996;q=math.sqrt(1-z*z);dirs.append(Vector((math.cos(a)*q,math.sin(a)*q,z)))
rows=[];light={};lk=[];tris=[];nv=0;t0=time.time();nf=0
def split(P,U,K):   # big faces get more corners, so shadows on them have somewhere to live
    if len(P)==4:
        a=max(math.dist(P[0],P[1]),math.dist(P[2],P[3]));b=max(math.dist(P[1],P[2]),math.dist(P[3],P[0]));n=min(12,max(1,math.ceil(a/4.5)));m=min(12,max(1,math.ceil(b/4.5)))
        if n*m>1 and min(a,b)>1.0:
            L=lambda A,i,j:[(A[0][k]*(1-i/n)+A[1][k]*i/n)*(1-j/m)+(A[3][k]*(1-i/n)+A[2][k]*i/n)*j/m for k in range(len(A[0]))]
            for j in range(m):
                for i in range(n):
                    c=((i,j),(i+1,j),(i+1,j+1),(i,j+1));yield [L(P,*q) for q in c],[L(U,*q) for q in c],[L(K,*q) for q in c]
            return
    yield P,U,K
for si,name in enumerate(NAMES):
    V,F,U,C,A=M[name];k=0
    for fi,f in enumerate(F):
        P=[V[i] for i in f];uu=U[k:k+len(f)];cc=[c[:3] for c in C[k:k+len(f)]];k+=len(f)
        for p,u,c in split(P,uu,cc):
            N=Vector((0,0,0));q=[Vector(v) for v in p]
            for i in range(len(q)):N+=q[i].cross(q[(i+1)%len(q)])
            if N.length<1e-7:continue
            N.normalize();mid=sum(q,Vector())/len(q)
            if name in('banner','leaf') or name.startswith('aw_') or name in('thatch',):
                pass
            if N.z<-.3 and mid.z<1:continue   # undersides no one sees
            fu=[min(a[0] for a in u)//1,min(a[1] for a in u)//1];an=A[fi];ids=[]
            for v,uv,cl in zip(q,u,c):
                o=v+(mid-v)*min(.36,1.2/max(.01,(mid-v).length))+N*.12
                lam=max(0,N.dot(sun));vis=0
                if lam>0:vis=0 if T.ray_cast(o,sun)[0] else 1
                ao=0;w=0
                for d in dirs:
                    dd=d if d.dot(N)>0 else d-2*d.dot(N)*N
                    cw=dd.dot(N);w+=cw;h=T.ray_cast(o,dd,40)
                    if dd.z>0:ao+=cw if h[0] is None else cw*min(1,h[3]/40)*.8
                    else:ao+=cw*(.45 if h[0] is None else .25)
                ao/=w
                g=0
                if len(HOT):   # the fires' own light on what stands near
                    q_=HOT[:,:3]-(v.x,v.y,v.z);d2=(q_**2).sum(1);w_=HOT[:,3]**2/(d2+HOT[:,3]**2*.6);nl=(q_@np.array(N[:]))/np.sqrt(d2+.1);g=float((w_*np.clip(nl*.8+.35,0,1)*(d2<900)).sum());g=min(1.2,g*.75)
                L=[lam*vis*s+a*ao+b*(.4+.6*ao)+g*f for s,a,b,f in zip(SUN,SKY,BOUNCE,(1.0,.42,.13))]
                key=(round(v.x*10),round(v.y*10),round(v.z*10),round(N.x*4),round(N.y*4),round(N.z*4));s_=light.setdefault(key,[0,0,0,0]);
                for _i in range(3):s_[_i]+=L[_i]
                s_[3]+=1;lk.append((key,cl))
                ax,ay=an[:2] if an else (v.x,v.y)
                rows.append((round((v.x+32.5)*130),round((v.y-2.5)*130),round(v.z*130),round((uv[0]-fu[0])*512),round((uv[1]-fu[1])*512),round((ax+32.5)*130),round((ay-2.5)*130),si,0,0,0));ids.append(nv);nv+=1
            cxy=(an[:2] if an else (mid.x,mid.y));ch=min(5,max(0,int((cxy[0]+270)/475*6)))+6*min(4,max(0,int((cxy[1]+185)/375*5)))+30*(an[2] if an and len(an)>2 else 0)
            for i in range(1,len(ids)-1):tris.append((ch,ids[0],ids[i],ids[i+1]))
    print(name,len(F),round(time.time()-t0))
R=np.array(rows,dtype=np.int32);TR=np.array(tris,dtype=np.int32)
for i,(k,cl) in enumerate(lk):
    s_=light[k];R[i,8:11]=[min(255,int(round((cl[j]*s_[j]/s_[3])**(1/2.2)*127.5))) for j in range(3)]
R[:,3:5]=np.clip(R[:,3:5],-32768,32767)
out=bytearray(b'CITY1');out+=struct.pack('<i',90);tot=0
for ch in range(90):
    t=TR[TR[:,0]==ch][:,1:];v,inv=np.unique(R[t.reshape(-1)],axis=0,return_inverse=True) if len(t) else (np.zeros((0,11),int),np.zeros(0,int));inv=inv.reshape(-1);tot+=len(v)
    # in the order they are used: packs better and draws faster
    first=np.full(len(v),len(inv));np.minimum.at(first,inv,np.arange(len(inv)));o=np.argsort(first);re_=np.empty(len(v),int);re_[o]=np.arange(len(v));v=v[o];inv=re_[inv]
    out+=struct.pack('<ii',len(v),len(inv))
    for c in range(7):out+=v[:,c].astype('<i2').tobytes()
    for c in range(7,11):out+=v[:,c].astype('u1').tobytes()
    out+=inv.astype('<i4').tobytes()
for L_ in(siege.FIRES,siege.SMOKE):
    out+=struct.pack('<i',len(L_))
    for f in sorted(L_,key=lambda f:-f[1]):out+=struct.pack('<4f',*f)   # far ones first
def pack(n,b):open(OUT+n,'wb').write(gzip.compress(bytes(b),9,mtime=0))
pack('city_model_%d.bytes'%LOOK,out);print('verts',tot,'tris',len(TR),'raw',len(out)//1024,'KB')
pack('city_streets_%d.bytes'%LOOK,open('/tmp/cm/wet_%d.u8'%LOOK,'rb').read()+struct.pack('<i',len(siege.BLOCKED))+b''.join(struct.pack('<3f',*b) for b in siege.BLOCKED))
# ---- the painting under it, with the shadows ----
src=open('/tmp/cm/render.py').read().replace("import bpy,city","import bpy,city,siege").replace("M=city.build(bl)","M={k:([],[],[],[],[]) for k in siege.SHADE};[siege.flat(M,k) for k in M]").replace('/tmp/city/city_painting.png','/tmp/city/city_look%d.png'%LOOK)
siege.SHADE=dict(M)
def flat(D,k):   # paving throws no shadow
    V,F,U,C,A=siege.SHADE[k];n=0;v,f,u,c,a=D[k]
    for i,q in enumerate(F):
        if max(V[j][2] for j in q)>.2 and not(A[i] and len(A[i])>2 and A[i][2]==2):
            b=len(v);v+=[V[j] for j in q];f.append(tuple(range(b,b+len(q))));u+=U[n:n+len(q)];c+=C[n:n+len(q)];a.append(A[i])
        n+=len(q)
siege.flat=flat
r={'__name__':'shade'};exec(src,r)
for o in bpy.data.objects:
    if o.type=='MESH' and o.name!='g':o.visible_camera=False
c=r['c'];co=r['co'];sc=r['sc'];c.type='ORTHO';c.sensor_fit='HORIZONTAL';c.ortho_scale=475;co.location=(-32.5,2.5,300);co.rotation_euler=(0,0,0)
sc.render.resolution_x=2560;sc.render.resolution_y=2020;sc.cycles.samples=24;sc.render.image_settings.file_format='PNG';sc.render.filepath='/tmp/cm/ground_%d.png'%LOOK;bpy.ops.render.render(write_still=True)
from PIL import Image
g=np.asarray(Image.open('/tmp/cm/ground_%d.png'%LOOK).convert('RGB').resize((2560,2020)),float);p=np.asarray(Image.open('/tmp/city/city_look%d.png'%LOOK).convert('RGB').resize((2560,2020)),float)
k=np.clip((g.sum(2)+1)/(p.sum(2)+1),.6,(1.2,1.12,1.06)[LOOK-1])
Image.fromarray(np.clip(p*k[...,None],0,255).astype('uint8')).save(OUT+'city_ground_%d.bytes'%LOOK,'JPEG',quality=86);print('ground done')
