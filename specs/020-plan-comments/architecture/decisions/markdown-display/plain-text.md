# D5 option D: Plain text for now

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop Views | `CommentThreadView` | Shows each note's text in a wrapping, selectable text block |

## Trade-offs

- ✅ Nothing new to build or add.
- ⚠️ Doesn't meet Q10 ("shown formatted"); it would need a follow-up request.

## Class diagram

```mermaid
classDiagram
  class CommentThreadView
  class SelectableTextBlock {
    <<Avalonia>>
  }
  CommentThreadView --> SelectableTextBlock
```

## Flow: showing a note

```mermaid
flowchart LR
  A[NoteViewModel.Text] --> B[SelectableTextBlock]
```
