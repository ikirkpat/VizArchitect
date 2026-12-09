# Code Style

Applies on top of [Code Style](../../../conventions/code-style.md) and
[C# Code Style](../../../conventions/csharp-code-style.md) — those still govern all code here. This
doc covers only what's different or additional in this suite's code.

- **Publish only through `builders/assets/build-linux-x64-binaries.sh`.** Don't call `dotnet
  publish` with your own flags, or the test stops checking what actually ships.
- **Steps before the one under test go through `RunOrFail`**, which fails with the command and its
  output, so a broken setup step is reported where it happens.
- **Pass the app's output as the assertion message**, so a failed run shows what the app printed.
