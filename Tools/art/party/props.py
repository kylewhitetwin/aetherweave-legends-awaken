"""Stand-ins for the birthday party in Your Room (Kyle, 1 Jan 2027), until Muse paints them: run from the repo root."""
import math,random,json
random.seed(4)
def garland(x0,y0,x1,y1,sag,n):
    o=''; 
    for i in range(n+1):
        t=i/n; x=x0+(x1-x0)*t; y=y0+(y1-y0)*t+sag*4*t*(1-t); c=['#f08a1d','#ffb52e','#e2571b'][i%3]
        o+=f'<circle cx="{x:.0f}" cy="{y:.0f}" r="10" fill="{c}"/><circle cx="{x-2:.0f}" cy="{y-2:.0f}" r="5" fill="#ffd36b"/>'
        if i%4==2: o+=f'<path d="M{x:.0f} {y+8:.0f}q-9 12 0 24q9-12 0-24z" fill="#3f7a3a"/>'
    return o
def lantern(x,y,c): return f'<g><path d="M{x} 40V{y-26}" stroke="#4a3524" stroke-width="2"/><rect x="{x-10}" y="{y-28}" width="20" height="6" rx="2" fill="#6b4a25"/><ellipse cx="{x}" cy="{y}" rx="23" ry="24" fill="{c}"/><path d="M{x-12} {y-20}Q{x-18} {y} {x-12} {y+20}M{x} {y-24}V{y+24}M{x+12} {y-20}Q{x+18} {y} {x+12} {y+20}" stroke="rgba(90,30,10,.45)" stroke-width="2" fill="none"/><ellipse cx="{x}" cy="{y+4}" rx="10" ry="13" fill="#fff0b0" opacity=".75"/><rect x="{x-10}" y="{y+22}" width="20" height="6" rx="2" fill="#6b4a25"/></g>'
deco=garland(-6,24,330,26,40,21)+garland(330,26,660,24,40,21)+garland(660,24,980,26,40,20)+garland(980,26,1286,24,38,19)
def plate(x,y,w): return f'<ellipse cx="{x}" cy="{y+5}" rx="{w}" ry="{w*.26:.0f}" fill="rgba(20,8,4,.4)"/><ellipse cx="{x}" cy="{y}" rx="{w}" ry="{w*.25:.0f}" fill="#8c3f22"/><ellipse cx="{x}" cy="{y-2}" rx="{w*.85:.0f}" ry="{w*.19:.0f}" fill="#b65c33"/>'
def tamal(x,y,r): return f'<g transform="translate({x} {y}) rotate({r})"><path d="M-27 0Q-20-13 0-13T27 0Q20 12 0 12T-27 0z" fill="#e3c984"/><path d="M-24-3Q0-9 24-3M-24 3Q0 6 24 3" stroke="#a98a46" stroke-width="2" fill="none"/><path d="M-4-13V12M4-13V12" stroke="#5d7a3a" stroke-width="3"/></g>'
def cup(x,y): return f'<ellipse cx="{x}" cy="{y+20}" rx="19" ry="6" fill="rgba(20,8,4,.4)"/><path d="M{x-17} {y-14}Q{x-15} {y+20} {x} {y+20}T{x+17} {y-14}z" fill="#a4492a"/><path d="M{x-16} {y-2}H{x+16}" stroke="#f0c060" stroke-width="4" stroke-dasharray="5 4"/><ellipse cx="{x}" cy="{y-14}" rx="17" ry="5.5" fill="#4a2412"/><ellipse cx="{x-2}" cy="{y-15}" rx="9" ry="2.6" fill="#b98a5a"/>'
fr=lambda x,y,r,c,h: f'<circle cx="{x}" cy="{y}" r="{r}" fill="{c}"/><circle cx="{x-r*.3:.0f}" cy="{y-r*.35:.0f}" r="{r*.35:.0f}" fill="{h}" opacity=".7"/>'
step=''.join(f'<path transform="translate({x} 654)" d="M0 40V28H10V16H20V4H34V16H24V28H14V40z" fill="#f0c060"/><rect x="{x+40}" y="668" width="12" height="12" fill="#2f7f86"/>' for x in range(6,1280,60))
rays=''.join(f'<path d="M640 590L{640+118*math.cos(a-.11):.0f} {590+42*math.sin(a-.11):.0f}L{640+136*math.cos(a):.0f} {590+49*math.sin(a):.0f}L{640+118*math.cos(a+.11):.0f} {590+42*math.sin(a+.11):.0f}z" fill="#d98a24"/>' for a in [i*math.pi/8 for i in range(16)])
seeds=''.join(f'<circle cx="{640+r*math.cos(a):.0f}" cy="{566+r*.30*math.sin(a):.0f}" r="2.4" fill="#fbe3a0"/>' for r in(24,46,68) for a in [k*2*math.pi/(r//4) for k in range(r//4)])
cake=rays+f'<path d="M548 566V592A92 30 0 0 0 732 592V566z" fill="#a8551d"/><path d="M548 580A92 30 0 0 0 732 580" stroke="#f0c060" stroke-width="4" fill="none"/><ellipse cx="640" cy="566" rx="92" ry="29" fill="#d4872f"/>{seeds}<ellipse cx="640" cy="565" rx="13" ry="5" fill="#8e2f1c"/>'
burner='<ellipse cx="820" cy="622" rx="34" ry="9" fill="rgba(20,8,4,.4)"/><path d="M806 620L812 600H828L834 620z" fill="#6e3a24"/><path d="M784 578Q788 606 820 606T856 578z" fill="#8c4a2c"/><path d="M788 588H852" stroke="#2f9a8f" stroke-width="5" stroke-dasharray="9 6"/><ellipse cx="820" cy="578" rx="36" ry="10" fill="#3a1c10"/><ellipse cx="820" cy="578" rx="25" ry="6" fill="#e5561d"/><circle cx="811" cy="576" r="4" fill="#ffc04a"/><circle cx="827" cy="578" r="5" fill="#ff9a2e"/>'
cloth='<path d="M70 562H1210L1280 640H0z" fill="#7a2418"/><path d="M70 562H1210L1218 570H62z" fill="#a93a24"/><rect x="0" y="640" width="1280" height="80" fill="#8f2c1c"/><rect x="0" y="640" width="1280" height="6" fill="#f0c060"/>'+step
food=plate(200,604,92)+tamal(160,594,-8)+tamal(214,598,10)+tamal(186,578,4)+tamal(244,586,-14)+cup(330,590)+cup(384,606)+plate(486,612,54)+fr(462,596,17,'#c93a2a','#ffb09a')+fr(498,598,19,'#e8a02c','#ffe6a0')+fr(481,580,15,'#6e9a3a','#d6eda0')+cake+burner+cup(914,594)+cup(966,606)+plate(1086,604,88)+''.join(f'<ellipse cx="{x}" cy="{y}" rx="24" ry="11" fill="#e2b766"/><ellipse cx="{x}" cy="{y-3}" rx="20" ry="7" fill="#f4d794"/>' for x,y in((1050,596),(1092,600),(1130,594),(1070,584),(1112,584),(1091,574)))

import subprocess,os
A='Assets/Aetherweave/Resources/Hearth/Party/'
def png(n,vb,w,body): open('/tmp/p.svg','w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{vb}" width="{w}">{body}</svg>'); subprocess.check_call(['rsvg-convert','-w',str(w),'/tmp/p.svg','-o',A+n+'.png'])
png('garland','0 0 1280 110',2560,deco)
png('table','0 560 1280 160',2560,cloth)
png('food','70 528 1140 112',2280,food)
for i,c in enumerate(("#b8342a","#2f7f86","#3c6b34","#2a2420")):
    png('reed_%d'%i,'0 0 12 108',48,f'<rect x="1" y="1" width="10" height="106" rx="4" fill="{("#d9b25e","#c8993f","#e3c67c","#d2a64c")[i]}"/><path d="M4 4V104" stroke="#fff2c0" stroke-width="2" opacity=".5"/><rect x="1" y="14" width="10" height="8" fill="{c}"/><rect x="1" y="26" width="10" height="3.5" fill="#2a2420"/><path d="M1 62H11M1 92H11" stroke="#8f6a2c" stroke-width="1.5"/>')
png('knot','0 0 40 50',160,'<path d="M20 8Q8 22 13 46M20 8Q32 22 28 42" stroke="#b8342a" stroke-width="5" fill="none" stroke-linecap="round"/><circle cx="20" cy="9" r="7.5" fill="#37a08a"/><circle cx="18" cy="7" r="2.5" fill="#a8e0d0"/>')
# the jar the reeds stand in, in Your Room
png('jar','0 0 74 78',296,'<path d="M20 8Q4 26 8 48Q12 74 26 76H48Q62 74 66 48Q70 26 54 8z" fill="#9c4a2b"/><path d="M20 8Q4 26 8 48Q12 74 26 76H34Q18 60 20 38Q21 20 28 8z" fill="#b8633c"/><path d="M8 34Q37 42 67 34" stroke="#f0c060" stroke-width="5" fill="none" stroke-dasharray="7 5"/><path d="M10 52Q37 60 64 52" stroke="#2f7f86" stroke-width="4" fill="none"/><path d="M14 4Q37 14 60 4L57 13Q37 21 17 13z" fill="#7d3820"/>')
