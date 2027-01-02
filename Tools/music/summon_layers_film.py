import numpy as np,soundfile as sf,subprocess,glob
from PIL import Image,ImageDraw,ImageFont,ImageFilter,ImageEnhance
from scipy.signal import resample_poly
SR=44100;W,H,FPS=1280,720,24;END=72
P=[(13.0,31.0,'elden','Elden'),(44.0,60.5,'caelum','Caelum')]   # press, done
VID=6.0
b,_=sf.read('/tmp/summon_bed.wav');v,_=sf.read('/tmp/summon_choir.wav');N=END*SR;t=np.arange(N)/SR
def choir(t):
    g=np.zeros_like(t)
    for a,z,_,_ in P:
        u=np.clip((t-a)/1.5,0,1)*(1-np.clip((t-z)/3.0,0,1));g=np.maximum(g,np.sin(u*np.pi/2)**2 if u.ndim else u)
    return g
g=choir(t);i=np.arange(N)%len(b);mix=b[i]*(1-.15*g)[:,None]+v[i]*g[:,None]
def sfx(name,at,vol):
    f=glob.glob(f'Assets/Aetherweave/**/{name}.wav',recursive=True)
    if not f: print('no',name);return
    x,sr=sf.read(f[0],always_2d=True);x=np.repeat(x,2,1)[:,:2] if x.shape[1]==1 else x
    if sr!=SR: x=resample_poly(x,SR,sr,axis=0)
    k=int(at*SR);n=min(len(x),N-k);mix[k:k+n]+=x[:n]*vol
for a,z,_,_ in P: sfx('sfx_charge',a,.45);sfx('sfx_reveal5',a+VID,.5)
e=int(2*SR);mix[-e:]*=np.linspace(1,0,e)[:,None];mix*=.9;print('peak',abs(mix).max());sf.write('/tmp/film.wav',np.clip(mix,-.97,.97),SR)
F=glob.glob('/usr/share/fonts/**/DejaVuSans-Bold.ttf',recursive=True)[0];ft=lambda s:ImageFont.truetype(F,s)
def cover(p):
    im=Image.open(p).convert('RGB');k=max(W/im.width,H/im.height);im=im.resize((round(im.width*k),round(im.height*k)),3);x=(im.width-W)//2;y=(im.height-H)//2;return im.crop((x,y,x+W,y+H))
bg=cover('Assets/Aetherweave/Art/Backgrounds/bg_temple_court.jpg');menu=ImageEnhance.Brightness(bg).enhance(.75)
blur=ImageEnhance.Brightness(bg.filter(ImageFilter.GaussianBlur(14))).enhance(.55);night=ImageEnhance.Brightness(bg.filter(ImageFilter.GaussianBlur(30))).enhance(.22)
def hero(h):
    a=Image.open(f'Assets/Aetherweave/Art/FullBody/{h}.png').convert('RGBA');a=a.crop(a.getbbox());k=640/a.height;return a.resize((int(a.width*k),640),3)
art={h:hero(h) for _,_,h,_ in P}
GOLD=(255,226,160)
def bars(d,c):
    for j,(n,l,col) in enumerate((('Harp and strings',1-.15*c,(235,190,110)),('Choir',c,(170,210,255)))):
        y=22+j*40;d.text((24,y+12),n,font=ft(20),fill='white',anchor='lm');d.rounded_rectangle((230,y+2,490,y+22),9,fill=(30,26,40));
        if l>.02:d.rounded_rectangle((230,y+2,230+max(18,int(260*l)),y+22),9,fill=col)
pr=subprocess.Popen(['ffmpeg','-v','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r',str(FPS),'-i','-','-i','/tmp/film.wav','-c:v','libx264','-crf','21','-preset','veryfast','-pix_fmt','yuv420p','-c:a','aac','-b:a','224k','-shortest','-movflags','+faststart','/mnt/user-data/outputs/summon_layers_film.mp4'],stdin=subprocess.PIPE)
for f in range(END*FPS):
    s=f/FPS;c=float(choir(np.array([s]))[0]);sc='menu';q=None
    for a,z,h,nm in P:
        if a+.35<=s<a+VID: sc='video';q=(s-a,h,nm)
        elif a+VID<=s<z: sc='hero';q=(s-a-VID,h,nm)
    if sc=='menu':
        im=menu.copy();d=ImageDraw.Draw(im);d.text((640,300),'Summon menu',font=ft(54),fill=GOLD,anchor='mm');pressed=any(0<=s-a<.35 for a,*_ in P)
        box=(490,520,790,600);d.rounded_rectangle(box,24,fill=(255,214,120) if pressed else (150,40,34),outline=GOLD,width=3);d.text((640,560),'Summon',font=ft(34),fill=(60,20,10) if pressed else 'white',anchor='mm')
    elif sc=='video':
        im=night.copy();d=ImageDraw.Draw(im);r=40+q[0]*55
        for k in range(3): d.ellipse((640-r*(1+k*.5),360-r*(1+k*.5),640+r*(1+k*.5),360+r*(1+k*.5)),outline=(200-50*k,170-45*k,110-20*k),width=3)
        d.text((640,620),'your new summon video goes here',font=ft(28),fill='white',anchor='mm')
        im=Image.blend(im,Image.new('RGB',(W,H),'white'),float(np.clip((q[0]-(VID-.35))/.35,0,1)))
    else:
        im=blur.copy();a=art[q[1]];im.paste(a,(430-a.width//2,70),a);d=ImageDraw.Draw(im);d.text((930,330),q[2],font=ft(64),fill=GOLD,anchor='mm');d.text((930,400),'joins you',font=ft(30),fill='white',anchor='mm')
        im=Image.blend(im,Image.new('RGB',(W,H),'white'),float(np.clip(1-q[0]/.9,0,1)))
    bars(ImageDraw.Draw(im),c);pr.stdin.write(im.tobytes())
pr.stdin.close();pr.wait()
