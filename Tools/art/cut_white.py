"""Clear missed white background from finished cut-out art (portraits, costumes, citizens...).
Usage: python3 Tools/art/cut_white.py Tools/art/cutout_holes.json
The JSON maps a PNG path to a list of [x, y] points, one inside each white gap or floor patch
the original cut-out missed. Each point's near-white region becomes transparent (see chibi_import.cut_holes).
Run it once on the original art: a second run would nibble the soft edge left by the first."""
import json, sys, os
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from chibi_import import cut_holes

def main(path):
    for png, pts in json.load(open(path)).items():
        a = np.array(Image.open(png).convert("RGBA"))
        b = cut_holes(a, pts)
        if (a != b).any():
            Image.fromarray(b).save(png)
            print("cut", png, int((a[..., 3] != b[..., 3]).sum()), "px")

if __name__ == "__main__":
    main(sys.argv[1])
