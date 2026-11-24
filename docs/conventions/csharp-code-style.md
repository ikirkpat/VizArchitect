# C# Code Style Conventions

Applies on top of [Code Style](code-style.md) — that doc covers language-agnostic conventions (naming, comments, TODOs, function length, etc.) that apply here too. This doc covers what's specific to the backend/C#.

- Use `///` XML doc comments for the public-facing-code documentation called for in [Code Style](code-style.md).

## Code Conventions

### C#

- All functions, methods, and public-facing members are `PascalCase`. Private class-level and local variables are `camelCase`.
- Class-level fields (including injected dependencies) are declared `private readonly SomeType camelCase` — `readonly`, no underscore prefix. Example:

  ```csharp
  private readonly IDbContextFactory<MiReadContext> dbContextFactory;
  ```

- Don't use `var` to specify types, except when the right-hand side is a constructor call (the type is already obvious there).
- Use next-line curly braces:

  ```csharp
  public int MyMethod()
  {
    if (true)
    {
      return 1;
    }
    else
    {
      return 2;
    }
  }
  ```

- Whenever possible, specify property values in construction through the constructor arguments rather than an object initializer. Only fall back to an object initializer when you don't control the class definition (so you can't add a constructor parameter) — never for a class defined in this codebase.
- **Entity Framework**: don't call CRUD methods without specifying the table — this keeps every reference to a model traceable through the `DbContext`.

  ```csharp
  // Prefer this
  this.dbContext.Units.Add(someUnit);

  // Not this
  this.dbContext.Add(someUnit);
  ```