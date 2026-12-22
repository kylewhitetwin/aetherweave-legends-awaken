// profile: L, asc (absolute; clamped to rarity max), weapon mode (0 none, 1 signature, 2 generic 4-star), weapon asc, relic rarity (0 none), moves
Func<CharacterData,int,int,int,int,int,int,HeroEntry> Entry=(c,L,asc,wm,wa,rr,mv)=>{
  int ma=c.rarity*3; int A=Math.Min(asc,ma);
  var s=Game.BaseStats(c,cfg,L,A,5); var t=new ModTotals();
  WeaponData w = wm==1 && SIG.ContainsKey(c.id) ? SIG[c.id] : null; if(wm==2) foreach(var gw in WP.Values) if(gw.signatureOwner==null && gw.rarity==4 && gw.CanEquip(c)) { w=gw; break; }
  if(w!=null){ s.atk+=w.Atk(wa); foreach(var m in w.mods) t.Add(m,w.Scale(wa)); }
  if(rr>0){ float k= rr==5?2.1f:rr==4?1.5f:1f; t.Add(new StatMod(ModKind.ATKPct,0.05f*k*1.6f)); t.Add(new StatMod(ModKind.HPPct,0.05f*k)); if(rr>=4) t.Add(new StatMod(ModKind.CritRate,0.04f*k)); if(rr>=5) t.Add(new StatMod(ModKind.DEFPct,0.06f*k)); }
  s.hp=Mathf.RoundToInt(s.hp*(1+t.hpPct)); s.atk=Mathf.RoundToInt(s.atk*(1+t.atkPct)); s.def=Mathf.RoundToInt(s.def*(1+t.defPct)); s.spd+=Mathf.RoundToInt(t.spd);
  return new HeroEntry{character=c,stats=s,mods=t,atkLv=mv,skillLv=mv,ultLv=mv};
};
// named profiles
var P=new Dictionary<string,int[]>{
  {"MAX",new[]{40,15,1,5,5,10}},
  {"NEAR",new[]{40,9,1,2,4,8}},
  {"MID",new[]{35,4,2,1,3,6}},
  {"LOW",new[]{28,1,2,0,0,4}},
  {"OLDMAX",new[]{40,0,0,0,0,10}},
  {"MAXG",new[]{40,15,2,5,5,10}},   // MAX with a generic 4-star class weapon instead of the signature (fair for heroes without one)
};
Func<string[],string,List<HeroEntry>> Team=(ids,p)=>{var q=P[p]; var l=new List<HeroEntry>(); foreach(var id in ids) l.Add(Entry(CH[id],q[0],q[1],q[2],q[3],q[4],q[5])); return l;};
Func<StageData,string[],string,int,int> Rate=(st,ids,p,seed)=>{int w=0; for(int i=0;i<40;i++) if(BattleEngine.Simulate(st,Team(ids,p),cfg,seed+i).won) w++; return w*100/40;};
var A4=new[]{"kael","rowan","marrek","lucien","noct"};
var A4b=new[]{"brannoc","rowan","ishan","lucien","griff"};
var F5=new[]{"durgan","vesper","caelum","elden","tezca"};
var STARTERS=new[]{"pip","bram","hector","rowan","reyn"};
var byEl=new Dictionary<string,string[]>{{"ember",new[]{"kael","griff","bram","durgan","hildergrant"}},{"verdant",new[]{"brannoc","rowan","pip","reyn","elden"}},{"tide",new[]{"marrek","ishan","hector","finn","aurelian"}},{"solar",new[]{"lucien","toma","tezca","bartholomew"}},{"arcane",new[]{"noct","jasper","ozric","caelum","vesper"}}};
string mode=a.Length>0?a[0]:"all";
// milestones: win rate with no milestones vs all three open, on a tower floor tuned so the team without them wins about half
if(mode=="milestones"){
 Func<StageData,List<HeroEntry>,int,int,int[]> RateMs=(st,team0,ms,n)=>{ int w=0,rounds=0; for(int i=0;i<n;i++){ var tm=new List<HeroEntry>(); foreach(var h in team0) tm.Add(new HeroEntry{character=h.character,stats=h.stats,mods=h.mods,atkLv=h.atkLv,skillLv=h.skillLv,ultLv=h.ultLv,milestones=ms}); var r=BattleEngine.Simulate(st,tm,cfg,900+i); if(r.won) w++; rounds+=r.rounds; } return new[]{w*100/n, rounds/n}; };
 var teams=new List<string[]>{ F5, new[]{"bartholomew","hildergrant","aurelian","kemmet","tezca"} };
 foreach(var hid in new[]{"tezca","hildergrant","bartholomew","elden","durgan","caelum","aurelian","vesper","kemmet"}){ var t=new List<string>(A4); t.RemoveAt(hid=="bartholomew"?3:hid=="elden"||hid=="aurelian"?1:hid=="tezca"?1:0); t.Add(hid); teams.Add(t.ToArray()); }
 var mst=starlit[15];
 foreach(var ids in teams){
  var team0=Team(ids,"MAX"); int L=mst.level;
  while(mst.level<150 && RateMs(mst,team0,0,40)[0]>55) mst.level+=2; while(mst.level>5 && RateMs(mst,team0,0,40)[0]<45) mst.level--;
  var r0=RateMs(mst,team0,0,200); var r3=RateMs(mst,team0,3,200);
  int baseL=mst.level; while(mst.level<400 && RateMs(mst,team0,3,60)[0]>=50) mst.level+=2;
  Console.WriteLine(string.Join(",",ids).PadRight(46)+" lv"+baseL+"  none "+r0[0]+"% ("+r0[1]+" rounds)  all three "+r3[0]+"% ("+r3[1]+" rounds)  +"+(r3[0]-r0[0])+"   same 50% at lv"+mst.level+" (enemies +"+((mst.level-baseL)*100/baseL)+"%)");
  mst.level=L; }
}
// heroes: each hero (env HEROES, comma list) swapped into the 4-star team at full progression, on a floor where the
// team with a reference hero (env REF, default caelum) wins about half: win rate with no milestones and with all three,
// and the reference hero's own numbers for comparison. Nothing here names a hero, so it works for any content file.
if(mode=="heroes"){
 string solo=null; bool soloMode=Environment.GetEnvironmentVariable("SOLO")=="1";   // SOLO=1: only the hero being tested gets his milestones
 Func<StageData,List<HeroEntry>,int,int,int> RateH=(st,team0,ms,n)=>{ int w=0; for(int i=0;i<n;i++){ var tm=new List<HeroEntry>(); foreach(var h in team0) tm.Add(new HeroEntry{character=h.character,stats=h.stats,mods=h.mods,atkLv=h.atkLv,skillLv=h.skillLv,ultLv=h.ultLv,milestones=(soloMode&&h.character.id!=solo)?0:ms}); if(BattleEngine.Simulate(st,tm,cfg,900+i).won) w++; } return w*100/n; };
 // the floor level at which the team wins half its fights (higher = stronger team)
 // averaged over the floors in env FLOORS (indexes into the Starlit Spire, default 15), so one floor's enemy elements don't decide it
 var floors=new List<int>(); var fenv=Environment.GetEnvironmentVariable("FLOORS"); if(!string.IsNullOrEmpty(fenv)) foreach(var x in fenv.Split(',')) floors.Add(int.Parse(x)); if(floors.Count==0) floors.Add(15);
 Func<List<HeroEntry>,int,int> Even=(tm,ms)=>{ int sum=0; foreach(var fi in floors){ var st=starlit[Math.Min(fi,starlit.Count-1)]; int L0=st.level, lo=5, hi=400;
  while(hi-lo>2){ int mid=(lo+hi)/2; st.level=mid; if(RateH(st,tm,ms,60)>=50) lo=mid; else hi=mid; } st.level=L0; sum+=lo; } return sum/floors.Count; };
 var list=new List<string>(); var env=Environment.GetEnvironmentVariable("HEROES"); if(!string.IsNullOrEmpty(env)) foreach(var x in env.Split(',')) if(CH.ContainsKey(x.Trim())) list.Add(x.Trim());
 Func<string,string[]> TeamFor=hid=>{ var t=new List<string>(A4); int drop=t.FindIndex(x=>Game.Card(x)==Game.Card(hid)); if(drop<0) drop=t.FindIndex(x=>CH[x].role==CH[hid].role); t.RemoveAt(drop>=0?drop:0); t.Add(hid); return t.ToArray(); };
 Console.WriteLine("Each hero in the 4-star team ("+string.Join(",",A4)+"; his own card or his class swapped out), full progression with a class weapon: the floor level the team wins half at");
 string prof=Environment.GetEnvironmentVariable("PROFILE"); if(string.IsNullOrEmpty(prof)) prof="MAXG";
 foreach(var hid in list){ solo=hid; var tm=Team(TeamFor(hid),prof); int e0=Even(tm,0), e3=Even(tm,3);
  Console.WriteLine((hid+" ("+CH[hid].rarity+"* "+CH[hid].role+")").PadRight(34)+" no milestones lv"+e0+"   all three lv"+e3+"   (+"+((e3-e0)*100/Math.Max(1,e0))+"%)"); }
}
// campaign: the starters (minus Reyn) plus the beginner 4-star with his signature, growing as a real player would
// campaigntune: finds each new stage's level so the expected team wins ~90% (bosses ~75%)
// bannertrial: the Dawnfeather trial team (guests at Trials.Level with signatures, move level 3) on its stage, by stage id
if(mode=="bannertrial"){
 foreach(var sid in new[]{"3-3","3-4","3-5","3-6","4-1"}){ int idx=CAMPN.IndexOf(sid); if(idx<0) continue; var st=CAMP[idx];
  foreach(var L in new[]{25,30,35}){ int w=0; for(int k=0;k<60;k++){ var team=new List<HeroEntry>(); foreach(var id in new[]{"tezca","rowan","kael","lucien"}) team.Add(Entry(CH[id],L,0,1,0,0,3)); if(BattleEngine.Simulate(st,team,cfg,500+k).won) w++; }
   Console.WriteLine(sid+" lv"+L+": "+(w*100/60)+"%"); } }
}
if(mode=="bosspicks"){
 var picks=new[]{"kael","brannoc","marrek","lucien","noct","ishan","griff"};
 var prof=new int[][]{ new[]{0,0,0,0,0,1}, new[]{0,1,0,0,0,2}, new[]{0,2,2,0,0,3}, new[]{0,3,2,1,3,4}, new[]{0,4,2,1,4,5} };
 var plan=new Dictionary<string,int>{{"2-6",20},{"3-3",25},{"3-6",30},{"4-3",34},{"4-6",39},{"5-3",40},{"5-6",40}};
 for(int i=0;i<CAMP.Count;i++){ string id=CAMPN[i]; if(!plan.ContainsKey(id)) continue; var st=CAMP[i]; int ch=int.Parse(id.Substring(0,1))-1; var q=prof[ch]; int L=plan[id]; var line=id+":";
  foreach(var pk in picks){ var team=new List<HeroEntry>(); foreach(var hid in (pk=="lucien"?new[]{"pip","bram","reyn","rowan"}:new[]{"pip","bram","hector","rowan"})) team.Add(Entry(CH[hid],L,q[1],q[2],q[3],q[4],q[5])); team.Add(Entry(CH[pk],L,q[1],1,q[3],q[4],q[5])); int w=0; for(int k=0;k<30;k++) if(BattleEngine.Simulate(st,team,cfg,900+k).won) w++; line+=" "+pk+"="+(w*100/30); }
  Console.WriteLine(line); }
}
if(mode=="campaigntune"){
 var picks=new[]{"kael","brannoc","marrek","lucien","noct","ishan","griff"};
 var prof=new int[][]{ new[]{0,0,0,0,0,1}, new[]{0,1,0,0,0,2}, new[]{0,2,2,0,0,3}, new[]{0,3,2,1,3,4}, new[]{0,4,2,1,4,5} };
 var plan=new Dictionary<string,int>{{"2-5",18},{"2-6",20},{"3-1",21},{"3-2",23},{"3-3",25},{"3-4",26},{"3-5",28},{"3-6",30},{"4-1",31},{"4-2",33},{"4-3",34},{"4-4",36},{"4-5",38},{"4-6",39},{"5-1",40},{"5-2",40},{"5-3",40},{"5-4",40},{"5-5",40},{"5-6",40}};
 Func<StageData,int,int,int[]> Avg=(st,L,ch)=>{ var q=prof[ch]; int tot=0,wv=101; foreach(var pk in picks){ var team=new List<HeroEntry>(); foreach(var id in new[]{"pip","bram","hector","rowan"}) team.Add(Entry(CH[id],L,q[1],q[2],q[3],q[4],q[5])); team.Add(Entry(CH[pk],L,q[1],1,q[3],q[4],q[5])); int w=0; for(int k=0;k<30;k++) if(BattleEngine.Simulate(st,team,cfg,900+k).won) w++; int r=w*100/30; tot+=r; wv=Math.Min(wv,r);} return new[]{tot/picks.Length,wv}; };
 var outs=new List<string>();
 for(int i=0;i<CAMP.Count;i++){ string id=CAMPN[i]; if(!plan.ContainsKey(id)) continue; var st=CAMP[i]; int ch=int.Parse(id.Substring(0,1))-1; int L=plan[id];
  bool boss=false; foreach(var w in st.waves) foreach(var e in w.enemies) if(e.isBoss) boss=true; int target=boss?75:90;
  // binary search the stage's enemy power at its own level
  float lo=0.2f, hi=4f; for(int it=0;it<9;it++){ float mid=(lo+hi)/2; st.enemyPower=mid; if(Avg(st,L,ch)[0]>=target) lo=mid; else hi=mid; }
  st.enemyPower=(float)Math.Round(lo,2); var r=Avg(st,L,ch);
  outs.Add(id+" lv"+st.level+" heroes L"+L+" -> power "+st.enemyPower.ToString("0.00")+"  avg "+r[0]+"% worst "+r[1]+"%"+(boss?" (boss)":"")); Console.WriteLine(outs[outs.Count-1]); }
 Console.WriteLine("POWERS "+string.Join(",",outs.ConvertAll(x=>x.Split(' ')[0]+"="+x.Split(new[]{"power "},StringSplitOptions.None)[1].Split(' ')[0]).ToArray()));
}
if(mode=="campaign"){
 var picks=new[]{"kael","brannoc","marrek","lucien","noct","ishan","griff"};
 // per chapter: level offset, ascension, starter weapon mode, weapon asc, relic rarity, move level
 var prof=new int[][]{ new[]{1,0,0,0,0,1}, new[]{1,1,0,0,0,2}, new[]{1,2,2,0,0,3}, new[]{0,3,2,1,3,4}, new[]{-99,4,2,1,4,5} };
 for(int i=0;i<CAMP.Count;i++){ if(!CAMPN[i].Contains("-")) continue; var st=CAMP[i];
  int ch=int.Parse(CAMPN[i].Substring(0,1))-1; var q=prof[ch]; int L=q[0]==-99?40:Math.Min(40,Math.Max(1,st.level+q[0]));
  int tot=0; var worst=""; int wv=101;
  foreach(var pk in picks){ var team=new List<HeroEntry>(); foreach(var id in new[]{"pip","bram","hector","rowan"}) team.Add(Entry(CH[id],L,q[1],q[2],q[3],q[4],q[5])); team.Add(Entry(CH[pk],L,q[1],1,q[3],q[4],q[5]));
   int w=0; for(int k=0;k<40;k++) if(BattleEngine.Simulate(st,team,cfg,700+k).won) w++; int r=w*100/40; tot+=r; if(r<wv){wv=r;worst=pk;} }
  Console.WriteLine(CAMPN[i].PadRight(4)+" lv"+st.level+" heroes L"+L+": avg "+(tot/picks.Length)+"%  worst "+worst+" "+wv+"%");
 }
}
if(mode=="towers"||mode=="all"){
foreach(var pair in new[]{"starlit","prism"}){
 var list= pair=="starlit"?starlit:prism; var els= pair=="starlit"?starlitE:prismE;
 var outL=new List<string>();
 for(int f=0;f<list.Count;f++){ var ids= pair=="starlit"?A4:byEl[els[f]]; var st=list[f];
   if(a.Length>1 && a[1]=="late" && f>=19){ while(st.level<90 && Rate(st,ids,"MAX",700)>=(f==24?88:92) && Rate(st,ids,"NEAR",300)>=(f==24?20:50)) st.level++; while(Rate(st,ids,"MAX",700)<(f==24?85:90)) st.level--; }
   if(a.Length>1 && a[1]=="fit"){
     float top= pair=="starlit"?0.26f:0.2f;
     st.level=Mathf.RoundToInt(st.level*(1+top*Mathf.Pow(f/24f,1.3f)));
     while(st.level>5 && Rate(st,ids,"MAX",700)<(f<20?95:85)) st.level--;
   }
   outL.Add(st.level.ToString());
   Console.WriteLine(pair+" F"+(f+1)+" "+els[f]+" lv"+st.level+"  MAX="+Rate(st,ids,"MAX",700)+" NEAR="+Rate(st,ids,"NEAR",300)+" MID="+Rate(st,ids,"MID",300)+" LOW="+Rate(st,ids,"LOW",300)+" OLDMAX(aw6-equiv)="+Rate(st,ids,"OLDMAX",300));}
 Console.WriteLine("LEVELS "+pair+" "+string.Join(",",outL.ToArray()));}
}
if(mode=="trials"||mode=="all"){
 for(int i=0;i<trials.Count;i++) Console.WriteLine("trial "+trialN[i]+" lv"+trials[i].level+" starters LOW="+Rate(trials[i],STARTERS,"LOW",100)+" MID="+Rate(trials[i],STARTERS,"MID",100)+" | 5star LOW="+Rate(trials[i],F5,"LOW",100)+" MID="+Rate(trials[i],F5,"MID",100));
}
if(mode=="dungeon"||mode=="all"){
 int days=a.Length>1?int.Parse(a[1]):60;
 if(a.Length>2){ var ls=a[2].Split(','); for(int i=0;i<ls.Length&&i<dfl.Count;i++) dfl[i][0]=int.Parse(ls[i]); }
 var profs=a.Length>3?a[3].Split(','):new[]{"MAX","NEAR","MID","LOW"};
 foreach(var prof in profs){
  var tset=a.Length>4? Array.ConvertAll(a[4].Split(';'),x=>x.Split(',')) : new[]{F5,A4};
  foreach(var ids in tset){
   var hist=new int[11]; double avgFloor=0;
   for(int day=0;day<days;day++){
     var rng=new System.Random(1000+day*7);
     var team=Team(ids,prof); var hp=new float[team.Count]; var en=new float[team.Count]; for(int i=0;i<hp.Length;i++){hp[i]=1;en[i]=-1;}
     var bl=new List<int>(); int cleared=0;
     for(int f=0;f<dfl.Count;f++){
       var fl=dfl[f]; var st=new StageData(); st.level=fl[0]; st.waves=new List<EnemyWave>();
       var pool=new List<EnemyData>(); foreach(var e in dpool) if(e.tier>=fl[1]&&e.tier<=fl[2]) pool.Add(e);
       for(int w=0;w<fl[3];w++){var wave=new EnemyWave(); for(int k=0;k<fl[4];k++) wave.enemies.Add(pool[rng.Next(pool.Count)]); st.waves.Add(wave);}
       if(dboss[f]!=null){var last=st.waves[st.waves.Count-1].enemies; if(last.Count>=3) last[1]=dboss[f]; else last.Add(dboss[f]);}
       var entries=new List<HeroEntry>();
       var map=new List<int>();
       for(int i=0;i<team.Count;i++){ if(hp[i]<=0) continue; var e0=team[i]; var e=new HeroEntry{character=e0.character,stats=new HeroStats{hp=e0.stats.hp,atk=e0.stats.atk,def=e0.stats.def,spd=e0.stats.spd},atkLv=e0.atkLv,skillLv=e0.skillLv,ultLv=e0.ultLv,mods=new ModTotals()};
         var m=e0.mods; e.mods.critRate=m.critRate; e.mods.critDamage=m.critDamage; e.mods.startEnergy=m.startEnergy; e.mods.skillPower=m.skillPower; e.mods.ultPower=m.ultPower; e.mods.healing=m.healing; e.mods.damageReduction=m.damageReduction;
         int n;
         n=bl.FindAll(x=>x==0).Count; e.stats.atk=Mathf.RoundToInt(e.stats.atk*(1+0.15f*n));
         n=bl.FindAll(x=>x==1).Count; e.stats.def=Mathf.RoundToInt(e.stats.def*(1+0.15f*n)); e.stats.hp=Mathf.RoundToInt(e.stats.hp*(1+0.10f*n));
         n=bl.FindAll(x=>x==2).Count; e.stats.spd+=8*n;
         e.mods.critRate+=0.10f*bl.FindAll(x=>x==3).Count; e.mods.critDamage+=0.30f*bl.FindAll(x=>x==4).Count; e.mods.startEnergy+=30*bl.FindAll(x=>x==5).Count;
         e.mods.skillPower+=0.2f*bl.FindAll(x=>x==8).Count; e.mods.ultPower+=0.2f*bl.FindAll(x=>x==9).Count; e.mods.damageReduction+=0.1f*bl.FindAll(x=>x==10).Count; e.mods.healing+=0.25f*bl.FindAll(x=>x==11).Count;
         e.hpStart=hp[i]; e.energyStart=en[i]; entries.Add(e); map.Add(i);}
       if(entries.Count==0) break;
       BattleEngine b; var r=BattleEngine.Simulate(st,entries,cfg,day*31+f,out b);
       for(int j=0;j<map.Count;j++){ var u=b.heroes[j]; hp[map[j]]= u.dead?0:Mathf.Clamp01(u.hp/u.maxHp); en[map[j]]=u.dead?0:u.energy; }
       if(!r.won) break;
       cleared++;
       // blessing: offer 3 random of 12, pick by need
       var all=new List<int>(); for(int k=0;k<12;k++) all.Add(k); var offer=new List<int>(); for(int k=0;k<3;k++){int q=rng.Next(all.Count); offer.Add(all[q]); all.RemoveAt(q);}
       int dead=0; float avg=0; for(int i=0;i<hp.Length;i++){ if(hp[i]<=0) dead++; avg+=hp[i]; } avg/=hp.Length;
       int pick=offer[0];
       if(dead>0 && offer.Contains(7)) pick=7; else if(avg<0.6f && offer.Contains(6)) pick=6; else { foreach(var pr in new[]{0,10,1,9,8,4,3,2,5,11,6,7}) if(offer.Contains(pr)){pick=pr;break;} }
       if(pick==6){ for(int i=0;i<hp.Length;i++) if(hp[i]>0) hp[i]=Math.Min(1,hp[i]+0.4f);} else if(pick==7){ bool any=false; for(int i=0;i<hp.Length;i++) if(hp[i]<=0){hp[i]=0.5f;en[i]=-1;any=true;} if(!any) for(int i=0;i<hp.Length;i++) hp[i]=Math.Min(1,hp[i]+0.2f);} else bl.Add(pick);
     }
     hist[cleared]++; avgFloor+=cleared;
   }
   Console.WriteLine("dungeon "+prof+" "+string.Join(",",ids).PadRight(40)+" avg floors "+(avgFloor/days).ToString("0.0")+"  clear10="+(hist[10]*100/days)+"%  hist="+string.Join(",",Array.ConvertAll(hist,x=>x.ToString())));
  }
 }
}
if(mode=="classes"){
 int lv=a.Length>1?int.Parse(a[1]):40; string prof=a.Length>2?a[2]:"MID";
 var st=starlit[18]; st.level=lv; // a mixed late floor
 var st2=prism[20]; st2.level=lv;
 var res=new List<string>();
 foreach(var c in CH.Values){
   var ids=new[]{"hector","rowan","pip","bram",c.id};
   if(Array.IndexOf(new[]{"hector","rowan","pip","bram"},c.id)>=0) ids=new[]{"hector","rowan","pip","bram","reyn"};
   int w=0,n=60; double share=0;
   foreach(var s0 in new[]{st,st2}) for(int i=0;i<n/2;i++){ BattleEngine b; var r=BattleEngine.Simulate(s0,Team(ids,prof),cfg,4000+i,out b); if(r.won) w++; float tot=0,mine=0; foreach(var h in b.heroes){tot+=h.damageDealt; if(h.hero==c) mine=h.damageDealt;} share+=tot>0?mine/tot:0; }
   res.Add(c.rarity+"* "+ClassInfo.Name(c.Class).PadRight(11)+c.id.PadRight(12)+" win="+(w*100/n)+"%  dmgShare="+(share/n*100).ToString("0"));
 }
 res.Sort(); foreach(var r in res) Console.WriteLine(r);
}
if(mode=="heal"){
 Func<string[],int,List<HeroEntry>> Plain=(ids,L)=>{var l=new List<HeroEntry>(); foreach(var id in ids) l.Add(Entry(CH[id],L,0,0,0,0,1)); return l;};
 Func<StageData,string[],int,int> PR=(st,ids,L)=>{int w=0; for(int i=0;i<40;i++) if(BattleEngine.Simulate(st,Plain(ids,L),cfg,500+i).won) w++; return w*100/40;};
 Func<StageData,string[],int> MinL=(st,ids)=>{ for(int L=1;L<=40;L++) if(PR(st,ids,L)>=80) return L; return 99; };
 var pairs=new List<string[][]>{
  new[]{new[]{"pip","bram","hector","rowan","reyn"}, new[]{"pip","bram","hector","jasper","reyn"}, new[]{"pip","bram","hector","finn","reyn"}},
  new[]{new[]{"durgan","vesper","caelum","elden","tezca"}, new[]{"durgan","vesper","caelum","bartholomew","tezca"}, new[]{"durgan","vesper","caelum","hildergrant","tezca"}},
 };
 var labels=new[]{"Starters","5-star"};
 for(int p=0;p<pairs.Count;p++){
  Console.WriteLine("== CAMPAIGN/EVENT ("+labels[p]+", no gear) lowest level for 80% wins: healer | no healer (+guardian/specialist) | no healer (+duelist/specialist)");
  for(int i=0;i<CAMP.Count;i++){ var r=new List<string>(); foreach(var tm in pairs[p]){ int m=MinL(CAMP[i],tm); r.Add(m==99?">40":m.ToString()); } Console.WriteLine("  "+CAMPN[i].PadRight(5)+" lv"+CAMP[i].level+": "+string.Join(" | ",r.ToArray())); }
 }
 var tw=new Dictionary<string,string[][]>{
  {"starlit",new[]{new[]{"kael","rowan","marrek","lucien","noct"},new[]{"kael","ishan","marrek","lucien","noct"},new[]{"kael","griff","marrek","lucien","noct"}}},
 };
 foreach(var prof in new[]{"MID","NEAR","MAX"}){
  var r=new List<string>();
  foreach(var tm in tw["starlit"]){ int best=0; for(int f=0;f<starlit.Count;f++){ if(Rate(starlit[f],tm,prof,900)>=70) best=f+1; else break; } r.Add(best.ToString()); }
  Console.WriteLine("STARLIT "+prof+" floors cleared in a row (70%+): healer "+r[0]+" | no healer (+controller) "+r[1]+" | no healer (+afflictor) "+r[2]);
 }
 // prism: verdant and tide floors with and without healers
 var prV=new[]{"brannoc","rowan","pip","reyn","elden"}; var prVn=new[]{"brannoc","pip","reyn"};
 var prT=new[]{"marrek","ishan","hector","finn","aurelian"}; var prTn=new[]{"marrek","ishan","hector","finn"};
 foreach(var prof in new[]{"MID","NEAR","MAX"}){
  var line="PRISM "+prof+": ";
  for(int f=0;f<prism.Count;f++){ var e=prismE[f]; if(e!="verdant"&&e!="tide") continue; var a1=e=="verdant"?prV:prT; var a2=e=="verdant"?prVn:prTn; line+="F"+(f+1)+e.Substring(0,1)+" "+Rate(prism[f],a1,prof,900)+"/"+Rate(prism[f],a2,prof,900)+"  "; }
  Console.WriteLine(line+"(healer/no healer)");
 }
 foreach(var prof in new[]{"MAX","NEAR","MID","LOW"}){
  foreach(var tm in new[]{pairs[1][0],pairs[1][1],pairs[1][2]}){
   var hist=new int[11]; double avg=0; int days=60;
   for(int day=0;day<days;day++){
     var rng=new System.Random(1000+day*7); var team=Team(tm,prof); var hp=new float[team.Count]; var en=new float[team.Count]; for(int i=0;i<hp.Length;i++){hp[i]=1;en[i]=-1;}
     var bl=new List<int>(); int cleared=0;
     for(int f=0;f<dfl.Count;f++){
       var fl=dfl[f]; var st=new StageData(); st.level=fl[0]; st.waves=new List<EnemyWave>();
       var pool=new List<EnemyData>(); foreach(var e in dpool) if(e.tier>=fl[1]&&e.tier<=fl[2]) pool.Add(e);
       for(int w=0;w<fl[3];w++){var wave=new EnemyWave(); for(int k=0;k<fl[4];k++) wave.enemies.Add(pool[rng.Next(pool.Count)]); st.waves.Add(wave);}
       if(dboss[f]!=null){var last=st.waves[st.waves.Count-1].enemies; if(last.Count>=3) last[1]=dboss[f]; else last.Add(dboss[f]);}
       var entries=new List<HeroEntry>(); var map=new List<int>();
       for(int i=0;i<team.Count;i++){ if(hp[i]<=0) continue; var e0=team[i]; var e=new HeroEntry{character=e0.character,stats=new HeroStats{hp=e0.stats.hp,atk=e0.stats.atk,def=e0.stats.def,spd=e0.stats.spd},atkLv=e0.atkLv,skillLv=e0.skillLv,ultLv=e0.ultLv,mods=e0.mods};
         int n=bl.FindAll(x=>x==0).Count; e.stats.atk=Mathf.RoundToInt(e.stats.atk*(1+0.15f*n));
         e.hpStart=hp[i]; e.energyStart=en[i]; entries.Add(e); map.Add(i);}
       if(entries.Count==0) break;
       BattleEngine b; var r=BattleEngine.Simulate(st,entries,cfg,day*31+f,out b);
       for(int j=0;j<map.Count;j++){ var u=b.heroes[j]; hp[map[j]]=u.dead?0:Mathf.Clamp01(u.hp/u.maxHp); en[map[j]]=u.dead?0:u.energy; }
       if(!r.won) break; cleared++;
       var all=new List<int>(); for(int k=0;k<12;k++) all.Add(k); var offer=new List<int>(); for(int k=0;k<3;k++){int q=rng.Next(all.Count); offer.Add(all[q]); all.RemoveAt(q);}
       int dead=0; float av=0; for(int i=0;i<hp.Length;i++){ if(hp[i]<=0) dead++; av+=hp[i]; } av/=hp.Length;
       int pick=offer[0]; if(dead>0&&offer.Contains(7)) pick=7; else if(av<0.6f&&offer.Contains(6)) pick=6; else if(offer.Contains(0)) pick=0;
       if(pick==6){ for(int i=0;i<hp.Length;i++) if(hp[i]>0) hp[i]=Math.Min(1,hp[i]+0.4f);} else if(pick==7){ bool any=false; for(int i=0;i<hp.Length;i++) if(hp[i]<=0){hp[i]=0.5f;en[i]=-1;any=true;} if(!any) for(int i=0;i<hp.Length;i++) hp[i]=Math.Min(1,hp[i]+0.2f);} else bl.Add(pick);
     }
     hist[cleared]++; avg+=cleared;
   }
   Console.WriteLine("DUNGEON "+prof+" "+(tm[3]).PadRight(12)+" avg floors "+(avg/days).ToString("0.0")+"  clear10="+(hist[10]*100/days)+"%");
  }
 }
}
if(mode=="fit2"){
 var baseS=new[]{8,10,11,13,15,17,19,20,22,24,26,28,29,31,33,35,37,38,40,42,44,46,47,49,51};
 var baseP=new[]{10,11,13,14,16,17,19,20,22,24,25,27,28,30,31,33,34,36,37,39,41,42,44,45,45};
 var sComps=new[]{new[]{"kael","rowan","marrek","lucien","noct"},new[]{"kael","ishan","marrek","lucien","noct"},new[]{"brannoc","rowan","ishan","griff","marrek"}};
 foreach(var pair in new[]{"starlit","prism"}){
  var list= pair=="starlit"?starlit:prism; var els= pair=="starlit"?starlitE:prismE; var bl= pair=="starlit"?baseS:baseP; var outL=new List<string>();
  for(int f=0;f<list.Count;f++){
   var comps= pair=="starlit"?sComps:new[]{byEl[els[f]]};
   Func<string,int,int> Avg=(prof,seed)=>{int t=0; foreach(var c in comps) t+=Rate(list[f],c,prof,seed); return t/comps.Length;};
   var st=list[f];
   st.level=Mathf.RoundToInt(bl[f]*(1+(pair=="starlit"?0.26f:0.2f)*Mathf.Pow(f/24f,1.3f)));
   if(pair=="prism"&&els[f]=="solar") st.level=Mathf.RoundToInt(st.level*0.85f);
   if(f>=19) while(st.level<90 && Avg("MAX",700)>=92 && Avg("NEAR",300)>=(f==24?30:50)) st.level++;
   while(st.level>5 && Avg("MAX",700)<(f<19?95:(f==24?85:88))) st.level--;
   outL.Add(st.level.ToString());
   Console.WriteLine(pair+" F"+(f+1)+" "+els[f]+" lv"+st.level+" MAX="+Avg("MAX",700)+" NEAR="+Avg("NEAR",300)+" MID="+Avg("MID",300)+" LOW="+Avg("LOW",300));
  }
  Console.WriteLine("LEVELS "+pair+" "+string.Join(",",outL.ToArray()));
 }
}
