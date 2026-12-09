# D5 option C: Our own subset

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop Views | `MarkdownBlocks` [NEW] | Our parser for paragraphs, `**bold**`, `*italic*`, `` `code` ``, fenced code, `-`/`1.` lists, `[links](url)` |
| Desktop Views | `NoteMarkdownView` [NEW] | Draws them |

## Trade-offs

- ✅ No new package.
- ⚠️ Markdown has many edge cases; agents write full Markdown (tables, nested lists, headings)
  and some will show oddly.
- ⚠️ A parser to own and test.

## Class diagram

```mermaid
classDiagram
  class NoteMarkdownView
  class MarkdownBlocks {
    +From(markdown) IReadOnlyList
  }
  NoteMarkdownView --> MarkdownBlocks
```

## Flow: showing a note

```mermaid
flowchart LR
  A[NoteViewModel.Text] --> B[MarkdownBlocks.From] --> C[NoteMarkdownView draws]
```
