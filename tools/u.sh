# u.sh <method> <log> : run a Unity batch method
SP=/private/tmp/claude-503/s/869320011630/scratchpad
/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath ~/wawa/airport -executeMethod $1 -logFile $SP/$2.log; echo "exit $?"
grep -hE '^SIMTEST|error CS|^BUILD|^[A-Za-z.]*Exception' $SP/$2.log | sort -u | head -60
