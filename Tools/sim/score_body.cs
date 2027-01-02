// The scorecard (balance plan, step 1): every campaign fight, tower floor, event mission and hero against the plan's goals.
// Run it with Tools/sim/score.sh. Results are tab-separated lines; score_report.py turns them into the scorecard.
string mode=a.Length>0?a[0]:"campaign"; int part=0,parts=1; { var pe=Environment.GetEnvironmentVariable("AW_PART"); if(!string.IsNullOrEmpty(pe)){ var q=pe.Split('/'); part=int.Parse(q[0]); parts=int.Parse(q[1]); } }
int RUNS=60; { var re=Environment.GetEnvironmentVariable("RUNS"); if(!string.IsNullOrEmpty(re)) RUNS=int.Parse(re); }
const int LONG=3000;   // turns: far past any real fight, so a fight that drags on shows as long, not as lost
var inv=System.Globalization.CultureInfo.InvariantCulture;
// a hero as a player would have him. climb: the share of the whole Ascension climb (through his stars up to 5-star +15).
// wm: 0 no weapon, 1 his signature (a generic 4-star when he has none), 2 a generic 4-star. rr: the relic's stars. mv: move level
Func<CharacterData,int,float,int,int,int,int,HeroEntry> Make=(c,L,climb,wm,wa,rr,mv)=>{
  int left,tier; BattleConfig.ClimbTo(c.rarity,Mathf.RoundToInt(BattleConfig.ClimbRanks*Mathf.Clamp01(climb)),out tier,out left);
  var s=Game.BaseStats(c,cfg,L,left,5,tier); var t=new ModTotals();
  WeaponData w=wm==1&&SIG.ContainsKey(c.id)?SIG[c.id]:null; if(w==null&&wm>0) foreach(var gw in WP.Values) if(gw.signatureOwner==null&&gw.rarity==4&&gw.CanEquip(c)){ w=gw; break; }
  if(w!=null){ s=w.Arm(s,wa); foreach(var m in w.mods) t.Add(m,w.Scale(wa)); }
  if(rr>0){ float k=rr==5?2.1f:rr==4?1.5f:1f; t.Add(new StatMod(ModKind.ATKPct,0.05f*k*1.6f)); t.Add(new StatMod(ModKind.HPPct,0.05f*k)); if(rr>=4) t.Add(new StatMod(ModKind.CritRate,0.04f*k)); if(rr>=5) t.Add(new StatMod(ModKind.DEFPct,0.06f*k)); }
  s.hp=Mathf.RoundToInt(s.hp*(1+t.hpPct)); s.atk=Mathf.RoundToInt(s.atk*(1+t.atkPct)); s.def=Mathf.RoundToInt(s.def*(1+t.defPct)); s.spd+=Mathf.RoundToInt(t.spd);
  return new HeroEntry{character=c,stats=s,mods=t,atkLv=mv,skillLv=mv,ultLv=mv,milestones=Ascension.Milestones(c.rarity,tier,left),level=L};
};
Func<string[],int,float,int,int,int,int,List<HeroEntry>> Squad=(ids,L,cl,wm,wa,rr,mv)=>{ var l=new List<HeroEntry>(); foreach(var id in ids) l.Add(Make(CH[id],L,cl,wm,wa,rr,mv)); return l; };
// [win %, average rounds, average heroes lost, longest]
Func<StageData,Func<List<HeroEntry>>,int,int,float[]> Fight=(st,team,n,seed)=>{ int w=0,rd=0,dh=0,mx=0; for(int k=0;k<n;k++){ var r=BattleEngine.Simulate(st,team(),cfg,seed+k,LONG); if(r.won) w++; rd+=r.rounds; dh+=r.heroDeaths; mx=Math.Max(mx,r.rounds); } return new[]{w*100f/n,rd/(float)n,dh/(float)n,mx}; };
// the teams: the story's own, four other everyday mixes (each class gets a turn, one has no healer, one no guardian), and five 5-stars
var TEAMN=new[]{"story","no-healer","no-guardian","mixed","tricky","five-star"};
var TEAMS=new[]{ new[]{"pip","bram","hector","rowan","kael"}, new[]{"pip","hector","finn","tzayul","reyn"}, new[]{"bram","renzo","jasper","ozric","finn"}, new[]{"garrick","corin","tavi","cuica","ishan"}, new[]{"ollin","renzo","griff","noct","breno"}, new[]{"durgan","vesper","caelum","elden","tezca"} };
// a fight where the story puts a hero in the team (StageData.requiredHero): he takes the place of his own card, else of a hero of his class, else of the last one.
// His build is the path's, which is also what the game lends (StageRules.LoanEntry); a duel's hero likewise.
// env IDS="6-17,4-19": only these campaign fights (campaign, fit). env LOAN=1 (or 2, 3): every team borrows that fight's first (second, third) optional trial fighter.
var onlyIds=new HashSet<string>((Environment.GetEnvironmentVariable("IDS")??"").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries)); int loanN; int.TryParse(Environment.GetEnvironmentVariable("LOAN")??"0",out loanN);
Func<string,string> Joins=id=>{ if(REQ.ContainsKey(id)) return REQ[id]; if(loanN<1) return null; var q=CAMP[CAMPN.IndexOf(id)]; return q.loans.Count<1?null:q.loans[Math.Min(loanN,q.loans.Count)-1]; };
Func<string,string[],string[]> With=(id,ids)=>{ var jn=Joins(id); if(jn==null||Array.IndexOf(ids,jn)>=0) return ids; var h=CH[jn]; var l=(string[])ids.Clone(); int at=Array.FindIndex(l,x=>CH[x].FormGroup==h.FormGroup); if(at<0) at=Array.FindIndex(l,x=>CH[x].Class==h.Class); l[at<0?l.Length-1:at]=h.id; return l; };
Func<StageData,bool> HasBoss=st=>{ foreach(var w in st.waves) foreach(var e in w.enemies) if(e.isBoss) return true; return false; };
Func<float,string> F=v=>v.ToString("0.0",inv);
if(mode=="campaign"){
 int n=-1; for(int i=0;i<CAMP.Count;i++){ var st=CAMP[i]; var id=CAMPN[i]; int ch; if(st.waves.Count==0 || (onlyIds.Count>0 && !onlyIds.Contains(id)) || !id.Contains("-") || !int.TryParse(id.Split('-')[0],out ch)) continue; n++; if(n%parts!=part) continue;
  var p=PATH[Math.Min(PATH.Length,ch)-1]; int L=Math.Min(cfg.maxLevel,st.level+1); var solo=SOLO.ContainsKey(id)?SOLO[id]:null;
  var line="C\t"+id+"\t"+(solo!=null?"duel":HasBoss(st)?"boss":"normal")+"\t"+st.level+"\t"+L;
  if(solo!=null){ var r=Fight(st,()=>Squad(new[]{solo},L,p[0],(int)p[1],(int)p[2],(int)p[3],(int)p[4]),RUNS,700); line+="\t"+solo+"="+F(r[0])+","+F(r[1])+","+F(r[2])+","+F(r[3]); }
  else for(int t=0;t<TEAMS.Length;t++){ var ids=With(id,TEAMS[t]); var r=Fight(st,()=>Squad(ids,L,p[0],(int)p[1],(int)p[2],(int)p[3],(int)p[4]),RUNS,700); line+="\t"+TEAMN[t]+"="+F(r[0])+","+F(r[1])+","+F(r[2])+","+F(r[3]); }
  if(solo==null){ var r=Fight(st,()=>Squad(With(id,TEAMS[5]),cfg.maxLevel,1f,1,5,5,10),RUNS,700); line+="\tbest="+F(r[0])+","+F(r[1])+","+F(r[2])+","+F(r[3]); }
  Console.WriteLine(line); }
}
// each hero in turn joins three different teams of four; his score is how strong the enemies can be before the team wins only half
// its fights, over four mixed waves of different elements. score_report.py turns that into 100 = the middle hero.
if(mode=="heroes"){
 int L=40; { var le=Environment.GetEnvironmentVariable("LEVEL"); if(!string.IsNullOrEmpty(le)) L=int.Parse(le); } float cl=0.5f; { var ce=Environment.GetEnvironmentVariable("CLIMB"); if(!string.IsNullOrEmpty(ce)) cl=float.Parse(ce,inv); }
 var shells=new[]{ new[]{"lucien","rowan","pip","kael"}, new[]{"garrick","toma","finn","noct"}, new[]{"corin","reyn","jasper","tavi"} }; var spare=new Dictionary<string,string>{{"lucien","brannoc"},{"rowan","renzo"},{"pip","bram"},{"kael","xico"},{"garrick","thane"},{"toma","cuica"},{"finn","xico"},{"noct","lanu"},{"corin","kusi"},{"reyn","ozric"},{"jasper","marrek"},{"tavi","pizo"}};
 var waves=new[]{ new[]{new[]{"thornboar","gloommoth","reefjaw"},new[]{"direwolf","sungolem","gloommoth"}}, new[]{new[]{"reefjaw","cinderbat","reefjaw"},new[]{"stormdrake","cinderbat"}}, new[]{new[]{"ironshod_boar","ironshod_badger","warhound_tracker"},new[]{"ironshod_ram","ironshod_captain"}}, new[]{new[]{"sungolem","mossling"},new[]{"ev_golem"}} };
 var fights=new List<StageData>(); foreach(var ws in waves){ var st=new StageData(); st.level=L; st.waves=new List<EnemyWave>(); foreach(var w in ws){ var ew=new EnemyWave(); foreach(var e in w) ew.enemies.Add(EN[e]); st.waves.Add(ew); } fights.Add(st); }
 // env MODS="id:hp:atk,..." tries stat changes on top of his own (hpMod, atkMod); ONLY=1 measures just those heroes
 var modOf=new Dictionary<string,StatModifiers>(); var only=new HashSet<string>(); { var me=Environment.GetEnvironmentVariable("MODS"); if(!string.IsNullOrEmpty(me)) foreach(var m in me.Split(',')){ var q=m.Split(':'); var o=CH[q[0]].statModifiers??new StatModifiers(); modOf[q[0]]=new StatModifiers{hp=o.hp*float.Parse(q[1],inv),atk=o.atk*float.Parse(q[2],inv),def=o.def,speedBonus=o.speedBonus}; only.Add(q[0]); } }
 if(Environment.GetEnvironmentVariable("ONLY")!="1") foreach(var kv in modOf) CH[kv.Key].statModifiers=kv.Value;   // the whole cast with the changes in
 bool just=Environment.GetEnvironmentVariable("ONLY")=="1"; int hn=-1; foreach(var c in CH.Values){ if(c.lendOnly) continue; if(just&&!only.Contains(c.id)) continue; hn++; if(hn%parts!=part) continue; var was=c.statModifiers; if(just&&modOf.ContainsKey(c.id)) c.statModifiers=modOf[c.id]; var line="H\t"+c.id+"\t"+c.rarity+"\t"+ClassInfo.Name(c.Class); 
  foreach(var sh in shells){ float sum=0; foreach(var st in fights){ var ids=new List<string>(); foreach(var x in sh) ids.Add(Game.Card(x)==Game.Card(c.id)?spare[x]:x); ids.Add(c.id); var arr=ids.ToArray();
    float lo=0.2f,hi=12f; for(int it=0;it<9;it++){ float mid=Mathf.Sqrt(lo*hi); st.enemyPower=st.enemyAttack=mid; if(Fight(st,()=>Squad(arr,L,cl,2,2,4,7),40,4000)[0]>=50f) lo=mid; else hi=mid; } sum+=(float)Math.Log(lo); }
   line+="\t"+(sum/fights.Count).ToString("0.0000",inv); }
  c.statModifiers=was; Console.WriteLine(line); }
}
// towers and the Depths (owner, 27 Dec: "the whole game", "a real climb"): each floor is fought at its own level by the build a
// player has there. Levels past the campaign (Act 2, to 100) use a guessed build that keeps growing at the Act 1 pace.
Func<int,float[]> PathAt=L=>{ int ch=Math.Max(1,(L+4)/5); if(ch<=PATH.Length) return PATH[ch-1]; var q=PATH[PATH.Length-1]; int x=ch-PATH.Length;
  return new[]{Math.Min(1f,q[0]+0.04f*x),q[1],Math.Min(5f,q[2]+x/4),x>=4?5f:q[3],Math.Min(10f,q[4]+x/2)}; };
var TWEL=new Dictionary<string,string[]>{{"ember",new[]{"kael","griff","bram","corin","garrick"}},{"verdant",new[]{"thane","rowan","pip","reyn","xico"}},{"tide",new[]{"marrek","ishan","hector","finn","pizo"}},{"solar",new[]{"lucien","toma","tavi","renzo","kesh"}},{"arcane",new[]{"noct","lumen","jasper","ozric","ollin"}}};
// two more teams of each element: one with a 5-star, one of only what a newer player has
var TWEL2=new Dictionary<string,string[]>{{"ember",new[]{"garrick","durgan","corin","cuica","griff"}},{"verdant",new[]{"lin","xico","elden","nilo","tzayul"}},{"tide",new[]{"brannoc","pizo","ari","aurelian","ishan"}},{"solar",new[]{"bartholomew","tavi","tezca","renzo","kesh"}},{"arcane",new[]{"caelum","ollin","kusi","vesper","lumen"}}};
var TWEL3=new Dictionary<string,string[]>{{"ember",new[]{"bram","garrick","griff","cuica","corin"}},{"verdant",new[]{"thane","pip","breno","tzayul","rowan"}},{"tide",new[]{"hector","brannoc","finn","marrek","ishan"}},{"solar",new[]{"tezca_prince","lucien","toma","renzo","kesh"}},{"arcane",new[]{"ollin","noct","jasper","lanu","kusi"}}};
// every floor: [name, kind, stage samples, teams]. A Depths floor is drawn fresh each day, so it is six days' draws.
var TF=new List<object[]>();
foreach(var tw in new[]{"starlit","prism"}){ var fl=tw=="starlit"?starlit:prism; var fe=tw=="starlit"?starlitE:prismE; for(int i=0;i<fl.Count;i++){
  var tms=tw=="prism"&&TWEL.ContainsKey(fe[i])?new[]{TWEL[fe[i]],TWEL2[fe[i]],TWEL3[fe[i]]}:new[]{TEAMS[0],TEAMS[1],TEAMS[2],TEAMS[3],TEAMS[4]};
  TF.Add(new object[]{tw+" "+(i+1),(i+1)%5==0?"boss":"normal",new[]{fl[i]},tms}); } }
for(int f=0;f<dfl.Count;f++){ var q=dfl[f]; var days=new List<StageData>(); for(int day=0;day<6;day++){ var rng=new System.Random(1000*f+day);
  var pool=new List<EnemyData>(); foreach(var e in dpool) if(!e.isBoss&&e.tier>=q[1]&&e.tier<=q[2]) pool.Add(e); if(pool.Count==0) foreach(var e in dpool) if(!e.isBoss) pool.Add(e);
  var st=new StageData(); st.level=q[0]; st.enemyPower=dpa[f][0]; st.enemyAttack=dpa[f][1]; st.waves=new List<EnemyWave>();
  for(int w=0;w<Math.Max(1,q[3]);w++){ var wave=new EnemyWave(); for(int k=0;k<Mathf.Clamp(q[4],1,4);k++) wave.enemies.Add(pool[rng.Next(pool.Count)]); st.waves.Add(wave); }
  if(dboss[f]!=null){ var last=st.waves[st.waves.Count-1].enemies; if(last.Count>=3) last[1]=dboss[f]; else last.Add(dboss[f]); } days.Add(st); }
  TF.Add(new object[]{"depths "+(f+1),dboss[f]!=null?"boss":"normal",days.ToArray(),new[]{TEAMS[0],TEAMS[1],TEAMS[2],TEAMS[3],TEAMS[4]}}); }
{ var to=Environment.GetEnvironmentVariable("TOWER"); if(!string.IsNullOrEmpty(to)) TF.RemoveAll(x=>!((string)x[0]).StartsWith(to+" ")); }   // env TOWER=starlit: only that one
// [win %, rounds, heroes lost, lowest team's win %] over every sample and team, heroes at level L
Func<StageData[],string[][],int,int,float[]> TAvg=(sts,tms,L,runs)=>{ var p=PathAt(L); float w=0,r=0,d=0,lo=100; int c=0; foreach(var st in sts) foreach(var ids in tms){ var q=Fight(st,()=>Squad(ids,L,p[0],(int)p[1],(int)p[2],(int)p[3],(int)p[4]),runs,900); w+=q[0]; r+=q[1]; d+=q[2]; lo=Math.Min(lo,q[0]); c++; } return new[]{w/c,r/c,d/c,lo}; };
if(mode=="towers"){
 for(int i=0;i<TF.Count;i++){ if(i%parts!=part) continue; var f=TF[i]; var sts=(StageData[])f[2]; var tms=(string[][])f[3]; int lv=sts[0].level;
  var line="T\t"+(string)f[0]+"\t"+(string)f[1]+"\t"+lv+"\t"+F(sts[0].enemyPower)+"\t"+F(sts[0].enemyAttack);
  foreach(var up in new[]{0,5,10}){ var q=TAvg(sts,tms,Math.Min(cfg.maxLevel,lv+1+up),sts.Length>1?10:24); line+="\t"+(up==0?"same":"plus"+up)+"="+F(q[0])+","+F(q[1])+","+F(q[2])+","+F(q[3]); }
  Console.WriteLine(line); }
}
// fittowers: each floor's enemy HP (length) and ATK (danger) for GOAL="rounds,win,boss rounds,boss win" at the floor's own level
if(mode=="fittowers"){
 var gs=(Environment.GetEnvironmentVariable("GOAL")??"10,75,14,75").Split(','); float GR=float.Parse(gs[0],inv),GW=float.Parse(gs[1],inv),BR=float.Parse(gs[2],inv),BW=float.Parse(gs[3],inv);
 for(int i=0;i<TF.Count;i++){ if(i%parts!=part) continue; var f=TF[i]; var sts=(StageData[])f[2]; var tms=(string[][])f[3]; bool boss=(string)f[1]=="boss"; int L=Math.Min(cfg.maxLevel,sts[0].level+1);
  float gw=boss?BW:GW, gr=boss?BR:GR; { var we=Environment.GetEnvironmentVariable("WINS"); int fn=int.Parse(((string)f[0]).Split(' ')[1]); if(!string.IsNullOrEmpty(we)) gw=float.Parse(we.Split(',')[fn-1],inv); }   /* env WINS: a goal for each floor */ int k=sts.Length>1?8:24; Action<float,float> Set=(xp,xa)=>{ foreach(var st in sts){ st.enemyPower=xp; st.enemyAttack=xa; } };
  float ph=1f,pa=1f; for(int it=0;it<12;it++){ float lo2=0.01f,hi2=30f; for(int b=0;b<10;b++){ float mm=Mathf.Sqrt(lo2*hi2); Set(ph,mm); if(TAvg(sts,tms,L,k*2)[0]>=gw) lo2=mm; else hi2=mm; } pa=lo2; Set(ph,pa); var q=TAvg(sts,tms,L,k*3); if(Math.Abs(q[1]-gr)<0.6f) break; ph*=Mathf.Clamp(Mathf.Pow(gr/Mathf.Max(1f,q[1]),1.15f),0.6f,1.7f); }
  { var he=Environment.GetEnvironmentVariable("HPAT"); if(!string.IsNullOrEmpty(he)){ var q=Array.Find(he.Split(','),x=>((string)f[0]).EndsWith(" "+x.Split(':')[0])); if(q==null) continue; ph=float.Parse(q.Split(':')[1],inv); } }   // env HPAT="20:1.9": only these floors, with this HP; finds their ATK
  float cap=99f; { var ce=Environment.GetEnvironmentVariable("CAP"); if(!string.IsNullOrEmpty(ce)) cap=float.Parse(ce,inv); }   // env CAP=6: nobody hits harder than this; the floor is easier instead
  { float lo2=0.01f,hi2=30f; for(int b=0;b<11;b++){ float mm=Mathf.Sqrt(lo2*hi2); Set(ph,mm); if(TAvg(sts,tms,L,k*3)[0]>=gw) lo2=mm; else hi2=mm; } pa=Math.Min(cap,lo2); }
  Set(ph,pa); var r0=TAvg(sts,tms,L,k*6); var r5=TAvg(sts,tms,Math.Min(cfg.maxLevel,L+5),k*6);
  Console.WriteLine("F\t"+(string)f[0]+"\t"+(string)f[1]+"\t"+sts[0].level+"\t"+ph.ToString("0.000",inv)+"\t"+pa.ToString("0.000",inv)+"\t"+F(r0[0])+"\t"+F(r0[1])+"\t"+F(r0[2])+"\t"+F(r0[3])+"\t"+F(r5[0])); }
}
if(mode=="events"){
 int n=-1; for(int i=0;i<CAMP.Count;i++){ var st=CAMP[i]; int ch; if(st.waves.Count==0 || int.TryParse(CAMPN[i].Split('-')[0],out ch)) continue; n++; if(n%parts!=part) continue; int L=Math.Min(cfg.maxLevel,st.level+1); var line="E\t"+CAMPN[i]+"\t"+(HasBoss(st)?"boss":"normal")+"\t"+st.level+"\t"+L;
  for(int t=0;t<TEAMS.Length;t++){ var ids=TEAMS[t]; var r=Fight(st,()=>Squad(ids,L,0.2f,2,1,3,4),RUNS,700); line+="\t"+TEAMN[t]+"="+F(r[0])+","+F(r[1])+","+F(r[2])+","+F(r[3]); } Console.WriteLine(line); }
}
// goals: for each event fight, per everyday team that fits the goal's rule about who comes: wins, wins with nobody knocked out, and the special goal among wins (EventGoals)
if(mode=="goals"){ var gb=Array.ConvertAll((Environment.GetEnvironmentVariable("BUILD")??"0.2,1,3,4").Split(','),x=>float.Parse(x,inv)); // BUILD="ascension share,weapon rank,relic,moves"
  // a player who goes for the Snatchers first whenever he can reach one
 Func<StageData,List<HeroEntry>,int,BattleEngine> Hunt=(st,tm,seed)=>{ var or=new List<int>(); for(int q=0;q<tm.Count;q++) or.Add(q); or.Sort((x,y)=>{ int dd=Game.RowPreference(tm[x].character.Class).CompareTo(Game.RowPreference(tm[y].character.Class)); return dd!=0?dd:x.CompareTo(y); }); for(int q=0;q<or.Count;q++) tm[or[q]].slot=q;
  var b=new BattleEngine(st,tm,cfg,seed,BattleEngine.SimFormation); b.NextWave(); while(!b.over&&b.totalTurns<LONG){ var sp=b.Advance(); if(sp==BattleStep.WaveCleared){ b.NextWave(); continue; } if(sp==BattleStep.Victory||sp==BattleStep.Defeat) break; var u=b.current;
   if(sp==BattleStep.HeroTurn){ BattleUnit t; var kk=b.AutoAction(u,out t); if(BattleEngine.SingleTarget(u,kk)){ var s1=b.LegalTargets(u,kk).Find(x=>x.enemy.trait==MonsterTrait.Snatch); if(s1!=null) t=s1; } b.HeroAct(u,kk,t); } else b.EnemyAct(u); b.EndTurn(u); } return b; };
 for(int i=0;i<CAMP.Count;i++){ var id=CAMPN[i]; if(!GOALS.ContainsKey(id)||i%parts!=part) continue; var st=CAMP[i]; var g=GOALS[id]; int L=Math.Min(cfg.maxLevel,st.level+1); var line="G\t"+id+"\t"+g;
  for(int t=0;t<5;t++){ var ids=new List<string>(TEAMS[t]); if(g=="heroes:4") ids.RemoveAt(4); if(g.StartsWith("hero:")){ var hw=g.Substring(5); int at=hw=="tezca"?ids.FindIndex(x=>CH[x].Class==Role.Support||CH[x].Class==Role.Healer):ids.FindIndex(x=>CH[x].Class==CH[hw].Class); if(!ids.Contains(hw)) ids[at<0?4:at]=hw; }
   var tm=ids.ConvertAll(x=>CH[x]); if(EventGoals.TeamFits(g,tm)==false&&g.StartsWith("without:")){ var ro=E<Role>(g.Substring(8)); for(int q=0;q<5;q++) if(CH[ids[q]].Class==ro){ foreach(var sp in new[]{"griff","kesh","bram","tavi","corin","renzo"}) if(!ids.Contains(sp)&&CH[sp].Class!=ro){ ids[q]=sp; break; } } }
   int won=0,clean=0,met=0; for(int k=0;k<RUNS;k++){ var b=Hunt(st,Squad(ids.ToArray(),L,gb[0],2,(int)gb[1],(int)gb[2],(int)gb[3]),700+k); if(!b.won) continue; won++; if(b.heroes.TrueForAll(h=>!h.dead)) clean++; if(EventGoals.Met(g,b)) met++; }
   line+="\t"+TEAMN[t]+"="+(100*won/RUNS)+","+(100*clean/RUNS)+","+(100*met/RUNS); }
  Console.WriteLine(line); }
}
// stars: for the boss fights and duels, how many of the won fights ended by round 6, 7 ... 20 (the third star's limit), and how many had nobody knocked out.
// everyday = the five everyday teams at the path's build; ahead = the same teams 5 levels up. One row each.
if(mode=="stars"){
 int n=-1; for(int i=0;i<CAMP.Count;i++){ var st=CAMP[i]; var id=CAMPN[i]; int ch; if(st.waves.Count==0 || !id.Contains("-") || !int.TryParse(id.Split('-')[0],out ch)) continue; var solo=SOLO.ContainsKey(id)?SOLO[id]:null; if(solo==null&&!HasBoss(st)) continue; n++; if(n%parts!=part) continue;
  var p=PATH[Math.Min(PATH.Length,ch)-1]; for(int up=0;up<=5;up+=5){ int L=Math.Min(cfg.maxLevel,st.level+1+up); int all=0,won=0,clean=0; var by=new int[21];
   for(int t=0;t<(solo!=null?1:5);t++){ var ids=solo!=null?new[]{solo}:With(id,TEAMS[t]); int R=solo!=null?RUNS*5:RUNS; for(int k=0;k<R;k++){ var r=BattleEngine.Simulate(st,Squad(ids,L,p[0],(int)p[1],(int)p[2],(int)p[3],(int)p[4]),cfg,700+k,LONG); all++; if(!r.won) continue; won++; if(r.heroDeaths==0) clean++; for(int q=r.rounds;q<=20;q++) by[q]++; } }
   var line="S\t"+id+"\t"+(solo!=null?"duel":"boss")+"\t"+st.waves.Count+"\t"+(up>0?"ahead":"everyday")+"\t"+F(100f*won/all)+"\t"+F(won>0?100f*clean/won:0); for(int q=5;q<=20;q++) line+="\t"+F(won>0?100f*by[q]/won:0); Console.WriteLine(line); } }
}
// fit: finds each campaign fight's enemy HP (length) and ATK (danger) for the goals. score_apply.py writes them into the content file.
// env GOAL="rounds,win,boss rounds,boss win". A 99.5% goal is measured with a little less gear than the path, so it isn't on a knife's edge.
if(mode=="fit"||mode=="fitevents"){ bool evs=mode=="fitevents"; // fitevents: the event missions and the banner trial
 var gs=(Environment.GetEnvironmentVariable("GOAL")??"8,99.5,14,75").Split(','); float GR=float.Parse(gs[0],inv),GW=float.Parse(gs[1],inv),BR=float.Parse(gs[2],inv),BW=float.Parse(gs[3],inv); int every=1; { var ev=Environment.GetEnvironmentVariable("EVERY"); if(!string.IsNullOrEmpty(ev)) every=int.Parse(ev); }
 Func<StageData,string[][],int,float[],int,float[]> Avg=(st,tms,L,p,runs)=>{ float w=0,r=0,d=0,lo=100; foreach(var ids in tms){ var q=Fight(st,()=>Squad(ids,L,p[0],(int)p[1],(int)p[2],(int)p[3],(int)p[4]),runs,900); w+=q[0]; r+=q[1]; d+=q[2]; lo=Math.Min(lo,q[0]); } int c=tms.Length; return new[]{w/c,r/c,d/c,lo}; };
 int n=-1; for(int i=0;i<CAMP.Count;i++){ var st=CAMP[i]; var id=CAMPN[i]; int ch; bool main=int.TryParse(id.Split('-')[0],out ch)&&id.Contains("-"); if(st.waves.Count==0||main==evs||(onlyIds.Count>0&&!onlyIds.Contains(id))) continue; if(evs) ch=Math.Max(1,Math.Min(PATH.Length,(st.level+4)/5)); n++; if(n%parts!=part) continue; bool boss=HasBoss(st); bool duel=SOLO.ContainsKey(id); if(!boss&&(n/parts)%every!=0) continue;
  var p=PATH[ch-1]; int L=Math.Min(cfg.maxLevel,st.level+1); var tms=duel?new[]{new[]{SOLO[id]}}:new[]{With(id,TEAMS[0]),With(id,TEAMS[1]),With(id,TEAMS[2]),With(id,TEAMS[3]),With(id,TEAMS[4])}; if(id=="trial"){ L=30; p=new float[]{0f,1f,0f,0f,3f}; tms=new[]{new[]{"lucien","corin","tavi"},new[]{"ari","xico","kusi"},new[]{"griff","kesh","marrek"},new[]{"lumen","nilo","pizo"},new[]{"tezca","tavi","brannoc"}}; } int m=duel?5:1; float gw=boss?BW:GW, gr=duel?9f:boss?BR:GR; if(id=="1-1") gr=4; else if(id=="1-2") gr=5; else if(id=="1-3"||id=="1-4") gr=6.5f; float ease=id=="1-1"?0.5f:id=="1-2"?0.6f:id=="1-3"||id=="1-4"?0.8f:1f; // the first fights teach, so they are short and gentle
  float ph=1f,pa=1f; for(int it=0;it<14;it++){ st.enemyPower=ph; float lo2=0.01f,hi2=20f; for(int b=0;b<9;b++){ float mm=Mathf.Sqrt(lo2*hi2); st.enemyAttack=mm; if(Avg(st,tms,L,p,16*m)[0]>=gw) lo2=mm; else hi2=mm; } pa=lo2; st.enemyAttack=pa; var q=Avg(st,tms,L,p,20*m); if(Math.Abs(q[1]-gr)<0.5f) break; ph*=Mathf.Clamp(Mathf.Pow(gr/Mathf.Max(1f,q[1]),1.15f),0.6f,1.7f); }
  pa*=ease;
  st.enemyPower=ph; st.enemyAttack=pa; var f=Avg(st,tms,L,p,40*m); var b5=Avg(st,tms,Math.Max(1,L-5),p,40*m);
  float am=0; int c2=0; foreach(var w in st.waves) foreach(var e in w.enemies){ am+=e.atkMultiplier; c2++; } am/=c2; float sh=0; int hc=0; foreach(var ids in tms) foreach(var h in Squad(ids,L,p[0],(int)p[1],(int)p[2],(int)p[3],(int)p[4])){ float k=cfg.DefenseK(st.level); sh+=am*cfg.EnemyAtk(st.level)*pa*k/(k+h.stats.def)/h.stats.hp; hc++; }
  Console.WriteLine("F\t"+id+"\t"+(duel?"duel":boss?"boss":"normal")+"\t"+st.level+"\t"+ph.ToString("0.000",inv)+"\t"+pa.ToString("0.000",inv)+"\t"+F(f[0])+"\t"+F(f[1])+"\t"+F(f[2])+"\t"+F(f[3])+"\t"+F(b5[0])+"\t"+F(100*sh/hc)); }
}
// recovery: how much of the damage each side takes is healed or shielded away, at the fit file's values (env FIT: lines from the fit mode, or empty for the content's own)
if(mode=="recovery"){
 var fit=new Dictionary<string,string[]>(); { var ff=Environment.GetEnvironmentVariable("FIT"); if(!string.IsNullOrEmpty(ff)) foreach(var l in System.IO.File.ReadAllLines(ff)) if(l.StartsWith("F\t")){ var q=l.Split('\t'); fit[q[1]]=q; } }
 int n=-1; for(int i=0;i<CAMP.Count;i++){ var st=CAMP[i]; var id=CAMPN[i]; int ch; if(st.waves.Count==0||SOLO.ContainsKey(id)||!id.Contains("-")||!int.TryParse(id.Split('-')[0],out ch)) continue; if(fit.Count>0){ if(!fit.ContainsKey(id)) continue; st.enemyPower=float.Parse(fit[id][4],inv); st.enemyAttack=float.Parse(fit[id][5],inv); } n++; if(n%parts!=part) continue;
  var p=PATH[ch-1]; int L=Math.Min(cfg.maxLevel,st.level+1); var line="R\t"+id+"\t"+(HasBoss(st)?"boss":"normal"); float eh=0,es=0,ed=0; string tr="";
  foreach(var w in st.waves) foreach(var e in w.enemies) if((e.trait==MonsterTrait.Drain||e.trait==MonsterTrait.Harden)&&!tr.Contains(e.id)) tr+=e.id+" ";
  for(int t=0;t<5;t++){ float hh=0,hs=0,hd=0; int w=0; for(int k=0;k<20;k++){ var tm=Squad(With(id,TEAMS[t]),L,p[0],(int)p[1],(int)p[2],(int)p[3],(int)p[4]); for(int o=0;o<tm.Count;o++) tm[o].slot=-1; var or=new List<int>{0,1,2,3,4}; or.Sort((x,y)=>{ int d=Game.RowPreference(tm[x].character.Class).CompareTo(Game.RowPreference(tm[y].character.Class)); return d!=0?d:x.CompareTo(y); }); for(int o=0;o<5;o++) tm[or[o]].slot=o;
    var b=new BattleEngine(st,tm,cfg,900+k,BattleEngine.SimFormation); var hp0=new Dictionary<BattleUnit,float>(); Action<List<BattleEvent>> See=ev=>{ if(ev!=null) foreach(var e in ev){ if(e.target==null) continue; if(e.type==BattleEventType.Heal){ if(e.target.isHero) hh+=e.amount; else eh+=e.amount; } else if(e.type==BattleEventType.Shield){ if(e.target.isHero) hs+=e.amount; else es+=e.amount; } else if(e.type==BattleEventType.Damage){ if(e.target.isHero) hd+=e.amount; else ed+=e.amount; } } };
    See(b.NextWave()); while(!b.over&&b.totalTurns<900){ var s=b.Advance(); if(s==BattleStep.WaveCleared){ See(b.NextWave()); continue; } if(s==BattleStep.Victory||s==BattleStep.Defeat) break; var u=b.current; if(s==BattleStep.HeroTurn){ BattleUnit tt; var kk=b.AutoAction(u,out tt); See(b.HeroAct(u,kk,tt)); } else See(b.EnemyAct(u)); b.EndTurn(u); } if(b.won) w++; }
   line+="\t"+TEAMN[t]+"="+(w*5)+","+F(100*hh/hd)+","+F(100*hs/hd); }
  Console.WriteLine(line+"\tenemy="+F(100*eh/ed)+","+F(100*es/ed)+"\t"+tr); }
}
// power: the everyday teams' power at each chapter, for StageData.RecommendedPower
if(mode=="power"){ var seen=new HashSet<string>(); for(int i=0;i<CAMP.Count;i++){ int ch; if(!CAMPN[i].Contains("-")||!int.TryParse(CAMPN[i].Split('-')[0],out ch)||!seen.Add(ch+"|"+CAMP[i].level)) continue; var p=PATH[ch-1]; float s=0; for(int t=0;t<5;t++) foreach(var h in Squad(TEAMS[t],CAMP[i].level,p[0],(int)p[1],(int)p[2],(int)p[3],(int)p[4])) s+=h.stats.Power; Console.WriteLine("P\t"+ch+"\t"+CAMP[i].level+"\t"+(s/5).ToString("0",inv)); } }
// towerstats: what each Starlit floor's shadows walk in with (Tools/art/tower/page.py draws the drop-down from it)
if(mode=="towerstats"&&part==0) foreach(var TW in new[]{starlit,prism}){ var all=new List<string>(); for(int i=0;i<TW.Count;i++){ var b=new BattleEngine(TW[i],new List<HeroEntry>(),cfg,1); b.NextWave(); all.Add("\""+(i+1)+"\":["+string.Join(",",b.enemies.ConvertAll(u=>"[\""+u.enemy.id+"\",\""+ClassInfo.Name(u.cls)+"\","+(u.backRow?1:0)+","+u.maxHp.ToString("0",inv)+","+u.atk.ToString("0",inv)+","+u.def.ToString("0",inv)+","+u.spd.ToString("0",inv)+"]").ToArray())+"]"); } Console.WriteLine("{"+string.Join(",",all.ToArray())+"}"); }
// towerbest: Starlit's top floors with everything built (full Ascension, weapon, relics, moves 10): how hard the climb is to finish
if(mode=="towerbest"){ for(int i=39;i<prism.Count;i++){ if(i%parts!=part) continue; var st=prism[i]; var line="P\t"+(i+1); foreach(var tm in new[]{TWEL[prismE[i]],TWEL2[prismE[i]],TWEL3[prismE[i]]}) line+="\t"+F(Fight(st,()=>Squad(tm,100,1f,1,5,5,10),40,900)[0]); Console.WriteLine(line); }
 for(int i=79;i<starlit.Count;i++){ if(i%parts!=part) continue; var st=starlit[i]; var line="B\t"+(i+1); var all=new List<string[]>(TEAMS); all.RemoveAt(5); foreach(var tm in all){ var r=Fight(st,()=>Squad(tm,100,1f,1,5,5,10),40,900); line+="\t"+F(r[0]); } Console.WriteLine(line); } }
