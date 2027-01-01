#!/bin/bash
# Draws a battle place outside Unity, from the game's own C# and shader maths. Needs mcs/mono and: pip install moderngl numpy pillow assimp-py
#   Tools/art/stage3d/run.sh "City Day Clear+Upset" [quality 0-2]   -> Tools/sim/build/stage3d/out.png, out_win.png, out_end.png
# Close to Unity (checked on 1-1, 31 Dec) but not the same: always look in Unity (Battle Stage Lab) before calling it done.
# City and jungle so far (see the Build line in Dump.cs). draw.py alone draws without the new shaders.
set -e; H="$(cd "$(dirname "$0")" && pwd)"; export AW="$(cd "$H/../../.." && pwd)"; W="$AW/Tools/sim/build/stage3d"; mkdir -p "$W/stubs"
cp "$AW"/Tools/stubs/{UnityEngine,Unity3D,Render,Anim,Lifecycle}.cs "$W/stubs/"; cp "$H"/*.py "$H/Dump.cs" "$W/"; cd "$W"; python3 patch.py
mcs -nowarn:0649,0414,0169,0219,0162 -target:library -out:rt.dll stubs/*.cs $(find "$AW/Assets/Aetherweave/Scripts/Runtime" -name '*.cs') 2>&1 | grep -v warning || true
mcs -nowarn:0649 -r:rt.dll -out:dump.exe Dump.cs 2>&1 | grep -v warning || true
[ -d models ] || python3 models.py
mono dump.exe out "$1" "${2:-2}"; python3 after.py out
