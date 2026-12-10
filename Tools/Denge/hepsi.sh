#!/bin/bash
# 4 milletin bütün eşleşmeleri, her biri N maç (taraf değiştirerek). Kullanım: hepsi.sh <etiket> [N]
T="$1"; N="${2:-40}"; S="$(cd "$(dirname "$0")" && pwd)"; L="D:/Benim Oyun/Logs/denge"
U="/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"; cd "/d/Benim Oyun"
if [ -n "$APPLY" ]; then "$U" -batchmode -quit -projectPath "D:/Benim Oyun" -executeMethod OrduMenu.ApplyUnitSpecsBatch -logFile Logs/apply.log || exit 1; fi
"$U" -batchmode -quit -projectPath "D:/Benim Oyun" -executeMethod OrduMenu.BuildServer -logFile Logs/bs.log || { grep "error CS" Logs/bs.log | head -3; exit 1; }
F=(osmanli habsburg fransa ingiltere)
for ((a=0;a<4;a++)); do for ((b=a+1;b<4;b++)); do
  "$S/denge.sh" "$L/h${T}_${F[a]}_${F[b]}.jsonl" $N "${F[a]},${F[b]}|${F[b]},${F[a]}" 8 >/dev/null
done; done
export PYTHONIOENCODING=utf-8
python - "$L" "$T" <<'PY'
import json,sys,glob,collections
L,T=sys.argv[1],sys.argv[2]
tot=collections.Counter(); n=collections.Counter(); side=collections.Counter()
for f in sorted(glob.glob(f"{L}/h{T}_*.jsonl")):
    ms=[json.loads(l) for l in open(f,encoding='utf-8')]
    c=collections.Counter()
    for m in ms:
        fs=[m['f0'],m['f1']]; w=m['winner']
        for x in fs: n[x]+=1
        if w in (0,1): c[fs[w]]+=1; tot[fs[w]]+=1; side[w]+=1
        else: tot['ber']+=0
    a,b=sorted({m['f0'] for m in ms}|{m['f1'] for m in ms})
    print(f"{a:10} {c[a]:3} – {c[b]:3} {b}")
print("toplam kazanma %:", {k: f"{100*tot[k]/n[k]:.0f}" for k in n}, " güney/kuzey:", dict(side))
PY
