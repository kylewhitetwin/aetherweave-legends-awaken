import json,os,sys,cv2,numpy as np; sys.path.insert(0,'/home/claude/aetherweave-legends-awaken/Tools/art'); import white_gaps as g, fullbody_import as fb
from PIL import Image; R='/home/claude/aetherweave-legends-awaken/Assets/Aetherweave/'; O='/tmp/wp/out/'
def Rn(s):
    o=set()
    for t in s.split(): a,_,b=t.partition('-'); o|=set(range(int(a),int(b or a)+1))
    return o
pick=Rn('3503 3506 3510-3518 3520-3534 3538 3543 3557 3558 3560-3562 3564-3567 3571 3574 3581 3584 3586 3587 3590-3620 3624 3631-3634 3636 3642-3649 3653 3655 3656 3658-3661 3665-3677')
H={h['id']:h['element'].lower() for h in json.load(open(R+'Content/default_content.json'))['characters']}; J={}
for i,f,q in json.load(open('ports.json')):
    if i in pick: J.setdefault(f,[]).append(q['pt'])
blank=Image.new('RGBA',(100,100),(0,0,0,0)); 
def glow(el):
    b=Image.new('RGBA',(400,800),(0,0,0,0)); r=fb.figure_rows; fb.figure_rows=lambda f:(0,799); 
    px=b.load(); px[200,10]=(0,0,0,1); out=fb.portrait(b,el); fb.figure_rows=r; return np.asarray(out)[...,::-1].astype('f4')
for f,p in J.items():
    hid=os.path.basename(f)[:-4]; el=H.get(hid) or H.get(hid.split('_')[0]); im=cv2.imread(R+f); a=np.dstack([im,np.full(im.shape[:2],255,'u1')]); n,miss=g.clear(a,p); 
    if miss: print(f,miss)
    t=n[...,3:].astype('f4')/255; o=n[...,:3]*t+glow(el)*(1-t); o=np.where(t<1,o,im); os.makedirs(os.path.dirname(O+f),exist_ok=True); cv2.imwrite(O+f,o.round().astype('u1'),[cv2.IMWRITE_PNG_COMPRESSION,9])
json.dump(J,open('ports_pts.json','w')); print(len(J))
