// Everything outside the campaign (Kyle, 30 Dec 2026): quick mobs, long bosses, and strength tested in the optional fights. FITO=1 finds every
// fight's enemy HP and ATK, FITO=0 measures the game as it is. Run it with Tools/sim/other_plan.sh; other_plan_apply.py writes a fit into the content file.
// Events: battles any team can win without duplicates; the three trials are the test, up to a half-built team (rank 10 of 20, +5 weapons).
// Towers: from a new team at floor 1 to a half-built one at floor 16 (level 60, the Act 1 cap) and a full one at floors 24 and 25. Every floor is a boss-length fight, 4 Ultimates a hero, and every fifth 5 (Kyle, 30 Dec).
// Depths: the same idea over ten floors, gentler, because health carries over from floor to floor.
{ var C2=System.Globalization.CultureInfo.InvariantCulture; bool fit=Environment.GetEnvironmentVariable("FITO")=="1"; string onlyO=Environment.GetEnvironmentVariable("ONLYO");
 Func<StageData[],string[][],int,float[],int,int,float[]> M=(sts,tms,L,p,runs,seed)=>{ float w=0,ul=0,tt=0,rd=0,lo=100; int n=0,hn=0; foreach(var ids in tms){ int tw=0,tn=0; foreach(var st in sts) for(int k=0;k<runs;k++){ n++; tn++; var e=new BattleEngine(st,Squad(ids,L,p[0],(int)p[1],(int)p[2],(int)p[3],(int)p[4]),cfg,seed+k,BattleEngine.SimFormation); e.NextWave(); int q=0,u5=0; bool won=false; while(!e.over&&q<1500){ var s=e.Advance(); if(s==BattleStep.WaveCleared){e.NextWave();continue;} if(s==BattleStep.Victory){won=true;break;} if(s==BattleStep.Defeat) break; var u=e.current; if(s==BattleStep.HeroTurn){BattleUnit tg; var ac=e.AutoAction(u,out tg); if(ac.ToString().StartsWith("Ult")) u5++; e.HeroAct(u,ac,tg);} else e.EnemyAct(u); q++; e.EndTurn(u);} if(won||e.won){ w++;tw++;tt+=q;ul+=u5;hn+=e.heroes.Count;rd+=e.round; } } lo=Math.Min(lo,100f*tw/tn); } return new[]{100*w/n,ul/Math.Max(1,hn),tt/Math.Max(1,w),lo,rd/Math.Max(1,w)}; };
 var J=new List<object[]>(); // name, kind, stages, teams, level, build, win goal, ultimates goal
 Func<int,float,float[]> Bd=(L,b)=>{ var p=PathAt(L); return new[]{b,2f,(float)Mathf.RoundToInt(10*b),p[3],p[4]}; };
 var DB0=new[]{.03f,.07f,.12f,.18f,.25f,.35f,.45f,.55f,.65f,.75f};
 var TOPB=new[]{.6f,.65f,.7f,.78f,.85f,.9f,.95f,1f,1f};   // floors 17 to 25 lean towards a full team; one that never invested can't win there (Kyle, 30 Dec)
 foreach(var f in TF){ var nm=(string)f[0]; var sts=(StageData[])f[2]; int i=int.Parse(nm.Split(' ')[1]); int L=Math.Min(cfg.maxLevel,sts[0].level+1); bool dep=nm.StartsWith("depths"), boss=dep?(string)f[1]=="boss":i%5==0; int wv=sts[0].waves.Count;
  float b=dep?DB0[i-1]:i<=16?0.5f*(i-1)/15f:TOPB[i-17]; J.Add(new object[]{nm,boss?"boss":"normal",sts,(string[][])f[3],L,Bd(L,b),dep?(boss?88f:96f):80f,dep?(boss?4f:wv>=3?1.6f:1.1f):boss?5f:4f}); }
 for(int i=0;i<CAMP.Count;i++){ var st=CAMP[i]; var id=CAMPN[i]; int ch; if(st.waves.Count==0||int.TryParse(id.Split('-')[0],out ch)) continue; int L=Math.Min(cfg.maxLevel,st.level+1); var ev=new[]{TEAMS[0],TEAMS[1],TEAMS[2],TEAMS[3],TEAMS[4]};
  if(id=="trial"){ J.Add(new object[]{id,"banner",new[]{st},new[]{new[]{"lucien","corin","tavi"},new[]{"ari","xico","kusi"},new[]{"griff","kesh","marrek"},new[]{"lumen","nilo","pizo"},new[]{"tezca","tavi","brannoc"}},30,new[]{0f,1f,0f,0f,3f},100f,2f}); continue; }
  var sh=id.Contains(":")?id.Split(':')[1]:id; if(sh[0]=='t'){ int q=sh[1]-'0'; J.Add(new object[]{id,"trial",new[]{st},ev,L,Bd(L,q==1?.2f:q==2?.35f:.5f),80f,q==1?2f:q==2?2.5f:3f}); }
  else { var p=PathAt(L); J.Add(new object[]{id,"battle",new[]{st},ev,L,new[]{0f,p[1]>0?2f:0f,0f,p[3],p[4]},95f,1.1f}); } }
 for(int j=0;j<J.Count;j++){ var o=J[j]; var nm=(string)o[0]; if(j%parts!=part||(!string.IsNullOrEmpty(onlyO)&&!(","+onlyO+",").Contains(","+nm+","))) continue; var sts=(StageData[])o[2]; var tms=(string[][])o[3]; int L=(int)o[4]; var p=(float[])o[5]; float gw=(float)o[6],gu=(float)o[7]; int k=sts.Length>1?4:tms.Length<3?60:20; float ph=sts[0].enemyPower,pa=sts[0].enemyAttack;
  Action<float,float> Set=(xp,xa)=>{ foreach(var st in sts){ st.enemyPower=xp; st.enemyAttack=xa; } };
  if(fit){ float best=1e9f,bh=ph,ba=pa,step=1.2f; for(int it=0;it<14;it++){ float lo=0.01f,hi=30f; for(int b=0;b<11;b++){ float m=Mathf.Sqrt(lo*hi); Set(ph,m); if(M(sts,tms,L,p,k,900)[0]>=gw) lo=m; else hi=m; } Set(ph,lo); var q=M(sts,tms,L,p,k,900); float off=Math.Abs(q[1]-gu)/gu; if(off<best){ best=off; bh=ph; ba=lo; } if(off<0.04f) break; if(it>6) step=0.7f; ph*=Mathf.Clamp(Mathf.Pow(gu/Mathf.Max(0.1f,q[1]),step),0.5f,1.8f); }
   ph=(float)Math.Round(bh,bh<0.2f?3:2); pa=(float)Math.Round(ba,3); Set(ph,pa); }
  var line="O\t"+nm+"\t"+(string)o[1]+"\t"+sts[0].level+"\t"+ph.ToString(C2)+"\t"+pa.ToString(C2); var pe=nm=="trial"?p:PathAt(L); int r=sts.Length>1?8:tms.Length<3?100:40;
  foreach(var v in nm=="trial"?new[]{p}:new[]{p,new[]{0f,pe[1],0f,pe[3],pe[4]},pe,Bd(L,.25f),Bd(L,.5f),Bd(L,.75f),Bd(L,1f)}) line+="\t"+string.Join(",",Array.ConvertAll(M(sts,tms,L,v,r,3900),x=>x.ToString("0.00",C2)));
  if(nm!="trial") line+="\t"+string.Join(",",Array.ConvertAll(M(sts,tms,Math.Min(cfg.maxLevel,L+5),p,r,3900),x=>x.ToString("0.00",C2)));
  Console.WriteLine(line); }
}
