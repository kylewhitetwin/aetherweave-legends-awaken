import sys;sys.path.insert(0,'/home/claude/aetherweave-legends-awaken/Tools/art/banner')
from film_banner import *
import subprocess
from multiprocessing import Pool
from scipy.io import wavfile; from scipy.signal import resample_poly
P='/mnt/user-data/uploads/Aetherweave/StagePictures/';FPS=60;plan=[];cue=[]
bgs=functools.lru_cache(None)(lambda b:Image.open(P+b+'.png').convert('RGB').resize((W,H),Image.LANCZOS))
def add(id,b,rate,cap):
    id={'tochin':next(c['id'] for c in CH.values() if c['name'].startswith('Tochin'))}.get(id,id)
    for i in range(36): plan.append((None,b,0,cap))
    f=len(plan);e=CH[id]['element'];cue.extend([(f-30,'SFX/sfx_ult',.5),(f,'SFX/sfx_whoosh',.55),(f,'E/banner_'+e,1.),(f+int(1.12/rate*FPS),'E/banner_%s_out'%e,.9)])
    for i in range(int(1.66/rate*FPS)): plan.append((id,b,i/FPS*rate,cap))
add('lin','Jungle_Day_Clear',1,'Lin, at game speed');add('lin','Jungle_Day_Clear',.35,'Lin, slowed down')
for a,b,c in (('durgan','Courtyard_Empty_Dawn_War','Ember: fire'),('ari','Causeway_Dawn_Clear','Tide: water'),('bartholomew','Gardens_Day_Clear','Solar: a struck bowl'),('kemmet','Halls_Empty_Dusk_Clear','Arcane: a low hum'),('tochin','City_Day_Clear','Verdant: leaves')): add(a,b,1,c)
for i in range(30): plan.append((None,'City_Day_Clear',0,''))
ft=F(24,'Cinzel-Bold')
def one(a):
    i,(id,b,t,cap)=a;im=frame(id,bgs(b),t) if id else bgs(b).copy();ImageDraw.Draw(im).text((1262,702),cap,font=ft,fill='white',anchor='rs',stroke_width=3,stroke_fill='black');im.save('/tmp/ff/%04d.jpg'%i,quality=94)
if __name__=='__main__':
    subprocess.call('rm -rf /tmp/ff;mkdir -p /tmp/ff',shell=True)
    with Pool(2) as p: p.map(one,list(enumerate(plan)),chunksize=12)
    n=int(len(plan)/FPS*44100);m=np.zeros(n+44100*3)
    for c,k,v in cue:
        s,a=wavfile.read(R+(k.replace('E/','Resources/Audio/Elements/') if k[0]=='E' else 'Audio/'+k)+'.wav');a=a.astype(float)/32768;a=a.mean(1) if a.ndim>1 else a;a=resample_poly(a,44100,s) if s!=44100 else a;i=int(c/FPS*44100);a=a[:len(m)-i][:int(1.9*44100)];m[i:i+len(a)]+=a*v*np.clip((len(a)-np.arange(len(a)))/8000,0,1)
    wavfile.write('/tmp/ff.wav',44100,np.int16(np.tanh(m[:n])*32000))
    subprocess.check_call('ffmpeg -y -loglevel error -framerate 60 -i /tmp/ff/%04d.jpg -i /tmp/ff.wav -c:v libx264 -pix_fmt yuv420p -crf 18 -c:a aac -b:a 192k -movflags +faststart /mnt/user-data/outputs/Ultimate_Banner_Finished.mp4',shell=True);print(len(plan)/FPS,np.abs(m).max(),[c for c in cue][-4:])
