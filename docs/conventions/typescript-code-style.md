# TypeScript Code Style Conventions

Applies on top of [Code Style](code-style.md) — that doc covers language-agnostic conventions
(naming, comments, guard clauses, function length, etc.) that apply here too. This doc covers
what's specific to TypeScript, which for now is only the TypeScript adapter's Node reader
(`src/Adapters/VizArchitect.CodePort.TypeScript/reader/`).

## Code Conventions

- Use `/** … */` doc comments for the public-facing-code documentation called for in
  [Code Style](code-style.md): every exported function, type and constant.
- Functions and variables are `camelCase`; types, interfaces and classes are `PascalCase`;
  constants shared across modules are `camelCase` exported `const`s.
- File names are `camelCase.ts`, one module per concern, named after what it exports (such as
  `symbolReader.ts` for `readSymbols`).
- Use named exports only. No default exports.
- Give every exported function explicit parameter and return types. Inside a function, let the
  compiler infer local variable types unless the inferred type is wider than meant.
- Don't use `any`. Where the TypeScript compiler API returns a loosely typed value, narrow it with
  the compiler's own type guards (`ts.isIdentifier(node)` and so on) at that spot.
- Use `const` unless the variable is reassigned; never `var`.
- Use `===` and `!==`, never `==` and `!=`.
- Use real `if` / `else` blocks with braces, even for one line. Don't chain `?:` inside another
  `?:`.
- Only `main.ts` writes to standard output, through the writers in `output.ts`. Nothing else
  writes to standard output or calls `console.*`.

  ```typescript
  // Ok
  export function nameOf(declaration: ts.NamedDeclaration): string | undefined {
    if (declaration.name === undefined) {
      return undefined;
    }

    return declaration.name.getText();
  }

  // Not ok: implicit return type, ?: in place of a guard clause
  export function nameOf(declaration: ts.NamedDeclaration) {
    return declaration.name ? declaration.name.getText() : undefined;
  }
  ```
