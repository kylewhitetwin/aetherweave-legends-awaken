# Costume art

Made by `Tools/art/costume_import.py` from the owner's costume pack. Each costume is `<hero id>_<costume id>`
(Linden's hero id is `rowan`):

- `Portraits/` 768x768 head-to-waist portrait on the element glow (menus, battle)
- `Full/` the whole figure, cut out and transparent (3D Lodge, art viewer, Costumes tab)
- `Sheets/` the reference sheet (View sheet, art viewer)

The costume list itself is in `Content/default_content.json` (`costumes` on each hero). Loaded at run time; replace a
file to update its art. See HANDOFF.md, "Costumes".
