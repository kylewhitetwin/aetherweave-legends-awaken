#!/bin/bash
# The two campaign tunings (30 Dec 2026). Tools/sim/campaign_plan.sh A|B|0   Writes Tools/sim/plans/campaign_<plan>.tsv; changes nothing in the game.
# Columns: fight, kind, chapter, enemy HP (power), enemy ATK (attack), then win %, Ultimates a hero, % of heroes with none, turns, weakest team's win %.
set -e
cd "$(dirname "$0")/../.."
P="${1:-0}"; B=Tools/sim/build; mkdir -p $B Tools/sim/plans
mcs -nowarn:0649,0414,0169,0219 -target:library -out:$B/rt.dll Tools/stubs/UnityEngine.cs Tools/stubs/Unity3D.cs Tools/stubs/Render.cs Tools/stubs/Anim.cs Tools/stubs/Lifecycle.cs $(find Assets/Aetherweave/Scripts/Runtime -name '*.cs')
sed '/^if(mode=="campaign"){/,$d' Tools/sim/score_body.cs | cat - Tools/sim/campaign_plan_body.cs > $B/cp_body.cs
python3 Tools/sim/gen_sim3.py $B/cp_body.cs $B/CP.cs
mcs -nowarn:0649,0414,0169,0219,0162 -out:$B/cp.exe -r:$B/rt.dll $B/CP.cs
N=$(nproc); pids=(); for ((i=0;i<N;i++)); do PLAN=$P AW_PART=$i/$N mono $B/cp.exe x > $B/cp_$i.tsv & pids+=($!); done
for p in "${pids[@]}"; do wait $p; done
cat $B/cp_*.tsv | grep ^W | cut -f2-7 | sort -V > Tools/sim/plans/campaign_$P.tsv; echo "Results: Tools/sim/plans/campaign_$P.tsv"
