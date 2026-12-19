"""Square hero portraits (768x768) built from a hero's neutral expression bust.
Superseded on 19 Dec by fullbody_import.py (portraits from the full-body art); kept for heroes that have only a bust.

The bust sits bottom-centre over a dark backdrop with the hero's element glow.
Usage: python3 Tools/art/portraits_from_expressions.py [hero ids...]   (no ids = every hero with a bust)
Reads Assets/Aetherweave/Art/Expressions/<id>_neutral.png, writes Assets/Aetherweave/Art/Portraits/<id>.png.
"""
import json, os, sys
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.join(os.path.dirname(__file__), "..", "..")
EXP = os.path.join(ROOT, "Assets/Aetherweave/Art/Expressions")
OUT = os.path.join(ROOT, "Assets/Aetherweave/Art/Portraits")
ELEMENT = {"ember": (255, 106, 61), "verdant": (56, 211, 159), "tide": (61, 155, 255), "solar": (255, 201, 61), "arcane": (176, 107, 255)}
CONTENT = os.path.join(ROOT, "Assets/Aetherweave/Content/default_content.json")
HEROES = {h["id"]: h["element"].lower() for h in json.load(open(CONTENT, encoding="utf-8"))["characters"]
          if os.path.exists(os.path.join(EXP, h["id"] + "_neutral.png"))}
S = 768


def build(hid):
    el = ELEMENT[HEROES[hid]]
    bg = Image.new("RGBA", (S, S), (18, 15, 23, 255))
    glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(glow)
    d.ellipse((S * 0.08, S * 0.02, S * 0.92, S * 0.86), fill=el + (150,))
    glow = glow.filter(ImageFilter.GaussianBlur(110))
    bg = Image.alpha_composite(bg, glow)
    bust = Image.open(os.path.join(EXP, hid + "_neutral.png")).convert("RGBA")
    k = (S * 0.97) / bust.height
    bust = bust.resize((max(1, int(bust.width * k)), int(bust.height * k)), Image.LANCZOS)
    bg.alpha_composite(bust, ((S - bust.width) // 2, S - bust.height))
    bg.save(os.path.join(OUT, hid + ".png"))
    print("wrote", hid + ".png")


if __name__ == "__main__":
    for h in (sys.argv[1:] or HEROES):
        build(h)
