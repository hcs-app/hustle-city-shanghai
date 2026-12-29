SP=/private/tmp/claude-503/s/869320011630/scratchpad; cd ~/wawa/hupiao
gpu(){ ioreg -r -d 1 -c IOAccelerator | grep -o '"Device Utilization %"=[0-9]*' | head -1 | cut -d= -f2; }
one(){ # 名字 app 宽 高 其余参数
 n=$1; app=$2; w=$3; h=$4; shift 4; L=$SP/big.log; rm -f $L
 open -g -n $app --args -shot $SP/hshots -tour -only "$@" -screen-fullscreen 0 -screen-width $w -screen-height $h -logFile $L
 for i in $(seq 90); do sleep 1; grep -q "SHOT 店0\|SHOT 店5" $L 2>/dev/null && break; [ $i = 40 ] && G=$(gpu); done; pkill -9 -f "$app.*$L"; echo "$n ${w}x$h 显卡 ${G}%"; grep "帧率" $L | sed 's/搭画面.*帧率/帧率/' | cut -c1-60; sleep 6; }
one 旧版5K Build/HustleCityShanghai.app 5120 2756
one 新版 BuildNext/HustleCityShanghai.app 2560 1378
