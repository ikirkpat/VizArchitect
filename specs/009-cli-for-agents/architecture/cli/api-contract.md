# API contract: VizArchitect.App.Cli [NEW]

The command line is this app's only interface. Every command:

- takes `--folder <path>` (default: the current folder) and `--text` (readable text instead of JSON);
- a change command also takes `--session <token>` (default: the `VIZARCHITECT_SESSION` environment
  variable); without one, it holds the edit lock only while it runs;
- prints one JSON object: `{ "ok": true, "result": <result> }`, or
  `{ "ok": false, "error": { "kind": "rule" | "folder" | "locked" | "disk" | "usage", "message": string, "lock"?: { holder, since, machine } } }`;
- exits `0` (ok), `1` (error) or `2` (bad command line: `kind: "usage"`).

`locked` means another app holds the edit lock; `lock` names it. A scope or box is written
`system`, `component:<id>`, `build-unit:<component>/<id>`, `package:<name>@<version>` or
`node:<owner>#<code key>`, where `<owner>` is a `build-unit:` or `package:` scope.

| Command | Takes | Result |
|---|---|---|
| `lock` | — | `{ session: string, since }` |
| `unlock` | `[--session <token>]` | `{}` |
| `describe` | — | `{ commands: [{ path: string, description: string, arguments: [{ name, required, description }], options: [...], result: string }] }` |
| `system show` | — | `{ id, name, description?, codeGrouping, lastRefreshedAt?, codeLocation? }` |
| `system create` | `<folder> --id --name [--description]` | the `system show` result |
| `system edit` | `--id --name [--description]` | the `system show` result |
| `component list` | — | `{ components: [{ id, name, description? }] }` |
| `component add` / `edit` / `remove` | `<id> --name [--description]` / `<id> [--new-id] --name [--description]` / `<id>` | `{ component }` / `{ component }` / `{}` |
| `build-unit list` | `[--component <id>]` | `{ buildUnits: [{ componentId, id, name, description?, codePath?, languageAdapter?, lastGeneratedAt?, codeProblem? }] }` |
| `build-unit add` / `edit` / `remove` | `<component> <id> --name [--description] [--code-path] [--adapter]` / same with `[--new-id]` / `<component> <id>` | `{ buildUnit }` / `{ buildUnit }` / `{}` |
| `external-system list` / `add` / `edit` / `remove` | as components | `{ externalSystems }` / `{ externalSystem }` / … / `{}` |
| `link list` | `[--scope <scope>]` | `{ links: [{ source, sourcePoint, target, targetPoint, pattern, isFromCode }] }` |
| `link targets` | `<source> --point <id>` | `{ targets: [{ item, pairs: [{ targetPoint, pattern }], refusedReason? }] }` |
| `link add` / `remove` | `<source> <target> --source-point --target-point --pattern` | `{ link }` / `{}` |
| `code generate` | `<build-unit scope>...` | `{ buildUnits: [{ componentId, id, lastGeneratedAt?, codeProblem? }] }` |
| `code refresh-all` | — | as `code generate` |
| `code grouping` | `namespace\|folder` | `{ codeGrouping }` |
| `code-location show` | — | `{ inUse?, machine?, shared?, picked }` |
| `code-location set` | `<path> --machine\|--shared` | the `code-location show` result |
| `code-location pick` | `machine\|shared` | the `code-location show` result |
| `map show` | `--scope <scope> [--open <box>...] [--packages] [--platform-libraries] [--no-other-build-units]` | `{ scope, path: [crumb], boxes: [{ key, kind, name, ownership, canOpen, isOpen, children: [...] }], lines: [{ from, to, pattern?, count, isRollUp, breakdown: [{ pattern, count, below: [...] }], mismatch?, isMissingReference }] }` |
| `find` | `<text> [--scope <scope>] [--everywhere]` | `{ items: [{ name, kind, context, place, level }] }` |
| `patterns list` | — | `{ patterns: [{ id, name, pairs: [{ sourcePoint, targetPoint }], blocksLoops, rollsUpInto? }], points: [{ itemKind, sourcePoints, targetPoints }] }` |

Error `kind`s come from: `DomainRuleException` → `rule`, `SystemFolderException` → `folder`,
`EditLockedException` → `locked` (with its holder and time), `IOException` / `UnauthorizedAccessException`
→ `disk`, a parse error → `usage`.
