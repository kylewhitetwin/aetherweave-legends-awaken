from PIL import Image,ImageDraw,ImageFont
import json
F=lambda n:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf',n)
N={2:'Chapter 2: the burning village and the hills',3:'Chapter 3: Tlaxcatlan',4:'Chapter 4: the western highlands',5:"Chapter 5: Ek'chan",6:'Chapter 6: Chalchapan',7:'Chapter 7: the jaguar heads',8:'Chapter 8: Intipacha',9:'Chapter 9: the river forest',10:'Chapter 10: the red desert'}
def lab(k):
    im=Image.open('k_c%d0.png'%k).convert('RGB');d=ImageDraw.Draw(im);W,H=im.size
    for n,(x,y) in json.load(open('lab_c%d.json'%k)).items():
        x*=W;y*=H
        if n[0]=='*':d.text((x,y+22),n[1:],font=F(17),fill=(190,255,240),stroke_width=3,stroke_fill=(10,40,40),anchor='mm')
        elif n!='gate':d.text((x,y-25),n,font=F(20 if n.startswith('%d-'%k) else 15),fill=(255,236,190) if n.startswith('%d-'%k) else (205,200,190),stroke_width=3,stroke_fill=(40,20,10),anchor='mm')
    return im
L={k:lab(k) for k in N}
w,h=L[2].size;print(w,h);cw=960;ch=int(h*cw/w);s=Image.new('RGB',(cw*3+40,(ch+50)*3+10),(38,24,18));d=ImageDraw.Draw(s)
for i,k in enumerate(N):
    x=10+(i%3)*(cw+10);y=(i//3)*(ch+50);d.text((x+cw/2,y+26),N[k],font=F(26),fill=(244,206,120),anchor='mm');s.paste(L[k].resize((cw,ch),3),(x,y+50))
s.save('/mnt/user-data/outputs/New_world_chapters.jpg',quality=88);Image.open('k_whole0.png').convert('RGB').save('/mnt/user-data/outputs/New_world_mockup.jpg',quality=92)
