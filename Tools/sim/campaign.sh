#!/bin/bash
# Campaign and event missions: win rate per hero level (5..50) for the starter team and a 5-star team, no gear.
set -e
cd "$(dirname "$0")/../.."
B=Tools/sim/build; mkdir -p $B
mcs -nowarn:0649,0414,0169,0219 -target:library -out:$B/rt.dll Tools/stubs/UnityEngine.cs Tools/stubs/Unity3D.cs Tools/stubs/Render.cs Tools/stubs/Anim.cs Tools/stubs/Lifecycle.cs $(find Assets/Aetherweave/Scripts/Runtime -name '*.cs')
python3 Tools/sim/gen_sim.py $B/T5.cs
mcs -nowarn:0649,0414,0169,0219,0162 -out:$B/t5.exe -r:$B/rt.dll $B/T5.cs
mono $B/t5.exe
