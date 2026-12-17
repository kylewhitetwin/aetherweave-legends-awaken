import math, json
EL={'fire':('#ff6a3d','#ffc070'),'verdant':('#38d39f','#b8ffd8'),'tide':('#3d9bff','#a8e0ff'),'solar':('#ffc93d','#fff2b0'),'arcane':('#b06bff','#e6c8ff')}
DK='#22141a'
def back(el,id):
    c,g=EL[el]
    rays=''.join(f'<line x1="100" y1="90" x2="{100+170*math.cos(a*math.pi/180):.1f}" y2="{90-170*math.sin(a*math.pi/180):.1f}"/>' for a in range(0,360,30))
    return f'''<defs><radialGradient id="bg{id}" cx=".5" cy=".45" r=".75"><stop offset="0" stop-color="{g}"/><stop offset=".5" stop-color="{c}" stop-opacity=".75"/><stop offset="1" stop-color="#140a22"/></radialGradient>
<radialGradient id="glow{id}" cx=".5" cy=".5" r=".5"><stop offset="0" stop-color="#fff" stop-opacity=".9"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient>
<linearGradient id="sh{id}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity=".22"/><stop offset="1" stop-color="#000" stop-opacity=".3"/></linearGradient></defs>
<rect width="200" height="200" fill="url(#bg{id})"/><g stroke="#fff" stroke-opacity=".13" stroke-width="2">{rays}</g>
<ellipse cx="100" cy="188" rx="80" ry="12" fill="#000" opacity=".35"/>'''
def mirror(p,fill,extra=''):
    return f'<path d="{p}" fill="{fill}" {extra}/><path d="{p}" fill="{fill}" {extra} transform="translate(200 0) scale(-1 1)"/>'
def eye(x,y,r,iris,pupil=DK,slit=False):
    s=f'<circle cx="{x}" cy="{y}" r="{r}" fill="#fff"/><circle cx="{x}" cy="{y}" r="{r*0.7}" fill="{iris}"/>'
    s+= f'<ellipse cx="{x}" cy="{y}" rx="{r*0.18}" ry="{r*0.6}" fill="{pupil}"/>' if slit else f'<circle cx="{x}" cy="{y}" r="{r*0.38}" fill="{pupil}"/>'
    return s+f'<circle cx="{x-r*0.3}" cy="{y-r*0.35}" r="{r*0.22}" fill="#fff"/>'
def glow_eye(x,y,rx,ry,col):
    return f'<ellipse cx="{x}" cy="{y}" rx="{rx*2.2}" ry="{ry*2.2}" fill="{col}" opacity=".35"/><ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}" fill="{col}"/><ellipse cx="{x}" cy="{y}" rx="{rx*0.45}" ry="{ry*0.45}" fill="#fff"/>'

M={}
# 1 Mossling slime
s=back('verdant',1)
s+='<path d="M28 182 Q20 120 60 92 Q78 52 104 50 Q138 50 150 88 Q184 112 176 182 Z" fill="#4fbf6a"/>'
s+='<path d="M28 182 Q20 120 60 92 Q78 52 104 50 Q138 50 150 88 Q184 112 176 182 Z" fill="url(#sh1)"/>'
s+='<path d="M60 92 Q70 74 86 76 Q94 60 110 66 Q126 58 136 76 Q150 76 150 90 Q130 82 118 88 Q104 78 90 88 Q74 82 60 92Z" fill="#2f7d3c"/>'
for x,y in [(72,80),(96,68),(120,70),(140,84)]: s+=f'<circle cx="{x}" cy="{y}" r="5" fill="#8fe07a"/>'
s+='<rect x="112" y="40" width="8" height="20" rx="3" fill="#f0e2c0"/><path d="M98 44 Q116 22 134 44Z" fill="#e2483d"/><circle cx="110" cy="36" r="3" fill="#fff"/><circle cx="122" cy="38" r="2.5" fill="#fff"/>'
s+=eye(80,124,16,'#ffd24a')+eye(126,124,16,'#ffd24a')
s+='<path d="M90 152 Q103 162 116 152" stroke="#1d4a26" stroke-width="4" fill="none" stroke-linecap="round"/>'
s+='<ellipse cx="62" cy="146" rx="9" ry="5" fill="#ff8aa0" opacity=".6"/><ellipse cx="144" cy="146" rx="9" ry="5" fill="#ff8aa0" opacity=".6"/>'
s+='<path d="M44 120 Q40 104 52 100" stroke="#fff" stroke-opacity=".55" stroke-width="5" fill="none" stroke-linecap="round"/>'
s+='<circle cx="40" cy="176" r="7" fill="#4fbf6a"/><circle cx="168" cy="172" r="5" fill="#4fbf6a"/>'
M['mossling']=s
# 2 Cinder bat
s=back('fire',2)
wing='M100 110 Q70 60 14 52 Q26 70 22 86 Q34 84 40 96 Q30 108 36 124 Q50 116 60 126 Q62 140 74 146 Q84 128 100 130Z'
s+=mirror(wing,'#3a2026')
s+=mirror('M96 112 Q70 70 26 60 Q34 74 32 86 Q42 88 48 98 Q42 108 46 118 Q56 114 64 122 Q66 132 74 138 Q84 124 96 124Z','#ff6a3d','opacity=".85"')
s+=mirror('M100 110 Q70 60 14 52 M60 88 L100 112 M44 110 L100 116 M68 136 L100 120','none','stroke="#1a0c10" stroke-width="2.5"')
s+='<ellipse cx="100" cy="132" rx="30" ry="38" fill="#2b171c"/><ellipse cx="100" cy="140" rx="18" ry="22" fill="#4a2a2e"/>'
s+=mirror('M78 104 L70 62 L92 92Z','#2b171c')+mirror('M76 96 L72 72 L86 90Z','#ff8a5a')
s+='<ellipse cx="100" cy="108" rx="30" ry="26" fill="#2b171c"/>'
s+=glow_eye(87,104,7,5,'#ffcf4a')+glow_eye(113,104,7,5,'#ffcf4a')
s+='<path d="M92 120 Q100 126 108 120" stroke="#ffb070" stroke-width="2" fill="none"/>'+mirror('M92 120 L95 130 L98 121Z','#fff')
s+='<ellipse cx="100" cy="114" rx="5" ry="3" fill="#5a2a2e"/>'
for x,y,r in [(30,150,3),(170,140,4),(150,170,2.5),(50,175,3),(160,40,2.5),(40,36,2)]: s+=f'<circle cx="{x}" cy="{y}" r="{r*2.2}" fill="#ffb050" opacity=".3"/><circle cx="{x}" cy="{y}" r="{r}" fill="#ffd080"/>'
s+=mirror('M86 166 L82 182 M90 168 L90 184','none','stroke="#2b171c" stroke-width="4" stroke-linecap="round"')
M['cinderbat']=s
# 3 Reefjaw crab
s=back('tide',3)
s+=mirror('M70 150 Q44 156 30 178 M74 160 Q56 170 50 188 M66 140 Q40 140 22 158','none','stroke="#c4473a" stroke-width="8" stroke-linecap="round"')
s+='<ellipse cx="100" cy="142" rx="62" ry="40" fill="#e0573f"/><ellipse cx="100" cy="142" rx="62" ry="40" fill="url(#sh3)"/>'
s+='<path d="M48 136 Q100 104 152 136" stroke="#a3342a" stroke-width="3" fill="none"/>'
for x,h in [(70,20),(86,28),(100,32),(114,26),(130,18)]: s+=f'<path d="M{x-6} 112 Q{x} {112-h} {x+6} 112Z" fill="#f2a0c0"/><circle cx="{x}" cy="{112-h+4}" r="3" fill="#ffd2e2"/>'
s+=mirror('M72 120 Q60 88 58 70','none','stroke="#c4473a" stroke-width="7" stroke-linecap="round"')
s+=eye(58,66,11,'#3d9bff')+eye(142,66,11,'#3d9bff')
s+=mirror('M56 132 Q24 120 24 92','none','stroke="#c4473a" stroke-width="12" stroke-linecap="round"')
s+=mirror('M10 74 Q10 40 40 40 Q58 42 54 62 Q44 56 36 64 Q46 72 40 86 Q22 94 10 74Z','#e0573f')
s+=mirror('M14 70 Q16 50 36 48','none','stroke="#fff" stroke-opacity=".45" stroke-width="4" stroke-linecap="round"')
s+='<path d="M84 158 Q100 168 116 158" stroke="#7a1f1c" stroke-width="4" fill="none" stroke-linecap="round"/>'+mirror('M90 160 L92 166 L96 161Z','#fff')
for x,y,r in [(160,40,5),(170,60,3),(150,28,3),(30,120,4)]: s+=f'<circle cx="{x}" cy="{y}" r="{r}" fill="none" stroke="#d8f0ff" stroke-width="1.6" opacity=".8"/>'
M['reefjaw']=s
# 4 Thornback boar
s=back('verdant',4)
for i in range(9):
    a=math.radians(200+i*17.5); x=100+70*math.cos(a); y=110+70*math.sin(a)
    x2=100+104*math.cos(a); y2=110+104*math.sin(a)
    s+=f'<path d="M{100+66*math.cos(a-0.16):.1f} {110+66*math.sin(a-0.16):.1f} L{x2:.1f} {y2:.1f} L{100+66*math.cos(a+0.16):.1f} {110+66*math.sin(a+0.16):.1f}Z" fill="#2f7d3c"/>'
s+='<path d="M24 196 Q28 130 70 112 L130 112 Q172 130 176 196Z" fill="#6b4630"/>'
s+=mirror('M58 70 L44 40 L76 58Z','#6b4630')+mirror('M60 66 L52 48 L72 60Z','#d08080')
s+='<path d="M52 92 Q52 54 100 52 Q148 54 148 92 Q150 128 132 150 Q118 170 100 170 Q82 170 68 150 Q50 128 52 92Z" fill="#7d5338"/>'
s+='<path d="M52 92 Q52 54 100 52 Q148 54 148 92 Q150 128 132 150 Q118 170 100 170 Q82 170 68 150 Q50 128 52 92Z" fill="url(#sh4)"/>'
s+='<path d="M84 56 L92 74 L100 54 L108 74 L116 56" fill="#3d7d3c"/>'
s+=mirror('M64 88 L88 98','none','stroke="#2a160c" stroke-width="6" stroke-linecap="round"')
s+=glow_eye(78,104,6,5,'#ff4a3a')+glow_eye(122,104,6,5,'#ff4a3a')
s+='<ellipse cx="100" cy="140" rx="28" ry="20" fill="#c08068"/><ellipse cx="90" cy="140" rx="5" ry="7" fill="#3a1e16"/><ellipse cx="110" cy="140" rx="5" ry="7" fill="#3a1e16"/>'
s+=mirror('M76 150 Q60 140 58 118 Q70 132 82 140Z','#f4ecd0')
s+='<path d="M86 164 Q100 158 114 164" stroke="#3a1e16" stroke-width="3" fill="none"/>'
M['thornboar']=s
# 5 Gloomwing moth
s=back('arcane',5)
s+=mirror('M100 96 Q60 30 14 40 Q4 80 40 104 Q70 112 100 104Z','#4a2a7a')
s+=mirror('M100 112 Q66 116 34 140 Q30 176 64 170 Q90 156 100 120Z','#5e3494')
s+=mirror('M100 96 Q60 30 14 40 Q4 80 40 104 Q70 112 100 104Z','url(#sh5)')
s+=mirror('M58 68 m-16 0 a16 14 0 1 0 32 0 a16 14 0 1 0 -32 0','#e6c8ff')+mirror('M58 68 m-10 0 a10 9 0 1 0 20 0 a10 9 0 1 0 -20 0','#b06bff')+mirror('M58 68 m-4 0 a4 4 0 1 0 8 0 a4 4 0 1 0 -8 0','#22141a')
s+=mirror('M62 146 m-9 0 a9 9 0 1 0 18 0 a9 9 0 1 0 -18 0','#ffd2ff', 'opacity=".8"')
s+=mirror('M24 50 Q50 54 80 84 M30 90 Q60 92 90 100','none','stroke="#e6c8ff" stroke-opacity=".5" stroke-width="2"')
s+='<ellipse cx="100" cy="128" rx="16" ry="40" fill="#2e1a48"/>'
for y in [108,122,136,150]: s+=f'<path d="M86 {y} Q100 {y+6} 114 {y}" stroke="#6e4aa0" stroke-width="3" fill="none"/>'
s+='<circle cx="100" cy="88" r="20" fill="#3a2258"/>'
s+='<path d="M80 80 Q72 92 84 96 Q100 74 116 96 Q128 92 120 80 Q100 64 80 80Z" fill="#f0e6ff" opacity=".85"/>'
s+=mirror('M92 72 Q78 44 64 36','none','stroke="#3a2258" stroke-width="3" stroke-linecap="round"')
s+=mirror('M64 36 Q60 26 70 24 Q68 34 64 36Z','#3a2258')
s+=glow_eye(90,90,6,7,'#7fe0ff')+glow_eye(110,90,6,7,'#7fe0ff')
for x,y in [(150,180),(40,182),(176,96),(24,120),(120,30)]: s+=f'<circle cx="{x}" cy="{y}" r="2.5" fill="#f0d8ff"/><circle cx="{x}" cy="{y}" r="6" fill="#f0d8ff" opacity=".25"/>'
M['gloommoth']=s
# 6 Sunforged golem
s=back('solar',6)
s+='<path d="M14 200 L22 128 Q30 110 52 108 L148 108 Q170 110 178 128 L186 200Z" fill="#7a6a58"/>'
s+=mirror('M22 128 Q8 140 10 176 L36 180 L44 128Z','#8a7a64')
s+='<path d="M52 108 L148 108 L140 196 L60 196Z" fill="#8f7e66"/><path d="M52 108 L148 108 L140 196 L60 196Z" fill="url(#sh6)"/>'
s+='<path d="M64 120 L80 136 M136 120 L120 136 M70 180 L84 166 M130 180 L116 166" stroke="#5a4c3c" stroke-width="3"/>'
s+='<circle cx="100" cy="150" r="34" fill="#ffd24a" opacity=".35"/><circle cx="100" cy="150" r="22" fill="#ffc93d"/><circle cx="100" cy="150" r="12" fill="#fff6c8"/>'
for i in range(8):
    a=i*math.pi/4; s+=f'<line x1="{100+26*math.cos(a):.1f}" y1="{150+26*math.sin(a):.1f}" x2="{100+38*math.cos(a):.1f}" y2="{150+38*math.sin(a):.1f}" stroke="#ffe27a" stroke-width="4" stroke-linecap="round"/>'
s+='<path d="M62 50 L138 50 L146 100 L54 100Z" fill="#9a8870"/><path d="M62 50 L138 50 L146 100 L54 100Z" fill="url(#sh6)"/>'
s+='<path d="M58 40 L142 40 L138 56 L62 56Z" fill="#d8a83a"/>'
for x in [70,86,100,114,130]: s+=f'<path d="M{x-6} 40 L{x} 24 L{x+6} 40Z" fill="#e8bc4a"/>'
s+='<rect x="66" y="70" width="68" height="14" rx="4" fill="#2a1e14"/><rect x="70" y="73" width="60" height="8" rx="3" fill="#ffd24a"/><rect x="70" y="73" width="60" height="8" rx="3" fill="#fff" opacity=".5"/>'
s+='<path d="M80 92 L120 92" stroke="#5a4c3c" stroke-width="3"/>'
s+='<path d="M14 134 L4 120 L24 116Z" fill="#6a5a48"/><path d="M186 134 L196 120 L176 116Z" fill="#6a5a48"/>'
M['sungolem']=s
# 7 Ashmaw direwolf
s=back('fire',7)
for i in range(13):
    a=math.radians(160+i*18.5); r1=58; r2=96 if i%2 else 82
    s+=f'<path d="M{100+r1*math.cos(a-0.2):.1f} {104+r1*math.sin(a-0.2):.1f} L{100+r2*math.cos(a):.1f} {104+r2*math.sin(a):.1f} L{100+r1*math.cos(a+0.2):.1f} {104+r1*math.sin(a+0.2):.1f}Z" fill="{"#ff6a3d" if i%2 else "#c23a22"}"/>'
s+='<path d="M20 200 Q26 136 70 120 L130 120 Q174 136 180 200Z" fill="#2a1e22"/>'
s+=mirror('M56 82 L44 24 L84 62Z','#2a1e22')+mirror('M58 74 L50 38 L76 62Z','#ff8a5a')
s+='<path d="M50 96 Q50 52 100 50 Q150 52 150 96 Q150 118 134 130 L120 168 Q100 180 80 168 L66 130 Q50 118 50 96Z" fill="#3a2a30"/>'
s+='<path d="M50 96 Q50 52 100 50 Q150 52 150 96 Q150 118 134 130 L120 168 Q100 180 80 168 L66 130 Q50 118 50 96Z" fill="url(#sh7)"/>'
s+='<path d="M76 120 L100 108 L124 120 L118 160 Q100 170 82 160Z" fill="#8a7a80"/>'
s+=mirror('M62 88 L90 100','none','stroke="#120a0c" stroke-width="6" stroke-linecap="round"')
s+=glow_eye(78,96,8,5,'#ffd24a')+glow_eye(122,96,8,5,'#ffd24a')
s+='<ellipse cx="100" cy="120" rx="10" ry="7" fill="#120a0c"/>'
s+='<path d="M80 142 Q100 160 120 142 L116 160 Q100 170 84 160Z" fill="#7a1a20"/>'
s+=mirror('M82 142 L86 160 L90 144Z','#fff')+mirror('M92 146 L94 154 L97 147Z','#fff')
s+=mirror('M30 60 Q36 40 30 24 M170 30 Q160 20 166 8','none','stroke="#ffb070" stroke-width="2" opacity=".6"')
for x,y in [(26,40),(174,52),(160,24),(36,150),(170,160)]: s+=f'<circle cx="{x}" cy="{y}" r="7" fill="#ffb050" opacity=".3"/><circle cx="{x}" cy="{y}" r="3" fill="#ffd080"/>'
M['direwolf']=s
# 8 Abyssal stormdrake
s=back('tide',8)
s+='<path d="M60 0 L48 40 L62 38 L44 80" stroke="#e8f6ff" stroke-width="3" fill="none" opacity=".8"/><path d="M164 6 L156 36 L168 34 L150 70" stroke="#e8f6ff" stroke-width="3" fill="none" opacity=".8"/>'
s+=mirror('M30 120 Q0 80 6 30 Q20 60 46 70 Q40 40 50 14 Q62 52 76 80Z','#1d3a6e')
s+=mirror('M30 120 Q0 80 6 30 Q20 60 46 70','none','stroke="#3d9bff" stroke-width="2"')
s+='<path d="M28 200 Q30 140 66 120 L134 120 Q170 140 172 200Z" fill="#1d3a6e"/>'
for i,y in enumerate([150,166,182]): s+=f'<path d="M80 {y} Q100 {y+8} 120 {y}" stroke="#3d9bff" stroke-width="3" fill="none" opacity=".7"/>'
s+=mirror('M70 70 Q52 36 64 8 Q70 40 86 58Z','#d8e2f0')+mirror('M76 66 Q64 44 70 26','none','stroke="#9aa8c0" stroke-width="2"')
s+='<path d="M58 84 Q60 50 100 46 Q140 50 142 84 Q144 104 130 116 L124 150 Q100 166 76 150 L70 116 Q56 104 58 84Z" fill="#26487e"/>'
s+='<path d="M58 84 Q60 50 100 46 Q140 50 142 84 Q144 104 130 116 L124 150 Q100 166 76 150 L70 116 Q56 104 58 84Z" fill="url(#sh8)"/>'
for x,y in [(84,62),(100,56),(116,62),(92,72),(108,72)]: s+=f'<path d="M{x-5} {y} L{x} {y-6} L{x+5} {y} L{x} {y+5}Z" fill="#3d6aa8"/>'
s+=mirror('M64 82 L92 92','none','stroke="#0c1a30" stroke-width="5" stroke-linecap="round"')
s+=glow_eye(80,92,8,5,'#7fffd8')+glow_eye(120,92,8,5,'#7fffd8')
s+='<path d="M74 120 Q100 112 126 120 L122 150 Q100 162 78 150Z" fill="#0c1a30"/>'
s+='<path d="M80 124 Q100 140 120 124" stroke="#a8e0ff" stroke-width="2" fill="none" opacity=".8"/>'
s+=mirror('M78 122 L84 138 L88 123Z','#fff')+mirror('M88 124 L91 134 L94 124Z','#fff')
s+='<circle cx="100" cy="136" r="10" fill="#7fd8ff" opacity=".45"/><circle cx="100" cy="136" r="5" fill="#e8f8ff"/>'
s+=mirror('M86 104 L90 110','none','stroke="#0c1a30" stroke-width="3" stroke-linecap="round"')
M['stormdrake']=s
for k,v in M.items():
    open(f'svg_{k}.svg','w').write(f'<svg viewBox="0 0 200 200" xmlns="http://www.w3.org/2000/svg" width="512" height="512">{v}</svg>')
print(list(M))
