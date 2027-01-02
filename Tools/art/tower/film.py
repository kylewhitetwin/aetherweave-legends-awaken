import sys;STILL=sys.argv[1:] ;sys.argv=['x']
TF=open('/tmp/trickfilm.py').read();TF=TF[:TF.index("out='/tmp/trf'")];exec(TF.replace("exec(head)","exec(head.replace('W,H=1280,576','W,H=1280,720'))"))
TEX[5]=TEX[6]=tx(ult)
sys.path.insert(0,R+'/Tools/art/banner');import film_banner as FB
from scipy.ndimage import gaussian_filter
import functools,math
WIDE=(17,30,30,17.0,tuple(At(-.1,2.0,.35)))
def setcam(c):
    r_,u_,f_=draw.rot(c[0],c[1]);e_=np.array(c[4])-f_*c[3];g_['eye']=e_;g_['VP']=draw.persp(c[2],W/H,.5,600)@draw.view(e_,r_,u_,f_);g_['cam']=c
setcam(WIDE)
bgp='/tmp/sh_bg.png'
draw.render('/tmp/d_HighPass_Night_Clear2',bgp,cam=WIDE,W=W,H=H,stage_glsl=after.G,hero_glsl=after.HERO,herolight=True,heroes=False);BG=Image.open(bgp).convert('RGB').resize((W,H))
V_=np.array([.62,.36,1.]);hero0=hero
@functools.lru_cache(None)
def dark(id,pose):   # ChibiSprite.shader with _Bound on
    im,an,hp=hero0(id,pose);a=np.asarray(im.convert('RGBA'),float)/255;al=a[...,3];n=al.shape[0];from scipy.ndimage import shift
    def Near(r): d=r*.7071*n;q=r*n;return sum(np.roll(np.roll(al,int(round(y)),0),int(round(x)),1) for x,y in((q,0),(-q,0),(0,q),(0,-q),(d,d),(-d,-d),(d,-d),(-d,d)))/8
    g=(a[...,:3]@np.array([.3,.59,.11]))[...,None];st=np.clip((al-.5)*2,0,1);ln=(np.clip((1-Near(.0045))*1.5,0,1)*st*st*(3-2*st))[...,None]
    o=np.array([.045,.03,.10])+np.clip((g-.06)*1.25,0,1)**1.25*np.array([.48,.35,.84]);o=o*.86+a[...,:3]*.14+V_*ln*.72;h=Near(.011)*.5+Near(.024)*.35
    c=V_*(1-al[...,None])+o*al[...,None];A=np.clip(al+h*.55*(1-al),0,1);return Image.fromarray(np.uint8(np.clip(np.dstack([c,A]),0,1)*255)).transpose(Image.FLIP_LEFT_RIGHT).convert('RGBa'),[im.size[0]-an[0],an[1]],hp
g_['hero']=lambda id,p: dark(id[2:],p) if id.startswith('s_') else hero0(id,p)
class S(Act):
    def __init__(a,id,home,h=2.5,**k): Act.__init__(a,'s_'+id,home,True,h);a.sc=h/2.5;a.hp=lambda t:1.;a.en_=lambda t:0.
def chibi2(base,a,pose,pos,t,hurt,al=1.):
    sy=1+.012*np.sin(t*3+len(a.id));mx=0
    if pose=='hurt' and 0<=hurt<.3: mx=(.22 if a.en else -.22)*(1-hurt/.3)
    try: im,an,hp=g_['hero'](a.id,pose)
    except Exception: im,an,hp=g_['hero'](a.id,{'attack':'strike'}.get(pose,'idle'))
    c,w=proj(pos);px=H/2/np.tan(np.radians(15))/w*a.h/hp;q=im.resize((int(im.size[0]*px),int(im.size[1]*px*sy)),Image.LANCZOS).convert('RGBA')
    r,g,b,A_=q.split()
    if 0<=hurt<.12: r,g,b=[z.point(lambda v:min(255,v+80)) for z in(r,g,b)]
    if al<1: A_=A_.point(lambda v:int(v*al))
    q=Image.merge('RGBA',(r,g,b,A_));base.paste(q,(int(c[0]-an[0]*px+mx*px*hp/2.5),int(c[1]-an[1]*px*sy)),q)
def strings(im,a,pos,t,cut,lag):
    if cut>=1: return im
    rg=np.random.default_rng(len(a.id)*7+ord(a.id[2])*13+ord(a.id[3]));lay=Image.new('RGBA',(W,H));d=ImageDraw.Draw(lay);Rt=At(1,0,0)-At(0,0,0)
    for i in range(5):
        x=(i-2)*.13+(rg.random()-.5)*.08;y=.42+.46*rg.random();ph=rg.random()*6.3;ln=(rg.random()-.5)*.9;foot=pos+Rt*x*a.h+np.array([0,y*a.h,0]);top=lag+Rt*(x*a.h*.6+ln)+np.array([0,11,0]);pts=[]
        for s in range(11):
            k=s/10;q=cut*cut+(1-cut*cut)*k;p=foot+(top-foot)*q+Rt*(np.sin(t*1.7+ph+q*5)*.07*np.sin(np.pi*min(1,q*1.3))*(1+5*cut));pts.append((proj(p)[0],(1-cut)*(.9-.55*k)))
        for s in range(10): d.line([tuple(pts[s][0]),tuple(pts[s+1][0])],fill=(204,163,255,int(255*pts[s][1]*.9)),width=2)
    im=im.convert('RGBA');im.alpha_composite(lay);return im.convert('RGB')
ft=lambda z:ImageFont.truetype(R+'/Assets/Aetherweave/Resources/Fonts/Cinzel-Bold.ttf',z)
def hit(t,el,i,txt,col=Wt,big=False,left=None,snd=True):
    a=acts[i];q=a.at(t);l=(not a.en);ev.append('%.3f hit %s %s %s %s%s'%(t,el,v(q+up),v(q),'big' if big else 'small',' left' if l else ''));hurts.append((t,i));num(t,i,txt,col)
    if snd: say(t,EL%(el.lower()+'_hit'),.7);say(t,SFX%('crit' if big else 'hit'),.6)
# ------------------------------------------------------------------ the fight
P_=lambda s,d:A(s,d)
Wd=lambda x,z:np.array([x,0.,z])
H_=[('brannoc',Wd(-3.0,-1.5)),('kael',Wd(-3.2,.7)),('pip',Wd(-3.2,2.9)),('lumen',Wd(-6.0,-.4)),('corin',Wd(-6.1,1.9))]
E_L=[('bartholomew',Wd(3.3,-2.0),2.5),('durgan',Wd(4.5,.8),3.05),('lucien',Wd(4.1,3.8),2.5),('xico',Wd(7.5,-1.1),2.5),('noct',Wd(8.1,2.3),2.5)]
g_['acts']=[Act(i,p) for i,p in H_]+[S(i,p,h) for i,p,h in E_L];g_['ev']=[];g_['hurts']=[];g_['nums']=[];N=0;track=[]
br,ka,pi,lu,co,ba,du,lc,xi,no=acts
lin=lambda *k:(lambda t:float(np.interp(t,[q[0] for q in k],[q[1] for q in k])))
for i in range(10): wear(0,i)
near=lambda a,s:a.home+At(s,0,0)-At(0,0,0)
banner_=[]   # (t, words, colour)
# 1 Noct's real Skill: a stun
no.pose(.9,1.7,'skill');ev.append('0.95 gather Arcane %s -2.5'%v(no.home));say(.95,SFX%'skill',.55);ev.append('1.350 bolt Arcane %s %s .25'%(v(no.home+up),v(ka.home+up)));hit(1.6,'Arcane',1,'1,240');ev.append('1.700 stunned 1');wear(1.8,1,'stun 0,2.5');say(1.7,EL%'stunned',.9);num(1.72,1,'Stunned',RD);banner_.append((.9,'Dirge of Stillness',VI))
# 2 Bartholomew taunts, Tochin has to go for him
ba.pose(2.5,3.3,'guard');ev.append('2.600 challenge 5');ev.append('2.700 shieldup 5');say(2.6,EL%'boss_land',.6);say(2.7,SFX%'shield',.7);wear(2.9,5,'shield,taunt');num(2.65,5,'Taunt',Y);banner_.append((2.5,'He taunts: hit him first',Y))
pi.strike(4.0,near(ba,-1.45),.35,.4,.42);hit(4.0,'Verdant',5,'1,620')
# 3 Xico answers a hit with a counter
xi.pose(4.9,5.3,'skill');ev.append('5.000 poised 8');wear(5.1,8,'counter');say(5.,SFX%'shield',.5)
br.strike(6.1,near(ba,-1.45),.95,.4,.42);hit(6.1,'Tide',5,'980');xi.leap(6.35,6.62,near(ba,-.2)+np.array([0,0,0]),.3);xi.pose(6.6,7.0,'strike');hit(6.72,'Verdant',0,'1,410');num(6.45,8,'Counter!',Y);wear(6.6,8);xi.leap(7.15,7.5,xi.home,.7)
# 4 Durgan's Ultimate
T4=8.2;du.pose(T4,T4+1.0,'ultimate');ev.append('%.3f charge FireWreath Ember %s 3.05 1.0'%(T4,v(du.home)));say(T4,SFX%'ult',.75);say(T4+.05,EL%'boss_warn',.7);mid=near(br,1.3)+np.array([0,0,0]);du.leap(T4+.95,T4+1.35,near(ka,1.5),1.6);du.pose(T4+1.35,T4+2.1,'strike')
ev.append('%.3f finisher Ember 2.5 %s left'%(T4+1.25,';'.join(v(a.home) for a in(br,ka,pi))));say(T4+1.25,EL%'ember_ult',.9);banner_.append((T4,'Bloodroar Rampage',VI))
for k,(i,n) in enumerate(((0,'2,310'),(1,'2,870!'),(2,'2,540'))): hurts.append((T4+1.6+.05*k,i));num(T4+1.62+.05*k,i,n,(255,208,74))
wear(7.7,5);say(T4+1.6,SFX%'crit',.7);wear(T4+1.0,1);du.leap(T4+2.25,T4+2.65,du.home,.9)
# 5 Mateo answers with his own: the banner, then the finisher; Lucien falls
T5=11.6;ka.pose(T5,T5+4.2,'ultimate');ev.append('%.3f charge FireWreath Ember %s 2.5 1.5'%(T5,v(ka.home)));say(T5,SFX%'ult',.75);BT=T5+.75;say(BT,SFX%'whoosh',.55);say(BT,EL%'banner_ember',1);say(BT+1.12,EL%'banner_ember_out',.9)
fin=BT+1.75;ka.leap(BT+1.4,BT+1.75,near(lc,-1.6),1.2);ka.pose(fin,fin+.7,'strike');ev.append('%.3f finisher Ember 2.5 %s right'%(fin-.1,v(lc.home)));say(fin-.1,EL%'ember_ult',.9);hurts.append((fin+.25,7));num(fin+.28,7,'12,480!',(255,208,74));say(fin+.25,SFX%'crit',.8);DIE=fin+.55;lc.pose(fin+.25,99,'hurt');ka.leap(fin+1.0,fin+1.4,ka.home,.9);TOT=fin+2.6
no.en_=lin((0,.6),(1.6,.75),(20,.75));du.en_=lin((0,.55),(3,.7),(7.8,1),(T4+.2,1),(T4+.35,0),(20,.05));ba.en_=lin((0,.1),(2.7,.4),(6.2,.5));lc.en_=lin((0,.3),(9,.45));xi.en_=lin((0,.2),(5.1,.5))
ba.hp=lin((0,1),(4,1),(4.1,.93),(6.1,.93),(6.2,.88));lc.hp=lin((0,.52),(fin+.25,.52),(fin+.4,0))
fr=run(ev,int(TOT*60)+10,'shadow');fnt=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',15)
subprocess.call('rm -rf /tmp/shf;mkdir -p /tmp/shf',shell=True);lag={}
def frame(t):
    dk=max(np.interp(t,[T4,T4+.25,T4+1.9,T4+2.2],[0,1,1,0]),np.interp(t,[T5,T5+.25,fin+.6,fin+.9],[0,1,1,0]));im=Image.fromarray(np.uint8(np.asarray(BG)*(1-.5*dk)))
    zoom=1.
    pos=[a.at(t) for a in acts];od=sorted(range(10),key=lambda q:-proj(pos[q]*[1,0,1])[1]);lit=6 if t<10.8 else 1
    for q in range(5,10):
        a=acts[q];lg=a.at(t-.14);im=strings(im,a,pos[q],t,max(0,(t-DIE)*1.9) if a is lc else 0,lg*.5+a.home*.5)
    for q in od: p=pos[q];blob(im,np.array([p[0],0,p[2]]),1)if not(acts[q] is lc and t>DIE+.3) else 0
    for q in od:
        a=acts[q];hu=[t-h for h,j in hurts if j==q and t>=h];hu=min(hu) if hu else -1;po=a.now(t);po='hurt' if po=='idle' and 0<=hu<.4 else po
        if q==1 and 1.8<t<T4+1 and po=='idle': po='hurt'
        al=1-min(1,max(0,(t-DIE)/.5)) if a is lc else 1
        if al<=0: continue
        lay=im.copy();chibi2(lay,a,po,pos[q],t,hu,al)
        if dk and q!=lit: A_=np.asarray(lay,float);B_=np.asarray(im,float);m=(np.abs(A_-B_).max(2,keepdims=True)>2);lay=Image.fromarray(np.uint8(np.where(m,A_*(1-.45*dk),B_)))
        im=lay
    im=light(im,fr[min(len(fr)-1,int(round(t*60)))])
    for th,mag in((T4+1.6,14),(fin+.25,15)):
        if 0<=t-th<.35: s=int(mag*(1-(t-th)/.35)*np.sin((t-th)*85));z=np.asarray(im);im=Image.fromarray(np.pad(z,((max(s,0),max(-s,0)),(0,0),(0,0)),'edge')[max(-s,0):max(-s,0)+H])
    clean=im.copy();dr=ImageDraw.Draw(im)
    for q in range(5,10):
        a=acts[q];hp=a.hp(t)
        if hp<=.001: continue
        c,_=proj(a.home);x0,y0=int(c[0]-56),int(c[1]+14);dr.rectangle((x0-3,y0-3,x0+115,y0+13),fill=(18,12,10),outline=(196,146,66),width=2);dr.rectangle((x0,y0,x0+int(112*hp),y0+10),fill=(222,72,58));e=a.en_(t);dr.rectangle((x0-1,y0+16,x0+113,y0+21),fill=(18,12,10));dr.rectangle((x0,y0+17,x0+int(112*e),y0+20),fill=(255,215,120) if e>.99 and int(t*7)%2 else (255,200,64) if e>.99 else (176,120,255))
    for q in range(5):
        a=acts[q];c,_=proj(a.home);x0,y0=int(c[0]-50),int(c[1]+14);hp=.95 if t<T4+1.6 or q>2 else .62;dr.rectangle((x0-3,y0-3,x0+103,y0+11),fill=(18,12,10),outline=(196,146,66),width=2);dr.rectangle((x0,y0,x0+int(100*hp),y0+8),fill=(74,214,120))
    seen={}
    for t0,q,txt,col in nums:
        g=t-t0
        if not 0<=g<1.1: continue
        k=seen.get(q,0);seen[q]=k+1;c,_=proj(acts[q].at(t0)+np.array([0,acts[q].h,0]));dr.text((c[0],c[1]-34*(1-(1-min(1,g/.8))**3)-k*32),txt,font=NUM,fill=col,stroke_width=3,stroke_fill=(30,16,8),anchor='mm')
    for t0,txt,col in banner_:
        if 0<=t-t0<1.4: w=dr.textlength(txt,font=ft(30));y=70;dr.rounded_rectangle((W/2-w/2-26,y-26,W/2+w/2+26,y+26),8,fill=(22,16,18),outline=(196,146,66),width=3);dr.text((W/2,y),txt,font=ft(30),fill=col,anchor='mm')
    dr.text((20,20),'The Threadbound',font=ft(24),fill=(255,226,160),stroke_width=3,stroke_fill='black')
    b=t-BT
    if 0<=b<1.66: im=FB.frame('kael',clean,b,im)
    return im
if STILL:
    L=[float(x) for x in STILL];S_=Image.new('RGB',(1920,540*((len(L)+1)//2)))
    for i,t in enumerate(L): S_.paste(frame(t).resize((960,540),Image.LANCZOS),(i%2*960,i//2*540))
    S_.save('/tmp/shf.jpg',quality=90)
else:
    from multiprocessing import Pool
    N=int(TOT*30)
    for i in range(N): frame(i/30).save('/tmp/shf/%04d.jpg'%i,quality=94)
    mix=np.zeros(int((TOT+2)*44100))
    for t,p,vol in track:
        sr,a=wavfile.read(p);a=a.astype(float)/32768;a=a.mean(1) if a.ndim>1 else a;a=resample_poly(a,44100,sr) if sr!=44100 else a;i=int(t*44100);a=a[:len(mix)-i];mix[i:i+len(a)]+=a*vol
    wavfile.write('/tmp/shf.wav',44100,np.int16(np.tanh(mix[:int(N/30*44100)])*32000))
    subprocess.check_call(['ffmpeg','-y','-loglevel','error','-framerate','30','-i','/tmp/shf/%04d.jpg','-i','/tmp/shf.wav','-c:v','libx264','-pix_fmt','yuv420p','-crf','18','-c:a','aac','-b:a','192k','-movflags','+faststart','/mnt/user-data/outputs/Threadbound_Fight_Film.mp4']);print(TOT)
