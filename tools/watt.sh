# 量处理器和显卡占用：普通 / 省电，各 12 秒；结束直接强停，不写存档
cd ~/wawa/hupiao
gpu(){ ioreg -r -d 1 -c IOAccelerator | grep -o '"Device Utilization %"=[0-9]*' | head -1 | cut -d= -f2; }
S=0; for i in 1 2 3 4 5 6; do S=$((S+$(gpu))); sleep 1; done; echo "游戏没开 显卡 $((S/6))%"
for m in "" "-eco"; do open -g -n BuildNext/HustleCityShanghai.app --args -awake $m -screen-fullscreen 0 -screen-width 1200 -screen-height 768 -logFile ~/Library/Logs/hupiao-watt.log; P=; for i in $(seq 20); do sleep 1; P=$(pgrep -f "BuildNext/HustleCityShanghai.app/Contents/MacOS" | head -1); [ -n "$P" ] && break; done; [ -z "$P" ] && { echo "模式[$m] 没启动"; continue; }; sleep 13; S=0; C=0; for i in $(seq 10); do S=$((S+$(gpu))); sleep 1; done; C=$(top -l 2 -s 4 -pid $P -stats cpu | tail -1); echo "模式[${m:-普通}] 显卡 $((S/10))% 处理器 $C%"; kill -9 $P; sleep 9; done
