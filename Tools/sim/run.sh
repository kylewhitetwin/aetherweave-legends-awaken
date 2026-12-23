#!/bin/bash
# Headless balance simulator. Run from anywhere:  Tools/sim/run.sh <mode> [args]
# Modes: trials | towers [fit|late] | fit2 | dungeon <days> <levels,csv> <profiles,csv> "<team;team>" | classes <level> <profile> | heal
# Needs mono (mcs + mono) and python3. Compiles the game's runtime scripts against Tools/stubs (no Unity needed).
set -e
cd "$(dirname "$0")/../.."
B=Tools/sim/build; mkdir -p $B
mcs -nowarn:0649,0414,0169,0219 -target:library -out:$B/rt.dll Tools/stubs/UnityEngine.cs Tools/stubs/Unity3D.cs Tools/stubs/Render.cs Tools/stubs/Anim.cs Tools/stubs/Lifecycle.cs $(find Assets/Aetherweave/Scripts/Runtime -name '*.cs')
python3 Tools/sim/gen_sim3.py Tools/sim/sim3_body.cs $B/T7.cs
mcs -nowarn:0649,0414,0169,0219,0162 -out:$B/t7.exe -r:$B/rt.dll $B/T7.cs
mono $B/t7.exe "$@"
