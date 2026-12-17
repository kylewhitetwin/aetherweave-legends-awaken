O='stroke="#22141a" stroke-width="4" stroke-linejoin="round" stroke-linecap="round"'
G='#ffc54a'; GD='#c8902a'
def wrap(b,s=200): return f'<svg viewBox="0 0 {s} {s}" xmlns="http://www.w3.org/2000/svg" width="256" height="256">{b}</svg>'
I={}
# menu icons (gold emblem style on a soft disc)
def disc(c): return f'<circle cx="100" cy="100" r="88" fill="{c}" opacity=".22"/>'
I['menu_campaign']=disc('#ffc54a')+f'<path d="M40 40 L150 52 L132 160 L30 150Z" fill="#f4e2b8" {O}/><path d="M56 70 Q90 60 100 92 T142 110" stroke="#c0392b" stroke-width="5" fill="none" stroke-dasharray="8 8"/><path d="M134 104 l14 14 m0 -14 l-14 14" stroke="#c0392b" stroke-width="6"/><path d="M60 128 L64 62" stroke="#5a3826" stroke-width="5"/><path d="M64 62 L92 72 L62 84Z" fill="#c0392b" {O}/>'
I['menu_summon']=disc('#b06bff')+f'<circle cx="100" cy="100" r="70" fill="none" stroke="{G}" stroke-width="6"/><circle cx="100" cy="100" r="52" fill="none" stroke="#c890ff" stroke-width="4" stroke-dasharray="6 6"/><path d="M100 36 L116 82 L164 82 L126 110 L140 156 L100 128 L60 156 L74 110 L36 82 L84 82Z" fill="{G}" {O}/><circle cx="100" cy="100" r="12" fill="#fff"/>'
I['menu_heroes']=disc('#38d39f')+f'<ellipse cx="100" cy="126" rx="40" ry="34" fill="{G}" {O}/>'+''.join(f'<ellipse cx="{x}" cy="{y}" rx="16" ry="20" fill="{G}" {O}/>' for x,y in [(52,82),(80,54),(120,54),(148,82)])
I['menu_team']=disc('#ff6a3d')+''.join(f'<g transform="translate({dx} {dy}) scale(.62)"><path d="M100 18 L168 40 Q168 130 100 184 Q32 130 32 40Z" fill="{c}" {O}/><path d="M100 50 L100 150 M62 76 L138 76" stroke="#fff" stroke-width="10" opacity=".7"/></g>' for dx,dy,c in [(8,40,'#3d9bff'),(70,40,'#38d39f'),(38,22,'#ffc54a')])
I['menu_events']=disc('#ffc54a')+f'<path d="M100 14 L100 36" stroke="#5a3826" stroke-width="6"/><path d="M66 36 L134 36 L128 52 L72 52Z" fill="#5a3826" {O}/><path d="M62 54 Q44 110 70 166 L130 166 Q156 110 138 54Z" fill="#ff8a4a" {O}/><path d="M100 76 L110 104 L138 106 L116 124 L124 152 L100 136 L76 152 L84 124 L62 106 L90 104Z" fill="#fff3a0" {O}/><path d="M72 166 L128 166 L122 182 L78 182Z" fill="#5a3826" {O}/>'
I['menu_shop']=disc('#ffc54a')+f'<path d="M58 70 Q48 170 100 178 Q152 170 142 70Z" fill="#b07a44" {O}/><path d="M62 70 Q100 40 138 70 Q100 86 62 70Z" fill="#8a5a30" {O}/><path d="M70 60 Q100 30 130 60" stroke="#e8c46c" stroke-width="6" fill="none"/><circle cx="100" cy="126" r="26" fill="{G}" {O}/><text x="100" y="138" text-anchor="middle" font-family="Georgia" font-weight="bold" font-size="34" fill="#8a5a1a">G</text>'
I['menu_daily']=disc('#3d9bff')+f'<rect x="38" y="82" width="124" height="94" rx="8" fill="#3d9bff" {O}/><rect x="30" y="62" width="140" height="30" rx="6" fill="#62b4ff" {O}/><rect x="90" y="62" width="20" height="114" fill="{G}" {O}/><path d="M100 62 Q70 20 56 46 Q60 62 100 62 Q140 62 144 46 Q130 20 100 62Z" fill="{G}" {O}/>'
I['menu_background']=f'<rect x="22" y="38" width="156" height="124" rx="10" fill="#e8c46c" {O}/><rect x="34" y="50" width="132" height="100" fill="#4a6aa8"/><circle cx="136" cy="76" r="14" fill="#ffe6a0"/><path d="M34 150 L74 98 L102 128 L124 104 L166 150Z" fill="#38a878" {O}/><path d="M34 150 L74 98 L102 128" fill="none" stroke="#22141a" stroke-width="3"/>'
I['menu_login']=f'<rect x="30" y="44" width="140" height="132" rx="12" fill="#fff8ea" {O}/><rect x="30" y="44" width="140" height="36" rx="12" fill="#ff6a3d" {O}/><path d="M64 30 L64 58 M136 30 L136 58" stroke="#22141a" stroke-width="8" stroke-linecap="round"/>'+''.join(f'<rect x="{46+(i%4)*28}" y="{92+(i//4)*26}" width="20" height="18" rx="3" fill="{"#ffc54a" if i==6 else "#e0d4c0"}"/>' for i in range(12))+f'<path d="M134 148 l10 10 l20 -24" stroke="#38a878" stroke-width="8" fill="none"/>'
# totems: carved, light greyscale so they can be tinted; and coloured versions
def totem(body,dark,face,crest):
    return (f'<circle cx="100" cy="100" r="80" fill="{crest}" opacity=".18"/><path d="M70 176 L130 176 L124 190 L76 190Z" fill="{dark}" {O}/>'
            f'<rect x="66" y="112" width="68" height="64" rx="6" fill="{body}" {O}/><circle cx="86" cy="138" r="7" fill="{face}"/><circle cx="114" cy="138" r="7" fill="{face}"/><path d="M84 160 L116 160" stroke="{face}" stroke-width="5"/>'
            f'<rect x="60" y="50" width="80" height="64" rx="8" fill="{body}" {O}/><path d="M74 72 l14 6 M126 72 l-14 6" stroke="{face}" stroke-width="5"/><path d="M86 96 L100 88 L114 96 L100 104Z" fill="{face}"/>'
            f'<path d="M60 56 L22 38 L46 76Z M140 56 L178 38 L154 76Z" fill="{crest}" {O}/><path d="M76 50 L100 14 L124 50Z" fill="{crest}" {O}/>')
I['totem_hero']=totem('#f2eee8','#b8b0a8','#6a5a5a','#ffffff')
I['totem_3']=totem('#d49a6a','#8a5a3a','#4a2a1a','#e8b088')
I['totem_4']=totem('#d8e0ec','#8a94a8','#3a4458','#b8c8ff')
I['totem_5']=totem('#ffd76a','#c8902a','#6a3a0a','#fff3a0')
I['fang']=f'<circle cx="100" cy="100" r="76" fill="#ff6a3d" opacity=".2"/><path d="M70 30 Q130 26 136 60 Q128 120 96 176 Q80 120 70 30Z" fill="#ff5a4a" {O}/><path d="M84 42 Q114 42 118 62 Q112 104 98 140" stroke="#ffd0c0" stroke-width="5" fill="none"/><path d="M70 30 Q100 50 136 60" stroke="#22141a" stroke-width="3" fill="none"/><path d="M60 70 L46 60 M146 96 L160 88 M54 120 L40 126" stroke="#ffc54a" stroke-width="5" stroke-linecap="round"/>'
I['moonglint']=f'<circle cx="100" cy="100" r="78" fill="#8aa8ff" opacity=".2"/><path d="M120 26 A74 74 0 1 0 170 132 A58 58 0 1 1 120 26Z" fill="#d8e4ff" {O}/><path d="M128 46 L136 66 L156 70 L136 76 L128 96 L120 76 L100 70 L120 66Z" fill="#fff"/><circle cx="74" cy="150" r="5" fill="#fff"/><circle cx="150" cy="40" r="4" fill="#fff"/>'
# relics: light, tintable
L='#f4f0ea'; LD='#bab2a8'; LK='#7a7068'
I['relic_0']=f'<path d="M100 20 L100 50" stroke="{LD}" stroke-width="5"/><circle cx="100" cy="104" r="52" fill="{L}" {O}/><circle cx="100" cy="104" r="34" fill="{LD}" {O}/><path d="M100 78 L108 98 L128 104 L108 110 L100 130 L92 110 L72 104 L92 98Z" fill="#fff"/>'
I['relic_1']=f'<path d="M64 186 L136 186 L128 150 L72 150Z" fill="{LD}" {O}/><ellipse cx="100" cy="98" rx="40" ry="56" fill="{L}" {O}/><circle cx="84" cy="88" r="7" fill="{LK}"/><circle cx="116" cy="88" r="7" fill="{LK}"/><path d="M84 120 Q100 130 116 120" stroke="{LK}" stroke-width="5" fill="none"/><path d="M60 60 L40 34 M140 60 L160 34" stroke="{LD}" stroke-width="8" stroke-linecap="round"/>'
I['relic_2']=f'<path d="M60 20 Q100 70 140 20" stroke="{LD}" stroke-width="5" fill="none"/><path d="M100 60 Q150 60 150 112 Q150 170 100 184 Q50 170 50 112 Q50 60 100 60Z" fill="{L}" {O}/><path d="M100 84 Q128 84 128 114 Q128 148 100 158 Q72 148 72 114 Q72 84 100 84Z" fill="{LD}" {O}/><circle cx="100" cy="120" r="12" fill="#fff"/>'
I['relic_3']=f'<path d="M100 18 L100 44" stroke="{LD}" stroke-width="5"/><path d="M100 44 L150 96 L100 182 L50 96Z" fill="{L}" {O}/><path d="M100 64 L132 98 L100 156 L68 98Z" fill="{LD}" {O}/><path d="M100 64 L100 156 M68 98 L132 98" stroke="#fff" stroke-width="3"/>'
I['relic_4']=f'<path d="M100 22 Q170 60 130 120 Q110 150 100 186 Q90 150 70 120 Q30 60 100 22Z" fill="{L}" {O}/><path d="M100 40 L100 176" stroke="{LK}" stroke-width="4"/>'+''.join(f'<path d="M100 {60+i*22} Q{124+i*2} {52+i*22} {136-i*4} {64+i*22} M100 {60+i*22} Q{76-i*2} {52+i*22} {64+i*4} {64+i*22}" stroke="{LD}" stroke-width="3" fill="none"/>' for i in range(5))
I['relic_5']=f'<rect x="54" y="30" width="92" height="140" rx="10" fill="{L}" {O}/><rect x="66" y="44" width="68" height="112" rx="6" fill="none" stroke="{LD}" stroke-width="4"/><path d="M100 62 L116 92 L100 140 L84 92Z" fill="{LD}" {O}/><circle cx="100" cy="92" r="8" fill="#fff"/><path d="M54 70 L36 70 M54 130 L36 130 M146 70 L164 70 M146 130 L164 130" stroke="{LD}" stroke-width="6" stroke-linecap="round"/>'
for k,v in I.items(): open(f'svg_{k}.svg','w').write(wrap(v))
# dungeon background 1920x1080: root cavern with glowing roots
import random; random.seed(4)
b=['<svg viewBox="0 0 1920 1080" xmlns="http://www.w3.org/2000/svg" width="1920" height="1080"><defs><radialGradient id="g" cx="50%" cy="60%" r="70%"><stop offset="0" stop-color="#1f4a38"/><stop offset=".6" stop-color="#0d2018"/><stop offset="1" stop-color="#050a08"/></radialGradient><radialGradient id="l" cx="50%" cy="50%" r="50%"><stop offset="0" stop-color="#7affc0" stop-opacity=".8"/><stop offset="1" stop-color="#7affc0" stop-opacity="0"/></radialGradient></defs><rect width="1920" height="1080" fill="url(#g)"/>']
b.append('<ellipse cx="960" cy="640" rx="420" ry="300" fill="url(#l)" opacity=".5"/>')
# stairs descending
for i in range(9):
    w=760-i*70; y=1080-i*48
    b.append(f'<path d="M{960-w/2} {y} L{960+w/2} {y} L{960+w/2-30} {y-40} L{960-w/2+30} {y-40}Z" fill="#{30+i*3:02x}{44+i*2:02x}{38+i*2:02x}" stroke="#08120e" stroke-width="3"/>')
# roots
for side in (-1,1):
    for k in range(7):
        x0=960+side*(300+k*90); pts=[]
        x,y=x0,-20
        d=f'M{x} {y}'
        for s in range(6):
            x+=side*random.randint(-40,90); y+=random.randint(120,200)
            d+=f' Q{x-side*60} {y-80} {x} {y}'
        wdt=random.randint(26,60)
        b.append(f'<path d="{d}" stroke="#2a1c14" stroke-width="{wdt}" fill="none" stroke-linecap="round"/>')
        b.append(f'<path d="{d}" stroke="#4a3424" stroke-width="{wdt//3}" fill="none" stroke-linecap="round" opacity=".7"/>')
        b.append(f'<path d="{d}" stroke="#7affc0" stroke-width="3" fill="none" stroke-dasharray="20 60" opacity=".6"/>')
for i in range(60):
    x=random.randint(0,1920);y=random.randint(0,1080);r=random.randint(2,6)
    b.append(f'<circle cx="{x}" cy="{y}" r="{r}" fill="#9affd0" opacity="{random.uniform(.2,.8):.2f}"/>')
b.append('<rect width="1920" height="1080" fill="#000" opacity=".15"/></svg>')
open('svg_bg_depths.svg','w').write(''.join(b))
