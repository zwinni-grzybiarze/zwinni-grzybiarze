# Agent instructions

Use this file as the repository-wide starting point for coding agents. Follow
the tool-specific instructions in `.github/copilot-instructions.md` and
`.cursor/rules/project-context.mdc` when using those tools.

## Project map

- Backend: .NET 10 solution in `src/backend/OnlyShrooms/OnlyShrooms.slnx`.
  It contains the Web API, services, repositories, and their test projects.
- Frontend: Flutter/Dart app in `src/frontend/`.
- The application is .NET and Flutter, not Spring/Java. Use the existing
  MSTest/Moq, WebApplicationFactory, and Flutter test patterns; do not port
  JUnit/Mockito/MockMvc examples from the lab guide.
- For testing or coverage work, read
  [`doc/testing-coverage-plan.md`](doc/testing-coverage-plan.md) first. It
  records the assessed baseline, priorities, and completion criteria.

## Working conventions

- Inspect the relevant implementation and neighboring tests before editing.
- Keep changes focused, preserve existing behavior, and use existing project
  patterns and test helpers.
- Tests must be deterministic and must not depend on live Google, email, or
  other external services.
- Do not add a coverage percentage target unless the supervisor or team agrees
  on one.

## Verification commands

Run backend tests from the solution directory:

```bash
cd src/backend/OnlyShrooms
dotnet test OnlyShrooms.slnx
```

Run Flutter tests from the frontend directory:

```bash
cd src/frontend
flutter test
```

The backend build may also build the Flutter web frontend. On a clean checkout,
use the regular `dotnet test` command so test projects are restored.
