# Testing coverage plan

## Purpose

Use this plan to close the test gaps against the supervisor's lab guide while
keeping tests aligned with the implemented OnlyShrooms application. The guide
requires unit, integration, and acceptance tests, particularly for services and
controllers. Its JUnit 5, Mockito, and MockMvc examples are for its Spring/Java
sample; this repository is .NET and Flutter, so keep using the equivalent
project tools rather than porting the stack.

Reference: [Programowanie-zwinne-instrukcja-laboratoryjna2026.pdf](./Programowanie-zwinne-instrukcja-laboratoryjna2026.pdf),
general requirements and testing examples in section 4.3.

## Verified baseline

At the time this plan was written, all existing tests passed:

| Layer | Tests | Existing coverage |
|---|---:|---|
| Backend services | 62 | Unit tests using MSTest and Moq |
| Backend repositories | 33 | SQLite-backed persistence tests |
| Backend API | 81 | HTTP integration tests for controllers, auth, validation, and workflows |
| Flutter frontend | 63 | Domain/data tests, selected controllers, and task widgets |

Useful starting points:

- Backend service tests: [OS.Services.Tests/](../src/backend/OnlyShrooms/OS.Services.Tests/)
- Backend repository tests: [OS.Repository.Tests/](../src/backend/OnlyShrooms/OS.Repository.Tests/)
- Backend API tests: [OS.WebApi.IntegrationTests/](../src/backend/OnlyShrooms/OS.WebApi.IntegrationTests/)
- Frontend tests: [test/](../src/frontend/test/)
- Existing API workflow tests: [EmailAuthApiTests.cs](../src/backend/OnlyShrooms/OS.WebApi.IntegrationTests/EmailAuthApiTests.cs)
  and [GoogleCallbackApiTests.cs](../src/backend/OnlyShrooms/OS.WebApi.IntegrationTests/GoogleCallbackApiTests.cs)
- Existing frontend feature tests:
  [auth_controller_test.dart](../src/frontend/test/features/auth_controller_test.dart),
  [grzybobrania_controller_test.dart](../src/frontend/test/features/grzybobrania_controller_test.dart),
  [zadania_controller_test.dart](../src/frontend/test/features/zadania_controller_test.dart), and
  [zadania_pages_test.dart](../src/frontend/test/features/zadania_pages_test.dart)

The backend already has meaningful unit, persistence, and API integration
coverage. The main gap is acceptance coverage through the Flutter user
experience, followed by untested frontend data/controllers and the SignalR
happy path. Test counts are not a coverage percentage, and the guide does not
specify a numeric coverage threshold.

## Plan for future agents

Work one phase at a time. Before changing tests, inspect the current
implementation and neighboring tests; preserve existing test patterns and
assert behavior rather than implementation details. Do not duplicate existing
API cases or add tests for unimplemented features. Keep tests deterministic:
do not call live Google, email, or other external services.

### Phase 1 — Preserve a reliable test baseline

1. Run the backend and frontend suites using the commands below.
2. Ensure the repository's existing CI workflow runs both suites. Update it only
   if it currently does not.
3. Keep test project restore/build steps enabled on clean environments. In the
   assessed checkout, `dotnet test --no-restore` initially skipped the API
   integration project because its NuGet assets had not been restored; use the
   regular `dotnet test` command for a clean run.

**Done when:** CI runs the service, repository, API integration, and Flutter
tests and fails on a test failure.

### Phase 2 — Cover the SignalR happy path

[ChatHubTests.cs](../src/backend/OnlyShrooms/OS.WebApi.IntegrationTests/ChatHubTests.cs)
currently covers invalid room IDs. Add a focused test for the successful path
through the hub: connect, join a valid room, send a message, and verify the
expected recipient/event and persisted history behavior. Follow the current
hub's authorization and room semantics; do not assume a behavior that the
product does not promise.

**Done when:** at least one successful hub workflow is tested, alongside the
existing invalid-input cases, using the existing test host or test doubles
instead of external services.

### Phase 3 — Fill the highest-value Flutter unit gaps

Use the existing test patterns in [src/frontend/test/](../src/frontend/test/)
and prioritize:

1. [ChatController](../src/frontend/lib/features/chat/chat_controller.dart):
   message loading/sending, room changes, loading/error
   states, and disposal or stream lifecycle where relevant.
2. HTTP repositories that currently lack dedicated tests, especially chat and
   grzybobranie. Cover request method/path/query/body, response parsing, and
   representative error handling. Reuse the approach in
   [http_zadanie_repository_test.dart](../src/frontend/test/data/http_zadanie_repository_test.dart)
   and
   [http_grzybiarz_repository_test.dart](../src/frontend/test/data/http_grzybiarz_repository_test.dart).
3. [GrzybiarzeController](../src/frontend/lib/features/grzybiarze/grzybiarze_controller.dart)
   and the
   [Google auth repository](../src/frontend/lib/data/auth/google_auth_repository.dart)
   only where they contain meaningful untested behavior; avoid tests that
   merely restate trivial forwarding methods.

**Done when:** important frontend state transitions and repository/API
contracts have focused regression tests, with no live network calls.

### Phase 4 — Add user-visible acceptance workflows

Add a small number of end-to-end or integration-style tests that follow actual
user workflows through the Flutter UI and a controlled backend/test API. First
select the lightest test mechanism compatible with the existing CI and Flutter
web setup; do not introduce a new browser-testing dependency unless necessary.
Keep existing API integration tests as lower-level coverage rather than
retesting every endpoint through the UI.
Do not add one end-to-end test per GitHub issue: group issues around user
journeys and acceptance criteria, and cover issue-specific branches at lower
test layers when practical.

The Flutter integration test suite now covers email sign-in and the
grzybobranie archive flow through the app router and HTTP repository, using an
in-memory API adapter. Run it from `src/frontend` with
`flutter test integration_test`; run the web version with the ChromeDriver
workflow documented in `src/frontend/README.md`.

Prioritize these workflows, adapting them to currently supported behavior:

1. **Authentication:** covered for email sign-in and reachability of the
   authenticated application. Registration and Google callback UI flows
   remain candidates for follow-up.
2. **Grzybobranie:** covered for opening details, archiving an item, and
   finding it by enabling archived items. List search and create/edit are
   candidates for follow-up coverage.
3. **Zadanie:** create or edit a task, assign a user, and verify the resulting
   task details/list show the expected assignment and relationship.
4. **Chat (if included in the release milestone):** open a room, load history,
   send a message, and observe it in the conversation.

Use test identities and seeded data. Stub external identity and email delivery;
assert observable outcomes such as navigation, visible content, and validation
or error feedback.

**Done when:** the selected primary workflows can be run repeatedly in CI and
fail when the user-visible workflow is broken.

### Phase 5 — Measure and review coverage

Generate coverage reports with tooling already available in the repository or
the relevant ecosystem. Use the report to find untested critical branches in
authentication, authorization, validation, ownership, assignment, and archive
behavior. Do not impose an arbitrary repository-wide percentage without
agreement from the supervisor; report critical uncovered behavior instead.

**Done when:** the team can identify coverage for the critical workflows and
has recorded any remaining intentional gaps.

## Commands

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

The first backend build may also build the Flutter web app through the Web API
project. The project's documented `SkipFrontendBuild` option can be considered
for test environments that intentionally do not need that build.
