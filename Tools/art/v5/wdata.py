import json
H=json.load(open('Assets/Aetherweave/Content/default_content.json'))['characters']
hero={h['id']:h for h in H}
# id: (weapon name, shape, type, best-for note, role-mod override)
SIG={
'tezca':("Sunfang Obsidian Claws","claws","Claws","Built for Tezca's relentless openers: speed and skill power keep his claws first and hardest."),
'hildergrant':("Ember-Gilt Fortune Deck","cards","Cards","Best for Hildergrant: crit chance and crit damage turn every card he draws into a jackpot."),
'bartholomew':("Briarward Oath & Blade","swordshield","Shield","Best for Bartholomew: extra HP and damage reduction let the Briar warrior hold the line all fight."),
'elden':("Marrowroot Glyph Slab","tome","Tome","Best for Elden: stronger healing and a sturdier frame keep the whole team standing."),
'durgan':("Ironhide Mountaincleaver","greatsword","Greatsword","Best for Durgan: heavy crits make his slow, brutal swings end fights."),
'caelum':("Virell Starsplitter","blade","Blade","Best for Caelum: sharper crits for an arcane duelist who strikes at weak points."),
'aurelian':("Tidecrown Rapier","rapier","Blade","Best for Aurelian: starting energy and ultimate power get his tidal ultimate out early and often."),
'vesper':("Duskmane Twinfangs","daggers","Dagger","Best for Vesper: crit rate and crit damage reward his quick double strikes."),
'kael':("Emberclaw Rapier","rapier","Blade","Best for Mateo: crits stack up fast on a fiery single-target striker."),
'brannoc':("Stoneholt Bulwark","shield","Shield","Best for Brannoc: more HP and less damage taken for the Verdant wall."),
'rowan':("Fernbrook Staff","staff","Staff","Best for Rowan: bigger heals and extra HP keep his mending steady."),
'marrek':("Tidecaller Harpoon","spear","Spear","Best for Kanek: crits make every harpoon throw land like a breaking wave."),
'lucien':("Ashford Dawn Lance","lance","Spear","Best for Sir Lucien: HP and damage reduction for a knight who takes the hits."),
'noct':("Vanterre Bone Lute","lute","Lute","Best for Noct: energy and ultimate power make his haunting songs come sooner and hit harder."),
'ishan':("Starwhisker Astrolabe","astrolabe","Tome","Best for Ishan: starting energy and ultimate power for a support who charts the team's turns."),
'griff':("Freeman's Chain Flail","flail","Hammer","Best for Nsaku: speed and skill power keep his flail swinging before the enemy moves."),
'pip':("Jadebloom Lucky Blade","blade","Blade","Best for Tochin: speed and skill power suit a nimble opener."),
'toma':("Leafbell Glow Lantern","lantern","Staff","Best for Toma: stronger healing from a gentle light."),
'bram':("Mudjaw Knuckle Guards","gauntlets","Gauntlets","Best for Bram: crits make his close-range brawling count."),
'hector':("Vale Halberd","halberd","Spear","Best for Tlachi: HP and damage reduction for a steady Tide guard."),
'reyn':("Dustwalker Longbow","bow","Bow","Best for Reyn: crits from range for a patient Verdant archer."),
'finn':("Saltjaw Tooth-Blade","cutlass","Blade","Best for Xook: crits make every bite of his tooth-blade count."),
'jasper':("Mapach's Courier Knives","knives","Dagger","Best for Mapach: speed and skill power for a sharp-witted opener."),
'ozric':("Fen Bog Totem","totem","Staff","Best for Ozric: energy and ultimate power for a swamp mystic's spells."),
}
ROLE={'DPS':[('ATKPct',0.15),('CritDamage',0.30)],'Tank':[('HPPct',0.18),('DamageReduction',0.08)],
      'Healer':[('Healing',0.25),('HPPct',0.12)],'Support':[('StartEnergy',20),('UltPower',0.20)],'Vanguard':[('CritRate',0.12),('SPD',6)],
      'Afflictor':[('StatusChance',0.15),('SkillPower',0.20)],'Controller':[('SPD',8),('SkillPower',0.18)],'Specialist':[('ATKPct',0.08),('CritRate',0.06),('Healing',0.10)]}
SCALE={5:1.0,4:0.75,3:0.55}; ATK={5:60,4:42,3:28}
NOTES={'tezca': 'Best for Tezca: starting energy and ultimate power get his Dawnbreak Stampede anthem out on turn one.', 'hildergrant': 'Best for Hildergrant: a little of everything, so every trick he pulls lands harder.', 'bartholomew': 'Best for Bartholomew: extra HP and damage reduction let the Briar warrior hold the line all fight.', 'elden': 'Best for Elden: stronger healing and a sturdier frame keep the whole team standing.', 'durgan': 'Best for Durgan: raw ATK and crit damage turn his cleaves into finishers.', 'caelum': 'Best for Caelum: crit and speed feed a duelist who strikes first and counters hard.', 'aurelian': "Best for Aurelian: bigger heals and more HP for the Pearl Throne's healer.", 'vesper': 'Best for Vesper: status chance and skill power make his poison spread and bite.', 'kael': 'Best for Mateo: crit and speed keep his katana flashing before the enemy moves.', 'brannoc': 'Best for Brannoc: raw ATK and crit damage for a wall who now swings back.', 'rowan': 'Best for Rowan: bigger heals and more HP keep his mending steady.', 'marrek': 'Best for Kanek: a balanced mix for a hunter whose hook adapts to any fight.', 'lucien': 'Best for Sir Lucien: HP and damage reduction for a knight who takes the hits.', 'noct': 'Best for Noct: status chance and skill power make his paralyzing songs last longer.', 'ishan': 'Best for Ishan: speed and skill power so his slows land before the enemy acts.', 'griff': 'Best for Nsaku: status chance and skill power for chains that paralyze and poison.', 'pip': 'Best for Tochin: starting energy and ultimate power for a brave little cheerleader.', 'toma': 'Best for Toma: energy and ultimate power so the Festival of Lights comes sooner.', 'bram': 'Best for Bram: raw ATK and crit damage make his brawling count.', 'hector': 'Best for Tlachi: HP and damage reduction for a steady Tide guard.', 'reyn': 'Best for Reyn: speed and skill power so his pinning shots slow foes first.', 'finn': 'Best for Xook: crit and speed for a swashbuckler who counters every bite.', 'jasper': 'Best for Mapach: a balanced mix for a pickpocket who can do a bit of everything.', 'ozric': 'Best for Ozric: speed and skill power so his bog slows foes before they move.'}
def mods(role,r): return [{'kind':k,'value':round(v*SCALE[r],0 if k in('SPD','StartEnergy') else 3)} for k,v in ROLE[role]]
W=[]
for hid,(name,shape,typ,best) in SIG.items():
    h=hero[hid]; r=h['rarity']
    W.append({'id':'sig_'+hid,'name':name,'rarity':r,'type':typ,'shape':shape,'el':h['element'],'atk':ATK[r]+(4 if h['role'] in ('DPS','Vanguard') else 0),
              'mods':mods(h['role'],r),'owner':hid,'bestFor':NOTES[hid],'cls':h['role'],'any':False,'pool':not h.get('limited',False),
              'desc':"%s's signature %s."%(h['name'].split(' ')[0],h['weapon'].lower())})
# general weapons anyone can use
GEN=[
 ('g_oakheart',"Ceiba-Heart Shield",4,'Shield','shield','verdant','Tank',[('HPPct',0.12),('DEFPct',0.12)],"Guardian weapon: more HP and DEF to hold the line."),
 ('g_hidebuckler',"Hide Shield",3,'Shield','shield','none','Tank',[('HPPct',0.10)],"Guardian weapon: extra HP."),
 ('g_runehammer',"Glyphbound Maul",4,'Hammer','hammer','arcane','DPS',[('ATKPct',0.12),('CritDamage',0.15)],"Striker weapon: heavier hits."),
 ('g_ironfang',"Obsidian-Fang Greatblade",3,'Greatsword','greatsword','none','DPS',[('ATKPct',0.08)],"Striker weapon: a plain heavy blade."),
 ('g_nightshade',"Nightshade Fangs",4,'Dagger','daggers','arcane','Afflictor',[('StatusChance',0.12),('SkillPower',0.10)],"Afflictor weapon: more poison and longer paralysis."),
 ('g_flintknives',"Flint Knives",3,'Dagger','knives','none','Afflictor',[('StatusChance',0.08)],"Afflictor weapon: a little more poison."),
 ('g_galebow',"Galewind Bow",4,'Bow','bow','verdant','Controller',[('SPD',6),('SkillPower',0.10)],"Controller weapon: act first and slow harder."),
 ('g_slingbow',"Hunter's Shortbow",3,'Bow','bow','none','Controller',[('SPD',4)],"Controller weapon: a little speed."),
 ('g_cinderfan',"Cinder Codex",4,'Tome','tome','ember','Support',[('UltPower',0.15),('StartEnergy',10)],"Support weapon: faster, stronger anthems."),
 ('g_bonecharm',"Bone Rattle",3,'Staff','totem','arcane','Support',[('StartEnergy',8)],"Support weapon: an energy head start."),
 ('g_moonwell',"Moonwell Staff",4,'Staff','staff','tide','Healer',[('Healing',0.18),('HPPct',0.08)],"Healer weapon: stronger heals."),
 ('g_reedstaff',"Reed Staff",3,'Staff','staff','verdant','Healer',[('Healing',0.12)],"Healer weapon: a small boost to heals."),
 ('g_wolfsteel',"Wolf-Tooth Blade",4,'Blade','blade','none','Vanguard',[('CritRate',0.08),('SPD',4)],"Duelist weapon: sharper crits and quicker feet."),
 ('g_ashspear',"Ashwood Tooth-Blade",3,'Blade','rapier','ember','Vanguard',[('CritRate',0.06)],"Duelist weapon: a little crit."),
 ('g_trickster',"Trickster's Patolli Beans",4,'Cards','cards','solar','Specialist',[('ATKPct',0.06),('CritRate',0.05),('Healing',0.08)],"Specialist weapon: a bit of everything. Specialists can also use any class weapon."),
 ('g_hatchet',"Copper Hatchet",3,'Axe','halberd','none','Specialist',[('ATKPct',0.05),('HPPct',0.05)],"Specialist weapon: balanced. Specialists can also use any class weapon."),
]
for gid,name,r,typ,shape,el,cls,m,best in GEN:
    W.append({'id':gid,'name':name,'rarity':r,'type':typ,'shape':shape,'el':el,'atk':ATK[r],'mods':[{'kind':k,'value':v} for k,v in m],
              'owner':'','bestFor':best,'pool':True,'cls':cls,'any':False,'desc':"A %d-star weapon for the %s class."%(r,cls)})
json.dump(W,open('weapons.json','w'),indent=1)
print(len(W))
