# writes chapters' scripts again from the content file: python3 sync.py 1 2 3
exec(open('/tmp/st.py').read())
for ch in sys.argv[1:]:
    f='Tools/story/campaign_ch%s.py'%ch
    for s in [x['id'] for x in d['stages'] if x['id'].split('-')[0]==ch]:
        def src(t):
            if 'stage("%s",'%s not in t: print('no',s); return t
            a=t.index('stage("%s",'%s); b=t.find('\nstage("',a); b=b+1 if b>=0 else re.compile(r'\n\n+(?=def |if |#)').search(t,a).end()-1
            blk=t[a:b]; m=re.search(r',(?:\s*#[^\n]*)?\n      ',blk); head=blk[:m.start()] if m else blk.rstrip().rstrip(')').rstrip(',')
            def sc(k):
                x=SC.get(ST[s].get(k) or ''); return 'None' if not x else '(%s, "%s", [\n'%(json.dumps(x['title'],ensure_ascii=False),x['background'])+dump(x['lines'])+'      ])'
            return t[:a]+head+',\n      '+sc('intro')+(',\n      '+sc('outro') if ST[s].get('outro') else '')+')\n\n'+t[b:].lstrip('\n')
        edit(f,src)
