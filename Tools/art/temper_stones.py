"""Draws the three Temper Stones (Resources/Rail/temper_3, _4, _5): a cut whetstone with an ember vein. Stand-ins until painted ones
come (Kyle, 28 Dec); a painted file of the same name simply replaces them. Needs Playwright and Chrome."""
import uuid
from playwright.sync_api import sync_playwright
OUT = 'Assets/Aetherweave/Resources/Rail/'
C = {3: ('#8a4a22', '#d98b52', '#5c2f14'), 4: ('#8b94a6', '#e6ecf6', '#5b6474'), 5: ('#b07d1c', '#ffdc78', '#7a5310')}
V = 'M30 60 L42 54 L46 66 L56 58 L62 68 L74 50'
meta = open(OUT + 'icon_codex.png.meta', newline='').read()
with sync_playwright() as p:
    b = p.chromium.launch(executable_path='/usr/bin/google-chrome', args=['--no-sandbox'])
    pg = b.new_page(viewport={'width': 256, 'height': 256})
    for n, (a, l, d) in C.items():
        pg.set_content(f'''<body style="margin:0;background:transparent"><svg width="256" height="256" viewBox="10 4 86 92"><polygon points="22,38 46,14 80,24 86,58 58,88 20,72" fill="{a}" stroke="#1b120a" stroke-width="5" stroke-linejoin="round"/>
<polygon points="22,38 46,14 80,24 54,42" fill="{l}"/><polygon points="80,24 86,58 58,88 54,42" fill="{d}"/><path d="M22 38 L54 42 L80 24 M54 42 L58 88" stroke="#fff" stroke-opacity=".35" stroke-width="1.5" fill="none"/>
<path d="{V}" stroke="#ff8a2a" stroke-width="5.5" fill="none" stroke-linejoin="round" stroke-linecap="round"/><path d="{V}" stroke="#ffe39a" stroke-width="2" fill="none" stroke-linejoin="round"/></svg>''')
        pg.screenshot(path=f'{OUT}temper_{n}.png', omit_background=True)
        g = uuid.uuid5(uuid.NAMESPACE_URL, f'sunweaver/temper_{n}').hex
        open(f'{OUT}temper_{n}.png.meta', 'w', newline='').write(meta.replace('50a0b0e9a9354f2fa591d4d8b696d277', g))
