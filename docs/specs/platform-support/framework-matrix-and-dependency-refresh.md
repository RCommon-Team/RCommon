# Framework Matrix and Dependency Refresh

Status: draft, 2026-11-24. Jira: not yet linked.

## Overview

Move RCommon to the supported .NET lifecycle: drop net8.0 and net9.0, add net11.0, and bring all low-risk dependencies up to date. This is the foundation stage; later stages build on a repository that targets net10.0 and net11.0 and is green on both.

Why: .NET 8 and 9 are out of support, .NET 11 is GA, and without this stage no later upgrade can be tested against net11.

## Parent Domain

[Platform Support](./platform-support.md)

## Dependencies

None. Must merge before every other stage.

## Core Requirements

### Must Have

- All 36 `Src/` packages target `net10.0;net11.0`. No `net8.0` or `net9.0` targets, conditional groups, or pins remain.
- Test projects target `net10.0;net11.0`; the whole unit and integration suite passes on both. Examples build and run on `net10.0`.
- Microsoft-owned packages resolve to 10.0.x on net10.0 and 11.0.x on net11.0, and both versions are defined in one place. A net11 test project that references both a library and the same Microsoft packages restores without downgrade errors.
- Third-party packages without a breaking-major or license concern are at their latest stable versions (list is produced at implementation time against nuget.org).
- MassTransit and MassTransit.EntityFrameworkCore move to 8.5.12 and no further. MediatR stays in `[12.5.0,13.0.0)`. The LocalStack CI image stays on tag `3`.
- The legacy `Microsoft.AspNetCore.Mvc.Core 2.3.0` package reference is gone. The `RCommon.Authorization.Web` tests still compile and pass using the ASP.NET Core shared framework. No 2.x ASP.NET Core packages remain in the resolved graph.
- CI installs SDKs 10 and 11, runs unit and integration suites on both frameworks, and the publish job can build net11.0 assets. The workflow file name no longer says ".NET 8". Actions run on a supported Node runtime. Azurite is pinned to a release tag.
- Developer tooling (MinVer CLI, ReportGenerator) is aligned with the package versions in use.

### Must Not Do

- Must not upgrade WolverineFx, Swashbuckle/Microsoft.OpenApi, AWSSDK.S3, AwesomeAssertions, or xunit in this stage; they have their own stages.
- Must not change any public RCommon API.
- Must not retarget Examples to net11.
- Must not hide a net11-only failure with a version cap without an explicit decision.

### Nice to Have

- Ordering the TFM and CI change before the bulk of the version bumps inside the PR so failures are attributable.

## Technical Constraints

- Inherited from [Platform Support](./platform-support.md). The 36 Src projects, seven projects with per-framework dependency groups, and the 81 distinct packages in use are the inventory (verified 2026-11-24).
- `Microsoft.VisualStudio.Web.CodeGeneration.Design` (Examples) has no stable 11 build and stays on 10.0.3.

## Resilience

CI-only dependencies (nuget.org, image registries, container start). A failed container start is re-run, not fixed in code. See the domain spec.

## Observability

CI reports results per framework; a net11-only failure must be visible as such.

## Security

Dropping net8/net9 removes assets that no longer receive security fixes. Image tags and CI actions are brought to supported, pinned versions. See the domain spec.

## Performance & Scalability

No runtime performance change expected. CI time rises with the second test framework.

## Open Questions

- EF Core 11 compatibility of `WolverineFx.EntityFrameworkCore` and `MassTransit.EntityFrameworkCore` 8.5.12 on net11 is unverified. If net11 tests fail, decide then whether to cap the net11 asset or change the dependency.
- Whether Npgsql and other EF-family providers should follow the per-framework mechanism (they ship their own versions) is decided in the plan.
- `rabbitmq:3-management-alpine` is likely end-of-life; left unchanged unless tests require otherwise.
