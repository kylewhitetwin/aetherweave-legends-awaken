# Tools

Developer tools that live outside `Assets/`, so Unity ignores them. All of them run without Unity. They need `mono` (for `mcs` and `mono`) and `python3`.

## Checks
| Command | What it does |
| --- | --- |
| `Tools/compile_check.sh` | Compiles every runtime and editor script against the stubs in `Tools/stubs`. This catches C# errors without opening Unity. |
| `Tools/sim/test.sh` | Logic tests: pity limits, duplicates and Totems, ascension caps and star colours, the weapon banner and rebates, signature and class weapon rules, relics, the dungeon run, login, save migration, and the class mechanics (poison, paralysis, slow, counter, Specialist tricks), the tutorial unlocks, Interact hearts, bonus stories, the daily cap on repeat gems and the Weaver's Path. Ends with `ALL PASS`. |

## Balance scorecard
`Tools/sim/score.sh [campaign|heroes|towers|events|all]` measures the whole game against the balance plan's goals (https://claude.ai/artifact/EdXXDgotwjzX9fdHB4joXK) with the real `BattleEngine`. The campaign takes about 30 seconds, everything about 7 minutes.

- **campaign**, **events**: six teams per fight (five everyday mixes and five 5-stars) at the level and gear in `path.json` for that chapter, plus the best team possible. Wins, rounds, and what is off goal (`out/campaign_off_goal.txt`). A duel is fought by its own hero. Where the story puts a hero in the team (`requiredHero`), every team has him.
- **heroes**: each hero in three teams; how tough the enemies can be before the team wins only half. 100 is the middle hero.
- **towers**: every floor for a growing, a strong and the best team.
- Fights run up to 3,000 turns, so one that drags on shows as long, not lost. Ascension milestones count.
- `baseline/` holds the numbers from before the rebalance (26 Dec 2026).

## Older balance simulators
`Tools/sim/run.sh <mode> …` turns `Tools/sim/sim3_body.cs` and the content JSON into a C# program, then runs the real `BattleEngine` headless. Set `AW_FORM=arrow` to simulate the Arrow Line formation (default Shield Wall); teams are placed in rows like Auto does.

- `trials`: event trials 1-3 for the starter team and a 5★ team.
- `towers`: every floor of Starlit Ascent and Prism Spire for each profile. `towers fit` rescales floor levels, and `towers late` raises only floors 20-25.
- `fit2`: recalibrates both towers against the average of several team compositions. This is what produced the current levels.
- `dungeon <days> <10 levels,csv> <profiles,csv> "<team;team>"`: full Wyrmroot Depths runs, with HP carrying over between floors and blessings. Example: `Tools/sim/run.sh dungeon 60 22,28,34,40,47,55,63,69,72,83 MAX,NEAR "durgan,vesper,caelum,elden,tezca;durgan,vesper,caelum,bartholomew,tezca"`
- `classes <level> <profile>`: puts each hero into a fixed team of four and reports win rate and damage share. Use it to compare classes.
- `heal`: compares teams with and without a Healer across all content.

`python3 Tools/sim/economy.py [key=value …]` simulates 7 to 90 days of gems, tickets, Fang Crystals and gold for a casual, a regular and a grinding free player: summons, 5-stars, distinct 5-stars, weapon summons and how far the team gets trained. Pass settings to try tuning, for example `dailyGems=300 baseRate5=0.02`.

`Tools/sim/campaign.sh` is short for `score.sh campaign`.

**Investment profiles** are defined in `sim3_body.cs`:

| Profile | Level | Ascension | Weapon | Relic | Move levels |
| --- | --- | --- | --- | --- | --- |
| LOW | 28 | +1 | generic 4★ | none | 4 |
| MID | 35 | +4 | generic 4★ | 3★ | 6 |
| NEAR | 40 | +9 | signature +2 | 4★ | 8 |
| MAX | 40 | +15 (capped by rarity) | signature +5 | 5★ | 10 |

## Voices
`Tools/voice/preview.sh` renders every hero's babble voice (talk, happy, skill shout, ultimate cry) to `Tools/voice/out/<id>.wav`. It uses the game's own `Voice.Profile` and `VoiceSynth`, so what you hear is what plays in game.

## Art and music generators
These scripts produced the placeholder and UI art. Most portraits and monsters have since been replaced with real art.
- `art/render.py W H t|f files…` renders SVGs to PNG with headless Chrome (Playwright). `t` gives a transparent background.
- `art/icons.py`, `icons2.py`, `ev.py`: item icons. `pers.py`: archetype icons (Cool is now an hourglass, and the SVG lives in the repo history). `monsters.py`: the original monster placeholders. `home.py`: the lodge background.
- `art/v5/wdata.py` builds `weapons.json` (the 40 weapons with class mods and "best for" notes). `weapons.py` draws the weapon icons. `misc.py` draws the menu icons, Totems, Fang Crystal, Moonglint, relic icons and the dungeon background.
- `music/chapters.py` writes the Chapter II–V battle themes, the boss theme and the impact, ready and tip sounds straight into `Assets/Aetherweave/Audio` (run from the repo root).
- `music/synth.py` holds numpy synth loops (22050 Hz mono WAV) for the home, battle, story, event, tower and dungeon themes.

These write into the current folder. Copy the results into `Assets/Aetherweave/Art/...` or `Audio/Music`.

## Chibi battle sprites

`python3 Tools/art/chibi_import.py <folder> <set_id> --name "Chibi Hildergrant" --fx sparkle|embers [--ranged] --ultfx cardring|sunburst|none`

Imports a hero's chibi pose package (Muse's `<hero>_chibi_<pose>.webp`, the 16 pose ids of the
template) into `Resources/BattleSprites/<set_id>/`: keys out the white background (including the
enclosed gaps under capes and arms and any painted floor shadow), writes `<pose>.png` (no flash/grey
copies; the renderer does those) and `set.json` with each pose's anchor, box, neck and hand points.
Necks and hand points are guessed, then corrected by `Tools/art/chibi_overrides/<set_id>.json`;
white gaps the keyer missed (for other finished cut-out art, list points in `Tools/art/cutout_holes.json` and run `Tools/art/cut_white.py` on it once; `Tools/art/defringe.py` trims the thin white halo along a cut-out's edge, also run once) (between an arm and the head, between arrows) are cleared by listing a point inside each under the pose's `"holes"` in the overrides file. Check `/tmp/<set_id>_review.png` (cyan = neck/head pivot at the chin, magenta = hand points, green =
feet anchor), fix the overrides, and rerun. Missing poses are listed; the test screen falls back.
