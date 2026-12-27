#!/usr/bin/env python3
"""Writes a fit (Tools/sim/score.sh fit, fitevents) into the content file: each campaign and event fight's enemy HP ("power") and ATK ("attack")."""
import json, os
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
P = 'Assets/Aetherweave/Content/default_content.json'
fit = {q[1]: q for f in ('fit', 'fitevents') if os.path.exists('Tools/sim/out/score_%s.tsv' % f)
       for q in (l.rstrip('\n').split('\t') for l in open('Tools/sim/out/score_%s.tsv' % f)) if q[0] == 'F'}
d = json.load(open(P, encoding='utf8')); n = 0
for lst in [d['stages']] + [e['missions'] for e in d['events']]:
    for i, s in enumerate(lst):
        if s['id'] not in fit or not s.get('waves'): continue
        out = {}
        for k, v in s.items():
            if k == 'waves': out['power'] = round(float(fit[s['id']][4]), 2); out['attack'] = round(float(fit[s['id']][5]), 3)
            if k not in ('power', 'attack'): out[k] = v
        lst[i] = out; n += 1
open(P, 'w', encoding='utf8').write(json.dumps(d, indent=1, ensure_ascii=False))
print(n, 'fights set')
