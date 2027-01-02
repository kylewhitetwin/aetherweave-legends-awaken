import sys;sys.path.insert(0,'/tmp')
exec(open('/tmp/tower.py').read().split("# ---------------- the tower: painted")[0])
from scipy.ndimage import gaussian_filter,distance_transform_edt as edt
def pose(id,p,h): q=op('BattleSprites/%s_chibi/%s.png'%(id,p));m=json.load(open(RS+'BattleSprites/%s_chibi/set.json'%id));k=h/m['heightPx'];a=next(x for x in m['poses'] if x['id']==p)['anchor'];b=q.resize((int(q.width*k),int(q.height*k)),Image.LANCZOS);return b,a[0]*k,a[1]*k
def shadow(im,look,flip=True):
    P=30;q=Image.new('RGBA',(im.width+2*P,im.height+2*P));q.paste(im,(P,P));a=np.asarray(q,float)/255;al=a[...,3];rgb=a[...,:3];L=(rgb@np.array([.3,.59,.11]))[...,None]
    V=np.array([.62,.36,1.]);
    if look=='A': o=rgb*(1-.38)+rgb*np.array([.69,.42,1.])*.38
    else:
        c=np.clip((L-.06)*1.25,0,1);o=np.array([.045,.03,.10])+c**1.25*np.array([.40,.28,.72])*.95;o=o*.86+rgb*.14
        d=edt(al>.5);edge=np.exp(-np.clip(d-.5,0,None)/3.2)[...,None]*(al>.5)[...,None];o=o+edge*V*.85
        sat=(rgb.max(2)-rgb.min(2))[...,None];hot=np.clip((rgb.max(2,keepdims=True)-.72)*3,0,1)*np.clip((sat-.45)*3,0,1);o=o+hot*V*.35
    out=np.dstack([np.clip(o,0,1),al])
    if look!='A':
        gl=gaussian_filter(al,11)*.9+gaussian_filter(al,4)*.35;ga=np.clip(gl,0,.8)*(1-al);out=np.dstack([np.where(al[...,None]>.02,out[...,:3]*al[...,None]+V*(1-al[...,None]),V),np.clip(al+ga,0,1)])
    r=Image.fromarray(np.uint8(out*255))
    if look=='C':   # loose threads drawn up out of him
        t=Image.new('RGBA',(r.width,r.height+220));d=ImageDraw.Draw(t);rng=np.random.default_rng(im.width);ys,xs=np.nonzero(al>.6)
        for i in range(9):
            j=rng.integers(len(xs));x0,y0=xs[j],ys[j]+220;ph=rng.uniform(0,6);am=rng.uniform(6,18);pts=[(x0+am*math.sin(ph+k*.16)*(k/40),y0-k*rng.uniform(5.6,6.0)) for k in range(40)];[d.line(pts[k:k+2],fill=(190,140,255,int(230*(1-k/40))),width=3 if k<16 else 2) for k in range(39)]
        g=t.filter(ImageFilter.GaussianBlur(4));g.alpha_composite(t);g.alpha_composite(r,(0,220));return g.transpose(Image.FLIP_LEFT_RIGHT),P,220+P
    return r.transpose(Image.FLIP_LEFT_RIGHT),P,P
def add(b,id,p,x,y,h,look=None):
    im,ax,ay=pose(id,p,h);s=Image.new('RGBA',(int(h*.9),int(h*.22)));ImageDraw.Draw(s).ellipse((10,8,s.width-10,s.height-8),fill=(0,0,0,150));put(b,s.filter(ImageFilter.GaussianBlur(7)),x-s.width/2,y-s.height/2)
    if look: q,px,py=shadow(im,look);put(b,q,x-(q.width-(ax+px)),y-ay-py)
    else: put(b,im,x-ax,y-ay)
