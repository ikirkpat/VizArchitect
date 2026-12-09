# D5 option B: Parser plus our own drawing

## Changes

| Layer | File | Change |
|---|---|---|
| Build | `Directory.Packages.props`, desktop `.csproj` | `Markdig` |
| Desktop Views | `NoteMarkdownView` [NEW] | A control that shows `MarkdownBlocks` as Avalonia text blocks, lists and code boxes |
| Desktop Views | `MarkdownBlocks` [NEW] | Plain class: Markdig's result → paragraphs, headings, lists, quotes, code, with bold, italic, code and link runs; unit tested |
| Docs | desktop components, external packages | Markdig |

## Trade-offs

- ✅ Full Markdown parsing; no tie to Avalonia's version.
- ✅ The look matches the app; links open through the OS like Open in Editor's launcher.
- ⚠️ We draw tables and images simply (tables as text, images as their link) until someone needs
  more.

## Class diagram

```mermaid
classDiagram
  class NoteMarkdownView {
    +Markdown string
  }
  class MarkdownBlocks {
    +From(markdown) IReadOnlyList
  }
  class Markdig {
    <<package>>
  }
  NoteMarkdownView --> MarkdownBlocks
  MarkdownBlocks --> Markdig
```

## Flow: showing a note

```mermaid
flowchart LR
  A[NoteViewModel.Text] --> B[MarkdownBlocks.From] --> C[Markdig parse]
  C --> D[blocks and runs] --> E[NoteMarkdownView draws]
```
