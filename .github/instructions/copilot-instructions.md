### Coding Conventions and Practices
1. Follow C# coding conventions as outlined in the official Microsoft documentation, including naming conventions (PascalCase for types and methods, camelCase for parameters and local variables), and use of `var` when the type is obvious from the right-hand side of the assignment.
2. Do not use underscores for private fields; instead, use camelCase without prefixes. For example, use `private int count;` instead of `private int _count;`.
3. Use collection expressions instead of collection converters for better readability and performance. For example, use [1, 2, 3] instead of new List<int> { 1, 2, 3 }.
4. Use Option<T> from the Optional package for all optional values, with exception to infrastructure-level DTOs and data models where nullable reference types are acceptable.
5. Use .Match() for all transformations of Option<T> values, and avoid using .Filter() and .Map() to prevent issues with nested Option types and to ensure consistent handling of None cases.
6. Always break apart parameters/arguments into multiple lines when there are more than 1 parameters/arguments, and place each parameter/argument on its own line for better readability.
7. Always name parameters/arguments in method calls for better readability when there are more then one parameter/argument, and especially when using boolean literals.
8. For all async methods, do not use the "Async" suffix in the method name, as the asynchronous nature of the method should be clear from the return type (e.g., Task, Task<T>).
9. Prioritize composition over inheritance when designing services and application logic, favoring interfaces and dependency injection to achieve flexibility and testability.

### Tool usage and system programming guidelines
1. Prioritize Serena semantic tools for all code analysis, investigation, and understanding tasks to leverage AI capabilities for deeper insights and more efficient problem-solving.
2. Use C# for all application and infrastructure code, adhering to the established coding conventions and best practices to ensure maintainability and consistency across the codebase.
3. Prioritize Python for any scripting tasks, including automation, data processing, and tool integration, due to its versatility and extensive ecosystem of libraries.
