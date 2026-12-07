# Flow: Take a move back from the command line (request 7)

```mermaid
flowchart LR
  Agent([Agent]) -->|code revert node| Cmd[RevertVerb]
  Agent -->|code move node --parent old place| Move[move flow]
  Cmd --> Core[IOpenSystem.RevertPlanItem]
  Core --> Drop[Core drops the move and its tagged link entries]
  Move --> Fold[Core drops the entry and its tagged link entries when it matches the actual state]
```

No command changes: `code revert` already reverts a code item's change; Core now drops the move's
link entries with it.
