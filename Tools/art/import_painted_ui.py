"""Turns the painted UI art (the return of Tools/art/ui_art_handoff) into the game's texture slots.

    python3 Tools/art/import_painted_ui.py <folder with part1/, part2-ornaments/, part2-icons/>

Part 1 -> Assets/Aetherweave/Resources/UI/Relic/ (with .meta files: 9-slice borders, pixels per unit):
  stone_face      -> face_large (tiled), face_small, face_chip: the painted stone as greyscale, with the kit's stepped
                     outline and bevel, so the kit's role tints still colour it
  frame_*         -> rim_large / rim_small / rim_chip: the painted gold as greyscale (tinted gold, pale aether, ...)
                     and inlay_large / inlay_small: the frames' own jade gems, in their own colours
  meander_strip, temple_wall, top_bar_stone -> meander, temple_wall, top_bar (own colours)
Part 2 ornaments -> Resources/UI/Relic/ (own colours): sun_medallion, glyph_ring, skill_disc_rim(_ready), card_frame_3/4/5, banner_red
Part 2 icons    -> overwrite Assets/Aetherweave/Art/Icons (ui_nav_*, ui_home, el_*, pers_* by class), keeping their .meta
"""
import os, sys, shutil
import numpy as np, cv2
from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
import relic_textures as rt   # stepped_mask, lighting, save, OUT, S

ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), "..", ".."))
ICONS = os.path.join(ROOT, "Assets/Aetherweave/Art/Icons")


def load(path):
    return np.asarray(Image.open(path).convert("RGBA")).astype(np.float32) / 255


def resize_rgba(a, w, h):
    """Premultiplied resize, so transparent edges don't bleed dark fringes."""
    pm = a.copy(); pm[..., :3] *= pm[..., 3:4]
    r = cv2.resize(pm, (w, h), interpolation=cv2.INTER_AREA)
    al = np.maximum(r[..., 3:4], 1e-6)
    out = r.copy(); out[..., :3] = np.where(r[..., 3:4] > 0, r[..., :3] / al, 0)
    return np.clip(out, 0, 1)


def lum(rgb):
    return rgb[..., 0] * 0.3 + rgb[..., 1] * 0.59 + rgb[..., 2] * 0.11


# ---------- part 1 ----------

def stone_faces(stone):
    L = lum(stone[..., :3])
    for name, size_u, step_u, bev_u, groove_u, tiled, period in [
            ("face_large", 128, 10, 6, 12, True, 256),
            ("face_small", 64, 7, 4, 7, True, 128),
            ("face_chip", 40, 6, 3, 0, True, 96)]:
        step = step_u * rt.S; bev = bev_u * rt.S
        border = step * 2 + bev + 2
        if tiled:
            P = period; sz = P + 2 * border                       # the centre repeats exactly one stone tile
            g = cv2.resize(L, (P, P), interpolation=cv2.INTER_AREA)
            idx = (np.arange(sz) - border) % P
            grain = g[np.ix_(idx, idx)]
        else:
            sz = size_u * rt.S
            grain = cv2.resize(L, (sz * 2, sz * 2), interpolation=cv2.INTER_AREA)[:sz, :sz]
        v = 0.72 * grain / max(1e-6, grain.mean())                # average ~72% grey: the kit's tint shows through
        v = 0.72 + (v - 0.72) * 1.6                               # a little more relief than the dark original
        m = rt.stepped_mask(sz, sz, step)
        light, d = rt.lighting(m, bev)
        v += light * 0.30
        if groove_u:
            gd = groove_u * rt.S
            v -= 0.16 * np.exp(-((d - gd) ** 2) / (2 * (rt.S * 0.7) ** 2)) * (d > 0)
            v += 0.08 * np.exp(-((d - gd - rt.S * 1.2) ** 2) / (2 * (rt.S * 0.6) ** 2)) * (d > 0)
        v = np.clip(v, 0.25, 1.0)
        rt.save(name, np.dstack([v, v, v, m]), (border, border, border, border))


def frames(part1):
    # template stairs (px) -> game stairs (px): large 40->20, button 45->14, chip 68->12
    for src, rim, inlay, scale, step, band in [
            ("frame_large", "rim_large", "inlay_large", 20 / 40, 20, 16),
            ("frame_button", "rim_small", "inlay_small", 14 / 45, 14, 9),
            ("frame_chip", "rim_chip", None, 12 / 68, 12, 5)]:
        a = load(os.path.join(part1, src + ".png"))
        h, w = a.shape[:2]
        a = resize_rgba(a, max(8, round(w * scale)), max(8, round(h * scale)))
        r, g, b = a[..., 0], a[..., 1], a[..., 2]
        jade = np.clip(((g + b) / 2 - r - 0.10) / 0.15, 0, 1) * (a[..., 3] > 0.05)   # cyan-green gems vs gold
        jade = cv2.GaussianBlur(jade, (0, 0), 0.6)
        L = lum(a[..., :3])
        gold = L[(jade < 0.2) & (a[..., 3] > 0.5)]
        norm = np.percentile(gold, 97) if gold.size else 1.0
        v = np.clip(L / max(1e-3, norm), 0, 1)
        # under a gem, use the gold around it so a tint never shows a dark hole
        if inlay:
            fill = cv2.blur(np.where(jade < 0.2, v, 0), (9, 9)) / np.maximum(cv2.blur((jade < 0.2).astype(np.float32), (9, 9)), 1e-3)
            v = v * (1 - jade) + fill * jade
        border = step * 2 + band + 2
        rt.save(rim, np.dstack([v, v, v, a[..., 3]]), (border,) * 4)
        if inlay:
            out = a.copy(); out[..., 3] = a[..., 3] * jade
            rt.save(inlay, out, (border,) * 4)


def own(part, src, name, w, h, ppu, dim=1.0):
    a = resize_rgba(load(os.path.join(part, src + ".png")), w, h)
    a[..., :3] *= dim
    rt.save(name, a, (0, 0, 0, 0), ppu=ppu)


# ---------- part 2 ----------

ORNAMENTS = [("sun_medallion", 256, 256), ("glyph_ring", 256, 256), ("skill_disc_rim", 256, 256),
             ("skill_disc_rim_ready", 256, 256), ("card_frame_3", 384, 512), ("card_frame_4", 384, 512),
             ("card_frame_5", 384, 512), ("banner_red", 128, 512)]
CLASS_TO_PERSONALITY = {"support": "cute", "controller": "cool", "afflictor": "edgy", "striker": "muscular",
                        "duelist": "suave", "healer": "princely", "guardian": "honorable", "specialist": "roguish"}


def icons(folder):
    pairs = [("nav_home", "ui_home"), ("nav_campaign", "ui_nav_campaign"), ("nav_events", "ui_nav_events"),
             ("nav_summon", "ui_nav_summon"), ("nav_heroes", "ui_nav_heroes"), ("nav_shop", "ui_nav_shop")]
    pairs += [("el_" + e, "el_" + e) for e in ("ember", "verdant", "tide", "solar", "arcane")]
    pairs += [("class_" + c, "pers_" + p) for c, p in CLASS_TO_PERSONALITY.items()]
    for src, dst in pairs:
        p = os.path.join(folder, src + ".png")
        if not os.path.exists(p): print("missing", src); continue
        Image.open(p).convert("RGBA").save(os.path.join(ICONS, dst + ".png"))   # the existing .meta (and its guid) stays
        print("icon", src, "->", dst)
    s = os.path.join(folder, "nav_settings.png")
    if os.path.exists(s):
        rt.save("nav_settings", load(s), (0, 0, 0, 0), ppu=200)


# ---------- part 3: currencies and items ----------

ITEMS = os.path.join(os.path.dirname(ICONS), "Items")
# the shop's item pictures (Art/Items, picked by name in default_content.json); each keeps its .meta and guid
ITEM_PAIRS = [("cur_fang_crystal", "item_fang"), ("cur_moonglint", "item_moonglint"), ("cur_sunfeather", "item_sunfeather"),
              ("cur_gem", "item_gems_small"), ("item_chest", "item_gems_chest"), ("item_gold_sack", "item_gold"),
              ("item_stamina_drink", "item_stamina"), ("item_ticket", "item_ticket"), ("item_ticket_gold", "item_tickets"),
              ("item_tonic", "item_tonic"), ("item_honey_treat", "item_treat"), ("item_selector", "item_selector"),
              ("item_totem_bronze", "item_totem_3"), ("item_totem_silver", "item_totem_4"), ("item_totem_gold", "item_totem_5")]
# the currency marks for counters and prices (Resources/UI/Relic, loaded by UIKit)
CURRENCY_SLOTS = ["cur_gem", "cur_gold", "cur_stamina"]


def items(folder):
    for src, dst in ITEM_PAIRS:
        p = os.path.join(folder, src + ".png")
        if not os.path.exists(p): print("missing", src); continue
        Image.open(p).convert("RGBA").resize((256, 256), Image.LANCZOS).save(os.path.join(ITEMS, dst + ".png"))
        print("item", src, "->", dst)
    for name in CURRENCY_SLOTS:
        p = os.path.join(folder, name + ".png")
        if os.path.exists(p):
            own(folder, name, name, 128, 128, 200)


# ---------- part 4: controls and symbols ----------

# drawn by code as UI slots (Resources/UI/Relic, loaded by UIKit), 128 px at 200 px per unit
CONTROL_SLOTS = ["sym_star_filled", "sym_star_empty", "sym_heart_filled", "sym_heart_empty", "sym_notif_dot",
                 "sym_advantage", "ctl_close", "ctl_back", "ctl_chevron_right", "ctl_plus", "ctl_info", "ctl_check",
                 "ctl_auto", "ctl_speed", "ctl_retreat", "ctl_skip", "ctl_hide", "ctl_advance", "ctl_toggle_on",
                 "ctl_toggle_off", "ctl_slider_thumb"]
# menu icons the database already points at (Art/Icons), replaced in place
CONTROL_ICONS = [("ctl_lock", "ui_lock"), ("sym_buff", "ui_st_up"), ("sym_debuff", "ui_st_down")]


def controls(folder):
    for name in CONTROL_SLOTS:
        if os.path.exists(os.path.join(folder, name + ".png")):
            own(folder, name, name, 128, 128, 200)
    for src, dst in CONTROL_ICONS:
        p = os.path.join(folder, src + ".png")
        if os.path.exists(p):
            Image.open(p).convert("RGBA").save(os.path.join(ICONS, dst + ".png"))
            print("icon", src, "->", dst)


# ---------- part 5: the remaining pieces (Remaining Handoff, Part A) ----------

RELICS = os.path.join(os.path.dirname(ICONS), "Relics")
# A1 and A2: menu, shop-tab, event-tab and battle-status icons the database already points at (Art/Icons)
P5_ICONS = ["menu_background", "menu_login", "menu_daily", "ui_ev_story", "ui_ev_store", "ui_ev_minigame",
            "ui_shop_deals", "ui_shop_summoning", "ui_shop_totems", "ui_shop_supplies", "ui_shop_exchange",
            "ui_shop_armory", "ui_pointer", "ui_st_taunt", "ui_st_guard", "ui_st_enraged", "ui_st_poison",
            "ui_st_paralyze", "ui_st_counter", "ui_st_atk", "ui_st_def", "ui_st_spd", "ui_st_hp"]
# A3: item pictures (Art/Items). item_fang is NOT replaced: that file is the Fang Crystal currency (pack 3);
# the fang necklace goes to the relic set instead.
P5_ITEMS = ["item_totem_hero", "item_scroll", "item_tome", "item_shard", "item_tickets", "item_charm",
            "item_locket", "item_lantern", "item_claw", "item_axe", "item_blade", "item_bow", "item_staff"]
# the six relic pictures relics are drawn with (Art/Relics/relic_0..5), matched to the old shapes
P5_RELICS = [("item_locket", "relic_0"), ("item_charm", "relic_1"), ("item_fang", "relic_2"),
             ("item_shard", "relic_3"), ("item_claw", "relic_4"), ("item_lantern", "relic_5")]
# A4 and the mail icon: UI slots (Resources/UI/Relic), drawn by code
P5_SLOTS = [("menu_mail", 128, 128), ("mail_seal", 128, 128), ("result_banner", 1024, 320), ("result_star_on", 128, 128),
            ("result_star_off", 128, 128), ("reward_ring", 256, 256), ("event_frame", 1024, 640),
            ("asc_orb_on", 128, 128), ("asc_orb_off", 128, 128), ("pedestal", 512, 128),
            ("stat_hp", 128, 128), ("stat_atk", 128, 128), ("stat_def", 128, 128), ("stat_spd", 128, 128)]


def remaining(folder):
    def put(src, dst_dir, dst):
        p = os.path.join(folder, src + ".png")
        if not os.path.exists(p): print("missing", src); return
        Image.open(p).convert("RGBA").resize((256, 256), Image.LANCZOS).save(os.path.join(dst_dir, dst + ".png"))
        print("p5", src, "->", dst)
    for n in P5_ICONS: put(n, ICONS, n)
    for n in P5_ITEMS: put(n, ITEMS, n)
    for src, dst in P5_RELICS: put(src, RELICS, dst)
    for name, w, h in P5_SLOTS:
        if os.path.exists(os.path.join(folder, name + ".png")):
            own(folder, name, name, w, h, 200)


if __name__ == "__main__":
    src = sys.argv[1] if len(sys.argv) > 1 else "."
    p1, p2o, p2i = (os.path.join(src, d) for d in ("part1", "part2-ornaments", "part2-icons"))
    stone_faces(load(os.path.join(p1, "stone_face.png")))
    frames(p1)
    own(p1, "meander_strip", "meander", 320, 128, 800, dim=0.86)       # 16 UI units tall, 5 keys per 40 units
    own(p1, "temple_wall", "temple_wall", 512, 512, 200)
    own(p1, "top_bar_stone", "top_bar", 768, 192, 200)                  # 96 UI units: the top bar's height
    for name, w, h in ORNAMENTS:
        if os.path.exists(os.path.join(p2o, name + ".png")):
            own(p2o, name, name, w, h, 200)
    icons(p2i)
    p3 = os.path.join(src, "part3-items")
    if os.path.isdir(p3): items(p3)
    p4 = os.path.join(src, "part4-controls")
    if os.path.isdir(p4): controls(p4)
    p5 = os.path.join(src, "part5-remaining")
    if os.path.isdir(p5): remaining(p5)
