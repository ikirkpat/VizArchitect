# D3: How far are generated files shrunk?

## Decision (2026-12-09)

Decided: **Minify and drop empties** ([minify-and-drop-empties.md](minify-and-drop-empties.md)).

## What this decision is solving

The user asked to minify the generated files (request BC2). Minifying alone takes MiRead's biggest
file (the backend-tests code file, after flows move out) to about **47 MB**. Also leaving out
empty values (`null`s and empty lists) takes it to about **44 MB**.

| Current state | Where |
|---|---|
| One `JsonOptions` for every file: camelCase, `WriteIndented = true`, `IndentSize = 2`, writes `null`s | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:78` |
| Module rule: "Both JSON classes use `JsonSerializerDefaults.Web` … with `WriteIndented = true`" | `docs/architecture/modules/VizArchitect.Core.md` ("The system folder") |

**Fixed no matter which option:** build unit code files, flow files and external package files are
written without indenting; every other file stays indented. Reading accepts either.

## The question

> "Should generated files only be minified, or also leave out empty values?"

## Why it matters

Both are valid under the conventions once the module doc's indenting rule gets its exception. The
difference is size headroom against GitHub's 50 MB warning versus a second rule to keep up.

## Options

| Option | File | Summary |
|---|---|---|
| Minify only | [minify-only.md](minify-only.md) | No indenting or line breaks. Same fields as today. |
| Minify and drop empties | [minify-and-drop-empties.md](minify-and-drop-empties.md) | Also leave out `null` values and empty lists. |

## Recommendation

**Minify only.** It's what was asked, gets every MiRead file under both GitHub limits, and keeps
every field visible in a file. Pick **minify and drop empties** if you expect systems bigger than
MiRead, since it gives about 6% more room.
