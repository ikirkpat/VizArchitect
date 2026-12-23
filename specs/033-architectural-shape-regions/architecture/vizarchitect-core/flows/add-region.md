# Flow: add a region (breakdown 1, 7)

```mermaid
flowchart LR
  Caller([Desktop dialog, plan draft or CLI]) --> A
  subgraph Api[ApiAdapters]
    A[AddRegion] --> C{color given?}
    C -- no --> P[RegionPastelPicker.PickFor: colors of regions on that level]
    C -- yes --> E
    P --> E{plan open?}
  end
  subgraph Editing
    E -- no --> Ch[AddRegionChange via OpenSystem.Apply]
  end
  subgraph Planning
    E -- yes --> En[RegionEntry added, color included]
  end
  subgraph Systems
    Ch --> S[SoftwareSystem.AddRegion: ID and name rules, home level]
    En --> S
  end
  S -- broken rule --> X[DomainRuleException]
  S --> Done[Changed]
```

`AddSubRegion` follows the same path: see [divide-region.md](divide-region.md). `AddRegion` can also name
a region to go in the middle of, by the rules in [surround-region.md](surround-region.md).

`PickFor` gives any pastel at random when none is free. The desktop's dialog asks `RegionColorFor`
first, so the architect sees the color before adding. The picker takes its source of random numbers
in its constructor, so tests can fix it.
