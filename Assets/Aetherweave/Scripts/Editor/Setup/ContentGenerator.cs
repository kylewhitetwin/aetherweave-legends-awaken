#pragma warning disable 0649
using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// Builds every data asset (characters, enemies, stages, stories, effects, configs, the Game Database and the Main scene)
    /// from Content/default_content.json and the art and audio in the project. Runs once automatically on first open.
    /// </summary>
    [InitializeOnLoad]
    public static class ContentGenerator
    {
        const string Root = "Assets/Aetherweave";
        const string Data = Root + "/Data";
        const string DbPath = Root + "/Resources/GameDatabase.asset";
        const string ScenePath = Root + "/Scenes/Main.unity";
        /// <summary>Old hero pictures that carry another artist's signature (Kyle, 27 Dec: replace it all). They stay out of the game; every one of these heroes has newer art.</summary>
        [NoAutoStaticsCleanup] static readonly string[] SignedClassics = { "griff", "ishan", "jasper", "ozric", "reyn", "toma", "vesper" };

        /// <summary>Raise when default_content.json gains content that existing projects should pick up.</summary>
        public const int ContentVersion = 396;   // 394 six everyday enemies have a trick of their own (Kyle, 1 Jan); 393 Bartholomew, Bram, Hildergrant and Reyn have greetings of their own (Kyle, 1 Jan); 392 the lake is low in the scenes of Chapter XI as well: reeds_low (Kyle, 1 Jan); 391 three Dawnfeather fights show the Plume King's nest; 390 the economy: Totems are a small daily buy; more from dailies, weekly chests and the Regatta; daily missions pay 1,000 beans each and a repeated campaign battle pays no beans, gems or Fang Crystals; stamina keeps refilling past full, at half speed, for 14 days; a gem refill is 100 gems once a day, a drink 600 beans; the event stores' bean sacks are 20 an event (Kyle, 31 Dec); 388 the burning village behind 2-6 and 2-7 (Kyle's picture, 31 Dec); 387 staging of all of Act 1: who leaves when, feelings that fit the moment, better stand-in backgrounds; no words changed (Kyle, 31 Dec); 386 10-1: Tlachi is alone with the girl at the well; 11-30: the burning city before dawn (Kyle, 31 Dec); 385 staging in 11-3, 11-24 and 11-30: people leave when the words say so, and the siege picture by night (Kyle, 31 Dec); 384 the city under siege, seen from the temple steps (11-26, 11-30), and the hill road after the second Durgan fight (Kyle, 31 Dec); 383 after 11-26: Mateo's "Yes. She would." is determined, so he no longer waves while he takes up his sword (Kyle, 31 Dec); 382 10-1: Mateo's "Yes. She would." is sad, so he no longer waves while Tezca talks (Kyle, 31 Dec); 381 the story proofread: every approved line change in Chapters I to XI, 23 new mission titles, the harbour wall at 6-11 (Kyle, 31 Dec); 380 the pepper seller is out of the story: her lines go to Renzo, Tzayul and Bram (Kyle, 30 Dec); 379 Nsaku's paralysis works on bosses and pays the team, Lanu's rot never wears off (Kyle, 30 Dec); 378 the Duelists' counter stance answers for the whole team (code; Kyle, 30 Dec); 377 Bram's Tail Slam weakens the enemy, Xico's counter brings an ally in (Kyle, 30 Dec); 376 team poison: hits on a poisoned enemy deal 20% more (code; Kyle, 30 Dec); 375 Vesper: 8% more HP, 15% more attack (Kyle, 30 Dec); 374 2-6 and 3-2: Reyn among the coyotes, one beat each (Kyle, 30 Dec); 373 Reyn is a coyote (Kyle, 30 Dec); 372 the power and pacing plan and the Home and map work joined; both had used 360 and 361 (30 Dec); 371 event battles pay more currency and the trials a little less (Kyle, 30 Dec); 370 the first ten floors of both towers are harder (Kyle, 30 Dec); 369 every tower floor is a long, boss-like fight (Kyle, 30 Dec); 368 two event goals tightened: within 7 and 6 rounds (Kyle, 30 Dec); 367 tower floors 17 to 25 are for teams near full Ascension (Kyle, 30 Dec); 366 events, towers, the Depths and banner trials tuned to the new strength (Kyle, 30 Dec); 365 longer story bosses, four to five Ultimates a hero, Chapters III to XI (Kyle, 30 Dec); 364 the bosses of Chapters IX to XI hit 20% harder (Kyle, 30 Dec); 363 Chapters III to XI tuned again: easy normal fights, bosses that test strength (Kyle, 30 Dec); 362 faster Ultimates, and heroes above the enemy's level are quicker (Kyle, 30 Dec); 361 weapons raise ATK and HP by a share; 5-star rates halved to 5% and 4% (Kyle, 30 Dec); 360 summoning and Ascension: 5-stars at 10%, 20 ranks for every hero, some gems are now Fang Crystals (Kyle, 30 Dec); (on main) 361 the towers are under Towers at Home (Kyle, 29 Dec); 360 Chalchapan lies three days east, as on the map (Kyle, 29 Dec); 359 prologue: the warriors stand before the Weaver, as painted (Kyle, 29 Dec); 358 all seven murals are in; cg_26 takes the place of cg_14 (Kyle, 29 Dec); 357 mural pictures: the first wall of 7-5 (Kyle, 29 Dec); 356 11-25: Huemac tells Tezca what he saw as a boy (Kyle, 29 Dec); 355 the Great Chief is now called Huemac (id stays balam; Kyle, 29 Dec); 354 Muse's Chapter XI paintings (29 Dec); 353 eight shards: Aurelian's chain is tied to Atlaco's own shard; how long the Sunstone slept; Noct on the last night (Kyle, 29 Dec); 352 Ari's light, where Durgan came from, Hildergrant brings back his swords (Kyle, 29 Dec); 351 small story fixes from a full read of Act 1 (Kyle, 29 Dec); 350 the five who join in Chapter XI have lines of their own (Kyle, 29 Dec); 349 Chapter XI, The Siege of Tonatitlan: the new 30 missions, second fights, five heroes join, saves renumbered (campaign 14) (Kyle, 29 Dec); 348 the daily login is called the Tribute; four heroes' bond stories catch up (owner, 29 Dec); 347 10-11: more talk, less narration (owner, 28 Dec); 346 10-10: a better balance (owner, 28 Dec); 345 10-9: more talk, less narration (owner, 28 Dec); 344 10-8: more talk, less narration (owner, 28 Dec); 343 10-7: more talk, less narration (owner, 28 Dec); 342 10-5: they talk in the streets, and go quiet at the plaza (owner, 28 Dec); 341 10-4 told by the characters (owner, 28 Dec); 340 9-8 told by the characters (owner, 28 Dec); 339 9-7 told by the characters (owner, 28 Dec); 338 9-3 told by the characters (owner, 28 Dec); 337 9-2 told by the characters; Reyn's lines (owner, 28 Dec); 336 10-2: the characters tell it, not the narrator (owner, 28 Dec); 335 Muse's Chapter X backgrounds (owner, 28 Dec); 334 Chapter X read line by line: ten fixes (owner, 28 Dec); 333 10-14 rewritten: The Lake in Sight (owner, 28 Dec); 332 10-13 rewritten: Aldent's army carries them home (owner, 28 Dec); 331 10-12 rewritten: The Long Road Home (owner, 28 Dec); 330 10-11: Mateo pays (owner, 28 Dec); 329 10-11 rewritten: Beaten (owner, 28 Dec); 328 10-10 rewritten: Aldent (owner, 28 Dec); 327 10-9 rewritten: Durgan (owner, 28 Dec); 326 10-8: Bram is an alligator (owner, 28 Dec); 325 10-6 to 10-8 rewritten, Hildergrant joins (owner, 28 Dec); 324 10-3 to 10-5 rewritten, Noct joins (owner, 28 Dec); 323 10-1 One Day and 10-2 The Whole Evening: the calm before the storm (owner, 28 Dec); 322 Chapter X has 12 missions (owner, 28 Dec); 321 Muse's Chapter IX backgrounds (owner, 28 Dec); 320 Chapter IX read again line by line: seven fixes (owner, 28 Dec); 319 9-9, 9-10 and 9-11 rewritten, the second fire (owner, 28 Dec); 318 9-7 and 9-8 rewritten, Mateo joins (owner, 28 Dec); 317 9-5 and 9-6 rewritten: the twenty names, Queen Jaci (owner, 28 Dec); 316 9-4 rewritten: Mateo changes sides (owner, 28 Dec); 315 Chapter VIII reread fixes (owner, 28 Dec); 314 Muse's Chapter VIII backgrounds (owner, 28 Dec); 313 9-1 to 9-3: the burned village (owner, 28 Dec); 312 Chapter IX has 11 missions (owner, 28 Dec); 311 joined with the Garrick chat: his forge at 11-10, and his lines (owner, 28 Dec); 310 8-11 and 8-12: one rope; Kusi joins (owner, 28 Dec); 309 8-9 The first Weaver; 8-10 the war (owner, 28 Dec); 308 8-8: Caelum (owner, 28 Dec); 307 8-7; Aldent's colours (owner, 28 Dec); 306 8-5: stupid clothes, not a hat (owner, 28 Dec); 305 8-5 and 8-6: the singing rock; Mapach joins (owner, 28 Dec); 304 8-3 and 8-4: Lord Aldent (owner, 28 Dec); 303 8-1 and 8-2 (owner, 28 Dec); 302 Chapter VIII has 12 missions (owner, 28 Dec); 301 7-10 By the Door (owner, 28 Dec); 300 7-9 Who Pays (owner, 28 Dec); 299 The Sunwheel is the Sunstone (owner, 28 Dec); 298 7-6 to 7-8: Lanu joins (owner, 28 Dec); 297 7-2, 7-4 and 7-5: Xook, Lanu and the truth about the wheel (owner, 28 Dec); 296 7-1 and 7-3: Xook joins (owner, 28 Dec); 295 Chapter VII has 10 missions (owner, 28 Dec); 294 4-1: the boys by the fire (owner, 28 Dec); 293 Chapter VI second look (owner, 28 Dec); 292 6-10 and 6-11: Kanek joins (owner, 28 Dec); 291 6-6: they laugh at Aurelian first; 6-9 The Rising (owner, 28 Dec); 290 6-8: Mazatl and Aurelian (owner, 28 Dec); 289 6-7: Pizo joins (owner, 28 Dec); 288 6-5 and 6-6: how tribute works, and a very strange lion (owner, 28 Dec); 287 6-3: more of Kanek (owner, 28 Dec); 286 6-4 told clearly (owner, 28 Dec); 285 6-1 and 6-2 told clearly (owner, 28 Dec); 284 Chapter VI has 11 missions (owner, 28 Dec); 283 Chapter V second look (owner, 28 Dec); 282 5-11: home again (owner, 28 Dec); 281 5-10: the painted words (owner, 28 Dec); 280 5-9: Elden joins (owner, 28 Dec); 279 5-8: the hidden painting; Nilo joins (owner, 28 Dec); 278 5-7 Neli's Teachers; Chapter V has 11 missions (owner, 28 Dec); 277 5-6 told clearly (owner, 28 Dec); 276 5-4 and 5-5 told clearly (owner, 28 Dec); 275 5-3: Tavi joins (owner, 28 Dec); 274 5-2 on the fishers' dock (owner, 28 Dec); 273 5-1 told clearly (owner, 28 Dec); 272 Chapter V has 12 missions (owner, 28 Dec); 271 Breno's scene and its payoff (owner, 28 Dec); 270 4-15: Breno pays Tlachi back, brings word of a spy on the roofs, and joins (owner, 28 Dec); 269 Muse's first deliveries: the market without wheels, the council at evening, seven paintings of Tetzcatlan, and the Iron-Stung Boar's own pictures (owner, 28 Dec); 268 exits mean something: nobody walks off for having said his last line; 24 real exits are written into the campaign, and freed heroes dissolve into light (owner, 28 Dec); 267 4-13 and 4-14: how they get away; Xico joins after 4-13 (owner, 28 Dec); 266 4-11: Durgan and Mateo are strangers until someone names them; 4-12: the plan for the chain comes before the fight (owner, 28 Dec); 265 4-10 is Glowmoss: where they are, why the panther can't be freed yet, and what Bram sees in the ceiling (owner, 28 Dec); 264 4-7: the two teams, said plainly; 4-8: where the tunnel goes; the granary and the tunnel have fitting places (owner, 28 Dec); 263 Vesper is the Shadow Panther until he says his name (4-12) (owner, 28 Dec); 262 4-4: what the ballgame is for, and Neli says who she is; the guest rooms have their night room (owner, 28 Dec); 261 4-2 ends plainly; 4-3: Xico's own soldiers look to the foreigner first (owner, 28 Dec); 260 4-1: where they're going and why, and the rock with Tochin's drawing (owner, 28 Dec); 259 Chapter IV has 15 missions, not 22 (the Salt Road, the Southern Hills, Deeper, the Dark Stretch, Under the Feast Hall, Back Through the Tunnel and Through the Maize are cut) (owner, 28 Dec); 258 1-1: the council says the danger once (owner, 28 Dec); 257 Chapter I read again from the start: Huemac has already forgiven Tezca at 1-2; the day's hours agree; 1-5 says what the herbs are for; Reyn sees why the beasts are driven (1-10) (owner, 28 Dec); 256 Chapter II read again from the start: the granary was broken into, not burned, before 2-6; the porters got away; why they travel, said in 2-1; clearer lines in 2-7 and 2-10 (owner, 28 Dec); 255 Chapter III read again from the start: why they're at the gate, why they walk into the trap, the shard's own moment; 2-6: Hildergrant is surprised by the soldiers, not the steel (owner, 28 Dec); 254 3-12: why they go to Tlaxcatlan, Bram has Huemac's leave, and Ollin joins (owner, 28 Dec); 253 3-11: what the shards are for, and why Tezca must find them first (owner, 28 Dec); 252 3-10: Becerro, Thane's walls, and who gave Cacamatl the shard (owner, 28 Dec); 251 3-9: the night walk home, and what Tochin tells Tzayul (owner, 28 Dec); 250 3-8: why they leave the canoe, and what an ahuizotl is (owner, 28 Dec); 249 3-7: the drums, the lake gate, and Tzayul joins (owner, 28 Dec); 248 3-6: what the stone does, said plainly; Bartholomew is the White Warrior until he says his name at 11-29 (owner, 28 Dec); 247 3-5 has a scene: the temple court, and who gave Cacamatl the stone (owner, 28 Dec); 246 3-4 has a scene: the way to the temple, and what Tzayul saw when he went right (owner, 28 Dec); 245 3-3 is Tzayul's Warning: Cacamatl wants the eastern villages, not his tribute back (he pays none) (owner, 28 Dec); 244 3-2: they caught his captain, and say so; a darker hall (owner, 28 Dec); 243 3-1: Becerro's raiders ran to this city (owner, 28 Dec); 242 Chapter III has 12 missions, not 17 (Tzayul's Warning joins the Corridor; the Lower Stair, the Drums, the Road Home and the Causeway in Sight are cut) (owner, 28 Dec); 241 The Great Regatta, Ari's small event (two scenes and Fast Water with three levels, opens 18 Feb 2027), joins Chapter II's changes (it was 229 and 230 on its own branch; owner, 28 Dec); 240 shorter campaign fights: normal ones about 23 hero turns, bosses about 37; from Chapter III enemies hit harder for it (owner, 28 Dec); 239 2-10 is a boss, Captain Becerro of the war hounds, in two waves; Thane walks him back to Chief Yaretzi (owner, 28 Dec); 238 2-9: on the rocks above the village; Reyn says why he waited; Thane comes along (owner, 28 Dec); 237 2-4, 2-5 and 2-9 have better backgrounds, from the Hearth's paintings (owner, 28 Dec); 236 2-8: Thane is there, and will come back to build the village's walls (owner, 28 Dec); 235 2-6 is shorter, and the girl with the maize is an armadillo, as Tochi is (owner, 28 Dec); 234 2-4: Tochin and Mazātl talk about his village and the glade; 2-7: Thane holds up the burning roof and joins (owner, 28 Dec); 233 2-5: the porters' wreck and Breno's boot prints (owner, 28 Dec); 232 2-3: the crew meets its first wheels, on a jungle path (owner, 28 Dec); 231 2-2: the dock, then the reedy far shore; Tochin was told to stay home (owner, 28 Dec); 230 2-1: Bram stays to guard the city, Huemac watches the boat leave, the misty dock at dawn (owner, 28 Dec); 229 Chapter II has 10 missions, not 16 (the Shore Path, Into the Trees, Mud and Mosslings, the Farm Fields, the Jungle's Edge and Day Two are cut), with half the enemy HP (owner, 28 Dec); 228 1-9 ends with a Glassfang Viper (attack 0.9); the farm opens after 1-5 and Ascension after 1-7 (owner, 28 Dec); 227 1-1's enemies have a quarter of their HP (owner, 28 Dec); 226 three clues about the invaders: the farmer's horn (1-4), a child's light on the water (1-8), Breno's nailed boot prints (1-9) (owner, 28 Dec); 225 all eight Chapter I heroes have honest, warm joining lines (owner, 28 Dec); 223 the council scene comes after 1-1, not before it; 1-10 is a boss, the Iron-Stung Boar, with Bram fighting beside you and joining after it; Renzo, Cuica and Bram say why they trust you (owner, 28 Dec); 222 heroes join as mission rewards: 1-1 introduces Tezca, Tochin and Mazātl, 1-2 brings Tlachi and Reyn, 1-6 Renzo, 1-8 Cuica (owner, 28 Dec); 221 1-10: Mapach's satchel and Garrick's humming; 1-11 opens in the palace hall (owner, 28 Dec); 220 1-8 Tezca remembers the wheel was broken; 1-9 plays in Garrick's forge and Breno turns up after it (owner, 28 Dec); 219 1-7 and 1-8 play at Elden's school (new background), and his visitors joke is right (owner, 28 Dec); 218 1-4 to 1-10 have half the enemy HP, 1-7 a touch less attack (1.26); 1-6 ends with the herbs back at Renzo's stall (owner, 28 Dec); 217 Chapter I has 11 missions: the schoolyard, the three flour missions and the rough quarter are cut and the rest renumbered (Cuica's Dance 1-8, Ore 1-9, Mapach 1-10, the Runner 1-11); 1-5 hits softer (0.95) and the marigolds are picked after it (owner, 28 Dec); 216 1-4 hits 29% softer, plays at Renzo's stall and names Tochin (owner, 28 Dec); 215 the palace halls show after 1-1 and in 1-2, the farm scene is in the canal gardens, 1-3 Tezca says "they" of the Weaver, Huemac carries his jade sword from the opening (owner, 28 Dec); 214 1-2: Tochin joins the scene, Mazātl's joke lands, the wounded beast lives; 1-3 names Tochin (owner, 28 Dec); 213 1-1: four market lines cut, Tlachi names both his father's jobs, Tochin's village had no murals, the last wave matches the fight (owner, 28 Dec); 212 1-1: townsfolk run through the market; 1-2: people flee the canal gardens (the pass move); 1-4: the clinic is Renzo's and Mazātl's, a hurt farmer is treated, the walk to the plots; the chinampas painting for 1-2 and 1-4 to 1-6 (owner, 27 Dec); 211 1-5 is softer (owner, 27 Dec); 210 1-2: the guest loft by day, two lines, Tlachi and Reyn fight beside a new team and the beasts are softer (owner, 27 Dec); 209 Tlachi's practice tepoztopilli is edged with real obsidian, as his pictures show (owner, 27 Dec); 208 Elden's Marrowroot Glyph Slab replaces his book (sig_elden, his weapon field; the Ultimate is Glyphs of Renewal) (owner, 27 Dec); 207 Xook's tooth-blade is foreign steel off a trade canoe (owner, 27 Dec); 206 seven general weapons get native names (Obsidian-Fang Greatblade, Ashwood Tooth-Blade, Hide Shield, Copper Hatchet, Trickster's Patolli Beans, Ceiba-Heart Shield, Glyphbound Maul; ids unchanged) (owner, 27 Dec); 205 Xico is War Captain of Tlaxcatlan (the Maizecrown name is dropped; his Ultimate keeps it); the Wolfsteel Saber is the Wolf-Tooth Blade (id stays g_wolfsteel) (owner, 27 Dec); 204 the council chamber is in the open air in every chapter; Jade Canopy is gone from Tezca's title and Nilo's tap line (owner, 27 Dec); 203 1-1 is one wave with softer hits, long enough for the whole lesson (its safety rule is in code); 202 stage 1-1 tightened: Tlachi and Mazātl each say it in one speech less; 201 stage 1-1 read through with Kyle: seven lines, and Mazātl goes to Reyn to see to his leg; 200 Tavi points right in the prologue (react flip); 199 the wheel still glows at 1-2; Yaotl's blame at 11-29 and 11-30 fits the opening (the ships were waiting before the wheel woke); summoning opens after 1-3 (code) (owner, 27 Dec); 198 the opening read through with Kyle: a stone wheel, the heart and the shards' sleep, Huemac's orders, one introduction, no Jade Canopy, the 1-3 council in the open air (owner, 27 Dec); 197 the prologue: Huemac asks who the Weaver is and Itzel tells what every child knows; the wheel didn't light itself (owner, 27 Dec); 196 the opening fits the world: beans, not coin; nobody knows where the shards lie; torches; First Animals (owner, 27 Dec); 195 towers and the Depths refitted for the whole game (levels to 100, 75% wins at a floor's level), bigger tower prizes, relic odds from 3 floors; 194 Ari is the Act 1 gift, Lin a banner hero (18 Mar); 193 The Night of the Weighing, Kemmet's event; 192 enemy pictures get mipmaps; 191 Muse's new Direwolf, Thornback Boar, Stormdrake and Quetzal; 190 Xico, Mateo, Bram, Reyn, Kanek and Tzayul's full-body feelings (30 campaign lines use the six new ones); 189 torches, not lamps, for natives (Elden's and Renzo's episodes rebuilt); 188 signed classic art out of the viewer; the Quetzal renamed; 187 Tochin, Mazātl and Tlachi's full-body feelings (26 campaign lines use the six new ones); 186 the Dawnfeather Festival rebuilt: new story, fights, goals and enemies; 185 story pictures 02 and 05 slide a little; 184 the first six story pictures; two slide up behind the text box; 183 Picture lines: 20 full-screen story pictures in the campaign (each waits for its art); 182 Tezca's full-body feelings (66 prince lines use the six new ones) and the jaguar heads of 7-5; 181 Huemac's duel at 11-27 (winAt, the lent list); 180 trial fighters: requiredHero and loans on campaign stages, 6-17 is a duel (stages only, rebuilt from the content file); 179 the balance plan step 3 (hero stats, Afflictors, poison, Inspire); 178 Muse's pictures for the campaign's enemies (cutout: he stands freely in battle); 177 the campaign's eight new enemies and who lives in each region (enemies and stages only, rebuilt from the content file); 176 the balance plan step 2 (levels, EXP, enemy growth, recovery, a fitted HP and ATK for every campaign fight); 175 the lodge is the Hearth (the Honey Treat's shop text); 174 Nsaku's name reaches updated projects (it still said Griff); 173 the final word sweep (no locks, keys, money coins, lanterns, carts...; door, minute, lamp and letter are fine); 172 the private adult forms take their young selves' new names; 171 Kemmet's bond stories (Nothing, Since Dawn; The Case of the Frog; The Potter) and Lin's (The First Stroke, Wide Enough for Two, The Letter); the lodge review is finished; 170 Vesper (Malacca), Ari, Aurelian and Caelum (Vienna): stories that fit the campaign, Ari's bond stories (Enough for Nine, The Caiman, Verse Thirty), greetings for Aurelian and Caelum; 169 Corin is now Huo An (id stays corin), Toma is now Ming (Ye Ming; id stays toma), Kesh is from Memphis; 168 Nsaku, Thane, Lumen and Toma: new origins, rooms and final scenes; Toma's weapon is a Lantern; 167 Suamo's bond stories (The Guest's Cob, What It's Worth, Small Offerings); 166 Lucien, Noct and Ishan: each left Aldent's company (new bond stories, arrival, final scenes); 165 Ozric is now Acoatl Tolin (id stays ozric), a native marsh curer; 164 Tezca's bond story 3: why he gives you the red feather; 163 Finn is now Xook Chak (id stays finn), a native reef raider; 162 Kusi's bond stories (The Third Bridge, Way-Station Soup, A Knot for Lunch); 161 Kusi: llamas, not sheep; two tap lines reworded; 160 Marrek is now Kanek Ha' (id stays marrek); 159 Nilo's bond stories (Eleven Yellows, Under the White, One Hand-Width a Day); 158 Nilo is now Nilo Tlacuilo (owner, 26 Dec); 157 Kael is now Mateo de Triana (id stays kael); 156 the economy is divided by 10 with cacao beans (owner, 26 Dec); 155 Xico's bond stories (Honest Insults, A Farmer's Year, Twelve); 154 Xico is now Xico Ocelotl; 153 tutorial pass: each feature opens at its story beat with a hero you have met; the Serpent Roots; Painted and Old Codices; no native carts; 152 Bartholomew's stories fit the campaign (bound twice; his chapel shrine of stones); 151 Tzayul's bond stories (A Tough Crowd, Feathers, The Back Row); 150 Tzayul is now Tzayul Quetzalli; heralds use drums, not bells; doves, not pigeons; 149 Hildergrant is a trader from across the Ashen Sea; his Aldent story fits the campaign; 148 gold is now cacao beans ("beans") (owner, 26 Dec); 147 Pizo's bond stories (Six for the Dock, The Fifth Stone, A Nose for Lies); 146 Pizo is now Pizo Tollin, and his greeting says the wind, not the tide; 145 Tlachi's gate book, causeway bridge and tepoztopilli; the hero-card weapon names of Tavi, Mapach and Tlachi; 144 Tavi's bond stories (First with the News, The Long Way Round, Straight Folds); 143 Tavi is now Tavi Paynal, and his alarm is a conch, not a bell (Sound the Alarm, Dawnconch Blast); 142 Jasper is renamed Mapach Tlapan (id stays jasper), a native courier of painted and spoken messages; 141 Garrick is a native smith: copper and bronze, the old chief's war, no hinges; 140 Breno continuity pass: his gold sun-disc, cacao beans in his purse, the keeper's shutters; 139 Cuica's bond stories (The Sweeping, The Flinch, The Thirteenth Try); 138 Elden rewritten for Aztec teaching: a native teacher of the calmecac, painted books, no spectacles, bitter cacao; 137 Lanu's bond stories (Off My Plants, Things That Glow, The Good Hour); 136 Renzo's bond stories (First Customer, The Back of the Stall, Twenty-Three); 135 Renzo continuity pass: his tap line says "somebody who skipped breakfast"; 134 new surnames: Tochin Meztli and Mazātl Pahtli (owner, 26 Dec); 133 Ollin's bond stories (The Guest Loft, Counted Twice, First Rain); 132 Ollin continuity pass: his evening greeting counts everyone back through the palace doors; 131 Tlachi's line in Marrek's bonus story says the palace, not the lodge; 130 Hector is renamed Cuetlachtli Tepan, who goes by Tlachi (owner, 26 Dec; id stays hector); his continuity pass: his father sells cacao and keeps the West Gate (1-1), no goats; 129 Mazātl continuity pass: his mother taught him healing; our glade burned; the garden greeting; 128 Linden is renamed Mazātl Fernbrook everywhere (owner, 26 Dec; id stays rowan); 127 Pip is renamed Tochin Jadebloom everywhere (owner, 26 Dec; id stays pip); 126 Pip continuity pass: Lord Hector in bond story 2; 125 Reyn continuity pass: the dry country to the north (The Dry Country), no dunes; 124 Bram continuity pass: still the Pit champion (bond stories 1-3, Corner Partner), no pork (turkey); 123 Tezca continuity pass: prince, not temple guardian (quote, bond stories, A Prince's Promise), his mother's feathers, a new tap line; Huemac is the Great Chief everywhere; 122 Chapter XI gets its name on the map (Chapter XI · The Siege of Tonatitlan); 121 the Bound from Beyond reward shop: three arrival scenes (arrival_corin, arrival_lucien, arrival_lumen) for the Shop's new tab; 120 Lin Yunshan, the Act 1 gift 5-star (Verdant DPS; joins the standard pool once Act 2 is open; gift screen after 11-30); 119 Chapter 11, the Siege of Tonatitlan (30 stages, the end of Act 1: duels, split teams, title card; Act 2 starts after 11-30); 'knight' becomes 'warrior' outside Bartholomew's and Lucien's own lines; 118 Chapter 10, Ehecatepec (16 stages; Marrek's confession; Durgan bound and freed; the fight with Aldent the crew loses); 117 9-16: the two new shards stay with Tezca (set at dawn), for Chapter 10; 116 Chapter 9, Paranatuba (16 stages; Kael turns; Queen Jaci; Ironshod Soldier, River Warrior, Captain Carrasco boss); Kael's profile origin; 115 Griff is now Nsaku Tlecuil, the Laughing Freeman (owner, 26 Dec); 114 Lumen is summoned from Madagascar; Cuica takes stage 1-9 (owner, 26 Dec); 113 Chapter 8 fixes: Elden among Yupanqui's threads (8-15); 8-14 after-fight opening reworded; 112 Chapter 8, Intipacha (19 stages; Aldent named; Intipacha Warrior, Ironshod War-Hound, Caelum and Leoncio bosses); Renzo runs the 1-4 clinic (Corin written out); 111 Chapter 7, the Olmec ruins (17 stages, Stone Guardian, Jadeheart Golem boss); Itzel's 'fifty years'; 110 Linden Fernbrook redesign (antlers, teal cape, fern staff), marigolds (owner, 26 Dec); 109 Chapter 6 fixes; the steel soldiers are Steel-Clad until Chapter VIII; 108 Pip Jadebloom redesign (bronze and obsidian, jade flower, Bloom Charge) and squire -> shield-bearer everywhere (owner, 26 Dec); 107 Chapter 6, Chalchapan (18 stages, Chain-Keeper, Aurelian Tidebound boss); 106 Durgan's mead bet at the Chapter 4 feast; Ix Kanul is a kinkajou; 105 Chapter 5, Ek'chan (18 stages, Lakamtun Guard, Elden Starbound boss); 104 Chapter 4 fixes (Vesper says his name; the 4-7 choice); 103 Chapter 4, Tlaxcatlan (22 stages, Tlaxcatlan Warrior, Durgan/Vesper/Xico/Kael bosses); 102 young Ollin is 3-star, adult 4 (owner, 26 Dec); 101 Chapter 3 second pass; 100 Chapter 3, Tetzcatlan (17 stages, Tetzcatlan Guard, bound-Bartholomew boss); 99 Chapter 2 travel time and small fixes; 98 Chapters 1 and 2 continuity fixes; 97 Chapter 2, The Jungle Road (16 stages; the raiders: Cacamatl's coyotes and the Ironshod Company); 96 the new campaign's Chapter 1 (16 stages) replaces the old campaign; 95 Suamo's Milestones and profile; old stage 5-3 removed; Garrick runs the Fangforge tutorial; 94 Suamo takes Brannoc's card (4-star Tide Tank, same id brannoc); 93 Kusi joins (4-star Arcane Healer); 92 Aurelian is a French prince whose court fell in a revolution (owner-approved 25 Dec); 91 sixteen heroes get greetings of their own, Elden's tap line fixed (25 Dec); 90 Cuica Emberstep joins (3-star Ember Support, standard banner) with Fire-kissed, a new battle effect; 89 Xico Notchear joins (4-star Verdant Duelist, standard banner); 88 Ari Riverdrum joins (5-star Tide Support, limited: The Great Regatta banner from 18 Feb 2027); 87 daily login 300 gems (Weekly Quests came in); 86 young Ollin joins (4-star Arcane Guardian; adult Ollin becomes his later form); 85 bond stories for Thane, Lumen, Garrick, Corin and Kesh (owner-approved 23 Dec); 84 Breno's bond stories (an update adds bond stories a hero is missing); 83 young Hector's bond-story lines reworded (owner-approved 23 Dec); 82 the new starting team reaches updated projects; 81 six voice lines per hero; 80 Lanu (3-star Arcane Afflictor) and Pizo (4-star Tide Striker) join; 79 Breno joins (3-star Verdant Specialist); 78 Pip is a Striker; Tzayul Verdance joins (3-star Verdant Support); 77 Nilo Sunfleck joins (4-star Verdant Specialist); 76 Hector is 16 (a shield-bearer; same id, so saves keep him); 75 Renzo Maiz joins (3-star Solar Healer); 74 Tavi Fleetfoot joins (4-star Solar Striker; the prologue's runner is Tavi); 73 Corin 4-star (fills the 4-star Healer gap); 72 rarity changes: Linden, Brannoc and Nsaku 3-star, Kesh 4-star (Kesh takes Nsaku's Dawnfeather's Call rate-up); 71 the standard banners are the Sun Codex; 70 Dawnfeather's Call rate-up 4-stars; 69 bond to 10 (children stop at 5); 68 greetings match the recordings; 67 personality subclasses; 60 and 61 are the other session's; 62 the Chinampa Fields shop items; 63 the prince and the new start; 64 form settings sync and the prince's milestones; 65-66 the standard banner's new name (22 Dec)
        static readonly string[] ObsoleteEnemies = { "raider", "acolyte", "brute", "lurker", "sentinel", "gravemaw", "moloch", "nyx", "boss_brannoc" };   // boss_brannoc: the old stage 5-3, removed with Suamo (owner, 25 Dec)

        static ContentGenerator()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!File.Exists(Root + "/Content/default_content.json")) return;
                var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DbPath);
                if (db == null) { Generate(false); return; }
                if (db.contentVersion < ContentVersion && SessionState.GetInt("aw.updateAskedFor", 0) != ContentVersion)
                {
                    SessionState.SetInt("aw.updateAskedFor", ContentVersion); // ask again when a newer version arrives
                    if (EditorUtility.DisplayDialog("Aetherweave content update",
                        UpdateNotes(db.contentVersion) + "\n\n" +
                        "Update now? Monsters, stages, stage and event cutscenes, the shop, events, towers, weapons and the dungeon are rebuilt. Your heroes, hero stories and banners are kept; the pity and ascension settings are updated.",
                        "Update now", "Later"))
                        Update(true);
                }
            };
        }

        /// <summary>
        /// What the update adds, newest first: a line for every version after the project's (owner, 22 Dec: the old
        /// note named only one step, so a project several versions behind, or at 66, saw the wrong text).
        /// Projects older than 55 also get the old one-step note.
        /// </summary>
        static string UpdateNotes(int from)
        {
            var notes = new SortedDictionary<int, string>
            {
                { 394, "Six enemies have a trick of their own: the Gloomwing Moth, Reefjaw Crab, Thornback Boar, Sunforged Golem, Ironshod War-Hound and Ironshod Soldier." },
                { 393, "Bartholomew, Bram, Hildergrant and Reyn greet you in their own words." },
                { 392, "In Chapter XI the lake is low in the story pictures too, as it is on the map and in the battles." },
                { 390, "Daily missions now pay beans too, more with each chapter you reach, so there is no need to repeat campaign battles: repeats give bond, and hero EXP for the first ten a day. Event trials now drop seeds for the farm. Stamina keeps refilling past full, at half speed, for up to 14 days, so a gem refill is now once a day, for 100 gems. The shop sells Totems a few a day, the event stores stock twenty Sacks of Cacao Beans each, and the weekly chests and the Regatta pay more." },
                { 388, "The village burns behind the scenes after 2-6 and in 2-7." },
                { 387, "All of Act 1: people leave when the story says so, feelings fit the moment, and better places behind them. No words changed." },
                { 386, "Tlachi is alone with the girl at the well (10-1), and the city still burns before dawn in 11-30." },
                { 385, "People leave the stage when the story says they do (11-3, 11-24, 11-30), and the city burns by night after 11-24." },
                { 384, "A new picture of the burned city in 11-26 and 11-30, and Durgan's last scene in 11-23 stays on the hill road." },
                { 383, "Mateo looks determined, not cheerful, when he faces Carrasco on the steps (after 11-26)." },
                { 382, "Mateo looks sad, not cheerful, when he talks about his mother in the bathhouse (10-1)." },
                { 381, "The whole story has been read through and corrected, with new moments for the Weaver, Yaotl, Xook, Thane and others." },
                { 380, "Renzo, Tzayul and Bram take over the pepper seller's part in the siege." },
                { 379, "Nsaku's paralysis works on bosses and gives the team energy, and Lanu's rot never wears off." },
                { 378, "A Duelist's counter stance now answers a hit on anyone on the team." },
                { 377, "Bram's Tail Slam weakens the enemy, and Xico's counter brings an ally in." },
                { 376, "Poisoned enemies now take 20% more damage from everyone's hits." },
                { 375, "Vesper is stronger: more HP and attack." },
                { 374, "2-6 and 3-2: a small beat for Reyn." },
                { 373, "Reyn has a new look: he is a coyote." },
                { 372, "Every hero climbs 20 ranks, and weapons raise ATK and HP by a percentage. 5-star heroes: 5%, certain by summon 50. 5-star weapons: 4%, certain by summon 60. Some gem rewards are now Fang Crystals." },
                { 371, "Event battles pay more event currency, and the three trials a little less." },
                { 370, "The first ten floors of both towers are harder." },
                { 369, "Every tower floor is a long fight, like a boss: four Ultimates a hero, and five on every fifth floor." },
                { 368, "Two event goals are tighter: win within 7 rounds, and within 6." },
                { 367, "The top floors of both towers are for teams near full Ascension." },
                { 366, "Events, towers, the Depths and banner trials are tuned to the new strength: quick fights, and long ones where it counts." },
                { 365, "Story bosses from Chapter III on are much longer fights: four to five Ultimates a hero." },
                { 364, "The bosses of Chapters IX to XI hit 20% harder." },
                { 363, "Chapters III to XI: normal fights are easier to get past, and bosses are the test of strength." },
                { 362, "Ultimates charge about twice as fast, and heroes are quicker against enemies below their level." },
                { 361, "Two lines point to the new Towers banner at Home." },
                { 360, "Chalchapan lies three days east of the capital, as the map shows." },
                { 359, "Prologue: a line about the mural matches the painting." },
                { 358, "The painted walls of the story can be seen: the Sun Temple, Ek'chan and the Mural Hall." },
                { 357, "7-5, The Mural Hall: the first painted wall can be seen." },
                { 356, "11-25, The Last Night: Huemac tells Tezca something he has never told anybody." },
                { 355, "The Great Chief has a new name: Huemac." },
                { 354, "Muse's paintings for Chapter XI, The Siege: ten places and the view from the temple." },
                { 353, "Chapter VI: where Aurelian came from, and how he is freed, is clearer." },
                { 352, "Hildergrant turns up at the forge in Night on the Walls." },
                { 351, "Ten small fixes to the story of Act 1." },
                { 350, "Garrick, Nsaku, Ari, Ishan and Bartholomew have something to say when they join." },
                { 349, "Chapter XI, the siege, is told again from start to finish: 30 missions, seven of them new or longer, and five with a second fight. Garrick, Nsaku, Ari, Ishan and Bartholomew join along the way." },
                { 348, "The tutorial calls the daily gift the Tribute. The bond stories of Tochin, Mazātl, Bram and Reyn get their newer text (Tochin gives you the jade flower)." },
                { 347, "Chapter X: the end of the fight on the pyramid has more talk in it." },
                { 346, "Chapter X: the fight with Lord Aldent has a better balance of talk and narration." },
                { 345, "Chapter X: the fight with Durgan has more talk in it." },
                { 344, "Chapter X: the pyramid stair has more talk in it." },
                { 343, "Chapter X: the great plaza has more talk in it." },
                { 342, "Chapter X: the empty city has more talk in the streets, and more quiet in the plaza." },
                { 341, "Chapter X: the race east is told by the people running it." },
                { 340, "Chapter IX: the fight with Captain Carrasco is told by the people in it." },
                { 339, "Chapter IX: the sacred lagoon is told by the people in it." },
                { 338, "Chapter IX: the burned village is told by the people in it." },
                { 337, "Chapter IX: the raft is told by the people on it." },
                { 336, "Chapter X: the ball game is told by the people playing it." },
                { 335, "Chapter X has its own places: the snow pass, the plaza of the wind, the storehouse, the pyramid and the army on the road." },
                { 334, "Chapter X is finished: small fixes all through it." },
                { 333, "Chapter X: the last night before the siege is rewritten." },
                { 332, "Chapter X: the way back through Aldent's army is rewritten." },
                { 331, "Chapter X: the long road home is rewritten." },
                { 330, "Chapter X: Lord Aldent makes Mateo pay." },
                { 329, "Chapter X: the end of the fight on the pyramid is rewritten." },
                { 328, "Chapter X: the fight with Lord Aldent is rewritten." },
                { 327, "Chapter X: the fight with Durgan is rewritten." },
                { 326, "A small fix on the pyramid stair." },
                { 325, "Chapter X: the survivors, the plaza and the pyramid stair are rewritten, and Hildergrant joins the crew after 10-6." },
                { 324, "Chapter X: Kanek's confession, the race east and the empty city are rewritten, and Noct joins the crew after 10-5." },
                { 323, "Chapter X begins with a whole day off: the steam bath, the market, a ball game, and a night in Mazātl's garden." },
                { 322, "Chapter X is 12 missions long, not 16. If you were inside it, your place has moved with you." },
                { 321, "Chapter IX has its own places: the cloud forest, the burned village, the flooded forest, the floating city and the sacred lagoon." },
                { 320, "Chapter IX is finished, with small fixes to Mateo's clothes in earlier chapters." },
                { 319, "Chapter IX: Ari's homecoming, a second night by the fire, and the way home are rewritten." },
                { 318, "Chapter IX: the sacred lagoon and Captain Carrasco are rewritten, and Mateo joins the crew after 9-8." },
                { 317, "Chapter IX: the river warriors and Queen Jaci's scenes are rewritten." },
                { 316, "Chapter IX: Mateo's night by the fire is rewritten." },
                { 315, "Small fixes in Chapter VIII's story." },
                { 314, "Chapter VIII has its own places: the high road, the tent, the bridge, the city in the clouds." },
                { 313, "Stages 9-1 to 9-3: the river, and the tiger who walks behind." },
                { 312, "Chapter IX is shorter: 11 missions instead of 16." },
                { 311, "Garrick has more to say: a night at the forge in stage 11-10, new Hearth lines, and his weapon is the Cindermane Anvil Shield." },
                { 310, "Kusi joins you after stage 8-12." },
                { 309, "Stage 8-9: there was a Weaver before. Stage 8-10: what a war would cost." },
                { 308, "Stage 8-8: the leopard who can't stop smiling." },
                { 307, "Stage 8-7: the city in the clouds." },
                { 306, "Stage 8-5: what Tlachi shouts at the mountain." },
                { 305, "Mapach joins you after stage 8-6, with letters from home." },
                { 304, "Stage 8-3: Lord Aldent, at last." },
                { 303, "Stages 8-1 and 8-2: the long way south." },
                { 302, "Chapter VIII is shorter: 12 missions instead of 19." },
                { 301, "Stage 7-10: a father talks through a closed door." },
                { 300, "Stage 7-9: Tezca asks the council who really pays the tribute." },
                { 299, "The Sunwheel is now called the Sunstone: nobody in Tonatitlan has ever seen a wheel." },
                { 298, "Lanu joins you after stage 7-6." },
                { 297, "Chapter VII: a shark in the swamp, a hermit in a tree, and the truth about the Sunstone." },
                { 296, "Xook Chak joins you after stage 7-3." },
                { 295, "Chapter VII is shorter: 10 missions instead of 17." },
                { 294, "Stage 4-1 has a new scene after the fight: the boys talk by the fire." },
                { 293, "Chapter VI: small fixes to its story." },
                { 292, "Kanek joins you after stage 6-11." },
                { 291, "Stage 6-6: nobody should laugh at the lion. Stage 6-9: Tzayul wakes a whole city." },
                { 290, "Stage 6-8: Mazātl comforts the lion who spared him." },
                { 289, "Pizo joins you after stage 6-7." },
                { 288, "Stage 6-5: Atlaco teaches Tezca how tribute works. Stage 6-6: a prince like nobody they have seen." },
                { 287, "Stage 6-3: Kanek shows what he can do, and what he doesn't write down." },
                { 286, "Stage 6-4: Pizo's ten strokes, and what the steel is for." },
                { 285, "Stages 6-1 and 6-2: why you go to Chalchapan, and how you find Pizo." },
                { 284, "Chapter VI is shorter: 11 missions instead of 18." },
                { 283, "Chapter V: small fixes to its story." },
                { 282, "Stage 5-11: Tlachi gets his friend back, and Tezca tells his father about Neli." },
                { 281, "Stage 5-10: Tezca asks for the shard with the words from the hidden painting." },
                { 280, "Elden joins you after stage 5-9." },
                { 279, "Nilo joins you after stage 5-8, and finds the way through the old kings' tombs." },
                { 278, "Chapter V: you meet both of Neli's teachers in one mission, 5-7." },
                { 277, "Stage 5-6 is clearer: where Elden is, and why the king won't let him go." },
                { 276, "Stages 5-4 and 5-5 have clearer scenes and better backgrounds." },
                { 275, "Tavi joins you after stage 5-3." },
                { 274, "Stage 5-2: Tezca leaves Tlachi behind on purpose, and Ari has a stranger clue." },
                { 273, "Stage 5-1 is clearer about where Elden went and why you follow." },
                { 272, "Chapter V is shorter: 12 missions instead of 18." },
                { 271, "Breno shows what he can do in 4-15, and the spy with the nailed boots is caught in Chapter XI." },
                { 270, "Breno joins you after stage 4-15." },
                { 269, "New art: Tetzcatlan, the evening council and the Iron-Stung Boar." },
                { 268, "Characters stay in a scene until it ends, and leave only when the story says so." },
                { 267, "Xico joins you after stage 4-13." },
                { 266, "Stages 4-11 and 4-12 are clearer." },
                { 265, "Stage 4-10 has longer scenes." },
                { 264, "Stages 4-7 to 4-10 have better backgrounds." },
                { 263, "The panther of 4-5 and 4-12 is called the Shadow Panther." },
                { 262, "Stages 4-4 to 4-6 have better backgrounds." },
                { 261, "Stage 4-3 has a longer scene." },
                { 260, "Stage 4-1 has a longer scene." },
                { 259, "Chapter IV is shorter: 15 missions instead of 22." },
                { 258, "The council after stage 1-1 is shorter." },
                { 257, "Chapter I is clearer: five scenes have better lines." },
                { 256, "Chapter II is clearer: six scenes have better lines." },
                { 255, "Chapter III is clearer: five scenes have better lines." },
                { 254, "Ollin joins you after stage 3-12." },
                { 253, "Stage 3-11 says plainly what the shards can do." },
                { 252, "Stage 3-10's report fits the new story." },
                { 251, "Stage 3-9 has longer scenes." },
                { 250, "Stage 3-8 has a longer scene." },
                { 249, "Tzayul joins you after stage 3-7." },
                { 248, "The boss of 3-6 and 11-9 is called the White Warrior." },
                { 247, "Stage 3-5 has a longer scene." },
                { 246, "Stage 3-4 has a longer scene." },
                { 245, "Stage 3-3 is a new scene, Tzayul's Warning." },
                { 244, "Stage 3-2 has a new background." },
                { 243, "Stage 3-1's scene fits what happened at the end of Chapter II." },
                { 242, "Chapter III is shorter: 12 missions instead of 17." },
                { 241, "The Great Regatta: Ari's event, with two scenes and the Fast Water game. It opens 18 February 2027." },
                { 240, "Campaign fights are about a third shorter." },
                { 239, "Stage 2-10 is a boss fight against Captain Becerro." },
                { 238, "Thane is in stage 2-9." },
                { 237, "Stages 2-4, 2-5 and 2-9 have new backgrounds." },
                { 236, "Thane is in stage 2-8." },
                { 235, "Stage 2-6 opens with a shorter scene." },
                { 234, "Thane joins you after stage 2-7. Stages 2-4 and 2-7 have longer scenes." },
                { 233, "Stage 2-5 has a longer scene." },
                { 232, "Stage 2-3 is on a jungle path, and the crew sees its first wheels." },
                { 231, "Stage 2-2 shows the dock and the far shore." },
                { 230, "Stage 2-1 has its own background and a quiet goodbye." },
                { 229, "Chapter II is shorter: 10 missions instead of 16, with shorter fights." },
                { 228, "Stage 1-9 has a new beast. The Chinampa Fields open after 1-5 and Ascension after 1-7." },
                { 227, "The enemies in stage 1-1 have a quarter of their health." },
                { 226, "Stages 1-4, 1-8 and 1-9 each hint at who is coming." },
                { 225, "Every hero who joins in Chapter I has his own warm line for you." },
                { 223, "The council scene moved from the opening to after stage 1-1. Stage 1-10 has a boss, and Bram joins you when you win." },
                { 222, "Heroes now join you as mission rewards: Tlachi and Reyn after 1-2, Renzo after 1-6 and Cuica after 1-8." },
                { 221, "Stage 1-11 opens in the palace hall, and two lines in 1-10 are clearer." },
                { 220, "Stage 1-9 shows Garrick's forge, and Breno has a short scene after it. One line in 1-8 is clearer." },
                { 219, "Stages 1-7 and 1-8 show Elden's school." },
                { 218, "Chapter I's fights from 1-4 on are about half as long and easier to win. Stage 1-6 ends with the herbs delivered." },
                { 217, "Chapter I is shorter: 11 missions instead of 16. Stage 1-5 is easier and has a short scene after it." },
                { 216, "Stage 1-4 is easier, and its clinic is at Renzo's own stall." },
                { 215, "The palace halls and the farm scene have the right backgrounds, and two lines in the opening and stage 1-3 are clearer." },
                { 214, "Stage 1-2: Tochin comes along, and the wounded beast is looked after." },
                { 213, "Stage 1-1: the market scene is a little shorter, and three lines are clearer." },
                { 212, "Stage 1-1: townsfolk run through the market. Stage 1-2: people run from the canal gardens. Stage 1-4: a hurt farmer is treated at the clinic, clearer lines, and the herb plots have their own background by day." },
                { 211, "Stage 1-5 is a little easier, in line with the fights around it." },
                { 210, "Stage 1-2: the guest loft shows by daylight, two lines match it, and the fight can be won with a brand-new team." },
                { 209, "Tlachi's Practice Tepoztopilli is edged with real obsidian, as his pictures show." },
                { 208, "Elden now carries the Marrowroot Glyph Slab, and his Ultimate is Glyphs of Renewal." },
                { 207, "Xook's Saltjaw Tooth-Blade is foreign steel off a trade canoe, as his picture shows." },
                { 206, "Seven general weapons have new names that fit Tonatitlan, such as the Obsidian-Fang Greatblade and the Ceiba-Heart Shield." },
                { 205, "Xico is now War Captain of Tlaxcatlan, and the Wolfsteel Saber is now the Wolf-Tooth Blade: steel is foreign here." },
                { 204, "The council chamber is open to the sky in every chapter, and the old name Jade Canopy is gone from Tezca's title and Nilo's lines." },
                { 203, "The opening and stage 1-1 are tightened, and 1-1 is now one wave with softer hits, so the first lesson can't lose a hero." },
                { 195, "The towers and the Serpent Roots are rebuilt for the whole game: floors climb to level 100, each a real fight for a team of its level. Every fifth tower floor pays more gems, and summon tickets from floor 10. Better relics from 3 floors deep." },
                { 194, "Ari Riverdrum is now the gift for finishing Act 1. Lin Yunshan becomes a limited hero with his own banner and weapon banner from 18 March." },
                { 193, "The Night of the Weighing is in: Kemmet's event, with six scenes, fifteen fights, five new enemies, a store and a new mini-game, Balance the Scales. It opens on 21 January (TEST MODE opens it now)." },
                { 192, "Monsters look cleaner in battle: their edges no longer sparkle." },
                { 191, "New pictures for the Ashmaw Direwolf, Thornback Boar, Abyssal Stormdrake and Quetzal, who has his own battle figure now. Feather Catch and the festival have their painted backgrounds." },
                { 190, "Xico, Mateo, Bram, Reyn, Kanek and Tzayul have a full-body picture for every feeling in the campaign, with the six new ones: teary, yelling, determined, grieving, awe and frightened." },
                { 188, "Seven old pictures are gone from the art viewer, and the tower's Quetzal has a new name." },
                { 187, "Tochin, Mazātl and Tlachi have a full-body picture for every feeling in the campaign, with the six new ones: teary, yelling, determined, grieving, awe and frightened." },
                { 186, "The Dawnfeather Festival is new: The Night of No Feathers, with its own thieves and sky serpents, three goals in every fight, and a new Feather Catch. Your Sunfeathers and what you bought stay." },
                { 185, "Two story pictures keep every face clear of the text box." },
                { 184, "The first six full-screen story pictures are in: the prologue, 7-17, 10-13, 11-7, 11-27 and 11-30." },
                { 183, "The campaign is ready for full-screen story pictures: 20 big moments, each shown once its picture is in Resources/Story/Pictures." },
                { 182, "Tezca has a full-body picture for every feeling in the campaign, with six new ones: teary, yelling, determined, grieving, awe and frightened. The stone heads of 7-5 are jaguars." },
                { 181, "11-27, The Sunstone, is a fight now: take up Huemac's jade blade and face Lord Aldent, one on one." },
                { 180, "Trial fighters: borrow a hero for a campaign fight from 1-4 on. In six big story fights the story picks the fighter, and he fights on loan if yours isn't ready. Bram now faces Durgan alone at 6-17." },
                { 179, "Fights take place on the HD-2D stage, and the heroes are evened out: Afflictors and eight others are stronger, Tezca and Ari a little weaker." },
                { 178, "Real pictures for 20 campaign enemies, who now stand freely in battle." },
                { 177, "Eight new campaign enemies, each with a rule of its own, and every region has its own beasts." },
                { 176, "The new battle balance: heroes go to level 60 in Act 1 and 100 in Act 2, enemies grow as fast as heroes do, healing and shields are smaller on both sides, and every campaign fight is set for a team of its own level." },
                { 175, "The lodge is now the Hearth: the Honey Treat says where to give it." },
                { 174, "Nsaku's card shows his name (it still said Griff)." },
                { 173, "Small wording fixes across the city: Tlachi's gate pin, and Breno's and Renzo's bond stories." },
                { 172, "The later forms carry their young selves' new names: Mazātl Pahtli, Tochin Meztli, Tlachi Tepan and Tzayul Quetzalli; the Gate Warden carries a tepoztopilli." },
                { 171, "Kemmet and Lin have bond stories of their own, new city scenes and final scenes. Lin practises his sword forms on the temple plaza at dawn." },
                { 170, "Vesper, Ari, Aurelian and Caelum have new stories and final scenes that fit the campaign. Ari has bond stories of his own: Enough for Nine, The Caiman and Verse Thirty." },
                { 169, "Corin is now Huo An and Toma is now Ming (Ye Ming). Huo and Kesh have new stories and final scenes." },
                { 168, "Nsaku, Thane, Lumen and Toma have new stories and final scenes, and Lumen's arrival scene is new." },
                { 167, "Suamo has his own bond stories: The Guest's Cob, What It's Worth and Small Offerings. His guest house opens in the north ring." },
                { 166, "Lucien, Noct and Ishan have new stories: each of them walked away from Aldent's company. Noct has greetings of his own." },
                { 165, "Ozric is now Acoatl Tolin, a marsh curer from the lake's southern reedbeds, with new bond stories." },
                { 164, "Tezca's feather gift in A Prince's Promise has a new reason: his mother made it." },
                { 163, "Finn is now Xook Chak, a native reef raider with the Saltjaw Tooth-Blade." },
                { 162, "Kusi has his own bond stories: The Third Bridge, Way-Station Soup and A Knot for Lunch." },
                { 161, "Kusi counts llamas, not sheep, and two of his tap lines are new; the campaign has torches, curtains and doorways in the mountains and the siege." },
                { 160, "Marrek is now Kanek Ha', a Gulf-coast smuggler with a tally book and his father's star-reading cord." },
                { 159, "Nilo has his own bond stories: Eleven Yellows, Under the White and One Hand-Width a Day." },
                { 158, "Nilo is now Nilo Tlacuilo; guava, not mango; the tavern keeper; a pine-splint flame; a plastered wall; a doorway" },
                { 157, "Kael is now Mateo de Triana, a duelist from Seville." },
                { 156, "Cacao beans are worth more now: every price and reward is a tenth of what it was (a battle pays about 100 beans, Atole costs 60), and your beans were divided by 10 too, so nothing is lost." },
                { 155, "Xico has his own bond stories: Honest Insults, A Farmer's Year and Twelve." },
                { 154, "Xico is now Xico Ocelotl (ocelotl is Nahuatl for ocelot)." },
                { 153, "Features now open at the story moment that explains them, introduced by heroes you have met. The daily dungeon is now the Serpent Roots, and move-levelling items are Painted Codices and Old Codices." },
                { 152, "Bartholomew's stories now fit the campaign: bound by Cacamatl, then by Aldent, and freed at the siege." },
                { 151, "Tzayul has his own bond stories: A Tough Crowd, Feathers and The Back Row." },
                { 150, "Tzayul is now Tzayul Quetzalli (precious feather). The heralds' loft holds drums, not bells, and the city's birds are doves." },
                { 149, "Hildergrant's stories now fit the campaign: a trader from across the Ashen Sea, one step ahead of Aldent's sails." },
                { 148, "Money is now cacao beans, the real money of the Aztec markets (\"beans\" for short). Same amounts, new name and icon. The farm's cacao crop is now cacao pods." },
                { 147, "Pizo has his own bond stories: Six for the Dock, The Fifth Stone and A Nose for Lies." },
                { 146, "Pizo is now Pizo Tollin (Tollin is Nahuatl for the tule reed; Pizo comes from pezotli, the coati)." },
                { 145, "Tlachi keeps a painted gate book and carries a practice tepoztopilli, the Canopy's broad-bladed spear." },
                { 144, "Tavi has his own bond stories: First with the News, The Long Way Round and Straight Folds." },
                { 143, "Tavi is now Tavi Paynal (Paynal, \"the hastener\", after the palace runners), and his alarm is the runners' conch: Sound the Alarm, Dawnconch Blast and the Dawnconch Alarm Staff." },
                { 142, "Jasper is now Mapach Tlapan (mapachtli is Nahuatl for raccoon; Tlapan, \"on the rooftop\"), the city's own courier of painted and spoken messages." },
                { 141, "Garrick is now Tonatitlan's own smith, and his stories follow: copper and bronze, and the old chief's war." },
                { 140, "Breno's bond stories now match the story: his sun-disc is an offering token, and his purse holds cacao beans." },
                { 139, "Cuica has his own bond stories: The Sweeping, The Flinch and The Thirteenth Try." },
                { 138, "Elden is now a teacher of the calmecac, and his stories and bond stories follow Aztec teaching: painted books, practice boards and the house of song." },
                { 137, "Lanu has his own bond stories: Off My Plants, Things That Glow and The Good Hour." },
                { 136, "Renzo has his own bond stories: First Customer, The Back of the Stall and Twenty-Three." },
                { 135, "A tap line of Renzo's now says \"somebody who skipped breakfast\"." },
                { 134, "Tochin and Mazātl have new surnames: Tochin Meztli (meztli is Nahuatl for moon) and Mazātl Pahtli (pahtli means medicine)." },
                { 133, "Ollin has his own bond stories: The Guest Loft, Counted Twice and First Rain." },
                { 132, "Ollin's evening greeting now has him counting everyone back through the palace doors." },
                { 131, "A line of Tlachi's in Marrek's bonus story now says the palace." },
                { 130, "Hector is now Cuetlachtli Tepan, and goes by Tlachi (cuetlachtli is Nahuatl for wolf; Tepan means \"on the wall\"). His first scene now says his father sells cacao and keeps the West Gate." },
                { 129, "Mazātl's bond stories now match the story." },
                { 128, "Linden is now Mazātl Fernbrook (mazātl is Nahuatl for deer)." },
                { 127, "Pip is now Tochin Jadebloom (Tochin is Nahuatl for rabbit)." },
                { 126, "Pip's bond story now matches the story." },
                { 125, "Reyn's bond stories now match the story: he comes from the dry country to the north." },
                { 124, "Bram's bond stories now match the story: he is still the Pit's champion." },
                { 123, "Tezca's bond stories and lines now match the story: he is the prince, and Huemac is the Great Chief everywhere." },
                { 122, "Chapter XI now shows its name, The Siege of Tonatitlan, on the campaign map." },
                { 121, "Bound from Beyond: a new Shop tab where Beyond Threads from the campaign (12 per chapter finished) buy Corin, Sir Lucien and Lumen and their weapons, with an arrival scene for each hero." },
                { 115, "Griff is now Nsaku Tlecuil, the Laughing Freeman: born in the Kingdom of Kongo, enslaved by the Spanish, and free in Tonatitlan since he escaped Aldent's first voyage. His chain flail is the chain that once held him." },
                { 114, "Lumen is now a summoned hero from Madagascar, who calmed his village with music through the Foosa raids. Stage 1-9 is Cuica's Dance." },
                { 110, "Linden is redesigned as Linden Fernbrook: little antlers, a teal cape and a staff crowned with fern fronds (the Fernbrook Staff). His daisies are marigolds now." },
                { 108, "Pip is redesigned as Pip Jadebloom: bronze armour, an obsidian Lucky Blade and a jade flower emblem. Clover Charge is now Bloom Charge, he dreams of becoming an eagle warrior, and squires are shield-bearers now (Hector too)." },
                { 102, "Young Ollin is now a 3-star hero (his adult form is 4-star)." },
                { 55, "Lines that named the world Aetherweave are reworded." },
                { 56, "The Seal status: Noct, Jasper, Ozric and Vesper seal, and some monsters and bosses seal back." },
                { 57, "Cleanse and Ward (Toma, Corin, Tezca) and Burn (Durgan, Kael, Garrick, Hildergrant)." },
                { 58, "Kemmet Lastlight, 5-star Arcane Controller, and his banner The Night of the Weighing (from 21 Jan 2027)." },
                { 59, "Weapon banners: Tezca's Sunfang Forge, Kemmet's Forge of the Last Hour, and the standard Fangforge Armory from 21 Jan." },
                { 60, "The Chinampa Fields farm: crops, the Palace Kitchen and the Tianguis. Dishes replace Wild Tonics; the Shop sells Atole and a Seed Crate." },
                { 62, "Farm fixes: the Lodge beds follow the fields and the seed note is clearer." },
                { 63, "Young Tezca, the prince: new games start with him, Pip and Linden, and stages 1-1 to 1-3 are re-tuned for three heroes." },
                { 64, "Hero forms stay in step with the content file, and the prince gets his Ascension milestones." },
                { 66, "The standard banner is renamed Sunweaver Chronicle: Dawn Breaks." },
                { 67, "Class and personality are separate: each hero takes his new personality (Cheerful, Stoic, Brooding, Fierce, Suave, Gracious, Honorable, Roguish)." },
                { 68, "Heroes whose personality changed keep the greetings they recorded, so the words match the voice." },
                { 69, "Bond goes to 10 once Act 2 starts (Tezca, the prince, Linden and Pip stop at 5); the first fight is coached in 3D; story scenes get Auto and text-speed buttons." },
                { 70, "Dawnfeather's Call features Thane, Nsaku and Marrek as its rate-up 4-stars." },
                { 71, "The standard banner is renamed Sun Codex: Dawn Breaks." },
                { 72, "Rarity changes: Linden, Brannoc and Nsaku are now 3-star and Kesh is 4-star, with their signature weapons to match. Kesh takes Nsaku's place as a Dawnfeather's Call rate-up." },
                { 73, "Corin is now 4-star, with his signature weapon to match." },
                { 74, "Tavi Fleetfoot joins: a 4-star Solar Striker in the standard banner, with his Dawnbell Alarm Staff. The prologue's runner is Tavi." },
                { 75, "Renzo Maiz joins: a 3-star Solar Healer in the standard banner, with his First Fruits Basket." },
                { 84, "Breno has his three bond stories: Heads or Tails, Fell Off a Cart, and An Honest Purse." },
                { 85, "Thane, Lumen, Garrick, Corin and Kesh have their three bond stories each." },
                { 83, "Young Hector's bond stories reword three lines for a shield-bearer, Noct's weapon and Marrek's bonus story get his lute right, Brannoc sells Atole, and the seven newest heroes have farm specialties." },
                { 82, "New games start with the prince, Pip and Linden in projects brought up to date by an update too, and the Sunfang Forge's 4-star rate-up lists Kesh's darts instead of Nsaku's (now 3-star) weapon." },
                { 81, "Six voice lines per hero (two taps, summon, battle cry, knockout, victory): greetings and the other taps are text, summon lines are shorter, and voice is imported at 22 kHz." },
                { 86, "Ollin, Steward of the Guest Loft (4-star Arcane Guardian), joins the standard banner." },
                { 96, "The story has been retold from the start: the new Chapter 1, The Rising Sun, replaces the old campaign. Your story progress restarts; heroes, gear and currency stay." },
                { 95, "Suamo gets his Milestones, The Golden Vow, and his profile. The old stage 5-3 is gone, and Garrick now shows you the Fangforge." },
                { 94, "Brannoc is reborn as Suamo, Keeper of the Golden Lake: a 4-star Tide Tank with his Gold-Leaf Sun Shield. If you owned Brannoc, Suamo keeps his level, bond and progress." },
                { 93, "Kusi joins: a 4-star Arcane Healer in the standard banner, with his Chasqui's Knot-Cord." },
                { 92, "Aurelian's story is retold: a prince of France who lost his court to a revolution and his father to the sea." },
                { 91, "Sixteen heroes greet you in their own words now, morning to night." },
                { 90, "Cuica Emberstep (3-star Ember Support), the fire festival's star dancer, joins the standard banner. His Bonfire Mitote leaves the crew Fire-kissed: their attacks can Burn." },
                { 89, "Xico Notchear (4-star Verdant Duelist), war captain of the Maizecrown, joins the standard banner with his Notchear War Spear." },
                { 88, "Ari Riverdrum (5-star Tide Support) arrives with The Great Regatta, his limited banner, and the Forge of the Riverdrum for his Riverdrum Steering Oar." },
                { 87, "The daily login gives 300 Aether Gems (was 500): Weekly Quests now add 500 gems and a Summon Ticket a week." },
                { 80, "Lanu Hollowbough (3-star Arcane Afflictor) and Pizo Reedwhistle (4-star Tide Striker) join the standard banner, with the Nightbloom Thorn-Gourd and the Twin Shallows Spears." },
                { 79, "Breno, the Bridled Bandit, joins: a 3-star Verdant Specialist in the standard banner, with his Obsidian Bolas." },
                { 78, "Pip is a Striker now: Bloom Charge is one heavy blow and his Lucky Blade is a Striker weapon. Tzayul Verdance joins: a 3-star Verdant Support in the standard banner, with his Herald's Practice Staff." },
                { 77, "Nilo Sunfleck joins: a 4-star Verdant Specialist in the standard banner, with his Sunspot Mural Disc." },
                { 76, "Hector is 16 now: a shield-bearer at the west gate, with new art, moves, lines and his Practice Halberd. He keeps his class, element, bond and progress." },
            };
            var lines = new List<string>();
            foreach (var kv in notes) if (kv.Key > from && kv.Key <= ContentVersion) lines.Insert(0, "• " + kv.Value);
            if (lines.Count > 8) { int more = lines.Count - 8; lines.RemoveRange(8, more); lines.Add("• …and " + more + " earlier change" + (more > 1 ? "s" : "") + "."); }
            if (from < 55) lines.Add("• " + LegacyNote(from) + ".");
            return "Content " + from + " → " + ContentVersion + ":\n" + string.Join("\n", lines.ToArray());
        }

        /// <summary>The old one-step note, for projects from before version 55.</summary>
        static string LegacyNote(int from)
        {
            return (from == 64 || from == 65 ? "This version renames the standard banner Sunweaver Chronicle: Dawn Breaks" : from == 63 ? "This version keeps each hero's form settings in step with the content file and adds the prince's Ascension milestones" : from == 62 ? "This version adds young Tezca, the prince: new games start with him, Pip and Linden, Bram and Hector fight stage 1-1 as guests, and stages 1-2 and 1-3 are re-tuned for three heroes" : from == 61 || from == 59 ? "This version adds the prince and the Chinampa Fields farm (new games start with the prince, Pip and Linden). Farm dishes replace Wild Tonics (the Shop sells Atole and a Seed Crate, the event shop rare seeds)" : from == 54 ? "This version rewords the last chapter recap for the new name" : from == 53 ? "This version renames the game Sunweaver: Threads of Dawn (title screen, app name and the standard banner, now the Sunweaver Chronicle)" : from == 52 ? "This version simplifies Totems: every rank costs 10, every duplicate gives 10 (one rank), and the Totem Hall sells Bronze, Silver and Gold Totems at one price (10 for 100 gems, or one for 300 gold)" : from == 51 ? "This version adds the heroes' recorded voice lines and updates the lines that changed with them: Elden's, Toma's and Bram's tap lines, and new greetings for Elden, Linden, Corin, Brannoc and Nsaku" : from == 50 ? "This version replaces the placeholder costumes with the new outfits: 61 costumes for all 29 heroes, locked until future events (test mode opens them all)" : from == 49 ? "This version retitles Reyn's third story episode to Red Fletching" : from == 48 ? "This version renames Reyn's ultimate to Mirage Stampede, to match his new ultimate video" : from == 47 ? "This version gives the standard banner new art" : from == 46 ? "This version adds a picture menu to the art viewer: full body, portrait, expressions, ultimate video, classic art and reference sheets" : from == 45 ? "This version revises a line of Itzel's about the Totem Hall" : from == 44 ? "This version opens ascension at stage 1-5 (was 2-2), explained by Itzel" : from == 43 ? "This version gives battles the new hero portraits (from the full-body art) in place of the old painted art" : from == 42 ? "This version adds a whoosh as each 5-star ultimate video starts" : from == 41 ? "This version adds full-body art for every hero: the Heroes tab and story scenes show the upper half" : from == 40 ? "This version gives every hero a new menu portrait from their expression art; battles keep the painted art" : from == 39 ? "This version stages the story: characters walk, run and leap onto the scene above the new text box, show their feelings, and leave when they are done" : from == 38 ? "This version adds expression portraits: every hero now shows 8 emotions in story scenes, and Garrick, Lumen, Thane, Bram, Corin and Kesh get their portraits" : from == 37 ? "This version gives Kael a rapier: the Emberclaw Rapier replaces his katana" : from == 36 ? "This version makes Bram a crocodile: Bram Mudjaw, with Tail Slam, Death Roll Fists and the Mudjaw Knuckle Guards (placeholder portrait until his new art arrives)" : from == 35 ? "This version revises a line of Linden's in the market" : from == 34 ? "This version revises the market scene: Hector's halberd, Tezca introduces the Weaver, and Reyn scrapes his leg" : from == 33 ? "This version revises lines for Hector, Tezca and Ollin in the market and the palace" : from == 32 ? "This version shows the market at evening after the first battle" : from == 31 ? "This version revises a line of Tezca's in the market" : from == 30 ? "This version revises lines of Itzel's and Tezca's" : from == 29 ? "This version revises lines in the prologue and the market scene: eight Sunstone shards, Huemac calls Tezca rising sun, and Hector comes running" : from == 28 ? "This version rewrites the line where the priests arrive in the prologue" : from == 27 ? "This version updates two lines in the prologue" : from == 26 ? "This version rewrites the opening of the story: the Weaver is pulled through the Sunstone into Tonatitlan, Tezca asks your name, Huemac and the council react, and the first battle defends the market. Tezca now guides the tutorial" : from == 25 ? "This version gives limited banners an end date: when Dawnfeather's Call ends, Tezca joins the standard banner and his Sunfang Obsidian Claws the weapon pool, and the standard banner gets a wishlist 5-star" : from == 24 ? "This version adds signature weapons for Corin, Kesh, Thane, Lumen and Garrick, with placeholder icons" : from == 23 ? "This version adds five new heroes: Corin Ashvale (3-star Ember Healer), Kesh Sandmaw (3-star Solar Afflictor), Thane Mossback (4-star Verdant Guardian), Lumen Pell (4-star Arcane Support) and Garrick Cindermane (4-star Ember Guardian), with placeholder portraits" : from == 22 ? "This version gives Sir Lucien's ultimate a lance charge that damages an enemy, caps shields at half a unit's max HP, and makes bosses grow stronger when a fight drags past 40 rounds" : from == 21 ? "This version makes Sir Lucien sturdier and stronger so he can hold his own against campaign bosses" : from == 20 ? "This version rebalances battles for the new rows: chapter 2-3 campaign stages, the top floors of the Prism Spire and the last floors of the Wyrmroot Depths are a little harder" : from == 19 ? "This version changes the Arrow Line formation's back-row bonus to +6% ATK and +8% healing" : from == 18 ? "This version adds front and back rows to battles: two formations (Shield Wall and Arrow Line), enemies that mostly hit your front row, melee reach, and new sweep, pierce and snipe moves" : from == 17 ? "This version adds the \"previously in Aetherweave\" recap shown after a few days away" : from == 16 ? "This version adds the story-so-far recap and a free bonus story for each of the six bound heroes, opened by beating them in the campaign" : from == 15 ? "This version adds icons for battle status effects and bonus stories for the six bound heroes" : from == 14 ? "This version makes Interact hearts 15 a day shared by all heroes, with at most 5 from each hero" : "This version adds the new player tutorial and grows the campaign to five chapters (30 stages, new elite monsters, six bound heroes and the Moth Weaver)" + (from < 13 ? ". It also gives skills their own cooldowns (3 to 5 turns), makes a ten-summon cost 1,000 gems with every gem reward scaled to match, and renames Rowan to Linden" : "") + (from < 12 ? ". It also gives every shop counter its own keeper: Hildergrant (Daily Deals), Ishan (Summoning), Brannoc (Supplies), Marrek (Exchange) and Elden (Totem Hall)" : "") + (from < 11 ? ", gives the Jadeheart Golem and Quetzal their own art, renames Noct's violin to a bone lute and fixes pronouns so every playable character is male" : "") + (from < 6 ? ", and turns archetypes into classes (Guardian, Striker, Afflictor, Controller, Support, Healer, Duelist, Specialist) with new moves, poison, paralysis, slows and counters, class weapons, and rebalanced battles" : "") + (from < 5 ? ", plus the title screen, ascension and the Totem Hall, the Fangforge weapon banner, relics and the Wyrmroot Depths" : "") + (from < 4 ? ", plus two battle towers, move levels, the Ember element and a 5% 5-star rate" : "") + (from < 3 ? ", plus the Dawnfeather Festival event, stamina, the 5-Star Selector and the Account screen" : "") + (from < 2 ? ", plus monsters, hero bosses, the Defend shield, the Shop and the Interact room" : "") + ", and makes Interact hearts 15 a day shared by all heroes (5 per hero at most)") + (from < 15 ? ". It also adds icons for battle status effects and bonus stories for the six bound heroes" : "") + (from < 18 ? ". It also adds front and back rows to battles" : "") + (from < 21 && from != 20 ? ". It also rebalances battles for the rows" : "") + (from < 26 ? ". It also rewrites the opening of the story, with Tezca as your guide" : "");
        }

        [MenuItem("Aetherweave/Setup/Apply Content Update", false, 102)]
        public static void UpdateMenu() { Update(true); }

        /// <summary>Adds the newest default content to an existing project without touching heroes, hero stories, banners or battle rules.</summary>
        public static void Update(bool interactive) { Generate(interactive, false); }

        // ---------- JSON shape ----------
        [Serializable] public class JChoice { public string text, reply, jump; }
        [Serializable] public class JLine { public string kind, speaker, text, name, label, bg, emotion, enter, exit, from, to, at, react; public List<JChoice> choices = new List<JChoice>(); }
        [Serializable] public class JStory { public string id, owner, title, background, summary; public int episode; public List<JLine> lines = new List<JLine>(); }
        [Serializable] public class JChar { public string formOf, formLabel; public int formOrder; public bool adult, child, noSummon, unreleased, skillCounterAll, ultHealModeCleanse, act2Pool; public int ultHits; public float ultAllyHeal, skillCounterAlly, skillWinds, skillLostTurnEnergy, skillRot; public bool skillShockBosses; public string id, name, fullName, title, element, role, weapon, personality, quote, skillName, skillType, ultName, ultType, reach, attackRow, skillRow, ultRow; public float hpMod, atkMod, defMod, ultStrike, skillSeal, sealEnergy, skillBurn, ultBurn, ultFireKiss, ultJudge, ultJudgeBonus, skillRegrow, ultRegrow, ascSkillRegrow, ultPower, ultCost; public bool ascStartWard, ascRegrowSave, storyHero; public int skillRegrowTurns, ultRegrowTurns, ascSkillRegrowTurns; public bool skillSealOnly, skillCleanse, skillWard, ultCleanse, ultWard; public int spdMod, ultSeal; public int rarity; public bool limited; public float voicePitch; public List<string> tapLines = new List<string>(); public List<string> greetings = new List<string>(); public List<JCostume> costumes = new List<JCostume>(); }
        [Serializable] public class JCostume { public string id, name; }
        [Serializable] public class JEnemy { public bool cutout, threadbound; public string id, name, element, hero, trait, desc, art, special; public float[] tint; public float hpMul, atkMul, defMul = 1, traitChance, traitPower; public int speed, tier = 1; public bool boss, back, ultSeal; }
        [Serializable] public class JWave { public List<string> enemies = new List<string>(); }
        [Serializable] public class JStage { public string id, name, intro, outro, place, soloHero, requiredHero, excludeTeamOf, of; public float winAt; public List<string> loans = new List<string>(), joins = new List<string>(), joinLines = new List<string>(); public int chapter, level; public float power, attack; public bool boss; public List<JWave> waves = new List<JWave>(); }
        [Serializable] public class JShopItem { public string id, name, desc, kind, section, currency, icon, costume; public int price, amount = 1, fangs, dailyLimit, lifetimeLimit; }
        [Serializable] public class JMission { public bool afterGame; public string id, name, kind, desc, scene, bg, intro, outro, goal, place; public int level, stamina, currency, tickets, gems, goalReward; public float power, attack; public List<string> loans = new List<string>(); public List<JWave> waves = new List<JWave>(); }
        [Serializable] public class JReward { public int score, amount, level; public bool clean; public string kind; }
        [Serializable] public class JMini { public string name, kind; public float seconds = 30; public List<JReward> rewards = new List<JReward>(); }
        [Serializable] public class JFloor { public string title, formation; public int moves = 1, boosts, leaderBoosts; public int level; public float power = 1f, attack = 1f; public string element; public List<JWave> waves = new List<JWave>(); public List<JReward> rewards = new List<JReward>(); }
        [Serializable] public class JTower { public string id, name, subtitle, desc, background, music, rule; public int maxRarity = 4; public float[] accent; public List<JFloor> floors = new List<JFloor>(); }
        [Serializable] public class JEvent { public string id, name, subtitle, desc, startDate, endDate, needStage, hero, background, currencyName, currencyIcon, music; public List<string> talk = new List<string>(); public List<JMission> missions = new List<JMission>(); public List<JShopItem> store = new List<JShopItem>(); public JMini minigame; }
        [Serializable] public class JCode { public string code, kind; public int amount; }
        [Serializable] public class JShop { public int tonicXp = 400, treatBond = 60; public List<JShopItem> items = new List<JShopItem>(); }
        [Serializable] public class JGreet { public string personality, morning, afternoon, evening, night; }
        [Serializable] public class JBanner { public string id, name, subtitle, image, featured5, endDate, startDate, opensAfter; public List<string> featured4 = new List<string>(); public List<string> pool = new List<string>(); public bool limited, testOnly; }
        [Serializable] public class JContent { public List<JChar> characters; public List<JChar> lent = new List<JChar>(); public List<JEnemy> enemies; public List<JStage> secondFights = new List<JStage>(); public List<JStage> stages; public List<string> chapters; public List<JGreet> greetings; public List<JStory> stories; public List<JBanner> banners; public JShop shop; public List<JEvent> events; public List<JCode> redeemCodes; public List<JTower> towers; public List<JWeapon> weapons; public JWeaponBanner weaponBanner; public List<JWeaponBanner> weaponBanners; public JDungeon dungeon; public List<JBonus> bonusStories; public List<string> recaps; public List<string> retire; }
        [Serializable] public class JBonus { public string hero, stage, story; }
        [Serializable] public class JMod { public string kind; public float value; }
        [Serializable] public class JWeapon { public string id, name, type, owner, bestFor, desc, icon, cls; public bool any; public int rarity = 3, atk = 30; public bool pool = true; public List<JMod> mods = new List<JMod>(); }
        [Serializable] public class JWeaponBanner { public string id, name, subtitle, image, featured5, startDate, endDate; public bool limited; public List<string> featured4 = new List<string>(); }
        [Serializable] public class JDFloor { public int level, tierMin = 1, tierMax = 3, waves = 2, enemies = 3; public float power = 1f, attack = 1f; public string boss; }
        [Serializable] public class JDungeon { public string id, name, subtitle, desc, background, music; public float[] accent; public List<string> pool = new List<string>(); public List<JDFloor> floors = new List<JDFloor>(); }

        [MenuItem("Aetherweave/Setup/Generate Default Content", false, 100)]
        public static void GenerateMenu()
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameDatabase>(DbPath) != null;
            if (exists && !EditorUtility.DisplayDialog("Regenerate default content?",
                "This rebuilds characters, enemies, stages, stories, effects and configs from default_content.json and overwrites edits you made to those assets in the labs. Your own new assets are kept.", "Regenerate", "Cancel"))
                return;
            Generate(true);
        }

        [MenuItem("Aetherweave/Setup/Open Main Scene", false, 101)]
        public static void OpenScene()
        {
            if (File.Exists(ScenePath) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        // ---------- private content (Assets/Aetherweave/Private, kept off GitHub and out of public builds) ----------

        /// <summary>The private content file: heroes and banners in default_content.json's format, merged in when present.</summary>
        public const string PrivateContent = Root + "/Private/Shifts/forms.json";
        /// <summary>Where private heroes' assets go, so hiding the Private folder takes them out of a build.</summary>
        const string PrivateData = Root + "/Private/Data";
        [NoAutoStaticsCleanup] static readonly HashSet<string> privateIds = new HashSet<string>();
        [NoAutoStaticsCleanup] static readonly List<JBanner> privateBanners = new List<JBanner>();
        [NoAutoStaticsCleanup] static readonly HashSet<string> privateWeaponIds = new HashSet<string>();
        /// <summary>Public files the private content replaces (paths under Assets/Aetherweave): removed on every update when present.</summary>
        [NoAutoStaticsCleanup] static readonly List<string> privateRetire = new List<string>();

        static void MergePrivate(JContent c)
        {
            privateIds.Clear(); privateBanners.Clear(); privateWeaponIds.Clear(); privateRetire.Clear();
            if (!File.Exists(PrivateContent)) return;
            var p = JsonUtility.FromJson<JContent>(File.ReadAllText(PrivateContent));
            if (p == null) return;
            if (p.characters != null) foreach (var jc in p.characters) { c.characters.RemoveAll(x => x.id == jc.id); c.characters.Add(jc); privateIds.Add(jc.id); }
            if (p.banners != null) privateBanners.AddRange(p.banners);
            if (p.weapons != null)
            {
                if (c.weapons == null) c.weapons = new List<JWeapon>();
                foreach (var jw in p.weapons) { c.weapons.RemoveAll(x => x.id == jw.id); c.weapons.Add(jw); privateWeaponIds.Add(jw.id); }
                Folder(PrivateData + "/Weapons");
            }
            if (p.retire != null) privateRetire.AddRange(p.retire);
            Folder(PrivateData + "/Characters");
        }

        /// <summary>A hero's asset: under Private for a private hero.</summary>
        static string CharPath(string id) { return (privateIds.Contains(id) ? PrivateData : Data) + "/Characters/" + id + ".asset"; }

        /// <summary>The folder with a hero's Portraits, FullBody and Expressions: Private/Shifts for a private hero.</summary>
        static string ArtDir(string id) { return privateIds.Contains(id) ? Root + "/Private/Shifts" : Root + "/Art"; }

        /// <summary>The ids in the private content file (empty when there is none).</summary>
        public static List<string> PrivateHeroIds()
        {
            var l = new List<string>();
            if (!File.Exists(PrivateContent)) return l;
            var p = JsonUtility.FromJson<JContent>(File.ReadAllText(PrivateContent));
            if (p != null && p.characters != null) foreach (var jc in p.characters) l.Add(jc.id);
            return l;
        }

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static Sprite LoadSprite(string path)
        {
            if (!File.Exists(path)) return null;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null && (ti.textureType != TextureImporterType.Sprite || (AetherweaveImporter.NeedsReadable(path) && !ti.isReadable)))
            {
                AetherweaveImporter.ApplySettings(ti, path);
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>A hero's asset, filled from the content file.</summary>
        static CharacterData MakeHero(JChar jc, Dictionary<Element, BattleEffect> skillFx, Dictionary<Element, BattleEffect> ultFx)
        {
            var ch = Asset<CharacterData>(CharPath(jc.id));
            ch.id = jc.id; ch.displayName = jc.name; ch.fullName = jc.fullName ?? ""; ch.title = jc.title; ch.rarity = jc.rarity;
            ch.element = Parse(jc.element, Element.Ember); ch.weapon = jc.weapon;
            ch.personality = ParsePersonality(jc.personality); ch.quote = jc.quote; ch.role = Parse(jc.role, ClassInfo.Of(ch.personality));
            ch.child = jc.child; ch.formOf = jc.formOf ?? ""; ch.formLabel = jc.formLabel ?? ""; ch.formOrder = jc.formOrder; ch.adult = jc.adult; ch.unreleased = jc.unreleased;   // shifts: forms sharing one card
            ch.portrait = LoadSprite(ArtDir(jc.id) + "/Portraits/" + jc.id + ".png");
            ch.skill = new SkillData { name = jc.skillName, type = Parse(jc.skillType, SkillType.Strike), effect = skillFx[ch.element] };
            ch.ultimate = new UltimateData { name = jc.ultName, type = Parse(jc.ultType, UltimateType.Nova), effect = ultFx[ch.element] };
            ApplyRows(ch, jc);
            ApplyMods(ch, jc);
            ch.voicePitch = Mathf.Clamp(jc.voicePitch, 0.4f, 2f);
            ch.tapLines = new List<string>(jc.tapLines);
            ch.greetings = new List<string>(jc.greetings);
            ch.limited = jc.limited; ch.inGachaPool = !jc.storyHero && !jc.noSummon;   // noSummon: not on any banner yet (the prince)
            ch.act2Pool = jc.act2Pool;   // summonable only once Act 2 has started
            ch.costumes = new List<CostumeData>();   // filled from the JSON below (every build and update)
            ch.episodes = new List<StoryScene>();
            EditorUtility.SetDirty(ch);
            return ch;
        }

        /// <summary>A hero's battle-row data from the JSON: attack reach (Melee or Ranged) and the row habit of each move.</summary>
        static void ApplyRows(CharacterData ch, JChar jc)
        {
            ch.attackReach = Parse(jc.reach, AttackReach.Melee);
            ch.attackRow = Parse(jc.attackRow, RowAttack.None);
            ch.skillRow = Parse(jc.skillRow, RowAttack.None);
            ch.ultRow = Parse(jc.ultRow, RowAttack.None);
        }

        /// <summary>A hero's own stat tweak on top of rarity and class (hpMod/atkMod/defMod multipliers, 0 = none; spdMod adds SPD).</summary>
        static void ApplyMods(CharacterData ch, JChar jc)
        {
            ch.statModifiers = new StatModifiers
            {
                hp = jc.hpMod > 0 ? jc.hpMod : 1f, atk = jc.atkMod > 0 ? jc.atkMod : 1f, def = jc.defMod > 0 ? jc.defMod : 1f,
                speedBonus = jc.spdMod
            };
            if (ch.ultimate != null) ch.ultimate.strike = Mathf.Max(0f, jc.ultStrike);
            // seals (owner, 21 Dec): Noct's Dirge seals instead of paralyzing, Jasper's Pickpocket steals a skill, Ozric's hex may seal, Vesper's Eclipse seals all
            if (ch.skill != null) { ch.skill.seal = Mathf.Clamp01(jc.skillSeal); ch.skill.sealOnly = jc.skillSealOnly; ch.skill.sealEnergy = Mathf.Max(0f, jc.sealEnergy); }
            if (ch.ultimate != null) ch.ultimate.sealTurns = Mathf.Max(0, jc.ultSeal);
            // cleanse and ward (owner, 21 Dec): Toma's Lantern Glow cleanses, Corin's Kindled Mercy wards, Tezca's Dawnbreak Stampede does both
            if (ch.skill != null) { ch.skill.cleanse = jc.skillCleanse; ch.skill.ward = jc.skillWard; }
            if (ch.ultimate != null) { ch.ultimate.cleanse = jc.ultCleanse; ch.ultimate.ward = jc.ultWard; }
            // kit options: a counter stance that answers every hit, an ultimate that heals the team, a Gambit whose healing cleanses
            if (ch.skill != null) { ch.skill.counterAll = jc.skillCounterAll; ch.skill.counterAlly = Mathf.Max(0f, jc.skillCounterAlly); ch.skill.winds = Mathf.Clamp01(jc.skillWinds); ch.skill.shockBosses = jc.skillShockBosses; ch.skill.lostTurnEnergy = Mathf.Max(0f, jc.skillLostTurnEnergy); ch.skill.rot = Mathf.Clamp01(jc.skillRot); }
            if (ch.ultimate != null) { ch.ultimate.allyHeal = Mathf.Clamp01(jc.ultAllyHeal); ch.ultimate.healModeCleanse = jc.ultHealModeCleanse; }
            // burn (owner, 21 Dec): Durgan's Ironhide Cleave, Kael's Thousand Ash Petals, Garrick's Forgeheart charge, Hildergrant's All-In Inferno
            if (ch.skill != null) ch.skill.burn = Mathf.Clamp01(jc.skillBurn);
            if (ch.ultimate != null) ch.ultimate.burn = Mathf.Clamp01(jc.ultBurn);
            if (ch.ultimate != null) ch.ultimate.fireKiss = Mathf.Clamp01(jc.ultFireKiss);   // Fire-kissed (Cuica)
            // judgment (Kemmet, owner-kept twist): his Stasis ultimate judges enemies under half HP
            if (ch.skill != null) { ch.skill.regrow = Mathf.Clamp01(jc.skillRegrow); ch.skill.regrowTurns = Mathf.Max(0, jc.skillRegrowTurns); }
            if (ch.ultimate != null) { ch.ultimate.regrow = Mathf.Clamp01(jc.ultRegrow); ch.ultimate.regrowTurns = Mathf.Max(0, jc.ultRegrowTurns); if (jc.ultPower > 0) ch.ultimate.power = jc.ultPower; ch.ultimate.cost = Mathf.Max(0f, jc.ultCost); }
            ch.milestones = new MilestoneData { skillRegrow = Mathf.Clamp01(jc.ascSkillRegrow), skillRegrowTurns = Mathf.Max(0, jc.ascSkillRegrowTurns), startWard = jc.ascStartWard, regrowSave = jc.ascRegrowSave };
            if (ch.ultimate != null) { ch.ultimate.judgeBelow = Mathf.Clamp01(jc.ultJudge); ch.ultimate.judgeBonus = Mathf.Max(0f, jc.ultJudgeBonus); }
            if (ch.ultimate != null) ch.ultimate.hits = Mathf.Max(0, jc.ultHits);   // Storm hits per enemy (Lin's Thousand-Leaf Storm)
        }

        /// <summary>A personality from the content file; the old names (Princely, Cute, Edgy, Muscular, Cool: renamed 22 Dec 2026) still read.</summary>
        static Personality ParsePersonality(string s)
        {
            if (string.Equals(s, "Princely", StringComparison.OrdinalIgnoreCase)) return Personality.Gracious;
            if (string.Equals(s, "Cute", StringComparison.OrdinalIgnoreCase)) return Personality.Cheerful;
            if (string.Equals(s, "Edgy", StringComparison.OrdinalIgnoreCase)) return Personality.Brooding;
            if (string.Equals(s, "Muscular", StringComparison.OrdinalIgnoreCase)) return Personality.Fierce;
            if (string.Equals(s, "Cool", StringComparison.OrdinalIgnoreCase)) return Personality.Stoic;
            return Parse(s, Personality.Stoic);
        }

        static T Parse<T>(string s, T fallback) where T : struct
        {
            try { return (T)Enum.Parse(typeof(T), s, true); } catch (Exception) { return fallback; }
        }

        public static void Generate(bool interactive) { Generate(interactive, true); }

        /// <summary>
        /// Builds content from default_content.json. full = everything (first open, or the Regenerate menu).
        /// !full = an update: monsters, stages, stage cutscenes, the defend effect, the shop and backgrounds only.
        /// </summary>
        public static void Generate(bool interactive, bool full)
        {
            string json = File.ReadAllText(Root + "/Content/default_content.json");
            var c = JsonUtility.FromJson<JContent>(json);
            MergePrivate(c);
            // files the private content took over (its "retire" list) leave the public folders
            foreach (var rp in privateRetire)
            {
                // only files inside a hero folder: no blank entries, no "..", no top-level folders
                if (string.IsNullOrEmpty(rp) || rp.Contains("..") || rp.Trim('/').IndexOf('/') < 0 || !Path.HasExtension(rp)) { Debug.LogWarning("Private retire list: skipped \"" + rp + "\""); continue; }
                string rpath = Root + "/" + rp;
                if (File.Exists(rpath) || AssetDatabase.IsValidFolder(rpath)) AssetDatabase.DeleteAsset(rpath);
            }
            // Created one at a time (not inside StartAssetEditing), so each new folder is visible to the next check.
            foreach (var f in new[] { Data + "/Characters", Data + "/Enemies", Data + "/Stages", Data + "/Stories/Episodes", Data + "/Stories/Stages", Data + "/Stories/Events", Data + "/Effects", Data + "/Events", Data + "/Events/Stages", Data + "/Towers", Data + "/Weapons", Data + "/Dungeons", Root + "/Resources", Root + "/Scenes" }) Folder(f);
            AssetDatabase.Refresh();

            var db = Asset<GameDatabase>(DbPath);
            if (db.characters.Count == 0) full = true;
            var battle = Asset<BattleConfig>(Data + "/BattleConfig.asset");
            var gacha = Asset<GachaConfig>(Data + "/GachaConfig.asset");
            var shop = Asset<ShopConfig>(Data + "/ShopConfig.asset");
            db.battle = battle; db.gacha = gacha; db.shop = shop;
            int fromVersion = db.contentVersion;

            // backgrounds, icons, key art, audio
            db.backgrounds.Clear();
            foreach (var k in new[] { "ruins", "sky", "dawn", "dusk", "night", "camp", "home", "festival", "depths", "void", "sanctum", "council", "steps", "market", "market_eve", "palace" })
                db.backgrounds.Add(new NamedSprite { key = k, sprite = LoadSprite(Root + "/Art/Backgrounds/bg_" + k + ".png") });
            db.backgrounds.Add(new NamedSprite { key = "palace_day", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_palace_day.jpg") });   // the guest loft by day (1-2)
            db.backgrounds.Add(new NamedSprite { key = "palace_hall_night", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_palace_hall_night.jpg") });   // the palace's firelit hall (after 1-1; the Hearth's painting)
            db.backgrounds.Add(new NamedSprite { key = "jungle_road", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_jungle_road.jpg") });   // 2-3: the Hearth's overgrown ballcourt, until Muse paints a plain jungle road
            db.backgrounds.Add(new NamedSprite { key = "empty_fields", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_empty_fields.jpg") });
            db.backgrounds.Add(new NamedSprite { key = "night_ridge", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_night_ridge.jpg") });
            db.backgrounds.Add(new NamedSprite { key = "snow_pass_night", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_snow_pass_night.jpg") });   // Muse's snow_pass, darkened by Tools/art/night_of.py
            db.backgrounds.Add(new NamedSprite { key = "wind_plaza_night", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_wind_plaza_night.jpg") });   // Muse's wind_plaza, darkened by Tools/art/night_of.py
            db.backgrounds.Add(new NamedSprite { key = "pyramid_stair_night", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_pyramid_stair_night.jpg") });   // Muse's pyramid_stair, darkened by Tools/art/night_of.py
            db.backgrounds.Add(new NamedSprite { key = "snow_pass", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_snow_pass.jpg") });   // Chapter X (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "wind_plaza", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_wind_plaza.jpg") });   // Chapter X (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "storehouse", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_storehouse.jpg") });   // Chapter X (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "pyramid_stair", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_pyramid_stair.jpg") });   // Chapter X (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "wind_temple", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_wind_temple.jpg") });   // Chapter X (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "army_road", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_army_road.jpg") });   // Chapter X (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "mazatl_garden_night", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_mazatl_garden_night.jpg") });   // Mazātl's garden at night, 10-2 and 10-3: the Hearth's place_mazatl, darkened by Tools/art/night_of.py
            db.backgrounds.Add(new NamedSprite { key = "bathhouse", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_bathhouse.jpg") });   // the steam bath in 10-1: a copy of the Hearth's
            db.backgrounds.Add(new NamedSprite { key = "burned_village_night", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_burned_village_night.jpg") });   // Muse's burned_village, darkened by Tools/art/night_of.py
            db.backgrounds.Add(new NamedSprite { key = "floating_city_night", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_floating_city_night.jpg") });   // Muse's floating_city, darkened by Tools/art/night_of.py
            db.backgrounds.Add(new NamedSprite { key = "cloud_forest", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_cloud_forest.jpg") });   // Chapter IX (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "burned_village", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_burned_village.jpg") });   // Chapter IX (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "flooded_forest", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_flooded_forest.jpg") });   // Chapter IX (Muse, 28 Dec)
            // Chapter XI (Muse, 29 Dec; Tools/art/ch11_prep.py): aqueduct_gap is the hill before the repair, the two _night ones are darkened from hers
            foreach (var k in new[] { "city_wall_night", "house_of_wood", "causeway_siege", "great_plaza_basin", "aqueduct_gap", "aqueduct_hill", "aqueduct_night", "clinic_street", "archive_night", "hill_road", "last_bridge", "sun_chamber_broken", "sun_chamber_night" })
                db.backgrounds.Add(new NamedSprite { key = k, sprite = LoadSprite(Root + "/Art/Backgrounds/bg_" + k + ".jpg") });
            db.backgrounds.Add(new NamedSprite { key = "floating_city", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_floating_city.jpg") });   // Chapter IX (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "sacred_lagoon", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_sacred_lagoon.jpg") });   // Chapter IX (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "steps_siege", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_steps_siege.jpg") });   // the city under siege from the temple steps, 11-26 and 11-30 (Kyle's picture, 31 Dec)
            db.backgrounds.Add(new NamedSprite { key = "steps_siege_night", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_steps_siege_night.jpg") });   // after 11-24: steps_siege by night, made by Tools/art/siege_night.py (Kyle, 31 Dec)
            db.backgrounds.Add(new NamedSprite { key = "fishers_dock_night", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_fishers_dock_night.jpg") });   // 6-11, the harbour wall: fishers_dock, darkened by Tools/art/night_of.py (Kyle, 31 Dec)
            db.backgrounds.Add(new NamedSprite { key = "cloud_city_night", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_cloud_city_night.jpg") });   // 8-10 before dawn: Muse's cloud_city, darkened
            db.backgrounds.Add(new NamedSprite { key = "runners_hut", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_runners_hut.jpg") });   // Chapter VIII (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "high_road", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_high_road.jpg") });   // Chapter VIII (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "great_bridge", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_great_bridge.jpg") });   // Chapter VIII (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "general_tent", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_general_tent.jpg") });   // Chapter VIII (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "cord_tower", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_cord_tower.jpg") });   // Chapter VIII (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "cloud_throne", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_cloud_throne.jpg") });   // Chapter VIII (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "cloud_city", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_cloud_city.jpg") });   // Chapter VIII (Muse, 28 Dec)
            db.backgrounds.Add(new NamedSprite { key = "maize_night", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_maize_night.jpg") });   // the maize road at night (3-9); Muse, 28 Dec
            db.backgrounds.Add(new NamedSprite { key = "lake_gate", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_lake_gate.jpg") });   // Tetzcatlan's water stairs (3-7); Muse, 28 Dec
            db.backgrounds.Add(new NamedSprite { key = "herald_passage", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_herald_passage.jpg") });   // the hidden passage (3-4); Muse, 28 Dec
            db.backgrounds.Add(new NamedSprite { key = "cold_hall", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_cold_hall.jpg") });   // Cacamatl's hall (3-2); Muse, 28 Dec
            db.backgrounds.Add(new NamedSprite { key = "tetzcatlan_gate", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_tetzcatlan_gate.jpg") });   // Tetzcatlan's white gate (3-1); Muse, 28 Dec
            db.backgrounds.Add(new NamedSprite { key = "council_eve", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_council_eve.jpg") });   // the council at evening (after 1-1, and 1-11); Muse, 28 Dec
            db.backgrounds.Add(new NamedSprite { key = "ball_court", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_ball_court.jpg") });   // Tlaxcatlan's ball court (4-4; the Hearth's painting)
            db.backgrounds.Add(new NamedSprite { key = "jungle_river", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_jungle_river.jpg") });   // a misty river shore with a canoe (3-8; the Hearth's painting)
            db.backgrounds.Add(new NamedSprite { key = "black_sanctuary", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_black_sanctuary.jpg") });   // Tetzcatlan's sanctuary (3-6; the sun sanctum, dark and green, until Muse)
            db.backgrounds.Add(new NamedSprite { key = "temple_court", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_temple_court.jpg") });   // Tetzcatlan's temple court at night (3-5; the Hearth's palace stair, until Muse)
            db.backgrounds.Add(new NamedSprite { key = "reeds", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_reeds.jpg") });   // the reedy far shore by day (2-2; the Hearth's painting)
            db.backgrounds.Add(new NamedSprite { key = "reeds_low", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_reeds_low.jpg") });   // the same shore in Chapter XI with the lake run low (Tools/art/low_lake_scenes.py; Kyle, 1 Jan)
            db.backgrounds.Add(new NamedSprite { key = "fishers_dock", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_fishers_dock.jpg") });   // the water stairs at dawn (2-1, 2-2; the Hearth's painting)
            db.backgrounds.Add(new NamedSprite { key = "garrick_forge_night", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_garrick_forge_night.jpg") });   // 11-7 (Tools/art/forge_night.py)
            db.backgrounds.Add(new NamedSprite { key = "garrick_forge", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_garrick_forge.jpg") });   // Garrick's forge (1-9; the Hearth's painting)
            db.backgrounds.Add(new NamedSprite { key = "market_rooftops", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_market_rooftops.jpg") });   // the rooftops at sunset, over the rough quarter (after 1-9; the Hearth's painting)
            db.backgrounds.Add(new NamedSprite { key = "school", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_school.jpg") });   // Elden's school by day (1-7, 1-8; the Hearth's painting)
            db.backgrounds.Add(new NamedSprite { key = "tavern_night", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_tavern_night.jpg") });   // the tavern on a wet evening (Ari's event; the Hearth's painting)
            db.backgrounds.Add(new NamedSprite { key = "renzo_stall", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_renzo_stall.jpg") });   // Renzo's stall and clinic, early morning (1-4; the Hearth's painting)
            db.backgrounds.Add(new NamedSprite { key = "palace_court", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_palace_court.jpg") });   // the palace courtyard by day (1-2; the Hearth's painting)
            db.backgrounds.Add(new NamedSprite { key = "chinampas", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_chinampas.jpg") });   // the canal gardens and herb plots by day (1-2, 1-4 to 1-6)
            // any other bg_<key>.png in the folder too (an event's own background)
            if (Directory.Exists(Root + "/Art/Backgrounds"))
                foreach (var f in Directory.GetFiles(Root + "/Art/Backgrounds", "bg_*.png"))
                {
                    string k = Path.GetFileNameWithoutExtension(f).Substring(3);
                    if (!db.backgrounds.Exists(b => b.key == k)) db.backgrounds.Add(new NamedSprite { key = k, sprite = LoadSprite(Root + "/Art/Backgrounds/bg_" + k + ".png") });
                }
            db.interactBackground = LoadSprite(Root + "/Art/Backgrounds/bg_home.png");
            var elements = (Element[])Enum.GetValues(typeof(Element));
            db.elementIcons = new Sprite[elements.Length];
            foreach (var e in elements) db.elementIcons[(int)e] = LoadSprite(Root + "/Art/Icons/el_" + e.ToString().ToLowerInvariant() + ".png");
            db.keyArt = LoadSprite(Root + "/Art/KeyArt/keyart.jpg");
            var pers = (Personality[])Enum.GetValues(typeof(Personality));
            db.personalityIcons = new Sprite[pers.Length];
            // three archetypes were renamed on 22 Dec 2026 (Princely -> Gracious, Cute -> Cheerful, Edgy -> Brooding, Muscular -> Fierce, Cool -> Stoic); their icon files keep the old names
            foreach (var p in pers) db.personalityIcons[(int)p] = LoadSprite(Root + "/Art/Icons/pers_" + (p == Personality.Gracious ? "princely" : p == Personality.Cheerful ? "cute" : p == Personality.Brooding ? "edgy" : p == Personality.Fierce ? "muscular" : p == Personality.Stoic ? "cool" : p.ToString().ToLowerInvariant()) + ".png");
            db.scrollIcon = LoadSprite(Root + "/Art/Items/item_scroll.png");
            db.tomeIcon = LoadSprite(Root + "/Art/Items/item_tome.png");
            db.menuIcons = new List<NamedSprite>();
            foreach (var k in new[] { "campaign", "summon", "heroes", "team", "events", "shop", "daily", "background", "login" })
                db.menuIcons.Add(new NamedSprite { key = k, sprite = LoadSprite(Root + "/Art/Icons/menu_" + k + ".png") });
            // flat UI icons: top bar tabs, the Home button, shop counters and event tabs (Tools/art/draw_icons.py draws them)
            foreach (var k in new[] { "nav_campaign", "nav_summon", "nav_shop", "nav_events", "nav_heroes", "home", "shop_deals", "shop_summoning", "shop_totems", "shop_supplies", "shop_exchange", "shop_armory", "ev_story", "ev_store", "ev_minigame", "lock", "pointer", "st_taunt", "st_guard", "st_enraged", "st_poison", "st_paralyze", "st_seal", "st_ultseal", "st_ward", "st_regrow", "st_burn", "st_counter", "st_atk", "st_def", "st_spd", "st_hp", "st_up", "st_down" })
                db.menuIcons.Add(new NamedSprite { key = k, sprite = LoadSprite(Root + "/Art/Icons/ui_" + k + ".png") });
            db.totemIcon = LoadSprite(Root + "/Art/Items/item_totem_hero.png");
            db.totem3Icon = LoadSprite(Root + "/Art/Items/item_totem_3.png");
            db.totem4Icon = LoadSprite(Root + "/Art/Items/item_totem_4.png");
            db.totem5Icon = LoadSprite(Root + "/Art/Items/item_totem_5.png");
            db.fangIcon = LoadSprite(Root + "/Art/Items/item_fang.png");
            db.moonglintIcon = LoadSprite(Root + "/Art/Items/item_moonglint.png");
            db.relicIcons = new List<Sprite>();
            for (int ri = 0; ri < 6; ri++) { var rs = LoadSprite(Root + "/Art/Relics/relic_" + ri + ".png"); if (rs != null) db.relicIcons.Add(rs); }
            if (db.titleMusic == null) db.titleMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/music_home.wav");
            if (db.contentVersion < 13)
            {
                // skills got their own cooldowns (3 to 5 turns by strength); the slower skills hit harder or last longer to make up for it
                var fresh = ScriptableObject.CreateInstance<BattleConfig>();
                battle.blastPower = fresh.blastPower; battle.healPercent = fresh.healPercent; battle.healAtkRatio = fresh.healAtkRatio;
                battle.rallyAtkUp = fresh.rallyAtkUp; battle.rallyTurns = fresh.rallyTurns; battle.rallyEnergy = fresh.rallyEnergy;
                battle.shockPower = fresh.shockPower; battle.hinderPower = fresh.hinderPower;
                battle.inspireAtkUp = fresh.inspireAtkUp; battle.inspireSpdUp = fresh.inspireSpdUp; battle.inspireTurns = fresh.inspireTurns; battle.inspireEnergy = fresh.inspireEnergy;
                battle.strikeCooldown = fresh.strikeCooldown; battle.blastCooldown = fresh.blastCooldown; battle.hexCooldown = fresh.hexCooldown;
                battle.pounceCooldown = fresh.pounceCooldown; battle.guardCooldown = fresh.guardCooldown; battle.healCooldown = fresh.healCooldown;
                battle.rallyCooldown = fresh.rallyCooldown; battle.venomCooldown = fresh.venomCooldown; battle.shockCooldown = fresh.shockCooldown;
                battle.hinderCooldown = fresh.hinderCooldown; battle.riposteCooldown = fresh.riposteCooldown; battle.trickCooldown = fresh.trickCooldown;
                battle.inspireCooldown = fresh.inspireCooldown; battle.maxSkillCooldown = fresh.maxSkillCooldown;
                // gems: a summon costs 100 (1,000 for ten), and every gem amount is scaled by the same 0.625
                battle.firstClearGems = fresh.firstClearGems; battle.repeatGems = fresh.repeatGems;
                UnityEngine.Object.DestroyImmediate(fresh);
                EditorUtility.SetDirty(battle);
                var freshGacha = ScriptableObject.CreateInstance<GachaConfig>();
                gacha.costPerPull = freshGacha.costPerPull;
                UnityEngine.Object.DestroyImmediate(freshGacha);
                EditorUtility.SetDirty(gacha);
                var freshDb = ScriptableObject.CreateInstance<GameDatabase>();
                db.startingGems = freshDb.startingGems; db.dailyGems = freshDb.dailyGems; db.loginDay7Gems = freshDb.loginDay7Gems;
                db.storyFirstReadGems = freshDb.storyFirstReadGems; db.staminaRefillGems = freshDb.staminaRefillGems;
                UnityEngine.Object.DestroyImmediate(freshDb);
                // Rowan is now Linden (his id stays "rowan", so saves keep him)
                var rw = db.Character("rowan");
                if (rw != null && rw.displayName.StartsWith("Rowan")) { rw.displayName = "Linden" + rw.displayName.Substring(5); EditorUtility.SetDirty(rw); }
                foreach (var guid in AssetDatabase.FindAssets("t:StoryScene"))
                {
                    var sc = AssetDatabase.LoadAssetAtPath<StoryScene>(AssetDatabase.GUIDToAssetPath(guid));
                    if (sc == null) continue;
                    bool changed = false;
                    if (sc.title != null && sc.title.Contains("Rowan")) { sc.title = sc.title.Replace("Rowan", "Linden"); changed = true; }
                    foreach (var ln in sc.lines)
                    {
                        if (ln.text != null && ln.text.Contains("Rowan")) { ln.text = ln.text.Replace("Rowan", "Linden"); changed = true; }
                        if (ln.speakerNameOverride != null && ln.speakerNameOverride.Contains("Rowan")) { ln.speakerNameOverride = ln.speakerNameOverride.Replace("Rowan", "Linden"); changed = true; }
                    }
                    if (changed) EditorUtility.SetDirty(sc);
                }
            }
            if (db.contentVersion < 50)
            {
                // Reyn's third episode was titled "Arrow Rain", the old name of his ultimate; it's now "Red Fletching"
                var rey = db.Character("reyn");
                var js = c.stories.Find(x => x.id == "reyn_ep3");
                if (rey != null && js != null && rey.episodes.Count > 2 && rey.episodes[2] != null) { rey.episodes[2].title = js.title; EditorUtility.SetDirty(rey.episodes[2]); }
            }
            if (db.contentVersion < 49)
            {
                // Reyn's ultimate is now Mirage Stampede (his video: he splits into heat-mirage copies that loose a converging volley)
                var jr = c.characters.Find(x => x.id == "reyn");
                var reyn = db.Character("reyn");
                if (jr != null && reyn != null && reyn.ultimate != null) { reyn.ultimate.name = jr.ultName; EditorUtility.SetDirty(reyn); }
            }
            if (db.contentVersion < 60)
            {
                // ultimates have their own energy cost (owner, 21 Dec): Finn and Hector 80; Durgan and Hildergrant 120; everyone else 100
                foreach (var jc in c.characters)
                {
                    var ch = db.Character(jc.id);
                    if (ch == null) continue;
                    ApplyMods(ch, jc);
                    EditorUtility.SetDirty(ch);
                }
                var freshR = ScriptableObject.CreateInstance<BattleConfig>();
                battle.regrowOverheal = freshR.regrowOverheal; battle.autoRegrowUltBelowHp = freshR.autoRegrowUltBelowHp;
                UnityEngine.Object.DestroyImmediate(freshR);
                EditorUtility.SetDirty(battle);
            }
            if (db.contentVersion < 58)
            {
                // Kemmet Lastlight (owner, 21 Dec): his judgment (his banner goes in below, once he exists)
                foreach (var jc in c.characters)
                {
                    var ch = db.Character(jc.id);
                    if (ch == null) continue;
                    ApplyMods(ch, jc);
                    EditorUtility.SetDirty(ch);
                }
                var freshJ = ScriptableObject.CreateInstance<BattleConfig>();
                battle.judgeParalyzeTurns = freshJ.judgeParalyzeTurns;
                UnityEngine.Object.DestroyImmediate(freshJ);
                EditorUtility.SetDirty(battle);
            }
            if (db.contentVersion < 57)
            {
                // Cleanse and Ward (owner, 21 Dec): Toma, Corin and Tezca; Burn: Durgan, Kael, Garrick, Hildergrant; the settings come from the content file
                foreach (var jc in c.characters)
                {
                    var ch = db.Character(jc.id);
                    if (ch == null) continue;
                    ApplyMods(ch, jc);
                    EditorUtility.SetDirty(ch);
                }
                var freshW = ScriptableObject.CreateInstance<BattleConfig>();
                battle.wardTurns = freshW.wardTurns;
                battle.burnPower = freshW.burnPower; battle.burnMaxStacks = freshW.burnMaxStacks; battle.burnTurns = freshW.burnTurns; battle.burnHealCut = freshW.burnHealCut;
                UnityEngine.Object.DestroyImmediate(freshW);
                EditorUtility.SetDirty(battle);
            }
            if (db.contentVersion < 56)
            {
                // the Seal status (owner, 21 Dec): Noct, Jasper, Ozric and Vesper seal; the seal settings come from the content file
                foreach (var jc in c.characters)
                {
                    var ch = db.Character(jc.id);
                    if (ch == null) continue;
                    ApplyMods(ch, jc);
                    EditorUtility.SetDirty(ch);
                }
                var fresh = ScriptableObject.CreateInstance<BattleConfig>();
                battle.sealTurns = fresh.sealTurns; battle.sealImmuneTurns = fresh.sealImmuneTurns; battle.ultSealTurns = fresh.ultSealTurns;
                UnityEngine.Object.DestroyImmediate(fresh);
                EditorUtility.SetDirty(battle);
            }
            if (db.contentVersion < 156)
            {
                // the economy divided by 10 with cacao beans (owner, 26 Dec); shop, event and tower prices come from the content file
                var fb = ScriptableObject.CreateInstance<BattleConfig>();
                battle.goldBase = fb.goldBase; battle.goldPerLevel = fb.goldPerLevel; battle.moveGoldPerLevel = fb.moveGoldPerLevel;
                var fd = ScriptableObject.CreateInstance<GameDatabase>();
                db.startingGold = fd.startingGold; db.giftCost = fd.giftCost; db.trainCostPerLevel = fd.trainCostPerLevel;
                var fg = ScriptableObject.CreateInstance<GachaConfig>();
                gacha.overflowGoldPerStar = fg.overflowGoldPerStar;
                UnityEngine.Object.DestroyImmediate(fb); UnityEngine.Object.DestroyImmediate(fd); UnityEngine.Object.DestroyImmediate(fg);
                EditorUtility.SetDirty(battle); EditorUtility.SetDirty(gacha);
            }
            if (db.contentVersion < 73)
            {
                // rarity changes (owner, 23 Dec): Linden, Brannoc and Nsaku 3-star, Kesh 4-star (v72); Corin 4-star (v73). Owned heroes keep their progress;
                // signature weapons follow from the content file (weapons are rebuilt from it on every update)
                foreach (var id in new[] { "rowan", "brannoc", "griff", "kesh", "corin" })
                {
                    var jc = c.characters.Find(x => x.id == id); var ch = db.Character(id);
                    if (jc != null && ch != null && ch.rarity != jc.rarity) { ch.rarity = jc.rarity; EditorUtility.SetDirty(ch); }
                }
            }
            if (db.contentVersion < 87)
            {
                // owner, 23 Dec: Weekly Quests pay 500 gems and a ticket a week, so the daily login drops from 500 to 300 gems
                db.dailyGems = 300;
            }
            if (db.contentVersion < 83)
            {
                // young Hector's bond stories (owner-approved doc "Bug check follow-ups", 23 Dec): bond stories aren't rebuilt
                // on an update, so the three lines written for the grown warden are swapped where the old words are still in place
                var hc3 = db.Character("hector");
                if (hc3 != null)
                    foreach (var ep in hc3.episodes)
                    {
                        if (ep == null) continue;
                        bool ch3 = false;
                        foreach (var ln in ep.lines)
                        {
                            if (ln == null) continue;
                            if (ln.text == "He fastens the chain around your neck carefully.") { ln.text = "He presses the key and its chain into your hand, very seriously."; ch3 = true; }
                            if (ln.choices != null)
                                foreach (var co in ln.choices)
                                {
                                    if (co == null) continue;
                                    if (co.text == "Weaver. Here to see you.") { co.text = "Weaver. Here to check on you."; ch3 = true; }
                                    if (co.reply == "That is... not a standard reason. I'll allow it.") { co.reply = "Check on me? I'm the one on watch. ...I'll allow it."; ch3 = true; }
                                    if (co.reply == "Because a gate is only as good as who it lets in. And I want you in.") { co.reply = "Because a gate is only as good as who it lets in. And I trust you in."; ch3 = true; }
                                }
                        }
                        if (ch3) EditorUtility.SetDirty(ep);
                    }
            }
            if (db.contentVersion < 82)
            {
                // the starting team (v63) was only written by a full build: an updated project still started with the old five
                db.startingHeroes.Clear();
                foreach (var id in new[] { "tezca_prince", "pip", "rowan" }) { var sc = db.Character(id); if (sc != null) db.startingHeroes.Add(sc); }
                EditorUtility.SetDirty(db);
            }
            if (db.contentVersion < 81)
            {
                // six voice lines per hero (owner, 23 Dec): the retired recordings leave the project, and every line is
                // reimported with the lighter voice settings (22 kHz, quality 0.4)
                string vr = Root + "/Resources/Voice/Lines";
                if (Directory.Exists(vr))
                {
                    foreach (var dir in Directory.GetDirectories(vr))
                        foreach (var k in new[] { "morning", "afternoon", "evening", "night", "tap3", "tap4", "hit" })
                        {
                            string fp = (dir + "/" + Path.GetFileName(dir) + "_" + k + ".mp3").Replace('\\', '/');
                            if (File.Exists(fp)) AssetDatabase.DeleteAsset(fp);
                        }
                    // the shield-bearer Hector (v76) has no recordings yet: an older project's clips belong to his earlier voice
                    if (db.contentVersion < 76 && AssetDatabase.IsValidFolder(vr + "/hector")) AssetDatabase.DeleteAsset(vr + "/hector");
                    AssetDatabase.ImportAsset(vr, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
                }
            }
            if (db.contentVersion < 78)
            {
                // Pip is a Striker (owner, 23 Dec): his class and Bloom Charge (now an execute) follow the content file; his progress is kept
                var jp = c.characters.Find(x => x.id == "pip"); var pc = db.Character("pip");
                if (jp != null && pc != null)
                {
                    pc.role = Parse(jp.role, pc.role);
                    if (pc.ultimate != null) { pc.ultimate.type = Parse(jp.ultType, pc.ultimate.type); pc.ultimate.power = -1f; pc.ultimate.description = ""; }
                    EditorUtility.SetDirty(pc);
                }
            }
            if (db.contentVersion < 96) { db.act2StartsAfter = "11-19"; EditorUtility.SetDirty(db); }   // the new campaign (25 Dec): Act 1 ends at 11-19
            if (db.contentVersion < 119) { db.act2StartsAfter = "11-30"; EditorUtility.SetDirty(db); }   // Chapter XI, the siege (26 Dec): Act 1 ends at 11-30
            if (db.contentVersion < 390)
            {
                // the economy (Kyle, 31 Dec): daily missions pay 40 gems (was 20) and 1,000 beans each, repeat wins pay no beans, gems or Fangs; the shop and events are rebuilt below
                var fb390 = ScriptableObject.CreateInstance<BattleConfig>();
                battle.missionGems = fb390.missionGems; battle.missionBeans = fb390.missionBeans; battle.missionBeansStart = fb390.missionBeansStart;
                battle.repeatGems = fb390.repeatGems; battle.repeatFangs = fb390.repeatFangs; battle.repeatBeans = fb390.repeatBeans;
                UnityEngine.Object.DestroyImmediate(fb390);
                var fd390 = ScriptableObject.CreateInstance<GameDatabase>();
                db.staminaRefillGems = fd390.staminaRefillGems; db.staminaRefillsPerDay = fd390.staminaRefillsPerDay;
                UnityEngine.Object.DestroyImmediate(fd390);
                EditorUtility.SetDirty(db);
                EditorUtility.SetDirty(battle);
            }
            if (db.contentVersion < 379)
            {
                // Bram's, Xico's, Nsaku's and Lanu's moves (Kyle, 30 Dec)
                foreach (var id in new[] { "bram", "xico", "griff", "lanu" }) { var j377 = c.characters.Find(x => x.id == id); var c377 = db.Character(id); if (j377 != null && c377 != null) { ApplyMods(c377, j377); EditorUtility.SetDirty(c377); } }
            }
            if (db.contentVersion < 375)
            {
                // Vesper's stats (Kyle, 30 Dec): the weakest 5-star in the hero check
                var jv375 = c.characters.Find(x => x.id == "vesper"); var cv375 = db.Character("vesper");
                if (jv375 != null && cv375 != null) { ApplyMods(cv375, jv375); EditorUtility.SetDirty(cv375); }
            }

            if (db.contentVersion < 372)   // was 362; main had used 360 and 361 for other things, so a project there still needs this
            {
                // the power and pacing plan, step 3 (Kyle, 30 Dec): Ultimate energy, and SPD from being above the enemy's level
                var fb362 = ScriptableObject.CreateInstance<BattleConfig>();
                battle.startEnergy = fb362.startEnergy; battle.energyOnAttack = fb362.energyOnAttack; battle.energyOnSkill = fb362.energyOnSkill; battle.energyOnDefend = fb362.energyOnDefend;
                battle.leadSpeed = fb362.leadSpeed; battle.leadSpeedMax = fb362.leadSpeedMax;
                UnityEngine.Object.DestroyImmediate(fb362);
                EditorUtility.SetDirty(battle);
            }
            if (db.contentVersion < 372)   // was 361; main had used 360 and 361 for other things, so a project there still needs this
            {
                // the 5-star rates of both banners (Kyle, 30 Dec): 5% certain by 50, and 4% certain by 60
                var fg361 = ScriptableObject.CreateInstance<GachaConfig>();
                gacha.baseRate5 = fg361.baseRate5; gacha.softPityStart = fg361.softPityStart; gacha.softPityStep = fg361.softPityStep; gacha.hardPity = fg361.hardPity;
                gacha.weaponRate5 = fg361.weaponRate5; gacha.weaponSoftPityStart = fg361.weaponSoftPityStart; gacha.weaponSoftPityStep = fg361.weaponSoftPityStep; gacha.weaponHardPity = fg361.weaponHardPity;
                UnityEngine.Object.DestroyImmediate(fg361);
                EditorUtility.SetDirty(gacha);
            }
            if (db.contentVersion < 372)   // was 360; main had used 360 and 361 for other things, so a project there still needs this
            {
                // the power and pacing plan, step 1 (Kyle, 30 Dec): summon rates, the 20-rank climb, and a quarter of the gem rewards as Fang Crystals
                var fb360 = ScriptableObject.CreateInstance<BattleConfig>(); var fg360 = ScriptableObject.CreateInstance<GachaConfig>(); var fd360 = ScriptableObject.CreateInstance<GameDatabase>();
                gacha.baseRate5 = fg360.baseRate5; gacha.softPityStart = fg360.softPityStart; gacha.softPityStep = fg360.softPityStep; gacha.hardPity = fg360.hardPity;
                battle.ascRank = fb360.ascRank; battle.ascBigRank = fb360.ascBigRank; battle.ascSpeed = fb360.ascSpeed;
                battle.firstClearGems = fb360.firstClearGems; battle.firstClearFangs = fb360.firstClearFangs; battle.repeatGems = fb360.repeatGems; battle.repeatFangs = fb360.repeatFangs;
                db.dailyGems = fd360.dailyGems; db.loginFangs = fd360.loginFangs;
                UnityEngine.Object.DestroyImmediate(fb360); UnityEngine.Object.DestroyImmediate(fg360); UnityEngine.Object.DestroyImmediate(fd360);
                EditorUtility.SetDirty(battle); EditorUtility.SetDirty(gacha); EditorUtility.SetDirty(db);
            }
            if (db.contentVersion < 348)
            {
                // an update keeps bond stories as they are, so these four still had their old ones (a clover, squires, "the Dust Sea"); rebuilt below (owner, 29 Dec)
                foreach (var id in new[] { "pip", "rowan", "bram", "reyn" })
                {
                    var hb = db.Character(id);
                    if (hb == null || hb.episodes == null) continue;
                    for (int i = 0; i < hb.episodes.Count; i++) hb.episodes[i] = null;
                    EditorUtility.SetDirty(hb);
                }
            }
            if (db.contentVersion < 208)
            {
                // Elden's stone slab replaces his European book (owner, 27 Dec)
                var je208 = c.characters.Find(x => x.id == "elden"); var he208 = db.Character("elden");
                if (je208 != null && he208 != null)
                {
                    he208.weapon = je208.weapon;
                    if (he208.ultimate != null) he208.ultimate.name = je208.ultName;
                    EditorUtility.SetDirty(he208);
                }
            }
            if (db.contentVersion < 205)
            {
                // the name Maizecrown is dropped (owner, 27 Dec): Xico's title
                var jx205 = c.characters.Find(x => x.id == "xico"); var hx205 = db.Character("xico");
                if (jx205 != null && hx205 != null) { hx205.title = jx205.title; EditorUtility.SetDirty(hx205); }
            }
            if (db.contentVersion < 204)
            {
                // the name Jade Canopy is dropped (owner, 27 Dec): Tezca's title, a tap line of Nilo's
                var jt204 = c.characters.Find(x => x.id == "tezca"); var ht204 = db.Character("tezca");
                if (jt204 != null && ht204 != null) { ht204.title = jt204.title; EditorUtility.SetDirty(ht204); }
                var jn204 = c.characters.Find(x => x.id == "nilo"); var hn204 = db.Character("nilo");
                if (jn204 != null && hn204 != null && jn204.tapLines != null) { hn204.tapLines = new List<string>(jn204.tapLines); EditorUtility.SetDirty(hn204); }
            }
            if (db.contentVersion < 189)
            {
                // torches, not lamps, for natives (owner, 27 Dec): Elden's and Renzo's bond stories are rebuilt
                foreach (var id189 in new[] { "elden", "renzo" })
                {
                    var h189 = db.Character(id189);
                    if (h189 != null && h189.episodes != null) { for (int i = 0; i < h189.episodes.Count; i++) h189.episodes[i] = null; EditorUtility.SetDirty(h189); }
                }
            }
            if (db.contentVersion < 179)
            {
                // the balance plan, step 3 (owner, 27 Dec): thirteen heroes up, Tezca and Ari down (Inspire)
                foreach (var jc in c.characters)
                {
                    var ch = db.Character(jc.id);
                    if (ch == null) continue;
                    ApplyMods(ch, jc);
                    EditorUtility.SetDirty(ch);
                }
                var fb3 = ScriptableObject.CreateInstance<BattleConfig>();
                battle.poisonPower = fb3.poisonPower; battle.inspireAtkUp = fb3.inspireAtkUp; battle.inspireSpdUp = fb3.inspireSpdUp; battle.inspireEnergy = fb3.inspireEnergy;
                var na = fb3.RoleOf(Role.Afflictor); var oa = battle.roleStats.Find(r => r.role == Role.Afflictor);
                if (oa != null) { oa.hp = na.hp; oa.atk = na.atk; }
                UnityEngine.Object.DestroyImmediate(fb3);
                EditorUtility.SetDirty(battle);
            }
            if (db.contentVersion < 176)
            {
                // the balance plan, step 2 (owner, 26 Dec): level caps, EXP, enemy growth and recovery; stages and enemies come from the content file
                var fb2 = ScriptableObject.CreateInstance<BattleConfig>();
                battle.maxLevel = fb2.maxLevel; battle.actOneMaxLevel = fb2.actOneMaxLevel; battle.xpBase = fb2.xpBase; battle.xpPerLevel = fb2.xpPerLevel; battle.goldPerLevel = fb2.goldPerLevel;
                battle.enemyHp = fb2.enemyHp; battle.enemyAtk = fb2.enemyAtk; battle.enemyDef = fb2.enemyDef; battle.enemyHpGear = fb2.enemyHpGear; battle.enemyAtkGear = fb2.enemyAtkGear;
                battle.guardShield = fb2.guardShield; battle.healPercent = fb2.healPercent; battle.healAtkRatio = fb2.healAtkRatio; battle.subGraciousHeal = fb2.subGraciousHeal;
                battle.sanctuaryHeal = fb2.sanctuaryHeal; battle.sanctuaryShield = fb2.sanctuaryShield; battle.bulwarkShield = fb2.bulwarkShield; battle.anthemHeal = fb2.anthemHeal;
                battle.bossSanctuaryHeal = fb2.bossSanctuaryHeal; battle.bossSanctuaryShield = fb2.bossSanctuaryShield; battle.bossBulwarkShield = fb2.bossBulwarkShield;
                battle.heroHealing = fb2.heroHealing; battle.enemyHealing = fb2.enemyHealing; battle.heroShields = fb2.heroShields; battle.enemyShields = fb2.enemyShields;
                UnityEngine.Object.DestroyImmediate(fb2);
                EditorUtility.SetDirty(battle);
            }
            if (db.contentVersion < 174)
            {
                // every hero's shown name comes from the content file (seen in Unity 26 Dec: Nsaku, id griff, was renamed in v115 without this,
                // so an updated project still showed "Griff")
                foreach (var j14 in c.characters)
                {
                    var h14 = db.Character(j14.id);
                    if (h14 == null || string.IsNullOrEmpty(j14.name) || (h14.displayName == j14.name && h14.fullName == (j14.fullName ?? ""))) continue;
                    h14.displayName = j14.name; h14.fullName = j14.fullName ?? ""; EditorUtility.SetDirty(h14);
                }
            }
            if (db.contentVersion < 173)
            {
                // the final word sweep (owner, 26 Dec): the bond stories of Tlachi (id hector), Renzo and Breno are rebuilt
                foreach (var hid in new[] { "hector", "renzo", "breno" })
                {
                    var h13 = db.Character(hid);
                    if (h13 == null || h13.episodes == null) continue;
                    for (int i = 0; i < h13.episodes.Count; i++) h13.episodes[i] = null;
                    EditorUtility.SetDirty(h13);
                }
            }
            if (db.contentVersion < 172)
            {
                // the private later forms (owner, 26 Dec): adult Linden, Pip, Hector and Tzayul carry their young selves' new names
                // (Mazātl Pahtli, Tochin Meztli, Tlachi Tepan, Tzayul Quetzalli); an update doesn't rebuild existing heroes, so the names are set here
                // and their text follows the rules (marigolds, torches, quilted armour; the Gate Warden carries a tepoztopilli)
                foreach (var id in new[] { "rowan_adult", "pip_adult", "hector_adult", "tzayul_adult" })
                {
                    var jn = c.characters.Find(x => x.id == id); var hn = db.Character(id);
                    if (jn != null && hn != null)
                    {
                        hn.displayName = jn.name; hn.fullName = jn.fullName ?? ""; hn.quote = jn.quote; hn.weapon = jn.weapon;
                        if (jn.tapLines != null) hn.tapLines = new List<string>(jn.tapLines);
                        EditorUtility.SetDirty(hn);
                    }
                }
            }
            if (db.contentVersion < 170)
            {
                // Vesper, Aurelian and Caelum (owner, 26 Dec): Caelum's last tap line comes from the content file, and the three heroes'
                // bond stories are rebuilt (Ari's three are new, so an update adds them)
                foreach (var hid in new[] { "vesper", "aurelian", "caelum" })
                {
                    var j10 = c.characters.Find(x => x.id == hid); var h10 = db.Character(hid);
                    if (j10 == null || h10 == null) continue;
                    if (j10.tapLines != null) h10.tapLines = new List<string>(j10.tapLines);
                    if (h10.episodes != null) for (int i = 0; i < h10.episodes.Count; i++) h10.episodes[i] = null;
                    EditorUtility.SetDirty(h10);
                }
            }
            if (db.contentVersion < 169)
            {
                // Corin is renamed Huo An, Toma is renamed Ming (full name Ye Ming) (owner, 26 Dec; ids stay): names and tap lines come from the
                // content file; their bond stories and Kesh's are rebuilt
                foreach (var hid in new[] { "corin", "toma", "kesh" })
                {
                    var j9 = c.characters.Find(x => x.id == hid); var h9 = db.Character(hid);
                    if (j9 == null || h9 == null) continue;
                    h9.displayName = j9.name; h9.fullName = j9.fullName ?? "";
                    if (j9.tapLines != null) h9.tapLines = new List<string>(j9.tapLines);
                    if (h9.episodes != null) for (int i = 0; i < h9.episodes.Count; i++) h9.episodes[i] = null;
                    EditorUtility.SetDirty(h9);
                }
            }
            if (db.contentVersion < 168)
            {
                // Nsaku (id griff), Thane, Lumen and Toma (owner, 26 Dec): bond stories rebuilt; Toma's weapon and tap lines come from the content file
                foreach (var hid in new[] { "griff", "thane", "lumen", "toma" })
                {
                    var h8 = db.Character(hid);
                    if (h8 != null && h8.episodes != null) { for (int i = 0; i < h8.episodes.Count; i++) h8.episodes[i] = null; EditorUtility.SetDirty(h8); }
                }
                var jt8 = c.characters.Find(x => x.id == "toma"); var ht8 = db.Character("toma");
                if (jt8 != null && ht8 != null) { ht8.weapon = jt8.weapon; if (jt8.tapLines != null) ht8.tapLines = new List<string>(jt8.tapLines); EditorUtility.SetDirty(ht8); }
            }
            if (db.contentVersion < 166)
            {
                // Lucien, Noct and Ishan (owner, 26 Dec): each left Aldent's company; their bond stories are rebuilt (greetings and the arrival scene sync on every update)
                foreach (var hid in new[] { "lucien", "noct", "ishan" })
                {
                    var h3 = db.Character(hid);
                    if (h3 != null && h3.episodes != null) { for (int i = 0; i < h3.episodes.Count; i++) h3.episodes[i] = null; EditorUtility.SetDirty(h3); }
                }
            }
            if (db.contentVersion < 165)
            {
                // Ozric is renamed Acoatl Tolin (owner, 26 Dec; id stays ozric): name, title, quote and tap lines from the content file; bond stories rebuilt
                var jo = c.characters.Find(x => x.id == "ozric"); var ho = db.Character("ozric");
                if (jo != null && ho != null)
                {
                    ho.displayName = jo.name; ho.title = jo.title; ho.quote = jo.quote;
                    if (jo.tapLines != null) ho.tapLines = new List<string>(jo.tapLines);
                    if (ho.episodes != null) for (int i = 0; i < ho.episodes.Count; i++) ho.episodes[i] = null;
                    EditorUtility.SetDirty(ho);
                }
            }
            if (db.contentVersion < 164)
            {
                // Tezca's bond stories are rebuilt (owner, 26 Dec): the red feather is a gift because his mother made it, not because 43 is too many
                var ht = db.Character("tezca");
                if (ht != null && ht.episodes != null) { for (int i = 0; i < ht.episodes.Count; i++) ht.episodes[i] = null; EditorUtility.SetDirty(ht); }
            }
            if (db.contentVersion < 163)
            {
                // Finn is renamed Xook Chak (owner, 26 Dec; id stays finn): name, card weapon and costume names from the content file; bond stories rebuilt
                var jf = c.characters.Find(x => x.id == "finn"); var hf = db.Character("finn");
                if (jf != null && hf != null)
                {
                    hf.displayName = jf.name; hf.weapon = jf.weapon;
                    if (jf.costumes != null && hf.costumes != null)
                        foreach (var jc in jf.costumes) { var have = hf.costumes.Find(k => k != null && jc != null && k.id == jc.id); if (have != null) have.name = jc.name; }
                    if (hf.episodes != null) for (int i = 0; i < hf.episodes.Count; i++) hf.episodes[i] = null;
                    EditorUtility.SetDirty(hf);
                }
            }
            if (db.contentVersion < 161)
            {
                // Kusi (owner, 26 Dec): two tap lines reworded (they repeated campaign lines); his greetings sync on every update
                var jq = c.characters.Find(x => x.id == "kusi"); var hq = db.Character("kusi");
                if (jq != null && hq != null && jq.tapLines != null) { hq.tapLines = new List<string>(jq.tapLines); EditorUtility.SetDirty(hq); }
            }
            if (db.contentVersion < 160)
            {
                // Marrek is renamed Kanek Ha' (owner, 26 Dec; id stays marrek): his name and costume names come from the content file and his bond stories are rebuilt
                var jk = c.characters.Find(x => x.id == "marrek"); var hk = db.Character("marrek");
                if (jk != null && hk != null)
                {
                    hk.displayName = jk.name;
                    if (jk.costumes != null && hk.costumes != null)
                        foreach (var jc in jk.costumes) { var have = hk.costumes.Find(k => k != null && jc != null && k.id == jc.id); if (have != null) have.name = jc.name; }
                    if (hk.episodes != null) for (int i = 0; i < hk.episodes.Count; i++) hk.episodes[i] = null;
                    EditorUtility.SetDirty(hk);
                }
            }
            if (db.contentVersion < 158)
            {
                // Nilo is renamed Nilo Tlacuilo (owner, 26 Dec; id stays nilo)
                var jn = c.characters.Find(x => x.id == "nilo"); var hn = db.Character("nilo");
                if (jn != null && hn != null) { hn.displayName = jn.name; EditorUtility.SetDirty(hn); }
            }
            if (db.contentVersion < 157)
            {
                // Kael is renamed Mateo de Triana (owner, 26 Dec; id stays kael): his name comes from the content file and his bond stories are rebuilt
                var jm = c.characters.Find(x => x.id == "kael"); var hm = db.Character("kael");
                if (jm != null && hm != null)
                {
                    hm.displayName = jm.name;
                    if (hm.episodes != null) for (int i = 0; i < hm.episodes.Count; i++) hm.episodes[i] = null;
                    EditorUtility.SetDirty(hm);
                }
            }
            if (db.contentVersion < 154)
            {
                // Xico is renamed Xico Ocelotl (owner, 26 Dec; id stays xico)
                var jx = c.characters.Find(x => x.id == "xico"); var hx = db.Character("xico");
                if (jx != null && hx != null) { hx.displayName = jx.name; EditorUtility.SetDirty(hx); }
            }
            if (db.contentVersion < 152)
            {
                // Bartholomew (owner, 26 Dec): his chapel shrine of stones, "for this crew"; his bond stories are rebuilt
                var hb2 = db.Character("bartholomew");
                if (hb2 != null && hb2.episodes != null) { for (int i = 0; i < hb2.episodes.Count; i++) hb2.episodes[i] = null; EditorUtility.SetDirty(hb2); }
            }
            if (db.contentVersion < 150)
            {
                // Tzayul is renamed Tzayul Quetzalli (owner, 26 Dec; id stays tzayul): his name, quote and greetings come from the content file
                var jy = c.characters.Find(x => x.id == "tzayul"); var hy = db.Character("tzayul");
                if (jy != null && hy != null) { hy.displayName = jy.name; hy.quote = jy.quote; hy.greetings = new List<string>(jy.greetings); EditorUtility.SetDirty(hy); }
            }
            if (db.contentVersion < 149)
            {
                // Hildergrant (owner, 26 Dec): a cross fox again, as the art and his bond story always had it; the card goes into your hand; his bond stories are rebuilt
                var hh = db.Character("hildergrant");
                if (hh != null && hh.episodes != null) { for (int i = 0; i < hh.episodes.Count; i++) hh.episodes[i] = null; EditorUtility.SetDirty(hh); }
            }
            if (db.contentVersion < 146)
            {
                // Pizo is renamed Pizo Tollin (owner, 26 Dec; id stays pizo): his name and greetings come from the content file
                var jz = c.characters.Find(x => x.id == "pizo"); var hz = db.Character("pizo");
                if (jz != null && hz != null) { hz.displayName = jz.name; hz.greetings = new List<string>(jz.greetings); EditorUtility.SetDirty(hz); }
            }
            if (db.contentVersion < 145)
            {
                // Tlachi's practice weapon is a tepoztopilli and the warden's ledger is a painted gate book (owner, 26 Dec): his greeting
                // and tap lines come from the content file and his bond stories are rebuilt. The weapon name on a hero card is kept by
                // an update, so it is synced here for Tlachi, Tavi (v143) and Mapach (v142) too
                foreach (var id in new[] { "hector", "tavi", "jasper" })
                {
                    var jw = c.characters.Find(x => x.id == id); var hw = db.Character(id);
                    if (jw == null || hw == null) continue;
                    hw.weapon = jw.weapon;
                    if (id == "hector")
                    {
                        hw.greetings = new List<string>(jw.greetings); hw.tapLines = new List<string>(jw.tapLines);
                        if (hw.episodes != null) for (int i = 0; i < hw.episodes.Count; i++) hw.episodes[i] = null;
                    }
                    EditorUtility.SetDirty(hw);
                }
            }
            if (db.contentVersion < 143)
            {
                // Tavi is renamed Tavi Paynal and his alarm is a conch, not a bell (owner, 26 Dec): his name, skill and Ultimate names,
                // greeting and tap lines come from the content file
                var jt = c.characters.Find(x => x.id == "tavi"); var ht = db.Character("tavi");
                if (jt != null && ht != null)
                {
                    ht.displayName = jt.name; ht.greetings = new List<string>(jt.greetings); ht.tapLines = new List<string>(jt.tapLines);
                    if (ht.skill != null) ht.skill.name = jt.skillName;
                    if (ht.ultimate != null) ht.ultimate.name = jt.ultName;
                    EditorUtility.SetDirty(ht);
                }
            }
            if (db.contentVersion < 142)
            {
                // Jasper is renamed Mapach Tlapan and rewritten as a native courier (owner, 26 Dec; id stays jasper): his name, quote,
                // greeting and tap lines come from the content file, and his bond stories are rebuilt
                var jj = c.characters.Find(x => x.id == "jasper"); var hj = db.Character("jasper");
                if (jj != null && hj != null)
                {
                    hj.displayName = jj.name; hj.quote = jj.quote; hj.greetings = new List<string>(jj.greetings); hj.tapLines = new List<string>(jj.tapLines);
                    if (hj.episodes != null) for (int i = 0; i < hj.episodes.Count; i++) hj.episodes[i] = null;
                    EditorUtility.SetDirty(hj);
                }
            }
            if (db.contentVersion < 141)
            {
                // Garrick is a native smith (owner, 26 Dec): copper and bronze, the old chief's war. His greeting and tap line come from
                // the content file, and his bond stories are rebuilt
                var jg = c.characters.Find(x => x.id == "garrick"); var hg = db.Character("garrick");
                if (jg != null && hg != null)
                {
                    hg.greetings = new List<string>(jg.greetings); hg.tapLines = new List<string>(jg.tapLines);
                    if (hg.episodes != null) for (int i = 0; i < hg.episodes.Count; i++) hg.episodes[i] = null;
                    EditorUtility.SetDirty(hg);
                }
            }
            if (db.contentVersion < 140)
            {
                // Breno's bond stories are rebuilt (owner, 26 Dec): his sun-disc is an offering token, his purse holds cacao beans, the keeper not Nsaku
                var hb = db.Character("breno");
                if (hb != null && hb.episodes != null) { for (int i = 0; i < hb.episodes.Count; i++) hb.episodes[i] = null; EditorUtility.SetDirty(hb); }
            }
            if (db.contentVersion < 138)
            {
                // Elden rewritten for Aztec teaching (owner, 26 Dec): a native teacher of the calmecac. His quote, greeting and tap lines
                // come from the content file, and his bond stories are rebuilt (an update otherwise keeps a hero's bond stories)
                var je = c.characters.Find(x => x.id == "elden"); var he = db.Character("elden");
                if (je != null && he != null)
                {
                    he.quote = je.quote; he.greetings = new List<string>(je.greetings); he.tapLines = new List<string>(je.tapLines);
                    if (he.episodes != null) for (int i = 0; i < he.episodes.Count; i++) he.episodes[i] = null;
                    EditorUtility.SetDirty(he);
                }
            }
            if (db.contentVersion < 135)
            {
                // Renzo's tap line (owner, 26 Dec): the Weaver is "somebody", not "a man"
                var jr = c.characters.Find(x => x.id == "renzo"); var hr = db.Character("renzo");
                if (jr != null && hr != null) { hr.tapLines = new List<string>(jr.tapLines); EditorUtility.SetDirty(hr); }
            }
            if (db.contentVersion < 134)
            {
                // new surnames (owner, 26 Dec), like Tlachi Tepan: Tochin Meztli ("moon": the rabbit of the moon), Mazātl Pahtli ("medicine")
                foreach (var id in new[] { "pip", "rowan" })
                {
                    var jn = c.characters.Find(x => x.id == id); var hn = db.Character(id);
                    if (jn != null && hn != null) { hn.displayName = jn.name; EditorUtility.SetDirty(hn); }
                }
            }
            if (db.contentVersion < 132)
            {
                // Ollin's evening greeting (owner, 26 Dec): he counts everyone back through the palace doors, not the gate (the gate is Tlachi's)
                var jo = c.characters.Find(x => x.id == "ollin"); var ho = db.Character("ollin");
                if (jo != null && ho != null) { ho.greetings = new List<string>(jo.greetings); EditorUtility.SetDirty(ho); }
            }
            if (db.contentVersion < 130)
            {
                // renames (owner, 26 Dec): Pip is Tochin Jadebloom (v127), Linden is Mazātl Fernbrook (v128), Hector is Cuetlachtli Tepan,
                // who goes by Tlachi (v130). Same ids, so saves keep them; an update doesn't rebuild existing heroes, so the names are set here.
                foreach (var id in new[] { "pip", "rowan", "hector" })
                {
                    var jn = c.characters.Find(x => x.id == id); var hn = db.Character(id);
                    if (jn != null && hn != null) { hn.displayName = jn.name; hn.fullName = jn.fullName ?? ""; EditorUtility.SetDirty(hn); }
                }
            }
            if (db.contentVersion < 94)
            {
                // Suamo takes Brannoc's card (owner, 25 Dec): same id, so owned copies keep their level, bond and progress; everything else
                // (name, rarity, element, class, moves, lines) comes from the content file. Brannoc's costumes, bond stories and recordings are retired.
                var js = c.characters.Find(x => x.id == "brannoc"); var sc = db.Character("brannoc");
                if (js != null && sc != null)
                {
                    sc.displayName = js.name; sc.title = js.title; sc.rarity = js.rarity; sc.weapon = js.weapon; sc.quote = js.quote;
                    sc.element = Parse(js.element, sc.element); sc.personality = ParsePersonality(js.personality); sc.role = Parse(js.role, sc.role);
                    sc.skill = new SkillData { name = js.skillName, type = Parse(js.skillType, SkillType.Guard), effect = AssetDatabase.LoadAssetAtPath<BattleEffect>(Data + "/Effects/" + sc.element + "Burst.asset") };
                    sc.ultimate = new UltimateData { name = js.ultName, type = Parse(js.ultType, UltimateType.Bulwark), effect = AssetDatabase.LoadAssetAtPath<BattleEffect>(Data + "/Effects/" + sc.element + "Cataclysm.asset") };
                    ApplyRows(sc, js); ApplyMods(sc, js);
                    sc.voicePitch = Mathf.Clamp(js.voicePitch, 0.4f, 2f);
                    sc.tapLines = new List<string>(js.tapLines); sc.greetings = new List<string>(js.greetings);
                    sc.costumes = new List<CostumeData>(); sc.episodes = new List<StoryScene>();
                    EditorUtility.SetDirty(sc);
                }
                foreach (var ep in new[] { "brannoc_ep1", "brannoc_ep2", "brannoc_ep3", "bonus_brannoc" })
                {
                    string sp = Data + "/Stories/Episodes/" + ep + ".asset";
                    if (AssetDatabase.LoadAssetAtPath<StoryScene>(sp) != null) AssetDatabase.DeleteAsset(sp);
                }
            }
            if (db.contentVersion < 76)
            {
                // Hector is 16 (owner, 23 Dec): the Hector card is the young shield-bearer now. Same id, class and element, so owned copies keep
                // their level, bond and progress; his name, moves, lines and pitch come from the content file. His bond stories are kept
                // (they aren't rebuilt on an update), so the one line that no longer fits is swapped where the old words are still in place.
                var jh = c.characters.Find(x => x.id == "hector"); var hc = db.Character("hector");
                if (jh != null && hc != null)
                {
                    hc.displayName = jh.name; hc.title = jh.title; hc.weapon = jh.weapon; hc.quote = jh.quote; hc.child = jh.child;
                    hc.personality = ParsePersonality(jh.personality);
                    if (hc.skill != null) hc.skill.name = jh.skillName;
                    if (hc.ultimate != null) hc.ultimate.name = jh.ultName;
                    hc.tapLines = new List<string>(jh.tapLines);
                    hc.voicePitch = Mathf.Clamp(jh.voicePitch, 0.4f, 2f);
                    EditorUtility.SetDirty(hc);
                    foreach (var ep in hc.episodes)
                    {
                        if (ep == null) continue;
                        bool changed = false;
                        foreach (var ln in ep.lines)
                            if (ln != null && ln.text == "This opens the old gate. The only key. I've guarded it for ten years.") { ln.text = "This opens the old gate. The only key. My father's guarded it since before I was born."; changed = true; }
                        if (changed) EditorUtility.SetDirty(ep);
                    }
                }
            }
            if (db.contentVersion < 71)
            {
                // the standard banners are the Sun Codex (owner, 22 Dec): each permanent banner takes its name from its content file
                foreach (var gb in db.gacha.banners)
                {
                    if (gb == null || gb.limited) continue;
                    var jb = c.banners.Find(x => x.id == gb.id) ?? privateBanners.Find(x => x.id == gb.id);
                    if (jb != null && !string.IsNullOrEmpty(jb.name) && gb.name != jb.name) { gb.name = jb.name; EditorUtility.SetDirty(db.gacha); }
                }
            }
            if (db.contentVersion < 72)
            {
                // Dawnfeather's Call's rate-up 4-stars, from the content file: Thane, Nsaku and Marrek (22 Dec), Kesh for Nsaku (23 Dec)
                var jd = c.banners.Find(x => x.id == "dawn");
                if (jd != null)
                    foreach (var gb in db.gacha.banners)
                        if (gb != null && gb.id == "dawn")
                        {
                            gb.featured4.Clear();
                            foreach (var f in jd.featured4) { var fc = db.Character(f); if (fc != null) gb.featured4.Add(fc); }
                            EditorUtility.SetDirty(db.gacha);
                        }
            }
            if (db.contentVersion < 67)
            {
                // personality subclasses (owner, 22 Dec 2026): class and personality are set separately; each hero takes his new personality
                foreach (var jc in c.characters)
                {
                    var ch = db.Character(jc.id);
                    if (ch == null) continue;
                    ch.role = Parse(jc.role, ch.role);
                    ch.personality = ParsePersonality(jc.personality);
                    EditorUtility.SetDirty(ch);
                }
            }
            if (db.contentVersion < 66)
            {
                // the standard banner is "Sunweaver Chronicle: Dawn Breaks" (owner, 22 Dec)
                foreach (var gb in db.gacha.banners)
                    if (gb != null && gb.id == "std" && (gb.name == "Sunweaver Chronicle" || gb.name == "Aetherweave Chronicle" || gb.name == "Sunweaver Chronicle: The Rising Sun")) { gb.name = "Sunweaver Chronicle: Dawn Breaks"; EditorUtility.SetDirty(db.gacha); }
            }
            if (db.contentVersion < 54)
            {
                // the game is Sunweaver: Threads of Dawn now (owner, 20 Dec): the title and the standard banner's name
                db.gameTitle = "Sunweaver"; db.titleSubtitle = "Threads of Dawn"; db.gameSubtitle = "Threads of Dawn";
                foreach (var gb in db.gacha.banners)
                    if (gb != null && gb.id == "std" && gb.name == "Aetherweave Chronicle") { gb.name = "Sunweaver Chronicle"; EditorUtility.SetDirty(db.gacha); }
            }
            if (db.contentVersion < 48)
            {
                // the standard banner gets its own art (the 5-star cast at the temple); the key art stays on the title and menus
                var js = c.banners.Find(x => x.id == "std");
                if (js != null)
                    foreach (var gb in db.gacha.banners)
                        if (gb != null && gb.id == "std") { gb.image = LoadSprite(Root + "/Art/KeyArt/" + js.image + ".jpg"); EditorUtility.SetDirty(db.gacha); }
            }
            if (db.contentVersion < 38)
            {
                // Kael fights with a rapier now: his weapon field and the katana line in his first episode
                var jk = c.characters.Find(x => x.id == "kael");
                var kael = db.Character("kael");
                if (jk != null && kael != null)
                {
                    kael.weapon = jk.weapon;
                    EditorUtility.SetDirty(kael);
                    foreach (var ep in kael.episodes)
                    {
                        if (ep == null) continue;
                        bool changed = false;
                        foreach (var ln in ep.lines)
                            if (ln != null && ln.text != null && ln.text.Contains("katana")) { ln.text = ln.text.Replace("katana", "rapier"); changed = true; }
                        if (changed) EditorUtility.SetDirty(ep);
                    }
                }
            }
            if (db.contentVersion < 37)
            {
                // Bram is an alligator now (the game's bull is Lord Aldent): new name, moves and lines from the content file
                var jb = c.characters.Find(x => x.id == "bram");
                var bram = db.Character("bram");
                if (jb != null && bram != null)
                {
                    bram.displayName = jb.name;
                    bram.skill.name = jb.skillName;
                    bram.ultimate.name = jb.ultName;
                    bram.tapLines = new List<string>(jb.tapLines);
                    EditorUtility.SetDirty(bram);
                }
            }
            if (db.contentVersion < 26)
            {
                // limited banners close on their end date (kept banners get it from the content file)
                foreach (var jb in c.banners)
                    foreach (var b in gacha.banners)
                        if (b != null && b.id == jb.id && string.IsNullOrEmpty(b.endDate)) b.endDate = jb.endDate ?? "";
                EditorUtility.SetDirty(gacha);
            }
            if (db.contentVersion < 23)
            {
                // Lucien's ultimate charges an enemy (ultStrike); shields cap at half max HP; bosses enrage in long fights
                foreach (var jc in c.characters)
                {
                    var ch = db.Character(jc.id);
                    if (ch == null) continue;
                    ApplyMods(ch, jc);
                    EditorUtility.SetDirty(ch);
                }
                battle.shieldCap = 0.5f;
                battle.bossEnrageRound = 40; battle.bossEnrageEvery = 5; battle.bossEnrageAtk = 0.10f;
                EditorUtility.SetDirty(battle);
            }
            if (db.contentVersion < 22)
            {
                // per-hero stat tweaks from default_content.json (first one: Lucien's buff for campaign bosses)
                foreach (var jc in c.characters)
                {
                    var ch = db.Character(jc.id);
                    if (ch == null) continue;
                    ApplyMods(ch, jc);
                    EditorUtility.SetDirty(ch);
                }
            }
            if (db.contentVersion < 20)
            {
                // Arrow Line's back row: +6% ATK and +8% healing (was +10% healing)
                battle.arrowLineBackHealing = 0.08f;
                battle.arrowLineBackAtk = 0.06f;
                EditorUtility.SetDirty(battle);
            }
            if (db.contentVersion < 19)
            {
                // battle rows: each hero's attack reach and the row habits of their moves follow default_content.json
                foreach (var jc in c.characters)
                {
                    var ch = db.Character(jc.id);
                    if (ch == null) continue;
                    ApplyRows(ch, jc);
                    EditorUtility.SetDirty(ch);
                }
            }
            if (db.contentVersion < 15)
            {
                // hearts: 15 a day shared by all heroes, at most 5 from any one hero
                db.interactTapsPerDay = 5;
                db.interactDailyTotal = 15;
            }
            if (db.contentVersion < 9) MaleTextFixes(db);
            if (db.contentVersion < 6)
            {
                // archetypes became classes: new class stats, and every hero's archetype, class and moves follow default_content.json
                battle.roleStats = BattleConfig.DefaultClasses();
                foreach (var jc in c.characters)
                {
                    var ch = db.Character(jc.id);
                    if (ch == null) continue;
                    ch.personality = ParsePersonality(jc.personality);
                    ch.role = Parse(jc.role, ClassInfo.Of(ch.personality));   // the class is its own field now (22 Dec 2026); it no longer follows the personality
                    ch.skill.name = jc.skillName; ch.skill.type = Parse(jc.skillType, SkillType.Strike); ch.skill.power = -1f; ch.skill.cooldown = -1; ch.skill.description = "";
                    ch.ultimate.name = jc.ultName; ch.ultimate.type = Parse(jc.ultType, UltimateType.Nova); ch.ultimate.power = -1f; ch.ultimate.description = "";
                    EditorUtility.SetDirty(ch);
                }
            }
            if (db.contentVersion < 5)
            {
                // ascension replaces awakening; character pity at 50
                gacha.hardPity = 50; gacha.softPityStart = 40;
                battle.awakeningBonus = 0.015f;
            }
            if (db.contentVersion < 4)
            {
                gacha.baseRate5 = 0.05f;
                foreach (var fxName in new[] { "EmberBurst", "EmberCataclysm" })
                {
                    var fxa = AssetDatabase.LoadAssetAtPath<BattleEffect>(Data + "/Effects/" + fxName + ".asset");
                    if (fxa != null && fxa.displayName.StartsWith("Fire")) { fxa.displayName = fxa.displayName.Replace("Fire", "Ember"); EditorUtility.SetDirty(fxa); }
                }
            }
            db.homeMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/music_home.wav");
            db.battleMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/music_battle.wav");
            db.storyMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/music_story.wav");
            db.bossMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/music_boss.wav");
            db.chapterBattleMusic = new List<AudioClip> { db.battleMusic };
            for (int ci = 2; ci <= 5; ci++) db.chapterBattleMusic.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/music_battle_ch" + ci + ".wav"));
            db.sounds.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio/SFX" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                string key = Path.GetFileNameWithoutExtension(p).Replace("sfx_", "");
                db.sounds.Add(new SoundEntry { key = key, clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p), volume = key == "blip" ? 0.5f : key == "click" ? 0.6f : 1f });
            }

            // effects
            var skillFx = new Dictionary<Element, BattleEffect>();
            var ultFx = new Dictionary<Element, BattleEffect>();
            if (full) db.effects.Clear();
            foreach (var e in elements)
            {
                var s = Asset<BattleEffect>(Data + "/Effects/" + e + "Burst.asset");
                var u = Asset<BattleEffect>(Data + "/Effects/" + e + "Cataclysm.asset");
                if (full)
                {
                    s.displayName = e + " Burst"; s.color = ElementInfo.Color(e); s.burstScale = 1.4f; s.duration = 0.5f; s.particles = 10; s.screenShake = 0.25f; s.screenFlash = false; s.soundKey = "skill";
                    u.displayName = e + " Cataclysm"; u.color = ElementInfo.Color(e); u.burstScale = 2.4f; u.duration = 0.7f; u.particles = 22; u.screenShake = 0.8f; u.screenFlash = false; u.soundKey = "hit";
                    EditorUtility.SetDirty(s); EditorUtility.SetDirty(u);
                }
                skillFx[e] = s; ultFx[e] = u;
                if (!db.effects.Contains(s)) db.effects.Add(s);
                if (!db.effects.Contains(u)) db.effects.Add(u);
            }
            bool newDefend = AssetDatabase.LoadAssetAtPath<BattleEffect>(Data + "/Effects/DefendShield.asset") == null;
            var defend = Asset<BattleEffect>(Data + "/Effects/DefendShield.asset");
            if (full || newDefend)
            {
                defend.displayName = "Defend Shield"; defend.color = new Color(0.55f, 0.82f, 1f, 1f); defend.burstScale = 1.1f; defend.duration = 0.45f; defend.particles = 8;
                defend.screenShake = 0f; defend.screenFlash = false; defend.soundKey = "shield";
                defend.showAura = true; defend.auraShape = AuraShape.Bubble; defend.auraScale = 1.15f; defend.auraOpacity = 0.5f; defend.auraPulseSpeed = 1.6f; defend.auraPulseSize = 0.05f; defend.auraRim = true;
                EditorUtility.SetDirty(defend);
            }
            if (!db.effects.Contains(defend)) db.effects.Add(defend);
            if (battle.defendEffect == null) battle.defendEffect = defend;

            // characters
            if (full) db.characters.Clear();
            foreach (var jc in c.characters)
            {
                // a full build makes every hero; an update adds only heroes the project doesn't have yet (edits to existing heroes are kept)
                if (!full && db.Character(jc.id) != null) continue;
                db.characters.Add(MakeHero(jc, skillFx, ultFx));
            }

            // fighters who are only ever lent (Huemac): made afresh on every build and update, so an existing project gets them too, and
            // kept in their own list. Their pictures are the story's; better ones are looked for when he fights (GameDatabase.Lent)
            db.lent = new List<CharacterData>();
            if (c.lent != null) foreach (var jl in c.lent)
            {
                var lh = MakeHero(jl, skillFx, ultFx);
                lh.lendOnly = true; lh.inGachaPool = false;
                const string cast = Root + "/Resources/Story/Cast/";
                lh.portrait = LoadSprite(cast + jl.id + "_neutral.png");
                lh.battleSprite = LoadSprite(cast + jl.id + "_full.png");
                lh.fullBody = lh.battleSprite != null ? new[] { lh.battleSprite } : new Sprite[0];
                EditorUtility.SetDirty(lh);
                db.lent.Add(lh);
            }

            // monsters and hero bosses
            var keep = new List<EnemyData>();
            foreach (var old in db.enemies)
            {
                if (old == null) continue;
                bool fromJson = false;
                foreach (var je in c.enemies) if (je.id == old.id) fromJson = true;
                if (!fromJson && Array.IndexOf(ObsoleteEnemies, old.id) < 0) keep.Add(old); // the user's own monsters stay
            }
            // pictures imported before 27 Dec have no mipmaps: import those once more
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art/Enemies" }))
            {
                var ti = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as TextureImporter;
                if (ti != null && !ti.mipmapEnabled) { ti.mipmapEnabled = true; ti.SaveAndReimport(); }
            }
            db.enemies.Clear();
            foreach (var je in c.enemies)
            {
                var e = Asset<EnemyData>(Data + "/Enemies/" + je.id + ".asset");
                e.id = je.id; e.displayName = je.name; e.element = Parse(je.element, Element.Ember); e.description = je.desc;
                e.tier = Mathf.Max(1, je.tier);
                e.hpMultiplier = je.hpMul; e.atkMultiplier = je.atkMul; e.defMultiplier = je.defMul > 0 ? je.defMul : 1f; e.speed = je.speed; e.isBoss = je.boss; e.backRow = je.back;
                e.trait = Parse(je.trait, MonsterTrait.None); e.traitChance = je.traitChance; e.traitPower = je.traitPower; e.weakenChance = 0f; e.ultSeal = je.ultSeal;
                e.bossHero = string.IsNullOrEmpty(je.hero) ? null : db.Character(je.hero); e.threadbound = je.threadbound && e.bossHero != null;
                bool standIn = true;
                if (e.bossHero != null)
                {
                    e.portrait = e.bossHero.portrait;
                    e.tint = new Color(0.86f, 0.74f, 1f, 1f);
                    e.bossSkillName = e.bossHero.ultimate.name;
                    e.effect = e.bossHero.ultimate.effect != null ? e.bossHero.ultimate.effect : ultFx[e.element];
                }
                else
                {
                    var ownArt = LoadSprite(Root + "/Art/Enemies/" + je.id + ".png");   // "art" is a stand-in until his own picture is in
                    e.portrait = ownArt != null || string.IsNullOrEmpty(je.art) ? ownArt : LoadSprite(Root + "/Art/Enemies/" + je.art + ".png");
                    standIn = ownArt == null;
                    e.cutout = je.cutout && e.portrait != null;
                    e.tint = Color.white;
                    e.bossSkillName = string.IsNullOrEmpty(je.special) ? "Crushing Blow" : je.special;
                    e.effect = skillFx[e.element];
                }
                if (e.threadbound) e.tint = new Color(0.50f, 0.38f, 0.86f, 1f);   // his face in lists and the turn order; on the stage the shader makes the shadow
                if (standIn && je.tint != null && je.tint.Length >= 3) e.tint = new Color(je.tint[0], je.tint[1], je.tint[2], 1f);
                // a boss based on a hero uses his own picture once there is one (Art/Enemies/<id>.png), untinted
                if (e.bossHero != null) { var own = LoadSprite(Root + "/Art/Enemies/" + je.id + ".png"); if (own != null) { e.portrait = own; e.tint = Color.white; } }
                if ((je.boss || je.cutout || !string.IsNullOrEmpty(je.art)) && e.bossHero == null) e.effect = ultFx[e.element];
                EditorUtility.SetDirty(e);
                db.enemies.Add(e);
            }
            db.enemies.AddRange(keep);
            foreach (var id in ObsoleteEnemies)
            {
                string op = Data + "/Enemies/" + id + ".asset";
                if (AssetDatabase.LoadAssetAtPath<EnemyData>(op) != null) AssetDatabase.DeleteAsset(op);
            }

            // expression busts for story scenes (every build and update): Art/Expressions/<id>_<emotion>.png
            var emotions = (Emotion[])Enum.GetValues(typeof(Emotion));
            foreach (var ch in db.characters)
            {
                if (ch == null) continue;
                var faces = new Sprite[emotions.Length];
                bool any = false;
                foreach (var e in emotions)
                {
                    faces[(int)e] = LoadSprite(ArtDir(ch.id) + "/Expressions/" + ch.id + "_" + e.ToString().ToLowerInvariant() + ".png");
                    any |= faces[(int)e] != null;
                }
                ch.expressions = any ? faces : new Sprite[0];
                // full-body story art: Art/FullBody/<id>.png (neutral) and optional <id>_<emotion>.png
                var bodies = new Sprite[emotions.Length];
                bool anyBody = false;
                foreach (var e in emotions)
                {
                    bodies[(int)e] = LoadSprite(ArtDir(ch.id) + "/FullBody/" + ch.id + "_" + e.ToString().ToLowerInvariant() + ".png");
                    if (e == Emotion.Neutral && bodies[0] == null) bodies[0] = LoadSprite(ArtDir(ch.id) + "/FullBody/" + ch.id + ".png");
                    anyBody |= bodies[(int)e] != null;
                }
                ch.fullBody = anyBody ? bodies : new Sprite[0];
                // battles use the menu portrait (the owner's full-body art, head to waist): drop the old painted battle art
                // (Art/BattleArt, kept in the project as an archive). A battle sprite set by hand elsewhere stays.
                if (ch.battleSprite != null && AssetDatabase.GetAssetPath(ch.battleSprite).Contains("/Art/BattleArt/")) ch.battleSprite = null;
                // the earlier painted art, for the art viewer's "Classic art"
                ch.classicArt = Array.IndexOf(SignedClassics, ch.id) >= 0 ? null : LoadSprite(Root + "/Art/BattleArt/" + ch.id + ".png");
                var jch = c.characters.Find(x => x.id == ch.id);
                if (jch != null) { ch.child = jch.child; ch.formOf = jch.formOf ?? ""; ch.formLabel = jch.formLabel ?? ""; ch.formOrder = jch.formOrder; ch.adult = jch.adult; ch.unreleased = jch.unreleased; ch.act2Pool = jch.act2Pool; }   // forms: every build and update
                // a hero added before his art (Lin, 26 Dec) picks up his menu portrait on the first update after it arrives
                if (ch.portrait == null) ch.portrait = LoadSprite(ArtDir(ch.id) + "/Portraits/" + ch.id + ".png");
                SyncCostumes(ch, jch);
                SyncVoiceText(ch, jch);
                EditorUtility.SetDirty(ch);
            }

            // stories: everything on a full build; stage cutscenes only on an update
            if (full) db.stories.Clear();
            else db.stories.RemoveAll(st => st == null || (st.owner == null && st.id != null && (st.id.StartsWith("stage_") || st.id.StartsWith("ev_") || st.id.StartsWith("tut_") || st.id.StartsWith("bonus_") || st.id.StartsWith("arrival_"))));   // arrival_: the Bound from Beyond scenes (v121)
            foreach (var js in c.stories)
            {
                bool episode = js.episode >= 0;
                if (episode && !full)
                {
                    // an update keeps a hero's bond stories as they are, but one he doesn't have yet is added
                    // (Breno's, 23 Dec: written after he joined)
                    var who = db.Character(js.owner);
                    if (who == null || (who.episodes != null && js.episode < who.episodes.Count && who.episodes[js.episode] != null)) continue;
                    if (who.episodes == null) who.episodes = new List<StoryScene>();
                    db.stories.RemoveAll(st => st == null || st.id == js.id);
                }
                BuildStory(js, db);
            }

            // shifts: a form with no lines or bond stories of his own uses his card's (the bond and its stories are shared)
            foreach (var fc in db.characters)
            {
                if (fc == null || string.IsNullOrEmpty(fc.formOf)) continue;
                var card = db.Character(fc.formOf);
                if (card == null) continue;
                if (fc.episodes.Count == 0) fc.episodes = new List<StoryScene>(card.episodes);
                if (!fc.adult && fc.tapLines.Count == 0) fc.tapLines = new List<string>(card.tapLines);   // an older form speaks for himself
                if (!fc.adult && fc.greetings.Count == 0) fc.greetings = new List<string>(card.greetings);
                EditorUtility.SetDirty(fc);
            }

            // stages
            db.stages.Clear();
            var fights = new List<JStage>(c.stages);
            if (c.secondFights != null) fights.AddRange(c.secondFights);   // a mission's second fight (JStage.of), kept out of the list
            foreach (var jst in fights)
            {
                var st = Asset<StageData>(Data + "/Stages/Stage_" + jst.id + ".asset");
                st.id = jst.id; st.displayName = jst.name; st.chapter = jst.chapter; st.level = jst.level; st.isBoss = jst.boss; st.place = jst.place ?? ""; st.soloHero = jst.soloHero ?? ""; st.requiredHero = jst.requiredHero ?? ""; st.loans = jst.loans != null ? new List<string>(jst.loans) : new List<string>(); st.joins = jst.joins != null ? new List<string>(jst.joins) : new List<string>(); st.joinLines = jst.joinLines != null ? new List<string>(jst.joinLines) : new List<string>(); st.excludeTeamOf = jst.excludeTeamOf ?? ""; st.winAt = Mathf.Clamp01(jst.winAt); st.enemyPower = jst.power > 0 ? jst.power : 1f; st.enemyAttack = jst.attack > 0 ? jst.attack : 1f;
                st.background = db.Background(jst.chapter == 0 ? "ruins" : "sky");
                st.waves = new List<EnemyWave>();
                foreach (var w in jst.waves)
                {
                    var wave = new EnemyWave();
                    foreach (var id in w.enemies) wave.enemies.Add(db.Enemy(id));
                    st.waves.Add(wave);
                }
                st.introScene = null; st.outroScene = null;
                foreach (var s in db.stories)
                {
                    if (s == null) continue;
                    if (!string.IsNullOrEmpty(jst.intro) && s.id == jst.intro) st.introScene = s;
                    if (!string.IsNullOrEmpty(jst.outro) && s.id == jst.outro) st.outroScene = s;
                }
                st.secondFight = null; st.firstFight = null;
                EditorUtility.SetDirty(st);
                if (string.IsNullOrEmpty(jst.of)) { db.stages.Add(st); continue; }
                var main = db.Stage(jst.of);
                if (main == null) { Debug.LogError("Second fight " + jst.id + ": there is no mission " + jst.of); continue; }
                main.secondFight = st; st.firstFight = main; EditorUtility.SetDirty(main);
            }
            db.chapterNames = new List<string>(c.chapters);
            db.chapterRecaps = c.recaps != null ? new List<string>(c.recaps) : new List<string>();
            // bonus stories: free extra stories that open when a hero's campaign boss is beaten
            db.bonusStories = new List<BonusStory>();
            if (c.bonusStories != null)
                foreach (var jb in c.bonusStories)
                {
                    var bh = db.Character(jb.hero);
                    StoryScene bs = null;
                    foreach (var sc in db.stories) if (sc != null && sc.id == jb.story) bs = sc;
                    if (bh != null && bs != null) db.bonusStories.Add(new BonusStory { hero = bh, stage = jb.stage, story = bs });
                }

            if (full)
            {
                db.greetings.Clear();
                foreach (var g in c.greetings)
                    db.greetings.Add(new PersonalityGreeting { personality = ParsePersonality(g.personality), morning = g.morning, afternoon = g.afternoon, evening = g.evening, night = g.night });

                gacha.banners.Clear();
                foreach (var jb in c.banners)
                {
                    gacha.banners.Add(MakeBanner(jb, db));
                }

                db.startingHeroes.Clear();
                foreach (var id in new[] { "tezca_prince", "pip", "rowan" }) { var sc = db.Character(id); if (sc != null) db.startingHeroes.Add(sc); }   // shifts: the prince, Pip and Linden (Bram and Hector fight 1-1 as guests)
            }

            BuildShop(shop, c.shop, db);
            BuildEvents(c, db);
            BuildTowers(c, db);
            BuildWeapons(c, db, gacha);
            if (!full && fromVersion < 58)
            {
                // Kemmet's banner, The Night of the Weighing (opens 21 Jan 2027), before the standard banner
                foreach (var jb in c.banners)
                    if (jb.id == "weighing" && !gacha.banners.Exists(x => x != null && x.id == jb.id))
                    {
                        int at = gacha.banners.FindIndex(x => x != null && x.id == "std");
                        var nb = MakeBanner(jb, db);
                        if (at >= 0) gacha.banners.Insert(at, nb); else gacha.banners.Add(nb);
                    }
            }
            // private banners (every build and update): added once, then kept in step with the private file
            foreach (var jb in privateBanners)
            {
                int at = gacha.banners.FindIndex(x => x != null && x.id == jb.id);
                var nb = MakeBanner(jb, db);
                if (at >= 0) gacha.banners[at] = nb; else gacha.banners.Add(nb);
            }
            BuildDungeon(c, db);
            if (c.redeemCodes != null)
            {
                db.redeemCodes = new List<RedeemCode>();
                foreach (var rc in c.redeemCodes) db.redeemCodes.Add(new RedeemCode { code = rc.code, kind = Parse(rc.kind, ShopItemKind.Gems), amount = rc.amount });
            }

            db.contentVersion = ContentVersion;
            EditorUtility.SetDirty(db); EditorUtility.SetDirty(battle); EditorUtility.SetDirty(gacha); EditorUtility.SetDirty(shop);
            AssetDatabase.SaveAssets();
            CreateScene();
            Debug.Log("[Aetherweave] " + (full ? "Default content generated: " : "Content updated: ") + db.characters.Count + " heroes, " + db.enemies.Count + " monsters and bosses, " + db.stages.Count + " stages, " + db.stories.Count + " story scenes, " + shop.items.Count + " shop items, " + db.weapons.Count + " weapons and " + db.dungeons.Count + " dungeon.");
            if (interactive) EditorUtility.DisplayDialog("Aetherweave", full ? "Default content generated. Open the Main scene and press Play." : "Content updated. Your current save keeps everything unlocked; use Account > Reset progress to play the tutorial from the start.", "OK");
        }

        static ShopItem StoreItem(JShopItem j)
        {
            var kind = Parse(j.kind, ShopItemKind.Gems);
            return new ShopItem
            {
                id = j.id, displayName = j.name, description = j.desc, kind = kind, section = ShopSection.Deals, currency = Currency.Gold,
                price = j.price, amount = Mathf.Max(1, j.amount), lifetimeLimit = j.lifetimeLimit, enabled = true, costume = j.costume,
                icon = LoadSprite(Root + "/Art/Items/item_" + j.icon + ".png")
            };
        }

        /// <summary>Gives a hero the costumes listed in the JSON (art in Resources/Costumes, by id), in that order.
        /// A costume already there keeps its name (renamed in the Character Lab); hand-made costumes with their own
        /// portrait stay after them; the old tinted placeholders (no id, no art) are dropped.</summary>
        /// <summary>
        /// The recorded voice lines (v52) changed a few words: his own greetings come from the content file on every update,
        /// and the three replaced tap lines are swapped where the old words are still in place (a line edited by hand is kept).
        /// </summary>
        static void SyncVoiceText(CharacterData ch, JChar jc)
        {
            if (ch == null || jc == null) return;
            ch.greetings = jc.greetings != null ? new List<string>(jc.greetings) : new List<string>();
            var swap = new Dictionary<string, string>
            {
                { "My spectacles are not decorative, before you ask.", "Sixty years I've kept the Archive. The Archive, I suspect, keeps me." },
                { "Tanuki magic is mostly snacks and good intentions.", "Grandma says a warm hearth beats a full purse. She's right." },
                { "Grab a towel, Weaver. We're training.", "Training time, Weaver. Hope you stretched." }
            };
            if (ch.tapLines == null) return;
            for (int i = 0; i < ch.tapLines.Count; i++)
            {
                string v;
                if (ch.tapLines[i] != null && swap.TryGetValue(ch.tapLines[i], out v)) ch.tapLines[i] = v;
            }
        }

        static void SyncCostumes(CharacterData ch, JChar jc)
        {
            if (jc == null || jc.costumes == null) return;
            var list = new List<CostumeData>();
            foreach (var j in jc.costumes)
            {
                if (j == null || string.IsNullOrEmpty(j.id)) continue;
                var have = ch.costumes.Find(k => k != null && k.id == j.id) ?? new CostumeData { id = j.id, name = j.name };
                have.hasSheet = File.Exists(Root + "/Resources/Costumes/Sheets/" + ch.id + "_" + j.id + ".jpg") || File.Exists(Root + "/Private/Resources/Costumes/Sheets/" + ch.id + "_" + j.id + ".jpg");
                list.Add(have);
            }
            foreach (var k in ch.costumes)
                if (k != null && !list.Contains(k) && k.portrait != null) list.Add(k);
            ch.costumes = list;
        }

        /// <summary>Builds one scene from the content file. A hero's episode is also set on the hero.</summary>
        static void BuildStory(JStory js, GameDatabase db)
        {
            bool episode = js.episode >= 0;
            var s = Asset<StoryScene>(Data + "/Stories/" + (episode ? "Episodes/" : js.id.StartsWith("ev_") ? "Events/" : "Stages/") + js.id + ".asset");
            s.id = js.id; s.title = js.title; s.music = MusicTrack.Story; s.summary = js.summary ?? "";
            s.background = db.Background(js.background);
            s.owner = episode ? db.Character(js.owner) : null;
            s.lines = new List<StoryLine>();
            foreach (var jl in js.lines)
            {
                var l = new StoryLine { kind = Parse(jl.kind, StoryLineKind.Say), text = jl.text, speakerNameOverride = jl.name, choices = new List<StoryChoice>() };
                if (!string.IsNullOrEmpty(jl.speaker))
                {
                    if (jl.speaker.StartsWith("enemy:")) l.enemySpeaker = db.Enemy(jl.speaker.Substring(6));
                    else l.speaker = db.Character(jl.speaker);
                }
                // labels name a line to jump to; a Jump line names its target in label too; bg sets a Background line's picture
                if (!string.IsNullOrEmpty(jl.label)) l.label = jl.label;
                if (!string.IsNullOrEmpty(jl.bg)) l.background = db.Background(jl.bg);
                l.emotion = Parse(jl.emotion, Emotion.Neutral);
                // staging: entrances, exits, places and movements on the story stage
                l.enter = jl.enter; l.exit = jl.exit; l.side = !string.IsNullOrEmpty(jl.from) ? jl.from : jl.to; l.at = jl.at; l.react = jl.react;
                if (jl.choices != null) foreach (var jc in jl.choices) l.choices.Add(new StoryChoice { text = jc.text, reply = jc.reply, jumpLabel = string.IsNullOrEmpty(jc.jump) ? null : jc.jump });
                s.lines.Add(l);
            }
            EditorUtility.SetDirty(s);
            db.stories.Add(s);
            if (episode && s.owner != null)
            {
                while (s.owner.episodes.Count <= js.episode) s.owner.episodes.Add(null);
                s.owner.episodes[js.episode] = s;
                EditorUtility.SetDirty(s.owner);
            }
        }

        /// <summary>Builds one event and its scenes from the content file (the Event Maker), leaving everything else alone.</summary>
        public static void BuildEvent(GameDatabase db, string id)
        {
            var c = JsonUtility.FromJson<JContent>(File.ReadAllText(Root + "/Content/default_content.json"));
            BuildEvent(c, db, id);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
        }

        public static void BuildEvent(JContent c, GameDatabase db, string id)
        {
            foreach (var f in new[] { Data + "/Stories/Events", Data + "/Events/Stages" }) Folder(f);
            var je = c.events.Find(e => e.id == id);
            if (je == null) return;
            var scenes = new HashSet<string>();
            foreach (var m in je.missions) { scenes.Add(m.scene ?? ""); scenes.Add(m.intro ?? ""); scenes.Add(m.outro ?? ""); }
            foreach (var js in c.stories)
                if (js.episode < 0 && scenes.Contains(js.id)) { db.stories.RemoveAll(s => s == null || s.id == js.id); BuildStory(js, db); }
            BuildEvents(c, db, id);
        }

        static void BuildEvents(JContent c, GameDatabase db, string only = null)
        {
            if (c.events == null) return;
            foreach (var je in c.events)
            {
                if (only != null && je.id != only) continue;
                var ev = Asset<EventData>(Data + "/Events/" + je.id + ".asset");
                ev.id = je.id; ev.displayName = je.name; ev.subtitle = je.subtitle; ev.description = je.desc; ev.startDate = je.startDate ?? ""; ev.endDate = je.endDate; ev.needStage = je.needStage ?? ""; ev.active = true;
                ev.featuredHero = db.Character(je.hero);
                ev.talk = je.talk != null ? new List<string>(je.talk) : new List<string>();
                ev.background = db.Background(je.background);
                ev.currencyName = je.currencyName;
                ev.music = string.IsNullOrEmpty(je.music) ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/" + je.music + ".wav");
                ev.currencyIcon = LoadSprite(Root + "/Art/Items/item_" + je.currencyIcon + ".png");
                ev.missions = new List<EventMission>();
                foreach (var jm in je.missions)
                {
                    var m = new EventMission
                    {
                        id = jm.id, displayName = jm.name, kind = Parse(jm.kind, EventMissionKind.Battle), description = jm.desc,
                        staminaCost = jm.stamina, afterGame = jm.afterGame, currencyReward = jm.currency, firstClearTickets = jm.tickets, firstClearGems = jm.gems, goal = jm.goal ?? "", goalReward = jm.goalReward > 0 ? jm.goalReward : 20
                    };
                    if (!string.IsNullOrEmpty(jm.scene)) m.scene = FindStory(db, jm.scene);
                    if (m.kind != EventMissionKind.Story)
                    {
                        var st = Asset<StageData>(Data + "/Events/Stages/" + je.id + "_" + jm.id + ".asset");
                        st.loans = jm.loans != null ? new List<string>(jm.loans) : new List<string>(); st.battlePlace = jm.place ?? ""; st.id = je.id + "-" + jm.id; st.displayName = jm.name; st.chapter = 9; st.level = jm.level; st.enemyPower = jm.power > 0 ? jm.power : 1f; st.enemyAttack = jm.attack > 0 ? jm.attack : 1f; st.isBoss = m.kind == EventMissionKind.Trial;
                        st.background = db.Background(string.IsNullOrEmpty(jm.bg) ? je.background : jm.bg);
                        st.waves = new List<EnemyWave>();
                        foreach (var w in jm.waves)
                        {
                            var wave = new EnemyWave();
                            foreach (var id in w.enemies) { var en = db.Enemy(id); if (en != null) wave.enemies.Add(en); }
                            st.waves.Add(wave);
                        }
                        st.introScene = string.IsNullOrEmpty(jm.intro) ? null : FindStory(db, jm.intro);
                        st.outroScene = string.IsNullOrEmpty(jm.outro) ? null : FindStory(db, jm.outro);
                        EditorUtility.SetDirty(st);
                        m.stage = st;
                    }
                    ev.missions.Add(m);
                }
                ev.store = new List<ShopItem>();
                foreach (var js in je.store) ev.store.Add(StoreItem(js));
                if (je.minigame != null)
                {
                    ev.miniGame = Parse(je.minigame.kind, MiniGameKind.FeatherCatch); ev.miniGameName = je.minigame.name; ev.miniGameSeconds = je.minigame.seconds;
                    ev.miniGameRewards = new List<MiniGameReward>();
                    foreach (var r in je.minigame.rewards) ev.miniGameRewards.Add(new MiniGameReward { score = r.score, level = r.level, clean = r.clean, kind = Parse(r.kind, ShopItemKind.EventCurrency), amount = r.amount });
                }
                EditorUtility.SetDirty(ev);
                db.events.RemoveAll(x => x == null || x.id == ev.id);
                db.events.Insert(0, ev);
            }
        }

        static void BuildTowers(JContent c, GameDatabase db)
        {
            if (c.towers == null) return;
            foreach (var jt in c.towers)
            {
                Folder(Data + "/Towers/" + jt.id);
                var t = Asset<TowerData>(Data + "/Towers/" + jt.id + ".asset");
                t.id = jt.id; t.displayName = jt.name; t.subtitle = jt.subtitle; t.description = jt.desc; t.active = true;
                t.background = db.Background(jt.background);
                t.music = string.IsNullOrEmpty(jt.music) ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/" + jt.music + ".wav");
                if (jt.accent != null && jt.accent.Length >= 3) t.accent = new Color(jt.accent[0], jt.accent[1], jt.accent[2], 1f);
                t.rule = Parse(jt.rule, TowerRule.None); t.maxRarity = jt.maxRarity;
                t.floors = new List<TowerFloor>();
                for (int i = 0; i < jt.floors.Count; i++)
                {
                    var jf = jt.floors[i];
                    var st = Asset<StageData>(Data + "/Towers/" + jt.id + "/Floor" + (i + 1).ToString("00") + ".asset");
                    st.id = jt.id + "-" + (i + 1); st.displayName = jt.name + " · Floor " + (i + 1); st.chapter = 9; st.level = jf.level; st.isBoss = (i + 1) % 5 == 0; st.enemyPower = jf.power > 0 ? jf.power : 1f; st.enemyAttack = jf.attack > 0 ? jf.attack : 1f;
                    st.background = t.background;
                    st.waves = new List<EnemyWave>();
                    foreach (var w in jf.waves)
                    {
                        var wave = new EnemyWave();
                        foreach (var id in w.enemies) { var en = db.Enemy(id); if (en != null) wave.enemies.Add(en); }
                        st.waves.Add(wave);
                    }
                    st.threadMoves = Mathf.Max(1, jf.moves); st.threadBoosts = jf.boosts; st.threadLeaderBoosts = jf.leaderBoosts; st.threadArrowLine = jf.formation == "ArrowLine";
                    st.introScene = null; st.outroScene = null;
                    EditorUtility.SetDirty(st);
                    var f = new TowerFloor { title = jf.title, stage = st, requiredElement = Parse(jf.element, Element.Ember), rewards = new List<RewardItem>() };
                    foreach (var r in jf.rewards) f.rewards.Add(new RewardItem { kind = Parse(r.kind, ShopItemKind.Gold), amount = r.amount });
                    t.floors.Add(f);
                }
                EditorUtility.SetDirty(t);
                db.towers.RemoveAll(x => x == null || x.id == t.id);
                db.towers.Add(t);
            }
        }

        /// <summary>Every playable character is male: fixes Vesper's pronouns in stories already in the project, and undoes an earlier over-eager patch to family members.</summary>
        static void MaleTextFixes(GameDatabase db)
        {
            // only playable characters change: Vesper's lines. Earlier patches to family members and the sea are undone.
            var fix = new Dictionary<string, string>
            {
                { "Vesper never says little. Something is speaking through her.", "Vesper never says little. Something is speaking through him." },
                { "She heard you. Her blade arm hesitated. Now!", "He heard you. His blade arm hesitated. Now!" },
                { "The sea sends his regards. He told me this morning.", "The sea sends her regards. She told me this morning." },
                { "This is Brennan. Named after my grandfather. Both terrifying, both lovely.", "This is Brenna. Named after my grandmother. Both terrifying, both lovely." },
                { "He taught me two things: swing hard, and always feed your friends.", "She taught me two things: swing hard, and always feed your friends." },
                { "Your grandfather sounds great.", "Your grandmother sounds great." },
                { "He was! He once wrestled a bear for a honey pot. The bear apologised.", "She was! She once wrestled a bear for a honey pot. The bear apologised." },
                { "My claymore's called Brennan. Say hello to Brennan.", "My claymore's called Brenna. Say hello to Brenna." },
                { "Can I hold Brennan?", "Can I hold Brenna?" },
                { "You're all right, Weaver. Grandfather would've fed you twice.", "You're all right, Weaver. Grandmother would've fed you twice." },
                { "Ha... Grandfather used to say that. Strange hearing it again.", "Ha... Grandmother used to say that. Strange hearing it again." },
                { "My father said a siege is easier on a full stomach.", "My mother said a siege is easier on a full stomach." },
                { "Ha! Father's recipe. Honey from the mountain hives, flour from the valley.", "Ha! Mother's recipe. Honey from the mountain hives, flour from the valley." },
                { "Heh. You're kind. Father would like you.", "Heh. You're kind. Mother would like you." },
                { "Got it from my old captain. He was the best. Bit of a pirate. Mostly a saint.", "Got it from my old captain. She was the best. Bit of a pirate. Mostly a saint." },
                { "Brennan", "Brenna" },
                { "My violin is made of bone. Don't ask whose.", "My lute is made of bone. Don't ask whose." },
                { "A violin plays somewhere in the ruins, low and beautiful. You follow it to Noct.", "A lute plays somewhere in the ruins, low and beautiful. You follow it to Noct." },
                { "Noct is restringing his violin with careful, clawed fingers.", "Noct is restringing his lute with careful, clawed fingers." },
                { "You want to know about the violin. Everyone does.", "You want to know about the lute. Everyone does." }
            };
            Func<string, string> F = t =>
            {
                if (string.IsNullOrEmpty(t)) return t;
                string v;
                return fix.TryGetValue(t, out v) ? v : t;
            };
            foreach (var ch in db.characters)
            {
                if (ch == null) continue;
                for (int i = 0; i < ch.tapLines.Count; i++) ch.tapLines[i] = F(ch.tapLines[i]);
                if (ch.weapon == "Bone Violin") ch.weapon = "Bone Lute";
                EditorUtility.SetDirty(ch);
            }
            foreach (var st in db.stories)
            {
                if (st == null) continue;
                st.title = F(st.title);
                foreach (var l in st.lines)
                {
                    l.text = F(l.text);
                    if (l.choices != null) foreach (var ch in l.choices) { ch.text = F(ch.text); ch.reply = F(ch.reply); }
                }
                EditorUtility.SetDirty(st);
            }
        }

        /// <summary>A banner's art: Private/Shifts/KeyArt when the file is there (a private banner's art stays off GitHub), else Art/KeyArt.</summary>
        static string BannerArtPath(string image)
        {
            string priv = Root + "/Private/Shifts/KeyArt/" + image + ".jpg";
            return File.Exists(priv) ? priv : Root + "/Art/KeyArt/" + image + ".jpg";
        }

        public static BannerData MakeBanner(JBanner jb, GameDatabase db)
        {
            var b = new BannerData { id = jb.id, name = jb.name, subtitle = jb.subtitle, limited = jb.limited, endDate = jb.endDate ?? "", startDate = jb.startDate ?? "", image = LoadSprite(BannerArtPath(jb.image)) };
            if (!string.IsNullOrEmpty(jb.featured5)) b.featured5 = db.Character(jb.featured5);
            foreach (var f in jb.featured4) { var fc = db.Character(f); if (fc != null) b.featured4.Add(fc); }
            b.opensAfter = jb.opensAfter ?? ""; b.testOnly = jb.testOnly;
            if (jb.pool != null) foreach (var f in jb.pool) { var pc = db.Character(f); if (pc != null) b.pool.Add(pc); }
            return b;
        }

        /// <summary>A weapon whose icon isn't drawn yet shows another weapon's icon of the same type (else any), so no menu
        /// draws an empty white box. Weapons are rebuilt on every update, so the real icon takes over once its file is in.</summary>
        static Sprite StandInIcon(JContent c, JWeapon jw)
        {
            Sprite any = null;
            foreach (var o in c.weapons)
            {
                if (o == jw || string.IsNullOrEmpty(o.icon) || privateWeaponIds.Contains(o.id)) continue;
                var s = LoadSprite(Root + "/Art/Weapons/" + o.icon + ".png");
                if (s == null) continue;
                if (o.type == jw.type) return s;
                if (any == null) any = s;
            }
            return any;
        }

        static void BuildWeapons(JContent c, GameDatabase db, GachaConfig gacha)
        {
            if (c.weapons == null) return;
            var keep = new List<WeaponData>();
            foreach (var w in db.weapons) if (w != null && !c.weapons.Exists(j => j.id == w.id)) keep.Add(w); // the user's own weapons stay
            db.weapons = new List<WeaponData>();
            foreach (var jw in c.weapons)
            {
                bool priv = privateWeaponIds.Contains(jw.id);   // a private hero's signature: its asset and icon stay under Private
                var w = Asset<WeaponData>((priv ? PrivateData : Data) + "/Weapons/" + jw.id + ".asset");
                w.id = jw.id; w.displayName = jw.name; w.rarity = Mathf.Clamp(jw.rarity, 3, 5); w.type = Parse(jw.type, WeaponType.Blade);
                w.baseAtk = jw.atk; w.bestFor = jw.bestFor; w.description = jw.desc; w.inGachaPool = jw.pool;
                w.signatureOwner = string.IsNullOrEmpty(jw.owner) ? null : db.Character(jw.owner);
                w.forClass = Parse(jw.cls, Role.DPS); w.anyClass = jw.any;
                w.icon = LoadSprite((priv ? Root + "/Private/Shifts" : Root + "/Art") + "/Weapons/" + jw.icon + ".png");
                if (w.icon == null) w.icon = StandInIcon(c, jw);   // no icon art yet (Lin's Cloudpine Jian, 26 Dec): another weapon of its type stands in until it arrives
                w.mods = new List<StatMod>();
                foreach (var m in jw.mods) w.mods.Add(new StatMod(Parse(m.kind, ModKind.ATKPct), m.value));
                EditorUtility.SetDirty(w);
                db.weapons.Add(w);
            }
            db.weapons.AddRange(keep);
            if (c.weaponBanner != null)
            {
                gacha.weaponBannerName = c.weaponBanner.name;
                gacha.weaponFeatured5 = db.Weapon(c.weaponBanner.featured5);
                gacha.weaponFeatured4 = new List<WeaponData>();
                foreach (var id in c.weaponBanner.featured4) { var w = db.Weapon(id); if (w != null) gacha.weaponFeatured4.Add(w); }
            }
            // weapon banners (owner, 21 Dec): the standard Fangforge and each featured hero's signature banner, with dates
            if (c.weaponBanners != null && c.weaponBanners.Count > 0)
            {
                gacha.weaponBanners = new List<WeaponBannerData>();
                foreach (var jw in c.weaponBanners) gacha.weaponBanners.Add(MakeWeaponBanner(jw, db));
            }
        }

        public static WeaponBannerData MakeWeaponBanner(JWeaponBanner jw, GameDatabase db)
        {
            var b = new WeaponBannerData { id = jw.id, name = jw.name, subtitle = jw.subtitle ?? "", limited = jw.limited, startDate = jw.startDate ?? "", endDate = jw.endDate ?? "",
                featured5 = string.IsNullOrEmpty(jw.featured5) ? null : db.Weapon(jw.featured5),
                art = string.IsNullOrEmpty(jw.image) ? null : LoadSprite(Root + "/Art/KeyArt/" + jw.image + ".jpg") };
            if (jw.featured4 != null) foreach (var id in jw.featured4) { var w = db.Weapon(id); if (w != null) b.featured4.Add(w); }
            return b;
        }

        static void BuildDungeon(JContent c, GameDatabase db)
        {
            var jd = c.dungeon;
            if (jd == null) return;
            var d = Asset<DungeonData>(Data + "/Dungeons/" + jd.id + ".asset");
            d.id = jd.id; d.displayName = jd.name; d.subtitle = jd.subtitle; d.description = jd.desc; d.active = true;
            d.background = db.Background(jd.background);
            d.music = string.IsNullOrEmpty(jd.music) ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Music/" + jd.music + ".wav");
            if (jd.accent != null && jd.accent.Length >= 3) d.accent = new Color(jd.accent[0], jd.accent[1], jd.accent[2], 1f);
            d.pool = new List<EnemyData>();
            foreach (var id in jd.pool) { var e = db.Enemy(id); if (e != null) d.pool.Add(e); }
            d.floors = new List<DungeonFloor>();
            foreach (var jf in jd.floors)
                d.floors.Add(new DungeonFloor { level = jf.level, tierMin = jf.tierMin, tierMax = jf.tierMax, waves = jf.waves, enemiesPerWave = jf.enemies, power = jf.power > 0 ? jf.power : 1f, attack = jf.attack > 0 ? jf.attack : 1f, boss = string.IsNullOrEmpty(jf.boss) ? null : db.Enemy(jf.boss) });
            { var fresh = ScriptableObject.CreateInstance<DungeonData>(); d.chance4 = fresh.chance4; d.chance5 = fresh.chance5; UnityEngine.Object.DestroyImmediate(fresh); }   // relic odds come from the code
            EditorUtility.SetDirty(d);
            db.dungeons.RemoveAll(x => x == null || x.id == d.id);
            db.dungeons.Insert(0, d);
        }

        static StoryScene FindStory(GameDatabase db, string id)
        {
            foreach (var s in db.stories) if (s != null && s.id == id) return s;
            return null;
        }

        static ShopKeeper Keeper(GameDatabase db, ShopSection section, string heroId, string[] lines, string[] thanks)
        {
            return new ShopKeeper { section = section, character = db.Character(heroId), lines = new List<string>(lines), thanks = new List<string>(thanks) };
        }

        static void BuildShop(ShopConfig shop, JShop js, GameDatabase db)
        {
            if (js == null) return;
            shop.shopkeeper = db.Character("hildergrant");
            shop.shopName = "Wild Bazaar";
            shop.keeperLines = new List<string>
            {
                "Welcome, Weaver. Everything's for sale. Except me. Probably.",
                "Weapons? Not here anymore. Try the Fangforge, and bring Fang Crystals.",
            };
            // each counter has its own keeper (all playable heroes, so all male)
            shop.keepers = new List<ShopKeeper>
            {
                Keeper(db, ShopSection.Deals, "hildergrant",
                    new[] {
                        "Welcome, Weaver. Today's deals, and I'd bet my tail they're good ones.",
                        "Everything's for sale. Except me. Probably.",
                        "Fresh deals every morning. Luck favours the early riser.",
                        "Free ones first, Weaver. Never leave a sure bet on the table.",
                        "Gold for gems, gems for gold. The house always wins. I am the house.",
                    },
                    new[] { "Pleasure doing business.", "A fine wager, Weaver.", "Come back tomorrow. New odds." }),
                Keeper(db, ShopSection.Summoning, "ishan",
                    new[] {
                        "The stars say a summon is in your future. They usually do.",
                        "Tickets for the summoning gate. Each one opens a door to someone new.",
                        "I chart the sky; you make the wish. A fair trade.",
                        "A five-star? The constellations are cautiously optimistic.",
                        "Mind the step. I lose track of the ground when I'm stargazing.",
                    },
                    new[] { "May your next summon shine bright.", "Noted in the star charts.", "Fortune favours the patient." }),
                Keeper(db, ShopSection.Supplies, "brannoc",
                    new[] {
                        "Honey treats, shared freely. A guest should never leave hungry.",
                        "Atole for the young ones. Builds them up quick.",
                        "Tired? A Stamina Drink, and sit a while. Even a guardian rests.",
                        "Take what you need. Nobody goes hungry on my watch.",
                        "Careful, the jars are heavy. I'll carry them for you.",
                    },
                    new[] { "Eat well, Weaver.", "Share those with the little ones.", "Come back when the basket's empty." }),
                Keeper(db, ShopSection.Exchange, "marrek",
                    new[] {
                        "Gems, gold, Fang Crystals. Everything has a price, and I know them all.",
                        "No questions asked, no receipts given.",
                        "If it floats, I've traded it. If it sinks, I know where to dive.",
                        "Psst. Fang Crystals feed the Fangforge. Just saying.",
                        "Keep your voice down. The tide has ears.",
                    },
                    new[] { "Pleasure. Forget you saw me.", "Done and done.", "Coin changed hands. Nothing else did." }),
                Keeper(db, ShopSection.TotemHall, "elden",
                    new[] {
                        "Each Totem holds a hero's echo. Ascension draws it out.",
                        "Bronze for three stars, Silver for four, Gold for five. I wrote a treatise on it.",
                        "Every rank adds a little strength. Patience, Weaver.",
                        "Handle them gently. Some of these carvings are older than the Arches.",
                    },
                    new[] { "A wise investment.", "I'll note it in the ledger. Annotated.", "May they rise well." }),
            };
            shop.tonicXp = js.tonicXp; shop.treatBond = js.treatBond;
            shop.staminaDrink = 60;
            shop.items = new List<ShopItem>();
            foreach (var j in js.items)
                shop.items.Add(new ShopItem
                {
                    lifetimeLimit = j.lifetimeLimit,
                    id = j.id, displayName = j.name, description = j.desc, kind = Parse(j.kind, ShopItemKind.Gems), section = Parse(j.section, ShopSection.Supplies),
                    currency = Parse(j.currency, Currency.Gold), price = j.price, amount = Mathf.Max(1, j.amount), fangs = j.fangs, dailyLimit = j.dailyLimit,
                    icon = LoadSprite(Root + "/Art/Items/item_" + j.icon + ".png"), enabled = true
                });
        }

        static void CreateScene()
        {
            if (File.Exists(ScenePath)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera");
            var camera = cam.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(16, 10, 28, 255);
            camera.orthographic = true;
            cam.tag = "MainCamera";
            cam.AddComponent<AudioListener>();
            new GameObject("Aetherweave").AddComponent<GameRoot>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
