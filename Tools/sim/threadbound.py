#!/usr/bin/env python3
"""Starlit Ascent's Threadbound teams (Kyle, 1 Jan 2027). Writes the shadows (th_<hero>, leaders thl_<hero>) and the 25 floors' one wave
each into the content. Up to four: the first two stand in front; five: the first three. * marks the leader (every fifth floor)."""
import json, os
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); P = 'Assets/Aetherweave/Content/default_content.json'
TEAMS = [
 ('First Threads', 'pip hector tezca_prince rowan'), ('The Gatekeepers', 'hector bram ollin renzo'), ('Light Fingers', 'griff finn breno jasper'), ('Out of the Reeds', 'finn bram reyn ozric'), ('The Arena', 'bram* griff finn cuica'),
 ('Night Market', 'ollin griff lanu jasper'), ('A House of Healing', 'hector bram rowan renzo'), ('The Signal Drums', 'bram finn tzayul toma'), ('Slow and Sure', 'thane pip reyn ozric'), ('The Card Table', 'marrek griff hildergrant* breno jasper'),
 ('The Long Wall', 'garrick brannoc hector tavi corin'), ("The Poisoner's Garden", 'ollin griff finn kesh lanu'), ('Crossed Blades', 'kael xico finn lumen kusi'), ('High Water', 'brannoc pizo finn marrek ishan'), ('Eclipse', 'ollin vesper* lumen noct kusi'),
 ('Feathers and Paint', 'tavi xico thane nilo tzayul'), ('The Forge Burns', 'garrick bram kael corin cuica'), ('The Masked Ball', 'caelum lucien marrek hildergrant lumen'), ('Deep Forest', 'thane lin xico elden reyn'), ('Iron and Oath', 'bartholomew durgan* lucien corin noct'),
 ('The Final Hour', 'ollin vesper pizo kemmet kesh'), ('The Lake Remembers', 'brannoc pizo ari aurelian ishan'), ('No Way Through', 'bartholomew durgan thane elden aurelian'), ('Sudden Storm', 'lin durgan caelum vesper noct'), ('The Sunfeather', 'bartholomew lin tezca* elden kemmet')]
LEAD_HP, LEAD_ATK = 1.8, 1.15
d = json.load(open(P, encoding='utf8')); CH = {c['id']: c for c in d['characters']}
d['enemies'] = [e for e in d['enemies'] if not e.get('threadbound')]; made = {}
def shadow(h, lead):
    k = ('thl_' if lead else 'th_') + h; c = CH[h]
    n0 = c['name'].split(); nm = ' '.join(n0[:2]) if n0[0] in ('Sir', 'Lord', 'The') else n0[0]
    made.setdefault(k, {'id': k, 'name': 'Threadbound ' + nm, 'element': c['element'], 'hpMul': LEAD_HP if lead else 1.0, 'atkMul': LEAD_ATK if lead else 1.0, 'defMul': 1.0, 'speed': 100, 'boss': lead, 'threadbound': True, 'tier': 8 if c['rarity'] == 5 else 6 if c['rarity'] == 4 else 4,
        'hero': h, 'trait': 'None', 'traitChance': 0, 'traitPower': 0, 'desc': 'Not ' + nm + ', but a shape the tower wove from his thread. He fights as ' + nm + ' fights.'}); return k
t = next(x for x in d['towers'] if x['id'] == 'starlit'); assert len(TEAMS) == len(t['floors'])
for i, (title, team) in enumerate(TEAMS):
    ids = [shadow(h.rstrip('*'), h.endswith('*')) for h in team.split()]; f = t['floors'][i]
    t['floors'][i] = dict([('title', title)] + [(k, v) for k, v in f.items() if k not in ('title', 'waves')][:3] + [('waves', [{'enemies': ids}])] + [(k, v) for k, v in f.items() if k not in ('title', 'waves')][3:])
t['subtitle'] = 'Your rising stars against the Threadbound'
t['desc'] = "The tower remembers every hero whose thread the Weaver has touched, and weaves their shadows to guard its floors. Only 3-star and 4-star heroes may climb."
d['enemies'] += [made[k] for k in sorted(made)]
missing = set(CH) - {h.rstrip('*') for _, x in TEAMS for h in x.split()}
open(P, 'w', encoding='utf8').write(json.dumps(d, indent=1, ensure_ascii=False)); print(len(made), 'shadows; not in any team:', missing)
# the fit (1 Jan): TOWER=starlit CAP=6 GOAL="8,75,11,70" score.sh fittowers, floors 10, 15, 18, 20, 22, 23 again with HPAT, then tower_apply.py fit
