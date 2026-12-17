import asyncio,sys,glob,os
from playwright.async_api import async_playwright
async def main(files,w,h,transparent):
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path='/usr/bin/google-chrome',args=['--no-sandbox'])
        pg=await b.new_page(viewport={'width':w,'height':h})
        for f in files:
            svg=open(f).read()
            await pg.set_content(f'<html><body style="margin:0;background:transparent">{svg}</body></html>')
            await pg.screenshot(path=f.replace('.svg','.png').replace('svg_',''),omit_background=transparent,clip={'x':0,'y':0,'width':w,'height':h})
        await b.close()
w,h,t=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3]=='t'
asyncio.run(main(sys.argv[4:],w,h,t))
