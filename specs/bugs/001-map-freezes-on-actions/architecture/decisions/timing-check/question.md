# D3: How are the time targets checked, now and later?

## Decision (2026-12-02)

A. A new performance test suite ([performance-suite.md](performance-suite.md))

Updated 2026-12-02: the targets are for Release builds, so the suite runs with `-c Release`.

## What this decision is solving

The request sets time targets on a system the size of MiRead: 0.5 s for starting a call, and 1 s
for add, remove, scope in and expand. Unit tests can prove behavior stays the same, but they use
small hand-built systems, so they say nothing about time. No test suite times anything today.

| Today | Where |
|---|---|
| Unit tests: one class, fakes, small systems | `docs/architecture/test-suites/unit-tests/description.md:40` |
| Integration tests: file reading and writing code only | `docs/architecture/test-suites/integration-tests/description.md:38` |
| Headless UI tests: one action through a real window | `docs/architecture/test-suites/headless-ui-tests/description.md:40` |
| The sample used for timing | `sample_systems/MiRead` |

## Fixed whichever option is picked

- Unit tests cover each changed rule and view model: the same verdicts, the same code maps, levels
  reloading when shown, and the bar's 250 ms delay with a fake delay.
- A headless UI test covers the loading bar showing on the map.
- The timings are taken in a Release build: the targets are for release builds.

## The question

> "Do the time targets get an automated check that can fail, and if so, where does it live?"

## Why it matters

The [test suites README](../../../../../../docs/architecture/test-suites/README.md) says each kind
of test has its own suite, with its own docs. A timing test doesn't fit any suite's **When to use**.
Without a check, a later change could bring the freeze back without anyone noticing.

## Options

| Option | File | Summary |
|---|---|---|
| A. A new performance test suite | [performance-suite.md](performance-suite.md) | A new test project times the real Core against a copy of `sample_systems/MiRead` and fails over the targets. It runs only when asked (`--filter Category=Performance`), so normal runs stay fast and steady. |
| B. Add timing tests to the integration suite | [integration-suite-timing.md](integration-suite-timing.md) | The same tests, in `VizArchitect.Core.IntegrationTests`, with the suite's **When to use** widened. They run in every test run. |
| C. Check by hand only | [manual-check.md](manual-check.md) | A task in the task list times the actions once, and records the numbers in the bug folder. No test. |

## Recommendation

**A.** The targets are the whole point of this bug, so they deserve a check that can fail. Keeping
it in its own opt-in suite stops timing noise on a slow machine from breaking everyday test runs.
C is fine if you'd rather not keep a timing suite at all, but nothing would then catch a slowdown.
