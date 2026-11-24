#!/usr/bin/env bash
# Tracks which task list a mich-implement run is working through, so the Stop hook can check it.
#
#   track.sh start <session-id> <tasks-file> [--incremental]
#                                              begin tracking a task list; --incremental means
#                                              tasks are written as the run goes, so the run is
#                                              not done until finish, even with no open task
#   track.sh block <session-id> <reason>       pause: let the session stop to ask the user
#   track.sh resume <session-id>               clear the pause
#   track.sh status <session-id>               print the open task count
#   track.sh finish <session-id>               stop tracking (only once no task is open)
set -euo pipefail

state_dir="$(cd "$(dirname "$0")/.." && pwd)/.state"
action="${1:?action required}"
session="${2:?session id required}"
marker="$state_dir/$session"

open_tasks() {
    grep -cE '^[[:space:]]*- \[ \] T[0-9]+' "$1" || true
}

case "$action" in
    start)
        tasks_file="$(realpath "${3:?tasks file required}")"
        mkdir -p "$state_dir"
        printf '%s\n' "$tasks_file" > "$marker"
        if [ "${4:-}" = "--incremental" ]; then
            echo "INCREMENTAL" >> "$marker"
            echo "Tracking $tasks_file incrementally: run finish once every task is written and done."
        else
            echo "Tracking $tasks_file: $(open_tasks "$tasks_file") open task(s)."
        fi
        ;;
    block)
        printf 'BLOCKED: %s\n' "${3:?reason required}" >> "$marker"
        echo "Paused. The session may stop to ask the user."
        ;;
    resume)
        sed -i '/^BLOCKED:/d' "$marker"
        echo "Resumed."
        ;;
    status)
        tasks_file="$(head -n 1 "$marker")"
        echo "$(open_tasks "$tasks_file") open task(s) in $tasks_file"
        ;;
    finish)
        tasks_file="$(head -n 1 "$marker")"
        open="$(open_tasks "$tasks_file")"
        if [ "$open" -ne 0 ]; then
            echo "Cannot finish: $open task(s) still open in $tasks_file" >&2
            exit 1
        fi
        rm -f "$marker"
        echo "All tasks complete. Tracking stopped."
        ;;
    *)
        echo "Unknown action: $action" >&2
        exit 1
        ;;
esac
