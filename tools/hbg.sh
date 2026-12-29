# 后台跑新版：$1 = 日志名，其余为参数；不抢焦点
SP=/private/tmp/claude-503/s/869320011630/scratchpad; L=$SP/$1.log; shift; rm -f $L
open -g -n ~/wawa/hupiao/BuildNext/HustleCityShanghai.app --args -shot $SP/hshots "$@" -screen-fullscreen 0 -screen-width 1200 -screen-height 768 -logFile $L
sleep 5; for i in $(seq 200); do pgrep -f "BuildNext/HustleCityShanghai.app.*$L" >/dev/null || break; sleep 1; done; pkill -f "BuildNext/HustleCityShanghai.app.*$L" && echo 超时强停
grep -E '^SHOT|Exception|^  at ' $L | cut -c1-230 | head -45
