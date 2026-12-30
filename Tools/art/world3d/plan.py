import spots as SP,terra as t3,numpy as np,math
from PIL import Image,ImageDraw,ImageFont
im=Image.open('/tmp/wm/terra.png').convert('RGB').resize((2560,1600),Image.LANCZOS);d=ImageDraw.Draw(im);X=lambda x:(x+32)*40;Y=lambda y:(20-y)*40;F=lambda n:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',n)
for p in SP.SEA:
    for x,y in t3.spl(p,False,6):d.ellipse([X(x)-5,Y(y)-5,X(x)+5,Y(y)+5],fill=(250,190,70))
pts=np.array(list(SP.ST.values()));T=t3.build(pts[:,0],pts[:,1],1,[(t3.PL[k],1.3) for k in t3.PL if k not in('I','VI')])
for (k,(x,y)),h,rv,rw,wet in zip(SP.ST.items(),T['h'],T['rv'],T['rw'],T['wet']):
    sea=k in SP.DECK+SP.ISLET
    if (h<.02)!=sea:print('WRONG GROUND',k,round(float(h),2))
    d.ellipse([X(x)-19,Y(y)-19,X(x)+19,Y(y)+19],fill=(30,22,28),outline=(244,196,90),width=4);d.text((X(x),Y(y)),k if k!='gate' else 'I',font=F(13),fill='white',anchor='mm')
K=list(SP.ST)
for i in range(len(K)):
    for j in range(i):
        q=math.dist(SP.ST[K[i]],SP.ST[K[j]])
        if q<1.15:print('CLOSE',K[i],K[j],round(q,2))
    for n,c in t3.PL.items():
        q=math.dist(SP.ST[K[i]],c);R=dict(I=3.2,II=1.0,III=1.45,IV=1.6,V=1.75,VI=1.55,VII=1.9,VIII=1.65,IX=1.5,X=1.75)[n]
        if q<R+.3:print('IN PLACE',K[i],n,round(q,2),R)
for n,c in t3.PL.items():d.text((X(c[0]),Y(c[1])),n,font=F(40),fill=(255,240,200),stroke_width=4,stroke_fill=(40,20,10),anchor='mm')
for n,c in {**SP.FINDS,**SP.SPOTS}.items():a,b=X(c[0]),Y(c[1]);d.polygon([(a,b-16),(a+16,b),(a,b+16),(a-16,b)],fill=(60,190,170),outline=(255,255,255));d.text((a,b+24),n,font=F(13),fill='white',stroke_width=2,stroke_fill=(20,20,20),anchor='mm')
im.save('/tmp/wm/plan.png')
