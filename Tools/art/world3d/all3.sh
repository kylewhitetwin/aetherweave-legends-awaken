export FINE=1
cd /tmp/wm; rm -f h/*
for v in whole coast north south east middle west; do VIEW=$v python3 scene3.py pics; done
touch pics3.done
for v in whole coast north south east middle west; do VIEW=$v python3 scene3.py film; done
touch film3.done
