# Aetherweave Sun Temple UI art — return package

All Part 1 and Part 2 pieces from `ART_BRIEF.md`, at the exact file names and
sizes requested, plus 8 bonus class icons, the Part 3 currency/item icons,
the Part 4 controls/symbols pack, the 51 Part A pieces from
`Aetherweave_Remaining_Handoff` (in `part5-remaining/`), fonts, extra screen
mockups, and `OWNER_DECISIONS.md`.
128 PNGs total (36 original + 17 Part 3 + 24 Part 4 + 51 Part 5).

## Contents
- `part1/` — stone_face, frame_large, frame_button, frame_chip, jade_inlay,
  meander_strip, temple_wall, top_bar_stone (+ contact sheet)
- `part2-ornaments/` — sun_medallion, glyph_ring, skill_disc_rim,
  skill_disc_rim_ready, card_frame_3/4/5, banner_red (+ contact sheet)
- `part2-icons/` — nav_* (7), el_* (5), class_* (8, bonus) (+ contact sheet)
- `part3-items/` — 17 currency/item icons 256x256 transparent: cur_gem,
  cur_gold, cur_stamina, cur_fang_crystal, cur_sunfeather, cur_moonglint,
  item_ticket, item_ticket_gold, item_totem_bronze/silver/gold, item_tonic,
  item_honey_treat, item_stamina_drink, item_chest, item_gold_sack,
  item_selector (+ 2 contact sheets)
- `part4-controls/` — 24 control/symbol icons 256x256 transparent:
  sym_star_filled/empty, sym_heart_filled/empty, sym_notif_dot, sym_buff,
  sym_debuff, sym_advantage, ctl_close/back/chevron_right/plus/info/lock/
  check/auto/speed/retreat/skip/hide/advance, ctl_toggle_on/off,
  ctl_slider_thumb (+ 2 contact sheets)
- `mockups-extra/` — Style 1 mockups for previously unmocked screens:
  events, mail-login, build-team, interact-bond, stage-results,
  hero-ascend-skills (1600x900; names/numbers illustrative, bind real data)
- `part5-remaining/` — 51 pieces from Remaining Handoff Part A (A1 menu/
  shop/event icons, A2 battle status, A3 items/relics/weapons, A4 mail
  seal/result banner+stars/reward ring/event frame/asc pips/pedestal/
  stat icons) at exact requested names/sizes (+ 4 contact sheets)
- `SEND_TO_CLAUDE.md` — paste-ready summary message for Claude
- `OWNER_DECISIONS.md` — Kyle approved Daily Missions, bond Gifts, and
  3-star stage ratings (Part B new features)
- `fonts/` — Cinzel + Alegreya Sans + Alegreya Italic TTFs (OFL, licenses
  included) with FONTS_README.md Unity/TextMeshPro setup notes

## ⚠ Importer: add part5-remaining first
Per the Remaining Handoff (Part D), `Tools/art/import_painted_ui.py` handles
parts 1-4 only. **Add importer lines for the 51 `part5-remaining/` filenames
below before importing, or Part A will be silently skipped.** All 51 were
verified against Part A: exact filenames, exact sizes, RGBA with transparent
backgrounds, and >=10px clear margins; no duplicate basenames in the package.

- A1 (14, all 256x256): menu_background, menu_login, menu_mail, menu_daily,
  ui_ev_story, ui_ev_store, ui_ev_minigame, ui_shop_deals, ui_shop_summoning,
  ui_shop_totems, ui_shop_supplies, ui_shop_exchange, ui_shop_armory,
  ui_pointer
- A2 (10, all 256x256): ui_st_taunt, ui_st_guard, ui_st_enraged, ui_st_poison,
  ui_st_paralyze, ui_st_counter, ui_st_atk, ui_st_def, ui_st_spd, ui_st_hp
- A3 (14, all 256x256): item_totem_hero, item_scroll, item_tome, item_shard,
  item_tickets, item_charm, item_locket, item_lantern, item_claw, item_fang,
  item_axe, item_blade, item_bow, item_staff
- A4 (13): mail_seal 256x256, result_banner 1024x320, result_star_on/off
  256x256, reward_ring 256x256, event_frame 1024x640, asc_orb_on/off 128x128,
  pedestal 512x128, stat_hp/atk/def/spd 128x128

Part A wiring notes: `event_frame.png` and `reward_ring.png` have fully
transparent centres for the art/reward underneath. `result_banner.png` is
blank in the centre — the game writes VICTORY (and, dimmed/tinted, DEFEAT).
`SEND_TO_CLAUDE.md` in this package is a paste-ready summary for Kyle.

## Notes for wiring in
- Frames follow the template masks exactly (stepped geometry, band widths,
  transparent centres), so 9-slicing/tint conversion should map cleanly.
- Seamless pieces were edge-verified: stone_face and temple_wall tile both
  ways; meander_strip (5 exact repeats) and top_bar_stone (8 repeats) tile
  left-to-right.
- Nav icons are flat carved-gold glyphs with no tablet/label baked in, per
  Kyle's element sheet. Element and class icons have the obsidian disc and
  gold ring baked in (also per the sheet), so `glyph_ring.png` is only needed
  for custom/empty medallions — don't double-ring the el_*/class_* icons.
- class_controller is a gold hourglass/binding knot, not a game controller.
- Repainted after review against the Style 1 mockups/element sheet:
  sun_medallion has exactly 12 alternating rays; skill_disc_rim_ready
  blazes gold like the selected Arrow Rain disc; card_frame_5 window
  (x85-683, y97-835) is essentially fully transparent with crest/feathers
  contained in the borders; banner_red fills its full height with fringe
  at the bottom. Remaining note: meander_strip gold is bright — deepen via
  tint if it fights the top bar.
- Edge-clipping audit (original 36 PNGs; Part 3/4 icons were built with
  >=14px transparent margins): banner_red rod finials and
  card_frame_5 top/sides were touching the canvas edge, so both were inset
  (banner content now x4-251; card_frame_5 outer bounds x4-763, y4-1017,
  matching card_frame_3/4 so rarity frames swap at the same rect). All
  icons have >=10px transparent margins; glyph_ring, skill_disc_rim and
  card_frame_3/4 have 4px margins. Part 1 frames are intentionally
  edge-to-edge (template/9-slice geometry) and the opaque textures tile.
- skill_disc_rim_ready is inset further (22px margin) so its gold glow is
  not clipped; its inner opening is ~286px vs ~296px for skill_disc_rim.
  At the same display rect the ready ring reads slightly smaller — scale
  it ~104% if you want the openings to align and can let the glow overflow
  the rect.
