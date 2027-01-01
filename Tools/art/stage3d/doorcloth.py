"""Paints tex_door_cloth.png: a dark doorway with a woven cloth drawn to one side (the natives have no hinged doors). Run from the repo root."""
import numpy as np, math
from PIL import Image, ImageDraw, ImageFilter
W,H=512,1024; r=np.random.default_rng(4)
yy,xx=np.mgrid[0:H,0:W].astype('f4'); im=np.zeros((H,W,3),'f4')
g=np.clip(yy/H,0,1); im[:]=np.array([34,22,18])*(0.7+1.0*g[...,None]**2)+np.array([30,16,8])*(g[...,None]**4)
base=Image.fromarray(im.clip(0,255).astype('uint8')); d=ImageDraw.Draw(base)
# the cloth: hangs from a cane rod, covers two thirds, its free edge pulled aside
S=2; c=Image.new('RGBA',(W*S,H*S)); q=ImageDraw.Draw(c); RED,CREAM,TEAL,GOLD=(176,50,38),(240,222,180),(44,128,124),(232,172,64)
def edge(y): t=y/(H*S); return W*S*(0.80-0.20*math.sin(min(1,t*1.5)*math.pi/2)+0.05*t)
q.polygon([(0,40*S)]+[(edge(y),y) for y in range(40*S,980*S,8)]+[(0,980*S)],fill=RED)
def band(y0,y1,col): q.polygon([(0,y0*S)]+[(edge(y*S),y*S+6*math.sin(y*.05)) for y in range(y0,y1+1)]+[(0,y1*S)],fill=col)
for y in (120,420,720,905): band(y,y+14,CREAM); band(y+58,y+72,CREAM); band(y+18,y+54,TEAL)
for y in (120,420,720,905):
    for i in range(9): x=(22+i*48)*S; q.polygon([(x,(y+36)*S),(x+16*S,(y+22)*S),(x+32*S,(y+36)*S),(x+16*S,(y+50)*S)],fill=GOLD) if x+32*S<edge((y+36)*S) else None
for y in (270,570,840):
    for i in range(7): x=(20+i*56)*S; q.line([(x,(y+30)*S),(x,y*S),(x+28*S,y*S),(x+28*S,(y+18)*S),(x+14*S,(y+18)*S)],fill=CREAM,width=7*S) if x+30*S<edge((y+16)*S) else None
for i in range(40): x=i*9*S; q.line([(x,978*S),(x+r.uniform(-4,4)*S,1008*S)],fill=CREAM,width=3*S) if x<edge(970*S) else None
c=np.asarray(c.resize((W,H),Image.LANCZOS)).astype('f4'); a=c[...,3:]/255
fold=1+.20*np.sin(xx/W*34+2.2*np.sin(yy/H*2.2))+.06*np.sin(xx/W*71+1)-.16*(xx/W>.0)*np.clip((xx/W-.45)*1.4,0,1); weave=1+.05*np.sin(xx*1.57)*np.sin(yy*1.57)
col=c[...,:3]*(fold*weave*(0.98-.18*yy/H))[...,None]
sh=np.asarray(Image.fromarray((a[...,0]*255).astype('uint8')).filter(ImageFilter.GaussianBlur(14))).astype('f4')/255
b=np.asarray(base).astype('f4')*(1-.5*sh[...,None]); out=b*(1-a)+col*a
o=Image.fromarray(out.clip(0,255).astype('uint8')); d=ImageDraw.Draw(o); d.rectangle([0,24,W,44],fill=(150,106,64)); d.line([(0,28),(W,28)],fill=(206,160,104),width=4); [d.ellipse([x-9,20,x+9,52],outline=(226,204,160),width=5) for x in range(20,420,62)]
o.save('Assets/Aetherweave/Resources/Textures/Lodge3D/tex_door_cloth.png')
