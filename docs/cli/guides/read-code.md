# Read code

The map shows what's inside a build unit once its code has been read. To read it, the app needs
the system's **code location** (the folder the code is in), each build unit's **code path**
inside it, and a **language adapter** (`csharp` today).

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
It can take a while for a big project.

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

`code grouping folder` shows code by folder and file instead of by namespace; `code grouping
namespace` switches back. See [look-around-the-map.md](look-around-the-map.md).
