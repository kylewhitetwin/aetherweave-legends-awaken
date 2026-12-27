# 3D Lodge textures

Drop the artist's tileable PNGs here as `tex_<surface>.png`. The 3D Lodge loads them at run time (no content update) and falls back to its code-made textures for any that are missing. Import settings come from `AetherweaveImporter`: Default type, sRGB, mipmaps, Repeat (Clamp for `_medallion` and `_door_`), Bilinear, aniso 4, max 1024.

The names it looks for are `stone_paving`, `plaza_stone`, `stone_block_wall`, `temple_stone_dark`, `plaster_wall`, `roof_red`, `wood_planks`, `water_lake`, `fret_trim`, `banner_fabric_red`, `awning_striped`, `gold_leaf` and `grass_chinampa`. See the texture spec answers in HANDOFF.md.

## Batch 2 (installed 19 Dec 2026)
fret_trim, gold_leaf, awning_striped, banner_fabric_red (banners, rug, blanket),
door_wood_carved (palace, temple, tavern and street doors, 0–1 on a flat panel),
plaza_medallion (two sun discs on the temple plaza, either side of the stair),
grass_chinampa (now repeats every 12 m on the chinampas).

## Ruins heads (27 Dec 2026)
tex_ruins_head_a / _b / _c: the owner's three giant jaguar heads for the Ruins battle stage (`BattleStageRuins.cs`), cut to
the picture, 1024 on the long side. Clear pixels carry the nearest stone colour so no rim shows. Don't re-crop them: the
stage knows where each mud edge runs.

## Optional slots the game already looks for (drop in by name)
| File | Format | Where |
|---|---|---|
| tex_pano_day.png / tex_pano_night.png (delivered as pano_*, renamed on install) | RGBA 4096×1024 (4:1), sky transparent, wraps left↔right seamlessly, horizon about 10% up from the bottom | Mountain ring around the whole lake; replaces the code peaks. Day serves dawn/dusk too (tinted). One alone serves all times. |
| window.png / window_night.png | 512×512 (or 512×640), non-tiling | Street-house windows; night version is drawn unlit (glows) |
| books.png | 512×256, tiles left↔right | Bookshelf rows in your room |
| foliage_frond.png | RGBA 512, leaves on transparency | Every plant (crossed fans); replaces the code-made fronds |

## Batch 3 (installed 19 Dec 2026)
tex_pano_day / tex_pano_night (both code mountain rings hidden while a panorama is present),
tex_window, tex_books, tex_foliage_frond, and the fixed tex_gold_leaf. tex_window_night added the same day.

## Stylized pass 1 (installed 20 Dec 2026, owner's picks)
From the Lynocs stylized texture pack (CC0, itch.io): tex/nrm_stone_block_wall = Stone Wall 13 (warm sandstone brick),
tex/nrm_stone_paving = Cobble Stone 6, and the new tex/nrm_pool_tile = Tiles 3 (the bathhouse pool floor). The carved
temple_stone_dark and plaza_stone stay as they were (owner: keep the Aztec carvings on the landmarks). Don't run
Aetherweave > Graphics > Make Lodge Normal Maps over these: their normal maps come from the pack.

## Stylized pass 3 (installed 20 Dec 2026, owner's picks)
tex/nrm_plaster_wall = Lynocs Indoor Walls 4 (smooth cream; houses still tint it), tex/nrm_wood_planks = Lynocs Wood
Planks 3, tex/nrm_grass_chinampa = Game Buffs Grass_37, tex/nrm_roof_red = the new plaster multiplied to a painted red
(it covers red-painted plaster: shrines, trims), tex_water_lake = Lynocs Water 4. The sky: tex_sky_pano_day / _dawn /
_dusk / _night are the upper halves of the Free Stylized Hand-Painted Skybox's Cloudy03, Dawn_Cloudy, Sunset_Cloudy and
Midnight_Stars, 4096x1024, wrapped on the sky dome (`SkyDomeUV`); without them the code gradient returns.
