# D5: What does the command-line app print?

## Decision (2026-11-30)

Decided: CLI output records ([cli-output-records.md](cli-output-records.md)).

## What this decision is solving

Answers are JSON by default, or readable text with `--text` (request OQ6), with a fixed, documented
shape that doesn't change between runs (non-functional requirement).

| Today | Where |
|---|---|
| Core.Api hands front ends immutable DTOs | `docs/architecture/modules/VizArchitect.Core.Api.md` |
| DTOs carry Domain.Common value types (`ItemId`, `CodePath`, `CodeKey`) | e.g. `src/Core/VizArchitect.Core.Api/BuildUnitDto.cs` |
| Core.Api changes whenever a screen needs something new | e.g. `CodeBoxDto.Distance`, added for layout |

## Fixed whatever is picked

- Every answer is one JSON object: `{ "ok": true, "result": … }` or
  `{ "ok": false, "error": { "kind": …, "message": … } }`, with exit code 0 or 1 (2 for a bad
  command line).
- `--text` prints the same content as readable lines.

## The question

> "Is the JSON the command-line app prints its own shape, or Core.Api's DTOs serialized as they are?"

## Why it matters

The request asks for a shape that stays fixed for agents. Core.Api's DTOs are shaped for the
desktop's screens and change with them (`VizArchitect.Core.Api.md`, "One method per user action").

## Options

| Option | File | Summary |
|---|---|---|
| CLI output records | [cli-output-records.md](cli-output-records.md) | The CLI maps DTOs to its own small records and prints those |
| Serialize the DTOs | [serialize-dtos.md](serialize-dtos.md) | Print Core.Api's DTOs directly, with converters for the value types |

## Recommendation

**CLI output records.** The agent's contract stays fixed even when a screen-driven DTO changes, and
it leaves out screen-only fields (layout distance, base-type text). Serializing the DTOs is less
code and fine if we accept that the JSON shape follows the desktop's needs.
