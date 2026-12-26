# Look around the map

The map shows a system one level at a time: the system's components, a component's build units,
or the code inside a build unit. Reads never change the folder and need no lock.

## Start at the top

```console
$ vizarchitect system show
$ vizarchitect map show --scope system
{ "ok": true, "result": { "scope": "system", "path": [],
  "boxes": [
    { "key": "component:orders", "kind": "«component»", "name": "Orders", "ownership": "viewed", "canOpen": true, "isOpen": false, "children": [] },
    { "key": "component:billing", "kind": "«component»", "name": "Billing", "ownership": "viewed", "canOpen": true, "isOpen": false, "children": [] } ],
  "lines": [] } }
```

## Go down a level

Pass a box's `key` back as `--scope`:

```console
$ vizarchitect map show --scope component:orders
{ "ok": true, "result": { "scope": "component:orders", "path": [],
  "boxes": [
    { "key": "build-unit:orders/api", "kind": "«build unit»", "name": "Orders API", ... },
    { "key": "build-unit:orders/domain", "kind": "«build unit»", "name": "Orders domain", ... } ],
  "lines": [ { "from": "build-unit:orders/api", "to": "build-unit:orders/domain", "pattern": "package reference",
               "count": 1, "isRollUp": false, "breakdown": [], "isMissingReference": false } ] } }
```

Inside a build unit whose code has been read, the boxes are its namespaces (or folders), and
other build units it uses show as `otherOwned`:

```console
$ vizarchitect map show --scope build-unit:orders/api
{ "ok": true, "result": { "scope": "build-unit:orders/api",
  "path": [ { "name": "Orders API", "scope": "build-unit:orders/api" } ],
  "boxes": [
    { "key": "node:build-unit:orders/api#N:VizArchitect", "kind": "«namespace»", "name": "VizArchitect", "ownership": "viewed", ... },
    { "key": "component:orders", "kind": "«component»", "name": "Orders", "ownership": "otherOwned", "isOpen": true,
      "children": [ { "key": "build-unit:orders/domain", "kind": "«build unit»", "ownership": "otherOwned", ... } ] } ],
  "lines": [ { "from": "node:build-unit:orders/api#N:VizArchitect", "to": "build-unit:orders/domain", "pattern": "references",
               "count": 10, "isRollUp": true, "breakdown": [ { "pattern": "calls", "count": 10, "below": [] } ], ... } ] } }
```

## Open boxes without leaving the level

`--open` shows a box open, as expanding it on the map does. Give it once per box.

```console
$ vizarchitect map show --scope component:orders --open build-unit:orders/api
```

## Read the lines

- `count` is how many links a line stands for.
- `isRollUp: true` means the line rolls up links whose ends are inside a closed box.
  `breakdown` says which patterns they follow; open the box to see them one by one.
- `mismatch` says why a line's far end wasn't found, usually because the other build unit's
  code is out of date. `isMissingReference: true` means code uses a build unit no saved link
  references.

## See the architecture's regions

Regions are named areas an architect draws to group things, such as the layers of the system. They're
boxes with the kind `«region»`: `children` are the nodes and regions placed in one, and `region` is its look.
Pass one's key as `--scope` to see only what's in it:

```console
$ vizarchitect region list
$ vizarchitect map show --scope region:domain
```

`--scope world` shows the open system and the external systems it talks to.

## Find something by name

`find` looks from a level (`--scope`, default `system`): its own boxes first, then what's inside
them. `--everywhere` also looks in the rest of the system. Pass an item's `level` to
`map show --scope` to go to it.

```console
$ vizarchitect find SystemDto --everywhere
{ "ok": true, "result": { "items": [
  { "name": "SystemDto", "kind": "«record»", "context": ["Orders", "Orders API", "VizArchitect", "Core", "Api"],
    "place": "insideCurrentLevel", "level": "node:build-unit:orders/api#N:VizArchitect.Core.Api" }, ... ] } }
$ vizarchitect map show --scope node:build-unit:orders/api#N:VizArchitect.Core.Api
```

## List things

`component list`, `build-unit list`, `external-system list`, `region list`, `link list` and `patterns list` give
plain lists. `link list --scope component:orders` gives only the links touching a scope.
