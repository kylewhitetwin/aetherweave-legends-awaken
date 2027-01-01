"""Paints the mountain backdrops by drawing a made-up landscape slice by slice from a high viewpoint: tex_range_green.png (terraces, forest, a river, snow
peaks behind) and tex_range_snow.png (the high pass). Lit from the left. Clear where the sky shows. Run from the repo root."""
import numpy as np,sys
from PIL import Image,ImageFilter
W,H=2048,1024; SS=2
def rnd(ix,iz,s):
    n=(ix.astype(np.int64)*374761393+iz.astype(np.int64)*668265263+s*1274126177)&0xffffffff; n=((n^(n>>13))*1274126177)&0xffffffff; return ((n^(n>>16))&0xffffff)/float(0xffffff)
def vn(x,z,s=0):
    a=np.floor(x);b=np.floor(z);u=x-a;v=z-b;u=u*u*u*(u*(u*6-15)+10);v=v*v*v*(v*(v*6-15)+10);a=a.astype(np.int64);b=b.astype(np.int64)
    return (rnd(a,b,s)*(1-u)+rnd(a+1,b,s)*u)*(1-v)+(rnd(a,b+1,s)*(1-u)+rnd(a+1,b+1,s)*u)*v
def fbm(x,z,o,s=0):
    r=0;a=.5;t=0
    for i in range(o): r=r+a*vn(x,z,s+i);t+=a;a*=.5;x,z=(x*1.6+z*1.2)*1.0,(z*1.6-x*1.2)*1.0
    return r/t
def ridge(x,z,o,s=0):
    r=0;a=.5;t=0;w=1.
    for i in range(o):
        n=1-np.abs(2*vn(x,z,s+i)-1);n=n*n*w;w=np.clip(n*1.6,0,1);r=r+a*n;t+=a;a*=.52;x,z=x*1.6+z*1.2,z*1.6-x*1.2
    return r/t
def sm(x,a,b): t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def render(kind,out):
    snow=kind=='snow'; w,h=W*SS,H*SS; f=w/1.62; hor=int(h*.44); xs=(np.arange(w)-w/2)/f; top=np.full(w,h,int); img=np.zeros((h,w,4),np.float32); rows=np.arange(h)[:,None]
    def height(x,z):
        wx=x+.5*(fbm(x*.5,z*.5,3,91)-.5);wz=z+.5*(fbm(x*.5,z*.5,3,97)-.5); r=ridge(wx*.42,wz*.42,6,11); d=fbm(wx*2.4,wz*2.4,6,131)-.5; r=np.power(r,.78)*.82+.30*d*sm(z,3.,6.)+.10*np.abs(2*vn(wx*3.1+.6*d,wz*3.1,171)-1)*sm(z,3.5,6.)
        if snow: base=-1.35+1.0*sm(z,2.2,4.4)+.9*sm(z,4.4,9)+1.1*sm(z,8,13); return base+r*(.55+1.9*sm(z,2.4,8.5))-.3
        base=-1.42+.85*sm(z,3.0,5.4)+.75*sm(z,5,9)+.7*sm(z,8,12.5); river=np.abs(z-2.75-.35*np.sin(x*.9+.5)-.5*(fbm(x*.6,z*.1,2,55)-.5)); amp=(.18+.5*sm(z,3.1,5.0)+1.55*sm(z,6,10.5)); g=base+r*amp; return np.maximum(-1.42,g*1.0-(.25*(1-sm(river,.0,.55))))
    z=2.05; n=0
    while z<15 and top.max()>0:
        dz=z*(.0012 if z<6 else .0016); e=z*.0016; x=xs*z; zz=np.full(w,z); h0=height(x,zz); hx=height(x+e,zz); hz=height(x,zz+e); gx=(hx-h0)/e; gz=(hz-h0)/e; slope=np.hypot(gx,gz); c=np.zeros((w,3)); bump=0.
        m1=fbm(x*7,zz*7,4,5); m2=fbm(x*1.7,zz*1.7,3,23); fine=fbm(x*46/ (1+z*.12),zz*46/(1+z*.12),3,71)
        strata=.5+.5*np.sin(h0*46+5*m2+3*m1); rock=np.array([.50,.46,.45])*(.60+.45*m1[:,None]+.30*fine[:,None]+.10*strata[:,None])+np.array([.05,.02,-.02])*(m2[:,None]-.4); grass=np.array([.44,.55,.24])*(.72+.5*m1[:,None])+np.array([.16,.06,-.04])*(m2[:,None]-.45)
        c=np.where((slope>1.05+.5*(m1-.5))[:,None],rock,grass); hh=h0.copy(); wat=np.zeros(w,bool)
        if not snow:
            ter=(sm(m2,.40,.47)*(1-sm(h0,-.38,-.15))*sm(h0,-1.33,-1.25)*(1-sm(z*np.ones(w),5.4,6.2)))>.5
            st=.040; q=h0/st; fr=q-np.floor(q); k=np.floor(q); treadc=np.stack([.50+.34*rnd(k,np.floor(x*2.2),3),.60+.14*rnd(k,np.floor(x*2.2),3),.22+.06*rnd(k,np.floor(x*2.2),9)],1)*(.86+.3*fine[:,None]); riser=np.array([.56,.50,.38])*(.62+.7*fine[:,None]); edge=sm(fr,.80,.86)
            c=np.where(ter[:,None],np.where((fr>.80)[:,None],riser,treadc),c); hh=np.where(ter,(k+edge)*st,h0)
            tree=(~ter)&(fbm(x*2.3,zz*2.3,4,37)>.47)&(h0<.42+.3*(m1-.5))&(h0>-1.37)&(slope<2.2); dot=vn(x*26,zz*26,61)*.6+vn(x*55,zz*55,62)*.4; dot=np.clip((dot-.25)*1.9,0,1); hue=fbm(x*5,zz*5,2,201); c=np.where(tree[:,None],np.stack([.07+.34*dot+.18*(hue-.5),.16+.40*dot,.09+.14*dot],1)*(.75+.5*m2[:,None]),c); hh=np.where(tree,hh+.046*dot+.008,hh); slopey=np.where(tree,(dot-.5)*2.2,0); sn=.98+.35*(m1-.5)
            cx,cz=np.floor(x*15),np.floor(zz*15); fx,fz=x*15-cx,zz*15-cz; home=(rnd(cx,cz,77)<.05)&(h0<-.30)&(h0>-1.36)&(m2>.36)&(m2<.60)&(fx>.14)&(fx<.86)&(fz>.2)&(fz<.85); wallc=np.array([.95,.86,.70])*(.9+.15*fine[:,None]); roofc=np.array([.78,.50,.26])*(.8+.4*fine[:,None]); front=(fz<.36)[:,None]; c=np.where(home[:,None],np.where(front,np.where(((fx>.42)&(fx<.56))[:,None],np.array([.30,.2,.16]),wallc),roofc),c); hh=np.where(home,hh+np.where(fz<.36,.026,.026+.030*(1-np.abs(fz-.60)/.3)),hh); tree=tree&~home; ter=ter&~home
            wat=h0<=-1.415; c=np.where(wat[:,None],np.array([.36,.60,.70])*(.9+.25*fine[:,None]),c)
        else:
            c=np.where((slope<=1.05)[:,None],np.array([.52,.48,.46])*(.7+.4*m1[:,None]),c); tree=(fbm(x*2.1,zz*2.1,4,37)>.56)&(h0<-.35+.4*(m1-.5))&(slope<1.7); dot=vn(x*30,zz*30,61)*.6+vn(x*62,zz*62,62)*.4; slopey=np.where(tree,(dot-.5)*2.4,0); dot=np.clip((dot-.25)*1.9,0,1); c=np.where(tree[:,None],np.stack([.05+.50*dot**3,.12+.50*dot**2.4,.12+.56*dot**2.4],1),c); hh=np.where(tree,hh+.045*dot,hh); sn=-1.3; 
        sl=slope*(.8+.5*m1); s=sm(h0,sn-.12,sn+.25)*(1-sm(sl,1.5,2.9)); 
        if snow: s=np.where(tree,0,s)
        c=c*(1-s[:,None])+np.array([.80,.84,.92])*(.90+.14*fine[:,None])*s[:,None]
        L=np.array([-.72,.56,-.42]); nl=1/np.sqrt(1+gx*gx+gz*gz); lit=np.clip((-gx*L[0]+L[1]-gz*L[2])*nl,0,None)+slopey*.10; lit=np.clip(lit,0,1.15)
        far=height(x-.10*(1+z*.1),zz)-h0-.085*(1+z*.1); shadow=sm(far,-.02,.05); lit=lit*(1-.62*shadow); col=c*(np.array([.36,.44,.60])+np.array([1.14,1.00,.78])*lit[:,None]); haze=1-np.exp(-max(0,z-2.6)/(13. if not snow else 15.)); col=col*(1-haze)+np.array([.70,.80,.92])*haze; low=np.clip((-.2-h0)*.18*sm(np.array(z),3.2,6),0,.35); col=col*(1-low[:,None])+np.array([.80,.88,.94])*low[:,None]
        y=np.clip((hor-hh/z*f).astype(int),0,h); hit=y<top
        if hit.any(): mk=(rows>=y[None,:])&(rows<top[None,:]); rr,cc=np.nonzero(mk); img[rr,cc,:3]=col[cc]; img[rr,cc,3]=1; top=np.minimum(top,y)
        z+=dz; n+=1
    a=img[...,3]; im=Image.fromarray((np.clip(img,0,1)*255).astype(np.uint8),'RGBA'); rgb=im.convert('RGB').filter(ImageFilter.MedianFilter(3)).resize((W,H),Image.LANCZOS).filter(ImageFilter.UnsharpMask(1.2,70,2)); al=im.getchannel('A').resize((W,H),Image.LANCZOS)
    # the sky's hidden colour is the ridge's own, so no dark line shows round it
    arr=np.array(rgb); A=np.array(al); first=np.argmax(A>250,axis=0)
    for cx in range(W): arr[:first[cx],cx]=arr[min(H-1,first[cx]+1),cx]
    o=Image.fromarray(arr).convert('RGBA'); o.putalpha(al); o.save('Assets/Aetherweave/Resources/Textures/Lodge3D/'+out); print(kind,n,A.mean())
if __name__=='__main__':
    for k in (sys.argv[1:] or ['green','snow']): render(k,'tex_range_%s.png'%k)
