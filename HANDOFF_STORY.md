# Handoff: story pass, Chapters IX to XI (28 Dec 2026)

For the next chat. Read this first, then the top of `HANDOFF.md`. Kyle is on his phone: short replies, plain words.

## Your job
You are Kyle's game tester and developer for **Sunweaver: Threads of Dawn**. Finish the story continuity and pacing pass: **Chapter IX (from 9-4), then X, then XI**. Then **tell Kyle that Act 1 is finished**, and write a handoff for **battle balancing**, which gets its own chat.

## Where it stands
- Content **v349**. Chapters I to XI are done; Chapters I to X (v347) are on Kyle's PC. All tests pass. `CampaignVersion` 14.
- **Chapter XI is in the game (29 Dec, content v349). Act 1 is finished as a story.** See the top of `HANDOFF.md`. Waiting on Kyle: a look in Unity, and join lines for Garrick, Nsaku, Ari, Ishan and Bartholomew.
- Not seen in Unity by Kyle yet: he runs **Aetherweave > Setup > Apply Content Update**.
- Muse: Chapter IX and X pictures are in. One fix is waiting: the small lantern on the left wall of `bg_wind_plaza`.

## Chapter XI: 30 missions, in the game (29 Dec)
1 The Warning, 2 The War Council, 3 The Timber Yard, 4 Aldent's Answer, 5 The Water Jar, 6 White Warrior, 7 Night on the Walls, 8 The Window, 9 Vesper, 10 The Split, 11 War Canoes, 12 Aurelian, 13 Don't Look Round, 14 Caelum, 15 The Heavy End, 16 The Aqueduct, 17 Thirst, 18 The Fever, 19 The Spring Run, 20 The Short Way, 21 Elden, 22 The Hill Road, 23 Durgan, 24 The Last Bridge, 25 The Last Night, 26 Carrasco, 27 The Sunstone, 28 Aldent, 29 The Burning City, 30 The Exile.
- Each bound hero has one rival: Bartholomew and Tochin, Vesper and Tezca, Aurelian and Xico, Caelum and Tlachi, Elden and Tavi, Durgan and Bram. Mazātl's fight is the fever and the thirst.
- Muse's list: `MUSE_CH11_BACKGROUNDS.md`.

## How Kyle works
- Show scene text with SendUserMessage, then one card with ready options, recommended first. **One mission at a time (Kyle, 28 Dec).** Say what a new player needs to know, and check `Tools/story/repeats.py`. **He approves every new line and every big change first.**
- "Needs more" or "I want to change something" with no detail: ask what, with a multi-select card.
- If he does not answer something, use the recommended option and tell him.
- **Narration (Kyle, 28 Dec):** the characters talk through the action; the narrator keeps the moments when nobody can speak. Aim for about 40% (`Tools/story/talk.py 9 10`). Done: 9-2, 9-3, 9-7, 9-8, 10-2, 10-4, 10-5, 10-7 to 10-11. Still about 60%: 9-1, 9-5, 9-9, 9-10, 10-12, 10-13. A hero who is new to somebody can ask, so the others explain.
- **Plain sentences**, no clever comparisons where a plain line will do. Watch for "he looks at", "nobody says" and "it goes quiet".
- In every scene: where they are, where they are going, and why. Clear, interesting, no filler. He likes long scenes and kept Chapter VIII's long ones.
- Check each mission's background. Use one the game has and tell him, or a stand-in, and put it on Muse's list. **Art always wins over words** (Aurelian: gold crown, green eyes. Aldent: black and red, gold-tipped horns).
- Heroes join as level 1 rewards with a line of their own and a wall print.
- History checks only when he asks.
- End of a chapter: **print the whole chapter with `readch.py` and really read every line as a new player**, then Muse zip and brief, push, copy to the PC, then the next chapter's plan (mission table, who joins).

## World rules
- Birds are people and **cannot fly**.
- The natives have no wheels, engines, lanterns, glass or horses. Torches; bark-paper books.
- Women do not fight in the story (his rule).
- Mazātl is a he. The stone is the **Sunstone**, never "Sunwheel".
- The Sunstone was cut from the sun and given by the gods; nobody knows why. The law came from abused power and from grief.
- Characters stay on stage; they leave only when the story says so.
- Open question, no answer yet: does breaking chains cost the Weaver something?

## Chapter X, already decided
- Kanek spends his favour in his confession (10-1): "I'm using my favour. Hear me to the end."
- Heroes still to join in X and XI: Garrick, Hildergrant, Nsaku, Acoatl, Lucien, Noct, Ishan. Ask at each chapter. Suamo is not an Act 1 join.

## Art waiting on Muse
- Chapters II, IV, V, VI and VII backgrounds. Chapter VIII is in.
- Chapter IX list so far: cloud forest in mist; burned river village on stilts; flooded forest; floating city on a black lake; sacred lagoon with one dead white tree. Not sent yet.
- The `cg_` story pictures are not painted yet.

## Tools
`Tools/story/kit/` holds the helpers from the last chat. They expect the repo at `/home/claude/repo` and themselves in `/tmp`: clone there, then `cp Tools/story/kit/* /tmp/`.
- `st.py`: start each edit script with `exec(open('/tmp/st.py').read())`; finish with `save(version, why, player_note, handoff_bullet, [stage ids])`. It writes the content, the chapter script, `ContentVersion` and `HANDOFF.md`. The version must be exactly one higher.
- `chk.sh "message"`: compiles, runs the tests, commits only if ALL PASS. It writes "(owner, 28 Dec)" into the message; change the date.
- `readch.py 9`: prints a chapter to read.
- `cutter.py`: `cutchapter(...)` renumbers a chapter. A cut also moves ids in LodgeInviteScenes, HearthPairScenes, CampaignCityMap, BattleStageHalls/Places, `loans.py`, `pictures.py` and the test counts (now: fights 98, offers 88, seen 98, sh 15).
- `push.sh`: pushes to `main` and `ui-phone`, only if nobody else has pushed; otherwise it prints REMOTE MOVED. Then merge by meaning, never overwrite.

## Copying to the PC
Folder `C:\Users\Kylew\Desktop\Aetherweave`. Stage the PC's files, **compare them with the last pushed commit first** (another chat may have unsaved work there), then commit with `expectedMtimeMs`. Only Assets, HANDOFF and MUSE files are kept in step.

## Never
- Never commit the `Private` folder, Balam's battle art, commercial music or the sound bundle. The repo is public: no Act 2 story text in it.
- Edit the 1.0 release plan doc only when Kyle says so.

## For the balancing handoff later
- Chapter V has only 5 fights in 11 missions. Fewer fights in most chapters means less EXP.
- Fights were fitted without borrowed heroes, so trial fighters make them easier.
- Parked by Kyle: summoning rules, catch-up for level 1 heroes. After that: towers, events, UI polish.
