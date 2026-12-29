"""Import a hero's chibi battle poses into the Battle Sprite Test (owner, 22 Dec 2026).

usage:
  python3 Tools/art/chibi_import.py <folder> <set_id> [--name "Chibi Hildergrant"] [--fx sparkle|embers]
                                    [--ranged] [--ultfx cardring|sunburst|none] [--hero hildergrant] [--facing left]

Enemies (22 Dec): four poses, idle / attack / hurt / downed, drawn facing left: import with --facing left and
--hero <enemy id>; the set id is <enemy id>_chibi.

<folder> holds <hero>_chibi_<pose>.webp|png (or bare <pose>.png). Pose ids: see POSES. Legacy names
attack1_windup / attack2_strike map to windup / strike. White backgrounds are keyed out; files with real
alpha keep it. Output: Assets/Aetherweave/Resources/BattleSprites/<set_id>/<pose>.png + set.json (no
_flash/_grey copies: the renderer does those). Necks and hand points are estimated, then
Tools/art/chibi_overrides/<set_id>.json (e.g. {"idle": {"neck": [470, 478], "claws": [782, 412]}}) is
applied on top. A review sheet with the marks goes to /tmp/<set_id>_review.png.
"""
import argparse, glob, json, os, re, sys
import numpy as np, cv2
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT_ROOT = os.path.join(ROOT, "Assets", "Aetherweave", "Resources", "BattleSprites")
OVR_ROOT = os.path.join(ROOT, "Tools", "art", "chibi_overrides")
# Heroes have 10 poses (owner, 23 Dec: cut from 16 for APK size and a shorter art pipeline). The six cut poses
# (skill_windup, idle_low, stunned, dodge, cheer, recover) fall back in the game; DROPPED skips them if a folder has them.
POSES = ["idle", "windup", "strike", "hurt", "skill", "ultimate", "downed", "victory", "guard", "entrance",
         "attack", "farm_dig", "farm_carry"]   # farm_*: the chinampas (29 Dec); attack: the enemy template's one strike pose (enemies: idle, attack, hurt, downed)
DROPPED = ["skill_windup", "idle_low", "stunned", "dodge", "cheer", "recover"]
LEGACY = {"attack1_windup": "windup", "attack2_strike": "strike"}
CANVAS = 1024


def find_sources(folder):
    found = {}
    for path in sorted(glob.glob(os.path.join(folder, "*"))):
        base, ext = os.path.splitext(os.path.basename(path))
        if ext.lower() not in (".webp", ".png"): continue
        if "parts" in base or "contact" in base or "sheet" in base: continue
        m = re.search(r"_chibi_(.+)$", base)
        pid = m.group(1) if m else base
        pid = LEGACY.get(pid, pid)
        if pid in POSES and (pid not in found or ext.lower() == ".png"):
            found[pid] = path
    return found


STEEL = False   # --steel: the art has pale grey metal (blades, armour) and no painted floor, so key only true white


def key_white(rgb):
    """Flood-fill the pale, low-chroma border region; soft alpha at its edge; un-premultiply against white."""
    a = rgb.astype(np.float32)
    H, W = a.shape[:2]
    mn, mx = a.min(-1), a.max(-1)
    pale = (((mn > 238) & (mx - mn < 16)) if STEEL else ((mn > 232) | ((mn > 170) & (mx - mn < 22)))).astype(np.uint8)
    mask = np.zeros((H + 2, W + 2), np.uint8)
    for seed in [(0, 0), (W - 1, 0), (0, H - 1), (W - 1, H - 1), (W // 2, 0), (0, H // 2), (W - 1, H // 2), (W // 2, H - 1)]:
        if pale[seed[1], seed[0]] == 1: cv2.floodFill(pale, mask, seed, 2)
    bg = pale == 2
    # enclosed holes (gaps between the cape, arms and cards): flat near-white islands the flood fill can't reach.
    # Teeth and eye whites are shaded (mean ~245), background holes are flat (~250+).
    hole = ((mn > 235) & (mx - mn < 14) & ~bg).astype(np.uint8)
    n, lab, st, _ = cv2.connectedComponentsWithStats(hole, connectivity=8)
    for i in range(1, n):
        if st[i, 4] < 150: continue
        comp = lab == i
        if st[i, 4] >= 2500 or mn[comp].mean() >= 248.5: bg |= comp
    # a painted floor shadow: light warm/cool grey that joins the white background, only in the lower part of the
    # figure (it lies on the ground), so headdresses and pale hair up top are never touched
    ys = np.nonzero(~bg)[0]
    if len(ys) and not STEEL:
        top, bot = ys.min(), ys.max()
        cut = int(top + 0.5 * (bot - top))
        loose = (mn > 140) & (mx - mn < 32); loose[:cut] = False
        walk = (bg | loose).astype(np.uint8)
        n, lab = cv2.connectedComponents(walk, connectivity=4)
        keep = np.unique(lab[bg]); keep = keep[keep > 0]
        bg = bg | (np.isin(lab, keep) & loose)
    band = (cv2.dilate(bg.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0) & ~bg
    alpha = np.ones(mn.shape, np.float32); alpha[bg] = 0
    alpha[band] = np.clip((255 - mn[band]) / 105, 0, 1)
    alpha = cv2.GaussianBlur(alpha, (0, 0), 0.6); alpha[bg] = 0
    al = np.clip(alpha, 1e-3, 1)[..., None]
    out = np.zeros((H, W, 4), np.float32)
    out[..., :3] = np.clip((a - (1 - al) * 255) / al, 0, 255)
    out[..., 3] = alpha * 255
    out[alpha < 0.02] = 0
    return out.astype(np.uint8)


def drop_ground(rgba):
    """Peel a faint painted floor shadow: light, low-chroma pixels (warm or cool grey) reachable from the
    transparent outside without crossing any darker or more colourful pixel. Teeth, eye whites and highlights
    sit inside dark line art, so the flood can't reach them."""
    c = rgba[..., :3].astype(np.int16)
    mn, mx = c.min(-1), c.max(-1)
    out_ = rgba[..., 3] <= 8
    shadowy = (mn > 138) & (mx - mn < 27)
    walk = (out_ | shadowy).astype(np.uint8)
    n, lab = cv2.connectedComponents(walk, connectivity=4)
    outside_labels = np.unique(lab[out_])
    reach = np.isin(lab, outside_labels[outside_labels > 0]) & shadowy & ~out_
    out = rgba.copy()
    out[reach] = 0
    # feather the new edge
    a = out[..., 3].astype(np.float32)
    edge = (cv2.dilate(reach.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0) & ~reach
    a[edge] *= 0.6
    out[..., 3] = a.astype(np.uint8)
    return out


def peel_white_floor(rgba):
    """--steel sets: a lying pose can still sit on a pale painted patch. Peel only near-white, low-chroma pixels that
    reach the outside, so grey steel (darker than the patch) stays."""
    c = rgba[..., :3].astype(np.int16); mn, mx = c.min(-1), c.max(-1)
    out_ = rgba[..., 3] <= 8
    mean = c.mean(-1)
    pale = (mean > 236) & (mx - mn < 32)
    ys = np.nonzero(~out_)[0]
    if len(ys): pale[: int(ys.min() + 0.45 * (ys.max() - ys.min()))] = False   # only the lower part, where the patch lies
    n, lab = cv2.connectedComponents((out_ | pale).astype(np.uint8), connectivity=4)
    keep = np.unique(lab[out_]); reach = np.isin(lab, keep[keep > 0]) & pale & ~out_
    out = rgba.copy(); out[reach] = 0
    return out


def cut_holes(rgba, points):
    """Clear background gaps the keyer missed (white between an arm and a head, between arrows...): each point
    names one; the near-white region around it (8-connected) becomes transparent, with a soft edge."""
    if not points: return rgba
    c = rgba[..., :3].astype(np.int16); mn, mx = c.min(-1), c.max(-1)
    pale = ((mn > 228) & (mx - mn < 18) & (rgba[..., 3] > 8)).astype(np.uint8)
    n, lab = cv2.connectedComponents(pale, connectivity=8)
    kill = np.zeros(pale.shape, bool)
    for x, y in points:
        x, y = int(x), int(y)
        # the nearest pale pixel within a few px of the point, so a rough click still hits the gap
        y0, y1, x0, x1 = max(0, y - 6), y + 7, max(0, x - 6), x + 7
        ys, xs = np.nonzero(lab[y0:y1, x0:x1])
        if len(ys) == 0: print("  no gap at", (x, y)); continue
        k = np.argmin((ys + y0 - y) ** 2 + (xs + x0 - x) ** 2)
        kill |= lab == lab[ys[k] + y0, xs[k] + x0]
    out = rgba.copy()
    a = out[..., 3].astype(np.float32); a[kill] = 0
    edge = (cv2.dilate(kill.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0) & ~kill
    a[edge] *= 0.55
    out[..., 3] = a.astype(np.uint8); out[kill] = 0
    return out


def load_pose(path, lying=False):
    im = Image.open(path)
    if im.mode in ("RGBA", "LA") or (im.mode == "P" and "transparency" in im.info):
        arr = np.array(im.convert("RGBA"))
        if (arr[..., 3] < 250).mean() > 0.05:      # real alpha: keep it
            rgba = arr
        else:
            rgba = key_white(arr[..., :3])
    else:
        rgba = key_white(np.array(im.convert("RGB")))
    if rgba.shape[0] != CANVAS or rgba.shape[1] != CANVAS:
        rgba = np.array(Image.fromarray(rgba).resize((CANVAS, CANVAS), Image.LANCZOS))
    if STEEL: return peel_white_floor(rgba) if lying else rgba
    return drop_ground(rgba)


def measure(pid, rgba):
    al = rgba[..., 3]
    ys, xs = np.nonzero(al > 3)
    x0, y0, x1, y1 = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
    bbox = [int(max(0, x0 - 4)), int(max(0, y0 - 4)), int(min(CANVAS, x1 + 4)), int(min(CANVAS, y1 + 4))]
    op = al > 128
    oy, ox = np.nonzero(op)
    top, bottom = int(oy.min()), int(oy.max())
    h = bottom - top
    lying = pid == "downed" or (x1 - x0) > 1.4 * (y1 - y0)
    if lying: ax = float(ox.mean())
    else: ax = float(np.median(ox[oy > bottom - 140]))
    anchor = [round(ax, 1), bottom]
    neck = []
    if not lying:
        cx = float(ox.mean())
        best = []
        for y in range(int(top + 0.32 * h), int(top + 0.52 * h)):
            row = np.nonzero(op[y])[0]
            if len(row) == 0: continue
            # the opaque run around the centre-of-mass column
            runs = np.split(row, np.nonzero(np.diff(row) > 1)[0] + 1)
            run = min(runs, key=lambda r: 0 if r[0] <= cx <= r[-1] else min(abs(r[0] - cx), abs(r[-1] - cx)))
            best.append((run[-1] - run[0], y, (run[0] + run[-1]) / 2))
        if best:
            best.sort()
            pick = sorted(best[:3], key=lambda b: b[1])[1] if len(best) >= 3 else best[0]
            ny = pick[1]
            # x: centre of the head (the opaque part above the neck)
            hx = ox[oy < ny]
            neck = [int(round(float(np.median(hx)) if len(hx) else pick[2])), int(ny)]
        else:
            neck = [int(cx), int(top + 0.42 * h)]
    # hand points: the extreme opaque points left/right in the upper 70%, ignoring the tail's low-left area
    upper = op.copy(); upper[int(top + 0.7 * h):] = False
    claws = []
    uy, ux = np.nonzero(upper)
    if len(ux):
        r = np.argmax(ux); claws += [int(ux[r]), int(uy[r])]
        if neck:
            okl = ~((ux < neck[0]) & (uy > neck[1] + 0.25 * h))
            if okl.any():
                li = np.nonzero(okl)[0][np.argmin(ux[okl])]
                claws += [int(ux[li]), int(uy[li])]
        else:
            l = np.argmin(ux); claws += [int(ux[l]), int(uy[l])]
    return dict(id=pid, anchor=anchor, bbox=bbox, neck=neck, claws=claws, lying=bool(lying))


def review(set_id, folder_out, poses):
    S = 360; cols = 4; rows = (len(poses) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * S, rows * S), (30, 28, 38))
    for i, p in enumerate(poses):
        bg = Image.new("RGBA", (CANVAS, CANVAS), (45, 40, 55, 255))
        bg.alpha_composite(Image.open(os.path.join(folder_out, p["id"] + ".png")))
        d = ImageDraw.Draw(bg)
        if p["neck"]:
            x, y = p["neck"]; d.line([(x - 200, y), (x + 200, y)], fill=(0, 255, 255), width=5)
            d.ellipse([x - 14, y - 14, x + 14, y + 14], fill=(0, 255, 255))
        c = p["claws"]
        for k in range(0, len(c) - 1, 2):
            d.ellipse([c[k] - 18, c[k + 1] - 18, c[k] + 18, c[k + 1] + 18], outline=(255, 0, 255), width=7)
        ax, ay = p["anchor"]; d.ellipse([ax - 14, ay - 14, ax + 14, ay + 14], fill=(0, 255, 0))
        d.text((20, 20), p["id"], fill=(255, 255, 255), font_size=56) if hasattr(d, "text") else None
        sheet.paste(bg.convert("RGB").resize((S, S)), ((i % cols) * S, (i // cols) * S))
    path = f"/tmp/{set_id}_review.png"; sheet.save(path); return path


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("folder"); ap.add_argument("set_id")
    ap.add_argument("--name"); ap.add_argument("--hero")
    ap.add_argument("--fx", default="embers", choices=["embers", "sparkle", "clover", "water", "arcane"])
    ap.add_argument("--ranged", action="store_true")
    ap.add_argument("--ultfx", default="none", choices=["cardring", "sunburst", "clover", "jadeflower", "splash", "none"])
    ap.add_argument("--facing", default="right", choices=["right", "left"], help="which way the art faces: heroes right, enemies left")
    ap.add_argument("--steel", action="store_true", help="pale grey metal in the art and no painted floor: key only true white")
    a = ap.parse_args()
    global STEEL; STEEL = a.steel
    src = find_sources(a.folder)
    if "idle" not in src: sys.exit("no idle pose found in " + a.folder)
    out = os.path.join(OUT_ROOT, a.set_id); os.makedirs(out, exist_ok=True)
    for f in glob.glob(os.path.join(out, "*_flash.png*")) + glob.glob(os.path.join(out, "*_grey.png*")): os.remove(f)
    ovr = {}
    op = os.path.join(OVR_ROOT, a.set_id + ".json")
    if os.path.exists(op): ovr = json.load(open(op))
    poses = []
    for pid in POSES:
        if pid not in src: continue
        rgba = load_pose(src[pid], lying=(pid == "downed"))
        rgba = cut_holes(rgba, ovr.get(pid, {}).get("holes"))
        from defringe import defringe          # trims the thin white halo left along the edge
        rgba = defringe(rgba)[0]
        Image.fromarray(rgba).save(os.path.join(out, pid + ".png"))
        p = measure(pid, rgba)
        for k, v in ovr.get(pid, {}).items():
            if k != "holes": p[k] = v
        poses.append(p)
        print(f"{pid:13s} anchor {p['anchor']}  neck {p['neck']}  claws {p['claws']}")
    hero = a.hero or a.set_id.replace("_chibi", "")
    js = dict(name=a.name or ("Chibi " + hero.title()), hero=hero, kind="poses", fx=a.fx, ranged=a.ranged,
              ultfx=a.ultfx, canvas=CANVAS, heightPx=900, heightM=1.4, poses=poses)
    if a.facing == "left": js["facing"] = "left"   # enemy art: the game mirrors his motion, not the picture
    json.dump(js, open(os.path.join(out, "set.json"), "w"), indent=1)
    missing = [p for p in POSES if p not in src and p != "attack"]
    if missing: print("missing poses (the screen falls back):", ", ".join(missing))
    print("review sheet:", review(a.set_id, out, poses))


if __name__ == "__main__":
    main()
