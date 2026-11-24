#!/usr/bin/env python3
"""Print the new-file-side line ranges a GitHub PR review can comment on.

Reads a unified diff (e.g. `gh pr diff <n>`) on stdin. GitHub accepts an inline review comment
with `side: RIGHT` only on lines inside a diff hunk: added lines and unchanged context lines.

Output, one file per line:
    path/to/file.ext: 10-24, 40-52
Deleted files are omitted, since they have no new-file side to comment on.
"""

import re
import sys

HUNK_HEADER = re.compile(r"^@@ -\d+(?:,\d+)? \+(\d+)(?:,\d+)? @@")


def to_ranges(lines):
  ranges = []
  for line in sorted(set(lines)):
    if ranges and line == ranges[-1][1] + 1:
      ranges[-1][1] = line
    else:
      ranges.append([line, line])
  return ", ".join(f"{start}-{end}" if start != end else f"{start}" for start, end in ranges)


def parse(diff_lines):
  commentable = {}
  current_path = None
  new_line = 0
  is_in_hunk = False

  for raw in diff_lines:
    line = raw.rstrip("\n")

    if line.startswith("diff --git "):
      current_path = None
      is_in_hunk = False
      continue

    if line.startswith("+++ "):
      target = line[4:]
      current_path = None if target == "/dev/null" else target.removeprefix("b/")
      is_in_hunk = False
      continue

    header = HUNK_HEADER.match(line)
    if header:
      new_line = int(header.group(1))
      is_in_hunk = current_path is not None
      continue

    if not is_in_hunk:
      continue

    if line.startswith("+") or line.startswith(" ") or line == "":
      commentable.setdefault(current_path, []).append(new_line)
      new_line += 1
    elif line.startswith("-") or line.startswith("\\"):
      continue
    else:
      is_in_hunk = False

  return commentable


def main():
  commentable = parse(sys.stdin)
  for path in sorted(commentable):
    print(f"{path}: {to_ranges(commentable[path])}")


if __name__ == "__main__":
  main()
