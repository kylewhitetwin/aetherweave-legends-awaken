import json,re,os,sys
os.chdir('/home/claude/repo')
C=CONTENT_='Assets/Aetherweave/Content/default_content.json'; CG='Assets/Aetherweave/Scripts/Editor/Setup/ContentGenerator.cs'
raw=open(C,encoding='utf-8').read(); d=json.loads(raw)
def sub(s,a,b,n=1): assert s.count(a)==n,(a[:90],s.count(a)); return s.replace(a,b)
def edit(f,fn):
    t=open(f,encoding='utf-8',newline='').read(); cr='\r\n' in t; t=fn(t.replace('\r\n','\n')); open(f,'w',encoding='utf-8',newline='').write(t.replace('\n','\r\n') if cr else t)
SC={s['id']:s for s in d['stories']}; ST={s['id']:s for s in d['stages']}; HERO={c['id'] for c in d['characters']}|{c['id'] for c in d['lent']}
N=lambda t:{"kind":"Narrate","speaker":"","text":t,"choices":[]}
def S(w,t,e=None,name=None):
    l={"kind":"Say","speaker":w if w in HERO or w.startswith('enemy:') else "","text":t,"choices":[]}
    if name or not l["speaker"]: l["name"]=name or w
    if e: l["emotion"]=e
    return l
def X(w): l={"kind":"Stage","speaker":w if w in HERO or w.startswith('enemy:') else "","text":"","exit":"fade","choices":[]}; l.update({} if l["speaker"] else {"name":w}); return l
def BG(b): return {"kind":"Background","speaker":"","text":"","bg":b,"choices":[]}
def CH(who,*c): 
    l={"kind":"Choice","speaker":who if who in HERO else "","text":"","choices":[{"text":(x if isinstance(x,str) else x[0]),"reply":("" if isinstance(x,str) else x[1])} for x in c]}
    if not l["speaker"]: l["name"]=who
    return l
def find(L,start,n=0):
    m=[i for i,l in enumerate(L) if l.get('text','').startswith(start)]; assert len(m)==1 or n,(start,len(m)); return m[n]
def rep(L,start,new,emo=None):
    i=find(L,start); L[i]['text']=new
    if emo: L[i]['emotion']=emo
def after(L,start,*new): i=find(L,start); L[i+1:i+1]=list(new)
def before(L,start,*new): i=find(L,start); L[i:i]=list(new)
def cut(L,*starts):
    for s in starts: del L[find(L,s)]
POS=["left","right","centerleft","centerright","center"]
def key(l): return l.get('speaker') or 'npc:'+(l.get('name') or '')
def restage(L):
    """lays the cast out again: everyone enters with his first line; at most five; the one quiet longest steps off"""
    out=[]; on={}; k=0
    for n,l in enumerate(L):
        l=dict(l); kd=l['kind']
        if kd=='Stage':
            if l.get('exit') and not l.get('auto'):
                if key(l) in on: on.pop(key(l)); out.append(l)
                continue
            if l.get('enter'): kd='enter'
            else: out.append(l); continue
        if kd=='Background': on.clear(); out.append(l); continue
        if kd in('Say','enter') and key(l)!='npc:':
            q=key(l)
            if q not in on:
                free=[z for z in POS if z not in {v[0] for v in on.values()}]
                if free: p=free[0]
                else: old=min(on,key=lambda z:on[z][1]); p=on.pop(old)[0]
                l['enter']=l.get('enter') or 'fade'; l['at']=p; on[q]=[p,k]
            else:
                l.pop('enter',None)
                if 'react' not in l and 'to' not in l: l.pop('at',None)
            on[q][1]=k; k+=1
        out.append(l)
    return out
def dump(L): return ''.join('          ("L", '+json.dumps(x,ensure_ascii=False).replace(': true',': True')+'),\n' for x in L)
def setscene(sid,L,after_=False,bg=None,title=None,stage=True):
    i='stage_'+sid+('_after' if after_ else ''); L=restage(L) if stage else L
    if i in SC: SC[i]['lines']=L
    else:
        k=d['stories'].index(SC['stage_'+sid]) if 'stage_'+sid in SC else len(d['stories'])-1
        SC[i]={"id":i,"owner":"","episode":-1,"title":title or ST[sid]['name'],"background":bg or 'dusk',"lines":L}; d['stories'].insert(k+1,SC[i]); ST[sid]['outro' if after_ else 'intro']=i
    if bg: SC[i]['background']=bg
    if title: SC[i]['title']=title
def save(ver,why,player,hand,ids):
    emo={'Neutral','Happy','Serious','Surprised','Angry','Sad','Embarrassed','Confused','Teary','Yelling','Determined','Grieving','Awe','Frightened'}
    for s in ids:
        for e in('intro','outro'):
            x=SC.get(ST[s].get(e) or '')
            if x:
                for l in x['lines']: assert not l.get('emotion') or l['emotion'].capitalize() in emo,l
    assert C==CONTENT_, 'C was overwritten'
    open(C,'w',encoding='utf-8',newline='').write(json.dumps(d,ensure_ascii=False,indent=1)+('\n' if raw.endswith('\n') else ''))
    for s in ids:
        f='Tools/story/campaign_ch%s.py'%s.split('-')[0]
        def src(t):
            a=t.index('stage("%s",'%s); b=t.find('\nstage("',a); b=b+1 if b>=0 else re.compile(r'\n\n+(?=def |if |#)').search(t,a).end()-1
            blk=t[a:b]; m=re.search(r',(?:\s*#[^\n]*)?\n      ',blk); head=blk[:m.start()] if m else blk.rstrip().rstrip(')').rstrip(',')
            head=re.sub(r'^stage\("[^"]+", "(?:[^"\\]|\\.)*"','stage("%s", %s'%(s,json.dumps(ST[s]['name'],ensure_ascii=False)),head)
            def sc(k):
                x=SC.get(ST[s].get(k) or ''); return 'None' if not x else '(%s, "%s", [\n'%(json.dumps(x['title'],ensure_ascii=False),x['background'])+dump(x['lines'])+'      ])'
            return t[:a]+head+',\n      '+sc('intro')+(',\n      '+sc('outro') if ST[s].get('outro') else '')+')\n\n'+t[b:].lstrip('\n')
        edit(f,src)
    def cg(t):
        o=ver-1; t=sub(t,"ContentVersion = %d;   // %d"%(o,o),"ContentVersion = %d;   // %d %s (owner, 28 Dec); %d"%(ver,ver,why,o))
        i=t.index('{ %d, "'%o); ls=t.rfind('\n',0,i)+1
        return t[:ls]+t[ls:i]+'{ %d, %s },\n'%(ver,json.dumps(player,ensure_ascii=False))+t[ls:]
    edit(CG,cg)
    if hand: edit('HANDOFF.md',lambda t:sub(t,"## Status\n","## Status\n- "+hand+"\n"))
    for s in ids:
        for e in('intro','outro'):
            x=SC.get(ST[s].get(e) or '')
            if x: print('--',x['id'],x['background']); [print('  ',l['kind'][:5],l.get('speaker') or l.get('name') or '',l.get('at') or l.get('exit') or '','|',l.get('text','')[:70]) for l in x['lines']]

def regbg(k,note): edit(CG,lambda t:(lambda i:t[:t.index('\n',i)+1]+'            db.backgrounds.Add(new NamedSprite { key = "%s", sprite = LoadSprite(Root + "/Art/Backgrounds/bg_%s.jpg") });   // %s\n'%(k,k,note)+t[t.index('\n',i)+1:])(t.index('key = "night_ridge"')))
def join(sid,hero,line):
    if not isinstance(hero,list): hero=[hero]; line=[line]
    ST[sid]['joins']=hero; ST[sid]['joinLines']=line; j='"joins": %s, "joinLines": %s'%(json.dumps(hero),json.dumps(line,ensure_ascii=False))
    def f(t):
        k='    "%s": {'%sid
        return sub(t,k,k+j+', ') if k in t else sub(t,'RULES = {\n','RULES = {\n    "%s": {%s},\n'%(sid,j))
    edit('Tools/story/loans.py',f)
T="tzayul"; Z="tezca_prince"
