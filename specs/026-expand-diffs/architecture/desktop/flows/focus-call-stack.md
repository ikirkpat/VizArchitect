# Flow: focus on a call stack (request 10)

No new code; the two actions in a row.

```mermaid
flowchart TB
  User([Architect]) --> Select[select the boxes on the call stack]
  Select --> Hide[Hide Everything Else: see hide-everything-else.md]
  Hide --> Expand[Expand Diffs From Here on the same boxes: see expand-diffs-from-here.md]
  subgraph Result
    Shown[selected boxes, their holders and contents stay; everything else hidden]
    Back[hidden boxes on the call stack come back, their off-stack children hidden in their place CHANGED]
    Opened[changed boxes among them open]
  end
  Expand --> Shown --> Back --> Opened
```

The map then shows the call stack and nothing else (Q21). Example: a test method, then Hide
Everything Else, then Expand Diffs From Here brings back the build unit, namespace, file and type
holding the changed method it references (`EndpointTestSetupHelpers.SetupTestServerAndDB` in the
reported case), each showing only what's on the call stack, and opens the changed ones.
