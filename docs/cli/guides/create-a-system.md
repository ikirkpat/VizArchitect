# Create a system

Make a new system, then add its parts. Every answer below is real output from the app.

## 1. Create it

Pick a folder that's empty or doesn't exist yet. The system is saved straight away, in a system
file named after its ID: here, `~/systems/shop/shop.vas`.

```console
$ vizarchitect system create ~/systems/shop --id shop --name Shop --description "The online shop"
{ "ok": true, "result": { "id": "shop", "name": "Shop", "description": "The online shop", "codeArtifacts": "machine", "codeArtifactsFolder": "/home/me/.local/share/VizArchitect/code-artifacts/shop" } }
```

If the folder already holds a system, you get a `rule` failure and nothing changes:

```console
$ vizarchitect system create ~/systems/shop --id x --name X
{ "ok": false, "error": { "kind": "rule", "message": "This folder already holds a system. Choose an empty folder or a new one." } }
```

## 2. Work in its folder

Run the rest from the system folder, or pass `--system ~/systems/shop/shop.vas` to every command.

```console
$ cd ~/systems/shop
```

## 3. Start a session

You're about to make several changes, so take the edit lock once for all of them.
See [edit-lock.md](edit-lock.md).

```console
$ vizarchitect lock
{ "ok": true, "result": { "session": "4535b425d0b44d0bb96f5c3d5cd3c368", "since": "2026-12-01T10:00:37.3486599-05:00" } }
$ export VIZARCHITECT_SESSION=4535b425d0b44d0bb96f5c3d5cd3c368
```

## 4. Add components, build units and external systems

```console
$ vizarchitect component add orders --name Orders --description "Takes orders"
{ "ok": true, "result": { "component": { "id": "orders", "name": "Orders", "description": "Takes orders" } } }
$ vizarchitect build-unit add orders api --name "Orders API"
{ "ok": true, "result": { "buildUnit": { "componentId": "orders", "id": "api", "name": "Orders API" } } }
$ vizarchitect build-unit add orders domain --name "Orders domain"
{ "ok": true, "result": { "buildUnit": { "componentId": "orders", "id": "domain", "name": "Orders domain" } } }
$ vizarchitect external-system add stripe --name Stripe
{ "ok": true, "result": { "externalSystem": { "id": "stripe", "name": "Stripe" } } }
```

An ID already in use is a `rule` failure:

```console
$ vizarchitect component add orders --name Dup
{ "ok": false, "error": { "kind": "rule", "message": "Another component already has the ID \"orders\"." } }
```

## 5. Link them

Find a valid target point and pattern with `link targets`, then add the link with them.
`patterns list` gives the source points on each kind of item.

```console
$ vizarchitect link targets system --point system-dependency
{ "ok": true, "result": { "targets": [ { "item": "external-system:stripe",
  "pairs": [ { "targetPoint": "system-dependency-target", "pattern": "calls-out-to" } ] } ] } }
$ vizarchitect link add system external-system:stripe --source-point system-dependency --target-point system-dependency-target --pattern calls-out-to
{ "ok": true, "result": { "link": { "source": "system", "sourcePoint": "system-dependency", "target": "external-system:stripe",
  "targetPoint": "system-dependency-target", "pattern": "calls out to", "patternId": "calls-out-to", "isFromCode": false } } }
```

Two build units in one component link the same way:

```console
$ vizarchitect link targets build-unit:orders/api --point source-reference
{ "ok": true, "result": { "targets": [ { "item": "build-unit:orders/domain",
  "pairs": [ { "targetPoint": "source-code", "pattern": "package-reference" } ] } ] } }
$ vizarchitect link add build-unit:orders/api build-unit:orders/domain --source-point source-reference --target-point source-code --pattern package-reference
```

## 6. End the session

```console
$ vizarchitect unlock
{ "ok": true, "result": {} }
```

Next: [read-code.md](read-code.md) to point the build units at their code.
