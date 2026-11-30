# Test Stack Upgrade

Status: draft, 2026-11-24. Jira: waived (infrastructure code, roadmap outside LeadVenture).

## Overview

Upgrade the test tooling to current majors: AwesomeAssertions 7.2.1 to 9.x, and xunit v2 to xunit v3. These are test-infrastructure changes with no effect on shipped packages.

Why: both are staying on versions that are behind (AwesomeAssertions 9.x renamed its namespace; xunit v2 is the legacy line), and landing them before the production-affecting upgrades means any later test failure points at the library, not the harness.

## Parent Domain

[Platform Support](./platform-support.md)

## Dependencies

[Framework Matrix and Dependency Refresh](./framework-matrix-and-dependency-refresh.md) must be merged. AwesomeAssertions lands before xunit v3 so each change is reviewable alone.

## Core Requirements

### Must Have

- Every test file that uses fluent assertions uses the AwesomeAssertions 9.x namespace. No reference to the old namespace remains in test code, docs snippets, or non-test code.
- All 26 test projects (16 under `Tests/`, 10 under `Examples/`) run on xunit v3.
- The number of discovered tests per project is the same before and after each change. No test is lost or silently skipped.
- The integration suite, including the container-backed fixtures (Postgres, RabbitMQ, LocalStack, Azurite), passes; the unit-only run is not sufficient.
- CI still excludes integration tests from the unit run (`Category!=Integration`) and still produces cobertura coverage using the shared runsettings. If the commands must change, that change is documented and the CI workflow updated in the same PR.
- Before the bulk xunit v3 conversion, a go/no-go check proves that the test filter and coverage collection work on both SDK 10 and SDK 11 with the chosen runner mode. The result is recorded.

### Must Not Do

- Must not change production code.
- Must not change test behavior or assertions while migrating (no refactor and behavior change together).
- Must not drop coverage collection.

### Nice to Have

- Keep VSTest mode so existing `dotnet test` invocations are unchanged. Move to Microsoft Testing Platform only if VSTest mode fails the go/no-go check.

## Technical Constraints

- Inherited from [Platform Support](./platform-support.md).
- Known xunit v3 footprint: 7 collection fixtures, 6 collection definitions, 7 async lifetime usages, 2 `ITestOutputHelper` usages, no `async void` tests.

## Resilience

CI-only. See the domain spec. The container-backed fixtures are the real exercise of the async lifetime change, so container flakiness must be distinguished from migration defects.

## Observability

Test counts and coverage percentage are compared before and after as the evidence that nothing was lost.

## Security

No new surface. Tooling dependencies only.

## Performance & Scalability

Test-suite wall-clock should not materially regress. No fixed target.

## Open Questions

- Does the xunit v3 VSTest bridge support the current filter and XPlat coverage commands on SDK 11? Fallback changes CI commands.
- Are the 10 Examples test projects expected to stay on xunit alongside the library tests, or can they be handled separately? Assumed: same PR.
