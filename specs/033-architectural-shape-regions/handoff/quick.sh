#!/bin/bash
# Usage: quick.sh core|coreit|desk|ui|cli ...   Builds once, then runs the named suites at the same time.
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)" || exit 1
errors=$(dotnet build VizArchitect.sln --no-restore 2>&1 | grep -E ' error ' | sort -u | cut -c1-280)
if [ -n "$errors" ]; then echo "$errors"; exit 1; fi
run() { dotnet test "$1" --no-build ${2:+--filter "$2"} 2>&1 | grep -E '\[FAIL\]|Passed!|Failed!' | sed 's/\[xUnit.net [0-9:.]*\]//' | cut -c1-200; }
for s in "$@"; do case $s in
  core) run tests/Core/VizArchitect.Core.Tests & ;;
  coreit) run tests/Core/VizArchitect.Core.IntegrationTests & ;;
  desk) run tests/Apps/VizArchitect.App.Desktop.Tests & ;;
  cli) run tests/Apps/VizArchitect.App.Cli.Tests & ;;
  ui) U=tests/Apps/VizArchitect.App.Desktop.UiTests; N='FullyQualifiedName~UiTests.'; X='FullyQualifiedName!~UiTests.'
      run $U "${N}M|${N}P" &
      run $U "${N}C|${N}B|${N}A" &
      run $U "${N}E|${N}F|${N}L|${N}R|${N}S" &
      run $U "${X}M&${X}P&${X}C&${X}B&${X}A&${X}E&${X}F&${X}L&${X}R&${X}S" & ;;
esac; done; wait
