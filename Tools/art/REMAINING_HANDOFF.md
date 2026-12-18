# Aetherweave: Legends Awaken — what's still left

Written 18 Dec 2026, after version 0.4 and art packs 1–5. Unity 6 (6000.7.0f1), UGUI, Android, landscape, 1920×1080 layout.
Style: **Sun Temple Relic** (carved sandstone, obsidian tablets, temple gold, jade inlays, red woven banners, turquoise aether only for summoning).

## Already in the game (don't redo)
- **Pack 1, stone and frames:** stone faces, gold rims and jade inlays, the meander strip, temple wall, and the top bar.
- **Pack 2, ornaments and icons:**
  - Ornaments: sun medallion, glyph ring, skill-disc rims (normal and ready), 3★/4★/5★ hero card frames, red banner.
  - Icons: nav (home, campaign, events, summon, heroes, shop, settings), the 5 elements, the 8 classes.
- **Fonts:** Cinzel Bold/Black, Alegreya Sans Regular/Bold/Italic, Alegreya Medium Italic.
- **Pack 3, currency and items:**
  - Currencies: gem, gold, stamina, fang crystal, moonglint, sunfeather.
  - Items: ticket, gold ticket, bronze/silver/gold totems, tonic, honey treat, stamina drink, chest, gold sack, selector.
- **Pack 4, controls and symbols:** stars, hearts, notification dot, close, back, next, plus, check, auto, speed, retreat, skip, hide, advance, toggle on/off, slider thumb, lock, buff, debuff.
- **Pack 5, screen mockups:** saved as references in `Tools/art/painted_source/mockups-extra/`. **Not built yet** (see Part B).

---

## Part A — Art still needed (for the image generator)

Same rules as the earlier packs:
- 256×256 transparent PNG, centred, at least 10 px clear margin.
- Painted Sun Temple style, lit from the top left.
- No text in the image.
- Each icon must read at 40 px.
- Keep the exact file name. The game swaps by name.

### A1. Menu and shop tab icons (still the old prototype art)
| File | What it shows |
|---|---|
| `menu_background.png` | Home "Backdrop" button: a small framed landscape painting |
| `menu_login.png` | Home "Login" button: a stone calendar tablet with a sun |
| `menu_mail.png` | **New:** Home "Mail" button: a sealed envelope with a red wax sun seal (today it's drawn in code) |
| `menu_daily.png` | Daily: a sunrise over a stepped pyramid |
| `ui_ev_story.png` | Event "Story" tab: an open book with a gold sun bookmark |
| `ui_ev_store.png` | Event "Store" tab: a market stall with a woven awning |
| `ui_ev_minigame.png` | Event "Minigame" tab: a carved stone game board with tokens |
| `ui_shop_deals.png` | Shop "Daily Deals": a gold sun tag with a ribbon |
| `ui_shop_summoning.png` | Shop "Summoning": a turquoise aether orb on a stand |
| `ui_shop_totems.png` | Shop "Totem Hall": a small carved totem |
| `ui_shop_supplies.png` | Shop "Supplies": a woven basket of potions |
| `ui_shop_exchange.png` | Shop "Exchange": two coins with circling arrows |
| `ui_shop_armory.png` | Shop "Armory": crossed spear and obsidian blade |
| `ui_pointer.png` | Tutorial pointer: a gold hand or claw pointing down-left |

### A2. Battle status icons (shown at about 28 px on fighters)
| File | Meaning |
|---|---|
| `ui_st_taunt.png` | Taunt: a shouting jaguar mask |
| `ui_st_guard.png` | Guard: a round shield |
| `ui_st_enraged.png` | Enraged: a red flame face |
| `ui_st_poison.png` | Poison: a green drip on a thorn |
| `ui_st_paralyze.png` | Paralyze: a yellow lightning bolt |
| `ui_st_counter.png` | Counter: crossed blades with a return arrow |
| `ui_st_atk.png` / `ui_st_def.png` / `ui_st_spd.png` / `ui_st_hp.png` | Attack (claw), Defence (shield), Speed (feathered wing), HP (heart). These show beside the buff and debuff arrows. |

### A3. Items still in the old style
| File | What it is |
|---|---|
| `item_totem_hero.png` | A hero's own totem: a small jade totem with a blank face plate |
| `item_scroll.png` | Skill Scroll: a rolled bark scroll tied with red cord |
| `item_tome.png` | Elder Tome: a thick book with a gold sun clasp |
| `item_shard.png` | Shard: a turquoise crystal shard |
| `item_tickets.png` *(optional)* | A fan of three tickets (now reuses the gold ticket) |
| Relic set `item_charm`, `item_locket`, `item_lantern`, `item_claw`, `item_fang` | Relics: a bone charm, a gold locket, a stone lantern, a carved claw, a fang necklace |
| Weapon-class set `item_axe`, `item_blade`, `item_bow`, `item_staff` | Generic weapon pictures |

*The 40 weapon pictures in `Art/Weapons/` already have their own art. Only redo them if you want them to match the new style.*

### A4. New pieces the screen mockups use
| File | Size | What it shows |
|---|---|---|
| `mail_seal.png` | 256 | A red rosette with a gold sun centre, used for each letter in the mail list |
| `result_banner.png` | 1024×320 | The "VICTORY" plaque: a red ribbon scroll with a gold sun crest and **no text** (the game writes the word) |
| `result_star_on.png` / `result_star_off.png` | 256 | Big carved stars for a stage rating (only if the owner wants star ratings, see B5) |
| `reward_ring.png` | 256 | A gold ring with jade studs that frames each reward on the results screen |
| `event_frame.png` | 1024×640 | A frame for the featured event art, with a stepped gold border and a red tassel at the top right |
| `asc_orb_on.png` / `asc_orb_off.png` | 128 | Ascension rank pips: a lit gold sun disc, and a dark bronze one |
| `pedestal.png` | 512×128 | The glowing turquoise stone disc under each hero on Build Team |
| `stat_hp.png`, `stat_atk.png`, `stat_def.png`, `stat_spd.png` | 128 | Small icons for the Base Stats list: heart, crossed blades, shield, wing |

---

## Part B — Screen work (for Claude, in Unity)
Owner rules:
- Presentation only. Don't change gameplay, the economy, saves or rates.
- Bind real data. The numbers in the mockups are examples only.
- Campaign is reference only.
- Don't merge without the owner's OK, except on `ui-phone`, which the owner asked to keep merged into main.

Each screen below says what it needs and anything that would be a **new feature**. New features need the owner's yes first.

**B1. Events hub** (`events.jpg`, `Screens/EventScreens.cs → EventsScreen`)
- A large featured-event card on the left:
  - the event's key art, title and blurb;
  - an "Ends in" timer from the real end date;
  - a red Enter button.
- Smaller cards for towers and dungeons below it. Show "Locked" or "Starts in" where that applies.
- On the right: an Event Store card showing the event currency and a teal Shop button.
- **New feature, needs a yes:**
  - The "Daily Missions" panel. There's no daily-mission system yet, and the Weaver's Path is a different thing.
  - The event token progress bar and "Chapter 3 of 5". Only show these if the event data already tracks them.

**B2. Mail and 7-day login** (`mail-login.jpg`, `UI/MailUI.cs` and the login popup in `HomeScreen`)
- Mail as a parchment list on the left:
  - each letter gets a seal icon, a title, one line of text, how long ago it arrived, and a reward chip;
  - a red dot marks unread letters.
- A reading pane in the middle with a teal Claim button, plus "N unread" and a gold Claim All button.
- Login as a 7-day grid:
  - days 1–6 as small framed tiles, with a check on days already claimed and a glow on today;
  - day 7 as a large "Grand Reward" tile;
  - a teal Claim button.
- Show the real rewards (gems and Fang Crystals today). Don't copy the mockup's rewards.

**B3. Build Team** (`build-team.jpg`, `Screens/HeroScreens.cs → TeamScreen`)
- The five team slots as big painted cards standing on glowing pedestals.
- A Team Power panel on the right with the real power number.
- Element coverage: five element icons, each with a small bar.
- A count of each class in the team.
- A red Save Team button. Check first: if the team already saves on every change, use this button for presets instead.
- The roster below, with element filter chips (round icons) and class chips. The compact filter bar from 0.4 already does the icon-only part.

**B4. Interact / Bond** (`interact-bond.jpg`, `Screens/InteractScreens.cs`)
- The hero's art large over the backdrop, with a speech bubble.
- A nameplate at the bottom with the element, name, bond hearts and the bond level.
- A Stories list on the right:
  - a check on read stories;
  - a "NEW" ribbon on unread ones;
  - a lock with the bond level needed on locked ones.
- **New feature, needs a yes:** the "Gifts" panel and the Give Gift button. Today nothing lets you give items for bond.

**B5. Stage results** (`stage-results.jpg`, the `BattleScreen` end-of-battle popups)
- Replace the popup with a full results layer:
  - the Victory ribbon banner, with the stage name below it;
  - "Party EXP": the five hero portraits, each with an EXP bar and level;
  - "Rewards": each reward in a gold ring, with its amount and name;
  - three buttons: Home, Retry, and a red Next.
- **Needs a yes:** the 3-star stage rating. The game doesn't rate stages today, so either leave it out or add it as a feature.
- Defeat gets the same layout with a dimmer banner.

**B6. Hero detail, Ascend and Skills tabs** (`hero-ascend-skills.jpg`, `HeroDetailScreen`)
- Ascend:
  - a row of rank pips (+0 to +max, lit and unlit);
  - "Each rank: +1.5% stats";
  - cost boxes showing the **real** cost. The game uses totems and gold, not the mockup's "Ascension Stone";
  - a large jade Ascend button;
  - a "Next rank" line.
- A Skills column with a round icon for each skill, a "Lv" plaque, the description and a progress bar.
- A Base Stats box with HP, ATK, DEF and SPD icons.
- The portrait's nameplate: name, stars, element and class.

---

## Part C — Not yet checked in Play Mode
- Battle screen after the 0.4 art:
  - painted skill rims and the Ultimate "ready" glow;
  - the speed and retreat icons;
  - the status icons.
- Settings: the painted toggles and slider thumb.
- The shop event store, the Summon results, the Forge.
- The phone layout on a real phone, after the bigger top bar and buttons: check nothing runs off the edge on a narrow screen.

## Part D — Housekeeping for the owner
- **Release tags:** Claude's sessions can't push tags. Make tags **0.3** and **0.4** on GitHub: Releases → Draft a new release → new tag on `main`.
- **Unused font:** `Assets/Aetherweave/Resources/Fonts/Cinzel.ttf` is no longer used and can be deleted in Unity.
- **Re-importing art:** a future art pack goes in with
  `python3 Tools/art/import_painted_ui.py <unzipped pack folder>`.
  The importer handles parts 1–4. New file names need a line added to it.
