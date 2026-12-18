# Aetherweave: Legends Awaken · UI art brief (Sun Temple Relic)

**For the image generator.** Please paint the user-interface pieces listed below for a mobile fantasy game. The game
already has a working layout; these images replace the plain placeholder textures in it (see `current_placeholders/`).
Exact pixel geometry isn't required: each piece is trimmed, sliced and fitted into the game afterwards. **What matters
is the look: material, lighting and consistency.**

## The style: "Sun Temple Relic"
An Aztec-inspired sun temple in a jungle at dawn. **Carved sandstone and dark obsidian, temple gold, turquoise-jade
inlay, red woven banners.** Polished, painterly mobile-game UI like the attached mockups in `reference/`, especially
`00-element-sheet.jpg` (every component) and `02-home.jpg` (a full screen).

Palette (use these as the anchors):

| Role | Colour |
|---|---|
| Obsidian (panel face) | `#171310` to `#2c2118` |
| Carved sandstone (trim) | `#c89b62`, shadow `#8a6538` |
| Temple gold | `#e3b341`, highlight `#ffd970`, deep `#a87b24` |
| Turquoise jade (inlays only) | `#2ed3c6`, deep `#0e7d78` |
| Banner red | `#b32228`, deep `#7c141b` |

## Rules for every image
1. **Front-facing and flat**, like a UI asset viewed straight on: no perspective, no tilt, no scene and no props.
2. **Light from the top left**, soft, the same on every piece. Bevels catch light top-left and fall into shadow bottom-right.
3. **No text, letters, numbers, logos or watermarks.** No real-world script or religious symbols; use abstract
   step-frets, meanders (Greek-key) and sun motifs.
4. **PNG.** Where it says *transparent*, everything outside the shape must be fully transparent, with no background
   colour, glow or drop shadow outside the shape.
5. Where it says *seamless*, the image must tile with no visible seam (left edge meets right, top meets bottom).
6. Keep detail **crisp and readable when shown small**. These display at about 1/3 of the size you paint them.
7. Use the exact file names below.

---

## Part 1: textures that go straight into the game

### 1. `stone_face.png`: carved stone surface · 1024 × 1024 · **seamless** · opaque
The stone that every panel and button face is made of. Dark volcanic sandstone with fine grain, tiny pits and chips,
and very faint carved step-fret relief. **Even, low-contrast, no strong lighting or vignette** (it repeats).
> Prompt: *seamless tileable texture, dark carved volcanic sandstone, fine grain, small pits and chips, faint shallow
> Aztec step-fret relief carving, even soft lighting, game UI material, no text, top-down flat, 1024x1024*

### 2. `frame_large.png`: carved gold frame for big tablets · 1536 × 1024 · **transparent outside and inside the band**
Follow `templates/frame_large_template.png`: a rectangle with **two-stair stepped corners**, and a **gold band about
32 px wide** around it. The band is ornate: a bright raised outer lip, a carved groove, a rounded gold moulding, and a
dark inner edge. Small **turquoise-jade inlay tiles in gold settings sit in each stepped corner**. The middle (the dark
area of the template) is **empty and transparent**.
> Prompt: *ornate carved temple-gold UI frame, Aztec stepped corners, raised lip and carved groove, small turquoise jade
> inlays in the corners, front view, flat, transparent background and transparent centre, game UI asset, no text*

### 3. `frame_button.png`: gold frame for buttons and tabs · 1536 × 512 · **transparent**
Same frame style as #2 but for a button: `templates/frame_small_template.png`, band about 29 px, the same stepped
corners and corner inlays. Transparent centre.

### 4. `frame_chip.png`: thin frame for chips, counters, plaques · 1024 × 384 · **transparent**
`templates/frame_chip_template.png`. A simpler, thinner gold frame (band about 28 px), with small stepped corners and no
inlays. Transparent centre.

### 5. `jade_inlay.png`: one inlay gem · 256 × 256 · **transparent**
A single **turquoise-jade tile turned 45° (a diamond)**, polished and slightly domed, in a thin gold setting, with a
small highlight top-left. Centred, filling about 70% of the image.

### 6. `meander_strip.png`: Greek-key border band · 1280 × 512 · **seamless left to right**, opaque
A horizontal band of **gold meander (Greek-key) pattern raised on dark obsidian stone**, with thin gold rules along the
top and bottom edges. It runs along the bottom of the top menu bar. Use `templates/meander_template.png` for the size.
> Prompt: *seamless horizontal border strip, raised gold Greek key meander pattern on dark obsidian stone, thin gold
> edge lines, front view, game UI, no text, tileable left to right*

### 7. `temple_wall.png`: wall behind every screen · 1024 × 1024 · **seamless** · opaque
Dark sandstone temple wall: large stone blocks in courses, worn edges, **faint carved step-fret glyphs** on some blocks,
and a hint of jade moss in the cracks. **Keep it dark and low-contrast**, because menus and text sit on top of it.
> Prompt: *seamless tileable dark Aztec temple wall texture, large sandstone blocks, worn edges, faint carved step-fret
> glyphs, subtle moss in cracks, dim warm lighting, low contrast, game background, no text*

### 8. `top_bar_stone.png`: stone for the top menu bar · 1024 × 256 · **seamless left to right**, opaque
A carved obsidian frieze: dark polished stone with a faint repeating band of carved step-frets. Low contrast.

---

## Part 2: ornaments (optional; these will be wired into the game afterwards)
These are drawn in code today. Painted versions bring the game much closer to the mockups.

| File | Size | Notes |
|---|---|---|
| `sun_medallion.png` | 512 × 512, transparent | Gold sun disc with 12 alternating rays and a carved ring; a turquoise gem at the centre. `templates/medallion_template.png`. |
| `glyph_ring.png` | 512 × 512, transparent, **empty centre** | Round carved gold ring with four small jade studs, for element and class icons. `templates/ring_template.png`. |
| `skill_disc_rim.png` | 512 × 512, transparent, empty centre | Heavier ornate round rim for battle skill buttons (see the battle buttons in `00-element-sheet.jpg`). |
| `skill_disc_rim_ready.png` | 512 × 512, transparent | The same rim blazing with a gold sunburst, for a ready ultimate. |
| `card_frame_3.png` · `card_frame_4.png` · `card_frame_5.png` | 768 × 1024, transparent, **empty window** | Hero card frames: 3★ blue-grey carved stone with turquoise corners, 4★ amethyst-purple stone with gold, 5★ gold with a sunburst crest at the top and feather corners. `templates/card_frame_template.png`. |
| `banner_red.png` | 256 × 1024, transparent | A hanging red woven banner with a gold zig-zag pattern, a fringe at the bottom and a gold rod at the top. `templates/banner_template.png`. |
| `nav_home.png`, `nav_campaign.png`, `nav_events.png`, `nav_summon.png`, `nav_heroes.png`, `nav_shop.png`, `nav_settings.png` | 256 × 256 each, transparent | Glossy painted icons like the top menu in `00-element-sheet.jpg`: a house, a jade globe, a sun calendar, a glowing turquoise summoning circle, a paw-print shield, a woven basket and a gold gear. |
| `el_ember.png`, `el_verdant.png`, `el_tide.png`, `el_solar.png`, `el_arcane.png` | 256 × 256 each, transparent | Element glyphs to sit inside `glyph_ring.png`: a flame, a leaf, a water drop, a sun face and a purple star cross. |

---

## Delivering
Send the PNGs with exactly these file names. Several versions of a piece are welcome; name them `_v2`, `_v3` and so on.
