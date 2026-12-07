# Command contract: VizArchitect.App.Cli

## `code move <node>` [CHANGED]

```text
Takes:   <node>                       node:<build-unit or package>#<code key>
         --parent <ref>               [CHANGED] node:…  |  build-unit:<component>/<id>  |  package:<name>@<version>
                                      none: the top of the item's own owner
         --remove-unused-links        [NEW] flag; remove saved package references the move leaves unused
         --session, --plan
Prints:  { box, addedLinks: [link], unusedLinks: [link], removedUnusedLinks: bool }   [CHANGED from { box }]
         link = LinkOutput (source, sourcePoint, target, targetPoint, pattern, planStatus)
Fails:   usage (bad reference, a component as parent), folder, disk,
         rule (no plan; kind; inside itself; same name there; "This would make a loop: A → B → A."),
         locked
```

`code show`, `map` and `plan show` already print `planStatus`; a moved item and its followed links
read `moved`, the move's added links `new`, removed ones `removed`.

## Unchanged, used by these flows

`code revert <node>` (take back): same arguments and answer.
