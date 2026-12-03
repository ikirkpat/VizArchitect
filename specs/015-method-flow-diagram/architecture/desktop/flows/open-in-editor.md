# Flow: open a node's code (request 6)

```mermaid
flowchart LR
  subgraph View[Map]
    Menu[right-click Open in Editor / Ctrl+G] --> Canvas[MapCanvas]
  end
  subgraph VM[View models]
    Level[MethodFlowLevelViewModel.OpenInEditor] --> Opener[CodeEditorOpener: node.Spot or Problem]
  end
  subgraph Launching
    Launch[ICodeEditorLauncher: file + line]
  end
  Canvas --> Level --> Opener --> Launch
```

Each `FlowNodeDto.Spot` comes from Core: a type or member at its declaration, every step at the
line where it's written. A planned step has no spot.
