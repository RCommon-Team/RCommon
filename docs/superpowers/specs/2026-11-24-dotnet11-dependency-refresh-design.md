# .NET 11 Support, .NET 8/9 Removal, and Dependency Refresh - Design

Status: approved in brainstorming, 2026-11-24. Target release: RCommon 3.3.0.

## Goal

1. Remove .NET 8 and .NET 9 targets (both reached end of support 2026-11-10) and add .NET 11 (GA, STS, supported to 2028-11-14).
2. Upgrade every library dependency to its latest stable version, **except** where the upgrade would move a package from a permissive license to a restrictive or commercial one. Those packages are held at their last permissive version and called out.
3. Fold in two related cleanups: migrate the test suites to xunit v3, and replace the legacy `Microsoft.AspNetCore.Mvc.Core 2.3.0` package reference.

The release is **3.3.0** (not 4.0.0), with the Docusaurus docs version cut as 3.3.0. Because dropping frameworks and several dependency majors are breaking, the changelog documents them explicitly under a "Breaking changes" heading.

## Decisions

| Topic | Decision |
|---|---|
| Src target frameworks | `net10.0;net11.0` (from `net8.0;net9.0;net10.0`) |
| Test target frameworks | `net10.0;net11.0` (from `net10.0`), so the net11 build of every library is exercised |
| Examples | stay `net10.0` |
| Release version | 3.3.0; Docusaurus version 3.3.0 |
| Sequencing | staged PRs under this one spec (below) |
| Out of scope | website npm dependencies (Docusaurus etc.) |

## Current state (verified 2026-11-24)

- 36 Src projects multi-target `net8.0;net9.0;net10.0`. Tests and Examples target `net10.0` only (`Tests/Directory.Build.props` fixes `net10.0`; `Tests/RCommon.TestBase*` use `TargetFrameworks=net10.0`).
- Seven csproj files carry per-TFM conditional `ItemGroup`s for `net8.0`, `net9.0` and `net10.0` (Microsoft.Extensions.*, EF Core, Finbuckle, Swashbuckle, Nito.AsyncEx.Context, `System.IO.Pipelines` 8.0.0 on net8).
- 359 PackageReferences across 81 distinct packages; no `Directory.Packages.props`.
- CI (`.github/workflows/build-dotnet8.yml`) installs SDKs 8/9/10. The publish job installs only 8.0.x, which cannot build `net11.0`.
- .NET 11 SDK (11.0.100) is installed locally; SDKs 9.0 and 10.0 also present.
- Stable 11.0.0 exists on nuget.org for every Microsoft.* / System.* package in use (published 2026-11-10); latest 10.x is 10.0.15. Only `Microsoft.VisualStudio.Web.CodeGeneration.Design` (Examples) has no stable 11 build; it stays on 10.0.3.

## License holds

Verified against nuspec `license` fields on nuget.org.

| Package | Hold at | Reason |
|---|---|---|
| MassTransit, MassTransit.EntityFrameworkCore | **8.5.12** (up from 8.5.9) | 9.x ships under the Massient commercial license (paid subscription). 8.5.12 is Apache-2.0. |
| MediatR | **12.5.0** (existing `[12.5.0,13.0.0)` range, unchanged) | 13.0.0+ ships `LICENSE.md`: RPL-1.5 or Lucky Penny commercial. 12.5.0 is the last Apache-2.0 release. |
| `localstack/localstack` CI image | tag **`3`** (unchanged; moving to 4.14.0 is not needed) | Newer tags (2026.3+, `latest`) reportedly require `LOCALSTACK_AUTH_TOKEN`. Medium confidence, from search results and Docker Hub tag dates; not verified by running the image. |

Already handled in an earlier change and unchanged: FluentAssertions 8.x (Xceed commercial) is replaced by AwesomeAssertions (Apache-2.0).

Unverifiable: `LocalStorage 2.1.0` (Examples only) has no license field in its nuspec. It is not upgraded (already latest); flag for the reviewer.

All other packages stay permissive at their latest versions (WolverineFx 6 is MIT; Swashbuckle 11, Serilog 11, Testcontainers 4.17, Finbuckle 10.2, FluentValidation 12.2 and the Azure/AWS SDKs retain their existing licenses).

## Design

### 1. Framework matrix and build

- Src: `<TargetFrameworks>net10.0;net11.0</TargetFrameworks>` in all 36 projects. Delete every `net8.0`/`net9.0` conditional group.
- Tests: `Tests/Directory.Build.props` and `Tests/RCommon.TestBase*` move to `net10.0;net11.0`.
- Per-TFM Microsoft versions. `Microsoft.Extensions.*`, EF Core, `Microsoft.Data.Sqlite`, ASP.NET Core packages need **10.0.15 on net10.0** and **11.0.0 on net11.0**. Test projects reference the same packages; if a net11 test pinned 10.0.x it would fail restore with a downgrade error (NU1605). The two versions are defined once as an MSBuild property in a shared props file imported by `Src/Directory.Build.props` and `Tests/Directory.Build.props`, selected on `$(TargetFramework)`, and csproj files reference the property. Examples pin 10.0.15 directly. The shared file's location and property name are decided in the plan.
- CI: install SDKs `10.0.x` and `11.0.x` (build and integration jobs); the publish job moves off `8.0.x` to `10.0.x`. Rename `build-dotnet8.yml` to `build-dotnet.yml`. Bump GitHub Actions to current majors (checkout 7, setup-dotnet 6, upload-artifact 7, download-artifact 8, codecov-action 7; deploy-website: setup-node 7, pnpm/action-setup 6, upload-pages-artifact 5, deploy-pages 5) because v4 runs on Node 20. Pin `azurite` to a release tag (currently `latest`). `rabbitmq:3-management-alpine` (3.x, likely EOL) is noted as a follow-up and not changed here unless tests require it.
- Tooling: `minver-cli` is pinned to 8.0.0 to match the MinVer package (both 8.0.0); `dotnet-reportgenerator-globaltool` 5.5.1 to 5.6.1.
- Drop the pins that only exist for net8/net9: `System.IO.Pipelines 8.0.0`, Finbuckle 9.1.4, Swashbuckle 8.1.1 and 9.0.6, Microsoft.Extensions 8.x/9.x.

### 2. Dependency policy

Upgrade to latest stable unless held (see License holds). Representative non-breaking moves (all permissive, no change of license): Finbuckle 10.2.0, FluentValidation(+DI ext) 12.2.0, Dapper 2.1.100, Dommel 3.5.3, linq2db(.Extensions/.SQLite) 6.6.0, Stateless 5.21.0, Azure.Storage.Blobs 12.30.2, Microsoft.Identity.Client 4.92.0, Microsoft.IdentityModel.JsonWebTokens 8.23.0, Serilog 4.4.0, Serilog.Extensions.Logging / Settings.Configuration 11.0.0, Testcontainers.* 4.17.0, Moq 4.21.0, Microsoft.NET.Test.Sdk 18.12.0, NUnit3TestAdapter 6.3.1, coverlet 10.1.1, MinVer 8.0.0, Microsoft.Data.SqlClient 7.1.2, nunit 5.0.0, NuGet.Packaging/Protocol 8.0.0, Npgsql.EntityFrameworkCore.PostgreSQL 11.0.0 on net11 (stays 10.x for net10 consumers).

The final version list is produced when each stage is implemented, against nuget.org at that time; this table is the starting point, not a pin.

### 3. Mvc.Core replacement

`Microsoft.AspNetCore.Mvc.Core 2.3.0` is referenced only by `Tests/RCommon.Authorization.Web.Tests`. The tests use `Mvc.Abstractions`, `Mvc.ApiExplorer` and `Mvc.Authorization`, all part of the shared framework. Replace the package with `<FrameworkReference Include="Microsoft.AspNetCore.App" />` (as `RCommon.Web` already does). The Src library needs no change: it receives these assemblies through Swashbuckle's framework reference.

### 4. xunit v3 migration (26 projects)

Scope: 16 projects under `Tests/` (xunit comes from `Tests/Directory.Build.props`) plus 10 Examples test projects that reference xunit individually.

Mechanical changes:
- Packages become `xunit.v3`; `xunit.runner.visualstudio` pinned to the version that supports v3.
- Test projects become `OutputType=Exe`.
- `IAsyncLifetime.InitializeAsync/DisposeAsync` return `ValueTask` (7 usages).
- `ITestOutputHelper` moves out of `Xunit.Abstractions` (2 usages, 1 using directive).
- Footprint is otherwise small: 7 `ICollectionFixture`, 6 `CollectionDefinition`, 1 `MemberData`, no `async void`.

Verify before committing to the approach, not after:
- CI depends on `dotnet test --filter "Category!=Integration"` and `--collect:"XPlat Code Coverage"` with `Tests/coverage.runsettings`. Keep VSTest mode (the repo already sets `UseMicrosoftTestingPlatform=false`, `EnableMSTestRunner=false`) and confirm the filter and coverage work on SDKs 10 and 11. If they do not, the fallback is Microsoft Testing Platform with its own coverage extension, which changes the CI commands.
- The container-backed fixtures (Postgres/RabbitMQ/LocalStack/Azurite) are the real exercise of `IAsyncLifetime`; the integration suite must pass, not just unit tests.

### 5. Staged PRs

| Stage | Contents |
|---|---|
| PR1 | TFM matrix, CI, shared per-TFM props, all low-risk bumps, MassTransit 8.5.12 hold, Mvc.Core to FrameworkReference |
| PR2 | AwesomeAssertions 7.2.1 to 9.6.x: scripted rename of `using FluentAssertions` across ~287 test files (9.x renamed the namespace to `AwesomeAssertions`). No production code. |
| PR3 | xunit v3 migration |
| PR4 | WolverineFx 5.39.1 to 6.x (3 packages). Rework `RCommon.Wolverine` and `RCommon.Wolverine.Outbox` for the new code-generation and service-location defaults and the new `WolverineFx.RuntimeCompilation` package; Newtonsoft support moves to `WolverineFx.Newtonsoft`. Breaking for RCommon consumers. |
| PR5 | Swashbuckle.AspNetCore.SwaggerGen 10 to 11 together with Microsoft.OpenApi 2.7.5 to 3.x. Port the `RCommon.Authorization.Web` filters to the OpenApi 3 object model (`OpenApiOperation`, `OpenApiParameter`, `OpenApiSecurityScheme`, `OpenApiReference`). Remove the Microsoft.OpenApi CVE pins (`CVE-2026-49451`), which exist only to override the vulnerable transitive 2.x. AWSSDK.S3 3.7.x to 4.x with a re-test against LocalStack. |
| Release | 3.3.0 documentation, changelog, migration guide, Docusaurus 3.3.0 cut, then the `3.3.0` tag |

Rationale for order: both test-infrastructure changes (PR2, PR3) land before the production-affecting upgrades (PR4, PR5), so later test failures point at the library rather than the harness.

### 6. Release (3.3.0)

- Changelog 3.3.0 entry with a **Breaking changes** section:
  - net8.0 and net9.0 targets removed; net10.0 and net11.0 only.
  - WolverineFx 5 to 6 impact on `RCommon.Wolverine` users (RuntimeCompilation package, service-location default, Newtonsoft move).
  - Swashbuckle 11 / Microsoft.OpenApi 3 impact on `RCommon.Authorization.Web` consumers.
  - AWSSDK.S3 4 impact on `RCommon.Amazon.S3Objects` consumers.
  - New per-TFM Microsoft dependency floors (10.0.15 / 11.0.0).
  - Held packages and why (MassTransit 8.5.x, MediatR 12.5.x, LocalStack `3`).
- Migration guide: short 3.2.x to 3.3.0 section pointing at the same items. The minor-version bump is a deliberate decision and the changelog says so.
- Docs: the READMEs under `Src/*/README.md`, root `README.md`, `website/docs/getting-started/installation.mdx`, `overview.mdx` and `api-reference/nuget-packages.mdx` update their supported-framework statements.
- Docusaurus 3.3.0 is cut as a separate commit, following the 3.2.0 and 3.2.1 pattern.
- Versioning is MinVer-driven from git tags: no csproj version edits; the release is the `3.3.0` tag after the final merge.

## Verification (every stage)

- `dotnet build Src/RCommon.sln -c Release` is clean on net10.0 and net11.0, no new warnings (CS1591 stays suppressed).
- Unit suite (`Category!=Integration`) passes on net10.0 and net11.0.
- Container-backed integration suite (`Category=Integration`) passes.
- PR1 additionally builds and runs the Examples on net10.
- A regression stops the stage. No version caps are added to get around a failure without an explicit decision.

## Risks

- **EF Core 11 with packages built against EF Core 10.** `WolverineFx.EntityFrameworkCore` (net10 asset pins EF Core 10.0.4) and `MassTransit.EntityFrameworkCore` 8.5.12 (net10 asset needs EF Core Relational >= 10.0.0) have no net11-specific builds. Binary compatibility with EF Core 11 on net11 is unverified. If PR1's net11 tests fail, decide then whether to cap the net11 asset or change the dependency.
- **Wolverine 6** changes defaults; the net11 path of its EF Core integration is untested upstream.
- **AwesomeAssertions 9.x** rename is mechanical but large; verify no non-test code or docs snippets reference the old namespace.
- **xunit v3 / VSTest bridge** behavior on SDK 11 (filters, coverage) is verified in PR3 before the bulk conversion.
- **AWSSDK.S3 4** changes checksum defaults; LocalStack `3` compatibility is unverified.
- Several risk notes (AWSSDK.S3 4, SqlClient 7, nunit 5, MinVer 8 breaking changes) were inferred, not read from release notes.

## Follow-ups (not in this work)

- Website npm dependencies (Docusaurus and related).
- `rabbitmq:3-management-alpine` to a supported 4.x image.
- `LocalStorage 2.1.0` license verification; `SendGrid` and `Nito.AsyncEx.Context` appear unmaintained.
