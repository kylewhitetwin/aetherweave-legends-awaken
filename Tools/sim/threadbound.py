#!/usr/bin/env python3
"""The Threadbound teams of both towers (Kyle, 1 Jan 2027): Starlit Ascent's 100 floors and Prism Spire's 50. Writes the shadows (th_<hero>, leaders thl_<hero>) and the floors' one wave
each into the content. Up to four: the first two stand in front; five: the first three. * marks the leader (every fifth floor)."""
import json, os
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); P = 'Assets/Aetherweave/Content/default_content.json'
# floor: title, team (front first, * the leader), formation: S Shield Wall (three in front), A Arrow Line (two). Every fourth floor but the first
# is one of the 25 teams Kyle approved first ("I like how it is"); the others came when he asked for 100 floors.
TEAMS = [l.split(' | ') for l in """
First Threads | pip hector tezca_prince rowan | A
Market Morning | pip bram renzo jasper | A
Songs by the Fire | hector pip cuica tzayul | A
The Young Guard | pip tezca_prince ollin reyn | S
The Fledgling | pip* hector rowan toma | A
Poison in the Reeds | finn griff ozric lanu | A
Two Fists | bram finn hector rowan | S
The Gatekeepers | hector bram ollin renzo | S
Masks and Mischief | ollin pip breno jasper | A
The Laughing Freeman | griff* bram cuica ozric | A
Forest Edge | hector pip rowan reyn | A
Light Fingers | griff finn breno jasper | A
Rain Coming | finn hector reyn tzayul | A
The Long Lunch | ollin bram renzo rowan | A
The Guest Loft | ollin* griff lanu renzo | A
Out of the Reeds | finn bram reyn ozric | A
Hot Coals | bram griff tezca_prince cuica | S
Quiet Feet | pip finn lanu jasper | A
Drums at Dusk | hector griff tzayul toma | A
The Arena | bram* griff finn cuica | S
Ash and Petals | kael bram corin cuica | A
The Golden Lake | brannoc finn ishan renzo | A
Palace Alarm | tavi hector tzayul lumen | A
Night Market | ollin griff lanu jasper | A
The Ashen Duelist | kael* garrick corin kesh | A
Scorpion Road | xico griff kesh ozric | A
Paint and Poison | finn ollin nilo lanu | A
A House of Healing | hector bram rowan renzo | A
The Smuggler's Crew | marrek finn pizo ishan | S
The Forge Warden | garrick* hector bram corin | S
Choir Practice | lucien kael noct lumen | A
The Signal Drums | bram finn tzayul toma | A
The Runners | tavi pip kusi jasper | A
War Band | xico bram griff tzayul | S
The Oakwarden | thane* pip rowan reyn | A
Slow and Sure | thane pip reyn ozric | A
Sun at Their Backs | tavi tezca_prince renzo kesh toma | A
Deep Water | brannoc marrek pizo ishan renzo | S
Thieves' Supper | griff ollin breno jasper marrek | A
The Card Table | marrek griff hildergrant* breno jasper | S
Thorn Hedge | thane xico pip nilo rowan | S
Slow Poison | brannoc griff kesh ozric lanu | A
Bells of the West Gate | hector lucien tavi toma kusi | S
The Long Wall | garrick brannoc hector tavi corin | S
Knight of the White Rose | lucien* tavi kael lumen corin | S
Undertow | pizo finn marrek ishan breno | S
Fever Dream | ollin xico noct lanu cuica | A
The Poisoner's Garden | ollin griff finn kesh lanu | S
Borrowed Time | garrick kael reyn ishan ozric | A
The Vengeful Paladin | bartholomew* lucien hector kusi kesh | S
Harvest | thane pip nilo tzayul renzo | A
Crossed Blades | kael xico finn lumen kusi | S
Storm Drums | xico bram griff noct tzayul | S
Silver Tongues | lucien marrek kael lumen cuica | S
The Midnight Choir | noct* ollin lumen lanu kusi | A
High Water | brannoc pizo finn marrek ishan | S
Hold the Bridge | garrick thane brannoc corin toma | S
Quick Knives | tavi pizo finn jasper kesh | S
The Long Road | xico hector reyn kusi nilo | A
Eclipse | ollin vesper* lumen noct kusi | A
Riverdrum | ari pizo brannoc ishan renzo | S
Flowers of War | xico lin thane rowan tzayul | S
Smoke | griff vesper kesh lanu breno | A
Feathers and Paint | tavi xico thane nilo tzayul | S
Keeper of the Golden Lake | brannoc* ari marrek aurelian ishan | S
Loaded Dice | durgan marrek hildergrant breno jasper | A
Old Wisdom | thane bartholomew elden ozric reyn | A
The Forge Burns | garrick bram kael corin cuica | S
All the World Watching | caelum kael cuica lumen nilo | A
The Sage | elden* thane xico lin rowan | S
Tooth and Claw | durgan xico bram finn pizo | S
The Masked Ball | caelum lucien marrek hildergrant lumen | A
The Vigil | bartholomew lucien tavi toma renzo | S
Blood Moon | vesper caelum noct lanu kusi | A
The Charmer | caelum* lucien marrek lumen cuica | S
Deep Forest | thane lin xico elden reyn | S
Tidewall | brannoc hector marrek aurelian ishan | S
Cinders | garrick durgan kael corin hildergrant | S
Last Light | bartholomew tavi kemmet kesh renzo | A
Iron and Oath | bartholomew durgan* lucien corin noct | S
No Shore in Sight | pizo brannoc marrek aurelian kemmet | S
Cloud Forest | lin xico thane elden nilo | S
Nine Lives | caelum vesper noct lumen hildergrant | A
The Final Hour | ollin pizo vesper kemmet kesh | A
The Great Canoe | ari* brannoc marrek ishan kusi | S
The Hunt | lin durgan xico reyn kesh | S
Iron Choir | bartholomew garrick noct lumen corin | A
The Lake Remembers | brannoc pizo ari aurelian ishan | A
Every Debt Paid | durgan vesper griff hildergrant marrek | S
Prince of the Fallen Court | aurelian* lucien brannoc kemmet ari | S
Dawn Patrol | tavi lucien bartholomew kusi kesh | S
No Way Through | bartholomew durgan thane elden aurelian | S
Eclipse Season | vesper caelum lanu noct kemmet | A
Thunder in the Canopy | lin pizo ari elden ishan | S
Judge of the Final Hour | kemmet* bartholomew vesper elden hildergrant | S
Sudden Storm | lin durgan caelum vesper noct | S
Embers Never Sleep | durgan garrick bram hildergrant cuica | S
The Weaver's Favorites | bartholomew lin caelum aurelian vesper | S
The Last Stair | durgan bartholomew ari elden kemmet | S
The Sunfeather | bartholomew lin tezca* elden kemmet | S
""".strip().split('\n')]; assert len(TEAMS) == 100 and len({frozenset(x[1].replace('*', '').split()) for x in TEAMS}) == 100 and len({x[0] for x in TEAMS}) == 100
LEAD_HP, LEAD_ATK = 1.8, 1.15
d = json.load(open(P, encoding='utf8')); CH = {c['id']: c for c in d['characters']}
d['enemies'] = [e for e in d['enemies'] if not e.get('threadbound')]; made = {}
def shadow(h, lead):
    k = ('thl_' if lead else 'th_') + h; c = CH[h]
    n0 = c['name'].split(); nm = ' '.join(n0[:2]) if n0[0] in ('Sir', 'Lord', 'The') else n0[0]
    made.setdefault(k, {'id': k, 'name': 'Threadbound ' + nm, 'element': c['element'], 'hpMul': LEAD_HP if lead else 1.0, 'atkMul': LEAD_ATK if lead else 1.0, 'defMul': 1.0, 'speed': 100, 'boss': lead, 'threadbound': True, 'tier': 8 if c['rarity'] == 5 else 6 if c['rarity'] == 4 else 4,
        'hero': h, 'trait': 'None', 'traitChance': 0, 'traitPower': 0, 'desc': 'Not ' + nm + ', but a shape the tower wove from his thread. He fights as ' + nm + ' fights.'}); return k
t = next(x for x in d['towers'] if x['id'] == 'starlit'); old = {f.get('title'): f for f in t['floors']}; floors = []
def prizes(n):
    """First clears over the whole climb: about 980 gems, 15 tickets, 56 Silver and 80 Bronze Totems (the 25 floors had 500, 7, 40 and 63)."""
    boss, big = n % 5 == 0, n % 10 == 0; r = [('SkillScroll', 1 + n // 25 + boss), ('Gold', 150 + 3 * n)]
    if boss: r += [('ElderTome', 1 + n // 25 + (5 if n == 100 else 0)), ('Gems', 200 if n == 100 else 60 if big else 24), ('Totem3', 4), ('Totem4', 2 if n <= 40 else 3 if n <= 80 else 4)]
    if big: r.append(('SummonTicket', 5 if n == 100 else 2 if n in (50, 75) else 1))
    return [{'kind': k, 'amount': a} for k, a in r]
for i, (title, team, form) in enumerate(TEAMS):
    n = i + 1; ids = [shadow(h.rstrip('*'), h.endswith('*')) for h in team.split()]; boss = n % 5 == 0; assert boss == ('*' in team) and '*' not in team.split()[3 if form == 'S' else 2:].__str__(), title
    for h in team.replace('*', '').split(): assert h in CH, h
    o = old.get(title, {}); sec = i // 20   # moves rise one level every ten floors; a boost opens every twenty from floor 41, and a leader has the next one ten floors early
    floors.append({'title': title, 'formation': 'ShieldWall' if form == 'S' else 'ArrowLine', 'moves': 1 + i // 10, 'boosts': max(0, sec - 1), 'leaderBoosts': min(3, max(0, sec - 1) + (1 if 0 < sec < 4 and i % 20 >= 9 else 0)),
        'level': round(6 + 54 * i / 63) if n <= 64 else min(100, round(61 + 39 * (n - 65) / 27)), 'power': o.get('power', 2.0), 'attack': o.get('attack', 2.0), 'waves': [{'enemies': ids}], 'rewards': prizes(n)})
t['floors'] = floors; tot = {}
for f in floors:
    for r in f['rewards']: tot[r['kind']] = tot.get(r['kind'], 0) + r['amount']
print(tot)
t['subtitle'] = 'Your rising stars against the Threadbound'
t['desc'] = "The tower remembers every hero whose thread the Weaver has touched, and weaves their shadows to guard its floors. Only 3-star and 4-star heroes may climb."
# ---------------- Prism Spire (Kyle, 1 Jan: "each tower is the same, just the teams are different"; it is there to spread out the levelling):
# 50 floors, each open to one element only, and its Threadbound are of that element too. Every five floors use all five once; the leader's
# element turns as well. Floor n has the level, moves, boosts and win chance of Starlit's floor 2n, so how far he gets in each can be compared. Ten teams for each element, lowest first.
CYC = ['ember', 'tide', 'verdant', 'solar', 'arcane']
PRISM = {k: [l.split(' | ') for l in v.strip().split('\n')] for k, v in {
'ember': """
Dealer's Fire | bram hildergrant* griff cuica | A
Warm Hands | garrick bram corin cuica | A
Sparks Fly | kael griff corin cuica | A
Hammer and Blade | garrick kael bram corin | S
Burning the Candle | bram kael griff corin cuica | S
The Berserker | durgan* garrick griff corin cuica | S
Smoke in the Yard | garrick kael griff hildergrant corin | S
No Water Left | durgan bram kael hildergrant cuica | S
White Heat | garrick durgan kael corin cuica | S
Everything to Ash | garrick durgan griff hildergrant corin | S""",
'tide': """
Shallow Water | hector finn ishan marrek | A
The River Captain | ari* hector pizo ishan | S
Reef and Rope | brannoc finn marrek ishan | S
The Catch | hector pizo finn ishan | S
Harbor Watch | brannoc hector pizo marrek ishan | S
Full Sail | finn pizo marrek ari ishan | S
The Fallen Court | aurelian* brannoc finn pizo ishan | S
Against the Current | hector finn marrek ari aurelian | S
Spring Flood | brannoc pizo marrek ari ishan | S
The Deep End | brannoc pizo finn ari aurelian | S""",
'verdant': """
Green Shoots | pip breno reyn rowan | A
Sunday on the Wall | xico pip tzayul rowan | A
The Cloud Sword | lin* pip nilo tzayul | A
Roots and Ropes | thane xico breno reyn | A
Glade Song | thane pip nilo tzayul rowan | A
Briar Patch | xico thane pip breno rowan | S
High Canopy | lin xico nilo reyn tzayul | A
The Old Owl's Lesson | elden* thane lin pip reyn | S
Overgrown | thane xico lin nilo rowan | S
Heart of the Forest | thane lin xico nilo elden | S""",
'solar': """
Before Breakfast | tezca_prince tavi toma renzo | A
Noon Guard | lucien tavi kesh toma | A
Hot Sand | lucien tezca_prince kesh renzo | A
The Briar Oath | bartholomew* tavi kesh toma | A
Long Shadows | lucien tavi kesh toma renzo | A
Festival Morning | bartholomew tezca_prince tavi kesh renzo | S
Shields in the Sun | bartholomew lucien tavi toma kesh | S
Golden Feathers | lucien tavi tezca kesh renzo | S
The Risen Sun | tezca* bartholomew tavi toma renzo | S
High Noon | bartholomew lucien tavi tezca kesh | S""",
'arcane': """
Whispers | ollin jasper ozric lumen | A
Moth Hour | ollin noct lanu kusi | A
Sleight of Hand | ollin lanu jasper lumen | A
Swamp Lullaby | noct ollin ozric kusi | A
A Smile First | caelum* ollin jasper lumen kusi | A
Without a Moon | ollin vesper noct lumen ozric | A
Encore | caelum ollin noct jasper kusi | A
Cut from the Dark | vesper caelum lanu lumen kusi | A
The Quiet Verdict | caelum ollin kemmet noct lumen | A
The Last Judgment | kemmet* caelum vesper noct kusi | S"""}.items()}
def prism_prizes(n):
    """The same as before in all (about 500 gems, 7 tickets, 5 Fang Crystals, 120 Painted and 24 Old Codices, 13,000 beans), over 50 floors."""
    boss, big = n % 5 == 0, n % 10 == 0; r = [('SkillScroll', 1 + n // 18 + boss), ('Gold', 110 + 6 * n)]
    if boss: r += [('ElderTome', 2 + n // 25 + (2 if n == 50 else 0)), ('Gems', 100 if n == 50 else 60 if big else 32)]
    if big: r += [('FangCrystal', 1), ('SummonTicket', 3 if n == 50 else 1)]
    return [{'kind': k, 'amount': a} for k, a in r]
assert len({x[0] for v in PRISM.values() for x in v} | {x[0] for x in TEAMS}) == 150
pt = next(x for x in d['towers'] if x['id'] == 'prism'); old = {f.get('title'): f for f in pt['floors']}; floors = []
for i in range(50):
    n, k = i + 1, i // 5; el = CYC[(k + i % 5 + 1) % 5]; title, team, form = PRISM[el][k]; boss = n % 5 == 0; assert boss == ('*' in team), (n, title); o = old.get(title, {}); twin = t['floors'][2 * n - 1]
    for h in team.replace('*', '').split(): assert CH[h]['element'] == el, (title, h)
    floors.append({'title': title, 'formation': 'ShieldWall' if form == 'S' else 'ArrowLine', 'moves': twin['moves'], 'boosts': twin['boosts'], 'leaderBoosts': twin['leaderBoosts'],
        'level': twin['level'], 'power': o.get('power', 2.0), 'attack': o.get('attack', 2.0), 'element': el, 'waves': [{'enemies': [shadow(h.rstrip('*'), h.endswith('*')) for h in team.split()]}], 'rewards': prism_prizes(n)})
pt['floors'] = floors; tot = {}
for f in floors:
    for r in f['rewards']: tot[r['kind']] = tot.get(r['kind'], 0) + r['amount']
print('prism', tot)
pt['subtitle'] = 'A team for every element'
pt['desc'] = "Each floor opens to heroes of one element, and the Threadbound behind its door are of that element too. Raise a team of every element to reach the top."
d['enemies'] += [made[k] for k in sorted(made)]
missing = set(CH) - {h.rstrip('*') for _, x, _f in TEAMS for h in x.split()}
open(P, 'w', encoding='utf8').write(json.dumps(d, indent=1, ensure_ascii=False)); print(len(made), 'shadows; not in any team:', missing)
# the fit (1 Jan): TOWER=starlit CAP=6 GOAL="8,75,11,70" score.sh fittowers, floors 10, 15, 18, 20, 22, 23 again with HPAT, then tower_apply.py fit
