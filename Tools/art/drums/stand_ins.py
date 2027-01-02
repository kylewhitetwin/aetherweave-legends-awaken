#!/usr/bin/env python3
"""Stand-ins for Drum Circle, drawn from code with Chrome: a huehuetl (the deep upright drum), a teponaztli (the high slit drum) and an
ayacachtli (the gourd rattle). Muse's pictures of the same names replace them.
   python3 Tools/art/drums/stand_ins.py   (needs playwright and Google Chrome)"""
import asyncio, io, os
from PIL import Image
from playwright.async_api import async_playwright
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/Drums')
G = '<filter id="g" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency=".06 .012" numOctaves="4" seed="6"/><feColorMatrix values="0 0 0 0 .1 0 0 0 0 .03 0 0 0 0 .01 0 0 0 1.3 -.5"/><feComposite in2="SourceGraphic" operator="in" result="n"/><feMerge><feMergeNode in="SourceGraphic"/><feMergeNode in="n"/></feMerge></filter><linearGradient id="w"><stop offset="0" stop-color="#5c2c12"/><stop offset=".25" stop-color="#c77a3e"/><stop offset=".5" stop-color="#a65a2a"/><stop offset="1" stop-color="#421b0a"/></linearGradient><linearGradient id="sh"><stop offset="0" stop-opacity=".45"/><stop offset=".25" stop-opacity="0"/><stop offset=".6" stop-opacity="0"/><stop offset="1" stop-opacity=".6"/></linearGradient><radialGradient id="skin" cx=".42" cy=".35"><stop offset="0" stop-color="#fbe9c4"/><stop offset=".7" stop-color="#dcb47c"/><stop offset="1" stop-color="#a87a44"/></radialGradient>'
STEP = ''.join(f'<path d="M{x} 352v-34h22v-26h26v26h22v34" fill="none" stroke="#f0c35a" stroke-width="10"/>' for x in range(64, 470, 88))
LOW = f'''<svg xmlns="http://www.w3.org/2000/svg" width="560" height="620"><defs>{G}<clipPath id="c"><path d="M70 120C70 300 84 420 104 500L104 592H178L196 520H252L268 592H302L318 520H374L392 592H456V500C476 420 490 300 490 120Z"/></clipPath></defs>
<g filter="url(#g)"><path d="M70 120C70 300 84 420 104 500L104 592H178L196 520H252L268 592H302L318 520H374L392 592H456V500C476 420 490 300 490 120Z" fill="url(#w)" stroke="#2a1006" stroke-width="7"/>
<g clip-path="url(#c)"><rect x="40" y="196" width="480" height="34" fill="#1f7a72"/><rect x="40" y="230" width="480" height="12" fill="#f0c35a"/><rect x="40" y="250" width="480" height="122" fill="#a3281c"/>{STEP}<rect x="40" y="372" width="480" height="12" fill="#f0c35a"/><rect x="40" y="384" width="480" height="34" fill="#1f7a72"/></g></g>
<g clip-path="url(#c)"><rect x="40" y="100" width="480" height="520" fill="url(#sh)"/></g>
<path d="M58 112a222 76 0 0 0 444 0v34a222 76 0 0 1-444 0Z" fill="#7a3d1a" stroke="#2a1006" stroke-width="6"/>{''.join(f'<circle cx="{280-205*__import__("math").cos(a)}" cy="{134+66*__import__("math").sin(a)}" r="8" fill="#f0c35a" stroke="#4a260c" stroke-width="3"/>' for a in [.25,.6,.95,1.3,1.65,2.0,2.35,2.7,2.95])}
<ellipse cx="280" cy="108" rx="222" ry="78" fill="url(#skin)" stroke="#2a1006" stroke-width="7"/><ellipse cx="280" cy="108" rx="120" ry="40" fill="none" stroke="#a3281c" stroke-width="9" opacity=".75"/><circle cx="280" cy="108" r="17" fill="#a3281c" opacity=".75"/></svg>'''
HIGH = f'''<svg xmlns="http://www.w3.org/2000/svg" width="640" height="480"><defs>{G}<clipPath id="c"><path d="M70 130H570C604 130 612 330 570 330H70C28 330 36 130 70 130Z"/></clipPath></defs>
<path d="M130 320L92 462M510 320L548 462M190 320L214 462M450 320L426 462" stroke="#2a1006" stroke-width="34" stroke-linecap="round"/><path d="M130 320L92 462M510 320L548 462M190 320L214 462M450 320L426 462" stroke="#8a4a22" stroke-width="22" stroke-linecap="round"/><path d="M80 404H560" stroke="#2a1006" stroke-width="24" stroke-linecap="round"/><path d="M80 404H560" stroke="#a65a2a" stroke-width="13" stroke-linecap="round"/>
<g filter="url(#g)"><path d="M70 130H570C604 130 612 330 570 330H70C28 330 36 130 70 130Z" fill="#a65a2a" stroke="#2a1006" stroke-width="7"/><g clip-path="url(#c)"><rect x="92" y="110" width="40" height="240" fill="#1f7a72"/><rect x="508" y="110" width="40" height="240" fill="#1f7a72"/><rect x="132" y="110" width="10" height="240" fill="#f0c35a"/><rect x="498" y="110" width="10" height="240" fill="#f0c35a"/>
<path d="M178 300v-28h34v-26h34v26h34v28M360 300v-28h34v-26h34v26h34v28" fill="none" stroke="#f0c35a" stroke-width="10"/><circle cx="320" cy="282" r="24" fill="#a3281c" stroke="#f0c35a" stroke-width="7"/></g></g>
<g clip-path="url(#c)"><rect x="30" y="125" width="580" height="60" fill="#ffd9a0" opacity=".22"/><rect x="30" y="260" width="580" height="80" opacity=".35"/></g>
<path d="M176 158H464M176 158V214M464 158V214M176 214H300M340 214H464M300 158V214M340 158V214" fill="none" stroke="#1a0903" stroke-width="13"/><rect x="186" y="166" width="108" height="42" fill="#cf8a4c"/><rect x="346" y="166" width="108" height="42" fill="#cf8a4c"/>
<path d="M452 40L352 168" stroke="#2a1006" stroke-width="20" stroke-linecap="round"/><path d="M452 40L352 168" stroke="#d9a25e" stroke-width="11" stroke-linecap="round"/><circle cx="348" cy="172" r="25" fill="#efe0c0" stroke="#2a1006" stroke-width="6"/></svg>'''
RATTLE = f'''<svg xmlns="http://www.w3.org/2000/svg" width="360" height="480"><defs>{G}<radialGradient id="r" cx=".35" cy=".3" r=".8"><stop offset="0" stop-color="#f3b45c"/><stop offset=".5" stop-color="#c56a2a"/><stop offset="1" stop-color="#5a2410"/></radialGradient></defs><g transform="rotate(14 180 240)">
<path d="M180 250V446" stroke="#2a1006" stroke-width="40" stroke-linecap="round"/><path d="M180 250V446" stroke="#a65a2a" stroke-width="27" stroke-linecap="round"/>{''.join(f'<path d="M163 {y}l34 9" stroke="#1f7a72" stroke-width="10"/>' for y in (318,340,362))}
<path d="M110 250C60 330 74 372 56 412C100 392 124 340 136 272ZM250 250C300 330 286 372 304 412C260 392 236 340 224 272Z" fill="#a3281c" stroke="#2a1006" stroke-width="5"/><path d="M134 262C104 340 118 384 104 428C146 396 158 340 160 276ZM226 262C256 340 242 384 256 428C214 396 202 340 200 276Z" fill="#1f9a72" stroke="#2a1006" stroke-width="5"/>
<g filter="url(#g)"><ellipse cx="180" cy="152" rx="122" ry="130" fill="url(#r)" stroke="#2a1006" stroke-width="7"/></g><path d="M62 130Q180 176 298 130M62 180Q180 226 298 180" fill="none" stroke="#3a1608" stroke-width="7"/><path d="M84 158l24 18 24-14 24 18 24-14 24 18 24-14 24 18 24-14" fill="none" stroke="#fbe3a8" stroke-width="9"/><path d="M104 82C124 56 150 46 176 46" fill="none" stroke="#fff1cf" stroke-width="13" stroke-linecap="round" opacity=".6"/></g></svg>'''
async def main():
    async with async_playwright() as p:
        b = await p.chromium.launch(executable_path='/usr/bin/google-chrome')
        for name, svg, w, h in (('low', LOW, 560, 620), ('high', HIGH, 640, 480), ('rattle', RATTLE, 360, 480)):
            pg = await b.new_page(viewport={'width': w, 'height': h}); await pg.set_content('<body style="margin:0">' + svg)
            Image.open(io.BytesIO(await pg.screenshot(omit_background=True))).save(os.path.join(OUT, name + '.png'), optimize=True)
        await b.close()
asyncio.run(main())
