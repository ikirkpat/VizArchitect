- **Bug**: 001
- **Created**: 2026-12-02
- **Source**: reported directly

# Summary

In the desktop app, a person planning changes to a system finds that the app stops responding
after map actions. Starting a new call from one method to another, inside a class, freezes the app
for over 30 seconds. Every other map action (adding, removing, scoping into a box, expanding a
box) freezes it for about 1–3 seconds, with nothing on screen to show the app is busy.

# Reproduction Steps

**Freeze when starting a call (the main problem):**

1. Open the desktop app and open the system `sample_systems/MiRead`.
2. Open a plan (or start a new one).
3. Go down the map into the code level, and scope into a class that has at least two methods.
4. Start making one method call another: click the starting point on the first method.

**Shorter freezes on other actions:**

5. With the plan still open, do any of these on the map: add an item, remove an item, scope into a
   box, or expand a box.

# Expected Behavior

- After step 4, the app responds right away, so the person can go on to pick the method being
  called.
- After step 5, the action finishes quickly. While the app is still working on an action, it shows
  that it's busy, so the person knows it hasn't hung. The busy sign is a thin loading bar across
  the top of the map, shown while the action is being worked on.

# Actual Behavior

- After step 4, the app freezes for **over 30 seconds** before it responds again. The reporter
  calls this wait unacceptable.
- After step 5, the app freezes for **about 1–3 seconds** on every such action, everywhere it's
  done. The reporter can live with this wait, but would like it shorter.
- During both freezes, nothing on screen shows the app is working. No error message was reported.

# Reporter Notes

Unverified suggestions from the reporter:

- "Maybe there's some parallelization and asyncronisity that can be added to the processing to
  improve this."
- For the shorter freezes: "let's see if we can do some parallelization to reduce that wait time."
- Asked for: "add a loading state during these actions processing."
- Clarified later: "When I say async/parallelization, I mean within processing each individual
  action. Dotnet supports async operations with the async/await keyword, even on the main thread.
  Maybe we can leverage that if possible."

# Symptoms Checklist

- [x] Describes only what was observed — no root cause, code paths, or fix
- [x] Uses business and domain language — no classes, files, tables, endpoints, services, or other technical terms outside Reporter Notes
- [x] Reproduction steps are concrete and numbered, or unknowns are marked `[NEEDS CLARIFICATION: …]`
- [x] Expected and actual behavior are both stated, and clearly differ
- [x] Actual behavior quotes any error messages exactly as reported
