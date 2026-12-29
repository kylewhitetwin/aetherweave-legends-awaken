#!/usr/bin/env python3
"""Phone check: buttons under 100 units tall (about 6.4 mm on a 6.5 inch phone) and text asked for under 16 points.
Counts them per file and fails when a file has MORE than phone_check.json remembers, so new screens can't slip through.
  python3 Tools/phone_check.py          check
  python3 Tools/phone_check.py -l FILE  list a file's offenders
  python3 Tools/phone_check.py -u       remember the current counts (only after making a screen better)
"""
import glob, json, os, re, sys
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BASE = os.path.join(ROOT, 'Tools/phone_check.json')
MIN_BTN, MIN_TEXT = 100, 16
NUM = r'(-?[\d.]+)f?'

def offenders(path):
    src = open(path, encoding='utf-8-sig').read().split('\n'); out = []; made = {}; rows = set()   # rows: a popup's button rows, which UI.Size makes thumb-tall
    for i, l in enumerate(src, 1):
        m = re.search(r'\b(\w+)\s*=\s*(?:GameRoot\.)?ButtonRow\(', l)
        if m: rows.add(m[1])
        elif re.search(r'\b(\w+)\s*=\s*UI\.Node\(', l): rows.discard(re.search(r'\b(\w+)\s*=\s*UI\.Node\(', l)[1])
        p = re.search(r'UI\.Button\((\w+)', l)
        if p and p[1] in rows: continue
        m = re.search(r'UI\.Size\(UI\.Button\(.*,\s*' + NUM + r',\s*' + NUM + r'\);', l)
        if m and 0 < float(m[2]) < MIN_BTN: out.append((i, 'button', m[2]))
        m = re.search(r'\b(\w+)\s*=\s*UI\.Button\(', l)
        if m: made[m[1]] = i
        for v, at in list(made.items()):
            if i - at > 12: del made[v]; continue
            h = None
            if re.search(r'UI\.Place\((\(RectTransform\)\s*)?' + v + r'\b', l):
                h = re.search(r'new Vector2\([^()]*,\s*' + NUM + r'\)\s*\)\s*;', l)
            elif re.search(r'UI\.Size\(' + v + r'\b', l):
                h = re.search(r'UI\.Size\(' + v + r'\b[^;]*?,\s*' + NUM + r'\)\s*;', l)
            if h:
                if 0 < float(h[1]) < MIN_BTN: out.append((i, 'button', h[1]))
                del made[v]
        for m in re.finditer(r'UI\.Text\([^;]*?,\s*(\d+),\s*(?:UI\.|new Color|Color)', l):
            if int(m[1]) < MIN_TEXT: out.append((i, 'text', m[1]))
    return out

files = sorted(glob.glob(ROOT + '/Assets/Aetherweave/Scripts/Runtime/**/*.cs', recursive=True))
now = {}
for f in files:
    o = offenders(f)
    if o: now[os.path.basename(f)] = [sum(k == 'button' for _, k, _ in o), sum(k == 'text' for _, k, _ in o)]
if '-l' in sys.argv:
    for f in files:
        if os.path.basename(f) == sys.argv[-1]: [print(*o) for o in offenders(f)]
    sys.exit()
if '-u' in sys.argv: json.dump(now, open(BASE, 'w'), indent=1, sort_keys=True); print('remembered', len(now), 'files')
old = json.load(open(BASE)); bad = 0
for f, (b, t) in now.items():
    ob, ot = old.get(f, [0, 0])
    if b > ob or t > ot: bad += 1; print(f'FAIL phone check: {f} has {b} small buttons (was {ob}) and {t} small texts (was {ot})')
print(f"phone check: {sum(v[0] for v in now.values())} small buttons, {sum(v[1] for v in now.values())} small texts left to do" + ('' if bad else ', none new'))
# a drawn surface (MaskableGraphic) without a CanvasRenderer is invisible in Unity, with no error: the 2D battle's figures on 27 Dec, the river on 28 Dec
for f in glob.glob(os.path.join(ROOT, 'Assets/Aetherweave/Scripts/Runtime/**/*.cs'), recursive=True):
    src = open(f, encoding='utf-8-sig').read()
    for m in re.finditer(r'class (\w+)\s*:\s*(?:MaskableGraphic|Graphic)\b', src):
        if 'RequireComponent(typeof(CanvasRenderer))' not in src[max(0, m.start() - 260):m.start()]:
            bad = True; print('%s: %s needs [RequireComponent(typeof(CanvasRenderer))], or Unity draws nothing' % (os.path.basename(f), m[1]))
sys.exit(1 if bad else 0)
