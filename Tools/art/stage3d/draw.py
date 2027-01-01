import sys,json,struct,numpy as np,moderngl,math,os
from PIL import Image
RES=os.environ['AW']+'/Assets/Aetherweave/Resources/'
def rot(pitch,yaw):
    p,y=math.radians(pitch),math.radians(yaw)
    f=np.array([math.sin(y)*math.cos(p),-math.sin(p),math.cos(y)*math.cos(p)]); r=np.array([math.cos(y),0,-math.sin(y)]); u=np.cross(f,r); return r,u,f
def view(eye,r,u,f):
    m=np.eye(4); m[0,:3]=r;m[1,:3]=u;m[2,:3]=-f; m[:3,3]=-m[:3,:3]@eye; return m
def persp(fov,a,n,fa):
    t=1/math.tan(math.radians(fov)/2); m=np.zeros((4,4)); m[0,0]=t/a;m[1,1]=t;m[2,2]=(fa+n)/(n-fa);m[2,3]=2*fa*n/(n-fa);m[3,2]=-1; return m
def ortho(w,n,f): return np.diag([1/w,1/w,-2/(f-n),1.])+np.array([[0,0,0,0],[0,0,0,0],[0,0,0,-(f+n)/(f-n)],[0,0,0,0]])
COMMON=open('common.glsl').read() if os.path.exists('common.glsl') else ''
VS='''#version 330
in vec3 p;in vec3 n;in vec2 uv;in vec4 col;uniform mat4 VP;uniform mat4 SP;uniform vec4 st;out vec3 w;out vec3 N;out vec2 t;out vec4 c;out vec4 s;
void main(){w=p;N=n;t=uv*st.xy+st.zw;c=col;s=SP*vec4(p,1);gl_Position=VP*vec4(p,1);}'''
FS='''#version 330
in vec3 w;in vec3 N;in vec2 t;in vec4 c;in vec4 s;out vec4 o;uniform sampler2D tex,bump,tex2,sh;uniform int mode;uniform vec4 col,emit;uniform float hasBump,bs,clipA,smo,shStr,time;uniform vec3 L,sun,sky,eq,gr,fog,eye;uniform vec2 fr;uniform vec4 P0,P1,P2,P3,P4,P5,F0,F1,F2,F3,F4,F5,FT;
float shadow(vec3 nn){vec3 q=s.xyz/s.w*.5+.5;float b=max(.0012*(1-dot(nn,-L)),.0005),a=0;for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++)a+=texture(sh,q.xy+vec2(i,j)*.6/4096.).r<q.z-b?0.:1.;return mix(1,a/25.,shStr);}
vec3 amb(vec3 n){return max(vec3(0),eq+(sky-eq)*(max(n.y,0)*1.0)+(gr-eq)*max(-n.y,0.));}
//STAGE
void main(){
 if(mode==0){vec4 k=texture(tex,t)*col*c;if(k.a<.004)discard;o=k;return;}
 float bi=mode==2?clamp((length(eye-w)-27.)/34.,0.,1.)*2.4*P5.w:0.; vec4 a=texture(tex,t,bi)*col;if(clipA>0&&a.a<clipA)discard;
 vec3 n=normalize(N);if(!gl_FrontFacing&&clipA>0&&mode==1)n=-n;
 vec3 dpx=dFdx(w),dpy=dFdy(w);vec2 du=dFdx(t),dv=dFdy(t);
 if(hasBump>0){vec3 T=dpx*dv.y-dpy*du.y,B=dpy*du.x-dpx*dv.x;float m=max(length(T),length(B));if(m>1e-9){vec3 b=texture(bump,t).rgb*2-1;b.xy*=bs;n=normalize(mat3(T/m,B/m,n)*b);}}
 if(mode==2){o=stage(a,n);return;}
 float nl=max(dot(n,-L),0.);vec3 lit=a.rgb*.96*(amb(n)+sun*nl*shadow(normalize(N)));
 vec3 V=normalize(eye-w),H=normalize(V-L);lit+=sun*shadow(normalize(N))*nl*pow(max(dot(n,H),0),mix(8,200,smo))*smo*.6; if(smo>.5)lit=mix(lit,sky,.25*pow(1-max(dot(n,V),0),3)+.1);
 lit+=emit.rgb; float f=clamp((fr.y-length(eye-w))/(fr.y-fr.x),0,1);o=vec4(mix(fog,lit,f),1);}'''
SF='''#version 330
in vec2 t;out vec4 o;uniform sampler2D tex;uniform float clipA;uniform vec4 col;void main(){if(clipA>0&&texture(tex,t).a<clipA)discard;o=vec4(1);}'''
QV='''#version 330
in vec2 p;out vec2 q;void main(){q=p*.5+.5;gl_Position=vec4(p,0,1);}'''
PF='''#version 330
in vec2 q;out vec4 o;uniform sampler2D a,dep,bl;uniform int k;uniform vec2 d;uniform vec4 g,g2;uniform vec3 filt,ss,hh;uniform float bal,asp,foc;
float lum(vec3 c){return dot(c,vec3(.2126,.7152,.0722));}
vec3 cv(vec3 x){const float A=.2,B=.29,C=.24,D=.272,E=.02,F=.3;return ((x*(A*x+C*B)+D*E)/(x*(A*x+B)+D*F))-E/F;}
vec3 nt(vec3 x){vec3 k=1./cv(vec3(5.3));return cv(max(x,0)*k)*k;}
vec3 soft(vec3 b,vec3 s){return mix(2*b*s+b*b*(1-2*s),sqrt(b)*(2*s-1)+2*b*(1-s),step(.5,s));}
float lz(float z){return 2*.5*600./(600.+.5-(z*2-1)*(600.-.5));}
void main(){
 if(k==0){vec3 c=texture(a,q).rgb;float b=max(c.r,max(c.g,c.b));o=vec4(c*max(b-g.x,0)/max(b,1e-4),1);return;}
 if(k==1){vec3 s=vec3(0);float w=0;for(int i=-12;i<=12;i++){float e=exp(-i*i/50.);s+=texture(a,q+d*i).rgb*e;w+=e;}o=vec4(s/w,1);return;}
 if(k==2){float z=lz(texture(dep,q).r);float coc=min(abs(1-foc/z)*d.y*.5,d.y*1.3);if(coc<.0006){o=texture(a,q);return;}vec3 s=vec3(0);float n=0;for(int i=0;i<40;i++){float r=sqrt((i+.5)/40.)*coc,th=i*2.39996;vec2 p=q+vec2(cos(th)*r/asp,sin(th)*r);float z2=lz(texture(dep,p).r);float w=(z2>=z-1.)?1.:clamp(min(abs(1-foc/z2)*d.y*.5,d.y*1.3)/coc,0,1);s+=texture(a,p).rgb*w;n+=w;}o=vec4(s/max(n,.001),1);return;}
 vec3 c=texture(a,q).rgb+texture(bl,q).rgb*g.y;
 c*=exp2(g2.x); vec2 v=abs(q-.5)*vec2(1,1)*g.z*3.;c*=pow(clamp(1-dot(v,v),0,1),.45*5.);
 c=(c-.4135884)*(1+g2.y/100.)+.4135884;c*=filt*vec3(1+g2.w*.006,1,1-g2.w*.008);c=max(c,0);
 float l=clamp(lum(clamp(c,0,1))+bal/100.,0,1);vec3 x=pow(clamp(c,0,1),vec3(1/2.2));vec3 over=max(c-1,0);x=soft(x,mix(vec3(.5),ss,1-l));x=soft(x,mix(vec3(.5),hh,l));c=pow(x,vec3(2.2))+over;
 float L2=lum(c);c=mix(vec3(L2),c,1+g2.z/100.);
 o=vec4(pow(clamp(nt(c)*1.28,0,1),vec3(.94)),1);}'''
SPF='''#version 330
in vec3 w;in vec3 N;in vec2 t;in vec4 c;in vec4 s;out vec4 o;uniform sampler2D tex;uniform vec4 col;uniform vec4 key,rim,foot;
void main(){vec4 k=texture(tex,t);if(k.a<.01)discard;o=k*col;if(key.a>0){HERO}}'''
def load_tex(ctx,t,d,cache={}):
    key=json.dumps(t)+d
    if 'file' in t:
        if t['file'] in cache: return cache[t['file']]
        im=Image.open(t['file']).convert('RGBA'); im=im.transpose(Image.FLIP_TOP_BOTTOM); x=ctx.texture(im.size,4,im.tobytes())
    elif 'bin' in t: x=ctx.texture((t['w'],t['h']),4,open(d+'/'+t['bin'],'rb').read())
    else: x=ctx.texture((1,1),4,b'\xff'*4)
    x.build_mipmaps(); x.filter=(moderngl.LINEAR_MIPMAP_LINEAR,moderngl.LINEAR); x.anisotropy=8; x.repeat_x=x.repeat_y=not t.get('clamp')
    if 'file' in t: cache[t['file']]=x
    return x
ctx=moderngl.create_standalone_context(backend='egl')
def At(s,y,d): return np.array([s*.8660254+d*.5,y,.7-s*.5+d*.8660254])
def render(d,out,cam=(19,30,30,19.5,(0,1.4,.8)),W=1600,H=720,heroes=True,dof=True,stage_glsl='vec4 stage(vec4 a,vec3 n){return a;}',hero_glsl='',herolight=False,time=3.):
    S=json.load(open(d+'/scene.json')); ss=2; w,h=W*ss,H*ss
    pit,yaw,fov,dist,look=cam; r,u,f=rot(pit,yaw); eye=np.array(look)-f*dist; VP=persp(fov,W/H,.5,600)@view(eye,r,u,f)
    L=np.array(S['sunDir']);L/=np.linalg.norm(L); rr=np.cross([0,1,0],L);rr/=np.linalg.norm(rr);uu=np.cross(L,rr); c=np.array([8,0,14.]); SP=ortho(46,-90,90)@view(c,rr,uu,L)
    pr=ctx.program(vertex_shader=VS,fragment_shader=FS.replace('//STAGE',stage_glsl)); sp=ctx.program(vertex_shader=VS,fragment_shader=SF); hp=ctx.program(vertex_shader=VS,fragment_shader=SPF.replace('HERO',hero_glsl)); pp=ctx.program(vertex_shader=QV,fragment_shader=PF)
    def U(p,**k):
        for a,b in k.items():
            if a in p:
                p[a].value=b if not isinstance(b,np.ndarray) else tuple(b.T.flatten()) if b.ndim==2 else tuple(b)
    tx=[load_tex(ctx,t,d) for t in S['tex']]; white=load_tex(ctx,{},d)
    P=[]
    for q in S['pieces']:
        b=open(f"{d}/m{q['id']}.bin",'rb').read(); nv,nt=struct.unpack('ii',b[:8])
        if nt==0: continue
        vb=ctx.buffer(b[8:8+nv*48]); ib=ctx.buffer(b[8+nv*48:]); q['m']=(vb,ib); P.append(q)
    sm=ctx.depth_texture((4096,4096)); sm.compare_func=''; sf=ctx.framebuffer(depth_attachment=sm); sf.use(); sf.clear(depth=1); ctx.enable(moderngl.DEPTH_TEST); ctx.disable(moderngl.CULL_FACE)
    vao=lambda p,q:ctx.vertex_array(p,[(q['m'][0],'3f 3f 2f 4f',*[x if x in p else None for x in()] )] if 0 else [(q['m'][0],fmt(p),*[x for x in('p','n','uv','col') if x in p])],q['m'][1])
    def fmt(p): return ' '.join(s if n in p else s2 for n,s,s2 in(('p','3f','12x'),('n','3f','12x'),('uv','2f','8x'),('col','4f','16x')))
    for q in P:
        if not q['cast'] or ('Sprite' in q['kind'] or q['kind']=='sprite'): continue
        U(sp,VP=SP,SP=SP,st=(1,1,0,0),clipA=q['f'].get('_Cutoff',0.),tex=0); (tx[q['tex']] if q['tex']>=0 else white).use(0); vao(sp,q).render()
    col=ctx.texture((w,h),4,dtype='f2'); dep=ctx.depth_texture((w,h)); dep.compare_func=''; fb=ctx.framebuffer([col],dep); fb.use(); fb.clear(*S['clear'][:3],1,depth=1)
    figs=[]
    if heroes:
        for n,(s0,dd,id_,face,mult) in enumerate(FIGS):
            j=json.load(open(RES+f'BattleSprites/{id_}_chibi/set.json')); figs.append((At(s0,0,dd),id_,j,face,mult))
    items=sorted(P,key=lambda q:(q['queue'],))
    def sprites():
        up=np.array([0,1,0.])
        for pos,id_,j,face,mult in sorted(figs,key=lambda g:-np.dot(g[0]-eye,f)):
            im=RES+f'BattleSprites/{id_}_chibi/idle.png'; t=load_tex(ctx,{'file':im,'clamp':1},d); hh=2.5*mult; 
            A=np.asarray(Image.open(im).convert('RGBA'))[:,:,3]; ys=np.where(A.max(1)>40)[0]; xs=np.where(A.max(0)>40)[0]; px=hh/(ys[-1]-ys[0]+1); H0,W0=A.shape; cx=(xs[0]+xs[-1])/2
            to=pos-eye; to[1]=0; to/=np.linalg.norm(to); rt=np.array([to[2],0,-to[0]])
            def quad(base,upv,col,prog,ex={},off=0,uvs=None):
                v=[]
                for X,Y,a,b in((0,0,0,0),(0,H0,0,1),(W0,H0,1,1),(W0,0,1,0)):
                    sx=(X-cx)*px*face; sy=(Y-(H0-1-ys[-1]))*px; p=base+rt*sx+upv*sy+np.array([0,off,0]); v+=[*p,0,1,0,a,b,1,1,1,1]
                vb=ctx.buffer(np.array(v,'f4').tobytes()); ib=ctx.buffer(np.array([0,1,2,0,2,3],'i4').tobytes()); U(prog,VP=VP,SP=SP,st=(1,1,0,0),tex=0,col=col,mode=0,**ex); t.use(0); vao(prog,{'m':(vb,ib)}).render()
            yield pos,quad,up,px,(W0,H0),rt
    soft=None
    def draw_queue(lo,hi):
        for q in items:
            if not(lo<=q['queue']<hi): continue
            spr=('Sprite' in q['kind'] or q['kind']=='sprite'); stg=q['kind'].startswith('Aetherweave/Stage'); F=q['f']; C=q['c']; t=tx[q['tex']] if q['tex']>=0 else white; t.use(0)
            b=q['t'].get('_BumpMap',-1); (tx[b] if b>=0 else white).use(1); b2=q['t'].get('_Tex2',-1); (tx[b2] if b2>=0 else white).use(2); sm.use(3)
            if spr: ctx.enable(moderngl.BLEND); ctx.blend_func=moderngl.SRC_ALPHA,moderngl.ONE_MINUS_SRC_ALPHA; fb.depth_mask=False
            else: ctx.disable(moderngl.BLEND); fb.depth_mask=True
            if stg and not F.get('_Cutoff'): ctx.enable(moderngl.CULL_FACE); ctx.front_face='cw'
            else: ctx.disable(moderngl.CULL_FACE)
            U(pr,ground=1 if 'Ground' in q['kind'] else 2 if 'Water' in q['kind'] else 0,VP=VP,SP=SP,st=(*q['scale'],*q['off']),tex=0,bump=1,tex2=2,sh=3,mode=0 if spr else 2 if stg else 1,col=tuple(q['color']),emit=tuple(C.get('_EmissionColor',(0,0,0,0))),hasBump=1. if b>=0 else 0.,bs=F.get('_BumpScale',1.),clipA=F.get('_Cutoff',0.),smo=F.get('_Smoothness',0.),shStr=S['shadow'],L=tuple(L),sun=tuple(np.array(S['sun'][:3])*S['power']),sky=tuple(S['sky'][:3]),eq=tuple(S['eq'][:3]),gr=tuple(S['gr'][:3]),fog=tuple(S['fog'][:3]),eye=tuple(eye),fr=(S['fs'],S['fe']),time=time,**{f'P{i}':tuple(C.get(f'_P{i}',(0,0,0,0))) for i in range(6)},**{f'F{i}':tuple(C.get(f'_F{i}',(0,0,0,0))) for i in range(6)},FT=tuple(C.get('_FT',(1,.5,.19,0))))
            vao(pr,q).render()
    draw_queue(0,3000 if heroes else 9999)
    ctx.disable(moderngl.CULL_FACE)
    if figs:
        ctx.enable(moderngl.BLEND); ctx.blend_func=moderngl.SRC_ALPHA,moderngl.ONE_MINUS_SRC_ALPHA; fb.depth_mask=False
        g=np.exp(-((np.mgrid[0:64,0:64]-31.5)**2).sum(0)/260.); a=np.zeros((64,64,4),'u1');a[...,:3]=255;a[...,3]=np.clip((g-.02)*255,0,255); blob=ctx.texture((64,64),4,a.tobytes())
        ground=np.array([L[0],0,L[2]])/max(-L[1],.2)
        for pos,quad,up,px,_,rt in sprites():
            if herolight: quad(pos+0,ground*.62,(.10,.08,.16,.58),SIL,off=.025)
        for pos,id_,j,face,mult in figs:
            e=[(-.95,-.475),(-.95,.475),(.95,.475),(.95,-.475)]; v=[]
            for (x,z),(a_,b_) in zip(e,((0,0),(0,1),(1,1),(1,0))): v+=[pos[0]+x*mult,.03,pos[2]+z*mult,0,1,0,a_,b_,1,1,1,1]
            blob.use(0); U(pr,VP=VP,SP=SP,st=(1,1,0,0),tex=0,mode=0,col=(.12,.06,.03,.5)); vao(pr,{'m':(ctx.buffer(np.array(v,'f4').tobytes()),ctx.buffer(np.array([0,1,2,0,2,3],'i4').tobytes()))}).render()
        for pos,quad,up,px,sz,rt in sprites():
            quad(pos,up,(1,.95,.86,1),hp,dict(key=HKEY if herolight else (0,0,0,0),rim=HRIM,foot=HFOOT))
        draw_queue(3000,9999)
    # post
    quadv=ctx.buffer(np.array([-1,-1,3,-1,-1,3],'f4').tobytes()); qa=ctx.vertex_array(pp,[(quadv,'2f','p')]); ctx.disable(moderngl.DEPTH_TEST|moderngl.BLEND); G=S['grade']
    def ps(src,size,**k): t=ctx.texture(size,4,dtype='f2');t.repeat_x=t.repeat_y=False;ctx.framebuffer([t]).use();src.use(0);U(pp,a=0,**k);qa.render();return t
    col.repeat_x=col.repeat_y=False;dep.repeat_x=dep.repeat_y=False
    im=col
    if dof: dep.use(1); im=ps(col,(w,h),k=2,dep=1,d=(0.,DOFK),asp=W/H,foc=dist)
    b=ps(im,(w//4,h//4),k=0,g=(G['th'],0,0,0)); bb=None
    for s in(1,3): b=ps(b,(w//4,h//4),k=1,d=(s*4/w,0.)); b=ps(b,(w//4,h//4),k=1,d=(0.,s*4/h))
    b.use(2); im=ps(im,(w,h),k=3,bl=2,g=(0,G['bloom'],G['vignette'],0),g2=(G['exposure'],G['contrast'],G['saturation'],G['temperature']),filt=tuple(G['filter'][:3]),ss=tuple(G['ss'][:3]),hh=tuple(G['sh'][:3]),bal=G['bal'])
    x=np.frombuffer(im.read(),'f2').reshape(h,w,4)[::-1,:,:3]; Image.fromarray((np.clip(x,0,1)*255).astype('u1')).resize((W,H),Image.LANCZOS).save(out)
SIL=ctx.program(vertex_shader=VS,fragment_shader='''#version 330
in vec2 t;out vec4 o;uniform sampler2D tex;uniform vec4 col;void main(){float a=textureLod(tex,t,2.).a*.6+textureLod(tex,t,3.).a*.4;o=vec4(col.rgb,col.a*a*mix(1.,.55,t.y));}''')
DOFK=.0125; HKEY=(1,.95,.86,1.);HRIM=(0,0,0,0.);HFOOT=(0,0,0,0)
FIGS=[(-2.6,.9,'hildergrant',1,1),(-4.3,-1.7,'finn',1,1),(-6.2,1.9,'brannoc',1,1),(-7.3,-.4,'noct',1,1),(3.2,.6,'raider_boar',1,1),(5.2,-1.6,'raider_warhound',1,1),(6.6,1.7,'raider_boar',1,1)]
REST=(19,30,30,19.5,(0,1.4,.8)); WIN=(14,12,30*.86,19.5*.55,tuple(At(-4.5,1.2,.2)))
if __name__=='__main__':
    d=sys.argv[1]; render(d,d+'.png'); render(d,d+'_win.png',cam=WIN)
