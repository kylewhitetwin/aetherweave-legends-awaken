"""Bakes the city for the game: light and shade into its colours, its shadows into the ground, mission stones kept in the open."""
import sys,re,math,gzip,struct,json,time;sys.argv=['x','y'];sys.path.insert(0,'/tmp/cm')
import numpy as np,city,random
import bpy
from mathutils import Vector;from mathutils.bvhtree import BVHTree
REPO='/home/claude/aetherweave-legends-awaken/';CS=REPO+'Assets/Aetherweave/Scripts/Runtime/Screens/CampaignCityMap.cs';OUT=REPO+'Assets/Aetherweave/Resources/MapArt/'
bl=[tuple(map(float,l.split())) for l in open('/tmp/blocks.txt')]
try:spots=json.load(open('/tmp/cm/spots0.json'))
except Exception:
    t=open(CS,encoding='utf-8').read();spots=[[k,float(x),float(y)] for k,x,y in re.findall(r'\{ "(\d+-\d+)",\s*new Vector2\((-?[\d.]+)f, (-?[\d.]+)f\)',t)]
    h=t[t.index('TonatitlanHomes ='):];h=h[:h.index('};')];spots+=[['home',float(x),float(y)] for x,y in re.findall(r'new Vector2\((-?[\d.]+)f, (-?[\d.]+)f\)',h)];json.dump(spots,open('/tmp/cm/spots0.json','w'))
def bvh(M):
    V=[];F=[]
    for n,(v,f,u,c,a) in M.items():
        b=len(V);V+=v;F+=[tuple(b+k for k in q) for q in f]
    return BVHTree.FromPolygons(V,F)
def fresh(keep):
    city.M.clear();city.R=random.Random(11);city.KEEP=keep;city.build(bl);return city.M
tr=None
CAN=[(-64,-130,-58,130),(58,-130,64,130),(-134,-124,134,-118),(-134,118,134,124)]
def ok(T,x,y,r=3.7):
    for a in range(12):
        for k in(.35,1):
            h=T.ray_cast(Vector((x+math.cos(a*.5236)*r*k,y+math.sin(a*.5236)*r*k,90)),Vector((0,0,-1)))[0]
            if h and h.z>.5:return False
    for yaw in(-7,0,7):
        for p in(50,):
            d=Vector((-math.sin(math.radians(yaw))*math.cos(math.radians(p)),-math.cos(math.radians(yaw))*math.cos(math.radians(p)),math.sin(math.radians(p))))
            for px,py in((0,0),(2.4,0),(-2.4,0),(0,2.2),(0,-2.2)):
                if T.ray_cast(Vector((x+px,y+py,1.0)),d)[0]:return False
    return True
def settle(T):
    out=[]
    for k,x,y in spots:
        near=[(a,b) for q,a,b in out];wall=abs(x)<137 and -143<y<151
        best=None;inp=abs(x)<43 and 37<y<101
        for r in np.arange(0,34,1.0):
            for i in range(1 if r==0 else int(8+r*2)):
                a=i*2*math.pi/(8+r*2);X,Y=round(x+math.cos(a)*r,1),round(y+math.sin(a)*r,1)
                if wall and not(abs(X)<135 and -141<Y<149):continue
                if inp and not(abs(X)<40 and 39<Y<99):continue
                if r>0 and any(c[0]-3.5<X<c[2]+3.5 and c[1]-3.5<Y<c[3]+3.5 for c in CAN):continue
                if any(math.dist((X,Y),q)<7.4 for q in near):continue
                if ok(T,X,Y):best=(float(X),float(Y));break
            if best:break
        if not best:print('STUCK',k,x,y);best=(x,y)
        out.append((k,*best))
    return out
S=settle(bvh(fresh([(x,y) for _,x,y in spots])))
for n in range(3):   # the loose things moved out of the stones' way: look again
    T=bvh(fresh([(x,y) for _,x,y in S]));bad=[k for k in S if not ok(T,k[1],k[2])]
    print('round',n,'hidden',bad)
    if not bad:break
    spots=[list(k) for k in S];S=settle(T)
json.dump(S,open('/tmp/cm/spots1.json','w'))
o=json.load(open('/tmp/cm/spots0.json'))
for a,b in zip(o,S):
    d=math.dist(a[1:],b[1:])
    if d>.2:print(a[0],a[1:],'->',b[1:],round(d,1))

# ---------------- the model, baked ----------------
city.EXPORT=False;M=fresh([(x,y) for _,x,y in S]);T=bvh(M)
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
                L=[.8*lam*vis*s+.5*a*ao+.1*b*(.4+.6*ao) for s,a,b in zip((1,.93,.8),(.7,.78,.95),(1,.85,.6))]
                key=(round(v.x*10),round(v.y*10),round(v.z*10),round(N.x*4),round(N.y*4),round(N.z*4));s_=light.setdefault(key,[0,0,0,0]);
                for _i in range(3):s_[_i]+=L[_i]
                s_[3]+=1;lk.append((key,cl))
                ax,ay=an if an else (v.x,v.y)
                rows.append((round((v.x+32.5)*130),round((v.y-2.5)*130),round(v.z*130),round((uv[0]-fu[0])*512),round((uv[1]-fu[1])*512),round((ax+32.5)*130),round((ay-2.5)*130),si,0,0,0));ids.append(nv);nv+=1
            cxy=(an or (mid.x,mid.y));ch=min(5,max(0,int((cxy[0]+270)/475*6)))+6*min(4,max(0,int((cxy[1]+185)/375*5)))
            for i in range(1,len(ids)-1):tris.append((ch,ids[0],ids[i],ids[i+1]))
    print(name,len(F),round(time.time()-t0))
R=np.array(rows,dtype=np.int32);TR=np.array(tris,dtype=np.int32)
for i,(k,cl) in enumerate(lk):
    s_=light[k];R[i,8:11]=[min(255,int(round((cl[j]*s_[j]/s_[3])**(1/2.2)*127.5))) for j in range(3)]
R[:,3:5]=np.clip(R[:,3:5],-32768,32767)
out=bytearray(b'CITY1');out+=struct.pack('<i',30);tot=0
for ch in range(30):
    t=TR[TR[:,0]==ch][:,1:];v,inv=np.unique(R[t.reshape(-1)],axis=0,return_inverse=True) if len(t) else (np.zeros((0,11),int),np.zeros(0,int));inv=inv.reshape(-1);tot+=len(v)
    # in the order they are used: packs better and draws faster
    first=np.full(len(v),len(inv));np.minimum.at(first,inv,np.arange(len(inv)));o=np.argsort(first);re_=np.empty(len(v),int);re_[o]=np.arange(len(v));v=v[o];inv=re_[inv]
    out+=struct.pack('<ii',len(v),len(inv))
    for c in range(7):out+=v[:,c].astype('<i2').tobytes()
    for c in range(7,11):out+=v[:,c].astype('u1').tobytes()
    out+=inv.astype('<i4').tobytes()
z=gzip.compress(bytes(out),9);open(OUT+'city_model.bytes','wb').write(z);print('verts',tot,'tris',len(TR),'raw',len(out)//1024,'KB packed',len(z)//1024,'KB')
from PIL import Image
sh=Image.new('RGB',(2048,1024))
for i,n in enumerate(NAMES):sh.paste(Image.open('/tmp/cm/tex/%s.png'%n).convert('RGB').resize((256,256),Image.LANCZOS),(i%8*256,i//8*256))
sh.save('/tmp/cm/sheet.png');sh.save(OUT+'city_model_tex.bytes','JPEG',quality=90,subsampling=0);json.dump(NAMES,open('/tmp/cm/names.json','w'))
