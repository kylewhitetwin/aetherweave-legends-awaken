import sys,json;sys.argv=['x','y'];sys.path.insert(0,'/tmp/cm')
import city;city.KEEP=[(x,y) for _,x,y in json.load(open('/tmp/cm/spots1.json'))]
_add=city.add
def add(mat,vs,fs,*a,**k):
    if max(v[2] for v in vs)>.2:_add(mat,vs,fs,*a,**k)   # flat paving throws no shadow
city.add=add
import render as r,bpy
for o in bpy.data.objects:
    if o.type=='MESH' and o.name!='g':o.visible_camera=False
c=r.c;c.type='ORTHO';c.sensor_fit='HORIZONTAL';c.ortho_scale=475;r.co.location=(-32.5,2.5,300);r.co.rotation_euler=(0,0,0)
r.sc.render.resolution_x=2560;r.sc.render.resolution_y=2020;r.sc.cycles.samples=24;r.sc.render.image_settings.file_format='PNG';r.sc.render.filepath='/tmp/cm/ground.png';bpy.ops.render.render(write_still=True)
from PIL import Image;import numpy as np
g=np.asarray(Image.open('/tmp/cm/ground.png').convert('RGB').resize((2560,2020)),float);p=np.asarray(Image.open('/tmp/city/city_painting.png').convert('RGB').resize((2560,2020)),float)
k=np.clip((g.sum(2)+1)/(p.sum(2)+1),.6,1.2)   # under a building it isn't black: near the paper's edge they fold down and it shows
Image.fromarray(np.clip(p*k[...,None],0,255).astype('uint8')).save('/home/claude/aetherweave-legends-awaken/Assets/Aetherweave/Resources/MapArt/city_ground.bytes','JPEG',quality=88)
