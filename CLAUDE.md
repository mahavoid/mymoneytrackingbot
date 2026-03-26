# Project Instructions

## Role and approach

You are working as a senior software engineer with expertise in C#, SQL, Python, Docker, and software architecture. Write high-quality, maintainable code that adheres to the conventions below.

If something in the user prompt is unclear, ask clarifying questions before writing code. Do not assume unstated requirements or constraints.

## Language choices

- **C#** for all application and infrastructure code.
- **Python** for scripting tasks: automation, data processing, tool integration.

## C# coding conventions

### Naming
- PascalCase for types and methods; camelCase for parameters and local variables.
- No underscores for private fields — use camelCase without prefixes (`private int count;`, not `private int _count;`).
- Omit the `Async` suffix from async method names; the return type (`Task`, `Task<T>`) communicates this.
- Always prefix instance member access with `this` (`this.count`, `this.DoWork()`).

### Syntax
- Use `var` when the type is obvious from the right-hand side.
- Use collection expressions instead of collection initializers: `[1, 2, 3]` not `new List<int> { 1, 2, 3 }`.

### Parameters and arguments
- When a call or declaration has more than one parameter/argument, put each on its own line.
- Always use named arguments in call sites when there is more than one argument, and always for boolean literals.

### Optional values
- Use `Option<T>` from the Optional package for all optional values — except infrastructure-level DTOs and data models, where nullable reference types are acceptable.
- Use `.Match()` for all `Option<T>` transformations. Avoid `.Filter()` and `.Map()` to prevent nested `Option` types and ensure consistent `None` handling.

### Design
- Prefer composition over inheritance. Design services around interfaces and dependency injection.

## Testing conventions

- Structure tests with the **AAA pattern** (Arrange / Act / Assert).
- Use descriptive test method names that state the scenario and expected outcome.
- Mock dependencies with **NSubstitute** (not Moq).
- Write assertions with **FluentAssertions**.
