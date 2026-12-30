"""Step D: the land the game needs to know: heights, shores, roads and voyages, and where every mission stands. -> world_land.bytes, and a check of it all"""
import sys,math,gzip,struct,pickle,json,heapq;sys.path[:0]=['/tmp/cm','/tmp/wm']
import numpy as np,spots as SP,terra as t3
from scipy.ndimage import map_coordinates as mc
OUT=(sys.argv[1] if len(sys.argv)>1 else '/tmp/wx/out')+'/'
d=pickle.load(open('/tmp/wx/objs.pkl','rb'));h=d['h'].astype(float);gx,gy=d['gx'],d['gy'];GW,GH=513,321
def grid(A):
    X,Y=np.meshgrid(np.linspace(-32,32,GW),np.linspace(-20,20,GH));return mc(A,[(Y+20)/40*(len(gy)-1),(X+32)/64*(len(gx)-1)],order=1,mode='nearest')
Hh=grid(h);sd=grid(d['sd']);sd=np.where(Hh<.02,-np.maximum(.02,np.abs(np.minimum(sd,.4))),np.maximum(sd,.02))
at=lambda A,x,y:float(mc(A,[[(y+20)/40*(GH-1)],[(x+32)/64*(GW-1)]],order=1,mode='nearest')[0])
# roads and voyages as one net
N=[];ID={};E=[]
def node(x,y):
    k=(round(x,2),round(y,2))
    if k not in ID:ID[k]=len(N);N.append((x,y))
    return ID[k]
def line(p,sea):
    m=6;q=[(float(a),float(b)) for a,b in t3.spl(p,False,m)]+[p[-1]];last=None
    for i,c in enumerate(q):
        c=p[i//m] if i%m==0 else c;n=node(*c)
        if last is not None and n!=last:E.append((last,n,sea))
        last=n
for p in SP.ROAD:line(p,0)
for p in SP.SEA:line(p,1)
ST=dict(SP.ST);ST['9-9']=(23.95,-11.12)   # just off the river, on the same road
def join(a,b,sea):E.append((node(*a),node(*b),sea))
join(ST['gate'],(-12.2,2.1),0)                                             # the south causeway
line([ST['gate'],(-13.7,1.0),(-15.1,1.0),ST['4-1']],0)                      # round the shore to the west road
line([(-12.2,2.1),(-10.7,2.8),(-9.75,4.0),(-9.6,5.2),(-9.5,5.7)],1)         # by canoe to the far shore (Pizo, 2-2)
line([ST['6-6'],ST['6-7'],ST['6-8'],ST['6-9'],ST['6-11'],ST['6-10'],ST['6-2']],1);line([ST['6-9'],ST['6-10']],1)   # Chalchapan's decks
for p in SP.SEA:   # each harbour to the nearest road
    for c in(p[0],p[-1]):
        if any((round(c[0],2),round(c[1],2))==(round(v[0],2),round(v[1],2)) for v in ST.values()):continue
        k=min((math.dist(c,N[a]),a) for e in E if not e[2] for a in e[:2]);print('harbour',c,'to road',round(k[0],2));E.append((node(*c),k[1],0))
adj={}
for a,b,s in E:l=math.dist(N[a],N[b]);adj.setdefault(a,[]).append((b,l,s));adj.setdefault(b,[]).append((a,l,s))
def way(a,b):
    D={a:0};P={};q=[(0,a)]
    while q:
        c,x=heapq.heappop(q)
        if x==b:break
        if c>D[x]:continue
        for y,l,s in adj.get(x,()):
            w=c+l*(1.15 if s else 1)
            if w<D.get(y,9e9):D[y]=w;P[y]=(x,s);heapq.heappush(q,(w,y))
    if b not in P:return None
    o=[(b,0)]
    while o[-1][0]!=a:x,s=P[o[-1][0]];o[-1]=(o[-1][0],s);o.append((x,0))
    return o[::-1]
k=min((math.dist(ST['9-9'],N[a]),a) for a in range(len(N)) if N[a]!=ST['9-9'] and a in adj);print('9-9 to road',k[0]);n9=node(*ST['9-9']);adj.setdefault(n9,[]).append((k[1],k[0],0));adj[k[1]].append((n9,k[0],0));E.append((n9,k[1],0))
K=list(ST);bad=0
for a,b in zip(K,K[1:]+['10-14']):
    if a==b:continue
    w=way(node(*ST[a]),node(*ST[b]))
    if not w:print('NO WAY',a,b);bad+=1;continue
    l=sum(math.dist(N[p[0]],N[q[0]]) for p,q in zip(w,w[1:]));wet=sum(math.dist(N[p[0]],N[q[0]]) for p,q in zip(w,w[1:]) if q[1])
    if l>3 or wet:print('way',a,b,round(l,1),'sea',round(wet,1))
for a in('3-9','4-14','5-10','6-11','7-8','8-12','9-9','10-14'):
    if not way(node(*ST[a]),node(*ST['gate'])):print('NO WAY home',a)
# each stone's chapter by the game's own rule
PL=t3.PL;RO='I II III IV V VI VII VIII IX X'.split();RG=[(*PL[r],i) for i,r in enumerate(RO)]+[tuple(e) for e in SP.EXTRA]
def reg(x,y):
    b=[]
    for a,c,i in RG:
        q=math.hypot(x-a,y-c)/40
        if i==0:q=q/1.35 if q<.12 else q-.12+.12/1.35
        b.append((q,i))
    return min(b)[1]
for k,p in {**ST,**{'*'+a:b for a,b in SP.SPOTS.items()},**{'*'+a:b for a,b in SP.FINDS.items()}}.items():
    r=reg(*p);want=0 if k=='gate' else int(k.split('-')[0])-1 if k[0]!='*' else None
    if want is not None and r!=want:print('REGION',k,'lies in',RO[r])
    if k[0]=='*':print(k,RO[r])
    hh=at(Hh,*p);sea=k in SP.DECK+SP.ISLET
    if (hh<.02)!=sea:print('GROUND',k,round(hh,2))
out=bytearray(b'LAND1')+struct.pack('<ii',GW,GH)+np.round(Hh*1000).astype('<i2').tobytes()+np.round(np.clip(sd,-9,9)*1000).astype('<i2').tobytes()
def s8(t):b=t.encode();return struct.pack('B',len(b))+b
out+=struct.pack('<i',len(N))
for x,y in N:out+=struct.pack('<ff',x,y)
out+=struct.pack('<i',len(E))
for a,b,s in E:out+=struct.pack('<hhB',a,b,s)
out+=struct.pack('<i',len(ST))
for k,p in ST.items():out+=s8(k)+struct.pack('<ffB',*p,1 if k in SP.DECK else 2 if k in SP.ISLET else 0)
z=gzip.compress(bytes(out),9);open(OUT+'world_land.bytes','wb').write(z);print('nodes',len(N),'edges',len(E),'KB',len(z)//1024)
