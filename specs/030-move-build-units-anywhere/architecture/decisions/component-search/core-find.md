# D3 option B: Core's Find, components only

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `FindRequest.cs` | `+ IReadOnlyList<ItemKind>? Kinds = null` [CHANGED]: only items of these kinds |
| Core | `Search/` (Find) | skips items of other kinds when `Kinds` is set |
| Desktop | `ViewModels/MoveToComponentDialogViewModel.cs` [NEW] | asks `Find` with `Kinds = [Component]` and `SearchesEntireSystem = true` on every change; `Accept` calls `MoveBuildUnits` |
| Desktop | `Views/MoveToComponentDialog.axaml(.cs)` [NEW] | laid out like Find, reusing `FoundItemViewModel` rows |
| Desktop | `Dialogs/AvaloniaDialogService.cs`, `Text/DialogText.cs` | as in option A |

## API contract change

```text
FindRequest [CHANGED] + Kinds IReadOnlyList<ItemKind>?   null: every kind (as today)
Find(FindRequest) → IReadOnlyList<FoundItemDto>          unchanged shape
```

## Trade-offs

- ✅ Ranks exactly like Find.
- ✅ Reuses `FoundItemViewModel` rows.
- ⚠️ A Core.Api and Core change for a list of a handful of items.
- ⚠️ The command-line `find` may want the same filter later, which widens the change.

## Class diagram

```mermaid
classDiagram
  class FindRequest { Kinds [NEW] }
  class MoveToComponentDialogViewModel { [NEW] SearchText Results Accept() }
  RuleCheckedDialogViewModel <|-- MoveToComponentDialogViewModel
  MoveToComponentDialogViewModel --> IOpenSystem : Find, MoveBuildUnits
  MoveToComponentDialogViewModel --> FoundItemViewModel
```

## Flow

```mermaid
flowchart LR
  User([Architect]) -->|types| VM[MoveToComponentDialogViewModel]
  VM --> Find[IOpenSystem.Find Kinds=Component] --> Core[Core ranks best match first] --> Rows[Results]
```
