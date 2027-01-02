#!/usr/bin/env python3
"""Stand-ins for Liar's Beans (cup, bean, table top), drawn from code with Chrome. Muse's pictures of the same names replace them.
   python3 Tools/art/beans/stand_ins.py   (needs playwright and Google Chrome)"""
import asyncio, io, os
from PIL import Image
from playwright.async_api import async_playwright
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/Beans')
GRAIN = '<filter id="g" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency="%s" numOctaves="4" seed="%d"/><feColorMatrix values="0 0 0 0 %s 0 0 0 0 %s 0 0 0 0 %s %s"/><feComposite in2="SourceGraphic" operator="in" result="n"/><feMerge><feMergeNode in="SourceGraphic"/><feMergeNode in="n"/></feMerge></filter>'
CUP = '''<svg xmlns="http://www.w3.org/2000/svg" width="440" height="460" viewBox="0 0 440 460"><defs>
<linearGradient id="b" x1="0" x2="1"><stop offset="0" stop-color="#7a3a1a"/><stop offset=".22" stop-color="#d98749"/><stop offset=".45" stop-color="#bd6531"/><stop offset=".8" stop-color="#7d3c1b"/><stop offset="1" stop-color="#4b200d"/></linearGradient>
<linearGradient id="v" y2="1" x2="0"><stop offset="0" stop-color="#fff" stop-opacity=".16"/><stop offset=".5" stop-opacity="0"/><stop offset="1" stop-color="#1a0803" stop-opacity=".5"/></linearGradient>
<clipPath id="c"><path d="M112 62Q220 22 328 62L388 404Q220 468 52 404Z"/></clipPath>''' + GRAIN % ('.05 .09', 4, '.15', '.05', '.02', '0 0 0 .9 -.36') + '''</defs>
<g filter="url(#g)"><path d="M112 62Q220 22 328 62L388 404Q220 468 52 404Z" fill="url(#b)"/>
<g clip-path="url(#c)"><path d="M70 150Q220 206 372 150L390 268Q220 332 50 268Z" fill="#ecd3a0"/><path d="M70 150Q220 206 372 150L390 268Q220 332 50 268Z" fill="url(#b)" opacity=".34"/>
<path d="M52 246h34v-22h24v-24h30v24h24v22h28v-22h-0v-24h56v24h0v22h28v-22h24v-24h30v24h24v22h34" transform="translate(0 4)" fill="none" stroke="#8d2a1a" stroke-width="13" stroke-linejoin="miter"/>
<path d="M66 142Q220 198 376 142M44 276Q220 342 396 276" fill="none" stroke="#6b2413" stroke-width="9"/>
<path d="M0 384Q220 452 440 384V470H0Z" fill="#5a2710" opacity=".75"/></g>
<path d="M112 62Q220 22 328 62Q220 98 112 62Z" fill="#c97a42"/><path d="M128 62Q220 34 312 62" fill="none" stroke="#f0b57d" stroke-width="5" opacity=".8"/></g>
<path d="M112 62Q220 22 328 62L388 404Q220 468 52 404Z" fill="url(#v)"/><path d="M128 110L92 372" stroke="#ffd9a6" stroke-width="16" stroke-linecap="round" opacity=".28"/></svg>'''
BEAN = '''<svg xmlns="http://www.w3.org/2000/svg" width="200" height="200" viewBox="0 0 200 200"><defs><radialGradient id="b" cx=".36" cy=".26" r=".85"><stop offset="0" stop-color="#e0603f"/><stop offset=".38" stop-color="#a8281a"/><stop offset=".8" stop-color="#64110c"/><stop offset="1" stop-color="#3a0705"/></radialGradient></defs>
<path d="M14 92C10 48 52 24 100 26s90 26 86 70c-3 34-34 46-54 30-10-8-18-14-32-14s-22 8-32 16C48 144 17 128 14 92Z" fill="url(#b)"/>
<path d="M36 84C38 58 66 44 102 46" fill="none" stroke="#ffc3a4" stroke-width="11" stroke-linecap="round" opacity=".75"/><path d="M84 103c10-4 22-4 32 0" fill="none" stroke="#f4dcc0" stroke-width="8" stroke-linecap="round" opacity=".9"/></svg>'''
def table():
    import random; r = random.Random(3); y, s = 0, ''
    for i, h in enumerate((104, 128, 150, 178)):
        c = ('#83502a', '#774622', '#855129', '#6f411f')[i]; x = -r.randrange(200, 900)
        s += f'<rect x="0" y="{y}" width="2400" height="{h}" fill="{c}"/><rect x="0" y="{y}" width="2400" height="5" fill="#c08a52" opacity=".55"/><rect x="0" y="{y+h-7}" width="2400" height="7" fill="#1f0e05" opacity=".75"/>'
        while x < 2400:
            x += r.randrange(900, 1500); s += f'<rect x="{x}" y="{y}" width="6" height="{h}" fill="#1f0e05" opacity=".6"/><circle cx="{x-26}" cy="{y+h//2}" r="7" fill="#2b1509"/><circle cx="{x+32}" cy="{y+h//2}" r="7" fill="#2b1509"/>'
        y += h
    return '<svg xmlns="http://www.w3.org/2000/svg" width="2400" height="560"><defs>' + GRAIN % ('.0035 .11', 9, '.12', '.05', '.02', '0 0 0 1.5 -.55') + '<linearGradient id="v" y2="1" x2="0"><stop offset="0" stop-color="#ffb566" stop-opacity=".22"/><stop offset=".3" stop-opacity="0"/><stop offset="1" stop-color="#120803" stop-opacity=".7"/></linearGradient></defs><g filter="url(#g)">' + s + '</g><rect width="2400" height="560" fill="url(#v)"/></svg>'
async def main():
    async with async_playwright() as p:
        b = await p.chromium.launch(executable_path='/usr/bin/google-chrome')
        for name, svg, w, h in (('cup', CUP, 440, 460), ('bean', BEAN, 200, 200), ('table', table(), 2400, 560)):
            pg = await b.new_page(viewport={'width': w, 'height': h}); await pg.set_content('<body style="margin:0">' + svg)
            im = Image.open(io.BytesIO(await pg.screenshot(omit_background=True)))
            if name == 'table': im.convert('RGB').save(os.path.join(OUT, 'table.jpg'), quality=90)
            else: im.crop(im.getbbox()).save(os.path.join(OUT, name + '.png'), optimize=True)
        await b.close()
asyncio.run(main())
