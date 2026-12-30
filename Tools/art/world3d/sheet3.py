from PIL import Image,ImageDraw,ImageFont
import glob,json
FB=lambda n:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf',n);FR=lambda n:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf',n)
h=Image.open(glob.glob('/tmp/claude-tool-results/*/*sjhfv5*')[0]).convert('RGB');b=Image.open('/tmp/wm/m_whole0.png').convert('RGB')
# round chapter seals like the game's, just above each place
k=3;L=Image.new('RGBA',(1307*k,735*k));d=ImageDraw.Draw(L)
for n,(x,y) in json.load(open('/tmp/wm/badges3.json')).items():
    x=x*1307*k;y=y*735*k+30*k
    if n=='II':y-=4*k
    R=15*k;here=n=='I';d.ellipse([x-R,y-R,x+R,y+R],fill=(44,24,14,255));q=R-2.4*k;d.ellipse([x-q,y-q,x+q,y+q],fill=(30,140,112,255) if here else (226,176,78,255));d.text((x,y),n,font=FB(12*k if len(n)<4 else 9*k),fill=(255,248,226) if here else (58,32,16),anchor='mm')
L=L.resize((1307,735),Image.LANCZOS);b.paste(L,(0,0),L)
for r in((0,0,117,735),(121,85,238,223),(136,7,484,75),(496,7,591,74),(599,6,772,75),(779,3,919,79),(924,8,1296,60),(371,628,441,702),(454,605,969,726),(981,628,1055,702),(1176,652,1291,718)):b.paste(h.crop(r),r[:2])
b.save('/tmp/wm/hud3.png')
W=2624;P=[('middle0','I · Tonatitlan'),('west0','IV · Tlaxcatlan'),('north0','III · Tetzcatlan'),('north1','VI · Chalchapan'),('coast0','X · Ehecatepec'),('coast1','VII · The Olmec ruins'),('east0',"V · Ek'chan"),('south0','VIII · Intipacha'),('south1','IX · Paranatuba')];cw=868;ch=488
S=Image.new('RGB',(W,1476+3*(ch+10)),(12,10,8));S.paste(b.resize((2624,1476),Image.LANCZOS),(0,0));d=ImageDraw.Draw(S)
for i,(n,t) in enumerate(P):
    x,y=i%3*(cw+10),1486+i//3*(ch+10);S.paste(Image.open('/tmp/wm/m_%s.png'%n).convert('RGB').resize((cw,ch),Image.LANCZOS),(x,y));w=d.textlength(t,font=FB(26));d.rectangle([x+12,y+12,x+34+w,y+54],fill=(26,18,12));d.text((x+23,y+17),t,font=FB(26),fill=(244,206,120))
S.save('/mnt/user-data/outputs/New_world_mockup.jpg',quality=91);print(S.size)
