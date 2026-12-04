# Flow: a place in the history no longer exists (request 9.6, D7)

```mermaid
flowchart TB
  subgraph VM[SystemMapViewModel]
    Move[Back, Forward or list: the place to show] --> Closed{place.Level.IsClosed?}
    Closed -- yes --> Refuse[ShowError PlaceGone; history.Drop place; stay]
    Closed -- no --> Show[Level = place.Level; pending arrival = from-place]
    Gone[level reports gone while arrival pending]
    Return[Level = from-place level; restore its view; ShowError PlaceGone; history.Drop place]
    Ok[level's Path set: arrival done]
  end
  subgraph Levels[Level view models]
    Code[CodeLevelViewModel.IsScopeGone]
    Flow[MethodFlowLevelViewModel.GoneReason from DomainRuleException]
  end
  subgraph Api[Core.Api]
    Read[CodeMapFor / MethodFlowFor]
  end
  Show --> Read
  Read --> Code --> Gone
  Read --> Flow --> Gone
  Read --> Ok
  Gone --> Return
```

- A component level the map has dropped, or a code level it has closed, is known to be gone before
  showing it, so it's refused with no flash.
- Otherwise the place shows for a moment, then the map comes back (D7). The architect ends up
  where they were, with the same selection and view.
- Outside a history move, nothing changes: a code level whose scope is gone still goes up to its
  component. A flow level that can't show still says why with Core's reason. That message moves
  from the level into the map, which now decides between the two cases.
- After a drop, the next Back moves past the gone place (OQ38).
