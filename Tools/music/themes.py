"""Original themes for Sunweaver.
  python3 Tools/music/themes.py title|shop [out.wav]
title: built on the motif of Kyle's own home song, slow and with space; the full tune once, at sunrise.
shop:  4/4, G. First draft, on an older tune (to be rebuilt on the motif): a market-day dance: marimba, kalimba, plucked strings, recorder, hand drums.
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
    def __init__(s, unit, per_bar, bars, dry=1.0, first=0):
        s.u, s.pb, s.mix, s.dry, s.first, s.last = unit, per_bar, Mix(unit * per_bar * (bars - first)), dry, first, bars
    def t(s, bar, step=0): return ((bar - s.first) * s.pb + step) * s.u
    def play(s, who, bar, step, m, length, vel, gain, legato=False, swell=0, jitter=.007, **k):
        if not s.first <= bar + step / s.pb < s.last: return
        y = I(who).note(m, length * s.u, vel, legato=legato, **k)
        if swell and len(y) > SR * .6:
            e = 1 + swell * np.sin(np.linspace(0, np.pi, len(y))); y = y * e[:, None]
        s.mix.put(max(0, s.t(bar, step) + rng.normal(0, jitter)) if s.t(bar, step) > 0 else 0, y, gain, PAN[who], SEND.get(who, .35) * s.dry, LEAD.get(who, 0), who)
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
        if not s.first <= bar + step / s.pb < s.last: return
        s.mix.put(max(0, s.t(bar, step) + rng.normal(0, .005)), h.hit(vel * rng.uniform(.92, 1.06), tune, dur), gain, pan, send * s.dry, who='drums')


CH = {  # bass, chord tones from around middle C up
 'D': ('D2', 'D3 A3 D4 F#4 A4 D5'), 'D5': ('D2', 'D3 A3 D4 E4 A4 D5'), 'C/D': ('D2', 'C3 G3 C4 E4 G4 C5'), 'C': ('C2', 'C3 G3 C4 E4 G4 C5'), 'G/B': ('B1', 'B2 G3 B3 D4 G4 B4'),
 'G': ('G1', 'G2 D3 B3 D4 G4 B4'), 'Bm': ('B1', 'B2 F#3 B3 D4 F#4 B4'), 'Em': ('E2', 'E3 B3 E4 G4 B4 E5'), 'A': ('A1', 'A2 E3 A3 C#4 E4 A4'),
 'Asus': ('A1', 'A2 E3 A3 D4 E4 A4'), 'Bb': ('A#1', 'A#2 F3 A#3 D4 F4 A#4'), 'Dm': ('D2', 'D3 A3 D4 F4 A4 D5'), 'F': ('F1', 'F2 C3 A3 C4 F4 A4'),
 'Am': ('A1', 'A2 E3 A3 C4 E4 A4'), 'D7': ('D2', 'D3 A3 C4 F#4 A4 C5'), 'F#m': ('F#1', 'F#2 C#3 A3 C#4 F#4 A4'),
}


def ch(c): b, t = CH[c]; return n(b), [n(x) for x in t.split()]


# The game's motif, from Kyle's home song (Resources/Music/home): dip, leap, hold; again a step lower; walk down to rest.
MOTIF_A = '-:1 F#5:1 B4:2 | G5:3.5 G5:.5 G5:1 G5:.5 G5:.5 G5:2 | B4:1 F#5:1 E5:1 D5:2 B4:5 -:10'
MOTIF_B = '-:1 D5:1 A4:2 | E5:3 E5:.5 E5:4.5 | E5:1 B5:1 A5:1 G5:2 D5:1 D5:1.5 C5:.5 B4:6 -:6'


def title(low_voice='cello'):
    """Kyle's motif, with room around it. E minor before dawn, G major at sunrise. 4 steps a bar.
    The title screen is often open only a few seconds, so the track starts at bar 12 (bars 0-11 and 56-59, the long
    dark opening, are kept for a longer version: first=0, bars=60) and the end leads straight back to its start."""
    p = Piece(.47, 4, 56, first=12)
    big = Hits(ETH + 'mallet/*_ff_*.wav', ETH + 'mallet/*_f_*.wav'); soft = Hits(ETH + 'mallet/*_mf_*.wav', ETH + 'mallet/*_pp_*.wav')
    cresc = Hits(SI + 'Suspended Cymbal 1/susCymb1_cresc_4s.wav'); crash = Hits(SI + 'Suspended Cymbal 1/susCymb1_hit_f1.wav')

    def hold(bar, bars, notes, vel, gain=.5, **k):
        for who, m in notes: p.play(who, bar, 0, n(m), bars * 4 + .6, vel, gain * (1.35 if who == 'cb' else 1), att=.5, swell=.12, **k)
    def harp(bar, notes, vel=.45, step=1, gain=.8):
        for i, m in enumerate(notes.split()):
            if m != '-': p.play('harp', bar, i * step, n(m), 7, vel * (1 if i == 0 else .85), gain)
    low = lambda *m: list(zip(('cb', 'vc', 'vc', 'vla', 'vla'), m))

    # before dawn: one low note, one voice
    dark = [('cb', 'E2'), ('vc', 'E3'), ('vla', 'G3'), ('vla', 'B3')]
    hold(0, 4, dark, .34, .6, bright=500); hold(4, 4, dark, .36, .6, bright=600); hold(8, 4, low('G1', 'G2', 'D3', 'B3'), .36)
    p.play('chime', 1, 0, n('B4'), 12, .4, .3)
    p.line('oca', 3, '-:1 F#5:1 B4:2 | G5:11', .62, .74)
    p.line('oca', 7, 'B4:1 F#5:1 E5:1 D5:2 B4:8', .6, .7)
    # the thread is picked up: a few harp notes, warm low strings
    hold(12, 2, low('A1', 'A2', 'E3', 'C4'), .36); hold(14, 2, low('C2', 'C3', 'G3', 'C4'), .36); hold(16, 4, low('G1', 'G2', 'D3', 'B3'), .36)
    for b, h in ((12, 'A2 E3 C4 -'), (14, 'C3 G3 C4 -'), (16, 'G2 D3 B3 -'), (18, 'D4 - G4 -')): harp(b, h)
    p.line('oca', 12, '-:1 D5:1 A4:2 | E5:8 | E5:1 B5:1 A5:1 G5:3 D5:2 | B4:8', .62, .6)
    # the strings sing it low and close
    hold(20, 2, low('E2', 'E3', 'B3'), .4); hold(22, 2, low('C2', 'C3', 'G3'), .4); hold(24, 4, low('G1', 'G2', 'D3'), .4)
    for b, h in ((20, 'E3 B3 E4 -'), (22, 'C3 G3 E4 -'), (24, 'G2 D3 B3 -'), (26, 'D4 - G4 -')): harp(b, h, .48)
    low_line = '-:1 F#4:1 B3:2 | G4:8 | B3:1 F#4:1 E4:1 D4:2 B3:10'
    if low_voice == 'cello': p.line('vc', 20, low_line, .47, 2.35, bright=1100)   # the soft recordings, bow noise taken off (Kyle: less sharp)
    else: p.line('horn', 20, low_line, .47, 1.95)
    p.line('oca', 26, '-:1 F#5:1 B4:2 | G5:4', .42, .42)   # a far-off answer
    # light on the horizon
    hold(28, 2, low('A1', 'A2', 'E3', 'C4', 'E4'), .45); hold(30, 2, low('C2', 'C3', 'G3', 'C4', 'E4'), .5); hold(32, 2, low('G1', 'G2', 'D3', 'B3', 'D4'), .55)
    hold(34, 2, low('D2', 'D3', 'A3', 'D4', 'G4'), .6, .55)
    for b, h in ((28, 'A2 E3 C4 E4'), (29, 'A4 - E4 -'), (30, 'C3 G3 C4 E4'), (31, 'G4 - E4 -'), (32, 'G2 D3 B3 D4'), (33, 'G4 - D4 -'), (34, 'D3 A3 D4 G4'), (35, 'A4 D5 G5 A5')): harp(b, h, .5)
    p.line('vln', 28, '-:1 D5:1 A4:2 | E5:8 | E5:1 B5:1 A5:1 G5:3 D5:2 | B4:4 A4:4', .5, .95, to=.68)
    p.line('horn', 32, 'D4:8 | D4:8', .45, .6, to=.75)
    for b in (28, 30, 32): p.drum(soft, b, 0, .5, .7, 0, .55)
    p.drum(soft, 34, 0, .6, .8, 0, .55); p.drum(soft, 35, 0, .65, .8, 0, .55); p.drum(soft, 35, 2, .75, .9, 0, .55)
    p.drum(cresc, 34, .2, .8, .3, .1, .5)
    # sunrise: the whole tune, once
    R = [('C2', 'C3', 'G3', 'E4', 'G4'), ('C2', 'C3', 'G3', 'E4', 'G4'), ('B1', 'B2', 'G3', 'D4', 'G4'), ('E2', 'E3', 'G3', 'B3', 'E4'), ('G1', 'G2', 'D3', 'B3', 'D4'), ('G1', 'G2', 'D3', 'B3', 'D4'), ('B1', 'B2', 'G3', 'D4', 'G4'), ('G1', 'G2', 'D3', 'B3', 'D4'),
         ('A1', 'A2', 'E3', 'C4', 'E4'), ('A1', 'A2', 'E3', 'C4', 'E4'), ('C2', 'C3', 'G3', 'C4', 'E4'), ('C2', 'C3', 'G3', 'C4', 'E4'), ('D2', 'D3', 'G3', 'B3', 'D4')]
    for i, c in enumerate(R):
        b = 36 + i; v = .78 if i < 8 else .84; hold(b, 1, low(*c), v, .55)
        p.play('tbn', b, 0, n(c[1]), 4.4, .55, .42, att=.12); p.play('tbn', b, 0, n(c[2]), 4.4, .55, .36, att=.12)
        harp(b, ' '.join((c[1], c[2], c[3], c[4])), .65)
        p.drum(big if i in (0, 4, 8, 12) else soft, b, 0, .85 if i in (0, 4, 8, 12) else .6, 1.1, 0, .55)
    p.drum(crash, 36, 0, .85, .34, .1, .55); p.drum(crash, 44, 0, .7, .24, -.1, .55)
    tune = [(0, '-:1 F#5:1 B4:2 | G5:4 G5:1.5 G5:.5 G5:2 | B4:1 F#5:1 E5:1 D5:2 B4:7'), (8, '-:1 D5:1 A4:2 | E5:3.5 E5:.5 E5:4 | E5:1 B5:1 A5:1 G5:2 D5:1 D5:1.5 C5:.5 B4:10')]
    for off, t in tune:
        p.line('vln', 36 + off, t, .82, 1.25, to=.9 if off == 0 else .7); p.line('horn', 36 + off, t, .7, .85, -12, to=.75 if off == 0 else .5)
        p.line('vln', 36 + off, t, .6, .4, 12, to=.7 if off == 0 else .45)
    p.line('tpt', 42, '-:1 F#4:1 B3:2 | G4:4', .55, .5)    # the motif answers itself in the rest
    # home
    hold(49, 3, low('G1', 'G2', 'D3', 'B3', 'D4'), .45); hold(52, 4, low('G1', 'G2', 'D3'), .34); hold(56, 4, dark, .33, .6, bright=500)
    for b, h in ((49, 'G2 D3 B3 D4'), (50, 'G4 - - -'), (52, 'G2 D3 B3 -')): harp(b, h, .42)
    p.line('oca', 52, '-:1 F#5:1 B4:2 | G5:10', .52, .58)
    harp(55, '- - B3 G3', .4)   # steps down to the A the song starts on
    p.play('chime', 56, 0, n('B4'), 12, .38, .28)
    return p.mix.master(3.4, low=.35)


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
    w = sys.argv[1]; x = {'title': title, 'title_horn': lambda: title('horn'), 'shop': shop}[w](); out = sys.argv[2] if len(sys.argv) > 2 else '/tmp/%s.wav' % w
    sf.write(out, x.astype('float32'), SR); print(w, round(len(x) / SR, 1), 's peak', round(float(np.abs(x).max()), 2))
