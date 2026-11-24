#!/usr/bin/env bash
# Stop hook for mich-implement: refuses to let the session stop while the tracked task list
# still has unchecked tasks, unless the run is paused to ask the user something. In incremental
# mode (tasks written as the run goes) it also refuses while no task is open, until track.sh finish.
set -uo pipefail

session="$(jq -r '.session_id // empty')"
marker="$(cd "$(dirname "$0")/.." && pwd)/.state/$session"

[ -n "$session" ] && [ -f "$marker" ] || exit 0
grep -q '^BLOCKED:' "$marker" && exit 0

tasks_file="$(head -n 1 "$marker")"
[ -f "$tasks_file" ] || exit 0

open="$(grep -cE '^[[:space:]]*- \[ \] T[0-9]+' "$tasks_file" || true)"
if [ "$open" -eq 0 ]; then
    grep -qx 'INCREMENTAL' "$marker" || exit 0
    {
        echo "mich-implement is not done: tasks are being written as the run goes, and finish has not run."
        echo "Write the next task to $tasks_file, complete it and check it off. If every part of the"
        echo "design is built and checked off, run the skill's finish step instead."
    } >&2
    exit 2
fi

next="$(grep -m 1 -E '^[[:space:]]*- \[ \] T[0-9]+' "$tasks_file" | sed -E 's/^[[:space:]]*//')"
{
    echo "mich-implement is not done: $open task(s) are still unchecked in $tasks_file."
    echo "Next open task: $next"
    echo "Keep going. Complete it and check it off. If you truly need the user's decision, run"
    echo "the skill's track.sh block step first, then ask."
} >&2
exit 2
