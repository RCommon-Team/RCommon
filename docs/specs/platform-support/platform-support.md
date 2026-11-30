# Platform Support

Status: draft, 2026-11-24. Jira: not yet linked.
Design: [dotnet11-dependency-refresh-design](../../superpowers/specs/2026-11-24-dotnet11-dependency-refresh-design.md)

## Overview

This domain defines which .NET versions RCommon supports and the policy for keeping its third-party dependencies current without drifting away from permissive licensing.

Why now:

- .NET 8 and .NET 9 reached end of support on 2026-11-10. Shipping builds for them means shipping builds nobody can get security fixes for.
- .NET 11 is GA (STS, supported to 2028-11-14). Consumers moving to it need RCommon packages built and tested against it.
- Dependencies have moved on. Several have also changed license (MassTransit 9, MediatR 13, FluentAssertions 8). RCommon is Apache-2.0 and must not silently pull in commercial or reciprocal-license code.

Target release: **3.3.0** (minor bump by deliberate decision; breaking changes are documented in the changelog).

## Personas

- **Library consumer on .NET 10 or 11** - wants packages that restore and run on their runtime with no downgrade or version-conflict errors.
- **Library consumer still on .NET 8 or 9** - is affected by the removal. Needs a clear statement of what changed and which RCommon version (3.2.x) to stay on.
- **RCommon contributor** - wants one obvious place where per-framework Microsoft package versions are set, and CI that tells the truth about both supported runtimes.
- **Release maintainer** - wants a staged, verifiable path to 3.3.0 where each stage can be reviewed and reverted independently.
- **Compliance reviewer at a consuming company** - needs the dependency license posture to stay permissive and any held packages explained.

## Core Requirements

### Must Have

- Every package under `Src/` targets `net10.0` and `net11.0` and no other framework.
- Every test project builds and passes on `net10.0` and `net11.0`. Example applications build and run on `net10.0`.
- On each target framework, the Microsoft-owned dependencies (Microsoft.Extensions.*, EF Core, ASP.NET Core packages) resolve to that framework's matching major version. A consumer on net11 is not forced onto 10.x assemblies, and a consumer on net10 is not forced onto 11.x.
- Every third-party dependency is at its latest stable version unless it is on the license-hold register below. The register lists each held package, the held version, and the reason.
- No package in RCommon's resolved dependency graph moves from a permissive license to a commercial, reciprocal, or source-available one as a result of this work.
- The resolved dependency graph contains no packages with known vulnerabilities that RCommon can fix by upgrading or removing a pin.
- CI runs the unit and integration suites on both supported SDKs and can publish packages containing the net11.0 assets.
- Each stage of the work is verified before merge: clean Release build on both frameworks, unit suite green on both, integration suite green.
- 3.3.0 ships with a changelog "Breaking changes" section, a 3.2.x to 3.3.0 migration note, updated supported-framework statements in the READMEs and website, and a Docusaurus 3.3.0 version.

### Must Not Do

- Must not keep `net8.0` or `net9.0` targets, conditional dependency groups, or version pins that exist only for them.
- Must not cap or pin a dependency to get around a failing test without an explicit, recorded decision.
- Must not change a public RCommon API except where a dependency major version forces it, and every such change must appear in the changelog.
- Must not upgrade the Docusaurus website's npm dependencies (separate work).
- Must not adopt a package version whose license is not permissive. Hold at the last permissive version and record it instead.
- Must not retarget the Examples to net11.

### Nice to Have

- Repository-wide central package management (not required; the design keeps per-project references).
- Replacing `rabbitmq:3-management-alpine` with a supported 4.x test image.

### License-hold register

Verified against nuspec license fields on nuget.org on 2026-11-24.

| Package | Held at | Why |
|---|---|---|
| MassTransit, MassTransit.EntityFrameworkCore | 8.5.12 | 9.x is under the Massient commercial license. 8.5.12 is Apache-2.0. |
| MediatR | 12.5.0 (range `[12.5.0,13.0.0)`) | 13.0.0+ is RPL-1.5 or Lucky Penny commercial. 12.5.0 is the last Apache-2.0 release. |
| `localstack/localstack` CI image | tag `3` | Newer tags reportedly require an auth token. Medium confidence; not verified by running the image. |

Already resolved earlier: FluentAssertions 8 (commercial) replaced by AwesomeAssertions (Apache-2.0). `LocalStorage 2.1.0` (Examples only) has no license field and could not be verified.

## Technical Constraints

- Versioning is MinVer-driven from git tags. The release is the `3.3.0` tag; no project version edits. *[from: repository convention]*
- Website tooling uses `pnpm` only. *[from: user CLAUDE.md]*
- Spec, then plan, then execute; work on a branch; commit messages explain why. *[from: user CLAUDE.md]*
- Stage changes for developer review; the developer makes the commits. *[from: team.md]*
- No plan is written for a feature spec until it is linked to a Jira work item. *[from: team.md]*
- .NET 11 SDK 11.0.100 and SDK 10.x are required on build machines.

## Resilience

RCommon gains no new runtime dependencies. The external dependencies in play are build-time: nuget.org, GitHub Actions, and container images (Postgres, RabbitMQ, LocalStack, Azurite) used by integration tests.

- **nuget.org or an image registry unavailable:** the CI run fails; re-run. No fallback is needed.
- **Integration container fails to start:** treated as an environment failure, not a code failure, and re-run. Locally this is commonly a memory-limited container VM (see the project's integration-test environment notes).
- **A dependency upgrade breaks a stage:** the stage stops. Recovery is a fix, an explicit hold, or reverting that stage's PR. Because stages are separate PRs, reverting one does not undo the others.

## Observability

- CI build and test results per target framework are the primary signal. A failure must identify the framework it occurred on.
- Code coverage continues to be collected and reported; it must not regress as a result of the xunit v3 move.
- Build warnings are watched: no new warnings, and no NU1605 (package downgrade) or NU190x (vulnerability) warnings in the resolved graph.
- No runtime metrics or alerts are added.

## Security

- **Attack surface:** none added. This is a dependency and build-tooling change.
- **Supply chain:** the Microsoft.OpenApi vulnerability pins (CVE-2026-49451) are removed once the dependency that required them is upgraded; the graph is checked afterwards. CI actions move to versions that run on a supported Node runtime. The Azurite image is pinned to a release tag instead of `latest`.
- **Licensing:** the license-hold register above is the control. Any new or upgraded package is checked for a license change before adoption.
- **Compliance:** no regulatory scope. Apache-2.0 posture must be preserved.

## Performance & Scalability

- Library runtime performance is unchanged by design; no performance targets are set.
- CI time will grow because the test matrix doubles (net10.0 and net11.0). No budget is set; see Open Questions.

## Open Questions

- Is there an acceptable ceiling for CI duration with the doubled test matrix?
- Do Wolverine's and MassTransit's EF Core integrations (built against EF Core 10) work with EF Core 11 on net11? Unknown until the first stage runs.
- Resolved: the VSTest bridge is not supported on SDK 10+; xunit v3 runs on Microsoft.Testing.Platform with new filter and coverage commands (see the Go/No-Go Result in the test-stack-upgrade spec).
- `localstack/localstack:3` license and AWSSDK.S3 4 compatibility are unverified.
- `LocalStorage 2.1.0` license is unverifiable from its nuspec.
- Several breaking-change notes (SqlClient 7, nunit 5, MinVer 8, AWSSDK.S3 4) were inferred and must be confirmed against release notes during implementation.
- Jira work items for the feature specs below are not yet created.

## Feature Breakdown

Stages merge in this order:

1. Framework matrix and dependency refresh -> [`./framework-matrix-and-dependency-refresh.md`](./framework-matrix-and-dependency-refresh.md)
2. Test stack upgrade (AwesomeAssertions 9, xunit v3) -> [`./test-stack-upgrade.md`](./test-stack-upgrade.md)
3. WolverineFx 6 upgrade -> [`./wolverine-6-upgrade.md`](./wolverine-6-upgrade.md)
4. Swashbuckle 11 and OpenAPI 3 -> [`./swashbuckle-11-openapi-3.md`](./swashbuckle-11-openapi-3.md)
5. AWSSDK.S3 4 upgrade -> [`./aws-s3-4-upgrade.md`](./aws-s3-4-upgrade.md)
6. 3.3.0 release -> [`./release-3-3-0.md`](./release-3-3-0.md)

Cost considerations: [`./platform-support-costs.md`](./platform-support-costs.md)
