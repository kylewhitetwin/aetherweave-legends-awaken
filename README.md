# Sunweaver: Threads of Dawn (Unity) · v0.8 Act 1 complete, HD-2D battles and the Hearth

> **Picking this up in a new session?** Read [HANDOFF.md](HANDOFF.md) first, then [Tools/README.md](Tools/README.md).

A turn-based fantasy gacha RPG prototype with anthropomorphic heroes: summon heroes on banners with pity, build a five-hero team, and fight elemental battles with skills, targeting and cinematic ultimates. Bonds unlock visual novel episodes and costumes, and every campaign stage opens with a story cutscene. Monsters fill the campaign and heroes bound by stolen threads are its bosses. Heroes ascend with Totems from duplicates and the Totem Hall, weapons come from their own gacha banner (every hero has a signature weapon), and relics come from the Wyrmroot Depths, a daily roguelike dungeon. The Interact room lets you visit any hero for daily hearts. The Dawnfeather Festival event has its own story missions, trials, store and mini-game, paid for with stamina. Two battle towers test your roster, and moves level up with tower items. Designers tune everything in eight editor labs.

## Open and play

1. Open the folder in **Unity 6** (tested on 6000.7) from Unity Hub (**Add > Add project from disk**). Unity will suggest a newer 6000.0 patch if you don't have this exact one; that's fine.
2. On first open, the project builds its content automatically: 24 heroes, 8 monsters, 7 bosses, 10 campaign stages, the Dawnfeather Festival event (18 missions), 91 story scenes, effects, the shop, configs and the `Main` scene. The Console says `Default content generated` when it's done. If it didn't run, use **Aetherweave > Setup > Generate Default Content**.
   **Updating an existing project:** after pulling a new version, Unity offers a **content update**. It rebuilds monsters, stages, stage and event cutscenes, the shop and events, and keeps your heroes, hero stories, banners and battle rules. You can run it later from **Aetherweave > Setup > Apply Content Update**.
3. Open `Assets/Aetherweave/Scenes/Main.unity` and press **Play**. (Play in any scene also works: the game boots itself.) The game opens on the **title screen**; tap anywhere (or press Enter) to begin.

Set the Game view to 16:9 (1920x1080 works best), or a wide phone size such as 2400x1080. Progress is saved to PlayerPrefs. **Reset progress** is in Account > Settings.

## Build for Android (APK)
1. In Unity Hub, add **Android Build Support** (with OpenJDK and Android SDK & NDK Tools) to your Unity 6 install.
2. Choose **Aetherweave > Android > Build APK**. It applies the Android settings (package `com.aetherweave.legendsawaken`, landscape only, IL2CPP/ARM64), switches the platform after asking, and writes `Builds/Android/Aetherweave-<version>.apk`.
3. Copy the APK to the phone and open it to install. **Aetherweave > Android > Preview Phone Layout** shows the phone layout in the editor.

## What's new in 0.8
- **Act 1 is complete:** 11 chapters and 206 stages, from the market of Tonatitlan to the Siege, on a rebuilt campaign map.
- **HD-2D battles:** every fight plays on the new battle stage, with places that match the story. The flat 2D battle can be switched back on in Settings.
- **Rebalance:** level cap 60 in Act 1 and 100 in Act 2, new campaign enemies, trial fighters for story fights, and towers and the Depths refitted up to level 100.
- **The Hearth:** replaces the 3D Lodge, with heroes by the fire, outings, favours, pair scenes and keepsakes.
- **Heroes:** 44 hero cards. Many heroes have new names, origins and bond stories; Ari is the Act 1 gift.
- **Events:** the Dawnfeather Festival is rebuilt, and The Night of the Weighing is added.
- **Economy:** gold is now cacao beans, with prices and rewards divided by 10 (old saves convert once). The Bound from Beyond reward shop is new.
- **Phone layout:** bigger text and buttons on every screen, and one side menu in place of the top bar.
- **Voices:** the recorded hero voice lines are removed for now.

## What's new in 0.7
- **The young prince:** Tezca, Rising Sun (3-star Solar Support) joins before 1-1. New games start with him, Pip and Linden; Hector and Bram fight 1-1 beside you, and 1-2 and 1-3 are tuned for three heroes. Saves from 0.6 gain the prince.
- **Hero forms:** a hero can have more than one form on one card, sharing his bond; the hero page switches between them.
- **Chinampa Fields:** a farm that opens at 1-3. Heroes tend crops, the Kitchen cooks dishes that level heroes (they replace Wild Tonics), and the Market's Tianguis tab sells crops and buys seeds. The Shop is now the Market.
- **Ascension milestones:** every hero gets a Skill upgrade, a named passive and an Ultimate upgrade as he ascends, shown on the Ascend tab from the start.
- **Totems after full Ascension:** duplicates give spare Totems, which the Totem Hall trades for Summon Tickets, Fang Crystals and Honey Treats.
- **Banners:** the standard banner is now Sun Codex: Dawn Breaks.
- **Removed:** 3rd Person Mode.
- **Builds:** Build APK leaves out content that isn't public yet.

## Painted art and kit fonts (0.4)
The Sun Temple UI now uses the painted art set (`Tools/art/painted_source/`, imported by `Tools/art/import_painted_ui.py`): carved stone faces, gold rims with jade inlays, the meander strip, temple wall, painted top bar, sun medallion, skill-disc rims (and the blazing rim for a ready ultimate), painted 3/4/5-star hero card frames, the red banner, and new nav, element, personality and settings icons. Text uses the kit's real weights: Cinzel Bold/Black, Alegreya Sans Regular/Bold/Italic, Alegreya Medium Italic for quotes. Presentation only. 0.4 includes everything in 0.3 below.

## The Sun Temple UI (0.3)
The whole interface is restyled to the approved **Style 1: Sun Temple Relic** design (carved sandstone, obsidian tablets, jade, temple gold, red woven banners, turquoise aether, stepped Aztec corners). Presentation only: no gameplay, economy, rates, pity or save changes. 0.3 includes everything in 0.2 below.
- **Kit** (`UI/UIKit.cs`): Sun Temple colour tokens, stepped-corner tablets with carved trim in place of rounded purple boxes, Cinzel titles, Alegreya Sans body text and Alegreya Italic for quotes and spoken lines (`Resources/Fonts`, OFL). Button roles: gold (selected/premium), obsidian (secondary), turquoise **only** for summoning, ember for the weapon forge, jade for free/claim, red banner for the one main action.
- **Ornaments** (`UI/Ornaments.cs`): sun-disc medallions, red gem notification dots (no numbered badges), woven red banners, the turquoise aether thread. Their motion stops with Battery saver on.
- **Screens:** title (sun disc, aether thread, banners, tablet prompt, ID plaque), home, heroes grid (carved rarity frames), hero page (shrine frame, red Train), battle (calendar-wheel element chart, carved move discs, sun ring when an ultimate is ready, fighter nameplates), story scenes (red banner nameplate with element medallion), summon, Fangforge and results, the Wild Bazaar, settings, and every popup (sun crest, carved band, title rule).
- Campaign has no Sun Temple design yet and keeps the kit styling only.

## The mobile update (0.2)
- **Made for phones:** the layout fits any wide screen and keeps clear of notches and camera holes. Text and tabs are bigger, buttons are easier to hit, and taps show a gold ripple. Android's Back button steps back through the screens (and asks before quitting). Battles keep the screen awake.
- **Settings** (the gear in the top bar): sound, music and voice volumes, large text, a 30 fps battery saver, tap effect, vibration, notifications, and **backup codes** to move or restore progress.
- **Hold for details:** long-press any inventory item, currency, weapon, relic or Totem, or any move or fighter in battle.
- **Mailbox** on Home, with gifts attached (a 1,000-gem welcome gift to start). Send mail with the **Mail Lab**.
- **Voices:** every hero babbles in their own voice in stories, bubbles and battle cries.
- **Shop keepers:** Hildergrant, Ishan, Brannoc, Marrek and Elden each run a counter with their own lines.
- **Vibration and phone notifications** (stamina full, new day, event ending).
- **Cleaner Home:** the companion and a big featured-banner card. The daily 500-gem supply now comes with the daily login, and the Events tab is gold.
- **Top bar:** icons on every tab, a teal Summon tab, a Home button beside the account chip, and the current tab shown pressed in (tapping it again does nothing). Tap the stamina counter for a refill dropdown.
- **Heroes area:** tabs for Heroes, **Build Team** (power, Auto and Clear above the team, then the hero search bar and your roster) and Interact. The Team tab is gone from the top bar.
- **Economy:** a ten-summon costs 1,000 gems (100 each). Every gem reward and price was scaled to match, and older saves convert their gems once.
- **Shop and event tabs** have icons, and the app icon is the featured hero's face.
- **New player tutorial:** you are pulled through the Sunwheel into Tonatitlan and give Tezca your name (it becomes your account name). Tezca guides you through your first battle, leveling, a free beginner ten-summon, the First Light (the tenth is the 4-star you choose), the open banners, Build Team, a free Fangforge summon for that hero's signature weapon, and picking the right weapon for the right hero. Features unlock as you clear campaign stages (Summon at 1-2, the Fangforge at 1-3, the Shop and the Dawnfeather Festival at 1-6, towers at 2-4, and so on). Skip it any time, and reread anything in the **Weaver's Codex** (Account). Older saves keep everything unlocked.
- **Battle status icons** instead of words, **Log** and **Hide text** buttons in story scenes, and during the tutorial a stage that unlocks something sends you to try it before the next stage.
- **Weaver's Path:** a 7-day beginner checklist on Home (4 missions a day, one more day each day). Claim 24 of the 28 for a **4-Star Selector**.
- **Bonus stories:** each of the six bound bosses has a free extra story on his hero page, opened by beating him in the campaign. It costs no hearts.
- **Battle feel:** hit flashes, shockwaves, slashes, knock backs and hit-stop; a charge-up when a skill is cast; NOW and NEXT in the turn order with an arrow over whoever is acting; and a flare when a skill comes off cooldown.
- **Trial battles:** try a banner's featured heroes in a free fight before summoning. The first win pays 100 gems.
- **Companion tips and recap:** your Home companion suggests what to do next (tap the bubble to go there), and after a few days away you get a "Previously in Aetherweave" recap.
- **Music:** a battle theme for each chapter, a boss theme, and new impact and skill-ready sounds.
- **Repeat clears:** the first 10 campaign repeats each day pay 25 gems; after that they pay gold and EXP only.
- **Five chapters, 30 stages:** Skyreach Isles gains two stages, then Duskwood, the Wyrmroot Hollows and the Loom of Night, with elite monsters, six more bound heroes and the Moth Weaver. A stage's first clear gives double hero EXP.
- **Auto party** on Build Team and in battle prep (the five strongest heroes).
- **Hero page:** a full-screen art viewer (zoom, pan, outfits, backdrops, voice line, **photo mode** that saves to the gallery), ‹ › arrows and swipes to flip between heroes, gently moving art, favourite and lock toggles (Auto team keeps locked heroes), a level-up preview, and stat-change previews with best-fit badges in the equipment dropdowns. Weapons and relics are equipped from dropdowns on the Stats tab. Class weapons fit the whole class, and a signature weapon fits its own hero only.
- Feather Catch is played by dragging. The old Armory and gear code has been removed.

## What's in the game

- **Title screen:** key art, the logo, drifting embers and "Tap to begin". Set your own logo, background, subtitle and music on the Game Database.
- **Home:** your companion hero greets you by time of day and personality, reacts to taps (5 bond chats a day) and links to their stories. Each menu entry has its own icon. The corner buttons open the **Backdrop** picker (choose the home background) and the **Login** calendar.
- **Daily login calendar:** 7 days that loop, each giving **Fang Crystals** (2, 2, 3, 2, 2, 3, 5) plus the daily 500 gems (200 more on day 7), with the gem and Fang Crystal icons side by side. It pops up the first time you reach Home each day.
- **Summon:** limited and standard banners with 5-star soft pity from summon 41 and a guaranteed 5-star by summon 50, a 4-star guarantee, a 50/50 for the featured hero, a full-screen cinematic for the pull's best rarity (3, 4 or 5-star) that starts at once and whites out straight into the 5-star splash or the result cards (Skip button, or Back on Android; the drawn summoning circle is the backup if a video can't play), 5-star splash art and flip-in result cards. Duplicates give that hero's own Totems.
  - **Moonglint rebate:** every hero summon earns Moonglints (1, 5 or 15 by rarity, doubled for duplicates). The **Rebate exchange** trades 60 for a Summon Ticket or 40 for a Fang Crystal.
  - **Fangforge Armory (weapon banner):** its own currency (Fang Crystals), higher rates (8% 5-star, 25% 4-star, a 5-star by summon 40, a 4-star every 8), a featured 5-star signature weapon (Tezca's Sunfang Obsidian Claws, a Support weapon) with a 75/25 and guarantee, and rate-up 4-stars. Duplicate weapons ascend the copy you own up to +5. The **forge rebate** gives one point per weapon summon; 10 points redeem a character Summon Ticket.
- **Classes:** each archetype is a class with its own stats, passive and moves (shown on the hero page's Skills tab and as the Class filter in Heroes):

  | Archetype | Class | Plays like | Heroes |
  | --- | --- | --- | --- |
  | Honorable | **Guardian** | Tank: taunts (enemies follow the taunt 55% of the time) and shields the party, takes 8% less damage | Bartholomew, Sir Lucien, Hector |
  | Fierce | **Striker** | Attack: big single hits and cleaves, +10% damage | Durgan, Brannoc, Bram |
  | Brooding | **Afflictor** | Status: poison (damage each turn) and paralysis (foes lose turns); attacks may poison | Vesper, Noct, Griff |
  | Stoic | **Controller** | Slows: foes lose speed, get pushed back in the turn order and hit softer; +30% damage to slowed foes | Ishan, Reyn, Ozric |
  | Cheerful | **Support** | Buffs: party ATK, SPD and DEF, energy, +15 starting energy for the party | Tezca, Pip, Toma |
  | Gracious | **Healer** | Heals and shields the party, +30% healing, heals cleanse debuffs, overhealing becomes a shield (up to 20% max HP) | Aurelian, Elden, Linden |
  | Suave | **Duelist** | Fast crits and counterattacks, +12% crit rate, crits restore energy | Caelum, Kael, Finn |
  | Roguish | **Specialist** | Flexible: skills adapt to the fight (heal, execute, poison or break DEF), +12% skill and ultimate power, sturdier stats, and can use any class's weapons | Hildergrant, Marrek, Jasper |

  To give every class three heroes, four heroes changed archetype: Elden and Linden (formerly Rowan) are now Gracious (Healers; the archetype was called Princely until 22 Dec 2026), Kael and Finn Suave (Duelists). Every hero's skill and ultimate were reworked for their class; poisoned, paralyzed, slowed and countering units show it under their portrait.
- **Ascension:** replaces awakening. Duplicates and Totems raise a hero's rank: up to +15 for 5-stars, +12 for 4-stars, +9 for 3-stars, each rank +1.5% stats. Costs rise with each rank (5-star: 8 Totems a rank at first, then 14, then 20; 300 for +15). Each rank turns one star from gold to red, then purple, then rainbow; a 5-star at +15 earns an animated rainbow border (3- and 4-stars keep their border). A hero's own Totems are used first, then the general Totems of their rarity (Bronze, Silver, Gold). The **Ascend** tab on the hero page shows ranks and costs.
- **Weapons:** 40 in all. Every hero has a **signature weapon** that only they can wield (class weapons fit the whole class; Guardians HP and damage reduction, Strikers ATK and crit damage, Afflictors status chance and skill power, Controllers speed and skill power, Supports energy and ultimate power, Healers healing, Duelists crit and speed, Specialists a mix), with a note on who it suits. The 16 general weapons are **class weapons**: a 3-star and a 4-star for each class. Every weapon, signatures included, fits its whole class, and Specialists can wield any of them. Equip from the dropdowns on a hero's Stats tab. Weapons add flat ATK plus their effects, and ascension raises both.
- **Relics** have 2, 3 or 4 random effects by rarity (HP, ATK, DEF, SPD, crit rate, crit damage, starting energy, skill power, ultimate power, healing, damage taken). Equip weapons and relics from the dropdowns on the hero page's **Stats** tab.
- **Heroes:** filters by rarity, element and personality. The hero page has stats and training, skills, bond and stories, gear, and costumes.
- **Team:** five slots with an elemental resonance bonus; **hold** a hero to open their details (Back returns to Team). Tabs at the top: **Team**, **Presets** (10 presets on two pages of five: save, load, rename, clear) and **Interact**. Every menu before a battle has a mini team strip with the 10 preset shortcuts, so you can switch teams without leaving.
- **Campaign:** 5 chapters and 30 stages. Eight monsters of rising difficulty (Mossling, Cinder Bat, Reefjaw Crab, Thornback Boar, Gloomwing Moth, Sunforged Golem, Ashmaw Direwolf, Abyssal Stormdrake), each with a trait such as Drain, Harden, Sunder, Weaken, Twin Strike or Enrage, plus eleven elite versions in the later chapters. Ten bosses are heroes bound by stolen threads (Elden, Caelum, Durgan, Vesper, Lucien, Griff, Ishan, Marrek, Hildergrant, Brannoc), and the last is Morrow, the Moth Weaver; their boss special is their own ultimate, with a cut-in, and freeing them plays an outro scene. Each stage plays a **visual novel intro** first (you can turn it off for replays); stages can also have an outro.
- **Battle:** turn order by speed, Attack, Skill (cooldown of 3 to 5 turns, longer for stronger skills), Ultimate (energy) and **Defend** (halves damage until the hero's next turn, builds energy, and shows a shield aura). The acting unit and the targeted enemy bob gently, and a hero's portrait glows when their ultimate is ready. Also enemy targeting, WEAK markers for elemental advantage, taunts, shields, buffs and debuffs, boss specials, damage numbers, bursts, screen shake, ultimate cut-ins, Auto and 2x speed. Keys 1 to 4 pick actions. An elemental advantage chart sits in the top-left corner, and the turn order icons along the bottom are larger, with element badges.
- **Stamina and account level:** event missions cost stamina (campaign story stages are free). Stamina regenerates one point every 4 minutes up to a maximum that grows with account level; refill it with Stamina Drinks or gems from the stamina counter on the top bar. Spending stamina and winning campaign battles give account EXP, and each level-up fills a whole bar.
- **Events: Dawnfeather Festival** (Tezca, the rate-up hero). The Events tab opens the event screen with three tabs:
  - **Event Story:** 15 missions in rows of five with rising difficulty. Each row opens with a story mission (no battle, no stamina), and the 12 battles give **Sunfeathers** on every win. After them come three **Trials** (Stone, Wings, Sun) with hard bosses (Jadeheart Golem, Quetzal the Plumed Storm, and Shadow Tezca) and one-time rewards of 3, 3 and 4 Summon Tickets. The last trial ends the story. Once a battle or trial is cleared, **Skip** it from its mission window: choose how many times (or Max), spend the stamina, and get the Sunfeathers, gold and team EXP at once. First-clear rewards only come from a real clear.
  - **Event Store:** Sunfeathers buy summon tickets, Gold, Silver and Bronze Totems, Fang Crystals, stamina drinks, gems, tonics, treats and gold. It also opens from the Shop.
  - **Mini-game, Feather Catch:** 30 seconds of catching feathers as Tezca, with one-time rewards at scores 15, 30, 45 and 60 (Sunfeathers, gems, then 2 and 3 Summon Tickets).
- **Account** (top-left chip): **Profile** (rename, titles you unlock, account level, stamina, player ID), **Inventory** with three tabs: **Items** (currencies, Fang Crystals, Moonglints, the forge rebate, Totems, and items you can use right there: the 5-Star Selector, tickets, stamina drinks, tonics, treats, scrolls and tomes), **Weapons** (every weapon with its effects, its "best for" note and who holds it) and **Relics** (effects, who holds them, salvage spares for gold), **Records**, and **Settings** (sound, stage cutscenes, redeem codes such as `AETHERWEAVE` and `FANGFORGE`, reset progress).
- **The Wyrmroot Depths** (Events tab): a daily roguelike dungeon. Ten battles back to back with no stamina; HP and energy carry over and fallen heroes stay down. After each floor you pick 1 of 3 blessings (ATK, DEF and HP, speed, crit, crit damage, starting energy, heal, revive, skill or ultimate power, less damage taken, more healing). Floors get harder, with guardians on floors 5, 9 and 10, and reshuffle every day. One run a day gives one relic for how far you got: 3-star for floors 1-5, rising 4- and 5-star odds from floor 6 (5-star 5% at 6 up to 28% at 9), and a guaranteed 5-star for clearing floor 10. Clearing floor 10 takes a nearly maxed team. Leaving or losing ends the run and still pays the relic.
- **Battle towers** (Events tab, no stamina, 25 floors each, first-clear rewards of gold, Wildlore Scrolls, Elder Tomes, gems and tickets; Starlit Ascent also gives Bronze and Silver Totems and Prism Spire gives Fang Crystals every five floors): **Starlit Ascent** allows only 3- and 4-star heroes; **Prism Spire** allows a single element that changes every floor. The Challenge button stays disabled until your team meets the floor's rule. The first half suits a trained team; the upper floors expect level 60 heroes with high ascension, upgraded weapons, relics and levelled moves, and floor 25 a nearly maxed team.
- **Move levels:** Attack, Skill and Ultimate level from 1 to 10 on the hero's Skills tab (+5%, +6% and +8% power per level). Levels 2-5 cost gold and Wildlore Scrolls; 6-10 cost gold and Elder Tomes. Both come from the towers.
- **Profile card:** avatar, avatar frame (two unlock through the event and towers), card background, accent colour, signature, birthday, up to 5 favourite heroes, what to show on the card, titles, and copying your player ID.
- **Elements and archetypes:** Ember (formerly Fire), Verdant, Tide, Solar and Arcane; each archetype (Cheerful, Stoic, Brooding, Fierce, Suave, Gracious, Honorable, Roguish) has its own icon. The Heroes tab filters by rarity, element and archetype together, sorts by rarity, power, level or name, and can show owned heroes only.
- **Music:** each event and tower has its own theme.
- **5-Star Selector:** free once in the Shop's Daily Deals. Pick any 5-star from the standard banner; one you already own gets duplicate Totems instead.
- **Shop (Wild Bazaar):** Daily Deals (a free treat each day), **Summoning** (tickets, and up to 3 Fang Crystals a day), the **Totem Hall** (Bronze, Silver and Gold Totems, and every recruited hero's own Totems for gems, 10 per hero a day), **Supplies** (Wild Tonic for EXP, Honey Treat for bond, stamina drinks), and gold and gem **Exchange**. Weapons are no longer sold or dropped by missions. Hildergrant runs the stall.
- **Interact** (a tab inside Heroes): pick any hero you own and visit them in a cosy lodge. You have **15 hearts a day shared by all heroes**, and each hero can take up to 5; a bar under the tabs shows how many are left. Tap a hero for a heart (bond), give Honey Treats, read their stories or make them your home companion, and step through your heroes with the arrows.
- **Story player:** title card, backgrounds, speaker art, name plate, typewriter text with per-hero voice blips, choices with replies and branches, Skip and Close. Space or Enter advances; Esc closes.
- **Audio:** home, battle and story music loops plus 26 sound effects, with music and effects volume under the sound button.

## The labs (Aetherweave > Labs)

| Lab | What you do there |
| --- | --- |
| **Character Lab** | Add, duplicate or remove heroes. Edit their identity, portrait and battle art (with a "make art ready" fix-up), costumes (new art or a recolour tint, with a bond requirement), stat modifiers with a live comparison against same-rarity heroes, skill and ultimate (type, power, cooldown, effect, description), voice pitch, tap lines, story episodes, starting-hero status and gacha flags. The **Battle Effects** tab edits colour, burst size, duration, particles, shake, flash and sound, with an animated preview. **Defend Shield** also has a lingering aura: shape (bubble, ring or hexagon), size, opacity, pulse speed and size, and rim, with its own preview. |
| **Battle Lab** | **Rules:** every battle number (damage formula, elements, crits, energy, cooldowns, skill defaults, hero growth, enemy scaling, rewards, pacing). **Stages:** create and reorder stages, waves and enemies, backgrounds, and intro and outro cutscenes; play a stage directly. **Monsters:** a quick list that opens the Monster Lab. Rules include the new **Defend** settings (energy, damage reduction, shield effect, auto-defend) and presentation settings for the bob and the ultimate glow. **Simulator:** runs hundreds of auto battles with any team at any level and reports win rate, rounds, losses and damage share, or sweeps every stage. |
| **Monster Lab** | Monsters and hero bosses: art (with tint), element, description, tier, HP/ATK/DEF multipliers, speed, trait with chance and power, boss special, effect. Live stats at any enemy level, where each one appears (with Play), **+ New monster**, **+ New hero boss from any hero** (one click syncs name, art, element and special), duplicate, delete, and a **Scaling** table of every monster's HP across levels. |
| **Shop Lab** | The catalogue (price, currency, amount, daily limit, section, including the Totem Hall, icon), shopkeeper and lines, tonic and treat strength, Interact settings (background, hearts per day, bond per heart), and Play Mode test buttons. |
| **Event Lab** | **Daily Dungeon** tab: the Wyrmroot Depths' monster pool, floors (level, monster tiers, waves, enemies, guardian), blessing count, relic odds per floor, and a reset for today's run. **Battle Towers** tab: rule, rarity limit, music, accent, floors (level, waves, required element, rewards), add or remove floors, test-play a floor, and Play Mode helpers. Events: name, dates, featured hero, background and currency; **missions** (battle, story or trial; stamina cost, repeatable currency, first-clear tickets and gems, the battle's level, waves and cutscenes, or the story scene) with a **Play this mission** test button; the **event store**; the **mini-game** (length, spawn rate, fall speed, thorn and rainbow chances, score rewards); **stamina and account** rules and redeem codes; and Play Mode test buttons. |
| **Gacha Lab** | Rates, pity and costs with an odds curve and expected pulls per 5-star; banners (art, featured heroes, 50/50 chances); a hero pool editor (in or out of the pool, limited); and a simulator for up to a million pulls with distribution charts. **Ascension:** Totem costs per rank for each rarity, duplicate Totems, stat bonus per rank and the Moonglint rebate. **Weapon Banner:** Fang Crystal cost, rates, pity, featured weapons, forge rebate and the login calendar. **Weapons:** edit, add or remove weapons (rarity, icon, ATK, effects, signature hero, best-for note, in or out of the pool). |
| **Mail Lab** | Write a mail with attached items. Send it to this computer's save now, or add it to the game so every player gets it once on the next build. |
| **Story Lab** | Visual novel editor: scene list (stage cutscenes or hero episodes), lines (Say, Narrate, Choice, Background, Sfx, Label, Jump, End), speakers (heroes or enemies), costumes per line, choices with replies and jumps, a live preview of the scene at any line, assigning a scene as a stage intro, and **Play in game**. |

## Adding a character with new art

1. Drop the portrait PNG into `Assets/Aetherweave/Art/Portraits/` (square, 512 px or larger, face in the upper middle). Files in that folder import as readable sprites automatically.
2. **Character Lab > + New hero**: fill in the Identity tab, then drag the portrait into **Art & Costumes**.
3. Pick a skill and ultimate type, assign effects, write tap lines, and add episodes with **+ New episode** (opens the Story Lab).
4. Put the hero on a banner in the **Gacha Lab**, or tick **Starting hero**.

Art kept anywhere else works too: the Character Lab offers a one-click fix if it isn't readable.

## Project layout

```
Assets/Aetherweave/
  Art/            portraits, enemies, backgrounds, icons, key art
  Audio/          music loops and sound effects
  Content/        default_content.json (source for the generated assets)
  Data/           generated ScriptableObjects (characters, enemies, stages, stories, effects, configs)
  Resources/      GameDatabase.asset, the root of all content
  Scenes/         Main.unity
  Scripts/Runtime Data, Core (Game, Gacha, Audio), Battle (BattleEngine), UI (GameRoot, UIKit, StoryPlayer), Screens
  Scripts/Editor  Setup (importer, content generator), Labs
```

`BattleEngine` and `Gacha` are plain C# with no scene dependency. The game screens animate them, and the labs run them headless for simulations.

## Notes

- **Older saves:** saves from before the class update (format 6) start a new game. The retired Armory, gear and Awakening Shards are gone from the code.
- **Team flexibility (simulated):** no class is required. Teams were compared with a Healer, a Guardian or an all-out damage pick in the fifth slot. In the campaign, trials and towers, Healer and Guardian teams need about the same levels (trial 1: 25 vs 26 with 5-stars), and teams without a Healer clear every tower floor that teams with one do. In the Wyrmroot Depths a maxed Healer team clears floor 10 96% of the time and a maxed Guardian team 93%; an all-out damage team is the high-risk option (38%). The towers and dungeon are calibrated on the average of several team compositions. The one roster limit: Prism Spire's Verdant-only floors from 15 up need Elden or Linden, since two of the five Verdant heroes are Healers.
- **Class balance (simulated):** with the same four teammates, every damage class lands within a similar win-rate band at each rarity once poison was made to respect DEF, Controllers got harder-hitting slows, and Striker and Specialist bonuses were trimmed. The towers, trials and dungeon were then refitted: the upper tower floors need a near-maxed team (floor 25: a maxed team wins about 90%, a near-maxed one 0-40%), the trials sit at levels 36, 41 and 47, and in the Wyrmroot Depths a maxed balanced team clears floor 10 about 91% of the time and a near-maxed one about 50%. Prism Spire's Solar floors are a little lower because the Solar heroes are Guardians and Supports.
- **Balance:** with the new stat sources the towers and trials were rescaled. Simulated win rates: Starlit Ascent and Prism Spire floors 1-15 are cleared by a level 35 team with a 4-star weapon and a 3-star relic; floors 18-24 need level 40, about +9, signature weapons and 4-star relics; floor 25 needs a nearly maxed team (87% for a maxed team, 5-20% for the one below it). In the Wyrmroot Depths a maxed 5-star team clears floor 10 about 93% of the time, a nearly maxed one about 48%, and a level 35 team reaches about floor 6.

- The six painted portraits (Tezca, Hildergrant, Bartholomew, Elden, Durgan, Caelum), the key art and the banner come from the project's concept images. The other heroes, the monsters, the lodge background and the shop icons use flat placeholder art; replace them in the Character Lab.
- Music and sound effects were synthesized for the prototype and can be replaced in the Game Database (`Resources/GameDatabase.asset`).
- The UI uses Unity's built-in font. To use your own, assign **Title Font** and **Body Font** on the Game Database.
- Default battle numbers are tuned so that level 1 starters clear the first five stages, the chapter 1 boss needs about level 4, and the final boss needs about level 20 starters or level 12 five-stars. Check this with the Battle Lab simulator after you change things.
- **Regenerate Default Content** overwrites the default assets, including lab edits to them. New assets you create are kept.
