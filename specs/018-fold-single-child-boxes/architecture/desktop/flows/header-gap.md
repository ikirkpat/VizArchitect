# Flow: A gap between an open box's header and its contents (request 7)

```mermaid
flowchart TB
  Open([an open box is laid out, on any level]) --> Measure
  subgraph Map[Map control, NestedBoxLayout]
    Measure[Measure CHANGED: height = header + Padding + content + Padding]
    Spots[AddSpots CHANGED: content origin = top + header + Padding, left + Padding]
    Move[MoveChild: unchanged, uses the content origin]
  end
  Measure --> Spots --> Move
```

Folded boxes take the same gap under their taller header.
