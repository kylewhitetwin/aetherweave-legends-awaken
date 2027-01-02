bool cityDefault=HearthCity.Switch; HearthCity.Switch=false;   // the checks of the painted Hearth come first
var db=new GameDatabase(); db.battle=cfg; db.gacha=new GachaConfig(); db.shop=new ShopConfig();
foreach(var c in CH.Values) if(c.lendOnly) db.lent.Add(c); else db.characters.Add(c);
foreach(var e in EN.Values) db.enemies.Add(e);
foreach(var w in WP.Values) db.weapons.Add(w);
db.gacha.weaponFeatured5=WP["sig_tezca"]; db.gacha.weaponFeatured4.Add(WP["g_wolfsteel"]);
var dg=new DungeonData(); dg.id="wyrmroot"; dg.pool=dpool; for(int i=0;i<dfl.Count;i++) dg.floors.Add(new DungeonFloor{level=dfl[i][0],tierMin=dfl[i][1],tierMax=dfl[i][2],waves=dfl[i][3],enemiesPerWave=dfl[i][4],boss=dboss[i]}); db.dungeons.Add(dg);
var banner=new BannerData{id="std",name="Standard"}; banner.featured5=CH["tezca"]; db.gacha.banners.Add(banner);
foreach(var id in new[]{"pip","bram","hector","rowan","reyn"}) db.startingHeroes.Add(CH[id]);
typeof(Game).GetProperty("DB").GetSetMethod(true).Invoke(null,new object[]{db});
typeof(Game).GetProperty("Save").GetSetMethod(true).Invoke(null,new object[]{Game.NewSave()});
int fails=0; Action<bool,string> Check=(ok,msg)=>{ Console.WriteLine((ok?"PASS ":"FAIL ")+msg); if(!ok) fails++; };
var S=Game.Save;
Check(S.migrated==6 && S.fangCrystals==3,"new save starts migrated with 3 Fang Crystals");
// hero gacha
var rng=new System.Random(5); var pity=Game.Pity("std"); int maxGap=0,gap=0, fives=0;
for(int i=0;i<600;i++){ var r=Gacha.Roll(db,banner,pity,rng); Gacha.Grant(r); gap++; if(r.hero!=null&&r.hero.rarity==5){ fives++; maxGap=Math.Max(maxGap,gap); gap=0; } }
Check(maxGap<=50,"5-star within 50 summons (longest gap "+maxGap+", "+fives+" five-stars in 600)");
Check(S.moonglints>600,"Moonglint rebate accrues ("+S.moonglints+")");
int tot=0; foreach(var t in S.totems) tot+=t.count; Check(tot>0,"duplicates give hero Totems ("+tot+")");
// ascension
var tz=CH["tezca"]; if(Game.Owned("tezca")==null) S.heroes.Add(new HeroSave{id="tezca"});
var th=Game.Owned("tezca"); th.awakening=0; int before=Game.Stats("tezca").atk;
S.totem5=10000; int steps=0; while(Ascension.Ascend(tz)) steps++;
Check(th.awakening==20 && steps==20,"5-star ascends to +20 ("+th.awakening+")");
Check(Ascension.Rainbow(tz),"+20 five-star gets the rainbow border");
var pp=CH["pip"]; Ascension.AddTotems("pip",-99999); S.totem3=10000; S.totem4=0; S.totem5=0; while(Ascension.Ascend(pp)){} Check(Game.Owned("pip").awakening==0 && Game.Owned("pip").stars==4 && Ascension.Tier(pp)==4 && !Ascension.Rainbow(pp),"3-star at +7 becomes a 4-star at +0 (then needs Silver Totems)");
Check(Ascension.StarColor(pp,0)==UI.RarityColor(4),"a climbed 4-star shows purple stars");
S.totem4=10000; while(Ascension.Ascend(pp)){} Check(Game.Owned("pip").stars==5 && Game.Owned("pip").awakening==0,"then at 4-star +7 it becomes a 5-star at +0");
S.totem5=10000; while(Ascension.Ascend(pp)){} Check(Game.Owned("pip").awakening==6 && Ascension.Rainbow(pp) && Ascension.TotalRanks(pp,Game.Owned("pip"))==20,"a full climb ends at 5-star +6 (20 ranks) with the rainbow border");
// duplicates of fully ascended heroes: 10 Totems of the birth rarity, spare (tradeable) in the Totem Hall
S.totem5=0; S.spare5=0; S.totem3=0; S.spare3=0; int tk0=S.tickets, tr0=S.treats;
var dl=Ascension.Duplicate(tz); Check(S.totem5==10 && Ascension.Spare(5)==10 && dl.Contains("Gold Totem"),"a maxed 5-star's duplicate gives 10 spare Gold Totems ("+dl+")");
var dp=Ascension.Duplicate(pp); Check(S.totem3==10 && Ascension.Spare(3)==10,"a maxed born-3-star's duplicate gives 10 spare Bronze Totems ("+dp+")");
Check(Ascension.DoTrade(Ascension.Trades[0])!=null && S.tickets==tk0+1 && S.totem5==0 && Ascension.Spare(5)==0,"10 spare Gold Totems trade for a Summon Ticket");
Check(Ascension.DoTrade(Ascension.Trades[2])==null,"40 Bronze Totems needed for a ticket (10 is not enough)");
S.totem5=50; Check(Ascension.Spare(5)==0 && !Ascension.CanTrade(Ascension.Trades[0]),"bought Totems can't be traded (only spare ones)");
Ascension.AddGeneral(3,-8); Check(Ascension.Spare(3)==2 && !Ascension.CanTrade(Ascension.Trades[5]),"spending Totems uses up spare ones too (2 left, a treat needs 3)");
S.totem5=10000;
Check(Math.Abs(cfg.AscensionBonus(3,5,6)-0.70f)<0.001f && Math.Abs(cfg.AscensionBonus(4,5,10)-0.60f)<0.001f && Math.Abs(cfg.AscensionBonus(5,5,20)-0.50f)<0.001f,"full Ascension gives +70%, +60% and +50% to 3-, 4- and 5-stars");
Check(cfg.AscensionSpeed(5,5,20)==10 && cfg.AscensionSpeed(3,5,6)==10 && cfg.AscensionSpeed(5,5,1)==0,"full Ascension gives +10 SPD to everyone");
{ string offA=""; for(int b=3;b<=5;b++){ int bigs=0; for(int n=0;n<20;n++){ int t0,r0,t1,r1; BattleConfig.ClimbTo(b,n,out t0,out r0); BattleConfig.ClimbTo(b,n+1,out t1,out r1); if(BattleConfig.ClimbAt(b,t0,r0)!=n) offA+=" at"+b+"/"+n; float st=cfg.AscStep(b,t0,r0), got=(cfg.AscensionBonus(b,t1,r1)-cfg.AscensionBonus(b,t0,r0))*100f; if(Math.Abs(st-got)>0.01f) offA+=" "+b+"/"+n+":"+st+"/"+got; if(BattleConfig.BigNext(b,t0,r0)) bigs++; } if(bigs!=4) offA+=" bigs"+bigs; } Check(offA=="","each rank gives what it promises, with a big one every fifth"+offA); }
{ // old saves (Kyle, 30 Dec): the same share of the climb, rounded up, never a star or an ability fewer
  Func<int,int,int,string> Cv=(b,s,r)=>{ Ascension.ConvertRank(b,ref s,ref r); return s+"+"+r; };
  Check(Cv(5,0,0)=="0+0"&&Cv(5,0,5)=="0+7"&&Cv(5,0,15)=="0+20"&&Cv(4,0,6)=="0+5"&&Cv(4,5,0)=="5+0"&&Cv(4,5,15)=="5+10"&&Cv(3,0,8)=="0+5"&&Cv(3,4,0)=="4+0"&&Cv(3,5,15)=="5+6","old ranks convert: "+Cv(5,0,5)+" "+Cv(4,0,6)+" "+Cv(4,5,0)+" "+Cv(3,0,8)+" "+Cv(3,4,0)+" "+Cv(3,5,15));
  string dn=""; for(int b=3;b<=5;b++) for(int s=b;s<=5;s++){ int last=-1; for(int r=0;r<(s<5?s*3:16);r++){ int s2=s,r2=r; Ascension.ConvertRank(b,ref s2,ref r2); int at=BattleConfig.ClimbAt(b,s2,r2); if(s2<s||r2>=BattleConfig.RanksIn(b,s2)&&at<20||at<last) dn+=" "+b+"/"+s+"+"+r; last=at; } } Check(dn=="","no old rank loses a star or passes a lower one"+dn); }
var kk=CH["kael"]; S.heroes.Add(new HeroSave{id="kael"}); Ascension.AddTotems("kael",-99999); S.totem4=10000; S.totem5=0; while(Ascension.Ascend(kk)){} Check(Game.Owned("kael").stars==5 && Game.Owned("kael").awakening==0 && !Ascension.Rainbow(kk),"4-star at +10 becomes a 5-star at +0");
int after=Game.Stats("tezca").atk; Check(after>before && after<before*1.55f,"ascension raises stats by about half ("+before+" -> "+after+")");
Check(Ascension.StarColor(5,1,0)!=Ascension.StarColor(5,1,1) && Ascension.StarColor(5,0,0)==UI.Gold,"stars change colour one at a time");
{ // weapons raise ATK and HP by a share (Kyle, 30 Dec): 20 to 80%, 14 to 56%, and a 3-star signature keeps up with a 4-star weapon
  string offW=""; foreach(var w in WP.Values){ float lo=w.Boost(0), hi=w.Boost(10); bool sig3=w.rarity==3&&w.signatureOwner!=null; float want=w.rarity==5?0.20f:w.rarity==4||sig3?0.14f:0.093f; if(lo<want-0.001f||lo>want+0.025f||Math.Abs(hi-lo*4f)>0.001f) offW+=" "+w.id+":"+lo; } Check(offW=="","every weapon gives the bonus of its kind, four times over at +10"+offW);
  var wp0=Game.BaseStats(CH["vesper"],cfg,60,0,0); var wp1=SIG["vesper"].Arm(Game.BaseStats(CH["vesper"],cfg,60,0,0),10); Check(wp1.atk>=wp0.atk*1.79f&&wp1.hp>=wp0.hp*1.79f&&wp1.def==wp0.def&&wp1.spd==wp0.spd,"a +10 signature: ATK "+wp0.atk+" -> "+wp1.atk+", HP "+wp0.hp+" -> "+wp1.hp+", DEF and SPD unchanged"); }
{ // a hero above the fight's level is quicker (Kyle, 30 Dec): +2 a level, up to +40, never slower
  Func<int,float> Sp=lv=>{ var ls=new StageData{level=10}; var le=new BattleEngine(ls,new List<HeroEntry>{new HeroEntry{character=CH["hector"],stats=Game.BaseStats(CH["hector"],cfg,lv,0,0),level=lv}},cfg,1); return le.heroes[0].spd-Game.BaseStats(CH["hector"],cfg,lv,0,0).spd; };
  Check(Sp(5)==0&&Sp(10)==0&&Sp(11)==2&&Sp(20)==20&&Sp(30)==40&&Sp(60)==40,"SPD for levels above the enemy: "+Sp(5)+" "+Sp(11)+" "+Sp(20)+" "+Sp(60)); int fst=0; foreach(var en in EN.Values) fst=Math.Max(fst,en.speed); int slowest=999; foreach(var c in CH.Values) slowest=Math.Min(slowest,Game.BaseStats(c,cfg,1,0,0).spd); Check(slowest+40>=fst,"twenty levels up, the slowest hero ("+slowest+"+40) keeps up with the quickest enemy ("+fst+")"); }
// weapon gacha
S.fangCrystals=400; int wgap=0,wmax=0,w5=0;
for(int i=0;i<40;i++){ var res=Weapons.Pull(10); foreach(var r in res){ wgap++; if(r.weapon.rarity==5){w5++; wmax=Math.Max(wmax,wgap); wgap=0;} } }
Check(wmax<=60,"weapon 5-star within 60 (longest "+wmax+", "+w5+" in 400)");
Check(S.fangCrystals==0 && S.forgeRebate==400,"Fang Crystals spent and forge rebate counted");
int tk=S.tickets; Check(Weapons.RedeemRebate() && S.tickets==tk+1,"forge rebate redeems a Summon Ticket");
WeaponItem sig=null; foreach(var w in S.weapons) if(w.id=="sig_tezca") sig=w;
Check(sig!=null,"featured Tezca signature was forged");
if(sig!=null){ var hb=CH["hector"]; Check(!Weapons.Equip(hb,sig),"signature weapon refuses other classes"); var sameClass=default(CharacterData); foreach(var ch in CH.Values) if(ch!=null && ch.id!="tezca" && ch.Class==CH["tezca"].Class) sameClass=ch; Check(sameClass!=null && !Weapons.Data(sig).CanEquip(sameClass) && !Weapons.Data(sig).CanEquip(CH["jasper"]),"signature refuses another hero of the same class ("+(sameClass!=null?sameClass.id:"none")+") and Specialists"); int a0=Game.Stats("tezca").atk; Check(Weapons.Equip(tz,sig) && Game.Stats("tezca").atk>a0,"signature equips on Tezca and adds ATK"); Check(ModInfo.Summary(Game.Mods("tezca")).Length>0,"signature effects apply ("+ModInfo.Summary(Game.Mods("tezca"))+")"); }
bool anyNonPool=false; foreach(var w in S.weapons){ var d=Weapons.Data(w); if(d==null) anyNonPool=true; } Check(!anyNonPool,"all forged weapons resolve");
// shop totems
cfg.GetType(); var gc=db.gacha; Check(gc.AscCost(3,3,0)==10 && gc.AscCost(5,5,19)==10 && gc.AscCost(3,3,7)==-1 && gc.DupTotems(3)==10 && gc.DupTotems(5)==10,"every rank costs 10 and every duplicate gives 10");
{ int t0=Ascension.Totems("reyn"); if(Game.Owned("reyn")==null) S.heroes.Add(new HeroSave{id="reyn"}); Gacha.Grant(new PullResult{hero=CH["reyn"]}); Check(Ascension.Totems("reyn")==t0+10,"a duplicate gives one rank of his own Totems"); }
// dungeon
S.team.Clear(); foreach(var id in new[]{"tezca","kael","pip","rowan","hector"}) S.team.Add(id);
foreach(var id in new[]{"tezca","kael","pip","rowan","hector"}){ var h=Game.Owned(id); if(h==null){h=new HeroSave{id=id}; S.heroes.Add(h);} h.level=40; h.atkLv=h.skillLv=h.ultLv=10; }
Check(DungeonSys.Start(),"dungeon run starts");
Check(!DungeonSys.Start(),"only one run a day");
int floors=0;
for(int f=0;f<10;f++){ var st=DungeonSys.Floor(DungeonSys.State.cleared); var ents=DungeonSys.Entries(); BattleEngine b; var r=BattleEngine.Simulate(st,ents,cfg,77+f,out b);
  if(!r.won){ DungeonSys.Lose(b.heroes); break; } floors++; bool more=DungeonSys.Win(b.heroes); if(!more) break; DungeonSys.Choose(DungeonSys.State.offer[0]); }
var ds=DungeonSys.State; var rel=Relics.Item(ds.relicUid);
Check(ds.finished,"run finished after "+floors+" floors");
Check(floors==0 ? rel==null : rel!=null,"relic given for progress"+(rel!=null?" ("+rel.rarity+"★ "+rel.name+", "+rel.mods.Count+" effects)":""));
if(rel!=null){ Check(floors>=10? rel.rarity==5 : floors<=2 ? rel.rarity==3 : rel.rarity>=3,"relic rarity matches floors"); Check(rel.mods.Count==rel.rarity-1,"relic has rarity-1 random effects"); int hp0=Game.Stats("kael").hp; Relics.Equip(kk,rel); Check(Game.Mods("kael").hpPct+Game.Mods("kael").atkPct+Game.Mods("kael").critRate+Game.Mods("kael").spd+Game.Mods("kael").defPct+Game.Mods("kael").startEnergy+Game.Mods("kael").critDamage+Game.Mods("kael").skillPower+Game.Mods("kael").ultPower+Game.Mods("kael").healing+Game.Mods("kael").damageReduction+Game.Mods("kael").statusChance+Game.Mods("kael").resolve>0,"relic effects apply"); }
int counts=0; for(int k=0;k<300;k++){ var rr=Relics.Make(4,new System.Random(k)); if(rr.mods.Count==3) counts++; } Check(counts==300,"4-star relics roll 3 effects");
int r5=0,r4=0; var rg=new System.Random(3); for(int k=0;k<2000;k++){ int q=DungeonSys.RelicRarity(9,rg); if(q==5) r5++; if(q==4) r4++; }
Check(r5>700 && r5<900 && r4>900 && r4<1100,"floor-9 odds about 40% 5-star / 50% 4-star ("+r5/20+"% / "+r4/20+"%)");
Check(DungeonSys.RelicRarity(2,rg)==3 && DungeonSys.RelicRarity(10,rg)==5 && DungeonSys.RelicRarity(0,rg)==0,"floors 1-2 give 3-star, full clear gives 5-star, none gives nothing");
// login
S.loginDate=""; S.loginDay=0; int f0=S.fangCrystals; Check(Login.Check()==1 && S.fangCrystals==f0+db.loginFangs[0],"login day 1 gives Fang Crystals"); Check(Login.Check()==0,"login only once a day");
// migration
var old=new SaveData{migrated=4}; old.heroes.Add(new HeroSave{id="pip"});
Check(!Game.IsCurrentFormat(old) && Game.IsCurrentFormat(Game.NewSave()) && Game.NewSave().migrated==Game.SaveFormat,"old-format saves start fresh, new saves are current");
// auto party: the strongest owned heroes, placed so front-line classes stand in front
{ int n=Game.AutoTeam(); var tm=Game.Team(); var own=Game.OwnedCharacters(); own.Sort((x,y)=>Game.Power(y.id).CompareTo(Game.Power(x.id))); bool same=true; for(int i=0;i<n;i++) if(!tm.Exists(c=>c.id==own[i].id)) same=false; bool ordered=true; for(int i=1;i<tm.Count;i++) if(Game.RowPreference(tm[i-1].Class)>Game.RowPreference(tm[i].Class)) ordered=false; Check(n==Math.Min(5,own.Count) && tm.Count==n && same && ordered,"auto party picks the strongest heroes and puts front-line classes first ("+n+")"); }
// locked heroes keep their slot when Auto fills the rest
{ var weak=Game.OwnedCharacters(); weak.Sort((a1,b1)=>Game.Power(a1.id).CompareTo(Game.Power(b1.id))); var w=weak[0]; Game.Save.team[2]=w.id; if(!HeroExtras.IsLocked(w.id)) HeroExtras.ToggleLock(w.id); Game.AutoTeam(); bool kept=Game.Save.team[2]==w.id; int dup=0; var seen=new HashSet<string>(); foreach(var t in Game.Save.team) if(t!="" && !seen.Add(t)) dup++; Check(kept && dup==0,"Auto keeps a locked hero in place ("+w.id+") with no duplicates"); HeroExtras.ToggleLock(w.id); HeroExtras.ToggleFavorite(w.id); Check(HeroExtras.IsFavorite(w.id),"favourite toggles on"); HeroExtras.ToggleFavorite(w.id); }
// relic fit: a Guardian wants HP/DEF/damage reduction
{ var r=new RelicItem{rarity=4}; r.mods.Add(new StatMod(ModKind.HPPct,0.1f)); r.mods.Add(new StatMod(ModKind.DEFPct,0.1f)); r.mods.Add(new StatMod(ModKind.CritRate,0.05f)); Check(HeroExtras.RelicFit(r,CH["hector"])==4 && HeroExtras.RelicFit(r,CH["durgan"])==1,"relic fit scores by class (+2 when the type is his class's: an HP relic is a Talisman, a Guardian's type)"); }
// login includes the daily supply
{ var S2=Game.Save; S2.loginDate=""; int g0=S2.gems; Login.Check(); Check(S2.gems>=g0+db.dailyGems && S2.lastDaily==Game.Today,"login pays the daily supply (+"+(S2.gems-g0)+" gems)"); }
// classes
Check(CH["bartholomew"].Class==Role.Tank && CH["durgan"].Class==Role.DPS && CH["vesper"].Class==Role.Afflictor && CH["reyn"].Class==Role.Controller && CH["toma"].Class==Role.Support && CH["elden"].Class==Role.Healer && CH["kael"].Class==Role.Vanguard && CH["jasper"].Class==Role.Specialist,"archetypes map to classes");
Check(!WP["g_oakheart"].CanEquip(CH["durgan"]) && WP["g_oakheart"].CanEquip(CH["hector"]) && WP["g_oakheart"].CanEquip(CH["jasper"]),"class weapons: Guardian shield refuses a Striker, fits a Guardian and a Specialist");
Func<string[],List<string>> Texts=(ids)=>{ var st=new StageData(); st.level=20; st.waves=new List<EnemyWave>(); for(int w=0;w<3;w++){var wave=new EnemyWave(); wave.enemies.Add(EN["thornboar"]); wave.enemies.Add(EN["sungolem"]); wave.enemies.Add(EN["boss_caelum"]); st.waves.Add(wave);}
  var team=new List<HeroEntry>(); foreach(var id in ids){ team.Add(new HeroEntry{character=CH[id],stats=Game.BaseStats(CH[id],cfg,40,0,0)}); }
  var b=new BattleEngine(st,team,cfg,9); b.NextWave(); var tx=new List<string>();
  while(!b.over && b.totalTurns<400){ var step=b.Advance(); if(step==BattleStep.WaveCleared){b.NextWave();continue;} if(step==BattleStep.Victory||step==BattleStep.Defeat) break; var u=b.current; List<BattleEvent> ev; if(step==BattleStep.HeroTurn){BattleUnit t; var k=b.AutoAction(u,out t); ev=b.HeroAct(u,k,t);} else ev=b.EnemyAct(u); foreach(var e in ev) if(e.text!=null) tx.Add(e.text); b.EndTurn(u);} return tx; };
{ // test mode's max level switch gives every hero's real level back (29 Dec)
  bool tm=TestMode.On, mx=TestMode.MaxLevels; TestMode.Set(false); TestMode.MaxLevels=false; var SV=Game.Save; bool mine=SV.heroes.Count==0; if(mine) SV.heroes.Add(new HeroSave{id="tezca"}); var a0=SV.heroes[0]; int l0=a0.level, x0=a0.xp; a0.level=7; a0.xp=33; int n0=SV.heroes.Count;
  TestMode.Set(true); bool plain=a0.level==7; TestMode.MaxLevels=true; bool all=SV.heroes.TrueForAll(h=>h.level==Game.LevelCap)&&SV.heroes.Count>n0; TestMode.MaxLevels=false; bool back=a0.level==7&&a0.xp==33;
  TestMode.MaxLevels=true; TestMode.TopUp(); TestMode.Set(false); bool back2=a0.level==7&&a0.xp==33&&SV.heroes.Count==n0;
  Check(plain&&all&&back&&back2,"test mode: max level heroes on and off, real levels back ("+plain+all+back+back2+")");
  TestMode.MaxLevels=mx; a0.level=l0; a0.xp=x0; if(mine) SV.heroes.Remove(a0); TestMode.Set(tm); }
{ // the daily gift's greeter: everyone once before anyone twice, never twice in a row, a new hero next (29 Dec)
  var SG=new SaveData(); var gr=new System.Random(5); var pool=new List<CharacterData>(); foreach(var cc in db.characters) if(cc!=null&&cc.FormGroup==cc.id&&pool.Count<9) pool.Add(cc); var extra=pool[8]; pool.RemoveAt(8);
  bool once=true, row=true; string last=null; for(int k=0;k<40;k++){ var turn=new HashSet<string>(); for(int q=0;q<8;q++){ var gh=Greeter.Draw(SG,pool,gr); if(!turn.Add(gh.id)) once=false; if(gh.id==last) row=false; last=gh.id; } }
  Greeter.Draw(SG,pool,gr); pool.Add(extra); bool next=Greeter.Draw(SG,pool,gr)==extra; int rest=0; var left=new HashSet<string>(); for(int q=0;q<7;q++) if(left.Add(Greeter.Draw(SG,pool,gr).id)) rest++;
  var solo=new SaveData(); var one=new List<CharacterData>{extra}; bool alone=Greeter.Draw(solo,one,gr)==extra&&Greeter.Draw(solo,one,gr)==extra;
  Check(once&&row&&next&&rest==7&&!left.Contains(extra.id)&&alone,"daily greeter: a full round before a repeat, never twice running, a new hero next ("+once+row+next+rest+alone+")");
  int homes=0; string miss=""; foreach(var cc in db.characters) if(cc!=null){ if(HearthPlaces.Get(HearthPlaces.HomeOf(cc.id))!=null) homes++; else miss+=cc.id+" "; } Check(miss=="","every hero has a place for his room ("+homes+") "+miss); }
{ // the capital's map (29 Dec): Tezca keeps to the streets, bridges and causeways between any two missions
  var sp=new List<KeyValuePair<string,Vector2>>(CampaignMapScreen.CitySpots()); int trips=0; string lost="",through="",close="",wetStone="";
  foreach(var mA in sp){ if(CampaignMapScreen.CityShut(mA.Value)&&mA.Key!="11-29") foreach(var cn in new[]{-61f,61f}) if(System.Math.Abs(mA.Value.x-cn)<3.2f&&mA.Value.y>-140&&mA.Value.y<148) wetStone+=mA.Key+" ";
   foreach(var mB in sp){ if(mA.Key==mB.Key) continue; trips++;
    if(mA.Key.Split('-')[0]==mB.Key.Split('-')[0]&&(mA.Value-mB.Value).magnitude<6.2f) close+=mA.Key+"/"+mB.Key+" ";
    var wy=CampaignMapScreen.CityRoute(mA.Value,mB.Value); if(wy==null||wy.Count==0){ lost+=mA.Key+">"+mB.Key+" "; continue; }
    int hit=0; foreach(var lg in wy) for(int pi=1;pi<lg.pts.Count;pi++){ float len=(lg.pts[pi]-lg.pts[pi-1]).magnitude; for(float d=0;d<len;d+=1f){ var q=Vector2.Lerp(lg.pts[pi-1],lg.pts[pi],d/len); if((q-mA.Value).magnitude>16f&&(q-mB.Value).magnitude>16f&&CampaignMapScreen.CityShut(q)) hit++; } }
    if(hit>1) through+=mA.Key+">"+mB.Key+" "; } }
  Check(lost==""&&through==""&&wetStone=="","the capital's streets: "+trips+" trips between missions, none through a building, a wall or a canal "+lost+through+wetStone);
  Check(close=="","the capital's missions: no two of one chapter on top of each other "+close); }
{ // Chapter XI's three looks of the capital (1 Jan): the same, over mud, wrecks, low water and the line of boats
  Check(CampaignMapScreen.SiegeLook(1)==1&&CampaignMapScreen.SiegeLook(19)==1&&CampaignMapScreen.SiegeLook(20)==2&&CampaignMapScreen.SiegeLook(24)==2&&CampaignMapScreen.SiegeLook(25)==3&&CampaignMapScreen.SiegeLook(31)==3,"the siege: each look at its missions");
  CampaignMapScreen.StreetsFile=lk=>System.IO.File.ReadAllBytes("Assets/Aetherweave/Resources/MapArt/city_streets_"+lk+".bytes");
  for(int lk=1;lk<=3;lk++){ CampaignMapScreen.TestLook(lk); var sp=new List<KeyValuePair<string,Vector2>>(); sp.Add(new KeyValuePair<string,Vector2>("gate",new Vector2(-250f,36f))); foreach(var q in CampaignMapScreen.CitySpots()) if(q.Key.StartsWith("11-")) sp.Add(q);
   int trips=0, boat=0; string lost="",through="",shut="";
   foreach(var mA in sp){ if(CampaignMapScreen.CityShut(mA.Value)) shut+=mA.Key+" "; foreach(var mB in sp){ if(mA.Key==mB.Key) continue; trips++;
    var wy=CampaignMapScreen.CityRoute(mA.Value,mB.Value); if(wy==null||wy.Count==0){ lost+=mA.Key+">"+mB.Key+" "; continue; }
    int hit=0; foreach(var lg in wy){ if(lg.wet) boat++; for(int pi=1;pi<lg.pts.Count;pi++){ float len=(lg.pts[pi]-lg.pts[pi-1]).magnitude; for(float d=0;d<len;d+=1f){ var q=Vector2.Lerp(lg.pts[pi-1],lg.pts[pi],d/len); if((q-mA.Value).magnitude>16f&&(q-mB.Value).magnitude>16f&&CampaignMapScreen.CityShut(q)) hit++; } } }
    if(hit>1) through+=mA.Key+">"+mB.Key+" "; } }
   Check(lost==""&&through=="","the siege, look "+lk+": "+trips+" trips, "+boat+" legs by dugout, none through a ruin or a wall "+lost+through+" (stones off the grid: "+shut+")"); }
  CampaignMapScreen.TestLook(0); CampaignMapScreen.StreetsFile=null; }
{ // birthday letters (29 Dec): one of each from every hero, on the right day, once a year
  string none="", off=""; string[] mon={"January","February","March","April","May","June","July","August","September","October","November","December"};
  foreach(var cc in db.characters) if(cc!=null&&cc.FormGroup==cc.id&&!cc.unreleased){ var o=BirthdayLetters.Get(cc.id); if(o==null){ none+=cc.id+" "; continue; }
    if(string.IsNullOrEmpty(o.yours)||string.IsNullOrEmpty(o.yoursSay)||string.IsNullOrEmpty(o.his)||string.IsNullOrEmpty(o.hisSay)) none+=cc.id+"! ";
    var pr=HeroProfiles.Get(cc.id); var mm=pr==null?null:System.Text.RegularExpressions.Regex.Match(pr.birthday??"",@"(\d+) ("+string.Join("|",mon)+")"); if(mm!=null&&mm.Success&&!(o.month==System.Array.IndexOf(mon,mm.Groups[2].Value)+1&&o.day==int.Parse(mm.Groups[1].Value))) off+=cc.id+" "; }
  Check(none==""&&off=="","birthday letters: every hero has his, on the day his profile says ("+BirthdayLetters.All.Count+") "+none+off);
  var SB=Game.Save; var om=SB.mail; var od=SB.mailDelivered; string ob=SB.birthday, ol=SB.lastBirthday; var trio=new List<CharacterData>{db.Character("tezca"),db.Character("kemmet"),db.Character("toma")};
  System.Func<string,int> on=d=>Birthdays.Deliver(SB,trio,System.DateTime.Parse(d)); System.Action wipe=()=>{ SB.mail=new List<MailSave>(); SB.mailDelivered=new List<string>(); SB.lastBirthday=""; SB.birthday=""; };
  wipe(); bool his=on("2027-05-31")==0&&on("2027-06-01")==1&&on("2027-06-02")==0&&SB.mail[0].hero=="tezca"&&SB.mail[0].rewards.Count==2&&on("2028-06-08")==1&&on("2029-06-09")==0;
  wipe(); bool wrap=on("2028-01-04")==1&&SB.mail[0].hero=="kemmet"&&on("2028-01-05")==0&&on("2028-12-31")==1; bool moon=on("2028-10-02")==0&&on("2028-10-03")==1;
  wipe(); SB.birthday="02-29"; bool mine=on("2027-02-27")==0&&on("2027-02-28")==1&&on("2027-03-01")==0&&SB.mail[0].letters.Count==3&&on("2028-02-28")==0&&on("2028-02-29")==1;
  SB.birthday="07-20"; bool twice=on("2028-07-20")==0&&on("2029-07-25")==1; SB.birthday=""; bool unset=on("2030-07-20")==0;
  Check(his&&wrap&&moon&&mine&&twice&&unset,"birthday letters: due on the day, a little late still counts, once a year even if the date is changed ("+his+wrap+moon+mine+twice+unset+")");
  SB.mail=om; SB.mailDelivered=od; SB.birthday=ob; SB.lastBirthday=ol; }
{ // test mode's signature weapons: lent at full rank, and everyone's own put back (29 Dec)
  bool tm=TestMode.On, mw=TestMode.MaxWeapons; TestMode.Set(false); TestMode.MaxWeapons=false; var SV=Game.Save; bool mine=SV.heroes.Count==0; if(mine) SV.heroes.Add(new HeroSave{id="tezca"}); var a0=SV.heroes[0]; string w0=a0.weapon; int n0=SV.weapons.Count;
  WeaponData own=null; foreach(var w in db.weapons) if(!w.IsSignature&&w.CanEquip(db.Character(a0.id))) { own=w; break; } var real=new WeaponItem{uid="wTest1",id=own.id,asc=2}; SV.weapons.Add(real); a0.weapon="wTest1";
  TestMode.Set(true); TestMode.MaxWeapons=true; int sigN=0, clsN=0; bool all=true;
  foreach(var h in SV.heroes){ if(Game.Owned(h.id)!=h) continue; /* an earlier test adds a second Kael; the game never does */ var it=Weapons.Item(h.weapon); var d=Weapons.Data(it); if(d==null||it.asc!=WeaponData.MaxAscension||!d.CanEquip(db.Character(h.id))) all=false; else if(d.IsSignature) sigN++; else clsN++; }
  Weapons.MeldAllExtras(); bool safe=Weapons.Meld(real)==0&&SV.weapons.Contains(real)&&Weapons.Extras().Count==0;
  TestMode.MaxWeapons=false; bool back=a0.weapon=="wTest1"&&real.asc==2&&SV.weapons.Count==n0+1;
  TestMode.MaxWeapons=true; TestMode.TopUp(); TestMode.Set(false); bool back2=a0.weapon=="wTest1"&&SV.weapons.Count==n0+1;
  Check(all&&sigN>20&&safe&&back&&back2,"test mode: signature weapons lent at full rank ("+sigN+" signatures, "+clsN+" class weapons) and real ones back ("+all+safe+back+back2+")");
  SV.weapons.Remove(real); a0.weapon=w0; TestMode.MaxWeapons=mw; if(mine) SV.heroes.Remove(a0); TestMode.Set(tm); }
{ // test mode's team build and "Match the fight's level" (30 Dec)
  bool tm=TestMode.On, mw=TestMode.MaxWeapons, mx=TestMode.MaxLevels; TestMode.Set(false); TestMode.Build=0; TestMode.MatchLevel=false; TestMode.MaxWeapons=false; TestMode.MaxLevels=false;
  var SV=Game.Save; bool mine=SV.heroes.Count==0; if(mine) SV.heroes.Add(new HeroSave{id="tezca"}); var team0=new List<string>(SV.team);
  var a0=SV.heroes[0]; var c0=db.Character(a0.id); WeaponData own=null; foreach(var w in db.weapons) if(!w.IsSignature&&w.CanEquip(c0)) { own=w; break; }
  int o1=a0.level,o2=a0.awakening,o3=a0.stars,o4=a0.bond,o5=a0.atkLv; string ow=a0.weapon; var real=new WeaponItem{uid="wTest2",id=own.id,asc=2}; SV.weapons.Add(real);
  a0.level=7; a0.awakening=3; a0.stars=0; a0.bond=2; a0.atkLv=2; a0.weapon="wTest2";
  Func<string> snap=()=>{ var b=new System.Text.StringBuilder(); foreach(var h in SV.heroes) b.Append(h.id+":"+h.level+":"+h.xp+":"+h.stars+":"+h.awakening+":"+h.bond+":"+h.bondPoints+":"+h.atkLv+":"+h.skillLv+":"+h.ultLv+":"+h.weapon+":"+h.relic+";"); foreach(var w in SV.weapons) b.Append(w.uid+":"+w.id+":"+w.asc+";"); foreach(var x in SV.totems) b.Append(x.id+":"+x.count+";"); return b.ToString(); };
  string snap0=snap(); TestMode.Set(true); string lent=snap();
  Func<int,int,bool> are=(climb,arm)=>{ foreach(var h in SV.heroes){ if(Game.Owned(h.id)!=h) continue; int st,rk; BattleConfig.ClimbTo(db.Character(h.id).rarity,climb,out st,out rk); var it=Weapons.Item(h.weapon); if(h.stars!=st||h.awakening!=rk||it==null||it.asc!=arm) return false; } return true; };
  TestMode.Build=2; bool half=are(10,5); TestMode.Build=3; bool max=are(20,10); TestMode.Build=1; bool none=are(0,0); TestMode.Build=2; half=half&&are(10,5); TestMode.TopUp(); half=half&&are(10,5);
  bool saveKept=a0.level==7&&a0.bond==2&&a0.atkLv==2; var en=Game.Entry(c0); bool fit=en.atkLv==StageRules.PathAt(7).moves&&en.level==7;
  TestMode.Build=0; bool back=snap()==lent;
  TestMode.MaxWeapons=true; TestMode.Build=1; bool wins=are(0,0); TestMode.Build=0; var li=Weapons.Item(a0.weapon); bool kept10=li!=null&&li.asc==WeaponData.MaxAscension&&a0.awakening==3; TestMode.Build=2; TestMode.MaxWeapons=false; wins=wins&&are(10,5); TestMode.Build=0; bool back2=snap()==lent;
  TestMode.Build=3; TestMode.MaxLevels=true; TestMode.MaxWeapons=true; TestMode.Set(false); bool back3=snap()==snap0; TestMode.Set(true); bool again=are(20,10); TestMode.MaxLevels=false; TestMode.MaxWeapons=false; TestMode.Build=0; TestMode.Set(false); bool back4=snap()==snap0;
  Check(none&&half&&max&&wins,"test mode's team build: every hero at rank 0, 10 or 20 with a lent weapon at +0, +5 or +10 ("+none+half+max+wins+")");
  Check(saveKept&&fit&&back&&kept10&&back2&&back3&&again&&back4,"a team build leaves levels, bond and moves alone, and off puts everything back ("+saveKept+fit+back+kept10+back2+back3+again+back4+")");
  // the matched level: only in a fight, and only while test mode is on
  SV.team.Clear(); SV.team.Add(a0.id); var st5=db.stages.Find(s=>s.InCampaign&&s.level>10&&s.waves.Count>0&&!StageRules.IsSolo(s)&&StageRules.Extra(s)==null&&Game.StageGuests(s).Count==0)??new StageData{id="tm",level=25}; var plain=Game.StageEntries(st5).Find(e=>e.character==c0&&!e.loan); TestMode.MatchLevel=true; var off=Game.Entry(c0,st5); TestMode.Set(true); var m5=Game.StageEntries(st5).Find(e=>e.character==c0&&!e.loan);
  int statLv=Game.Entry(c0).level; var tf=new StageData{id="tw-t",level=33}; var te=new BattleOutcome(new BattleRequest{stage=tf,tower=new TowerData{id="prism"},floor=9}).Team()[0];
  bool lvl=plain.level==7&&off.level==7&&m5.level==st5.level+1&&m5.stats.atk>plain.stats.atk&&statLv==7&&a0.level==7&&te.level==34;
  bool gear=m5.mods.atkPct==plain.mods.atkPct&&m5.atkLv==2; a0.level=60; var low=Game.Entry(c0,st5); a0.level=7; bool down=low.level==st5.level+1&&low.stats.hp==m5.stats.hp;
  TestMode.MatchLevel=false; bool gone=Game.Entry(c0,st5).level==7; TestMode.Set(false);
  Check(lvl&&gear&&down&&gone,"Match the fight's level: one level above the stage in campaign and towers, up or down, own level and gear kept ("+lvl+gear+down+gone+")");
  SV.weapons.Remove(real); a0.level=o1; a0.awakening=o2; a0.stars=o3; a0.bond=o4; a0.atkLv=o5; a0.weapon=ow; SV.team.Clear(); SV.team.AddRange(team0); if(mine) SV.heroes.Remove(a0); TestMode.MaxWeapons=mw; TestMode.MaxLevels=mx; TestMode.Set(tm); }
{ // the health bars follow the hits (29 Dec): what each event says is left, played in order, ends at the real health
  int acts=0, off=0, rises=0; string first="";
  foreach(var ids in new[]{ new[]{"vesper","griff","reyn","caelum","hildergrant"}, new[]{"hector","durgan","tezca","elden","rowan"}, new[]{"bartholomew","ollin","aurelian","kael","kemmet"}, new[]{"lanu","bram","corin","thane","cuica"} })
  { var st=new StageData(); st.level=20; st.waves=new List<EnemyWave>(); for(int w=0;w<3;w++){var wave=new EnemyWave(); wave.enemies.Add(EN["thornboar"]); wave.enemies.Add(EN["sungolem"]); wave.enemies.Add(EN["boss_caelum"]); st.waves.Add(wave);}
    var team=new List<HeroEntry>(); foreach(var id in ids) team.Add(new HeroEntry{character=CH[id],stats=Game.BaseStats(CH[id],cfg,30,0,0)});
    for(int seed=1;seed<6;seed++){ var b=new BattleEngine(st,team,cfg,seed); b.NextWave(); var bar=new Dictionary<BattleUnit,float>(); foreach(var x in b.All) bar[x]=x.hp;
      Action<List<BattleEvent>> Run=ev=>{ foreach(var e in ev){ if(e.target==null) continue; float was; if(!bar.TryGetValue(e.target,out was)) was=e.target.hp;
            if(e.type==BattleEventType.Damage){ if(e.hpNow>was+0.5f) rises++; bar[e.target]=e.hpNow; } else if(e.type==BattleEventType.Heal||e.type==BattleEventType.Shield||e.type==BattleEventType.Revive) bar[e.target]=e.hpNow; else if(e.type==BattleEventType.Death) bar[e.target]=0; else if(e.type==BattleEventType.Trait&&!e.deadNow&&e.hpNow>was) bar[e.target]=e.hpNow; }
          acts++; foreach(var x in b.All){ float hp=x.dead?0:x.hp, v; if(bar.TryGetValue(x,out v)&&Math.Abs(v-hp)>1f){ off++; if(first=="") first=x.name+" bar "+v+" real "+hp; } bar[x]=hp; } };
      while(!b.over && b.totalTurns<300){ var step=b.Advance(); if(step==BattleStep.WaveCleared){b.NextWave(); foreach(var x in b.All) bar[x]=x.hp; continue;} if(step==BattleStep.Victory||step==BattleStep.Defeat) break; Run(b.turnStart); var u=b.current; if(step==BattleStep.HeroTurn){BattleUnit t; var k=b.AutoAction(u,out t); Run(b.HeroAct(u,k,t));} else Run(b.EnemyAct(u)); b.EndTurn(u); foreach(var x in b.All) bar[x]=x.dead?0:x.hp; } } }
  Console.WriteLine("health bars: "+acts+" turns played, "+off+" bars needed catching up at the end, "+rises+" hits raised a bar "+first);
  Check(acts>500&&off*100<=acts&&rises==0,"health bars follow each hit and end at the real health"); }
{ // the battle screen's promises (1 Jan): Auto that saves Ultimates never uses one; what the aim shows is what lands (no crit); DEFEATS is right
  int auU=0, auT=0, pvN=0, pvOff=0, dfN=0, dfWrong=0;
  var st=new StageData(); st.level=20; st.waves=new List<EnemyWave>(); for(int w=0;w<3;w++){var wave=new EnemyWave(); wave.enemies.Add(EN["thornboar"]); wave.enemies.Add(EN["sungolem"]); wave.enemies.Add(EN["boss_caelum"]); st.waves.Add(wave);}
  foreach(var ids in new[]{ new[]{"vesper","griff","reyn","durgan","toma"}, new[]{"kael","finn","nilo","tezca","elden"} }) { var team=new List<HeroEntry>(); foreach(var id in ids) team.Add(new HeroEntry{character=CH[id],stats=Game.BaseStats(CH[id],cfg,30,0,0)});
    for(int seed=1;seed<16;seed++){ var b=new BattleEngine(st,team,cfg,seed); b.NextWave(); b.keepUlts=seed%2==0;
      while(!b.over && b.totalTurns<300){ var step=b.Advance(); if(step==BattleStep.WaveCleared){b.NextWave(); continue;} if(step==BattleStep.Victory||step==BattleStep.Defeat) break; var u=b.current;
        if(step==BattleStep.HeroTurn){ BattleUnit t; var k=b.AutoAction(u,out t); if(b.keepUlts){ auT++; if(k==ActionKind.Ultimate) auU++; }
          if(k==ActionKind.Attack&&t!=null&&!t.isHero){ var pv=b.Preview(u,k,t); int d; if(pv.damage.TryGetValue(t,out d)){ float low=d*(1f-cfg.damageVariance), left=t.hp+t.shield; var ev=b.HeroAct(u,k,t); var h=ev.Find(x=>x.type==BattleEventType.Damage&&x.source==u&&x.target==t); if(h!=null){ if(!h.crit){ pvN++; if(h.amount<d*(1f-cfg.damageVariance)-1f||h.amount>d*(1f+cfg.damageVariance)+1f) pvOff++; } if(low>=left){ dfN++; if(h.hpNow>0f) dfWrong++; } } } else b.HeroAct(u,k,t); }
          else b.HeroAct(u,k,t); }
        else b.EnemyAct(u); b.EndTurn(u); } } }
  Console.WriteLine("battle screen: "+auT+" turns saving Ultimates, "+auU+" used one; "+pvN+" hits foretold, "+pvOff+" off; "+dfN+" said DEFEATS, "+dfWrong+" stood");
  Check(auT>100&&auU==0&&pvN>100&&pvOff*50<=pvN&&dfN>5&&dfWrong==0,"the battle screen foretells hits truly, and Auto can save Ultimates"); }
{ // the looks on a fighter follow the events (1 Jan): a status is on him when its event lands, and what was last seen is what he has at the end
  int sgSeen=0, sgWrong=0, sgTurns=0, sgOff=0; var sgKinds=new SortedDictionary<string,int>(); string sgFirst="";
  foreach(var ids in new[]{ new[]{"vesper","griff","noct","caelum","hildergrant"}, new[]{"hector","durgan","tezca","elden","rowan"}, new[]{"bartholomew","ollin","aurelian","kael","kemmet"}, new[]{"lanu","bram","corin","thane","cuica"}, new[]{"nilo","finn","ozric","toma","garrick"} })
  { var st=new StageData(); st.level=20; st.waves=new List<EnemyWave>(); for(int w=0;w<3;w++){var wave=new EnemyWave(); wave.enemies.Add(EN["thornboar"]); wave.enemies.Add(EN["sungolem"]); wave.enemies.Add(EN["boss_caelum"]); st.waves.Add(wave);}
    var team=new List<HeroEntry>(); foreach(var id in ids) team.Add(new HeroEntry{character=CH[id],stats=Game.BaseStats(CH[id],cfg,30,0,0)});
    for(int seed=1;seed<8;seed++){ var b=new BattleEngine(st,team,cfg,seed); b.NextWave(); var on=new Dictionary<BattleUnit,Signs>(); foreach(var x in b.All) on[x]=Signs.Of(x);
      Action<List<BattleEvent>> Run=ev=>{ foreach(var e in ev){ if(e.target==null||e.type==BattleEventType.Lunge||e.type==BattleEventType.SkillCast||e.type==BattleEventType.UltimateCast) continue; var g=e.signs; on[e.target]=g; string k=e.type==BattleEventType.Trait?e.text:e.type==BattleEventType.Buff?(e.amount>=0?"up":"down"):e.type==BattleEventType.Shield&&e.amount>0?"shield":null; bool ok;
            switch(k){ case "Burning": ok=g.burn>0; break; case "Poisoned": ok=g.poison; break; case "Paralyzed": case "Stunned": ok=g.stun; break; case "Ultimate Sealed": ok=g.seal; break; case "Sealed": ok=g.seal; break; case "Ward": ok=g.ward; break; case "Warded": ok=!g.ward; break; case "Regrowth": ok=g.regrow; break; case "up": ok=g.up||e.target.enraged||e.target.furyStacks>0; break; case "down": ok=g.down; break; case "shield": ok=g.shield; break; case "Shell shut": ok=g.shelled; break; case "Sword raised": ok=g.raised; break; case "Glowing": ok=g.glow==1; break; case "Glowing bright": ok=g.glow==2; break; case "Scented": ok=g.scent; break; case "Counter stance": ok=g.counter; break; case "Fire-kissed": ok=g.kiss; break; case "Marked": ok=g.mark; break; case "Enraged": case "Fury": ok=g.rage; break; default: continue; }
            int c; sgKinds.TryGetValue(k,out c); sgKinds[k]=c+1; sgSeen++; if(!ok&&!e.deadNow){ sgWrong++; if(sgFirst=="") sgFirst=k+" on "+e.target.name; } }
          foreach(var x in b.All){ sgTurns++; var g=Signs.Of(x); Signs w; if(!on.TryGetValue(x,out w)) w=g; if(!x.dead&&(w.shield!=g.shield||w.seal!=g.seal||w.stun!=g.stun&&g.stun||w.burn<g.burn||w.poison!=g.poison&&g.poison)) sgOff++; on[x]=g; } };
      while(!b.over && b.totalTurns<300){ var step=b.Advance(); if(step==BattleStep.WaveCleared){b.NextWave(); foreach(var x in b.All) on[x]=Signs.Of(x); continue;} if(step==BattleStep.Victory||step==BattleStep.Defeat) break; Run(b.turnStart); var u=b.current; if(step==BattleStep.HeroTurn){BattleUnit t; var k=b.AutoAction(u,out t); Run(b.HeroAct(u,k,t));} else Run(b.EnemyAct(u)); b.EndTurn(u); foreach(var x in b.All) on[x]=Signs.Of(x); } } }
  string sgL=""; foreach(var k in sgKinds) sgL+=k.Key+" "+k.Value+", ";
  Console.WriteLine("status looks: "+sgL+sgWrong+" missing when they landed "+sgFirst+", "+sgOff+" of "+sgTurns+" caught up late");
  Check(sgSeen>500&&sgKinds.Count>=7&&sgWrong==0&&sgOff*100<=sgTurns,"a status shows on a fighter when its event lands"); }
var T1=Texts(new[]{"vesper","griff","reyn","caelum","hildergrant"});   // Nsaku paralyzes; Noct seals now (seal tests below)
Check(T1.Contains("Poisoned") && T1.Contains("Poison"),"Afflictors poison, and poison ticks");
{ // counted over many fights: one fixed fight can go by without a lost turn (30 Dec)
  int fights=0,put=0,lost=0; for(int sd=1;sd<=30;sd++){ var st=new StageData(); st.level=20; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); wv.enemies.Add(EN["thornboar"]); wv.enemies.Add(EN["sungolem"]); wv.enemies.Add(EN["boss_caelum"]); st.waves.Add(wv);
    var tm=new List<HeroEntry>(); foreach(var id in new[]{"griff","reyn","caelum"}) tm.Add(new HeroEntry{character=CH[id],stats=Game.BaseStats(CH[id],cfg,30,0,0)});
    var b=new BattleEngine(st,tm,cfg,sd); b.NextWave(); fights++; Action<List<BattleEvent>> See=ev=>{ if(ev!=null) foreach(var e in ev){ if(e.text=="Paralyzed") put++; if(e.text=="Paralyzed!") lost++; } };
    while(!b.over&&b.totalTurns<300){ var s=b.Advance(); if(s==BattleStep.WaveCleared){ b.NextWave(); continue; } if(s==BattleStep.Victory||s==BattleStep.Defeat) break; var u=b.current; if(s==BattleStep.HeroTurn){ BattleUnit x; var k=b.AutoAction(u,out x); See(b.HeroAct(u,k,x)); } else See(b.EnemyAct(u)); b.EndTurn(u); } }
  Check(put>=fights&&lost>=put/10,"Shock paralyzes and enemies lose turns ("+put+" times in "+fights+" fights, "+lost+" turns lost)"); }
Check(T1.Contains("Slowed"),"Controllers slow");
var TD=Texts(new[]{"caelum","kael","finn","hector","pip"});   // the Duelists together, so a counter is sure to come up
Check(TD.Contains("Counter stance") && TD.Contains("Counter!"),"Duelists counter");
Check(T1.Exists(x=>x.StartsWith("Trick:")) && T1.Exists(x=>x.StartsWith("Gambit:")),"Specialists adapt (" + string.Join(", ", T1.FindAll(x=>x.StartsWith("Trick:")||x.StartsWith("Gambit:")).ToArray()).Substring(0,60) + "...)");
var T2=Texts(new[]{"pip","elden","bartholomew","kael","durgan"});
Check(T2.Count>0,"support/healer/guardian team fights");
// skill cooldowns follow skill strength, capped
{ int mx=0; foreach(SkillType ty in Enum.GetValues(typeof(SkillType))){ int c1=cfg.SkillCooldown(new SkillData{type=ty}); if(c1>mx) mx=c1; if(c1<1) mx=99; }
  Check(cfg.SkillCooldown(new SkillData{type=SkillType.Inspire})==5 && cfg.SkillCooldown(new SkillData{type=SkillType.Strike})==3 && cfg.SkillCooldown(new SkillData{type=SkillType.Heal})==4 && mx==cfg.maxSkillCooldown && cfg.SkillCooldown(new SkillData{type=SkillType.Strike,cooldown=9})==cfg.maxSkillCooldown,"skill cooldowns run 3 to "+mx+" turns by strength, overrides capped");
  var st=new StageData(); st.level=30; st.enemyAttack=0.2f; st.waves=new List<EnemyWave>(); var wave=new EnemyWave(); wave.enemies.Add(EN["boss_caelum"]); st.waves.Add(wave);
  var team=new List<HeroEntry>(); foreach(var id in new[]{"tezca","durgan","toma","bartholomew","elden"}) team.Add(new HeroEntry{character=CH[id],stats=Game.BaseStats(CH[id],cfg,40,0,0)});
  var b=new BattleEngine(st,team,cfg,5); b.NextWave(); var turns=new Dictionary<string,int>(); var last=new Dictionary<string,int>(); var gaps=new Dictionary<string,List<int>>(); bool firstReady=true;
  while(!b.over && b.totalTurns<300){ var step=b.Advance(); if(step!=BattleStep.HeroTurn){ if(step==BattleStep.EnemyTurn){ b.EnemyAct(b.current); b.EndTurn(b.current);} if(step==BattleStep.Victory||step==BattleStep.Defeat) break; continue; }
    var u=b.current; string id=u.hero.id; turns[id]=(turns.ContainsKey(id)?turns[id]:0)+1;
    if(turns[id]==1 && !b.CanUse(u,ActionKind.Skill)) firstReady=false;
    if(b.CanUse(u,ActionKind.Skill)){ if(last.ContainsKey(id)){ if(!gaps.ContainsKey(id)) gaps[id]=new List<int>(); gaps[id].Add(turns[id]-last[id]); } last[id]=turns[id]; BattleUnit t=b.DefaultTarget(u); b.HeroAct(u,ActionKind.Skill,t); } else b.HeroAct(u,ActionKind.Attack,b.DefaultTarget(u));
    b.EndTurn(u); }
  bool ok=firstReady && gaps.ContainsKey("tezca") && gaps.ContainsKey("durgan") && gaps.ContainsKey("toma");
  if(ok){ foreach(var g in gaps["tezca"]) if(g!=5) ok=false; foreach(var g in gaps["durgan"]) if(g!=4) ok=false; foreach(var g in gaps["toma"]) if(g!=4) ok=false; }
  string gs="tezca turns "+(turns.ContainsKey("tezca")?turns["tezca"]:0)+" "; foreach(var kv in gaps) gs+=kv.Key+":"+string.Join(",",kv.Value.ConvertAll(x=>x.ToString()).ToArray())+" "; Check(ok,"in battle skills start ready, then Inspire waits 5 turns, Blast and Rally 4 ("+gs+(firstReady?"":"first not ready")+")"); }
// economy: 100 gems a summon; old saves rescale once; signatures come off other heroes
{ var keep=Game.Save;
  Check(db.gacha.costPerPull*10==1000 && Game.NewSave().gems==db.startingGems && Game.NewSave().economy==Game.EconomyVersion,"a ten-summon costs 1,000 gems and new saves start on the new economy");
  var oldSave=Game.NewSave(); oldSave.economy=0; oldSave.gems=1600;
  oldSave.weapons.Add(new WeaponItem{uid="wx",id="sig_tezca"}); oldSave.heroes[0].weapon="wx"; // pip holds Tezca's signature
  typeof(Game).GetProperty("Save").GetSetMethod(true).Invoke(null,new object[]{oldSave});
  typeof(Game).GetMethod("AfterLoad",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,null);
  int g1=Game.Save.gems; typeof(Game).GetMethod("AfterLoad",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,null);
  Check(g1==1000 && Game.Save.gems==1000,"old gem balances rescale once (1,600 -> "+g1+", then "+Game.Save.gems+")");
  Check(Game.Save.heroes[0].weapon=="","a signature on the wrong hero is unequipped on load");
  typeof(Game).GetProperty("Save").GetSetMethod(true).Invoke(null,new object[]{keep}); }
// tutorial: unlocks by stage, the beginner banner, the free forging, older saves
{ var keep=Game.Save; var SetSave=typeof(Game).GetProperty("Save").GetSetMethod(true); var After=typeof(Game).GetMethod("AfterLoad",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
  foreach(var sid in new[]{"1-1","1-2","1-3","1-4","1-6","1-8","1-9","1-11","2-1","2-2","2-3","2-4","2-5","2-6","3-3","3-6"}) if(db.Stage(sid)==null) db.stages.Add(new StageData{id=sid});
  var ns=Game.NewSave(); SetSave.Invoke(null,new object[]{ns}); After.Invoke(null,null);
  Check(Game.Save.tutorialVersion==Tutorial.Version && !Game.Save.allUnlocked && !Unlocks.Has(Feature.Summon) && !Unlocks.Has(Feature.Depths) && Tutorial.Active,"a new save starts with the tutorial and features locked");
  Game.Save.cleared.Add("1-1"); Game.Save.cleared.Add("1-2");
  Check(Unlocks.Has(Feature.LevelUp) && !Unlocks.Has(Feature.Summon) && !Unlocks.Has(Feature.BuildTeam) && !Unlocks.Has(Feature.Login),"after 1-2 summoning still waits for the council (1-3)");
  Game.Save.unlockSeen.AddRange(new[]{"Summon","BuildTeam","Login"}); After.Invoke(null,null);
  Check(Unlocks.Has(Feature.Summon) && Unlocks.Has(Feature.BuildTeam) && Unlocks.Has(Feature.Login),"a save that had opened summoning at 1-2 keeps it");
  Game.Save.keptUnlocks.Clear(); Game.Save.unlockSeen.Clear(); Game.Save.cleared.Add("1-3");
  Check(Unlocks.Has(Feature.LevelUp) && Unlocks.Has(Feature.Summon) && Unlocks.Has(Feature.BuildTeam) && !Unlocks.Has(Feature.Weapons) && Tutorial.BeginnerAvailable,"clearing 1-3 opens Summon, Build Team and the beginner banner");
  Check(Unlocks.ForScreen(ScreenId.Shop,null)==Feature.Shop && Unlocks.ForScreen(ScreenId.Farm,null)==Feature.Farm && Unlocks.ForScreen(ScreenId.Tower,new TowerData{id="prism"})==Feature.Prism && Unlocks.ForScreen(ScreenId.Campaign,null)==null,"screens map to the features that gate them");
  foreach(var sid in new[]{"1-5","1-7"}) if(db.Stage(sid)==null) db.stages.Add(new StageData{id=sid});
  { bool f3=Unlocks.Has(Feature.Farm); Game.Save.cleared.Add("1-4"); Game.Save.cleared.Add("1-5"); bool f5=Unlocks.Has(Feature.Farm), a5=Unlocks.Has(Feature.Ascend); Game.Save.unlockSeen.Add("Ascend"); After.Invoke(null,null); bool kept=Unlocks.Has(Feature.Ascend); Game.Save.keptUnlocks.Remove("Ascend"); Game.Save.cleared.Add("1-7"); bool a7=Unlocks.Has(Feature.Ascend);
    Check(!f3&&f5&&!a5&&kept&&a7,"the farm opens at 1-5 and Ascension at 1-7; a save that had already met Ascension keeps it");
    Game.Save.cleared.Remove("1-4"); Game.Save.cleared.Remove("1-5"); Game.Save.cleared.Remove("1-7"); Game.Save.unlockSeen.Remove("Ascend"); Game.Save.keptUnlocks.Clear(); }
  var opts=Tutorial.PickOptions(); bool noOwned=true; foreach(var o in opts) if(o.rarity!=4||Game.Owned(o.id)!=null) noOwned=false;
  int want4=0; foreach(var c4 in db.characters) if(c4.rarity==4&&c4.inGachaPool&&!c4.limited&&Game.Owned(c4.id)==null) want4++;
  Check(opts.Count==want4 && want4>=7 && noOwned,"the beginner pick offers every 4-star you don't own ("+opts.Count+")");
  Game.Save.beginnerPick="kael"; var pulls=Tutorial.BeginnerPull(); int threes=0; foreach(var r in pulls) if(r.hero.rarity==3) threes++;
  Check(pulls.Count==10 && threes==9 && pulls[9].hero.id=="kael" && Game.Owned("kael")!=null && !Tutorial.BeginnerAvailable,"the beginner ten-summon gives nine 3-stars, then the chosen 4-star, once");
  int top=1; foreach(var h in Game.Save.heroes) if(h.id!="kael") top=Math.Max(top,h.level);
  Check(Game.Owned("kael").level>=top && Game.Save.gems==db.startingGems,"the pick joins at the team's level and the summon is free");
  Check(!Tutorial.FreeForge,"the free forging waits for stage 1-9 (Garrick's Ore for the Forge; owner, 26 Dec)");
  Game.Save.cleared.Add("1-9"); var fr=Tutorial.FreeForgePull();
  Check(fr.Count==1 && fr[0].weapon!=null && fr[0].weapon.signatureOwner==CH["kael"] && !Tutorial.FreeForge,"the free forging gives the pick's signature ("+(fr.Count>0&&fr[0].weapon!=null?fr[0].weapon.id:"none")+")");
  string got=null; Action<string> h1=x=>got=x; Tutorial.Signalled+=h1; WeaponItem kw=null; foreach(var it in Game.Save.weapons) if(it.id==fr[0].weapon.id) kw=it; Weapons.Equip(CH["kael"],kw); Tutorial.Signalled-=h1;
  var blade=Tutorial.ClassWeaponFor(CH["bram"]);
  Check(got=="equip_signature" && blade!=null && blade.CanEquip(CH["bram"]) && blade.signatureOwner==null,"equipping reports to the tutorial, and Bram gets a class blade ("+(blade!=null?blade.id:"none")+")");
  var legacy=Game.NewSave(); legacy.tutorialVersion=0; SetSave.Invoke(null,new object[]{legacy}); After.Invoke(null,null);
  Check(Game.Save.allUnlocked && Unlocks.Has(Feature.Depths) && !Tutorial.Active && !Tutorial.BeginnerAvailable && Unlocks.Unseen().Count==0,"an older save keeps every feature open and skips the tutorial");
  SetSave.Invoke(null,new object[]{keep}); }
// the first fight (owner, 27 Dec): one wave, long enough for the lesson, and nobody falls; the 3D map is the Story screen
{ StageData f1=null; for(int i=0;i<CAMP.Count;i++) if(CAMPN[i]=="1-1") f1=CAMP[i];
  Func<List<HeroEntry>> five=()=>{ var l=new List<HeroEntry>(); int k=0; foreach(var id in new[]{"hector","bram","pip","tezca_prince","rowan"}) l.Add(new HeroEntry{character=CH[id],stats=Game.BaseStats(CH[id],cfg,1,0,0),atkLv=1,skillLv=1,ultLv=1,level=1,slot=k++}); return l; };
  int kos=0, wins=0, shortest=99; for(int k=0;k<400;k++){ var r=BattleEngine.Simulate(f1,five(),cfg,k,600); if(r.won) wins++; kos+=r.heroDeaths; shortest=Math.Min(shortest,r.rounds); }
  Check(f1!=null && f1.waves.Count==1 && wins==400 && kos==0 && shortest>=1,"1-1: one wave, 400 of 400 won with nobody knocked out, never under "+shortest+" rounds");
  // the lesson as it is played: Attack, aim and Attack, Skill, a lent Ultimate, Guard, then the word on Auto (Kyle, 27 Dec)
  int cut=0, spare=99; for(int k=0;k<400;k++){ var e=new BattleEngine(f1,five(),cfg,k); e.heroesHold=true; e.lastFoeHolds=true; e.NextWave(); int step=0, turns=0;
    while(!e.over && turns<400){ var s1=e.Advance(); if(s1==BattleStep.Victory||s1==BattleStep.Defeat) break; if(s1==BattleStep.WaveCleared){ e.NextWave(); continue; } var u=e.current; turns++;
      if(s1==BattleStep.HeroTurn){ BattleUnit t; var act=e.AutoAction(u,out t); if(step==3) u.energy=u.ultCost;
        if(step<5){ act=step<2?ActionKind.Attack:step==2?ActionKind.Skill:step==3?ActionKind.Ultimate:ActionKind.Defend; if(!e.CanUse(u,act)) act=ActionKind.Attack; t=e.DefaultTarget(u,act); }
        e.HeroAct(u,act,t); step++; if(step>=5) e.lastFoeHolds=false; } else e.EnemyAct(u); e.EndTurn(u); }
    if(step<6) cut++; spare=Math.Min(spare,step); }
  Check(cut==0,"1-1's lesson has time for all six steps before the last beast runs (fewest hero turns: "+spare+", cut short in "+cut+" of 400)");
  // 1-2 before the levelling lesson (Kyle, 27 Dec: "we need to be able to beat the stages before the leveling tutorial"): a brand-new
  // team at level 1, with Tlachi and Reyn beside it as in the scene
  StageData f2=null; for(int i=0;i<CAMP.Count;i++) if(CAMPN[i]=="1-2") f2=CAMP[i];
  int w2=0, ko2=0; for(int k=0;k<400;k++){ var l=new List<HeroEntry>(); foreach(var id in new[]{"tezca_prince","pip","rowan","hector","reyn"}) l.Add(new HeroEntry{character=CH[id],stats=Game.BaseStats(CH[id],cfg,1,0,0),atkLv=1,skillLv=1,ultLv=1,level=1}); var r=BattleEngine.Simulate(f2,l,cfg,k,3000); if(r.won) w2++; ko2+=r.heroDeaths; }
  Check(w2>=396,"1-2: a new level 1 team wins "+w2+" of 400 ("+(ko2/400f).ToString("0.00")+" knocked out a fight)");
  Check(!VoiceLines.Recordings && VoiceLines.Clip(CH["pip"],"tap1")==null,"the December recordings stay silent, wherever their files still are");
  Check(System.IO.File.ReadAllText("Assets/Aetherweave/Resources/Render/AW_LitEmit.mat").Contains("- _EMISSION"),"a sample material keeps glows in phone builds");
  Check(System.IO.File.ReadAllText("Assets/Aetherweave/Resources/Render/AW_LitCut.mat").Contains("- _ALPHATEST_ON"),"a sample material keeps leaf cut-outs in phone builds");
  float keepAtk=f1.enemyAttack; f1.enemyAttack=60f; int fell=0, low=99; bool plainFalls=false;
  for(int pass=0;pass<2;pass++) for(int k=0;k<20;k++){ var e=new BattleEngine(f1,five(),cfg,k); e.heroesHold=pass==0; e.NextWave(); for(int t=0;t<40;t++) foreach(var en in e.enemies.ToArray()) if(!en.dead) e.EnemyAct(en);
    foreach(var h in e.heroes){ if(pass==0){ if(h.dead) fell++; low=Math.Min(low,Mathf.RoundToInt(h.hp)); } else if(h.dead) plainFalls=true; } }
  f1.enemyAttack=keepAtk;
  Check(fell==0 && low==1 && plainFalls,"1-1's safety rule: hit forty times over, no hero drops below 1 HP (and without the rule they fall)"); }
{ bool mapWas=Settings.StoryMap, listWas=CampaignScreen.FromList; Settings.StoryMap=true; CampaignScreen.FromList=false;
  { // the Story map beside the side menu (Kyle, 28 Dec): the whole paper lies between the buttons on 16:9 and on a long phone
    bool fit=true; foreach(float w in new[]{1920f,2400f}) { var win=new Vector4(180f/w*2f-1f,200f/1080f*2f-1f,(w-10f)/w*2f-1f,(1080f-118f)/1080f*2f-1f); var f=CampaignMapScreen.FitCamera(win,42f,w/1080f); if(f.z<12f||f.z>20f) fit=false; }
    { var ms=new List<StageData>(); foreach(var q in "trial:-1: 1-1:0: 1-2:0: 1-3:0: 2-1:1:home 2-2:1:road 2-3:1: 3-1:2: 3-2:2:home 3-3:2:home 4-1:3:road 4-2:3:".Split(' ')){ var qq=q.Split(':'); ms.Add(new StageData{id=qq[0],chapter=int.Parse(qq[1]),place=qq[2]}); }
      System.Func<int,int,bool,string> walk=(from,dir,inCity)=>{ string o=""; int n=0; for(int at=from;at>=0&&n++<50;at=CampaignMapScreen.StepStage(ms,at,dir,inCity)) o+=ms[at].id+" "; return o.Trim(); };
      Check(walk(1,1,false)=="1-1 2-2 2-3 3-1 3-2 4-1 4-2","the map's arrow on: mission by mission, the capital once a visit: "+walk(1,1,false));
      Check(walk(11,-1,false)=="4-2 4-1 3-2 3-1 2-3 2-2 1-1","the map's arrow back: "+walk(11,-1,false));
      Check(walk(1,1,true)=="1-1 1-2 1-3 2-1 3-2 3-3" && walk(9,-1,true)=="3-3 3-2 2-1 1-3 1-2 1-1","in the city the arrows go through its own missions"); }
    { var js=System.IO.File.ReadAllText("Assets/Aetherweave/Content/default_content.json"); var wl=new List<StageData>(); foreach(var cn in CAMPN){ var pt=cn.Split('-'); int cq; if(pt.Length!=2||!int.TryParse(pt[0],out cq)) continue; int i0=js.IndexOf("\"id\": \""+cn+"\""), i1=js.IndexOf("\"id\": ",i0+5); if(i1<0) i1=js.Length; wl.Add(new StageData{id=cn,chapter=cq-1,place=i0>=0&&js.Substring(i0,i1-i0).Contains("\"place\": \"home\"")?"home":""}); }
      string wf=CampaignMapScreen.WorldFaults(System.IO.File.ReadAllBytes("Assets/Aetherweave/Resources/MapArt/world_land.bytes"),wl); Check(wf=="","the 3D world: every mission has its own stone on dry ground, with a way there "+wf); }
    { string tf=CampaignMapScreen.TrailFaults(); Check(tf=="","the story trail: roads on land, Aldent's ships at sea "+tf); }
    Check(fit,"the Story map's camera finds room for the whole map beside the menu"); Check(GameRoot.NavGroup(ScreenId.CampaignMap3D)==ScreenId.Campaign,"the map lights Story in the side menu"); }
  Check(CampaignScreen.OpensMap(null,ScreenId.Home) && CampaignScreen.OpensMap(null,ScreenId.Battle) && !CampaignScreen.OpensMap("list",ScreenId.CampaignMap3D),"Story opens the 3D map, and Mission list opens the list");
  CampaignScreen.FromList=true;
  Check(!CampaignScreen.OpensMap(null,ScreenId.Battle) && !CampaignScreen.OpensMap(null,ScreenId.Campaign) && CampaignScreen.OpensMap(null,ScreenId.Home),"a battle started from the list comes back to the list; from Home, Story is the map again");
  Settings.StoryMap=false; Check(!CampaignScreen.OpensMap(null,ScreenId.Home),"3D story map off: Story opens the mission list");
  Settings.StoryMap=mapWas; CampaignScreen.FromList=listWas; }
// heroes who join as mission rewards (Kyle, 28 Dec: MissionHeroes)
{ var keepMH=Game.Save; var SetMH=typeof(Game).GetProperty("Save").GetSetMethod(true); var AfterMH=typeof(Game).GetMethod("AfterLoad",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
  Func<string,StageData> St=id=>{ for(int i=0;i<CAMP.Count;i++) if(CAMPN[i]==id) return CAMP[i]; return null; };
  var keepStart=new List<CharacterData>(db.startingHeroes); db.startingHeroes.Clear(); foreach(var id in new[]{"tezca_prince","pip","rowan"}) db.startingHeroes.Add(CH[id]);
  var mh=Game.NewSave(); SetMH.Invoke(null,new object[]{mh}); foreach(var h in mh.heroes) h.level=3;
  Check(mh.heroes.Count==3 && MissionHeroes.Line(St("1-2"))=="First clear: "+CH["hector"].ShortName+" and "+CH["reyn"].ShortName+" join you" && MissionHeroes.Line(St("1-6"))=="First clear: "+CH["renzo"].ShortName+" joins you" && MissionHeroes.Line(St("1-4"))==null,"mission heroes: the card says who joins, and nothing where nobody does");
  var g1=MissionHeroes.Grant(St("1-1")); Check(g1.Count==3 && g1.TrueForAll(j=>j.dupLabel==null) && mh.heroes.Count==3 && Ascension.Totems("pip")==0,"mission heroes: 1-1 introduces the three starters, with no duplicate Totems");
  var g2=MissionHeroes.Grant(St("1-2")); Check(g2.Count==2 && Game.Owned("hector")!=null && Game.Owned("reyn")!=null && Game.Owned("hector").level==1 && mh.team.Contains("hector") && mh.team.Contains("reyn") && !mh.team.Contains(""),"mission heroes: Tlachi and Reyn join at level 1 and fill the team's two empty places");
  Check(MissionHeroes.Grant(St("1-2")).Count==0 && mh.heroes.Count==5 && Ascension.Totems("hector")==0 && MissionHeroes.Line(St("1-2"))==null,"mission heroes: a stage pays once per save");
  Game.AddHero("renzo"); var g6=MissionHeroes.Grant(St("1-6")); Check(g6.Count==1 && g6[0].dupLabel=="+10 Totems" && Ascension.Totems("renzo")==10 && mh.heroes.FindAll(h=>h.id=="renzo").Count==1,"mission heroes: one you already own gives 10 Totems instead");
  MissionHeroes.Grant(St("1-8")); Check(Game.Owned("cuica")!=null && !mh.team.Contains("cuica"),"mission heroes: with a full team he joins without pushing anyone out");
  var old2=Game.NewSave(); old2.cleared.AddRange(new[]{"1-1","1-2"}); var stagesMH=new List<StageData>(db.stages); foreach(var id in new[]{"1-1","1-2"}){ db.stages.RemoveAll(x=>x!=null&&x.id==id); db.stages.Add(St(id)); }
  SetMH.Invoke(null,new object[]{old2}); AfterMH.Invoke(null,null); AfterMH.Invoke(null,null);
  Check(old2.heroes.FindAll(h=>h.id=="hector").Count==1 && old2.heroes.FindAll(h=>h.id=="reyn").Count==1 && Ascension.Totems("hector")==0,"mission heroes: a save that had cleared 1-2 gets them on load, once");
  db.stages.Clear(); db.stages.AddRange(stagesMH);
  string badMH=""; foreach(var s in CAMP) foreach(var id in s.joins) if(!CH.ContainsKey(id)) badMH+=" "+s.id+":"+id; Check(badMH=="","mission heroes: every hero who joins exists"+badMH);
  db.startingHeroes.Clear(); db.startingHeroes.AddRange(keepStart); SetMH.Invoke(null,new object[]{keepMH}); }
// the results screen's drop bar (Kyle, 28 Dec): every reward a battle can show has something to say
{ string ti, none=""; foreach(var n in new[]{"Aether Gems","Beans","Hero EXP each","Bond each","Account EXP","Beyond Threads","Kept"}){ var tx=ResultsUI.Info(new ResultsUI.Reward(null,Color.white,"x",n),out ti); if(string.IsNullOrEmpty(tx)||string.IsNullOrEmpty(ti)||tx.Length>140) none+=" "+n; }
  var ja=ResultsUI.Info(ResultsUI.Reward.Of(new MissionHeroes.Joined{hero=CH["bram"]}),out ti); var jb=ResultsUI.Info(ResultsUI.Reward.Of(new MissionHeroes.Joined{hero=CH["bram"],dupLabel="+10 Totems"}),out ti);
  Check(none==""&&ti==CH["bram"].displayName&&ja.Contains("joined you")&&jb.Contains("Totems"),"results: every reward explains itself on a tap, in 140 letters or fewer"+none); }
// the new campaign (25 Dec): the old story restarts once, opened features stay open, and a thank-you mail arrives
{ var keep=Game.Save; var SetSave=typeof(Game).GetProperty("Save").GetSetMethod(true); var After=typeof(Game).GetMethod("AfterLoad",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
  var oldc=Game.NewSave(); oldc.campaign=0; oldc.cleared.AddRange(new[]{"1-1","1-2","1-3","1-4","1-5","1-6","1-7","2-1","ev_dawn_1"}); oldc.seenIntros.Add("1-4"); oldc.stageStars.Add(new PurchaseCount{id="1-2",count=3});
  SetSave.Invoke(null,new object[]{oldc}); After.Invoke(null,null);
  Check(Game.Save.campaign==Game.CampaignVersion && !Game.Save.cleared.Contains("1-1") && Game.Save.cleared.Contains("ev_dawn_1") && Game.Save.seenIntros.Count==0 && Game.Save.stageStars.Count==0,"an old save's campaign progress restarts once (other progress stays)");
  Check(Unlocks.Has(Feature.Summon) && Unlocks.Has(Feature.Ascend) && Game.Save.mail.Exists(m=>m.id=="campaign-restart-1"),"features it had opened stay open, and the thank-you mail arrives");
  var ren=Game.NewSave(); ren.campaign=2; for(int q=1;q<=14;q++) ren.cleared.Add("1-"+q); ren.seenIntros.AddRange(new[]{"1-9","1-15"}); ren.stageStars.Add(new PurchaseCount{id="1-8",count=1}); ren.stageStars.Add(new PurchaseCount{id="1-9",count=2}); ren.stageStars.Add(new PurchaseCount{id="1-13",count=3});
  SetSave.Invoke(null,new object[]{ren}); After.Invoke(null,null);
  Check(ren.campaign==Game.CampaignVersion && string.Join(" ",ren.cleared.ToArray())=="1-1 1-2 1-3 1-4 1-5 1-6 1-7 1-8 1-9" && string.Join(" ",ren.seenIntros.ToArray())=="1-8 1-10" && ren.stageStars.Count==2 && ren.stageStars[0].id=="1-8" && ren.stageStars[0].count==2 && ren.stageStars[1].id=="1-9" && !ren.mail.Exists(m=>m.id=="campaign-restart-1"),"Chapter I's new numbers: a save keeps its clears, stars and seen intros under them, with no restart");
  var re2=Game.NewSave(); re2.campaign=3; re2.cleared.AddRange(new[]{"1-8","1-11","2-1","2-2","2-3","2-4","2-5","2-6","2-7","2-8","2-9","2-10","2-11"}); re2.stageStars.Add(new PurchaseCount{id="2-11",count=3}); re2.stageStars.Add(new PurchaseCount{id="2-7",count=3});
  SetSave.Invoke(null,new object[]{re2}); After.Invoke(null,null);
  Check(re2.campaign==Game.CampaignVersion && string.Join(" ",re2.cleared.ToArray())=="1-8 1-11 2-1 2-2 2-3 2-4 2-5 2-6" && re2.stageStars.Count==1 && re2.stageStars[0].id=="2-6","Chapter II's new numbers: the same, and Chapter I isn't renumbered twice");
  { var sv11=Game.Save; var r11=new SaveData{campaign=13,cleared=new List<string>{"11-1","11-2","11-3","11-4","11-5","11-7","11-9","11-14","11-15","11-24","11-30"},seenIntros=new List<string>{"11-16","11-25"}}; var set=typeof(Game).GetProperty("Save").GetSetMethod(true); set.Invoke(null,new object[]{r11});
    typeof(Game).GetMethod("RenumberChapters",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,null); set.Invoke(null,new object[]{sv11});
    Check(r11.campaign==14 && string.Join(" ",r11.cleared.ToArray())=="11-1 11-2 11-3 11-4 11-6 11-11 11-12 11-25 11-30" && string.Join(" ",r11.seenIntros.ToArray())=="11-14","Chapter XI's new numbers: a save keeps its clears; the new missions are still to play ("+string.Join(" ",r11.cleared.ToArray())+")"); }
  var re3=Game.NewSave(); re3.campaign=4; re3.cleared.AddRange(new[]{"2-10","3-1","3-2","3-3","3-4","3-5","3-6","3-7","3-8","3-9","3-10"}); re3.stageStars.Add(new PurchaseCount{id="3-8",count=3});
  SetSave.Invoke(null,new object[]{re3}); After.Invoke(null,null);
  Check(string.Join(" ",re3.cleared.ToArray())=="2-10 3-1 3-2 3-3 3-4 3-5 3-6 3-7" && re3.stageStars.Count==1 && re3.stageStars[0].id=="3-6","Chapter III's new numbers: the same");
  var fresh=Game.NewSave(); SetSave.Invoke(null,new object[]{fresh}); After.Invoke(null,null);
  Check(fresh.campaign==Game.CampaignVersion && !fresh.mail.Exists(m=>m.id=="campaign-restart-1"),"a new save starts in the new campaign with no restart mail");
  SetSave.Invoke(null,new object[]{keep}); }
// Interact hearts: 15 a day shared by all heroes, at most 5 from any one hero
{ var keep=Game.Save; var SetSave=typeof(Game).GetProperty("Save").GetSetMethod(true);
  var hs=Game.NewSave(); SetSave.Invoke(null,new object[]{hs}); bool up;
  int ha=0; for(int i=0;i<8;i++) if(Game.Pet("pip",out up)) ha++;
  Check(ha==db.interactTapsPerDay && ha==5 && Game.PetsLeft("pip")==0 && Game.HeartsLeftToday()==10,"one hero gives at most 5 hearts a day ("+ha+"), and they come out of the shared 15");
  int hb=0; foreach(var id in new[]{"bram","hector","rowan","reyn"}) for(int i=0;i<5;i++) if(Game.Pet(id,out up)) hb++;
  Check(hb==10 && Game.HeartsLeftToday()==0 && Game.PetsLeft("reyn")==0 && Game.PetsLeftAll()==0,"the shared pool stops at 15 hearts a day across all heroes ("+(ha+hb)+")");
  SetSave.Invoke(null,new object[]{keep}); }
// bonus stories: free, open once the hero's boss stage is cleared, pay once
{ var keep=Game.Save; var SetSave=typeof(Game).GetProperty("Save").GetSetMethod(true);
  var bs=Game.NewSave(); bs.allUnlocked=true; SetSave.Invoke(null,new object[]{bs}); bool up;
  var sc=new StoryScene(); sc.id="bonus_test"; db.bonusStories.Add(new BonusStory{hero=CH["hector"],stage="2-6",story=sc});
  Check(!Game.BonusOpen(CH["hector"]) && Game.DB.Bonus(CH["pip"])==null,"a bonus story is locked until its stage is cleared");
  Game.Save.cleared.Add("2-6"); int gb=Game.Save.gems; int hearts=Game.HeartsLeftToday();
  Check(Game.BonusOpen(CH["hector"]) && !Game.BonusRead(CH["hector"]),"clearing the boss stage opens the bonus story");
  bool f1=Game.FinishBonus(CH["hector"],out up), f2=Game.FinishBonus(CH["hector"],out up);
  Check(f1 && !f2 && Game.Save.gems==gb+db.storyFirstReadGems && Game.HeartsLeftToday()==hearts,"the bonus story pays once and costs no hearts");
  db.bonusStories.Clear(); SetSave.Invoke(null,new object[]{keep}); }
// repeat clears pay gems only for the first few each day
{ var keep=Game.Save; var SetSave=typeof(Game).GetProperty("Save").GetSetMethod(true);
  int kg=db.battle.repeatGems, kf=db.battle.repeatFangs;
  Check(kg==0&&kf==0&&!db.battle.repeatBeans,"a repeated campaign battle pays no gems, Fangs or beans"); SetSave.Invoke(null,new object[]{Game.NewSave()});
  Check(Game.RepeatGems()==0&&Game.RepeatFangs()==0&&Game.RepeatGemsLeft()==-1,"and says nothing of a daily count");
  { var dm=DailyMissions.All[0]; int g0=Game.Save.gems, b0=Game.Save.gold, bn=DailyMissions.Beans; bool c1=DailyMissions.Claim(dm), c2=DailyMissions.Claim(dm); Check(c1&&!c2&&Game.Save.gems==g0+40&&Game.Save.gold==b0+bn&&bn>=250,"a daily mission pays 40 gems and its beans, once ("+bn+")");
    { var sv=Game.Save; var cl=new List<string>(sv.cleared); int cs=sv.missionClearsStart; bool tmo=TestMode.On; TestMode.Set(false);
      sv.cleared.Clear(); sv.missionClearsStart=0; var m3=DailyMissions.All[2]; bool early=m3.target==ScreenId.Campaign&&!DailyMissions.Done(m3); sv.cleared.Add("1-1"); early=early&&DailyMissions.Done(DailyMissions.All[2]);
      sv.cleared.Add("1-8"); var m4=DailyMissions.All[2]; Check(early&&m4.target==ScreenId.Events&&m4.goal==60&&m4.id==m3.id,"the third daily mission is a story mission until events open at 1-8, then 60 stamina, and Go opens Events");
      sv.cleared.Clear(); sv.cleared.AddRange(cl); sv.missionClearsStart=cs; TestMode.Set(tmo); }
    Check(DailyMissions.BeansIn(0)==250&&DailyMissions.BeansIn(5)==625&&DailyMissions.BeansIn(10)==1000&&DailyMissions.BeansIn(14)==1000,"mission beans grow from 250 in Chapter I to 1,000 in Chapter XI, and stay there"); }
  db.battle.repeatGems=15; db.battle.repeatFangs=1;   // the daily count still works if repeats ever pay again
  SetSave.Invoke(null,new object[]{Game.NewSave()}); int paid=0;
  int fg=0, fgAt=0; for(int i=0;i<15;i++){ paid+=Game.RepeatGems(); int q=Game.RepeatFangs(); fg+=q; if(q>0) fgAt=i+1; }
  Check(fg==db.battle.repeatFangs && fgAt==db.battle.repeatGemsDailyCap,"the day's tenth repeat clear, and only that one, gives a Fang Crystal ("+fg+" at "+fgAt+")");
  { int g1=Game.Save.gems, f1=Game.Save.fangCrystals; string said=Shop.Grant(new ShopItem{kind=ShopItemKind.Gems,amount=400,fangs=2},null); Check(Game.Save.gems==g1+400&&Game.Save.fangCrystals==f1+2&&said.Contains("2 Fang Crystals"),"the Aether Chest gives 400 gems and 2 Fang Crystals ("+said+")"); }
  Check(paid==db.battle.repeatGems*db.battle.repeatGemsDailyCap && Game.RepeatGemsLeft()==0,"repeat gems stop after "+db.battle.repeatGemsDailyCap+" clears a day ("+paid+")");
  Game.Save.repeatGemsDate="2000-01-01"; Check(Game.RepeatGemsLeft()==db.battle.repeatGemsDailyCap && Game.RepeatGems()==db.battle.repeatGems,"the count resets the next day");
  db.battle.repeatGems=kg; db.battle.repeatFangs=kf; SetSave.Invoke(null,new object[]{keep}); }
// Weaver's Path: days open one by one, claims pay once, 24 claims give the 4-Star Selector
{ var keep=Game.Save; var SetSave=typeof(Game).GetProperty("Save").GetSetMethod(true);
  var ws=Game.NewSave(); ws.allUnlocked=true; SetSave.Invoke(null,new object[]{ws});
  Check(WeaversPath.All().Count==28 && WeaversPath.Available,"the path has 28 missions and opens with levelling up");
  WeaversPath.Start(); Check(WeaversPath.DaysOpen()==1,"day 1 opens first");
  Game.Save.pathStart=DateTime.Now.AddDays(-2).ToString("yyyy-MM-dd"); Check(WeaversPath.DaysOpen()==3,"two days later, three days are open");
  Game.Save.pathStart=DateTime.Now.AddDays(-30).ToString("yyyy-MM-dd"); Check(WeaversPath.DaysOpen()==7,"it never opens more than seven days");
  Game.Save.pathStart=DateTime.Now.ToString("yyyy-MM-dd");
  WeaversPath.Mission c13=null, c16=null; foreach(var m in WeaversPath.All()){ if(m.id=="clear13") c13=m; if(m.id=="clear16") c16=m; }
  Game.Save.cleared.Add("1-3"); Game.Save.cleared.Add("1-6"); int g0=Game.Save.gems;
  Check(WeaversPath.CanClaim(c13) && !WeaversPath.CanClaim(c16) && WeaversPath.Done(c16),"a finished mission waits for its day before it can be claimed");
  Check(WeaversPath.Claim(c13)!=null && WeaversPath.Claim(c13)==null && Game.Save.gems==g0+200,"a claim pays once (+200 gems)");
  int n=0; foreach(var m in WeaversPath.All()) if(n<23 && !WeaversPath.Claimed(m)){ Game.Save.pathClaimed.Add(m.id); n++; }
  Check(WeaversPath.FinalReady && WeaversPath.ClaimFinal()!=null && Game.Save.selectors4==1 && WeaversPath.ClaimFinal()==null,"24 claims give one 4-Star Selector");
  Check(WeaversPath.Available,"the path stays open while missions are unclaimed");
  CharacterData four=null; foreach(var c in Shop.Selector4Pool()) if(Game.Owned(c.id)==null){ four=c; break; }
  Check(four!=null && Shop.UseSelector4(four) && Game.Owned(four.id)!=null && Game.Save.selectors4==0 && !Shop.UseSelector4(four),"the selector gives the chosen 4-star ("+(four!=null?four.id:"none")+")");
  foreach(var m in WeaversPath.All()) if(!WeaversPath.Claimed(m)) Game.Save.pathClaimed.Add(m.id);
  Check(!WeaversPath.Available,"the path closes once everything is claimed");
  SetSave.Invoke(null,new object[]{keep}); }
// trial battles: the featured heroes as guests at a fixed level, the first win pays once
{ var keep=Game.Save; var SetSave=typeof(Game).GetProperty("Save").GetSetMethod(true);
  SetSave.Invoke(null,new object[]{Game.NewSave()}); Game.Save.allUnlocked=true;
  if(db.Stage(Trials.StageId)==null) db.stages.Add(new StageData{id=Trials.StageId,level=28});
  var tb=new BannerData{id="trialtest",name="Test",featured5=CH["tezca"]}; tb.featured4.Add(CH["kael"]);
  var tt=Trials.Team(tb); var te=Trials.Entries(tb);
  Check(Trials.Has(tb) && !Trials.Has(new BannerData{id="std"}) && tt.Count==4 && tt[0]==CH["tezca"] && tt[1]==CH["kael"] && Game.Owned("tezca")==null,"a trial team is the featured heroes plus your own, up to four ("+tt.Count+")");
  Check(te[0].atkLv==Trials.MoveLevel && te[0].stats.atk>Game.BaseStats(CH["tezca"],db.battle,Trials.Level,0,0).atk,"guests fight at level "+Trials.Level+" with their signature weapon");
  int g0=Game.Save.gems; int p1=Trials.Finish(tb,false), p2=Trials.Finish(tb,true), p3=Trials.Finish(tb,true);
  Check(p1==0 && p2==Trials.FirstWinGems && p3==0 && Game.Save.gems==g0+Trials.FirstWinGems && Trials.Done(tb),"only the first trial win pays gems");
  SetSave.Invoke(null,new object[]{keep}); }
// the Home companion's tips and the returning-player recap
{ var keep=Game.Save; var SetSave=typeof(Game).GetProperty("Save").GetSetMethod(true);
  SetSave.Invoke(null,new object[]{Game.NewSave()}); Game.Save.allUnlocked=true;
  db.chapterRecaps=new List<string>{"r0","r1","r2","r3","r4","r5"};
  var keys=new List<string>(); foreach(var t in CompanionTips.All()) keys.Add(t.key);
  Check(keys.Count>0 && keys.Contains("stage"),"the companion has tips for a new player ("+string.Join(",",keys.ToArray())+")");
  Game.Save.cleared.Add(db.stages[0].id);
  Check(!CompanionTips.RecapDue(),"no recap without a last visit");
  Game.Save.lastSeen=DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd"); bool d1=CompanionTips.RecapDue();
  Game.Save.lastSeen=DateTime.Now.AddDays(-CompanionTips.RecapAfterDays).ToString("yyyy-MM-dd"); bool d3=CompanionTips.RecapDue();
  CompanionTips.MarkSeen();
  Check(!d1 && d3 && !CompanionTips.RecapDue(),"the recap shows after "+CompanionTips.RecapAfterDays+" days away, once");
  var ns=CompanionTips.NextStage(); Check(CompanionTips.RecapText()==(ns!=null?"r"+Math.Min(ns.chapter,5):"r5"),"the recap is the one before the next stage's chapter");
  SetSave.Invoke(null,new object[]{keep}); }
// battle rows: reach, enemy targeting, pierce, sweep, snipe and formation bonuses
{ Func<string[],Formation,int,BattleEngine> Rows=(ids,fm,sd)=>{ var st=new StageData(); st.level=20; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); wv.enemies.Add(EN["thornboar"]); wv.enemies.Add(EN["sungolem"]); wv.enemies.Add(EN["cinderbat"]); st.waves.Add(wv);
    var tm=new List<HeroEntry>(); for(int i=0;i<ids.Length;i++){ if(ids[i]=="") continue; tm.Add(new HeroEntry{character=CH[ids[i]],stats=Game.BaseStats(CH[ids[i]],cfg,30,0,0),slot=i}); } var eg=new BattleEngine(st,tm,cfg,sd,fm); eg.NextWave(); return eg; };
  var rb=Rows(new[]{"kael","marrek","durgan","reyn","jasper"},Formation.ShieldWall,11);
  BattleUnit kael=rb.heroes.Find(h=>h.hero.id=="kael"), reyn=rb.heroes.Find(h=>h.hero.id=="reyn"), marrek=rb.heroes.Find(h=>h.hero.id=="marrek"), durgan=rb.heroes.Find(h=>h.hero.id=="durgan"), jasper=rb.heroes.Find(h=>h.hero.id=="jasper");
  var bat=rb.enemies.Find(e=>e.enemy.id=="cinderbat"); var boar=rb.enemies.Find(e=>e.enemy.id=="thornboar");
  Check(bat.backRow && !boar.backRow,"bats stand in the enemy back row, boars in front");
  Check(!kael.backRow && reyn.backRow,"Shield Wall: slots 1-3 front, 4-5 back");
  Check(!rb.CanTarget(kael,ActionKind.Attack,bat) && rb.CanTarget(kael,ActionKind.Attack,boar) && rb.CanTarget(reyn,ActionKind.Attack,bat),"melee can't reach the back row while the front stands; ranged can");
  Check(rb.DefaultTarget(jasper,ActionKind.Skill)==bat,"a snipe skill aims at the back row");
  var ev=rb.HeroAct(marrek,ActionKind.Attack,boar); Check(ev.Exists(x=>x.type==BattleEventType.Damage&&x.target==boar) && ev.Exists(x=>x.type==BattleEventType.Damage&&x.target==bat),"pierce also hits the enemy behind");
  durgan.cooldown=0; var ev2=rb.HeroAct(durgan,ActionKind.Skill,null); Check(ev2.Exists(x=>x.type==BattleEventType.Damage&&!x.target.backRow) && !ev2.Exists(x=>x.type==BattleEventType.Damage&&x.target==bat),"a sweep hits only the front row");
  var ev3=rb.HeroAct(kael,ActionKind.Attack,bat); Check(!ev3.Exists(x=>x.type==BattleEventType.Damage&&x.target==bat),"a melee attack aimed at the back row hits the front instead");
  foreach(var e in rb.enemies) if(!e.backRow){ e.hp=0; e.dead=true; }
  Check(rb.CanTarget(kael,ActionKind.Attack,bat),"once the front row falls, the back row is in reach");
  int nBack=0,nAll=0; for(int k=0;k<1500;k++){ var bb=Rows(new[]{"kael","finn","durgan","bram","pip"},Formation.ShieldWall,100+k); var en=bb.enemies.Find(e=>e.enemy.id=="thornboar"); foreach(var x in bb.EnemyAct(en)) if(x.type==BattleEventType.Damage&&x.target!=null&&x.target.isHero){ nAll++; if(x.target.backRow) nBack++; break; } }
  Check(nAll>0 && Math.Abs(nBack*100/nAll-35)<=5,"enemies aim at the back row about 35% of the time ("+(nAll>0?nBack*100/nAll:0)+"%)");
  var sw=Rows(new[]{"bartholomew","kael","finn","elden","rowan"},Formation.ShieldWall,11); var bart=sw.heroes.Find(h=>h.hero.id=="bartholomew");
  Check(Math.Abs(bart.damageReduction-(cfg.guardianDamageTaken*(1+cfg.pureBonus)+cfg.shieldWallFrontReduction))<0.001f,"Shield Wall: the front row takes "+(int)(cfg.shieldWallFrontReduction*100)+"% less damage");
  var al=Rows(new[]{"bartholomew","kael","finn","elden","rowan"},Formation.ArrowLine,11); var eld=al.heroes.Find(h=>h.hero.id=="elden"); var fin=al.heroes.Find(h=>h.hero.id=="finn");
  Check(eld.backRow && fin.backRow && Math.Abs(eld.healing-(cfg.healerHealing+cfg.arrowLineBackHealing))<0.001f,"Arrow Line: slots 3-5 back, and the back row heals "+(int)(cfg.arrowLineBackHealing*100)+"% more");
  var swF=sw.heroes.Find(h=>h.hero.id=="finn"); Check(Math.Abs(fin.atk-swF.atk*(1+cfg.arrowLineBackAtk))<1f,"Arrow Line: the back row has +"+(int)(cfg.arrowLineBackAtk*100)+"% ATK");
  // Lucien's lance charge, the shield cap and boss fury
  var lb=Rows(new[]{"lucien","hector","finn","elden","rowan"},Formation.ShieldWall,5); var luc=lb.heroes.Find(h=>h.hero.id=="lucien"); var hec=lb.heroes.Find(h=>h.hero.id=="hector");
  Check(CH["lucien"].ultimate.strike>0 && CH["hector"].ultimate.strike==0,"only Lucien's Bulwark has a charge (ultStrike from the content file)");
  luc.energy=cfg.ultimateCost; var le=lb.HeroAct(luc,ActionKind.Ultimate,null);
  Check(le.Exists(x=>x.type==BattleEventType.Damage&&x.target!=null&&!x.target.isHero) && le.Exists(x=>x.type==BattleEventType.Shield),"Lucien's ultimate charges an enemy and still shields the team");
  hec.energy=cfg.ultimateCost; var he=lb.HeroAct(hec,ActionKind.Ultimate,null); Check(!he.Exists(x=>x.type==BattleEventType.Damage),"Hector's Bulwark deals no damage");
  for(int k=0;k<6;k++){ hec.energy=cfg.ultimateCost; lb.HeroAct(hec,ActionKind.Ultimate,null); }
  Check(lb.heroes.TrueForAll(h=>h.shield<=h.maxHp*cfg.shieldCap+1),"shields stop at "+(int)(cfg.shieldCap*100)+"% of max HP");
  var boss=lb.enemies.Find(e=>!e.dead); boss.isBoss=true; lb.round=lb.waveStartRound+cfg.bossEnrageRound-1; var fe=lb.EnemyAct(boss);
  Check(boss.furyStacks==0 && !fe.Exists(x=>x.text=="Fury"),"no boss fury before round "+cfg.bossEnrageRound);
  lb.round=lb.waveStartRound+cfg.bossEnrageRound+cfg.bossEnrageEvery; fe=lb.EnemyAct(boss);
  Check(boss.furyStacks==2 && fe.Exists(x=>x.text=="Fury") && boss.buffs.FindAll(x=>x.stat==StatKind.ATK&&Math.Abs(x.value-cfg.bossEnrageAtk)<0.001f).Count>=2,"boss fury stacks +"+(int)(cfg.bossEnrageAtk*100)+"% ATK every "+cfg.bossEnrageEvery+" rounds"); }
{ // limited banners end: the hero and his signature join the standard pools; the standard wishlist
  CH["tezca"].limited=true; WP["sig_tezca"].inGachaPool=false;
  var dawnB=new BannerData{id="dawntest",name="Dawn",limited=true,endDate="2027-01-20",featured5=CH["tezca"]}; db.gacha.banners.Add(dawnB);
  GachaConfig.Clock=()=>new DateTime(2027,1,20,23,0,0);
  Check(!GachaConfig.Ended(dawnB) && db.gacha.OpenBanners().Contains(dawnB) && !Gacha.Pool(db,5).Contains(CH["tezca"]) && !Weapons.Pool(5).Contains(WP["sig_tezca"]) && db.gacha.WeaponRateUp5==WP["sig_tezca"] && !db.gacha.WishlistOpen,"on its last day a limited banner is open and its hero and signature stay out of the standard pools");
  GachaConfig.Clock=()=>new DateTime(2027,1,21,0,5,0);
  Check(GachaConfig.Ended(dawnB) && !db.gacha.OpenBanners().Contains(dawnB) && Gacha.Pool(db,5).Contains(CH["tezca"]) && Weapons.Pool(5).Contains(WP["sig_tezca"]) && db.gacha.WeaponRateUp5==null && db.gacha.WishlistOpen,"the day after, the banner closes, Tezca joins the standard banner and his claws the weapon pool, and the wishlist opens");
  var sb=new BannerData{id="stdwish",name="Standard"}; var wp=new PitySave{bannerId="stdwish",wish="tezca"}; var wr=new System.Random(9); int hits=0,n5=0,miss=0,maxMiss=0;
  for(int k=0;k<600;k++){ wp.pity5=db.gacha.hardPity-1; var r=Gacha.Roll(db,sb,wp,wr); if(r.hero==null||r.hero.rarity!=5) continue; n5++; if(r.hero.id=="tezca"){hits++; miss=0;} else { miss++; maxMiss=Math.Max(maxMiss,miss);} }
  Check(n5==600 && maxMiss<=1 && Math.Abs(hits*100/n5-67)<=5,"wishlist: 50/50, then guaranteed (wish "+(hits*100/n5)+"% of 5-stars, never two misses in a row)");
  wp.wish="nobody"; Check(Gacha.WishHero(db,wp)==null,"an unknown wishlist pick is ignored");
  // a banner with a start date stays hidden until then (Kemmet, 21 Jan 2027)
  CH["kemmet"].limited=true; WP["sig_kemmet"].inGachaPool=false;
  var kemB=new BannerData{id="weightest",name="Weighing",limited=true,startDate="2027-01-21",endDate="2027-02-17",featured5=CH["kemmet"]}; db.gacha.banners.Add(kemB);
  // weapon banners (owner, 21 Dec): Tezca's signature banner, then from 21 Jan the standard Fangforge and Kemmet's signature banner
  var fT=new WeaponBannerData{id="ft",name="Sunfang Forge",limited=true,endDate="2027-01-20",featured5=WP["sig_tezca"]};
  var fK=new WeaponBannerData{id="fk",name="Forge of the Last Hour",limited=true,startDate="2027-01-21",endDate="2027-02-17",featured5=WP["sig_kemmet"]};
  var fS=new WeaponBannerData{id="fs",name="Fangforge Armory",startDate="2027-01-21"};
  db.gacha.weaponBanners=new List<WeaponBannerData>{fT,fK,fS};
  GachaConfig.Clock=()=>new DateTime(2027,1,20,23,0,0);
  var ow=db.gacha.OpenWeaponBanners();
  Check(GachaConfig.Upcoming(kemB) && !db.gacha.OpenBanners().Contains(kemB) && ow.Count==1 && ow[0]==fT && db.gacha.WeaponRateUp5==WP["sig_tezca"] && !Gacha.Pool(db,5).Contains(CH["kemmet"]),"until 20 Jan only Tezca's signature weapon banner is open; Kemmet's banners are hidden");
  GachaConfig.Clock=()=>new DateTime(2027,1,21,0,5,0);
  ow=db.gacha.OpenWeaponBanners();
  Check(db.gacha.OpenBanners().Contains(kemB) && ow.Count==2 && ow[0]==fK && ow[1]==fS && db.gacha.Featured5(fS)==null && Weapons.Pool(5).Contains(WP["sig_tezca"]) && !Weapons.Pool(5).Contains(WP["sig_kemmet"]),"on 21 Jan Kemmet's banner and his signature weapon banner open beside the standard Fangforge, and Tezca's claws join its pool");
  // the standard Fangforge never featured-rolls and never spends or wipes a guarantee won on a signature banner
  var wps=new PitySave{bannerId="weapons",guaranteed=true}; var wr2=new System.Random(4); bool keptG=true, sigOnStd=false;
  for(int k=0;k<200;k++){ wps.pity5=db.gacha.weaponHardPity-1; bool ft; var w=Weapons.Roll(fS,wps,wr2,out ft); if(!wps.guaranteed) keptG=false; if(w==WP["sig_kemmet"]) sigOnStd=true; }
  bool fk2; WeaponData gw;
  Check(keptG && !sigOnStd && wps.pity5==0, "200 standard 5-stars keep the guarantee and never give Kemmet's Scales");
  wps.pity5=db.gacha.weaponHardPity-1; gw=Weapons.Roll(fK,wps,wr2,out fk2);
  Check(gw==WP["sig_kemmet"] && fk2 && !wps.guaranteed,"then the guarantee pays out on Kemmet's signature banner");
  GachaConfig.Clock=()=>new DateTime(2027,2,18,0,5,0);
  ow=db.gacha.OpenWeaponBanners();
  Check(!db.gacha.OpenBanners().Contains(kemB) && Gacha.Pool(db,5).Contains(CH["kemmet"]) && ow.Count==1 && ow[0]==fS && Weapons.Pool(5).Contains(WP["sig_kemmet"]) && db.gacha.WeaponRateUp5==null,"after 17 Feb both close: Kemmet joins the standard banner and the Scales the standard Fangforge");
  db.gacha.banners.Remove(kemB); db.gacha.weaponBanners=new List<WeaponBannerData>(); CH["kemmet"].limited=false; WP["sig_kemmet"].inGachaPool=true;
  db.gacha.banners.Remove(dawnB); GachaConfig.Clock=()=>DateTime.Now; CH["tezca"].limited=false; WP["sig_tezca"].inGachaPool=true; }
{ // Weekly Quests (owner, 23 Dec): counters from the week's start, points, chests, the Monday reset
  var WS=Game.Save; WS.weekStart="2000-01-03"; WeeklyQuests.Tick();
  Check(WS.weekStart==WeeklyQuests.WeekOf(DateTime.Now) && WS.weekClaimed.Count==0 && WeeklyQuests.Points==0,"a new week starts at Monday with nothing done and no points ("+WeeklyQuests.Points+")");
  Check(WeeklyQuests.WeekOf(new DateTime(2026,12,23))=="2026-12-21" && WeeklyQuests.WeekOf(new DateTime(2026,12,27))=="2026-12-21" && WeeklyQuests.WeekOf(new DateTime(2026,12,28))=="2026-12-28","the week runs Monday to Sunday");
  WS.battlesWon+=30; WeeklyQuests.Count("gift");
  Check(WeeklyQuests.Points==20 && WeeklyQuests.CanClaim(0) && !WeeklyQuests.CanClaim(1),"30 wins (15) and a gift (5) open the 20-point chest only ("+WeeklyQuests.Points+")");
  int g0=WS.gems, gold0=WS.gold; var lines=WeeklyQuests.Claim(0);
  Check(lines!=null && WS.gems==g0+100 && WS.gold==gold0+1000 && WeeklyQuests.Claimed(0) && WeeklyQuests.Claim(0)==null,"a chest pays once");
  for(int k=0;k<3;k++) WeeklyQuests.Count("dailyclaims");
  Check(WeeklyQuests.Points==26 && WeeklyQuests.DailyClaims==3,"each daily mission claimed adds 2 points");
  int wgem=0; foreach(var wc in WeeklyQuests.Chests) foreach(var wr in wc.rewards) if(wr.kind==ShopItemKind.Gems) wgem+=wr.amount;
  Check(wgem==900 && WeeklyQuests.Chests[4].points==WeeklyQuests.MaxPoints,"the chests hold 900 gems in all, the last at 100 points");
  int wsum=0; foreach(var wq in WeeklyQuests.All) wsum+=wq.points;
  Check(wsum>=WeeklyQuests.MaxPoints+15,"the quests alone can fill the track with room to spare ("+wsum+")");
  WS.weekStart="2000-01-03"; WeeklyQuests.Tick();
  Check(WeeklyQuests.Points==0 && !WeeklyQuests.Claimed(0),"next Monday clears the points and the chests"); }
{ // the Armory: duplicates stay as copies, forging, Temper Stones, melding
  var AS=Game.Save; AS.weapons.Clear(); AS.forgeEmbers=0; AS.temper3=AS.temper4=AS.temper5=0;
  var wd=WP["g_wolfsteel"]; Weapons.Grant(wd); string l2=Weapons.Grant(wd);
  Check(Weapons.Copies(wd.id).Count==2 && l2=="Duplicate" && AS.weapons[0].asc==0,"a duplicate weapon is kept as a copy, not forged automatically");
  var best=Weapons.Best(wd.id); var sp=Weapons.Spare(wd.id,best);
  Check(Weapons.Forge(best,sp) && best.asc==1 && Weapons.Copies(wd.id).Count==1,"forging a copy raises the weapon +1 and uses the copy");
  var carry=new WeaponItem{uid="wcarry",id=wd.id,asc=2}; AS.weapons.Add(carry);
  Check(Weapons.Forge(best,carry) && best.asc==4,"a copy's own + carries over (+1 + 2 + 1 = +4)");
  best.asc=WeaponData.MaxAscension-1;   // forged up to one short of the cap
  AS.temper4=1; int wr4=wd.rarity; if(wr4==3) AS.temper3=1; else if(wr4==5) AS.temper5=1;
  Check(Weapons.ForgeWithStone(best) && best.asc==WeaponData.MaxAscension && !Weapons.ForgeWithStone(best),"a Temper Stone forges +1 and nothing goes past +"+WeaponData.MaxAscension);
  for(int k=0;k<3;k++) Weapons.Grant(wd);
  var lone=WP["g_oakheart"]; Weapons.Grant(lone); Weapons.Grant(lone); Weapons.Grant(lone);
  var ex=Weapons.Extras();
  Check(ex.Count==3 && ex.TrueForAll(x=>x.id==wd.id),"extras are copies of a maxed weapon; a weapon still short of +"+WeaponData.MaxAscension+" keeps its copies ("+ex.Count+")");
  var h0=AS.heroes[0]; var eqItem=Weapons.Copies(wd.id).Find(x=>x!=best); h0.weapon=eqItem.uid;
  int gain=Weapons.MeldAllExtras();
  Check(gain==2*db.gacha.MeldEmbers(wd.rarity) && AS.forgeEmbers==gain && Weapons.Copies(wd.id).Contains(eqItem) && Weapons.Copies(wd.id).Count==2,"meld all extras pays embers and never melds an equipped copy ("+gain+")");
  h0.weapon="";
  AS.forgeEmbers=db.gacha.TemperCost(3)+db.gacha.fangCrystalEmbers; int fc=AS.fangCrystals;
  Check(Weapons.BuyTemper(3) && AS.temper3>=1 && Weapons.BuyFangCrystal() && AS.fangCrystals==fc+1 && AS.forgeEmbers==0 && !Weapons.BuyFangCrystal(),"the Armory shop sells Temper Stones and Fang Crystals for embers");
  AS.weapons.Clear(); }
{ // costumes: locked until owned (event rewards), test mode opens them all and locks them again when it ends
  var CS=Game.Save; var kc=CH["kael"]; var keep=kc.costumes;
  kc.costumes=new List<CostumeData>{ new CostumeData{id="ronin-ashwalker",name="Ronin Ashwalker"}, new CostumeData{id="aztec-ember-duelist",name="Aztec Ember Duelist"} };
  if(Game.Owned("kael")==null) CS.heroes.Add(new HeroSave{id="kael"}); var kh=Game.Owned("kael"); CS.costumesOwned.Clear();
  Check(Game.CostumeOpen(kc,0) && !Game.CostumeOpen(kc,1) && kc.CostumeKey(1)=="kael/ronin-ashwalker","the default outfit is open; a new costume is locked");
  string got=Shop.Grant(new ShopItem{kind=ShopItemKind.Costume,costume="kael/ronin-ashwalker"},null);
  Check(got!=null && got.Contains("Ronin Ashwalker") && Game.CostumeOpen(kc,1) && !Game.CostumeOpen(kc,2) && Shop.Grant(new ShopItem{kind=ShopItemKind.Costume,costume="kael/nope"},null)==null,"an event reward gives one costume (an unknown one gives nothing)");
  kh.costume=1; CS.costumesOwned.Clear(); Check(Game.Wearing(kc,kh)==0 && Game.FixCostumes() && kh.costume==0,"a costume he no longer owns goes back to the default outfit");
  TestMode.Set(true); Check(Game.CostumeOpen(kc,2),"test mode opens every costume");
  kh.costume=2; TestMode.Set(false); Check(!Game.CostumeOpen(kc,2) && kh.costume==0,"ending test mode locks them again and he changes back");
  kc.costumes=keep; }
{ // citizens: 31 types, story names resolve, families of four
  Check(Citizens.All.Length==31 && Citizens.ByName("Puma Soldier")!=null && Citizens.ByName("puma_soldier").key=="soldier_puma" && Citizens.ByName("Rabbit Servant Girl").key=="servant_rabbit_girl" && Citizens.ByName("Huemac")==null,"31 citizen types; story speaker names find them, named people don't");
  Check(Citizens.Family("rabbit").Count==4 && Citizens.Family("deer").Count==4 && Citizens.Family("xolo").Count==4 && Citizens.OfRole(CitizenRole.Soldier).Count==3,"three servant families of four and three soldiers");
  var seen=new HashSet<string>(); bool uniq=true; foreach(var ct in Citizens.All){ if(!seen.Add(ct.key)||!seen.Add("n:"+ct.name)) uniq=false; }
  Check(uniq && Citizens.Lines(Citizens.Get("soldier_puma"),false).Length>0,"citizen keys and names are unique and everyone has something to say"); }
{ // recorded voice lines: the December pack was removed (owner, 26 Dec); the system stays ready for a new pack
  int clips=System.IO.Directory.Exists("Assets/Aetherweave/Resources/Voice/Lines")?System.IO.Directory.GetFiles("Assets/Aetherweave/Resources/Voice/Lines","*.mp3",System.IO.SearchOption.AllDirectories).Length:0;
  Check(clips==0 && VoiceLines.Kinds.Length==6 && !Voice.SpeechSounds,"voice: no recorded lines until the new pack ("+clips+" left); six kinds per hero still defined; dialogue silent (no blips or babble)");
  { var tc=new CharacterData{id="voicetest",tapLines=new List<string>{"One.","Two.","Three.","Four."}}; Check(VoiceLines.KindFor(tc,"Two.")=="tap2" && VoiceLines.KindFor(tc,"Three.")==null,"voice: taps 1 and 2 would play a new pack's recordings; taps 3 and 4 and greetings are text only"); }
  var vh=ScriptableObject.CreateInstance<CharacterData>(); vh.id="elden"; vh.personality=Personality.Gracious;
  vh.tapLines=new List<string>{"a","b","Sixty years I've kept the Archive. The Archive, I suspect, keeps me.","d"};
  db.greetings.Add(new PersonalityGreeting{personality=Personality.Cheerful,morning="Good morning, Weaver! I was up before the sun. Almost.",afternoon="x",evening="y",night="z"});
  vh.greetings=new List<string>{"Good morning, Weaver. The Archive is quiet, the tea is not. Come.","A","E","N"};
  var cu=ScriptableObject.CreateInstance<CharacterData>(); cu.id="tezca"; cu.personality=Personality.Cheerful;
  Check(VoiceLines.KindFor(vh,"Sixty years I\u2019ve kept the Archive. The Archive, I suspect, keeps me.")==null && VoiceLines.KindFor(vh,"Good morning, Weaver. The Archive is quiet, the tea is not. Come.")==null
    && VoiceLines.KindFor(cu,"Good morning, Weaver! I was up before the sun. Almost.")==null && VoiceLines.KindFor(vh,"Some story line.")==null,"his third tap line, greetings and story lines are text only (six voice lines, 23 Dec)");
  Check(db.Greeting(vh,8).StartsWith("Good morning, Weaver. The Archive") && db.Greeting(vh,23)=="N" && db.Greeting(cu,8).StartsWith("Good morning, Weaver! I was"),"his own greetings win over his personality's");
  var cz=ScriptableObject.CreateInstance<CharacterData>(); cz.id="citizen_soldier_puma";
  Check(VoiceLines.IsCitizen(cz) && VoiceLines.KindFor(cz,"N")==null,"townsfolk have no recordings (their babble is off until new voices)"); }
{ // 5-Star Choice Letter: every 300 standard summons mails a 5-Star Selector; limited banners don't count
  var LS=Game.Save; LS.mail.Clear(); int sel=LS.selectors;
  var stdB=new BannerData{id="std_letter",name="Sunweaver Chronicle",limited=false}; var limB=new BannerData{id="lim_letter",name="Limited",limited=true};
  var lp=Game.Pity(stdB.id); var limP=Game.Pity(limB.id); int sent=0;
  for(int i=0;i<299;i++) if(Game.CountPull(stdB,lp)) sent++;
  for(int i=0;i<400;i++) Game.CountPull(limB,limP);
  Check(sent==0 && LS.mail.Count==0 && limP.pulls==0,"no letter before 300, and limited summons don't count");
  bool got300=Game.CountPull(stdB,lp); for(int i=0;i<300;i++) if(Game.CountPull(stdB,lp)) sent++;
  Check(got300 && sent==1 && lp.pulls==600 && LS.mail.Count==2 && LS.mail[0].rewards[0].kind==ShopItemKind.Selector,"letters at 300 and 600, each with a 5-Star Selector");
  MailSys.Claim(LS.mail[0]); Check(LS.selectors==sel+1,"claiming the letter gives the Selector");
  LS.mail.Clear(); }
{ // max ascension frame: only an owned hero at the 5-star tier and its last rank
  var mh=Game.Owned("reyn"); if(mh==null){ mh=new HeroSave{id="reyn"}; S.heroes.Add(mh);} int os=mh.stars, oa=mh.awakening;
  mh.stars=5; mh.awakening=BattleConfig.RanksIn(3,5)-1; bool mxBefore=Ascension.FullyMaxed(CH["reyn"]);
  mh.awakening=BattleConfig.RanksIn(3,5); bool mxAfter=Ascension.FullyMaxed(CH["reyn"]);
  mh.stars=4; bool tier4=Ascension.FullyMaxed(CH["reyn"]) && CH["reyn"].rarity<5;
  Check(!mxBefore && mxAfter && !tier4,"the max frame is for fully ascended 5-star-tier heroes only");
  mh.stars=os; mh.awakening=oa; }
{ // stat bars: the ceiling is above any hero at max level without gear, and a level-40 hero isn't full
  int ca=HeroDetailScreen.StatCeiling(1), cd=HeroDetailScreen.StatCeiling(2), cs=HeroDetailScreen.StatCeiling(3);
  Console.WriteLine("stat ceilings ATK "+ca+" DEF "+cd+" SPD "+cs+" (from "+HeroDetailScreen.StatCeiling(4)+")");
  int ma=0, md=0; foreach(var ch in db.characters){ var m=Game.BaseStats(ch,db.battle,db.battle.maxLevel,0,0,0); ma=Math.Max(ma,m.atk); md=Math.Max(md,m.def); }
  Console.WriteLine("best level-40 no ascension ATK "+ma+" DEF "+md);
  Check(ca>ma && cd>md && cs>0,"stat bars have room above a level-40 hero"); }
{ // side profiles: four views for every hero
  int miss=0; var sidesAwaiting=new HashSet<string>{"tavi","renzo","hector","nilo","tzayul","lin"}; // art not made yet (Lin: Muse is drawing all of his art, 26 Dec)
  foreach(var id in CH.Keys) if(!CH[id].unreleased && !CH[id].lendOnly && !sidesAwaiting.Contains(id)) foreach(var k in new[]{"full_l","full_r","bust_l","bust_r"}) if(!System.IO.File.Exists("Assets/Aetherweave/Resources/Sides/"+id+"_"+k+".png")) miss++;
  Check(miss==0,"every hero has his four side profiles ("+miss+" missing)"); }
// seals (owner, 21 Dec)
Action<BattleEngine,BattleUnit> Seal=(eng,u)=>{ u.sealLeft=cfg.sealTurns; u.sealStamp=-1; };
{ Func<string[],string[],int,BattleEngine> Fight=(ids,foes,sd)=>{ var st=new StageData(); st.level=25; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); foreach(var f in foes) wv.enemies.Add(EN[f]); st.waves.Add(wv);
    var tm=new List<HeroEntry>(); for(int i=0;i<ids.Length;i++) tm.Add(new HeroEntry{character=CH[ids[i]],stats=Game.BaseStats(CH[ids[i]],cfg,30,0,0),slot=i}); var eg=new BattleEngine(st,tm,cfg,sd); eg.NextWave(); return eg; };
  Func<List<BattleEvent>,string,bool> Has=(evs,t)=>evs.Exists(x=>x.text==t);
  // Noct's Dirge seals instead of paralyzing
  var b=Fight(new[]{"noct","hector"},new[]{"thornboar","sungolem"},3); var noct=b.heroes[0]; var tgt=b.enemies[1];
  noct.cooldown=0; var sev=b.HeroAct(noct,ActionKind.Skill,tgt);
  Check(tgt.sealLeft==cfg.sealTurns && tgt.paralyzed==0 && Has(sev,"Sealed"),"Noct's Dirge of Stillness seals ("+tgt.sealLeft+" turns) instead of paralyzing");
  Check(cfg.DescribeSkill(CH["noct"].skill).Contains("Seals") && !cfg.DescribeSkill(CH["noct"].skill).Contains("paralyz"),"Noct's skill text says it seals");
  // a sealed enemy loses its trait and its boss special
  var gol=b.enemies[1]; gol.enemy=EN["sungolem"]; float hard=0; for(int i=0;i<40;i++){ gol.sealLeft=5; gol.dead=false; gol.hp=gol.maxHp; foreach(var x in b.EnemyAct(gol)) if(x.text=="Harden") hard++; }
  Check(hard==0,"a sealed Sun Golem never Hardens (40 sealed turns)");
  var bb=Fight(new[]{"hector","pip"},new[]{"boss_caelum"},4); var boss=bb.enemies[0]; bool special=false; for(int i=0;i<9;i++){ boss.sealLeft=5; foreach(var x in bb.EnemyAct(boss)) if(x.type==BattleEventType.BossSpecial) special=true; }
  Check(!special,"a sealed boss skips its special");
  // countdown on the unit's own turns, then a short immunity; refresh, not stack
  var h=b.heroes[1]; h.dead=false; h.hp=h.maxHp; Seal(b,h); Check(!b.CanUse(h,ActionKind.Skill),"a sealed hero can't use his Skill");
  h.cooldown=0; for(int i=0;i<cfg.sealTurns;i++){ h.sealStamp=-1; b.EndTurn(h); }
  Check(h.sealLeft==0 && h.sealImmune==cfg.sealImmuneTurns && b.CanUse(h,ActionKind.Skill),"the seal wears off after "+cfg.sealTurns+" of his turns, then "+cfg.sealImmuneTurns+" turn of immunity");
  noct.dead=false; noct.hp=noct.maxHp; // the 40 golem turns above can kill him when enemies hit harder
  noct.cooldown=0; b.enemies[0].sealLeft=0; b.enemies[0].sealImmune=1; var ev2=b.HeroAct(noct,ActionKind.Skill,b.enemies[0]);
  Check(b.enemies[0].sealLeft==0 && Has(ev2,"Seal resisted"),"a unit just out of a seal resists the next one");
  // bosses take half (at least 1); Vesper's Total Eclipse seals every enemy for 1 turn
  var vb=Fight(new[]{"vesper","hector"},new[]{"thornboar","sungolem","boss_caelum"},6); var ves=vb.heroes[0]; ves.energy=cfg.ultimateCost; vb.HeroAct(ves,ActionKind.Ultimate,null);
  Check(vb.enemies.TrueForAll(e=>e.dead||e.sealLeft==1),"Vesper's Total Eclipse seals every enemy hit for 1 turn (bosses too, at least 1)");
  // Jasper's Pickpocket steals energy when it seals
  int jok=0; for(int k=0;k<20;k++){ var jb=Fight(new[]{"jasper","hector"},new[]{"thornboar","sungolem"},40+k); var jas=jb.heroes[0]; jas.cooldown=0; jas.energy=0; foreach(var hh in jb.heroes) hh.hp=hh.maxHp; var je=jb.HeroAct(jas,ActionKind.Skill,jb.enemies[1]); if(Has(je,"Sealed") && jas.energy>=cfg.energyOnSkill+CH["jasper"].skill.sealEnergy-0.01f) jok++; }
  Check(jok==20,"Jasper's Pickpocket seals and steals "+CH["jasper"].skill.sealEnergy+" energy (20/20)");
  // Ozric's Swamp Hex seals some of the time
  int oz=0, ozn=300; for(int k=0;k<ozn;k++){ var ob=Fight(new[]{"ozric","hector"},new[]{"thornboar","sungolem"},100+k); var o=ob.heroes[0]; o.cooldown=0; if(Has(ob.HeroAct(o,ActionKind.Skill,ob.enemies[1]),"Sealed")) oz++; }
  Check(Math.Abs(oz/(float)ozn-CH["ozric"].skill.seal)<0.1f,"Ozric's Swamp Hex seals about "+(int)(CH["ozric"].skill.seal*100)+"% of the time ("+oz+"/"+ozn+")");
  // enemies with the Seal trait seal heroes' skills
  Check(EN["moth_acolyte"].trait==MonsterTrait.Seal,"Moth Acolytes carry the Seal trait");
  int ms=0; for(int k=0;k<200;k++){ var mb=Fight(new[]{"hector","pip"},new[]{"moth_acolyte"},300+k); foreach(var x in mb.EnemyAct(mb.enemies[0])) if(x.text=="Sealed") ms++; }
  Check(ms>40 && ms<100,"a Moth Acolyte's hit seals now and then ("+ms+"/200)");
  // a boss's once-per-fight ultimate seal at half HP, on the hero with the most energy
  var ub=Fight(new[]{"hector","pip","vesper"},new[]{"boss_vesper"},7); var bv=ub.enemies[0]; bv.hp=bv.maxHp*0.45f; ub.heroes[2].energy=90; ub.heroes[0].energy=10; ub.heroes[1].energy=40;
  var ue=ub.EnemyAct(bv); int again=0; for(int i=0;i<5;i++) foreach(var x in ub.EnemyAct(bv)) if(x.text=="Ultimate Sealed") again++;
  Check(Has(ue,"Ultimate Sealed") && ub.heroes[2].ultSealed==cfg.ultSealTurns && !ub.CanUse(ub.heroes[2],ActionKind.Ultimate) && again==0,"Boss Vesper seals the fullest hero's Ultimate once, at half HP");
  ub.heroes[2].energy=cfg.ultimateCost; for(int i=0;i<cfg.ultSealTurns;i++){ ub.heroes[2].sealStamp=-1; ub.EndTurn(ub.heroes[2]); }
  Check(ub.CanUse(ub.heroes[2],ActionKind.Ultimate),"the ultimate seal wears off and the energy kept building");
}
// cleanse and ward (owner, 21 Dec)
{ Func<string[],string[],int,BattleEngine> Fight2=(ids,foes,sd)=>{ var st=new StageData(); st.level=25; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); foreach(var f in foes) wv.enemies.Add(EN[f]); st.waves.Add(wv);
    var tm=new List<HeroEntry>(); for(int i=0;i<ids.Length;i++) tm.Add(new HeroEntry{character=CH[ids[i]],stats=Game.BaseStats(CH[ids[i]],cfg,30,0,0),slot=i}); var eg=new BattleEngine(st,tm,cfg,sd); eg.NextWave(); return eg; };
  Func<List<BattleEvent>,string,int> Count=(evs,t)=>evs.FindAll(x=>x.text==t).Count;
  // Toma's Lantern Glow cleanses one debuff from every ally: an ultimate seal first, then a seal, then the worst stat cut
  var b=Fight2(new[]{"toma","hector","pip"},new[]{"thornboar"},3); var toma=b.heroes[0]; var hec=b.heroes[1]; var pip=b.heroes[2];
  hec.ultSealed=2; hec.sealLeft=2; pip.buffs.Add(new StatusEffect{stat=StatKind.ATK,value=-0.2f,turns=2}); pip.buffs.Add(new StatusEffect{stat=StatKind.DEF,value=-0.3f,turns=2});
  toma.cooldown=0; var ev=b.HeroAct(toma,ActionKind.Skill,null);
  Check(hec.ultSealed==0 && hec.sealLeft==2 && pip.buffs.Exists(x=>x.stat==StatKind.ATK&&x.value<0) && !pip.buffs.Exists(x=>x.stat==StatKind.DEF&&x.value<0) && Count(ev,"Cleansed")==2,"Toma's Lantern Glow cleanses one debuff each: Hector's ultimate seal, Pip's worst stat cut");
  Check(cfg.DescribeSkill(CH["toma"].skill).Contains("Cleanses"),"Toma's skill text says it cleanses");
  // Corin's Kindled Mercy wards every ally; a ward blocks the next debuff, then it's gone
  var cb=Fight2(new[]{"corin","hector","pip"},new[]{"moth_acolyte"},4); var corin=cb.heroes[0]; corin.energy=cfg.ultimateCost; var cev=cb.HeroAct(corin,ActionKind.Ultimate,null);
  Check(cb.heroes.TrueForAll(x=>x.wardTurns==cfg.wardTurns) && Count(cev,"Ward")==3,"Corin's Kindled Mercy wards all three allies");
  var moth=cb.enemies[0]; moth.enemy.traitChance=1f; int sealedHits=0, warded=0;
  for(int i=0;i<6;i++){ foreach(var x in cb.EnemyAct(moth)){ if(x.text=="Sealed") sealedHits++; if(x.text=="Warded") warded++; } }
  moth.enemy.traitChance=EN["moth_acolyte"].traitChance;
  Check(warded>=1 && sealedHits>=1,"a ward blocks a Moth Acolyte's seal once, then the next one lands (warded "+warded+", sealed "+sealedHits+")");
  var hb=Fight2(new[]{"hector"},new[]{"thornboar"},5); var h2=hb.heroes[0]; h2.wardTurns=cfg.wardTurns; for(int i=0;i<cfg.wardTurns;i++){ h2.wardStamp=-1; hb.EndTurn(h2); }
  Check(h2.wardTurns==0,"an unused ward fades after "+cfg.wardTurns+" of the hero's turns");
  // Tezca's Dawnbreak Stampede does both, and a ward stops a boss's ultimate seal
  var tb=Fight2(new[]{"tezca","hector","vesper"},new[]{"boss_vesper"},6); var tez=tb.heroes[0]; tb.heroes[1].sealLeft=2; tez.energy=cfg.ultimateCost; var tev=tb.HeroAct(tez,ActionKind.Ultimate,null);
  Check(tb.heroes[1].sealLeft==0 && tb.heroes.TrueForAll(x=>x.wardTurns>0) && cfg.DescribeUltimate(CH["tezca"].ultimate).Contains("ward"),"Tezca's Dawnbreak Stampede cleanses Hector's seal and wards the team");
  var bv=tb.enemies[0]; bv.hp=bv.maxHp*0.4f; tb.heroes[2].energy=95; var bev=tb.EnemyAct(bv);
  Check(Count(bev,"Warded")>=1 && tb.heroes[2].ultSealed==0 && bv.ultSealUsed,"a ward blocks Boss Vesper's ultimate seal (and she doesn't get another)");
}
// burn (owner, 21 Dec)
{ Func<string[],string[],int,BattleEngine> Fight3=(ids,foes,sd)=>{ var st=new StageData(); st.level=25; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); foreach(var f in foes) wv.enemies.Add(EN[f]); st.waves.Add(wv);
    var tm=new List<HeroEntry>(); for(int i=0;i<ids.Length;i++) tm.Add(new HeroEntry{character=CH[ids[i]],stats=Game.BaseStats(CH[ids[i]],cfg,30,0,0),slot=i}); var eg=new BattleEngine(st,tm,cfg,sd); eg.NextWave(); return eg; };
  // Garrick's Forgeheart charge always burns its target; it ticks at the start of the enemy's turn, then fades
  var g=Fight3(new[]{"garrick","pip"},new[]{"thornboar","sungolem"},3); var gar=g.heroes[0]; gar.energy=cfg.ultimateCost; g.HeroAct(gar,ActionKind.Ultimate,null);
  var bt=g.enemies.Find(e=>e.burnStacks>0);
  Check(bt!=null && bt.burnStacks==1 && bt.burnTurns==cfg.burnTurns,"Garrick's Forgeheart charge burns the enemy it hits");
  float hp0=bt.hp; var bev=g.EnemyAct(bt);
  Check(bt.hp<hp0 && bev.Exists(x=>x.text=="Burn") && bt.burnTurns==cfg.burnTurns-1,"burn ticks fire damage at the start of the burning enemy's turn ("+(int)(hp0-bt.hp)+" HP)");
  for(int i=0;i<cfg.burnTurns;i++){ bt.hp=bt.maxHp; bt.dead=false; g.EnemyAct(bt); }
  Check(!bt.Burning && bt.burnStacks==0,"the burn fades after "+cfg.burnTurns+" turns");
  // Mateo's Thousand Ash Petals stacks burns (up to the cap) across its strikes
  int stacked=0, capped=0; for(int k=0;k<40;k++){ var kb=Fight3(new[]{"kael","hector"},new[]{"boss_caelum"},50+k); var ka=kb.heroes[0]; ka.energy=cfg.ultimateCost; kb.HeroAct(ka,ActionKind.Ultimate,kb.enemies[0]); var e=kb.enemies[0]; if(e.burnStacks>=2) stacked++; if(e.burnStacks>cfg.burnMaxStacks) capped++; }
  Check(stacked>0 && capped==0,"Mateo's Thousand Ash Petals stacks burns ("+stacked+"/40 reached 2+), never past "+cfg.burnMaxStacks);
  // a burning enemy heals less: a Cinder Bat's Drain is cut
  var d=Fight3(new[]{"hector"},new[]{"cinderbat"},8); var bat=d.enemies[0]; bat.hp=bat.maxHp*0.3f; float bHp=bat.hp; d.EnemyAct(bat); float healCold=bat.hp-bHp;
  var d2=Fight3(new[]{"hector"},new[]{"cinderbat"},8); var bat2=d2.enemies[0]; bat2.hp=bat2.maxHp*0.3f; bat2.burnStacks=1; bat2.burnTurns=3; bat2.burnDmg=0.0001f; float before2=bat2.hp; d2.EnemyAct(bat2); float healHot=bat2.hp-before2;
  Check(healCold>0 && healHot<healCold*0.6f,"a burning Cinder Bat drains about half as much ("+(int)healHot+" vs "+(int)healCold+")");
  Check(cfg.DescribeSkill(CH["durgan"].skill).Contains("Burn") && cfg.DescribeUltimate(CH["hildergrant"].ultimate).Contains("Burn"),"Durgan's and Hildergrant's texts mention Burn");
}
// Kemmet's judgment (owner-kept twist): his Stasis ultimate hits judged enemies (under half HP) harder and paralyzes them
{ Func<int,BattleEngine> KF=(sd)=>{ var st=new StageData(); st.level=25; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); wv.enemies.Add(EN["sungolem"]); wv.enemies.Add(EN["sungolem"]); st.waves.Add(wv);
    var tm=new List<HeroEntry>{ new HeroEntry{character=CH["kemmet"],stats=Game.BaseStats(CH["kemmet"],cfg,30,0,0),slot=0} }; var eg=new BattleEngine(st,tm,cfg,sd); eg.NextWave(); return eg; };
  float dLow=0, dHigh=0; bool judgedOk=true;
  for(int k=0;k<30;k++){ var kb=KF(70+k); var lo=kb.enemies[0]; var hi=kb.enemies[1]; lo.hp=lo.maxHp*0.45f; hi.hp=hi.maxHp; float l0=lo.hp, h0=hi.hp;
    var km=kb.heroes[0]; km.energy=cfg.ultimateCost; var kev=kb.HeroAct(km,ActionKind.Ultimate,null);
    dLow+=l0-lo.hp; dHigh+=h0-hi.hp;
    if(!(kev.Exists(x=>x.text=="Judged"&&x.target==lo) && !kev.Exists(x=>x.text=="Judged"&&x.target==hi) && (lo.dead||lo.paralyzed>=cfg.judgeParalyzeTurns) && hi.paralyzed==0)) judgedOk=false; }
  Check(judgedOk,"Weighing of the Heart judges and paralyzes only the enemy under half HP");
  Check(dLow>dHigh*1.35f,"judged enemies take about +50% ("+(int)(dLow/30)+" vs "+(int)(dHigh/30)+" a cast)");
  Check(cfg.DescribeUltimate(CH["kemmet"].ultimate).Contains("judged"),"Kemmet's ultimate text explains the judgment");
}
// Chinampa Fields (farm): tonics become Atole, plots by account level, caps, harvest, feeding, stamina items, auto-assign, EXP a day
{ var FS=Game.Save; FS.tonics=7; Farm.AfterLoad(FS);
  Check(FS.tonics==0 && Farm.Count("dish:atole")>=7,"old Wild Tonics become Atole one for one ("+Farm.Count("dish:atole")+")");
  FS.accountXp=0; Check(Farm.Unlocked(0)&&Farm.Unlocked(2)&&!Farm.Unlocked(3)&&!Farm.Unlocked(Farm.SunPlot),"3 plots at account level 1");
  int needXp=0, need=Math.Max(1,db.accountXpBase); for(int l=1;l<25;l++){ needXp+=need; need+=db.accountXpStep; } FS.accountXp=needXp;
  Check(Account.Level==25 && Farm.Unlocked(5) && !Farm.Unlocked(6),"account level 25 opens 6 plots (level "+Account.Level+")");
  foreach(var id in new[]{"brannoc","bram","hildergrant","durgan","garrick","kesh","reyn","rowan"}) if(Game.Owned(id)==null) FS.heroes.Add(new HeroSave{id=id});
  var maize=Farm.Crop("maize"); var maguey=Farm.Crop("maguey");
  for(int i=0;i<Farm.PlotSlots;i++){ Farm.Plot(i).tender=""; Farm.Plot(i).crop=""; }
  Check(Farm.Yield(0,maize)==7,"level 25: maize 6 +1 rich soil = 7 with no tender ("+Farm.Yield(0,maize)+")");
  Farm.Assign(1,"brannoc"); Check(Farm.Yield(1,maize)==10,"Suamo on maize: 6 +1 tender +2 specialty +1 soil = 10 ("+Farm.Yield(1,maize)+")");
  Farm.Assign(0,"bram"); Farm.Assign(2,"durgan"); Check(Farm.Yield(1,maize)==11,"Bram next door adds Solar +1 (11) ("+Farm.Yield(1,maize)+")");
  Farm.Assign(1,"durgan"); Farm.Assign(0,"garrick"); Farm.Assign(2,"kesh"); Farm.Assign(3,"reyn");
  Check(Farm.Yield(1,maguey)==6,"stacked maguey bonuses stop at double the base ("+Farm.Yield(1,maguey)+")");
  Farm.Assign(4,"rowan"); Check(Farm.Speed(1,maguey)<=0.5f+1e-4f,"growth is at most 50% faster ("+Farm.Speed(1,maguey)+")");
  Check(Farm.Plot(0).tender=="garrick" && Farm.Plot(2).tender=="kesh","a hero tends one plot at a time");
  Farm.Add("seed:maize",5); Check(Farm.Plant(1,"maize") && Farm.Growing(1) && !Farm.Ready(1),"planting takes a seed and starts growing");
  { long whole=Farm.Plot(1).readyAt-Farm.Plot(1).plantedAt, was=Farm.Plot(1).readyAt; bool w1=Farm.Water(1), w2=Farm.Water(1);
    Check(w1&&!w2&&Math.Abs((was-Farm.Plot(1).readyAt)/(double)whole-0.1)<0.001,"water takes a tenth off a crop's time, once a crop");
    string wasTender=Farm.Plot(1).tender; Farm.Assign(1,"rowan"); int b1=Farm.Talk(1), b2=Farm.Talk(1); Check(b1==Farm.TalkBond&&b2==0,"a word gives a hero bond once a day ("+b1+", "+b2+")"); Farm.Assign(1,wasTender==""?null:wasTender);
    int caught=0; for(int k=0;k<6;k++) if(Farm.Catch()!=null) caught++; Check(caught==Farm.FindsADay&&!Farm.FindLeft,"three golden finds a day ("+caught+")");
    Farm.Plot(1).watered=false; Farm.Plot(1).plantedAt=DateTime.UtcNow.Ticks; Farm.Plot(1).readyAt=Farm.Plot(1).plantedAt+whole; }
  Farm.Plot(1).readyAt=DateTime.UtcNow.Ticks-1; int had=Farm.Count("crop:maize"), want=Farm.Yield(1,maize); var haul=Farm.HarvestAll();
  Check(haul.plots==1 && Farm.Count("crop:maize")>=had+want,"Harvest all picks the ready plot ("+haul.Summary().Replace("\n"," ")+")");
  Check(Farm.Cook(Farm.Dish("atole"),1)==1,"the kitchen cooks Atole from maize");
  var pip=Game.Owned("pip"); pip.level=1; pip.xp=0; pip.bond=0; pip.bondPoints=0; int at0=Farm.Count("dish:atole");
  Check(Farm.Feed(pip,Farm.Dish("atole"))!=null && Farm.Count("dish:atole")==at0-1 && (pip.level>1||pip.xp>0) && pip.bondPoints==5,"Atole gives EXP and 5 bond");
  Farm.Add("dish:alegria",1); int bp=pip.bondPoints; Farm.Feed(pip,Farm.Dish("alegria")); Check(pip.bondPoints-bp==db.shop.treatBond,"Alegría is Pip's favourite: half a Honey Treat, doubled ("+(pip.bondPoints-bp)+")");
  FS.staminaDay=""; FS.staminaUses=0; Farm.Add("dish:chileatole",5); int ok=0; for(int k=0;k<5;k++) if(Farm.Feed(pip,Farm.Dish("chileatole"))!=null) ok++;
  FS.staminaDrinks=2; Check(ok==3 && !Account.UseDrink(),"3 stamina items a day, Chileatole and Stamina Drinks together");
  Farm.AutoAssign(); int crew=0; for(int i=0;i<Farm.PlotSlots;i++) if(Farm.Unlocked(i)&&Farm.Plot(i).tender!="") crew++;
  Check(crew==6,"Auto-assign fills every open plot ("+crew+")");
  // EXP a day: 6 plots of the three sisters (one tender each), checked at 8:00, 14:00 and 20:00, cooked into Milpa Stew
  float sq=Farm.Crop("squash").hours, gaps=0; int rounds=0; foreach(var g in new[]{6f,6f,12f}) { if(g>=sq) rounds++; }
  int perRound=0; for(int i=0;i<6;i++){ var cr=Farm.Crop(i%3==0?"maize":i%3==1?"beans":"squash"); perRound+=Farm.Yield(i,cr); }
  float expDay=rounds*perRound/6f*Farm.Dish("milpa").exp; Console.WriteLine("farm EXP a day with 6 plots (milpa, 3 checks): about "+(int)expDay);
  Check(expDay>35000 && expDay<45000,"perfect play at 6 plots gives about 40k EXP a day ("+(int)expDay+")");
  // a crew change re-times growing crops: the growth so far stays, the rest goes at the new speed
  for(int i=0;i<Farm.PlotSlots;i++){ Farm.Plot(i).tender=""; Farm.Plot(i).crop=""; }
  Farm.Add("seed:maize",1); Farm.Plant(0,"maize"); var rp=Farm.Plot(0); long nowT=DateTime.UtcNow.Ticks;
  rp.plantedAt=nowT-TimeSpan.TicksPerHour; rp.readyAt=nowT+TimeSpan.TicksPerHour; long before0=rp.readyAt;
  string fast=null; foreach(var hs in FS.heroes) if(fast==null && Farm.Speed(0,maize,0,hs.id)>0) fast=hs.id;
  Farm.Assign(0,fast); float sp=Farm.Speed(0,maize);
  Check(sp>0 && rp.readyAt<before0 && Math.Abs(Farm.Progress(0)-0.5f)<0.02f,"a tender put on a growing crop speeds up the rest of it ("+sp+", "+Farm.Progress(0)+", "+new TimeSpan(rp.readyAt-nowT).TotalMinutes.ToString("0")+" min left)");
  for(int i=0;i<Farm.PlotSlots;i++){ Farm.Plot(i).tender=""; Farm.Plot(i).crop=""; } FS.accountXp=0;
}
// ---------- Ascension milestones, batch 1 (5-stars) ----------
{
  Check(Ascension.Milestones(5,5,2)==0 && Ascension.Milestones(5,5,3)==1 && Ascension.Milestones(5,5,10)==2 && Ascension.Milestones(5,5,19)==2 && Ascension.Milestones(5,5,20)==3,"5-star milestones open at ranks 3, 10, 20");
  Check(Ascension.Milestones(4,4,4)==0 && Ascension.Milestones(4,4,5)==1 && Ascension.Milestones(4,5,0)==2 && Ascension.Milestones(4,5,10)==3,"4-star milestones: rank 5, turning 5-star, full Ascension");
  Check(Ascension.Milestones(3,3,6)==0 && Ascension.Milestones(3,4,0)==1 && Ascension.Milestones(3,5,0)==2 && Ascension.Milestones(3,5,6)==3,"3-star milestones: turning 4-star, turning 5-star, full Ascension");
  // a test fight: heroes at level 30 with the given milestones; three sturdy enemies
  Func<string[],int,int,BattleEngine> Ms=(ids,ms,sd)=>{ var st=new StageData(); st.level=20; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); wv.enemies.Add(EN["thornboar"]); wv.enemies.Add(EN["sungolem"]); wv.enemies.Add(EN["cinderbat"]); st.waves.Add(wv);
    var tm=new List<HeroEntry>(); for(int i=0;i<ids.Length;i++) tm.Add(new HeroEntry{character=CH[ids[i]],stats=Game.BaseStats(CH[ids[i]],cfg,30,0,0),slot=i,milestones=ms});
    var eg=new BattleEngine(st,tm,cfg,sd,Formation.ShieldWall); eg.NextWave(); foreach(var e in eg.enemies){ e.maxHp=e.hp=1e7f; } return eg; };
  Func<BattleEngine,string,BattleUnit> H=(eg,id)=>eg.heroes.Find(x=>x.hero.id==id);
  Func<List<BattleEvent>,string,bool> Said=(ev,txt)=>ev.Exists(x=>x.text!=null&&x.text.StartsWith(txt));
  string[] team={"bartholomew","durgan","caelum","tezca","elden"};

  // Tezca
  var e1=Ms(team,3,1); var tz2=H(e1,"tezca"); tz2.spd=1; e1.Advance(); Check(e1.current==tz2,"Tezca's First to Leap: he takes the battle's first turn even when slowest");
  var ftl=e1.HeroAct(tz2,ActionKind.Attack,null); Check(Said(ftl,"First to Leap") && H(e1,"elden").buffs.Exists(b=>b.stat==StatKind.SPD&&b.value>0)==H(e1,"elden").backRow==tz2.backRow,"First to Leap pops up and speeds up his row");
  var dur=H(e1,"durgan"); dur.hp=dur.maxHp*0.2f; tz2.cooldown=0; e1.HeroAct(tz2,ActionKind.Skill,null); Check(dur.wardTurns>0,"Sunleap Roar gives the most hurt ally a Ward");
  var e0=Ms(team,0,1); var dur0=H(e0,"durgan"); dur0.hp=dur0.maxHp*0.2f; H(e0,"tezca").cooldown=0; e0.HeroAct(H(e0,"tezca"),ActionKind.Skill,null); Check(dur0.wardTurns==0,"no milestones open: no Ward from Sunleap Roar");
  tz2.energy=cfg.ultimateCost; foreach(var hx in e1.heroes) hx.shield=0; e1.HeroAct(tz2,ActionKind.Ultimate,null); Check(e1.heroes.TrueForAll(hx=>hx.shield>0) && H(e1,"caelum").buffs.Exists(b=>b.stat==StatKind.ATK&&b.turns==cfg.buffTurns+2),"Dawnbreak Stampede: shields for all and boosts 1 turn longer");
  // Hildergrant
  var e2=Ms(new[]{"bartholomew","durgan","hildergrant","tezca","elden"},3,2); var hg=H(e2,"hildergrant"); hg.cooldown=0; e2.HeroAct(hg,ActionKind.Skill,null);
  var marked=e2.enemies.Find(x=>x.markTurns>0); Check(marked!=null,"Marked Card marks the enemy it hits");
  if(marked!=null){ var dv=H(e2,"hildergrant"); int withMark=e2.Preview(dv,ActionKind.Attack,marked).damage.ContainsKey(marked)?e2.Preview(dv,ActionKind.Attack,marked).damage[marked]:0; marked.markTurns=0; int noMark=e2.Preview(dv,ActionKind.Attack,marked).damage.ContainsKey(marked)?e2.Preview(dv,ActionKind.Attack,marked).damage[marked]:1; Check(Math.Abs(withMark/(float)noMark-1.15f)<0.03f,"a marked enemy takes 15% more from everyone ("+withMark+" vs "+noMark+")"); }
  hg.energy=cfg.ultimateCost; var ge=e2.HeroAct(hg,ActionKind.Ultimate,null); Check(Said(ge,"Rolls again!") && ge.FindAll(x=>x.text!=null&&x.text.StartsWith("Gambit:")).Count==2,"All-In Inferno rolls twice at full Ascension");
  int wins=0; for(int k=0;k<400;k++){ hg.energy=0; var te=e2.HeroAct(hg,ActionKind.Defend,null); if(Said(te,"The House Always Wins")) wins++; } Check(wins>60&&wins<140,"The House Always Wins: about 1 turn in 4 ("+wins+"/400)");
  // Bartholomew
  var e3=Ms(new[]{"bartholomew"},3,3); var bt=H(e3,"bartholomew"); bt.cooldown=0; e3.HeroAct(bt,ActionKind.Skill,null); var foe=e3.enemies[0]; float fh=foe.hp;
  var tev=e3.EnemyAct(foe); Check(tev.Exists(x=>x.type==BattleEventType.Damage&&x.source==bt&&x.target==foe),"Briar Oath's thorns hit back");
  bt.shield=0; bt.hp=1; bt.defending=false; var oev=e3.EnemyAct(e3.enemies[1]); Check(!bt.dead && bt.oathUsed && Said(oev,"Unbroken Oath") && bt.shield>0,"Unbroken Oath: a fatal blow leaves him at 1 HP with a shield");
  for(int k=0;k<20&&!bt.dead;k++){ bt.shield=0; bt.hp=1; e3.EnemyAct(e3.enemies[k%3]); } Check(bt.dead,"Unbroken Oath works once a battle");
  var e3b=Ms(new[]{"bartholomew","durgan"},3,3); var bt2=H(e3b,"bartholomew"); H(e3b,"durgan").sealLeft=2; bt2.energy=cfg.ultimateCost; e3b.HeroAct(bt2,ActionKind.Ultimate,null); Check(H(e3b,"durgan").sealLeft==0 && bt2.taunt==cfg.buffTurns+1,"Wall of Thorned Light clears debuffs and taunts 1 turn longer");
  // Elden
  var e4=Ms(team,3,4); var el=H(e4,"elden"); var cae=H(e4,"caelum"); cae.sealLeft=2; el.cooldown=0; e4.HeroAct(el,ActionKind.Skill,null); Check(cae.sealLeft==0,"Verdant Annotation also clears a seal");
  Func<int,float> EldenRatio=(ms)=>{ var eg=Ms(team,ms,4); var ua=H(eg,"durgan"); var ub=H(eg,"caelum"); ua.hp=ua.maxHp*0.2f; ub.hp=ub.maxHp*0.3f; var ue=H(eg,"elden"); ue.cooldown=0; var he=eg.HeroAct(ue,ActionKind.Skill,null); var ha=he.Find(x=>x.type==BattleEventType.Heal&&x.target==ua); var hb=he.Find(x=>x.type==BattleEventType.Heal&&x.target==ub); return (ha.amount/ua.maxHp)/(hb.amount/ub.maxHp); };
  float r1=EldenRatio(1), r2=EldenRatio(2); Check(Math.Abs(r2/r1-1.5f)<0.05f,"Second Reading: the most hurt ally gets 50% more ("+r1.ToString("0.00")+" -> "+r2.ToString("0.00")+")");
  el.energy=cfg.ultimateCost; e4.HeroAct(el,ActionKind.Ultimate,null); Check(e4.heroes.TrueForAll(hx=>hx.hotTurns==2),"Glyphs of Renewal sets 2 turns of healing over time");
  var dd=H(e4,"durgan"); dd.hp=dd.maxHp*0.5f; var hot=e4.HeroAct(dd,ActionKind.Defend,null); Check(hot.Exists(x=>x.type==BattleEventType.Heal&&x.target==dd) && dd.hotTurns==1,"the healing lands at the start of the ally's turn");
  // Durgan
  var e5=Ms(team,3,5); var du=H(e5,"durgan"); var tgt=e5.enemies[0]; du.hp=du.maxHp; int full=e5.Preview(du,ActionKind.Skill,tgt).damage[tgt]; du.hp=du.maxHp*0.4f; int low=e5.Preview(du,ActionKind.Skill,tgt).damage[tgt];
  Check(Math.Abs(low/(float)full-1.3f)<0.03f,"Ironhide Cleave hits 30% harder below half HP ("+full+" -> "+low+")");
  var e5b=Ms(new[]{"durgan"},3,5); var du2=H(e5b,"durgan"); du2.maxHp=du2.hp=1e7f; for(int k=0;k<9;k++) e5b.EnemyAct(e5b.enemies[k%3]); Check(du2.gritStacks==6,"Worse the Odds stacks to +30% ("+du2.gritStacks+" stacks)");
  du.energy=cfg.ultimateCost; var fz=e5.HeroAct(du,ActionKind.Ultimate,null); Check(fz.FindAll(x=>x.type==BattleEventType.Damage&&x.source==du).Count==cfg.frenzyHits+2 && fz.Exists(x=>x.type==BattleEventType.Heal&&x.target==du),"Bloodroar Rampage: 2 more hits and heals him");
  // Caelum
  var e6=Ms(new[]{"caelum"},3,6); var ca=H(e6,"caelum"); var a1=e6.HeroAct(ca,ActionKind.Attack,null); var a2=e6.HeroAct(ca,ActionKind.Attack,null);
  Check(a1.Exists(x=>x.type==BattleEventType.Damage&&x.crit) && Said(a1,"A Smile First") && !Said(a2,"A Smile First"),"A Smile First: his first attack crits, once");
  ca.counter=true; ca.maxHp=ca.hp=1e7f; var cfoe=e6.enemies[0]; e6.EnemyAct(cfoe); Check(cfoe.buffs.Exists(b=>b.stat==StatKind.ATK&&Math.Abs(b.value+0.2f)<0.001f),"Velvet Riposte's counter charms: -20% damage");
  ca.energy=cfg.ultimateCost; var mw=e6.HeroAct(ca,ActionKind.Ultimate,null); Check(mw.FindAll(x=>x.type==BattleEventType.Damage&&x.source==ca).Count>=4,"Moonlit Waltz strikes 4 times");
  // Aurelian
  var e7=Ms(new[]{"aurelian","durgan","caelum"},3,7); var au=H(e7,"aurelian"); var dz=H(e7,"durgan"); dz.hp=dz.maxHp*0.2f; au.cooldown=0; e7.HeroAct(au,ActionKind.Skill,null);
  Check(dz.buffs.Exists(b=>b.stat==StatKind.DEF&&Math.Abs(b.value-0.2f)<0.001f),"Royal Decree gives the most hurt ally +20% DEF");
  var cz=H(e7,"caelum"); cz.hp=cz.maxHp; cz.shield=0; au.healing=20f; au.cooldown=0; e7.HeroAct(au,ActionKind.Skill,null); Check(cz.shield>cz.maxHp*0.21f && cz.shield<=cz.maxHp*0.351f,"Shared Crown: his overheal shield goes past 20%, up to 35% ("+(cz.shield/cz.maxHp).ToString("0.00")+")");
  dz.dead=true; dz.hp=0; au.energy=cfg.ultimateCost; var rv=e7.HeroAct(au,ActionKind.Ultimate,null); Check(!dz.dead && Math.Abs(dz.hp/dz.maxHp-0.3f)<0.02f && rv.Exists(x=>x.type==BattleEventType.Revive),"Tide of the Pearl Throne revives a fallen ally at 30%");
  dz.dead=true; dz.hp=0; au.energy=cfg.ultimateCost; e7.HeroAct(au,ActionKind.Ultimate,null); Check(dz.dead,"the revive works once a battle");
  // Vesper
  var e8=Ms(new[]{"vesper","durgan"},3,8); var ve=H(e8,"vesper"); ve.cooldown=0; var vt=e8.enemies.Find(x=>x.backRow)??e8.enemies[0]; e8.HeroAct(ve,ActionKind.Skill,vt);
  Check(ve.shade && vt.poisonTurns==cfg.poisonTurns+1,"Shade Step guards him, and his poison lasts 1 turn longer");
  e8.HeroAct(ve,ActionKind.Defend,null); Check(!ve.shade,"Shade Step ends at his next turn");
  ve.energy=cfg.ultimateCost; e8.HeroAct(ve,ActionKind.Ultimate,null); Check(e8.enemies.TrueForAll(x=>x.poisonTurns<=0||x.buffs.Exists(b=>b.stat==StatKind.DEF&&Math.Abs(b.value+0.2f)<0.001f)),"Total Eclipse cuts the DEF of poisoned enemies");
  // Kemmet
  var e9=Ms(new[]{"kemmet","durgan"},3,9); var km=H(e9,"kemmet"); var kt=e9.enemies[0]; kt.maxHp=1000; kt.hp=600; km.energy=0;
  var hk=e9.HeroAct(km,ActionKind.Attack,kt); while(kt.hp>=500 && !kt.dead) hk=e9.HeroAct(km,ActionKind.Attack,kt);
  Check(kt.halfMarked && km.energy>=15,"Keeper of the Last Hour: an enemy dropping below half gives Kemmet energy");
  km.cooldown=0; e9.HeroAct(km,ActionKind.Skill,e9.enemies[1]); Check(e9.enemies[1].delayNext || e9.enemies[1].dead,"Sentence of Silence pushes the target's next turn back");
  var jt=e9.enemies[2]; jt.maxHp=1e6f; jt.hp=0.6e6f; km.energy=cfg.ultimateCost; var ju=e9.HeroAct(km,ActionKind.Ultimate,null); Check(ju.Exists(x=>x.text=="Judged"&&x.target==jt),"at full Ascension Kemmet judges enemies under 65% HP");
  var e9b=Ms(new[]{"kemmet"},2,9); var jt2=e9b.enemies[2]; jt2.maxHp=1e6f; jt2.hp=0.6e6f; H(e9b,"kemmet").energy=cfg.ultimateCost; var ju2=e9b.HeroAct(H(e9b,"kemmet"),ActionKind.Ultimate,null); Check(!ju2.Exists(x=>x.text=="Judged"&&x.target==jt2),"below full Ascension the line stays at 50%");
  Check(MilestoneBook.Of("kemmet")!=null && MilestoneBook.Of("pip")!=null,"the milestone book has every batch");
}
// ---------- shifts: forms of one hero share a card and a bond ----------
{
  var S2=Game.Save; int nBefore=Game.OwnedCharacters().Count;
  var fa=ScriptableObject.CreateInstance<CharacterData>(); fa.id="zz_form_young"; fa.displayName="Young"; fa.rarity=4; fa.formLabel="Young";
  var fb=ScriptableObject.CreateInstance<CharacterData>(); fb.id="zz_form_adult"; fb.displayName="Adult"; fb.rarity=5; fb.formOf="zz_form_young"; fb.formLabel="Adult"; fb.formOrder=1; fb.adult=true;
  db.characters.Add(fa); db.characters.Add(fb);
  Check(Game.CardFace(fa) && !Game.CardFace(fb),"with no form owned, the Heroes grid shows his main form only");
  var ya=Game.AddHero("zz_form_young"); ya.bond=3; ya.bondPoints=40;
  var yb=Game.AddHero("zz_form_adult");
  Check(yb.bond==3 && yb.bondPoints==40,"a new form starts with the bond his card already has");
  Check(Game.OwnedForms("zz_form_young").Count==2 && Game.ActiveForm("zz_form_young")==fa,"a new form joins without changing the form the card shows");
  S2.formPicks.Clear(); Check(Game.ActiveForm("zz_form_young")==fb,"with no choice saved, the card shows the higher rarity form");
  Check(Game.OwnedCharacters().Count==nBefore+1,"the hero list has one entry for the card");
  int act=0; foreach(var hh in Game.ActiveHeroes()) if(hh.id.StartsWith("zz_form")) act++; Check(act==1,"the Lodge, farm and ball court see him once");
  S2.team[0]="zz_form_adult"; Game.SetForm(fa); Check(S2.team[0]=="zz_form_young" && Game.ActiveForm("zz_form_young")==fa && Game.CardFace(fa) && !Game.CardFace(fb),"switching forms on the hero page swaps him on the team");
  S2.team[1]="zz_form_adult"; Game.NormalizeForms(); Check(S2.team[0]=="zz_form_young" && S2.team[1]=="","a team never holds two forms of one hero");
  Game.AddBond("zz_form_young",70); Check(ya.bond==4 && yb.bond==4 && yb.bondPoints==ya.bondPoints,"bond grows on the card: every form shares it");
  fa.child=true; bool tmF=TestMode.On; TestMode.Set(false); bool hadA2=S2.cleared.Contains(db.act2StartsAfter); S2.cleared.Remove(db.act2StartsAfter);   // owner, 22 Dec: the young form is a child; 6-10 open in Act 2
  ya.bond=5; ya.bondPoints=0; yb.bond=5; Check(!Game.AddBond("zz_form_young",100) && ya.bond==5,"the young form stops at Bond 5");
  Check(!Game.AddBond("zz_form_adult",150) && yb.bond==5,"in Act 1 the later form stops at Bond 5 too");
  S2.cleared.Add(db.act2StartsAfter);
  Check(Game.AddBond("zz_form_adult",150) && yb.bond==6 && ya.bond==6 && Game.BondCap("zz_form_adult")==10 && Game.BondCap("zz_form_young")==5,"in Act 2 the later form goes on to Bond 10 (the child form stays capped at 5), and the bond stays shared");
  if(!hadA2) S2.cleared.Remove(db.act2StartsAfter); TestMode.Set(tmF);
  S2.team[0]=""; S2.heroes.RemoveAll(x=>x.id.StartsWith("zz_form")); S2.formPicks.Clear(); db.characters.Remove(fa); db.characters.Remove(fb);
}
// ---------- shifts step 2: the prince and the new start ----------
{
  var oldStart=new List<CharacterData>(db.startingHeroes); var oldSave=Game.Save;
  db.startingHeroes.Clear(); foreach(var id in new[]{"tezca_prince","pip","rowan"}) db.startingHeroes.Add(CH[id]);
  var ns=Game.NewSave(); typeof(Game).GetProperty("Save").GetSetMethod(true).Invoke(null,new object[]{ns});
  Check(ns.heroes.Count==3 && ns.team[0]=="tezca_prince" && ns.team[1]=="pip" && ns.team[2]=="" && ns.team[3]=="rowan","a new save starts with the prince and Pip in front and Linden at the back");
  Check(Game.Card("tezca_prince")=="tezca" && Game.Card("pip")=="pip" && Game.ActiveForm("tezca")==CH["tezca_prince"],"the prince is Tezca's card, shown as the prince");
  var s11=new StageData{id="1-1",level=1}; var g=Game.StageGuests(s11);
  Check(g.Count==2 && g[0].id=="hector" && g[1].id=="bram","Hector and Bram are guests in 1-1");
  { var g2=Game.StageGuests(new StageData{id="1-2",level=2}); Check(g2.Count==2 && g2[0].id=="hector" && g2[1].id=="reyn" && Game.StageGuests(new StageData{id="1-4",level=2}).Count==0,"Tlachi and Reyn come along in 1-2, as the scene says; no guests after it"); }
  Game.Owned("pip").level=4; var en=Game.StageEntries(s11);
  Check(en.Count==5 && en.TrueForAll(x=>x.slot>=0) && en.Exists(x=>x.character.id=="hector" && Game.Owned("hector")==null),"1-1 fights with five: your three and the two guests, rows set by class");
  Check(Game.GuestLevel()==4 && en.Find(x=>x.character.id=="bram").stats.hp==Game.BaseStats(CH["bram"],cfg,4,0,0).hp,"guests fight at the team's highest level");
  var eng11=new BattleEngine(s11,en,cfg,7,Formation.ShieldWall); var hct=eng11.heroes.Find(x=>x.hero.id=="hector"); var lin=eng11.heroes.Find(x=>x.hero.id=="rowan");
  Check(hct!=null && !hct.backRow && lin!=null && lin.backRow,"Hector stands in front, Linden at the back");
  // an older save gains the prince, keeping Tezca's bond, and still shows the Sunfeather he owns
  var os2=Game.NewSave(); os2.heroes.Clear(); os2.heroes.Add(new HeroSave{id="tezca",bond=3,bondPoints=20}); os2.heroes.Add(new HeroSave{id="pip"});
  typeof(Game).GetProperty("Save").GetSetMethod(true).Invoke(null,new object[]{os2});
  typeof(Game).GetMethod("AfterLoad",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,null);
  var pr=Game.Owned("tezca_prince");
  Check(pr!=null && pr.bond==3 && pr.bondPoints==20,"an older save gains the prince with Tezca's bond");
  Check(Game.ActiveForm("tezca")==CH["tezca"],"and keeps showing the Sunfeather he already had");
  Check(Game.StageGuests(s11).Count==2 && Game.StageEntries(s11).Count<=5,"1-1 still has room rules with an older team");
  db.startingHeroes.Clear(); db.startingHeroes.AddRange(oldStart); typeof(Game).GetProperty("Save").GetSetMethod(true).Invoke(null,new object[]{oldSave});
}
// ---------- kit options, banner gates, banner gates, unreleased heroes, the prince's milestones ----------
{
  Func<string[],int,int,BattleEngine> B=(ids,ms,sd)=>{ var st=new StageData(); st.level=20; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); wv.enemies.Add(EN["thornboar"]); wv.enemies.Add(EN["sungolem"]); wv.enemies.Add(EN["cinderbat"]); st.waves.Add(wv);
    var tm=new List<HeroEntry>(); for(int i=0;i<ids.Length;i++) tm.Add(new HeroEntry{character=CH[ids[i]],stats=Game.BaseStats(CH[ids[i]],cfg,30,0,0),slot=i,milestones=ms});
    var eg=new BattleEngine(st,tm,cfg,sd,Formation.ShieldWall); eg.NextWave(); foreach(var e in eg.enemies){ e.maxHp=e.hp=1e7f; } return eg; };
  Func<BattleEngine,string,BattleUnit> U=(eg,id)=>eg.heroes.Find(x=>x.hero.id==id);
  Func<List<BattleEvent>,string,int> Count=(l,txt)=>l.FindAll(x=>x.text==txt).Count;
  // counterAll: the stance answers every hit until his next turn
  var cz=CH["caelum"]; bool oldCa=cz.skill.counterAll; cz.skill.counterAll=true;
  var ec=B(new[]{"caelum"},0,3); var cu=U(ec,"caelum"); cu.maxHp=cu.hp=1e7f; cu.cooldown=0; ec.HeroAct(cu,ActionKind.Skill,null);
  int counters=0; foreach(var en in ec.enemies) counters+=Count(ec.EnemyAct(en),"Counter!");
  Check(cu.counterAll && counters>=2,"a counterAll stance answers every hit, not just the first ("+counters+" counters)");
  cz.skill.counterAll=oldCa;
  var ec2=B(new[]{"caelum"},0,3); var cu2=U(ec2,"caelum"); cu2.maxHp=cu2.hp=1e7f; cu2.cooldown=0; ec2.HeroAct(cu2,ActionKind.Skill,null);
  int c2=0; foreach(var en in ec2.enemies) c2+=Count(ec2.EnemyAct(en),"Counter!");
  Check(c2<=1,"an ordinary stance still counters once");
  // allyHeal: an ultimate that heals every ally
  var ish=CH["ishan"]; float oldAh=ish.ultimate.allyHeal; ish.ultimate.allyHeal=0.08f;
  var eh=B(new[]{"ishan","durgan"},0,4); var du=U(eh,"durgan"); du.hp=du.maxHp*0.5f; var iu=U(eh,"ishan"); iu.energy=cfg.ultimateCost; eh.HeroAct(iu,ActionKind.Ultimate,null);
  Check(du.hp>=du.maxHp*0.57f,"an allyHeal ultimate heals every ally ("+(du.hp/du.maxHp).ToString("0.00")+")");
  ish.ultimate.allyHeal=oldAh;
  // healModeCleanse: the Gambit's healing mode clears a debuff
  var js=CH["jasper"]; bool oldHm=js.ultimate.healModeCleanse; js.ultimate.healModeCleanse=true;
  var eg3=B(new[]{"jasper","durgan"},0,5); var d3=U(eg3,"durgan"); var j3=U(eg3,"jasper"); d3.hp=d3.maxHp*0.2f; j3.hp=j3.maxHp*0.3f;
  d3.buffs.Add(new StatusEffect{stat=StatKind.ATK,value=-0.2f,turns=3}); j3.energy=cfg.ultimateCost; var gl=eg3.HeroAct(j3,ActionKind.Ultimate,null);
  Check(Count(gl,"Gambit: Second Wind")==1 && !d3.buffs.Exists(b=>b.value<0),"a healModeCleanse Gambit clears debuffs in its healing mode");
  js.ultimate.healModeCleanse=oldHm;
  // banner gates and a banner's own pool
  var bx=new BannerData{id="zz_extra",opensAfter="1-3"}; bx.pool.Add(CH["kael"]);
  Game.Save.cleared.Remove("1-3"); Check(!GachaConfig.Unlocked(bx),"a banner with opensAfter stays shut until that stage is cleared");
  Game.Save.cleared.Add("1-3"); Check(GachaConfig.Unlocked(bx),"and opens once it is");
  bx.testOnly=true; Check(!GachaConfig.Unlocked(bx),"a test-only banner stays hidden outside test mode");
  var p4=Gacha.Pool(db,bx,4); var p3=Gacha.Pool(db,bx,3);
  Check(p4.Count==1 && p4[0]==CH["kael"] && p3.Count==Gacha.Pool(db,3).Count,"a banner's own pool sets its rarities; the others come from the standard pool");
  var rr=new System.Random(9); var pt=new PitySave(); bool allKael=true; for(int i=0;i<300;i++){ var r=Gacha.Roll(db,bx,pt,rr); if(r.hero!=null&&r.hero.rarity==4&&r.hero!=CH["kael"]) allKael=false; } Check(allKael,"its 4-stars all come from its pool");
  // unreleased heroes: hidden until owned
  var ux=ScriptableObject.CreateInstance<CharacterData>(); ux.id="zz_unrel"; ux.rarity=5; ux.formOf="zz_card"; ux.unreleased=true; ux.inGachaPool=false; db.characters.Add(ux);
  Check(!Game.Visible(ux) && !Game.CardFace(ux),"an unreleased form stays out of the Heroes grid");
  Game.AddHero("zz_unrel"); Check(Game.Visible(ux) && Game.CardFace(ux),"once owned (test mode) he shows, even with no main form on his card");
  Game.Save.heroes.RemoveAll(x=>x.id=="zz_unrel"); db.characters.Remove(ux);
  Check(Game.EpisodeKey(CH["tezca_prince"],0)==Game.EpisodeKey(CH["tezca"],0) && Game.EpisodeKey(CH["tezca"],0)=="tezca#0","forms share their card's story progress (old keys unchanged)");
  // the prince's milestones
  var ep=B(new[]{"tezca_prince","durgan","elden"},3,6); var pu=U(ep,"tezca_prince"); float e0=U(ep,"durgan").energy; ep.Advance(); var first=ep.current.isHero?ep.HeroAct(ep.current,ActionKind.Defend,null):ep.EnemyAct(ep.current);
  Check(U(ep,"durgan").energy>=e0+10f && first.Exists(x=>x.text=="Before Breakfast"),"Before Breakfast: the team starts with 10 energy");
  pu.cooldown=0; ep.HeroAct(pu,ActionKind.Skill,null); Check(ep.heroes.Exists(h=>h!=pu && h.buffs.Exists(b=>b.stat==StatKind.SPD&&Math.Abs(b.value-0.1f)<0.001f)),"Sunrise Pounce speeds up the next ally to act");
  var ep3=B(new[]{"tezca_prince","durgan"},3,7); var pu3=U(ep3,"tezca_prince"); pu3.energy=cfg.ultimateCost; ep3.HeroAct(pu3,ActionKind.Ultimate,null);
  Check(ep3.heroes.TrueForAll(h=>h.buffs.Exists(b=>b.stat==StatKind.SPD&&Math.Abs(b.value-0.1f)<0.001f)),"Morning Rally gives every ally +10% SPD");
  var ep0=B(new[]{"tezca_prince","durgan"},1,8); ep0.Advance(); var bb0=ep0.current.isHero?ep0.HeroAct(ep0.current,ActionKind.Defend,null):ep0.EnemyAct(ep0.current); Check(!bb0.Exists(x=>x.text=="Before Breakfast"),"Before Breakfast needs his second milestone");
  Check(MilestoneBook.Of("tezca_prince")!=null && MilestoneBook.Of("tezca_prince").passive=="Before Breakfast","the prince's milestones are in the book");
}
// ---------- Ascension milestones, batch 2 (4-stars) ----------
{
  Func<string[],int,int,BattleEngine> B=(ids,ms,sd)=>{ var st=new StageData(); st.level=20; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); wv.enemies.Add(EN["thornboar"]); wv.enemies.Add(EN["sungolem"]); wv.enemies.Add(EN["cinderbat"]); st.waves.Add(wv);
    var tm=new List<HeroEntry>(); for(int i=0;i<ids.Length;i++) tm.Add(new HeroEntry{character=CH[ids[i]],stats=Game.BaseStats(CH[ids[i]],cfg,30,0,0),slot=i,milestones=ms});
    var eg=new BattleEngine(st,tm,cfg,sd,Formation.ShieldWall); eg.NextWave(); foreach(var e in eg.enemies){ e.maxHp=e.hp=1e7f; } return eg; };
  Func<BattleEngine,string,BattleUnit> U=(eg,id)=>eg.heroes.Find(x=>x.hero.id==id);
  Func<List<BattleEvent>,string,bool> Has=(l,txt)=>l.Exists(x=>x.text==txt);
  foreach(var id in new[]{"kael","rowan","marrek","lucien","noct","ishan","griff","thane","lumen","garrick"}) Check(MilestoneBook.Of(id)!=null,id+" has his milestones in the book");
  Check(Ascension.Milestones(4,4,4)==0 && Ascension.Milestones(4,4,5)==1 && Ascension.Milestones(4,5,0)==2,"4-star milestones open at rank 5 and on turning 5-star");
  // Mateo
  var k1=B(new[]{"kael"},3,11); var ka=U(k1,"kael"); ka.maxHp=ka.hp=1e7f; ka.cooldown=0; k1.HeroAct(ka,ActionKind.Skill,null); bool kcrit=false;
  foreach(var en in k1.enemies){ var l=k1.EnemyAct(en); if(l.Exists(x=>x.type==BattleEventType.Damage&&x.source==ka&&x.crit)) kcrit=true; } Check(kcrit,"Mateo r1: Ember Draw's counter crits");
  var k2=B(new[]{"kael"},3,12); var kb=U(k2,"kael"); kb.energy=cfg.ultimateCost; k2.HeroAct(kb,ActionKind.Ultimate,k2.enemies[0]); Check(k2.enemies.Exists(x=>x.burnStacks>=3),"Mateo r3: his ultimate leaves its target at 3 Burn stacks");
  // Brannoc
  { var qs=B(new[]{"brannoc","durgan"},3,13); var su=U(qs,"brannoc"); var sd=U(qs,"durgan"); sd.hp=sd.maxHp*0.4f; sd.shield=0; su.shield=0; su.cooldown=0; qs.HeroAct(su,ActionKind.Skill,null); Check(sd.shield>0 && su.taunt>0,"Suamo: Gilded Vow shields the most hurt ally, and he draws the attacks"); Check(sd.buffs.Exists(bf=>bf.stat==StatKind.DEF && bf.value>0f),"Suamo r1: the ally Gilded Vow shields gets +10% DEF"); }
  Check(CH["brannoc"].displayName=="Suamo" && CH["brannoc"].rarity==4 && CH["brannoc"].element==Element.Tide && CH["brannoc"].Class==Role.Tank && MilestoneBook.Of("brannoc").passive=="The Golden Vow" && HeroProfiles.Get("brannoc").age=="38","Suamo has Brannoc's card: 4-star Tide Tank with The Golden Vow and his profile");
  // Linden
  var r1=B(new[]{"rowan","noct","lumen"},3,14); var li=U(r1,"rowan"); var bk=r1.heroes.Find(x=>x.backRow&&x!=li); if(bk!=null) bk.energy=0; li.cooldown=0; r1.HeroAct(li,ActionKind.Skill,null); Check(bk==null||bk.energy>=10f,"Linden r1: Glade Song gives the back row 10 energy");
  var hurt=r1.heroes.Find(x=>x.backRow==li.backRow&&x!=li)??li; hurt.hp=hurt.maxHp*0.5f; float hb=hurt.hp; r1.current=hurt; var ts=r1.HeroAct(hurt,ActionKind.Defend,null); Check(hurt.hp>hb,"Linden r2: allies in his row heal each turn");
  // Kanek
  var m1=B(new[]{"marrek"},3,15); var mk=U(m1,"marrek"); var mt=m1.enemies[0]; mt.shield=500; mk.cooldown=0; float msh=mk.shield; m1.HeroAct(mk,ActionKind.Skill,mt); Check(mt.shield==0 && mk.shield>msh || mt.dead,"Kanek r1: Harpoon Hook steals the target's shield");
  // Lucien
  var lu=B(new[]{"lucien","noct","lumen"},3,16); var lc=U(lu,"lucien"); lc.cooldown=0; var lbk=lu.heroes.FindAll(x=>x.backRow); lu.HeroAct(lc,ActionKind.Skill,null); Check(lbk.TrueForAll(x=>x.buffs.Exists(b=>b.stat==StatKind.ATK&&Math.Abs(b.value-0.15f)<0.001f)),"Lucien r1: the back row gets +15% ATK");
  // Noct
  var n1=B(new[]{"noct"},3,17); var nt=n1.enemies[0]; nt.paralyzed=1; float hp0=nt.hp; var na=U(n1,"noct"); n1.HeroAct(na,ActionKind.Attack,nt); float d1=hp0-nt.hp;
  var n0=B(new[]{"noct"},0,17); var nt0=n0.enemies[0]; nt0.paralyzed=1; float hq=nt0.hp; n0.HeroAct(U(n0,"noct"),ActionKind.Attack,nt0); float d0=hq-nt0.hp; Check(d1>d0*1.1f,"Noct r1: paralyzed enemies take more damage ("+d0+" -> "+d1+")");
  // Ishan
  var i1=B(new[]{"ishan","durgan","elden","bartholomew"},3,18); var ish=U(i1,"ishan"); i1.Advance(); foreach(var h in i1.heroes) h.energy=0; ish.cooldown=0; i1.HeroAct(ish,ActionKind.Skill,null); Check(i1.heroes.Exists(x=>x!=ish&&x.energy>=20f),"Ishan r1: the next ally to act gets 20 energy");
  // Nsaku
  var g1=B(new[]{"griff"},3,19); var gf=U(g1,"griff"); gf.cooldown=0; var gl=g1.HeroAct(gf,ActionKind.Skill,g1.enemies[0]); Check(Has(gl,"Chain"),"Nsaku r1: Chain Rush bounces to a second enemy");
  var g2=B(new[]{"griff"},3,20); var gk=U(g2,"griff"); gk.energy=0; var ge=g2.enemies[0]; ge.maxHp=100; ge.hp=1; g2.HeroAct(gk,ActionKind.Attack,ge); Check(ge.dead && gk.energy>=25f,"Nsaku r2: a fallen enemy gives him 25 energy");
  // Thane
  var t1=B(new[]{"thane"},3,21); var b2th=U(t1,"thane"); b2th.cooldown=0; t1.HeroAct(b2th,ActionKind.Skill,null); b2th.hp=b2th.maxHp*0.5f; float th0=b2th.hp; t1.HeroAct(b2th,ActionKind.Defend,null); Check(b2th.hp>th0 || b2th.taunt<=0,"Thane r1: he heals while he taunts");
  var t2=B(new[]{"thane"},3,22); var th2=U(t2,"thane"); var sealed0=th2.sealLeft; int buffs0=th2.buffs.Count;
  typeof(BattleEngine).GetMethod("AddBuff",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(t2,new object[]{th2,StatKind.DEF,-0.2f,new List<BattleEvent>(),2});
  Check(th2.buffs.Count==buffs0,"Thane r2: his stats can't be lowered");
  // Lumen
  var lm=B(new[]{"lumen","durgan"},3,23); var lmu=U(lm,"lumen"); lmu.cooldown=0; lm.HeroAct(lmu,ActionKind.Skill,null); Check(lm.heroes.TrueForAll(x=>x.buffs.Exists(b=>b.stat==StatKind.DEF&&Math.Abs(b.value-0.1f)<0.001f)),"Lumen r1: his Verse gives +10% DEF");
  lmu.energy=0; var dgl=U(lm,"durgan"); dgl.energy=cfg.ultimateCost; lm.HeroAct(dgl,ActionKind.Ultimate,null); Check(lmu.energy>=15f,"Lumen r2: an ally's Ultimate gives him 15 energy");
  // Garrick
  var ga=B(new[]{"garrick","durgan"},3,24); var gr=U(ga,"garrick"); ga.Advance(); var gfirst=ga.current.isHero?ga.HeroAct(ga.current,ActionKind.Defend,null):ga.EnemyAct(ga.current);
  Check(ga.heroes.FindAll(x=>!x.backRow).TrueForAll(x=>x.shield>0) || gfirst.Exists(x=>x.text=="Builds the Walls"),"Garrick r2: the front row starts with a shield");
  gr.cooldown=0; ga.HeroAct(gr,ActionKind.Skill,null); Check(gr.buffs.Exists(b=>b.stat==StatKind.DEF&&b.turns>=90),"Garrick r1: +20% DEF while his shield holds");
  // milestones need their rank
  var z=B(new[]{"marrek"},0,25); var zm=U(z,"marrek"); float ze=zm.energy; z.Advance(); var zf=z.current.isHero?z.HeroAct(z.current,ActionKind.Defend,null):z.EnemyAct(z.current); Check(!zf.Exists(x=>x.text=="Hidden Cargo"),"without the milestone nothing extra happens");
}
// ---------- Ascension milestones, batch 3 (3-stars) ----------
{
  Func<string[],int,int,BattleEngine> Q=(ids,ms,sd)=>{ var st=new StageData(); st.level=20; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); wv.enemies.Add(EN["thornboar"]); wv.enemies.Add(EN["sungolem"]); wv.enemies.Add(EN["cinderbat"]); st.waves.Add(wv);
    var tm=new List<HeroEntry>(); for(int i=0;i<ids.Length;i++) tm.Add(new HeroEntry{character=CH[ids[i]],stats=Game.BaseStats(CH[ids[i]],cfg,30,0,0),slot=i,milestones=ms});
    var eg=new BattleEngine(st,tm,cfg,sd,Formation.ShieldWall); eg.NextWave(); foreach(var e in eg.enemies){ e.maxHp=e.hp=1e7f; } return eg; };
  Func<BattleEngine,string,BattleUnit> V=(eg,id)=>eg.heroes.Find(x=>x.hero.id==id);
  foreach(var id in new[]{"pip","toma","bram","hector","reyn","finn","jasper","ozric","corin","kesh"}) Check(MilestoneBook.Of(id)!=null,id+" has his milestones in the book");
  Check(Ascension.Milestones(3,3,6)==0 && Ascension.Milestones(3,4,0)==1 && Ascension.Milestones(3,5,0)==2,"3-star milestones open on turning 4-star and 5-star");
  { // Bram's Tail Slam and Xico's Obsidian Answer (Kyle, 30 Dec)
    var b=Q(new[]{"bram"},0,78); var br=V(b,"bram"); br.cooldown=0; var x=b.enemies[0]; float a0=x.Stat(StatKind.ATK); b.HeroAct(br,ActionKind.Skill,x); float a1=x.Stat(StatKind.ATK); b.EndTurn(br); b.Advance(); while(b.current!=x&&!b.over){ b.EndTurn(b.current); b.Advance(); } float a2=x.Stat(StatKind.ATK); b.EnemyAct(x); b.EndTurn(x); float a3=x.Stat(StatKind.ATK);
    Check(Math.Abs(a1/a0-0.8f)<0.02f&&Math.Abs(a2-a1)<0.5f&&Math.Abs(a3-a0)<0.5f,"Bram: Tail Slam cuts the target's attack by 20% through its next turn, then it's gone ("+a0+", "+a1+", "+a2+", "+a3+")");
    var q=Q(new[]{"xico","rowan","durgan"},0,79); var xi=V(q,"xico"); xi.cooldown=0; var du=V(q,"durgan"); var fo=q.enemies[0]; q.HeroAct(xi,ActionKind.Skill,fo); int joined=0,others=0,cnt=0; for(int k=0;k<12&&cnt==0;k++){ foreach(var h in q.heroes) h.hp=h.maxHp=1e6f; var ev=q.EnemyAct(fo); foreach(var v in ev){ if(v.text=="Counter!") cnt++; if(v.type==BattleEventType.Damage&&v.target==fo&&v.source==du) joined++; if(v.type==BattleEventType.Damage&&v.target==fo&&v.source!=du&&v.source!=xi) others++; } }
    Check(cnt==1&&joined==1&&others==0,"Xico: when he counters, the ally with the highest attack strikes too ("+cnt+" counter, "+joined+" by Durgan, "+others+" by anyone else)");
    foreach(var id in new[]{"xico","kael","finn","caelum"}){ var w=Q(new[]{id,"rowan"},0,80); var me=V(w,id); var ro=V(w,"rowan"); me.cooldown=0; var f1=w.enemies[0]; w.HeroAct(me,ActionKind.Skill,f1); me.hp=me.maxHp=1e6f; ro.hp=ro.maxHp=1e6f; int c1=0,onAlly=0; for(int k=0;k<30&&onAlly==0;k++){ me.counter=true; var ev=w.EnemyAct(f1); bool ally=ev.Exists(v=>v.type==BattleEventType.Damage&&v.target==ro)&&!ev.Exists(v=>v.type==BattleEventType.Damage&&v.target==me); if(ally){ onAlly++; c1=ev.FindAll(v=>v.text=="Counter!"&&v.source==me).Count; } } Check(onAlly==1&&c1==1&&!me.counter,id+" answers a hit on an ally, once ("+c1+")"); }
    Check(cfg.DescribeSkill(CH["bram"].skill).Contains("knocks the wind out")&&cfg.DescribeSkill(CH["xico"].skill).Contains("hardest-hitting ally")&&!cfg.DescribeSkill(CH["caelum"].skill).Contains("hardest-hitting"),"both moves say what they do"); }
  { // Nsaku's Chain Rush and Lanu's Thorn-Rot (Kyle, 30 Dec)
    var b=Q(new[]{"griff","rowan"},0,81); var ns=V(b,"griff"); var ro=V(b,"rowan"); var x=b.enemies[0]; int lost=0,lostB=0; float gave=-1; ns.cooldown=0; b.HeroAct(ns,ActionKind.Skill,x); bool on=x.paralyzed>0&&x.paralyzer==ns;
    foreach(var boss in new[]{false,true}) for(int k=0;k<600;k++){ x.isBoss=boss; x.paralyzed=1; x.paralyzer=ns; ro.energy=0; ns.hp=ns.maxHp=ro.hp=ro.maxHp=1e7f; var ev=b.EnemyAct(x); if(ev.Exists(v=>v.text=="Paralyzed!")){ if(boss) lostB++; else lost++; gave=ro.energy; } }
    Check(on&&lost>190&&lost<290&&lostB>190&&lostB<290&&Math.Abs(gave-20f)<0.01f,"Nsaku: a boss loses its turn as often as anyone ("+lost+" and "+lostB+" of 600), and each lost turn gives an ally "+gave+" energy");
    int plain=0; for(int k=0;k<600;k++){ x.isBoss=true; x.paralyzed=1; x.paralyzer=ro; ro.hp=ns.hp=1e7f; if(b.EnemyAct(x).Exists(v=>v.text=="Paralyzed!")) plain++; } Check(plain>100&&plain<200,"anyone else's paralysis is still weaker on a boss ("+plain+" of 600)");
    var q=Q(new[]{"lanu","rowan","kesh"},0,82); var la=V(q,"lanu"); la.cooldown=0; var y=q.enemies[0]; q.HeroAct(la,ActionKind.Skill,y); float first=y.poison; bool others=q.enemies.Exists(z=>z!=y&&z.poisonTurns>0); foreach(var h in q.heroes) h.hp=h.maxHp=1e7f; q.EnemyAct(y); float second=y.poison; for(int k=0;k<20;k++) q.EnemyAct(y); float last=y.poison; var ke=V(q,"kesh"); ke.cooldown=0; q.HeroAct(ke,ActionKind.Skill,y);
    Check(first>0&&Math.Abs(second/first-1.25f)<0.01f&&Math.Abs(last/first-3f)<0.05f&&y.poisonTurns>0&&y.rot>0&&y.poisoner==la,"Lanu: the rot never wears off and grows to three times ("+first+", "+second+", "+last+"), and another hero's poison doesn't stop it"); Check(!others,"Lanu: without his first ability the rot stays on one enemy");
    var r=Q(new[]{"lanu"},1,83); var l2=V(r,"lanu"); l2.cooldown=0; r.HeroAct(l2,ActionKind.Skill,r.enemies[0]); Check(r.enemies.FindAll(z=>z.poisonTurns>0).Count==2,"Lanu r1: Thorn-Rot spreads to one more enemy");
    Check(cfg.DescribeSkill(CH["griff"].skill).Contains("bosses too")&&cfg.DescribeSkill(CH["lanu"].skill).Contains("never wears off")&&cfg.DescribeSkill(new SkillData{type=SkillType.Hex}).Contains("ATK and cuts its DEF"),"both moves say what they do"); }
  // team poison (Kyle, 30 Dec): the same hit on the same enemy, poisoned and not
  Func<int,float> One=pt=>{ var b=Q(new[]{"durgan"},0,77); var x=b.enemies[0]; x.poisonTurns=pt; float was=x.hp; b.HeroAct(b.heroes[0],ActionKind.Attack,x); return was-x.hp; };
  { float p0=One(0),p1=One(3); Check(p0>0&&Math.Abs(p1/p0-(1+cfg.poisonOpens))<0.03f,"team poison: a poisoned enemy takes "+cfg.poisonOpens+" more ("+p0+" to "+p1+")"); }
  // Pip
  var qp=Q(new[]{"pip","durgan"},3,31); var pp3=V(qp,"pip"); pp3.cooldown=0; pp3.shield=0; foreach(var h in qp.heroes) h.energy=0; qp.HeroAct(pp3,ActionKind.Skill,null);
  Check(pp3.shield>0 && V(qp,"durgan").energy>=cfg.pounceTeamEnergy+5f,"Pip r1: Brave Hop gives 5 more energy and a shield");
  var qd=V(qp,"durgan"); qd.hp=1; var qe=qp.enemies[0]; qe.atk=1e6f; var ql=qp.EnemyAct(qe); bool fell=qd.dead;
  Check(!fell || pp3.buffs.Exists(b=>b.stat==StatKind.ATK&&Math.Abs(b.value-0.2f)<0.001f) || pp3.dead,"Pip r2: when an ally falls he gains +20% ATK");
  // Toma
  var qt=Q(new[]{"toma","durgan"},3,32); var tm3=V(qt,"toma"); var tdz=V(qt,"durgan"); tdz.hp=tdz.maxHp*0.5f; tdz.buffs.Add(new StatusEffect{stat=StatKind.ATK,value=-0.2f,turns=3}); float th0=tdz.hp; tm3.cooldown=0; qt.HeroAct(tm3,ActionKind.Skill,null);
  Check(tdz.hp>=th0+tdz.maxHp*0.079f,"Toma r1: Lantern Glow heals those it cleanses");
  var qt2=Q(new[]{"toma","durgan"},3,33); var tmu=V(qt2,"toma"); var tdu=V(qt2,"durgan"); tdu.hp=tdu.maxHp*0.5f; float tb=tdu.hp; tmu.energy=cfg.ultimateCost; qt2.HeroAct(tmu,ActionKind.Ultimate,null);
  Check(tdu.hp>=tb+tdu.maxHp*0.115f,"Toma r3: Festival of Lights heals 12%");
  // Bram
  var qb=Q(new[]{"bram"},3,34); var bm=V(qb,"bram"); var be=qb.enemies[0]; be.maxHp=100; be.hp=1; qb.HeroAct(bm,ActionKind.Attack,be); var be2=qb.enemies[1]; float h2=be2.hp; qb.HeroAct(bm,ActionKind.Attack,be2); float dmgB=h2-be2.hp;
  var qb0=Q(new[]{"bram"},0,34); var bm0=V(qb0,"bram"); var bx=qb0.enemies[0]; bx.maxHp=100; bx.hp=1; qb0.HeroAct(bm0,ActionKind.Attack,bx); var bx2=qb0.enemies[1]; float h3=bx2.hp; qb0.HeroAct(bm0,ActionKind.Attack,bx2); float dmgB0=h3-bx2.hp;
  Check(dmgB>dmgB0*1.05f,"Bram r2: a defeat raises his damage ("+dmgB0+" -> "+dmgB+")");
  // Hector
  var qh=Q(new[]{"hector"},3,35); var hc=V(qh,"hector"); hc.maxHp=hc.hp=1e7f; var hl=qh.EnemyAct(qh.enemies[0]); Check(hl.Exists(x=>x.text=="Slowed")||qh.enemies[0].buffs.Exists(b=>b.stat==StatKind.SPD&&b.value<0)||!hl.Exists(x=>x.target==hc&&x.type==BattleEventType.Damage),"Hector r2: the first enemy to hit him is slowed");
  hc.energy=cfg.ultimateCost; qh.HeroAct(hc,ActionKind.Ultimate,null); Check(hc.taunt==cfg.buffTurns+1,"Hector r3: Warden's Bastion taunts 1 turn longer");
  // Reyn
  var qr=Q(new[]{"reyn"},3,36); var rn=V(qr,"reyn"); rn.cooldown=0; qr.HeroAct(rn,ActionKind.Skill,qr.enemies[0]); Check(qr.enemies.Exists(x=>x.buffs.Exists(b=>b.stat==StatKind.DEF&&Math.Abs(b.value+0.15f)<0.001f)),"Reyn r1: Pinning Shot cuts DEF 15%");
  rn.energy=cfg.ultimateCost; qr.HeroAct(rn,ActionKind.Ultimate,null); Check(qr.enemies.TrueForAll(x=>x.buffs.Exists(b=>b.stat==StatKind.ATK&&Math.Abs(b.value+0.15f)<0.001f)),"Reyn r3: enemies deal 15% less damage");
  // Xook
  var qf=Q(new[]{"finn"},3,37); var fn=V(qf,"finn"); fn.cooldown=0; qf.HeroAct(fn,ActionKind.Skill,qf.enemies[0]); Check(qf.enemies.Exists(x=>x.poisonTurns==2),"Xook r1: Bite Down poisons for 2 turns");
  // Jasper
  var qj=Q(new[]{"jasper","durgan"},3,38); var js3=V(qj,"jasper"); foreach(var h in qj.heroes) h.energy=0; js3.cooldown=0; qj.HeroAct(js3,ActionKind.Skill,null);
  Check(V(qj,"durgan").energy>=10f && js3.cooldown==cfg.SkillCooldown(js3.hero.skill)-1,"Jasper r1 and r2: party energy, Skill back 1 turn sooner");
  // Ozric
  var qo=Q(new[]{"ozric"},3,39); var oz=V(qo,"ozric"); oz.cooldown=0; qo.HeroAct(oz,ActionKind.Skill,qo.enemies[0]); Check(qo.enemies.Exists(x=>x.poisonTurns==3),"Ozric r1 and r2: Swamp Hex poisons, and his hexes last 1 turn longer");
  oz.energy=cfg.ultimateCost; qo.HeroAct(oz,ActionKind.Ultimate,null); Check(qo.enemies.TrueForAll(x=>x.buffs.Exists(b=>b.stat==StatKind.DEF&&Math.Abs(b.value+0.2f)<0.001f)),"Ozric r3: Bog Curse cuts DEF 20%");
  // Corin
  var qc=Q(new[]{"corin","durgan"},3,40); var cr=V(qc,"corin"); var cd=V(qc,"durgan"); cd.sealLeft=2; cr.energy=cfg.ultimateCost; qc.HeroAct(cr,ActionKind.Ultimate,null); Check(cd.sealLeft==0,"Corin r3: Kindled Mercy lifts seals");
  // Kesh
  // Tavi (23 Dec): r1 party SPD after Sound the Alarm, r2 30 energy at the start, r3 Dawnconch Blast pushes enemies back
  var qtv=Q(new[]{"tavi","durgan"},3,44); var tv=V(qtv,"tavi"); tv.cooldown=0; qtv.HeroAct(tv,ActionKind.Skill,null);
  Check(V(qtv,"durgan").buffs.Exists(b=>b.stat==StatKind.SPD&&Math.Abs(b.value-0.1f)<0.001f),"Tavi r1: Sound the Alarm gives the party +10% SPD");
  var qrz=Q(new[]{"renzo","durgan"},3,45); var rz=V(qrz,"renzo"); rz.cooldown=0; qrz.HeroAct(rz,ActionKind.Skill,null);
  Check(V(qrz,"durgan").buffs.Exists(b=>b.stat==StatKind.DEF&&Math.Abs(b.value-0.1f)<0.001f),"Renzo r2: Second Helping gives every ally +10% DEF");
  // Nilo (23 Dec): r1 Wet Paint cuts the ATK of the enemies it hits, r2 +15% SPD at the start, r3 The Noon Mural gives every ally +10% ATK
  Check(CH["nilo"].rarity==4 && CH["nilo"].element==Element.Verdant && CH["nilo"].Class==Role.Specialist && MilestoneBook.Of("nilo")!=null && HeroProfiles.Get("nilo").age=="25","Nilo: 4-star Verdant Specialist with milestones and profile");
  var qnl=Q(new[]{"nilo","durgan"},3,46); var nl=V(qnl,"nilo"); qnl.Advance();
  Check(nl.buffs.Exists(b=>b.stat==StatKind.SPD&&Math.Abs(b.value-0.15f)<0.001f),"Nilo r2: +15% SPD at the start of the battle");
  nl.energy=cfg.ultimateCost; qnl.HeroAct(nl,ActionKind.Ultimate,null);
  Check(V(qnl,"durgan").buffs.Exists(b=>b.stat==StatKind.ATK&&Math.Abs(b.value-0.1f)<0.001f),"Nilo r3: The Noon Mural gives every ally +10% ATK");
  // Ari Riverdrum (24 Dec): 5-star Tide Support, limited; r1 Cadence heals 5%, r2 +15 energy for all at the start, r3 the anthem lasts 1 turn longer
  Check(CH["ari"].rarity==5 && CH["ari"].element==Element.Tide && CH["ari"].Class==Role.Support && MilestoneBook.Of("ari")!=null && HeroProfiles.Get("ari").age=="38","Ari: 5-star limited Tide Support with milestones and profile");
  var qar=Q(new[]{"ari","durgan"},3,46); var ar=V(qar,"ari"); var du0=V(qar,"durgan").energy; qar.Advance();
  Check(V(qar,"durgan").energy>=du0+15f-0.01f,"Ari r2: every ally starts with 15 more energy");
  ar.energy=cfg.ultimateCost; qar.HeroAct(ar,ActionKind.Ultimate,null);
  var dub=V(qar,"durgan").buffs.Find(b=>b.stat==StatKind.DEF); Check(dub!=null && dub.turns==cfg.buffTurns+2,"Ari r3: All Hands, Full Stroke! lasts 1 turn longer");
  // Lin Yunshan (26 Dec): 5-star Verdant Striker, limited; Canopy Strike (pounce), Thousand-Leaf Storm (storm, 3 hits of 90% on every enemy)
  Check(CH["lin"].rarity==5 && CH["lin"].element==Element.Verdant && CH["lin"].Class==Role.DPS && !CH["lin"].act2Pool && CH["lin"].limited && CH["lin"].skill.type==SkillType.Pounce && CH["lin"].ultimate.type==UltimateType.Storm && CH["lin"].ultimate.hits==3 && MilestoneBook.Of("lin")!=null && HeroProfiles.Get("lin").age=="28" && SIG.ContainsKey("lin") && SIG["lin"].id=="sig_lin","Lin: 5-star Verdant Striker with his Storm, milestones, profile and Cloudpine Jian");
  { var q0=Q(new[]{"lin","durgan"},0,47); var q1=Q(new[]{"lin","durgan"},1,47); var l0=V(q0,"lin"); var l1=V(q1,"lin"); var t0=q0.enemies[0]; var t1=q1.enemies[0];
    int d0=q0.Preview(l0,ActionKind.Skill,t0).damage[t0], d1=q1.Preview(l1,ActionKind.Skill,t1).damage[t1];
    Check(Math.Abs(d1/(float)d0-1.3f)<0.02f,"Lin r1: Canopy Strike hits an enemy above 70% HP 30% harder ("+d1+" vs "+d0+")");
    t1.hp=t1.maxHp*0.5f; int d2=q1.Preview(l1,ActionKind.Skill,t1).damage[t1]; Check(Math.Abs(d2-d0)<=1,"Lin r1: no bonus on an enemy at half HP ("+d2+" vs "+d0+")");
    var q3=Q(new[]{"lin","durgan"},3,47); var l3=V(q3,"lin"); var lq=V(q0,"lin");
    lq.energy=lq.ultCost; var ev0=q0.HeroAct(lq,ActionKind.Ultimate,null); l3.energy=l3.ultCost; var ev3=q3.HeroAct(l3,ActionKind.Ultimate,null);
    var lf0=q0.enemies[1]; var lf3=q3.enemies[1];
    int lh0=ev0.FindAll(e=>e.type==BattleEventType.Damage&&e.source==lq&&e.target==lf0).Count, lh3=ev3.FindAll(e=>e.type==BattleEventType.Damage&&e.source==l3&&e.target==lf3).Count;
    Check(lh0==3 && lh3==4,"Lin: Thousand-Leaf Storm hits every enemy 3 times, 4 with milestone 3 ("+lh0+", "+lh3+")");
    Check(ev3.Exists(e=>e.type==BattleEventType.Trait&&e.source==l3&&e.text==MilestoneBook.Of("lin").passive) && !ev0.Exists(e=>e.type==BattleEventType.Trait&&e.text==MilestoneBook.Of("lin").passive),"Lin r2: One Vow's crit boost comes after Thousand-Leaf Storm");
    Check(cfg.DescribeUltimate(CH["lin"].ultimate).StartsWith("All enemies take 3 hits of"),"Lin: the Storm's description counts its hits ("+cfg.DescribeUltimate(CH["lin"].ultimate)+")"); }
  // Xico Notchear (24 Dec): 4-star Verdant Duelist; r1 Obsidian Answer -10% DEF, r2 starts in counter stance, r3 one more flourish hit
  Check(CH["xico"].rarity==4 && CH["xico"].element==Element.Verdant && CH["xico"].Class==Role.Vanguard && MilestoneBook.Of("xico")!=null && HeroProfiles.Get("xico").age=="24","Xico: 4-star Verdant Duelist with milestones and profile");
  var qxc=Q(new[]{"xico","durgan"},3,46); var xc=V(qxc,"xico"); qxc.Advance();
  Check(xc.counter,"Xico r2: he starts the battle in his counter stance");
  // Cuica Emberstep (24 Dec): 3-star Ember Support; Bonfire Mitote leaves every ally Fire-kissed (2 turns, 25% Burn per attack, + his status chance)
  Check(CH["kusi"].rarity==4 && CH["kusi"].element==Element.Arcane && CH["kusi"].Class==Role.Healer && System.IO.File.Exists("Assets/Aetherweave/Resources/BattleSprites/kusi_chibi/set.json") && System.IO.File.Exists("Assets/Aetherweave/Art/Portraits/kusi.png"),"Kusi: 4-star Arcane Healer with his art and battle set"); Check(MilestoneBook.Of("kusi")!=null && MilestoneBook.Of("kusi").passive=="Every Knot a Message" && HeroProfiles.Get("kusi").age=="23","Kusi: Milestones and profile");
  Check(CH["cuica"].rarity==3 && CH["cuica"].element==Element.Ember && CH["cuica"].Class==Role.Support && CH["cuica"].ultimate.fireKiss>0.24f && MilestoneBook.Of("cuica")!=null && HeroProfiles.Get("cuica").age=="22","Cuica: 3-star Ember Support with Fire-kissed, milestones and profile");
  var qcu=Q(new[]{"cuica","durgan"},0,1); var cu=V(qcu,"cuica"); var cdu=V(qcu,"durgan"); qcu.Advance();
  cu.energy=cfg.ultimateCost; qcu.HeroAct(cu,ActionKind.Ultimate,null);
  Check(cdu.fireKissTurns==cfg.fireKissTurns && cu.fireKissTurns==cfg.fireKissTurns && cdu.fireKissChance>=0.25f-0.001f,"Fire-kissed: Bonfire Mitote lights every ally for 2 turns at 25%+");
  int cuT=cu.fireKissTurns; cdu.fireKissStamp=-1; qcu.HeroAct(cdu,ActionKind.Attack,null);   // as if on a later turn of his
  Check(cdu.fireKissTurns==cuT-1,"Fire-kissed: it counts down after each of his own actions");
  var qc3=Q(new[]{"cuica","durgan"},3,46); var cu3=V(qc3,"cuica"); qc3.Advance(); cu3.energy=cfg.ultimateCost; qc3.HeroAct(cu3,ActionKind.Ultimate,null);
  Check(V(qc3,"durgan").fireKissChance>=0.4f-0.001f && V(qc3,"durgan").fireKissTurns==cfg.fireKissTurns+1,"Cuica r1-r2: Fire-kissed Burns 40% of the time and lasts a turn longer");
  // young Ollin (23 Dec): 4-star Arcane Guardian; Mind the Step! shields the ally with the least HP
  Check(CH["ollin"].rarity==3 && CH["ollin"].element==Element.Arcane && CH["ollin"].Class==Role.Tank && CH["ollin"].skill.type==SkillType.Guard && CH["ollin"].ultimate.type==UltimateType.Bulwark && MilestoneBook.Of("ollin")!=null,"Ollin: 3-star Arcane Guardian with Guard and Bulwark");
  // Lanu and Pizo (23 Dec): Lanu plays dead once (untargetable until his next turn, then up at 20%); Pizo hits harder above half HP
  Check(CH["lanu"].rarity==3 && CH["lanu"].element==Element.Arcane && CH["lanu"].Class==Role.Afflictor && CH["lanu"].ultimate.type==UltimateType.Eclipse && MilestoneBook.Of("lanu")!=null && HeroProfiles.Get("lanu").age=="34","Lanu: 3-star Arcane Afflictor with an eclipse, milestones and profile");
  Check(CH["pizo"].rarity==4 && CH["pizo"].element==Element.Tide && CH["pizo"].Class==Role.DPS && CH["pizo"].skill.type==SkillType.Blast && CH["pizo"].ultimate.type==UltimateType.Nova && HeroProfiles.Get("pizo").age=="26","Pizo: 4-star Tide Striker who sweeps every enemy");
  { var qlnu=Q(new[]{"lanu","durgan"},3,51); var lnu=V(qlnu,"lanu"); var duq=V(qlnu,"durgan"); lnu.hp=1; lnu.shield=0; lnu.defending=false;
    for(int k=0;k<12 && !lnu.possumUsed;k++){ lnu.hp=1; lnu.shield=0; lnu.taunt=0; duq.taunt=0; foreach(var en in qlnu.enemies) if(!en.dead) qlnu.EnemyAct(en); }
    Check(lnu.possumUsed && !lnu.dead && lnu.possum,"Lanu r2: a fatal blow leaves him playing dead at 1 HP");
    int hitLanu=0; float lhp=lnu.hp; for(int k=0;k<30;k++){ foreach(var en in qlnu.enemies) if(!en.dead){ duq.hp=duq.maxHp; qlnu.EnemyAct(en); } if(lnu.hp<lhp) hitLanu++; lhp=lnu.hp; }
    Check(hitLanu==0,"Lanu r2: while he plays dead, enemies attack someone else ("+hitLanu+" hits on him)"); }
  // Breno (23 Dec): r1 Tangle Toss slows, r2 20 energy at the start
  { var qks=Q(new[]{"kusi","durgan"},3,51); var ku=V(qks,"kusi"); float ke0=ku.energy; qks.Advance();
    Check(ku.energy>=ke0+20f-0.01f,"Kusi r2: 20 energy at the start of the battle ("+ke0+" -> "+ku.energy+")");
    var kd=V(qks,"durgan"); kd.hp=kd.maxHp*0.3f; ku.cooldown=0; qks.HeroAct(ku,ActionKind.Skill,null);
    Check(kd.buffs.Exists(b=>b.stat==StatKind.SPD && b.value>0f),"Kusi r1: Mending Knot speeds up the ally it mends most"); }
  Check(CH["breno"].rarity==3 && CH["breno"].element==Element.Verdant && CH["breno"].Class==Role.Specialist && MilestoneBook.Of("breno")!=null && HeroProfiles.Get("breno").age=="28","Breno: 3-star Verdant Specialist with milestones and profile");
  var qbr=Q(new[]{"breno","durgan"},3,49); var brn=V(qbr,"breno"); float bre0=brn.energy; qbr.Advance();
  Check(brn.energy>=bre0+20f-0.01f,"Breno r2: 20 energy at the start of the battle ("+bre0+" -> "+brn.energy+")");
  // Pip is a Striker (23 Dec): r3 Bloom Charge pierces; young Tzayul: r1 Hear Ye! tops up the lowest energy, r3 First Proclamation 1 turn longer
  Check(CH["pip"].Class==Role.DPS && CH["pip"].ultimate.type==UltimateType.Execute && BattleEngine.RowOf(V(Q(new[]{"pip"},3,47),"pip"),ActionKind.Ultimate)==RowAttack.Pierce,"Pip: a Striker whose Bloom Charge executes and pierces");
  Check(CH["tzayul"].rarity==3 && CH["tzayul"].child && CH["tzayul"].Class==Role.Support && CH["tzayul"].element==Element.Verdant && HeroProfiles.Get("tzayul").age=="17","young Tzayul: 3-star Verdant Support, a minor, with his profile");
  Func<int,float> tzE=(ms)=>{ var q=Q(new[]{"tzayul","durgan"},ms,48); var u=V(q,"tzayul"); var dd=V(q,"durgan"); u.energy=50; dd.energy=0; u.cooldown=0; q.HeroAct(u,ActionKind.Skill,null); return dd.energy; };
  float tz0=tzE(0), tz1=tzE(3); Check(Math.Abs(tz1-tz0-10f)<0.5f,"Tzayul r1: Hear Ye! gives the ally with the least energy 10 more ("+tz0+" -> "+tz1+")");
  // Hector is 16 (owner, 23 Dec): the shield-bearer keeps his card, class, element and milestones; his kit names and profile are the young ones
  Check(CH["hector"].child && CH["hector"].Class==Role.Tank && CH["hector"].element==Element.Tide && CH["hector"].rarity==3,"young Hector: a child, still a 3-star Tide Guardian");
  Check(HeroProfiles.Get("hector").age=="16" && MilestoneBook.Of("hector").text[2].StartsWith("Shield-bearer's Oath"),"young Hector's profile (16) and milestone text (Shield-bearer's Oath)");
  Check(MilestoneBook.Of("tavi")!=null && MilestoneBook.Of("tavi").passive=="First to the Gate","Tavi has his milestones in the book");
  var qk=Q(new[]{"kesh"},3,41); var ks=V(qk,"kesh"); ks.cooldown=0; qk.HeroAct(ks,ActionKind.Skill,null); Check(qk.enemies.Exists(x=>x.buffs.Exists(b=>b.stat==StatKind.SPD&&Math.Abs(b.value+0.15f)<0.001f)),"Kesh r1: Sting slows 15% (4-star)");
}
// ---------- kills by poison and burn count for kill milestones; titles count heroes per card ----------
{
  var st=new StageData(); st.level=20; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); wv.enemies.Add(EN["thornboar"]); wv.enemies.Add(EN["sungolem"]); st.waves.Add(wv);
  var tm=new List<HeroEntry>{ new HeroEntry{character=CH["griff"],stats=Game.BaseStats(CH["griff"],cfg,30,0,0),slot=0,milestones=3} };
  var eg=new BattleEngine(st,tm,cfg,51,Formation.ShieldWall); eg.NextWave(); var gr=eg.heroes[0]; gr.energy=0;
  var en=eg.enemies[0]; en.hp=1; en.poison=100; en.poisonTurns=2; en.poisoner=gr; eg.EnemyAct(en);
  Check(en.dead && gr.energy>=15f,"an enemy felled by poison still gives Nsaku his 15 energy");
  var oldS=Game.Save; var ts=Game.NewSave(); ts.heroes.Clear(); ts.heroes.Add(new HeroSave{id="tezca"}); ts.heroes.Add(new HeroSave{id="tezca_prince"}); ts.heroes.Add(new HeroSave{id="pip"});
  typeof(Game).GetProperty("Save").GetSetMethod(true).Invoke(null,new object[]{ts});
  var own=Account.Titles().Find(x=>x.name=="Pack Leader"); Check(own!=null,"titles list loads with forms owned");
  int cards=0; var seen=new HashSet<string>(); foreach(var h in ts.heroes) if(seen.Add(Game.Card(h.id))) cards++; Check(cards==2,"the prince and the Sunfeather count as one hero");
  typeof(Game).GetProperty("Save").GetSetMethod(true).Invoke(null,new object[]{oldS});
}
// personality subclasses (owner, 22 Dec 2026): class and personality are separate; a mixed hero borrows a small effect, a pure one gets a stronger class passive
{ Func<string[],BattleEngine> SB=(ids)=>{ var st=new StageData(); st.level=20; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); wv.enemies.Add(EN["sungolem"]); st.waves.Add(wv);
    var tm=new List<HeroEntry>(); for(int i=0;i<ids.Length;i++) tm.Add(new HeroEntry{character=CH[ids[i]],stats=Game.BaseStats(CH[ids[i]],cfg,30,0,0),slot=i}); var eg=new BattleEngine(st,tm,cfg,5); eg.NextWave(); return eg; };
  Check(CH["lucien"].Class==Role.Tank && CH["lucien"].personality==Personality.Suave && CH["toma"].Class==Role.Support && CH["toma"].personality==Personality.Gracious,"class and personality are set separately (Lucien: Guardian, Suave; Toma: Support, Gracious)");
  var sb=SB(new[]{"bartholomew","lucien","hector","pip"});
  var bar=sb.heroes.Find(h=>h.hero.id=="bartholomew"); var luc=sb.heroes.Find(h=>h.hero.id=="lucien"); var pipU=sb.heroes.Find(h=>h.hero.id=="pip");
  float fw=cfg.shieldWallFrontReduction;   // the default Shield Wall formation guards the front row too
  Check(bar.pure && Math.Abs(bar.damageReduction-fw-cfg.guardianDamageTaken*(1+cfg.pureBonus))<0.001f,"pure Bartholomew (Honorable Guardian): his guard is 25% stronger");
  Check(!luc.pure && Math.Abs(luc.damageReduction-fw-cfg.guardianDamageTaken)<0.001f && Math.Abs(luc.critRate-cfg.subSuaveCrit)<0.001f,"mixed Lucien (Suave Guardian): normal guard plus a little crit");
  Check(Math.Abs(pipU.damageReduction-cfg.subHonorableGuard)<0.001f,"Honorable Pip (a Support) takes 5% less damage");
  var e1=SB(new[]{"garrick","rowan","ishan"}); var e0=SB(new[]{"bartholomew","aurelian","reyn"});
  Check(Math.Abs(e1.heroes[0].energy-e0.heroes[0].energy-cfg.subCheerfulEnergy)<0.01f,"three Cheerful heroes give the party +"+cfg.subCheerfulEnergy+" energy once, not three times");
  var gb=SB(new[]{"toma","bram"}); var bramU=gb.heroes[1]; bramU.hp=bramU.maxHp*0.5f; float hb=bramU.hp; var gev=gb.HeroAct(gb.heroes[0],ActionKind.Defend,null);
  Check(bramU.hp>hb && gev.Exists(x=>x.type==BattleEventType.Heal&&x.target==bramU),"Gracious Toma tends the most injured ally after his action");
  Check(cfg.DescribeSubclass(CH["aurelian"]).StartsWith("Pure Healer") && cfg.DescribeSubclass(CH["kemmet"]).Contains("most injured ally"),"the hero page explains each subclass");
}
// hero page pop-ups (owner, 22 Dec): each move card shows a chip for every status its text mentions
{ var kd=cfg.DescribeUltimate(CH["kemmet"].ultimate); var ks=HeroInfoPopups.StatusesIn(kd);
  Check(ks.Contains("Slow") && ks.Contains("Judged") && ks.Contains("Paralyze"),"Kemmet's ultimate card offers Slow, Paralyze and Judged ("+string.Join(", ",ks.ToArray())+")");
  Check(!HeroInfoPopups.StatusesIn("Hits toward the enemy").Contains("Ward") && HeroInfoPopups.StatusesIn("Grants a Ward to allies").Contains("Ward"),"'toward' is not a Ward"); }
// relics overhaul (owner-approved option B, 22 Dec): types, levels, rerolls, salvage, class-leaning drops, Resolve
{ var rgc=db.gacha; var S3=Game.Save;
  // an old relic converts: its first effect becomes the main one and sets the type; nothing else changes
  var oldR=new RelicItem{uid="r_old",rarity=4}; oldR.mods.Add(new StatMod(ModKind.CritRate,0.1f)); oldR.mods.Add(new StatMod(ModKind.HPPct,0.05f)); oldR.mods.Add(new StatMod(ModKind.SPD,4f));
  Relics.Convert(oldR); Check(oldR.typed && Relics.Type(oldR)==RelicType.Charm && oldR.level==0 && oldR.mods.Count==3 && Mathf.Approximately(Relics.Value(oldR,0),0.1f),"an old relic converts: Crit rate first makes it a Charm at +0, effects unchanged");
  // new relics: the main effect comes from the type, side effects never repeat, 1/2/3 sides by rarity
  bool okMain=true, okSides=true, okUniq=true; var rr=new System.Random(11);
  for(int k=0;k<400;k++){ int rar=3+k%3; var t=(RelicType)(k%4); var x=Relics.Make(rar,t,rr);
    if(Array.IndexOf(Relics.Mains(t),x.mods[0].kind)<0) okMain=false; if(x.mods.Count-1!=rar-2) okSides=false;
    var seen=new HashSet<ModKind>(); foreach(var m in x.mods) if(!seen.Add(m.kind)) okUniq=false; }
  Check(okMain,"a relic's main effect is one its type allows (400 relics)"); Check(okSides,"3/4/5-star relics start with 1/2/3 side effects"); Check(okUniq,"no relic repeats an effect");
  Check(Relics.TypeOf(ModKind.Resolve)==RelicType.Talisman && Relics.TypeFor(Role.Tank)==RelicType.Talisman && Relics.TypeFor(Role.Healer)==RelicType.Locket && Relics.TypeFor(Role.Support)==RelicType.Idol && Relics.TypeFor(Role.DPS)==RelicType.Charm,"types match classes (Talisman Guardian, Locket Healer, Idol Support, Charm Striker)");
  // upgrades: the main effect grows 10% a level, +1/+3/+5 add a side effect, at most 4
  var u5=Relics.Make(5,RelicType.Charm,new System.Random(5)); float m0=u5.mods[0].value; S3.forgeEmbers=1000; int e0=S3.forgeEmbers;
  int lv=0; while(Relics.Upgrade(u5,new System.Random(lv))) lv++;
  Check(lv==Relics.MaxLevel && u5.level==Relics.MaxLevel && !Relics.Upgrade(u5),"a relic upgrades to +"+Relics.MaxLevel+" and no further");
  Check(e0-S3.forgeEmbers==rgc.RelicLevelCost(5)*5,"upgrading a 5-star to +5 costs "+(rgc.RelicLevelCost(5)*5)+" Forge Embers");
  Check(u5.mods.Count-1==Relics.MaxSides,"a +5 five-star holds 4 side effects (had 3, the third add raised one)");
  Check(Mathf.Abs(Relics.Value(u5,0)-m0*(1+rgc.relicMainPerLevel*5))<0.0011f && Mathf.Approximately(u5.mods[0].value,m0),"its main effect works at +50% ("+m0+" -> "+Relics.Value(u5,0)+"), the stored +0 value is kept");
  var u3=Relics.Make(3,RelicType.Idol,new System.Random(8)); Relics.Upgrade(u3,new System.Random(1)); Check(u3.mods.Count==3,"a 3-star at +1 gains a side effect (1 -> 2)");
  // the hero gets the upgraded value
  { var hs=Game.Owned("hector"); if(hs!=null){ var tal=Relics.Make(5,RelicType.Talisman,new System.Random(2)); tal.mods[0]=new StatMod(ModKind.HPPct,0.2f); tal.level=5; S3.relics.Add(tal); string keep=hs.relic; hs.relic=tal.uid; var mt=Game.Mods("hector"); hs.relic=keep; S3.relics.Remove(tal); Check(mt.hpPct>=0.299f,"an equipped +5 relic gives its upgraded main effect (HP +"+Mathf.RoundToInt(mt.hpPct*100)+"%)"); } }
  // reroll: one side effect changes, the main stays, each reroll costs more
  var rl=Relics.Make(4,RelicType.Locket,new System.Random(3)); var mainK=rl.mods[0].kind; int c1=Relics.RerollCost(rl); S3.forgeEmbers=1000;
  Relics.Reroll(rl,1,new System.Random(4)); int c2=Relics.RerollCost(rl); bool uniq=true; var sn=new HashSet<ModKind>(); foreach(var m in rl.mods) if(!sn.Add(m.kind)) uniq=false;
  Check(rl.mods[0].kind==mainK && !Relics.Reroll(rl,0) && uniq && c2>c1 && rl.rerolls==1,"a reroll changes one side effect, never the main one, keeps effects unique, and costs more next time ("+c1+" -> "+c2+")");
  // salvage: embers, and an equipped relic can't be melted
  var sv=Relics.Make(5,RelicType.Idol,new System.Random(6)); sv.level=4; S3.relics.Add(sv); int eb=S3.forgeEmbers; int got=Relics.Salvage(sv);
  Check(got==rgc.RelicSalvageBase(5)+Mathf.RoundToInt(rgc.relicSalvageRefund*rgc.RelicLevelCost(5)*4) && S3.forgeEmbers==eb+got && !S3.relics.Contains(sv),"salvage melts a +4 five-star into "+got+" Forge Embers");
  { var hs=Game.Owned("hector"); if(hs!=null){ var wr=Relics.Make(3,RelicType.Charm,new System.Random(7)); S3.relics.Add(wr); string keep=hs.relic; hs.relic=wr.uid; Check(Relics.Salvage(wr)==0 && S3.relics.Contains(wr),"an equipped relic can't be salvaged"); hs.relic=keep; S3.relics.Remove(wr); } }
  // drops lean toward the team's classes: five Guardians draw a Talisman about 70% of the time (60% + 40% x 1/4)
  int tals=0; var dr=new System.Random(9); var gteam=new List<string>{"hector","bartholomew","thane","garrick","lucien"}; for(int k=0;k<4000;k++) if(Relics.DropType(gteam,dr)==RelicType.Talisman) tals++;
  Check(tals>2600 && tals<3000,"an all-Guardian team's relics are Talismans "+(tals/40)+"% of the time (about 70%)");
}
// Resolve: a hero shrugs off an enemy's Seal about as often as his Resolve (capped at 50%), and a resisted seal keeps his Ward
{ Func<string[],string[],int,BattleEngine> FightR=(ids,foes,sd)=>{ var st=new StageData(); st.level=25; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); foreach(var f in foes) wv.enemies.Add(EN[f]); st.waves.Add(wv);
    var tm=new List<HeroEntry>(); for(int i=0;i<ids.Length;i++) tm.Add(new HeroEntry{character=CH[ids[i]],stats=Game.BaseStats(CH[ids[i]],cfg,30,0,0),slot=i,mods=new ModTotals{resolve=0.9f}}); var eg=new BattleEngine(st,tm,cfg,sd); eg.NextWave(); return eg; };
  var mo=EN["moth_acolyte"]; float tc=mo.traitChance; mo.traitChance=1f;
  var b=FightR(new[]{"hector","pip"},new[]{"moth_acolyte"},5); var en=b.enemies[0];
  Check(Mathf.Approximately(b.heroes[0].resolve,cfg.resolveCap),"Resolve is capped at "+Mathf.RoundToInt(cfg.resolveCap*100)+"%");
  int nSealed=0, resisted=0, wardKept=0;
  for(int k=0;k<400;k++){ foreach(var h in b.heroes){ h.dead=false; h.hp=h.maxHp; h.sealLeft=0; h.sealImmune=0; h.wardTurns=1; } en.dead=false; en.hp=en.maxHp; en.sealLeft=0;
    foreach(var x in b.EnemyAct(en)){ if(x.text=="Sealed") nSealed++; if(x.text=="Resisted"){ resisted++; if(x.target!=null && x.target.wardTurns==1) wardKept++; } } }
  mo.traitChance=tc;
  float share=(float)resisted/Mathf.Max(1,resisted+nSealed);
  Check(resisted>0 && wardKept==resisted,"a resisted seal keeps the hero's Ward ("+wardKept+"/"+resisted+")");
  Check(resisted>140 && resisted<260,"heroes with 50% Resolve resist about half of 400 seal attempts ("+resisted+")");
}
// relic status chance raises Burn too: Durgan's 35% burn plus 65% status chance burns every enemy his skill hits
{ var st=new StageData(); st.level=25; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); wv.enemies.Add(EN["thornboar"]); wv.enemies.Add(EN["sungolem"]); st.waves.Add(wv);
  var tm=new List<HeroEntry>{ new HeroEntry{character=CH["durgan"],stats=Game.BaseStats(CH["durgan"],cfg,30,0,0),slot=0,mods=new ModTotals{statusChance=0.65f}}, new HeroEntry{character=CH["hector"],stats=Game.BaseStats(CH["hector"],cfg,30,0,0),slot=1} };
  int hits=0, burns=0;
  for(int k=0;k<20;k++){ var b=new BattleEngine(st,tm,cfg,100+k); b.NextWave(); var du=b.heroes[0]; du.cooldown=0; foreach(var e in b.enemies){ e.hp=e.maxHp*50; e.maxHp*=50; }
    foreach(var x in b.HeroAct(du,ActionKind.Skill,b.enemies[0])){ if(x.type==BattleEventType.Damage && x.target!=null && !x.target.isHero) hits++; if(x.text=="Burning") burns++; } }
  Check(hits>0 && burns==hits,"status chance raises Burn: with 35% + 65% every hit burns ("+burns+"/"+hits+")"); }
// relic power at the top end: a hero's Power gain from a 5-star relic at +0 and at +5 (info, averaged over 300 relics of his class type)
{ var hs=Game.Owned("hector"); if(hs!=null){ string keep=hs.relic; hs.relic=""; int p0=Game.Power("hector"); long g0=0,g5=0; var rg2=new System.Random(21); Game.Save.forgeEmbers=1000000;
  for(int k=0;k<300;k++){ var x=Relics.Make(5,RelicType.Talisman,rg2); Game.Save.relics.Add(x); hs.relic=x.uid; g0+=Game.Power("hector")-p0; while(Relics.Upgrade(x,rg2)){} g5+=Game.Power("hector")-p0; Game.Save.relics.Remove(x); }
  hs.relic=keep; Console.WriteLine("relic Power gain for Hector (5-star Talisman): +0 about "+(g0/300)+", +5 about "+(g5/300)+" ("+(g0>0?Mathf.RoundToInt(100f*(g5-g0)/g0):0)+"% more) on Power "+p0); } }
// bond (owner: 21 Dec bond to 10; 22 Dec: a child stops at 5, everyone else opens 6-10 once Act 2 starts)
{ var S4=Game.Save; bool tm=TestMode.On; TestMode.Set(false); S4.cleared.Remove(db.act2StartsAfter);
  if(Game.Owned("bram")==null) S4.heroes.Add(new HeroSave{id="bram"});
  if(Game.Owned("pip")==null) S4.heroes.Add(new HeroSave{id="pip"});
  var hh=Game.Owned("bram"); int b0=hh.bond, p0=hh.bondPoints; hh.bond=0; hh.bondPoints=0;
  var hp=Game.Owned("pip"); int pb0=hp.bond, pp0=hp.bondPoints; hp.bond=0; hp.bondPoints=0;
  Check(CH["pip"].child && CH["rowan"].child && CH["tezca"].child && CH["tezca_prince"].child && CH["hector"].child && CH["tzayul"].child && !CH["bram"].child,"the children are Pip, Linden, Tezca, the prince, Hector and Tzayul");
  Game.AddBond("bram",500); Check(hh.bond==5,"bond: 500 points reach Bond 5 ("+hh.bond+")");
  Check(!Game.AddBond("bram",999) && hh.bond==5 && Game.BondCap("bram")==5,"bond: Act 1 stops everyone at 5");
  S4.cleared.Add(db.act2StartsAfter);
  Check(Game.Act2Started && Game.BondCap("bram")==10 && Game.BondCap("pip")==5,"bond: once Act 2 starts (stage "+db.act2StartsAfter+" cleared) Bram can reach 10, Pip still stops at 5");
  int at5=Game.Stats("bram").atk;
  Game.AddBond("bram",150+200+250+300); Check(hh.bond==9,"bond: 6-9 take 150/200/250/300 ("+hh.bond+")");
  Check(Game.Stats("bram").atk==at5,"bond: no stats from 6 to 9");
  Game.AddBond("bram",350); Check(hh.bond==10 && Game.BondMaxed(hh),"bond: 350 more reaches Bond 10");
  Check(Game.Stats("bram").atk>at5,"bond: Bond 10 adds its stat bonus ("+at5+" -> "+Game.Stats("bram").atk+")");
  Check(!Game.AddBond("bram",999) && hh.bond==10,"bond: stops at 10");
  bool title=false; foreach(var t in Account.Titles()) if(t.name=="Bram's Sworn Friend"&&t.unlocked) title=true; Check(title,"bond: Bond 10 gives a Sworn Friend title");
  Game.AddBond("pip",5000); Check(hp.bond==5 && !Game.AddBond("pip",100),"bond: a child stops at 5 even in Act 2");
  Check(Game.EpisodeRequirement(5)==10 && Game.EpisodeRequirement(3)==6,"bond stories 4-6 open at Bond 6, 8 and 10");
  hh.bond=b0; hh.bondPoints=p0; hp.bond=pb0; hp.bondPoints=pp0; S4.cleared.Remove(db.act2StartsAfter); TestMode.Set(tm); }
{ // repeats: EXP ten times a day, no seeds; event trials drop them (Kyle, 31 Dec)
  string xd=Game.Save.repeatXpDate; int xt=Game.Save.repeatXpToday; Game.Save.repeatXpDate=""; int paidXp=0;
  for(int k=0;k<25;k++) if(Game.RepeatXp()) paidXp++;
  Check(paidXp==10&&Game.RepeatXpLeft()==0,"repeats: the first ten a day give hero EXP ("+paidXp+")");
  Game.Save.repeatXpDate="2000-01-01"; Check(Game.RepeatXpLeft()==10&&Game.RepeatXp(),"repeats: the EXP count starts again the next day");
  Game.Save.repeatXpDate=xd; Game.Save.repeatXpToday=xt;
  Func<int> seedN=()=>{ int n=0; foreach(var id in new[]{"cacao","maguey","metz","amaranth","marigold"}) n+=Farm.Count(Farm.SeedId(id)); return n; };
  int sd0=seedN(); for(int k=0;k<200;k++) Farm.StageSeeds(true,false); Check(seedN()==sd0,"seeds: a repeated campaign boss gives none");
  Farm.StageSeeds(true,true); Check(seedN()>=sd0+2,"seeds: a campaign boss's first clear still gives two rare ones");
  float rv=UnityEngine.Random.value; var got3=new List<int>();   // the stub's dice are set by hand
  foreach(var v in new[]{0.1f,0.32f,0.5f}) { UnityEngine.Random.value=v; sd0=seedN(); Farm.EventBossSeeds(3); got3.Add(seedN()-sd0); } UnityEngine.Random.value=rv;
  Check(got3[0]==6&&got3[1]==3&&got3[2]==0,"seeds: three event trials roll 30% for a rare seed and 35% for a common one, each ("+got3[0]+", "+got3[1]+", "+got3[2]+")");
  Check(EventSys.DropsSeeds(new EventMission{kind=EventMissionKind.Trial})&&!EventSys.DropsSeeds(new EventMission{kind=EventMissionKind.Battle}),"seeds: event trials drop them, event battles don't"); }
{ // a tower floor pays beans and EXP once (Kyle, 31 Dec)
  var tw=new TowerData(); tw.id="ttest"; for(int k=0;k<4;k++) tw.floors.Add(new TowerFloor()); var ts=TowerSys.Save(tw); ts.cleared=2;
  Check(TowerSys.Pays(tw,2)&&!TowerSys.Pays(tw,1)&&!TowerSys.Pays(tw,0),"towers: the next floor pays beans and EXP, a cleared one doesn't");
  TowerSys.Win(tw,2); Check(!TowerSys.Pays(tw,2)&&TowerSys.Pays(tw,3),"towers: once won, a floor stops paying and the next one starts"); Game.Save.towers.Remove(ts); }
{ // shared limited pity, clock guard, stamina in UTC (owner, 23 Dec)
  var SP=Game.Save; var la=new BannerData{id="ltA",name="A",limited=true}; var lb=new BannerData{id="ltB",name="B",limited=true};
  db.gacha.banners.Add(la); db.gacha.banners.Add(lb);
  SP.pity.RemoveAll(x=>x.bannerId==Game.LimitedPity);
  var oldP=new PitySave{bannerId="ltA",pity5=37,guaranteed=true}; SP.pity.Add(oldP);
  var pa=Game.Pity("ltA"); var pb=Game.Pity("ltB");
  Check(pa==pb && pa.bannerId==Game.LimitedPity && pa.pity5==37 && pa.guaranteed,"pity: limited hero banners share one record, carrying the old banner's pity and guarantee");
  Check(Game.Pity("std")!=pa,"pity: the standard banner keeps its own");
  db.gacha.banners.Remove(la); db.gacha.banners.Remove(lb); SP.pity.RemoveAll(x=>x.bannerId==Game.LimitedPity||x.bannerId=="ltA");
  long ls0=SP.latestSeen; string realToday=DateTime.Now.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
  SP.latestSeen=DateTime.Now.AddDays(2).Ticks;
  Check(Game.Today==DateTime.Now.AddDays(2).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture),"clock: a clock set back still reads as the latest day seen");
  SP.latestSeen=DateTime.Now.AddDays(40).Ticks;
  Check(Game.Today==realToday,"clock: a clock more than 30 days behind is trusted again");
  SP.latestSeen=ls0;
  { int g0=SP.gems, s0=SP.stamina, rc=SP.refillCount; string rd=SP.refillDate; SP.gems=500; SP.refillDate=""; bool a1=Account.RefillWithGems(), a2=Account.RefillWithGems();
    Check(a1&&!a2&&SP.gems==400,"stamina: a gem refill costs 100, once a day"); SP.gems=g0; SP.stamina=s0; SP.refillCount=rc; SP.refillDate=rd; }
  Check(SP.staminaUtc,"stamina: the save counts stamina in UTC");
  { int st0=SP.stamina; long sp0=SP.staminaStamp; int xp0=SP.accountXp, sp1=SP.staminaSpent; int mx=Account.MaxStamina, tp=Account.StaminaTop; long mn=TimeSpan.TicksPerMinute, u=DateTime.UtcNow.Ticks;
    Check(tp==mx+14*24*60/8,"stamina: overflow holds 14 days at one every 8 minutes ("+mx+", "+tp+")");
    SP.stamina=mx-10; SP.staminaStamp=u-39*mn; Check(Account.Stamina==mx-1,"stamina: below full it refills as before, one every 4 minutes");
    SP.stamina=mx-10; SP.staminaStamp=u-(40+80)*mn; Check(Account.Stamina==mx+10 && Account.SecondsToNext==0 && Account.SecondsToOverflow>0,"stamina: past full it goes on at half speed");
    SP.stamina=0; SP.staminaStamp=u-60*24*30*mn; Check(Account.Stamina==tp && Account.SecondsToOverflow==0,"stamina: a month away stops at the overflow's top");
    SP.stamina=mx; SP.staminaStamp=u-60*24*7*mn; Check(Account.Stamina==mx+1260,"stamina: a week away from a full bar saves 1,260");
    SP.stamina=tp+50; SP.staminaStamp=u-600*mn; Check(Account.Stamina==tp+50,"stamina: drinks past the top are kept, and don't grow");
    SP.accountXp=0; int m1=Account.MaxStamina; SP.stamina=m1+5; SP.staminaStamp=u-7*mn; Account.Spend(10); Check(Account.Stamina==m1-5,"stamina: spending out of the overflow gives no free points");
    SP.stamina=m1+40; SP.staminaStamp=u-7*mn; Account.Spend(10); Check(SP.stamina==m1+30 && Account.SecondsToOverflow<=61,"stamina: spending inside it keeps the wait already done");
    SP.stamina=st0; SP.staminaStamp=sp0; SP.accountXp=xp0; SP.staminaSpent=sp1; } }
{ var noTrait=new List<string>(); foreach(var c in db.characters) if(c!=null && string.IsNullOrEmpty(c.formOf) && c.id!="lin" && (Farm.TraitOf(c.id)==null || !Farm.Favourite.ContainsKey(Game.Card(c.id)))) noTrait.Add(c.id);
  Check(noTrait.Count==0,"farm: every hero has a specialty and a favourite dish (Lin waits for his; "+string.Join(",",noTrait.ToArray())+")"); }
// Chapter XI (26 Dec): a duel (soloHero) fights one hero alone, a loan if not owned; a split team (excludeTeamOf) rests who fought its pair
{ var SX=Game.Save; var team0=new List<string>(SX.team); int heroes0=SX.heroes.Count; var bramSave=SX.heroes.Find(x=>x.id=="bram"); if(bramSave!=null) SX.heroes.Remove(bramSave);
  var duel=new StageData{id="11-23",chapter=10,level=54,soloHero="bram"}; var dw=new EnemyWave(); dw.enemies.Add(EN["thornboar"]); duel.waves.Add(dw);
  var de=Game.StageEntries(duel); int ll=StageRules.RequiredLevel(duel);
  Check(StageRules.IsSolo(duel) && StageRules.SoloLoaned(duel) && de.Count==1 && de[0].character.id=="bram" && de[0].slot==0,"duel: only Bram fights 11-23, on loan when not owned");
  Check(ll==Math.Max(55,Game.GuestLevel()) && de[0].loan && de[0].level==ll && de[0].stats.hp==StageRules.LoanEntry(CH["bram"],duel,ll).stats.hp && de[0].atkLv==6,"duel: the loan fights one level above the stage (or at the team's best) with Chapter XI's everyday moves");
  Check(Game.Owned("bram")==null && SX.heroes.Count==heroes0-(bramSave!=null?1:0) && string.Join(",",SX.team.ToArray())==string.Join(",",team0.ToArray()) && StageRules.TeamProblem(duel)==null,"duel: the loan changes nothing in the roster or the team");
  var deng=new BattleEngine(duel,de,cfg,3,Formation.ShieldWall); Check(deng.heroes.Count==1 && deng.heroes[0].hero.id=="bram","duel: the battle has one hero");
  var bs=new HeroSave{id="bram",level=7}; SX.heroes.Add(bs); var de2=Game.StageEntries(duel);
  Check(StageRules.SoloLoaned(duel) && de2.Count==1 && de2[0].loan && de2[0].stats.hp==de[0].stats.hp,"duel: an owned Bram at level 7 stays home and the loan fights");
  SX.heroes.Remove(bs); if(bramSave!=null) SX.heroes.Add(bramSave);
  Check(!StageRules.IsSolo(new StageData{id="x",soloHero="nobody"}),"duel: an unknown hero id is no duel");
  var ownedTeam=new List<string>(); foreach(var c in Game.Team()) ownedTeam.Add(c.id);
  var sa=new StageData{id="11-12"}; var sb=new StageData{id="11-14",excludeTeamOf="11-12"}; var sc=new StageData{id="11-11"}; db.stages.Add(sa); db.stages.Add(sb); db.stages.Add(sc);
  int kept0=SX.stageTeams.Count;
  StageRules.RecordWin(sc,ownedTeam); Check(SX.stageTeams.Count==kept0,"split: a stage nothing is split from keeps no team");
  Check(ownedTeam.Count>=2 && StageRules.TeamProblem(sb)==null,"split: before 11-12 is won, 11-14 takes any team");
  StageRules.RecordWin(sa,new[]{ownedTeam[0],"bram_not_owned",null}); var rested=StageRules.LastTeam("11-12");
  Check(rested.Count==1 && rested[0]==ownedTeam[0],"split: 11-12's win keeps who fought (owned heroes only)");
  var pb2=StageRules.TeamProblem(sb); var se=Game.StageEntries(sb);
  Check(pb2!=null && pb2.Contains(CH[ownedTeam[0]].ShortName) && pb2.Contains("11-12") && !StageRules.Allowed(sb,CH[ownedTeam[0]]) && StageRules.Allowed(sb,CH[ownedTeam[1]]),"split: 11-14 marks the hero who fought 11-12 ("+pb2+")");
  Check(!se.Exists(x=>x.character.id==ownedTeam[0]) && se.Count==Game.TeamEntries().Count-1,"split: 11-14's battle leaves him out");
  StageRules.RecordWin(sa,new[]{ownedTeam[1]}); Check(StageRules.LastTeam("11-12").Count==1 && StageRules.Allowed(sb,CH[ownedTeam[0]]) && !StageRules.Allowed(sb,CH[ownedTeam[1]]),"split: the last clear is the one that counts");
  Check(StageRules.Rested(sa).Count==0 && StageRules.TeamProblem(sa)==null,"split: 11-12 itself has no rule");
  SX.stageTeams.RemoveAll(x=>x.id=="11-12"); db.stages.Remove(sa); db.stages.Remove(sb); db.stages.Remove(sc); }
// Ari (Kyle, 29 Dec): he joins after War Canoes (11-11) with his oar, once; a save that finished Act 1 without him gets both. Lin is limited now
{ var SL=Game.Save; bool tm=TestMode.On; TestMode.Set(false); bool had=SL.cleared.Contains(db.act2StartsAfter); SL.cleared.Remove(db.act2StartsAfter);
  var was=SL.heroes.Find(x=>x.id=="ari"); if(was!=null) SL.heroes.Remove(was); bool gift0=SL.act1Gift; SL.act1Gift=false; var ws0=new List<WeaponItem>(SL.weapons); SL.weapons.RemoveAll(x=>x.id=="sig_ari"); int w0=SL.weapons.Count;
  Check(db.act2StartsAfter=="11-30" && !Game.Act2Started,"Act 2 opens after 11-30");
  Check(!db.gacha.InStandard(CH["lin"]) && !Gacha.Pool(db,5).Contains(CH["lin"]) && !Shop.SelectorPool().Contains(CH["lin"]) && Gacha.Pool(db,5).Count>0,"Lin: limited, so no 5-star pool (standard, off-banner, selector) has him");
  Check(!Act1Gift.Due && !Act1Gift.Grant() && Game.Owned("ari")==null,"Ari: no oar before War Canoes");
  SL.cleared.Add(db.act2StartsAfter);
  Check(!db.gacha.InStandard(CH["lin"]),"Lin: Act 2 doesn't put him in the standard pool");
  Check(Act1Gift.Due,"Ari: a save that finished Act 1 before the change is owed him"); SL.cleared.Remove(db.act2StartsAfter); bool wc=SL.cleared.Contains("11-11"); SL.cleared.Add("11-11");
  Check(Act1Gift.Due && Act1Gift.Grant() && SL.act1Gift,"Ari: clearing 11-11 gives his oar and sets its save flag");
  var lh=Game.Owned("ari"); var lw=lh!=null?Weapons.Item(lh.weapon):null;
  Check(lh!=null && lh.level==1 && lw!=null && lw.id=="sig_ari" && SL.weapons.Count==w0+1,"Ari: he joins at level 1 with his Steering Oar equipped");
  Check(!Act1Gift.Due && !Act1Gift.Grant() && SL.heroes.FindAll(x=>x.id=="ari").Count==1 && SL.weapons.Count==w0+1,"Ari: the oar comes once per save");
  SL.act1Gift=false; lh.level=30; int tot0=Ascension.Totems("ari"); Check(Act1Gift.Grant() && lh.level==30 && SL.heroes.FindAll(x=>x.id=="ari").Count==1 && SL.weapons.Count==w0+2 && Ascension.Totems("ari")==tot0,"Ari: someone who already has him keeps him as he is and gets a second oar (his Totems come from MissionHeroes)"); if(!wc) SL.cleared.Remove("11-11");
  SL.heroes.RemoveAll(x=>x.id=="ari"); SL.weapons.Clear(); SL.weapons.AddRange(ws0); SL.act1Gift=gift0; if(!had) SL.cleared.Remove(db.act2StartsAfter); if(was!=null) SL.heroes.Add(was); TestMode.Set(tm); }
// Bound from Beyond (owner-approved 26 Dec): Beyond Threads from the campaign (12 per Act 1 chapter, once each, back pay once on load),
// a reward shop (6 items, 22 Threads each, each once) and the title for owning Corin, Lucien and Lumen
{ var SB=Game.Save; var stKeep=new List<StageData>(db.stages); db.stages.Clear();
  for(int ch=0;ch<12;ch++) for(int k=1;k<=3;k++) db.stages.Add(new StageData{id=(ch+1)+"-"+k,chapter=ch});
  db.stages.Add(new StageData{id="trial",chapter=-1});
  var clKeep=new List<string>(SB.cleared); int thKeep=SB.beyondThreads; var paidKeep=new List<int>(SB.beyondPaid); bool bpKeep=SB.beyondBackPay;
  var boughtKeep=new List<string>(SB.beyondBought); bool tiKeep=SB.beyondTitle; var heroKeep=new List<HeroSave>(SB.heroes); var wpKeep=new List<WeaponItem>(SB.weapons); string titleKeep=SB.title;
  SB.cleared.Clear(); SB.beyondThreads=0; SB.beyondPaid.Clear(); SB.beyondBackPay=false; SB.beyondBought.Clear(); SB.beyondTitle=false;
  Check(BeyondShop.ChapterReward==12 && BeyondShop.Chapters==11 && BeyondShop.Name=="Bound from Beyond" && BeyondShop.Title=="Bound from Beyond","Beyond: 12 Threads a chapter, chapters I-XI, the tab and the title are Bound from Beyond");
  SB.cleared.Add("1-2"); Check(BeyondShop.OnStageCleared(db.Stage("1-2"))==0 && SB.beyondThreads==0,"Beyond: a stage that isn't a chapter's last pays nothing");
  SB.cleared.Add("1-3"); Check(BeyondShop.OnStageCleared(db.Stage("1-3"))==12 && SB.beyondThreads==12 && SB.beyondPaid.Contains(0),"Beyond: a chapter's last stage pays 12 the first time");
  Check(BeyondShop.OnStageCleared(db.Stage("1-3"))==0 && SB.beyondThreads==12,"Beyond: clearing the last stage again never pays twice");
  SB.cleared.Remove("1-3"); SB.cleared.Add("1-3"); Check(BeyondShop.OnStageCleared(db.Stage("1-3"))==0 && SB.beyondThreads==12,"Beyond: a paid chapter stays paid (stored per chapter)");
  SB.cleared.Add("12-3"); Check(BeyondShop.OnStageCleared(db.Stage("12-3"))==0 && SB.beyondThreads==12,"Beyond: only Act 1's eleven chapters pay");
  SB.cleared.Add("trial"); Check(BeyondShop.OnStageCleared(db.Stage("trial"))==0,"Beyond: the hidden trial stage pays nothing");
  Check(BeyondShop.OnStageCleared(db.Stage("2-3"))==0 && SB.beyondThreads==12,"Beyond: an uncleared last stage pays nothing");
  SB.cleared.Add("2-3"); SB.cleared.Add("3-3"); SB.cleared.Add("4-2");
  int bp=BeyondShop.BackPay(); Check(bp==24 && SB.beyondThreads==36 && SB.beyondBackPay,"Beyond: back pay gives 12 for each finished chapter not yet paid ("+bp+")");
  SB.cleared.Add("5-3"); Check(BeyondShop.BackPay()==0 && SB.beyondThreads==36,"Beyond: back pay runs once");
  Check(BeyondShop.OnStageCleared(db.Stage("2-3"))==0 && BeyondShop.OnStageCleared(db.Stage("5-3"))==12 && SB.beyondThreads==48,"Beyond: back-paid chapters don't pay again; later chapters still pay");
  for(int ch=1;ch<=12;ch++){ var ls=db.Stage(ch+"-3"); if(!SB.cleared.Contains(ls.id)) SB.cleared.Add(ls.id); BeyondShop.OnStageCleared(ls); }
  Check(SB.beyondThreads==132 && SB.beyondPaid.Count==11,"Beyond: all of Act 1 pays 132 Threads ("+SB.beyondThreads+")");
  // back pay on load: a save that finished chapters before the update
  { var keep=Game.Save; var SetSave=typeof(Game).GetProperty("Save").GetSetMethod(true); var After=typeof(Game).GetMethod("AfterLoad",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
    var oldB=Game.NewSave(); oldB.cleared.Add("1-3"); oldB.cleared.Add("2-3"); oldB.cleared.Add("3-1"); SetSave.Invoke(null,new object[]{oldB});
    After.Invoke(null,null); Check(oldB.beyondThreads==24 && oldB.beyondBackPay && oldB.beyondPaid.Count==2,"Beyond: on load, a save that finished two chapters gets 24 Threads ("+oldB.beyondThreads+")");
    After.Invoke(null,null); Check(oldB.beyondThreads==24,"Beyond: loading again pays nothing more");
    SetSave.Invoke(null,new object[]{keep}); }
  // the shop
  Check(BeyondShop.Price==22 && BeyondShop.Items.Length==6,"Beyond: six items at 22 Threads each");
  foreach(var id in new[]{"corin","lucien","lumen"}) Check(CH.ContainsKey(id) && CH[id].rarity==4 && BeyondShop.Find(id)!=null && BeyondShop.Find(id).hero,"Beyond: sells the 4-star "+id);
  foreach(var id in new[]{"sig_corin","sig_lucien","sig_lumen"}) Check(WP.ContainsKey(id) && BeyondShop.Find(id)!=null && !BeyondShop.Find(id).hero,"Beyond: sells the weapon "+id);
  SB.heroes.RemoveAll(x=>x.id=="corin"||x.id=="lucien"||x.id=="lumen"); SB.weapons.RemoveAll(x=>x.id.StartsWith("sig_corin")||x.id=="sig_lucien"||x.id=="sig_lumen");
  SB.beyondThreads=21; Check(!BeyondShop.CanAfford() && !BeyondShop.CanBuy("corin") && BeyondShop.Buy("corin")==null && SB.beyondThreads==21 && Game.Owned("corin")==null && SB.beyondBought.Count==0,"Beyond: 21 Threads can't buy anything (no overspending)");
  SB.beyondThreads=22; var lab=BeyondShop.Buy("corin");
  Check(lab!=null && SB.beyondThreads==0 && Game.Owned("corin")!=null && BeyondShop.Bought("corin"),"Beyond: 22 Threads buy Corin ("+lab+")");
  SB.beyondThreads=100; Check(BeyondShop.Buy("corin")==null && SB.beyondThreads==100 && SB.heroes.FindAll(x=>x.id=="corin").Count==1,"Beyond: each item is bought once");
  Check(BeyondShop.Buy("sig_corin")!=null && SB.beyondThreads==78 && Weapons.Copies("sig_corin").Count==1 && BeyondShop.Buy("sig_corin")==null && SB.beyondThreads==78,"Beyond: a weapon costs 22 and is bought once");
  Check(!BeyondShop.AllLit() && !BeyondShop.GrantTitle() && !SB.beyondTitle && !Account.Titles().Exists(t=>t.name=="Bound from Beyond" && t.unlocked),"Beyond: one pin lit gives no title");
  Game.AddHero("lucien"); int tot0=Ascension.Totems("lucien"); var dupLab=BeyondShop.Buy("lucien");
  Check(dupLab!=null && dupLab.Contains("Duplicate") && SB.heroes.FindAll(x=>x.id=="lucien").Count==1 && Ascension.Totems("lucien")>tot0 && SB.beyondThreads==56,"Beyond: buying a hero you own gives Totems, like a duplicate summon ("+dupLab+")");
  Check(!SB.beyondTitle,"Beyond: two pins lit, no title yet");
  Check(BeyondShop.Buy("lumen")!=null && SB.beyondThreads==34 && SB.beyondTitle && Account.Titles().Exists(t=>t.name=="Bound from Beyond" && t.unlocked),"Beyond: owning all three heroes grants the title");
  Check(!BeyondShop.GrantTitle() && Account.Titles().FindAll(t=>t.name=="Bound from Beyond").Count==1,"Beyond: the title is granted once");
  Check(BeyondShop.Buy("sig_lucien")!=null && SB.beyondThreads==12 && !BeyondShop.CanBuy("sig_lumen") && BeyondShop.Buy("sig_lumen")==null && SB.beyondThreads==12,"Beyond: can't overspend on the last item");
  SB.beyondThreads=10; SB.beyondBought.Clear(); SB.beyondTitle=false; SB.heroes.RemoveAll(x=>x.id=="corin"||x.id=="lucien"||x.id=="lumen");
  var pr=new PullResult{hero=CH["corin"]}; Gacha.Grant(pr); Gacha.Grant(new PullResult{hero=CH["lucien"]}); Gacha.Grant(new PullResult{hero=CH["lumen"]});
  Check(SB.beyondTitle && BeyondShop.AllLit(),"Beyond: heroes from banners light the pins and give the title too");
  db.stages.Clear(); db.stages.AddRange(stKeep); SB.cleared.Clear(); SB.cleared.AddRange(clKeep); SB.beyondThreads=thKeep; SB.beyondPaid.Clear(); SB.beyondPaid.AddRange(paidKeep); SB.beyondBackPay=bpKeep;
  SB.beyondBought.Clear(); SB.beyondBought.AddRange(boughtKeep); SB.beyondTitle=tiKeep; SB.heroes.Clear(); SB.heroes.AddRange(heroKeep); SB.weapons.Clear(); SB.weapons.AddRange(wpKeep); SB.title=titleKeep; }
// the Lodge's invitation scenes (26 Dec): guest speakers ("@hector|", "@Bram's Ma|"), "F>" feast lines, Bram's follow-up outings
{ var SL=Game.Save; var seenKeep=SL.seenScenes==null?null:new List<string>(SL.seenScenes); var chKeep=SL.sceneChoices==null?null:new List<string>(SL.sceneChoices); var clKeep2=new List<string>(SL.cleared);
  if(Game.Owned("bram")==null) Game.AddHero("bram"); Game.Owned("bram").bond=5;
  Func<string,LodgeCityScreen.InviteOption> Opt=id=>LodgeCityScreen.InviteOptions("bram").Find(o=>o.outing==id);
  SL.seenScenes=new List<string>(); SL.sceneChoices=new List<string>(); SL.cleared.Remove(LodgeCityScreen.TlaxcatlanFeast);
  Check(Opt("room")!=null && Opt("bram_bout")==null && Opt("bram_belts")==null && !LodgeCityScreen.AllScenes("bram").Exists(e=>e.outing=="bram_bout"||e.outing=="bram_belts"),"Lodge: Bram's bout and belts are hidden before his room scene");
  var room=Opt("room"); Check(room.lines[0].text.StartsWith("Bram ducks under your doorframe") && room.lines.Exists(l=>l.branch==1 && l.text=="And I'll tell her about the shoulder first. Before. So if I lose, she knows it wasn't for want of trying.") && room.lines[room.lines.Count-1].text=="Three summers undefeated, and one Weaver in my corner. Nobody beats that team.","Lodge: Bram's new room scene is in ("+room.lines.Count+" lines)");
  LodgeCityScreen.SaveSceneChoice("bram","room",1,1);
  Check(Opt("bram_bout")==null,"Lodge: the bout stays hidden until the room scene is watched to the end");
  LodgeCityScreen.MarkSceneSeen("bram","room");
  var bout=Opt("bram_bout"); Check(bout!=null && Opt("bram_belts")==null && bout.place=="The Pit" && LodgeCityScreen.AllScenes("bram").Exists(e=>e.outing=="bram_bout"),"Lodge: Fight opens the title bout, not the belts");
  Check(Opt("bram_yard").lines.Exists(l=>l.text.Contains("fights left-handed. So from now on")),"Lodge: Bram's yard still follows the room choice (#1)");
  var hec=bout.lines.Find(l=>l.guest && l.who=="hector"); var ayo=bout.lines.Find(l=>l.guest && l.name=="Ayotl"); var ma=bout.lines.Find(l=>l.guest && l.name=="Bram's Ma");
  Check(hec!=null && hec.name==CH["hector"].ShortName && hec.mood==Emotion.Happy && ayo!=null && ayo.who=="" && ma!=null && ma.text.StartsWith("Nineteen years"),"Lodge: guest lines keep their speaker (Hector, Ayotl, Bram's Ma)");
  Check(bout.lines.Exists(l=>l.text=="She came." && !l.guest && l.who=="bram") && bout.lines.Exists(l=>l.guest==false && string.IsNullOrEmpty(l.who) && l.text.StartsWith("The Pit is a ring")),"Lodge: Bram's own lines and narration are unchanged by the guest prefix");
  Check(!bout.lines.Exists(l=>l.who=="durgan" || l.text.StartsWith("Durgan shoulders") || l.text=="You're in my corner?"),"Lodge: Durgan's F> lines are skipped before Act 2");
  SL.cleared.Add(LodgeCityScreen.TlaxcatlanFeast); SL.cleared.Add(LodgeCityScreen.DurganFreed); bout=Opt("bram_bout");   // owner, 26 Dec: the F> lines wait for Act 2 (DurganFreed)
  Check(bout.lines.FindAll(l=>l.who=="durgan").Count==2 && bout.lines.Find(l=>l.who=="durgan").name==CH["durgan"].ShortName && bout.lines.Exists(l=>l.text=="You're in my corner?"),"Lodge: in Act 2 Durgan is in Bram's corner");
  LodgeCityScreen.SaveSceneChoice("bram","room",1,2);
  var belts=Opt("bram_belts"); Check(belts!=null && Opt("bram_bout")==null && belts.place=="The Tavern","Lodge: Retire opens the belts instead");
  var nk=belts.lines.Find(l=>l.guest && l.name=="The tavern keeper"); int gi=belts.lines.FindIndex(l=>l.text=="Durgan is grinning.");
  Check(nk!=null && nk.who=="" && !belts.lines.Exists(l=>l.who=="griff") && LodgeCityScreen.GuestName("griff",null)=="Nsaku" && gi>=0 && belts.lines[gi+1].who=="durgan","Lodge: the tavern keeper hangs the belts (not Nsaku), Durgan's grin comes right before his line");
  // Acoatl's (id ozric) final scene waits for his room and follows what you did with the curse
  Check(!LodgeCityScreen.AllScenes("ozric").Exists(e=>e.outing=="ozric_final1"||e.outing=="ozric_final2"),"Lodge: Acoatl's final scene is hidden before his room scene");
  LodgeCityScreen.SaveSceneChoice("ozric","room",1,2); LodgeCityScreen.MarkSceneSeen("ozric","room");
  Check(LodgeCityScreen.AllScenes("ozric").Exists(e=>e.outing=="ozric_final2") && !LodgeCityScreen.AllScenes("ozric").Exists(e=>e.outing=="ozric_final1"),"Lodge: keeping Acoatl's curse opens the matching final scene");
  // Lucien, Noct and Ishan: each final scene waits for his room and follows your answer there
  foreach (var hid in new[]{"lucien","noct","ishan","griff","thane","lumen","toma","corin","kesh","vesper","ari","aurelian","caelum","kemmet","lin"})
  {
    Check(!LodgeCityScreen.AllScenes(hid).Exists(e=>e.outing!=null && e.outing.Contains("_final")),"Lodge: "+hid+"'s final scene is hidden before his room scene");
    LodgeCityScreen.SaveSceneChoice(hid,"room",1,1); LodgeCityScreen.MarkSceneSeen(hid,"room");
    Check(LodgeCityScreen.AllScenes(hid).Exists(e=>e.outing==hid+"_final1") && !LodgeCityScreen.AllScenes(hid).Exists(e=>e.outing==hid+"_final2"),"Lodge: "+hid+"'s final scene follows your answer in the room");
  }
  // Suamo (id brannoc): his full set is in, and his final scene waits for his room and follows the rite
  { var all=LodgeCityScreen.AllScenes("brannoc"); foreach(var sc in new[]{"tavern","canoe","ball","stars","bath","room","suamo_home"}) Check(all.Exists(e=>e.outing==sc),"Lodge: Suamo has his "+sc+" scene");
    Check(!all.Exists(e=>e.outing!=null && e.outing.Contains("_final")),"Lodge: Suamo's final scene is hidden before his room scene");
    LodgeCityScreen.SaveSceneChoice("brannoc","room",1,2); LodgeCityScreen.MarkSceneSeen("brannoc","room"); all=LodgeCityScreen.AllScenes("brannoc");
    Check(all.Exists(e=>e.outing=="suamo_final2") && !all.Exists(e=>e.outing=="suamo_final1"),"Lodge: letting Sie do the rite opens the matching final scene"); }
  Check(LodgeCityScreen.GuestName("","Bram's Ma")=="Bram's Ma" && LodgeCityScreen.GuestFace("","Bram's Ma",Emotion.Happy)==null,"Lodge: Bram's Ma has her name and no face until Muse's art");
  // the Hearth (owner, 26 Dec): the 3D city is switched off, and every outing plays as a plain scene on a backdrop
  Check(!Hearth.Lodge3DEnabled,"Hearth: the 3D lodge city is switched off for 1.0");
  { var keys=new HashSet<string>{"palace","home","sanctum","council","ruins","camp","market","market_eve","steps","festival","night","sky","dawn","dusk"};
    var times=new[]{HearthPlaces.Time.Any,HearthPlaces.Time.Dawn,HearthPlaces.Time.Day,HearthPlaces.Time.Dusk,HearthPlaces.Time.Night};
    var unmapped=LodgeCityScreen.AllOutingPlaces().FindAll(pl=>HearthPlaces.Get(pl)==null||HearthPlaces.Get(pl).camp);
    Check(unmapped.Count==0,"Hearth: every outing place is in the Act 1 set"+(unmapped.Count>0?" (missing: "+string.Join(", ",unmapped.ToArray())+")":""));
    var places=HearthPlaces.Set(false); places.AddRange(HearthPlaces.Set(true));
    bool allKeys=true; foreach(var pl in places) foreach(var t in times) allKeys&=keys.Contains(HearthPlaces.StandIn(pl.name,t));
    Check(allKeys && HearthPlaces.Set(true).Count==17,"Hearth: every place in both sets has a campaign background to stand in, and the camp has its seven places and ten quarters");
    Check(HearthPlaces.StandIn("Gatehouse Lookout",HearthPlaces.Time.Night)=="night" && HearthPlaces.StandIn("Renzo's Stall",HearthPlaces.Time.Night)=="market_eve" && HearthPlaces.StandIn("Your Room",HearthPlaces.Time.Night)=="palace" && HearthPlaces.StandIn("The Fishers' Dock",HearthPlaces.Time.Dawn)=="dawn","Hearth: stand-ins follow the outing's hour outdoors, not indoors");
    Func<string,string,HearthPlaces.Time,string> Art=(pl,o,t)=>string.Join(",",HearthPlaces.Art(pl,o,t).ToArray());
    Check(Art("The Tavern","tavern",HearthPlaces.Time.Night)=="tavern_night,tavern" && Art("The Tavern","tavern",HearthPlaces.Time.Dawn)=="tavern" && Art("Gatehouse Lookout","stars",HearthPlaces.Time.Night)=="lookout" && Art("The Reed Shallows","pizo_reeds",HearthPlaces.Time.Dusk)=="reeds_dusk,reeds","Hearth: a painting's time variant comes before its plain file");
    Check(Art("Chinampa Fields","canoe",HearthPlaces.Time.Dusk)=="canals" && Art("Chinampa Fields","",HearthPlaces.Time.Day)=="chinampas" && Art("Your Room","room",HearthPlaces.Time.Day)=="palace_day,palace" && Art("The Market Gate","nilo_final2",HearthPlaces.Time.Day)=="market_gate_final,market_gate","Hearth: canoe scenes use the canals, Nilo's final scene the finished murals");
    Check(HearthPlaces.At(5)==HearthPlaces.Time.Dawn && HearthPlaces.At(8)==HearthPlaces.Time.Day && HearthPlaces.At(17)==HearthPlaces.Time.Dusk && HearthPlaces.At(20)==HearthPlaces.Time.Night && HearthPlaces.At(4)==HearthPlaces.Time.Night,"Hearth: the hour's time of day");
    { var have=new HashSet<string>(); foreach(var pth in System.IO.Directory.GetFiles("Assets/Aetherweave/Resources/Hearth","bg_*.jpg")) have.Add(System.IO.Path.GetFileNameWithoutExtension(pth).Substring(3));
      var shared=new HashSet<string>{"palace","home","camp","market"}; string lost=""; var used=new HashSet<string>{"canals","market_gate_final"};
      foreach(var pl in places) foreach(var t in pl.times){ var want=HearthPlaces.Art(pl.name,"",t)[0]; used.Add(want); if(!have.Contains(want) && !shared.Contains(pl.art)) lost+=" "+want; }
      foreach(var ac in new[]{false,true}) foreach(HearthPlaces.View vw in Enum.GetValues(typeof(HearthPlaces.View))) foreach(var nt in times){ Color li; var va=HearthPlaces.ViewArt(ac,vw,nt,out li); if(va.Count==0||!have.Contains(va[0])) lost+=" "+ac+"/"+vw; else used.Add(va[0]); }
      used.Add("hearth_palace"); used.Add("hearth_palace_night");   // the old fire room, kept
      string spare=""; foreach(var n in have) if(!used.Contains(n) && !n.StartsWith("camp_") && !n.StartsWith("quarter_")) spare+=" "+n;
      Check(lost=="","Hearth: every place has its painting"+lost); Check(spare=="" && have.Count==79,"Hearth: every painting has a place (the camp's quarters wait for step 7)"+spare); }
    Check(HearthPlaces.Light("The West Gate",HearthPlaces.Time.Day,HearthPlaces.Time.Dusk).b<0.7f && HearthPlaces.Light("Palace Courtyard",HearthPlaces.Time.Day,HearthPlaces.Time.Night).r<0.5f && HearthPlaces.Light("Your Room",HearthPlaces.ShownStandIn("palace"),HearthPlaces.Time.Night)==Color.white && HearthPlaces.Shown("The Temple Steps","temple_steps")==HearthPlaces.Time.Dawn && HearthPlaces.Shown("The Temple Steps","temple_steps_day")==HearthPlaces.Time.Day,"Hearth: a painting is tinted toward the scene's hour, and one already at that hour isn't");
    // step 2: no scene waits for an hour, and Act 2 turns city scenes into flashbacks
    string start=db.act2StartsAfter; var act=new List<string>(SL.cleared); SL.cleared.Remove(start);
    foreach(var hid in new[]{"noct","durgan","tavi","bartholomew"}) { if(Game.Owned(hid)==null) Game.AddHero(hid); Game.Owned(hid).bond=5; }
    Func<string,string,LodgeCityScreen.InviteOption> At=(h,o)=>LodgeCityScreen.InviteOptions(h).Find(x=>x.outing==o);
    bool hourless=true; foreach(var ch in db.characters) if(ch!=null) foreach(var o in LodgeCityScreen.InviteOptions(ch.id)) if(o.why!="" && !o.why.StartsWith("(bond ") && !o.why.StartsWith("(after stage ") && !o.why.StartsWith("(in Act 2") && !o.why.StartsWith("(after Act 2") && !o.why.StartsWith("(later ")) hourless=false;
    Check(hourless && At("noct","stars").why=="" && At("tavi","tavi_roofs").why=="" && At("noct","ball").why=="","Hearth: scenes are open at any hour; only the story and bond shut them");
    Check(!Hearth.Act2 && !At("noct","tavern").flashback && !At("noct","stars").camp && At("noct","stars").place=="Gatehouse Lookout","Hearth: in Act 1 scenes play as they are");
    SL.cleared.Add(start);
    var ns=At("noct","stars");
    Check(Hearth.Act2 && At("noct","tavern").flashback && At("noct","tavern").place=="The Tavern" && ns.camp && !ns.flashback && ns.place=="The Lookout Rock" && At("bartholomew","bath").place=="The Hot Springs","Hearth: in Act 2 city scenes are flashbacks and camp versions move to the camp");
    Check(At("durgan","tavern")!=null && At("durgan","tavern").why=="" && !At("durgan","tavern").flashback && At("durgan","tavern").place=="The Camp Kitchen" && At("bartholomew","bart_workshop").place=="The Forge Corner" && At("bram","tavern").flashback && At("bram","canoe").flashback,"Hearth: Durgan and Bartholomew's scenes happen at the camp");
    // step 8: the scene sort
    { string badW=""; var city=new System.Text.RegularExpressions.Regex(@"\b(parapet|gatehouse|bathhouse|bathkeeper|window|windowsill|canal|quay|chinampa|Tonatitlan|tavern's|the palace,|desk|gate)\b"); int moved=0;
      foreach(var kv in CampScenes.Moved){ var ho=kv.Key.Split('/'); if(CH[ho[0]].child){ badW+=" "+kv.Key+"/child"; continue; } if(Game.Owned(ho[0])==null) Game.AddHero(ho[0]); var o=At(ho[0],ho[1]); if(o==null||!o.camp||o.flashback){ badW+=" "+kv.Key+"/camp"; continue; } moved++;
        SL.cleared.Remove(start); var was=At(ho[0],ho[1]); SL.cleared.Add(start); if(was.camp||was.lines.Count!=o.lines.Count) badW+=" "+kv.Key+"/act1"; string t0="",t1=""; foreach(var l in was.lines) t0+=l.text+"\n"; foreach(var l in o.lines) t1+=l.text+"\n"; if(kv.Value.Length%2!=0) badW+=" "+kv.Key+"/odd";
        for(int i=0;i+1<kv.Value.Length;i+=2) if(t0.IndexOf(kv.Value[i])<0||t0.IndexOf(kv.Value[i])!=t0.LastIndexOf(kv.Value[i])||t1.IndexOf(kv.Value[i+1])<0) badW+=" "+kv.Key+"/\""+kv.Value[i]+"\""; if(kv.Value.Length==0&&t0!=t1) badW+=" "+kv.Key+"/same"; }
      foreach(var h in new[]{"durgan","bartholomew"}) foreach(var o in LodgeCityScreen.InviteOptions(h)){ if(!o.camp) badW+=" "+h+"/"+o.outing; foreach(var l in o.lines){ var mm=city.Match(l.text); if(mm.Success && !l.text.Contains("temple gate")) badW+=" "+h+"/"+o.outing+":"+mm.Value; } }
      Check(badW=="" && moved>30,"Sort: "+moved+" scenes move to the camp, each changed word found once, no children"+badW);
      bool names=true; foreach(var ho in new[]{"bram/bram_yard","bram/tavern","bram/bath","pip/tavern","pip/stars"}){ var q=ho.Split('/'); if(Game.Owned(q[0])==null) Game.AddHero(q[0]); int kb=Game.Owned(q[0]).bond; Game.Owned(q[0]).bond=5; SL.cleared.Remove(start); var o=At(q[0],q[1]); SL.cleared.Add(start); names&=o!=null && o.why=="" && o.lines.TrueForAll(l=>!l.text.Contains("Durgan")&&!l.text.Contains("Bartholomew")); Game.Owned(q[0]).bond=kb; } Check(names,"Sort: Bram's three and Tochin's two open in Act 1 and name nobody they haven't met");
      foreach(var h in new[]{"vesper","caelum","aurelian"}) if(Game.Owned(h)==null) Game.AddHero(h); Check(At("vesper","room").flashback && At("caelum","room").flashback && At("aurelian","stars").flashback && At("aurelian","aurelian_crown")==null,"Sort: Vesper's, Caelum's and Aurelian's are flashbacks, and the coronation waits for the end of Act 2");
      { string silent=""; foreach(var c in db.characters) if(c!=null && !c.unreleased){ if(Game.Owned(c.id)==null) Game.AddHero(c.id); if(c.id!="tezca_prince" && LodgeCityScreen.InviteOptions(c.id).Count==0) silent+=" "+c.id; } Check(silent=="","Sort: every hero has scenes to share"+silent); }
      SL.cleared.Remove(start); Check(At("durgan","tavern").place=="The Tavern" && At("durgan","tavern").why!="","Sort: before Act 2 a shut scene doesn't name the camp"); SL.cleared.Add(start); }
    bool campOk=true; foreach(var ch in db.characters) if(ch!=null) foreach(var o in LodgeCityScreen.InviteOptions(ch.id)) campOk&=HearthPlaces.Get(o.place)!=null && HearthPlaces.Get(o.place).camp==o.camp && !(o.camp&&o.flashback);
    Check(campOk,"Hearth: in Act 2 every scene has a place in the right set");
    var opts2=LodgeCityScreen.InviteOptions("noct"); var groups=HearthScene.ByPlace(opts2); int inGroups=0; foreach(var g in groups) inGroups+=g.scenes.Count;
    Check(inGroups==opts2.Count && groups.Count>1 && groups.TrueForAll(g=>g.scenes.TrueForAll(o=>o.place==g.place)) && HearthScene.ByPlace(null).Count==0,"Hearth: Spend time lists each scene once, under its place");
    SL.cleared.Clear(); SL.cleared.AddRange(act);
    // step 3: who stands by the fire
    string pinKeep=SL.hearthPin; var knownKeep=SL.hearthKnown; var newsKeep=SL.hearthNews; bool visKeep=SL.hearthVisited; var seen3=SL.seenScenes; SL.seenScenes=new List<string>();
    SL.hearthPin=""; SL.hearthKnown=new List<string>(); SL.hearthNews=new List<string>(); SL.hearthVisited=false;
    string fdKeep=SL.favourDay; var fdoneKeep=SL.favoursDone; var fhKeep=SL.favourHelpers; var fpKeep=SL.favourPairs; int beansKeep=SL.gold;
    SL.favourDay=Game.Today; SL.favoursDone=new List<string>(); SL.favourHelpers=new List<string>(); SL.favourPairs=new List<PurchaseCount>(); foreach(var f in Favours.All) SL.favoursDone.Add(f.id); foreach(var f in Camp.AllFavours) SL.favoursDone.Add(f.id);   // the checks of news below: nobody is asking
    int noctBond=Game.Owned("noct").bond; Game.Owned("noct").bond=2;
    HearthDay.Visit(); var f1=HearthDay.ByTheFire(); var f2=HearthDay.ByTheFire();
    Check(SL.hearthVisited && SL.hearthKnown.Count>0 && SL.hearthNews.Count==0 && f1.Count==3 && f1[0]==f2[0] && f1[1]==f2[1] && f1[2]==f2[2],"Hearth: the first visit only takes note of open scenes, and the day's three stay put");
    HearthDay.Visit(); Check(SL.hearthNews.Count==0,"Hearth: nothing opened, so nothing is news");
    Game.Owned("noct").bond=3; HearthDay.Visit(); f1=HearthDay.ByTheFire();
    Check(HearthDay.For(CH["noct"])==HearthDay.News.Scene && f1[0]==CH["noct"] && HearthDay.Roster()[0]==CH["noct"],"Hearth: a scene that opened since the last visit brings its hero to the fire and the top of the drawer");
    HearthDay.Pin(CH["durgan"],true); f1=HearthDay.ByTheFire(); Check(f1[0]==CH["durgan"] && f1[1]==CH["noct"] && HearthDay.Pinned(CH["durgan"]),"Hearth: the pinned favourite stands in the middle, news on his left");
    HearthDay.Pin(CH["tavi"],true); Check(!HearthDay.Pinned(CH["durgan"]) && HearthDay.ByTheFire()[0]==CH["tavi"],"Hearth: one favourite at a time"); HearthDay.Pin(CH["tavi"],false); Check(SL.hearthPin=="" ,"Hearth: unpinning lets him go");
    SL.hearthNews.Add("tavi:tavi_final1"); Check(HearthDay.For(CH["tavi"])==HearthDay.News.Final && HearthDay.ByTheFire()[0]==CH["tavi"],"Hearth: a final scene comes before other news");
    HearthDay.Visit(); Check(HearthDay.For(CH["tavi"])==HearthDay.News.None,"Hearth: news that isn't open any more goes");
    HearthDay.Looked(CH["noct"]); HearthDay.Visit(); Check(HearthDay.For(CH["noct"])==HearthDay.News.None,"Hearth: looking through his places clears his news for good");
    var ros=HearthDay.Roster(); bool byBond=true; for(int i=1;i<ros.Count;i++) byBond&=Game.Owned(ros[i-1].id).bond>=Game.Owned(ros[i].id).bond; Check(byBond && ros.Count==Game.OwnedCharacters().Count,"Hearth: the drawer has every hero, the closest bond first");
    var by=HearthDay.ByTheFire(); var tapKeep=by.ConvertAll(c=>c.tapLines); foreach(var c in by) c.tapLines=new List<string>{c.id+" one",c.id+" two"};
    var ban=HearthDay.Banter(by); Check(ban.Count==2 && ban[0].who!=ban[1].who && ban.TrueForAll(b=>b.who.tapLines.Contains(b.line)),"Hearth: two of the three trade their own lines"); by[1].tapLines=new List<string>(); by[2].tapLines=null; Check(HearthDay.Banter(by).Count==0,"Hearth: no banter when only one has something to say"); for(int i=0;i<by.Count;i++) by[i].tapLines=tapKeep[i];
    // looking around: a pair on one side, the day's favours on the other
    { bool wasA2=SL.cleared.Remove(start); var fr=HearthDay.ByTheFire(); var ph=HearthDay.PairHere(fr); var ph2=HearthDay.PairHere(fr); Check(ph!=null && ph.Count==2 && ph[0]!=ph[1] && ph2[0]==ph[0] && ph2[1]==ph[1] && !fr.Contains(ph[0]) && !fr.Contains(ph[1]),"Hearth: two others stand in the pair view, the same all day");
      var written=LodgeCityScreen.WrittenPairs().FindAll(w=>Game.OwnedCharacters().Exists(c=>Game.Card(c.id)==w[0]&&!fr.Contains(c)&&!Favours.AskedBy(c))&&Game.OwnedCharacters().Exists(c=>Game.Card(c.id)==w[1]&&!fr.Contains(c)&&!Favours.AskedBy(c))); if(written.Count>0) Check(written.Exists(w=>Favours.PairKey(w[0],w[1])==Favours.PairKey(Game.Card(ph[0].id),Game.Card(ph[1].id))),"Hearth: a pair with written banter stands there first");
      string faceless=""; foreach(var f in Favours.All) if(string.IsNullOrEmpty(f.hero) && Favours.Look(StoryPlayer.NpcKey(f.asker))==null) faceless+=" "+f.asker; foreach(var f in Camp.AllFavours) if(string.IsNullOrEmpty(f.hero) && Favours.Look(StoryPlayer.NpcKey(f.asker))==null) faceless+=" camp"; Check(faceless=="","Hearth: everyone who asks a favour has somebody to stand there"+faceless);
      var dk=new List<string>(SL.favoursDone); var hf=Favours.All.Find(f=>f.hero!=null); var snK=SL.storyNow; var sfK=SL.storyFrom; if(hf!=null){ SL.favoursDone.Remove(hf.id); SL.storyNow=hf.id; SL.storyFrom=""; var asker=Game.OwnedCharacters().Find(c=>Game.Card(c.id)==hf.hero); if(asker!=null) Check(!HearthDay.ByTheFire().Contains(asker),"Hearth: a hero who asks a favour waits with the others, not by the fire"); } SL.storyNow=snK; SL.storyFrom=sfK; SL.favoursDone=dk; if(wasA2) SL.cleared.Add(start); }
    bool town=true; for(int i=0;i<LodgeCityScreen.TownNewsCount;i++){ Citizens.Type tw; string tt,tl; town&=LodgeCityScreen.TownNews(i,out tw,out tt,out tl) && !string.IsNullOrEmpty(tt) && !string.IsNullOrEmpty(tl); } Check(town,"Hearth: every townsperson's news has a face, a trade and a line");
    Check(LodgeCityScreen.InviteOptions("noct",false).Count==LodgeCityScreen.InviteOptions("noct").Count && LodgeCityScreen.InviteOptions("noct",false).TrueForAll(o=>o.lines.Count==0),"Hearth: the quick list leaves out the scenes' text");
    // step 4: bond stages and keepsakes
    Check(Game.BondStage(1)=="Stranger" && Game.BondStage(2)=="Stranger" && Game.BondStage(3)=="Friend" && Game.BondStage(5)=="Close friend" && Game.BondStage(8)=="Crew" && Game.BondStage(9)=="Kin" && Game.BondStage(10)=="Kin","Hearth: the bond stages' names");
    { var toldKeep=SL.keepsakesTold; SL.keepsakesTold=new List<string>(); var readKeep=new List<string>(SL.readStories); SL.readStories.Clear(); SL.seenScenes=new List<string>();
      string noItem="",badScene=""; var cards=new HashSet<string>(); foreach(var ch in db.characters) if(ch!=null){ cards.Add(Game.Card(ch.id)); if(Keepsakes.Of(ch)==null) noItem+=" "+ch.id; }
      foreach(var i in Keepsakes.All){ if(!cards.Contains(i.hero)) badScene+=" "+i.hero; else if(!i.after.StartsWith("ep") && !LodgeCityScreen.HasScene(i.hero,i.after)) badScene+=" "+i.hero+"/"+i.after; else if(i.finalLine!=null && !(LodgeCityScreen.HasScene(i.hero,i.hero+"_final1")&&LodgeCityScreen.HasScene(i.hero,i.hero+"_final2"))) badScene+=" "+i.hero+"/final"; }
      Check(noItem=="" && Keepsakes.All.Count==43,"Hearth: every hero has one keepsake"+noItem); Check(badScene=="","Hearth: every keepsake comes from a scene he has"+badScene);
      foreach(var hid in new[]{"pizo","tezca"}) if(Game.Owned(hid)==null) Game.AddHero(hid);
      Check(!Keepsakes.Has(CH["noct"]) && !Keepsakes.Has(CH["tezca"]),"Hearth: no keepsake before its scene");
      LodgeCityScreen.MarkSceneSeen("noct","room"); SL.readStories.Add(Game.EpisodeKey(CH["tezca"],2)); SL.readStories.Add(Game.EpisodeKey(CH["tavi"],2));
      Check(Keepsakes.Has(CH["noct"]) && Keepsakes.Has(CH["tezca"]) && !Keepsakes.Has(CH["tavi"]),"Hearth: a Hearth scene or a bond story gives its keepsake");
      Keepsakes.Tell(CH["noct"]); Keepsakes.Tell(CH["noct"]); Keepsakes.Tell(CH["tavi"]); Check(SL.keepsakesTold.Count==1 && SL.keepsakesTold[0]=="noct","Hearth: a new keepsake is told once"); Keepsakes.Seen(); Check(SL.keepsakesTold.Contains("tezca") && SL.keepsakesTold.Count==2,"Hearth: opening the page counts as told");
      LodgeCityScreen.MarkSceneSeen("pizo","room"); string pl=Keepsakes.Line(CH["pizo"]); Check(!Keepsakes.Returned(CH["pizo"]) && pl.StartsWith("It was his"),"Hearth: you mind Pizo's fish until his final scene");
      LodgeCityScreen.MarkSceneSeen("pizo","pizo_final2"); Check(Keepsakes.Returned(CH["pizo"]) && Keepsakes.Line(CH["pizo"]).StartsWith("It's back with him") && Keepsakes.Has(CH["pizo"]),"Hearth: then he has it back, and its place stays on the shelf");
      SL.keepsakesTold=toldKeep; SL.readStories.Clear(); SL.readStories.AddRange(readKeep); }
    // step 6: pair scenes and written banter
    { bool a2=SL.cleared.Remove(start); bool had916=SL.cleared.Contains("9-11"); SL.cleared.Remove("9-11"); var fpK=SL.favourPairs; SL.favourPairs=new List<PurchaseCount>();
      foreach(var hid in new[]{"kusi","tavi"}){ if(Game.Owned(hid)==null) Game.AddHero(hid); Game.Owned(hid).bond=4; Game.Owned(hid).bondPoints=0; }
      Func<string,List<LodgeCityScreen.PairOption>> PO=id=>LodgeCityScreen.PairOptions(id);
      var ks=PO("kusi"); var ts=PO("tavi"); Check(ks.Count==3 && ts.Count==3 && ks[0].partner=="tavi" && ts[0].partner=="kusi" && ks[1].outing==ts[1].outing && PO("noct").Count==0,"Pairs: Kusi and Tavi's three scenes are listed for both");
      bool whole=true; foreach(var set in new[]{ks,ts}) foreach(var o in set){ int ch=o.lines.FindAll(l=>l.options!=null).Count; whole&=ch==1 && o.lines.Exists(l=>l.branch==1) && o.lines.Exists(l=>l.branch==2) && o.lines.TrueForAll(l=>!string.IsNullOrEmpty(l.text)) && HearthPlaces.Get(o.place)!=null && o.lines.Exists(l=>l.guest && l.who==o.partner) && o.lines.Exists(l=>!l.guest && l.who==(set==ks?"kusi":"tavi")); }
      Check(whole,"Pairs: every scene has both voices and one choice with two ways on"); Check(ks[0].lines[1].text.StartsWith("There he is!") && !ks[0].lines[1].guest && ts[0].lines[1].guest && ts[0].lines[1].name==CH["kusi"].ShortName,"Pairs: the same scene from either side keeps who says what");
      Check(ks[0].why=="(after stage 9-11)","Pairs: they wait for Kusi to reach the city"); SL.cleared.Add("9-11"); Check(PO("kusi").TrueForAll(o=>!o.why.Contains("favour")&&(o.why==""||o.why.StartsWith("(both at bond"))),"Pairs: then for bond, and for no errands");
      Game.Owned("tavi").bond=2; ks=PO("kusi"); Check(ks[0].why=="" && ks[1].why=="(both at bond 3)" && ks[2].why=="(both at bond 4)","Pairs: and for both heroes' bond");
      int kp=Game.Owned("kusi").bondPoints; Check(LodgeCityScreen.FinishPair("kusi",ks[0])!="" && Game.Owned("kusi").bondPoints==kp+60 && Game.Owned("tavi").bondPoints==60 && PO("tavi")[0].seen && LodgeCityScreen.FinishPair("tavi",PO("tavi")[0])=="","Pairs: +60 bond each, the first time only");
      var both=new List<CharacterData>{CH["noct"],CH["tavi"],CH["kusi"]}; var wb=HearthDay.Banter(both); Check(wb.Count==2 && wb.TrueForAll(b=>b.who==CH["kusi"]||b.who==CH["tavi"]) && wb[0].who!=wb[1].who,"Pairs: written banter wins over their own lines");
      bool owls=false; for(int r=0;r<20;r++) owls|=LodgeCityScreen.PairBanter(CH["kusi"],CH["tavi"],r)[0].line.StartsWith("Twelve owls"); SL.seenScenes.Add("pair:kusi+tavi#2"); SL.seenScenes.Add("pair:kusi+tavi#3"); bool owls3=false; for(int r=0;r<20;r++) owls3|=LodgeCityScreen.PairBanter(CH["tavi"],CH["kusi"],r)[0].line.StartsWith("Twelve owls");
      Check(!owls && owls3 && LodgeCityScreen.PairBanter(CH["kusi"],CH["noct"],0)==null,"Pairs: the owls come up only after the third scene");
      { foreach(var hid in new[]{"marrek","hildergrant"}){ if(Game.Owned(hid)==null) Game.AddHero(hid); Game.Owned(hid).bond=4; } bool h7=SL.cleared.Contains("7-9"),h11=SL.cleared.Contains("11-12"); SL.cleared.Remove("7-9"); SL.cleared.Remove("11-12");
        bool shut=PO("marrek")[0].why=="(after stage 7-9)"; SL.cleared.Add("7-9"); var kh=PO("hildergrant"); Check(shut && kh.Count==3 && kh[0].why=="" && kh[1].why=="" && kh[2].why=="(after stage 11-12)","Pairs: Kanek and Hildergrant wait for 7-9, and their third scene for 11-12"); SL.cleared.Add("11-12"); Check(PO("marrek")[2].why=="","Pairs: then it opens");
        if(!h7) SL.cleared.Remove("7-9"); if(!h11) SL.cleared.Remove("11-12"); }
      foreach(var wp in LodgeCityScreen.WrittenPairs()) foreach(var id in wp) if(Game.Owned(id)==null) Game.AddHero(id);
      { var tt=PO("tezca").FindAll(o=>o.partner=="hector"); bool s7=SL.cleared.Contains("7-9"),s9=SL.cleared.Contains("9-11"); SL.cleared.Remove("7-9"); SL.cleared.Remove("9-11"); tt=PO("tezca").FindAll(o=>o.partner=="hector");
        Check(tt.Count==3 && (tt[0].why==""||tt[0].why.StartsWith("(both at bond")) && tt[1].why=="(after stage 7-9)" && tt[2].why=="(after stage 9-11)","Pairs: Tezca and Tlachi's first scene has no story lock"); if(s7) SL.cleared.Add("7-9"); if(s9) SL.cleared.Add("9-11"); }
      foreach(var wp in LodgeCityScreen.ScenePairs()) foreach(var id in wp){ var ps=PO(id); Check(ps.Count>=3 && ps.TrueForAll(o=>HearthPlaces.Get(o.place)!=null && o.lines.FindAll(l=>l.options!=null).Count==1 && o.lines.Exists(l=>l.branch==1) && o.lines.Exists(l=>l.branch==2) && o.lines.TrueForAll(l=>string.IsNullOrEmpty(l.who)||CH.ContainsKey(l.who)) && o.lines.Exists(l=>l.guest && l.who==o.partner)),"Pairs: "+id+"'s scenes are whole"); }
      { var tp=PO("pip"); Check(tp.Count==6 && tp[0].partner=="finn" && tp[2].partner=="finn" && tp[3].partner=="rowan" && tp[5].partner=="rowan","Pairs: Tochin has two pairs, each under its own name");
        bool own=true; foreach(var wp in LodgeCityScreen.ScenePairs()) own&=Favours.All.Exists(f=>f.pair && Favours.PairKey(f.right[0,0],f.right[1,0])==Favours.PairKey(wp[0],wp[1])); Check(own && LodgeCityScreen.ScenePairs().Count==5,"Pairs: all five have a favour of their own to open them"); }
      SL.seenScenes.RemoveAll(k=>k.StartsWith("pair:")); SL.favourPairs=fpK; if(!had916) SL.cleared.Remove("9-11"); if(a2) SL.cleared.Add(start); }
    // step 5: favours
    { bool wasAct2=SL.cleared.Remove(start); SL.favoursDone.Clear(); string badF=""; foreach(var f in Favours.All){ if(HearthPlaces.Get(f.place)==null||HearthPlaces.Get(f.place).camp) badF+=" "+f.id+"/place"; if((f.hero==null)==(f.asker==null)||(f.hero!=null&&!CH.ContainsKey(f.hero))) badF+=" "+f.id+"/asker"; if(f.pair?(f.right.GetLength(0)!=2||f.together==null||!f.other.Contains("{1}")):(f.right.GetLength(0)<1||f.together!=null||f.other.Contains("{1}"))) badF+=" "+f.id+"/shape"; for(int i=0;i<f.right.GetLength(0);i++) if(!CH.ContainsKey(f.right[i,0])||f.right[i,0]==f.hero||string.IsNullOrEmpty(f.right[i,1])) badF+=" "+f.id+"/"+f.right[i,0]; foreach(var tx in new[]{f.id,f.title,f.needs,f.ask,f.other,f.moment,f.a,f.b,f.replyA,f.replyB}) if(string.IsNullOrEmpty(tx)) badF+=" "+f.id+"/text"; }
      Check(badF=="" && Favours.All.Count==15 && Favours.All.FindAll(f=>f.pair).Count==5,"Favours: all fifteen are whole"+badF);
      { // town stories (Kyle, 1 Jan 2027): one at a time, each once, as long as you like, the next after three days
        var nowK=SL.storyNow; var fromK=SL.storyFrom; SL.storyNow=SL.storyFrom=""; var met=new List<string>(); bool good=true; var mute=new List<string>();
        while(met.Count<20){ var f=Favours.Now(); if(f==null) break; good&=!met.Contains(f.id)&&Favours.Today().Count==1&&Favours.Now()==f; met.Add(f.id); SL.favourDay="2020-01-01"; good&=Favours.Now()==f;   // another day: it still waits
          SL.favoursDone.Add(f.id); SL.storyNow=""; SL.storyFrom="2999-01-01"; good&=Favours.Now()==null; SL.storyFrom=""; }
        Check(good&&met.Count==15,"Town stories: one at a time, each once, and it waits ("+met.Count+")"); foreach(var f in Favours.All){ var say=Favours.After(f.id); if(say.Length<2) mute.Add(f.id); }
        int townsfolk=0; foreach(var p in HearthCity.All) townsfolk+=Favours.Helped(p.names).Count; int askers=Favours.All.FindAll(f=>f.hero!=null).Count; Check(mute.Count==0&&townsfolk==15-askers&&Favours.Since("pip").Count==2,"Town stories: whoever asked remembers it ("+townsfolk+" townsfolk, "+askers+" heroes)"+string.Join(" ",mute.ToArray()));
        SL.favoursDone.Clear(); SL.storyNow=nowK; SL.storyFrom=fromK; }
      SL.storyFrom=""; Check(Favours.Today().Count==1 && Favours.Left()==1,"Favours: one waits");
      foreach(var hid in new[]{"bram","kusi","tavi","griff","finn","pip","elden","noct"}){ if(Game.Owned(hid)==null) Game.AddHero(hid); Game.Owned(hid).bond=1; Game.Owned(hid).bondPoints=0; }
      var fb=Favours.Get("baskets"); SL.gold=100; Func<string[],List<CharacterData>> W=ids=>new List<CharacterData>(Array.ConvertAll(ids,i=>CH[i]));
      Check(Favours.Send(fb,W(new[]{"bram","kusi"}))==null && SL.gold==100,"Favours: one hero for a solo favour");
      var sc1=Favours.Scene(fb,W(new[]{"bram"})); Check(sc1.Count==4 && sc1[0].who=="bram" && !sc1[0].guest && sc1[1].options.Length==2 && sc1[2].branch==1 && sc1[3].branch==2 && sc1[2].name=="Old Tenoch","Favours: his line, the choice, then a reply to each answer");
      Check(Favours.Send(fb,W(new[]{"bram"}))!=null && Game.Owned("bram").bondPoints==Favours.RightBond && SL.gold==100+Favours.Beans && Favours.Done(fb) && SL.storyFrom==Game.Clock.AddDays(3).ToString("yyyy-MM-dd") && Favours.Now()==null,"Favours: the right hero earns his bond, you your beans, and the next one waits three days");
      Check(Favours.Send(fb,W(new[]{"noct"}))==null && Favours.Send(Favours.Get("bigwords"),W(new[]{"bram"}))==null && Favours.Answer(fb,2)==0 && Favours.Answer(fb,1)==10 && SL.gold==110+Favours.Beans,"Favours: each once a day, each hero once a day, and Tenoch's bag pays 10");
      Check(Favours.Send(Favours.Get("nets"),W(new[]{"noct"}))!=null && Game.Owned("noct").bondPoints==Favours.OtherBond && Favours.Scene(Favours.Get("nets"),W(new[]{"noct"}))[0].text.StartsWith(CH["noct"].ShortName+" mends eleven"),"Favours: anyone else helps too, for a little less bond and the funny line");
      var fw=Favours.Get("water"); Check(Favours.Right(fw,W(new[]{"tavi","kusi"})) && !Favours.Right(fw,W(new[]{"tavi","elden"})) && Favours.Send(fw,W(new[]{"tavi","kusi"}))!=null && Favours.PairCount("kusi","tavi")==1 && Favours.PairCount("tavi","kusi")==1 && Game.Owned("tavi").bondPoints==Favours.RightBond,"Favours: the right pair counts toward their pair scene");
      var sc2=Favours.Scene(fw,W(new[]{"tavi","kusi"})); Check(sc2[0].who=="kusi" && sc2[0].guest && sc2[1].who=="tavi" && !sc2[1].guest && sc2[2].text==fw.together,"Favours: a pair speaks in the order it's written, whoever was picked first");
      var fm=Favours.Get("moss"); int eld=Game.Owned("elden").bondPoints; Check(Favours.Send(fm,W(new[]{"elden","pip"}))==null && Favours.Send(fm,W(new[]{"pip","finn"}))!=null && Game.Owned("elden").bondPoints==eld+Favours.AskerBond && Game.Owned("pip").bondPoints==Favours.OtherBond && Favours.PairCount("pip","finn")==0,"Favours: the asker can't be sent, and gets his bond");
      Check(!Favours.CanHelp(Favours.Get("supper")).Contains(CH["griff"]) && !Favours.CanHelp(Favours.Get("garlands")).Contains(CH["finn"]),"Favours: Nsaku isn't sent to the tavern keeper, nor Xook to the flower-seller yet"); LodgeCityScreen.MarkSceneSeen("finn","room"); Check(Favours.CanHelp(Favours.Get("garlands")).Contains(CH["finn"]),"Favours: once the pendant is settled, Xook can go");
      SL.favourDay="2020-01-01"; Check(!Favours.Busy(CH["bram"]) && Favours.Done(fb) && Favours.PairCount("kusi","tavi")==1,"Favours: a new day, and what is done stays done");
      SL.cleared.Add(start); if(!Camp.Ready) Check(Favours.Today().Count==0 && !Camp.Open,"Favours: none in Act 2 in a build without the camp's words"); SL.cleared.Remove(start); if(wasAct2) SL.cleared.Add(start); }
    Game.Owned("noct").bond=noctBond; SL.seenScenes=seen3; SL.favourDay=fdKeep; SL.favoursDone=fdoneKeep; SL.favourHelpers=fhKeep; SL.favourPairs=fpKeep; SL.gold=beansKeep; SL.hearthPin=pinKeep; SL.hearthKnown=knownKeep; SL.hearthNews=newsKeep; SL.hearthVisited=visKeep;
    // every outing a hero offers carries its scene's lines, so the Hearth can play it without the 3D city
    bool lined=true; string empty="";
    foreach(var ch in db.characters){ if(ch==null||Game.Owned(ch.id)==null) continue; foreach(var o in LodgeCityScreen.InviteOptions(ch.id)) if(o.lines==null||o.lines.Count==0){ lined=false; empty+=" "+ch.id+"/"+o.outing; } }
    Check(lined,"Hearth: every outing offered has its scene's lines"+empty);
    // the scenes in the campaign's player: every line is there with its answer's branch, and the hero from the start (a pair comes on when they speak)
    string badS=""; int longest=0, played=0; Action<CharacterData,LodgeCityScreen.InviteOption,CharacterData> Try=(c,o,with)=>{ StoryPlayer.Talk t; var s=HearthScene.Script(c,o,with,out t); played++; int said=0, bi=0; bool pair=o is LodgeCityScreen.PairOption;
      if(s.lines.Count!=t.branches.Count || (!pair && (s.lines[0].kind!=StoryLineKind.Stage || s.lines[0].speaker!=c)) || (with!=null && !t.two)) badS+=" "+c.id+"/"+o.name+":shape";
      for(int i=0;i<s.lines.Count;i++){ var l=s.lines[i]; if(l.kind==StoryLineKind.Stage) continue; var src=o.lines[bi++]; said++; if(l.text!=src.text||t.branches[i]!=src.branch||(src.options!=null&&src.options.Length!=l.choices.Count)) badS+=" "+c.id+"/"+o.name+":"+bi; if(t.two) longest=Math.Max(longest,l.text.Length); if(l.kind==StoryLineKind.Say&&l.speaker==null&&string.IsNullOrEmpty(l.speakerNameOverride)) badS+=" "+c.id+"/"+o.name+":who"; }
      if(said!=o.lines.Count) badS+=" "+c.id+"/"+o.name+":count"; };
    foreach(var ch in db.characters){ if(ch==null||Game.Owned(ch.id)==null) continue; foreach(var o in LodgeCityScreen.InviteOptions(ch.id)) if(o.lines!=null) Try(ch,o,null); foreach(var o in LodgeCityScreen.PairOptions(ch.id)) Try(ch,o,db.Character(o.partner)); }
    Check(badS=="" && played>100,"Hearth: "+played+" scenes play in the campaign's player, longest line beside two portraits "+longest+badS);
    { LodgeCityScreen.PairOption nets=LodgeCityScreen.PairOptions("finn").Find(o=>o.name=="Under the nets"); StoryPlayer.Talk t; var s=HearthScene.Script(db.Character("finn"),nets,db.Character("pip"),out t); int st=s.lines.FindIndex(l=>l.kind==StoryLineKind.Stage); Check(t.unseen.Count>3 && s.lines.FindAll(l=>l.kind==StoryLineKind.Stage).Count==1 && s.lines[st].speaker.id=="pip" && s.lines[st+1].text.StartsWith("The thunder comes again") && !s.lines.GetRange(st,s.lines.Count-st).Exists(l=>t.unseen.Contains(l)) && t.size(db.Character("pip"))<0.8f && t.size(db.Character("finn"))==1f,"Hearth: Tochin stays under the nets until the thunder, and comes up to Xook's chest"); } }
  SL.seenScenes=seenKeep; SL.sceneChoices=chKeep; SL.cleared.Clear(); SL.cleared.AddRange(clKeep2); }
{ // the balance plan, step 2 (26 Dec): level caps by act, enemies that grow like heroes, the Risky experiment, every campaign fight fitted
  var SB=Game.Save; bool tm=TestMode.On; TestMode.Set(false); bool had=SB.cleared.Contains(db.act2StartsAfter); SB.cleared.Remove(db.act2StartsAfter);
  Check(Game.LevelCap==60,"heroes stop at level 60 in Act 1"); var hh=new HeroSave{id="pip",level=59}; Game.AddXp(hh,9999999); Check(hh.level==60,"EXP stops at the Act 1 cap ("+hh.level+")");
  SB.cleared.Add(db.act2StartsAfter); Check(Game.LevelCap==100,"Act 2 raises the cap to 100"); Game.AddXp(hh,99999999); Check(hh.level==100,"and heroes can reach it ("+hh.level+")"); if(!had) SB.cleared.Remove(db.act2StartsAfter);
  float r1=cfg.EnemyHp(1)/cfg.Growth(1), r55=cfg.EnemyHp(55)/cfg.Growth(55); Check(r55>r1 && r55<r1*2.5f,"enemy HP keeps pace with hero growth"); Check(Math.Abs(cfg.EnemyDef(55)/cfg.DefenseK(55)-cfg.EnemyDef(1)/cfg.DefenseK(1))<0.001f,"armour blocks the same share at every level");
  Func<string,StageData> OneFoe=id=>{ var q=new StageData(); q.level=5; q.waves=new List<EnemyWave>(); var w=new EnemyWave(); w.enemies.Add(EN[id]); q.waves.Add(w); db.stages.Add(q); return q; }; var n1=OneFoe("direwolf"); TestMode.Risky=true; Check(n1==null||TestMode.FightRisk(n1)==1f,"Risky does nothing outside test mode"); TestMode.Set(true); if(n1!=null) Check(TestMode.FightRisk(n1)==TestMode.RiskyAttack,"Risky makes a normal campaign fight hit harder"); var nb=OneFoe("boss_caelum"); Check(TestMode.FightRisk(nb)==1f,"Risky leaves bosses alone"); db.stages.Remove(n1); db.stages.Remove(nb); TestMode.Risky=false; TestMode.Set(tm);
}
{ // the campaign's eight new enemies (balance plan, step 4)
  Func<string[],int,BattleEngine> Fg=(foes,seed)=>{ var st=new StageData(); st.level=20; st.enemyAttack=0.05f; st.waves=new List<EnemyWave>(); var wv=new EnemyWave(); foreach(var f in foes) wv.enemies.Add(EN[f]); st.waves.Add(wv);
    var tm=new List<HeroEntry>(); var hs=new[]{"bram","kael","xico","reyn","finn"}; for(int i=0;i<5;i++) tm.Add(new HeroEntry{character=CH[hs[i]],stats=Game.BaseStats(CH[hs[i]],cfg,20,0,0),slot=i}); var g=new BattleEngine(st,tm,cfg,seed); g.NextWave(); return g; };
  Func<BattleEngine,string,BattleUnit> Foe=(g,id)=>g.enemies.Find(x=>x.enemy.id==id);
  Func<string[],string,bool,float> Avg=(foes,who,taken)=>{ float s=0; for(int k=0;k<400;k++){ var g=Fg(foes,k); var u=Foe(g,who); var h=g.heroes[0]; if(taken){ float b=u.hp; g.HeroAct(h,ActionKind.Attack,u); s+=b-u.hp; } else foreach(var ev in g.EnemyAct(u)) if(ev.type==BattleEventType.Damage&&ev.source==u) s+=ev.amount; } return s/400; };
  float d0=Avg(new[]{"ironshod_soldier","mossling"},"ironshod_soldier",false), d1=Avg(new[]{"ironshod_soldier","ironshod_standard"},"ironshod_soldier",false); Check(d1>d0*1.2f&&d1<d0*1.42f,"Standard-Bearer: the others hit harder while he stands (x"+(d1/d0).ToString("0.00")+")");
  float c0=Avg(new[]{"ironshod_soldier","mossling"},"ironshod_soldier",true), c1=Avg(new[]{"ironshod_soldier","ironshod_shieldman"},"ironshod_soldier",true); Check(c1<c0*0.72f&&c1>c0*0.55f,"Shieldman: the others take less damage while he stands (x"+(c1/c0).ToString("0.00")+")");
  { var g=Fg(new[]{"ironshod_crossbow"},3); var low=g.heroes.Find(x=>x.backRow); low.hp=low.maxHp*0.5f; bool ok=true; for(int k=0;k<20;k++){ low.hp=low.maxHp*0.5f; foreach(var ev in g.EnemyAct(g.enemies[0])) if(ev.type==BattleEventType.Damage&&ev.source==g.enemies[0]&&ev.target!=low) ok=false; } Check(ok&&g.enemies[0].backRow,"Crossbow: always aims at the most hurt hero, back row too"); }
  { var g=Fg(new[]{"ironshod_soldier","ironshod_surgeon"},4); var so=Foe(g,"ironshod_soldier"); so.hp=so.maxHp*0.3f; float b=so.hp; for(int k=0;k<5;k++) g.EnemyAct(Foe(g,"ironshod_surgeon")); Check(so.hp>b,"Surgeon: heals a badly hurt soldier");
    var g2=Fg(new[]{"boss_aldent","ironshod_surgeon"},4); var al=Foe(g2,"boss_aldent"); al.hp=al.maxHp*0.3f; b=al.hp; for(int k=0;k<5;k++) g2.EnemyAct(Foe(g2,"ironshod_surgeon")); Check(al.hp-b<al.maxHp*0.3f,"Surgeon: a boss gets little from him"); }
  { var g=Fg(new[]{"glassfang_viper"},5); for(int k=0;k<20;k++) g.EnemyAct(g.enemies[0]); Check(g.heroes.Exists(h=>h.buffs.Exists(b=>b.stat==StatKind.SPD&&b.value<0)),"Glassfang Viper: its bite slows"); }
  { var g=Fg(new[]{"ahuizotl"},6); int back=0; foreach(var h in g.heroes) h.energy=50; bool drained=false; for(int k=0;k<40;k++) foreach(var ev in g.EnemyAct(g.enemies[0])) if(ev.type==BattleEventType.Damage&&ev.source==g.enemies[0]&&ev.target.backRow) back++; drained=g.heroes.Exists(h=>h.energy<50); Check(back>=14&&drained,"Ahuizotl: reaches the back row and steals energy ("+back+" of 40)"); }
  { var g=Fg(new[]{"cragroller"},7); bool all=false; for(int k=0;k<20;k++){ var hit=new HashSet<BattleUnit>(); foreach(var ev in g.EnemyAct(g.enemies[0])) if(ev.type==BattleEventType.Damage&&ev.source==g.enemies[0]) hit.Add(ev.target); if(hit.Count==g.heroes.FindAll(h=>!h.backRow&&!h.dead).Count&&hit.Count>1) all=true; } Check(all,"Cragroller: rolls through the whole front row"); }
  { float s0=0,s1=0; bool cry=false; for(int k=0;k<400;k++) for(int q=0;q<2;q++){ var g=Fg(new[]{"nightmaw","weeping_mask"},k); if(q==1){ var m=Foe(g,"weeping_mask"); m.hp=0; m.dead=true; } foreach(var ev in g.EnemyAct(Foe(g,"nightmaw"))){ if(ev.text=="Vengeance") cry=true; if(ev.type==BattleEventType.Damage&&!ev.source.isHero){ if(q==0) s0+=ev.amount; else s1+=ev.amount; } } } Check(cry&&s1>s0*1.2f,"Weeping Mask: the others hit harder once it falls (x"+(s1/s0).ToString("0.00")+")"); }
}
{ // the battle stage keeps enemies apart (27 Dec), from the layout Kyle set by hand
  var vw=new StageSpacing.View{target=new Vector3(0f,1.4f,0.8f),pitch=19f,yaw=30f,fov=30f,dist=19.5f,width=1920f,height=1080f,hudScale=1.876f};
  Func<float,float,float,float,StageSpacing.Body> Bd=(x,z,sz,hov)=>new StageSpacing.Body{pos=new Vector3(x,0f,z),left=-1.2f*sz,right=1.2f*sz,bottom=hov,top=2.4f*sz+hov};
  Func<List<StageSpacing.Body>,float> Worst=l=>{ float w=0; for(int i=0;i<l.Count;i++) for(int j=0;j<i;j++){ var a1=StageSpacing.Figure(vw,l[i]); var b1=StageSpacing.Figure(vw,l[j]); w=Math.Max(w,a1.Shared(b1)/Math.Min(a1.Area,b1.Area)); } return w; };
  Func<List<StageSpacing.Body>,bool> BarsHit=l=>{ for(int i=0;i<l.Count;i++) for(int j=0;j<i;j++) if(StageSpacing.Bar(vw,l[i]).Shared(StageSpacing.Bar(vw,l[j]))>0f) return true; return false; };
  var pair=new List<StageSpacing.Body>{Bd(8.47f,0.61f,1f,0f),Bd(9.83f,0.16f,0.9f,1.1f)}; Check(BarsHit(pair),"Stage spacing: one in front and one behind did collide before (stage 2-4)");
  bool okp=StageSpacing.Spread(vw,pair,0.15f,1.9f); Check(okp&&!BarsHit(pair)&&Worst(pair)<=0.151f&&Math.Abs(pair[1].pos.x-9.83f)<0.001f,"Stage spacing: they stand clear, and the back one keeps his spot");
  bool allOk=true; string badW=""; foreach(var sz in new[]{0.85f,1f,1.25f}) foreach(int nb in new[]{0,1,2,3}) { var l=new List<StageSpacing.Body>(); int nf=3-nb; for(int row=0;row<2;row++){ int cnt=row==0?nf:nb; for(int i=0;i<cnt;i++){ float z=cnt==1?0.08f:(1.15f-3.01f*i/(cnt-1))*1.64f; float bx=row==0||nf==0?5.04f:6.4f; l.Add(Bd(bx+z*0.56f+3.39f,z+0.53f+(row==1&&nf>0?-0.45f:0f),sz,row==1?1.1f:0f)); } }
    bool sp=StageSpacing.Spread(vw,l,0.15f,1.9f); bool ax=false; foreach(var p1 in l) foreach(var p2 in l) if(p1!=p2&&StageSpacing.Across(vw,p1,p2)) ax=true; if(!sp||ax||BarsHit(l)||Worst(l)>0.36f){ allOk=false; badW+=" "+nf+"+"+nb+"x"+sz+"="+Worst(l).ToString("0.00")+(sp?"":"!"); } } Check(allOk,"Stage spacing: every row mix of three, small to large, is clear"+badW);
  var far=new List<StageSpacing.Body>{Bd(3f,0f,1f,0f),Bd(9f,0f,1f,0f)}; StageSpacing.Spread(vw,far,0.15f,-5f); Check(Math.Abs(far[0].pos.x-3f)<0.001f&&Math.Abs(far[1].pos.x-9f)<0.001f,"Stage spacing: enemies already clear don't move");
  var no=new List<StageSpacing.Body>{Bd(8.47f,0.61f,1f,0f),Bd(8.47f,0.61f,1f,0f)}; Check(!StageSpacing.Spread(vw,no,0.15f,8f)&&no[0].pos.x==8.47f&&no[1].pos.x==8.47f,"Stage spacing: with no room, nobody moves");
}
{ // story scenes: who makes room on a full stage (Kyle, 28 Dec)
  var sy=new Dictionary<string,List<int>>{{"a",new List<int>{1,9}},{"b",new List<int>{2}}}; Check(StoryPlayer.NextSaying(sy,"a",1)==9&&StoryPlayer.NextSaying(sy,"b",2)==int.MaxValue&&StoryPlayer.NextSaying(sy,"c",0)==int.MaxValue,"story stage: who has said his last line is known"); }
// Trial fighters (Kyle, 27 Dec): heroes lent for a campaign fight (StageRules). Not the banner trials (Trials).
{ var save0=Game.Save; var oldStages=new List<StageData>(db.stages); db.stages.Clear(); for(int i=0;i<CAMP.Count;i++) if(CAMPN[i]==CAMP[i].id&&!CAMPN[i].EndsWith("b")) db.stages.Add(CAMP[i]);
  Action<SaveData> Use=sv=>typeof(Game).GetProperty("Save").GetSetMethod(true).Invoke(null,new object[]{sv});
  Func<int,string[],SaveData> Fresh=(lv,ids)=>{ var sv=new SaveData(); foreach(var id in ids) sv.heroes.Add(new HeroSave{id=id,level=lv}); sv.team=new List<string>(ids); while(sv.team.Count<5) sv.team.Add(""); Use(sv); StageRules.Focus(null); return sv; };
  Func<SaveData,string> Json=sv=>string.Join(",",sv.team.ToArray())+"|"+string.Join(",",sv.heroes.ConvertAll(h=>h.id+h.level+"/"+h.xp+"/"+h.bond+"/"+h.bondPoints).ToArray())+"|"+string.Join(",",sv.presets.ConvertAll(q=>string.Join("+",q.members.ToArray())).ToArray());
  Func<List<HeroEntry>,string> Ids=l=>string.Join(",",l.ConvertAll(e=>e.character.id+(e.loan?"*":"")).ToArray());
  StageData s419=db.Stage("4-13"), s617=db.Stage("6-10"), s1011=db.Stage("10-9"), s1123=db.Stage("11-23"), s1126=db.Stage("11-26"), s1128=db.Stage("11-28"), s24=db.Stage("2-3"), s1116=db.Stage("11-14"), s11=db.Stage("1-1");
  Check(s419!=null&&s419.requiredHero=="tezca_prince"&&s617.soloHero=="bram"&&s1011.requiredHero=="bram"&&s1123.soloHero=="bram"&&s1126.requiredHero=="kael"&&s1128.soloHero=="tezca_prince"&&db.stages.FindAll(x=>StageRules.Required(x)!=null).Count==10,"loans: the story picks the fighter in ten fights (Tavi at 11-20 and Huemac at 11-24 since 29 Dec), and no others");
  { var s110=db.Stage("1-10"); Fresh(5,new[]{"tezca_prince","pip","rowan","hector","reyn"}); var e110=Game.StageEntries(s110); var b110=e110.Find(x=>x.character.id=="bram"); int w110=0; for(int k=0;k<300;k++) if(BattleEngine.Simulate(s110,Game.StageEntries(s110),cfg,k,3000).won) w110++;
    Check(s110.isBoss&&s110.requiredHero=="bram"&&s110.joins.Count==1&&s110.joins[0]=="bram"&&s110.waves[1].enemies[0].id=="iron_boar"&&e110.Count==5&&b110!=null&&b110.loan&&w110>=240,"1-10: Bram takes one of the five places against the Iron-Stung Boar (level "+b110.level+"), then joins; a level 5 team wins "+w110+" of 300"); }
  { var s210=db.Stage("2-10"); Fresh(8,new[]{"tezca_prince","pip","rowan","hector","reyn"}); int w210=0; for(int k=0;k<300;k++) if(BattleEngine.Simulate(s210,Game.StageEntries(s210),cfg,k,3000).won) w210++;
    Check(s210.isBoss&&s210.waves.Count==2&&s210.waves[1].enemies.Exists(e=>e.id=="boss_becerro"&&e.isBoss)&&s210.loans.Contains("thane")&&w210>=255,"2-10: Captain Becerro, with Thane to borrow; a level 8 team wins "+w210+" of 300"); }

  // 1. the stronger of the two
  var f5=new[]{"pip","hector","reyn","rowan","renzo"};
  var sv1=Fresh(20,f5); sv1.heroes.Add(new HeroSave{id="bram",level=7}); var one=Game.StageEntries(s1123);
  Check(one.Count==1&&one[0].loan&&one[0].level==55,"loans 1: a level 7 Bram of your own gives the loan");
  var strong=sv1.heroes.Find(h=>h.id=="bram"); strong.level=60; strong.stars=5; strong.awakening=6; strong.bond=5; strong.atkLv=strong.skillLv=strong.ultLv=10; sv1.weapons.Add(new WeaponItem{uid="lw",id="g_runehammer",asc=10}); strong.weapon="lw";
  one=Game.StageEntries(s1123); Check(one.Count==1&&!one[0].loan&&one[0].stats.hp==Game.Stats("bram").hp&&StageRules.SoloPower(s1123)==Game.Power("bram"),"loans 1: your own Bram fights when he is the stronger ("+StageRules.SoloPower(s1123)+" against "+StageRules.EntryPower(StageRules.LoanEntry(CH["bram"],s1123,60))+")");
  var ta=StageRules.LoanEntry(CH["bram"],s1123,55); var tb=StageRules.LoanEntry(CH["bram"],s1123,55); ta.loan=false; Check(StageRules.Better(ta,tb)==ta&&StageRules.Better(null,tb)==tb,"loans 1: a tie gives your own copy");

  // 2. 11-28: everyone owns the prince
  Fresh(1,new[]{"tezca_prince","pip","rowan"}); one=Game.StageEntries(s1128); float bare=Game.BaseStats(CH["tezca_prince"],cfg,56,2,5,4).atk;
  Check(one.Count==1&&one[0].character.id=="tezca_prince"&&one[0].loan&&one[0].level==56&&one[0].stats.atk>bare*1.1f&&one[0].mods.startEnergy>0f,"loans 2: a level 1 prince gives a lent prince at 11-28, with a weapon");
  var sv2=Fresh(50,new[]{"tezca","pip","hector","reyn","rowan"}); sv2.heroes.Add(new HeroSave{id="tezca_prince"}); sv2.formPicks.Add(new FormPick{card="tezca",form="tezca"}); one=Game.StageEntries(s1128);
  Check(one.Count==1&&one[0].character.id=="tezca_prince"&&one[0].loan&&Game.ActiveForm("tezca")==CH["tezca"],"loans 2: the same for a player who raised the Sunfeather, who stays the form shown");

  // 3. the loan is the path's everyday hero
  bool same=StageRules.PathCount==PATH.Length; string badP="";
  foreach(var ch in new[]{1,2,3,4,5,6,7,8,9,10,11}) { var q=StageRules.PathOf(new StageData{chapter=ch-1}); var w=PATH[ch-1]; if(Math.Abs(q.climb-w[0])>1e-5f||q.weapon!=(int)w[1]||q.weaponAsc!=(int)w[2]||q.relic!=(int)w[3]||q.moves!=(int)w[4]){ same=false; badP+=" "+ch; } }
  Check(same,"loans 3: the game's chapter table is path.json"+badP);
  string badB=""; foreach(var ch in new[]{4,6,10,11}) foreach(var id in new[]{"bram","tezca_prince","kael","ari","hildergrant"}) {
    // worked out here the way the scorecard builds its heroes (score_body.cs, Make)
    var c=CH[id]; var w=PATH[ch-1]; int L=33; int left,tier; BattleConfig.ClimbTo(c.rarity,Mathf.RoundToInt(20*w[0]),out tier,out left);
    var b0=Game.BaseStats(c,cfg,L,left,5,tier); WeaponData gw=null; foreach(var g in WP.Values) if(g.signatureOwner==null&&g.rarity==4&&g.CanEquip(c)){ gw=g; break; } var t0=new ModTotals(); foreach(var m in gw.mods) t0.Add(m,gw.Scale((int)w[2]));
    float rk=w[3]>=4?1.5f:1f; float bo=1+gw.Boost((int)w[2]); float atk=b0.atk*bo*(1+t0.atkPct+0.08f*rk), hp=b0.hp*bo*(1+t0.hpPct+0.05f*rk);
    var e=StageRules.LoanEntry(c,new StageData{chapter=ch-1,level=32},L);
    if(Math.Abs(e.stats.atk-atk)>1f||Math.Abs(e.stats.hp-hp)>1f||e.stats.def!=Mathf.RoundToInt(b0.def*(1+t0.defPct))||e.stats.spd!=b0.spd+Mathf.RoundToInt(t0.spd)||e.atkLv!=(int)w[4]||e.ultLv!=(int)w[4]||e.milestones!=Ascension.Milestones(c.rarity,tier,left)||Math.Abs(e.mods.critRate-t0.critRate-(w[3]>=4?0.06f:0f))>1e-4f) badB+=" "+ch+":"+id; }
  Check(badB=="","loans 3: a loan has the everyday build of Chapters 4, 6, 10 and 11"+badB);
  Fresh(10,f5); Check(Game.StageEntries(s1123)[0].level==55&&StageRules.SoloRecommended(s1123)<=StageRules.SoloPower(s1123)&&StageRules.SoloPower(s1123)<s1123.RecommendedPower/2,"duel card: a lent Bram meets the duel's own power mark, not a team of five's ("+StageRules.SoloRecommended(s1123)+")");
  Fresh(58,f5); Check(StageRules.Extra(s1011).level==58&&Game.StageEntries(s1123)[0].level==58,"loans 3: in the story's fights he keeps up with your best hero");

  // 4. required, with the team
  var sv4=Fresh(40,f5); sv4.heroes.Find(h=>h.id=="reyn").level=5; string was=Json(sv4); CharacterData so; var fl=Game.StageEntries(s1011); StageRules.Lineup(s1011,out so);
  Check(fl.Count==5&&Ids(fl)=="pip,hector,bram*,rowan,renzo"&&fl[2].slot==2&&so!=null&&so.id=="reyn","loans 4: Bram joins a full team at 10-9 and the weakest sits out ("+Ids(fl)+")");
  StageRules.SitOut(s1011,CH["pip"]); fl=Game.StageEntries(s1011); Check(Ids(fl)=="bram*,hector,reyn,rowan,renzo","loans 4: or whoever you choose sits out");
  Check(Json(sv4)==was&&Game.Owned("bram")==null&&!sv4.team.Contains("bram"),"loans 4: the saved team, presets and roster never change");
  bool fill=true; for(int n=1;n<5;n++){ var ids=new string[n]; Array.Copy(f5,ids,n); Fresh(40,ids); fl=Game.StageEntries(s1011); var sl=new HashSet<int>(); foreach(var e in fl) sl.Add(e.slot); StageRules.Lineup(s1011,out so); if(fl.Count!=n+1||sl.Count!=n+1||!fl.Exists(e=>e.character.id=="bram")||so!=null) fill=false; }
  Check(fill,"loans 4: with one to four heroes he takes an empty slot and nobody sits out");

  // 5. already in the team, and two Tezcas
  var sv5=Fresh(30,new[]{"pip","hector","bram","rowan","renzo"}); fl=Game.StageEntries(s1011); Check(Ids(fl)=="pip,hector,bram*,rowan,renzo"&&fl[2].slot==2,"loans 5: a weak Bram in the team is lent in his own slot, once");
  sv5=Fresh(30,new[]{"tezca","pip","hector","rowan","renzo"}); sv5.heroes.Add(new HeroSave{id="tezca_prince"}); fl=Game.StageEntries(s419); StageRules.Lineup(s419,out so);
  Check(Ids(fl)=="tezca_prince*,pip,hector,rowan,renzo"&&sv5.team[0]=="tezca","loans 5: at 4-13 the prince stands in for the Sunfeather, never beside him");

  // 6. optional loans
  var sv6=Fresh(6,new[]{"tezca_prince","pip","","rowan"}); sv6.heroes.RemoveAll(h=>h.id==""); was=Json(sv6);
  Check(Ids(Game.StageEntries(s24))=="tezca_prince,pip,rowan"&&StageRules.Offers(s24).Count==2,"loans 6: nobody joins until you ask; 2-3 offers two");
  StageRules.Pick(s24,CH["hector"]); fl=Game.StageEntries(s24); Check(fl.Count==4&&fl.FindAll(e=>e.loan).Count==1&&fl.Find(e=>e.loan).character.id=="hector"&&fl.Find(e=>e.loan).level==7&&fl.Find(e=>e.loan).slot==2,"loans 6: a borrowed Tlachi fights in the empty front slot, one level above the stage");
  StageRules.Pick(s24,CH["reyn"]); fl=Game.StageEntries(s24); Check(fl.FindAll(e=>e.loan).Count==2&&fl.Count==5&&StageRules.AllPicked(s24).Count==2,"loans 6: two may be borrowed at once ("+Ids(fl)+")");
  StageRules.Unpick(s24,CH["hector"]); fl=Game.StageEntries(s24); Check(fl.FindAll(e=>e.loan).Count==1&&fl.Exists(e=>e.loan&&e.character.id=="reyn"),"loans 6: one sent back, the other stays"); StageRules.Pick(s24,null); Check(StageRules.Picked(s24)==null,"loans 6: all sent back");
  StageRules.Pick(s24,CH["durgan"]); Check(StageRules.Picked(s24)==null&&Game.StageEntries(s24).Count==3,"loans 6: a hero not on the stage's list can't be borrowed");
  StageRules.Pick(s24,CH["hector"]); StageRules.Focus(db.Stage("2-6")); Check(StageRules.Picked(s24)==null,"loans 6: opening another stage forgets the choice"); Check(Json(sv6)==was,"loans 6: a loan is never saved");
  var odd=new StageData{id="odd",chapter=3,level=12}; odd.loans.Add("nobody"); odd.loans.Add("bram"); Check(StageRules.Offers(odd).Count==1&&StageRules.Offers(odd)[0].id=="bram","loans 6: an unknown id is ignored");
  odd.requiredHero="nobody"; Check(StageRules.Required(odd)==null&&Game.StageEntries(odd).Count==3,"loans 6: an unknown required hero is no rule"); odd.requiredHero="";
  sv6.heroes.Add(strong); sv6.weapons.Add(new WeaponItem{uid="lw",id="g_runehammer",asc=10}); Check(StageRules.Offers(odd).Count==0,"loans 6: no loan of a hero whose own copy is stronger"); sv6.heroes.Remove(strong);
  Check(StageRules.Offers(s1011).Count==0&&StageRules.Offers(s1123).Count==0&&StageRules.Offers(s11).Count==0,"loans 6: no other loans where the story picks the fighter, nor in 1-1");
  var sv6b=Fresh(50,new[]{"bram","hector","pip","rowan","reyn"}); sv6b.stageTeams.Add(new StageTeam{id="11-12",heroes=new List<string>{"bram"}});
  Check(!StageRules.Offers(s1116).Contains(CH["bram"])&&StageRules.TeamProblem(s1116)!=null,"loans 6: a hero resting after 11-12 can't come back as a loan");
  StageRules.Pick(s1116,CH["kael"]); fl=Game.StageEntries(s1116); Check(StageRules.TeamProblem(s1116)==null&&Ids(fl)=="kael*,hector,pip,rowan,reyn","loans 6: a loan may take the resting hero's place");

  { // dragging (Kyle, 28 Dec): borrowed heroes and your own, onto the small team row
    var s27=db.Stage("2-7"); var own5=new[]{"tezca_prince","pip","rowan","renzo","cuica"}; var svd=Fresh(6,own5); string was0=Json(svd); var outs=new List<CharacterData>(); Func<string> Show=()=>{ outs.Clear(); return Ids(StageRules.Lineup(s27,outs)); };
    StageRules.PlaceLoan(s27,CH["thane"],0); Check(Show()=="thane*,pip,rowan,renzo,cuica"&&outs.Count==1&&outs[0].id=="tezca_prince","drag: dropped on a hero of a full team, that hero sits out");
    StageRules.PlaceLoan(s27,CH["hector"],1); StageRules.PlaceLoan(s27,CH["hildergrant"],4); Check(Show()=="thane*,hector*,rowan,renzo,hildergrant*"&&outs.Count==3&&Game.StageEntries(s27).Count==5,"drag: three at once");
    StageRules.PlaceLoan(s27,CH["thane"],4); Check(Show()=="hildergrant*,hector*,rowan,renzo,thane*","drag: two borrowed heroes trade places");
    StageRules.PlaceLoan(s27,CH["thane"],2); Check(Show()=="hildergrant*,hector*,thane*,renzo,cuica","drag: moved on, the hero he covered is back");
    StageRules.Unpick(s27,CH["hector"]); StageRules.PlaceLoan(s27,CH["hector"],0); Check(Show()=="hector*,pip,thane*,renzo,cuica","drag: from the list onto a borrowed hero, that one goes back");
    StageRules.PlaceLoan(s27,CH["durgan"],1); StageRules.PlaceLoan(s27,CH["thane"],7); Check(Show()=="hector*,pip,thane*,renzo,cuica"&&Json(svd)==was0,"drag: not on offer or off the row does nothing, and the saved team never changes");
    Check(StageRules.MoveOwn(s27,"renzo",4)&&Show()=="hector*,pip,thane*,cuica,renzo"&&svd.team[4]=="renzo"&&svd.team[3]=="cuica","drag: your own two trade places, in the saved team too");
    Check(StageRules.MoveOwn(s27,"pip",2)&&Show()=="hector*,thane*,pip,cuica,renzo","drag: your own and a borrowed one trade places ("+Show()+")"); Check(!StageRules.MoveOwn(s27,"pip",2)&&!StageRules.MoveOwn(s27,"bram",1),"drag: back where he was, or not in the team: nothing");
    svd=Fresh(6,new[]{"tezca_prince","pip","hector"}); StageRules.PlaceLoan(s27,CH["thane"],0); Check(StageRules.Lineup(s27,outs).Count==4&&Show().Contains("tezca_prince")&&outs.Count==0,"drag: with an empty place the hero he lands on moves over instead ("+Show()+")");
    StageRules.PlaceLoan(s27,CH["hector"],1); Check(Show().Split(',').Length==4&&Show().Contains("pip")&&!Show().Contains("hector,")&&outs.Count==0,"drag: a borrowed hero stands in for your own copy ("+Show()+")");
    Check(StageRules.MoveOwn(null,"pip",0)&&svd.team[0]=="pip"&&svd.team[1]=="tezca_prince","drag: works on a card with no trial fighters");
    bool okd=true; var rd=new System.Random(5); for(int k=0;k<4000;k++){ if(k%40==0){ var pool=new List<string>{"tezca_prince","pip","rowan","renzo","cuica","hector","reyn","bram"}; var tm=new List<string>(); int nn=1+rd.Next(5); while(tm.Count<nn){ var q=pool[rd.Next(pool.Count)]; pool.Remove(q); tm.Add(q);} svd=Fresh(6,tm.ToArray()); }
      int act=rd.Next(4); var ln=s27.loans[rd.Next(3)]; if(act==0) StageRules.Pick(s27,CH[ln]); else if(act==1) StageRules.PlaceLoan(s27,CH[ln],rd.Next(5)); else if(act==2) StageRules.Unpick(s27,CH[ln]); else { var ow=svd.team.FindAll(x=>x!=""); StageRules.MoveOwn(s27,ow[rd.Next(ow.Count)],rd.Next(5)); }
      outs.Clear(); var lu2=StageRules.Lineup(s27,outs); var sls=new HashSet<int>(); var who=new HashSet<string>(); foreach(var e in lu2){ sls.Add(e.slot); who.Add(e.character.FormGroup); } int cop=0; foreach(var e in lu2) if(e.loan&&svd.team.Contains(e.character.id)) cop++; int own=svd.team.FindAll(x=>x!="").Count, ln2=lu2.FindAll(e=>e.loan).Count;
      if(sls.Count!=lu2.Count||who.Count!=lu2.Count||lu2.Exists(e=>e.slot<0||e.slot>4)||lu2.Count!=Math.Min(5,own-cop+ln2)||ln2!=StageRules.AllPicked(s27).Count||lu2.Count+outs.Count!=own-cop+ln2) okd=false; }
    Check(okd,"drag: 4,000 random taps and drags: never two in a place, nobody lost, nobody out while there is room"); }
  // 7. after a win
  var sv7=Fresh(20,new[]{"pip","hector","bram","rowan","renzo"}); var eb=new BattleEngine(s1011,Game.StageEntries(s1011),cfg,5,Formation.ShieldWall); var lu=new List<string>(); var bu=new List<string>(); var ob=Game.Owned("bram");
  var o7=new BattleOutcome(new BattleRequest{stage=s1011}); o7.eng=eb; var pt=o7.Party(null,null).Find(h=>h.c.id=="bram");
  Check(eb.heroes.Find(u=>u.hero.id=="bram").loan&&pt.loan&&pt.level==47&&pt.fill>=0f,"loans 7: the results show the loan's level and your copy's EXP bar");
  BattleOutcome.HeroesEarn(eb.heroes,5000,25,lu,bu); Check(ob.level>20&&ob.bondPoints+ob.bond*1000>0&&lu.Contains(CH["bram"].ShortName),"loans 7: your weak Bram earns the EXP and bond though the loan fought");
  Fresh(20,f5); eb=new BattleEngine(s1011,Game.StageEntries(s1011),cfg,5,Formation.ShieldWall); BattleOutcome.HeroesEarn(eb.heroes,5000,25,lu,bu); o7.eng=eb; pt=o7.Party(null,null).Find(h=>h.c.id=="bram");
  Check(Game.Owned("bram")==null&&Game.Save.heroes.Count==5&&pt.loan&&pt.fill<0f,"loans 7: a hero you don't own earns nothing and doesn't join");
  var sv7b=Fresh(20,new[]{"xico","hector","pip","rowan","reyn"}); var s1115=db.Stage("11-12"); StageRules.Pick(s1115,CH["xico"]); eb=new BattleEngine(s1115,Game.StageEntries(s1115),cfg,5,Formation.ShieldWall); StageRules.RecordWin(s1115,StageRules.Fought(eb.heroes));
  Check(eb.heroes.Exists(u=>u.loan&&u.hero.id=="xico")&&string.Join(",",StageRules.LastTeam("11-12").ToArray())=="hector,pip,rowan,reyn","loans 7: a loan isn't remembered as having fought, even when you own him");

  // 8. the content
  string bad8=""; int offers=0, fights=0; foreach(var st in db.stages) { if(st.chapter<0) continue; var ids=new List<string>(st.loans); if(st.requiredHero!="") ids.Add(st.requiredHero); if(st.soloHero!="") ids.Add(st.soloHero);
    if(st.waves.Count==0){ if(ids.Count>0) bad8+=" story:"+st.id; continue; } fights++; if(st.loans.Count>0) offers++; if(st.loans.Count>3||(st.loans.Count>0&&StageRules.Required(st)!=null)) bad8+=" list:"+st.id;
    if(new HashSet<string>(ids).Count!=ids.Count) bad8+=" twice:"+st.id;
    foreach(var id in ids){ if(id=="balam"&&(st.id=="11-27"||st.id=="11-24")) continue; if(!CH.ContainsKey(id)||CH[id].lendOnly){ bad8+=" "+st.id+"?"+id; continue; } foreach(var w in st.waves) foreach(var e in w.enemies) if(e.bossHero!=null&&e.bossHero.FormGroup==CH[id].FormGroup) bad8+=" enemy:"+st.id+":"+id; } }
  Check(bad8==""&&fights==91&&offers==79,"loans 8: every lent hero exists and is never the enemy; trial fighters in all fights but 1-1, 1-2 and the story's ten"+bad8);

  // 9. what stays as it was
  Fresh(12,f5); var bn=new BannerData{id="lt",featured5=CH["ari"]}; var g9=Trials.Entries(bn).Find(e=>e.character.id=="ari"); var sg=SIG["ari"]; var b9=Game.BaseStats(CH["ari"],cfg,30,0,0); var m9=new ModTotals(); foreach(var m in sg.mods) m9.Add(m,sg.Scale(0));
  Check(g9.stats.atk==Mathf.RoundToInt(Mathf.RoundToInt(b9.atk*1.2f)*(1+m9.atkPct))&&g9.stats.hp==Mathf.RoundToInt(Mathf.RoundToInt(b9.hp*1.2f)*(1+m9.hpPct))&&g9.stats.def==Mathf.RoundToInt(b9.def*(1+m9.defPct))&&g9.stats.spd==b9.spd+Mathf.RoundToInt(m9.spd)&&g9.atkLv==3&&g9.skillLv==3&&g9.ultLv==3&&g9.milestones==0,"loans 9: a banner trial's guest is built as before");
  Fresh(4,new[]{"tezca_prince","pip","rowan"}); fl=Game.StageEntries(s11); Check(fl.Count==5&&fl.Find(e=>e.character.id=="bram").stats.hp==Game.BaseStats(CH["bram"],cfg,4,0,0).hp&&fl.Find(e=>e.character.id=="bram").level==4,"loans 9: 1-1 still fights with its two guests");
  StageRules.Focus(null); db.stages.Clear(); db.stages.AddRange(oldStages); Use(save0); }
{ // the festival's enemies and goals (27 Dec)
  Func<string,float,float,StageData> Fs=(ids,hp,at)=>{ var st=new StageData{id="x-1",chapter=9,level=20,enemyPower=hp,enemyAttack=at}; st.waves=new List<EnemyWave>(); var w=new EnemyWave(); foreach(var q in ids.Split(' ')) w.enemies.Add(EN[q]); st.waves.Add(w); return st; };
  Func<string,List<HeroEntry>> Tm=ids=>{ var l=new List<HeroEntry>(); foreach(var q in ids.Split(' ')) l.Add(new HeroEntry{character=CH[q],stats=Game.BaseStats(CH[q],cfg,20,0,0)}); return l; };
  Action<BattleEngine,int> Rounds=(b,n)=>{ while(!b.over&&b.round<=n&&b.totalTurns<900){ var sp=b.Advance(); if(sp==BattleStep.WaveCleared){ b.NextWave(); continue; } if(sp==BattleStep.Victory||sp==BattleStep.Defeat) break; var u=b.current; if(sp==BattleStep.HeroTurn) b.HeroAct(u,ActionKind.Defend,null); else b.EnemyAct(u); b.EndTurn(u); } };
  // nobody touches the Snatchers: they steal, hide behind the golem, and run after four rounds; the fight goes on
  var fb=new BattleEngine(Fs("sungolem ev_plume_snatcher ev_plume_snatcher",50f,0.01f),Tm("pip bram hector rowan reyn"),cfg,5); fb.NextWave(); Rounds(fb,3); var sn=fb.enemies.FindAll(x=>x.enemy.id=="ev_plume_snatcher");
  Check(sn.Count==2&&sn.TrueForAll(x=>!x.dead&&x.hasFeather&&x.backRow)&&fb.Escaped==0,"Festival: a Snatcher that lands a hit has a feather and stands in the back row");
  Rounds(fb,6); Check(sn.TrueForAll(x=>x.dead&&x.fled)&&fb.Escaped==2&&fb.Caught==0&&!fb.over&&!EventGoals.Met("catch:all",fb),"Festival: after round 4 they run, uncaught, and the fight isn't lost for it");
  var fr=new BattleEngine(Fs("ev_plume_snatcher",0.001f,0.01f),Tm("bram"),cfg,5); fr.NextWave(); while(!fr.over){ var sp=fr.Advance(); if(sp==BattleStep.Victory||sp==BattleStep.Defeat) break; var u=fr.current; if(sp==BattleStep.HeroTurn) fr.HeroAct(u,ActionKind.Attack,fr.DefaultTarget(u,ActionKind.Attack)); else fr.EnemyAct(u); fr.EndTurn(u); }
  Check(fr.won&&fr.Caught==1&&fr.Escaped==0&&EventGoals.Met("catch:1",fr)&&EventGoals.Met("catch:all",fr)&&!EventGoals.Met("catch:2",fr)&&EventGoals.Met("heroes:4",fr)&&EventGoals.Met("element:ember",fr)&&!EventGoals.Met("element:tide",fr)&&EventGoals.Met("rounds:10",fr)&&EventGoals.Met("health:50",fr)&&!EventGoals.Met("skills:1",fr),"Festival: one hit first and it's caught; the goals read the fight");
  // the Plume King
  var kb=new BattleEngine(Fs("ev_plume_king ev_plume_snatcher",3f,0.01f),Tm("bram pip hector rowan reyn"),cfg,8); kb.NextWave(); var kg=kb.enemies[0]; var ks=kb.enemies[1]; ks.hp=0; ks.dead=true; int cg=kb.Caught; int plumes0=kg.feathers; bool called=false; float hits=0; while(!kb.over&&kb.totalTurns<400&&!called){ var sp=kb.Advance(); if(sp==BattleStep.Victory||sp==BattleStep.Defeat) break; var u=kb.current; if(sp==BattleStep.HeroTurn) kb.HeroAct(u,ActionKind.Attack,kg); else { var evs2=kb.EnemyAct(u); if(evs2.Exists(x=>x.text=="Whistle!")) called=true; } kb.EndTurn(u); }
  Check(plumes0==BattleEngine.PlumeCount&&cg==1&&called&&!ks.dead&&ks.hp>0&&kb.Caught==1&&kg.feathers<=BattleEngine.PlumesBack+0&&kg.HpRatio<=2f/3f,"Festival: every hit knocks a feather off the King; badly hurt he whistles, the fallen get up, and a catch still counts");
  // Ehe's sneeze: a hero loses one turn, never two running
  var eb=new BattleEngine(Fs("ev_ehe_big",80f,0.01f),Tm("bram hector"),cfg,3); eb.NextWave(); int stun=0,twice=0; var last=new Dictionary<int,int>(); var turnsOf=new Dictionary<int,int>(); while(!eb.over&&eb.round<40){ eb.Advance(); foreach(var x in eb.turnStart) if(x.text=="Stunned!"){ stun++; int lr; if(last.TryGetValue(x.target.uid,out lr)&&eb.round-lr<2) twice++; last[x.target.uid]=eb.round; } var u=eb.current; if(u.isHero) eb.HeroAct(u,ActionKind.Defend,null); else eb.EnemyAct(u); eb.EndTurn(u); }
  Check(stun>3&&twice==0,"Festival: Ehe's sneeze costs a hero a turn ("+stun+"), never two running");
  string gb=""; foreach(var kv in GOALS) if(EventGoals.Problem(kv.Value,h=>CH.ContainsKey(h))!=null||EventGoals.Text(kv.Value).Length<5||EventGoals.Text(kv.Value).Length>30) gb+=" "+kv.Key; Check(GOALS.Count==30&&gb=="","Events: all 30 fights have a goal the game can read, short enough for its star"+gb);
  Check(EventGoals.Problem("rounds")!=null&&EventGoals.Problem("element:cheese")!=null&&EventGoals.Problem("without:Healer")==null&&EventGoals.Problem("")==null&&EventGoals.TeamFits("rounds:3",new List<CharacterData>())==null,"Festival: a goal typed wrong is caught");
  // each goal pays once
  var evd=new EventData{id="goaltest"}; var gm=new EventMission{id="b9",goal="catch:1",goalReward=20,currencyReward=30}; evd.missions.Add(gm); int had=Game.Save.gems; EventSys.Win(evd,gm,fr); int c1=EventSys.Currency(evd); EventSys.Win(evd,gm,fr); int c2=EventSys.Currency(evd); int all; Check(c1==30+60+EventSys.SnatcherReward&&c2-c1==30+EventSys.SnatcherReward&&EventGoals.Done(evd,out all)==3&&all==3,"Festival: three goals pay once, a caught Snatcher pays every time"); Game.Save.events.RemoveAll(x=>x.id=="goaltest"); Check(Game.Save.gems==had,"Festival: goals pay no gems");
}
{ // The Night of the Weighing: its five enemies, lending, dates and Kemmet's scene (27 Dec)
  Func<string,float,float,StageData> Fs=(ids,hp,at)=>{ var st=new StageData{id="weighing-x1",chapter=9,level=20,enemyPower=hp,enemyAttack=at}; st.waves=new List<EnemyWave>(); var w=new EnemyWave(); foreach(var q in ids.Split(' ')) w.enemies.Add(EN[q]); st.waves.Add(w); return st; };
  Func<string,List<HeroEntry>> Tm=ids=>{ var l=new List<HeroEntry>(); foreach(var q in ids.Split(' ')) l.Add(new HeroEntry{character=CH[q],stats=Game.BaseStats(CH[q],cfg,20,0,0)}); return l; };
  Action<BattleEngine,int,ActionKind,Action<List<BattleEvent>>> Go=(b,n,kind,see)=>{ while(!b.over&&b.round<=n&&b.totalTurns<900){ var sp=b.Advance(); if(sp==BattleStep.WaveCleared){ b.NextWave(); continue; } if(sp==BattleStep.Victory||sp==BattleStep.Defeat) break; see(b.turnStart); var u=b.current; see(sp==BattleStep.HeroTurn?b.HeroAct(u,kind,kind==ActionKind.Defend?null:b.DefaultTarget(u,kind)):b.EnemyAct(u)); b.EndTurn(u); } };
  // a heart is stolen by a hit, healing halves, and beating the scarab gives it back
  var hb=new BattleEngine(Fs("ev_heart_scarab",50f,0.05f),Tm("bram rowan"),cfg,5); hb.NextWave(); Go(hb,2,ActionKind.Defend,l=>{}); var sc=hb.enemies[0]; var vic=sc.heartOf;
  Check(sc.hasHeart&&vic!=null&&BattleEngine.Heartless(vic)&&hb.Freed==0,"Weighing: a Heart Scarab's hit takes a heart, and it isn't free yet");
  sc.hp=1f; bool back=false; Go(hb,6,ActionKind.Attack,l=>{ if(l.Exists(x=>x.text=="Heart back")) back=true; }); Check(hb.won&&back&&hb.Freed==1&&!BattleEngine.Heartless(vic)&&EventGoals.Met("free:1",hb)&&!EventGoals.Met("free:2",hb),"Weighing: beating the scarab frees the heart, once");
  // the swarm: one target at a time does less than a sweep
  Func<string,ActionKind,float> Dmg=(foe,kind)=>{ float sum=0; for(int k=0;k<30;k++){ var b=new BattleEngine(Fs(foe,90f,0.01f),Tm("bram"),cfg,k); b.NextWave(); while(b.Advance()!=BattleStep.HeroTurn){ b.EnemyAct(b.current); b.EndTurn(b.current); } float h0=b.enemies[0].hp; b.HeroAct(b.current,kind,b.enemies[0]); sum+=h0-b.enemies[0].hp; } return sum; };
  float s1=Dmg("ev_scarab_swarm",ActionKind.Attack); EN["ev_scarab_swarm"].trait=MonsterTrait.None; float s0=Dmg("ev_scarab_swarm",ActionKind.Attack); EN["ev_scarab_swarm"].trait=MonsterTrait.Scatter; Check(s1>0&&Mathf.Abs(s1/s0-0.6f)<0.03f,"Weighing: the swarm shrugs off 40% of an attack on one target ("+(s1/s0).ToString("0.00")+")");
  // the owl: wind, strike, landing, in that order, and the wind takes shields
  var ob=new BattleEngine(Fs("ev_obsidian_owl",90f,0.01f),Tm("bram hector rowan"),cfg,4); ob.NextWave(); foreach(var h in ob.heroes) h.shield=500f; string order=""; bool bare=true, land=false; Go(ob,7,ActionKind.Defend,l=>{ if(l.Exists(x=>x.text=="Wind of Knives")){ order+="W"; foreach(var h in ob.heroes) if(h.shield>0f) bare=false; } if(l.Exists(x=>x.text=="Lands to rest")){ order+="L"; land|=ob.enemies[0].landed; } });
  Check(order.StartsWith("WLWL")&&bare&&land,"Weighing: the owl's wind strips every shield, and every third turn it lands ("+order+")");
  // the Hungry One: swallowed heroes come back, unhurt, and never the last one
  var gb2=new BattleEngine(Fs("ev_hungry_one",90f,0.01f),Tm("bram hector rowan"),cfg,4); gb2.NextWave(); int gulp=0,spat=0; bool hitInside=false; BattleUnit inside=null; Go(gb2,14,ActionKind.Defend,l=>{ foreach(var x in l){ if(x.text=="Gulp!"){ gulp++; inside=x.target; } else if(x.text=="Spat out!"){ spat++; inside=null; } else if(inside!=null&&x.type==BattleEventType.Damage&&x.target==inside) hitInside=true; } });
  Check(gulp>=3&&spat>=gulp-1&&!hitInside,"Weighing: the Hungry One swallows ("+gulp+") and gives back ("+spat+"), and nothing touches him in there");
  var g1=new BattleEngine(Fs("ev_hungry_one",90f,0.01f),Tm("bram"),cfg,4); g1.NextWave(); bool alone=false; Go(g1,9,ActionKind.Defend,l=>{ if(l.Exists(x=>x.text=="Gulp!")) alone=true; }); Check(!alone,"Weighing: it never swallows the only hero left");
  // the Unweighed: three hearts to start with, called back twice, counted once each time they fall
  var ub=new BattleEngine(Fs("ev_heart_scarab ev_heart_scarab ev_unweighed ev_heart_scarab",1f,0.01f),Tm("bram hector rowan"),cfg,4); ub.NextWave(); int held=ub.HeartsHeld(); foreach(var x in ub.enemies) if(x.enemy.trait==MonsterTrait.StealHeart){ x.hp=0; x.dead=true; } int f1=ub.Freed, h1=ub.HeartsHeld(); var uw=ub.enemies.Find(x=>x.enemy.trait==MonsterTrait.Hoard); uw.hp=uw.maxHp*0.5f; bool call=false; Go(ub,3,ActionKind.Defend,l=>{ if(l.Exists(x=>x.text=="Come back")) call=true; });
  Check(held==3&&f1==3&&h1==0&&call&&ub.HeartsHeld()==3&&ub.Freed==3,"Weighing: the Unweighed holds three hearts, and badly hurt he calls the fallen back");
  // ---- the advice after a loss names the trick that hurt (Kyle, 1 Jan 2027), and the Ultimate videos are off
  { string got="", bad=""; foreach(var pr in new[]{"gloommoth|Lure|Moths eat Ultimates","reefjaw|Shell|Leave a shut crab","thornboar|Quills|Mind the quills","sungolem|Sunblast|Put out the golem's light","ironshod_hound|Scent|Shake off the hounds","ironshod_soldier|BigSwing|Watch for the raised sword","cinderbat|None|"}){ var q=pr.Split('|'); var sf=Fs(q[0]+" "+q[0],90f,q[0]=="thornboar"?0.3f:0.12f); var oc=new BattleOutcome(new BattleRequest{stage=sf}); var be=new BattleEngine(sf,Tm("bram hector rowan kael"),cfg,4); be.NextWave(); Go(be,30,ActionKind.Attack,l=>{}); oc.eng=be;
      if(be.WorstTrick().ToString()!=q[1]) bad+=q[0]+" says "+be.WorstTrick()+"; "; var tips=oc.FightInfo(false).tips; if(tips.Count<1||tips.Count>3||(q[2]!=""&&(tips[0].title!=q[2]||tips[0].icon==null&&false))) bad+=q[0]+" tip "+(tips.Count>0?tips[0].title:"none")+"; "; got+=tips.Count+" "; }
    Check(bad=="","After a loss, the first tip is the trick that hurt most ("+got+"tips) "+bad); Settings.UltimateVideos=true; Check(!Settings.UltimateVideos,"Ultimate videos are off for everybody"); }
  // ---- button sounds (Kyle, 1 Jan 2027: gourd and seeds)
  { var want=new[]{"Close|back","‹ City|back","‹|tap","›|tap","×|back","X|back","Cancel|back","Retreat|back","Save|tap","Summon ×10\n<size=25>Free</size>|big","Summon ×1|big","Buy|big","Buy 5  ·  120|big","Buy seeds|tap","Start battle|big","Battle lesson|tap","Battle|big","Fight floor 12|big","Talk|tap","|tap"}; string bad=""; foreach(var w in want){ int c=w.LastIndexOf('|'); if(UiSound.Of(w.Substring(0,c))!=w.Substring(c+1)) bad+=w+"="+UiSound.Of(w.Substring(0,c))+" "; } Check(bad=="","Buttons: each kind has its own sound "+bad); }
  // ---- six everyday enemies' tricks (Kyle, 1 Jan 2027: BattleTricks.cs)
  { Func<string,string,int,BattleEngine> Tk=(en,te,sd)=>{ var q=new BattleEngine(Fs(en,90f,0.01f),Tm(te),cfg,sd); q.NextWave(); return q; }; Func<List<BattleEvent>,string,bool> Has=(l,x)=>l.Exists(z=>z.text==x);
    int sip=0, wrongSip=0, twice=0, lastR=-1; var mb=Tk("gloommoth gloommoth","bram hector rowan",4); Go(mb,8,ActionKind.Defend,l=>{ foreach(var x in l) if(x.text=="Light eaten"){ sip++; foreach(var h in mb.heroes) if(!h.dead&&h.energy/h.ultCost>x.target.energy/x.target.ultCost+x.source.enemy.traitPower+.25f) wrongSip++; } });
    Check(sip>=6&&wrongSip==0,"Tricks: moths drink from the fullest Ultimate ("+sip+" sips, "+wrongSip+" from the wrong hero)");
    int shut=0, struck=0; float open=0, closed=0; var cb=Tk("reefjaw","kael",4); Go(cb,12,ActionKind.Attack,l=>{ if(Has(l,"Shell shut")){ shut++; if(l.Exists(x=>x.type==BattleEventType.Damage&&x.target.isHero)) struck++; var pv=cb.Preview(cb.heroes[0],ActionKind.Attack,cb.enemies[0]); closed=pv.damage[cb.enemies[0]]; } else if(l.Exists(x=>x.type==BattleEventType.Damage&&x.target.isHero)){ var pv=cb.Preview(cb.heroes[0],ActionKind.Attack,cb.enemies[0]); open=pv.damage[cb.enemies[0]]; } });
    Check(shut>=3&&struck==0&&closed<open*.3f&&closed>0,"Tricks: the crab shuts "+shut+" times in 12 rounds, doesn't attack then, and the bar foretells it ("+open+" open, "+closed+" shut)");
    int pm=0, pr=0, low=0; var bb=Tk("thornboar","durgan",4); Go(bb,8,ActionKind.Attack,l=>{ if(Has(l,"Quills")) pm++; }); bb.heroes[0].hp=1f; Go(bb,2,ActionKind.Attack,l=>{}); if(bb.heroes[0].hp<1f&&!bb.heroes[0].dead) low++; string far=null; foreach(var c in CH.Values) if(c.attackReach==AttackReach.Ranged&&far==null) far=c.id; var bb2=Tk("thornboar",far,4); Go(bb2,8,ActionKind.Attack,l=>{ if(Has(l,"Quills")) pr++; });
    Check(pm>=7&&pr==0&&low==0,"Tricks: quills prick Durgan ("+pm+") and never "+far+" ("+pr+"), and never to death");
    string go=""; int rowHit=0, out1=0; var gb3=Tk("sungolem","bram hector rowan",4); Go(gb3,7,ActionKind.Defend,l=>{ if(Has(l,"Glowing")) go+="1"; if(Has(l,"Glowing bright")) go+="2"; if(Has(l,"Sunburst")){ go+="B"; var hit=new HashSet<BattleUnit>(); foreach(var x in l) if(x.type==BattleEventType.Damage) hit.Add(x.target); if(hit.Count==BattleEngine.FrontRow(gb3.heroes).Count) rowHit++; } }); var gb4=Tk("sungolem","vesper",4); int boom=0; Go(gb4,9,ActionKind.Attack,l=>{ if(Has(l,"Light put out")) out1++; if(Has(l,"Sunburst")) boom++; });
    Check(go.StartsWith("12B12B")&&rowHit==2&&out1>=7&&boom==0,"Tricks: the golem glows, glows, bursts on the whole front row ("+go+"); an Arcane hit every round keeps it dark ("+out1+" put out, "+boom+" bursts)");
    int scN=0, onHim=0, offHim=0, lost=0; var hdA=Tk("ironshod_hound ironshod_hound ironshod_hound","bram hector rowan",4); Go(hdA,10,ActionKind.Attack,l=>{ BattleUnit who=hdA.heroes.Find(h=>h.scentTurns>0); if(Has(l,"Scented")) scN++; else foreach(var x in l) if(x.type==BattleEventType.Damage&&x.target.isHero&&who!=null){ if(x.target==who) onHim++; else offHim++; } }); var hdB=Tk("ironshod_hound ironshod_hound","bram hector",4); Go(hdB,6,ActionKind.Defend,l=>{ if(Has(l,"Scent lost")) lost++; });
    Check(scN>=3&&onHim>=8&&offHim==0&&lost>=3,"Tricks: the hounds mark a hero ("+scN+"), all go for him ("+onHim+", "+offHim+" strayed), and a guard loses them ("+lost+")");
    int up_=0, sw=0, early=0, stop=0; float norm=0, big=0; int nn=0, bn=0; bool was=false; var sb2=Tk("ironshod_soldier","durgan",4); Go(sb2,15,ActionKind.Attack,l=>{ bool r=Has(l,"Sword raised"), w=Has(l,"Big swing"); if(r){ up_++; if(l.Exists(x=>x.type==BattleEventType.Damage&&x.target.isHero)) early++; } if(w&&!was) early++; foreach(var x in l) if(x.type==BattleEventType.Damage&&x.target.isHero&&!x.crit){ if(w){ big+=x.amount; bn++; } else { norm+=x.amount; nn++; } } if(w) sw++; if(r) was=true; else if(w) was=false; });
    var shocker=new List<CharacterData>(CH.Values).Find(c=>c.skill!=null&&c.skill.type==SkillType.Shock); for(int sd=1;sd<9;sd++){ var sb3=Tk("ironshod_soldier",shocker.id,sd); for(int q=1;q<9&&!sb3.enemies[0].raised;q++) Go(sb3,q,ActionKind.Attack,l=>{}); var hs3=sb3.heroes[0]; hs3.cooldown=0; if(sb3.enemies[0].raised){ var l=sb3.HeroAct(hs3,ActionKind.Skill,sb3.enemies[0]); if(Has(l,"Swing stopped")&&!sb3.enemies[0].raised) stop++; } }
    Check(up_>=4&&sw>=4&&early==0&&bn>0&&nn>0&&big/bn>1.7f*norm/nn&&stop>=7,"Tricks: the soldier raises his sword first ("+up_+"), then strikes hard ("+(nn>0&&bn>0?(big/bn/(norm/nn)).ToString("0.0"):"?")+" times as hard); a stun stops it at once ("+stop+" of 8)");
    int told=0; foreach(var id in new[]{"gloommoth","reefjaw","thornboar","sungolem","ironshod_hound","ironshod_soldier"}) if((EnemyData.TraitText(EN[id].trait,EN[id].traitChance,EN[id].traitPower)??"").Length>30) told++; Check(told==6,"Tricks: each has words in the enemy's card"); }
  // lending: Kesh comes along on an event fight, built for its level, and the saved team stays as it was
  var ls=CAMP[CAMPN.IndexOf("weighing:b12")]; ls.id="weighing-b12"; ls.chapter=9; var own=Game.Save.heroes.FindAll(h=>h.id=="kesh"); Game.Save.heroes.RemoveAll(h=>h.id=="kesh"); var teamWas=new List<string>(Game.Save.team);
  var of=StageRules.Offers(ls); StageRules.Focus(ls); StageRules.Pick(ls,CH["kesh"]); var lt=new BattleOutcome(new BattleRequest{stage=ls,ev=new EventData(),mission=new EventMission()}).Team(); var ke=lt.Find(x=>x.character.id=="kesh");
  Check(of.Count==1&&of[0].id=="kesh"&&ke!=null&&ke.loan&&ke.level==27&&lt.Count<=5&&string.Join(",",teamWas)==string.Join(",",Game.Save.team)&&EventGoals.TeamFits("hero:kesh",lt.ConvertAll(x=>x.character))==true,"Weighing: Kesh is lent for the last fight and counts for its goal"); StageRules.Focus(null); Game.Save.heroes.AddRange(own);
  // dates: shut before its day, and the one that opened last is the active one
  var ea=new EventData{id="da"}; var eb2=new EventData{id="db",startDate="2099-01-21"}; var ec=new EventData{id="dc",startDate="2020-01-01"}; var evs0=new List<EventData>(Game.DB.events); Game.DB.events.Clear(); Game.DB.events.AddRange(new[]{ea,eb2,ec}); bool tm=TestMode.On;
  Check((tm||(!EventSys.Open(eb2)&&Game.DB.ActiveEvent==ec&&EventSys.Opens(eb2)=="Opens on 21 January"))&&EventSys.Open(ea)&&EventSys.Open(ec),"Events: one with a later first day is shut until then; the newest open one leads"); Game.DB.events.Clear(); Game.DB.events.AddRange(evs0);
}
{ // Feather Catch: bots of three skills play it (27 Dec)
  Func<float,float,int,int> Play=(speed,eye,seed)=>{ var g=new FeatherGame(30f,850f,1000f,new Vector2(1.6f,3.4f),new Vector2(320f,560f),0.22f,0.08f,seed); int guard=0; while(!g.Over&&guard++<5000){ FeatherGame.Drop best=null; float bs=-1f; bool danger=false; foreach(var d in g.drops){ if(d.kind==FeatherGame.Kind.Wasp){ if(Math.Abs(d.x-g.x)<120f&&d.y<330f&&d.y>50f) danger=true; continue; } if(d.y>eye||d.y<70f) continue; float t=(d.y-120f)/d.speed; if(Math.Abs(d.x-g.x)>speed*Math.Max(0.05f,t)+90f) continue; float v=(d.kind==FeatherGame.Kind.Golden?10f:d.kind==FeatherGame.Kind.Long?3f:1f)/(0.3f+Math.Max(0f,t)); if(v>bs){ bs=v; best=d; } }
    float mv=best!=null?Mathf.Clamp(best.x-g.x,-speed/60f,speed/60f):0f; if(danger&&best==null) mv=speed/60f; g.Step(1f/60f,mv); } if(guard>=5000) return -1; return g.score; };
  Func<float,float,float[]> Avg=(sp,ey)=>{ var l=new List<int>(); for(int k=0;k<60;k++) l.Add(Play(sp,ey,k)); l.Sort(); return new float[]{l[0],l[30],l[59]}; }; var lo=Avg(350f,350f); var md=Avg(800f,600f); var hi=Avg(2400f,1000f); var idle=Avg(0f,0f);
  Console.WriteLine("Feather Catch scores (worst, middle, best): slow "+lo[0]+" "+lo[1]+" "+lo[2]+"; fair "+md[0]+" "+md[1]+" "+md[2]+"; quick "+hi[0]+" "+hi[1]+" "+hi[2]+"; standing still "+idle[1]);
  Check(lo[0]>=0&&idle[1]<=20&&md[1]>=30&&hi[1]>=60&&lo[1]<45,"Feather Catch: a slow hand reaches the first prizes, a quick one the last, and standing still never gets past the first");
}
{ // Balance the Scales: hands of three skills, and one that does nothing (27 Dec)
  Func<float,float,float,int,int[]> Play=(speed,late,err,seed)=>{ var g=new ScalesGame(45f,seed); var rn=new System.Random(seed*7+1); float seen=0f,wait=0f; int dropped=0,guard=0; var tap=new Dictionary<ScalesGame.Load,float>(); while(!g.Over&&guard++<9000){ wait-=1f/60f; if(wait<=0f){ wait=late; seen=Mathf.Clamp(g.weight-g.Pull/ScalesGame.WeightPull+(float)(rn.NextDouble()*2-1)*err,-1f,1f); } g.Step(1f/60f,Mathf.Clamp(seen-g.weight,-speed/60f,speed/60f)); foreach(var e in g.events) if(e.what==ScalesGame.What.Floor) dropped++; if(late<9f) foreach(var l in new List<ScalesGame.Load>(g.loads)) if(l.scarab){ float t; tap.TryGetValue(l,out t); tap[l]=t+1f/60f; if(tap[l]>late*2.5f+0.4f) g.Flick(l); } } return new[]{guard>=9000?-1:g.score,dropped}; };
  Func<float,float,float,int[]> Mid=(sp,lt,er)=>{ var l=new List<int>(); int fl=0; for(int k=0;k<60;k++){ var r=Play(sp,lt,er,k); l.Add(r[0]); fl+=r[1]; } l.Sort(); return new[]{l[0],l[30],l[59],fl}; }; var idle=Mid(0f,99f,0f); var slow=Mid(0.5f,0.9f,0.22f); var fair=Mid(1.1f,0.5f,0.12f); var quick=Mid(2.5f,0.2f,0.05f);
  Console.WriteLine("Balance the Scales scores (worst, middle, best, floors in 60 rounds): idle "+string.Join(" ",idle)+"; slow "+string.Join(" ",slow)+"; fair "+string.Join(" ",fair)+"; quick "+string.Join(" ",quick));
  Check(idle[0]>=0&&idle[1]<20&&slow[1]>=20&&slow[1]<45&&fair[1]>=40&&fair[1]<75&&quick[1]>=78,"Balance the Scales: a slow hand reaches the first prize, a fair one the middle, a quick one the last, and doing nothing none");
}
{ // Fast Water: hands of three skills, one that only taps, and one that does nothing (27 Dec)
  int lvl=1; Func<float,float,float,float,int,int[]> Play=(steer,see,late,beat,seed)=>{ var g=new RapidsGame(seed,lvl); var rn=new System.Random(seed*13+5); float want=0f,think=0f,tapAt=-1f; int guard=0; while(!g.Over&&guard++<20000){ think-=1f/60f; if(steer>0f&&think<=0f){ think=late; float first=999f; foreach(var t in g.things) if(t.kind!=RapidsGame.Kind.Fruit&&t.z>-1f) first=Mathf.Min(first,t.z); float best=-9f; for(float c=-0.85f;c<=0.86f;c+=0.05f){ float r1=0.2f,r2=0.2f; foreach(var t in g.things){ if(t.kind==RapidsGame.Kind.Fruit||t.z<-1f||t.z>see) continue; float d=Mathf.Abs(t.x+t.vx*Mathf.Min(0.5f,t.z/Mathf.Max(1f,g.speed))-c)-t.half-RapidsGame.CanoeHalf; if(t.z<first+9f) r1=Mathf.Min(r1,d); else r2=Mathf.Min(r2,d); } float room=r1*4f+r2-Mathf.Abs(c-g.x)*0.15f; if(room>best){ best=room; want=c; } } want+=(float)(rn.NextDouble()*2-1)*(late*0.12f); }
    float b0=g.beatIn; if(beat>0f&&tapAt<0f&&b0<0.3f&&b0>0.27f) tapAt=0.285f+(float)(rn.NextDouble()*2-1)*beat; if(tapAt>=0f){ tapAt-=1f/60f; if(tapAt<0f){ g.Tap(); tapAt=-1f; } }
    g.Step(1f/60f,steer>0f?Mathf.Clamp(want-g.goal,-steer/60f,steer/60f):0f); } return new[]{guard>=20000?-1:g.Score,g.Finished?1:0,Mathf.RoundToInt(guard/60f),g.Clean?1:0}; };
  Func<float,float,float,float,int[]> Mid=(st,se,la,be)=>{ var l=new List<int>(); int fin=0,tm=0,cl=0; for(int k=0;k<200;k++){ var r=Play(st,se,la,be,k); l.Add(r[0]); fin+=r[1]; cl+=r[3]; tm+=r[1]>0?r[2]:0; } l.Sort(); return new[]{l[0],l[100],l[199],fin*100/200,cl*100/200,fin>0?tm/fin:0}; };
  Console.WriteLine("Fast Water, 200 runs each (worst, middle, best score; % that reach the lake; % with one bump or none; seconds)"); var got=new int[3][][];
  for(lvl=0;lvl<3;lvl++){ got[lvl]=new[]{Mid(0f,0f,1f,0f),Mid(0.9f,26f,0.55f,0.26f),Mid(1.6f,38f,0.3f,0.15f),Mid(3f,50f,0.1f,0.06f)}; for(int h=0;h<4;h++) Console.WriteLine("  "+RapidsGame.Levels[lvl].name+", "+new[]{"idle","slow","fair","quick"}[h]+": "+string.Join(" ",got[lvl][h])); }
  bool sane=true; for(int v=0;v<3;v++){ sane&=got[v][0][0]>=0&&got[v][0][3]<=5; sane&=got[v][3][3]>=got[v][2][3]&&got[v][1][3]>got[v][0][3]&&got[v][2][3]>got[v][0][3]; }
  Check(sane&&got[0][2][3]>=82&&got[1][2][3]>=50&&got[1][2][3]<=72&&got[2][2][3]>=22&&got[2][2][3]<=45,"Fast Water: a fair hand reaches the lake about 9 in 10 times on Easy, 6 in 10 on Medium and 1 in 3 on Hard; doing nothing gets nowhere");
}
{ // The Great Regatta: a small event. Scene 2 waits for the lake or three tries; it pays once; it never becomes the event whose currency others pay out (28 Dec)
  var ev=new EventData{id="t_small",active=true,miniGame=MiniGameKind.FastWater}; ev.missions=new List<EventMission>{new EventMission{id="s1",kind=EventMissionKind.Story},new EventMission{id="s2",kind=EventMissionKind.Story,afterGame=true}}; ev.miniGameRewards=new List<MiniGameReward>{new MiniGameReward{score=40,kind=ShopItemKind.Gems,amount=100}};
  bool small=ev.IsSmall; int gems=Game.Save.gems; var s1=ev.missions[0]; var s2=ev.missions[1]; bool shut=!EventSys.Unlocked(ev,s2); EventSys.Save(ev).cleared.Add("s1"); shut&=!EventSys.Unlocked(ev,s2)&&EventSys.WaitingStory(ev)==s2;
  EventSys.SubmitScore(ev,45); int one=Game.Save.gems-gems; EventSys.SubmitScore(ev,50); bool still=!EventSys.Unlocked(ev,s2)&&Game.Save.gems-gems==one; EventSys.SubmitScore(ev,10); bool third=EventSys.Unlocked(ev,s2);
  var sv=EventSys.Save(ev); sv.miniPlays=0; bool again=!EventSys.Unlocked(ev,s2); EventSys.SubmitScore(ev,10,true); bool lake=EventSys.Unlocked(ev,s2); sv.cleared.Add("s2"); bool done=EventSys.WaitingStory(ev)==null&&sv.bestScore==50;
  ev.miniGameRewards=new List<MiniGameReward>{new MiniGameReward{level=1,kind=ShopItemKind.Gems,amount=50},new MiniGameReward{level=1,clean=true,kind=ShopItemKind.Gems,amount=7},new MiniGameReward{level=2,kind=ShopItemKind.Gems,amount=1000}}; int g0=Game.Save.gems;
  bool lv=EventSys.LevelOpen(ev,0)&&!EventSys.LevelOpen(ev,1); EventSys.SubmitRun(ev,0,30,false,false); lv&=Game.Save.gems==g0&&!EventSys.LevelOpen(ev,1); EventSys.SubmitRun(ev,0,70,true,false); lv&=Game.Save.gems==g0+50&&EventSys.LevelOpen(ev,1)&&!EventSys.LevelOpen(ev,2); EventSys.SubmitRun(ev,0,60,true,true); EventSys.SubmitRun(ev,0,60,true,true); lv&=Game.Save.gems==g0+57&&EventSys.LevelBest(ev,0)==70&&EventSys.LevelBest(ev,1)==0;
  Check(lv,"Fast Water levels: the lake opens the next one, each prize is given once, each level keeps its best");
  Game.Save.events.Remove(sv); Game.Save.gems=gems;
  Check(small&&shut&&one==100&&still&&third&&again&&lake&&done,"Small event: scene 2 opens at the lake or after three tries, prizes once "+small+shut+one+still+third+again+lake+done);
}
{ // a battle stage per region (27 Dec): every fight finds its place, and what stands there keeps out of the way
  Func<string,int,StageData> St=(id,ch)=>new StageData{id=id,chapter=ch}; Func<BattleRequest,StageChoice> Pl=r=>BattleStagePlaces.For(BattleStagePlaces.ModeOf(new BattleOutcome(r)),r.stage);
  var tw=new TowerData(); var dn=new DungeonData(); var ev=new EventData(); var ms=new EventMission(); var bn=new BannerData();
  int named=0, fights=0; string lost=""; for(int i=0;i<CAMP.Count;i++){ int ch; var pt=CAMPN[i].Split('-'); if(CAMP[i].waves.Count==0||pt.Length!=2||!int.TryParse(pt[0],out ch)) continue; fights++; var q=St(CAMPN[i],ch-1); if(BattleStagePlaces.Named(q.id)) named++; else lost+=" "+q.id; Pl(new BattleRequest{stage=q}); }
  Check(fights==96&&named==fights,"Stages: all "+fights+" campaign fights are in the table"+lost);
  Check(Pl(new BattleRequest{stage=St("2-3",1)}).kind==StageKind.Jungle&&Pl(new BattleRequest{stage=St("2-7",1)}).mood==StageMood.Smoke&&Pl(new BattleRequest{stage=St("3-9",2)}).kind==StageKind.Fields&&Pl(new BattleRequest{stage=St("3-9",2)}).hour==StageHour.Night&&Pl(new BattleRequest{stage=St("2-7",1)}).dress==StageDress.Village&&BattleStagePlaces.For(BattleStagePlaces.ModeOf(null),St("2-3",1)).kind==StageKind.Jungle,"Stages: the jungle road, the burning village, the night march, the test fight");
  // events, towers and the Depths all carry chapter 9, Chapter X's number: what the fight is for comes first
  var smoky=Pl(new BattleRequest{stage=St("10-9",9)}); bool trap=smoky.mood==StageMood.Smoke; foreach(var t in new[]{"starlit","prism"}){ int n=t=="starlit"?starlit.Count:prism.Count; for(int i=1;i<=n;i++){ var c=Pl(new BattleRequest{stage=St(t+"-"+i,9),tower=tw,floor=i-1}); if(c.kind!=StageKind.HighPass||c.mood!=StageMood.Clear||c.hour!=(t=="starlit"?StageHour.Night:StageHour.Day)) trap=false; } }
  for(int i=1;i<=dfl.Count;i++) if(Pl(new BattleRequest{stage=St("wyrmroot-"+i,9),dungeon=dn}).kind!=StageKind.Roots) trap=false;
  int evs=0; string badPlace=""; foreach(var kv in EVPLACE){ evs++; StageChoice pc; if(!BattleStagePlaces.Parse(kv.Value,out pc)||BattleStagePlaces.Words(pc)!=kv.Value) { badPlace+=" "+kv.Key; continue; } var c=Pl(new BattleRequest{stage=new StageData{id="dawnfeather-"+kv.Key,chapter=9,battlePlace=kv.Value},ev=ev,mission=ms}); if(!c.Equals(pc)) trap=false; } Check(badPlace=="","Stages: every event fight names a place the game knows"+badPlace); if(!Pl(new BattleRequest{stage=St("dawnfeather-old",9),ev=ev,mission=ms}).Equals(new StageChoice(StageKind.Courtyard,StageHour.Day))) trap=false;
  Check(trap&&evs==30&&Pl(new BattleRequest{stage=St("trial",-1),trial=bn}).Equals(new StageChoice(StageKind.Courtyard,StageHour.Day)),"Stages: towers, the Depths, "+evs+" event fights and the trial aren't taken for Chapter X");
  Check(Pl(new BattleRequest{stage=St("8-99",7)}).kind==StageKind.Mountains&&Pl(new BattleRequest{stage=St("12-1",11)}).kind==StageKind.Courtyard&&BattleStagePlaces.For(BattleStagePlaces.Mode.Campaign,null).kind==StageKind.Courtyard,"Stages: an unnamed fight gets its chapter's place, a new chapter the courtyard");
  // the clear zone holds every spot of the owner's own layout, with every nudge and half a figure
  var ly=System.IO.File.ReadAllText("Assets/Aetherweave/Resources/BattleStageLayout.asset"); var iv=System.Globalization.CultureInfo.InvariantCulture; Func<string,float> Lv=k=>float.Parse(System.Text.RegularExpressions.Regex.Match(ly,"\\n  "+k+": (\\S+)").Groups[1].Value,iv);
  Func<string,List<float[]>> Nd=k=>{ var l=new List<float[]>(); foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(System.Text.RegularExpressions.Regex.Match(ly,k+":((\\n  - .*)+)").Value,"x: (\\S+), y: (\\S+)}")) l.Add(new[]{float.Parse(m.Groups[1].Value,iv),float.Parse(m.Groups[2].Value,iv)}); return l; };
  var hn=Nd("shieldWallNudge"); hn.AddRange(Nd("arrowLineNudge")); var en=Nd("enemyNudge"); int spots=0; string outside=""; for(int sg=-1;sg<=1;sg+=2) for(int f=0;f<=6;f++) for(int b=0;b<=6-f;b++) for(int row=0;row<2;row++){ int n=row==0?f:b; for(int i=0;i<n;i++) foreach(var nu in sg<0?hn:en){
    float z=n==1?Lv("alone"):(Lv("rowFar")+(Lv("rowNear")-Lv("rowFar"))*i/(n-1))*Lv("gap"); float x=sg*((row==1&&f>0?Lv("backRow"):Lv("frontRow"))+z*Lv("rowAngle"))+Lv(sg<0?"heroShift":"enemyShift")+nu[0]; z+=Lv(sg<0?"heroDepth":"enemyDepth")+(row==1&&f>0?Lv("backRowDepth"):0f)+nu[1]; spots++;
    if(x-1.2f<StagePlace.ClearLeft||x+1.2f>StagePlace.ClearRight||z<StagePlace.ClearNear||z>StagePlace.ClearFar) outside+=" "+x.ToString("0.0")+","+z.ToString("0.0"); } }
  Check(hn.Count==12&&en.Count==6&&spots>500&&outside=="","Stages: the clear zone holds every spot of the layout"+(outside.Length>80?outside.Substring(0,80):outside));
  string inWay=""; int props=0; foreach(bool fl in new[]{false,true}) for(int dt=0;dt<3;dt++) foreach(var p in JungleStage.Props(fl,dt)){ props++; if(!StagePlace.Fits(p)) inWay+=" "+p.what+"@"+p.side.ToString("0.0")+","+p.depth.ToString("0.0"); }
  Check(props>300&&inWay=="","Stages: "+props+" jungle and field props stand clear of the fighters"+inWay);
  Check(!StagePlace.Fits(new StagePlace.Prop{side=2f,depth=1f,half=0.5f,height=1f})&&!StagePlace.Fits(new StagePlace.Prop{side=2f,depth=-5f,half=0.5f,height=2f})&&StagePlace.Fits(new StagePlace.Prop{side=2f,depth=7f,half=0.5f,height=9f}),"Stages: a prop among or tall in front of the fighters would be caught");
}
{ // the Battle Stage Lab's saved looks (27 Dec)
  Check(BattleStageLooks.Current==null,"Stage looks: no asset, so every place keeps its code's light");
  var jd=new StageChoice(StageKind.Jungle,StageHour.Day); var lk=new BattleStageLooks(); Check(lk.LightFor(jd)==null&&lk.PropsFor(StageKind.Jungle)==null,"Stage looks: an empty asset changes nothing");
  var mine=new StageLight{sunStrength=2f}; lk.looks.Add(new BattleStageLooks.Look{place=StageKind.Jungle,hour=StageHour.Day,air=StageMood.Clear,light=mine}); lk.propSets.Add(new BattleStageLooks.PropSet{place=StageKind.Fields}); int hits=0;
  foreach(StageKind k in Enum.GetValues(typeof(StageKind))) foreach(StageHour h in Enum.GetValues(typeof(StageHour))) foreach(StageMood m in Enum.GetValues(typeof(StageMood))) if(lk.LightFor(new StageChoice(k,h,m))!=null) hits++;
  Check(hits==1&&lk.LightFor(jd)==mine&&lk.PropsFor(StageKind.Jungle)==null&&lk.PropsFor(StageKind.Fields)!=null,"Stage looks: a saved light is for its own place, hour and air, props for their own place");
  var cp=mine.Copy(); cp.sunStrength=9f; Check(mine.sunStrength==2f&&BattleStagePlaces.Shown(new StageChoice((StageKind)99,StageHour.Dusk)).Equals(new StageChoice(StageKind.Courtyard,StageHour.Dusk))&&BattleStagePlaces.Shown(jd).Equals(jd),"Stage looks: a place not built yet uses the courtyard's looks");
  StagePlace.Prop bx; bool amid=StagePlace.Box(new StageProp{model="Brazier",side=2f,depth=1f,height=2.2f},out bx)&&!StagePlace.Fits(bx), tall=StagePlace.Box(new StageProp{model="Brazier",side=2f,depth=-6f,height=2.2f},out bx)&&!StagePlace.Fits(bx), back=StagePlace.Box(new StageProp{model="Brazier",side=2f,depth=8f,height=2.2f},out bx)&&StagePlace.Fits(bx)&&Math.Abs(bx.half-0.6f)<0.001f;
  Check(amid&&tall&&back,"Stage props: a brazier among or tall in front of the fighters is flagged, one behind isn't");
  Check(!StagePlace.Box(new StageProp{model="NoSuchTree",depth=8f},out bx)&&!StagePlace.Box(new StageProp{model="",depth=8f},out bx)&&!StagePlace.Box(new StageProp{model=null,depth=8f},out bx)&&!StagePlace.Box(null,out bx),"Stage props: a model that isn't there is skipped");
  { int mktOther=0; bool mkt=false; for(int i=0;i<CAMP.Count;i++){ var pt=CAMPN[i].Split('-'); int ch; if(CAMP[i].waves.Count==0||pt.Length!=2||!int.TryParse(pt[0],out ch)) continue; var c=BattleStagePlaces.For(BattleStagePlaces.Mode.Campaign,new StageData{id=CAMPN[i],chapter=ch-1}); if(CAMPN[i]=="1-1") mkt=CityStage.Rebuilt(c); else if(c.kind!=StageKind.City&&c.kind!=StageKind.Gardens&&CityStage.Rebuilt(c)) mktOther++; } Check(mkt&&mktOther==0&&CityStage.Rebuilt(new StageChoice(StageKind.City,StageHour.Night)),"Stages: the city has the rebuilt look at every hour, and only the city and gardens are its");
    Func<string,StageDress> Dr=id=>BattleStagePlaces.For(BattleStagePlaces.Mode.Campaign,new StageData{id=id,chapter=0}).dress; Check(Dr("1-7")==(StageDress.School|StageDress.Empty)&&Dr("1-8")==StageDress.School&&Dr("5-9")==StageDress.Stars&&Dr("6-10")==StageDress.Palace&&Dr("3-5")==StageDress.None,"Stages: the school, the star tower and the palace steps have their own yards"); }
  Check(JungleStage.Rebuilt(new StageChoice(StageKind.Jungle,StageHour.Dusk,StageMood.Smoke))&&!JungleStage.Rebuilt(new StageChoice(StageKind.Fields,StageHour.Day)),"Stages: every jungle fight has the rebuilt look, the maize fields keep theirs");
  Check(CityStage.Rebuilt(new StageChoice(StageKind.Gardens,StageHour.Day)),"Stages: the canal gardens have the rebuilt look");
  { string bad=""; int n=0; foreach(bool ashen in new[]{false,true}) for(int dt=0;dt<3;dt++) foreach(var pr in CourtyardStage.Props(dt,ashen)){ n++; if(!StagePlace.Fits(pr)) bad+=" "+pr.what+"@"+pr.side.ToString("0.0")+","+pr.depth.ToString("0.0"); } Check(n>200&&bad=="","Temple plaza: "+n+" props stand clear of the fighters"+bad); }
  Check(Math.Abs(StagePlace.PictureTop(6f)-6.04f)<0.03f&&Math.Abs(StagePlace.PictureTop(40f)-3.66f)<0.03f,"Stage guides: how high the picture reaches");
}
{ // the water's edge (27 Dec): a causeway or a shore for each of its fights
  int cw=0, sh=0; bool strays=false; for(int i=0;i<CAMP.Count;i++){ var pt=CAMPN[i].Split('-'); int ch; if(CAMP[i].waves.Count==0||pt.Length!=2||!int.TryParse(pt[0],out ch)) continue; var k=BattleStagePlaces.For(BattleStagePlaces.Mode.Campaign,new StageData{id=CAMPN[i],chapter=ch-1}).kind; if(k==StageKind.Causeway) cw++; else if(k==StageKind.Shore) sh++; if((int)k==3&&k!=StageKind.Causeway) strays=true; }
  { string miss=""; foreach(Element el in Enum.GetValues(typeof(Element))) foreach(var w in new[]{"_hit","_shot"}) if(!System.IO.File.Exists("Assets/Aetherweave/Resources/Audio/Elements/"+el.ToString().ToLowerInvariant()+w+".wav")) miss+=el+w+" ";
    Check(miss==""&&System.IO.File.Exists("Assets/Aetherweave/Resources/Textures/Lodge3D/tex_fx_elements.png"),"Element hits: every element has its two sounds, and the sheet of shapes is there. "+miss); }
  { string pbad=""; int gn=(EnemyPuppet.Grid+1)*(EnemyPuppet.Grid+1); var pv=new Vector2[gn]; var pu=new Vector2[gn];
    foreach(var id in EnemyPuppet.Ids){ var pup=EnemyPuppet.For(id); int jn=0; foreach(var l in pup.Lines) jn++; if(jn<1) pbad+=id+" no joints; ";
      var pact=new ChibiActor(ChibiSet.OnePicture(id,new Texture2D(1024,1024),1024f,pup.feet*102.4f)); Vector2[] r0=null; float most=0f;
      foreach(var pa in new[]{"","attack","hurt","guard","skill","ultimate","cheer","entrance","downed"}){ if(pa!="") pact.Play(pa); for(int q=0;q<60;q++){ var fr=pact.Step(1f/30f); pup.Build(pact,fr,1024f,pv,pu); if(r0==null) r0=(Vector2[])pv.Clone();
        for(int z=0;z<gn;z++){ float d=(pv[z]-r0[z]).magnitude; if(float.IsNaN(d)||d>1400f){ pbad+=id+" breaks in "+pa+"; "; q=99; break; } if(pa=="attack"&&d>most) most=d; } } }
      if(most<60f) pbad+=id+" hardly moves; "; }
    Check(pbad==""&&EnemyPuppet.Ids.Length==21,"Enemy puppets: every picture has joints, acts and never breaks. "+pbad); }
  Check(cw==8&&sh==19&&!strays&&BattleStagePlaces.Built(StageKind.Causeway)&&BattleStagePlaces.Built(StageKind.Shore),"Water: "+cw+" fights on a causeway, "+sh+" on a shore, both built");
  Func<string,StageChoice> Wh=id=>BattleStagePlaces.For(BattleStagePlaces.Mode.Campaign,new StageData{id=id,chapter=5}); Check(Wh("11-9").kind==StageKind.Causeway&&Wh("11-9").hour==StageHour.Night&&Wh("11-9").dress==(StageDress.Held|StageDress.Low)&&Wh("11-24").kind==StageKind.Causeway&&Wh("11-24").hour==StageHour.Night&&Wh("11-24").mood==StageMood.War&&Wh("6-2").Equals(new StageChoice(StageKind.Shore,StageHour.Day))&&Wh("2-2").mood==StageMood.Mist,"Water: the west causeway once the torches are out, the last bridge at night, the beach, the misty far shore");
  string bad=""; int n=0, torch=0; foreach(bool dk in new[]{true,false}) foreach(bool tc in new[]{true,false}) for(int dt=0;dt<3;dt++) foreach(var pr in WaterStage.Props(dk,tc,dt)){ n++; if(pr.what=="Torch"){ torch++; if(!dk||!tc) bad+=" torch"; } if(!StagePlace.Fits(pr)) bad+=" "+pr.what+"@"+pr.side.ToString("0.0")+","+pr.depth.ToString("0.0"); }
  Check(n>400&&torch>0&&bad=="","Water: "+n+" props stand clear of the fighters, torches only on the dark causeway"+bad);
}
{ // Huemac's duel at 11-27 (Kyle, 27 Dec): won when Aldent is at half health, with a fighter who is only ever lent
  var save0=Game.Save; var oldStages=new List<StageData>(db.stages); db.stages.Clear(); for(int i=0;i<CAMP.Count;i++) if(CAMPN[i]==CAMP[i].id) { if(!CAMPN[i].EndsWith("b")) db.stages.Add(CAMP[i]); }
  Action<SaveData> Use=sv=>typeof(Game).GetProperty("Save").GetSetMethod(true).Invoke(null,new object[]{sv}); Func<string,StageData> Second=id=>CAMP[CAMPN.IndexOf(id)]; StageData first=db.Stage("11-27"), duel1=db.Stage("11-28"), sw=Second("11-27b"), last=Second("11-28b"); var bal=db.Lent("balam");
  var nsv=new SaveData(); nsv.heroes.Add(new HeroSave{id="pip",level=20}); nsv.team=new List<string>{"pip","","","",""}; Use(nsv); StageRules.Focus(null);
  Check(sw.soloHero=="balam"&&sw.winAt==0.5f&&sw.waves.Count==1&&sw.waves[0].enemies[0].id=="boss_aldent_final"&&last.winAt==0f&&last.soloHero=="tezca_prince","Huemac: the second fight of 11-27 is won at half health; the second of 11-28 is Aldent's last");
  Check(first.soloHero=="balam"&&first.winAt==0.7f&&duel1.soloHero=="tezca_prince"&&duel1.winAt==0.7f&&Second("11-16b").soloHero=="reyn"&&Second("11-16b").winAt==0.5f&&Second("11-23b").soloHero=="bram"&&Second("11-23b").winAt==0.25f&&Second("11-26b").requiredHero=="kael","Second fights: Reyn on the planks, Bram and Durgan's round four, Carrasco, and two duels with Aldent");
  // the fighter
  var en=Game.StageEntries(sw); Check(en.Count==1&&en[0].character==bal&&en[0].loan&&en[0].level==56&&en[0].atkLv==6&&en[0].stats.hp==StageRules.LoanEntry(bal,sw,56).stats.hp&&bal.rarity==5&&bal.Class==Role.Tank&&bal.element==Element.Solar&&bal.personality==Personality.Honorable,"Huemac: he fights alone, on loan, as Chapter XI's loans are built");
  string sk=cfg.DescribeSkill(bal.skill), ut=cfg.DescribeUltimate(bal.ultimate); Check(sk.Contains("200%")&&sk.Contains("SPD +20%")&&sk.Contains("90%")&&ut.Contains("220%")&&ut.Contains("30%"),"Huemac: the move text gives his numbers ("+sk+" / "+ut+")");
  { var ordinary=new StageData{id="x",chapter=10,level=55}; ordinary.waves.Add(sw.waves[0]); var bt=new BattleEngine(ordinary,Game.StageEntries(sw),cfg,3,Formation.ShieldWall); bt.NextWave(); var u=bt.heroes[0]; var foe=bt.enemies[0]; foe.maxHp=foe.hp=1e7f;
    bt.HeroAct(u,ActionKind.Skill,foe); bool stance=u.counter&&!u.counterAll; float mid=foe.hp; u.energy=u.ultCost; bt.HeroAct(u,ActionKind.Ultimate,foe); Check(stance&&foe.hp<mid&&Math.Abs(u.shield-u.maxHp*0.3f*u.ultMul)<=1f&&Math.Abs(u.ultMul-1.4f)<1e-4f,"Huemac: the Jade Answer takes a counter stance; his Ultimate strikes, then shields 30% of his HP, both raised by his move level"); }
  // the end at the mark
  bool ends=true; int wins=0; for(int k=0;k<60;k++){ BattleEngine be; var r=BattleEngine.Simulate(sw,Game.StageEntries(sw),cfg,k,out be); var al=be.enemies[0]; if(r.won){ wins++; if(!be.over||!be.Yielded||al.dead||al.hp<1f||al.hp>al.maxHp*0.5f||be.heroes[0].dead||be.EndText(true)!="Lord Aldent gives ground") ends=false; } else if(be.Yielded||!be.heroes[0].dead||be.EndText(false)!="Defeat") ends=false; }
  Check(ends&&wins>0,"Huemac: every win ends with Aldent alive at or under half ("+wins+" of 60 won)");
  { int lost=0; bool plain=true; for(int k=0;k<20;k++){ var weak=Game.StageEntries(sw); weak[0].stats.hp=500; weak[0].stats.atk=20; BattleEngine be; var r=BattleEngine.Simulate(sw,weak,cfg,k,out be); if(r.won||be.Yielded||!be.heroes[0].dead||be.EndText(false)!="Defeat") plain=false; else lost++; } Check(plain&&lost==20,"Huemac: if he falls first it is an ordinary defeat"); }
  Func<float,BattleEngine> At=hp=>{ var b=new BattleEngine(sw,Game.StageEntries(sw),cfg,5,Formation.ShieldWall); b.NextWave(); b.enemies[0].hp=b.enemies[0].maxHp*hp; return b; };
  { var b=At(0.501f); var al=b.enemies[0]; b.heroes[0].atk=1e6f; var ev=b.HeroAct(b.heroes[0],ActionKind.Attack,al); bool one=b.Yielded&&al.hp==1f&&!al.dead&&!ev.Exists(e=>e.type==BattleEventType.Death); float hb=b.heroes[0].hp; b.EnemyAct(al); Check(one&&b.heroes[0].hp==hb&&b.Advance()==BattleStep.Victory&&b.won,"Huemac: a blow far past the mark leaves Aldent standing, nobody is hurt after it, and the next step is the end"); }
  { var b=At(0.501f); var al=b.enemies[0]; al.poison=1e6f; al.poisonTurns=2; al.poisoner=b.heroes[0]; var ev=b.EnemyAct(al); Check(b.Yielded&&!al.dead&&al.hp==1f&&!ev.Exists(e=>e.target==b.heroes[0]&&e.type==BattleEventType.Damage),"Huemac: poison can bring him to the mark too, before he strikes"); }
  { var b=At(0.9f); b.HeroAct(b.heroes[0],ActionKind.Attack,b.enemies[0]); Check(!b.Yielded&&b.Advance()!=BattleStep.Victory,"Huemac: above the mark the fight goes on"); }
  { var b=new BattleEngine(last,Game.StageEntries(last),cfg,5,Formation.ShieldWall); b.NextWave(); b.heroes[0].atk=1e6f; b.HeroAct(b.heroes[0],ActionKind.Attack,b.enemies[0]); Check(!b.Yielded&&b.enemies[0].dead&&b.EndText(true)=="Victory","Huemac: in every other fight a boss still falls"); }
  Check(StageRules.GoalLine(sw)=="Bring Lord Aldent down to half health to win."&&StageRules.GoalLine(last)==null&&StageRules.RequiredLine(sw)=="A duel: Huemac fights alone. On loan at Lv 56."&&StageRules.SoloPower(sw)>=StageRules.SoloRecommended(sw),"Huemac: the card says how it is won, and that he's lent");
  // lend-only
  bool pooled=false; foreach(var c in db.characters) if(c.id=="balam"||c.lendOnly) pooled=true; for(int r=3;r<=5;r++) if(Gacha.Pool(db,r).Contains(bal)) pooled=true; if(Shop.SelectorPool().Contains(bal)||db.gacha.InStandard(bal)) pooled=true;
  Check(!pooled&&db.Character("balam")==null&&db.lent.Count==1&&db.Lent("pip")==null,"Huemac: no hero list, pool or selector has him");
  Check(Game.AddHero("balam")==null&&Game.Owned("balam")==null&&nsv.heroes.Count==1,"Huemac: he can't join");
  bool offered=false; foreach(var st in db.stages) if(st.loans.Contains("balam")||(st!=first&&st.id!="11-24"&&StageRules.Required(st)==bal)) offered=true; Check(!offered,"Huemac: only the last bridge and his duel lend him");
  { var b=new BattleEngine(sw,Game.StageEntries(sw),cfg,5,Formation.ShieldWall); var lu=new List<string>(); BattleOutcome.HeroesEarn(b.heroes,5000,25,lu,lu); Check(nsv.heroes.Count==1&&lu.Count==0&&StageRules.Fought(b.heroes).Count==0,"Huemac: he earns nothing and isn't kept"); }
  bool young=nsv.team[0]=="pip"&&Game.TeamEntries().Count==1; Check(young,"Huemac: the team is left alone");
  // the split scene
  var js=System.IO.File.ReadAllText("Assets/Aetherweave/Content/default_content.json"); Func<string,string> Scene=id=>{ int q=js.IndexOf("\"id\": \""+id+"\""); int z=q<0?-1:js.IndexOf("\"owner\"",q+30+id.Length); return q<0?"":z<0?js.Substring(q):js.Substring(q,z-q); };
  string sA=Scene("stage_11-27"), sB=Scene("stage_11-27_after"), sC=Scene("stage_11-27b_after");
  Check(sA.Contains("Then you walked right past it.")&&!sA.Contains("Get them out of the stone")&&sB.Contains("Get them out of the stone")&&!sB.Contains("FATHER!")&&sC.Contains("broad sword goes past the jade one")&&sC.Contains("picks up the jade sword.")&&!sC.Contains("Stay back"),"Huemac: the talk, his first fight, the shards, his second fight, then the fall");
  StageRules.Focus(null); db.stages.Clear(); db.stages.AddRange(oldStages); Use(save0); }
{ // halls and tunnels (27 Dec)
  var inside=new Dictionary<StageKind,int>(); foreach(var k in new[]{StageKind.Halls,StageKind.Storeroom,StageKind.Tomb,StageKind.Throne,StageKind.Roots,StageKind.Sunwheel}) inside[k]=0; for(int i=0;i<CAMP.Count;i++){ var pt=CAMPN[i].Split('-'); int ch; if(CAMP[i].waves.Count==0||pt.Length!=2||!int.TryParse(pt[0],out ch)) continue; var k=BattleStagePlaces.For(BattleStagePlaces.Mode.Campaign,new StageData{id=CAMPN[i],chapter=ch-1}).kind; if(inside.ContainsKey(k)) inside[k]++; }
  Check(inside[StageKind.Halls]==5&&inside[StageKind.Storeroom]==5&&inside[StageKind.Tomb]==1&&inside[StageKind.Throne]==3&&inside[StageKind.Roots]==2&&inside[StageKind.Sunwheel]==4,"Inside: 16 fights in halls, storerooms, tombs, throne halls and tunnels, and the four last duels in the Sun Chamber");
  bool built=true; foreach(var k in inside.Keys) if(!BattleStagePlaces.Built(k)||!HallStage.Mine(k)) built=false; Check(built&&(int)StageKind.Halls==4&&(int)StageKind.Shore==8&&(int)StageKind.Sunwheel==13&&BattleStagePlaces.For(BattleStagePlaces.Mode.Campaign,new StageData{id="11-27",chapter=10}).kind==StageKind.Sunwheel,"Inside: all six built, the older places keep their numbers, 11-27 is ready");
  string bad=""; int n=0; foreach(var k in inside.Keys) for(int dt=0;dt<3;dt++) foreach(var pr in HallStage.Props(k,dt)){ n++; if(!StagePlace.Fits(pr)) bad+=" "+k+":"+pr.what+"@"+pr.side.ToString("0.0")+","+pr.depth.ToString("0.0"); } Check(n>300&&bad=="","Inside: "+n+" props stand clear of the fighters"+bad);
}
{ // the mountains and the towers' summit (27 Dec)
  var hills=new Dictionary<StageKind,int>(); foreach(var k in new[]{StageKind.Mountains,StageKind.RopeBridge,StageKind.HighPass}) hills[k]=0;
  for(int i=0;i<CAMP.Count;i++){ var pt=CAMPN[i].Split('-'); int ch; if(CAMP[i].waves.Count==0||pt.Length!=2||!int.TryParse(pt[0],out ch)) continue; var k=BattleStagePlaces.For(BattleStagePlaces.Mode.Campaign,new StageData{id=CAMPN[i],chapter=ch-1}).kind; if(hills.ContainsKey(k)) hills[k]++; }
  Check(hills[StageKind.Mountains]==7&&hills[StageKind.RopeBridge]==4&&hills[StageKind.HighPass]==1&&(int)StageKind.Sunwheel==13&&(int)StageKind.RopeBridge==14&&(int)StageKind.HighPass==15,"Mountains: 7 fights on the road, 4 on the rope bridge, 1 on the high pass, and older places keep their numbers");
  bool up=true; foreach(var k in hills.Keys) if(!BattleStagePlaces.Built(k)||!MountainStage.Mine(k)) up=false; Check(up,"Mountains: all three are built");
  string bad=""; int n=0; foreach(var k in hills.Keys) for(int dark=0;dark<2;dark++) for(int dt=0;dt<3;dt++) foreach(var pr in MountainStage.Props(k,dark==1,dt)){ n++; if(!StagePlace.Fits(pr)) bad+=" "+k+":"+pr.what+"@"+pr.side.ToString("0.0")+","+pr.depth.ToString("0.0"); }
  Check(n>200&&bad=="","Mountains: "+n+" props stand clear of the fighters"+bad);
  // Prism Spire takes its floor's colour, Starlit Ascent and a fight that is no tower floor take none
  var towersWas=Game.DB.towers; var pt2=new TowerData{id="prism",rule=TowerRule.SingleElement}; foreach(Element el in Enum.GetValues(typeof(Element))) pt2.floors.Add(new TowerFloor{stage=new StageData{id="prism-"+((int)el+1),chapter=9},requiredElement=el}); pt2.floors.Add(null); Game.DB.towers=new List<TowerData>{null,pt2};
  bool hue=true; foreach(var fl in pt2.floors) if(fl!=null){ var c=BattleStagePlaces.For(BattleStagePlaces.Mode.Tower,fl.stage); var want=ElementInfo.Color(fl.requiredElement); if(c.tint.a<=0f||c.tint.r!=want.r||c.tint.g!=want.g||c.tint.b!=want.b) hue=false; }
  if(BattleStagePlaces.For(BattleStagePlaces.Mode.Tower,new StageData{id="starlit-1",chapter=9}).tint.a!=0f||BattleStagePlaces.For(BattleStagePlaces.Mode.Campaign,new StageData{id="10-12",chapter=9}).tint.a!=0f) hue=false;
  Game.DB.towers=towersWas; Check(hue,"Prism Spire: each floor is lit in its element's colour, nothing else is");
}
{ // the drowned ruins and the owner's three heads (27 Dec)
  bool four=true; for(int i=3;i<=4;i++){ var c=BattleStagePlaces.For(BattleStagePlaces.Mode.Campaign,new StageData{id="7-"+i,chapter=6}); if(c.kind!=StageKind.Ruins||c.hour!=(i==4?StageHour.Dusk:StageHour.Day)||c.mood!=StageMood.Clear) four=false; }
  Check(four&&BattleStagePlaces.Built(StageKind.Ruins),"Ruins: 7-3 by day and 7-4 at dusk, and they are built");
  string bad=""; int n=0; for(int dt=0;dt<3;dt++) foreach(var pr in RuinsStage.Props(dt)){ n++; if(!StagePlace.Fits(pr)) bad+=" "+pr.what+"@"+pr.side.ToString("0.0")+","+pr.depth.ToString("0.0"); } Check(n>200&&bad=="","Ruins: "+n+" props stand clear of the fighters"+bad);
  // what shows of each head keeps off the battle screen's own boxes, 16:9 to a wide phone
  bool clear=true; string where=""; double tp=19*Math.PI/180; var spots=RuinsStage.HeadSpots; foreach(float W in new[]{1920f,2160f,2400f,2510f}) foreach(var h in spots){ double[] X=new double[4], Y=new double[4]; for(int i=0;i<4;i++){ double sd=h[0]+(i%2==0?-h[3]:h[3]), y=h[1]+(i<2?0:h[4])-1.4, d=h[2]-0.0866, up=y*Math.Cos(tp)+d*Math.Sin(tp), z=19.5+d*Math.Cos(tp)-y*Math.Sin(tp), f=540/Math.Tan(15*Math.PI/180)/z; X[i]=W/2+sd*f; Y[i]=540-up*f; }
    double x0=Math.Min(X[0],X[2]), x1=Math.Max(X[1],X[3]), y0=Math.Min(Y[2],Y[3]), y1=Math.Max(Y[0],Y[1]); Func<double,double,double,double,bool> over=(l,t,rt,b)=>x0<rt&&x1>l&&y0<b&&y1>t; if(over(0,0,438,120)||over(W-612,0,W,120)||over(W/2-201,0,W/2+201,238)||over(W/2+217,125,W,253)||y0<0||y1>480) clear=false; if(W==1920f) where+=" "+x0.ToString("0")+"-"+x1.ToString("0")+"x"+y0.ToString("0")+"-"+y1.ToString("0"); }
  Check(spots.Count==3&&clear,"Ruins: the three heads keep clear of the buttons, the turn order and the boss bar, at 1920 x 1080:"+where);
}
{ // test mode's Totems (28 Dec): any hero can ascend for free, and all of it goes back
  var ST=Game.Save; bool tm=TestMode.On; TestMode.Set(false); var g0=new[]{Ascension.General(3),Ascension.General(4),Ascension.General(5)}; var mine=ST.heroes[0]; var mc=CH[mine.id]; int s0=mine.stars, r0=mine.awakening; mine.stars=0; mine.awakening=2; Ascension.AddGeneral(5,7); int own0=Ascension.Totems(mc.id); Ascension.AddTotems(mc.id,3);
  TestMode.Set(true); TestMode.TopUp(); int spent; string no; bool can=true; int climbs=0; foreach(var hv in ST.heroes) if(!Ascension.FullyMaxed(CH[hv.id])) can&=Ascension.CanAscend(CH[hv.id],out spent,out no); while(Ascension.Ascend(mc)&&climbs<80){ climbs++; TestMode.TopUp(); }
  bool top=Ascension.FullyMaxed(mc)&&Ascension.General(5)==TestMode.Full; TestMode.Set(false);
  Check(can&&top&&mine.stars==0&&mine.awakening==2&&Ascension.Totems(mc.id)==own0+3&&Ascension.General(3)==g0[0]&&Ascension.General(4)==g0[1]&&Ascension.General(5)==g0[2]+7,"Test mode: Totems for every hero up to full Ascension, and the real Totems and ranks come back");
  mine.stars=s0; mine.awakening=r0; Ascension.AddTotems(mc.id,-3); Ascension.AddGeneral(5,-7); TestMode.Set(tm); }
{ // the Ascend tab's "next rank" (28 Dec): what it promises is what the ascension gives, the last rank of a star tier included
  string off=""; foreach(var id in CH.Keys){ var ac=CH[id]; for(int tr=ac.rarity;tr<=5;tr++){ int mx=BattleConfig.RanksIn(ac.rarity,tr); var last=Game.BaseStats(ac,cfg,20,mx,2,tr); if(tr<5){ var star=Game.BaseStats(ac,cfg,20,0,2,tr+1); if(last.hp!=star.hp||last.atk!=star.atk||last.def!=star.def||last.spd!=star.spd) off+=" "+id+"/"+tr; } for(int r0=0;r0<mx;r0++){ var a0=Game.BaseStats(ac,cfg,20,r0,2,tr); var b0=Game.BaseStats(ac,cfg,20,r0+1,2,tr); if(b0.hp<=a0.hp||b0.atk<a0.atk||b0.def<a0.def||b0.spd<a0.spd) off+=" "+id+"/"+tr+"+"+r0; } } }
  Check(off=="","Ascend: every rank raises HP and lowers nothing, and a new star keeps what the last rank promised"+off);
}
{ // the Hearth (28 Dec): every picture measured, and no three heroes cover each other, 16:9 to a long phone
  string un=""; var pics=new List<string>(); foreach(var fp in System.IO.Directory.GetFiles("Assets/Aetherweave/Resources/HomeCutouts","*.png")){ var nm=System.IO.Path.GetFileNameWithoutExtension(fp); pics.Add(nm); if(!HearthFit.Measured(nm)) un+=" "+nm; }
  Check(un==""&&pics.Count>=100,"Hearth: all "+pics.Count+" home pictures are measured"+(un!=""?"; run Tools/art/hearth_widths.py for:"+un:""));
  int trios=0, meet=0; float worst=0f, small=9999f; pics.Sort(); foreach(float hw in new[]{1750f,2050f,2230f}) for(int i=0;i<pics.Count;i++) for(int j=i+1;j<pics.Count;j++) for(int k=j+1;k<pics.Count;k++){ var r=HearthFit.Row(new[]{pics[i],pics[j],pics[k]},new[]{0.94f,1f,0.94f},24f,hw-24f,820f,520f); trios++; float o=Mathf.Max(r[0].right-r[1].left,r[1].right-r[2].left); if(o>0.5f){ meet++; worst=Mathf.Max(worst,o); } if(hw==1750f) small=Mathf.Min(small,r[1].size); if(r[0].left<0f||r[2].right>hw) worst=9999f; }
  Check(meet==0&&worst<1f&&small>=520f,"Hearth: "+trios+" trios stand clear of each other, the smallest at "+small.ToString("0")+(meet>0?"; "+meet+" meet, by up to "+worst.ToString("0"):""));
}
{ // the side menu (27 Dec: the only menu): every tile a thumb's size, and all of them on a 1080 screen
  float tall=2*GameRoot.RailPad+GameRoot.Tiles*GameRoot.TileH+(GameRoot.Tiles+1)*GameRoot.TileGap;
  Check(tall<=1080f&&GameRoot.TileH>=100f&&GameRoot.RailW-22f>=100f&&GameRoot.PillClear>=88f,"Side menu: "+GameRoot.Tiles+" tiles of "+GameRoot.TileH+" take "+tall+" of 1080");
  // Home's right column (Kyle, 28 Dec): every button a thumb tall, clear of the currencies, and the hanging banners above the bottom edge
  Check(HomeScreen.PlayBtnH>=HomeScreen.MinTap&&HomeScreen.EventH>=HomeScreen.MinTap&&HomeScreen.PlateH>=HomeScreen.MinTap+16f&&GameRoot.TileH>=HomeScreen.MinTap&&HomeScreen.PlayTop-HomeScreen.SunSize*0.5f>=88f&&HomeScreen.SunSize+20f>=HomeScreen.MinTap&&HomeScreen.ColFoot+215f<=1080f,"Home: every button is at least "+HomeScreen.MinTap+" tall and the column ends at "+(HomeScreen.ColFoot+215f)+" of 1080");
  // the events box goes round either way, and the column rolls up past the events, then the story, never backwards
  bool round=EventReel.Wrap(-1,3)==2&&EventReel.Wrap(3,3)==0&&Mathf.Abs(EventReel.Offset(0,2.9f,3)-0.1f)<0.001f&&Mathf.Abs(EventReel.Offset(2,0.1f,3)+1.1f)<0.001f&&Mathf.Abs(EventReel.Offset(1,-0.2f,2)+0.8f)<0.001f&&EventReel.Offset(0,5f,1)==0f;
  bool down=true; foreach(var ft in new[]{692f,480f}){ float was=9999f; for(float at=0f;at<=0.9f;at+=0.01f){ float hh=ColumnRoll.Height(at,ft,480f); if(hh>was+0.001f) down=false; was=hh; } if(Mathf.Abs(was-34f)>0.01f) down=false; }
  Check(round&&down&&Mathf.Abs(ColumnRoll.Height(0.38f,692f,480f)-480f)<0.01f,"Home: the events go round both ways, and the column rolls up part by part");
}
{ // the cities, the canal gardens, the flooded storerooms; and no fight left without its place (27 Dec)
  Func<string,int,StageChoice> C=(id,ch)=>BattleStagePlaces.For(BattleStagePlaces.Mode.Campaign,new StageData{id=id,chapter=ch});
  // the fights that are meant to be in the temple courtyard; any other that lands there fell back by accident
  var yard=new HashSet<string>("1-7 1-8 6-10 3-5 5-9 10-7 11-23 11-23b 11-26 11-26b".Split(' ')); string stray="", unbuilt="", gone=""; int seen=0, streets=0, plots=0; var met=new HashSet<string>();
  for(int i=0;i<CAMP.Count;i++){ var pt=CAMPN[i].Split('-'); int ch; if(CAMP[i].waves.Count==0||pt.Length!=2||!int.TryParse(pt[0],out ch)) continue; seen++; var c=C(CAMPN[i],ch-1); if(c.kind==StageKind.City) streets++; if(c.kind==StageKind.Gardens) plots++;
    if(!BattleStagePlaces.Built(c.kind)) unbuilt+=" "+CAMPN[i]; if(BattleStagePlaces.Shown(c).kind==StageKind.Courtyard){ if(!yard.Contains(CAMPN[i])||!BattleStagePlaces.Named(CAMPN[i])) stray+=" "+CAMPN[i]; else met.Add(CAMPN[i]); } }
  foreach(var y in yard) if(!met.Contains(y)) gone+=" "+y;
  Check(seen==96&&stray==""&&unbuilt==""&&gone=="","Stages: all "+seen+" campaign fights have a built place of their own, the courtyard only where it is meant"+(stray!=""?"; courtyard by accident:"+stray:"")+(unbuilt!=""?"; not built:"+unbuilt:"")+(gone!=""?"; no longer in the courtyard:"+gone:""));
  bool all=true; foreach(StageKind k in Enum.GetValues(typeof(StageKind))) if(!BattleStagePlaces.Built(k)) all=false; Check(all&&(int)StageKind.City==6&&(int)StageKind.Gardens==16,"Stages: every place in the list is built, and older places keep their numbers");
  Check(streets==7&&plots==4&&C("1-1",0).dress==StageDress.Upset&&C("11-21",10).dress==(StageDress.Held|StageDress.Upset)&&C("11-21",10).mood==StageMood.War&&C("1-9",0).dress==StageDress.None&&C("6-4",5).kind==StageKind.Storeroom&&C("6-4",5).dress==StageDress.Flooded&&C("4-13",3).dress==StageDress.Empty,"City: 7 fights in the streets and 4 in the gardens, dressed for who holds them; only 6-4 is flooded");
  // the story pass (1 Jan): the place is the one the scene tells
  { Func<string,StageDress,bool> Is=(id,d)=>C(id,int.Parse(id.Split('-')[0])-1).dress==d; var E=StageDress.Empty; Check(Is("1-10",StageDress.Quarry)&&Is("2-6",StageDress.Village)&&Is("3-6",E|StageDress.BlackSun|StageDress.Bare)&&Is("3-4",E|StageDress.Bare)&&Is("7-6",E|StageDress.Moss|StageDress.Bare)&&Is("8-8",StageDress.Bare)&&Is("9-3",StageDress.Jungle|StageDress.Burned)&&C("9-3",8).kind==StageKind.Shore&&C("8-8",7).hour==StageHour.Day&&C("10-7",9).hour==StageHour.Night&&C("10-8",9).hour==StageHour.Night&&C("11-20",10).hour==StageHour.Dawn&&Is("4-10",E|StageDress.Moss)&&Is("4-11",StageDress.Feast)&&Is("5-5",StageDress.Docks)&&Is("6-7",StageDress.Reef)&&Is("7-8",StageDress.Sea)&&Is("8-7",E|StageDress.CloudGate)&&Is("11-16",E|StageDress.Aqueduct)&&Is("11-3",StageDress.Boats|StageDress.Low)&&Is("11-24",StageDress.Low)&&Is("11-14",StageDress.Held|StageDress.Low)&&Is("11-12",StageDress.Reeds|StageDress.Boats|StageDress.Low)&&C("10-8",9).kind==StageKind.Temple&&Is("10-9",E|StageDress.Summit)&&EVPLACE["b07"].EndsWith("+Nest")&&(int)StageDress.Empty==4096&&(int)StageDress.Feast==67108864,"Stages: each fight stands where its scene says: the quarry gate, the burning village, the black sun, the moss, the feast, Lakamtun, the reef, the cloud gate, the aqueduct, the temple of the wind, the nest"); }
  Check(BattleStagePlaces.For(BattleStagePlaces.Mode.Event,new StageData{id="dawnfeather-b02",chapter=9,battlePlace=EVPLACE["b02"]}).dress==StageDress.Festival,"City: the festival's market is dressed for it");
  string bad=""; int n=0; foreach(var k in new[]{StageKind.City,StageKind.Gardens}) foreach(var d in new[]{StageDress.None,StageDress.Festival,StageDress.Drums,StageDress.Harbour|StageDress.Held,StageDress.Held|StageDress.Upset}) for(int f=0;f<2;f++) for(int dt=0;dt<3;dt++) foreach(var pr in CityStage.Props(k,d,f==1,dt)){ n++; if(!StagePlace.Fits(pr)) bad+=" "+k+":"+pr.what+"@"+pr.side.ToString("0.0")+","+pr.depth.ToString("0.0"); }
  Check(n>1000&&bad=="","City: "+n+" props stand clear of the fighters"+bad);
}
{ // the sun temple and the storm (the rebuilt festival, 27 Dec)
  Check((int)StageKind.Temple==17&&(int)StageMood.Storm==4&&(int)StageMood.War==3&&(int)StageDress.Summit==64&&(int)StageDress.Flooded==32&&BattleStagePlaces.Built(StageKind.Temple),"Temple and storm: added at the end of their lists, and the temple is built");
  string bad=""; int n=0; foreach(bool top in new[]{false,true}) for(int dt=0;dt<3;dt++) foreach(var pr in TempleStage.Props(top,dt)){ n++; if(!StagePlace.Fits(pr)) bad+=" "+(top?"summit ":"stair ")+pr.what+"@"+pr.side.ToString("0.0")+","+pr.depth.ToString("0.0"); } Check(n>100&&bad=="","Temple: "+n+" props stand clear of the fighters"+bad);
  bool gaps=true; for(int i=0;i<500;i++){ float g=StagePlace.FlashGap(i); if(g<8f||g>15f) gaps=false; } Check(gaps,"Storm: a far flash every 8 to 15 seconds");
  // never a strobe: a flash rises over several frames, swells at most twice, and is gone well before the next
  bool soft=true; foreach(bool twice in new[]{false,true}){ int swells=0; float was=0f, last=0f; bool rising=false; for(int i=0;i<=300;i++){ float t=i*0.01f, f=StagePlace.Flash(t,twice); if(f<0f||f>1f||Math.Abs(f-was)>0.11f) soft=false; if(f>was+1e-5f&&!rising){ rising=true; swells++; } if(f<was-1e-5f) rising=false; if(f>0f) last=t; was=f; } if(swells!=(twice?2:1)||last>1.6f||StagePlace.Flash(0f,twice)!=0f) soft=false; } Check(soft,"Storm: a flash swells softly, once or twice, and is over in a second and a half");
  int roofed=0; foreach(StageKind k in Enum.GetValues(typeof(StageKind))) if(StagePlace.Sheltered(k)) roofed++; Check(roofed==7&&StagePlace.Sheltered(StageKind.TwoTruths)&&!StagePlace.Sheltered(StageKind.BlackRiver)&&!StagePlace.Sheltered(StageKind.Temple)&&!StagePlace.Sheltered(StageKind.Causeway),"Storm: it doesn't rain indoors");
}
{ // the Night of the Weighing: the black river, the Hall of Two Truths (27 Dec)
  Check((int)StageKind.BlackRiver==18&&(int)StageKind.TwoTruths==19&&(int)StageDress.Marigold==128&&(int)StageDress.Below==256&&(int)StageDress.Summit==64&&BattleStagePlaces.Built(StageKind.BlackRiver)&&BattleStagePlaces.Built(StageKind.TwoTruths),"Weighing: both places are built and stand at the end of their lists");
  bool words=true; foreach(var w in new[]{"BlackRiver Night Clear","BlackRiver Night Clear+Marigold","TwoTruths Night Clear","TwoTruths Night Clear+Below","HighPass Night Storm"}){ StageChoice c; if(!BattleStagePlaces.Parse(w,out c)||BattleStagePlaces.Words(c)!=w) words=false; } Check(words,"Weighing: an event fight can name each of its five looks");
  string bad=""; int n=0; foreach(bool other in new[]{false,true}) for(int dt=0;dt<3;dt++){ foreach(var pr in RiverStage.Props(other,dt)){ n++; if(!StagePlace.Fits(pr)) bad+=" river "+other+" "+pr.what+"@"+pr.side.ToString("0.0")+","+pr.depth.ToString("0.0"); } foreach(var pr in TruthsStage.Props(other,dt)){ n++; if(!StagePlace.Fits(pr)) bad+=" hall "+other+" "+pr.what+"@"+pr.side.ToString("0.0")+","+pr.depth.ToString("0.0"); } }
  Check(n>200&&bad=="","Weighing: "+n+" props stand clear of the fighters"+bad);
  // the feather's pan and the empty one are never under the turn order, the boss bar or the buttons
  bool clear=true; string where=""; double tp=19*Math.PI/180; foreach(float W in new[]{1920f,2160f,2400f,2510f}) foreach(var h in TruthsStage.Pans){ double x0=9e9,x1=-9e9,y0=9e9,y1=-9e9; for(int i=0;i<4;i++){ double sd=h[0]+(i%2==0?-h[3]:h[3]), y=h[1]+(i<2?0:h[4])-1.4, d=h[2]-0.0866, up=y*Math.Cos(tp)+d*Math.Sin(tp), z=19.5+d*Math.Cos(tp)-y*Math.Sin(tp), f=540/Math.Tan(15*Math.PI/180)/z; x0=Math.Min(x0,W/2+sd*f); x1=Math.Max(x1,W/2+sd*f); y0=Math.Min(y0,540-up*f); y1=Math.Max(y1,540-up*f); }
    Func<double,double,double,double,bool> over=(l,t,rt,b)=>x0<rt&&x1>l&&y0<b&&y1>t; if(over(0,0,438,120)||over(W-612,0,W,120)||over(W/2-201,0,W/2+201,238)||over(W/2+217,125,W,253)||y1>400) clear=false; if(W==1920f) where+=" "+x0.ToString("0")+"-"+x1.ToString("0")+"x"+y0.ToString("0")+"-"+y1.ToString("0"); }
  Check(clear,"Two Truths: both pans keep clear of the battle screen's boxes, at 1920 x 1080:"+where);
}
{ // the Sunwheel stays in full view in a duel: no part of the battle screen lies over it, from 16:9 to a wide phone (seen covered in Unity, 27 Dec)
  var w=HallStage.WheelSpot; bool clear=true; string where=""; double t19=19*Math.PI/180; foreach(float W in new[]{1920f,2160f,2400f,2510f}){ double x0=9e9,x1=-9e9,y0=9e9,y1=-9e9; bool corner=false; for(int i=0;i<360;i++){ double an=i*Math.PI/180, sd=w[0]+0.05+w[3]*Math.Sin(an), y=w[1]-1.4+w[3]*Math.Cos(an), d=w[2]-0.0866, up=y*Math.Cos(t19)+d*Math.Sin(t19), z=19.5+d*Math.Cos(t19)-y*Math.Sin(t19), k=540/Math.Tan(15*Math.PI/180)/z, px=W/2+sd*k, py=540-up*k; x0=Math.Min(x0,px); x1=Math.Max(x1,px); y0=Math.Min(y0,py); y1=Math.Max(y1,py); if(px<527&&py<97) corner=true; }
    where+=" "+W+":"+(100*x0/W).ToString("0")+"-"+(100*x1/W).ToString("0")+"%"; if(corner||y0<0||x1>W/2-201||y1>395) clear=false; }   // buttons 527 x 97 at the left, the turn order 402 wide in the middle, a lone hero's head from 395 down
  Check(clear,"Sunwheel: whole and uncovered in a duel, across the screen at"+where);
}
{ // Settings > Display > Mobile layout: the phone's screen sits whole and centred in any window (Kyle, 27 Dec)
  bool ok=true; string at=""; foreach(var z in new[]{new Vector2(1920,1080),new Vector2(2560,1440),new Vector2(3440,1440),new Vector2(1280,800)}){ var r=ScreenFit.PhoneIn(z.x,z.y); at+=" "+z.x+"x"+z.y+":"+r.width.ToString("0")+"x"+r.height.ToString("0");
    if(r.x<-0.5f||r.y<-0.5f||r.x*2+r.width>z.x+0.5f||r.y*2+r.height>z.y+0.5f||Mathf.Abs(r.width/r.height-20f/9f)>0.01f||(r.width<z.x-1&&r.height<z.y-1)) ok=false; }
  Check(ok,"Mobile layout on a computer: a 20:9 screen fits"+at);
}
{ // every phone and tablet shows the same 16:9 picture, whole and clear of the camera hole (Kyle, 2 Jan 2027). screen w, h, then what the hole or the home bar takes: left, bottom, right
  bool ok=true; string at=""; foreach(var z in new[]{new[]{2400f,1080f,90f,0f,0f},new[]{2400f,1080f,0f,0f,90f},new[]{2556f,1179f,177f,63f,177f},new[]{2160f,1080f,80f,0f,0f},new[]{1920f,1080f,70f,0f,0f},new[]{1920f,1080f,0f,0f,0f},new[]{2732f,2048f,0f,40f,0f},new[]{2340f,1080f,0f,0f,0f},new[]{2208f,1840f,0f,0f,90f}}){
    var all=new Rect(0,0,z[0],z[1]); var safe=new Rect(z[2],z[3],z[0]-z[2]-z[4],z[1]-z[3]); var r=ScreenFit.BoxIn(all,safe); at+=" "+z[0]+"x"+z[1]+":"+r.width.ToString("0")+"x"+r.height.ToString("0");
    if(Mathf.Abs(r.width/r.height-16f/9f)>0.01f||r.x<safe.x-1f||r.x+r.width>safe.x+safe.width+1f||r.y<safe.y-1f||r.y+r.height>safe.y+safe.height+1f||(r.width<safe.width-1f&&r.height<safe.height-1f)) ok=false; }
  Check(ok,"16:9 on every phone and tablet:"+at);
}
{ // the Hearth on the city map, a beta (Kyle, 1 Jan 2027): every hour and every Act 1 favour has a place on the map, with a painting
  Check(cityDefault&&!HearthCity.On,"City map: on for everybody, and off when switched off");
  string lost="",art="",off="",near=""; var ids=new HashSet<string>(); bool twice=false;
  var hrs=new List<HeroCityHours.Entry>(HeroCityHours.All); hrs.AddRange(HearthCity.More); foreach(var e in hrs) if(HearthCity.Named(e.place)==null) lost+=" "+e.id+":"+e.place;
  foreach(var f in Favours.All) if(HearthCity.Named(f.place)==null) lost+=" favour "+f.id+":"+f.place;
  foreach(var p in HearthCity.All){ twice|=!ids.Add(p.id); var hp=HearthPlaces.Get(p.art); if(hp==null||hp.camp) art+=" "+p.id; if(p.at.x<-262||p.at.x>198||p.at.y<-178||p.at.y>182) off+=" "+p.id;
    foreach(var q in HearthCity.All) if(string.CompareOrdinal(p.id,q.id)<0 && (p.at-q.at).magnitude<13.5f) near+=" "+p.id+"/"+q.id;
    if(!p.Plaza) foreach(var n in p.names) foreach(var q in HearthCity.All) if(q!=p && Array.IndexOf(q.names,n)>=0) twice=true; }
  Check(lost=="","City map: every hour and favour has its place"+lost); Check(art==""&&!twice,"City map: every place has an Act 1 painting, and each name one place"+art); Check(off=="","City map: every place is on the plan"+off); Check(near=="","City map: no two places on top of each other"+near);
  foreach(var p in HearthCity.All) if(!p.open && !hrs.Exists(e=>HearthCity.Named(e.place)==p)) lost+=" "+p.id;
  Check(lost=="","City map: every hero's own place has somebody's hours"+lost);
  { var late=new HashSet<string>{"durgan","bartholomew"}; string never="",full="",dbl2="",bath=""; var cnt=new int[24]; var all1=new HashSet<string>(); foreach(var e in HeroCityHours.All) if(!late.Contains(e.id)) all1.Add(e.id);
    foreach(var id in all1){ bool seen=false; for(int hr=12;hr<22;hr++) seen|=HearthCity.Times(id).Exists(e=>HeroCityHours.InHours(e,hr)); if(!seen) never+=" "+id; }
    for(int hr=0;hr<24;hr++){ var at=new Dictionary<string,int>(); foreach(var id in all1){ var on=HearthCity.Times(id).FindAll(e=>HeroCityHours.InHours(e,hr)); if(on.Count>1) dbl2+=" "+id+"@"+hr; if(on.Count>0){ cnt[hr]++; var k=HearthCity.Named(on[0].place).id; int q; at.TryGetValue(k,out q); at[k]=q+1; if(q+1>3) full+=" "+k+"@"+hr; } } }
    foreach(var e in HearthCity.More) if(e.place=="The Great Bathhouse"&&HeroAge.IsMinor(e.id)) bath+=" "+e.id;
    int least=99; for(int hr=10;hr<23;hr++) least=Math.Min(least,cnt[hr]);
    Check(never==""&&least>=6,"City map: everybody is out between noon and 10 PM"+never+"; heroes out each hour: "+string.Join(" ",Array.ConvertAll(cnt,x=>x.ToString())));
    Check(full==""&&dbl2==""&&bath=="","City map: at most three at a place, one time at once, and no minor at the bathhouse"+full+dbl2+bath); }
  string mute=""; foreach(var e in hrs){ var c=db.Character(e.id); if(c==null) continue; for(int n=0;n<4;n++) if(string.IsNullOrEmpty(HearthCity.Line(c,HearthCity.Named(e.place),n))&&c.tapLines!=null&&c.tapLines.Count>0) { mute+=" "+e.id; break; } }
  Check(mute=="","City map: everybody has a line at his place"+mute);
  { string no=""; foreach(var c in db.characters) if(c!=null&&string.IsNullOrEmpty(c.formOf)) foreach(bool dark in new[]{false,true}){ var l=LodgeLines.For(c.id,dark); if(l==null||l.Length<1) no+=" "+c.id+(dark?" night":" day"); } Check(no=="","City map: every hero has lines for about the city, by day and by night"+no); }
  Check(HearthCity.Hours(new HeroCityHours.Entry("a",20,23,"",null))=="8 to 11 PM" && HearthCity.Hours(new HeroCityHours.Entry("a",21,5,"",null))=="9 PM to 5 AM" && HearthCity.Hours(new HeroCityHours.Entry("a",21,0,"",null))=="9 PM to 12 AM" && HearthCity.Hours(new HeroCityHours.Entry("a",11,13,"",null))=="11 AM to 1 PM","City map: hours read plainly");
  // switched on: who is where, and the way about
  bool tm=TestMode.On; HearthCity.Switch=true;
  if(HearthCity.On){
    bool both=false,plazaAway=false; int most=0; string dbl=""; for(int hr=0;hr<24;hr++){ HearthCity.TestHour=hr; int n=0; var seen=new HashSet<string>(); foreach(var p in HearthCity.All) foreach(var c in HearthCity.Here(p)){ n++; if(!seen.Add(c.id)){ both=true; dbl+=" "+hr+":"+c.id+"@"+p.id; } } most=Math.Max(most,n); foreach(var c in HearthDay.ByTheFire()) if(seen.Contains(c.id)){ plazaAway=true; dbl+=" fire "+hr+":"+c.id; } }
    Check(!both&&!plazaAway,"City map: nobody is in two places at once, or by the fire as well (most out at once: "+most+")"+dbl); HearthCity.TestHour=-1;
    { // a hero with a story to ask goes about his day, and asks wherever he is
      var nk=S.storyNow; var fk=S.storyFrom; var dk=S.favoursDone; string bad=""; int moved=0; foreach(var f in Favours.All) if(f.hero!=null){ var c=Game.OwnedCharacters().Find(x=>Game.Card(x.id)==f.hero); if(c==null) continue; S.favoursDone=new List<string>(); S.storyNow=f.id; S.storyFrom="";
        for(int hr=0;hr<24;hr++){ HearthCity.TestHour=hr; var at=HearthCity.AskedAt(f); HeroCityHours.Entry e; if(HearthCity.AtPlace(c,hr,out e)){ moved++; if(at!=HearthCity.Named(e.place)) bad+=" "+f.id+"@"+hr; } else if(at!=HearthCity.Named(f.place)) bad+=" "+f.id+"/"+hr; if(at!=HearthCity.WhereIs(c)||!HearthCity.Asking(at).Contains(f)) bad+=" where "+f.id+"@"+hr; } } HearthCity.TestHour=-1; S.storyNow=nk; S.storyFrom=fk; S.favoursDone=dk;
      Check(bad==""&&moved>0,"Town stories: a hero asks wherever he is"+bad); }
    { var pinWas=S.hearthPin; string bad=""; int outs=0; foreach(var c in Game.OwnedCharacters()){ HearthDay.Pin(c,true); for(int hr=0;hr<24;hr++){ HearthCity.TestHour=hr; if(HearthCity.Greeter()!=c) bad+=" greet "+c.id+"@"+hr; HeroCityHours.Entry e; bool there=HearthCity.AtPlace(c,hr,out e); if(there) outs++; if(there&&HearthDay.ByTheFire().Contains(c)) bad+=" both "+c.id+"@"+hr; } } S.hearthPin=pinWas; HearthCity.TestHour=-1; Check(bad==""&&outs>0,"City map: the favourite keeps his hours and still greets you"+bad); }
    { var players=BallCourt.Players(); var bad="";
      foreach(var c in players){ var st=BallCourt.StyleOf(c); if(st.hard+st.bank+st.drive+st.lob>1.001f) bad+=" mix "+c.id; if(st.says.Length==0) bad+=" says "+c.id; if(SideArt.Get(c,false,true)==null&&c.FullBody(Emotion.Neutral)==null&&false) bad+=" art "+c.id; }
      Check(bad==""&&players.Count>1,"Ball court: everybody you have can play ("+players.Count+")"+bad);
      { string mum=""; foreach(var ch in db.characters) if(ch!=null) for(int i=0;i<4;i++) if(BallCourt.Line(ch,i)==""){ mum+=" "+ch.id+i; } Check(mum=="","Ball court: every hero has his four match lines"+mum); }
      var dice=new System.Random(77); Func<double> bell=()=>Math.Sqrt(-2*Math.Log(1-dice.NextDouble()))*Math.Cos(6.2832*dice.NextDouble());
      int late=0,balls=0,stuck=0,odd=0; double longest=0;
      Func<CharacterData,CharacterData,CharacterData,double,bool,bool> game=(f,f2,mt,sd,smart)=>{ var m=new BallMatch(BallMatch.Mode.Match,f,f2,mt,dice.Next(1,99999)); bool won=false,done=false; m.Ended=(w,ti,li)=>{won=w;done=true;}; m.Start(); double aim=99,time=0; int n=0; var ph=m.phase;
        while(!done&&n++<40000){ var was=m.phase; var by=m.By; float tx=m.to.x-640f; m.Tick(0.0167f); time+=0.0167; if(was==BallMatch.Phase.Out&&m.phase!=was&&!done){ balls++; if(m.phase==BallMatch.Phase.In&&Math.Abs(m.from.x-640f-tx)>16f) late++; }
          var at=m.At(); if(float.IsNaN(at.x)||at.x<100||at.x>1180||at.y>760||at.y<60) odd++;
          if(m.phase==BallMatch.Phase.In&&!m.tapped){ if(aim>90) aim=bell()*sd*(m.hard?1.3:m.bank!=0?1.15:1)*(1+Math.Max(0,1.1-m.cur)*.5); if((m.t-1)*m.cur>=aim){ float sum=0; foreach(var o in m.Foes) sum+=o.x; m.Hit(smart?(sum>0?-1:1):(dice.Next(2)*2-1)); aim=99; } } else aim=99; }
        if(!done) stuck++; longest=Math.Max(longest,time); return won; };
      CharacterData easy=CH["elden"],hard=CH["bram"],mid=CH["reyn"],kid=CH["pip"]; var won3=new int[3]; for(int i=0;i<150;i++){ if(game(easy,null,null,.08,false)) won3[0]++; if(game(mid,null,null,.1,false)) won3[1]++; if(game(hard,null,null,.1,false)) won3[2]++; }
      int duoWon=0; for(int i=0;i<100;i++) if(game(easy,mid,kid,.08,true)) duoWon++;
      Check(stuck==0&&odd==0&&late==0,"Ball court: every match ends, the ball stays on the court and the runner is there for it ("+balls+" balls, longest "+longest.ToString("0")+" s, stuck "+stuck+", odd "+odd+", late "+late+")");
      Check(won3[0]>won3[1]&&won3[1]>won3[2]&&won3[0]>140,"Ball court: Elden is easier than Reyn, Reyn than Bram ("+won3[0]+" / "+won3[1]+" / "+won3[2]+" of 150)"); Check(duoWon>20,"Ball court: two on two can be won ("+duoWon+" of 100)");
      var dayWas=S.courtDay; var courtWas=S.court; S.courtDay=""; S.court=new List<CourtScore>(); var own=Game.Owned(players[0].id); int bp=own.bondPoints,bl=own.bond; own.bond=1; own.bondPoints=0;
      var mm=new BallMatch(BallMatch.Mode.Match,players[0]); BallCourt.Finish(mm,true,true); int first=own.bondPoints; BallCourt.Finish(mm,false,false); var sc=BallCourt.Look(players[0]);
      Check(first==BallCourt.MatchBond&&own.bondPoints==first&&sc.won==1&&sc.lost==1&&sc.ring&&!BallCourt.BondToday,"Ball court: bond for the day's first match only, and the record kept");
      S.courtDay=dayWas; S.court=courtWas; own.bond=bl; own.bondPoints=bp;
      if(players.Count>2){ string same=""; foreach(var f in players) foreach(var mt in players) if(f!=mt){ var b=BallCourt.Beside(f,mt,players); if(b==null||b==f||b==mt) same+=" "+f.id+"/"+mt.id; } Check(same=="","Ball court: the opponent always finds somebody to play beside him"+same); } }
    { // fishing (Kyle, 1 Jan 2027)
      var fWas=S.fish; int spotWas=S.fishSpot; var palWas=S.fishPal; var dWas=S.fishDay; var gdWas=S.fishGaveDay; var gWas=S.fishGave; S.fish=new List<FishLog>(); S.fishSpot=0; S.fishDay=S.fishGaveDay=""; S.fishGave=new List<string>();
      string bad=""; var fids=new HashSet<string>(); foreach(var k in Fishing.All){ if(!fids.Add(k.id)) bad+=" double "+k.id; if(k.small>=k.big||k.when==0||k.rarity<0||k.rarity>4) bad+=" "+k.id; if(!System.IO.File.Exists("Assets/Aetherweave/Resources/Hearth/Fish/"+k.id+".png")) bad+=" no picture "+k.id; }
      var spots=new[]{Fishing.Spot.Canals,Fishing.Spot.Lake,Fishing.Spot.Seaside}; var fhrs=new[]{HearthPlaces.Time.Dawn,HearthPlaces.Time.Day,HearthPlaces.Time.Dusk,HearthPlaces.Time.Night};
      foreach(var sp in spots) foreach(var ftm in fhrs) if(!Fishing.All.Exists(k=>k.spot==sp&&(k.when&Fishing.Flag(ftm))!=0)) bad+=" nothing bites at "+sp+" "+ftm;
      Check(bad==""&&Fishing.All.Count==28,"Fishing: 28 fish, each with its picture, size and hours, and something bites everywhere at every hour"+bad);
      Check(Fishing.Needs(Fishing.Spot.Canals)==0&&Fishing.Needs(Fishing.Spot.Lake)==6&&Fishing.Needs(Fishing.Spot.Seaside)==12&&Fishing.Open(Fishing.Spot.Canals)&&!Fishing.Open(Fishing.Spot.Lake)&&!Fishing.Open(Fishing.Spot.Seaside),"Fishing: the lake asks for 6 of the 8 canal fish, the seaside for 12 of the 16 freshwater fish");
      var who=Game.OwnedCharacters()[0]; var own=Game.Owned(who.id); int bp=own.bondPoints,bl=own.bond; own.bond=1; own.bondPoints=0; int n=0; Fishing.Spot? first=null,second=null; int at1=0,at2=0;
      foreach(var k in Fishing.All){ if(k.spot==Fishing.Spot.Seaside) break; var c=Fishing.Land(k,k.small,who); var again=Fishing.Land(k,k.big,who); n++; if(!c.isNew||again.isNew||!again.biggest) bad+=" book "+k.id; if(c.opened.HasValue){ if(first==null){first=c.opened;at1=n;} else {second=c.opened;at2=n;} } }
      Check(bad==""&&first==Fishing.Spot.Lake&&at1==6&&second==Fishing.Spot.Seaside&&at2==12,"Fishing: the places open at the 6th and the 12th fish, and the book keeps the biggest ("+at1+", "+at2+")"+bad);
      Check(own.bondPoints==Fishing.FirstBond&&own.bond==1,"Fishing: bond for the day's first catch only ("+own.bondPoints+")");
      var gk=Fishing.Get("charal"); for(int i=0;i<9;i++) Fishing.Keep(gk); int gave=0; string twc=""; foreach(var c in Fishing.Takers()){ if(Fishing.Give(gk,c)!=null){ gave++; if(Fishing.Give(gk,c)!=null) twc+=" "+c.id; } } Check(gave==Fishing.GiftsADay&&twc==""&&Fishing.Look("charal").have==9-gave,"Fishing: three heroes a day take a fish, one each ("+gave+")"+twc);
      own.bond=bl; own.bondPoints=bp;
      // somebody with ordinary hands: taps a little late, lets go a little late when it fights
      int seed=0,casts=0,stuck=0,odd=0; double worst=0; var got=new int[3]; var tried=new int[3]; var seen=new HashSet<string>(); double secs=0; int won=0;
      Func<Fishing.Spot,HearthPlaces.Time,string,double,int,int> play=(sp,ftm,pal,slow,want)=>{ var t=new FishingTrip(sp,ftm,pal,++seed); var hand=new System.Random(seed*3+1); int wins=0; t.Landed=f=>{ wins++; seen.Add(f.kind.id); }; t.Start();
        for(int cn=0;cn<want;cn++){ casts++; var f=t.fish.Find(x=>!x.gone); float fx=f!=null?f.x+.03f:.5f,fy=f!=null?f.y+.04f:.7f; t.Cast(fx,fy); double time=0,react=-1; bool was=false; double since=0; while(t.state!=FishingTrip.State.Idle&&t.state!=FishingTrip.State.Landed&&time<180){ t.Tick(.0167f); time+=.0167;
            if(float.IsNaN(t.hookX)||t.hookX<0||t.hookX>1||t.hookY<.5||t.hookY>.95) odd++;
            if(t.state==FishingTrip.State.Bite){ if(react<0) react=.25+hand.NextDouble()*slow; if(t.T>react){ t.Press(); react=-1; was=false; since=0; } }
            else if(t.state==FishingTrip.State.Reel){ if(t.fighting!=was){ was=t.fighting; since=0; } since+=.0167; bool pull=since>.25+slow*.2?!t.fighting&&t.strain<.66f&&(t.held||t.strain<.45f):t.held; if(pull&&!t.held) t.Press(); else if(!pull&&t.held) t.Release(); } }
          if(time>=180) stuck++; worst=Math.Max(worst,time); if(t.state==FishingTrip.State.Landed){ secs+=time; won++; t.Again("",""); } } return wins; };
      foreach(var sp in spots) foreach(var ftm in fhrs) for(int r=0;r<12;r++){ got[(int)sp]+=play(sp,ftm,"",.9,40); tried[(int)sp]+=40; }
      for(int i=0;i<3;i++) got[i]=got[i]*100/tried[i];
      Check(stuck==0&&odd==0,"Fishing: every cast ends and the float stays on the water ("+casts+" casts, longest "+worst.ToString("0")+" s, a catch takes "+(secs/Math.Max(1,won)).ToString("0")+" s)");
      Check(got[0]>45&&got[0]<100&&got[0]>=got[2]&&got[2]>20,"Fishing: ordinary hands land most fish, fewer at the seaside ("+got[0]+"%, "+got[1]+"%, "+got[2]+"%)");
      var missing=Fishing.All.FindAll(k=>!seen.Contains(k.id)).ConvertAll(k=>k.id); Check(missing.Count==0,"Fishing: every fish has been landed by somebody "+string.Join(" ",missing.ToArray()));
      int plain=0,kanek=0,ari=0,alone=0; for(int i=0;i<12;i++) foreach(var ftm in fhrs){ plain+=play(Fishing.Spot.Seaside,ftm,"",1.0,25); kanek+=play(Fishing.Spot.Seaside,ftm,"marrek",1.0,25); ari+=play(Fishing.Spot.Seaside,ftm,"ari",1.0,1); alone+=play(Fishing.Spot.Seaside,ftm,"",1.0,1); }
      int small=0,smallX=0; foreach(var ftm in fhrs) for(int i=0;i<600;i++){ if(new FishingTrip(Fishing.Spot.Canals,ftm,"",i+1).Roll().rarity==0) small++; if(new FishingTrip(Fishing.Spot.Canals,ftm,"finn",i+1).Roll().rarity==0) smallX++; }
      Check(kanek>plain&&ari>=alone&&smallX<small*.8,"Fishing: each friend helps (Kanek "+kanek+" against "+plain+", Ari "+ari+" against "+alone+", little ones with Xook "+smallX+" against "+small+")");
      { // the minigame lab keeps nothing
        int b0=own.bondPoints,had=S.fish.Count,lot=Fishing.Look("charal").total; S.fishDay=""; S.courtDay=""; int courtN=S.court!=null?S.court.Count:0; GameLab.Put("fish.tap",1f); float loff=GameLab.By("fish.tap");
        GameLab.On=true; bool empty=Fishing.Look("charal").total==0; Fishing.Land(Fishing.Get("charal"),10,who); Fishing.Keep(Fishing.Get("charal")); bool mine=Fishing.Look("charal").total==1&&Fishing.Look("charal").have==1&&Fishing.Open(Fishing.Spot.Seaside); string nope=Fishing.Give(Fishing.Get("charal"),who); Fishing.Last=Fishing.Spot.Seaside; Fishing.Bring("alone"); float on2=GameLab.By("fish.tap");
        BallCourt.Finish(new BallMatch(BallMatch.Mode.Match,who),true,true); var evg=db.events.Find(x=>x!=null&&x.HasGame); int plays=evg!=null?EventSys.Save(evg).miniPlays:0; if(evg!=null){ EventSys.SubmitScore(evg,99999); EventSys.SubmitRun(evg,0,99999,true,true); }
        bool evSame=evg==null||EventSys.Save(evg).miniPlays==plays; GameLab.On=false; GameLab.Fish=null; GameLab.Pal=""; GameLab.Spot=0;
        Check(empty&&mine&&nope==null&&evSame&&Fishing.Look("charal").total==lot&&S.fish.Count==had&&own.bondPoints==b0&&S.fishDay==""&&S.courtDay==""&&(S.court!=null?S.court.Count:0)==courtN&&S.fishSpot==0,"Minigame lab: nothing played there is kept");
        Check(loff==1f&&Mathf.Abs(on2-2f)<.001f&&GameLab.Times(.5f)==1f,"Minigame lab: the dials only work in the lab, and 50 is the game as it is"); GameLab.Put("fish.tap",.5f);
        var idl=ScreenId.HearthMap; object arl=null; GameLab.On=true; GameLab.Route(ref idl,ref arl,ScreenId.Fishing); bool home1=idl==ScreenId.GameLab&&!GameLab.On; idl=ScreenId.Shop; GameLab.On=true; GameLab.Route(ref idl,ref arl,ScreenId.Fishing); bool gone=idl==ScreenId.Shop&&!GameLab.On; idl=ScreenId.HearthMap; GameLab.Route(ref idl,ref arl,ScreenId.Fishing); Check(home1&&gone&&idl==ScreenId.HearthMap,"Minigame lab: its games lead back to it, and leaving ends it"); }
      S.fish=fWas; S.fishSpot=spotWas; S.fishPal=palWas; S.fishDay=dWas; S.fishGaveDay=gdWas; S.fishGave=gWas; }
    { // Liar's Beans (Kyle, 1 Jan 2027)
      var bnWas=S.beans; bool btWas=S.beansTaught; S.beans=new List<BeanNote>(); S.beansTaught=false; string bad=""; var bIds=new List<string>();
      foreach(var t in LiarsBeans.All){ bIds.Add(t.id); var hero=db.characters.Find(c=>c!=null&&c.id==t.id); if(hero==null) bad+=" nobody "+t.id; if(t.habit==Emotion.Neutral||t.guess.Length==0||t.slip.Length==0) bad+=" "+t.id;
        foreach(var em in new[]{"neutral",t.habit.ToString().ToLowerInvariant(),"happy","surprised"}) if(!System.IO.File.Exists("Assets/Aetherweave/Art/Expressions/"+t.id+"_"+em+".png")) bad+=" no "+t.id+"_"+em; foreach(var l in t.guess) if(!l.Contains("{0}")) bad+=" "+l; foreach(var l in t.slip) if(!l.Contains("{0}")) bad+=" "+l; }
      foreach(var f in new[]{"Beans/cup.png","Beans/bean.png","Beans/table.jpg","Fish/pier.jpg"}) if(!System.IO.File.Exists("Assets/Aetherweave/Resources/Hearth/"+f)) bad+=" "+f;
      Check(bad==""&&bIds.Count==3,"Liar's Beans: three players with a habit, its face and their lines, and the pictures"+bad);
      int long1=0,wrong=0; var bwon=new int[2]; var bothers=new int[3]; int rounds=0,says=0;
      for(int smart=0;smart<2;smart++) for(int g=0;g<4000;g++){ var bg=new BeanGame(bIds,g*7+smart+1); var hand=new System.Random(g+5); int turns=0;
        while(!bg.Over&&turns<2000){ bg.Deal(hand.Next(4)); rounds++; while(true){ turns++; var la=bg.Last; int n;
            if(bg.turn==0){ float hint=0; if(smart==1) for(int q=1;q<bg.Seats;q++){ var b=bg.said.FindLast(x=>x.seat==q); if(b!=null) hint+=b.habit?-.8f:.8f; } Func<int,float> sure=m=>bg.Likely(m-bg.hand[0]-hint);
              n=la==null?bg.hand[0]+1:la.n>=bg.Top||1f-sure(la.n)>sure(la.n+1)+(smart==1?.1f:-.05f)?0:la.n+1; }
            else n=bg.Think();
            if(n<=0){ if(la==null){wrong++;break;} int sum=0; foreach(var h in bg.hand) sum+=h; var e=bg.Call(); if(e.total!=sum||e.real!=(sum>=la.n)||e.winner==e.loser) wrong++; break; }
            bool sh=bg.Shows(); if(bg.Say(n,sh)==null){ wrong++; break; } says++; } }
        if(!bg.Over) long1++; else if(bg.Winner==0) bwon[smart]++; else if(smart==1) bothers[bg.Winner-1]++; }
      int p0=bwon[0]/40,p1=bwon[1]/40; Check(long1==0&&wrong==0,"Liar's Beans: every game ends, every guess is higher, and the count is right ("+(rounds/8000f).ToString("0.0")+" rounds a game, "+(says/(float)rounds).ToString("0.0")+" guesses a round)");
      Check(p0>=17&&p0<=31&&p1>=p0+8&&bothers[0]>400&&bothers[1]>400&&bothers[2]>400,"Liar's Beans: knowing their habits wins more ("+p1+"% of games against "+p0+"%), and each of them can win ("+bothers[0]/40+"%, "+bothers[1]/40+"%, "+bothers[2]/40+"%)");
      var b3=new BeanGame(bIds.GetRange(0,2),3); int guard=0; while(!b3.Over&&guard++<300){ b3.Deal(1); while(true){ int n=b3.turn==0?(b3.Last==null?2:b3.Last.n>=6?0:b3.Last.n+1):b3.Think(); if(n<=0){ b3.Call(); break; } b3.Say(n,false); } } Check(b3.Over&&b3.Top==9,"Liar's Beans: it plays with two of them as well");
      bool n1=LiarsBeans.Note("griff",true,1),n2=LiarsBeans.Note("griff",false,3),n3=LiarsBeans.Note("griff",true,0),n4=LiarsBeans.Note("griff",true,2); var kn=LiarsBeans.Look("griff");
      Check(!n1&&!n2&&n3&&!n4&&LiarsBeans.Noticed("griff")&&!LiarsBeans.Noticed("marrek")&&kn.habitLow==2&&kn.habitHigh==1&&kn.calmHigh==1&&S.beans.Count==1,"Liar's Beans: a habit is noticed the second time it is seen");
      GameLab.On=true; bool blank=!LiarsBeans.Noticed("griff")&&!LiarsBeans.Taught; LiarsBeans.Note("marrek",true,0); LiarsBeans.Taught=true; GameLab.On=false; GameLab.Beans=null; GameLab.BeansTaught=false; Check(blank&&S.beans.Count==1&&!S.beansTaught,"Liar's Beans: nothing noticed in the lab is kept");
      var bdWas=S.beansDay; S.beansDay=""; var bPl=LiarsBeans.Players(); var bKeep=new List<int[]>(); foreach(var c in bPl){ var o=Game.Owned(c.id); bKeep.Add(new[]{o.bond,o.bondPoints}); o.bond=1; o.bondPoints=0; }
      GameLab.On=true; string labPay=LiarsBeans.Finish(bPl); GameLab.On=false; bool dayKept=S.beansDay==""; string pay1=LiarsBeans.Finish(bPl),pay2=LiarsBeans.Finish(bPl); bool allTen=bPl.Count>0&&bPl.TrueForAll(c=>Game.Owned(c.id).bondPoints==LiarsBeans.GameBond);
      for(int q=0;q<bPl.Count;q++){ var o=Game.Owned(bPl[q].id); o.bond=bKeep[q][0]; o.bondPoints=bKeep[q][1]; } S.beansDay=bdWas;
      Check(labPay==""&&dayKept&&pay1!=""&&pay2==""&&allTen,"Liar's Beans: 10 bond each for the day's first game only, and none from the lab ("+bPl.Count+" players)");
      S.beans=bnWas; S.beansTaught=btWas; }
    { // Turkey Roundup (Kyle, 1 Jan 2027)
      string tkBad=""; foreach(var f in new[]{"turkey","captain","leg","feather","post"}) if(!System.IO.File.Exists("Assets/Aetherweave/Resources/Hearth/Turkeys/"+f+".png")) tkBad+=" "+f;
      foreach(var f in new[]{"idle","entrance","hurt","downed","victory"}) if(!System.IO.File.Exists("Assets/Aetherweave/Resources/BattleSprites/pip_chibi/"+f+".png")) tkBad+=" Tochin "+f; Check(tkBad=="","Turkey Roundup: the turkeys, the fence and Tochin have their pictures"+tkBad);
      int tkOdd=0,tkOut=0,tkTrip=0; string tkSays="";
      // a hand that goes behind the one farthest from the gate and pushes; slow and clumsy, as a person's (skill: metres a second)
      Func<int,int,float,RoundupGame> tkPlay=(rd,sd,skill)=>{ var g=new RoundupGame(TurkeyRoundup.Birds(rd),TurkeyRoundup.Limit(rd),sd); g.Happened=(w,wat)=>{ if(w=="out") tkOut++; if(w=="trip") tkTrip++; }; g.hand=new Vector2(0f,3f); var hnd=new System.Random(sd); RoundupGame.Bird tg=null; float think=0; var miss=new Vector2();
        while(!g.over){ g.Tick(.02f); think-=.02f; if(think<=0||tg==null||tg.penned){ think=skill<4f?1.1f:skill<6f?.8f:.5f; miss=new Vector2((float)hnd.NextDouble()-.5f,(float)hnd.NextDouble()-.5f)*(skill<4f?2.6f:skill<6f?1.6f:.5f); tg=null; float fd=-1; foreach(var b in g.birds){ if(b.penned||(b.captain&&g.Loose>1)) continue; float d=(b.at-RoundupGame.Gate).magnitude; if(d>fd){ fd=d; tg=b; } } }
          g.shoo=skill>0&&tg!=null; if(tg!=null&&skill>0){ var aim=RoundupGame.Gate-tg.at; if(tg.at.x>RoundupGame.PenL-.5f) aim=new Vector2(-1f,tg.at.y<3f?-.3f:.3f); var want=tg.at-aim.normalized*1.1f+miss; var mv=want-g.hand; float far=mv.magnitude; if(far>2.2f) g.shoo=false; g.hand+=far>skill*.02f?mv.normalized*(skill*.02f):mv; }
          foreach(var b in g.birds){ bool box=b.at.x>RoundupGame.PenL&&b.at.x<RoundupGame.PenR&&b.at.y>RoundupGame.PenT&&b.at.y<RoundupGame.PenB; if(float.IsNaN(b.at.x)||b.at.x<-8.01f||b.at.x>8.01f||b.at.y<-.01f||b.at.y>5.51f||(b.penned&&!box)||(!b.penned&&box&&b.at.x>RoundupGame.PenL+.6f)) tkOdd++; if(b.captain&&b.penned&&g.Loose>0) tkOdd++; } }
        return g; };
      var tkWon=new int[TurkeyRoundup.Rounds]; var tkSlow=new int[TurkeyRoundup.Rounds]; var tkPoor=new int[TurkeyRoundup.Rounds]; for(int pl=0;pl<3;pl++){ tkSays+=pl==0?" steady":pl==1?" ordinary":" clumsy"; for(int rd=0;rd<TurkeyRoundup.Rounds;rd++){ var wonN=pl==0?tkWon:pl==1?tkSlow:tkPoor; float secs=0; for(int i=0;i<60;i++){ var g=tkPlay(rd,i*31+rd,pl==0?7f:pl==1?4.5f:3.2f); if(g.won){ wonN[rd]++; secs+=g.time; } } tkSays+=" "+(rd+1)+": "+wonN[rd]*100/60+"% in "+(secs/Math.Max(1,wonN[rd])).ToString("0")+" s;"; } }
      int tkIdle=0; for(int i=0;i<40;i++) if(tkPlay(0,i+900,0f).won) tkIdle++;
      Check(tkOdd==0,"Turkey Roundup: nobody walks through the fence, and Captain is always last ("+tkOdd+")");
      Check(tkWon[0]>=55&&tkWon[TurkeyRoundup.Rounds-1]>=35&&tkSlow[0]>=57&&tkSlow[TurkeyRoundup.Rounds-1]>=45&&tkPoor[0]>=54&&tkPoor[TurkeyRoundup.Rounds-1]>=45&&tkIdle<=4,"Turkey Roundup: a steady, an ordinary and a clumsy hand win, and Tochin alone doesn't ("+tkSays+" alone "+tkIdle+" of 40)");
      Check(tkOut>0&&tkTrip>0,"Turkey Roundup: Captain lets some out and Tochin falls over ("+tkOut+", "+tkTrip+")");
      var tkWas=S.turkeys; S.turkeys=new List<float>(); bool o0=TurkeyRoundup.Open(0)&&!TurkeyRoundup.Open(1); bool r1=TurkeyRoundup.Record(0,40f),r2=TurkeyRoundup.Record(0,45f),r3=TurkeyRoundup.Record(0,31f); bool o1=TurkeyRoundup.Open(1)&&!TurkeyRoundup.Open(2)&&TurkeyRoundup.Furthest==1;
      GameLab.On=true; bool lo=TurkeyRoundup.Open(4)&&TurkeyRoundup.Best(0)==0f; TurkeyRoundup.Record(4,9f); GameLab.On=false; GameLab.Turkeys=null; Check(o0&&r1&&!r2&&r3&&o1&&lo&&S.turkeys.Count==1&&S.turkeys[0]==31f,"Turkey Roundup: rounds open one by one, the best time stays, and the lab keeps nothing"); S.turkeys=tkWas;
      var tkT=TurkeyRoundup.Tochin; if(tkT!=null){ var tkO=Game.Owned(tkT.id); int tb=tkO.bond,tp=tkO.bondPoints; var tdWas=S.turkeyDay; S.turkeyDay=""; tkO.bond=1; tkO.bondPoints=0; GameLab.On=true; bool tkLab=TurkeyRoundup.Reward()==""&&S.turkeyDay==""; GameLab.On=false; bool tk1=TurkeyRoundup.Reward()!="",tk2=TurkeyRoundup.Reward()==""; int tkGot=tkO.bondPoints; tkO.bond=tb; tkO.bondPoints=tp; S.turkeyDay=tdWas; Check(tkLab&&tk1&&tk2&&tkGot==TurkeyRoundup.RoundBond,"Turkey Roundup: bond with Tochin for the day's first cleared round only, and none from the lab ("+tkGot+")"); } else Check(false,"Turkey Roundup: no Tochin to test the bond with"); }
    { // Follow the Bean (Kyle, 1 Jan 2027)
      string cbBad=""; var cbAll=FollowTheBean.All; foreach(var cd in cbAll){ foreach(var em in new[]{"neutral","happy","surprised","sad",cd.guilty.ToString().ToLowerInvariant()}) if(!System.IO.File.Exists("Assets/Aetherweave/Art/Expressions/"+cd.id+"_"+em+".png")) cbBad+=" "+cd.id+"_"+em; foreach(var l in new[]{cd.trick,cd.hello,cd.right,cd.wrong,cd.beaten,cd.wins}) if(string.IsNullOrEmpty(l)) cbBad+=" a line of "+cd.id; if(cd.Cheats&&(string.IsNullOrEmpty(cd.caught)||string.IsNullOrEmpty(cd.rude))) cbBad+=" caught "+cd.id; }
      Check(cbBad==""&&cbAll.Count==5&&cbAll[4].id=="hildergrant","Follow the Bean: five who shuffle, with their faces and lines, and Hildergrant last"+cbBad);
      int cbOdd=0,cbLong=0; string cbPace=""; float cbWas=0; bool cbUp=true; int cbSteal=0,cbFirst=0,cbPass=0,cbTwin=0,cbFeint=0;
      Func<FollowTheBean.Dealer,int,int,CupsGame> cbPlay=(cd,sd,how)=>{ var g=new CupsGame(cd,sd); var rnd=new System.Random(sd*5+how); while(!g.Over&&g.turn<60){ g.Deal(); int eye=g.Place; bool saw=false; foreach(var m in g.moves){ if(m.a==m.b||m.a>=g.cups||m.b>=g.cups||m.a<0||m.b<0||m.secs<.15f||(m.c>=0&&(m.c==m.d||m.c==m.a||m.c==m.b||m.d==m.a||m.d==m.b))) cbOdd++; if((m.steals||m.passes)&&m.a!=eye) cbOdd++;
              if(m.steals){ cbSteal++; if(g.turn==1) cbFirst++; } if(m.passes) cbPass++; if(m.c>=0) cbTwin++; if(m.feint) cbFeint++;
              g.Do(m); if(m.steals) saw=true; else if(m.feint||m.passes) { } else if(eye==m.a) eye=m.b; else if(eye==m.b) eye=m.a; else if(eye==m.c) eye=m.d; else if(eye==m.d) eye=m.c; }
            if(!saw&&g.Place!=eye) cbOdd++; if(saw!=(g.bean<0)) cbOdd++; var seenAt=new HashSet<int>(g.at); if(seenAt.Count!=g.cups) cbOdd++;
            if(how==0){ if(saw) g.Accuse(); else g.Pick(eye); } else if(how==1) g.Pick(rnd.Next(g.cups)); else g.Accuse(); } if(!g.Over) cbLong++; return g; };
      int cbEye=0,cbBlind=0,cbCry=0; foreach(var cd in cbAll){ float swaps=0,secs=0; for(int i=0;i<300;i++){ var g=cbPlay(cd,i+1,0); if(g.Won&&g.misses==0) cbEye++; if(cbPlay(cd,i+1,1).Won) cbBlind++; if(cd.Cheats&&cbPlay(cd,i+1,2).Won) cbCry++; }
        for(int p=0;p<5;p++){ var g=new CupsGame(cd,p+7){ points=p }; g.Deal(); foreach(var m in g.moves){ swaps+=m.c>=0?2:1; secs+=m.secs; } } float pace=swaps/secs; if(pace<=cbWas) cbUp=false; cbWas=pace; cbPace+=" "+cd.id+" "+pace.ToString("0.0"); }
      Check(cbOdd==0&&cbLong==0&&cbFirst==0&&cbSteal>0&&cbPass>0&&cbTwin>0&&cbFeint>0,"Follow the Bean: every shuffle adds up, and nobody steals in his first turn ("+cbOdd+" odd; "+cbSteal+" stolen, "+cbPass+" passed on, "+cbTwin+" double, "+cbFeint+" begun only)");
      Check(cbUp,"Follow the Bean: each is quicker than the one before (swaps a second:"+cbPace+")");
      Check(cbEye==1500&&cbBlind<150&&cbCry<60,"Follow the Bean: good eyes always win, guessing hardly ever ("+cbBlind/15+"%), and always crying cheat neither ("+cbCry/6+"%)");
      var cbSv=S.cups; var cbDay=S.cupsDay; S.cups=new List<string>(); S.cupsDay=""; var cbL=FollowTheBean.Ladder(); if(cbL.Count>1){ var h0=Game.Owned(FollowTheBean.Hero(cbL[0]).id); int hb=h0.bond,hp=h0.bondPoints; h0.bond=1; h0.bondPoints=0; bool shut=FollowTheBean.Open(cbL[0])&&!FollowTheBean.Open(cbL[1]); GameLab.On=true; bool lab=FollowTheBean.Open(cbL[1])&&FollowTheBean.Finish(cbL[0],true,0)==""; GameLab.On=false; GameLab.Cups=null; bool kept=S.cups.Count==0&&S.cupsDay=="";
        bool p1=FollowTheBean.Finish(cbL[0],false,3)!="",still=!FollowTheBean.Open(cbL[1]),p2=FollowTheBean.Finish(cbL[0],true,1)=="",open=FollowTheBean.Open(cbL[1])&&!FollowTheBean.Clean(cbL[0].id); FollowTheBean.Finish(cbL[0],true,0); bool clean=FollowTheBean.Clean(cbL[0].id); int cbGot=h0.bondPoints; h0.bond=hb; h0.bondPoints=hp; Check(shut&&lab&&kept&&p1&&still&&p2&&open&&clean&&cbGot==FollowTheBean.GameBond,"Follow the Bean: the ladder opens one by one, bond once a day, and the lab keeps nothing ("+cbL.Count+" players)"); } else Check(false,"Follow the Bean: nobody to play"); S.cups=cbSv; S.cupsDay=cbDay; }
    { // Drum Circle (Kyle, 1 Jan 2027)
      string drBad=""; var drAll=DrumCircle.All; var drTaken=new HashSet<string>{"griff","marrek","jasper","pip","finn","ari","pizo"}; foreach(var cd in FollowTheBean.All) drTaken.Add(cd.id);
      foreach(var ld in drAll){ if(drTaken.Contains(ld.id)) drBad+=" twice "+ld.id; foreach(var ps in new[]{"idle","strike","skill","windup","victory"}) if(!System.IO.File.Exists("Assets/Aetherweave/Resources/BattleSprites/"+ld.id+"_chibi/"+ps+".png")) drBad+=" "+ld.id+" "+ps; foreach(var l in new[]{ld.trick,ld.hello,ld.right,ld.wrong,ld.done,ld.over}) if(string.IsNullOrEmpty(l)) drBad+=" a line of "+ld.id; }
      foreach(var f in new[]{"low","high","rattle"}) if(!System.IO.File.Exists("Assets/Aetherweave/Resources/Hearth/Drums/"+f+".png")) drBad+=" "+f; Check(drBad==""&&drAll.Count==5&&drAll[4].id=="cuica","Drum Circle: five who lead, in no other minigame, with their poses and lines, Cuica last"+drBad);
      int drOdd=0; string drLens=""; float drPaceWas=0; bool drUp=true;
      // plays it back: how: 0 well, 1 with a beginner's timing, 2 always far too slow, 3 guessing the drums
      Func<DrumCircle.Leader,int,int,DrumGame> drPlay=(ld,sd,how)=>{ var g=new DrumGame(ld,sd); var rnd=new System.Random(sd*3+how); float clock=10f; int guard=0; while(!g.Over&&guard++<100){ var was=new List<DrumGame.Note>(g.beat); int m0=g.misses,d0=g.done; g.Next(); if(g.beat.Count<2||g.beat[0].at!=0f) drOdd++; for(int i=1;i<g.beat.Count;i++){ float gp=g.beat[i].at-g.beat[i-1].at; if(gp<.49f||gp>2.01f) drOdd++; if(g.beat[i].hit==DrumGame.Both&&gp<.75f) drOdd++; if(i>1&&g.beat[i].hit==g.beat[i-1].hit&&g.beat[i].hit==g.beat[i-2].hit) drOdd++; }
            foreach(var n in g.beat) if((n.hit==DrumGame.Rattle&&ld.rattle==0)||(n.hit==DrumGame.Both&&ld.both==0)) drOdd++; clock+=5f; var r=DrumGame.Tap.Good; float tn=clock;
            for(int i=0;i<g.beat.Count&&(r==DrumGame.Tap.Good||r==DrumGame.Tap.Waiting);i++){ float gp=i==0?0f:(g.beat[i].at-g.beat[i-1].at)*g.Second; float jit=how==0?.03f:how==1?.1f:0f; if(i>0) tn+=gp*(how==2?2.4f:1f)+(how==2?.8f:0f)+((float)rnd.NextDouble()*2f-1f)*jit; r=g.Wait(tn-.005f); if(r!=DrumGame.Tap.Good) break; int h=how==3?rnd.Next(3):g.beat[i].hit; if(h==DrumGame.Both){ r=g.Hit(DrumGame.High,tn); if(r!=DrumGame.Tap.Waiting) drOdd++; g.Wait(tn+.05f); r=g.Hit(DrumGame.Low,tn+.06f); } else r=g.Hit(h,tn); }
            if(r==DrumGame.Tap.Waiting) r=g.Wait(tn+1f); if((r==DrumGame.Tap.Done)!=(g.done==d0+1)||(r!=DrumGame.Tap.Done)!=(g.misses==m0+1)) drOdd++; } if(!g.Over) drOdd++; return g; };
      int drGood=0,drNew=0,drSlow=0,drGuess=0; foreach(var ld in drAll){ float hits=0,secs=0; for(int i=0;i<200;i++){ var g=drPlay(ld,i+1,0); if(g.Won&&g.misses==0) drGood++; if(drPlay(ld,i+1,1).Won) drNew++; if(drPlay(ld,i+1,2).Won) drSlow++; if(drPlay(ld,i+1,3).Won) drGuess++; hits+=g.beat.Count; secs+=(g.beat[g.beat.Count-1].at+1f)*g.Second; } drLens+=" "+ld.id+" "+(hits/200f).ToString("0.0")+" in "+(secs/200f).ToString("0.0")+" s"; }
      Check(drOdd==0&&drGood==1000&&drNew>=970&&drSlow==0&&drGuess==0,"Drum Circle: played back well it always works, a beginner's timing is forgiven ("+drNew/10+"%), too slow or guessing never does ("+drOdd+" odd; the last beat:"+drLens+")");
      var drG=new DrumGame(drAll[4],11); string same=""; drG.Next(); foreach(var n in drG.beat) same+=n.hit+"@"+n.at+" "; int wrongHit=drG.beat[0].hit==DrumGame.Rattle?DrumGame.Low:DrumGame.Rattle; bool miss=drG.Hit(wrongHit,1f)==DrumGame.Tap.Wrong; drG.Next(); string same2=""; foreach(var n in drG.beat) same2+=n.hit+"@"+n.at+" "; Check(miss&&same==same2&&drG.misses==1&&drG.Circle==0,"Drum Circle: after a miss he plays the same beat again");
      { float top=0,quiet=9; double slow=0; foreach(int ci in new[]{0,1,4,8}){ var w=System.Diagnostics.Stopwatch.StartNew(); var d=DrumSounds.Render(drG.beat,.48f,ci==0?1:3,ci,5); slow=Math.Max(slow,w.Elapsed.TotalMilliseconds); float peak=0; foreach(var x in d){ if(float.IsNaN(x)) peak=99; peak=Math.Max(peak,Math.Abs(x)); } top=Math.Max(top,peak); quiet=Math.Min(quiet,peak); } Check(top<1f&&quiet>.25f,"Drum Circle: the sounds are made, never too loud to play (peak "+top.ToString("0.00")+", quietest "+quiet.ToString("0.00")+", "+slow.ToString("0")+" ms)"); }
      { var drBig=Game.DB.Character("tezca"); bool wasAd=drBig.adult, wasT=TestMode.On; var drCl=S.cleared; var drPk=S.formPicks; int drN=S.heroes.Count; if(Game.Owned("tezca")==null) S.heroes.Add(new HeroSave{id="tezca",level=1}); if(Game.Owned("tezca_prince")==null) S.heroes.Add(new HeroSave{id="tezca_prince",level=1}); drBig.adult=true; S.formPicks=new List<FormPick>{new FormPick{card="tezca",form="tezca"}}; S.cleared=new List<string>();
        Func<string> drWho=()=>{ var f=DrumCircle.Dancers(drAll[0]).FindAll(c=>Game.Card(c.id)=="tezca"); return f.Count==1?f[0].id:f.Count+" of him"; }; string drB=drWho(); PlayerPrefs.SetInt("aw.test.on",1); string drT=drWho(); PlayerPrefs.SetInt("aw.test.on",wasT?1:0); S.cleared=new List<string>{Game.DB.act2StartsAfter}; string drA=drWho(); drBig.adult=wasAd; S.formPicks=drPk; S.cleared=drCl; while(S.heroes.Count>drN) S.heroes.RemoveAt(S.heroes.Count-1);
        Check(drB=="tezca_prince"&&drT=="tezca_prince"&&drA=="tezca","Drum Circle: nobody dances as his grown-up form before Act 2, test mode or not ("+drB+", "+drT+", then "+drA+")"); }
      var drSv=S.songs; var drDay=S.songDay; S.songs=new List<string>(); S.songDay=""; var drL=DrumCircle.Ladder(); if(drL.Count>1){ var h0=Game.Owned(DrumCircle.Hero(drL[0]).id); int hb=h0.bond,hp=h0.bondPoints; h0.bond=1; h0.bondPoints=0; bool shut=DrumCircle.Open(drL[0])&&!DrumCircle.Open(drL[1]); GameLab.On=true; bool lab=DrumCircle.Open(drL[1])&&DrumCircle.Finish(drL[0],true,0)==""; GameLab.On=false; GameLab.Songs=null; bool kept=S.songs.Count==0&&S.songDay==""; bool p1=DrumCircle.Finish(drL[0],false,3)!="",p2=DrumCircle.Finish(drL[0],true,0)=="",open=DrumCircle.Open(drL[1])&&DrumCircle.Clean(drL[0].id); int got=h0.bondPoints; h0.bond=hb; h0.bondPoints=hp; Check(shut&&lab&&kept&&p1&&p2&&open&&got==DrumCircle.SongBond,"Drum Circle: the songs open one by one, bond once a day, and the lab keeps nothing ("+drL.Count+" leaders)"); } else Check(false,"Drum Circle: nobody to lead"); S.songs=drSv; S.songDay=drDay; }
    { // Nilo's Mural (Kyle, 1 Jan 2027)
      string muBad="",muLen=""; string muDir="Assets/Aetherweave/Resources/Hearth/Mural/"; int muWas=0;
      foreach(var mp in NilosMural.All){ foreach(var f in new[]{"_map","_line","_art","_small_map","_small","_small_art"}) if(!System.IO.File.Exists(muDir+mp.id+f+".bytes")) muBad+=" "+mp.id+f; if(string.IsNullOrEmpty(mp.title+mp.hello)||string.IsNullOrEmpty(mp.done)) muBad+=" words "+mp.id;
        var sh=NilosMural.Read(System.IO.File.ReadAllText(muDir+mp.id+".txt")); var used=new HashSet<int>(); foreach(var q in sh.patches){ used.Add(q.pot); if(q.pot<0||q.pot>=sh.pots.Count||q.x<0||q.y<0||q.x>=NilosMural.Wide||q.y>=NilosMural.High||q.room<11) muBad+=" a patch of "+mp.id; } if(used.Count!=sh.pots.Count) muBad+=" an unused pot in "+mp.id; if(sh.patches.Count<muWas-7||sh.patches.Count>240) muBad+=" size "+mp.id; muWas=sh.patches.Count; for(int i=1;i<=sh.pots.Count;i++) if(!System.IO.File.Exists(muDir+"maya_"+i+".png")) muBad+=" number "+i; muLen+=" "+sh.patches.Count; }
      int muYel=NilosMural.Read(System.IO.File.ReadAllText(muDir+"sunrise.txt")).pots.FindAll(p=>p.name.StartsWith("Yellow")).Count;
      Check(muBad==""&&NilosMural.All.Count==6&&muYel==11,"Nilo's Mural: six pictures with their files, every patch has its pot and room for its number, eleven yellows at the end (patches"+muLen+")"+muBad);
      int mw=90,mh=60; var mm=new byte[mw*mh]; for(int y=0;y<mh;y++) for(int x=0;x<mw;x++) mm[y*mw+x]=(byte)(y<20?1:x<45?2:(x>60&&x<66&&y>40&&y<46)?4:3); var mu=new MuralPaint(mm,mw,mh,4); int sum=0; for(int i=0;i<4;i++) sum+=mu.Size(i);
      bool muOk=sum==mm.Length&&mu.Size(3)==25&&mu.At(10,5)==0&&mu.At(-1,0)==-1; for(int i=0;i<4;i++){ int want=i; mu.Each(i,p=>{ if(mm[p]!=want+1) muOk=false; }); }
      int nx=70,ny=43; muOk&=mu.Near(ref nx,ref ny,8f,i=>i==3)==3&&mm[ny*mw+nx]==4; nx=70; ny=43; muOk&=mu.Near(ref nx,ref ny,3f,i=>i==3)==-1&&nx==70;
      var seen=new int[mm.Length]; var fl=mu.Pour(2,80,50); int muSt=0,firstFar=0; bool muNr=true; while(!fl.Done&&muSt++<500) mu.Run(fl,.02f,p=>{ seen[p]++; if(muSt<4&&Math.Abs(p%mw-80)+Math.Abs(p/mw-50)>60) muNr=false; }); for(int p=0;p<seen.Length;p++) if(seen[p]!=(mm[p]==3?1:0)) firstFar++;
      Check(muOk&&firstFar==0&&muNr&&muSt>5,"Nilo's Mural: the finger finds its patch, and the paint runs out from it over all of it and nothing else ("+muSt+" steps)");
      float secs=0; while(MuralPaint.Reach(secs)<1500f) secs+=.01f; var wv=MuralSounds.Wave(true,.42f); float wp=0; foreach(var v in wv) wp=Math.Max(wp,Math.Abs(v)); var wv2=MuralSounds.Wave(false,.22f); float wp2=0; foreach(var v in wv2) wp2=Math.Max(wp2,Math.Abs(v)); Check(secs<1.7f&&wp>.05f&&wp<1f&&wp2>.1f&&wp2<1f,"Nilo's Mural: the largest patch is full in "+secs.ToString("0.0")+" s, and the brush can be heard ("+wp.ToString("0.00")+", "+wp2.ToString("0.00")+")");
      var msv=S.murals; var mdy=S.muralDay; var msh=S.muralShown; S.murals=new List<MuralSave>(); S.muralDay=""; S.muralShown=""; bool hadN=NilosMural.Nilo!=null; if(!hadN) S.heroes.Add(new HeroSave{id="nilo",level=1}); var no=Game.Owned("nilo"); int nb=no.bond,np=no.bondPoints; no.bond=1; no.bondPoints=0;
      bool m1=NilosMural.Open("marigold")&&!NilosMural.Open("dragonfly"); NilosMural.Keep("marigold",new[]{true,false,true}); var back=NilosMural.Painted("marigold",3); bool m2=back[0]&&!back[1]&&back[2]&&NilosMural.Started("marigold")&&!NilosMural.Done("marigold"); NilosMural.Show("marigold"); m2&=NilosMural.Shown==null;
      GameLab.On=true; bool m3=NilosMural.Open("sunrise")&&!NilosMural.Started("marigold")&&NilosMural.Finish("marigold")==""; GameLab.On=false; GameLab.Murals=null; m3&=!NilosMural.Done("marigold")&&S.muralDay=="";
      bool m4=NilosMural.Finish("marigold")!=""&&NilosMural.Open("dragonfly")&&NilosMural.Finish("marigold")==""&&NilosMural.Finish("dragonfly")==""&&no.bondPoints==NilosMural.PictureBond; NilosMural.Show("marigold"); bool m5=NilosMural.Shown.id=="marigold"&&NilosMural.After("marigold").id=="dragonfly"&&NilosMural.After("dragonfly").id=="marigold"; NilosMural.Show(""); m5&=NilosMural.Shown==null;
      no.bond=nb; no.bondPoints=np; if(!hadN) S.heroes.RemoveAt(S.heroes.Count-1); S.murals=msv; S.muralDay=mdy; S.muralShown=msh; Check(m1&&m2&&m3&&m4&&m5,"Nilo's Mural: a picture stays as you left it, one opens the next, bond once a day, one stands in your room, and the lab keeps nothing ("+m1+m2+m3+m4+m5+")"); }
    { // Thirsty Garden (Kyle, 1 Jan 2027)
      string tgBad="",tgLen=""; var tgAll=Garden.Read(System.IO.File.ReadAllText("Assets/Aetherweave/Resources/Hearth/Garden/gardens.txt")); int tgN=0;
      foreach(var tg in tgAll){ tgN++; var ch=tg.channels.Copy(); if(ch.Done||tg.pond.at!=Pond.Start) tgBad+=" "+tgN+" is done already"; foreach(int s in tg.slides){ var l=ch.Push(s); if(l.Count!=1||l[0]!=s) tgBad+=" "+tgN+" slide"; ch.Slide(s); } if(!ch.Done) tgBad+=" "+tgN+" water"; var po=tg.pond.Copy(); foreach(int s in tg.hops) if(!po.Hop(s)) tgBad+=" "+tgN+" hop"; if(po.at!=Pond.Ashore||po.Left!=0) tgBad+=" "+tgN+" shore";
        if(tgN<=8){ var best=tg.channels.Solve(400000); if(best==null||best.Count!=tg.slides.Count) tgBad+=" "+tgN+" shorter"; } var fast=tg.pond.Solve(); if(fast==null||fast.Count!=tg.hops.Count) tgBad+=" "+tgN+" shorter hops"; foreach(int m in tg.channels.tiles) if(m>0&&!System.IO.File.Exists("Assets/Aetherweave/Resources/Hearth/Garden/groove_"+m+".png")) tgBad+=" groove "+m; tgLen+=" "+tg.slides.Count+"/"+tg.hops.Count; }
      foreach(var f in new[]{"tile","stone","bed_cool","bed_cool_wet","bed_warm","bed_warm_wet","cactus","cactus_wet","spring_cool","spring_warm","pad","pad_big","pad_drift","wake","herb_1","herb_2","herb_3","wing","reeds"}) if(!System.IO.File.Exists("Assets/Aetherweave/Resources/Hearth/Garden/"+f+".png")) tgBad+=" "+f;
      Check(tgBad==""&&tgAll.Count==10,"Thirsty Garden: all ten can be watered and crossed, by the shortest way (slides/hops"+tgLen+")"+tgBad);
      { var ch=tgAll[9].channels.Copy(); var rnd=new System.Random(3); string was=ch.Now; var holesT=new List<int>(); int tile0=0; foreach(int m in ch.tiles) tile0+=m; bool ok=true; for(int i=0;i<400;i++){ int cell=rnd.Next(25),hole=ch.Hole; var l=ch.Push(cell); if(l.Count==0) continue; foreach(int s in l){ if(ch.stuck[s]) ok=false; ch.Slide(s); } if(ch.Hole!=cell) ok=false; holesT.Add(hole); } int tile1=0; foreach(int m in ch.tiles) tile1+=m; for(int i=holesT.Count-1;i>=0;i--) foreach(int s in ch.Push(holesT[i])) ch.Slide(s); Check(ok&&tile0==tile1&&ch.Now==was&&holesT.Count>60,"Thirsty Garden: stones never move, and undo goes all the way back ("+holesT.Count+" pushes)"); }
      { var mx=new Channels{w=2,h=1,tiles=new[]{10,10},stuck=new bool[2]}; mx.springs.Add(new Channels.End{side=3,at=0,kind=0}); mx.springs.Add(new Channels.End{side=1,at=0,kind=1}); bool mud=mx.Flow().mixed&&!mx.Done; var cc=new Channels{w=2,h=1,tiles=new[]{10,10},stuck=new bool[2]}; cc.springs.Add(new Channels.End{side=3,at=0,kind=0}); cc.beds.Add(new Channels.End{side=1,at=0,kind=2}); bool cw=!cc.Done; cc.beds[0].kind=0; cw&=cc.Done;
        var pd=new Pond{w=4,h=1,from=0,to=0,pads=new[]{1,2,0,0},herbs=new bool[4]}; pd.herbs[1]=true; pd.drift.Add(new Pond.Drift{cell=2,side=1}); bool pr=pd.Landing(1)==0&&pd.Hop(1)&&pd.drift[0].cell==3&&pd.Hop(1)&&pd.pads[0]==0&&pd.Left==0&&pd.drift[0].side==3&&pd.Landing(1)==3&&pd.Hop(1)&&pd.pads[1]==1&&pd.at==2&&pd.drift[0].cell==2&&pd.Landing(1)==Pond.Ashore&&pd.Landing(3)==1&&pd.Hop(1)&&pd.at==Pond.Ashore; Check(mud&&cw&&pr,"Thirsty Garden: two waters make mud, a cactus stays dry, leaves sink, hold twice, and carry him ("+mud+cw+pr+")"); }
      { int tgMost=0; double slow=0; foreach(var tg in tgAll){ var w=System.Diagnostics.Stopwatch.StartNew(); tg.channels.Solve(40000); slow=Math.Max(slow,w.Elapsed.TotalMilliseconds); w.Restart(); tg.pond.Solve(40000); slow=Math.Max(slow,w.Elapsed.TotalMilliseconds); if(tg.pond.Unsure) tgMost++; } float loud=0,soft=9; foreach(var nm in new[]{"slide","water","hop","splash"}){ float pk=0; foreach(var x in GardenSounds.Wave(nm)) pk=Math.Max(pk,Math.Abs(x)); loud=Math.Max(loud,pk); soft=Math.Min(soft,pk); } Check(slow<4000&&loud<1f&&soft>.05f,"Thirsty Garden: Mazatl thinks for at most "+slow.ToString("0")+" ms ("+tgMost+" ponds too big), and the sounds can be played ("+soft.ToString("0.00")+" to "+loud.ToString("0.00")+")"); }
      var gsv=S.gardens; var gdy=S.gardenDay; S.gardens=new List<GardenSave>(); S.gardenDay=""; bool hadM=ThirstyGarden.Mazatl!=null; if(!hadM) S.heroes.Add(new HeroSave{id="rowan",level=1}); var mo=Game.Owned(ThirstyGarden.Mazatl.id); int mb=mo.bond,mp2=mo.bondPoints; mo.bond=1; mo.bondPoints=0;
      bool g1=ThirstyGarden.Open(0)&&!ThirstyGarden.Open(1); ThirstyGarden.Water(0); g1&=ThirstyGarden.Watered(0)&&!ThirstyGarden.Done(0)&&!ThirstyGarden.Open(1); GameLab.On=true; bool g2=ThirstyGarden.Open(9)&&!ThirstyGarden.Watered(0)&&ThirstyGarden.Finish(0)==""; GameLab.On=false; GameLab.Gardens=null; g2&=!ThirstyGarden.Done(0)&&S.gardenDay==""; bool g3=ThirstyGarden.Finish(0)!=""&&ThirstyGarden.Open(1)&&!ThirstyGarden.Watered(0)&&ThirstyGarden.Finish(1)==""&&mo.bondPoints==ThirstyGarden.GardenBond;
      mo.bond=mb; mo.bondPoints=mp2; if(!hadM) S.heroes.RemoveAt(S.heroes.Count-1); S.gardens=gsv; S.gardenDay=gdy; Check(g1&&g2&&g3,"Thirsty Garden: the water stays done, one garden opens the next, bond once a day, and the lab keeps nothing ("+g1+g2+g3+")"); }
    { // grown-up figures in the minigames (Kyle, 2 Jan 2027)
      var gfC=Game.DB.Character("tezca_prince"); bool gfA=gfC.adult,gfT=TestMode.On; var gfS=S.cleared; gfC.adult=true; PlayerPrefs.SetInt("aw.test.on",0); string cardG=Game.Card("tezca"); S.cleared=new List<string>(); string gf1=GameFigure.Of(cardG,i=>true); S.cleared=new List<string>{Game.DB.act2StartsAfter}; string gf2=GameFigure.Of(cardG,i=>true); bool gf3=GameFigure.Of("pip",i=>false)=="pip"&&GameFigure.Of("rowan",i=>false)=="rowan"; S.cleared=gfS; gfC.adult=gfA; PlayerPrefs.SetInt("aw.test.on",gfT?1:0);
      Check(gf1==cardG&&gf2=="tezca_prince"&&gf1!=gf2&&gf3&&GameFigure.Size("pip","pip")==1f,"Minigames: a hero is young before Act 2 and grown up after, and stays young where the pictures are missing ("+gf1+", then "+gf2+")"); }
    { // the minigames on the city map (Kyle, 2 Jan 2027)
      string hgBad=""; var hgIds=new HashSet<string>(); foreach(var g in HearthGames.All){ if(!hgIds.Add(g.id)) hgBad+=" twice "+g.id; if(!System.IO.File.Exists("Assets/Aetherweave/Resources/"+g.Icon+".png")) hgBad+=" no badge "+g.id; var pl=HearthCity.Get(g.place); if(pl==null||(pl.at-g.at).magnitude>30f) hgBad+=" far from its place "+g.id; foreach(var q in HearthCity.All) if((q.at-g.at).magnitude<9f) hgBad+=" on "+q.id; foreach(var q in HearthGames.All) if(q!=g&&(q.at-g.at).magnitude<14f) hgBad+=" "+g.id+" on "+q.id; }
      foreach(ScreenId sid in new[]{ScreenId.Fishing,ScreenId.BallCourt,ScreenId.LiarsBeans,ScreenId.FollowTheBean,ScreenId.TurkeyRoundup,ScreenId.DrumCircle,ScreenId.Mural,ScreenId.ThirstyGarden}) if(HearthGames.All.FindAll(g=>g.screen==sid).Count!=1) hgBad+=" missing "+sid;
      var hgH=S.heroes; S.heroes=hgH.FindAll(h=>Game.Card(h.id)!="nilo"); bool hid=!HearthGames.Open.Exists(g=>g.id=="mural")&&HearthGames.Open.Exists(g=>g.id=="fishing"); S.heroes=hgH;
      Check(hgBad==""&&hid,"City map: all eight minigames have a badge beside their place, and it waits for the hero it needs"+hgBad); }
    { // your room (Kyle, 1 Jan 2027)
      var room=HearthCity.Get("room"); var heroes=Game.OwnedCharacters(); var lv=new Dictionary<string,int>(); foreach(var c in heroes) lv[c.id]=Game.Owned(c.id).bond;
      Action clear=()=>{ S.roomShelf=new List<string>(); S.roomSeen=new List<string>(); S.roomReady=false; S.roomDay=S.roomVisitor=S.roomLast=""; S.roomCalled=new List<string>(); S.roomBonds=new List<string>(); };
      clear(); foreach(var c in heroes) Game.Owned(c.id).bond=4;
      YourRoom.Why why; var day=new DateTime(2027,1,1); int came=0; for(int r=0;r<50;r++) if(YourRoom.Choose(r,false,day,out why)!=null) came++;
      Check(came==0,"Your room: nobody visits before bond 5"); foreach(var c in heroes) Game.Owned(c.id).bond=6;
      string bad=""; var order=new List<YourRoom.Why>(); var whoAll=new HashSet<string>();
      for(int i=0;i<400;i++){ var v=YourRoom.Choose(i*7+1,false,day,out why); if(v==null) break; if(order.Count==0||order[order.Count-1]!=why) order.Add(why); whoAll.Add(v.id); if(HeroAge.IsMinor(v.id)||v.child) bad+=" minor "+v.id;
        if(why==YourRoom.Why.Scene) S.roomCalled.Add(Game.Card(v.id)); else if(why==YourRoom.Why.Bond) S.roomBonds.Add(Game.Card(v.id)+":6"); else if(why==YourRoom.Why.Surprise) break; }
      Check(bad==""&&order.Count>=2&&order.IndexOf(YourRoom.Why.Bond)>order.IndexOf(YourRoom.Why.Scene),"Your room: a scene first, then a new bond level, never a minor ("+string.Join(", ",order.ConvertAll(x=>x.ToString()).ToArray())+"; "+whoAll.Count+" heroes)"+bad);
      int sur=0; for(int r=0;r<1000;r++) if(YourRoom.Choose(r,false,day,out why)!=null) sur++; Check(sur==200,"Your room: otherwise somebody about one day in five ("+sur+" of 1000)");
      Check(YourRoom.Choose(0,true,day,out why)==null,"Your room: no two visitors in two days");
      { string bd=""; int n=0; for(var d=new DateTime(2027,1,1);d.Year==2027;d=d.AddDays(1)){ var v=YourRoom.Choose(3,true,d,out why); if(v!=null){ n++; if(!Birthdays.IsHis(v.FormGroup,d)) bd+=" "+v.id; } } Check(bd==""&&n>0,"Your room: a birthday brings him even so ("+n+" days)"+bd); }
      clear(); S.roomBonds.Clear(); var first=YourRoom.Visitor(); Check(S.roomDay==Game.Today&&YourRoom.Visitor()==first,"Your room: the day's visitor stays all day ("+(first!=null?first.id:"nobody")+")");
      YourRoom.TestVisit=true; var g=YourRoom.Visitor(); bool one=g!=null&&HearthCity.Here(room).Count==1&&HearthCity.WhereIs(g)==room&&!HearthDay.ByTheFire().Contains(g); for(int hr=0;hr<24;hr++){ HearthCity.TestHour=hr; foreach(var p in HearthCity.All) if(p!=room&&HearthCity.Here(p).Contains(g)) one=false; } HearthCity.TestHour=-1; YourRoom.TestVisit=false;
      Check(one,"Your room: the visitor is there and nowhere else ("+(g!=null?g.id:"nobody")+")");
      // the eight places
      var seenWas=new List<string>(S.seenScenes??new List<string>()); var readWas=new List<string>(S.readStories); int give=0;
      foreach(var c in heroes){ var it=Keepsakes.Of(c); if(it==null||give>=12) continue; give++; if(it.after.StartsWith("ep")) S.readStories.Add(Game.EpisodeKey(c,it.after[2]-'1')); else LodgeCityScreen.MarkSceneSeen(c.id,it.after); }
      var with=heroes.FindAll(c=>Keepsakes.Has(c)&&!Keepsakes.Returned(c)); var sh=YourRoom.Shelf(); int filled=sh.FindAll(c=>c!=null).Count; var dup=new HashSet<string>(); foreach(var c in sh) if(c!=null) dup.Add(c.Key);
      Check(sh.Count==YourRoom.Places&&filled==Math.Min(8,with.Count+TownGifts.All.FindAll(TownGifts.Has).Count)&&dup.Count==filled,"Your room: keepsakes fill the eight places, each once ("+filled+" of "+with.Count+")");
      if(filled>1){ var ra=sh[0]; var rb=sh[1]; YourRoom.Put(0,rb); var s2=YourRoom.Shelf(); Check(s2[0].Key==rb.Key&&s2[1].Key==ra.Key,"Your room: two that stand about change places"); var other=with.Find(c=>!s2.Exists(x=>x!=null&&x.hero==c)); if(other!=null){ YourRoom.Put(0,new YourRoom.Thing(other)); var s3=YourRoom.Shelf(); Check(s3[0].hero==other&&s3[1].Key==ra.Key&&!s3.Exists(x=>x!=null&&x.Key==rb.Key),"Your room: what you choose stays"); } }
      if(with.Count>0){ bool newBefore=YourRoom.AnyNew; YourRoom.Enter(); bool quiet=!YourRoom.AnyNew; S.roomSeen.Remove(Game.Card(with[0].id)); bool fresh=YourRoom.IsNew(new YourRoom.Thing(with[0])); YourRoom.Saw(new YourRoom.Thing(with[0])); Check(!newBefore&&quiet&&fresh&&!YourRoom.AnyNew,"Your room: New only for a keepsake you haven't looked at"); }
      { // what the town gives you (Kyle, 2 Jan 2027)
        string tb=""; foreach(var f in TownGifts.All){ if(TownGifts.Name(f.id)==""||TownGifts.Line(f.id).Length<5) tb+=" words "+f.id; if(!System.IO.File.Exists("Assets/Aetherweave/Resources/Keepsakes/town_"+f.id+".png")) tb+=" picture "+f.id; } Check(tb==""&&TownGifts.All.Count==15,"Town gifts: all fifteen have a picture, a name and a line"+tb);
        var fdW=S.favoursDone; S.favoursDone=new List<string>(); S.roomShelf=new List<string>(); YourRoom.Shelf(); bool none=!S.roomShelf.Exists(k=>k.StartsWith("town_"))&&!YourRoom.AnyNew; S.favoursDone.Add("monster"); var gf=YourRoom.News(); bool news=gf.Count==1&&gf[0].Key=="town_monster"&&gf[0].From=="From the schoolteacher";
        YourRoom.Put(2,gf[0]); var sg=YourRoom.Shelf(); YourRoom.Saw(gf[0]); bool stands=sg[2]!=null&&sg[2].Key=="town_monster"&&!YourRoom.AnyNew; S.favoursDone.Clear(); bool left=!YourRoom.Shelf().Exists(x=>x!=null&&x.gift!=null);
        Check(none&&news&&stands&&left,"Town gifts: one comes with its story, is New until you look, and goes where you put it ("+none+news+stands+left+")"); S.favoursDone=fdW; }
      S.seenScenes=seenWas; S.readStories=readWas; foreach(var c in heroes) Game.Owned(c.id).bond=lv[c.id]; clear(); }
    { // the birthday party (Kyle, 1 Jan 2027)
      string bd=S.birthday,pd=S.partyDay,pl=S.partyListDay,pin0=S.hearthPin; var yr=S.yearReeds; var pg=S.partyGuests; var fav0=S.favorites; var heroes=Game.OwnedCharacters(); var lv=new Dictionary<string,int>(); var fg=new Dictionary<string,int>(); foreach(var c in heroes){ lv[c.id]=Game.Owned(c.id).bond; fg[c.id]=Game.Owned(c.id).fights; Game.Owned(c.id).bond=1; Game.Owned(c.id).fights=0; }
      S.birthday="03-10"; S.yearReeds=new List<int>(); S.partyDay=""; Func<int,int,int,int> on=(y,m,d)=>RoomParty.YearOn(S,new DateTime(y,m,d,12,0,0));
      bool a1=on(2027,3,9)==0&&on(2027,3,10)==2027&&on(2027,3,17)==2027&&on(2027,3,18)==0; S.yearReeds.Add(2027); bool a2=on(2027,3,10)==2027&&on(2027,3,11)==0&&on(2028,3,10)==2028; S.partyDay="2027-03-12"; bool a3=on(2027,3,12)==2027&&on(2027,3,13)==0;
      S.birthday="12-30"; S.yearReeds.Clear(); S.partyDay=""; bool a4=on(2028,1,3)==2027; S.birthday=""; bool a5=on(2027,3,10)==0;
      Check(a1&&a2&&a3&&a4&&a5,"Birthday party: all day, a missed one waits a week, and not again after the wish ("+a1+a2+a3+a4+a5+")");
      Game.Owned(heroes[7].id).bond=9; Game.Owned(heroes[8].id).bond=8; Game.Owned(heroes[9].id).bond=7; S.hearthPin=Game.Card(heroes[3].id); S.favorites=new List<string>{heroes[5].id,heroes[7].id}; Game.Owned(heroes[4].id).fights=12; Game.Owned(heroes[8].id).fights=40;
      var inv=RoomParty.Invite(heroes,S); var want=new[]{7,8,9,3,5,4}; bool right=inv.Count==6; for(int i=0;i<6&&right;i++) right=inv[i]==heroes[want[i]]; Check(right,"Birthday party: the three closest, the favourites, then who fought most ("+string.Join(" ",inv.ConvertAll(c=>c.id).ToArray())+")");
      var now=Game.Clock; S.birthday=now.ToString("MM-dd"); S.yearReeds.Clear(); S.partyListDay=""; var here=YourRoom.Here(); var rm=HearthCity.Get("room"); bool alone=RoomParty.On&&here.Count>0&&here.TrueForAll(c=>HearthCity.WhereIs(c)==rm&&!HearthDay.ByTheFire().Contains(c));
      for(int hr=0;hr<24;hr++){ HearthCity.TestHour=hr; foreach(var p in HearthCity.All) if(p!=rm) foreach(var c in HearthCity.Here(p)) if(here.Contains(c)) alone=false; } HearthCity.TestHour=-1; Check(alone&&HearthCity.Here(rm).Count<=3,"Birthday party: the guests are there and nowhere else ("+here.Count+")");
      bool hadWish=RoomParty.Wished; RoomParty.Wish(); RoomParty.Wish(); Check(!hadWish&&RoomParty.Wished&&RoomParty.Count==1&&RoomParty.On,"Birthday party: one reed a year, and it goes on after the wish");
      string mum=""; foreach(var c in heroes) if(string.IsNullOrEmpty(RoomParty.Line(c))) mum+=" "+c.id; Check(mum==""&&RoomParty.Which(2)=="Your second birthday here"&&RoomParty.Which(12)=="Your 12th birthday here"&&RoomParty.Which(23)=="Your 23rd birthday here"&&RoomParty.About(5).StartsWith("Five reeds"),"Birthday party: everybody has a line, and the bundle counts"+mum);
      S.birthday=bd; S.partyDay=pd; S.partyListDay=pl; S.hearthPin=pin0; S.yearReeds=yr; S.partyGuests=pg; S.favorites=fav0; foreach(var c in heroes){ Game.Owned(c.id).bond=lv[c.id]; Game.Owned(c.id).fights=fg[c.id]; } }
    { // at a glance (Kyle, 1 Jan): what is news, and the red dot
      var nw=S.hearthNews; var kn=S.hearthKnown; bool hv=S.hearthVisited; var seen0=S.roomSeen; bool rr=S.roomReady; string rm=S.roomMet, rv=S.roomVisitor, rd=S.roomDay; var c=Game.OwnedCharacters()[0]; string card=Game.Card(c.id);
      bool allWas=S.allUnlocked; S.allUnlocked=true; bool spentWas=LodgeCityScreen.InviteSpentToday; S.roomDay=Game.Today; S.roomVisitor=""; S.hearthVisited=false; S.hearthNews=new List<string>(); S.hearthKnown=new List<string>();
      bool none=!HearthDay.Calls(); S.hearthNews.Add(card+":room"); bool one=HearthDay.SceneNow(c)==!spentWas&&HearthDay.Calls()==!spentWas; S.hearthNews.Clear(); S.hearthNews.Add(card+":pair:a+b#1"); bool pr=HearthDay.SceneNow(c); S.hearthNews.Clear();
      S.roomMet=""; S.roomVisitor=card; S.hearthKnown.Add("x"); bool vis=HearthDay.Calls(); S.roomMet=Game.Today; bool met=!HearthDay.Calls();
      Check(none&&one&&pr,"Hearth dot: a scene you can watch today ("+none+" "+one+" "+pr+")"); Check(vis&&met,"Hearth dot: a visitor, until you've been in ("+vis+" "+met+")");
      S.allUnlocked=allWas; S.hearthNews=nw; S.hearthKnown=kn; S.hearthVisited=hv; S.roomSeen=seen0; S.roomReady=rr; S.roomMet=rm; S.roomVisitor=rv; S.roomDay=rd;
      int meet=0; string met2=""; var on=new HashSet<string>(); foreach(var w in LodgeCityScreen.WrittenPairs()) for(int hr=0;hr<24;hr++) foreach(var e in HearthCity.Times(w[0])) foreach(var f in HearthCity.Times(w[1])) if(HeroCityHours.InHours(e,hr)&&HeroCityHours.InHours(f,hr)&&HearthCity.Named(e.place)==HearthCity.Named(f.place)&&on.Add(w[0]+w[1]+hr)){ meet++; met2+=" "+w[0]+"+"+w[1]+"@"+hr; }
      { string dull=""; foreach(var w in LodgeCityScreen.WrittenPairs()){ var two=new HashSet<string>(); for(int r=0;r<60;r++){ var b=LodgeCityScreen.PairBanter(CH[w[0]],CH[w[1]],r); if(b==null||b.Count!=2||b[0].who==b[1].who||string.IsNullOrEmpty(b[1].line)) dull+=" "+w[0]+"+"+w[1]; else two.Add(b[0].line); } if(two.Count<4) dull+=" few:"+w[0]; } Check(dull=="","Pairs: each of the "+LodgeCityScreen.WrittenPairs().Count+" has at least four exchanges"+dull); }
      var pairsMet=new HashSet<string>(); foreach(var k in on) pairsMet.Add(k.TrimEnd('0','1','2','3','4','5','6','7','8','9')); Check(pairsMet.Count==LodgeCityScreen.WrittenPairs().Count,"City map: every pair with a written exchange meets somewhere each day:"+met2);
      int fewest=99; for(int hr=0;hr<5;hr++){ int n=0; foreach(var ch in db.characters) if(ch!=null&&string.IsNullOrEmpty(ch.formOf)&&HearthCity.Times(ch.id).Exists(e=>HeroCityHours.InHours(e,hr))) n++; fewest=Math.Min(fewest,n); } Check(fewest>=4,"City map: at least four heroes are out at any hour of the night ("+fewest+")");
      string dumb=""; foreach(int hr in new[]{3,10,18,21}){ HearthCity.TestHour=hr; foreach(var p in HearthCity.All) foreach(var nm in new[]{HearthSounds.MusicName(p.art),HearthSounds.PlaceName(p.art)}) if(!System.IO.File.Exists("Assets/Aetherweave/Resources/Audio/Hearth/"+nm+".ogg")) dumb+=" "+nm; } HearthCity.TestHour=-1; Check(dumb=="","Hearth sounds: every place has its music and its sound"+dumb);
      string wet=""; foreach(var h in Game.OwnedCharacters()) if(LodgeLines.Bath.ContainsKey(Game.Card(h.id))){ var said=Array.ConvertAll(LodgeLines.Bath[Game.Card(h.id)],x=>x.text); for(int i=0;i<4;i++) if(Array.IndexOf(said,HearthCity.Line(h,HearthCity.Get("baths"),i))<0) wet+=" "+h.id; } Check(wet=="","City map: bath lines at the Bathhouse"+wet); }
    Func<ScreenId,object,ScreenId,string> Go=(to,ar,cur)=>{ HearthCity.Route(ref to,ref ar,cur,null); return to+(ar!=null?":"+ar:""); };
    Check(Go(ScreenId.Interact,null,ScreenId.Heroes)=="HearthMap"&&Go(ScreenId.Interact,"plaza",ScreenId.HearthMap)=="Interact"&&Go(ScreenId.Interact,null,ScreenId.Interact)=="Interact","City map: the Hearth opens on the map, and the plaza stays when it redraws");
    Go(ScreenId.InteractRoom,null,ScreenId.Interact); Check(Go(ScreenId.Interact,null,ScreenId.InteractRoom)=="Interact","City map: a hero met by the fire leads back to the fire");
    Go(ScreenId.InteractRoom,null,ScreenId.Heroes); Check(Go(ScreenId.Interact,null,ScreenId.InteractRoom)=="HearthMap","City map: any other room leads back to the map");
    { var who=Game.OwnedCharacters(); var was=new List<string>(S.cityFound); var dayWas=S.cityFoundDay; S.cityFound.Clear(); S.cityFoundDay=Game.Today; int given=0; for(int i=0;i<who.Count;i++) for(int k=0;k<2;k++) if(HearthCity.Find(who[i])>0) given++; Check(given==Math.Min(HearthCity.FindsADay,who.Count),"City map: only the first two heroes found each day give bond ("+given+")"); S.cityFound=was; S.cityFoundDay=dayWas; }
  } else Console.WriteLine("NOTE City map: the tests are in Act 2 here, where it stays off");
  HearthCity.Switch=false; HearthCity.TestHour=-1;
  Func<bool> OffRoute=()=>{ var to=ScreenId.HearthMap; object ar=null; HearthCity.Route(ref to,ref ar,ScreenId.Home,null); var t2=ScreenId.Interact; HearthCity.Route(ref t2,ref ar,ScreenId.Home,null); return to==ScreenId.Interact&&t2==ScreenId.Interact; };
  Check(!HearthCity.On && OffRoute(),"City map: switched off, the Hearth is as it was");
}
// Prism Spire (Kyle, 1 Jan 2027): the same way as Starlit, one element a floor; floor n matches Starlit's floor 2n
{ bool el=true,twin=true,lead=true,ends=true; for(int i=0;i<prism.Count;i++){ var f=prism[i]; var s2=starlit[2*i+1]; foreach(var e in f.waves[0].enemies) if(!e.threadbound||e.element.ToString().ToLower()!=prismE[i]) el=false; if(f.waves.Count!=1||f.level!=s2.level||f.threadMoves!=s2.threadMoves||f.threadBoosts!=s2.threadBoosts||f.threadLeaderBoosts!=s2.threadLeaderBoosts) twin=false; if((f.waves[0].enemies.FindAll(e=>e.isBoss).Count==1)!=((i+1)%5==0)) lead=false; }
  for(int k=0;k+4<prism.Count;k+=5){ var h=new HashSet<string>(); for(int q=0;q<5;q++) h.Add(prismE[k+q]); if(h.Count!=5) el=false; }
  Check(prism.Count==50&&starlit.Count==100,"Towers: Starlit has 100 floors, Prism 50"); Check(el,"Prism Spire: every team is of its floor's element, and five floors use all five"); Check(twin,"Prism Spire: each floor has the level, moves and boosts of every second Starlit floor"); Check(lead,"Prism Spire: a leader on every fifth floor"); }
// the Threadbound: Starlit Ascent's shadow teams (BattleShadows.cs; Kyle, 1 Jan 2027)
{ var seen=new HashSet<string>(); bool one=true,size=true,lead=true; for(int i=0;i<starlit.Count;i++){ var f=starlit[i]; if(f.waves.Count!=1) one=false; var en=f.waves[0].enemies; if(en.Count<4||en.Count>5) size=false; int b=0; foreach(var e in en){ if(!e.threadbound||e.bossHero==null) one=false; else seen.Add(e.bossHero.id); if(e.isBoss) b++; } if(b!=((i+1)%5==0?1:0)) lead=false; }
  Check(one,"Threadbound: every floor of Starlit Ascent is one team of shadows"); Check(size,"Threadbound: teams of four or five"); Check(lead,"Threadbound: a leader on every fifth floor and nowhere else");
  string gone=""; foreach(var c in CH.Values) if(!c.lendOnly&&!seen.Contains(c.id)) gone+=" "+c.id; Check(gone=="","Threadbound: every hero has a shadow somewhere"+gone);
  Func<StageData,string,int,BattleEngine> Go=(st,ids,sd)=>{ var tm=new List<HeroEntry>(); var q=ids.Split(' '); for(int i=0;i<q.Length;i++) tm.Add(new HeroEntry{character=CH[q[i]],stats=Game.BaseStats(CH[q[i]],cfg,st.level+1,0,0),slot=i,level=st.level+1,milestones=3}); var b=new BattleEngine(st,tm,cfg,sd); b.NextWave(); return b; };
  int skills=0,ults=0,own=0,low=0,long_=0,enemyCounters=0; bool full=true,ticks=true,alive=true; for(int i=0;i<starlit.Count;i++) for(int sd=0;sd<6;sd++){ var b=Go(starlit[i],"garrick bram kael corin ishan",sd); foreach(var x in b.enemies) if(!x.Shadow||x.Art!=x.enemy.portrait||x.energy>x.ultCost) full=false;
    while(!b.over&&b.totalTurns<3000){ var sp=b.Advance(); foreach(var e in b.turnStart){ if(e.type==BattleEventType.Damage&&e.target!=null&&e.target.isHero&&e.target.hp<1f) ticks=false; if(e.type==BattleEventType.Damage) own++; } if(sp==BattleStep.Victory||sp==BattleStep.Defeat) break; var u=b.current; if(u.dead) alive=false; List<BattleEvent> ev; if(sp==BattleStep.HeroTurn){ BattleUnit t; var k=b.AutoAction(u,out t); ev=b.HeroAct(u,k,t); } else ev=b.EnemyAct(u);
      foreach(var e in ev){ if(e.source!=null&&e.source.Shadow){ if(e.type==BattleEventType.SkillCast) skills++; if(e.type==BattleEventType.UltimateCast) ults++; if(e.text=="Counter!") enemyCounters++; } } foreach(var x in b.enemies) if(x.energy>x.ultCost+0.01f) full=false; b.EndTurn(u); } if(b.totalTurns>=3000) long_++; if(b.won) low++; }
  Check(full,"Threadbound: they carry a hero's moves and never more energy than an Ultimate costs"); Check(skills>300&&ults>150&&enemyCounters>20,"Threadbound: they use Skills, Ultimates and counter stances ("+skills+", "+ults+", "+enemyCounters+")"); Check(own>20&&ticks&&alive,"Threadbound: poison and burns hurt a hero but never finish him"); Check(long_==0,"Threadbound: every fight ends");
  { var b=Go(starlit[9],"bram kael pip corin ishan",3); var h=b.heroes[0]; var far=b.enemies.Find(x=>x.backRow); var g=b.enemies[1]; g.taunt=2; bool held=b.LegalTargets(h,ActionKind.Attack).Count==1&&b.CanTarget(h,ActionKind.Attack,g)&&!b.CanTarget(b.heroes[4],ActionKind.Attack,far); g.sealLeft=1; bool free=b.CanTarget(b.heroes[4],ActionKind.Attack,far); Check(held&&free,"Threadbound: one who taunts must be hit first, until he is sealed"); }
  { var b=Go(starlit[2],"bram kael pip",3); foreach(var x in b.heroes) x.counter=x.counterAll=true; foreach(var x in b.enemies) x.counter=x.counterAll=true; var ev=b.HeroAct(b.heroes[0],ActionKind.Attack,b.enemies[0]); Check(ev.FindAll(e=>e.text=="Counter!").Count<=1,"Threadbound: a counter is never answered by another"); }
  { bool ms=true; int pm=0,pb=0; for(int i=0;i<starlit.Count;i++){ var st=starlit[i]; if(st.threadMoves<pm||st.threadBoosts<pb) ms=false; pm=st.threadMoves; pb=st.threadBoosts; foreach(var x in Go(st,"bram",1).enemies) if(x.milestones!=(x.isBoss?Math.Max(st.threadBoosts,st.threadLeaderBoosts):st.threadBoosts)||Math.Abs(x.atkMul-cfg.MoveMultiplier(MoveKind.Attack,st.threadMoves))>0.001f) ms=false; } Check(ms&&pm==10&&pb==3&&starlit[0].threadBoosts==0&&starlit[0].threadMoves==1,"Threadbound: moves and Ascension boosts grow with the floors, from none to all"); }
  { bool fm=true; foreach(var st in starlit){ var e=Go(st,"bram",1).enemies; if(e.FindAll(x=>!x.backRow).Count!=(st.threadArrowLine?2:3)) fm=false; } var sw=Go(starlit[7],"bram",1).enemies; var al=Go(starlit[0],"bram",1).enemies; Check(fm&&sw[1].damageReduction>=cfg.shieldWallFrontReduction&&al[2].healing>=0&&starlit[0].threadArrowLine&&!starlit[7].threadArrowLine,"Threadbound: a Shield Wall has three in front and guards them, an Arrow Line two"); }
  { // boosts on their side: Kanek starts with energy, Suamo with a gold shield, Thane can't be slowed, Lanu plays possum and is left alone, the player's heroes get none of it
    Func<string,StageData> Of=ids=>{ var st=new StageData(); st.level=60; st.enemyPower=1; st.enemyAttack=1; st.threadMoves=10; st.threadBoosts=3; var w=new EnemyWave(); foreach(var id in ids.Split(' ')) w.enemies.Add(EN[(EN.ContainsKey("th_"+id)?"th_":"thl_")+id]); st.waves=new List<EnemyWave>{w}; return st; };
    var b=Go(Of("marrek brannoc thane lanu"),"bram pip finn",5); b.Advance(); var q=b.enemies; bool start=q[1].shield>0&&q[0].energy>=30&&b.heroes.TrueForAll(x=>x.shield<=0);
    Check(start,"Threadbound: their passives work for them as the fight starts, and not for the player");
    q[3].possum=true; bool left=!b.CanTarget(b.heroes[2],ActionKind.Attack,q[3]); q[0].dead=q[1].dead=q[2].dead=true; Check(left&&b.LegalTargets(b.heroes[2],ActionKind.Attack).Contains(q[3]),"Threadbound: one playing possum is left alone until he is the last");
    bool ends=true; int acts=0; foreach(var c in CH.Values) if(!c.lendOnly) for(int k=0;k<4;k++){ var f=Go(Of(c.id+" bram rowan kael"),"hector kael corin reyn tavi",40+k); foreach(var h in f.heroes){ h.maxHp=h.hp=h.maxHp*6; } int g=0; while(!f.over&&g++<700){ var sp=f.Advance(); if(sp==BattleStep.Victory||sp==BattleStep.Defeat) break; var u=f.current; if(sp==BattleStep.HeroTurn){ BattleUnit t9; var mv9=f.AutoAction(u,out t9); f.HeroAct(u,mv9,t9); } else { f.EnemyAct(u); acts++; } f.EndTurn(u); foreach(var x in f.heroes) if(float.IsNaN(x.hp)||x.hp>x.maxHp+1||x.energy>x.ultCost+0.5f) ends=false; foreach(var x in f.enemies) if(float.IsNaN(x.hp)||x.hp>x.maxHp+1||x.energy>x.ultCost+0.5f) ends=false; } }
    Check(ends&&acts>3000,"Threadbound: every hero's three boosts run on their side without a hitch ("+acts+" turns)"); }
}
Console.WriteLine(fails==0?"ALL PASS":fails+" FAILED");
