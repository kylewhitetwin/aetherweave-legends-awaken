"""The stand-in fish and seaside for the Hearth's fishing, drawn by the mockup's own code (mockup.html, Kyle liked it 1 Jan 2027) until
Muse's paintings arrive. Needs playwright. Writes Resources/Hearth/Fish/<id>.png and Resources/Hearth/bg_seaside*.jpg."""
import base64, io, os
from PIL import Image
from playwright.sync_api import sync_playwright
here = os.path.dirname(os.path.abspath(__file__)); res = os.path.join(here, '../../../Assets/Aetherweave/Resources')
html = open(os.path.join(here, 'mockup.html')).read()
html = html.replace("fit();fresh();let last", "window.M={FISH,portrait,seaside,g,cv,set(p,t){place=p;time=t}};\nfit();fresh();let last")
html = html.replace("requestAnimationFrame(loop)}", "}").replace("isle(.36", "if(!window.noPalm)isle(.36", 1)
with sync_playwright() as p:
    page = p.chromium.launch().new_page(viewport=dict(width=1920, height=1080))
    page.route('**/*', lambda r: r.abort()); page.set_content(html, wait_until='domcontentloaded'); page.wait_for_timeout(500)
    for i, k in enumerate(page.evaluate('M.FISH.map(f=>f.id)')):
        d = page.evaluate("i=>{const c=document.createElement('canvas');c.width=1400;c.height=1000;const k={...M.FISH[i],glow:undefined};M.portrait(c,k);return c.toDataURL()}", i)
        im = Image.open(io.BytesIO(base64.b64decode(d.split(',')[1]))).convert('RGBA'); im = im.crop(im.getbbox()); im.thumbnail((512, 512), 3)
        im.save(os.path.join(res, 'Hearth/Fish', k + '.png')); print(k, im.size)
    for t, n in (('day', ''), ('dusk', '_dusk')):
        d = page.evaluate("t=>{M.set('sea',t);M.seaside(3);return M.cv.toDataURL('image/jpeg',.9)}", t)
        open(os.path.join(res, 'Hearth/bg_seaside%s.jpg' % n), 'wb').write(base64.b64decode(d.split(',')[1]))
