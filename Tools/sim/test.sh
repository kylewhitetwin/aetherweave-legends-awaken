#!/bin/bash
# Logic tests for gacha, pity, ascension, weapons, relics, dungeon, login, save migration and class mechanics. Prints PASS/FAIL lines.
set -e
cd "$(dirname "$0")/../.."
B=Tools/sim/build; mkdir -p $B
python3 Tools/story/pictures.py --check
python3 Tools/phone_check.py
mcs -nowarn:0649,0414,0169,0219 -target:library -out:$B/rt.dll Tools/stubs/UnityEngine.cs Tools/stubs/Unity3D.cs Tools/stubs/Render.cs Tools/stubs/Anim.cs Tools/stubs/Lifecycle.cs $(find Assets/Aetherweave/Scripts/Runtime -name '*.cs')
python3 Tools/sim/gen_sim3.py Tools/sim/test_body.cs $B/T8.cs
mcs -debug -nowarn:0649,0414,0169,0219,0162 -out:$B/t8.exe -r:$B/rt.dll $B/T8.cs
mono --debug $B/t8.exe
