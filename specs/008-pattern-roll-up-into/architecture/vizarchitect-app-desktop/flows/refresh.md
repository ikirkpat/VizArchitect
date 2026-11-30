# Flow: Lines stay right when code or links change (request 8)

```mermaid
flowchart LR
  E((Generate / Refresh code,<br/>add or remove a link)) --> CH[IOpenSystem.Changed]
  CH --> RL[Level view model Reload]
  RL --> CM[IOpenSystem.CodeMapFor]
  CM --> B[CodeMapBuilder: lines worked out again,<br/>roll-ups and merge included]
```

Unchanged: every line is worked out on each read; nothing about lines is saved.
