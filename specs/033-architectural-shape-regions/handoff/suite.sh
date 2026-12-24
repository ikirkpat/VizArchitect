#!/bin/bash
# Builds the solution, then runs every test project at once. Logs go to a new folder each time.
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)" || exit 1
dotnet build VizArchitect.sln 2>&1 | grep -E ' error |Error\(s\)' | sort -u
logs=$(mktemp -d)
net=tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests/VizArchitect.CodePort.Net.IntegrationTests.csproj
# The slowest project's two big classes share a collection, so they only overlap as two processes.
dotnet test "$net" --no-build --filter 'FullyQualifiedName~CSharpFlowTests' > "$logs/CodePort.Net.flows.log" 2>&1 &
dotnet test "$net" --no-build --filter 'FullyQualifiedName!~CSharpFlowTests' > "$logs/CodePort.Net.rest.log" 2>&1 &
for p in $(find tests -name '*Tests.csproj' | grep -v 'Performance\|CodePort.Net.Int'); do
  dotnet test "$p" --no-build > "$logs/$(basename "$p" .csproj).log" 2>&1 &
done
wait
grep -hE '\[FAIL\]|Passed!|Failed!' "$logs"/*.log | sort -u
echo "logs: $logs ($(ls "$logs" | wc -l) projects)"
