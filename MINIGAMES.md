# Minigames: handoff (1 Jan 2027)

For the agent who takes over the minigames of *Sunweaver: Threads of Dawn* (Unity 6000.7.0f1). Kyle owns the game. Read this first, then the Fishing, Minigame lab and Ball Court entries in `HANDOFF.md`.

## Where things stand

| | State |
|---|---|
| Ball Court | In `main`, played and liked |
| Fishing | Built on branch **`hearth-fishing`**. Mockup liked ("good for a prototype, I'm digging it"). Canals seen by day in Unity 1 Jan: cast, bite, fight, snap. Four fixes after (words box, mouth at the float, pole end, "On your own" button): box, pole and button seen; the mouth at the float **not yet seen**, nor are a landed fish, the book, gifts, lake, seaside |
| Minigame lab | Same branch. Opens and plays fishing in Unity (1 Jan, no errors); dials and the other games not tried |
| Event games (Feather Catch, Scales, Fast Water) | In `main`; in the lab they only have Play |

Compile check and all sim tests pass on the branch, which includes `main` as of `cd9bd1c` (another session's battle screen work). Kyle's PC already has the fishing and lab files. Nothing has been tried on a phone, and nobody has judged the sounds.

## Kyle's rules

- He approves every new line of text and every big change. Changes he didn't ask for stay out. Suggest, then wait for his yes.
- For a new game: ideas first, then a playable mockup, then Unity.
- **Never a daily chore.** No minigame goes on the Today panel without his say. (Town stories replaced daily favours because those felt like chores.)
- Real fish of Mexico and Central America; things must fit the period. No sharks to catch: Xook is one.
- Never commit the `Private` folder, Huemac's battle art, commercial music or the sound bundle. The repo is public. Hero ids never change.
- Never overwrite another session's unsaved work on his PC.
- Plain, short replies. He is often on his phone.

## Fishing

- **Way in:** "Go fishing" at the Fishers' Dock, the Reed Shallows and the Racing Reach.
- **Places (his order):** canals, then lake, then seaside. 70% rule, rounded up: 6 of 8 canal fish open the lake, 12 of the 16 freshwater fish open the seaside. "Ask Xook" shows progress.
- **Play:** drag and let go to cast, tap when the float goes under, hold to reel, let go while it fights.
- **Friends:** Xook (`finn`) scares off small fish, Ari dives once a visit, Pizo marks rare ones, Kanek (`marrek`) has a stronger line.
- **28 fish**, all real but the Golden Charal. Legends: Grandfather Gar, Old Grouper.
- **Code:** `Core/Fishing.cs` (fish, places, book, gifts; `FishingTrip` has the rules, no Unity objects, seeded), `Core/FishingSounds.cs`, `Screens/FishingScreen.cs`. Save: `fish`, `fishSpot`, `fishPal`, `fishDay`, `fishGave`, `fishGaveDay`.
- **Chosen by Claude, Kyle was told and hasn't answered:** +20 bond for the day's first catch; kept fish are gifts for three heroes a day, one each (20 to 150 bond by rarity); strain builds over 0.35 s when a fish starts to fight (the mockup jumped).

## The minigame lab

Settings > Testing > "Minigame lab", Test mode only. `Core/GameLab.cs`, `Screens/GameLabScreen.cs`.

- Dials: 50 is the game as it is, 100 twice, 0 half (Rare fish is squared). Kyle will paste numbers such as "Fishing: Fight 40, Time to tap 60". Multiply the constant by `GameLab.Times(number / 100)` to make it permanent; the dial then goes back to 50.
- Nothing played from the lab is kept. **A new minigame must:** add an `Entry` in `GameLabScreen`, check `GameLab.On` wherever it saves or pays, and add its screen to `IsGame` in `GameLab`.

## Next, in order

1. See fishing and the lab in Unity. Look for overlaps, the size of the shadows, the pole and line, Xook's place on the pier, night, the fish book and the gift list.
2. Ask how reeling feels and apply his numbers.
3. Merge `hearth-fishing` to `main` **only when he says so**.
4. Muse's fish and seaside (below).
5. Return to the list of ideas, as he asked.

**Waiting for his answer:** a short scene the first time Xook takes you to the sea (his lines need approval); a gift for your shelf for each full page of the fish book; a fish dish in the Kitchens.

## The other ideas (offered 1 Jan, Liar's Beans chosen, the rest not)

Kyle asked for ideas, picked fishing, and said "return to the minigames list after". He may have more of his own: ask.

| Idea | Where and who | How it plays | Feel |
|---|---|---|---|
| **Liar's Beans** (Kyle picked it 1 Jan; built, see below) | The Tavern: Nsaku, Kanek, Mapach | Everybody hides some beans. Take turns guessing the total, each guess higher, or call a bluff. Each hero has a tell you learn over time, so it gets better the more heroes you know. | Clever, sociable |
| **Drum Circle** | Festival Steps: Cuica or Lumen | Beats roll in; tap the left or right drum. Play well and the crowd and dancers join, so the music builds as you go. | Lively, rhythm |
| **Turkey Roundup** (built, see below) | The Palace: Tochin | The turkeys are loose again. Swipe to herd them into the pen while Captain leads them astray. About a minute. | Silly, quick |
| **Hildergrant's Cups** (built as Follow the Bean, see below) | His parlour | He hides a bean under one of three cups and shuffles, faster each time. Sometimes he cheats: catch him at it and you win double. | Sneaky |
| **Nilo's Mural** | The Dawn Mural | Fill in a picture a little at a time with matching colours. A finished picture could hang in Your Room. | Calm |

**Liar's Beans (built 1 Jan, same branch).** Kyle on the mockup: needs clarity and a better UI, he noticed no habits, lines ok; then "put it in the game and tweak it in the lab". In the lab, and "Liar's Beans" at the Tavern (with two of Nsaku, Kanek, Mapach). `Core/LiarsBeans.cs` (players, habits, lines, notes; `BeanGame` has the rules, seeded), `Screens/LiarsBeansScreen.cs`. Save: `beans`, `beansTaught`.
- Everybody hides 0 to 3; say how many at least, each higher, or Liar; whoever was right gets a point, first to 3. +10 bond with each of them for the day's first finished game, won or lost (Kyle: "sure" to a small bonus like the Ball Court's; the 10 is Claude's pick). Not on the Today panel.
- Habits show 90% of the time with 0 or 1 under his cup, 5% otherwise: Nsaku laughs and bounces, Kanek's smile goes and he leans back, Mapach blushes and turns away. Otherwise one calm face. The wait is the same either way, or it would give them away. After a habit is seen twice, a "!" by his name; tap the face for the notes. Nobody tells the player the habits beforehand: don't spoil them to Kyle.
- Seen in Unity 1 Jan (lab, 16:9): hiding, guesses, a habit, the count, the sheets. Not yet seen: a whole game to the end, the notes once a habit is noticed, the Tavern button, a phone.
- Dials: Habits, Time to look, Bluffing, Speed. Tests: 39% of games won knowing the habits, 22% not.
- Cup, bean, table (`Resources/Hearth/Beans`) are stand-ins from `Tools/art/beans/stand_ins.py`. Hands over the cups would need Muse.
- The old mockup: `Tools/art/beans/mockup.html`, https://claude.ai/artifact/SRrnMaAWQoYPPwAdRxjKya.

**Turkey Roundup (built 1 Jan, same branch; Kyle: "lets try turkey roundup").** In the lab, and "Turkey Roundup" at the Palace when you have Tochin. `Core/TurkeyRoundup.cs` (rounds, best times; `RoundupGame` has the rules, in metres, seeded), `Core/TurkeySounds.cs`, `Screens/TurkeyRoundupScreen.cs`. Save: `turkeys`. Kyle has played it in Unity (1 Jan) and is happy with the difficulty: "That's fine. It's just a fun little minigame." Don't make it harder.
- Hold and drag: the turkeys run from your finger. Five rounds (5, 7, 9, 12, 15 turkeys and Captain; 60 to 75 s), each opens the next. Captain calls them about, lets two out if left alone at the gate, and goes in last. Tochin chases the nearest, and now and then trips and scatters them.
- Dials: Turkey speed, Your reach, Captain's mischief, Time. Kyle, 1 Jan: herding "a little tough", the gate "has a hard time opening": now the gate opens for any turkey within 2.8 m (calm too) and stays 1.2 s, is wider, never blocks one that may go in; your reach is 3 m, they are slower, keep together, and Captain and Tochin meddle less. Real hands are clumsier than the test's ordinary one: tune against its clumsy one. Tochin alone never.
- +30 bond with Tochin for the day's first cleared round, and his lines: both approved by Kyle, 1 Jan. The panels' words he was not asked about one by one.
- Art (`Resources/Hearth/Turkeys`: turkey, captain, leg, feather, post) are stand-ins from `Tools/art/turkeys/stand_ins.py`; Muse's should face right, legs apart from the body. Tochin is his battle chibi.

**Follow the Bean (built 1 Jan, same branch; was Hildergrant's Cups).** Kyle: faster and harder ones with other characters, Hildergrant last and hardest; nobody who is in Liar's Beans (his words about Mapach, then yes to swapping Nsaku and Kanek); these five are in no other minigame. At the Tavern, Hildergrant's Parlour when he's in, and the lab. `Core/FollowTheBean.cs` (`Dealer`s, lines, whom you beat; `CupsGame` has the rules, seeded), `Screens/FollowTheBeanScreen.cs`. Save: `cups`, `cupsDay`. Seen in Unity 1 Jan (lab, 16:9): the ladder, Renzo, Acoatl's double swaps, Breno stealing and being caught, Hildergrant's parlour. Not yet seen: a game to its end, Kesh, a whole Hildergrant game, the bean jumping cups, the Tavern and parlour buttons, a phone.
- Ladder: Renzo (slow), Kesh (begins a swap and goes back), Acoatl (four cups, two pairs at once), Breno (steals the bean), Hildergrant (all of it, fastest, and the bean can jump between cups). Beating one opens the next. Five points win, three misses lose; "You cheated!" when he has it is worth two, wrong it's a miss. Points only, never gems. +30 bond with whoever shuffled for the day's first game.
- Dials: Speed, Swaps, Cheating, How clearly it shows. What the characters say is approved (Kyle, 2 Jan). Uses Liar's Beans' cup, bean and table.

**Drum Circle (built 1 Jan, same branch).** "He drums, you answer", approved by Kyle with these five: Ming (`toma`), Lumen, Bram, Noct, Cuica last; none is in another minigame. At the Festival Steps (place `steps`) and in the lab. `Core/DrumCircle.cs` (`Leader`s, lines, songs finished; `DrumGame` has the rules, seeded), `Core/DrumSounds.cs` (every sound is made in code), `Screens/DrumCircleScreen.cs`; `UI/LadderCards.cs` is the card ladder it shares with Follow the Bean. Save: `songs`, `songDay`.
- Left deep drum, right high drum, rattle in the middle, both at once for two-coloured beats. Eight beats finish a song, three misses end it; after a miss the same beat comes again. Each right beat brings in another of your heroes, more torchlight and another layer of music; a miss sends one off. +30 bond for the day's first song.
- Timed from your own hit to the next, so a phone that plays sound late does no harm. PC keys: left, right, down (rattle), up (both).
- Before the story reaches Act 2 nobody dances as his grown-up form, not even in test mode; his young self comes instead (Kyle, 1 Jan; `DrumCircle.Dancers`, which goes by `CharacterData.adult` and `Hearth.Act2`).
- Dials: Speed, Easy timing, Length, Band loudness. What the characters say is approved (Kyle, 2 Jan); the short instructions and button words he was not asked about.
- Drums (`Resources/Hearth/Drums`) are stand-ins from `Tools/art/drums/stand_ins.py`. Seen in Unity 1 Jan (lab, 16:9): the ladder and a whole song with Ming, with a miss and the ending. Not yet seen: the other four, both drums at once, the Festival Steps button, a phone. Nobody has listened to the sounds yet.

**Nilo's Mural (built 1 Jan, same branch).** The calm one, approved by Kyle with these six pictures: a marigold, the blue dragonfly, a proud turkey, the ball court ring and its shadow, his teacher's market gate, the sunrise with eleven yellows. At the Dawn Mural (place `mural`, when you have Nilo) and in the lab. `Core/NilosMural.cs` (pictures, lines, what is painted; `MuralPaint` has the patches and the running paint), `Core/MuralSounds.cs`, `Screens/MuralScreen.cs`. Save: `murals`, `muralDay`, `muralShown`.
- Colour by Maya numbers: pick a pot, tap or brush across its patches, which glow faintly. No clock, no score, a wrong patch just doesn't take. It stays as you left it. Finishing one opens the next; +30 bond with Nilo for the day's first finished picture. PC keys 1 to 9 pick a pot.
- **Each picture hides one small thing. Nobody in the game says so, and don't tell Kyle where unless he asks** (`# hidden` in the drawing script).
- A finished picture leans on the wall under the window in Your Room (the walls already have hangings); tap it there to change it.
- Dials: Paint speed, Your reach, Number size. (Patch size was promised as a dial, but the patches are part of the drawings.) What the characters say is approved (Kyle, 2 Jan); the short instructions and button words he was not asked about.
- Pictures are stand-ins from `Tools/art/mural/stand_ins.py`, pots and numbers from `pots.py`. Muse can paint over `<id>_art` as long as the outlines stay; `<id>_map` says which pixel belongs to which patch. They are `.bytes` files so the game can read their pixels.
- Seen in Unity 1 Jan (lab, 16:9): the wall of six, the marigold from start to end, a wrong patch, the start of the sunrise with its 14 pots. Not yet seen: the other four being painted, the Dawn Mural button, the picture in Your Room, a phone. Nobody has listened to the sounds.

**Thirsty Garden (built 1 Jan, same branch).** Mazatl's (`rowan`) moving puzzle; Kyle liked two ideas and said yes to both in one. In his Herb Garden (place `herbs`, when you have him) and in the lab. Ten gardens, each in two halves: slide the channel tiles until every bed has its water, which fills the pond; then hop him over the lily pads with every herb. `Core/GardenPuzzles.cs` (the rules and solvers, no Unity: `Channels`, `Pond`, `Garden`), `Core/ThirstyGarden.cs` (his lines, what is done), `Core/GardenSounds.cs`, `Screens/GardenScreen.cs`. Save: `gardens`, `gardenDay`.
- New things come one at a time: grey stones that don't move and leaves that hold twice (4), a cactus that must stay dry and leaves that drift (7), a cool and a warm spring that mustn't mix (8), all of it on 5 by 5 (10). He can hop over one empty place.
- No clock, no losing: undo, start over, and "Ask Mazatl" shows one move. If he is stranded he splashes in and the pond starts again; the channels stay done. +30 bond with him for the day's first finished garden.
- The gardens are in `Resources/Hearth/Garden/gardens.txt`, made and solved by `Tools/garden/make.cs` (ten minutes); a test plays all ten.
- PC: arrow keys slide and hop. Dials: Slide speed, Water speed, Hop speed. What the characters say is approved (Kyle, 2 Jan); the short instructions and button words he was not asked about. He is his young self until Act 2 and grown up from then on, like Tochin in Turkey Roundup (Kyle, 2 Jan; `Core/GameFigure.cs`). **But in Act 2 the city map is closed (`HearthCity.On`), so none of the city's games can be reached there, only from the lab. Kyle, 2 Jan: leave it so for now** (the other choices were bringing some to the camp, or playing them as memories).
- Pictures are stand-ins from `Tools/art/garden/stand_ins.py`.
- Seen in Unity 2 Jan (lab, 16:9): gardens 1 and 8 from start to end, drifting leaves, the splash, hints, grown-up Mazatl and Tochin. Nobody has listened to the sounds; not tried on a phone.

**On the city map (Kyle, 2 Jan: "put all of these into the hearth city map with icons. This is how you access them").** `Core/HearthGames.cs` lists the eight with their badge (`Resources/UI/City/game_<id>.png`, from `Tools/art/mapgames/icons.py`) and where it stands; `CampaignMapHearth.MakeGamePin` draws them. Square badges beside the round place pins; a tap opens the game at once. A badge shows only when you have the heroes the game needs. Fishing has one, at the Fishers' Dock. The buttons inside the places are still there. **A new minigame adds a line there and a badge.** Seen in Unity 2 Jan.

Meant for all of them: played because they're fun, with at most a small bond bonus for the day's first game. The game already has canoe racing and patolli. The old 3D city's dice at the Tavern aren't in the new Hearth.

## Art from Muse

Brief: `Tools/art/fishing/muse-brief.md` (one seaside painting, seven sheets of four fish). Kyle gets credits on 2 Jan.

- Cut each sheet into `Resources/Hearth/Fish/<id>.png`: cropped tight, head to the right, about 512 wide. Ids are in `Core/Fishing.cs`.
- Painting: `Resources/Hearth/bg_seaside.jpg`, and `bg_seaside_dusk.jpg` if there is one. If there is no dusk painting, remove the stand-in, change its times to `AtDay` in `HearthPlaces`, and lower the painting count in the Hearth test.
- Same names, no other code changes. Stand-ins came from `Tools/art/fishing/stand_ins.py`; the mockup is `mockup.html` beside it (online: https://claude.ai/artifact/4Fcr3h9G7UA3gFeXYUAkpe).

## Working method

- Repo `kylewhitetwin/aetherweave-legends-awaken`. Before every push: `bash Tools/compile_check.sh` ("OK: all scripts compile") and `bash Tools/sim/test.sh` ("ALL PASS"). Put tests in `Tools/sim/test_body.cs`; local names there must be unique in the whole method. Buttons are at least 100 units tall (the phone check).
- His PC folder `C:\Users\Kylew\Desktop\Aetherweave` is not a git repo. To update it: stage the files you will change, compare each with the version you started from, then write with the modified time as a guard. Only `Assets` goes there. If a file differs, stop and ask.
- Screen control needs his card each time, and another session may be using the PC. He declined it on 1 Jan; he was told he can ask for it.
- Heroes' ids and names differ: `finn` Xook, `marrek` Kanek, `pip` Tochin, `griff` Nsaku.

## Not part of this job

The rest of the Hearth stays with its own chat: Town stories, Your Room, the birthday party, and Muse's party props and town gifts. Files shared with it: `HearthCity.cs`, `CityPlaceScreen.cs`, `SaveData.cs`, `GameRoot.cs`. Pull first and keep edits there small.

## The look (from 2 Jan)

Kyle found the minigames' pictures too simple. Muse paints the objects (`Tools/art/muse/muse-brief-minigames.md`, one list for all games; fishing has its own in `Tools/art/fishing/muse-brief.md`); the life around them is code.
- `UI/Fx.cs`: small things that fly, drift and fade (dust, sparks, petals, straw, drops, rings), for every minigame. Pictures in `Resources/Hearth/Fx`, from `Tools/art/fx/make.py` (flame from `Tools/art/drums/extras.py`). One `Fx` to a layer, `Tick` every frame. Nothing with reduced motion, half with the battery saver.
- Done: Turkey Roundup, Drum Circle, Thirsty Garden (channels, water, shore and fish from `Tools/art/garden/carved.py`; run it after `stand_ins.py`, whose grooves and water it replaces), Liar's Beans and Follow the Bean (`Tools/art/beans/cups.py`: a cup for each player, `cup_<card id>`; `wood.py` weaves the cloth onto the table; `UI/BeanTable.cs`: cups and the burning lamp), Nilo's Mural (`Tools/art/mural/fresco.py` makes wall paintings of the flat pictures: run it once after `stand_ins.py`; `tools.py`: pots, brush, scaffold; wet paint is the same flow sent three times, `MuralPaint.Again`). Fishing (`Tools/art/fishing/fish.py <id>`: all 28 fish; `float.py`: float and the light behind a catch; `seaside.py`: the seaside by day and dusk, clouds from our own lake painting; `FishingScreen.Live`: glints, fireflies, foam, the leap when a fish starts to fight; `Landed`: the catch flies up, then `Card`; in Test mode "Test: catch" puts a fish on the hook, and a second tap lands it). The Ball Court (`Tools/art/court/make.py`: the ball rolling in 24 pictures, rubber and gold, the townsfolk, the vines in front of them, the two carved buttons, the light on the timing bar; `UI/CourtLife.cs`: the crowd on both walls and the four fires, only over `bg_ballcourt`; only townsfolk, never the cast, so nobody is given away). That was the last one in Kyle's list.
- When Muse's `garden_pond.jpg` comes it has its own banks: leave out the bank and shore pictures in `GardenScreen.Cross` then.
- Not yet seen in Unity: Drum Circle's full circle and winning petals, Turkey Roundup's win and Captain's gobble, a wet cactus, the end of Follow the Bean, its dealers after Renzo.
- Liar's Beans: whoever isn't in the argument reacts to his friends (Kyle, 2 Jan): `friendWins` and `friendLoses` in `LiarsBeans.Table`, faces and movement only, after the cups are up. First to who lost, then to who won.
