cd ~/wawa/hupiao || exit 1
on(){ ps -axo command | grep "/Build/HustleCityShanghai.app/Contents/MacOS/" | grep -qv -e grep -e zsh; }
while on; do sleep 3; done; sleep 2
[ -d BuildReady/HustleCityShanghai.app ] || exit 1
mkdir -p BuildOld; rm -rf BuildOld/HustleCityShanghai.app; mv Build/HustleCityShanghai.app BuildOld/ && mv BuildReady/HustleCityShanghai.app Build/ && echo 已换上新版
