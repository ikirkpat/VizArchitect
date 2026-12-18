# Read code

The map shows what's inside a build unit once its code has been read. To read it, the app needs
the system's **code location** (the folder the code is in), each build unit's **code path**
inside it, and a **language adapter** (`csharp` or `typescript`).

## 1. Set the code location

Either keep it on this machine only, for both apps (written right away, takes no lock):

```console
$ vizarchitect code-location set /home/me/src/shop --machine
{ "ok": true, "result": { "inUse": "/home/me/src/shop", "machine": "/home/me/src/shop", "picked": "machine" } }
```

or share it with the system, relative to the system folder, so everyone who opens the system
uses it (saved, takes the edit lock):

```console
$ vizarchitect code-location set ../shop-code --shared
{ "ok": true, "result": { "inUse": "/home/me/systems/shop-code", "machine": "/home/me/src/shop", "shared": "../shop-code", "picked": "shared" } }
```

When both are set, `code-location pick machine` or `pick shared` chooses one for this machine.
`code-location show` says which is in use.

## 2. Point each build unit at its code

The code path is the project file, relative to the code location (or a full path inside it):

```console
$ vizarchitect build-unit edit orders api --code-path Orders.Api/Orders.Api.csproj --adapter csharp
{ "ok": true, "result": { "buildUnit": { "componentId": "orders", "id": "api", "name": "Orders API",
  "codePath": "Orders.Api/Orders.Api.csproj", "languageAdapter": "csharp" } } }
```

For TypeScript, the code path is the project's folder, its `package.json` or a `tsconfig.json`
(all three read the same code). Reading it needs Node.js (the `node` command on the `PATH`) and
the project's packages installed, such as with `npm install`:

```console
$ vizarchitect build-unit add orders web --name "Orders Web" --code-path web --adapter typescript
{ "ok": true, "result": { "buildUnit": { "componentId": "orders", "id": "web", "name": "Orders Web",
  "codePath": "web", "languageAdapter": "typescript" } } }
```

## 3. Read it

Read some build units (and any build unit their code uses that was never read):

```console
$ vizarchitect code generate build-unit:orders/api
{ "ok": true, "result": { "buildUnits": [ { "componentId": "orders", "id": "api", "name": "Orders API",
  "codePath": "Orders.Api/Orders.Api.csproj", "languageAdapter": "csharp", "lastGeneratedAt": "2026-12-01T10:00:59.3852327-05:00" } ] } }
```

or every build unit that has an adapter and a code path:

```console
$ vizarchitect code refresh-all
```

Reading code is a change: it takes the edit lock, so use your session's token if you have one.
It can take a while for a big project. While it runs, it writes a progress line to standard
error for each stage of each build unit and each member it reads:

```console
[0/2] Orders API · Loading project…
[0/2] Orders Core · Loading project…
[0/2] Orders API · Reading members (42)
[0/2] Orders API · Reading members · 1/42 OrderService.Place
```

`[0/2]` is how many of the run's build units are done out of its total. It reads several build
units at once (5 unless this machine's setting says otherwise), so their lines mix. To read fewer
or more at once for one run, add `--parallel <n>`, such as `--parallel 1` to read one at a time.

The answer on standard output is the same as ever. To keep the log out of the way, send standard
error elsewhere, such as `2>/dev/null`.

## 4. Check for problems

A build unit whose code couldn't be read is not a failure. Its `codeProblem` says why, and
`lastGeneratedAt` is when it was last read successfully:

```console
$ vizarchitect build-unit list
```

## 5. Look inside

```console
$ vizarchitect map show --scope build-unit:orders/api
```

`--grouping folder` shows code by folder and file instead of by namespace; with no `--grouping`,
code is grouped the language's own way (by namespace for C#, by folder for TypeScript, where
grouping by namespace shows the same folders and files). See [look-around-the-map.md](look-around-the-map.md).

## 6. Find a box's code

Boxes with code to open (a build unit whose code path is a file, a code file, a type or a member)
carry `code`: where that code is on this machine. A type box looks like this:

```console
$ vizarchitect map show --scope node:build-unit:orders/api#N:Orders.Api
{ "ok": true, "result": { "scope": "node:build-unit:orders/api#N:Orders.Api", ...,
  "boxes": [
    { "key": "node:build-unit:orders/api#T:Orders.Api.OrdersController", "kind": "«class»", "name": "OrdersController",
      "ownership": "viewed", "canOpen": true, "isOpen": false, "children": [],
      "code": { "file": "/home/me/src/shop/Orders.Api/OrdersController.cs", "path": "Orders.Api/OrdersController.cs", "line": 12 } },
    ... ] } }
```

To read the type, open `code.file` at `code.line`. `code.path` is the same file inside the code
location, the same on every machine. When the code can't be opened, `code` has a `problem`
instead of `file`, saying why: no code location set on this machine, the file isn't there, or the
build unit needs refreshing first (`code generate` again). See
[answers-and-failures.md](../answers-and-failures.md#map-level).
