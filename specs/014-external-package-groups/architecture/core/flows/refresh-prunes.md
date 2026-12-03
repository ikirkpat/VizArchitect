# Flow: a refresh drops packages from groups (request 8.1, 8.2)

```mermaid
flowchart LR
  Caller([Generate or Refresh All]) --> A
  subgraph Generating
    A[CodeGeneration reads code] --> C[GenerateCodeChange]
  end
  subgraph Editing
    C --> Apply[OpenSystem.Apply]
  end
  subgraph Systems
    Apply --> M[PackageMerge then SetExternalPackages]
    M --> P[PrunePackageGroups: drop names with no package; remove groups emptied by it]
  end
  P --> Ch[Changed] --> Caller
  Apply -. at save .-> W[(write pruned groups' files, delete removed groups' files)]
```

A new version of a grouped package keeps its name, so it stays in the group without any step.
