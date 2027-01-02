#!/usr/bin/env python3
"""Stand-ins for Thirsty Garden, drawn from code with Chrome: the clay tiles and their channels, the water, springs, beds, lily pads, herbs and
a butterfly. Muse's pictures of the same names replace them.   python3 Tools/art/garden/stand_ins.py   (needs playwright and Google Chrome)
groove_<n> and water_<n>: n is the sum of 1 north, 2 east, 4 south, 8 west. The water is pale: the game gives it its colour."""
import asyncio, io, os, random
from math import cos, sin, pi
from PIL import Image
from playwright.async_api import async_playwright
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Aetherweave/Resources/Hearth/Garden')
D = '''<defs><filter id="g" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency=".035 .05" numOctaves="4" seed="3"/><feColorMatrix values="0 0 0 0 .12 0 0 0 0 .05 0 0 0 0 .02 0 0 0 1.5 -.62"/><feComposite in2="SourceGraphic" operator="in" result="n"/><feMerge><feMergeNode in="SourceGraphic"/><feMergeNode in="n"/></feMerge></filter>
<filter id="s" x="-.3" y="-.3" width="1.6" height="1.6"><feGaussianBlur stdDeviation="7"/></filter><linearGradient id="clay" x2="1" y2="1"><stop offset="0" stop-color="#e09a62"/><stop offset=".5" stop-color="#c5743f"/><stop offset="1" stop-color="#9c5128"/></linearGradient><linearGradient id="stone" x2="1" y2="1"><stop offset="0" stop-color="#b9b3a0"/><stop offset=".5" stop-color="#8f8a79"/><stop offset="1" stop-color="#625d50"/></linearGradient>
<radialGradient id="soil"><stop offset="0" stop-color="#6b4024"/><stop offset="1" stop-color="#3a1f10"/></radialGradient><radialGradient id="dry"><stop offset="0" stop-color="#c49a66"/><stop offset="1" stop-color="#8d6238"/></radialGradient><radialGradient id="leaf" cx=".38" cy=".32" r=".8"><stop offset="0" stop-color="#9ccb56"/><stop offset=".6" stop-color="#4f9440"/><stop offset="1" stop-color="#2a6232"/></radialGradient><radialGradient id="bronze" cx=".38" cy=".32" r=".8"><stop offset="0" stop-color="#e8b060"/><stop offset=".55" stop-color="#b8683a"/><stop offset="1" stop-color="#743020"/></radialGradient>
<linearGradient id="w1" x2="1" y2="1"><stop offset="0" stop-color="#ffb347"/><stop offset="1" stop-color="#e0562a"/></linearGradient></defs>'''
svg = lambda w, h, body: f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{D}{body}</svg>'
P = {}
def tile(fill, dark, light): return f'<g filter="url(#g)"><rect x="5" y="5" width="246" height="246" rx="26" fill="url(#{fill})" stroke="{dark}" stroke-width="7"/></g><path d="M20 232V40Q20 20 40 20H232" fill="none" stroke="{light}" stroke-width="7" stroke-linecap="round" opacity=".55"/><path d="M236 30V216Q236 236 216 236H30" fill="none" stroke="#000" stroke-width="8" stroke-linecap="round" opacity=".22"/>'
P['tile'] = svg(256, 256, tile('clay', '#4a220f', '#ffd9a8'))
P['stone'] = svg(256, 256, tile('stone', '#35322a', '#f2eeda') + '<path d="M20 214Q46 190 74 222Q92 240 70 240H34Q20 240 20 214ZM190 22Q206 46 236 40V34Q236 20 220 20Z" fill="#5f8a3c" opacity=".85"/><path d="M40 58l34 18 8 30M214 150l-28 22" fill="none" stroke="#35322a" stroke-width="5" opacity=".6"/>')
ends = [(128, -6), (262, 128), (128, 262), (-6, 128)]
def way(n): return ''.join(f'M128 128L{x} {y}' for i, (x, y) in enumerate(ends) if n >> i & 1)
for n in (m for m in range(3, 16) if bin(m).count('1') > 1):
    st = f'd="{way(n)}" fill="none" stroke-linecap="round" stroke-linejoin="round"'
    if bin(n).count('1') == 2 and n not in (5, 10):   # a bend, rounded
        a, b = [ends[i] for i in range(4) if n >> i & 1]; st = f'd="M{a[0]} {a[1]}Q128 128 {b[0]} {b[1]}" fill="none" stroke-linecap="round"'
    P[f'groove_{n}'] = svg(256, 256, f'<path {st} stroke="#ffdcae" stroke-width="102" opacity=".35"/><path {st} stroke="#43200f" stroke-width="94"/><path {st} stroke="#6d3b1e" stroke-width="76"/><path {st} stroke="#54290f" stroke-width="52"/>')
    P[f'water_{n}'] = svg(256, 256, f'<path {st} stroke="#c9d4d8" stroke-width="76"/><path {st} stroke="#f2f8fa" stroke-width="56"/><path {st} stroke="#fff" stroke-width="7" stroke-dasharray="34 46" opacity=".95" transform="translate(9 9)"/><path {st} stroke="#b4c4ca" stroke-width="5" stroke-dasharray="22 52" transform="translate(-13 -12)"/>')
def rim(kind):
    c = {'cool': '#2f8fa8', 'warm': '#d9662c', 'dry': '#7d8a4a'}[kind]; o = f'<circle cx="128" cy="134" r="112" opacity=".4" filter="url(#s)"/><g filter="url(#g)"><circle cx="128" cy="128" r="110" fill="url(#clay)" stroke="#4a220f" stroke-width="7"/></g>'
    for i in range(16):
        a = 2 * pi * i / 16; x, y = 128 + 95 * cos(a), 128 + 95 * sin(a); t = a * 180 / pi
        o += f'<g transform="translate({x:.1f} {y:.1f}) rotate({t:.1f})">' + (f'<circle r="8" fill="{c}"/>' if kind == 'cool' else f'<path d="M-10 -9L11 0L-10 9Z" fill="{c}"/>' if kind == 'warm' else f'<path d="M-9 0H9" stroke="{c}" stroke-width="7"/>') + '</g>'
    return o
LEAF = lambda x, y, r, s, c='#4f9440', e='#234d22': f'<path transform="translate({x} {y}) rotate({r}) scale({s})" d="M0 0C14 -14 16 -38 0 -56C-16 -38 -14 -14 0 0Z" fill="{c}" stroke="{e}" stroke-width="4"/>'
def trumpet(x, y, s): return f'<g transform="translate({x} {y}) scale({s})">' + ''.join(f'<ellipse transform="rotate({i * 72})" cx="0" cy="-21" rx="17" ry="21" fill="#4f8fe0" stroke="#1f3f8a" stroke-width="3.5"/>' for i in range(5)) + '<path d="M0 -30L6 -8L28 -9L10 5L17 26L0 13L-17 26L-10 5L-28 -9L-6 -8Z" fill="#bfe0ff"/><circle r="8" fill="#fff3b0" stroke="#c98a1c" stroke-width="2"/></g>'
def marigold(x, y, s): return f'<g transform="translate({x} {y}) scale({s})">' + ''.join(f'<ellipse transform="rotate({i * 36})" cx="0" cy="-26" rx="12" ry="14" fill="#f59a23" stroke="#a8480f" stroke-width="3"/>' for i in range(10)) + ''.join(f'<ellipse transform="rotate({i * 51 + 20})" cx="0" cy="-14" rx="9" ry="11" fill="#ffc23d" stroke="#c9660f" stroke-width="2.5"/>' for i in range(7)) + '<circle r="7" fill="#b8420f"/></g>'
SPOTS = [(128, 92, 1.05), (88, 118, .9), (168, 116, .92), (104, 166, .95), (156, 164, 1)]
CRACK = '<path d="M78 110l30 10 16 -18M124 176l8 -28 30 -6M86 160l22 -6M170 92l-14 20" fill="none" stroke="#5c3a1c" stroke-width="4" opacity=".8"/>'
for k, f in (('cool', trumpet), ('warm', marigold)):
    bud = '#8fa5c4' if k == 'cool' else '#d9a25e'
    P[f'bed_{k}'] = svg(256, 256, rim(k) + '<circle cx="128" cy="128" r="78" fill="url(#dry)" stroke="#4a220f" stroke-width="5"/>' + CRACK + ''.join(f'<path d="M{x} {y + 26}Q{x - 4} {y} {x + 14} {y + 2}" fill="none" stroke="#8f8a48" stroke-width="7" stroke-linecap="round"/><ellipse cx="{x + 19}" cy="{y + 9}" rx="9" ry="12" fill="{bud}" stroke="#5c4a2c" stroke-width="3"/>' for x, y, s in SPOTS))
    P[f'bed_{k}_wet'] = svg(256, 256, rim(k) + '<circle cx="128" cy="128" r="78" fill="url(#soil)" stroke="#2a1006" stroke-width="5"/>' + ''.join(LEAF(128 + 30 * cos(i), 128 + 30 * sin(i), i * 57.3 + 90, .95) for i in [j * 2 * pi / 9 for j in range(9)]) + ''.join(f(x, y, s) for x, y, s in SPOTS))
def cactus(c, e, extra): return svg(256, 256, rim('dry') + '<circle cx="128" cy="128" r="78" fill="url(#dry)" stroke="#4a220f" stroke-width="5"/>' + f'<g stroke="{e}" stroke-width="6" stroke-linejoin="round"><path d="M104 190V98Q104 60 128 60Q152 60 152 98V190Z" fill="{c}"/><path d="M106 150H84Q66 150 66 130V116Q66 104 76 104Q86 104 86 116V130H106Z" fill="{c}"/><path d="M150 138H172V112Q172 100 182 100Q192 100 192 112V138Q192 158 172 158H150Z" fill="{c}"/></g>' + ''.join(f'<path d="M{x} {y}l-6 -5M{x} {y}l6 -5" stroke="#f6eccb" stroke-width="3"/>' for x, y in [(116, 84), (140, 92), (116, 112), (140, 122), (116, 142), (140, 152), (116, 172), (76, 120), (182, 116), (176, 144)]) + extra)
P['cactus'] = cactus('#5f9a4c', '#2a5226', marigold(128, 62, .55).replace('#f59a23', '#e8588a').replace('#a8480f', '#8a1f48').replace('#ffc23d', '#ffa3bf').replace('#c9660f', '#b03a66'))
P['cactus_wet'] = cactus('#8fa05c', '#4f5a2c', '<path d="M116 100q5 6 10 0M132 100q5 6 10 0M120 124q9 -9 18 0" fill="none" stroke="#2a3316" stroke-width="5" stroke-linecap="round"/><path d="M158 70q12 16 0 22q-12 -6 0 -22ZM96 76q10 14 0 19q-10 -5 0 -19Z" fill="#7cc4e6" stroke="#245683" stroke-width="3"/>')
for k, a, b, c in (('cool', '#e4f6ff', '#4aa6d8', '#1f5f92'), ('warm', '#fff0c8', '#f0a03c', '#a8501a')):
    P[f'spring_{k}'] = svg(256, 256, f'<circle cx="128" cy="134" r="116" opacity=".4" filter="url(#s)"/><g filter="url(#g)"><path d="M128 12L180 24L222 58L244 110L240 164L210 212L160 240L100 242L48 214L16 166L12 108L36 56L78 24Z" fill="url(#stone)" stroke="#35322a" stroke-width="7" stroke-linejoin="round"/></g><path d="M78 24L92 60M36 56L66 78M12 108L50 116M16 166L54 158M48 214L74 186M100 242L108 206M160 240L152 206M210 212L184 186M240 164L204 156M244 110L206 112M222 58L190 80M180 24L164 58" stroke="#35322a" stroke-width="5" opacity=".7"/><circle cx="128" cy="130" r="78" fill="{b}" stroke="{c}" stroke-width="7"/><circle cx="128" cy="130" r="56" fill="none" stroke="{a}" stroke-width="6" opacity=".7"/><circle cx="128" cy="130" r="34" fill="none" stroke="{a}" stroke-width="6" opacity=".85"/><circle cx="128" cy="130" r="14" fill="{a}"/><path d="M80 100q14 -24 38 -28" fill="none" stroke="#fff" stroke-width="8" stroke-linecap="round" opacity=".8"/>')
def pad(fill, edge, r, cx, cy, turn, vein):
    a0 = 12 * pi / 180; x0, y0, x1, y1 = cx + r * cos(a0), cy + r * sin(a0), cx + r * cos(-a0), cy + r * sin(-a0)
    return f'<g transform="rotate({turn} {cx} {cy})"><path d="M{cx} {cy}L{x0:.1f} {y0:.1f}A{r} {r} 0 1 1 {x1:.1f} {y1:.1f}Z" fill="url(#{fill})" stroke="{edge}" stroke-width="6" stroke-linejoin="round"/>' + ''.join(f'<path d="M{cx} {cy}L{cx + r * .82 * cos(t):.1f} {cy + r * .82 * sin(t):.1f}" stroke="{vein}" stroke-width="4" opacity=".7"/>' for t in [pi * 2 * i / 9 for i in range(1, 9)]) + '</g>'
SH = '<ellipse cx="128" cy="140" rx="112" ry="108" fill="#04211f" opacity=".45" filter="url(#s)"/>'
LILY = lambda x, y, s: f'<g transform="translate({x} {y}) scale({s})">' + ''.join(f'<path transform="rotate({i * 45})" d="M0 0C13 -12 12 -34 0 -46C-12 -34 -13 -12 0 0Z" fill="#ffd3e2" stroke="#b04a76" stroke-width="3.5"/>' for i in range(8)) + ''.join(f'<path transform="rotate({i * 60 + 20})" d="M0 0C9 -8 8 -22 0 -30C-8 -22 -9 -8 0 0Z" fill="#fff" stroke="#d07a9c" stroke-width="2.5"/>' for i in range(6)) + '<circle r="8" fill="#ffcf4a"/></g>'
P['pad'] = svg(256, 256, SH + pad('leaf', '#1f4d27', 102, 128, 128, 40, '#c4e27e'))
P['pad_big'] = svg(256, 256, SH + pad('leaf', '#1f4d27', 92, 146, 146, 150, '#7cb050') + pad('leaf', '#1f4d27', 96, 116, 114, -60, '#d4f08e') + LILY(190, 186, .8))
P['pad_drift'] = svg(256, 256, SH + pad('bronze', '#4f1c12', 98, 128, 128, -110, '#ffdf9a') + '<circle cx="128" cy="128" r="80" fill="none" stroke="#ffdf9a" stroke-width="5" opacity=".6" stroke-dasharray="26 18"/>')
P['wake'] = svg(128, 128, '<g fill="none" stroke="#eafff6" stroke-linecap="round" stroke-linejoin="round"><path d="M44 34L78 64L44 94" stroke-width="15"/><path d="M14 44L36 64L14 84" stroke-width="10" opacity=".7"/></g>')
H1 = f'<path d="M64 120C62 90 64 60 64 24" stroke="#3b6b2c" stroke-width="7" fill="none" stroke-linecap="round"/>'
P['herb_1'] = svg(128, 128, H1 + ''.join(LEAF(64, y, r, .62, '#7cc04a') for y, r in ((100, 62), (100, -62), (78, 54), (78, -54), (56, 44), (56, -44), (36, 0))))
P['herb_2'] = svg(128, 128, H1 + LEAF(64, 104, 70, .6) + LEAF(64, 104, -70, .6) + ''.join(f'<circle cx="{64 + 17 * (i % 3 - 1) * (1 - .22 * (i // 3))}" cy="{78 - 17 * (i // 3)}" r="11" fill="#9a6be0" stroke="#4a2a8a" stroke-width="3.5"/>' for i in range(9)) + '<circle cx="64" cy="24" r="10" fill="#b48cf0" stroke="#4a2a8a" stroke-width="3.5"/>')
P['herb_3'] = svg(128, 128, H1 + LEAF(64, 100, 58, .75) + LEAF(64, 100, -58, .75) + f'<g transform="translate(64 42)">' + ''.join(f'<ellipse transform="rotate({i * 45})" cx="0" cy="-22" rx="9" ry="15" fill="#fffaf0" stroke="#a8905c" stroke-width="3"/>' for i in range(8)) + '<circle r="12" fill="#ffc23d" stroke="#b8741a" stroke-width="3.5"/></g>')
P['wing'] = svg(96, 128, '<path d="M4 64C14 20 54 2 80 16C98 34 72 62 8 66Z" fill="url(#w1)" stroke="#4a1c0c" stroke-width="6" stroke-linejoin="round"/><path d="M6 66C50 66 74 82 64 106C50 126 16 104 4 68Z" fill="url(#w1)" stroke="#4a1c0c" stroke-width="6" stroke-linejoin="round"/><circle cx="66" cy="30" r="7" fill="#fff3c4"/><circle cx="48" cy="96" r="6" fill="#fff3c4"/>')
random.seed(4); reeds = ''
for i in range(26):
    x = 10 + i * 9.6 + random.random() * 6; h = 50 + random.random() * 70; b = random.random() * 24 - 12; reeds += f'<path d="M{x:.0f} 168Q{x:.0f} {168 - h * .6:.0f} {x + b:.0f} {168 - h:.0f}" fill="none" stroke="{random.choice(["#4f8a3c", "#6fa84a", "#3b6b30"])}" stroke-width="7" stroke-linecap="round"/>'
P['reeds'] = svg(256, 170, reeds)
WATER = '''<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="640"><defs><radialGradient id="a" cx=".45" cy=".4" r=".8"><stop offset="0" stop-color="#2f9a94"/><stop offset=".6" stop-color="#1b6a72"/><stop offset="1" stop-color="#0f4350"/></radialGradient><filter id="r" x="0" y="0" width="1" height="1"><feTurbulence type="turbulence" baseFrequency=".006 .028" numOctaves="3" seed="9"/><feColorMatrix values="0 0 0 0 .75 0 0 0 0 1 0 0 0 0 .92 3.2 0 0 0 -.62"/></filter><filter id="d" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency=".005 .012" numOctaves="3" seed="2"/><feColorMatrix values="0 0 0 0 0 0 0 0 0 .12 0 0 0 0 .16 0 1.6 0 0 -.62"/></filter></defs><rect width="1024" height="640" fill="url(#a)"/><rect width="1024" height="640" filter="url(#d)"/><rect width="1024" height="640" filter="url(#r)" opacity=".17"/></svg>'''
async def main():
    os.makedirs(OUT, exist_ok=True)
    async with async_playwright() as p:
        b = await p.chromium.launch(executable_path='/usr/bin/google-chrome'); pg = await b.new_page(viewport={'width': 1024, 'height': 640})
        for name, s in P.items():
            w, h = (int(s.split(k + '="')[1].split('"')[0]) for k in ('width', 'height')); await pg.set_content('<body style="margin:0">' + s); Image.open(io.BytesIO(await pg.screenshot(omit_background=True, clip=dict(x=0, y=0, width=w, height=h)))).save(os.path.join(OUT, name + '.png'), optimize=True)
        await pg.set_content('<body style="margin:0">' + WATER); Image.open(io.BytesIO(await pg.screenshot())).convert('RGB').save(os.path.join(OUT, 'pond.jpg'), quality=88); await b.close()
asyncio.run(main())
