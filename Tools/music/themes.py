"""Original themes for Sunweaver.
  python3 Tools/music/themes.py title|shop|campaign|summon|lodge|city_day [out.wav]
title: built on the motif of Kyle's own home song, slow and with space; the full tune once, at sunrise.
shop:  the motif as a jig, 6/8, with stomps and claps, a strummer and plucked bass.
campaign: the motif on the road, 4/4 at 95, deep and wide, walking drums.
summon: calm, no tune: harp, warm strings, a soft glow and a slow heartbeat.
lodge:  the motif as a lullaby by the fire, 70 beats a minute, picked harp, clarinet, humming.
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
 'cpz': lambda: Inst(S + 'Cello Section/pizzT', kind='hit'), 'bpz': lambda: Inst(S + 'Solo Contrabass/Pizz', kind='hit', fine=True),
 'harp': lambda: Inst(S + 'Harp', kind='hit', rel=.4), 'folk': lambda: Inst(VC + 'Chordophones/Composite Chordophones/Folk Harp', kind='hit', rel=.4),
 'oca': lambda: Inst(VC + 'Aerophones/Edge-blown Aerophones/Ocarina, Typical/Sustains/SusVib', rel=.18),
 'rec': lambda: Inst(VC + 'Aerophones/Edge-blown Aerophones/Baroque Tenor Recorder/SusVib', rel=.14),
 'fl': lambda: Inst(VS + 'Woodwinds/Flute/susvib', rel=.2), 'horn': lambda: Inst(VS + 'Brass/F Horn/sus', rel=.3),
 'tpt': lambda: Inst(VS + 'Brass/Trumpet/sus', rel=.25), 'tbn': lambda: Inst(VS + 'Brass/Tenor Trombone/sus', rel=.3),
 'tuba': lambda: Inst(VS + 'Brass/Tuba/sus', rel=.3), 'mar': lambda: Inst(SI + 'Marimba', kind='hit'),
 'kal': lambda: Inst(VC + 'Idiophones/Plucked Idiophones/Kalimba, Kenya', kind='hit', shift=12, peak=True), 'chime': lambda: Inst(SI + 'Hand Chimes', kind='hit', rel=.6),
 'sop': lambda: Inst(VC + 'Aerophones/Edge-blown Aerophones/Baroque Soprano Recorder/Sustain', rel=.07),
 'ocs': lambda: Inst(VC + 'Aerophones/Edge-blown Aerophones/Ocarina, Typical/Sustains/Sus', rel=.07),
 'fid': lambda: Inst(S + 'Solo Violin/Arco Vib', rel=.09, fine=True), 'fsp': lambda: Inst(S + 'Solo Violin/spic', kind='hit', rel=.1),
 'ob': lambda: Inst(VS + 'Woodwinds/Oboe/Vib', rel=.2),
 'cl': lambda: Inst(VS + 'Woodwinds/Clarinet/susLong', rel=.3),
 'tps': lambda: Inst(VS + 'Brass/Trumpet/stac', kind='hit', rel=.05), 'hns': lambda: Inst(VS + 'Brass/F Horn/stac', kind='hit', rel=.05), 'tbs': lambda: Inst(VS + 'Brass/Tenor Trombone/stac', kind='hit', rel=.05),
 'glow': lambda: Inst(SI + 'Vibraphone/Bowed', rel=1.2, fine=True),
 'strum': lambda: Inst(VC + 'Chordophones/Composite Chordophones/Strumstick/Finger', kind='hit', rel=.1),
}
PAN = dict(vln=-.35, trem=-.3, vspic=-.35, vpz=-.3, vla=.1, aspic=.1, apz=.15, vc=.35, cspic=.35, cpz=.3, cb=.3, bpz=.15, harp=-.45, folk=.45,
           oca=0, rec=-.08, fl=.12, horn=-.25, tpt=.2, tbn=.3, tuba=.15, mar=.3, kal=-.4, chime=-.1, sop=0, ocs=0, fid=0, fsp=0, strum=-.4, glow=.1, cl=.05, ob=.15, tps=.2, hns=-.25, tbs=.3)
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
    def line(s, who, bar, text, vel=.6, gain=1., shift=0, to=None, art=None, **k):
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
            s.play(who, bar, a, m, d * (art or (.98 if d < 3 else .97)), v, gain, legato=prev is not None and not (art and prev == m), swell=.18, **k); prev = m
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

# The battle chorus, from Kyle's battle song (Resources/Music/battle, 0:31-0:58 and again 1:59-2:25), D minor at 144. Steps are beats; the
# song hammers every note in triplets, leaving out the last of each pair of beats. Both phrases open on the motif A D C A.
BATTLE_CHORUS = ('A4:2 D5:2 C5:2 A4:2 | G4:3 C5:1 A4:2 F4:1 A4:1 | D4:2 F4:2 C4:1 F4:1 A4:2 | A#4:2 G4:2 E4:4',   # Dm Bb F F | C C Dm Dm | Bb Bb F F | Gm Gm A A
                 'A4:2 D5:2 C5:2 A4:2 | G4:3 C5:1 F4:1 E4:1 C5:2 | D4:3 F4:1 G4:2 E4:2 | D4:8')                    # Dm Bb F F | A A Dm C | Bb Bb C C | D


# Three takes on that chorus (Kyle, 2 Jan 2027: less discordant, more memorable). One bar a chord, steps are beats, third-beats are .667/.333.
CHORUS = {
    'A': (('Dm', 'F', 'C', 'Dm', 'Bb', 'F', 'Gm', 'A', 'Dm', 'F', 'C', 'Dm', 'Bb', 'C', 'A', 'Dm'),            # his own line, tidied
          'A4:2 D5:2 | C5:2 A4:2 | G4:3 C5:1 | A4:4 | D4:1 F4:1 A#4:2 | A4:2 F4:2 | G4:2 A#4:2 | A4:4 | '
          'A4:2 D5:2 | C5:2 A4:2 | G4:3 C5:1 | A4:4 | A#4:2 D5:2 | C5:2 E5:2 | E5:3 C#5:1 | D5:4'),
    'B': (('Dm', 'F', 'C', 'Gm', 'Bb', 'F', 'Gm', 'A', 'Dm', 'F', 'C', 'Gm', 'Bb', 'C', 'A', 'Dm'),            # the echo: the same four notes, each time a step lower
          'A4:1 D5:2 C5:1 | A4:4 | G4:1 C5:2 A#4:1 | G4:4 | F4:1 A#4:2 A4:1 | F4:4 | G4:1 A#4:2 G4:1 | A4:4 | '
          'A4:1 D5:2 C5:1 | A4:4 | G4:1 C5:2 A#4:1 | G4:4 | A#4:1 D5:2 D5:1 | E5:2 C5:2 | E5:1 E5:2 C#5:1 | D5:4'),
    'C': (('Dm', 'F', 'C', 'C', 'Bb', 'F', 'Gm', 'A', 'Dm', 'F', 'C', 'C', 'Bb', 'F', 'C', 'Dm'),              # the chant: the echo with the gallop's own rhythm
          'A4:.667 A4:.333 D5:1.667 C5:.333 A4:1 | F4:1 G4:1 A4:2 | G4:.667 G4:.333 C5:1.667 A#4:.333 G4:1 | E4:1 F4:1 G4:2 | '
          'F4:.667 F4:.333 A#4:1.667 A4:.333 F4:1 | A4:1 G4:1 F4:2 | G4:.667 G4:.333 A#4:1 D5:2 | C#5:1 D5:1 E5:2 | '
          'A4:.667 A4:.333 D5:1.667 C5:.333 A4:1 | F4:1 G4:1 A4:2 | G4:.667 G4:.333 C5:1.667 A#4:.333 G4:1 | E4:1 F4:1 G4:2 | '
          'D5:.667 D5:.333 F5:1.667 E5:.333 D5:1 | C5:1 A4:1 C5:2 | E5:.667 E5:.333 E5:1 C5:1 E5:1 | D5:4'),
}


def chorus(k):
    """One take with a small band: horn, then violins with it; low strings, plucked bass, light galloping drums."""
    chords, tune = CHORUS[k]; p = Piece(60 / 138, 4, 18, .7)
    C = {'Dm': 'D2 A2 F3 A3 D4', 'F': 'F2 C3 F3 A3 C4', 'C': 'C2 G2 E3 G3 C4', 'Bb': 'A#1 F2 D3 F3 A#3', 'Gm': 'G1 G2 D3 G3 A#3', 'A': 'A1 A2 E3 A3 C#4'}
    deep = Hits(ETH + 'mallet/*_mf_*.wav', ETH + 'mallet/*_f_*.wav'); hand = Hits(ETH + 'hand/*_mp_*.wav'); big = Hits(ETH + 'mallet/*_ff_*.wav')
    for b, c in enumerate(chords):
        t = [n(x) for x in C[c].split()]; v = .42 if b < 8 else .5
        for who, m, g in (('cb', t[0] if t[0] >= 28 else t[0] + 12, .7), ('vc', t[1], .5), ('vla', t[3], .5), ('vla', t[4], .45), ('vc', t[2], .4)): p.play(who, b, 0, m, 4.1, v, g, att=.12, swell=.1)
        for q in range(4): p.play('cpz', b, q, t[0] + 12 if q % 2 == 0 else t[1], 1, .5, .5)
        for q in range(4):
            for o, a in ((0, 1. if q % 2 == 0 else .6), (.667, .45)) if q % 2 == 0 else ((0, .7), (.333, .35), (.667, .5)):
                p.drum(deep if o == 0 and q % 2 == 0 else hand, b, q + o, .5 + .2 * a, (.85 if b < 8 else 1.05) * a, 0 if o == 0 else .2, .3)
    p.drum(big, 8, 0, .8, .7, 0, .4); p.drum(big, 15, 0, .8, .7, 0, .4)
    p.line('horn', 0, tune, .74, 1.15, art=.96)
    half = ' | '.join(tune.split('|')[8:]); p.line('vln', 8, half, .7, 1.0, art=.96); p.line('vln', 8, half, .5, .35, 12, art=.96)
    return p.mix.master(1.9, low=.8, air=.6)


def title(low_voice='cello'):
    """Kyle's motif, with room around it. E minor to begin, G major at sunrise. 4 steps a bar.
    The title screen is often open only a few seconds, so the motif starts at once (the long dark opening of
    draft 2 is in git) and the end leads straight back to the start."""
    p = Piece(.47, 4, 56, first=4)
    big = Hits(ETH + 'mallet/*_ff_*.wav', ETH + 'mallet/*_f_*.wav'); soft = Hits(ETH + 'mallet/*_mf_*.wav', ETH + 'mallet/*_pp_*.wav')
    cresc = Hits(SI + 'Suspended Cymbal 1/susCymb1_cresc_4s.wav'); crash = Hits(SI + 'Suspended Cymbal 1/susCymb1_hit_f1.wav')

    def hold(bar, bars, notes, vel, gain=.5, **k):
        for who, m in notes: p.play(who, bar, 0, n(m), bars * 4 + .6, vel, gain * (1.35 if who == 'cb' else 1), att=.5, swell=.12, **k)
    def harp(bar, notes, vel=.45, step=1, gain=.8):
        for i, m in enumerate(notes.split()):
            if m != '-': p.play('harp', bar, i * step, n(m), 7, vel * (1 if i == 0 else .85), gain)
    low = lambda *m: list(zip(('cb', 'vc', 'vc', 'vla', 'vla'), m))

    # the call, with harp and low strings from the first second
    hold(4, 2, low('E2', 'E3', 'B3', 'G3'), .36); hold(6, 2, low('C2', 'C3', 'G3', 'E4'), .36); hold(8, 4, low('G1', 'G2', 'D3', 'B3'), .36)
    for b, h in ((4, 'E2 B2 G3 -'), (6, 'C3 G3 E4 -'), (8, 'G2 D3 B3 -'), (10, 'D4 - G4 -')): harp(b, h)
    p.line('oca', 4, '-:1 F#5:1 B4:2', .8, .68)   # the first two notes a little stronger: they have to be heard over the opening chord
    p.line('oca', 5, 'G5:8 | B4:1 F#5:1 E5:1 D5:2 B4:8', .62, .62)
    # the answer, a step lower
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
    hold(49, 3, low('G1', 'G2', 'D3', 'B3', 'D4'), .45); hold(52, 4, low('G1', 'G2', 'D3'), .34)
    for b, h in ((49, 'G2 D3 B3 D4'), (50, 'G4 - - -'), (52, 'G2 D3 B3 -')): harp(b, h, .42)
    p.line('oca', 52, '-:1 F#5:1 B4:2 | G5:10', .52, .58)
    harp(55, '- - G3 F#3', .4)   # steps down to the E the song starts on
    return p.mix.master(3.4, low=.35)


def shop(lead='duo', bars=None):
    """Kyle's motif as a jig (6/8, about 133 dotted beats a minute, the speed of the placeholder he liked), stomp-and-clap drums under it.
    lead 'duo' (Kyle): marimba and thumb piano start the tune, the wooden flute joins. A little European is right here: Hildergrant keeps the shop."""
    N = bars or 92
    p = Piece(60 / 133 / 3, 6, N, .5)
    lilt = (0, .10, .05)   # the small lean that makes a jig skip
    P0 = p.t; p.t = lambda bar, step=0: P0(bar, step + (lilt[int(step) % 3] if float(step).is_integer() else 0))
    stomp = Hits(ETH + 'mallet/*_mf_*.wav', ETH + 'mallet/*_f_*.wav'); hand = Hits(ETH + 'hand/*_f_*.wav', ETH + 'hand/*_mp_*.wav')
    clap = Hits(SI + 'Claps/Clap_rr*.wav'); rim = Hits(ETH + 'EthnicLargeStick_rimshot*.wav'); tamb = Hits(SI + 'Tambourine 1/Tamb1_Hit*.wav')
    bh = Hits(MEM + 'Bongos/BongoH_Hit1_v2*.wav'); bl = Hits(MEM + 'Bongos/BongoL_Hit1_v2*.wav'); shk = Hits(SI + 'Shaker, Small/Mid_ShakerHighFaster*.wav')
    big = Hits(ETH + 'mallet/*_ff_*.wav')

    def drums(b, lv=1., full=True):
        """Two bars make one stomp-clap-stomp-clap."""
        odd = b % 2
        p.drum(stomp, b, 0, .75, .95 * lv, 0, .25, 2); p.drum(shk, b, 0, .8, .28 * lv, .45, .12); p.drum(shk, b, 3, .9, .34 * lv, .45, .12)
        for i in (1, 2, 4, 5): p.drum(shk, b, i, .5, .2 * lv, .45, .12)
        p.drum(bl, b, 2, .5, .30 * lv, .25, .2); p.drum(bh, b, 5, .55, .34 * lv, .3, .2)
        if odd: p.drum(stomp, b, 2, .5, .55 * lv, 0, .25, 2)
        if full:
            p.drum(clap, b, 3, .8, .62 * lv, -.15, .35); p.drum(rim, b, 3, .6, .25 * lv, .1, .3); p.drum(tamb, b, 3, .6, .16 * lv, -.45, .3)
            if odd: p.drum(hand, b, 4, .5, .35 * lv, .15, .2); p.drum(hand, b, 5, .6, .42 * lv, .15, .2)
    def fill(b, lv=1.):
        for i, (h, v) in enumerate(((bh, .6), (bh, .5), (bl, .6), (hand, .7), (hand, .75), (stomp, .8))): p.drum(h, b, i, v, .6 * lv, .3 - .1 * i, .25)
    def band(b, c, v=.6, strum=True):
        bs, t = ch(c); bs = bs if bs >= 31 else bs + 12
        for st, m, a in ((0, bs, 1.1), (3, bs + 7 if bs < 38 else bs - 5, .9), (5, bs, .7)) if b % 2 else ((0, bs, 1.1), (3, bs + 7 if bs < 38 else bs - 5, .9)):
            p.play('bpz', b, st, m, 2, v * a, .62); p.play('cpz', b, st, m + 12, 2, v * a * .8, .4)
        if strum:
            for st, a in ((0, .8), (2, .65), (3, 1.), (5, .7)):
                for j, k in enumerate((1, 2, 3)): p.play('strum', b, st + j * .09 + .001, t[k], 2, v * a, .30)
    def sing(bar, text, v=.75, g=1., who=None, sh=0):
        who = who or lead
        if who == 'duo':
            if bar != 8: sing(bar, text, v, .95, 'flute')          # the first time through, the mallets have it to themselves
            sing(bar, text, v, 1. if bar == 8 else .6, 'mallets'); return
        if who == 'mallets': p.line('mar', bar, text, v, .95 * g, sh, art=1); p.line('kal', bar, text, v, .34 * g, sh, art=1) if sh == 0 else None
        else: p.line({'flute': 'sop', 'ocarina': 'ocs', 'fiddle': 'fid'}.get(who, who), bar, text, v, {'flute': .62, 'ocarina': .55, 'fiddle': .8}.get(who, .6) * g, sh, art=.86, **({'bright': 2600} if who == 'fiddle' else {}))

    A = 'F#5:2 B4:1 G5:3 | G5:1 A5:1 G5:1 F#5:2 E5:1 | D5:2 A4:1 E5:3 | E5:1 F#5:1 E5:1 D5:2 B4:1 | F#5:2 B4:1 G5:3 | B5:2 A5:1 G5:2 E5:1 | '
    A1, A2 = A + 'F#5:2 E5:1 D5:2 F#5:1 | E5:5 -:1', A + 'F#5:2 E5:1 D5:2 A4:1 | B4:2 D5:1 G5:2 -:1'
    HA, HA2 = ['Em', 'Em', 'D', 'D', 'Em', 'C', 'D', 'Em'], ['Em', 'Em', 'D', 'D', 'Em', 'C', 'D', 'G']
    B = 'B5:2 F#5:1 G5:2 D5:1 | B4:2 D5:1 G5:3 | A5:2 E5:1 F#5:2 D5:1 | A4:2 D5:1 F#5:3 | E5:2 F#5:1 G5:2 A5:1 | B5:2 A5:1 G5:2 D5:1 | F#5:2 E5:1 D5:1 E5:1 F#5:1 | G5:5 -:1'
    HB = ['G', 'G', 'D', 'D', 'C', 'G', 'D', 'G']
    LOW = {'Em': 'E4:3 G4:3', 'D': 'D4:3 F#4:3', 'C': 'C4:3 E4:3', 'G': 'D4:3 B3:3'}

    def secA(b, h, text, v=.75, full=True):
        for i, c in enumerate(h): band(b + i, c, .55 if not full else .62); drums(b + i, .85 if not full else 1., full)
        sing(b, text, v)
    if bars == 16:   # a taste of one lead instrument
        secA(0, HA, A1); secA(8, HA2, A2); return p.mix.master(1.3, low=.35, air=1.1)
    for i in range(8):
        drums(i, .8 + .025 * i, i >= 2)
        if i >= 4: band(i, ('Em', 'Em', 'D', 'D')[i - 4], .5)
    fill(7)
    secA(8, HA, A1, .7); secA(16, HA2, A2, .75); fill(23)
    for k in (0, 8):
        for i, c in enumerate(HB):
            b = 24 + k + i; band(b, c, .68); drums(b, 1.05)
            if k: p.line('vla', b, LOW[c], .5, .5, 0, art=.95)
        sing(24 + k, B, .82)
    p.drum(tamb, 24, 0, .9, .4, -.3, .4)
    # the motif sung broad over the running drums: first light, then full
    W = '-:3 F#5:3 | B4:6 | G5:12 | B4:3 F#5:3 | E5:3 D5:3 | B4:12 | -:3 D5:3 | A4:6 | E5:12 | B5:3 A5:3 | G5:3 D5:3 | B4:12'
    HW = ['Em', 'Em', 'C', 'C', 'G', 'D', 'G', 'G', 'D', 'D', 'C', 'C', 'G', 'D', 'G', 'D']
    for i, c in enumerate(HW):
        b = 40 + i; _, t = ch(c); light = i < 8
        band(b, c, .5 if light else .62, not light); drums(b, .6 if light else .95, not light)
        for who, m in (('vc', t[1]), ('vla', t[2])): p.play(who, b, 0, m, 6, .45, .4, swell=.1)
        if light:
            for st, k in zip(range(6), (2, 3, 4, 5, 4, 3)): p.play('mar', b, st, t[k], 2, .5, .42)
    p.line('vln', 40, W, .6, 1.0, to=.8); p.line('horn', 48, '-:3 D4:3 | A3:6 | E4:12 | B4:3 A4:3 | G4:3 D4:3 | B3:12', .55, .6)
    fill(55, 1.2)
    secA(56, HA, A1, .8); secA(64, HA2, A2, .85)
    p.line('vln', 64, A2, .55, .5, 0, art=.9)
    for k in (0, 8):
        for i, c in enumerate(HB):
            b = 72 + k + i; band(b, c, .75); drums(b, 1.12); p.line('vla', b, LOW[c], .55, .55, 0, art=.95); p.line('horn', b, LOW[c], .45, .35, 0, art=.95)
        sing(72 + k, B, .88); p.line('vln', 72 + k, B, .6, .6, 0, art=.9)
        if k: p.line('fid' if lead != 'fiddle' else 'sop', 72 + k, B, .6, .3, 12 if lead == 'fiddle' else -12, art=.88, bright=2600)
    p.drum(big, 72, 0, .8, .8, 0, .4); p.drum(big, 80, 0, .8, .8, 0, .4)
    for i, c in enumerate(('Em', 'Em', 'D', 'D')): drums(88 + i, 1. - .07 * i); band(88 + i, c, .55)
    fill(91, .9)
    return p.mix.master(1.3, low=.35, air=1.1)


def campaign():
    """Kyle's motif on the road: 4/4 at 95, E minor, deep and wide. An ocarina sets out, violins open the view, the horns join the march, the drums walk. Steps are eighths."""
    p = Piece(60 / 95 / 2, 8, 48, .9)
    deep = Hits(ETH + 'mallet/*_mf_*.wav', ETH + 'mallet/*_f_*.wav'); big = Hits(ETH + 'mallet/*_ff_*.wav')
    frame = Hits(MEM + 'Frame Drum/HDrumL_Hit_v2*.wav'); hand = Hits(ETH + 'hand/*_mp_*.wav'); log = Hits(PERC + 'varWood/log_drum/slitdrum[12]_mp_*.wav')
    shk = Hits(SI + 'Shaker, Small/Mid_ShakerLowFaster*.wav'); cresc = Hits(SI + 'Suspended Cymbal 1/susCymb1_cresc_4s.wav'); crash = Hits(SI + 'Suspended Cymbal 1/susCymb1_hit_f1.wav')
    Em = ('E2', 'E3 B3 E4 G4 B4'); C = ('C2', 'C3 G3 C4 E4 G4'); G = ('G1', 'G2 D3 B3 D4 G4'); Am = ('A1', 'A2 E3 A3 C4 E4'); D = ('D2', 'D3 A3 D4 F#4 A4')
    V = lambda c: (n(c[0]), [n(x) for x in c[1].split()])

    def bed(b, c, v=.45, g=.45, hi=False):
        bs, t = V(c); k = dict(att=.25, swell=.1)
        p.play('cb', b, 0, bs, 8.5, v, g * 1.5, **k); p.play('vc', b, 0, t[0], 8.5, v, g, **k); p.play('vc', b, 0, t[1], 8.5, v, g * .7, **k); p.play('vla', b, 0, t[2], 8.5, v, g * .8, **k)
        if hi: p.play('vla', b, 0, t[3], 8.5, v, g * .8, **k)
    def walk(b, c, v=.5):   # plucked footsteps
        bs, t = V(c)
        for st, m, a in ((0, t[0], 1.1), (2, t[1], .8), (4, t[0] + 12, .95), (6, t[1], .8), (7, t[1], .55)): p.play('cpz', b, st, m, 2, v * a, .62)
        p.play('bpz', b, 0, bs if bs > 28 else bs + 12, 3, v, .8)
    def drums(b, lv=.6, full=False):
        p.drum(deep, b, 0, .5 + .3 * lv, 1.25 * lv, 0, .45, -1); p.drum(frame, b, 4, .5, .6 * lv, .15, .4)
        p.drum(hand, b, 7, .5, .42 * lv, -.15, .35); p.drum(hand, b, 7.5, .6, .5 * lv, -.15, .35)
        p.drum(log, b, 3, .5, .26 * lv, .4, .4); p.drum(log, b, 6, .5, .22 * lv, .4, .4, 3)
        for i in range(8): p.drum(shk, b, i, .6 if i % 4 == 2 else .4, .13 * lv, -.45, .2)
        if full: p.drum(deep, b, 3, .6, .6 * lv, .05, .45); p.drum(deep, b, 4, .75, .95 * lv, .05, .45, 2); p.drum(hand, b, 2.5, .5, .35 * lv, .2, .35)
    def gallop(b, c, v=.45):
        _, t = V(c)
        for q in range(4):
            for st, a in ((0, 1.1), (1, .6), (1.5, .7)): p.play('aspic', b, q * 2 + st, t[2 + (q % 2)], 1, v * a, .5); p.play('cspic', b, q * 2 + st, t[0] if q % 2 == 0 else t[1], 1, v * a, .55)
    def harp(b, c, v=.42):
        _, t = V(c)
        for st, k in ((0, 0), (1, 1), (2, 2), (3, 3), (4, 4)): p.play('harp', b, st, t[k], 7, v * (1 if st == 0 else .85), .75)

    A2 = 'F#4:2 B3:2 G4:4 | G4:3 A4:1 G4:2 F#4:2 | B3:2 F#4:2 E4:2 D4:2 | B3:7 -:1 | D4:2 A3:2 E4:4 | E4:3 F#4:1 G4:2 A4:2 | B4:3 A4:1 G4:2 F#4:2 | G4:7 -:1'
    HA, HA2 = [Em, Em, C, G, Am, Am, C, Em], [Em, Em, C, G, Am, C, D, G]
    B = 'E5:3 F#5:1 G5:4 | D5:6 B4:2 | E5:3 F#5:1 G5:2 B5:2 | A5:7 -:1 | F#5:2 B4:2 G5:4 | B5:3 A5:1 G5:2 E5:2 | F#5:3 E5:1 D5:2 A4:2 | B4:7 -:1'
    HB = [C, G, Am, D, Em, C, D, Em]
    # the road itself: footsteps, soft drums, low strings; no tune yet (Kyle: the horn was too strong as an opening)
    for i, c in enumerate(HA): bed(i, c, .36, .42); walk(i, c, .45); drums(i, .42 if i < 4 else .5)
    # an ocarina sets out, with violas quietly beside it
    for i, c in enumerate(HA2): bed(8 + i, c, .42, .45, True); walk(8 + i, c, .5); drums(8 + i, .62); harp(8 + i, c) if i % 2 == 0 else None
    p.line('oca', 8, A2, .68, .72, 12); p.line('vla', 8, A2, .5, .5, art=.96)   # Kyle: ocarina here, not horn
    # the view opens
    for i, c in enumerate(HB): bed(16 + i, c, .5, .5, True); harp(16 + i, c, .5); drums(16 + i, .75, i > 3); walk(16 + i, c, .45)
    p.line('vln', 16, B, .6, 1.15, to=.75); p.line('horn', 20, 'B3:8 | C4:4 E4:4 | D4:8 | B3:7 -:1', .5, .5)
    # a rest by the water
    for i, c in enumerate((C, G, Am, D)): bed(24 + i, c, .34, .42); harp(24 + i, c, .45)
    p.line('oca', 24, 'F#5:2 B4:2 G5:4 | D5:6 -:2 | D5:2 A4:2 E5:4 | F#5:7 -:1', .6, .62)
    for st, v in ((0, .5), (2, .55), (4, .65), (5, .6), (6, .75), (7, .8)): p.drum(deep, 27, st, v, .75, 0, .45)
    p.drum(cresc, 26, 1.5, .7, .24, .1, .5)
    # the whole company, marching
    p.drum(crash, 28, 0, .75, .26, .1, .5); p.drum(big, 28, 0, .85, 1., 0, .5)
    for i, c in enumerate(HA2): bed(28 + i, c, .6, .5, True); drums(28 + i, .92, True); gallop(28 + i, c, .45); p.play('tbn', 28 + i, 0, V(c)[1][0], 8, .55, .42, att=.1)
    p.line('horn', 28, A2, .75, 1.0); p.line('vln', 28, A2, .7, .95, 12)
    p.drum(crash, 36, 0, .75, .26, -.1, .5); p.drum(big, 36, 0, .9, 1.1, 0, .5)
    for i, c in enumerate(HB): bed(36 + i, c, .66, .55, True); drums(36 + i, 1., True); gallop(36 + i, c, .44); harp(36 + i, c, .55); p.play('tbn', 36 + i, 0, V(c)[1][0], 8, .6, .45, att=.1); p.play('tuba', 36 + i, 0, V(c)[1][0], 8, .5, .35, att=.1)
    p.line('vln', 36, B, .85, 1.55); p.line('horn', 36, B, .7, .85, -12)
    # the road goes on
    for i, c in enumerate((Em, C, Am, D)): bed(44 + i, c, .42 - .02 * i, .45); walk(44 + i, c, .48); drums(44 + i, .58 - .04 * i)
    p.line('oca', 44, '-:2 F#5:1 B4:1 G5:4 | -:8 | -:2 D5:1 A4:1 E5:4 | -:8', .5, .5)
    return p.mix.master(2.6, low=2.2, air=.6)


def summon(choir=None, gain=None):
    """Calm all the way, with no tune (Kyle: a background beat and emotional resonance, the feeling of 1:20 in the first draft, which is in git).
    Harp over warm strings, a soft glow, a few hand chimes, and a slow heartbeat. Steps are eighths; waves of 4 bars. No falling chimes."""
    p = Piece(.415, 8, 24, 1.15)
    deep = Hits(ETH + 'mallet/*_mf_*.wav'); heart = Hits(ETH + 'hand/*_pp_*.wav', ETH + 'hand/*_p_*.wav')
    C = {'Cl': ('C2', 'C3 G3 B3 E4 G4 B4 E5 G5'), 'Em': ('E2', 'E3 B3 D4 G4 B4 D5 G5 B5'), 'G': ('G1', 'G2 D3 B3 D4 A4 B4 D5 A5'), 'DF': ('F#2', 'F#3 A3 D4 F#4 A4 D5 F#5 A5'),
         'Am': ('A1', 'A2 E3 B3 C4 E4 B4 C5 E5'), 'Ds': ('D2', 'D3 A3 D4 G4 A4 D5 G5 A5')}
    def wave(b, chords, chimes):
        for i, (c, f) in enumerate(zip(chords, (.88, 1., .95, .8))):
            bs, t = n(C[c][0]), [n(x) for x in C[c][1].split()]; v = .44 * f
            for st, k in enumerate((0, 2, 1, 3, 4, 3, 5, 6)):
                if i == 3 and st > 4: break      # each wave breathes out
                p.play('harp', b + i, st, t[k], 8, v * (1 if st in (0, 4) else .82), .8)
            e = dict(att=1.1, swell=.25)
            p.play('cb', b + i, 0, bs, 8.8, v * .85, .75, **e); p.play('vc', b + i, 0, t[0], 8.8, v * .88, .48, **e)
            p.play('vla', b + i, 0, t[2], 8.8, v * .88, .46, **e); p.play('vla', b + i, 0, t[3], 8.8, v * .88, .42, **e)
            p.play('glow', b + i, 0, t[4], 8, v * .8, .34, att=.9)
            # the heartbeat: one soft double beat a bar. (Not HDrumL_Hand: it is a rub, and swooshes; Kyle, 2 Jan.)
            p.drum(deep, b + i, 0, .42, 1.25, 0, .3, -2); p.drum(heart, b + i, 1, .4, .6, 0, .3, -3)
        for bar, st, m in chimes: p.play('chime', b + bar, st, n(m), 14, .52, .5)
    if choir in ('sing', 'bed', 'voices'):   # chords that fit the motif while it is sung
        if choir == 'voices': real, wave = wave, lambda *a: None
        wave(0, ('G', 'Cl', 'DF', 'Em'), ((3, 4, 'B5'),))
        wave(4, ('DF', 'Cl', 'Em', 'G'), ((3, 4, 'G5'),))
        wave(8, ('Cl', 'G', 'Am', 'Ds'), ((0, 4, 'E5'), (2, 0, 'B5')))
        wave(12, ('G', 'Cl', 'DF', 'Em'), ((3, 4, 'B5'),))
        wave(16, ('DF', 'Cl', 'Em', 'G'), ((3, 4, 'G5'),))
        wave(20, ('Am', 'Em', 'Cl', 'Ds'), ((0, 4, 'E5'), (2, 0, 'G5')))
        if choir == 'bed': out = p.mix.master(4.2, low=1.6, air=1.0); return out, p.mix.gain
        aah, ooh = Choir('choir_aahs'), Choir('voice_oohs')
        def sing(K, bar, text, lv, g, pan=0., sh=0):
            st = 0; ns = [w.split(':') for w in text.replace('|', ' ').split()]
            for i, (m, d) in enumerate(ns):
                d = float(d)
                if m != '-':
                    fresh = i == 0 or ns[i - 1][0] == '-'; last = i == len(ns) - 1 or ns[i + 1][0] == '-'
                    y = K.note(n(m) + sh, d * p.u + (0 if last else .12), lv, att=.55 if fresh else .28, rel=1.6 if last else .45)
                    if len(y) > 2.5 * SR: y = y * (1 + .22 * np.sin(np.linspace(0, np.pi, len(y))))[:, None]   # long notes open and close
                    p.mix.put(p.t(bar, st), y, g * (1.25 if d <= 2 else 1), pan, .8, .12, 'choir')
                st += d
        A = '-:2 F#5:2 B4:4 | G5:8 | B4:2 F#5:2 E5:2 D5:2 | B4:6 -:2'
        B = '-:2 D5:2 A4:4 | E5:8 | B5:2 A5:2 G5:4 | D5:3 C5:1 B4:3 -:1'
        sing(aah, 0, A, .52, .98); sing(ooh, 0, A, .5, .32)
        sing(aah, 4, B, .52, .98); sing(ooh, 4, B, .5, .32)
        # it never stops for long, because it can be faded in at any moment (Kyle: silent in the menu, rising on a summon)
        sing(aah, 8, '-:2 F#5:2 B4:4 | G5:8 | -:2 D5:2 A4:4 | D5:6 -:2', .5, .8)
        for v, t in enumerate(('E5:8 | D5:8 | E5:8 | G4:6 -:2', 'B4:16 | C5:8 | A4:6 -:2', 'G4:30 -:2')): sing(ooh, 8, t, .42, .3, (-.3, 0, .3)[v])
        sing(aah, 12, A, .58, 1.0); sing(ooh, 12, A, .5, .3)
        sing(ooh, 12, '-:2 D5:2 G4:4 | E5:8 | F#4:2 D5:2 A4:4 | G4:6 -:2', .5, .34, -.35); sing(ooh, 12, '-:2 G4:2 D4:4 | G4:8 | D4:8 | E4:6 -:2', .5, .32, .35)
        sing(aah, 16, B, .6, 1.0); sing(ooh, 16, B, .5, .3)
        sing(ooh, 16, '-:2 A4:2 F#4:4 | G4:8 | G5:2 F#5:2 E5:4 | B4:4 G4:3 -:1', .52, .34, -.35); sing(ooh, 16, '-:2 F#4:2 D4:4 | E4:8 | G4:8 | D4:7 -:1', .5, .32, .35)
        sing(aah, 20, 'E5:8 | G5:8 | E5:8 | D5:6 -:2', .48, .7)
        for v, t in enumerate(('C5:8 | B4:16 | A4:6 -:2', 'G4:30 -:2')): sing(ooh, 20, t, .44, .34, (-.3, .3)[v])
        if choir == 'voices': return p.mix.master(4.2, low=0, air=.6, gain=gain)
        return p.mix.master(4.2, low=1.6, air=1.0)
    wave(0, ('G', 'DF', 'Cl', 'Ds'), ((0, 4, 'D5'), (2, 0, 'B5')))
    wave(4, ('G', 'DF', 'Em', 'Cl'), ((1, 0, 'A5'), (3, 4, 'G5')))
    wave(8, ('Cl', 'G', 'Am', 'Ds'), ((0, 4, 'E5'), (2, 0, 'B5')))
    wave(12, ('G', 'DF', 'Cl', 'Ds'), ((1, 0, 'D5'), (2, 4, 'E5'), (3, 4, 'A5')))
    wave(16, ('Em', 'Cl', 'G', 'DF'), ((0, 4, 'B5'), (2, 0, 'D5')))
    wave(20, ('Am', 'Em', 'Cl', 'Ds'), ((0, 4, 'E5'), (2, 0, 'G5')))
    if choir:   # soft held chords, each voice keeping its note when the next chord shares it; a breath between waves
        G = {'ooh': .36, 'aah': .44}[choir]
        K = Choir({'ooh': 'voice_oohs', 'aah': 'choir_aahs'}[choir])
        V = {'G': ('G4', 'B4', 'D5'), 'DF': ('F#4', 'A4', 'D5'), 'Cl': ('G4', 'B4', 'E5'), 'Ds': ('G4', 'A4', 'D5'), 'Em': ('G4', 'B4', 'E5'), 'Am': ('G4', 'C5', 'E5')}
        sung = ('G', 'DF', 'Cl', 'Ds', 'G', 'DF', 'Em', 'Cl', 'Cl', 'G', 'Am', 'Ds', 'G', 'DF', 'Cl', 'Ds', 'Em', 'Cl', 'G', 'DF', 'Am', 'Em', 'Cl', 'Ds')
        for w in range(6):
            bars = sung[w * 4:w * 4 + 4]; lv = (.42, .5, .55, .46, .58, .48)[w]
            for v in range(3):
                i = 0
                while i < 4:
                    j = i
                    while j + 1 < 4 and V[bars[j + 1]][v] == V[bars[i]][v]: j += 1
                    last = j == 3; d = (j - i + 1) * 8 - (1.5 if last else 0)
                    y = K.note(n(V[bars[i]][v]), d * p.u, lv * (1, .9, .85)[v], att=1.5 if i == 0 else .7, rel=1.8 if last else .9)
                    p.mix.put(p.t(w * 4 + i), y, G, 0, .8, 0, 'choir'); i = j + 1
            if w in (2, 4):   # one high voice, very far off
                for i, m in ((0, 'B5'), (2, 'G5')): p.mix.put(p.t(w * 4 + i), K.note(n(m), 14 * p.u, .34, att=2.2, rel=2.), G * .8, 0, .95, 0, 'choir')
    return p.mix.master(4.2, low=1.6, air=1.0)


def lodge():
    """Kyle's motif as a lullaby by the fire: 70 beats a minute, G major, softly picked harp, a low clarinet, then friends humming along.
    Mellow and close, no drums, no big moment. Steps are eighths."""
    p = Piece(60 / 70 / 2, 8, 28, .85, first=4)
    C = {'G': 'G2 D3 B3 D4 G4', 'Gm7': 'G2 D3 B3 F#4 A4', 'Em': 'E2 B2 G3 D4 G4', 'C': 'C3 G3 B3 E4 G4', 'GB': 'B2 G3 D4 G4 B4', 'Am': 'A2 E3 C4 G4 B4', 'Ds': 'D3 A3 C4 G4 A4', 'D': 'D3 A3 C4 F#4 A4', 'Cm': 'C3 G3 D#4 G4 A4'}
    T = {k: [n(x) for x in v.split()] for k, v in C.items()}

    def pick(b, c, v=.46, end=False):   # fingers on strings: thumb on 1 and 3, the others between
        t = T[c]
        for st, k, a in ((0, 0, 1.1), (1, 2, .7), (2, 3, .8), (3, 2, .65), (4, 1, .95), (5, 3, .7), (6, 4, .75), (7, 3, .6)):
            if end and st > 4: break
            p.play('harp', b, st, t[k], 6, v * a, .50, jitter=.014, bright=1500, att=.022)   # fingertips, not nails
    def warm(b, c, v=.34, g=.34):   # a blanket of low strings, hardly there
        t = T[c]
        for who, m in (('vc', t[0]), ('vla', t[2]), ('vla', t[3])): p.play(who, b, 0, m, 8.7, v, g, att=.7, swell=.15, bright=1100)
        p.play('cb', b, 0, t[0] - 12 if t[0] >= 43 else t[0], 8.7, v, g * .8, att=.7, bright=900)
    def sing(K, bar, text, lv, g, pan=0., sh=0):
        st = 0; ns = [w.split(':') for w in text.replace('|', ' ').split()]
        for i, (m, d) in enumerate(ns):
            d = float(d)
            if m != '-':
                fresh = i == 0 or ns[i - 1][0] == '-'; last = i == len(ns) - 1 or ns[i + 1][0] == '-'
                y = K.note(n(m) + sh, d * p.u + (0 if last else .1), lv, att=.4 if fresh else .25, rel=1.1 if last else .4)
                p.mix.put(p.t(bar, st), y, g * (1.15 if d <= 2 else 1), pan, .45, .1, 'hum')
            st += d
    TUNE = '-:2 F#5:2 B4:4 | G5:7 -:1 | B4:2 F#5:2 E5:2 D5:2 | B4:7 -:1 | -:2 D5:2 A4:4 | E5:7 -:1 | B5:2 A5:2 G5:2 D5:2 | D5:2 C5:1 B4:5'
    HT = ['G', 'Em', 'C', 'GB', 'Am', 'C', 'Ds', 'G']
    BR = 'E5:3 D5:1 G4:4 | D5:3 C5:1 A4:4 | B4:4 D5:4 | G4:7 -:1 | C5:3 B4:1 E5:4 | D5:4 A4:4 | B4:8 | -:8'
    HB = ['C', 'Cm', 'GB', 'Em', 'Am', 'Ds', 'G', 'Gm7']
    # a short opening with no tune (Kyle: the plucking was too strong, and no melody yet)
    for i, c in enumerate(('G', 'Em', 'C', 'Ds')): pick(4 + i, c, .40 + .01 * i); warm(4 + i, c, .34, .46)
    # someone joins in, low
    for i, c in enumerate(HT): pick(8 + i, c, .46); warm(8 + i, c, .36, .48)
    p.line('cl', 8, TUNE, .5, .62, -12, bright=2200)
    for b, m in ((9, 'D5'), (11, 'G5'), (13, 'E5'), (15, 'D5')): p.play('folk', b, 4, n(m), 6, .42, .42, bright=1900, att=.02)
    # and then the friends hum along
    hum = Choir('voice_oohs')
    for i, c in enumerate(HB): pick(16 + i, c, .46, i == 7); warm(16 + i, c, .38, .5)
    sing(hum, 16, BR, .48, 1.15); p.line('cl', 16, 'C4:8 | D#4:4 C4:4 | D4:8 | B3:7 -:1 | E4:8 | C4:4 D4:4 | D4:8 | -:8', .4, .34, 0, bright=1600)
    sing(hum, 16, 'G4:8 | G4:8 | G4:8 | E4:7 -:1 | G4:8 | G4:4 F#4:4 | G4:8', .42, .34, -.35)
    # the fire burns down
    for i, c in enumerate(('C', 'GB', 'Am', 'D')): pick(24 + i, c, .42 - .02 * i); warm(24 + i, c, .34, .46)
    sing(hum, 24, '-:2 F#4:2 B4:4 | G4:7 -:1', .44, .8)
    for st, m in ((2, 'D5'), (4, 'A4')): p.play('folk', 26, st, n(m), 6, .5, .7, bright=2000, att=.02)
    p.play('folk', 27, 0, n('E5'), 7, .5, .7, bright=2000, att=.02)
    return p.mix.master(1.9, low=.7, air=.6)


def city_day(festival=False):
    """Tonatitlan by day: the capital of the world, bustling (Kyle: drums, higher energy). 4/4 at 122, G major, drums first, in a
    three-three-two drive, a line of five drummers and a giant bass drum; flutes, then horns, then the whole city on the motif. Steps are eighths.
    The map's version has fewer drummers and a quiet middle by the canals, because people stay there; festival=True is the full size, with
    the drummers' turn instead."""
    S = 1. if festival else .66; F = 32 if festival else 40   # the size of the drum line; the bar the whole city comes in
    p = Piece(60 / 122 / 2, 8, F + 14, .6)
    C = {'G': 'G2 D3 B3 D4 G4 B4', 'Em': 'E2 B2 G3 B3 E4 G4', 'C': 'C3 G3 C4 E4 G4 C5', 'D': 'D3 A3 D4 F#4 A4 D5', 'Am': 'A2 E3 A3 C4 E4 A4', 'GB': 'B2 G3 B3 D4 G4 B4'}
    T = {k: [n(x) for x in v.split()] for k, v in C.items()}
    big = Hits(ETH + 'mallet/*_ff_*.wav', ETH + 'mallet/*_f_*.wav'); mid = Hits(ETH + 'mallet/*_mf_*.wav', ETH + 'sticks/*_mf_*.wav'); stick = Hits(ETH + 'sticks/*_f_*.wav')
    con = Hits(MEM + 'Conga/Conga_HitN_v2*.wav'); qui = Hits(MEM + 'Conga/Quinto_HitN_v2*.wav'); tum = Hits(MEM + 'Conga/Tumba_HitN_v3*.wav')
    log1 = Hits(PERC + 'varWood/log_drum/slitdrum1_*f_*.wav'); log2 = Hits(PERC + 'varWood/log_drum/slitdrum2_*f_*.wav')
    clap = Hits(SI + 'Claps/Clap_rr*.wav'); shk = Hits(SI + 'Shaker, Small/Mid_ShakerHighFaster*.wav'); crash = Hits(SI + 'Suspended Cymbal 1/susCymb1_hit_f1.wav'); cresc = Hits(SI + 'Suspended Cymbal 1/susCymb1_cresc_2s.wav')

    gran = Hits(MEM + 'Bass Drum 2/bassdrum_hit_ff*.wav', MEM + 'Bass Drum 2/bassdrum_hit_f.wav')
    def troop(b, st, v, g, men=5, tune=1.):
        g *= S; men = men if festival else 3
        """A line of drummers, side by side: nobody quite together, no two drums tuned the same."""
        for j in range(men):
            p.drum(big if j % 2 == 0 else stick, b, st + rng.uniform(0, .045), v * rng.uniform(.9, 1.), g * (1.25 if j % 2 == 0 else 1.9), (j / (men - 1) * 2 - 1) * .75, .38, tune + (-3, 1, -1, 3, -5, 0, 2)[j])
    rimshot = Hits(ETH + 'EthnicLargeStick_rimshot*.wav')
    def deep(b, st, v, g): p.drum(gran, b, st, v, g * S, 0, .3, -2, 1.3)

    def drums(b, lv=1., full=True):
        odd = b % 2
        if full: troop(b, 0, 1., 1.1 * lv); p.drum(rimshot, b, 0, .9, .5 * lv * S, -.2, .3); p.drum(rimshot, b, 6, .8, .36 * lv * S, .2, .3); troop(b, 3, .8, .58 * lv, 4, 2); troop(b, 6, .85, .64 * lv, 4, 2); deep(b, 0, .9, 1.5 * lv); deep(b, 6, .7, .8 * lv)
        else: p.drum(big, b, 0, .85, 1.3 * lv, 0, .3); p.drum(mid, b, 3, .7, .95 * lv, .08, .3, 2); p.drum(mid, b, 6, .75, 1. * lv, .08, .3, 2); deep(b, 0, .7, .9 * lv)
        if odd: p.drum(mid, b, 7, .6, .6 * lv, .08, .3, 3)
        for st, h, v in ((1, qui, .5), (1.5, qui, .4), (2, con, .65), (4, tum, .7), (4.5, con, .4), (5, qui, .6), (5.5, qui, .45), (7, con, .6), (7.5, con, .5)): p.drum(h, b, st, v, .42 * lv, .35 if h is qui else .2, .18)
        for st, h in ((0, log1), (1.5, log2), (3, log1), (5, log2)) if odd else ((0, log1), (3, log2), (4, log1), (6.5, log2)): p.drum(h, b, st, .6, .24 * lv, -.45, .25)
        for i in range(16): p.drum(shk, b, i / 2, .7 if i % 4 == 2 else .4, .15 * lv, .5, .12)
        if full: p.drum(clap, b, 2, .7, .34 * lv, -.2, .35); p.drum(clap, b, 6, .8, .42 * lv, -.2, .35); p.drum(stick, b, 4, .5, .3 * lv, .1, .3)
    def fill(b, lv=1.):
        for i, (h, v, t) in enumerate(((qui, .6, 0), (con, .6, 0), (con, .65, 0), (tum, .7, 0), (stick, .6, 2), (stick, .7, 0), (mid, .8, 2), (big, .9, 0))): p.drum(h, b, 4 + i / 2, v, .75 * lv, .3 - .07 * i, .3, t)
        for i in range(4, 8): troop(b, 4 + i / 2, .6 + .09 * (i - 4), .55 * lv, 4, 7 - i)   # the whole line runs up to it
    def bass(b, c, v=.6):
        t = T[c]; r = t[0]; fifth = t[1] if t[1] - r < 9 else t[1] - 12
        for st, m, a in ((0, r, 1.1), (3, r, .85), (4, fifth, .8), (6, r, .95), (7, fifth, .7)): p.play('cpz', b, st, m, 2, v * a, .62); p.play('bpz', b, st, r - 12 if r - 12 >= 28 else r, 2, v * a, .5) if st in (0, 3, 6) else None
    def drive(b, c, v=.45):   # short bowed strings, accents on 0 3 6
        t = T[c]
        for i in range(8):
            a = 1.15 if i in (0, 3, 6) else .62
            p.play('cspic', b, i, t[1] if i in (0, 3, 6) else t[2], 1, v * a, .6); p.play('aspic', b, i, t[(3, 2, 3, 4, 3, 2, 4, 3)[i]], 1, v * a, .5)
    def strum(b, c, v=.5):
        t = T[c]
        for st, a in ((0, .9), (1.5, .6), (3, .9), (5, .6), (6, .9), (7, .55)):
            for j, k in enumerate((2, 3, 4)): p.play('strum', b, st + j * .07 + .001, t[k], 1.5, v * a, .26)
    def brass(b, c, v=.55, g=.34):
        t = T[c]
        for st, d in ((0, 2.6), (3, 2.6), (6, 1.9)): p.play('tbn', b, st, t[1] if t[1] < 62 else t[1] - 12, d, v, g); p.play('tbn', b, st, t[2] if t[2] < 64 else t[2] - 12, d, v, g); p.play('horn', b, st, t[3], d, v, g * 1.1)
    def warm(b, c, v=.42, g=.4):
        t = T[c]
        for who, m in (('vc', t[0]), ('vla', t[2]), ('vla', t[3])): p.play(who, b, 0, m, 8.3, v, g, att=.2, swell=.1)

    A = 'F#5:1 B4:1 G5:3 F#5:1 G5:1 A5:1 | B5:3 A5:1 G5:2 E5:2 | B4:1 F#5:1 E5:2 D5:1 E5:1 G5:2 | F#5:6 -:2 | D5:1 A4:1 E5:3 D5:1 E5:1 F#5:1 | G5:3 F#5:1 E5:2 C5:2 | B5:2 A5:1 G5:1 F#5:1 E5:1 D5:2 | G5:6 -:2'
    HA = ['G', 'Em', 'C', 'D', 'Am', 'C', 'D', 'G']
    B = 'G5:4 E5:2 G5:2 | A5:4 F#5:2 A5:2 | B5:3 A5:1 G5:4 | D5:6 -:2 | E5:2 G5:2 C6:4 | B5:3 A5:1 G5:4 | A5:3 G5:1 E5:2 G5:2 | A5:6 -:2'
    HB = ['C', 'D', 'Em', 'GB', 'C', 'G', 'Am', 'D']
    # the drums wake the city
    for i in range(4): drums(i, .8 + .05 * i, i > 1); bass(i, 'G' if i < 2 else 'C' if i == 2 else 'D', .5) if i else None
    fill(3, .8)
    # the markets open
    for i, c in enumerate(HA): b = 4 + i; drums(b, .7); bass(b, c); strum(b, c)
    p.line('sop', 4, A, .8, .72, art=.9); p.line('fl', 4, A, .7, .46, art=.94)
    fill(11, .9)
    # the horns of the great temple
    for i, c in enumerate(HA): b = 12 + i; drums(b, .74); bass(b, c, .65); drive(b, c, .46); warm(b, c, .38, .3)
    p.line('horn', 12, A, .86, 1.5, -12, art=.95); p.line('tbn', 12, A, .5, .3, -12, art=.95)
    p.line('sop', 15, '-:4 D5:1 E5:1 F#5:1 A5:1 | -:24 | -:2 D5:1 G5:1 B5:3 -:1', .65, .34, art=.85)
    fill(19)
    # the whole lake seen from the causeway
    p.drum(crash, 20, 0, .8, .26, .1, .4)
    for i, c in enumerate(HB): b = 20 + i; drums(b, .88); bass(b, c, .68); drive(b, c, .48); brass(b, c); warm(b, c, .5, .42)
    p.line('vln', 20, B, .8, 1.95, art=.97); p.line('vln', 20, B, .6, .5, -12, art=.97)
    def temple(b, c, v, g):   # long golden chords from the great horns (Kyle: not a crowd singing)
        t = T[c]
        for who, m, pan in (('horn', t[1] + (12 if t[1] < 50 else 0), 1), ('horn', t[3], 1), ('horn', t[4] if t[4] < 72 else t[4] - 12, .85), ('tbn', t[2] if t[2] < 62 else t[2] - 12, .9), ('tuba', t[0], .8)):
            p.play(who, b, 0, m, 8.1, v, g * pan, att=.09, swell=.25)
    for i, c in enumerate(HB): temple(20 + i, c, .66, .42)
    if festival:
        # the drummers' turn
        for i in range(4): drums(28 + i, 1.2); troop(28 + i, 4.5, .7, .5, 4, 4); troop(28 + i, 7, .75, .55, 4, 5); bass(28 + i, ('Em', 'Em', 'C', 'D')[i], .55)
        for b in (28, 30): p.line('horn', b, 'F#4:1 B3:1 G4:4 -:2', .75, .8, art=.95)
        for b in (29, 31): p.line('sop', b, '-:1 F#5:1 B4:1 G5:4 -:1', .75, .42, art=.9)
        fill(31, 1.2); p.drum(cresc, 31, 0, .8, .26, .1, .4)
    else:
        # a quiet canal, one street away
        def soft(b, lv=1.):
            for st, h, v in ((0, tum, .5), (2, con, .4), (3, qui, .35), (4, tum, .4), (6, con, .45), (7, qui, .35)): p.drum(h, b, st, v, .4 * lv, .25, .3)
            for st in (0, 2, 4, 6): p.drum(shk, b, st, .4, .11 * lv, .5, .2)
        for i, c in enumerate(('Em', 'C', 'Am', 'C', 'GB', 'Em', 'C', 'D')):
            b = 28 + i; soft(b, 1.9); warm(b, c, .42, 1.0); t = T[c]; p.play('cpz', b, 0, t[0], 4, .45, 1.2)
            for st, k in enumerate((1, 2, 3, 4, 3, 4, 5, 4)): p.play('harp', b, st, t[k], 5, .38 if st % 4 else .44, .95, bright=2200, att=.012)
        p.line('oca', 28, '-:2 F#5:2 B4:4 | G5:7 -:1 | -:2 D5:2 A4:4 | E5:7 -:1 | B4:2 F#5:2 E5:2 D5:2 | B4:7 -:1 | -:2 E5:2 G5:4 | F#5:6 -:2', .66, 1.15)
        # and back out into the crowd
        for i, c in enumerate(('Em', 'C', 'D', 'D')): b = 36 + i; drums(b, .72 + .08 * i, i > 1); bass(b, c, .5 + .04 * i); drive(b, c, .34 + .05 * i); warm(b, c, .42, .36)
        p.line('horn', 36, 'F#4:1 B3:1 G4:5 -:1 | -:8 | D4:1 A3:1 F#4:5 -:1 | A4:6 -:2', .72, 1.1, art=.95); p.line('sop', 37, '-:1 F#5:1 B4:1 G5:4 -:1', .7, .45, art=.9)
        fill(39, 1.); p.drum(cresc, 39, 0, .8, .26, .1, .4)
    # everybody
    p.drum(crash, F, 0, .9, .3, -.1, .4)
    for i, c in enumerate(HA): b = F + i; drums(b, 1.08); bass(b, c, .7); drive(b, c, .5); warm(b, c, .5, .4); p.play('tuba', b, 0, T[c][0], 3, .6, .35); p.play('tuba', b, 4, T[c][0], 3, .55, .3)
    for i, c in enumerate(HA): temple(F + i, c, .72, .46); brass(F + i, c, .6, .36)
    p.line('horn', F, A, .9, 1.7, -12, art=.95); p.line('tpt', F, A, .88, 1.2, -12, art=.93); p.line('vln', F, A, .82, 1.8, art=.95); p.line('sop', F, A, .75, .26, art=.9)
    fill(F + 7)
    for i, c in enumerate(('Em', 'C', 'Am', 'D', 'C', 'D')): b = F + 8 + i; drums(b, 1.05 - .05 * i, i < 4); bass(b, c, .62); strum(b, c, .5) if i > 1 else drive(b, c, .46)
    p.line('vln', F + 8, 'B5:3 A5:1 G5:4 | E5:3 F#5:1 G5:4 | E5:3 D5:1 C5:4 | D5:6 -:2', .62, .8, to=.5, art=.97)
    fill(F + 13, .9)
    return p.mix.master(1.5, target=-15.5, drive=1.25, low=.85, air=.9)


def tavern():
    """The song everybody knows: the motif with a swing, 4/4 at 112, G major. Friends take turns (clarinet, soft fiddle, flute), the room
    stomps on one and three and claps on two and four. Steps are eighths, the off ones late."""
    p = Piece(60 / 112 / 2, 8, 42, .42)
    P0 = p.t; p.t = lambda bar, step=0: P0(bar, step + (.30 if float(step).is_integer() and int(step) % 2 else 0))
    C = {'G': 'G2 D3 B3 D4 G4 B4', 'Em': 'E2 B2 G3 B3 E4 G4', 'C': 'C3 G3 C4 E4 G4 C5', 'D': 'D3 A3 C4 F#4 A4 D5', 'Am': 'A2 E3 A3 C4 E4 A4'}
    T = {k: [n(x) for x in v.split()] for k, v in C.items()}
    boot = Hits(ETH + 'mallet/*_mf_*.wav', ETH + 'hand/*_f_*.wav'); clap = Hits(SI + 'Claps/Clap_rr*.wav'); solo = Hits(SI + 'Claps/SoloClap_vl[34].wav'); tamb = Hits(SI + 'Tambourine 1/Tamb1_Hit*.wav')
    pot = Hits(PERC + 'varWood/log_drum/slitdrum2_*f_*.wav'); pot2 = Hits(PERC + 'varWood/log_drum/slitdrum1_*f_*.wav'); wood = Hits(PERC + 'varWood/wood_click_mp.wav'); shk = Hits(SI + 'Shaker, Small/Mid_ShakerLowFaster*.wav')
    bh = Hits(MEM + 'Bongos/BongoH_Hit1_v2*.wav'); bl = Hits(MEM + 'Bongos/BongoL_Hit1_v2*.wav')

    def room(b, lv=1., claps=True):
        for st, v in ((0, .85), (4, .75)):      # boots on the boards, never quite together
            for j in range(3): p.drum(boot, b, st + rng.uniform(.001, .09), v, .55 * lv, (-.5, 0, .5)[j], .2, (0, -2, 2)[j])
        if b % 4 == 3: p.drum(boot, b, 7, .6, .6 * lv, 0, .2)
        if claps:
            for st in (2, 6):
                p.drum(clap, b, st + .001, .8, .55 * lv, -.3, .25); p.drum(solo, b, st + rng.uniform(.02, .08), .7, .3 * lv, .4, .25)
            p.drum(tamb, b, 6, .5, .14 * lv, .5, .2)
        for st, h in ((0, pot2), (3, pot), (5, pot), (6, pot2)) if b % 2 else ((1, pot), (3, pot), (4, pot2), (7, pot)): p.drum(h, b, st, .55, .2 * lv, -.45, .2)
        for st in range(8): p.drum(shk, b, st, .6 if st % 2 else .4, .15 * lv, .5, .1)
        p.drum(bl, b, 3, .5, .22 * lv, .3, .2); p.drum(bh, b, 7, .5, .22 * lv, .35, .2)
    def band(b, c, v=.55, strum=True, mar=True):
        t = T[c]; r = t[0]; f = t[1] if t[1] - r < 9 else t[1] - 12
        for st, m, a in ((0, r, 1.1), (2, r + 4 if c in ('G', 'C', 'D') else r + 3, .7), (4, f, 1.), (6, f + 2 if b % 2 else r, .75)):   # a walking bass with a grin
            p.play('bpz', b, st, m if m < 50 else m - 12, 2, v * a, .7); p.play('cpz', b, st, m, 2, v * a * .7, .34)
        if strum:
            for st, a in ((2, .95), (3, .55), (6, 1.), (7, .55)):
                for j, k in enumerate((2, 3, 4)): p.play('strum', b, st + j * .05 + .001, t[k], 1.2, v * a, .34)
        if mar:
            for st, k in ((1, 3), (3, 4), (5, 3), (7, 5)): p.play('mar', b, st, t[k], 1.5, v * .8, .42)
    def soft(b, c, v=.34, g=.3):
        t = T[c]
        for who, m in (('vc', t[1]), ('vla', t[2]), ('vla', t[3])): p.play(who, b, 0, m, 8.2, v, g, att=.2, bright=1800)

    A = 'F#5:1 B4:1 G5:2 G5:1 A5:1 B5:2 | A5:1 G5:1 E5:2 -:2 D5:1 E5:1 | B4:1 F#5:1 E5:1 D5:1 E5:2 G5:2 | F#5:1 E5:1 D5:4 -:2 | D5:1 A4:1 E5:2 E5:1 F#5:1 G5:2 | A5:1 G5:1 E5:2 C5:2 E5:2 | B5:1 A5:1 G5:1 F#5:1 E5:1 D5:1 A4:2 | B4:1 D5:1 G5:4 -:2'
    HA = ['G', 'Em', 'C', 'D', 'Am', 'C', 'D', 'G']
    CALL = 'G5:1 G5:1 A5:1 G5:1 E5:2 -:2 | -:8 | D5:1 D5:1 E5:1 D5:1 B4:2 -:2 | -:8 | A5:1 A5:1 B5:1 A5:1 G5:2 E5:2 | D5:2 G5:2 B5:4 | A5:1 G5:1 F#5:1 E5:1 D5:2 F#5:2 | G5:4 -:4'
    BACK = '-:8 | E4:1 E4:1 F#4:1 E4:1 C4:2 -:2 | -:8 | B3:1 B3:1 D4:1 E4:1 G4:2 -:2 | -:8 | -:8 | -:8 | -:4 G4:1 G4:1 G4:2'
    HB = ['C', 'C', 'G', 'Em', 'C', 'G', 'D', 'G']
    # somebody starts stamping
    for i in range(4): room(i, .75 + .08 * i, i > 0); band(i, ('G', 'G', 'C', 'D')[i], .5, i > 2, False) if i > 1 else None
    # the first to play
    for i, c in enumerate(HA): room(4 + i, .9); band(4 + i, c, .5)
    p.line('cl', 4, A, .66, .85, -12, art=.86, bright=4200)
    # the next one shows off
    for i, c in enumerate(HA): room(12 + i, .95); band(12 + i, c, .55); soft(12 + i, c)
    p.line('fid', 12, A, .72, .85, art=.88, bright=2400)
    p.line('cl', 13, '-:4 G4:1 A4:1 B4:2 | -:16 | -:2 A4:1 B4:1 D5:2 -:2 | -:16 | -:4 D4:1 F#4:1 A4:2', .55, .4, art=.85, bright=3000)
    # one calls, the table answers
    for i, c in enumerate(HB): room(20 + i, 1.); band(20 + i, c, .58); soft(20 + i, c, .38, .36)
    p.line('sop', 20, CALL, .8, .62, art=.84); p.line('fl', 20, CALL, .7, .3, art=.9)
    for w, g in (('cl', .8), ('horn', .5), ('tbn', .36)): p.line(w, 20, BACK, .66, g, art=.84)
    # only boots, claps and the marimba
    for i, c in enumerate(('Em', 'C', 'Em', 'D')): room(28 + i, 1.15); band(28 + i, c, .5, False, False)
    p.line('mar', 28, 'F#4:1 B3:1 G4:2 -:1 F#4:1 G4:1 B4:1 | G4:1 E4:1 C4:2 -:4 | F#4:1 B3:1 G4:2 -:1 B4:1 A4:1 G4:1 | F#4:1 A4:1 D5:1 F#5:1 A5:2 -:2', .75, 1.1, art=1); p.line('kal', 28, 'F#5:1 B4:1 G5:2 -:1 F#5:1 G5:1 B5:1 | G5:1 E5:1 C5:2 -:20', .7, .4, art=1)
    for k in range(6): p.drum(boot, 31, 5 + k * .5, .5 + .07 * k, .6, 0, .2, k % 3)
    # everybody knows this one
    for i, c in enumerate(HA): room(32 + i, 1.15); band(32 + i, c, .64); soft(32 + i, c, .45, .42)
    p.line('fid', 32, A, .75, .8, art=.88, bright=2400); p.line('sop', 32, A, .8, .5, art=.84); p.line('cl', 32, A, .7, .75, -12, art=.86, bright=4200); p.line('horn', 32, A, .6, .4, -12, art=.86)
    for i, c in enumerate(('C', 'D')): room(40 + i, 1. - .1 * i); band(40 + i, c, .55)
    p.line('cl', 40, 'E4:1 G4:1 C5:2 B4:1 A4:1 G4:2 | F#4:1 G4:1 A4:4 -:2', .55, .6, art=.86, bright=3000)
    return p.mix.master(1.05, low=.7, air=.7)


def your_room():
    """The Weaver's own room: the lodge lullaby's close cousin (4/4 at 68, warm strings, fingertip harp far back, low clarinet, humming),
    led by the summon's hand chimes: three notes that dip and reach. The motif only whispers under them, once. No drums, no plucked
    lead (Kyle: the thumb piano was too much; the chimes should matter more than the motif). Steps are eighths."""
    p = Piece(60 / 68 / 2, 8, 28, 1.)
    C = {'G': 'G2 D3 B3 D4 G4', 'DF': 'F#2 D3 A3 D4 A4', 'Em': 'E2 B2 G3 D4 G4', 'C': 'C3 G3 B3 E4 G4', 'GB': 'B2 G3 D4 G4 B4', 'Am': 'A2 E3 C4 G4 B4', 'Ds': 'D3 A3 C4 G4 A4'}
    T = {k: [n(x) for x in v.split()] for k, v in C.items()}

    def bed(b, c, v=.38, g=.5):
        t = T[c]
        for st, k, a in ((0, 0, 1.), (1, 2, .65), (2, 3, .75), (4, 1, .85), (5, 3, .65), (6, 4, .7)):   # fewer notes than the lodge, and further off
            p.play('harp', b, st, t[k], 7, .34 * a, .17, jitter=.014, bright=1000, att=.06)
        p.play('cb', b, 0, t[0] - 12 if t[0] >= 43 else t[0], 8.8, v, g * .85, att=.7, bright=900)
        for who, m in (('vc', t[0]), ('vla', t[2]), ('vla', t[3])): p.play(who, b, 0, m, 8.8, v, g, att=.7, swell=.15, bright=1150)
        p.play('glow', b, 0, t[4], 8, .34, .36, att=.9)
    # chimes that swell instead of being struck; the A5 recording has a loud wooden knock in it, so its neighbours sing that note
    I('chime'); soft = Inst(SI + 'Hand Chimes', kind='hit', rel=.6); [soft.z.pop(k) for k in list(soft.z) if k == 81]; soft.keys = sorted(soft.z); _i['swell'] = soft; PAN['swell'] = -.1; SEND['swell'] = .75
    def bells(b, notes, v=.5, g=.62):   # the summon's three notes
        for (st, m) in zip((2, 4, 8), notes.split()): p.play('swell', b, st, n(m), 14, v, g, jitter=.01, att=.16, bright=2600)
    def one(b, st, m, v=.45, g=.7): p.play('swell', b, st, n(m), 12, v, g * .75, att=.18, bright=2400)
    def sing(K, bar, text, lv, g, pan=0.):
        st = 0; ns = [w.split(':') for w in text.replace('|', ' ').split()]
        for i, (m, d) in enumerate(ns):
            d = float(d)
            if m != '-':
                fresh = i == 0 or ns[i - 1][0] == '-'; last = i == len(ns) - 1 or ns[i + 1][0] == '-'
                p.mix.put(p.t(bar, st), K.note(n(m), d * p.u + (0 if last else .1), lv, att=.7 if fresh else .35, rel=1.3 if last else .5), g, pan, .55, .1, 'hum')
            st += d

    ch = ['G', 'DF', 'C', 'GB',  'G', 'DF', 'Em', 'C',  'Am', 'C', 'GB', 'Ds',  'G', 'Em', 'C', 'GB',  'Am', 'C', 'Ds', 'G',  'C', 'GB', 'Am', 'Em',  'C', 'GB', 'Am', 'Ds']
    for i, c in enumerate(ch): bed(i, c, .36 + (.04 if 12 <= i < 24 else 0), .48 + (.06 if 12 <= i < 24 else 0))
    # the chimes, and room around them
    bells(0, 'A5 D5 B5'); one(2, 4, 'E5'); one(3, 4, 'D5')
    bells(4, 'A5 D5 B5'); bells(6, 'F#5 B4 G5')
    bells(8, 'B5 E5 C6'); bells(10, 'F#5 B4 G5', .56)
    # the motif, whispered under them
    p.line('cl', 12, '-:2 F#4:2 B3:4 | G4:7 -:1 | B3:2 F#4:2 E4:2 D4:2 | B3:7 -:1 | -:2 D4:2 A3:4 | E4:7 -:1 | -:2 B3:2 C4:2 D4:2 | B3:7 -:1', .44, .5, bright=1900)
    for b, st, m in ((13, 4, 'B5'), (15, 2, 'D5'), (15, 4, 'G5'), (17, 4, 'G5'), (19, 2, 'A5'), (19, 4, 'B5')): one(b, st, m, .5, .85)
    # the chimes again, with the friends humming far behind
    hum = Choir('voice_oohs')
    sing(hum, 20, 'G4:8 | G4:8 | G4:8 | G4:7 -:1', .42, .42, -.35); sing(hum, 20, 'B4:8 | D5:8 | C5:8 | B4:7 -:1', .42, .4, .35); sing(hum, 20, 'E4:8 | D4:8 | E4:8 | E4:7 -:1', .42, .36)
    bells(20, 'F#5 B4 G5'); bells(22, 'B5 E5 C6')
    bells(24, 'A5 D5 B5', .58); one(26, 4, 'E5', .42, .6); one(27, 4, 'A5', .4, .55)
    return p.mix.master(2.8, low=.7, air=.7)


def temple():
    """The Temple Steps: slow, huge, holy. 4/4 at 56, E minor opening to G. The great horns give the motif across a stone valley, a deep
    drum far off answers, low strings hold the ground, and a still middle near the altar. Steps are eighths."""
    p = Piece(60 / 56 / 2, 8, 22, 1.35)
    gran = Hits(MEM + 'Bass Drum 2/bassdrum_hit_mf*.wav', MEM + 'Bass Drum 2/bassdrum_hit_mp*.wav'); big = Hits(ETH + 'mallet/*_mf_*.wav')
    C = {'Em': 'E2 B2 E3 G3 B3 E4', 'C': 'C2 G2 E3 G3 C4 E4', 'G': 'G1 G2 D3 B3 D4 G4', 'Am': 'A1 A2 E3 A3 C4 E4', 'D': 'D2 A2 F#3 A3 D4 F#4', 'GB': 'B1 G2 D3 B3 D4 G4', 'Bm': 'B1 B2 F#3 B3 D4 F#4'}
    T = {k: [n(x) for x in v.split()] for k, v in C.items()}

    def ground(b, c, v=.4, g=.5, hi=False):
        t = T[c]; k = dict(att=1., swell=.15)
        p.play('cb', b, 0, t[0] if t[0] >= 28 else t[0] + 12, 9, v, g * 1.3, **k); p.play('vc', b, 0, t[1], 9, v, g, **k); p.play('vc', b, 0, t[2], 9, v, g * .7, **k)
        p.play('vla', b, 0, t[3], 9, v, g * .7, **k)
        if hi: p.play('vla', b, 0, t[4], 9, v, g * .8, **k); p.play('vln', b, 0, t[5] if t[5] >= 55 else t[5] + 12, 9, v, g * .6, **k)
    def brass(b, c, v=.45, g=.4):   # the great horns behind the one that sings
        t = T[c]; k = dict(att=.35, swell=.22)
        p.play('tuba', b, 0, t[0] if t[0] >= 29 else t[0] + 12, 8.4, v, g, **k)
        for m in (t[2], t[3]): p.play('tbn', b, 0, m, 8.4, v, g * .8, **k)
        p.play('horn', b, 0, t[4], 8.4, v, g * .8, **k)
    def heart(b, v=.6, g=1.):   # a drum as big as a house, a long way off
        p.drum(gran, b, 0, v, 1.1 * g, 0, .8, -3, 3.); p.drum(big, b, 0, v, .5 * g, 0, .9, -3)
        p.drum(gran, b, 5, v * .7, .7 * g, 0, .8, -3, 3.)

    # dawn on the lowest step: no tune yet, it leads into the motif (Kyle)
    for i, c in enumerate(('Em', 'Em', 'C', 'GB')): ground(i, c, .38 + .02 * i, .62)
    heart(0, .5); heart(1, .5); heart(2, .55); heart(3, .6)
    p.play('horn', 4, 4, n('B3'), 4, .8, 1.5, legato=True); p.play('cb', 4, 4, n('B1'), 4, .4, .4, att=.3)   # the dip has to be heard
    # the great horns
    for i, c in enumerate(('Em', 'Em', 'C', 'GB', 'Am', 'C', 'D', 'G')): ground(4 + i, c, .42, .5); brass(4 + i, c, .42 + .02 * i); heart(4 + i, .6, .85)
    p.line('horn', 4, '-:2 F#4:2 B3:4 | G4:8 | B3:2 F#4:2 E4:2 D4:2 | B3:8 | -:2 D4:2 A3:4 | E4:8 | B4:3 A4:1 G4:2 F#4:2 | G4:7 -:1', .62, 1.15, to=.75)
    # stillness by the altar
    for i, c in enumerate(('C', 'GB', 'Am', 'D')): ground(12 + i, c, .42, .8, True)
    hum = Choir('voice_oohs')
    for v, (notes, pan) in enumerate(((('E4', 'D4', 'E4', 'F#4'), -.4), (('G4', 'G4', 'A4', 'A4'), 0), (('B4', 'B4', 'C5', 'D5'), .4))):
        for i, m in enumerate(notes): p.mix.put(p.t(12 + i), hum.note(n(m), 8.2 * p.u, .42, att=1.1, rel=1.6), 1.15, pan, .9, .1, 'hum')
    p.line('oca', 12, '-:4 B4:4 | G5:7 -:1 | -:4 A4:4 | F#5:7 -:1', .6, .85)
    # the sun clears the temple
    heart(16, .8, 1.3)
    for i, c in enumerate(('G', 'C', 'Em', 'D')): ground(16 + i, c, .56, .55, True); brass(16 + i, c, .58, .46); heart(16 + i, .7) if i else None
    p.line('vln', 16, 'F#5:2 B4:2 G5:4 | G5:2 A5:2 B5:4 | B5:3 A5:1 G5:4 | F#5:8', .7, 1.2, art=1.02); p.line('horn', 16, 'F#4:2 B3:2 G4:4 | G4:2 A4:2 B4:4 | B4:3 A4:1 G4:4 | F#4:8', .72, 1.05, art=1.02)
    for i, c in enumerate(('C', 'GB')): ground(20 + i, c, .4 - .05 * i, .5)
    heart(20, .5, .8); p.line('horn', 20, 'E4:4 G4:4 | D4:7 -:1', .48, .7, art=1.02)
    return p.mix.master(5.2, low=1.1, air=.6)


def two_themes():
    """A sketch (Kyle, 2 Jan 2027): the world theme and the conflict theme meet. Both moved to one key: world A D A#, conflict A D C A. They share
    their first two notes; the world leaps up and holds, the conflict steps back and falls. At the end the conflict's fall lands on home (A#, not A).
    The conflict
    has a rhythm of its own, da-da DUM, da-DUM (HOOK), so a drum alone can say it. Beats at 138; peace and home move at half the speed of the
    fight. Bars: peace 0, danger 8, clash 18, a hero stands alone 26, both 30, home 38, rest 46. (Second version; the first is in git.)"""
    p = Piece(60 / 138, 4, 53, .95)
    deep = Hits(ETH + 'mallet/*_mf_*.wav', ETH + 'mallet/*_f_*.wav'); big = Hits(ETH + 'mallet/*_ff_*.wav'); hand = Hits(ETH + 'hand/*_mp_*.wav', ETH + 'hand/*_f_*.wav'); stick = Hits(ETH + 'sticks/*_f_*.wav')
    gran = Hits(MEM + 'Bass Drum 2/bassdrum_hit_f.wav', MEM + 'Bass Drum 2/bassdrum_hit_mf*.wav'); cresc = Hits(SI + 'Suspended Cymbal 1/susCymb1_cresc_4s.wav'); crash = Hits(SI + 'Suspended Cymbal 1/susCymb1_hit_f1.wav')
    C = {'Gm': 'G1 G2 D3 A#3 D4 G4', 'Eb': 'D#2 A#2 G3 A#3 D#4 G4', 'Bb': 'A#1 F2 D3 A#3 D4 F4', 'BbD': 'D2 F2 D3 A#3 D4 F4', 'Cm': 'C2 G2 D#3 G3 C4 D#4', 'Dm': 'D2 A2 F3 A3 D4 F4', 'D5': 'D2 A2 D3 A3 D4 A4',
         'F': 'F2 C3 F3 A3 C4 F4', 'C': 'C2 G2 E3 G3 C4 E4', 'A': 'A1 A2 E3 A3 C#4 E4', 'Fs': 'F2 C3 F3 A#3 C4 F4'}
    T = {k: [n(x) for x in v.split()] for k, v in C.items()}
    def bed(b, c, v=.38, g=.5, bars=1, hi=False):
        t = T[c]; L = bars * 4 + .4; k = dict(att=.35, swell=.12)
        p.play('cb', b, 0, t[0] if t[0] >= 28 else t[0] + 12, L, v, g * 1.3, **k)
        for who, m, a in (('vc', t[1], 1), ('vc', t[2], .8), ('vla', t[3], .9), ('vla', t[4], .9)) + ((('vln', t[5] + 12 if t[5] < 67 else t[5], .6),) if hi else ()): p.play(who, b, 0, m, L, v, g * a, **k)
    def harp(b, c, v=.4, g=.55):
        for st, k in ((0, 0), (1, 2), (2, 3), (3, 4)): p.play('harp', b, st, T[c][k], 6, v * (1 if st == 0 else .8), g, bright=2400, att=.012)

    HOOK = ((0, 1.), (.667, .6), (1, 1.), (2.667, .6), (3, .9))
    def tap(b, h, v, g, tune=0., pan=0., send=.5):   # the conflict, said by a drum
        for st, a in HOOK: p.drum(h, b, st, v * (.75 + .25 * a), g * a, pan, send, tune)

    # 1. the world at peace
    for b, c, k in ((0, 'Gm', 2), (2, 'Eb', 2), (4, 'Bb', 2), (6, 'Bb', 2)): bed(b, c, .38, .74, k); harp(b, c, .42, .85); harp(b + 1, c, .36, .85)
    p.line('oca', 0, '-:1 A5:1 D5:2 | A#5:7 -:1 | -:1 D5:1 A5:1 G5:1 | F5:2 D5:8', .66, .9)
    # 2. something under it: first only its rhythm, then its notes
    bed(8, 'Cm', .34, .64, 2); harp(8, 'Cm', .36, .8); p.line('oca', 8, '-:1 F5:1 C5:2 | G5:5', .58, .78)
    for b, v, k in ((10, .3, 2), (12, .34, 2), (14, .4, 2)): bed(b, 'D5', v, .55, k)
    for b, v in ((10, .3), (12, .36), (14, .42)): p.play('trem', b, 0, n('A4'), 8.4, v, .36, att=.9)
    bed(16, 'D5', .46, .6, 1); p.play('trem', 16, 0, n('D5'), 6.8, .5, .42, att=.5); p.play('cb', 17, 0, n('D2'), 2.8, .5, .7); p.play('vc', 17, 0, n('D3'), 2.8, .5, .6)
    for b, v, g in ((9, .36, .7), (10, .42, .95), (11, .46, 1.05), (12, .48, 1.), (13, .5, 1.1), (14, .52, 1.1), (15, .56, 1.2), (16, .62, 1.3)): tap(b, deep, v, g, -2)
    for who, g in (('tbn', 1.), ('vc', .8), ('tuba', .5)): p.line(who, 12, 'A2:.667 A2:.333 D3:1.667 C3:.333 A2:1 | A2:3 -:1', .56, g, art=.93)
    p.line('oca', 14, '-:1 A5:1 D5:2', .5, .62)                       # the world tries again, and stops
    for who, g in (('tbn', 1.1), ('horn', 1.1)): p.line(who, 15, 'A3:.667 A3:.333 D4:1.667 C4:.333 A3:1 | A3:3 -:1', .7, g, art=.93)
    p.line('tuba', 15, 'A2:.667 A2:.333 D3:1.667 C3:.333 A2:1 | A2:3 -:1', .6, .5, art=.93)
    for i in range(9): p.drum(deep if i < 5 else big, 17, i / 3 * .9, .45 + .06 * i, .7, .2 - .04 * i, .22, 3 - i // 3)
    # ... one beat of nothing ...
    # 3. the clash: the conflict has it alone
    def fight(b, c, lv=1.):
        t = T[c]
        for st, a in HOOK: p.drum(big, b, st, .7 + .28 * a, 1.25 * a * lv, 0, .28); p.drum(stick, b, st, .6 * a, .5 * a * lv, .2, .25)
        for q in range(4):
            p.drum(hand, b, q + .333, .5, .3 * lv, .3, .2); p.drum(hand, b, q + .667, .55, .4 * lv, -.3, .2)
            for o, x in ((0, 1.1), (.333, .55), (.667, .75)): p.play('cspic', b, q + o, t[1] if q % 2 == 0 else t[2], .34, .5 * x, .6); p.play('aspic', b, q + o, t[3] if q % 2 == 0 else t[4], .34, .46 * x, .5)
        p.drum(gran, b, 0, .85, 1. * lv, 0, .3, -2, 1.4); p.play('tuba', b, 0, t[0] if t[0] >= 29 else t[0] + 12, 3.8, .55, .4)
    p.drum(crash, 18, 0, .9, .34, .1, .4); p.drum(gran, 18, 0, 1., 1.2, 0, .4, -4, 2.5)
    for i, c in enumerate(('Dm', 'F', 'C', 'C', 'Bb', 'F', 'Gm', 'A')): fight(18 + i, c); bed(18 + i, c, .46, .36)
    L1 = ('A4:.667 A4:.333 D5:1.667 C5:.333 A4:1 | F4:1 G4:1 A4:2 | G4:.667 G4:.333 C5:1.667 A#4:.333 G4:1 | E4:1 F4:1 G4:2 | '
          'F4:.667 F4:.333 A#4:1.667 A4:.333 F4:1 | A4:1 G4:1 F4:2 | G4:.667 G4:.333 A#4:1.667 A4:.333 G4:1 | A4:3.5 -:.5')
    p.line('horn', 18, L1, .9, 1.55, art=.94); p.line('tpt', 18, L1, .84, .9, art=.92); p.line('tbn', 18, L1, .74, .6, -12, art=.94)
    # 4. a hero stands: everything stops, one violin
    p.drum(gran, 26, 0, .9, 1.1, 0, .6, -4, 3.)
    p.play('vc', 26, 0, n('D3'), 8.4, .3, .4, att=.8); p.play('cb', 26, 0, n('D2'), 8.4, .3, .5, att=.8); bed(28, 'F', .3, .42, 1); bed(29, 'C', .36, .5, 1)
    p.line('fid', 26, '-:1 A5:1 D5:2 | A#5:4 | -:1 F5:1 C5:2 | G5:4', .66, 1.9, art=1., bright=3600)
    tap(28, deep, .42, .8, -2); tap(29, deep, .56, 1.1, -1)               # the danger answers, getting closer
    p.drum(cresc, 28, 1, .85, .32, .1, .5)
    # and then both: the same first notes, and two different fates
    p.drum(crash, 30, 0, .85, .3, -.1, .4)
    for i, c in enumerate(('Dm', 'Bb', 'F', 'C', 'Bb', 'Gm', 'C', 'F')): fight(30 + i, c, .8); bed(30 + i, c, .5, .42, 1, True)
    W2 = 'A5:1 D5:3 | A#5:4 | F5:1 C5:3 | G5:4 | D6:2 C6:2 | A#5:2 G5:2 | G5:2 C6:2 | C6:4'
    p.line('vln', 30, W2, .88, 2.3, art=.98); p.line('fl', 30, W2, .78, .55, art=.97); p.line('sop', 30, W2, .72, .34, art=.95)
    p.line('horn', 30, 'A4:.667 A4:.333 D5:1.667 C5:.333 A4:1 | F4:4 | F4:.667 F4:.333 C5:1.667 A#4:.333 F4:1 | G4:4 | D4:.667 D4:.333 F4:1.667 D4:.333 D4:1 | G4:2 D4:2 | E4:.667 E4:.333 G4:3 | A4:4', .76, 1., art=.94)
    p.drum(cresc, 35, 2.5, .8, .3, .1, .5)
    # 5. home: the world theme whole
    p.drum(crash, 38, 0, .8, .3, .1, .5); p.drum(big, 38, 0, .9, 1.1, 0, .5); p.drum(gran, 38, 0, .9, 1.1, 0, .5, -2, 3.)
    for b, c, k, v in ((38, 'Eb', 2, .66), (40, 'BbD', 1, .64), (41, 'Gm', 1, .62), (42, 'Eb', 1, .6), (43, 'F', 1, .58), (44, 'Bb', 2, .52)): bed(b, c, v, .55, k, True); harp(b, c, .55, .7); harp(b + 1, c, .5, .6) if k == 2 else None; p.play('tbn', b, 0, T[c][2], k * 4, .5, .4, att=.1)
    H = '-:1 A5:1 D5:2 | A#5:4 | D5:1 A5:1 G5:1 F5:1 | F5:1 D5:1 D5:2 | -:1 G5:1 A#5:2 | C6:2 A5:2 | A#5:7 -:1'
    p.line('vln', 38, H, .85, 2.3, art=.99); p.line('horn', 38, H, .78, 1.25, -12, art=.99); p.line('vln', 38, '-:1 A5:1 D5:2 | A#5:4', .6, .5, 12, art=.99)
    for b in (40, 42, 44): p.drum(deep, b, 0, .55, .7, 0, .5)
    # 6. and the fight's own tune, slowly, comes to rest on the home note
    for b, c, k in ((46, 'Gm', 2), (48, 'Eb', 1), (49, 'Bb', 4)): bed(b, c, .36, .74, k); harp(b, c, .38, .8)
    p.line('horn', 46, 'A4:1.333 A4:.667 D5:3.333 C5:.667 A4:2 | A#4:8', .5, 1.15, art=1.)
    p.line('oca', 50, '-:1 A5:1 D5:2 | A#5:6', .52, .7)
    return p.mix.master(2.6, low=.9, air=.6)


def battle_fast():
    """A trial (Kyle, 2 Jan 2027): the conflict theme in double time, every note struck twice. Steps are sixteenths at 138: the echo (CHORUS B) goes by
    in half its time, so a one-beat note is two quick strikes. Eight bars of strings and light drums, then eight with the brass and all the drums."""
    p = Piece(60 / 138 / 4, 16, 18, .55)
    chords, tune = CHORUS['B']
    C = {'Dm': 'D2 A2 F3 A3 D4 F4', 'F': 'F2 C3 F3 A3 C4 F4', 'C': 'C2 G2 E3 G3 C4 E4', 'Bb': 'A#1 F2 D3 A#3 D4 F4', 'Gm': 'G1 G2 D3 A#3 D4 G4', 'A': 'A1 A2 E3 A3 C#4 E4'}
    T = {k: [n(x) for x in v.split()] for k, v in C.items()}
    big = Hits(ETH + 'mallet/*_ff_*.wav', ETH + 'mallet/*_f_*.wav'); deep = Hits(ETH + 'mallet/*_mf_*.wav'); stick = Hits(ETH + 'sticks/*_f_*.wav', ETH + 'sticks/*_mf_*.wav'); hand = Hits(ETH + 'hand/*_f_*.wav', ETH + 'hand/*_mp_*.wav')
    gran = Hits(MEM + 'Bass Drum 2/bassdrum_hit_f.wav', MEM + 'Bass Drum 2/bassdrum_hit_ff.wav'); crash = Hits(SI + 'Suspended Cymbal 1/susCymb1_hit_f1.wav'); cresc = Hits(SI + 'Suspended Cymbal 1/susCymb1_cresc_2s.wav')
    strikes = []; st = 0                       # (sixteenth, pitch, length, accent)
    for w in tune.replace('|', ' ').split():
        m, d = w.split(':'); d = int(float(d) * 2)
        if d >= 8: strikes += [(st, m, 1, 1.), (st + 1, m, 1, .8), (st + 2, m, 5, 1.)]      # a long note: two strikes and hold
        else: strikes += [(st + j, m, 1, 1. if j % 2 == 0 else .8) for j in range(d)]
        st += d
    def play(b0, parts, v):
        for at, m, L, a in strikes:
            for short, held, g, sh in parts:
                if L == 1: p.play(short, b0, at, n(m) + sh, .9, v * a, g, jitter=.003)
                else: p.play(held, b0, at, n(m) + sh, L, v * .95, g * 1.6, jitter=.003)
    def groove(b, h1, h2, lv, full):
        t1, t2 = T[h1], T[h2]
        for q in range(4):
            t = t1 if q < 2 else t2
            for o, a in ((0, 1.1), (1, .6), (2, .8), (3, .65)): p.play('cspic', b, q * 4 + o, t[1] if o < 2 else t[2], 1, .55 * a, .7, jitter=.003)
            p.play('bpz', b, q * 4, t[0] if t[0] >= 28 else t[0] + 12, 3, .6, .7)
            p.drum(big if full else deep, b, q * 4, .95 if q % 2 == 0 else .7, 1.1 * lv, 0, .22); p.drum(stick, b, q * 4 + 2, .6, .55 * lv, .25, .2)
            for o, a in ((1, .4), (3, .55)): p.drum(hand, b, q * 4 + o, a, .5 * lv, -.3, .18)
            if full and q % 2: p.drum(stick, b, q * 4, .9, .8 * lv, -.1, .25); p.drum(stick, b, q * 4 + 3, .6, .45 * lv, .1, .2)
        if full:
            p.drum(gran, b, 0, .9, 1., 0, .25, -2, 1.); p.drum(gran, b, 8, .7, .7, 0, .25, -2, .8)
            for h, t in ((0, t1), (8, t2)):
                for m in (t[3], t[4]): p.play('hns', b, h, m, 2, .8, .5); p.play('hns', b, h + 3, m, 2, .7, .42); p.play('hns', b, h + 6, m, 2, .75, .45)
                p.play('tuba', b, h, t[0] if t[0] >= 29 else t[0] + 12, 7, .6, .5)
    for b in range(16): groove(b, chords[(b % 8) * 2], chords[(b % 8) * 2 + 1], .7 if b < 8 else 1., b >= 8)
    play(0, (('vspic', 'vln', 1.5, 0), ('aspic', 'vla', .9, 0)), .85)
    for i in range(8): p.drum(stick, 7, 8 + i, .45 + .07 * i, .8, .2 - .05 * i, .22, 2 - i // 4)
    p.drum(cresc, 6, 8, .8, .3, .1, .4); p.drum(crash, 8, 0, .9, .34, .1, .35)
    play(8, (('tps', 'tpt', 1.9, 0), ('hns', 'horn', 1.5, 0), ('vspic', 'vln', .9, 12), ('tbs', 'tbn', .8, -12)), .92)
    p.drum(big, 16, 0, 1., 1.3, 0, .4); p.drum(gran, 16, 0, 1., 1.3, 0, .4, -3, 2.5); p.drum(crash, 16, 0, .9, .32, 0, .4)
    for who, m in (('hns', 'D4'), ('tps', 'A4'), ('tps', 'D5'), ('tbs', 'D3'), ('cspic', 'D2'), ('vspic', 'D6')): p.play(who, 16, 0, n(m), 3, .95, 1.1)
    return p.mix.master(1.3, low=.8, air=.6)


def ball_court():
    """The Great Ball Court: playful, focused, competitive, and friends above all (Kyle). The conflict theme with its teeth out (D G F D, major-ish,
    the same leap, step and fall, in its own rhythm) is the rally: one side plays it, the other sends it back a step lower. The world theme is
    the friendship, and at the end both play together, the conflict's F raised to F# so it fits. 4/4 at 126, G; steps are beats."""
    p = Piece(60 / 126, 4, 48, .55)
    boot = Hits(ETH + 'mallet/*_mf_*.wav', ETH + 'hand/*_f_*.wav'); big = Hits(ETH + 'mallet/*_f_*.wav', ETH + 'mallet/*_ff_*.wav'); clap = Hits(SI + 'Claps/Clap_rr*.wav')
    con = Hits(MEM + 'Conga/Conga_HitN_v2*.wav'); qui = Hits(MEM + 'Conga/Quinto_HitN_v2*.wav'); tum = Hits(MEM + 'Conga/Tumba_HitN_v3*.wav'); stick = Hits(ETH + 'sticks/*_mf_*.wav', ETH + 'sticks/*_f_*.wav')
    log = Hits(PERC + 'varWood/log_drum/slitdrum1_*f_*.wav'); log2 = Hits(PERC + 'varWood/log_drum/slitdrum2_*f_*.wav'); shk = Hits(SI + 'Shaker, Small/Mid_ShakerLowFaster*.wav'); crash = Hits(SI + 'Suspended Cymbal 1/susCymb1_hit_mp1.wav')
    C = {'G': 'G2 D3 B3 D4 G4', 'F': 'F2 C3 A3 C4 F4', 'Em': 'E2 B2 G3 B3 E4', 'D': 'D3 A3 D4 F#4 A4', 'C': 'C3 G3 C4 E4 G4', 'Am': 'A2 E3 A3 C4 E4', 'GB': 'B2 G3 B3 D4 G4'}
    T = {k: [n(x) for x in v.split()] for k, v in C.items()}
    HOOK = ((0, 1.), (.667, .55), (1, .95), (2.667, .55), (3, .9))

    def crowd(b, lv=1.):          # the stands: boots and hands in the conflict's rhythm
        for st, a in HOOK:
            for j in (-.6, .1, .6): p.drum(boot, b, st + rng.uniform(0, .03), .6 + .25 * a, .42 * a * lv, j, .25, (0, -2, 2)[int(j * 2 + 1.2) % 3])
        p.drum(clap, b, 1, .8, .5 * lv, -.3, .3); p.drum(clap, b, 3, .85, .55 * lv, .3, .3)
    def beat(b, lv=1., full=False):
        for st, h, v, pan in ((0, tum, .8, 0), (.667, qui, .4, .3), (1, con, .6, .2), (1.667, con, .45, .2), (2, tum, .65, 0), (2.667, qui, .5, .3), (3, con, .7, .2), (3.333, qui, .4, .3), (3.667, qui, .5, .3)): p.drum(h, b, st, v, .5 * lv, pan, .18)
        for q in range(4):
            for o, a in ((0, .6), (.333, .3), (.667, .45)): p.drum(shk, b, q + o, a, .22 * lv, -.45, .12)
        for st, h in ((0, log), (1.667, log2), (2.667, log), (3.333, log2)) if b % 2 else ((.667, log2), (2, log), (3, log2)): p.drum(h, b, st, .6, .24 * lv, .45, .2)
        if full: p.drum(big, b, 0, .8, .8 * lv, 0, .25); p.drum(big, b, 2, .7, .6 * lv, 0, .25); p.drum(clap, b, 1, .7, .32 * lv, -.3, .3); p.drum(clap, b, 3, .8, .4 * lv, .3, .3)
    def bass(b, c, v=.6):
        t = T[c]; r = t[0]; f = t[1] if t[1] - r < 9 else t[1] - 12
        for st, m, a in ((0, r, 1.1), (1, f, .7), (1.667, r, .65), (2, r, .95), (3, f, .8), (3.667, f + 2, .55)): p.play('bpz', b, st, m if m < 50 else m - 12, .8, v * a, .75); p.play('cpz', b, st, m, .8, v * a, .36)
    def strum(b, c, v=.5):
        for st, a in ((1, .9), (1.667, .5), (3, 1.), (3.667, .5)):
            for j, k in enumerate((2, 3, 4)): p.play('strum', b, st + j * .02 + .001, T[c][k], .6, v * a, .32)
    def warm(b, c, v=.4, g=.4):
        for who, m in (('vc', T[c][1]), ('vla', T[c][2]), ('vla', T[c][3])): p.play(who, b, 0, m, 4.1, v, g, att=.15)
    def side(who, pan, b, text, v, g, sh=0, **k):   # the two teams stand left and right
        old = PAN[who]; PAN[who] = pan; p.line(who, b, text, v, g, sh, art=k.pop('art', .88), **k); PAN[who] = old
    def red(b, t, v=.75, up=1.): side('sop', -.55, b, t, v, .62 * up, art=.84); side('mar', -.55, b, t, v, .95 * up, art=1)
    def jade(b, t, v=.72, up=1.): side('cl', .55, b, t, v, .8 * up, bright=4500); side('horn', .5, b, t, v, .55 * up)

    # the stands warm up
    for i in range(4): crowd(i, .75 + .1 * i); beat(i, .6 + .1 * i) if i > 1 else None; bass(i, 'G', .5) if i > 1 else None
    # first rally: over the net and back, a step lower each time
    R = ['G', 'F', 'Em', 'D', 'G', 'F', 'C', 'D']
    for i, c in enumerate(R): b = 4 + i; beat(b, .9); bass(b, c); strum(b, c); crowd(b, .34)
    red(4, 'D5:.667 D5:.333 G5:1.667 F5:.333 D5:1'); jade(5, 'C5:.667 C5:.333 F5:1.667 E5:.333 C5:1')
    red(6, 'B4:.667 B4:.333 E5:1.667 D5:.333 B4:1'); jade(7, 'A4:.667 A4:.333 D5:1.667 C5:.333 A4:1')
    red(8, 'D5:.667 D5:.333 G5:1.667 A5:.333 B5:1'); jade(9, 'A4:.667 A4:.333 C5:1.667 D5:.333 F5:1')
    red(10, 'E5:1 G5:1 E5:.667 D5:.333 C5:1'); jade(11, 'F#5:1 E5:1 D5:2')
    # eyes on the ball: quicker, tighter, every note struck twice
    for i, c in enumerate(('Em', 'C', 'Am', 'D', 'Em', 'C', 'D', 'D')):
        b = 12 + i; beat(b, 1., True); bass(b, c, .62)
        for q in range(4):
            for o, a in ((0, 1.1), (.333, .6), (.667, .75)): p.play('cspic', b, q + o, T[c][1] if q % 2 == 0 else T[c][2], .33, .46 * a, .5); p.play('aspic', b, q + o, T[c][3], .33, .42 * a, .42)
    def twice(text):   # each note as two quick strikes
        return ' '.join('%s:%.3f %s:%.3f' % (m, float(d) / 2, m, float(d) / 2) if m != '-' else w for w in text.split() for m, d in [w.split(':')])
    for b, t, team in ((12, 'B4:1 E5:1 D5:1 B4:1', 0), (13, 'C5:1 E5:1 D5:1 C5:1', 1), (14, 'A4:1 E5:1 D5:1 C5:1', 0), (15, 'A4:1 D5:1 C5:1 A4:1', 1), (16, 'B4:1 E5:1 D5:1 E5:1', 0), (17, 'E5:1 G5:1 F#5:1 E5:1', 1)):
        (red if team == 0 else jade)(b, twice(t), .78, 1.05); side('vspic', -.5 if team == 0 else .5, b, twice(t), .7, .7, art=1)
    for who, pan in (('sop', -.5), ('cl', .5), ('vspic', 0)): side(who, pan, 18, 'F#5:.5 F#5:.5 G5:.5 G5:.5 A5:.5 A5:.5 B5:.5 B5:.5 | A5:1 F#5:1 D5:1 -:1', .8, .8)
    # friends: the world theme, and everybody breathes
    p.drum(crash, 20, 0, .7, .3, .1, .4)
    for i, c in enumerate(('G', 'Em', 'C', 'GB', 'Am', 'C', 'D', 'G')): b = 20 + i; beat(b, .85); bass(b, c, .56); warm(b, c, .44, .46); strum(b, c, .46)
    W = 'F#5:1 B4:1 G5:2 | G5:1 A5:1 B5:2 | B4:1 F#5:1 E5:1 D5:1 | B4:3 -:1 | D5:1 A4:1 E5:2 | E5:1 F#5:1 G5:2 | B5:1 A5:1 G5:1 F#5:1 | G5:3 -:1'
    p.line('vln', 20, W, .7, 1.9, art=.97); p.line('fl', 20, W, .66, .55, art=.95); p.line('horn', 20, 'B3:4 | B3:4 | C4:4 | D4:4 | C4:4 | E4:4 | F#4:4 | G4:3 -:1', .45, .42)
    # the drummers have a rally of their own
    for i in range(4):
        b = 28 + i; crowd(b, 1. + .05 * i); pan = -.6 if i % 2 == 0 else .6
        for st, v in ((0, .7), (.333, .5), (.667, .6), (1, .8), (1.667, .6), (2, .85), (2.333, .5), (2.667, .7), (3, .9), (3.333, .6), (3.667, .7)): p.drum(con if i % 2 == 0 else qui, b, st, v, .85, pan, .2); p.drum(stick, b, st, v * .8, .3, pan, .2) if i > 1 else None
        bass(b, 'G', .5)
    red(30, 'D5:.667 D5:.333 G5:3', .8); jade(31, 'D5:.667 D5:.333 F#5:1 A5:2', .78)
    # both teams, one song
    p.drum(crash, 32, 0, .8, .36, -.1, .4)
    for i, c in enumerate(('G', 'Em', 'C', 'GB', 'Am', 'C', 'D', 'G')): b = 32 + i; beat(b, 1.1, True); crowd(b, .45); bass(b, c, .68); warm(b, c, .5, .46); strum(b, c, .55)
    p.line('vln', 32, W, .82, 2.2, art=.97); p.line('fl', 32, W, .74, .6, art=.95)
    red(32, 'D5:.667 D5:.333 G5:1.667 F#5:.333 D5:1 | -:4 | E5:.667 E5:.333 G5:1.667 F#5:.333 E5:1 | -:4 | C5:.667 C5:.333 E5:1.667 D5:.333 C5:1 | -:4 | D5:1 F#5:1 G5:1 A5:1 | B5:3 -:1', .72, .72)
    jade(32, '-:4 | B4:.667 B4:.333 E5:1.667 D5:.333 B4:1 | -:4 | D5:.667 D5:.333 G5:1.667 F#5:.333 D5:1 | -:4 | C5:.667 C5:.333 G5:1.667 E5:.333 C5:1 | F#4:1 A4:1 B4:1 D5:1 | G5:3 -:1', .74, .85)
    # a laugh, and the next point
    for i, c in enumerate(('C', 'GB', 'Am', 'D', 'C', 'GB', 'Am', 'D')): b = 40 + i; beat(b, .95 - .03 * i, i < 2); bass(b, c, .56); strum(b, c, .5); crowd(b, .3 + .08 * max(0, i - 4))
    red(40, 'E5:.667 E5:.333 G5:1 E5:1 C5:1', .7); jade(41, 'D5:.667 D5:.333 G5:1 D5:1 B4:1', .7); red(42, 'C5:.667 C5:.333 E5:1 C5:1 A4:1', .66); jade(43, 'A4:1 D5:1 F#5:2', .68)
    p.line('vln', 44, 'E5:2 G5:2 | D5:2 G5:2 | C5:2 E5:2 | D5:3 -:1', .5, .7, art=.96)
    return p.mix.master(1.15, low=.7, air=.7)


def battle():
    """The normal battle: the conflict theme in D minor at 140, 4/4, steps are beats, 78 bars. Its rhythm alone on the drums, the chant on the horns,
    double time with every note struck twice, the bridge (the danger theme turns into the world theme), a hero on the world theme in its own key, both at once, and a second battle theme, the counterattack (62, Kyle: not the chant again). Room is left round 2-5 kHz for hits."""
    p = Piece(60 / 140, 4, 78, .7)
    G = lambda *a: Hits(*a)
    big = G(ETH + 'mallet/*_ff_*.wav', ETH + 'mallet/*_f_*.wav'); deep = G(ETH + 'mallet/*_mf_*.wav', ETH + 'mallet/*_f_*.wav'); hand = G(ETH + 'hand/*_f_*.wav', ETH + 'hand/*_mp_*.wav'); stick = G(ETH + 'sticks/*_f_*.wav', ETH + 'sticks/*_mf_*.wav')
    gran = G(MEM + 'Bass Drum 2/bassdrum_hit_f.wav', MEM + 'Bass Drum 2/bassdrum_hit_ff.wav'); log = G(PERC + 'varWood/log_drum/slitdrum1_*f_*.wav'); log2 = G(PERC + 'varWood/log_drum/slitdrum2_*f_*.wav')
    crash = G(SI + 'Suspended Cymbal 1/susCymb1_hit_f1.wav'); cresc = G(SI + 'Suspended Cymbal 1/susCymb1_cresc_4s.wav'); cresc2 = G(SI + 'Suspended Cymbal 1/susCymb1_cresc_2s.wav')
    C = {'Dm': 'D2 A2 F3 A3 D4 F4', 'F': 'F2 C3 F3 A3 C4 F4', 'C': 'C2 G2 E3 G3 C4 E4', 'Bb': 'A#1 F2 D3 A#3 D4 F4', 'Gm': 'G1 G2 D3 A#3 D4 G4', 'A': 'A1 A2 E3 A3 C#4 E4', 'D5': 'D2 A2 D3 A3 D4 A4', 'Eb': 'D#2 A#2 G3 A#3 D#4 G4', 'Em': 'E2 B2 G3 B3 E4 G4', 'G': 'G1 D3 G3 B3 D4 G4', 'Am': 'A1 A2 E3 A3 C4 E4', 'D': 'D2 A2 F#3 A3 D4 F#4'}
    T = {k: [n(x) for x in v.split()] for k, v in C.items()}
    HOOK = ((0, 1.), (.667, .6), (1, 1.), (2.667, .6), (3, .9))

    def war(b, lv=1., full=True):        # everybody on the conflict's own rhythm, hands running between
        for st, a in HOOK:
            p.drum(big if full else deep, b, st, .7 + .28 * a, 1.15 * a * lv, 0, .25)
            if full: p.drum(stick, b, st, .55 * a, .42 * a * lv, .25, .2)
        for q in range(4):
            p.drum(hand, b, q + .333, .5, .3 * lv, .3, .18); p.drum(hand, b, q + .667, .55, .38 * lv, -.3, .18)
        for st, h in ((0, log), (1.667, log2), (2, log), (3.333, log2)) if b % 2 else ((.667, log2), (1, log), (2.667, log2), (3, log)): p.drum(h, b, st, .6, .26 * lv, .5, .2)
        if full: p.drum(gran, b, 0, .85, .95 * lv, 0, .25, -2, 1.2)
    def quick(b, lv=1., full=True):      # straight sixteenths for the double time
        for q in range(4):
            p.drum(big if full else deep, b, q, .95 if q % 2 == 0 else .75, 1.05 * lv, 0, .2); p.drum(stick, b, q + .5, .6, .5 * lv, .25, .18)
            p.drum(hand, b, q + .25, .4, .42 * lv, -.3, .15); p.drum(hand, b, q + .75, .55, .48 * lv, -.3, .15)
            if full and q % 2: p.drum(stick, b, q, .9, .75 * lv, -.1, .22)
        if full: p.drum(gran, b, 0, .85, .9 * lv, 0, .22, -2, .9)
    def roll(b, a=2., lv=1.):
        k = int((4 - a) * 3)
        for i in range(k): p.drum(deep if i < k // 2 else big, b, a + i / 3, .45 + .5 * i / k, .7 * lv, .25 - .5 * i / k, .2, 3 - 3 * i // k)
    def bow(b, c, v=.48, g=.6):          # low strings driving in triplets
        t = T[c]
        for q in range(4):
            for o, x in ((0, 1.1), (.333, .55), (.667, .75)): p.play('cspic', b, q + o, t[1] if q % 2 == 0 else t[2], .34, v * x, g); p.play('aspic', b, q + o, t[3] if q % 2 == 0 else t[4], .34, v * x * .92, g * .8)
    def bass(b, c, v=.6): t = T[c][0]; p.play('bpz', b, 0, t if t >= 28 else t + 12, 1, v, .8); p.play('bpz', b, 2.667, t if t >= 28 else t + 12, .4, v * .7, .6); p.play('tuba', b, 0, t if t >= 29 else t + 12, 3.8, .52, .38)
    def bed(b, c, v=.44, g=.36, hi=False):
        for who, m, a in (('vc', T[c][1], 1), ('vla', T[c][3], .9), ('vla', T[c][4], .9)) + ((('vln', T[c][5] + 12 if T[c][5] < 67 else T[c][5], .6),) if hi else ()): p.play(who, b, 0, m, 4.3, v, g * a, att=.15, swell=.1)
    def stabs(b, c, v=.8, g=.42):        # short brass on the hook
        for st, a in HOOK:
            for m in (T[c][2], T[c][3]): p.play('tbs', b, st, m, .5, v * (.7 + .3 * a), g)

    # 1. only the rhythm
    for i in range(4): war(i, .55 + .12 * i, i > 1); p.play('cb', i, 0, n('D2'), 4.2, .4, .5, att=.1)
    for i in range(4): war(4 + i, .95); bow(4 + i, 'D5', .36 + .03 * i, .5); bass(4 + i, 'D5')
    for who, g in (('tbn', 1.1), ('hns', .9)): p.line(who, 4, 'A3:.667 A3:.333 D4:1.667 C4:.333 A3:1 | -:4 | A3:.667 A3:.333 D4:1.667 C4:.333 A3:1 | -:4', .74, g, art=.9)
    roll(7)
    # 2. the chant
    ch, tune = CHORUS['C']; bars = tune.split('|'); A1, A2 = '|'.join(bars[:8]), '|'.join(bars[8:])
    p.drum(crash, 8, 0, .85, .28, .1, .35)
    for i in range(8): c = ch[i]; war(8 + i, .9); bow(8 + i, c, .44); bass(8 + i, c); bed(8 + i, c)
    p.line('horn', 8, A1, .86, 1.5, art=.93); p.line('tbn', 8, A1, .7, .5, -12, art=.93); roll(15, 2.667, .8)
    for i in range(8): c = ch[8 + i]; war(16 + i, .98); bow(16 + i, c, .5); bass(16 + i, c, .66); bed(16 + i, c, .5, .4); stabs(16 + i, c, .75, .3)
    p.line('horn', 16, A2, .88, 1.35, art=.93); p.line('tpt', 16, A2, .82, 1., art=.92); roll(23)
    # 3. steel: double time, every note struck twice (the echo, CHORUS B)
    hits = []; st = 0
    for w in CHORUS['B'][1].replace('|', ' ').split():
        m, d = w.split(':'); d = float(d) / 2
        if d >= 2: hits += [(st, m, .25, 1.), (st + .25, m, .25, .8), (st + .5, m, 1.3, 1.)]
        else: hits += [(st + j * .25, m, .25, 1. if j % 2 == 0 else .8) for j in range(int(d * 4))]
        st += d
    def strike(b0, parts, v):
        for at, m, L, a in hits:
            for short, held, g, sh in parts: p.play(short if L < .5 else held, b0, at, n(m) + sh, L * 1.0, v * a, g if L < .5 else g * 1.1, jitter=.003)
    chB = CHORUS['B'][0]
    for i in range(8):
        for h in (0, 1):
            c = chB[i * 2 + h]; t = T[c]
            for k in range(8): p.play('cspic', 24 + i, h * 2 + k * .25, t[1] if k % 4 < 2 else t[2], .25, .5 * (1.1 if k % 2 == 0 else .65), .6, jitter=.003)
            p.play('bpz', 24 + i, h * 2, t[0] if t[0] >= 28 else t[0] + 12, .9, .6, .7)
        quick(24 + i, .72, False)
    strike(24, (('vspic', 'vln', 1.6, 0), ('aspic', 'vla', 1., 0)), .85); roll(31, 2., .9); p.drum(cresc2, 31, 0, .8, .26, .1, .35)
    p.drum(crash, 32, 0, .9, .3, .1, .35)
    for i in range(8):
        for h in (0, 1):
            c = chB[i * 2 + h]; t = T[c]
            for k in range(8): p.play('cspic', 32 + i, h * 2 + k * .25, t[1] if k % 4 < 2 else t[2], .25, .55 * (1.1 if k % 2 == 0 else .65), .6, jitter=.003)
            p.play('bpz', 32 + i, h * 2, t[0] if t[0] >= 28 else t[0] + 12, .9, .62, .7); p.play('tuba', 32 + i, h * 2, t[0] if t[0] >= 29 else t[0] + 12, 1.8, .55, .4)
        quick(32 + i, .95)
    strike(32, (('tps', 'tpt', 1.7, 0), ('hns', 'horn', 1.35, 0), ('vspic', 'vln', .9, 12), ('tbs', 'tbn', .7, -12)), .9)
    # 4. the bridge: the danger theme tires, its first two notes turn round (A-D to D-A), the world answers, the light
    p.drum(big, 40, 0, .95, 1.2, 0, .5); p.drum(gran, 40, 0, .95, 1.1, 0, .5, -3, 2.5)
    for i, c in enumerate(('Dm', 'F', 'Dm', 'Am', 'D', 'D')):
        b = 40 + i; bed(b, c, .4 + .03 * i, .55 + .03 * i, i > 2); p.play('cb', b, 0, T[c][0] if T[c][0] >= 28 else T[c][0] + 12, 4.2, .42, .6, att=.12); war(b, (.5, .42, .32, .3, .38, .5)[i], False)
    p.line('horn', 40, 'A4:1 D5:2 C5:1 | A4:4', .72, 1.3, art=.96); p.line('tbn', 40, 'A3:1 D4:2 C4:1 | A3:4', .6, .6, art=.96)
    L = '-:1 D5:2 A4:1 | E5:4 | D5:1 A4:1 F#5:2 | F#5:4'
    p.line('vln', 42, L, .58, 1.7, to=.8, art=.98); p.line('fl', 42, L, .58, .7, to=.74, art=.98); p.line('horn', 44, 'D4:1 A3:1 F#4:2 | F#4:4', .6, .9, to=.76, art=.97); p.drum(cresc2, 45, 0, .8, .26, .1, .35)
    # a hero stands: the world theme in its own key, one violin and then the strings; the drum keeps waiting in the dark
    for i, c in enumerate(('Em', 'C', 'G', 'G', 'Am', 'C', 'G', 'A')):
        b = 46 + i; bed(b, c, .4 + .02 * i, .6, i > 3); p.play('cb', b, 0, T[c][0] if T[c][0] >= 28 else T[c][0] + 12, 4.2, .42, .6, att=.15); war(b, .34 + .06 * i, False)
        if i > 3: bow(b, c, .3 + .04 * (i - 4), .45)
    p.line('fid', 46, '-:1 F#5:1 B4:2 | G5:4 | B4:1 F#5:1 E5:1 D5:1 | B4:4', .72, 1.9, art=1., bright=3800)
    H = '-:1 D5:1 A4:2 | E5:4 | E5:1 B5:1 A5:1 G5:1 | E5:2 C#5:2'
    p.line('vln', 50, H, .74, 1.9, art=.98); p.line('fl', 50, H, .66, .5, art=.97); p.line('horn', 50, 'C4:4 | E4:4 | D4:4 | E4:4', .52, .65); roll(53); p.drum(cresc, 52, 1, .85, .3, .1, .35)
    # 5. both at once: the same two notes, two fates
    p.drum(crash, 54, 0, .9, .3, -.1, .35)
    for i, c in enumerate(('Dm', 'Bb', 'F', 'C', 'Bb', 'Gm', 'C', 'A')): war(54 + i, .9); bow(54 + i, c, .46); bass(54 + i, c); bed(54 + i, c, .5, .42, True)
    W = 'A5:1 D5:3 | A#5:4 | F5:1 C5:3 | G5:4 | D6:2 C6:2 | A#5:2 G5:2 | G5:2 C6:2 | C#6:2 E6:2'
    p.line('vln', 54, W, .86, 2.1, art=.98); p.line('fl', 54, W, .76, .45, art=.97)
    p.line('horn', 54, 'A4:.667 A4:.333 D5:1.667 C5:.333 A4:1 | F4:4 | F4:.667 F4:.333 C5:1.667 A#4:.333 F4:1 | G4:4 | D4:.667 D4:.333 F4:1.667 D4:.333 D4:1 | G4:2 D4:2 | E4:.667 E4:.333 G4:3 | A4:4', .8, 1.15, art=.93); roll(61)
    # 6. the counterattack: a second battle theme. The first one leaps and falls; this one climbs, three-three-two, and answers itself with the danger's rhythm
    def charge(b, lv=1., full=True):
        for st, a in ((0, 1.), (1.5, .9), (3, .95)): p.drum(big, b, st, .7 + .26 * a, 1.2 * a * lv, 0, .22); p.drum(stick, b, st, .7 * a, .5 * a * lv, .2, .2)
        for k in range(16): p.drum(hand, b, k * .25, .62 if k in (0, 6, 12) else .36 + .08 * (k % 2 == 0), .36 * lv, .3 - .6 * (k % 2), .14)
        p.drum(log, b, 1, .6, .26 * lv, .5, .2); p.drum(log2, b, 2.5, .6, .26 * lv, .5, .2)
        if full: p.drum(gran, b, 0, .88, .95 * lv, 0, .22, -2, 1.); p.drum(stick, b, 2, .9, .6 * lv, -.15, .22)
    def drive(b, c, v=.5, g=.62):
        t = T[c]
        for k in range(8): a = 1.15 if k in (0, 3, 6) else .6; p.play('cspic', b, k * .5, t[1] if k < 6 else t[2], .45, v * a, g, jitter=.003); p.play('aspic', b, k * .5, t[3], .45, v * a * .9, g * .7, jitter=.003)
        for st in (0, 1.5, 3): p.play('bpz', b, st, t[0] if t[0] >= 28 else t[0] + 12, .9, .62, .75)
        p.play('tuba', b, 0, t[0] if t[0] >= 29 else t[0] + 12, 3.8, .55, .4)
    K1 = ('Dm', 'Dm', 'C', 'F', 'Bb', 'Gm', 'A', 'A'); K2 = ('Dm', 'Dm', 'C', 'F', 'Bb', 'Gm', 'A', 'D5')
    N1 = 'D5:1.5 E5:1.5 F5:1 | A5:3 -:1 | E5:1.5 F5:1.5 G5:1 | C5:3 -:1 | D5:1.5 E5:1.5 F5:1 | A#5:2 A5:1 G5:1 | A5:1.5 G5:1.5 E5:1 | C#5:3 -:1'
    N2 = 'D5:1.5 E5:1.5 F5:1 | A5:3 -:1 | G5:1.5 A5:1.5 C6:1 | A5:3 -:1 | A#5:1.5 A5:1.5 G5:1 | D5:1 G5:1 A#5:2 | A5:1.5 A#5:1.5 C#6:1 | D6:4'
    p.drum(crash, 62, 0, .9, .3, .1, .35)
    for i, c in enumerate(K1): charge(62 + i, .9, i > 3); drive(62 + i, c, .48); bed(62 + i, c, .46, .34)
    p.line('horn', 62, N1, .88, 1.6, -12, art=.9); p.line('tbn', 62, N1, .8, .9, -12, art=.9); p.line('vln', 66, '|'.join(N1.split('|')[4:]), .72, 1., art=.95); roll(69, 2.667, .8)
    p.drum(crash, 70, 0, .95, .32, -.1, .35)
    for i, c in enumerate(K2): charge(70 + i, 1.05); drive(70 + i, c, .54); bed(70 + i, c, .56, .42, True)
    p.line('vln', 70, N2, .88, 2.1, art=.95); p.line('tpt', 70, N2, .86, 1.1, -12, art=.92); p.line('horn', 70, N2, .9, 1.35, -12, art=.92); p.line('tbn', 70, N2, .78, .6, -24, art=.92)
    for b, m in ((63, 'A'), (65, 'C'), (71, 'A'), (73, 'C')):      # the danger's da-da DUM throws the long notes back
        for st, k in ((2, 0), (2.667, 0), (3, 5)):
            for who, o, g in (('tbs', 3, .8), ('hns', 4, .7)): p.play(who, b, st, n(m + str(o)) + (k if m == 'A' else 0), .5, .85, g)
    return p.mix.master(1.5, target=-16.5, drive=1.15, low=.9, air=.5)


def boss():
    """The boss: the conflict theme at a giant's walk. D minor, 4/4 at 84, steps are beats, 54 bars. Something huge comes closer; the world theme tries to
    break through (12), is crushed (15), tries again with friends (24), is crushed (27), then the danger theme itself turns into it (32, Kyle: bridge them; A-D backwards is the D-A of the world's answer) and it holds, in its own key (38). Meant as a draft for a full band."""
    p = Piece(60 / 84, 4, 54, .8)
    G = lambda *a: Hits(*a)
    big = G(ETH + 'mallet/*_ff_*.wav', ETH + 'mallet/*_f_*.wav'); deep = G(ETH + 'mallet/*_mf_*.wav', ETH + 'mallet/*_f_*.wav'); hand = G(ETH + 'hand/*_f_*.wav', ETH + 'hand/*_mp_*.wav'); stick = G(ETH + 'sticks/*_f_*.wav', ETH + 'sticks/*_mf_*.wav')
    gran = G(MEM + 'Bass Drum 2/bassdrum_hit_f.wav', MEM + 'Bass Drum 2/bassdrum_hit_ff.wav'); log = G(PERC + 'varWood/log_drum/slitdrum1_*f_*.wav')
    crash = G(SI + 'Suspended Cymbal 1/susCymb1_hit_f1.wav'); cresc = G(SI + 'Suspended Cymbal 1/susCymb1_cresc_4s.wav')
    C = {'Dm': 'D2 A2 F3 A3 D4 F4', 'F': 'F2 C3 F3 A3 C4 F4', 'C': 'C2 G2 E3 G3 C4 E4', 'Bb': 'A#1 F2 D3 A#3 D4 F4', 'Gm': 'G1 G2 D3 A#3 D4 G4', 'A': 'A1 A2 E3 A3 C#4 E4', 'D5': 'D2 A2 D3 A3 D4 A4', 'Eb': 'D#2 A#2 G3 A#3 D#4 G4', 'Em': 'E2 B2 G3 B3 E4 G4', 'G': 'G1 D3 G3 B3 D4 G4', 'Am': 'A1 A2 E3 A3 C4 E4', 'D': 'D2 A2 F#3 A3 D4 F#4'}
    T = {k: [n(x) for x in v.split()] for k, v in C.items()}
    HOOK = ((0, 1.), (.667, .6), (1, 1.), (2.667, .6), (3, .9))

    def step(b, lv=1.):                  # one giant footstep to each half bar, the ground answering after it
        for st, a in ((0, 1.), (2, .72)):
            p.drum(big, b, st, .95, 1.35 * lv * a, 0, .45, -4); p.drum(gran, b, st, .9, 1.25 * lv * a, 0, .45, -4, 2.2); p.drum(deep, b, st + .09, .6, .5 * lv * a, .2, .5, -2)
    def war(b, lv=1., full=True):        # the danger's rhythm over the footsteps
        for st, a in HOOK:
            p.drum(deep if not full else big, b, st, .6 + .3 * a, .85 * a * lv, -.1, .28)
            if full: p.drum(stick, b, st, .5 * a, .36 * a * lv, .25, .22)
        for q in range(4): p.drum(hand, b, q + .333, .45, .28 * lv, .3, .2); p.drum(hand, b, q + .667, .5, .36 * lv, -.3, .2)
        p.drum(log, b, 1.667, .6, .26 * lv, .5, .25); p.drum(log, b, 3.333, .6, .26 * lv, .5, .25)
    def roll(b, a=2., lv=1.):
        k = int((4 - a) * 6)
        for i in range(k): p.drum(deep if i < k // 2 else big, b, a + i / 6, .4 + .5 * i / k, .62 * lv, .25 - .5 * i / k, .25, 2 - 4 * i // k)
    def crushed(b, st=0):                # the foot comes down
        p.drum(big, b, st, 1., 1.7, 0, .5, -5); p.drum(gran, b, st, 1., 1.6, 0, .5, -5, 3); p.drum(crash, b, st, .95, .34, .1, .5)
        for who, m, g in (('tuba', 'D#2', .8), ('tbn', 'A2', .7), ('tbn', 'D#3', .75), ('horn', 'A3', .6), ('cb', 'D#2', .8)): p.play(who, b, st, n(m), 4 - st, .85, g, att=.02)
    def low(b, c, v=.5, g=.6):           # low strings in slow triplets, half a step leaning in on the last beat
        t = T[c]
        for q in range(4):
            for o, x in ((0, 1.1), (.333, .6), (.667, .75)): p.play('cspic', b, q + o, t[1] + (1 if q == 3 and o else 0), .34, v * x, g); p.play('aspic', b, q + o, t[2], .34, v * x * .8, g * .55)
    def floor(b, c, v=.6, L=4.2):        # the ground itself
        t = T[c][0]; p.play('cb', b, 0, t if t >= 28 else t + 12, L, v * .75, .75, att=.1); p.play('tuba', b, 0, t if t >= 29 else t + 12, L - .3, v, .5); p.play('tbn', b, 0, T[c][1], L - .3, v * .9, .34)
    def bed(b, c, v=.46, g=.4, hi=False):
        for who, m, a in (('vc', T[c][1], 1), ('vla', T[c][3], .9), ('vla', T[c][4], .9)) + ((('vln', T[c][5] + 12 if T[c][5] < 67 else T[c][5], .6),) if hi else ()): p.play(who, b, 0, m, 4.3, v, g * a, att=.2, swell=.14)
    def horns(b, c, v=.7, g=.5):         # the great temple horns, calling over the top
        t = T[c]
        for who, m, a in (('horn', t[3], 1), ('horn', t[4], 1), ('tbn', t[2], .8)): p.play(who, b, 0, m, 4.2, v, g * a, att=.09, swell=.25)

    B = CHORUS['B']; bars = B[1].split('|'); T1, T2 = '|'.join(bars[:8]), '|'.join(bars[8:]); ch = B[0]
    # 1. it is coming
    for i in range(4): step(i, .6 + .13 * i); floor(i, 'D5', .4 + .06 * i)
    p.line('tbn', 0, '-:4 | A2:1 D3:2 C3:1 | A2:4 | -:2 G#2:1 A2:1', .7, .95); war(2, .4, False); war(3, .6, False)
    # 2. its theme, low and slow
    for i in range(8): c = ch[i]; step(4 + i, .95); floor(4 + i, c); low(4 + i, c, .42 + .012 * i, .55); war(4 + i, .5 + .04 * i, i > 3); bed(4 + i, c, .42, .3)
    p.drum(crash, 4, 0, .8, .26, .1, .5)
    p.line('tbn', 4, T1, .84, 1.35, -12, art=.96); p.line('horn', 4, T1, .76, 1.1, -12, art=.96); p.line('tuba', 4, T1, .62, .45, -24, art=.95)
    # 3. the world tries: one flute and one violin, and the foot comes down
    for i, c in enumerate(('Gm', 'Gm', 'Eb')): bed(12 + i, c, .36, .5); step(12 + i, .3 + .1 * i)
    p.line('fl', 12, '-:1 A5:1 D5:2 | A#5:4 | D5:1 A5:1 G5:1.5', .7, 1.5); p.line('fid', 12, '-:1 A5:1 D5:2 | A#5:4 | D5:1 A5:1 G5:1.5', .6, 1.2, bright=3400)
    crushed(14, 3.5); crushed(15, .5); roll(15, 2)
    # 4. bigger, the temple horns over it
    for i in range(8): c = ch[8 + i]; step(16 + i, 1.05); floor(16 + i, c, .68); low(16 + i, c, .52, .6); war(16 + i, .85); bed(16 + i, c, .5, .36); horns(16 + i, c, .66, .32)
    p.drum(crash, 16, 0, .9, .3, .1, .5)
    p.line('tbn', 16, T2, .9, 1.4, -12, art=.96); p.line('horn', 16, T2, .86, 1.5, art=.96); p.line('tpt', 20, '|'.join(bars[12:]), .74, .7, art=.95)
    # 5. the world tries again, with friends; crushed again, but it takes more
    for i, c in enumerate(('Gm', 'Bb', 'C')): bed(24 + i, c, .46, .56, True); step(24 + i, .45 + .1 * i); war(24 + i, .4 + .1 * i, False)
    for who, v, g, sh in (('vln', .74, 1.7, 0), ('fl', .7, .5, 0), ('horn', .6, .8, -12)): p.line(who, 24, '-:1 A5:1 D5:2 | A#5:3 C6:1 | D6:1 C6:1 A#5:1.5', v, g, sh, art=.98)
    crushed(26, 3.5); crushed(27, .5); crushed(27, 2)
    # 6. its full height: the rhythm in the low brass, leaning half a step
    for i, c in enumerate(('D5', 'Eb', 'D5', 'A')):
        b = 28 + i; step(b, 1.35); war(b, 1.25); low(b, c, .62, .9); bed(b, c, .56, .5)
        for st, a in HOOK:
            for who, m, g in (('tbs', T[c][1] + (12 if T[c][1] < 40 else 0), 1.25), ('tbs', T[c][2], 1.05), ('hns', T[c][3], 1.4)): p.play(who, b, st, m, .55, .9 * (.7 + .3 * a), g)
        floor(b, c, .7)
    roll(31, 2, 1.1); p.drum(cresc, 30, 2.6, .9, .34, .1, .4)
    # 7. the bridge: the danger theme, tiring; its first two notes turn round; the world's answer; the light
    for i, c in enumerate(('Dm', 'F', 'Dm', 'Am', 'D', 'D')):
        b = 32 + i; step(b, (1., .85, .6, .45, .5, .7)[i]); bed(b, c, .42 + .035 * i, .5 + .03 * i, i > 2)
        if i < 2: war(b, .7 - .25 * i, False); low(b, c, .4, .4)
        p.play('cb', b, 0, T[c][0] if T[c][0] >= 28 else T[c][0] + 12, 4.2, .45, .7, att=.12)
    p.line('tbn', 32, 'A3:1 D4:2 C4:1 | A3:4', .74, 1.2, art=.96); p.line('horn', 32, 'A3:1 D4:2 C4:1 | A3:4 | A3:1 D4:2 A3:1 | E4:4', .7, 1.4, art=.97)
    p.line('vln', 34, '-:1 D5:2 A4:1 | E5:4 | D5:1 A4:1 F#5:2 | F#5:2 G5:1 A5:1', .6, 1.9, to=.84, art=.98); p.line('fl', 34, '-:1 D5:2 A4:1 | E5:4 | D5:1 A4:1 F#5:2 | F#5:2 G5:1 A5:1', .6, .8, to=.76, art=.98)
    p.line('horn', 36, 'D4:1 A3:1 F#4:2 | F#4:4', .7, 1.1, to=.82, art=.97); war(36, .4, False); war(37, .6, False); roll(37, 2); p.drum(cresc, 36, 2.6, .9, .34, .1, .4)
    # it holds: the world theme in its own key, E minor to G, and the danger's own tune bent to go with it
    p.drum(crash, 38, 0, .95, .34, -.1, .45)
    for i, c in enumerate(('Em', 'C', 'G', 'G', 'Am', 'C', 'G', 'A')): step(38 + i, 1.); war(38 + i, .85); floor(38 + i, c, .62); low(38 + i, c, .46, .5); bed(38 + i, c, .54, .46, True)
    W = 'F#5:1 B4:1 G5:2 | G5:4 | B4:1 F#5:1 E5:1 D5:1 | B4:4 | D5:1 A4:1 E5:2 | E5:4 | E5:1 B5:1 A5:1 G5:1 | E5:2 C#5:2'
    p.line('vln', 38, W, .88, 3., art=.98); p.line('fl', 38, W, .78, .8, art=.97); p.line('horn', 38, W, .78, 1.35, -12, art=.97)
    p.line('tbn', 38, 'B2:1 E3:2 D3:1 | C3:4 | B2:1 D3:2 C3:1 | B2:4 | A2:1 E3:2 D3:1 | C3:4 | D3:1 G3:2 D3:1 | A3:4', .78, .9, art=.95); roll(45, 2)
    # 8. everybody against it; the last note stays open, and it is still coming
    p.drum(crash, 46, 0, .95, .34, .1, .45)
    for i in range(8): c = ch[8 + i] if i < 7 else 'D5'; step(46 + i, 1.15); war(46 + i, 1.); floor(46 + i, c, .7); low(46 + i, c, .54, .6); bed(46 + i, c, .58, .44, True); horns(46 + i, c, .74, .34)
    p.line('horn', 46, T2, .92, 1.5, art=.96); p.line('tpt', 46, T2, .88, 1.15, art=.95); p.line('vln', 46, T2, .82, 1.35, 12, art=.97); p.line('tbn', 46, T2, .84, .9, -12, art=.96)
    return p.mix.master(1.6, target=-15.5, drive=1.15, low=1., air=.4)


def summon_layers(out='/tmp'):
    """Two files of exactly the same length, played together: the menu's music, and the choir that is faded in over it."""
    bed, g = summon('bed'); voices = summon('voices', gain=g * 1.08); assert len(bed) == len(voices)
    sf.write(out + '/summon_bed.wav', bed.astype('float32'), SR); sf.write(out + '/summon_choir.wav', voices.astype('float32'), SR); return bed, voices


if __name__ == '__main__':
    if sys.argv[1] == 'summon_layers': summon_layers(*sys.argv[2:]); sys.exit()
    w = sys.argv[1]; x = {'title': title, 'title_horn': lambda: title('horn'), 'shop': shop, 'campaign': campaign, 'lodge': lodge, 'ball_court': ball_court, 'battle': battle, 'boss': boss, 'two_themes': two_themes, 'battle_fast': battle_fast, **{'chorus' + k: (lambda k=k: chorus(k)) for k in 'ABC'}, 'tavern': tavern, 'temple': temple, 'your_room': your_room, 'city_day': city_day, 'city_festival': lambda: city_day(True), 'summon': summon, 'summon_ooh': lambda: summon('ooh'), 'summon_aah': lambda: summon('aah'), 'summon_sing': lambda: summon('sing'), **{'shop_' + k: (lambda k=k: shop(k, 16)) for k in ('flute', 'ocarina', 'fiddle', 'mallets')}}[w](); out = sys.argv[2] if len(sys.argv) > 2 else '/tmp/%s.wav' % w
    sf.write(out, x.astype('float32'), SR); print(w, round(len(x) / SR, 1), 's peak', round(float(np.abs(x).max()), 2))
