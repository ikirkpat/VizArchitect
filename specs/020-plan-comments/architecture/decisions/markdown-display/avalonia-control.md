# D5 option A: Ready-made Avalonia control

## Changes

| Layer | File | Change |
|---|---|---|
| Build | `Directory.Packages.props`, desktop `.csproj` | A Markdown control package that supports Avalonia 12.2 |
| Desktop Views | `CommentThreadView` | Binds each note's text to the control |
| Docs | desktop components, external packages | The new package |

## Trade-offs

- ✅ Least code; full Markdown at once.
- ⚠️ Must support Avalonia 12.2 now and keep up with every Avalonia upgrade.
- ⚠️ Its look (fonts, spacing, link clicks) is its own, and harder to fit the map's style.

## Class diagram

```mermaid
classDiagram
  class CommentThreadView
  class MarkdownControl {
    <<package>>
  }
  CommentThreadView --> MarkdownControl
```

## Flow: showing a note

```mermaid
flowchart LR
  A[NoteViewModel.Text] --> B[package Markdown control] --> C[drawn note]
```
