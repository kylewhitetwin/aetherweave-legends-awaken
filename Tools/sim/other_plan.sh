#!/bin/bash
# Events, towers, the Depths and the banner trial (30 Dec 2026). Tools/sim/other_plan.sh fit   finds their numbers; without "fit" it measures the game.
# Writes Tools/sim/plans/other_fit.tsv or other_now.tsv and changes nothing in the game: other_plan_apply.py does that. ONLYO="starlit 5,b01" does just those.
# Columns: fight, kind, level, enemy HP (power), enemy ATK (attack), then for each team: win %, Ultimates a hero, turns, weakest team's win %, rounds.
# Teams: the one the fight is made for, no duplicates, everyday, built 1/4, 1/2, 3/4, full, and the first one five levels up.
set -e
cd "$(dirname "$0")/../.."
B=Tools/sim/build; mkdir -p $B Tools/sim/plans; W=now; [ "$1" = fit ] && { W=fit; export FITO=1; }
mcs -nowarn:0649,0414,0169,0219 -target:library -out:$B/rt.dll Tools/stubs/UnityEngine.cs Tools/stubs/Unity3D.cs Tools/stubs/Render.cs Tools/stubs/Anim.cs Tools/stubs/Lifecycle.cs $(find Assets/Aetherweave/Scripts/Runtime -name '*.cs')
sed '/^if(mode=="towers"){/,$d' Tools/sim/score_body.cs | cat - Tools/sim/other_plan_body.cs > $B/op_body.cs
python3 Tools/sim/gen_sim3.py $B/op_body.cs $B/OP.cs
mcs -nowarn:0649,0414,0169,0219,0162 -out:$B/op.exe -r:$B/rt.dll $B/OP.cs
N=$(nproc); pids=(); for ((i=0;i<N;i++)); do AW_PART=$i/$N mono $B/op.exe x > $B/op_$i.tsv & pids+=($!); done
for p in "${pids[@]}"; do wait $p; done
cat $B/op_*.tsv | grep ^O | cut -f2- | sort -V > Tools/sim/plans/other_$W.tsv; echo "Results: Tools/sim/plans/other_$W.tsv"
