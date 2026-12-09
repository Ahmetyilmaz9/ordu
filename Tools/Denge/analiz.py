import json,sys,collections
for path in sys.argv[1:]:
    ms=[json.loads(l) for l in open(path,encoding='utf-8') if l.strip()]
    wins=collections.Counter(); side=collections.Counter(); secs=[]
    U=collections.defaultdict(lambda: collections.Counter())
    for m in ms:
        f=[m['f0'],m['f1']]; w=m['winner']; secs.append(m['seconds'])
        if w in (0,1): wins[f[w]]+=1; side[w]+=1
        else: wins['berabere']+=1
        for u in m['units']:
            k=(f[u['team']],u['unit']); c=U[k]
            c['n']+=1; c['bat']+=u['bat']; c['men']+=u['men']; c['kills']+=u['kills']; c['surv']+=u['standing']+u['routed']
            c['win']+= (u['team']==w)
    print(f"== {path.split('/')[-1]}: {len(ms)} maç, kazanan {dict(wins)}, taraf (0=güney) {dict(side)}, ort. süre {sum(secs)/len(secs):.0f} sn")
    print(f"{'millet':10}{'birim':22}{'asker':>7}{'öldürme/asker':>15}{'öldürme/bölük':>15}{'sağ kalan %':>13}")
    for (fa,un),c in sorted(U.items()):
        print(f"{fa:10}{un:22}{c['men']/c['n']:7.0f}{c['kills']/c['men']:15.2f}{c['kills']/c['bat']:15.1f}{100*c['surv']/c['men']:12.0f}%")
