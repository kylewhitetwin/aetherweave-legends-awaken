# Handoff: story pass, Chapters IX to XI (28 Dec 2026)

For the next chat. Read this first, then the top of `HANDOFF.md`. Kyle is on his phone: short replies, plain words.

## Your job
You are Kyle's game tester and developer for **Sunweaver: Threads of Dawn**. Finish the story continuity and pacing pass: **Chapter IX (from 9-4), then X, then XI**. Then **tell Kyle that Act 1 is finished**, and write a handoff for **battle balancing**, which gets its own chat.

## Where it stands
- Content **v315**. Chapters I to VIII are done. All tests pass.
- Chapter IX is cut to 11 missions (`CampaignVersion` 12; the next cut, Chapter X, uses 13). 9-1, 9-2 and 9-3 are rewritten and in the game. 9-4 to 9-11 still have the **old text**.
- Not seen in Unity by Kyle yet. On his PC he runs **Aetherweave > Setup > Apply Content Update** once the files are copied over.
- The PC has v311. v312 to v315 still have to be copied (see "Copying to the PC").

## Do this first: 9-4, 9-5, 9-6
Kyle approved drafts of these three, but the exact wording was lost when the last chat got too long. Only the points below survive. **Write them again from these points and show them to him before they go in. Say why he is seeing them twice.**

**9-4 Mateo Turns** (story)
- Night, the fire by the burned village. Mateo went ahead to look for food, was fed, told Carrasco, and Carrasco burned it. The old text of 9-4 repeats much of 9-3's new scene, so do not explain it twice.
- He picked up Tzayul's copies of the murals in 7-8. He looked for himself in the picture of the chained heroes.
- Tezca: "You weren't in chains." Mateo: **"No. That was the worst part."** (Kyle's choice.)
- His debt to Aldent for his life is paid: "Debt. Paid." Reyn does not trust him: "Then I'll watch him."
- **Carrasco does not fly.** Agreed: "Across the river, something huge climbs up into a dead tree, claw over claw: a vulture in a red coat, bald-headed." At the end: "The vulture laughs, a sound like gravel, and climbs down into the dark." Mateo translates him.

**9-5 Warriors of the River** (fight)
- The warriors do not believe Tezca knows Ari. **The Weaver sings the twenty names** that Ari sings at night (overheard in 5-3; the Weaver was awake). That stops the canoes.
- Stand-in background `jungle_river`. Harpy eagles sit on branches.

**9-6 Queen Jaci** (story)
- The old scene's bones stay. New Tezca line: **"I'm asking who pays for it, if it stays."**
- Stand-in background `reeds`. Harpy eagles sit, they do not fly.

## Then 9-7 to 9-11
- 9-7 is only two sentences today. 9-8: Carrasco drops out of a tree, and at the end "rises above the trees": both must go. He climbs, jumps and hops.
- **Mateo joins after 9-8.** Offer Kyle four honest, warm lines, recommended first. He still needs his wall print: a function in `Tools/art/paw_print.py` (big cat, id `kael`) and a weight in `MuralReveal.cs` `Weight()`.
- 9-9: Ari's twenty names are sung back to him. It must still land after the Weaver sang them in 9-5.
- 9-11: Balam and Mateo face to face; Reyn says he will follow Tezca's calls.
- A second, quieter campfire for the boys goes in Chapter IX or X.
- Picture anchors: `cg_16_lagoon_shard` is in 9-8 after. `python3 Tools/story/pictures.py` must print "20 pictures placed".

## How Kyle works
- Show scene text with SendUserMessage, then one card with ready options, recommended first. Two or three missions a round. **He approves every new line and every big change first.**
- "Needs more" or "I want to change something" with no detail: ask what, with a multi-select card.
- If he does not answer something, use the recommended option and tell him.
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

## Chapter XI, already decided
- **Keep:** Garrick's forge scene at 11-10 and Nsaku's lines; Balam's "you were right" at 11-24; Durgan's mead at 11-23.
- **Breno is in already:** 11-3 (spy caught, sixth mark), 11-7, 11-26 (vault opened with a key), 11-30.
- **Tlachi's nameless friend from the west gate** (never named, never fights): shares the water during the thirst (11-18); later her knock (tock, tock-tock, tock) guides Tlachi and the wounded home in the dark.
- **Pay off:** "the door opens both ways" and "A thread can go slack. That isn't the same as cut" at 11-10 and 11-27; Caelum's "honest one" at 11-13 and 11-16; Tochin's list at 11-30; Xico gets Aldent's name.
- **Flying to fix:** 11-5 (shadow drops over the yard), 11-6 (Carrasco diving), 11-17 (perched), 11-26 (lands, wings wide).
- Bartholomew joins at 11-29. Ari is the Act 1 gift after 11-30.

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
