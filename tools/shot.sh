SP=/private/tmp/claude-503/s/869320011630/scratchpad; mkdir -p $SP/shots
A=~/wawa/airport/Build/机场老板.app; perl -e 'alarm 60; exec @ARGV' "$A/Contents/MacOS/"* -shot $SP/shots -screen-width 1440 -screen-height 900 -logFile $SP/play.log
echo "exit $?"; grep -E '^SHOT|^GUIDE|^[A-Za-z.]*Exception|^  at ' $SP/play.log | head -30
