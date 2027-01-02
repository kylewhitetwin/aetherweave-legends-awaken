"""Original themes for Sunweaver, sharing one tune ("the thread": 1-2-5, 3-2-1).
  python3 Tools/music/themes.py title|shop [out.wav]
title: 6/8, D. A lone ocarina before dawn, harps weave in, strings take the tune, full orchestra at sunrise.
shop:  4/4, G. The same tune as a market-day dance: marimba, kalimba, plucked strings, recorder, hand drums.
"""
import sys
from orchestra import *

S = VS + 'Strings/'; PERC = VS + 'VSCO 1 Percussion/'; ETH = PERC + 'drums/other/ethnic/giant/'
SI = VC + 'Idiophones/Struck Idiophones/'; MEM = VC + 'Membranophones/Struck Membranophones/'
DEF = {
 'vln': lambda: Inst(S + 'Violin Section/susVib', rel=.35), 'vla': lambda: Inst(S + 'Viola Section/susvib', rel=.4),
 'vc': lambda: Inst(S + 'Cello Section/susvib', rel=.4), 'cb': lambda: Inst(S + 'Solo Contrabass/SusVib', rel=.4),
 'trem': lambda: Inst(S + 'Violin Section/Trem', rel=.6), 'vspic': lambda: Inst(S + 'Violin Section/Spic', kind='hit'),
 'aspic': lambda: Inst(S + 'Viola Section/spic', kind='hit'), 'cspic': lambda: Inst(S + 'Cello Section/spic', kind='hit'),
 'vpz': lambda: Inst(S + 'Violin Section/Pizz', kind='hit'), 'apz': lambda: Inst(S + 'Viola Section/pizz', kind='hit'),
 'cpz': lambda: Inst(S + 'Cello Section/pizzT', kind='hit'), 'bpz': lambda: Inst(S + 'Solo Contrabass/Pizz', kind='hit'),
 'harp': lambda: Inst(S + 'Harp', kind='hit', rel=.4), 'folk': lambda: Inst(VC + 'Chordophones/Composite Chordophones/Folk Harp', kind='hit', rel=.4),
 'oca': lambda: Inst(VC + 'Aerophones/Edge-blown Aerophones/Ocarina, Typical/Sustains/SusVib', rel=.18),
 'rec': lambda: Inst(VC + 'Aerophones/Edge-blown Aerophones/Baroque Tenor Recorder/SusVib', rel=.14),
 'fl': lambda: Inst(VS + 'Woodwinds/Flute/susvib', rel=.2), 'horn': lambda: Inst(VS + 'Brass/F Horn/sus', rel=.3),
 'tpt': lambda: Inst(VS + 'Brass/Trumpet/sus', rel=.25), 'tbn': lambda: Inst(VS + 'Brass/Tenor Trombone/sus', rel=.3),
 'tuba': lambda: Inst(VS + 'Brass/Tuba/sus', rel=.3), 'mar': lambda: Inst(SI + 'Marimba', kind='hit'),
 'kal': lambda: Inst(VC + 'Idiophones/Plucked Idiophones/Kalimba, Kenya', kind='hit', shift=12, peak=True), 'chime': lambda: Inst(SI + 'Hand Chimes', kind='hit', rel=.6),
}
PAN = dict(vln=-.35, trem=-.3, vspic=-.35, vpz=-.3, vla=.1, aspic=.1, apz=.15, vc=.35, cspic=.35, cpz=.3, cb=.3, bpz=.15, harp=-.45, folk=.45,
           oca=0, rec=-.08, fl=.12, horn=-.25, tpt=.2, tbn=.3, tuba=.15, mar=.3, kal=-.4, chime=-.1)
SEND = dict(horn=.5, tpt=.45, oca=.55, harp=.4, folk=.4, chime=.6, vln=.4, vla=.4, trem=.5)
LEAD = dict(vln=.07, vla=.07, vc=.07, cb=.06, trem=.08, horn=.05, tpt=.03, tbn=.05, tuba=.05, oca=.03, fl=.04, rec=.03)
_i = {}


def I(k):
    if k not in _i: _i[k] = DEF[k]()
    return _i[k]


class Piece:
    def __init__(s, unit, per_bar, bars, dry=1.0):
        s.u, s.pb, s.mix, s.dry = unit, per_bar, Mix(unit * per_bar * bars), dry
    def t(s, bar, step=0): return (bar * s.pb + step) * s.u
    def play(s, who, bar, step, m, length, vel, gain, legato=False, swell=0, jitter=.007, **k):
        y = I(who).note(m, length * s.u, vel, legato=legato, **k)
        if swell and len(y) > SR * .6:
            e = 1 + swell * np.sin(np.linspace(0, np.pi, len(y))); y = y * e[:, None]
        s.mix.put(max(0, s.t(bar, step) + rng.normal(0, jitter)) if bar or step else 0, y, gain, PAN[who], SEND.get(who, .35) * s.dry, LEAD.get(who, 0), who)
    def line(s, who, bar, text, vel=.6, gain=1., shift=0, to=None, **k):
        """'D5:2 E5:1 A5:3 -:6' from this bar on; vel moves to `to` by the end."""
        ns = []; st = 0
        for w in text.replace('|', ' ').split():
            a, d = w.split(':'); d = float(d)
            if a == '-': ns.append((None, st, d))
            else: ns.append((n(a) + shift, st, d))
            st += d
        prev = None
        for m, a, d in ns:
            if m is None: prev = None; continue
            v = vel + ((to if to is not None else vel) - vel) * a / st
            v *= 1.0 if a % s.pb == 0 else .93
            s.play(who, bar, a, m, d * (.98 if d < 3 else .97), v, gain, legato=prev is not None, swell=.18, **k); prev = m
        return st
    def drum(s, h, bar, step, vel, gain, pan=0., send=.35, tune=0., dur=None):
        s.mix.put(max(0, s.t(bar, step) + rng.normal(0, .005)), h.hit(vel * rng.uniform(.92, 1.06), tune, dur), gain, pan, send * s.dry, who='drums')


CH = {  # bass, chord tones from around middle C up
 'D': ('D2', 'D3 A3 D4 F#4 A4 D5'), 'D5': ('D2', 'D3 A3 D4 E4 A4 D5'), 'C/D': ('D2', 'C3 G3 C4 E4 G4 C5'), 'C': ('C2', 'C3 G3 C4 E4 G4 C5'), 'G/B': ('B1', 'B2 G3 B3 D4 G4 B4'),
 'G': ('G1', 'G2 D3 B3 D4 G4 B4'), 'Bm': ('B1', 'B2 F#3 B3 D4 F#4 B4'), 'Em': ('E2', 'E3 B3 E4 G4 B4 E5'), 'A': ('A1', 'A2 E3 A3 C#4 E4 A4'),
 'Asus': ('A1', 'A2 E3 A3 D4 E4 A4'), 'Bb': ('A#1', 'A#2 F3 A#3 D4 F4 A#4'), 'Dm': ('D2', 'D3 A3 D4 F4 A4 D5'), 'F': ('F1', 'F2 C3 A3 C4 F4 A4'),
 'Am': ('A1', 'A2 E3 A3 C4 E4 A4'), 'D7': ('D2', 'D3 A3 C4 F#4 A4 C5'), 'F#m': ('F#1', 'F#2 C#3 A3 C#4 F#4 A4'),
}


def ch(c): b, t = CH[c]; return n(b), [n(x) for x in t.split()]


def title():
    p = Piece(.32, 6, 58)
    big = Hits(ETH + 'mallet/*_ff_*.wav', ETH + 'mallet/*_f_*.wav'); soft = Hits(ETH + 'mallet/*_mf_*.wav', ETH + 'mallet/*_pp_*.wav')
    stick = Hits(ETH + 'sticks/*_f_*.wav', ETH + 'sticks/*_mf_*.wav'); log = Hits(PERC + 'varWood/log_drum/slitdrum[12]_*f_*.wav', PERC + 'varWood/log_drum/slitdrum[12]_mp_*.wav')
    frame = Hits(MEM + 'Frame Drum/HDrumL_Hit_v2*.wav'); shk = Hits(SI + 'Shaker, Small/Mid_ShakerLowFaster*.wav')
    cresc = Hits(SI + 'Suspended Cymbal 1/susCymb1_cresc_4s.wav'); crash = Hits(SI + 'Suspended Cymbal 1/susCymb1_hit_f1.wav')
    ocean = Hits(VC + 'Membranophones/Other Membranophones/Ocean Drum/*Sus*.wav')

    def harp(bar, c, vel, both=False):
        _, t = ch(c)
        for i, k in enumerate((0, 2, 3, 4, 3, 2)): p.play('harp', bar, i, t[k], 5, vel * (1.1 if i in (0, 3) else .85), .75)
        if both:
            for i, k in enumerate((5, 4, 3, 5, 3, 4)): p.play('folk', bar, i + .5, t[k] + 12, 3, vel * .7, .42)
    def pad(bar, c, vel, gain=.5, bars=1, hi=True):
        b, t = ch(c); L = 6 * bars
        p.play('cb', bar, 0, b, L, vel, gain * 1.5, swell=.15); p.play('vc', bar, 0, t[0], L, vel, gain, swell=.2)
        p.play('vc', bar, 0, t[1], L, vel, gain * .7, swell=.2); p.play('vla', bar, 0, t[2], L, vel, gain * .8, swell=.2); p.play('vla', bar, 0, t[3], L, vel, gain * .8, swell=.2)
        if hi: p.play('vln', bar, 0, t[4], L, vel * .9, gain * .6, swell=.2)
    def pulse(bar, c, vel):  # short bowed notes that drive the sunrise
        b, t = ch(c)
        for i in range(6):
            a = 1.15 if i in (0, 3) else .75
            p.play('cspic', bar, i, t[0] if i % 3 == 0 else t[1], 1, vel * a, .75); p.play('aspic', bar, i, t[(2, 3, 4, 3, 2, 3)[i]], 1, vel * a, .6)
            p.play('vspic', bar, i, t[(4, 3, 5, 4, 5, 3)[i]], 1, vel * a * .9, .45)
    def drums(bar, lv):
        h = big if lv > .7 else soft
        p.drum(h, bar, 0, lv, 1.5 * lv, 0, .5)
        p.drum(frame, bar, 3, lv * .8, .55, .2); p.drum(log, bar, 2, lv * .7, .30, -.35, .3); p.drum(log, bar, 5, lv * .75, .30, -.35, .3, 3)
        if lv > .6: p.drum(stick, bar, 3, lv * .7, .42, .15, .45); p.drum(stick, bar, 5, lv * .6, .32, .15, .45)
        if lv > .85: p.drum(stick, bar, 4, lv * .5, .28, .1, .45)
        for i in range(6): p.drum(shk, bar, i, lv * (.8 if i in (0, 3) else .45), .13, .5, .15)

    # before dawn
    p.drum(ocean, 0, 0, .5, .25, 0, .5)
    for b, c in ((0, 'Dm'), (2, 'Bb'), (4, 'Dm')): pad(b, c, .28, .42, 2, hi=False)
    pad(6, 'C/D', .32, .45); pad(7, 'Asus', .4, .5)
    for b, m in ((2, 'D5'), (4, 'A5')): p.play('trem', b, 0, n(m), 12, .25, .22, att=1.2)
    p.line('oca', 1, 'D5:2 E5:1 A5:9 | G5:2 F5:1 D5:7 -:2 | D5:2 E5:1 A5:6 C6:3 | G5:2 E5:1 A5:3 -:6', .6, .62)
    for b, c in ((4, 'Dm'), (5, 'Dm'), (6, 'C/D'), (7, 'Asus')): harp(b, c, .36)
    for b, m in ((0, 'A4'), (2, 'F5'), (4, 'D5')): p.play('chime', b, 0, n(m), 12, .4, .25)
    # the tune
    T1 = 'D5:2 E5:1 A5:3 | F#5:2 E5:1 D5:3 | C5:2 D5:1 G5:3 | E5:2 D5:1 B4:3 | D5:2 E5:1 F#5:2 A5:1 | B5:4 A5:2 | G5:2 F#5:1 E5:3 | E5:6'
    H1 = ['D', 'D', 'C/D', 'G/B', 'Bm', 'G', 'Em', 'Asus']
    T2 = 'D5:2 E5:1 A5:3 | F#5:2 E5:1 D5:3 | C5:2 D5:1 G5:3 | E5:2 D5:1 B4:3 | F#5:2 A5:1 D6:3 | B5:2 A5:1 G5:3 | A5:2 F#5:1 E5:3 | D5:6'
    H2 = ['D', 'D', 'C', 'G/B', 'Bm', 'G', 'A', 'D']
    for i, c in enumerate(H1): harp(8 + i, c, .5); pad(8 + i, c, .32 + .01 * i, .42, hi=False)
    for b in (8, 10, 12, 14): p.drum(soft, b, 0, .4, .45, 0, .5)
    p.line('oca', 8, T1, .7, .62)
    for i, c in enumerate(H2): harp(16 + i, c, .55, True); pad(16 + i, c, .42, .45, hi=False); drums(16 + i, .42 + .015 * i)
    p.line('vln', 16, T2, .5, 1.0, to=.65); p.line('fl', 16, T2, .6, .30)
    p.line('vc', 16, 'F#3:3 E3:3 | D3:3 A3:3 | G3:3 E3:3 | G3:6 | D4:3 C#4:3 | B3:3 D4:3 | C#4:3 A3:3 | F#3:6', .55, .7, shift=0)
    # the horns answer, from the shadows
    B = 'B3:2 C#4:1 F#4:3 | E4:2 D4:1 B3:3 | A3:2 B3:1 D4:3 | E4:4 C#4:2 | D4:2 E4:1 A4:3 | G4:2 F#4:1 D4:3 | E4:2 F#4:1 G4:3 | A4:6'
    HB = ['Bm', 'G', 'D', 'A', 'Bm', 'G', 'Em', 'Asus']
    for i, c in enumerate(HB):
        pad(24 + i, c, .42 + .03 * i, .45); harp(24 + i, c, .5); drums(24 + i, .5 + .045 * i)
        if i > 3: pulse(24 + i, c, .35 + .08 * (i - 4))
    p.line('horn', 24, B, .55, .95, to=.85); p.line('tbn', 28, 'F#3:6 | D3:6 | E3:6 | E3:6', .5, .5, to=.7)
    p.line('vln', 30, 'E5:1 F#5:1 G5:1 A5:1 B5:1 C#6:1 | D6:6', .5, .55, to=.8)
    p.drum(cresc, 30, 1, .8, .30, .1, .5); p.drum(soft, 31, 3, .7, .6); p.drum(soft, 31, 4, .75, .65); p.drum(soft, 31, 5, .85, .7)
    # sunrise
    T3 = 'D5:2 E5:1 A5:3 | F#5:2 E5:1 D5:3 | C5:2 D5:1 G5:3 | E5:2 D5:1 B4:3 | F#5:2 A5:1 D6:3 | D6:2 C6:1 A#5:3 | C6:2 D6:1 E6:3 | F#6:6 | D6:6'
    H3 = ['D', 'D', 'C', 'G/B', 'Bm', 'Bb', 'C', 'D', 'D']
    p.drum(crash, 32, 0, .8, .32, .1, .5); p.drum(crash, 40, 0, .7, .25, -.1, .5); p.drum(crash, 47, 0, .95, .38, .1, .5)
    for i, c in enumerate(H1 + H3):
        b = 32 + i; v = .68 + .015 * i; pad(b, c, v, .5); harp(b, c, .7, True)
        if i < 16: pulse(b, c, .6 + .012 * i)
        drums(b, min(1, .8 + .014 * i)) if i < 16 else None
        root, t = ch(c); p.play('tuba', b, 0, root if root > 30 else root + 12, 6, .55, .42); p.play('tbn', b, 0, t[1] if t[1] < 65 else t[1] - 12, 6, .6, .42); p.play('tbn', b, 0, t[0], 6, .6, .36)
    for who, g, sh in (('vln', 1.15, 0), ('horn', .95, -12), ('fl', .28, 12)):
        p.line(who, 32, T1, .8, g, sh); p.line(who, 40, T3 if who != 'fl' else T3.replace('F#6:6', 'F#5:6').replace('E6:3', 'E5:3').replace('D6:', 'D5:'), .85, g, sh, to=1.)
    p.line('vln', 32, T1, .7, .55, 12); p.line('vln', 40, T3, .7, .6, -12)
    p.line('vc', 32, 'F#3:3 A3:3 | D4:6 | E4:3 C4:3 | D4:6 | B3:3 D4:3 | D4:3 B3:3 | B3:3 G3:3 | A3:3 C#4:3', .75, .8)
    p.line('tpt', 40, 'F#4:2 A4:1 D5:3 | D5:2 A4:1 F#4:3 | E4:2 G4:1 C5:3 | B4:2 G4:1 D4:3 | D5:2 F#5:1 F#5:3 | F5:2 D5:1 D5:3 | E5:2 G5:1 G5:3 | A5:6 | F#5:6', .6, .5, to=.9)
    p.drum(cresc, 45, 3, .9, .32, 0, .5)
    for k in (3, 4, 5): p.drum(big, 46, k, .75 + .07 * k / 5, .7, 0, .5)
    p.drum(big, 47, 0, 1, 1.3, 0, .6); p.drum(big, 48, 0, .7, .8, 0, .6)
    # the light settles
    for i, c in enumerate(('G', 'D', 'C', 'G/B', 'Bb', 'Bb', 'Asus', 'A', 'D5')):
        if 49 + i < 58: harp(49 + i, c, .5 - .02 * i); pad(49 + i, c, .42 - .02 * i, .42, hi=i < 4)
    p.line('oca', 49, 'B5:3 A5:3 | F#5:2 E5:1 D5:3 | E5:2 G5:1 E5:3 | D5:6 | D5:2 E5:1 F5:3 | D5:6 | -:6 | A5:5 -:1', .6, .55, to=.45)
    p.play('chime', 55, 0, n('A4'), 12, .35, .22)
    return p.mix.master(2.8)


def shop():
    p = Piece(60 / 112 / 2, 8, 40, .55)
    con = Hits(MEM + 'Conga/Conga_HitN_v2*.wav'); qui = Hits(MEM + 'Conga/Quinto_HitN_v2*.wav'); tum = Hits(MEM + 'Conga/Tumba_HitN_v3*.wav')
    shk = Hits(SI + 'Shaker, Small/Mid_ShakerHighFaster*.wav'); log = Hits(PERC + 'varWood/log_drum/slitdrum[12]_*f_*.wav'); clv = Hits(PERC + 'varWood/wood_click_mp.wav'); frame = Hits(MEM + 'Frame Drum/HDrumL_Hit_v2*.wav')

    def groove(b, lv=1., top=True):
        for i in range(8): p.drum(shk, b, i + (.08 if i % 2 else 0), .7 if i % 4 == 2 else .4, .34 * lv, .5, .15)
        p.drum(tum, b, 0, .7, .36 * lv, -.1); p.drum(con, b, 3, .6, .38 * lv, .15); p.drum(qui, b, 4.06, .5, .3 * lv, .3); p.drum(con, b, 6, .65, .4 * lv, .15); p.drum(qui, b, 7.06, .55, .3 * lv, .3)
        p.drum(frame, b, 0, .5, .25 * lv, 0)
        if top:
            for i in ((0, 3, 6) if b % 2 == 0 else (2, 4)): p.drum(clv, b, i, .5, .2 * lv, -.5, .3)
    def comp(b, c, v=.55, kal=True):
        bs, t = ch(c); b5 = bs + 7
        for st, m in ((0, bs), (3, bs + 12), (4, b5), (6, bs + 12)): p.play('bpz', b, st, m if m >= 28 else m + 12, 2, v * (1.1 if st == 0 else .85), .52)
        for st in (2, 5, 6) if b % 2 else (2, 3, 6):
            for k in (2, 3, 4): p.play('mar', b, st + (.06 if st % 2 else 0), t[k], 2, v * .85, .42)
        for st in (2, 6): p.play('apz', b, st, t[3], 1, v * .9, .55); p.play('vpz', b, st, t[4], 1, v * .9, .5)
        if kal:
            for st, k in zip((0, 1, 3, 4, 5, 7), (5, 4, 3, 5, 4, 3)): p.play('kal', b, st + (.08 if st % 2 else 0), t[k] + 12 if t[k] < 72 else t[k], 3, v * .8, .34)
    A = 'G4:2 A4:1 D5:3 B4:1 A4:1 | B4:1 G4:3 -:2 D4:1 E4:1 | F4:2 G4:1 C5:3 A4:1 G4:1 | A4:1 E4:3 -:4 | G4:2 A4:1 B4:3 D5:2 | E5:2 D5:1 C5:2 B4:1 C5:2 | A4:2 C5:1 E5:3 D5:1 C5:1 | B4:1 A4:4 -:3'
    A2 = 'G4:2 A4:1 D5:3 B4:1 A4:1 | B4:1 G4:3 -:2 D4:1 E4:1 | F4:2 G4:1 C5:3 A4:1 G4:1 | A4:1 E4:3 -:4 | G4:2 A4:1 B4:3 D5:2 | E5:2 D5:1 C5:2 B4:1 A4:2 | D5:2 C5:1 A4:2 F#4:1 A4:2 | G4:5 -:3'
    HA = ['G', 'G', 'F', 'C', 'Em', 'C', 'Am', 'D7']; HA2 = ['G', 'G', 'F', 'C', 'Em', 'C', 'D7', 'G']
    B = 'B5:3 A5:1 G5:4 | F#5:3 E5:1 D5:4 | E5:2 G5:2 C6:3 B5:1 | B5:2 G5:2 D5:4 | B5:3 A5:1 G5:4 | A5:3 F#5:1 D5:4 | E5:2 F#5:1 G5:3 A5:2 | A5:6 -:2'
    HB = ['Em', 'Bm', 'C', 'G', 'Em', 'Bm', 'Am', 'D7']
    def arco(b, c, v=.4, g=.3):
        _, t = ch(c); p.play('vla', b, 0, t[2], 8, v, g, swell=.2); p.play('vc', b, 0, t[1], 8, v, g, swell=.2); p.play('vln', b, 0, t[4], 8, v, g * .8, swell=.2)
    for i, c in enumerate(['G', 'G', 'F', 'D7']): comp(i, c, .5); groove(i, .55 + .15 * i, i > 1)
    for i, c in enumerate(HA): comp(4 + i, c); groove(4 + i)
    p.line('rec', 4, A, .7, .62)
    for i, c in enumerate(HA2): comp(12 + i, c, .6); groove(12 + i); arco(12 + i, c)
    p.line('rec', 12, A2, .7, .55); p.line('fl', 12, A2, .6, .3, 12)
    for i, c in enumerate(HB):
        comp(20 + i, c, .5, False); groove(20 + i, .8, False); arco(20 + i, c, .45, .42); _, t = ch(c)
        for st, k in enumerate((0, 2, 3, 4, 5, 4, 3, 2)): p.play('folk', 20 + i, st, t[k], 4, .5, .5)
    p.line('oca', 20, B, .65, .5)
    for i, c in enumerate(HA2): comp(28 + i, c, .65); groove(28 + i, 1.1); arco(28 + i, c, .5, .35)
    p.line('vln', 28, A2, .6, .6, 12); p.line('rec', 28, A2, .7, .5); p.line('fl', 28, A2, .6, .22, 12)
    p.line('horn', 28, 'B3:8 | D4:8 | C4:8 | C4:8 | B3:8 | C4:8 | C4:8 | B3:8', .4, .35)
    for i, c in enumerate(['C', 'G', 'Am', 'D7']): comp(36 + i, c, .5); groove(36 + i, .9 - .12 * i, i < 2)
    p.line('rec', 36, 'E5:2 D5:1 C5:2 B4:1 A4:2 | B4:1 G4:4 -:3 | -:8 | -:8', .6, .5)
    for st, m in enumerate(('A4', 'C5', 'E5', 'A5', 'C6', 'D6', 'F#6', 'A6')): p.play('folk', 39, st, n(m), 5, .5, .5)
    return p.mix.master(1.5, low=.2, air=1.3)


if __name__ == '__main__':
    w = sys.argv[1]; x = {'title': title, 'shop': shop}[w](); out = sys.argv[2] if len(sys.argv) > 2 else '/tmp/%s.wav' % w
    sf.write(out, x.astype('float32'), SR); print(w, round(len(x) / SR, 1), 's peak', round(float(np.abs(x).max()), 2))
