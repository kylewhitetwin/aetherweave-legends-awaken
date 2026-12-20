"""Imports the NPC art package (story people who are not heroes, and the Ironshod enemies) into the game.

Source: the unzipped "aetherweave-npc-package" folder (portraits/, full-bodies/, expressions/, enemies/),
with white gaps already cut out.

Writes:
  Resources/Story/Cast/<key>_full.png      the whole figure, trimmed (story stage)
  Resources/Story/Cast/<key>_<emotion>.png the 8 busts cut from a 4x2 expression sheet (text box), or, for
                                           people without a sheet, <key>_neutral.png from the top of the portrait
  Art/Enemies/<id>.png                     768x768 enemy art, transparent
Each new PNG gets a sprite .meta (copied from a hero expression's) so Resources.Load<Sprite> finds it.

Usage: python3 Tools/art/npc_cast_import.py <package folder>
"""
import os, sys, uuid
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
CAST = os.path.join(ROOT, "Assets/Aetherweave/Resources/Story/Cast")
ENEMIES = os.path.join(ROOT, "Assets/Aetherweave/Art/Enemies")
META_TEMPLATE = os.path.join(ROOT, "Assets/Aetherweave/Art/Expressions/bram_neutral.png.meta")

# package file name -> cast key (the speaker's name in lower case, spaces as underscores)
PEOPLE = {
    "balam": "balam", "itzel": "itzel", "yaotl": "yaotl", "ameyal": "ameyal", "ollin": "ollin",
    "aldent": "aldent", "neli": "neli", "priest": "priest", "coralgate_lord": "coralgate_lord",
    "runner": "runner",            # Tavi Fleetfoot before he joins (prologue alarm)
    "stallholder": "stallholder",  # Renzo Maiz before he joins (stage 1-1)
}
EMOTIONS = ["neutral", "happy", "serious", "surprised", "angry", "sad", "embarrassed", "confused"]  # sheet order, 4x2
ENEMY = {"enemy_raider_captain": "raider_captain", "enemy_raider_a": "raider_boar", "enemy_raider_b": "raider_ram",
         "enemy_raider_c": "raider_badger", "enemy_warhound": "warhound_tracker"}
BUST_SHARE = 0.62  # a bust from a half-body portrait: the top 62% of the figure


def trim(im, pad=4):
    box = im.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()
    if not box:
        return im
    l, t, r, b = box
    return im.crop((max(0, l - pad), max(0, t - pad), min(im.width, r + pad), min(im.height, b + pad)))


def save(im, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path)
    meta = path + ".meta"
    if not os.path.exists(meta):
        lines = open(META_TEMPLATE, encoding="utf-8").read().splitlines()
        lines = ["guid: " + uuid.uuid4().hex if l.startswith("guid: ") else l for l in lines]
        open(meta, "w", encoding="utf-8", newline="\n").write("\n".join(lines) + "\n")
    print("wrote", os.path.relpath(path, ROOT), im.size)


def main(src):
    for name, key in PEOPLE.items():
        full = os.path.join(src, "full-bodies", "npc_%s_fullbody.png" % name)
        if os.path.exists(full):
            save(trim(Image.open(full).convert("RGBA")), os.path.join(CAST, key + "_full.png"))
        sheet = os.path.join(src, "expressions", "%s_expressions.png" % name)
        if os.path.exists(sheet):
            s = Image.open(sheet).convert("RGBA")
            cw, ch = s.width // 4, s.height // 2
            for i, emo in enumerate(EMOTIONS):
                c = s.crop(((i % 4) * cw, (i // 4) * ch, (i % 4 + 1) * cw, (i // 4 + 1) * ch))
                save(trim(c, 0), os.path.join(CAST, "%s_%s.png" % (key, emo)))
        else:
            por = os.path.join(src, "portraits", "npc_%s.png" % name)
            if os.path.exists(por):
                p = trim(Image.open(por).convert("RGBA"), 0)
                b = trim(p.crop((0, 0, p.width, int(p.height * BUST_SHARE))), 0)
                if b.height > 650:
                    b = b.resize((round(b.width * 650 / b.height), 650), Image.LANCZOS)
                save(b, os.path.join(CAST, key + "_neutral.png"))
    for name, eid in ENEMY.items():
        f = os.path.join(src, "enemies", name + ".png")
        if os.path.exists(f):
            e = Image.open(f).convert("RGBA").resize((768, 768), Image.LANCZOS)
            save(e, os.path.join(ENEMIES, eid + ".png"))


if __name__ == "__main__":
    main(sys.argv[1])
