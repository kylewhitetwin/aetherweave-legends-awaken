# Muse handoff: full-body emotions, next six heroes (27 Dec 2026)

Same job as the Tezca, Tlachi, Tochin and Mazātl sets: 14 full-body feelings per hero, for the campaign's story stage.

**Status: all six delivered and imported (27 Dec, content v190).** Xico, Mateo, Bram, Reyn, Kanek and Tzayul each have 14 poses in `Art/FullBody/<id>_<feeling>.png` and busts for the six new feelings in `Art/Expressions`. They came on one foot line and mostly one size; the import scaled six poses (Xico's frightened and yelling, Mateo's grieving, Bram's frightened, Tzayul's frightened and surprised, 3 to 7%) and cleared the white gaps (many between Tzayul's tail feathers and in Reyn's quiver) and Tzayul's floor shadows.

## The six heroes

Several heroes were renamed during the 26 Dec story review. **Name the files by the game id (left column)**, which never changes, whatever the hero is called now.

| File prefix (game id) | Old name | New name | Species | Notes for the look |
|---|---|---|---|---|
| `xico` | Xico Notchear | **Xico Ocelotl** | Ocelot, 24 | War Captain of the Maizecrown (Tlaxcatlan). Native. Keep his notched ear. |
| `kael` | Kael Emberclaw | **Mateo de Triana** | Tiger, 31 | The Ashen Duelist, from Seville, Spain. An Old World hero, so his Spanish duelist look (rapier, Old World clothes) stays. |
| `bram` | Bram Hornsby | **Bram Mudjaw** | Alligator, 28 | Arena Brawler from the chinampas of Tonatitlan. Big (6'8"). Native. |
| `reyn` | Reyn Dustwalker | **Reyn Dustwalker** (unchanged) | Running hyena, 29 | Desert Scout from the dry country to the north. Native. |
| `marrek` | Marrek Tidewell | **Kanek Ha'** | Otter, 32 | The Smuggler's Grin, from Chalchapan's harbour on the Gulf coast. Native. He carries his father's knotted star-reading cord (not a compass) and a bark tally book. |
| `tzayul` | Tzayul Verdance | **Tzayul Quetzalli** | Resplendent quetzal, 17 | Herald-in-Training from Tetzcatlan. Native. Drums and a conch, not bells (small copper bells are fine). |

## The 14 feelings (one file each)

`angry, awe, confused, determined, embarrassed, frightened, grieving, happy, neutral, sad, serious, surprised, teary, yelling`

Files: `<game id>_<feeling>.png`, for example `kael_grieving.png` (not `mateo_grieving.png`) and `marrek_teary.png` (not `kanek_teary.png`).

## Spec (same as the last sets)

- **Full body**, head to feet, **1136 × 2032**, transparent background.
- **The same framing in every pose:** the hero keeps his size and stands in the same place, so he doesn't jump on stage when his feeling changes. Gestures (a raised fist, a hand to the face) can move.
- **No floor shadow or ground patch** under the feet, and **no white gaps** left between the legs, arms or tail. The last sets had a few: white floor patches under Tochin's feet, and a white gap between Tlachi's legs in "grieving".
- **Same size in every pose.** In the last sets some poses came out smaller or floated above the floor line: Tlachi's surprised was 14% smaller and his yelling about 220 px off the floor; some of Mazātl's and Tochin's poses were 4–7% smaller. They were fixed in import, but keeping feet on one line at one size saves that work.
- Use his current design: the same outfit as his existing portrait and full body.
- Native heroes: nothing Old World in their outfits (no steel buckles, no boots with laces). Mateo is the exception.

## Why these six

After Tezca, Tlachi, Mazātl and Tochin, they speak the most in the campaign: Xico 78 lines, Mateo 66, Bram 57, Reyn 57, Kanek 42 and Tzayul 41. If they come in batches, that's the order.

## For reference: the sets already delivered

| File prefix used | Game id | Current name |
|---|---|---|
| `hector` | `hector` | Tlachi Tepan |
| `pip` | `pip` | Tochin Meztli |
| `linden` | `rowan` | Mazātl Pahtli (Muse's files said `linden`; the game id is `rowan`) |
| `tezca`, `tezca_prince` | same | Tezca |
