# Code Style

Applies on top of [Code Style](../../../conventions/code-style.md) and
[C# Code Style](../../../conventions/csharp-code-style.md) — those still govern all code here. This
doc covers only what's different or additional in this suite's code.

- **Every `TempFolder` goes in a `using`** (`using TempFolder folder = new TempFolder();`), so the
  folder is deleted even when the test fails.
- **Build paths with `Path.Combine`**, never by joining strings with `/` or `\`, so the tests run
  the same on Windows, macOS, and Linux.
- **Never touch a real user location.** Every path a test reads or writes is inside its own
  `TempFolder` — never the real app-data settings file or a fixed folder like `/tmp/x`.
