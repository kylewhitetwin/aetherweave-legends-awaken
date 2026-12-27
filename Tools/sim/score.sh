#!/bin/bash
# The balance scorecard. Tools/sim/score.sh [campaign|heroes|towers|events|all]   (all is the default; about 10 minutes)
# Also: fit and fitevents (find every fight's enemy HP and ATK; then run score_apply.py), recovery (who heals how much), power (team power by level).
# RUNS=60 fights per team and stage. Writes Tools/sim/out/score_<part>.tsv and prints the scorecard. Changes nothing in the game.
set -e
cd "$(dirname "$0")/../.."
B=Tools/sim/build; O=Tools/sim/out; mkdir -p $B $O
mcs -nowarn:0649,0414,0169,0219 -target:library -out:$B/rt.dll Tools/stubs/UnityEngine.cs Tools/stubs/Unity3D.cs Tools/stubs/Render.cs Tools/stubs/Anim.cs Tools/stubs/Lifecycle.cs $(find Assets/Aetherweave/Scripts/Runtime -name '*.cs')
python3 Tools/sim/gen_sim3.py Tools/sim/score_body.cs $B/S1.cs
mcs -nowarn:0649,0414,0169,0219,0162 -out:$B/score.exe -r:$B/rt.dll $B/S1.cs
N=$(nproc); W="${1:-all}"; [ "$W" = all ] && W="campaign heroes towers events"
for m in $W; do
  pids=(); for ((i=0;i<N;i++)); do AW_PART=$i/$N mono $B/score.exe $m > $B/part_$i.tsv & pids+=($!); done
  for p in "${pids[@]}"; do wait $p; done
  cat $B/part_*.tsv > $O/score_$m.tsv; rm -f $B/part_*.tsv
done
case "$W" in fit*|recovery|power|stars|goals) echo "Results: $O/score_$W.tsv";; *) python3 Tools/sim/score_report.py $W;; esac
