# Open Questions

Ambiguities and findings surfaced while documenting the VizArchitect desktop app's component
structure. These are observations from reading code, not confirmed facts — worth raising with
the team rather than treating as settled.

- **There's no packaging, installer or CI yet.** The app is run from source (`dotnet run`). The
  design notes say it targets Windows, macOS and Linux (D3.3), but nothing in the repo builds or
  ships it for those platforms yet. Decided 2026-11-24: plan packaging and CI as their own request
  later, once more features exist.
