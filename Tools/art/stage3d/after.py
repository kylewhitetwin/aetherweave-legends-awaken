import draw,os,re,sys
core=open(os.environ['AW']+'/Assets/Aetherweave/Resources/Shaders/URP/StageCore.hlsl').read()
core=re.sub(r'#ifndef.*\n#define AW_STAGE_CORE|#endif','',core)
G='''
#define float2 vec2
#define float3 vec3
#define float4 vec4
#define frac fract
#define lerp mix
#define saturate(x) clamp(x,0.,1.)
uniform int ground;
'''+core+'''
vec3 shine(vec3 al,vec3 n,vec3 fn,float baked,float wet){float q=max(dot(n,-L),0.)*shadow(normalize(N))*AwCloud(w,time,P2);vec3 li=amb(n)*baked+sun*q*mix(1.,baked,ground==1?.85:.45);li+=AwFires(w,n,time,F0,F1,F2,F3,F4,F5,FT.rgb)*mix(1.,baked,.6);vec3 c=al*li;
 if(wet>.001){vec3 V=normalize(eye-w),H=normalize(V-L);float f=1.-saturate(dot(fn,V));float bt=AwNoise(vec2(w.x*1.9-w.z*1.1,(w.z*1.9+w.x*1.1)*.35))*.7+AwNoise(w.xz*2.7+time*.25)*.3;c=mix(c,fog*baked*mix(.42,1.12,bt),wet*(.16+.55*f*f*f));c+=sun*q*wet*pow(saturate(dot(fn,H)),180.)*.7;}return c;}
vec4 stage(vec4 a,vec3 n){vec3 fn=normalize(N);vec3 C;
 if(ground==2){float q=mix(.35,1.,shadow(fn))*AwCloud(w,time,P2);C=AwWater(w,time,normalize(eye-w),-L,sun*q,P0.rgb,P1.rgb,fog,P3.rgb,c)*mix(.72,1.,q);}
 else 
 if(ground==1){vec2 u2=vec2(t.y*.71+.37,-t.x*.71+.11);vec3 b=texture(tex,u2,clamp((length(eye-w)-27.)/34.,0.,1.)*2.4*P5.w).rgb*col.rgb,s2=texture(tex2,w.xz*.31).rgb;float sandy,wet;vec3 al=AwGround(a.rgb,b,s2,w,c.rgb,P1.rgb,P0,sandy,wet);n=normalize(mix(n,fn,max(sandy*.8,wet)));C=shine(al,n,fn,c.r,wet);}
 else{if(clipA>0.)fn=n=normalize(N);vec3 al=AwWeather(a.rgb*c.rgb,w,fn,P0,P1.rgb);C=shine(al,n,fn,c.a*AwFoot(w,fn),0.);}
 if(ground==0&&clipA>0.)C+=a.rgb*c.rgb*sun*(P4.w*c.a*AwCloud(w,time,P2)*(.35+.65*clamp(dot(fn,L),0.,1.)));C=AwAir(C,w,eye,time,P4,P5);
 float f=clamp((fr.y-length(eye-w))/(fr.y-fr.x),0.,1.);return vec4(mix(fog,C,f),1);}'''
HERO='''float h=clamp(t.y,0.,1.);vec3 q=k.rgb*key.rgb;float side=clamp((t.x-.5)*1.5+(.42-t.y)*1.1,0.,1.);q*=mix(vec3(1),foot.rgb,foot.a*side);float r=(1.-texture(tex,t+vec2(-.011,.010)).a)*smoothstep(.5,1.,k.a);q+=rim.rgb*rim.a*r*(0.35+dot(k.rgb,vec3(.33)));o=vec4(q,k.a);'''
draw.HKEY=(1,.965,.90,1);draw.HRIM=(1,.86,.58,.55);draw.HFOOT=(.66,.64,.76,.42)
s=open('draw.py').read()
if 'ground=1' not in s:
    s=s.replace("U(pr,VP=VP,SP=SP,st=(*q['scale']","U(pr,ground=1 if 'Ground' in q['kind'] else 0,VP=VP,SP=SP,st=(*q['scale']").replace("vec4 P0,P1,P2,P3,P4;\nfloat","vec4 P0,P1,P2,P3,P4;\nfloat"); open('draw.py','w').write(s); import importlib; importlib.reload(draw)
    draw.HKEY=(1,.965,.90,1);draw.HRIM=(1,.86,.58,.55);draw.HFOOT=(.66,.64,.76,.42)
if __name__=='__main__':
    d=sys.argv[1]
    kw=dict(stage_glsl=G,hero_glsl=HERO,herolight=True)
    draw.render(d,d+'.png',**kw)
    if len(sys.argv)<3: draw.render(d,d+'_win.png',cam=draw.WIN,**kw); draw.render(d,d+'_end.png',cam=(15,16,30,19.5*.92,(0,1.4,.8)),**kw)
