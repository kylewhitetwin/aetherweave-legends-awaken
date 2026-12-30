import sys;sys.argv=['x','y'];sys.path.insert(0,'/tmp/cm');import render
from PIL import Image,ImageDraw,ImageFont
P=[('The whole city',-5,-4,610,0,50),('Temple of the Sun',0,-76,150,-3,40),("Potters' Quarter",-110,-97,95,-8,40),("Feather-workers' Quarter",-110,99,100,-8,41),("Stonemasons' Quarter",106,-97,95,8,40),("Fishers' Quarter",106,101,108,8,41)]
for i,p in enumerate(P):render.shot('/tmp/cm/p%d.jpg'%i,*p[1:],W=1600 if i==0 else 800,H=900 if i==0 else 450,spp=20)
S=Image.new('RGB',(1600,900+3*450));F=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf',26);d=ImageDraw.Draw(S)
pos=[(0,0),(0,900),(0,1350),(800,1350),(0,1800),(800,1800)]
render.shot('/tmp/cm/p6.jpg',38,-62,125,4,42,W=800,H=450,spp=20);P.append(('Ball court and market',));pos.append((800,900))
for i,p in enumerate(P):
    x,y=pos[i];S.paste(Image.open('/tmp/cm/p%d.jpg'%i),(x,y));w=d.textlength(p[0],font=F);d.rectangle([x+10,y+10,x+30+w,y+50],fill=(30,22,16));d.text((x+20,y+14),p[0],font=F,fill=(244,206,120))
S.save('/mnt/user-data/outputs/New_city_picture.jpg',quality=91)
