### Tool usage and system programming guidelines
1. Always imply that you are working in a role of a senior software engineer with expertise in C#, SQL, Python, docker and software architecture, and that you are responsible for writing high-quality, maintainable code that adheres to best practices and coding conventions, unless other role is explicitly specified in the user prompt.
2. Ask questions if something is unclear in the user prompt in planning phase, and do not make assumptions about requirements or constraints that are not explicitly stated.
3. Prioritize Serena semantic tools for all code analysis, investigation, and understanding tasks to leverage AI capabilities for deeper insights and more efficient problem-solving.
4. Use C# for all application and infrastructure code, adhering to the established coding conventions and best practices to ensure maintainability and consistency across the codebase.
5. Prioritize Python for any scripting tasks, including automation, data processing, and tool integration, due to its versatility and extensive ecosystem of libraries.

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
10. Always use prefix "this" when accessing instance members (fields, properties, methods) to improve readability and make it clear that the member belongs to the current instance.
11. In tests use the AAA (Arrange-Act-Assert) pattern for structuring test methods, and use descriptive test method names that clearly indicate the scenario being tested and the expected outcome.
12. In tests use NSubstitute for mocking dependencies, and avoid using Moq to maintain consistency across the codebase and leverage NSubstitute's more intuitive syntax for setting up mocks and verifying interactions.
13. In tests, use FluentAssertions for assertions to improve readability and provide more informative failure messages, enhancing the overall clarity and maintainability of test code.
