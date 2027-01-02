#!/usr/bin/env python3
"""The towers and the Depths (owner, 27 Dec: "the whole game now", "a real climb").

  python3 Tools/sim/tower_apply.py levels   sets every floor's level from the schedule below
  python3 Tools/sim/tower_apply.py fit      writes Tools/sim/out/score_fittowers.tsv (score.sh fittowers) into the floors' power and attack

Levels: the first floor sits at the level a player has when the tower opens; floor 16 (Depths floor 6) at the Act 1 cap
of 60; the floors above climb to 100 and wait for the Act 2 cap."""
import json, os, sys
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
P = 'Assets/Aetherweave/Content/default_content.json'

def ramp(n, a, b, split, c, top=100):
    """n floors: the first split run a..b, the rest c..top."""
    out = []
    for i in range(n):
        if i < split: out.append(round(a + (b - a) * i / (split - 1)))
        else: out.append(round(c + (top - c) * (i - split) / max(1, n - split - 1)))
    return out

LEVELS = {
    'prism':   ramp(25, 10, 60, 16, 64),   # opens at 3-3 (level 9)
    'depths':  ramp(10, 12, 60, 6, 70),    # opens at 3-6 (level 10)
}

def save(d): open(P, 'w', encoding='utf8').write(json.dumps(d, indent=1, ensure_ascii=False))

def with_after(f, key, vals):
    """the floor's keys in order, with power and attack right after level"""
    out = {}
    for k, v in f.items():
        if k in ('power', 'attack'): continue
        out[k] = v
        if k == key: out.update(vals)
    return out

d = json.load(open(P, encoding='utf8'))
what = sys.argv[1] if len(sys.argv) > 1 else ''
if what == 'levels':
    for t in d['towers']:
        if t['id'] not in LEVELS: continue   # starlit: threadbound.py
        for f, lv in zip(t['floors'], LEVELS[t['id']]): f['level'] = lv
    for f, lv in zip(d['dungeon']['floors'], LEVELS['depths']): f['level'] = lv
    save(d); print({k: v for k, v in LEVELS.items()})
elif what == 'fit':
    fit = {q[1]: q for q in (l.rstrip('\n').split('\t') for l in open('Tools/sim/out/score_fittowers.tsv')) if q[0] == 'F'}
    n = 0
    for t in d['towers']:
        for i, f in enumerate(t['floors']):
            k = '%s %d' % (t['id'], i + 1)
            if k in fit: t['floors'][i] = with_after(f, 'level', {'power': round(float(fit[k][4]), 2), 'attack': round(float(fit[k][5]), 3)}); n += 1
    for i, f in enumerate(d['dungeon']['floors']):
        k = 'depths %d' % (i + 1)
        if k in fit: d['dungeon']['floors'][i] = with_after(f, 'level', {'power': round(float(fit[k][4]), 2), 'attack': round(float(fit[k][5]), 3)}); n += 1
    save(d); print(n, 'floors set')
else:
    print(__doc__)
