# Aetherweave: handoff notes

Read this first if you're picking the project up in a new session. `README.md` describes what's in the game. This file covers **why things are the way they are, how to work on the project safely, and what comes next.**

## The project in one paragraph
Aetherweave: Legends Awaken is a turn-based furry fantasy gacha RPG with anthropomorphic heroes, styled after XXL Woofia and Nu Carnival. It's built in **Unity 6 (tested on 6000.7.0f1)** and ships as an **Android APK** (landscape). The owner's local copy is at `C:\Users\Kylew\Desktop\Aetherweave`, and the repo is `kylewhitetwin/aetherweave-legends-awaken`. All UI is built from code with UGUI (`Scripts/Runtime/UI/UIKit.cs`, `Widgets.cs`). Content lives in ScriptableObjects that `Scripts/Editor/Setup/ContentGenerator.cs` generates from `Assets/Aetherweave/Content/default_content.json`. The game is a **working prototype** with prototype art. Player Settings > Version still says **0.1**; release tag `0.1` is the PC prototype. The mobile update (Android build, phone UI, settings, mail, voices and shop keepers) is **0.2**. When it's merged, set `bundleVersion` to 0.2 in Unity (the APK version code follows: 0.2 is 200) and tag `0.2`.

## Status at a glance (December 2026)
| Area | State |
| --- | --- |
| Android APK | **Runs on the owner's phone** (2520×1080, camera hole on the left), built with Aetherweave > Android > Build APK. |
| Phone pass 1 (fit to screen, tap effect, bigger tabs and touch areas, Back button, mini-game drag) | Built after the owner's first phone screenshots. Not yet re-checked on the phone. |
| Phone pass 2 (Settings, long-press details, vibration, backup codes, notifications, mail) | Compiles and passes tests. **Not yet run in Unity or on a phone.** |
| Voices, legacy cleanup, shop keepers | Compiles and passes tests. **Not yet run in Unity.** A listening preview of the voices was approved for a trial. |
| Checks | `Tools/compile_check.sh` OK, `Tools/sim/test.sh` 85/85 pass, Android-only code compiles against stand-ins, and the simulators show unchanged balance. |

**First thing next session:** ask the owner to open Unity, accept the **content update to v18** (skill cooldowns, the 1,000-gem economy, the 5-chapter campaign and the tutorial), use Account > Reset progress to play the tutorial from the start, let it import the Mobile Notifications package, build the APK, and send screenshots of Settings, a long-press in battle, the mailbox and the shop. Red errors in the Console come first.

## The owner's rules and preferences (keep these)
- **Every playable character is male.** Non-playable people mentioned in stories (mothers, a grandmother, a ship captain) can be any gender. Only playable heroes, and bosses based on them, must use male pronouns. The same goes for voices: they're pitched male (80-200 Hz).
- **Each archetype is a class.** Honorable is Guardian (tank), Muscular is Striker (attack), Edgy is Afflictor (poison and paralysis), Cool is Controller (slows), Cute is Support (buffs), Princely is Healer, Suave is Duelist (crit and counter), and Roguish is Specialist (adaptive, and can use any class's weapons). Each class has 3 heroes. A hero's class comes from their personality (`CharacterData.Class`).
- **Class weapons fit their whole class; signatures fit their own hero only** (owner's call, December 2026). Specialists can wield any class's weapon, but not someone else's signature. `Game.AfterLoad` takes a signature off any other hero in an older save. Equipping is done from the **Weapon and Relic dropdowns on the hero's Stats tab** (`HeroDetailScreen.EquipRow`/`ShowMenu`, using `GameRoot.Popup`). The Gear tab was removed because it repeated the Stats tab.
- **Healers stay in the game, but no class should be mandatory** ("a strong pick but not a requirement"). Balance has to be checked against several team compositions.
- **The UI redesign is on hold** ("put a pin in it"). Phone fixes are fine; don't restyle unless asked.
- **The art is prototype art.** Several images have artists' signatures in a corner. The owner should confirm permission before any public release.
- **When the owner sends an image with a hero's name**, replace `Art/Portraits/<id>.png` at full resolution (768×768). The same goes for monsters (`Art/Enemies/<id>.png`).
- **Communication:** the owner often works from the phone. They like being asked before large or ambiguous reworks, offered choices for open-ended asks (for example "list 5 ideas, we'll pick"), honest opinions, and results with numbers.

## How to work on it without breaking things
- **Workflow used so far:** edit in a cloud copy, run the checks, confirm the files on the PC haven't changed since the last write (compare modification times and contents), then write them into the Desktop project. Unity creates the `.meta` files for new scripts.
- **Check your work:** run `Tools/compile_check.sh` and `Tools/sim/test.sh` (they need `mono` and `python3`). Android-only code (`#if UNITY_ANDROID`: notifications, vibration) isn't covered by the stubs. Compile it with `-define:UNITY_ANDROID` and small stand-ins for `AndroidJavaObject` and `Unity.Notifications.Android`. When new code uses a Unity API the stubs lack, add it to `Tools/stubs` with the real signature.
- **Balance sims use the code defaults in `BattleConfig.cs`**, not the asset, so keep the two in step (they matched again as of content version 13). To try other numbers without editing code, set `AW_CFG`, for example `AW_CFG="blastPower=1.5,inspireCooldown=4" Tools/sim/campaign.sh`. It works with `campaign.sh` and `run.sh`.
- **Content updates are versioned.** `ContentGenerator.ContentVersion` is **12** (v12 added the shop counter keepers). When the project opens with an older version, Unity offers an update. Update mode rebuilds monsters, stages, stage and event stories, the shop, events, towers, weapons and the dungeon. It **keeps** hero assets, hero stories and banners. So:
  - If you change hero fields, tap lines or episode text, add an `if (db.contentVersion < N)` patch in `Generate()` (see `MaleTextFixes`).
  - New serialized fields on existing config assets keep their stored values, so set them in a version-gated block.
  - Bump `ContentVersion` and put the new feature first in the update-dialog text.
- **Save data:** saves are JSON in PlayerPrefs. The format is `Game.SaveFormat` (6, stored in `SaveData.migrated`), and older saves start a new game: the owner agreed saves can reset. New fields need safe defaults, because JsonUtility keeps field initialisers for missing keys. Device settings (`aw.set.*`, volumes) live outside the save, so restoring a backup keeps the phone's settings.
- **Enums are stored as numbers** in assets: never delete or reorder enum members. `ShopItemKind.Gear`, `AwakeningShard` and `ShopSection.Armory` are retired placeholders for that reason.
- **Rebalancing:** use `Tools/sim/run.sh` (`trials`, `towers`, `fit2`, `dungeon`, `classes`, `heal`) and `Tools/sim/campaign.sh`.

## Mobile and Android
- **Build:** `Scripts/Editor/Build/AndroidBuild.cs` adds **Aetherweave > Android > Apply Android Settings** and **Build APK**. They set package ID **`com.aetherweave.legendsawaken`**, company Aetherweave, **landscape only**, IL2CPP + ARM64, target SDK auto, min SDK 26, and draw under the notch. The build writes `Builds/Android/Aetherweave-<version>.apk` (git-ignored). The version code comes from `bundleVersion` and only goes up. It needs Unity Hub's Android Build Support with OpenJDK and the SDK & NDK. APKs are debug-signed (fine for sideloading); Google Play would need a keystore and an AAB.
- **Screen fit:** `UI/ScreenFit.cs` scales the canvas so a full 1920×1080 box fits inside `Screen.safeArea`. Wider screens get extra room. The background fills the whole screen, and everything else sits under the `SafeArea` node (`GameRoot.canvasRoot`).
- **Phone mode:** `UI.Phone` is true on mobile, or in the editor with **Aetherweave > Android > Preview Phone Layout**. Use `UI.ByDevice(phone, desktop)` for wording that mentions keys or the mouse.
  - On phones, text under 22 grows by up to 3 points (`UI.PhoneSize`). Settings > Large text adds up to 5 on any platform.
  - Every `UI.Button` gets an invisible `TouchPad` 6 units wider on each side; 6 is the tightest spacing in any layout, so pads never cover a neighbour.
  - The top-bar tabs are 138×76.
- **Touch** (`UI/TouchFX.cs`):
  - `TapFX` draws a gold ripple on the topmost layer.
  - `PressScale` sinks a button to 94% while it's held.
  - `DragPad` powers Feather Catch: drag anywhere and the catcher moves 1:1. Its hit area must have `raycastTarget = true`, because `UI.Image` ignores touches by default. That was the real reason the mini-game couldn't be moved on the phone.
  - `HoldInfo` is the long-press: `UI.Hold(graphic, action)`, about 0.45 s, cancelled by scrolling. It stops the tap from also firing. The older `LongPress` in StaminaUI.cs, used by Team screen hero cards, is separate.
- **Back button** (Escape): with a modal open it closes the modal. Otherwise `GameRoot.Back()` steps to the parent screen. In battle it opens Retreat, and on Home and the title screen it asks to quit (phones only). `GameScreen.LockModals` stops Back from closing battle results.
- The screen stays awake during battles. Saves commit on every change, so nothing is lost if Android closes the app.

## Systems added in the mobile update
- **Settings** (`GameRoot.ShowSettings`, the gear in the top bar; `Core/Settings.cs`):
  - Sound on/off with Music, Effects and Voices volumes
  - Large text, Battery saver (30 fps), Tap effect
  - Vibration, Notifications
  - Back up progress, Restore from backup
- **Long-press details:** `GameRoot.Info()` is the popup, and `UI/ItemInfo.cs` holds "what it does" and "how to get it" for every item and currency. The numbers come from the config, and the sources were checked against the JSON. It covers:
  - the inventory: currencies, items, weapons, relics and hero Totems
  - battle: moves (`DescribeSkill` and `DescribeUltimate`), and fighters with their element, class passive, stats and statuses
  - mail rewards
- **Vibration** (`Haptics` in Settings.cs): Android one-shot vibration pulses called through JNI, with `Handheld.Vibrate` as a fallback (it also adds the permission). It fires on taps, hits (stronger on crits), ultimates and 4★/5★ reveals, and repeats are throttled.
- **Backup codes** (`Backup`): "AW1-" followed by base64 of the gzipped save JSON. The code is copied to the clipboard and also saved to persistentDataPath. Restore reads the clipboard, shows a summary, and calls `Game.Replace`.
- **Notifications** (`PhoneNotify`; package `com.unity.mobile.notifications` 2.4.3): stamina full, the new day (00:05) and an event ending (6 pm the evening before its last day). They're scheduled when the app is paused or quit and cleared when it resumes. Android 13+ asks for permission once.
- **Mail** (`Core/MailSys.cs`, `UI/MailUI.cs`, **Aetherweave > Labs > Mail Lab**):
  - The Mail button on Home shows a count badge.
  - Mail lives in `SaveData.mail`, and each id is delivered once (`mailDelivered`). Rewards are paid through `Shop.Grant`.
  - Sources: `MailSys.BuiltIn` (Bartholomew's 1,000 Aether Gems test mail, and Brannoc's 10 Fang Crystals) and `GameDatabase.mail`.
  - Mail Lab can "send to my save now" (this PC) or "add to the game" (every player, once, on the next build). There's no server.
- **Voices** (`Core/VoiceSynth.cs`, `Core/Voice.cs`): babble speech, like Animal Crossing.
  - VoiceSynth is plain C# additive synthesis: harmonics shaped by vowel formants, plus consonant noise, breath and growl.
  - Pitch is 122 Hz × `voicePitch` (Character Lab). Personality sets speed, rasp, growl and melody, and the hero id adds small differences.
  - Where heroes speak: story lines, the Home, Interact and shop keeper bubbles, and the 5★ summon quote. In battle they shout on skills, cry on ultimates and cheer on victory.
  - Hero-based bosses use the hero's voice at ×0.85, and monsters keep the blip. At Voices volume 0 the blips come back.
  - `Tools/voice/preview.sh` renders every hero to WAV with the same code.
  - Real voice acting can replace babble later, hero by hero, on the same channel.
- **Shop keepers** (`ShopConfig.keepers`, edited in Shop Lab > Settings and written in `ContentGenerator.BuildShop`): each counter has its own keeper with greeting and thank-you lines, spoken in that keeper's voice.

  | Counter | Keeper |
  | --- | --- |
  | Daily Deals | Hildergrant (kept by request) |
  | Summoning | Ishan |
  | Supplies | Brannoc |
  | Exchange | Marrek |
  | Totem Hall | Elden |

## Home, team and hero page (latest round)
- **Home** is the companion plus one large featured-banner card on the right (`HomeScreen.BuildMenu`). The menu buttons are gone, because everything is in the top bar. Backdrop, Login and Mail sit in a column on the left. The top bar's **Events** tab is gold.
- **The daily supply comes with the login reward:** `Login.Check` adds `dailyGems` (500) every day, plus `loginDay7Gems` on day 7, and sets `lastDaily`. The calendar shows the gems on each day.
- **Auto party:** `Game.AutoTeam()` puts the five strongest owned heroes by power in the team (ties go to rarity). It's on the Team screen (Auto and Clear) and in the sixth cell of the battle-prep presets grid.
- **Hero page:**
  - Tap the art or **View art** to open `UI/ArtViewer.cs`. It's a full-screen viewer: pinch or scroll to zoom, drag to pan, double-tap to zoom, tap to hide the controls. It also switches unlocked outfits, cycles the backdrop (dark, element glow, home) and plays a voice line with a caption.
  - **‹ ›** arrows step through the list you came from (`HeroDetailScreen.Browse`, which is the filtered and sorted Heroes grid, or your owned heroes from Team).
  - `GameRoot.Sheet()` is the full-screen layer that Back closes.
- **Hero page extras** (the owner chose these from a list; logic in `Core/HeroExtras.cs`):
  - **Favourite** (heart): `SaveData.liked`. Favourites sort first in Heroes and the Team grid and show a heart on their cards.
  - **Lock**: `SaveData.locked`. Heroes are never consumed in this game, so a lock means "keep in team". `Game.AutoTeam` leaves locked team members in their slots and refills only the unlocked ones, which it empties first. Team slots show a LOCKED tag.
  - **Swipe and idle motion**: swipe the art sideways for the previous or next hero (`SwipeNav`). The art breathes gently (`IdleBreath`, in TouchFX.cs).
  - **Level-up preview**: next to Train it shows the stats gained at the next level (`NextLevelGain`); next to Tonic, the EXP to go.
  - **Stat change preview**: every dropdown option shows what it would change (Power, HP, ATK, DEF and SPD, in green or red). It's worked out by `HeroExtras.Preview`, which tries the item on and puts it back without saving.
  - **Best-fit badges**: weapons are marked ★ Signature (the hero's own) or Class fit. Relics are marked Best fit (2+ effects the class wants) or Good fit (1), using `HeroExtras.Wants(Role)`. Best fits are listed first.
  - **Photo mode** (Photo in the art viewer): hides the controls and lets the player choose No frame, Gold frame or Name card (name, title, stars and an AETHERWEAVE mark). Zooming and dragging still pose the art. Take photo reads the frame with `Texture2D.ReadPixels` (no extra Unity module needed). `PhotoSaver` writes a PNG to persistentDataPath/Photos and, on Android, adds it to the phone's gallery through MediaStore.

## Top bar, Heroes area and economy (latest round)
- **Rowan is now Linden Thistlebrook.** His id is still `rowan` (saves, tests and asset names), only the shown name changed. Content version 13 renames him and every story line that mentions him.
- **Top bar:** the account chip, then a gold **Home** house button (styled like the settings gear), then Campaign, Events (gold), Summon (teal, `BtnStyle.Teal`), Heroes and Shop, each with an icon left of its label. Team and Home tabs are gone. The current tab looks pressed in (`PressedLook` in TouchFX.cs) and tapping it does nothing, so a tab can't reload itself. `GameRoot.NavGroup` maps sub-screens to their tab: the hero page, Build Team and Interact count as Heroes, and an event, tower or dungeon counts as Events.
- **Stamina** opens a dropdown under the counter (`StaminaUI.ShowDropdown`, built on `GameRoot.Dropdown`) instead of a window. The window (`ShowRefill`) is still used when a mission needs more stamina.
- **Battle status icons:** a fighter's statuses show as icons (`BattleScreen.StatusIcons`), drawn by `Tools/art/draw_icons.py` as `ui_st_*`: taunt, guard, enraged, poison and paralyze (with turns left), counter, and ATK, DEF, SPD or HP with a green up or red down arrow for buffs and debuffs. Holding a fighter still explains each one in words.
- **Story player:** **Log** lists every line shown so far in the scene (and the choices picked). **Hide text** hides the text box and buttons to show the art (no hint is shown); any tap brings them back.
- **Interact hearts** (owner's call): **15 a day shared by all heroes** (`GameDatabase.interactDailyTotal`, counted in `SaveData.heartsToday` and `heartDay`), with **at most 5 from any one hero** (`interactTapsPerDay`). `Game.PetsLeft` is the smaller of the hero's own 5 and the shared pool. `Widgets.HeartPool` draws the remaining-hearts bar under the Heroes tabs on Interact and in each hero's room. Per-hero heart icons (the count pill on each Interact card and the row of hearts in the room) were removed at the owner's request; only the shared bar shows. The heroes who can still give hearts are sorted first. (An old migration that set `interactTapsPerDay` to 15 for very old projects is gone.) Content version 15 writes 5 and 15 into an existing project. Bond now grows more slowly: at most 90 bond points a day across the roster (15 × 6).
- **Heroes area:** a tab row (`Widgets.HeroTabs`): **Heroes**, **Build Team** (the old Team screen, with Current team and Presets chips) and **Interact**. On Build Team, Power, Auto and Clear sit above the five slots, and the same search bar as Heroes (`HeroFilter`, with shared filters) separates the team from the roster. Back from Build Team or Interact goes to Heroes.
- **Hero page tabs** are Stats, Ascend, Skills, Bond & Stories and Costumes (Costumes is index 4 now). Changing tab redraws only the tab row and body (`ShowTab`). `IdleBreath` runs on one shared clock, so even a full rebuild doesn't make the art jump.
- **Icons:** `Tools/art/draw_icons.py` draws flat icons into `Art/Icons/ui_*.png`: top bar tabs, Home, shop counters and event tabs. The content update loads them into `GameDatabase.menuIcons` (keys `nav_*`, `home`, `shop_*`, `ev_*`), and `UI.IconLabel` puts one left of a button's label. The same script makes `Art/AppIcon/app_icon.png` (Tezca's face, the featured hero). `AndroidBuild.ApplySettings` sets it as the app icon.
- **Login calendar:** each day shows the gem and Fang Crystal icons side by side with their amounts. The Weapon banner button was removed.
- **Economy: a summon costs 100 gems, so a ten-summon costs 1,000** (it was 160 and 1,600). Every other gem amount was scaled by the same 0.625, so each reward still buys the same number of summons:
  | | Before | Now |
  |---|---|---|
  | Starting gems | 4,800 | 3,000 |
  | Daily supply (login) | 800 | 500 |
  | Login day 7 bonus | 300 | 200 |
  | Campaign first clear / repeat | 300 / 40 | 200 / 25 |
  | Story first read | 50 | 30 |
  | Tower milestone floors | 100 | 60 |
  | Mini-game 30 points / AETHERWEAVE code | 300 | 200 |
  | Test mail (Bartholomew) | 1,600 | 1,000 |
  | Stamina refill | 60 | 40 |
  | Lucky Ticket / Summon Ticket / ten tickets | 100 / 160 / 1,500 | 60 / 100 / 950 |
  | Fang Crystal | 180 | 110 |
  | Silver / Gold Totem / ten Gold | 60 / 150 / 1,200 | 40 / 95 / 750 |
  | Gold Sack (6,000 gold) | 100 | 60 |
  | Gem Exchange (5,000 gold) / Aether Chest (40,000 gold) | 100 / 1,000 gems | 60 / 600 gems |
  | Event store gems (150 Sunfeathers) | 100 gems | 60 gems |

  Older saves have their gem balance scaled by 0.625 once (`SaveData.economy`, `Game.AfterLoad`), so the same gems buy the same number of summons. Content version 13 writes the new costs into the Gacha config, the battle config and the database.

## New player tutorial and 5-chapter campaign (latest round)
The owner asked for a tutorial that eases players in and unlocks features through the campaign, approved the plan below, and chose: the player **picks** the beginner 4★, the beginner ten-summon is **free once**, and **older saves keep their progress** (everything unlocked, no tutorial).
- **Campaign:** 5 chapters of 6 stages (30). Ch I The Shattered Arches (lv 1-8, the tutorial chapter), Ch II Skyreach Isles (lv 10-20, 2-5 and 2-6 are new), Ch III Duskwood (22-30), Ch IV Wyrmroot Hollows (32-40), Ch V The Loom of Night (42-50).
  - **Story:** it follows on from "Dawn Returns". The silver threads lead below the isles. The villain is **Morrow, the Moth Weaver**, Bartholomew's former apprentice, who thinks bound heroes are safe heroes. Bound bosses: Lucien (2-6), Griff (3-3), Ishan (3-6), Marrek (4-3), Hildergrant (4-6), Brannoc (5-3), then Morrow (5-6). Bosses that are heroes use their tinted portrait. Morrow uses the moth art, tinted.
  - **New monsters** are elite versions of the old ones (`art` plus `tint` in default_content.json, no new art): Duskmoss Shambler, Embermaw Bat, Moth Acolyte, Gravewing Moth, Nightmaw Direwolf, Duskhorn Boar, Tidebreaker Crab, Hollow Golem, Rootwyrm, Silk Sentinel and Loomwyrm.
  - **`StageData.enemyPower`** (JSON `power`) scales a stage's enemy HP and ATK. The new stages were tuned with it at their planned levels.
- **Balance targets** (`Tools/sim/run.sh campaigntune` searches each new stage's power; `bosspicks` shows every pick on every boss):
  - The modelled team is the four starters minus Reyn, plus the beginner pick with his signature. It grows by chapter (ascension 0→4, move levels 1→5, class 4★ weapons from Ch III, relics in Ch IV and V).
  - Hero levels come from one first clear of each stage. **A first clear now gives double hero EXP** (`BattleConfig.firstClearXpMultiplier`), which keeps heroes about one level under each stage through Ch IV. They hit the cap of 40 in Ch V.
  - Normal stages win about 90%, bosses about 75%. Every pick but **Lucien** clears each boss in at least 1 run in 3 (most in 3 of 4 or better). Lucien is a second Guardian next to Hector and brings too little damage. The picker's role line says so. (It no longer marks any pick as Recommended; the owner asked for that to be removed.)
- **Unlocks** (`Core/Tutorial.cs`, `Unlocks.Rules`): Level up 1-1 · Summon + Build Team 1-2 · Fangforge and equipping 1-3 · move levels 1-4 · Shop, daily login, Interact and the Dawnfeather Festival (and the Events tab) 1-6, at the end of Chapter I (owner's request; the event's first battles are level 5-11) · Ascension 2-2 · Starlit Ascent 2-4 · Prism Spire and presets 3-3 · Wyrmroot Depths 3-6. Settings, Mail, Account and Heroes are always open.
  - `GameRoot.Navigate` refuses a locked screen and says which stage opens it. Top bar tabs and Heroes tabs wear a lock badge (`Unlocks.Badge`), and event and tower cards get a lock cover (`Unlocks.Cover`). On the hero page, Train and Tonics, equipment, Ascend and move levels show a lock line until they open.
  - `SaveData.tutorialVersion` 0 marks a save from before the tutorial: `Game.AfterLoad` sets `allUnlocked`, skips the tutorial and marks every feature as seen.
- **Guided steps** (`UI/TutorialCoach.cs`): Bartholomew's panel, a spotlight with a bouncing pointer (taps outside it are blocked), and story scenes (`tut_*` in default_content.json).
  - UI code registers tap targets with `TutorialCoach.Mark(key, button)`, and game code reports events with `Tutorial.Signal(name)`. Lessons start on their own when their feature opens and the player is on Campaign, Home or Heroes. A step skips itself when its goal is already done.
  - Lessons: **prologue** (scene, then Campaign, stage 1-1, Battle); **battle** (`BattleScreen.CoachTurn`, in 1-1: Attack, Skill, Ultimate with energy filled, Defend, then tips on elements and Auto); **levelup** (6 Tonics and 2,000 gold, then a Tonic on Pip); **summon** (the beginner banner: pick, then the free ten-summon, the `tut_banners` explainer, then Build Team > Auto); **forge** (the free Fangforge summon gives the pick's signature; equip it from the Stats dropdown; Bram gets a 3★ Striker blade to show Class fit).
  - Other unlocks get a "New feature" window and their scene once. Move levels also give 5 Wildlore Scrolls.
  - **Skip tutorial** is on the guide's panel and in the **Weaver's Codex** (Account), which lists every system and can replay scenes.
- **No skipping past new features:** while the tutorial is on, a victory that unlocks something swaps "Next stage" for **See what's new** (to the Campaign, where the lesson or announcement starts). Stage cards also wait while `TutorialCoach.Pending()` has something to show, except when the lesson itself points at a stage card.
- **Beginner banner** (`Tutorial.BeginnerPull`): shown first in Summon until used. Nine random 3★, then the pick. It doesn't touch any banner's pity, and the pick joins at the team's highest level. The pick list is every pool 4★ the player doesn't own (7, since Linden is a starter).
- **Icons:** `ui_lock` and `ui_pointer` were added to `Tools/art/draw_icons.py`.

## Weaver's Path, bonus stories, economy and battle feel (latest round)
The owner picked items 3, 4, 8 and 10 from the "what next" list.
- **Bonus stories (item 10):** each bound boss (Lucien 2-6, Griff 3-3, Ishan 3-6, Marrek 4-3, Hildergrant 4-6, Brannoc 5-3) has a free extra story (`bonus_*` in default_content.json, listed under `bonusStories`). It is **locked until that boss stage is cleared** and **costs no hearts or bond**. It sits on the hero page, Bond & Stories tab, right under the bond note, even for heroes you don't own. The first read pays the usual story gems (and bond if owned). The victory window names the story it unlocks. Code: `Game.BonusOpen/BonusRead/FinishBonus`, `GameDatabase.Bonus`, `HeroScreens.BonusCard`. Content version 17.
- **Weaver's Path (item 4):** a 7-day beginner checklist (`Core/WeaversPath.cs`, `UI/WeaversPathUI.cs`). 28 missions, 4 a day; one more day opens each calendar day from the first time the Path is opened, and progress counts from the start, so missions can be finished early and claimed when their day opens. **24 claims give a 4-Star Selector** (new `ShopItemKind.Selector4`, used from Account > Inventory). It shows as a **Path** button with a red claim count at the top of Home's left column once Level up is unlocked, and goes away when everything is claimed. New save counters: `heartsEver`, `shopBuys`, `loginsEver`, `selectors4`, `pathStart`, `pathClaimed`, `pathFinal`. The power goals (7,000 and 10,000) come from the starter team's measured power (L20 6,587, L30 8,261, L40 9,933).
- **Economy (item 3):** `Tools/sim/economy.py` simulates 90 days for three free players (Casual 10 min, Regular 30 min, Grinder 2 h a day) and accepts overrides like `dailyGems=300`.
  - **Found and fixed:** campaign repeats cost no stamina and paid 25 gems each without limit, so a grinder got roughly 50% more pulls than a regular player. Now only the first **10 repeat clears a day** pay gems (`BattleConfig.repeatGemsDailyCap`, shown in the victory window). Gold from repeats is still unlimited.
  - **Still very generous (owner's call):** with the cap, a casual player makes about 160 summons in week 1 and about 400 by day 30 (about 22 five-stars, 6 of the 10 different ones). The 500 daily gems, the 5% base rate with soft pity from 40 (a 5★ every 18 summons on average) and the 3,000 starting gems drive this. A stricter option was sent to the owner: `dailyGems=300 baseRate5=0.02 softPityStart=60 hardPity=80 chestGems=300` gives a casual about 9 five-stars by day 30. Nothing beyond the repeat cap was changed without the owner's say.
- **Battle feel (item 8):**
  - Hits: a white flash on the portrait, a shockwave ring in the element colour (bigger on weak hits and crits), a slash streak (two on a crit), a knock back and a short hit-stop (`BattleScreen.Impact`).
  - Skills: the caster charges up (sparks rush in, a ring rises, a quick swell; `CastCharge`). Heals send green sparks up and buffs and debuffs send arrows up or down (`Rising`).
  - Turn order: the timeline tags the first two fighters **NOW** and **NEXT**, with a chevron after the acting one, and a gold arrow bobs over the acting fighter on the field.
  - Skill ready: when a hero's cooldown reaches 0, two rings flare, light bursts and "Skill ready!" pops up with a sound; on that hero's next turn the Skill button bounces and throws a ring (`SkillReady`, `PulseButton`).

## Trial battles, companion tips, recap, music (latest round)
The owner picked items 8, 9 and 10 from the next "what next" list.
- **Trial battles** (`Core/Trials.cs`): a **Trial battle** button on any banner with a featured 5★ (top left of the banner art). The team is the featured 5★ and rate-up 4★s as guests at **level 30, move level 3, with their signature weapon**, filled up to four from the player's team. They fight stage 3-5's waves (level 28). No stamina, no campaign progress; the first win on each banner pays **100 gems** (`SaveData.trialsDone`). The sim (`Tools/sim/run.sh bannertrial`) has the Dawnfeather trial team winning 100% on Auto at level 30.
- **Companion tips** (`Core/CompanionTips.cs`): five seconds after the greeting, the Home companion suggests the most useful thing to do (Weaver's Path rewards, mail, the next stage, an unread bonus story, the Depths, full stamina for the event, an untried trial, hearts left, tickets, a hero who can ascend). Tapping the bubble goes there ("Tap to go ›"). Every second tap on the companion gives the next tip instead of a chatter line. A soft `tip` sound plays.
- **"Previously in Aetherweave"** recap: after **3 or more days away** (`SaveData.lastSeen`), Home first shows the story so far for the chapter of the next stage, plus up to four things waiting, then the login reward. Texts are `recaps` in default_content.json (six: before each chapter, then after the ending), loaded into `GameDatabase.chapterRecaps`. Content version 18.
- **Music and sound** (`Tools/music/chapters.py`, same instruments as `synth.py`): battle themes for Chapters II–V (`music_battle_ch2..5`: Skyreach airy D major, Duskwood eerie E minor, Wyrmroot heavy C minor, Loom of Night driving B minor) and a **boss theme** (`music_boss`) for campaign boss stages and trial battles. Chapter I keeps the old battle theme. New sounds: `impact` (a thud and crack on every hit), `ready` (a rising chime when a skill comes off cooldown) and `tip`. `GameDatabase.StageMusic` picks the track.

## Key balance decisions (and why)
- **Ascension:** +1.5% stats per rank, up to +9, +12 or +15 by rarity. Duplicates give 10, 20 or 40 Totems. (`HeroSave.awakening` and `awakeningBonus` are the ascension rank under an old name.)
- **Character pity:** soft pity from summon 40, hard pity at 50, and a 5% base rate for 5★. **Weapon banner:** 8% 5★ and 25% 4★, hard pity at 40, and a 4★ every 8 summons.
- **Poison respects DEF.** **Guardians were toned down** to 8% damage reduction and 10%/12% shields, and enemies follow a taunt only 55% of the time.
- **Healers:** +30% healing, heals cleanse, and overheal becomes a shield of up to 20% max HP. **Specialists:** +12% skill and ultimate power. **Support's** +15 starting energy applies once per team.
- **Skill cooldowns follow skill strength** (owner's request). Strike, Hex, Pounce, Guard, Venom, Riposte and Trick wait 3 turns. Blast, Heal, Rally, Shock and Hinder wait 4, and Inspire waits 5. Nothing waits longer than `maxSkillCooldown` (5), including a hero's own override. Every skill is ready at the start of a battle. The slower skills got stronger so overall balance stays where it was:
  - Blast: 110% to 140% ATK. Shock: 140% to 185%. Hinder: 210% to 275%.
  - Heal: 12% max HP plus 60% ATK, now 15% plus 75%.
  - Rally: +30% ATK for 2 turns and +10 energy, now +35% for 3 turns and +15.
  - Inspire: +25% ATK and +15% SPD for 3 turns with +10 energy, now +30% and +20% for 4 turns with +20.
  - The sims are back within a few points of the old numbers (campaign levels, towers, trials, class win rates). Content version 13 writes these numbers into an existing project's BattleConfig.
- **Prism Spire's Solar floors are about 15% lower** (the Solar heroes have little damage).
- **Current results:**
  - Dungeon floor 10: a maxed Healer team clears it about 96% of the time and a maxed Guardian team about 93%. An all-damage team clears it about 38% of the time, and a nearly maxed team about 50%.
  - Towers: floor 25 needs a nearly maxed or maxed team.
  - Event trials sit at levels 36, 41 and 47. With MID investment, a starter team wins 100%, 100% and 85%, and a 5★ team 100%, 100% and 92%.

## Known issues and open questions
1. **Phone pass 2, voices and shop keepers are untested in Unity or on the phone.** Expect a few layout overflows from the bigger text and the new popups. The Settings modal is the tallest new UI (about 900 of 984 units).
2. **packages-lock.json** updates when Unity next opens and imports Mobile Notifications. Commit it afterwards.
3. **Verdant roster gap:** 2 of the 5 Verdant heroes are Healers (Elden and Linden), so Prism Spire's Verdant-only floors from 15 up need one of them. Still undecided.
4. **Economy is generous, on purpose for now** (see the economy notes above). The owner said on 17 Dec 2026 to keep the current numbers and revisit the economy later; the stricter option is parked. Totems for +15 on a 5★ (210 Totems) aren't modelled in the sim yet.
5. **The simulator plays on Auto with simple targeting,** so real players will find content a little easier than the numbers suggest.
7. **The tutorial is untested in Unity.** Watch for: the spotlight lining up with its target after layout, a lesson waiting on a target that isn't on screen, and the guide panel covering something it shouldn't. `TutorialCoach.Update` drives everything; a step hides itself when its target is missing or covered by a modal.
8. **Lucien as the beginner pick** is the weak choice for the campaign bosses (see above). Either buff 4★ Guardians a little or leave the picker's warning.
6. **Art notes:** Finn's art looks feral or Edgy, but he's a Suave Duelist (the owner kept it). Kael's portrait is a waist-up shot on a light background. Shadow Tezca and the four Threadbound bosses use tinted hero portraits. The Mail button uses a drawn envelope until a `mail` menu icon is added.

## Suggested next steps
1. **Phone test of the mobile update:** screenshots, Console errors, then fixes. Check that small text is readable and buttons are easy to tap.
2. **Set the version to 0.2** and tag the release once the build is confirmed on the phone.
3. **Economy (parked by the owner):** revisit later; start from `Tools/sim/economy.py` and the stricter option above.
4. **Tutorial expansions** still open: 1-3 stage stars with chests and an optional element drill (trials, tips and the recap are done).
5. **Listen through the new music on the phone** and say which tracks to keep or redo.
6. **More content:** a second event with a new featured hero, more bond episodes, and art for Morrow and the elite monsters if wanted.
7. **Polish:** check the new battle effects on the phone, and real voice lines if wanted.
8. **The UI redesign**, only when the owner asks. A directions canvas exists.

## Where things are
```
Assets/Aetherweave/
  Content/default_content.json   all default content (heroes, enemies, stages, stories, shop, events, towers, weapons, dungeon)
  Scripts/Runtime/Core           Game (stats, saves), Gacha, Progression, DungeonSys, Shop, EventSys, TowerSys, Account,
                                 AudioManager, MailSys, Settings (+Haptics, Backup, PhoneNotify), Voice, VoiceSynth
  Scripts/Runtime/Battle         BattleEngine (rules, class passives, statuses), plain C#
  Scripts/Runtime/Data           ScriptableObject types, DataTypes (enums, ClassInfo, ModInfo), BattleConfig, GachaConfig, ShopConfig
  Scripts/Runtime/Screens        one file per screen (Title, Home, Summon, Heroes, Team, Battle, Events, Dungeon, Tower, Shop, Account, Interact)
  Scripts/Runtime/UI             GameRoot (canvas, top bar, modals, Settings, Back), UIKit, Widgets, ScreenFit, TouchFX, ItemInfo, MailUI, StoryPlayer
  Scripts/Editor/Build           AndroidBuild (settings, Build APK, phone preview)
  Scripts/Editor                 ContentGenerator, importer, Labs (Character, Battle, Monster, Shop, Event, Gacha, Story, Mail)
Tools/                           stubs, compile check, simulators and tests, voice preview, art and music generators (see Tools/README.md)
```
