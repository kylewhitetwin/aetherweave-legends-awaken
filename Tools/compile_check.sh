#!/bin/bash
# Compiles every runtime and editor script against the stubs to catch C# errors without opening Unity.
cd "$(dirname "$0")/.."
W="-nowarn:0649,0414,0169,0219"
# as in the editor, with every script; then as in a player build, with only the scripts that ship
mcs $AW_DEFINES -d:UNITY_EDITOR $W -target:library -out:/tmp/aw_check.dll Tools/stubs/*.cs $(find Assets/Aetherweave/Scripts -name "*.cs") && \
mcs $AW_DEFINES $W -target:library -out:/tmp/aw_check_player.dll Tools/stubs/*.cs $(find Assets/Aetherweave/Scripts/Runtime -name "*.cs") && echo "OK: all scripts compile"
