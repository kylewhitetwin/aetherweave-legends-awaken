# Aetherweave Sun Temple UI art — return package

All Part 1 and Part 2 pieces from `ART_BRIEF.md`, at the exact file names and
sizes requested, plus 8 bonus class icons. 36 PNGs total.

## Contents
- `part1/` — stone_face, frame_large, frame_button, frame_chip, jade_inlay,
  meander_strip, temple_wall, top_bar_stone (+ contact sheet)
- `part2-ornaments/` — sun_medallion, glyph_ring, skill_disc_rim,
  skill_disc_rim_ready, card_frame_3/4/5, banner_red (+ contact sheet)
- `part2-icons/` — nav_* (7), el_* (5), class_* (8, bonus) (+ contact sheet)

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
  (x80-687, y92-840) is fully transparent with crest/feathers contained in
  the borders; banner_red fills its full height with fringe at the bottom.
  Remaining note: meander_strip gold is bright — deepen via tint if it
  fights the top bar.
