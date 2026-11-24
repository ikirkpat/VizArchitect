# Code Style Conventions

## Code Conventions

These conventions aren't tied to C#, TypeScript, or any particular layer — they apply to any code written in this repo. Layer-specific conventions build on top of this one, e.g. [C# Code Style](csharp-code-style.md) for C#-specific conventions.

- No print statements (`Console.WriteLine`, `console.log`, etc.) left in committed code.
- Use 2 space tabs for indentation.
- Name booleans starting with `should`, `is`, `are`, `can`, `has`, etc. (things that imply truthiness) — e.g. a boolean tracking "eating" should be `isEating` or `hasEaten` depending on context.
- Follow S.O.L.I.D. principles.
- Follow DRY — search the codebase for existing infrastructure that makes sense to leverage before making new code concepts.
- Utilize guard clauses (i.e. if invalid, stop) instead of nesting normal path code in if statements (i.e. if not invalid, continue).
- Write operations (commands, repository methods that change application state, frontend service/client methods) don't return a result — they simply end when the state change finishes. The calling UI code reloads the surrounding content to reflect the change instead. This is a flavor of tell-don't-ask: it decouples calling code from knowing exactly what changed (letting the effect be eventually consistent rather than requiring the write to hand back an immediately-consistent result), and it lets an event cascade to other data without every write path having to know and report everything it triggered. In practice: an endpoint that makes a state change returns `200`/`204` on success, `4xx` on validation/authorization/authentication error, and `5xx` on unexpected exceptions — never a different response shape based on what changed. Command and repository write methods return `Task`, not `Task<SomeResult>`. Frontend service methods that perform the write return `Promise<void>`; the UI event handler that dispatched them re-fetches the affected list/entity afterward instead of consuming a return value.
- Don't get fancy with the language. Clever/terse constructs are more susceptible to breaking across language versions and harder to read. Prefer being explicit even if it's a bit more typing — e.g. a real `if`/`else` over a clever one-liner conditional.
- Avoid temporary `TODO:` comments — turn them into Jira tickets if not addressed by the current PR. If a change legitimately produces many such tickets, `TODO:` comments tagged for easy searching plus one ticket describing how to find them all are acceptable.
- Avoid obvious comments that restate what the code already says (e.g. `int x = 0 // sets x to 0`). Comments should explain processes/interfaces that can't be immediately understood from the code, or explain *why* a less-common approach was chosen.
- A comment exists to help the next developer understand the code in front of them. It is not a specification, a changelog, or an audit trail. Document the *current state* of the code — never how it got there.
- Don't write comments that justify why a change was made (referencing a bug, a prior approach, a fix, or a ticket) — that's what the commit message, PR description, Jira, and Confluence are for, and it rots as the codebase evolves. Either don't comment, or if a comment is needed to understand a block or line of code, focus on the current state/constraint, not the history behind it.
- Concretely, these do not belong in a comment: what a previous version of the code did, what an earlier comment claimed, that something was "fixed"/"corrected"/"verified", when it was verified or by whom, dates, or a record of what was and wasn't checked. If a constraint is real, state the constraint — not the story of discovering it. "Radix renders the title into a `Dialog.Title`, so it has no literal `aria-label` to match" earns its place; "confirmed live 2026-09-11, this used to match by aria-label" does not.
- Don't use magic strings (or other magic literals repeated/relied on across multiple places). Move the value into a place every consumer can reference — a named constant, enum, or shared config — instead of retyping the literal at each call site.
- If a function has multiple blocks each summarized by a short comment, break those blocks into their own well-named functions instead.
- Comment public-facing code — classes and methods exposed to other classes should be documented, especially when they have side effects or non-trivial complexity.
- Write tests for new functionality. Full features need integration tests; smaller changes need at least unit tests.
- Don't write tests asserting a negative (e.g. "confirm this didn't modify some other data") as routine coverage for a stated constraint, when the constraint is already guaranteed by construction (an isolated repository, a read-only method, a scoped port). Negative assertions are inherently tricky to get right — proving absence of a side effect is a different, harder problem than proving presence of one — and defaulting to them floods the codebase with tests for things that can't actually go wrong. Reserve them for cases where the "nothing else changed" property genuinely isn't structurally guaranteed and is actually at risk (shared mutable state, a method with broad side-effect surface).
- Avoid long functions — if you have to scroll to see a whole function body, break it up.
- Use curly braces to delimit method blocks unless the content for the method is very short (can fit on a single line together with the method signature), in which case lambda/expression-bodied syntax is ok.

  ```csharp
  // Ok — signature and body fit on one line
  public Task<Foo> GetFoo(Guid id) => repository.GetFoo(id);

  // Not ok — multi-line body should be a block, not a multi-line expression body
  public Task<Foo> GetFoo(Guid id) =>
    repository.GetFoo(id, someOtherArgument, yetAnotherArgument);

  // Prefer this instead
  public Task<Foo> GetFoo(Guid id)
  {
    return repository.GetFoo(id, someOtherArgument, yetAnotherArgument);
  }
  ```
- Avoid logic in parameter lists. Compute each argument into a local variable first, then pass the variables in. This keeps error messages traceable to a specific value instead of an opaque line in the call:

  ```csharp
  // Avoid — a null exception here won't tell you which argument threw it
  CallSomeMethod(x ? x : z, some.thing.hello().value, val2.isCool);

  // Prefer — each throws its own exception, and the call itself is more readable
  int x = x ? x : z;
  string helloValue = some.thing.hello().value;
  bool isCool = val2.isCool;
  CallSomeMethod(x, helloValue, isCool);
  ```

- When breaking a call's arguments out to multiple lines, put each argument on its own line, and add a blank line before and after the whole multi-line expression to separate it visually from the surrounding statements. Do the same when chaining a sequence of method calls together. This is usually easier to parse out visually for developers than an argument list or chain that wraps mid-line.

  ```csharp
  // previous statement...

  MyType results = GetResults(
    arg1,
    arg2,
    arg3);

  // next statement...
  ```

  ```csharp
  // previous statement...

  MyType results = GetResults()
    .SomeMethod1()
    .SomeMethod2()
    .SomeMethod3();

  // next statement...
  ```

- Use spacing to separate steps in a function and related parts of a class.

  Good:

  ```csharp
  public int DoSomething()
  {
    int thing1 = something;
    thing1 = modify(thing1);

    int thing2 = somethingElse;
    thing2 = modify(thing2);

    return thing1 + thing2;
  }
  ```

  Bad:

  ```csharp
  public int DoSomething()
  {
    int thing1 = something;
    thing1 = modify(thing1);
    int thing2 = somethingElse;
    thing2 = modify(thing2);
    return thing1 + thing2;
  }
  ```

## Code Hygiene

- Delete dead code instead of commenting it out — git history is the record of what used to be there, not the file itself.
- Remove unused imports/usings, variables, and parameters before finishing a change rather than leaving them for a linter to catch later.
- Don't leave backwards-compatibility shims, `_unused`-renamed variables, or feature flags around code that's actually dead. If it's not needed, delete it outright.
- Keep a change scoped to what was asked. Don't opportunistically refactor unrelated code in the same diff — it inflates the blast radius and makes the change harder to review. If you notice something else that should change, mention it instead of folding it in.
- Don't leave half-finished attempts in a file. If you tried an approach and switched to another, remove the abandoned one rather than leaving it dead or commented out.
- Before finishing, check the working tree is clean of anything you didn't mean to leave behind — stray scratch files, debug scripts, local config changes.
- If you ever remove a reference to a class, method, or property, check the whole repo for other references to it. If it's not used anywhere, delete it outright rather than leaving it as a dead stub. Do this recursively - for example, if you remove a call to a method, and then remove that method, check to see if that method had any other references to it that are also now dead and can be removed. This keeps the codebase clean and maintainable.
