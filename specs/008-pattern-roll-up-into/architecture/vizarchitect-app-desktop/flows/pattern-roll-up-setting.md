# Flow: Patterns say what their links roll up into (request 1, 1.1–1.4)

```mermaid
flowchart TB
  S((App startup)) --> B

  subgraph Core["Core: Systems/Integrations"]
    B[IntegrationCatalog.MakeBuiltIn]
    P[each pattern built with Origin, NeedsCodeEnd, RollsUpInto<br/>calls, inherits, implements → references<br/>references → package reference<br/>package reference, calls out to → none]
    C{every RollsUpInto names a pattern,<br/>never itself, and no chain loops?}
    OK[IntegrationCatalog.BuiltIn ready]
    X[throw InvalidOperationException:<br/>the built-in catalog is wrong]
  end

  B --> P --> C
  C -- yes --> OK
  C -- no --> X
```

Built-in patterns can't be changed, so the check runs once, when the catalog is built; a unit test
builds it. User-defined patterns (1.2) are deferred to that request: the same check will run when
one is created.
