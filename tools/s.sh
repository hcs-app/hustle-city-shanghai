SP=/private/tmp/claude-503/s/869320011630/scratchpad
/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath ~/wawa/starship -executeMethod $1 -logFile $SP/$2.log; echo "exit $?"
grep -hE '^TEST|error CS|^BUILD|^[A-Za-z.]*Exception' $SP/$2.log | sort -u | head -40
