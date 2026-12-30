"""Step E: the shade of each place over the ground's pictures, then the files the game loads."""
import sys,numpy as np;sys.path.insert(0,'/tmp/wm')
from PIL import Image;from shade import shade
OUT=sys.argv[1]+'/';N=1024;big=Image.new('RGB',(4096,2560));tot=0;import os
for y in range(5):
    for x in range(8):
        im=np.asarray(Image.open('/tmp/wx/g_%d_%d.png'%(x,y)).convert('RGB'),np.float32)/255;X,Y=np.meshgrid(-32+x*8+(np.arange(N)+.5)/N*8,-20+y*8+(np.arange(N)[::-1]+.5)/N*8)
        im=np.clip(shade(im**2.2,X,Y),0,1)**(1/2.2);p=Image.fromarray((im*255+.5).astype('uint8'));f=OUT+'world_%d_%d.bytes'%(x,y);p.save(f,'JPEG',quality=86);tot+=os.path.getsize(f);big.paste(p.resize((512,512),Image.LANCZOS),(x*512,(4-y)*512))
big.resize((2048,1280),Image.LANCZOS).save(OUT+'world_over.bytes','JPEG',quality=90);big.save('/tmp/wx/over.png');print('ground KB',tot//1024)
