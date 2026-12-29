# 等用户关掉游戏满一分钟，再低优先级编译和测试；不自动换版
SP=/private/tmp/claude-503/s/869320011630/scratchpad
on(){ ps -axo command | grep "/Build/HustleCityShanghai.app/Contents/MacOS/" | grep -qv -e grep -e zsh; }
n=0; while [ $n -lt 12 ]; do if on; then n=0; else n=$((n+1)); fi; sleep 5; done
perl -e 'alarm 150; exec @ARGV' nice -n 15 zsh $SP/h.sh LifeTest.Run lt | grep -E "error CS|失败|bad=" | cut -c1-200
on && { echo 用户又开了游戏，先不编译; exit 0; }
zsh $SP/next.sh
