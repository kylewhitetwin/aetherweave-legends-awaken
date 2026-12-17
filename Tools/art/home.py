W,H=1920,1080
s=f'<svg viewBox="0 0 {W} {H}" xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}"><defs>'
s+='<linearGradient id="wall" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#5a3424"/><stop offset="1" stop-color="#8a5636"/></linearGradient>'
s+='<linearGradient id="floor" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#6e3f24"/><stop offset="1" stop-color="#3a2014"/></linearGradient>'
s+='<linearGradient id="sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1c2458"/><stop offset="1" stop-color="#5a4a8a"/></linearGradient>'
s+='<radialGradient id="fire" cx=".5" cy=".5" r=".5"><stop offset="0" stop-color="#ffd88a" stop-opacity=".95"/><stop offset=".4" stop-color="#ff9a4a" stop-opacity=".45"/><stop offset="1" stop-color="#ff7a2a" stop-opacity="0"/></radialGradient>'
s+='<radialGradient id="lamp" cx=".5" cy=".5" r=".5"><stop offset="0" stop-color="#ffe6a8" stop-opacity=".9"/><stop offset="1" stop-color="#ffb860" stop-opacity="0"/></radialGradient>'
s+='<radialGradient id="vig" cx=".5" cy=".5" r=".75"><stop offset=".55" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#1a0c06" stop-opacity=".7"/></radialGradient>'
s+='</defs>'
s+=f'<rect width="{W}" height="{H}" fill="url(#wall)"/>'
for x in range(0,W,96): s+=f'<rect x="{x}" y="0" width="92" height="760" fill="#000" opacity="{0.05+((x//96)%3)*0.03:.2f}"/><line x1="{x}" y1="0" x2="{x}" y2="760" stroke="#2a160c" stroke-width="4" opacity=".55"/>'
s+='<rect x="0" y="120" width="1920" height="30" fill="#3a2014"/><rect x="0" y="740" width="1920" height="40" fill="#3a2014"/>'
s+=f'<rect x="0" y="770" width="{W}" height="{H-770}" fill="url(#floor)"/>'
for y in range(790,H,44): s+=f'<line x1="0" y1="{y}" x2="{W}" y2="{y}" stroke="#2a160c" stroke-width="3" opacity=".5"/>'
# window left
s+='<rect x="140" y="230" width="420" height="380" rx="200" ry="200" fill="#2a160c"/><rect x="160" y="250" width="380" height="350" rx="180" ry="180" fill="url(#sky)"/>'
s+='<circle cx="420" cy="350" r="46" fill="#fff4d0"/><circle cx="440" cy="338" r="44" fill="#2a2a68"/>'
import random; random.seed(4)
for i in range(30):
    x=random.randint(180,520); y=random.randint(270,520); s+=f'<circle cx="{x}" cy="{y}" r="{random.choice([1.5,2,2.5])}" fill="#fff" opacity=".8"/>'
s+='<path d="M160 520 Q260 460 360 500 Q450 470 540 510 L540 600 L160 600Z" fill="#1a2a3a"/>'
s+='<line x1="350" y1="250" x2="350" y2="600" stroke="#2a160c" stroke-width="14"/><line x1="160" y1="420" x2="540" y2="420" stroke="#2a160c" stroke-width="14"/>'
s+='<rect x="120" y="600" width="460" height="34" rx="8" fill="#4a2a18"/>'
s+='<path d="M170 600 Q160 560 190 540 Q200 570 220 600Z" fill="#4f9a5a"/><rect x="176" y="580" width="40" height="22" rx="4" fill="#b8643a"/>'
# curtains
s+='<path d="M110 200 Q170 400 130 640 L100 640 L90 200Z" fill="#9a2e3a"/><path d="M590 200 Q530 400 570 640 L600 640 L610 200Z" fill="#9a2e3a"/><rect x="80" y="190" width="540" height="18" rx="9" fill="#c8a050"/>'
# fireplace right
s+='<rect x="1240" y="300" width="520" height="470" fill="#6a6a72"/>'
for r in range(7):
    for c in range(6):
        x=1240+c*88+(44 if r%2 else 0); y=300+r*68
        s+=f'<rect x="{x}" y="{y}" width="84" height="64" rx="8" fill="#7d7d88" opacity=".9"/>'
s+='<rect x="1220" y="280" width="560" height="40" rx="6" fill="#4a2a18"/>'
s+='<path d="M1350 770 L1350 520 Q1500 420 1650 520 L1650 770Z" fill="#1a0c08"/>'
s+='<ellipse cx="1500" cy="640" rx="420" ry="300" fill="url(#fire)"/>'
s+='<path d="M1420 760 Q1400 680 1450 630 Q1450 680 1480 690 Q1470 610 1510 560 Q1520 640 1550 660 Q1560 620 1580 610 Q1600 700 1570 760Z" fill="#ff8a3a"/>'
s+='<path d="M1450 760 Q1440 700 1480 670 Q1490 710 1510 715 Q1510 660 1530 640 Q1550 710 1545 760Z" fill="#ffd26a"/>'
s+='<rect x="1400" y="748" width="200" height="22" rx="10" fill="#4a2a18"/>'
# mantle items
s+='<rect x="1290" y="226" width="36" height="54" rx="6" fill="#e8d6a8"/><path d="M1308 226 Q1300 210 1308 196 Q1316 210 1308 226Z" fill="#ffd26a"/>'
s+='<circle cx="1640" cy="250" r="26" fill="#c8a050"/><circle cx="1640" cy="250" r="18" fill="#fff4d0"/>'
s+='<rect x="1700" y="236" width="56" height="44" rx="6" fill="#6a8a5a"/>'
# shelf with books mid
s+='<rect x="760" y="330" width="380" height="18" fill="#3a2014"/><rect x="760" y="470" width="380" height="18" fill="#3a2014"/>'
cols=['#9a2e3a','#3a6a9a','#c8a050','#4f9a5a','#7a4a9a','#c86a3a']
x=772
for i in range(11):
    w=random.randint(18,30); h=random.randint(70,110); s+=f'<rect x="{x}" y="{330-h}" width="{w}" height="{h}" rx="3" fill="{cols[i%6]}"/>'; x+=w+4
s+='<ellipse cx="1060" cy="440" rx="40" ry="30" fill="#b8643a"/><rect x="1040" y="400" width="40" height="16" fill="#b8643a"/><path d="M1060 400 Q1040 350 1070 330 Q1060 370 1090 380Z" fill="#4f9a5a"/>'
s+='<circle cx="820" cy="444" r="26" fill="#c8a050"/><rect x="870" y="420" width="70" height="50" rx="10" fill="#e8d6a8"/><path d="M900 420 Q910 400 930 410" stroke="#a88a58" stroke-width="4" fill="none"/>'
# hanging lanterns
for lx in [700,1180]:
    s+=f'<line x1="{lx}" y1="150" x2="{lx}" y2="220" stroke="#2a160c" stroke-width="4"/><circle cx="{lx}" cy="250" r="110" fill="url(#lamp)"/><rect x="{lx-22}" y="220" width="44" height="58" rx="10" fill="#ffcf7a"/><rect x="{lx-26}" y="214" width="52" height="10" rx="4" fill="#4a2a18"/><rect x="{lx-26}" y="274" width="52" height="10" rx="4" fill="#4a2a18"/>'
# rug
s+='<ellipse cx="960" cy="930" rx="640" ry="120" fill="#8a2e3a"/><ellipse cx="960" cy="930" rx="590" ry="100" fill="none" stroke="#e8c46c" stroke-width="8"/><ellipse cx="960" cy="930" rx="480" ry="76" fill="none" stroke="#e8c46c" stroke-width="4" stroke-dasharray="18 14"/>'
# cushions + armchair right
s+='<path d="M1700 1080 L1700 880 Q1700 820 1760 820 L1920 820 L1920 1080Z" fill="#5a3a6a"/><rect x="1660" y="900" width="120" height="180" rx="30" fill="#6a4a7a"/>'
s+='<ellipse cx="300" cy="960" rx="120" ry="50" fill="#c8a050"/><ellipse cx="300" cy="950" rx="100" ry="38" fill="#e8c46c"/><ellipse cx="460" cy="1000" rx="90" ry="40" fill="#4f7a9a"/>'
# warm wash
s+=f'<rect width="{W}" height="{H}" fill="#ffb060" opacity=".08"/><rect width="{W}" height="{H}" fill="url(#vig)"/></svg>'
open('svg_bg_home.svg','w').write(s)
