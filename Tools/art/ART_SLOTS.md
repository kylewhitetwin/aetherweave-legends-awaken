# Sun Temple UI: texture slots

The game's UI looks for these files in `Assets/Aetherweave/Resources/UI/Relic/`. Each one has a placeholder
made by `Tools/art/relic_textures.py`. **To use painted art, replace the PNG with one of the same name and size.**
Keep its `.meta` file, which holds the 9-slice border and the import settings. Unity reimports it and every screen
picks it up; no code changes. If a file is deleted, the game falls back to its plain code-drawn shape.

All sprites import at **200 pixels per unit**: 2 texture pixels = 1 UI unit. The screen is 1920 × 1080 units.

## How the pieces stretch (9-slice)
Each frame-type sprite has a **border** (in pixels) on every side. The four corners never stretch. The edges stretch
along their length, and the centre fills the rest. "Tiled" slots repeat the centre and edges instead of stretching
them, so their middle must **tile seamlessly**.

## Tinted vs. own colours
- **Tinted** slots are painted in **light greys and white**. The game colours them per role: obsidian panels, gold
  "selected", turquoise Summon, ember Forge, jade Free, red banner. Paint the *material*, meaning stone grain, chips,
  bevels and carved lines, in greyscale, with the average around 70% grey and highlights near white.
- **Own colour** slots are shown exactly as painted.

## The stepped corner
Every tablet uses the kit's stepped Aztec corner: two stairs cut from each corner. The stair size is given per slot.
Painted art must keep that exact outline (transparent outside it) so frames, faces and masks line up.

| File | Size (px) | Border (px) | Stair (px) | Draw mode | Colour | What it is |
|---|---|---|---|---|---|---|
| `face_large.png` | 256 × 256 | 54 all sides | 20 | Tiled | Tinted | Face of big tablets: panels, popups, cards, dialogue box, banner frames. Carved stone with a bevelled edge, an engraved line just inside it, and a faint step-fret relief in the middle. |
| `face_small.png` | 128 × 128 | 38 | 14 | Sliced | Tinted | Face of buttons, tabs, nav tablets, plaques. Finer stone and a smaller bevel; keep the centre fairly even, because it stretches. |
| `face_chip.png` | 80 × 80 | 32 | 12 | Sliced | Tinted | Face of filter chips, counters, small plaques, bar grooves. |
| `rim_large.png` | 256 × 256 | 58 | 20 | Sliced | Tinted (gold) | The carved gold frame around big tablets: a 16 px ring with a bright outer lip, a carved groove, a rounded band and a dark inner edge. Transparent in the middle. |
| `rim_small.png` | 128 × 128 | 39 | 14 | Sliced | Tinted (gold) | The same frame for buttons and tabs, 9 px wide. |
| `rim_chip.png` | 80 × 80 | 31 | 12 | Sliced | Tinted (gold) | The same frame for chips and plaques, 5 px wide. |
| `inlay_large.png` | 256 × 256 | 58 | 20 | Sliced | Own | Turquoise-jade tiles in gold settings, one in each corner stair of a big tablet. Transparent everywhere else. Laid over the gold rim. |
| `inlay_small.png` | 128 × 128 | 42 | 14 | Sliced | Own | The same for buttons and tabs. |
| `meander.png` | 80 × 32 | none | n/a | Tiled (horizontal) | Own | Gold Greek-key (meander) band on dark stone, running along the foot of the top bar. Must tile left to right. |
| `stone_tile.png` | 256 × 256 | none | n/a | Tiled | Tinted | Plain carved stone, tinted dark, behind the top bar. Must tile both ways. |
| `temple_wall.png` | 256 × 256 | none | n/a | Tiled | Own | The temple wall behind every screen: dark sandstone blocks with faint carved glyphs. Must tile both ways. Keep it dark (it sits behind text). |

## Tips for generating them
- Ask for **"seamless tileable"** for the Tiled ones, and check the seams by placing two copies side by side.
- For the frame pieces, generate at 2× or 4× the size and scale down. Keep the corner outline crisp and the outside
  transparent.
- Keep lighting **from the top left** on everything, so the pieces match one another.
- Avoid text or symbols that read as a particular culture's real writing; abstract step-frets and meanders are
  the style.

## Not slots yet (painted by code for now)
These are still drawn in code. Each could become a slot later: sun-disc medallions, the round element, class and
skill-disc rings, the rarity card frames with feathers and sunburst, the red woven banners, and the nav icons.

## Painted art (v0.3 art pass)
The painted return package lives in `Tools/art/painted_source/`. `python3 Tools/art/import_painted_ui.py <package dir>` rebuilds every slot from it
(stone faces, gold rims, jade inlays, meander, temple wall, top bar, medallion, glyph ring, skill rims, card frames 3/4/5, red banner, nav/element/personality icons).
Code falls back to the drawn versions when a slot PNG is missing.
