"""Prints the balance scorecard from Tools/sim/out/score_*.tsv (made by score.sh). Goals: the balance plan, "What balanced means"."""
import sys, math, statistics as st, collections, os
O = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'out')
EVERY = ['story', 'no-healer', 'no-guardian', 'mixed', 'tricky']      # the everyday teams; five-star and best are for comparison
GOAL = {'normal': (99, 6, 11), 'boss': (75, 10, 18), 'duel': (75, 6, 14)}  # win %, shortest and longest average rounds
def rows(name):
    p = os.path.join(O, 'score_%s.tsv' % name)
    return [l.rstrip('\n').split('\t') for l in open(p)] if os.path.exists(p) else []
def res(cells): return {c.split('=')[0]: [float(x) for x in c.split('=')[1].split(',')] for c in cells}
def mean(v):
    v = [x for x in v if x == x]                                             # a duel has no team numbers
    return st.mean(v) if v else float('nan')
def key(i):
    try: return tuple(int(x) for x in i.split('-'))
    except ValueError: return (99, 0)
def fights(name, title):
    R = sorted(((r[1], r[2], int(r[3]), int(r[4]), res(r[5:])) for r in rows(name)), key=lambda x: key(x[0]))
    if not R: return
    print('\n== %s: %d fights ==' % (title, len(R)))
    by = collections.defaultdict(list); ok = 0; notes = []
    for i, kind, lv, hl, t in R:
        ev = [t[k] for k in EVERY if k in t] or list(t.values())
        win = st.mean(x[0] for x in ev); rd = st.mean(x[1] for x in ev); low = min(x[0] for x in ev)
        g, a, b = GOAL[kind]; good = abs(win - g) <= (4 if kind == 'normal' else 12) and a <= rd <= b; ok += good
        by[key(i)[0]].append((win, rd, low, t.get('five-star', [float('nan')])[0], t.get('best', [float('nan')])[0], good))
        if not good: notes.append('%-6s %-6s lv%-3d won %3.0f%% (goal %d)  %5.1f rounds (goal %d-%d)  weakest team %3.0f%%' % (i, kind, lv, win, g, rd, a, b, low))
    print('chapter  fights  on goal  everyday  weakest  five-star  best  rounds')
    for c in sorted(by):
        l = by[c]; print('%7s  %6d  %7d  %7.0f%%  %6.0f%%  %8.0f%%  %3.0f%%  %6.1f' % (c, len(l), sum(x[5] for x in l), *(mean(x[k] for x in l) for k in (0, 2, 3, 4, 1))))
    print('On goal: %d of %d' % (ok, len(R)))
    with open(os.path.join(O, '%s_off_goal.txt' % name), 'w') as f: f.write('\n'.join(notes) + '\n')
def heroes():
    R = [(r[1], int(r[2]), r[3], [float(x) for x in r[4:]]) for r in rows('heroes')]
    if not R: return
    mid = [st.median(h[3][k] for h in R) for k in range(3)]                       # each team is compared with its own middle hero
    S = sorted(((100 * math.exp(st.mean(h[3][k] - mid[k] for k in range(3))), h[0], h[1], h[2], [100 * math.exp(h[3][k] - mid[k]) for k in range(3)]) for h in R), reverse=True)
    print('\n== Heroes: how tough an enemy a team can beat with him in it (100 = the middle hero; three teams) ==')
    for s, i, r, c, e in S: print('%-13s %d* %-11s %4.0f   %s' % (i, r, c, s, ' '.join('%4.0f' % x for x in e)))
    for lab, k in (('Class', 3), ('Stars', 2)):
        g = collections.defaultdict(list)
        for x in S: g[x[k]].append(x[0])
        print('\n%s: ' % lab + '  '.join('%s %.0f (%.0f to %.0f)' % (n, st.mean(v), min(v), max(v)) for n, v in sorted(g.items(), key=lambda q: -st.mean(q[1]))))
def towers():
    R = rows('towers')
    if not R: return
    print('\n== Towers and the Depths: wins at the floor\'s own level, 5 and 10 levels up ==')
    order = {'starlit': 0, 'prism': 1, 'depths': 2}; R.sort(key=lambda r: (order.get(r[1].split()[0], 9), int(r[1].split()[1])))
    for r in R:
        t = res(r[6:]); print('%-11s %-6s lv%-3s  same %3.0f%% (%4.1f rounds, worst team %3.0f%%)  +5 %3.0f%%  +10 %3.0f%%' % (r[1], r[2], r[3], t['same'][0], t['same'][1], t['same'][3], t['plus5'][0], t['plus10'][0]))
W = sys.argv[1:] or ['campaign', 'heroes', 'towers', 'events']
if 'campaign' in W: fights('campaign', 'Campaign')
if 'events' in W: fights('events', 'Event missions')
if 'towers' in W: towers()
if 'heroes' in W: heroes()
