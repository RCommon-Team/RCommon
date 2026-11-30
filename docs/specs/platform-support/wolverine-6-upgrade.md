# WolverineFx 6 Upgrade

Status: implemented 2026-11-30 (WolverineFx 6.66.1). Jira: waived (infrastructure code; roadmap is outside LeadVenture).

## Overview

Move `RCommon.Wolverine` and `RCommon.Wolverine.Outbox` from WolverineFx 5.39.1 to 6.x. WolverineFx 6 is MIT licensed, so no license hold applies.

Why: staying on 5.x leaves RCommon on a superseded major with a fixed support window, and the event-handling and transactional-outbox work shipped in 3.2.x depends on Wolverine.

## Parent Domain

[Platform Support](./platform-support.md)

## Dependencies

[Framework Matrix and Dependency Refresh](./framework-matrix-and-dependency-refresh.md) and [Test Stack Upgrade](./test-stack-upgrade.md), so that failures here are attributable to Wolverine.

## Core Requirements

### Must Have

- `RCommon.Wolverine` and `RCommon.Wolverine.Outbox` build and run on WolverineFx 6.x on net10.0 and net11.0.
- Every existing event-handling, mediator, and outbox test passes without being weakened.
- The transactional outbox guarantees documented for 3.2.x are preserved.
- Everything a consumer must change is identified and documented: the Wolverine changes that reach consumers (the separate runtime-compilation package, the service-location default, Newtonsoft support moving to its own package) and whether RCommon exposes or hides each.
- Where the change forces a public RCommon change, it is called out under Breaking changes in the 3.3.0 changelog.

### Must Not Do

- Must not weaken outbox or delivery guarantees to make tests pass.
- Must not leave consumers to discover missing packages at runtime; either RCommon references what it needs or the docs say what to add.

### Nice to Have

- No change in consumer-facing configuration code for users who only used RCommon's fluent verbs.

## Technical Constraints

- Inherited from [Platform Support](./platform-support.md).
- `WolverineFx.EntityFrameworkCore` has no net11-specific build upstream; its EF Core 11 behavior is untested by its authors.

## Resilience

Wolverine provides RCommon's durable messaging and outbox, so delivery semantics (retry, dead-lettering, recovery after restart) are the behaviors to protect. They are regression-tested by the existing outbox suite; this stage adds no new fallback strategy.

## Observability

Existing logging from the Wolverine integration is unchanged. Any change in log categories or messages caused by the upgrade is noted in the changelog.

## Security

No new surface. License confirmed MIT.

## Performance & Scalability

No target. Generated-code and startup behavior changes are noted if observed.

## Findings

- **Runtime compilation reaches consumers.** WolverineFx 6 no longer ships Roslyn code generation in the core package. Starting a host with the default `TypeLoadMode.Dynamic` fails with "no IAssemblyGenerator (Roslyn) is registered". `RCommon.Wolverine` now references `WolverineFx.RuntimeCompilation` 6.66.1 (MIT, `JasperFx.RuntimeCompiler` 5.1.0 and Microsoft.CodeAnalysis 5.0.0), which registers itself, so consumers need no extra package. Consumers who pre-generate code with `TypeLoadMode.Static` are unaffected at runtime.
- **Service-location default and Newtonsoft are host-level.** RCommon only touches `WolverineOptions` in `WolverineOutboxBuilder`; the host owns `UseWolverine`. No RCommon test failed under the new `NotAllowed` default. These are documented in the website Wolverine pages rather than handled in code.
- **EF Core 11 / net11 works.** WolverineFx 6.66.1 ships net10.0 and net9.0 assets only, but runs on net11.0 against EF Core 11 and Npgsql 11. The 5.x `NpgsqlConnectionStringBuilder.Multiplexing` break is gone, so the net11 skip on the coordination spike tests is removed and all three pass.
- **No public RCommon API change.** Consumer fluent-verb configuration code is unchanged. The one visible change is the new transitive package.

## Verification

- Unit tests: 6854 total, 0 failed, 20 skipped, per-assembly counts identical to the pre-upgrade baseline on net10.0 and net11.0.
- Examples: 35/35.
- `RCommon.IntegrationTests`: 12/12 on net10.0 and 12/12 on net11.0 (previously 9 passed and 3 skipped on net11.0).
- `dotnet list package --vulnerable --include-transitive`: clean.

## Open Questions

- None for this stage. Two `RCommon.Amazon.S3Objects.Tests` metadata tests fail locally against LocalStack (unrelated to Wolverine); check CI on `localstack:3` and handle in the AWSSDK.S3 stage if they reproduce.
