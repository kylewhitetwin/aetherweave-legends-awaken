# Aetherweave: handoff notes

Read this first if you're picking the project up in a new session. `README.md` describes what's in the game. This file covers **why things are the way they are, how to work on the project safely, and what comes next.**

## The project in one paragraph
Aetherweave: Legends Awaken is a turn-based furry fantasy gacha RPG with anthropomorphic heroes, styled after XXL Woofia and Nu Carnival. It's built in **Unity 6 (tested on 6000.7.0f1)**, and the owner's local copy is at `C:\Users\Kylew\Desktop\Aetherweave`. All UI is built from code with UGUI (`Scripts/Runtime/UI/UIKit.cs`, `Widgets.cs`). Content lives in ScriptableObjects that are generated from `Assets/Aetherweave/Content/default_content.json` by `Scripts/Editor/Setup/ContentGenerator.cs`. The game is at the **working prototype** stage, **version 0.1** (Player Settings > Version, shown on the title screen; git tag `v0.1`): every system exists, and the art is prototype art. Bump the version in `ProjectSettings/ProjectSettings.asset` (`bundleVersion`) and tag releases (`v0.2`, …) as milestones land.

## The owner's rules and preferences (keep these)
- **Every playable character is male.** Non-playable people mentioned in stories (mothers, a grandmother, a ship captain) can be any gender. Only playable heroes, and bosses based on them, must use male pronouns.
- **Each archetype is a class.** Honorable is Guardian (tank), Muscular is Striker (attack), Edgy is Afflictor (poison and paralysis), Cool is Controller (slows), Cute is Support (buffs), Princely is Healer, Suave is Duelist (crit and counter), and Roguish is Specialist (adaptive, and can use any class's weapons). Each class has 3 heroes. A hero's class comes from their personality (`CharacterData.Class`). The `role` field is kept in sync only for compatibility.
- **Healers stay in the game, but no class should be mandatory.** The owner asked for "a strong pick but not a requirement." Balance has to be checked against several team compositions, not one.
- **The UI redesign is on hold** ("put a pin in it"). A design-directions canvas exists in Claude. Don't restyle the UI unless asked.
- **The art is prototype art.** Don't fuss over mismatched styles. Several images have artists' signatures in a corner (Jasper, Ozric, Reyn, Vesper, Thornback Boar, Abyssal Stormdrake, Quetzal and others). The owner should confirm permission before any public release.
- **When the owner sends an image with a hero's name**, replace `Art/Portraits/<id>.png` at full resolution (768×768). The same goes for monsters (`Art/Enemies/<id>.png`). Bosses that borrowed another monster's art (`art`/`tint` keys in the JSON) need those keys removed and a ContentVersion bump.
- **Communication:** the owner likes being asked before large or ambiguous reworks, and likes honest opinions ("is this a good idea?"). Report results with numbers.

## How to work on it without breaking things
- **Check your work before handing it over:** run `Tools/compile_check.sh` and `Tools/sim/test.sh` (see `Tools/README.md`). Nobody has run Unity since several big updates, so these are the only safety net.
- **Content updates are versioned.** `ContentGenerator.ContentVersion` is currently **11**. When the project opens with an older version, Unity offers an update. Update mode rebuilds monsters, stages, stage and event stories, the shop, events, towers, weapons and the dungeon. It **keeps** hero assets, hero stories (episodes) and banners. So:
  - If you change a hero field, hero tap lines or episode text in the JSON, also add an `if (db.contentVersion < N)` patch in `Generate()`. See `MaleTextFixes` and the v6 class migration for examples.
  - If you add new serialized fields to an existing config asset (BattleConfig, GachaConfig), their defaults only apply to new assets. Existing assets keep stored values, so set them in a version-gated block.
  - Bump `ContentVersion` and update the update-dialog text.
- **Save data:** saves are stored as JSON in PlayerPrefs. `Game.Migrate()` upgrades old saves: `SaveData.migrated` is now 6. Gear becomes gold, Awakening Shards become Gold Totems, and weapons a hero's class can't use are unequipped. New fields need safe defaults.
- **Rebalancing:** use `Tools/sim/run.sh`. Tower levels were calibrated with `fit2`, which averages several compositions, and then smoothed by hand. The dungeon was calibrated with `dungeon` across Healer, Guardian and all-out comps.

## Key balance decisions (and why)
- **Ascension:** +1.5% stats per rank, up to +9, +12 or +15 by rarity. This replaced awakening at +8% per level ×6. Duplicates give 10, 20 or 40 Totems.
- **Character pity:** soft pity from summon 40, hard pity at 50, and a 5% base rate for 5★.
- **Weapon banner:** 8% 5★, 25% 4★, hard pity at 40, and the 4★ pity counter is 8.
- **Poison respects DEF.** It used to ignore DEF, which made Afflictors far too strong.
- **Guardians were toned down** to 8% damage reduction, a 10% Bulwark shield and a 12% Guard shield. Enemies now follow a taunt only **55%** of the time. Before this, Guardian teams trivialised the dungeon.
- **Healers:** +30% healing, heals cleanse debuffs, and overheal becomes a shield worth up to 20% of max HP.
- **Specialists:** +12% skill and ultimate power, sturdier stats, and the adaptive heal kicks in below 50% HP.
- **Support's +15 starting energy applies once per team.** It used to stack.
- **Prism Spire's Solar floors are about 15% lower,** because the Solar heroes are Guardians and Supports with little damage.
- **Current results:** in the dungeon, a maxed Healer team clears floor 10 about 96% of the time and a maxed Guardian team about 93%. An all-damage team is the high-risk option at about 38%, and a nearly maxed team about 50%. On the towers, floor 25 needs a nearly maxed or maxed team. Event trials are at levels 36, 41 and 47.

## Known issues and open questions
1. **Untested in Unity** since the title screen, weapons, dungeon and class updates. Expect layout and overflow bugs. **Top priority: a playtest and bug pass.**
2. **Verdant roster gap:** 2 of the 5 Verdant heroes are Healers (Elden, Rowan), so Prism Spire's Verdant-only floors from 15 up need one of them. The owner hasn't decided whether to fix this.
3. **Economy pacing is unchecked:** gem, Fang Crystal and Totem income versus costs (+15 on a 5★ needs 300 Totems). It needs a 30-90 day player simulation.
4. **The simulator plays on Auto with simple targeting,** so real players will likely find content a bit easier than the numbers suggest.
5. **Legacy code** kept for save compatibility: the Armory and gear (`GearItem`, `ShopConfig.armory`, `ShopItemKind.Gear`) and Awakening Shards. It's harmless, but could be cleaned up eventually.
6. **Art notes:** Finn's new art looks feral or Edgy, but he is a Suave Duelist (the owner kept it). Kael's portrait is a waist-up shot on a light background. Shadow Tezca and the four Threadbound bosses use tinted hero portraits.

## Suggested next steps (agreed order)
1. A playtest and bug pass. Ask the owner for screenshots.
2. An economy simulation and reward tuning.
3. The UI redesign (only when the owner asks; directions canvas exists).
4. More content: story chapters, a second event with a new featured hero, and more bond episodes.
5. Polish: battle animation and impact effects, voice lines, more music.
6. Production basics: file or cloud saves, a mobile build target, settings and accessibility.

## Where things are
```
Assets/Aetherweave/
  Content/default_content.json   all default content (heroes, enemies, stages, stories, shop, events, towers, weapons, dungeon)
  Scripts/Runtime/Core           Game (stats, saves, migration), Gacha, Progression (Ascension, Weapons, Relics, Login), DungeonSys, Shop, EventSys, TowerSys, Account
  Scripts/Runtime/Battle         BattleEngine (rules, class passives, statuses), plain C#
  Scripts/Runtime/Data           ScriptableObject types, DataTypes (enums, ClassInfo, ModInfo), BattleConfig, GachaConfig
  Scripts/Runtime/Screens        one file per screen (Title, Home, Summon, Heroes, Team, Battle, Events, Dungeon, Tower, Shop, Account, Interact)
  Scripts/Editor                 ContentGenerator, importer, Labs (Character, Battle, Monster, Shop, Event, Gacha, Story)
Tools/                           stubs, simulators, tests, art and music generators (see Tools/README.md)
```
The repo is `Kylewhitetwin/aetherweave-legends-awaken`, branch `main`.
