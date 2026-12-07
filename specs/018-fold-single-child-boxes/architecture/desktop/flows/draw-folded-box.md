# Flow: Draw a folded box (request 2)

```mermaid
flowchart TB
  Render([MapCanvas.Render]) --> Lines[DrawLines]
  subgraph Map[Map control]
    Lines --> Boxes[DrawBox for each box that isn't a label line: the last level draws the whole folded box, its outline in its own look, header tall enough for every level]
    Boxes --> Labels[DrawLabelLines: per level of each chain, top to last, indented: plan fill strip, kind label and name, status marks, +/− toggle, selected or highlighted look]
    Labels --> Rest[line labels, hover icons except on label lines, selection area]
  end
  subgraph VM[View models]
    Look[MapBoxViewModel.PlanLook, Selection, IsHighlighted]
  end
  Labels --> Look
```
