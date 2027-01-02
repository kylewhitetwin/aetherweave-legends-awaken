#!/usr/bin/env python3
"""Stand-ins for Turkey Roundup, drawn from code with Chrome: an ocellated turkey (the bright one of the Maya forests), Captain, a leg, a
feather and a fence post. Muse's pictures of the same names replace them, facing right.
   python3 Tools/art/turkeys/stand_ins.py   (needs playwright and Google Chrome)"""
import asyncio, io, os
from PIL import Image
from playwright.async_api import async_playwright
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/Turkeys')
DEFS = '''<defs>
<radialGradient id="b" cx=".4" cy=".25" r=".9"><stop offset="0" stop-color="#6fb07f"/><stop offset=".45" stop-color="#2f6f5d"/><stop offset=".8" stop-color="#5a3a1f"/><stop offset="1" stop-color="#2b190d"/></radialGradient>
<radialGradient id="c" cx=".4" cy=".25" r=".9"><stop offset="0" stop-color="#f0b65a"/><stop offset=".4" stop-color="#b0562a"/><stop offset=".8" stop-color="#5b2413"/><stop offset="1" stop-color="#2b0f08"/></radialGradient>
<linearGradient id="n" x2="0" y2="1"><stop offset="0" stop-color="#7cc4e8"/><stop offset=".6" stop-color="#3b86b8"/><stop offset="1" stop-color="#2f6f5d"/></linearGradient>
<linearGradient id="w" x2="1" y2=".4"><stop offset="0" stop-color="#8b5a30"/><stop offset=".5" stop-color="#c98a4a"/><stop offset="1" stop-color="#e9d3a4"/></linearGradient>
<radialGradient id="e"><stop offset="0" stop-color="#1c3f7a"/><stop offset=".45" stop-color="#2f8fc4"/><stop offset=".62" stop-color="#123"/><stop offset=".7" stop-color="#e9a544"/><stop offset="1" stop-color="#8a4a1c"/></radialGradient></defs>'''
def tail(cx, cy, n, a0, a1, length, wide, dark):
    s = ''
    for i in range(n):
        a = a0 + (a1 - a0) * i / (n - 1); s += f'<g transform="translate({cx} {cy}) rotate({a:.1f})"><path d="M0 0C{-wide} {-length*.45} {-wide} {-length*.9} 0 {-length}C{wide} {-length*.9} {wide} {-length*.45} 0 0Z" fill="{dark}" stroke="#20110a" stroke-width="3"/><circle cy="{-length*.8}" r="{wide*.62}" fill="url(#e)"/><path d="M0 -8V{-length*.6}" stroke="#20110a" stroke-width="2.5" opacity=".6"/></g>'
    return s
def bird(captain):
    body = 'url(#c)' if captain else 'url(#b)'
    t = tail(120, 232, 9, -112, 24, 150, 26, '#8d3a1e') if captain else tail(112, 226, 5, -112, -52, 122, 22, '#6d5a3a')
    extra = '<path d="M283 62c-4-26 8-44 20-52 2 16 10 20 22 18-10 10-12 24-16 36Z" fill="#c8321f" stroke="#4a0f08" stroke-width="3"/>' if captain else ''
    brow = '<path d="M296 82l30 9" stroke="#1b0d06" stroke-width="7" stroke-linecap="round"/>' if captain else ''
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="440" height="360" viewBox="-40 -10 440 360">{DEFS}{t}
<path d="M84 236C72 168 140 132 204 150C236 158 246 120 262 92C276 66 322 62 330 94C336 118 312 126 304 150C292 190 306 236 262 272C210 308 104 306 84 236Z" fill="{body}" stroke="#20110a" stroke-width="5"/>
<path d="M248 132C258 112 262 96 272 84C288 62 324 66 328 94C332 116 312 124 302 148C284 156 262 150 248 132Z" fill="url(#n)" stroke="#20110a" stroke-width="4"/>{extra}
<path d="M110 206C146 164 214 172 240 212C222 262 148 276 110 206Z" fill="url(#w)" stroke="#2b190d" stroke-width="4"/>
<path d="M128 212q34 30 92 12M140 232q34 18 66 8" fill="none" stroke="#5a3418" stroke-width="5" stroke-linecap="round"/>
<path d="M152 190q26-14 60 2M176 252q40 12 74-18" fill="none" stroke="#bff0c9" stroke-width="5" stroke-linecap="round" opacity=".5"/>
<circle cx="306" cy="74" r="5" fill="#f08a2c"/><circle cx="292" cy="70" r="5" fill="#f08a2c"/><circle cx="280" cy="84" r="5" fill="#f08a2c"/><circle cx="286" cy="108" r="5" fill="#f08a2c"/><circle cx="300" cy="122" r="5" fill="#f08a2c"/>
<path d="M326 90l32 11c-9 9-22 11-33 8Z" fill="#e8b75a" stroke="#20110a" stroke-width="3.5"/><path d="M322 108c10 10 10 26 2 34-8-6-10-20-8-32Z" fill="#d8402a" stroke="#5a1008" stroke-width="3"/>
<circle cx="308" cy="93" r="10" fill="#fff8e6" stroke="#20110a" stroke-width="3"/><circle cx="311" cy="93" r="5" fill="#140a05"/>{brow}</svg>'''
LEG = '<svg xmlns="http://www.w3.org/2000/svg" width="120" height="130"><path d="M50 6L54 92M54 92l46 18M54 92l22 30M54 92l-34 20" fill="none" stroke="#571a10" stroke-width="17" stroke-linecap="round" stroke-linejoin="round"/><path d="M50 6L54 92M54 92l46 18M54 92l22 30M54 92l-34 20" fill="none" stroke="#d4563c" stroke-width="9" stroke-linecap="round" stroke-linejoin="round"/></svg>'
FEATHER = '<svg xmlns="http://www.w3.org/2000/svg" width="120" height="50"><path d="M6 26C34 2 84 2 114 24C84 48 34 46 6 26Z" fill="#c98a4a" stroke="#3a1f0e" stroke-width="3"/><path d="M2 27L104 24M40 25l14-13M58 25l14-12M44 26l12 14M62 25l12 12" stroke="#3a1f0e" stroke-width="3" fill="none"/></svg>'
POST = '''<svg xmlns="http://www.w3.org/2000/svg" width="120" height="240"><defs><linearGradient id="p"><stop offset="0" stop-color="#5a3517"/><stop offset=".35" stop-color="#c08a50"/><stop offset="1" stop-color="#4a2a12"/></linearGradient></defs>
<path d="M34 30L60 8L86 30L90 232Q60 240 30 232Z" fill="url(#p)" stroke="#2a1508" stroke-width="4"/><path d="M50 50q6 70-2 160M70 60q-4 60 4 140" stroke="#5f3a1c" stroke-width="4" fill="none" opacity=".6"/>
<path d="M0 86Q60 102 120 86V106Q60 122 0 106ZM0 166Q60 182 120 166V186Q60 202 0 186Z" fill="#d9b06c" stroke="#5a3517" stroke-width="3"/></svg>'''
async def main():
    async with async_playwright() as p:
        b = await p.chromium.launch(executable_path='/usr/bin/google-chrome')
        for name, svg, w, h in (('turkey', bird(False), 440, 360), ('captain', bird(True), 440, 360), ('leg', LEG, 120, 130), ('feather', FEATHER, 120, 50), ('post', POST, 120, 240)):
            pg = await b.new_page(viewport={'width': w, 'height': h}); await pg.set_content('<body style="margin:0">' + svg)
            Image.open(io.BytesIO(await pg.screenshot(omit_background=True))).save(os.path.join(OUT, name + '.png'), optimize=True)   # not cropped: the two birds share their places
        await b.close()
asyncio.run(main())
