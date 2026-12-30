import sys,json;sys.argv=['x','y'];sys.path.insert(0,'/tmp/cm')
import city;city.KEEP=[(x,y) for _,x,y in json.load(open('/tmp/cm/spots1.json'))]
import render as r,bpy
for o in bpy.data.objects:
    if o.type=='MESH' and o.name!='g':o.visible_camera=False
c=r.c;c.type='ORTHO';c.sensor_fit='HORIZONTAL';c.ortho_scale=475;r.co.location=(-32.5,2.5,300);r.co.rotation_euler=(0,0,0)
r.sc.render.resolution_x=2560;r.sc.render.resolution_y=2020;r.sc.cycles.samples=24;r.sc.render.image_settings.file_format='PNG';r.sc.render.filepath='/tmp/cm/ground.png';bpy.ops.render.render(write_still=True)
from PIL import Image
Image.open('/tmp/cm/ground.png').convert('RGB').resize((2560,2020)).save('/home/claude/aetherweave-legends-awaken/Assets/Aetherweave/Resources/MapArt/city_ground.bytes','JPEG',quality=88)
