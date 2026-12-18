"""Chapter battle themes (II-V), a boss theme and the battle sounds added with the impact polish.
Run from the repo root:  python3 Tools/music/chapters.py  (writes into Assets/Aetherweave/Audio)."""
import os, sys, numpy as np, wave
sys.path.insert(0, os.path.dirname(__file__))
# reuse the instruments from synth.py without running its songs
src = open(os.path.join(os.path.dirname(__file__), 'synth.py')).read().split('np.random.seed(3)')[0]
exec(src)
OUT_M = 'Assets/Aetherweave/Audio/Music/'; OUT_S = 'Assets/Aetherweave/Audio/SFX/'
np.random.seed(11)

def song(bpm, bars, tail=3):
    b = 60 / bpm; L = bars * 4 * b
    return b, L, np.zeros(int((L + tail) * SR))

# ---------- Chapter II · Skyreach Isles: airy, bright, soaring (D major) ----------
b, L, buf = song(120, 16)
prog = [[38, 50, 54, 57], [35, 47, 50, 54], [31, 43, 47, 50], [33, 45, 49, 52]]  # D Bm G A
for bar in range(16):
    ch = prog[bar % 4]; t0 = bar * 4 * b
    add(buf, t0, 0.22 * pad([note(n + 12) for n in ch[1:]], 4 * b, 0.07))
    for k in range(4): add(buf, t0 + k * b, 0.3 * saw_bass(note(ch[0] + 12), b * 0.9, 0.05))
    for k in range(8): add(buf, t0 + k * b / 2, 0.14 * bell(note(ch[1 + k % 3] + 24), 0.9))
    for k in range(4):
        add(buf, t0 + k * b, (0.5 if k % 2 == 0 else 0.35) * kick(0.3, 100, 50))
        for q in range(2): add(buf, t0 + k * b + q * b / 2 + b / 4, 0.12 * shaker())
    for k in (1, 3): add(buf, t0 + k * b, 0.22 * snare(0.2))
mel = [74, 76, 78, 81, 78, 76, 74, 73, 71, 74, 78, 83, 81, 78, 76, 74]
for bar in range(4, 16):
    for k in range(4):
        n = mel[((bar - 4) * 4 + k) % 16]
        if (bar * 4 + k) % 9 == 5: continue
        add(buf, bar * 4 * b + k * b, 0.2 * flute(note(n), b * 0.9))
finish(buf, L, OUT_M + 'music_battle_ch2.wav', 0.8)

# ---------- Chapter III · Duskwood: eerie, woody, swaying 6/8 feel (E minor) ----------
b, L, buf = song(96, 16)
prog = [[40, 52, 55, 59], [36, 48, 52, 55], [38, 50, 54, 57], [35, 47, 51, 54]]  # Em C D B
for bar in range(16):
    ch = prog[bar % 4]; t0 = bar * 4 * b
    add(buf, t0, 0.3 * pad([note(n) for n in ch[1:]], 4 * b, 0.025))
    add(buf, t0, 0.32 * saw_bass(note(ch[0]), 2 * b, 0.03)); add(buf, t0 + 2 * b, 0.28 * saw_bass(note(ch[0] + 7), 2 * b, 0.03))
    for k in range(12):  # triplet marimba, low and hollow
        add(buf, t0 + k * b / 3, (0.2 if k % 3 == 0 else 0.11) * marimba(note(ch[1 + k % 3] + 12), 0.5))
    for k in range(4): add(buf, t0 + k * b, (0.5 if k % 2 == 0 else 0.3) * tom(90 if k % 2 == 0 else 120, 0.4))
    add(buf, t0 + 3.66 * b, 0.25 * tom(160, 0.25))
mel = [76, 79, 78, 76, 75, 76, 71, 0, 72, 76, 74, 72, 71, 72, 74, 0]
for bar in range(8, 16):
    for k in range(2):
        n = mel[((bar - 8) * 2 + k) % 16]
        if n: add(buf, bar * 4 * b + k * 2 * b, 0.17 * flute(note(n), 2 * b * 0.95))
finish(buf, L, OUT_M + 'music_battle_ch3.wav', 0.8)

# ---------- Chapter IV · Wyrmroot Hollows: deep, heavy, rumbling (C minor) ----------
b, L, buf = song(104, 16)
prog = [[36, 48, 51, 55], [32, 44, 48, 51], [34, 46, 50, 53], [31, 43, 47, 50]]  # Cm Ab Bb G
for bar in range(16):
    ch = prog[bar % 4]; t0 = bar * 4 * b
    add(buf, t0, 0.26 * pad([note(n) for n in ch[1:]], 4 * b, 0.02))
    for k in range(8): add(buf, t0 + k * b / 2, 0.36 * saw_bass(note(ch[0] - 12 + (12 if k in (3, 7) else 0)), b * 0.45, 0.035))
    for k in range(4): add(buf, t0 + k * b, (0.8 if k % 2 == 0 else 0.5) * taiko(0.7))
    add(buf, t0 + 3.5 * b, 0.45 * taiko(0.5)); add(buf, t0 + 1.75 * b, 0.3 * tom(70, 0.4))
    if bar % 2 == 1: add(buf, t0 + 2 * b, 0.18 * bell(note(ch[2] + 12), 2.5))
mel = [60, 63, 67, 65, 63, 62, 60, 59, 60, 63, 68, 67, 65, 63, 62, 60]
for bar in range(8, 16):
    for k in range(4):
        n = mel[((bar - 8) * 4 + k) % 16]
        add(buf, bar * 4 * b + k * b, 0.13 * pad([note(n)], b * 0.95, 0.2))
finish(buf, L, OUT_M + 'music_battle_ch4.wav', 0.8)

# ---------- Chapter V · The Loom of Night: dark, starry, driving (B minor) ----------
b, L, buf = song(128, 16)
prog = [[35, 47, 50, 54], [31, 43, 47, 50], [38, 50, 54, 57], [33, 45, 49, 52]]  # Bm G D A
for bar in range(16):
    ch = prog[bar % 4]; t0 = bar * 4 * b
    add(buf, t0, 0.3 * pad([note(n) for n in ch[1:]] + [note(ch[1] + 12)], 4 * b, 0.06))
    for k in range(8): add(buf, t0 + k * b / 2, 0.3 * saw_bass(note(ch[0]), b * 0.45, 0.06))
    arp = [ch[1] + 24, ch[2] + 24, ch[3] + 24, ch[2] + 24]
    for k in range(16): add(buf, t0 + k * b / 4, 0.07 * bell(note(arp[k % 4]), 0.6))
    for k in range(4): add(buf, t0 + k * b, 0.6 * kick())
    for k in (1, 3): add(buf, t0 + k * b, 0.3 * snare())
    add(buf, t0 + 3.75 * b, 0.4 * taiko(0.4))
lead = [71, 74, 78, 76, 74, 73, 71, 69, 71, 74, 79, 78, 76, 74, 73, 74]
for bar in range(8, 16):
    for k in range(4):
        n = lead[((bar - 8) * 4 + k) % 16]
        add(buf, bar * 4 * b + k * b, 0.18 * flute(note(n), b * 0.85))
finish(buf, L, OUT_M + 'music_battle_ch5.wav', 0.8)

# ---------- Boss: urgent, heavy drums, rising brass-like pads (D minor) ----------
b, L, buf = song(148, 16)
prog = [[38, 50, 53, 57], [38, 50, 53, 58], [34, 46, 50, 53], [37, 49, 52, 57]]  # Dm Dm(b6) Bb A
for bar in range(16):
    ch = prog[bar % 4]; t0 = bar * 4 * b
    add(buf, t0, 0.34 * pad([note(n) for n in ch[1:]] + [note(ch[3] + 12)], 4 * b, 0.12))
    for k in range(16): add(buf, t0 + k * b / 4, 0.24 * saw_bass(note(ch[0] + (12 if k % 8 == 6 else 0)), b * 0.22, 0.08))
    for k in range(4): add(buf, t0 + k * b, 0.8 * taiko(0.5)); add(buf, t0 + k * b + b / 2, 0.35 * kick(0.2))
    for k in (1, 3): add(buf, t0 + k * b, 0.38 * snare())
    if bar % 4 == 3:
        for q in range(4): add(buf, t0 + 3 * b + q * b / 4, 0.3 * tom(140 + q * 30, 0.2))
lead = [62, 64, 65, 69, 70, 69, 65, 64, 62, 65, 69, 74, 73, 70, 69, 65]
for bar in range(4, 16):
    for k in range(4):
        n = lead[((bar - 4) * 4 + k) % 16]
        add(buf, bar * 4 * b + k * b, 0.17 * pad([note(n + 12), note(n + 19)], b * 0.9, 0.3))
finish(buf, L, OUT_M + 'music_boss.wav', 0.8)

# ---------- sounds ----------
def write_sfx(sig, name, gain=0.9):
    sig = sig / np.max(np.abs(sig)) * gain
    with wave.open(OUT_S + name, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((sig * 32767).astype(np.int16).tobytes())
    print(name, round(len(sig) / SR, 2), 's')

# impact: a short heavy thud with a crack on top, played on every hit beside the old hit sound
N = int(0.28 * SR); t = np.arange(N) / SR
thud = np.sin(2 * np.pi * np.cumsum(55 + 140 * np.exp(-t * 45)) / SR) * np.exp(-t * 16)
crack = np.random.randn(N); crack = (crack - lp(crack, 0.25)) * np.exp(-t * 70)
write_sfx(thud * 1.0 + crack * 0.5, 'sfx_impact.wav', 0.85)
# ready: a rising three-note chime with a shimmer, for a skill coming off cooldown
buf = np.zeros(int(1.1 * SR))
for i, n in enumerate((79, 83, 86)): add(buf, i * 0.07, 0.5 * bell(note(n), 0.9))
N = len(buf); t = np.arange(N) / SR
sh = np.random.randn(N); sh = (sh - lp(sh, 0.5)) * np.exp(-t * 6) * np.minimum(1, t / 0.15) * 0.08
write_sfx(buf + sh, 'sfx_ready.wav', 0.5)
# tip: a soft two-note pop for the companion's suggestion
buf = np.zeros(int(0.4 * SR)); add(buf, 0, 0.5 * marimba(note(84), 0.3)); add(buf, 0.08, 0.5 * marimba(note(88), 0.3))
write_sfx(buf, 'sfx_tip.wav', 0.4)
