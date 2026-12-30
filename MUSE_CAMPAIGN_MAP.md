# For Muse: the campaign maps

Follow the Sunweaver style sheet. The story mode has two maps on a war-room table: the **world map** and **Tonatitlan's city map**. Both already work, but the land is flat color. This is the art that makes them look painted.

Tezca, a small jade game piece, walks over both. So the shapes matter: **paint over the guide pictures and keep everything where it is.**

**Look:** a hand-painted map on bark paper, like an old Mexican painted book come to life. Rich, warm color with visible brushwork. The two must look like one set.

**Please send Batch 1 first.** I'll put it in the game before you start the rest, so nothing has to be redone.

## Batch 1: the world

### 1. `world_painting.png` (2560 x 1600)

Paint over `world_contours_clean.png`, seen from straight above. `world_contours_labelled.png` tells you what each place is.

**The colors in the guide are heights:** green is low, tan is hills, brown is mountains, white is snow. Thin brown lines are contour lines. Pale blue lines are shallow water.

**Keep where they are:** the coastline, both lakes, the twin volcanoes, the high Andes, the narrow land bridge and every island. The ten red dots on the labelled guide must stay on the same kind of ground.

**Please improve:**
- The coasts: small bays, beaches, cliffs. Stay within a finger's width of the guide's line.
- The far west coast and the south coast are cut off straight in the guide. Make them natural.
- The big river (9) is a few straight lines. Make it a wide, winding jungle river with side streams, ending in the sea in the same place.
- Where the land changes height along a hard line, blend it.

**What grows where:**

| Place | Land |
|---|---|
| 1 Tonatitlan | A wide blue lake in a green valley, reeds round the shore. The little island stays bare, because the city goes there |
| 2 The Jungle Road | Thick, dark green jungle |
| 3 Tetzcatlan | Pine hills round a small clear lake |
| 4 Tlaxcatlan | Golden highlands and maize fields |
| 5 Ek'chan | Flat, dense jungle on pale limestone, with round blue sinkholes |
| 6 Chalchapan | Sandy gulf shore, lagoons, mangroves |
| 7 The Olmec ruins | Misty green swamp |
| 8 Intipacha | High brown and gray peaks with snow, green farm terraces |
| 9 Paranatuba | Endless river jungle |
| 10 Ehecatepec | Dry, windy hills |

**Leave out:** words, borders, compass, ships, roads, buildings, people. The game adds those.

### 2. Nine close-up textures (1024 x 1024 each)

When the player zooms in, these keep the land sharp. Each is seen from straight above, evenly lit, and **tiles with itself on all four sides without a seam**. No big single features, because they'd repeat.

`tex_jungle`, `tex_highland_grass`, `tex_maize`, `tex_swamp`, `tex_rock`, `tex_snow`, `tex_sand`, `tex_sea`, `tex_lake`

Use the same colors and brushwork as the painting.

## Batch 2: places on the world map

Small painted landmarks that stand up from the map. PNG, 1024 x 1024, transparent, seen **from high above at a slant** (you see mostly the roofs, and a little of the front). Light from the upper left. No ground, only a soft shadow at the foot. Each must still read when it's as small as a coin.

- `mark_tonatitlan` a white island city with a great twin-shrined pyramid
- `mark_jungle_village` a small burned village in the trees
- `mark_tetzcatlan` a pale lake city
- `mark_tlaxcatlan` a hill town with a stone ball court
- `mark_ekchan` a white limestone pyramid and a round observatory
- `mark_chalchapan` thatched houses on stilts over water
- `mark_olmec` three giant carved stone jaguar heads, mossy
- `mark_intipacha` a mountain city of fitted stone with a rope bridge
- `mark_paranatuba` an overgrown temple in the river jungle
- `mark_ehecatepec` the biggest pyramid of all, stepped and wind-worn
- `mark_harbor` a small wooden dock with two canoes
- `mark_volcano` one volcano with a little smoke
- `trees_jungle`, `trees_pine`, `trees_palm` one clump each
- `cloud_1`, `cloud_2` soft clouds from above
- `ship_aldent` a foreign wooden sailing ship. This is the one Old World thing here

## Batch 3: the city of Tonatitlan

`city_plan.png` is the real plan, from straight above. `city_look.jpg` is your own painting of the plaza, for the style.

### 1. `city_painting.png` (2560 x 2020)

Paint over the plan, from straight above. **Every street, canal, bridge, gate, causeway and house block stays exactly where it is,** because Tezca walks those streets.

- Paved streets, blue-green canals, plank bridges
- House blocks as flat white-plaster roofs with little courtyards, pots and flowers
- The great temple plaza (bottom middle) and the palace with its royal gardens (top middle)
- The market (right of the middle) with its striped awnings
- The herb garden on its islet (left), the training yard on the west shore
- The floating garden fields (right), green rows with willows
- The lake round it all, and grass on the west shore

No words, compass, people or missions.

### 2. Buildings that stand up

Same rules as Batch 2.

- `city_temple` the twin-shrined great pyramid, one shrine roof red, one blue-green
- `city_palace_hall` the long audience hall with a red roof
- `city_gate` a stone city gate
- `city_tower` a wall tower
- `city_house_1`, `city_house_2`, `city_house_3` white plaster houses with flat roofs
- `city_stall_red`, `city_stall_gold`, `city_stall_green` market stalls with cloth awnings
- `city_school`, `city_clinic`, `city_forge`
- `city_willow`, `city_tree`
- `city_canoe` a dugout canoe, seen from above, pointing up

## New World only

No horses, carts, wheels, metal tools, tiled roofs, glass, lanterns, windmills, wheat, sheep or goats. Boats are dugout canoes and sail canoes. The one exception is `ship_aldent`.
