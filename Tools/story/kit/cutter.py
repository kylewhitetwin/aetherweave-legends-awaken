exec(open('/tmp/st.py').read())
R='Assets/Aetherweave/Scripts/Runtime/'
def cutchapter(ch,MAP,CUT,cv,ver,why,player,hand,extra):
    p='%d-'%ch
    gone={'stage_'+c+e for c in CUT for e in('','_after')}; d['stories']=[s for s in d['stories'] if s['id'] not in gone]
    for s in d['stories']:
        m=re.match(r'stage_(%d-\d+)(_after)?$'%ch,s['id'])
        if m and m.group(1) in MAP: s['id']='stage_'+MAP[m.group(1)]+(m.group(2) or '')
    st=[]
    for s in d['stages']:
        if s['id'] in CUT: continue
        if s['id'] in MAP:
            n=MAP[s['id']]
            for k in('intro','outro'):
                if s.get(k): s[k]=s[k].replace('stage_'+s['id'],'stage_'+n)
            s['id']=n
        ex=s.get('excludeTeamOf')
        if ex: assert ex not in CUT; s['excludeTeamOf']=MAP.get(ex,ex)
        st.append(s)
    d['stages']=st; ids={s['id'] for s in d['stories']}
    assert len(ids)==len(d['stories'])
    for s in st:
        for k in('intro','outro'): assert not s.get(k) or s[k] in ids,(s['id'],s[k])
    for b in d['bonusStories']:
        if b['stage'].startswith(p) and b['stage'].split('-')[0]==str(ch): b['stage']=MAP.get(b['stage'],b['stage']); print('bonus',b['hero'],b['stage'])
    open(C,'w',encoding='utf-8',newline='').write(json.dumps(d,ensure_ascii=False,indent=1)+('\n' if raw.endswith('\n') else ''))
    def src(t):
        for c in CUT:
            a=t.index('stage("%s",'%c); b=t.find('\nstage("',a); b=b+1 if b>=0 else t.index('\n\n\n',a)+1; t=t[:a]+t[b:]
        for o,n in MAP.items(): t=sub(t,'stage("%s",'%o,'stage("%s",'%n); t=t.replace('card("%s",'%o,'card("%s",'%n)
        return t
    edit('Tools/story/campaign_ch%d.py'%ch,src)
    def pics(t):
        for o,n in MAP.items(): t=re.sub(r'"stage_%s(_after)?"'%o,lambda m:'"stage_%s%s"'%(n,m.group(1) or ''),t)
        return t
    edit('Tools/story/pictures.py',pics)
    def bp(t):
        def line(m):
            tk=m.group(2).split(' '); nt=[MAP.get(x,x) for x in tk if x not in CUT]
            if len(nt)!=len(tk) and not any(re.match(r'\d+-\d+$',x) for x in nt): return ''
            return m.group(1)+'"'+' '.join(nt)+'"'+m.group(3)
        return re.sub(r'(\n *)"([A-Z][A-Za-z]+ [A-Z][a-z]+ [A-Z][^"\n]*)"([^\n]*)',line,t)
    edit(R+'Screens/BattleStagePlaces.cs',bp)
    def gm(t):
        t=re.sub(r'(CampaignVersion = )%d;(   // [^\n]*)'%(cv-1),lambda m:m.group(1)+'%d;'%cv+m.group(2)+'; %d: Chapter %d has %d'%(cv,ch,len([s for s in st if s['chapter']==ch-1])),t); assert 'CampaignVersion = %d'%cv in t
        k='            Save.campaign = CampaignVersion;\n        }\n\n        static void Renumber('
        mv=' '.join('%s>%s'%x for x in MAP.items() if x[0]!=x[1])
        return sub(t,k,'            if (Save.campaign < %d) Renumber("%s", "%s");\n'%(cv,' '.join(CUT),mv)+k)
    edit(R+'Core/Game.cs',gm)
    extra()
    save(ver,why,player,hand,[])
