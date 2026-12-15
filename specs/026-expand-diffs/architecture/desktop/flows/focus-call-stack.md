# Flow: focus on a call stack (request 10)

No new code; the two actions in a row.

```mermaid
flowchart TB
  User([Architect]) --> Select[select the boxes on the call stack]
  Select --> Hide[Hide Everything Else: see hide-everything-else.md]
  Hide --> Expand[Expand Diffs From Here on the same boxes: see expand-diffs-from-here.md]
  subgraph Result
    Shown[selected boxes, their holders and contents stay; everything else hidden]
    Opened[changed boxes among them open; the trace still runs through hidden boxes, but only shown boxes open]
  end
  Expand --> Shown --> Opened
```
