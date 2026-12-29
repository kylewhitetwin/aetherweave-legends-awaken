cd /home/claude/repo; for f in Tools/story/campaign_ch*.py; do python3 -m py_compile $f || echo BAD $f; done; rm -rf Tools/story/__pycache__
bash Tools/compile_check.sh 2>&1 | tail -1; R=$(bash Tools/sim/test.sh 2>&1); echo "$R" | grep -a "FAIL\|error"; echo "$R" | tail -1
if echo "$R" | tail -1 | grep -q "ALL PASS"; then git add -A; git -c user.name="Claude" -c user.email="noreply@anthropic.com" commit -qm "$1 (owner, 28 Dec)"; git log --oneline | head -1 | cat; fi; git status --short | wc -l
