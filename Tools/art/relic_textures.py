"""Sun Temple Relic UI textures: carved stone tablets, gold rims, jade inlays, meander strip, stone and temple-wall tiles.

Writes PNGs (and Unity .meta files with sprite borders) into Assets/Aetherweave/Resources/UI/Relic/.
UIKit loads each slot by name and falls back to its code-drawn shape when a file is missing, so any of these
can be replaced by painted art of the same name, size and border (see Tools/art/ART_SLOTS.md).

Faces and rims are drawn light grey so the kit's tints (gold, obsidian, aether, red, jade) still colour them.
Inlays, the meander strip and the wall tile carry their own colours and are not tinted.

Run:  python3 Tools/art/relic_textures.py      (needs numpy, opencv-python, cairocffi, pillow)
"""
import os, uuid, math
import numpy as np, cv2, cairocffi as cairo
from PIL import Image

ROOT = os.path.join(os.path.dirname(__file__), "..", "..")
OUT = os.path.normpath(os.path.join(ROOT, "Assets/Aetherweave/Resources/UI/Relic"))
S = 2              # texture pixels per UI unit (sprites import at 100*S pixels per unit)
PPU = 100 * S
rng = np.random.default_rng(7)


# ---------- helpers ----------

def periodic_noise(p, cells, octaves=4, seed=0):
    """Smooth noise that tiles with period p (pixels) in both directions."""
    r = np.random.default_rng(seed)
    out = np.zeros((p, p), np.float32); amp = 1.0; tot = 0.0
    for o in range(octaves):
        n = max(2, cells * (2 ** o))
        lat = r.random((n, n)).astype(np.float32)
        big = cv2.resize(np.tile(lat, (3, 3)), (3 * p, 3 * p), interpolation=cv2.INTER_CUBIC)
        out += amp * big[p:2 * p, p:2 * p]; tot += amp; amp *= 0.5
    out /= tot
    return (out - out.min()) / max(1e-6, out.max() - out.min())


def stepped_mask(w, h, step, inset=0, ss=4):
    """Anti-aliased mask of the kit's stepped-corner rectangle (two stairs of `step` px), inset by `inset` px."""
    W, H = w * ss, h * ss
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32) + 0.5
    x = xx / ss - inset; y = yy / ss - inset
    iw, ih = w - 2 * inset, h - 2 * inset
    inside = (x >= 0) & (y >= 0) & (x < iw) & (y < ih)
    dx = np.minimum(x, iw - x); dy = np.minimum(y, ih - y)
    cut = ((dx < step * 2) & (dy < step)) | ((dx < step) & (dy < step * 2))
    m = (inside & ~cut).astype(np.float32)
    return cv2.resize(m, (w, h), interpolation=cv2.INTER_AREA)


def lighting(mask, width):
    """Bevel shading: +1 lit (top-left), -1 shadowed (bottom-right) near the edge, fading inward over `width` px.
    Also returns the distance (px) from the edge."""
    pad = int(width) + 4                              # the shapes touch the texture edge: measure against empty space
    mp = np.pad(mask.astype(np.float32), pad)
    d = cv2.distanceTransform((mp > 0.5).astype(np.uint8), cv2.DIST_L2, 5).astype(np.float32)
    blur = cv2.GaussianBlur(mp, (0, 0), max(1.0, width * 0.45))
    gx = cv2.Sobel(blur, cv2.CV_32F, 1, 0, ksize=3); gy = cv2.Sobel(blur, cv2.CV_32F, 0, 1, ksize=3)
    g = np.sqrt(gx * gx + gy * gy)
    light = (gx + gy) / (np.percentile(g[g > 0], 99) + 1e-6) * 1.6   # slope facing down-right catches the top-left light
    sl = (slice(pad, -pad), slice(pad, -pad))
    return np.clip(light, -1, 1)[sl], d[sl]


def save(name, rgba, border_px, tiled=False, ppu=None):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name + ".png")
    Image.fromarray(np.clip(rgba * 255 + 0.5, 0, 255).astype(np.uint8), "RGBA").save(path)
    meta = path + ".meta"
    guid = uuid.uuid4().hex
    if os.path.exists(meta):  # keep the guid so references survive regeneration
        for line in open(meta):
            if line.startswith("guid:"): guid = line.split()[1]
    b = border_px  # left, bottom, right, top
    open(meta, "w").write(META.format(guid=guid, ppu=ppu or PPU, l=b[0], bt=b[1], r=b[2], t=b[3]))
    print("wrote", name, rgba.shape[1], "x", rgba.shape[0], "border", b)


META = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
  isReadable: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: {ppu}
  spriteBorder: {{x: {l}, y: {bt}, z: {r}, w: {t}}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 8
  textureShape: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID:
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""


# ---------- stone face (tinted by the kit) ----------

def fret(P):
    """A faint step-fret relief that repeats every P px (carved into large tablets)."""
    surf = cairo.ImageSurface(cairo.FORMAT_A8, P, P); c = cairo.Context(surf)
    c.set_line_width(max(2, P / 40)); c.set_source_rgba(0, 0, 0, 1)
    u = P / 10.0
    for ox in (-P, 0, P):
        for oy in (-P, 0, P):
            x, y = ox + 2 * u, oy + 2 * u
            c.move_to(x, y + 6 * u); c.line_to(x, y); c.line_to(x + 6 * u, y); c.line_to(x + 6 * u, y + 4 * u)
            c.line_to(x + 2 * u, y + 4 * u); c.line_to(x + 2 * u, y + 2 * u); c.line_to(x + 4 * u, y + 2 * u); c.stroke()
    a = np.frombuffer(surf.get_data(), np.uint8).reshape(P, surf.get_stride())[:, :P].astype(np.float32) / 255
    return cv2.GaussianBlur(a, (0, 0), 1.2)


def face(name, size_u, step_u, bevel_u, groove_u, tiled, carve_fret=False):
    sz = size_u * S; step = step_u * S; bev = bevel_u * S
    border = step * 2 + bev + 2
    P = sz - 2 * border                         # the repeating centre, so Tiled images join seamlessly
    m = stepped_mask(sz, sz, step)
    g = periodic_noise(P, 2, 4, seed=len(name))
    fine = periodic_noise(P, 20, 3, seed=len(name) + 9)
    idx = (np.arange(sz) - border) % P
    G = g[np.ix_(idx, idx)]; F = fine[np.ix_(idx, idx)]
    v = 0.70 + 0.08 * (G - 0.5) + 0.16 * (F - 0.5)
    light, d = lighting(m, bev)
    pits = ((F > 0.9) & (d > bev * 1.5)).astype(np.float32)
    v -= cv2.GaussianBlur(pits, (0, 0), 0.8) * 0.12
    if carve_fret:
        v -= 0.12 * fret(P)[np.ix_(idx, idx)] * (d > bev * 2.5)
    v += light * 0.30
    # a thin engraved groove just inside the bevel (the carved border line)
    gd = groove_u * S
    v -= 0.16 * np.exp(-((d - gd) ** 2) / (2 * (S * 0.7) ** 2)) * (d > 0)
    v += 0.08 * np.exp(-((d - gd - S * 1.2) ** 2) / (2 * (S * 0.6) ** 2)) * (d > 0)
    v = np.clip(v, 0.3, 1.0)
    rgba = np.dstack([v, v, v, m])
    save(name, rgba, (border, border, border, border), tiled)
    return border


# ---------- gold rim (tinted by the kit) ----------

def rim(name, size_u, step_u, ring_u):
    sz = size_u * S; step = step_u * S; ring = int(ring_u * S)
    outer = stepped_mask(sz, sz, step)
    inner = stepped_mask(sz, sz, step, inset=ring)
    m = np.clip(outer - inner, 0, 1)
    light, d = lighting((outer > 0.5).astype(np.float32), ring)
    t = np.clip(d / max(1, ring), 0, 1)                     # 0 outer edge .. 1 inner edge
    v = 0.86 + 0.18 * light                                  # the gold band, lit top-left
    v += 0.14 * np.exp(-((t - 0.08) ** 2) / 0.004)           # bright outer lip
    v -= 0.42 * np.exp(-((t - 0.24) ** 2) / 0.0025)          # carved groove
    v += 0.12 * np.exp(-((t - 0.55) ** 2) / 0.02)            # rounded main band highlight
    v -= 0.45 * np.clip((t - 0.86) / 0.14, 0, 1)             # dark inner edge where it meets the face
    v = np.clip(v, 0.25, 1.0)
    border = step * 2 + ring + 2
    save(name, np.dstack([v, v, v, m]), (border, border, border, border))


# ---------- jade inlay corners (own colours, overlaid on the rim) ----------

def inlay(name, size_u, step_u, tile_u):
    sz = size_u * S; step = step_u * S; tile = tile_u * S
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, sz, sz)
    c = cairo.Context(surf)
    for cx, cy in [(0, 0), (1, 0), (0, 1), (1, 1)]:
        # the tile sits in the stair of each corner, inside the rim
        x = step * 1.35 if cx == 0 else sz - step * 1.35
        y = step * 1.35 if cy == 0 else sz - step * 1.35
        c.save(); c.translate(x, y); c.rotate(math.pi / 4)
        h = tile / 2
        c.rectangle(-h - S, -h - S, tile + 2 * S, tile + 2 * S); c.set_source_rgb(0.66, 0.48, 0.14); c.fill()   # gold setting
        g = cairo.LinearGradient(-h, -h, h, h)
        g.add_color_stop_rgb(0, 0.62, 0.98, 0.92); g.add_color_stop_rgb(0.45, 0.18, 0.78, 0.72); g.add_color_stop_rgb(1, 0.05, 0.38, 0.36)
        c.rectangle(-h, -h, tile, tile); c.set_source(g); c.fill()
        c.rectangle(-h * 0.55, -h * 0.55, tile * 0.3, tile * 0.18); c.set_source_rgba(1, 1, 1, 0.55); c.fill()    # glint
        c.restore()
    a = to_rgba(surf)
    border = int(step * 2 + tile + 4)
    save(name, a, (border, border, border, border))


def to_rgba(surf):
    w, h = surf.get_width(), surf.get_height()
    buf = np.frombuffer(surf.get_data(), np.uint8).reshape(h, surf.get_stride() // 4, 4)[:, :w].astype(np.float32) / 255
    b, g, r, a = buf[..., 0], buf[..., 1], buf[..., 2], buf[..., 3]
    safe = np.maximum(a, 1e-6)
    return np.dstack([r / safe, g / safe, b / safe, a]) * (a[..., None] > 0) + 0


# ---------- meander (Greek key) strip, tiles horizontally ----------

def meander(name, height_u=16, period_u=40):
    H = height_u * S; W = period_u * S
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); c = cairo.Context(surf)
    gb = cairo.LinearGradient(0, 0, 0, H)
    gb.add_color_stop_rgb(0, 0.16, 0.12, 0.09); gb.add_color_stop_rgb(1, 0.07, 0.055, 0.045)
    c.rectangle(0, 0, W, H); c.set_source(gb); c.fill()
    u = H / 8.0                                   # grid unit
    lw = u * 0.95
    def key(off_x, col):
        c.set_source_rgb(*col); c.set_line_width(lw); c.set_line_join(cairo.LINE_JOIN_MITER); c.set_line_cap(cairo.LINE_CAP_SQUARE)
        pts = [(0, 6.5), (0, 1.5), (4, 1.5), (4, 4.5), (2, 4.5), (2, 3.0)]
        c.move_to(off_x + pts[0][0] * u, pts[0][1] * u)
        for px, py in pts[1:]: c.line_to(off_x + px * u, py * u)
        c.stroke()
        c.move_to(off_x - u * 0.5, 6.5 * u); c.line_to(off_x + 5.5 * u, 6.5 * u); c.stroke()   # the running baseline
    unit = W / 2.0
    for k in range(-1, 3):
        key(k * unit + u * 1.0 + S * 0.6, (0.32, 0.2, 0.06))       # shadow
        key(k * unit + u * 1.0, (0.89, 0.70, 0.26))                  # gold
    c.set_source_rgb(0.66, 0.48, 0.14)
    c.rectangle(0, 0, W, S); c.fill(); c.rectangle(0, H - S, W, S); c.fill()
    save(name, to_rgba(surf), (0, 0, 0, 0))


# ---------- plain stone tile (tinted), and the carved temple wall (own colours) ----------

def stone_tile(name, size_px=256):
    g = periodic_noise(size_px, 4, 5, seed=3); f = periodic_noise(size_px, 24, 2, seed=4)
    v = np.clip(0.80 + 0.16 * (g - 0.5) + 0.08 * (f - 0.5) - (f > 0.94) * 0.1, 0.5, 1.0)
    save(name, np.dstack([v, v, v, np.ones_like(v)]), (0, 0, 0, 0))


def wall(name, size_px=256):
    g = periodic_noise(size_px, 4, 5, seed=11); f = periodic_noise(size_px, 32, 2, seed=12)
    base = 0.55 + 0.35 * (g - 0.5) + 0.12 * (f - 0.5)
    # stone courses: blocks 128 wide x 64 tall, alternate rows offset by half
    yy, xx = np.mgrid[0:size_px, 0:size_px]
    row = yy // 64; xo = (xx + (row % 2) * 64) % 128; yo = yy % 64
    mortar = ((xo < 3) | (yo < 3)).astype(np.float32)
    edge = np.clip(1 - np.minimum(np.minimum(xo, 128 - xo), np.minimum(yo, 64 - yo)) / 6.0, 0, 1)
    v = base * (1 - 0.55 * mortar) - 0.10 * edge * (1 - mortar)
    # a carved step-fret glyph on every other block
    surf = cairo.ImageSurface(cairo.FORMAT_A8, size_px, size_px); c = cairo.Context(surf)
    c.set_line_width(5); c.set_source_rgba(0, 0, 0, 1)
    for (bx, by) in [(64, 32), (192 - 64 + 64, 96), (0, 160), (128, 224)]:
        bx %= size_px; by %= size_px
        for dx in (-size_px, 0, size_px):
            for dy in (-size_px, 0, size_px):
                x, y = bx + dx, by + dy
                c.move_to(x - 30, y + 14); c.line_to(x - 30, y - 14); c.line_to(x + 10, y - 14); c.line_to(x + 10, y + 4)
                c.line_to(x - 10, y + 4); c.line_to(x - 10, y - 4); c.stroke()
                c.move_to(x + 30, y - 14); c.line_to(x + 30, y + 14); c.line_to(x - 10 + 26, y + 14); c.stroke()
    a8 = np.frombuffer(surf.get_data(), np.uint8).reshape(size_px, surf.get_stride())[:, :size_px].astype(np.float32) / 255
    carve = cv2.GaussianBlur(a8, (0, 0), 1.0)
    v = v - 0.22 * carve + 0.10 * np.roll(np.roll(carve, -2, 0), -2, 1)
    v = np.clip(v, 0.05, 1.0)
    col = np.array([0.20, 0.155, 0.12], np.float32)            # warm dark sandstone in shadow
    rgb = v[..., None] * col[None, None, :] * 1.15
    save(name, np.dstack([rgb, np.ones_like(v)]), (0, 0, 0, 0))


if __name__ == "__main__":
    # face sprites match UIKit's code-drawn shapes: Rounded (step 10), RoundedSmall (step 7), Pill (step 6)
    face("face_large", 128, 10, 6, 12, tiled=True, carve_fret=True)
    face("face_small", 64, 7, 4, 7, tiled=True)
    face("face_chip", 40, 6, 3, 0, tiled=False)
    rim("rim_large", 128, 10, 8)
    rim("rim_small", 64, 7, 4.5)
    rim("rim_chip", 40, 6, 2.5)
    inlay("inlay_large", 128, 10, 7)
    inlay("inlay_small", 64, 7, 5)
    meander("meander")
    stone_tile("stone_tile")
    wall("temple_wall")
