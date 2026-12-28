#!/bin/bash
# Fight length: see fit_length_body.cs. About half a minute. Writes Tools/sim/out/fit_length.tsv; changes nothing in the game.
set -e
cd "$(dirname "$0")/../.."
B=Tools/sim/build; O=Tools/sim/out; mkdir -p $B $O
mcs -nowarn:0649,0414,0169,0219 -target:library -out:$B/rt.dll Tools/stubs/UnityEngine.cs Tools/stubs/Unity3D.cs Tools/stubs/Render.cs Tools/stubs/Anim.cs Tools/stubs/Lifecycle.cs $(find Assets/Aetherweave/Scripts/Runtime -name '*.cs')
sed '/^if(mode=="campaign"){/,$d' Tools/sim/score_body.cs | cat - Tools/sim/fit_length_body.cs > $B/fl_body.cs
python3 Tools/sim/gen_sim3.py $B/fl_body.cs $B/FL.cs
mcs -nowarn:0649,0414,0169,0219,0162 -out:$B/fl.exe -r:$B/rt.dll $B/FL.cs
N=$(nproc); pids=(); for ((i=0;i<N;i++)); do AW_PART=$i/$N mono $B/fl.exe x > $B/fl_$i.tsv & pids+=($!); done
for p in "${pids[@]}"; do wait $p; done
cat $B/fl_*.tsv | grep ^Z | sort -t$'\t' -k2V > $O/fit_length.tsv; echo "Results: $O/fit_length.tsv"
