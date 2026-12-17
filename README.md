# Aetherweave: Legends Awaken (Unity)

A turn-based fantasy gacha RPG prototype with anthropomorphic heroes: summon heroes on banners with pity, build a five-hero team, and fight elemental battles with skills, targeting and cinematic ultimates. Bonds unlock visual novel episodes and costumes, and every campaign stage opens with a story cutscene. Monsters fill the campaign and heroes bound by stolen threads are its bosses. A shop sells weapons, tickets and supplies, and the Interact room lets you visit any hero for daily hearts. The Dawnfeather Festival event has its own story missions, trials, store and mini-game, paid for with stamina. Two battle towers test your roster, and moves level up with tower items. Designers tune everything in seven editor labs.

## Open and play

1. Open the folder in **Unity 6** (tested on 6000.7) from Unity Hub (**Add > Add project from disk**). Unity will suggest a newer 6000.0 patch if you don't have this exact one; that's fine.
2. On first open, the project builds its content automatically: 24 heroes, 8 monsters, 7 bosses, 10 campaign stages, the Dawnfeather Festival event (18 missions), 91 story scenes, effects, the shop, configs and the `Main` scene. The Console says `Default content generated` when it's done. If it didn't run, use **Aetherweave > Setup > Generate Default Content**.
   **Updating an existing project:** after pulling a new version, Unity offers a **content update**. It rebuilds monsters, stages, stage and event cutscenes, the shop and events, and keeps your heroes, hero stories, banners and battle rules. You can run it later from **Aetherweave > Setup > Apply Content Update**.
3. Open `Assets/Aetherweave/Scenes/Main.unity` and press **Play**. (Play in any scene also works: the game boots itself.)

Set the Game view to 16:9 (1920x1080 works best). Progress is saved to PlayerPrefs. **Reset progress** is in Account > Settings.

## What's in the game

- **Home:** your companion hero greets you by time of day and personality, reacts to taps (5 bond chats a day) and links to their stories.
- **Summon:** limited and standard banners with 5-star soft and hard pity, a 4-star guarantee, a 50/50 for the featured hero, awakening from duplicates, a summoning-circle animation, 5-star splash art and flip-in result cards.
- **Heroes:** filters by rarity, element and personality. The hero page has stats and training, skills, bond and stories, gear, and costumes.
- **Team:** five slots with an elemental resonance bonus; **hold** a hero to open their details (Back returns to Team). Tabs at the top: **Team**, **Presets** (10 presets on two pages of five: save, load, rename, clear) and **Interact**. Every menu before a battle has a mini team strip with the 10 preset shortcuts, so you can switch teams without leaving.
- **Campaign:** 2 chapters and 10 stages. Eight monsters of rising difficulty (Mossling, Cinder Bat, Reefjaw Crab, Thornback Boar, Gloomwing Moth, Sunforged Golem, Ashmaw Direwolf, Abyssal Stormdrake), each with a trait such as Drain, Harden, Sunder, Weaken, Twin Strike or Enrage. Four bosses are heroes bound by stolen threads (Elden, Caelum, Durgan, Vesper); their boss special is their own ultimate, with a cut-in, and freeing them plays an outro scene. Each stage plays a **visual novel intro** first (you can turn it off for replays); stages can also have an outro.
- **Battle:** turn order by speed, Attack, Skill (cooldown), Ultimate (energy) and **Defend** (halves damage until the hero's next turn, builds energy, and shows a shield aura). The acting unit and the targeted enemy bob gently, and a hero's portrait glows when their ultimate is ready. Also enemy targeting, WEAK markers for elemental advantage, taunts, shields, buffs and debuffs, boss specials, damage numbers, bursts, screen shake, ultimate cut-ins, Auto and 2x speed. Keys 1 to 4 pick actions. An elemental advantage chart sits in the top-left corner, and the turn order icons along the bottom are larger, with element badges.
- **Stamina and account level:** event missions cost stamina (campaign story stages are free). Stamina regenerates one point every 4 minutes up to a maximum that grows with account level; refill it with Stamina Drinks or gems from the stamina counter on the top bar. Spending stamina and winning campaign battles give account EXP, and each level-up fills a whole bar.
- **Events: Dawnfeather Festival** (Tezca, the rate-up hero). The Events tab opens the event screen with three tabs:
  - **Event Story:** 15 missions in rows of five with rising difficulty. Each row opens with a story mission (no battle, no stamina), and the 12 battles give **Sunfeathers** on every win. After them come three **Trials** (Stone, Wings, Sun) with hard bosses (Jadeheart Golem, Quetzal the Plumed Storm, and Shadow Tezca) and one-time rewards of 3, 3 and 4 Summon Tickets. The last trial ends the story. Once a battle or trial is cleared, **Skip** it from its mission window: choose how many times (or Max), spend the stamina, and get the Sunfeathers, gold and team EXP at once. First-clear rewards only come from a real clear.
  - **Event Store:** Sunfeathers buy summon tickets, an event weapon and relic, shards, stamina drinks, gems, tonics, treats and gold. It also opens from the Shop.
  - **Mini-game, Feather Catch:** 30 seconds of catching feathers as Tezca, with one-time rewards at scores 15, 30, 45 and 60 (Sunfeathers, gems, then 2 and 3 Summon Tickets).
- **Account** (top-left chip): **Profile** (rename, titles you unlock, account level, stamina, player ID), **Inventory** (currencies, and items you can use right there: the 5-Star Selector, tickets, stamina drinks, tonics, treats and shards, plus all your gear), **Records**, and **Settings** (sound, stage cutscenes, redeem codes such as `AETHERWEAVE`, reset progress).
- **Battle towers** (Events tab, no stamina, 25 floors each, first-clear rewards of gold, Wildlore Scrolls, Elder Tomes, gems and tickets): **Starlit Ascent** allows only 3- and 4-star heroes; **Prism Spire** allows a single element that changes every floor. The Challenge button stays disabled until your team meets the floor's rule. The upper floors expect level 40 heroes with awakenings and levelled moves.
- **Move levels:** Attack, Skill and Ultimate level from 1 to 10 on the hero's Skills tab (+5%, +6% and +8% power per level). Levels 2-5 cost gold and Wildlore Scrolls; 6-10 cost gold and Elder Tomes. Both come from the towers.
- **Profile card:** avatar, avatar frame (two unlock through the event and towers), card background, accent colour, signature, birthday, up to 5 favourite heroes, what to show on the card, titles, and copying your player ID.
- **Elements and archetypes:** Ember (formerly Fire), Verdant, Tide, Solar and Arcane; each archetype (Cute, Cool, Edgy, Muscular, Suave, Princely, Honorable, Roguish) has its own icon. The Heroes tab filters by rarity, element and archetype together, sorts by rarity, power, level or name, and can show owned heroes only.
- **Music:** each event and tower has its own theme.
- **5-Star Selector:** free once in the Shop's Daily Deals. Pick any 5-star from the standard banner; one you already own awakens instead.
- **Shop (Wild Bazaar):** Daily Deals (a free treat each day), a rotating **Armory** of weapons and relics (6 a day, refresh for gems), **Summoning** tickets (one ticket pays for one summon), **Supplies** (Wild Tonic for EXP, Honey Treat for bond, Awakening Shard), and gold and gem **Exchange**. Hildergrant runs the stall.
- **Interact** (a tab inside Team): pick any hero you own and visit them in a cosy lodge. Tap them for up to 15 hearts a day each (bond), give Honey Treats, read their stories or make them your home companion, and step through your heroes with the arrows.
- **Story player:** title card, backgrounds, speaker art, name plate, typewriter text with per-hero voice blips, choices with replies and branches, Skip and Close. Space or Enter advances; Esc closes.
- **Audio:** home, battle and story music loops plus 26 sound effects, with music and effects volume under the sound button.

## The labs (Aetherweave > Labs)

| Lab | What you do there |
| --- | --- |
| **Character Lab** | Add, duplicate or remove heroes. Edit their identity, portrait and battle art (with a "make art ready" fix-up), costumes (new art or a recolour tint, with a bond requirement), stat modifiers with a live comparison against same-rarity heroes, skill and ultimate (type, power, cooldown, effect, description), voice pitch, tap lines, story episodes, starting-hero status and gacha flags. The **Battle Effects** tab edits colour, burst size, duration, particles, shake, flash and sound, with an animated preview. **Defend Shield** also has a lingering aura: shape (bubble, ring or hexagon), size, opacity, pulse speed and size, and rim, with its own preview. |
| **Battle Lab** | **Rules:** every battle number (damage formula, elements, crits, energy, cooldowns, skill defaults, hero growth, enemy scaling, rewards, pacing). **Stages:** create and reorder stages, waves and enemies, backgrounds, and intro and outro cutscenes; play a stage directly. **Monsters:** a quick list that opens the Monster Lab. Rules include the new **Defend** settings (energy, damage reduction, shield effect, auto-defend) and presentation settings for the bob and the ultimate glow. **Simulator:** runs hundreds of auto battles with any team at any level and reports win rate, rounds, losses and damage share, or sweeps every stage. |
| **Monster Lab** | Monsters and hero bosses: art (with tint), element, description, tier, HP/ATK/DEF multipliers, speed, trait with chance and power, boss special, effect. Live stats at any enemy level, where each one appears (with Play), **+ New monster**, **+ New hero boss from any hero** (one click syncs name, art, element and special), duplicate, delete, and a **Scaling** table of every monster's HP across levels. |
| **Shop Lab** | The catalogue (price, currency, amount, daily limit, section, icon) and the Armory pool (slot, rarity, stat), shopkeeper and lines, Armory size and refresh cost, tonic and treat strength, Interact settings (background, hearts per day, bond per heart), and Play Mode test buttons. |
| **Event Lab** | **Battle Towers** tab: rule, rarity limit, music, accent, floors (level, waves, required element, rewards), add or remove floors, test-play a floor, and Play Mode helpers. Events: name, dates, featured hero, background and currency; **missions** (battle, story or trial; stamina cost, repeatable currency, first-clear tickets and gems, the battle's level, waves and cutscenes, or the story scene) with a **Play this mission** test button; the **event store**; the **mini-game** (length, spawn rate, fall speed, thorn and rainbow chances, score rewards); **stamina and account** rules and redeem codes; and Play Mode test buttons. |
| **Gacha Lab** | Rates, pity and costs with an odds curve and expected pulls per 5-star; banners (art, featured heroes, 50/50 chances); a hero pool editor (in or out of the pool, limited); and a simulator for up to a million pulls with distribution charts. |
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

- The six painted portraits (Tezca, Hildergrant, Bartholomew, Elden, Durgan, Caelum), the key art and the banner come from the project's concept images. The other heroes, the monsters, the lodge background and the shop icons use flat placeholder art; replace them in the Character Lab.
- Music and sound effects were synthesized for the prototype and can be replaced in the Game Database (`Resources/GameDatabase.asset`).
- The UI uses Unity's built-in font. To use your own, assign **Title Font** and **Body Font** on the Game Database.
- Default battle numbers are tuned so that level 1 starters clear the first five stages, the chapter 1 boss needs about level 4, and the final boss needs about level 20 starters or level 12 five-stars. Check this with the Battle Lab simulator after you change things.
- **Regenerate Default Content** overwrites the default assets, including lab edits to them. New assets you create are kept.
