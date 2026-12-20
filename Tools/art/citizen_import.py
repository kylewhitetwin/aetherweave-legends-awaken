"""Imports the owner's generic citizen pack (31 types) into Resources/Citizens.

  Resources/Citizens/Full/<type>.png       the full body (already transparent), trimmed, at most 1400 px tall (3D Lodge, story stage)
  Resources/Citizens/Portraits/<type>.png  the half-body portrait, 768x1024 (talk box, story text box)

<type> is the file name without "citizen_" and "_fullbody" (e.g. soldier_puma). The roster, names and roles are in
Runtime/Data/Citizens.cs. Usage: python3 Tools/art/citizen_import.py <portraits folder> <full-bodies folder>
"""
import os, sys
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
OUT = os.path.join(ROOT, "Assets/Aetherweave/Resources/Citizens")


def main():
    pdir, fdir = sys.argv[1], sys.argv[2]
    os.makedirs(os.path.join(OUT, "Full"), exist_ok=True)
    os.makedirs(os.path.join(OUT, "Portraits"), exist_ok=True)
    n = 0
    for f in sorted(os.listdir(fdir)):
        if not f.endswith("_fullbody.png"):
            continue
        key = f[len("citizen_"):-len("_fullbody.png")]
        im = Image.open(os.path.join(fdir, f)).convert("RGBA")
        box = im.getchannel("A").point(lambda v: 255 if v > 24 else 0).getbbox()
        im = im.crop(box)
        if im.height > 1400:
            k = 1400 / im.height
            im = im.resize((round(im.width * k), 1400), Image.LANCZOS)
        im.save(os.path.join(OUT, "Full", key + ".png"))
        p = Image.open(os.path.join(pdir, "citizen_" + key + ".png")).convert("RGBA").resize((768, 1024), Image.LANCZOS)
        p.save(os.path.join(OUT, "Portraits", key + ".png"))
        n += 1
        print("wrote", key, im.size)
    print(n, "citizens")


if __name__ == "__main__":
    main()
