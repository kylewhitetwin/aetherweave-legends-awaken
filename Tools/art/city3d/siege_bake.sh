#!/bin/bash
# every look of Chapter XI's city, one after another (from /tmp/cm)
cd /tmp/cm
for L in 3 2 1; do export LOOK=$L
python3 -c "
import sys;sys.path.insert(0,'/tmp/cm');import siege,json
siege.build([tuple(map(float,l.split())) for l in open('/tmp/blocks.txt')]);json.dump(dict(fires=siege.FIRES,smoke=siege.SMOKE),open('/tmp/cm/fires_%d.json'%siege.LOOK,'w'))"
python3 siege_ground.py && python3 siege_export.py; done
