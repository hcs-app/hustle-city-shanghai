SP=/private/tmp/claude-503/s/869320011630/scratchpad
/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath ~/wawa/hupiao -executeMethod $1 $3 -logFile $SP/$2.log; echo "exit $?"
grep -hE '^TEST|error CS|^BUILD|^[A-Za-z.]*Exception|[Ss]hader error' $SP/$2.log | sort -u | cut -c1-900 | head -60
