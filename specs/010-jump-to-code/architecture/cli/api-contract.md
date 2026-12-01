# CLI contract changes

## `map show --scope <scope> [--open …] …` [CHANGED]

Arguments and options: unchanged. Result `{ "codeMap": { boxes, lines, crumbs } }`, unchanged
except each box (and its `children`):

| Field | Type |
|---|---|
| `code` [NEW] | object, left out when the box has nothing to open |
| `code.file` | string, full path on this machine; left out with a problem |
| `code.path` | string, inside the code location; left out with no code location |
| `code.line` | number, 1-based; left out for a build unit or code file |
| `code.problem` | string; left out when found |

Errors: unchanged (`usage`, `rule`, `folder`, `disk`). The `describe` output lists the new field.
