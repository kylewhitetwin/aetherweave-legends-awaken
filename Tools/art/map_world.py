"""The world map's painting (Muse, 29 Dec) made ready for the game. Give the folder with Muse's Batch 1 as the first argument.
The painting is fitted to the game's own land (both lakes, Chalchapan's shore, two volcanoes instead of four), and the nine
close-up textures become grey "detail" pictures that the map painter adds on top when the player is close.
Files end in .bytes so Unity leaves them alone: the game reads the pixels itself (CampaignMapPainting.cs)."""
import sys,os,io
import numpy as np,cv2
SRC=sys.argv[1]; OUT=os.path.join(os.path.dirname(__file__),'../../Assets/Aetherweave/Resources/MapArt')
P=cv2.imread(SRC+'/world_painting.png').astype(np.float32); H,W=1600,2560
# twin volcanoes: the western pair is painted out with the highland beside it
a=np.zeros((H,W),np.float32); cv2.fillPoly(a,[np.array([(250,540),(330,440),(390,440),(440,530),(452,600),(462,680),(400,672),(280,600)],np.int32)],1.)
a=cv2.GaussianBlur(cv2.dilate(a,np.ones((15,15))),(0,0),11)[...,None]; P=P*(1-a)+np.roll(P,(230,120),(0,1))*a
y,x=np.mgrid[0:H,0:W].astype(np.float32); x=(x+.5)/2; y=(y+.5)/2; sx,sy=x.copy(),y.copy()
def ss(t): t=np.clip(t,0,1); return t*t*(3-2*t)
def lake(cx,cy,gx,gy,px,py,out):
    global sx,sy
    dx,dy=x-cx,y-cy; k=1-ss((np.hypot(dx/gx,dy/gy)-1)/(out-1)); sx=sx+dx*(px/gx-1)*k; sy=sy+dy*(py/gy-1)*k
lake(384,304,41,33,57,52,3.0); lake(460.5,132,20.5,20.5,25,25,2.6)
sx+=118*ss((x-610)/150)*(1-ss((x-775)/200))*ss((y-30)/60)*(1-ss((y-205)/95))
sy-=4*ss((x-500)/70)*(1-ss((x-790)/120))*ss((y-20)/80)*(1-ss((y-125)/70))
M=cv2.remap(P,sx*2-.5,sy*2-.5,cv2.INTER_LANCZOS4,borderMode=cv2.BORDER_REPLICATE).clip(0,255)
def put(name,ext,img,*q):
    ok,b=cv2.imencode(ext,img,*q); open(f'{OUT}/{name}.bytes','wb').write(b.tobytes()); print(name,len(b)//1024,'KB')
put('world_painting','.jpg',M.astype(np.uint8),[cv2.IMWRITE_JPEG_QUALITY,93])
NAMES='jungle highland_grass maize swamp sand rock sea lake'.split()
q=cv2.resize(cv2.GaussianBlur(M,(0,0),4),(640,400),interpolation=cv2.INTER_AREA).astype(np.float32); ws=[]
for n in NAMES:
    t=cv2.resize(cv2.imread(f'{SRC}/tex_{n}.png'),(512,512),interpolation=cv2.INTER_AREA).astype(np.float32)
    m=t.mean((0,1)); big=np.tile(t,(3,3,1)); d=(big-cv2.GaussianBlur(big,(0,0),30))[512:1024,512:1024]
    put('detail_'+n,'.jpg',(d+128).clip(0,255).astype(np.uint8),[cv2.IMWRITE_JPEG_QUALITY,88])
    ws.append(np.exp(-((q-m)**2).sum(-1)/1500.)+1e-6)
ws=np.stack(ws,-1); ws/=ws.sum(-1,keepdims=True); ws=cv2.GaussianBlur(ws,(0,0),1.2)
for k in range(3):
    g=np.zeros((400,640,3),np.float32); part=ws[...,k*3:k*3+3]; g[...,:part.shape[-1]]=part
    put('cover_%d'%k,'.png',(g[...,::-1]*255).round().astype(np.uint8))
