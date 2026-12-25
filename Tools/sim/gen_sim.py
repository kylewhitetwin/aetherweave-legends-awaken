import sys
import json
d=json.load(open('Assets/Aetherweave/Content/default_content.json'))
o=['using System;using System.Collections.Generic;using Aetherweave;using UnityEngine;',
'public static class T{ static T E<T>(string s) where T:struct{return (T)Enum.Parse(typeof(T),s,true);}',
'public static void Main(string[] a){ var cfg=new BattleConfig(); BattleEngine.SimFormation=Environment.GetEnvironmentVariable("AW_FORM")=="arrow"?Formation.ArrowLine:Formation.ShieldWall; { var ovs=Environment.GetEnvironmentVariable("AW_CFG"); if(!string.IsNullOrEmpty(ovs)) foreach(var kv in ovs.Split(\',\')){ var q=kv.Split(\'=\'); var fi=typeof(BattleConfig).GetField(q[0]); if(fi==null) throw new Exception("no field "+q[0]); fi.SetValue(cfg, fi.FieldType==typeof(int)?(object)int.Parse(q[1]):(object)float.Parse(q[1],System.Globalization.CultureInfo.InvariantCulture)); } } var db=new GameDatabase(); db.battle=cfg;',
'var CH=new Dictionary<string,CharacterData>(); var EN=new Dictionary<string,EnemyData>();']
for c in d['characters']:
    o.append(f'{{var x=new CharacterData(); x.id="{c["id"]}"; x.displayName="{c["name"]}"; x.rarity={c["rarity"]}; x.element=E<Element>("{c["element"]}"); x.personality=E<Personality>("{c["personality"]}");{" x.child=true;" if c.get("child") else ""} x.role=E<Role>("{c["role"]}"); x.skill=new SkillData{{name="{c["skillName"]}",type=E<SkillType>("{c["skillType"]}")}}; x.ultimate=new UltimateData{{name="{c["ultName"]}",type=E<UltimateType>("{c["ultType"]}"),strike={c.get("ultStrike",0)}f,sealTurns={c.get("ultSeal",0)}}}; x.skill.seal={c.get("skillSeal",0)}f; x.skill.sealOnly={str(c.get("skillSealOnly",False)).lower()}; x.skill.sealEnergy={c.get("sealEnergy",0)}f; x.skill.cleanse={str(c.get("skillCleanse",False)).lower()}; x.skill.ward={str(c.get("skillWard",False)).lower()}; x.ultimate.cleanse={str(c.get("ultCleanse",False)).lower()}; x.ultimate.ward={str(c.get("ultWard",False)).lower()}; x.skill.burn={c.get("skillBurn",0)}f; x.ultimate.burn={c.get("ultBurn",0)}f; x.ultimate.fireKiss={c.get("ultFireKiss",0)}f; x.ultimate.judgeBelow={c.get("ultJudge",0)}f; x.ultimate.judgeBonus={c.get("ultJudgeBonus",0)}f; x.attackReach=E<AttackReach>("{c.get("reach","Melee")}"); x.attackRow=E<RowAttack>("{c.get("attackRow","None")}"); x.skillRow=E<RowAttack>("{c.get("skillRow","None")}"); x.ultRow=E<RowAttack>("{c.get("ultRow","None")}"); x.statModifiers=new StatModifiers{{hp={c.get("hpMod",0) or 1}f,atk={c.get("atkMod",0) or 1}f,def={c.get("defMod",0) or 1}f,speedBonus={c.get("spdMod",0)}}}; CH[x.id]=x;}}')
for e in d['enemies']:
    hero=f'x.bossHero=CH["{e["hero"]}"];' if e.get('hero') else ''
    o.append(f'{{var x=new EnemyData(); x.id="{e["id"]}"; x.displayName="{e["name"]}"; x.element=E<Element>("{e["element"]}"); x.hpMultiplier={e["hpMul"]}f; x.atkMultiplier={e["atkMul"]}f; x.defMultiplier={e["defMul"]}f; x.speed={e["speed"]}; x.isBoss={str(e["boss"]).lower()}; x.trait=E<MonsterTrait>("{e["trait"]}"); x.traitChance={e["traitChance"]}f; x.ultSeal={str(e.get("ultSeal",False)).lower()}; x.traitPower={e["traitPower"]}f; {hero} x.backRow={str(e.get("back",False)).lower()}; EN[x.id]=x;}}')
o.append('var ST=new List<StageData>();')
for s in d['stages']+[dict(id=m['id'],level=m['level'],waves=m['waves']) for m in d['events'][0]['missions'] if m['kind']!='Story']:
    w=';'.join('{var w=new EnemyWave(); '+''.join(f'w.enemies.Add(EN["{e}"]);' for e in wv['enemies'])+' x.waves.Add(w);}' for wv in s['waves'])
    o.append(f'{{var x=new StageData(); x.id="{s["id"]}"; x.level={s["level"]}; x.enemyPower={s.get("power",1)}f; {w}; ST.Add(x);}}')
import os
TEAMS=os.environ.get('TEAMS')  # optional: 'a,b,c,d,e;f,g,h,i,j' replaces the two standard teams
o.append('''
string[][] teams={new[]{"pip","bram","hector","rowan","reyn"}, new[]{"tezca","hildergrant","bartholomew","elden","durgan"}};
'''+(('teams=new string[][]{'+','.join('new[]{'+','.join('"%s"'%h for h in t.split(','))+'}' for t in TEAMS.split(';'))+'};') if TEAMS else '')+'''
'''+('int[] levels={'+os.environ['LEVELS']+'};' if os.environ.get('LEVELS') else 'int[] levels={5,10,15,20,25,30,35,40,50};')+'''
foreach(var tm in teams){ Console.WriteLine("Team "+string.Join(",",tm));
 foreach(var st in ST){ '''+(('if(Array.IndexOf(new[]{'+','.join('"%s"'%x for x in os.environ['STAGES'].split(','))+'},st.id)<0) continue;') if os.environ.get('STAGES') else '')+''' var line=st.id+" lv"+st.level+": ";
  foreach(var L in levels){ var team=new List<HeroEntry>(); foreach(var id in tm) team.Add(new HeroEntry{character=CH[id],stats=Game.BaseStats(CH[id],cfg,L,0,0)});
   int win=0,rnd=0,dth=0; for(int i=0;i<150;i++){ var sr=BattleEngine.Simulate(st,team,cfg,1000+i); if(sr.won) win++; rnd+=sr.rounds; dth+=sr.heroDeaths; }
   line+=" L"+L+"="+(win*100/150)+"%"+(Environment.GetEnvironmentVariable("DETAIL")=="1"?"("+(rnd/150f).ToString("0.0")+"r,"+(dth/150f).ToString("0.0")+"d)":""); }
  Console.WriteLine(line);} }
}}''')
open(sys.argv[1] if len(sys.argv)>1 else 'T5.cs','w').write('\n'.join(o))
