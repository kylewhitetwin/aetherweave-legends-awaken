import sys;sys.path.insert(0,'/tmp/cm')
import os;os.environ['VIEW']='full'
import city,collections,re,inspect
src=open('/tmp/wm/world3.py').read()
import time
import world3 as w
tot=0
for n,(V,F,U,C,_) in city.M.items():
    t=sum(len(f)-2 for f in F);tot+=t;print('%-10s verts %7d tris %7d'%(n,len(V),t))
print('TOTAL',tot,'heads',sum(sum(len(f)-2 for f in F) for _,F,_,_ in w.SMOOTH))
