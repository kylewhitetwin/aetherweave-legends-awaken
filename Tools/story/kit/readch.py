import json,sys
d=json.load(open('/home/claude/repo/Assets/Aetherweave/Content/default_content.json')); S={x['id']:x for x in d['stories']}
ch=int(sys.argv[1])-1; tot=0
for s in d['stages']:
    if s['chapter']!=ch: continue
    w=0; out=[]
    for k in('intro','outro'):
        x=S.get(s.get(k) or '')
        if not x: continue
        out.append('-- %s bg %s'%(k,x['background']))
        for l in x['lines']:
            n=l.get('name') or l.get('speaker') or ''; w+=len(l.get('text','').split())
            if l['kind']=='Choice': out.append('  CH '+' / '.join(c['text']+('->'+c['reply'] if c['reply'] else '') for c in l['choices']))
            elif l['kind']=='Narrate': out.append('  *'+l['text'])
            elif l['kind']=='Say': out.append('  %s[%s]: %s'%(n,l.get('emotion','')[:4],l['text']))
            elif l['kind'] in('Background','Picture'): out.append('  <%s %s>'%(l['kind'],l.get('bg') or l.get('label') or 'end'))
    tot+=w; print('\n==',s['id'],s['name'],'|','fight' if s['waves'] else 'story','boss' if s['boss'] else '','words',w,'joins',s.get('joins') or ''); print('\n'.join(out))
print('TOTAL',tot)
