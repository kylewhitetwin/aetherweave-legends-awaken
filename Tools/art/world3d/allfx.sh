cd /tmp/wm; rm -f fx.done
for n in olmec intipacha village volcano forest desert city whole; do python3 fxpass.py $n > fxp_$n.log 2>&1; done
touch fx.done
