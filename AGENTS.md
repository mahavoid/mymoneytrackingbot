# Repository Guidelines

## Project Structure & Module Organization
`src/` contains the production code split by layer: `MyMoneyTrackingBot.Domain` for entities and value objects, `Application` for services and DTOs, `Infrastructure` for Dapper repositories, migrations, and SQL commands, `Api` for HTTP endpoints and validators, and `Bot` for Telegram handlers and API client code. `tests/` mirrors that layout with separate test projects for Domain, Application, Bot, and Infrastructure. Supporting material lives in `docs/`, and local/dev orchestration scripts live in `scripts/`.

## Documentation Map
Start with [ARCHITECTURE.md](/Users/nikolai.tolmachev/RiderProjects/mymoneytrackingbot/docs/ARCHITECTURE.md) for the layer boundaries and system flow. Use [DATABASE_SCHEMA.md](/Users/nikolai.tolmachev/RiderProjects/mymoneytrackingbot/docs/DATABASE_SCHEMA.md) when changing entities, migrations, or repository queries, and [openapi.yaml](/Users/nikolai.tolmachev/RiderProjects/mymoneytrackingbot/docs/openapi.yaml) for the API contract between `Bot` and `Api`.

Use [BOT_COMMANDS.md](/Users/nikolai.tolmachev/RiderProjects/mymoneytrackingbot/docs/BOT_COMMANDS.md) for Telegram command behavior and purchase message parsing rules. Use [CONFIGURATION.md](/Users/nikolai.tolmachev/RiderProjects/mymoneytrackingbot/docs/CONFIGURATION.md) for environment variables, secrets, and local setup. For infrastructure work, [DAPPER_REPOSITORY_BLUEPRINT.md](/Users/nikolai.tolmachev/RiderProjects/mymoneytrackingbot/docs/DAPPER_REPOSITORY_BLUEPRINT.md) documents the SQL-command and repository pattern, while [ADR.md](/Users/nikolai.tolmachev/RiderProjects/mymoneytrackingbot/docs/ADR.md) captures design decisions that should not be changed casually. Feature-specific plans, such as [currencyConverter/FEATURE_IMPLEMENTATION_PLAN.md](/Users/nikolai.tolmachev/RiderProjects/mymoneytrackingbot/docs/features/currencyConverter/FEATURE_IMPLEMENTATION_PLAN.md), are useful when extending an existing feature area.

## Build, Test, and Development Commands
Use the solution root for all commands.

- `dotnet restore` restores .NET 10 dependencies.
- `dotnet build --configuration Release` builds all projects with warnings treated as errors.
- `dotnet test --configuration Release` runs the full test suite.
- `dotnet test tests/MyMoneyTrackingBot.Infrastructure.Tests/MyMoneyTrackingBot.Infrastructure.Tests.csproj --configuration Release` runs integration tests that start PostgreSQL via Testcontainers.
- `./scripts/run-local.sh` starts PostgreSQL, API, and bot with `docker-compose.local-test.yml`.

## Coding Style & Naming Conventions
The repo targets `net10.0` with nullable reference types and implicit usings enabled in `Directory.Build.props`. Follow the C# conventions in `CLAUDE.md`: PascalCase for types and methods, camelCase for locals and private fields, no underscore-prefixed fields, and explicit `this.` for instance members. Prefer `var` when the type is obvious, collection expressions like `[a, b]`, and named arguments for calls with multiple parameters. Keep SQL under `src/MyMoneyTrackingBot.Infrastructure/SqlCommands/...` aligned with its command class.

## Testing Guidelines
Tests use xUnit with FluentAssertions; application and bot tests also use NSubstitute. Follow the Arrange/Act/Assert structure and use descriptive test names such as `CreateBudget_WhenUserAlreadyMember_ThrowsAlreadyMemberException`. Keep fast unit tests in the matching project under `tests/`, and reserve infrastructure tests for database-backed behavior.

## Commit & Pull Request Guidelines
Recent history uses short conventional commits like `feat: add summary command` and `fix: add missing files`; keep that format. PRs should describe the behavioral change, note config or migration impact, and list the commands you ran (`dotnet build`, relevant `dotnet test` targets, or `./scripts/run-local.sh`). Include request/response examples or screenshots only when API or bot-visible behavior changes.

## Security & Configuration Tips
Do not commit secrets. Keep tokens, API keys, and connection strings in environment variables or `dotnet user-secrets`, as described in `docs/CONFIGURATION.md`. Treat `appsettings*.json` as non-secret defaults only.
