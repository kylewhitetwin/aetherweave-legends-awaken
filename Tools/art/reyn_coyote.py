#!/usr/bin/env python3
"""Reyn is a coyote (Kyle, 30 Dec 2026): puts Muse's package in place of all his hyena art.
  python3 Tools/art/reyn_coyote.py <unzipped reyn-coyote folder> <empty work folder>
Then: python3 Tools/art/fullbody_emotions.py <work>/emotions, python3 Tools/art/chibi_add.py <work>/chibi,
python3 Tools/art/bust_frames.py. The costumes are made here too, with costume_import's cutter."""
import glob, os, shutil, sys
import cv2, numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Aetherweave")
KILLED = {}

def gaps(a, least=14, low=222, sat=20, soft=205, skip=()):
    """White paper left between his arms, arrows, braid and tail: flat near-white patches, and the pale rim round them.
    skip: boxes (x0, y0, x1, y1) that hold white of his own (eyes, teeth)."""
    c = a[..., :3].astype(int); mn = c.min(2); s = c.max(2) - mn; al = a[..., 3]
    w = ((mn > low) & (s < sat) & (al > 24)).astype(np.uint8)
    for x0, y0, x1, y1 in skip: w[y0:y1, x0:x1] = 0
    n, lab, st, _ = cv2.connectedComponentsWithStats(w, connectivity=8)
    kill = np.isin(lab, [i for i in range(1, n) if st[i, 4] >= least])
    near = (cv2.dilate(kill.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0) & ~kill & (mn > soft - 45) & (s < 34)
    out = a.copy(); out[kill] = 0; k = np.clip((235 - mn) / 110., 0, 1); out[near, 3] = (al[near] * k[near]).astype(np.uint8)
    edge = (cv2.dilate(kill.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0) & ~kill & ~near
    out[edge, 3] = (out[edge, 3] * .75).astype(np.uint8)
    return out, kill

def rd(p): return np.array(Image.open(p).convert("RGBA"))
def small(im, w, h): return Image.fromarray(im).resize((w, h), Image.LANCZOS) if isinstance(im, np.ndarray) else im.resize((w, h), Image.LANCZOS)
def trim(im, pad=0):
    b = im.getchannel("A").point(lambda v: 255 if v > 16 else 0).getbbox(); return im.crop((max(0, b[0] - pad), max(0, b[1] - pad), min(im.width, b[2] + pad), min(im.height, b[3] + pad)))
def fade(im):
    a = np.array(im); H = a.shape[0]; n = int(H * .14); u = np.linspace(1, 0, n); a[H - n:, :, 3] = (a[H - n:, :, 3] * (u * u * (3 - 2 * u))[:, None]).round(); return Image.fromarray(a)

# white of his own: eyes and teeth (source pixels), found by looking
SKIP = {}
def clean(p, key, **k):
    a, kill = gaps(rd(p), skip=SKIP.get(key, ()), **k); KILLED[key] = (rd(p), kill); return a

def ghost(a):
    """His left side came with a pale, unpainted bow behind his leg: out."""
    c = a[..., :3].astype(int); pale = (c.min(2) > 120) & (c.max(2) - c.min(2) < 75) & (a[..., 3] > 0); m = np.zeros(pale.shape, np.uint8)
    for x0, y0, x1, y1 in ((36, 632, 81, 790), (121, 738, 154, 818)): m[y0:y1, x0:x1] = pale[y0:y1, x0:x1]
    n, lab, st, _ = cv2.connectedComponentsWithStats(m, connectivity=8); big = np.isin(lab, [i for i in range(1, n) if st[i, 4] > 25]).astype(np.uint8)
    out = a.copy(); out[(cv2.dilate(big, np.ones((3, 3), np.uint8)) > 0) & (c.min(2) > 70)] = 0; return out

def costume(j, wr, slug):
    import costume_import as ci, fullbody_import as fb
    fig = ci.cutout(Image.open(j("costumes/reyn_%s_fullbody.png" % slug))); a, kill = gaps(np.array(fig), least=20, low=236, sat=12); KILLED["cos_" + slug] = (np.array(fig), kill); fig = Image.fromarray(a)
    wr(fig, "Resources/Costumes/Full/reyn_%s.png" % slug); wr(fb.portrait(fig, "verdant"), "Resources/Costumes/Portraits/reyn_%s.png" % slug)
    wr(Image.open(j("costumes/reyn_%s_reference-sheet.png" % slug)).convert("RGB"), "Resources/Costumes/Sheets/reyn_%s.jpg" % slug, quality=88)
    # the Home cut-out: the portrait's own crop, without its glow
    top, bottom = fb.figure_rows(fig); h = int((bottom - top) * fb.UPPER); cols = np.array(fig.getchannel("A")).astype(np.float32)[top:top + h].sum(0)
    side = int(h * 1.04); x0 = int((cols * np.arange(len(cols))).sum() / cols.sum() - side / 2); wr(fade(fig.crop((x0, top - int(h * .04), x0 + side, top - int(h * .04) + side)).resize((768, 768), Image.LANCZOS)), "Resources/HomeCutouts/reyn_%s.png" % slug)

def main(src, work):
    wr = lambda im, p, **k: (os.makedirs(os.path.dirname(os.path.join(A, p)), exist_ok=True), im.save(os.path.join(A, p), **k))
    j = lambda *p: os.path.join(src, *p)
    wr(trim(Image.fromarray(clean(j("reyn.png"), "full"))), "Art/FullBody/reyn.png")
    wr(small(Image.open(j("core/reyn_portrait.png")).convert("RGB"), 768, 768), "Art/Portraits/reyn.png")
    for n, o in (("home", "Resources/HomeCutouts/reyn.png"), ("pleased", "Resources/Reactions/reyn_pleased.png")):
        wr(fade(small(clean(j("core/reyn_%s.png" % n), n), 768, 768)), o)
    b = Image.open(j("core/reyn_battle.png")).convert("RGB"); wr(b.crop((330, 0, 1482, 1152)).resize((768, 768), Image.LANCZOS), "Art/BattleArt/reyn.png")
    wr(Image.open(j("sheets/reyn_reference_sheet.png")).convert("RGB"), "Resources/Gallery/reyn/Reference sheet.jpg", quality=92)
    for e in ("neutral", "happy", "serious", "surprised", "angry", "sad", "embarrassed", "confused"):
        wr(Image.fromarray(clean(j("expressions/reyn-dustwalker_%s.png" % e), "bust_" + e)), "Art/Expressions/reyn_%s.png" % e)
    for s, l in (("l", "left"), ("r", "right")):
        for k, n in (("full", "fullbody"), ("bust", "bust")): wr(Image.fromarray((ghost if k + s == "fulll" else lambda q: q)(clean(j("profiles/reyn_profile-%s_%s.png" % (l, n)), "side_%s_%s" % (k, s)))), "Resources/Sides/reyn_%s_%s.png" % (k, s))
    for c in ("mirage-dancer", "night-hunter"): costume(j, wr, c)
    os.makedirs(os.path.join(work, "emotions"), exist_ok=True); os.makedirs(os.path.join(work, "chibi/reyn_chibi"), exist_ok=True)
    for f in sorted(glob.glob(j("emotions/*.png"))): Image.fromarray(clean(f, "emo_" + os.path.basename(f)[5:-4])).save(os.path.join(work, "emotions", os.path.basename(f)))
    have = [os.path.basename(f)[:-4] for f in glob.glob(os.path.join(A, "Resources/BattleSprites/reyn_chibi/*.png"))]
    for f in sorted(glob.glob(j("chibi/*.png"))):
        p = os.path.basename(f)[:-4].replace("reyn_chibi_", "")
        if p in have: Image.fromarray(clean(f, "chibi_" + p, **(dict(low=196, sat=30) if p == "downed" else {}))).save(os.path.join(work, "chibi/reyn_chibi", p + ".png"))

if __name__ == "__main__":
    main(*sys.argv[1:3])
    if len(sys.argv) > 3:   # a sheet with everything it cut in magenta
        w, h, ks = 460, 520, list(KILLED); cols = 7; S = Image.new("RGB", (cols * w, -(-len(ks) // cols) * h), (70, 90, 120))
        from PIL import ImageDraw
        d = ImageDraw.Draw(S)
        for i, k in enumerate(ks):
            a, m = KILLED[k]; a = a.copy(); m = cv2.dilate(m.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0; a[m] = (255, 0, 255, 255); im = Image.fromarray(a); im = im.crop(im.getbbox()); im.thumbnail((w - 4, h - 16))
            x, y = i % cols * w, i // cols * h; S.paste(im, (x, y + 14), im); d.text((x + 3, y + 1), k, fill="white")
        S.save(sys.argv[3], quality=88)
