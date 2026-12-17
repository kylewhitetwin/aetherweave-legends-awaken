import math,random
random.seed(7)
W,H=1920,1080
s=f'<svg viewBox="0 0 {W} {H}" xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}"><defs>'
s+='<linearGradient id="sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2a1a5a"/><stop offset=".45" stop-color="#d8607a"/><stop offset=".75" stop-color="#ffb860"/><stop offset="1" stop-color="#ffe0a0"/></linearGradient>'
s+='<radialGradient id="sun" cx=".5" cy=".5" r=".5"><stop offset="0" stop-color="#fff6d0"/><stop offset=".35" stop-color="#ffd870" stop-opacity=".9"/><stop offset="1" stop-color="#ff9a50" stop-opacity="0"/></radialGradient>'
s+='<linearGradient id="jung" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1f5a44"/><stop offset="1" stop-color="#0a2418"/></linearGradient>'
s+='<radialGradient id="vig" cx=".5" cy=".5" r=".75"><stop offset=".55" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#0a0410" stop-opacity=".65"/></radialGradient></defs>'
s+=f'<rect width="{W}" height="{H}" fill="url(#sky)"/>'
s+='<circle cx="960" cy="560" r="520" fill="url(#sun)"/><circle cx="960" cy="560" r="120" fill="#fff4c8"/>'
for i in range(16):
    a=math.pi+i*math.pi/15; s+=f'<line x1="960" y1="560" x2="{960+1400*math.cos(a):.0f}" y2="{560+1400*math.sin(a):.0f}" stroke="#fff2c0" stroke-opacity=".12" stroke-width="30"/>'
# temple pyramid
steps=7
for i in range(steps):
    w=900-i*110; y=900-i*70
    s+=f'<rect x="{960-w/2}" y="{y-70}" width="{w}" height="72" fill="{["#5a6a58","#647462"][i%2]}"/>'
    for x in range(int(960-w/2)+20,int(960+w/2)-20,60): s+=f'<path d="M{x} {y-40} h24 v-14 h-12 v7" fill="none" stroke="#3a4a3a" stroke-width="4"/>'
s+='<rect x="880" y="320" width="160" height="110" fill="#4a5a48"/><rect x="920" y="350" width="80" height="80" fill="#1a1008"/><path d="M870 320 L960 270 L1050 320Z" fill="#c8a050"/>'
s+='<rect x="930" y="440" width="60" height="460" fill="#8a7a5a" opacity=".5"/>'
# jungle silhouettes
def tree(x,y,sc,col):
    o=f'<rect x="{x-8*sc}" y="{y-200*sc}" width="{16*sc}" height="{200*sc}" fill="{col}"/>'
    for k in range(7):
        a=-math.pi/2+(k-3)*0.5; o+=f'<path d="M{x} {y-200*sc} Q{x+150*sc*math.cos(a)} {y-200*sc+150*sc*math.sin(a)-40*sc} {x+260*sc*math.cos(a)} {y-200*sc+260*sc*math.sin(a)+60*sc}" stroke="{col}" stroke-width="{26*sc}" fill="none" stroke-linecap="round"/>'
    return o
for x,sc in [(120,2.2),(360,1.6),(1560,1.7),(1820,2.3),(600,1.1),(1320,1.2)]: s+=tree(x,1000,sc,'#0e3324')
s+='<path d="M0 1080 L0 840 Q200 780 400 860 Q600 800 760 900 L1160 900 Q1320 800 1520 860 Q1720 780 1920 840 L1920 1080Z" fill="url(#jung)"/>'
# festival bunting
for row,(y0,sag) in enumerate([(140,90),(230,70)]):
    pts=[]
    for i in range(33):
        x=i*60; y=y0+sag*math.sin(math.pi*i/32)
        pts.append((x,y))
    s+='<path d="M'+' L'.join(f'{x} {y:.0f}' for x,y in pts)+'" stroke="#3a2010" stroke-width="3" fill="none"/>'
    cols=['#ff6a3d','#38d39f','#ffc93d','#3d9bff','#b06bff']
    for i,(x,y) in enumerate(pts[:-1]):
        s+=f'<path d="M{x+4} {y:.0f} L{x+56} {y+2:.0f} L{x+30} {y+44:.0f}Z" fill="{cols[(i+row)%5]}"/>'
# lanterns and feathers floating
for i in range(14):
    x=random.randint(80,1840); y=random.randint(320,760)
    s+=f'<circle cx="{x}" cy="{y}" r="40" fill="#ffd080" opacity=".18"/><rect x="{x-12}" y="{y-16}" width="24" height="32" rx="8" fill="#ffcf7a"/>'
for i in range(18):
    x=random.randint(60,1860); y=random.randint(80,900); r=random.randint(-40,40)
    s+=f'<g transform="translate({x} {y}) rotate({r})"><path d="M0 -26 Q12 -6 0 26 Q-12 -6 0 -26Z" fill="#ffd24a" opacity=".85"/><line x1="0" y1="-20" x2="0" y2="30" stroke="#c88a2a" stroke-width="2"/></g>'
s+=f'<rect width="{W}" height="{H}" fill="url(#vig)"/></svg>'
open('svg_bg_festival.svg','w').write(s)
O='stroke="#22141a" stroke-width="4" stroke-linejoin="round" stroke-linecap="round"'
I={}
I['sunfeather']=f'<circle cx="100" cy="100" r="74" fill="#ffd24a" opacity=".25"/><path d="M150 30 Q170 110 70 176 Q40 120 150 30Z" fill="#ffc93d" {O}/><path d="M150 30 Q120 110 70 176" fill="none" stroke="#b8781a" stroke-width="5"/>'+''.join(f'<path d="M{150-i*14} {50+i*20} L{164-i*12} {64+i*20}" stroke="#fff2b0" stroke-width="4" stroke-linecap="round"/>' for i in range(5))+'<path d="M70 176 L56 192" stroke="#22141a" stroke-width="6" stroke-linecap="round"/><circle cx="132" cy="70" r="10" fill="#38d39f" stroke="#22141a" stroke-width="3"/>'
I['selector']=f'<circle cx="100" cy="100" r="80" fill="#fff2b0" opacity=".25"/><rect x="50" y="26" width="100" height="148" rx="14" fill="#2a1a4a" {O}/><rect x="60" y="36" width="80" height="128" rx="10" fill="none" stroke="#ffd24a" stroke-width="4"/><path d="M100 58 L112 88 L144 90 L118 110 L128 142 L100 124 L72 142 L82 110 L56 90 L88 88Z" fill="#ffd24a" {O}/><text x="100" y="160" font-family="Georgia" font-weight="bold" font-size="22" text-anchor="middle" fill="#fff2b0">5</text>'
I['stamina']=f'<path d="M80 26 L120 26 L120 56 Q160 72 160 120 Q160 178 100 178 Q40 178 40 120 Q40 72 80 56Z" fill="#dff8ee" {O}/><path d="M46 112 Q100 96 154 112 Q154 172 100 172 Q46 172 46 112Z" fill="#7fe07a"/><path d="M108 82 L82 128 L100 128 L90 164 L122 112 L104 112 L114 82Z" fill="#fff6a0" {O}/><rect x="74" y="16" width="52" height="18" rx="6" fill="#3a8a4a" {O}/>'
for k,v in I.items(): open(f'svg_item_{k}.svg','w').write(f'<svg viewBox="0 0 200 200" xmlns="http://www.w3.org/2000/svg" width="256" height="256">{v}</svg>')
