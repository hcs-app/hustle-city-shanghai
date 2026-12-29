SP=/private/tmp/claude-503/s/869320011630/scratchpad; rm -f $SP/hshots/*.png
perl -e 'alarm 200; exec @ARGV' ~/wawa/hupiao/Build/HustleCityShanghai.app/Contents/MacOS/* -shot $SP/hshots -screen-width 1440 -screen-height 900 -logFile $SP/hplay.log > /dev/null 2>&1; echo "exit $?"
grep -E '^SHOT|Exception|^  at |shader|ERROR' $SP/hplay.log | sort | uniq -c | sort -k2 | cut -c1-300 | head -40
