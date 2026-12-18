# Aetherweave Sun Temple UI art — return package

All Part 1 and Part 2 pieces from `ART_BRIEF.md`, at the exact file names and
sizes requested, plus 8 bonus class icons. 36 PNGs total.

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
- `fonts/` — Cinzel + Alegreya Sans + Alegreya Italic TTFs (OFL, licenses
  included) with FONTS_README.md Unity/TextMeshPro setup notes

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
- Edge-clipping audit (all 36 PNGs): banner_red rod finials and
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
