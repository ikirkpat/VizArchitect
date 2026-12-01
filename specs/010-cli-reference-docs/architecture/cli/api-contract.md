# API contract: VizArchitect.App.Cli

Commands are the CLI's endpoints. Every answer is `{ ok: true, result }` or
`{ ok: false, error: { kind, message, lock? } }` unless noted. Exit codes: 0 ok, 1 error, 2 usage.

## `man` [NEW]

```text
vizarchitect man [--install] [--json] [--text]
```

| Call | Success (exit 0) |
|---|---|
| `man` | the roff text of `vizarchitect.1`, not JSON |
| `man --json` | `{ ok: true, result: { page: string } }` |
| `man --install` | `{ ok: true, result: { installedTo: string, manPath: string } }` |

| Failure | `error.kind` | Exit |
|---|---|---|
| Page file missing or unreadable; can't write the man folder | `disk` | 1 |
| Unknown option | `usage` | 2 |

Failures are always JSON (`--text` gives text). `--folder` is accepted and ignored, as for
`describe`.

## `describe` [CHANGED]

```text
{ ok: true, result: {
    commands: [{
      path, description, arguments, options, result,      // unchanged
      resultFields: [{ name: string, meaning: string }],   // NEW
      failures: [{ kind: string, when: string }]           // NEW
    }],
    docs: { manPage: string, folder: string }              // NEW: "man vizarchitect", full path
} }
```

The failures are unchanged: `usage` (2).

## Root `--help` [CHANGED]

The app description names `vizarchitect man` and the docs folder beside the app. No shape change.

## Every other command

No change to what it takes or prints. Each now declares its result fields and failures, which
only `describe` shows.
