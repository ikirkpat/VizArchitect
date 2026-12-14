# Core.Api and CodePort contract changes

No HTTP endpoints. `IOpenSystem` (the in-process API both apps call):

```
CodeMapRequest        + Grouping : CodeGrouping                        [CHANGED]
MethodFlowRequest     + Grouping : CodeGrouping   (crumbs' path)       [CHANGED]
FindRequest           + Grouping : CodeGrouping                        [CHANGED]
ThreadViewRef         + Grouping : CodeGrouping   (ThreadsOn)          [CHANGED]
ThreadList(CodeGrouping grouping) : IReadOnlyList<ListedThreadDto>     [CHANGED: + grouping, for ShowsIn]
  other members and exceptions unchanged

SystemDto             − CodeGrouping                                   [REMOVED]
                      + StartingGrouping : CodeGrouping                [NEW]

SetCodeGrouping(CodeGrouping grouping)                                 [REMOVED]
```

CodePort (the port language adapters implement):

```
ICodeAdapter.NaturalGrouping : CodeGrouping                            [NEW]
```

Domain.Common:

```
ChangeAction.GroupingSet                                               [REMOVED]
```

System file (`<system>.vas`): `codeGrouping` is no longer written. A file that has it still opens;
the field is ignored.
