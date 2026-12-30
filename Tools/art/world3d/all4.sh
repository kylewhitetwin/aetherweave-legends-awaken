cd /tmp/wm
for v in whole c2 c7 c3 c4 c5 c6 c8 c9 c10; do VIEW=$v FINE=1 python3 scene3.py pics > p_$v.log 2>&1; done
echo done > all4.done
