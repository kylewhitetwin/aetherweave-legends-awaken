# Character continuity review: handoff (26 Dec 2026)

Everything a fresh session needs to carry on the hero-by-hero lodge continuity review for Kyle (the owner).
Read this, then `HANDOFF.md` only where you need detail on one system.

## The owner and how he works

- Kyle owns "Sunweaver: Threads of Dawn" (Unity 6, Android). Time zone America/Denver.
- He approves every new line of text before it goes in. Drafts go into the review doc first, then "check it", then "yes" to build.
- Findings are always given with a proposed fix. Nothing changes without his yes.
- "Ask me" or "question cards" means AskUserQuestion cards.
- **Standing permission:** push and copy to his PC without asking, once the text is approved.
- He wants a countdown of heroes left at each move to the next hero, and short answers.

## The Hearth (replaces the lodge; owner, 26 Dec)

- The 3D lodge city and the 2D city prototype are switched off for 1.0 (`Hearth.Lodge3DEnabled`, `Hearth.City2DEnabled` in `Core/Hearth.cs`); every way into them opens the Hearth. "Lodge" is "Hearth" in player text.
- **The plan:** https://claude.ai/artifact/WjD5XLLn4TkxqSNYmGW59m (Claude Docs project `f0bdb3ea-c2e2-4e5c-9d92-828c609753c4`, body node `2368e102-eab4`). It holds the vision, every decision (screen, favours, pair scenes, bond unlocks and stage names, places, banter, camp growth, scene rewrites), the 72 backgrounds for Muse, and the eight-step build checklist.
- **Step 1 is built** (33d8409, 018b207): Spend time in each hero's room plays every outing on a placeholder backdrop (`Screens/HearthScene.cs`).
- **Step 2 is built** (`Core/HearthPlaces.cs`; details in `HANDOFF.md`): places first, no hour locks, the Act 1 and Act 2 sets, flashbacks. Not yet seen in Unity.
- **Step 3 is built** (`Screens/HearthScreen.cs`, `Core/HearthDay.cs`; details in `HANDOFF.md`): three heroes by the fire, pin, news, the roster drawer, Places, the daily banter from tap lines and a townsperson. Not yet seen in Unity.
- **Step 4 is built** (`Core/Keepsakes.cs`, `UI/KeepsakesUI.cs`, `Game.BondStage`; details in `HANDOFF.md`): the bond stages' names and the Keepsakes page. Not yet seen in Unity.
- **Step 5 is built** (`Core/Favours.cs`, `UI/FavoursUI.cs`; details in `HANDOFF.md`): the favour board with the first twelve. Not yet seen in Unity. Still to write: one for Xook and Tochin, more for variety, and the camp's set (step 7). **Next: step 6** (pair scenes and banter). For Muse: 43 keepsake pictures (brief: https://claude.ai/artifact/97ygSW6PPsfusoVf5rzZgY).
- **Step 6 is built** (`Screens/HearthPairScenes.cs`, `Core/Favours.cs`; details in `HANDOFF.md`): five pairs with three scenes and five banter lines each, and fifteen favours. Kyle left the last two pairs and three favours to Claude (26 Dec: "I dont need review just feel free to go ahead"); their text is only in the code. Not yet seen in Unity. 
- **Step 7 is built** (`Core/Camp.cs`; details in `HANDOFF.md`): the camp's favours, exiles and banter. The growing camp (stages, page, basket) was built and then retired by Kyle the same day. The camp's text is story and this repo is public, so it is only on the PC (`Private/Code/CampBook.cs`). Quarter scenes wait for the Act 2 story. Seen in the Unity editor on 26 Dec, not yet on a phone. 
- **Step 8 is built** (`Core/CampScenes.cs`; details in `HANDOFF.md`): every scene is sorted into the camp or a flashback. **All eight steps are built; next is cleanup and fixes after Kyle has looked in Unity.** On his PC, `Scripts/Runtime/UI/CampUI.cs` is an empty leftover to delete then.
- **Backgrounds are in** (75; Muse's fixes included; the cuts and their stand-ins are in `HANDOFF.md`, "The Hearth's paintings"). A scene set at an hour its place isn't painted at is tinted.

## Where things are

- **Review doc:** https://claude.ai/artifact/4TtSECoAUmsxdPwuKAtQGs (Claude Docs project `1c0c73b1-0655-4e37-aa69-c0952700889c`, node `e205a0b6-cb25`). Each hero has a heading with a summary, canon, findings, drafts and "Built ... Review is done".
  - Insert at the end with `mcp__Claude_Docs__update`: ref `{object:"node", id:"e205a0b6-cb25"}`, engine `prose`, container `{kind:"project", id:"1c0c73b1-..."}`, and payload `{"ops":[{"op":"insert","target":{"kind":"root"},"side":"end","source":{"as":"markdown","from":{"kind":"inline","content":"..."}}}]}`.
- **1.0 release plan doc:** https://claude.ai/artifact/UC65EMmebNW41tWrrdhp9V. Edit it only when he says to.
- **Repo:** `kylewhitetwin/aetherweave-legends-awaken`, work on branch `ui-phone`.
  - Push: `git fetch -q && git rebase -q origin/main && git push -q origin ui-phone && git push -q origin ui-phone:main`. Never force-push.
  - Another session also pushes. If ContentVersion clashes on a rebase, take the next number.
- **Checks (all must pass):** `Tools/compile_check.sh </dev/null`, `AW_DEFINES=-d:AW_URP Tools/compile_check.sh </dev/null`, and `Tools/sim/test.sh </dev/null` (must print ALL PASS).
- **PC copy:** `C:\Users\Kylew\Desktop\Aetherweave`.
  1. `device_stage_files` the changed files.
  2. Compare each staged copy (with `\r` stripped, sha1) against `git show HEAD~1:<path>`. If one differs, someone else changed it: stop and look.
  3. Copy the files to `/mnt/user-data/outputs/pc/<path>`.
  4. `device_commit_files` with `expectedMtimeMs` from staging.

## Tools

- `python3 -I Tools/story/hero_review.py <id>`: one hero's whole text (card, profile, bond stories, lodge scenes, lines, campaign summary). Pipe it through `grep -v 'draft for approval'`.
- **`python3 -I Tools/story/lodge_lint.py [ids] [--summary]`:** a word-check of every hero in about 2 seconds. It covers summoned-only names, Old World words, old lore, writing, "lodge", "knight", tap lines repeated in scenes, and minors with bath or room scenes. It's a word list, so check each hit in context ("orange" as a colour is fine). **Run it first on every hero; it does the mechanical half of a review.**

## Content mechanics (what needs a version step)

- `Assets/Aetherweave/Content/default_content.json`: write it with `json.dumps(d, ensure_ascii=False, indent=1) + '\n'`.
- `ContentGenerator.cs` `ContentVersion` is **175**. Add a note entry `{ N, "..." },` before the previous one, and an `if (db.contentVersion < N)` block before the latest block.
- **An update keeps these, so sync them in a block when they change:** displayName, quote, tapLines, the card's weapon string, costume names, skill and ultimate names, and `episodes[i] = null` (which rebuilds the bond stories). See the v160/v163/v164 blocks.
- **Rebuilt or synced on every update:** greetings, stage/tut/bonus/arrival/ev stories, weapons, the dungeon, and campaign stories. New bond stories for an existing hero are added automatically.
- **Campaign text** is in the JSON and in `Tools/story/campaign_chN.py`. Edit both.
- **Bond story JSON:** `{"id":"<hero>_epN","owner","episode":0..2,"title","background":"dawn|dusk|night|sky|camp|ruins","lines":[...]}`. Line kinds are Narrate, Say and Choice; a Choice has two `{text, reply}`, and the hero speaks the reply. An NPC line is `{"kind":"Say","speaker":"","name":"The fruit-seller",...}`.
- **Lodge scenes** (`LodgeInviteScenes.cs`): `d["hero"] = { { "tavern", Sc("hero", lines...) }, ... }`.
  - Line prefixes: `~` is narration; `H/E/S/U/A/C/D/N:` is a hero line with an emotion (happy, embarrassed, serious, surprised, angry, confused, sad, neutral).
  - `?q|a|b` is a choice, and `1>`/`2>` are its branch lines.
  - `@heroid|E:` is a guest hero, and `@The herald|N:` is an NPC (any name with a capital or a space).
  - The standard scenes are tavern, canoe, ball, stars, bath (bond 3) and room (bond 5).
- **Locks:** `StoryNeed()` in `LodgeInviteScenes.cs` (`case "hero/scene": return "stage";`). `DurganFreed = "11-30"`.
- **Final scenes:** two outings, `<hero>_final1/2`, in `LodgeCityInvites.cs` (bond 5, before the Durgan comment), plus `OutingHidden` cases using `SceneSeen/SceneChoice(hero,"room")`. They branch on the choice in the scene before (usually the room).
- **Home lines:** a `LodgeLines.X` array, an `InX()` box in `LodgeCityPersonal.cs`, and a `BuildPool` line in `LodgeCityScreen.cs` gated by `HeroCityHours.IsOut`. Hours go in `HeroCityHours.cs`, and the spot in `LodgeCityActivities.PersonalSpot`.

## Rules the owner has settled

- All heroes are male. No apes. No humans except the Weaver, who stays unspecified ("somebody", never "a man"). No romance (soften "ours" or "yours and mine" to crew or friendship).
- **Minors** get no bath or your-room scenes: Tezca 15, Tlachi 16, Mazātl 14, Tochin 12, Tzayul 17.
- **Lodge text may name only campaign heroes.** These are summoned-only: Nsaku (griff), Ming (toma), Ishan, Suamo (brannoc), Noct, Lucien, Huo (corin), Kesh, Thane, Lumen, Acoatl (ozric), Kemmet, Lin and Xook (finn). Use "the tavern keeper" for Nsaku (he is that keeper; the others just don't name him).
  - Aurelian, Caelum, Vesper, Ari and Mapach (jasper) speak in the campaign.
  - Durgan's lines are locked to 11-30.
- **No Old World things in native contexts:**
  - Animals: goats, sheep, pigs, chickens, cows, horses, oxen, cats, pigeons (use doves).
  - Food and drink: wool, oranges, bread, wheat, cinnamon, tea, coffee, lemons, limes, mangoes, bananas, rice, sugar, wine, beer (use octli).
  - **Loosened by the owner (26 Dec, v173)** so that the text stays easy for an English reader: door, minute and letter are fine. **Lamps (owner, 27 Dec, v189): natives use torches; lamps are for Old World people and places only** (the Spanish camp, Hildergrant, Ming's lanterns). Breno's sun-disc can be called a coin.
  - Buildings and fittings: locks, hinges, latches and keys (use bars, pins and curtains), chimneys, bellows (use blowpipes), clocks, candles, lanterns (use torches or lamps), big bells (small copper bells and conches are fine).
  - Objects and transport: coins (money is cacao beans), steel, iron and brass (copper is native), carts and wheels, barrels and crates (use baskets and bales), forks, buckets, compasses, ships, sails, masts and decks (use canoes), cannonballs, miles, spectacles.
  - Names: English or Spanish names for natives.
- **Exceptions:**
  - Old World heroes keep their own things: Hildergrant, Bartholomew, Durgan, Mateo (kael), Aldent's people, and Lucien, Noct and Ishan, who each left Aldent's company (bond stories never mention it; scenes that do wait for 2-11, or 8-6 where Aldent is named).
  - Andean Kusi: llamas, wool, potatoes and knot cords are fine.
- **Only priests and scribes read glyphs.**
  - Tzayul is a copyist, which is fine.
  - Kanek's tally book is his own private marks.
  - Kusi reads knot cords, not glyphs.
  - No quills or ledgers (a letter is fine since v173); use spoken word carried by Mapach, painted glyph books for scribes, or bark paper for painting.
- Huemac is the "Great Chief". The word "lodge" is never used in-world. Only Bartholomew and Lucien say "knight".
- **Old lore is gone** (the campaign was rewritten 25 Dec): no bound heroes freed as bosses, no Moth Weaver, no stolen threads, no "the Sunwheel pulled me through" for heroes. Summoned-only heroes need a real origin.
- Every hero's lodge scenes open once he's in Tonatitlan in the campaign. The room and final scene come after the events they mention.
- Final scenes branch only where the scene before has a choice.

## Done (review finished)

Tezca, Bram, Reyn, Tochin, Mazātl, Tlachi, Ollin, Renzo, Lanu, Elden, Cuica, Breno, Garrick, Mapach (jasper), Tavi, Pizo, Hildergrant, Tzayul, Bartholomew, Xico, Durgan, Mateo (kael), Nilo Tlacuilo, Kanek Ha' (marrek), Kusi, Xook Chak (finn), Acoatl Tolin (ozric), Lucien, Noct, Ishan, Suamo (brannoc), Nsaku (griff), Thane, Lumen, Ming (toma), Huo An (corin), Kesh, Vesper, Ari, Aurelian, Caelum, Kemmet, Lin, and the tutorial pass.

## Left: 0 heroes

The hero-by-hero lodge review is finished (26 Dec, v171). What remains is the open items below.

## Faster process (owner-approved, 26 Dec)

Work in **batches of four heroes**:

1. **Pre-read:** run `lodge_lint.py` for the four. Start up to four read-only Explore helpers in the background, one per hero. Each runs `hero_review.py`, checks the campaign, lists every rule break with a proposed fix, and gives 2–3 origin options. Copy the prompt style from this file's rules.
2. **Doc:** one doc insert per hero, with a summary and findings.
3. **Cards:** one round for the whole batch, at most four questions a card, several cards if needed (origin and name, keepsakes, the final scene's idea, locks).
4. **Build:** one build pass for the batch's fixes, then the checks, one push and one copy to the PC.
5. **Drafts:** draft the new text for all four (final scenes, missing bond stories or scenes) in the doc, then "check it", then build in one pass.
6. **Countdown:** mark each hero "Built ... Review is done" in the doc and give the countdown.

## Open items (not yet decided or done)

- **Checked in Unity (26 Dec, evening, by Claude):** content v173 applied with no errors. Huo (clinic) and Caelum (Festival Steps) stand right. Fixed after it (v174, not yet seen in Unity): Lin's plaza spot was inside the temple's lowest tier, so he and his scenes moved to (-21.5, 0, -49); every outing now opens with the hero in the picture (`OutingYaw`; about 35 opened on an empty view); Nsaku's card still said "Griff"; long speaker names fit the nameplate; the coronation scene isn't listed until it opens (its name is a spoiler); Aurelian's coat is sea-blue in the text, like his art. Still to look at: the other final scenes' spots below, and Lin's art and summon video, which were missing on the owner's PC and were copied there the same evening.
- **Act 2 must open with the Weaver's return (owner, 26 Dec).** The Weaver is taken at 11-27, and half the wheel vanishes at 11-28. Act 2's prologue is where the Weaver reunites with Tezca, and the player gets the city back after watching it. It must also explain who called the freed heroes back (Vesper, Aurelian, Caelum, Bartholomew, Durgan). When that stage exists, set `DurganFreed` and `BartholomewFreed` (`LodgeInviteScenes.cs`) to it, and close the city between 11-30 and the prologue. Lin's scenes have no lock, so they need the prologue as well.
- **The city is a hub (owner, 26 Dec):** bond stories and city scenes happen in Tonatitlan, a little apart from the Act 2 campaign (more so than in Act 1). They don't have to match Act 2 stage by stage.
- **Locks are a little looser (owner, 26 Dec):** Vesper, Aurelian and Caelum's everyday scenes open as soon as you own them. Only scenes that speak of the siege, the chain, Tezca's leaving or a hero who is still locked wait for Act 2.
- **New names to check:** Acoatl Tolin, Huo An and Ye Ming (the owner wants to look into them; ask a Chinese speaker about the last two).
- **Batch 5, v171:** Kemmet is the real keeper of the Hall. The heart he tipped the scale for is Kesh's mother (never named; keep Kesh's and Kemmet's texts in step). Lin held a gate for his lord and never asked what was behind it; he came through the light the wheel lost when it cracked, on the night of the fire. Check in Unity where you and Lin stand on the temple plaza (sword forms and "Ask First"), and Kemmet's final scene on the palace roof at dawn. The crowd, the seedling and the burned streets aren't modelled.
- **Batch 4, v170:** Vesper is from Malacca and Caelum from Vienna. Vesper, Aurelian and Caelum fade when freed, so their rooms, final scenes and the scenes that speak of it wait for 11-30. Ari was lured north by a merchant prince (no magic); his scenes open at 5-2, and his room and race at 9-16. Check in Unity the final scenes' spots (Vesper at the ball court, Ari on the Racing Reach, Aurelian at his Water Steps, Caelum at the foot of the Festival Steps; the crowds, leaning roof and big pot aren't modelled), Vesper's mending tools and cords (nook and alley house), and Caelum's obsidian mirror.
- **Aurelian's coronation scene** is kept as `aurelian_crown`, locked until the end of Act 2. Fix its small Old World things (desk, door, balcony, tea) and check it against the story when Act 2 is written. His old stargazing scene (Tezca by the camp fire) is in git before v170.
- **Batch 3, v169:** Corin is now Huo An (known as Huo) and Toma is now Ming (full name Ye Ming); ids stay corin and toma. Check in Unity where you and Huo stand in his clinic for "The Other Tally", Kesh's market spot for "Prices and All" (the marked wall and the stall aren't modelled), and Kesh's senet board and beer jar.
- **Batch 2, v168:** check in Unity the final scenes' spots (Nsaku in the Tavern, Thane in his grove, Lumen in the Palace Courtyard, Ming on the Causeway; the storm, hearth and lanterns aren't modelled), Nsaku's three clay jars, and Cuica in the plaza music scene in place of Noct.
- **Lanterns:** paper lanterns are Ming's alone in Tonatitlan; native heroes carry torches.
- **Who came how:** Lucien, Noct, Ishan and Mateo left Aldent's company; Thane crossed on ships built from his grove. The wheel called Lumen, Ming, Huo and Kesh, and they answered. Huo left the palace at 20 and worked outside its gates for six years first; Kesh is from ancient Memphis.
- **Suamo, v167:** check in Unity his guest house (new hearth, gold bench and lake bowl in the old bakery), where he and you stand at the hearth, and the final scene at the Reed Shallows (Pizo's spot; the gold on the water isn't animated).
- **Batch 1, v166:** check in Unity Noct's hanging stone (beside the window, it replaces the bell) and its new sound, and the final scenes' spots (Lucien at the West Gate and Noct on the Temple Steps reuse Kusi's and Mateo's; Ishan's star chart isn't modelled).
- **Acoatl (ozric), v165:** check in Unity where he and you stand in "The Other Half" (it uses the mossling scene's spot at the Lakeshore Reeds; Huitzil's canoe isn't modelled and she has no portrait).
- **Nsaku and Ishan in finished heroes: done (v164).** Tezca, Bram, Reyn, Tochin and Mazātl now say "the tavern keeper" (Bram's "Hanging the belts" too), Reyn's dog is the potter's, and Tezca's stargazing names Elden. Tezca's bond story 3 gives the feather because his mother made it.
- **Final word sweep: done (v173).** 65 fixes. The 3D props keep their old shapes: the gatehouse key ring (now gate pins), the potter's wheel (now a turning block), Mapach's quills (now brushes).
- **Labs event plans** (`Editor/Labs/EventPlan.cs`): "The Tidewell Treasure" and "The Pearl Tide" are Old World pirate events naming Kanek and Xook. Review them before they ship.
- **Art:** Tlachi's weapon icon still shows a halberd (for Muse). Nilo's two market-gate panels are placeholders (Muse). Adult Tlachi's private "Vale Halberd".
