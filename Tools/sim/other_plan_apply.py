#!/usr/bin/env python3
"""Writes Tools/sim/plans/other_fit.tsv (other_plan.sh fit) into the content file: enemy HP ("power") and ATK ("attack") of the events, towers, Depths and banner trial."""
import json, os
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
P = 'Assets/Aetherweave/Content/default_content.json'
fit = {q[0]: (float(q[3]), float(q[4])) for q in (l.rstrip('\n').split('\t') for l in open('Tools/sim/plans/other_fit.tsv'))}
d = json.load(open(P, encoding='utf8')); done = set()
def put(key, lst, i):
    if key not in fit: return
    lst[i]['power'], lst[i]['attack'] = fit[key]; done.add(key)   # every one of them already has both, so the order of the keys stays
for t in d['towers']:
    for i in range(len(t['floors'])): put('%s %d' % (t['id'], i + 1), t['floors'], i)
for i in range(len(d['dungeon']['floors'])): put('depths %d' % (i + 1), d['dungeon']['floors'], i)
for i, s in enumerate(d['stages']):
    if s['id'] == 'trial': put('trial', d['stages'], i)
for n, e in enumerate(d['events']):
    for i, m in enumerate(e['missions']):
        if m.get('waves'): put(('' if n == 0 else e['id'] + ':') + m['id'], e['missions'], i)
assert done == set(fit), set(fit) - done
open(P, 'w', encoding='utf8').write(json.dumps(d, indent=1, ensure_ascii=False))
print(len(done), 'fights set')
