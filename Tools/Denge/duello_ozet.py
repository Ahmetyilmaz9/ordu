import json,sys,collections
ms=[json.loads(l) for l in open(sys.argv[1],encoding='utf-8') if l.strip()]
R=collections.OrderedDict()
for m in ms:
    side=[','.join(sorted(u['unit'] for u in m['units'] if u['team']==t for _ in range(u['bat']))) for t in (0,1)]
    key=tuple(sorted(side)); a,b=key
    r=R.setdefault(key,collections.Counter())
    r['n']+=1; r['sec']+=m['seconds']
    w=m['winner']
    if w in (0,1):
        r['A' if side[w]==a else 'B']+=1
        men=sum(u['men'] for u in m['units'] if u['team']==w); st=sum(u['standing']+u['routed'] for u in m['units'] if u['team']==w)
        r['left']+=st/men
    else: r['D']+=1
    if side[0]==a: r['A_south']+=1
print(f"{'A':28}{'B':28}{'A kazanır':>10}{'B kazanır':>10}{'beraber':>8}{'kazananda kalan':>16}{'süre':>6}")
for (a,b),r in R.items():
    wn=r['A']+r['B']
    print(f"{a:28}{b:28}{r['A']:>10}{r['B']:>10}{r['D']:>8}{(100*r['left']/wn if wn else 0):>15.0f}%{r['sec']/r['n']:>6.0f}")
