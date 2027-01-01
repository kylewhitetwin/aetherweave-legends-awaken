"""Packs the game's own art for the battle places: tex_all_folk.png (every townsperson, 8 x 4) and tex_own_crops.png (the farm's crops, 4 x 4). Run from the repo root."""
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from paintkit import *
R='Assets/Aetherweave/Resources/'; D=R+'Textures/Lodge3D/'
FOLK='child_opossum_boy child_opossum_girl child_squirrel_boy child_squirrel_girl servant_deer_boy servant_deer_girl servant_rabbit_boy servant_rabbit_girl servant_xolo_boy servant_xolo_girl adult_coati_man adult_coati_woman adult_kinkajou_man adult_kinkajou_woman adult_peccary_man adult_peccary_woman farmer_deer fisherman_cormorant fisherman_otter merchant_armadillo nobleman_macaw noblewoman_macaw servant_deer_man servant_deer_woman servant_rabbit_man servant_rabbit_woman servant_xolo_man servant_xolo_woman soldier_coyote soldier_ocelot soldier_puma adult_kinkajou_woman'.split()
CROPS='grow_amaranth_3 grow_beans_3 grow_cacao_3 grow_chili_3 grow_maguey_3 grow_maize_3 grow_marigold_3 grow_metz_3 grow_squash_3 grow_tule_3 egret reed_clump dish_milpa dish_tamales seed_bag farm_torch'.split()
def pack(names,folder,cols,rows,W,H,out):
    f=Image.new('RGBA',(cols*W,rows*H))
    for i,n in enumerate(names):
        im=Image.open(R+folder+n+'.png').convert('RGBA'); im=im.crop(im.getchannel('A').point(lambda v:255*(v>20)).getbbox()); k=min((W-10)/im.width,(H-10)/im.height); im=im.resize((int(im.width*k),int(im.height*k)),Image.LANCZOS); f.paste(im,(i%cols*W+(W-im.width)//2,(rows-1-i//cols)*H+H-im.height-1))
    bleed(f).save(D+out)
pack(FOLK,'Citizens/Full/',8,4,256,384,'tex_all_folk.png'); pack(CROPS,'Farm/',4,4,512,512,'tex_own_crops.png')
