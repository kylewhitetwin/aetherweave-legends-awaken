"""Muse's stand-up pictures for the world map (Batch 2, 29 Dec) made ready: python3 -I Tools/art/map_marks.py <folder with all her pngs>
Her soft shadows came cut into boxes: they go, and the game lays its own. Purple fringes on the smoke and the thin cloud turn white,
and the colour runs on past each edge, so no pale line shows when it's small. .bytes files, read by CampaignMapMarks.cs."""
import os, sys, io
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage as nd
src = sys.argv[1]; out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Aetherweave/Resources/MapArt")
MARKS = "tonatitlan jungle_village tetzcatlan tlaxcatlan ekchan chalchapan olmec intipacha paranatuba ehecatepec harbor volcano".split()
for n, size in [("mark_" + m, 512) for m in MARKS] + [(t, 384) for t in ("trees_jungle", "trees_pine", "trees_palm", "cloud_1", "cloud_2", "ship_aldent")]:
    a = np.asarray(Image.open(os.path.join(src, n + ".png")).convert("RGBA")).astype(np.float32); A = a[..., 3]
    if not n.startswith("cloud"):
        solid = A > 190; lab, k = nd.label(nd.binary_dilation(solid, iterations=2)); big = 1 + int(np.argmax(nd.sum(solid, lab, range(1, k + 1))))
        body = (lab == big) & solid; ys = np.where(body.any(1))[0]; keep = nd.binary_dilation(body, iterations=3)
        cut = int(ys[0] + (ys[-1] - ys[0]) * 0.55); low = np.zeros_like(keep); low[cut:] = True   # the box lies in the lower half; smoke rises above
        A = np.where(low & ~keep, 0, A); a[..., 3] = A
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    violet = (np.minimum(r, b) - g > 14) & (A > 0)
    if n in ("mark_volcano", "cloud_2", "cloud_1"):
        L = np.where(violet, np.maximum(np.maximum(r, g), b), 0); w = nd.binary_dilation(violet, iterations=2) & (np.minimum(r, b) - g > 4)
        for i, c in enumerate((232, 234, 238)): a[..., i] = np.where(w, np.maximum(a[..., 1], 0.5 * a[..., i] + 0.5 * c), a[..., i])
    ys, xs = np.where(A > 8); a = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    m = a[..., 3] > 200; idx = nd.distance_transform_edt(~m, return_distances=False, return_indices=True); edge = a[..., 3] < 40
    for i in range(3): a[..., i] = np.where(edge, a[..., i][idx[0], idx[1]], a[..., i])
    h, w = a.shape[:2]; s = max(h, w); o = np.zeros((s, s, 4), np.float32); x = (s - w) // 2; o[s - h:, x:x + w] = a      # stands on the picture's foot
    for i in range(3): o[..., i][o[..., 3] == 0] = a[..., i].mean()
    im = Image.fromarray(o.clip(0, 255).astype(np.uint8), "RGBA").resize((size, size), Image.LANCZOS)
    f = io.BytesIO(); im.save(f, "PNG", optimize=True); open(f"{out}/{n}.bytes", "wb").write(f.getvalue()); print(n, len(f.getvalue()) // 1024, "KB", round(h / s, 2))
