#!/bin/bash
# kullanım: duello.sh <çıktı.jsonl> <tekrar> <eşleşme dosyası: satır "a,b vs c,d"> [paralel]
OUT="$1"; K="$2"; MF="$3"; PAR="${4:-6}"
cd "/d/Benim Oyun"; mkdir -p Logs/denge; : > "$OUT"
n=0
while read -r A _ B; do
  [ -z "$A" ] && continue
  for ((r=0;r<K;r++)); do
    if ((r%2)); then a0=$B; a1=$A; else a0=$A; a1=$B; fi
    timeout 900 Builds/Server/OrduServer.exe -botvsbot -botfaction osmanli,osmanli -army0 "$a0" -army1 "$a1" -seed $((2000+n)) \
      -port $((7800+n%500)) -statsout "$OUT" -batchmode -nographics -logFile "Logs/denge/d$((n%50)).log" >/dev/null 2>&1 &
    n=$((n+1))
    while [ $(jobs -rp | wc -l) -ge $PAR ]; do sleep 0.5; done
  done
done < "$MF"
wait; wc -l < "$OUT"
