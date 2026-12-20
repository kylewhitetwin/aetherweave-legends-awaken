# 3D Lodge textures

Drop the artist's tileable PNGs here as `tex_<surface>.png`. The 3D Lodge loads them at run time (no content update) and falls back to its code-made textures for any that are missing. Import settings come from `AetherweaveImporter`: Default type, sRGB, mipmaps, Repeat (Clamp for `_medallion` and `_door_`), Bilinear, aniso 4, max 1024.

The names it looks for are `stone_paving`, `plaza_stone`, `stone_block_wall`, `temple_stone_dark`, `plaster_wall`, `roof_red`, `wood_planks`, `water_lake`, `fret_trim`, `banner_fabric_red`, `awning_striped`, `gold_leaf` and `grass_chinampa`. See the texture spec answers in HANDOFF.md.
