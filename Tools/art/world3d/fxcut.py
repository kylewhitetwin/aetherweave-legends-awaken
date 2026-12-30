import subprocess
from PIL import Image,ImageDraw,ImageFont
N=[('olmec','The Olmec ruins: drifting mist, glowing eyes'),('intipacha','Intipacha: clouds in the gorges'),('village','The burning village: fire, embers, smoke'),('volcano','The volcano: lava glow, ash, smoke'),('forest','The river forest: deep shade, sunbeams'),('desert','The red desert: blowing dust, low sun'),('city','Tonatitlan: golden light on the temple'),('whole','The whole map: sliding cloud shadows')]
f=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf',30);a=[];flt=''
for i,(n,t) in enumerate(N):
    im=Image.new('RGBA',(1280,720),(0,0,0,0));d=ImageDraw.Draw(im);w=d.textlength(t,font=f);d.rounded_rectangle([640-w/2-24,650,640+w/2+24,702],14,fill=(30,18,12,205),outline=(214,166,72,255),width=2);d.text((640,676),t,font=f,fill=(255,232,184),anchor='mm');im.save('/tmp/wm/t%d.png'%i)
    a+=['-i','/tmp/wm/fxv_%s.mp4'%n,'-i','/tmp/wm/t%d.png'%i];flt+='[%d:v][%d:v]overlay,settb=AVTB,fps=24[v%d];'%(2*i,2*i+1,i)
l='v0'
for i in range(1,len(N)):flt+='[%s][v%d]xfade=transition=fade:duration=0.5:offset=%.2f[x%d];'%(l,i,5.5*i,i);l='x%d'%i
subprocess.run(['ffmpeg','-y','-loglevel','error',*a,'-filter_complex',flt[:-1],'-map','[%s]'%l,'-c:v','libx264','-crf','20','-pix_fmt','yuv420p','-movflags','+faststart','/mnt/user-data/outputs/New_world_effects.mp4'],check=True)
c=Image.new('RGB',(2580,2920),(38,24,18));f=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf',30)
for i,(n,t) in enumerate(N):
    im=Image.open('/tmp/wm/fxs_%s.jpg'%n).convert('RGBA');im.alpha_composite(Image.open('/tmp/wm/t%d.png'%i));c.paste(im.convert('RGB'),(6+i%2*1288,6+i//2*728))
c.save('/mnt/user-data/outputs/New_world_effects.jpg',quality=88)
