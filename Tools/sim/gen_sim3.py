import sys
BODY=sys.argv[1] if len(sys.argv)>1 else 'sim3_body.cs'
OUT=sys.argv[2] if len(sys.argv)>2 else 'T7.cs'
import json
d=json.load(open('Assets/Aetherweave/Content/default_content.json'))
o=['using System;using System.Collections.Generic;using Aetherweave;using UnityEngine;',
'public static class T{ static T E<T>(string s) where T:struct{return (T)Enum.Parse(typeof(T),s,true);}',
'public static void Main(string[] a){ var cfg=new BattleConfig(); BattleEngine.SimFormation=Environment.GetEnvironmentVariable("AW_FORM")=="arrow"?Formation.ArrowLine:Formation.ShieldWall; { var ovs=Environment.GetEnvironmentVariable("AW_CFG"); if(!string.IsNullOrEmpty(ovs)) foreach(var kv in ovs.Split(\',\')){ var q=kv.Split(\'=\'); var fi=typeof(BattleConfig).GetField(q[0]); if(fi==null) throw new Exception("no field "+q[0]); fi.SetValue(cfg, fi.FieldType==typeof(int)?(object)int.Parse(q[1]):(object)float.Parse(q[1],System.Globalization.CultureInfo.InvariantCulture)); } } var CH=new Dictionary<string,CharacterData>(); var EN=new Dictionary<string,EnemyData>(); var WP=new Dictionary<string,WeaponData>(); var SIG=new Dictionary<string,WeaponData>();']
for c in d['characters']+d.get('lent',[]):   # lent: only ever lent for a fight (Huemac); test_body keeps them out of db.characters
    o.append(f'{{var x=new CharacterData(); x.id="{c["id"]}"; x.displayName="{c["name"]}"; x.rarity={c["rarity"]}; x.element=E<Element>("{c["element"]}"); x.personality=E<Personality>("{c["personality"]}");{" x.child=true;" if c.get("child") else ""} x.role=E<Role>("{c["role"]}"); x.skill=new SkillData{{name="s",type=E<SkillType>("{c["skillType"]}")}}; x.ultimate=new UltimateData{{name="u",type=E<UltimateType>("{c["ultType"]}"),strike={c.get("ultStrike",0)}f,sealTurns={c.get("ultSeal",0)},cost={c.get("ultCost",0)}f}}; x.skill.seal={c.get("skillSeal",0)}f; x.skill.sealOnly={str(c.get("skillSealOnly",False)).lower()}; x.skill.sealEnergy={c.get("sealEnergy",0)}f; x.skill.cleanse={str(c.get("skillCleanse",False)).lower()}; x.skill.ward={str(c.get("skillWard",False)).lower()}; x.ultimate.cleanse={str(c.get("ultCleanse",False)).lower()}; x.ultimate.ward={str(c.get("ultWard",False)).lower()}; x.skill.burn={c.get("skillBurn",0)}f; x.ultimate.burn={c.get("ultBurn",0)}f; x.ultimate.fireKiss={c.get("ultFireKiss",0)}f; x.ultimate.judgeBelow={c.get("ultJudge",0)}f; x.ultimate.judgeBonus={c.get("ultJudgeBonus",0)}f; x.attackReach=E<AttackReach>("{c.get("reach","Melee")}"); x.attackRow=E<RowAttack>("{c.get("attackRow","None")}"); x.skillRow=E<RowAttack>("{c.get("skillRow","None")}"); x.ultRow=E<RowAttack>("{c.get("ultRow","None")}"); x.statModifiers=new StatModifiers{{hp={c.get("hpMod",0) or 1}f,atk={c.get("atkMod",0) or 1}f,def={c.get("defMod",0) or 1}f,speedBonus={c.get("spdMod",0)}}}; x.formOf="{c.get("formOf","")}"; x.formLabel="{c.get("formLabel","")}"; x.formOrder={c.get("formOrder",0)}; x.adult={str(c.get("adult",False)).lower()}; x.unreleased={str(c.get("unreleased",False)).lower()}; x.skill.counterAll={str(c.get("skillCounterAll",False)).lower()}; x.skill.counterAlly={c.get("skillCounterAlly",0)}f; x.skill.winds={c.get("skillWinds",0)}f; x.skill.shockBosses={str(c.get("skillShockBosses",False)).lower()}; x.skill.lostTurnEnergy={c.get("skillLostTurnEnergy",0)}f; x.skill.rot={c.get("skillRot",0)}f; x.ultimate.allyHeal={c.get("ultAllyHeal",0)}f; x.ultimate.healModeCleanse={str(c.get("ultHealModeCleanse",False)).lower()}; x.inGachaPool={str(not c.get("noSummon",False)).lower()}; x.limited={str(c.get("limited",False)).lower()}; x.act2Pool={str(c.get("act2Pool",False)).lower()}; x.ultimate.hits={c.get("ultHits",0)}; {f"x.ultimate.power={c['ultPower']}f; " if c.get("ultPower",0)>0 else ""}{"x.lendOnly=true; x.inGachaPool=false; " if c in d.get("lent",[]) else ""}CH[x.id]=x;}}')
for e in d['enemies']:
    hero=f'x.bossHero=CH["{e["hero"]}"];' if e.get('hero') else ''
    o.append(f'{{var x=new EnemyData(); x.id="{e["id"]}"; x.displayName="{e["name"]}"; x.tier={e["tier"]}; x.element=E<Element>("{e["element"]}"); x.hpMultiplier={e["hpMul"]}f; x.atkMultiplier={e["atkMul"]}f; x.defMultiplier={e["defMul"]}f; x.speed={e["speed"]}; x.isBoss={str(e["boss"]).lower()}; x.trait=E<MonsterTrait>("{e["trait"]}"); x.traitChance={e["traitChance"]}f; x.threadbound={str(e.get("threadbound",False)).lower()}; x.ultSeal={str(e.get("ultSeal",False)).lower()}; x.traitPower={e["traitPower"]}f; {hero} x.backRow={str(e.get("back",False)).lower()}; EN[x.id]=x;}}')
for w in d['weapons']:
    mods=''.join(f'x.mods.Add(new StatMod(E<ModKind>("{m["kind"]}"),{m["value"]}f));' for m in w['mods'])
    own=(f'x.signatureOwner=CH["{w["owner"]}"]; SIG["{w["owner"]}"]=x;' if w['owner'] else '')+f'x.forClass=E<Role>("{w["cls"]}");'
    o.append(f'{{var x=new WeaponData(); x.id="{w["id"]}"; x.rarity={w["rarity"]}; x.baseAtk={w["atk"]}; {mods} {own} WP[x.id]=x;}}')
for t in d['towers']:
    o.append(f'var {t["id"]}=new List<StageData>(); var {t["id"]}E=new List<string>();')
    for f in t['floors']:
        w=''.join('{var w=new EnemyWave(); '+''.join(f'w.enemies.Add(EN["{e}"]);' for e in wv['enemies'])+' x.waves.Add(w);}' for wv in f['waves'])
        o.append(f'{{var x=new StageData(); x.level={f["level"]}; x.enemyPower={f.get("power",1)}f; x.enemyAttack={f.get("attack",1)}f; x.threadMoves={f.get("moves",1)}; x.threadBoosts={f.get("boosts",0)}; x.threadLeaderBoosts={f.get("leaderBoosts",0)}; x.threadArrowLine={str(f.get("formation")=="ArrowLine").lower()}; x.isBoss={str(len(t["floors"])>0 and (t["floors"].index(f)+1)%5==0).lower()}; {w} {t["id"]}.Add(x); {t["id"]}E.Add("{f.get("element","")}");}}')
o.append('var trials=new List<StageData>(); var trialN=new List<string>();')
# every event's fights; the first event's go by their mission id (b01), the others' by event and id (weighing:b01)
EVM=[(m['id'] if i==0 else e['id']+':'+m['id'],m) for i,e in enumerate(d['events']) for m in e['missions']]
for name,m in EVM:
    if m.get('kind')=='Trial':
        w=''.join('{var w=new EnemyWave(); '+''.join(f'w.enemies.Add(EN["{e}"]);' for e in wv['enemies'])+' x.waves.Add(w);}' for wv in m['waves'])
        o.append(f'{{var x=new StageData(); x.level={m["level"]}; {w} trials.Add(x); trialN.Add("{name}");}}')
# a campaign stage's own rules: who fights there (StageRules)
def rules(st):
    if 'chapter' not in st: return ''.join(f'x.loans.Add("{h}"); ' for h in st.get('loans',[]))
    r=f'x.id="{st["id"]}"; x.chapter={st["chapter"]}; x.isBoss={str(st["boss"]).lower()}; '
    for k in ('soloHero','requiredHero','excludeTeamOf'):
        if st.get(k): r+=f'x.{k}="{st[k]}"; '
    if st.get('winAt'): r+=f'x.winAt={st["winAt"]}f; '
    return r+''.join(f'x.loans.Add("{h}"); ' for h in st.get('loans',[]))+''.join(f'x.joins.Add("{h}"); ' for h in st.get('joins',[]))
o.append('var CAMP=new List<StageData>(); var CAMPN=new List<string>();')
SECOND=d.get('secondFights',[])   # a mission's second fight (Chapter XI)
for name,st in [(s['id'],s) for s in d['stages']+SECOND]+[(n,m) for n,m in EVM if m.get('kind')!='Story']:
    w=''.join('{var w=new EnemyWave(); '+''.join(f'w.enemies.Add(EN["{e}"]);' for e in wv['enemies'])+' x.waves.Add(w);}' for wv in st['waves'])
    o.append(f'{{var x=new StageData(); x.level={st["level"]}; x.enemyPower={st.get("power",1)}f; x.enemyAttack={st.get("attack",1)}f; {rules(st)}{w} CAMP.Add(x); CAMPN.Add("{name}");}}')
o.append('var GOALS=new Dictionary<string,string>{'+','.join('{"%s","%s"}'%(n,m['goal']) for n,m in EVM if m.get('goal'))+'};')
o.append('var EVPLACE=new Dictionary<string,string>{'+','.join('{"%s","%s"}'%(n,m['place']) for n,m in EVM if m.get('place'))+'};')
dg=d['dungeon']
o.append('var dpool=new List<EnemyData>(); var dfl=new List<int[]>(); var dboss=new List<EnemyData>(); var dpa=new List<float[]>();')
for e in dg['pool']: o.append(f'dpool.Add(EN["{e}"]);')
for f in dg['floors']:
    o.append(f'dfl.Add(new[]{{{f["level"]},{f["tierMin"]},{f["tierMax"]},{f["waves"]},{f["enemies"]}}}); dboss.Add({("EN[\""+f["boss"]+"\"]") if f.get("boss") else "null"}); dpa.Add(new[]{{{f.get("power",1)}f,{f.get("attack",1)}f}});')
# the scorecard (score_body.cs): the player's path by chapter, the campaign's duels, and the fights where a hero must be in the team
if 'PATH[' in open(BODY).read():
    pj=json.load(open('Tools/sim/path.json'))['chapters']
    o.append('var PATH=new float[][]{'+','.join('new[]{'+','.join(str(float(c[k]))+'f' for k in ('asc','weapon','weaponAsc','relic','moves'))+'}' for c in pj)+'};')
    o.append('var SOLO=new Dictionary<string,string>{'+','.join('{"%s","%s"}'%(s['id'],s.get('soloHero') or s.get('solo')) for s in d['stages']+SECOND if s.get('soloHero') or s.get('solo'))+'};')
    o.append('var REQ=new Dictionary<string,string>{'+','.join('{"%s","%s"}'%(s['id'],s['requiredHero']) for s in d['stages']+SECOND if s.get('requiredHero'))+'};')
o.append(open(BODY).read())
o.append('}}')
open(OUT,'w').write('\n'.join(o))
