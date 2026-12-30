import re
src=open('/tmp/wm/sheet4.py').read().split("L={k:lab(k)")[0];exec(src)
for k,n in((8,'New_world_Intipacha'),(1,'New_world_Tonatitlan')):lab(k).save('/mnt/user-data/outputs/%s.jpg'%n,quality=92)
Image.open('k_whole0.png').convert('RGB').save('/mnt/user-data/outputs/New_world_mockup.jpg',quality=92)
