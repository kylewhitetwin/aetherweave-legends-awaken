#!/bin/bash
# Compiles every runtime and editor script against the stubs to catch C# errors without opening Unity.
cd "$(dirname "$0")/.."
mcs -nowarn:0649,0414,0169,0219 -target:library -out:/tmp/aw_check.dll Tools/stubs/UnityEngine.cs Tools/stubs/UnityIMGUI.cs $(find Assets/Aetherweave/Scripts -name '*.cs') && echo "OK: all scripts compile"
