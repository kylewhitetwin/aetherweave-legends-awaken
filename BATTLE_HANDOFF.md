# Battle and balance handoff (27 Dec 2026)

Start here for the balance project and the HD-2D battle stage. `HANDOFF.md` has the project rules and history: read its style sheet and project sections, then search it rather than reading it all (430 KB).

**The plan:** https://claude.ai/artifact/EdXXDgotwjzX9fdHB4joXK (Claude doc, "The balance plan"). Keep it up to date after each step.
**State:** content version 185, on `main` and `ui-phone`, and on Kyle's PC.

## Done
| Step | What |
| --- | --- |
| 1 | Measuring tools: `Tools/sim/score.sh` |
| 2 | Hero cap 60 in Act 1 and 100 in Act 2, campaign levels 1 to 55, new EXP, enemies grow as heroes do, smaller healing and shields |
| 4 | Eight new enemies with their own rules, line-ups per region, 19 Muse pictures and Aldent |
| 3 | Heroes evened out: scores 94 to 110 |
| 5 | Trial fighters (content 180): `StageRules.cs`; required heroes in six story fights, one optional loan in the other 138 (`Tools/story/loans.py` holds the list); 4-19, 6-17 and 10-11 refitted, Kyle approved the numbers |
| Extra | Every fight is on the HD-2D stage (`BattleStageScreen` with a `BattleRequest`) |

**Seen working in Unity, 27 Dec (stage 2-4):** the leap in, the new pictures as full figures, attack, knock-outs, wave 2, speed, Auto, Retreat, the defeat results, and going back to Story.
**Not seen yet:** a win with rewards, the 1-1 lesson, a boss, towers, the Depths, events and trials on the stage, the eight new rules in action, the flat 2D battle after its fix, and anything on a phone.

## Left to do
1. **Overlapping enemies: fixed and seen in Unity 27 Dec** (2-4, and three small / three large in the lab). `StageSpacing` slides enemies toward the heroes when figures or bars would cover each other, or a bar would lie across another enemy; `SeparateBars` does the same for bars mid-move. It starts from the Battle Stage Layout asset, which Kyle tunes by hand on his PC: **compare the PC's `BattleStageLayout.asset` before using or writing it.**
2. **A stage per region: groundwork, Jungle and Fields built and seen in Unity 27 Dec** (jungle day and night, fields by day, courtyard night and siege; smoke, mist, dusk and dawn not looked at). `BattleStagePlaces.cs` holds the table (place, hour, air, then the fights); `StagePlace` is the base class (`Dispose` frees what a stage made); the courtyard has night, dusk, smoke and siege light; places not built yet show the courtyard in the fight's own light. Events, towers and the Depths all carry chapter 9, so the table asks what the fight is for first. **Water's edge built; the causeway by day seen in Unity 27 Dec:** two places, Causeway (12 fights) and Shore (26); look at 11-8, 11-6 (siege at night), 6-5, 2-2 (mist). The causeway's far houses are plain blocks: swap them for the city stage's when those exist. **Inside places built; the stone hall and the Sunwheel chamber seen in Unity 27 Dec:** stone hall, storeroom, tomb, throne hall, roots (also the Depths) and the Sunwheel chamber (11-28); the boss bar covers the top of the wheel and there are loose rocks in the chamber's front corners (being fixed); look at 4-14, a Depths floor, and how dark they are. 6-8 and 6-9 are flooded in the story but use the dry storeroom. Next: mountains (with the Prism Spire's element light), city, ruins. Unlit ground decals need queue 2001 or more, or the ground draws over them. Keep clear, from the camera: sideways -9 to 10, depth -3.5 to 5.5; in front nothing over 0.3 m at depth -4 or 0.8 m at -5.
   **Battle Stage Lab** (Aetherweave > Labs, in Play mode; seen working in Unity 27 Dec: looks, line-ups, guides, props, the warning, the close prompt; not tried: moving a light slider, Save, Pictures): shows any place, hour and air or a fight's own, tunes the light, adds props, counts the cost, takes pictures. Only its Save writes `Resources/BattleStageLooks.asset`, which real fights read over the code's values: **like the layout asset, Kyle's copy on the PC is the true one; compare before writing it.** Editor hooks are in `BattleStageLabHooks.cs`.
3. **Trial fighters: built; the stage card, the "On loan" tag, choosing who sits out, a borrowed hero in the fight and the 6-17 duel card seen in Unity 27 Dec.** Not seen: the "Story" tag, the results caption, and Next opening the card before a required fight (all need a win or a later stage). Weak spot: 4-19 without a healer wins about 15% (28% before). Wins at the everyday build: 6-17 75%, 10-11 74%, 4-19 74%, 11-23 70%, 11-26 77%, 11-28 77%. Borrowing keeps normal fights at 99% and moves bosses 3 points or less on average.
4. **Campaign fit (step 6).** 141 of 146 on goal. 4-3 and 10-2 are a little hard; 1-1, 1-2 and 1-4 are gentle on purpose. Refit after trial fighters.
5. **Everything else (step 7).** Towers, the Depths, events (9 of 16 on goal) and trials, then beans, EXP and gems.
6. **Play it (step 8).** Kyle also has to choose Safe or Risky normal fights (Beta menu switch, test mode).
7. **Pictures still borrowed:** the recoloured beasts, the Ironshod Hound and the Jadeheart Golem.

## Kyle's decisions
- Wins: 75% for bosses. Normal fights: trying both 99% (Safe) and 90% (Risky).
- Heroes: raise the weak, trim only the very top. Show old and new numbers before a balance change goes in.
- Balam: talk about him for 1.0; don't store his art.
- He likes short replies in plain words, numbered choices with a recommendation, and being told plainly what was and wasn't seen in Unity. Pushing and copying to his PC is always fine.

- **Stages (27 Dec):** picked per fight, not per chapter. Order: groundwork (night and war light for the courtyard), jungle and fields, water's edge, halls and tunnels (added; also the Depths), mountains, city, ruins. Unbuilt places keep the courtyard. Light follows the story; boat fights use a shore or causeway; Muse only for the ruins' stone heads; his camera stays (it never shows sky).
- **Trial fighters (27 Dec):** required in 4-19 (young Tezca), 6-17 (Bram, alone), 10-11 (Bram), 11-23 (Bram, alone), 11-26 (Mateo), 11-28 (young Tezca, alone). Optional in every other campaign fight from 1-4, one a fight. The loan is built like the chapter's everyday hero; the stronger of it and your own fights; your own copy earns the EXP and bond. None in towers, the Depths, events or banner trials.
- **Tezca's full-body feelings (content 182, 27 Dec; not seen in Unity).** `Art/FullBody/<id>_<emotion>.png`: 14 for the prince, 8 for the red-cape Tezca, made by `Tools/art/fullbody_emotions.py` (white cleared, one shared window per hero so he keeps his size). `Emotion` has six new names (Teary, Yelling, Determined, Grieving, Awe, Frightened; append only); `Emotions.Near` gives other heroes their closest old look. 66 prince lines use them (Kyle's list: https://claude.ai/artifact/SmEeaHxUjLW95PquaHxYoL).
- **Mountains and tower summits (27 Dec; previews only, not seen in Unity):** `BattleStageMountains.cs`, 17 fights (road, rope bridge, high pass), Starlit Ascent by night, Prism Spire by day in the floor's element tint. The Sunwheel moved clear of the boss bar. Day sky and cloud toned down and bluer.
- **Ruins (27 Dec; previews only, not seen in Unity):** `BattleStageRuins.cs`, 7-4 to 7-7, with Kyle's three jaguar heads (`tex_ruins_head_a/b/c` in `Textures/Lodge3D`; his choice, 7-5's text follows them). 7-4 dusk mist, 7-5 and 7-6 day, 7-7 dusk with glowing carvings.
- **City (27 Dec; previews only, not seen in Unity): the last place, so all 147 campaign fights have one** (a test lists any that don't). `BattleStageCity.cs` (market by hour, canal gardens, Tetzcatlan 3-9, Chalchapan 6-16, plundered 10-6, the breach 11-20 to 11-22, festival b01 to b04) and `BattleStageHouses.cs` (also behind the causeway). 6-8 and 6-9 stand in flooded storerooms. The causeway is over budget at about 40 draw calls (42 at 11-6): check on a phone.
- **Story pictures (content 184, 27 Dec; not seen in Unity; 02, 04 to 08 are in, 01 and 03 back with Muse, 09 to 20 to come).** Muse brief for 20 Act 1 scenes, the first eight for a check: https://claude.ai/artifact/Qoqkcj8GFpfzfDFTLmLiY3. A `Picture` story line (label = file name; empty puts it away) shows `Resources/Story/Pictures/<name>.png` full screen: it fades in with the words away for up to 2.4 s (a tap skips), then drifts closer behind the text box (still with Reduce motion). `Tools/story/pictures.py` places all 20 and must be run again after a `campaign_ch*.py` script. `at: up` slides a picture up while the text box is open (faces low in it: 07, 08), `nudge` a little (02, 05). 04 and 08 were brightened (1.22, 1.4). A picture not there yet is skipped, so dropping in a PNG is all it takes.
- **Balam's duel, 11-27 (content 181): built and played through in Unity 27 Dec** (card, fight, the mark, the ending, the closing scene, results, Next to 11-28's card). `StageData.winAt` 0.5 ends it with Aldent standing ("gives ground"), then `stage_11-27_after` and a quiet results page. 0.134 HP, 0.6 attack: 92% wins in 9 rounds. Balam: Solar Guardian, Riposte 200%, Bulwark with a 220% strike and a 30% shield. His chibi set is on Kyle's PC only (`Assets/Aetherweave/Private/Resources/BattleSprites/balam_chibi`); without it he uses his story picture. Never commit his battle art.
- **Balam will be playable later (Kyle, 27 Dec).** For now he is lend-only: the `lent` list in the content file and `GameDatabase.lent`, which no hero list reads. To make him playable, move him to `characters` with the same id, drop `lendOnly`, and give him what a hero has: art and forms, bond stories, voice, Milestones, a signature weapon, a banner. How that fits his death at 11-27 is Kyle's to decide. Until then don't write anything that rules it out.
- **Chibis that face left (heroes must face right):** Tochin's idle, windup, strike and guard were mirrored in the game's files 27 Dec (pictures, set.json and overrides). Lanu's idle, strike and guard too. A re-import from Muse's originals needs those pictures mirrored first.
- **Later, with the refit:** the third star asks for 5 rounds a wave, which duels (about 9) and one-wave bosses (about 14) can't meet.

## How to work
- **Checks, all must pass:** `Tools/compile_check.sh </dev/null`, `AW_DEFINES=-d:AW_URP Tools/compile_check.sh </dev/null`, `Tools/sim/test.sh </dev/null` (prints ALL PASS).
- **Balance:** `Tools/sim/score.sh campaign` (30 s), `heroes`, `towers`, `events`; `fit` (about 9 minutes: run it in the background) then `python3 Tools/sim/score_apply.py`; `fitevents` for events and the trial. A stage has `power` (enemy HP: length) and `attack` (enemy ATK: danger). `IDS=6-17,4-19` scores or fits only those campaign fights; `LOAN=1` (2, 3) has every team borrow that fight's first (second, third) trial fighter. `MODS="id:hp:atk"` with `ONLY=1` tries hero changes.
- **Content:** bump `ContentVersion`, add an `UpdateNotes` line, and a `contentVersion < N` block for config or hero changes (heroes and config aren't rebuilt by an update; enemies and stages are).
- **Push:** fetch, check `origin/main` is an ancestor of HEAD, push `ui-phone` and `ui-phone:main`. Never force. The repo is public: no Act 2 story text in tracked files.
- **PC copy:** stage the PC's file, compare it with the last commit it should match, then write. **Never overwrite `Data/BattleConfig.asset`:** Unity keeps a fuller one and the content update patches it.
- **Unity check** (needs Kyle's approval card each time; release the screen after; 1456x819): Play (701,54), wait 32 s, tap (805,581), wait 8 s, Story (199,296), drag (1250,630) to (1250,160), 2-4 at (905,446), Battle (688,568). Don't win a story fight on his save without asking. Story and results buttons can miss a quick synthetic click: move there, press, wait, release.

## Helpers
Kyle has said yes to helpers. Give each one its own files, and let one chat make every balance number, commit and push.
- **Stage builder:** region stages (`BattleStageCourtyard.cs` and new files beside it).
- **Trial fighters:** `StageRules.cs`, the team screen, the lending rules.
- **Balance runner:** `Tools/sim` and the content file; only after trial fighters land.
- **Checker:** reads the result fresh and tries to break it with odd teams.
- **Story people with no art in the game (27 Dec):** Yaretzi, Queen Jaci, K'inich, Rumi, Wayra, Yupanqui, Ix Kanul, Gonzalo, Coyolli, Tochi, Moema. Muse says Yaretzi and Jaci were painted in a "campaign cast package" (26 Dec) that never reached the repo or the PC: Kyle to send it. Next hero for Muse: Cueya Gloomleaf (approved 24 Dec, brief sent 27 Dec).
