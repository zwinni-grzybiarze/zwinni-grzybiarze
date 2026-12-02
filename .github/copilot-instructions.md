# Repository instructions for GitHub Copilot

Follow the repository-wide guidance in [`AGENTS.md`](../AGENTS.md). The project
has a .NET 10 backend in `src/backend/OnlyShrooms/` and a Flutter/Dart frontend
in `src/frontend/`; use those existing stacks and their established test
patterns.

For testing or coverage tasks, first read
[`doc/testing-coverage-plan.md`](../doc/testing-coverage-plan.md). It contains
the current test baseline, identified gaps, and a phased plan. The lab guide's
JUnit/Mockito/MockMvc examples are for Spring/Java and should not be introduced
into this .NET/Flutter repository.

Run backend tests with `cd src/backend/OnlyShrooms && dotnet test OnlyShrooms.slnx`
and frontend tests with `cd src/frontend && flutter test`. Keep tests
deterministic and do not call live external services.
