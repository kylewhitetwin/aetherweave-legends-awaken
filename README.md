# Aetherweave: Legends Awaken (Unity)

A turn-based fantasy gacha RPG prototype with anthropomorphic heroes: summon heroes on banners with pity, build a five-hero team, and fight elemental battles with skills, targeting and cinematic ultimates. Bonds unlock visual novel episodes and costumes, and every campaign stage opens with a story cutscene. Designers tune everything in four editor labs.

## Open and play

1. Open the folder in **Unity 6** (tested on 6000.7) from Unity Hub (**Add > Add project from disk**). Unity will suggest a newer 6000.0 patch if you don't have this exact one; that's fine.
2. On first open, the project builds its content automatically: 24 heroes, 8 enemies, 10 stages, 82 story scenes, effects, configs and the `Main` scene. The Console says `Default content generated` when it's done. If it didn't run, use **Aetherweave > Setup > Generate Default Content**.
3. Open `Assets/Aetherweave/Scenes/Main.unity` and press **Play**. (Play in any scene also works: the game boots itself.)

Set the Game view to 16:9 (1920x1080 works best). Progress is saved to PlayerPrefs. **Reset progress** is on the home screen.

## What's in the game

- **Home:** your companion hero greets you by time of day and personality, reacts to taps (5 bond chats a day) and links to their stories.
- **Summon:** limited and standard banners with 5-star soft and hard pity, a 4-star guarantee, a 50/50 for the featured hero, awakening from duplicates, a summoning-circle animation, 5-star splash art and flip-in result cards.
- **Heroes:** filters by rarity, element and personality. The hero page has stats and training, skills, bond and stories, gear, and costumes.
- **Team:** five slots, with an elemental resonance bonus.
- **Campaign:** 2 chapters and 10 stages with bosses. Each stage plays a **visual novel intro** first (you can turn it off for replays); stages can also have an outro.
- **Battle:** turn order by speed, Attack, Skill (cooldown) and Ultimate (energy), enemy targeting, WEAK markers for elemental advantage, taunts, shields, buffs and debuffs, boss specials, damage numbers, bursts, screen shake, ultimate cut-ins, Auto and 2x speed. Keys 1, 2 and 3 pick actions.
- **Story player:** title card, backgrounds, speaker art, name plate, typewriter text with per-hero voice blips, choices with replies and branches, Skip and Close. Space or Enter advances; Esc closes.
- **Audio:** home, battle and story music loops plus 26 sound effects, with music and effects volume under the sound button.

## The labs (Aetherweave > Labs)

| Lab | What you do there |
| --- | --- |
| **Character Lab** | Add, duplicate or remove heroes. Edit their identity, portrait and battle art (with a "make art ready" fix-up), costumes (new art or a recolour tint, with a bond requirement), stat modifiers with a live comparison against same-rarity heroes, skill and ultimate (type, power, cooldown, effect, description), voice pitch, tap lines, story episodes, starting-hero status and gacha flags. The **Battle Effects** tab edits colour, burst size, duration, particles, shake, flash and sound, with an animated preview. |
| **Battle Lab** | **Rules:** every battle number (damage formula, elements, crits, energy, cooldowns, skill defaults, hero growth, enemy scaling, rewards, pacing). **Stages:** create and reorder stages, waves and enemies, backgrounds, and intro and outro cutscenes; play a stage directly. **Enemies:** stats, art, boss skills. **Simulator:** runs hundreds of auto battles with any team at any level and reports win rate, rounds, losses and damage share, or sweeps every stage. |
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

- The six painted portraits (Tezca, Hildergrant, Bartholomew, Elden, Durgan, Caelum), the key art and the banner come from the project's concept images. The other heroes and the enemies use flat placeholder portraits; replace them in the Character Lab.
- Music and sound effects were synthesized for the prototype and can be replaced in the Game Database (`Resources/GameDatabase.asset`).
- The UI uses Unity's built-in font. To use your own, assign **Title Font** and **Body Font** on the Game Database.
- Default battle numbers are tuned so that level 1 starters clear the first five stages, the chapter 1 boss needs about level 4, and the final boss needs about level 20 starters or level 8 five-stars. Check this with the Battle Lab simulator after you change things.
- **Regenerate Default Content** overwrites the default assets, including lab edits to them. New assets you create are kept.
