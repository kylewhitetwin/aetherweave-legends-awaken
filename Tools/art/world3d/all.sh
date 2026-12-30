cd /tmp/wm; rm -f f/*
for v in whole coast north south east middle; do VIEW=$v python3 scene.py pics; done
touch pics.done
for v in whole coast north south east middle; do VIEW=$v python3 scene.py film; done
touch film.done
