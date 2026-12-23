# Command-line app: command contract changes

Every command takes the root options (`--system`, `--plan`, `--no-plan`, `--text`); change commands take
`--session`. Failure kinds and exit codes are today's.

## `region` [NEW]

| Command | Takes | Prints | Fails with |
|---|---|---|---|
| `region list` | — | `{ regions: [ region ] }` | read failures |
| `region show <id>` | `<id>` | `{ region }` | read failures; `rule` (no such region) |
| `region add <id>` | `--name` (required), `--description`, `--shape`, `--hollow`, `--color <#RRGGBB>`, `--parent <id>`, `--sub-region`, `--middle-of <id>`, `--level <scope>` (default `system`) | `{ region }` | `usage` (options that don't go together); change failures |
| `region edit <id>` | `--new-id`, `--name`, `--description`, `--shape`, `--hollow <true\|false>`, `--color`, `--parent <id>` (empty takes it out), `--sub-region`, `--middle-of <id>` (empty takes it out) | `{ region, dropped }` | `usage` (options that don't go together); change failures |
| `region share-equally <id>` | `--level <scope>` (required) | `{ region }` | change failures |
| `region remove <id>` | `<id>` | `{ removedRegions, removedLinks }` | change failures |
| `region revert <id>` | `<id>`; `--node <box>` reverts only that node's placement | `{}` | change failures |
| `region place <id> <box>…` | region ID, boxes | `{ region, dropped }` | change failures |
| `region take-out <box>…` | boxes | `{}` | change failures |
| `region arrange <id>` | `--level <scope>` (required), `--x`, `--y`, `--rotation`, `--width`, `--height`, `--middle-width`, `--middle-height`, `--share`, `--after <id>` (empty = first); or `--reset` | `{ region, dropped }` | change failures |

`arrange` keeps the fields left out. `--reset` clears all of them for that level. `--x` and `--y` go
together, as do `--width` and `--height`, and the two `--middle-` sizes. `--share` (0 to 1) and `--after` are
only for sub-regions. Giving a surrounded region `--x` and `--y` takes it out of the middle.

`--sub-region` needs a parent (`--parent`, or the one it already has) and can't go with `--shape`,
`--hollow` or `--middle-of`. `--middle-of` can't go with `--parent`. `region edit --parent` on a sub-region
takes it out of the region it divides.

**`region`:** `{ id, name, description?, shape?, hollow, color, parent?, isSubRegion, surroundedBy?, middle?, regions: string[], nodes: [ { box, name, isOnThisMachine } ], levels: [ { level, x?, y?, rotation?, width?, height?, middleWidth?, middleHeight?, order?, share? } ], links: [ link ], planStatus?, planProblem? }`

**`dropped`:** `{ placements: [ { box, name, region } ], links: [ link ], surroundings: [ { outer, inner } ] }`

## Changed commands

| Command | Change |
|---|---|
| `link list` | includes region connections |
| `link targets`, `add`, `remove`, `revert` | `<source>` and `<target>` also take `region:<id>` |
| `map show` | `--scope` also takes `world` and `region:<id>`; region boxes and region links are always included |
| `find` | also finds regions |
| `code move`, `build-unit move`, `package-group join` | print `+ droppedPlacements: [ { box, name, region } ]` |
| `system show` | the `changes` tree lists `region:<id>` and `node-in-region:<box>` |
| `comment` group | targets and `--inside` also take `region:<id>` |

**Box in `map show`:** `+ region?: { shape?, hollow, color, middle?, order?, share?, x?, y?, rotation?, width?, height?, middleWidth?, middleHeight? }`

## Text forms

| Form | Names |
|---|---|
| `region:<id>` | a region, as a box, scope, link end, plan item or comment target |
| `world` | the world view, as a scope |
| `external-system:<id>` | now also a box |
| `node-in-region:<box>` | a node's placement, as a plan item |

A nested region's `x` and `y` are measured from its parent region's center; `parent` says which one.
