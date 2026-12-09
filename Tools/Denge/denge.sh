#!/bin/bash
# kullanım: denge.sh <çıktı.jsonl> <maç sayısı> <eşleşmeler (virgüllü çift, | ile ayrılmış)> [paralel]
OUT="$1"; N="$2"; IFS='|' read -ra PAIRS <<< "$3"; PAR="${4:-6}"
cd "/d/Benim Oyun"; mkdir -p Logs/denge; : > "$OUT"
run() { i=$1; pair=$2; timeout 900 Builds/Server/OrduServer.exe -botvsbot -botfaction "$pair" -seed $((1000+i)) -port $((7800+i)) \
  -statsout "$OUT" -batchmode -nographics -logFile "Logs/denge/m$i.log" >/dev/null 2>&1; }
for ((i=0;i<N;i++)); do
  pair=${PAIRS[$((i % ${#PAIRS[@]}))]}
  run $i "$pair" &
  while [ $(jobs -rp | wc -l) -ge $PAR ]; do sleep 1; done
done
wait
wc -l < "$OUT"
