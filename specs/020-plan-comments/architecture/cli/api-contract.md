# Command contract: VizArchitect.App.Cli

All `comment` commands are **plan only** (`--plan` or `VIZARCHITECT_PLAN`) and fail as `rule`
without a plan. Writes take no edit lock and no `--session`; they never fail as `locked`.

```text
target  = <box> | line:<pattern-id>:<from-box>-><to-box>
          box: system | external-system:<id> | component:<id> | build-unit:<component>/<id>
               | package:<name>@<version> | package-group:<id> | node:<owner>#<key> | <member> step <key>
author  = { name, isAgent }
```

## `comment list` [NEW]

```text
Takes:   --on <target>   only threads on this target
         --waiting       only threads whose last note isn't from an agent
         --plan
Prints:  { threads: [ { id, on: [target], inside?: box, insideWorld?: bool,
                        author, replyCount, lastReplyBy?: author } ] }
Fails:   usage (bad target), folder, disk, rule (no plan; --on names nothing in the plan)
```

## `comment show <thread>` [NEW]

```text
Takes:   <thread>, --plan
Prints:  { thread: { id, on: [target], inside?: box, insideWorld?: bool,
                     notes: [ { id, author, writtenAt, editedAt?, text } ] } }   comment first
Fails:   usage, folder, disk, rule (no plan; no such thread, or out of date)
```

## `comment add [<target>...]` [NEW]

```text
Takes:   <target>...           one or more (none only with --inside: the world view)
         --message <markdown>  required
         --inside              inside comment: on the one box given, or the world view with none
         --plan
Prints:  {}
Fails:   usage (bad target; no target without --inside; more than one with --inside), folder, disk,
         rule (no plan; blank message; a target not in the plan)
```

## `comment reply <thread>` [NEW]

```text
Takes:   <thread>, --message <markdown> required, --plan
Prints:  {}
Fails:   usage, folder, disk, rule (no plan; blank message; no such thread)
```

## `comment edit <thread> <note>` [NEW]

```text
Takes:   <thread>, <note>, --message <markdown> required, --plan
Prints:  {}
Fails:   usage, folder, disk, rule (no plan; blank message; no such thread or note; not your note)
```

## `comment remove <thread> <note>` [NEW]

```text
Takes:   <thread>, <note>, --plan      the comment's note removes the whole thread
Prints:  {}
Fails:   usage, folder, disk, rule (no plan; no such thread or note; not your note)
```

`--message` is used because `--text` already asks for readable output. `describe`, the man page,
`docs/cli/commands.md`, `answers-and-failures.md` and a new `docs/cli/guides/comments.md` cover the
group.
