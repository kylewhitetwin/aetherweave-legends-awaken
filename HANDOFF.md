# Aetherweave: handoff notes

Read this first in a new session. `README.md` describes what's in the game; this file covers how to work on it safely, the owner's rules, where things live, and what's still open. Finished work isn't listed here (it's in git history and README).

## The project
Aetherweave: Legends Awaken is a turn-based furry fantasy gacha RPG (anthropomorphic heroes, styled after XXL Woofia and Nu Carnival), built in **Unity 6 (6000.7.0f1)** for **Android APK, landscape**. Owner's copy: `C:\Users\Kylew\Desktop\Aetherweave` (reached through the device bridge; Desktop folder granted). Repo: `kylewhitetwin/aetherweave-legends-awaken`. **`main` is version 0.4**: the painted Sun Temple art and kit fonts (branch `ui-textures`, merged with the owner's OK) on top of 0.3, the Sun Temple UI redesign (0.2 was never tagged separately; tag `0.1` is the old PC prototype; tags can't be pushed from Claude's sessions, so the owner makes release tags on GitHub). `bundleVersion` 0.4, version code 400. Start new work on a branch from `main`, and **don't merge without the owner's OK.** UI is built from code with UGUI (`UI/UIKit.cs`, `UI/Widgets.cs`, `UI/Ornaments.cs`). Stepped tablets carry their border as a child image named `AW_Trim` (`UI.Trim`); `UI.Clear` keeps it, and on masked pictures it is drawn over the art. Content is ScriptableObjects generated from `Assets/Aetherweave/Content/default_content.json` by `Scripts/Editor/Setup/ContentGenerator.cs`. Prototype art.

## Status
- Checks pass: `Tools/compile_check.sh`, `Tools/sim/test.sh` (85/85), the Android compile, and the balance sims.
- **18 Dec Unity Play-mode test (by Claude):** no Console errors; title, home, hero grid, hero page (stats corner, padlock, Ascend/Bond tabs), lodge layout and taps, and the Totem Hall all looked right. Claude's injected clicks on the right quarter of the Game view did nothing (settings gear, Exchange tab, lodge gift tiles/arrows) although the EventSystem showed the pointer over them; the owner's clicks worked, so it's probably the remote input. Confirm the Gold gift tile and lodge arrows by hand. The phone build of the latest work is untested.
- **First thing next session (if the owner is at the PC):** open Unity, accept the **content update to v18**, let it import Mobile Notifications, use Account > Reset progress to play from the start, build with **Aetherweave > Android > Build APK**, and send screenshots plus any red Console errors.

## The owner's rules and preferences
- **Every playable character is male** (and bosses based on them). Non-playable story characters can be any gender. Voices are pitched male.
- **Each archetype is a class**, 3 heroes each: Honorable Guardian (tank), Muscular Striker, Edgy Afflictor (poison/paralysis), Cool Controller (slows), Cute Support, Princely Healer, Suave Duelist (crit/counter), Roguish Specialist (any class's weapons). `CharacterData.Class` comes from personality.
- **Class weapons fit the whole class; signatures fit only their own hero.** Equipping is the Weapon/Relic dropdowns on the hero's Stats tab.
- **No class should be mandatory**; healers are strong but optional. Check balance against several team types.
- **UI is the Sun Temple Relic style (0.3).** The spec is the owner's handoff kit (CSS tokens, component catalogue, mockups 00-16). Build new UI from `UIKit` and `Relic` (Ornaments.cs) and borrow a colour role; never add raw hex colours. Turquoise is for summoning only; ember for the forge; jade for free/HP; red banner for the one main action; gold for selected. **Campaign (mockup 16) is reference only: ask before implementing it.** Don't add story Auto without asking.
- **Economy is parked as-is** (generous on purpose for now). Revisit later from `Tools/sim/economy.py`; a stricter option is `dailyGems=300 baseRate5=0.02 softPityStart=60 hardPity=80 chestGems=300`.
- **Prototype art** has artists' signatures in places; confirm permission before any public release. An image sent with a hero's name replaces `Art/Portraits/<id>.png` at 768×768 (monsters: `Art/Enemies/<id>.png`).
- **Branches:** work on `ui-phone`; after every change commit, merge into `main` and push (owner's standing OK), and copy changed files to the PC.
- **Communication:** the owner works mostly from the phone. Ask before large or ambiguous reworks, offer choices for open-ended asks, give honest opinions and numbers, keep replies short.
- **Saving tokens (owner's request):** keep files out of the chat (don't send files for review unless asked; read only the parts of files you need), batch small changes, and for tiny tweaks the full doc update can wait until the end of a session.

## How to work on it
- **Working copy:** clone the repo, branch from `main`. Edit there.
- **Checks:** `bash Tools/compile_check.sh` and `bash Tools/sim/test.sh` (need `mono`, `python3`). Android-only code (`#if UNITY_ANDROID`) needs `mcs -define:UNITY_ANDROID` with small stand-ins for `AndroidJavaObject` and `Unity.Notifications.Android`. If code uses a Unity API the stubs lack, add the real signature to `Tools/stubs/`. In `test_body.cs`, local names must not clash with outer ones (`a`, `b`, `old`).
- **Delivering to the PC:** stage the PC copies of changed files, confirm they match the last commit (strip `\r`; PC files are CRLF), then write the new files with `expectedMtimeMs` from the stage step. Then `git commit` and `git -c push.negotiate=true push`. Unity makes `.meta` files for new files.
- **Content updates are versioned:** `ContentGenerator.ContentVersion` is **18**. Update mode rebuilds monsters, stages, stage/event/tutorial/bonus stories, shop, events, towers, weapons and the dungeon, and **keeps** heroes, hero stories and banners. So: changes to hero fields or existing config values need an `if (db.contentVersion < N)` block in `Generate()`; bump the version and put the new feature first in the update-dialog text. Rewrite the JSON with `json.dumps(d, indent=1, ensure_ascii=False)` to keep its formatting.
- **Saves** are JSON in PlayerPrefs. New fields need safe initialisers (JsonUtility keeps them for missing keys). Fix-ups for old saves go in `Game.AfterLoad`. Device settings (`aw.set.*`) live outside the save.
- **Enums are stored as numbers:** only append, never delete or reorder (retired placeholders: `ShopItemKind.Gear`, `AwakeningShard`, `ShopSection.Armory`).
- **Balance sims use the code defaults in `BattleConfig.cs`**, so keep code and asset in step. Override with `AW_CFG="field=val,..."`. Tools: `Tools/sim/run.sh <mode>` (classes, towers, trials, campaign, campaigntune, bosspicks, bannertrial, dungeon, heal), `Tools/sim/campaign.sh`, `python3 Tools/sim/economy.py [key=value]`. See `Tools/README.md`.
- **Generators:** icons `Tools/art/draw_icons.py` (cairocffi, into `Art/Icons/ui_*.png`, loaded as `db.menuIcons`), music/sounds `Tools/music/synth.py` and `Tools/music/chapters.py`, voice preview `Tools/voice/preview.sh`.

## Mobile and Android
- **Version and icon:** `AndroidBuild.Version` (0.4) is the floor for `bundleVersion` on every build (Unity kept 0.1 in memory over a file edit). The build fills Android's own icon slots (Legacy, Round, Adaptive) from `Art/AppIcon/app_icon.png` plus the adaptive layers `app_icon_bg.png`, `app_icon_fg.png` and `app_icon_mono.png` (Unity 6.7 offers only adaptive phone icons and requires 3 layers: background, foreground, monochrome for themed icons). Each slot gets the layer count it asks for; the non-square TV banner is skipped. The default icon alone left the Unity icon on the phone.
- **Build:** `Scripts/Editor/Build/AndroidBuild.cs` (Aetherweave > Android > Apply Android Settings / Build APK / Preview Phone Layout). Package `com.aetherweave.legendsawaken`, landscape, IL2CPP + ARM64, min SDK 26, debug-signed (Play would need a keystore and AAB). Output `Builds/Android/Aetherweave-<version>.apk` (git-ignored).
- **Layout:** `UI/ScreenFit.cs` fits a 1920×1080 box inside the safe area. `UI.Phone` is now always true: **PC and phone use the same (phone) layout, and every change must apply to both** (owner's rule, 18 Dec). The Preview Phone Layout menu no longer changes anything. Buttons get a 6-unit invisible touch pad.
- **Touch** (`UI/TouchFX.cs`): tap ripple, press scale, `DragPad` (needs `raycastTarget = true`), `UI.Hold` long-press, `PressedLook` for the current tab.
- **Back button:** closes a modal, else `GameRoot.Back()`; Retreat in battle; quit prompt on Home/Title. `GameScreen.LockModals` protects battle results.

## Where systems live (for future edits)
- **Unlocks and tutorial:** `Core/Tutorial.cs` (`Unlocks.Rules` stage gates, `Signal`, beginner pull) and `UI/TutorialCoach.cs` (`Mark` targets, lessons, spotlight, `Pending()`). Gates: Level up 1-1 · Summon, Build Team 1-2 · Fangforge 1-3 · move levels 1-4 · Shop, login, Interact, Dawnfeather Festival and the Events tab 1-6 · Ascension 2-2 · Starlit Ascent 2-4 · Prism Spire, presets 3-3 · Depths 3-6. `tutorialVersion` 0 = old save, everything unlocked.
- **Campaign:** 30 stages in 5 chapters (levels 1-50); `StageData.enemyPower` scales enemies; first clears give double EXP; bound bosses Lucien 2-6, Griff 3-3, Ishan 3-6, Marrek 4-3, Hildergrant 4-6, Brannoc 5-3, Morrow 5-6. Bonus stories for those bosses: `bonusStories` in the JSON, `Game.BonusOpen/FinishBonus`, `HeroScreens.BonusCard`.
- **Home:** `Screens/HomeScreen.cs` (companion, featured banner, left column Path/Missions/Login/Mail/Backdrop that folds away under its arrow, `CornerZip`, open state in PlayerPrefs `aw.home.corner`), `Core/CompanionTips.cs` (tips and the 3-days-away recap; texts are `recaps` in the JSON), `Core/WeaversPath.cs` + `UI/WeaversPathUI.cs` (7-day missions, 4-Star Selector).
- **Summon cinematics:** `Resources/Cinematics/summon_3star.mp4`, `summon_4star.mp4` and `summon_5star.mp4` (1280×720 H.264, re-encoded to about 5 Mbps with a short audio fade at the end). `UI/SummonCinematic.cs` loads the clip as the summon starts (no tap-to-reveal; the screen dips to black meanwhile); `GachaSequence.Cinematic` in `Screens/SummonScreen.cs` plays it full screen past the notch (`CoverScreen`), ducks the music (`AudioManager.Duck`), whites out with the clip's own end flash and holds the white while the splash or cards are built. A rarity with no clip uses the old circle flash, except 5-star, which borrows the 4-star clip with a gold tint until its own exists. All three clips are in. A clip that fails or takes over 2 s to load falls back to the drawn summoning circle and flash.
- **Battle:** rules in `Battle/BattleEngine.cs` (plain C#); presentation in `Screens/BattleScreen.cs` (effects `Impact`, `CastCharge`, `Rising`, `SkillReady`; status icons; timeline; trial endings). Trials: `Core/Trials.cs`. Music per stage: `GameDatabase.StageMusic`.
- **Economy and shop:** `Core/Shop.cs` (`Grant`, selectors), `Core/Progression.cs` (login, ascension, forge), `Game.RepeatGems` (10 gem-paying repeats a day), `UI/ItemInfo.cs` (item descriptions).
- **Heroes area:** `Screens/HeroScreens.cs` (hero page tabs, equip dropdowns), `Core/HeroExtras.cs` (favourite/lock, previews, best-fit), `UI/ArtViewer.cs` (zoom, photo mode), `Screens/InteractScreens.cs` (15 shared hearts a day, max 5 per hero; only the shared bar shows).
- **Other:** `Core/MailSys.cs` + Mail Lab, `Core/Settings.cs` (settings, haptics, backup codes, notifications), `Core/Voice.cs`/`VoiceSynth.cs` (babble voices), `ShopConfig.keepers` (shop keepers), `UI/StoryPlayer` (log, hide text).

## Key balance decisions
- Ascension +1.5% stats per rank (max +9/+12/+15 by rarity); duplicates give 10/20/40 Totems.
- Character banner: 5% base 5★, soft pity from 40, hard pity 50, 50/50 featured. Weapon banner: 8% 5★, 25% 4★, hard pity 40.
- Summon 100 gems, ten for 1,000; 500 gems daily with login.
- Skill cooldowns follow strength (3/4/5 turns, cap 5, all ready at battle start); slower skills were made stronger to keep balance.
- Poison respects DEF; Guardians 8% damage reduction, taunt followed 55%; Healers +30% healing with cleanse and overheal shields; Specialists +12% skill/ult power; Support's +15 starting energy once per team.
- Targets: normal stages win ~90%, bosses ~75% for the modelled team. Prism Spire's Solar floors are ~15% lower.

## Known issues and open questions
0. **0.3 phone build confirmed** (installs, Tezca launcher icon shows). **Screens Claude hasn't seen in Play Mode:** settings, shop (all tabs and the event store), summon/forge/results, the battle sun ring on a ready ultimate. Check for text overflow on phones. ★ ✓ ♪ ↑ ↓ are not in the Cinzel/Alegreya fonts and rely on Unity's system-font fallback; if any show as boxes, draw them instead.
1. **Untested in Unity/phone:** the summon cinematic (check the video import, playback on the phone, the skip button and the white hand-off), phone pass 2 (settings, long-press, mail), voices, shop keepers, the tutorial (spotlight alignment, steps waiting on hidden targets), Weaver's Path, bonus stories, trials, tips and recap, battle effects, new music. Expect some layout overflows.
2. **packages-lock.json** changes when Unity imports Mobile Notifications; commit it afterwards.
3. **Verdant roster gap:** 2 of 5 Verdant heroes are Healers, so Prism Spire's Verdant-only floors from 15 need one. Undecided.
4. **Lucien** is the weak beginner pick for campaign bosses: buff 4★ Guardians a little, or keep the picker's warning.
5. The simulator plays on Auto with simple targeting, so real players find content a bit easier.
6. Art: Finn's art looks Edgy but he's a Suave Duelist (kept). Shadow Tezca, the Threadbound bosses, Morrow and the elite monsters use tinted art. Mail uses a drawn envelope until a `mail` icon exists. The new music is simple placeholder synth.

## Suggested next steps
1. **Phone test** of everything above: screenshots, Console errors, fixes.
2. **Next version:** raise `AndroidBuild.Version` (the build's floor for `bundleVersion`) and tag after the owner confirms the build.
3. **Rewrite C, "Ashes of the Five Crowns":** the owner plans to rewrite the story with it (intro and Chapter I synopsis were drafted in an earlier chat; ask the owner for them).
4. **Stage stars and chapter chests;** an optional element drill.
5. **A second event** with a new featured hero; more bond episodes.
6. **Daily/weekly quests;** buff 4★ Guardians or rework Lucien; art for Morrow and the elite monsters.
7. **Economy** when the owner wants to revisit it.
8. **Campaign screen in the Sun Temple style** (mockup 16) when the owner OKs it.

## Owner-approved features (18 Dec 2026)
- **3-star stage ratings** (campaign): 1★ win, 2★ no hero knocked out, 3★ win within `BattleConfig.starTurnsPerWave` x waves turns. Best rating in `SaveData.stageStars`; first 3★ pays `threeStarGems`. Shown on the results screen.
- **Daily Missions** (`Core/DailyMissions.cs`; UI `UI/DailyMissionsUI.cs`, a dropdown from the Missions button in the home screen's left column, with its red gem there; moved out of Events on 18 Dec): log in, win `missionWins` battles, spend `missionStamina` stamina; `missionGems` each; resets at midnight. Progress is measured from the day's starting `battlesWon` / `staminaSpent`.
- **Bond Gifts** (lodge only, Interact > Gifts): Honey Treat (`ShopConfig.treatBond`, +60) or the gold gift (`GameDatabase.giftCost` 600 / `giftBond` +35). No favourite gifts. Wild Tonics are EXP only.

## Battle Simulation Prototype (3D, separate from the real battles)
- Home > bottom-right button > `ScreenId.Battle3D` (`Screens/Battle3DScreen.cs`). Nothing here touches `BattleScreen`.
- A round temple arena built from code (procedural meshes in `Meshes`): stone floor with a sun medallion, carved wall, 12 pillars, braziers, red banners, sunset sky dome, two mountain rings, fog. Floor/wall use `Legacy Shaders/Diffuse` (always included); sky, cards and decals use `Sprites/Default`.
- Cards stand in for 3D models: your current team vs the monsters of stage 1-4, run by the same `BattleEngine` (no stamina, no rewards, nothing saved).
- Controls: drag empty space to orbit, pinch/scroll to zoom, tap an enemy card to target, View resets the camera. HUD: back, title/wave/turn, turn order, Auto, speed, team strip, four action discs, overhead HP/shield/energy, damage popups, banners, results.
- To replace a card with a 3D model later: in `AddUnit`, put the model under `v.pivot` instead of the `Card` object (keep a collider on it for targeting).
- Split into three files: `Battle3DScreen.cs` (battle, HUD, effects, camera), `Battle3DArena.cs` (arenas, time of day, background life, reflections, `ProtoSettings`, `ProtoTextures`, extra `Meshes`) and `Battle3DPanels.cs` (card info, previews, turn marker, card idle life, pause/settings and arena picker, `ProtoSounds`).
- Arenas (`ProtoArena`): Sun Temple, Sunscorch Ruins (desert), Whisperleaf Glade (forest), Skyfang Summit (Aztec mountain), Jade Serpent Temple (Aztec jungle); times (`ProtoTime`) Noon, Dusk, Night. Picked in Menu > Change arena; kept in PlayerPrefs (`aw.proto.*`), not the save file.
- Reflections: `Resources/Shaders/PlanarReflection.shader` plus a mirrored camera rendering into a RenderTexture (temple floor, forest pond, jungle moat). Reflective surfaces sit on the built-in Water layer (4) so the mirror camera skips them. Graphics Low turns reflections off.
- Stage: 1-4 or the boss stage 1-6 (Menu > Battle). `BattleEngine.Preview` is read-only (targets and expected damage without crits or spread) and must be kept in step with `HeroAct`/`Hit`.
- Element hit sounds and the Ultimate-ready hum are generated in code (`ProtoSounds`).
- **Battle maps** (`Resources/Battle3D/battle_maps.json`, read by `ProtoMaps` in `Battle3DMaps.cs` each time the prototype opens): one map per campaign chapter (ShatteredArches, SkyIsles, Duskwood, RootHollow, NightLoom) plus the five extra arenas. Each map sets arena, time of day, music (`battle`, `boss`, `chapter:N`, `stage`, `res:Path`), the normal and boss fight (stage id and optional waves of monster ids), level/power, particles, reflections, sky/fog overrides and the starting camera. The `_help` block at the top explains each field. Menu > Change arena lists the maps; picking one with other monsters starts a new fight. Edit maps in **Aetherweave > Labs > Battle Map Lab** (`Editor/Labs/BattleMapLab.cs`): list with swatches, + New / Duplicate / Delete / reorder, tabs for Map (arena, time, music incl. a Resources clip picker), Fights (stage pickers and monster waves with portraits), Look (particles, reflections, sky/fog colours, light) and Camera, a problems box, Save, and ▶ Play this map / boss fight (`GameRoot.PreviewMapKey`).

## Session of 18 Dec 2026 (late)
- Hero page: stats corner (level, EXP, HP/ATK/DEF/SPD) on every tab; Ascension line only at the bottom of the Ascend tab; padlock lock icon under the heart (`Resources/UI/Relic/sym_lock.png`, `UI.LockIcon`). Set as home companion lives in the art viewer (`UI/ArtViewer.cs`).
- Lodge: gifts moved here from Bond & Stories; Today's hearts bar spaced inside its frame (`Widgets.HeartPool`).
- Open ideas (not approved): Train discards leftover EXP (bug) and is always worse than Tonics; bond may need more Treat sources.
- A shareable summary of the game and plans is the Claude doc "Aetherweave: Legends Awaken — game summary and handoff".
- **Shop music:** `ShopScreen.MusicClip` plays `GameDatabase.shopMusic`, else `Resources/Music/shop` (else home music). The owner's placeholder is a commercial track (Wizardry Variants Daphne, "Adventurers Guild"), on the PC only and git-ignored; replace it before any public release.
- **Lodge and summon music:** `GameDatabase.LodgeMusic` (both Interact screens) and `SummonMusic` play the Game Database slot, else `Resources/Music/lodge.ogg` / `summon.ogg` (streamed Vorbis, silence trimmed, short fade at the loop), else home music. Owner's placeholders, commercial tracks on the PC only and git-ignored: lodge "Spring Meadows - Nightfall", summon "The Dark Crystal, motif from Prelude". Replace before any public release.
- **Music pass, owner's direction (18 Dec):** his tracks show the emotional vibe per place; epic for battles, warm and gentle for home, lodge and story. Planned: replace the existing loops and give Title, Summon, Shop and Lodge their own themes. Measured mood of the current loops: home F major ~160 bpm warm; battle D minor ~136 bpm punchy; story A minor ~65 bpm gentle.
- **Weapon icons painted (18 Dec):** all 40 `Art/Weapons/wpn_*.png` replaced with the owner's painted Sun Temple art (from the Claude doc "Aetherweave weapon art handoff"), 256x256, white cut-out rims peeled. Originals at 1024 are not in git; ask the owner if a larger size is ever needed.
