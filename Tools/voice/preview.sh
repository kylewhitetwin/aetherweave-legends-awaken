#!/bin/bash
# Renders each hero's babble voice (talk, happy, skill shout, ultimate cry) to Tools/voice/out/<id>.wav.
# Uses the game's own Voice.Profile and VoiceSynth, so what you hear is what plays in game.
set -e
cd "$(dirname "$0")/../.."
B=Tools/sim/build; mkdir -p $B Tools/voice/out
mcs -nowarn:0649,0414,0169,0219 -target:library -out:$B/rt.dll Tools/stubs/UnityEngine.cs $(find Assets/Aetherweave/Scripts/Runtime -name '*.cs')
python3 -c "
import json
for c in json.load(open('Assets/Aetherweave/Content/default_content.json'))['characters']:
    print(c['id'], c.get('personality','Honorable'), c.get('voicePitch',1), sep='\t')
" > $B/voices.tsv
mcs -nowarn:0649 -out:$B/voice.exe -r:$B/rt.dll Tools/voice/preview.cs
MONO_PATH=$B mono $B/voice.exe $B/voices.tsv Tools/voice/out
