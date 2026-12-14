# Architecture doc changes

No service, module, data store or external system is added or removed.
`services.md`, `service-level-diagram.md` and `external-dependencies.md` don't change.

## `docs/architecture/modules/VizArchitect.Core.md`

**Project layout → `Systems/`**: after the sentence that ends "…and the code members are in the
partial file `SoftwareSystem.Code.cs`.", add:

> `BuildUnitCode.NodeOf` and `ExternalPackage.NodeOf` find a code node by key through a lookup
> each builds the first time it's asked (thread-safe; the first node with a key wins, through
> `CodeNodeLookup.FirstByKey`), since neither changes once built. `SoftwareSystem` keeps a lookup
> from `CodeOwner` to a build unit's code or a package for `CodeNodeOf` and `CodeNodesOf`, built
> on first use. Every write to its components or packages goes through its private
> `SetComponent…` / `SetPackage…` helpers, which drop that lookup. A new write must use them too.
> `Copy` and `Snapshot` start without one.
