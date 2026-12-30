#!/usr/bin/env python3
"""Writes a campaign plan (Tools/sim/plans/campaign_<plan>.tsv) into the content file: enemy HP ("power") and ATK ("attack") of Chapters III to XI."""
import json, os, sys
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
P = 'Assets/Aetherweave/Content/default_content.json'
fit = {q[0]: q for q in (l.rstrip('\n').split('\t') for l in open('Tools/sim/plans/campaign_%s.tsv' % sys.argv[1])) if int(q[2]) > 2}
d = json.load(open(P, encoding='utf8')); done = set()
for lst in (d['stages'], d['secondFights']):
    for i, s in enumerate(lst):
        if s['id'] not in fit or not s.get('waves'): continue
        out = {}
        for k, v in s.items():
            if k == 'waves': out['power'], out['attack'] = float(fit[s['id']][3]), float(fit[s['id']][4])
            if k not in ('power', 'attack'): out[k] = v
        lst[i] = out; done.add(s['id'])
assert done == set(fit), set(fit) - done
open(P, 'w', encoding='utf8').write(json.dumps(d, indent=1, ensure_ascii=False))
print(len(done), 'fights set')
