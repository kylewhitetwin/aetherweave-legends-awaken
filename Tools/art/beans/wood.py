#!/usr/bin/env python3
"""Stand-in wood, drawn from code with Chrome: the Tavern table for Liar's Beans and the fishing pier, both seen from above at a slant.
   python3 Tools/art/beans/wood.py   (needs playwright and Google Chrome). Pictures of the same names replace them."""
import asyncio, io, os, random
from PIL import Image
from playwright.async_api import async_playwright
RES = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth')

def planks(w, h, wide, colours, seed, gap, ends, on=''):
    r = random.Random(seed); s = ''; x = -r.randrange(0, wide)
    while x < w:
        pw = wide + r.randrange(-wide // 7, wide // 7); c = r.choice(colours)
        s += f'<rect x="{x}" width="{pw}" height="{h}" fill="{c}"/><rect x="{x}" width="5" height="{h}" fill="#ffd9a0" opacity=".28"/><rect x="{x+pw-gap}" width="{gap}" height="{h}" fill="#140903" opacity=".85"/><rect x="{x+pw-gap-12}" width="12" height="{h}" fill="#2a1408" opacity=".35"/>'
        for _ in range(r.randrange(1, 3)):   # a knot in the wood
            kx, ky = x + r.randrange(wide // 4, wide * 3 // 4), r.randrange(0, h); s += f'<ellipse cx="{kx}" cy="{ky}" rx="9" ry="22" fill="#3a1c0b" opacity=".55"/><ellipse cx="{kx}" cy="{ky}" rx="17" ry="42" fill="none" stroke="#3a1c0b" stroke-width="4" opacity=".3"/>'
        if ends:
            for ky in ends: s += f'<circle cx="{x+pw*.28}" cy="{ky}" r="8" fill="#1d0e06"/><circle cx="{x+pw*.72}" cy="{ky}" r="8" fill="#1d0e06"/>'
        x += pw
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}"><filter id="g" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency=".085 .0032" numOctaves="4" seed="{seed}"/><feColorMatrix values="0 0 0 0 .1 0 0 0 0 .04 0 0 0 0 .015 0 0 0 1.7 -.62"/><feMerge><feMergeNode in="SourceGraphic"/><feMergeNode/></feMerge></filter><g filter="url(#g)">{s}</g>{on}</svg>'''

def cloth(w, y0, y1):
    """A woven runner that lies along the table: blue-green, so that a red bean shows on it, with a stepped pattern and a fringe, and its own little shadow."""
    m = (y0 + y1) / 2; s = f'<rect y="{y0 - 26}" width="{w}" height="{y1 - y0 + 66}" fill="#0c0402" opacity=".38" filter="url(#b)"/><rect y="{y0}" width="{w}" height="{y1 - y0}" fill="#1b4854"/>'
    for a, t, c in ((y0 + 34, 26, '#e7b65a'), (y1 - 60, 26, '#e7b65a'), (y0 + 74, 44, '#a1361f'), (y1 - 118, 44, '#a1361f'), (y0 + 132, 12, '#ecd3a0'), (y1 - 144, 12, '#ecd3a0')): s += f'<rect y="{a}" width="{w}" height="{t}" fill="{c}"/>'
    for x in range(0, w, 300):
        for k, (q, e) in enumerate(((118, 150), (84, 100), (48, 52))): s += f'<path d="M{x + 150 - q} {m}L{x + 150} {m - e}L{x + 150 + q} {m}L{x + 150} {m + e}Z" fill="{["#0e2b34", "#d9a548", "#1b4854"][k]}"/>'
        s += f'<path d="M{x + 150} {m - 20}l14 20l-14 20l-14 -20Z" fill="#ecd3a0"/>'
    for x in range(8, w, 20): s += f'<path d="M{x} {y0}v-30M{x} {y1}v30" stroke="#d9a04e" stroke-width="7" stroke-linecap="round"/>'
    return f'<defs><filter id="b"><feGaussianBlur stdDeviation="16"/></filter><pattern id="w" width="8" height="8" patternUnits="userSpaceOnUse"><rect width="8" height="4" opacity=".16"/><rect width="4" height="8" fill="#fff" opacity=".07"/></pattern></defs>{s}<rect y="{y0}" width="{w}" height="{y1 - y0}" fill="url(#w)"/>'

def page(svg, w, h, W, H, tilt, far, light, over=''):
    return f'''<body style="margin:0;background:#1a0c05"><div style="position:relative;width:{W}px;height:{H}px;overflow:hidden;perspective:{far}px;perspective-origin:50% -60%">
<div style="position:absolute;left:{(W-w)//2}px;bottom:0;width:{w}px;height:{h}px;transform-origin:50% 100%;transform:rotateX({tilt}deg)">{svg}</div><div style="position:absolute;inset:0;background:{light}"></div>{over}</div>'''

async def main():
    async with async_playwright() as p:
        b = await p.chromium.launch(executable_path='/usr/bin/google-chrome')
        async def shot(html, W, H, out):
            pg = await b.new_page(viewport={'width': W, 'height': H}); await pg.set_content(html)
            Image.open(io.BytesIO(await pg.screenshot())).convert('RGB').save(os.path.join(RES, out), quality=90); await pg.close()
        await shot(page(planks(5200, 2300, 250, ['#7c4826', '#85502b', '#74421f', '#8b5630'], 5, 7, None, cloth(5200, 1430, 2010)), 5200, 2300, 2400, 560, 66, 1500,
            'radial-gradient(ellipse 60% 120% at 92% 0%,#ff9d4a66,transparent),linear-gradient(#ffcf8f22,transparent 30%,#0e0502b0)'), 2400, 560, 'Beans/table.jpg')
        await shot(page(planks(4200, 760, 190, ['#8f6237', '#9a6c3e', '#855a31', '#a47647'], 8, 12, (80, 690)), 4200, 760, 2400, 290, 62, 1300,
            'linear-gradient(#fff2cc33,transparent 35%,#1a0c0480)', '<div style="position:absolute;inset:0 0 auto;height:26px;background:linear-gradient(#c99a5f,#9a6c3e 45%,#4a2b14)"></div><div style="position:absolute;inset:26px 0 auto;height:16px;background:linear-gradient(#1a0c04a0,transparent)"></div>'), 2400, 290, 'Fish/pier.jpg')
        await b.close()
asyncio.run(main())
